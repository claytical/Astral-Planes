# Composing for Mazes: how a motif's music becomes its puzzle

**What this is.** A guide for whoever writes a motif's music. It answers: *"I'm writing for maze pattern X. What happens in play if I add a role, choose a different role profile, write a denser riff, use several voices, write high or long notes, or pick a faster Star?"*

- Each fact gives the effect in play first, then the knob and the file.
- [PUZZLE_DESIGN_GUIDE.md](PUZZLE_DESIGN_GUIDE.md) is the designer's view: one motif walked layer by layer, plus solution counts. [DIFFICULTY_SCALE.md](DIFFICULTY_SCALE.md) rates every motif.
- System detail: [mazes-territory](../systems/mazes-territory.md), [stars](../systems/stars.md), [track-nodes](../systems/track-nodes.md), [collectables](../systems/collectables.md), [instrument-tracks](../systems/instrument-tracks.md), [vehicle-energy](../systems/vehicle-energy.md), [dust-grid](../systems/dust-grid.md). Fuel numbers per motif: [ENERGY_AUDIT](../audits/ENERGY_AUDIT.md).
- §8–§10 cover what happens *during* play: the energy economy, bombs, and how the terrain shifts with each harvest.
- Numbers come from the code and asset YAML on 2026-12-08. Effects marked *(reading)* are inferred from the code and have not been playtested.

Paths are relative to `Assets/Scripts/` unless they start with `Resources/` (= `Assets/Resources/`).

---

## 1. The five choices that shape the puzzle

| You choose | Where | What it does to the maze |
|---|---|---|
| **Maze pattern** | `MotifProfile.mazePattern` | The wall layout, how the Star moves, how discovery nodes run, where the record vault sits, and which territory shapes your roles get (§6). |
| **Which roles, in what order** | `MotifProfile.roleNoteConfigs` | Each role gets one Star, one territory of hidden dust, and one ring band on the record. On Tunnels the **first-listed role** becomes a Ridge (two end caps). After each harvest, that role's dust turns into the wall the map moves around (§10). |
| **Which role profile** per role | `RoleMotifNoteSetConfig.roleProfile` | Dust hardness (how slow and costly it is to carve), note speed, how notes move, fuel paid per note, discovery-node behaviour, the pitch range that sets how fast the node flees (§5), and the size of a dropped note's bomb (§9). |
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

