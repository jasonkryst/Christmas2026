# Game backlog: Christmas edition ideas for 2027

Ideas for new mini-games for Holiday Party Night's Christmas edition, written on Christmas Day 2026 after watching the family play. Each fills a gap in what we already have:

- **Trivia:** Reindeer Quiz
- **Voting:** Naughty or Nice
- **Bluffing:** Fibbing Elves
- **Tapping:** Snowball Showdown
- **Mind-matching:** Merry Minds
- **Drawing:** Sketchy Santa
- **Estimating:** Cocoa Estimates
- **Ordering:** Sleigh Sort
- **Timing:** Chimney Drop
- **Gifting:** Secret Santa
- **Odd one out:** Odd Elf Out
- **Bidding:** Gift Auction
- **Drawing telephone:** Elf Telephone
- **Memory:** Shelf Shuffle
- **Push your luck:** Cookie Jar Dare

Many of these re-skin well for the other editions. See also the holiday epics in [`docs/epics/`](epics/): the [seasons foundation](epics/00-seasons-foundation.md), [Easter](epics/easter.md) and [Thanksgiving](epics/thanksgiving.md), [Halloween](epics/halloween.md), [New Year's Eve](epics/new-years-eve.md) and the year-round [Party Night](epics/party-night.md).

Every idea below fits the existing engine (`GameModule`: phases, `OnAction`, separate TV and phone views) and needs no new infrastructure unless it says so.

**Effort:** S = an afternoon, M = a day, L = needs something new in the engine or client.
**Ages:** 🧒 young kids can play, 🧑 needs reading or strategy.

## Top picks

| # | Game | Mechanic | Effort | Ages | Why it's a good fit |
|---|------|----------|--------|------|---------------------|
| 1 | **Ornament Hunt** 🔍 | Find the thing hidden in a busy scene | M | 🧒 | The TV shows a crowded tree. Each phone has a different "find the blue owl" target, and the first to tap the matching spot on a grid wins. Everyone's looking at the TV at once. |
| 2 | **Sleigh Team** 🦌 | Co-op, everyone together | M | 🧒🧑 | Everyone has one job (left reins, right reins, speed, jingle bells) and the sleigh only flies straight if everyone does their part on time. Shared score plus individual bonuses. We have no co-op game yet. |
| 3 | **Who Wrote It?** ✍️ | Anonymous answers plus guessing the author | S | 🧑 | Answer a prompt ("Worst present you ever got"), then the TV shows the answers one at a time and everyone guesses who wrote each. Points for fooling people and for guessing right. Family stories come out. |
| 4 | **Snow Angels** ❄️ | Moving your phone | M | 🧒 | Phones use the gyroscope: tilt to steer a snowflake through gates on the TV. Needs a motion-permission prompt on iOS (a tap to allow). Very physical and very silly. |
| 5 | **Carol Karaoke Fill-in** 🎶 | Finish the lyric | S | 🧒🧑 | Uses public-domain carols only (Jingle Bells, Deck the Halls…). The TV shows a line with a gap, and phones pick the missing word from 4. Fast and familiar to every generation. |

## More ideas

### Quick wins (S)
- **Higher or Lower: Gifts** 🎁: is the next gift's price higher or lower? A streak game, where one wrong guess knocks you out for the round. Reuses the Cocoa Estimates content style.
- **Emoji Movie** 🎬: the TV shows a holiday movie told in emoji (🏠👦🔫🎄 is *Home Alone*), and phones pick the title from 4. Use titles and emoji only, never posters or clips.
- **Two Truths and a Snowball** ☃️: each player enters two true facts and one fake one about themselves, and everyone guesses the fake. Needs typing, so it's best for teens and adults.
- **Speed Sort Stockings** 🧦: the TV flashes a toy, and you swipe it to the right kid's stocking by a rule ("toys with wheels go to Tim"). Reaction plus rules.
- **Countdown Freeze** ⏱️: count to 10 seconds in your head with the timer hidden, and stop closest to 10.0 to win. Tiny to build, and good when the room is loud.

### Medium (M)
- **Gingerbread Builder** 🏠: everyone gets the same random pile of pieces and builds a house on their phone in 60 seconds, then the TV shows them all and everyone votes. Could reuse the Sketchy Santa canvas and voting.
- **Polar Express Quiz Train** 🚂: trivia where a wrong answer drops you into the "caboose" and right answers move you up the train. The TV shows the train order changing. It's the same trivia content, staged so the race is visible.
- **Snowball Fight Teams** ⚔️: two teams. Tap to make snowballs, then pick who to throw at, and the team with the most snowmen left standing wins. Introduces teams, which the engine doesn't have yet. Teams would help other games too.
- **Mystery Ingredient** 🥧: each round, one player privately knows the secret word and gives clues one at a time on the TV. Others buzz in to guess, and the earlier the guess, the more points for both guesser and clue-giver.
- **Present Wrapping Relay** 🎀: a rhythm game where you tap in time with the bells to wrap faster. The TV shows each gift getting wrapped layer by layer.
- **Santa's Route** 🗺️: plan the fastest delivery route by tapping houses in order on a small map. The shortest route wins, and the TV replays every route at once.

### Bigger (L)
- **Elf Workshop Tycoon** 🏭: a 3-round mini economy where you buy machines, make toys and sell before Christmas Eve. It would need a longer game format, so it's better as an "after-dinner" mode than a 3-minute round.
- **Hide the Elf** 🧝: one player secretly hides a figure on a photo of the actual room, taken by the Head Elf's phone, and everyone else guesses where. Needs photo upload, storage and moderation.
- **Live Charades** 🎭: one player acts out a phone prompt and the others type guesses, with the phone checking them. The TV shows a timer and who's guessed. Needs fuzzy text matching. It's the classic party game, made easy to run.

## Improvements to existing games and the platform
- **Teams mode** for any game: split the room into two sides and add up the scores. Needs `Room` and `RoundContext` support for teams.
- **Kids' mode**: easier trivia, more time, picture answers in place of text. It could be a per-player flag that games read.
- **Instant replay** of the best moment of each game on the podium screen (fastest answer, biggest stash, funniest drawing).
- **A themed night**: pick a theme (movies, music, family history) and every content game draws from that pack.
- **Family question pack**: admins enter facts about the family in advance ("Who was born in Ohio?") for Reindeer Quiz and Who Wrote It.

## Notes for whoever builds these
- Copyright: use public-domain carols and stories, short movie titles or one-liners, and original jokes. No posters, clips or modern lyrics.
- Keep phone controls to 1–4 large buttons where possible. Grandparents and 5-year-olds play together.
- Keep secrets off the wire. If a game has a hidden value (like Cookie Jar's catch time), don't put it in any view, and override `PhaseTimerIsSecret` so the phase timer isn't sent either.
- Every new game needs: the server module plus tests, a `GAMES` entry and its styles, a phone check at 320×568, a TV check at 1280×610 and 3840×2160, and a `README.md` line.
