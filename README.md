# 🎉 Holiday Party Night

A party game for holiday get-togethers, for up to 10 people in the same room. The **TV is the stage** (prompts, timers, reveals, scoreboard and sound), and **everyone's phone is their controller**. Nothing to install: players scan a QR code on the TV and type their name.

Each holiday gets its own **edition**, with its own look, sounds, words, avatars, questions and games, all running on one party engine:

| Edition | Status |
|---|---|
| 🎄 **Christmas: North Pole Party Night** | **Live.** First played on Christmas Day 2026 (v1.0.0). Everything below describes this edition. |
| 🐣 Easter: Spring Hop | Planned for Easter 2027 ([epic](docs/epics/easter.md)) |
| 🎃 Halloween: Monster Mash Night | Planned for Halloween 2027 ([epic](docs/epics/halloween.md)) |
| 🦃 Thanksgiving: Harvest Table | Planned for Thanksgiving 2027 ([epic](docs/epics/thanksgiving.md)) |
| 🎆 New Year's Eve: Midnight Countdown | Planned for New Year's Eve 2027 ([epic](docs/epics/new-years-eve.md)) |
| 🎉 Party Night (any time) | **Live (starter).** Year-round edition for birthdays, game nights and reunions: neutral words, avatars, game names and a starter question pack ([epic](docs/epics/party-night.md)) |

The [seasons foundation](docs/epics/00-seasons-foundation.md) is the work that makes the engine holiday-neutral, so a new edition is just a folder of theme, words and content. The edition engine has landed: the app picks the edition **automatically from the calendar** (Christmas from Thanksgiving to Twelfth Night, Party Night the rest of the year), admins can configure, force and preview editions on an Editions page, and hosts can switch theme in the lobby. See [docs/editions.md](docs/editions.md). Code and game ids still say "North Pole" and "elf" because Christmas came first.

## The games (Christmas edition)

