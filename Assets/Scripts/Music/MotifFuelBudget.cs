using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-burst note fuel sized to the work of collecting the burst (docs/audits/ENERGY_AUDIT.md §9,
/// playtest 12-12: "energy is overpowered"). Pure math, shared by the runtime spawner and the
/// editor MotifEnergyReport so the two can't drift.
///
/// For the ship that discovered the burst, each note's demand is
///   cruise  = budgetCruiseSecondsPerNote × (budgetChaseRefSpeed ÷ arcadeMaxSpeed) × burnRate × spool  (chasing)
///   access  = min(cap, k × liveDust ÷ possibleNotes) × fuel/path cell (the dust : notes ratio)
///   trap    = the note's extraction route (depth cells at its mean hardness) × fuel/path cell for
///             THIS ship (bypass and chip make Chonky cheap in Bass, Tumble dear)
/// fuel/path cell = boost time + carve fee × plow width (VehicleConfig.carveFuelBasePerCell).
/// and each note pays  clamp(mean demand × tightness, min, max).
/// Tightness is income ÷ demand (MotifProfile.energyTightness; 1 = break even).
///
/// The cell-carve model mirrors the report's (SecondsPerCell / SpoolFactor / FuelPerSecond):
/// boost seconds to break and pass a cell × fuel per boost second, plus the role-energy cost
/// charged when the cell breaks.
/// </summary>
public static class MotifFuelBudget
{
    // Report assumptions (MotifEnergyReport.Params), kept identical.
    public const float FixedDt = 0.02f;
    public const float SweepEfficiency01 = 0.5f;
    public const float MeanBoostHoldSeconds = 1.5f;
    public const float HullContactCells = 1f;

    /// <summary>The motif-wide inputs, read live when a burst is placed.</summary>
    public struct Context
    {
        public int liveDustCells;     // Solid cells on the grid right now
        public float possibleNotes;   // notes one round of discovery puts on the field (Σ voices' avg notes per bin)
        public float tightness;       // income ÷ demand
        public float cellWorld;       // grid cell size in world units
    }

    // Boost seconds to carve one cell of hardness h (see MotifEnergyReport.SecondsPerCell).
    public static float SecondsPerCell(ShipMusicalProfile s, VehicleConfig cfg, float hardness01, float cellWorld)
    {
        if (s == null) return 0f;
        float eff = Mathf.Clamp01(hardness01 * (1f - s.carveResistanceBypass01));
        float perTick = Mathf.Max(1, s.plowChipAmount) * (1f - eff);
        if (perTick <= 0f) return 10f; // effectively uncarveable: a big but finite cost
        float ticks = Mathf.Ceil(1f / perTick - 1e-4f);
        int depthCells = Mathf.Max(0, s.plowDepthCells) + 1;
        float pushMul = cfg != null ? cfg.CarvePushbackSpeedMul(cfg.CarvePressure01(hardness01, s)) : 1f;
        float speed = Mathf.Max(0.5f, s.arcadeMaxSpeed * pushMul * (1f - s.carveVelocityDrainPerCell * hardness01));
        float travel = Mathf.Max(0.01f, cellWorld) / speed;
        float carveTime = ticks * FixedDt / depthCells;
        float width = Mathf.Max(1f, (2 * Mathf.Max(0, s.plowHalfWidthCells) + 1) * SweepEfficiency01);
        return Mathf.Max(travel, carveTime) / width;
    }

    // Mean share of burnRate paid over one boost hold (25% → 100% over spool-up).
    public static float SpoolFactor(ShipMusicalProfile s)
    {
        if (s == null) return 1f;
        float spool = s.boostSpoolUpSeconds, hold = MeanBoostHoldSeconds;
        if (spool <= 0f) return 1f;
        if (hold <= spool) return 0.25f + 0.75f * hold / (2f * spool);
        return (spool * 0.625f + (hold - spool)) / hold;
    }

    // Fuel per boost second while carving dust of hardness h: burn + hull-contact drain.
    public static float FuelPerSecond(ShipMusicalProfile s, float hardness01, float drainPerSec)
    {
        if (s == null) return 0f;
        float hull = HullContactCells * drainPerSec * Mathf.Lerp(1f, 5f, Mathf.Clamp01(hardness01));
        return s.burnRate * SpoolFactor(s) + hull;
    }

    /// <summary>Fuel this ship spends breaking and passing one cell of hardness h (one cell of carve fee).</summary>
    public static float FuelPerCell(ShipMusicalProfile s, VehicleConfig cfg, float hardness01, float cellWorld)
    {
        if (s == null || cfg == null) return 0f;
        float sec = SecondsPerCell(s, cfg, hardness01, cellWorld);
        float carve = cfg.CarveCellFuelCost(cfg.CarvePressure01(hardness01, s));
        return sec * FuelPerSecond(s, hardness01, cfg.budgetHullDrainPerSecond) + carve;
    }

    /// <summary>Cells the plow breaks per cell of path: its full width (2·halfWidth + 1).</summary>
    public static int BrokenCellsPerPathCell(ShipMusicalProfile s) =>
        s != null ? 2 * Mathf.Max(0, s.plowHalfWidthCells) + 1 : 1;

    /// <summary>
    /// Fuel per cell of PATH through dust of hardness h: boost time for the path cell, plus the
    /// carve fee for every cell the plow's width breaks along it (a wide plow reshapes, and pays
    /// for, more of the maze).
    /// </summary>
    public static float FuelPerPathCell(ShipMusicalProfile s, VehicleConfig cfg, float hardness01, float cellWorld)
    {
        if (s == null || cfg == null) return 0f;
        float sec = SecondsPerCell(s, cfg, hardness01, cellWorld);
        float carve = cfg.CarveCellFuelCost(cfg.CarvePressure01(hardness01, s));
        return sec * FuelPerSecond(s, hardness01, cfg.budgetHullDrainPerSecond) + carve * BrokenCellsPerPathCell(s);
    }

    /// <summary>Chase boost seconds per note: slower ships boost longer to catch the same notes.</summary>
    public static float CruiseSecondsPerNote(ShipMusicalProfile s, VehicleConfig cfg)
    {
        if (s == null || cfg == null) return 0f;
        float speed = Mathf.Max(1f, s.arcadeMaxSpeed);
        return cfg.budgetCruiseSecondsPerNote * Mathf.Max(1f, cfg.budgetChaseRefSpeed) / speed;
    }

    /// <summary>Access cells per note from the dust : notes ratio.</summary>
    public static float AccessCellsPerNote(VehicleConfig cfg, in Context ctx)
    {
        if (cfg == null) return 0f;
        float dustPerNote = ctx.liveDustCells / Mathf.Max(1f, ctx.possibleNotes);
        return Mathf.Min(cfg.budgetMaxAccessCellsPerNote, cfg.budgetAccessCellsPerDustPerNote * dustPerNote);
    }

    /// <summary>
    /// Fuel this ship needs to collect one note whose extraction route is <paramref name="trapDepthCells"/>
    /// cells costing <paramref name="trapCostFiller"/> filler units (ExtractionSample: cost = Σ 1/(1−h)).
    /// </summary>
    public static float NoteDemand(ShipMusicalProfile s, VehicleConfig cfg, in Context ctx, int trapDepthCells, float trapCostFiller)
    {
        if (s == null || cfg == null) return 0f;
        float cruise = CruiseSecondsPerNote(s, cfg) * s.burnRate * SpoolFactor(s);
        float access = AccessCellsPerNote(cfg, ctx) * FuelPerPathCell(s, cfg, 0f, ctx.cellWorld);
        float trap = 0f;
        if (trapDepthCells > 0 && trapCostFiller > 0f)
        {
            // Mean hardness along the route: cost/depth = 1/(1−h).
            float h = Mathf.Clamp01(1f - trapDepthCells / Mathf.Max(trapDepthCells, trapCostFiller));
            trap = trapDepthCells * FuelPerPathCell(s, cfg, h, ctx.cellWorld);
        }
        return cruise + access + trap;
    }

    /// <summary>Per-note fuel for a burst: mean demand × tightness, clamped.</summary>
    public static float BurstNoteFuel(ShipMusicalProfile s, VehicleConfig cfg, in Context ctx,
                                      IReadOnlyList<int> trapDepths, IReadOnlyList<float> trapCosts, out float meanDemand)
    {
        meanDemand = 0f;
        if (s == null || cfg == null) return 0f;
        int n = trapCosts != null ? trapCosts.Count : 0;
        if (n == 0)
        {
            meanDemand = NoteDemand(s, cfg, ctx, 0, 0f);
        }
        else
        {
            float sum = 0f;
            for (int i = 0; i < n; i++)
                sum += NoteDemand(s, cfg, ctx, trapDepths != null && i < trapDepths.Count ? trapDepths[i] : 0, trapCosts[i]);
            meanDemand = sum / n;
        }
        return Mathf.Clamp(meanDemand * Mathf.Max(0f, ctx.tightness), cfg.budgetMinNoteFuel, Mathf.Max(cfg.budgetMinNoteFuel, cfg.budgetMaxNoteFuel));
    }
}
