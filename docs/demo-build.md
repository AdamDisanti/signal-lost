# Demo build

The playable demo (meeting notes 10-23): it starts on the title screen, and New Game plays the **Tutorial Demo** (`Scenes/Tutorial/Tutorial Demo.unity`) from the crash to the Chief Toad and the "Thanks for playing" card. Only those two scenes are in the build.

## Build it

In Unity 6000.6.2f1, **Signal Lost > Build**:

| Menu item | Output (in `signal-lost/Builds/`, git-ignored) | Needs |
| --- | --- | --- |
| **Mac Demo** | `Mac/Signal Lost Demo.app` and `SignalLostDemo-Mac.zip` | Mac Build Support (installed with the Mac editor) |
| **Windows Demo (.exe)** | `Windows/Signal Lost Demo.exe` (with its `_Data` folder) and `SignalLostDemo-Windows.zip` | **Windows Build Support (Mono)** for 6000.6.2f1: Unity Hub > Installs > 6000.6.2f1 > Add modules |

Batch builds: `Unity -batchmode -quit -projectPath signal-lost -executeMethod SignalLost.Editor.DemoBuild.WindowsBatch` (or `MacBatch`). Without the module, the Windows build stops with a message saying which module to add.

Share the zip. Testers unzip it and run `Signal Lost Demo.exe` (Windows) or `Signal Lost Demo.app` (Mac). Builds are unsigned, so Windows SmartScreen asks to "Run anyway", and on a Mac the first launch needs right-click > Open.

Ask testers to send back `tutorial-times.csv` after finishing the demo. It holds their completion times, and the end card shows where it is (see [tutorial](tutorial.md#completion-time-playtest-metric)).

The build script (`Editor/DemoBuild.cs`) also sets the product name ("Signal Lost"), version (0.1.0-demo), app id (com.signallost.demo) and a resizable full-screen window.

## The full game, for team playtests (12-06)

**Signal Lost > Build** also has a full-game build:

| Menu item | Output (in `signal-lost/Builds/`) | Batch method |
| --- | --- | --- |
| **Mac Full Game (playtest)** | `MacFull/Signal Lost Playtest.app` and `SignalLostPlaytest-Mac.zip` | `SignalLost.Editor.DemoBuild.MacFullGameBatch` |
| **Windows Full Game (playtest, .exe)** | `WindowsFull/Signal Lost Playtest.exe` and `SignalLostPlaytest-Windows.zip` | `SignalLost.Editor.DemoBuild.WindowsFullGameBatch` |

It holds the title screen and every island in story order: the tutorial meadow, the Crystal Caves, the Mudlands, the Desert Dunes and the Wasteland. The version is `0.2.0-playtest`. The boats sail between the islands, and the testing tools stay in the build. Both builds need the same Unity modules as the demo. How the team uses the build is in [playtest](playtest.md).

## The release: Signal Lost Beta 1.0 (12-07)

The build handed in for the course, and the repo's latest GitHub release. **Signal Lost > Build**:

| Menu item | Output (in `signal-lost/Builds/`) | Batch method |
| --- | --- | --- |
| **Windows Beta 1.0 (release, .exe)** | `WindowsRelease/Signal Lost.exe` and `SignalLost-Beta1.0-Windows-x64.zip` | `SignalLost.Editor.DemoBuild.WindowsReleaseBatch` |
| **Mac Beta 1.0 (release)** | `MacRelease/Signal Lost.app` and `SignalLost-Beta1.0-Mac.zip` | `SignalLost.Editor.DemoBuild.MacReleaseBatch` |

- **Contents:** the full game, with the same scenes as the playtest build. Version `1.0.0-beta`. The developer menu stays in, so the grader can skip ahead.
- **README:** each zip holds a `README.txt` made from [tools/release/README.txt](../tools/release/README.txt). It covers how to start the game, the controls, where the developer menu is, known bugs, save data, and third-party items and licenses. Set `SIGNAL_LOST_REVISION` to the commit hash before a batch build, and the README names it.
- **The Prologue (12-07):** the full-game scene list was missing `Scenes/Prologue.unity`. A built game silently skipped the opening and went straight to Crash Meadow; the editor never showed it. It is in the list now.

## Mac: Apple silicon or universal

Mac builds are universal (Apple silicon and Intel) when Burst's `llvm-lipo` tool can run. On this machine's Unity install it shipped without its executable bit, so builds are **Apple silicon only** (the Console says so). To get universal builds, run once:

```
chmod +x /Applications/Unity/Hub/Editor/6000.6.2f1/Unity.app/Contents/Resources/Burst/Client/bcl/hostmac/llvm-lipo
```

## What a playthrough looks like

Title screen (looping menu music) > New Game > the full [tutorial](tutorial.md), ending with the Chief Toad, his crown on the camp's trophy stand, Cavendish's wrap-up and the end card (Keep Exploring / Main Menu). New Game clears the camp's saved trophies.
