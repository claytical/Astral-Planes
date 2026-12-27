# Puzzle Design Guide: Mazes × Motifs (2026-11-25)

*Last checked against code, assets and `docs/systems/`: 2026-12-26 (d06ec808 + working tree).*

**What this is.** A designer's guide to the puzzle that a `MotifProfile` and its `MazePatternConfig` create together. **Platform Zero** (Somnambulist Station) is the worked example throughout.

> **Naming (2026-12-08).** The worked example is the 175 bpm Somnambulist Station motif, renamed `Somnambulist Station/Platform Zero Remix.asset` on 12-01. The motif now called **Platform Zero** (`Phase One/Motifs/`) is a different, smaller motif: 137 bpm, 32 steps, `nodesPerStar` 2, Bass + Lead (Electric Guitar). §12 covers it with the rest of Phase One. In this guide "Platform Zero" means the Remix, except where a passage says **Phase One Platform Zero** (the trap-tier material in §1 and §6b).

- Each layer explains what the knobs do to play.
- §9 estimates how many ways there are to solve a motif, and whether the choice between them matters.
- §10 starts with **how to choose roles, harvests and maze together**, then lists recipes.
- §12 walks through the seven **early** motifs (Platform Zero, the five in Phase One, and Building), and how each changes the challenge by ship and by play style.
- File and line references are collected in the appendix.

**Companions:**
- [COMPOSING_FOR_MAZES.md](COMPOSING_FOR_MAZES.md): the composer's view: what role choice, riff density, voices, pitch and duration do in each maze pattern.
- [docs/systems/](../systems/README.md): current reference per system, especially [mazes-territory](../systems/mazes-territory.md), [dust-grid](../systems/dust-grid.md), [stars](../systems/stars.md), [track-nodes](../systems/track-nodes.md), [traps](../systems/traps.md), [vehicle-energy](../systems/vehicle-energy.md) and [rings-records](../systems/rings-records.md).
- [ECOSYSTEM.md](../../ECOSYSTEM.md): how the systems connect.
- [DIFFICULTY_SCALE.md](DIFFICULTY_SCALE.md): motif difficulty tiers.
- [STRATEGY_AUDIT.md](../audits/STRATEGY_AUDIT.md): how much role choice matters in every motif, with suggested retunes. [STRATEGY_TABLES.md](../audits/STRATEGY_TABLES.md) holds the generated numbers.
- History: [CONFIG_AUDIT.md](../audits/CONFIG_AUDIT.md), [DUST_LIFECYCLE_AUDIT.md](../audits/DUST_LIFECYCLE_AUDIT.md), [MAZE_VAULT_AUDIT.md](../audits/MAZE_VAULT_AUDIT.md), [RECORD_RECOVERY_STATUS.md](../audits/RECORD_RECOVERY_STATUS.md).

**Updated 2026-12-01** for code that changed after the first draft: walls move with every harvest (§6), territories are BudgetedConnected (§3), and three new tells (next-wall preview, hardness grain, carve seeds).

**Second pass, 2026-12-01** (after a Platform Zero playtest):
- Platform Zero's motif filler is now **0**; the Boulevards floor keeps it at 10% (§1, §3).
- Territory budgets have a **harvest floor**, and the biggest role **grows first** (§3).
- A **failed attempt** now costs the role its flowers (§6).
- Notes no longer carve dust while they move (§6).

**Third pass, 2026-12-07** (trap-difficulty branch; compiled, mostly not playtested):
- **Carving has a feel and a price per ship.** Carve pressure = hardness × ship stats drives slow-down, an entry bite and fuel per broken cell. Notes pay fuel by role hardness (§4).
- **Trapped notes are a designed layer.** Each motif can set a trap tier (1–5). Intentional traps are **sealed** in dust: boxed in, crusted, bright, and uncatchable until dug out (new §6b).
- Notes keep their landing cell open; landing cells are unique across tracks; note speed follows tempo (§6).
- Territory assignment lives in the pure `TerritoryPlanner` (appendix).

**Fourth pass, 2026-12-13** (after the 12-12 playtest fixes; compiled, not playtested):
- **Notes pay a fuel budget, not a flat rate.** Each burst's note fuel is sized to the discovering ship's cost to work that motif, × `MotifProfile.energyTightness` (§4).
- **Every broken cell costs a flat carve fee**, filler included, and wide plows pay it per cell they break (§4).
- **Carving beyond what Stars need stays open for the motif** instead of regrowing (§4).
- **Star personalities are per motif** (§5). Phase One uses **Curious**, the worked example uses **Teaser**.
- **Groove style** (Cozy Co-Pilot / Groove Commander) is now covered as a puzzle lever (§6).
- New **§12**: the Phase One motifs, by ship and play style.

**Fifth pass, 2026-12-14** (audit against the final 12-13 balance; the fourth pass was written mid-playtest):
- **Capture window is a tier, not loops.** §1 and §12.0 still quoted "3 loops"; now Remix = Mastery, Phase One Platform Zero = Gentle, the rest of Phase One = Standard (§6).
- **Final Ascending values:** `energyTightness` **0.32** (not 0.5), trap tier 3 kept, accepted as the Standard reference (§12.2).
- **Fuel budget recalibrated:** access 0.25 → 0.08, chase time scales with ship speed; gravity voids refuel at 20/s (§4).
- **Swoop's tank is 110** (was 175): its figures are rescaled (est.) and it is no longer the "easiest ship" (§12).
- **Vault edge strips:** no note lands in a ship-too-narrow strip between the vault and the edge (§6, §8).
- **Tank Refills** (Options → Modifiers) noted as a player-side assist, not a puzzle lever (§4, §9).

**Sixth pass, 2026-12-16** (brought in line with the strategy audit):
- **Solutions are counted with the moving wall** (§9). The Remix has 972 orders, not 4,020.
- **Live roles and the SuperNode race** are now design levers (§9E), and §10 opens with a table for choosing roles, `nodesPerStar` and maze.
- **Building** joins Phase One (§12.7), and A New Discovery is now 5 harvests at trap tier 3 (§12.6).
- Two facts about the worked example are fixed: its Harmony and Rhythm note counts were swapped (§1), and its Stars are Teasers (§1, §5).

**Seventh pass, 2026-12-26** (full documentation audit, [DOCS_AUDIT.md](../audits/DOCS_AUDIT.md)):
- **The phases moved.** The Phase Library is now Simple Loops (Platform Zero, the tutorial phase) → Phase One (Ascending, Arrival, Space, Adventure Awaits, A New Discovery) → New World → Get to Work (Funhouse Stumble, Midnight Junction, Phantom Strut, Silhouette Ballroom, Building). "Phase One Platform Zero" in this guide still means the 137 bpm motif, wherever it sits.
- **The worked example isn't in the Phase Library right now**, nor are Switchyard, Last Light Boogie, Parallax Garden and the other motifs missing from that list. They are still useful examples.
- §12.0's fuel table now comes from the 2026-12-14 report. The exit wisp refuels every living ship (§8).

Older counts that depend on the filler ratio or Voronoi territories are marked where they changed.

**Confidence.** Every number below was read from the asset YAML or the code on 2026-11-25. Items marked **(est.)** are derived, not observed. Confirm them in a playtest with `[MAZE:DIAG]` and `[VAULT] Planned`.

---

## 0. The puzzle in one paragraph

The motif grows a maze of dust. The **pattern** decides where the walls are. Each wall cell secretly belongs to one of the motif's **roles** (Bass, Harmony, …) or is grey **filler**, and it shows that role only as a darkened, latent tint.

1. The player boosts to **carve** dust. Carving reveals the cell's role. How hard a cell is to carve shows *before* contact as the grain of its core, and *during* contact as the ship slowing down and paying fuel (§4).
2. A carved cell holds a small dim **seed** in its role's colour, then regrows 3 s later with a **flower bud**, as long as that role's Stars still need food. Carves beyond that stay open for the motif (§4).
3. Each role has a **Star** that can only eat **bloomed cells of its own role**. Its tendrils show how many more it needs: one per note it will release.
4. A fed Star ejects a **discovery node**.
5. Catching the node releases the notes, and carrying them home fills one **bin** of that role's ring. Where a note lands is set by the music; some land **trapped** in dust and must be dug out first (§6b).
6. **Every harvest walls the role just harvested**: when its ring lands on the record, that role's dust hardens into impassable **Cosmic Blocks** and the previous wall reverts, so the maze changes shape every harvest. While the notes are still being caught, the coming wall is already visibly swelling (§6).
7. When the motif's shared **harvest budget** (`nodesPerStar`) is spent, the record's sealed **vault** explodes.
8. The player collects the record and picks an **exit**.

The puzzle is a routing and scheduling problem:
- **which** role to feed next,
- **where** its dust is,
- **how** to get there through walls you can cut,
- **what it costs** to dig out the notes it releases,
- and what the maze will look like **after** that role walls off.

---

## 1. Platform Zero at a glance

`Assets/Resources/Profiles/Motifs/Somnambulist Station/Platform Zero Remix.asset`

| Field | Value | Puzzle effect |
|---|---|---|
| `bpm` / `stepsPerLoop` | 175 / 16 | Fast loops: about 1.37 s each. Tempo no longer sets the capture window (next row); it sets note speed. |
| `captureWindow` | **Mastery** | A node lives at least 3.5 s, then expires on the next loop boundary: **3.5–4.9 s**, the tightest window in the game (§6). |
| `keyRootMidi` | 60 (C) | None (musical only). |
| `nodesPerStar` | **6** | The harvest budget, shared across all roles. It also sets vault shell thickness ⌈6/4⌉ = **2**. |
| `starPersonalities` | **Teaser** ×1 | Keeps its distance from the nearest ship and backs off when you close in; it gives a little less ground each time (§5). Keep-clear radius 3. |
| `mazePattern` | Tunnels – Boulevards | See §2. |
| `roleGeoConfigs` | *(empty)* | Territory comes from defaults (§3). |
| `genericFillRatio01` | **0** (set 2026-12-01; it was 0.57 for a while) | The pattern's `minGenericFillRatio01` (0.1) wins, so **10%** of the walls are still grey filler, which never regrows once carved. A 12-01 run logged 16 filler cells out of 162. |
| `chordProgression` | Uneasy – Mirror (i-V-i-V) | None (musical only). |
| `alternateChordProgressionProfile` | Sad – Resolve (i-iv-V-i) | Allows a **SuperNode**, but 6 harvests is too few to reach one (§9E). |
| `intensityClipTags` | 6 clips on the diagonal (0, .2 … 1) | Carving moves one ladder of intensity (§7). |
| `entryLoopCount` | 1 | The drums wait one loop and then for the first carry. |
| `spawnVehicleTrap` | off | — |
| `trapDifficultyTier` | *(not set: Natural)* | The trap report grades it **T1**, with no notes trapped. *Phase One Platform Zero* sets tier **1**, but its notes land in a Bass ridge with nothing softer within 3 cells, so it still grades **T3 by severity** (§6b). |
| `roleNoteConfigs` | 5 configs, 4 roles (below) | Defines the roles, their order, and how many notes each harvest needs. |

**Roles, in list order.** List order matters only on Tunnels (§3).

| # | Role | Profile | Carve resistance | Selection | Riff (notes per bin) |
|---|---|---|---|---|---|
| 0 | **Bass** | Finger Bass | **0.78** (hardest) | RandomPerBin, 1 config | bass-bounce: **3** |
| 1 | **Rhythm** | Jazz Keys | **0.10** (softest) | ByVoice, 1 config, so 1 voice | groove-bounce: **2** |
| 2 | **Harmony** | Still Sky | **0.475** | RandomPerBin, 1 config | harmony-bounce: **3** |
| 3 | **Lead** | Palm Guitar | **0.25** | **ByBin, 2 configs** | lead-bounce uses `lead-16`: **16**; lead-bounce-alt: **1**. Alternates 16 / 1 / 16 / 1. |

*Counts are distinct steps in the riff assets, which is what Star flowers count. Corrected 2026-12-16: Harmony and Rhythm were swapped.*

Things to notice:
- **Lead costs the most and swings the most.** Its first bin needs 16 zaps; its second needs 1. That makes Lead a toll you pay once to unlock a cheap follow-up (see §9).
- **Rhythm is the softest dust (0.10), and Bass is the hardest (0.78).** Bass also pushes the drums twice as hard as any other role (§7).

---

## 2. Layer 1: Walls (Tunnels – Boulevards)

`Assets/Resources/Mazes/Tunnels - Boulevards.asset`, `patternType: Tunnels`.

| Knob | Value | Meaning |
|---|---|---|
| `corridorStep` | 6 | Room-to-room pitch. |
| `corridorWidth` | 5 | Corridors and rooms are **5 cells wide**. The step only sets the room count (⌊40/6⌋ × ⌊18/6⌋ = 6 × 3); rooms are then spread evenly across the grid (`BuildRoomAnchors`), so walls are **2 cells** between room columns and **1–2** between room rows, not 6 − 5 = 1. Busyness also moves the width (`MazeDensityModulation`): below ≈ 0.12 it is 6 (5 × 2 rooms, a ~6-cell band between the rows; this is Phase One Platform Zero), above ≈ 0.63 it is 4 (3–4-cell walls). The Remix sits at 0.15. |
| `straightness01` | 0.8 | The DFS carver usually keeps its heading, which gives long straight boulevards. |
| `braid01` | 0.3 | Each dead-end room has a 30% chance of being knocked through to a neighbour, creating a loop. |
| `plazaChance01` | 0 | No oversized chambers. |
| `porousBorder.exitCount` | 2 | Openings in the top, left and right border walls. Nothing uses them in a motif maze (MAZE_VAULT_AUDIT B8). |
| `minGenericFillRatio01` | 0.1 | The filler floor (§3). |

