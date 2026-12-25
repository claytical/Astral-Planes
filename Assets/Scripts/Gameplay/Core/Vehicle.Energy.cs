using UnityEngine;

/// <summary>Where a vehicle's energy went (trap difficulty Layer C, observation only).</summary>
public enum EnergySource { Other = 0, Boost, PlowCarve, HullChip, BoostContact, Bomb }

public partial class Vehicle
{
    // Running totals per EnergySource since spawn: observational telemetry for trapped-note
    // extraction cost ([TRAP:CATCH], docs/audits/TRAPPED_NOTES_AUDIT.md). Never read by gameplay.
    private readonly float[] _energySpentBySource = new float[6];
    private float _energyRefundedByCarve;

    public float GetEnergySpent(EnergySource src) => _energySpentBySource[(int)src];
    public float EnergyRefundedByCarve => _energyRefundedByCarve;

    public void CollectEnergy(float amount)
    {
        energyLevel += amount;
        if (energyLevel > capacity)
        {
            energyLevel = capacity;
        }

        if (playerStatsUI != null)
        {
            playerStatsUI.UpdateFuel(energyLevel, capacity);
        }

        playerStats.RecordItemCollected();

    }
    // Passive energy gain (e.g. lingering near a gravity void) that shouldn't count toward
    // playerStats' "items collected" stat the way an actual pickup via CollectEnergy does.
    public void RecoverEnergy(float amount)
    {
        if (amount <= 0f) return;
        energyLevel = Mathf.Min(capacity, energyLevel + amount);
        if (playerStatsUI != null)
        {
            playerStatsUI.UpdateFuel(energyLevel, capacity);
        }
    }

    /// <summary>Applies a role-energy carve delta (docs/audits/ENERGY_AUDIT.md §7): negative drains, positive refuels.</summary>
    public void ApplyCarveFuel(float delta, EnergySource source = EnergySource.PlowCarve)
    {
        if (delta < 0f) ConsumeEnergy(-delta, source);
        else if (delta > 0f) { _energyRefundedByCarve += delta; RecoverEnergy(delta); }
    }

    /// <summary>
    /// Fuel this collectable pays when caught: its burst's budget fuel (MotifFuelBudget, sized by
    /// the ship that discovered it), else by its track's role hardness, else its flat amount.
    /// </summary>
    public float NoteFuelFor(Collectable c)
    {
        if (c == null) return 0f;
        if (c.budgetNoteFuel > 0f && vehicleConfig != null && vehicleConfig.fuelBudgetEnabled) return c.budgetNoteFuel;
        var role = c.assignedInstrumentTrack != null ? c.assignedInstrumentTrack.ActiveProfile : null;
        return vehicleConfig != null ? vehicleConfig.NoteFuel(role, c.amount) : c.amount;
    }

    public void DrainEnergy(float amount, string source = "Unknown")
    {
        if (amount <= 0f) return;
        ConsumeEnergy(amount, source == "TimeBombCollectable" ? EnergySource.Bomb : EnergySource.Other);
    }

    public void DrainEnergy(float amount, EnergySource source)
    {
        if (amount <= 0f) return;
        ConsumeEnergy(amount, source);
    }

    // ---- [ENERGY] calibration log (VehicleConfig.logEnergyBreakdown; docs/audits/ENERGY_AUDIT.md §5/§8) ----
    private readonly float[] _energyLogBaseline = new float[6];
    private float _energyLogRefundBaseline;
    private float _energyLogWindow;
    private float _energyLogMaxPressure;
    private float _energyLogMinSpeedMul = 1f;

    private void UpdateEnergyBreakdownLog(float dt)
    {
        if (vehicleConfig == null || !vehicleConfig.logEnergyBreakdown) return;
        if (!boosting && _energyLogWindow <= 0f) { SnapshotEnergyLogBaseline(); return; }

        _energyLogWindow += dt;
        _energyLogMaxPressure = Mathf.Max(_energyLogMaxPressure, _appliedCarvePressure01);
        _energyLogMinSpeedMul = Mathf.Min(_energyLogMinSpeedMul, vehicleConfig.CarvePushbackSpeedMul(_appliedCarvePressure01));
        if (_energyLogWindow < 1f && boosting) return;

        float w = Mathf.Max(0.001f, _energyLogWindow);
        float Rate(EnergySource src) => (_energySpentBySource[(int)src] - _energyLogBaseline[(int)src]) / w;
        Debug.Log($"[ENERGY] {(profile != null ? profile.name : name)} over {w:F2}s, per sec: " +
                  $"boost {Rate(EnergySource.Boost):F1}, plowCarve {Rate(EnergySource.PlowCarve):F1}, " +
                  $"hullChip {Rate(EnergySource.HullChip):F1}, contact {Rate(EnergySource.BoostContact):F1}, " +
                  $"carveRefund {(_energyRefundedByCarve - _energyLogRefundBaseline) / w:F1} | " +
                  $"maxPressure {_energyLogMaxPressure:F2}, minSpeed {_energyLogMinSpeedMul:P0}, " +
                  $"speed {rb.linearVelocity.magnitude:F1}/{arcadeMaxSpeed:F1}, fuel {energyLevel:F1}/{capacity:F0}");
        SnapshotEnergyLogBaseline();
    }

