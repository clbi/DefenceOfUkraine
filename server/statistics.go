package main

import (
	"cmp"
	"fmt"
	"maps"
	"net/http"
	"slices"
	"strconv"
	"time"
)

const recentMatches = 20

// statistics is what the admin page shows about a period.
type statistics struct {
	Matches int `json:"matches"`
	// Seconds of an average match, without those that were cut off.
	Average int `json:"averageSeconds"`
	// People who used the relay, counted once per match.
	Players   int            `json:"players"`
	Periods   []periodCount  `json:"periods"`
	Games     []count        `json:"games"`
	Maps      []count        `json:"maps"`
	Factions  []factionCount `json:"factions"`
	Units     []count        `json:"units"`
	Setups    []count        `json:"setups"`
	Endings   []count        `json:"endings"`
	Countries []count        `json:"countries"`
	Recent    []match        `json:"recent"`
}

// periodCount has the matches of a day such as 2026-12-22, or of a month such as 2026-12.
type periodCount struct {
	Period string `json:"period"`
	Count  int    `json:"count"`
}

type count struct {
	Game  string `json:"game,omitempty"`
	Name  string `json:"name"`
	Count int    `json:"count"`
	// Seconds of an average match. Only for maps.
	Average int `json:"averageSeconds,omitempty"`
}

// factionCount is about people only, because the levels of the computer would blur it.
type factionCount struct {
	Game    string `json:"game"`
	Name    string `json:"name"`
	Picked  int    `json:"picked"`
	Decided int    `json:"decided"` // picked in a match that somebody won
	Won     int    `json:"won"`
}

type gameThing struct{ game, name string }

// tally counts things and gives them back with the most common first.
type tally map[gameThing]int

func (t tally) list() []count {
	list := []count{}
	for thing, number := range t {
		list = append(list, count{Game: thing.game, Name: thing.name, Count: number})
	}
	slices.SortFunc(list, func(a, b count) int {
		return cmp.Or(b.Count-a.Count, cmp.Compare(a.Game, b.Game), cmp.Compare(a.Name, b.Name))
	})
	return list
}

// summarize looks at the last days, or at everything when days is 0. An empty game means all.
func summarize(all []match, now time.Time, days int, game string) statistics {
	now = now.UTC()
	first := time.Time{}
	if days > 0 {
		first = time.Date(now.Year(), now.Month(), now.Day()-days+1, 0, 0, 0, 0, time.UTC)
	}
	var s statistics
	games, places, units, setups, endings, countries := tally{}, tally{}, tally{}, tally{}, tally{}, tally{}
	mapSeconds, mapFinished := tally{}, tally{}
	factions := map[gameThing]*factionCount{}
	perPeriod := map[string]int{}
	format := "2006-01"
	if days > 0 && days <= 31 {
		format = time.DateOnly
	}
	oldest := now
	seconds, finished := 0, 0
	s.Recent = []match{}
	for _, m := range slices.Backward(all) {
		if m.Started.Before(first) {
			continue
		}
		// The choice of games stays the same when one of them is chosen.
		games[gameThing{"", m.Game}]++
		if game != "" && m.Game != game {
			continue
		}
		s.Matches++
		if m.Started.Before(oldest) {
			oldest = m.Started
		}
		perPeriod[m.Started.UTC().Format(format)]++
		place := gameThing{m.Game, m.Map}
		places[place]++
		if m.End != endCut {
			seconds += m.Seconds
			finished++
			mapSeconds[place] += m.Seconds
			mapFinished[place]++
		}
		endings[gameThing{"", m.End}]++
		s.Players += len(m.Countries)
		for _, country := range m.Countries {
			countries[gameThing{"", country}]++
		}
		people := 0
		for _, seat := range m.Seats {
			for unit, built := range seat.Units {
				units[gameThing{m.Game, unit}] += built
			}
			if seat.Who != "human" {
				continue
			}
			people++
			thing := gameThing{m.Game, seat.Faction}
			f := factions[thing]
			if f == nil {
				f = &factionCount{Game: m.Game, Name: seat.Faction}
				factions[thing] = f
			}
			f.Picked++
			if m.End == endWon {
				f.Decided++
				if seat.Won {
					f.Won++
				}
			}
		}
		setups[gameThing{"", fmt.Sprintf("%d+%d", people, len(m.Seats)-people)}]++
		if len(s.Recent) < recentMatches {
			s.Recent = append(s.Recent, m)
		}
	}
	if finished > 0 {
		s.Average = seconds / finished
	}
	s.Games, s.Maps, s.Units = games.list(), places.list(), units.list()
	s.Setups, s.Endings, s.Countries = setups.list(), endings.list(), countries.list()
	for i, place := range s.Maps {
		if number := mapFinished[gameThing{place.Game, place.Name}]; number > 0 {
			s.Maps[i].Average = mapSeconds[gameThing{place.Game, place.Name}] / number
		}
	}
	s.Factions = []factionCount{}
	for f := range maps.Values(factions) {
		s.Factions = append(s.Factions, *f)
	}
	slices.SortFunc(s.Factions, func(a, b factionCount) int {
		return cmp.Or(b.Picked-a.Picked, cmp.Compare(a.Game, b.Game), cmp.Compare(a.Name, b.Name))
	})

	// Days and months without matches count too.
	step := func(t time.Time) time.Time { return t.AddDate(0, 0, 1) }
	if first.IsZero() {
		first = oldest
	}
	if format != time.DateOnly {
		first = time.Date(first.Year(), first.Month(), 1, 0, 0, 0, 0, time.UTC)
		step = func(t time.Time) time.Time { return t.AddDate(0, 1, 0) }
	}
	s.Periods = []periodCount{}
	for t := first; !t.After(now); t = step(t) {
		period := t.Format(format)
		s.Periods = append(s.Periods, periodCount{period, perPeriod[period]})
	}
	return s
}

func (a *admin) serveStatistics(w http.ResponseWriter, r *http.Request) {
	if _, session := a.session(r); session.access != accessFull {
		fail(w, http.StatusForbidden, "Log in first.")
		return
	}
	days, err := strconv.Atoi(r.URL.Query().Get("days"))
	if err != nil || days < 0 || days > 3660 {
		fail(w, http.StatusBadRequest, "That did not work.")
		return
	}
	writeJSON(w, summarize(a.relay.matches.all(), time.Now(), days, r.URL.Query().Get("game")))
}