**Room lattice.**
- The play grid is **40 × 18** cells at 16:9: DrumTrackConfig sets 40 reference columns, and the usable height is 1080 − 160 − 52 = 868 px at 48 px per cell. Columns scale with the screen aspect (`scaleColumnsWithAspect`): about 53 at 21:9, 71 at 32:9 and 36 at 16:10, clamped to `DrumTrackConfig.minColumns`/`maxColumns` (36 / 80); anything narrower than the minimum letterboxes and anything wider than the maximum pillarboxes (`SessionAspectLock`). Room counts and the solution numbers below are for 16:9.
- Tunnels lays rooms on a ⌊40/6⌋ × ⌊18/6⌋ = **6 × 3 = 18-room** lattice.
- The carver builds a spanning tree (17 passages), then braids it.

Simulated over 300 seeds with the real algorithm (est.):
- about **3.0 dead ends**
- about **0.85 extra loops** (0 loops 38%, 1 loop 42%, 2+ loops 20%)
- about **1.8 routes** between an average pair of rooms

```
............##..........................
............##..........................
............##..........................
............##..........................
............##..........................
.....##.....##.....################.....
.....##.....##.....################.....
.....##.....##...................##.....
.....##.....##...................##.....
.....##.....##...................##.....
.....##.....##...................##.....
.....##.....##...................##.....
.....##.....#######################.....
........................................
........................................
........................................
........................................
........................................
```
*(One seed from a port of the generator, 2026-12-08: pattern walls only; the porous border, Star pocket, ship holes and vault are not drawn. About 85% of the grid is open on average.)*

**Why it matters.**
- **Thin walls make the maze advisory, not absolute.** A 1–2-cell wall separates every pair of neighbouring rooms, and there are 27 − 17 = **10 unused neighbour pairs** in a typical layout. Each is one short boost away from being a shortcut.
- The cost of that shortcut is set by **whose dust the wall is** (§4). A Rhythm wall (0.10) is almost free. A Bass wall (0.78) takes about 4 × as long to cut as a Rhythm wall, and its hull drag burns fuel about 3 × faster. The real maze is therefore the pattern **weighted by role resistance**.
- **Stale field:** `dustTiming.regrowDelay: 4` is still serialized in this asset, but the code no longer has the field. Regrowth is a constant 3 s (§4).

---

## 3. Layer 2: Territories (who owns which wall)

After the walls are laid, `BuildMazeRoleImprintsRoutine` paints every wall cell with a role or with filler. Every motif uses BudgetedConnected (ROLE_SHAPE_AUDIT.md §7); it has been the only strategy since 2026-12-07.

### How BudgetedConnected works

1. **Budget: how many cells each role gets.** Cells are **never** mapped from note counts (unless the role uses exact-count mode, below). Instead:
   - *average notes per bin* = the mean of `persistentTemplate.Count` over the role's `maxLoopMultiplier` bins. The role profile's `configSelectionMode` decides which config fills each bin. For example, configs of 1, 4 and 2 notes under **ByBin** give bins 1, 4, 2, 1, so the average is 2.0. **RandomPerBin** draws per bin. **ByVoice** gives each voice one config.
   - *weight* = clamp01(average ÷ motif mean ÷ 2). Anything at 2× the motif mean or more saturates at 1.
   - *share* = lerp(`densityShareFloor01` = 0.35, 1, weight). The role gets *share ÷ Σ shares* of all wall cells.
2. **Harvest floor (2026-12-01).** Every voice gets at least ⌈largest bin's notes × `harvestCellsPerNote`⌉ cells (`CosmicDustGeneratorConfig`, default 3). Shortfalls are taken proportionally from voices above their floor. If the floors alone exceed the maze, they are scaled down and a warning is logged.
3. **Seeds.** Each role's geography feature places its seeds:
   - **Tunnels:** the first-listed role gets **Ridge**, 2 seeds at opposite ends of the long axis.
   - **Every other role** gets a feature from its weight: ≥ 0.66 → Continent, ≤ 0.33 → Island, anything between → Archipelago. Continent and Island grow identically (one seed); only the budget differs. An authored Glade is grown as Continent.
4. **Growth.** Each role grows outward through wall cells only, so a territory follows the walls instead of jumping corridors.
   - **The role with the largest budget grows its whole territory first (2026-12-01, `growLargestBudgetFirst`).** Before this, Lead in Platform Zero was boxed in by the smaller roles and split into 8 fragments (largest piece 27%, `reseeds=6`).
   - The other roles then take turns by fill ratio.
   - A walled-in role restarts beside its own region and logs `reseeds=`.
5. **Filler.** Effective ratio = max(motif `genericFillRatio01`, pattern `minGenericFillRatio01`).
   - With `OutsideCores`, filler is taken from the role territories *after* growth, weighted toward the seams between them, and never below a role's harvest floor.
   - Filler uses its own grey and has carve resistance 0.
   - It is **permanent once cleared**: it never regrows.
   - It is never fed to a Star.

**Platform Zero (filler 0, so the 10% floor applies).**
- Shares: Bass ≈ 22%, Harmony ≈ 22%, Rhythm ≈ 19%, Lead ≈ 37%. Lead's 16-note bin saturates its weight; the others sit near the 0.35 floor.
- A 12-01 run, before the growth-order change, had **162** wall cells.

| Role | Budget | Cells after filler | Largest bin | Floor (×3) | Wall after that harvest ≈ |
|---|---|---|---|---|---|
| Bass | 35 | 30 | 3 | 9 | 27 |
| Harmony | 35 | 30 | 3 | 9 | 27 |
| Rhythm | 31 | 30 | 2 | 6 | 28 |
| Lead | 61 | 56 | 16 | 48 | 40 |

- Lead has the most dust but the **least per note**: about 3.5 cells per note it must harvest, against 10–15 for the others.
- To give Lead more, raise `harvestCellsPerNote` (5 → Lead floor 80) or lower `densityShareFloor01`.

**Design reading.**
- **The biggest territory belongs to the role with the most notes, not the first-listed role.** The `MotifProfile.cs:261` comment ("first role … largest Voronoi territory") is wrong; see §11.
- **A harvest needs flowers, not a cleared territory.** One bloomed cell per note in the bin (§5). So the wall that rises (§6) is roughly **territory − notes harvested − cells carved after the Star charged − doorways**. A heavy harvest punches holes in its own wall: Lead's 16-note bin leaves 16+ holes, while Harmony walls almost its whole territory. Bigger territories make bigger obstacles.
- In Platform Zero, Lead puts its 16-zap harvest in the largest field of soft (0.25) dust. That field is easy to feed but slow to fill, and walling it reshapes most of the map.
- The Bass Ridge splits the hardest dust across the two far ends. Feeding the Bass Star means a long boulevard run to one side.

**Checking it.**
- `logTerritoryComparison` (default on) prints `[MAZE:TERRITORY] ACTIVE=…` (the maze you play) and a `harvest supply` block.
- `harvest supply` lists `cells`, `maxBinNotes`, `floor` and `wallAfterHarvest≈` per role, with a WARN when a role falls short.

**Overrides.**
- Add `roleGeoConfigs` entries to pin a feature per role.
- **Exact-count mode** (`useExactNoteCount`, `notesToCellsMultiplier`, `minCellCount`), as Switchyard uses, sizes territories as round(average notes × multiplier), with `minCellCount` as the floor. Unclaimed cells become filler.

### Former legacy path (removed 2026-12-07)
`LegacyVoronoi` gave every wall cell to the nearest seed, which produced fragmented territories (in the 12-01 run, Lead got only 11 cells and Rhythm 6). The Tutorial motif was the last one using it. It was removed in COMPLEXITY_AUDIT.md T2-10.

---

## 4. Layer 3: Carving (paying to move)

- **Only boosting carves.** The plow is a forward rectangle that chips each cell `plowChipAmount` per tick. Boosted hull contact chips at the same rate. When not boosting, the ship only bumps and plucks a chord.
- **Each chip** adds `chip × (1 − resistance)` to a cell. Every cell has **1 HP**, so time to break a cell ∝ 1/(1 − resistance):

| Role | Resistance | Relative time to carve |
|---|---|---|
| Filler | 0.00 | 1.0× |
| Rhythm | 0.10 | 1.1× |
| Lead | 0.25 | 1.3× |
| Harmony | 0.475 | 1.9× |
| Bass | 0.78 | **4.5×** |

- **Carve pressure (2026-12-07; compiled, not playtested).** How hard a cell is *for this ship* is one number:

  ```
  pressure = hardness × (1 − ship bypass) / plowChipAmount^0.75     (hardness = carve resistance)
  ```

  | Ship (chip / bypass) | Rhythm .1 | Lead .25 | Harmony .475 | Groove .7 | Bass .78 |
  |---|---|---|---|---|---|
  | Tumble, Squiggle, Sandwave (1 / 0) | .10 | .25 | .48 | .70 | .78 |
  | Zip, Swoop (2 / 0) | .06 | .15 | .28 | .42 | .46 |
  | Howler, Cruz (3 / 0) | .04 | .11 | .21 | .31 | .34 |
  | Chonky (2 / .8) | .01 | .03 | .06 | .08 | .09 |

  Pressure is felt three ways:
  1. **Pushback.** Boosting through dust caps speed at `max × (1 − 0.6 × pressure)`: Tumble in Bass runs at about half speed, Chonky barely slows. Entering harder dust adds a one-time **bite** (velocity × (1 − 0.3 × pressure)).
  2. **Fuel per broken cell.** `carveFuelBasePerCell (0.75) + carveFuelPerCell (1.0) × pressure`, charged once when the cell breaks (not per chip). The base is the **carve fee**: 0.25 from 2026-12-12 (ENERGY_AUDIT.md §9b), raised to **0.75** on `DefaultVehicleConfig` on 2026-12-13 after the Ascending playtest (§12.2). Even filler costs fuel, and a wide plow pays the fee on every cell it breaks.
  3. **Hull drain.** Each dust cell touching the hull drains `energyDrainPerSecond × lerp(1, 0.1, drainResistance) × lerp(1, 5, pressure)` per second.

  Knobs: `DefaultVehicleConfig` → **Carve Pressure** (`chipPressureExponent`, `carvePushbackMax`, `carveBiteSpeedLoss`, `carveBiteThreshold`) and role energy (`carveFuelPerCell`). With pushback and bite at 0, movement is as before. Calibrate with `logEnergyBreakdown` (`[ENERGY]`, once per second while boosting). Details: `ENERGY_AUDIT.md` §8.
