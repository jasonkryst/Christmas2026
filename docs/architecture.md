# Architecture

```
 ┌──────────── TV browser (/host) ───────────┐      ┌──── phone browser (/join/CODE) ────┐
 │ HostStage → GAMES[id].Host                 │      │ PlayerController → GAMES[id].Player │
 │ sound engine (Web Audio)                   │      │ haptics                             │
 └───────────────▲──────────────┬─────────────┘      └──────────▲───────────┬──────────────┘
         "state" │ "events"     │ HostAdvance          "state"  │           │ Act / Command
                 │              ▼                                │           ▼
 ┌──────────────────────────── ASP.NET Core (one container) ───────────────────────────────┐
 │  GameHub (SignalR /hub)  ──►  RoomManager ──► Room ──► GameModule (current round)       │
 │        ▲                                       │  ▲                                      │
 │        │ snapshots (20 Hz, only when dirty)    │  │ Tick()                               │
 │  RoomTicker ◄──────────────────────────────────┘  │                                      │
 │                                                     IRoomObserver ──► GameRecorder       │
 │  REST: /api/rooms, /api/config, /api/hall-of-fame      │                                  │
 │        /api/admin/* (cookie auth)                       ▼                                 │
 │  Static files: built React app (wwwroot)           DbWriteQueue ──► EF Core ──► Postgres  │
 └───────────────────────────────────────────────────────────────────────────────────────────┘
```

## Core ideas

**The server is the only source of truth.** Rooms live in memory in `NorthPole.Core`. Clients never compute scores or advance phases. They send intents (`Act("answer", {choice: 2})`) and render whatever the server last sent.

**Snapshots, not deltas.** After any change a room is marked *dirty*. The `RoomTicker` (a hosted service on a 50 ms `PeriodicTimer`) calls `Room.Tick()` on every room, then `TakeSnapshot()`. If the room is dirty, it builds one **host view** and one **player view per player**, and SignalR pushes each to the right connections. With at most 10 players the payloads are small. In exchange, reconnecting is trivial: a phone that slept for a minute gets the full current state on its next message.

**Per-recipient views keep secrets secret.** `GameModule.PlayerView(player)` decides what each phone may see. For example, only the artist's phone receives the word in Sketchy Santa, and in Fibbing Elves your own fib is filtered out of your options.

**Ephemeral events for high-frequency data.** Drawing strokes and sound cues are not part of the snapshot. They go to the TV as `events` messages. The full drawing is still kept in the round state, and a TV that reconnects mid-drawing fetches it with `GetStrokes()`. The TV also re-fetches automatically if its stroke count disagrees with the snapshot's `strokeCount`.

**Time is server time.** Every snapshot includes `serverNow`. Clients keep a smoothed clock offset (`lib/clock.ts`) and render countdowns against `phaseEndsAt`, so a phone with a wrong clock still shows the right timer.

## Room lifecycle

```
Lobby ──start──► RoundIntro (10 s) ──► Playing (module phases) ──► RoundResults (16 s) ──► …next round…
  ▲                                                                                       │
  └──────────────── Play again ◄── Finished (podium) ◄──────────── after last round ◄─────┘
```

The Head Elf (the earliest-joined *connected* player) can press **Next** to skip intros, results or a game phase, or **End party** to jump to the podium. The TV can also advance with Enter or → on a keyboard or remote.

## Game modules

Each game is a subclass of `GameModule` (see [adding-a-game.md](adding-a-game.md)):

- `Start()`: draw content and set the first phase
- `OnAction(player, action, data)`: validate and apply an input
- `OnPhaseTimeout()`: the phase timer ran out (or the Head Elf skipped)
- `HostView()` / `PlayerView(player)`: what each screen sees
- Helpers: `SetPhase(name, seconds)` (scaled by pace), `EndPhaseEarly()` once everyone has answered, `Finish()`

Modules only ever touch a `RoundContext` (players, clock, RNG, `Award`, `Cue`, `DrawContent`), never the room itself, which keeps them unit-testable with a fake clock (`tests/.../Support/TestHarness.cs`).

## Persistence

- **Content** (questions and prompts): table `content`. It's seeded from `NorthPole.Core/Content/Seed/*.json` the first time each game type is seen; a `seeded:<game>` setting prevents re-seeding. `ContentCache` keeps enabled items in memory, because rooms read them synchronously under their lock. Admin edits reload the cache. If a game has no enabled content, it falls back to the built-in seed so it can never break.
- **History**: `games`, `game_players`, `game_rounds`, `score_events`. `GameRecorder` (an `IRoomObserver`) enqueues writes onto `DbWriteQueue`, a single-reader channel, so the game loop never waits on the database. If the database is down, the party continues and the error is logged.
- **Admins and settings**: `admin_users` (PBKDF2 hashes via ASP.NET Core's `PasswordHasher`) and `settings` (the host PIN hash, seed markers).
- **Migrations** run on startup, retrying while Postgres boots. Games left `playing` by a restart are marked `abandoned`.

## Security notes

- Room codes are 4 letters from a 24-letter alphabet (no I or O), about 330k combinations. Code lookups are rate limited (60/min/IP) and room creation and logins are limited to 10/min/IP. The code is only shown on the TV, which is the "you're in the room" check.
- An optional host PIN stops strangers on the public URL from creating rooms.
- Player tokens (128-bit random) let a phone reclaim its seat and are compared in constant time.
- Admin cookies are HttpOnly and SameSite=Strict. Data-protection keys persist on a volume so logins survive restarts.
- `ForwardedHeaders` trusts X-Forwarded-For/Proto from the reverse proxy, so rate limits see real client IPs.
- Player-typed text is rendered by React (escaped); it is never inserted as HTML.

## Known limits

- Rooms are in memory, so restarting the container ends live parties (history is kept). One app instance only; scaling out would need a SignalR backplane plus shared room state.
- There is no moderation of typed answers. This is by design for a family party; see the backlog issues.
