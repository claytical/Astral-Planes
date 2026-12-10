# Trapped Notes Audit (2026-12-03)

**What this is.** A note that lands inside Cosmic Dust is **trapped**: the ship must boost-carve to reach it. That is the main cost of finishing a motif, since everything else hands energy back. This doc covers:
- how notes get trapped,
- how often each motif traps them and how expensive they are to dig out,
- the levers for using trapping as a difficulty dial, including two added today.

**Companions:** `DIFFICULTY_SCALE.md`, `PUZZLE_DESIGN_GUIDE.md` (§4 carving, §6 capture), `ROLE_SHAPE_AUDIT.md`.

**Confidence.**
- The Tunnels figures come from a Monte Carlo port of the real generator (`BuildPacManTunnels`, the porous border, busyness width modulation, Ridge/BudgetedConnected territories in approximate form, and moving-wall displacement). The scratch script `trapsim*.py` is in the session scratchpad and is not checked in.
- The non-Tunnels figures are estimates: the border part is exact from the riffs, and the interior part uses a judged wall fraction.
- Nothing here has been playtested. Confirm with the `[TRAP]` logs (§5).

---

## 1. How a note gets trapped

1. **The music picks the landing cell, not the maze.** `InstrumentTrackCompositionSpawner.TryResolveSpawnDestinationCell`:
   - **column** = absStep / finalStep across the grid width;
   - **row** = the note's position within the riff's own pitch range, across the grid height.
   - Dust is ignored on purpose. Only Cosmic Blocks, the vault, other notes, ships and Stars displace a note.
2. **Flight.** The note flies from the discovery node and carves a tunnel (`CollectableArrival`, grey, budless). The tunnel regrows after the constant 3 s.
3. **The pocket stays open.** `IsRegrowBlocked` keeps any cell occupied by a collectable from regrowing. A note that landed in dust is left sealed in a one-cell pocket, and dust deflects it there.
4. **No escape, no timeout.** Notes don't carve while moving and never expire. `TickEscapeCheck` only breaks a note out when *no ship could ever reach it* (Cosmic Blocks or uncarveable dust). A trapped note therefore costs time and fuel, never the harvest.

### Structural findings
These matter more than the maze itself.

1. **The border wall trapped notes by accident.** Every maze has a porous border: the top row plus the left and right columns are dust, except a few gaps.
   - A **step-0 note** always mapped to **column 0** (on bin 0).
   - A riff's **highest pitch** always mapped to the **top row** (on every bin).
   - The bottom row has no border wall, so the lowest note never got trapped this way.
   - This put **15–53 % of all notes** in the border, depending on the motif: 35–100 % of all traps in Phase One. **Fixed by the landing inset (§4).**
2. **Border traps were mostly Bass.** On Tunnels, the first-listed role gets a Ridge (seeds at the left and right ends), and every Phase One motif lists Bass first. Column-0 traps therefore sat in the hardest dust (0.78 resistance, 4.5× carve time).
3. **Later bins bunch to the right.** For bin *b*, the column starts at b/(b+1) of the width. Bin 3 lands only in the right quarter of the map, so later harvests pile their traps there. This is unchanged.
4. **The moving wall protects.** The walled role's dust is Cosmic Blocks, which push notes aside. From the second harvest on, a 2-role motif can't trap notes in the other role's dust.

---

## 2. How the Tunnels motifs compare (simulated, 400 runs each)

- **Carve cost** is the cheapest carve route, summed over trapped notes, in filler-cell units (filler = 1, Lead ≈ 1.4, Harmony ≈ 2.4, Bass ≈ 4.5).
- **"Before"** is the old mapping; **"after"** has the landing inset on (the default since today).

| Motif | Maze (effective corridor/step) | Harvests | Notes | Trapped before | Border share before | **Trapped after** | Cost before → after |
|---|---|---|---|---|---|---|---|
| P1 Platform Zero | Boulevards (6/7) | 2 | 4 | 3.0 (75 %) | 3.0 | **0.0 (0 %)** | 13 → 0 |
| P1 Arrival | Braided Loops (4/6) | 2 | 9 | 2.0 (23 %) | 0.8 | **1.3 (15 %)** | 8 → 3 |
| P1 Space | Gentle Chambers (4/7) | 2 | 8 | 5.5 (68 %) | 3.6 | **2.0 (25 %)** | 19 → 10 |
| P1 Ascending | Long Hallways (4/5) | 3 | 16.5 | 5.9 (36 %) | 2.7 | **4.2 (25 %)** | 17 → 21 |
| P1 Adventure Awaits | Braided Existing (3/5) | 4 | 24 | 8.6 (36 %) | 3.6 | **6.9 (29 %)** | 29 → 19 |
| P1 A New Discovery | Braided Existing (3/5) | 4 | 23 | 9.6 (42 %) | 4.4 | **7.3 (31 %)** | 32 → 26 |
| SS Platform Zero Remix | Boulevards (5/6) | 6 | 28 | 7.1 (25 %) | 4.4 | **3.2 (11 %)** | 17 → 6 |
| SS Last Light Boogie | Braided Loops (4/6) | 6 | 33 | 13.5 (41 %) | 6.3 | **7.6 (23 %)** | 35 → 24 |

Switchyard was not simulated: its exact-count territories and 64/128-step riffs don't fit the scratch model. The estimate is about 14 traps per motif before the inset.

**Reading it.**
- **Before the inset, Platform Zero was trap-heavy, and all by accident.** All 4 of its notes sit on step 0 or the top pitch. **After the inset it has no traps at all**, so the opener no longer teaches carving. To teach carving on purpose, set its `trappedNoteShare01` to about 0.25–0.5 (§4).
- **After the inset, Phase One ramps cleanly.** Platform Zero 0 → Arrival 1.3 → Space 2.0 → Ascending 4.2 → Adventure 6.9 → Discovery 7.3.
- **Ascending's cost goes up even though it has fewer traps.** Its interior traps sit deeper in Long Hallways' Bass Ridge.

## 3. Other motifs (estimated, before the inset)

