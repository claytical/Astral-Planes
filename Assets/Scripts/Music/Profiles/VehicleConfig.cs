using UnityEngine;

/// <summary>
/// Shared ship rules for the whole fleet: heading, manual note release windows, ring breaking,
/// recovery, gravity-void refuel, role energy and carve pressure, wake, spawn pocket, turbulence.
/// How ships look and sound (release cue, fuel tells, fuel bar FX, resonance) lives on
/// VehicleLookConfig; per-ship feel lives on ShipMusicalProfile.
/// </summary>
[CreateAssetMenu(fileName = "VehicleConfig", menuName = "Astral Planes/Ship/Vehicle Config (all ships)")]
public class VehicleConfig : ScriptableObject
{
    [Header("Physics Safety")]
    [Tooltip("Hard ceiling on rigidbody angular velocity (deg/s), applied every physics tick regardless of ship. Safety clamp, not a per-ship feel knob — see arcadeAngularDamping on ShipMusicalProfile for day-to-day rotational feel.")]
    public float maxAngularVelocityDegPerSec = 540f;

    [Header("Heading")]
    [Min(0f), Tooltip("Max degrees per second the nose turns toward its target heading (input while pressing into something, velocity in free flight). 0 = snap instantly (old behaviour, jitters against walls).")]
    public float headingTurnRateDegPerSec = 720f;
    [Min(0f), Tooltip("Below this speed (world units/s) the nose stops following velocity and follows input instead, so tiny solver push-outs don't swing it.")]
    public float headingMinSpeed = 0.25f;
    [Min(0f), Tooltip("Idle (no drift input, no charge) and touching a collider: rotation is frozen and speed is capped to this, so a ship overlapping a wall settles out gently with its nose in place. 0 = no cap.")]
    public float contactIdleMaxSpeed = 0.5f;

    [Header("Manual Note Release")]
    [Tooltip("Max notes a ship can carry at once in Manual placement. A full queue refuses further pickups (docs/audits/LEGIBILITY_AUDIT.md C1).")]
    public int manualReleaseQueueCapacity = 9;
    [Tooltip("If true, button press ARMS the next unlit placeholder; the note auto-commits when the playhead reaches that step.")]
    public bool manualReleaseUseArmLock = true;
    [Range(0.5f, 16f)]
    [Tooltip("How far ahead (in steps) the next placeholder can be for the press to count as an ARM. Also sizes the ring/tether window visuals. (Also drives the look.)")]
    public float manualReleaseArmAheadSteps = 6f;
    [Range(0f, 2f)]
    [Tooltip("Minimum arm window in real time (seconds). Overrides manualReleaseArmAheadSteps when step duration is short (e.g. high stepsPerLoop profiles). Set to 0 to disable. (Also drives the look.)")]
    public float manualReleaseArmAheadMinSeconds = 0.5f;
    [Range(0.05f, 1.0f)]
    [Tooltip("How close (in steps) the playhead must be to the armed target for auto-commit.")]
    public float manualReleaseAutoCommitEpsSteps = 0.35f;
    [Range(0f, 2f)]
    [Tooltip("Grace period (in steps) after a commit window closes for retroactive acceptance.")]
    public float manualReleaseGracePeriodSteps = 0.5f;
    [Range(0f, 2f)]
    [Tooltip("After committing a note, briefly ignore collision with the motif ring's collider so depositing a note doesn't immediately break it via the vehicle's own follow-through collision (Vehicle.Damage.cs's TryBreakNextPendingTether hazard).")]
    public float postCommitRingCollisionImmunitySeconds = 0.5f;
    [Min(0f)]
    [Tooltip("Minimum impact speed (relative velocity) for a non-boosting collision with the motif ring to break a pending note. Boosting always breaks; slower bumps only bounce and play the denial shake.")]
    public float ringBreakMinImpactSpeed = 8f;

    [Header("Plow")]
    [Tooltip("Fade duration when a cell is carved. Also controls how long cells stay in Clearing state, which sustains velocity drain on the vehicle. (Also drives the look.)")]
    public float plowFadeSeconds = 0.15f;

    [Header("Input")]
    [Tooltip("Seconds before auto-zero if Move() isn't called.")]
    public float inputTimeout = 0.15f;

