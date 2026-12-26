# Epic 0: Seasons foundation (one party engine, many holidays)

This is the epic that turns Holiday Party Night from a Christmas app into a holiday platform.

**Goal:** make the party engine holiday-neutral, so a *season* (Christmas, Easter, Thanksgiving, and later others) is a self-contained package of theme, words, sounds, avatars, content and games. Christmas becomes the first season, not a hard-coded assumption.

**Why first:** both the Easter and Thanksgiving epics depend on it. Without it, each holiday is a fork of the repo, and fixes made in one never reach the others.

**Done when:**
- The app picks the edition automatically from the calendar (including overlaps), admins can configure and test it on an Editions page, and hosts can choose for themed nights. See *Choosing the edition*.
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

## Choosing the edition

Most of the time nobody should have to think about it: the app picks the right holiday from the calendar. Admins can set it up and test it, and hosts can choose for themed nights.

### Resolution order (the most specific choice wins)

| # | Source | Set by | Use it for |
|---|---|---|---|
| 1 | **Host's pick in the lobby** | The host, before the first game | Themed nights ("Christmas in July"). Allowed per the admin's *Host choice* setting. |
| 2 | **Forced edition** (optional end date) | Admin → Editions | Testing ("Easter until Sunday"), a themed weekend. Shows a banner in the admin while it's active. |
| 3 | **`SEASON` env var** (`Party__Season`) | Deployment | A staging server pinned to one edition. Locks options 2–5, and the admin page says so. |
| 4 | **Calendar** | Admin → Editions (date windows) | Normal use |
| 5 | **Fallback edition** | Admin → Editions | Dates outside every window. Default: **Party Night**, a neutral edition for birthdays and game nights, so the app works year-round. |

The resolver returns the edition **and the reason**, for example *"Calendar: Thanksgiving window; nearest holiday (Thanksgiving, 2 days ago) beats Christmas (28 days away)"*. The reason shows in the admin page and as a tooltip in the lobby, so a wrong pick explains itself.

### Date windows are rules, not fixed dates

Easter and Thanksgiving move every year, so each edition declares an **anchor** (the holiday) and a **window** relative to it:

| Rule type | Example | Meaning |
|---|---|---|
| Fixed | `12-25` | The same date every year |
| Easter-relative | `easter-21d` | Computed with the Gregorian computus |
| Nth weekday | `nov-thu-4` | The 4th Thursday of November |
| Offset from another rule | `nov-thu-4+1d` | The day after Thanksgiving |

Windows can cross New Year (`12-26` to `01-01`).

**Default calendar** (admins can edit every window):

| Edition | Anchor | Window | 2027 dates |
|---|---|---|---|
| 🐣 Easter | Easter Sunday | `easter-21d` to `easter+1d` | Mar 7 to Mar 29 (Easter Mar 28) |
| 🎃 Halloween | `10-31` | `10-01` to `11-01` | Oct 1 to Nov 1 |
| 🦃 Thanksgiving | `nov-thu-4` | `11-02` to `nov-thu-4+3d` | Nov 2 to Nov 28 (Thanksgiving Nov 25) |
| 🎄 Christmas | `12-25` | `nov-thu-4+1d` to `01-06` | Nov 26 to Jan 6 (as built: until NYE ships, Christmas runs to Twelfth Night; once NYE is enabled, the nearest-holiday rule hands Dec 28 onward to NYE) |
| 🎆 New Year's Eve | `12-31` | `12-26` to `01-01` | Dec 26 to Jan 1 |
| 🎉 Party Night | none | Fallback | Everything else |

### When two windows overlap

Overlaps are deliberate: they're the handover days between holidays. The rule is **the nearest holiday wins, and a holiday that has passed fades twice as fast**:

- score = days until the anchor if it's upcoming, or **2 ×** days since the anchor if it's passed
- the lowest score wins, and ties go to the upcoming holiday

Worked examples with the default calendar:
- **Nov 26–28 (Thanksgiving weekend):** Thanksgiving (1–3 days ago, so a score of 2–6) beats Christmas (27–29 days away). The leftovers weekend stays Thanksgiving.
- **Dec 26:** Christmas (1 day ago, score 2) beats New Year's Eve (5 days away).
- **Dec 27:** Christmas (2 days ago, score 4) ties with New Year's Eve (4 days away), so the upcoming New Year's Eve wins.
- **Dec 31:** New Year's Eve (score 0).

During an overlap the lobby offers the runner-up as a one-tap switch ("🎄 Still feeling Christmassy? Switch"), if *Host choice* allows it.

### One party, one edition

The edition is fixed when the room is created and saved in `RoomState`. A party that runs past midnight on Dec 31, or through a server restart, never changes edition partway through. Each game record stores its edition (story 8), so the Hall of Fame can be filtered by holiday.

