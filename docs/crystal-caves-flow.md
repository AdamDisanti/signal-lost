# Crystal Caves: level flow

A walk-through of the Crystal Caves level flow. **Built on `feature/crystal-caves` (11-15)**, apart from the route fodder (skipped for now). See [How it was built](#how-it-was-built) at the end. The world itself is in [crystal-caves.md](crystal-caves.md). Positions are map metres (480 x 480 m, +Z north, centre 0,0).

## At a glance

1. Arrive by boat at the dock and meet Cavendish at camp.
2. **Knuckle Down:** gather three parts on the ledge with the forge hammer, forge the Gaussian Brass Knuckles (tier I) at the gauss forge below the camp in its mini-game, punch through the three crystals sealing the cave mouth, and report back.
3. Do three jobs in a fixed order. Each is: three tasks, a mini-boss duel, a trophy on the rack, then a talk with Cavendish, who takes the boss's ship part.
4. Buy the **Crystal Disruptor** from Eugene whenever you can afford it.
5. When Cavendish holds all three ship parts, and you own the Disruptor, enter the deep chamber and fight the Cave Axolotl.
6. It drops the **Flight Control Module**, which clears the stage.
7. Walk out of the cave on your own with the module and the Axolotl's gill frond, and set the frond on the rack. Then Cavendish at camp says you are done with the caves and can depart on the boat.

## The map

**12-07 (Adam's playtest, round 3): the cave is cut down to its top ledge.** Everything now happens on one oval ledge just inside the mouth, about 156 x 112 m (centre (36, -95)). That is about 13% of the old cave floor: about a third of its width and length. It can't be smaller and still hold the Axolotl's 30 m arena. The deep level is still there as scenery, 16 m down, behind an invisible wall that runs round the ledge's edge from below the floor up into the ceiling. Nothing on the deep level is in play, and the ramp is gone. The mountain outside is unchanged. The table below is the new layout; the old one is in the git history.

| Place | Position | Role |
| --- | --- | --- |
| Camp, cove and dock | South-east ledge. Camp (150, -166), dock about (140, -216) | Spawn and respawn point (the camp). Cavendish gives every job. Four trophy stands. The boat arrives and departs at this one dock |
| Cave mouth | (118, -128), facing south | Only way in. The tunnel opens onto the ledge at about (96, -86) |
| The ledge | Oval, centre (36, -95), radii 78 x 56 m | The whole playable cave. Floor about 18 m above sea level; an invisible wall at its edge (`Ledge Wall (invisible)` in the environment prefab) |
| Beetles zone | (4, -118), r 24 m | Job 1, south-west |
| Shard Mole zone | (48, -122), r 24 m | Job 2, south |
| Geode Bear zone | (72, -76), r 24 m | Job 3, north-east, just inside the way in |
| Cave Axolotl chamber | (0, -74), 64 x 52 m oval | Finale, north-west. Its four crystal pillars and seven hidden chamber chameleons stand there from the start |

- The fights come one after another, so the zones can sit close together; only the chamber has things standing in it all the time.
- Deep water costs 15 health and puts you back on land.
- Nothing wanders the cave. Every enemy belongs to a fight zone, a route group or the Axolotl chamber.
- Job 1's zone is about 270 m from camp. There is no shortcut, and every hand-in is at camp.

## Quests

The model is the desert's `DesertStory` and `QuestTask`.

### Knuckle Down (before job 1, 12-02)

The caves' new gear, earned the way the Mudlands' Learner's Permit earns the car: learn it, then prove it. Amanda's decisions: tier I only, a quest of its own before the jobs, carried to later stages, no key binding changes. The full write-up (art, how the stones break, carry-over, checks) is in [Knuckle Down](caves-knuckle-quest.md). **12-06:** the one-press forge became a mini-game (three gather nodes, then a focus-ring forging mini-game at the anvil; how it plays is in that doc's "The forge mini-game") and the stones became crystals that seal the cave mouth; see that doc's 12-06 update. Steps 2 and 3 below are out of date where they differ.

1. Cavendish's welcome ends by sending you to the **gauss forge**, a metal bench with an anvil beside it, at the ledge's west end, (102, -188): about 43 m from the cave mouth and 53 m from camp, off the dock-camp and camp-cave sight lines. The terrain levels the ground there itself (`CrystalCavesTerrain.ForgePad`: flat within 3.5 m, easing back into the slope by 9 m, at the ground's own height), so it looks like the rest of the ledge, and the environment keeps bushes, rocks and trees 6 m clear of it. The scanner wakes up here (it used to wake on job 1) and points at the forge, and the respawn moves to the camp fire.
2. **E at the forge:** the key item `gauss_knuckles` goes in the pockets, with an item card for the controls (2 for fists, 1 laser, Q scanner, the wheel cycles; left click punches; punching an enemy within 9 m flings you onto it). From then on the fists are on 2 with **Knuckles I** and no Moon Shoes.
3. **Three cracked stones** half-blocking the cave mouth, just outside the portal at x 114, 119.5 and 125 (z about -152), with gaps of 2-3 m between them. Each is a cluster of pale blue-grey faceted slabs (a tall leaning one, a mid one and two low blocks, after Amanda's reference, 12-02), unlike the cave's own rock and crystal. Only punches break them (`PunchPost`, 30 health): a laser bolt does nothing and says to punch it. They show thin cracks from the start, and each punch adds more (three crack sets), so the third Knuckles I punch breaks one. Counter on the HUD.
4. **Report** to Cavendish: the scanner leads back to him (the caves' Cavendish gets a quest signal when the story starts; he had none, so this and every hand-in pointed at the nearest creature). He pays 5 scrap metal and sends you to the Beetles (the line that used to end the welcome).

**Carry over:** `KnuckleUnlock` attaches to every scene's player and adds `MeleeLoadout` at Knuckles I, Moon Shoes 0, once the pockets hold the knuckles or `MudlandsProgress.KnucklesFlag` is set (the session flag, as `PermitFlag` keeps the car). The finale's `FinaleLoadout` still raises both to III. Nothing changed in the key bindings.

- **Order:** fixed. Each boss stays hidden and inactive until its job's tasks are done.
- **Tasks:** all three of a job's tasks are active at once, in any order, with a count on the HUD. Each is an E press. The scanner tracks the nearest.
- **Boss:** walk into the zone and fight. It drops its ship part (walk over it) and a trophy (E to pick up).
- **Rack:** set the trophy on a stand at camp.
- **Hand-in:** talk to Cavendish. The player gives him the ship part, and he keeps it.
- **Trophies:** each boss drops one, a part of the boss: the three mini-bosses and the Axolotl (its Gill Frond), so the camp has four caves stands.

| Job | Tasks | Boss | Ship part | Trophy |
| --- | --- | --- | --- | --- |
| 1. **Ticket to Ride** | Collect concert tickets | The Beetles (Bug Lennon, Paul Arthropodney, George Harrison, Scarab Starr) | Signal amplifier | Elytra |
| 2. **Set in Stone** | Re-seat the crystals the Mole's digging knocked loose | Shard Mole | Antenna array | Mole Hide |
| 3. **Bear with Me** | Restore power nodes | Geode Bear | Power cell | Bear Claw |

Each job's tasks lead the player to its boss, all on the ledge (12-07). Each job's text tells the player to raise the scanner to find them; Set in Stone's says to use the scanner to find the red crystals.

Job 2's loose crystals (12-06) are the size of the cave's own floor crystals, about 4 m long, and glow **red** (no cave crystal is red) while they lie fallen; re-seated, each stands up in the colour of the crystals around it.

### Task positions (rough, check in the editor)

| Job | Positions | Notes |
| --- | --- | --- |
| 1. Tickets | (80, -106), (48, -92), (22, -100) | From the way in west to the Beetles. The last is 25 m from their zone centre |
| 2. Crystals | (-22, -110), (82, -122), (30, -148) | Round the south of the ledge; the last is 32 m from the Mole's zone centre |
| 3. Nodes | (40, -60), (68, -46), (97, -95) | Round the Bear's corner. The last is 31 m from its zone centre |

Every task is outside every fight zone and the Axolotl chamber (12-07; before, at least 38 m from its boss's zone centre, which the ledge has no room for).

**Task text and Cavendish's job dialogue:** drafted, see [How it was built](#how-it-was-built).

## The scanner

- **Raise it with Q.** This holsters the laser. It has a proximity bar and beeps, and **no directional arrow**. This may change if the scanner is upgraded later.
- **Quest signals win at any distance.** While one is on, the scanner ignores creatures.
- **Range:** 200 m.

### Crystal Disruptor

Sold by Eugene for scrap only, at the price already set in his store. The shop keeps the items that still belong here and drops the desert-specific ones. Which stay is decided later.

- With it, hidden crystal enemies are scanner targets and beep.
- To make one emerge, raise the scanner and be near its fake crystal.
- Without it they stay hidden from the scanner.
- The Axolotl fight does not start without it.

### Chameleon override

With the Disruptor, a hidden **route** Chameleon takes the scanner's signal even while a quest signal is on.

- **Radius:** 20 m. Outside it, the quest signal wins. Inside it, the Chameleon's replaces the quest's. If playtests show players losing it, raise it to 25 to 30 m.
- **No tell:** no different tone, colour or message. The player follows it without knowing it leads to an enemy.
- **Ignorable:** the signal stays on the Chameleon until the player leaves its radius.
- **After it emerges:** the scanner returns to the quest it was on.
- **Only the route Chameleons.** Not other enemies, not other levels, and not the Axolotl chamber's Chameleons. Widening it later needs Amanda's approval.
- **Code:** a change to the scanner's priority rule in `ScannerController.ScanForNearestTarget`. It must be opt-in, enabled only by the Crystal Caves upgrade and only for sources marked as Chameleons.

## Enemies

### Mini-bosses

All three are pure duels, as in the desert, with no fodder during the fight. Difficulty ranking: Desert < Crystal Caves < Mudlands.

| Boss | Notes |
| --- | --- |
| Beetles (upper lobe) | Four beetles, 220 health each, one shared fight with no boss bars. Their box-in charge is beaten by jumping as the ring closes. They get angrier as members fall |
| Shard Mole | 3 phases. Claw swipe, tail swoop, burrow with a floor marker, listening after 3 s of silence. Phase 2 adds a claw flurry, phase 3 ceiling shards |
| Geode Bear | 1850 health, poise 200, a step above Pitchclaw. Its yawn slows and blurs for about 2 s |

### Route fodder (Amanda's maps, 11-20)

**12-07: one** (a Quartz Bat by the way in, at (100, -114)). The ledge is mostly fight zones, and the gap to them was cut from 45 m to 28 m and to the chamber from 21 m to 8 m; two more spots were tried and left out (no clear ground). Before: 47 hand-placed enemies from Amanda's second marked map, under *Crystal Caves Story > Route Fodder*: 18 Quartz Bats, 5 Gem Rams, 14 Quill Porcupines, 10 Prism Snails (13 on the upper level, 34 on the deep level). The spots are `FodderSpots` in `Editor/CrystalCavesStory.cs`. *Signal Lost > Crystal Caves > Install Route Fodder* (batch: `CrystalCavesBuilder.InstallRouteFodderBatch`) replaces only that group, and the full story install places it too.

- **Clear of the duels:** every one is at least 45 m from a mini-boss zone's centre (24 m zone plus the 14 m fodder territory, with a margin) and 21 m outside the Axolotl chamber. A spot drawn nearer is pushed straight out from the zone's centre.
- **Toward the paths:** each is pulled toward its route (upper or deep): half the way, at most 15 m, stopping 6 m short of the path and 8 m from task spots. Enemies drawn in different groups (25 m or more apart) stay about 25 m apart, so groups don't merge. If the pulled spot is blocked, it backs off toward the drawn spot.
- **Inside nothing:** a spot that overlaps a collider, a crystal or rock model (decorative crystals have no collider, so their bounds count), a wall, a slope over 20°, or low ceiling moves to the nearest clear ground on the same level, up to 12 m. If none is found, the enemy is left out (a warning in the log). The 11-20 install placed all 47; the largest group is 3.
- **Fodder stays dead after the player dies**, as in the desert.

### Route Chameleons

- **Count (12-07):** as many as fit on the ledge, at least one; the install places one. None on the deep level. (Before: 3 to 5 on the upper level and 4 to 8 on the deep level.) They keep 35 m apart (was 60 m), 12 m from tasks and 4 m outside the zones.
- **Near routes**, so the player passes within 20 m of some. Never needed to progress.
- **At least 60 m apart.**
- **Not on or near** quest spots, the rack, boss drops or fight zones.
- **Some on walls** (wall chameleons), but none on the walls near the Axolotl chamber.
- Each stays among real crystal batches.

### Axolotl chamber Chameleons

The Axolotl fight's fodder. They are separate from the route Chameleons.

- **Count:** 6 to 8, spread around the fight zone, set in the ground beforehand as extra crystals.
- **Not on any crystal batch the Axolotl can hide at.** It picks batches at random.
- **Rise automatically when phase 2 starts,** a couple at a time. All of them must emerge, even if the player pushes the fight to phase 3 straight away.
- **Never triggered by the scanner,** and they don't affect it. During the fight it points only at the Axolotl.
- **Not cleared at phase 3.** The player defeats them on their own.

## The finale

1. The Axolotl's chamber is entered only when Cavendish holds all three ship parts (parts the player is carrying don't count) and the player owns the Disruptor. Otherwise it refuses, and the message says which is missing, pointing to Eugene for the Disruptor.
2. **Cutscene entrance, then four phases:**
   1. **Still Pool:** tail swipe and a telegraphed roll.
   2. **Crystal Bloom:** floor crystal spires and a ring of shards to jump. The Axolotl hides, and the chamber's Chameleons rise.
   3. **Cave-In:** marked falling ceiling crystals and double rolls.
   4. **Frenzy:** faster, tighter combos. No flood.
3. It hides as a fake crystal at every phase change, and about every 25 s in phases 2 to 4. Each hide recolours its crystals to the nearest batch's colour. The Disruptor reveals it.
4. Its gills are the weak spot. A roll into a wall dazes it and exposes them.
5. It drops the **Flight Control Module** and scrap.
6. The player picks up the module and the gill frond, walks out on their own (there is no collapse) and sets the frond on the rack. Only then will Cavendish wrap up, and the boat sails only after that. At camp, Cavendish says they have collected everything, are done with the caves, and can depart on the boat to keep searching for the remaining ship parts. The next stage isn't built, so the boat stops at a message.

## How it was built

**Install:** *Signal Lost > Crystal Caves > Install Crystal Caves Story* (batch: `CrystalCavesBuilder.InstallStoryBatch`). It rebuilds the camp prefab and the placeholder trophies, then replaces the *Crystal Caves Story* object in `CrystalCaves.unity`. It is safe to run again, and needs no NavMesh re-bake. *Validate Crystal Caves Story* checks the result.

| Piece | Where |
| --- | --- |
| The story (Knuckle Down, jobs, hand-ins, finale, homecoming) | `Scripts/Story/CavesStory.cs` |
| Knuckle Down: the forge mini-game, punch-only sealing crystals, the knuckles unlock | `Scripts/Story/ForgeHammer.cs`, `ForgeNode.cs`, `ForgeBench.cs`, `ForgeBellows.cs`, `PunchPost.cs`, `Scripts/Melee/KnuckleUnlock.cs` |
| Knuckle Down on its own (adds or replaces only the forge and the stones, keeps the rest of the scene; the forge's flat ground is in the terrain, so a moved forge needs `ForgePad` changed and **Rebuild Crystal Caves Environment**) | *Signal Lost > Crystal Caves > Install Knuckle Down Quest* (`CrystalCavesBuilder.InstallKnuckleQuest`); the full install builds it too |
| Placement, task props, Chameleon placement, validation | `Editor/CrystalCavesStory.cs` (part of `CrystalCavesBuilder`) |
| Axolotl gate (parts handed in) and chamber Chameleons rising | `AxolotlLair.PartCount`, `chamberChameleons` |
| Chameleon override | `ScannerController.ScanForNearestTarget`, `CrystalChameleon.questOverrideRadius` (20 m on route Chameleons only) |
| Chamber Chameleons hidden from the scanner | `CrystalChameleon.scannerIgnores` |
| One dock that also departs | `IslandDock.alsoDeparts` (opens once `CrystalCaves` is cleared; there is no destination, so it shows "the next island hasn't been built yet") |
| Play Mode check | `tools/unity/CrystalCavesStorySmoke.cs` (disposable temp project only). The camp save is shared with the real project (same company and product name), so the test backs it up first and restores it afterwards |

**Decisions made while building (check these):**
- **Stands (Amanda, 11-15):** the caves' three new stands (save slots 6-8) stand in front, east of the fire. Every older stand sits behind them in staggered rows, keeping its trophy: the desert's three (slots 3-5), then the camp's shared three (0-2). The desert camp itself is unchanged (6 stands since Lawson's desert story, 11-09).
- **Hand-in needs both** the trophy on the rack and the part picked up.
- **Trophy models (11-15):** low-poly kits in the desert trophies' style, about 0.7 m on a cave-rock base: the Beetles' red wing cases with crystal studs, the Mole's pelt with shards and claws, and the Bear's paw with three curved claws and a split geode. They are rebuilt on every install, like the desert's. Each boss drops its trophy when beaten, as in the desert. Only a trophy already on a stand in the camp save is skipped.
- **The Axolotl's arena radius is 30 m** (its prefab has 20), so the crystals ringing the chamber's long sides are in its hiding range. Its lair starts the fight 30 m from the chamber's centre.
- **Chamber Chameleons:** 8, at 78% of the chamber's ellipse and at least 48 m from its centre, so they are past every batch the Axolotl hides at. They rise two at a time, 4 s apart.
- **Route Chameleons:** placed beside real batches up to 30 m from the routes. At least three are within 20 m, so the override can trigger. The current layout has 5 upper (one on a wall) and 6 deep (one on a wall). Walls only count when they are the cave's own rock, not the invisible barriers.
- **Spawn and respawn (Amanda, 11-15):** the first spawn is on the dock by the boat, where a voyage lands you too. After the first talk with Cavendish, the respawn moves to just west of the camp fire.
- **Silent until Cavendish (Amanda, 11-16):** before the first talk with Cavendish the scanner has no signals at all (`ScannerController.Silenced`, set by the story). Raised, it doesn't beep and its bar stays empty. Everything works as normal once he gives the first job.
- **Enough scrap for the Disruptor (Amanda, 11-16):** the Geode Bear now drops 4-5 wiring (was 1-3) and 1 fuel cell. The three mini-bosses together always drop at least 8 wiring, 4 circuit boards and 2 fuel cells, against the Disruptor's 8, 4 and 1.
- **Scanner range (Amanda, 11-15):** 450 m in the caves (was 200), so the far chamber's signal still beeps and fills the bar a little from the camp or the dock. Creatures are picked up that far too, when no quest signal is on. **Back to 200 m (Amanda, 12-06):** 450 m was too sensitive. **12-07:** once the last quest (board the boat) is up, the dock carries the quest signal and hidden route chameleons no longer outrank it (`ScannerController.QuestOverrides` off), so the scanner leads to the boat; leftover chameleons may stay. Every chameleon is named just "Crystal Chameleon" (the validator sorts route ones upper or deep by the ground under them).
- **Task props:** big concert tickets (11-16) that float upright, bob and slowly turn like a pickup, at 1.2 m. Each is tan card with notched ends, an ink frame round blocky "ADMIT ONE" letters and number dashes, printed on both faces. The player walks through their E box, and it goes with the ticket. Also toppled crystals that stand back up and light, and metal power nodes whose cores light.
- **The task text and Cavendish's lines** are drafted in `CavesStory.cs` (the welcome, reports, wrap-up and reminders) and in `CrystalCavesStory.cs` (job titles, objectives and task prompts).

### The Axolotl's reach and the scanner (12-07, Adam)

- **Leash:** the Cave Axolotl's fight no longer gives up when the player is twice its arena radius away. It resets only if the player dies or leaves the playable ledge (`CaveAxolotl.OnLedge`: the ledge oval, centre (36, -95), radii 82 x 60 m, 4 m past `CrystalCavesTerrain`'s). The mini-bosses keep their own arenas.
- **Scanner while it hides:** quest signals used to outrank everything, so mid-hide the scanner pointed at whatever quest marker was on (out of the arena) and following it reset the fight. A hiding Axolotl now comes first (`ScannerController.IPriority`), so the scanner leads to it. Its hide spots were already kept inside its arena.