    [Header("Empty Tank Stun (Versus Score only)")]
    [Min(0f)]
    [Tooltip("Versus → Score: a ship that runs dry is stunned (no steering or boost, can't be drained) for this many seconds while its tank refills, instead of being eliminated. Carried notes are dropped.")]
    public float emptyTankStunSeconds = 5f;
    [Range(0f, 20f)]
    [Tooltip("How quickly a stunned ship's velocity bleeds off (per second, exponential). It stays collidable, so it can still be shoved.")]
    public float emptyTankStunBrake = 4f;

    [Header("Recovery")]
    [Tooltip("Master switch for out-of-bounds / stuck-in-void recovery (glide or teleport the ship back to its last safe cell).")]
    public bool enableRecovery = true;
    [Tooltip("Allow some overshoot before recovery triggers.")]
    public float viewportOobMargin = 0.15f;
    [Tooltip("World-space margin outside DrumTrack.PlayArea before recovery triggers. Tighter than viewportOobMargin — catches cases like ending up inside the NoteVisualizer strip, which is still within the full camera viewport.")]
    public float playAreaOobMargin = 0.5f;
    [Tooltip("Cooldown between two recoveries, so a ship hovering on the boundary doesn't get yanked back repeatedly.")]
    public float minSecondsBetweenRecoveries = 0.75f;
    [Tooltip("How far (grid cells) around the last safe cell recovery searches for an empty cell to return the ship to.")]
    public int respawnSearchRadiusCells = 8;
    [Tooltip("Speed threshold below which vehicle is considered 'not moving'.")]
    public float stuckSpeedThreshold = 0.35f;
    [Tooltip("Seconds inside void while not moving before ejection.")]
    public float stuckSecondsInVoid = 0.60f;
    [Tooltip("Seconds a vehicle must stay below stuckSpeedThreshold before dust-pluck triggering is suppressed (independent of gravity voids).")]
    public float dustPluckIdleSuppressSeconds = 2.0f;
    [Tooltip("If true, recovery locks player movement input and glides the vehicle back to safety over recoveryReturnSeconds instead of an instant, silent teleport.")]
    public bool lockMovementDuringRecovery = true;
    [Tooltip("Seconds the animated return-to-safety glide takes. (Also drives the look.)")]
    public float recoveryReturnSeconds = 0.6f;
    [Tooltip("Multiplier of arcadeMaxSpeed for the outward exit velocity applied once a void-trap eject reaches its target rim position.")]
    public float voidEjectExitSpeedMultiplier = 0.35f;

    [Header("Gravity Void Detection")]
    [Tooltip("Radius (world units) of the overlap probe that decides whether the ship is inside a gravity void. Also sets the rim margin for void ejects. The void's own size, rings and timing are on CosmicDustGeneratorConfig → Gravity Void.")]
    public float voidProbeRadiusWorld = 0.6f;

    [Header("Gravity Void Refuel")]
    [Min(0f), Tooltip("Fuel recovered per second while a vehicle is inside a gravity void (flat units, same scale as ship capacity 50–175). 0 disables void refuel.")]
    public float voidEnergyRecoveryPerSecond = 5f;

    [Header("Role Energy (harder dust = richer)")]
    [Tooltip("Role-based fuel economy (docs/audits/ENERGY_AUDIT.md §7). Every value scales with the role's carveResistance01 (h), " +
             "which players already read from the dust core's grain. Off = flat note fuel (Collectable.amount), no carve cost, no fresh-dust yield.")]
    public bool roleEnergyEnabled = true;
    [Min(0f), Tooltip("Fuel a caught note pays at h = 0 (softest role). Role-less notes fall back to Collectable.amount.")]
    public float noteFuelMin = 5f;
    [Min(0f), Tooltip("Fuel a caught note pays at h = 1 (hardest role). Bass ≈ 13.6, Rhythm ≈ 6.1 with the defaults.")]
    public float noteFuelMax = 16f;
    [Min(0f), Tooltip("Fuel cost of breaking one cell, × carve pressure (see Carve Pressure). Charged once, when the cell breaks — " +
             "not per chip application. Tumble pays ≈0.8 per Bass cell, Zip ≈0.48, Chonky ≈0.10 with the defaults (docs/audits/ENERGY_AUDIT.md §8).")]
    public float carveFuelPerCell = 1.0f;
    [Min(0f), Tooltip("Flat fuel fee for every cell a ship breaks, filler included, on top of the pressure cost above. Makes WHERE you carve a decision: " +
             "a wide plow breaks more cells per path cell and pays more. 0.25 ≈ half Sandwave's tank to plow straight across the maze (playtest 12-12, ENERGY_AUDIT §9).")]
    public float carveFuelBasePerCell = 0.25f;
    [Min(0f), Tooltip("Fuel returned the FIRST time a role cell is carved after the maze grows, at h = 0. Regrown cells and filler yield nothing.")]
    public float freshDustYieldMin = 0.1f;
    [Min(0f), Tooltip("Fresh-dust yield at h = 1.")]
    public float freshDustYieldMax = 0.6f;

