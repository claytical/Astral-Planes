# Track nodes: DiscoveryTrackNode & SuperNode

## Purpose
A Star's ejection becomes a **track node** that ships chase. A `DiscoveryTrackNode` is a destructible shard whose `NoteSet` drives its behaviour; ramming it to zero strength releases the role's notes as a collectable burst. A `SuperNode` is the rarer alternate outcome: a multi-track bonus round of `SuperNodeTrackNode` chasers that fill whole tracks on contact. Both inherit from `TrackNode`.

## Owning code
| File | Responsibility |
|---|---|
| `Gameplay/Mining/TrackNode.cs` | Abstract base: 8-direction scan (`RunDirectionScan` + abstract scoring hooks), loop-boundary expiry, stall *sampling* (`TrySampleStall`), resolve-once guard, `Rotate` |
| `Gameplay/Mining/DiscoveryTrackNode.cs` | Strength, outcome, held dust batch, `[NODE]` telemetry |
| `DiscoveryTrackNode.Locomotion.cs`, `.Drifting.cs`, `.Fleeing.cs`, `.Containment.cs`, `.Resolution.cs` | Movement loop, states, grid-sweep containment, depletion / expiry / escape |
| `Gameplay/Mining/DiscoveryTrackNodeFleeGapFinder.cs` | BFS to a side-column exit |
| `Gameplay/Mining/DiscoveryTrackNodeDustInteractor.cs` | Pushes an embedded node back to its last open cell; dust drag |
| `Gameplay/Mining/DiscoveryTrackNodeBehaviorCategory.cs` | Role → Deliberate / Orbital / Darting / Rhythmic |
| `Gameplay/Mining/DiscoveryTrackNodeLocomotionProfile.cs` | Per-role locomotion SO |
| `Gameplay/Mining/DiscoveryTrackNodeConfig.cs` | Shared node config (expiry blast, in-dust feel, character animation) |
| `Gameplay/Mining/DiscoveryTrackNodeCharacterVis.cs` | Spin / wobble look |
| `Gameplay/Mining/TrackNodeLifetimePips.cs` | Expiry pips (read-only display) |
| `Gameplay/Mining/GridSweepContainmentUtility.cs` | Stops at the last open sample, faces the normal |
| `Gameplay/Mining/MotionHopProbe.cs` | `[MOTION:HOP]` probe (stars and nodes) |
| `Gameplay/Mining/SuperNode.cs`, `SuperNodeTrackNode.cs`, `SuperNodeTrackNodeConfig.cs`, `SuperNodeSteeringMath.cs` | SuperNode bonus round |
| `Gameplay/Core/Vehicle.Damage.cs` | Hit damage and knockback on the node |

Prefab names don't match class names: the SuperNode prefab is `Prefabs/Interactable Objects/Major Discovery.prefab` (wired via `Star.prefab.superNodePrefab`); the `SuperNodeTrackNode` prefab is `Idea.prefab`.

## Roles
| Role | Category | Identity |
|---|---|---|
| Bass | Deliberate | Slow, holds its own territory (`territoryAffinityWeight` 1.2); 4–5 hits for most ships. You pay for it in hard Bass dust |
| Groove | Rhythmic | Beat-snapped burst/pause; catch it in the pause |
| Harmony | Orbital | Orbits and loops back (`orbitalTurnBias`, perpendicular curl). Flees at 3 → 4.5 by pitch (since 2026-12-08; it used to be fixed at 3) |
| Lead | Darting | Dodges a closing ship before its first hit (`TryDodge`); strength 40, one solid hit captures. Knockback ×0.35 |
| Rhythm | Rhythmic | A lighter Groove |

## DiscoveryTrackNode lifecycle
1. **Spawn** from `PhaseStar.SpawnNodeCommon`, holding the star's drained cells (`AttachHeldDustBatch`) and its role regrow hold. Registers with `DrumTrack`.
2. **Move (FixedUpdate):**
```
[MOTION:HOP] probe (VerboseLogging)
grid-sweep containment
  → refresh nearest ship → Lead dodge (Darting, un-hit only)
  → corridor lookahead (wall avoidance; rescans via TrackNode.RunDirectionScan)
      → same-role territory bias, flee-vehicle avoidance (evasionCells × maze evasion)
  → locomotion (force toward desired velocity; × maze speed or flee multiplier)
  → stall escape (TrackNode.TrySampleStall detects; direction stays here)
  → boundary clamp (dust-aware NudgeOutOfDust)
```
   It does not carve. It navigates open corridors contained by dust, but every dust cell it pushes into is repainted to the node's role (`DiscoveryTrackNodeDustInteractor.OnDustEnterGrid`), so chases slowly move territory. Fleeing speed runs base → max by the current note's pitch in the track's range.
3. **Hit:** strength −= `Vehicle.GetForceAsDamage()`. Each hit resets the expiry counter, starts the stun dash, flips the node to Fleeing, and knocks it back by `shipMass × speed × 0.5 × knockbackScale`.
4. **Resolve:** depleted → `InstrumentTrack.SpawnCollectableBurst`; or expires on the first loop boundary at least W seconds after spawn or the last hit (W = `MotifProfile.captureWindow` tier via `DiscoveryTrackNodeConfig`; `TrackNode.StartExpiryWindow`; `[NODE] expire` verbose log); or escapes through a side gap. `ReleaseHeldDustOnce` on resolve and destroy returns the star-drained cells to regrowth. `OnResolved` → `PhaseStar` / `StarPool` (see [stars.md](stars.md)).

