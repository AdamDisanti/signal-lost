# Developer menu

A testing tool for playtests (Adam, 12-06): a table of contents of the whole game in **Settings > Developer**, on the title screen and in the pause menu. Pick any island or quest and the game takes you there with everything before it done, as if you'd played through.

Back to [Project](hubs/Project.md). Related: [playtest](playtest.md), [shared player, HUD and menus](core-player.md#testing-tools), [design](design.md#developer-menu-12-06).

## Using it

1. Press **Esc** (or open **Settings** on the title screen) and choose the **Developer** tab.
2. Pick an island on the left. Its quests are listed on the right:
   - Finished quests show **[x]**.
   - The quest you're on is outlined and marked *(now)*.
3. Choose **From the start** on the first quest, or **Go** on any later one.
4. The **Desert Dunes** list ends with two **Boss skip** rows: **Skip** puts you straight in front of Briarwing or Pitchclaw, everything before it done and its gauntlet cleared. They need you to be in an island already, not on the title screen.

The buttons underneath:

| Button | What it does |
| --- | --- |
| **Complete current quest** | Plays the quest you're on through for you, and stops when the next one is ready. |
| **God mode** | On or off. While it's on, you take no damage, your hits do 9999, and you fly and pass through walls (Space up, C down, Shift fast). This was the End key. |
| **< Previous island / Next island >** | The start of the island before or after this one. This was the arrow keys. |

The old testing keys (End, the left and right arrows, the desert's `]`, and Page Up / Page Down for the desert bosses) are gone, so players can't set them off by accident. Holding **Space** still skips a cutscene.

## What a jump does

### To an island ("From the start")

- **Everything before the island counts as played.** Earlier stages are cleared, their ship parts recovered, their trophies set on the camp stands, the knuckle tiers earned and the Learner's Permit kept.
- **Everything after it is forgotten.** Going back to an earlier island undoes the later islands' progress, including their trophies on the stands.
- **You arrive the way playing would bring you:** by boat to the arrival dock, with the crew putting up camp. Crash Meadow starts with its opening cutscene instead.
- **Your pockets** hold what you'd have after the earlier islands ("shop-complete"):
  - every upgrade sold on the islands already passed, at its top tier (bought in order, so tiers and key-item trade-ins work as in the shop);
  - the key items those islands give;
  - two of each supply, and a little spare scrap.

  The island you land on gives nothing of its own: its shop is yours to try. The Wasteland keeps its own playtest loadout (everything).

### To a quest ("Go")

- **Each quest starts with its quest-giver ready to hand it over,** so you still hear the briefing and see its cutscenes. You're stood in front of them. The Wasteland's phases start inside the arena.
- **The quests before it are played for you** behind a black screen (it says which one it's on), through the game's own code. Conversations are taken as heard and tasks done. Bosses are brought down for real, so their trophies, parts, loot and drops happen as usual. Loot is picked up and trophies go on the stands. Map changes happen as they would: the dam breaks, the Spirit Road rises, the crab moves into camp, Clutch's roadhouse gate opens.
- **A later quest on the island you're on** carries on from where you are, keeping your pockets. An earlier quest, or one on another island, reloads the island first.

It takes a little while: the game runs at 2.5x speed during the fast-forward. In the batch test, a whole island took 6-36 seconds after loading: Crash Meadow 8, the caves 11, the Mudlands 21, the desert 36, the Wasteland 6.

### The last quest on Crash Meadow

"Set Sail" ends when you board the boat, and the tutorial has no stage after it. So a fast-forward to the end of Crash Meadow stops with Set Sail ready. **Complete current quest** on it boards the boat and sails to the Crystal Caves, as playing would. As after any voyage, the pockets don't come with you yet (that's the save system's job). For the menu's loadout, use **From the start** on the Crystal Caves instead.

## The table of contents

| # | Island | Quests |
| --- | --- | --- |
| 1 | Crash Meadow | The crash (opening); Salvage Run; The Big Crab; Bucket & Barter; Pond Life; The Chief Toad; Trophy Night; Set Sail |
| 2 | Crystal Caves | Knuckle Down; Job 1: the Beetles; Job 2: the Shard Mole; Job 3: the Geode Bear; The Deep Chamber: the Cave Axolotl; All Packed |
| 3 | Mudlands | The Written Test; The Practical; Kart Kong; Three Gongs; Break the Dam; Master Silt; Lights Out; Hex Lanterns; Granny Drowse; Clutch McCheddar; Safe Keeping |
| 4 | Desert Dunes | Breakfast Run; The Fry-Up (and Briarwing); Smoke over the Ruins; Smoke Him Out: Cindermaw; Pitchclaw; The Core Worm; Safe Keeping |
| 5 | Wasteland | Showdown (intro); Phase 1; First shield: the motes; Phase 2; Second shield: the light beam; Phase 3 and the last stand; The ending |

A jump to a shield in the final fight shows that shield's instruction pop-up again, since the fast-forward skipped its first appearance.

## Where the code is

All in `Assets/Scripts/DevTools/`:

| File | What it is |
| --- | --- |
| `DevMenuPage.cs` | The Developer tab (built by `SettingsPanel`). |
| `DevJump.cs` | The jumps. It survives scene loads and shows the black fast-forward screen. |
| `DevQuestLine.cs` | One island's quests and how to play the current one through. One adapter per island: `TutorialQuests`, `CavesQuests`, `MudlandsQuests`, `DesertQuests`, `FinaleQuests`. |
| `DevAutoplay.cs` | What the adapters share: moving the player, bringing a boss down, picking up loot, placing trophies. |
| `DevLoadout.cs` | The shop-complete pockets. |

Elsewhere:

- `IslandVoyage.BeginArrival` plays only the arrival half of a voyage.
- `StageSkip.ResetTo` does the "before counts, after is forgotten" step.
- Each story has a `CompleteCurrentForTests` (the tutorial, caves and Mudlands ones are new or extended) that finishes a step through its own methods. Small helpers were added for the fast-forward:
  - `MerchantCrab.SettleForTests`, `FrogWaves.FinishForTests`, `FinaleEncounter.FinishRepairForTests`;
  - `MudBossEncounter.SkipEntrance`;
  - public `Display` on dropped parts.

Two game fixes came out of testing the fast-forward:

- **Clutch:** his death fall turned the bike's rear fan, which goes with the landing gear. Picking the gear up during the fall (about 3 s) threw an error. The fan is now skipped if it's gone.
- **The Mudlands' test helper:** the hex lanterns flare up one at a time. It now smashes only the lit ones and gets the rest on the next call.

**Adding a quest or a step:** keep the adapter's `Current` mapping in step with the story's stages. A new boss usually needs nothing, because `DevAutoplay.Kill` brings down anything with a `Health`.

## Testing

`tools/unity/DevMenuSmoke.cs` (copy it into a disposable project under the system temp folder, then run `-executeMethod DevMenuSmoke.Start`). It:

1. builds the Developer tab;
2. fast-forwards each island to its end, checking the loadout, parts, trophies and stage clears;
3. starts the Mudlands by boat;
4. jumps back to Crash Meadow and checks the later progress is gone.

`-devMenuOnly <island>` runs one island.
