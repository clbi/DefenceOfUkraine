package main

import (
	"slices"
	"strings"
	"sync/atomic"
	"time"
)

type counters struct {
	started time.Time
	rooms   atomic.Int64
	bytes   atomic.Int64
}

// relayStatus is what the admin page shows.
type relayStatus struct {
	Uptime      int64        `json:"uptimeSeconds"`
	Rooms       []roomStatus `json:"rooms"`
	MaxRooms    int          `json:"maxRooms"`
	Connections int          `json:"connections"`
	TotalRooms  int64        `json:"totalRooms"`
	TotalBytes  int64        `json:"totalBytes"`
}

type roomStatus struct {
	Code   string `json:"code"`
	Age    int64  `json:"ageSeconds"`
	Guests int    `json:"guests"`
	// Who is connected right now.
	Participants []participant `json:"participants"`
	// False while the host has lost the connection and may come back.
	HostHere bool  `json:"hostHere"`
	Bytes    int64 `json:"bytes"`
}

func (r *relay) status() relayStatus {
	r.mu.Lock()
	defer r.mu.Unlock()
	status := relayStatus{
		Uptime: seconds(time.Since(r.totals.started)), Rooms: []roomStatus{}, MaxRooms: r.limits.rooms,
		TotalRooms: r.totals.rooms.Load(), TotalBytes: r.totals.bytes.Load(),
	}
	for _, count := range r.conns {
		status.Connections += count
	}
	for _, room := range r.rooms {
		status.Rooms = append(status.Rooms, roomStatus{
			Code: room.code, Age: seconds(time.Since(room.opened)), Guests: len(room.guests),
			Participants: r.participants(room),
			HostHere:     room.host != nil, Bytes: room.bytes.Load(),
		})
	}
	slices.SortFunc(status.Rooms, func(a, b roomStatus) int { return strings.Compare(a.Code, b.Code) })
	return status
}

func seconds(d time.Duration) int64 { return int64(d / time.Second) }
