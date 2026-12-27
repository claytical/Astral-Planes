# Motif Difficulty Scale (2026-11-30)

*Last checked against code, assets and `docs/systems/`: 2026-12-26 (d06ec808 + working tree).*

> **2026-12-26 re-score.** Work and Pressure were recomputed by formula from today's assets: capture-window tiers, Star personalities, and fewer harvests on Phantom Strut (6), Midnight Junction (6) and Silhouette Ballroom (4). Navigation and Territory are judged scores and weren't changed. **Midnight Junction and Silhouette Ballroom have no composite** until someone judges their new mazes. Notes per bin are the 2026-11-30 counts.
>
> In the Phase Library today: Funhouse Stumble, Midnight Junction, Phantom Strut and Silhouette Ballroom. The other scored motifs exist but aren't reachable in play.

**What this is:** a 1–5 difficulty rating for every shipping motif. It is built from four axes:
- the maze pattern,
- the role shapes (territories, and the walls they become),
- the harvest work, and
- execution pressure, which now includes tempo-scaled collectable speed.

**Companions:** [PUZZLE_DESIGN_GUIDE.md](PUZZLE_DESIGN_GUIDE.md) (the layers and the solution count); current system reference in [mazes-territory.md](../systems/mazes-territory.md), [traps.md](../systems/traps.md), [stars.md](../systems/stars.md) and [collectables.md](../systems/collectables.md); history in [ROLE_SHAPE_AUDIT.md](../audits/ROLE_SHAPE_AUDIT.md) and [MAZE_VAULT_AUDIT.md](../audits/MAZE_VAULT_AUDIT.md).

**Confidence:**
- Every number marked *computed* was read from asset YAML on 2026-11-30 (scratch script `motifdump.py` / `score.py`, not checked in).
- The Navigation and Territory scores are **judged** against the rubric below. Check them with `[MAZE:DIAG]` / `[MAZE:TERRITORY]` in a playtest.
- Territories are BudgetedConnected growths, not Voronoi fragments. Since 2026-12-07 that is the only strategy; the `territoryStrategy` field is gone from the code (some assets keep a stale key until they are next saved).
- Nothing scored here has been playtested. Ascending, the Standard reference, has been, but isn't scored.

> **2026-12-08 wall check.** A port of the Tunnels generator showed rooms are spread evenly across the grid, so real walls are thicker than step − width (Boulevards 2 / 1–2, Long Hallways 1–2 / 3, Braided Loops 3–4 / 3). The wording below is corrected; the Navigation scores were judged on the old figures and have **not** been re-scored.

> **2026-12-04 naming note.** "Platform Zero" in this doc is the 175 bpm Somnambulist Station motif, since renamed `Somnambulist Station/Platform Zero Remix.asset`. The motif now called Platform Zero is a separate, smaller Phase One motif that isn't scored here. Fuel cost per motif is in [ENERGY_AUDIT.md](../audits/ENERGY_AUDIT.md).

---

## 1. The scale

| Tier | Name | Composite | Motifs |
|---|---|---|---|
| **1** | Drift | < 2.0 | *(empty since 12-01; Platform Zero was here at 1.81)* |
| **2** | Current | 2.0 – 2.7 | Platform Zero, Phantom Strut, Rooftop Hop, Switchyard, Last Light Boogie, Assembly Line Shuffle |
| **3** | Undertow | 2.7 – 3.4 | Machine Room, Deja Vu Disco (`Opalite.asset`), Funhouse Stumble |
| – | Not re-judged | – | Midnight Junction (was 2), Silhouette Ballroom (was 3) |
| **4** | Riptide | 3.4 – 4.0 | *(empty: see §5)* |
| **5** | Maelstrom | ≥ 4.0 | Parallax Garden |

> **2026-12-01 re-score (est.).** Platform Zero's motif filler went from 0.57 to **0**, so the Boulevards floor of 10% applies and the walls stop being a sieve. Lead now grows one large territory first. Its Nav goes 1.0 → **1.5** and its Terr 2.0 → **2.5**, so the composite goes 1.81 → **2.08**. That moves it into **tier 2 and leaves tier 1 empty**. It is still the lowest-scoring motif. Every motif also became slightly harsher on failure: a failed attempt now wilts the role's flowers (PUZZLE_DESIGN_GUIDE.md §6). This is not scored yet.

