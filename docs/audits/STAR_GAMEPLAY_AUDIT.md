# Star Gameplay Audit (2026-12-09)

**Question:** what does a Star (`PhaseStar`) do for the player before it is captured, how much of its configuration actually shapes that, and how can Stars have more varied personalities?

**Scope:** `PhaseStarConfig` (gameplay), `PhaseStarBehaviorProfile` (per motif), `MazePatternConfig.starNavigation` (per maze), and the motion, navigation and tentacle code behind them. Look fields are covered by `PhaseStarLookConfig` ([SO_GAMEPLAY_PRESENTATION_AUDIT.md](SO_GAMEPLAY_PRESENTATION_AUDIT.md)).

**Status:** this doc (Stage 0) plus the cleanup and personality work tracked in §5. Branch `star-personalities`.

---

## 0. Summary

- **The player drives a Star's charge, not the Star.** A Star only drains *bloomed* role dust, and a flower blooms only when a ship carves role dust and it grows back (`DustClearSource.VehiclePlow`, see [dust-grid.md](../systems/dust-grid.md)). Charging is a meter the player fills by carving the Star's colour.
- **Every Star charges the same way.** The jellyfish swim (`PhaseStarMotion2D.Swim.cs`) is shared. Only the role changes the stroke rhythm (`swim.roles`).
- **Once ready, every Star wanders.** It picks a random heading every 1.2–2.4 s, bends toward coloured dust, and is pushed gently away from ships. The three behaviour profiles (Drifting / Fast / Quick) are this same wander at 0.5 / 2 / 10 u/s. DIFFICULTY_SCALE's "fleeing Star" is just a fast wander.
- **A large branch of the motion code is unreachable.** The "hunt" branch of `PhaseStarMotion2D.FixedUpdate` needs the Star unfrozen *and* tentacles out. Tentacles are out only while Dormant, and Dormant motion is always frozen into the swim. Unreachable along with it: `avoidance.huntWeight` and the unstick impulse with its three knobs. The hunger speed blend (`starHungrySpeed`) is reachable only in error-repair states.
- **Backend work nothing reads:**
  - While a Star charges, `PhaseStarCravingNavigator.HuntTick` re-plans a BFS path to coloured dust every 0.5 s. Nothing reads that path until the Star is ready.
  - The per-maze multipliers in `starNavigation` are 1 (and offsets 0) in every maze asset. Only `mode` (Auto) matters.
- **Recommendation:** remove the unreachable knobs, push plumbing below the knobs designers tune, and give Stars real personalities, distinct in both phases (§4).

---

## 1. What the player experiences

| Phase | What the Star does | What the player does | How long | Shaped by |
|---|---|---|---|---|
| **Spawn / entrance** | One Star per active role. The first wave spreads across the maze; later Stars swim in from a screen edge, passing through walls. | Notices a new Star (its role colour and buds show how many flowers it needs). | ~1–3 s entrance | `swim.entrance*`, `minStarSeparationCells`, `minSpawnOpenCells`, profile spawn bias |
| **Charging (Dormant)** | Ghost (ships pass through and get buffeted). Jellyfish swim on its role's drum step. Curious about a ship within 5 cells, shy inside 3. Sends vine tentacles to bloomed role cells, one per note, and drains each one. | Carves that role's dust so it regrows bloomed. That's the only Star food. | Player-gated. Once flowers exist, about 3 s per wave (0.5 activation + ~0.7 grow + 1 contact + 0.35 buildup + 1 dissolve + retract); tentacles run in parallel. | `swim.*`, tentacle cadence/motion, `tentacleActivationDelay` |
| **Ready (WaitingForPoke)** | Turns solid and bright, spins faster. Wanders: random heading every 1.2–2.4 s, bends toward coloured dust (`snifferWeight` 0.73, or the BFS path in pathing mazes), pushed by ships within 3 u, kept off screen edges. | Touches it with a ship. | Player-gated: until the poke. | Profile `starDriftSpeed`/`starDriftJitter`, `avoidance`, `steering.maxAccel`, `navBlend`, maze `mode` |
| **Poke** | Accepted: ejects a Discovery node (or a SuperNode) carrying the drained cells. Rejected (another sequence in flight, budget, expansion pending): head-shake, or a dim sleeping Star. | — | instant | `StarPool.CanStarCommitEjection`, `disarmedPushScale` |
| **After ejection** | Hides in place while the burst's notes fly, then re-arms and charges again. At budget 0 the leftover Stars explode. | Chases the node and collects notes. | — | `collectableClearTimeoutLoops` (recovery) |

