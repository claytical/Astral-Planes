# Vehicle & energy

## Purpose
The `Vehicle` is the player's ship: arcade physics, a boost that burns fuel, a plow that carves dust, ramming that damages track nodes, and a queue of carried notes for manual release. Fuel (energy) is the run's survival resource: boosting and carving spend it; caught notes, the gravity void and exit wisps refill it. Note income is a budget sized to the work, not a flat rate.

## Owning code
| File | Responsibility |
|---|---|
| `Gameplay/Core/Vehicle.cs` | Core state, movement (FixedUpdate), boost, heading smoothing, carve pushback/bite |
| `Vehicle.Energy.cs` | `ConsumeEnergy`, `DrainEnergy(amount, source)`, `CollectEnergy`, `EnergySource` tagging, tutorial floor |
| `Vehicle.Stun.cs` | Versus → Score: empty tank → stun while the tank refills |
| `Vehicle.Plow.cs` | Plow footprint, `ChipDustByVehicle` calls, carve pressure tracking |
| `Vehicle.Damage.cs` | Collisions: node damage + knockback, ring break, `TriggerDrainFeedback`, `[RECORD:HIT]` |
| `Vehicle.ManualRelease.cs`, `Vehicle.NoteRelease.cs` | Pending queue, `TryReleaseQueuedNote` (held button cascades), `CommitManualReleaseAtStep`, discard refunds |
| `Vehicle.RingPhase.cs` | Ghost phase-through when a ring stack lands on a ship |
| `Vehicle.CloseUpFade.cs` | Record collect close-up: `FadeForCloseUp` fades every renderer (and the unparented tether) out and keeps them off; `RestoreFromCloseUp` on the cut back, reset or `OnDisable` |
| `Vehicle.Recovery.cs` | Out-of-bounds / stuck recovery, gravity-void refuel |
| `Vehicle.StatusGlow.cs` | Low-fuel warm pulse, void-refuel cool shimmer |
| `Vehicle.NoteTrailVisuals.cs` | Carried-note trail |
| `Vehicle.CarveTrail.cs` | Carve trail: the boost ribbon (each ship's `trail` prefab, a TrailRenderer) tints toward the colour of the dust being carved and eases back after; a carve spray ParticleSystem on the trail bursts in that colour, scaled by dust units chipped (+ a pop per broken cell). Fed by `ReportCarve(VehicleChipResult)` from both the plow and hull-contact chips |
| `Music/MotifFuelBudget.cs` | Prices each burst's notes for the ship that caught the node |
| `Gameplay/Core/GameModifiers.cs` | The "what happens at empty" gates (Tank Refills, prompts, Score stun). Versus ignores every modifier |
| `Gameplay/Core/RunHandicap.cs` | Refills in force this run; asks at the end whether to keep a raise |
| `Managers/GameFlowManager.OutOfFuel.cs` | Out of Fuel prompt (Retry / Refill) on the first motif |
| `UI/Boundaries.cs`, `UI/BoundaryWrap.cs` | Screen-edge walls (see Screen edges) |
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
5. **Zero fuel**, checked in this order (`ConsumeEnergy`):
   1. Ignored once the match has ended, or while stunned or waiting on the prompt.
   2. **Tank Refills = Infinite** (co-op): the tank never drains.
   3. **Tutorial / sandbox:** the tank resets to 50%.
   4. **Tank Refills** (co-op): spend one for a full tank.
   5. **First motif of the run** (co-op / solo; the tutorial phase doesn't count): an Out of Fuel prompt offers Retry or Refill, up to 3 refills. TrackFinished later asks whether to keep the raise.
   6. **Versus → Score:** the ship is **stunned** for `emptyTankStunSeconds` (5 s; no steering or boost, can't be drained, velocity bleeds off at `emptyTankStunBrake`). Carried notes drop and the tank refills over the stun. Tells: a refuel-coloured glow that grows with the tank, the fuel bar shimmer, a refill bloom at the end.
   7. **Otherwise the ship dies** and drops its notes, and is used up for the session (`Hangar`). Co-op with 2+ players opens a 30 s window to pick another ship; game over when everyone is out. Survival has no respawn ([multiplayer.md](multiplayer.md)).

## Energy economy
Every drain goes through `ConsumeEnergy`, tagged with an `EnergySource` (Boost, PlowCarve, HullChip, BoostContact, Bomb, Other).

**Drains**
| Source | Rate |
|---|---|
| Boost | `burnRate × trigger` (min 0.2) **per second** (×dt since 12-04; ship values ×50 to keep the feel). Spool-up ships start at 25%. Burns through bridges |
| Carving | `carveFuelBasePerCell` (the carve fee, filler included: 0.25 from 12-12, **0.75** on `DefaultVehicleConfig` since 12-13) + `carveFuelPerCell × pressure`, once per broken cell |
| Hull contact while boosting | Per touching cell, stacking: `1/s × lerp(1, 0.1, drainRes) × lerp(1, 5, pressure)`. The pressure part eases in over a spool-up ship's spool time |
| Bomb blast | `10 × lerp(1, 0.1, role drainRes)`, ×0.25 at the edge |

**Gains** (capped at capacity)
| Source | Amount |
|---|---|
| Note caught | The burst's **fuel budget** (below), 2–25 per note |
| Fresh dust | `FreshDustYield` = lerp(0.1, 0.6, hardness) on the first break of a never-carved role cell |
| Failed / sacrificed release | 25% of the note's energy |
| Gravity void | 20 per second while inside (`voidEnergyRecoveryPerSecond`) |
| SuperNode shard | capacity ÷ shard count |
| Exit wisp | Full tank for **every living ship**, whoever grabs it (`Wisp.RefillAllLivingVehicles`) |

**Fuel budget** (`MotifFuelBudget.cs`, `[ENERGY:BURST]`). When a burst spawns, every note in it is worth the same:

`clamp(mean cost per note × MotifProfile.energyTightness, 2, 25)`

- *Cost per note* = cruise time chasing it + a share of access carving (more live dust, more) + digging out that note's own trap. Path cells are priced as boost time + the carve fee × plow width.
- It is priced for the **ship that hit the node**, or the average living ship if there is none. A costly ship is paid more, so the budget evens ships out on average but not within a burst.
- Tightness 1.0 (default) breaks even with the estimate, 0.7 is tight, 1.5 generous. Only Ascending is tuned (0.32).
- If a note has no budget (`fuelBudgetEnabled` off), it pays the older hardness rate, `NoteFuel` = lerp(5, 16, role hardness).

**Carve pressure** (`VehicleConfig.CarvePressure01`): `pressure = hardness × (1 − bypass) / plowChipAmount^chipPressureExponent (0.75)`. `Vehicle.Plow` tracks the footprint's max; `CosmicDust.HandleBoostCollision` reports hull contact (`ReportCarvePressure`, latched across the step because `OnCollisionStay2D` runs after `FixedUpdate`).
- **Pushback:** boosted target speed × (1 − `carvePushbackMax` 0.6 × pressure).
- **Bite:** velocity × (1 − `carveBiteSpeedLoss` 0.3 × pressure) when pressure jumps more than `carveBiteThreshold` 0.15 in a tick.
- Boost hull carving uses `plowChipAmount` (chips), not instant clears.

Result: every broken cell costs 0.75 fuel plus up to 1 more for pressure, filler included, and a wide plow pays it for each cell it breaks. Boosting is still the steadiest drain, ordinary flying is free, and hard dust costs both speed and fuel. What strains a careful player is *forced* carving: Star food, trapped notes, and re-carving after a lost Star.

## Data flow
- Calls `CosmicDustGenerator.ChipDustByVehicle` / `SetVehicleKeepClear` / `ReleaseVehicleKeepClear`. A ship carve is the only path that blooms a flower (with bomb blasts).
- Calls `NoteVisualizer.TryGetNextUnlitStepExcluding`, `SetManualReleaseCuePosition`, `ClearManualReleaseCue`.
- Polls the DSP clock (`DrumTrack.Clock`) for release windows; subscribes to no drum events.
- `DrainEnergy` is the entry point for outside damage (dust collision, bombs). `UpdateVoidEnergyRecovery` → `SetVoidRefueling` → `PlayerStats.SetFuelRefueling`.

## Screen edges
`Boundaries` fits four walls to the camera: the bottom one sits on the note visualizer, the top one on the player stats, and they refit when the session's aspect lock changes. Ships are clamped at every edge.
- **Wrap is off.** `BoundaryWrap` (left/right only) can carry ships through a membrane to the other side, but `wrapEnabled` is 0 in GeneratedTrack, so that code is dormant. Path choice also forces it off and restores it.
- **Discovery nodes** bounce softly off the edges, and escape only left or right, where there is no dust, and only after they have been hit.
- **Notes** are pushed inward.

## Config & tuning
**Per ship** (`ShipMusicalProfile`, "feel"): Movement, Coast/Stop, Physics (mass), Impact (damage curve, `impactSpeedCap`), Fuel Tradeoffs (capacity, `burnRate` 5–100/s, spool-up), Plow footprint / carving feel / steering, archetypes (Needle, Redline), Soul Sprite.

| Ship | Speed | Mass | Tank | Burn/s | Spool | Plow (half-width / depth) | Chip | Bypass |
|---|---|---|---|---|---|---|---|---|
| Chonky | 11 | 2.5 | 50 | 15 | 0 | 2 / 4 | 2 | 0.8 |
| Cruz | 12 | 1.4 | 50 | 25 | 1 s | 1 / 2 | 3 | 0 |
| Howler | 18 | 0.8 | 125 | 40 | 0 | 1 / 3 | 3 | 0 |
| Sandwave | 14 | 1 | 75 | 12.5 | 0 | 1 / 1 | 1 | 0 |
| Squiggle | 20 | 0.6 | 50 | 15 | 1.5 s | 0 / 1 | 1 | 0 |
| Swoop | 8 | 1.3 | 110 | 20 | 0 | 1 / 2 | 2 | 0 |
| Tumble | 16 | 2 | 50 | 12.5 | 0 | 1 / 2 | 1 | 0 |
| Zip | 18 | 0.9 | 100 | 25 | 0 | 1 / 2 | 2 | 0 |

**All ships, rules** (`Resources/Config/Ship/Gameplay/DefaultVehicleConfig.asset`):
| Header | What |
|---|---|
| Physics Safety, Heading, Input | Angular cap, turn-rate cap, input timeout |
| Manual Note Release | Queue size, arm window, grace, auto-commit, `ringBreakMinImpactSpeed` |
| Role Energy | `NoteFuel` (fallback rate) and `FreshDustYield` ranges, `carveFuelBasePerCell` 0.75, `carveFuelPerCell` 1 |
| Fuel Budget | `fuelBudgetEnabled`, `defaultEnergyTightness` 1, `budgetCruiseSecondsPerNote` 0.2 at `budgetChaseRefSpeed` 14, `budgetAccessCellsPerDustPerNote` 0.08 (max 8 cells), `budgetHullDrainPerSecond` 1, `budgetMinNoteFuel` 2, `budgetMaxNoteFuel` 25 (C# defaults, not yet written to the asset) |
| Empty tank (Score) | `emptyTankStunSeconds` 5, `emptyTankStunBrake` 4 |
| Carve Pressure | `chipPressureExponent`, `carvePushbackMax`, `carveBiteSpeedLoss`, `carveBiteThreshold` |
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
- `[ENERGY]` breakdown by source (`logEnergyBreakdown`); `[ENERGY:BURST]` per burst (`logFuelBudget`).
- **Tools/Astral Planes/Report Motif Energy Budget** writes [ENERGY_AUDIT_TABLES.md](../audits/ENERGY_AUDIT_TABLES.md) (per-ship, per-role fuel; payback seconds per harvest).

## Open items
- Carve trail (2026-12-10): compiled, not playtested.
- The fuel budget has been playtested on Ascending only. Its trap term overpays heavy diggers (Chonky earns back about 95% of its spend, Swoop about 48%; ENERGY_AUDIT §9a).
- Hull drain stacks per touching cell (F5): [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md). F4 (bypass and hull drain) and F6 (exit wisp) are fixed.
- `Vehicle` was not split (T3-9): movement, fuel, carve bite and heading share core state.
- History: [ENERGY_AUDIT.md](../audits/ENERGY_AUDIT.md) (§7 role energy, §8 carve pressure, §9 fuel budget, §10 Tank Refills), [LEGIBILITY_AUDIT.md](../audits/LEGIBILITY_AUDIT.md) C2/C3/D2.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
