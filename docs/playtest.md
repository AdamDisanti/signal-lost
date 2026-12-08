# Full-game playtest

From 12-06 the whole game is on `main` and can be played start to finish: the title screen, the crash, the four islands in story order, the final boss, and the ending.

Back to [Project](hubs/Project.md). Build details are in [demo build](demo-build.md#the-full-game-for-team-playtests-12-06).

## Getting the game

Play it in the Unity editor:

1. Pull `main`.
2. Open `signal-lost/` in Unity 6000.6.2f1.
3. Open `Scenes/MainMenu.unity` and press Play.
4. Choose New Game.

Every island is in Build Settings, so the boats load each next scene in the editor, just as they would in a build. After the Chief Toad, the tutorial sends you to the boat. The "Thanks for playing" card only appears in the two-scene demo build. The ending returns to the title screen.

You can also press Play in any island's scene to start there. A build isn't needed yet; if you do want one, see [demo build](demo-build.md#the-full-game-for-team-playtests-12-06).

## The route

| # | Island | Scene | Ends with | Docs |
| --- | --- | --- | --- | --- |
| 1 | Crash Meadow (tutorial) | `Scenes/Tutorial/Tutorial Demo.unity` | The Chief Toad; the boat to the caves | [tutorial](tutorial.md) |
| 2 | Crystal Caves | `Scenes/Large Areas/CrystalCaves.unity` | Knuckle Down (the Gaussian Brass Knuckles, tier I), then the Cave Axolotl and its Flight Control Module | [Crystal Caves](crystal-caves.md), [Knuckle Down](caves-knuckle-quest.md) |
| 3 | Mudlands | `Scenes/Large Areas/Mudlands.unity` | Three quest lines and their bosses (Kart Kong, Silt the Mudbender, the Sloth Witch, Clutch McCheddar); Drunk Driving | [Mudlands](mudlands.md) |
| 4 | Desert Dunes | `Scenes/Large Areas/DesertDunes.unity` | Act 2 and Cindermaw, then the Core Worm and the Engine Core | [desert revamp](desert-revamp.md), [desert boss](desert-boss.md) |
| 5 | Wasteland | `Scenes/Large Areas/Wasteland.unity` | Cavendish's mech, then the [ending](cutscenes.md#the-ending) | [final boss](final-boss.md) |

You sail between islands from each camp's dock once its stage is cleared.

## Testing tools

These are on the **Developer** tab of Settings (Esc, then Settings; or Settings on the title screen). They work in the editor and in the playtest build. Please say in your report if you used one.

| Tool | What it does |
| --- | --- |
| **Islands and quests** | A table of contents of the game. **From the start** on an island's first quest sails you there (Crash Meadow plays its opening); **Go** on a later quest plays everything before it for you and stands you in front of its quest-giver. Your pockets get what playing through would have given you. See the [developer menu](dev-menu.md). |
| **Complete current quest** | Plays the quest you're on through for you. |
| **God mode** | You take no damage, your hits do 9999, and you fly and pass through walls (Space up, C down). |
| **Previous / Next island** | The start of the island before or after this one. |
| **Hold Space** | Skip a cutscene (to its next choice, or its end). This one is still a key. |

The old testing keys (End, the arrow keys, `]`) were removed on 12-06.

Upgrades and pockets still don't carry over when you sail between islands normally, because there is no save system yet. Jumping with the developer menu fills them in.

## What to look at

- **Flow:** can you get from each island to the next without getting stuck? Note anywhere you didn't know what to do.
- **Difficulty:** deaths per boss, and anything that felt unfair or too easy. The final boss is meant to be hard (a new player should expect a handful of deaths).
- **New since 12-06:**
  - The crash opening and the boss intro are now drone-footage [cutscenes](cutscenes.md).
  - The ending has a spare / execute choice. Please play both.
  - The compass at the top of the screen.
  - The Sand Worm's grab (mash left click to escape).
  - The last stand beam.
  - The Wasteland's new ground and landmarks.
- **Performance:** stutters, freezes or low frame rates, with the island and what was happening. See [performance](performance.md).

## Reporting

Open a GitHub issue for each problem. Include:

- the island and roughly where;
- what you did, what you expected and what happened;
- a screenshot or clip if you can;
- whether you used a testing tool.

After the tutorial, send `tutorial-times.csv` too (the end card shows where it is).

## Known issues

- The ending rolls the credits ("Developed by" with the team, the school and course, the cast and tools; any key skips), then "Thanks for playing"; any key returns to the title screen.
- The ending's cockpit shot shows the mechanic standing on the ship's hull, because the ship has no interior.
- There is no music in the cutscenes yet.
- No save system: quitting loses progress, and upgrades don't carry between islands when you sail. The developer menu's jumps fill them in.
