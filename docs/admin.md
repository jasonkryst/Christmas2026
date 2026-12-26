# Admin guide

Open `/admin` and log in. The first admin is created from `ADMIN_USERNAME` / `ADMIN_PASSWORD` in `.env` the first time the app starts.

## Questions

Every game except Snowball Showdown and Chimney Drop draws its content from the database, and so does the TV's news ticker. Pick a game on the left to see its items.

- **Add item**: the form's labels change per game and explain each field (for example, quiz questions need a correct answer plus at least 3 wrong answers, and Fibbing Elves facts need a `___` blank).
- **Turn off / Turn on**: hides an item from games without deleting it.
- **Delete**: removes it for good.
- **Export JSON / Import JSON**: back up a game's content, or bulk-load your own. When importing you choose between *replace all* and *add to existing*. The format is an array of:
  ```json
  { "prompt": "…", "answer": "…", "alternates": ["…"], "note": "…", "tags": ["…"], "enabled": true }
  ```
- **Restore starter items**: re-adds any built-in items you deleted.

Inside a party, content isn't repeated until a game runs out of unseen items. Edits take effect for the *next* game that starts.

### Field meanings by game

| Game | Prompt | Answer | Alternates | Note | Tags |
|---|---|---|---|---|---|
| Reindeer Quiz | Question or emoji puzzle | Correct choice | Wrong choices (3+) | Fun fact at reveal | `emoji` for emoji puzzles |
| Naughty or Nice | "Most likely to…" | | | | `naughty` or `nice` (sets the list theme) |
| Fibbing Elves | Fact with `___` | The truth | House fibs (pad options) | Extra detail | |
| Merry Minds | Category | | | | |
| Cocoa Estimates | Question | Number | | Explanation | |
| Sketchy Santa | Thing to draw | | Other accepted guesses | | |
| Sleigh Sort | Sorting rule | Labels, one per item, separated by `\|` (optional) | The items **in the correct order** (3–6) | Fun fact | |
| Secret Santa | A personal question | | | | |
| Odd Elf Out | Word A | Word B (similar but different) | | | |
| Gift Auction | Hint on the wrapping | What's inside | | Points value (whole number; negative for duds) | |
| TV Ticker Facts | A fun fact for the TV ticker | | | | |
| TV Ticker Interviews | What the character told our reporter | Who is being interviewed (required) | | Film or song (optional) | |

Snowball Showdown and Chimney Drop don't use questions, so they aren't listed.

Typed answers are matched forgivingly: case, accents, punctuation, a leading "the", plurals and small typos are all ignored.

### TV preview
While editing a question, the **TV preview** below the fields shows the real TV screen with your text on it, at 1080p, 1440p or 4K (and "4K @300%", which is what a 4K TV with Windows scaling at 300% reports). For games with a reveal, switch between **Question** and **Answer**. Players and their answers are samples.

## Editions

Which theme new parties get. The top shows today's edition and why ("calendar", "forced by an admin", "pinned by SEASON"), plus the next change.

- **Preview a date:** which edition a party on that date would get. Nothing changes.
- **Hosts can switch theme in the lobby:** to any enabled edition, only between editions in season, or not at all.
- **Fallback:** the edition for dates outside every holiday window (Party Night).
- **Force every new party to:** an edition, optionally until a date and time. Handy for testing or a themed weekend.
- **Per edition:** enable or disable it, edit its season window (with the computed dates for this year and next), and choose its default games.

If the `SEASON` environment variable is set, the page is read-only. See [editions.md](editions.md).

## Game rules
Set how many rounds each game plays and how long players get, within sensible limits. Changes apply from the next game started. The room's "Relaxed" pace still adds 50% on top. **Reset to defaults** clears your changes for that game.

## Game history

Every party that started is listed with its room code, status (`playing`, `finished` or `abandoned` if the server restarted mid-party), players and final scores. **Details** shows each round and a points-by-round table. History also feeds the public **Hall of Fame** page.

## Live parties

Shows the rooms currently open on the server: stage, whether the TV is connected, and who's in. It refreshes every 3 seconds.

## Admins

Add or remove admins and change your own password (8+ characters). You can't delete yourself or the last admin.

## Settings: host PIN

When a PIN is set, starting a party on a TV asks for it. Players never need it. Remove it to let anyone host.
