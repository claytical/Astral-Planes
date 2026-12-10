# Star & Node Motion Audit (2026-12-07)

**What this is.** PhaseStars and DiscoveryTrackNodes read as "floaty", and both are seen hopping over or through dust. This audit covers:
- what physically stops each body at a dust wall;
- every code path that moves a body around that (the hops) and the fix for each;
- the tuning behind the floaty feel, with knobs listed for playtest. Nothing has been retuned yet.

**Status.** All fixes below are compiled (msbuild, Assembly-CSharp) but **not playtested**. Confirm with the `[MOTION:HOP]` log (§4).

**Companions:** `DUST_LIFECYCLE_AUDIT.md`, `ECOSYSTEM.md`, `PUZZLE_DESIGN_GUIDE.md`.

---

## 1. What is supposed to stop them

| | PhaseStar (`Star.prefab`) | DiscoveryTrackNode (`Discovery.prefab`) |
|---|---|---|
| Body | Dynamic, mass 10, Interpolate (set in code), Discrete | Dynamic, mass 0.75, **Interpolate off in prefab** (now set in code), Continuous |
| Collider | Circle r 0.5, layer Default | Polygon, layer CosmicDust |
| Grid logic | Swim probes (`OpenDistance`) when dormant; navigator BFS when hunting | Grid sweep (`GridSweepContainmentUtility`) + `DiscoveryTrackNodeDustInteractor` |

The dust cell is a solid BoxCollider exactly one cell wide (`cellClearanceWorld` = 0), and the layer matrix lets both bodies collide with it. **Physics alone would stop both.** Every hop found below comes from code that moves a body outside physics (position writes, a kinematic body, colliders off), or from grid logic fighting physics.

---

## 2. Hops: findings and fixes

### DiscoveryTrackNode

**N1: the containment "correction" pushed the node into the wall.** FIXED (most likely the visible hop)
- `FindFirstBlockedCrossing` returned the first sample *inside* the dust cell, and its normal came from the dominant axis of motion rather than the face actually crossed.
- `EnforceGridContainment` then set `target = impact - normal*0.02`. The normal points back to open space, so this moved the node **deeper into the dust**.
- Once embedded, `DiscoveryTrackNodeDustInteractor` pushed toward the *sum of all open neighbours*. In a one-cell wall that sum can point to the far side, and the node popped through.

Fix:
- The sweep returns the last open sample, with the normal of the crossed face (`prevCell → sampleCell`).
- Containment backs off along the normal (`+ normal*0.02`).
- The interactor first pushes toward the last open cell the node was in, and falls back to the neighbour sum only if that cell is unavailable.

**N2: teleports rendered as pops; clamps could land in dust.** FIXED
- Discovery's Rigidbody had interpolation off. Every `_rb.position` correction showed as a one-frame jump. `OnEnable` now sets Interpolate.
- `RunBoundaryClamp` and `ClampIntoPlayArea` clamp to the screen or play-area frame, which can be a solid border cell. Both now pass the target through `NudgeOutOfDust`, which picks the previous cell if it is open and adjacent, otherwise the nearest open neighbour.

**N3: corner cut.** FIXED (watch for snagging)
- A diagonal sweep step used to be refused only when *both* orthogonal neighbours were dust. The centre slid past a corner while the body visibly clipped it.
- It is now refused when *either* neighbour is dust, using that side's face as the normal.
- If nodes snag on corners in playtest, relax this rule (in `GridSweepContainmentUtility`).

### PhaseStar

