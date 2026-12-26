# Epic: Halloween party (Monster Mash Night) 🎃

**Depends on:** [Epic 0: Seasons foundation](00-seasons-foundation.md)
**Target:** Halloween, **Sunday, October 31, 2027**. Content freeze October 20, with a family playtest the weekend before.

**Goal:** a Halloween party for the same TV-and-phones setup. It runs in the evening, often with kids in costume between trick-or-treat runs and adults handing out candy at the door. Halloween is the one holiday where the right amount of scary depends on who's in the room, so the design starts there.

## The big idea: a Spooky Level dial

Before the first game the Head Ghoul picks one of three levels, and **everything** follows it: art, sounds, wording, content and which games are offered.

| Level | For | Feels like | Examples |
|---|---|---|---|
| 🍬 **Sweet** | Little kids | Friendly monsters, smiling pumpkins, no jump scares | "Boo!" is giggly; ghosts wear bowties |
| 🎃 **Spooky** (default) | Mixed ages | Classic Halloween: bats, creaky doors, cobwebs, gentle suspense | Footsteps, howls, the lights flicker |
| 💀 **Scary** | Teens and adults | Darker art, sudden stings, creepier prompts | An occasional sharp sting, a red palette, unsettling stories |

- **How it works:** the level is a room setting, like Pace and Surprises, and content items carry a `level` tag, so each level draws from what's allowed. Sound cue packs have variants per level.
- **Jump-scare rule:** sudden loud cues are off below Scary, and never happen while someone is mid-tap in a timing game.
- **Phones:** buzzing follows the level too. Sweet never buzzes hard.
- **Accessibility:** Reduce motion turns off flicker and shake at every level, and flashing stays well under 3 flashes a second.

## Theme

| | Christmas | Halloween |
|---|---|---|
| Name | North Pole Party Night | **Monster Mash Night** (working title; check the name is clear to use before the big launch, or use "Haunted House Party") |
| Host | Head Elf 🎩 | **Head Ghoul** 👻 |
| News | North Pole News | **The Midnight Howler** 🐺 |
| Notes | Holiday Notes 💌 | **Spirit Messages** 🕯️ (anonymous notes are "from a ghost") |
| Palette | Pine, cranberry, gilt | Night purple `#2a1640`, pumpkin `#ff7a1a`, slime `#8fe34a`, bone `#f2ead8`, blood red `#b3142a` (Scary only); deep dark backgrounds are the default |
| Backdrop | Snowfall | Drifting fog, bats across the moon, fireflies (Sweet) |
| Score rail | Garland ornaments | **A row of jack-o'-lanterns** that light up as players score |
| Sounds | Sleigh bells | Organ and theremin-style synth, creaky door intro, owl hoots, a cackle on the scores screen |
| Avatars | Reindeer, snowman… | Ghost, pumpkin, bat, black cat, mummy, vampire, witch hat, skeleton, spider, Frankenstein-style monster, werewolf, candy corn, plus shared fox and owl |
| Surprises | Santa's Mystery Gift | **Trick or Treat!** A random player gets a choice on their phone: take a sure treat (+150) or gamble on the bag (+400 or −100) |

### Costume mode (S–M)
Players dress their avatar: pick a base avatar, then a costume layer (witch hat, cape, mask, bandages). It's built from layered SVG and emoji, with no photo uploads, so there's nothing to moderate. A **Costume Contest** award on the podium, voted on during the scores screens, gives the in-costume kids something to show off.

## Games

### New for Halloween
1. **Who's the Vampire?** 🧛 *(social deduction, flagship, M)*: one or two players secretly get "vampire" on their phone, and everyone else gets the same secret word, like "graveyard". Each player gives a one-word clue on their phone, and the vampires bluff without knowing the word. Then everyone votes. Villagers score for catching a vampire; a vampire who isn't caught, or who guesses the word, scores big. Builds on Odd Elf Out and the voting code. Sweet level calls it "Who's the Ghost?" with friendly art.
2. **Haunted Doors** 🚪 *(push your luck plus choice, M)*: a hallway of doors on the TV. Each round you pick a door on your phone, behind which is candy, a bigger candy, or a monster that takes half your bag. Everyone sees what's behind every door in a dramatic reveal. Stop at any time to bank your bag. Shares its scoring with Cookie Jar and uses the secret-value pattern, so door contents are never sent early.
3. **Monster Mash-Up** 🧟 *(drawing telephone, S)*: draw a monster's head, pass it, then the body, then the legs, with each part's join line showing at the edge. The TV reveals the full monster and everyone votes on names. Reuses the Sketchy Santa canvas and Elf Telephone passing. Pure joy for kids.
4. **Lights Out** 🔦 *(memory in the dark, M)*: the TV room goes dark and a flashlight beam sweeps over a creepy scene. Remember what you saw (how many bats? what was on the shelf?). Re-uses the Shelf Shuffle core, staged differently.
5. **Pumpkin Carving** 🎃 *(speed and precision, M)*: trace the stencil on your phone with your finger. Accuracy plus speed scores, and the TV shows all the carved pumpkins glowing together. It's the drawing canvas with a target path and a scoring check.
6. **Spooky Story Chain** 📖 *(collaborative, S, adults and older kids)*: the TV starts a story with one line, and each player adds the next sentence in turn. The room votes for the best twist. Great with 💀 Scary content.
7. **Graveyard Shuffle** 🪦 *(timing, S)*: tap to sneak forward when the ghost looks away, and freeze when it turns. The genre is familiar, but this version is original: the ghost's turn is a hidden timer, and moving while it's looking sends you back. Uses the secret-timer feature from Cookie Jar.

