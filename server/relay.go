package main

import (
	"context"
	"crypto/rand"
	"crypto/subtle"
	"encoding/binary"
	"io"
	"log"
	"net/http"
	"net/netip"
	"strings"
	"sync"
	"sync/atomic"
	"time"

	"github.com/coder/websocket"
)

// The protocol, version 1. Every WebSocket message is binary.
//
//	GET /v1/host                         opens a room
//	GET /v1/host?code=C&secret=S         takes the room back after a broken connection
//	GET /v1/join?code=C                  enters a room as a guest
//
// The first message from the server is a greeting. For the host it is "CODE SECRET" as text, for a
// guest it is empty. After that:
//
//	host to server   kind, guest number (uint16), data
//	server to host   kind, guest number (uint16), data
//	guest to server  data
//	server to guest  data
//
// The server never looks at the data, except in reports about a match. It closes connections with one of the codes below.
const (
	kindData  = 0
	kindJoin  = 1 // to the host: a guest has come
	kindLeave = 2 // to the host: a guest has gone; from the host: send the guest away
	kindMatch = 3 // from the host: what is played, for the statistics; see matches.go
)

const (
	closeProtocol = websocket.StatusCode(4000)
	closeNoRoom   = websocket.StatusCode(4001)
	closeFull     = websocket.StatusCode(4002)
	closeLimit    = websocket.StatusCode(4003) // too much from this address, or from everyone
	closeHostAway = websocket.StatusCode(4004) // the host may come back, so try again
	closeByAdmin  = websocket.StatusCode(4005) // do not try again
)

// No vowels, so no words, and nothing that looks like something else.
const (
	codeLetters = "BCDFGHJKMNPQRSTVWXYZ23456789"
	codeLength  = 5
)

type relay struct {
	limits  limits
	proxies []netip.Prefix
	guesses guessGuard
	mux     *http.ServeMux
	context context.Context
	stop    context.CancelFunc

	mu    sync.Mutex
	rooms map[string]*room
	conns map[string]int // open connections per address
	// Codes of rooms that the admin closed, so that the host cannot take them back.
	banned map[string]time.Time
	totals counters

	matches   *matchStore // nil when there are no statistics
	countries *countryList
	reports   guessGuard // a stranger should not fill the statistics
}

type room struct {
	code   string
	secret string
	owner  string // address of the host
	opened time.Time
	bytes  atomic.Int64

	// The rest is protected by relay.mu.
	host      *peer // nil while the host is away
	guests    map[uint16]*peer
	nextGuest uint16
	match     *match // nil until the host has reported one
	reported  bool   // the match is over and saved
	expiry    *time.Timer
	lifetime  *time.Timer
}

func newRelay(l limits, proxies []netip.Prefix) *relay {
	ctx, cancel := context.WithCancel(context.Background())
	r := &relay{
		limits: l, proxies: proxies, mux: http.NewServeMux(), context: ctx, stop: cancel,
		guesses: guessGuard{limits: l, buckets: map[string]*bucket{}},
		rooms:   map[string]*room{}, conns: map[string]int{},
		banned: map[string]time.Time{},
	}
	r.totals.started = time.Now()
	r.reports = guessGuard{limits: limits{guesses: 30, guessInterval: 2 * time.Minute}, buckets: map[string]*bucket{}}
	r.mux.HandleFunc("GET /v1/host", r.withPeer(r.serveHost))
	r.mux.HandleFunc("GET /v1/join", r.withPeer(r.serveGuest))
	r.mux.HandleFunc("GET /healthz", func(w http.ResponseWriter, _ *http.Request) { _, _ = io.WriteString(w, "ok\n") })
	r.mux.HandleFunc("GET /{$}", func(w http.ResponseWriter, _ *http.Request) { _, _ = io.WriteString(w, "Sandbreaker relay\n") })
	return r
}

func (r *relay) ServeHTTP(w http.ResponseWriter, req *http.Request) { r.mux.ServeHTTP(w, req) }

// shutDown closes every connection. The games try again and find their rooms, see serveHost.
func (r *relay) shutDown() { r.stop() }