> **2026-12-03: trapped notes.** [TRAPPED_NOTES_AUDIT.md](../audits/TRAPPED_NOTES_AUDIT.md) counts how many notes each motif buries in dust. These traps are the main carving cost, and the axes below don't score them directly. Until today, 15–53 % of every motif's notes landed in the border wall by accident (step 0 → left column, top pitch → top row). That is now off by default (`landingAvoidsBorder`), so every motif got somewhat easier, and Phase One Platform Zero has no traps left. `MotifProfile.trappedNoteShare01` is the new per-motif dial. The Pressure and Work scores have not been re-scored for this.

**Composite** = 0.30 × Navigation + 0.25 × Territory + 0.25 × Work + 0.20 × Pressure. Each axis runs from 1 to 5.

Maze and role shape (Navigation + Territory) carry 55% of the weight because they are the puzzle. Pressure carries the least because it measures reflexes, not planning.

## 2. Ranked table

| # | Motif | Planet | Maze | **Comp** | Nav | Terr | Work | Press | Character |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Platform Zero (Remix) | Somnambulist | Tunnels – Boulevards | **2.22** | 1.5 | 2.5 | 1.2 | 4.2 | Easy puzzle, twitchy hands |
| 2 | Phantom Strut | Tranceway | Lanes – Wavy Currents | **2.30** | 2.0 | 2.0 | 2.5 | 2.9 | Leaky lanes, hopping Stars |
| 3 | Rooftop Hop | Fugue Frontier | Strokes – Starburst | **2.39** | 1.5 | 2.0 | 2.9 | 3.5 | Open field, fast notes |
| 4 | Switchyard | Somnambulist | Tunnels – Long Hallways | **2.40** | 2.5 | 2.5 | 1.6 | 3.2 | Hallways, Stars that back away |
| 5 | Last Light Boogie | Somnambulist | Tunnels – Braided Loops | **2.53** | 3.0 | 3.0 | 1.9 | 2.0 | Real maze, no rush |
| 6 | Assembly Line Shuffle | Tranceway | Lanes – Dashed Strafes | **2.53** | 2.5 | 2.5 | 3.5 | 1.3 | Heavy load, relaxed pace |
| 7 | Machine Room | Tranceway | Lanes – Fat Ribbons | **2.76** | 3.0 | 3.0 | 2.3 | 2.7 | Thick walls, fastest notes |
| 8 | Deja Vu Disco | Reverie Cluster | Rings – Widening Orbits | **3.10** | 3.5 | 3.0 | 3.4 | 2.3 | Concentric walls, 5 wedges |
| 9 | Funhouse Stumble | Reverie Cluster | Rings – Spiral Gates | **3.29** | 3.5 | 3.5 | 3.2 | 2.8 | Spiral gates, trapped start |
| 10 | Parallax Garden | Hypnagogic Array | Boxes – Plus Plazas | **4.42** | 4.0 | 5.0 | 5.0 | 3.6 | Hard-dust continent, 12 harvests |
| – | Midnight Junction | Tranceway | CA – Winding Walls | – | ? | ? | 1.5 | 3.2 | Light load, hopping Stars |
| – | Silhouette Ballroom | Hypnagogic Array | CA – Caverns | – | ? | ? | 1.2 | 1.5 | Slow and short; hard dust |

Tutorial Motif is not scored. It has 1 role and `nodesPerStar` 2, so it sits below tier 1 by construction.

