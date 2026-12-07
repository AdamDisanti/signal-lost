# Player body

Lawson's request (12-06): add a chin strap that holds the propeller hat on, and make a set of Blender animations of the player being dragged around by the hat, since the hat is what moves him. In flight the player should go limp and be clearly dragged by the hat. The player can't see this in first person, but it will be a fun addition once there's a third-person view. To do this, the player character has to be rendered in full, because until now the world only showed his arms. That needs new animations for the player as well. The player's shadow must show him being dragged around while flying. Lawson also said: "all modeling should be done in blender", and asked for the body to be checked against the player model in the gear menu.

Every number below still needs play-testing.

## What you get

- **A whole body in the world.** The mechanic, from head to boots, stands where the player stands. In first person everything but the arms only casts a **shadow**, because the camera is inside his head. The shadow walks, runs, crouches, slides, jumps and falls with you. Under the propeller hat it hangs limp and is dragged about by the hat.
- **His own arms are the first-person view** (Lawson 12-06: no more hands-only view). See [first-person arms](#first-person-arms).
- **Third person in flight.** While the propeller hat flies, `Player/HatCamera.cs` pulls the view out behind the player and turns on `PlayerBody.ThirdPerson`, so the body shows to the camera too (see [propeller hat](propeller-hat.md#what-you-see)). Back on the ground, it's first person again.
- **The island outfit.** The body is dressed like the pockets-menu figure (`World/Outfits.cs`): the colours, and the work cap, or the bush hat and neckerchief on the desert.
- **The propeller hat.** While the hat is owned (always, for now), it sits on the body's head and replaces the cap or bush hat. It is held on by a dark chin strap with a little brass buckle on his left. The propeller still shows above the first-person view when you look up, and spins in flight.
- **Hidden** while the controller is off (cars, cutscenes, the voyage), as the first-person view is.

## The model

[`tools/blender/player_body.py`](../tools/blender/player_body.py) builds the body in Blender, rigs it and animates it. It exports `Assets/Resources/SignalLost/PlayerBody.fbx` and writes `art/player-body/` (the `.blend` file, the clip table and preview sheets).

- **It matches the gear-menu figure.** The menu's mechanic (`Player/MechanicModel.cs`) is built in code from smooth-blended shapes. The Blender script rebuilds the same body from the same numbers, with the same maths ([`tools/blender/softshape.py`](../tools/blender/softshape.py)):
  - the suit's belly, chest and legs blend into one surface, as do the shoulder and sleeve;
  - the curled mitten gloves are made the same way;
  - the cap and its peak, the badge, the eyes, mouth and stubble, the belt and trim stripe, the patch, the boots, the bush hat and the neckerchief use the menu's rounded-box shapes and positions.

  The first version used rougher shapes. Next to the menu figure, its shoulders looked boxy, its bands stuck out, its eyes were round and its badge was a grey hexagon. It was rebuilt from the menu's numbers after that comparison. The dense blended parts are decimated in Blender to keep the body at about 23,000 triangles (about 26,000 with the work cap).
- **Meshes.** `Body` is the suit, head, face and boots. `Arms` is the sleeves, cuffs and gloves (so they can show in first person while the rest only casts a shadow). `WorkCap`, `BushHat` and `Neckerchief` are separate meshes, so Unity can show the right ones per outfit. Material names are `PlayerBody<Key>` (for example `PlayerBodySuit`), and Unity repaints each key in the outfit colour.
- **Skeleton** (17 bones). `Hang` sits inside the hat, 1.5 m up, and is the top of the tree, so the hat clips can swing the whole limp body from the hat. Below it are `Root`, then `Pelvis` and `Spine`, then `Head`, the arms (`Arm`, `Forearm`, `Hand`) and the legs (`Leg`, `Shin`, `Foot`), each with an L and an R. The sleeves blend from `Arm` to `Forearm` to `Hand` so they stay joined when the first-person clips stretch the arm.
- **The FBX's default pose is not the rest pose** (it is whichever frame Blender exported last). `PlayerBody` puts the bones in their bind pose before it measures anything (the hat, the hand grips).

## Animations

30 fps. Unity plays them by name, `PlayerBody_<Clip>`.

| Clip | Frames | Loops | When |
| --- | --- | --- | --- |
| Idle | 72 | yes | standing |
| Walk | 32 | yes | moving (legs keep pace with the speed) |
| Run | 20 | yes | sprinting |
| CrouchIdle, CrouchWalk | 60, 36 | yes | crouched |
| Slide | 20 | yes | sliding |
| Jump | 14 | no | going up, off the ground |
| Fall | 24 | yes | coming down |
| HatLiftoff | 22 | no | the first moment of a flight: yanked up by the hat, then going limp |
| HatDangle | 72 | yes | hovering: hanging limp under the hat, swaying |
| HatDrag | 48 | yes | flying along: the body trails behind the hat, arms and legs streaming back |
| HatGlide | 60 | yes | gliding down: arms drifting up, legs paddling |
| HatLand | 21 | no | touching down after a glide |
| CabIdle | 72 | yes | cutscene: sitting back in the cockpit, the right hand ready by the waist |
| CabBite | 52 | no | cutscene: a bite of a burger, elbow bent, hand at the mouth (event `bite` at frame 14) |
| CabSwig | 60 | no | cutscene: a swig from a bottle, fist at the mouth and head back (event `glug` at frame 14) |
| Dragged | 48 | yes | cutscene: hauled by the wrists, arms overhead, head and legs limp and lagging |

In flight, Unity also:

- blends HatDangle into HatDrag as the speed builds;
- turns the body to trail along the direction of flight;
- swings it on the hat like a dead weight: it lags behind when you speed up and swings ahead when you slow down (`swingPerAcceleration` 4°, up to `maxSwing` 30°).

## First-person arms

The old first-person hands (gloves built in code on the camera) are gone. The body's arms do everything:

- **28 arm clips**, `PlayerBody_<Clip>`, made by [`tools/blender/player_arms.py`](../tools/blender/player_arms.py) (run by `player_body.py`). Each one moves one arm:
  - right: `RestR`, `RunR`, `LaserHold`, `LaserCharge`, `LaserJab`, `LaserBash`, `LaserSlam`, `LaserSmashRaised`, `LaserSmashLand`, `LaserRun`, `ScannerHold`, `GuardR`, `GuardRunR`, `FistCross`, `FistPound`, `FistFinisher`;
  - left: `RestL`, `RunL`, `GuardL`, `GuardRunL`, `FistJab`, `FistPoundL`, `FistFinisherL`, `FistHook`, `FistMagnet`, `FlaskSwig`, `FlaskChug`, `FlaskGulp`.
- **Where they come from.** `art/player-body/arm_poses.json` holds the old hands' poses, recorded in Play mode from the old code (a copy-only recorder, now retired with that code). For each sample, Blender solves the shoulder, elbow and wrist so the glove lands where the old hand was. The arms are stretched 1.9 times to reach as far, and the glove is shrunk to the old hands' size.
- **Closer to the old hands (second pass, 12-06).** For the rest, run, guard and fist clips, the forearm runs straight back out of the glove along the old sleeve's line, as long as the old sleeve, so the wrist no longer bends away from it. The guard has the old breathing bob (`GuardR`, `GuardL` loop) and swings with the run (`GuardRunR`, `GuardRunL`). The pound and the finisher move both fists. The fist poses were recorded again from `PlayerFists.GetPose`, without the bob.
- **In Unity**:
  - `Player/PlayerArms.cs` (the old `FirstPersonHands` file, same GUID, so the prefab's flask reference survives) picks each arm's clip and how far into it, from the laser, the scanner, the fists, the flask and the Mudlands chug. It also still tips the head back for a swig.
  - `PlayerBody` plays the clips on two masked layers (one per arm) over the body's clips. In first person it moves each arm to the camera; in third person the layers fade out.
  - **Running** blends the run clip (`RunR`/`RunL`, `GuardRunR`/`GuardRunL` or `LaserRun`) over the rest, guard or hold clip by `PlayerArms.RunWeight`, which eases in and out like the old hands (4 per second in, 7 out, smoothstepped). It doesn't run while punching, charging or swinging, or with the scanner up.
  - **The arms' shadow.** The drawn arms sit at the camera, so their shadow would float away from the body's. In first person they cast none; instead a shadow-only copy of the Arms mesh, on its own arm bones, stays on the body's shoulders and reaches the way the drawn hands reach (`shadowReach`, 1/1.9 of their reach). In third person the copy is off and the real arms cast the shadow.
  - The laser and the scanner are placed from the right hand's grip, using the old hold offsets (`MechanicModel.LaserHold`, `ScannerHold`). The flask sits in the left grip. The grips carry hidden, fist-curled finger joints, so the knuckle dusters still fit.
  - Swings and punches are timed exactly: the laser clips follow the swing's progress, and the punch clips are re-timed so the clip's hit lands on the move's hit.

## Code

- `Player/PlayerBody.cs` loads the model, dresses it, puts the hat on the head bone and plays the clips. `FirstPersonController` adds it at start-up, like `PropellerHat`.
  - The clips play through a small Playables mixer, so there's no Animator Controller asset. The clip choice is in `Choose`, the cross-fade in `Play`, and the facing and swing in `Steer`.
  - Tunable values are serialized fields: the fade time, the walk and run strides, and the swing strength and spring.
- `Player/PropellerHat.cs` no longer builds a hat on the camera. It keeps the flight state and the propeller's spin (`PropellerAngle`), which the body and the HUD icon read.
- `PlayerBody.BuildActor` builds the same dressed model, without the player, for cutscenes. `Cutscenes/CutsceneMechanic.cs` plays any clip on it, puts a burger, beer or scotch in the right hand (and aims the bottle's neck at the mouth during a swig), and can pin both hands to a moving point (Cavendish's mouth in the drag-out), laying the limp body out behind it. The opening cockpit, the ending cockpit and the Tutorial drag-out use it (12-06).
- The pockets-menu figure and the voyage body are still built in code by `MechanicModel`. Swapping them for this model is a possible follow-up.

## Checked

**First-person arms**, in a disposable copy under %TEMP%, in batch mode, in the Testing Sandbox (12-06), with pictures from the player's camera:
- the 28 arm clips load. In first person the drawn arms cast no shadow, and the shadow-only copy does: its shoulders stay within 2 cm of the body's at rest, running, on guard, punching and pounding, and its hands reach 0.22 to 0.40 m (pictures from above show the arms joined to the body's shadow);
- side-by-side pictures against the old code-built hands, at the same moment: rest, run, guard, guard while running, each punch and the pound look the same, except that the new cross also shows a little of the upper arm beside the forearm;
- the run eases in (0.05 after three 1/60 s frames) and back out (0.96 one frame after stopping, 0 soon after). The guard breathes (it moves between frames) and plays `GuardRunR`/`GuardRunL` while running. The pound plays `FistPound` and `FistPoundL` together;
- the resting hands land exactly where the old hands rested (0.0 cm off);
- with the laser out, the laser sits exactly where it rests (0.0 cm off). The jab, bash and slam each play their own clip in step with the swing; the smash raise and landing play;
- a sip plays the swig, with the flask in the left hand, hidden again afterwards;
- with fists (added by the test, since the sandbox player has none), the guard shows. The jab (left), cross (right) and hook (left) each play on the hand that throws them, at the clip's hit point when the move hits;
- the scanner, held up, sits exactly at its own place (0.0 cm off);
- in third person the arms go back onto the body's shoulders, and come back in first person;
- the propeller hat test (MovementGraybox) still passes, and the hat sits on the head in the pictures.

**Not checked for the arms:** real mouse and keyboard play, sprinting with the laser, the full charge, the finisher, the magnet pull, the Mudlands chug, the tutorial hiding the arms, the knuckle dusters on the gloves, the island scenes and outfits, and the editor's own Game view.

**Earlier, for the body:**

Checked in a disposable copy of the project under %TEMP%, in batch mode, in MovementGraybox (12-06):

- **Against the gear-menu figure.** The code-built menu mechanic (meadow and desert outfits) and the Blender body were rendered from the same front, side and three-quarter cameras. They now match in outline and detail.
- **Compile and Play mode:**
  - the scripts compile;
  - the controller adds the body, and it loads with its 13 clips;
  - in first person the body and cap only cast shadows, and the propeller shows;
  - the work cap is hidden under the propeller hat, which rides on the Head bone about 1.56 m above the feet;
  - the outfit colours are applied.
- **The clip for each phase:**
  - hovering plays HatDangle;
  - flying along at 6 m/s (the smoke test shoves the player, as batch mode has no keys) plays HatDrag;
  - gliding plays HatGlide, and touching down plays HatLand;
  - standing still plays Idle, and being moved plays Walk.
- **Pictures** were taken from outside with `ThirdPerson` on, and from above the shadow while hovering, dragged, gliding and walking. The shadow shows the limp body hanging under the hat.
- **The hat smoke test still passes:** lift-off, hover, the height limit, the glide, the landing, the cooldown, and the menu-figure hat swap.

**Not checked:**
- real keyboard movement, so the stride matching, the turn into the flight direction and the swing are untested with real input;
- the crouch, slide, run, jump and fall clips in play;
- the Testing Sandbox and the island scenes, including the desert outfit on the world body;
- how it all looks in the editor's own Game view and at normal frame rates.