**S1: a hidden star kept moving with its colliders off.** FIXED (likely the star's "reappears past a wall")
- `Disarm` hides the star and calls `DisableColliders()` while a node or SuperNode is alive. Only the CollectablesInFlight path (`HideInPlaceForBurst`) also stopped motion.
- In every other case the invisible, collider-less star kept ghost-swimming or hunting straight through dust, then reappeared somewhere else.
- Fix: `PhaseStarMotion2D.SetParked`. `DisableColliders` parks the star, which zeroes velocity, cancels any entrance and holds still. `EnableColliders` unparks it. This is independent of `Enable`/`SetFrozen`, so none of the existing call orderings change.

**S2: the entrance swam through every wall.** FIXED
- `BeginEntrance` switches the body to Kinematic and steers in a straight line to the spawn cell, crossing any maze wall in the way.
- Fix: the body stays kinematic only until it is inside the gameplay frame **on an open cell**. It then turns Dynamic and steers with `ChooseOpenHeading` toward the target.
- The `entranceMaxSeconds` snap was a fallback for an unreachable target. Since 2026-12-09 (S8) it only fires while the Star is still outside the frame.

**S3: `SoftContainInsideScreen` wrote `_rb.position` every tick.** FIXED
- It ran on every FixedUpdate (drift, hunt and swim) and assigned position even when nothing was out of bounds.
- Each write is a teleport: it resets interpolation and contact caching, so a star pressed against a wall jittered and sank into it.
- It now does nothing unless the star is outside the frame. A hard-clamp target that is a dust cell moves to the nearest open neighbour (`NearestOpenCellIfDust`).

**S4: velocity was assigned into walls.** FIXED
- `TickSwim`, and `ApplyVelocity` in the drift and hunt paths, overwrite `linearVelocity` every tick. That re-imposed the into-wall component the solver had just removed.
- `StripVelocityIntoDust` now removes the velocity component into an orthogonally adjacent dust cell once the body is within radius + 5% of a cell of that face.
- The swim's `OpenDistance` only marched the centre line, so a stroke could clip a corner with the body's edge. `OpenDistanceBody` adds two parallel rays at ±80% of the radius. An edge ray that starts inside dust is ignored, so gliding flush along a wall still reads as open.

**S5: vehicle avoidance discarded maze shaping.** FIXED
- When a ship was near, `ResolveDesiredHuntDirection` rebuilt the heading from the raw hunt direction, which dropped the LaneGlide and RingOrbit shaping. It now blends avoidance onto the shaped heading.

**S7: Burrow mode is by design.** KEEP
- In FullFill mazes (navigation mode `Burrow`), `TickBurrow` carves a one-cell disk ahead of the star every 0.12 s, so the star *does* go through dust.
- With S4 the star now waits at the face until the cell clears instead of shoving into it, so burrowing may read a little slower.
- If it still reads as "hopping", make the carve visibly lead the star: raise `burrowCarveRadiusCells`, or lower `burrowCarveInterval`.

---

## 3. Floaty feel: values and knobs (not retuned)

### PhaseStar, dormant swim (`PhaseStarConfig → swim`)
Each stroke adds `strokeImpulse` of speed, which then decays as `exp(-glideDrag·t)`.

| Role | strokeImpulse | glideDrag | Half-life (s) | Glide per stroke (u) | Steps per stroke |
|---|---|---|---|---|---|
| Bass | 0.9 | 0.6 | 1.16 | 1.50 | 16 |
| Harmony | 0.7 | 0.8 | 0.87 | 0.88 | 8 |
| Lead | 0.45 | 1.1 | 0.63 | 0.41 | 4 |
| Groove | 0.6 | 0.9 | 0.77 | 0.67 | 8 (offset 6) |

Bass and Harmony are the floatiest: still coasting a full second after the stroke. `turnDegreesPerSecond` = 70 adds to this, because a heading change takes over a second to complete.

**Knobs:** raise `glideDrag` (crisper stop), raise `turnDegreesPerSecond`, shorten `thrustSeconds` (0.5).

### PhaseStar, awake drift and hunt (`PhaseStarConfig → steering`, behaviour profiles)
- `maxAccel` 4 (drift) and `huntAccel` 18.
- Profile speeds:
  - Drifting Star: 0.5 → 1.1
  - Fast Star: 2 → 2.5
  - Quick Star: 10 → 12.5
- At an acceleration of 4, Quick Star needs about 2.5 s to reach drift speed or to reverse, which feels floaty.

**Knob:** raise `maxAccel`.

### DiscoveryTrackNode (`Resources/Config/Discovery Nodes/Gameplay/* Discovery Profile`)

| Role | base→max speed | accel | braking | turnRate | hesitation | commit (s) |
|---|---|---|---|---|---|---|
| Bass | 1→4 | 5 | 2 | 2 | 0.1 | 1.8 |
| Harmony | 3→3 | 15 | 2 | 6 | 0.3 | 1.0 |
| Lead | 4→10 | 20 | 5 | 8 | 0.1 | 0.3 |
| Groove | 2→5 | 10 | 2 | 3 | 0.2 | 0.7 |

- Turning is a per-tick lerp: `turnRate × (1 − hesitation) × dt`.
  - Bass: about 0.036 per tick, a time constant of roughly 0.55 s. Its turns are wide arcs, and with a 1.8 s commitment it reads as drifting.
  - Groove: about 0.048 per tick.
- `kMinSpeedFloor` = 0.25 means a node never fully stops. Only Groove's pause damps it.
- The wall-ahead probes use `RoundToInt(dir·i)`, which misses near-diagonal walls. The node finds the wall by touching it, and the containment sweep then corrects it.

**Knobs:** turnRate (Bass, Groove), braking, pathCommitmentDuration (Bass).

---

## 4. Diagnostic: `[MOTION:HOP]`

`MotionHopProbe` (`Assets/Scripts/Gameplay/Mining/MotionHopProbe.cs`) is called at the start of each body's FixedUpdate. It compares the position at the previous call with the current one. It runs only with VerboseLogging on, and logs at most once per body every 0.25 s.

| Tag | Meaning |
|---|---|
| `jumpN` | Moved N > 1 cells in one tick (teleport or snap) |
| `into-dust` | The body's centre ended in a dust cell |
| `through-dust` | The centre's path crossed a dust cell and came out in open space |

Flags in the log line:
- **Star:** `enabled frozen ghost parked entering solidEntry nav body state=<PhaseStarState>/<zap>/armed/burstHidden`.
- **Node:** `state lastContainment stun inDust`.
- The node's own containment teleports happen *after* its probe point. Enable `debugSweepContainment` on the prefab to log those.

**Expected after the fixes:**
- No hops, except an entrance timeout snap (`entering=True`) or `nav=Burrow`.
- Any `parked=True` hop means something wrote the position while the star was hidden.

### Second pass (2026-12-09): teleports and Stars sealed in while chased

**S8: entrance timeout snapped across walls.** FIXED
- Once the entrance goes solid inside the maze (S2), the Star has to navigate to its spawn cell. If that took longer than `entranceMaxSeconds` (8 s), or the cell was walled off, `EndEntrance(snapToTarget)` set `_rb.position` to the cell: a jump across walls. The same snap ran on any cancel (leaving ghost mode, parking).
- Fix: `EndEntrance` snaps only if the Star never went solid, i.e. it is still off-screen or on the border. A solid Star ends the entrance where it is and keeps its glide velocity.

**S9: the edge hard clamp teleported.** FIXED
- More than `hardClampOvershootWorld` (1 unit) outside the padded frame, `SoftContainInsideScreen` wrote the edge position, and `NearestOpenCellIfDust` could move it one more cell.
- Fix: the outward velocity is zeroed and an inward spring velocity (overshoot × `softEdgeVelocityDamp` / `hardClampOvershootWorld`, capped at 4 u/s) glides it back. A position write is kept only past 4 cells of overshoot (the frame itself moved, e.g. a zoom or aspect change). That logs `[MOTION:HOP] Star edge snap`.

**S10: dust could regrow on top of a Star.** FIXED
- `IsRegrowBlocked` vetoed ships but not Stars. A cell that committed under a Star turned its collider on 0.2 s later, and physics popped the Star out.
- Fix: `IsStarOverlappingCell` (circle vs cell, body radius + skin) for every live, unparked Star.

**S11: one keep-clear pocket shared by every Star.** FIXED (Stars sealed in)
- `CosmicDustVehicleReservationController` kept a single `_starPocket`, and every Star's `TickKeepClear` overwrote it. With 2+ Stars the pocket jumped between them every 0.15 s, and dust regrew around whichever Star didn't own it at that instant. One Star's `OnDisable` also released another's pocket.
- Fix: one `ClaimedFootprint` per Star (keyed by its `PhaseStarDustAffect`). `ClearMaze` releases them all.

**S12: a ready Star stopped refreshing its pocket.** FIXED (Stars sealed in while chased)
- `TickKeepClear` ran after the `_tentaclesActive` early return. Tentacles are off once the Star is ready, which is exactly when ships chase it, so the pocket stayed where it had charged and the tunnels around the fleeing Star regrew shut.
- Fix: the pocket ticks whenever the Star is solid. It is released while parked (hidden for a node or burst) and reclaimed when the Star returns.

**S13: fleeing personalities ran into dead ends.** FIXED
- Skittish dashes and Teaser retreats target `TryPickFarthestFrom`. The farthest open cell is usually the tip of a dead-end pocket, often a trap's mouth.
- Fix: `minOpenNeighbours: 2` prefers cells with a way on. If only dead ends are reachable, the old pick is the fallback.

### Third pass (2026-12-10): Stars sealed inside dust traps

**S14: Stars settled inside dust traps and could never grow.** FIXED (compiled, not playtested)
- Symptom: a charging Star sat in a sealed pocket (usually a trap note's padded enclosure). Its tentacles kept finding energy, but it stayed ungrown. The only fix was to pause and drag it out.
- Cause, entrance: the kinematic swim-in turned solid on the **first** open cell inside the frame (`IsOpenInsideFrame`). That could be a trap gap or a small pocket on the straight line to the spawn cell. S8 deliberately doesn't snap a Star that already went solid, so it stayed there.
- Cause, spawn: `FilterReachableWithRoom` counted sealed pockets as reachable (carvable dust is passable) and fell back to any candidate. Trap pads were only vetoed on a solid Star's keep-clear pocket, so they could box in a Star that was still swimming in.
- Fixes:
  - The entrance only turns solid inside the target's open pocket (`_entrancePocket`, re-measured every 0.5 s). If it times out first, it was never solid, so the existing snap applies.
  - The spawn filter drops trap cells (`CosmicDustGenerator.IsTrapCell`: a sealed note, its 8 neighbours, its exit) and small pockets touching one. With nothing left it retries every 0.5 s instead of taking any cell.
  - New `PadVeto.Star`: no pad within body + 1 cell of a live Star, or within 1 cell of an entering Star's target.
  - Safety net (`PhaseStarMotion2D.Unwedge.cs`): a charging Star whose open pocket is ≤ `swim.sealedPocketMaxCells` (5) for `swim.sealedEscapeSeconds` (3 s) swims out through the dust to the nearest roomy (≥ `minSpawnOpenCells`), trap-free open cell. It reuses the entrance, so it moves visibly and never teleports. `[STAR:SEALED]` (always on) logs the pocket, the zap progress and the target.
- Shared helper: `Dust/DustOpenPocket.cs` (capped open-pocket flood). `StarPool` separation now reads `EntranceTarget` for entering Stars (the old `_starSpawnCells` map was removed).

---

## 5. Files touched
- `Gameplay/Mining/GridSweepContainmentUtility.cs`: N1 and N3.
- `Gameplay/Mining/DiscoveryTrackNode.Containment.cs`: N1, plus N2 `NudgeOutOfDust`.
- `Gameplay/Mining/DiscoveryTrackNode.Fleeing.cs`: N2.
- `Gameplay/Mining/DiscoveryTrackNode.cs`: N2 interpolation, plus the probe hook.
- `Gameplay/Mining/DiscoveryTrackNodeDustInteractor.cs`: N1 last-open-cell escape.
- `Gameplay/Mining/MotionHopProbe.cs`: new (§4).
- `Phase/Star/PhaseStarMotion2D.cs`: S1 `SetParked`, S3, S4 in `ApplyVelocity`, S5, plus the probe hook.
- `Phase/Star/PhaseStarMotion2D.Swim.cs`: S2, S4.
- `Phase/Star/PhaseStar.EjectionLogic.cs`: S1 (collider toggles park and unpark).
- `Phase/Star/PhaseStar.cs`: `CurrentStateForDiagnostics`.
- 2026-12-10 (S14): `PhaseStarMotion2D.Swim.cs`, new `PhaseStarMotion2D.Unwedge.cs`, `PhaseStarMotion2D.cs` (hook), `PhaseStarConfig.cs` (`sealedPocketMaxCells`, `sealedEscapeSeconds`), `StarPool.Spawning.cs` / `StarPool.cs`, `Dust/CosmicDustGenerator.TrapPad.cs`, new `Dust/DustOpenPocket.cs`.
- 2026-12-09: `PhaseStarMotion2D.cs` (S9), `.Swim.cs` (S8, `BodyRadius`), `PhaseStarDustAffect.cs` (S12), `PhaseStarGridPathfinder.cs` + `Personalities/ShipAwarePersonalities.cs` (S13), `Dust/CosmicDustVehicleReservationController.cs` + `CosmicDustGenerator.CellLifecycle.cs` / `.MazeGeneration.cs` (S11), `CosmicDustGenerator.cs` (S10).

## 6. Playtest checklist
1. Turn on VerboseLogging. Play a CorridorFollow maze and a thin-wall maze (DiagonalLanes or RingChokepoints).
2. Watch a node run along walls. It should slide along them, with no pops and no reappearing on the other side.
3. Watch a star enter. It should ghost over the border, then swim around walls to its cell.
4. Strike a node while the star is dormant. While the node is alive, the hidden star should not move. Unless star code deliberately repositions it, it should reappear where it vanished, and never on the far side of a wall.
5. Look for snagging on corners (N3), and check whether burrowing feels slower (S7).
6. Then tune feel using §3.
7. (S8–S13) With 2+ Stars on the board, chase a ready Star (Skittish via the override menu) down tunnels. The area around it should stay open and it should never get sealed in. A slow entrance through a dense maze should end where the Star is, with no `[MOTION:HOP] Star jump` lines.
8. (S14) On a trap motif (Adventure Awaits or A New Discovery), Stars should only settle in roomy open areas, never inside a padded trap box. Normal play should produce no `[STAR:SEALED]` lines. To force a test, pause, drag a charging Star into a 1–2 cell pocket and unpause. Within about 3 s it should swim out through the dust, then grow normally.
