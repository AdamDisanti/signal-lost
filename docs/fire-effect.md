# Fire effect

`FireEffect` is a general-purpose particle fire for anywhere in the game: stage dressing (burning wreckage, campfires, vents, torches) and gameplay (the desert mini-bosses' fire uses it). It is built entirely in code, so there are no textures, shaders or particle assets to maintain. Owner: Lawson.

Since Adam's 12-06 playtest every fire is **voxel fire**: small glowing cubes in high quantity, like the voxel smoke. A fire is made of:

- a dense column of small cubes rising out of the patch: white-hot low down, then yellow, orange and red as they rise, shrinking away at the top
- a white-hot core of tightly packed cubes low in the fire
- a bed of coals: cubes lying on the ground that glow and dim, with a faint warm light round them
- rising embers: tiny cubes drifting up on the hot air
- voxel smoke, starting above the flame tips
- a flickering orange light

A **Jet** fire blows the same flame along the object's forward axis instead, for exhausts, torches and flamethrowers.

## Placing a fire in a scene

- **GameObject > Signal Lost > Fire**, **Fire (Large)**, **Fire (Small)** or **Fire Jet** drops a fire at the Scene view's centre (or under the selected object).
- Or drag a prefab from `Assets/Prefabs/Effects/`: `Fire` (campfire), `Fire Large` (burning wreckage), `Fire Small` (torch flame), `Fire Jet` (exhaust or vent).
- Or add **Signal Lost > Effects > Fire Effect** to any GameObject.

It previews live in the Scene view while you edit. Ground fires burn upward from the object's position, and jets point along its blue (Z) axis.

| Setting | What it does |
| --- | --- |
| Shape | **Ground**: a burning patch. **Jet**: a flame blowing forward. |
| Radius / Height | Size of the patch and how tall the flames reach (Jet: nozzle radius and flame length). |
| Intensity | How fierce: density, brightness and light. |
| Tint | Multiplies the flame colours (white is ordinary fire; try a pale blue for a gas flame). |
| Smoke, Smoke Amount, Smoke Colour | The smoke column. Burning fuel looks right with a lot of black smoke. |
| Embers, Ground Glow | The rising sparks and the coal bed. |
| Cast Light, Light Colour, Light Intensity | The flickering light. Only **8** fires light the scene at once (`FireEffect.MaxLights`); the rest still glow. Turn it off on fires that are close together. |
| Burn Time | 0 burns forever (level design). Above 0, it dies down by itself after that many seconds. |
| Destroy When Out | Removes the GameObject once it has died down (for spawned fires). |

It does no damage by itself. For a fire that hurts, use the mini-bosses' `FireZone` (below) or add your own trigger.

## From code

```csharp
using SignalLost.Effects;

// A burning patch, 1 m radius, that dies down after 5 s and removes itself.
FireEffect fire = FireEffect.Spawn(position, 1f, burnTime: 5f);

// A smoky fuel fire with a custom tint.
FireEffect.Spawn(position, 1.5f, tint: new Color(1f, 0.9f, 0.8f), smokeAmount: 0.9f);

// A flame jet on a nozzle, pointing along the nozzle's local +Z.
FireEffect jet = FireEffect.SpawnJet(nozzle, Vector3.zero, Quaternion.identity, radius: 0.2f, length: 2f);
jet.Strength = 0.5f;   // 0 to 1: grow, throttle or fade it
jet.Extinguish();      // dies down; Reignite() lights it again
```

`FireZone.Spawn(style, point, radius, source, immune, duration)` (namespace `SignalLost.Enemies.Desert`) is a `FireEffect` that also damages every `Health` standing in it and sets off oil and beetles. A `FireStyle` sets its tint, smoke, fierceness, damage and duration.

`FireEffect.Trail(parent, cube, rate)` is a burning streak behind something moving (the Jug Possum's thrown jug): voxel fire cubes shed in world space.

`ParticleBurst.Spawn(kind, position, direction, ...)` makes one-shot bursts with the same look: `Sand`, `Smoke`, `Sparks`, `Fireball`. A `Fireball` puff is a cluster of small voxel fire cubes filling the puff's size (up to 18 of them). `ParticleBurst.Explosion(position, radius)` combines them into an explosion. Each kind has one shared, long-lived particle system that bursts are emitted into, so a burst creates no objects. Call `ParticleBurst.Prewarm()` when a scene or fight loads to build them up front.

## How it is built

- **Voxel fire (12-06):** the flames, core, coals, embers and fireballs are cube mesh particles on the **Voxel Fire** shader (`Assets/Shaders/VoxelFire.shader`, saved as `Assets/Resources/SignalLostEffects/VoxelFire.mat` so builds keep it). Each cube glows in its particle colour, brighter than white (`_Glow`) so the bloom catches it, with a little per-face shading so it still reads as a block. `EffectMaterials.MakeVoxelFire`, `VoxelFireAge` (white, yellow, orange, red, ember) and `VoxelFireSize` (pop in, hold, dwindle) are shared by everything that burns. Cubes are world-aligned and unrotated, like the smoke. `FireEffect.VoxelSize(radius)` sizes a fire's cubes: about 0.09 m for a campfire.
- **Everywhere it reaches:** every `FireEffect` (the Fire prefabs, spawned fires, `FireZone`, the jets on the Core Worm and the fuel shells), every `ParticleBurst` fireball and explosion (41 places: Cindermaw's breath, the Coreworm, the Jug Possum, the fuel fluid...), the Meadow's `Campfire` and `ElectricalFire` prefabs (converted in place by **Signal Lost > Tutorial > Voxelize Meadow Fire**, which keeps their objects and ids), the Jug Possum's jug trail, and the Tutorial's falling ship (`CrashFall`: thousands of cubes shed off the nose and left in the air as she falls, replacing the glowing sphere). Lava, and Cindermaw's own glowing body material, are not particle fire and are unchanged.

- **Smoke (12-05):** the smoke column and burst smoke are voxel smoke: cube particles on the Voxel Smoke shader, without the under-glow. See [liquid effects](liquid-effects.md#voxel-smoke-everywhere-12-05).

- **Textures:** a flame tongue, a soft glow and a smoke puff, drawn in code at startup (`EffectMaterials`).
- **Materials:** copied at runtime from two URP particle materials in `Assets/Resources/SignalLostEffects/`: `ParticleAdditive` for flames, embers and glows, and `ParticleAlpha` for smoke and sand. Keep these two files. They make sure builds include the URP particle shader's transparent variants. Without them it falls back to finding the shader by name, which works in the Editor but may draw nothing in a build.
- **Particle systems:** child systems of a hidden `Fire FX` object. In edit mode they are hidden preview objects that are never saved into the scene or prefab.

## Checked

- **12-06, voxel fire:** `tools/unity/FireLookSmoke.cs` (batch Play mode in a copy of the project) puts small and big ground fires, a jet, the Campfire, the ElectricalFire, the Fire prefab and an explosion in a dusk scene. It checks that each draws voxel cubes on the Voxel Fire material, that the big fire keeps over 1,000 cubes alive, and that the explosion bursts into cubes, and it saves stills (`Logs/Fire_*.png`). The stills were reviewed. The only error it logs is Unity's own search indexer at start-up. `PrologueSmoke` (the falling ship's re-entry fire, reviewed in stills), `TutorialStorySmoke` (the wreck's fires), `DesertEnemySmoke` and `MudStorySmoke` pass with no script errors.
- **Not checked:** the frame rate with many fires at once (a big fire keeps about 1,100 cubes alive), the bloom as the game's own volumes set it, the Scene-view preview, and a hand play-through. All settings are placeholders to tune.
