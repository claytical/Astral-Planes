# Composing for Mazes: how a motif's music becomes its puzzle

**What this is.** A guide for whoever writes a motif's music. It answers: *"I'm writing for maze pattern X. What happens in play if I add a role, choose a different role profile, write a denser riff, use several voices, write high or long notes, or pick a faster Star?"*

- Each fact gives the effect in play first, then the knob and the file.
- [PUZZLE_DESIGN_GUIDE.md](PUZZLE_DESIGN_GUIDE.md) is the designer's view: one motif walked layer by layer, plus solution counts. [DIFFICULTY_SCALE.md](DIFFICULTY_SCALE.md) rates every motif.
- System detail: [mazes-territory](../systems/mazes-territory.md), [stars](../systems/stars.md), [track-nodes](../systems/track-nodes.md), [collectables](../systems/collectables.md), [instrument-tracks](../systems/instrument-tracks.md), [vehicle-energy](../systems/vehicle-energy.md).
- Numbers come from the code and asset YAML on 2026-12-08. Effects marked *(reading)* are inferred from the code and have not been playtested.

Paths are relative to `Assets/Scripts/` unless they start with `Resources/` (= `Assets/Resources/`).

---

## 1. The five choices that shape the puzzle

| You choose | Where | What it does to the maze |
|---|---|---|
| **Maze pattern** | `MotifProfile.mazePattern` | The wall layout, how the Star moves, how discovery nodes run, where the record vault sits, and which territory shapes your roles get (§6). |
| **Which roles, in what order** | `MotifProfile.roleNoteConfigs` | Each role gets one Star, one territory of hidden dust, and one ring band on the record. On Tunnels the **first-listed role** becomes a Ridge (two end caps). |
| **Which role profile** per role | `RoleMotifNoteSetConfig.roleProfile` | Dust hardness (how slow and costly it is to carve), note speed, how notes move, fuel paid per note, discovery-node behaviour, and the pitch range that sets how fast the node flees (§5). |
| **How many notes per bin** | the riff (`RiffAsset`) | Flowers each Star needs, the notes released per harvest, territory size and shape, and how busy (dense) the maze pattern is built (§2–§3). |
| **Tempo, harvest count and Star type** | `bpm`, `nodesPerStar`, `starBehavior` | How fast notes move, how short the node-capture window is, how many harvests the motif lasts, how thick the vault shell is, and how much the Star roams (§7). |

---

## 2. What your notes turn into

### One bin, from riff to play
1. **Distinct steps = notes released = flowers needed.** Each bin's NoteSet keeps **one note per step**. If two events share a step, the louder wins (`Music/NoteSet.cs`), so a chord stacked on one step becomes one note in play. The number of distinct steps is:
   - the number of flowers the role's Star must drink before it can eject (`PhaseStar.EjectionLogic.cs` `CountDiscoveryNotes`), and
   - the number of notes the discovery node releases when caught (the burst).
2. **Step → column, pitch → row** (`Music/MusicalLandingMapper.cs`).
   - The step sets how far right the note lands.
   - The pitch, measured inside **that bin's own lowest-to-highest note**, sets the row: lowest at the bottom, highest near the top. A riff with a single pitch lands on the middle row.
   - **Later bins squeeze right.** Columns are measured across all bins so far: bin 0 spans the full width, bin 1 lands in the right half, bin 3 in the right quarter. Late harvests stack notes into a narrow strip.
   - The landing cell can't be a Cosmic Block, the vault, another note or a blocker. The resolver searches outward from the musical cell, same column first, so repeated steps stack vertically (`Music/SpawnCellResolver.cs`).
3. **Landing in dust.** Landing ignores ordinary dust. A note that lands in a wall sits in a one-cell pocket and has to be dug out. That is the trap layer ([traps.md](../systems/traps.md)); the motif's trap tier can nudge notes up to 3 cells.

### How a note moves
- **Speed** = `baseLinearSpeed` (1) × tempo × role `collectableSpeed` × velocity (`Gameplay/Mining/Collectable.cs`).
  - Tempo factor = bpm / 120, clamped to 0.5–1.75.
  - Velocity factor runs from 0.75 (velocity 0) to 1.25 (velocity 127).
