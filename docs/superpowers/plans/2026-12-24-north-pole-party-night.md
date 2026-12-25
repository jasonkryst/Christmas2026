# North Pole Party Night Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A TV + phones holiday party game (≤10 players) with pluggable mini-games, admin-editable content in Postgres, shipped as a Docker image.

**Architecture:** ASP.NET Core (.NET 10) hosts SignalR hub + REST admin API + the built React SPA. Rooms live in memory, server-authoritative; a 10 Hz ticker advances timers and pushes per-recipient view snapshots. EF Core/Postgres stores content, admins, settings and game history via a background write queue.

**Tech Stack:** .NET 10, ASP.NET Core, SignalR, EF Core 10 + Npgsql, xUnit; React 19, Vite, TypeScript, react-router, @microsoft/signalr, qrcode; Docker, docker compose, GitHub Actions, GHCR.

**Spec:** `docs/superpowers/specs/2026-12-24-north-pole-party-night-design.md`

**Execution:** Native (owner asleep; owner pre-authorized commits/merges and best-guess decisions).

## Global Constraints

- Max 10 players per room; room codes are 4 letters from `ABCDEFGHJKLMNPQRSTUVWXYZ` (no I/O).
- All content family-friendly, readable by age 10.
- Single app container on port 8080 + dedicated Postgres container.
- Admin bootstrap from env `ADMIN__USERNAME` / `ADMIN__PASSWORD`.
- Host PIN optional (admin-settable); if unset, anyone may host.
- Sound only from Web Audio synthesis (no audio files).

## Review Focus

- Phone locks / refreshes mid-round → player rejoins same seat with score (token in localStorage). Test: `Room_Rejoin_WithToken_KeepsScore`.
- 11th player or duplicate name → friendly rejection / auto-suffix. Test: `Room_Join_RejectsWhenFull`, `Room_Join_DuplicateName_GetsSuffix`.
- Head Elf disconnects → role passes to next connected player. Test: `Room_HeadElf_TransfersOnLeave`.
- A round's players never all answer → timer advances the phase anyway. Test per module: `*_AdvancesOnDeadline`.
- Content table empty/disabled for a game → module falls back to built-in seed items. Test: `ContentProvider_FallsBackWhenEmpty`.

---

### Task 1: Solution skeleton & engine core
**Files:** `NorthPole.sln`, `src/server/NorthPole.Core/**` (Rooms, Engine, Abstractions), `tests/NorthPole.Core.Tests/**`
**Produces:** `IGameModule`, `GameContext`, `Room`, `RoomManager`, `IClock`, `IContentSource`, `Player`.
- [ ] Tests for room join/rejoin/full/duplicate/head-elf transfer; implement; pass; commit.

### Task 2: Data layer
**Files:** `src/server/NorthPole.Data/**` (AppDbContext, entities, seed JSON, migrations)
- [ ] Entities: AdminUser, AppSetting, ContentItem, GameRecord, GamePlayerRecord, GameRoundRecord, ScoreEventRecord; initial migration; seeder; commit.

### Task 3: Web host
**Files:** `src/server/NorthPole.Api/**` (Program, GameHub, RoomTicker, Admin endpoints, Auth, Recorder queue)
- [ ] Hub methods `JoinAsHost`, `JoinAsPlayer`, `Act`, `HostAct`, `Draw`; REST `/api/rooms`, `/api/admin/*`; commit.

### Task 4: Game modules (one commit each, tests for scoring + deadlines)
- [ ] reindeer-quiz · naughty-or-nice · fibbing-elves · merry-minds · cocoa-estimates · snowball-showdown · sketchy-santa

### Task 5: Frontend
**Files:** `src/client/**` — landing/join, host stage, player controller, game views registry, sound engine, admin panel.
- [ ] Build passes (`npm run build`), manual multi-tab playtest via browser automation; commit.

### Task 6: Ship
- [ ] Dockerfile, docker-compose.yml, `.github/workflows/ci.yml`, docs (README, deployment, architecture, adding-a-game, admin), backlog issues; full compose run + playtest; merge to main.
