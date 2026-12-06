# Liquid effects: molten lava and fluid puddles

Two shaders made for the desert's Act 2 rework (12-05). Lawson liked both and wants them noted as the look to reuse for lava and for oil, coolant or other spilled liquids. Owner: Lawson.

| Effect | Shader | Material | Used for |
| --- | --- | --- | --- |
| Molten lava | `Signal Lost/Molten Lava` ([MoltenLava.shader](../signal-lost/Assets/Shaders/MoltenLava.shader)) | `DesertMoltenLava.mat` | Cindermaw's lava pools in the Causeway Ruins |
| Molten lava | `Signal Lost/Molten Lava` | `LairLava.mat` | The lava lake under the Core Worm's arena (since 12-05) |
| Fluid puddle (oil, coolant) | `Signal Lost/Fluid Puddle` ([FluidPuddle.shader](../signal-lost/Assets/Shaders/FluidPuddle.shader)) | `DesertSkimmerCoolant.mat` | The coolant leaking from Vrenn's wrecked Skimmer |
| Fluid puddle as crude oil | `Signal Lost/Fluid Puddle` | `PitchclawFuelPool.mat` (in `Assets/Prefabs/Enemies/Desert/Bosses/Pitchclaw/Materials/`), `ArenaCrudeOil.mat` | Pitchclaw's spilled fuel pools, and the oil pools round its fuel sump and the leak tasks (since 12-05) |

The desert materials are in `Assets/Prefabs/Enviornment objects/DesertDunes/Materials/`. Both shaders are procedural, with no textures, and work in world space, so neighbouring puddles read as one spill.

## The meshes they need

Both shaders are made for the `DesertLavaPuddleA`, `B` and `C` meshes (`tools/blender/desert_ruins.py`). These are domed puddles whose **UV.x runs from 0 in the middle to 1 at the rim**: the shaders use it for depth, the crusted or soaked edge and the fade-out. Another mesh with the same UV layout will work too.

- **Lava:** placed at full height, so the dome shows and it swells.
- **Fluid puddle:** squashed flat (y scale about 0.25) and set just above the ground, with shadows off.
- Other meshes work if they keep the UV rule: Pitchclaw's fuel pools are a fan built at runtime (UV.x 0 at the middle vertex, 1 round the rim), and the worm's lava lake is a ring mesh whose UV.x reaches 0.8 at 32 m and 1 at the wall, so only its last few metres crust.
- In the editor, `Puddle(...)` (in `DesertDunesCircuit.cs`) lays a puddle mesh tilted to the ground's slope with a material on every slot; `OilPuddle(...)` (in `DesertDunesStory.cs`) does it with the crude-oil material.

## Molten lava

- **Look:** slowly churning molten rock from deep red through orange to yellow-hot veins. It glows (unlit), with a wet highlight. Dark crust plates drift on it with glowing cracks between them, the rim is crusted where it meets the ground, and slow swells roll over the dome.
- **Main settings:** `Hot`, `Molten`, `Deep` and `Crust` colours; `Glow`; `Flow Speed`; `Pattern Scale`; `Crust Amount` (0.28: less crust, more flow); `Smoothness`; `Swell`.
- **`Heat`** (1 molten, 0 cold) cools it. `CindermawInferno` lowers it when Cindermaw dies, so the lava crusts over black in about 4 s, the cracks fading last.

## Fluid puddle

- **Look:** a deep, glossy liquid with the sky and the sun reflected in it, slow ripples and the odd spreading drip ring. An oily rainbow sheen drifts over it, and a soft, wavy edge soaks into the sand. It is transparent.
- **Main settings:** `Deep` and `Shallow` colours; `Glow` colour and strength; `Oil Sheen`; `Ripple Strength` and `Ripple Scale`; `Smoothness`; `Edge Softness`.
- **For oil:** near-black deep and shallow colours, `Glow` 0 and a strong `Oil Sheen` (0.85). `DesertDuelBossBuilder.CrudeOil(material)` applies these settings. The coolant is teal with a faint glow, so it reads as alien.

## Voxel smoke (12-05)

Cindermaw's smoke clouds are blocky voxel smoke. `SmokeCloud` (in `BossFx.cs`) emits axis-aligned cube mesh particles that pop in, swell as they rise and shrink away, using `Signal Lost/Voxel Smoke` ([VoxelSmoke.shader](../signal-lost/Assets/Shaders/VoxelSmoke.shader)) through `Resources/SignalLostEffects/VoxelSmoke.mat` (`EffectMaterials.VoxelSmoke()`).

- **Look:** mid-grey blocks, each face shaded flat (tops lighter, shadowed sides darker). They are only partly tinted by the sun and sky, so the red inferno sky doesn't turn them brown. There is a warm under-glow on the down-facing faces from the lava and fire below. Fog applies.
- **Settings:** `Tint`, `Under-glow` colour and strength, `Face Shading`.
- **Size:** the blocks are a fifth to two fifths of the cloud's radius. In the kart fight Cindermaw's clouds are three times their duel size (smokescreens about 16 m across in radius), so they show across the field.

### Voxel smoke everywhere (12-05)

Lawson: "update all smoke effects in the game to also be in the voxel style". All smoke now uses the same cube particles and shader. `EffectMaterials` holds the shared pieces:

- `MakeVoxelSmoke(renderer)` turns a particle renderer into world-aligned cubes, sorted by distance, with no shadows.
- `VoxelSmokeSize`, `VoxelSmokeAge` and `VoxelSmokeColour` give the size and colour over life, and lift a soft-smoke colour to a block colour. Solid faces read much darker than soft puffs, so dark greys are lifted towards a mid grey and made mostly opaque.
- `PlainVoxelSmoke()` is the material without the under-glow, for ordinary smoke. Only Cindermaw's clouds over the lava keep the warm glow. Without this, the bottom faces showed as orange stripes in the meadow.

Where it is used:

| Smoke | Where | Change |
| --- | --- | --- |
| Fire smoke | `FireEffect` (and so `FireZone`, burning oil, fires on enemies) | Smoke column is cube particles |
| Burst smoke | `ParticleBurst.Kind.Smoke` (and explosions) | Cube particles, about 30 % more and smaller |
| Meadow fires and the wreck plume | `Campfire`, `ElectricalFire`, `SmokePlume` prefabs | Converted in place by **Signal Lost > Tutorial > Voxelize Meadow Smoke** (`MeadowAssetBuilder.VoxelizeSmoke`); they use `TutorialMeadow/Effects/VoxelSmokePlain.mat` |
| Jug Possum's trail | `JugPossum.cs` | The trail renderer is now a stream of blocks left behind as it runs |
| Burnout's exhaust | `Burnout.cs` | Burst smoke from the nozzle instead of a soft flash (its `smokeMaterial` field is no longer used) |
| Title screen | `MainMenuScreen.cs` | The drifting puffs are square blocks on an 8 px grid |

Sand, dust, mist, steam and water spray are not smoke and stay soft.

## See also

- [Desert revamp](desert-revamp.md): where they are used and how they were checked.
- [Fire effect](fire-effect.md): the reusable particle fire.
- [Assets](assets.md): sources and licences.
