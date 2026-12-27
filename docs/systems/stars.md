# Stars: StarPool & PhaseStar

## Purpose
Each active role has a **Star** (`PhaseStar`; player-facing text always says "Star"). It swims through the maze, reaches vine tentacles into its role's bloomed dust, and drains one cell per note it needs. Once charged, a poke from a ship ejects a discovery node (or a SuperNode) that carries the role's notes. `StarPool` spawns the stars, holds the motif's ejection budget, serializes ejections and decides when the harvest is done so the bridge can fire.

## Owning code
| File | Responsibility |
|---|---|
| `Phase/Star/StarPool.cs` | Pool init, active/paused stars, nearest-star query, teardown |
| `StarPool.Spawning.cs` | `Tick`: one star per active role from motif start; spawn spread and reachability; `CanStarCommitEjection` |
| `StarPool.EjectionEvents.cs` | `OnStarMineNodeResolved`, `HandleCollectableBurstCleared`, `DespawnLeftoverStars` |
| `StarPool.BridgeGate.cs` | `CheckBridgeGate`, `CompleteMotifHarvestBudget`, restart-on-empty recovery |
| `Phase/Star/StarDestroyRelay.cs` | Destroy notification |
| `Phase/Star/PhaseStar.cs` | State model header, orchestration, wiring |
| `PhaseStar.DormantState.cs` | Dormant entry, tentacle activation delay |
| `PhaseStar.ZapState.cs` | Charge axis: Seeking → Zapping → WaitingForRetract → ReadyLatched → Ejecting; regrow hold |
| `PhaseStar.ArmingState.cs` | `PhaseStarArm`, `CanArm`, `ShouldDisarmForGlobalGates`, burst-hidden enter/exit |
| `PhaseStar.EjectionLogic.cs` | `SpawnNodeCommon`, `SpawnSuperNodeCommon`, `ShouldSpawnSuperNodeForTrack` |
| `PhaseStar.PokeFeedback.cs` | Rejected-poke head-shake, sleep visual |
| `PhaseStar.SuperNodeTell.cs` | Role-striped ring when the next ejection would be a SuperNode |
| `PhaseStar.RoleResolution.cs`, `.PreviewShard.cs`, `.DiamondBody.cs`, `.VisualUpdate.cs`, `.Diagnostics.cs` | Role and target track (a ByVoice role, i.e. more than one track for the role, cycles ejections to the first voice whose bin isn't allocated; since 2026-12-08 it counts the motif's tracks instead of asking `MusicalRoleProfileLibrary`), preview shard, body, visuals, logs |
| `Phase/Star/PhaseStarMotion2D.cs` (+ `.Swim.cs`, `.Persona.cs`, `.Unwedge.cs`) | Movement integration, screen containment, maze steering, jellyfish swim, personality hooks, escape from sealed pockets |
| `Dust/DustOpenPocket.cs` | Measures open pockets in ship footprints and finds the nearest roomy one |
| `Phase/Star/Personalities/*.cs` | Star personalities (see Personalities below) |
| `Phase/Star/PhaseStarCravingNavigator.cs` | Target acquisition and steering intent |
| `Phase/Star/PhaseStarGridPathfinder.cs` | Multi-goal BFS (nearest by path), throttled, buffer reuse |
| `Phase/Star/StarSpawnReachabilityWeighter.cs` | Spawn bias toward ship-reachable space |
| `Phase/Star/PhaseStarDustAffect.cs` (+ `.Vine`, `.TargetAcquisition`, `.TentacleLifecycle`, `.LineRendering`, `.Gradients`, `.Buds`) | Drain tentacles, keep-clear pocket (one per Star; claims cells against regrowth whenever the Star is solid on screen, charging or ready, and is released while parked; does not remove standing dust). Dust also never regrows under a solid Star (`IsRegrowBlocked`), but a bud of the Star's own role may regrow inside its pocket. Buds/tendrils |
| `Phase/Star/TentacleVineRoute.cs` | `TentacleVineRoute` + `TentacleVinePlanner` |
| `Phase/Star/PhaseStarVisuals2D.cs` | Bright/dim/hidden/sleeping states, not-ready shake |
| `Phase/Star/PhaseStarInteractionState.cs` | Poke interaction state |
| `Phase/Star/PhaseStarConfig.cs`, `PhaseStarBehaviorProfile.cs` | Shared tuning; per-star-type tuning |

