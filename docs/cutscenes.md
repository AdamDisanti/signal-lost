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
    .Card("Three days later", "", 4f)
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
| The night before (Prologue) | Prologue | `Story/Prologue.cs` (scene built by `Editor/PrologueBuilder.cs`) |
| The fall and the crash (opening) | Tutorial | `CrashFall`, then `TutorialStory.DroneOpening` (`droneOpening` on; off plays the old first-person version) |
| Boss intro | Wasteland | `FinaleCutscenes.Intro` |
| The ending: fall, surrender, verdict, rebuild, goodbyes, flight, credits | Wasteland | `FinaleEnding` |

### The night before (Prologue)

New Game plays the Prologue scene first. It then loads the Tutorial in black; a build without it goes straight to the Tutorial. The scene holds only the shared Player and GameSystems prefabs, a sun, and the director. The director builds space at runtime: stars, the planet (the Blender world of our islands, `tools/blender/planet.py`, turned so Crash Meadow rolls round to face the ship as it nears), and the repaired ship with its clutter on and its thrusters lit. The ship sits still and the planet comes to meet it.

1. **Outside, 8 s.** The GRS Rusty Wrench cruises with blue thrusters and space dust streaming past, the planet a speck ahead. "1 day ago..." types on, then "The GRS Rusty Wrench. One mechanic aboard. Autopilot engaged."
2. **The cab camera, 15 s.** The dashcam's view of the mechanic at the controls, with corner brackets, REC, a clock and "AUTOPILOT: ON · PILOT: TECHNICALLY". They alternate burger bites (munching) with swigs from a green bottle (glug, hiccup), played on the rigged body (`CutsceneMechanic`, clips CabBite and CabSwig) from a wider dashcam up and to the right, so the cap stays clear of the face. The cockpit is a tip of bottles and fast food (the ship's clutter layer).
   - Ship: "Autopilot reminder: a pilot is legally required to be... piloting."
   - Mechanic: "Mm-hm. I'm piloting. I'm piloting this burger."
   - Ship: "That is your fifth burger."
   - Mechanic: "Five's a nice round number. Like a burger."
