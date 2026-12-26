# Epic: New Year's Eve party (Midnight Countdown) 🎆

**Depends on:** [Epic 0: Seasons foundation](00-seasons-foundation.md). It also shares the content-level dial with [Halloween](halloween.md) and the pause screen with [Thanksgiving](thanksgiving.md).
**Target:** New Year's Eve, **Friday, December 31, 2027**. Content freeze December 20, before the Christmas rush. The Christmas edition must not be touched in the last week before Christmas.

**Goal:** a Holiday Party Night edition built around the one shared moment no other holiday has: **midnight**. The app becomes the centerpiece of the countdown, carries the long evening around it, and leaves something behind to open next year.

## What makes this edition different

1. **The midnight countdown.** At 11:59:50, local time, the whole room counts down together on the TV and every phone, whatever is happening.
2. **A long, drop-in night.** It isn't a 45-minute sitting. People arrive, play, eat, step out, come back. The app runs for hours.
3. **A time capsule.** Predictions and resolutions made tonight are saved and **revealed at next year's party**. It's the only edition with a reason to come back a year later.
4. **The crowd changes through the night.** Kids early, adults late. Content follows a dial, and the clock nudges it.
5. **Same people as Christmas, six days later.** It needs games of its own, not only re-skins, or it feels like a rerun.

## Theme

| | Christmas | New Year's Eve |
|---|---|---|
| Name | North Pole Party Night | **Midnight Countdown** (working title) |
| Host | Head Elf 🎩 | **Master of Ceremonies** 🎩🥂 (the MC) |
| News | North Pole News | **The Midnight Edition** 🗞️, a late-night news desk with a year-in-review feel |
| Notes | Holiday Notes 💌 | **Toasts** 🥂 (a note to everyone is "raising a glass") |
| Palette | Pine, cranberry, gilt | Midnight navy `#0b1230`, champagne gold `#e9c46a`, silver `#cfd6e4`, confetti accents (magenta `#e5487a`, teal `#2ec4b6`). Black-tie, glittery but readable. |
| Backdrop | Snowfall | Slowly drifting confetti and the odd far-off firework. Off under reduced motion. |
| Score rail | Garland ornaments | **A row of champagne glasses** that fill as players score |
| Sounds | Sleigh bells | Big-band brass stings, a clock tick, a cork pop for correct answers, noisemakers at midnight; Auld Lang Syne (public domain) on a music-box loop |
| Avatars | Reindeer, snowman… | Party hat, disco ball, champagne glass, sparkler, clock, owl (night owl), firework, noisemaker, top hat, glitter star, plus shared fox and owl |
| Surprises | Santa's Mystery Gift | **Lucky Midnight Envelope** ✉️, a random bonus for someone in the bottom half |

### Content dial: Family / After Dark
This reuses the Halloween Spooky Level dial with two settings. **Family** is the default. **After Dark** has cheekier prompts, still nothing explicit, and is unlocked by the MC, never by the clock alone. After 10pm the MC's phone suggests switching, once. Content items carry the tag. *No alcohol-centred games.* Champagne is decoration, never an instruction to drink.

## Signature features

### 1. The Midnight Countdown (M, the reason this edition exists)
- **The midnight time comes from server time in the room's timezone** (`TZ`, with an MC override in the lobby for families spread across zones). The countdown starts from the server's clock, not each device's, so every screen hits zero together. The engine already keeps phones and the TV in step.
- **At T−60s**, a banner appears on the TV and phones: "🕛 One minute to midnight!" The current game keeps going, but no new phase starts.
- **At T−10s**, the room pauses whatever is running. The TV shows a giant 10…1, **every phone buzzes on each second** and shows the number full-screen, and the cues step up in pitch.
- **At zero**: fireworks on the TV, confetti on every phone, a noisemaker cue, "Happy New Year 2028!", then Auld Lang Syne on the music box. Phones show a "Send a toast 🥂" shortcut.
- **After 60 seconds of celebration**, the party resumes. The interrupted game restarts its current phase with a fresh timer, using the same mechanism that resumes rooms after a restart.
- **Practice runs.** The MC can trigger a "practice countdown" at any time, which is fun at 9pm for the kids who won't make it to midnight. There's also an **"Early countdown"** setting: celebrate at 9pm alongside a chosen timezone (for example "Midnight in London" at 6pm Central).
- **Multi-zone mode** (S, optional): small TV badges as midnight passes in other cities the family cares about (New York, London, Sydney). Each passing zone gets a mini-celebration.
- **Edge cases:**
  - A game ends at 11:59:55: the countdown still wins and the scores screen waits.
  - A server restart near midnight: the countdown time comes from the clock, so it still fires.
  - Phones that rejoin mid-countdown jump straight to the current number.