    private void SnapshotEnergyLogBaseline()
    {
        System.Array.Copy(_energySpentBySource, _energyLogBaseline, _energyLogBaseline.Length);
        _energyLogRefundBaseline = _energyRefundedByCarve;
        _energyLogWindow = 0f;
        _energyLogMaxPressure = 0f;
        _energyLogMinSpeedMul = 1f;
    }

    public void ReportCollisionResistance(float resistance01) =>
        _dustResistance01 = Mathf.Max(_dustResistance01, Mathf.Clamp01(resistance01));

    /// <summary>Hull contact while boosting reports carve pressure (docs/audits/ENERGY_AUDIT.md §8) for the pushback.</summary>
    public void ReportCarvePressure(float pressure01) =>
        _contactCarvePressure01 = Mathf.Max(_contactCarvePressure01, Mathf.Clamp01(pressure01));

    // Average fuel ratio (energyLevel/capacity) across all active local players' vehicles.
    // Defaults to 1 (full fuel -> low pressure) when no vehicles are present, so a boot/
    // transition window doesn't read as a spurious fuel-scarcity spike.
    public static float GetFleetFuelRatio01()
    {
        var gfm = GameFlowManager.Instance;
        if (gfm == null || gfm.localPlayers == null || gfm.localPlayers.Count == 0) return 1f;

        float sum = 0f;
        int counted = 0;
        foreach (var lp in gfm.localPlayers)
        {
            var v = lp?.plane;
            if (v == null || v.capacity <= 0f) continue;
            sum += Mathf.Clamp01(v.energyLevel / v.capacity);
            counted++;
        }
        return counted > 0 ? sum / counted : 1f;
    }

    private void ApplyShipProfile(ShipMusicalProfile p, bool refillEnergy = true)
    {
        profile = p;

        arcadeMaxSpeed = p.arcadeMaxSpeed;

        rb.mass             = p.mass;
        rb.linearDamping    = p.arcadeLinearDamping;
        rb.angularDamping   = p.arcadeAngularDamping;

        capacity = p.capacity;
        if (refillEnergy) energyLevel = capacity;

        if (p.vehicleKeepClearRadiusCells > 0)
            vehicleKeepClearRadiusCells = p.vehicleKeepClearRadiusCells;
    }

    public void SyncEnergyUI()
        {
            if (playerStatsUI != null)
            {
                playerStatsUI.UpdateFuel(energyLevel, capacity);
            }

        }

    private const float TutorialRescueEnergyFraction = 0.5f;

    // Modifiers → Tank Refills (finite): refills this ship has spent, out of GameModifiers.TankRefillsThisRun.
    private int _tankRefillsUsed;

    // Ran dry on the run's first motif: the Retry / Refill prompt is up (GameFlowManager.OutOfFuel.cs).
    private bool _awaitingFuelChoice;

    /// <summary>Answers the out-of-fuel prompt with a full tank. <paramref name="spendRefill"/> is false
    /// when the prompt closed unanswered (the motif finished underneath it).</summary>
    public void ResolveOutOfFuel(bool spendRefill)
    {
        if (!_awaitingFuelChoice || _isDead) return;
        _awaitingFuelChoice = false;
        FillTank(spendRefill);
        if (playerStatsUI != null) playerStatsUI.UpdateFuel(energyLevel, capacity, _dustResistance01);
    }

    private void FillTank(bool spendRefill)
    {
        if (spendRefill) _tankRefillsUsed++;
        energyLevel = capacity;
        TriggerRefillFlash();
        Debug.Log($"[ENERGY] {(profile != null ? profile.name : name)} tank refilled, " +
                  $"{_tankRefillsUsed} of {GameModifiers.TankRefillsThisRun} used");
    }

    // Phase 0 is the tutorial motif (same test NarratedTutorialController uses to auto-start),
    // plus the pre-motif control sandbox.
    private static bool IsTutorialMotif()
    {
        if (GameFlowManager.SandboxActive) return true; // control sandbox: charging can never kill you
        var ptm = GameRefs.Phases;
        return ptm != null && ptm.CurrentPhaseIndex == 0;
    }

