# Collectables (notes)

## Purpose
A `Collectable` is one note of a burst, flying out from a resolved discovery node to a landing cell picked from its step and pitch. It drifts in role-specific patterns, sounds on its step, and is caught by a ship. It is then deposited into the loop automatically or carried for a manual release. A note a ship drops becomes a time bomb.

## Owning code
| File | Responsibility |
|---|---|
| `Gameplay/Mining/Collectable.cs` | State, arrival-flight protection window, `OnDestroyed` |
| `Collectable.SpawnArrival.cs` | Arrival flight (carves gray), landing, sealed-trap lifecycle |
| `Collectable.Movement.cs` | Ghost-pulse movement intents, role patterns, home pull, vehicle flee, `IsFullyTrapped`, escape check |
| `Collectable.Collection.cs` | Pickup paths (auto / manual), full-ship bounce (`BounceOffFullVehicle`) |
| `Collectable.Carry.cs` | Carry and DSP-timed deposit (`BeginCarryThenDepositAtDsp`), ghost when unreachable |
| `Collectable.Bomb.cs`, `.BombTelegraph.cs` | Discard → time bomb → blast; telegraph ring |
| `Gameplay/Mining/CollectableTuning.cs` | Shared knobs SO |
| `Gameplay/Mining/SpawnGrid.cs` | Spawn-cell occupancy |
| `Music/InstrumentTrackCompositionSpawner.cs`, `SpawnCellResolver.cs`, `MusicalLandingMapper.cs` | Launch queue and landing cells (see [instrument-tracks.md](instrument-tracks.md)) |
| `Effects/CollectableParticles.cs`, `Effects/InkDot.cs` | Particles; ink-outlined body |

## Lifecycle
**Spawn & arrival.** Launched on its step by the spawner. Landing cell: column = step across the grid width, row = pitch within the riff's range; dust is ignored, while blocks, the vault, other notes, ships, stars and cells no ship can reach (including strips too thin for a ship beside the vault or grid edge) displace it; cells are unique across all pending and in-flight notes. A trap mode may nudge it (see [traps.md](traps.md)). The flight carves its path gray (`CollectableArrival`), except a sealed trap note, which carves nothing and opens when its dust is dug out, or after 0.75 s of a ship boosting against it (`sealForceOpenBoostSeconds`). During the flight colliders are off and pickup is refused, so ships pass through. An ordinary note then holds its landing cell open (a one-cell pocket if it landed in dust).