**Key point:** in both of the Star's own phases the player's job is fixed (feed it, then touch it), and the Star's behaviour barely changes that job. A Fast or Quick Star makes the touch harder, but only by raw speed. That's the gap personalities fill.

---

## 2. Every Star knob

Readers were found by grep. "Unreachable" means the code that reads the knob can't run in any state, found by tracing state transitions, not just grep.

### `PhaseStarConfig` (one asset, all Stars)

| Knob | Kind | Notes |
|---|---|---|
| `tentacleActivationDelay` | Player-facing | Beat before vines reach out. |
| `disarmedPushScale` | Player-facing | How far a rejected poke shoves the Star. |
| `swim.roles[]` (`stepsPerStroke`, `stepOffset`, `strokeImpulse`, `glideDrag`) | Player-facing | The charging rhythm per role. |
| `swim.contractSeconds`, `thrustSeconds`, `maxSwimSpeed`, `turnDegreesPerSecond`, `headingRechooseSeconds` | Player-facing | Swim feel. |
| `swim.vineHoldImpulseMul`, `strokeProbeCells`, `minStrokeRoomCells` | Plumbing | Keeps strokes off walls. |
| `swim.curiousRadiusCells`, `curiousHeadingBlend`, `repelRadiusCells`, `repelAccel` | Player-facing | Curious, then shy. Becomes per-personality (§4). |
| `swim.bump*` (4) | Plumbing | Soft contact so a ghost Star never pins a ship. |
| `swim.entrance*` (5), `minStarSeparationCells`, `minSpawnOpenCells` | Player-facing (spawn) | |
| `bounds.kinematicMode` | Plumbing | Debug toggle, 0 in the asset. |
| `bounds.screenPadding`, `hardClampOvershootWorld`, `softEdgeVelocityDamp` | Plumbing | Screen containment. |
| `avoidance.radius`, `exponent`, `strength` | Player-facing | The ready Star's mild flee. |
| `avoidance.huntWeight` | **Unreachable** | Read only in the hunt branch. |
| `steering.maxAccel` | Player-facing | Ready-wander acceleration (4: Quick Star takes ~2.5 s to reverse). |
| `steering.huntAccel` | Plumbing (misnamed) | The hunt use is unreachable; the drift branch uses it to brake when over speed. |
| `navBlend.snifferWeight` | Player-facing | How much the ready wander bends toward coloured dust. |
| `ghost.scatterSpeed`, `scatterFollowsShip` | Plumbing | Pushes a Star off a ship it overlaps at the moment it turns solid. |
| `ghost.turbulence01`, `turbulenceSeconds` | Player-facing (feel) | Buffet a ship gets passing through a charging Star. |
| `pushDecayPerSecond`, `frozenSettleDeceleration` | Plumbing | |
| `enableUnstickImpulse`, `stuckThresholdSeconds`, `unstickImpulseSpeed` | **Unreachable** | `HandleUnstickImpulse` is called only from the hunt branch. |
| `replanIntervalSeconds` | Plumbing / duplicate | Fallback for profile `mazeNavReplanInterval` when a motif has no profile (none do). |
| `retargetOnTargetLost`, `snifferIntervalSeconds`, `wanderMinHops` | Plumbing | |
| `minContactTime`, `drainBuildupSeconds`, `tentacleGrowSpeed`, `tentacleRetractSpeed`, `dissolveDuration` | Player-facing | Charge speed once flowers exist. |
| `interTentacleStartInterval` | Player-facing | 0 = all vines at once. |
| `fallbackTentaclesPerRole` | Plumbing | Used only if the Star reference is missing. |
| `invalidTargetRetryFrames`, `invalidTargetRetryMs` | Plumbing / duplicate | Both gates must pass; one would do. |
| `boreSeconds`, `boreFadeSeconds`, `boreTimeout`, `vineMeander*` (3), `vineRootSlackCells`, `blockedTargetCooldownSeconds` | Player-facing (vine routing) / plumbing | |

### `PhaseStarBehaviorProfile` (per motif: Default Star Behavior, was Drifting, ×14; Fast ×10; Quick ×2)