- **Duration sets the pulse.** A note's pulse fires as the playhead crosses its step, and lasts for its duration (clamped 0.25–6 s) (`Gameplay/Mining/Collectable.Movement.cs`):

| Role | Movement | What duration does |
|---|---|---|
| Bass | Vertical piston across its cage | Short notes **slam**, long notes **press** |
| Harmony | Orbits its home, sweeping 240° per note | Short notes surge fast; at rest it drifts at 0.35× |
| Lead | Serpentine weave, turning ±120° per note | Short notes zip; long notes swing wide |
| Groove | Left/right dashes: 0.4 s burst, 0.35 s pause | None (fixed rhythm) |
| Rhythm | Staccato hop: one short move up, down, left or right on each pulse (never straight back), then a dead stop | Long notes give more time between hops; the hop itself is short (≤0.15 s, `collectableHopSeconds`) |

- Notes never carve while moving; dust deflects them. A note no ship could ever reach opens its own escape route.

### What pitch does to the discovery node
When it is fleeing a ship, a node's speed runs from its role's `baseSpeed` to `maxSpeed` according to the **current step's pitch** inside the role profile's `lowestNote`–`highestNote` (`DiscoveryTrackNode.Fleeing.cs`).
- **High riffs make slippery nodes; low riffs make sluggish ones.** A Bass line low in Contrabass's 12–64 range flees slowly.
- **Harmony** flees at 3 → 4.5 (since 2026-12-08); it used to ignore pitch.

---

## 3. Density → territory and maze shape

### Your role's territory
Every role gets a connected region of hidden dust (`Dust/TerritoryPlanner.cs`):

