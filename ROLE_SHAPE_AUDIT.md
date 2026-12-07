# Role Shape Audit — how roles get their maze territory, and what shape their Cosmic Blocks take

2026-11-30. Scope: motif mazes, from the maze pattern's walls to role territory to the wall a role forms when its ring completes.
Related: MAZE_VAULT_AUDIT.md, DUST_LIFECYCLE_AUDIT.md, LEGIBILITY_AUDIT.md.

**Short answer:** a role's block shape is **not set by which role it is**. Bass and Lead follow identical rules. The shape is the intersection of two things:

1. **the maze pattern's solid cells** (Tunnels / Lanes / Rings / …), and
2. **a straight-line nearest-seed (Voronoi) split** of those cells. Seed count and radius come from the pattern type and the role's note density, minus filler stipple, minus whatever the player has carved.

---

## 1. Pipeline

| # | Step | Where | Notes |
|---|---|---|---|
| 1 | Pattern walls | `CosmicDustGenerator.MazeGeneration.cs` `BuildMazeGrowthFromConfig` → `MazeTopologyService.BuildSolidCells` | Role-less solid cells. Vault, star hole and ship holes are removed. |
| 2 | Base imprint | `BuildMazeRoleImprintsRoutine` | Every cell starts with `role=None`, `hiddenRole=None` and `mazeTint`. |
| 3 | Filler stipple | `ReserveUniversalGenericFill` | Random shuffle; takes `max(motif.genericFillRatio01, pattern.minGenericFillRatio01)` of the cells. Filler is permanent and **never becomes a block**. |
| 4a | Exact-count mode | `ClaimExactCountTerritoryAndFillGeneric` / `ClaimNearestCells` | Used if any role's `MazeRoleGeoConfig.useExactNoteCount`. Each role takes the N cells nearest its seed, where N = `avgNotes × notesToCellsMultiplier`, floored at `minCellCount`. Leftover cells become filler. |
| 4b | Single voice | same | The whole maze is that one role. |
| 4c | Seeded Voronoi | `SelectRoleSeedsWithGeo` → `AssignHiddenImprintsByNearestSeedRoutine` → `PostProcessGeoImprints` | The default. See §2. |
| 5 | Preview tint | `ApplyHiddenColorPreview` | Darkened role color. Cosmetic only. |
| 6 | Play | carve → `PromoteHiddenRole`; regrow → `DustRoleDensityTracker.ResolveRegrowVoice` | Territory drifts (§4 F9). |
| 7 | Ring completes | `CosmicBlockField.ApplyPendingSwap` → `CosmicDustGenerator.Blocks.ApplyRoleBlock` | Every **Solid** cell whose imprint role, hidden role or live `dust.Role` is the role becomes a block. Doorways, ship-overlap cells and regrows that would trap something become gray passage. Filler and interstitial `CellFlags.Solid` cells are skipped. |
| 8 | Block look | `CosmicDust.BlockForm.cs` | **Identical for every role**: particles ×4 (`roleBlockParticleSizeMul`) and the darkened role tint. Color is the only role identity. |

## 2. Which feature each role gets (`ResolveGeoFeature`)

An authored `MazeRoleGeoConfig` on the motif wins. Otherwise the pattern type decides:

| Pattern type | Feature | Seeds | Resulting block shape |
|---|---|---|---|
| RingChokepoints | **Rings** for every role | 1 per role, placed **by angle** around the star | A **pie wedge** of the ring walls, not a concentric band |
| DrunkenStrokes, DiagonalLanes | **Archipelago** for every role | 2–8, `lerp(2,8,density)`; radius `lerp(4,9,density)` | Several discs of the role, clipped to the strokes or lanes |
| Tunnels | 1st-listed role = **Ridge**; others by density rank | Ridge: 2, at the max and min ends of the long axis | The Ridge role gets **two end caps**; other roles fill the middle |
| FullFill, ClearBoxes, CellularAutomata | density rank: ≥0.66 **Continent**, ≤0.33 **Island**, else **Archipelago** | Continent 1 (no cap), Island 1 (radius cap), Archipelago 2–8 | Blob / small disc / scattered discs |
| (authored only) Glade | — | Continent + `gladeCount` discs punched out | A blob with holes, handed to the softest *other* role |

