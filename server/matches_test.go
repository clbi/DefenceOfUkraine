package main

import (
	"encoding/json"
	"net/http"
	"os"
	"path/filepath"
	"slices"
	"strconv"
	"strings"
	"testing"
	"time"
)

const reportStart = `{"seconds":0,"game":"ukraine","version":"0.1.0+abcdef12","map":"steppe","speed":100,"end":"","seats":[
	{"who":"human","faction":"ukraine","team":0,"won":false},{"who":"hard","faction":"russia","team":1,"won":false}]}`

const reportEnd = `{"seconds":600,"game":"ukraine","version":"0.1.0+abcdef12","map":"steppe","speed":100,"end":"won","seats":[
	{"who":"human","faction":"ukraine","team":0,"won":true,"units":{"rifle":12}},{"who":"hard","faction":"russia","team":1,"won":false}]}`

// waitForMatches lets the relay handle what a host has sent.
func waitForMatches(t *testing.T, r *relay, want int) []match {
	t.Helper()
	for range 200 {
		if all := r.matches.all(); len(all) >= want {
			return all
		}
		time.Sleep(10 * time.Millisecond)
	}
	t.Fatalf("still %d matches, want %d", len(r.matches.all()), want)
	return nil
}

func TestAMatchIsCountedOnceWithItsPlayers(t *testing.T) {
	r, url, folder, _ := startAdmin(t)
	h, code, _ := host(t, url, "1.1.1.1")
	guest, number := join(t, url, code, h)
	h.write(frame(kindMatch, 0, []byte(reportStart)))
	h.write(frame(kindData, number, []byte("started")))
	guest.expect([]byte("started"))
	h.write(frame(kindMatch, 0, []byte(reportEnd)))
	h.write(frame(kindMatch, 0, []byte(reportEnd)))
	_ = guest.conn.CloseNow()
	_ = h.conn.Close(1000, "")

	all := waitForMatches(t, r, 1)
	time.Sleep(50 * time.Millisecond)
	if all = r.matches.all(); len(all) != 1 || all[0].End != endWon || len(all[0].Countries) != 2 || all[0].Seats[0].Units["rifle"] != 12 {
		t.Fatalf("got %+v", all)
	}
	if want := []participant{{true, "", "1.1.1.1"}, {false, "", "2.2.2.2"}}; !slices.Equal(all[0].Participants, want) {
		t.Fatalf("got %+v", all[0].Participants)
	}
	again, err := openMatches(folder)
	if err != nil || len(again.all()) != 1 {
		t.Fatal("a restart lost the match")
	}
}

func TestAddressesAreDeletedAfterAMonth(t *testing.T) {
	folder := t.TempDir()
	s, err := openMatches(folder)
	if err != nil {
		t.Fatal(err)
	}
	now := time.Now()
	for _, days := range []int{31, 29} {
		m := match{Started: now.AddDate(0, 0, -days), Countries: []string{"SE"}, Participants: []participant{{true, "SE", "1.1.1." + strconv.Itoa(days)}}}
		if err := s.add(m); err != nil {
			t.Fatal(err)
		}
	}
	if err := s.forgetAddresses(now); err != nil {
		t.Fatal(err)
	}
	content, err := os.ReadFile(filepath.Join(folder, "matches.jsonl"))
	if err != nil || strings.Contains(string(content), "1.1.1.31") || !strings.Contains(string(content), "1.1.1.29") {
		t.Fatalf("%s, %v", content, err)
	}
	if all := s.all(); len(all) != 2 || all[0].Participants != nil || all[0].Countries[0] != "SE" {
		t.Fatalf("got %+v", all)
	}
}

func TestAHostThatDisappearsLeavesACutMatch(t *testing.T) {
	r, url, _, _ := startAdmin(t)
	r.limits.hostAway = 10 * time.Millisecond
	h, _, _ := host(t, url, "1.1.1.1")
	h.write(frame(kindMatch, 0, []byte(reportStart)))
	h.write(frame(kindMatch, 0, []byte(`{"map":"<script>"}`)))
	time.Sleep(50 * time.Millisecond)
	_ = h.conn.CloseNow()
	if all := waitForMatches(t, r, 1); all[0].End != endCut {
		t.Fatalf("got %+v", all)
	}
}

func TestTheGameCannotMakeUpAddresses(t *testing.T) {
	m, err := parseReport([]byte(strings.Replace(reportEnd, "{", `{"participants":[{"ip":"6.6.6.6"}],`, 1)))
	if err != nil || m.Participants != nil {
		t.Fatalf("got %+v, %v", m, err)
	}
}