| Motif | Maze | Harvests | Trapped per harvest (border + interior) | Trapped per motif | Depth / hardness |
|---|---|---|---|---|---|
| Midnight Junction | Diamond Lattice | 7 | 1.1 + 0.7 | ~13 | 1-cell walls |
| Machine Room | Fat Ribbons | 4 | 1.3 + 2.6 | ~16 | **4-thick**, deep |
| Rooftop Hop | Starburst | 8 | 1.5 + 0.6 | ~17 | thin strokes |
| Phantom Strut | Wavy Currents | 8 | 1.4 + 0.9 | ~18 | 52 % filler, cheap |
| Assembly Line Shuffle | Dashed Strafes | 8 | 1.5 + 1.0 | ~20 | Groove 0.85 |
| Silhouette Ballroom | Round Clearings | 6 | 1.4 + 2.0 | ~20 | solid field, mostly Bass |
| Deja Vu Disco | Widening Orbits | 8 | 1.2 + 1.6 | ~23 | closed rings |
| Funhouse Stumble | Spiral Gates | 8 | 1.7 + 1.3 | ~24 | all mid-to-hard dust |
| **Parallax Garden** | Plus Plazas | 12 | 1.7 + 4.7 | **~77** | solid field, hard continents |

The inset removes the border column of this table, which is about 1.1–1.7 per harvest. After that, trapping is driven by the maze's wall fraction and thickness:
- the open patterns (Starburst, Dashed Strafes, Diamond Lattice) drop to roughly 0.5–1 per harvest;
- the solid fields (Boxes) and Fat Ribbons keep most of their traps.

Trapped notes per harvest is roughly flat game-wide. What separates motifs is the **harvest count** and the **depth and hardness** around each trap.

---

## 4. Levers

| Lever | Where | Effect |
|---|---|---|
| **Landing inset** *(new, default on)* | `CollectableTuning.arrivalFlight.landingAvoidsBorder` | Maps landings into columns 1…W−2 and rows 0…H−2. A border dust cell becomes a last resort. This removes the accidental border traps. |
| **Trap share** *(new)* | `MotifProfile.trappedNoteShare01` (−1 = off) | Sets the share of each burst's notes that land buried in dust:<br>• Below the share, buried notes are nudged out to the nearest open cell.<br>• Above it, open notes are nudged into the nearest dust cell.<br>• Error diffusion with a random start spreads the buried notes evenly through the burst.<br>• 0 = never trapped; 1 = always trapped (when dust is in range). |
| Trap nudge radius *(new)* | `MotifProfile.trapNudgeRadiusCells` (default 3) | How far a note may move from its musical cell. Small values keep the music→space mapping readable. |
| `BurstPlacementMode.TrappedInDustNearOrigin` | spawner call sites | Was never read; it is now wired up. It forces the share to 1, using `trapSearchRadiusCells` as the radius. No caller uses it yet; `TrackExpansionController` passes `Free`. |
| Harvests, notes per bin | `nodesPerStar`, riffs | Scales the trap count linearly. |
| Wall fraction and thickness | `MazePatternConfig` | Sets the interior trap rate and depth. |
| Resistance / filler | role profile, `genericFillRatio01` | A trap in filler costs 1×, and the hole never closes. |

**Not built (candidates):**
- **Hardness bias.** When nudging into dust, prefer the note's own role territory (on theme) or soft dust (easier).
- **Flight-tunnel hold.** Keep the arrival tunnel open until the note is caught (easier), or close it at once (harder). The hook is the `regrowDelaySeconds` argument of `CarveCellPreserveGray` in `Collectable.SpawnArrival.cs`.

**Suggested starting values (not applied):**

| Motif group | `trappedNoteShare01` |
|---|---|
| Platform Zero (P1) | 0.25 |
| Arrival / Space | leave at −1 |
| Adventure Awaits / A New Discovery | 0.35–0.4 (to pin the ramp) |
| Parallax Garden | ~0.4, to cut its extreme count |

## 5. Telemetry: `[TRAP]`

It is logged at launch (`InstrumentTrackCompositionSpawner.LogTrapLanding`) against the dust before the flight carves.

- **Per burst, always on:**
  `[TRAP] burst motif=… track=… burstId=… notes= trapped= border= avgDepth= carveCost= roles=[…]`
- **Per note, verbose only:** cell, trapped, border, role, depth, cost.
- **Depth and cost** come from `CosmicDustGenerator.TryMeasureTrap`: the cheapest 4-neighbour carve route to an open cell, capped at 12.

**Playtest checks:**
- `border=0` on every burst while the inset is on.
- On a motif with a share set, `trapped/notes` stays close to the share.
- No `OpenDoorwayTo` or note-escape fires on nudged notes.

## 6. Code

| What | Where |
|---|---|
| Inset, nudge, trap intent | `Music/InstrumentTrackCompositionSpawner.cs` (`TryResolveSpawnDestinationCell`, `EnqueueCompositionSpawns`) |
| Telemetry | same file, `LogTrapLanding` |
| Probe helpers | `Dust/CosmicDustGenerator.TrapProbe.cs` (`IsBorderCell`, `GetCellTerritoryRole`, `TryMeasureTrap`) |
| Knobs | `MotifProfile` (Trapped Notes header), `CollectableTuning.ArrivalFlightParams.landingAvoidsBorder`; `Collectable.Tuning` accessor |


---

## 7. Maze pattern tiers (2026-12-03)

> **Superseded by §8 (2026-12-06).** These figures came from a scratch Python port on a 40 × 18 grid with the Star at the centre. §8 measures the real generators in the editor. Keep this section for the method notes only.

**The question:** if note placement stays the same as Phase One, how do the other maze patterns rank for trapped notes by default?

**Method.** **Mazes.** I ported every generator in `Dust/CosmicDustMazePatterns.cs` to scratch Python:
- Boxes, CellularAutomata (hex), Rings, DrunkenStrokes (hex), Lanes, Tunnels;
- plus the porous border from `MazeTopologyService` and the star hole at the grid centre.

I ran all 45 maze assets, 60 seeds each, on a 40 × 18 grid at **neutral busyness 0.5**. At 0.5 every authored value is used unchanged, so these are the defaults.

