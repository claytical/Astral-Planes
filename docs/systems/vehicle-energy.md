# Vehicle & energy

## Purpose
The `Vehicle` is the player's ship: arcade physics, a boost that burns fuel, a plow that carves dust, ramming that damages track nodes, and a queue of carried notes for manual release. Fuel (energy) is the run's survival resource: boosting and grinding hard dust spend it; caught notes, the gravity void and exit wisps refill it.

## Owning code
| File | Responsibility |
|---|---|
| `Gameplay/Core/Vehicle.cs` | Core state, movement (FixedUpdate), boost, heading smoothing, carve pushback/bite |
| `Vehicle.Energy.cs` | `ConsumeEnergy`, `DrainEnergy(amount, source)`, `CollectEnergy`, `EnergySource` tagging, tutorial floor |
| `Vehicle.Plow.cs` | Plow footprint, `ChipDustByVehicle` calls, carve pressure tracking |
| `Vehicle.Damage.cs` | Collisions: node damage + knockback, ring break, `TriggerDrainFeedback`, `[RECORD:HIT]` |
| `Vehicle.ManualRelease.cs`, `Vehicle.NoteRelease.cs` | Pending queue, `TryReleaseQueuedNote` (held button cascades), `CommitManualReleaseAtStep`, discard refunds |
| `Vehicle.RingPhase.cs` | Ghost phase-through when a ring stack lands on a ship |
| `Vehicle.CloseUpFade.cs` | Record collect close-up: `FadeForCloseUp` fades every renderer (and the unparented tether) out and keeps them off; `RestoreFromCloseUp` on the cut back, reset or `OnDisable` |
| `Vehicle.Recovery.cs` | Out-of-bounds / stuck recovery, gravity-void refuel |
| `Vehicle.StatusGlow.cs` | Low-fuel warm pulse, void-refuel cool shimmer |
| `Vehicle.NoteTrailVisuals.cs` | Carried-note trail |
| `Vehicle.CarveTrail.cs` | Carve trail: the boost ribbon (each ship's `trail` prefab, a TrailRenderer) tints toward the colour of the dust being carved and eases back after; a carve spray ParticleSystem on the trail bursts in that colour, scaled by dust units chipped (+ a pop per broken cell). Fed by `ReportCarve(VehicleChipResult)` from both the plow and hull-contact chips |
| `Gameplay/Core/VehicleReleaseCue.cs` | Approach ring → open-window disc |
| `Gameplay/Core/VehicleSwallowScale.cs` | Swallow scale effect |
| `Gameplay/Core/NotePlacementMethod.cs` | `Auto` (default) / `Manual` per player |
| `Music/Profiles/ShipMusicalProfile.cs`, `ShipMusicalProfileLoader.cs` | Per-ship feel |
| `Music/Profiles/VehicleConfig.cs` | Shared ship rules and tells |
| `UI/Fuel.cs`, `UI/PlayerStats.cs`, `UI/VehicleStatDisplay.cs` | Fuel bar, stats, 4-stat radar on ship select |

Ships: Chonky, Cruz, Howler, Sandwave, Squiggle, Swoop, Tumble, Zip (`Resources/Profiles/Vehicles/`).

## Lifecycle
1. **Launch:** `LocalPlayer.Launch` spawns the ship in a spawn pocket; it registers with `GameFlowManager`. A ship starts full; there is no refill on motif or phase change.
2. **Per physics tick:** input → heading (turn-rate capped; idle + contact freezes the nose to stop collision jitter) → thrust/boost → carve pressure pushback and bite → plow carves → keep-clear pocket follows the ship.
3. **Collisions:** discovery nodes take `GetForceAsDamage()` and knockback; a deliberate ring hit (boosting or `relativeVelocity ≥ ringBreakMinImpactSpeed`) breaks a pending ring tether; record collisions go to `Records.TryCollectRecord`.
4. **Notes:** see [collectables.md](collectables.md). In Manual mode the release cue ring contracts over the last `releaseApproachLookaheadSeconds`; when the window opens it becomes a filled pulsing disc (outline = wait, disc = now).
5. **Zero fuel:** Tank Refills are spent first; on the run's first motif (co-op/solo) an Out of Fuel prompt then offers Retry / Refill up to 3 refills (ENERGY_AUDIT §10). Otherwise the ship dies and drops its notes; that ship is used up for the session (`Hangar`). Co-op with 2+ players opens a 30 s window to pick another ship; game over when everyone is out. In Versus → Survival there is no respawn (see [multiplayer.md](multiplayer.md)). In Versus → **Score** the ship is not eliminated: it is **stunned** for `VehicleConfig.emptyTankStunSeconds` (5 s; no steering or boost, can't be drained, velocity bleeds off at `emptyTankStunBrake`), carried notes drop, and the tank refills over the stun. Tells: a refuel-coloured glow that grows as the tank fills, the fuel bar shimmer, and the refill bloom at the end (`Vehicle.Stun.cs`, gate `GameModifiers.StunRefillOnEmpty`). In the tutorial/sandbox, running dry resets to 50%.

