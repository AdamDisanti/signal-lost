# Desert boss rework: Pitchclaw and Briarwing (12-06)

Lawson asked for Pitchclaw (the scorpion) and Briarwing (the wyvern) to match the Cindermaw flood rework: more attacks with detailed animations, neon looks, arenas the fight changes, real fights before each boss, and arenas that are interesting to cross. The order below follows his note: each boss's goals come first, then the arena is built around them. Decisions and ambiguities are logged in [design.md](design.md#desert-boss-rework-12-06). Move lists, numbers and phases are in [desert bosses](desert-bosses.md).

## Pitchclaw, the storm forge

### Goals

- **Lightning in every phase.** Lawson: "in all phases it makes use of it lighting capabilities". Before, only the phase-2 spark scrape lit its oil, and only the last phase burned. Now its pincers and stinger carry neon arcs from the first second, and every lightning move can set its crude oil alight. The fight is about oil (what it spills) meeting lightning (what it throws), and the player choosing where to stand.
- **As strong as Cindermaw.** Health and poise go up, and six new moves join the old ones, so no phase repeats the same three attacks.
- **Readable.** Each lightning move marks its ground first (a line, a ring or circles), as the existing moves do, with 0.5 to 1.2 s of wind-up.
- **A memorable look.** Black stone plates over cracks that glow neon. The crack colour tells the phase: electric cyan (Stone), violet (Spark), magenta (Cracked), white-hot orange and cyan (Pyre). Arcs crackle between its claw tips, and a light on its stinger lights the ground around it.
- **It changes the arena**, one big change per phase (below), so the place the fight ends in is not the place it started.

### New moves

| Move | Phase | What happens | Counter |
|---|---|---|---|
| Arc Slam | 1+ | Rears up and slams both pincers down: a ring of lightning runs out along the ground and lights any oil it crosses. | Jump the ring. |
| Static Lance | 1+ | Cocks the stinger, charges it for a beat (the line it will fire along shows on the ground), then fires a bolt down the line. Oil on the line catches. | Step off the line. |
| Conduit | 1+ (needs oil nearby) | Drives its stinger into a pool of oil. Arcs jump to every pool nearby, then they all go up. Standing in oil hurts. | Get out of the oil. |
| Thunder Charge | 2+ | Lowers its head and charges in a straight line, dragging a trail of sparks that burn for a moment. | Sidestep; it skids and is open after. |
| Storm Call | 3+ | Raises its tail like a lightning rod. Lightning strikes marked circles around the player, three waves. | Keep moving. |
| Overcharge | 2+ | Pours current into the hull plates of the arena floor. The plates glow, then shock anyone standing on them. | Get onto sand, rubble or the catwalks. |

### The arena: the Buried Hull sump

The sump was a flat ring around a wrecked tank. It becomes a partly buried ship's hull, with:

- **Hull plates** set into the sand (conductive: Overcharge lights them), with **sand and rubble between them** that stay safe.
- **Catwalks on hull ribs** around one side, reached by ramps of wreckage: high ground that Overcharge can't reach and from which the player can shoot down.
- **Cover**: slabs of hull and crates the player can hide behind from the lance.
- **Two lightning rods** (derrick pylons) with a capacitor on top. The boss's lightning charges them (they glow). Shoot a charged capacitor while the boss is close to it, and the stored bolt hits Pitchclaw: big damage and a stagger. The player turns the boss's power on it.
- **Phase changes:**
  - **Spark (phase 2):** the old tank bursts. Oil floods the low ring of the arena in pools, ready for every lightning move.
  - **Cracked (phase 3):** a lightning strike hits the derrick, which topples in towards the middle. Its gangway becomes a raised bridge from the rig stair behind it out over the arena.
  - **Pyre (phase 4):** storm sky (dark violet, lightning flashes), as Cindermaw's sky turns red, and every pool goes up.

### The fight before it

Act 3's job stays: seal the three leaks around the sump. Each leak sealed now stirs up a wave of fodder from the sand (Spark Ticks and Jerry-Can Beetles, the oil field's own). Once all three are sealed, the sump itself fights back: a last stand of three waves at the arena (the gauntlet below) while the ground shakes, then Pitchclaw bursts out.

## Briarwing, the bloom wyvern

### Goals

- **More variety than its three main attacks.** It keeps swipes, lunge, barrage, spin dive and dive bomb, and gets five new moves that use the air and its thorns.
- **A memorable, more interesting look.** Bioluminescent neon: thorns and membrane veins glow neon green, then magenta as it gets angry, and its wingtips leave light trails in flight.
- **It grows the arena.** Where Pitchclaw burns and shocks its arena, Briarwing grows its own: briar walls and hedges spring up, bloom and wither into thorns. Its arena closes in on the player.
- **Air and ground.** It already flies; the new moves make the player look up, then down, then up.