// withPeer opens the WebSocket and counts it.
func (r *relay) withPeer(serve func(*peer, *http.Request)) http.HandlerFunc {
	return func(w http.ResponseWriter, req *http.Request) {
		// Browsers send Origin and are refused unless it matches. The game sends none.
		conn, err := websocket.Accept(w, req, nil)
		if err != nil {
			return
		}
		conn.SetReadLimit(int64(r.limits.maxMessage))
		p := newPeer(r.context, conn, clientIP(req, r.proxies), r.limits)
		defer p.finish()

		r.mu.Lock()
		allowed := r.conns[p.ip] < r.limits.connsPerIP
		if allowed {
			r.conns[p.ip]++
		}
		r.mu.Unlock()
		if !allowed {
			p.close(closeLimit, "too many connections")
			return
		}
		defer func() {
			r.mu.Lock()
			defer r.mu.Unlock()
			if r.conns[p.ip]--; r.conns[p.ip] == 0 {
				delete(r.conns, p.ip)
			}
		}()
		serve(p, req)
	}
}

func (r *relay) serveHost(p *peer, req *http.Request) {
	query := req.URL.Query()
	room := r.takeRoom(p, normalize(query.Get("code")), query.Get("secret"))
	if room == nil {
		return
	}
	defer r.hostGone(room, p)
	for {
		message, err := p.read()
		if err != nil {
			return
		}
		if len(message) < 3 {
			p.close(closeProtocol, "short message")
			return
		}
		if message[0] == kindMatch {
			r.report(room, p, message[3:])
			continue
		}
		number := binary.LittleEndian.Uint16(message[1:])
		r.mu.Lock()
		guest := room.guests[number]
		if guest != nil && message[0] == kindLeave {
			delete(room.guests, number)
		}
		r.mu.Unlock()
		if guest == nil {
			continue // has just left
		}
		switch message[0] {
		case kindData:
			r.count(room, message)
			guest.send(message[3:])
		case kindLeave:
			guest.close(websocket.StatusNormalClosure, "")
		default:
			p.close(closeProtocol, "unknown kind")
			return
		}
	}
}

// takeRoom opens a new room for a host, or gives an old one back. After a restart the server knows
// no rooms, so a host who still has a code and a secret gets them again.
func (r *relay) takeRoom(p *peer, code, secret string) *room {
	r.mu.Lock()
	defer r.mu.Unlock()
	returning := isCode(code) && len(secret) >= 20 && len(secret) <= 64
	if _, banned := r.banned[code]; banned {
		p.close(closeByAdmin, "closed by the admin")
		return nil
	}
	if returning {
		if old := r.rooms[code]; old != nil {
			if subtle.ConstantTimeCompare([]byte(old.secret), []byte(secret)) != 1 {
				p.close(closeNoRoom, "not your room")
				return nil
			}
			if old.host != nil {
				// The game noticed the broken connection before the server did.
				old.host.close(websocket.StatusNormalClosure, "replaced")
				r.dropGuests(old, closeHostAway)
			}
			if old.expiry != nil {
				old.expiry.Stop()
				old.expiry = nil
			}
			old.host = p
			p.send([]byte(old.code + " " + old.secret))
			return old
		}
	}
	mine := 0
	for _, other := range r.rooms {
		if other.owner == p.ip {
			mine++
		}
	}
	if len(r.rooms) >= r.limits.rooms || mine >= r.limits.roomsPerIP {
		p.close(closeLimit, "too many rooms")
		return nil
	}
	if !returning {
		secret = rand.Text()
		for code = newCode(); r.isTaken(code); code = newCode() {
		}
	}
	created := &room{code: code, secret: secret, owner: p.ip, opened: time.Now(), host: p, guests: map[uint16]*peer{}}
	r.rooms[code] = created
	created.lifetime = time.AfterFunc(r.limits.roomLifetime, func() { r.closeRoom(created) })
	r.totals.rooms.Add(1)
	log.Printf("room opened, %d open", len(r.rooms))
	p.send([]byte(code + " " + secret))
	return created
}

