# The relay server

Lets friends play from home without opening ports. The host of a match gets a room code from this server and the others type it. Every computer connects outwards to the server, which passes the packets on. Matches on a local network do not need it.

It is one small Go program without a database, with an admin page, for both Sandbreaker and Defence of Ukraine. A match uses a few kilobytes per second, and 64 MB of memory is plenty.

## Run it

You need a machine with Docker, such as a small VM or LXC container in Proxmox (for LXC, turn on *Nesting*). The game looks for the server at `wss://dou.tootit.se`, which means port 443 with a valid certificate.

```sh
mkdir relay && cd relay
curl -fsSLO https://raw.githubusercontent.com/clbi/Sandbreaker/main/server/compose.yml
(umask 077; echo "RELAY_ADMIN_PASSWORD=$(openssl rand -hex 16)" > .env)
cat .env
```

The last two lines make the password for the first login to the [admin page](#the-admin-page) and show it. The file stays on your server and must not go into git.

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

## The admin page

`https://dou.tootit.se/dou-admin` shows the state of the server and the open rooms, and can close a room.

**Log in right after the first start.** Type the password from `.env`, then register a passkey. The password opens nothing else, and it stops working as soon as the passkey exists. After that the passkey is the only way in. Add a second one on another device from the page, in case you lose the first.

A room that you close stays closed: its host and players cannot reconnect to it, though the host can open a new room. Players on the host's own network play on.

**If you lose all passkeys**, this forgets them, and the password works for one more registration:

```sh
docker compose stop relay
docker compose run --rm relay -reset-admin
docker compose up -d
```

The passkeys are in the volume `relay`. Deleting it has the same effect, so do the first login again at once if you ever do. If the page is missing, `docker compose logs relay` says why.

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
| `RELAY_ADMIN_PASSWORD` | none | At least 12 characters. For the first login only. Without it there is no admin page. |
| `RELAY_ADMIN_ORIGIN` | `https://dou.tootit.se` | The address in the browser. Passkeys are tied to it, so changing the host name makes them useless. |
| `RELAY_DATA` | `/data` | Folder for the passkeys. |

## What strangers can do with it

The server is open: the game is public, so a password in it would not be a secret. Instead it is of little use for anything but this game. `limits.go` has the numbers:

- A few rooms and connections per address, and a cap for the whole server.
- Each connection is slowed down to 64 kB per second after a first burst.
- Wrong room codes are limited per address, and there are 17 million codes.
- A room closes when its host leaves, and after 12 hours at the latest.
- Web pages cannot connect to rooms, and nothing about players or matches is stored. The log only says when rooms open and close, and when somebody logs in as admin.

The server can read what passes through it, such as chat. Between the players and the server it is encrypted by HTTPS.

## Change it

`relay.go` describes the protocol. The game's side is in `src/Sandbreaker.Net/Relay`. To try both on one computer:

```sh
go test ./...
go run .
```

With the admin page, at http://localhost:8080/dou-admin:

```sh
RELAY_ADMIN_PASSWORD=only-for-testing RELAY_ADMIN_ORIGIN=http://localhost:8080 RELAY_DATA=/tmp go run .
```

Then set `"RelayServer": "ws://localhost:8080"` in the game's `settings.json`. It is in `%APPDATA%\Godot\app_userdata\Sandbreaker` on Windows.

The tests of the game start this server too, if Go is installed.
