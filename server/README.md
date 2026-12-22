# The relay server

Lets friends play from home without opening ports. The host of a match gets a room code from this server and the others type it. Every computer connects outwards to the server, which passes the packets on. Matches on a local network do not need it.

It is one small Go program without a database, for both Sandbreaker and Defence of Ukraine. A match uses a few kilobytes per second, and 64 MB of memory is plenty.

## Run it

You need a machine with Docker, such as a small VM or LXC container in Proxmox (for LXC, turn on *Nesting*). The game looks for the server at `wss://dou.tootit.se`, which means port 443 with a valid certificate.

```sh
mkdir relay && cd relay
curl -fsSLO https://raw.githubusercontent.com/clbi/Sandbreaker/main/server/compose.yml
```

**If you already have a reverse proxy** that receives port 443:

```sh
docker compose up -d
```

Then point `dou.tootit.se` in the proxy to port 8080 on this machine, with WebSockets on:

- Nginx Proxy Manager: scheme `http`, switch on *Websockets Support*, and choose a certificate on the SSL tab.
- Caddy: `reverse_proxy <address>:8080`. Traefik: an ordinary HTTP service. Both handle WebSockets by themselves.

Do not forward port 8080 in the router.

**If nothing receives port 443 yet**, forward TCP 80 and 443 in the router to this machine and start the server together with Caddy, which gets a certificate by itself:

```sh
docker compose --profile https up -d
```

## Check it

`https://dou.tootit.se/healthz` should answer `ok` from outside your home. Then host a game: the lobby shows a room code at the bottom. If it says "None right now", the game cannot reach the server.

## Update it

```sh
docker compose pull && docker compose up -d
```

Matches in progress stop for a few seconds and go on by themselves.

## Settings

| Variable | Default | |
|---|---|---|
| `RELAY_LISTEN` | `:8080` | Address and port to listen on. |
| `RELAY_TRUSTED_PROXIES` | private networks | Comma list of networks whose `X-Forwarded-For` is believed, or `none`. |

## What strangers can do with it

The server is open: the game is public, so a password in it would not be a secret. Instead it is of little use for anything but this game. `limits.go` has the numbers:

- A few rooms and connections per address, and a cap for the whole server.
- Each connection is slowed down to 64 kB per second after a first burst.
- Wrong room codes are limited per address, and there are 17 million codes.
- A room closes when its host leaves, and after 12 hours at the latest.
- Browsers are refused, and nothing is stored. The log only says when rooms open and close.

The server can read what passes through it, such as chat. Between the players and the server it is encrypted by HTTPS.

## Change it

`relay.go` describes the protocol. The game's side is in `src/Sandbreaker.Net/Relay`. To try both on one computer:

```sh
go test ./...
go run .
```

Then set `"RelayServer": "ws://localhost:8080"` in the game's `settings.json`. It is in `%APPDATA%\Godot\app_userdata\Sandbreaker` on Windows.

The tests of the game start this server too, if Go is installed.
