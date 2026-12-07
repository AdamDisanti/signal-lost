# Sound effects

66 original placeholder sounds and a small audio system that plays them. Owner: Nicole. Every sound was synthesized from oscillators and filtered noise by [make_sfx.py](../tools/audio/make_sfx.py), so there are no samples, packs or licenses to track. Swap any of them for a recorded or downloaded sound whenever you like.

## How it works

There's nothing to set up in a scene. `SoundDirector` (in `Assets/Scripts/Audio/`) starts itself when the game runs, and every scene it enters gets sound automatically. That includes the Tutorial, the Testing Sandbox, Desert Dunes and the title screen, and it keeps working after the tutorial is rebuilt. Each second it looks for things to add sound to:

| What it finds | What it adds |
| --- | --- |
| The player | `PlayerAudio`: laser, footsteps, hurt, flask, scanner, items, scrap, death and wake-up sounds |
| Every hermit crab (the basic crab, the Bucket Brothers, Eugene) | `CreatureAudio`: skittering, hits, blocks, death squeak, Eugene's surrender whimper |
| The Chief Toad | `ToadAudio`: hop thuds, hits, death, and a sound for each attack (it listens to `ChiefToad.Cued`) |
| Particle effects named "…Fire…", "Campfire", "…Sparks…", and any `FireEffect` | Crackling fire loop; electrical fires and sparks also fizz |
| "Pond Water" | Lapping water loop |
| Every button, slider and toggle | Hover tick and click |
| The scanner's beep | Swapped for a sonar ping. Amanda's timing, pitch and volume logic is unchanged |

The other sounds react to things that already happen in the game:
- **Menus** play a pop when one opens or closes.
- **The merchant** plays a cha-ching when its shop opens, and a bell when Eugene arrives back at camp.
- **The tutorial** plays a chime at each new stage.
- **A recovered main ship part** gets a fanfare.

Sounds only watch the existing systems and don't change how they behave. No existing scripts, scenes or prefabs were edited. Dialogue has no voice sounds.

**Distance:** world loops (fires, sizzle, pond) are loud only up close and drop off quickly. They're at half volume by 15% of their range, a quiet background from 40%, and silent at the edge (`Sfx.NearbyFalloff`). The wreck's fires carry about 32 m, so you hear it faintly as you approach. The campfire carries 20 m, and the small trench fires 18 m. Only the main ship fires fizz, so the cluster doesn't stack up.

