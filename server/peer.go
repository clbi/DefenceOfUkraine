package main

import (
	"context"
	"errors"
	"sync"
	"time"

	"github.com/coder/websocket"
)

// peer is one connection. Any goroutine may send to it or close it.
type peer struct {
	conn    *websocket.Conn
	ip      string
	limits  limits
	context context.Context
	cancel  context.CancelFunc
	traffic *bucket // only used by read
	done    chan struct{}

	mu      sync.Mutex
	queue   [][]byte
	queued  int
	wake    chan struct{}
	closing bool
	code    websocket.StatusCode
	reason  string
	goodbye bool
}

func newPeer(parent context.Context, conn *websocket.Conn, ip string, l limits) *peer {
	ctx, cancel := context.WithCancel(parent)
	p := &peer{
		conn: conn, ip: ip, limits: l, context: ctx, cancel: cancel,
		traffic: newBucket(float64(l.burst), float64(l.bytesPerSecond)),
		done:    make(chan struct{}), wake: make(chan struct{}, 1),
	}
	go p.write()
	go p.watch()
	return p
}

// read waits for the next message, and slows a sender down that goes over the limit.
func (p *peer) read() ([]byte, error) {
	_, message, err := p.conn.Read(p.context)
	if err != nil {
		if websocket.CloseStatus(err) == websocket.StatusNormalClosure {
			p.mu.Lock()
			p.goodbye = true
			p.mu.Unlock()
		}
		return nil, err
	}
	if wait := p.traffic.take(len(message) + 16); wait > 0 {
		select {
		case <-time.After(wait):
		case <-p.context.Done():
			return nil, p.context.Err()
		}
	}
	return message, nil
}

// saidGoodbye tells whether the other side closed the connection on purpose.
func (p *peer) saidGoodbye() bool {
	p.mu.Lock()
	defer p.mu.Unlock()
	return p.goodbye
}

// send queues a message and never waits.
func (p *peer) send(message []byte) {
	p.mu.Lock()
	defer p.mu.Unlock()
	if p.closing {
		return
	}
	if p.queued+len(message) > p.limits.maxQueued {
		p.queue = nil
		p.closing, p.code, p.reason = true, closeLimit, "too slow"
	} else {
		p.queue = append(p.queue, message)
		p.queued += len(message)
	}
	p.signal()
}

// close ends the connection after everything already queued has been sent.
func (p *peer) close(code websocket.StatusCode, reason string) {
	p.mu.Lock()
	defer p.mu.Unlock()
	if !p.closing {
		p.closing, p.code, p.reason = true, code, reason
		p.signal()
	}
}

func (p *peer) signal() {
	select {
	case p.wake <- struct{}{}:
	default:
	}
}

// finish waits for the last messages when the handler is done with the connection.
func (p *peer) finish() {
	p.close(websocket.StatusNormalClosure, "")
	select {
	case <-p.done:
	case <-time.After(5 * time.Second):
	}
	p.cancel()
	_ = p.conn.CloseNow()
}

func (p *peer) write() {
	defer close(p.done)
	defer p.cancel()
	for {
		p.mu.Lock()
		queue, closing := p.queue, p.closing
		p.queue, p.queued = nil, 0
		p.mu.Unlock()
		for _, message := range queue {
			ctx, cancel := context.WithTimeout(p.context, p.limits.pingInterval+p.limits.pingTimeout)
			err := p.conn.Write(ctx, websocket.MessageBinary, message)
			cancel()
			if err != nil {
				_ = p.conn.CloseNow()
				return
			}
		}
		if closing && len(queue) == 0 {
			_ = p.conn.Close(p.code, p.reason)
			return
		}
		if closing {
			continue
		}
		select {
		case <-p.wake:
		case <-p.context.Done():
			// The server stops, or the reader has given up.
			_ = p.conn.Close(websocket.StatusGoingAway, "")
			return
		}
	}
}

// watch notices a connection that is dead without having been closed.
func (p *peer) watch() {
	ticker := time.NewTicker(p.limits.pingInterval)
	defer ticker.Stop()
	for {
		select {
		case <-ticker.C:
		case <-p.done:
			return
		case <-p.context.Done():
			return
		}
		ctx, cancel := context.WithTimeout(p.context, p.limits.pingTimeout)
		err := p.conn.Ping(ctx)
		cancel()
		if errors.Is(err, context.DeadlineExceeded) {
			_ = p.conn.CloseNow()
			p.cancel()
			return
		}
	}
}
