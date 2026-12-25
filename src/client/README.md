# North Pole Party Night — client

React + Vite + TypeScript. See the root [README](../../README.md) and [docs/architecture.md](../../docs/architecture.md).

```bash
npm install
npm run dev     # http://localhost:5173, proxies /api and /hub to the API on :5080 (override with API_URL)
npm run build   # typecheck + production build into dist/ (the Docker image copies it into the API's wwwroot)
npm run lint
```

- `src/pages` — routes: home, `/join/:code` (phone), `/host` (TV), `/hall-of-fame`
- `src/host`, `src/player` — the TV stage and the phone controller
- `src/games` — one file per game with its `Host` (TV) and `Player` (phone) views; register in `games/index.ts`
- `src/admin` — the admin panel (lazy-loaded)
- `src/lib` — SignalR hook, server clock, sound engine, storage, API helper
- `src/styles` — design tokens and stylesheets