func (r *relay) serveGuest(p *peer, req *http.Request) {
	if r.guesses.blocked(p.ip) {
		p.close(closeLimit, "too many wrong codes")
		return
	}
	code := normalize(req.URL.Query().Get("code"))
	r.mu.Lock()
	room := r.rooms[code]
	switch {
	case room == nil && r.isTaken(code):
		r.mu.Unlock()
		p.close(closeByAdmin, "closed by the admin")
		return
	case room == nil:
		r.mu.Unlock()
		r.guesses.wrong(p.ip)
		p.close(closeNoRoom, "no such room")
		return
	case room.host == nil:
		r.mu.Unlock()
		p.close(closeHostAway, "the host is away")
		return
	case len(room.guests) >= r.limits.guestsInRoom:
		r.mu.Unlock()
		p.close(closeFull, "the room is full")
		return
	}
	number := room.nextGuest
	for room.guests[number] != nil {
		number++
	}
	room.nextGuest = number + 1
	room.guests[number] = p
	p.send(nil)
	room.host.send(frame(kindJoin, number, nil))
	r.mu.Unlock()

	defer func() {
		r.mu.Lock()
		defer r.mu.Unlock()
		if room.guests[number] == p {
			delete(room.guests, number)
			if room.host != nil {
				room.host.send(frame(kindLeave, number, nil))
			}
		}
	}()
	for {
		message, err := p.read()
		if err != nil {
			return
		}
		r.count(room, message)
		packed := frame(kindData, number, message)
		r.mu.Lock()
		if room.guests[number] == p && room.host != nil {
			room.host.send(packed)
		}
		r.mu.Unlock()
	}
}

// hostGone ends the room when the host closed it, and otherwise keeps it for a while.
func (r *relay) hostGone(room *room, p *peer) {
	r.mu.Lock()
	if room.host != p {
		r.mu.Unlock()
		return
	}
	room.host = nil
	if !p.saidGoodbye() && r.rooms[room.code] == room {
		r.dropGuests(room, closeHostAway)
		room.expiry = time.AfterFunc(r.limits.hostAway, func() {
			r.mu.Lock()
			still := room.host == nil
			r.mu.Unlock()
			if still {
				r.closeRoom(room)
			}
		})
		r.mu.Unlock()
		return
	}
	r.mu.Unlock()
	r.closeRoom(room)
}

func (r *relay) closeRoom(room *room) {
	r.mu.Lock()
	defer r.mu.Unlock()
	if r.rooms[room.code] == room {
		r.endRoom(room, websocket.StatusNormalClosure)
	}
}

// closeForGood ends a room for the admin, and tells whether there was one.
func (r *relay) closeForGood(code string) bool {
	r.mu.Lock()
	defer r.mu.Unlock()
	room := r.rooms[code]
	if room == nil {
		return false
	}
	for old, since := range r.banned {
		if time.Since(since) > r.limits.roomLifetime {
			delete(r.banned, old)
		}
	}
	r.banned[code] = time.Now()
	r.endRoom(room, closeByAdmin)
	return true
}

// isTaken needs relay.mu. A code that the admin closed is not given to anybody else.
func (r *relay) isTaken(code string) bool {
	_, banned := r.banned[code]
	return banned || r.rooms[code] != nil
}

func (r *relay) count(room *room, message []byte) {
	room.bytes.Add(int64(len(message)))
	r.totals.bytes.Add(int64(len(message)))
}

// endRoom needs relay.mu.
func (r *relay) endRoom(room *room, reason websocket.StatusCode) {
	r.saveMatch(room)
	delete(r.rooms, room.code)
	room.lifetime.Stop()
	r.dropGuests(room, reason)
	if room.host != nil {
		room.host.close(reason, "the room has closed")
	}
	log.Printf("room closed after %s, %d open", time.Since(room.opened).Round(time.Second), len(r.rooms))
}

// dropGuests needs relay.mu.
func (r *relay) dropGuests(room *room, code websocket.StatusCode) {
	for number, guest := range room.guests {
		guest.close(code, "")
		delete(room.guests, number)
	}
}

func frame(kind byte, guest uint16, data []byte) []byte {
	packed := make([]byte, 3+len(data))
	packed[0] = kind
	binary.LittleEndian.PutUint16(packed[1:], guest)
	copy(packed[3:], data)
	return packed
}

func newCode() string {
	random := make([]byte, codeLength)
	code := make([]byte, 0, codeLength)
	for len(code) < codeLength {
		_, _ = rand.Read(random)
		for _, b := range random {
			// Values above the last whole multiple would favor the first letters.
			if int(b) < 256/len(codeLetters)*len(codeLetters) && len(code) < codeLength {
				code = append(code, codeLetters[int(b)%len(codeLetters)])
			}
		}
	}
	return string(code)
}

func isCode(code string) bool {
	return len(code) == codeLength && strings.Trim(code, codeLetters) == ""
}

func normalize(code string) string { return strings.ToUpper(strings.TrimSpace(code)) }