Note counts per role for every motif: [COMPOSITION_TABLE](../audits/COMPOSITION_TABLE.md) (**Tools/Astral Planes/Report Motif Composition**).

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
- **Bombs:** a dropped Bass note blasts 3× as wide as a Lead one and leaves permanent craters; Lead leaves none (§9).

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
| Default Star Behavior (was Drifting) | 0.5 / 1.1 | 3 cells | Parks; the player brings food to it | Phase One (A New Discovery's Stars draw Burrower instead), Platform Zero Remix, Last Light Boogie, Assembly Line Shuffle, Midnight Junction, Silhouette Ballroom, Tutorial |
| Fast | 2 / 2.5 | 3 | Wanders between feeds | New World, Reverie, Parallax Garden, Machine Room, Phantom Strut |
| Quick | 10 / 12.5 | 5 | Darts to food; the player chases it | Rooftop Hop, Switchyard |

These three are the **Wanderer** personality at different speeds. A motif can instead give its Stars a weighted mix of personalities (`MotifProfile.starPersonalities`; see [stars.md](../systems/stars.md) Personalities).

- **The keep-clear pocket** stops cells near a hunting Star from regrowing, so holes the player cuts beside it stay open. It doesn't clear standing dust (`PhaseStarDustAffect.cs`, `forceRemoveExisting: false`).
- **Flowers.** A Star drinks only its own role's bloomed cells, one per note in the next bin. Dense riffs mean more carving before each harvest.
- **Harvest budget.** `nodesPerStar` harvests are shared across all roles, not per role. It also sets the vault shell thickness: ⌈nodesPerStar / 4⌉, 1–4 cells.

### Discovery nodes
- **Lifetime** = the motif's `captureWindow` tier (since 2026-12-13): a guaranteed minimum in seconds, then expiry on the next loop boundary (DIFFICULTY_SCALE §3.4a). Tempo and loop length no longer change it; note sets no longer set it.
- **Movement:** nodes don't carve. They run open corridors, get pushed back out of dust, and escape only through gaps in the **left and right** edges.
- **They repaint dust they push into** with their own role (`DiscoveryTrackNodeDustInteractor.cs`). A node chased through another role's walls gradually moves territory, and with it star food and the next wall.
- **Per-maze feel** comes from the multipliers in §6.

### SuperNode (bonus round)
- **Trigger:** the motif sets `alternateChordProgressionProfile`, **and** a Star's role has already filled all 4 of its bins. That needs `nodesPerStar` of at least 9 ([STRATEGY_AUDIT §2](../audits/STRATEGY_AUDIT.md)).
- **What happens:** one shard flies out for each other role whose track isn't full. Shards tunnel through **their own role's dust** and bounce off everything else. Each shard caught fills its track. Catching every shard switches to the alternate chords and ends the motif.

---

## 8. Energy: what your motif pays and what it costs

Everything here comes from role energy (2026-12-04) and carve pressure (2026-12-07). Both are compiled but **not playtested** *(reading)*. Code: `Gameplay/Core/Vehicle*.cs`, `VehicleConfig` (`NoteFuel`, `FreshDustYield`, `CarvePressure01`); values in `Resources/Config/Ship/Gameplay/DefaultVehicleConfig.asset`. Full model: [ENERGY_AUDIT](../audits/ENERGY_AUDIT.md) §6–§8.

### The ledger
| Income | Amount |
|---|---|
| Note caught | lerp(5, 16, role hardness): Rhythm ≈ 6, Lead ≈ 8, Harmony ≈ 10, Bass ≈ 14 |
| Fresh dust | lerp(0.1, 0.6, hardness), **once** per never-carved role cell. Regrown cells and filler pay nothing |
| Failed or sacrificed release | 25% of the note's fuel |
| Exit wisp | A full tank for every living ship |

| Cost | Amount |
|---|---|
| Boosting | The ship's `burnRate` per second (12.5–40) |
| Breaking a cell | `carveFuelPerCell` (1) × pressure, once per cell |
| Hull touching dust while boosting | Per cell, ×lerp(1, 5, pressure) |
| Bomb blast | See §9 |

**Headline: a note pays about 10× what carving costs.** Boosting through open space is what empties a tank. Hard dust mostly **slows** a ship: boost speed is capped at max × (1 − 0.6 × pressure), and entering harder dust takes a one-time bite out of velocity.

**Pressure depends on the ship.** pressure = hardness × (1 − ship bypass) / plowChip^0.75. The same Bass wall is mud to a Tumble (0.78) and nearly a corridor to a Chonky (0.09). Ship × role table: [PUZZLE_DESIGN_GUIDE §4](PUZZLE_DESIGN_GUIDE.md).

### What you control
- **Notes per bin = fuel per harvest.** A dense bin costs more to feed (more flowers to carve) and pays more back (more notes to catch).
- **Hardness pays twice.** A hard role is slow to cut, but its notes and its fresh dust are richer. A Bass-dense motif is a rich motif; a Rhythm-heavy one is lean.
- **Tempo** speeds up notes, so more boost seconds go into chasing them.
- **`nodesPerStar`** is the number of paydays.
- **ByBin toll/bargain** (§4) is also an energy curve: an expensive harvest followed by a cheap one.

### Payback: boost seconds one harvest buys
Fuel from the average harvest ÷ the ship's burn (from ENERGY_AUDIT §7). Under about 1 s means a single harvest barely covers the boost it took to reach it.

| Motif | Fuel per harvest | Howler | Zip | Chonky | Squiggle |
|---|---|---|---|---|---|
| Tutorial (Lead only) | 16 | 0.4 | 0.7 | 1.1 | 1.8 |
| Phase One Platform Zero | 24 | 0.6 | 1.0 | 1.6 | 2.6 |
| Switchyard (Rhythm-heavy) | 33 | 0.8 | 1.3 | 2.2 | 3.6 |
| Ascending (Bass 7) | 64 | 1.6 | 2.6 | 4.3 | 6.8 |
| Picking Up (Bass 14) | 113 | 2.8 | 4.5 | 7.5 | 12.0 |

Every motif: **Tools/Astral Planes/Report Motif Energy Budget** → [ENERGY_AUDIT_TABLES](../audits/ENERGY_AUDIT_TABLES.md).

### Strategies the music creates
- **Untouched territory is a bank.** Its first break pays fresh yield; re-carving it pays nothing, so carve-and-regrow farming is impossible. A big untouched hard Continent is a reserve the player can spend when low.
- **Catch, don't cruise.** Fuel comes from notes, so routes that pass near notes and Stars pay. Long empty boosts don't.
- **A node in someone else's dust is a fuel decision.** Cut through Bass to reach a cheap Lead node (slow, but the fresh Bass pays a little back), or go around (fast, but burns boost).
- **Ship choice is a terrain choice.** A high-chip or bypass ship turns hard roles into profit; a 1-chip ship bleeds in them.

**Writing guidance:** avoid opening a phase with a motif that is both sparse and soft. The Tutorial and Phase One Platform Zero are already the leanest (2 notes per harvest). If you want a survival motif, make it lean on purpose (§11).

---

## 9. Bombs: what a dropped note does to the map

Code: `Gameplay/Mining/Collectable.Bomb.cs`, `.BombTelegraph.cs`, `Gameplay/Core/Vehicle.NoteRelease.cs`, `Dust/CosmicDustGenerator.DiscardBlast.cs`. Values: `Resources/Config/Collectables/Gameplay/CollectableTuning.asset` (bomb block) and each role profile's Collectable Bomb fields. Not playtested *(reading)*.

### When a note becomes a bomb
Bombs exist **only in Manual release mode**, where caught notes ride the ship until the player releases them on their step. A carried note becomes a bomb when:
- its release window passes without a release,
- the player releases outside the window (a **sacrifice**: 25% fuel back), or
- the ship carrying it dies.

In Auto mode notes deposit themselves and never become bombs.

**The fuse runs to the note's own step** (`ComputeDepositDsp`), with a 2 s minimum (`minFuseSeconds`). A note dropped just after its step ticks for nearly a full loop; one dropped just before ticks for the minimum. The telegraph stays dark until the last 2.5 s (`dangerWindowSeconds`), then turns red. A ship bumping the bomb sets it off at once.

**For the composer:** where a note sits in the loop and how long the loop is set how long its bomb ticks. Slow tempos and long loops make lazy bombs that can be walked into place. Fast, short loops make urgent ones.

### The blast
- **Radius** = `blastRadius` (2 world units) × the role's `bombBlastRadiusMul`:

| Role | Radius | Craters (`bombPermanentClearRatio01`) | Fuel drained from a ship at the centre |
|---|---|---|---|
| Bass | ×3 (6 units) | **40%** | **7.8** |
| Harmony | ×2 (4) | 33% | 3.3–6.4 |
| Rhythm | ×1.5 (3) | 28% | 2.3 |
| Groove | ×1.4 (2.8) | 20% | 5.5–7.8 |
| Lead | ×1 (2) | **0%** | 3.3 (most profiles; 1–5.5) |

- **Ships** in the radius lose 10 × lerp(1, 0.1, role `drainResistance01`) fuel (`Collectable.amount` × `drainMultiplier`), ×0.25 at the edge, and get knocked away. **This includes co-op partners.**
- **Dust:** every solid cell in the radius is cleared, **filler included**. Cosmic Blocks and the vault shell are immune.
- **Craters:** a shuffled share of the cleared cells never regrow this motif.
- **The rest regrow after 3 s with flower buds.** A bomb blast blooms like the plow does (`CosmicDustGenerator.cs`, regrow commit); filler cells stay open for good.

### Bomb strategies
1. **A free excavation.** A dropped Bass note clears a hole three times a Lead blast's radius through any dust, at no carve cost, and 40% of it stays open. On a solid pattern this can be the cheapest way through a wall.
2. **A mass bloom.** The cells that regrow come back budded. A bomb inside a role's territory, near that role's Star, plants a whole patch of star food at once *(reading)*.
3. **Craters are permanent, both ways.** They make a lasting route, but they take that territory's future star food and future wall away for the rest of the motif.
4. **Blocks shrug it off.** A bomb inside a walled role does nothing to the wall.
5. **The price.** You lose the note (25% fuel back at most), its ring step stays unfilled so the harvest may fail (§10), and the blast drains anyone standing in it.

**For the composer:** role choice sets the blast. A Bass-heavy motif turns every dropped note into a big excavator; a Lead-heavy one makes drops forgiving. Velocity and duration don't affect bombs.

---

## 10. Evolving terrain: how the map changes as you play

The maze you build in §3–§6 is only the starting map. Every harvest rearranges it. Code: `CosmicBlockField.cs`, `Dust/CosmicDustGenerator.Blocks.cs`, `Dust/CosmicDustGenerator.RoleRegrowth.cs`, `DiscoveryTrackNodeDustInteractor.cs`. Lifecycle detail: [dust-grid](../systems/dust-grid.md). Not playtested *(reading)*.

### The wall moves every ring
When a ring lands on the record, **every solid cell of the role just harvested becomes a Cosmic Block**: indestructible, and never star food. At the same time the previous wall turns back into dust. Example with three roles:

| Ring lands for | Wall | What reverts |
|---|---|---|
| Bass | Bass's dust | — |
| Lead | Lead's dust | Bass: blocks become dust again, and its empty cells regrow with buds |
| Bass | Bass's dust | Lead |
| Harmony | Harmony's dust | Bass |

- **The walled role has no Star** until its wall reverts, so you can't harvest the same role twice in a row.
- **No deadlock.** If no other role can still make progress, no wall rises. A single-role motif never walls.
- **No traps.** Cells that keep every ship, note and Star reachable stay as grey **passage**: carvable, never food. Cells a ship overlaps when the wall rises also become passage.
- **ByVoice** roles re-wall on every voice's fill.

**The player chooses the order; you choose the stakes.**
- Walling the densest role (a Continent) reshapes most of the map; walling an Island is local.
- With two roles the wall ping-pongs predictably. With four, the player has real choices about which part of the map to lock next.
- On Tunnels, walling the Ridge closes both ends of the map.
- Each pattern's **Wall after a harvest** bullet in §6 describes the result for that pattern.

### Next-wall preview
From the moment a burst spawns, its role's dust swells part-way toward block form. The swell grows as the notes resolve, and the current wall shimmers. **Previewed cells are still carvable**, so a player who sees the swell can cut a route through the coming wall before it lands (`CosmicBlockField`: `preBlockEnabled`, `preBlockMaxShare01`).

### What each state does to the ground
| Role state | Cut a hole and… |
|---|---|
| **Normal** | It regrows in 3 s, budded if a ship or bomb cut it |
| **Suspended**: its Star is charged, through capture and burst | It **stays open** until the ring lands |
| **Failed attempt**: node escaped or expired, or the burst missed the ring | Buds wilt; the whole empty territory regrows **without** buds |
| **Blocked**: walled | It can't be cut; empty cells stay empty until the wall reverts |
| Filler (any time) | It never regrows |
| Bomb crater (any time) | It never regrows this motif |

**The key consequence: only solid cells become blocks.** From the moment a role's Star charges, holes cut in that role's dust stop regrowing, and they're still holes when the ring lands. **A channel cut through a role during its own harvest becomes a gap in its wall.** Cells the Star drank are held the same way, so its meal leaves holes too *(reading)*. Holes cut earlier regrow in 3 s and join the wall.

### Nodes move territory
A discovery node doesn't carve, but every dust cell it pushes into takes on the node's role. A chase through another role's walls slowly shifts territory, and with it star food and the shape of the next wall.

### What to remove and what to leave
| Dust | Remove it | Leave it |
|---|---|---|
| **Filler** | A permanent shortcut; no food, no fuel | A wall that never moves and never locks |
| **Fresh role dust** | Fresh-dust fuel, reveals its colour, a bud in 3 s | A fuel bank for later; mass for that role's future wall |
| **Role dust near its Star** | Immediate food | Nothing gained |
| **Role dust far from its Star** | A path, plus buds the Star has to travel to | It stays part of that role's future wall |
| **A charged or swelling role** (the next wall) | The gap survives the wall | It locks when the ring lands |
| **Another role's dust around a node** | Faster reach, slow and costly if hard | Go around and burn boost instead (§8) |

### What you control
- **Density → territory size → wall size.** Your densest role makes the biggest wall.
- **Role count** sets how the wall cycles (two roles ping-pong, more roles give choices).
- **Hardness** sets how costly it is to pre-cut a coming wall.
- **Pattern** sets how much a wall matters: Boulevards walls are 1–2 cells, so a wall mostly undoes shortcuts; Gentle Chambers walls are 5–10, so a wall can close whole rooms.
- **`nodesPerStar`** sets how many times the wall moves.

### After the motif: the score maze
When the record spins off, the interstitial maze is your motif written out as walls: a piano roll, with the loop running left → right and pitch running bottom → top. Every note is a wall in its role's hardened colour: Bass a thick bar, Harmony chords joined into blocks, Lead one continuous melody line, Groove short stubs, Rhythm dots. While the loop is still playing, each wall lights up when its note sounds.
- **Note count sets the density.** A sparse motif gets thicker walls and a dense one thinner, so the maze always stays passable.
- **Register sets the layout.** A wide-range Lead draws tall diagonals, a low Bass line a floor, stacked chords solid blocks.
- Details: [path-choice.md](../systems/path-choice.md).

---

## 11. Recipes for composers

| I want… | Do this in the music |
|---|---|
| **A chase motif** | Quick Star; high bpm; a Lead with high-pitched notes (fast fleeing) and short notes (zippy collectables); an open pattern (Strokes, Lanes). |
| **A dig motif** | A solid pattern (Boxes, Fat Ribbons, closed rings); make the densest role a hard one (Bass, hard Groove); long `nodesPerStar`. |
| **A calm, readable motif** | Rings with 3–4 roles of contrasting hardness; Default Star Behavior; bpm ≤ 120; sparse riffs (3–5 notes per bin). |
| **One role as a landmark** | Make it about 2× denser than the others (Continent), or list it first on Tunnels (Ridge). Soft makes it a highway; hard makes it a mountain. |
| **A toll, then a bargain** | ByBin with a heavy config and a light config on the same role. |
| **A section that takes teamwork** | ByVoice with 2–3 configs: several territories, and the ring needs every voice. |
| **More room to breathe on a solid maze** | Thin out every riff (fewer notes per bin → more and bigger clearings, smaller hard territories). |
| **Fairer captures at high tempo** | Raise the motif's `captureWindow` tier; write Lead lower in its range. |
| **Louder drums sooner** | Give Bass territory near the start and on the obvious routes: Bass carves push intensity twice as hard. |
| **Avoid an empty-feeling motif** | Give every role at least 2–3 notes per bin; a 1-note bin makes a tiny territory and a one-flower Star. |
| **A lean, survival motif** | Soft roles (Rhythm, Lead), sparse bins, an open pattern and a fast tempo: little fuel per harvest and lots of boosting (§8). Don't open a phase with it. |
| **A rich motif** | A dense Bass line and a Default Star Behavior: every harvest pays well, and untouched Bass is a fuel bank. |
| **Bombs as tools** | Manual mode with dense Bass or Harmony on a solid pattern (ClearBoxes, Fat Ribbons): a dropped note digs a wide hole, and a good share of it stays open (§9). |
| **Forgiving drops** | A Lead-heavy motif: small blasts and no craters. |
| **A shifting maze** | 3–4 roles of similar density on Rings or Lanes: every harvest locks a different wedge or band, and the player picks which (§10). |
| **A landmark that locks** | One Continent role (about 2× denser) across the main route: harvesting it walls the map's spine until another ring lands. |

---

## 12. Notes and resolved oddities
- **By design:** no maze sets Custom Star or discovery-node navigation. The Auto tables in §6 are the intended behaviour; add a Custom block on a maze asset only to tune one maze.
- **Tunnels width isn't exactly neutral at busyness 0.5** (×0.95). It keeps its original curve on purpose: one cell of corridor width can change the whole room grid (see the Boulevards row above), and shipped Tunnels mazes were designed on this curve (`MazeDensityModulation.TunnelsCorridorWidth`).

- **§8–§10 rest on systems that are compiled but not playtested:** role energy (12-04), carve pressure (12-07), bomb bloom and crater ratios, the next-wall preview (12-01) and role regrowth states (11-25). Treat their strategies as *(reading)* until a playtest confirms them.

Resolved 2026-12-08 (compiled, not playtested):
- Rhythm notes got their own hop (they used to fall back to a straight dart).
- Node lifetime comes only from the note set; the dead profile field is gone.
- Harmony nodes flee faster on higher chords (3 → 4.5).
- The Star's voice cycling counts the motif's real voice tracks instead of asking the role library.
- Wrong comments and tooltips in `MotifProfile` and `MusicalRoleProfile` were corrected.
- Every other busyness knob is exactly neutral at 0.5 (`MazeDensityModulation.Around`); no shipped maze changed.
- Parallax Garden's asset was renamed from `Parlallax Garden.asset`.

---
Last verified against code: 2026-12-08 (4c11d162). §8–§10 added 2026-12-08.