## State model
Two axes plus stacking overlays (documented at the top of `PhaseStar.cs`; deliberately not one enum):
- **Lifecycle** `_state`: `Dormant` (charging; ships pass through) → `WaitingForPoke` (awake). `_pendingDormantActivation` = committed to waking, survives a dormant re-entry.
- **Charge** `_zapProgressState`: Seeking → Zapping → WaitingForRetract → ReadyLatched → Ejecting.
- **Arm** `_arm` (`PhaseStarArm`): Unarmed | Armed | Disarmed for NodeResolving / CollectablesInFlight / ExpansionPending / SiblingActive. All writes go through `ArmNext` / `Disarm` / `SetUnarmed` / `ClearDisarmReason`.
- **Overlays:** `_burstOffScreen` (hidden while a burst's notes fly), `_awaitingCollectableClear` (node resolved; hold until its burst clears or times out).

## Lifecycle
1. **Spawn.** Every active role keeps a star from motif start (buds show how many flowers it needs before any dust is carved), except the role currently walled in Cosmic Blocks (`CosmicDustGenerator.BlockedRole`): its star is not respawned until the wall moves. The first wave spreads across the maze, skipping trap cells and small pockets beside a trap (`minSpawnOpenCells` 8); later stars swim in from off-screen and turn solid only once inside the open pocket they were sent to. A slot refills when emptied; a failed spawn retries after a delay instead of rescanning every frame.
2. **Charge (Dormant).** The navigator starts at once; tentacles wait `tentacleActivationDelay`. One tentacle per available role cell, capped at the payload (`RemainingZapCount` minus in-flight tentacles). Targeting needs `IsVisuallyPresentForTargeting()`: a role cell with a bloomed flower, not a block or passage. Each drained cell goes through `ZapClearCellHeld` and is credited immediately (`CreditZap`). At quota the star latches `ReadyLatched` and suspends its role's regrowth (see [dust-grid.md](dust-grid.md)).
3. **Wake & poke.** Readiness is zap-count only; `_displayedCharge01` is a visual lerp. A poke calls `StarPool.CanStarCommitEjection(isSuperNode)` = no node pending, no unresolved sequence, and (SuperNode or budget > 0). Rejected pokes play the head-shake (rate-limited 0.25 s; internal guards stay silent).
4. **Eject.** `ShouldSpawnSuperNodeForTrack` (target track `IsFullyExpanded`: full width and every bin completed this motif; and `MotifProfile.alternateChordProgressionProfile` set) picks a SuperNode; otherwise a `DiscoveryTrackNode`. The drained cells go to the node (`AttachHeldDustBatch`) along with the role's regrow hold. The node carries the same NoteSet the zaps were counted from; a mismatch logs a `[PhaseStar:Zap]` warning.
5. **Resolve.** `_mineNodePending` clears by one of four paths: normal burst (`hadNotes:true` spends one harvest), empty-burst race (no spend), SuperNode (no spend), expired/escaped node (no spend). The star re-arms after its burst clears.
6. **End.** At budget 0, `DespawnLeftoverStars` explodes the rest; `CheckBridgeGate` passes when no live or paused stars and no unresolved sequence remain. Zero captures with every loop empty restarts the motif (`BuildPhasePlan`) instead of bridging.

**One sequence in flight at a time, across all roles.** The budget (`_remainingEjectionsTotal`, from `MotifProfile.nodesPerStar`) is global, not per role. A per-role ledger was considered and rejected.

**Sleep:** while an armed star is blocked by work elsewhere (pickup lock, pending expansion, budget gate) or paused for a sibling, it shows desaturated diamonds at ×0.25 rotation.

## Personalities
Each Star draws a personality when it spawns (`MotifProfile.starPersonalities`, weighted; an empty list uses `starBehavior` for every Star). The personality changes both phases before capture; the full spec and catchability rules are in [STAR_GAMEPLAY_AUDIT.md](../audits/STAR_GAMEPLAY_AUDIT.md) §4.

| Personality | Charging (ghost swim) | Ready (solid, until poked) |
|---|---|---|
| Wanderer (Default Star Behavior / Fast / Quick) | The shared swim | The shared drift |
| Curious | Swims to the nearest ship, never shy | Hovers by a ship at a standoff |
| Teaser | Keeps a distance band from the nearest ship | Retreats along corridors; the band shrinks each retreat until it gives up |
| Skittish | Strong shyness, harder strokes near ships | Dashes to the farthest reachable cell; stamina per dash; rests when tired |
| Beat Dancer | Sharp stroke every beat, stops dead between | Hops one cell per beat, still between hops |
| Nester | Swims to a ship-reachable pocket and holds there | Parks in the pocket |
| Patroller | Strokes along a loop | Loops corners (or circles the ring centre) at steady speed |
| Burrower | Swims through dust, carving | Wanders through dust, carving |

**Burrower tells** (the only Star that clears dust; `PhaseStarLookConfig` → Legibility: Burrower): a spinning **drill crown** of shards around the Star from spawn (`PhaseStar.BurrowCrown.cs`, spins faster while digging); dust two cells ahead **shudders** and brightens before it is dug (`CosmicDust.BeginDrainBuildup`); each dug cell **bursts** outward along the heading (`CarveCell` pre-explode with a burst direction). All three key off `PhaseStarDustAffect.Burrows`, so a Burrow-mode maze would show them too.

- **Code:** `Phase/Star/Personalities/` (`StarPersonality`, `SwimIntent`, `StarPersonalityBehavior`, `ShipAwarePersonalities.cs`, `MazeAwarePersonalities.cs`); host helpers in `PhaseStarMotion2D.Persona.cs`. The swim applies the personality's `SwimIntent`; the ready tick uses its velocity only while `PhaseStar.IsCatchableNow` (armed, not sleeping), else the shared drift.
- **Playtest:** `Tools/Astral Planes/Star Personality/…` forces every new Star to one personality (`StarPersonalityOverride`, editor only). `[STAR:PERSONA]` logs each Star's draw; VerboseLogging adds dashes, retreats, nests and loops.

## Movement
- **Swim (charging):** jellyfish stroke on its role's drum step: tendrils pull in, eased thrust along a slowly turning heading, then glide. Curious about a nearby ship, shy when one comes close.
- **Navigation modes** (`PhaseStarNavMode`, on `MazePatternConfig.starNavigation`): Direct, CorridorFollow (BFS), LaneGlide, RingOrbit (BFS + tangential swirl), Burrow (carves ahead). `Auto`: FullFill→Burrow, ClearBoxes/CA/Tunnels→CorridorFollow, RingChokepoints→RingOrbit, DiagonalLanes→LaneGlide, DrunkenStrokes→Direct.
- **Physics rules:** the star is a Dynamic body stopped by dust. Parked while collider-less (`SetParked`); kinematic only while crossing the border on entrance; no idle position writes (only out-of-bounds correction, onto the nearest open cell); velocity into an adjacent dust face is stripped (`StripVelocityIntoDust`). Burrow still tunnels by design.
- **Sealed-pocket escape:** every 0.5 s an unparked Star, charging or armed, checks the room around it. If it has room for at most `sealedPocketMaxCells` (5) ship footprints for `sealedEscapeSeconds` (3 s), it swims through the dust to the nearest roomy, trap-free pocket, accepting smaller ones if there is none. A Star walled in by regrowth can always be reached again. Logs `[STAR:SEALED]`.

## Vines
Each tentacle routes with `DustReachability` at clearance 0 (open = 0, dust = 1; first pass protects the star's own role dust), string-pulled to a few corners. `nodes[0]` is re-pinned to the star each tick and the rest stays fixed in the world, so bumping the star stretches the root. A blocked vine stalls and bores one cell (`StarBurrow`), or gives up at Cosmic Blocks after a timeout. LineRenderers share `SharedMaterials.SpriteDefault` unless `tentacleMaterial` is set.

**Timing (12-10).** A vine grows its whole planned route (meander and detours included) in `1/tentacleGrowSpeed` s (0.4 s); bores add on top. Then contact `minContactTime` (0.5 s) + buildup `drainBuildupSeconds` × cell HP (0.25 s) → zap, and the vine retracts **immediately** (`tentacleRetractSpeed` 8 u/s) while the siphon packet (`siphonTravelSeconds` 0.5) rides home. About 1.6 s per zap.

**Push to drain.** The Star can be pushed in toward a draining target. `TryRootShortcut` collapses one grown root-end corner per tick once the Star has a dust-free line past it, so the vine really shortens (the far structure never changes). Draining runs at `drainRate` = 1 at `lengthAtLock` → `proximityMaxDrainSpeedup` (3×) at `proximityFullCells` (1.5 cells); it never drops below 1×, and vines that lock on already short get no bonus. The Star's own lock-on drift counts too. Tell: the vine's flow pulse pumps at `tentacleFlowSpeed × drainRate`.

## Data flow
- Listens: `InstrumentTrack.OnCollectableBurstCleared` (the pool; the star polls for notes in flight), node `OnResolved`, `DrumTrack.OnLoopBoundary`, `DrumTrack.OnStepChanged` (swim).
- Calls: `CosmicDustGenerator.ZapClearCellHeld` / `ReleaseHeldCells` / `SetStarKeepClear`, `GameFlowManager.AnyCollectablesInFlightGlobal`, `GameFlowManager.BeginMotifBridge` (via the gate).
- `PhaseStar.Live` lists live stars (block doorways, tutorial).

## Config & tuning
| Knob | Where |
|---|---|
| Charge timing, swim (stroke rhythm, curiosity, bump, entrance, spread), motion, targeting, tentacles (zap cadence, drain buildup, grow/retract/dissolve, vine routing and boring) | `Resources/Config/Phase & Star/Gameplay/PhaseStarConfig.asset` sections 1–5 (all stars, gameplay) |
| Charge display, disarmed / not-ready / sleeping tells, body spin and tilt, tentacle line look, siphon, shimmer, idle tendrils, swim tendril accents (per-role pull-in, beat flick, trail, lean) | `Resources/Config/Phase & Star/Visual/PhaseStarLookConfig.asset` (all stars, presentation) |
| Personality and its parameters, wander speed, keep-clear radius, spawn bias, ejection prefab | `Resources/Profiles/Star Behavior/*.asset` (`PhaseStarBehaviorProfile`, per Star) |
| Which personalities a motif's Stars draw | `MotifProfile.starPersonalities` (weighted) |
| Nav mode and multipliers, keep-clear offset, path lookahead, burrow | `MazePatternConfig.starNavigation` (per maze) |
| Ejection budget | `MotifProfile.nodesPerStar` |

Components read config through properties; if unassigned, the Resources asset is loaded.

## Debug & tools
- `[StarPool] CheckBridgeGate: …` (VerboseLogging) says which gate held.
- `[STAR:TARGET]`, `[STAR:SEALED]`, `[PhaseStar]`, `[PhaseStar:Zap]`, `[DUST:SUPPLY]` (role supply), `[MOTION:HOP]` (`MotionHopProbe`, VerboseLogging: a tick where the star jumps > 1 cell or its centre crosses dust).

## Open items
- 12-08 playtest: a star with tentacles jumped and regrew them; capture `[MOTION:HOP] owner=Star:…` + `[PhaseStar]` next time.
- `_ejectionInFlight` is effectively never observed (left in place).
- ~66 config forwarders (`float x => Cfg.x`) in the star components (complexity T2-15, open).
- `PhaseStarMotion2D.TickSwim` (149 lines) is on the long-method list.
- `isMineBurst` fragility is an accepted risk.
- History: [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) T3-7, [STAR_NODE_MOTION_AUDIT.md](../audits/STAR_NODE_MOTION_AUDIT.md), [LEGIBILITY_AUDIT.md](../audits/LEGIBILITY_AUDIT.md) B1/B2/B4.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
