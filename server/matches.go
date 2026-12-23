package main

import (
	"bufio"
	"bytes"
	"context"
	"encoding/json"
	"errors"
	"io/fs"
	"log"
	"maps"
	"net/netip"
	"os"
	"path/filepath"
	"regexp"
	"slices"
	"sync"
	"time"

	"github.com/oschwald/maxminddb-golang/v2"
)

// Statistics about the matches that were played through the relay, for improving the games. The
// computer of the host reports what was played, because the relay does not look at the packets.
// Names are never saved. Addresses are for the admin only, and are deleted after keepAddresses.

const (
	maxMatches     = 10000 // the oldest are forgotten
	maxReport      = 16 << 10
	maxUnitTypes   = 100
	seatsInMatch   = 4
	longestMatch   = 24 * 60 * 60
	unknownCountry = ""
	keepAddresses  = 30 * 24 * time.Hour
)

// How a match ended. The first four come from the game.
const (
	endWon    = "won"
	endDraw   = "draw"
	endLeft   = "left"   // the host left before it was over
	endDesync = "desync" // the computers disagreed, which is a bug
	endCut    = "cut"    // the host disappeared
)

// match is one line in the file. The game sends the same without started, countries and
// participants, once when the match starts, without an end, and once when it is over.
type match struct {
	Started   time.Time   `json:"started"`
	Seconds   int         `json:"seconds"`
	Game      string      `json:"game"`
	Version   string      `json:"version"`
	Map       string      `json:"map"`
	Speed     int         `json:"speed"`
	End       string      `json:"end"`
	Seats     []matchSeat `json:"seats"`
	Countries []string    `json:"countries"` // of the players who used the relay, in any order
	// The same players with their addresses, the host first. Empty when keepAddresses has passed.
	Participants []participant `json:"participants,omitempty"`
}

// participant is a player who uses the relay.
type participant struct {
	Host    bool   `json:"host"`
	Country string `json:"country"`
	IP      string `json:"ip"`
}

type matchSeat struct {
	Who     string         `json:"who"` // human, easy, normal or hard
	Faction string         `json:"faction"`
	Team    int            `json:"team"`
	Won     bool           `json:"won"`
	Units   map[string]int `json:"units,omitempty"` // built, per type
}

var (
	idPattern      = regexp.MustCompile(`^[a-z0-9_-]{1,40}$`)
	versionPattern = regexp.MustCompile(`^[A-Za-z0-9.+_-]{1,40}$`)
)

// parseReport refuses everything that the game would not send. Anybody can open a room.
func parseReport(data []byte) (*match, error) {
	if len(data) > maxReport {
		return nil, errors.New("too long")
	}
	var m match
	if err := json.Unmarshal(data, &m); err != nil {
		return nil, err
	}
	m.Started, m.Countries, m.Participants = time.Time{}, nil, nil
	if !idPattern.MatchString(m.Game) || !idPattern.MatchString(m.Map) || !versionPattern.MatchString(m.Version) ||
		m.Seconds < 0 || m.Seconds > longestMatch || m.Speed < 1 || m.Speed > 1000 ||
		!slices.Contains([]string{"", endWon, endDraw, endLeft, endDesync}, m.End) ||
		len(m.Seats) < 1 || len(m.Seats) > seatsInMatch {
		return nil, errors.New("bad match")
	}
	for _, seat := range m.Seats {
		if !slices.Contains([]string{"human", "easy", "normal", "hard"}, seat.Who) || !idPattern.MatchString(seat.Faction) ||
			len(seat.Units) > maxUnitTypes {
			return nil, errors.New("bad seat")
		}
		for unit, count := range seat.Units {
			if !idPattern.MatchString(unit) || count < 1 || count > 100000 {
				return nil, errors.New("bad unit")
			}
		}
	}
	return &m, nil
}

// report takes a message about the match from the host of a room. Each room has one match.
func (r *relay) report(room *room, p *peer, data []byte) {
	if r.matches == nil {
		return
	}
	m, err := parseReport(data)
	if err != nil {
		log.Printf("statistics: refused a report: %v", err)
		return
	}
	r.mu.Lock()
	defer r.mu.Unlock()
	if room.reported || room.host != p {
		return
	}
	// The players are those at the start. After a restart of the relay the guests are not back
	// yet when the host reports, so look again at the end and keep the most.
	m.Participants = r.participants(room)
	if room.match != nil && len(room.match.Participants) >= len(m.Participants) {
		m.Participants = room.match.Participants
	}
	for _, player := range m.Participants {
		m.Countries = append(m.Countries, player.Country)
	}
	slices.Sort(m.Countries)
	m.Started = time.Now().Add(-time.Duration(m.Seconds) * time.Second).UTC().Truncate(time.Second)
	room.match = m
	if m.End != "" {
		r.saveMatch(room)
	}
}