**Notes.** Every pattern got the same placements: the six Phase One motifs' riffs, all bins 0–3, mapped with the new landing inset.

**What counts as trapped.** A note is trapped if it lands in dust, **or in an open pocket sealed off from the main open area**, since that also has to be carved into.

**Score: cells per note.** This is the average number of wall cells a ship must carve to reach a note: the share of notes trapped × the average depth.
- Dust hardness is not included. The role you carve through multiplies it: Bass ≈ 4.5×, Lead ≈ 1.4×.
- Ship width is not included. This flatters patterns with 1-cell gaps (CA, Strokes).

**Phase One anchors on this scale:**
- Boulevards 0.20
- Braided Loops 0.27
- Braided Loops Existing 0.45
- Gentle Chambers 1.03

**Tiers.** ★ marks a maze used by a shipping motif.

### Low: easier than or equal to Phase One's easy end (≤ 0.3)
| Maze | Wall | Trapped | Depth when trapped | Cells per note |
|---|---|---|---|---|
| Lanes | 16% | 7% | 1.0 | 0.07 |
| Lanes – Steep Rain | 20% | 10% | 1.0 | 0.10 |
| 6 Lanes | 24% | 14% | 1.0 | 0.14 |
| ★ Lanes – Diamond Lattice | 23% | 14% | 1.0 | 0.14 |
| ★ Lanes – Dashed Strafes | 25% | 15% | 1.0 | 0.15 |
| ★ Tunnels – Boulevards | 24% | 20% | 1.0 | 0.20 |
| Tunnels – 4x4 | 30% | 18% | 1.2 | 0.21 |
| CA – Winding Walls | 27% | 20% | 1.1 | 0.22 |
| ★ Tunnels – Long Hallways / ★ Braided Loops | 34% | 21% | 1.3 | 0.26–0.27 |
| CA – Rock Islands | 28% | 19% | 1.5 | 0.30 |
| Rings – Nested Boxes | 38% | 24% | 1.3 | 0.30 |

### Mid: the range Phase One already spans, about 0.3–1.05
| Maze | Wall | Trapped | Depth | Cells per note | Note |
|---|---|---|---|---|---|
| Strokes – Swirling Hooks | 25% | 25% | 1.2 | 0.32 | 10% of open space sealed off |
| Cellular Automata | 31% | 28% | 1.2 | 0.36 | |
| ★ Rings – Spiral Gates | 37% | 31% | 1.2 | 0.38 | |
| ★ Lanes – Wavy Currents | 28% | 32% | 1.2 | 0.38 | 14% of notes land in sealed pockets |
| Roomy Chokepoints | 36% | 28% | 1.4 | 0.39 | |
| Drunken Strokes / Many Drunken Strokes | 33–34% | 24–25% | 1.7–1.8 | 0.43–0.45 | |
| CA – Caverns | 36% | 26% | 1.6 | 0.45 | |
| ★ Tunnels – Braided Loops Existing | 44% | 35% | 1.3 | 0.45 | |
| ★ Rings – Widening Orbits | 36% | 37% | 1.3 | 0.47 | closed rings seal pockets |
| Rings – Bullseye Arena | 40% | 32% | 1.5 | 0.48 | |
| Rings – Four Doors | 38% | 30% | 1.8 | 0.54 | |
| Sparse Cellular Automata | 37% | 36% | 1.4 | 0.55 | |
| CA – Open Arena | 36% | 27% | 2.3 | 0.64 | few traps, but deep |
| Tunnels – Chambers | 62% | 43% | 1.7 | 0.74 | |
| ★ Strokes – Starburst | 35% | 51% | 1.7 | 0.90 | its spokes cut the map into sealed wedges (a third of the open space) |
| Boxes – Dungeon Rooms | 52% | 38% | 2.3 | 0.92 | |
| ★ Lanes – Fat Ribbons | 34% | 38% | 2.6 | 0.97 | |
| ★ Tunnels – Gentle Chambers | 47% | 39% | 2.6 | 1.03 | Phase One's hardest |