3. **The pilot's seat, first person.** The instruments, the bottles on the glare shield, the planet over the dash. Mechanic: "Right. Inbound to... whatever that is. Nightcap time."
   - A big scotch comes up to the lens and is chugged in three glugs, then "ahh" and a burp.
   - From here the view swims harder (the flask's drunk vision, `PlayerFlask.ExtraDaze`, plus a sway), and the planet swells until it fills the canopy.
   - Ship: "Proximity alert. There is a planet ahead." Mechanic: "Pfft. Planets are huge. I'd see one coming."
   - The alarm: a red pulse and pings. Ship: "PULL UP. PULL UP. PULL--" Mechanic: "...five more minutes..."
4. **Blackout.** The eyelids droop, open once, and shut.

Hold Space skips it into the Tutorial.

### The fall and the crash (opening)

0. **The fall** (`Story/CrashFall.cs`, 12-06). A copy of the repaired ship (clutter off) comes down along the trench's line. It heats up (its paint glows orange inside a re-entry glow) and trails fire and smoke. The wreck, its fires, its lamp, the wreckage and the pickups are hidden until it lands.
   - **From the beach,** on a long lens, it comes in from the sea. The fog is off for this shot only, so it doesn't fade into the sky.
   - **Beside it,** chasing it down: the wings and fin tear off, then the pods, legs and antenna. The parts tumble away burning. Mechanic: "...huh? Why is it so... warm...?" Ship: "Warning: hull temperature is... yes."
   - **From beside the trench:** the impact. A flash, the blast, dirt and smoke, a hard shake. The copy goes and the real wreck is there.
   - **Black.** Skipping jumps straight to the wreck.
1. A slow drone orbit of the burning wreck, with the mechanic coming to inside.
2. Cavendish climbs up to the smashed cockpit window: "Good heavens. Right, out you come, mechanic. Upsy-daisy."
3. He hauls them out head first onto the grass and backs off, pulling.
4. Two shots of him dragging them across the meadow, the limp body's wrists pinned to his mouth (`CutsceneMechanic`, clip Dragged): a low side-on shot, then one from overhead ("You're heavier than you look...", "...capybara...?", "Shh. Nearly there.").
5. Black, then the usual wake-up by the campfire and Cavendish's greeting.

### Boss intro

1. Drone footage of the mechanic and Eugene facing Cavendish, who kneels in the mech by the wreck. Shots go wide, past the mechanic's shoulder up at the cockpit, down from the cockpit, and side on.
2. The mech wakes on Cavendish's last line ("Oh, somebody is going to get hurt, mechanic...").
3. Back in first person, the fight starts. Eugene sends his cousins in ("Bucket Brothers! Get in there, boys!") and leaves; calling them back still works as before.

### The ending

1. **The fall:** the mech falls and blows apart; its parts fly and scatter.
2. **The surrender:** Cavendish crawls out of the wreck waving a white flag ("I yield! Mercy, mechanic."). The mechanic walks him away from the wreck, down toward the dock ("Not here. Walk. Down to the water. Slowly."), and the talk and the choice happen on open ground there, at least 30 m from the mech. The choice is **[1] Spare him** or **[2] Execute him**.
   - **Spare** (unchanged in spirit): he leaves his white flag as a memento, takes the dock's raft and sails off, and the winged sky whale bursts out of the sea and swallows him and the raft. The mechanic: "Well... karma is a beach." / "He had it coming anyway, I guess."
   - **Execute (12-06):** the beam fires and Cavendish dives clear ("Ha! Missed me!"), leaving a scorch mark and his flag in the dirt. He runs to the dock, hops onto the raft and casts off. The mechanic keeps shooting after him: seven bolts, all wide, splashing round the raft, the barrel smoking more with each one, until the laser fizzles and steams ("Come on... come ON! Overheated?! NOW?!"). Then the whale gets him anyway: "...Huh. The whale's a better shot than me." / "Well. Karma is a beach."
3. **The rebuild (12-06):** a timelapse of three days and nights in 18 seconds, orbiting the ship. In shifts, the mechanic, Eugene and the cousins:
   - work round the ship's hull (they walk round it, never through it, with sparks and tool sounds while they work);
   - take apart the beaten mech, whose parts are first hauled into a heap beside the ship. The heap shrinks each night until it is gone;
   - clear every piece of wreckage off the island;
   - put up camp where the old ruined camp stood.

   The burnt wreck is repaired into the [Blender ship](repaired-ship.md) in stages, one a day: the wings and fin, then the pods and dressing, then the hull. The smoke stops on day two. With the hull on, the ship stands up level on her landing legs. A last shot shows the camp, with every trophy stand and one more, empty: "And the boys put the camp back up. Every trophy on the rack, pal. We even saved you a spot."
4. **Goodbyes (in play):**
   - Eugene hands over **Cavendish's White Flag** (an item card), and the quest reads "Set Cavendish's White Flag on the new trophy stand at camp."
   - **E on the new stand:** the flag goes on display. Until then Eugene isn't ready to be thanked.
   - **E on Eugene:** the thanks and goodbyes.
   - **E on the ship:** boarding.
5. **The flight** (12-06, Adam: like Subnautica's ending; a close adaptation; `Finale/FinaleFlight.cs`):
   1. **Board:** in the cockpit, seen from the dashcam, two swigs of scotch (the rigged body, clip CabSwig; wearing the propeller hat if it's owned).
   2. **Countdown:** from the pilot's seat, through the canopy. The ship's computer: "Launch sequence engaged. All systems are... technically go." The count runs 5 to 1 in big cyan numbers, the belly thrusters spooling up.
   3. **Lift-off:** from low behind the crabs, who hop and wave as she rises on her blue belly thrusters in a cloud of dust. Eugene: "Go get 'em, pal! And don't forget to write!"
   4. **Over the camp:** she turns toward the crabs' camp, the mains light, and she roars out over it, climbing.
   5. **The sky whale:** from the pilot's seat, the whale glides past the canopy. "Whoa! ...Hey there, big fella." / "Thanks for taking out the trash."
   6. **The clouds:** cloud banks rush past and white out the canopy. Out the top, it's black and full of stars.
   7. **Space:** "Space. Sweet, empty, capybara-free space." Then Cavendish's junk tumbles past: crates (one flying his white flag), barrels, plates, a pool float and a PROPERTY OF CAVENDISH sign. "...Mostly empty. Is that Cavendish's junk?!" / "He's been dumping it in orbit. Of course he has."
   8. **The gravity turn:** she eases level as the sun rises over the planet's edge (the same Blender planet, the Wasteland behind and below, the other islands ahead), with a flash as it crests. "...Now that's a sunrise."
   9. **The nav computer** plots a course to **the Lucky Comet**.
   10. **The warp:** "Warp drive charged." / "Hold on to your hat!" Blue and white streaks rush past, sparks crackle over the hull, the view widens, and it whites out.
   11. **Arrival:** out of the white, the Lucky Comet. "The Lucky Comet. Tonight, my luck changes."
   12. **The bar tab** (the joke card, on black): the casino has kept his tab.
       - Scotch (house), 212 glasses
       - Scotch (the good stuff), "borrowed"
       - Karaoke damages: "Fly Me to the Moon", nine times
       - Cavendish's tab (you co-signed, apparently)
       - Interest, three years: yes

       Total: 67,490 cr + yes, stamped OVERDUE. "Please do not land on the roulette tables again."

       It stays on screen until the player presses any key (or a mouse button, or the pad's A or Start). A faint, pulsing "Press any key" fades in under it 1.2 s after it finishes writing out. Then the credits (Adam, playtest round 2, 12-06). `FinaleEnding.ReceiptWaiting` and `ContinueFromReceipt()` are there for tests.
6. **Credits:** a fade to black, then the credits roll up the screen. They open with **Developed by** and the five names (Adam Disanti, Amanda Go, Christian Reyes, Lawson Gober, Nicole Langel; no roles, Adam 12-07), then **University of Central Florida, AI For Game Programming**. The cast, the tools and the asset notes (from [assets](assets.md)) follow. Any key skips to the end. "Thanks for playing" follows, and any key then goes back to the main menu. The names and course live in `Finale/Credits.cs`.

## Testing

Both smoke tests ran in a copy of the project, not in the open editor:

- `tools/unity/EndingSmoke.cs` jumps to the mech's defeat and plays the whole ending. It spares by default; `-endingExecute` takes the execute branch. It follows the flight beat by beat (`FinaleEnding.FlightBeat`), with stills of each. It also checks the parley's distance from the mech, the dodge, the raft escape and the missed shots, each repair stage, the heap and the island's wreckage going, the camp's 11 stands, and placing the flag. With `-finaleRender` it saves stills (`Logs/Finale_Ending_*.png`).
- `tools/unity/FinaleSmoke.cs` checks the intro.
- `tools/unity/TutorialStorySmoke.cs` checks the crash opening (`Logs/Story_Cockpit/Window/HauledOut/Dragged.png`).
- `tools/unity/PrologueSmoke.cs` plays the Prologue beat by beat (`Prologue.Beat`), into the Tutorial and its fall (`CrashFall.Beat`). It checks the caption, the burger or bottle in hand, the scotch, the drunk vision, the planet filling the canopy, loading the Tutorial in black, the wreck hidden then shown, the wings torn off, and no errors. `-prologueSkip` holds Space through both instead. With `-finaleRender` it saves stills (`Logs/Finale_Prologue_*.png`).

Not yet checked by hand in the editor: timing, feel, and whether the subtitles keep pace with the shots.
