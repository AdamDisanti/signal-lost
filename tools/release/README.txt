SIGNAL LOST - BETA 1.0
Version: 1.0.0-beta
Source revision: {REVISION}
Built with Unity 6000.6.2f1 (Universal Render Pipeline), {PLATFORM}.

Developed by Adam Disanti, Amanda Go, Christian Reyes, Lawson Gober and Nicole Langel
University of Central Florida, AI For Game Programming
Repository: https://github.com/AdamDisanti/signal-lost


HOW TO START THE GAME
---------------------
No parameter files, installs or special steps are needed.

{HOWTO}

The game opens full screen at your desktop resolution. Settings > Video >
Display switches it to a window.

This is an unsigned student build. {UNSIGNED}

Choose New Game on the title screen and pick an empty save slot. The prologue
cutscene plays, then the first island (Crash Meadow). Hold Space to skip any
cutscene. The game autosaves as you play; Esc > Save Game saves by hand
outside combat. Continue (title screen) loads the latest save, and Load Game
picks any of the three slots. After the final boss, the ending and the
credits play, then the game returns to the title screen.


CONTROLS (keyboard and mouse; all rebindable in Settings > Controls)
--------------------------------------------------------------------
Move: W A S D           Look: mouse            Sprint: Left Shift
Jump: Space             Crouch / slide: C      Dodge: Left Alt
Laser combo / punch: left mouse (both buttons together: smash)
Charge bolt (hold) / magnet pull: right mouse
Mining laser: 1         Scanner: 2             Fists: 3
(The mouse wheel cycles 1-2-3.)
Drink from the flask (heals; eats a Mystery Snack first if you have one): F
Take a Hangover Pill: 4
Talk / pick up / next line: E                  Radio Cavendish: R
Pockets (inventory): Tab                       Propeller hat: H
Call Eugene's crew (final boss): G             Pause / back: Esc
A gamepad also works for the basic controls.


DEVELOPER MODE (for grading or to skip ahead)
---------------------------------------------
The whole game takes several hours. A developer menu is built into this
release so any part of it can be reached quickly:

  Settings > Developer
  - from the title screen: Settings > Developer tab
  - during play: press Esc to pause, choose Settings, then the Developer tab

Pick an island on the left; its quests are listed on the right.
  - "From the start" begins that island with everything before it already
    played (earlier bosses beaten, upgrades and supplies in your pockets).
  - "Go" on any quest jumps straight to it. The game plays the earlier quests
    for you behind a black screen; this takes a few seconds.
  - The Desert Dunes list ends with "Boss skip" rows that put you in front of
    Briarwing or Pitchclaw (these need you to be in an island already).
The buttons underneath include:
  - God mode: no damage taken, your hits do 9999, and you can fly and pass
    through walls (Space up, C down, Shift fast).
  - Complete current quest, and Previous island / Next island.

The islands, in story order: Crash Meadow (tutorial), Crystal Caves,
Mudlands, Desert Dunes, Wasteland (final boss and the ending).


KNOWN, UNFIXED BUGS
-------------------
None known at release.


SAVE DATA
---------
Saves, settings and Player.log are kept in:
{SAVES}
Delete that folder to start completely fresh.


THIRD-PARTY ITEMS AND LICENSES
------------------------------
Everything not listed here was made by the team for Signal Lost: all levels,
models, textures, animations, shaders, sound effects and code. No asset-store
packs, Creative Commons assets, sample/demo levels or downloaded models,
textures or sounds are used. Models were built in Blender from the team's own
scripts, sound effects were synthesized by the team's own script
(oscillators and filtered noise), and AI coding/asset tools were used as
development aids; their output is the team's own project content.

Music
  - Title-screen music ("Signal lost main menu music"): composed by Noah
    Thomas, a friend of the team, and used in Signal Lost with permission.
    Not under a Creative Commons license.

Fonts
  - Liberation Sans (the game's font, via TextMesh Pro): Google Corporation /
    Red Hat, Inc. SIL Open Font License 1.1. The license text is kept in the
    project at signal-lost/Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt.

Engine and programming libraries (all by Unity Technologies, used under the
Unity Terms of Service / Unity Companion License)
  - Unity 6 engine (6000.6.2f1)
  - Universal Render Pipeline (rendering, post-processing)
  - Input System (controls and rebinding)
  - AI Navigation (NavMesh building and pathfinding for enemies and NPCs).
    All enemy and NPC behaviour (states, attacks, bosses) is the team's own
    code; Unity's NavMesh is the only third-party pathfinding.
  - uGUI and TextMesh Pro (menus and HUD text), Timeline

Levels
  - No complete or partial third-party levels. The project was started from
    Unity's empty Universal 3D template (render-pipeline settings only); its
    sample scene is not part of the game.

Tools used to make content (not shipped): Blender 5.3, Python (numpy/scipy for
the sound script), Unity Editor.


REPORTING A PROBLEM
-------------------
Please include the steps, a screenshot, and Player.log from the save-data
folder above, plus the source revision printed at the top of this file.
