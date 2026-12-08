# Desert revamp: terrain and quests (draft, 11-22)

Lawson, 11-22: "revamp the desert quest system and have the boss interactions feel more natural and have the quests not just feel like a boss spawn flag ... more terrain variety for the desert with things like ravines/canyons, large rock formations, oasis's, desert trees ... the quests should take advantage of environmental design." He liked the variety and goofiness of the Mudlands quests (the driving test), and gave three seed ideas: Cavendish's omelet and the wyvern snatch, waves at the track before a boss, and mining oil for a thumper that disturbs the scorpion.

Status: **approved 11-22, being built**: terrain, Act 1 and Act 2 are built; Act 3 and the finale are next. This page replaces the job list in [desert-story.md](desert-story.md) once it is built; the boss fights in [desert-bosses.md](desert-bosses.md), the Core Worm fight and the lair stay as they are.

## Decisions (Lawson, 11-22)

| Question | Answer |
| --- | --- |
| Structure | **One chain**, one job at a time, like the Mudlands: the tracker shows only the current job, the scanner points only at its objectives, and every job ends with a report to Cavendish. |
| NPCs | **2-3 new NPCs** besides Cavendish and Eugene. |
| Map size | Grow from 320 m to **~440 m**. |
| Arenas | The three mini-boss arenas and the Core Worm's bowl and lair stay. They can move but must not be removed. |
| Models | All new models (NPCs, trees, rock formations, props) are made in Blender through the Blender MCP. |
| The chain | Approved as drafted below. |
| Rewards | Scrap, plus 3-4 desert upgrades in Eugene's shop, one unlocked per act. |
| Build order | Terrain first, with all new areas and models, so it can be walked; then the quests, act by act. |
| Doris | A comic scene only (the egg hunt, and a line after the snatch); no job of her own. |

## The new layout (440 m)

The map grows by 60 m on every side. To keep the risk low, the three arenas, the worm's bowl and the lair stay where they are. The new ground goes to the new outer ring and to the gaps between the arenas. Camp and the arrival dock move out to the new south shore.

| Area | Where (approx.) | What's there | Used by |
| --- | --- | --- | --- |
| **Camp and arrival dock** | South shore, (10, -170) | Cavendish, Eugene, the trophy rack, the camp fire (now a cooking spot) | Every report; the Omelet |
| **Mirage Springs** (oasis) | South-west, (-110, -120) | A spring-fed pond in a sandstone hollow, alien palms, reeds, a shaded hut. Home of **Doris** | Breakfast Run |
| **The Hoodoos** | West, (-150, -10) | Tall rock formations: a field of wind-carved hoodoos, balanced rocks and **the Big Arch**, a natural arch you can walk over. Nests sit on ledges and tops, reached by rock ramps | Breakfast Run |
| **Wreck Field / Briarwing's Roost** | (-62, -62), unchanged | Arena unchanged; the dunes round it get dead trees and thornwood | Briarwing |
| **Dustbowl Speedway** | East, salt flat round (110, -40) | The Scorch Raceway (arena, unchanged) becomes the infield of a bigger speedway: a cracked white salt flat, a ramshackle grandstand of hull plates, a pit garage, a flag tower. Home of **Marshal Mo** | Pit Crew Tryout, Main Event, Cindermaw |
| **Rattlesnake Canyon** | North-west, winding from the coast (-160, 110) down to the Buried Hull | A ravine 8-12 m deep, cut into a raised plateau: sheer layered walls, a narrow switchback, a rope bridge over its deepest part, oil seeps on its floor. **Old Gus's** claim and derrick at its mouth | Divining, Black Gold |
| **Buried Hull / Pitchclaw's Sump** | (-58, 62), unchanged | Arena unchanged; it now sits where the canyon opens out | Pitchclaw |
| **The Dry Wash** | From the canyon mouth south-east across the middle to the sea | A dried riverbed: a sunken, pebbled channel with dead trees and bleached driftwood, crossing the old crash streak | Travel, scenery |
| **Table Mesa** | North-east, (130, 110) | A big flat-topped mesa with a ramp path up; a lookout over the whole map | Scenery, short cut down to the Speedway |
| **Core Worm's bowl** | (38, 92), unchanged | Arena and lair unchanged. Gus's **thumper** is set up on the rim | The Thumper |
| **Departure dock** | North shore | Unchanged; since 11-22 its boat sails on to the Crystal Caves (the Mudlands is now sailed before the desert) | The end |

**Desert trees** are scattered by area: alien palms at the oasis, spiky Joshua-like "spindle trees" on the plateau and the flats, dead thorn trees in the Wash and round the Roost. The existing cacti, mesas, boulders and wreckage stay.

**Rocks and the canyon** are separate cliff meshes, like the Crystal Caves' cliff blocks. They aren't carved out of the 4 m terrain facets, which are too coarse for sheer walls. The terrain gets 2 m cells near paths, like the Mudlands.

## The cast

| Who | Where | What they are | Running gag |
| --- | --- | --- | --- |
| **Cavendish** | Camp | The capybara astronaut. Gives every job and takes every report | Everything is "for safe keeping"; he's hungry |
| **Eugene** | Camp | The hermit crab merchant. Restocks after reports | Unchanged |
| **Doris** (new) | Mirage Springs | A tall, unflappable alien ostrich-like bird who keeps the oasis as a "spa" (a towel on her head, cucumber slices) | Knows exactly whose eggs those are and says nothing useful about it |
| **Marshal Mo** (new) | Dustbowl Speedway | A meerkat race marshal with a megaphone, a chequered flag and far too much paperwork. Cousin of the Dish Meerkats | Everything needs a form; he ranks everything out of ten |
| **Old Gus** (new) | Rattlesnake Canyon | A deaf old tortoise prospector with a dowsing rod and a thumper of his own invention | Mishears everything; has been "about to strike it rich" for 80 years |

## The quest chain (11 jobs)

Each job ends with a report to Cavendish. He pays scrap, and Eugene restocks if there are desert upgrades to unlock. Then he gives the next job in the same conversation. As in the Mudlands, a job finished before it's given is caught up. The boss is never a spawn flag: each one turns up because of something the player did.

### Act 1: Breakfast (Briarwing)

1. **Breakfast Run.** Cavendish is starving: "I've seen nests all over the place. Abandoned, I'm sure." Collect **4 big speckled eggs** from nests around the map:
   - one on a hoodoo top;
   - one on top of the Big Arch;
   - one on a ledge in the Mirage Springs hollow;
   - one in a dead tree in the Wash.

   Each is a short climb up rock ramps and ledges. Doris at the oasis watches you take one: "Oh, those aren't mine, dear. Mine are the small ones. Those are... well. Enjoy your breakfast." Eggs carried: 4/4. Report: Cavendish is delighted and gets the pan out.
2. **Omelet du Jour.** A cooking mini-game at the camp fire, with Cavendish as a fussy sous-chef. Three steps, each with a small on-screen widget:
   - **Crack**: hit E as a ring closes, 4 eggs.
   - **Whisk**: alternate A/D to fill a bar before it drains.
   - **Flip**: release on the sweet spot of a swinging pan meter.

   Each step is graded, and Cavendish scores the omelet out of ten ("A seven. The shell is a bold choice."). A bad omelet is still eaten. You sit down on a log and eat (first-person bites). Then a screech, a shadow, and **Briarwing snatches you off your seat**. A scripted flight carries you over the Hoodoos to its Roost. It drops you on the sand by its empty nest, and the fight starts. Those were its eggs.
3. **Briarwing.** The duel as built. Beaten, it leaves its wing panels and the trophy. Report: "Its eggs? I'd never have guessed. Ostrich, I'd have said. Doris did look at me funny."

### Act 2: The Speedway (Cindermaw)

*(12-05: reworked for space as the Causeway Ruins, with Vrenn and his Skimmer in place of Marshal Mo and the go-kart; see Progress. The plan below is the original.)*

4. **Ruckus at the Track.** Cavendish has seen smoke and heard engines to the east. At the Dustbowl Speedway, Marshal Mo won't let you past the gate without a **Pit Pass**, and a Pit Pass needs a **Pit Crew Tryout**. It's a tyre change against the clock on a wrecked hover-kart: each of 4 wheels needs its 4 nuts (follow the shown keys fast), then "lollipop" (E) to release. You can fail it and retry ("Three out of ten. My nan's quicker, and she's a meerkat."). The time is graded.
5. **The Main Event.** Mo needs the track cleared for "the Main Event". Three waves on the oval, announced over his megaphone, with the start lights counting each wave in:
   - Spark Ticks;
   - Hubcap Armadillos rolling the banking;
   - a mixed wave with Jerry-Can Beetles.

   The kerbs and pillars matter. After the third wave the start lights go red, a rocket roar comes from the tunnel... and **Cindermaw** tears onto the track: it *is* the Main Event. Mo hides in the flag tower. The fight starts on the raceway with no adds, as built.
6. **Cindermaw.** The duel. Beaten: thruster and trophy. Mo gives you a laminated "Track Champion" card and a 10/10. Report.

### Act 3: Black Gold (Pitchclaw)

