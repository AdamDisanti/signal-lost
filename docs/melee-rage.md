# Melee, rage and Moon Shoes

Adam's request (11-10): make clearing the adds fun and worth it. There are three parts:

- dedicated melee with spreading AOE (the Doom/Destiny-style finishers of 11-10 became the smash on 12-05);
- **rage stacks** from kills that make the player stronger (more damage to bosses, more speed);
- a speed-and-jump item, the **Moon Shoes**.

There is also a test arena to try it all on a crowd of the finale's robot enemies.

**Where it is on (since 12-05, Adam: "melee will start early on in the game"):** everywhere. Every player has bare fists on Q once the laser is found, with the rage meter. The Gaussian Brass Knuckles' tiers are story rewards that carry on to every later stage of the session:

| Tier | Earned | Where in the game |
| --- | --- | --- |
| Bare fists | From the start | Crash Meadow (the tutorial) |
| I | The **Knuckle Down** quest's gauss forge (Amanda, 12-02; [crystal-caves-flow](crystal-caves-flow.md#knuckle-down-before-job-1-12-02)) | The Crystal Caves, stage 2 |
| II | Beating **Clutch McCheddar** | The Mudlands, stage 3 |
| III | Beating **Briarwing**, the desert's first boss | The Desert Dunes, stage 4 |

`KnuckleUnlock` adds `MeleeLoadout` to every scene's player and raises its tier from session flags (`MudlandsProgress.KnucklesFlag`, `KnucklesIIFlag`, `KnucklesIIIFlag`); tiers II and III show an item card once the fight is over. The final boss level and the melee arena still hand out Knuckles III and Moon Shoes III through their playtest loadout. The Moon Shoes aren't earned anywhere yet. Nothing is sold in a shop.

All numbers are provisional: they haven't been playtested.

## Controls

| Key | With the fists up |
| --- | --- |
| **3** | Fists up (once the laser is found). **1** is the laser, **2** the scanner, and the mouse wheel cycles laser → scanner → fists going up, and back going down (12-06). |
| **Left click** | Punch combo: jab, cross, then a heavy hook that shoves and jolts small enemies. |
| **Right click** | Magnet pull (Knuckles II+). |
| **Left + right click together** | **Smash** (Knuckles I+): a ground smash, or an air slam in mid-air (Knuckles II+). Works on a gamepad too (both attack buttons). |
| **Space in mid-air** | Double jump (Moon Shoes III), in any hand. |

When the fists are up, both hands come up in a boxer's guard. The guard pumps when you sprint. The status bar's hand section shows them like the laser and scanner (12-06; it was a separate dark-blue panel laid over it): **FISTS** (or **GAUSS KNUCKLES II**) with the other items' keys, the combo in the pips, the magnet pull's recharge on the bar (the smash's before the pull is unlocked), and what the knuckles can do now. The crosshair flashes when a punch lands.

## Gaussian Brass Knuckles

Brass dusters with a gauss coil on the back of the hand, in the mining laser's style: a dark housing, copper windings, a glowing cyan core. They are fitted onto the first-person gloves, and glow brighter with each hit and with rage. Each tier unlocks the next trick (Adam's choice):

