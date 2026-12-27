# Mazes & role territory

## Purpose
Builds each motif's maze: the wall pattern, the holes for the star, ships and record vault, and which musical role owns each solid cell (its hidden territory). Territory decides what colour dust reveals when carved, what the star of each role can eat, and the shape a role's Cosmic Block wall takes when its ring completes.

## Owning code
| File | Responsibility |
|---|---|
| `Dust/MazePatternConfig.cs` | `MazePatternType`, per-pattern params, `StarNavigationParams`, `DiscoveryNavigationParams`, `VaultShapeParams`, porous border, generic fill floor |
| `Dust/CosmicDustMazePatterns.cs` | Pattern builders (return cells only) |
| `Dust/MazeTopologyService.cs` | `BuildSolidCells`: pattern → role-less solid cells |
| `Dust/CosmicDustGenerator.MazeGeneration.cs` | `GenerateMazeForPhaseWithPaths`, `ClearMaze`, imprint routine, filler reservation, `ApplyHiddenColorPreview` |
| `Dust/CosmicDustGenerator.TerritoryConnected.cs` | Filler resolution, `CreateTerritoryPlanner()`, `[MAZE:TERRITORY]` metrics |
| `Dust/TerritoryPlanner.cs` | Pure territory assignment (budgets, harvest floors, seeds, growth, filler). Shared with the editor reports |
| `Dust/RoleTerritory.cs`, `MazeGeoFeature.cs` | `TerritoryMap`; `MazeGeoFeature` and per-role `MazeRoleGeoConfig` (incl. `useExactNoteCount`, `notesToCellsMultiplier`, `minCellCount`) |
| `Dust/MotifNoteDensityAnalyzer.cs` | Per-role note density snapshot used for budgets |
| `Dust/MazeDensityModulation.cs` | Density shaping: motif busyness scales each pattern knob through `Around()` (exactly authored at 0.5). Tunnels corridor width keeps its original curve (×0.95 at 0.5) because rooms are spread evenly (`BuildRoomAnchors`), so one cell of width can change the room grid. Real Tunnels walls are (grid ÷ rooms) − width, not step − width; see [COMPOSING_FOR_MAZES.md](../design/COMPOSING_FOR_MAZES.md) §6 |
| `Dust/DustSeedField.cs`, `CosmicDustGenerator.Seeds.cs` | Carve seeds (where to dig first) |
| `Dust/CosmicDustGenerator.BulkSpawn.cs` | Staggered, frame-budgeted grow-in (`StaggeredGrowthFitDuration`) |
| `Phase/Star/StarSpawnReachabilityWeighter.cs` | Biases the star cell toward ship-reachable space |

## Lifecycle
1. **Pattern walls.** `SceneFlowCoordinator.StartNextPhaseMazeAndStar` → `ApplyMotifGeoConfig` → `GenerateMazeForPhaseWithPaths(starCell, vehicleCells, duration, onBeforeGrowth)`. `MazeTopologyService.BuildSolidCells` lays the pattern; vault, star and ship holes are removed. `ClearMaze` first releases the old star pocket and corridors so they can't leave empty disks in the new maze.
2. **Base imprint.** Every cell: `role = None`, `hiddenRole = None`.
3. **Territory (`TerritoryPlanner`, BudgetedConnected, the only strategy):**
   - **Budget.** If any role is exact-count, each exact role gets `max(minCellCount, round(avgNotes × notesToCellsMultiplier))` and non-exact roles get nothing. Otherwise each role gets a density share `lerp(densityShareFloor01, 1, weight)`, split across its voices.
   - **Harvest floor.** Each voice gets at least ⌈largest bin's notes × `harvestCellsPerNote`⌉ (default 3), taken from voices above their floor.
   - **Seeds** from `SelectRoleSeedsWithGeo` (feature per role, below).
   - **Growth** through maze cells only (hex neighbours), one min-heap per voice. With `growLargestBudgetFirst`, the largest budget grows alone first; then turns go to the lowest `claimed / budget`. Ridge prefers the long axis (`ridgeCrossAxisCost`), Rings stay near their bearing (`ringAngularCost`). A walled-in voice reseeds nearby (logged as `reseeds=`).
   - **Filler** (`FillerPlacement.OutsideCores`, default): `max(motif.genericFillRatio01, pattern.minGenericFillRatio01)` of cells become generic filler, weighted toward territory seams and never taking a voice below its floor. Filler is permanent once cleared and never becomes a block.