7. **Divining.** Cavendish sends you to Old Gus, the prospector in Rattlesnake Canyon, who "knows where the worm sleeps". Gus mishears everything. He wants oil for his thumper and shows you his dowsing rod... then lends you the idea instead: **your scanner** finds the 3 oil seeps hidden along the canyon floor. It's hot/cold by signal strength with no arrow, the scanner's own rule. Walk the switchback and the rope bridge, and plant one of Gus's stakes on each seep.
8. **Black Gold.** Gus drills the three stakes. While each **pump jack** fills a barrel (about 30 s), the noise draws **Snorkel Eels** and Spark Ticks out of the sand. Keep them off the pump; it stops while hit. Each full barrel rolls down to Gus. On the third, the canyon floor cracks, oil sprays from the sump, and **Pitchclaw** heaves itself out of the Buried Hull: you've been drilling into its pool. Gus: "SPEAK UP, SONNY, I CAN'T HEAR THE SCORPION."
9. **Pitchclaw.** The duel. Beaten: fuel tank and trophy. Report: Cavendish is told about the thumper and goes quiet.

### Finale: the Core Worm

10. **The Thumper.** Gus's thumper stands on the rim of the worm's old sand bowl. It needs fuel:
    - Carry Gus's 3 barrels to it one at a time, from the canyon mouth to the bowl. You walk at 70% speed while carrying, and the Jerry-Can Beetles go for the barrel.
    - Fill it, then pull the cord on the beat: E as the piston drops, 3 times, like starting a mower.
    - It thumps. The bowl ripples. The worm comes up under the thumper and swallows you, and the lair fight runs as built.

    Dying sends you back up with the thumper still running, ready to call the worm again. This replaces "set the third trophy on the rack".
11. **Daylight.** The way out as built (collapse, climb), then home: the fang on the rack, Cavendish's wrap-up, and the boat to the Crystal Caves.

## How it's built (plan)

- **Terrain** (`DesertDunesBuilder`):
  - Grow `MapSize` to 440 and add the new areas as their own builders: `BuildOasis`, `BuildHoodoos`, `BuildCanyon`, `BuildWash`, `BuildSpeedway`, `BuildTableMesa`.
  - Canyon walls and big formations are cliff meshes.
  - The existing seeds and layout inside the old map stay where they can, so the arenas and lair don't move.
- **Models** (Blender MCP, exported to the project):
  - the three NPCs, rigged with a few idle and talk poses;
  - alien palms, spindle trees and dead thorn trees;
  - hoodoos, balanced rocks, the Big Arch and canyon wall pieces;
  - the egg and nests, the camp pan, the hover-kart, Gus's pump jack, stakes, barrels and the thumper;
  - the grandstand and flag tower.
- **Story** (`DesertStory` rewritten on the Mudlands pattern):
  - One `Step` enum and one job at a time, with reports, pay and catch-up.
  - New small components: `EggNest`, `CookingMinigame`, `WyvernSnatch` (the scripted flight), `PitCrewTryout`, `WaveEvent` (the track waves), `OilSeep` and `PumpJack`, `CarriedBarrel`, `Thumper` (starts the existing worm ambush).
  - Boss arrivals hook into the existing `DesertMiniBoss` (no fight changes).
- **Tests:** a Play mode smoke on the copy that runs the whole chain through `CompleteCurrentForTests`, like the Mudlands, plus pictures of every new area.

## Progress

**Terrain, 11-22 (built, checked by builder validation and rendered pictures, not yet walked in Play mode):**
- **Map:** 440 m, on the same 4 m grid as before, so the bowl, the lair and the collapse sit on identical ground. The three arenas are unchanged, apart from turning a few degrees to face the camp's new spot.
- **Camp and spawn:** moved to the new south beach (camp at (9, -176), spawn at (0, -192)). The north dock moved out to the new north beach.
- **New areas:** `DesertDunesLandforms.cs`.
  - **Rattlesnake Canyon:** carved through a 12 m plateau that has two ramps. The floor is about 14 m wide between layered wall slabs, and **the Big Arch** spans it as a natural bridge, level with the plateau.
  - **The Dry Wash:** runs down to **Mirage Springs**, a hollow with a clear pond and palms.
  - **The Hoodoos:** 16 hoodoos, balanced rocks and rock fins, round a lookout rock with one ramp.
  - **Table Mesa:** 16 m high, with one ramp.
  - **Salt flat:** a pale crust beside the Scorch Raceway.
  - **Trees:** spindle trees on the flats, the plateau and the mesa; dead thorn trees along the Wash and round the Roost.
- **New scatter:** 18 mesas, 110 boulders and 52 cacti, all kept off the landforms.
- **Menu:** **Signal Lost > Desert > Apply Desert Revamp Terrain**. It rebuilds everything and reinstalls the current (old) story, which the new chain replaces next.
- **Models:** the Blender scenery (`tools/blender/desert_scenery.py`) and the three NPC models (`tools/blender/desert_npcs.py`) are exported.

**Terrain pass 2, 11-22 (Lawson: "make the canyon deeper and make the terrain look more natural as currently its pretty blocky"):**
- **Deeper canyon:** the plateau stands 20 m (it was 12), so the canyon is about 19 m deep. The plateau moved inland so the west beach no longer flattens its edge.
- **Ramps:** they run out past the cliff line as long tongues, so they stay walkable on the taller plateau.
- **Cliffs:** the boxy wall slabs are gone. Every cliff is now one continuous eroded rock face (`DesertDunesCliffs.cs`): the canyon's two walls and the outer cliffs of the plateau, Table Mesa and the lookout rock.
  - The face is built in uneven sandstone strata that step in and out as ledges. It leans back as it rises, bulges and hollows along its length, is buried at its foot, and folds over the land at its top.
  - A face only stands where at least 5 m of rock really rises behind it, so it fades out at canyon mouths and across ramps.
- **The Big Arch:** stretched so its deck spans the whole gap and its legs reach the deeper floor.
- **Old mesas:** the hexagonal prisms are replaced by three eroded Blender buttes. Each has near-vertical banded walls, the odd ledge and a scree skirt.
- **Salt flat:** a smooth-edged crust with a honeycomb of crack lines, instead of square tiles.

**Act 1, Breakfast, 11-22 (built; Play mode smoke passes on the test copy):**
- **The cast:** prefabs for Doris, Marshal Mo and Old Gus from the Blender models (`DesertNpcBuilder`, **Signal Lost > NPC > Build Desert Locals**).
  - Each is a new `NpcActor` role, `Local`, talkable under its own name, with `LocalIdle`: the head tracks the player and nods while talking, the body breathes, the arms gesture, and Doris's wings flap now and then.
  - Doris stands by the pond at Mirage Springs, Mo between the Scorch Raceway and the salt flat, and Gus in the canyon by its east mouth. Mo and Gus have small talk only, until Acts 2 and 3.
- **Breakfast Run:** Cavendish's new welcome sends you for four eggs.
  - The nests (Blender nest and egg) are on the lookout rock in the Hoodoos, on the Big Arch's deck, on the rim of Mirage Springs and in a dead tree in the Dry Wash.
  - Each is a `QuestTask` with a scanner signal. Doris comments when you take the springs egg, and has her own lines before and after the snatch.
- **Omelet du Jour:** `CookingStation` on the camp fire, with a Blender frying pan. It is the three-step mini-game (crack with E in the green, whisk by alternating A/D, flip with Space at the sweet spot), scored out of ten.
  - The player is frozen and looks down at the pan while cooking. Cavendish rates the omelet, you eat (three bites, a burp)...
