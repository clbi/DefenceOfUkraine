# The relay server

Lets friends play from home without opening ports. The host of a match gets a room code from this server and the others type it. Every computer connects outwards to the server, which passes the packets on. Matches on a local network do not need it.

It is one small Go program without a database, with an admin page, for both Sandbreaker and Defence of Ukraine. A match uses a few kilobytes per second, and 64 MB of memory is plenty.

## Run it

You need a machine with Docker, such as a small VM or LXC container in Proxmox (for LXC, turn on *Nesting*). The game looks for the server at `wss://dou.tootit.se`, which means port 443 with a valid certificate.

```sh
mkdir relay && cd relay
curl -fsSLO https://raw.githubusercontent.com/clbi/DefenceOfUkraine/main/server/compose.yml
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

**Cloudflare** in front works too. The server knows its addresses and finds the real address of each player in the header that Cloudflare adds.

### Without Docker

Proxmox can make a container straight from the image `ghcr.io/clbi/sandbreaker-relay:latest`. What the compose file otherwise takes care of:

- Start `/relay` as user and group 65534.
- Set `RELAY_ADMIN_PASSWORD` in the environment. See [Settings](#settings) for the others.
- Give the container a volume of its own at `/data`, which user 65534 can write to. **It has to survive an update.** Without it the passkeys are gone afterwards, and the password works again.

## Check it

`https://dou.tootit.se/healthz` should answer `ok` from outside your home. Then host a game: the lobby shows a room code at the bottom. If it says "None right now", the game cannot reach the server.

## The admin page

`https://dou.tootit.se/dou-admin` shows the state of the server and the open rooms with the country and IP address of each player, can close a room, and has [statistics](#statistics).

**Log in right after the first start.** Type the password from `.env`, then register a passkey. The password opens nothing else, and it stops working as soon as the passkey exists. After that the passkey is the only way in. Add a second one on another device from the page, in case you lose the first.

A room that you close stays closed: its host and players cannot reconnect to it, though the host can open a new room. Players on the host's own network play on.

**If you lose all passkeys**, this forgets them, and the password works for one more registration:

```sh
docker compose stop relay
docker compose run --rm relay -reset-admin
docker compose up -d
```

Without Docker, stop the container, delete `passkeys.json` from its `/data`, and start it again.

The passkeys are in the volume `relay`. Deleting it has the same effect, so do the first login again at once if you ever do. If the page is missing, `docker compose logs relay` says why.

### Statistics

The page shows how many matches were played with a room code, on which maps, with which sides and units, how long they took, how they ended, and which countries the players were in. The game of the host reports this; `matches.go` has the details. Matches against the computer only, and on a local network without a player from outside, are not reported.

The latest matches also show the IP address of each player who used the server. Addresses are personal data, so they are only shown to the admin, and the server deletes them from its file 30 days after the match. Of an IPv6 address it keeps only the part that belongs to the home (`/64`). Names are never saved. The country is looked up in a list inside the image ([user-country](https://github.com/sapics/ip-location-db), public domain), so no address is sent to anybody for that. It is a good guess, and wrong for players with a VPN. Players in the same home as the server may show up as "Unknown".

The newest 10,000 matches are kept in `matches.jsonl` in the volume `relay`, one line of JSON each. `docker compose cp relay:/data/matches.jsonl .` gets a copy, with the addresses of the last 30 days in it. Without Docker, copy it from `/data`.

## Update it

```sh
docker compose pull && docker compose up -d
```

Without Docker, make the container again from the new image, with the same settings and the same `/data`. Afterwards `/dou-admin` should ask for the passkey. If it asks for a password, `/data` was lost, so register a passkey at once.

Matches in progress stop for a few seconds and go on by themselves.

## Settings

| Variable | Default | |
|---|---|---|
| `RELAY_LISTEN` | `:8080` | Address and port to listen on. |
| `RELAY_TRUSTED_PROXIES` | private networks | Comma list of networks whose `X-Forwarded-For` is believed, or `none`. |
| `RELAY_ADMIN_PASSWORD` | none | At least 12 characters. For the first login only. Without it there is no admin page and no statistics. |
| `RELAY_ADMIN_ORIGIN` | `https://dou.tootit.se` | The address in the browser. Passkeys are tied to it, so changing the host name makes them useless. |
| `RELAY_DATA` | `/data` | Folder for the passkeys and the statistics. |
| `RELAY_COUNTRIES` | `/countries.mmdb` | List of which country an address belongs to. |

## What strangers can do with it

The server is open: the game is public, so a password in it would not be a secret. Instead it is of little use for anything but this game. `limits.go` has the numbers:

- A few rooms and connections per address, and a cap for the whole server.
- Each connection is slowed down to 64 kB per second after a first burst.
- Reports for the statistics are checked and limited per address. Somebody who tries can still add made-up matches.
- Wrong room codes are limited per address, and there are 17 million codes.
- A room closes when its host leaves, and after 12 hours at the latest.
- Web pages cannot connect to rooms, and no name or chat is stored, only the [statistics](#statistics), with IP addresses for 30 days. The log only says when rooms open and close, and when somebody logs in as admin.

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

The image downloads the list of countries when it is built. To have it here too, get `user-country.mmdb` with the address in the `Dockerfile` and set `RELAY_COUNTRIES` to it.

Then set `"RelayServer": "ws://localhost:8080"` in the game's `settings.json`. It is in `%APPDATA%\Godot\app_userdata\Sandbreaker` on Windows.

The tests of the game start this server too, if Go is installed.
