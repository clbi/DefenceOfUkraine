package main

import (
	"net/http"
	"net/netip"
	"strings"
	"sync"
	"time"
)

// limits keeps the relay useful for a few matches between friends and useless for anything else.
type limits struct {
	rooms        int // on the whole server
	roomsPerIP   int
	connsPerIP   int
	guestsInRoom int
	roomLifetime time.Duration
	// How long a room waits for a host whose connection broke. A match waits for 60 seconds.
	hostAway time.Duration
	// Wrong codes: this many at once, then one per interval.
	guesses       int
	guessInterval time.Duration
	// Traffic from one connection. The burst has room for a whole match state, which a player who
	// comes back after a crash needs.
	bytesPerSecond int
	burst          int
	maxMessage     int
	// Waiting packets for a receiver that is too slow.
	maxQueued int
	// Dead connections are noticed within these two together.
	pingInterval, pingTimeout time.Duration
}

var defaultLimits = limits{
	rooms:          100,
	roomsPerIP:     5,
	connsPerIP:     20,
	guestsInRoom:   8,
	roomLifetime:   12 * time.Hour,
	hostAway:       90 * time.Second,
	guesses:        20,
	guessInterval:  3 * time.Second,
	bytesPerSecond: 64 << 10,
	burst:          4 << 20,
	maxMessage:     4 << 20,
	maxQueued:      8 << 20,
	pingInterval:   4 * time.Second,
	pingTimeout:    8 * time.Second,
}

// bucket is a token bucket.
type bucket struct {
	tokens, size, perSecond float64
	last                    time.Time
}

func newBucket(size, perSecond float64) *bucket {
	return &bucket{tokens: size, size: size, perSecond: perSecond, last: time.Now()}
}

func (b *bucket) fill(now time.Time) {
	b.tokens = min(b.size, b.tokens+now.Sub(b.last).Seconds()*b.perSecond)
	b.last = now
}

// take uses tokens and returns how long the caller has to wait before it goes on.
func (b *bucket) take(amount int) time.Duration {
	b.fill(time.Now())
	b.tokens -= float64(amount)
	if b.tokens >= 0 {
		return 0
	}
	return time.Duration(-b.tokens / b.perSecond * float64(time.Second))
}

// guessGuard stops somebody from trying codes until one fits.
type guessGuard struct {
	mu      sync.Mutex
	limits  limits
	buckets map[string]*bucket
}

// blocked tells whether an address has used up its wrong codes.
func (g *guessGuard) blocked(ip string) bool {
	g.mu.Lock()
	defer g.mu.Unlock()
	b := g.buckets[ip]
	if b == nil {
		return false
	}
	b.fill(time.Now())
	return b.tokens < 1
}

func (g *guessGuard) wrong(ip string) {
	g.mu.Lock()
	defer g.mu.Unlock()
	now := time.Now()
	if len(g.buckets) > 10000 {
		for key, b := range g.buckets {
			if b.fill(now); b.tokens >= b.size {
				delete(g.buckets, key)
			}
		}
	}
	b := g.buckets[ip]
	if b == nil {
		b = newBucket(float64(g.limits.guesses), 1/g.limits.guessInterval.Seconds())
		g.buckets[ip] = b
	}
	b.take(1)
}

// Private networks, where a reverse proxy in front of the relay normally is.
const defaultTrustedProxies = "127.0.0.0/8,10.0.0.0/8,172.16.0.0/12,192.168.0.0/16,::1/128,fc00::/7"

func parsePrefixes(text string) ([]netip.Prefix, error) {
	var prefixes []netip.Prefix
	for part := range strings.SplitSeq(text, ",") {
		if part = strings.TrimSpace(part); part == "" || part == "none" {
			continue
		}
		prefix, err := netip.ParsePrefix(part)
		if err != nil {
			return nil, err
		}
		prefixes = append(prefixes, prefix)
	}
	return prefixes, nil
}

// Where Cloudflare connects from, https://www.cloudflare.com/ips/.
var cloudflare = func() []netip.Prefix {
	prefixes, err := parsePrefixes("103.21.244.0/22,103.22.200.0/22,103.31.4.0/22,104.16.0.0/13,104.24.0.0/14," +
		"108.162.192.0/18,131.0.72.0/22,141.101.64.0/18,162.158.0.0/15,172.64.0.0/13,173.245.48.0/20,188.114.96.0/20," +
		"190.93.240.0/20,197.234.240.0/22,198.41.128.0/17," +
		"2400:cb00::/32,2405:8100::/32,2405:b500::/32,2606:4700::/32,2803:f800::/32,2a06:98c0::/29,2c0f:f248::/32")
	if err != nil {
		panic(err)
	}
	return prefixes
}()

// clientIP finds the address of the player. X-Forwarded-For counts only as far as trusted proxies
// wrote it, from the right; everything before that could be made up. Behind Cloudflare the player
// is in a header of its own, also when the proxy in between knows nothing about Cloudflare. The
// header counts only when the request came from there, or through a tunnel on the own network.
func clientIP(r *http.Request, trusted []netip.Prefix) string {
	peer, err := netip.ParseAddrPort(r.RemoteAddr)
	if err != nil {
		return r.RemoteAddr
	}
	address := peer.Addr().Unmap()
	hops := strings.Split(strings.Join(r.Header.Values("X-Forwarded-For"), ","), ",")
	for i := len(hops) - 1; i >= 0 && isTrusted(address, trusted); i-- {
		hop, err := netip.ParseAddr(strings.TrimSpace(hops[i]))
		if err != nil {
			break
		}
		address = hop.Unmap()
	}
	if isTrusted(address, cloudflare) || isTrusted(address, trusted) {
		if player, err := netip.ParseAddr(r.Header.Get("CF-Connecting-IP")); err == nil {
			address = player.Unmap()
		}
	}
	if address.Is6() {
		// One home usually has a whole /64.
		if prefix, err := address.WithZone("").Prefix(64); err == nil {
			return prefix.String()
		}
	}
	return address.String()
}

func isTrusted(address netip.Addr, trusted []netip.Prefix) bool {
	for _, prefix := range trusted {
		if prefix.Contains(address) {
			return true
		}
	}
	return false
}