- **The snatch:** `WyvernSnatch`. A screech, then a stand-in Briarwing (the boss's own model and animator, stripped of colliders and scripts) swoops in from behind on its Hover flap. It grabs the player and carries them high over the Hoodoos to the Roost (the view looks down from its talons), drops them 9 m from the nest ("Those were ITS eggs!"), wheels round and lands. Then it swaps for the real Briarwing, which engages at once.
- **The fight:** Briarwing is job 1 with no tasks. After it, the report has new lines, and Acts 2 and 3 still run as the old jobs (fires, then Cindermaw; leaks, then Pitchclaw) until they are rebuilt.
- **Test hooks:** `DesertStory.SkipToBreakfastForTests(score)` and `SkipSnatchForTests()`, and `CookingStation.CookForTests(score)`.

**Checked on the test copy:** a Play mode smoke covers the eggs armed (4/4), breakfast, the snatch's real flight, landing at the Roost, Briarwing engaging, and the kill moving the story on. It also took pictures of the nests, the locals and the flight.

**Not checked:** the cooking mini-game's panel and its key timing by hand (the smoke uses the test hook), and the feel of the flight in the editor.

**Fixes after Lawson's play-test, 11-22:**
- **Skipping:** Space (Jump) skips the breakfast scene and the snatch. A skipped snatch drops the player by the nest with Briarwing home, as at the end of the flight. A hint shows when each starts.
- **See-through scenery:**
  - **Double-sided:** every desert scenery material (`SceneryMaterial`) renders both sides, so thin pieces (palm fronds, wings, beards) and cliff faces seen from above or behind never vanish.
  - **Matte:** the materials have environment reflections and specular highlights off, so shadowed faces seen edge-on don't go blue-grey.
- **Cliff tops:**
  - Each cliff's lip slopes down to tuck just under the real ground behind it, with a skirt below. It no longer floats as a band over a rim that rises gradually (the lookout rock), and never lies flat on the ground to flicker against it.
  - Lips are longer (8 m on the canyon walls, 6 m on the tables), so they always cover the canyon's cut even where the face bulges out. A row of sawtooth terrain triangles had shown along the rim.
  - Each column's reach is capped where it would cross its neighbours on the inside of a bend.
- **Buttes:** they were open between their layers, leaving thin slits all the way round. Each layer now starts on the ring its ledge ends on, so the butte is one closed shell (0 open edges).
- **Salt crust:** raised to 12 cm, with its cracks at 16 cm, so it doesn't flicker against the dead-flat salt pan far off.
- **Checked:**
  - Every exported model was checked for open edges. Only thin blades (fronds, wings, plumes, beards, the omelet) have them, by design, and they render double-sided.
  - A raycast census from the problem viewpoints found no face seen from behind.

**Act 2, the Speedway, 11-23 (built; see "Checked" below):**
- **Decisions (Lawson, 11-23):**
  - **Tyre change keys:** each nut shows W, A, S or D. A wrong key is a 1 s slip. The limit is 40 s, or the tryout fails and can be retried. Mo grades a pass out of ten by time (14 s or less is a ten, 40 s is a one).
  - **The car on the track:** allowed during the waves, to run them over (the Mudlands' rules: a curled-up armadillo still blows it up). Cindermaw's fight is on foot: the car is parked when it arrives and can't be called while it's on the track.
  - **Rewards:** scrap now, the desert upgrades later in their own task. The egg report, the Briarwing report and the Cindermaw report each pay scrap (the Cindermaw report pays 2 more wiring for a tryout of 8 or better).
- **My calls (not in the plan):**
  - **No trek between jobs 4 and 5.** Mo gives the Main Event himself, right after the tryout, as the omelet leads straight into the snatch in Act 1. The report to Cavendish comes after Cindermaw.
  - **Mo moved to the start gate** (he stood between the raceway and the salt flat), so the gate, the boom and the kart are where you arrive from camp.
  - **The Pit Pass and the Track Champion card are key items.** The boom across the gate goes up when you get the pass. It covers the way in, not the whole gap, so it's a sign more than a wall.
  - **The tunnel:** the plan says Cindermaw comes "from the tunnel", which wasn't built. A hull-plate culvert now sits in the berm's north gap, opening onto the track.
  - **Waves:** 8 Spark Ticks; then 4 Hubcap Armadillos; then 2 Jerry-Can Beetles, 4 ticks and 2 armadillos. They come out on the track ring, away from and preferably behind the player. Dying, or going well off the track, calls the wave off; it reruns when you step back on.
- **Built:**
  - **Story:** `DesertStory` has new stages `Track`, `Tryout`, `MainEvent` and `Arrival`. The Briarwing report sends you east; job 2 is now "The Main Event" with no tasks (Cindermaw's old fires are gone).
  - **Ruckus at the Track:** Marshal Mo stops you at the gate and explains (a conversation). `PitCrewTryout` is the mini-game on the wrecked hover-kart outside the gate. The player is frozen and looks at the kart; a panel shows the key, the clock, and progress over 16 nuts. Each wheel's nuts spark off, the new tyre goes on, then E drops the lollipop. Mo heckles a fail ("My nan's quicker, and she's a meerkat").
  - **The Main Event:** `TrackWaves` waits for you on the oval. The start lights under the gate's beam count each wave in (three reds, then green) while Mo announces it in subtitles. The tracker counts the waves.
  - **Cindermaw:** after the third wave the lights flash red, Mo calls it ("That's not on my schedule"), and he climbs into the flag tower's booth. There's a roar and smoke from the tunnel, and Cindermaw comes on at its mouth and engages at once. This uses a new hook, `DesertMiniBoss.ArriveFrom`: its home and arena stay put, and the fight is unchanged.
  - **After the fight:** Mo comes down with a 10/10 and the Track Champion card. Then the trophy goes on the rack, the report pays, and Act 3 (the old leaks job) starts.
  - **Models** (`tools/blender/desert_speedway.py`, run headless in Blender 5.3): the hover-kart, its wheel and lug nut, the start lights and a lamp, the flag tower, the grandstand (on the salt-flat side), the boom post and arm, and the tunnel. Installed by `DesertDunesSpeedway.cs` from **Signal Lost > Desert > Install Desert Story**. The validator checks Act 2's pieces.
  - **Read/Write on the desert scenery models:** the runtime NavMesh builder logged an error for every Blender scenery mesh with a collider (`does not allow read access ... will not work in player`). This is older than Act 2. All the models in `DesertDunes/Models` are now readable.
  - **Test hooks:** `DesertStory.CompleteCurrentForTests` (the whole desert chain, like the Mudlands), `PitCrewTryout.FinishForTests`, `TrackWaves.KillWaveForTests` / `CompleteForTests`.
- **Checked** (Unity 6000.6.2f1, on a disposable copy under %TEMP%):
  - **Install:** it compiles, **Install Desert Story** rebuilds the desert, and its validator passes, including the new Act 2 checks.
  - **Play mode** (`tools/unity/DesertAct2Smoke.cs`), the real story and pieces:
    - Act 1 runs through test hooks to Briarwing, which is killed. Its report pays 12 scrap metal and sends you east, with Mo's signal on.
    - **Ruckus at the Track:** Mo's intro arms the kart. A failed tryout (45 s) can be retried. The grades check out (14 s scores 10, 40 s scores 1, over 40 s fails). A pass gives the Pit Pass and raises the boom.
    - **The Main Event:** all three waves spawn on the oval (8 ticks; 4 armadillos; 2 beetles, 4 ticks and 2 armadillos) and clear. Leaving the track during wave 2 calls it off, and stepping back on reruns it.
    - **Cindermaw:** it comes on at the tunnel mouth and engages, and Mo is in the flag tower. With a Learner's Permit in hand, the car is still refused during the fight.
    - **Afterwards:** the kill gives the Track Champion card, Mo comes down, and the car is free again. The report pays 4 circuit boards and starts Act 3's leaks job.
    - No errors were logged in Play mode.
  - **Pictures:** the kart, the gate, the start lights (off and red), the boom with Mo, the flag tower, the grandstand, the tunnel, and Cindermaw coming out of it.
- **Not checked:** playing the tryout's keys by hand (the smoke uses its test hook), the waves' difficulty on foot or by car, running wave enemies over with the car, and whether the boom stops anyone in practice.

**Fix after Lawson's play-test, 11-27: the tryout soft-locked.** The Pit Crew Tryout was passed in play and the story didn't move on.
- **Cause:** a pass opened Mo's conversation, and only reading it to the end handed over the Pit Pass and started the Main Event. Mo stands about 13.5 m from the kart, and a conversation closes, without its callback, once the player is more than 6 m from the speaker. So it closed on the next frame, the story stayed in `Tryout` with the kart disarmed, and Mo only repeated his tryout lines. The smoke missed it because its test hook started the Main Event directly.
- **Fixed:** a pass now gives the Pit Pass, raises the boom and arms the waves at once. Mo's verdict is still a conversation, now anchored on the kart where the player stands; walking off closes it and loses nothing. (An ownerless popup was tried first: it stays open if never clicked, and an open popup counts as an open menu, which blocks the car.) As a catch-up, talking to Mo after a pass that somehow didn't move on starts the Main Event.
- **Smoke:** `DesertAct2Smoke` now passes the tryout standing at the kart with no test shortcut, and checks that the Main Event starts.

**Rework after Lawson's play-test of Acts 1 and 2, 11-28 (built; see "Checked" below):**
- **Lawson:** the cooking mini-game is "overly basic"; he wants real cooking, "primarily physics based with movement of the pan being the method of control" (his reference video: a first-person pan, food that slides and tumbles, eggs that set from clear to white, bacon tossed and flipped, sausages). The tyre change is liked but "very forgiving": make it two stages, first "the cart being in pieces on the floor and the player having to correctly piece them together", then fastening each tyre with the W/A/S/D game, "accompanied by a graphic of an impact wrench". The kart model is "non sensical and the wheel is on the wrong side": redo it in Blender from his reference (a skeletal tube frame, the engine at the back), with a detailed, accurate **Honda GX200** as its own model. All new models are made in Blender.
- **Decisions (Lawson, 11-28):**
  - **Pan control:** the mouse tilts the pan, so food slides and rolls with physics; a sharp upward flick tosses what's in it; holding right click lifts the pan off the heat.
  - **The dish:** an alien fry-up, not an omelet. Fry the four wyvern eggs and flip each once, plus the ingredients Cavendish calls for mid-cook. Graded on doneness (raw against burnt), flips, ingredients added, and nothing dropped in the fire.
  - **Kart assembly:** in first person. Pick each part up from the floor, carry it to its place on the frame and fit it. Order matters, and a wrong part is refused with a time penalty and a heckle from Mo.
  - **The wrench stage, harder:** star-pattern order (the wrong nut strips and that wheel is redone), a torque meter (hold the key, release in the green; under is loose, over strips the nut), and a tighter clock with Mo's grades moved to match.
- **Built** (11-28):
  - **Models** (Blender MCP, Blender 5.3):
    - `tools/blender/desert_gokart.py`: the go-kart in parts, after Lawson's reference: a skeletal tube frame on jack stands with slotted seat plates, a steering upright and brace, kingpins and five-stud hubs at the front, bearing hangers and an engine plate at the back. The rear axle (sprocket, brake disc, hubs), the seat, the steering column (its wheel tilted toward the seat, in front of it), small front and big rear turf tyres on steel rims, a lug nut, the drive chain, the impact wrench (after Lawson's photo) and the tarp. Each part's origin is its socket on the frame.
    - **The engine** is its own model, laid out like Lawson's GX200 photo: grey crankcase and sump with mounting feet; red fan housing and slotted recoil cover with a plain round badge; black T-grip; red stop switch with its yellow lead; cream tank with a ribbed chrome cap; black air cleaner with the carburettor and its choke, fuel and throttle levers; finned cylinder with spark plug and lead; black muffler behind the tank; keyed output shaft with a clutch and sprocket. It carries no maker's name or lettering, like the Dune Mule, and nor does the wrench.
    - `tools/blender/desert_fryup.py`: a wide non-stick pan, a fried egg, a rasher of cactus bacon, a dune sausage and a salt pot. Each food has a material slot per side (per quarter round for the sausage), so each side browns on its own.
    - The old hover-kart, its wheel and its nut are gone from `desert_speedway.py` and the project.
  - **Fry-Up du Jour** (`CookingStation`, `FoodItem`): the camera looks down into the pan over the handle, as in the video.
    - **Controls:** the mouse tilts the pan, and the food slides and rolls on it. The pan is non-stick (low friction) and turns at most 200 degrees a second, so a jerk can't fling the food. A sharp upward flick tosses everything resting in it up about 0.3 m with half a turn: catch it and it lands turned over. Right click lifts the pan off the heat.
    - **The cook:** four eggs go in at the start. Cavendish calls for the bacon (1), sausages (2) and salt (3) at about 14, 28 and 42 s. An ingredient can't go in before it's called; one not added within 9 s goes in anyway, for no credit.
    - **Doneness:** the side on the pan cooks: raw, done, crispy, burnt. An egg's top sets slowly too, from glassy to white. A card on the left shows each piece's sides against the done band.
    - **Serving and scoring:** E serves once the salt is called; it serves itself at 95 s. Anything leaving the pan falls in the fire. The score out of ten is doneness 60%, ingredients added when asked 25%, nothing dropped 15%.
  - **Pit Crew Tryout** (`PitCrewTryout`, `KartPart`): the bare frame stands outside the gate, its eight parts on a tarp beside it (`DesertDunesGoKart.cs`).
    - **Build:** pick a part up (E), carry it, and fit it while aiming at the frame (E). A see-through green ghost shows where it goes when it fits now. The order is the axle before the engine and the rear wheels, the engine before the seat, and the steering before the front wheels; a front wheel fits only a front hub. A refused part costs 3 s and Mo shouts why. The chain shows once the engine and axle are in. Walking 18 m away or dying fails the tryout.
    - **Torque:** the player is frozen, and the view swings to each wheel in turn: front right, rear right, rear left, front left. The mouse aims the impact wrench at a nut, and each nut shows W, A, S or D. Hold the key and the torque gauge climbs at a slightly different speed each nut. Let go in the green (70-88%) and the nut goes tight. Under is loose (go again); over the top strips the nut (+1.5 s). The nuts go in a star pattern (five a wheel, skip one each time), and the wrong nut strips the wheel: +2 s, every nut on it comes loose and the wheel starts over. A wrong key is a 1 s slip.
    - **Limits and grade:** 90 s to build and 40 s for the wheels. Mo's grade is by the total: 60 s or less is a ten, 130 s is a one.
  - **Story:** Mo's intro and reminders explain the order and the star pattern, and the quest text describes both stages. Act 1's job is now "Fry-Up du Jour".
- **Checked** (Unity 6000.6.2f1):
  - **Install:** on a disposable copy under %TEMP%, then on the project itself. It compiles, **Install Desert Story** rebuilds the desert, and the validator passes, with new checks: eight parts for eight sockets, five nuts a wheel, the chain, the wrench and the ghost material, and the stove's pan and food.
  - **Play mode** (`DesertAct2Smoke`, on the copy), now with both mini-games played through their real logic:
    - **Fry-up:** four eggs land in the pan; a 25-degree tilt slides them about 12 cm and none falls out. A toss turned three of four over with none dropped. Bacon refused before its call, then each ingredient added when called. Eight pieces cooking; served 8 / 10 and the story moved on to breakfast.
    - **Tryout:** the engine before the axle refused (+3 s); a front wheel refused on a rear hub, and on a front hub before the steering; built in order, with the chain shown. In the torque stage the wrench is out; a nut out of star order stripped the wheel loose; under and over the green both refused; all four wheels done in star order; the pass gave the Pit Pass. The Main Event, Cindermaw and the report ran as before.
    - No errors were logged in Play mode (Unity's own search database logs one batch-mode error, which the smoke ignores, as before).
  - **Pictures:** the fry-up in the pan, the parts on the tarp, the torque view with the wrench, the built kart, and the engine on its plate.
- **Not checked:** playing either mini-game by hand. The smoke drives the tilt, toss, keys and torque through test hooks, so the mouse feel (tilt per pixel, the flick speed for a toss) and the key timing are untested, as is whether the limits are fair for a player. Carrying parts and the ghost were not seen in a real first-person view.
- **My calls:**
  - The fry-up keeps Cavendish's scoring out of ten and the breakfast scene and snatch after it.
  - Eggs go in on their own at the start rather than by a key.
  - The sausages cook by quarters, so they need rolling; flips aren't scored, only doneness on every side.
  - The wrench stage has five nuts a wheel, so the star pattern is a real star.
  - The ghost shows only for a fit that's allowed now, so it never shows a wrong spot. I didn't add a "facing the right way" rule: parts snap to their socket's angle.

**Fixes after Lawson's play-test, 12-01 (built; see "Checked" below):**
- **A failed tryout locked the player out.** Lawson: failing the tyre game, the player "get[s] kicked out and [is] unable to interact with the game at all anymore".
  - **Cause:** the wheel stage turns off the player's controller, and the controller frees the cursor when it's turned off. The tryout then saved the cursor's state (already freed) and put that back at the end, after turning the controller back on, which had just captured it again. With the cursor free, the game takes no look or E. A pass hid this, because Mo's popup captures the cursor again when it closes.
  - **Fixed:** the tryout no longer saves or restores the cursor; turning the controller back on captures it. The fry-up now captures the cursor itself while cooking, so the mouse moves the pan rather than a pointer.
- **The fry-up was "overly complex with too many different elements"**, and Lawson asked for "color/shape variants of the food that clearly indicate the stage of cooking the food is in per side and in all" instead of meters. Simplified:
  - **Food:** three eggs and two rashers of cactus bacon. The sausages, salt, Cavendish's timed calls, the 1/2/3 keys and lifting the pan (right click) are gone.
  - **Controls:** the mouse tilts the pan; a flick up tosses and flips; 1 drops the bacon in, whenever you like (Cavendish reminds you after 15 s); E serves once the bacon is in. It serves itself at 90 s.
  - **No meters.** The side card is gone, leaving a one-line control strip at the bottom. Each piece shows its own state:
    - **Each side by colour:** raw (glassy grey egg, green bacon), done (a white top and a golden underside for an egg; crisp bronze bacon), burnt (black). An egg's rim is its underside's colour, so you can see how the bottom is doing.
    - **The whole piece by shape:** four Blender models per food, switched as it cooks: **Raw** (neither side done: a runny wide puddle with a tall glossy yolk; flat straight bacon), **Half** (one side done: set flat; gently waved bacon), **Done** (both sides: a neat puffed white with a crisp frilled rim and a firm yolk; short rippled bacon), **Burnt** (either side burnt: shrunk with a curled rim and charred blisters; bacon curled into a C).
    - A side burning gives a puff of smoke, and a piece coming out done gives a small sparkle.
  - **Timing:** a side is done after about 7 s on the pan (egg; 6 s bacon) and burns about 9 s after that.
  - **Score:** a point a piece done on both sides, half a point for one side, none raw, burnt or dropped; scaled to ten, never below 1.
  - **Models:** `tools/blender/desert_fryup.py` now builds `DesertFriedEgg{Raw,Half,Done,Burnt}` and `DesertCactusBacon{Raw,Half,Done,Burnt}`, run headless in Blender 5.3 (the Blender MCP wasn't connected). The single-stage egg and bacon, the sausage, the salt pot and their materials are gone.
- **Readability:** the camp fire's glow light hangs 0.6 m over the logs, right where the pan is, and its flames rise through the pan; together they washed every colour out (a burnt side read as white). While cooking, the flame particles within 1.2 m of the pan are hidden and nearby lights burn at a fifth, with their flicker paused (it rewrites the brightness every frame). All of it comes back when the cook ends.
- **Checked** (Unity 6000.6.2f1):
  - **Install:** on a fresh disposable copy under %TEMP%, then on the project itself. It compiles, **Install Desert Story** rebuilds the desert, and the validator passes. The old copy (`SignalLostAct2`) had been half emptied by Windows' temp cleanup, so the new one is `SignalLostSmoke1201`.
  - **Play mode** (`DesertAct2Smoke`, all of Acts 1 and 2):
    - **Fry-up:** three eggs land raw, showing their Raw shape. A 25-degree tilt slides them about 13 cm with none lost. As the undersides cook, every egg switches to its Half shape (underside done, top raw). A toss turned all three over with none dropped. The bacon goes in once, and then the fry-up can be served. After flipping, eggs reach their Done shape. A burnt side turns a rasher black and to its Burnt shape. Served 7 / 10 and the story moved on.
    - **A real failed tryout:** the kart was built in order, the wheel clock ran out, and the tryout ended ready to retry, with the controller and interactor back on and the controller holding the cursor again. A batch run has no window, so the cursor itself can't be locked there; the smoke checks the controller's own capture flag, which is what the bug broke.
    - Then the passing tryout, the Main Event, Cindermaw and the report ran as before.
  - **Picture:** the fry-up with the fire turned down: golden undersides on the flipped eggs, a white top with a frilled rim on the other, green rashers with pink fat, the burnt one curled.
- **Not checked:** playing either mini-game by hand (the cursor fix especially: the smoke can only see the controller's flag), how the pan feels with the mouse, and whether the done and burnt times are fair.

**Change after Lawson's play-test, 12-02: no star pattern.** Lawson: "the star pattern requirement is inconsistent and hard to understand remove it and have the user do them in any order they chose".
- **Changed:** the wheel nuts go on in any order. A nut out of order no longer strips the wheel. The rest of the wrench stage is unchanged: aim at a nut, hold its W/A/S/D key, let go in the green (under is loose, over strips that one nut, +1.5 s), and a wrong key is a 1 s slip. The 40 s limit and Mo's grading are unchanged; without strips the stage is a little easier.
- **Text:** Mo's intro and reminders and the quest text no longer mention the pattern. Mo's line when the build is done is now "Every nut, in the green, or I'm not signing."
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Play mode** (`DesertAct2Smoke`): two neighbouring nuts one after the other both go tight. Under and over the green are still refused. All four wheels were done in a different order each, and the pass led into the Main Event as before. The real failed tryout still hands control back.
- **Not checked:** playing it by hand.

**The armed go-kart and the circuit, 12-02 (built; see "Checked" below).** Lawson: "once the user fixes the cart it becomes a rideable vehicle. Additionally i want it to be weaponized ... consistent with the games theme of the laser gun ... a faster fireing machine gun style attack as well as a stronger charge attack which does large damage. I want the fight to be based around the player fighting the enemies and boss from within this vehicle ... i want the race track to be bigger". This replaces the 11-23 decision that Cindermaw's fight is on foot.
- **Decisions (Lawson, 12-02):**
  - **View and aim:** a third-person chase camera; the mouse swings it round, and a laser turret on the kart's nose follows the crosshair, so you can drive one way and shoot another.
  - **Damage:** the kart has its own armour; the driver is safe. A wrecked kart throws you clear, resets the wave or the fight, and the pit crew rebuilds it.
  - **After Cindermaw:** the kart is left damaged and becomes an optional purchase from Eugene ("pricey, a late-desert treat"). Once bought it can be driven in the desert and on the later islands.
  - **The track:** "a real circuit", not a bigger oval.
- **The kart** (`KartVehicle`, on the tryout's kart):
  - **Driving:** passing the tryout takes it off its jack stands. E gets in. W/S throttle and brake, A/D steer, Space handbrake. A four-wheel raycast suspension on the fitted wheels, which spin, and the front ones steer. Top speed about 24 m/s. A flipped kart sets itself back on its wheels.
  - **Rapid fire** (hold left click): small bolts from the turret's two barrels, about eleven a second, 7 damage each, the mining laser's own bolt look. Each shot heats the gun, and it locks at full heat until it cools to 35% (about 29 shots, then roughly 1.5 s).
  - **Charge shot** (hold right click, release): up to 1.2 s; 35 to 160 damage, and a full charge bursts in a 4.5 m blast. A tap fizzles; 0.8 s between charges; a little recoil.
  - **Armour:** 400. Hits on the driver go to it (as with the Mudlands car), and ramming a creature at speed hurts it and costs a little armour.
  - **HUD:** a crosshair, and armour, heat and charge bars.
  - **Locked in:** you can't get out once a wave is running, or from Cindermaw's arrival to the end of the fight. On foot on the circuit, Mo shouts "kart only" and no wave starts.
- **The circuit** (`DesertDunesCircuit.cs`) replaces the Scorch Raceway's walled oval:
  - **Layout:** a closed track 16 m wide and about 450 m a lap round the salt flat, which is the infield. A long main straight on the camp side, a hairpin at the east end, sweeping bends north, and a quick left-right where the oval stood.
  - **Ground:** it's pressed into the terrain at the salt flat's level, so it runs between dune banks. Scatter keeps off it.
  - **Dressing:** packed-earth surface with white edge lines, red-and-white kerbs on corner insides, banked berms on the outsides of the tight ones, a chequered start line, skid marks, four crash pillars in the infield.
  - **Moved onto it:** the Mesa Pass site (Cindermaw's home) moved from (78, -18) to the infield (112, -52). The start gate (widened) and its lights span the main straight. The pit outside it has Mo, the boom, the kart, its tarp and the flag tower; the grandstand is further along; the tunnel stands beside the track across the circuit.
- **The Main Event**, retuned for the kart:
  - **Track and spawns:** `TrackWaves` follows the circuit's centreline. A wave starts only with the player on the track in the kart, and enemies come out 25-80 m along the track (sometimes behind).
  - **Bigger waves:** 12 Spark Ticks; 6 Hubcap Armadillos and 4 ticks; 3 Jerry-Can Beetles, 8 ticks and 4 armadillos. They chase 40% faster (a new `DesertFodder.SpeedMultiplier`).
  - **Call-offs:** a wave is called off by a wrecked kart or by going 45 m off the track.
- **Cindermaw**, retuned for the kart (`Cindermaw.SetKartFight`):
  - **Faster:** 1.7x run speed, everything 15% quicker, and charges nearly twice as long.
  - **Leash:** 90 m, covering the whole circuit.
  - **A wreck** resets the fight (a new `DesertMiniBoss.ResetFight`), like a death.
- **After the fight:** the kart is thrown clear, left smoking in the pit with a front wheel off and the turret drooping, and Mo hands over a **Go-Kart Title** (new key item).
- **Buying it** (`KartGarage`, `KartBoarding`):
  - **The listing:** Eugene's Car tab in the desert lists **Mo's Go-Kart** for the title plus 30 scrap metal, 8 wiring, 6 circuit boards and 4 fuel cells, about the dearest thing in the desert.
  - **After buying:** the wreck at the track is towed away, and the repaired kart is parked outside camp, ready to drive.
  - **Other islands:** every island with a camp parks one outside it once it's owned. The assembled kart is a prefab in `Resources/SignalLost/GoKart`, built by the desert installer. Like the Learner's Permit, owning it is also remembered for the play session, since pockets don't carry between scenes yet.
- **Models** (`desert_gokart.py`, headless Blender 5.3):
  - **The turret** (`DesertKartTurret`): a dark cannon body with orange panels, two barrels with cyan emitter rings, and a glowing charge coil between them, on a braced post at the nose.
  - **The jack stands** (`DesertGoKartStands`) are now their own model, so the kart can come off them.
- **Shared code touched (small):** `MiningLaser.EnergyMaterial` (a read-only getter, so the turret matches the laser's bolts), `DesertFodder.SpeedMultiplier` (default 1) and `DesertMiniBoss.ResetFight`.
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Play mode** (`DesertAct2Smoke`, all of Acts 1 and 2), now played from the kart:
    - **Before the waves:** on foot on the circuit, no wave starts. Driving went 19 m in 3 s from the pit. Rapid fire overheated after 29 bolts and cooled. A 20-point hit on the driver came off the kart's armour.
    - **Wave 1:** 12 ticks came out round the circuit, and you're locked in. Rapid fire killed one; a full charge hit another and blasted.
    - **Wave 2:** a wrecked kart called it off and threw the driver clear. The kart was rebuilt in the pit, boarded again, and the wave reran.
    - **Wave 3** cleared. The test now keeps finishing a wave off for a few seconds, since a curled armadillo shrugs off one hit, and 2 of wave 3's 15 enemies found no spawn point.
    - **Cindermaw** came out of the tunnel in its kart-fight mode, engaged the kart, and you're locked in. The Drunk Driving car is blocked. A full charge and 1.5 s of rapid fire did 63 damage at 18 m; it has 1,500 HP. It was killed (by the test).
    - **After the fight:** the kart was left damaged, the driver out, and the title handed over; the car was free again. Buying Mo's Go-Kart towed the wreck and parked the kart 16 m from camp, and it drove 24 m.
  - **Pictures:** the circuit from above, the kart racing the waves, the damaged kart, the bought kart at camp.
- **Not checked:**
  - **By hand:** none of it has been played. The handling, the mouse aim, whether the fights are fair, and Cindermaw's moves against a kart (its claws, pounce and fire were tuned for a runner) are all untested; a boss fight of roughly 40-60 s with misses is my estimate.
  - **Other islands:** the kart parked at other islands' camps, and driving there.
  - **Saving:** whether a save keeps the kart (like the permit, the session flag only lasts the play session).
- **My calls:**
  - **The turret** sits on the nose: behind the seat there's no room between the seat back and the engine.
  - **The bolt material** is the mining laser's own (fallback: cyan unlit).
  - **The driver isn't drawn** while driving, as with the Mudlands car; the seat reads as empty. A seated driver model would be a follow-up.
  - **The old oval:** its builder (`BuildScorchRaceway`) is left in the code, unused.

**Fixes after Lawson's play-test of the kart, 12-02 (built; see "Checked" below):**
- **Models in the floor.** Lawson's screenshots: the kart and its parts tarp half-buried in a slope by the pit, and the grandstand sunk into a dune and a butte.
  - **Cause:** the pit and the grandstand stood on the dune bank outside the track's shoulder, and a butte was scattered right into the grandstand. The scatter check kept butte centres only 2 m off, and buttes are about 11 m across.
  - **Fixed:** level pads, pressed to the track's level like the circuit and blending into the dunes over 9 m: the pit (18 m round Mo, the boom, the kart, the tarp and the tower), the grandstand (16 m) and the tunnel (9 m). Scatter keeps off the pads, and buttes keep 12 m clear of the circuit and the pads.
- **Spark Ticks couldn't be shaken off the kart.** Lawson: "there are times its impossible to shake the bugs off of the car once they latch on".
  - **Cause:** you shake ticks off by swinging the laser or jumping, and in the kart you can do neither, so they clung on for good, biting the armour.
  - **Fixed:** in the kart, **Space** (the handbrake) gives it a jolt that throws every clinging tick off, and every **charge shot** zaps them off too. A new `SparkTick.ShakeOffAll` does it. The on-screen hint says so while you're in the kart.
- **The charge wasn't visible.** While charging, a glowing ball in the laser's own colour grows on the turret's charge muzzle, with a light that brightens (to about 0.2 m across). At full charge it bursts sparks, plays the laser's full-charge sound, says "FULL CHARGE! Let go!" and pulses until released. It goes out when the shot fires.
- **The guns didn't follow the aim.**
  - **The turret** now turns all the way round (it stopped at 150 degrees either side), from 50 degrees down to 25 up, at 900 degrees a second.
  - **Every bolt** leaves along its barrel rather than heading straight for the crosshair, so the shots always come out the way the gun visibly points.
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Play mode** (`DesertAct2Smoke`, all of Acts 1 and 2, with these new checks):
    - The turret pointed within 0.2 degrees of its target.
    - The charge glow was 0.11 m half-way and 0.17 m at full, the full-charge flash showed, and the glow went out after the shot.
    - A full charge hit a tick and blasted.
    - A real Spark Tick latched onto the kart, and Space shook it off.
    - The rest of Acts 1 and 2 ran as before.
  - **Pictures:** the pit and the tarp, the grandstand, the tunnel and the flag tower, all on level ground; the glow on the muzzle while charging.
- **Not checked:** playing it by hand: how the glow reads at speed from the chase camera, and the jolt's feel.

**The Main Event reworked, the circuit dressed, Cindermaw's entrance, 12-05 (built; see "Checked" below):**
- **Lawson's notes after playing it:**
  - A cheat on `]` that goes straight to Cindermaw once Act 2 has started.
  - "There is some clipping on the finish line."
  - Enemies spawn too far apart and the encounter feels empty. More enemies; no waves, "just a kill x amount", with different and more kinds after so many kills.
  - "Add some structural variety to the track."
  - When Cindermaw spawns, the environment should show it: fire, lava over the track, and a spawning cutscene.
  - New models made in Blender through the MCP.
- **The `]` testing tool** (key binding `cheat_act2`, rebindable like the others): during Act 1, it skips the whole act.
  - Everything is done as if played: the eggs, the fry-up, the snatch, Briarwing beaten, the trophy home, and the report and its pay.
  - You end up stood at Cavendish's camp facing him, with Act 2 (the Speedway) just begun.
  - It takes about 2 s. Outside Act 1 it says so on screen and does nothing.
  - **How it works:** `DesertStory.BeginSkipToAct2()`. It runs on its own object, because skipping the snatch stops every coroutine on the story.
  - **A first take misread the request:** Lawson confirmed "Cavendish" meant his camp, not Cindermaw. The skip to Cindermaw's entrance stays as a test hook (`SkipToCindermaw`), not on a key.
- **The finish line:** it was a flat strip laid under the track surface, so the surface showed through it wherever the ground dipped.
  - It's now part of the track's own mesh, every square following the ground just above the surface.
  - The start gate is wider (its feet stood on the track's edge lines), and kerbs keep off the jumps.
- **The Main Event is a kill count** (`TrackWaves`, rewritten): kill 80, starting when the lights go green.
  - **Packs:** 3 to 8 at a time come out round one spot on the track 16 to 42 m ahead of the kart, sometimes behind. They're topped up all the time to the tier's crowd size, quicker when it's thin.
  - **Stragglers:** any left more than 75 m behind are cleared away and don't count.
  - **The four tiers, by kills:**

    | From | Kinds (by weight) | At once |
    | --- | --- | --- |
    | 0 | Spark Ticks | 12 |
    | 20 | Spark Ticks and Hubcap Armadillos | 16 |
    | 40 | the above, plus Jerry Can Beetles and a Dish Meerkat spotter | 20 |
    | 60 | the above, plus Snorkel Eels | 24 |

  - **Mo's announcements:** each tier is announced by Mo and flashed on screen. The quest shows "Pests cleared: X / 80".
  - **Calling it off:** a wreck, dying or leaving the track calls it off, and the count drops back to the start of the tier you were in (not to zero).
- **The track's features** are Blender models (`desert_speedway.py`, made in Blender through the MCP), placed by `DesertDunesCircuit.cs`. Going round the lap from the start line:
  - A **boost pad** out of the start.
  - **Whoops:** four humps right across the track after the main straight.
  - Another **boost pad** before a full-width **tabletop jump** (1.2 m high) on the east straight.
  - A **sandstone arch** over the track after it.
  - A **kicker ramp** on the outside lane before the hairpin, which throws the kart into the air.
  - A **tyre-wall chicane** of four walls from alternate sides down the west straight, under a **gantry**.
  - A third **boost pad** out of the chicane.
  - **How boost pads work** (`KartBoostPad`): a pad kicks the kart forward and lifts its top speed by 45% for 1.6 s, with flames out of the back (`KartVehicle.Boost`).
- **Cindermaw's entrance** (a cutscene; Space skips to its end):
  - **Start:** when the count is done, the lights flash red and Mo's line plays.
  - **Then, letterboxed:** the tunnel rumbles and smokes, and lava pours out of it and runs down the track pool by pool while the fires catch and the sky turns red.
  - **Cindermaw** bursts out on its thruster, rears up and roars fire at the sky, and slams down under its name card ("CINDERMAW, the Ash Drake: the Main Event").
  - **The end:** the camera glides back to the kart and the fight starts.
  - **Under the hood:** the boss's own script is off while it plays, and the cutscene reuses the Mudlands' `BossEntrance` camera.
- **The inferno** (`CindermawInferno`, in the scene under Act 2):
  - **Lava:** 18 lava pools down the track, staggered so lanes stay open, and two runs of lava right across the track either side of the tunnel. There are fire points on the chicane, the jump, the arch, the gantry and the track's edges.
  - **While it's on:**
    - The lava seethes and glows, and flames and smoke rise off it and the fire points.
    - The sun turns low and orange, and an ash haze rolls in.
    - Lava burns 14 armour a second off the kart (or health on foot).
  - **When Cindermaw is beaten,** the lava crusts black and the sky clears.
- **New models** (in `desert_speedway.py`, run in the live Blender through the MCP): the tabletop jump, the kicker, the whoops, a tyre wall, a boost pad, the sandstone arch, the gantry, and a lava pool.
  - **Two new glowing materials,** `DS_Boost` and `DS_Lava`, are unlit in Unity.
  - **The builder** now switches on Read/Write for any scenery model that lacks it. The NavMesh bakes from them at runtime and refused the new ones.
- **My calls:**
  - **The kill count is 80.**
  - **Mo is in the tower before the cutscene,** rather than climbing it on camera.
  - **The new enemies:** the eels and meerkat in the last tiers are the desert's own fodder, unchanged.
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Play mode** (`DesertAct2Smoke`, all of Acts 1 and 2):
    - A boost pad kicked the kart to 15.8 m/s, and the jump has a deck to drive on.
    - The count opened with 12 out, an average of 20 m from the kart (34 m at most).
    - Every tier came in with its new kinds: armadillos at 20; beetles at 40; at 65, 24 out with meerkat and eels.
    - A wreck at 36 kills dropped the count back to 20, and it picked up there.
    - The cutscene played (its own camera on, the kart's off, then back in the kart with the player's camera and controller still off), with 20 lava pools out and the sky red.
    - A second in the lava took 14 armour.
    - After Cindermaw the lava crusted over.
    - The rest ran as before.
  - **The cheat** (a second run, `SMOKE_CHEAT=1`):
    - From the very start, the `]` skip finished Act 1 in 1.7 s, left the player 3 m from Cavendish with Act 2 begun, and paid Briarwing's report.
    - Then the Cindermaw skip put the player in the kart on the track, the entrance played, and Cindermaw engaged.
  - **Pictures:** the flush start line, the jump, the arch, the chicane under the gantry, the busy last tier, the lava spreading from the tunnel and the red-skied track.
- **Not checked:** playing it by hand: the cutscene's pacing and camera, how the jumps and the kicker drive, whether 80 kills is the right length, and the fire particles in motion (the stills don't show them).

**Fixes and additions after Lawson's play-test of the circuit, 12-05 (built; see "Checked" below):**
- **Lawson's notes:**
  - "A random structure on the side of the track that does nothing" (the tunnel).
  - "Paths through the center."
  - "Random lines in the road."
  - Boost pads clipping and not working.
  - Crowds of enemies making the kart clip through the floor or bounce very high.
  - "A shield recovery pickup on the track that periodically respawns."
- **The tunnel** is Cindermaw's tunnel. It now reads as his lair: it's dug into a rocky banded hill (`DesertTunnelHill`), scorched round the mouth, dark inside with embers glowing along its floor and down the face, with bones and a warning sign.
- **Paths through the infield:** two packed-dirt roads cross the infield in an X and meet in the middle.
  - **The routes:** one runs from the main straight to the north sweep, the other from the east bend to the west bend.
  - **On them:** a kicker on one side of the north-south path (the paths are two-way and the kicker's back is a sheer drop, so there's a lane past it), and a boost pad on the east-west one.
  - **They count as track for the kill count:** driving them doesn't call it off, and packs come out along a path while you're on it.
  - **The crash pillars** moved into the four quarters between the paths. Burnt patches keep off them.
- **The lines in the road** were the skid marks: 4 cm boxes standing proud of the road, across the boost pads too. They're now flat marks in the track's own surface, kept off the features.
- **Boost pad clipping:** pads (and the jump, the whoops, the kicker and the tyre walls) were set on the ground at their middle, so where the ground rose under one end, the road showed through. They now sit on the highest ground under their whole footprint.
- **Boost pads not working:** they only fired driving the circuit's way round (anticlockwise). Now they kick whichever way the kart crosses them.
- **Crowds shoving the kart:**
  - **Cause:** the enemies are moved by their NavMesh agents, so they push like walls, and a crowd could shove the kart into the ground or launch it.
  - **The fix:**
    - Small enemies (not bosses) no longer push the kart: they pass through its body. Driving into one at speed still rams it, for the same damage as before.
    - The kart can't rise faster than 9 m/s (the jumps stay under that).
    - It's pushed out of overlaps gently.
    - If it ever does end up under the ground, it's lifted back on top.
- **Shield pickups** (`KartShieldPickup`, models `DesertShieldPad` and `DesertShieldCell`): a glowing shield cell spinning over a pad.
  - **Where:** three round the circuit in a side lane, plus one where the infield paths cross.
  - **What they do:** drive the kart through one for +140 armour, never past full. At full it's left for later, with a "Shields full" note.
  - **Respawn:** a taken cell comes back after 20 s with a flash.
- **Models** (made in Blender through the MCP, in `desert_speedway.py`): the tunnel hill, the shield pad and cell. Two new glowing materials, `DS_ShieldGlow` and `DS_Ember`.
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Play mode** (`DesertAct2Smoke`, all of Acts 1 and 2):
    - Driving over a circuit pad with its arrows and the infield pad against them both boosted the kart to about 25 m/s.
    - With the kart at the path crossing, the count stayed on and packs came out round it.
    - A shield pickup took the armour from 236 to 376, and the pickup respawned.
    - Sixteen enemies warped right round the parked kart for 5 s left it within 0–7 cm of the ground, rising at most 0.3 m/s, with no ground rescues needed. Before the fix the same test sank it 0.35 m.
    - The rest ran as before.
  - **The `]` run** passes too.
  - **Pictures:** the paths from above, the tunnel in its hill, a pad and the flat skid marks, a shield pickup.
- **Not checked:** playing it by hand: the paths' flow at speed, how often the pickups should respawn, and rams on the enemies that now pass through (only the code is shared with the old ram).

**The space rework of Act 2, 12-05 (built; see "Checked" below):**
- **Lawson's request** (with reference pictures of hover speeders, a hover tank and a light racing sparrow, as a mood, not to copy):
  - "This lava looks horrible", replace it "with a proper fluid looking puddle".
  - "Entirely redesign the track while keeping its play functionality"; "natural structures or sci fi ruins", "the go cart themeing entirely removed", "more variety in the terrain".
  - "Replace the car with a floating alien tank", "a lighter design".
  - Instead of Marshal Mo with the parts laid out, "a replacement space theme character has previously fought the boss and failed and now his vehicle is destroyed and that's what we are repairing", its parts "scattered slightly", collected, then put together.
  - Keep the minigames (the build and the bolts) and how the kill count plays.
- **Lawson's answers:** the new character is an alien bounty hunter; the repair stays timed and graded (the salvage itself is untimed).
- **Vrenn** replaces Marshal Mo: a lizard-like bounty hunter with his left arm in a sling, who went after Cindermaw on his Skimmer and lost. He waits by the wreck, heckles the salvage and the repair, calls the kill count, and takes cover behind the ruined colonnade during the fight (Mo hid in the flag tower).
- **The Skimmer** (`DesertSkimmer*` models) replaces the go-kart: a light two-hull hover craft with four lift pods, an ion thruster, a saddle, a control yoke and a nose cannon. It floats about 0.75 m up on per-pod hover springs, banks into turns, kicks sand up under its pods, and trims its bow pods to steer.
  - **Parts:** bow pods (front wheels), stern pods (rear wheels), thrust manifold (rear axle), ion thruster (engine), saddle (seat), control yoke (steering). The order rules are the same; the power conduits appear once the thruster and manifold are in (the drive chain).
  - **Bolts:** each lift pod has five bolts on a side plate (the lug nuts), done with the bolt driver.
  - **Code names** stay as they were (`KartVehicle`, `KartPart`, `PitCrewTryout` and so on) so saves and references hold. The upgrade id stays `mos_gokart`; its name is now "Vrenn's Skimmer".
- **The new stage, Salvage:** the crash threw the eight parts 5–17 m round the crash site. Each shows on the scanner until it's picked up (E), and then it goes on the tarp by the hull. Once all eight are in, Vrenn briefs the timed repair. No Pit Pass or boom gate any more: the repair leads straight to the kill count.
- **The circuit, redesigned** as "the Causeway Ruins" (`DesertDunesCircuit.cs`, 455 m round, 17 control points, at least 33 m between sections):
  - **A raised stone causeway** on the east side, up to 5 m above the sand, with broken parapets; a sunken **gully** on the west, down to 3.5 m below, under a sandstone arch; a V-shaped north end.
  - **The road** is worn sandstone where it's raised and packed earth elsewhere, with rubble and rock edges. No painted lines, chequers, kerbs or skid marks.
  - **Features:** a sandstone table (the jump), stone ripples (the whoops), a tipped causeway slab (the kicker), fallen columns (the chicane), a fallen ring arch (the gantry), and glyph boosters (the boost pads, now cyan).
  - **Round it:** obelisks, ruin blocks, rock banks on the tight corners, rock fins, hoodoos, dead trees and a colonnade.
  - **The start** is a ruined gate whose three glyph crystals do the start lights' job.
  - **The infield paths** keep their X and the kill count still counts them as track.
  - **Cindermaw's tunnel** is a sunken stone portal with a glowing glyph band, set in the same banded hill, now without the warning sign; the gully's sandstone arch lost its chequered banner.
- **The lava** is a new shader, `Signal Lost/Molten Lava` (`Assets/Shaders/MoltenLava.shader`), on new domed puddle meshes (`DesertLavaPuddleA/B/C`):
  - Molten rock churns slowly (warped noise moving over time), deep red through orange to yellow-hot veins, glowing, with a wet highlight.
  - Dark crust plates drift on it with thin glowing seams between them, and the rim is crusted where it meets the ground. Slow swells roll over the surface.
  - When Cindermaw dies the lava crusts over black in about 4 s, the seams fading last.
  - A second pass after looking at the pictures: fewer crust plates (`_CrustAmount` 0.28), so more of the flow shows.
- **Renamed for the theme:** the Track Champion card is "Cindermaw's Bounty Tag", the Go-Kart Title is the "Skimmer Keycard", the job is "Smoke Him Out", and the area is "the Causeway Ruins, east of camp".
- **Models** (made in Blender through the MCP): `desert_skimmer.py` (the Skimmer, its parts, the bolt driver and the debris), `desert_ruins.py` (the ruins, the circuit features, the lava puddles, the tunnel portal, and the lair hill and gully arch rebuilt without their go-kart dressing), and Vrenn in `desert_npcs.py`.
  - The jump's deck, the ripples and the boosters had come out upside down (Blender's normal fix guesses on an open surface), so the car would fall through the jump. A `faces_up` pass now points their faces up.
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Play mode** (`DesertAct2Smoke`, all of Acts 1 and 2, then on to Act 3):
    - **Salvage:** the parts start thrown, a picked-up part lands on the tarp and goes off the scanner, and one part doesn't finish the salvage.
    - **Repair:** a failed run, then the real build in order and the bolts.
    - **Driving:** 42 m in 3 s on the hover springs.
    - **Track:** the glyph boosters work both ways, and the jump has a deck to drive on.
    - **Kill count:** it runs to the end.
    - **Fight:** Cindermaw comes out of the tunnel with Vrenn in cover, and the lava burns the Skimmer. When Cindermaw dies the lava's heat drops to 0 in 4.5 s. Then the keycard, buying the Skimmer from Eugene, and the report.
  - **The `]` run** passes too.
  - **Pictures** looked at: the Skimmer built, Vrenn, the crash site, the gate, the overview, the jump, the tunnel portal, and the lava when it erupts.
  - Two test changes: the charge check backs the Skimmer off from a tick first, and the shake check only requires the ticks that were clinging to be off (one can leap back on next frame). A small `SparkTick.IsLatched` getter was added for these.
  - Unity's own search indexer logs an `ArgumentOutOfRangeException` at batch start-up; it isn't from the project's code.
- **Not checked:** playing it by hand: how the hover handling feels, the salvage's pace, how the causeway and gully drive at speed. The crash site's burn marks were shrunk after the last pictures and haven't been looked at again.
- **Left in the project, unused:** the go-kart, speedway and Marshal Mo models and their Blender scripts. They can be deleted once Lawson is happy with the rework.

**Second pass after Lawson's pictures of the rework, 12-05 (built; see "Checked" below):**
- **Lawson's notes:** z-fighting on the Skimmer; boost pads and rocks floating above the ground; the track "reads very much like a road" and should be "normal environmental structures"; the Skimmer looks small; the oil and broken bits under the wreck look bad ("a proper fluid looking puddle"); the techy ramps look weird.
- **No road any more.** The causeway surface mesh, its parapets, berms, burnt patches and the infield path surface are gone. The ground is still pressed flat along the loop (so it drives the same), but the flat's edge now wanders in and out by up to 3.5 m and its shoulder width changes, so it reads as a natural wash, not a lane. The route data (`CircuitWorldLine`, `InfieldPathsWorld`) stays as invisible data for the kill count.
  - Tight bends get loose ruin blocks and small rock fins on the outside (`Corner Rubble`, `Corner Rocks`) instead of walls.
- **The features are natural rock now** (`desert_ruins.py`, a shared `rock_block` solid with stepped lips running down into a skirt below the ground):
  - **Glyph booster:** a low dark rock shelf with three cyan cracks fanning forward (no pad). Its glow colour now updates on reinstall (the material had kept the old orange).
  - **Sandstone table** (the jump): a smooth ramp up to a banded deck, boulders at the shoulders.
  - **Stone ripples** (the whoops) and a **tilted strata slab** (the kicker), rubble behind it.
- **Sitting on the ground.** Features are seated with `Seated`: a plane fitted over 5×5 ground samples tilts the piece to the slope and sinks it a little, so no corner floats. Scattered rocks, pebbles and scenery (balanced rocks, fins, hoodoos, trees, palms, ruin blocks, obelisks) are dropped to the lowest ground under them (`Settled`, `Settle`).
- **The Skimmer is 1.4× bigger** (`SkimmerScale`). The model sits on a scaled `Body` child; the hover height, centre of mass, collider, hover casts, ram box and boost effects scale with `KartVehicle.Size`, and the rider's seat moves with it. The repair parts, tarp and bolt plates scale too.
- **Z-fighting fixed** on the Skimmer: the flank strips, spine glow, thruster mount, scorches, bolt plates and rings, pod seams, manifold, nozzle, yoke and bolt driver glows were each moved a few millimetres off the surface below them.
- **The coolant spill:** the scorch marks, furrow, crater and debris under the wreck are replaced by a pool of leaking coolant and three trails, on a new shader, `Signal Lost/Fluid Puddle` (`Assets/Shaders/FluidPuddle.shader`, material `DesertSkimmerCoolant`): glossy dark teal liquid with slow ripples and drip rings, sky and sun reflections, an oily rainbow sheen and a soft edge that soaks into the sand. The blue salvage tarp stays (the parts land on it).
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Play mode** (`DesertAct2Smoke`, Acts 1 and 2 through to Act 3) passes, with new checks: no road, parapet or path surface; the corner rocks are there; each glyph booster's corners are within 0.55 m of the ground; the coolant pool is there. The `]` run passes too.
  - **Pictures** looked at: the bigger Skimmer (no flicker), the coolant pool, the table, ripples, kicker and boosters, and the overview.
- **Not checked:** playing it by hand. From above, the route still shows faintly as smooth shaded banks where the ground was flattened.
- **Left in the project, unused:** the old road, path and burn-patch meshes (`CircuitSurface`, `InfieldPathSurface`, `CircuitStartLine`, `CrashCharPatch`) and `CrashChar.mat`.

**Liquids, the flood and voxel smoke, 12-05 (built; see "Checked" below):**
- **Lawson's request:** use the newer oil effect for the scorpion's oil and the new lava under the worm fight; cover Cindermaw's area in lava, "more dangerous places than safe places"; replace Cindermaw's mediocre smoke with "a voxel style smoke effect" and make it "far larger on the field" now that the fight is bigger.
- **Pitchclaw's oil:** the fuel pools its drops make (`FuelPool`) and the oil pools round the fuel sump and the leak tasks now use the Fluid Puddle shader as black crude (`PitchclawFuelPool.mat`, `ArenaCrudeOil.mat`). The sump's pools are the domed puddle meshes laid flat and tilted to the ground. The glowing oil cracks on its body keep the Flowing Oil shader (they light up by phase).
- **The worm's lava lake** (under the arena floor, seen when phase 3 drops the tiles) now uses the Molten Lava shader at a larger pattern scale (`LairLava.mat`).
- **The flood:** when Cindermaw erupts, bands of lava lie across the whole track and 6 m over each edge, every ~4.6 m, leaving only a safe line about 7 m wide that weaves from side to side six times round the loop. On the features, the shield pickups and the tunnel stretch the track itself stays dry, but the banks beside them burn, and two runs still cross the whole track by the tunnel. Measured across the track and 5 m of bank either side, 56 % burns (283 pools). Pools are tilted to the ground (`Puddle`). The eruption's bursts and crackles fire on every third and sixth pool, as there are well over a hundred.
- **Voxel smoke:** see [liquid effects](liquid-effects.md#voxel-smoke-12-05). Cindermaw's clouds (smokescreen, pounce, charge trail) are three times the size in the kart fight.
- **Checked** (Unity 6000.6.2f1, on the disposable copy, then installed on the project; the validator passes):
  - **Act 2 smoke and cheat smoke:** both pass.
  - **The flood:** 283 pools, 56 % of the track and its banks burn, and there is a dry line on 100 % of the loop.
  - **Voxel smoke:** a smokescreen cloud is about 37 × 31 × 38 m, about 300 blocks, drawn with the Voxel Smoke shader.
  - **Pictures:** the flood from above and low, the smoke, the sump oil, a spilled fuel pool and the worm's lava lake.
  - **Not played by hand:** whether the slalom feels fair at speed, and how the smoke reads mid-fight.

### Fry-Up du Jour reworked, 12-06

Lawson asked for the following changes:
- No bacon: "have them only cook the egg".
- An egg that is "not fully solid", with "a level of elasticity".
- No egg falling out of the pan "without going over the top".
- A longer cook.
- A cooked level that is "more obvious".
- An easier pan, so that losing the egg is not the main challenge.

What changed (`CookingStation`, `FoodItem`, the new `EggJelly`):
- **One egg.** It is one of Briarwing's, so it is 1.45 times the size of a hen's egg (about 19 cm across), cracked into the middle of the pan. The bacon is gone: no 1 key and no reminder. E serves at any time. The cactus bacon models stay in the project, unused.
- **Soft.** The egg's physics is still one thin slab, which stays stable in a tilting pan. Its meshes flex on springs driven by how the egg is pushed:
  - the white sloshes behind when the pan moves under it, and the yolk sways like jelly;
  - a landing squashes it flat and sends a ripple across the white;
  - it flops as it turns over in a toss.
  
  A raw egg is loose and slow to settle. It stiffens as it cooks.
- **Only over the rim.** The pan's colliders now follow the model:
  - a round floor;
  - 24 overlapping panels up the curve to the lip;
  - an invisible guard a little above the lip.
  
  The old pan had a square floor and a ring of 16 walls leaning inwards, with gaps between them along the floor where the egg slipped out.
- **Longer.**

  | | Before | 12-06 | Now (12-07, quicker) |
  |---|---|---|---|
  | A side sets after | about 7 s | about 20 s | about 10 s |
  | Perfect for | - | about 7 s after setting | about 3.5 s after setting |
  | Then | - | browns for about 7 s, then burns | browns for about 3.5 s, then burns |
  | Serves itself at | 90 s | 150 s | 150 s |

  Cavendish calls "flip it" the first time the down side sets while the top is still raw.
- **Obvious doneness:**
  - Each side now shades smoothly with its heat: glassy grey, clouding white (top) or golden (underside), browning, then black. Before, it jumped between three colours.
  - Two bars sit above the control strip, one per side ("Bottom" and "Yolk side"). Each has a raw part shaded from grey to set, a green PERFECT band, an amber browning band and a red burnt band.
  - A white needle on each bar marks the side's heat. It pulses on the side in the pan, which is also flagged with a triangle.
  - Each bar names its side's state: Raw, Setting, PERFECT, Browning or BURNT.
  - The egg's four shapes (Raw, Half, Done, Burnt) still change as before.
- **Easier pan:**
  - The mouse tilts the pan by 0.035 degrees per pixel (was 0.09), up to 24 degrees (was 38).
  - The pan eases towards where the mouse puts it, and turns at up to 90 degrees a second (was 200).
  - The egg grips a little more (friction 0.12 to 0.16, was 0.06 to 0.08).
  - Flipping is now **Space** or the left mouse button, not a flick of the mouse, so a quick hand no longer throws the egg.
- **Score** out of ten from both sides:
  - Each side scores 1 if it is set and perfect.
  - It scores up to 0.5 while still raw, falls to 0.4 as it browns and drops to 0.1 once burnt.
  - A dropped egg scores 1 (the floor).
- **Not checked:** playing it by hand, and so whether the softness reads well at the cooking camera's distance and whether 20 s a side feels right. Results of the Play Mode smoke are under "Checked" in [design.md](design.md#desert-boss-rework-12-06).

## Open questions for Lawson

- **Desert upgrades:** which 3-4 upgrades Eugene sells in the desert, one per act (deferred on 11-23).