| | Game | What happens |
|---|---|---|
| 🦌 | **Reindeer Quiz** | Speedy multiple choice, including emoji puzzles like "🔔🔔🔔🛷". Faster correct answers score more. |
| 📜 | **Naughty or Nice** | "Most likely to sneak a cookie meant for Santa…" Vote for someone in the room, and score by voting with the crowd. |
| 🤥 | **Fibbing Elves** | A strange-but-true holiday fact with a word missing. Write a fake answer, then find the truth. You score for every elf you fool. |
| ⛄ | **Snowball Showdown** | Tap as fast as you can to roll a giant snowman, but stop when the sun comes out or your snow melts. |
| 🧠 | **Merry Minds** | "Name a Christmas cookie." Match what everyone else says. Lonely answers score nothing. |
| 🎨 | **Sketchy Santa** | One player draws on their phone, the drawing appears live on the TV, and everyone else races to guess. |
| ☕ | **Cocoa Estimates** | Number questions nobody knows exactly. The closest guess wins, with a bonus for a bullseye. |
| 🛷 | **Sleigh Sort** | Tap four things into the right order ("Christmas films, oldest first"). A perfect sleigh earns a speed bonus. |
| 🎁 | **Chimney Drop** | A present slides over the rooftop. Tap DROP to land it in the chimney. Each house is faster than the last. |
| 🤫 | **Secret Santa** | Everyone secretly answers a question about themselves, then the room guesses who wrote each answer. |
| 🕵️ | **Odd Elf Out** | Everyone gets the same secret word, except one elf who gets a similar one (and doesn't know it). Give a one-word clue, then vote out the odd elf. |
| 📞 | **Elf Telephone** | Draw your secret word, guess the next elf's drawing, draw their guess… then watch every chain go wrong on the TV. |
| 🧸 | **Shelf Shuffle** | Memorise a shelf of holiday things, the lights go out, and something's gone. Tap what's missing. The shelf grows each round, and later the elves rearrange it too. |
| 🍪 | **Cookie Jar Dare** | Push your luck. The cookie jar fills faster and faster, so tap STASH to keep what's in it. Wait too long and Mrs. Claus catches you with nothing. Footsteps warn she's coming… or are they a fake-out? |
| 💸 | **Gift Auction** | Bid secretly with 1,000 North Pole bucks on wrapped mystery gifts. Treasure or coal? Leftover bucks become points. |

**Between and around the games:**
- **😀 Reactions:** tap an emoji on your phone and it floats up the TV with your ornament.
- **💌 Holiday Notes:** send a note to one person (it pops up on their phone) or to everyone (it runs on the TV ticker), with your name or anonymously as a Secret Santa.
- **🏅 Awards night:** the podium alternates with superlatives such as Master of Disguise, Super Sleuth and Coal Collector, based on how each person actually scored. Each phone shows its owner's award.
- **🔥 Double-points finale:** the last game scores double (the Head Elf can turn this off).
- **📰 North Pole News:** a TV ticker with live headlines (new leaders, big climbs, biggest haul), standings, notes, fun facts and 🎤 "live" interviews with characters from Christmas films and songs. It hides while people are answering.
- **🧝 Elf whispers:** after every game, each phone gets a personal message from the North Pole News ("You climbed from #7 to #3!", "You're 120 behind Bo, one good game flips it!"), plus a ping when you make the TV ticker. Waiting screens show rotating fun facts and 🎤 interviews.
- **🎲 Surprises** (Head Elf toggle, on by default): 🎁 Santa's Mystery Gift (a random bonus for someone in the bottom half), 🎯 side bets on who wins the next game (+150), and 🕵️ secret missions: a private dare the Head Elf judges (+300).
- **📇 Your North Pole record:** each phone remembers its results across parties (wins, podiums, best game); the Hall of Fame shows the Elf legends.
- **🛠️ Survives restarts:** if the server restarts or updates mid-party, the party comes back. Phones and the TV rejoin by themselves, and an interrupted game restarts from its intro.
- **⚙️ Game rules and TV preview in the admin:** tune rounds and timers per game, and see how a question looks on the TV at 1080p to 4K before saving it.

The **Head Elf** (the first player to join; other editions will have their own host title) chooses which games to play, in what order, and the pace (Normal or Relaxed). They start and skip ahead from their phone.

## How a party works

1. On the TV, open `https://<your-site>/host` and click **Start a party**. Enter the host PIN if one is set.
2. Everyone scans the QR code (or visits the site and types the 4-letter code), then picks a name and an ornament.
3. The Head Elf picks the games and taps **Start the party**.
4. Play! The scoreboard appears after each game and the podium at the end. Every game is saved to the **Hall of Fame**.

A phone that locks or refreshes rejoins its seat automatically, score intact. Players who arrive mid-game watch until the next game starts.

## Quick start (Docker)

```bash
cp .env.example .env        # set POSTGRES_PASSWORD and ADMIN_PASSWORD
docker compose up -d        # app on :8080, Postgres in its own container
```

Then put it behind Nginx Proxy Manager with **Websockets Support** turned on. See **[docs/deployment.md](docs/deployment.md)**.

Images are published to GitHub Container Registry as `ghcr.io/jasonkryst/christmas2026`. The image keeps its original name, so existing servers don't need changing. `latest` is the newest release, cut automatically from conventional commit titles, and `main` follows every merge. See **[docs/ci-cd.md](docs/ci-cd.md)**.

## Local development

Requirements: .NET 10 SDK, Node 22+, Docker (for Postgres).

```bash
# 1. Database
docker run -d --name np-dev-pg -e POSTGRES_USER=northpole -e POSTGRES_PASSWORD=northpole \
  -e POSTGRES_DB=northpole -p 127.0.0.1:56543:5432 postgres:17-alpine

# 2. API (http://localhost:5080). Dev admin login: admin / northpole-dev
cd src/server/NorthPole.Api
ConnectionStrings__Default="Host=127.0.0.1;Port=56543;Database=northpole;Username=northpole;Password=northpole" \
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5080 dotnet run --no-launch-profile

# 3. Client (http://localhost:5173, proxies /api and /hub to the API)
cd src/client && npm install && npm run dev
```

Tests: `dotnet test` (game rules, scoring, timers, room lifecycle, answer matching and seed content).

## Project layout

```
src/
  server/
    NorthPole.Core/    Game engine: rooms, players, the 15 game modules, answer matching, seed content
    NorthPole.Data/    EF Core + Postgres: entities, migrations, seeding
    NorthPole.Api/     ASP.NET Core host: SignalR hub, 20 Hz ticker, REST + admin API, serves the SPA
  client/              React + Vite + TypeScript (TV stage, phone controller, admin panel)
    src/games/         One file per game: its TV view and phone view
tests/NorthPole.Core.Tests/
docs/                  Architecture, deployment, admin guide, adding a game, design notes
```

## Docs

- [Architecture](docs/architecture.md): how rooms, snapshots and the ticker fit together
- [Deployment](docs/deployment.md): Docker, Nginx Proxy Manager, HTTPS, backups
- [Admin guide](docs/admin.md): logging in, editing questions, host PIN, history
- [Adding a game](docs/adding-a-game.md): the plugin model, step by step
- [Design decisions](docs/decisions.md): the calls made while building, and why
- [Security review](docs/security.md): OWASP Top 10 review, fixes and deployment recommendations
- [CI/CD and releases](docs/ci-cd.md): branch protection, required checks, automatic versioning and image tags
- [Game backlog](docs/game-backlog.md) and the [holiday epics](docs/epics/): what's next, and new editions

The code keeps the `NorthPole.*` names from when this was a Christmas-only app. It's an internal name, and renaming it isn't worth the churn.