Seeds are placed greedily, farthest-point first. The first seed is the cell farthest from the star, and slots interleave in `roleNoteConfigs` order. So **the first-listed role always gets the far corner.**

```
Rings (5 roles)         Tunnels: Bass=Ridge       Lanes: Archipelago
   . B B . .             B B . . . . . B B          L . . H H . L L .
   G B * L L             B B G G H H L B B          . H . . G . . . L
   G G . R L             B . G G H H L . B          G G . L . . H H .
   . G R R .             (two end caps)            (several discs each)
```

## 3. Per-motif table

The density rank is computed at runtime (`MotifNoteDensityAnalyzer`), so "density" below means it varies by role.

| Motif | Pattern (type) | Filler | Authored geo | Expected role shapes |
|---|---|---|---|---|
| Tutorial Motif | Strokes – Boulder Scatter (DrunkenStrokes) | 10% floor | – | Archipelago discs |
| Rooftop Hop | Strokes – Starburst (DrunkenStrokes) | 12.4% | – | Archipelago discs |
| Parlallax Garden | Boxes – Plus Plazas (ClearBoxes) | 0 | – | density: Continent / Archipelago / Island |
| Silhouette Ballroom | Boxes – Round Clearings (ClearBoxes) | 0 | – | density |
| Funhouse Stumble | Rings – Spiral Gates (RingChokepoints) | 0 | – | wedges |
| Opalite | Rings – Widening Orbits (RingChokepoints) | 0 | – | wedges (3-voice ByVoice Rhythm, see F6) |
| Last Light Boogie | Tunnels – Braided Loops | 0 | – | Bass = Ridge end caps; others density |
| Platform Zero | Tunnels – Boulevards | 10% floor | – | Bass = Ridge end caps; others density |
| Switchyard | Tunnels – Long Hallways | 33% | **all roles exact-count** ×20, min 25, Continent | One nearest-N disc per role; the rest is filler |
| Assembly Line Shuffle | Lanes – Dashed Strafes (DiagonalLanes) | 0 | – | Archipelago discs |
| Machine Room | Lanes – Fat Ribbons (DiagonalLanes) | 0 | Bass: Archipelago ×6, r7 | Archipelago discs (Bass: 6 discs, radius 7) |
| Midnight Junction | Lanes – Diamond Lattice (DiagonalLanes) | 0 | – | Archipelago discs |
| Phantom Strut | Lanes – Wavy Currents (DiagonalLanes) | **51.9%** | – | Archipelago discs, half stippled away (F8) |

## 4. Findings

Status key: **FIXED** = changed in this pass (msbuild clean, not playtested). **PROPOSED** = design change awaiting a decision. **DOC** = documented only.

### F1. No role has a signature shape — PROPOSED
`ResolveGeoFeature` never looks at *which* role it is. A role's wall shape changes motif to motif and is unrelated to its musical identity, so the player can't learn "Bass makes long walls".

*Proposal:* add an optional per-`MusicalRoleProfile` (or per-role) default `MazeGeoFeature`, used when the motif doesn't author one and the pattern isn't Rings. For example:
- Bass = Ridge (a spine)
- Harmony = Continent (a mass)
- Lead = Archipelago (scattered)
- Groove = Glade (a mass with holes)
- Rhythm = Island (a dense knot)

This needs the user's sign-off.

### F2. Feature names don't describe the shapes — FIXED (comments)
"Rings" makes wedges, "Ridge" makes two end caps, and Continent vs Island differ only by the radius cap. The enum comments and tooltips in `MazeGeoFeature.cs` now say what each feature really produces. The names are kept because the enum is serialized.