### 2. The Time Capsule (M, the reason to come back)
- **Predictions:** during the evening, a **Prediction Pool** game asks everyone for predictions about the coming year, both multiple choice ("Who's most likely to run a marathon?") and free text ("What will Grandpa's new catchphrase be?").
- **Resolutions:** from Resolution Roulette (below), saved privately to each player's profile.
- **Storage:** everything goes to a new `time_capsule` table, tagged with the room's year and the family. Only an admin can read it before it opens.
- **Next year's reveal:** at the next New Year's Eve party, an **"Open the Capsule"** game shows each prediction on the TV, and the room votes on whether it came true. Points go to the people whose predictions came true, and a "Prophet of the Year" award goes on the podium.
- **Identity across years:** players are matched by their phone's profile ID (it already exists for records) or by name. The MC can link people up in the lobby ("Bo 2027 is Bo 2028").
- **Privacy:** free-text answers are admin-readable, and players are told so on screen ("Saved for next year's party. The Head Elf can see it"). There's an admin "delete capsule" button. Nothing is sent to analytics.

### 3. Long-night mode (S)
- A **rolling playlist** loops the chosen games with no fixed end, and after each lap the scores roll into a "night leaderboard".
- **Between games, the TV shows** "🕛 Midnight in 1h 42m" and the night standings.
- **"Back in a bit" pause** with a nice screen. It's the same feature as Thanksgiving's halftime and Halloween's doorbell pause, so build it once.
- **Late arrivals join with a starting score** (the median), so they're not hopelessly behind.

## Games

### New for New Year's Eve
1. **Ball Drop** 🪩 *(timing, S)*: the ball slides down the pole and you tap to stop it exactly on the line. Each round is faster. Re-skins Chimney Drop.
2. **Champagne Pop** 🍾 *(push your luck, S)*: shake the bottle by tapping, and the pressure gauge climbs. Bank your pressure before the cork blows at a secret moment. Re-skins Cookie Jar Dare, including its secret timer.
3. **Resolution Roulette** 📝 *(anonymous answers plus guessing, S)*: everyone writes a resolution, then the TV shows them one at a time and the room guesses whose each one is. Resolutions are saved to the Time Capsule. Re-skins Secret Santa.
4. **Prediction Pool** 🔮 *(predict and store, M)*: the Time Capsule's input game. Some predictions are scored tonight by matching the crowd (Merry Minds-style), and all of them are stored for next year.
5. **Open the Capsule** 📦 *(reveal and vote, M)*: next year's reveal, as described above. In the first year it's replaced by a "seal the capsule" moment on the TV.
6. **Year in Review** 📅 *(personal trivia, M)*: the MC's phone collects family facts before the party ("Who got a puppy this year?", "Where did we go in August?"). The quiz is built from those, plus a handful of safe, generic questions about the year. *Avoid news trivia*: it dates quickly, needs fact-checking and can turn divisive.
7. **Countdown Freeze** ⏱️ *(internal clock, S)*: count 10 seconds in your head with the timer hidden, and stop closest to 10.0. A warm-up for midnight, taken from the game backlog.
8. **Two Truths and a Resolution** 🤔 *(bluffing, S)*: two real plans for next year and one fake one, and the room spots the fake. Re-skins Fibbing Elves.

