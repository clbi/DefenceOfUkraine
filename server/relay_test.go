package main

import (
	"bytes"
	"context"
	"encoding/binary"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
	"time"

	"github.com/coder/websocket"
)

type player struct {
	t    *testing.T
	conn *websocket.Conn
}

func start(t *testing.T, change func(*limits)) (*relay, string) {
	l := defaultLimits
	if change != nil {
		change(&l)
	}
	proxies, err := parsePrefixes(defaultTrustedProxies)
	if err != nil {
		t.Fatal(err)
	}
	r := newRelay(l, proxies)
	server := httptest.NewServer(r)
	t.Cleanup(func() { r.shutDown(); server.Close() })
	return r, server.URL
}

func dial(t *testing.T, url, ip string) *player {
	t.Helper()
	ctx, cancel := context.WithTimeout(t.Context(), 5*time.Second)
	defer cancel()
	conn, _, err := websocket.Dial(ctx, url, &websocket.DialOptions{HTTPHeader: http.Header{"X-Forwarded-For": {ip}}})
	if err != nil {
		t.Fatal(err)
	}
	conn.SetReadLimit(-1)
	t.Cleanup(func() { _ = conn.CloseNow() })
	return &player{t, conn}
}

func (p *player) read() ([]byte, error) {
	ctx, cancel := context.WithTimeout(p.t.Context(), 5*time.Second)
	defer cancel()
	_, message, err := p.conn.Read(ctx)
	return message, err
}

func (p *player) expect(want []byte) {
	p.t.Helper()
	if got, err := p.read(); err != nil || !bytes.Equal(got, want) {
		p.t.Fatalf("got %q, %v, want %q", got, err, want)
	}
}

func (p *player) expectClose(want websocket.StatusCode) {
	p.t.Helper()
	for {
		if _, err := p.read(); err != nil {
			if got := websocket.CloseStatus(err); got != want {
				p.t.Fatalf("closed with %v (%v), want %v", got, err, want)
			}
			return
		}
	}
}

func (p *player) write(message []byte) {
	p.t.Helper()
	if err := p.conn.Write(p.t.Context(), websocket.MessageBinary, message); err != nil {
		p.t.Fatal(err)
	}
}

func host(t *testing.T, url, ip string) (p *player, code, secret string) {
	t.Helper()
	p = dial(t, url+"/v1/host", ip)
	greeting, err := p.read()
	if err != nil {
		t.Fatal(err)
	}
	code, secret, _ = strings.Cut(string(greeting), " ")
	if !isCode(code) || len(secret) < 20 {
		t.Fatalf("bad greeting %q", greeting)
	}
	return p, code, secret
}

// join enters a room and returns the guest and its number.
func join(t *testing.T, url, code string, host *player) (*player, uint16) {
	t.Helper()
	guest := dial(t, url+"/v1/join?code="+code, "2.2.2.2")
	guest.expect(nil)
	message, err := host.read()
	if err != nil || len(message) != 3 || message[0] != kindJoin {
		t.Fatalf("got %q, %v, want a join", message, err)
	}
	return guest, binary.LittleEndian.Uint16(message[1:])
}

func TestPacketsReachTheRightPlayer(t *testing.T) {
	_, url := start(t, nil)
	h, code, _ := host(t, url, "1.1.1.1")
	a, numberA := join(t, url, strings.ToLower(code), h)
	b, numberB := join(t, url, code, h)
	h.write(frame(kindData, numberB, []byte("for b")))
	h.write(frame(kindData, numberA, []byte("for a")))
	a.expect([]byte("for a"))
	b.expect([]byte("for b"))
	b.write([]byte("from b"))
	h.expect(frame(kindData, numberB, []byte("from b")))
	_ = a.conn.Close(websocket.StatusNormalClosure, "")
	h.expect(frame(kindLeave, numberA, nil))
}

func TestRoomsAreSeparate(t *testing.T) {
	_, url := start(t, nil)
	h1, code1, _ := host(t, url, "1.1.1.1")
	h2, code2, _ := host(t, url, "1.1.1.1")
	a, _ := join(t, url, code1, h1)
	b, numberB := join(t, url, code2, h2)
	h2.write(frame(kindData, numberB, []byte("two")))
	b.expect([]byte("two"))
	a.write([]byte("one"))
	h1.expect(frame(kindData, 0, []byte("one")))
}

func TestGuestSentAwayGetsTheLastPacket(t *testing.T) {
	_, url := start(t, nil)
	h, code, _ := host(t, url, "1.1.1.1")
	guest, number := join(t, url, code, h)
	h.write(frame(kindData, number, []byte("kicked")))
	h.write(frame(kindLeave, number, nil))
	guest.expect([]byte("kicked"))
	guest.expectClose(websocket.StatusNormalClosure)
}