### F3. Voronoi ignores walls and grid geometry — IMPLEMENTED as optional strategy (2026-11-30)
Distance is squared Euclidean on raw grid indices (`AssignHiddenImprintsByNearestSeedRoutine`). It ignores the hex row offset, toroidal wrap and wall connectivity. So one territory spans corridors and voids, and a role's block set is often several unconnected fragments rather than one readable wall.

**Implemented** as `TerritoryStrategy.BudgetedConnected` (see §7). Territories grow through maze cells only, using hex neighbours. The legacy split stays the default.

### F4. Eviction dropped orphan fragments — FIXED
Island/Archipelago cells outside the radius went to the nearest *other* seed, with no check of that seed's own radius. Capped roles could receive far-flung fragments. `PostProcessGeoImprints` now prefers the nearest seed that can hold the cell (an uncapped voice, or one whose radius covers it), and falls back to plain nearest only if none qualifies.

### F5. Exact-count seeds stacked and split — FIXED
In `ClaimNearestCells`:
- **Stacking:** every role's seed was the farthest-from-star *unclaimed* cell, so all roles seeded on the same side and came out as a disc plus crescents.
- **Splitting:** pass 2 picked **fresh** seeds, so a role that had claimed its `minCellCount` floor in pass 1 split into two blobs.

Now each voice keeps its pass-1 seeds, and `PickFarthestSeeds(…, avoidSeeds)` keeps new seeds away from the star *and* from every seed already placed. Affects Switchyard.

### F6. Rings starved multi-voice motifs — FIXED (confirmed by asset data)
`SelectRoleSeedsWithGeo` built `ringVoices` per **voice** but sized `totalSlots` per **role**.

Opalite has a 3-voice ByVoice Rhythm (Jazz Key Bends), so 7 ring voices competed for 5 slots:
- The `filled < totalSlots` cap left Rhythm voices 1 and 2 seedless.
- The angles were spaced for 7 wedges, so two wedges' worth of the circle went to whichever neighbours were nearest.

Now there is one wedge per role, carried by the voice that holds the role's budget slot, the same rule as Continent and Island. Angles are spaced by role count.

### F7. Ridge fanned out per voice — FIXED (latent)
The Ridge pass seeded 2 ends **per voice**. It now honours the role budget of 2, alternating the max and min end across the role's voices. No current content hits this: Tunnels Ridge roles are single-voice Bass.

### F8. Filler perforates walls — IMPLEMENTED (option b, default on)
Filler is never a block candidate (`IsBlockCandidateRole`). In Phantom Strut (52%), Switchyard (33% plus exact-count leftovers), Rooftop Hop (12%) and the 10%-floor patterns, a blocked role reads as a sieve, not a wall.

**Implemented** as `FillerPlacement.OutsideCores`, now the config default for both strategies:
- Filler is chosen *after* role assignment, weighted `exp(-(depth-1)/fillerCoreDepthCells)` toward seams and edges.
- `Random` restores the old up-front stipple.
- Option (a), filler joining a standing wall, is still open.

### F9. The wall drifts from the generated territory — DOC (intended)
The wall the player sees at ring completion is:

> generated territory
> \+ DiscoveryTrackNode-painted cells (`imp.role` wins in `GetProspectiveRegrowRole`)
> \+ live `dust.Role` matches
> \+ neighbour-plurality regrows (`ResolveRegrowVoice`, inactive-voice cells only)
> − carved holes (regrowth halted for the blocked role)
> − doorways, passage cells and ship-overlap cells

Walls reflect play. This is worth knowing when a wall "looks wrong".

### F10. Glade could pick the same role — FIXED
The soft-voice pick skipped only the *same voice*. It could hand a clearing to another voice of the same role, which made a no-op clearing. It now skips the same role. Note that Glade is never auto-selected and no motif authors it.

### F11. In exact-count mode, `feature` means only the seed count — IMPLEMENTED under BudgetedConnected
Under LegacyVoronoi this is unchanged. Only Archipelago changes anything (it sets `seedCount`). Continent, Island, Ridge and Rings are all a single nearest-N disc. Switchyard authors Continent for every role.