## Energy economy
Every drain goes through `ConsumeEnergy`, tagged with an `EnergySource` (Boost, PlowCarve, HullChip, BoostContact, Bomb, Other).

**Drains**
| Source | Rate |
|---|---|
| Boost | `burnRate × trigger` (min 0.2) **per second** (×dt since 12-04; ship values ×50 to keep the feel). Spool-up ships start at 25%. Burns through bridges |
| Carving | `carveFuelBasePerCell` (the carve fee, filler included: 0.25 from 12-12, **0.75** on `DefaultVehicleConfig` since 12-13) + `carveFuelPerCell × pressure`, once per broken cell |
| Hull contact while boosting | Per touching cell, stacking: `1/s × lerp(1, 0.1, drainRes) × lerp(1, 5, carveRes)` × `lerp(1, 5, pressure)` |
| Bomb blast | `10 × lerp(1, 0.1, role drainRes)`, ×0.25 at the edge |

**Gains** (capped at capacity)
| Source | Amount |
|---|---|
| Note caught | Per-burst **fuel budget** (2026-12-12, `MotifFuelBudget.cs`): clamp(discovering ship's estimated cost per note × `MotifProfile.energyTightness`, 2, 25); see ENERGY_AUDIT.md §9. With `fuelBudgetEnabled` off: `NoteFuel` = lerp(5, 16, role hardness) |
| Fresh dust | `FreshDustYield` = lerp(0.1, 0.6, hardness) on the first break of a never-carved role cell |
| Failed / sacrificed release | 25% of the note's energy |
| Gravity void | per second while inside |
| SuperNode shard | capacity ÷ shard count |
| Exit wisp | Full tank for the ship that grabs it |

**Carve pressure** (`VehicleConfig.CarvePressure01`): `pressure = hardness × (1 − bypass) / plowChipAmount^chipPressureExponent (0.75)`. `Vehicle.Plow` tracks the footprint's max; `CosmicDust.HandleBoostCollision` reports hull contact (`ReportCarvePressure`, latched across the step because `OnCollisionStay2D` runs after `FixedUpdate`).
- **Pushback:** boosted target speed × (1 − `carvePushbackMax` 0.6 × pressure).
- **Bite:** velocity × (1 − `carveBiteSpeedLoss` 0.3 × pressure) when pressure jumps more than `carveBiteThreshold` 0.15 in a tick.
- Boost hull carving uses `plowChipAmount` (chips), not instant clears.

Result: carving costs well under one fuel per cell while a note pays 5–16, so open-space boosting is what drains a tank. Hard dust mostly slows the ship.

## Data flow
- Calls `CosmicDustGenerator.ChipDustByVehicle` / `SetVehicleKeepClear` / `ReleaseVehicleKeepClear`. A ship carve is the only path that blooms a flower (with bomb blasts).
- Calls `NoteVisualizer.TryGetNextUnlitStepExcluding`, `SetManualReleaseCuePosition`, `BlastManualReleaseCue`, `ClearManualReleaseCue`.
- Polls the DSP clock (`DrumTrack.Clock`) for release windows; subscribes to no drum events.
- `DrainEnergy` is the entry point for outside damage (dust collision, bombs). `UpdateVoidEnergyRecovery` → `SetVoidRefueling` → `PlayerStats.SetFuelRefueling`.

## Config & tuning
**Per ship** (`ShipMusicalProfile`, "feel"): Movement, Coast/Stop, Physics (mass), Impact (damage curve, `impactSpeedCap`), Fuel Tradeoffs (capacity, `burnRate` 5–100/s, spool-up), Plow footprint / carving feel / steering, archetypes (Needle, Redline), Soul Sprite.

**All ships, rules** (`Resources/Config/Ship/Gameplay/DefaultVehicleConfig.asset`):
| Header | What |
|---|---|
| Physics Safety, Heading, Input | Angular cap, turn-rate cap, input timeout |
| Manual Note Release | Queue size, arm window, grace, auto-commit, `ringBreakMinImpactSpeed` |
| Role Energy | `NoteFuel`, `FreshDustYield` ranges |
| Carve Pressure | `carveFuelPerCell`, `chipPressureExponent`, `carvePushbackMax`, `carveBiteSpeedLoss`, `carveBiteThreshold` |
| Recovery, Gravity Void Detection / Refuel | Out of bounds; void probe and refuel rate |
| Trail, Spawn Pocket, Turbulence | Wake protection, spawn pocket, dormant-star buffeting |

**All ships, look and sound** (`Resources/Config/Ship/Visual/VehicleLookConfig.asset`):
| Header | What |
|---|---|
| Legibility: release cue | `releaseApproachLookaheadSeconds`, ring and disc size/opacity/pulse/thickness (disc alpha 0.05–0.15), `energyCueAlpha` |
| Legibility: ring phase-through, placement resonance, drain feedback | `ringPhaseGhostAlpha`, hull tint toward the carried note, drain shrink/flicker |
| Legibility: fuel status tells, fuel bar status pulses | `lowFuelThreshold01`, colours, Hz (ship glow and HUD bar) |
| Visual: carve trail | `carveSprayPrefab` (`Prefabs/Fleet/CarveSpray.prefab`), ribbon tint strength/in-speed/release seconds, full-intensity units/s, particles per unit/per break/per-frame cap, spray speed/size ranges, cone |
| Visual: ship, fuel bar change FX, drain heaviness | Status glow size, cue draw order, tether start; bar swell/squeeze/shake/tints |
| Audio: occupied-step release | Velocity multiplier, octave accent |

## Debug & tools
- `[ENERGY]` breakdown by source (`logEnergyBreakdown`).
- **Tools/Astral Planes/Report Motif Energy Budget** writes [ENERGY_AUDIT_TABLES.md](../audits/ENERGY_AUDIT_TABLES.md) (per-ship, per-role fuel; payback seconds per harvest).

## Open items
- Carve trail (2026-12-10): compiled, not playtested.
- Role energy and carve pressure: compiled, not playtested. Tutorial and Platform Zero are the tightest motifs.
- Hull drain stacks per touching cell (F5); `carveResistanceBypass01` doesn't reduce hull drain (F4); in multiplayer the exit wisp refills only one ship (F6).
- `Vehicle` was not split (T3-9): movement, fuel, carve bite and heading share core state.
- History: [ENERGY_AUDIT.md](../audits/ENERGY_AUDIT.md) (§7 role energy, §8 carve pressure), [LEGIBILITY_AUDIT.md](../audits/LEGIBILITY_AUDIT.md) C2/C3/D2.

---
Last verified against code: 2026-12-08 (6a6e1e2c).
