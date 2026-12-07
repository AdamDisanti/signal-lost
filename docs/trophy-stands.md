# Trophy stands: one set per level

Branch: `feature/trophy-stand`

## What changed

Each level's camp now has only as many trophy stands as the player will have earned by the end of that level. Stands from earlier levels carry over, in the style of the level they came from. The caves got a fourth stand on 11-20 for the Cave Axolotl's trophy. Before this, the tutorial had 3 stands, the desert 6, the caves 9, and the Mudlands only the 3 from the base camp.

| Level | Stands in camp | Save slots (new) | Trophies earned here | Stand style |
|---|---|---|---|---|
| Tutorial | 1 | 0 | Chief Toad's Crown | wood |
| Mudlands | 2 (5 since 12-06) | 9-12 | Clutch's Aviators, Kart Kong's Wheel, Silt's Mudstone Bead, Granny Drowse's Ember | dark bog planks, wet mud inset, rusty plate |
| Desert Dunes | 6 | 1-4 | Old Buzzard, Burnout, Sludge, Core Worm Fang | sun-bleached driftwood, brass plate |
| Crystal Caves | 10 | 5-8 | Beetles' Elytra, Shard Mole Hide, Geode Bear Claw, Cave Axolotl Gill Frond | dark cave rock, cyan crystal inset, brass plate |

