# Discovery Node Behaviour: Role × Maze (2026-12-07)

**What this is.** This doc reviews how DiscoveryTrackNodes move and how they get caught. Each role's node should play its part in the energy economy, and each maze pattern should shape the chase. It covers:
- every knob and where it lives;
- why catching a Lead played like baseball with a slugger;
- what changed;
- the per-maze presets.

**Status.** Compiled with msbuild (Assembly-CSharp). **Not playtested.** Read the `[NODE]` log (§5) to check the result.

**Docs synced 2026-12-07:** `ECOSYSTEM.md` (DiscoveryTrackNode section, MazePatternConfig row, Star "Motion vs dust"), `CONFIG_AUDIT.md` (where-to-tune rows), `PUZZLE_DESIGN_GUIDE.md` (§6 capture, §9 knob table, §10 recipe), `LEGIBILITY_AUDIT.md` (B5).

**Companions:** `ENERGY_AUDIT.md` (fuel per role), `STAR_NODE_MOTION_AUDIT.md` (dust-hop fixes and the floaty-feel values), `PUZZLE_DESIGN_GUIDE.md`.

---

## 1. Role identity in the ecosystem

| Role | Dust (carve cost) | Note fuel | Node identity (target) |
|---|---|---|---|
| **Bass** | Hardest: 3.2/s hull drain, highest carve pressure | **13.6** (richest) | **Easy to reach, takes work.** Slow, holds its own corridors, 4–5 hits for most ships (Chonky 3, Tumble 2). You pay for it in Bass dust. |
| **Groove** | Hard | 11.1–14.4 | Burst and pause on the beat. Catch it in the pause. |
| **Harmony** | Medium | 10.5 | Orbits and loops back. Read the arc and cut it off. |
| **Lead** | Soft: 0.7/s | 8.3 | **Hard to reach, easy to finish.** It dodges a ship that closes in. One solid hit captures it. |
| **Rhythm** | Softest | 6.1 | A lighter Groove. Short bursts, low strength. |

In a multi-role motif, a node can sit inside another role's dust. The choice is whether to carve through expensive Bass dust to reach a cheap Lead node.

---

## 2. The slugger problem and what changed

### Before
**Lead strength was 90.** A ship at top speed hits for about 41–54, so a Lead usually needed 2–3 hits. Tumble and Chonky could do it in fewer.

**The first hit launched it.** The knockback impulse is `shipMass × speed × 0.5` (`Vehicle.Damage.cs`). On a node of mass 0.75 that adds 7–21 u/s. On top of that:
- a 1.9× stun dash;
- a flee speed of up to 10 u/s, set by note pitch;
- `fleeCommitment01` 0.75 toward a side gap.

So the node outran most ships. A clean first hit with the right ship was a homerun. Anything else was a foul ball.

**Four Lead instruments weren't using the Lead profile at all.** Electric Guitar, Contact, Matrix and Theramin used the Groove locomotion profile, so they had strength 110 and moved like Groove.

### After

| Knob | Lead | Bass | Groove | Harmony | Rhythm |
|---|---|---|---|---|---|
| `strength` | 90 → **40** | 180 | 110 | 140 | **100** (new profile) |
| `knockbackScale` (new) | **0.35** | 1 | 0.7 | 0.8 | 0.6 |
| `hitStunSpeedMultiplier` | 1.9 → **1.25** | 1.3 | 1.6 | 1.5 | 1.6 |
| `territoryAffinityWeight` (new) | 0.3 | **1.2** | 0.3 | 0.3 | 0.3 |
| Dodge (new) | **on** | n/a | n/a | n/a | n/a |

**Lead dodge** (Darting category, `DiscoveryTrackNode.TryDodge`):
- **Trigger:** the node hasn't been hit yet, the nearest ship is inside `evasionCells` (× the maze multiplier), and it is closing faster than `dodgeClosingSpeed` (3 u/s).
- **Move:** the node sidesteps across the ship's line of approach, never back toward it, using the open-cell scoring. It ignores its path commitment and runs at `dodgeSpeedMultiplier` (1.8×) for `dodgeBurstSeconds` (0.35 s).
- **Cooldown:** `dodgeCooldownSeconds` (1.2 s) before it can dodge again.
- **How to catch it:** feint to draw the dodge, then commit while it is cooling down.

