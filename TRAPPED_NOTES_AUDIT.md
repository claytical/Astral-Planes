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