func TestHostClosingEndsTheRoom(t *testing.T) {
	_, url := start(t, nil)
	h, code, _ := host(t, url, "1.1.1.1")
	guest, number := join(t, url, code, h)
	h.write(frame(kindData, number, []byte("bye")))
	_ = h.conn.Close(websocket.StatusNormalClosure, "")
	guest.expect([]byte("bye"))
	guest.expectClose(websocket.StatusNormalClosure)
	dial(t, url+"/v1/join?code="+code, "2.2.2.2").expectClose(closeNoRoom)
}

func TestHostReturnsAfterABrokenConnection(t *testing.T) {
	_, url := start(t, nil)
	h, code, secret := host(t, url, "1.1.1.1")
	guest, _ := join(t, url, code, h)
	_ = h.conn.CloseNow()
	guest.expectClose(closeHostAway)
	dial(t, url+"/v1/join?code="+code, "2.2.2.2").expectClose(closeHostAway)

	dial(t, url+"/v1/host?code="+code+"&secret="+strings.Repeat("X", 26), "3.3.3.3").expectClose(closeNoRoom)
	again := dial(t, url+"/v1/host?code="+code+"&secret="+secret, "1.1.1.1")
	again.expect([]byte(code + " " + secret))
	guest, number := join(t, url, code, again)
	again.write(frame(kindData, number, []byte("back")))
	guest.expect([]byte("back"))
}

func TestHostReturnsBeforeTheServerNoticed(t *testing.T) {
	r, url := start(t, nil)
	old, code, secret := host(t, url, "1.1.1.1")
	again := dial(t, url+"/v1/host?code="+code+"&secret="+secret, "1.1.1.1")
	again.expect([]byte(code + " " + secret))
	old.expectClose(websocket.StatusNormalClosure)
	time.Sleep(50 * time.Millisecond)
	r.mu.Lock()
	defer r.mu.Unlock()
	if r.rooms[code] == nil || r.rooms[code].host == nil {
		t.Fatal("the old connection took the room with it")
	}
}

func TestHostReturnsAfterTheServerRestarted(t *testing.T) {
	_, first := start(t, nil)
	_, code, secret := host(t, first, "1.1.1.1")
	_, second := start(t, nil)
	h := dial(t, second+"/v1/host?code="+code+"&secret="+secret, "1.1.1.1")
	h.expect([]byte(code + " " + secret))
	join(t, second, code, h)
}

func TestAbandonedAndOldRoomsClose(t *testing.T) {
	r, url := start(t, func(l *limits) { l.hostAway = 50 * time.Millisecond })
	h, _, _ := host(t, url, "1.1.1.1")
	_ = h.conn.CloseNow()
	waitForNoRooms(t, r)

	r, url = start(t, func(l *limits) { l.roomLifetime = 50 * time.Millisecond })
	h, _, _ = host(t, url, "1.1.1.1")
	h.expectClose(websocket.StatusNormalClosure)
	waitForNoRooms(t, r)
}

func waitForNoRooms(t *testing.T, r *relay) {
	t.Helper()
	for range 100 {
		r.mu.Lock()
		rooms, conns := len(r.rooms), len(r.conns)
		r.mu.Unlock()
		if rooms == 0 && conns == 0 {
			return
		}
		time.Sleep(20 * time.Millisecond)
	}
	t.Fatal("something is still open")
}

func TestGuessingCodesIsStopped(t *testing.T) {
	_, url := start(t, func(l *limits) { l.guesses = 3 })
	h, code, _ := host(t, url, "1.1.1.1")
	for range 3 {
		dial(t, url+"/v1/join?code=XXXXX", "6.6.6.6").expectClose(closeNoRoom)
	}
	dial(t, url+"/v1/join?code="+code, "6.6.6.6").expectClose(closeLimit)
	join(t, url, code, h) // somebody else still gets in
}

func TestLimitsOnRoomsAndConnections(t *testing.T) {
	_, url := start(t, func(l *limits) { l.rooms, l.roomsPerIP, l.connsPerIP, l.guestsInRoom = 3, 2, 3, 1 })
	h, code, _ := host(t, url, "1.1.1.1")
	host(t, url, "1.1.1.1")
	dial(t, url+"/v1/host", "1.1.1.1").expectClose(closeLimit)
	host(t, url, "3.3.3.3")
	dial(t, url+"/v1/host", "4.4.4.4").expectClose(closeLimit)
	join(t, url, code, h)
	dial(t, url+"/v1/join?code="+code, "2.2.2.2").expectClose(closeFull)
}

