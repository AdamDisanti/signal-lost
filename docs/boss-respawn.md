# Respawning near a boss

Adam's playtest round 4 (12-07): dying in a boss fight used to send the player back to camp, a long walk back. Now they come back just outside that boss's arena, and the boss resets to full health as before. Walk back in to retry.

## How it works

- `Player/BossRespawn.cs`: `Near(centre, radius, died, allowed)` picks the next respawn spot. It starts on the side the player died on, then works round the ring in 15° steps. It tries the arena edge plus 4 m first, then further out (+8, +14, +22, +32 m), then just inside the edge as a last resort. A spot needs walkable ground at about the arena's own height (not a level below). `PlayerLife` uses the spot once, at the next respawn. A level change clears it.
- **Every mini-boss and stage boss** (`DesertMiniBoss`, which covers the cave, desert and Mudlands bosses and the Chief Toad) calls it when the player dies while it's fighting. A boss can turn spots down (`RespawnSpotAllowed`):
  - In the Crystal Caves the spot must be on the playable ledge.
  - The Axolotl's must also be clear of its lair's 30 m start ring.
  - The Chief Toad's must be clear of its pond's 40 m start ring.
  - Otherwise the fight would start again the moment the player is back.
- **The Coreworm** (`DesertStageExit`) puts the player 12 m from the exit it bursts from.
- **The final boss** keeps its own arena-edge respawn. The finale's robot copies don't set a spot.
- **Fixed on the way:** the Axolotl's lair and the worm's exit no longer start their fight while the player lies dead or is fading back in. Dying in the Axolotl's chamber used to set its entrance off again mid-fade.

Checked by `tools/unity/AxolotlLedgeSmoke.cs` in the real Crystal Caves:
- Dying mid-fight brings the player back 38 m from the Axolotl's home (arena 30 m), on the ledge.
- The fight resets and waits.
- Walking back in starts it again.
