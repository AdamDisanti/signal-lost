# Propeller hat

Lawson's request (12-06): a propeller hat item. When it isn't on cooldown, the player flies up into the air and moves around, with control over height and direction. Flight lasts a set time, then the player glides back to the ground and the hat goes on cooldown. The hat shows while in use, and its propeller spins. Since 12-06 it is sold by Eugene (see [Buying it](#buying-it)); before that every player had it for testing.

Adam's playtest round 2 (12-06): the hat is sold only in the desert, and Eugene points it out the first time that shop opens; a jump to the final boss comes with it; 8 s of flight and a 60 s cooldown; the propeller is no longer seen when looking up in first person.

Adam's playtest round 3 (12-07): the hat is sold at the very start, in the Tutorial's shop, once the Chief Toad is beaten, for the same 5 scrap metal. Eugene's pitch moved with it.

Lawson's second pass (12-06): the hat replaces the player's own hat on their model, in the world and in the menu, so the two never stack; less vertical control; a hard height limit the hat can reach; 10 s of flight and a 40 s cooldown; and a pixel-art icon drawn from the model.

Lawson's third pass (12-06): a chin strap that holds the hat on, the whole player body in the world, and Blender animations of the player hanging limp and being dragged about by the hat, which the shadow shows. That part is in [player body](player-body.md).

Lawson's fourth pass (12-06): "make the player go into a third person view mode while flying with the hat".

Every number below still needs play-testing.

## Controls

| Key | What it does |
| --- | --- |
| **H** | Take off when the hat is ready. Press again in flight to stop early and glide down. Rebindable on the Controls page as "Propeller hat". There is no gamepad button yet. |
| **W A S D** | Steer, relative to where you face. **Shift** flies 35% faster (not while gliding). |
| **Space** | Climb (while flying), at 2.5 m/s. It takes about half a second to get going and to stop. |
| **C** | Sink (while flying). With neither Space nor C held, you hover. |

Climbing and sinking use the Jump and Crouch keys, so they follow any rebinding.

## How it works

1. **Ready.** Press H while walking normally. You can't take off while stunned, during a knuckle lunge, in cheat flight, in a menu or while driving.
2. **Flying** (`flightSeconds`, 8 s; 10 s before playtest round 2). The hat lifts you about 2 m (`liftOffSpeed`), then you steer, climb and sink. Climbing and sinking are slow (`climbSpeed` 2.5 m/s) and lazy (`verticalAcceleration` 4 m/s², about 0.6 s to reach full speed). **Height limit:** a flight can't go higher than `maxHeight` (12 m) above the point it took off from. That takes about 5 s of climbing. The climb eases off over the last 1.5 m, and the player is held under the limit whatever happens. Walls and ceilings still block you.
3. **Gliding.** When the flight time runs out (or you press H again), the propeller slows and you sink at a steady `glideFallSpeed` (2.2 m/s). You can still steer at `glideSpeed` (5 m/s). Speed never builds up, so the landing is always soft. The game has no fall damage anyway, but the glide would keep it safe if fall damage is added.
4. **Cooldown** (`cooldownSeconds`, 60 s; 40 s before playtest round 2), counted from the moment you land.

Other things that end a flight:

- Anything that takes the player over (a car, a cutscene, death, cheat mode) ends the flight at once and starts the cooldown.
- A respawn or stage reset (`FirstPersonController.ResetMotion`) makes the hat ready again.

## What you see

- **The model.** A six-panel beanie cap in red, green, blue and yellow, with white seams, a blue brim, three beads on a stalk and a blue two-blade propeller. It follows the reference picture. A dark chin strap runs from the band round under the chin, with a little brass buckle on the wearer's left. It's modelled in Blender by [`tools/blender/propeller_hat.py`](../tools/blender/propeller_hat.py) and exported to `Assets/Resources/SignalLost/PropellerHat.fbx`. The `.blend` file and a preview are in `art/propeller-hat/`. The model has two parts, `Cap` and `Propeller`, and the propeller's origin is at its hub.
- **On the player, in the world.** The hat sits on the head of the player's [body](player-body.md) whenever it is owned, strapped on in place of the work cap or bush hat. In first person the body and the cap only cast shadows, so the hat never covers the view: you see its **shadow** only. The propeller only casts a shadow too, so it isn't seen when you look up (Lawson and Adam, 12-06); it shows in third person. In flight the propeller spins at 9 turns a second, and at 2.5 while gliding. The shadow shows the body hanging limp under the hat and being dragged along.
- **Third person in flight.** When the hat lifts off, the view eases out (0.45 s) to 3.6 m behind and 0.5 m above the eyes. There you see the whole body dangling from the hat and being dragged along. The view still turns with the mouse, and the movement keys still steer relative to it. The camera pulls in when a wall is behind it. On landing, it eases back into the eyes. The tools held in view are hidden while the view is out, and the body's arms go back to hanging limp.
- **On the mechanic figure.** The pockets menu's Gear figure and the body seen in the voyage cutscene wear the propeller hat whenever the player owns it. It **replaces** the mechanic's own hat: `MechanicModel.WearPropellerHat` hides the cap, peak and badge (or the bush hat, its band and the goggles) and puts the propeller hat in their place, so the two never stack. In the menu its propeller turns slowly.
- **Gear in flight (Christian, 12-06).** The laser, the scanner, the fists and the flask work in flight as on foot, and now show it: in the third-person flight view an arm that is doing something plays its arm clip on the body, reaching from the body's own shoulder (the way the first-person shadow arm does), with the laser or scanner in the body's hand. While the hands are busy (a swing, a charge, the scanner up, the fists out, a swig) the body turns to face where you aim instead of trailing along the flight, for 0.6 s after. Just holding the laser keeps the trail.
- **HUD.** A small panel above the left end of the status bar, shown once the hat is owned. It fades out with the status bar in the pause menu and other full-screen menus (12-06). Its icon is a pixel-art drawing of the modelled hat (`Resources/SignalLost/PropellerHatIcon.png`, 48 px frames). `tools/blender/propeller_hat.py` renders it from the Blender model in four frames, the propeller a quarter of a half turn apart, and the HUD steps through them as the real propeller spins. The bar shows the flight time left (orange near the end), then the recharge filling up. The text line says "Ready to fly", "Flying 4.2s (Space up, C down)", "Out of puff: gliding down" or "Recharging 12.3s".

## Code

- `Player/PropellerHat.cs` handles the state (Ready, Flying, Gliding, Cooldown), the timers, ownership, the H key and the propeller's spin. `Player/PlayerBody.cs` wears the model on the body's head. Every tunable value is a serialized field on the component. `FirstPersonController` adds the component at start-up, like `PlayerDodge`, so no scene or prefab needs changing. To tune it, add the component to the player prefab yourself and the controller will use that one.
- `Player/HatCamera.cs` is the flight camera (see the third person bullet above). The camera only moves while it draws. Its transform stays in the eyes for the rest of the frame, so aiming, the interaction ray and the steering still work from the eyes. While the view is out it turns on `PlayerBody.ThirdPerson` and hides everything under the camera with `Renderer.forceRenderingOff`. Its distance, height, ease time and wall margin are serialized fields. `FirstPersonController` adds it at start-up.
- `FirstPersonController.HatFly` does the movement while the hat is airborne. It keeps the CharacterController and its collisions on.
- `Core/KeyBindings.cs` has the binding `propeller_hat`, which defaults to H.
- `UI/GameHud.cs` draws the hat panel, in `UpdateHat`.
- `Player/MechanicModel.cs` has `WearPropellerHat`, used by `UI/GearFigure.cs` (the pockets menu) and `World/IslandVoyage.cs` (the voyage body). `PropellerHat.OwnedWith(upgrades)` says whether those figures should wear it.

## Buying it

Adam's request (12-06): Eugene sells the hat cheaply. At first every shop stocked it; in playtest round 2 only the desert's; since round 3 (12-07) the Tutorial's, from the Chief Toad's defeat on. The shop never mentions flying, and once bought it replaces the orange cap for the rest of the game, cutscenes included.

- **The upgrade:** `propeller_hat`, "Propeller Hat", in the Suit tab, for 5 scrap metal. Its description is just "A propeller hat...?". Its region is `UpgradeRegion.Tutorial`, so only the Tutorial's shop stocks it, until it's bought, and only once the Chief Toad is beaten (`MerchantMenuUi.HatOnSale`: the Tutorial's story is at `ToadBeaten` or later; outside the Tutorial's story nothing holds it back). (`Upgrade.AnyShop` still exists but nothing uses it now.)
- **Eugene's pitch:** the first time the Tutorial's shop opens after the Chief Toad's defeat, if the hat isn't owned, `MerchantMenuUi.OfferPropellerHat` opens the Suit tab with the hat selected and shows Eugene's line under the list: Eugene: "A propeller hat...?". It happens once per run: `CampSave.HatOffered` is saved, and New Game clears it. Its icon is the first frame of the HUD's pixel-art hat (`ItemCatalog.Icon` falls back to it).
- **Ownership:** `PropellerHat.Owned` is true if any of these is true:
  - the pockets hold an upgrade with `Upgrade.PropellerHat` (`PlayerUpgrades.Apply`);
  - the purchase is saved: the pockets don't carry between scenes yet, so a purchase from the shop is kept in the camp save (`CampSave.HasPropellerHat`), which New Game clears;
  - `PropellerHat.OwnedForTesting` is set. It is now `false`.
- **Who wears it:** the player's body, the pockets-menu figure, the voyage figure, the drone-cam and boss-combo stand-ins (`PropellerHat.PlayerOwns`) and the ending's cockpit pilot. The opening, the Tutorial drag-out and anything before the desert come before the shop, so they keep the cap.
- **Dev menu:** a jump buys the upgrades of the islands already passed, so any jump past the Tutorial arrives with the hat, and the Wasteland's playtest loadout buys everything, hat included. Neither touches the save.
- **Possible follow-up:** tiers that change `flightSeconds` and `cooldownSeconds`. That needs new fields on `Upgrade`, applied in `PlayerUpgrades.Apply`.

**Checked (12-06):** `tools/unity/HatShopSmoke.cs`, in batch Play mode in a copy of the project, passed all 23 checks:
- the catalog entry, its cost and description, and the icon;
- no hat and the cap on at the start;
- the hat stocked in all four shops;
- buying it takes the scrap, saves it, puts the hat on the body and takes it off the shelf;
- in the Mudlands, loaded afterwards, the hat is still owned and worn, and that shop doesn't sell it;
- a cutscene figure wears it;
- clearing the save takes it away.

**Not checked:** the shop's on-screen row by eye, a dev-menu jump, and a hand play-through.

**Checked (12-06, playtest round 2):** HatShopSmoke passed again (29 checks): only the desert's shop stocks it; the first desert open selects it and shows Eugene's line, saved as offered, and the second open doesn't; 8 s and 60 s; in first person every hat renderer, propeller included, is shadow-only. FinaleSmoke checks that a jump to the final boss has the hat.
**Not checked:** Eugene's line on screen by eye, and the desert level played through by hand.

## Checked

These were checked in a disposable copy of the project under %TEMP%, in batch mode, in MovementGraybox and the Testing Sandbox (12-06, after the second pass):

- the scripts compile;
- in Play mode, the hat is owned and ready from the start;
- it lifts off about 2 m;
- the model shows and the propeller spins (since the third pass, on the body's head: see [player body](player-body.md#checked));
- the player holds height while hovering;
- the height limit: put 3 m above it, the player is back under it within two frames, and the limit is 12 m above the take-off point;
- on a meadow and a desert mechanic figure, the propeller hat replaces the cap (3 parts) and the bush hat (6 parts), wearing it twice doesn't add a second hat, and taking it off brings the old hat back;
- the HUD panel shows, its icon is the 192x48 pixel strip, point-filtered, and the frames change as the propeller spins (Testing Sandbox);
- the flight runs out into a glide after 10 s, and the glide sinks at a steady 2.2 m/s;
- landing starts the 40 s cooldown, and the hat can't be used again during it;
- the hat comes back to ready after the cooldown;
- pressing H in flight starts an early glide;
- the flight camera (after the fourth pass, MovementGraybox and the Testing Sandbox):
  - in flight the view draws from 3.6 m behind and 0.5 m above the eyes, and the camera's transform stays at eye height (1.6 m);
  - the whole body draws (no shadow-only parts);
  - all 124 first-person hand and tool parts are hidden (Testing Sandbox);
  - with a wall put 1.6 m behind, the view pulls in to 1.4 m, and it eases back out to 3.6 m once the wall is gone;
  - after landing, the view is back in the eyes, the arms and tools show again, and the body is back to shadow-only;
  - pictures of each step looked right.

**Not checked:** how the flight camera feels in play, and the HUD's world-space markers in flight (they may still be placed for the eyes and not for the drawn view); steering and climbing with real keys (batch mode can't capture the mouse, so movement input is off), how the flight feels, how the HUD panel and icon look on screen, and the pockets menu and voyage cutscene themselves (the swap was checked on figures built the same way).

## No-fly spots (12-07)

`PropellerHat.Forbid(owner, reason)` / `Allow(owner)` keep the hat folded while any owner forbids it: it won't take off (a soft click instead), a flight or glide already going drops out of the sky, and the HUD line shows the reason. The Mudlands' Three Gongs job uses it within 55 m of the gongs (Adam: no flying over the stepping stones).

**Removed (12-07):** `tools/unity/HatShopSmoke.cs` is deleted. The hat is owned from the start and is no longer sold, so the shop test it ran no longer applies.
