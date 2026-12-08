# Knuckle Down: earning the Gaussian Brass Knuckles in the Crystal Caves

Branch `feature/caves-knuckle-quest` (12-02, from `main` at the sound-polish merge). The Crystal Caves get a quest of their own, before Cavendish's three jobs, that earns the player the **Gaussian Brass Knuckles at tier I**. It is built the way the Mudlands earns the car: learn the gear, then prove it, then report back. Once earned, the knuckles stay for every later stage of the session.

Before this branch the knuckles and fists only existed in the final boss level and the melee test arena ([melee rage](melee-rage.md)). Nothing in story play unlocked them.

**Update (12-05, combat refinement):** the player now has **bare fists from the start** (no knuckles, low damage), so the forge upgrades the fists to Knuckles I rather than adding them. The caves are now the second stage. Knuckles II comes from beating Clutch in the Mudlands and III from beating Briarwing in the desert, and the V finisher became the smash (left and right click together). The forge's item card now also lists the ground smash and the healing. See [melee rage](melee-rage.md). Below, "no fists before the quest" is out of date; the rest stands.

**Update (12-06, branch `fix/crystal-caves`):** Amanda replaced the one-press forge with a mini-game, played entirely outside the caves, and the cracked stones with crystals that seal the cave mouth. Where the sections below disagree with this one, this one is current.

### The forge mini-game

Two steps, both outside the caves: gather three parts with the forge hammer, then forge them at the anvil in a focus-ring mini-game, after the Quidditch focus challenge in Harry Potter: Hogwarts Mystery (Amanda, 12-06). There are no weak spots anywhere: not on the nodes, not on the anvil. Nothing can be skipped and nothing can fail for good; falling short only means re-heating the blank and going again.

**1. Gather three parts.** Three nodes stand on the ledge: a **brass scrap pile** (brass plating) on the ledge's west side (104, -168), a **gauss ore rock** (coil core) between the camp and the cave mouth (128, -160), and an **old machine casing** (knuckle frame) south-east of the camp (156, -188). E on a node lends the **forge hammer**; any hammer hit counts (sparks, a ding, a little camera shake), and three break the node for good and give its part. Dark cracks show the progress on the heap's rocks: none at first, a few after the first hit, more after the second (`ForgeNode.crackStages`, built as "Cracks 1" and "Cracks 2" under each node). The quest text counts "Parts: N / 3", and the scanner leads to the nodes, then to the forge. E at the forge before all three parts are in says which are missing.

**2. Forge.** With the parts in, E at the forge starts an attempt:

- **The close-up.** The player is set at the anvil (`ForgeBench.stand`, on the camp side) looking down at the hot blank, holding the hammer. They are held in place with the controller still on (`FirstPersonController.Hold`, and its menu mode to free the cursor); switched off, the controller hides the body and its arms, and the hammer would hang in the air. The OS cursor is hidden and kept in the window. A 3-2-1 count runs first, with the dot already out and following the cursor, so the player starts where they mean to.
- **Targets.** Six, one at a time, two over each of three screen areas that stand for parts of the knuckles (the finger rings at the top, the left and right bolsters), shuffled so no area comes twice in a row, each a little off its area's middle.
- **The focus ring.** Each target is two dashed circles (70 and 50 px radius on a 1080p screen, scaled with the screen) with a green band between them, and a solid ring that closes from 150 px onto the inner dashed circle over 1.6 s and opens out again, over and over. The ring shows the grade a hit would get right now: green, yellow or white.
- **Click to strike (Adam's playtest, 12-07).** Pushing the dot into the circles was hard to time and it wasn't clear what to press, so now the dot goes onto the target and a **left click** (or the pad's A or right trigger) strikes; the ring's size at the click is the grade, as before. A cue under the target says "move the dot here", "click when green" or "CLICK!" (green while the ring is in the Perfect band), the countdown shows the rule, and the panel's hint reads "Move the dot onto the circle, then LEFT CLICK when the ring turns green". A click off the target is not a strike. The quest text now also says to raise the scanner to find the mining spots (the nodes carry quest signals), and the crystals sealing the mouth can't be punched and show no health bar until the player has told Cavendish about the knuckles (in person or by radio).
- **The dot.** A blue orb in a brass rim follows the mouse with a slight catch-up; the gamepad's right stick moves it too. Pushing it into the dashed circles (its middle crossing the outer one, having come from outside) is the hit, and the ring's size at that moment is the grade: between the dashed circles **Perfect**, up to 100 px **Great**, wider **Good**. A target with no hit in 10 s is a **miss**; its seconds-left timer, above the target, turns red for the last 3 s.
- **The heat bar.** Perfect fills 25 %, Great 20 %, Good 15 %, a miss nothing. Each hit swings the hammer onto the blank by itself (the arm's slam, sparks, a gong, bigger for a better grade); a miss is a dull clink. The attempt ends at 100 %, or as soon as 100 % can no longer be reached.
- **Falling short.** The blank goes cold and grey and the player is let go with the hammer back. **E on the bellows** heats it again, then E at the anvil starts over from an empty bar. The bellows are for this only.
- **The panel** along the bottom is the Skimmer repair's (`PitCrewTryout`) in the game's orange: the title and target count, a one-line hint, a flat knuckle-duster drawing whose area being worked is outlined and whose worked areas glow warmer, and the heat bar. A grade pops over each target as it is hit, for 0.5 s with a short fade, so it is gone before the next target shows (it used to linger onto the next one).
- **The knuckles.** A full bar makes them: the blank goes and the **Gaussian Brass Knuckles** lie on the bench beside the anvil. E on the forge equips them (Amanda, 12-07: on purpose, not straight away), and only then come the item card and Knuckles I. Until then the quest text and Cavendish say to take them.
- **Pauses and deaths.** Targets hold still while the game is out of focus or a menu is open. If the player dies mid-attempt, the attempt is dropped and the blank stays hot.

The numbers are serialized on `ForgeBench` for tuning in play. Test hooks: `ResolveCircleForTests(ringRadius)` ends the current target as if hit with the ring at that size (wider than the ring gets is a miss), `GradeFor(ringRadius)`, `Complete()` (a full bar) and `Equip()`.

**The hammer is only for this.** `ForgeHammer` is not part of the player's gear: it lives at the forge, hidden, and only a node or the forge can lend it. While it is lent the laser, scanner and fists are put away (`PlayerGear.Holster`), number keys and the wheel do nothing, and left click swings it at that one target (anything else under the crosshair is a miss). At the anvil it swings by itself and clicks do nothing. It goes back when the target is finished, when the player walks more than 6 m away, or on death. The nodes have no `Health`, so bolts, punches and blasts don't touch them.
It sits in the right fist the way the laser's pistol grip does (`MechanicModel.LaserHold`): the handle runs up through the fist, held 10 cm up from its end, with the head above it. The arm swings it with the laser's overhead slam clip (`PlayerArms.HoldRight`), and the hit lands at the slam's moment of impact (0.55 of a 0.6 s swing). The head's flat face points where the laser's muzzle would, so it leads the blow, not the side of the head (Amanda, 12-06: the hammer was held by its end and struck side-on).

**Flat ground.** Each node stands on a pad the terrain levels itself (`CrystalCavesTerrain.NodePads`: on grid corners, flat within 6 m, easing back by 8 m, at the ground's own height, applied after every other shaping of the ledge so nothing can tilt them), with bushes, rocks and trees kept 6 m clear, the same way as the forge. Each node is a heap of four chunky faceted boulders leaning together, in pale blue-grey (`ForgeNodeRock`, after Amanda's reference picture of blocky low-poly rocks), sunk 0.22 m into the pad. Its part shows between them: brass nuggets and bent plates, cyan gauss crystal shards, or a rusted casing with its lid and vent. One mesh per node (`ForgeNode1` to `3`), with a mesh collider so the hammer lands on the real rock. The validator checks each node's spacing (25 m apart, 22 m from the camp and 18 m from the forge so their pads don't meet, off the cave mouth and out from under the cave roof), that the ground is level within 0.1 m on a 2.5 m ring, that the model's foot is between 0.4 m under the ground and 2 cm above it, and that nothing else overlaps it.

### The crystals sealing the cave mouth

The three cracked stones are now three big cyan crystal clusters (the gauss coil's colour), side by side just outside the doorway (Amanda, 12-06: the right side of the opening showed, because the cliff front slants and the right crystal stood inside it). They stand on a line along the slanted cliff front (`T.DoorFront`), 1.5 m out, centred on the opening (11 m wide), 4.6 m apart, scaled 1.45 / 1.5 / 1.45, so the dips between their tips stand above the arch's top and their outer ends pass its sides. Inside a cluster the side crystals lean only 3 degrees, so no dark shows between the tips. Each is a tall crystal, a big one either side and two small ones at the foot. Together they close it, so **the cave can't be entered until the knuckles break one**. Breaking any one opens a way through, but the quest still wants all three. They keep the stones' cracks, three sets with more on every punch. The cracks are now a darker shade of the crystal's blue (`SealingCrystalCrack`), not black. Every crystal of a cluster gets the same number per set, one on its front and one on its back, at its own place, so no single crystal is covered while the rest have one (Amanda, 12-06). They keep the stones' rules: punches only, 30 health, so three Knuckles I punches each. A punch or smash damages one crystal only, and the crystals' boxes meet along their line without overlapping (Amanda, 12-07: one break used to take a second crystal with it). The validator sweeps along the crystals' line, 6.3 m either side of the opening's middle, for a gap the player's capsule fits through, from 0.5 to 4.5 m up. It also checks the strip from each end back to the cliff face, so nobody walks round. `SkipWelcome()` (tests and debugging) hides them, since it skips the quest.

Note: on 12-02 the crystal posts were swapped for stones "so the player doesn't conclude the knuckles can break crystals". Amanda chose crystals again on 12-06; the cracks are what mark these ones as breakable.

### Where it is

| Piece | Where |
| --- | --- |
| The hammer, the nodes, the forge and its bellows | `Scripts/Story/ForgeHammer.cs`, `ForgeNode.cs`, `ForgeBench.cs`, `ForgeBellows.cs` |
| Parts, forge and crystal quest text, reminders | `Scripts/Story/CavesStory.cs` (`forge`, `nodes`, `posts`) |
| Models, placement, validation | `Editor/CrystalCavesStory.cs` (`BuildHammer`, `BuildForge`, `BuildNode`, `BuildCrystalWall`) |
| Node pads | `Editor/CrystalCavesTerrain.cs` (`NodePads`), `Editor/CrystalCavesBuilder.cs` (clearing the scatter) |

Moving a node means changing `NodePads`, then *Rebuild Crystal Caves Environment* and *Install Knuckle Down Quest*. The NavMesh was not re-baked for the pads (they move the ground by centimetres; the validator still finds every path).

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
