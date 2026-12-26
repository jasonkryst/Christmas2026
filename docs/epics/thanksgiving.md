# Epic: Thanksgiving party (Harvest Table) 🦃

**Depends on:** [Epic 0: Seasons foundation](00-seasons-foundation.md)
**Target:** Thanksgiving, **November 25, 2027**. Content freeze November 15.

**Goal:** a party for the long afternoon of Thanksgiving: before dinner, during the food coma, and around the football game. More players are adults, so there's room for conversation games and "what are you thankful for" moments, alongside quick games for the kids' table.

## Theme

| | Christmas | Thanksgiving |
|---|---|---|
| Name | North Pole Party Night | **Harvest Table** (working title) |
| Host | Head Elf 🎩 | **Head Chef** 🧑‍🍳 |
| News | North Pole News | **The Gravy Gazette** |
| Notes | Holiday Notes 💌 | **Pass the Note** 📝 (like passing a dish) |
| Palette | Pine, cranberry, gilt | Harvest: pumpkin `#d9732b`, cranberry `#9e2a3a` (shared), mustard `#e3a72f`, sage `#8ba888`, on warm walnut `#3b2a20`, with cream `#f5ead6` for text |
| Backdrop | Snowfall | Falling leaves drifting across the screen (reduced-motion aware) |
| Score rail | Garland ornaments | **Bunting**: fabric flags on a line, one per player |
| Sounds | Sleigh bells | Acoustic, folksy plucks, a dinner bell for intros, a gobble for wrong answers (used sparingly) |
| Avatars | Reindeer, snowman… | Turkey, pumpkin, pie, corn, acorn, squirrel, maple leaf, scarecrow, apple, plus shared fox and owl |
| Surprises | Santa's Mystery Gift | **Extra Helping** 🍗 |

## Games

### New for Thanksgiving
1. **Wishbone** 🦴 *(head-to-head, flagship, M)*: the room splits into pairs each round. Both players hold a button and release at the right moment. The release closest to the hidden "snap point" wins the big half. The TV shows every pair's wishbone snapping in turn. Quick, dramatic and fair across ages.
2. **Thankful For…** 🙏 *(anonymous answers plus guessing, S)*: everyone types what they're thankful for, then the TV shows the answers one at a time and the room guesses who wrote each. Points for guessing right, and for being hard to guess. This would be the emotional heart of the party. Builds on the backlog's "Who Wrote It?" core, and can be shared.
3. **Pass the Dish** 🥧 *(hot potato, M)*: a dish goes around the room on the phones. Tap to pass it on; the TV shows who has it. The dish "goes cold" at a hidden moment, and whoever is holding it loses points. Uses the secret-timer pattern from Cookie Jar.
4. **Recipe Rescue** 📜 *(ordering, S)*: put a recipe's steps in order (pie, stuffing, gravy). Re-skins Sleigh Sort with recipe content.
5. **Table Talk** 💬 *(conversation starter, S)*: no points, an interlude between games. The TV shows a prompt ("Best Thanksgiving disaster you remember?") and a random phone gets "you're up!" Good for the food-coma lull.
6. **Food Coma Freeze** 😴 *(stillness, M)*: hold your phone perfectly still, as if you're napping, while the TV shows tempting food floating past. Phones measure movement with the accelerometer, and the stillest player wins. Very funny with full stomachs. Needs the motion-permission prompt on iOS.

### Re-skinned (season content only)
- **Reindeer Quiz → Pilgrim Pop Quiz**: harvest and food trivia, history checked for accuracy, and football trivia.
- **Naughty or Nice → Second Helpings**: "most likely to…"
- **Cocoa Estimates → How Many Calories?** / **How Much Did It Weigh?** (the turkey, the pie).
- **Fibbing Elves → Fibbing Turkeys**, **Merry Minds**, **Odd Elf Out → Odd Gourd Out**, **Shelf Shuffle → Pantry Shuffle**
- **Cookie Jar Dare → Pie Grab**: grab pie slices before Grandma notices.
- **Gift Auction → Leftovers Auction**: bid on leftovers with funny values.

### Not for Thanksgiving
Chimney Drop, Secret Santa and Snowball Showdown.

## Content to write (about 1 day)
- About 60 quiz questions, 40 superlatives, 40 Fibbing prompts, 25 estimation items, 15 recipes (5–6 steps each), 50 Table Talk prompts, 40 ticker facts and 25 interviews.
- History: keep it accurate and respectful. Include Wampanoag perspectives in the facts, and avoid caricatures. Avoid trademarked parade or brand names in interviews.
- Football: generic only. No NFL team marks.

## Stories
1. Thanksgiving season package: `season.json`, lexicon, tokens, avatars (S)
2. Leaf backdrop and bunting score rail (M)
3. Harvest cue pack (M)
4. Wishbone game, with pairing logic for odd numbers (a bye or a 3-way bone) (M)
5. Thankful For… game, sharing a core with "Who Wrote It?" (S)
6. Pass the Dish game (M)
7. Recipe Rescue content plus Sleigh Sort re-skin (S)
8. Table Talk interlude: a new "no score" game type, with Room support for interludes (S)
9. Food Coma Freeze, with motion permission and a fallback for desktop browsers (M)
10. Content packs for the re-skinned games (M)
11. "Halftime mode": a pause so the party can stop for the game on TV and resume later (S). Room persistence already exists; this is a host button plus a nice paused screen.

## Acceptance
- No Christmas words or assets appear in a Thanksgiving party (the same automated check as Easter).
- Thankful For… never shows a name next to an answer until the reveal, and answers can be skipped ("pass").
- Works with 2 players (a pair) up to 20 (Wishbone with byes).
- All screens pass the phone and TV size checks.

**Estimate:** about 2–3 weeks of evenings after Epic 0. Can share Epic 0's work with Easter if both are planned together.