### Re-skinned (season content only)
- **Reindeer Quiz → Fright Night Quiz**: Halloween history (Samhain, jack-o'-lantern origins), monster lore, candy facts, and public-domain horror (Dracula, Frankenstein, Poe).
- **Naughty or Nice → Trick or Treat?**: superlatives ("most likely to survive a haunted house").
- **Fibbing Elves → Fibbing Ghosts**
- **Cocoa Estimates → Candy Count**: how many candy corns in the cauldron?
- **Cookie Jar Dare → Candy Bowl Dare**: grab candy before the homeowner comes back.
- **Gift Auction → Haunted Auction**: bid on cursed objects.
- **Odd Elf Out → Odd Ghoul Out**, **Merry Minds**, **Sleigh Sort → Monster Sort**: content swaps.

### Not for Halloween
Chimney Drop, Secret Santa and Snowball Showdown.

## Content to write (about 1.5 days, because of the three levels)
- About 70 quiz questions, 40 superlatives, 40 Fibbing prompts, 25 estimation items, 60 secret words for Who's the Vampire, 30 story openers, 40 ticker facts and 25 interviews.
- Every item tagged 🍬, 🎃 or 💀. Sweet needs enough items on its own to fill a party.
- Interviews: public-domain characters only, like Dracula (Stoker, 1897), Frankenstein's creature (Shelley, 1818), Poe's raven and the Headless Horseman (Irving, 1820). **No** modern film monsters, slasher characters or brand mascots, and no trademarked candy names (say "chocolate bar", not the brand).
- Cultural care: present Día de los Muertos respectfully, as its own tradition with facts and not costumes or caricature, or leave it out. No real-world tragedies in Scary content.

## Stories
1. Halloween season package: `season.json`, lexicon, tokens, avatars (S)
2. **Spooky Level dial**: room setting, content filter, cue variants and buzz levels (M)
3. Fog and bats backdrop, jack-o'-lantern score rail (M)
4. Halloween cue packs, three variants (M)
5. Costume layers on avatars, plus a Costume Contest award (M)
6. Who's the Vampire? game plus tests, with role secrecy covered by tests (M)
7. Haunted Doors game, with door contents kept off the wire (M)
8. Monster Mash-Up, a 3-part drawing pass (S)
9. Lights Out memory variant (M)
10. Pumpkin Carving, tracing with a scoring check (M)
11. Graveyard Shuffle on the secret-timer pattern (S)
12. Trick-or-Treat surprise variant (S)
13. Content packs across three levels (M)
14. **"Doorbell pause"**: the Head Ghoul's phone gets a 🔔 button that pauses the game with a "Back in a sec, trick-or-treaters!" screen and resumes it. It's the same feature as Thanksgiving's halftime mode, so build it once (S).

## Acceptance
- On 🍬 Sweet there are no sudden loud sounds, no dark art and no scary prompts. An automated check scans content tags and the cue pack.
- Who's the Vampire never reveals a role in any view sent to another player. Tests cover every view.
- No Christmas words or assets appear (the same check as Easter and Thanksgiving).
- Flicker and shake effects respect reduced motion. Flashing stays under 3 Hz.
- All screens pass the phone and TV size checks, in both the dark and the very dark palettes (check contrast on purple).

## Risks
- **Too scary for little ones:** mitigated by the dial, with Spooky as the default and the Head Ghoul shown a preview of each level.
- **Too dark to read on a TV in a dark room:** test contrast at night, at TV brightness, and keep text on bone or pumpkin panels.
- **Social deduction needs 4 or more players:** with fewer, Who's the Vampire stays hidden in the lobby list.

**Estimate:** about 3 weeks of evenings after Epic 0. It's slightly bigger than Easter or Thanksgiving because of the Spooky Level dial and costume layers, and both are reusable later (a Kids' mode could use the dial).