    /// <summary>Fuel a caught note of this role pays (flat fallback when off or role-less).</summary>
    public float NoteFuel(MusicalRoleProfile role, float fallback)
    {
        if (!roleEnergyEnabled || role == null || role.role == MusicalRole.None) return fallback;
        return Mathf.Lerp(noteFuelMin, noteFuelMax, Mathf.Clamp01(role.carveResistance01));
    }

    /// <summary>Fuel cost of breaking one cell at this carve pressure (CarvePressure01): flat fee + pressure cost.</summary>
    public float CarveCellFuelCost(float pressure01) =>
        roleEnergyEnabled ? carveFuelBasePerCell + carveFuelPerCell * Mathf.Clamp01(pressure01) : 0f;

    /// <summary>Fuel returned by the first carve of a role cell of hardness h.</summary>
    public float FreshDustYield(float hardness01) =>
        roleEnergyEnabled ? Mathf.Lerp(freshDustYieldMin, freshDustYieldMax, Mathf.Clamp01(hardness01)) : 0f;

    [Header("Fuel Budget (note fuel sized to the motif's work; docs/audits/ENERGY_AUDIT.md §9)")]
    [Tooltip("On: each burst's notes pay what the discovering ship needs to collect them (MotifFuelBudget), × the motif's energyTightness. " +
             "Off: the flat role-scaled NoteFuel above.")]
    public bool fuelBudgetEnabled = true;
    [Range(0.25f, 3f), Tooltip("Income ÷ demand for motifs whose MotifProfile.energyTightness is unset (−1). 1 = notes pay back exactly the estimated cost of collecting them; lower is tighter.")]
    public float defaultEnergyTightness = 1.0f;
    [Min(0f), Tooltip("Seconds of boosting through open space the budget allows per note (chasing, carrying) for a ship whose top speed is Budget Chase Ref Speed. " +
             "Scaled by ref speed ÷ the ship's top speed: slow ships chase longer (playtest 12-13: Swoop at speed 8 boosted ~0.35 s/note, Sandwave at 14 ~0.16 s).")]
    public float budgetCruiseSecondsPerNote = 0.2f;
    [Min(1f), Tooltip("Top speed (arcadeMaxSpeed) at which a ship gets exactly Budget Cruise Seconds Per Note of chase boosting.")]
    public float budgetChaseRefSpeed = 14f;
    [Min(0f), Tooltip("Filler cells a ship carves per note to get around, per (live dust cells ÷ motif notes). The dust : notes ratio lever: more dust per note = more access carving. " +
             "0.25 → 0.08 on 2026-12-13: at 0.25 the access term ran ~3× the carving players really did.")]
    public float budgetAccessCellsPerDustPerNote = 0.08f;
    [Min(0f), Tooltip("Cap on access cells per note.")]
    public float budgetMaxAccessCellsPerNote = 8f;
    [Min(0f), Tooltip("Hull-contact drain per second assumed while carving (Cosmic Potential.prefab energyDrainPerSecond).")]
    public float budgetHullDrainPerSecond = 1f;
    [Min(0f), Tooltip("Floor on one note's budget fuel.")]
    public float budgetMinNoteFuel = 2f;
    [Min(0f), Tooltip("Ceiling on one note's budget fuel.")]
    public float budgetMaxNoteFuel = 25f;
    [Tooltip("Log [ENERGY:BURST] for every burst (per-note budget fuel vs the old flat NoteFuel). Off = verbose logging only.")]
    public bool logFuelBudget = true;

