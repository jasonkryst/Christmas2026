# Security review (Christmas morning, 2026-12-25)

A review of the whole app against the OWASP Top 10 (2021), plus a dependency audit. The app is a small family-party site behind Nginx Proxy Manager (NPM), so the threat model is a stranger who finds the URL, not a determined attacker.

## Fixed in this review

| Risk | OWASP | Finding | Fix |
|---|---|---|---|
| Medium | A05 Security Misconfiguration | No browser security headers. | Every response now carries a strict CSP (own scripts, styles and WebSocket only; `frame-ancestors 'self'`), plus `nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy`, `Permissions-Policy` and `COOP`. HSTS is sent on HTTPS outside development. All pages were loaded under the CSP with no violations. |
| Medium | A07 Identification and Authentication Failures | `X-Forwarded-For` was trusted from any address. The app port is published, so a client reaching it directly could fake its IP and get past the login, PIN and room-creation rate limits. | Forwarded headers are now trusted only from private, Docker and loopback networks, which is where NPM connects from. |
| Medium | A04 Insecure Design | The SignalR hub had no throttling. Room codes (331,776 possibilities) could be guessed through the hub, even though the REST lookup is limited. | At most 20 failed joins per minute per IP (`HubGuard`). |
| Low | A04 Insecure Design | One phone could flood a room with in-game messages. | A token bucket per connection: 40 messages per second, burst 80. Gameplay peaks at about 20 per second (drawing strokes). |

## Reviewed and fine

- **A01 Broken Access Control.** All `/api/admin/*` routes except login need the admin cookie. Head Elf actions check the caller is the Head Elf. A player can only act as their own seat (the hub maps connection → player). The TV needs its 128-bit host token. Phones rejoin with a 128-bit token compared in constant time.
- **A02 Cryptographic Failures.** Admin passwords and the host PIN use ASP.NET Core's PBKDF2 `PasswordHasher`. The admin cookie is `HttpOnly`, `SameSite=Strict`, and `Secure` over HTTPS. Data-protection keys persist on a volume. Tokens come from `RandomNumberGenerator`.
- **A03 Injection.** There is no raw SQL (EF Core, parameterised everywhere). React escapes all user text (names, notes, clues, answers). The only `dangerouslySetInnerHTML` is the QR code SVG generated locally from the join URL. The admin TV preview accepts messages only from the same origin.
- **A04 Insecure Design.** Input is bounded everywhere: names are 16 characters, notes 80 (with a cooldown), drawings capped in strokes and points, imports at most 2,000 items, SignalR messages at most 64 KB. Reactions are rate-limited.
- **A06 Vulnerable and Outdated Components.** `npm audit`: 0 vulnerabilities. `dotnet list package --vulnerable --include-transitive`: none. Dependabot is enabled; the .NET 11 image bumps (#13, #15) are deliberately on hold until the app targets net11.0.
- **A08 Software and Data Integrity Failures.** CI builds the image from the repository; there is no CDN code (no external scripts or fonts).
- **A09 Security Logging and Monitoring Failures.** Joins, room lifecycle and failures are logged. Game history is kept in Postgres.
- **A10 Server-Side Request Forgery.** The server makes no outbound requests.
- **Container.** The image runs as the non-root `app` user. Postgres is not published to the host. Compose refuses to start without `POSTGRES_PASSWORD`.

## Google Analytics (optional, added 2026-12-25)

Off unless `GA_MEASUREMENT_ID` is set. When it's on, the CSP adds only Google's documented GA4 hosts: `https://*.googletagmanager.com` for scripts, and `*.google-analytics.com`, `*.analytics.google.com` and `*.googletagmanager.com` for connections and images. The ID must match `^G-[A-Z0-9]{4,20}$` on the server and again on the client before it's used in a script URL. Page paths are scrubbed so room codes never reach Google, and no names or typed text are sent. The snippet is set up from the app's own bundle, not an inline script, so `script-src` still needs no `'unsafe-inline'`.

## Recommendations (not code changes)

1. **Use a host PIN of 6 or more characters.** Even rate-limited (10 tries per minute per IP), a 3-digit PIN falls in under two hours.
2. **Don't expose the app port to the internet.** Only NPM should reach it: firewall port 8080, or bind it to the LAN or Docker network.
3. **Set `ADMIN_PASSWORD` in `.env`.** Otherwise a generated password is printed in the container log on first start.
4. **Snapshots hold seat tokens.** `room_snapshots` stores player and host tokens so parties survive restarts. They are only useful while a party is live (rooms expire after 8 hours idle). Keep database backups private.

## OWASP ZAP baseline scan (2026-12-25)

Run against the production Docker image (`docker build`, served on a local port):

```sh
docker run --rm -t ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t http://host.docker.internal:5081
```

Result: **0 failures, 63 passes, 5 warnings**, all reviewed and accepted:

| Warning | Risk | Decision |
| --- | --- | --- |
| CSP: `style-src 'unsafe-inline'` | Medium | Kept. React sets inline styles for live values (ticker speed, timers, tilts). Injecting a style would first need an HTML injection, which React's escaping prevents, and `script-src` stays strict. |
| Cross-Origin-Embedder/Resource-Policy missing | Low | Not needed: the app uses no cross-origin isolation features (SharedArrayBuffer etc.) and loads nothing from other origins. |
| Suspicious comments | Info | False positive: the `/admin` link text inside minified JavaScript. |
| Storable and cacheable content | Info | Expected for the static client files. |
| Modern web application | Info | Informational only. |

Re-run it against your own host after deploying: `zap-baseline.py -t https://your-party-host`.