**Bass territory:** `territoryAffinityWeight` 1.2 (previously a hard-coded 0.3) makes Bass prefer headings into its own zone. The player meets Bass inside its own expensive dust.

### Hits to capture at top speed (`arcadeMaxSpeed`, before → after)

Boosting above `arcadeMaxSpeed` hits harder, so these counts are the worst case.

| Ship (speed, mass) | Damage at full speed | Damage at half speed | Bass | Harmony | Lead | Groove | Rhythm |
|---|---|---|---|---|---|---|---|
| Zip (18, 0.9) | 47 | 30 | 4 | 3 | 2 → **1** | 3 | 3 |
| Chonky (11, 2.5) | 73 | 57 | 3 | 2 | 2 → **1** | 2 | 2 |
| Squiggle (20, 0.6) | 43 | 26 | 5 | 4 | 3 → **1** | 3 | 3 |
| Sandwave (14, 1.0) | 43 | 30 | 5 | 4 | 3 → **1** | 3 | 3 |
| Howler (18, 0.8) | 42 | 27 | 5 | 4 | 3 → **1** | 3 | 3 |
| Tumble (16, 2.0; cap 16) | 120 | 95 | 2 | 2 | 1 | 1 | 1 |
| Swoop (8, 1.3) | 41 | 35 | 5 | 4 | 3 → **1** | 3 | 3 |
| Cruz (12, 1.4) | 54 | 41 | 4 | 3 | 2 → **1** | 3 | 3 → 2 |

At half speed, Squiggle, Howler, Zip and Sandwave fall below 40, so a tap still takes two hits. That's intended: *solid* hits finish it.

**Knockback speed added to the node at full speed (Lead after the change):**

| Ship | Before | Lead now |
|---|---|---|
| Zip | 10.8 | 3.8 |
| Chonky | 18.3 | 6.4 |
| Tumble | 21.3 | 7.5 |
| Squiggle | 8.0 | 2.8 |

Units are u/s.

**Open question:** light ships need 5 hits to catch Bass. If that drags, lower Bass `strength` to about 150 (4 hits) rather than changing damage.

---

## 3. Knob inventory

| Knob | Lives on | Does | Status |
|---|---|---|---|
| `baseSpeed` / `maxSpeed` | `DiscoveryTrackNodeLocomotionProfile` (per role) | Drifting runs at base. Fleeing runs from base to max, set by the current note's pitch within the track's range. | Live |
| `acceleration`, `braking` | same | Force-based steering toward the desired velocity. Braking applies only above the target speed. | Live |
| `turnRate`, `hesitation` | same | Per-tick velocity lerp of `turnRate × (1 − hesitation) × dt` (× maze turn multiplier). | Live |
| `dustPenalty` | same | Slows the node while its centre is inside a dust cell. | Live |
| `strength` | same | HP. Each hit subtracts `Vehicle.GetForceAsDamage()`. | Live |
| `expireAfterLoops` | same (the NoteSet value wins if > 0) | Lifetime pips. When they run out the node expires and reveals hidden dust nearby. | Live |
| `reactionDelayWindow`, `pathCommitmentDuration`, `turnJitter` | same | When and how the node re-picks a heading (× maze commit multiplier). | Live |
| `fleeCommitment01` | same | How hard a fleeing node steers toward its exit gap. | Live |
| `stallRecoveryAggressiveness`, `dustRiskTolerance` | same | Unsticking and risk bias in direction scoring. | Live |
| `hitStunDuration`, `hitStunSpeedMultiplier` | same | The dash away after a hit. | Live |
| `knockbackScale` | same | Scales the hit's knockback impulse. | **New** |
| `evasionCells` | `MusicalRoleProfile` (per instrument) | Away-from-ship scoring radius and Lead dodge radius (× maze evasion multiplier). | Live |
| `movementArchetype.orbitalTurnBias` | `MusicalRoleMovementProfile` | Harmony's perpendicular curl in scoring. | Live (Orbital only) |
| `movementArchetype.burstDuration` / `pauseDuration` | same | Groove and Rhythm burst/pause on the beat. Also used by Groove collectables. | Live (Rhythmic only) |
| `movementArchetype.territoryAffinityWeight` | same | Bonus for heading into the node's own territory. | **New** (was a hard-coded 0.3) |
| `movementArchetype.dodge*` | same | Lead dodge. | **New** (Darting only) |
| `DiscoveryTrackNodeConfig.dustDragScalar`, `escapePushForce` | config asset | Feel inside dust, and the push back out. | Live |
| `DiscoveryTrackNodeConfig.exhaustEnergyFraction` | same | Skim-paint dust. | **Dead.** The `PaintDustExhaust` call is commented out. |
| `MazePatternConfig.discoveryNavigation` | per maze | §4 | **New** |

