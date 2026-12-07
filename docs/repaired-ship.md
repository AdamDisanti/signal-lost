# The repaired ship and its thrusters

Adam's request (12-06): a fully repaired ship model made in Blender, for the opening and the ending. He chose one ship with a full cockpit and a removable clutter layer. He also asked to replace the fire contrail with glowing blue sparking thrusters like the mining laser, made in Blender.

## The model

`tools/blender/repaired_ship.py` builds the ship and exports `RepairedShip.fbx` and `ShipThruster.fbx` to `Assets/Resources/SignalLostModels/`. The editable source and preview renders are in `art/repaired-ship/`.

- **Built on the wreck's own hull stations** (`crashed_ship.py`, `CrashSiteWreckBuilder.cs`), with the dents taken out and every plate back on. It therefore lines up with the wreck, and the pilot's eye is where the wreck's was, at (0, 3.75, 6.35) in hull space.
- **Its parts:**

  | Part | What it is |
  | --- | --- |
  | `Hull Shell` | The closed hull, the canopy frame, the nose with an orange tip, and the tail closed by two main engine bells with glowing coils |
  | `Wings And Fin` | Both wings whole, with nav lights (port red, starboard green), and the fin |
  | `Dressing` | The thruster pods, nose thrusters, antenna and dish, landing legs on pads at y 0, and four belly lift ports |
  | `Cockpit` | The floor and inner walls, the bulkhead and hatch, the seat, the dash (three screens, four dials, a lamp row, a glare shield), the yoke, the throttles, the side consoles, the overhead panel and the dashcam |
  | `Canopy Glass` | Tinted glass, seen from both sides |
  | `Clutter` | Bottles lined up on the glare shield, a big scotch, burgers (one bitten), a burger box, wrappers, fries (one carton tipped over), soda cups, cans and a pizza box |

  The first three keep the wreck's part names, because the ending's staged repair swaps them by name.
- **Empties (sockets):**
  - `Thruster Main L/R` and `Thruster Pod L/R` blow out of the back.
  - `Thruster Lift FL/FR/BL/BR` blow down.
  - `Pilot Eye` and `Dashcam` are camera spots. The dashcam is stuck to the canopy's middle arc, looking back at the seat.
- **In Unity**, `ShipModels` (`Scripts/Cutscenes/ShipModels.cs`):
  - `LoadShip(parent)` puts the ship under a root named `Model (Repaired)` whose axes are the hull's: x starboard, y up, z toward the nose.
  - Its `RS_*` materials are swapped for URP ones by name.
  - `SetClutter(ship, on)` shows or hides the mess. `Part` and `Socket` find parts and empties.

## The thrusters

`ShipThrusters.Attach(ship)` puts a Blender plume on every thruster socket. The plume has five meshes:

- an outer glow cone;
- a bright core;
- three shock diamonds;
- a flare disc;
- three jagged arcs.

They all use the mining laser's charge-coil cyan.

- `Main` (0-1) drives the two mains and the two pods. `Lift` (0-1) drives the four belly ports.
- Each plume eases to its throttle and grows longer with it. It flickers, its diamonds pulse, and its arcs crackle and spin round it.
- Each plume throws cyan sparks (`ParticleBurst` sparks).
- A light at the tail and one under the belly glow with the throttle.
- `Off()` cuts everything at once.

## Where it's used

- **The ending** (`FinaleEnding`, Wasteland):
  - **The timelapse:** it repairs the burnt wreck into this ship part by part: wings and fin, then the dressing, then the hull.
  - **When the hull goes on:**
    - the wreck's own insides (its bay, cockpit, glass and markings) are hidden, so the new cockpit and canopy show;
    - the whole Hull is set upright on its legs, instead of lying nose-down and rolled where it crashed;
    - the crabs have cleared out the clutter.
  - **Collisions** (12-06 playtest: you could walk through the wings). The Blender ship comes without colliders, so each solid piece gets a mesh collider (not the clutter). They switch on with their part, as the burnt part's go off. When the hull goes on, the wreck's own hull colliders go too. The FBX imports with Read/Write on, which runtime mesh colliders need.
  - **"One for the road"** is shot from the dashcam, using a new `Cutscene.Inside` shot (a camera that isn't lifted over roofs or pulled in front of walls).
  - **The take-off** lifts on the belly ports, then the mains. The cruise and the orbit of the Lucky Comet burn blue. The old fireball trail is only a fallback if the model is missing.
- **The opening:**
  - **The Prologue** (`Story/Prologue.cs`) flies the ship through space with the clutter on, filmed from outside, from the dashcam and from the pilot's eye.
  - **The Tutorial's fall** (`Story/CrashFall.cs`) drops a copy with the clutter off. Its parts glow hot (on their own copies of the materials, so the ending's ship keeps its paint), and the wings and fin, then the dressing, tear off.

## Checks

These ran in batch mode in a disposable copy of the project (Unity 6000.6.2f1):

- **`tools/unity/ShipSmoke.cs`** (empty scene):
  - all six parts and ten sockets;
  - the hull's axes: wings at x ±10.5, nose +Z, pads on y 0, the eye at (0, 3.75, 6.35);
  - the clutter hides;
  - eight plumes light, run along their axes, and point back or down;
  - stills: `Logs/Ship_Starboard`, `Thrusters`, `ThrustersSpace`, `Cockpit`, `Dashcam`.
- **`tools/unity/EndingSmoke.cs`**, spare and execute:
  - the repaired ship is in place after day three, level (0.0°), with no clutter;
  - lift-off on the belly thrusters;
  - the mains burning in space;
  - no errors.

Not checked: how it looks and feels in a hand play-through, frame rate with eight plumes sparking, and the tutorial scene (not changed: the ship only loads at runtime, where used).