    private void ConsumeEnergy(float amount, EnergySource source = EnergySource.Other)
        {
            // Competitive match over: gameplay is frozen, so survivors must not drain or die while results show.
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.MatchEnded) return;
            // Empty-tank stun (Score): the tank is refilling on a fixed schedule; nothing drains it.
            if (IsStunned) return;
            if (_awaitingFuelChoice) return;
            if (amount > 0f) _energySpentBySource[(int)source] += Mathf.Min(amount, energyLevel);

            // Modifiers → Tank Refills = Infinite: spend is still recorded above (telemetry), the
            // tank just never goes down. Checked live, so toggling it mid-run applies at once.
            if (GameModifiers.InfiniteEnergy && !_isDead)
            {
                energyLevel = capacity;
                if (playerStatsUI != null) playerStatsUI.UpdateFuel(energyLevel, capacity, _dustResistance01);
                return;
            }

            energyLevel -= amount;
            energyLevel = Mathf.Max(0, energyLevel);

            // Tutorial motif: running dry refills the tank to half instead of ending the run,
            // and the narrated tutorial explains why (TutorialEvents.OutOfEnergyRescued).
            if (energyLevel <= 0 && !_isDead && IsTutorialMotif())
            {
                energyLevel = capacity * TutorialRescueEnergyFraction;
                TutorialEvents.RaiseOutOfEnergyRescued(this);
            }

            // Modifiers → Tank Refills: running dry spends a refill (a full tank) instead of dying.
            if (energyLevel <= 0 && !_isDead && _tankRefillsUsed < GameModifiers.TankRefillsThisRun)
                FillTank(spendRefill: true);

            // First motif of the run, no refills left: ask Retry / Refill instead of dying.
            if (energyLevel <= 0 && !_isDead && gfm != null &&
                gfm.TryOfferRefill(this, playerStats != null ? playerStats.GetComponent<LocalPlayer>() : null, _tankRefillsUsed))
            {
                _awaitingFuelChoice = true;
                TurnOffBoost();
                _moveInput = Vector2.zero;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                if (playerStatsUI != null) playerStatsUI.UpdateFuel(energyLevel, capacity, _dustResistance01);
                return;
            }

            // Versus → Score: running dry stuns the ship while the tank refills instead of
            // eliminating it, so every ship finishes the motif (Vehicle.Stun.cs).
            if (energyLevel <= 0 && !_isDead && GameModifiers.StunRefillOnEmpty)
            {
                BeginEmptyTankStun();
                if (playerStatsUI != null) playerStatsUI.UpdateFuel(energyLevel, capacity, _dustResistance01);
                return;
            }

            // !_isDead guards against re-entering the death cascade if this vehicle is drained
            // again after already dying (e.g. overlapping bomb blast radii in the same frame) —
            // without it, Explode/DiscardCarriedCollectables/OnVehicleDied/CheckAllPlayersOutOfEnergy
            // would all fire a second time before the delayed Destroy(gameObject, 1) catches up.
            if (energyLevel <= 0 && !_isDead)
            {
                _isDead = true;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.simulated = false;

                // Stop any in-flight damage flicker so it can't keep running after the sprite
                // is hidden below, and so isFlickering/flickerPulseRoutine end in a clean,
                // terminal state instead of a stale non-null/true left over from the coroutine
                // Unity silently halts when this object is eventually destroyed.
                if (flickerPulseRoutine != null)
                {
                    StopCoroutine(flickerPulseRoutine);
                    flickerPulseRoutine = null;
                }
                isFlickering = false;

                // Hide the vehicle immediately so the explosion VFX (a separate, independently
                // timed object) reads as the vehicle being destroyed, not as it surviving and
                // flying off while the explosion happens to its name.
                if (baseSprite != null) baseSprite.enabled = false;
                if (soulSprite != null) soulSprite.enabled = false;
                var ownCollider = GetComponent<Collider2D>();
                if (ownCollider != null) ownCollider.enabled = false;

                DiscardCarriedCollectables();
                    Explode explode = GetComponent<Explode>();
                    if (explode != null)
                    {
                        explode.Permanent();
                    }
                    playerStats?.GetComponent<LocalPlayer>()?.OnVehicleDied();
                    gfm?.CheckAllPlayersOutOfEnergy();
//                }

            }

            // Update UI
            if (playerStatsUI != null)
            {
                playerStatsUI.UpdateFuel(energyLevel, capacity, _dustResistance01);
            }
        }
}
