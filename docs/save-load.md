# Save and load

Three save slots, autosaves as you play, and manual saves from the pause menu anywhere outside combat (Christian, 10-24). On 12-07 it was rebuilt on top of the full game: every island saves **exactly where you are, mid-quest**, and **the pockets go with you on the boat** to the next island (Christian's choices, 12-07).

## How it plays

- **Title screen:**
  - **New Game** opens the three slots. Pick an empty slot, or click a used one twice to erase it and start over there. The Prologue plays, then Crash Meadow.
  - **Continue** loads the most recent save. The note beside it shows the island and quest ("Crystal Caves: Job 2").
  - **Load Game** (under Continue) opens the slots to pick any save. Each slot shows the island, the quest, time played over the whole run, and when it was saved.
- **Autosave** writes to the game's slot when the quest moves on, after every purchase, after picking up gear, a trophy picked up or set on a stand, a ship part picked up, and on arriving on a new island. A small "Autosaved (slot N)" note fades in at the bottom right. An autosave that falls at a moment that can't be saved (a fight, a cutscene, the timed course) waits until it can.
- **Pause menu > Save Game** opens the slots. Saving into the game's own slot is one click; saving over a different save needs a second click.
- **Loading** shows a black loading screen while the island is put back together, then the mechanic comes to where they saved ("Mmh... must've dozed off.").
- **Sailing on:** gear, scrap, upgrades, supplies and key items come along to the next island. Health is topped up after the crossing. (Drinks wear off on the way.)

## When you can't save (the pause menu says why)

On every island:
- loading, sailing, knocked out, a cutscene or a "how it works" pop-up, a conversation;
- in the car (Drunk Driving) or chugging for it; when the mechanic isn't in control (a boss entrance, being carried off);
- in mid-air;
- in a fight: an enemy has you inside its fight radius, a boss bar is up, or combat touched you (or a creature near you) in the last 6 seconds.

Per island:

| Island | Also not while |
| --- | --- |
| Crash Meadow | the opening, the Chief Toad's rise, the crab's cousins ambushing |
| Crystal Caves | the Cave Axolotl's entrance or fight |
| Mudlands | a boss's entrance or fight, the Practical's timed course once the clock is running |
| Desert Dunes | the breakfast and Briarwing's snatch, cooking, the timed Skimmer repair, on the Skimmer, while the pest count runs, Cindermaw's entrance and fight, a gauntlet's waves, anywhere in the Core Worm's lair (the fight, the loot down there, the cave-in, the climb out) |
| Wasteland | the final fight and the ending (it saves on the way to the fight) |

## What a save remembers

Everything below is kept on every island by `SaveLevel` (Scripts/SaveLoad); the island's story adds its own step.

| Kept | Where |
| --- | --- |
| Where you stood and faced, where you'd respawn | `SaveLevel` |
| Health, drinks and how long until the current one wears off | `SaveGame.RestorePlayerState` |
| Gear, scrap, upgrades, supplies, key items (trophies carried, the permit, the knuckles, the Skimmer keycard...) | `PlayerInventory.Restore` |
| Ship parts, main parts, cleared and unlocked stages | `ShipPartDrop`, `StageProgress` |
| The camp: trophies on stands, the propeller hat, the once-per-run prompts | `CampSave` (each slot has its own copy) |
| The run's flags: the permit, the knuckles' tiers, the Mudlands' steps and shelves | `MudlandsProgress` |
| The Skimmer bought from Eugene, the "how it works" pop-ups already seen, time played | `KartGarage`, `MechanicBriefing`, `SaveRuntime` |
| Quest tasks done (eggs, crystals, nodes, leaks, the forge), cracked stones punched, anything smashed (barricades, the still, the log jam, the dam, lantern poles, barrels, crates), the Mudlands' crowds (which have sprung up, which creatures in them are beaten: a lantern's lamplighters stay beaten) | `WorldSave` (by each thing's place in the scene) |
| Scrap and trophies lying on the ground, where they lay | `SaveGame.RestoreDroppedScrap`, `WorldSave.RestoreLying` |
| The story's step and the progress inside it | each story's `.Save.cs` |

Inside a step, per island:
- **Crash Meadow:** which Bucket Brothers are down, whether the big crab gave up, how many frogs are beaten, whether the cooling system was handed over. (As before, 10-24.)
- **Crystal Caves:** the job, the parts handed to Cavendish, the loot jobs' ticks, which Beetles are already down.
- **Mudlands:** the step (already a flag), the gongs rung (the Spirit Road comes back up), the Practical's course time, the loot of the boss just beaten. Beaten bosses stay gone, their parts sit on Cavendish's safe-keeping pile, the hex lanterns are on the roofs, the roadhouse gate is open, the warm lanterns are lit.
- **Desert Dunes:** the act and job, the loot jobs' ticks, the Skimmer parts salvaged, the repair's grade, the pests counted (after a call-off), where the Skimmer was left. After Cindermaw the Skimmer lies wrecked and the lava is crusted over; after the Core Worm its lair has caved in (the cave-in is played back fast behind the loading screen, so the rubble lies exactly as it falls).
- **Wasteland:** where you stood on the way to the fight.

Not kept: wounded enemies' health (they heal when you leave them), fodder roaming outside the Mudlands' crowds (it wanders back), the merchant's anger. A ship part dropped but never picked up comes back in the pockets (its boss can't drop it again).