### Admin → Editions page

- **Status line:** *"Right now: 🎄 Christmas (calendar). Next: 🎆 New Year's Eve from Dec 26."*
- **Per edition:** an enabled toggle, the window rules with **this year's and next year's dates computed**, and a link to the TV preview (`/tv-preview?edition=easter`).
- **Fallback edition** picker.
- **Force edition:** pick one, with an optional "until" date and time. Clears itself when it expires.
- **Host choice:** *Any enabled edition* / *Only editions in season now (overlaps)* / *Off*.
- **Preview as date:** pick a date and see which edition would be chosen and why. It's a what-if tool: it never changes live parties, game timers or the New Year's midnight countdown.
- **Locked state:** if `SEASON` is set, everything is read-only, with a note: *"Pinned to Easter by the SEASON environment variable."*

Settings live in the database (an `edition_settings` row, edited through the admin API), so they survive restarts and need no redeploy. The calendar defaults ship in each edition's `season.json`, and admin edits override them.

### Testing

- **Unit tests for the resolver:** a table of dates across several years covering every overlap, the moving Easter and Thanksgiving dates, the New Year boundary, a forced edition expiring, and the `SEASON` lock.
- **Integration test:** a room created on Dec 31 at 23:59 stays New Year's Eve after midnight.
- **Admin end-to-end test:** set "Preview as date" to Nov 27 and see "Thanksgiving" with its reason.

## Stories

1. **Season model (S).** Add `Season` (id, lexicon, avatar set, content folder, enabled games, anchor and window rules), loaded from `seasons/<id>/season.json`. Config: `Party__Season` (`SEASON` in compose; empty or `auto` uses the resolver).
1a. **Edition resolver (M).** Date-rule parser (fixed, Easter-relative, nth weekday, offsets, windows that cross New Year), the five-step resolution order, the overlap rule, and a returned reason. Fully unit tested (see *Choosing the edition*).
1b. **Admin → Editions page (M).** `edition_settings` in the database, admin API, enable/disable, window editing with computed dates, fallback, force-with-expiry, host-choice mode, preview-as-date, and the read-only state when `SEASON` is set.
1c. **Party Night fallback edition (S for the minimum, see [its own epic](party-night.md)).** A neutral theme (balloons, generic content) so the app works on any date. Epic 0 needs only the season package and enough re-skinned content to be a working fallback. Occasions, guest of honor and the new games come from the Party Night epic.
2. **Lexicon plumbing (M).** Send the active season's lexicon in `/api/config`. Add a client `useWords()` hook, then replace the hard-coded strings. The server's news and whisper builders take the lexicon. A test fails if a Christmas word shows up in a non-Christmas snapshot.
3. **Theme tokens and decoration slots (M).** Move colours into the season's CSS, applied with `data-season` on `<html>`. Make `Backdrop` and `ScoreRail` swappable components. Add a visual regression check for Christmas.
4. **Cue packs (M).** `lib/sound.ts` takes a cue pack, with the same names in every season. Do Christmas first, as a straight move of the current cues.
5. **Avatars per season (S).** Avatar list per season, sent with the config. Server validation uses the active set, and a room restored from an older save keeps its avatars.
6. **Content per season (M).** Move seeds to `Seed/christmas/`. The content cache keys on (season, game). Admin UI gets a season picker. Add a migration for existing admin-edited content (tag it `christmas`).
7. **Game eligibility (S).** Add `GameInfo.Seasons`. The lobby picker shows only eligible games. A playlist saved in a room keeps working.
8. **Season in records (S).** Add a `season` column to the games table and filter the Hall of Fame by season.
9. **Host's pick in the lobby (S).** The host (whatever the edition calls them) can switch edition before the first game, limited by the admin's *Host choice* setting. During an overlap, the runner-up is offered as a one-tap switch. The edition then stays fixed for the room's lifetime.

## Risks and notes
- **Scope creep into "make everything configurable":** only parameterise what a second season actually needs. Easter and Thanksgiving are the test cases.
- **Naming:** the product is **Holiday Party Night** (the repo was renamed in December 2026), and "North Pole Party Night" becomes the Christmas edition's name in its lexicon. Keep the `NorthPole.*` code namespace and only rename what players see. Renaming the `christmas2026` image would mean changing every deployed `docker-compose.yml`, so if it's ever renamed, publish under both names for a release first.
- **Fonts:** Baloo 2 and Atkinson work for every season. Keep them for consistency and readability.
- **Estimate:** about 2–2.5 weeks of evenings (the resolver, Editions page and Party Night fallback add about 3–4 evenings). Do it in January–February 2027, when nothing depends on it, and before the Easter edition, which needs the resolver by early March.