**Not scored yet:** Platform Zero (137 bpm), the Phase One motifs (Ascending, Arrival, Space, Adventure Awaits, A New Discovery), Building, and the New World motifs (Curiosities, Picking Up, Grand Entrance, The View, Reminisce). They appear only in the trap tables (§3.5) and the energy report. For a qualitative reading of each Phase One motif by ship and play style, see [PUZZLE_DESIGN_GUIDE.md §12](PUZZLE_DESIGN_GUIDE.md#12-phase-one-how-each-motif-changes-the-challenge-2026-12-13).

**Not an axis: strategy.** This scale doesn't measure how much role choice matters. [STRATEGY_AUDIT.md](../audits/STRATEGY_AUDIT.md) scores that for every motif (2026-12-16). It also found that Parallax Garden's 9 notes per bin looks like an unfolded count (about 5 flowers once its 64-step riffs fold into the 32-step loop), so its Work score is probably too high.

---

## 3. The four axes

### 3.1 Navigation: the maze pattern (judged, 1–5)
This axis measures how much the walls constrain movement before any role walls off.

It weighs four things:
- **open fraction**: is the map corridors in dust, or dust with clearings?
- **wall thickness to cross**: the number of cells to carve through to make a shortcut;
- **doors and loops**: gaps, braid and connectors;
- **filler leak**: `max(genericFillRatio01, minGenericFillRatio01)`. Cleared filler never regrows, so the maze dissolves as you play.

| Maze | Score | Why |
|---|---|---|
| Tunnels – Boulevards | 1.5 *(was 1.0)* | Walls 1–2 cells thick (2 between room columns) and 5-wide corridors. Filler is now **10%** (the pattern floor; Platform Zero's motif value is 0 since 12-01, after a spell at 0.57). Walls are thin but no longer a sieve. |
| Strokes – Starburst | 1.5 | Mostly open space; 9 thin radiating strokes (dilate 0.2); 12% filler. |
| Lanes – Wavy Currents | 2.0 | Lanes 2 thick with no gaps, but **52% filler** leaks them. |
| Tunnels – Long Hallways | 2.5 | Walls 1–2 thick across, 3 between room rows; corridors 4 wide; 24 rooms. Braid 0.1 means long detours; 33% filler offsets it. |
| Lanes – Dashed Strafes | 2.5 | Lanes 2 thick with a 4-cell gap every 12: built-in doors. |
| Tunnels – Braided Loops | 3.0 | **Walls 3–4 thick** (no free shortcuts) and corridors 4 wide. Braid 0.8 gives about 5 routes per room pair. |
| Lanes – Diamond Lattice *(not used by any motif now)* | 3.0 | Cross-hatched walls, 1 thick, form closed diamond cells; 3-cell doors every 10. No filler. |
| Lanes – Fat Ribbons | 3.0 | Lanes 10 wide are free along their axis, but crossing one means carving **4 cells**. No gaps. |
| Rings – Widening Orbits | 3.5 | Closed concentric rings with **no gaps**, thicker toward the edge. Every move inward or outward is a carve. |
| Rings – Spiral Gates | 3.5 | Rings 2 thick, each with one 4-wide gate twisted 35°, forcing a spiral route. |
| Boxes – Plus Plazas | 4.0 | A solid field with 4 plus-shaped 9×9 plazas; 50% connector chance. |
| Boxes – Round Clearings *(not used by any motif now)* | 4.5 | A solid field with 6 round 7×7 clearings and **no connectors**. Almost all movement is carving. |
| CA – Winding Walls, CA – Caverns, Boxes – Windows | ? | Not judged yet (Midnight Junction, Silhouette Ballroom, Building). |

> **Trap check (2026-12-03, TRAPPED_NOTES_AUDIT.md §7).** These Navigation scores measure how much the walls block movement. They are not a measure of buried notes. Two of them understate how often notes get trapped:
> - **Strokes – Starburst (1.5):** its spokes seal off about a third of the open space into wedges, so it lands mid-high, at 0.90 cells per note.
> - **Lanes – Wavy Currents (2.0):** its waves pinch off pockets that catch 14 % of notes.
>
> For comparison, Lanes – Diamond Lattice and Lanes – Dashed Strafes are the gentlest shipping mazes, and Boxes – Round Clearings is the harshest (2.1 cells per note).

### 3.2 Territory: role shapes (judged, 1–5)
This axis measures how hard it is to find, carve and live with each role's dust. It weighs three things:
- **Legibility.** Rings wedges (one sector per role around the Star) read best. Continent and Island are one region. Archipelago is scattered. Ridge splits Bass to the two far ends of the long axis.
- **Who owns the bulk.** Under BudgetedConnected, a role's cell share is `lerp(densityShareFloor01, 1, density weight)`, so the note-heaviest role owns the most map. It is easy when that role is soft (Lead 0.25–0.3) and hard when it is Bass (0.78) or Groove (0.55–0.85).
- **Closure.** Every harvest walls the role just harvested: when its ring lands, that role's dust becomes Cosmic Blocks and the previous wall reverts (see [dust-grid.md](../systems/dust-grid.md)). In a solid field (Boxes) or behind thick walls (Fat Ribbons, Braided Loops), a large completed territory cuts the map apart. In open or leaky mazes it hardly matters.

| Motif | Shapes (computed density weight) | Score | Why |
|---|---|---|---|
| Platform Zero | Bass Ridge, Lead Continent (1.0, grows first), Harmony Archipelago, Rhythm Island | 2.5 *(was 2.0)* | Soft Lead owns about 37% of the walls as one large region. Walling it after a harvest reshapes most of the map, now that filler no longer leaks it. Hard Bass sits at the far ends. |
| Rooftop Hop | All Archipelago on strokes; Lead largest (0.81) | 2.0 | Soft majority; blocks on thin strokes barely close anything. |
| Phantom Strut | All Archipelago; Lead largest (0.69) | 2.0 | Filler sits outside cores, so walls stay leaky. Groove (0.85) is a mid-sized share. |
| Switchyard | **Exact-count**, about 18 cells per voice (8 voices) | 2.5 | Compact discs scattered across the map; small blocks; lots of hunting. |
| Assembly Line Shuffle | All Archipelago; Lead 1.0, Groove (0.85 resist) 0.31 | 2.5 | Soft majority, but a Groove share of the hardest dust. |
| Midnight Junction *(old maze)* | All Archipelago; Lead largest (0.74) | 2.5 | Each completion seals some lattice cells. |
| Last Light Boogie | Bass Ridge, Lead Continent (0.74), Harmony Archipelago, Rhythm Island | 3.0 | Like Platform Zero, but with 3–4-thick walls: Lead's completion walls off real corridors. |
| Machine Room | Bass **authored** Archipelago ×6, radius 7; others Archipelago | 3.0 | Six Bass outposts on 4-thick ribbons; blocked ribbons become absolute walls. |
| Deja Vu Disco | 5 wedges; Lead 1.0, Groove 0.34, Rhythm 0.17 | 3.0 | The most legible layout, but crossing a wedge boundary means cutting closed rings. |
| Funhouse Stumble | 4 wedges, nearly equal (0.48–0.52) | 3.5 | Every wedge is mid-to-hard dust (0.475–0.78) with no soft role to lean on. A wedge completion locks its gates. |
| Silhouette Ballroom *(old maze)* | 3 roles; **Bass largest (0.63)** in a solid field | 4.0 | The hardest dust is most of the map, and completing Bass isolates the clearings. |
| Parallax Garden | **Bass Continent (0.72) + Groove Continent (0.67)**, Harmony Island, Rhythm Archipelago | 5.0 | Two hard continents fill a solid field. Closure after either one reshapes the whole map. |

### 3.3 Work: harvest effort (computed, 1–5)
```
work = nodesPerStar × mean over roles ( avg notes per bin ÷ (1 − carveResistance) )
score = 1 + 4 · ln(work / 45) / ln(310 / 45)        (log scale, clamped 1–5)
```
Each zap needs one bloomed cell of the role, and carve time grows as 1/(1 − resistance), so the formula estimates total carve effort. It uses the mean over roles, not the cheapest route. Players who skip hard roles do better than this.

| Motif | N | Roles | Zaps/bin | Work | Score |
|---|---|---|---|---|---|
| Platform Zero | 6 | 4 | 4.1 | 49 | 1.2 |
| Switchyard | 5 | 5 | 5.0 | 59 | 1.6 |
| Midnight Junction | 6 | 4 | 4.4 | 57 | 1.5 |
| Last Light Boogie | 6 | 4 | 5.1 | 70 | 1.9 |
| Silhouette Ballroom | 4 | 3 | 4.3 | 50 | 1.2 |
| Machine Room | 4 | 4 | 10.0 | 85 | 2.3 |
| Rooftop Hop | 8 | 4 | 5.8 | 115 | 2.9 |
| Phantom Strut | 6 | 4 | 4.9 | 94 | 2.5 |
| Funhouse Stumble | 8 | 4 | 5.5 | 132 | 3.2 |
| Deja Vu Disco | 8 | 5 | 5.9 | 140 | 3.4 |
| Assembly Line Shuffle | 8 | 4 | 6.4 | 153 | 3.5 |
| Parallax Garden | **12** | 4 | **9.0** | **304** | 5.0 |

Groove at 0.85 resistance costs 6.7× per note. That is what lifts Rooftop Hop, Phantom Strut, Assembly Line Shuffle and Deja Vu Disco, even though their Groove note counts are small.

### 3.4 Pressure: execution (computed, 1–5)
Pressure is the mean of three sub-scores, plus 0.5 for a vehicle trap:

| Sub-score | Formula | Range |
|---|---|---|
| **Capture window** | `MotifProfile.captureWindow` tier: Onboarding 1, Gentle 2, Standard 3, Challenging 4, Mastery 5 | See §3.4a |
| **Star** | By personality ([STAR_GAMEPLAY_AUDIT.md](../audits/STAR_GAMEPLAY_AUDIT.md) §4): Curious 0.5, Default Star Behavior (Wanderer, was Drifting) 1, Nester 1.5, Patroller 2, Beat Dancer 2.5, Fast (Wanderer) 3, Teaser 3, Skittish 3.5, Quick (Wanderer) 5; Burrower by speed (≈1) plus a terrain effect. A motif's `starPersonalities` mix scores as the weighted mean. | New personalities are starting values until playtested |
| **Collectable speed** | tempo × note-weighted mean role `collectableSpeed`; linear, 0.8 → 1, 2.1 → 5 | Tempo = clamp(bpm / 120, 0.5, 1.75) (`CollectableTuning.baseMotion.TempoSpeedMul`, added 2026-11-30) |

| Motif | bpm | Tempo × | Collectable speed | Window tier | Stars | Pressure |
|---|---|---|---|---|---|---|
| Assembly Line Shuffle | 100 | 0.83 | 1.14 | Onboarding | Burrower | 1.3 |
| Silhouette Ballroom | 75 | 0.62 | **0.81** | Standard | Curious | 1.5 |
| Last Light Boogie | 75 | 0.62 | **0.81** | Gentle | Teaser | 2.0 |
| Deja Vu Disco | 115 | 0.96 | 1.27 | Standard | Nester | 2.3 |
| Machine Room | 189 | 1.57 | **2.10** | Gentle | Burrower | 2.7 |
| Funhouse Stumble | 135 | 1.12 | 1.47 | Onboarding | Teaser 60% / Beat Dancer 40% | 2.8 (incl. trap) |
| Phantom Strut | 160 | 1.33 | 1.64 | Standard | Beat Dancer 75% / Curious 25% | 2.9 |
| Switchyard | 160 | 1.33 | 1.63 | Standard | Teaser | 3.2 |
| Midnight Junction | 161 | 1.34 | 1.82 | Standard | Beat Dancer | 3.2 |
| Rooftop Hop | 167 | 1.39 | 1.77 | Challenging | Beat Dancer | 3.5 |
| Parallax Garden | 168 | 1.40 | 1.58 | Challenging | Skittish | 3.6 |
| Platform Zero (Remix) | 175 | 1.46 | 2.00 | **Mastery** | Teaser | 4.2 |

The collectable speed figure is in world units per second at `baseLinearSpeed` 1 (the asset value). It is the drift floor; note-duration pulses also scale with tempo through note length.

The tempo link shifts difficulty: a slow motif is now gentler at catch time, and a fast one is sharper. Platform Zero and Machine Room gain the most. Last Light Boogie and Silhouette Ballroom become the calmest motifs to catch in.

---


### 3.4a Capture-window tiers (2026-12-13)
A discovery node's lifetime is the game's main execution lever.
- **What sets it:** the motif's `captureWindow` tier, a guaranteed minimum life in seconds (`DiscoveryTrackNodeConfig`, one place to retune).
- **When the node expires:** on the first loop boundary at or after that minimum, so expiry stays on the beat. The real window is W to W + one loop.
- **What no longer changes it:** tempo, loop length and bin expansion. Before, the count was loops from the next boundary: 3 loops meant 4 s at Platform Zero Remix, 21 s in New World, and twice as long after a bin expansion.
- **A hit restarts the window** and refills the pip ring, as before.

| Tier | W | Meaning | Motifs (assigned 2026-12-13, nearest to their old window) |
|---|---|---|---|
| Onboarding | 14 s | Learning the loop | Tutorial (was 3.5–7 s), New World ×5, Funhouse Stumble, Assembly Line Shuffle |
| Gentle | 10 s | First real motifs | Platform Zero, Last Light Boogie, Machine Room |
| **Standard** | **7 s** | **The default skill level**: Ascending, playtested 2026-12-13 as moderately hard for an expert with every ship | All other Phase One motifs, Silhouette Ballroom, Switchyard, Midnight Junction, Phantom Strut, Opalite, Building (field default) |
| Challenging | 5 s | Boost often to catch | Rooftop Hop, Parallax Garden |
| Mastery | 3.5 s | Show-off label; every catch is a chase | Platform Zero Remix |

**Design rule:** tune each motif's puzzle, fuel and traps at Standard first.
- Onboarding and Gentle are for motifs that teach.
- Challenging and Mastery are opt-in labels for players who want to show mastery. Raising the tier should be the main way to make an already-tuned motif harder.
- Steps are ×0.7, so each tier feels equally harder.

### 3.5 Trap difficulty (measured, tiers 1–5; reported separately, not in the composite)
This axis measures the cost of retrieving notes buried in dust or sealed in pockets. Work (§3.3) measures harvest effort; this is a different cost.
- Source: [TRAPPED_NOTES_AUDIT.md](../audits/TRAPPED_NOTES_AUDIT.md) §8 and the generated [TRAP_DIFFICULTY_TABLES.md](../audits/TRAP_DIFFICULTY_TABLES.md) (2026-12-07, 16:9). Current rules: [traps.md](../systems/traps.md).
- Units: filler units for the real hull.
- Tier = **Load** (cost per note), or **Severity** (p90 single-trap cost) for motifs with fewer than 8 notes or a single bin.
- **Since 12-07** an ordinary note holds its landing cell open, so the ship only has to touch it. *Cost/note* and *p90* use that rule. *Raw* measures every note as if sealed in its cell, which is what this table showed before 12-08 (same numbers as the old Cost/note column).

| Motif | Trap tier | Cost/note | p90 trap | Raw cost/note |
|---|---|---|---|---|
| Platform Zero Remix | 1 | 0.00 | 0.0 | 0.40 |
| Last Light Boogie | 1 | 0.05 | 4.2 | 0.37 |
| Switchyard | 1 | 0.17 | 4.4 | 0.67 |
| Assembly Line Shuffle | 1 | 0.08 | 4.5 | 0.73 |
| Phantom Strut | 2 | 1.26 | 4.0 | 1.95 |
| Midnight Junction | 2 | 2.20 | 8.5 | 2.58 |
| Rooftop Hop | 3 | 4.22 | 14.2 | 4.99 |
| Deja Vu Disco (`Opalite`) | 3 | 3.45 | 9.6 | 4.75 |
| Machine Room | **3** *(was 4)* | 5.79 | 17.6 | 6.71 |
| Funhouse Stumble | 4 | 8.93 | 23.9 | 10.67 |
| Parallax Garden | **4** *(was 5)* | 10.76 | 36.4 | 14.34 |
| Silhouette Ballroom | 5 | 15.10 | 37.9 | 17.95 |

At 21:9 (53 columns) Machine Room, Funhouse Stumble and Parallax Garden grade one tier higher and Rooftop Hop one lower; the rest are unchanged. See the 21:9 section of the tables.

**Overlap with the other axes.**
- Trap tier tracks Navigation only for solid fields (Boxes).
- It diverges where walls cut space more than they fill it: Rooftop Hop is Nav 1.5 but Trap 3.
- It also diverges where walls are thin but numerous: Midnight Junction is Nav 3.0 but Trap 2.
- Hard-role bulk (Territory) drives its weighted cost: Bass is 38–66 % of Phase One's trap cost in the 12-07 tables (Lead edges it in Adventure Awaits).

*Midnight Junction and Silhouette Ballroom are measured on their old mazes.*

**Steering it.** A motif can set **Trap Difficulty Tier** (`MotifProfile`, 1–5) to steer note placement toward a tier within its nudge radius. This doesn't change the music or the maze. The table above is natural placement. Tiers set today: Platform Zero 1, Ascending 3, Arrival 2, Space 2, Adventure Awaits 3, A New Discovery 3. No other motif sets one. Intentional traps placed this way are **sealed** in dust until dug out. See [TRAPPED_NOTES_AUDIT.md](../audits/TRAPPED_NOTES_AUDIT.md) §8.5.

Don't weight it into the composite until play data (the `[TRAP:CATCH]` energy logs) shows how much it overlaps Work and Territory.

## 4. Reading the profiles

The composite hides shape, and the axes tell you *what kind* of hard a motif is:

| Profile | Motifs | Feel |
|---|---|---|
| **Reflex** (Pressure ≫ puzzle) | Platform Zero (Remix), Rooftop Hop | Easy to route; hard to catch: a short window and fast notes |
| **Puzzle** (Nav + Terr ≫ Pressure) | Last Light Boogie, Deja Vu Disco | Real walls, slow tempo, time to think |
| **Endurance** (Work ≫ others) | Assembly Line Shuffle | Simple map, long harvest list, lots of hard Groove dust |
| **Balanced** | Switchyard, Phantom Strut, Machine Room, Funhouse Stumble | Moderate on every axis |
| **Everything** | Parallax Garden | High on every axis except Pressure |

## 5. Findings

0. **Tier 1 is empty (12-01).** The Remix re-scored to 2.08 once its filler dropped, and is 2.22 now. To restore an entry tier, give Platform Zero back some filler (`genericFillRatio01` ≈ 0.3). Alternatively, rebase the tier cut-offs.
1. **Tier 4 is empty.** The jump from Funhouse Stumble (3.29) to Parallax Garden (4.42) is the largest gap on the scale. Parallax Garden is an outlier: 12 harvests, 9 notes per bin, and two hard continents in a solid field. That is about 2× the work of any other motif.
2. **Platform Zero is a reflex motif, not a beginner puzzle.** Its puzzle is still the easiest in the game. Its walls are only 1–2 cells thick; filler is now 10%, not 57%, so the maze no longer dissolves. It is the Remix's Mastery capture window (3.5 s) and 2.0 u/s notes that make the harshest catch conditions.
3. **The planets are no longer the phases.** The Phase Library's last phase, Get to Work, mixes motifs from three planets, and only four of its motifs' scores exist, two of them needing a new judgement. The current run order can't be read off this scale until New World, Phase One and Building are scored.
4. **Groove at 0.85 resistance is the hidden work multiplier.** Small Groove note counts still cost a lot of carving. Lowering Groove resistance, or Groove notes per bin, is the cheapest way to tune the Work axis.
5. **The Rings motifs are the most legible yet still tier 3.** Wedges read clearly. The difficulty comes from closed or gated ring walls and, in Funhouse, all-hard dust.

## 6. Levers (move a motif along one axis)

| Axis | Lower | Raise |
|---|---|---|
| Navigation | ↑ `genericFillRatio01`; a pattern with gaps or connectors | Boxes or thick-wall patterns; ↓ braid / gaps |
| Territory | Make the soft role note-heaviest; Rings wedges | Pin a hard role to Continent via `roleGeoConfigs` (as in Parallax Garden) |
| Work | ↓ `nodesPerStar`, ↓ notes per bin, ↓ Groove/Bass resistance | The reverse |
| Pressure | Lower `captureWindow` tier (§3.4a); Curious Stars; lower bpm or `tempoSpeedExponent` | Skittish or Teaser Stars; higher bpm; `spawnVehicleTrap` |
| Trapped notes | ↓ `trapDifficultyTier`, or tier 0 + `trappedNoteShare01` 0; ↑ `trapNudgeRadiusCells` | ↑ `trapDifficultyTier` (overrides the share); thicker or solid mazes ([traps.md](../systems/traps.md)) |
| Energy | ↑ `energyTightness` (1.5 = generous) | ↓ `energyTightness` (0.7 = tight); notes pay income ÷ demand × the discovering ship's estimated cost ([ENERGY_AUDIT §9](../audits/ENERGY_AUDIT.md)) |

**Filling tier 4:** raise `captureWindow` on Funhouse Stumble (Onboarding → Challenging adds about 0.2) together with `nodesPerStar` 10; that lands at about 3.6.

## 7. Re-scoring

When an asset changes, rerun the scratch scripts or recompute by hand:
- **Work** and **Pressure** are fully mechanical (formulas above).
- **Navigation** and **Territory** follow the rubric tables. Adjust them after a playtest with the `[MAZE:TERRITORY]` metrics:
  - `frags` and `largest` feed legibility;
  - the share of the hardest role feeds bulk.

If the scale becomes a live tool, an editor report under `Tools/Astral Planes/` could compute Work and Pressure from the assets and read judged Nav/Terr overrides from a small table.