| Knob | Kind | Notes |
|---|---|---|
| `starDriftSpeed`, `starDriftJitter` | Player-facing | The only real difference between the three profiles. |
| `starHungrySpeed` | Error path only | Blended by hunger = 1 − charge. The blend runs only while the Star is solid (ready), when charge is normally 1. It matters only when a descriptor repair (`zap-resolved-descriptor-repair`, `collision-recovery-refresh`, …) blocks readiness (`requiredZapCount = int.MaxValue`, so charge reads 0): a broken Star then wanders at the hungry speed. Kept; a candidate to remove together with the repair paths. |
| `orbitBias` | Player-facing, unused | 0 in all three assets. Works (tangential swirl in the wander); kept for personalities. |
| `starKeepsDustClear`, `starKeepClearRadiusCells` | Player-facing | Pocket of claimed cells around the Star while vines are out. |
| `mazeNavReplanInterval` | Plumbing | |
| `collectableClearTimeoutLoops` | Plumbing | Deadlock recovery. |
| `spawnReachabilityFalloff`, `spawnUnreachableFloorWeight01` | Player-facing (spawn) | |
| `ejectionPrefab` (V), `readyRotSpeedMul` (L) | Look | Same on all three. Left in place per the SO audit. |

### `MazePatternConfig.starNavigation` (per maze)

| Knob | Kind | Notes |
|---|---|---|
| `mode` | Player-facing | Auto everywhere; resolves by pattern (Burrow / CorridorFollow / RingOrbit / LaneGlide / Direct). |
| `speedMultiplier`, `jitterMultiplier`, `orbitBiasOffset`, `replanIntervalMultiplier`, `keepClearRadiusOffset` | Player-facing, unused | Default in every maze asset. |
| `hungrySpeedMultiplier` | Error path only, unused | Multiplies `starHungrySpeed`; 1 in every maze. |
| `pathLookaheadCells`, `laneAlignStrength`, `ringTangentialStrength`, `burrowCarve*` | Player-facing | |

### Backend work with no consumer
- **Navigator BFS while charging:** `PhaseStarCravingNavigator.HuntTick` runs every replan interval in both phases. While Dormant, its path and target direction feed only `GetDensitySteerDir` (the unreachable hunt branch). The tentacles get their targets separately (`TryGetTargetsForRole`). This is CPU work with no visible effect. Leave it in place: Stage 2 personalities (Nester, Teaser, Skittish) will consume paths while charging.

---

## 3. Recommendations

1. **Remove the unreachable code and knobs (Stage 1):**
   - The hunt branch of `PhaseStarMotion2D.FixedUpdate`, `ResolveDesiredHuntDirection`, `HandleUnstickImpulse`.
   - `avoidance.huntWeight`, `enableUnstickImpulse`, `stuckThresholdSeconds`, `unstickImpulseSpeed`.
   - Not removed: `starHungrySpeed` / `hungrySpeedMultiplier` (reachable on the error path, see §2).
   - `huntAccel` is kept (it brakes the over-speed wander). Its tooltip is corrected, and the name stays the same so the YAML is untouched.
2. **Plumbing below the fold:** move plumbing knobs under `Advanced (plumbing)` headers at the bottom of each section's class. No renames, so YAML is unchanged.
3. **Leave the per-maze multipliers.** They're unused today but cheap, and personalities may want per-maze speed later.
4. **Personalities (Stages 2–6, §4):** behaviour changes in *both* phases, assigned per motif as a weighted list.

---

## 4. Personality design

**Assignment:**
- `MotifProfile.starPersonalities` is a list of (behaviour profile, weight). Each Star spawned in the motif draws one, seeded per session, role and spawn.
- When the list is empty, the motif's single `starBehavior` is used, so every existing motif is unchanged.
- Personality and its parameters live on `PhaseStarBehaviorProfile` (gameplay). The movement itself is the tell; a look tell can follow if playtests show personalities don't read.

**Mechanism:**
- **Charging:** the musical stroke (timing, thrust, glide, wall probing, entrance, soft bump) stays shared. A personality supplies the *heading intent*, a stroke-strength multiplier and its own ship reaction, in place of the shared wander heading and the curious-then-shy blend.
- **Ready:** a personality supplies the desired velocity, in place of the shared wander.
- **Guarantee:** every personality stays catchable.