| Tier | Unlocks | Punches | Speed with fists up |
| --- | --- | --- | --- |
| I | **Magnet lunge** and the **ground smash.** Punching an enemy in your sights up to 9 m away flings you onto it, so you bounce from enemy to enemy. | +35% | +8% |
| II | **Overcharge marks, chain lightning, the magnet pull** and the **air slam.** See below. | +55% | +12% |
| III | **Bigger smashes** that throw chain lightning and set off every overcharge mark in reach (the old finisher's payoff). | +75% | +16% |

With knuckles on, every melee hit also **heals** (see Life steal).

The finale and the arena give tier III. The arena's 7 key steps through the tiers.

**Bare fists** (no knuckles) punch for 9 / 9 / 16, with no tricks.

### Spreading effects (Adam's wording)

- **Overcharge marks:** knuckle punches put an overcharge mark (a crackling cyan ring) on enemies. It lasts 6 s.
- **Chain lightning:** melee kills, and punches on marked enemies, throw chain lightning (and, at III, every smash). It jumps to the nearest enemy not hit yet, 3 jumps within 7 m, 14 damage times the knuckles' multiplier, each jump 15% weaker. It briefly jolts small enemies.
- **Smashes (III):** they throw chain lightning and set off every overcharge mark within 1.6 times their radius. Each mark bursts for 30 within 3.2 m. At II, a smash marks every enemy it doesn't kill.
- **Rage reach:** higher rage gives a bigger radius and more lightning jumps (see Rage).

### The magnet pull (II)

Right click on an enemy in your sights within 20 m:

- **Small enemy:** yanked to you and pounded (30 damage times the multiplier, a mark or lightning).
- **Big enemy or boss:** pulls you to it instead, then the pound.
- **The final boss's mech with 8+ rage:** starts the [boss combo](#the-boss-combo-12-05) instead (it reaches 45 m).

The pull has a 2.5 s recharge.

"Small" means up to 200 health and never a mini-boss, boss or the mech.

### The smash (left and right click together)

It replaced the V finisher (Adam, 12-05: "they are pretty similar"). The two clicks count as together within 0.15 s; a punch the first click started is cancelled into the smash, and a right click waits that long before pulling. Bare fists can't smash.

| | Ground smash (I+) | Air slam (II+) |
| --- | --- | --- |
| **When** | On the ground (or just above it) | In mid-air at least 1.2 m up: a jump, a double jump or off a ledge. You dive straight down. |
| **Where** | 3.6 m radius, centred 1.4 m ahead | A circle round where you land: 4.5 m radius from a low jump, up to 9 m from 10 m or higher |
| **Damage at the centre** (half at the edge, times the knuckles' multiplier) | 28 | 38 from the lowest height, up to 110 from 10 m |
| **Small enemies** | Shoved away and dazed for 1.1 s | Shoved further and dazed for 1.3 to 2.4 s |
| **Protection** | None | You can't be hurt during the dive |
| **Recharge** | 2.5 s | 3.5 s after landing |
| **Show** | A gauss ring, a spark pop, dust and a thud | Three rings, cracks of lightning across the ground, a dust wall, a spark column and, from higher up, an explosion; the camera shakes and the view punches in; the fists stay raised overhead all the way down |

Knuckles III makes both reach 30% further, and rage makes them reach further still. Smash kills count as melee kills for rage (+2). The laser's own jump smash (C in mid-air, Lawson's) is separate and unchanged.

### Life steal

With the knuckles on, a share of the melee damage you deal to enemies heals you: **2% at I, 2.5% at II, 3% at III** (12-06; it was 4/5/6%), and **+2.5% of that per rage stack** (×1.25 at 10 stacks). **During a boss or mini-boss fight it is halved**, against the boss and its adds alike (Adam, 12-06: life steal made the Scotch unnecessary). It counts punches, pounds, smashes and the marks they set off. Chain lightning doesn't count, and bare fists don't heal. (`MeleeLifeSteal`.)

### The boss combo (12-05)

Adam: "when the player tries to combo a boss, they stay magnetized to the boss and can continuously punch it while climbing higher and higher onto the boss doing combo damage." It needs the magnet pull (Knuckles II) and at least **8 of 10 rage**.

1. **Ready:** within 70 m of the mech, a prompt under the crosshair shows "RAGE x / 8", then "BOSS COMBO READY" with the key to press (and to swap to the fists if the laser is out).
2. **The pull:** aim at the mech (or within 9° of it, up to 45 m) and right click. The magnet carries the player onto its shin ("MAGNET LOCK").
3. **The climb:** "BOSS COMBO n / 10". Each left click punches and climbs higher: up the shin and thigh, over the hips, the abs and the reactor doors, to the collar under the canopy, face to face with Cavendish. A bar shows the grip. Go 1.8 s without a punch and the player loses their grip and drops off, keeping their rage.
4. **The slam:** after ten punches, "SLAM! Hold left + right click together". Holding both for 0.35 s (within 3.5 s) detonates a gauss blast on the mech and throws the player off, diving into an air slam on landing.
5. **After:** "COMBO SLAM! n damage". The slam spends all the rage, so the next combo has to be earned again. The mech kneels, stunned, for 3 s.

- **Damage:** each punch does 12 × the punch multiplier, +8% per punch; the slam does 150 × the multiplier. Rage boosts both like any melee damage. With Knuckles III and full rage, a combo did 877 in testing (15% of the mech).
- **Safety (Adam's choice):** the player can't be hurt from the pull until they land. The mech stops attacking and claws at its chest while they climb.
- **Any boss can opt in** through `IBossClimb` (`Scripts/Melee/IBossClimb.cs`): its health, its name, whether it can be climbed now, and where the climb goes. The mech is the only one so far.

**Reworked on 12-06; the list below replaces the 12-05 numbers above where they differ.**

### The boss combo, every boss (12-06)

Adam's requests: hold the grip through the combo, a reasonable start range, no full rage after it, a third-person view, every boss and mini-boss, Knuckles III, and damage that doesn't one-shot.

- **Unlock:** Knuckles **III** and 8 of 10 rage.
- **Start:** within **12 m** of the boss's climb surface (vertical distance counts half). It used to work from across the stage.
- **Hold the grip:** keep **right click** held from the pull to the slam and press **left click** ten times. Each punch hops the player a quarter of the way round the boss and higher, so the climb goes front, side, back and side again. Releasing right click drops the player off (they keep their rage). Going 1.8 s without a punch still loses the grip.
- **The slam:** at the top, hold both buttons, as before.
- **Damage:** a share of the boss's **maximum health**, with no knuckle or rage multiplier:
  - **8%** for a stage boss, **12%** for a mini-boss;
  - 40% of it is spread over the ten punches (each a little harder than the last) and the slam deals the rest;
  - it never takes a boss past the end of its current phase (`PhaseFloor`, from the boss bar's phase marks or the mech's shield thresholds).
- **No rage refill:** the landing's air slam gives no rage (`RageMeter.NoGain`), so the slam's spend sticks.
- **Every boss and mini-boss**, at any time in its fight, including flying and burrowing ones: the cave Axolotl, Clutch McCheddar, Chief Toad, the desert mini-bosses, the Core Worm (on its head), the robotified mini-bosses and the Wasteland mech. Each adds a `BossClimbTarget`, which measures the boss's visible body every frame and climbs its colliders (or an oval inside its bounds). While a burrower is underground, the climb stays where it was last seen, carried along with it. Robotified mini-bosses count as mini-bosses, and the robotified stage bosses in the Wasteland count as mini-bosses too.
  - Only the Wasteland mech stops to struggle; every other boss keeps fighting, though the player is still safe while climbing.
  - The tutorial's big crab isn't a boss in this sense (not a `DesertMiniBoss`), so it can't be climbed.
- **Third person (`BossComboView`):** from the pull to the landing, a drone camera circles the boss slowly (9°/s) at 9–26 m depending on its size, showing the mechanic model (`MechanicModel` in the island's outfit, with the knuckles) hopping round and up the boss, punching with alternating arms, and slamming. It goes back to first person on landing. The HUD prompt moves up while the drone view is showing.

### Which boss the combo will start on (12-06, overnight)

Adam: "make it more clear when the player can select the boss for the combo ... It is hard to hit the smaller bosses and minibosses."

- **Selected:** with the fists up, the rage and the knuckles for it, the boss in range and in the crosshair is *selected* (`BossCombo.Selected`). Right click starts the combo on it.
- **The outline (`ComboTargetFx`):** while a boss is selected, it stands in a clearly outlined blue column:
  - bright rings at its feet and over its head, joined by edges that slowly turn;
  - a faint see-through wall between them;
  - big blue sparks shooting outwards off the rings all the time, with a flash of sparks and a zap the moment it locks on.

  Small bosses get at least a person-sized column.
- **The knuckles:** while a boss is selected they blaze the outline's blue, pulse, and crackle with little arcs and sparks off both gloves (`PlayerFists.KnucklesSparking`).
- **Easier to aim:** the aim-assist cone went from 9 to 14 degrees, and once selected a boss stays selected while it's within 28 degrees of the crosshair, so a quick flier doesn't flicker in and out.
- **The HUD** says "<NAME> SELECTED: right click, start the boss combo!" in blue, and before that "Aim at <name> until it's outlined in blue". The combo's instruction window says the same.
- **Only until the first combo** (Adam, playtest round 2, 12-06): once the player has started a boss combo in the run (`CampSave.ComboUsed`, set by `BossCombo`, cleared by New Game), the READY and SELECTED boxes don't show again. The rage counter stays, and reads "Rage full" at 8.

## Rage

| Rule | Value |
| --- | --- |
| Melee hits on enemies (fists, smashes, the boss combo, knuckle chain lightning and overcharge bursts; since 12-07, Lawson: not the laser, bolts or the car) | every 2 hits +1 stack. Kills give nothing extra. The same enemy counts again after 0.25 s, so ticking damage isn't a flurry; each enemy caught in a blast counts |
| Maximum | 10 stacks |
| Per stack | +6% damage on **every** hit the player deals (bosses included) and +3% run speed |
| At 10 stacks | +60% damage, +30% speed; the meter pulses white-hot |
| Lightning and shockwaves | +5% reach per stack, and one more lightning jump per 3 stacks |
| Drain | After 6 s without a hit, one stack every 1.2 s |
| Death | Clears it |

Adam's playtest (12-07): rage built from kills only, so it came slowly; now it builds from hitting enemies, 2 hits a stack (`RageMeter.HitsPerStack`). Lawson (later on 12-07): "only build rage from melee stuff", so only hits dealt inside `RageMeter.As` (punches, pounds, smashes, the boss combo) or `RageMeter.KnuckleEffect` (the knuckles' chain lightning and overcharge bursts, which land after the punch and get no life steal) count.

**HUD:** a meter just above the status bar, with ten pips, the current bonus and a bar running down to the drain.

## Moon Shoes

Puffy moon boots (12-07 rework of the high-tops): a dark outsole, a gunmetal piston in one big copper spring, a white midsole with a glowing band, a silver upper with a white rand, an ankle strap and a glowing seam, and a padded rim round the opening (`MeleeGearModels.MoonShoe`). Each part is a closed shell that only meets its neighbours, and the shoe is sized round the pockets figure's leg, so the leg goes into the opening without poking through, and the two shoes don't touch. The shop icon and the pockets figure use it (`Editor/MeleeGearIcons.cs`, `GearFigure`); you don't see your own feet in first person. Since 12-07 they're sold at Eugene's in every shop, one tier at a time ([upgrades](upgrades.md)); the finale and the melee arena still hand out III.

| Tier | Run speed | Jump height | Extra |
| --- | --- | --- | --- |
| I | +8% | +20% | |
| II | +16% | +40% | |
| III | +22% | +55% | **Double jump** |

Both scenes give tier III. The arena's 8 key steps through the tiers.

**The double jump:** one extra jump per trip into the air. It launches the way the movement keys point at that moment, at least at sprint speed, or straight up with no keys held. A cyan shock ring and a springy boing go with it.

## Test arena

**Scene:** `Assets/Scenes/Initial Test Scenes/MeleeArena.unity`. Build it with **Signal Lost > Melee > Build Melee Arena**; rebuilding replaces the scene.

**Layout:** the early Enemy Test box at about twice the size (60 × 60 m), with its cover, pillars and ramped platform, plus steps up to a 6 m tower for big jumps.

**The player:** end-game gear (`FinaleLoadout`), so every knuckle and shoe tier is owned.

**The horde:** the finale's robot creatures keep spawning around you, in the same mix as the boss fight (weighted to the rushers: crabs 3, armadillos 2, ticks 2, Mudpuppy 1, mortar frog 1). The rate and the cap rise over time: every 2.6 s down to 0.7 s, and from 8 alive up to 28.

**Damage numbers:** they float over everything you hit. White is normal, blue is rage-boosted, gold is a heavy hit.

| Key | Testing tool |
| --- | --- |
| F1 / F2 / F3 / F4 | Burn-Bot / Witch-Bot / Mecha-Buzzard / Robo-Toad (the finale's robot mini-bosses at half health) |
| 5 | Boss dummy: 20 000 health, never fights back, shows damage per second, biggest hit and the rage multiplier |
| 6 | Pause or resume the horde |
| 7 | Knuckle tier: III → off → I → II → III |
| 8 | Moon Shoe tier, the same way |
| 9 | Max rage |
| 0 | Clear the arena |

The panel at the top left lists these.

## How it is built

**Melee (`Scripts/Melee/`):**

- `PlayerFists`: the moves, the hand poses and the knuckles on the gloves.
- `RageMeter` and `RageHud`.
- `ChainArcs`, `OverchargeMark` and `GaussFx`: the effects, built from LineRenderers and particles like the laser's.
- `MeleeTargets`: who counts as an enemy, small or big.
- `MeleeLifeSteal`: the knuckles' healing.
- `KnuckleUnlock`: bare fists on every player, and the knuckles' tiers from the story (the forge, Clutch, Briarwing).
- `MeleeGearModels`: the knuckle and shoe models, built in code.
- `MoonShoesFx`: the double jump's effect.
- `MeleeLoadout`: switches it all on for the player and holds the knuckle and shoe tiers (added by the two scenes' `FinaleLoadout`).
- `BossCombo`, `BossComboHud` and `IBossClimb`: the boss combo and its prompts. `PlayerFists` routes the buttons to it while the player is on a boss; `RageMeter.KeepUp` holds the rage meanwhile; `FirstPersonController.Hold`/`Release` pin the player and let them go with a push.
- Arena only: `MeleeArena`, `ArenaBossDummy` and `DamageNumbers`.

`MeleeLoadout` adds the fists, rage and the shoe effect at runtime, and only those two scenes add it, so no shared scene or prefab changed.

**Editor:**

- `MeleeArenaBuilder`.

**Shared code touched:**

- `Health`:
  - a static `OutgoingModifier` (rage boosts the player's hits);
  - `AnyDamaged` and `AnyKilled` events.
- `FirstPersonController`:
  - speed bonuses by source;
  - `JumpHeightScale`;
  - the double jump;
  - `Lunge`/`EndLunge`.
- `ScannerToggle.SwapPressed`: the scanner hands Q to `PlayerGear`, which picks items (Q, 1, 2, the wheel).
- `PlayerGear`: `Held.Fists` and `AddFists` (the cycle, off unless a scene adds the fists).
- `FirstPersonHands`: the guard and punch poses (only with the fists up).
- `MiningLaser.AimOrigin`/`InputActions`, read by the fists.
- Key bindings: the `finisher` line (V) was removed on 12-05; the attack, charge and swap labels mention the fists.

All of these are additions that do nothing outside the two scenes.

**Checks:** `tools/unity/MeleeSmoke.cs` runs in batch Play mode in the arena. It covers the loadout, Q cycling, each knuckle tier, rage gain, boost, cap and drain, the smash (no smash bare, the ground smash, its recharge, no air slam at I, the air slam's height scaling and its protection, marks going off at III), life steal, the double jump, the four robots and the horde. `StageChainSmoke` checks the tier on each island and the Clutch and Briarwing rewards; `FinaleSmoke` smashes a robot and runs a whole boss combo on the mech.

## Open questions

- **Balance:** all of the numbers above.
- ~~Health from finishers~~ Settled 12-05: life steal on knuckle damage. ~~Gamepad finisher~~ Gone with the finisher; the smash is both attack buttons.
- **Story weapons:** the design document calls the laser the sole story weapon and extra weapons a stretch goal. The knuckles are treated as gear for the fists, with Adam's approval.
- ~~Jump smash with the fists~~ Settled 12-05: the air slam.
- **Moon Shoes:** not earned anywhere in the story yet (only the finale and the arena give them).
- **Fists before the laser:** the fists join Q once the laser is found, so the tutorial's first minutes have none. Whether the mechanic should punch from the very start is open.
- **Rage from the tutorial on:** every player now has the rage meter, so its +6% damage a stack applies to the laser from the start. Watch the early stages' balance.
- **The pockets menu and the main HUD** still don't list the knuckles' tier (the fists' panel shows it).