4. **Preview tint** (`ApplyHiddenColorPreview`): darkened true role colour, cosmetic only.
5. **Grow-in** via `StaggeredGrowthFitDuration`; the trap callback (`onBeforeGrowth`) injects trap cells.

**Feature per role** (`ResolveGeoFeature`; an authored `MazeRoleGeoConfig` on the motif wins):
| Pattern | Feature | Wall shape |
|---|---|---|
| RingChokepoints | Rings (1 seed per role, by angle) | Pie wedge of the ring walls |
| DrunkenStrokes, DiagonalLanes | Archipelago (2–8 seeds) | Several discs clipped to strokes/lanes |
| Tunnels | 1st role Ridge (end caps), others by density | Two end caps + middle fill |
| FullFill, ClearBoxes, CellularAutomata | density ≥0.66 Continent, ≤0.33 Island, else Archipelago | Blob / small disc / scattered discs |
| (authored) Glade | Continent with holes, given to the softest other role | Blob with holes |

## Maze patterns
`MazePatternType`: FullFill, ClearBoxes, CellularAutomata, RingChokepoints, DrunkenStrokes, DiagonalLanes, Tunnels. Each has its own params block on `MazePatternConfig` (clear box count/size/shape, CA rule set and symmetry, ring, strokes, lanes, tunnels) plus a porous border. The same asset also sets:
- `starNavigation` (`StarNavigationParams`) → [stars.md](stars.md)
- `discoveryNavigation` (`DiscoveryNavigationParams`, `Auto` preset per pattern) → [track-nodes.md](track-nodes.md)
- `recordVault` (`VaultShapeParams`) → [rings-records.md](rings-records.md)
- `minGenericFillRatio01`: filler floor for the pattern

## Grid size and holes
- Columns scale with aspect (36–80; see [transport-drums.md](transport-drums.md)); narrower screens letterbox.
- **Interstitial clearance:** a hull-width reachability carve guarantees holes and exits fit the widest ship (see [path-choice.md](path-choice.md)).

## Config & tuning
| Knob | Where |
|---|---|
| Pattern and its params, star/node navigation, vault shape, filler floor | `Resources/Mazes/<Pattern>.asset` (`MazePatternConfig`; 46 assets, 17 used by motifs; the rest are kept on purpose as a library) |
| Which maze a motif uses, filler ratio and placement, per-role geo overrides | `MotifProfile` → Maze, Maze Geography (`mazePattern`, `genericFillRatio01`, `fillerPlacement`, `roleGeoConfigs`) |
| Budgets and shape | `CosmicDustGeneratorConfig` → Role Territory: `densityShareFloor01` 0.35, `harvestCellsPerNote` 3, `growLargestBudgetFirst`, `ridgeCrossAxisCost`, `ringAngularCost`, `logTerritoryComparison`; `defaultFillerPlacement`, `fillerCoreDepthCells` |

Design guidance: [COMPOSING_FOR_MAZES.md](../design/COMPOSING_FOR_MAZES.md) (what the music does in each pattern), [PUZZLE_DESIGN_GUIDE.md](../design/PUZZLE_DESIGN_GUIDE.md) (puzzle sizing, solution counts) and [DIFFICULTY_SCALE.md](../design/DIFFICULTY_SCALE.md).

## Debug & tools
- `[MAZE:TERRITORY] ACTIVE=… filler=… total=…` per build (`logTerritoryComparison`, independent of VerboseLogging), with per-role territory vs. harvest supply.
- `MotifTrapDifficultyReport` and `MotifEnergyReport` build the same territories offline.

## Open items
- F1: no role has a signature wall shape: [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md).
- F9: the wall drifts from the generated territory during play (regrow by neighbour plurality), intended.
- Long methods: `GrowConnectedTerritories`, `SelectRoleSeedsWithGeo`, `StaggeredGrowthFitDuration`.
- Maze builders still take 10–17 positional args; a params object + `MazeBuildContext` is proposed. Shared "prepare holes + context" step for maze entry points is open (complexity T2-14).
- 24 assets keep stale `territoryStrategy` keys until next save, and maze assets keep stale `dustTiming` blocks that no code reads.
- History: [ROLE_SHAPE_AUDIT.md](../audits/ROLE_SHAPE_AUDIT.md), [MAZE_VAULT_AUDIT.md](../audits/MAZE_VAULT_AUDIT.md).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