// participants needs relay.mu. It lists who is connected to a room, in the order they came.
func (r *relay) participants(room *room) []participant {
	list := []participant{}
	if room.host != nil {
		list = append(list, participant{true, r.countries.of(room.host.ip), room.host.ip})
	}
	for _, number := range slices.Sorted(maps.Keys(room.guests)) {
		ip := room.guests[number].ip
		list = append(list, participant{false, r.countries.of(ip), ip})
	}
	return list
}

// saveMatch needs relay.mu.
func (r *relay) saveMatch(room *room) {
	m := room.match
	if m == nil || room.reported {
		return
	}
	room.reported = true
	if m.End == "" {
		m.End = endCut
		m.Seconds = min(longestMatch, int(time.Since(m.Started)/time.Second))
	}
	if r.reports.blocked(room.owner) {
		return
	}
	r.reports.wrong(room.owner)
	if err := r.matches.add(*m); err != nil {
		log.Printf("statistics: %v", err)
	}
}

// matchStore keeps the matches in memory, and in a file with one line of JSON for each.
type matchStore struct {
	path string

	mu      sync.Mutex
	matches []match
	lines   int
}

func openMatches(folder string) (*matchStore, error) {
	s := &matchStore{path: filepath.Join(folder, "matches.jsonl")}
	content, err := os.ReadFile(s.path)
	if err != nil && !errors.Is(err, fs.ErrNotExist) {
		return nil, err
	}
	damaged := len(content) > 0 && content[len(content)-1] != '\n'
	for line := range bytes.Lines(content) {
		var m match
		if json.Unmarshal(line, &m) != nil {
			// Such as the last line after a power cut. Statistics can do without it.
			damaged = true
			continue
		}
		s.matches = append(s.matches, m)
	}
	s.lines = len(s.matches)
	if damaged || s.lines > maxMatches {
		return s, s.rewrite()
	}
	return s, nil
}

func (s *matchStore) add(m match) error {
	line, err := json.Marshal(m)
	if err != nil {
		return err
	}
	s.mu.Lock()
	defer s.mu.Unlock()
	s.matches = append(s.matches, m)
	if s.lines++; s.lines > maxMatches+maxMatches/10 {
		return s.rewrite()
	}
	file, err := os.OpenFile(s.path, os.O_APPEND|os.O_CREATE|os.O_WRONLY, 0o600)
	if err != nil {
		return err
	}
	_, err = file.Write(append(line, '\n'))
	return errors.Join(err, file.Close())
}

// rewrite saves the newest matches in a fresh file.
func (s *matchStore) rewrite() error {
	s.matches = slices.Clone(s.matches[max(0, len(s.matches)-maxMatches):])
	s.lines = len(s.matches)
	temporary := s.path + ".new"
	file, err := os.OpenFile(temporary, os.O_CREATE|os.O_TRUNC|os.O_WRONLY, 0o600)
	if err != nil {
		return err
	}
	buffer := bufio.NewWriter(file)
	encoder := json.NewEncoder(buffer)
	for _, m := range s.matches {
		if err = encoder.Encode(m); err != nil {
			break
		}
	}
	if err = errors.Join(err, buffer.Flush(), file.Close()); err != nil {
		return err
	}
	return os.Rename(temporary, s.path)
}

// forgetAddresses deletes the addresses of matches that are older than keepAddresses.
func (s *matchStore) forgetAddresses(now time.Time) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	kept := slices.Clone(s.matches)
	found := false
	for i, m := range kept {
		if len(m.Participants) > 0 && now.Sub(m.Started) > keepAddresses {
			kept[i].Participants = nil
			found = true
		}
	}
	if !found {
		return nil
	}
	s.matches = kept
	return s.rewrite()
}

// keepForgetting deletes old addresses now and then every hour. A failure is tried again.
func (s *matchStore) keepForgetting(ctx context.Context) {
	ticker := time.NewTicker(time.Hour)
	defer ticker.Stop()
	for {
		if err := s.forgetAddresses(time.Now()); err != nil {
			log.Printf("statistics: old addresses are still in the file: %v", err)
		}
		select {
		case <-ticker.C:
		case <-ctx.Done():
			return
		}
	}
}

// all returns the matches, oldest first. They are never changed.
func (s *matchStore) all() []match {
	s.mu.Lock()
	defer s.mu.Unlock()
	return slices.Clone(s.matches)
}

// countryList finds the country of an address in a file, so that no address leaves the server.
type countryList struct{ reader *maxminddb.Reader }

// of returns a code such as SE. A nil list and a private address give unknownCountry.
func (c *countryList) of(ip string) string {
	if c == nil {
		return unknownCountry
	}
	address, err := netip.ParseAddr(ip)
	if err != nil {
		prefix, err := netip.ParsePrefix(ip) // how clientIP writes IPv6
		if err != nil {
			return unknownCountry
		}
		address = prefix.Addr()
	}
	var found struct {
		Code string `maxminddb:"country_code"`
	}
	if err := c.reader.Lookup(address).Decode(&found); err != nil {
		return unknownCountry
	}
	return found.Code
}

func openCountries(path string) (*countryList, error) {
	reader, err := maxminddb.Open(path)
	if err != nil {
		return nil, err
	}
	return &countryList{reader}, nil
}
