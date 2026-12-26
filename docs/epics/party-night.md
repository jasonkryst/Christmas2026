# Epic: Party Night, the year-round edition 🎉

**Depends on:** [Epic 0: Seasons foundation](00-seasons-foundation.md), where it's story 1c: the **fallback edition** used on any date outside a holiday window.
**Target:** ships *with* Epic 0 (January–February 2027), because the resolver needs a fallback from day one. It's the first non-Christmas edition, so it also proves the seasons foundation works, before Easter.

**Goal:** a theme-neutral edition that makes Holiday Party Night worth opening on *any* night: birthdays, game nights, family reunions, a friend's visit, a snow day. It should feel festive without being about any holiday, and work for every age.

**Design principle:** cheap to build, broad to use. Almost every game is a re-skin of an existing one with neutral content. The new engineering is small and reusable: **occasions** and a **guest of honor**.

## Theme

| | Christmas | Party Night |
|---|---|---|
| Name | North Pole Party Night | **Party Night** (product name: Holiday Party Night) |
| Host | Head Elf 🎩 | **Party Captain** 🧢 |
| News | North Pole News | **The Party Line** 📻 |
| Notes | Holiday Notes 💌 | **Shout-outs** 📣 |
| Palette | Pine, cranberry, gilt | Deep indigo night `#1b1f4a`, with balloon colours: coral `#ff6b6b`, sunflower `#ffd166`, aqua `#06d6a0`, sky `#4cc9f0`. Cream `#fff5e1` text panels. Bright and friendly, never neon-harsh. |
| Backdrop | Snowfall | Slowly floating balloons and drifting confetti (reduced-motion aware) |
| Score rail | Garland ornaments | **A string of balloons**, one per player, that rise with the scores |
| Sounds | Sleigh bells | Upbeat marimba and claps, a party-horn fanfare, a balloon pop for correct answers |
| Avatars | Reindeer, snowman… | Balloon, party hat, cake, pizza, game controller, dice, rocket, cat, dog, sloth, dinosaur, unicorn, plus shared fox and owl |
| Surprises | Santa's Mystery Gift | **Piñata!** 🪅, a random bonus for someone in the bottom half (the TV shows the piñata bursting) |

The same layout, fonts and accessibility rules as every edition. Only the season package changes.

## Occasions: one edition, tuned to the night (M)

When Party Night is the active edition, the Party Captain's lobby shows an **Occasion** picker. It sets the content mix, the wording and a few extras. There's no new theme per occasion: it's a content filter plus small extras.

| Occasion | Content tilt | Extras |
|---|---|---|
| 🎲 **Game Night** (default) | Pure games, general trivia, wordplay | None. The plainest setting. |
| 🎂 **Birthday** | About the guest of honor, plus general fun | **Guest of honor** (below), and "Happy Birthday to You" on the music box at the end (public domain in the US since 2016) |
| 👨‍👩‍👧‍👦 **Reunion** | Family history and "who in the family…" | The Captain enters family facts beforehand (shared with New Year's Eve's Year in Review); a "Family Tree" quiz round |
| 🏈 **Watch Party** | Sports-neutral trivia, predictions | The shared **pause screen** for the big game; a halftime prediction round scored at the final whistle |
| ❄️ **Snow Day / Kids** | Picture-based, no reading needed | Uses the Kids' mode content tag: longer timers and simpler words |

Occasions are just content tags (`occasion: birthday`, …) plus feature flags. An occasion can't ship until it has enough content to fill a party on its own.

### Guest of honor (S–M)
For Birthday, and optionally any occasion: the Captain marks one player as the **guest of honor** 👑.
- **Their phone** gets a crown badge, and their avatar gets a crown on the TV.
- **The "Know the Guest" round:** the guest privately answers 8 quick questions about themselves (favorite food, dream holiday, worst haircut year), and everyone else guesses. Points for every correct guess, and the guest scores for every person who got them right. It builds on the Secret Santa and Merry Minds cores.
- **A Spotlight moment:** between games the TV shows a shout-out wall. Players send short messages to the guest (Shout-outs, the existing notes system) and the TV cycles through them. A built-in, low-effort "everyone says something nice" moment.
- **The guest of honor award on the podium**, whoever wins.

## Games

Every Christmas game with a neutral version comes along. These are re-skins: same engine, new names, art and content.

| Christmas game | Party Night version | Mechanic | Notes |
|---|---|---|---|
| Reindeer Quiz | **Quick Quiz** ⚡ | Speedy multiple choice | General knowledge, emoji puzzles ("🍕🗼" = Pisa) |
| Naughty or Nice | **Most Likely To…** 🙋 | Vote for someone in the room | The classic, with Family and After Dark tags |
| Fibbing Elves | **Bluff Buffet** 🤥 | Write a fake answer, find the truth | Strange-but-true facts, any topic |
| Snowball Showdown | **Balloon Blowout** 🎈 | Tap to inflate, stop when the warning light comes on | The sun becomes a "pop alarm" |
| Merry Minds | **Mind Meld** 🧠 | Match the crowd | "Name a pizza topping" |
| Sketchy Santa | **Sketch It** ✏️ | One draws, the room guesses | Broad, kid-safe word lists |
| Cocoa Estimates | **Guesstimate** 📏 | Closest number wins | Fun numbers ("How many sesame seeds on a bun?") |
| Sleigh Sort | **Line It Up** 📊 | Put four things in order | "Tallest to shortest", "oldest invention first" |
| Chimney Drop | **Hoop Shot** 🏀 | Timing: tap to drop it in the hoop | The hoop moves faster each round |
| Secret Santa | **Who Said It?** 🤫 | Anonymous answers, guess the author | Personal prompts |
| Odd Elf Out | **Odd One Out** 🕵️ | One player has a slightly different word | The shared word lists suit every occasion |
| Gift Auction | **Mystery Box Auction** 📦 | Secret bids on mystery boxes | Treasure or junk |
| Elf Telephone | **Doodle Telephone** 📞 | Draw, guess, draw… | As-is with neutral words |
| Shelf Shuffle | **What's Missing?** 🔍 | Memory: something disappears | Party-table emoji (cake, cups, presents, dice) |
| Cookie Jar Dare | **Piggy Bank Dare** 🐷 | Push your luck before the cat knocks it over | Same secret-timer engine |

