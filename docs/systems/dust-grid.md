# Dust grid: cells, clearing, regrowth, blocks

## Purpose
`CosmicDustGenerator` is the authoritative 2D grid. Every cell's solid/empty state, role identity, regrowth, holds and reservations live here. `CosmicDust` is one cell's GameObject: its particles, colours, flower, collider and visual forms. Maze layout and territory assignment are in [mazes-territory.md](mazes-territory.md); trap padding is in [traps.md](traps.md).

## Owning code
| File | Responsibility |
|---|---|
| `Dust/CosmicDustGenerator.cs` | Core state, solid-transition callback, `CommitRegrowCell`, bridge stop/resume |
| `…Generator.Clearing.cs` | `ClearCell(cell, in DustClearRequest)` funnel, `CarveCell`, `CarveCellPreserveGray`, `ZapClearCellHeld`, `ClearAndHoldRoleCells`, `DespawnDustAt` |
| `…Generator.CellLifecycle.cs` | `RequestRegrowCellAt`, `ResolveRegrowDelay`, `FinalizeVehicleCarve` (promotes the hidden role), pooled cell GOs |
| `…Generator.RoleRegrowth.cs` | Per-role `RoleRegrowState` {Normal, Suspended, Blocked}, holds, budless resume, flower wilt; surplus carves that stay open (`KeepCarveOpenAsSurplus`) |
| `…Generator.Blocks.cs` | Cosmic Blocks dust side (`ApplyRoleBlock`, `ReleaseRoleBlock`, `OnCellSolidTransitionForBlocks`) |
| `…Generator.BulkSpawn.cs` | Frame-budgeted staggered maze growth |
| `…Generator.VoidGrowth.cs` | Gravity-void dust rings (own pipeline) |
| `…Generator.DiscardBlast.cs` | Bomb blast disk, permanent craters |
| `…Generator.Shockwave.cs` | Bass-drop ring flash through solid dust |
| `…Generator.Seeds.cs`, `.RoleSupply.cs` | Carve seeds; role supply diagnostics for stars |
| `…Generator.ReservationHost.cs` | `IDustReservationHost` / `IVehicleReservationHost` for the reservation controllers |
| `…Generator.MazeGeneration.cs`, `.TerritoryConnected.cs`, `.Interstitial.cs`, `.RecordDock.cs`, `.TrapPad.cs`, `.TrapProbe.cs` | See [mazes-territory.md](mazes-territory.md), [path-choice.md](path-choice.md), [rings-records.md](rings-records.md), [traps.md](traps.md) |
| `…Generator.Debug.cs` | Debug helpers |
| `Dust/DustGridState.cs` | Cell state / GO / dust arrays; `DustCellState` |
| `Dust/CosmicDustCellRegistry.cs` | `CellFlags` |
| `Dust/DustImprintStore.cs` | Imprints: `role`, `voiceIndex`, `hiddenRole`, `hiddenRoleIsGenericFill` |
| `Dust/DustRoleDensityTracker.cs` | Per-role solid counts; `ResolveRegrowVoice` |
| `Dust/CosmicDustRegrowthController.cs` | Delay coroutines, step gate, void-grow coroutines; `CancelAll()` |
| `Dust/DustClaimManager.cs`, `ClaimedFootprint.cs` | Cell reservations ("is this cell reserved?"); footprint diffing for ships, stars, corridors |
| `Dust/CosmicDustVehicleReservationController.cs`, `CosmicDustCorridorReservationController.cs` | Ship keep-clear pockets; corridors to the star and exits |
| `Dust/CosmicDustColliderSuppressionController.cs` | Vehicle-overlap collider suppression |
| `Dust/DustResistanceResolver.cs` | Carve / drain resistance per cell |
| `Dust/DustClearSource.cs` | Why a cell was cleared |
| `Dust/DustReachability.cs` | Clearance-aware 0-1 BFS (blocks, vines, StarPool, note reach) |
| `Dust/DustGridMath.cs` | `Dirs4`, `FillDisk`, `HexGrid.Directions` |
| `Dust/DustParticleRewriteBudget.cs` | Per-frame cap on live-particle rewrites |
| `Dust/CosmicDustParticleEmissionSystem.cs`, `CosmicDustTintDiffusionSystem.cs` | Emission; tint diffusion between neighbours |
| `Dust/CarveEnergyAccumulator.cs` | Carve energy for drum intensity |
| `Dust/CosmicBlockField.cs` | Cosmic Blocks controller |
| `Dust/CosmicDust.cs` + 16 partials | Per-cell visuals and collision: `.Collision` (boost contact, drain, carve pressure), `.Lifecycle` (grow-in fade), `.Flower`, `.Legibility` (rest tint), `.CoreHaze`, `.BlockForm`, `.PassageForm`, `.TintPulse`, `.TrapShell`, `.TrapBubble`, `.DrainJiggle`, `.VehicleCompression`, `.ResistancePreview`, `.SpriteScale`, `.ColliderVisibility`, `.Energy`, `.Helpers` |

