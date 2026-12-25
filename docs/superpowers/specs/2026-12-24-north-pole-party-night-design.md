# North Pole Party Night — Design

Date: 2026-12-24 · Status: approved (conversation with owner, 23:27 CST)

## Intent

An original, holiday-themed multiplayer party game for up to 10 friends and
family members playing **together in one room on Christmas Day 2026**. A big TV
(77", surround sound) is the shared stage; everyone's phone is their private
controller. Youngest player is ~10, so all content is family-friendly and
readable by a 10-year-old. It should be easy to extend in future years.

## Goals

- TV "host screen" shows a room code + QR, prompts, timers, reveals,
  scoreboard, and plays sound effects / optional music.
- Phones join with room code + name + avatar; see only what they need.
- Several distinct mini-games ("rounds") chained into one party, with points.
- Persist games, room codes, players, names, rounds, and scores.
- Content (prompts/questions) lives in the database and is editable via an
  admin interface with real admin logins.
- Desktop- and mobile-friendly.
- Deployed via Docker behind Nginx Proxy Manager (HTTPS, own subdomain).
- Structured, organized codebase; games are plugins.

## Non-goals (for this version)

- Player user accounts (players are anonymous per game).
- Content moderation of player-typed text.
- More than 10 players; multiple simultaneous huge events.
- Surviving a server restart mid-game (rooms are in memory; history is in DB).

## Anti-goals

- Anything that feels like a clone of a specific existing commercial game.
- Requiring every player to install something.
- Reading-heavy or adult content.

## Roles

| Role | How | Can |
|------|-----|-----|
| Admin | username/password login (cookie session). First admin from env vars. | Manage content, view game history, manage admins, set host PIN |
| Host | Whoever opens "Host a party" on the TV; must enter host PIN if one is set | Create a room; the TV becomes the stage |
| Head Elf | First player to join a room (transfers if they leave) | Choose rounds, start game, advance/skip |
| Player | Room code + name + avatar | Play |

"Same room" validation: the room code exists only on the TV screen, so you
have to be looking at the TV to join.

## Approaches considered

1. **Single app container (ASP.NET Core serves the built React SPA) + Postgres container** — chosen. One port to proxy in NPM, same-origin SignalR (no CORS), simplest deploy.
2. Separate frontend (nginx) and backend containers — two proxy hosts or path routing, CORS/config overhead, no benefit at 10 players.
3. SQLite instead of Postgres — workable, but owner prefers a dedicated DB container and admin editing alongside live play suits Postgres.

## Architecture (decided)

- Backend: .NET 10, ASP.NET Core, SignalR (WebSockets), EF Core + Npgsql, Postgres 17.
- Frontend: React + Vite + TypeScript, react-router.
- Images on GitHub Container Registry via GitHub Actions.
- Server-authoritative game state, held in memory per room; each mutation
  marks the room dirty; a 10 Hz ticker advances timers and broadcasts
  per-recipient view snapshots (host view + each player's view). Clients are
  pure renderers of the latest snapshot → reconnects are trivial.
- High-frequency drawing strokes are relayed as ephemeral events (and kept in
  the round state for reconnecting TVs).
- Persistence writes go through a background queue so the game loop never
  waits on the database.
- Content seeded from embedded JSON on first start; DB is source of truth after.

## Games (builder's creative license)

Each is an `IGameModule` on the server + Host/Player React views. Planned
(priority order for build): Reindeer Quiz (speed multiple choice incl. emoji
puzzles), Naughty or Nice (majority "most likely to" vote), Fibbing Elves
(bluffing), Merry Minds (match the herd), Cocoa Estimates (closest number),
Snowball Showdown (tap race), Sketchy Santa (draw & guess). Build as many as
time allows; at least five.

## Sound

Synthesized in the browser with the Web Audio API (no licensed assets):
sleigh bells, ticks, buzzer, fanfare, pops, drumroll; optional background loop
of public-domain carol melodies. Plays on the TV only; phones vibrate.

## Left to the builder

Visual design, exact scoring numbers, timer lengths, content, file layout,
tests, docs, CI, backlog issues.