### Behaviour categories
Mapped from role in `DiscoveryTrackNodeBehaviorCategory.cs`.

| Category | Roles | Behaviour | Status |
|---|---|---|---|
| Deliberate | Bass | Territory hold through `territoryAffinityWeight`. | **New**; before, the category had no behaviour |
| Orbital | Harmony | Orbit sign and perpendicular curl. | Unchanged |
| Darting | Lead | Dodge. | **New**; before, the category had no behaviour |
| Rhythmic | Groove, **Rhythm** | Beat-snapped burst/pause. | Rhythm is new here; it used to fall through to Deliberate |

### Profile assignments (fixed)
- Electric Guitar, Contact, Matrix, Theramin → **Lead** profile (they were on Groove).
- Soul Oohs, Under Pad → **Harmony** profile (they were on Groove).
- All five Rhythm instruments → new **Rhythm Discovery Profile** (they were on Groove).

### Other fixes
- The node used to evade only `vehicles[0]`, chosen at spawn, so in multiplayer only P1 was dodged. It now tracks the nearest ship on every lookahead tick.

---

## 4. Per-maze presets (`MazePatternConfig → Discovery Navigation`)

Set per maze, like `StarNavigationParams`.
- **Auto (default):** the values come from `patternType`.
- **Custom:** set the maze to Custom to author them yourself.

| Pattern (assets) | speed | flee | turn | commit | evasion | Why |
|---|---|---|---|---|---|---|
| ClearBoxes (Windows, Boxes – *) | 1 | 0.85 | 1 | 1 | **0.7** | Open rooms favour the evader, so evasion is reined in. |
| CellularAutomata (CA – *) | 1 | 0.9 | 1 | 1 | 0.85 | Open caverns with some cover. |
| RingChokepoints (Rings – *, Chokepoints) | 1 | 1 | 1 | **0.8** | 1 | The doors are the play, so the node rethinks quickly at gaps. |
| DrunkenStrokes (Strokes – *) | 1 | 1 | 1 | 1 | 1 | Baseline. |
| DiagonalLanes (Lanes – *) | 1 | **0.85** | 1 | **1.25** | 1 | Long straight runs. The getaway is tamed and the node commits to lanes (readable). |
| Tunnels (Tunnels – *) | **0.9** | 0.9 | **1.2** | 0.8 | 1 | Narrow corridors: snappier and readable, not faster. |
| FullFill / no maze | 1 | 1 | 1 | 1 | 1 | Legacy. |

**Where each multiplier applies:**

| Multiplier | Applies to |
|---|---|
| speed | Drifting target speed |
| flee | Fleeing target speed, including the stun dash |
| turn | `turnRate` |
| commit | `pathCommitmentDuration` |
| evasion | The `evasionCells` radius |

---

## 5. Telemetry: `[NODE]`

With VerboseLogging on, each node logs one line when it resolves:

```
[NODE] role=Lead outcome=Captured hits=1 alive=6.2s strength=40 lastHit=Zip(47) maze=Tunnels - Long Hallways
```

`outcome` is Captured, Escaped or Expired. Tally the outcomes per role × maze:
- **Homerun/foul:** a Lead with `Escaped` and `hits>0` is a foul ball.
- **Bass grind:** count the `hits` per Bass capture.

---

## 6. Playtest checklist
1. Lead motif in Windows/Boxes:
   - A straight approach gets dodged.
   - A feint then a commit lands.
   - A full-speed hit captures in one.
   - `[NODE]` shows mostly Captured with `hits=1`.
2. The same Lead in a Tunnels maze and a Lanes maze. It should feel more readable, but not trivial.
3. Bass in a multi-role motif:
   - The node stays inside Bass dust.
   - It takes 3–5 hits.
   - Hits push it around but it doesn't escape.
4. Multiplayer: Lead dodges whichever ship is closest, not just P1.
5. Rhythm instruments move in bursts and pauses like Groove, only lighter.
6. Tune from here: the dodge knobs on `Lead Movement.asset`, Bass `strength`, and the maze presets in `DiscoveryNavigationParams.ResolveFor`.
