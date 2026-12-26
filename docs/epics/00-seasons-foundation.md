# Epic 0: Seasons foundation (one party engine, many holidays)

This is the epic that turns Holiday Party Night from a Christmas app into a holiday platform.

**Goal:** make the party engine holiday-neutral, so a *season* (Christmas, Easter, Thanksgiving, and later others) is a self-contained package of theme, words, sounds, avatars, content and games. Christmas becomes the first season, not a hard-coded assumption.

**Why first:** both the Easter and Thanksgiving epics depend on it. Without it, each holiday is a fork of the repo, and fixes made in one never reach the others.

**Done when:**
- The app can run as Christmas, Easter or Thanksgiving. The season is chosen by an env var (`SEASON=easter`) or by date, and an admin can override it for one party.
- Christmas looks and plays exactly as it does today, with no visual change, in a side-by-side screenshot check.
- Adding a new season means adding files under `seasons/<id>/` with no engine edits.

## Where the code assumes Christmas today (audit, Dec 2026)

| Area | Today | What changes |
|------|-------|--------------|
| **Name and words** | "North Pole Party Night", "Head Elf", "North Pole News", "Holiday Notes", "Secret Santa" in about 26 files | A `Lexicon` per season: `appName`, `hostTitle` (Head Elf / Head Bunny / Head Chef), `newsName`, `notesName`, and so on. Client strings read from it, and so do server news and whisper templates. |
| **Look** | `tokens.css` (pine, cranberry, gilt, frost, kraft), `Snowfall`, `Garland` ornaments, snow on the TV | Tokens per season (`seasons/<id>/tokens.css`). Swappable TV decoration slots: `Backdrop` (snowfall → falling petals → falling leaves) and `ScoreRail` (garland ornaments → egg string → bunting). |
| **Sound** | Synth cues in `lib/sound.ts` (sleigh bells, bell melody) | A cue pack per season with the same cue names (`intro`, `correct`, `fanfare`…), so games don't change: bells → birdsong and chimes → a light folksy guitar or banjo feel. |
| **Avatars** | 14 Christmas avatars (`Avatars.All`) | Avatar set per season. The server validates against the active season's set. Keep a few neutral ones (fox, owl) shared. |
| **Content** | `Content/Seed/*.json` per game, ticker facts and interviews | Seeds per season: `Seed/<season>/<game>.json`. The admin content editor gets a season filter. |
| **Games** | `GameCatalog.CreateDefault()` registers all 15 | Each game declares `Seasons` (default: all). Re-skinnable games (quiz, voting, bluffing, estimating, memory, drawing) take season content and wording. Christmas-only games (Chimney Drop, Secret Santa) are registered only for Christmas. |
| **Surprises and news** | "Santa's Mystery Gift", whisper templates, ticker | Templates move to the lexicon or content (gift → Golden Egg → Extra Helping). |
| **Hall of Fame / DB** | Games, scores and awards recorded with no season | Add a `season` column (default `christmas`) so stats can be split by holiday. |

## Stories

1. **Season model (S).** Add `Season` (id, lexicon, avatar set, content folder, enabled games, date window), loaded from `seasons/<id>/season.json`. Config: `Party__Season` (`SEASON` in compose; `auto` picks by date).
2. **Lexicon plumbing (M).** Send the active season's lexicon in `/api/config`. Add a client `useWords()` hook, then replace the hard-coded strings. The server's news and whisper builders take the lexicon. A test fails if a Christmas word shows up in a non-Christmas snapshot.
3. **Theme tokens and decoration slots (M).** Move colours into the season's CSS, applied with `data-season` on `<html>`. Make `Backdrop` and `ScoreRail` swappable components. Add a visual regression check for Christmas.
4. **Cue packs (M).** `lib/sound.ts` takes a cue pack, with the same names in every season. Do Christmas first, as a straight move of the current cues.
5. **Avatars per season (S).** Avatar list per season, sent with the config. Server validation uses the active set, and a room restored from an older save keeps its avatars.
6. **Content per season (M).** Move seeds to `Seed/christmas/`. The content cache keys on (season, game). Admin UI gets a season picker. Add a migration for existing admin-edited content (tag it `christmas`).
7. **Game eligibility (S).** Add `GameInfo.Seasons`. The lobby picker shows only eligible games. A playlist saved in a room keeps working.
8. **Season in records (S).** Add a `season` column to the games table and filter the Hall of Fame by season.
9. **Admin override (S).** The Head Elf (whatever the season calls them) can switch season in the lobby before the first game. This is for trying things out and for themed nights.

## Risks and notes
- **Scope creep into "make everything configurable":** only parameterise what a second season actually needs. Easter and Thanksgiving are the test cases.
- **Naming:** the product is **Holiday Party Night** (the repo was renamed in December 2026), and "North Pole Party Night" becomes the Christmas edition's name in its lexicon. Keep the `NorthPole.*` code namespace and only rename what players see. Renaming the `christmas2026` image would mean changing every deployed `docker-compose.yml`, so if it's ever renamed, publish under both names for a release first.
- **Fonts:** Baloo 2 and Atkinson work for every season. Keep them for consistency and readability.
- **Estimate:** about 1.5–2 weeks of evenings. Do it in January–February 2027, when nothing depends on it.