### High: beyond anything in Phase One (> 1.1)
| Maze | Wall | Trapped | Depth | Cells per note |
|---|---|---|---|---|
| Strokes – Long Ribbons | 40% | 46% | 2.4 | 1.19 |
| Strokes – Lightning Cracks | 41% | 58% | 2.0 | 1.20 |
| ★ Boxes – Plus Plazas | 65% | 54% | 2.5 | 1.37 |
| Strokes – Boulder Scatter (the tutorial motif's maze) | 55% | 54% | 2.5 | 1.42 |
| Tunnels – Pinhole Warren | 71% | 68% | 2.2 | 1.51 |
| ★ Boxes – Round Clearings | 62% | 57% | 3.6 | 2.12 |
| CA – Mirrored Temple | 56% | 75% | 3.1 | 2.33 |
| Chokepoints | 69% | 78% | 3.3 | 2.59 |
| Boxes – Brick Courses | 64% | 76% | 3.8 | 2.88 |
| Boxes – Diamond Lattice | 67% | 74% | 5.0 | 3.66 |
| Windows / Big Windows / Intro Windows | 76–81% | 78–79% | 5.6–6.8 | 4.4–5.4 |

### Takeaways
1. **Lanes is the gentlest family.** Its walls are 1 cell thick and run across the map, so a note is either free or one cell in. The exceptions:
   - Wavy Currents is mid, because its waves pinch off pockets.
   - Fat Ribbons is the top of mid, because its walls are 4 thick.
2. **Tunnels covers the widest range of any family**, from 0.20 to 1.5 (Boulevards to Pinhole Warren). That is why it works for Phase One.
3. **Rings and CA sit solidly mid.** Their traps are shallow (1.2–1.8 deep), but closed rings and caves seal off pockets.
4. **Strokes cuts the map up more than it fills it.** Its wall share is low, but spokes and ribbons wall off 20–40% of the open space, so notes land in sealed pockets. Starburst was judged "open field" in DIFFICULTY_SCALE; by this measure it is not.
5. **Boxes is the hard family.** Notes land in a solid field, 2.5–6.8 cells deep. Windows, Big Windows and Intro Windows are the extreme, at 4–5 cells per note. **The tutorial's Boulder Scatter is already high tier.**
6. **Busyness shifts everything.** These scores are at the default 0.5. Busier motifs get thinner tunnels, more strokes, tighter rings and fewer, smaller boxes, so they get harder. Sparse motifs get easier, which is why Phase One's real trap rates (15–31%) sit a bit below this table's Tunnels numbers.


---

## 8. Trap difficulty tiers (calibrated 2026-12-06)

**Source.** `Tools/Astral Planes/Report Motif Trap Difficulty` writes `TRAP_DIFFICULTY_TABLES.md` (regenerate it; don't hand-edit). For each motif, 30 seeds at 16:9 (40 × 18) and 21:9 (53 × 18):
- the real maze (`MazeTopologyService`) at the motif's busyness;
- real territories (`TerritoryPlanner`, extracted from the generator for this);
- a random Star cell with its hole;
- each voice's role-profile resistance;
- notes placed by `MusicalLandingMapper` plus the spawner's scan.

**How a trap is measured** (`ExtractionCostField`, which the runtime `[TRAP]` probe also uses):
- **The ship is a 2 × 2 footprint.** It is ceil(hull diameter / cell): a 0.35-radius hull on a ~0.44 cell.
  - The search moves the footprint, not single cells. Each slide costs the dust in the newly covered row or column, at 1/(1 − resistance) per cell.
  - Gaps narrower than the hull, and diagonal pinches, therefore cost real carving.
- **Main open area** = the largest open region plus the Star's.
  - Free = covered by it, or touching it.
  - Sealed pocket = open, but anywhere else.
  - Buried = in dust.

**Two layers:**
- **Layer A (geometric)** = carves per note at cell level, ignoring hardness and hull width. It is in the same units as §7 and the spec's provisional bands (0.30 / 0.60 / 1.10 / 2.50).
- **Layer B (extraction)** = weighted cost for the real hull. A Bass cell costs about 4.5. A 2-wide plow nosing into a 1-thick Bass wall costs about 9.

**Not modelled.** Carving already done, Cosmic Blocks, the vault, ship holes, and the arrival tunnel. So these are fresh-maze numbers: right for comparing motifs, pessimistic for late harvests.

### 8.1 Maze baselines (Layer A, standardized landings, busyness 0.5)
Family identity survives:

| Band | Mazes (cells per note) |
|---|---|
| ≤ 0.30 | Lanes 0.08, Steep Rain 0.12, Boulevards 0.14, 6 Lanes 0.16, 4x4 0.18, Dashed Strafes 0.18, Long Hallways 0.20, Diamond Lattice 0.20, CA Rock Islands 0.21, Braided Loops 0.23, CA Winding Walls 0.24 |
| 0.30–0.60 | Swirling Hooks 0.32, Braided Loops Existing 0.37, CA Caverns 0.40, Drunken Strokes 0.46 |
| 0.60–1.10 | Four Doors 0.62, Tunnels Chambers 0.67, Sparse CA 0.73, CA Open Arena 0.80, Cellular Automata 0.86, Gentle Chambers 0.86 |
| 1.10–2.50 | Starburst 1.27, Wavy Currents 1.27, Long Ribbons 1.31, Dungeon Rooms 1.61, Widening Orbits 1.70, Lightning Cracks 1.77, Pinhole Warren 1.79, Nested Boxes 1.98, Boulder Scatter 2.31 |
| > 2.50 | Fat Ribbons 2.68, Plus Plazas 2.84, Bullseye Arena 2.87, Spiral Gates 3.07, Roomy Chokepoints 3.53, Brick Courses 4.62, Mirrored Temple 4.84, Round Clearings 5.89, Boxes Diamond Lattice 8.24, Chokepoints 9.33, Windows family 9.6–10.8 |

Differences from §7:
- **Lanes** is even gentler. Thin walls are only one cell deep.
- **Chokepoints, Windows and Mirrored Temple** are much harsher. Their real walls are thicker than the scratch port's.
- **Pinhole Warren** is lower, at 1.79.

**Seed-dependent mazes.** The p10–p90 range spans two or more tiers for:
- Strokes, Cellular Automata, Nested Boxes, Spiral Gates, Roomy Chokepoints and Gentle Chambers.

For these, the Star position and stroke layout decide a lot. The **stable** ones are:
- Tunnels (all but Gentle Chambers), Lanes (all but Diamond Lattice and Wavy Currents), Brick Courses, Boxes – Diamond Lattice, Chokepoints and the Windows family.

### 8.2 The trap tier bands (Layer B, provisional)
Each tier has two numbers:

| Tier | **Load**: cost per note | **Severity**: p90 cost of one trapped note |
|---|---|---|
| 1 Drift | ≤ 1 | ≤ 5 (one soft-dust bite) |
| 2 Current | 1–3 | 5–10 (≈ one Bass bite, 9) |
| 3 Undertow | 3–6 | 10–20 |
| 4 Riptide | 6–12 | 20–35 |
| 5 Maelstrom | > 12 | > 35 |

**How the bands were chosen.**
- They are natural breaks in the shipping motifs at 16:9. Each tier is roughly double the one before.
- All five tiers are populated.
- They are expressed in filler units, not energy. Energy calibration waits for the `[TRAP:CATCH]` logs (Stage 5).

**Which axis decides.**
- A motif's **trap tier** is its **Load** tier.
- For **low-note motifs** (fewer than 8 expected notes, or a single bin) it is the **Severity** tier instead. With 4 notes, a trap share is noise, and one trap is the whole experience.
- The report shows both, and flags motifs where they differ by two or more tiers.

### 8.3 Shipping motifs (16:9, natural placement)

| Tier | Motifs (cost per note; p90 trap) |
|---|---|
| 1 Drift | Platform Zero Remix 0.40; 5.8 · Last Light Boogie 0.37; 9.1 · Switchyard 0.67; 8.9 · Assembly Line Shuffle 0.73; 6.7 |
| 2 Current | Arrival 1.26; 13.4 · Space 1.50; 27.3 ⚠ · Adventure Awaits 1.56; 9.1 · A New Discovery 1.56; 9.1 · Ascending 1.76; 9.1 · Phantom Strut 1.95; 5.1 · Midnight Junction 2.58; 9.3 |
| 3 Undertow | Opalite 4.75; 14.6 · Rooftop Hop 4.99; 15.1 · *Tutorial Motif 2.86; 11.0 (severity)* |
| 4 Riptide | Machine Room 6.71; 18.9 · Grand Entrance 8.07 · The View 8.15 · Curiosities 9.40 · Reminisce 9.53 · Funhouse Stumble 10.67 · Picking Up 10.69 (p90 25–30) · *Platform Zero 2.16; 27.3 (severity)* |
| 5 Maelstrom | Parallax Garden 14.34; 41.9 · Silhouette Ballroom 17.95; 42.6 |

### 8.4 Findings
1. **Hardness matters as much as geometry.** Weighted cost runs 2–8× the geometric carves, mostly through Bass.
   - In Phase One, Bass carries 53–97% of all trap cost.
   - Halving Bass resistance would move most of Phase One down a tier, with no change to the music or the maze.
2. **Phase One opens hardest per trap.** Platform Zero's rare trap (about 0.6 per playthrough) sits in the thick Bass ridge of Boulevards: 2.8 carves, median 16.6, p90 27.3. That is Riptide severity. If the opener should teach carving gently, give it a low tier target (Stage 4); that steers the trap into softer, shallower cells.
3. **Phase One is flat by load, at tier 2 throughout.** The ramp exists only in totals: 9 → 11 → 12 → 26 → 29 → 38. The guided tier targets in Stage 4 are how to put highs and lows into it.
4. **New World is uniform.** All five motifs share Nested Boxes and land at tier 4, so the phase has no mechanical contrast. It is the clearest case for per-motif targets.
5. **Space is lopsided:** tier 2 by load, tier 4 by severity. Gentle Chambers' thick Bass walls produce rare but very expensive traps.
6. **Ultrawide is harsher.** At 21:9, most motifs cost 10–60% more per note, sometimes a tier up (Phantom Strut 1.95 → 2.85; New World 8–11 → 11–15). Guided placement measures the live grid, so a tier target would correct for this automatically.
7. **The trap tier is not the Navigation score.** Boxes agree: Silhouette Ballroom is Nav 4.5 and Trap 5. Other mazes don't:
   - Rooftop Hop: Nav 1.5, Trap 3 (Starburst wedges);
   - Midnight Junction: Nav 3.0, Trap 2 (thin lattice walls);
   - Assembly Line Shuffle: Nav 2.5, Trap 1.

   Keep the trap tier a separately reported axis (DIFFICULTY_SCALE.md §3.5).

### 8.5 Setting a tier target (Stage 4, guided placement)
**Where.** `MotifProfile` → *Trapped Notes* → **Trap Difficulty Tier** (0 = off, 1–5).

**Which mode a motif runs in.** The mode is derived from the fields; nothing new is stored.

| Mode | When | What happens |
|---|---|---|
| Natural | tier 0, share −1 | Notes land where the music puts them. |
| Manual | tier 0, share ≥ 0 | The old trapped-note share nudge, unchanged. |
| Guided | tier 1–5 | A cost budget steers each note, as below. The tier overrides the share, with an Inspector warning if both are set. |

**How Guided works.**
- **One budget per motif run.** `TrapBudgetLedger` is owned by `InstrumentTrackController` and shared by every track. It is reset when the maze is generated, which covers a same-motif restart.
- **Each note asks for a cost:** target × (notes + 1) − cost so far, clamped to [0, the tier's max single cost]. A shortfall carries to the next note, on any track. That is error diffusion on cost.
- **Choosing the cell.** `TrapTargetPlacer` scores every cell within *Trap Nudge Radius* of the musical placement on the live extraction field. The score is |cost − wanted| + 0.35 × distance / radius, both in filler units. Candidates are validated in score order with the spawner's existing rules.
  - Both terms are absolute, so every tier trades cost against distance at the same rate. A budget that has fallen far behind reaches for the deepest cell in range, and higher tiers are never more reluctant to move than lower ones.
  - A nudge never raises a note's cost above the tier's max single cost. Moving to any cheaper cell is always allowed.
- **What it never does:**
  - pick an Inaccessible cell;
  - look past the radius;
  - add dust;
  - change the music.
- **When it can't hit the target.** If nothing in range fits, the note stays near its musical cell and the shortfall rolls forward. A motif can end a run under target.
- **Tuning.** Targets and caps live in `Resources/Config/Dust & Maze/Gameplay/TrapDifficultyTable` (*Astral Planes/Music/Trap Difficulty Table*). The editor report reads its bands from the same asset.

| Tier | Target cost per note | Max single cost |
|---|---|---|
| 1 Drift | 0.5 | 5 |
| 2 Current | 2 | 10 |
| 3 Undertow | 4.5 | 20 |
| 4 Riptide | 9 | 35 |
| 5 Maelstrom | 16 | 60 |

**Check before setting one.** The report's *Guided placement* table simulates every tier on each motif's own maze, with the same budget and scorer, and marks which tiers the maze can actually reach (✓). A tier the maze can't reach falls back gracefully; it is not forced.

**Fallback** means nothing within the radius could serve the budget: the wanted cost lies outside the range of costs on offer. Single-note costs are lumpy (0, then a whole carve), so missing one note's exact wanted cost is normal; error diffusion absorbs it.

**Which tiers each motif can reach** (report of 2026-12-07, 16:9, nudge radius 3, 30 seeds). ✓ means the guided run grades at that tier: by load, or by severity for low-note motifs (marked *sev*). The range is cost per note from T1 to T5, against Natural.

| Motif | Maze family | Natural | Reachable tiers | T1 → T5 cost/note |
|---|---|---|---|---|
| Tutorial Motif *(sev)* | Strokes – Boulder Scatter | 3 | 2 | 1.4 → 5.7 |
| Platform Zero *(sev)* | Tunnels – Boulevards | 4 | 3–4 | 0.5 → 4.0 |
| Ascending, Arrival, Adventure Awaits, A New Discovery | Tunnels – Braided Loops / Long Hallways | 2 | **1–4** | 0.5 → 7–10 |
| Space | Tunnels – Gentle Chambers | 2 | 1–3 (1–4 at 21:9) | 0.5 → 6.6 |
| Switchyard | Tunnels – Long Hallways | 1 | 1–2 | 0.5 → 2.9 |
| Last Light Boogie | Tunnels – Braided Loops | 1 | 1–2 (1–3 at 21:9) | 0.4 → 3.1 |
| Platform Zero Remix | Tunnels – Boulevards | 1 | 1–3 | 0.5 → 3.0 |
| Assembly Line Shuffle | Lanes – Dashed Strafes | 1 | 1–3 | 0.5 → 4.7 |
| Phantom Strut | Lanes – Wavy Currents | 2 | 2–3 | 1.1 → 5.2 |
| Midnight Junction | Lanes – Diamond Lattice | 2 | 2–3 | 1.9 → 4.5 |
| Rooftop Hop | Strokes – Starburst | 3 | 3–4 | 3.5 → 8.2 |
| Opalite | Rings – Widening Orbits | 3 | 2–4 | 2.2 → 9.4 |
| Machine Room | Lanes – Fat Ribbons | 4 | 3–4 (4–5 at 21:9) | 4.3 → 10.9 |
| Curiosities, Picking Up, Grand Entrance, The View, Reminisce | Nested Boxes | 4 | 4–5 | 4.7–6.3 → 12–14 |
| Funhouse Stumble | Rings – Spiral Gates | 4 | 4–5 | 7.0 → 13.5 |
| Parallax Garden | Boxes – Plus Plazas | 5 | 4–5 | 5.6 → 15.9 |
| Silhouette Ballroom | Boxes – Round Clearings | 5 | 5 | 11.0 → 17.5 |

**What this means for authoring.**
- **Guided placement shifts a motif about two tiers around its Natural tier, not five.** Within radius 3, the maze still sets the floor and the ceiling.
- **Phase One is the most flexible phase.** Four motifs reach T1–T4, so a per-motif ramp (for example T1 → T2 → T2 → T3 → T4) is achievable without touching the music.
- **Platform Zero can't be made gentle by tier.** Its notes sit in the Bass ridge, and nothing softer is within 3 cells. Its floor is T3 by severity. The levers are a larger nudge radius for that motif or softer Bass.
- **New World can be given contrast only upward** (T4 or T5). Nested Boxes leaves nothing cheap near the music, so T1–T3 collapse to about 5–8 per note.
- **Somnambulist Station and the thin Lanes mazes top out at T2–T3.** Their walls are thin, so there is no deep dust to steer into. Machine Room's Fat Ribbons are the exception and reach T4.
- **Ultrawide shifts every motif's range up by roughly half a tier.** Guided runs measure the live grid, so a target set at 16:9 lands closer at 21:9 than Natural does.
- **Fallback at the top reachable tier and beyond is 80–100%.** That is the budget saying the maze can't go deeper; it doesn't indicate an error.

**`[TRAP]` burst line.** It now ends in `mode=`. Guided bursts add:
- `tier=`;
- `wanted=` / `decided=`: this burst's cost sums;
- `fallback=n/notes`;
- `target=` / `achieved=`: the run so far.

**Authored tiers (Stage 6, 2026-12-07).** Phase One ramps with its Phase Library order.

| # | Motif | Natural | Tier | Expected (16:9 report) |
|---|---|---|---|---|
| 1 | Platform Zero | 2 by load, 4 by severity | 1 Drift | 0.48 per note; grades 2 by severity, the floor its Bass ridge allows |
| 2 | Ascending | 2 | 1 Drift | 0.49 per note |
| 3 | Arrival | 2 | 2 Current | 2.01 |
| 4 | Space | 2 | 2 Current | 1.94 (Space reaches T3 at most at 16:9) |
| 5 | Adventure Awaits | 2 | 3 Undertow | 4.45 |
| 6 | A New Discovery | 2 | 4 Riptide | 7.59 |

- Six motifs over four reachable tiers, so two pairs share a tier. T5 grades 4 everywhere in Phase One.
- No other phase has a tier set.

### 8.6 Telemetry (Stage 5)
All of it is observation only: nothing changes placement, dust or energy.

| Line | When | Fields |
|---|---|---|
| `[TRAP] burst` | Last note of a burst launches | Existing fields, then `moved=` (notes moved off their musical cell), `avgDisp=`, `maxDisp=`, `mode=`. Guided bursts add `tier= wanted= decided= fallback= target= achieved= runNotes= runFallbacks=`. |
| `[TRAP]` per note | Each launch (verbose) | Existing fields plus `musical= final= disp= costDecide= costLaunch=`, and `wanted= fallback=` when Guided. |
| `[TRAP:SETTLE]` | Every note of a burst has been sampled after regrow (landing + `regrowDelaySeconds` + 1 s), caught first, or destroyed | `predTrapped=` / `trapped=` (launch prediction vs settled state), `sealed=`, `becameFree=` / `becameTrapped=`, `predCost=` / `cost=`, `caughtBeforeSettle=`. |
| `[TRAP:CATCH]` | Each catch (verbose) | Predicted and settled kind and cost, `sinceLand=`, the ship, its energy spent by source since its previous catch (`Boost PlowCarve HullChip BoostContact Bomb Other`), `carveRefund=`, `carveSpend=`. |
| `[TRAP:RUN]` | When the next maze is generated (one line per motif run) | Totals, energy spent by source over the run, and `caughtTrappedNoCarve=`. |

`caughtTrappedNoCarve=` counts notes that were still trapped after regrow but were caught with no carve spend since that ship's previous catch.
- If that number is a large share of `caughtTrapped`, one-cell pockets beside open space are touchable without carving, and the model overcounts traps (§8.7).
- It's a heuristic: the ship's spend since its *previous* catch could include carving toward a different note.

**Profiler markers:** `Trap.FieldBuild` (the extraction field, at most once per frame) and `Trap.Place` (each note's placement, including the guided scoring).

### 8.7 First trap playtest and the settled model (2026-12-07)
One playthrough of the Tutorial and Phase One, with Phase One authored at tiers 1, 1, 2, 2, 3, 4. Verbose logging was off.

**Findings.**
1. **About 80% of predicted traps disappeared once the dust regrew.** Across Phase One, 40 notes were trapped at launch (163 cost) and 9 after regrowth (32 cost).
   - Not one note was still buried after regrowth. Every surviving trap was a pocket.
   - Cause: the arrival flight carves the landing cell, and the landed note holds it open (`RegisterOccupant`). A note placed 1 deep becomes a notch beside the corridor, which is free; a deeper note becomes a pocket one carve shallower.
2. **7 of 11 notes still trapped after regrowth were caught with no carve spend since the ship's previous catch.** That suggests pockets are often touchable (see the open questions below).
3. **Plow-carve energy did not follow the tiers.** Per run it was 40.9 (T1), 32.8 and 23.2 (T2), 28.2 (T3), 21.5 (T4).
4. **Guided placement fell short live and then saturated.** Adventure Awaits reached 2.87 against a target of 4.5, and A New Discovery 4.50 against 9. Every note then asked for the maximum and counted as a fallback.

**Change: the settled model.** `ExtractionCostField.SampleSettled` treats the landing cell as open. A note costs the cheapest ship position covering one of its neighbours, and is free when a neighbour is in the main open area. It is never more than the old sample, and one carve shallower or free otherwise. It is used by:
- guided placement, both its scoring and the cost it books;
- the `[TRAP]` prediction, so `[TRAP:SETTLE]` now checks like against like;
- every number in the report.

`[TRAP]` keeps the old dust-included figure as `rawCost=`, and the report keeps it as *Raw cost/note*. `buried=` now counts notes that landed in dust.

**Consequence: the bands in §8.2 and the tier table are now in old-model units and must be recalibrated** from a fresh report run. Phase One's tiers (§8.5) should be rechecked against it.

**Change 2: intentional traps are sealed in** (same day, at the designer's request: "dust should regrow around landed notes if they're supposed to be trapped").
- **Which notes.** Notes placed as traps on purpose, where the landing cell is still dust:
  - every Guided note;
  - a Trapped Note Share "want".

  Natural notes are unchanged: their landing cell is held open, as before.
- **How.**
  - The arrival flight carves nothing: the note flies over the dust (notes draw above it) and lands straight into its landing cell's dust.
    - The first version carved the tunnel and skipped only the landing cell. That left an open corridor back to the ship for about 3 s, and in play every trap note was caught through it before it sealed.
  - The note is held Kinematic inside that dust so physics can't push it out, and it doesn't move.
  - When its cell is carved open, by a ship or by the escape guarantee, it turns Dynamic and behaves normally. Catching it also releases it.
- **Code.**
  - `Collectable.SealInDustOnLanding`, set by the spawner per launch;
  - `TickSealedInDust` / `ReleaseSeal`;
  - `ExtractionCostField.SampleLanding`: a sealed note costs the full route, any other note the settled cost.
- **What uses which model.** Guided scoring, booked cost and the `[TRAP]` prediction all use `SampleLanding`. The report's Guided table and achievable range assume sealing; its Natural columns use the settled model.
- **Logs.** The `[TRAP]` burst line gains `sealedIn=`. Per-note lines gain `sealIn=`.
- **Bands.** With sealing, a guided note's cost is the dust-included cost the 12-06 bands were calibrated in, so the bands and Phase One's tiers should hold for guided motifs. Natural motifs now grade lower, because their traps are shallower in play. Confirm on the next report run.

**Playtest 3 (2026-12-07, solo; Adventure Awaits and A New Discovery).** Every planned trap sealed: no `lost` lines, and `[TRAP:SETTLE]` matched its prediction. Plow-carve energy in Adventure Awaits rose from 28.2 to 51.9.

The designer's report was that the logs overstated it:
- Lead notes, sealed 3 cells deep on average, felt trapped.
- **Bass notes, sealed 1 deep, did not.** They could be grabbed from the corridor without plowing, because the ship's and the note's catch circles overlap across one dust cell.
- The ship ran out of energy on A New Discovery (tier 4, 9 of 10 notes were fallbacks).

**Change 3: a sealed note can't be caught until its cell is dug out.**
- While sealed, its pickup trigger is off. `ReleaseSeal` turns it back on, and because a ship that has just dug the cell out is still overlapping it, the catch happens at once.
- A trap then costs what the model charges (the full route into the note's own cell), so the bands need no change.

**Fixes.**
- An arrival flight never carves a cell holding a landed note, so it can't free a sealed neighbour. One trap had been freed 0.2 s after landing.
- The catch records whether the note's cell still held dust at that moment: `throughDust=` on `[TRAP:CATCH]` and `caughtThroughDust=` on `[TRAP:RUN]`. Expect 0.

**Change 4: sealed traps must read as trapped (enclosure, padding, dust shell).** Playtest 12-07, Adventure Awaits: a note sealed in a thin strip of dust (about 3 cells across) looked like a token hanging over leftover dust, not like a note inside a wall.
- **Enclosure.** A note is sealed only if at least `TrapDifficultyTable.minEnclosedSides` (3) of its cell's 4 sides are dust, wall or grid edge (`TrapEnclosure`).
- **Padding.** When a cell falls short, its open interior sides are padded with generic filler dust. The cheapest side (the lowest-cost route out) stays open as the way in. Pads go only on cells the maze never filled, which means no imprint, no border, no Star, ship or keep-clear pocket, no note, vault or block, and no other trap's way in. They grow in at landing over `voidDustGrowInSeconds`. Once carved they are a permanent clear and never regrow. A cell that can't be enclosed even with padding is not sealed: the note lands as an ordinary note (`encloseFailed=` on `[TRAP]`).
- **Spec relaxation, decided by the user on 2026-12-07.** Padding knowingly relaxes the plan's "do not generate additional dust" rule. It applies only around intentional trap notes and only with filler, so role territories and harvest supply are unchanged. Ordinary dust is never a ship reachability wall, so accessibility rules are untouched.
- **Shell.** While a note is sealed, its cell's dust shows a crust (`CosmicDust.TrapShell.cs`, `CollectableTuning.trapShell`): the core grain is held packed and the colour is tinted toward the note's role colour, always darkened. Brightness means "ripe star food", so the crust never reaches full brightness. The shell clears when the cell is dug out.
- **Telemetry.**
  - `[TRAP:SEAL] padded n=k of m`;
  - `[TRAP]` burst `padPlanned= encloseFailed=`;
  - `[TRAP:RUN] sealedLanded= padded=k/m`.
- **Editor report.** The Guided table adds *Pads/trap* and *Unsealed* columns, and guided, manual and achievable sampling apply the same enclosure rule.

**Change 5: a bubble around the sealed note.** Playtest 12-07, Adventure Awaits, a 2-wide column. The note sat between filler dust at (3,7) and Bass dust at (4,7), and the filler's particles and the note's black contrast disc overlapped. The note read as if it were on (3,7), not on its own cell. While a note is sealed, the 8 dust cells around it now draw their particles pushed away from it by `CollectableTuning.trapShell.bubblePushCells` (0.3 of a cell, eased over `bubbleEaseSeconds`), which opens a clear bubble around the note. The change is visual only: the particle transform moves, while colliders, grid cells and carving stay where they are (`CosmicDust.TrapBubble.cs`, and the registry in `CosmicDustGenerator.TrapPad.cs`). Pushes from neighbouring sealed notes add up, capped at one push. The bubble is re-applied when a neighbour regrows or a pad grows in, and closes when the note is released.

**Change 6: box sealed traps in on all four sides.** Playtest 12-07, Adventure Awaits. Of 6 resting notes, only 1 read as trapped and 1 as correctly bubbled. The other 5 each showed an open side (top, left, right or below). Change 4 deliberately kept the cheapest side open as the way in, and the bubble made that gap look wider.
- **Padding.** Pads now go up to `TrapDifficultyTable.targetEnclosedSides` (4), costliest side first, so the cheapest side is padded last. `minEnclosedSides` (3) remains the floor for sealing at all. A side stays open only when it can't be padded.
- **Stars (2026-12-10, STAR_NODE_MOTION_AUDIT S14).** Pads are also vetoed within body + 1 cell of any live Star and within 1 cell of an entering Star's target (`PadVeto.Star`). Stars never spawn on or beside a sealed trap (`CosmicDustGenerator.IsTrapCell`).
- **Cost.** Padding the cheapest side shut is booked as one extra filler carve (`padCostBump`, decided cost and `[TRAP]` prediction; the report does the same).
- **Diagnostics.** `[TRAP:SEAL] padded … refused=[cell:reason]` and `[TRAP:SEAL] open sides=k cell=… (cell:reason)` name why a side stayed open. The reasons are mazeCell, claim, keepClear, note, ship, spawnGrid, border, trapExit and growing.

**Change 7: trap dust is bright.**
- **What the playtest showed.** Playtest 12-07: some correctly placed trap dust still read as gray or darkened. Two effects caused it. The legibility rule darkens role dust that hasn't bloomed. And the pads and the crust were plain filler or darkened.
- **The ring.** The 8 cells around a sealed note, pads included, now show their role colour at full brightness: the cell's own role, else its hidden-role hint, else the colour of the dust the note is sealed in, else the note's colour. They get no bud and no flower (`CosmicDust.SetTrapHighlight`, driven by the bubble registry).
- **The sealed cell.** Its crust is also its bright role colour (`trapShell.crustTint01` = 1).
- **Display only.** Role, bloom, star food and drain are unchanged. Cosmic Blocks and doorway cells keep their own look.
- **Pads.** A pad's grow-in fade is stopped when the highlight turns on, so the pad doesn't settle back to gray.
- **Unpublished prefab fix.** Separately, the `Cosmic Potential.prefab` haze emitter had its arc set to Burst Spread with spread 1, which spawned every particle at the circle's right edge. That shifted every dust cloud right of its cell. The arc is now Random with spread 0. This prefab change has not been committed yet.

**Change 8: trap notes land dead centre, and invisible solid cells are repaired.** Playtest 12-07 found one trap still off.
- **The note sat nearly on top of the neighbouring cell (20,7).** Burst notes land with up to `spawnJitterRadius` (0.25 world units) of random offset, which can carry a sealed note most of the way toward a neighbour. Sealed notes now get no jitter.
- **The blocking cell above it was gray with zero scale.** It was solid and colliding, but its visual had collapsed to nothing. The cause hasn't been found. Any solid cell around a sealed note that shows a zero-scale visual with no grow-in running now logs `[TRAP:PAD] invisible solid dust cell=… context=… pad= imprint= role=` and has its grow-in visuals re-run. The check runs on every bubble refresh, and at grow-in plus 0.5 s for each pad.

**Still open:** A New Discovery at tier 4 is not reachable in a live, partly dug maze, and drained the ship's energy. Change 3 makes each trap cost more in real carving, so replay before deciding its tier.

### 8.8 Open questions for playtest
- **Can a ship grab a note in a one-cell pocket that borders open space without carving?**
  - The landing cell itself stays open (`IsRegrowBlocked`), so the note may be touchable from the corridor.
  - The model assumes not, which matches the spec's "a buried note needs carving".
  - If play says otherwise, 1-thick walls stop trapping, and most of Phase One's traps disappear.
  - Read `caughtTrappedNoCarve` against `caughtTrapped` in `[TRAP:RUN]` (§8.6).
- **Does a sealed note stay put and read as trapped?** Watch for notes popping out of dust, notes hidden under dust art, and a sealed cell later turned into a Cosmic Block (the escape guarantee should open it).
- **Is the 2 × 2 hull right for every ship?** The runtime uses the widest live hull. The editor assumes the default 0.35 radius.