1. **Weight** = the role's average notes per bin ÷ the motif mean ÷ 2, clamped 0–1. An average role is 0.5; a role at twice the mean is 1.
2. **Share of the walls** = lerp(0.35, 1, weight), normalised across roles. Density shapes territory, but even the lightest role keeps a real share.
3. **Harvest floor**: each voice gets at least 3 × its largest bin's notes, so a Star can always find enough flowers.
4. **Shape** (if the pattern doesn't fix it, §6): weight ≥ 0.66 → **Continent**, ≤ 0.33 → **Island**, otherwise **Archipelago** (2–8 scattered patches, more for denser roles). Continent and Island grow the same way, as one blob; only the size differs.
5. **The densest role grows first**, so it gets one solid region instead of being boxed in by the others.

**Example: four roles at 3 notes per bin.** Each weighs 0.5, so all are Archipelago with 25% of the walls each.
- **Double Bass to 6 notes.** The mean is now 3.75. Bass weighs 0.8 → Continent with about 32% of the walls. The others weigh 0.4 → Archipelago at about 23% each. Bass's floor rises to 18 cells.
- Bass is also the hardest dust, so a dense Bass line makes a **large, costly continent**. The same density on Lead makes a **large, cheap** one.

### Your whole motif's busyness
The motif's mean notes per bin per voice, mapped 2 → 0 and 16 → 1 (`Dust/MotifNoteDensityAnalyzer.cs`), reshapes the pattern itself (`Dust/MazeDensityModulation.cs`). About 9 notes is neutral (0.5).

| Pattern | Busier music (more notes per bin) means |
|---|---|
| Tunnels | Narrower corridors, so **thicker walls**, and sometimes a different room grid. Boulevards: below busyness ≈0.12 (about 3.7 notes per bin) corridors go 6 wide and the grid drops to 5×2 rooms around a thick middle band; above ≈0.63 (about 11 notes) they go 4 wide with 3–4-cell walls. |
| DiagonalLanes | Lanes closer together |
| RingChokepoints | Rings closer together |
| DrunkenStrokes | Fatter strokes |
| ClearBoxes | **Fewer and smaller** clearings (the reverse direction: boxes are holes in solid dust) |
| CellularAutomata | Denser rock (scaled by the asset's busyness influence) |

**Rule of thumb:** dense music makes a tighter, more solid maze. A sparse riff on a solid pattern (Boxes) gives the player room to move.

---

## 4. Role order and voices

**Order.** The first role in `roleNoteConfigs` is the Ridge on Tunnels: its dust sits at the two far ends of the map. Put a hard role there to make long hauls, or a soft one to give two easy flanks.

**`configSelectionMode`** is set on the role profile and read from the **first** config listed for that role:

| Mode | How configs are used | Voices |
|---|---|---|
| **ByBin** | Round-robin by bin: config 0, 1, 0, 1… | 1 |
| **RandomPerBin** | A per-session random config per bin (stable within a playthrough) | 1 |
| **ByVoice** | Each config becomes its own **voice**, playing every bin, anchored to a different chord tone | N (needs more than 1 config) |

**What ByVoice does in play:**
- One track per voice, and one territory per voice, each with its own colour (`chordVoiceColors`). The role's share is split across its voices.
- Still **one Star per role**. Successive ejections cycle through the voices.
- A bin advances only once **every** voice has filled it, so a 3-voice role takes 3 harvests per ring.
- Use it for a role you want to feel like a section (Opalite's Rhythm). It also triples that role's harvest load.

**ByBin as a toll.** Alternating a heavy config with a light one makes a toll followed by a bargain. Platform Zero Remix's Lead alternates 16 and 1 notes: the first Lead harvest is the motif's most expensive, the second its cheapest ([PUZZLE_DESIGN_GUIDE §6](PUZZLE_DESIGN_GUIDE.md)).

---

## 5. Role profiles: what each choice costs

Values from `Resources/Profiles/Musical Roles/`. Carve time ∝ 1/(1 − hardness): hardness 0.78 takes about 4.5× as long as filler.

| Family | Hardness | Note speed | Node (strength, flee speed, style) | Notes pay fuel | Drum weight |
|---|---|---|---|---|---|
| **Bass** | **0.78–0.85** (Hip Hop Sub, Subwoofer 0.85) | 1.0 | 180, 1→4, *Deliberate*: slow, stays in its own dust | ~14 (richest) | **1.0** |
| **Groove** | 0.55 (Rob Otto) – **0.85** (Blocks, Toms, Space Trumpet) | 1.0–1.2 | 110, 2→5, *Rhythmic*: burst/pause on the beat | 11–14 | 0.5 |
| **Harmony** | 0.45–0.575 | 1.4 | 140, 3→4.5, *Orbital*: circles and loops back | 10–11 | 0.5 |
| **Lead** | 0.25–0.30 (Guitar Wah **0.70**) | 1.55–1.6 | **40**, 4→10, *Darting*: dodges a closing ship, one hit catches | ~8 (Guitar Wah ~13) | 0.5 |
| **Rhythm** | **0.10** (all) | 1.1 | 100, 1.75→4.5, *Rhythmic* | ~6 | 0.5 |

- **Notes pay fuel** = lerp(5, 16, hardness) (`VehicleConfig.NoteFuel`). Hard roles cost more to dig through and pay more back.
- **Drum weight:** carving a Bass cell pushes the drums' intensity twice as hard as any other role (`DrumTrackConfig.bassCarveWeight`).
- **Drain resistance** (how much the dust saps a boosting ship) runs opposite to hardness: Bass 0.25, Rhythm 0.85.
- **Dodge radius** (`evasionCells`): Lead 6 cells (Guitar Wah 3); the others 1.5–3. Only Lead dodges.
- **Discard bomb radius:** Bass ×3, Harmony ×2, Rhythm ×1.5, Groove ×1.4, Lead ×1.

**Choosing a profile is choosing a terrain.** Swapping Finger Bass (0.78) for Subwoofer (0.85) makes Bass walls about 1.5× slower to cut. Picking Guitar Wah turns Lead from the easy role into a hard one, and halves its dodge radius.

---

## 6. Pattern by pattern

Each pattern's **Auto** settings decide how your roles, Star and nodes behave. No shipped maze overrides them. Sources: `Dust/MazePatternConfig.cs` (`ResolveMode`, `ResolveFor`, `ResolveShape`, `ResolvePlacement`), `Dust/TerritoryPlanner.cs` (`ResolveGeoFeature`), `Dust/RecordVaultPlanner.cs` (`AnchorPrefsFor`).

"Node ×" lists the discovery-node multipliers in the order speed / flee / turn / commit / evasion; 1 = unchanged.

### Tunnels: rooms and corridors
- **Walls:** a lattice of `corridorWidth`-wide rooms. The step sets how many rooms fit (⌊40 / step⌋ × ⌊18 / step⌋); the rooms are then **spread evenly across the grid** (`BuildRoomAnchors`), so real wall thickness = (grid span ÷ rooms) − width, not step − width. Busy music narrows corridors (§3), which thickens walls and can change the room count. Straightness and braid decide long boulevards vs. looping warrens.
- **Territory:** first role = **Ridge** (both ends of the long axis); the rest by density.
- **Star:** CorridorFollow, pathing through open corridors. **Node ×** 0.9 / 0.9 / 1.2 / 0.8 / 1: a bit slower, snappier turns, shorter commits.
- **Vault:** a square room-sized chamber, placed in a room with its shell on the walls.
- **Wall after a harvest:** with 1-cell walls, a walled role turns its cheap shortcuts back into hard walls. With 2+ cell walls the walls were already real, so it mainly removes star food and carving options.
- **Writing for it:** thin-walled Tunnels reward soft roles (the walls become shortcuts). Put a hard role first for a long Ridge haul. Nodes run toward border gaps on the left and right; mazes with few side gaps hold them in.

Real layouts at the busyness each motif actually has (16:9, 40 × 18; simulated from the generator, plazas ignored). "Walls" = solid between neighbouring rooms across / between rows; open = share of the grid not dust.

| Asset | step / width | As shipped: rooms, walls across / between rows, open | Character | Used by (busyness) |
|---|---|---|---|---|
| Boulevards | 6 / 5 | 6×3, **2 / 1–2**, ~85% (Remix). Phase One PZ: 6 wide, **5×2, 2–3 / 6**, ~77% | Wide straight roads | Platform Zero Remix (0.15); Platform Zero, Phase One (0.00) |
| Long Hallways | 5 / 4 | 8×3, 1–2 / 3, ~74% | Very straight, few loops | Ascending (0.25), Switchyard (0.14) |
| Braided Loops | 6 / 4 | 6×3, 3–4 / 3, ~74% | Many loops | Arrival (0.18), Last Light Boogie (0.21) |
| Braided Loops Existing | 5 / 3 | 8×3, 2–3 / 4–5, ~64% | Twisty, many loops | Adventure Awaits (0.29), A New Discovery (0.25) |
| Gentle Chambers | 7 / 4 | 5×2, 5 / 10, ~59% | Big rooms, plazas | Space (0.14) |

### DiagonalLanes: slanted bands
- **Walls:** parallel diagonal lanes, optionally cross-hatched, dashed (built-in doors) or wavy. Busy music packs them closer.
- **Territory:** every role is **Archipelago** (scattered patches along the lanes).
- **Star:** LaneGlide, sliding along the lane direction. **Node ×** 1 / 0.85 / 1 / 1.25 / 1: shorter getaways, longer commits.
- **Vault:** a capsule, placed in open lane space.
- **Wall after a harvest:** scattered patches harden into islands, with little rerouting.
- **Writing for it:** good for many roles at similar density, since nobody dominates. Thin (1-wide) lanes leak; thick ones (Fat Ribbons, 4 wide) make every crossing a dig, so hardness there matters a lot.

| Asset | Lane gap / width | Extras | Used by |
|---|---|---|---|
| Dashed Strafes | 7 / 2 | 4-cell doors every 12 | Assembly Line Shuffle |
| Fat Ribbons | 14 / 4 | — | Machine Room |
| Diamond Lattice | 8 / 1 | Cross-hatched, doors | Midnight Junction |
| Wavy Currents | 9 / 2 | Waves | Phantom Strut |

### RingChokepoints: rings around the Star
- **Walls:** concentric rings around the Star's start, with doors (or none); Spiral Gates twists each door.
- **Territory:** every role is a **Rings** wedge: one pie slice per role, in list order. This is the most readable layout for players.
- **Star:** RingOrbit, pathing plus a swirl around the centre. **Node ×** 1 / 1 / 1 / 0.8 / 1.
- **Vault:** a ring segment, on the walls, out toward the rim.
- **Wall after a harvest:** one wedge of every ring hardens; doors crossing it stay open only as grey doorways.
- **Writing for it:** best with 3–5 roles. Each role's hardness is literally a sector of the map, so mixing soft and hard roles gives the player an easy side and a hard side. Closed rings with no doors (Widening Orbits) mean every move in or out is a dig, and nodes inside can't escape until a ship cuts a gap *(reading)*.

| Asset | Spacing / thickness | Doors | Used by |
|---|---|---|---|
| Nested Boxes | 6 / 2 (square rings) | 4 × 4 wide | All five New World motifs |
| Spiral Gates | 6 / 2 | 1 per ring, twisting 35° | Funhouse Stumble |
| Widening Orbits | 4 / 1, widening outward | **none** | Deja Vu Disco (`Opalite`) |

### ClearBoxes: clearings in solid dust
- **Walls:** a solid field with a few clearings punched in (rectangles, ellipses, diamonds, plus shapes), sometimes linked by corridors. Busy music makes **fewer, smaller** clearings.
- **Territory:** by density, so a dense role is a big continent of solid field.
- **Star:** CorridorFollow inside the clearings. **Node ×** 1 / 0.85 / 1 / 1 / 0.7: weaker evasion, shorter flight.
- **Vault:** fills a clearing.
- **Wall after a harvest:** a continent becomes a huge impassable mass; the game punches ship-wide grey doorways so nothing is sealed off.
- **Writing for it:** the hardest pattern for carving. Almost everything is dig, so **role hardness and density are the difficulty**. Keep the densest role soft unless you want the hardest motif in the game (Parallax Garden puts dense Bass and Groove here). Sparse riffs help twice over: more clearings and smaller hard territories.

| Asset | Clearings | Used by |
|---|---|---|
| Plus Plazas | 4 × 9×9 plus shapes, some connectors | Parallax Garden |
| Round Clearings | 6 × 7×7 ellipses, no connectors | Silhouette Ballroom |

### DrunkenStrokes: scattered scribbles
- **Walls:** random or steered strokes across open space (Starburst radiates from the centre). Busy music thickens them.
- **Territory:** every role is **Archipelago**.
- **Star:** Direct, heading straight for food and sliding along walls. **Node ×** all 1.
- **Vault:** a geode at the edge of the map.
- **Writing for it:** mostly open, so pressure comes from tempo, note speed and the Star type, not from walls. Spokes can pinch off pockets that catch notes (Starburst traps more than its openness suggests).
- **Shipping:** Starburst (Rooftop Hop), Boulder Scatter (Tutorial).

### CellularAutomata and FullFill (no shipping motif uses them)
- **CellularAutomata:** organic caves. Territory by density; Star CorridorFollow; **Node ×** 1 / 0.9 / 1 / 1 / 0.85; vault carved into the rock. Seven assets exist (Caverns, Open Arena, Rock Islands, Winding Walls, Mirrored Temple…).
- **FullFill:** everything is dust. The Star **Burrows** (tunnels through other roles' dust as it goes). No asset uses this pattern.

---

## 7. Stars and discovery nodes

### Star type (`MotifProfile.starBehavior`)
| Star | Drift / hungry speed | Keep-clear radius | Feel | Used by |
|---|---|---|---|---|
| Drifting | 0.5 / 1.1 | 3 cells | Parks; the player brings food to it | Phase One, Platform Zero Remix, Last Light Boogie, Assembly Line Shuffle, Midnight Junction, Silhouette Ballroom, Tutorial |
| Fast | 2 / 2.5 | 3 | Wanders between feeds | New World, Reverie, Parallax Garden, Machine Room, Phantom Strut |
| Quick | 10 / 12.5 | 5 | Darts to food; the player chases it | Rooftop Hop, Switchyard |

- **The keep-clear pocket** stops cells near a hunting Star from regrowing, so holes the player cuts beside it stay open. It doesn't clear standing dust (`PhaseStarDustAffect.cs`, `forceRemoveExisting: false`).
- **Flowers.** A Star drinks only its own role's bloomed cells, one per note in the next bin. Dense riffs mean more carving before each harvest.
- **Harvest budget.** `nodesPerStar` harvests are shared across all roles, not per role. It also sets the vault shell thickness: ⌈nodesPerStar / 4⌉, 1–4 cells.

### Discovery nodes
- **Lifetime** = the note set's `mineNodeExpireAfterLoops`; 0 falls back to `DiscoveryTrackNodeConfig.defaultExpireAfterLoops` (3). It is the only per-motif source (the role profile no longer has its own value, since 2026-12-08). At 175 bpm and 16 steps, 3 loops is about 4 s; raise it for a fast motif you want to feel fair.
- **Movement:** nodes don't carve. They run open corridors, get pushed back out of dust, and escape only through gaps in the **left and right** edges.
- **They repaint dust they push into** with their own role (`DiscoveryTrackNodeDustInteractor.cs`). A node chased through another role's walls gradually moves territory, and with it star food and the next wall.
- **Per-maze feel** comes from the multipliers in §6.

### SuperNode (bonus round)
- **Trigger:** the motif sets `alternateChordProgressionProfile`, **and** a Star's role has already filled all 4 of its bins. With a small `nodesPerStar` (2–4) that rarely happens *(reading)*.
- **What happens:** one shard flies out for each other role whose track isn't full. Shards tunnel through **their own role's dust** and bounce off everything else. Catching every shard fills those tracks and switches to the alternate chords.

---

## 8. Recipes for composers

| I want… | Do this in the music |
|---|---|
| **A chase motif** | Quick Star; high bpm; a Lead with high-pitched notes (fast fleeing) and short notes (zippy collectables); an open pattern (Strokes, Lanes). |
| **A dig motif** | A solid pattern (Boxes, Fat Ribbons, closed rings); make the densest role a hard one (Bass, hard Groove); long `nodesPerStar`. |
| **A calm, readable motif** | Rings with 3–4 roles of contrasting hardness; Drifting Star; bpm ≤ 120; sparse riffs (3–5 notes per bin). |
| **One role as a landmark** | Make it about 2× denser than the others (Continent), or list it first on Tunnels (Ridge). Soft makes it a highway; hard makes it a mountain. |
| **A toll, then a bargain** | ByBin with a heavy config and a light config on the same role. |
| **A section that takes teamwork** | ByVoice with 2–3 configs: several territories, and the ring needs every voice. |
| **More room to breathe on a solid maze** | Thin out every riff (fewer notes per bin → more and bigger clearings, smaller hard territories). |
| **Fairer captures at high tempo** | Raise `mineNodeExpireAfterLoops` to 5–6; write Lead lower in its range. |
| **Louder drums sooner** | Give Bass territory near the start and on the obvious routes: Bass carves push intensity twice as hard. |
| **Avoid an empty-feeling motif** | Give every role at least 2–3 notes per bin; a 1-note bin makes a tiny territory and a one-flower Star. |

---

## 9. Notes and resolved oddities
- **By design:** no maze sets Custom Star or discovery-node navigation. The Auto tables in §6 are the intended behaviour; add a Custom block on a maze asset only to tune one maze.
- **Tunnels width isn't exactly neutral at busyness 0.5** (×0.95). It keeps its original curve on purpose: one cell of corridor width can change the whole room grid (see the Boulevards row above), and shipped Tunnels mazes were designed on this curve (`MazeDensityModulation.TunnelsCorridorWidth`).

Resolved 2026-12-08 (compiled, not playtested):
- Rhythm notes got their own hop (they used to fall back to a straight dart).
- Node lifetime comes only from the note set; the dead profile field is gone.
- Harmony nodes flee faster on higher chords (3 → 4.5).
- The Star's voice cycling counts the motif's real voice tracks instead of asking the role library.
- Wrong comments and tooltips in `MotifProfile` and `MusicalRoleProfile` were corrected.
- Every other busyness knob is exactly neutral at 0.5 (`MazeDensityModulation.Around`); no shipped maze changed.
- Parallax Garden's asset was renamed from `Parlallax Garden.asset`.

---
Last verified against code: 2026-12-08 (6a6e1e2c).
