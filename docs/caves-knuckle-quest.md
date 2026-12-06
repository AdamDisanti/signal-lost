# Knuckle Down: earning the Gaussian Brass Knuckles in the Crystal Caves

Branch `feature/caves-knuckle-quest` (12-02, from `main` at the sound-polish merge). The Crystal Caves get a quest of their own, before Cavendish's three jobs, that earns the player the **Gaussian Brass Knuckles at tier I**. It is built the way the Mudlands earns the car: learn the gear, then prove it, then report back. Once earned, the knuckles stay for every later stage of the session.

Before this branch the knuckles and fists only existed in the final boss level and the melee test arena ([melee rage](melee-rage.md)). Nothing in story play unlocked them.

**Update (12-05, combat refinement):** the player now has **bare fists from the start** (no knuckles, low damage), so the forge upgrades the fists to Knuckles I rather than adding them. The caves are now the second stage. Knuckles II comes from beating Clutch in the Mudlands and III from beating Briarwing in the desert, and the V finisher became the smash (left and right click together). The forge's item card now also lists the ground smash and the healing. See [melee rage](melee-rage.md). Below, "no fists before the quest" is out of date; the rest stands.

## What the player does

1. **Talk to Cavendish.** His welcome now ends by sending you to a gauss forge below the camp, to the west. The scanner wakes up here (it used to wake on job 1), points at the forge, and the respawn moves to the camp fire.
2. **Use the forge (E).** A metal bench with two glowing knuckles on it, and an anvil beside it. The knuckles go into the pockets as the key item `gauss_knuckles`, and an item card explains the controls: **Q** cycles laser, scanner and fists; **left click** punches (jab, cross, heavy hook); a punch at an enemy within 9 m flings you onto it. The fists are on Q straight away, in the same scene, with no reload.
3. **Punch away three cracked stones** that half-block the cave mouth. Counter on the HUD ("Stones: 1 / 3"). A laser bolt does nothing to them and shows "It's too tough for bolts. Put your fists up and punch it." The stones show thin cracks from the start, and each punch adds a heavier set, so the third Knuckles I punch crumbles one in dust, smoke and a low rumble.
4. **Report to Cavendish.** The scanner now leads back to him. He pays 5 scrap metal, then gives the Beetles pointer that used to end the welcome, and job 1 ("Ticket to Ride") starts.

Cavendish's reminders cover each step if you talk to him mid-quest. The forge and the stones do nothing until the story arms them: the stones cannot be broken before the forge is used, and the forge cannot be used twice.

## What the player gets: Knuckles I

Tier I only. A bare-fist combo is 9 / 9 / 16; Knuckles I multiplies it by 1.35 (12 / 12 / 22) and adds +8% run speed with the fists up, plus the magnet lunge. Tier II (overcharge marks, chain lightning, right-click pull) and tier III (finishers, **V**) stay locked in the caves, and there is no double jump, because the quest gives no Moon Shoes. The melee HUD panel reads **GAUSS KNUCKLES I** and "Punch to lunge at enemies". The rage meter comes with the fists, as it does everywhere melee is on.

The finale is unchanged: `FinaleLoadout` still hands out Knuckles III and Moon Shoes III. Key and gamepad bindings were not touched (the finisher still has no gamepad button).

## Carry-over to later stages

- `KnuckleUnlock` (`Scripts/Melee/KnuckleUnlock.cs`) attaches to every scene's player at runtime, so the shared Player prefab is unchanged, and does nothing until the knuckles are earned.
- Earned means the pockets hold `gauss_knuckles` or the session flag `MudlandsProgress.KnucklesFlag` is set. The flag is there because pockets don't carry between scenes yet; it works exactly like `PermitFlag` does for the car, and it is set the moment the pockets hold the item.
- When earned and the player has no `MeleeLoadout`, it adds one at **Knuckles I and Moon Shoes 0**. A player that already has one (the finale, the melee arena) is left alone.
- `MeleeLoadout` defaults to tier III for both, so adding it with no changes would have given everything away. `KnuckleUnlock` sets the tiers straight after adding it, and `FinaleLoadout` now sets tier III explicitly on an existing loadout, so the finale reaches III even when the caves' unlock added it first.
- Before the quest, there are no fists at all: Q keeps its plain laser and scanner swap.

## The Quartz Bat fix

While testing the knuckles it turned out **punches did no damage to Quartz Bats**. The bat only let damage through from a laser swing or a shot at its crystal; a punch is neither, so every punch did 0. A punch now hits a bat exactly as hard as the laser's melee swing at the same combo step (10 / 10 / 20), whatever the knuckle tier and rage.

