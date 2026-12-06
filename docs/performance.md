# Performance

The 12-05 optimisation pass, after Lawson reported stuttering, freezes and an uneven frame rate once the desert work was merged into main. This page covers what was measured, what was fixed, and what is still unmeasured.

## What was wrong

- **The HUD made about 550 KB of garbage every frame.** `GameHud.Update` rebuilt every label's text each frame, including the key hints, which asked `KeyBindings` to format the bound key names again every time. At 60 fps that is about 33 MB of garbage a second. The garbage collector had to run every second or so, and each run stalled the game. This was the stutter, and the HUD is in every scene, so every stage had it.
- **No frame cap and no VSync anywhere.** The game ran as fast as it could, so the frame time swung with whatever was on screen. That is the uneven frame rate.
- **Smaller costs:**
  - The player's audio searched the whole scene for laser bolts every frame.
  - The scanner searched the whole scene for enemy signals three times per scan.
  - The sound director searched for every particle system and water surface every scan.
  - The Core Worm rebuilt its whole body mesh every frame, even when it was buried and still.

## What was changed

| Area | Change |
| --- | --- |
| `UI/GameHud.cs` | A label's text is rebuilt only when what it shows changes (health, flask, hand, charge, scrap counts, target name). |
| `Core/KeyBindings.cs` | Key names and hints are cached. A `Version` number goes up when bindings are rebound, so the HUD knows to redraw its hints. |
| `Combat/LaserBolt.cs`, `Audio/PlayerAudio.cs` | Live bolts keep themselves in a list (`LaserBolt.Live`). The audio reads it instead of searching the scene. |
| `Scanner/EnemySignalSource.cs`, `Scanner/ScannerController.cs` | The same list pattern for enemy signals (`EnemySignalSource.Live`). The scanner's three searches use it. |
| `Audio/SoundDirector.cs` | The particle-system and water search runs on every fourth scan (about every 12 s) after the first 6 seconds. Fires and menu buttons are still found on every scan, so new menus are never silent. |
| `Enemies/Desert/Boss/Coreworm.cs` | Outside the fight, the body mesh is rebuilt only when the head or its trail moves. In the fight it still rebuilds every frame, because the glowing veins pulse with time. |
| `ProjectSettings/QualitySettings.asset` | The PC quality level has VSync on (one sync per screen refresh). |

## Measured (CPU, in batch mode)

These numbers come from a copy-only probe that loads each scene in Play mode, waits for it to settle, then records 600 frames and 12 seconds of profiler data. Batch mode draws nothing to a screen, so these are CPU numbers only.

| Scene | Before: median frame | Before: garbage per frame | After: median frame | After: garbage per frame |
| --- | --- | --- | --- | --- |
| Desert, at the spawn | 2.7 ms (p99 9.3) | 550 KB | 0.5 ms (p99 0.8) | 0.1 KB |
| Desert, Cindermaw's kart fight (283 lava pools, voxel smoke) | not measured | | 1.1 ms (p99 3.2) | 0.2 KB |
| Mudlands | not measured | | 1.0 ms (p99 1.4) | 0.3 KB |
| Crystal Caves | not measured | | 1.4 ms (p99 2.6) | 0.1 KB |
| Tutorial Demo | not measured | | 0.5 ms (p99 0.7) | 0.1 KB |

- In the desert, `GameHud.Update` went from 1.46 ms and 551 KB a frame (peaks of 6.6 ms when the garbage collector ran) to 0.01 ms and nothing. `Coreworm.LateUpdate` went from 0.85 ms to 0.01 ms outside the fight.
- The first probe crashed in the other scenes, so only the desert spawn has a "before" number. The HUD fix applies in every scene.
- Every run shows one long frame (100–500 ms) when the measurement starts. It never came back in the 12 seconds of profiling (the worst profiled frames were 2–4 ms), so it is most likely the probe starting up, not the game.
- The most costly script in the Cindermaw fight is now `CindermawInferno.Update` at 0.15 ms.

## Not measured: the GPU

Batch mode cannot measure drawing cost. Possible GPU costs, none of them changed:

- **Shadows:** 1,368 shadow casters in the desert and 5,028 in the Crystal Caves, with 4 shadow cascades, soft shadows and a 50 m shadow distance (`PC_RPAsset`).
- **Lights:** 91 point lights in the Crystal Caves. The point lights cast no shadows, and Forward+ handles many lights well.
- **Cindermaw's fight:** 481,000 triangles, the voxel smoke's large cube particles, and 283 lava pools.

If the game still stutters on a real screen, run the Unity Profiler in the editor (GPU module) or in a development build, in the Crystal Caves and in Cindermaw's fight. If shadows are the cost, use 2 cascades or a shorter shadow distance on the PC asset.

## How to measure again

The probe is copy-only (`PerfProbe.cs`, kept beside `DesertAct2Smoke.cs` in the disposable `%TEMP%` copy's `Assets/Editor/Smoke`; it is not in the project). It reads `PERF_SCENE`, `PERF_OUT`, and `PERF_STAGE`. `PERF_STAGE=Cindermaw` skips to the kart fight and waits for the lava flood. Run it with `-batchmode -executeMethod PerfProbe.Start` and no `-quit`.

In the editor, use **Window > Analysis > Profiler** with Deep Profile off. **GC Alloc** in the CPU module's hierarchy view shows garbage per script.

## Rules for new code

- Don't build strings in `Update` for a label that hasn't changed. Keep the last value and compare it.
- Don't call `FindObjectsByType` or `FindAnyObjectByType` in `Update`. Cache the result, or keep a static list that objects join in `OnEnable` and leave in `OnDisable`, as `LaserBolt.Live` and `EnemySignalSource.Live` do. Clear the list on `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`.
- Don't rebuild meshes every frame if nothing has moved.
