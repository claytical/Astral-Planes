# Trapped notes & trap difficulty

## Purpose
A per-motif dial for how much digging released notes cost, without changing the music. A note's landing cell comes from its step and pitch; the trap system may nudge it within a small radius toward a cell whose extraction cost matches the motif's tier, and may seal it inside dust until a ship digs it out.

## Owning code
| File | Responsibility |
|---|---|
| `Music/Config/TrapDifficultyTable.cs` | Tier table (Drift, Current, Undertow, Riptide, Maelstrom); enclosure sides. Built-in defaults if the asset is missing |
| `Dust/ExtractionCostField.cs` | Dijkstra over ship-sized positions from the main open area; `SampleSettled` / `SampleLanding` |
| `Music/TrapTargetPlacer.cs` | Scores candidate cells: `|cost − wanted| + 0.35·dist/r` |
| `Music/TrapBudgetLedger.cs`, `InstrumentTrackController.TrapBudget.cs` | One ledger per motif run, shared by all tracks (error diffusion across tracks) |
| `Music/TrapEnclosure.cs` | Plans which open sides to pad so a sealed note is enclosed |
| `Music/SpawnCellResolver.cs` | Landing cell + the burst's trap-enclosure state |
| `Music/MusicalLandingMapper.cs` | Step → column, pitch → row |
| `Music/TrapTelemetry.cs` | `[TRAP:RUN]` per-run summary |
| `Dust/CosmicDustGenerator.TrapPad.cs` | `TryPlanTrapEnclosure`, `TryPadTrapCells`, `PadVetoAt` / `CanPadCell`, `AddTrapBubble` / `RemoveTrapBubble` |
| `Dust/CosmicDustGenerator.TrapProbe.cs` | Local trap measurement |
| `Dust/CosmicDust.TrapShell.cs`, `CosmicDust.TrapBubble.cs` | Crust on the sealed cell; bubble + bright ring (`SetTrapHighlight`) on neighbours. Display only |
| `Gameplay/Mining/Collectable.SpawnArrival.cs` | Sealed-note lifecycle (`SealInDustOnLanding`, `TickSealedInDust`, `ReleaseSeal`) |
| `Editor/MotifTrapDifficultyReport.cs` | Offline per-motif analysis → `docs/audits/TRAP_DIFFICULTY_TABLES.md` |

## Lifecycle
```
maze generated (SceneFlowCoordinator) → TrapTelemetry flushes [TRAP:RUN] for the previous run
  → TrapBudgetLedger.Reset(motif)   (one ledger, all tracks)
burst spawns (InstrumentTrackCompositionSpawner → SpawnCellResolver)
  → musical landing cell (MusicalLandingMapper)
  → mode = MotifProfile.TrapMode: Guided (trapDifficultyTier 1–5) > Manual (trappedNoteShare01 ≥ 0) > Natural
  → Guided: ExtractionCostField (built at most once per frame)
        → TrapTargetPlacer scores cells within trapNudgeRadiusCells
        → ledger books the decided cost (SampleLanding for sealed notes, SampleSettled otherwise)
  → TryPlanTrapEnclosure: ≥ minEnclosedSides (3) closed, pad toward targetEnclosedSides (4)
        ok   → Collectable.SealInDustOnLanding = true; pads grow in at landing (TryPadTrapCells)
        fail → ordinary note ([TRAP] encloseFailed=)
note lands sealed:
  flight carves nothing, no landing jitter → lands inside its cell's dust
  → Kinematic, pickup trigger OFF, pads fill open sides with filler
  → crust on the cell, bubble + bright ring on the 8 neighbours
  → TickSealedInDust: escape check still runs; waits until the cell has no dust
  → TickSealForceOpen: a boosting ship within ~1 cell for sealForceOpenBoostSeconds (0.75) carves the cell gray
  → ReleaseSeal(reason): Dynamic, pickup ON (an overlapping ship catches it at once), visuals cleared
landing + regrowDelaySeconds + 1 s → [TRAP:SETTLE]; each catch → [TRAP:CATCH] (energy by EnergySource)
```
An ordinary (unsealed) note holds its landing cell open (`IsRegrowBlocked`), so a note that landed in dust ends up in a one-cell pocket. A sealed note's cell is never carved by another note's flight.

## Rules
- **ExtractionCostField:** positions are N × N ship footprints (N = ⌈hull diameter / cell⌉). Dust costs its hardness in filler units; Cosmic Blocks, uncarveable dust and the vault never pass. `SampleSettled` = reach a neighbour; `SampleLanding` = the full route to a sealed note.
- **Pads** are generic filler on cells the maze never filled. `PadVetoAt` refuses existing dust and maze cells, regrowing or permanently clear cells, all four grid edges, any cell that would leave an edge strip thinner than a ship, keep-clear pockets, ships, notes, Stars (checked again when the pad turns solid), the vault, blocks, claims, the spawn grid and another trap's exit. Once carved, a pad is a permanent clear.
- **Landing cells** are unique across every track's pending targets and in-flight arrivals. Cosmic Blocks, the vault, other notes, ships, stars and ship-unreachable cells displace a landing. Reachability treats blocks, the vault shell and the grid edge as walls, so no note lands in a strip too narrow for a ship.
- **Force-open.** A sealed note can't be locked in by dust that won't chip: boosting against it for 0.75 s opens the cell (`[TRAP:SEAL] forced`).
- Border-wall landing traps were removed: landings are inset from the border.

## Config & tuning
| Knob | Where |
|---|---|
| Tier (1–5), manual share, nudge radius | `MotifProfile` → Trapped Notes (`trapDifficultyTier`, `trappedNoteShare01` −1 = off, `trapNudgeRadiusCells` 3) |
| Tier targets | `TrapDifficultyTable` asset: target cost/note 0.5 / 2 / 4.5 / 9 / 16, max single 5 / 10 / 20 / 35 / 60; `minEnclosedSides` 3, `targetEnclosedSides` 4 |
| Crust / bubble look | `CollectableTuning` → `trapShell` (`crustTint01` 1, `bubblePushCells` 0.3, `bubbleEaseSeconds` 0.35) |
| Vehicle trap at motif start (separate feature) | `MotifProfile` → Vehicle Trap (`spawnVehicleTrap`, shape, radius, role) |

Tiers in use: Platform Zero 1; Ascending 3; Arrival 2; Space 2; Adventure Awaits 3; A New Discovery 3. No other motif sets one. Design: [PUZZLE_DESIGN_GUIDE.md](../design/PUZZLE_DESIGN_GUIDE.md) §6b.

## Debug & tools
- Always-on: `[TRAP:SEAL]`, `[TRAP:SETTLE]`, `[TRAP:CATCH]`, `[TRAP:RUN]`; `[TRAP]` placement decisions; `[TRAP:PAD] invisible solid dust` (a solid neighbour with a zero-scale visual; its grow-in is re-run).
- **Tools/Astral Planes/Report Motif Trap Difficulty** writes [TRAP_DIFFICULTY_TABLES.md](../audits/TRAP_DIFFICULTY_TABLES.md) using the same field and `TerritoryPlanner`.

## Open items
- Not playtested end to end. The tables (2026-12-14) predate A New Discovery's move to tier 3 and the new mazes on Midnight Junction and Silhouette Ballroom: rerun the report.
- Root cause of the invisible solid neighbour is not found.
- History: [TRAPPED_NOTES_AUDIT.md](../audits/TRAPPED_NOTES_AUDIT.md) §8 (calibration), [TRAP_DIFFICULTY_TABLES.md](../audits/TRAP_DIFFICULTY_TABLES.md).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
