# Cutscenes

A small, reusable system for in-engine cutscenes, written as drone footage. A camera flies round the scene in third person, with the mechanic's stand-in figure in shot. Added 12-06 (overnight) for the final boss's intro and ending, and used again for the tutorial's crash opening.

Related: [final boss](final-boss.md#the-intro-and-the-ending-12-06-overnight), [tutorial](tutorial.md), [design](design.md#cutscenes-12-06-overnight).

## What a cutscene does

While one plays (`CutscenePlayer`):

- **The player:** held in place (`FirstPersonController.Hold`), with the CharacterController off so the scene can place them. They can't be hurt (`Health.Guard`).
- **The HUD:** every overlay canvas below the cutscene's layer is hidden, and checked again every 15 frames in case one appears.
- **Letterbox:** bars slide in.
- **Subtitles:** the game's usual subtitles show at the bottom.
- **Skipping:** holding **Space** for half a second skips to the next choice, or to the end. A choice always waits for the player.
- **Choices:** shown in a panel. Keys **1-9** (or the numpad) pick, or click; the cursor is freed while choosing.
- **The camera:** the shared `DroneCam`, the same one the boss briefings, the beam and the worm grab use. `FirstPerson()` hands the view back to the mechanic's eyes.
- **Cleanup:** when it ends, everything above is put back and the actors it owns are destroyed. `KeepBlackAtEnd()` leaves the screen black for a scene that fades into something else.

Only one cutscene plays at a time; `CutscenePlayer.Playing` says whether one is running.

## Writing one

A cutscene is a list of steps, built with a fluent builder (`Scripts/Cutscenes/Cutscene.cs`):

```csharp
Cutscene.Make("Ending: goodbyes")
    .Shot(() => from, () => lookAt, 45f)          // a cut (glide: true flies there)
    .Say("Mechanic", "Eugene. Boys. Thank you.")  // waits for the line
    .Do(() => Sfx.Play("crab_cheer", 0.9f))
    .Orbit(() => focus, 20f, 8f, 6f)              // distance, height, degrees a second
    .Run(MyCoroutine)                             // waits for a custom step
    .Together(Background)                         // runs alongside the next steps
    .Choice("What now?", new[] { "Spare", "Execute" }, i => verdict = i)
    .Branch(() => verdict == 0, spare, execute)
    .FadeOut().FadeIn()
    .Card("[insert credits]", "", 4f)
    .FirstPerson()
    .Play(onDone);
```

| Step | What it does |
| --- | --- |
| `Shot(from, at, fov, glide, showPlayer, follow)` | Drone camera at `from` looking at `at`. Both are functions, re-read every frame, so a shot can track something moving. |
| `Orbit(focus, distance, height, degreesPerSecond, startYaw)` | Circles a point. |
| `FirstPerson()` | Back to the player's eyes. |
| `Say` / `Line` | A subtitle. `Say` waits for it; `Line` doesn't. With no duration given, it scales with the line's length. |
| `Card(heading, sub, seconds)` | Fades to black and shows a caption. |
| `Choice(prompt, options, chosen)` | A numbered choice. `LastChoice` keeps the answer. |
| `Wait`, `Do`, `Run`, `Together`, `Branch`, `Then` | Timing, actions, custom coroutines, background coroutines, branches, and joining two cutscenes. |
| `FadeOut` / `FadeIn` | The screen fade. |
| `Move(actor, to, seconds, hop)` / `Face(actor, target)` | Moves an actor over the ground, or turns it. Moving the player makes their figure walk. |

Shot positions are usually written relative to the actors (`player + toward * 3 + up * 2`), so a scene still works if a level moves.

**Keep the camera's focus outside solid things.** The drone pulls itself in front of any wall between it and its focus. A focus inside a hull drags it through the plating.

### Actors

`CutsceneActor.Puppet(owner, prefab, at, rotation)` makes a lifeless stand-in from any prefab (Eugene, the cousins, Cavendish). Its scripts, agents, colliders and bodies are stripped before it wakes, so no AI, health bar or quest registers. A component another one requires is kept rather than causing an error.

The cutscene owns its puppets and destroys them when it ends. `Keep()` lets one outlive the cutscene, as the ending's crew does for the goodbyes.

### Posing the mechanic

The drone view's figure has a few overrides (on `DroneCam`) that reset when the camera is released:

| Override | Effect |
| --- | --- |
| `FigureWalking` | Swings the arms and legs. |
| `FigureLean` | Degrees back: 88 lies them on their back. |
| `FigureArmRaise` | The right arm, for the scotch and the laser. |
| `FigureArmsUp` | Both arms. |
| `FigureArm` | The right arm's transform, to hold props. |

## The cutscenes

| Cutscene | Where | Code |
| --- | --- | --- |
| The crash (opening) | Tutorial | `TutorialStory.DroneOpening` (`droneOpening` on; off plays the old first-person version) |
| Boss intro | Wasteland | `FinaleCutscenes.Intro` |
| The ending: fall, surrender, verdict, rebuild, goodbyes, flight, credits | Wasteland | `FinaleEnding` |

### The crash (opening)

1. A slow drone orbit of the burning wreck, with the mechanic coming to inside.
2. Cavendish climbs up to the smashed cockpit window: "Good heavens. Right, out you come, mechanic. Upsy-daisy."
3. He hauls them out head first onto the grass and backs off, pulling.
4. Two shots of him dragging them across the meadow by the shoulders: a low side-on shot, then one from overhead ("You're heavier than you look...", "...capybara...?", "Shh. Nearly there.").
5. Black, then the usual wake-up by the campfire and Cavendish's greeting.

### Boss intro

1. Drone footage of the mechanic and Eugene facing Cavendish, who kneels in the mech by the wreck. Shots go wide, past the mechanic's shoulder up at the cockpit, down from the cockpit, and side on.
2. The mech wakes on Cavendish's last line ("Oh, somebody is going to get hurt, mechanic...").
3. Back in first person, the fight starts. Eugene sends his cousins in ("Bucket Brothers! Get in there, boys!") and leaves; calling them back still works as before.

### The ending

1. **The fall:** the mech falls and blows apart; its parts fly and scatter.
2. **The surrender:** Cavendish crawls out of the wreck waving a white flag. The choice is **[1] Spare him** or **[2] Execute him**.
   - **Spare:** he takes the dock's raft and sails off, and a winged sky whale bursts out of the sea and swallows him and the raft. The mechanic: "Well... karma is a beach." / "He had it coming anyway, I guess."
   - **Execute:** the mechanic raises the laser and the beam vaporises him, leaving a heap of ash.
3. **The rebuild:** a timelapse of three days and nights in 14 seconds. The mechanic, Eugene and the cousins hop round the ship as sparks fly, the scattered parts are hauled away, and the burnt ship becomes the clean one.
4. **Goodbyes (in play):**
   - **E on Eugene:** the thanks and goodbyes.
   - **E on the ship:** boarding.
5. **The flight:**
   - In the cockpit: two swigs of scotch.
   - Take-off, then space: stars and the planet below.
   - The nav computer plots a course to **the Lucky Comet** (a space casino), then the ship orbits it.
6. **Credits:** a fade to black reading **[insert credits]**. Any key then goes back to the main menu.

## Testing

Both smoke tests ran in a copy of the project, not in the open editor:

- `tools/unity/EndingSmoke.cs` jumps to the mech's defeat and plays the whole ending. It spares by default; `-endingExecute` takes the execute branch. With `-finaleRender` it saves stills (`Logs/Finale_Ending_*.png`).
- `tools/unity/FinaleSmoke.cs` checks the intro.
- `tools/unity/TutorialStorySmoke.cs` checks the crash opening (`Logs/Story_Cockpit/Window/HauledOut/Dragged.png`).

Not yet checked by hand in the editor: timing, feel, and whether the subtitles keep pace with the shots.
