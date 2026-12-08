# Final boss: Cavendish and the Safekeeper

The final level: the crash-site island laid waste, and Cavendish piloting a mech built from the ship parts the player handed him "for safe keeping". Planned with Adam on 11-06 and 11-09; this is the plan and the first playable slice.

"The Safekeeper" is a working name for the mech.

## The plan

### Story

- **The betrayal.** Every time the player rested at camp between islands, Cavendish slipped away at night to build the mech out of the parts he was "keeping safe".
- **Why.** He wants the ship for himself: he has been stranded far longer than the mechanic.
- **Eugene.** Eugene saw none of it coming and can't believe his friend did this.
- **After the win.** The player rebuilds the ship and flies off to the space casino.

### Level flow

1. **Arrival** (cutscene): the boat lands on the crash-site island, now a wasteland.
2. **The approach** (5-10 minutes): enemies from all the earlier islands, and storytelling along the way.
3. **The reveal** (cutscene): the mech rises.
4. **The fight:** three phases.
5. **The escape:**
   - the mech goes critical with Cavendish stuck inside;
   - the player grabs the Reactor Core and runs to the ship under a timer while Eugene's crew hauls in the other parts;
   - the ship launches as the island explodes.

All cutscenes are in-engine and skippable.

### The mech

- **Look:** since 12-05, a Pacific Rim / Decepticon war machine about 20.5 m tall, modelled in Blender. Cavendish is visible in a glass canopy in its head (see [the boss overhaul](#the-boss-overhaul-12-05)).
- **Weapons:** each island's main part is one weapon.
- **Armour:** the mini-boss parts are bolted on as armour and trim, so players recognise what they handed over.
- **Weak spot:** the Reactor Core is its heart.

### The fight

- **Shape:** raid style, three phases, each harder than the last. At most 15 minutes for a new player.
- **Shields:** at 66% and at 33% a shield goes up and the mech is immune until the player finishes a task.
- **Tasks:** each phase has a new one.

| Phase | Weapons (main parts) | Task to break the shield |
| --- | --- | --- |
| 1 (100-66%) | **Cooling System:** freezing sweep, ice that slows. **Engine Core:** thruster charge, fire trail. | **Find the conduits:** the scanner finds three hidden power conduits; break them while adds harass you. |
| 2 (66-33%) | **Navigation Computer:** homing missiles and a target mark you clear by breaking line of sight. | **Vent the reactor:** carry coolant cells to vent sockets (slower, can't shoot while carrying, the mech focuses you). |
| 3 (33-0%) | **Flight Control Module:** jump-jets and aerial slams. **Landing Gear** too (Mudlands). Everything faster. | **Ground the mech:** hold the launch clamps one at a time while dodging; then the Reactor Core opens for the final damage window. |

Rules for the fight:

- **Dying** restarts the current phase, not the fight.
- **The flask** works as it does everywhere else.
- **Drunk Driving:** the car rams the mech for big damage, but never stuns it, so it can't skip mechanics.
- **Eugene's crew** (one rebindable key, G by default):
  - Eugene and three cousins fight beside you for 15 s, then a 60 s cooldown;
  - they draw some of the mech's attacks, chip it during damage windows and clear adds during tasks;
  - they can't be hurt.

### Stage order

The finale is last in the stage-skip testing tool. Since 11-22 the islands before it are sailed Crash Meadow, the Mudlands, the Desert Dunes, the Crystal Caves (the Fog Forest isn't built). The caves' boat has no destination yet, so the finale is reached with the stage skip. Drunk Driving here is dressed as the Scrap Runner.

## What's built (first slice, 11-09)

The scene is `Scenes/Large Areas/Wasteland.unity`. Build it with **Signal Lost > Finale > Build Wasteland Arena**. It replaces the scene, so make edits in `Editor/FinaleBuilder.cs`.

- **The island:**
  - The tutorial island's shape, laid waste, so players recognise it.
  - Ash and cracked earth, dead trees and stumps (the Mudlands models), wreckage everywhere, and smoke columns on the horizon.
  - A dusty low sun.
  - The old camp knocked flat: the tent down, the fire cold, the stands toppled.
  - An arrival dock where the tutorial's departure dock was.
  - The arena is levelled ground south of the wreck, about 80 m across. It has boulder and hull-chunk cover, and seven scrap heaps for the conduits.
- **The mech** (`Scripts/Finale/MechModel.cs`, `CavendishMech.cs`):
  - Built in code like the Mudlands bosses, with the parts as described above. Replaced on 12-05 by the Blender model ([the boss overhaul](#the-boss-overhaul-12-05)).
  - The little capybara ears on the helmet are a nod to the pilot.
  - Phase 1's weapons work:
    - **Freezing sweep:** a blue wedge on the ground, then a beam that sweeps across it, leaving ice that slows you. Cover blocks it.
    - **Thruster charge:** a red strip on the ground, then a dash that leaves burning ground.
    - **Stomp:** if you stand under it.
  - The glowing Reactor Core on the chest takes ×1.5 damage.
- **The fight** (`FinaleEncounter.cs`):
  - Walking into the arena plays the intro dialogue (subtitles only for now), and the mech stands up.
  - At 66% the shield goes up. Three conduits come alive and show on the scanner, and adds come in. Break all three and the mech staggers, then phase 2 starts.
  - Dying puts the mech back to the start of the current phase.
- **Eugene's crew** (`CrewCallIn.cs`, `AllyCrab.cs`): G calls in Eugene and the whole gang of ten cousins (since the difficulty pass below).
- **HUD** (`FinaleHud.cs`):
  - a boss bar with phase notches and a teal "SHIELDED" cover with the conduit count;
  - the crew widget (ready, in the fight, or cooling down).
- **Playtest loadout** (`FinaleLoadout.cs`):
  - every upgrade that exists, at its top tier (the tutorial's and the Mudlands');
  - since 11-10, the melee update (`MeleeLoadout`): fists on Q, Gaussian Brass Knuckles III and Moon Shoes III, and rage. Rage from killing the horde boosts damage on the mech and the robots. Melee is on only here and in the melee arena; see [melee](melee-rage.md);
  - the Learner's Permit, so Drunk Driving works;
  - two of each supply, and spare scrap.
  - Remove it once saves carry between scenes.
- **Shared code touched (small):**
  - a Finale stage, last in `StageSkip`;
  - the `call_crew` key binding;
  - `PlayerSlowReceiver.ExtraSlow`, so the ice can slow you like Sludge's oil;
  - the scene added to the build list.

## Difficulty pass (11-09, after Adam's first playtest)

Adam found the first slice far too easy: he never dropped below half health. He asked for a **very hard** fight (a new player should expect five or more deaths). The conduit tasks stay as placeholders for now.

- **The mech hits harder, over bigger areas, and moves faster.**

  | | Before | Now |
  | --- | --- | --- |
  | Walk speed | 3.4 | 6.5 |
  | Gap between attacks | 1.8 s | 0.9 s |
  | Health | 4500 | 6000 |
  | Freezing sweep, per tick (about 70 a second) | 7 | 11 |
  | Freezing sweep wedge | 26 m, 40° | 32 m, 55° |
  | Thruster charge | 26 damage, 6 m wide | 40 damage, 9 m wide |
  | Stomp | 22 damage, 8 m | 38 damage, 11.5 m |
  | Fire trail | 7 s | 22 s |

- **New attacks.** Each phase adds some, and it never uses the same attack twice in a row.

  | Attack | Phase | What it does |
  | --- | --- | --- |
  | **Thruster lunge** | 1+ | The back engines launch it at you. A 10 m ring marks the landing; it follows you for most of the wind-up, then locks. The landing does 45 and leaves a ring of fire. |
  | **Rocket barrage** | 1+ | The shoulder pods rain two volleys of seven missiles into warning circles round you: 26 each, and each leaves a burning crater. |
  | **Coolant tidal wave** | 2+ | It slams the cannon down and a freezing wall races across the whole arena. Jump it, or take 32. Phase 3 sends two. |
  | **Scrap magnet** | 2+ | The reactor drags you in at 5.6 m/s for 2.4 s. Walking (4 m/s) loses; sprinting (7 m/s) escapes. Anyone still close gets a 42-damage double-fist slam. |
  | **Napalm flyover** | 3 | It jets up and strafes a line through you, carpeting it with fire that burns for 18 s, so the safe ground keeps shrinking. |

- **The horde.** Cavendish's robot versions of the creatures pour in for the whole fight: Robo-Crabs, Spark Ticks, Mortar Frogs, Hubcap Armadillos and Mudpuppies.
  - **Melee pass (11-10):** the mix is weighted to the ones that rush you (crabs 3, armadillos 2, ticks 2, Mudpuppy 1, frog 1), and they spawn 12–22 m out instead of 18–28 m. Brawling through them with the knuckles builds rage, which boosts damage on the mech and the robots ([melee](melee-rage.md)).
  - **Robot finishers (11-10):** below a quarter of their health, the repair robots glow and can be finished with V for 3 rage. The mech can't be.
  - At the start: one every 5.5 s, at most 6 alive.
  - It grows each minute and each phase, and jumps while the shield is up, up to 26 alive and one every second.
  - When Cavendish goes down, they all power off.
- **Robot mini-bosses** (`FinaleRobots.cs`). When the shield goes up, three of Cavendish's robot copies of earlier bosses come in:

  | Shield | Robot mini-bosses |
  | --- | --- |
  | 66% | **Robo-Toad**, **Mecha-Buzzard**, **Burn-Bot** |
  | 33% | **Mecha-Worm**, **Witch-Bot**, **Silt-Bot** |

  - Each is the real boss (its own script, moves and attacks) in a robot skin, at 70% of its health.
  - They don't drop ship parts or key items, and they keep fighting after the shield breaks.
  - The finale HUD lists them under the boss bar instead of their own bars.
- **Robot skins** (`Robotify.cs`):
  - every colour becomes metal of the same lightness (gunmetal to the mech's off-white), keeping a hint of the original hue;
  - glowing parts turn Cavendish's teal (orange for Burn-Bot and the Mecha-Worm);
  - an antenna with a blinking light, a glowing visor and rivets are bolted on.
- **The whole crew.** G now brings Eugene and all ten Bucket Brothers. With eleven crabs, each pinch on the mech is smaller (about 5% of its health per call); they shred the horde.

## Repair stages (11-10, Adam's second playtest)

The difficulty pass went too far, so the shield phases became **repair stages**:

- **What happens.** At 66% and at 33% the mech kneels, hunched over, to repair itself:
  - it can't be hurt and doesn't move;
  - its arms work at its chest in a shower of welding sparks;
  - its only attack is a light rocket volley (five missiles round you) about every 10 s.
- **What ends it.** The next phase starts once **both robots are beaten and the conduits are broken**. The HUD bar reads "REPAIRING: ROBOTS x / 2  CONDUITS x / 3".
- **The robots** (Witch-Bot alone at the first repair since 12-07, as Burnout is no longer in the game; two at the second):

  | Repair | Robots |
  | --- | --- |
  | First (66%) | **Witch-Bot** |
  | Second (33%) | **Mecha-Worm** and **Mecha-Buzzard** |

  - They have half the original boss's health, and their hits on the player do 70% (any hit from a robot, its fire or its projectiles).
  - This uses a small shared hook, `Health.DamageModifier`.
  - Robo-Toad and Silt-Bot still exist in code but aren't in the line-up.
- **The horde** keeps spawning as before.
- **Fix:** the phase now advances the moment the repair ends, not after the mech's stagger. A hit during the stagger used to raise the same shield again, re-spawning the robots and stalling the fight. This was most likely the "phase 2 didn't start" flake.

### Placeholders (not built yet)

| Placeholder | Stand-in now |
| --- | --- |
| The Navigation Computer and Flight Control Module weapons from the plan | The new attacks above stand in, by phase |
| Phase 2 task (coolant cells) | A second set of four conduits |
| Phase 3 task (launch clamps) | Phase 3 just fights to zero |
| Meltdown, escape run | Not built. The ending cutscene replaces them (see below) |
| Cutscenes | Intro and ending built (12-06, see below). The approach is not built: the player starts at the arena edge. |
| Each island's own enemies in the horde | Robot versions of the creatures built so far |
| Island outfits for the wasteland | None (no `StageTheme` yet) |

## Try it

1. Open `Scenes/Large Areas/Wasteland.unity` and press Play, or right-arrow to it from the Desert Dunes (testing tool).
2. **Loadout:** health reads 130 / 130, and the pockets show every upgrade installed.
3. **Intro:** walk north into the arena. Cavendish and Eugene talk, and the mech stands up by the wreck.
4. **Weapons** (since 12-05; it rests a few seconds after each):
   - **Chest laser:** the chest doors open and a green wedge appears, then a thick beam from the reactor sweeps across it, scorching the ground. Hide behind a boulder and you take nothing.
   - **Rocket barrage:** the shoulder-pod hatches flip open, missiles streak up, and red circles appear round you, then a second cluster where you ran (a third in phase 3).
   - **Thruster charge:** a red strip appears, then the mech dashes along it on its thrusters and leaves fire behind.
   - **Stomp:** stand under the mech and it stamps, sending a dust ring out.
   - **From phase 2:** the coolant tidal wave (it raises the gauntlet, then punches the ground; jump the blue wall as it reaches you) and the scrap magnet (sprint away from the mech, or get slammed).
   - Robot creatures keep coming the whole time, more of them as the fight goes on. Spark Ticks are rare.
5. **Reactor Core:** shoot the glowing core on its chest. It takes more damage than the body. Shots anywhere on the mech count, even from far away.
6. **Boss combo:** brawl through the robots with the fists to 8 rage. "BOSS COMBO READY" appears. Aim at the mech and right-click: the magnet pull carries you onto its shin. Left-click ten times to punch your way up to the canopy, then hold left and right click together to slam. You fall off, and the mech kneels, stunned, for a few seconds.
7. **Shield task:**
   - At two-thirds health the mech kneels to repair, shielded. Witch-Bot arrives and is listed in the shield panel at the right, with the motes task (12-06; the conduits are gone).
   - Beat the robot and break the three conduits. The mech staggers, and phase 2 starts.
8. **Eugene's crew:** press G. Eugene and all ten cousins scuttle in and fight for 15 s, then the widget counts down 60 s.
9. **Dying:** die in phase 2. You respawn at the arena's south edge, and the boss bar is back at two-thirds, not full.
10. **The car:** with the car out (hold F), ram the mech. It explodes and hurts the mech, but the mech keeps fighting.
11. **The end:** at one-third, it repairs again and the Mecha-Worm and Mecha-Buzzard arrive. Finish phases 2 and 3. "THE SAFEKEEPER IS DOWN!" appears, and the mech slumps, smoking.

Checked on a disposable copy of the project in batch mode:

- `tools/unity/FinaleSmoke.cs` passes. It covers everything above:
  - each attack forced at a player standing still, and checked to land;
  - the six robots spawning and staying up;
  - the horde, the eleven-crab crew, the phase retry, the car and the end;
  - no errors or exceptions anywhere in the fight.
- The "phase 2 didn't start" flake is fixed (see the repair stages above). The full smoke now passes run after run.
- The tutorial-story and combat-rules smokes pass.
- The core-systems smoke fails at "Bought Bigger Boom.": its "buy every tier" step predates the Mudlands' key-item upgrades. This was already the case on main.
- Not yet hand-played in the editor; the numbers are first guesses.

## Taking less damage (12-05)

Adam: "the biggest issue with the boss is that the player takes too much damage right now." Three changes, with the combat refinement ([melee rage](melee-rage.md)):

- **The mech hits 30% softer:** everything it deals the player (weapons, missiles, fire) is scaled by `FinaleEncounter.mechDamage` (0.7), the way the robots already were (`robotDamage`, 0.7). The listed numbers above are before this.
- **Longer wind-ups:** every attack's wind-up and warning lasts 30% longer (`CavendishMech.windupScale`, 1.3), the rocket barrage's warning and the scrap-magnet slam included. The phases still speed attacks up as before.
- **Clearer warnings:** the ground warnings' outline is brighter, and over the last 30% of the wind-up the whole area blinks bright (`Telegraph.BlinkFrom`).
- **Healing in the fight:** the knuckles' life steal (Knuckles III: 6% of melee damage, up to 9% at full rage), and the air slam's dive can't be hurt.
- The robot mini-bosses can no longer be finished with V (the finisher is gone); the smash hits them like any big enemy.

## The boss overhaul (12-05)

Adam's request: a new Blender model, the laser hitting reliably, melee that works on the boss, more fodder and fewer face-latching ticks, and a fairer fight. Planned with Adam before building; the decisions are recorded here.

- **The model** (`tools/blender/cavendish_mech.py` → `Prefabs/Enviornment objects/Wasteland/Models/CavendishMech.fbx`; Blender source `art/cavendish-mech/`):
  - "Pacific Rim meets a Decepticon": about 20.5 m tall, 30% bigger than the old 15.5 m code-built mech. Dark gunmetal with Cavendish's off-white armour and orange trim, spiked pauldrons, back fins and angry eye strips.
  - Cavendish (the current capybara model) stands in a glass canopy in the head, with capybara ears on the helmet.
  - The stolen parts are still there: the **Reactor Core** behind two chest doors; **Flight Control Module** rocket pods on the shoulders, with hatches; the **Cooling System** gauntlet (left) and a scrap claw (right); the **Engine Core** turbine and two thrusters on the back; the Mudlands' **Landing Gear** struts and wheels on the shins; the desert's fuel tank and wing panels; and the **Navigation Computer** dish.
  - Rigid parts on named pivots, posed in code (`MechModel.Build` straightens the FBX's pivots and swaps its named materials for the game's). `Editor/CavendishMechImport.cs` keeps the import settings.
- **Animations** (all in `CavendishMech.Animate`): walking, crouching and kneeling, a slump when beaten; the head tracks the player; the chest doors swing open to fire; the pod hatches flip up; the arms spread for the laser, raise and slam the gauntlet for the wave, reach in to weld while repairing, and claw at a climbing player.
- **Six attacks** (the lunge and the napalm flyover are cut): the chest laser (it replaces the freezing sweep), the rocket barrage, the stomp, the thruster charge, and from phase 2 the tidal wave and the scrap magnet. Effects: a thick reactor beam with a flare and scorch marks, missiles with fins and fire trails rising out of the pods, dust and coolant shockwave rings, and thruster jets.
- **Hard but fair** (Adam: "about 2–3 deaths for a new player", replacing November's "very hard, 5+ deaths"):
  - Wind-ups ×1.8 (`windupScale`; it was 1.3) and cooldowns ×1.8 (`cooldownScale`).
  - A 4.5 s breather after every attack (`attackGap`; it was 0.9 s).
  - Phase speed-ups 1 / 1.1 / 1.2 (they were 1 / 1.2 / 1.4). It walks at 5 m/s (it was 6.5) and turns slower.
  - Its damage is a little lower too (for example charge 35, stomp 32, missiles 22, wave 28), still scaled by `mechDamage` (0.7). The fire it leaves burns out sooner.
- **Hitboxes:** colliders cover the whole body on its joints (head, pods, pauldrons, arms, thighs, shins, feet, hips, chest, backpack), and the reactor stands proud of the chest. Missed hits came from the old mech having no colliders on its arms, head, shoulders or thighs, together with the laser's 30 m range.
- **The laser, game-wide:** bolts fly until they hit something, with a 1000 m safety cap (`MiningLaser.MaxShotRange`). Past 60 m a bolt stops shedding light and sparks.
- **The boss combo:** see [melee](melee-rage.md#the-boss-combo-12-05). While the player is on it, the mech stops attacking and struggles. The slam staggers it for 3 s.
- **The horde:** a new add every 3.5 s, up to 10 at once (it was 5.5 s and 6), so there's more to punch for rage. Spark Ticks (the face-latchers) are about 1 in 12 spawns, and at most 2 are alive at once. Crabs, armadillos and Mudpuppies fill the rest.

Checked in a disposable copy of the project in batch Play mode: `FinaleSmoke` passes, with new checks for the model's size, the pilot, the pacing, shots at nine body parts, the full boss combo (no combo at 7 rage, the pull, no damage while climbing, ten punches climbing from 3 m to 16 m up, the slam spending the rage, 877 damage, the stagger, the landing), and Spark Tick rarity (8% of picks, none at the cap). Screenshots confirmed the model, the canopy and each attack's effects. Not yet hand-played in the editor.

## Shield tasks and balance (12-06)

Adam's requests after playing the overhaul: remove the eight conduits but keep the robot mini-bosses, add Destiny-style shield mechanics, and make it harder (life steal was too strong, and the Scotch was barely needed).

- **The conduits are gone** (`ShieldConduit` deleted; the menu item **Signal Lost > Finale > Remove Shield Conduits** cleared them from the scene). The robot mini-bosses are unchanged, and the shield still drops only when the task is done **and** every robot is down.
- **Shield 1 (at 66%): motes.**
  - Gold "Charged" robots (glowing marker, gold accents) drop 3 light motes each when killed.
  - Walk over motes to carry them (up to 15).
  - Carried motes decay one at a time every 10 s after the last pickup, and motes on the ground fade after 25 s.
  - Bank 15 motes at the lamp-ringed bank, 9 m from the mech toward the arena centre.
- **Shield 2 (at 33%): the light beam.**
  - A lens across the arena from the mech shines at three mirror pylons standing around the arena.
  - Each mirror starts facing the wrong way. Turning one a quarter (interact) needs the **Lightbearer** buff (30 s), which comes from killing a violet "Prism" robot.
  - When the beam runs lens → mirrors → shield for 1.5 s, the task is done.
- **Carriers:** up to 3 task robots are alive at once. The adds spawned when a shield goes up are carriers.
- **Hard wipe (Adam's choice):** each shield phase has **2:30**. When time runs out, the mech overloads and kills the player, which starts the usual retry. The HUD shows `ROBOTS x/y`, the task's progress, the Lightbearer time and `OVERLOAD m:ss`, which flashes red under 30 s.
- **Harder:**
  - The breather after each attack is **3 s** (it was 4.5 s).
  - The mech hits harder (`mechDamage` **0.85**, it was 0.7).
  - Life steal is lower and halved in boss fights (see [melee](melee-rage.md#life-steal)).
  - Target: about 5–7 Scotch sips per fight.
- **The boss combo** now takes 8% of the mech's maximum health, capped at the next shield, and needs Knuckles III; see [melee](melee-rage.md#the-boss-combo-every-boss-12-06). The climb runs round the whole body to the collar.
- **The mech stays put while shielded:** other agents could push it, so it now has the lowest avoidance priority and stops moving.
- **Dead robots' parts:** robotified enemies now drop their robot parts when they die, instead of leaving them floating in the arena.
- **The wreck is burnt:** the Wasteland's crashed ship shows the burnt, more broken model (see [tutorial core loop](tutorial-core-loop.md#the-crash-site)).

Checked in a disposable copy of the project in batch Play mode: `FinaleSmoke` covers the combo (the tier gate, the 12 m range, the drone view, letting go, the 8% budget capped at the shield, hops round the body, no rage on landing), the motes (drops, pickup, decay, banking), the beam (Lightbearer from a Prism kill, mirror turns, the beam reaching the shield) and the wipe. Not yet hand-played in the editor.

## Instructions, the shield panel and locking mirrors (12-06)

Adam's requests after reading how the mirrors work. Planned with him first.

- **Instruction windows** (`UI/MechanicBriefing.cs`, contents and diagrams in `UI/BossBriefings.cs`):
  - The robots and the shield, the motes, the mirrors, and the boss combo (the first time one is ready, anywhere in the game) each get a window in the middle of the screen with a drawn diagram and numbered steps.
  - Each shows the first time it comes up in a run (a play session); a retry after a wipe doesn't show it again. When the shield goes up, the robots' window comes first, then the task's.
  - It can't be closed for **12 s** (a countdown bar); after that **E** closes it (or goes to the next). It never closes by itself.
  - While it's open the game runs at **5% speed**, the player can't be hurt, and the **overload timer is paused**. The pause menu still works; the 12 s count stops while paused.
- **The shield panel:** the overload timer, the robots (each with a health bar) and the task's progress moved out of the boss bar into a checklist panel at the right, under the quest tracker:
  - **SHIELD UP** and **OVERLOAD m:ss** with a bar that turns orange, then red under 30 s;
  - **1. Defeat the robots x / y** with their health;
  - **2. Bank light motes x / 15** (or **Bend the light beam x / 3 locked**) with a progress bar and a line saying what to do next: how many you carry and when the next fades, motes on the ground, which mirror the beam stops at, the Lightbearer time, or "destroy a violet Prism-Bot";
  - each line turns to **DONE** when finished.
  The boss bar keeps the name, health, phase and attack, and says "SHIELDED: break it (see the right)".
- **Mirrors lock:** once a mirror is turned onto its target it locks with a chime, sparks and a gold lamp on top, and can't be turned again (Adam: easier for a first playthrough).
- **Overload wipe:** it now goes through any protection (a climb, a slam) except god mode.

## No scrap, the last stand beam and the drone view (12-06, overnight)

- **No scrap in the final fight:** from the intro on, nothing drops scrap (`ScrapPickup.Block`, held by `FinaleEncounter`). Only the shield tasks' items drop: the Charged robots' light motes. The robot copies of earlier bosses already skipped their ship parts and the Engine Core.
- **The last stand beam (phase 3):** when the mech's health passes 25% and again at 12%, it stops and pours everything into the reactor (`CavendishMech.LastStand`).
  - A huge red strip lights up on the ground, 18 m wide, from its feet through the player to past the far side of the arena. Glowing red edges follow the ground where the flat paint would sink under the hills.
  - The moment it starts, the game drops to 10% speed for 3 s of real time and the drone camera climbs high over the arena to show the strip, the mech and the player. The warning reads "LAST STAND BEAM! Get out of the red zone before it fires!". The player can't be hurt meanwhile.
  - Then full speed and first person (once their feet are on the ground), and 5 s until it fires. Anyone still in the strip is wiped, cover or not; god mode still survives. The phase restarts through the usual retry, and its beams come again.
  - It can't be climbed with the boss combo while it charges, and it waits if the player is already climbing it.
- **The drone view for every instruction window** (replaced by its own camera in playtest round 2, below): while a window is open, the camera leaves the player's eyes and slowly circles high over what the window is about (the kneeling mech, the mote bank, the arena's mirrors). The first-person camera used to bounce about when a phase started mid-jump or mid-combo. When the window closes, first person comes back once the player's feet are on the ground (`DroneCam.ReleaseWhenGrounded`). `DroneCam` is the shared third-person view, also used by the Sand Worm's grab and the cutscenes.
- **Tests:** `FinaleSmoke` checks:
  - no scrap from a horde robot;
  - the zoom-out (10% speed, the drone, the player immune) and the strip running through the player;
  - full speed again;
  - surviving outside the strip;
  - being wiped inside it, and the retry.

## The Wasteland's ground and landmarks (12-06, overnight)

Adam asked to re-texture the Wasteland's ground in Blender and add rocks and structures for more character. Everything comes from `tools/blender/wasteland_kit.py` (headless Blender; source `art/wasteland/WastelandKit.blend`) and is placed by `Editor/FinaleScenery.cs` when **Build Wasteland Arena** runs.

- **Ground:** the builder's palette and its patchwork of facets stay. Each ground colour now carries a tileable grey detail map from Blender, repeating every 9 m on world-space UVs, so the grain runs on across facets. The colour is lifted by the map's average brightness, so overall tones are unchanged. The maps:
  - ash: drifts, grit and soot flecks;
  - cracked earth: dried plates and hairline cracks;
  - scorch: blackened blotches, streaks and glassy specks;
  - rock: wavy strata and cracks;
  - sand and seabed: wind ripples;
  - dead grass: dry tufts.
- **Landmarks** (21, all with mesh colliders, baked into the NavMesh):
  - **Rock:** a spire field on the north side, a sheared mesa to the north-west, a snapped arch to the east, and boulder piles around the island.
  - **Ruins:** a buckled radio mast with its fallen dish and a burnt-out shack by the old camp, and a blown-in concrete bunker looking out west.
  - **Pylons and tanks:** a line of three snapped pylons with their cables down to the north-east, and ruptured fuel tanks east of the wreck.
  - **On the shore:** the bleached ribs of something huge, washed up near the south-east shore.
- **Kept clear:** the arena, the wreck, the camp, the dock, and the walk from dock to camp to arena to wreck. Each landmark looks for a free, not-too-steep spot near its planned bearing and distance.
- **Checks:**
  - The rebuilt scene passes FinaleSmoke.
  - `tools/unity/WastelandShots.cs` renders stills of the island in batch mode.
  - Not walked by hand: worth a look for landmarks blocking a route, and for how the textures look in the editor's lighting.

## The intro and the ending (12-06, overnight)

Adam's overnight request: a reusable cutscene system, a drone-footage intro and a third-person ending. The system and the scenes themselves are described in [cutscenes](cutscenes.md).

- **Intro (`FinaleCutscenes.Intro`):** this replaces the subtitle-only intro. The mechanic and a puppet Eugene talk to Cavendish in the mech, and the mech wakes on his last line. When it ends, the fight starts, Eugene sends the cousins in and leaves. His recall works as before. Space skips it, and `FinaleEncounter.SkipIntro` still works for tests.
- **Ending (`FinaleEnding`):** it starts when the mech is beaten (`FinaleEncounter.OnBeaten`), replacing the "not built" message. The stages, in order:
  1. The mech falls and blows apart.
  2. Cavendish surrenders and is walked down toward the dock, away from the wreck. The player chooses: spare (he sails off on the raft, then the sky whale) or execute (he dodges the beam and escapes on the raft, the mechanic shoots until the laser overheats, then the sky whale).
  3. The rebuild timelapse: the ship repaired in stages, the mech taken apart, the island cleared, the camp put up with a new stand (12-06 rework).
  4. In play, set Cavendish's White Flag on the new stand, E on Eugene for the goodbyes, then E on the ship.
  5. The flight home (12-06, after Subnautica's ending): the scotch, the countdown, lift-off as the crabs wave, the sky whale, the clouds, Cavendish's junk in orbit, a sunrise, the warp to the Lucky Comet, and its bar tab.
  6. The credits roll up over black: "Developed by" with the team, the school and course, then the cast and tools. Any key skips them. Then "Thanks for playing", and any key returns to the main menu.
- **New art:** a sky whale and the space casino, both made in headless Blender (`tools/blender/ending_props.py`). They are loaded from `Resources/SignalLostModels`.
- **Tests:** `EndingSmoke` (both branches) and `FinaleSmoke` (the intro).

## Open questions

- Balance: mech health (6000), the robots' 70% health, the horde's growth, damage, attack timings and the shield thresholds all need playtesting against the 15-minute cap.
- Do crew pinches count for anything beyond chip damage (for example, interrupting an attack)?
- ~~Should the shield phases have a time limit (an enrage)?~~ Yes: a hard wipe after 2:30 (12-06).
- Where the approach's enemies come from, once each island's enemies exist.

## Playtest round 2 (12-06 late)

- **The last stand is a circle** (Adam: "make it a 32m radius circle around the boss because we use melee attacks a lot so the player needs to run far away"). `CavendishMech.lastStandRadius` (32 m) replaces the 18 m strip, about half the island.
  - The red disc is centred on the mech where it stands at the warning. A glowing red ring follows the ground round its edge.
  - When it fires, the beam goes down into the ground in front of the mech, a glowing ring sweeps out to the edge, and explosions roll outward. Anyone inside the circle (`CavendishMech.InCircle`) is wiped. God mode still survives.
  - The zoom-out frames the whole circle with the player in it, and the warning reads "Run! Get out of the red circle before it fires!".
- **Instruction windows get a camera of their own** (`Player/BriefingCamera.cs`). A boss combo that ended a phase could leave the camera glitching badly when the window took over the drone camera. The briefing camera is a separate camera, not attached to the player. It is placed once when the window opens, 22 m back and 13 m up from the player, looking past them toward what the window is about. It drifts slowly round on unscaled time and pulls in in front of walls. It draws over the player's camera, whatever that is doing. Meanwhile the player's whole body draws and the tools at the eyes are hidden. Closing the window destroys it, and the player's own view is just there again.
- **Tests:** `FinaleSmoke` checks the circle (the player inside it at the warning, safe beyond the edge, wiped inside it) and the briefing camera: it isn't a child of the player, it draws over the main camera, and it is gone after closing, with first person back.