- **Fuel.** Boosting burns the ship's `burnRate` fuel per second (12.5–40; per second since 2026-12-04). **Role energy (12-04): harder dust is richer.**
  - Breaking a never-carved role cell refunds **fresh-dust yield** `lerp(0.1, 0.6, hardness)`, once per cell. Regrown bud and flower cells and filler pay nothing, so there is no carve-regrow farming. Untouched territory is a resource.
  - **Caught notes pay a fuel budget (2026-12-12).** For each burst, the ship that hit the discovery node is the reference: each note pays clamp(that ship's estimated cost per note × `MotifProfile.energyTightness`, 2, 25). The cost per note is cruise time + access carving (more live dust → more) + the note's own trap route, all priced for that ship (`MotifFuelBudget.cs`; ENERGY_AUDIT.md §9). Tightness 1.0 breaks even, 0.7 is tight and 1.5 is generous. **Recalibrated 2026-12-13** from the Ascending logs (ENERGY_AUDIT.md §9a): the access term is 0.08 carve cells per live dust cell per note (was 0.25, which priced about 10 fuel per note against 3–4 really carved), and chase time scales with the ship's speed (0.2 s × 14 ÷ `arcadeMaxSpeed`: Swoop at 8 gets 0.35 s per note, Zip at 18 gets 0.16 s), so slow ships are paid for their slower chases. The trap term still overpays heavy diggers. Before 12-12 a note paid a flat `lerp(5, 16, hardness)` by role, which made motifs too easy; `fuelBudgetEnabled` off restores that. Failed-release refunds are 25% of the note's fuel.
  - **Gravity voids** refuel a ship lingering near one at **20 fuel/s** (`voidEnergyRecoveryPerSecond`, raised from 5 on 2026-12-13), logged as `[ENERGY] <ship> void +N over Ts`. The exit wisp also refuels (§8).
  - **Tank Refills (Options → Modifiers, 2026-12-14; not playtested).** A player-side assist, off by default and co-op only: running dry spends a refill (a full tank) instead of ending the run; Infinite never drains. It changes the fail state, not the puzzle, so tune every motif with it **Off** (ENERGY_AUDIT.md §10).
  - Net: a ship that carves expensively is paid more per note, so the budget evens ships out on average, but not within a burst: over-carving, detours and deep traps still come out of the tank. Per-motif budgets per ship: the "Fuel budget" table in `ENERGY_AUDIT_TABLES.md`; **Tools/Astral Planes/Report Motif Energy Budget**.
- **Hardness grain (2026-12-01).** Carve resistance is shown on its own axis, the grain of each cell's dense **core** layer: hard dust (Bass) is packed and fine, soft dust (Rhythm, filler) is loose and see-through. Colour and brightness are untouched, because they mean star readiness. It shows on uncarved territory too, since resistance resolves from the hidden role. When not boosting, the ship's scouting preview briefly packs the grain of the cells ahead, harder cells more (it used to brighten them, which read as "ripe"). Knobs: `CosmicDustGeneratorConfig` → Core / Haze (`hardnessGrainEnabled`, `coreSoftEmissionMul`, `coreHardEmissionMul`, `coreHardSizeMul`). Code: `CosmicDust.CoreHaze.cs`, `CosmicDust.ResistancePreview.cs`.
- **Reveal.** A carved cell drops its latent tint and shows its true role colour. Carving is also how you **scout**: territories are only hinted at until you cut into them.
- **Regrow.** Cleared role cells come back after a **constant 3 s**, carrying a **flower bud**.
  - Only plow and bomb-blast clears bloom. Every other clear regrows without one, including a note's spawn-flight carve and a failed attempt's regrowth (§6).
  - **Seed (2026-12-01):** while a blooming cell waits to regrow, it shows a small dim diamond in its role's latent colour that grows over the delay; the two-diamond flower replaces it on regrow. Seeds vanish if the regrow is cancelled, suspended (role harvested) or walled. Code: `DustSeedField.cs`, `CosmicDustGenerator.Seeds.cs`; toggle `carveSeedsEnabled` on the generator.
  - Filler never regrows.
  - **Only what Stars need regrows (2026-12-12).** Once a role's bloomed and incoming flowers cover its live Stars' remaining zaps + 2, further carves of that role **stay open for the rest of the motif** and show no seed (`KeepCarveOpenAsSurplus`, DUST_LIFECYCLE_AUDIT.md §0d). With no live Star for the role, cells regrow as before. Over-carving therefore reshapes the maze for good, on top of its fuel cost.
  - The per-role `regrowthDelay` values (Bass 8, Harmony 2, Rhythm 4, Lead 1) are **stale data**. No code reads them.

**Design reading.** Carving is the "spend" verb, and it does three jobs: cutting a path, making food for Stars, and digging out trapped notes (§6b). A carve through a Rhythm wall opens a shortcut *and* plants Rhythm buds. A carve through filler opens a shortcut that stays open forever, but plants nothing. Ship choice now changes the map: to a Tumble a Bass wall is slow, expensive mud; to a Chonky it is almost a corridor.

---

## 5. Layer 4: Stars (who you are feeding)

- **One Star per active role**, so Platform Zero has 4 on screen. A role is skipped while it is walled, mid-sequence, or out of budget.
- **Personality is per motif (2026-12-09).** `MotifProfile.starPersonalities` is a weighted list of 8 personalities (Curious, Teaser, Skittish, Beat Dancer, …; [stars.md](../systems/stars.md)). The worked example uses **Teaser**, which keeps a distance from the nearest ship and retreats along corridors when you close in, a little less each time. **Platform Zero and every Phase One motif use Curious**, which swims to the nearest ship and hovers there, so the Star comes to the player (§12). Building uses **Beat Dancer**, which hops on the beat and doesn't seek ships.
- **A stray touch can cost a harvest (2026-12-16).** Any ship contact with a charged Star ejects its node. Catch it and one harvest is spent, on a role you may not have wanted. Ignore it and no harvest is spent, but that role's flowers wilt and no other Star can eject until the node expires. Roles that need 3 flowers or fewer are **hair-trigger**: their Stars charge almost by accident.
- **Navigation.** Tunnels with nav mode Auto resolves to **CorridorFollow**: a BFS through open cells, looking 2 cells ahead. The Star travels the boulevards and does not cut walls.
- **Keep-clear pocket.** While its tendrils are active, the Star claims a disk of radius **3** around itself: cells there can't regrow. It does **not** remove standing dust (`forceRemoveExisting: false`). In 5-wide corridors the disk spans the corridor and its walls, so holes a player cuts next to a hunting Star stay open.
- **Feeding rule.** A Star eats only **bloomed cells of its own role**. Its required zap count is the number of notes in its role's **next bin** (`PhaseStar.ZapState.cs:276-300`). Tendrils (buds) show how many it still needs.
- **The budget.** `nodesPerStar` = 6 successful harvests, shared by all roles. Expired, escaped, empty and SuperNode outcomes **refund** their slot. Only one ejection can be in flight at a time.

**Design reading.** Each Star is a **demand** sitting at a location. The player's carving produces **supply** at other locations. Bloomed buds are only useful near the Star that wants them, so good play carves *the right role's walls near the right Star*.

---

## 6. Layer 5: Capture and its consequences

- **Discovery node.** A fed Star ejects a node, which lives for the motif's `captureWindow` tier.
  - The tier guarantees a minimum life (Onboarding 14 s, Gentle 10, Standard 7, Challenging 5, Mastery 3.5). The node then expires on the next loop boundary, and a hit restarts the window (DIFFICULTY_SCALE §3.4a).
  - The Remix is **Mastery**, about 3.5–4.1 s, a tight window.
  - An expired node refunds its budget slot.
- **Nodes repaint dust.** A node doesn't carve, but every dust cell it pushes into takes on the node's role (`DiscoveryTrackNodeDustInteractor`). A chase through another role's walls slowly moves territory, star food and the next wall.
- **Catching it is role-shaped (2026-12-07, `DISCOVERY_NODE_BEHAVIOR.md`).** The chase mirrors the energy trade:
  - **Bass** (hardest dust) is easy to reach but takes work. It holds its own territory, so you meet it inside expensive Bass dust, and it takes 2–5 hits depending on the ship.
  - **Lead** (soft dust) is hard to reach but easy to finish. It dodges a ship that closes in, then can't dodge again for 1.2 s. One full-speed hit captures it, and a hit barely knocks it away.
  - Harmony orbits, Groove and Rhythm burst and pause on the beat.
  - The maze scales the chase too (`MazePatternConfig.discoveryNavigation`). Open rooms rein in evasion, lanes shorten the getaway, tunnels turn snappier.
  - In a multi-role motif, a node sitting in another role's dust is a fuel decision: carve through Bass to reach a cheap Lead node, or go around.
- **Regrowth hold.** Once a Star's zaps are met, its role's regrowth is held. If the node is **captured**, the role stays **suspended**: cleared cells of that role do not regrow while it is suspended. Holes you cut stay open until the ring lands.
- **Failed attempt (2026-12-01).** A failed attempt is a node that escapes or expires, a lost charge, a Star destroyed first, or a capture whose notes all end without filling the ring (discarded or lost). After a failed attempt (`CosmicDustGenerator.RoleRegrowth.cs`):
  - **Every standing flower of that role wilts** (`WiltRoleFlowers`), so leftover buds can't refill the next Star.
  - Cells mid-regrow finish without a bud.
  - Every empty cell of the territory regrows **without a bud** and no carve seed. It is plenty of fresh dust, but none of it is star food.
  - The budget slot is refunded, but **the zaps are lost**: the next attempt starts from fresh carving.
  - Before this pass, a captured-but-unfilled harvest left its role suspended forever. Three roles stuck that way stalled the motif.
- **Notes and dust (2026-12-01, updated 12-07).**
  - **Where a note lands is musical**: step → column, pitch within the riff's range → row. Dust is ignored; only Cosmic Blocks, the vault, other notes, ships and Stars displace it. A trap tier may nudge it a few cells (§6b). Landing cells are unique across every track and burst (12-06 fix: two notes could share a cell). A note never lands where no ship can reach it: landing reach treats the grid edge as a wall, so a strip between the vault and the edge that is thinner than a ship is refused (2026-12-13, seen in the Remix with a 1-cell gap; `SpawnCellResolver`, `DustReachability` `edgesAreWalls`).
  - An ordinary note carves only along its **spawn flight** (source `CollectableArrival`, gray regrow), landing cell included, and then **holds its landing cell open** (`IsRegrowBlocked`) while the tunnel behind it regrows after 3 s. A note that landed in dust is left in a one-cell pocket. A flight never carves a cell that already holds a landed note.
  - A **sealed trap note** carves nothing: it flies over the dust and lands inside it (§6b).
  - It no longer clears a plus-shape when it lands, or while it moves; dust simply deflects it.
  - **Speed follows tempo** (11-29): base speed × clamp(bpm / 120, 0.5, 1.75) × role `collectableSpeed` × ±25% by MIDI velocity. Pulses (Bass slam, Lead pulse …) already follow tempo through the note's duration.
  - The one exception is a note **no ship can reach**, walled off by Cosmic Blocks or uncarveable dust. It breaks itself out along the cheapest ship-wide route: blocks on the route turn into passage, uncarveable (`Solid`) cells are carved, and ordinary dust is left for ships to plow. The vault shell is never broken. The check runs every `CollectableTuning.dustCollision.escapeCheckSeconds` (0.5 s): `Collectable.Movement.cs` `TickEscapeCheck` → `CosmicDustGenerator.OpenNoteEscape`.
- **Groove style: how caught notes enter the loop** (chosen per player at ship select and in Options; `NotePlacementMethod`, `Vehicle.NoteRelease.cs`, `Collectable.Collection.cs`):
  - **Cozy Co-Pilot (Auto, the default).** A caught note deposits by itself at its quantized moment. The ship is free to keep flying, and a note is lost only if the ship dies while carrying it.
  - **Groove Commander (Manual).** A caught note joins the ship's carry queue (up to `manualReleaseQueueCapacity` = 9; a full ship bounces further notes off). The player releases each note with the release button while its window is open. The cue shows the state: an outline means wait, a pulsing disc means release now (`DefaultVehicleConfig`: arm 1 step / at least 0.5 s ahead, 1 step grace).
  - **A miss is a bomb.** A release outside the window, or ship death with notes queued, **sacrifices** the note. It refunds 25% of its fuel and becomes a **time bomb** (`Collectable.Bomb.cs`). The blast clears a disc of radius 2 world units × the role's `bombBlastRadiusMul`: about **13 cells for Upright Bass** (×3), 9 for Soul Oohs (×2) and 4 for Electric Guitar (×1) at 0.45 units per cell. Blast clears **bloom** like plow clears, and part of the disc stays clear for good (`bombPermanentClearRatio01`: Bass 0.40, Soul 0.33, Guitar 0). The blast also drains and shoves ships nearby.
  - **Puzzle reading.** Auto keeps the puzzle to routing and fuel. Manual adds a timing task while flying. It also gives the player a costly carve: a botched Bass release opens a room-sized hole and plants Bass food. If none of a burst's notes make it into the loop, the harvest is a **failed attempt** (below), so the role's flowers wilt.
- **Bins and rings.** Each successful harvest fills one bin, which lands on the record as one ring. The cap is `maxLoopMultiplier` = **4** bins per role.
- **Every ring → the wall moves** (`CosmicBlockField.cs`). When a ring lands, the **previous** role's Cosmic Blocks revert and every solid cell of the **just-harvested** role becomes a block. So each harvest walls the role you just fed, and you can't feed that role again until another role's harvest moves the wall.
  - The walled role has no Star: the ejecting Star is destroyed at ejection and isn't respawned while its role is walled (`StarPool.Spawning.cs`). It swims back in when the wall reverts.
  - Exceptions: no wall rises if no **other** role can still make progress (it would deadlock the motif), and re-walling the same role leaves the existing wall standing.
  - Doorways (cells that keep every ship, note and Star reachable) stay as grey **passage**: carvable, never star food.
  - In Boulevards, where walls are only 1–2 cells thick, a wall turns that role's shortcuts back into **hard walls**. Walling Harmony's Island is local. Walling Lead's Continent reshapes most of the map.
- **Next-wall preview (2026-12-01).** From the moment a burst spawns, the burst's role's dust swells part-way toward block form, growing as its notes resolve (`CosmicBlockField` → `CosmicDustGenerator.SetPreBlockPreview`). The standing wall shimmers at the same time. When the ring lands, the blocks finish the swell rather than pop in. The preview is suppressed when the outcome is uncertain (SuperNode shards: several bursts live) or no wall will rise. **Previewed cells are still carvable**, so cutting a path through the coming wall before it lands is a readable strategy. Knobs on `CosmicBlockField`: `preBlockEnabled`, `preBlockMaxShare01`, `preBlockFloor01`.
- **Lead's alternation.** `GetConfigForRoleAtBin` hands Lead bin 0 → lead-bounce (16 notes) and bin 1 → lead-bounce-alt (1 note). The first Lead harvest is the most expensive action in the motif; the second is the cheapest.
- **SuperNode.**
  - **Trigger:** a Star's target track has completed all 4 of its bins this motif (`InstrumentTrack.IsFullyExpanded`), and `alternateChordProgressionProfile` is set.
  - **Reachable only at `nodesPerStar` ≥ 9:** 7 harvests to fill the role around its own wall, plus one from another role to bring its Star back. The Remix (6) never gets there. See §9E and [STRATEGY_AUDIT §2](../audits/STRATEGY_AUDIT.md).
  - **Effect:** the Star ejects a SuperNode instead, whose shards fan out to other roles that aren't full yet.
  - **Payoff:** catching every shard ends the motif early. After a partial catch the filled rings stay and play continues (2026-12-16). Once every track is full, harmony switches to i-iv-V-i.

---

## 6b. Layer 5b: Trapped notes (digging out what you released)

*Added 2026-12-07. Full history, calibration and telemetry: `TRAPPED_NOTES_AUDIT.md` §8; per-motif numbers: `TRAP_DIFFICULTY_TABLES.md`; scale: `DIFFICULTY_SCALE.md` §3.5. Sealing, enclosure and the visual tells are compiled; only partly playtested.*

Almost everything in a motif pays the ship energy back. The one thing that costs it is **carving**, and the carving a player can't route around is digging out a note that landed inside dust. Trap difficulty turns that into a per-motif dial **without changing the music**.

### Extraction cost
`ExtractionCostField` measures, for every cell, the cheapest carve route from the main open area (the largest open region plus the Star's) to a ship touching that cell. The ship is an N × N footprint (N = ⌈hull diameter / cell⌉ = 2), and each dust cell on the route costs its hardness relative to filler, so a Bass cell costs several filler cells. Two readings:
- **Settled** (`SampleSettled`): what an ordinary note costs once it has landed. Its landing cell is held open, so a ship only has to reach a neighbour; a note one cell deep beside a corridor is free.
- **Landing** (`SampleLanding`): a **sealed** note in dust costs the full route into its own cell.

### Three placement modes (`MotifProfile.TrapMode`)

| Mode | Set by | What happens |
|---|---|---|
| **Natural** | neither field set | Notes land on their musical cell; the maze decides how many are trapped. Not sealed. |
| **Manual** | `trappedNoteShare01` ≥ 0 | That share of each burst is nudged into dust (0 = nudge every buried note out, 1 = bury all). "Want" notes are sealed. |
| **Guided** | `trapDifficultyTier` 1–5 | Each note is nudged toward the cost that keeps the whole motif run on the tier's target. Every guided note in dust is sealed. Overrides the share. |

Nudges stay within `trapNudgeRadiusCells` (3) of the musical cell. If nothing nearby fits, the note stays put and logs as a fallback.

### Tiers (`Resources/Config/Dust & Maze/Gameplay/TrapDifficultyTable`)

| Tier | Name | Target cost / note | Max single note |
|---|---|---|---|
| 1 | Drift | 0.5 | 5 |
| 2 | Current | 2 | 10 |
| 3 | Undertow | 4.5 | 20 |
| 4 | Riptide | 9 | 35 |
| 5 | Maelstrom | 16 | 60 |

- **Guided placement** (`TrapTargetPlacer`) scores each candidate cell `|cost − wanted| + 0.35 × distance / radius`. *Wanted* comes from the motif-wide `TrapBudgetLedger`: target × (notes + 1) − cost so far, clamped to [0, max single]. The ledger is shared by every track and reset when the maze is generated, so a shortfall rolls forward and an expensive early note makes later notes cheaper (error diffusion on cost).
- **Reach depends on the maze.** Guided placement moves a motif about ±2 tiers from Natural. Phase One's Tunnels reach T1–T4; Phase One Platform Zero can't go below about T3 by severity, because its Bass ridge is hard; New World mazes reach only T4–T5. Run **Tools/Astral Planes/Report Motif Trap Difficulty** before choosing a tier.
- **Tiers set today** (Phase Library order): Platform Zero 1, Ascending **3** (raised from 1 on 2026-12-13 and kept: the runs at tier 3 were accepted as Standard; §12.2), Arrival 2, Space 2, Adventure Awaits 3, A New Discovery **3** (lowered from 4 on 2026-12-16: 4 drained the ship in playtest, and the motif grew from 3 to 5 harvests; not yet replayed). No other motif sets a tier yet. How the ramp feels per ship and play style: §12.

### Sealed traps: what the player sees and does
An intentional trap is **sealed**: the note lands in its cell's dust and stays there until dug out.
1. **No tunnel.** The flight carves nothing; the note flies over the dust and lands at the cell's dead centre (no landing jitter).
2. **Held.** The note is Kinematic and doesn't move. Its **pickup is off**, so a ship brushing the wall can't grab it through one cell of dust.
3. **Boxed in.** A note is sealed only if at least `minEnclosedSides` (3) of its cell's 4 sides are dust, wall or grid edge. Open sides are **padded** with filler dust, up to `targetEnclosedSides` (4), costliest side first. Pads go only on cells the maze never filled, never on another trap's way in, and are a permanent clear once carved. A cell that can't be enclosed lands as an ordinary note. Padding the last side shut is booked as one extra filler carve.
4. **Reads as trapped.** The sealed cell shows a packed **crust** in the note's role colour (`CollectableTuning.trapShell`). The 8 cells around it draw their particles pushed away by 0.3 cell, opening a **bubble** so the note doesn't look like it sits on a neighbour (visual only; colliders stay). The ring and the crust show their role colour at **full brightness**, with no bud or flower. The note itself stays readable against that same-colour crust because the note is a solid role-colour circle with a dark **ink outline**, trailing ink-rimmed motes of which about a third are a lighter **contrast tone** (`CollectableTuning.noteContrast`, 12-07; replaced the black square and soft glow).
5. **Released.** When the cell is carved open, by a ship or the escape guarantee (§6), the note turns Dynamic and pickup comes back. A ship that just dug it out is still overlapping it, so the catch is immediate.

**The one legibility exception.** Elsewhere bright dust means ripe star food. Trap dust is bright too, but has no flower: it is display only (role, bloom, star food and drain are unchanged). Cosmic Blocks and doorway cells keep their own look.

### Design reading
- A trap tier is an **execution** lever, like bpm or node expiry: it changes the fuel and time a harvest costs, not the number of solutions (§9).
- Trap cost multiplies through hardness. Bass makes up 38–66% of Phase One's trap cost (12-07 tables), and ultrawide grids are 20–60% costlier per note. Carve pressure (§4) means the same trap costs a Tumble several times what it costs a Chonky.
- Heavy harvests bury more: Lead's 16-note bin can drop many sealed notes at once, so a high tier on a Lead-heavy motif concentrates the dig into one harvest.
- A failed release turns a dug-out note into a bomb (ECOSYSTEM Flow F), so deep traps also raise the stakes of catching it.

### Checking it
- `[TRAP]` per burst (and per note when verbose): mode, tier, wanted vs. achieved cost, `sealedIn=`, `padPlanned=`, `encloseFailed=`.
- `[TRAP:SEAL]`: sealed / lost at landing / released (reason, seconds) / padded / open sides with the reason a side stayed open. Always on.
- `[TRAP:SETTLE]`, `[TRAP:CATCH]` (energy spent by source, `throughDust=`, expect 0), `[TRAP:RUN]` once per motif run.

### Open questions
- The tier bands were calibrated before sealing. Rerun the report and recheck Phase One's tiers.
- Can a ship touch a natural note in a one-cell pocket without carving? Compare `caughtTrappedNoCarve` with `caughtTrapped` in `[TRAP:RUN]`.

---

## 7. Layer 6: Drums as feedback

- **Carve energy.** Each carve adds weight **1.0 for Bass** and **0.5 for every other role**. The weights feed a leaky accumulator.
- **Axes.** That energy drives **pressure**. **Depth** comes from the leader loop multiplier and **breadth** from the share of filled bins, both scaled by intensity.
- **Clip choice.** `ResolveNearestIntensityClip` picks the nearest tag.
- **Platform Zero's ladder.** All 6 tags sit on the diagonal (d = b = p), so the motif behaves as **one intensity ladder** rather than three axes. Nothing moves until the first carry.

**Design reading.**
- The drums are the motif's in-world progress tell.
- Cutting Bass walls is expensive, but it is the fastest way to "turn the music up".
- Off-diagonal tags would let different play styles (heavy carving vs. many bins) sound different.

---

## 8. Layer 7: Vault and exit

- **Shape.** Tunnels with vault shape Auto gives **RoomCell**: a square chamber `|dx|,|dy| ≤ recordDockRadiusCells` (2), so **5 × 5**, which is exactly one Boulevards room.
- **Shell.** It is ⌈6/4⌉ = **2 cells** thick, giving a footprint of about 9 × 9 (est.). The shell matches the 2-cell walls between room columns and is wider than the 1-cell walls between some room rows, so it can **eat a cell into the corridor** on those sides.
- **Placement.** The vault is planned before the maze grows. On Tunnels, PatternAnchor scores spots by how open the chamber is (a room) and how much of the shell lands on the pattern's walls, equally weighted, then picks at random among the best. Distance from the Star only counts on RingChokepoints. **Edge strips (2026-12-13):** a spot whose shell would leave an open strip of 1 to (ship footprint) cells against a visible edge is refused, since no ship fits there; touching the edge is fine. If no spot meets the rule it is dropped, and note landing still refuses unreachable cells (`RecordVaultPlanner` `MinEdgeGap`, `LeavesThinEdgeStrip`).
- **Seal.** Shell cells are `Solid`: no clear path can touch them. The hatch opens only for a ship already inside.
- **Release.** When the budget is spent:
  1. walls are released;
  2. regrowth hard-stops;
  3. the final ring lands;
  4. the shell retints and explodes, opening the room onto the boulevards.
- **Exit.** After the record is collected, the bridge builds an interstitial Tunnels maze with one exit per arm (Left/Right = motifs in this phase, Up/Down = phases; see [path-choice.md](../systems/path-choice.md)). A single **wisp** spawns where the record vanished and leads to the next unexplored motif (Right first), or to the next phase once the phase is done. It plays that option's bridge sample, and touching it refuels every living ship.

---

## 9. Solutions: how many ways to solve it

A "solution" is a run that spends the budget. Failed harvests refund their slot, so they don't count as solutions, but they are **not free**: the role's flowers wilt and its territory regrows budless (§6), so the zaps must be paid again. The estimate below is a stack of four layers. Each layer multiplies the one above it, and only the first two are strategic choices.

### A. Strategic: which role, in what order

N = `nodesPerStar` harvests across R active roles, each role capped at c = `maxLoopMultiplier` = 4 bins per voice. Only one ejection is in flight at a time, so harvests form an **ordered sequence**. The moving wall (§6) forbids harvesting the same role twice running, unless no other role has an empty bin.

```
W(N, R) = R · (R − 1)^(N − 1)        for N ≤ 8 and R ≥ 2
```

Any role can come first, and every later harvest picks from the other R − 1. Up to N = 8 no role can reach a fifth harvest, so the bin cap never matters. From N = 9 it does, and the count needs enumerating: run **Tools/Astral Planes/Report Motif Strategy**.

| Roles | N = 3 | 4 | 5 | 6 | 8 |
|---|---|---|---|---|---|
| 2 | 2 | 2 | 2 | 2 | 2 |
| 3 | 12 | 24 | 48 | 96 | 384 |
| 4 | 36 | 108 | 324 | 972 | 8,748 |
| 5 | 80 | 320 | 1,280 | 5,120 | 81,920 |

For Platform Zero (N = 6, R = 4):
- W = 4 × 3⁵ = **972 legal orders**.
- They fall into **44 allocations** (how many harvests each role gets). No role can take more than 3 of the 6.

Every motif's count is in [STRATEGY_TABLES.md](../audits/STRATEGY_TABLES.md).

### B. Work: what each sequence costs to feed

Feeding cost = Σ (notes in that role's next bin). With the per-bin note counts Bass 3, Harmony 3, Rhythm 2 and Lead 16 / 1 / 16 / 1, here is how the 972 legal orders break down (computed):

| Lead harvests | Zaps to feed | Share of orders | Cheapest / priciest |
|---|---|---|---|
| 0 | **15–18** | 10% | 15 = 3× Rhythm + three of Bass/Harmony |
| 1–2 | **26–31** | 81% | 26 = 2× Lead + 3× Rhythm + one of Bass/Harmony |
| 3 | **39–42** | 9% | 42 = 3× Lead + three of Bass/Harmony |

Zaps ignore hardness. To compare roles, use **work** = flowers ÷ (1 − carve resistance), which counts a Bass flower as about four Rhythm flowers. By that measure the Remix runs from 24 to 85, and all four roles are live (§9E).

The solution space splits into **three bands**, and Lead's 16-note opener is the dividing line. Notes on the bands:
- **Second Lead harvest.** It costs 1, so once a player has paid the toll, a second Lead harvest is the best value in the motif.
- **Cheap band trade-off.** Skipping Lead means alternating the three light roles for the whole motif. It saves zaps, but the largest territory (Lead's 37%) never gets walled, so the map changes least.

### C. Navigation: routes between the places you must reach

Rooms = ⌊W_grid/step⌋ × ⌊H_grid/step⌋, so Boulevards gives 6 × 3 = 18 rooms. Over the 6 × 3 room graph (computed):

| Case | Loops (k) | Routes per room pair |
|---|---|---|
| Classic DFS (no braid) | 0 | exactly **1** |
| **Boulevards** (straight .8, braid .3) | about 0.85 | about **1.8** |
| Long Hallways–style (.95 / .1) | about 0.3 | about 1.25 |
| Braided Loops–style (.2 / .8) | about 2.8 | about 5.0 |
| Every wall carved open (complete 6 × 3 grid) | 10 | mean **189**, max 415 (corner to corner: 414) |

Routes grow roughly as 2ᵏ, with k ≈ `braid01` × (number of dead ends). Because Boulevards walls are only 1–2 cells thick, carving moves the real figure from the braided row toward the bottom row. Resistance sets how far: soft roles and filler open up, Bass stays mostly closed.

### D. Feeding: which bloomed cells

There are C(T, Z) ways to choose Z bloomed cells out of a territory of T cells. The number is astronomically large but carries no strategy, so it is **excluded**.

### Headline

```
Distinct solutions  S ≈ W(N,R) · ρ^(L·N)
   ρ = mean routes per leg (§C),  L = legs per harvest (≥ 1: reach food → reach Star → chase node → carry home)
```

**Platform Zero:**
- **Floor** (no carving, L = 1): 972 × 1.8⁶ ≈ **3 × 10⁴**.
- **Realistic** (L = 2, light carving, ρ ≈ 3): 972 × 3¹² ≈ **5 × 10⁸**.
- **Ceiling** (walls fully carvable, L = 1): 972 × 189⁶ ≈ **4 × 10¹⁶**.
- The **strategic core** is small and readable: **44 allocations in 3 cost bands**. That is the part a player actually plans around.

### E. Choice: do the orders differ in ways that matter?

A large W is not a good puzzle by itself. Three checks, all reported per motif by the strategy tool (full reading in [STRATEGY_AUDIT.md](../audits/STRATEGY_AUDIT.md)):

1. **Live roles.** A role is live if its mean work is within 2.5× the second-cheapest role. Above that it is a **dead choice**, taken only when forced.
   - Seven of the nine motifs with a dead role have it in **Bass**, because 0.78 hardness multiplies every note by about 4.5.
   - Opalite has five roles and 81,920 orders, but only two live roles. The Remix, with four live roles, is the better decision.
2. **Walls that bite.** Role choice also picks the next wall. In a closed maze that redraws the map; in an open one it is mostly cosmetic.
3. **The SuperNode race.** Filling one role takes 7 harvests (A·B·A·B·A·B·A), and an 8th from another role brings its Star back.

| `nodesPerStar` | Race |
|---|---|
| ≤ 8 | Not possible: the motif ends normally first |
| 9 | Possible, with no stray harvest allowed |
| 10 | One stray allowed, saves 2 harvests |
| 12 | Three strays allowed, saves 4 |

The race also needs every SuperNode shard caught. A role with several voices needs 4 harvests per voice, so it makes a poor target. Only Parallax Garden (12) offers the race, and it isn't in the current Phase Library, so no player can reach a SuperNode today ([OPEN_DECISIONS.md](OPEN_DECISIONS.md)).

### How the knobs scale each layer

| Knob | Layer | Effect |
|---|---|---|
| `nodesPerStar` (N) | A | Each extra harvest multiplies W by R − 1. At 9 or more it opens the SuperNode race (§9E). Also thickens the vault shell. |
| Number of roles (R) | A | Raises the multiplier R − 1. Each role also adds a Star and a territory. It only adds real choice if the role is **live** (§9E). |
| `maxLoopMultiplier` (c) | A | Only matters from N = 9 (2c + 1), where it caps how long you can alternate and sets when a SuperNode is ready. |
| Riff note counts | B | Widen or narrow the bands. One heavy role creates a toll gate (Lead here). Too heavy for its hardness and the role is dead; 3 notes or fewer and its Star is hair-trigger (§5). |
| Carve resistance | C | Decides which walls are really walls. |
| `braid01` | C | Increases loops k, so ρ ≈ 2ᵏ. |
| `straightness01` | C | Fewer dead ends, which means fewer braid opportunities and longer sightlines. |
| `corridorStep`, `corridorWidth` | C | Room count (from step) and wall thickness ((grid ÷ rooms) − width, since rooms spread evenly). About 1–2 = carvable maze (Boulevards); 3+ = real maze (Braided Loops). |
| `corridorStep` | C | Room count ≈ (40/step) × (18/step). |
| `genericFillRatio01` | C | Permanent free holes, so walls leak. |
| `captureWindow` tier, bpm | — | Execution difficulty, not solution count. The tier sets the capture window in seconds (DIFFICULTY_SCALE §3.4a); bpm sets note speed. |
| Node `strength`, dodge knobs, `discoveryNavigation` | — | Execution difficulty: hits to capture, how hard a Lead is to reach, how far a hit node runs (`DISCOVERY_NODE_BEHAVIOR.md`). |
| `trapDifficultyTier`, `trapNudgeRadiusCells` | — | Execution difficulty: fuel and time to dig released notes out (§6b). |
| Ship choice (chip, bypass) | C, — | Carve pressure (§4): a chip-heavy ship turns hard walls into soft ones, raising effective ρ. |
| `energyTightness` | — | Execution difficulty: note fuel ÷ the discovering ship's estimated work (§4). |
| `starPersonalities` | C, — | Where demand sits: a Curious Star comes to the player and shortens legs; a Skittish or Teaser Star lengthens them (§5). |
| Groove style (Auto / Manual) | — | Execution difficulty: Manual adds release timing, and turns misses into bombs that carve (§6). |
| Tank Refills (Options → Modifiers) | — | None on the puzzle: a player-side assist that turns running dry into a full tank (Infinite: never drains). Balance with it Off (§4). |
| Number of roles = 2 | A | The moving wall (§6) forces strict alternation, so a two-role motif has exactly **2** sequences (§12). |

**Caveats.** This model assumes that each successful harvest fills exactly one bin, in order 0 → 3, and that no ring fades during the motif. Grid rows (18) and dead-end counts are estimates; check them with `[MAZE:DIAG]`.

---

## 10. Difficulty levers and recipes

### Choosing roles, harvests and maze together

These three set what kind of puzzle a motif is. Decide the intent first, then tune notes, traps and fuel.

| Intent | Roles | `nodesPerStar` | Maze | Example |
|---|---|---|---|---|
| Teach the loop | 2 | 2–3 | Thin Tunnels, Lanes | Phase One Platform Zero |
| Teach order choice | 3, all live | 4–5 | Braided Tunnels, gated Rings | A New Discovery |
| Order puzzle | 4, at least 3 live | 6–8 | Thick Lanes, Rings, Gentle Chambers | Funhouse Stumble |
| SuperNode race | 4, at least 3 live, one a single-voice target | 10, or 12 to be forgiving | Solid: Windows, Boxes | Building, if raised to 10 |

1. **Roles.** Three is the minimum for a real choice. Keep each within 2.5× the second-cheapest role's work, unless one is a deliberate toll. Change note counts before resistance, because other motifs share the role profiles.
2. **Stray risk.** Give **one** role 2–3 notes so its Star can interrupt a plan. Several, and Stars go off constantly.
3. **Harvests.** Use the race table in §9E. Avoid 9. Eight is fine for an order puzzle without a race.
4. **Race target.** Make the cheapest race role awkward another way: a large territory, or far from the start.
5. **Maze.** If role choice is the point, use a closed maze. A solid maze also adds digging, traps and fuel cost, so don't raise those at the same time.
6. **Check it.** Run **Report Motif Strategy**, then the energy and trap reports. Every added harvest costs fuel.

The ranges are from the model in [STRATEGY_AUDIT.md](../audits/STRATEGY_AUDIT.md), not from playtests.

### Platform Zero vs. its siblings

| | **Platform Zero** | **Switchyard** | **Last Light Boogie** |
|---|---|---|---|
| bpm | 175 | 160 | 75 |
| `nodesPerStar` | 6 | 5 | 6 |
| Roles | 4 (B, R, H, L) | 5 (B, R, H, L, Groove); **Rhythm has 4 ByVoice configs, so 4 Rhythm voices** | 4 (B, R, H, L) |
| Maze | Boulevards (6/5, walls 2 / 1–2, braid .3, 18 rooms) | Long Hallways (5/4, walls 1–2 / 3, straight .95, braid .15, 24 rooms) | Braided Loops (6/4, **walls 3–4 / 3**, straight .4, braid .8, 18 rooms) |
| Territory | BudgetedConnected density shares (Bass Ridge; Lead largest, grows first) | **Exact-count**, 20 cells per note, minimum 25 | Defaults |
| Filler | 10% (pattern floor; motif 0) | **33%** | 10% (floor) |
| Star | Teaser | Teaser | Teaser |
| Character | Wide roads, paper walls, one toll role | Long hallways, leaky grey walls, many Rhythm harvests available | Slow tempo, real walls, many loops |

### Recipes

- **Revive a dead role.** Cut its notes until its work is within 2.5× the second-cheapest role. For Upright Bass that usually means 3–4 notes. [STRATEGY_AUDIT §6](../audits/STRATEGY_AUDIT.md) lists the cut for each motif.
- **Add order choice to a two-role motif.** Add a third live role first; more harvests alone never add orders. Then raise `nodesPerStar` to 4–5.
- **Open the SuperNode race.** Set `nodesPerStar` to 10 in a motif with an alternate progression and a single-voice cheap role.
- **Harder Platform Zero.** Switch to *Tunnels – Braided Loops*. Walls become 3–4 thick and stop being shortcuts, so routes actually matter. Keep `braid01` high so there are still about 5 routes per pair.
- **Remove the toll.** Replace `lead-16` with an 8-note riff. The bands merge and Lead stops dominating strategy. (It also shrinks Lead's Continent, since density rank uses note counts.)
- **Make Bass the hub.** Add `roleGeoConfigs { Bass: Continent }`. The hardest dust now dominates the map, so routes curve around it.
- **Leaky maze for new players.** Set `genericFillRatio01 = 0.3`. Carved grey holes never close, so the maze opens up permanently as you play.
- **Shorter, denser motif.** Set `nodesPerStar = 4`: W drops from 972 to 108, and the vault shell thins to 1.
- **More room for a heavy role / bigger walls.** Raise `harvestCellsPerNote` (`CosmicDustGeneratorConfig`) so note-heavy roles keep a large wall after their harvest. Lower `densityShareFloor01` to make every share follow note counts more closely.
- **Truly no filler.** Set the motif's `genericFillRatio01` to 0 **and** the pattern's `minGenericFillRatio01` to 0. The pattern floor otherwise keeps 10%.
- **Longer capture window.** Raise the motif's `captureWindow` tier, for example Mastery → Challenging. Tempo no longer shortens the window.
- **Easier node chases for new players.** No maze has a Custom block yet; add one on the maze asset. Set its Discovery Navigation to Custom with `evasionMultiplier` ≈ 0.5 (Lead dodges only point-blank) and `fleeSpeedMultiplier` ≈ 0.8. To make Lead harder instead, raise `dodgeSpeedMultiplier` or shorten `dodgeCooldownSeconds` on `Lead Movement.asset`.
- **Dig-heavy motif.** Set `trapDifficultyTier` to the top tier the report marks ✓ for this maze. Thick walls (Braided Loops, Nested Boxes) give the placer deep cells to use; 1–2-cell Boulevards walls do not.
- **Soften a motif's traps.** Lower the tier, or set it to 0 and `trappedNoteShare01 = 0` (nudge buried notes out to open space). If the floor is set by hard dust next to the music (Phase One Platform Zero's Bass ridge), raise `trapNudgeRadiusCells` for that motif or lower the role's carve resistance instead.
- **Make hardness bite harder.** Raise `carvePushbackMax` / `carveBiteSpeedLoss` on `DefaultVehicleConfig`. Hard walls then cost time, not only fuel, for light ships.

---

## 11. Known drift and stale fields (found while writing this)

| Where | What | Truth |
|---|---|---|
| `Platform Zero.asset` | `genericFillNeverRegrowRatio`, `genericFillRegrowSoftenMultiplier01` | No longer in the class. Harmless leftover YAML; it disappears on reserialize. |
| `Tunnels - Boulevards.asset` | `dustTiming.regrowDelay: 4` | The field is gone. Regrowth is a constant 3 s (`CosmicDustGeneratorConfig.regrowDelaySeconds`). |
| Role profiles | `regrowthDelay` (8 / 2 / 4 / 1) | Not read anywhere since the 11-25 dust lifecycle pass. |
| `MotifProfile.cs:288` (`GetActiveRoles`) | "first role … gets the largest Voronoi territory" | False. Size comes from the feature: density rank, or Ridge for index 0 on Tunnels. |
| `MotifProfile.cs:95` | `driveBeatsFromDensity` tooltip says "live CosmicDust density" | Intensity is carve energy now. |
| `MotifProfile.cs:75` | `genericFillRatio01` tooltip mentions "default Voronoi" and says filler is reserved before territory | Voronoi is gone; with OutsideCores, filler is taken after growth. |
| `Music/Config/CosmicDustGeneratorConfig.cs:104` | Filler only comes from exact-count mode | It also comes from the universal ratio and the pattern floor. |
| `CosmicDustGenerator.RecordDock.cs:16-17` | Vault at "a random spot along the edge" | Placement now follows the pattern (PatternAnchor); Edge is only the fallback. |
| §1 and §6b (12-07) | Trap-tier figures for "Platform Zero" | They describe the Phase One motif of that name, not the worked example (Platform Zero Remix). Labelled 2026-12-08. |
| §8 (first draft) | Vault "preferring spots far from the Stars" | Only RingChokepoints weights star distance; Tunnels weights open room + walls. Fixed 2026-12-08. |
| §0, §6 (first draft) | "When a ring is complete (4 bins) → Cosmic Blocks" | Walls move with **every** harvest; the previous wall reverts (`CosmicBlockField.cs`). Fixed 2026-12-01. |
| §1 (first draft → 12-01) | Platform Zero filler | It went 0 → 0.57 → **0** (12-01). The effective figure is 10% from the Boulevards floor. |
| §1, §3, §9 (to 12-16) | Harmony 2 / Rhythm 3 notes per bin; Default Star | The riff assets have Harmony 3 / Rhythm 2, matching the 12-01 log, and the Remix's Stars are Teasers. Fixed 2026-12-16. |
| §9, §10 (to 12-16) | 4,020 orders and 68 allocations, ignoring the moving wall | 972 legal orders in 44 allocations. Fixed 2026-12-16. |
| §6, §9 (to 12-16) | A full track gives a SuperNode; catching it ends the motif early | Needs `nodesPerStar` ≥ 9 and four completed rings (STRATEGY_AUDIT §2, §7). Fixed 2026-12-16. |
| ECOSYSTEM.md (Collectable, ≈375) | "While an intent is armed the note plows through dust" | Removed 12-01. Notes only carve on spawn flight, or to escape when unreachable. Fixed in ECOSYSTEM.md. |
| §3 (first draft) | Voronoi territories | BudgetedConnected on all shipping motifs (ROLE_SHAPE_AUDIT.md). |
| `CosmicDust.ResistancePreview.cs` (before 12-01) | Scouting preview brightened hard cells | Clashed with brightness = ripe; now a grain pulse. |
| ECOSYSTEM.md (≈166, 269, 460-505, 609, 710, 839-871) | Per-role regrow delays, `PermanentlyClearOneCellForRole`, "wisps" (plural) | Constant 3 s, a removed method, and a single wisp. Fixed 2026-12-07 along with Voronoi wording and the trap and carve-pressure material. Detail now lives in `docs/systems/` (2026-12-08). |
| §4 (12-04 → 12-07) | Role-energy carve cost charged per chip application | Now charged once per broken cell, × carve pressure (ENERGY_AUDIT.md §8). |
| §1 (first draft → 12-07) | Platform Zero asset path | The worked example was renamed `Somnambulist Station/Platform Zero Remix.asset`; the 12-07 pass wrongly pointed at the unrelated Phase One motif. Fixed 2026-12-08. |
| CONFIG_AUDIT.md:43, 107 | Lists "regrowth" as a per-role setting | Not per-role any more. |
| §5 (to 12-08) | Keep-clear pocket "dust-free disk … open plaza" | It only blocks regrowth; standing dust stays. Fixed 2026-12-08. |
| §10 sibling table (to 12-08) | Switchyard Long Hallways 4/3, braid .1, ~40 rooms; Last Light Boogie Braided Loops 5/3, ~24 rooms | 5/4, braid .15, ~24 rooms; 6/4, ~18 rooms. The 5/3 asset is *Braided Loops Existing* (Adventure Awaits, A New Discovery). Fixed 2026-12-08. |
| §2, §6, §8–§10 (to 12-08) | Boulevards walls are 6 − 5 = 1 cell; Braided Loops 2 | Rooms are spread evenly across the grid (`BuildRoomAnchors`, since 2026-08), so walls are (grid ÷ rooms) − width: Boulevards 2 across / 1–2 between rows, Braided Loops 3–4 / 3. Busyness can also change the room grid (Phase One Platform Zero: 5 × 2). Measured with a port of the generator; fixed 2026-12-08. |
| §3 (to 12-08) | Continent vs. Island read as different shapes | Same growth, different size; Glade falls back to Continent. |
| §4 (to 12-13) | Notes pay a flat `lerp(5, 16, hardness)`; carving filler is free; every role carve regrows | Per-burst fuel budget × `energyTightness` (12-12); flat carve fee on every broken cell (0.25 on 12-12, 0.75 since 12-13); surplus carves stay open (DUST_LIFECYCLE_AUDIT §0d). Fixed 2026-12-13. |
| §5 (to 12-13) | Every motif's Star is the slow Default (Drifting) Star | Personalities are weighted per motif since 12-09; Phase One is all Curious. Fixed 2026-12-13. |
| §1 naming note | Phase One Platform Zero is "Bass + Guitar" | Its Guitar role is **Lead** (Electric Guitar, hardness 0.30) playing one 32-step held note per bin (`PlatformZero-Underpad-0`). Detailed in §12. |
| §1, §12.0 (to 12-14) | Node expiry "3 loops" (Remix ≈ 4.1 s, Phase One ≈ 10.5 s) | `captureWindow` tiers since 12-13: Remix Mastery (3.5–4.9 s), Phase One Platform Zero Gentle, rest of Phase One Standard. Fixed 2026-12-14. |
| §12.2, §12.8 (to 12-14; §12.8 was §12.7) | Ascending `energyTightness` 0.5 "test value"; Swoop 175 tank, "safest ship" | Final 12-13 values: tightness 0.32, Swoop 110 (closest to failing on Ascending). Fixed 2026-12-14. |
| §4 (to 12-14) | Budget access term 0.25, chase time the same for every ship | 0.08, and chase time × 14 ÷ ship speed (ENERGY_AUDIT §9a). Fixed 2026-12-14. |
| DIFFICULTY_SCALE.md:62 | Phase One "not scored yet" | Still not scored on the scale's axes. §12 gives the qualitative reading. |

---

## 12. Phase One: how each motif changes the challenge (2026-12-13)

*Platform Zero (§12.1) is now the tutorial phase, and Building (§12.7) is the last motif of Get to Work. "The phase" below means all seven in this order.*

*§12.0–12.6 and the ship figures cover the six motifs in `Phase One/Motifs/`. Building has its own section (§12.7). Read from those six profiles, their NoteSetConfigs and riffs, the maze and ship assets, and the generated tables (`ENERGY_AUDIT_TABLES.md` and `TRAP_DIFFICULTY_TABLES.md`, both generated 2026-12-14). Readings of ships and styles are **(est.)** unless marked as playtested. Playtested so far: Ascending only, five runs on 2026-12-13 (§12.2). The tables include the 12-13 balance changes, but not A New Discovery's move to 5 harvests and trap tier 3 (12-16). Their "net" column still counts note income at the old flat rate, not the fuel budget, so only the gross figures are used below.*

### 12.0 What Phase One shares (except Building, §12.7)

| Constant | Value | Effect |
|---|---|---|
| Tempo | 137 bpm, 32 steps | Loop ≈ **3.5 s**. |
| Capture window | Platform Zero **Gentle**; every other motif **Standard** (field default) | A node lives 10–13.5 s in Platform Zero and 7–10.5 s elsewhere (minimum, then the next boundary), against 3.5–4.9 s in the Remix. Ascending is the Standard reference (§12.2). |
| Roles | **Bass** (Upright Bass, hardness 0.78) + **Lead** (Electric Guitar, 0.30). A New Discovery adds **Harmony** (Soul Oohs, 0.575). | Two hardness levels: Bass is mud for light ships, Lead is soft. Guitar notes are fast (`collectableSpeed` 1.6 × tempo 1.14). |
| Role order | Bass is listed first everywhere | On Tunnels, Bass is always the **Ridge**: the hard dust sits at the two far ends of the map (§3). |
| Selection | `RandomPerBin` on every role | Where a role has several configs (Ascending, A New Discovery), each bin draws one, so the Star's tendril count is the only reliable price tag. |
| Star | **Curious** on every motif | Swims to the nearest ship and hovers there. The Star comes to you, so food carved near *where you are going to be* is worth more than food carved along the way. |
| Mazes | All Tunnels; motif filler 0 → pattern floor **10%** | The pattern alone sets the wall shape. |
| Fuel | `energyTightness` 1 (break-even), **except Ascending 0.32** | Notes pay each burst's cost for the ship that hit the node (§4). Only Ascending has been tuned in play; the other four values are untested defaults. |

**Two roles means no ordering puzzle.** The moving wall (§6) walls the role you just harvested. With only two roles, the next harvest must be the other one, so a two-role motif has exactly **2 sequences**: Bass first or Lead first. Five of the seven Phase One motifs are two-role. Their challenge is maze, fuel and execution, not strategy. Only A New Discovery (§12.6) and Building (§12.7) have a real order choice.

**Play-style axes used below.**

| Axis | Style | What it means here |
|---|---|---|
| Carve vs route | **Plower** | Boosts straight through walls toward the Star, the node or home. Pays the carve fee, pressure and drain on every cell, and leaves surplus holes that stay open (§4). |
| | **Navigator** | Follows corridors, and carves only for food, a node or a trapped note. Pays distance and time instead of fuel. |
| Groove style (§6) | **Cozy Co-Pilot** (Auto) | Caught notes deposit themselves. Only routing and fuel. |
| | **Groove Commander** (Manual) | Carries up to 9 notes and releases each in its window. A miss makes a bomb: Bass ≈ 13-cell radius with 40% left permanently clear, Soul ≈ 9 cells / 33%, Guitar ≈ 4 cells / 0%. |

**Ship groups.** Columns are from the ship assets and `ENERGY_AUDIT_TABLES.md` (Ships, Role energy). "In Bass" = carve pressure / boost speed while carving Bass. "Fresh Bass" = fuel net per never-carved Bass cell (yield − carve cost, the 0.75 fee included).

| Group | Ship | Chip / bypass | Plow (w × d) | Max speed | Tank / burn | In Bass | Fresh Bass |
|---|---|---|---|---|---|---|---|
| **Dozer** | Chonky | 2 / 0.8 | 5 × 4 | 11 | 50 / 15 | 0.09 / 94% | **−0.35** |
| **Heavy chippers** | Howler | 3 / 0 | 3 × 3 | 18 | 125 / 40 | 0.34 / 79% | −0.60 |
| | Cruz | 3 / 0 | 3 × 2 | 12 | 50 / 25, 1 s spool | 0.34 / 79% | −0.60 |
| **All-rounders** | Zip | 2 / 0 | 3 × 2 | 18 | 100 / 25 | 0.46 / 72% | −0.72 |
| | Swoop | 2 / 0 | 3 × 2 | **8** | **110** / 20 (175 until 12-13) | 0.46 / 72% | −0.72 |
| **Needles** | Tumble | 1 / 0 | 3 × 2 | 16 | 50 / 12.5 | 0.78 / 53% | −1.04 |
| | Sandwave | 1 / 0 | 3 × 1 | 14 | 75 / 12.5 | 0.78 / 53% | −1.04 |
| | Squiggle | 1 / 0 | **1 × 1** | 20 | 50 / 15, 1.5 s spool | 0.78 / 53% | −1.04 |

- The carve fee is paid per broken cell, so a wide plow pays it several times per path cell. At 0.75 per cell, Chonky pays about 3.75 fuel per cell of path in fees, most ships 2.25, and Squiggle 0.75. Chonky's edge in Bass is real but expensive when it plows wide.
- Lead nodes dodge and fall to one full-speed hit; Bass nodes hold their territory and take 2–5 hits (§6). Fast ships (Squiggle, Zip, Howler) suit Lead chases. Slow ships (Swoop 8, Chonky 11) struggle with dodges but meet Bass nodes where they are.

**Gross fuel burned ÷ tank, 1 player, mean sequence** (`ENERGY_AUDIT_TABLES.md`). Above 1, the ship must refuel from its own catches mid-motif. `!` = one harvest's share costs more than a full tank. *A New Discovery's row is for its old 3 harvests at trap tier 4.*

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Platform Zero | 1.35 | 1.74 | 1.40 | 0.84 | 0.97 | 0.88 | 1.22 | 1.12 |
| Ascending | 2.29 | **3.02 !** | 2.29 | 1.62 | 1.91 | 1.57 | 2.28 | 1.89 |
| Arrival | 1.47 | 1.92 | 1.49 | 0.98 | 1.15 | 0.99 | 1.40 | 1.21 |
| Space | 1.46 | 1.91 | 1.48 | 0.95 | 1.12 | 0.99 | 1.37 | 1.20 |
| Adventure Awaits | 3.12 | **4.09 !** | 3.09 | 2.12 | 2.52 | 2.14 | 3.03 | 2.54 |
| A New Discovery | 2.32 | **3.04 !** | 2.31 | 1.58 | 1.87 | 1.59 | 2.25 | 1.89 |

The report's net column (gross minus note income) counts income at the old flat rate, so don't read it as "runs dry": with the fuel budget, income is sized to each ship's own estimate. Model limits: mean sequence, flat routing skill, no wisp or void refuels, and more boosting than a careful player does (§12.2).

**Territories (est.,** from the §3 share formula; the 10% filler comes out afterwards**).**

| Motif | Bass (Ridge) | Lead | Harmony |
|---|---|---|---|
| Platform Zero | 62% | 38%, Island | — |
| Ascending | 57% | 43%, Archipelago | — |
| Arrival | 47% | 53%, Archipelago | — |
| Space | 44% | 56%, Archipelago | — |
| Adventure Awaits | 42% | 58%, **Continent** | — |
| A New Discovery | 32% | 40%, **Continent** | 28%, Archipelago |

Across the phase, the map shifts from mostly hard Bass to mostly soft Lead, while the walls get thicker and the traps deeper.

---

### 12.1 Platform Zero: the open road

**Puzzle.** Tunnels – Boulevards at busyness 0, so 6-wide corridors on a 5 × 2 room grid: walls **2–3 cells between room columns and a 6-cell band between the two rows**, about 77% open (COMPOSING_FOR_MAZES §3). `nodesPerStar` **2**. Bass bins hold **3** notes; Lead bins hold **1**: a single held note filling the whole 32-step loop (`PlatformZero-Underpad-0`). 2 sequences, **4 zaps** either way. Trap tier 1 (Drift).

- **What it teaches:** the whole loop at its smallest. Carve Bass, feed the Bass Star, catch, carry; then one Lead flower for one Lead note.
- **Hidden spike:** natural placement grades **T3 by severity** (TRAP_DIFFICULTY_TABLES), because the 3 Bass notes land in the Bass Ridge with nothing softer within 3 cells. Tier 1 asks for 0.5 per note, but the placer can't reach it, so at least one Bass note is usually a real dig at the map's edge.

**By ship.** Gross 0.84–1.74: about one tank for most ships. **Chonky** walks through the Bass Ridge and the trapped Bass notes. **Needles** pay mud prices (53% boost speed) for exactly the cells this motif cares about. That is only 3 notes' worth, so it shows the cost without punishing it. **Cruz** and **Howler** burn the most of their tank.

**Carve vs route.**
- *Navigator:* the roads are wide and straight. The only forced carving is Bass food at the far ends and the trapped Bass note.
- *Plower:* the 2–3-cell column walls are cheap shortcuts. The 6-cell row band is a real dig, worst for needles if it is Bass. With so few zaps, the Star's food need is tiny (3, then 1), so almost every plow beyond food becomes a **permanent surplus hole** (§4). A Plower turns the map into open field within one harvest.
- *Order:* Bass first walls the Ridge, which sits at the edges and barely matters. Lead first walls the Lead Island, which is also small. The order hardly changes the map, which suits an opener.

**Groove style.** The gentlest introduction to Manual: at most 3 notes carried. The Lead note is one long held note, so there is one window per Lead harvest. A missed Bass release is a 13-cell bomb that blows through the row band and leaves 40% of it open for good: a costly mistake that happens to help a Navigator. Because N = 2, losing a whole burst (failed attempt, flowers wilt) costs a third of the motif.

### 12.2 Ascending: the long haul

**Puzzle.** Tunnels – Long Hallways: 8 × 3 rooms, walls **1–2 across / 3 between rows**, very straight (0.95), few loops (braid 0.15, ≈1.25 routes per room pair), ~74% open. `nodesPerStar` **3**. Bass bins **7**, Lead bins **4** (both configs of each role have the same count). Sequences: **Lead–Bass–Lead = 15 zaps**, **Bass–Lead–Bass = 18**. **Trap tier 3** (Undertow) since 2026-12-13, raised from 1 after the playtest below. **`energyTightness` 0.32** (settled after runs at 0.5 and 0.25). Capture window **Standard**: this motif is the reference for it.

- **What changes from Platform Zero:** about 4× the zaps (16.5 mean vs 4), a third harvest, and the first real **order choice**, even though it is still only 2 sequences. Lead-first is cheaper *and* means you harvest Bass only once.
- **The model's fuel spike, not the player's.** The energy report puts it second only to Adventure Awaits (gross 1.57–3.02, Cruz flagged `!`). The 12-13 playtest showed that figure assumes far more boosting than a careful player does (below).

**Playtest 2026-12-13 (Tumble and Swoop, tightness 0.5, tier 1, fee 0.25).** Both ships finished with a healthy tank and never needed a gravity void. Each run lost one Star, which forced a second round of carving, and some carving went beyond what the Stars needed. `[ENERGY:BURST]` confirmed that tightness was applied: Tumble earned 3.2–3.8 per note (about 39 fuel over its two logged bursts), Swoop 4.7–5.6 (about 78 over three). Why fuel never got tight:
1. **Careful play is nearly free.** Only boosting burns fuel; ordinary flying costs nothing. The hallways are open, and the Curious Star comes to you. The only forced carving was a few flower cells per harvest and about one shallow trapped note per burst (trap cost 1.4–5.5 per burst).
2. **The budget pays for carving a careful player never does.** Its "access" term was 3.9–5.3 cells per note, because Phase One motifs have a lot of dust and few notes (0.25 × 173–235 live cells ÷ 11 notes per round). A Navigator cuts about one cell per note, so even half the estimate still pays well.
3. **Tightness cuts every ship's margin by the same proportion.** The budget prices each burst for the discovering ship: Swoop's estimate was 9.3–11.2 per note and Tumble's 6.3–7.7. Lowering tightness alone does not make the ships feel different.
4. **The real cost was the lost Star.** Its flowers wilted, so food had to be carved again (§6).

**Lesson:** `energyTightness` only bites where carving is forced. On a routing-friendly maze it scales income that a careful player hardly needs. It combines with forced digging: trap cost is repaid only at the tightness ratio, so at 0.5 half of every dig comes out of the tank. Hence tier 3 here, together with the global carve fee raised 0.25 → **0.75** (`DefaultVehicleConfig`, 12-13). That makes every broken cell cost something, and makes wide plows pay more for over-carving. *(Tested in runs 3–5 below.)*

**Playtest 2026-12-13, third run (Swoop, tier 3, tightness 0.5, fee 0.75).** Swoop still finished easily.
- **Spend:** 191 fuel (134 boosting over 7.2 s, 57 carving).
- **Income:** 163 from 18 notes (4.6–11.9 per note).
- **Margin:** its lowest point was 80 of 175.
- **Why it stayed easy:**
  - The pay estimate (about 326 over the run, mostly the trap term) ran about 1.7× actual spend, so tightness 0.5 paid back about 85% of real cost.
  - A 175 tank covers almost the whole motif on its own.
- **Lesson:** fuel income settings scale with each ship's own estimate. Only tank size, or a better estimate, makes a big-tank ship feel the motif.
- **Changed:** Swoop's tank 175 → **110**.
- **Not yet tried:** a shorter capture window. As of 2026-12-13 that is the motif's `captureWindow` tier.

**Playtests 2026-12-13, runs 4–5 (tightness 0.25, void refuel 20/s):**
- **Results:** Swoop came close to failing, which reads as a fair challenge for experts. Chonky had one panic moment (low point 10 of 50) and was otherwise easy. Sandwave was very easy.
- **Why:** income was about 5 per note for every ship. What differed was real spend: Swoop's slow chases versus cheap play from Sandwave and Chonky.
- **Fix:** the budget estimate was recalibrated (ENERGY_AUDIT §9a), and Ascending now uses tightness **0.32**.
- **Modelled income as a share of real spend:** Swoop ~48%, Sandwave ~77%, Chonky ~95%.
- **Still to fix:** the trap term overpays heavy diggers.

**Accepted as Standard, 2026-12-13.** After the runs above, Ascending felt moderately challenging for an expert with every ship. It is now the reference for the **Standard** capture tier (DIFFICULTY_SCALE §3.4a: 7 s minimum, expiring on the next boundary).
- **Further difficulty:** comes from a lower tier, Challenging or Mastery. A shorter window forces boosting, because letting a node expire and growing a new one is the bigger risk.
- **Change from the tested runs:** the third harvest, after bin expansion, used to get 14–21 s windows because the loop doubled. It now gets 7–14 s.

**By ship.** Bass owns ~57% of the walls, so most 1–2-cell shortcuts and, at tier 3, most dig routes are Bass. **Chonky** and the **heavy chippers** dig through at 79–94% speed. **Needles** drop to half speed and pay about 1.5 fuel per Bass cell with the 0.75 fee (est.). That difference does not depend on the per-ship pay, so it should show. **Swoop** (110 tank since 12-13; top speed 8) is now the hardest ship here: its slow chases are real spend the budget only partly repays (~48% modelled), and it came closest to failing in runs 4–5. **Sandwave** and **Chonky** play it cheaply.

**Carve vs route.**
- *Navigator:* long hallways with few loops, so detours are long, but they cost time, not fuel. The playtest showed this is the efficient way to play Ascending, not the expensive one.
- *Plower:* the 1–2-cell walls make straight lines tempting. With the 0.75 fee and surplus carves staying open, each shortcut now costs fuel for every cell the plow breaks (3 cells per path cell for most ships, 5 for Chonky). Expect Plowers to be the ones who run dry.
- *Digging (tier 3):* the target is about 4.5 cost units per note across 16.5 notes. That forced Bass dig is what should make careful players save fuel.
- *Order:* each harvest walls the role just fed and releases the previous wall. Lead–Bass–Lead walls the Lead Archipelago twice; its fragments are local, so the hallways stay mostly intact.

**Groove style.** The biggest carry so far: 7 Bass notes from one burst. Manual players release over two loops or more while flying down hallways, and the straight corridors make flying while timing manageable. Missed Bass releases blast permanent holes through several 1–2-cell walls, which opens the maze up for the rest of the motif.

### 12.3 Arrival: go around

**Puzzle.** Tunnels – Braided Loops: 6 × 3 rooms, walls **3–4 across / 3 between rows**, twisty (0.4), many loops (braid 0.8, ≈5 routes per room pair). `nodesPerStar` **2**. Bass **4**, Lead **5**: **9 zaps** either way. Trap tier **2** (Current, target 2 per note).

- **What changes:** walls become real (3–4 thick), loops become plentiful, and the guided placer starts sealing notes on purpose (a 2-per-note target where Ascending had none).
- Lead is now the larger territory (~53%). Bass is now the minority, but still owns both ends of the map.

**By ship.** The cheapest motif after Platform Zero, level with Space (gross 0.98–1.92). The thick walls make carving between rooms expensive for every ship. **Chonky** still treats Bass walls as passable. **Needles** should not cut between rooms at all. **Cruz** burns nearly two tanks, Howler and Chonky about one and a half.

**Carve vs route.**
- *Navigator:* the motif rewards going around: about 5 routes between any two rooms, and Curious Stars meet you on the way.
- *Plower:* a 3–4-cell wall costs 3–4 × fee × plow width plus pressure, and the cut stays open as surplus once the Star is fed. It pays only for Chonky, or when cutting through soft Lead.
- *Trapped notes:* tier 2 puts a few notes 1–2 cells into dust. Digging them out is the forced carving.

**Groove style.** 4–5 notes per burst. A Bass bomb is the cheapest way through a 3–4-cell wall, and a Lead bomb (4 cells, nothing permanent) barely dents one. Commander mistakes on Bass are forgiving here; on Lead they are pure loss.

### 12.4 Space ("Here"): big rooms, deep walls

**Puzzle.** Tunnels – Gentle Chambers: 5 × 2 big rooms with plazas (0.4), walls **5 across / 10 between rows**, only ~59% open: the most dust in the phase (wall fraction 48%). `nodesPerStar` **2**. Bass **3**, Lead **5**: **8 zaps** either way. Trap tier **2**. *(The asset's `motifId`/`displayName` is "Here".)*

- **What changes:** rooms are wide and walls are deep. Natural traps grade T1 by load but **T3 by severity** (TRAP_DIFFICULTY_TABLES ⚠): most notes are free, a few sit deep (worst single note ≈ 27 cost units). The 5- and 10-cell walls are what make those deep cells possible.
- The fuel budget's access term is the phase's highest per note (343 live dust cells), so notes pay well: 6.7–25 fuel per note by discovering ship.

**By ship.** Gross is about the same as Arrival (0.95–1.91), but the risk is concentrated: one deep trap can cost a needle a large share of its 50 tank (est.). **Chonky**'s 4-deep plow is the best tool for a 10-cell wall; **Squiggle**'s 1-cell plow is the worst. Fast ships do well in open rooms when chasing Lead nodes and fast Guitar notes.

**Carve vs route.**
- *Navigator:* very little carving between rooms (braid 0.5 links them), but food lives in wall faces. Carve the room's edge, not into the wall.
- *Plower:* crossing a 10-cell band is the most expensive straight line in the phase. Plowing is a bad idea here unless the band is soft Lead and the ship is Chonky.
- *Order:* Lead first walls more than half the walls (Lead ~56%), which can close room exits until the Bass harvest moves the wall. Bass first walls the Ridge ends and keeps the middle rooms open. **Bass first** is the calmer order here.

**Groove style.** Big rooms give room to fly while timing releases. A missed Bass release is the only "free" way through a 10-cell wall (13-cell radius, 40% permanent), but Bass has only 3 notes per bin. Guitar notes move fast in open space, so catching them before carrying is the harder part, in either style.

### 12.5 Adventure Awaits: the marathon

**Puzzle.** Tunnels – Braided Loops Existing: 8 × 3 rooms, walls **2–3 across / 4–5 between rows**, the twistiest maze in the phase (straightness 0.2, braid 0.8), ~64% open. `nodesPerStar` **4** (the phase maximum). Bass **4**, Lead **8**: two Bass and two Lead harvests in either order, **24 zaps**. Trap tier **3** (Undertow, target 4.5 per note).

- **What changes:** the longest motif (4 harvests), the first Lead **Continent** (~58% of walls), and digging out sealed notes becomes routine.
- **The fuel peak of the phase.** It has the highest gross for every ship (2.12–4.09) in the report, which still has A New Discovery at 3 harvests. Cruz needs about four tanks over the motif.

**By ship.** With Swoop's tank cut to 110, no ship comes close to finishing on one tank (Sandwave 2.12, Swoop 2.14). Every ship lives on note income, so a failed attempt (wilted flowers, re-carving) is what breaks a run. Each Lead harvest walls the Continent, so half the time the map is cut by a large hard wall. **Chonky** and **Howler** can cut back through; **needles** must route around.

**Carve vs route.**
- *Navigator:* twisty but heavily looped, so routes exist. The cost is time, and walling the Lead Continent removes many of them every other harvest.
- *Plower:* 2–3-cell column walls are cuttable, 4–5-cell row bands are not cheap. With 4 harvests, surplus holes accumulate: a Plower ends with a very different, much more open map than a Navigator.
- *Trapped notes:* about 4.5 cost units per note, across 24 notes: the dig is now the main fuel sink.

**Groove style.** Up to 8 Lead notes carried, often while digging the next sealed note. That is the first real **timing-while-carving** test. Lead bombs (4 cells, nothing permanent) don't help the dig, so a Commander's Lead misses are pure loss. Bass misses still blast through the 4–5-cell bands.

### 12.6 A New Discovery: choose your road

**Puzzle.** The same maze as Adventure Awaits (Braided Loops Existing). `nodesPerStar` **5** (was 3 until 2026-12-16), and the phase's only **three-role** motif, all three live: Bass (bins draw **4, 9 or 3**), Lead (**8** every bin), Harmony (Soul Oohs, bins draw **2, 5 or 5**). Trap tier **3** (Undertow, target 4.5 per note). It was 4, which drained the ship in playtest (§6b). The new settings haven't been playtested.

- **What changes:** a third Star and a real **order puzzle**. There are 3 × 2⁴ = **48 sequences** of 5 harvests with no adjacent repeat (12 when it was 3 harvests). Zaps range from about **12** (Harmony 2 and Bass 3 alternating, the luckiest draws) to **42** (Lead 8 and Bass 9 alternating). With mean draws: Harmony–Bass alternating ≈ 23, Lead with anything ≈ 32–35.
- **RandomPerBin makes it a reading test.** The Bass Star might want 3 or 9. The tendrils show the price once the Star is charging, and the best order depends on that draw.
- Three walls rotate: walling Lead closes the Continent (~40%), walling Harmony closes an Archipelago, and walling Bass closes the Ridge ends.

**By ship.** *Written for 3 harvests at tier 4; rerun the energy report.* Gross was 1.58–3.04, below Adventure Awaits. At 5 harvests expect about 5/3 of that, which makes this the phase's fuel peak among the Tunnels motifs. Its traps were the deepest in the phase (9 per note target), now level with Adventure Awaits: a needle digging a sealed note through Bass pays about 1.5 fuel per cell. **Chonky** is the safe pick (Swoop's slow speed matters less in a dig-heavy motif, est.). **Cruz** and **Howler** are the risky ones.

**Carve vs route.**
- *Planner first:* skipping Lead (alternating Harmony and Bass for all 5 harvests) takes about 23 zaps instead of 32–35, and leaves the Lead Continent unwalled all motif. But Bass flowers are the hardest to carve, so count work, not zaps: alternating Lead and Harmony is the cheapest to carve (≈ 51 work, against ≈ 77 for Harmony and Bass). This is the phase's first case where **strategy beats execution**.
- *Navigator:* the cheap order keeps the twisty maze's loops intact.
- *Plower:* surplus holes and deep traps both drain the tank. Plowing pays only on a Dozer.

**Groove style.** A Bass bin of 9 fills the carry queue exactly (capacity 9). Soul Oohs adds a mid-size bomb (≈9 cells, 33% permanent). Groove Commander is demanding here: releasing on time while digging out sealed notes, over 5 harvests.

### 12.7 Building: plan the whole motif (added 2026-12-16; now the last motif of Get to Work)

**Puzzle.** Windows: a nearly solid field with small clearings, about 76% walls, so almost all movement is carving. `nodesPerStar` **8**, 98 bpm, 32 steps (loop ≈ 4.9 s), Standard capture window, no trap tier, default `energyTightness`, **Beat Dancer** Stars. **8,748 orders**, against 48 in A New Discovery.

| Role | Flowers | Work | Share of walls | Reading |
|---|---|---|---|---|
| Lead (Contact) | 2 | 2.9 | 19% | Cheapest, and hair-trigger |
| Rhythm (Jazz Keys) | 6 | 6.7 | 31% | Easy to carve, but walls off the most map |
| Harmony (Soul Oohs) | 3 | 7.1 | 22% | Middle, also hair-trigger |
| Bass (Upright Bass) | 5 | 22.7 | 28% | Over 3× any other role: a dead choice |

- **What changes:** this is the phase's first motif about planning the whole run. The dearest order costs about 3× the cheapest (119 against 38 work).
- **Every pick counts three times:** what it costs to carve, which territory walls up, and which role is open next. In a solid field, a new wall really changes where you can go.
- **Stars interfere.** A stray touch on a charged Lead Star spends a harvest, or locks the other Stars until its node expires (§5).
- **The race is one harvest short.** At 8, alternating two roles ends the motif just as the SuperNode would be ready (§9E).
- **The step up from A New Discovery is steep:** a fourth role, 3 more harvests, a solid maze and a new Star behaviour. New World and most of Get to Work now sit between them.

**By ship and style (est.).** With this much carving, the carve fee and pressure (§4) should matter more than anywhere else in the phase. There is no energy or trap report for it yet, so it isn't in the §12.0 tables.

**Suggested retune (not applied):** `nodesPerStar` 10 and Bass at 3 notes. All four roles become live, and the race costs about 38 work against 52 for the cheapest normal finish, with one stray allowed. See [STRATEGY_AUDIT §6](../audits/STRATEGY_AUDIT.md).

### 12.8 Phase-wide summary

| Motif | Main test | Easiest ship | Hardest ship | Favoured style | Groove Commander adds |
|---|---|---|---|---|---|
| Platform Zero | Learn the loop; one Bass dig at the edge | Sandwave, Swoop | Howler, Cruz | Either | 3 notes max; a Bass miss blows open the row band |
| Ascending | Distance; Bass digs at tier 3 (since 12-13) | **Sandwave, Chonky** (played) | **Swoop** (played: slow chases); Cruz | **Navigator** (proven in play); Plowers pay the fee | 7-note carries while flying |
| Arrival | Going around real walls | Sandwave, Swoop | Howler, Cruz | **Navigator** | Bass misses are useful carves |
| Space | Deep walls, a few deep traps | Chonky, Sandwave | Howler, Cruz; Squiggle in digs | **Navigator**, Bass first | Timing in open rooms; fast Guitar notes |
| Adventure Awaits | Endurance: 4 harvests, tier 3 digs | Sandwave, Chonky | **Cruz**; Howler | Navigator | Timing while digging |
| A New Discovery | Order choice over 5 harvests | Chonky | Cruz, Howler | **Planner**, then Navigator | Full 9-note queue; tier 3 digs (was 4) |
| Building | Planning 8 harvests in a solid field | Not modelled yet | Not modelled yet | **Planner** (est.) | Small carries (2–6 notes) while carving |

**Design reading.**
1. **The modelled fuel ramp is not monotonic, but the model overstates what players spend.** In the energy report, Ascending (2nd) and Adventure Awaits (5th) were the two heaviest motifs (before A New Discovery grew to 5 harvests). In the first 12-13 playtests, Ascending at tightness 0.5 still left Tumble and Swoop with fuel to spare (it took tightness 0.25–0.32, a 0.75 fee, tier 3 and a smaller Swoop tank before it felt Standard), because the report assumes 2 s of boosting per harvest and about a dozen access cells, which careful players don't use. Treat the tank-ratio table as a ceiling for Plowers, not a forecast. Fuel pressure on careful players comes from **forced** carving: traps, Star food, and re-carving after a lost Star (§12.2).
2. **Strategy arrives only at the end.** Platform Zero and four of Phase One's five motifs are two-role (2 sequences each), so the game teaches execution, maze reading and fuel first, and asks for planning only in A New Discovery (**48** orders). New World then steps back to 12–24 orders before Get to Work jumps to the thousands. Adding a third role to an earlier motif would teach order choice sooner.
3. **Cruz has the highest gross burn in every Phase One motif** (50 tank, 25 burn, 1 s spool), **Howler the heaviest burn per second** (40), and Swoop was the safest until its tank was cut 175 → 110 on 2026-12-13; on Ascending it is now the closest to failing, because its top speed of 8 makes every chase cost real fuel. If ship choice should be a style rather than a difficulty setting, Cruz and Howler need tuning and Swoop needs watching on the other motifs, or Phase One a higher tightness.
4. **The maze sequence alternates "carve" and "route" well:** Boulevards (both) → Long Hallways (carve) → Braided Loops (route) → Gentle Chambers (route, deep) → Braided Loops Existing (both, with digs) → Windows (carve everything).
5. **Bomb size follows the role, not the motif.** In thick-wall motifs, Groove Commander's Bass misses are a hidden carving tool. Decide whether that is intended before tuning Manual difficulty.

**Open questions.**
- Rerun **Report Motif Energy Budget** and **Report Motif Trap Difficulty** for A New Discovery at 5 harvests and tier 3, then update §12.0; recheck Space's severity flag.
- Set `energyTightness` for the other Phase One motifs. Ascending is 0.32 at Standard; the rest are still the untested 1.0, which pays well above what a careful player spends.
- The budget's trap term still overpays heavy diggers (Chonky ~95% repaid vs Swoop ~48%; ENERGY_AUDIT §9a).
- Playtest each motif with one Dozer, one Needle and Swoop, in both groove styles. Log `[ENERGY:BURST]`, `[TRAP:RUN]` and `[DUST:PERSIST]`.
- A New Discovery at 5 harvests and tier 3 (2026-12-16): does it last the tank, especially for Howler, and does order choice now show?
- Building: try the retune in §12.7, then run the energy and trap reports for it.
- Score Phase One on DIFFICULTY_SCALE.md's axes, using this section as the qualitative reading.

---

## Appendix: where each rule lives

Paths are relative to `Assets/Scripts/`.

| Rule | Location |
|---|---|
| Tunnels generator | `Dust/CosmicDustMazePatterns.cs` (`BuildPacManTunnels`) |
| Pattern dispatch, border | `Dust/MazeTopologyService.cs` (`BuildSolidCells`) |
| Nav and vault Auto tables, filler floor | `Dust/MazePatternConfig.cs` (`ResolveMode`, `ResolveFor`, `ResolveShape`, `ResolvePlacement`, `minGenericFillRatio01`) |
| Geo feature resolution | `Dust/TerritoryPlanner.cs` (`ResolveGeoFeature`, `SelectRoleSeedsWithGeo`; Ridge = index 0 on Tunnels) |
| Role imprint pipeline | `Dust/CosmicDustGenerator.MazeGeneration.cs` (`BuildMazeRoleImprintsRoutine`) → `TerritoryPlanner` (exact-count and density budgets) |
| Density weights, largest-bin note count | `Dust/MotifNoteDensityAnalyzer.cs` (`AvgNoteCountByVoice`, `MaxNoteCountByVoice`) |
| Territory budgets, harvest floor, growth order, filler | `Dust/TerritoryPlanner.cs` (`ComputeTerritoryBudgets`, `ApplyHarvestFloors`, `GrowConnectedTerritories`, `PickFillerOutsideCores`); `LogHarvestSupply` stays in `Dust/CosmicDustGenerator.TerritoryConnected.cs` |
| Role and config selection | `Music/Motif/MotifProfile.cs:168-336` |
| Plow and carve | `Gameplay/Core/Vehicle.Plow.cs` (`DoPlowTick`, footprint pressure), `Dust/CosmicDust.Collision.cs` (`HandleBoostCollision`, hull drain) |
| Chip, reveal, regrow delay | `Dust/CosmicDustGenerator.CellLifecycle.cs` (`ChipDustByVehicle` ≈105, `ResolveRegrowDelay` ≈190) |
| Carve pressure, role energy | `Music/Profiles/VehicleConfig.cs` (`CarvePressure01`, `CarvePushbackSpeedMul`, `CarveCellFuelCost`, `NoteFuel`, `FreshDustYield`); `Gameplay/Core/Vehicle.cs` (`desiredVel` pushback, `ApplyCarveBite`); `Vehicle.Energy.cs` (`ReportCarvePressure`, `[ENERGY]`) |
| Note landing cell | `Music/SpawnCellResolver.cs` (`TryResolve`, used by `InstrumentTrackCompositionSpawner`), `Music/MusicalLandingMapper.cs` |
| Collectable tempo speed | `Gameplay/Mining/CollectableTuning.cs` (`TempoSpeedMul`), `Collectable.cs` ≈403 |
| Trap tiers, modes | `Music/Motif/MotifProfile.cs` (`trapDifficultyTier`, `trappedNoteShare01`, `TrapMode`), `Music/Config/TrapDifficultyTable.cs` |
| Extraction cost | `Dust/ExtractionCostField.cs` (`SampleSettled`, `SampleLanding`), `Dust/CosmicDustGenerator.TrapProbe.cs` |
| Guided placement, budget | `Music/TrapTargetPlacer.cs`, `Music/TrapBudgetLedger.cs`, `Music/InstrumentTrackController.TrapBudget.cs` |
| Sealed trap lifecycle | `Gameplay/Mining/Collectable.SpawnArrival.cs` (`SealInDustOnLanding`, `TickSealedInDust`, `ReleaseSeal`) |
| Enclosure, pads | `Music/TrapEnclosure.cs`, `Dust/CosmicDustGenerator.TrapPad.cs` |
| Trap visuals (crust, bubble, bright ring) | `Dust/CosmicDust.TrapShell.cs`, `CosmicDust.TrapBubble.cs` (`SetTrapHighlight`); knobs `CollectableTuning.trapShell` |
| Trap telemetry, report | `Music/TrapTelemetry.cs`; `Editor/MotifTrapDifficultyReport.cs` → `docs/audits/TRAP_DIFFICULTY_TABLES.md` |
| Flower bloom sources | `Dust/CosmicDustGenerator.cs` ≈470–515 (regrow commit; bloom only for `VehiclePlow` and bomb sources) |
| Star eats only bloomed cells | `Dust/CosmicDustGenerator.cs` (`GetFlowerCells`), `CosmicDust.IsVisuallyPresentForTargeting` |
| Zap count = notes in next bin | `Phase/Star/PhaseStar.ZapState.cs` ≈260–305 |
| Star spawning, budget, walled-role skip | `Phase/Star/StarPool.Spawning.cs` (`Tick`), `StarPool.EjectionEvents.cs` (`OnStarMineNodeResolved`, `HandleCollectableBurstCleared`) |
| Regrowth hold and suspend | `Dust/CosmicDustGenerator.RoleRegrowth.cs`, `PhaseStar.ZapState.cs:95`, `PhaseStar.EjectionLogic.cs:193` |
| Failed attempt: wilt + budless regrow, unfilled-harvest release | `Dust/CosmicDustGenerator.RoleRegrowth.cs` (`ReleaseRoleRegrowthHold`, `WiltRoleFlowers`, `ResumeRoleRegrowthBudless`, `NotifyRoleBurstCleared`); hook in `Music/InstrumentTrackController.cs` `HandleCollectableBurstCleared` |
| Note dust rules (spawn carve, escape) | `Gameplay/Mining/Collectable.SpawnArrival.cs` (flight carve), `Collectable.Movement.cs` (`TickEscapeCheck`), `Dust/CosmicDustGenerator.Blocks.cs` (`IsCellReachableForShipsAnyWalls`, `OpenNoteEscape`) |
| SuperNode | `Phase/Star/PhaseStar.EjectionLogic.cs` (`ShouldSpawnSuperNodeForTrack`, `SpawnSuperNodeCommon`); `Music/InstrumentTrack.BinState.cs` (`IsFullyExpanded`); `Music/InstrumentTrackController.ChordProgression.cs` (full sweep vs partial catch) |
| No role twice running, and its exception | `Dust/CosmicBlockField.cs` (`ApplyPendingSwap`, `AnyOtherRoleCanProgress`) |
| Orders, live roles, race report | `Assets/Editor/MotifStrategyReport.cs` → `docs/audits/STRATEGY_TABLES.md` |
| Ring → Cosmic Blocks, next-wall preview | `Dust/CosmicBlockField.cs`, `CosmicDustGenerator.Blocks.cs` (`SetPreBlockPreview`, `ApplyRoleBlock`), `CosmicDust.BlockForm.cs` (`SetPreBlock`) |
| Hardness grain | `Dust/CosmicDust.CoreHaze.cs` (`SetHardness01`), `CosmicDustGenerator.RefreshHardnessVisual` |
| Carve seeds | `Dust/DustSeedField.cs`, `CosmicDustGenerator.Seeds.cs` |
| Drum intensity axes | `Dust/CarveEnergyAccumulator.cs`, `Music/DrumTrack.BeatIntensity.cs:80-225` |
| Vault size, shape, release | `Managers/RecordRecoveryCoordinator.cs` (`RecordRecoveryTuning.recordDockRadiusCells`, `RecordVaultThickness`, `TryGetRecordVaultSpec`, explode), `Dust/RecordVaultPlanner.cs` (`AnchorPrefsFor`, `BuildVaultTemplate`), `Dust/CosmicDustGenerator.RecordDock.cs` (`PlanRecordVaultForMaze`, `ExplodeRecordVault`) |
| Grid size | `Music/DrumTrackGridMapper.cs` (`AutoSizeSpawnGridIfEnabled`), `Resources/Config/Music/Audio/DrumTrackConfig.asset` |
| Vault edge-strip rule | `Dust/RecordVaultPlanner.cs` (`MinEdgeGap`, `LeavesThinEdgeStrip`), `Dust/DustReachability.cs` (`edgesAreWalls`), `Music/SpawnCellResolver.cs` |
| Fuel budget, voids, Tank Refills | `Music/MotifFuelBudget.cs` (`CruiseSecondsPerNote`); `Gameplay/Core/Vehicle.Recovery.cs` (void refuel); `Gameplay/Core/GameModifiers.cs`, `Vehicle.Energy.cs` (`ConsumeEnergy`) |
| Exit, wisp | `Managers/PathChoiceCoordinator.cs` (`RunPathChoiceAndAdvance`, `SpawnWisp`, `PickWispExit`), `Dust/Wisp.cs` |