## Files

Save and load stays out of everyone else's scripts as far as it can (10-27): each script it needs to read or restore is a `partial` class, with the save-only half in `Scripts/SaveLoad/`.

- Slots: `signal_lost_save_1.json` to `_3.json` in the game's data folder (`Application.persistentDataPath`). Plain JSON; `SaveData.version` is 2.
- `Progression/SaveGame.cs`: `SaveData` (what a slot holds), `ISaveableLevel`, `SaveGame` (slots, autosaves, New Game, loading).
- `SaveLoad/SaveLevel.cs`: what every island shares (can it save, capture, autosaves, the loading screen and putting the save back).
- `SaveLoad/SaveRuntime.cs`: lives for the whole run: the pockets on the boat, time played, the combat clock.
- `SaveLoad/WorldSave.cs`: tasks done, stones punched, things smashed, trophies lying.
- `SaveLoad/*Story.Save.cs` and `FinaleEncounter.Save.cs`: each island's own part.
- `SaveLoad/*.Save.cs` (the rest): quiet "already done" restores for the pieces (`QuestTask.RestoreDone`, `PunchPost.RestoreBroken`, `Destructible.RestoreBroken`, `SpiritGong.RestoreRung`, `MudBossEncounter.RestoreDefeated`, `AxolotlLair.RestoreCleared`, `DesertStageExit.RestoreCleared`, `PitCrewTryout.RestoreBuilt`...).
- `Enemies/Common/CombatCheck.cs`, `UI/SaveSlotPanel.cs`, `UI/SaveIndicator.cs`.
- `SaveLoad/SaveSelfTest.cs` + `SaveLoad/Editor/SaveSelfTestMenu.cs`: the self-test (below).

### What changed in other people's scripts

None of it changes how the game plays without a save:
- The word `partial` on the classes above (and on `Health`, `ShipPartDrop`, `FrogWaves`, `PlayerInventory`, `MerchantCrab`, `PlayerFlask`, `PlayerGear`, `CampSave`, `StageProgress`, `ChiefToadEncounter`, `TutorialRunTimer`, `MainMenuScreen`, `PauseMenu`, `MechanicBriefing`, `DesertMiniBoss`, `EngineCorePickup`, `TrackWaves`).
- One line each: `TutorialStory.Start` (`if (LoadSaveInstead()) return;`), the end of `CavesStory.Start`, `MudlandsStory.Start` and `DesertStory.Start` (`AttachSave();`), the end of `FinaleEncounter.Start` (`SaveLevel.Attach(this);`), `PauseMenu.Save` (`if (SaveFromMenu()) return;`), the end of `MainMenuScreen.Build` (`AddSaveMenu(root);`), and `StageSkip.ResetTo` (the developer menu's jumps don't carry the pockets along; `DevLoadout` fills them).

If you rename a private field or method that a `.Save.cs` file uses, Unity shows a compile error pointing at that file; fix the name there (or ask Christian). If a story gains a step, add it to its `.Save.cs` (`Restore` and `CanSaveStep`).

## The self-test

**Signal Lost > Debug > Save Load Self-Test (whole game)** enters Play mode and, using the developer menu's jumps, goes to the start of every quest on every island (and to one task done inside it), saves to slot 3, loads it, and checks the game came back the same: scene, step, quest tracker, position, health, pockets, parts, stages, flags, trophies and the world. It also sails from Crash Meadow to the Crystal Caves and checks the pockets came along. It takes a while (the developer menu plays the quests through). The report goes to the Console and `save-selftest.txt` in the game's data folder. Your own slots and camp save are put back afterwards. "(this island)" does the open island only.

## Test checklist (by hand)

1. Title screen with no saves: Continue and Load Game are greyed out, the note reads "(no save yet)".
2. New Game > slot 1: the Prologue, then the crash; "Autosaved (slot 1)" after the opening. Find a tool, save from the pause menu, quit to the title, Continue: you're where you saved, the tool in hand and gone from the wreck.
3. Crash Meadow: the crab fight (beat four cousins, get clear, save, load: six left), the frogs (into wave 2, save, load: 7 / 20).
4. Finish Crash Meadow and sail: in the caves, Tab: the same scrap and upgrades as before the boat.
5. Crystal Caves: socket one crystal, save, load: it's still socketed and the count reads 1 / 3. Beat the Beetles partly, run clear, save, load: only the ones standing come back.
6. Mudlands: ring gong I, save, load: the first road section is up and the next to ring is II. Beat Kart Kong, save before picking up the wheel, load: it lies where it fell.
7. Desert: salvage three Skimmer parts, save, load: 3 / 8 on the tarp. After the Core Worm, load a save from the homecoming: the lair has caved in, the way out is open.
8. Try to save in a fight, mid-jump, in the car, during a conversation and during a cutscene: each is refused with a reason.
9. Pause > Save Game, then Esc: the slots close and the pause menu stays open.