**Voices (12-07):** Unity plays up to 64 sounds at once (`ProjectSettings/AudioManager.asset`, Real Voices; it was Unity's default of 32). When more want to play, it drops the lowest-priority, quietest ones. So the music (title, camp, fight and boss tracks) has priority 0 (`MusicLayer.Priority`) and is never dropped. The player's own sounds and the scanner's beep have 16, 2D loops 64, and world sounds the default 128. With the music at 128 it used to cut in and out, taking turns with the scanner's beeps in busy scenes.

**Volume:** gameplay sounds follow **Settings > Sound > Sound effects**, and the ambience loops follow the **Music** slider until the game has music. Master volume still controls everything. Menu sounds keep playing while the pause menu has the game's audio paused.

The audio system doesn't run in batch mode, so the team's automated smoke tests are unaffected.

## The sounds

All clips are in `Assets/Audio/Resources/SignalLostAudio/` and are played by file name.

| Group | Files |
| --- | --- |
| Laser | `laser_swing_1/2`, `laser_slam` (combo finisher), `laser_charge` (rising hum), `laser_charge_full` (ding), `laser_charge_hold` (loop at full charge), `laser_shot_weak/strong`, `bolt_impact`, `laser_blast` (full-charge explosion), `laser_fizzle` (clicking during cooldown), `hit_marker`. Melee strikes use one shared impact for every enemy (`HitFeedback`): `bolt_impact` pitched down when a hit does damage, `crab_block` pitched up when it does none (blocked or armoured), a quiet low `bolt_impact` when you hit a wall or the ground |
| Player | `footstep_grass/sand/dirt_1–4` (grass in the tutorial, sand in the desert, dirt elsewhere), `player_jump`, `player_land`, `player_hurt_1–3`, `death_sting` ("SIGNAL LOST"), `blackout_whoosh`, `wake_ringing` (hangover ringing during the eyelid wake-ups; softer on the first wake-up after the crash) |
| Flask | `flask_uncork`, `flask_glug`, then `flask_ahh` when sober, `flask_hiccup` when tipsy and `flask_burp` from the third sip on. A tipsy mechanic also hiccups now and then |
| Low health | `low_health_heartbeat` (loop, added 10-23 by `make_sfx.py`): plays under everything at 30 health or less, louder the lower it goes |
| Music | `Signal lost main menu music` (Adam's track, not synthesized): the title screen, looped seamlessly; follows the **Music** slider |
| Gear and scrap | `scanner_raise/lower`, `scanner_ping`, `item_pickup`, `scrap_vacuum`, `scrap_clink_1–3` |
| Crabs | `crab_skitter` (loop, louder the faster it walks), `crab_snip` (claw hits you), `crab_hit_1/2` (bucket clang), `crab_block`, `crab_death`, `crab_whimper` |
| Chief Toad (reused, pitched down) | `footstep_grass_1-4` (hop thuds), `crab_hit_1/2` (hit), `crab_death` + `laser_blast` (death), `laser_charge` (beam and spin charge), `laser_blast` (beam fires), `water_lap` sped up (jet loop while the beam or spin runs; a shorter rush for the splash wave), `laser_swing_1/2` (blade volley), `bolt_impact` (blade splash), `player_jump` and `laser_slam` + `player_land` (slam), `laser_charge_hold` (scream charge), `crab_whimper` + `laser_blast` (the scream), `wake_ringing` (your ears while stunned), `laser_fizzle` and an `electric_sizzle` loop (coolant cracking and overflowing) |
| Shop | `shop_chaching`, `shop_bell` |
| Interface | `ui_hover`, `ui_click`, `ui_open`, `ui_close`, `quest_chime`, `part_fanfare` |
| Ambience loops | `amb_meadow` (wind and birds: tutorial, title screen), `amb_desert` (howling wind), `amb_wind` (sandbox), `fire_crackle`, `electric_sizzle`, `water_lap` |

### Sound polish pass (Nicole, 11-29)

Picked row by row in "Signal Lost: Sound Effect Ideas". New clips come from `tools/audio/polish_sfx.py` (built on `make_sfx.py`'s helpers); the rest reuse existing clips, pitched. Each sound is played from the creature's own script at the moment its behaviour changes.

| Where | What plays |
| --- | --- |
| Every regular enemy | `enemy_alert` chirp the first time it notices you (again after it gave up): `DesertFodder.Notices`, `HermitCrab`, `MortarFrog`, via `Sfx.EnemyAlert` (a pack chirps at most every 0.3 s). Bosses roar instead. Their loops stop when they die. |
| Ambience | `amb_swamp` (Mudlands), `amb_cave` (Crystal Caves), `amb_wasteland` (Wasteland), matched to the other ambiences (-21.5 LUFS): `SoundDirector.AmbienceFor` |
| Boat | `water_lap` (pitched down) and `boat_creak_1/2` every 3.5-7 s for the whole voyage: `SoundDirector.UpdateBoat` |
| Footsteps | `footstep_mud_1-4` (Mudlands), `footstep_rock_1-4` (Crystal Caves), `footstep_wood_1-4` on docks, decks, the boat, planks, boardwalks and bridges (by name): `PlayerAudio.OnWood`. **Footsteps are still switched off** (`PlayerAudio.FootstepsEnabled`, the lead's call on 10-23); these play once it's turned on. |
| Dish Meerkat | `stone_rise` popping up, `chain_swish` ducking (no shriek, by choice) |
| Jerry-Can Beetle | `water_lap` slosh loop while it waddles, `electric_sizzle` fuse loop with a `scanner_ping` beep on every blink (speeds up with the blinking), `car_explode` |
| Hubcap Armadillo | `rev` spin-up (the warning), `armadillo_roll` loop while rolling, `crab_block` off each wall |
| Snorkel Eel | `eel_snorkel` loop while it swims, `stone_rise` as the sand bulges (the warning), `mud_splat` + `crab_snip` as it bursts and bites |
| Spark Tick | `crab_skitter` (pitched up) while chasing, `tick_leap` chirp, `electric_sizzle` while latched on |
| Coreworm (and the Mecha-Worm) | `worm_rumble` loop on its head (louder underground), `electric_sizzle` core crackle while it glows, `crab_snip` when its mouth shuts, `car_explode` + `stone_rise` each time it breaks the surface, `kong_roar` (very low) on each roar and phase, two `car_explode`s and a dying roar at the end. The stage exit's ambush starts with `worm_rumble` + `stone_rise`. |
| Crystal Chameleon | `crystal_crack` bursting out of its disguise |
| Gem Ram | `ram_snort` rearing (the warning), `crab_block` headbutt, `crystal_ding` when the ricochet ring appears, `chain_swish` on each charge, `crab_block` off the wall |
| Prism Snail | `snail_slime` loop while crawling, `magic_charge` before each pulse, `crab_block` hiding in its shell |
| Quartz Bat | `bat_flutter` loop, `laser_charge` (pitched up) before the swoop (the warning), `chain_swish` swoop |
| Quill Porcupine | `quill_rattle` wind-up (the warning), two `laser_shot_weak`s for the quill fan, `crab_block` curling up |
| Cavendish's mech | `laser_slam` (very low) per footfall, `car_engine` servo whine while walking and turning, `laser_charge` at every attack warning, `laser_blast` beam, `car_explode` for every blast and missile impact, `laser_shot_weak` missile launches, `magic_charge` + `stone_rise` shield up, `electric_sizzle` repair loop, `shield_shatter`, `kong_roar` + engine groan as it wakes and each phase begins, then three explosions and `part_fanfare` when it's beaten |
| Finale | `electric_sizzle` hum on live shield conduits, `car_explode` + `hex_zap` when one breaks; every robot (boss copies and horde) clangs (`crab_block`) when hit and blows up (`car_explode` + `hex_zap`); `warp_in` for each horde creature and (deeper) each robot boss; `rev` + `fire_crackle` on Burn-Bot's dash (Burnout); `buzzard_screech` on Mecha-Buzzard's dive (Old Buzzard); `crab_cheer` + `kart_horn` on the crew call-in |

Not done: the Tutorial's Mortar Frog sounds (left blank in the doc) and the rows marked No.

**Scanner upgrades (11-29):** `disruptor_lock` (the Crystal Disruptor locking onto a disguised creature), `disruptor_zap` (shaking it loose) and `croak_pulse` (the Croak Pulse's croak and sonar ping), also from `polish_sfx.py`.

## Changing a sound

- **Swap it:** replace the `.wav` with any sound that has the same file name. WAV, OGG and MP3 all work; keep the name and delete the old file. Record where a downloaded sound came from in [assets.md](assets.md).
- **Change how it's generated:** edit its function in `tools/audio/make_sfx.py`, run `python3 tools/audio/make_sfx.py signal-lost/Assets/Audio/Resources/SignalLostAudio` (needs Python with numpy and scipy), and Unity re-imports the changed files.
- **Change loudness or when it plays:** volumes are the numbers passed to `Sfx.Play`/`PlayAt` in `PlayerAudio.cs`, `CreatureAudio.cs` and `SoundDirector.cs`.
- **Pick a level's ambience:** edit `SoundDirector.AmbienceFor`.
- **Add a sound from code:** `Sfx.Play("name")` for a 2D sound, `Sfx.PlayAt("name", position)` for one in the world, `Sfx.AddLoop(...)` for a loop.

## Test checklist

1. Open `Scenes/MainMenu`, press Play. Meadow ambience fades in, and buttons tick on hover and click.
2. Start the Tutorial:
   - The wake-up has a ringing tone.
   - The campfire crackles louder as you approach, the wreck's fires crackle and fizz, and the pond laps.
3. Walk, sprint and jump on grass: you hear the jump and the landing. Footsteps are switched off for now (`PlayerAudio.FootstepsEnabled`); the clips stay for later.
4. With the laser:
   - Swing twice, then slam.
   - Hold right-click: a rising hum, a ding at full charge, then a steady crackle.
   - Release: a zap, then an impact or explosion where the bolt lands.
   - Right-click again during the cooldown: a fizzle.
5. Press Q: the scanner whirs up, and its beeps are now pings. 1 (the laser) whirs it down.
6. Fight the Bucket Brothers:
   - Crabs skitter as they move and clang when hit.
   - They squeak when they go down.
   - Their claws snip when they hit you, and you grunt.
   - Eugene whimpers when it gives up.
7. Pick up scrap (slurp and clink) and the flask (item jingle). Drink: uncork, glug, "ahh". Keep drinking for hiccups and a burp, then a woozy whoosh on blackout.
8. Open the merchant's shop: cha-ching. Open and close the inventory and pause menu: pops. Turn the Sound effects and Music sliders down: sounds and ambience get quieter.
9. Die: "SIGNAL LOST" sting.

## Limitations

- These are synthesized placeholders. Burps and grunts in particular will sound better recorded by the team, as the design document suggests.
- No music yet. Ambience uses the Music slider for now.
- The Mortar Frog has only its alert chirp; its wind-up, launch and splat are still to do.
- Merchant purchases are still "coming soon". The cha-ching on spending scrap will start working once buying does.
- Not yet checked in Unity Play Mode by the author. Run the checklist above and report anything off.
