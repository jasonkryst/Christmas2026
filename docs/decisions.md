# Design decisions

Calls made while building overnight (Dec 24–25, 2026) while the owner was asleep, each with its reason. Revisit any of them freely.

## Stack and shape
- **.NET 10 (LTS), not .NET 11.** Only the .NET 10 SDK was installed, and .NET 10 is the long-term-support release, so all packages are pinned to 10.x (`global.json`, csproj).
- **One app container + a dedicated Postgres container.** ASP.NET Core serves the built React app, which means one NPM proxy host, same-origin WebSockets and no CORS.
- **React + Vite + TypeScript** for the client. Plain CSS with design tokens, no UI kit, so the look stays distinctive and dependencies stay small.
- **SignalR** for real time: automatic WebSocket transport with fallbacks and reconnection.
- **GitHub Container Registry** for images. It authenticates with the built-in `GITHUB_TOKEN`, so no secrets need setting up. Multi-arch (amd64 and arm64), in case the Docker host is a Pi or ARM NAS.

## Game engine
- **Server-authoritative, snapshot-based.** Clients render whatever arrives last. This makes reconnects (phones locking mid-game) a non-event. See [architecture.md](architecture.md).
- **20 Hz ticker.** Fast enough for the snowball race and live drawing, cheap for 10 players.
- **Rooms in memory.** Restarting mid-party ends it, but all history is in Postgres. That's acceptable for a family event and keeps the engine simple.
- **Head Elf = earliest-joined connected player.** The role passes automatically if their phone dies, so no one person's battery can stall the party. The TV can also advance with Enter or →.
- **Late joiners spectate until the next game**, rather than joining a question half-way through.
- **Everyone may change their vote or answer until time runs out** in voting and typing games, except where speed is the point (quiz) or where it would leak information (Fibbing Elves picks).

## The games (creative license)
Seven games were built, aiming for variety in *how* you play: speed (Reindeer Quiz), social voting (Naughty or Nice), bluffing (Fibbing Elves), physical mashing (Snowball Showdown), mind-matching (Merry Minds), drawing (Sketchy Santa) and estimation (Cocoa Estimates).

- **Snowball Showdown's sun.** A pure tap race is fun for 15 seconds. The "freeze when the sun comes out" twist adds attention and laughter. Heat 1 has no sun so people learn the controls first. Taps are rate-limited to a human ceiling (about 15/s) to stop auto-clickers.
- **Sketchy Santa** picks up to 4 artists per game (not everyone), so a 10-player party isn't dominated by one game. Artists choose between two prompts. Wrong guesses scroll on the TV because it's funny, while "close" guesses stay private so they don't give away the answer.
- **Naughty or Nice:** you can't vote for yourself (unless fewer than 3 people play). Points go for matching the majority, plus a small bonus for whoever is "on the list".
- **Fibbing Elves** rejects fibs that are too close to the truth and pads the options with "house fibs" so there are always at least 4 to choose from.
- **Typed answers are matched forgivingly** (accents, case, "the", plurals, small typos scaled to word length), because players are 10 to 80 years old on phone keyboards.
- **Content is aimed at age 10+** and fact-checked as well as possible. Fibbing Elves and Cocoa Estimates depend on true facts, so only well-documented ones were used.

## Content and admin
- **Content lives in Postgres**, seeded from JSON embedded in the server on first run. Each game type is seeded once, so deleted items don't come back unless an admin clicks "Restore starter items".
- **Generic content shape** (prompt / answer / alternates / note / tags), interpreted per game. This keeps one admin editor and one table for every game. The editor relabels fields per game.
- **Fallback to built-in content** if a game has no enabled items, so a game can never break.
- **Admin auth** uses cookies with PBKDF2 hashes from ASP.NET Core's `PasswordHasher`, without the full Identity stack. The first admin comes from env vars; if no password is set, a random one is printed in the logs.
- **Host PIN** is optional and admin-settable. The env var only seeds it the first time.

## UX and look
- **"Ornaments on a garland"** is the TV's signature element: players hang there and swing when they answer. Prompts sit on kraft-paper gift tags. Palette: pine, cranberry, gilt, frost.
- **Type: Baloo 2** (friendly, chunky, readable at couch distance) for headings and **Atkinson Hyperlegible** (designed for legibility) for body text.
- **Answer buttons use colour and a shape** (★ ● ▲ ■), so colour is never the only cue.
- **Sound is synthesized with Web Audio**: bells, sleigh bells, drumrolls, fanfares, plus an optional music-box loop of public-domain carols (Jingle Bells, Deck the Halls, We Wish You a Merry Christmas). There are no audio files, so nothing to license. Music ducks during games that need focus. Phones vibrate instead of playing sound.
- **The TV scales with the viewport** (em units off a vw/vh-based root), so it works on a 77" 4K TV and on a laptop.
- **Reduced-motion** users get no snowfall, confetti or swinging.

## Out of scope for now
Player accounts, moderation of typed answers, more than 10 players, surviving restarts mid-game, multiple app instances. These are filed as GitHub issues for later.