### New moves

| Move | Phase | What happens | Counter |
|---|---|---|---|
| Briar Wall | 1+ | Slams its wings into the ground and roars: briar walls rise in an arc behind and beside the player, boxing them in for a few seconds. | Shoot or burn a gap, or dodge out the open side. |
| Wing Gust | 1+ | Hovers and beats its wings at the player: a blast of wind pushes them back across the arena (towards thorns, if it can). | Shelter behind cover or a wall. |
| Spore Bloom | 2+ | Spits three glowing spore pods that land and burst into clouds of neon spores that hurt while you stand in them. | Stay out of the clouds; they drift and fade. |
| Strafe Run | 2+ | Climbs, then makes a low pass across the arena, raining a line of thorns behind it. | Step off its path (marked). |
| Tail Spear | 1+ | Coils its tail and spears it forward a long way. | Side-step; the tail sticks for a moment. |

### The arena: the Wreck Field roost

The roost was open sand around one wreck section. It becomes:

- **The wreck** with ramps up onto a high deck: a place to shoot from, and where Briarwing's swipes can't reach without landing.
- **Briar hedges**: thorny rows that block sight and paths. Shoot or burn them down (a burning hedge burns out, like the spark trails).
- **A stack of cargo crates** in steps (1, 2 and 3 crates high) to climb and jump from, and the old dead trees and hull plates.
- **Phase changes:**
  - **Bloom (phase 2):** the Briar Bloom. The hedges bloom neon and new rows rise into a loose maze around the arena.
  - **Thornstorm (phase 3):** the sky goes green-violet, and the hedges wither into fields of hard thorns that sting anyone running through.

### The fight before it

After the snatch drops the player at the Wreck Field, Briarwing doesn't attack at once. It circles overhead, screeching, while its brood of fodder pours out of the wreck: three waves. When the last wave falls, it dives into the arena and the duel starts.

## The gauntlet

Both pre-boss fights are the same piece, a **boss gauntlet** at the arena: a number of waves from a fodder spawner, each a kill count, with a banner per wave. The boss is held back while it runs (Briarwing circling out of reach, Pitchclaw underground). If the player dies or leaves, the gauntlet resets. Once cleared, it stays cleared for the session.

## As built

What the code does, for anyone tuning it. The scripts are named in brackets.

### The gauntlets (`BossGauntlet`)

- The story arms a gauntlet when the boss's hunt starts. The waves begin when the player comes within 24 m of the arena's middle. Each wave comes 3 s after the last one is cleared, 10 to 20 m out, away from the player and preferably out of sight. The quest panel shows the wave and the enemies left.
- The player leaving (more than 60 m away for 3 s), or dying and waking at camp, scatters the waves. The next approach starts again from wave 1.
- While held, the boss can't be hurt and won't engage (`DesertMiniBoss.Held`).

| Gauntlet | Wave 1 | Wave 2 | Wave 3 | After |
|---|---|---|---|---|
| Briarwing's Brood (Act 1) | 2 meerkats, 4 ticks | 3 meerkats, 2 beetles | 2 armadillos, 4 ticks, 1 meerkat | Briarwing dives in from its circle and lands near the player with a spike burst. |
| Sump Last Stand (Act 3) | 3 beetles, 1 eel | 2 eels, 2 armadillos, 4 ticks | 3 beetles, 2 eels, 2 armadillos | Pitchclaw rises from the sump. Each sealed leak also draws a skirmish of 2 beetles and 1 eel. |

### Briarwing (`Briarwing`, `BloomFx`, `BriarwingArena`)

- Health 1900 (was 1300), poise 170 (was 150). Phases: Briar, Bloom, Thornstorm.
- Neon: its neon material, a throat light and light trails from both wingtips and the tail tip shift green, then violet, then magenta. They pulse faster in phase 3 and flare at each phase change. The trails show only in flight.
- **Briar hedges** (`BriarHedge`): thorny rows with a neon vine. Each one blocks paths (it carves the NavMesh) and stings and pushes anyone who touches it. Shooting one down takes 90 damage. Withered (phase 3), a hedge becomes a low field of thorns that stings underfoot.
- **The Roost** (built by `DesertDunesStory.BuildBriarGarden`):
  - a wrecked skiff with a plank ramp up to a deck 3.2 m high;
  - the cargo stack;
  - eight hedge spots that grow when Briarwing wakes;
  - eight bloom spots that grow in phase 2;
  - a magenta storm sky in phase 3 (`ArenaSky`).
- Wing Gust shelter: a hedge, the skiff or any other solid thing between the player and Briarwing blocks the push. The gust also blows spore clouds along.
- Spore pods (`SporeBloom`) can be shot (25 health) before they burst.

### The egg (the Act 1 fry-up)

See [desert revamp](desert-revamp.md#fry-up-du-jour-reworked-12-06).