### New for Party Night (pick 2–3 for the first release)
1. **Know the Guest** 👑 *(guest of honor round, S–M)*: described above. Birthday's signature game.
2. **Hot Take** 🌶️ *(agree-o-meter, S)*: the TV shows a playful opinion ("Pineapple belongs on pizza"). Everyone slides from 😖 to 😍 on their phone, and then predicts **where the room's average** will land. Closest prediction wins, and the TV shows the spread with everyone's faces. Good for conversation, and it needs no general knowledge, so kids and grandparents compete evenly.
3. **Charades Relay** 🎭 *(acting, M)*: one player gets a prompt on their phone and acts it out. The others type guesses, and the phone checks them with forgiving fuzzy matching. Points for the actor and the first guesser. The TV shows a timer and the guess count, never the answer. This is the "Live Charades" idea from the game backlog, a natural fit here.
4. **Would You Rather** ⚖️ *(prediction vote, S)*: pick a side, but score by predicting which side the **majority** picks. A minority pick that was predicted correctly earns a bonus. Fast filler between bigger games.
5. **Countdown Freeze** ⏱️ *(internal clock, S)*: count to 10 seconds in your head, and get closest to 10.0. Shared with the New Year's Eve edition.

Recommended first release: Know the Guest, Hot Take and Would You Rather. That's three small games that give Party Night its own identity, plus all the re-skins.

### Not in Party Night
None. Every Christmas game has a neutral version above. Holiday-specific variants (Spooky Story Chain, Egg Hunt) stay in their own editions.

## Content to write (about 2 days, because general content has to be broad)
- 120 quiz questions in 6 categories, so the edition can be replayed many times
- 60 Most Likely To prompts (Family and After Dark)
- 60 bluff facts and 40 Mind Meld prompts
- 40 estimates and 25 ordering sets
- 300 drawing and odd-one-out words
- 60 Hot Take opinions and 60 Would You Rather pairs
- 30 Know the Guest questions and 60 charades prompts (easy, medium and hard)
- 60 ticker facts and 25 interviews. Interviews are with original characters only ("A sloth, on Monday mornings"), and no celebrities.
- **Replay value matters more here than in any holiday edition,** because Party Night may be played many times a year. The content-cache rule against repeating questions within a room already helps. Add **no repeats across a player's last 3 parties**, using the player profiles that already exist.

## Stories
1. Party Night season package: `season.json` (no anchor, fallback role), lexicon, tokens, avatars (S)
2. Balloon backdrop and balloon score rail (M)
3. Party cue pack (marimba, claps, party horn, balloon pop) (M)
4. **Occasions:** lobby picker, content tags, feature flags, an "enough content" guard (M)
5. **Guest of honor:** crown badge, Spotlight shout-out wall, podium award (S)
6. Know the Guest game (S–M)
7. Hot Take game, with a slider control on the phone that works at 320 px (S)
8. Would You Rather game (S)
9. Re-skin content packs for the 15 games (M–L, mostly writing)
10. No repeats across a player's recent parties, using profile history (S)
11. Charades Relay with fuzzy answer matching (M, optional for the first release)
12. Occasion extras: the Reunion fact form (shared with New Year's Eve), the Watch Party pause and halftime predictions (shared pause screen) (S each)

## Acceptance
- On any date outside every holiday window, a new party opens as Party Night with Game Night selected. The admin's Editions page shows *"Fallback: Party Night"*.
- No holiday words or assets anywhere: no Santa, elves, eggs, pumpkins or turkeys (the same automated check as the other editions, plus a list of holiday words).
- Every occasion has enough content for a 10-game party without repeats.
- A 6-year-old can play Snow Day / Kids without help, and a grandparent can play Hot Take and Would You Rather on equal footing.
- All screens pass the phone (320×568) and TV (1280×610 to 3840×2160) checks.

## Risks
- **"Generic" can feel bland:** the balloon theme, the Party Line ticker voice and the guest of honor give it personality. Test it at a real birthday before calling it done.
- **Content wears out:** the most-replayed edition needs the most content, plus the cross-party no-repeat rule. Plan a content top-up every few months, editable in the admin.
- **Scope creep from occasions:** cap the first release at Game Night and Birthday, and add Reunion, Watch Party and Snow Day once their content is written.

**Estimate:** about 1.5–2 weeks of evenings, mostly content. The engineering (occasions, guest of honor, three small games) is about a week, and much of it is reused by later editions.