Under BudgetedConnected, budgeting and shape are separate steps:
- The exact count, or a density share for non-exact roles, sets **how many** cells.
- The feature sets **what shape** they grow into.

## 5. Where to tune

| Want | Knob |
|---|---|
| A specific shape for one role in one motif | `MotifProfile.roleGeoConfigs` (feature, seedCount, radiusCells, gladeCount/Radius) |
| Territory size from note count | `useExactNoteCount` + `notesToCellsMultiplier` + `minCellCount` (motif) |
| Less stipple in walls | `MotifProfile.genericFillRatio01`, `MazePatternConfig.minGenericFillRatio01` |
| Density bands (Continent/Archipelago/Island) | `DensityFeatureBandHigh/Low` consts (0.66/0.33) in `CosmicDustGenerator.MazeGeneration.cs` |
| Block look | `CosmicDustGenerator.roleBlockParticleSizeMul`; shimmer on `CosmicBlockField` |
| Territory strategy | Per motif: `MotifProfile.territoryStrategy`. Globally: `CosmicDustGeneratorConfig.defaultTerritoryStrategy`; `forceTerritoryStrategy` overrides every motif for A/B testing |
| Filler placement | `MotifProfile.fillerPlacement`, `config.defaultFillerPlacement` (OutsideCores); falloff `fillerCoreDepthCells` |
| BudgetedConnected shapes | `densityShareFloor01` (how much sparse roles get), `ridgeCrossAxisCost` (spine thinness), `ringAngularCost` (wedge tightness) |
| Enough dust per harvest / bigger walls | `CosmicDustGeneratorConfig.harvestCellsPerNote` (floor = largest bin's notes × this; 0 = off) |
| Growth order | `CosmicDustGeneratorConfig.growLargestBudgetFirst` (biggest role grows its whole territory first) |
| Comparison logging | `CosmicDustGeneratorConfig.logTerritoryComparison` (ACTIVE + harvest supply + SHADOW; off skips the shadow build) |
| Debug | VerboseLogging → `[MAZE] SelectRoleSeedsWithGeo` (features and seeds), `[MAZE] BuildMazeRoleImprints … distribution=`; `logRoleBlocks` → `[ROLE_BLOCK]` |

## 6. Verify (not yet playtested)

- **Opalite:** `seeds=5` in `SelectRoleSeedsWithGeo`. Five roughly equal wedges in the distribution line, with Rhythm voice 0 holding Rhythm's share.
- **Switchyard:** the exact-count `claimed=` line lists every role, and the discs sit on different sides of the maze rather than stacked.
- **Platform Zero:** the Bass seeds are at the two ends of the long axis.
- **Machine Room:** Bass is 6 discs, with no stray Bass fragments far from the discs.

## 7. Territory strategies (2026-11-30, msbuild clean, not playtested)

Code:
- `Assets/Scripts/Dust/RoleTerritory.cs`: enums, `TerritoryMap`, `HexGrid`, `MinHeap`, `TerritoryMetrics`.
- `Dust/TerritoryPlanner.cs` (since 2026-12-06; was `CosmicDustGenerator.TerritoryConnected.cs` / `MazeGeneration.cs`): the strategy itself, pure so editor tools can run it. `CosmicDustGenerator.TerritoryConnected.cs` keeps strategy resolution and the `[MAZE:TERRITORY]` logs.
- `CosmicDustGenerator.MazeGeneration.cs`: dispatch, plus the legacy path, which now writes a `TerritoryMap`.

Every strategy fills a map. `ApplyTerritoryMap` is the only writer of hidden imprints, so blocks, regrow and stars are unchanged.

**LegacyVoronoi** (default) is the pre-existing algorithm. Run with `Random` filler, it reproduces the old behaviour.

**BudgetedConnected** works in three steps:
1. **Budget.**
   - If any role is exact-count: `max(minCellCount, round(avgNotes × notesToCellsMultiplier))` for each exact role, scaled to fit. Other roles get nothing, and leftovers become filler (the same rule as legacy).
   - Otherwise: a density share per role, `lerp(densityShareFloor01, 1, weight)`, split across the role's voices by seed slots.
   - **Harvest floor (2026-12-01, `ApplyHarvestFloors`):** each voice gets at least ⌈largest bin's notes × `harvestCellsPerNote`⌉ (default 3). The shortfall is taken proportionally from voices above their floor. If the floors exceed the maze, they are scaled and a warning is logged. Floors are stored on `TerritoryMap.floor`, and `PickFillerOutsideCores` never takes a voice below its floor.
2. **Seeds.** The same `SelectRoleSeedsWithGeo`.
3. **Growth.** Each voice has its own min-heap.
   - **Largest budget first (2026-12-01, `growLargestBudgetFirst`, default on).** The role with the strictly largest total budget grows alone until it has claimed its budget, reseeding itself when walled in. This came from Platform Zero, where Lead (budget 61) ended up in 8 fragments with `reseeds=6`. On a tie, nobody goes first.
   - Then turns go to the voice with the lowest `claimed / budget`. Step cost depends on the feature:
   - path steps by default;
   - Ridge: along the long axis costs 1, across it costs `ridgeCrossAxisCost`;
   - Rings: path steps plus `ringAngularCost × |bearing − seed bearing|`;
   - Glade: grown as Continent.

   A walled-in voice re-seeds at the unclaimed cell nearest its own anchor. That makes a new fragment, kept close, and logs `reseeds=`.

**Comparison.** `logTerritoryComparison` (config, default on; independent of VerboseLogging). Every motif maze then logs:
```
[MAZE:TERRITORY] ACTIVE=<strategy> motif='…' filler=<mode> total= fillerCells= wallHoles=%
[MAZE:TERRITORY]   <voice> cells= budget= frags= largest=% depth= [reseeds=]
[MAZE:TERRITORY] harvest supply
[MAZE:TERRITORY]   HARVEST <role> cells= maxBinNotes= floor= wallAfterHarvest≈  [WARN …]
[MAZE:TERRITORY] SHADOW=<other strategy> …   (run on the same cells, never applied)
```
- `frags`: connected pieces of a role's wall. Lower is more readable.
- `largest`: share of the role's cells in the biggest piece.
- `depth`: mean wall thickness.
- `wallHoles`: filler cells sitting inside a single role's wall.

The shadow run uses `UnityEngine.Random` independently, so compare trends across builds, not individual cells.

### 7.1 First comparison: Switchyard, and the fixes that followed (2026-11-30)

The first log covered Switchyard: exact-count mode, 33% filler, 8 voices including a 4-voice ByVoice Rhythm.

BudgetedConnected beat legacy on every measure:

| Measure | BudgetedConnected | LegacyVoronoi |
|---|---|---|
| Fragments per voice | 1–2 | 3–10 |
| Largest fragment | 54–100% | 26–65% |
| Filler inside walls | 27% | 77% |

It also exposed four problems, all now fixed:
1. **Lost floors.** Exact-count budgets were scaled down uniformly, so floors were lost (Harmony got 6 cells against `minCellCount` 25). Floors now come first, and only the demand above them is scaled. When the floors alone don't fit, they share the room proportionally. Switchyard's 8 × 25 = 200 floors exceed the ~149 cells left after filler, so each voice now gets ~18.
2. **Seedless voices.** Voices the per-role seed budget left without a seed (Rhythm#1–#3) started next to the star. They now start beside a seeded sibling of the same role. A voice with no seeded sibling starts as far as possible from every seed.
3. **Per-voice metrics.** Depth, filler wall holes and the outside-cores filler pick now treat a role's voices as one wall, since blocks are role-wide. The log adds `ROLE` lines (merged voices) above the per-voice lines.
4. **Depth was always 1.0** in thin corridor mazes (Long Hallways), because every cell touches open space, so outside-cores filler was effectively random. Depth now ignores open space: it is the distance along the wall to the nearest other role or filler. Filler therefore gathers at role junctions.
