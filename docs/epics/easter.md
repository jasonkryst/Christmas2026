# Epic: Easter party (Spring Hop) 🐣

**Depends on:** [Epic 0: Seasons foundation](00-seasons-foundation.md)
**Target:** Easter Sunday, **March 28, 2027**. Content freeze one week before, with a family playtest the weekend before.

**Goal:** a spring party for the same TV-and-phones setup. It suits younger kids (egg hunts are the heart of the day) and works in daylight, with people dipping in and out between the egg hunt and lunch.

## Theme

| | Christmas | Easter |
|---|---|---|
| Name | North Pole Party Night | **Spring Hop** (working title) |
| Host | Head Elf 🎩 | **Head Bunny** 🐰 |
| News | North Pole News | **The Meadow Gazette** |
| Notes | Holiday Notes 💌 | **Egg-mail** 🥚 |
| Palette | Pine, cranberry, gilt | Pastel: lilac `#b9a3e3`, mint `#a8e6cf`, butter `#ffe08a`, blush `#ffb3c1`, with deep meadow green `#2f5d3a` for contrast. Check WCAG AA on every pair, because pastels fail easily. |
| Backdrop | Snowfall | Drifting petals plus the odd butterfly. Respect reduced motion. |
| Score rail | Garland ornaments | **A string of painted eggs**, each egg a player |
| Sounds | Sleigh bells | Birdsong intro, wooden chimes, a cartoon "boing" for correct answers |
| Avatars | Reindeer, snowman… | Bunny, chick, lamb, duckling, bee, butterfly, frog, hedgehog, plus shared fox and owl |
| Surprises | Santa's Mystery Gift | **The Golden Egg** 🥚✨ |

## Games

### New for Easter
1. **Egg Hunt** 🥚 *(flagship, M)*: the TV shows a garden scene in a grid, with eggs hiding behind bushes. Each phone shows the same grid, and you tap a square to search it. Eggs you find are yours, but searched squares are shown to everyone, so it's a race and you also learn where not to look. A golden egg is worth 5×. Rounds get bigger gardens. Kids can play with no reading at all.
2. **Basket Balance** 🧺 *(push your luck, S)*: a re-skin of Cookie Jar Dare. Stack eggs in your basket and stop before it tips. It reuses `CookieJarGame` with season wording, which is a good test of the foundation.
3. **Egg Roll** 🥚➡️ *(timing, M)*: tap to give your egg a push down the hill. Too soft and it stops short; too hard and it cracks. Closest to the finish line without cracking wins. Reuses the Chimney Drop timing core.
4. **Paint the Egg** 🎨 *(drawing, S)*: draw on an egg-shaped canvas, then everyone votes on themes ("most likely to hatch a dragon"). Reuses the Sketchy Santa canvas with an egg mask.
5. **Who's Hatching?** 🐣 *(reveal and guess, M)*: the TV shows an egg cracking little by little to reveal an animal, and you guess earlier for more points. Picture-based, so young kids can play.

### Re-skinned (season content only)
- **Reindeer Quiz → Bunny Brain Quiz**: spring and Easter trivia (traditions around the world, animal facts, chocolate stats).
- **Naughty or Nice → Good Egg / Bad Egg**: superlatives.
- **Fibbing Elves → Fibbing Bunnies**
- **Cocoa Estimates → Jellybean Jar**: estimating.
- **Shelf Shuffle → Basket Shuffle**: memory, with spring emoji.
- **Merry Minds**, **Odd Elf Out → Odd Egg Out**, **Sleigh Sort → Egg Sort**: content swaps.

### Not for Easter
Chimney Drop, Secret Santa, Gift Auction (unless re-themed as a "basket auction" later) and Snowball Showdown (sun-melting doesn't make sense in spring, though "Puddle Jumping" could re-skin it).

## Content to write (about 1 day)
- About 60 quiz questions, 40 superlatives, 40 Fibbing prompts, 25 estimation items, 40 ticker facts and 25 interviews.
- Interviews: only public-domain sources (Peter Rabbit, published in 1902, is public domain) or original jokes. **No** trademarked characters (no Peeps, Cadbury or modern cartoon bunnies).
- Family-friendly, and religious-neutral by default. An optional "Easter story" quiz pack an admin can switch on.

## Stories
1. Easter season package: `season.json`, lexicon, tokens, avatars (S)
2. Petal backdrop and egg score rail (M)
3. Spring cue pack (M)
4. Egg Hunt game plus tests (M)
5. Basket Balance re-skin of Cookie Jar (S)
6. Egg Roll game (M)
7. Paint the Egg mask for the drawing canvas (S)
8. Who's Hatching? game, with cracking artwork in SVG (M)
9. Content packs for the re-skinned games (M)
10. Daytime mode: a lighter TV background option for bright rooms (S)
11. Playtest with the family's kids; adjust timers for younger players (S)

## Acceptance
- No Christmas words or assets appear anywhere in an Easter party. An automated check scans snapshots and the DOM.
- A 6-year-old can play Egg Hunt, Who's Hatching? and Basket Balance without help.
- All screens pass the 320×568 phone and 1280×610 to 3840×2160 TV checks.
- Hall of Fame keeps Easter records separate from Christmas ones.

**Estimate:** about 2–3 weeks of evenings after Epic 0.