A read through every place an enemy changes the damage it takes found no other enemy that refuses punches. Some melee-only side effects still only look for the laser swing and do not trigger from punches (duel bosses' extra stagger, a latched Spark Tick being swatted off, the Roadblock Turtle's flip check); the enemies still take the punch damage itself. See [Quartz Bat](quartz-bat.md).

## Where things are

| Thing | Place |
| --- | --- |
| Gauss forge | (102, -188), the ledge's west end: about 43 m from the cave mouth and 53 m from camp, off the dock-to-camp and camp-to-cave sight lines |
| Forge's flat ground | `CrystalCavesTerrain.ForgePad`: the real terrain is eased level there (flat within 3.5 m, blending back by 9 m, at the ground's own height under its centre), so it looks like the rest of the ledge and needs no platform. After the ledge is decorated, bushes, rocks and trees within 6 m are removed (`ForgePadClearRadius`), so nothing else on the ledge moves |
| Cracked stones | Just outside the cave portal, at (114, -152), (119.5, -151) and (125, -152.5), with gaps of 2-3 m between them. The middle one is turned round so they don't read as copies |
| Scene objects | *Crystal Caves Story > Knuckle Down*: **Gauss Forge** (with **Anvil**) and **Cracked Stone 1-3** |

### The art

Everything is generated in code in the level's own flat-shaded low-poly style; no assets were imported.