    [Header("Carve Pressure (hardness felt as pushback, then fuel)")]
    [Tooltip("pressure = h × (1 − ship bypass) / plowChipAmount^exponent. One number per (dust hardness, ship) that drives " +
             "pushback, carve fuel and hull-contact drain (docs/audits/ENERGY_AUDIT.md §8). Higher exponent = chip stat matters more.")]
    [Range(0f, 2f)] public float chipPressureExponent = 0.75f;
    [Tooltip("While boosting through dust, target speed = max speed × (1 − this × pressure). Tumble in Bass ≈ 52%, Chonky ≈ 94%. 0 = no pushback.")]
    [Range(0f, 1f)] public float carvePushbackMax = 0.6f;
    [Tooltip("One-time speed loss on first biting into harder dust (pressure rises by more than carveBiteThreshold in a tick): velocity × (1 − this × pressure). 0 = off.")]
    [Range(0f, 1f)] public float carveBiteSpeedLoss = 0.3f;
    [Tooltip("Pressure rise in one tick that counts as a bite.")]
    [Range(0.01f, 1f)] public float carveBiteThreshold = 0.15f;
    [Tooltip("Debug: log an [ENERGY] per-source fuel breakdown once per second while boosting.")]
    public bool logEnergyBreakdown = false;

    /// <summary>How hard this dust is for this ship (0..1). Independent of roleEnergyEnabled.</summary>
    public float CarvePressure01(float hardness01, ShipMusicalProfile ship)
    {
        float bypass = ship != null ? Mathf.Clamp01(ship.carveResistanceBypass01) : 0f;
        int chip = ship != null ? Mathf.Max(1, ship.plowChipAmount) : 1;
        float eff = Mathf.Clamp01(hardness01) * (1f - bypass);
        return Mathf.Clamp01(eff / Mathf.Pow(chip, Mathf.Max(0f, chipPressureExponent)));
    }

    /// <summary>Boost target-speed multiplier at this pressure.</summary>
    public float CarvePushbackSpeedMul(float pressure01) => 1f - Mathf.Clamp01(carvePushbackMax) * Mathf.Clamp01(pressure01);

    [Header("Collision Safety Clearance")]
    [Tooltip("Seconds between keep-clear refreshes while boosting. Throttles the grid query to avoid per-frame overhead.")]
    public float vehicleKeepClearRefreshSeconds = 0.10f;

    [Header("Trail (Decaying Wake)")]
    [Tooltip("How long a recently-visited cell stays protected from regrowth behind the vehicle.")]
    public float trailDecaySeconds = 3f;
    [Tooltip("How many recently-visited cells stay protected at once (oldest is released as new ones are added).")]
    public int trailLength = 6;

    [Header("Spawn Pocket")]
    [Tooltip("Carves a small pocket at spawn so the vehicle is not born intersecting dust colliders.")]
    public bool carveSpawnRestPocket = true;
    [Tooltip("If true, compute pocket radius from vehicle collider bounds and drum grid cell size.")]
    public bool spawnRestPocketAutoRadius = true;
    [Tooltip("Used when Auto Radius is disabled.")]
    public int spawnRestPocketRadiusCells = 1;
    [Tooltip("Fade time (seconds) for the initial pocket carve. (Also drives the look.)")]
    public float spawnRestPocketFadeSeconds = 0.05f;

    /// <summary>
    /// Returns the effective arm-ahead window in steps, respecting the minimum
    /// real-time floor so high-resolution profiles (large stepsPerLoop) remain playable.
    /// </summary>
    public float EffectiveArmAheadSteps(double stepDurSeconds)
    {
        if (manualReleaseArmAheadMinSeconds <= 0f || stepDurSeconds <= 0.0)
            return manualReleaseArmAheadSteps;
        float fromSeconds = (float)(manualReleaseArmAheadMinSeconds / stepDurSeconds);
        return Mathf.Max(manualReleaseArmAheadSteps, fromSeconds);
    }

    [Header("Turbulence (passing through a dormant star)")]
    [Tooltip("Peak sideways buffeting acceleration at full turbulence (world units/s^2).")]
    public float turbulenceLateralAccel = 45f;
    [Tooltip("How fast the buffeting flips side to side (noise cycles per second).")]
    public float turbulenceFrequency = 7f;
    [Range(0f, 1f)]
    [Tooltip("Fraction of steering authority lost at full turbulence.")]
    public float turbulenceAuthorityPenalty01 = 0.5f;
}