## Cell model
```
Empty ──(delay ok)──▶ PendingRegrow ──(step gate)──▶ Regrowing ──(collider delay)──▶ Solid
  ▲                        ▲   │                          │                              │
  │                        └───┴──── veto: re-enqueue ◀───┘                              │
  └──── fade-out / instant hide ◀── Clearing ◀──────────── ClearCell ◀─────────────────────┘
```
| `CellFlags` | Meaning |
|---|---|
| `ForceGrayRegrow` | Regrow as None, never earn a tint (note flight / escape, SuperNode) |
| `ZapForceGray` | Same, for star and track drains |
| `VoidGrow` | Cell came from the gravity void |
| `PlayerCarved` | Last cleared by a ship (legibility, flowers) |
| `Solid` | Unbreakable (interstitial walls) |
| `RoleBlocked` | Cosmic Block; `ClearCell` refuses it |

Side sets: `_permanentClearCells` (never regrow this motif: filler, craters, interstitial gaps, star cell), `_surplusClearCells` (role cells carved beyond what the Stars need; open for the motif), `_heldRegrowCells` (star-drained, held until the node dies), `_pendingRegrowSource` (gates the flower bloom).

## Lifecycle
**Identity.** Cells spawn with `role = None` and a darkened preview of their `hiddenRole` (territory ground truth). A ship carve (`FinalizeVehicleCarve`) promotes the hidden role, so the cell regrows in its true colour with charge (if it regrows: see Surplus carves). `GetCellShownRole` answers "what role does this cell belong to?" as the live role, else the imprint's role or hidden role; the Burrower uses it so it never digs its own role's unrevealed dust. `hideDustColorAtSpawn` (default off) turns the preview off.

**Clearing.** Every removal goes through `ClearCell` with a `DustClearSource`:
| Source | Caller | Regrow |
|---|---|---|
| `VehiclePlow` | `ChipDustByVehicle` / `CarveDustByVehicle` | Normal; promotes role; the only source that blooms a flower (plus `CollectableBombBlast`) |
| `StarDrain` | `ZapClearCellHeld` (star tentacle) | Held until the discovery node resolves |
| `TrackFilled` | `ClearAndHoldRoleCells` (SuperNode fill) | Held across the role |
| `CollectableArrival`, `CollectableEscape`, `SuperNode` | `CarveCellPreserveGray` | Gray, uncharged |
| `CollectableBombBlast` | `TriggerDiscardBlast` | `bombPermanentClearRatio01` become craters; the rest regrow |
| `StarBurrow`, `Zap`, `System`, `DiscoveryFailed` | Star nav, misc, budless resume | Normal |
Generic filler never regrows once cleared, and a ship or bomb carve of a role cell regrows only while a Star still needs the food (below). Notes no longer clear dust on commit or on landing.

