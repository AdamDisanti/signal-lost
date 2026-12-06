# Desert / Dunes level (prototype)

First biome after the tutorial, built from the design document's level description: **"open terrain with scattered wreckage"**, mechanical focus on **open exploration**, three mini encounters before the boss, the **Technology-Enhanced Hermit Crab** boss and the **Engine Core** reward. Owner: Nicole (environment art). Everything is low-poly placeholder art made from generated meshes, with no imported asset packs.

## Create the level

Open the `signal-lost/` project, then choose **Signal Lost → Create Desert Dunes Level**. It creates:

- `Assets/Prefabs/Enviornment objects/DesertDunes/DesertEnvironment.prefab`: terrain, the sea floor, the sea and two docks (11-07, see [islands](islands.md)), mesas, rocks, alien plants, wreckage, ribcage and boss-arena spires. Its meshes and materials are in `Meshes/` and `Materials/` beside it.
- `Assets/Scenes/Large Areas/DesertDunes.unity`: the environment, desert lighting/fog/sky, the player, five hermit crabs at three encounter sites, and placeholder markers.

Like the other builders, it refuses to overwrite the scene. Commit the scene, the `DesertDunes` folder, the builder script and all `.meta` files.

After that, edit the scene and prefab in Unity: move rocks, add props, change colors. **Signal Lost → Rebuild Desert Environment Prefab** regenerates the environment from the script (same seed, same layout) and throws away edits made to the prefab.

## Layout

The map is 320 × 320 m, the same footprint as the tutorial crash site, made of 4 m flat-shaded facets. +Z is north.

| Area | Where | What's there |
| --- | --- | --- |
| Biome Entrance | South canyon, around (0, −130) | Player spawn and respawn point. Cavendish stands nearby; an empty Merchant Spot marker is next to him |
| Crash streak | South-west to north-east across the middle | About 48 hull plates and chips scattered along the path the ship's debris flew, leading the eye toward the boss arena |
| Encounter 1: Wreck Field | West, (−62, −62) | Old Buzzard's Roost (11-08, see [desert story](desert-story.md)) |
| Encounter 2: Mesa Pass | East, (78, −18) | Burnout's Scorch Raceway |
| Encounter 3: Buried Hull | North-west, (−58, 62) | Sludge's Fuel Sump, a 1.4 m dip |
| Giant Ribcage | Center-south, (22, −48) | Bleached ribs arching out of the sand. A landmark only |
| Boss Arena | North, (38, 92) | Sand bowl ringed by tall spires, open to the south and west, with a half-buried ship engine. The Core Worm's lair is 22 m beneath it; a patch of the bowl (the sinkhole lid) drops through when the lair's rock-choked roof gives way, leaving a gash 17 m long with a rubble slope to climb up and down |

The three encounter sites were 16 m hermit-crab sites until 11-08. They are now 24 m themed mini-boss arenas, and the story install removes their crabs.
| Perimeter | All round | A beach into the sea (11-07; it was a wall of unclimbable dunes). Deep water puts the player back on land; see [islands](islands.md) |

Scattered across the dunes are 12 flat-topped mesas (long-range landmarks), 70 boulders (cover) and 34 goofy alien cacti (teal stems, pink bulbs). Lighting is a warm, high sun with a procedural sky and linear dust haze (45–260 m) so far areas fade out. This is the biome's own lighting and fog, as the design doc's Artistic Differentiation asks.

## Player setup

The player uses the shared player prefab with the mining laser, 100 HP, Christian's placeholder respawn (back to the biome entrance), Amanda's **ScannerRig** (press **Q** to raise it), `ScannerLaserSwap`, and the **PlayerHUD**. Raising the scanner holsters the laser so the in-hand display can be seen, and lowering it draws the laser again. You can't attack while scanning. The Desert Dunes scene sets `levelRangeOverride` to **130 m** for enemy detection and signal-strength calculation. The in-hand display retains its proximity bar and audio feedback but has no directional arrow; the HUD's own scanner widget is hidden. Quest signals still take priority at any distance, though their bar strength can be zero beyond the effective range. The HUD objective reads "Scan for creatures (press Q)".

The flask and drinking are **not** in this level. They live in `TutorialPlayer`, which is tied to the tutorial's own HUD and pickups.

## Test checklist

1. Open `DesertDunes.unity` and press Play. No Console errors. There may be a short pause at start while the crabs' NavMesh is built.
2. You start in the south canyon facing north, with Cavendish beside you. The HUD shows 100 / 100 and the objective.
3. Walk out into the dunes. The slopes are walkable, the facets read as low-poly, and the far edges fade into warm haze.
4. Wade out from any beach. Past about 1.3 m deep the screen fades and you are put back on land with 15 less health.
5. Press **Q**: the laser disappears and the scanner comes up, fully visible. Walk toward the Wreck Field (west). The proximity bar and beep cadence change as the selected crab's signal strength changes; the scanner does not show a direction. Press **1**: the scanner goes down and the laser comes back (12-06; Q again does nothing). Clicking while scanning does nothing.
   - Start charging a shot (hold right click), then press **Q**: the charge is cancelled and nothing fires.
6. Fight the crabs at all three sites. They chase, attack, and stay dead when defeated.
7. Die to a crab: you return to the entrance with full health.
8. Walk into the Boss Arena through the south or west gap: the bowl, spires and buried engine are there, with no boss.
9. Check that big rocks, mesas, cacti and large hull plates block you, and that small debris chips don't.

## The story (11-08)

**Signal Lost > Desert > Install Desert Story** puts the quests, the three mini-bosses, the Core Worm and its lair into this level. See [desert story](desert-story.md). The test checklist above predates it: the crabs it mentions are gone, and Cavendish now gives quests.

## Open questions

- **Ownership:** Lawson owns level design in the team roster. Confirm with him that Nicole builds the Desert, or whether this should be his layout with her art.
- **Encounters:** settled on 11-08. The three encounters are the three mini-bosses, and the Core Worm comes after all three (see [desert story](desert-story.md)).
- **Death reset:** the mini-bosses and the worm reset on death by their own rules. Nothing else in the level resets.
- **Exit:** the Fog Forest doesn't exist yet, so the north dock's boat stops at a message.
- **Scrap:** the design says enemies drop scrap. There's no scrap system yet.
- **Art pass:** swap the placeholder meshes for real low-poly desert assets once the team picks a pack (record sources in [assets.md](assets.md)).