| Personality | Charging (ghost) | Ready (solid, until poked) | Catchability |
|---|---|---|---|
| **Wanderer** (Default Star Behavior / Fast / Quick) | Today's swim | Today's wander | — |
| **Curious** | Heading bends fully toward the nearest ship; no shyness. Follows ships around. | Approaches the nearest ship and hovers at a standoff distance. | Easy by design (tutorial / calm motifs) |
| **Teaser** | Keeps a distance band from the nearest ship: closes in when far, backs off when near. | Same band, solid. When a ship closes, retreats along open corridors (BFS) and leads it through the maze. | The band shrinks with every retreat; cornered = stops |
| **Skittish** | Strong shyness; strokes harder when a ship is near. | Dashes to the farthest reachable cell (BFS) when a ship comes within range. Each dash costs stamina; out of stamina, it rests. | Stamina; dash speed under ship cruise; rests long enough to reach |
| **Beat Dancer** | Short sharp stroke on every beat, high drag (stops dead between beats). | Hops one cell per beat to an open neighbour, frozen between hops. | The still moment between beats is the window |
| **Nester** | Swims to a nest pocket near its role's dust and holds there while its vines work. | Parks in a ship-reachable dead end or enclosed pocket (≥3 dust neighbours). | Nest must be reachable from a ship; re-picks if sealed |
| **Patroller** | Strokes along a loop. | Loops a fixed circuit at steady speed: around the ring centre in Rings mazes, else 3–4 far-apart reachable cells chained by BFS paths. | Predictable; steady speed |
| **Burrower** | Swims *through* dust, carving ahead. | Wanders straight through dust, carving (the Burrow nav mode's carve, whatever the maze). | Tunnels regrow normally (`StarBurrow`); never carves the vault or Cosmic Blocks. **Tells** (the only Star that clears dust): drill crown from spawn, dust ahead shudders, dug cells burst along the heading |

**Difficulty:** each personality gets a Star pressure score in [DIFFICULTY_SCALE.md](../design/DIFFICULTY_SCALE.md):
- Curious 0.5, Wanderer per speed (1 / 3 / 5), Nester 1.5, Patroller 2, Beat Dancer 2.5, Teaser 3, Skittish 3.5.
- Burrower: speed-based, plus a terrain effect.
- A weighted mix scores as the weighted mean. These are starting values, to be re-scored after playtest.

---

## 5. Work tracker

| Stage | What | Status |
|---|---|---|
| 0 | This audit | done |
| 1 | Remove unreachable code/knobs; plumbing headers | done: hunt branch, `ResolveDesiredHuntDirection`, `HandleUnstickImpulse`, `GetDensitySteerDir` removed; `huntWeight` + 3 unstick knobs stripped from code and asset; plumbing under `Advanced (plumbing)` in PhaseStarConfig and the behaviour profile |
| 2 | Personality framework (Wanderer only, no play change), weighted per-motif draw, dev override menu, `[STAR:PERSONA]` log | done: `Phase/Star/Personalities/` (`StarPersonality`, `SwimIntent`, `StarPersonalityBehavior`, `WandererBehavior`, `StarPersonalityOverride`), `PhaseStarBehaviorProfile.personality`, `MotifProfile.starPersonalities` + `DrawStarBehavior`, `StarPool.DrawStarBehavior`, Tools/Astral Planes/Star Personality menu |
| 3 | Curious, Teaser, Skittish | done: `Personalities/ShipAwarePersonalities.cs`, params on the behaviour profile, host helpers in `PhaseStarMotion2D.Persona.cs`, `PhaseStarGridPathfinder.TryPickFarthestFrom`. Ready behaviours act only while `PhaseStar.IsCatchableNow` (armed, not sleeping) |
| 4 | Beat Dancer, Nester, Patroller | done: `Personalities/MazeAwarePersonalities.cs`; `PhaseStarGridPathfinder.CollectReachable` / `TryPathTo`; drum-step counter on the motion host |
| 5 | Burrower | done: `BurrowerBehavior`; `SwimIntent.ThroughDust` skips the swim's wall probes and strip-into-dust; `PhaseStarDustAffect` carves ahead for a Burrower in any maze (own radius/interval; same protections as Burrow mode) |
| 6 | Personality assets (motif assignments unchanged until playtest) | done: Curious / Teaser / Skittish / Dancer / Nester / Patroller / Burrower Star in `Resources/Profiles/Star Behavior/` (Drifting Star's shared values + personality; params at code defaults). First assignment (12-09): A New Discovery → Burrower Star ×1. Drifting Star renamed Default Star Behavior (same GUID) |
| 7 | Docs: stars.md, DIFFICULTY_SCALE, CONFIG_AUDIT | done |