func TestTooMuchTrafficIsSlowedDown(t *testing.T) {
	_, url := start(t, func(l *limits) { l.burst, l.bytesPerSecond = 1000, 10000 })
	h, code, _ := host(t, url, "1.1.1.1")
	guest, number := join(t, url, code, h)
	began := time.Now()
	for range 6 {
		guest.write(make([]byte, 984))
	}
	for range 6 {
		h.expect(frame(kindData, number, make([]byte, 984)))
	}
	if took := time.Since(began); took < 400*time.Millisecond {
		t.Fatalf("6000 bytes passed in %v", took)
	}
}

func TestLargeStatePasses(t *testing.T) {
	_, url := start(t, nil)
	h, code, _ := host(t, url, "1.1.1.1")
	guest, number := join(t, url, code, h)
	state := bytes.Repeat([]byte("state"), 400_000)
	h.write(frame(kindData, number, state))
	guest.expect(state)
}

func TestOversizedMessageClosesTheConnection(t *testing.T) {
	_, url := start(t, func(l *limits) { l.maxMessage = 1000 })
	h, code, _ := host(t, url, "1.1.1.1")
	guest, number := join(t, url, code, h)
	_ = guest.conn.Write(t.Context(), websocket.MessageBinary, make([]byte, 2000))
	h.expect(frame(kindLeave, number, nil))
}

func TestBrowsersAreRefused(t *testing.T) {
	_, url := start(t, nil)
	_, response, err := websocket.Dial(t.Context(), url+"/v1/host", &websocket.DialOptions{
		HTTPHeader: http.Header{"Origin": {"https://example.com"}},
	})
	if err == nil || response.StatusCode != http.StatusForbidden {
		t.Fatalf("got %v, %v", response, err)
	}
}

func TestClientAddress(t *testing.T) {
	trusted, _ := parsePrefixes(defaultTrustedProxies)
	for _, test := range []struct{ remote, forwarded, want string }{
		{"8.8.8.8:1", "", "8.8.8.8"},
		{"8.8.8.8:1", "1.2.3.4", "8.8.8.8"}, // not from a proxy
		{"172.18.0.2:1", "1.2.3.4", "1.2.3.4"},
		{"172.18.0.2:1", "6.6.6.6, 1.2.3.4", "1.2.3.4"}, // the first part is made up
		{"172.18.0.2:1", "1.2.3.4, 192.168.1.5", "1.2.3.4"},
		{"172.18.0.2:1", "nonsense", "172.18.0.2"},
		{"[2001:db8:1:2:3::4]:1", "", "2001:db8:1:2::/64"},
	} {
		r := httptest.NewRequest("GET", "/", nil)
		r.RemoteAddr = test.remote
		if test.forwarded != "" {
			r.Header.Set("X-Forwarded-For", test.forwarded)
		}
		if got := clientIP(r, trusted); got != test.want {
			t.Errorf("%s via %q: got %s, want %s", test.remote, test.forwarded, got, test.want)
		}
	}
}

func TestPlayersBehindCloudflareAreToldApart(t *testing.T) {
	trusted, _ := parsePrefixes(defaultTrustedProxies)
	for _, test := range []struct{ remote, forwarded, header, want string }{
		{"192.168.1.5:1", "162.158.1.1", "5.5.5.5", "5.5.5.5"},          // Cloudflare, then a proxy at home
		{"192.168.1.5:1", "9.9.9.9, 162.158.1.1", "5.5.5.5", "5.5.5.5"}, // the proxy kept what it was told
		{"192.168.1.5:1", "2400:cb00::1", "2001:db8:1:2:3::4", "2001:db8:1:2::/64"},
		{"192.168.1.5:1", "192.168.1.6", "5.5.5.5", "5.5.5.5"}, // a tunnel
		{"192.168.1.5:1", "7.7.7.7", "5.5.5.5", "7.7.7.7"},     // a player who made the header up
		{"7.7.7.7:1", "", "5.5.5.5", "7.7.7.7"},
		{"192.168.1.5:1", "162.158.1.1", "", "162.158.1.1"},
	} {
		r := httptest.NewRequest("GET", "/", nil)
		r.RemoteAddr = test.remote
		r.Header.Set("X-Forwarded-For", test.forwarded)
		r.Header.Set("CF-Connecting-IP", test.header)
		if got := clientIP(r, trusted); got != test.want {
			t.Errorf("%+v: got %s", test, got)
		}
	}
}

func TestCodesAreRandomAndReadable(t *testing.T) {
	seen := map[string]bool{}
	for range 1000 {
		code := newCode()
		if !isCode(code) {
			t.Fatalf("bad code %q", code)
		}
		seen[code] = true
	}
	if len(seen) < 990 {
		t.Fatalf("only %d different codes", len(seen))
	}
}
