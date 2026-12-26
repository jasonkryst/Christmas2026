# Deployment

How to run Holiday Party Night (currently the Christmas edition, North Pole Party Night) on your own Docker host.

The app is two containers: **app** (ASP.NET Core serving the API, WebSockets and the React app on port 8080) and **db** (Postgres 17 with a named volume). Nginx Proxy Manager (NPM) terminates HTTPS in front of it.

## 1. Get the files onto the Docker host

You only need `docker-compose.yml` and a `.env` file. The image comes from GitHub Container Registry.

```bash
mkdir -p ~/northpole && cd ~/northpole
curl -O https://raw.githubusercontent.com/jasonkryst/HolidayPartyNight/main/docker-compose.yml
curl -o .env https://raw.githubusercontent.com/jasonkryst/HolidayPartyNight/main/.env.example
nano .env   # set POSTGRES_PASSWORD, ADMIN_PASSWORD, optionally HOST_PIN, APP_PORT, GA_MEASUREMENT_ID and SEASON
```

> The image is published as `ghcr.io/jasonkryst/christmas2026`. It kept that name when the repo was renamed to HolidayPartyNight, so existing hosts keep working. The package is private by default if the repository is private. Either make the package public (GitHub → your profile → Packages → christmas2026 → Package settings → Change visibility), or log in on the host first:
> `echo <a PAT with read:packages> | docker login ghcr.io -u jasonkryst --password-stdin`

To build on the host instead of pulling, clone the repo and run `docker compose up -d --build`.

## 2. Start it

```bash
docker compose pull
docker compose up -d
docker compose logs -f app     # watch for "Seeded … starter content items" and "Now listening on: http://[::]:8080"
```

Check it with `curl http://localhost:8080/api/health`, which should return `{"status":"ok"}`.

If you left `ADMIN_PASSWORD` empty, the logs print a generated admin password once. Look for `Created admin 'admin' with generated password`.

## 3. Nginx Proxy Manager

Add a **Proxy Host**:

| Setting | Value |
|---|---|
| Domain Names | `party.yourdomain.com` (your subdomain) |
| Scheme | `http` |
| Forward Hostname / IP | IP of the Docker host (or the container name if NPM shares a Docker network with it) |
| Forward Port | `8080` (or your `APP_PORT`) |
| **Websockets Support** | **ON**. This is required, because the game runs over SignalR WebSockets. |
| Block Common Exploits | On |
| SSL tab | Request a new Let's Encrypt certificate, then turn on **Force SSL** and **HTTP/2 Support** |

Optional, under **Advanced → Custom Nginx Configuration**, which helps phones keep long-lived sockets open:

```nginx
proxy_read_timeout 3600s;
proxy_send_timeout 3600s;
```

The app trusts `X-Forwarded-For` and `X-Forwarded-Proto` from the proxy, so rate limits see real client IPs and links use `https`.

## 4. Before the party

- Open `https://party.yourdomain.com/admin`, log in, and set a **host PIN** under Settings if the URL is public.
- On the TV: open `/host`, click **Start a party** (this click also turns on sound), and use the **Full screen** button. Use the TV's own browser, or cast/HDMI from a laptop. Turn the volume up: every sound is synthesized live.
- Ask everyone to join the same Wi-Fi. Phones on mobile data work too; only the TV needs to see the room code.

## Updating

```bash
docker compose pull && docker compose up -d
```

Database migrations run automatically on startup. Note that restarting the app ends any party in progress, so don't update mid-game.

`latest` is the newest **release**. To pin or roll back, set `APP_TAG=1.2.3` (or `1.2`, which follows patch releases) in `.env`. `main` follows every merge, before it's released. See [ci-cd.md](ci-cd.md#image-tags-for-app_tag-in-env) for all the tags and how releases are cut.

## Backups

```bash
# backup
docker compose exec -T db pg_dump -U northpole northpole | gzip > northpole-$(date +%F).sql.gz
# restore into a fresh volume
gunzip -c northpole-2026-12-25.sql.gz | docker compose exec -T db psql -U northpole northpole
```

## Troubleshooting

| Symptom | Fix |
|---|---|
| Phones show "Reconnecting…" forever | Websockets Support is off in NPM, or a proxy is buffering. Turn it on, then reload the page. |
| TV is silent | Browsers block audio until a click. Click anywhere on the TV page once; a hint is shown until you do. Check "Music on/off" in the footer. |
| "That's not the right host PIN" | An admin can change or remove the PIN in /admin → Settings. |
| Admin keeps getting logged out after updates | The `keys` volume must persist. Don't `docker compose down -v`. |
| App container restarts in a loop | `docker compose logs app`. The usual cause is a wrong `POSTGRES_PASSWORD` after the db volume was already created with a different one. |

## Google Analytics (optional)

Set `GA_MEASUREMENT_ID=G-XXXXXXXXXX` in `.env` (from GA4: Admin → Data streams → your web stream), then `docker compose up -d` to recreate the app container. Leave it empty to turn analytics off. With it empty, no Google script loads and the CSP stays self-only.

What gets sent: page views with room codes removed (`/join/ABCD` becomes `/join`), and the events `party_created`, `player_joined`, `game_started` (game id, round, player count) and `party_finished` (games, player count). Names, notes, drawings and anything players type are never sent, and Google Signals and ad personalisation are off. An ID that doesn't look like `G-…` is ignored, and the app logs a warning.


## Pinning an edition (optional)

Leave `SEASON` empty and the app picks the edition from the calendar (Christmas from late November to Jan 6, Party Night the rest of the year), managed in Admin → Editions. Set `SEASON=party-night` (or `christmas`) to pin every new party to one edition, for a staging server or a test; the Editions page then becomes read-only. An unknown value is logged and ignored. See [editions.md](editions.md).