**Surplus carves stay open** (`regrowOnlyWhatStarsNeed`, on). When a blooming carve (plow or bomb) asks to regrow:
- *Need* = the remaining zaps of every live Star of that role, plus `foodRegrowSurplus` (2).
- *Supply* = the flowers a Star of the role can reach now, plus blooming regrows already on their way (vetoed ones don't count).
- If supply covers need, the cell stays open for the rest of the motif and shows no seed. A budless territory resume lifts this.
- With no live Star of the role, cells regrow as normal.

So over-carving reshapes the maze for good. Verbose log: `[DUST:PERSIST]`.

**Regrowth pipeline.**
1. `RequestRegrowCellAt` drops suppressed / held / permanent / already-solid cells, applies the role gate (a cell whose territory role is not `Normal` never schedules), applies the surplus rule above, and resolves the delay: always `regrowDelaySeconds` (3 s).
2. `CosmicDustRegrowthController` waits the delay. Vetoes go through one predicate, `IsRegrowBlocked` (`RegrowVeto`: KeepClear, Note, Vault, SpawnGrid, Star, Ship): keep-clear waits for release, others retry after 0.5 s. A Star's own keep-clear pocket doesn't veto a bud of its own role; the Star's body still does.
3. Step gate: each drum step adds `regrowCellsPerStep` to a budget (banks up to 2 steps).
4. `CommitRegrowCell` resolves the role (`ResolveRegrowVoice`: force-gray → None, filler → None, hidden voice if active, imprint voice, neighbour plurality, least-dense), picks the tint, blooms the flower if the source was `VehiclePlow`, then enables the collider after `regrowColliderEnableDelaySeconds` (0.2 s). The cell fades in (`GrowInAlphaRoutine`) instead of popping.

**Seeds that can't regrow.** A carve seed whose cell stays vetoed wilts after `DustSeedField` `wiltGraceSeconds` (0.6 s) and recovers if the veto lifts. After 3 s it logs `[DUST:SEED]` with the veto reason.

**Orphan heal.** A cell marked Solid with no dust object or no energy units would be an uncarvable invisible wall, so a ship's chip breaks it at once (`[DUST:ORPHAN]`).

**Role regrowth states** (`RoleRegrowState`):
| Event | Effect |
|---|---|
| Motif begins | All roles Normal |
| Star reaches its zap quota | Role **Suspended**; the star hands its hold to the node it ejects |
| Node captured | Stays suspended |
| Node escapes / expires, SuperNode, star destroyed, or a captured burst ends without filling its ring | Once no hold is live, resume **budless**: empty territory regrows role-tinted with no flower; standing flowers wilt. A stale harvested flag (earlier capture whose burst already ended) no longer blocks this |
| **Starvation guard** (~1 s, `TickRoleStarvationGuard`) | For each role with a hungry Star (`ShowsHungerTendrils`), no live hold and no live harvest: Suspended → budless resume (`reason=orphan-suspend`); Normal with nothing carvable (`GetRoleSupply`: no bloomed/revealed/unrevealed/held) → empty territory regrows budless (`reason=no-carvable`). Cells already counting down are left alone. Logs a `[DUST:ROLE] starvation guard` warning |
| Ring completes | Role **Blocked**: its dust becomes Cosmic Blocks |
| Role released (next ring) | Blocks revert; empty cells resume (with buds) |

**Legibility (rest tint, `CosmicDust.Legibility.cs`):** bright = role cell with a bloomed flower (the only star food); darkened by `hiddenRoleColorDarken01` = unbloomed role cells and `None` cells hiding a role; raw = filler and interstitial walls. Use `RestTintRaw`, not `CurrentTint`, when blending and writing a colour back. Uncarveable role-less dust uses `inertBlockTint` only. Core/haze: a cloned ~1-cell "DustCore" layer shows the solid core; the haze is dimmed.

**Cosmic Blocks** (`CosmicBlockField`, `.Blocks`, `CosmicDust.BlockForm`):
- When a ring completes (`OnBinFilled` → `BinRingController` → `CosmicBlockField.OnRingCompleted`), the previous role's blocks revert and every Solid cell of the completed role becomes a block in place. Filler, interstitial walls and ship-overlapped cells are excluded. Swaps coalesce to once per frame. If no other role still has unfilled bins, no new wall goes up.
- A block is `RoleBlocked` (refused by every clear choke point and by ship chipping) and swells ×`roleBlockParticleSizeMul`. It is never star food. The look ripples in (random 0–0.3 s delay, 0.4 s swell, budgeted frames).
- **No-trap guarantee:** `DustReachability` routes from the first ship to the other ships, on-screen stars, live notes and queued destinations with ship clearance `rc = max(1, ceil(widestShipRadius / cellWorld))`. Cells near the cheapest route become **passage form** (inert gray, carvable, not star food) instead of blocks. Regrowing cells join the wall only if `CanBlockWithoutTrapping` passes. A 0.5 s watchdog (`EnsureTargetsReachable`) opens doorways to anything that drifts out of reach, including a role whose dust is entirely sealed.
- While a track has a live burst, random blocks flash toward white, faster with the burst's progress.

**Particle rewrite budget:** rewriting a cell's live particles is the expensive part of dust visuals. Intermediate animation frames call the budgeted paths (`ApplyDisplayedTintAnimated`, budgeted `SetDustColorAllParticles`, `ApplyBlockSizeMul(budgeted: true)`), which ask `DustParticleRewriteBudget.TryRewrite` (target 48 cells/frame). The final frame of every animation bypasses the budget, so a throttled cell never ends mid-colour. **Rule for new dust animations: intermediate frames budgeted, last frame unbudgeted.** Exception: the interstitial rainbow pulse does one unbudgeted rewrite per frame capped at 16 particles per cell, so the whole maze changes in unison.

**Teardown:** `HardStopRegrowthForBridge` (suppress, release blocks, flush held cells, cancel coroutines) and `BeginSlowFadeAllDust` at the bridge; `ResumeRegrowthAfterBridge` at the next motif; `ClearMaze` before a rebuild. Cell GOs are pooled for the session.

## Data flow
| Method | Called by |
|---|---|
| `ChipDustByVehicle` / `CarveDustByVehicle`, `SetVehicleKeepClear` / `ReleaseVehicleKeepClear` | `Vehicle` plow |
| `ZapClearCellHeld` / `ReleaseHeldCells` | `PhaseStarDustAffect` / `DiscoveryTrackNode` |
| `CarveCellPreserveGray` | `Collectable` flight and escape, `SuperNodeTrackNode` |
| `TriggerDiscardBlast` | `Collectable.Bomb` |
| `GrowVoidDustDiskFromGrid` | `GravityVoidController` |
| `BeginShockwaveFromCenter` | `DrumTrack.BassDrop` |
| `GetCarveEnergy01` | `DrumTrack.BeatIntensity` |
| `HardStopRegrowthForBridge`, `BeginSlowFadeAllDust` / `ResumeRegrowthAfterBridge`, `ApplyActiveRoles` | `BridgeCoordinator` / `SceneFlowCoordinator` |
| `TryFlashSolidCell` | Block shimmer, locked path exits |
| `PaintDustExhaust` | No live caller (discovery-node calls are commented out); pinned to 1 unit |

## Config & tuning
`Resources/Config/Dust & Maze/Gameplay/CosmicDustGeneratorConfig.asset` (gameplay):
| Header | Knobs |
|---|---|
| Regrowth | `regrowDelaySeconds` 3, `regrowCellsPerStep` 1, `regrowColliderEnableDelaySeconds` 0.2, `regrowOnlyWhatStarsNeed` on, `foodRegrowSurplus` 2 (these two are C# defaults, not yet written to the asset) |
| Regrow Veto | `regrowVetoRetryDelaySeconds` 0.5 |
| Grid & Collision, Spawn | `cellClearanceWorld`, spawn frame budget |
| Cell Animation Timing | grow / clear / fade timing (`dustTimings`; the carve fade also sets how long a cell stays Clearing) |
| Gravity Void, Gravity Void Density Throttle | ring width, spread, grow-in, ripple; throttle |
| Generic Fill Resistance | `none*` resistance for role-less dust |
| Role Territory, Topology, Motif Density Normalization | see [mazes-territory.md](mazes-territory.md) |

`Resources/Config/Dust & Maze/Visual/CosmicDustLookConfig.asset` (presentation):
| Header | Knobs |
|---|---|
| Legibility: core / haze, hardness grain | core layer size, haze dimming, packed vs loose grain by resistance |
| Legibility: tints | `mazeTint`, `genericFillTint`, `inertBlockTint`, `hideDustColorAtSpawn`, `hiddenRoleColorDarken01` 0.55 |
| Visual: cell look, zap clear | `dustFootprintMul`, `hexGrowInSeconds`, gravity void visual scale, zap fade / scale-out |
| Visual: tint diffusion | neighbour tint spread |
| Visual: maze rainbow pulse | wisp-consume pulse |

Block swell (`roleBlockParticleSizeMul` 4) is a serialized field on the `CosmicDustGenerator` component, not a config asset.

Per role (`MusicalRoleProfile`): colours, carve/drain resistance, bomb radius and crater ratio (`maxEnergyUnits` was removed 2026-12-09; every role cell is 1 unit). The per-role `regrowthDelay` field is stale and unread. Cell-visual knobs (flower, compression, emission, jiggle; 35–50) are still on the `CosmicDust` prefab components.

## Debug & tools
- `[DUST:PERSIST]`, `[DUST:SEED]`, `[DUST:ORPHAN]` (above); `[DUST:ROLE]` starvation guard; `[DUST:SUPPLY]` (role supply for stars), `STUCK` probe, `[TRAP:PAD] invisible solid dust`.
- `MotifEnergyReport` / `MotifTrapDifficultyReport` under `Tools/Astral Planes/` run the maze build offline.

## Open items
- F5: repeated clears on an already-empty cell restart its timer, so a nosing ship can hold a cell open indefinitely. A design question: [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md).
- F6: `CancelRegrow` leaves the cell in the step queue; re-enqueue spends 2 budget on one cell.
- F7: clears during suppression are dropped with no record.
- F9: void growth runs outside the regrow pipeline.
- The regrow-delay override plumbing is unused (F3): every caller passes −1. See [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md).
- "May dust grow here?" is asked 5 ways (complexity T2-13, open).
- Scene/prefab reserialize still pending for stale keys (`regrowthDelay`, `dustTiming`).
- History: [DUST_LIFECYCLE_AUDIT.md](../audits/DUST_LIFECYCLE_AUDIT.md), [LEGIBILITY_AUDIT.md](../audits/LEGIBILITY_AUDIT.md) A1–A3, [VARIABLE_AUDIT.md](../audits/VARIABLE_AUDIT.md).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