**Drift.** The timeline ghost pulse (`DrumTrack.OnStepChanged` crossing the note's step) sounds the note (`InstrumentTrack.PlayUncollectedPulse`: half velocity by default; a `MusicalRolePresentation` with `overrideUncollectedPulse` keeps velocity in its Min/Max range and drops gain by `uncollectedPulseGain` instead, for presets whose low velocities change timbre, e.g. Electric Guitar) and arms a movement intent for its duration: Bass charges, Lead headings, Groove burst/pause dashes, Harmony orbits, Rhythm staccato hops (one short cardinal move per pulse, then a stop; `collectableHopSeconds` / `collectableHopRadii` on the movement archetype, since 2026-12-08), all under a home pull with vehicle-flee. **Notes never carve while moving**; dust deflects them. A note only stops bouncing when its cell and all 8 neighbours are solid (`IsFullyTrapped`). Every `escapeCheckSeconds` it checks whether ships can still reach it (`IsCellReachableForShipsAnyWalls`); if not, `OpenNoteEscape` opens a ship-wide route (blocks on it become passage, uncarveable Solid cells are carved, ordinary dust and the vault are left alone).

**Speed:** `baseLinearSpeed × TempoSpeedMul(bpm) × role collectableSpeed × ±25% by MIDI velocity`, with `TempoSpeedMul = clamp((bpm / referenceBpm)^tempoSpeedExponent, 0.5, 1.75)`.

**Pickup paths:**
```
Auto:   trigger → OnCollectableCollected → BeginCarryThenDepositAtDsp → CarryAndDepositRoutine
          → arrives at the NoteVisualizer marker on its step → InstrumentTrack commits
Manual: trigger → OnCollectablePickedUpForManualRelease → Vehicle.EnqueuePendingCollectedNote
          → release button in window → Vehicle.CommitManualReleaseAtStep
          → InstrumentTrack.CommitManualReleasedNote
```
A full ship refuses the pickup and the note bounces off. A ship that couldn't release the note (`Vehicle.CanTakeNoteNow`) sees it as a ghost.

**Discard → time bomb (Flow F):**
```
discard (missed window, sacrificed, ship death) → OnManualReleaseDiscarded(step) → ArmAsTimeBomb(step)
  Rigidbody2D → Kinematic (pinned; immune to depenetration; still collides with ships)
  fuse = InstrumentTrack.ComputeDepositDsp(step) − now, floored at minFuseSeconds
  radius resolved once (ResolveAndCacheBombBlastRadius) so the telegraph ring shows the true blast
  swell + tint toward warningColor until fuse-out
→ Detonate() on fuse-out or ship bump (TriggerEarlyDetonation)
  radius = bomb.blastRadius × MusicalRoleProfile.bombBlastRadiusMul (one radius for everything)
  each ship in radius: DrainEnergy (× drainResistance01, falls off to edgeDamageFraction),
    TriggerDrainFeedback, ApplyKnockback (falls off to knockbackEdgeFraction)
  CosmicDustGenerator.TriggerDiscardBlast(source CollectableBombBlast, bombPermanentClearRatio01)
    → carves every non-block solid cell in the disk; that share become permanent craters
→ FlashThenImplode() → Destroy()
```
Most discard paths refund 25% of the note's fuel, which its burst's budget set (`Vehicle.NoteRelease.cs`). An armed bomb counts in `AnyCollectablesInFlightGlobal()`, so bridge gates wait for it.

## Data flow
- Listens: `DrumTrack.OnStepChanged`.
- Calls: `InstrumentTrack` pickup/commit, `CosmicDustGenerator.CarveCellPreserveGray` / `TriggerDiscardBlast`, `Vehicle` energy and feedback.
- `TryGetReachCell` (landing cell while in flight) feeds block doorways.
- Emits `OnDestroyed` (cleanup accounting); pickup itself is a direct call, not an event.

## Config & tuning
`Resources/Config/Collectables/Gameplay/CollectableTuning.asset` (gameplay):
| Header | What |
|---|---|
| Base Motion (+ Tempo Scaling) | Drift speed, `referenceBpm` 120, `tempoSpeedExponent` 1 |
| Deposit Timing, Idle Pulse, Note Play Pulse | Deposit timing; the pulses scale the root, so the pickup collider breathes with them |
| Note Trail | `queueFullBounceImpulse` |
| Dust Collision | `escapeCheckSeconds` 0.5 |
| Discard → Time Bomb | `blastRadius` 2 (world units), drain, `minFuseSeconds` 2, grace, `knockbackImpulse` 6 |
| Spawn Arrival Flight | `landingAvoidsBorder` |

`Resources/Config/Collectables/Visual/CollectableLookConfig.asset` (presentation):
| Header | What |
|---|---|
| Legibility: spawn arrival flight | Grey while uncatchable, bloom on landing |
| Legibility: carried-note trail | Trail slot follow, drift, release-ready glow and alphas |
| Legibility: absorb | Pickup swell, lock flash, captured tint |
| Legibility: trap shell | Crust and bubble |
| Legibility: bomb countdown + telegraph | Pulse Hz, swell, `dangerWindowSeconds` 2.5, warning/calm colours, ring and overlay alphas, flash, implosion |
| Visual: note contrast | Ink rims, two-tone motes, solid body |
| Visual: idle pulse opacity | Glow-sprite alpha range (unused while `solidBody` is on) |

Per role (`MusicalRoleProfile`): `collectableSpeed`, catch size, `bombBlastRadiusMul`, `bombPermanentClearRatio01`, `drainResistance01`. Motion patterns: `MusicalRoleMovementProfile`.

## Debug & tools
- `[TRAP:SEAL]` / `[TRAP:CATCH]` for sealed notes; `[ENERGY]` for catch payouts.

## Open items
- `Collectable.SpawnArrivalRoutine` (180 lines) is on the long-method list.
- Role-varying collectable motion is split across CollectableTuning, MusicalRoleProfile and the movement profile; moving role fields onto the movement profile is proposed.
- History: [ECOSYSTEM.md](../../ECOSYSTEM.md) Flow F, [TRAPPED_NOTES_AUDIT.md](../audits/TRAPPED_NOTES_AUDIT.md).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
