# Design reference

Source: [Game Design Document.docx](reference/Game%20Design%20Document.docx), supplied by the project lead. This is a summary of design intent, not a record of implemented features. Read the original before gameplay decisions. The current user specifies six team members and Unity 6000.6.2f1 with Universal 3D/URP.

## Core experience

A low-poly first-person action-adventure shooter with exploration, goofy alien creatures, and light suspense. The stranded mechanic uses a directional scanner with signal strength and audio feedback to find ship scraps and encounters. The mining laser is the sole planned story weapon, using charge/cooldown rather than magazines. Scrap funds equipment/stat upgrades and merchant purchases. Enemy AI uses idle, chase, attack, and dead states, with expanded boss behaviors.

The flask heals without a fixed use limit; excessive drinking affects visibility and can cause blackout and checkpoint respawn. Cavendish the capybara gives optional quests; the hermit crab becomes a merchant. Per-biome progression includes three mini encounters before the boss becomes scannable; the document allows an early boss fight at much higher difficulty. Previous ship parts gate later biomes.

**Current scanner prototype:** the active in-hand scanner no longer has a directional arrow. It retains its proximity bar and audio feedback. This is an implementation change; the supplied design document's directional-scanner intent above remains unchanged.

**Buried-enemy prototype:** the scanner can track an underground `EnemySignalSource`; the shared burrow/emergence component (`BurrowEmerge`) is used by one test Hermit Crab instance and by the Crystal Chameleon, which can burrow into the floor or a wall and is revealed by the Crystal Disruptor scanner upgrade. The scanner also excludes defeated enemy sources with `Health` and advances to another eligible target. See [burrow and emerge](burrow-emerge.md) and the [scanner prototype](scanner-prototype.md).

| Area | Planned boss / reward |
| --- | --- |
| Crash site tutorial | Recover laser/flask; learn movement, scanner, combat, resources, and healing |
| Desert / Dunes | Technology-enhanced hermit crab / Engine Core |
| Fog Forest | Nest Guardian / Navigation Computer |
| Crystal Caverns | Crystal-infused Cave Beast / Flight Control Module |
| Return to crash site | Cavendish in a mech / Reactor Core |