- **Forge:** a dark-metal bench (the Geode Bear's cell metal) with a glowing coil core under each knuckle, and a small anvil beside it, its horn pointing away from the bench. The anvil has a collider and sits outside the bench's E prompt.
- **Cracked stones:** each is a cluster of four pale blue-grey faceted slabs: a tall leaning one, a mid one and two low blocks, leaning slightly, sunk 0.3 m into the ground so no gap shows on uneven ground. The pale colour (material `KnuckleCrackedStone`) stands apart from the cave's grey cliffs, brown ledge rock and crystals, so the player won't take them for rock they can punch elsewhere.
- **Cracks:** three sets of thin dark lines, each cut a hair off a slab's face and running down it from near the top; more, longer and wider each set. Set 1 shows from the start, sets 2 and 3 appear as the stone takes punches.

Meshes are saved under `Prefabs/Enviornment objects/CrystalCaves/Meshes/` as `TaskCrackedStone` and `TaskCrackedStoneCracks1` to `3` (the folder's spelling is the project's).

### How the stones break

`PunchPost` (`Scripts/Story/PunchPost.cs`) is a `Health` (30) with a damage rule: it takes damage only while the story has it armed and only while a punch is dealing it (`RageMeter.DealingMelee`, a small addition that tells a punch from a bolt, a laser swing or an explosion). Three Knuckles I punches (12 + 12 + 22) break it. Each hit re-reads its health and shows the right crack set, with a small sand puff; breaking hides the stone, bursts sand and smoke, plays the cave's `stone_rise` rumble at a lower pitch, turns off its collider and its scanner signal, and tells the story.

## How it is built

| Piece | Where |
| --- | --- |
| Quest flow: `Stage.Knuckles` and `Stage.KnuckleReport` between the welcome and job 1, the welcome's new ending, the report, the reminders | `Scripts/Story/CavesStory.cs` |
| Stones | `Scripts/Story/PunchPost.cs` |
| Unlock and carry-over | `Scripts/Melee/KnuckleUnlock.cs`, `Scripts/Inventory/KeyItems.cs` (`gauss_knuckles`), `Scripts/Mudlands/Story/MudlandsProgress.cs` (`KnucklesFlag`) |
| Finale loadout sets tier III on an existing loadout | `Scripts/Finale/FinaleLoadout.cs` |
| Punch-versus-bolt test | `Scripts/Melee/RageMeter.cs` (`DealingMelee`) |
| Bat accepts punches | `Scripts/Enemies/Caves/QuartzBat.cs` |
| Item card title fits on one line | `Scripts/UI/GameplayOverlay.cs` |
| Forge, anvil, stones, crack kits, placement, validation | `Editor/CrystalCavesStory.cs` (part of `CrystalCavesBuilder`) |
| Forge pad terrain | `Editor/CrystalCavesTerrain.cs`, `Editor/CrystalCavesBuilder.cs` (clearing the scatter) |

The story links the forge and stones through two fields, `forge` and `posts`. The quest drops into the level without re-installing the rest of the story: *Signal Lost > Crystal Caves > Install Knuckle Down Quest* (batch: `CrystalCavesBuilder.InstallKnuckleQuest`) adds or replaces only the forge, anvil and stones and links them, leaving every other hand edit alone. The full *Install Crystal Caves Story* builds it too, and *Validate Crystal Caves Story* checks it (forge and stones exist and carry a scanner signal, the stones have health and a collider, everything is outside the camp's 16 m clear radius, clear of every job's zone and task, and walkable from the camp).

The forge's flat ground is part of the landscape, so moving the forge in the scene is not enough: change `ForgePad` and run *Rebuild Crystal Caves Environment* (the scene keeps its instance), then *Install Knuckle Down Quest*. Re-running the install after hand-moving the stones puts them back at the coded positions.

### The scanner and Cavendish

The caves' Cavendish had no scanner signal of his own, so "head back to Cavendish" left the scanner on the nearest creature, inside the cave. `CavesStory` now adds a signal to him when the story starts if he has none. This also fixes every other hand-in in the caves (the three ship parts and the final wrap-up), which had the same gap.

### Smoke test

`tools/unity/CrystalCavesStorySmoke.cs` (disposable temp project only, see [Crystal Caves flow](crystal-caves-flow.md)) now walks the new first stage: no fists before the forge; E at the forge once, a second E refused; Knuckles I, Moon Shoes 0 and the flag after it; a laser hit does not break a stone; each punch breaks one; the report, with Cavendish's signal on, pays scrap and starts job 1. `CavesStory.SkipToKnuckles()` and `SkipKnuckleReport()` are the test hooks (`SkipWelcome()` still jumps straight to job 1).

## Checked and not checked

**Checked:**
- The project compiles with no errors and no warnings from the new or changed files.
- The landscape was rebuilt and passed its terrain self-check; the story validator passes, including a walkable path from camp to the forge and to each stone.
- The forge and the stones were rendered from several angles, to check the ground under the forge looks natural, the stones' shape and colour, and the three crack sets.
- Amanda played the quest in the editor over several rounds; the changes listed below came from what she saw.

**Not checked:**
- The automated smoke tests were extended but not run: `CrystalCavesStorySmoke` needs a disposable project copy, and `MeleeSmoke` and `FinaleSmoke` were not re-run after `FinaleLoadout` changed.
- The Quartz Bat fix was not seen in play; other enemies were checked by reading the code only.
- The NavMesh was not re-baked after the landscape rebuild. The ground under the forge moved by less than a metre and the validator still finds the paths, but a re-bake should be followed by checking the route fodder is still on it.
- Carry-over was reasoned from the code and the stage-skip testing keys, not walked through in the Wasteland.

## Changes made after review

- The forge first stood on a flat stone platform. The platform is gone: the ground itself is flattened, and the forge sits further west, away from the cave mouth.
- The stones first looked like round boulders. They were remodelled as clusters of pale faceted slabs, keeping the cracks and the further-cracking-on-each-punch logic.
- The crystal posts the quest first used were replaced by the cracked stones, so the player doesn't conclude the knuckles can break crystals or the level's smooth rock.
- A floating cylinder on the bench was replaced by the anvil.
- The item card's title ("Gaussian Brass Knuckles") wrapped into the description. Card titles now stay on one line and shrink from 40 pt to 24 pt to fit; short titles look as before. This is in the shared item card, so it applies to every item card.
- The scanner led into the cave after the last stone instead of to Cavendish (see above).
- Punches did nothing to Quartz Bats (see above).

## Not done

- Tier II and III as rewards, any shop sale of knuckles or shoes, Moon Shoes in the caves.
- Any key or gamepad binding, including the gamepad finisher.
- Changes to the three jobs, the Cave Axolotl or the boat.
- Persistence beyond the session: the key item is saved with the pockets and the flag is session-only, like the car's permit.
- Mini-boss and duel-boss melee extras (stagger, swat) for punches.

## Test checklist

1. Open `Assets/Scenes/Large Areas/CrystalCaves.unity` and press Play. Q only swaps laser and scanner; there are no fists.
2. Talk to Cavendish; follow the scanner to the forge. The bench stands level on ground that looks like the rest of the ledge, with no bushes or rocks close by, and it can't be seen from the dock.
3. E at the forge: the item card shows with the title on one line; the knuckles vanish; a second E does nothing; the quest text reads "Stones: 0 / 3".
4. Q to the fists: the panel reads **GAUSS KNUCKLES I**; right click, **V** and a mid-air jump do nothing extra.
5. At the cave mouth, shoot a stone with the laser: nothing happens but the hint. Punch it: each punch adds cracks; the third crumbles it. Break all three; the text says to head back.
6. Raise the scanner: it points at Cavendish, not into the cave. Talk to him: +5 scrap metal, then job 1 starts.
7. Punch a Quartz Bat while it hangs low after a swoop (about two punches); punch a gem ram, porcupine and snail.
8. Die before the forge, and press E twice at the forge: the quest still works and the knuckles come once.
9. Press Left Arrow then Right Arrow (the stage-skip testing keys) to reload the caves: the fists are there at tier I with no quest. Skip on to the Wasteland: tier III with **V**, right click and Moon Shoes III.
