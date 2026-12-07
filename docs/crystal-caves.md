# Crystal Caves level (world only)

The third biome, from Amanda's 11-08 design map and reference images (sea cliffs, low-poly caves lit by crystals), revised on 11-09. The design document calls it **Crystal Caverns** (boss: Crystal-infused Cave Beast, reward: Flight Control Module).

This is the **world only**: landscape, camp, dock and lighting. Enemies, quests and level flow come later, and the places for them are marked but empty. The one gameplay addition is Eugene's shop stock: the [Crystal Disruptor](upgrades.md#crystal-caves-upgrade) scanner upgrade, for the camouflaged crystal enemies (the [chameleon](crystal-chameleon.md) and the [cave axolotl](cave-axolotl.md) stage boss, which won't start its fight without it).

It is one of the [islands](islands.md): it uses the shared island kit for the sea, the dock, the boat and the deep-water rescue, and Cavendish's island camp. All art is generated in code, in the same style as the tutorial and the desert; no asset packs were imported.

## 12-07: cut to the top ledge

Adam's playtest (round 3) found the cave far too big to walk. The playable cave is now only the top ledge, an oval just inside the mouth (centre (36, -95), radii 78 x 56 m, about 13% of the old cave floor). Every fight zone, task and the Axolotl's chamber is on it; see [the level flow](crystal-caves-flow.md#the-map) for the positions. In `Editor/CrystalCavesTerrain.cs`:

- `UpperDistance` is the oval (with a few metres of wobble) plus the mouth tunnel's inner stretch. Everywhere else in the cave is the deep level, 16 m down, as scenery. The cliff barrier mesh runs round the oval.
- **The invisible wall:** `LedgeWallRuns` gives the line 2.5 m back from the edge, leaving out the cave walls and the mouth. `CrystalCavesBuilder.BuildLedgeWall` puts box colliders along it, from 3 m below the ledge into the ceiling, so even the propeller hat can't get over. They have no renderers, and the NavMesh bake sees them.
- **No ramp.** `Ramps` is empty.
- **The self-check** now asks that every fight zone sits on the ledge, with no more than a quarter of its ring off it, in place of the old rules about the upper level overlooking zones.
- The mountain, the coast, the camp ledge, the cove and the tunnel are unchanged. The mouth's mesh moved a little because its inner end now meets the ledge's new floor.

Rebuilt with *Rebuild Crystal Caves Environment*, a NavMesh re-bake into the same asset, and *Install Crystal Caves Story* (both validations pass). The sections below describe the cave as it was built on 11-08/11-09.

## Create or rebuild it

Menu **Signal Lost → Crystal Caves**:

| Menu item | What it does |
| --- | --- |
| **Create Crystal Caves Level** | Builds anything missing, then creates `Assets/Scenes/Large Areas/CrystalCaves.unity`, bakes its NavMesh and validates it. It refuses to overwrite an existing scene. |
| **Rebuild Crystal Caves Environment** | Regenerates `CrystalCavesEnvironment.prefab` (same seed, same layout), throwing away edits made to the prefab, and rebuilds the camp prefab. The scene keeps its instance. Re-bake the NavMesh afterwards: select **Navigation** and press **Bake**. |
| **Build Crystal and Rock Prefabs** | Rebuilds the crystal and cave-rock kit. |

This follows the Desert Dunes workflow (the project lead's choice): the landscape is a prefab you can rebuild from code, and the scene is created once and then edited by hand. Add enemies, quests and triggers in the scene; they survive environment rebuilds.

## Layout

The map is **480 × 480 m**, 1.5 times Desert Dunes' 320 m, with 4 m flat-shaded facets. +Z is north and sea level is y = 0.

| Area | Where (x, z) | What's there |
| --- | --- | --- |
| Ocean | All round | The island kit's sea. Falling or wading into deep water fades to "TOO DEEP", costs 15 health and puts you back on the nearest dry land. The sea floor is not walkable, so enemies and spawns stay on land. |
| Sea cliffs | All round the island | Sheer grey cliffs rising straight from the sea everywhere except the south-east ledge, so they close the outside in. Their faces are terraced stone slabs with trees and shrubs on the ledges (see *Sea cliffs* below). A vertical rock wall about 18 m tall runs along their foot all round the ledge, inside the slabs, and every slab's lowest ledge is 20 m or more above the ground or shallows in front, so they can't be climbed (see *Climbing barriers*). Their grey rock has its own materials (`GroundMountainCliff`, `GroundMountainRock`), so the tutorial's mountains are untouched. |
| South-east ledge | Around (130, −172) | The only open ground outside: a small rocky ledge about 10–14 m above the sea, in soft steps like stacked blocks (gentle enough to walk anywhere). Columnar sea cliffs line its edge, with tumbled blocks in the surf, a few pines, bushes, grass and rocks. |
| Cove and dock | Cove from (127, −180) down to (140, −216); dock straight on from it | Low rocks step down from the ledge to the water, with rocks along both sides. At the bottom the island kit's arrival dock (a timber jetty with a T-shaped end) runs out to sea, with the sailboat moored alongside. The cove points at the cave mouth, so the mouth can be seen from the dock. Loaded directly, the player starts at the foot of the cove, facing the mouth; arriving by boat, the voyage lands them on the dock. |
| Cavendish's camp | (150, −166) | The base camp (fire, tent, logs, supplies, three trophy stands that remember trophies from earlier levels) as an island camp. It stands on its own level pad. Cavendish sits on his log; Eugene, a friendly trader, sits on the ground in front of the other log. Arriving by boat, they pitch it in the voyage cutscene. A 16 m clear radius is left round it for the stands of later levels. |
| Gauss forge pad | (102, −188) | Knuckle Down's forge (12-02, [flow](crystal-caves-flow.md#knuckle-down-before-job-1-12-02)): the ledge eased level at its own height, flat within 3.5 m and blending back by 9 m (`ForgePad`). Bushes, rocks and trees are removed within 6 m after they are scattered, so nothing else on the ledge moves. |
| Cave mouth | Opening at (118, −150), facing south | A rough, rounded rock arch about 11 m wide and 12 m high at the foot of the cliff face, with crystal glow inside (*Cave Mouth Arch*, from `CrystalCavesTerrain.BuildMouthMesh`). The arch is set in a plate flush with the face, and a closed arched passage with vertical walls runs back into the tunnel, so the doorway is solid rock all round. The face runs straight across the mouth (`DoorFront`), and a lintel slab and the slabs either side stand behind the plate and terrace like the rest of the cliff. Over the opening the plate reaches up past the lintel's underside, so no gap shows between them. The tunnel is roofed out to the face, and its roof is the full cliff top, so there is no dip above the mouth. No path leads to it. |
| Cave, upper level | The front of the cave (south of z ≈ −55) and a lobe round the beetles' zone | Floor about 18 m above sea level, with the ceiling about 32 m above that. The back of the cave has no upper level, so nothing up there overlooks the mini bosses' zones or the final boss. |
| Cave, deep level | Everything else, out to the cave walls | Floor about 16 m below the upper level, with a vaulted ceiling about 70 m up. The upper level's edge is a 16 m cliff all round, too steep to climb. You may jump down anywhere, but the only way back up is **one ramp**, on the far (north) side of the beetles' zone, so you find it after the beetle fight. The ramp is a long, even incline (about 74 m long, 28 m wide, about 12°), so you walk up and down it without slipping. |
| Beetles fight zone | (−150, −42), r 24 m, upper level | Flattened, empty, ringed by purple and pink crystals. It sits in the middle of a lobe 62 m in radius, so its edge is about 38 m from any drop. |
| Shard Mole fight zone (mini boss 2) | (15, 12), r 24 m, deep level | Flattened, empty, in the middle of the deep level, ringed by crystals in the surrounding area's colours. It is about 67 m from the nearest upper ground. |
| Geode Bear fight zone (mini boss 3) | (134, 64), r 24 m, deep level | Flattened, empty, on the east side by the cave wall, ringed by crystals in the surrounding area's colours. |
| Cave Axolotl fight zone (final boss) | (0, 138), 152 × 68 m ellipse, deep level | Flattened, empty, ringed by purple and blue crystals, at the back of the cave. |

### Sea cliffs

The cliffs' faces are stone slabs (*Cliff Blocks*, from `CrystalCavesTerrain.CliffBlocks`) standing side by side all round the island, unbroken over the cave mouth.
- **Front:** every slab's front stands on one line, level with the cave mouth's arch.
- **Terraces:** following Amanda's terraced reference (11-10), each slab steps back into the cliff in two or three terraces, up to 22 m deep and stopping short of the cave.
  - Only the top terrace reaches the full cliff top, about 100 m; the lower ones' grassy ledges sit at varied heights.
  - The faces are in bands, with cracks across and narrow tan steps.
- **Plants:** pines, bushes, grass and rocks grow on the terraces and the cliff top (*Cliff Plants*, about 1,200 of them). They stand back from the edges so they show from below. The slabs over the mouth terrace and carry plants like the rest.
- **Plateau:** behind the cliffs, the flat tops step up in great blocks 12 m apart toward the middle of the island.

Each fight zone has a **CombatZone** marker under *Level Markers (placeholders)*, so enemies placed later can use it. Its rings show in the Scene view.

To move things, edit the numbers at the top of `Editor/CrystalCavesTerrain.cs` (positions, sizes, ramps, the cove, heights) and rebuild the environment.

The terrain self-check runs on every build. It refuses a landform that has:
- any cave ground open to the sky;
- a ramp steeper than 20° anywhere, or one that doesn't reach the deep level;
- any route up the mountains, or from the deep level back up to the upper level other than the ramp. It treats all ground as climbable (the player can jump up any slope that isn't vertical) and only the barrier walls as solid. When it finds a way up, the error lists the route, so you can see where a wall is missing;
- ground (or wadeable water) in front of an outside wall or a cliff slab's lowest ledge that comes within 5 m of its top (the player reaches about 3.5 m up). The route check above also counts water up to the sea's wade depth (1.3 m) as walkable, so the walls' ends out in the sea are checked as the player would find them;
- any spot steeper than 35° on the way from the dock to the cave and through the tunnel (the player can't walk up more than 45°);
- the beetles' zone within 10 m of a drop;
- upper ground near the boss zones;
- a low tunnel;
- a cove that doesn't reach the water;
- the cave mouth hidden from the dock;
- land at the map edge.

## Climbing barriers

The shared player can jump up any slope that isn't vertical; that's how the player moves in every level, and it isn't changed here. So wherever the player must not climb, the level has vertical rock (the *Climbing Barriers* object in the environment prefab, generated by `CrystalCavesTerrain.Barriers`):
- **The sea cliffs' foot:** a wall about 18 m tall all the way round the ledge, running on into the sea at both ends. The cliff slabs stand 1.1 m or more in front of it, so it is hidden inside them; it stays as the guarantee.
- **The cave mouth:** the mountains' wall stops either side of the doorway, inside the cliff slabs that frame it, so the slabs close the gap. Their faces are vertical, and the lintel over the opening has the tunnel's roof behind it. No wall's top reaches over the mouth, and no trees or rock formations stand in front of it, so the view out of the cave is clear to the sea.
- **The upper level's cliff in the cave:** a vertical face from the deep floor up to the upper level, all round except at the ramp.
  - It has a flat rock top back to the edge, so a player who jumps down can't fall in behind it.
  - Where it meets the cave wall it goes up to the ceiling, so no one climbs round it along the wall.

Every wall is a solid block of rock with closed ends: outside, its flat top runs back to the nearest hillside behind it (looking straight back and diagonally), so there is no gap behind the face; where no hillside is close, the wall has no top rather than a slab sticking out. The terrain self-check counts the cliff slabs (but not the lintel) as solid too. The faces bulge out a little between bands, so they read as rough rock, but they never lean back. Change the wall heights and offsets with the constants above `Barriers` in `CrystalCavesTerrain.cs`.

## Cave lighting

**CaveLighting** (on the environment prefab) gives the cave its own light inside the sunlit level:
- **Fade-in:** once the camera is under the cave roof, the sun, sky light, reflections and fog fade over the first 40 m from the mouth to the cave settings.
- **Fill light:** a bright, even fill keeps every part of the cave easy to see and navigate.

**Crystal batches** tint the fill with colour:
- **Placement:** they line the tunnel (on alternating walls), mark the top and foot of every ramp, ring the fight zones, and are scattered over the floors, walls and ceiling.
- **Shapes:** three crystal shapes (spire, cluster, shard), tilted and sized differently.
- **Colours:** six, namely dark blue, green, orange, purple, pink and cyan. Each area leans toward a few colours, and about one batch in eight is any colour.
- **Giant crystals:** 53 structural crystals like the reference's:
  - **Along the walls:** long rods at the foot of the cave walls, in ones to threes, leaning back into the walls.
  - **Beams:** a few stout, angled crystals from the floor right up into the ceiling, like supports, near the walls.
  - **Shapes:** two, `GiantCrystal` (slim) and `GiantCrystalWide`, each with its own colour from the area's palette, size, tilt and turn.
  - **Placement:** they keep at least 26 m from the tunnel and well clear of the ramp, the upper level's cliff and the fight zones, so they never stand in the way.
  - **Glow:** they glow like the small crystals. Each beam and each wall spot has a light (36 in all, so 211 crystal lights, inside the 220 budget). Each crystal is its own **CrystalBatch**, so you recolour it, and its light, the same way as the others.
- **Rock:** stalagmites, stalactites, boulders and huge floor-to-ceiling columns break up the space.

Crystal lights more than 70 m from the mouth switch off while you are outside. They have no shadows, so they would otherwise shine through the mountain.

### Adding or changing crystals

- **Add:** drop `Prefabs/Enviornment objects/CrystalCaves/Crystals/CrystalBatch.prefab` anywhere.
- **Recolour:** choose a material from `CrystalCaves/Materials/Crystal*.mat` on its **CrystalBatch** component. Its crystals and its light change together.
- **Reshape:** add, move or delete the crystals under a batch freely.
- **Brightness:** set it on the batch's **Glow** light. Keep the light above the crystals, because inside one it only lights that crystal from within.
- **Light budget:** stay under about 220 crystal lights. Forward+ has a per-camera light budget, and validation checks this.

## Inspector settings

**CrystalBatch** (`Scripts/Effects/CrystalBatch.cs`, on each crystal batch)

| Field | What it does |
| --- | --- |
| Crystal Material | One of the six `Crystal*.mat`. Changing it recolours every crystal under the batch and sets the glow light to the matching colour. |
| Glow | The batch's point light. Its own Range and Intensity set how far and how bright it shines. |

**CaveLighting** (`Scripts/Effects/CaveLighting.cs`, on *Cave Lighting* in the environment prefab)

| Field | What it does |
| --- | --- |
| Roof | The cave roof collider. The camera counts as inside the cave whenever this collider is directly above it. |
| Entrance | The cave mouth. The outdoor light fades out over Blend Distance from here. |
| Blend Distance | How far into the cave (in metres) the fade takes. |
| Sun | Leave empty to use the scene's sun from the Lighting settings. |
| Crystals | Parent of the crystal batches whose lights it switches. |
| Always Lit Radius | Crystal lights within this distance of the entrance stay on outside, so the mouth glows from the dock. Lights farther in turn on only when you enter. |
| Inside the cave: Sky / Equator / Ground Light | The cave's fill light. Sky lights floors, Equator walls and Ground ceilings. Raise them to brighten the cave, lower them to darken it. |
| Inside the cave: Fog Colour / Start / End | The fog inside the cave. |

The outdoor look is whatever the scene's Lighting settings are; CaveLighting reads them when the scene starts.

## Shared pieces, reused

- **Player and UI:** the shared **Player** (laser, scanner, flask; all three from the start) and **GameSystems** (status-bar HUD, dialogue, pause and settings menus) from `Prefabs/Core`, the same as in every level.
- **Scanner:** level range 200 m, like the tutorial.
- **Shop:** a `ShopRegion` (Crystal Caves) on the Gameplay object stocks Eugene's shop with the caves' upgrade, the [Crystal Disruptor](upgrades.md#crystal-caves-upgrade).
- **Island kit** (`Editor/IslandKit.cs`; see [islands](islands.md)):
  - the sea, with the `Ocean` component and its sea mask;
  - the deep-water rescue, which the sea adds to the player at runtime;
  - the arrival dock (`IslandDock`, role Arrival, island name "The Crystal Caves") with its sailboat;
  - the not-walkable sea floor.
- **Cavendish's camp** (`Prefabs/Core/CrystalCavesCamp.prefab`):
  - It is a **prefab variant of BaseCamp** with an `IslandCamp`, so changes to the base camp carry over.
  - Two overrides here only:
    - The supplies crate and barrel are moved clear of the tent.
    - Eugene's seat is on the ground in front of his log. Perched on the log top, as at the other camps, his legs hang in the air.
  - It is set up the same way as the desert camp: seats, pitching spots, and the order the pieces go up in.
  - Cavendish (small talk only) and Eugene (friendly from the start, with no ambush cousins at island camps) are linked to it, as in the desert.
- **No island theme yet:** there is no `StageTheme`, so the crew wears its Crash Meadow look here. Crystal Caves outfits and camp styling are still to be designed.
- **Build list:** the scene is in the build list (MainMenu, Tutorial, Sandbox, Desert, **Crystal Caves**, Prototype). No voyage sails here yet, because the Fog Forest before it isn't built.

## Reusing the pieces in other levels

### A cave in another level

1. Give the level a roof collider over the cave, a mouth Transform and a parent for its crystals.
2. Add a **CaveLighting** component and point Roof, Entrance and Crystals at them.
3. Fill the cave with `CrystalBatch.prefab` copies in a mix of colours.

### Starting a new level from this one

`CrystalCavesBuilder.Create` is the template. The steps every level needs:
1. Instance the shared **Player**, **GameSystems** and a **PlayerSpawnPoint**.
2. Build the island with `IslandKit`:
   - the sea (`BuildOcean`);
   - the sea floor as its own object, marked `NoWalk`;
   - the arrival and departure docks (`BuildDock`), placed with `ShoreStart`.
3. Place an island camp (a camp prefab with an `IslandCamp`), with Cavendish on his seat (`IslandCamp.SitCavendish`) and a friendly Eugene linked to it.
4. Bake a **NavMeshSurface** (with **NavMeshBaker**) and store its data with Git LFS.
5. Add the scene to `CoreSceneSetup.SetBuildScenes`.

## Editing tips

- **Always edit in the scene.** Hand edits there (enemies, quests, moved camp props) are kept.
- **Don't edit the environment prefab by hand.** **Rebuild Crystal Caves Environment** overwrites it, so change `CrystalCavesTerrain.cs` or `CrystalCavesBuilder.cs` instead.
  - After a rebuild, re-bake the NavMesh: select *Navigation* and press **Bake**.
  - Objects inside the prefab may also get new IDs, so re-check any scene references to them.
- **Starting over:** delete `CrystalCaves.unity`, run **Create Crystal Caves Level** again, then **Install Crystal Caves Story**.
- **Validation:** **Create** ends by validating the scene. It checks:
  - the shared pieces, the sea, the dock and boat, the camp and its residents (with every camp piece standing on the ground, not floating or sunk), and the crystals;
  - that the end of the dock, the camp, the cave mouth, the foot of the ramp and all three fight zones can be reached on foot from the spawn.
  - **Batch builds:** run `SignalLost.Editor.CrystalCavesBuilder.CreateBatch` with `-executeMethod`. To validate an existing scene, run `CrystalCavesBuilder.Validate` with `-executeMethod` and `-quit`.
- **The NavMesh file:** `CrystalCavesNavMesh.asset` is stored in Git LFS. Run `git lfs install` before you pull.

## Files

| File | What it is |
| --- | --- |
| `Editor/CrystalCavesTerrain.cs` | Layout numbers and the landform: ground, sea floor, cave ceiling and mountain top, the cove, the two cave levels and ramps, and the self-check |
| `Editor/CrystalCavesBuilder.cs` | The environment prefab (island kit pieces, props and crystal placement), the camp prefab, and the scene (lighting, player, camp and residents, NavMesh, markers, validation) |
| `Editor/CrystalCavesStory.cs`, `Scripts/Story/CavesStory.cs` | The story install (bosses, tasks, Chameleons, the Axolotl's chamber, the caves' rack) and the runtime story. |
| `Editor/CrystalAssetBuilder.cs` | Crystal shapes (including the two giant ones) and materials, CrystalBatch prefab, cave and coast rock |
| `Scripts/Effects/CaveLighting.cs`, `CrystalBatch.cs` | Runtime cave lighting and crystal colour sync |
| `Prefabs/Enviornment objects/CrystalCaves/` | Environment prefab, meshes, materials, crystals, rocks |
| `Prefabs/Core/CrystalCavesCamp.prefab` | Cavendish's camp here (base camp variant with an `IslandCamp`) |
| `Prefabs/Enviornment objects/Islands/Meshes/CrystalCavesDock.asset`, `CrystalCavesOcean.asset` | This island's dock and sea meshes (from the island kit) |
| `Scenes/Large Areas/CrystalCaves.unity`, `CrystalCavesNavMesh.asset` | The scene and its baked NavMesh (Git LFS) |

## Verification (11-09, Unity 6000.6.2f1, batch mode)

**Terraced cliffs and cliff plants (11-10):**
- **Validation:** `Validate` passed, and so did the terrain self-check. Every lowest ledge is still 20 m or more above the ground in front, so no terrace or plant can be reached.
- **The cave is unchanged:** all 6,915 earlier cave surface samples matched.
- **Rendered review shots:** checked from the ledge, the camp, the sea, beside the cliffs and above.

**Arched cave mouth (11-10):**
- **Validation:** `Validate` passed, including the walk from the spawn inside the mouth, and so did the terrain self-check.
- **The cave is unchanged:** all 6,915 earlier cave surface samples still matched.
- **Rendered review shots:** checked the arch from the front, both sides, above and inside. There are no see-through gaps, the roof's edge walls are now flat and hidden behind the slabs, and no gap shows above the mouth.

**Roofed cave mouth (later on 11-09):**
- **Validation:** `Validate` passed, including the walk from the spawn inside the mouth, and so did the terrain self-check.
- **The cave is unchanged:** all 6,915 earlier cave surface samples matched. The 26 new ones are the newly roofed stretch of tunnel, and one tunnel crystal moved 2.4 m, from the old cut's wall onto the tunnel wall.
- **Rendered review shots:** checked the doorway from the front, both sides, above and inside.

**Stone-slab cliffs, crystal beams and glow (later on 11-09):**
- **Validation:** after a rebuild and NavMesh re-bake, `Validate` passed with 238 crystal batches and 211 lights, and so did the terrain self-check, including the slab and wading checks.
- **The cave is unchanged:** the same comparison as below matched again.
- **Rendered review shots:** checked from the ledge, the cove, the sea and the cliff tops, and the giant crystals and beams inside.
- **Not checked:** Play Mode, keyboard play and frame rate.

**Sea cliffs and giant crystals (late 11-09):**
- **Validation:** after **Rebuild Crystal Caves Environment** and a NavMesh re-bake, `CrystalCavesBuilder.Validate` passed, and so did the terrain self-check. That includes the climbing checks and the new wall-front check, which was shown to fail with a 2 m wall.
- **The cave is unchanged:**
  - Every floor, wall and ceiling height under the roof matches the earlier build exactly.
  - Every rock and crystal is where it was, except three crystals by the mouth and one by a wall, which moved by less than 0.75 m.
  - The cave now has its own random numbers (in `BuildEnvironmentPrefab`), so later changes outside can't move it.
- **Rendered review shots:** checked from the cove, the ledge, the sea, above the cliff tops and close to the face, and the giant crystals inside.
- **Not checked:** Play Mode, play with a real keyboard against the taller wall, and frame rate.

**Climbing barriers (later on 11-09):**
- **Validation:** **Create** passed its validation, and the terrain self-check passed, including the climbing and walking checks above. The deep level and its zones are reached through the one ramp.
- **Play Mode run:** the cave lighting and sea-rescue test still passes, with no Console errors.
- **Screenshots:** checked the walls from the ledge, the cut, the deep level and the upper level.
- **Not checked:** climbing with real key presses. Batch mode has no focused window, so the controller ignores input there; the climbing check covers it instead.

**Revision:**

- **Create Crystal Caves Level:** passed its validation, and the terrain self-check passed.
  - It found one Player, GameSystems, spawn point, camera and listener.
  - It found the sea, the arrival dock with its boat, CaveLighting, three trophy stands, and the island camp with Cavendish, a friendly Eugene and their seats.
  - The NavMesh was baked, and 185 crystal lights were found in all six colours.
  - NavMesh paths from the spawn reach the end of the dock, the camp, the inside of the cave mouth, the foot of the ramp and all three fight zones.
- **Play Mode smoke run:** a temporary script, not committed. It passed with no Console errors.
  - Outside, the sun was on and the 152 deep crystal lights were off.
  - Inside, the sun turned off, the cave fill and fog applied, and all deep lights came on.
  - Stepping into deep water off the dock rescued the player onto the dock (100 → 85 health), and the daylight came back.
- **Rendered review shots:** checked from the cove, the dock, the sea, the camp, the area left of the entrance (now roofed), the tunnel, both cave levels, the ramps and the fight zones.

**Not checked:**
- physical keyboard and mouse play;
- the boat voyage arriving here (no stage sails here yet);
- frame rate on target hardware;
- how the light levels look on different monitors.

## Open questions

- **Level flow:** where the boat comes from (the Fog Forest isn't built), whether this island needs a departure dock, and where the exit is.
- **Enemies and quests:** built (11-15). Route fodder is not placed yet.
- **Island look:** Crystal Caves outfits for the crew and camp styling (the desert has both). The crew wears the Crash Meadow look here for now.
- **Respawn point:** the dock at first, then the camp fire after the first talk with Cavendish (11-15).
- **Trophy stands:** the caves' camp has three new stands (slots 6-8) in front, with the desert's three and the shared three in rows behind (11-15).