**Expiry pips** (`TrackNodeLifetimePips`): one translucent disc per loop boundary left before it expires; the outer disc fades at each boundary; discs re-emanate on a hit; constant world size.

## SuperNode lifecycle
- **When:** the star's target track is `InstrumentTrack.IsFullyExpanded` (full width, every bin completed this motif) and the motif has `alternateChordProgressionProfile`. A role-striped ring around the star tells the player in advance.
- **Spawn** (`SpawnSuperNodeCommon`): `difficulty01` from harvests so far; one `SuperNodeTrackNode` chaser per other active track not yet fully expanded, in a ring. No shard tracks → resolves the same frame.
- **Chasers:** dust-seeking wander that favours dust of its assigned role (raycast scoring via `TrackNode.RunDirectionScan`), flees ships, burst/pause, wall-hugs, random 140–200° stall flip, loop-boundary expiry. On matching dust it carves gray (`CarveCellPreserveGray`, source `SuperNode`, never feeds a star). On ship contact, `Collect()` → `AssignedTrack.InstantFillAllBins(toMaxCapacity: true)`.
- **Resolve:** each chaser decrements `_pendingChaseCount`; at zero `SuperNode.OnResolved` fires. The star mirrors the fill for the target track and enters the same await-clear tail. `MotifRingGlyphApplicator.SetSuperNodeMode(true)` keeps the ring stack visible while bins fill.
- **After:** a full sweep clears Stars and dust at the next boundary and ends the motif (`SuperNodeCompletionCoroutine`). A partial catch skips that cleanup: filled rings live as long as harvested ones and the remaining harvest budget stands. Reachable only at `nodesPerStar` ≥ 9, which today means Parallax Garden (12), a motif the current Phase Library doesn't include ([STRATEGY_AUDIT.md](../audits/STRATEGY_AUDIT.md)).

**What `TrackNode` deliberately does not share:** the scoring formula (grid dust lookups vs. raycasts), gap finding (discovery only), stall-escape direction, boundary clamping, and when-to-rescan gating. Merging these was the top regression risk when the base was designed.

## Config & tuning
| Layer | Where | Knobs |
|---|---|---|
| Per role | `Resources/Config/Discovery Nodes/Gameplay/<Role> Discovery Profile.asset` (`DiscoveryTrackNodeLocomotionProfile`; each role's `MusicalRoleProfile.mineNodeLocomotionProfile` points at it) | `baseSpeed`/`maxSpeed`, `acceleration`, `braking`, `turnRate`, `hesitation`, `dustPenalty`, `strength`, reaction/commit/jitter, `fleeCommitment01`, stall/risk, `hitStunDuration`, `hitStunSpeedMultiplier`, `knockbackScale` |
| Category behaviour | `Resources/Profiles/Movement Archetypes/<Role> Movement.asset` → Discovery Node | `territoryAffinityWeight`, `orbitalTurnBias`, burst/pause, `dodge*` |
| Per instrument | `MusicalRoleProfile.evasionCells` | Evasion and dodge radius |
| Per maze | `MazePatternConfig` → Discovery Navigation (`Auto` = preset per pattern, or Custom) | speed / flee / turn / commit / evasion multipliers |
| Shared | `Resources/Config/Discovery Nodes/Gameplay/DiscoveryTrackNodeConfig.asset` | Expiry blast, capture-window tier seconds (14 / 10 / 7 / 5 / 3.5), in-dust drag (`dustDragScalar`, `escapePushForce`) |
| Shared look | `Resources/Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig.asset` | Rhythm outline sprite, character animation (spin, face turn, wobble) |
| Hit damage | `ShipMusicalProfile` damage curve (`impactSpeedCap`, min/max impact damage) | |
| SuperNode | `Resources/Config/Discovery Nodes/Gameplay/SuperNodeTrackNodeConfig.asset` (26 knobs) | Motion, lifetime |
| SuperNode face turn, wobble | `Resources/Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig.asset` → Visual: SuperNode | Rotates the `Sprite Pivot` child of `Idea.prefab` only; the root's colliders (solid circle r 0.25, catch trigger r 0.5) never turn |

Auto presets: ClearBoxes evasion 0.7, flee 0.85; CA flee 0.9, evasion 0.85; RingChokepoints commit 0.8; DiagonalLanes flee 0.85, commit 1.25; Tunnels speed 0.9, turn 1.2, commit 0.8, flee 0.9; others 1.

## Debug & tools
- `[NODE] role= outcome= hits= alive= strength= lastHit= maze=` per resolve (VerboseLogging). A Lead `Escaped` with `hits>0` is a foul ball; count hits per Bass capture.
- `[MOTION:HOP]`.

## Open items
- Not playtested since the 12-07 role × maze pass. If light ships' 5-hit Bass captures drag, lower Bass `strength` to ~150.
- `DiscoveryTrackNodeConfig.exhaustEnergyFraction` is dead (exhaust painting is commented out).
- History: [DISCOVERY_NODE_BEHAVIOR.md](../audits/DISCOVERY_NODE_BEHAVIOR.md) (hits-to-capture tables), [STAR_NODE_MOTION_AUDIT.md](../audits/STAR_NODE_MOTION_AUDIT.md) (feel knobs §3 untouched).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
