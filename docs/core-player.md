# Shared player, HUD and menus

The game-wide player and UI from the 10-22-26 meeting notes. Every playable scene uses them: Tutorial, Testing Sandbox, Desert Dunes and [Crystal Caves](crystal-caves.md). They supersede the old [Player HUD](hud.md) and the tutorial-only player.

## Prefabs

All prefabs are in `signal-lost/Assets/Prefabs/Core/` and are built by `Editor/CorePrefabBuilder.cs` (**Signal Lost > Core > Build Player & Game Systems Prefabs**).

| Prefab | What it is |
| --- | --- |
| `Player` | The first-person player with the tuned mining laser, scanner rig and drunk-vision volume. It carries single-purpose components (below). |
| `GameSystems` | Brings up the HUD, dialogue, overlay, pause menu and EventSystem, and applies saved settings. Put one in every playable scene. |
| `PlayerSpawnPoint` | Where the player respawns. The active one is `PlayerSpawnPoint.Current`. |
| `BaseCamp` | Cavendish's campsite with three trophy stands, the same in every level (built by `Editor/BaseCampBuilder.cs`). |

Player components:

| Component | Job |
| --- | --- |
| `PlayerGear` | Items (laser, scanner, flask), picking with 1 (laser), 2 (scanner), 3 (fists) and the mouse wheel (up 1-2-3, down 3-2-1), holstering, starting items, "new gear" cards |
| `PlayerFlask` | F to sip (1 s): heals 35 / 28 / 22 / 17 / 13 as you get drunker; one drink wears off every 15 s; the 6th sip blacks out ("SIGNAL LOST - BLACKOUT"). From the 3rd sip on, each one ends in a burp |
| `PlayerLife` | Death ("SIGNAL LOST") and blackout, fade, respawn at the spawn point, short wake-up |
| `PlayerStun` | Added when needed: a short stun (the Chief Toad's scream) with no moving, jumping, tools or flask, and a screen effect (`FirstPersonController.Stun`) |
| `PlayerInteractor` | E on whatever is under the crosshair (`IInteractable`) |
| `FirstPersonHands` | On-screen gloves |
| `WakeUpSequence` | Eyelid wake-ups (tutorial intro, respawns) |


## Movement

- WASD, Shift to sprint, Space to jump. (Up/down arrows also move; left/right arrows don't since 11-08, because they are the stage-skip testing tool.)
- **C** (tap) crouches or stands (only where there is headroom).
- **C held while sprinting** slides: a burst at 1.5× sprint speed that bleeds off; let go of C to stand up.
- **Slide cancel:** jump during a slide to keep its speed in the air. Landing with C still held slides again, so slide-jump chains outrun sprinting.

Tuning is on `FirstPersonController` ("Crouch and slide"). Upgrades can lengthen slides (`SlideDistanceScale`).

- **Jump smash (C in mid-air, laser out):** raises the laser and dives straight down. The landing shockwave does 15 to 60 damage depending on how high you dived from (0.8 m to 8 m; capped above that). Its radius is 2.5 to 5.5 m and it shoves things back. It takes over the airborne C press, so you don't crouch. `MiningLaser` adds the `JumpSmash` component to the player at runtime; its tuning is there.

## Testing tools

Two tools for testing, not part of the game (Lawson, 11-08). Both are rebindable on the Controls page, listed as "Testing tool: …", and every banner they show starts "TESTING TOOL".

### Cheat mode (End)

Press **End** to switch cheat mode on or off. A banner says which, and "TESTING TOOL: CHEAT MODE" shows in the top-left corner while it is on.

- **9999 damage:** every hit the player lands (bolts, the laser combo, the jump smash, anything else sourced from the player) does 9999. This is applied in `Health.TakeDamage`. Other sources, and the player's own hits on themselves, are unchanged. Friendly characters such as Eugene still can't be hurt.
- **Flying:** no gravity and no collisions.
  - WASD moves where you look; Space rises; C sinks; Shift goes fast (40 m/s instead of 12).
  - The deep-water rescue is off while flying.
  - Turning it off drops you from wherever you are.
- **God mode (12-06):** the player takes no damage at all while it is on, from anything, including the finale's reactor overload (`Health` refuses it). On a Mac keyboard without an End key, **fn + →** is End.
- It lasts for the play session (across scene loads) and is never saved.
- Code: `Core/CheatMode.cs`, the flight in `FirstPersonController.Fly`.

### Stage skip (left and right arrows)

**Right arrow** goes to the next stage and **left arrow** to the previous one, in the order the islands are sailed (final, 12-05): Crash Meadow (the tutorial), the Crystal Caves, the Mudlands, the Desert Dunes, then the Wasteland (the finale, kept last).

- **Earlier stages count as finished.** Arriving this way finishes every stage before the one you land in, the way playing it through would have left things:
  - the stage is cleared, so its boat sails on;
  - its bosses' ship parts are recovered, and its main ship part (the desert's Engine Core);
  - its bosses' trophies are on the camp stands. Going to the desert puts the Chief Toad's crown up. The Chop Shop's three go on the desert rack (stands 4-6) and the fang on a boss stand.
- **The stage you land in starts fresh,** with its own quests from the beginning.
- **Going back to the tutorial** has nothing before it to finish, so it starts over (things already finished stay finished).
- **Right arrow in the desert:** goes to the Wasteland (the finale) until the islands in between are added. **Right arrow in the Wasteland:** the ending isn't built, so it stays put with a message.
- **Where it works:** only in a stage scene, not in test scenes or the menu.
- **Saved:** the trophies it places are saved like real ones (New Game clears them). Everything else lasts for the play session.
- **Not carried:** upgrades and pockets aren't carried between scenes for anyone yet, so the tool doesn't add them.
- **The arrows:** the left and right arrows were a second set of strafe keys on `Player/Move`. They are removed from there so that walking with the arrows can't skip a stage. The up/down arrows and the UI's arrow navigation are unchanged.
- Code: `Progression/StageSkip.cs` (the stage list and what each counts as finished), the key check in `FirstPersonController`, and `ShipPartDrop.Record`.

### Skip to a desert boss (Page Up and Page Down, 12-06)

**Page Up** goes straight to Briarwing (the wyvern) and **Page Down** straight to Pitchclaw (the scorpion).

- **In the Desert Dunes,** everything before that boss is done as if played, through the same steps as the desert's "]" skip to Act 2: the conversations are taken as heard, the fry-up is cooked, the snatch is skipped, Act 2 runs through, Cindermaw is brought down for real and the leaks are sealed. The boss's gauntlet is cleared, so the boss comes out at once. If you are more than 60 m from it, you are put on the ground 22 m from it, facing it.
- **From another stage, or once that boss is beaten,** the desert loads fresh first (earlier islands count as finished, as with the arrows), then the skip runs.
- Briarwing takes a few seconds (the snatch drops you at its Roost). Pitchclaw takes longer, because Cindermaw's entrance plays out on the way.
- Code: `Progression/BossSkip.cs`, `DesertStory.BeginSkipToBoss`, and the key check in `FirstPersonController`.

## Moving a scene to the shared player

Use **Signal Lost > Scenes**, or `CoreSceneSetup.UpgradeToCorePlayer(scene, startingItems, stageGroup)`. It does the following:

- swaps the old player for the prefab, in the same spot;
- removes old HUDs and stray cameras;
- adds GameSystems and a spawn point;
- optionally adds a `StageReset`, which restores a group of objects on respawn.

## Hands

The hands stay fixed at the bottom of the screen, just above the status bar.

- **Look:** pudgy gloved hands: a puffy palm, short thick two-jointed fingers and a chunky thumb, with the cream cuff and the orange suit sleeve.
- **Right hand:** holds the laser (1), the scanner (2) or the fists (3); the mouse wheel cycles them (up forward, down back). Laser swings carry it along. With nothing out it closes into a fist.
  - **Laser:** the fist is wrapped round the real pistol grip, index finger under the trigger guard. The laser is carried 6 cm higher and 16 cm further out than before (`gripPosition` on the Player prefab, set by `CorePrefabBuilder`), so the arm holding it shows above the status bar.
  - **Scanner:** the fist grips the scanner's right-hand side rail, wrist tipped so the arm comes up from below.
  - The grips are measured against the real models and kept in `MechanicModel.LaserHold` / `ScannerHold`; the fingers use `Hand.Wrap(radius)`, which bends each finger round a handle of that thickness. They assume the hand scale of 1.2.
- **Left hand: the swig.** On F it reaches down out of view for the flask, brings it up from the lower left to the mouth (the neck just below the screen, the label toward you), tips the bottom up for a big swig with two gulps, and the head tips back about 10° (`swigHeadTilt`). Then it lowers the flask out of view and comes back up empty. At rest the fingers are relaxed and half open.
  - The whole drink is posed by moving the flask (neck position and tip angle); the hand follows it.
  - **Hold-to-chug ready:** the pose comes from `PoseDrink(raise, gulps)` in `FirstPersonHands`. The timed sip runs raise 0→1, two gulps, then 1→0. A hold-to-chug would keep `raise` at 1 for as long as the button is held and keep counting `gulps` (each whole number is one swallow). PlayerFlask would need its own change to keep the drink going.
- **Footsteps:** a soft, low bass note per step (pitched per surface), replacing the old crunch. **Switched off for now** (lead's request, 10-23): set `PlayerAudio.FootstepsEnabled` to bring them back.

The hands and the pockets menu's mechanic are built by the same code (`MechanicModel.cs`), so they always match, with no art assets:

- The gloves, the suit (legs, belly and chest) and the arms are each **one seamless, smooth mesh** (`SoftShape.cs`): rounded pieces melted together like clay, so there are no seams or lumps where parts meet. The gloves are skinned, so the fingers bend smoothly at their joints.
- Small details (cuffs, sleeves, belt, eyes, nose, cap, badge, boots) are separate rounded shapes.
- **Baked meshes:** the seamless meshes take a moment to build, so they are baked into `Resources/SignalLost/MechanicMeshes/` (one asset per mesh) with **Signal Lost > Models > Bake Mechanic Meshes** and loaded from there. If you change a shape in `MechanicModel.cs`, bump `MechanicModel.MeshVersion` and bake again. Without an up-to-date bake the game still works: it builds them when the scene starts (a short hitch) and warns in the Console.
- Colours, size, poses, finger grip and curl speed are at the top of `FirstPersonHands.cs`; the shapes and the body's proportions are in `MechanicModel.cs`.

## Drunk Driving (Mudlands)

`Scripts/Mudlands/Driving/DrunkDriving.cs` adds itself at runtime to whichever object has the `PlayerFlask` (no prefab change). It does nothing until the pockets hold the **Learner's Permit** key item; after that, holding the drink button for 0.3 s chugs the flask dry (`FirstPersonHands` poses it with the flask's `PoseDrink` hook) and summons a car instead of sipping. While driving, the walking controller is switched off, the player is parented to the seat and hidden, made invulnerable (hits damage the car instead) and a chase camera takes over. `PlayerFlask` gained three small hooks for it: `Actions`, `CancelSip()` and `AddDrinks(n)`. Details in [The Mudlands](mudlands.md#3-drunk-driving).

## HUD and menus

All UI is drawn in code on singleton canvases (`Scripts/UI/`), so there are no UI assets to import.

| Canvas | Sort order |
| --- | --- |
| Main menu | 10 |
| GameHud | 30 |
| GameplayOverlay (quest tracker, item cards) | 40 |
| Wake-up eyelids | 45 |
| DialogueUi | 50 |
| Pockets / Bucket & Barter (see [upgrades](upgrades.md)) | 60 |
| Pause | 70 |
| Screen fade | 80 |

- **GameHud:** a Signal Lost status bar along the bottom (Doom style) shows:
  - health;
  - flask and drunkenness;
  - the mechanic's reacting face;
  - what is in hand, with bolt and combo readiness;
  - sorted scrap.

  Around the crosshair: charge meter, hit marker and the target's name and health. Everything else keeps clear of the bar (`GameHud.BottomReserved`).
- **Compass (12-06):** a heading strip at the top centre of every level (`HudCompass`, built by GameHud and faded with the status bar). N, NE, E... slide past a fixed orange notch with a tick every 15 degrees, N in red, and the heading in degrees under the notch. **North is world +Z and east is +X** in every level; level builders and quest text must keep to that (Rotwood, "north-west of camp", is at -X +Z from the Mudlands camp). Boss bars and the boss-combo panel start below `HudCompass.TopInset` (58 reference pixels).
- **Pause menu (Esc):**
  - Continue, Save Game, Controls, Settings, Exit to Main Menu;
  - time and audio stop while it is open;
  - Save is a placeholder.
- **Settings:**
  - pages: Controls, Sound, Video;
  - stored in PlayerPrefs (`GameSettings`);
  - partly placeholder.
- **Controls page (11-07):** every keyboard/mouse control can be changed. Click its key, then press the new key or mouse button; Esc cancels. Taking a key that another control uses swaps the two. **Reset to defaults** restores everything. Gamepad buttons, Look and Pause/Esc are listed but fixed for now.
  - `Core/KeyBindings.cs` holds the bindings. Every component that copies the input actions calls `KeyBindings.Register`, so a change applies at once, in game or from the title screen. Menus that read keys themselves use `KeyBindings.WasPressed("interact")`, and on-screen hints use `KeyBindings.Hint("drink")`, so they follow rebinds.
  - **Save system hand-off:** `KeyBindings.Export()` / `Import(SaveData)` (or `ToJson` / `FromJson`) carry only the changed bindings, by stable Ids such as `jump` and `move_forward`. Until the save system merges, they are kept in PlayerPrefs by `Store` and `Load` in that file; replace those two methods.
- **Text padding (11-07):** every text box keeps the same gap on all four sides: `UiTheme.Pad` (26 px) for panels, cards and popups, `UiTheme.PadSmall` (16 px) for subtitles, speech bubbles and list rows, `UiTheme.PadLarge` (40 px) for the full-screen pockets and shop. Lay new text out from these.
- **Title screen** (`Scenes/MainMenu.unity`, `MainMenuScreen`):
  - a Terraria-style title over a code-drawn scene with a day-night cycle (11-07): the sun and moon arc across the sky, the sky runs dawn, noon blue, golden dusk and night, stars come out, the land darkens and the campfire glows brighter. One day lasts `MainMenuScreen.CycleSeconds` (150 s) and the screen opens at dusk;
  - New Game loads the Tutorial (`SceneNames.FirstLevel`);
  - Continue is a placeholder; Settings and Exit work.
- **Item cards** ("NEW GEAR"): stay up until the player presses **E** or Enter; several queue up. **Rule for all future tutorial pop-ups: never on a timer.**
- **Low health:** at 30 health or less the screen edges pulse red with a heartbeat (sound too) and "LOW HEALTH - drink [F]" appears; stronger the lower you go (`GameHud.LowHealth`).
- **Pause menu:** centred; Settings and Controls replace it in the middle (Back or Esc returns).
- **Pips:** the three combo pips drain right to left during the 2 s combo recharge; the top flask pip drains as the current drink wears off, a timer for the next sip.
- **Menus:** `UiMenus` tracks open menus, so full-screen ones hide the HUD and Esc closes the top one first.

## Verification

[CoreSystemsSmoke.cs](../tools/unity/CoreSystemsSmoke.cs) passes. It covers:

- the sandbox, desert and title screen;
- one camera, no old HUDs, starting gear and hands;
- drinking, pause, settings, the inventory and the merchant shop;
- death and respawn;
- the sandbox merchant's ten cousins waiting despawned.

Add `-coreRender` to save captures. These checks do not prove the feel of physical input.