**Stage order (final, Adam 12-05):** Crash Meadow (the tutorial), the Crystal Caves (the knuckles), the Mudlands (the car), the Desert Dunes, then the finale (the Wasteland). The Mudlands is not in the table above, and the Fog Forest is not in the final order; see [final stage order](#final-stage-order-12-05). The 11-22 order it replaces is under [stage order, themed cars and wyvern flight](#stage-order-themed-cars-and-wyvern-flight-11-22).

Win by recovering all four components, defeating the bosses, repairing the ship, and escaping. Levels are handcrafted. HUD includes health, scanner direction/strength, scrap, and objectives. Planned options include control adjustments, audio, save, and quit. Mouse/keyboard is planned; controller support is conditional. Playtesting metrics include play time, deaths, biome times, boss attempts, and resource collection.

## Scope as written

**Prototype:** tutorial, healing, one biome and boss, basic weapon skill tree, HUD/settings, and basic merchant/quest systems.

**MVP:** tutorial plus four playable levels, four bosses, scanner, mining laser upgrades, enemy state machines, quests/merchant, repair ending, settings/UI, and saves.

**Stretch:** enemy variants, extra upgrades/weapons, collectibles, boss phases, storytelling, and alternate endings including the 100% casino ending. Extra weapons are a stretch idea that conflicts with the sole-story-weapon statement; do not treat them as core scope.

The source proposes an eight-week sequence: foundation/prototype (weeks 1–3), biome/progression work (3–6), finale and save integration (6–7), then testing/polish/submission (7–8). Calendar dates are not supplied.

## Clarifications before implementation

- Source roster names five people; current team size is six. Sixth member, responsibilities, and all GitHub usernames are pending.
- Respawn location is described both as biome entrance and last checkpoint. Confirm checkpoint placement and what progress/resources persist after death or blackout.
- Clarify whether the tutorial crab, merchant, and desert boss are the same creature or separate characters.
- Christian chose a low-poly hermit crab as the basic enemy (see [enemy prototype](enemy-prototype.md)). It wears a swappable shell; the first shell is a metal bucket. Whether this enemy is related to the tutorial crab, merchant, or desert boss is still the open question above. It uses the document's four states (idle, chase, attack, dead); its health, damage, speeds and stagger rules are placeholders.
- Christian's second enemy is a mortar frog with a tin can on its back that lobs arcing goo (see [frog enemy](frog-enemy.md)). Shooting the can while it loads makes the shot backfire. Its numbers are placeholders.
- Confirm what counts toward the three encounters and how optional quests assist scanner/boss discovery.
- Laser values remain the combat-demo prototype values. The tutorial flask now uses provisional tuning of 35 HP per sip, one sober stack per 15 seconds without another drink, and bounded distortion/steering/speed penalties. Confirm balance and save triggers with the lead; healing still caps at max HP, with no overheal.
- The mining laser is provisionally a melee tool with a charged shot (see [combat prototype](combat-prototype.md)): left click is a three-swing combo, holding right click charges a bolt whose damage scales with hold time, and a short cooldown follows each shot. This replaces the earlier hold-to-fire beam with an overheat meter. The design document's "charge/cooldown rather than magazines" wording is read here as charge-to-fire plus a shot cooldown. Confirm the rule and values with the lead after playtesting.
- Clarify how the finale's stolen components affect inventory/progression and the ship repair ending.
- Lawson requested a burnt-rock basin for laser placement and an exit gate as [tutorial graybox props](graybox-props.md). The gate's unlock conditions and destination are unspecified; the delivered gate is an open visual frame, not a progression or scene-transition system.
- Lawson requested replacing the box-shaped tutorial environment with a dark rocky [impact site](tutorial-impact-site.md): a broad crater, scattered ship debris, modest hills, and the existing rocket partially buried at its center. The existing terrain slopes were explicitly approved and retained; this environment adds no checkpoint, quest-order, collectible-debris or exit-unlock rules.

- The earlier tutorial art request doubled terrain width/length to 320 x 320 meters, preserves ship/debris sizes, adds a laser visual in the basin and requires impassable natural perimeter cliffs. The closed cliff ring is scenery/collision, not an exit-unlock mechanic. Confirm how the existing gate will eventually transition to the next area; no cliff opening, teleport or progression rule was invented. The later [tutorial gameplay integration](tutorial-gameplay.md) makes the placed laser an E-to-pick-up weapon and adds the flask, player health/HUD and a damage-test pad.

## Tutorial gameplay decisions

- Lawson requested the complete existing combat-demo laser in `Tutorial.unity`, with the player initially unarmed. E picks up the basin laser; its original combo, charged shot, recoil, sway and effects are reused, not reimplemented. E also picks up the existing flask, then F drinks it with unlimited uses.
- Lawson confirmed gradual intoxication recovery and blackout **above 8 stacks** (the ninth drink). Blackout returns the player to the starting location sober. Prototype timing/effect strengths are documented in [tutorial gameplay](tutorial-gameplay.md), rather than treated as final balance.
- Lawson requested death retain basic flask/weapon pickups and gear owned before entering the stage, while every stage-start enemy returns to its original position at full health. The current tutorial retains its collected flask/laser and resets its entire stage-start target group on death/blackout. No broader equipment inventory or inter-stage persistence system exists yet; their representation remains an integration question. Other checkpoint placements, save behavior, progression resources and gear acquired during later stages are not invented here.
- The prototype-demo tutorial now also contains one existing hermit crab and one existing mortar frog in a separate encounter, without changing the training dummies. Both use the stage-start reset; no new encounter rewards, quests, or boss progression are defined.
- Three existing training-dummy actors provide combat targets, not new enemy AI. In the tutorial they stay defeated until the stage resets; the original combat demo retains its automatic three-second dummy respawn.

## Tutorial traversal decisions

- On the current main-based tutorial, Lawson explicitly selected **480 x 480 meters** (1.5x width/length, 2.25x ground area), **natural formations plus wreckage**, and **required platforming on some routes**. The new geography supersedes the earlier map-wide height invariance; it does not authorize scaling the player, rocket or props.
- Lawson subsequently rejected the extreme mesa/canyon and mine-like interpretation. He selected **natural terrain plus sparse wreckage** and supplied a moon reference showing craters, rounded hills and scattered stones. The current [lunar layout](tutorial-impact-site.md#lunar-terrain-direction) retains 480 meters but replaces the six industrial/traversal landmarks with 57 multi-scale impact bowls and continuous rolling relief. Grey regolith, pale ejecta, a dark airless sky and neutral low sunlight guide appearance; the reference does not imply literal Earth scenery, low gravity, oxygen mechanics or a change from the fictional setting.
- The central crash floor and full saved ship/core-actor transforms remain unchanged; original rock/debris counts/scales/rotations and working pickup/pad/target/gate roles are retained. Existing movement, health, combat, scanner/HUD and healing/intoxication systems are not changed. The earlier mandatory eight-jump installation course is superseded by natural exploration with eight tested walk-only circuits; no replacement movement, reward, checkpoint or fall-damage rule was invented.
- The surrounding rim remains closed for safety, lower than the extreme pass and blended into terrain. Final art acceptance, physical-input comfort, target-hardware performance and later exploration rewards/progression remain playtest/design questions. The earlier traversal assets remain inactive with GUIDs preserved; the separately stashed foliage/pond pass was not restored.

## Desert / Dunes decisions

- The first biome prototype is [Desert / Dunes](desert-dunes.md): open low-poly dunes with a crash-debris streak, three encounter sites with hermit crabs that the scanner can detect, and an empty boss arena with a half-buried ship engine, all closed in by unclimbable perimeter dunes. The player respawns at the biome entrance, as the source document says. No encounter counting, boss unlock, boss, merchant, quest, scrap or biome exit was invented; those are marked as placeholders. Confirm level-design ownership with Lawson.
- Superseded for the encounters, boss, quests and exit by [the desert story (11-08)](#the-desert-story-11-08): the three encounter sites are now the mini-bosses' arenas, the hermit crabs there are gone, and the boss is placed in the level.

## Desert fodder decisions

- Lawson requested desert-specific fodder enemies, each built around ship junk, to keep spawning around the planned desert mini-bosses (a "Chop Shop" gang: thruster lizard, winged vulture, fuel scorpion; not built yet). Five are implemented as placeholders in [desert fodder](desert-fodder.md): Spark Tick (swarm that latches on), Snorkel Eel (burrower with a shootable snorkel), Jerry-Can Beetle (walking bomb that chain-reacts), Hubcap Armadillo (rolling charger that deflects bolts while curled) and Dish Meerkat (spotter that marks the player and jams the scanner).
- New mechanics they need are scoped to the new enemies: a wave `FodderSpawner` with a cap, the meerkat's "spotted" alert, scanner jamming applied from outside the scanner's own scripts, latching, burrowing, chain explosions and bolt deflection. Existing enemies, the scanner, HUD and tutorial are unchanged.
- No scrap drops, encounter counting, boss unlock or mini-bosses were invented. Whether being spotted should also affect crabs and frogs, and where fodder goes in the Desert Dunes scene, need the owners' agreement (Christian, Nicole).

## Desert mini-boss decisions

- Lawson requested the three desert mini-bosses as a themed gang, each with two phases and with its stolen ship part built into its design and moves. They are implemented as placeholders in [desert mini-bosses](desert-minibosses.md): Burnout (thorny-devil lizard, rocket-thruster dashes), Old Buzzard (vulture with ship wing panels: flying, then grounded after a wing is shot off) and Sludge (scorpion with the fuel tank: oil slicks it ignites, and a tank weak spot that backfires).
- At Lawson's request, each one patrols a set area while fodder keeps spawning around it during the fight. Phase 2 starts at half health. Leaving the arena or dying resets the mini-boss. On defeat the stolen part drops as a placeholder pickup.
- Not decided, so not invented: whether the parts count toward progression, the boss becoming scannable after three defeats, placement in the Desert Dunes scene, scanner priority, and death persistence.
  - Placement, and what follows the three defeats, are now set by [the desert story (11-08)](#the-desert-story-11-08). Scanner priority and death persistence are still open.

### Mini-boss polish pass

Lawson requested these changes after playing the mini-bosses. See [desert mini-bosses](desert-minibosses.md#polish-pass-fire-animation-new-moves).

- **Fire:** the bosses' fire should look like proper fire, not spheres in a puddle, and the effect should be reusable elsewhere, for example in stage design. It is now the general [fire effect](fire-effect.md), a code-built particle fire with prefabs and a GameObject menu. It does no damage on its own.
- **Old Buzzard:**
  - Its animation was too stiff. Now every pose eases in, the wings have elbows, flapping has a proper cycle, and the head tracks the player.
  - The sand attack should reach to the ground and fling sand rather than raise a wing. It now scoops with the wing down in the sand, then flings it forward.
- **Burnout:**
  - Follow-up dashes should target the player. Each follow-up now re-aims at the player with a short lead, curves toward them mid-dash and banks off walls toward them. This resolves the "targeted multi-dash" item in the meeting notes below.
  - At its last 15% of health it stays in a rapid dashing state until defeated (the redline).
- **Sludge:**
  - It felt uninteresting, so it now fires more oil puddles in one attack: 6, or 9 in phase 2.
  - New charged explosive shot that the player must take cover from. The blast checks line of sight, so cover fully protects; creatures and puddles are not cover. A sight line shows whether you are covered, and a heavy hit on the tank while it charges backfires it (consistent with its existing weak spot).
  - It was weak up close, so it now has a claw combo, a tail sting that reaches any side, and a short flamethrower, and it no longer backs away.
  - Its body was too stiff. It is now a segmented scorpion: five bending body plates, jointed legs in an alternating gait, claw elbows and a five-joint whipping tail.
- **Numbers:** timings and damage values for the new moves are placeholders, not agreed balance.
- **Sludge pressure follow-up:** Lawson requested faster projectiles, wider oil coverage, longer flamethrower reach, quicker movement/turning and more frequent shooting. Combat speed is now 4.5 m/s, oil slick radius 2.6 m, flamethrower reach 10 m and cannon speed 60 m/s, with shorter ranged wind-ups/cooldowns in both phases. Health and damage per hit are unchanged; these are provisional tuning values, not a new progression rule. See the [Sludge tuning](desert-minibosses.md#sludge-fuel-tank).

## Desert stage boss decisions

Lawson requested a main boss for the desert stage. See [desert stage boss](desert-boss.md).

- **Scope:** it is a stage boss, not the game's final boss. It is substantially harder than the mini-bosses, with four main phases, grander effects and more attack variety.
- **Design (from Lawson's quiz):** a giant sandworm with the **Engine Core** built in. It has its own moveset rather than echoing the mini-bosses. Each phase changes the arena (sandstorm, collapsing ground, fire field), and the attacks are dense and overlap, needing precise dodging.
- **Story beat (Lawson's direction):** when the player leaves the stage to put the parts on the ship, the boss rockets out of the ground where they were about to exit, grabs them and drags them to its arena, in a cutscene.
- **Progression (Lawson's direction):** the Engine Core is one of the main ship parts needed to complete the game. Beating the boss unlocks the next stage, which doesn't exist yet.
- **Implemented as placeholders:**
  - A session-only `StageProgress`; no save system was invented.
  - The exit requires the three mini-boss parts.
  - A configurable next-stage scene name, with a message until that stage exists.
  - The name "Core Worm".
- **Not decided, so not invented:** placement in Nicole's Desert Dunes scene; saving and death persistence of parts and cleared stages; what the next stage is; balance numbers.
- **Look (Lawson's direction, superseding the earlier ship-fused version):** a biological, desert-coloured worm, darker than the sand for contrast, with veins of energy pulsing across one solid bending body (no segments), keeping the petal mouth. Machine parts were removed apart from the Engine Core's brace. Its health is 825, lowered at Lawson's request.
- **No friendly fire (Lawson's request):** enemies are never hurt by their own attacks or each other's: fire, blasts, the cannon shell, the worm's shrapnel and the mortar frog's goo all skip enemies (`EnemyAllegiance`). This supersedes the earlier "fire and blasts hurt fodder" notes. Hazards the player sets off still count as the player's: shooting an oil slick, a fire the player started, or a Jerry-Can Beetle the player shot or ignited.
- **Flask in the fight (Lawson's request):** the player has the Scotch flask during the Core Worm fight, with the tutorial's healing and intoxication rules. The tutorial's blackout sends you back to the start, so here a blackout counts as going down. Whether the flask comes from the inventory once stages are linked is still open.

## Crystal Caves world (11-08)

Amanda's request: a new Crystal Caves level built from her design map and reference images, world only. See [Crystal Caves](crystal-caves.md).

- **Size:** 480 × 480 m, which is 1.5 times Desert Dunes' 320 m.
- **Layout (Amanda's answers):**
  - The cave fills the island under high mountains.
  - A walkable rocky shelf wraps along the south coast. Amanda chose this over the drawing's small ledge.
  - The dock hangs off a cliff, with the cave mouth visible from it and no path to it.
  - Two cave levels, the deep one about 16 m lower, joined by three ramps.
- **Dock and boat:** no earlier level had them. Amanda chose reusable static prefabs; travel between levels is not built.
- **Workflow:** the Desert Dunes pattern (an environment prefab that can be rebuilt, and a scene created once then edited by hand), at Amanda's choice.
- **Look:** a bright coastal day outside. Inside, the crystals (six colours) are the only light; a scripted fade turns off the sun and sky light under the cave roof.
- **Chosen while building (open to change):**
  - the player spawns on the dock with all gear;
  - Eugene is already friendly and Cavendish has small talk only;
  - falling into the sea respawns you on the dock;
  - a faint ambient fill in the cave so rock shapes read.
- **Not invented:** enemies, quests, boss, level flow or travel. The fight zones are empty CombatZone markers.

## Crystal Caves revisions (11-09)

Amanda's fixes and changes after reviewing the world. See [Crystal Caves](crystal-caves.md).

- **Roof:** part of the cave, left of the entrance, was open to the sky. The roof only covered ground north of the portal line. It now covers the whole cavern, and the terrain self-check refuses any cave ground left uncovered.
- **Smaller outside:** the mountains now rise straight from the sea everywhere except the south-east ledge, so the only open ground is the ledge with the camp, the cove and the cave mouth.
- **Dock:** no more staircase. A cove of low rocks steps down from the ledge to the water, and the dock starts at its foot. The cove points at the cave mouth, which stays visible from the dock (the self-check covers this).
- **Brighter cave:** the cave fill is now bright enough that every part of the cave is easy to see. No crystals were added.
- **Upper level only at the front and the beetles:** the back of the cave is all deep level. Nothing up there overlooks mini boss 2's or the final boss's zone: the nearest upper ground is about 90 m from mini boss 2's centre. The beetles' zone sits in a 62 m lobe, about 38 m from any drop. There are three ramps, two from the front and one from the lobe.
- **Teammate's islands update:** the teammate's pushes (islands, docks and voyages on main; the crew sailing along, island camps and outfits on `claude/crew-voyage-outfits`) were merged into `feature/crystal-caves`. The level now uses them:
  - the island kit's sea, deep-water rescue, arrival dock and sailboat, and a not-walkable sea floor;
  - Cavendish and Eugene at an island camp (a base camp variant with an `IslandCamp`), set up as in the desert.
  - These replace the level's own dock, boat, ocean and `FallRespawn`, which were removed. Eugene no longer has ambush cousins here, matching the desert camp.
- **Nothing climbable (later on 11-09):**
  - **The bug:** the player could reach the top of the mountains by pressing Jump over and over.
  - **The cause:** the shared player can jump on any slope that isn't vertical.
  - **The fix:** vertical rock walls instead, wherever the player must not climb:
    - the mountains' foot round the ledge;
    - both sides of the cut to the mouth;
    - the upper level's cliff in the cave, with a flat top back to the edge and full height where it meets the cave wall.
  - **Getting back up:** you may jump down from the upper level, but the only way back up is one ramp, moved from near the entrance to the far side of the beetles' zone, so you find it after that fight.
  - **The check:** the terrain self-check verifies all of this.
- **Polish (later on 11-09):**
  - **Ramp:** the ramp still made the player slip, so it is now a long, even incline of about 12° (it was an S-curve, steepest in the middle at about 38°), and wider. The self-check holds it to 20°.
  - **Walls:** the barrier walls looked broken (thin sheets with gaps behind them and seams at the mouth). They are now solid blocks that run back into the hillside, and the mountains' and the cut's walls are one piece.
  - **Camp on a slope:** the camp sat on sloping ground, with some pieces floating and others sunk. The widened ease at the top of the cove had reached its pad. The camp's pad now always wins, and validation checks every camp piece stands on the ground.
  - **Camp overrides (this level only):** the supplies crate and barrel are moved clear of the tent, and Eugene sits on the ground in front of his log instead of floating on top of it.
- **Not decided, so not invented:** Crystal Caves outfits and camp styling (no `StageTheme` yet, so the crew wears its Crash Meadow look), and a departure dock and voyage route (waiting on the Fog Forest).

The remaining clarifications above are unresolved questions, not permission to silently choose new progression rules.

## Crystal Caves cliffs, mouth and crystals (11-09 to 11-10)

Amanda's level-design changes from her reference images. See [Crystal Caves](crystal-caves.md). Through all of them the cave itself was to stay exactly as it was. Each rebuild was checked against a snapshot taken before the first change, and the cave's floors, walls and ceiling still match it.

- **Sea cliffs instead of pointy mountains:**
  - The peaks became sheer grey cliffs, about 100 m tall with flat, grassy tops.
  - Their faces are stone slabs (`CrystalCavesTerrain.CliffBlocks`), on a single front line.
  - Each slab steps back in two or three terraces with narrow ledges. Only the top terrace keeps the full height; the lower ledges sit at varied heights.
  - About 1,200 pines, bushes, grass tufts and rocks grow on the ledges and the clifftop.
  - This went through three references: smooth columns, then tall stone slabs, then terraces. Amanda asked for grey rock, so the cliffs have their own materials and the tutorial's mountains are untouched.
- **Never climbable:**
  - The wall at the cliffs' foot is now 18 m tall.
  - Every slab face is vertical, and the lowest ledge is at least 20 m above the ground or shallows in front. The player reaches about 3.5 m up.
  - The self-check now also counts water the player can wade in (down to 1.3 m deep) as walkable. It treated anything over 0.6 m deep as a barrier, which hid the low ends of the walls out in the sea.
  - It also checks the ground in front of every wall and slab.
- **Cave mouth:**
  - The open cut in front of the old portal is now roofed tunnel. The cliffs stand at full height over it, and the old cut's walls are gone.
  - The doorway is a rough, rounded rock arch about 11 m wide. It is set in a narrow plate in the cliff face, with a closed passage back into the tunnel.
  - Amanda reported several problems with the first versions, now fixed:
    - see-through ground at the top of the doorway;
    - roof edge walls poking out of the face right of the mouth;
    - a gap in the cliff over the mouth;
    - a square hole;
    - a flat face around the mouth that didn't match the rest of the cliff.
- **Giant crystals:**
  - 53 large structural crystals in two new shapes (`GiantCrystal`, `GiantCrystalWide`), in the six existing colours, varied in size, tilt and turn.
  - Some lean against the walls; some are angled beams from the floor into the ceiling.
  - They keep clear of the tunnel, the ramp, the cliffs and the fight zones, and they glow, with lights in the cave's budget (211 of 220).
- **Cave layout protected:** the cave now draws its own random numbers, so reshaping the outside no longer moves its rocks or crystals.

## Crystal Chameleon (11-09)

Amanda's request: the Crystal Caves fodder enemy, a chameleon with crystal scales that hides among the cave's crystals. See [Crystal Chameleon](crystal-chameleon.md).

- **Camouflage:** it lies buried with only its crystals showing (the cave's own crystal meshes and materials). Hidden, it can't be shot and the ordinary scanner doesn't see it.
- **Reveal:** the scanner's Crystal Disruptor upgrade (see [Crystal Disruptor](#crystal-disruptor-scanner-upgrade-11-12) below) calls `CrystalChameleon.Disrupt()`. Disrupting turns its crystals red, and it rises through the shared `BurrowEmerge`.
  - The burrow-emerge branch was merged in, as Amanda chose.
  - `BurrowEmerge` gained an opt-out of its proximity trigger and a public `Emerge()`.
- **Fighting:** a ranged enemy. A telegraphed tongue lick, a straight line that walls stop. Its crystals stay red while it fights and go dark when it dies.
- **Drops:** scrap, like the other fodder.
- **Test scene only:** its own test scene. It is not placed in the level yet.
- **Not decided, so not invented:** whether a hit while it is camouflaged should reveal it. (Walls were decided on 11-12; see below.)

## Crystal Disruptor scanner upgrade (11-12)

Amanda's request for the Crystal Caves scanner upgrade, sold by Eugene. See [scanner prototype](scanner-prototype.md#crystal-disruptor-upgrade) and [upgrades](upgrades.md#crystal-caves-upgrade). Her answers to the open points:

- **Lore:** it jams the crystal energy of the crystals sitting on buried enemies, which turns red. Ordinary crystals are unaffected.
- **Trigger:** the scanner has to be raised (Q) and the player near the enemy's crystal. Owning the upgrade alone isn't enough.
- **Pointing:** with the upgrade, the scanner also beeps toward hidden enemies. Without it, they stay invisible to it. Quest signals still come first.
- **Cost:** scrap only, a one-off buy, priced like the Mudlands one-offs (placeholder: 8 wiring, 4 circuit boards, 1 fuel cell). No mini-boss key item, because the final boss needs it.
- **Final boss:** the cave axolotl will burrow and pose as a crystal several times in its fight, so any enemy can opt in through `IScannerDisruptable` and may re-hide. The axolotl itself is not built yet.
- **Model:** the new scanner art doesn't exist. The in-hand scanner has an empty "Upgraded Model" slot and the Gear tab has a placeholder part. Replacement steps are in the scanner doc.
- **Shop:** the shop only lists the current region's upgrades, so the caves scene sets its region with a `ShopRegion` component.

## Wall chameleons (11-12)

Amanda asked for the chameleons that hide in walls, as a separate job. See [Crystal Chameleon](crystal-chameleon.md).

- **Behaviour:** a **Hide In Wall** toggle on the same prefab. It clings to a wall with only its crystals showing. When revealed it slides out of the wall, drops to the floor below, and fights there like a floor chameleon. It does not stay on the wall.
- **Placement:** any height on the wall, chosen per chameleon in the scene, always with floor below.
- **Test scene:** five hidden chameleons (two in walls). The player starts with the Crystal Disruptor, given by a testing component (`StartingUpgrades`), so nothing has to be bought.
- **Still not in the level:** no chameleon is placed in the Crystal Caves yet.

## Cave Axolotl (11-12)

Amanda's request: the Crystal Caves stage boss, an axolotl covered in crystals like the other cave enemies. See [Cave Axolotl](cave-axolotl.md).

- **Her moves:**
  - a tail swipe with crystals;
  - a telegraphed roll with its path shown, untouchable while rolling;
  - a ring of back shards to jump;
  - a hide as a crystal that only the raised Crystal Disruptor brings up. It comes up harmlessly, with a small shove.
- **Her picks (11-12):**
  - Core Worm-style: an entrance cutscene, four phases that change the arena, and a main part that clears the stage, built on the Shard Mole's kit;
  - the phases: Still Pool, Crystal Bloom (spires), Cave-In (falling crystals), and Frenzy (no flood);
  - it hides at every phase change and every 25 s from phase 2;
  - each hide recolours its crystals to the batch it hides beside;
  - the fight starts in its deep chamber, once all three cave mini-boss parts are in hand (Amanda, 11-14: the Geode Bear's power cell is the third) **and** the player owns the Crystal Disruptor (it never starts without it);
  - it drops the **Flight Control Module** plus scrap;
  - its gills are the weak spot, and a roll into a wall dazes it.
- **Branch:** `feature/cave-axolotl`, from `feature/crystal-chameleon` with `feature/shard-mole` merged in.
- **Test scene only:** it is not placed in the level yet.
- **Not decided, so not invented:** its own sounds and the stage exit after it.

## Shard Mole (11-11)

Amanda's request: the Crystal Caves mini-boss, a blind mole with glowing crystal claws and a crystal-tipped tail that hunts by sound. It's built like the desert mini-bosses (not the beetles, at her direction). See [Shard Mole](shard-mole.md).

- **Hearing:** after 3 s of player silence (standing still, laser quiet) it stops and listens until it hears them again.
- **Her moves:** the burrow ambush (a floor marker tracks it and marks where it bursts out), the tail swoop (damage and knockback) and the claw swipe.
- **Her picks (11-11):** three phases. Phase 2 adds the claw flurry and phase 3 the ceiling shards. It drops the **antenna array** ship part plus scrap. About 4.5 m long.
- **Test scene only:** it is not placed in the level yet.
- **Not decided, so not invented:** a weak spot, its own sounds, and whether crouch-walking is quieter.

## Geode Bear (11-14)

Amanda's request: a third Crystal Caves mini-boss, Grumble the Geode Bear, built like the Shard Mole. See [Geode Bear](geode-bear.md).

- **Her picks (11-14):** it drops the **power cell**. The yawn slows and clouds the screen. It's tuned a step above Pitchclaw (1,850 HP, poise 200), since the Crystal Caves come after the Desert and before the Mudlands. The colours follow the design doc (cool grey-brown).
- **Test scene only:** it is not placed in the level yet.
- **Not decided, so not invented:** whether the Axolotl's gate needs a third part, and its own sounds.

## Quartz Bat (11-11)

Amanda's request: a small flying Crystal Caves fodder enemy, a cave bat with crystal wings and a glowing crystal in its chest. See [Quartz Bat](quartz-bat.md).

- **Pattern:** it circles the player's head at a steady, predictable pace, then winds up and swoops down to bite.
- **Damage rule:** shots only hurt it on the chest crystal; bolts glance off its wings and body. Melee hurts it anywhere, but it's only in reach while it swoops or hangs low afterwards.
- **Drops:** scrap, like the other fodder.
- **Test scene only:** its own test scene. It is not placed in the level yet.
- **Health and role (11-13):** Amanda lowered it from 30 to **14 HP** and made it the Caves' swarm type, so the Caves' fodder sits between the desert's and the Mudlands' by rank (Spark Tick 8, Mudpuppy 20).
- **Pack rules (11-13):** no flocking. Each bat circles on its own ring, and at most two can dive at once (**Max Divers**), so a pack takes turns instead of stacking.
- **Not decided, so not invented:** sounds, and whether bats roost on the ceiling before they notice the player (they hover in place for now).

## Chief Toad decisions (10-23-26)

Lawson's request: a chief toad boss for the tutorial pond, built in its own test arena first. See [Chief Toad](chief-toad.md).

- **Design:** from Lawson's concept art. He wears the ship's cooling system (pump, glowing coolant tubes, chest core).
- **Attacks (Lawson):** a high-pressure water beam, water blades, a jump slam whose splash radiates out from the impact, and a stunning scream.
  - He may leave the pond to fight.
  - His water effects work out of the water too.
- **Answers to the questions asked before building:**
  - **Phases:** three. A new pattern at 66% and at 33%.
  - **Scream:** dodgeable, a 1.5 s stun inside a telegraphed 12 m ring, blocked by line-of-sight cover.
  - **Reward:** the ship's cooling system, as a recoverable part.
  - **Branch:** a separate `feature/chief-toad-boss` branch.
- **Chosen while building (open to change):**
  - 750 HP.
  - Phase 3 adds the "tidal spin" (a low spinning beam to jump).
  - The chest core is a ×1.5 weak spot.
  - The splash wave only hits a grounded player.
  - Parts now count per stage, so the cooling system does not count toward the desert exit's three parts.
- **Open:**
  - his placement and arena radius on the tutorial map;
  - whether the cooling system gates tutorial progress;
  - balance against the rest of the tutorial;
  - his own sounds (placeholders reused for now; see [sound effects](sound-effects.md)).

## Cavendish and merchant tutorial integration

The project lead confirmed world-space text with movement active, E interactions, and a dedicated larger merchant crab carrying the flask. Cavendish assigns the first quest; the existing basin laser is used for the fight. The loose flask becomes a one-time drop on the merchant's defeat. The lead's final clarification supersedes the earlier fight-location option: after surrender the crab walks back and stands beside Cavendish. Both NPCs stay in the tutorial for this step. The shop is a disabled purchase preview with no scrap economy. See [tutorial NPCs](tutorial-npcs.md).

The accepted quest and friendly merchant persist through tutorial death/blackout within the current Play session. They do not persist across reloads/saves. Existing dummies and regular enemies are preserved. The merchant's size, health and attack reach are provisional prototype tuning, not a biome-boss or new economy rule.

### NPC dialogue and HUD refinement

Instructional dialogue now advances only on E. Cavendish's first quest uses a screen-space popup; finishing its instructions accepts the quest and reveals a top-right HUD tracker. Regular Cavendish reminders remain world-space text, also E-driven. Friendly merchant introductions are E-driven and lead to a separate screen-space shop window. Combat/surrender chatter may auto-cycle. The merchant has no E interaction prompt until defeated. Movement remains active; closing/cancelling an unfinished conversation does not grant a quest. No shop economy or additional quest content is added.

### Overhead flavour versus quest information

The project lead clarified that first-encounter and combat crab chatter should appear overhead, while all quest-related instructions must be interacted with and shown in popups. The hostile crab keeps its no-E-prompt rule; its first approach greeting is proximity-triggered. After defeat its first friendly E greeting appears overhead, then the next E opens the reward/trading popup. Cavendish's quest reminders and completion instructions also use popups; only non-quest small talk remains overhead.

## Tutorial core loop (meeting notes 10-20-26)

Adam and Lawson's meeting notes asked for a complete tutorial before the demo. The project lead chose the scope and resolved the open rules below. See [tutorial core loop](tutorial-core-loop.md) for how it plays.

- **Quest order:** wake up beside Cavendish, then "Gear Up" (find the laser in the basin and the scanner in the wreckage), return, "Hair of the Crab" (beat the flask crab, collect the flask), follow the crab home, hear its scrap and shop rundown, then report back. This supersedes the earlier single "Recover Your Flask" quest.
- **Dialogue:** subtitles at the bottom middle plus speech bubbles for chatter. Quest information goes in a rounded, transparent popup that advances with a click or E. Earlier rules still hold: walking stays active and cancelling does not accept.
- **Items:** Q swaps between scanner and laser, and F drinks. The scanner is found in the tutorial. The two-handed, both-items-at-once idea from the UI notes was not built.
- **Scanner:** quest signals (the current objective or an NPC with a quest waiting) remain selected at any distance and outrank creature signals. In the current implementation, the in-hand display has no directional arrow: its bar strength is calculated using the active scene's range, so a distant quest can remain selected while showing zero strength. This resolves the mini-boss doc's open question for quest targets only; boss priority is still undecided.
- **Healing (supersedes 35 HP flat, blackout above 8):** each sip heals half as much per drunk stack and returns to full once sober. Blackout comes on the sip after 5 stacks.
- **Laser (the lead wants the starting weapon to feel weak):**
  - a 10 s cooldown on the charged shot only;
  - the third combo hit stuns desert fodder only (not crabs, frogs or bosses) for 2 s;
  - melee then needs 3 s to recharge. The meeting notes' "3 second cooldown for the stun combo" is read here as a pause before the next swing.
  - These apply in the tutorial; code defaults leave other scenes unchanged until their owners opt in.
- **Scrap:** four placeholder types (Scrap Metal, Wiring, Circuit Boards, Fuel Cells). Enemies drop them, and walking over them collects and sorts them. A placeholder inventory opens on Tab, and the merchant menu is a priced, disabled preview. No trading, upgrades or save.
- **Angry merchant:** hits on the friendly crab bring non-blocking red warnings. One hit is forgotten for every 10 s without another. The 6th hit calls 5-10 hermit crabs. Beating them or dying makes the merchant surrender again, and the shop stays open.
- **Crash site:** a new stripped shipwreck replaces the rocket, and the rocket's assets are kept. The empty sockets for the engine core, reactor core, flight-control module and navigation computer show what the bosses took. The site is much more cluttered. The player now wakes up beside Cavendish instead of at the old spawn.
- **Not done:**
  - Moving the tutorial enemies out from under the terrain was not selected, so the encounter NavMesh was not rebaked around the wreck.
  - The next-stage transition (heal and black out after a stage) and the other UI ideas (Doom-style HUD, on-screen hands, skyboxes) are still open.
  - The "screeb" spotter behaviour is still open. Burnout's targeted multi-dash was done in the [mini-boss polish pass](#mini-boss-polish-pass).


## Tutorial overhaul (meeting notes 10-22-26)

The "Major tutorial rework" prompt, with the project lead's answers. See [tutorial](tutorial.md), [enemy rules](enemy-rules.md) and [shared player, HUD and menus](core-player.md). Where it conflicts with the 10-20 decisions above, this section wins.

- **New scene:**
  - The tutorial is a new generated scene. Tutorial Testing is reference only and becomes a free-play sandbox (renamed Testing Sandbox); none of its dummies, rock basin, gate or damage pad carry over.
  - New Game loads it.
  - All art is generated in-project, with no asset packs.
- **Look:**
  - a green meadow in golden late-afternoon light, with trees, rocks and foliage;
  - hills, groves and a forest belt break every end-to-end sightline;
  - the wreck sits dug into a berm, with electrical fires and smoke;
  - the livery shows the mechanic served the Gleebinglorb Republic Maintenance Corps.
- **Story:**
  - Cockpit, then dragged to camp, then wake by the fire across from Cavendish.
  - Search the wreck for the hidden laser and scanner; returning early gets "keep looking".
  - The big crab with the bottle, then the merchant and its ten cousins, then the walk to camp, then the shop introduction.
  - The tutorial stops before upgrades and the skill tree, which are the next prompt.
- **Ten cousins (supersedes "5-10 hermit crabs"):**
  - always the same ten, each uniquely named and dressed;
  - defeated cousins despawn;
  - the angry merchant's sixth hit brings back those same ten.
- **Fighting radius for all enemies:** attack inside the radius, chase to 2× the radius, then go home and heal to full.
- **Stuns (supersedes "fodder only, 2 s"):**
  - Everything except bosses is stunned for 1 s, only by the combo finisher.
  - Plain hits no longer stagger; this fixes the crab stun-lock caused by its 20-damage stagger threshold matching the 20-damage swing.
- **Laser:**
  - The charged-shot cooldown scales from 4 s (10% charge) to 8 s (full).
  - A full charge bursts for full-to-half damage within 4 m, which helps the hack-and-slash feel against groups.
  - Health values are unchanged.
- **Hands and UI:**
  - The right hand holds the laser or the scanner (Q), and the left hand drinks the flask (F). The hands stay fixed on screen.
  - A bottom status bar and a pause menu (Save is a placeholder).
  - A Terraria-style title screen with New Game, Continue, Settings and Exit.
- **Defaults chosen without a specific instruction (confirm or change):**
  - The opening is first-person, and Cavendish slides and bobs rather than animating.
  - The ship is named "GRS Rusty Wrench".
  - The cousins' names and lines.
  - Hiding spots: the laser in the reactor bay and the scanner under a hull panel by the tail, each with an 8 m glint.
  - Space skips the opening.
  - Cousins drop one guaranteed wiring each, so the fight pays for a first upgrade.
- **Open:** audio; a real save; upgrades and the skill tree; whether bosses should share the 2× leash or keep their own reset rules (they now use the 2× rule on their arena radius).

## Final tutorial tweaking (meeting notes 10-23-26)

Adam's "Final tutorial tweaking" notes, with his answers. See [tutorial](tutorial.md), [upgrades](upgrades.md) and [shared player](core-player.md).

- **Movement:** tap C to crouch or stand; hold C while sprinting to slide; jumping out of a slide keeps its speed (slide cancel), so slide-jump chains are the fast way around.
- **Pop-ups:** tutorial and item cards are dismissed by the player (E or Enter), never on a timer. **This applies to every pop-up from now on.**
- **Angry merchant:** called-back cousins drop no scrap (no farming).
- **Laser:** combo recharge 2 s, shown by the three combo pips draining; bolt cooldown 1 s (tap) to 6 s (full charge), eased between (about 2.8 s at half charge).
- **Flask:** heals 35 / 28 / 22 / 17 / 13 (gentler than halving); the top drunk pip drains as a drink wears off; the sip is 30% slower and reaches down for the flask before snapping it up; burps from the 3rd sip; overdrinking reads "SIGNAL LOST - BLACKOUT".
- **Merchant:** renamed **Eugene** (from Eugine).
- **Scrap and upgrades:** four scrap models from Adam's references; seven tutorial upgrades, two supplies and three trades, all fixed recipes (no crafting); key-item recipes supported for mini-boss drops.
- **Pockets:** four tabs (the notes said three but listed four): Materials, Gear (3D mechanic wearing upgrades, tool close-ups, supplies), Upgrades, Stats.
- **Tutorial ending:** buy a first upgrade (required before Cavendish's next job), clear 20 pond frogs in three growing waves (5, 7, 8), then take the Chief Toad quest; the tutorial stops there until the mini-boss is merged.
- **Open:** the Chief Toad itself and its reward (ideas in [upgrades](upgrades.md#ideas-for-the-chief-toad-reward-not-built)); costs and frog drop rates need a play-test; crouch and slide feel can only be judged by playing.

## Demo round (meeting notes 10-23-26, second list)

- **Music:** the title screen plays "Signal lost main menu music" on a seamless loop (imported uncompressed so the loop has no gap); the Music slider controls it.
- **Camp music (11-21):** Nicole's "signal_lost_campgrounds" (synth, 118 BPM, 36-bar loop) plays quietly near Cavendish: at every camp and on the boat. It is full volume within 18 m of him, fading out by 30 m, at 0.3 of the Music slider so it stays in the background. It never plays in a fight: it fades out in 1.5 s whenever the fight or final boss music plays, and drifts back in over 5 s after, and pauses rather than restarts, so it picks up where it left off (`SoundDirector`, the "Camp music" constants).
- **Fight and final boss music (11-29):** "signal_lost_fight" (E minor, 140 BPM, 16-bar loop built on the camp track's rising arpeggio) plays in fights everywhere: while the player is inside a living enemy's territory (where it attacks), while a boss or mini-boss is engaged or the Core Worm is fighting, or for 3 s after combat damage (to the player from an enemy, or to a creature within 30 m; hazards, destructibles and the training dummy don't count). It stays 5 s after the fight ends, fades in over 0.8 s and out over 3 s, at 0.5 of the Music slider. "signal_lost_final_boss" (E minor, 150 BPM, 32 bars: the camp theme turned sinister, then the camp chords at full power) replaces it in the Wasteland final fight, from the intro until it's won, at 0.6. Both resume after a short break and start from the top after 20 s of silence. The camp music fades out while either plays (`SoundDirector`, `MusicLayer`).
- **Low health:** at 30 health or less, a pulsing red vignette, a heartbeat and a "drink [F]" reminder.
- **Chief Toad in the tutorial:** spawned only after Cavendish's quest; a short rise-from-the-pond cutscene with his boss bar; 3-5 frogs kept alive during the fight (no scrap from them); beaten, he drops a loot pile including his crown.
- **Base camp and trophies:** the camp is one prefab (`Prefabs/Core/BaseCamp.prefab`) with three trophy stands, to be placed in every later level. Boss trophies are picked up from the loot and set on a stand; placed trophies are saved to disk (`CampSave`), and New Game clears them. This is the game's first real save data.
- **Demo:** the tutorial scene is now **Tutorial Demo**; the demo build is the title screen plus that scene. Adam asked for a Mac build now and Windows-ready setup for teammates (the Windows module is not installed on his Mac). See [demo build](demo-build.md).
- **End of the demo:** Cavendish's wrap-up, then a "Thanks for playing" card (Keep Exploring / Main Menu).

## Demo polish (10-23-26, third list)

- NPCs sit on the camp logs when home: Cavendish on his log (his unrigged model sinks onto it), Eugene hops onto the other log after walking home (now 50% faster).
- The flask pips drain right to left like the combo pips; the dropped flask floats and spins.
- Footsteps are a soft low bass note.
- Lore: bosses' main ship parts go to Cavendish "for safe keeping"; the tutorial asks for the cooling system to be handed over.
- The Chief Toad's beam tilts to the player's real height and distance, and both the jet and its hitbox are wider.
- Pause menu centred.
- Shop: type filters, a Purchased filter, scrap amounts as icons, and a preview-then-confirm purchase. The pockets' Upgrades tab shows only what is installed.
- The merchant crab and its cousins only appear once Cavendish gives the big-crab quest.

## Islands instead of cliffs (11-07)

Lawson asked for an ocean-island system in place of the cliff boundaries; see [islands](islands.md).

- **Islands.** The tutorial's mountain ring and the desert's perimeter dunes and entrance canyon are now beaches into the sea.
- **Docks.** There is a departure dock at the end of each stage and an arrival dock where the previous stage's boat lands. Interacting with a departure boat plays the voyage cutscene: sailing out, a wide aerial shot, a fade while the next scene loads, then sailing in and zooming back into the player's eyes.
- **No swimming.** Feet more than 1.3 m under the surface fade to black, cost 15 health and put the player back on the nearest dry land.
- **Water.** The water shader was reworked to be clearer, higher resolution and low-poly, in the style of the reference picture.
- **Placement and gates (my calls, not specified):**
  - The tutorial boat is behind Cavendish's camp and unlocks when the tutorial is finished; the demo end card still shows.
  - The desert arrival dock is at the player's start, and its departure dock is past the biome exit marker. That boat unlocks with the Engine Core and says the Fog Forest isn't built yet.
- **Open:**
  - Whether the tutorial's "Thanks for playing" card should stay now that the boat continues to the desert.
  - Inventory, health and gear do not carry between scenes yet. That is the save system's job, so the desert still starts with its own player setup.
  - Whether wading should slow the player.
  - Whether the voyage needs sound (sea, sail, gulls).
  - Whether 15 health is the right cost for deep water.
  - Whether the far islands should match the real next stages more closely.
  - The desert's Core Worm exit (in its test scene) and the departure dock are separate; when the boss goes into the desert scene, the worm's ambush should probably happen on the way to the dock.

## The crew sails too, camps and island outfits (11-08)

Lawson asked for three things (see [islands](islands.md)):
- The player physically boards the boat.
- Cavendish and Eugene come along, and set up camp near the arrival dock on the next island. The camp keeps the same structure with island theming.
- The player, Cavendish and Eugene change clothes for each island.

- **On the boat:** the voyage shows the mechanic's own body (the pockets figure's rounded model, from the player model revamp) walking aboard and standing at the tiller.
  - Cavendish and Eugene come down the dock and climb in.
  - The boat is now twice the size (about 10 m), with a raised boom and three thwarts, so the three of them fit.
- **Who comes:** Cavendish always does. Eugene comes once he is a friendly trader, which he always is by the time the tutorial boat unlocks.
- **Arrival:**
  - Everyone steps ashore. A short cut shows Cavendish and Eugene at the camp site while the camp goes up piece by piece; then they sit down by the fire.
  - The camp sits just inland of the desert's arrival dock, on the biome entrance's flat ground. It replaces the old "Cavendish (quest giver)" and merchant-spot placeholders there.
- **Desert camp:** the same pieces in the same layout as the base camp, restyled for the desert:
  - sandstone fire ring, driftwood logs and stands, and a terracotta-and-indigo tent;
  - additions: a sun shade over Cavendish's log, a rug and water jars.
  - The trophy stands show the same saved trophies.
- **Outfits (my calls on the details):**
  - Crash Meadow is everyone's current look.
  - In the desert:
    - **The mechanic:** khaki suit with rust trim, a bush hat with goggles, a neckerchief and suede gloves. This shows on the first-person sleeves too.
    - **Cavendish:** a sand-and-terracotta suit, his helmet frame and lamp off, a straw sun hat, sunglasses and a neckerchief.
    - **Eugene:** a beach parasol in his bucket, goggles and a bandana.
  - Each island's look is set by a `StageTheme` in its scene.
- **Desert residents are the desert scene's own:** the Cavendish and Eugene who step off the boat belong to the desert scene, so they are there (seated by the fire) however the desert is loaded. The tutorial's NPCs are not carried across scenes.
- **Open:**
  - Should the desert camp be missing anyone who didn't actually board? For example, sailing with `IgnoreRequirements` before Eugene was met. It always has both today.
  - Cavendish has small talk in the desert but no quests there yet.
  - Eugene's shop works, but inventory and upgrades still don't carry between scenes (see above).
  - Nicole owns the Desert Dunes scene: the camp install removed the two placeholders and added the camp, the residents and a `StageTheme`.

## The desert story (11-08)

Lawson asked for the desert to be set up with a short series of quests. See [desert story](desert-story.md).
- Each quest has a task, then one of the three mini-bosses in its own themed arena, which works as a proper arena.
- Placing the final trophy on its stand springs the Core Worm. It captures the player and takes them to a large underground arena.
- After the worm is beaten and its trophy collected, the ceiling falls in and the player emerges above ground.

- **Built:**
  - **Cavendish's three jobs, in order:**
    - Old Buzzard: pick up its feathers, then its Roost in the Wreck Field.
    - Burnout: put out its fires, then the Scorch Raceway in the Mesa Pass.
    - Sludge: seal the sump's leaks, then its Fuel Sump at the Buried Hull.
  - **Each mini-boss** appears only once its task is done. It drops its part and a new trophy, which goes on a new three-stand Chop Shop rack at the desert camp.
  - **The Core Worm:**
    - The third trophy on the rack springs the worm at camp, and it drags the player into its lair, a cavern 22 m under its old sand bowl.
    - The Engine Core plus a new fang trophy bring the roof down.
    - Redesigned three times at Lawson's request. His last brief (11-09): it should always play out the same, with physics-faithful interactions between the rubble, look natural, and leave an opening to climb out.
      - A gash in the roof, choked with broken rock you can see from the start, gives way.
      - The floor where it lands flashes red first; staying there gets you crushed.
      - Sand pours in as a debris cone, and about 220 angular rocks tumble down it.
      - The fall is a physics simulation run once when the level is built, and recorded. The game plays the recording, so it is identical every time.
      - The build checks the settled rocks leave a walking route out, and re-runs the fall without any that block it.
      - The gash stays open to the sky and the player climbs the rubble out. It all stays, so both areas connect.
    - The fang goes home on a stand, and Cavendish wraps up.
- **This settles, for the desert:**
  - **Placement:** the mini-bosses and the boss are now placed in the Desert Dunes level.
  - **What counts as the three encounters:** the three mini-bosses.
  - **When the boss comes:** after all three, via their trophies.
  - **The parts:** the mini-boss parts are recovered as before, and handed to Cavendish "for safe keeping" as in the tutorial.
- **My calls (open to change):**
  - the fixed job order;
  - the tasks;
  - an extra rack rather than sharing the three boss stands;
  - the fang as the worm's trophy;
  - the ambush at the camp rather than at the stage exit;
  - removing the old hermit-crab encounters.
- **Open:**
  - Nicole owns the Desert Dunes scene and environment; this regenerated both. The site radii grew from 16 m to 24 m, which reshuffled where some rocks and cacti landed.
  - Saving the story's progress: only the trophies persist today.
  - Balance of each fight in its new arena.
  - Whether the tutorial camp should also show stands 4-6.

## Testing tools (11-08)

Lawson asked to mark the End-key cheat as a testing tool, and for a second tool: the left and right arrows go to the next or previous stage. All quests of the stages before the one you land in count as done. See [testing tools](core-player.md#testing-tools).
- **What "done" means here (my call):** the stage is cleared, its ship parts and main part are recovered, and its boss trophies are on the stands. The stage you land in starts fresh.
- **Arrow keys:** removed from strafing (`Player/Move`) so that walking with them can't skip a stage.
- **Open:** whether the tools should be compiled out of release builds.

## Upgrade tiers, spawn safety, key bindings and title cycle (11-07)

- **Upgrade tiers.** Each upgrade is a line of small tiers (I, II, III), each dearer than the last; see [upgrades](upgrades.md). Totals at max tier match or slightly beat the old one-off upgrades: bolts +30%, health +30, two extra sips. Open: final costs need play-testing against how much scrap the tutorial actually hands out.
- **Spawn safety.** `Enemies/Common/SpawnSafety.cs` refuses an enemy spot that is off the NavMesh, has something solid within 7 m overhead, is below a terrain, overlaps solid geometry, or has no complete NavMesh path to the player (or the respawn point). Frog waves, desert fodder waves and the crab-cousin ambush pick only safe spots, and hand-placed crabs, frogs and fodder move to the nearest safe spot (within 8 m) when they start. Open: spots under tree canopies lower than 7 m count as "under" something and are skipped; frog waves fall back to the nearest NavMesh (with a warning) if a whole bank has no safe spot, so the quest can't stall.
- **Key bindings.** Keyboard and mouse controls can be rebound on the Controls page; gamepad stays fixed for now. The data is ready for the save system (see [core player](core-player.md)). Open: whether gamepad rebinding is wanted, and whether the number keys used by menu tabs should be rebindable.
- **Text padding.** One padding value per box size, the same on all four sides (`UiTheme.Pad`, `PadSmall`, `PadLarge`).
- **Title screen.** A Terraria-style day-night cycle, 150 s per day, opening at dusk.

## Combat and crash-site polish (11-07)

Lawson's list, as built. Numbers are provisional, not agreed balance.

- **Crash-site debris:** the random scatter of 140 pieces is replaced by a crash layout. A scorched skid trail runs down the trench, with wreckage dug in and pointing the way the ship slid. It is bunched where it struck and bounced (at the trench fires): a torn wing section on the trench lip, cargo spilled out of one side, light junk thrown past the nose, and ploughed dirt along the trench edges. About half as many pieces. Trees that grew in the trench are gone; the rest of the forest, the hollow and the pond are unchanged. See `CrashDebrisLayout`.
- **Merchant spawn flag:** the merchant crab has a **Spawn After Quest** setting. With it on, the crab and its cousins stay out of the world until the quest that sends you after them calls `SpawnForQuest`. In the tutorial that is Cavendish's big-crab quest (this was already the rule; it is now a setting on the crab instead of only the saved scene state).
- **Jump smash (player):** in mid-air with the laser out, press C (gamepad B) to raise the laser and dive. Landing sends a shockwave that hurts and shoves everything around you.
  - It is the player's version of the Chief Toad's jump slam.
  - Damage scales with the height you dived from: 15 at 0.8 m up to 60 from 8 m or higher (capped there). The radius grows from 2.5 m to 5.5 m.
  - Heavy Slam adds to it like it does to the combo finisher.
  - It does not stun: the 10-22 rule keeps stuns to the combo finisher. 1.2 s cooldown.
  - No fall damage was added. **Open:** whether it should stun, its numbers, and whether C is the right button.
- **Collectables on the ground:** gear, the flask, scrap, trophies and ship parts all show at one size (0.55 m on the longest side). They float with their middle 0.8 m above the ground (lower under a low ceiling, so hidden items stay hidden), bob, and spin. The scanner and laser now float in their hiding places instead of lying there. **Open:** whether big main ship parts should be larger than scrap.
- **Chief Toad beam:** both variants are used in every phase and take turns.
  - The **tracking jet** has a long windup (2.3 s, never under 1.6 s) that makes it obvious it is coming and that you need cover, without on-screen text. A water orb swells in his mouth, a sighting line locks onto you, a target ring follows you, and lock-on pings speed up into a sharp lock tone. It then turns after you faster than you can run.
  - The **torrent sweep** paints a wedge on the ground over the arc it will cover, then sweeps a much bigger, wider torrent slowly across it, so it stays on you longer.
  - Details in [Chief Toad](chief-toad.md).

## Player model revamp (11-07-26)

Christian's direction, as built. Still built in code, with no art assets.

- **First-person hands:** inspired by chunky, pudgy cartoon hands: a puffy palm, short thick fingers with round tips and a chunky thumb. The fingers now close: a fist with nothing out, wrapped round the laser or scanner, round the flask while drinking. They keep the tan work gloves, cream cuffs and orange sleeves.
- **The mechanic's build:** short and stocky, with a round belly, stubby legs, short arms and a big head with almost no neck. The outfit (orange suit, cream stripe, belt, teal Maintenance Corps patch, orange cap with cream badge, gloves, boots) and face (dark eyes, nose, stubble) are unchanged.
- **Where it shows:** the first-person hands and the pockets menu's Gear-tab figure. The player still has no body in the world (no shadow or legs when looking down), and the HUD face is unchanged.
- **Drinking pose:** the flask is now held in the fist with its neck to the mouth and tipped up for the swig. Before, it poked out of the back of the hand.
- **Smoothness pass (same day, Christian's request: "more smooth and not so blocky, especially the hands"):** the gloves, suit and arms are now each one seamless mesh built from rounded pieces melted together, so no seams or lumps show. The gloves are skinned so fingers bend smoothly; fingers are fatter, and in a fist the thumb wraps across the front. The head, cap, boots, eyes, patch and badge are rounder. The meshes are baked into an asset in the editor so scenes don't hitch building them.
- **Holding and drinking pass (same day, Christian's list):**
  - "The gun, flask and sensor don't seat well in the hands": each is now held by its real grip, measured against the actual models. The laser's pistol grip sits under its body, below the screen, so Christian chose to carry the laser **6 cm higher and 16 cm further out** so the holding arm shows (Player prefab `gripPosition` -0.02,-0.08,-0.22 → -0.03,-0.02,-0.06). The scanner is gripped by its side rail; the pockets figure holds both the same way.
  - "Small stubble with his mouth showing": the stubble band is replaced by a flat mouth and small stubble dots on the chin and jaw, as on the HUD portrait.
  - "More natural drinking, a big swig, easily turned into hold to chug": the flask comes up from below to the mouth with its bottom tipped up and the head tipped back, with two gulps; the pose is driven by `raise` and `gulps` so a hold-to-chug can stretch the swig. **Open:** the hold-to-chug mechanic itself (not built).
- **Open:** whether the gloves should stay or become bare hands like the reference (`FirstPersonHands` glove colour), and whether the player should get a world body later.

## The Mudlands and Drunk Driving (11-08-26)

Christian's request, built on `feature/mudlands`; the full design is in [The Mudlands](mudlands.md).

- **A new biome after the desert**, not in the original document's list. Same loop as before: camp, Cavendish's quest lines (three, in any order), a mini-boss at the end of each, then a stage boss. Built by a code builder like the tutorial and desert.
- **Drunk Driving** is the area's ability, unlocked by the Learner's Permit key item from the first quest line and kept after. It reuses the flask button: holding it chugs the scotch flask dry (2 drinks, no healing) and summons a car for 24 s (14 s until the 12-07 playtest; getting in also tops health up to 60%). Small creatures and wooden things get run over; anything big or solid head-on makes it explode (area damage and stun) and you are thrown clear. 30 s cooldown; refused when too drunk, at camp, or with no room.
- **Exception to the 10-22 stun rule:** the car's explosion stuns, including on mini-bosses, because the boss designs ask for it (Kart Kong's kart breaks, Silt walls it off). **Open.**
- **New upgrade slot "Car"** with seven car upgrades, plus three general Mudlands upgrades; three use the mini-bosses' key items.
- **Stage boss getaway:** Clutch McCheddar flees at 15% and must be rammed with the car; the chase hands out a free car, so the ability can't be on cooldown there.
- **Open:** where the Mudlands sits in the stage order; all numbers; whether the driving HUD should move to the game's HUD style.

## The Beetles mini-bosses (11-09)

Amanda's request: the Crystal Caves mini-boss is four beetles who want to be a band. See [The Beetles](cave-beetles.md).

- **Model:** the Jerry-Can Beetle model, without the can and the explosion, made mini-boss sized.
  - Crystal growths on the shell.
  - Small, stubby legs, and no antennae or mandibles, so it doesn't trigger bug phobia.
  - A microphone pack on the back and a headset mic.
- **Who they are:** identical apart from colour. Bug Lennon is red, Paul Arthropodney yellow, George Harrison blue and Scarab Starr green.
- **Talking:** each talks about the band (rock and roll, underground pop and other cave genres) when hit, through the dialogue subtitles, like the merchant crab's cousins.
- **Box-in:** they surround the player and charge together.
  - **Warning:** they rear up, their mic lights blink amber, and a closing ring marks when to jump.
  - **Jumped:** they slam into each other and hurt themselves.
  - **Grounded:** only the player is hurt.
- **Amanda's choices (11-09):**
  - No boss bars (revised the same day, after four stacked bars covered the screen): like the crab cousins, a beetle's name and health show in the crosshair target readout while you aim at it.
  - No on-screen text for the box-in at all: the beetles' moves, mic lights and the closing ring are the only warning, and the player works out the jump themselves.
  - **Committed charge (Amanda's fix):** the beetles charged after a player who was outside the circle. Now:
    - Once the ring appears, the box is fixed.
    - The charge goes straight at the box's middle and never turns after the player.
    - Unless a grounded player in the box takes the hit, the beetles collide, whether the player jumped or got out during the charge.
    - Leaving the box before the charge calls the box-in off. The beetles chase again but hold their attacks for 2.5 s.
  - Scrap drops only, no ship part.
  - No per-beetle phase 2. The band gets angrier as members fall: faster, with more frequent box-ins and a shorter warning.
- **Shared code:** `DesertMiniBoss` gained opt-outs of phase 2 (`HasPhaseTwo`) and of the boss bar (`ShowsBossBar`), and a protected `Engage()`. The defeat banner no longer mentions a part when there is none.
- **Test scene only:** it is not placed in the level yet.

### Rework to match the other mini-bosses (11-11)

Amanda asked for the beetles to work like the game's other mini-bosses (the desert duel bosses and the Shard Mole). Her choices replace these 11-09 points: no boss bars, no phases, scrap only, and the code-built model. See [The Beetles](cave-beetles.md).

- **Still a band of four, with the box-in:** one shared top boss bar, "The Beetles", shows their combined health, with phase notches.
- **Three phases on the band's combined health:** Rehearsal (100–66%), Performance (66–33%) and Encore (33–0%). Each starts with all four roaring and a banner. The band still speeds up as members fall.
- **New moves:** the drum stomp from phase 2 (a crystal shockwave to jump), and the stage dive from phase 3 (a shadow follows you, then it belly-flops on you).
- **Weak spot:** the belly, while a beetle is flipped on its back. A box-in crash (replacing the old daze) or a missed stage dive flips it.
- **Ship part:** the last beetle standing drops the **signal amplifier**, plus scrap as before.
- **Model:** rebuilt in Blender with a rig and clips, on `DuelBoss`, like the Shard Mole. The look is unchanged.
- **Numbers to the shared boss rules:** head-butt 15, box-in 30, stomp and shockwave 25, dive 28.
- **Follow-up (11-12, Amanda):**
  - The box-in is an even cross round the player. Its places are no longer pulled in by the zone edge, which bunched beetles together.
  - The fight should last as long as the other mini-bosses.
  - Crashes do no damage: they only flip the beetles, so all damage comes from the player.
  - The hard shell ignores laser swings and fists, takes 25% of a jump smash, and full damage from charged bolts. Flipped, everything gets through, and the belly takes 2.5x.
  - Health is 400 each (1,600 for the band).
  - One belly hit per flip: the first hit does 2.5x, then the beetle rolls straight back over.
  - **Loot:** only the last beetle drops anything: one 12-scrap pile and the signal amplifier, like the Mudlands mini-bosses' loot piles. The desert duel bosses drop no scrap, and the Chief Toad drops 14.
- **Shared code (11-12):** `JumpSmash.IsLanding` is true while the smash's blast deals damage. `DuelBoss.RoarShove` sets the roar's push (only the nearest beetle pushes, 3 m).
- **Shared code:** `DuelBoss` gained opt-in hooks (`PhaseHealth`, `RequestPhase`, `BannerName`, `TempoBonus`). `MiniBossHud` takes any `IBossBar`, so a group can share one bar. `DesertDuelBossBuilder.WeakSpot` is now `internal`.

## Final level and boss (planning 11-06 and 11-09; first slice 11-09)

Adam's planning sessions; see [final boss](final-boss.md).

- **Supersedes, for the finale:** the design document's "Return to crash site: Cavendish in a mech / Reactor Core" stays. These are added:
  - a wasteland theme;
  - raid-style shield tasks;
  - Eugene's crew call-in;
  - an escape off the island, then the space casino.
- **The parts:** each island's main part becomes one of the mech's weapons, and the mini-boss parts are its armour. This includes the Mudlands' Landing Gear, which wasn't in the design document's list.
- **Built in the first slice:** see the final boss page. The rest is placeholders, listed there.
- **Shared code touched:**
  - a Finale stage, last in the stage-skip tool, so the right arrow in the desert now goes to the Wasteland;
  - a `call_crew` key binding (G);
  - `PlayerSlowReceiver.ExtraSlow`;
  - the scene added to the build list.
- **Open:** balance, the mech's final look, the approach and cutscenes, and the island order in between.

## One boss health bar for every boss (12-04-26)

- Christian: the boss bars weren't the same on every level. The Core Worm had its own (wide, thick, dark-red track, phase name under it) and every other boss used the thinner mini-boss bar. Decision: every boss except the final one (Cavendish keeps the Wasteland's own `FinaleHud` bar) uses the Core Worm's look.
- Built in `MiniBossHud` (the shared bar): wide bar (up to 900 px at 1080p) on a dark-red track in a black frame, black notches where each phase starts, "NAME — Phase" under it. Kept from the old mini-boss bar: amber > orange > red > crimson fill by phase, green pulse while healing, white flash during a phase change, several bars stacking. Sizes follow the UI canvas scale (1920x1080, match 0.5) and the width leaves room for the quest tracker in the top-right corner.
- The Core Worm now registers with `MiniBossHud` through `CorewormHud.ShowBoss` (its own bar drawing was removed; the name card, subtitles and fades stay in `CorewormHud`). Its bar flashes white for 1 s when a phase starts and shows "(invulnerable)" after the phase name while it can't be hurt. `Coreworm.cs` is unchanged.
- Regular enemies were already the same everywhere (the crosshair readout in `GameHud`); unchanged.
- **Open:** Eugene the merchant crab (tutorial mini-boss) has no boss bar, only the crosshair readout.

## Melee, rage and Moon Shoes (11-10)

Adam's request and answers; see [melee, rage and Moon Shoes](melee-rage.md).

- **Where:** only the final boss level and the melee test arena (Adam, same day: kept out of the rest of the game so it doesn't conflict with the team's work). Those two scenes hand out Knuckles III and Moon Shoes III; nothing is sold, and the shop, pockets, upgrade catalog and main HUD are unchanged.
- **Fists:** bare fists join the Q cycle (laser → scanner → fists) there.
- **Gaussian Brass Knuckles:** the tricks unlock by tier:
  - I: the magnet lunge;
  - II: overcharge marks, chain lightning and the magnet pull;
  - III: finishers on V, with a shockwave.
- **The spreading effects (Adam's wording):** punches mark; melee kills and punches on marked enemies throw chain lightning; finishers slam a shockwave plus lightning and set off nearby marks; higher rage reaches further.
- **Rage:** any kill +1, melee +2, finisher +3, up to 10. Each stack adds 6% to every hit the player deals (bosses included) and 3% speed. It drains after 6 s without a kill.
- **Moon Shoes:** three tiers of run speed and jump height. Tier III adds a double jump in the direction the keys point.
- **Design document:** it calls the laser the sole story weapon and extra weapons a stretch goal. The fists are treated as gear for the hands, at the lead's request.
- **Test arena:** `MeleeArena.unity`, built on the Enemy Test box, with the finale's robot horde and testing keys.
- **In the final boss (Adam, same day):**
  - the repair robots can be finished below a quarter of their health (`Finishable`; never the mech);
  - the horde is weighted to melee rushers and spawns closer;
  - no rebalance until playtesting.
- **Open:** balance, whether finishers heal, a gamepad finisher button, the jump smash with fists, and whether and where the gear is sold later.

## Mudlands alien reskin (11-10-26)

- Feedback to Christian: the Mudlands enemies and bosses read as Earth animals, and their metal as new human gear, while the rest of the game uses goofy alien creatures built around ship junk. Decision: make the creatures alien and turn their metal into scrap from the crashed ship, changing as little as possible (colours and a few parts; no behaviour, numbers or sizes).
- Done for the five Mudlands creatures and the world (see [Mudlands](mudlands.md), Status). Ship scrap is shown one way everywhere: off-white hull (`MudPalette.Hull`), the orange stripe, rivets (`MeshKit.ScrapPanel`).
- Kept: clothes and props that are jokes (overalls, straw hat, vest and bow tie, moonshine barrels), and the words on signs, since the quest uses them.
- Not done yet: the biker mice and the four bosses (suggested: salvage kart for Kart Kong, gill frills for Silt, ship running light on the witch's broom, salvage chopper for Clutch).
- Second pass (Christian, same day): "give the world a more alien feel especially the houses, avoid the overuse of metal, ensure the collision of all buildings works". Houses became the swamp folk's own architecture (pod husk, ribs, mushroom caps, leaf roofs, root stilts, mint-glowing round windows) on their old footprints; ship salvage is kept to the test kiosk and gas pumps; every building's collision follows its shape, with roofs kept out of the NavMesh. Details in [Mudlands](mudlands.md), Status.

## Mudlands quests one at a time (11-20-26)

- Christian: the scanner pointed at the nearest objective of any of three parallel quest lines, so it flipped between them. Decision: the Mudlands runs one quest at a time (10 in a chain), and every quest ends with a trip back to Cavendish. He chose to keep the walk back as the loop rather than radio check-ins, and to make it worth it (pay, Eugene restocking, ship parts on a pile at camp, world changes) with short cuts on the way. Details in [Mudlands](mudlands.md), section 4.
- Shared code: the scanner, `QuestSignalSource` and `QuestTask` are unchanged (one quest's signals at a time is enough). One small hook in `MerchantMenuUi` (`Stocked`, `RestockNote`) lets a level hold back shop stock; it does nothing unless a level sets it.

## Mudlands bosses: three named phases (12-04-26)

- Christian: "To better match the rest of the game, give each miniboss and boss in the mudlands 3 named phases with changes or added attacks in each phase", then "Make it the same phase ranges as the desert. add new attacks if needed. Ensure they all work and make sense in the kit."
- Decision: every Mudlands boss changes at 65% and 30% (Briarwing's ranges, the desert's three-phase boss), with names on the boss bar. Kart Kong: Joyride / Tantrum / Going Bananas (his phase 2 is still the kart breaking, at 65% at the latest). Silt: Still Water / Stone Fist / Landslide. Granny Drowse: Forty Winks / Wide Awake / Witching Hour. Clutch: Easy Rider / Chain Gang / Nitro.
- New attacks where a phase only got faster or didn't exist: Kong's **tyre rain** (Going Bananas), Silt's **tremor** plus a three-line earth rush and five mud balls (Landslide), the witch's **hex storm** plus eight globs and three spore pods (Witching Hour). Clutch's phases already added moves; only his thresholds (66/33 to 65/30) and names changed. Details in [the Mudlands](mudlands.md#6-bosses).
- Choices made without a ruling, to confirm: the phase names; Silt's tremor reaches 13.5 m and fires whenever you're within 14 m (his usual fighting distance is 8-14 m; a shorter one rarely fired in testing); Silt's and the witch's third phase start with a 1.6 s pause and a banner like the Chief Toad's overflow; Kong's tyres appear over his hands rather than in them.
- Checked in Unity (12-04, Play mode, god mode, phases forced with a git-ignored helper): every phase name and change for all four bosses, the tremor (burst frames), the hex storm, the tyre rain, Kong's kart giving out when worn down, 0 errors.

## Mudlands road blocks you can't walk round (12-04-26)

- Christian, playing the Mudlands: "short cuts make no sense. there are road blocks but you can just walk around them, i dont want any text saying like 'a car would break this'. Make the environment look more natural", then "i dont want signs that obviously say short cut".
- Decision: the ground makes the blocks real. **The Bluffs**, a cliff-faced wooded ridge from the south-west ring to near the Flats road, now stands between the camp road and Rotwood; the Logging Chute is a narrow cutting through it and the log jam fills the cutting wall to wall. **The Haul Cut**: the haul road runs down a cutting from the edge of Rotwood to a hollow round the still, and each barricade is a line of three that closes it bank to bank. The tops of the cliffs carry a line of trees and rocks with a low invisible fence through them, because the character controller can hop up slopes steeper than its limit.
- Text: the "SHORT CUT" signs are gone, and so are the toasts when you shoot something only a car or a blast can break (it just shudders), Cavendish's log-jam line and the tracker's short-cut line. Cavendish still briefs the Practical (drive through the barricades); that is the quest itself.
- Moved for it: the log jam (into the cutting), the sawmill (to the west edge of Rotwood), the haul road turtle (3 m off the middle) and two possums (into the cutting). Details in [the Mudlands](mudlands.md), section 4.

## Mudlands polish after a playthrough (12-05-26)

- Christian's list: gaps in the log jam; no name or health bar on breakable things, the cursed lanterns or bosses (the big bar is enough); gongs with subtle indicators that are part of the gong and go away after the quest, I/II/III inscribed on them, subtle wrong-order feedback, the Spirit Road crashing down on a wrong order with a restart at gong 1, parkour between the gongs, no clipping between road and stones; subtler lantern glow; fewer, less hand-holdy signs; darker mud roads; boss cutscenes you must watch, and a boss that despawns when you die and plays its cutscene again; Cavendish and Eugene properly seated, with mushroom-inspired swamp outfits only in the Mudlands.
- Decisions: the crosshair readout is hidden through one new `Health.HideReadout` flag (set by Mudlands breakables and by every boss registered with the big bar), so other enemies are unchanged. The gongs moved into a line beside the Spirit Road so the stones run gong to gong without crossing it. The scanner now points at every unrung gong, not just the next one (the numerals tell the order). Road signs were deleted rather than redesigned; building names, the kiosk's TEST and the barricades' ROAD CLOSED stay. The Mudlands outfits are a new `IslandLook.Swamp`, applied by an `IslandOutfit` component on the two of them instead of a scene `StageTheme`, so the mechanic's hands and the car keep the Mudlands' current look. Details in [the Mudlands](mudlands.md), section 4, "Polish round (12-05)".
- Teammate files touched (small): `Health.cs` (the flag), `GameHud.cs` (one condition), `MiniBossHud.cs` and `CorewormHud.cs` (set the flag when a boss bar goes up), `Outfits.cs` and `StageTheme.cs` (the swamp look).

## Four Mudlands trophies (12-06-26)

- Christian: the Mudlands gets four trophies like everyone else's; the upgrades Eugene made from the bosses' drops are simply on sale once that trophy is placed.
- Kart Kong, Silt and Granny Drowse drop trophies (their old key items, same Ids) for four bog-plank stands at camp (slots 9-12, south-west of the fire). Mud Tires, Shockwave Shocks and Bigger Boom no longer take a key item; each appears on Eugene's Mudlands shelves when its trophy goes on a stand.
- **My call:** each boss's loot job now ends only when its trophy is on a stand and its part is picked up (as on the desert and caves), so the trophy can't be forgotten; Clutch's aviators included. See [trophy stands](trophy-stands.md#four-mudlands-trophies-12-06).
- **My call:** the stands moved from north-east (48°, behind Cavendish's safe-keeping pile) to south-west (214-247°): four stands with gaps round them didn't fit between the desert's and the tutorial's. Not yet looked at in the camps.

## Mudlands buildings in Blender (11-22-26)

- Lawson: the Mudlands buildings had nonsensical designs (structure built in front of windows), disjointed pieces (see-through roof undersides, parts that don't meet) and z-fighting on a roof. Decision: rebuild every building as a closed low-poly Blender model in Christian's look and on his footprints, and fix z-fighting across the whole level. Details in [Mudlands](mudlands.md), Status.
- Choices made without a ruling, to confirm: the sunken chapel gets its own model (the cabin plus a taller cap and a bell turret; it was the Flats cabin's model before); the Greasy Spoon's porch awning was raised above its front windows (it crossed them) and its porch deck now sits in front of the wall; the shelf fungi on the hall walls take the building's cap colour.
- Left alone (shared with other levels, flagged for whoever owns them): the boat's trim and hull, the base camp's supplies crate against the tent and the tent's logs, the trophy stands' insets, the swamp dock's posts and beams (2 cm), and the held flask, scanner and Cavendish models have coplanar or nearly coplanar faces.

## Desert boss revamp (11-10)

Lawson asked for the three desert mini-bosses to be rebuilt as harder, Souls-leaning fights with 3-4 phases each. The design and his answers are in [desert-bosses.md](desert-bosses.md). Briarwing, Cindermaw and Pitchclaw replace Old Buzzard, Burnout and Sludge in the desert story; the old prefabs and scripts stay in the project, unused by the story.

- **Decided:** a dodge now (Left Alt, i-frames); heavy hits (a big attack takes about 30% of the player's health); pure duels with no fodder; the stolen-ship-part frame kept with new names; a mostly grounded wyvern; smoke clouds with a glow tell; fuel that ignites; large bosses.
- **Open, until the rewards pass:** the trophies (Old Buzzard's Tail Feathers, Burnout's Thorn Crest, Sludge's Stinger) and Cavendish's lines about them keep their old names; the post-boss upgrades and items are not designed yet.
- **Open, until the quest pass:** the tasks before each fight (pick up what Briarwing dropped, put out Cindermaw's fires, seal the leaks round Pitchclaw's sump) are the old ones with new names. The pickups along Briarwing's trail are still the old feather props.
- **Open:** whether the old Chop Shop prefabs (and their test scenes) should be deleted once the new fights are approved.

## Final stage order (12-05)

Adam: "1. tutorial, 2. caves where player unlocks knuckles, 3. swamp where player unlocks the car, 4. desert, 5. final boss in wastelands ... this will be the finalized game level order." It replaces the 11-22 order (tutorial, Mudlands, desert, caves). Melee starts early, so the Gaussian Brass Knuckles (earned in the caves' Knuckle Down quest) come before the Mudlands and the desert.

- **Boats:** the tutorial's boat sails to the Crystal Caves. The caves' dock, which had nowhere to go, sails to the Mudlands once Cavendish's caves wrap-up is done ("CrystalCavesHome"). The Mudlands' boat still sails to the desert. The desert's north boat and its stage exit now go to the Wasteland, which already had an arrival dock.
- **Unlocks:** the tutorial unlocks the caves, the Cave Axolotl's Flight Control Module unlocks the Mudlands, the Mudlands unlocks the desert (unchanged), and the Core Worm's Engine Core unlocks the finale.
- **Camps:** every camp shows the tutorial's stand and the stands of each island sailed up to it. The caves camp has the tutorial's and its own four, the Mudlands camp adds the caves' rack, and the desert camp has all ten. Save slots are unchanged (0 tutorial, 1-4 desert, 5-8 caves, 9 Mudlands). **Signal Lost > Islands > Link Stage Order** now also adds or removes stand groups in the camps as they stand, without rebuilding the levels.
- **Stage-skip tool:** tutorial, caves, Mudlands, desert, Wasteland. Skipping past the caves counts the knuckles as earned (`MudlandsProgress.KnucklesFlag`), and skipping past the Mudlands counts the permit, as before.
- **Text:** Cavendish's last tutorial line now names the caves ("Tomorrow: the Crystal Caves. Mind your head."). The caves' and the desert's wrap-ups already said "the next island"; the Mudlands' wrap-up already names the desert.
- **Open:**
  - **Caves difficulty:** the caves were tuned as the fourth stage, after the desert ("a step above Pitchclaw" for the Geode Bear). They are now second, with only the tutorial's upgrades. Adam asked to record this and not retune until a playtest.
  - **The stand ring** no longer reads clockwise in sailing order (tutorial, Mudlands, desert, caves round the ring). Each set's angles were fitted round its camp's paths and props, so they were kept.
  - **The tutorial's horizon island** is still the silhouette named `MudlandsIslandSilhouette`; it is only a shape, so it now stands for the caves.
  - **The Fog Forest and the Navigation Computer:** the design document's Fog Forest is not in the final order, and the mech plan has a Navigation Computer weapon from it. Where (or whether) the Navigation Computer is found is open.
  - **Car on the caves:** the caves come before the permit, so the car is normally not there. The Cave Axolotl's entrance still parks it if a test brings it.
- **Checked (12-05):** in a batch copy of the project, Link Stage Order ran (and changed nothing on a second run), Validate Stage Order and the caves' scene and story validators passed, and `tools/unity/StageChainSmoke.cs` sailed the whole chain by boat: tutorial, caves (stands 0, 5-8), Mudlands (0, 5-9, knuckles carried), desert (all ten, knuckles and car carried), Wasteland. Pictures of the three camps showed the new stand sets on clear ground.
- **Found while testing:**
  - **Fixed:** `MudBossEncounter` read `PlayerLife.Health` in `OnEnable`, before `PlayerLife.Awake` had set it on some loads, which threw and left the boss without its player-death reset. It now reads the player's `Health` component itself.
  - **Not fixed (desert revamp, in progress):** the desert's runtime NavMesh build logs "Source mesh DesertRockFin does not allow read access. This will work in playmode in the editor but not in player". In a built game the desert's NavMesh would be missing those rocks. The fix is to turn on Read/Write for that mesh (or leave it out of the NavMesh sources).

## Stage order, themed cars and wyvern flight (11-22)

**Superseded by the [final stage order](#final-stage-order-12-05) for the order itself.** The user's three requests, built together. See [islands](islands.md#the-stages), [trophy stands](trophy-stands.md), [the Mudlands](mudlands.md) and [desert bosses](desert-bosses.md#briarwing-the-thorn-wyvern-the-wreck-field).

- **The Mudlands is the second stage.** The user: "make the marsh stage the second stage so that the player has access to the car on the following stages". The islands are now sailed Crash Meadow, the Mudlands, the Desert Dunes, the Crystal Caves, then the finale. This settles the Mudlands' "where in the order" question (it was an open question).
  - **Boats:** the tutorial's boat sails to the Mudlands. The Mudlands' dock, which was only an arrival dock, also departs, to the desert, once Clutch is beaten (`StageProgress` "Mudlands"). The desert's north boat sails to the Crystal Caves (it went to the Mudlands since 11-20). The caves' boat still has nowhere to go: the Fog Forest isn't built.
  - **The desert's stage exit** (`DesertStageExit.nextStageScene`) names the Crystal Caves. In the desert scene the exit hands over to the boat (`returnAfterCore` is off), so this only matters if that changes. **Signal Lost > Islands > Link Stage Order** sets every boat and the exit in the scenes as they stand. It replaces **Signal Lost > Mudlands > Link Desert Exit To Mudlands**. **Validate Stage Order** checks them.
  - **The car carries over.** The pockets don't carry between scenes yet, so earning the Learner's Permit also sets a session flag (`MudlandsProgress.PermitFlag`). Drunk Driving stays unlocked on every later island in that Play session. Car upgrades bought in the Mudlands still don't carry over; that's the save system's job.
  - **On islands with the car (my calls):** each island camp is a no-parking zone (`IslandCamp` adds one). The Core Worm's ambush and the Cave Axolotl's entrance park the car first.
  - **Camps:** every camp shows the stands of the islands sailed before it, in sailing order. The Mudlands camp has the tutorial's stand and Clutch's; the desert camp adds Clutch's; the caves camp has all ten. Save slots are unchanged (0 tutorial, 1-4 desert, 5-8 caves, 9 Mudlands), so saves stay valid. The Mudlands stand moved round the ring to 48 degrees (north-east), between the tutorial's and the desert's, so the ring still reads in the order earned.
  - **Text:** Cavendish's last tutorial line ("Tomorrow: the Mudlands"), his Mudlands wrap-up and the Mudlands' last objective name the next island. The desert's homecoming still says "the next island"; it's left alone because the desert story is being reworked on another branch.
  - **Stage-skip tool:** tutorial, Mudlands, desert, caves, Wasteland. Skipping past the Mudlands counts the permit as earned.
  - **Checked against the old order, not changed (open):**
    - **Difficulty by rank:** the Mudlands' numbers were set as the stage after the desert. Its fodder (Mudpuppy 20 HP) now comes before the desert's (Spark Tick 8), and its bosses before the desert's harder duel bosses. The Geode Bear was tuned "a step above Pitchclaw, since the caves come after the desert and before the Mudlands": the caves are still after the desert. Rebalancing is a playtest question.
    - **Upgrades:** tiers are per line and regions are per island, so nothing depends on the order. Shop stock doesn't carry between scenes, as before.
    - **Finale:** each island's main part is one of the mech's weapons, whatever the order; unchanged.
    - **The design document's biome list:** Desert, Fog Forest, Crystal Caverns, then the return to the crash site. The Mudlands isn't in it and the Fog Forest isn't built. Whether the Fog Forest comes after the caves is still open.
    - **The tutorial horizon:** the island on it is renamed for the Mudlands, but its silhouette is still the desert-coloured one.
- **A car for each island.** The car is dressed for the island it is called on (`CarModel.Style`, picked from the scene). The driving, colliders, seat, steering wheel, headlight and wheel spots are the same for all of them.
  - **The Mudlands** keeps the beaten-up muscle car.
  - **The Desert Dunes: the Dune Mule.** From the user's reference, a white open-top off-roader crawling over red rock. White, boxy and doorless, with a flat bonnet, round headlights either side of a seven-slot grille, black flares, big lugged all-terrain tyres on black wheels, a black roll bar, an upright windscreen frame, a tailgate spare and a jerry can. It's an original design with no maker's names or badges.
  - **The Crystal Caves: the Geode Crawler** (my call). A hazard-yellow mining buggy over slate armour, with an open roll cage and lamp bar, glowing cave crystals growing off it, an ore bin of crystals, and brighter, cooler headlights for the dark.
  - **The Wasteland: the Scrap Runner** (my call). A soot-and-rust rat rod armoured with the crashed ship's hull panels, with a blower and stacks, a spiked ram, a grille windscreen and a roof rack.
  - The tutorial never has the car. Test scenes get the muscle car unless their `StageTheme` is the desert.
- **Briarwing's flight.** It flew "strongly", too stiff and too powerful. The user's reference was a dragon-flight video. The flight clips are now solved from what the wing does (stroke angle, sweep, fold), not typed joint angles (`tools/blender/desert_wyvern.py`, `wing_pose`).
  - **Flap:** a full, wide downstroke that drives the body up, then a slower upstroke with the wing folded at the elbow and wrist. One beat every 1.2 s for an animal about 19 m across the wings.
  - **Glide:** wings held open, with the fingers working.
  - **Hover:** the body raised, the wings sweeping forward and back.
  - **Takeoff:** a crouch and spring into two full beats.
  - **Plunge:** wings folding back in stages.
  - **Land:** the flare, two braking beats, the touchdown taken in the legs, and the wings folded away.
  - **The code follows the beats.** The climb surges on each downstroke and nearly stalls on the upstroke. It climbs at about 5.5 m/s (it was a 15 m lift in about a second), flies where it is heading at up to 9 m/s, and banks into turns and pitches with its climb. It flaps to catch up, glides at speed and hovers over its prey before the stoop. The stoop now accelerates rather than sliding at a constant speed.
  - **Landing:** if it loses its target in the air it now flares and lands instead of diving at nothing (my call).
  - **Wingspan:** the open wing is about 19 m across (the doc said about 14 m, which was the half-open pose).
  - **Timing:** the climb to 13 m now takes about 3.4 s (it was about 1.2 s to 15 m). The whole dive bomb took 9.6 s in the Play Mode check, so it gives about 2 s more warning. Damage and the other moves are unchanged.
- **Checked (Unity 6000.6.2f1, a disposable copy under %TEMP%, smokes in `tools/unity/`):**
  - **Compiles.**
  - **Link Stage Order:** the second run changes nothing. Validate Stage Order passes.
  - **Rebuilt:** the desert camp, the caves' camp and story (its validation passes), the Mudlands level (no scenery moved; only the camp's stands and the dock changed) and Briarwing.
  - **Play mode** (`StageChainSmoke`): the real voyages, tutorial to Mudlands to desert to caves, then the stage skip to the Wasteland, with each camp's stands as above. The permit carried over: the Dune Mule, the Geode Crawler and the Scrap Runner spawn with the usual colliders and seat.
  - **Not checked:** driving each car by hand, the car in the Core Worm ambush or the Axolotl entrance, and playing the Mudlands right after the tutorial for difficulty.

## Combat refinement (12-05)

Adam's decisions, before more final-boss tweaks. Details in [melee rage](melee-rage.md) and [final boss](final-boss.md#taking-less-damage-12-05).

- **Melee from the start:** every player has bare fists (low damage, rage meter, no tricks). The knuckles' tiers are story rewards: I from Amanda's Knuckle Down quest (the caves, stage 2), II from Clutch (the Mudlands), III from Briarwing (early in the desert), so they are maxed by the desert. The team agreed melee goes in early, so it now touches shared systems (the key binding labels, `PlayerGear`'s docs, the caves' item card).
- **The finisher is gone, replaced by the smash** (left and right click together): a ground smash from Knuckles I; an air slam from II that hits harder and wider the further it falls, with bigger effects; at III both reach further and set off overcharge marks. The V key binding was removed.
- **Life steal:** knuckle melee damage heals 4/5/6% by tier, up to ×1.5 with rage.
- **The mech** deals 30% less damage, its wind-ups last 30% longer, and its warnings are brighter and blink before landing.
- **My calls:** the two clicks count as together within 0.15 s (a punch from the first click is cancelled into the smash; a right click waits that long before pulling); bare fists can't smash; Knuckles I can't air slam; chain lightning doesn't heal; the robots' damage (70%) is unchanged; the fists still need the laser found first.
- **Found while testing:** `tools/unity/CrystalCavesStorySmoke.cs` fails on main too ("Expected the homecoming, got FinaleLoot"): it never picks up the Cave Axolotl's gill frond, which the story has also needed since 11-20. Not changed here.

## Boss overhaul (12-05)

Adam's request after the combat refinement: a new Blender model for Cavendish's mech, a game-wide laser change, a boss combo for melee, more fodder, and an easier boss. Details in [final boss](final-boss.md#the-boss-overhaul-12-05) and [melee rage](melee-rage.md#the-boss-combo-12-05).

- **Adam's answers to the questions before building:**
  - The climb is safe and the slam spends the rage; 10 punches.
  - Bolts fly until they hit, and the mech gets full-body hitboxes.
  - Spark Ticks are rare, with at most 2 alive.
  - A glass canopy in the head; the chest reactor is the weak point and fires the laser.
  - Trim to six attacks.
  - Hard but fair, about 2–3 deaths for a new player.
  - Commit the combat refinement first, then build this on its own branch.
- **The model:** about 20.5 m, Pacific Rim meets a Decepticon, made by a Blender script (`tools/blender/cavendish_mech.py`) through the Blender MCP set up for it (telemetry and all asset/AI-generation integrations off, so nothing third-party comes in). Rigid parts on pivots, animated in code like the other bosses.
- **The laser:** bolts fly until they hit something (1000 m safety cap). Adam: "If this is a problem later, I'll tweak range again." The scanner's and the aim's ranges follow it.
- **My calls:**
  - The freezing sweep became the chest laser (the coolant identity stays with the tidal wave), and its ice became short-lived scorch fire.
  - Phase 3 has no new attack now that the napalm is cut. Instead it gets a third rocket volley and the double wave.
  - The combo needs Knuckles II (the magnet pull), opens at 45 m, and the mech is stunned for 3 s after the slam.
  - The horde comes every 3.5 s, up to 10.
  - The prefab and scenes still store the old 30 m `shotRange`, which is now ignored.
- **Ambiguity recorded:** the request said "above 75% rage stacks"; with 10 stacks that is read as 8 or more (7.5 rounded up). The HUD says "RAGE x / 8".

## Boss mechanics (12-06)

Adam's request after playing the overhaul: clean up dead robots' parts, rework the boss combo (hold the grip, a sensible range, no rage refill, a third-person view, every boss, Knuckles III, no one-shots), replace the conduits with Destiny-style shield tasks, make the fight harder, and remake the crashed ship in Blender. Details in [final boss](final-boss.md#shield-tasks-and-balance-12-06), [melee](melee-rage.md#the-boss-combo-every-boss-12-06) and [tutorial core loop](tutorial-core-loop.md#the-crash-site).

- **Adam's answers to the questions before building:**
  - Shield tasks: one per shield, the first with motes (with decay, replacing ribbons) and the second with a light beam. Missing the timer is a hard wipe.
  - Combo damage is a share of max health (8% bosses, 12% mini-bosses), with no rage from the landing.
  - Start range is 12 m, and releasing right click drops the player.
  - Life steal down and halved in boss fights, plus a harder mech.
  - The combo works on all bosses at any time, and the third-person view uses the mechanic model.
  - The ship keeps the same layout with a new model, and the Wasteland gets a burnt version.
  - Commit the overhaul first, then branch.
- **My calls:**
  - **Combo damage:** 40% of the budget is spread over the punches and the rest goes to the slam; the budget stops at the current phase's end.
  - **Combo hop:** a quarter turn per punch.
  - **Shield tasks:** 2:30 per shield; up to 3 task robots alive; Lightbearer lasts 30 s. Motes: 3 per Charged kill, decay every 10 s, last 25 s on the ground.
  - **Breather:** 3 s.
  - **Robotified bosses:** robotified stage bosses in the Wasteland count as mini-bosses for the combo.
  - **Ship model:** the generated hull keeps its colliders under the model; the debris models are stretched to the old pieces.
- **Not covered:** the tutorial's big crab can't be climbed (it isn't a boss component). The Wasteland's scattered debris pieces share the tutorial's clean look.

## Boss instructions, gear keys and god mode (12-06)

Adam's requests after reading how the mirrors work. Details in [final boss](final-boss.md#instructions-the-shield-panel-and-locking-mirrors-12-06), [core player](core-player.md) and [melee](melee-rage.md#controls).

- **Adam's answers to the questions before building:**
  - Instruction windows show the first time each mechanic comes up in a run, for the robots, motes, mirrors and the boss combo.
  - While one is open: 5% speed and the overload timer paused.
  - The finale's tasks and robots move to the side panel; the top bar keeps name, health and phase.
  - God mode keeps the End cheat and adds immunity.
  - Q with the scanner out does nothing.
  - Commit the previous round first, then build this as a second commit.
- **Gear keys, game-wide:** Q scanner, 1 laser, 2 fists; the mouse wheel cycles laser, scanner, fists. The 1 and 2 keys were the unused "Previous" and "Next" actions, renamed `EquipLaser` and `EquipFists`, plus a new `CycleGear` on the wheel. Both are rebindable in the settings ("Mining laser", "Fists / knuckles"), and "swap" keeps its id as the scanner key.
- **Immune after a boss combo (bug):** the combo and the fists' slam each saved the player's `Invulnerable` flag and put back what they saved. Holding both buttons through the slam started a fists slam dive mid-fall, which saved "immune" (the combo's) and restored it after the combo had cleared it, so the player stayed immune. Fix: `Health.Guard(owner)` / `Unguard(owner)`, one claim per owner. The combo, the fists, the Mudlands boss entrances, the Chief Toad cutscene and the instruction windows use it. `FinaleSmoke` now starts a fists slam mid-fall and checks the player can be hurt after landing.
- **My calls:** the windows also stop the 12 s count while the game is paused; the gamepad's d-pad left and right pick the laser and fists (as "Previous" and "Next" were bound).


## Compass (12-06, overnight)

Adam: "Many quests throughout the game reference cardinal directions but there is no compass." He chose a strip at the top of the screen. Details in [core player](core-player.md#hud-and-menus).

- **My calls:** north is world +Z (checked against the Mudlands map and the quests that already say "north-west of camp"). The heading readout is a three-digit number with no degree sign, because the HUD font has none. The shared boss bar (`MiniBossHud`), the finale's top bar and the boss-combo panel all moved down 58 reference pixels to make room. The compass hides with the status bar (no player, full-screen menus).

## Boss fight polish (12-06, overnight)

Adam's overnight list; details in [final boss](final-boss.md#no-scrap-the-last-stand-beam-and-the-drone-view-12-06-overnight) and [melee](melee-rage.md#which-boss-the-combo-will-start-on-12-06-overnight).

- **Adam's answers:**
  - Enemies in the final fight drop no scrap, only the boss mechanic's items.
  - The last stand beam is an instant wipe.
- **My calls (worth a look in play):**
  - **When the last stand fires:** twice, when phase 3 passes 25% and 12% health.
  - **Strip and warning:** the zone is an 18 m strip through the player. After the slow-motion zoom-out there are 5 s to get out.
  - **The zoom-out:** 3 s of real time at 10% speed.
  - **Combo selection:** the outline is a blue column, not a shader outline of the boss's shape. The project has no outline shader, and the column reads on every boss.
  - **Aim assist:** 14° to select, 28° to stay selected.
  - **The shared drone camera:** the briefings' drone view circles what the window is about. It is the same camera as the beam's, the worm grab's and the cutscenes'.

## Worm grab (12-06, overnight)

Adam's request: the Sand Worm (and the finale's Mecha-Worm) grabs the player, drags them under, and 30 left clicks punch them out. Details in [desert boss](desert-boss.md#the-grab-12-06-overnight).

- **Adam's numbers:** 1% damage a second, never more than 10%, and 30 punches to get out.
- **My calls (worth a look in play):**
  - **Catch radius:** about 3.4 m from the marked spot.
  - **Time limit:** if the player doesn't punch out, it spits them out after 12 s. With the 10% cap that only matters for players who don't mash.
  - **Stun lock:** it lasts 1.2 s after the player lets go of the combo.
  - **Grab weight:** the grab has the same weight as the other moves in every phase.
  - **Animation:** the Blender rig drives only lift, tilt, jaw and gulp over the code-built body. The worm isn't a skinned mesh, so a full Blender body animation would mean remodelling the boss.

## Wasteland ground and landmarks (12-06, overnight)

Adam: re-texture the Wasteland's ground in Blender and add rocks and structures for more character. Details in [final boss](final-boss.md#the-wastelands-ground-and-landmarks-12-06-overnight).

- **My calls (worth a look):**
  - **Ground:** the facet palette stays, with detail textures over it. It is not a new smooth splat-mapped terrain, so it still matches the other islands' low-poly look.
  - **Ruins:** a radio mast, a bunker, pylons, a shack, fuel tanks and a beached ribcage. They hint at people who lived here before the crash, and the ribs foreshadow the sea creature in the ending.
  - **Placement:** landmarks stay off the story's walking route.
  - **Scene rebuild:** `Wasteland.unity` was rebuilt by the builder. Any hand edits to that scene on other branches will conflict; the builder is the source of truth.


## Cutscenes (12-06, overnight)

Adam's request: a reusable cutscene system, a drone-footage boss intro, a third-person ending, and the tutorial's crash opening redone in the same format. Details in [cutscenes](cutscenes.md).

- **Adam's answers:**
  - The mechanic, Eugene and the cousins rebuild the ship.
  - The credits are cards on black (12-07): the title, "Developed by" with the five team names, and "University of Central Florida, AI For Game Programming". The sixth team member is still pending, so isn't listed yet.
- **My calls (worth a look in play):**
  - **Skipping:** hold Space for half a second, which skips to the next choice or the end. A choice can't be skipped.
  - **The choice:** keys 1 and 2, or a click.
  - **The raft:** Cavendish escapes on the Wasteland's existing dock boat (`DockBoat`).
  - **The whale:** a new creature made in Blender. It is a deep sea-blue sky whale, about 42 m long, with a pale belly, glowing spots down its flanks, a barnacled head and huge pectoral fins it flies with. It breaches mouth-first through the raft, swallows it whole, and flies on up.
  - **The spare lines:** "Well... karma is a beach." / "He had it coming anyway, I guess."
  - **Execute:** the mining laser's beam, then a puff of ash and a small scorched heap where he stood.
  - **The timelapse:** three days and nights in 14 s. The scattered mech parts get hauled away, and the burnt ship swaps to the clean model.
  - **Goodbyes:** played as E on Eugene, then E on the ship (as asked), with the objective in the quest panel.
  - **The flight:**
    - The cockpit is a third-person shot of the mechanic aboard, because the ship model has no interior.
    - Space is a set 2.6 km above the island: stars, a planet sphere and the flying ship.
  - **The casino:** named **the Lucky Comet**, and shown on a nav-computer screen before the ship flies there.
  - **After the card:** "Thanks for playing - press any key" returns to the main menu.
  - **The tutorial opening:** it is now a drone cutscene (orbit of the wreck, Cavendish at the window, hauled out, two drag shots, black). The camp wake-up is unchanged. The old first-person version stays behind the `droneOpening` toggle on `TutorialStory`.
- **Open:**
  - The real credits.
  - Music for the scenes.
  - Whether the execute branch should change anything later (it doesn't now: both branches rebuild and fly home).

## Desert revamp, Act 2: the Speedway (11-23)

Lawson: "now that thats done im ready to move onto act 2 of the desert missions". Built from the approved chain in [the desert revamp](desert-revamp.md#act-2-the-speedway-cindermaw); its progress section lists what was built and checked.

- **Decisions (Lawson, 11-23):**
  - **The tyre change:** a W/A/S/D key per nut, a 1 s slip for a wrong key and a 40 s limit, graded out of ten.
  - **The car:** allowed on the track for the waves. Cindermaw's fight is on foot.
  - **Rewards:** scrap per report for Acts 1 and 2. The desert upgrades are deferred to their own task.
- **My calls:** Mo gives the Main Event straight after the tryout (no trek back to Cavendish between them), Mo stands at the start gate, the Pit Pass and the Track Champion card are key items, a tunnel was added in the berm's north gap for Cindermaw's entrance, and the wave make-up. All the desert scenery models were made readable, since the runtime NavMesh builder could not use them.

## Desert revamp: the fry-up and the two-stage tryout (11-28)

Lawson, after playing Acts 1 and 2: the cooking mini-game was "overly basic" and the tyre change "very forgiving", and the kart model "non sensical". Rebuilt from his reference video and photos; [the desert revamp](desert-revamp.md) has the details, what was built and what was checked.

- **Decisions (Lawson, 11-28):**
  - **Pan control:** the mouse tilts it, a flick tosses, right click lifts it off the heat.
  - **The dish:** an alien fry-up (four eggs flipped once each, plus bacon, sausages and salt when Cavendish calls).
  - **The kart:** built in first person from parts on the floor, in order.
  - **The wrench stage:** a star pattern, a torque meter and a tighter clock.
- **Models (Blender):** a new go-kart in parts; an engine laid out like a Honda GX200, with no badge or name; the impact wrench; and the fry-up. The old hover-kart is gone.

## Desert revamp: tryout lockout fix and a simpler fry-up (12-01)

Lawson, after another play-test: failing the tyre game left the player unable to look or use anything, and the fry-up had "too many different elements"; he wanted "color/shape variants of the food" showing each side's stage and the whole piece's, rather than meters. Details are in [the desert revamp](desert-revamp.md).

- **The lockout:** the tryout restored a cursor state it had saved after the controller had already freed the cursor. It no longer touches the cursor.
- **The fry-up:** cut to three eggs and two rashers, tilt, flick, add the bacon with 1, and serve with E. Sausages, salt, timed calls and lifting the pan are gone.
- **No meters:** each side shows its stage by colour (raw, done, burnt), and the whole piece changes shape (Raw, Half, Done, Burnt; Blender models).

## Desert revamp: no star pattern on the wheel nuts (12-02)

Lawson: "the star pattern requirement is inconsistent and hard to understand remove it and have the user do them in any order they chose". The Pit Crew Tryout's wheel nuts now go on in any order. The torque gauge, the W/A/S/D keys and the time limits are unchanged. See [the desert revamp](desert-revamp.md).

## Desert revamp: the armed go-kart and the circuit (12-02)

Lawson: the built kart becomes a vehicle with a laser turret (a rapid "machine gun" fire and a strong charge shot); the Main Event and Cindermaw are fought from it; the track becomes "a real circuit"; afterwards the damaged kart is sold by Eugene and, once bought, can be driven in the desert and on the later islands. This replaces the 11-23 decision that Cindermaw's fight is on foot. Details are in [the desert revamp](desert-revamp.md).

- **Decisions (Lawson, 12-02):** a chase camera with a mouse-aimed turret; the kart has its own armour, and a wreck resets the wave or fight while the kart is rebuilt; a pricey shop item that carries over to later islands; a real circuit.
- **Shared code touched:** `MiningLaser.EnergyMaterial` (a getter), `DesertFodder.SpeedMultiplier` (default 1) and `DesertMiniBoss.ResetFight`. The Mesa Pass site moved to the circuit's infield.

## Desert revamp: kart fixes after play-test (12-02)

Lawson: models clipped into the floor by the pit and the grandstand; Spark Ticks couldn't be shaken off the kart; the charge shot gave no visual cue; the guns didn't visibly follow the aim. Details are in [the desert revamp](desert-revamp.md).

- **Fixed:**
  - Level pads under the pit, grandstand and tunnel, with buttes kept clear of them.
  - In the kart, Space jolts clinging ticks off and every charge shot zaps them off (`SparkTick.ShakeOffAll`).
  - A glow on the muzzle grows while charging and flashes at full.
  - The turret turns fully, and bolts leave along the barrels.
- **Shared code touched:** `SparkTick.ShakeOffAll` (new), and the Spark Tick hint in `FodderStatusOverlay` now names the kart's controls.

## Desert revamp: kill count, track features and Cindermaw's entrance (12-05)

Lawson: a `]` cheat to Cavendish's camp at the start of Act 2; fix the finish line's clipping; enemies too far apart and too few, so make it a kill count with new kinds after so many kills, not waves; structural variety on the track; and when Cindermaw spawns, fire, lava over the track and a spawning cutscene. New models made in Blender through the MCP. Details are in [the desert revamp](desert-revamp.md).

- **Built:**
  - The Main Event is kill 80, in four tiers, with packs close ahead of the kart.
  - The track has a jump, a kicker, whoops, a tyre-wall chicane, three boost pads, an arch and a gantry.
  - Cindermaw has a letterboxed entrance. Lava spreads down the track, the fires catch and the sky goes red. Lava burns the kart, and it all cools when he's beaten.
- **The `]` cheat** (`cheat_act2`): during Act 1 it skips the act and leaves you at Cavendish's camp as Act 2 starts. Lawson confirmed "Cavendish" meant the camp.
- **Shared code touched:**
  - `BossEntrance` (Mudlands) now restores the camera and controller to how it found them, rather than always switching them back on, so it can play from inside the kart.
  - A new key binding, `cheat_act2`.

## Desert revamp: circuit fixes, infield paths and shield pickups (12-05)

Lawson, after playing the circuit: the tunnel looked like a random structure; paths through the centre wanted; lines in the road; boost pads clipping and not working; crowds making the kart sink or bounce; shield pickups that respawn. Details are in [the desert revamp](desert-revamp.md).

- **Built:**
  - The tunnel is set into a hill as Cindermaw's lair.
  - Two infield paths cross in an X, and count as track.
  - The skid marks are flat in the road.
  - Features sit on the highest ground under them.
  - Boost pads work both ways.
  - Small enemies pass through the kart (rams still hurt them), and its climb speed is capped.
  - Four respawning shield pickups (+140 armour, 20 s).
- **My calls (to confirm):** small enemies passing through the kart's body rather than pushing it; +140 armour and a 20 s respawn; four pickups.

## Desert revamp: Act 2's space rework (12-05)

Lawson: replace the lava with a proper fluid puddle; redesign the track with natural rock and sci-fi ruins and remove all go-kart theming; replace the kart with a light floating alien craft; replace Marshal Mo with a space character who fought Cindermaw, lost, and whose wrecked vehicle the player salvages and repairs; keep the minigames and the kill count. Lawson chose an alien bounty hunter and a timed, graded repair. Details are in [the desert revamp](desert-revamp.md).

- **Built:**
  - Vrenn, a lizard-like bounty hunter with his arm in a sling.
  - His Skimmer, a hover craft with four lift pods.
  - A new Salvage stage: eight parts thrown round the crash site, each on the scanner.
  - The circuit redesigned as the Causeway Ruins: a raised causeway, a sunken gully, rock and ruin features, and a ruined gate with glyph crystals.
  - A molten lava shader on domed puddles that crusts over when Cindermaw dies.
  - The tunnel as a stone portal.
- **Ambiguities, and my calls (to confirm):**
  - **Vrenn's look and name**, and that he's injured (sling) so the player has to do the work.
  - **Eight parts thrown 5–17 m** from the hull, salvage untimed.
  - **No Pit Pass:** the repair leads straight to the kill count.
  - **Hover height 0.75 m.**
  - **Code names kept:** the scripts and the `mos_gokart` save id keep their go-kart names; only the text shown to players changed.
  - **Reference pictures** were used as a mood only (light, two-hull, pod-lifted); the design is original.

## Desert revamp: the Causeway Ruins without a road (12-05)

Lawson: fix the z-fighting on the Skimmer and the floating pads and rocks; remove the "track" entirely and use normal environmental structures; make the Skimmer bigger; replace the oil and debris under the wreck with a proper fluid puddle; the techy ramps look weird. Details are in [the desert revamp](desert-revamp.md).

- **Built:** no road surface, parapets or path meshes (the ground is still flattened along the route, with a wandering edge); natural rock features (boost shelves with glowing cracks, a sandstone table, stone ripples, a tilted slab); features fitted to the ground slope and scenery dropped onto the ground; the Skimmer 1.4× bigger; the z-fighting fixed; a coolant pool on a new fluid shader under the wreck.
- **Ambiguities, and my calls (to confirm):**
  - **Skimmer scale 1.4×**, with its hover height and handling scaled to match.
  - **The route stays flattened** so it drives as before; only its edge and the surface dressing changed.
  - **Coolant is teal**, glowing faintly, so it reads as alien fluid and not oil.
  - **The blue salvage tarp is kept** because the salvage puts parts on it.
- **Lawson liked the lava and the oil/coolant puddle effects:** use `Signal Lost/Molten Lava` for lava and `Signal Lost/Fluid Puddle` for oil, coolant and other spills elsewhere. See [liquid effects](liquid-effects.md).

## Desert revamp: liquids, the lava flood and voxel smoke (12-05)

Lawson: put the newer oil effect on the scorpion and the new lava under the worm fight; cover Cindermaw's area in lava so there are more dangerous places than safe ones; make Cindermaw's smoke voxel-style and far larger. Details are in [the desert revamp](desert-revamp.md) and [liquid effects](liquid-effects.md).

- **Ambiguities, and my calls (to confirm):**
  - **"Oil effects on the scorpion"** taken as its spilled fuel pools and the oil pools in its arena. The glowing oil cracks on its body stay on the Flowing Oil shader, which lights them by phase.
  - **The flood** covers more than half of the track and its banks (56 % measured, most of it on the open track), with one weaving safe line about 7 m wide. On the jump, ripples, kicker, boosters, chicane and shield pickups the track stays dry, but their banks burn. More lava is easy to add if it still feels too safe.
  - **Smoke size:** three times the duel size in the kart fight, blocks 3–7 m.

## Optimisation pass: stutter, freezes and frame rate (12-05)

Lawson: after the desert merge the game stutters, freezes and has an uneven frame rate; optimise the whole game, especially the desert. Details are in [performance](performance.md).

- **Found:** the HUD rebuilt all its text every frame (about 550 KB of garbage a frame, so the garbage collector stalled the game every second or so), and nothing capped the frame rate. Smaller costs were whole-scene searches every frame (laser bolts, enemy signals, particle systems) and the Core Worm rebuilding its body while buried.
- **Result (CPU, batch mode):** the desert spawn went from a 2.7 ms median frame to 0.5 ms, and its garbage from 550 KB a frame to 0.1 KB. Cindermaw's fight with the full lava flood is 1.1 ms. The other stages are 0.5 to 1.4 ms.
- **Ambiguities, and my calls (to confirm):**
  - **VSync is on** for the PC quality level, so the frame rate follows the monitor (for example, 60 or 144). There is no in-game toggle or frame cap option yet.
  - **The GPU was not measured** (batch mode draws nothing). Shadows (4 cascades, soft, over 5,000 casters in the caves) are the likeliest GPU cost and were left as they are. If stutter remains on a real screen, profile there first.
  - **The sound director** looks for new particle systems and water surfaces less often after the first 6 seconds. A particle fire or water surface that appears later may take up to about 12 seconds to get its sound. Fire effects and menus are still found within 3 seconds.

## Voxel smoke everywhere (12-05)

Lawson: "update all smoke effects in the game to also be in the voxel style". Details are in [liquid effects](liquid-effects.md#voxel-smoke-everywhere-12-05).

- **Converted:** fire smoke (`FireEffect`, so every fire zone and burning enemy), burst smoke and explosions, the meadow campfire, electrical fire and wreck plume prefabs, the Jug Possum's smoke trail, Burnout's exhaust and the title screen's puffs.
- **Ambiguities, and my calls (to confirm):**
  - **Not smoke:** sand, dust, mist, steam and water spray stay soft.
  - **No orange under-faces:** ordinary smoke has no under-glow. Only Cindermaw's clouds over the lava keep it.
  - **Lighter greys:** dark smoke colours are lifted towards mid grey, because solid blocks read nearly black otherwise. The wreck plume is still the darkest smoke.
  - **Burnout's `smokeMaterial`** is no longer used. The field stays so the builder and prefab don't break.
  - **The title screen** puffs are flat squares, not 3D cubes.

## Propeller hat (12-06)

Lawson: "add a propeller hat item that lets the player, when it isnt on cooldown, fly into the air and traverse around with control over their height and direction". Flight is meant to last a set time, then glide the player down and go on cooldown. The hat should be visible and spin while in use. Every player has it for now; it will become an upgrade the player buys later. Details are in [propeller hat](propeller-hat.md).

- **Design document:** the hat isn't in it. Like the Moon Shoes, it's treated as gear at the lead's request.
- **Ambiguities, and my calls (to confirm):**
  - **Keys:** H takes off (rebindable). Space climbs and C sinks, which are the Jump and Crouch keys, as in cheat flight. Pressing H again in flight starts the glide early. There is no gamepad button yet.
  - **Direction** follows where the player faces, not where the camera pitches. Looking up doesn't climb. Shift flies 35% faster.
  - **Numbers** (Lawson's second pass, 12-06: 10 s of flight and a 40 s cooldown, less vertical control, a hard height limit): 10 s of flight, 40 s cooldown counted from landing, 7 m/s flying, 2.5 m/s climbing that takes about 0.6 s to get going (it was 5 m/s, almost at once), a 2 m lift-off and a 2.2 m/s glide sink.
  - **The height limit is 12 m above where that flight took off**, a hard ceiling the player is held under, reached after about 5 s of climbing. It is not a fixed world height, so the hat climbs the same amount from a cliff top as from a beach. The climb eases off over the last 1.5 m.
  - **The cooldown starts when the player lands**, not when the glide starts.
  - **Fall damage:** the game has none. The glide sinks at a steady speed anyway, so it would stay safe if fall damage is added.
  - **Interruptions:** a car, a cutscene, death or cheat mode ends the flight and starts the cooldown. A respawn or stage reset makes the hat ready again. Being stunned in the air doesn't end the flight, but the player hovers until the stun wears off.
  - **First person:** the hat is head-sized and sits on the head round the camera. Its cap only casts a shadow, so it never blocks the view; the propeller above it shows when looking up.
  - **The mechanic figures** (the pockets menu's Gear figure and the voyage cutscene body, the only places the player's body is seen) wear the propeller hat **whenever the player owns it**, not only in flight. It replaces the cap, or the bush hat and goggles on islands that have one; the two are never shown together. With the testing flag on, that means always.
  - **HUD icon:** a pixel-art drawing of the modelled hat, rendered from the Blender model in four frames whose propeller turns as the real one spins.
  - **Owned everywhere for testing:** the static flag `PropellerHat.OwnedForTesting` is on. The HUD panel shows in every scene with the shared player, the tutorial included.
  - **Purchase:** the hat isn't in the shop yet. Which shop sells it, its cost, and whether it has tiers are still open.

## Player body and the hat drag (12-06)

Lawson: a chin strap that holds the hat on; Blender animations of the player being dragged around by the hat, limp in flight; the whole player rendered in the world (until now only the arms were), with new animations; and the shadow showing him being dragged while flying. Also: "all modeling should be done in blender", and check the body against the gear-menu model. Details are in [player body](player-body.md).

- **Ambiguities, and my calls (to confirm):**
  - **The look** copies the gear-menu mechanic exactly. The Blender script uses the menu's own shapes and numbers, rather than a new design.
  - **First person** shows only the body's shadow. The camera is inside the head, and the existing first-person arms stay as they are. `PlayerBody.ThirdPerson` is the switch for a future third-person camera.
  - **The hat is always worn while owned**, in the world as in the menu (not only in flight). The old first-person hat on the camera is gone.
  - **Limp, dragged by the hat:** the body hangs from a pivot inside the hat. It dangles and sways when hovering, trails behind the hat when flying along, and turns to follow the direction of flight. On top of the clips it swings with speeding up and slowing down.
  - **Hidden when the controller is off** (cars, cutscenes, the voyage), as the first-person view is.
  - **Hands:** the body's hands are curled as on the menu figure and don't hold the player's tools. Tools still show only in first person.
  - **The menu and voyage figures** are still built in code. They look the same as the new model, but they don't use it yet.

### Third person while flying (12-06)

Lawson: "make the player go into a third person view mode while flying with the hat".

- **My calls (to confirm):**
  - **Placement:** 3.6 m behind and 0.5 m above the eyes. It orbits with the look direction, so looking down shows the body from above. It eases out and back in over 0.45 s.
  - **Third person for the whole flight, glide included.** It goes back to first person on landing. It snaps back at once if the controller is turned off (cars, cutscenes, the voyage).
  - **Aiming stays in the eyes.** Only the drawn view moves, so the interaction ray, the tools and the steering behave as in first person. The eye line runs parallel to the view's centre, 0.5 m below it, so anything aimed at the centre of the screen is a little off for near targets.
  - **Tools are hidden in flight**, and the arms go back to the body's own clips (limp under the hat).

### The body's arms replace the first-person hands (12-06)

Lawson: "i want to entirely get rid of the hands only view system and just use the rigged model to do things", with Blender clips for every arm action. See [player body](player-body.md#first-person-arms).

- **My calls (to confirm):**
  - **The clips copy the old hands.** Every pose was recorded from the old hand code (rest, the run swing, the laser hold, charge, jab, bash, slam, the smash, the laser carried at a sprint, the scanner, the fist guard and punches, the magnet pull, the swig and the chug) into `art/player-body/arm_poses.json`. Blender solves each arm to reach those poses, so the timing and shapes are the tuned ones.
  - **The arms stretch in first person.** The body's arms are short (0.44 m to the wrist), and the old hands reached up to 0.82 m from the shoulder. The first-person clips stretch the upper arm and forearm 1.9 times and shrink the glove to the old hands' size. Close up, the stretched sleeve looks thick, especially in the cross punch.
  - **The arms are moved to the camera.** In first person each arm is placed as if its eye point (the shoulder less `FirstPersonController.RightShoulder`) were the camera. So it ignores the body's bob and crouch under it, as the old hands did. Its shadow comes from where it is drawn, not from the body's shoulder.
  - **The tools follow the hand,** not the other way round. The laser's procedural sway and full-charge shake are gone; the hand pose comes from the clip.
  - **Gloves keep one fixed curl.** There are no finger bones; the knuckle dusters fit to hidden finger joints curled into a fist.
- **Ambiguity:** the old hands were tinted per island from `Outfits`. The body's arms take the outfit colours the same way, so the glove and sleeve colours may differ slightly from the old hands' fixed tan and orange on Crash Meadow.

#### Second pass (12-06)

Lawson tried going back to the old hands (the rework was reverted and backed up to `C:\Users\Lawson\signal-lost-backups\arms-rework-2026-12-06\`), then chose the rework after all, with two fixes: "the players arms look like they are disconnected if they look at their shadow", and running, the knuckles and running with the knuckles "need to look closer to the pre change counterparts".

- **My calls (to confirm):**
  - **The shadow comes from a copy of the arms.** In first person the drawn arms sit at the camera (0.25 m above where the clips were made for) and are stretched, so they no longer cast a shadow. A copy of the Arms mesh on its own arm bones stays on the body's shoulders and casts it. It reaches, at the body's own arm length, the way the drawn hands reach (`PlayerBody.shadowReach`, 1/1.9). In third person the copy is off and the real arms cast their shadow again.
  - **The forearm is held like the old sleeve.** For the rest, run, guard and fist clips, the forearm now runs straight back out of the glove along the old sleeve's line, as long as the old sleeve (0.64 m), and the upper arm stretches or shrinks to meet the shoulder off-screen. Before, a two-bone solve bent the wrist away from the sleeve. The laser, scanner and flask clips keep the two-bone solve.
  - **The run eases in and out** as the old hands did (4 per second in, 7 out, smoothstepped), blended over the rest or guard clip instead of switching clips in 0.08 s. Running with the laser uses the laser's own run ease.
  - **The guard breathes and pumps with the run.** The old 6 mm breathing bob is its own loop (`GuardR`, `GuardL`), and the guard swings about the shoulder with the run (`GuardRunR`, `GuardRunL`, made from the run clips' own swing).
  - **The pound and the finisher move both fists**, as the old hands did (`FistPoundL`, `FistFinisherL`, recorded from `PlayerFists.GetPose`).

### Desert boss rework (12-06)

Lawson asked for Pitchclaw and Briarwing to match the Cindermaw flood, with fights before each boss, busier arenas and neon looks, and for the fry-up to become an egg-only, longer, easier minigame with a soft egg. The goals and arenas are in [desert boss rework](desert-boss-rework.md).

- **Ambiguity, "lighting capabilities":** Lawson wrote "in all phases it makes use of it lighting capabilities". Before, Pitchclaw lit its oil only with the phase-2 spark scrape. I read it as both: lightning (neon arcs from its pincers and stinger) that lights its oil on fire, in every phase.
- **Ambiguity, "more sensitive" pan:** Lawson wants the pan "more sensitive so that the players main challenge is not losing the egg due to the pans high sensitivity". I read it as the pan being easier to control: smaller tilt per mouse movement, a lower maximum tilt and smoother motion, so the challenge is the cooking. Flipping needs a deliberate flick (or Space).
- **My calls (to confirm):**
  - **One egg.** "only cook the egg": the bacon is gone and so are the three small eggs; the pan holds one big wyvern egg (the nest eggs are Briarwing's). Score is out of 10 from how well each side is done.
  - **A readout after all.** The 12-01 call was no meters, only colours. Lawson now wants "the cooked level of the egg be more obvious", so there is a doneness bar per side on screen (raw, done band, burnt) with the stage named, on top of stronger colours.
  - **The egg is soft.** It is a jelly made of points held to its shape, firm when cooked and wobbly when raw, drawn by bending the egg model. It is held in the pan's real bowl shape, so it can only leave over the rim.
  - **Pre-boss fights** are wave gauntlets at each arena (three waves each), plus a wave for each leak sealed in Act 3. The boss is held back (circling or underground) until they are cleared.
  - **Lightning rods** in Pitchclaw's arena let the player turn its lightning back on it.

#### Corrections and checks (12-06, later the same day)

Two lines above were written before the build settled. They are corrected here rather than edited:

- **Flipping is Space or the left mouse button only.** There is no flick gesture. The pan's tilt is eased and capped (0.035° per pixel, 24° at most, 90° a second), so a fast mouse can't throw the egg out by accident.
- **The egg is not a point jelly.** Its physics is one thin rigid slab (0.12 kg). The softness is drawn: `EggJelly` bends the egg's meshes on springs driven by how its speed changes. The white sloshes behind the pan, the yolk sways, and a landing squashes it and sends a ripple out. It is loose raw and stiffens as it cooks. Keeping it in is done by the pan's colliders, rebuilt with no gaps: a disc floor, 24 sloped wall panels and 24 guards above the lip. The egg can only leave over the rim.
- **Checked (Unity 6000.6.2f1, batch, in a copy of the project):**
  - Compile: 0 errors.
  - `DesertDuelBossBuilder.BuildAll`: passes.
  - `tools/unity/BossRework1206Smoke.cs`:
    - Briarwing: held, it circles at 15 m and can't be hurt; released, it dives in and lands in 6.8 s. All 11 moves end in every phase with the boss grounded and its agent on.
    - Pitchclaw: all 18 moves end in every phase.
    - Conduit and Overcharge end at once in the bare test arena because they need the Storm Forge's oil and rods. They only run in the real arena.
  - `DesertDunesBuilder.InstallStory`: validates, including one Briar Garden (8 hedge and 8 bloom spots) and one Storm Forge (2 rods). `LightningRod` was moved to its own file so Unity can attach it.
  - `tools/unity/DesertAct2Smoke.cs`: passes through Act 2. Its fry-up checks:
    - The egg lands raw and soft.
    - Tilted to the limit both ways, it slides 9 cm and stays in.
    - It flips on a toss.
    - Perfect on both sides scores 10/10, and a burnt side shows the Burnt shape.
    - The Briarwing gauntlet is skipped by the test, then the boss dies.
- **Generated assets are not in the project yet.** The boss prefabs, materials, kit meshes, `DesertEnvironment.prefab` and `DesertDunes.unity` were built in a copy. To make them in the editor, run **Signal Lost > Desert Bosses > Build Briarwing, Cindermaw and Pitchclaw**, then **Install Desert Story**.
- **Not checked:** Act 3 in the real scene (Pitchclaw's gauntlet, the leak skirmishes, the Storm Forge with the boss: no smoke covers Act 3), how either fight feels with a player, the gauntlet waves' difficulty, the Storm Forge's rods and the Briar Garden's hedges under a real fight, and frame rate with all the neon trails and lights. These need a hand play-through.

## Developer menu (12-06)

Adam asked for a developer menu in Settings that the professor can use during playtests: a table of contents with each level, jumps to the very start of a level (arriving on the boat, with its cutscenes), the loadout and quest items a playthrough would have given, and a way to fast-forward a quest with its map changes. Details are in [developer menu](dev-menu.md).

Adam's answers before starting:

- **Loadout on a jump:** "shop-complete". Every upgrade from the islands already passed is given at its top tier, with their key items, two of each supply and a little scrap. The island you land on adds nothing. The Wasteland keeps its own full loadout.
- **Quest skips:** start at any quest; there is also a "Complete current quest" button.
- **Visibility:** always shown, as a labelled Developer tab, on the title screen and in the pause menu.
- **Cheats:** the existing ones go in the menu and come off the keyboard (End, the arrows, `]`), so players can't use them by accident.

My calls (to confirm):

- **Where a quest starts:** with its quest-giver ready to hand it over, so the briefing still plays. The previous quest's report pay comes with it, as in play. The Wasteland's "quests" are the final fight's phases and shields.
- **Jumping back** to an earlier island forgets the later islands' progress, including their trophies on the camp stands (the camp save), so the state matches a real playthrough. The old arrow skip kept it.
- **Fast-forwarding plays the quests** through the game's own code, rather than setting flags. A boss is brought down for real, so its defeat, drops and map changes run as usual. It runs at 2.5x speed behind a black screen and took 6-36 s per island in testing.
- **The tutorial's first upgrade,** when skipped, is Padded Overalls I, paid with the scrap the cousins would have dropped.
- **The caves' Crystal Disruptor,** when the Axolotl is skipped, is bought for you (the chamber needs it).
- **Next / Previous island** go to the island's start by boat (with the loadout). The old arrow skip landed you without the voyage or the loadout.
- **Sailing normally still loses the pockets.** Only the jumps fill them in; carrying them over is the save system's job.
- **Crash Meadow's "Set Sail"** has no stage after it, so completing it boards the boat to the caves instead.

## Ending, ship and opening (12-06)

### Ending rework (12-06)

Adam's ending fixes, built on the trophy pop-up branch. The scenes are described in [cutscenes](cutscenes.md#the-ending), and the new stand in [trophy stands](trophy-stands.md#the-finales-stand-12-06).

- **Execute:** Cavendish dodges the beam and escapes on the raft. The mechanic shoots after him until the laser overheats, and the whale eats him anyway, reusing the spare branch's whale. The spare branch is unchanged, except that he hands over his flag.
- **Away from the mech:** after "I yield", the mechanic marches Cavendish down toward the dock. The talk and the choice happen on open ground 13-28 m inland of the dock and at least 30 m from the wreck, chosen at runtime.
- **The timelapse:** 18 s for three days and nights, in six shifts. The crew walk between jobs round the hull instead of flying in straight lines. The jobs are the ship, the mech heap and the camp.
  - The mech's scattered parts are hauled into a heap beside the ship, and the heap shrinks every night.
  - Every piece of wreckage on the island is gone by the end.
  - The ship is repaired one part a day (wings and fin, then the dressing, then the hull) by swapping the burnt model's parts for the clean model's. The new repaired ship from Blender must keep the FBX part names `Hull Shell`, `Wings And Fin` and `Dressing` for this to keep working.
- **The camp:** the crabs reuse the desert camp prefab, put where the ruined camp's fire pit was (the ruined camp is hidden). It shows every saved trophy and one new, empty stand.
- **My calls (to confirm):**
  - **The Cavendish trophy is his white flag.** It is also what he leaves behind in both branches. Eugene hands it over after the timelapse.
  - **The flag gates the goodbyes.** Eugene's thanks only open once the flag is on its stand. That shows the new stand off and keeps the player from skipping it.
  - **The finale stand is added at runtime** (slot 13 since the Mudlands got slots 9-12 on 12-06; it was 10. 100° and 7 m from the fire), not built into a scene, because the Wasteland camp only exists in the ending.
- **Not changed here:** the repaired ship is still the existing clean model, and the take-off is still the old flight. Both are separate pieces of work.
- **Checked** (Unity 6000.6.2f1, batch Play mode in a copy of the project): `tools/unity/EndingSmoke.cs` passes both branches, with no errors. It checks the parley at 103 m from the mech, 91-92 wreck pieces cleared and 11 stands, then the stills. `FinaleTrophyBuilder` was run in that copy, and its prefab and materials are committed.
- **Not checked:** a hand play-through (timing, feel, how the timelapse reads at speed), and the dev menu's Wasteland "The ending" quest step against the new flag step (that is on another branch).

### Repaired ship and thrusters (12-06)

Adam asked for a fully repaired ship from Blender for the opening and the ending, with one ship, a full cockpit and a removable clutter layer. He also asked for blue sparking thrusters like the mining laser in place of the fire contrail. Details are in [repaired ship](repaired-ship.md).

- **Same hull stations as the wreck.** The repaired ship lines up with the burnt one, so the timelapse swaps them part by part.
- **Loaded at runtime from Resources**, like the sky whale. The shared wreck prefab and the scenes aren't rebuilt.
- **My calls (to confirm):**
  - **She stands level when the hull goes on.** The whole Hull, colliders included, turns upright on new landing legs instead of keeping the crash's nose-down roll.
  - **No clutter after the rebuild.** The crabs cleaned it out.
  - **The ending's "one for the road" is filmed from the dashcam**, a callback to the opening.
  - **"Like the mining laser" read as the laser's charge-coil cyan**, with coils glowing in the engine throats and arcs crackling round the plumes.
  - **Lift-off uses four belly ports**, so she can rise straight up before the mains take over.
- **Checked:** `ShipSmoke` and `EndingSmoke` (both branches) in batch Play mode, in a copy of the project. **Not checked:** a hand play-through, and frame rate.

### The take-off (12-06)

Adam asked for a take-off "like Subnautica's ending", and chose a close adaptation. The beats are in [cutscenes](cutscenes.md#the-ending), and the code is in `Finale/FinaleFlight.cs`, which replaces the old take-off, cruise and space fade.

- **Kept from Subnautica's launch:** the countdown, lift-off, the climb past a giant creature, punching through the clouds into black, a sunrise over the planet's curve, the warp, the white-out, and a joke bill after it.
- **Our own:** the crabs waving her off, the flight over their camp, the sky whale (the one that ate Cavendish), Cavendish's junk in orbit, arrival at the Lucky Comet, and the casino's bar tab in place of a bill.
- **My calls (to confirm):**
  - **The bill is a bar tab.** It lists his scotch, karaoke damages, and Cavendish's tab, which he co-signed.
  - **The Lucky Comet arrival stays** after the white-out, before the tab and credits.
  - **The planet** is a big code-built sphere with flat continents. They were round lumps, which stood up like hills seen from orbit.
- **Checked:** `EndingSmoke`, spare and execute, in batch Play mode in a copy of the project, with every beat and a still of each. **Not checked:** a hand play-through, timing and feel, and sound balance.

### The Prologue and the fall (12-06)

Adam asked for a new opening: the ship outside with "1 day ago..." (8 s), a 15 s dashcam of the mechanic eating burgers and drinking among bottles and old fast food, first person in the cockpit (the instruments, more bottles, a big scotch chugged, the planet getting closer, drunk vision, blackout), then the crash as the ship breaks apart and heats up, then the existing drag-out. He chose a new Prologue scene, with the Tutorial opening on the burning fall and impact. The beats are in [cutscenes](cutscenes.md#the-night-before-prologue).

- **New Game loads the Prologue,** which loads the Tutorial. Its scene is in the build list straight after the title screen (`Editor/PrologueBuilder.cs`, `CoreSceneSetup.SetBuildScenes`).
- **My calls (to confirm):**
  - **The lines,** the cab camera's frame, and the ship's dry voice.
  - **The planet is the island's,** blue and green. It comes to the ship rather than the ship flying to it.
  - **The fall comes in along the trench's line,** from over the sea, and the wings go first, then the pods and legs.
  - **The wreck isn't rebuilt.** The falling ship is a runtime copy of the repaired one, and the wreck and its fires are hidden until the impact.
  - **The fog is off for the long-lens shot** of the fall, and only for that shot.
- **On merging with the dev menu:** its first entry (`DevJump.IslandScene(0)`, the tutorial island) should start from the Prologue, or say it skips it.
- **Checked:** `PrologueSmoke` (played through, and skipped) and `TutorialStorySmoke`, in batch Play mode in a copy of the project. **Not checked:** a hand play-through, timing and feel, sound balance, and the main menu's New Game button by hand.

### Playtest fixes (12-06 night)

Adam's playtest feedback on the combined build. Branch `feature/playtest-fixes`, one commit per item. The plan is in the project memory, and the details are in the linked docs.

- **The repaired ship's wings are solid.** Every repaired part gets mesh colliders, swapped part by part with the burnt ones in the timelapse ([repaired ship](repaired-ship.md)).
- **Eating and drinking are animated on the rigged body.** The new clips CabIdle, CabBite and CabSwig ([player body](player-body.md#animations)) are played by `CutsceneMechanic` in the opening and ending cockpit. The bottle's neck is aimed at the mouth, and the dashcam (`ShipModels.CabCamera`) sits wider, higher and to the right of the seat.
- **The drag-out uses a limp rigged body.** The clip Dragged has the wrists overhead. Both hands are pinned to Cavendish's mouth, and the body lies out behind him, so there's no gap.
- **My calls (to confirm):** the player's own body is hidden in those shots, and the cutscene body copies the current outfit. In the drag-out the body is dragged by the wrists, not the shoulders.
- **Checked** (batch Play mode in a copy of the project): `PrologueSmoke`, `TutorialStorySmoke` (with stills) and `EndingSmoke` pass, with no script errors. Stills of the dashcam swig, the ending cockpit, the haul-out and the drag were reviewed. **Not checked:** a hand play-through, the motion between stills, and the editor's Game view.
- **The propeller hat is sold by Eugene** (Adam, 12-06): 5 scrap metal, in the Suit tab of every shop until bought. The description is "A propeller hat...?". The purchase is saved, so the hat replaces the cap for the rest of the run, cutscenes included. Nobody gets it free any more. Dev-menu jumps past the Tutorial include it. Details are in [propeller hat](propeller-hat.md#buying-it).
- **The planet is our islands, stylised** (Adam, 12-06): `tools/blender/planet.py` builds a low-poly ocean world with the five islands, islets, beaches, shallows, ice caps and a drifting cloud layer, in place of the sphere with flat discs. `EndingProps.Planet` loads it, and the old sphere is kept as a fallback. **My calls:** the planet has a soft glow of its own, so the opening, which sees its night side, still shows the islands. The atmosphere is a limb-only rim. The opening turns Crash Meadow toward the ship, and the ending puts the Wasteland behind and below. **Checked:** `PrologueSmoke` and `EndingSmoke` pass, and the planet stills were reviewed. **Not checked:** how it looks in motion, and the editor's Game view.
- **Every fire is voxel fire** (Adam, 12-06; all fire and explosions, lava excepted): small glowing cubes in high quantity, white-hot to red, like the voxel smoke. That covers `FireEffect` and its prefabs, fireballs and explosions, the Meadow's campfire and electrical fires, the Jug Possum's jug, and the falling ship's re-entry, which was a glowing sphere. **My calls:** the cubes glow on their own (a new Voxel Fire shader), so they read in the dark, and fire smoke now starts above the flame tips so its blocks don't hide the fire. Details and checks are in [fire effect](fire-effect.md#how-it-is-built).

### Playtest round 2 (12-06 late)

More of Adam's playtest feedback, on the same branch, one commit per item.

- **The last stand's wipe is a circle.** It is now a 32 m red circle round the mech, about half the island, in place of the 18 m strip. The fights are mostly melee, so the player has to run a long way out. Details are in [final boss](final-boss.md#playtest-round-2-12-06-late).
- **The propeller hat is sold in the desert only.** The first time that shop opens, Eugene points it out: "A propeller hat...?". A jump to the final boss arrives with it. It flies for 8 s and then has a 60 s cooldown. In first person the propeller is no longer seen when looking up ([propeller hat](propeller-hat.md#buying-it)).
- **The instruction windows have a camera of their own.** The wide slow-motion view behind them is now a separate `BriefingCamera`, not the player's drone camera. Before, a boss combo that ended a phase could leave that camera glitching.
- **The boss-combo hint boxes show only until the first combo.** The "BOSS COMBO READY" and "SELECTED" boxes stop once the player has started a boss combo in the run (`CampSave.ComboUsed`) ([melee & rage](melee-rage.md)).
- **The bar tab waits for a key.** The receipt at the end stays up until the player presses any key, with a faint "Press any key" under it, then the credits ([cutscenes](cutscenes.md)).
- **My calls (to confirm):** the circle is centred on the mech where it stands at the warning, not following it. "Per run" means until New Game, like the trophies. The briefing camera sits 22 m back and 13 m up, behind the player and looking toward what the window is about.
- **Checked** (batch Play mode in a copy of the project, the real camp save backed up and restored): `FinaleSmoke`, `HatShopSmoke` and `EndingSmoke` pass. FinaleSmoke's ending checks were out of date (the flag trophy step and the longer flight) and were brought up to date. **Not checked:** the combo hint boxes in a smoke test, a hand play-through, and how the circle and the briefing camera feel in play.

### Playtest round 3 (12-07)

Adam's third playtest, on `feature/playtest-round3`, one commit per item. Questions were asked first; the answers are in the items.

- **Cavendish by radio, everywhere.** R (rebindable) talks to him from anywhere, as E does in person; a HUD hint says when he has news. He never hands over anything physical, so every talk works by radio; the boat still needs a visit. This reverses Christian's earlier choice to keep the walk back to Cavendish as the Mudlands' loop ([Cavendish's radio](cavendish-radio.md)).
- **Trophies any time, before sailing.** In the caves, the desert and the Mudlands a job carries on once its trophy is picked up. The first return to camp with one prompts placing it, and the boat won't sail while one is still in the pockets. Ship parts are handed over in the next talk, radio included. The islands' closing talks still want the last trophy on the rack.
- **Scanner:** the arrow is back on top of the in-hand scanner (the bar is unchanged), and in the car a scanner panel shows at the bottom right with no beeps ([scanner](scanner-prototype.md)).
- **Propeller hat:** on sale in the tutorial's shop once the Chief Toad is beaten, still 5 scrap metal, with Eugene's pitch ([propeller hat](propeller-hat.md)).
- **Rage** builds from hits on any enemy, game-wide: every 2 hits is a stack. Kills give nothing extra, and hits hold off the drain ([melee & rage](melee-rage.md)).
- **Tutorial:** Pond Life is 12 frogs in three waves of four, from the open north-east bank, with the scrap scaled so the total stays the same ([tutorial](tutorial.md)).
- **Crystal Caves:**
  - The forge strikes on a left click (or the pad's A or right trigger), with on-screen cues.
  - The quests say to raise the scanner to find the mining spots and the red crystals.
  - The crystals sealing the mouth have no health bar and can't be broken until Cavendish has seen the knuckles ([Knuckle Down](caves-knuckle-quest.md)).
  - **The cave is cut to its top ledge** (about 13% of the old floor, a third of its width and length; it can't be smaller and hold the Axolotl's arena). An invisible wall runs round the ledge's edge, and every fight and task is on the ledge ([crystal caves flow](crystal-caves-flow.md#the-map)).
- **Mudlands:** the DMV quiz has no cheat sheet; it asks 5 random questions of the 12 and always passes. The Practical reads "Smash the barricades on the road past the DMV. Destroy the moonshine distillery past the barricades" ([Mudlands](mudlands.md)). Merged with main's quest-text fixes: main's drink key and directions, Adam's wording for the Practical. Later on 12-07 Christian chose "moonshine still" over "distillery" so the objective, toast and Cavendish's briefing use the same word; the objective now reads "Smash the barricades on the road past the DMV, then blow up the moonshine still behind them", and the briefing adds "past the DMV".
- **Not changed (to confirm with Adam):** the flask. The one picked up in the tutorial, the one the crab carries and the one the mechanic drinks from are all the same `AlcoholFlask` prefab.
- **My calls (to confirm):**
  - The radio hint sits at the right of the HUD.
  - The camp reminder triggers within 18 m of a stand, once per trophy per session.
  - The cave's fodder is cut to one Quartz Bat by the way in, and the route Chameleons to one. The fights fill most of the ledge, and the gaps around them were cut to fit.
- **Checked** (batch Play mode in a copy of the project, the save folder backed up and restored):
  - Pass: `CavendishRadioSmoke`, `CavesLedgeSmoke` (the wall holds on 15 bearings, on the tunnel's sides and against a 12 m-high flight), `CrystalCavesStorySmoke` (the whole caves story on the new ledge), `DesertAct2Smoke`, `ScannerArrowSmoke`, `HatShopSmoke`, `TutorialStorySmoke` and `FinaleSmoke`.
  - FinaleSmoke had been failing since the Croak Pulse started needing the Toad Gland. The final boss's test loadout now gives it.
  - `MudStorySmoke` gets past the DMV, the Practical, Kart Kong and Silt, then sticks at Lights Out. It does the same on main (the lamplighters; see the save-and-load notes below).
- **Not checked:** a hand play-through of any of it, and how the smaller cave feels to play.
### Playtest round 4 (12-07)

Adam's fourth playtest, on `feature/playtest-round4`, one commit per item. Questions were asked first; the answers are in the items. (His notes headed the Mudlands items "Wastelands"; the second "Wastelands" heading is the final level.)

- **Crystal Caves, the Axolotl:** its fight resets only if the player dies or leaves the ledge, not at twice its arena radius. The mini-bosses keep their arenas. The reset Adam hit came from the scanner: mid-hide it pointed at a quest marker outside the arena. A hiding Axolotl now outranks quest signals ([crystal caves flow](crystal-caves-flow.md)).
- **Mudlands:**
  - **Radio:** the reports said "Report to Cavendish at camp", and the Mudlands' Cavendish had no news signal. Every report now says to radio him, and a "Cavendish has news" pop-up shows on every island. `MudRadioPassSmoke` radios the welcome and all ten reports from 289 m away ([Cavendish's radio](cavendish-radio.md)).
  - **Jug possums:** perched ones sit on top of rocks. One moonshiner was 1.8 m inside a boulder.
  - **Boss health** matches the caves in quest order: Kong 880 (the Beetles), Silt 1630 (the Shard Mole), Granny Drowse 1850 (the Geode Bear). **My call:** Clutch keeps 1100 rather than dropping to the Axolotl's 960.
  - **Three Gongs:** the propeller hat won't fly within 55 m of the gongs while the job is on. A glowing yellow arrow hovers over the first stepping stone until gong I is rung.
  - **Knuckles II** for beating Clutch was already in (item card, saved). Checked, not changed.
- **Car, game-wide:** the ride lasts 24 s (10 s longer). Getting in raises health to 60% and never lowers it.
- **Respawning near bosses, game-wide:** dying in a boss fight brings the player back just outside its arena, and the boss resets to full ([boss respawn](boss-respawn.md)). The Axolotl's lair and the worm's exit no longer start their fight while the player is dead.
- **Final boss:** the first repair sends Witch-Bot alone (Burn-Bot went with Burnout). The second repair is unchanged ([final boss](final-boss.md)).
- **Credits:** at first, cards on black. After merging main, Lawson's scrolling credits roll is kept with Adam's rules: "Developed by" with Adam Disanti, Amanda Go, Christian Reyes, Lawson Gober and Nicole Langel (no roles), then "University of Central Florida / AI For Game Programming". The cast, tools and thanks follow, then "Thanks for playing". The sixth team member is still pending ([cutscenes](cutscenes.md)).
- **Trophies:** Lawson's automatic placing on the stands is the mechanic now. `TutorialStorySmoke` and `CrystalCavesStorySmoke` expect it.
- **Supplies on keys:** F eats a Mystery Snack before it sips, when you're hurt and have one. Snacks heal 50 (was 15). Hangover Pills get their own rebindable key, 4 by default. No animations ([upgrades](upgrades.md)).
- **Core Worm grab:** the camera cuts straight to the drone view. It used to glide up from the player's eye, already under the sand.
- **Checked** (batch Play mode in a copy of the project, the save folder backed up and restored): `MudRound4Smoke`, `MudRadioPassSmoke`, `AxolotlLedgeSmoke`, `PossumRockSmoke` and `SupplyKeysSmoke`, plus the regression runs listed in the PR.
- **Not checked:** a hand play-through of any of it.

#### Arenas that change, fire that spreads, a smoother Briarwing (12-06, evening)

Lawson's notes on the two reworked fights:
- The scorpion and the wyvern don't change their arenas the way Cindermaw's lava does.
- The scorpion barely uses fire, and burning oil should spread to the oil it touches.
- The purple lightning looks glitchy, and its ground wave makes no sense.
- The wyvern's attacks and wings look stiff. It should be a full model with smooth animation and locomotion.

**Pitchclaw (the Storm Forge):**
- **The sump floods with oil.** When the fight starts, the wells burst and a field of about 70 oil patches fans out from the tank over 7 s (`OilField`). It leaves three dry lanes so the player can cross.
- **Fire spreads.** A lit patch burns for 7 s and lights the patches touching it at 5.5 m a second, then leaves scorched ground. The wells refill it, faster each phase. Fuel pools lit by the boss's moves spread the same way into the oil.
- **The arena gets worse each phase:**
  - Phase 2: the tank bursts and a bolt sets the middle alight.
  - Phase 3: the derrick falls and its wellhead becomes a burning gusher.
  - Phase 4: a storm sky, fire waves running out through the oil, and stray lightning that strikes more often.
- **Fire in every phase:**
  - A new Napalm Mortar from phase 1.
  - The tail lash and sting leave fire from phase 2.
  - A stinger bolt lights its own spill.
  - The charge moves set the oil off when they release.
- **The lightning was redrawn (`StormFx`).** Bolts are a hot core inside a soft glow that flickers and re-strikes before fading, with branches on long ones. The ground wave is now a ring that runs along the ground with a short wall of arcs. It hurts only where it passes, and only a grounded player, so it can be jumped. The lance is a line of chained bolts along its marks, and the conduit lights up the oil it runs through.

**Briarwing (the Briar Garden):**
- **Bramble overruns the garden.** When it lands, a carpet of about 60 thorn patches grows out from it over 6 s (`BriarField`). The patches slow the player and can be burnt; fire creeps through them.
- **Phase 2:** the bramble blossoms. Burnt patches regrow and the buds burst into stinging spore clouds near the player.
- **Phase 3:** a thornstorm. Patches near the player flare for a moment, then spires burst up out of them.
- **A fuller model (`tools/blender/desert_wyvern.py`, about 9,900 triangles):**
  - The body, neck, tail, skull and limbs are smoother and shaded smooth. Thorns, plates and claws stay faceted.
  - New belly and throat plates, toes, a tongue, and a club on its own tail bone.
  - Each membrane is about 250 points per side. It is cambered between the fingers and weighted smoothly from the hand to the finger tips.
- **New bones, all old names kept:**
  - Tail6 (the club).
  - A toe joint per foot.
  - An outer joint in every wing finger (FingerNTip).
  - Wingtip sockets (FingerNEnd). The wing trails now hang on Finger3End.
- **Motion (`tools/blender/wyvern_motion.py`):** every clip is now one key per frame through a smooth curve that doesn't overshoot:
  - The neck and tail follow on springs, so the tail whips after the hips turn and the head settles after a lunge.
  - The forearm, hand and fingers trail the arm by a frame or two.
  - The outer finger joints bend against the air the wing moves through, so the membrane billows.
- **New locomotion:**
  - Walk: a lateral-sequence knuckle-walk.
  - Run: a gallop with a flexing back.
  - Idle: breathing, shifting its weight and looking about.
  - In all three the feet and wing-knuckles are planted (solved per frame). They hold within a millimetre at the boss's walk (3.4 m/s) and run (7.5 m/s) speeds.

**Ambiguities and my calls (to confirm):**
- "Substantially change the environment" is read as a takeover of the arena floor that grows worse each phase, as the lava does for Cindermaw, rather than new set pieces.
- "Full blown model" is read as a smoother, more detailed version of the same design, size and silhouette, so the hitboxes, moves and arena still fit. It is not a redesign.
- Smooth shading on Briarwing's skin breaks from the faceted look of the other bosses. Its thorns, plates and claws stay faceted.
- The knuckles are planted a little ahead of their rest place, and lower, while walking. The long forearm can't fold tight enough to reach the ground right under the shoulder.

#### Briarwing's wings in flight (12-06, late)

Lawson: the wings "glitch out a bit" on take-off, and in flight they "arnt correctly fully extended out and still somewhat folded".
- **The glitch:** where the take-off crouch met the first wingbeat, the forearm's key angles were written about 340 degrees apart (the same turn, another Euler branch). The motion pass curves each angle on its own, so the forearm spun nearly a full turn in about 4 frames. Hop, Plunge and Gust had the same problem. `wyvern_motion.densify` now takes each key as the angle set closest to the key before it. No wing joint turns more than about 35 degrees a frame now (it was up to 175).
- **Open wings:** the spread pose (`_SPREAD` in `tools/blender/desert_wyvern.py`) is fanned right out. The forearm runs almost straight out, the leading finger straight out, and the other two out and back. It used to be a narrow, swept-back arrow. The cruise flap folds to half (it was 0.8), only through the middle of the upstroke, and opens fully again before each downstroke. The hover keeps its deeper fold.
- **Call to confirm:** the wider fan stretches the membrane between the fingers by up to about half again. It reads as a full sail in the review renders.

## Gear keys, the car's HUD panel and gear in flight (12-06, Christian)
- **Gear keys:** 1 laser, 2 scanner, 3 fists (knuckles), game-wide. The mouse wheel cycles them: up goes 1 → 2 → 3 → 1, down goes back 3 → 2 → 1 (it was down-forward before). Q no longer raises the scanner. Changed in `InputSystem_Actions` (ToggleScanner `<Keyboard>/2`, EquipFists `<Keyboard>/3`) and the `KeyBindings` defaults, so a rebind in Settings still works; the gamepad is unchanged. The tutorial's "raise the scanner" line and quest text say 2 (the quest text reads the binding). Older docs that still say Q (caves, desert, chameleon) describe the old key.
- **The car's HUD looks like the propeller hat's:** the Drunk Driving pip (an IMGUI strip at the bottom left, in `MudHud`) is replaced by a `GameHud` panel built exactly like the hat's: a pixel-art icon of the island's car, "CAR hold [F]", a bar and a status line ("Ready to drive", "Chugging: here it comes", "Driving 9.4s", "Thrown clear!", "Recharging 12.3s", "Too drunk to drive: wait it off"). It stacks above the hat's panel (or takes its place when there is no hat), fades with the status bar, and the icon shakes during the chug and bounces while driving. The in-car panel (flask, car health, speed, controls) and the chug bar stay in `MudHud`.
- **The car icon** (`Mudlands/Driving/CarIcon.cs`): the car is code-built, so there is no Blender model to render. The icon is drawn at run time, once per style (muscle car, Dune Mule, Geode Crawler, Scrap Runner): the car is built inactive, its meshes are rasterised at 48 px by a small software rasteriser (no camera or scene lighting, so it looks the same on every island) with the hat icon's recipe: each part's own colour at one of three shades (0.68, 0.88, 1.08) and the dark outline (0.1, 0.09, 0.16). Viewed from the front left. `DrunkCar.WheelSpots` became internal for it.
- **Hat panel in menus (bug):** the hat's panel sat outside the status bar, so it stayed up in the pause menu. It (and the car's) now fades with the status bar.
- **Gear in flight:** in the hat's third-person view the arms went back to the body's dangle and the held tools were hidden, so using the gear showed nothing. Now an arm that is doing something plays its arm clip on the body (`PlayerBody.PoseArmsOnBody`): the clip is evaluated, then the arm reaches from the body's shoulder toward where the clip puts the hand, scaled by the shadow arm's reach (1/1.9), elbow out and down, hand and fingers as the clip has them; eased over 0.15 s. The laser or scanner sits in the body's right hand (`ThirdPersonTool`); `HatCamera` keeps that one drawn and holds it in the hand while it pulls the camera back to draw. The knuckles and the flask were already on the body's hands. While the hands are busy (not just holding the laser) the body faces the aim, 0.6 s after.
- **Seeing the hat when looking up:** fixed by Lawson's 0efeeda (the propeller is shadow-only in first person, like the rest of the head). Nothing more was needed.
- **My calls:** the title is "CAR"; "Recharging" for the car's cooldown, as on the hat; the body faces the aim only while the hands are busy, so the flight trail stays when just carrying the laser.
- **Follow-up (same evening):** the knuckles' hand section didn't match: `RageHud` laid its own dark-blue panel (blue title, its own pips and bar) over the status bar's hand section. Now `GameHud.UpdateHands` shows the fists in that section itself, in the laser's style: "GAUSS KNUCKLES II" (or "FISTS") with the other items' keys, the combo in the same pips, the pull's recharge on the same bar (the smash's below tier 2), the same status line. `RageHud` keeps the rage meter and the hit flash. `PlayerFists.SmashCooldown` added for the bar.
- **Switching items felt snappy:** the arm clips cross-faded in 0.08 s and the new item appeared in the hand at once. Now, when the right hand changes from one item to another (not from or to holstered), the new item comes up from below the view over 0.32 s (ease-out; starts 0.3 m down and tipped 28°), the left arm too when the fists are involved, and the arm clips cross-fade over 0.18 s meanwhile (`PlayerBody.TrackSwitch`; Inspector fields drawTime, switchFade, drawDrop, drawTilt).
- **Tutorial text check (same evening):** every in-game hint, item card, quest line and boss briefing that names a gear key reads it from `KeyBindings`, except two hard-coded spots now fixed: the Melee Arena's help line said "Q cycle to fists" (now the fists' bound key), and the arena's robot spawns were on 1-4, which clashed with the gear keys (now F1-F4). The tutorial's Cavendish line says "press 2" as fixed text (it's in a static dialogue list, so it won't follow a rebind). The knuckles card reads "[3] fists ([1] laser, [2] scanner, or the mouse wheel)".

## Polish pass (12-07, Lawson)

Lawson's list after Adam's fire, cutscene and final-boss merge.
- **Trophies go home by themselves:** picking up a boss trophy now sets it on the first free stand of its level at camp (`TrophyStand.AutoPlace`, `CampSave.FreeStand`), and the card says so. Cavendish's trophy quests that only needed the trophy at camp report over the radio (`DesertStory`/`CavesStory` `RadioReport`). The egg breakfast still needs you at camp, because he has to eat the eggs. The Mudlands and Tutorial stories (other people's) still report in person.
- **Three eggs, no pond:** the oasis and pond are gone from the dunes (the landform still makes its random draws, so the rest of the map is unchanged). The egg quest is three eggs; Doris stands by the Dry Wash nest.
- **Egg cooking:** all three eggs share the pan at once. The pan tilts further (44°), and its lip is a ring of colliders a flicked egg can clear. The mouse flick still tosses them. A dropped egg still goes to Cavendish, who eats it anyway, but it scores 0.35 of its cook. His pay scales with the total.
- **Arms at rest:** the Idle clip holds the arms 30° out (was 18°), forearms a little bent. The upper arms were sinking into the suit's sides.
- **Flying backwards:** a new HatBack clip (leaning back, legs trailing ahead). When the flight path is more than 120° from where the body faces (back under 95°), the body keeps facing forward and blends to HatBack instead of turning round.
- **Arcs that move:** `StormFx.Crackle` redraws a path with fresh jitter every 30 to 60 ms. Pitchclaw's bolts re-strike and flicker; Briarwing's hedge vines and its strafe telegraph crackle along the sand instead of standing still.
- **Briarwing's thrusters:** the ship plating on its wings is now a jet nacelle on each forearm's top face: intake fan, bronze bands, nozzle aft, lashed on with thornwood and fed by a neon vein. They are skinned rigid to the forearm, so they fold with the wing. Sockets `ThrusterNose`/`Thruster` give the plume's line. In Unity the plumes idle in flight. The outer one fires through a turn, both fire for the strafe pass and the lunge, and one flares to throw it sideways (a juke, about 6 m in 0.45 s, every 5 to 8 s while it circles). The payoff: it turns 1.35× faster and accelerates 1.3× harder in flight, the lunge reaches up to 11 m (was 9; range 15), and the strafe pass tops out at 30 m/s (was 26). The part it drops is still called "Wing panels": that is a story ship part.
- **Core Worm:** blisters on every odd segment's flanks and a dorsal blister every fourth segment. Bigger hit boxes. They count as crit spots up to half a metre under the sand line (was 0.2 m above), and glow brighter. Dorsal plates fill the bare segments.
- **Cavendish's beam:** three crackling additive layers (halo, body, core), drawn like the Core Worm's beam, in the mech's reactor green at its old width.
- **The Skimmer, Sparrow-style:**
  - **Hull:** a long, low dart with a needle nose (tip 1.6 m ahead of centre). Swept strakes run from the nose back to the side thrusters' intakes, and a dark spine runs down the nose.
  - **Prongs and side thrusters:** the long prongs (the "pencils") are gone. The two big stern lift pods are now the side thrusters: jet nacelles on the manifold's ends, graphite with bronze bands, steel intake lips round a fan, scorched bell nozzles with teal throats. They still float the stern.
  - **Bow pods:** the two bow pods sit under the nose on pylons.
  - **Repair mini-game:**
    - The tarp shows "side thruster" and "ion drive" (the tail one, to tell it from the side thrusters).
    - Vrenn's brief, heckles and refusals talk about thrusters hanging off the manifold ends.
    - The bolt stage's panel names the part being bolted ("BOW POD", "SIDE THRUSTER").
    - The order rules are unchanged: manifold before drive and thrusters, drive before saddle, yoke before bow pods.
  - **Socket change:** the left thruster's socket is the right one rolled 180° (not turned), so its intake faces forward; `KartSlot.roll`.

**Ambiguities and my calls (to confirm):**
- "Arms go into our sides when standing still" is read as the idle arms clipping into the suit. They are widened, not given a new idle.
- "Side thrusters" on the Skimmer is read as the long prongs (the pencil look) together with the stern pods. The thrusters replace both, so the parts count and the bolt stage stay four bolted parts.
- Briarwing's juke is only used while it circles over the gauntlet and in its turns. There is no new ground attack, because the existing moves were made faster and longer instead.
- Dropped eggs score 0.35 of their cook rather than nothing, because "have cavendish eat them even if you drop them".

**Checks (12-07):**
- `DesertAct2Smoke` now cooks all three eggs perfect before scoring, because the score is the average of the three. It also checks that one dropped egg costs points but still scores. Passed.
- `CorewormMotionSmoke` passed. A throwaway Briarwing thruster smoke also passed: both plumes lit, a 20.9 m/s juke, and both thrusters at full on the strafe.
- `FinaleSmoke` passed on a rerun.
  - One earlier run failed its "swallowed" camera check at 0.4 m. Its timing-sensitive height check reads 0.6 s after the grab.
  - A run with main's worm passed at 5.4 m, and the rerun with the new worm passed at 6.4 m.
  - That check may need more slack.
- Not play-tested by hand.

### Arena clean-up and Briarwing flight fix (12-07)

Lawson: "for the scorpion get rid of the random blue circles and for the wyvern the random stairs are weird and out of place and there is substantial z fighting with the rest of the rubble", and the wyvern "no longer flaps his wings and his health bar no longer appears".

- **Pitchclaw's sump.** The capacitors on the storm-forge pylons were teal spheres floating in the air. They are now dark iron drums standing at the foot of each pylon, and they glow only while charged.
  - The oil pools were mirroring the whole sky, so from eye height they read as pale blue discs.
  - The Fluid Puddle shader has a new **Sky Mirror** setting (`_Mirror`). It defaults to 1, so other puddles are unchanged. Crude oil sets it to 0.15.
- **Briarwing's roost.** The stepped cargo stack is removed; the skiff's deck is the high ground. The roost builder now keeps a record of the ground each prop covers, so the remaining props do not overlap:
  - The skiff's length, the stump and the skull are claimed first. Hull plates slide round their ring off anything they would hit, and are left out when there is no room. In the current layout plate 6 is left out.
  - Ribs and feathers try up to 12 random spots for free ground.
  - The edge boulders stay out of the stump.
- **Briarwing not flapping, and no boss bar.** `DuelBoss.Table` was read only in Start. A boss released by its gauntlet on the frame it was switched on engaged before Start ran. Its opening Roar then threw a NullReferenceException, the move coroutine died, and the boss hung in place with no bar.
  - The table is now loaded on first use.
  - The Page Up/Down skip switches the earlier boss on and waits one frame before it clears the gauntlet.
  - The skip places you 12 m from the boss, inside its 24 m arena, not 22 m.
- **Still open.** A boulder on the roost's outer ring touches the desert-wide "Roost Thorn Tree 3" by 1.5 m. That tree is part of the open-desert scatter, not the arena.
- **Briarwing circling with locked wings (12-07, second report).** Over its gauntlet it reached its circling height in about 3 s, then played Glide for the rest of the circle, so its wings stopped moving. It now glides for 2 to 3.5 s while sinking a little, then beats back up for about 2 s, and repeats. The batch smoke measured its wing travel in the air at 245° in 9 s, up from 128°.
- **Bramble, wing spread and thrusters (12-07, third report).** The bramble looked out of place: flat neon-green patches with glowing magenta buds that opened, in phase 2, into flattened discs that read as neon puddles.
  - The bramble is now dry desert brush. Each patch has a dark brown stain, near-flat thorny stems, pale prickles and one or two small dusty-red seed pods. The patches have no glow and no point lights. In phase 2 the pods swell upright. The slowing and the damage are unchanged.
  - The spire warning keeps its bright flash, because the flash is the telegraph.
  - The front half of each wing folded in flight. The spread pose now has a straight leading edge, and the upstroke fold is 0.3 (it was 0.5); the Hover fold is 0.45 (it was 0.8). Mean elbow bend: Flap 15°, Glide 10°, Hover 18°. The upstroke used to peak at 54°.
  - The wing thrusters are flattened into the wing plane: 0.42× as thick, 1.25× as wide, set lower on the wing, with their fins laid back.
- **Bramble ground (12-07, fourth report).** The patch under the bramble was one smooth lobed disc. It is now a slab of cracked rock: Voronoi plates, each raised 6 to 15 cm and tilted a little, with low sides, over a dark underlay that shows through the cracks. The patch footprint, its collider, the slowing and the damage are unchanged. The plates, stems, prickles and pods follow the lowest surface under them, so they lie on the sand and do not ride up over the hull plates or the skiff.
- **Bramble only on flat, open sand (12-07, fifth report).** The rock patches clipped into the roost's props. Before a patch is placed, the spot is now tested: the sand under it may rise no more than 0.3 m, nothing may lie on the sand inside it, and no collider other than the ground may stand within 2 m above it. A spot that fails is tried again with a smaller patch, down to 1.2 m, and then given up. All 60 patches still fit; placing them takes about 0.2 s when the arena loads.
- **Bramble stings (12-07, sixth report).** Standing in the bramble only slowed the player; only the phase 2 spore puffs and the phase 3 spires hurt. Standing on a growing patch while grounded now also does half the arena's sting damage (4 with the default 8) every 0.75 s, from phase 1 on. A batch smoke measured 16 health lost in 3 s standing on a patch.

## Propeller hat, speeder timer, Core Worm (12-07)

- **Propeller hat from the start.** The player has the hat from the start of the game; it is no longer sold. `CampSave.HasPropellerHat` is always true, and the `propeller_hat` upgrade is removed from the catalogue, so Eugene no longer points it out in the desert's shop. Old saves that list the upgrade still load, because unknown ids are skipped. `tools/unity/HatShopSmoke.cs` tests the old purchase and now fails by design.
- **Speeder assembly.** The build stage of the Skimmer repair allows 110 s (it was 90 s). The bolt stage is unchanged at 40 s. Vrenn's grading still runs from the 60 s perfect time to both limits added together, so a pass is now graded over 60 to 150 s.
- **Core Worm health.** 1300 (it was 825). The phase breaks stay at 75 %, 50 % and 25 %.
- **Lair floor edges.** The falling tiles are 5 m squares, kept by whether their centre is within 34 m, and the solid ring round them started at 35 m. That left notches at the edge with no floor (about 190 m² in all), and tile corners overlapped the ring. The solid floor is now every cell of the same 5 m grid that is not a tile, trimmed to the cavern's edge, with a rock face down wherever it borders a tile. A batch check that ray-casts a 0.5 m grid over the lair found 764 holes and 231 overlaps before, and none after.
- **Merged with main (12-07).** Main brought Adam's Cavendish radio (R talks to him from anywhere) and trophies that can be placed any time. This branch keeps trophies going on the rack by themselves when picked up, and the job reports now go through main's R radio instead of this branch's automatic radio popup. The Core Worm call home still comes over the radio by itself.

## Save and load for the whole game (12-07, Christian)
- **Choices (Christian):** loading puts you back **exactly where you were, mid-quest**, on every island; the **pockets go along on the boat** (gear, scrap, upgrades, supplies, key items); the old menu design stays (3 slots, autosaves, Save Game in the pause menu outside combat, Continue / Load Game on the title screen). Details: [save and load](save-load.md).
- **Built on the 10-27 branch** (`partial` classes and one-line hooks, so teammates' scripts barely change), merged up to main and widened to the Crystal Caves, the Mudlands, the Desert Dunes and the Wasteland.
- **My calls:** stretches that can't be stopped halfway can't be saved (a fight, a boss entrance, the timed Practical and Skimmer repair, flying the Skimmer, the Core Worm's lair, the final fight and the ending); an autosave due then waits until it's over. A ship part dropped but never picked up comes back in the pockets (its boss can't drop it again); trophies and scrap lying about come back where they lay. Health is topped up after a crossing; drinks wear off on the way. Fodder isn't remembered (it wanders back, as it does anyway), except the Mudlands' crowds: their beaten creatures stay beaten, so a lantern's lamplighters don't come back after a load. Saves are version 2; the old tutorial-only branch's saves aren't kept.
- **Checked:** runtime and editor scripts compile against the real Unity 6000.6.2f1 DLLs. A self-test (Signal Lost > Debug > Save Load Self-Test) saves and loads at every quest on every island and checks the game comes back the same. The developer menu's fast-forward can't get past Lights Out while the lamplighters stand (12-06 crowds); the self-test beats them first.

## The dam needs the Spirit Road (12-07, Christian)
- **Ask:** "I want the player to have to take the spirit road to break the dam with the car", then option 3 (spirit charge) and "also remove the dam barrels".
- **Built:** driving the car 25 m along the risen Spirit Road charges it (`DrunkCar.SpiritCharged`: a `magic_charge` chime, spirit-green sparks from the wheels) for 4 s after it leaves the slabs. Its crash blast carries the charge (`CarBlast.Explode(..., spirit)`), and the mud dam's new `Destructible.Toughness.SpiritCar` only lets that through; anything else wobbles it with a spirit-green spark burst, no text. The four Dam Barrels are no longer built. Cavendish's dam briefing, reminder and tracker say to drive the whole road into the dam ([Mudlands](mudlands.md)).
- **Why charge, not a speed gate:** it follows the road itself, so no other run-up or a car called next to the dam can get round it, and the glow tells the player why. With Cavendish's radio, players take the job at the gongs, so the tracker says to start from the bog road end.
- **Needs Build Mudlands Level** (Ctrl+Shift+Alt+F8): the saved scene still has the barrels and the old BlastOnly dam until it is rebuilt.
- **Checked:** runtime and editor scripts compile against the real Unity 6000.6.2f1 DLLs (0 errors). Not play-tested yet.

## Hat shop smoke removed (12-07, Lawson)
- **Removed:** `tools/unity/HatShopSmoke.cs` is deleted: it tested buying the hat, which is no longer sold.

## Rage, Eugene's ending look, Cavendish after the worm (12-07, Lawson)
- **Ask:** "only build rage from melee stuff. After the final boss Eugene is missing his shell and he has the flask on his back when he shouldn't any more. After you beat the boss in the desert have cavendish no longer be at the camp."
- **Rage:** only melee hits build it: punches, pounds and smashes and the boss combo (`RageMeter.As`), and the knuckles' chain lightning and overcharge bursts (new `RageMeter.KnuckleEffect` scope; they land after the punch, and get no life steal). The laser, bolts, the car and everything else give none. Rage still boosts every hit the player deals ([melee and rage](melee-rage.md)).
- **Eugene in the ending:** cutscene copies (`CutsceneActor.Puppet`) have their scripts stripped before they wake, and the crab's shell is only mounted in `HermitCrabRig.Awake`, so the ending's Eugene and cousins had no shells. `HermitCrabRig.MountShellForPuppet` now puts the shell on first. Eugene's tutorial flask is hidden by `MerchantCrab.Start`, which a copy never runs; `MerchantCrab.DropCarriedFlaskForPuppet` now hides it for the ending's copies and the fight's call-in (`AllyCrab`).
- **Cavendish after the Core Worm:** from the worm's defeat he is gone from camp: unseen and with nothing to walk up to, but still on the radio (R). Once the player is out of the lair with the fang on its stand, his wrap-up comes over the radio by itself ("I've popped off ahead, so don't wait up for me at camp"; he now asks the player to hang on to the Engine Core). After it, his object is switched off, so he isn't at camp, isn't on the radio and doesn't board the boat. Loading a save at those steps does the same.
- **Checked** (batch Play mode in a copy of the project): a new copy-only smoke (rage from plain hits 0, punches and chain lightning a stack each; Eugene's and a cousin's puppets wear shells and Eugene has no flask; Cavendish unseen but on the radio after the worm, the wrap-up popup by itself, gone after it) passes, and `FinaleSmoke` passes. `tools/unity/MeleeSmoke.cs` no longer compiles (it uses `FirstPersonHands`, which is gone), so it wasn't run. **Not checked:** a hand play-through of the desert ending and the finale.

## Desert camp stands on the sand, and the credits (12-07, Lawson)
- **Ask:** "some of the trophy stands are underground in the desert. add the credits at the end."
- **Stands:** the desert camp prefab builds every stand on its flat floor, but the dune rises south of the fire, so the caves' and Mudlands' stands were up to 0.56 m under the sand. `DesertDunesBuilder.InstallCamp` now stands each trophy stand on the highest ground under its base (overrides on the camp in the scene). **Signal Lost > Desert > Settle Camp Trophy Stands** does just that for the saved scene, and has been run on it. Re-run it after anything that rebuilds the camp prefab's stand groups (such as the stage-order linker adding a set).
- **Credits:** the "[insert credits]" card is replaced by a roll up over black: the team and their documented roles from [team](team.md) (the sixth member is still pending, so isn't listed), the cast, the tools, and the asset notes from [assets](assets.md). Any key skips to the end; then "Thanks for playing", and any key goes back to the title screen. `EndingSmoke` and `FinaleSmoke` check the roll and the thanks card.
- **Open:** add the sixth member, and anyone else the team wants thanked, to `CreditLines` in `FinaleFlight.cs` once confirmed.

## Egg cooking, smoke over the ruins, player-push errors (12-07, Lawson)
- **Ask:** "make the egg cooking quicker. add smoke over the cindermaw area as the dialogue says there's smoke when there isnt any", with a screenshot of the Console full of "CharacterController.Move called on inactive controller".
- **Eggs:** a side now sets in about 10 s (`FoodItem.Rate` 0.1; it was 20 s since 12-06 and 7 s before that). The perfect and browning windows shrink with it, to about 3.5 s each; the pan still serves itself at 150 s. Table in [desert revamp](desert-revamp.md).
- **Smoke:** a new `SmokeColumn` effect (tall dark voxel smoke, about 75 m, leaning with the wind) rises out of Cindermaw's hill above the tunnel mouth, from Cavendish's Briarwing report ("did you see the smoke out east?") through the ruins, the tryout and the fight, and stops once Cindermaw is beaten. It is made at runtime by `DesertStory`, so no scene change.
- **Console errors:** wind, mud, slows, grabs and shoves moved the player's CharacterController while it was switched off (the player turns it off while held by a boss and in cheat flight). Those pushes now go through `MoveIfActive` (`Scripts/Player/BodyMoves.cs`), which skips a switched-off body.

## Every shop stocks every unbought upgrade; Moon Shoes for sale (12-07, Lawson)
- **Ask:** "i noticed in the desert the moon boots were not available in the shop. ensure that all items until they have been purchased remain in the shop at all locations. And ensure that when purchased the player acquires them and they remain for the rest of the game."
- **Found:** the Moon Shoes were never sold. Only the final boss level and the melee arena gave them. Separately, each shop listed only its own island's upgrades, so an unbought tutorial upgrade vanished from the shelves on the next island.
- **Shops:** `MerchantMenuUi` now lists every upgrade not yet owned in every shop (still one tier at a time, and still behind key items). The Mudlands' own gates (trophy rewards, restocks) still apply there. This replaces the earlier choices to keep the Croak Pulse to the tutorial and desert, and the Crystal Disruptor to the caves.
- **Moon Shoes:** a three-tier `moon_shoes` line in the Player tab, sold in every shop. Once bought, `KnuckleUnlock` puts the best pair owned on the player on every stage. The tier numbers are unchanged. Prices are placeholders, like the rest of the catalog.
- **Kept:** purchases already lived in the pockets, which are carried to every later stage and saved. The smoke now checks that the Moon Shoes come back with carried pockets.
- **Open:** the shoes have no shop icon or part on the pockets figure yet. The Mudlands' upgrades are sold on islands before the Mudlands too, so the lead may want story gates there.

## Moon Shoes model and icon (12-07, Lawson)
- **Ask:** "add an icon and model for the shoes", and "ensure none of the parts of the boots clip it should be a clean finished model before you conclude".
- **Model:** `MeleeGearModels.MoonShoe` was rebuilt as a puffy moon boot. Every part is a closed shell that only meets its neighbours. The shoe is sized round the pockets figure's leg, so the leg goes into the opening without poking through, and a pair 0.27 m apart don't touch. It was checked in batch renders from the front, back, side, above and below, on its own and on the figure.
- **Icon and figure:** `Editor/MeleeGearIcons.cs` saves one right shoe as the `moon_shoes` model and renders the shop icon from a staggered pair. It runs as part of **Build Upgrade Assets**. In the pockets, `GearFigure` puts one shoe on each leg (the left one mirrored) and hides the figure's plain boots.
- **Note:** icons rendered in batch mode need synchronous shader compilation and a warm-up render. Without them, every part of the icon comes out one colour.
- **Open (resolved):** this closes the earlier note that the shoes had no icon or figure part.