func TestOnlySensibleReportsAreTaken(t *testing.T) {
	if _, err := parseReport([]byte(reportEnd)); err != nil {
		t.Fatal(err)
	}
	for _, change := range [][2]string{
		{`"steppe"`, `"<b>"`}, {`"won","seats"`, `"cut","seats"`}, {`600`, `-1`}, {`600`, `999999`}, {`"hard"`, `"robot"`},
		{`:12`, `:-12`}, {`"rifle"`, `"Rifle man"`}, {`"ukraine","version"`, `"","version"`}, {`0.1.0+`, `a b`},
	} {
		if _, err := parseReport([]byte(strings.Replace(reportEnd, change[0], change[1], 1))); err == nil {
			t.Errorf("%s was accepted", change[1])
		}
	}
	if _, err := parseReport([]byte(reportEnd + strings.Repeat(" ", maxReport))); err == nil {
		t.Error("a long report was accepted")
	}
}

func TestADamagedLineLosesOnlyThatMatch(t *testing.T) {
	folder := t.TempDir()
	path := filepath.Join(folder, "matches.jsonl")
	if err := os.WriteFile(path, []byte(`{"map":"a"}`+"\n"+`{"map":"b`), 0o600); err != nil {
		t.Fatal(err)
	}
	s, err := openMatches(folder)
	if err != nil {
		t.Fatal(err)
	}
	if err := s.add(match{Map: "c"}); err != nil {
		t.Fatal(err)
	}
	if s, err = openMatches(folder); err != nil || len(s.all()) != 2 || s.all()[1].Map != "c" {
		t.Fatalf("got %+v, %v", s.all(), err)
	}
}

func TestStatisticsAddUp(t *testing.T) {
	now := time.Date(2026, 12, 22, 12, 0, 0, 0, time.UTC)
	won, _ := parseReport([]byte(reportEnd))
	won.Started, won.Countries = now.Add(-time.Hour), []string{"NO", "SE", "SE"}
	cut := *won
	cut.End, cut.Seconds = endCut, 9000
	old := *won
	old.Started, old.Map = now.AddDate(0, 0, -100), "forest"
	other := *won
	other.Game = "sandbreaker"
	all := []match{old, *won, cut, other}

	s := summarize(all, now, 30, "ukraine")
	if s.Matches != 2 || s.Average != 600 || s.Players != 6 || len(s.Periods) != 30 || s.Periods[29] != (periodCount{"2026-12-22", 2}) {
		t.Fatalf("got %+v", s)
	}
	if len(s.Games) != 2 || !slices.Equal(s.Maps, []count{{"ukraine", "steppe", 2, 600}}) || s.Countries[0] != (count{Name: "SE", Count: 4}) ||
		!slices.Equal(s.Factions, []factionCount{{"ukraine", "ukraine", 2, 1, 1}}) || !slices.Equal(s.Setups, []count{{Name: "1+1", Count: 2}}) {
		t.Fatalf("got %+v", s)
	}
	s = summarize(all, now, 0, "")
	if s.Matches != 4 || len(s.Periods) != 4 || s.Periods[0].Period != "2026-09" {
		t.Fatalf("got %+v", s)
	}
	if empty, _ := json.Marshal(summarize(nil, now, 0, "")); strings.Contains(string(empty), "null") {
		t.Fatalf("the page needs lists, got %s", empty)
	}
}

func TestStatisticsNeedALogin(t *testing.T) {
	_, url, _, store := startAdmin(t)
	b := newBrowser(t, url)
	get := func(want int) {
		t.Helper()
		response, err := b.client.Get(b.url + "statistics?days=30")
		b.check(response, err, want)
	}
	get(http.StatusForbidden)
	b.post("password", `{"password":"`+testPassword+`"}`, http.StatusOK)
	get(http.StatusForbidden)
	newDevice(store).register(b, http.StatusOK)
	get(http.StatusOK)
}

func TestUnknownAddressesHaveNoCountry(t *testing.T) {
	var none *countryList
	if none.of("1.1.1.1") != unknownCountry {
		t.Fatal("a country without a list")
	}
	path := os.Getenv("COUNTRIES")
	if path == "" {
		return // the list is only in the image
	}
	list, err := openCountries(path)
	if err != nil {
		t.Fatal(err)
	}
	for ip, want := range map[string]string{"193.10.0.1": "SE", "2001:6b0::/64": "SE", "192.168.1.5": "", "nonsense": ""} {
		if got := list.of(ip); got != want {
			t.Errorf("%s is in %q, want %q", ip, got, want)
		}
	}
}