### Re-skinned (season content only)
- **Reindeer Quiz → Midnight Quiz**: New Year traditions around the world (grapes in Spain, first-footing in Scotland, Hogmanay), with careful sourcing.
- **Naughty or Nice → Most Likely To… in the New Year**
- **Cocoa Estimates → How Many?**: confetti pieces in Times Square, people watching the ball drop.
- **Sketchy Santa → Draw Your Year**: draw your year in one picture.
- **Merry Minds**, **Odd Elf Out → Odd One Out at Midnight**, **Gift Auction → Fresh Start Auction** (bid on "fresh start" perks).

### Not for New Year's Eve
Secret Santa as itself (it becomes Resolution Roulette), Snowball Showdown, and Elf Telephone (too long for a drop-in night, though it could be a late-night extra).

## Content to write (about 1.5 days)
- 60 quiz questions about traditions around the world, all sourced
- 40 superlatives (Family and After Dark)
- 40 bluff prompts
- 25 estimation items
- 40 prediction prompts, both multiple choice and free text
- 30 "Draw your year" prompts
- 40 ticker facts and 25 interviews
- Interviews: Father Time and Baby New Year (folklore, public domain), Auld Lang Syne's lyrics (Burns, 1788), and original jokes. **No** TV-broadcast or brand names (the famous countdown shows, champagne brands).

## Stories
1. New Year's Eve season package: `season.json`, lexicon, tokens, avatars (S)
2. **Midnight Countdown engine**: room-clock schedule, T−60 banner, T−10 pause, celebration, resume, practice and early modes, plus tests for restarts and rejoins near midnight (M)
3. Countdown visuals and sounds: TV numerals, phone full-screen number, in-step buzzing, fireworks and confetti, reduced-motion versions (M)
4. Multi-zone badges (S)
5. **Time Capsule storage**: `time_capsule` table, year tagging, identity linking, admin view and delete (M)
6. Prediction Pool game (M)
7. Open the Capsule game, plus the first-year "seal the capsule" moment (M)
8. Long-night mode: rolling playlist, night leaderboard, "midnight in…" clock, late-joiner score (S)
9. Shared pause feature, if Thanksgiving or Halloween hasn't built it already (S)
10. Re-skins: Ball Drop, Champagne Pop, Resolution Roulette, Two Truths and a Resolution, Draw Your Year (M across all)
11. Year in Review: the MC's family-fact form and quiz builder (M)
12. Countdown Freeze (S)
13. Family / After Dark content tagging, reusing the Halloween dial (S)
14. Content packs (M)
15. **Midnight dress rehearsal**: run a full party with the server clock set to 11:55 pm, on a TV and 10 phones, including a server restart at 11:59:30 (S)

## Acceptance
- Every connected screen (TV and phones) shows "1" within 150 ms of every other, measured in the rehearsal, and the celebration starts at zero on all of them.
- The countdown fires even if a game, a scores screen or a restart is in progress, and the interrupted game resumes correctly.
- Predictions saved this year are readable by next year's "Open the Capsule". There's a test that simulates the year rollover.
- Family mode never shows After Dark content (automated check over content tags).
- No Christmas words or assets appear (the same check as the other editions).
- All screens pass the phone (320×568) and TV (1280×610 to 3840×2160) checks.

## Risks
- **Midnight is unforgiving:** if the countdown breaks, it breaks at the one moment everyone is watching. Hence the dress rehearsal, the countdown being driven by the server clock, and a manual **"Countdown now"** button on the MC's phone as a fallback.
- **Clock drift on phones:** handled by the server-clock sync that already exists. Verify it on real devices, not just the emulator.
- **Capsule data for a full year:** small, but it's personal. Tell people on screen that it's saved, give the admin a delete button, and include it in backups.
- **Burnout after Christmas:** keep the signature features (countdown and capsule) excellent, and keep re-skins to a minimum on the playlist by default.

**Estimate:** about 2.5–3 weeks of evenings after Epic 0. The countdown and the capsule are the new engineering. Most games are re-skins. A **light version** (countdown plus two re-skins plus capsule storage) could be built ahead of the full edition for Dec 31, 2026, on top of the Christmas edition, without waiting for Epic 0.