**Stage order (final, 12-05):** the islands are sailed tutorial, Crystal Caves, Mudlands, desert. The caves camp shows the tutorial's stand and its own; the Mudlands camp adds the caves' rack; the desert camp has all ten. (Under the 11-22 order, which this table was written for, the Mudlands came second.) The save slots keep their numbers (the Mudlands' is still 9), so existing saves stay valid. `BaseCampBuilder.SailOrder` and `SetsUpTo(level)` decide which sets a camp shows: every island sailed before it, then its own.

The Finale has no trophies.

A level's camp shows every earlier set. The caves camp, for example, shows 1 wooden, 4 driftwood and 4 cave-rock stands.

## Layout

The stands form a full ring 7 m from the fire. They are not evenly spaced: each level's stands sit 11 degrees apart, with wide gaps between levels, so the ring shows when each trophy was earned. Angles are degrees from east, counter-clockwise (90 = north):

| Level | Angles |
|---|---|
| Tutorial | 75 (north) |
| Desert | -11, 0, 11, 22 (east) |
| Caves | 285, 296, 307, 318 (south-east) |
| Mudlands | 214, 225, 236, 247 (south-west; 12-06, when it got four stands. Clutch's single stand was at 48, north-east, and before that 250) |

Read clockwise from the north, the ring goes tutorial, Mudlands, desert, caves: the order they were earned under the 11-22 order. The final order (12-05) kept the angles, so the ring no longer reads in sailing order (open, see [design](design.md#final-stage-order-12-05)). The ring keeps clear of the tent, the caves' cave-mouth and dock paths, and the desert dock.

## Four Mudlands trophies (12-06)

Christian: the Mudlands should have four trophies like every other island. Kart Kong, Silt and Granny Drowse used to drop key items that Eugene used up building an upgrade (Kart Wheel → Mud Tires, Mudstone Bead → Shockwave Shocks, Witch Ember → Bigger Boom). Those drops are now trophies (same Ids, `kart_wheel`, `mudstone_bead`, `witch_ember`, in `Trophy.All`) named Kart Kong's Wheel, Silt's Mudstone Bead and Granny Drowse's Ember. The three upgrades no longer need a key item: each goes on Eugene's Mudlands shelves once its trophy is on a stand (`MudlandsStory.TrophyUpgrades`), with an "Eugene restocked" toast when it's placed. A boss's loot job now ends when its part is picked up and its trophy is on a stand, as in the desert and caves; the scanner points at the empty Mudlands stands while one is carried.

- The Mudlands set is 4 stands (slots 9-12) at 214-247 degrees. Clutch's aviators keep slot 9, so saves stay valid.
- `MudlandsBuilder.BuildTrophies` makes the three new trophy prefabs from the bosses' own drop meshes (`KartKong.WheelMesh`, `MudbenderOtter.BeadMesh`, `SlothWitch.EmberMesh`), about 0.6 m across.
- `StageOrderLinker.SyncStands` now also rebuilds a camp's set whose stand count changed, so **Signal Lost > Islands > Link Stage Order** updates the desert camp prefab.
- To get it: **Signal Lost > Mudlands > Build Mudlands Level** (trophy models, the Mudlands camp), then **Signal Lost > Islands > Link Stage Order** (the desert camp), then **Validate Stage Order**.

## Where the code is

All of it is in `BaseCampBuilder.AddStands(camp, StandSet)` in `Assets/Editor/BaseCampBuilder.cs`.

- `StandAngles` holds each level's angles, so the stand count per level is the length of its array.
- `FirstStandIndex(set)` gives a set's first save slot. Slots carry on from the levels before.
- Each level's builder adds its sets:
  - Tutorial: `BaseCampBuilder.Build()` (the base camp prefab).
  - Desert: `BaseCampBuilder.BuildDesert()`.
  - Caves: `CrystalCavesBuilder.BuildCampPrefab()`.
  - Mudlands: `MudlandsBuilder.BuildCamp()`.
- Other edits:
  - `DesertStory.cs`: the Core Worm Fang highlight now only lights the desert's own stands.
  - `StageSkip.cs`: skipped trophies go on stands 0-4 (the testing tool), falling back to any free one of the ten.
  - `CrystalCavesStory.cs`, `CrystalCavesBuilder.cs`, `DesertDunesStory.cs`: the validate checks now expect 9 stands in the caves and 4 in the desert's rack.

## Each level's stands take only its own trophies

A trophy has a `Level` (`CampLevel` in `CampSave.cs`), and a stand's level comes from its slot (`CampSave.LevelOfStand`: slot 0 tutorial, 1-4 desert, 5-8 caves, 9 Mudlands, 10 the finale). A stand only takes a trophy from its own level, so the desert's stands never take a caves trophy. The stand's own level is fixed by its slot, so this needs no scene rebuild. `StageSkip` uses the same rule when it has to fall back to a free stand.

## The camp save changed meaning

`CampSave` stores each trophy against a stand slot in `signal_lost_camp.json`. The slot numbers were reassigned, so an old save puts trophies on the wrong stands, or on stands that look out of place.

Everyone should clear their camp save once after pulling:

1. Close the game and Unity's Play mode.
2. Delete `%USERPROFILE%\AppData\LocalLow\Signal Lost\Signal Lost\signal_lost_camp.json`.
   Starting a New Game from the main menu also clears it.

Each boss drops its trophy again when beaten, as long as that trophy isn't already on a stand. Boss wins themselves aren't saved.

## Getting it on your own game file

1. Switch to the branch: `git fetch` then `git switch feature/trophy-stand` (or merge it into your branch).
2. Open the project in Unity and wait for it to finish compiling. There should be no red errors in the Console.
3. Check whether the rebuilt scenes and prefabs came with the branch. If `Assets/Scenes/Tutorial/Tutorial Demo.unity`, `Assets/Prefabs/Core/BaseCamp.prefab`, `DesertCamp.prefab` and `CrystalCavesCamp.prefab` changed in the pull, skip to step 5. If not, run step 4.
4. Rebuild, in this order. Back up any scene you've hand-edited first; the tutorial and Mudlands builds replace their scenes.
   1. **Signal Lost > Tutorial > Rebuild Tutorial Level** (rebuilds the base camp prefab too; or just **Signal Lost > Camp > Build Base Camp** if you only need the prefab).
   2. **Signal Lost > Desert > Install Desert Story**, then **Validate Desert Story**.
   3. **Signal Lost > Crystal Caves > Create Crystal Caves Level**, then **Install Crystal Caves Story**, then **Validate Crystal Caves Story**.
   4. **Signal Lost > Mudlands > Build Mudlands Level**. Run this after the caves step: it needs the Crystal Caves materials.
5. Clear your camp save (see above).

## Checking it worked

- Walk to the camp in each level and count the stands (final order, since 12-06): 1 in the tutorial, 5 in the caves, 9 in the Mudlands, 13 in the desert. All should be empty after clearing the save.
- Each level's stands should match their style, and the groups should be clearly apart round the ring.
- Beat a boss, pick up its trophy and place it. It should sit on a stand from that level's group.
- Both Validate menu items should pass with no errors.

## Hover pop-ups (12-06)

Adam asked for this in every level: look at a trophy on a stand and a small card under the crosshair says what it is, where it was won, and a witty line to remember the fight by.

- **When it shows:** the crosshair rests on a stand that has a trophy, from up to 8 m away (the E reach is 3 m). It fades in, and fades out when you look away. Walls block it, and menus hide it. Empty stands show nothing; they keep their "E  Place ..." prompt.
- **What it says:** the trophy's name in gold, "Won from ..." in grey, then its line in quotes. The words live with each trophy in `Trophy.All` (`From` and `Line`).
- **The code:**
  - `PlayerInteractor.Admiring` finds the stand. It uses a thin sphere cast, because the trophy models have no colliders, so the ray finds the stand under them.
  - `GameHud.UpdateTrophyCard` shows the card.
- **The desert's names:** the three job trophies were named after the old Chop Shop bosses. They now name the bosses that drop them: Briarwing's Tail Feathers, Cindermaw's Thorn Crest and Pitchclaw's Stinger. Their Ids are unchanged, so saves still load. The prefabs' inner object names are still the old ones; nothing shows them.

| Trophy | Won from | Line |
| --- | --- | --- |
| Chief Toad's Crown | the Chief Toad, Crash Meadow's pond | He ruled one pond and a few dozen frogs. Now you've got the crown and rule nothing at all. Classic coup. |
| The Beetles' Elytra | the Beetles, the Crystal Caves (job 1) | Three beetles, one shell left between them. They never did agree on who got the window seat. |
| Shard Mole Hide | the Shard Mole, the Crystal Caves (job 2) | Spent its whole life digging. You'd think it would've seen you coming. You'd be wrong: moles. |
| Geode Bear Claw | the Geode Bear, the Crystal Caves (job 3) | Rough on the outside, sparkly on the inside. The claw too. Mostly the claw. |
| Cave Axolotl Gill Frond | the Cave Axolotl, the deep chamber | It smiled the whole fight. Still smiling, in a way. Keep it damp and don't make eye contact. |
| Clutch's Aviators | Clutch McCheddar, the Mudlands roadhouse | Clutch never took them off. Not at night, not indoors, not in the bath. Especially not in the bath. |
| Briarwing's Tail Feathers | Briarwing, the Thorn Wyvern of the Wreck Field | Thorns at one end, feathers at the other. You went home with the friendly end. Still laid the best eggs on the island. |
| Cindermaw's Thorn Crest | Cindermaw, the Ash Drake of the Mesa Pass | Still warm. Lost the race and the crest in one afternoon. Don't rest your drink on it; ask the last guy who did. |
| Pitchclaw's Stinger | Pitchclaw, the Oilstone Scorpion of the Buried Hull | Drips oil if you so much as look at it. Fits right in with the rest of the ship. |
| Core Worm Fang | the Core Worm, under the dunes | It ate half a desert to get that big, and it still couldn't swallow you. Must be the scotch. Nobody wants that aftertaste. |
| Cavendish's White Flag | Cavendish (and his mech), the Wasteland | The only thing he ever truly surrendered. Smells of capybara, engine grease and betrayal. Hand wash only. |

Checked with `tools/unity/TrophyHoverSmoke.cs`: a batch Play mode run in a disposable copy of the project. In the caves camp, it puts the crown on the tutorial stand and aims the view at it from 4 m. It checks the card's three lines, that nothing shows from 12 m or on an empty stand, and that every trophy has both lines.

## The finale's stand (12-06)

Beating Cavendish earns an eleventh trophy, **Cavendish's White Flag** (`cavendish_white_flag`, level `CampLevel.Finale`, slot `CampSave.FinaleStand` = 13; it was 10 until the Mudlands took slots 9-12 on 12-06).

- **There is no Wasteland camp in a scene.** The ending's timelapse puts one up: `FinaleEnding` instantiates the desert camp prefab (`FinaleEncounter.campPrefab`, set in `Wasteland.unity`) where the ruined camp's fire pit is. It adds the eleventh stand at runtime by copying the tutorial stand and calling `TrophyStand.Configure(10)`, at 100° and 7 m from the fire.
- **Eugene hands over the flag after the timelapse.** The player sets it on the new stand, which gates the goodbyes.
- **The model** is built by **Signal Lost > Finale > Build Cavendish's Flag Trophy** (`Assets/Editor/FinaleTrophyBuilder.cs`): a brass base, a leaning pole and a three-panel cloth with a scorched corner. It is saved to `Resources/SignalLost/Trophies/cavendish_white_flag.prefab`, and its materials go to `Prefabs/Items/Trophies/Materials`.
- **Slot 13 (was 10) is outside the camps' builders.** No level builder makes a stand for it, so it never shows in an island camp.

## Adding a trophy later

1. Append it to `Trophy.All` in `Assets/Scripts/Progression/CampSave.cs`, with its `From` and `Line` for the hover pop-up. Never reuse an Id: the save file stores them.
2. Add its angle to that level's array in `StandAngles` in `BaseCampBuilder.cs`. Later levels' slot numbers shift, so clear saves after.
3. Set its `Level` in `Trophy.All`, and make `LevelOfStand` match its stand set.
4. Rebuild the camps for that level and every level after it.

## Placing any time (12-07)

Since Adam's round-3 playtest, picking a trophy up is enough for the story to carry on. It goes on a stand whenever the player is back at camp; Cavendish reminds them the first time, and the boat won't sail while one is still in the pockets. See [Cavendish's radio](cavendish-radio.md).
