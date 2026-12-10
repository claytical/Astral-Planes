using System;
using System.Collections;
using UnityEngine;

public partial class CosmicDust
{

    [SerializeField] private DustPluckSettings pluck = new()
    {
        swellSeconds = 1.4f,
        minDurationTicks = 360,
        maxDurationTicks = 1440,
        minVelocity127 = 40f,
        maxVelocity127 = 70f,
        minCooldownSeconds = 3f,
        maxCooldownSeconds = 6f
    };

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (_isDespawned || _isBreaking) return;
        if (gen == null || _drumTrack == null) return;

        var vehicle = collision.collider != null ? collision.collider.GetComponent<Vehicle>() : null;
        if (vehicle == null) return;
        DriveVehicleCompression(vehicle, collision);
        float dt = Time.fixedDeltaTime;

        if (vehicle.boosting) HandleBoostCollision(vehicle, dt);
        else HandleNonBoostCollision(vehicle, dt);
    }

    private void HandleBoostCollision(Vehicle vehicle, float dt)
    {
        float drainRes = Mathf.Clamp01(clearing.drainResistance01);
        float drainPerSec = Mathf.Max(0f, interaction.energyDrainPerSecond);

        var gp = _drumTrack.WorldToGridPosition(transform.position);
        float bypass = vehicle.profile != null ? vehicle.profile.carveResistanceBypass01 : 0f;
        float liveResistance = gen.GetLiveCarveResistance01(gp);
        float effectiveResistance = liveResistance * (1f - Mathf.Clamp01(bypass));
        vehicle.ReportCollisionResistance(effectiveResistance);

        // Carve pressure folds in the ship's chip/bypass stats (docs/audits/ENERGY_AUDIT.md §8); raw hardness
        // is the fallback when no config is wired.
        var vcfg = vehicle.Config;
        float pressure = vcfg != null ? vcfg.CarvePressure01(liveResistance, vehicle.profile) : liveResistance;
        if (effectiveResistance < 1f) vehicle.ReportCarvePressure(pressure);

        float energyCostMul = Mathf.Lerp(1f, 5f, pressure);
        float spoolUpSeconds = vehicle.profile != null ? vehicle.profile.boostSpoolUpSeconds : 0f;
        if (spoolUpSeconds > 0f)
        {
            float spoolUp01 = Mathf.Clamp01(vehicle.BoostHeldSeconds / spoolUpSeconds);
            energyCostMul = Mathf.Lerp(1f, energyCostMul, spoolUp01);
        }
        // drainResistance01: 0 = full drain rate, 1 = no drain (see MusicalRoleProfile.cs) — Lerp
        // must run from full (1.0) down to minimal (0.1) as drainRes rises, not the reverse.
        vehicle.DrainEnergy(drainPerSec * Mathf.Lerp(1.0f, 0.1f, drainRes) * energyCostMul * dt, EnergySource.BoostContact);

        if (effectiveResistance >= 1f) return;

        // Hull contact chips at the ship's own plow rate (same rule as the footprint in
        // Vehicle.DoPlowTick) instead of carving instantly — otherwise hull size, not plow
        // stats, decides how much harvestable dust a ship reveals beside its footprint.
        // Progress shares ChipDustByVehicle's per-cell accumulator with the plow.
        int chipAmount = vehicle.profile != null ? Mathf.Max(1, vehicle.profile.plowChipAmount) : 1;
        TriggerCarveEmissionSpike();
        vehicle.ApplyCarveFuel(gen.ChipDustByVehicle(gp, chipAmount, _timings.clearFadeOutSeconds, bypass, vehicle.profile, vehicle.Config, out var chip), EnergySource.HullChip);
        vehicle.ReportCarve(chip);
        TriggerChargeTintPulse();
    }

    private void HandleNonBoostCollision(Vehicle vehicle, float dt)
    {
        // Pause (don't reset) swell accumulation while idle-suppressed: resetting would force a
        // full swell rebuild on every twitch, while letting it keep accumulating unchecked would
        // cause an immediate max-bloom spike the instant suppression lifts.
        bool idleSuppressed = vehicle.IsDustPluckIdleSuppressed;
        if (!idleSuppressed) _nonBoostClearSeconds += dt;

        if (_currentPluckVehicle != vehicle)
        {
            _currentPluckVehicle = vehicle;
            _nextDustPluckTime = Time.time;
            // Highlight is now a continuous ramp tied to the contact envelope, not a fixed-
            // duration pulse — see TickCollisionHighlight (CosmicDust.VehicleCompression.cs).
        }

        if (Role == MusicalRole.None || Time.time < _nextDustPluckTime) return;
        if (idleSuppressed) return;
        PlayNonBoostDustPluck(vehicle);
    }

    private void PlayNonBoostDustPluck(Vehicle vehicle)
    {
        float hold01 = Mathf.Clamp01(_nonBoostClearSeconds / Mathf.Max(0.01f, pluck.swellSeconds));
        float bloom01 = hold01 * hold01;
        int durTicks = Mathf.RoundToInt(Mathf.Lerp(pluck.minDurationTicks, pluck.maxDurationTicks, bloom01));
        float vel127 = Mathf.Lerp(pluck.minVelocity127, pluck.maxVelocity127, bloom01);
        if (HasBloomedFlower) vel127 = RegisterFlowerBumpVelocity(vel127);
        float cooldown = Mathf.Lerp(pluck.maxCooldownSeconds, pluck.minCooldownSeconds, bloom01);

        // Passing cooldown as minGapSeconds makes InstrumentTrackController's per-vehicle gate
        // authoritative over this cell's own cooldown, closing the cross-cell race where several
        // adjacent cells touching the same vehicle each independently re-arm on staggered clocks.
        GameRefs.Tracks?.PlayDustChordPluck(vehicle, Role, bloom01, 4, durTicks, vel127, cooldown);
        // minCooldownSeconds must exceed the max single quantization step, or a cell could
        // re-arm and fire again before its first (now-delayed) pluck actually sounds.
        _nextDustPluckTime = Time.time + cooldown;
    }

    // Carve's distinct, non-color cue: a brief emission spike (obviously "more particles" for a
    // moment) instead of another tint pulse competing with the bump-pulse/regrow-glow/charge-pulse
    // channel. Uses the same tracked single-slot emission-multiplier lane as the grow-in ramp
    // (_emissionMulRoutine, CosmicDust.Lifecycle.cs) — safe here since carve only ever fires on an
    // already-settled, fully-grown cell, never mid grow-in.
    private void TriggerCarveEmissionSpike()
    {
        if (_emissionMulRoutine != null) { StopCoroutine(_emissionMulRoutine); _emissionMulRoutine = null; }
        _emissionMulRoutine = StartCoroutine(CarveEmissionSpikeRoutine());
    }

    private IEnumerator CarveEmissionSpikeRoutine()
    {
        yield return _particles.LerpEmissionMultiplier(_particles.CurrentMultiplier, 5f, 0.08f);
        yield return _particles.LerpEmissionMultiplier(5f, 1f, 0.35f);
        _emissionMulRoutine = null;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        var vehicle = collision.collider != null ? collision.collider.GetComponent<Vehicle>() : null;
        if (vehicle == null) return;
        _nonBoostClearSeconds = 0f;
        ResetVisualToBase();

        if (_currentPluckVehicle == vehicle)
        {
            _currentPluckVehicle = null;
            _nextDustPluckTime = -999f;
        }
    }
}
