# Editions

An **edition** is a theme for the whole party: name, look, music, words, avatars, awards, missions, quick notes, reactions, default games and starter content. Everything runs on one engine; an edition is data.

| Edition | Id | When |
|---|---|---|
| 🎄 Christmas: North Pole Party Night | `christmas` | Calendar: 4th Thursday of November + 1 day, through Jan 6 (Twelfth Night) |
| 🎉 Party Night | `party-night` | Year-round fallback: every date outside a holiday window |

## How a party gets its edition

When the TV starts a party, the server decides, in this order:

1. **`SEASON` env var** (`Party__Season`): pins every party to one edition and locks the admin page. For staging or testing.
2. **Forced by an admin** (Admin → Editions), optionally until a date and time.
3. **Calendar**: an edition whose window contains today. If windows overlap, the nearest holiday wins; a holiday that has already passed counts double the distance, so the upcoming one takes over sooner.
4. **Fallback** (default: Party Night).

Then, in the lobby, the **host can switch theme** before the first game starts (Admin → Editions → "Hosts can switch theme": any enabled edition, only between editions in season, or not at all). The other in-season edition is shown as "Also in season". Switching resets the game line-up to that edition's defaults. Once the first game starts, the edition is fixed (it is saved with the room, so a server restart keeps it).

## Games

Each edition has a **default line-up** (editable in Admin → Editions). Hosts can still add any game: games from another edition are behind "+ N more from other themes" and show a badge such as "🎄 Christmas". The lobby has quick picks (Recommended, Quick ~20 min, Surprise me, Everything) and orders (A–Z, Shuffle, Most played).

An edition can **skin** a game (name, icon, tagline, how-to), so "Reindeer Quiz" is "Quick Quiz ⚡" at Party Night. The game logic is identical.

## Content

Every content item has an `editions` list; empty means every edition. A game draws items for the party's edition first, then the built-in starter items for that edition, then anything (so a Christmas-only game added to a Party Night still works).

- Starter content: `src/server/NorthPole.Core/Content/Seed/<game>.json` is the Christmas pack (items default to `["christmas"]`; neutral items say `"editions": []`). `Content/Seed/<edition>/<game>.json` is an edition's own pack.
- Admin → Questions has an edition filter, and each item has "Which editions use it?".

## Adding an edition

1. Copy `src/server/NorthPole.Core/Editions/Data/party-night.json` to `<id>.json` and fill it in. It must define **every word and award** Christmas does, at least 10 avatars, missions and 4–10 reactions; startup logs anything missing (and the tests fail).
2. Add date rules for `calendar` (`12-25`, `easter-21d`, `nov-thu-4`, `nov-thu-4+1d`, `mon-dow-last`), or `null` for a year-round edition.
3. Add a starter pack under `Content/Seed/<id>/` and avatar art in `src/client/src/lib/avatars.ts`.
4. Add theme tokens in `src/client/src/styles/editions.css` (`html[data-edition="<id>"]`) and music in `src/client/src/lib/sound.ts`.
5. Run the tests: `EditionCatalogTests` checks the file is complete.

## Where it lives

| Piece | File |
|---|---|
| Definitions | `NorthPole.Core/Editions/Data/*.json` |
| Model, date rules, resolver | `NorthPole.Core/Editions/` |
| Room integration (words, lobby switch, catalog) | `NorthPole.Core/Rooms/Room.Editions.cs` |
| Settings (admin), today's decision | `NorthPole.Api/Persistence/EditionService.cs` |
| Client store, words hook | `src/client/src/lib/edition.ts` (`useWords()`) |
| Admin page | `src/client/src/admin/EditionsAdmin.tsx` |
