using System.Collections.Generic;
using UnityEngine;

// ── Trapped-note probe (docs/audits/TRAPPED_NOTES_AUDIT.md) ──────────────────────────────
// Read-only measurements of how buried a cell is, used by the note spawner's [TRAP]
// telemetry and its trap-share nudge. Never changes dust state.
//
// Since 2026-12-06 the measurement is a whole-grid ExtractionCostField (built at most once a
// frame, shared by every caller): it counts notes in sealed open pockets as trapped, sizes the
// ship as an N×N footprint from the widest hull, and reports the true cheapest weighted route.
// "Main open area" = the largest open region plus the Star's — the same rule the editor trap
// difficulty report uses. The old single-cell probe remains as a fallback (empty grid only).
public partial class CosmicDustGenerator
{
    private readonly ExtractionCostField _extractionField = new ExtractionCostField();
    private readonly List<Vector2Int> _extractionSeeds = new List<Vector2Int>(8);
    private int _extractionFieldFrame = -1;
    private static readonly Unity.Profiling.ProfilerMarker s_fieldBuildMarker = new("Trap.FieldBuild");

    /// <summary>True for the grid's left/right columns and top row: the porous border wall.</summary>
    public bool IsBorderCell(Vector2Int cell)
    {
        int w = _gridState.Width, h = _gridState.Height;
        if (w <= 0 || h <= 0) return false;
        return cell.x == 0 || cell.x == w - 1 || cell.y == h - 1;
    }

    /// <summary>Solid dust cells on the grid right now (MotifFuelBudget's dust : notes ratio).</summary>
    public int CountSolidCells()
    {
        int w = _gridState.Width, h = _gridState.Height, n = 0;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (HasDustAt(new Vector2Int(x, y))) n++;
        return n;
    }

    /// <summary>Notes one round of discovery puts on the field: Σ over voices of their average notes per bin (0 before the maze).</summary>
    public float PossibleNotesPerRound()
    {
        if (_densitySnapshot == null) return 0f;
        float sum = 0f;
        foreach (var kv in _densitySnapshot.AvgNoteCountByVoice) sum += kv.Value;
        return sum;
    }

    /// <summary>Territory role of a dust cell (None for generic filler / unpainted).</summary>
    public MusicalRole GetCellTerritoryRole(Vector2Int cell) => GetTerritoryRole(cell);

    /// <summary>Forces the next <see cref="TryMeasureExtraction"/> to rebuild (blocks or dust changed mid-frame).</summary>
    public void InvalidateExtractionField()
    {
        _extractionFieldFrame = -1;
        _extractionField.Invalidate();
    }

    /// <summary>Ship footprint (N×N cells) the extraction field was last built with; -1 if not built.</summary>
    public int ExtractionFootprintCells => _extractionField.IsBuilt ? _extractionField.FootprintCells : -1;

    /// <summary>
    /// What it costs a ship to reach <paramref name="cell"/>: Free (main open area), Buried
    /// (in dust), SealedPocket (open, but cut off from the main area, gaps narrower than the
    /// widest ship included), or Inaccessible. Cost is the cheapest weighted carve route in
    /// filler-cell units. Returns false when there is no grid to measure.
    /// </summary>
    public bool TryMeasureExtraction(Vector2Int cell, out ExtractionSample sample)
    {
        sample = ExtractionSample.None;
        if (!EnsureExtractionField()) return false;
        sample = _extractionField.Sample(cell);
        return true;
    }

    /// <summary>
    /// What a note landing at <paramref name="cell"/> settles into once its arrival tunnel
    /// regrows: the landing cell stays open, so the ship only has to touch it
    /// (<see cref="ExtractionCostField.SampleSettled"/>). This is what guided placement scores
    /// and what [TRAP] predicts. False when there is no grid to measure.
    /// </summary>
    public bool TryMeasureSettled(Vector2Int cell, out ExtractionSample sample)
    {
        sample = ExtractionSample.None;
        if (!EnsureExtractionField()) return false;
        sample = _extractionField.SampleSettled(cell);
        return true;
    }

    /// <summary>
    /// <see cref="TryMeasureSettled"/>, except that a note which will be sealed in its landing
    /// cell's dust (<paramref name="sealIfDust"/>, an intentional trap) is measured as buried there.
    /// </summary>
    public bool TryMeasureLanding(Vector2Int cell, bool sealIfDust, out ExtractionSample sample)
    {
        sample = ExtractionSample.None;
        if (!EnsureExtractionField()) return false;
        sample = _extractionField.SampleLanding(cell, sealIfDust);
        return true;
    }

    private bool EnsureExtractionField()
    {
        if (_extractionFieldFrame == Time.frameCount && _extractionField.IsBuilt) return true;
        int w = _gridState.Width, h = _gridState.Height;
        if (w <= 0 || h <= 0 || drums == null) return false;

        // Main open area = largest open region + the Star's (not the ships': the editor report
        // has no ships, and the two must agree).
        _extractionSeeds.Clear();
        foreach (var star in PhaseStar.Live)
        {
            if (star == null || !star.isActiveAndEnabled || star.IsParkedOffScreen) continue;
            var sc = drums.WorldToGridPosition(star.transform.position);
            if (IsInBounds(sc)) _extractionSeeds.Add(sc);
        }

        using (s_fieldBuildMarker.Auto())
            _extractionField.Build(w, h, ComputeShipFootprintCells(), _extractionSeeds,
                gp => IsBlockAt(gp) || HardWallForShips(gp) || IsSealedVaultShell(gp),
                HasDustAt,
                CellCarveCost);
        _extractionFieldFrame = Time.frameCount;
        return true;
    }

    /// <summary>
    /// Legacy entry point for [TRAP]: true when the cell is trapped (Buried or SealedPocket).
    /// <paramref name="depthCells"/> counts carves on the cheapest route (capped at
    /// <paramref name="maxDepth"/> for display); <paramref name="carveCost"/> is that route's
    /// weighted cost (filler = 1, Bass ≈ 4.5). False when the field can't be built (no grid yet).
    /// </summary>
    public bool TryMeasureTrap(Vector2Int cell, int maxDepth, out int depthCells, out float carveCost)
    {
        if (TryMeasureExtraction(cell, out var s))
        {
            depthCells = s.IsTrapped ? Mathf.Min(s.depthCells, Mathf.Max(1, maxDepth)) : 0;
            carveCost = s.IsTrapped ? s.cost : 0f;
            return s.IsTrapped;
        }
        depthCells = 0;
        carveCost = 0f;
        return false;
    }

    // Ship footprint side N = ceil(widest hull diameter / cell size); default hull 0.35 radius.
    public int ComputeShipFootprintCells()
    {
        float cellWorld = drums != null ? Mathf.Max(0.01f, drums.GetCellWorldSize()) : 1f;
        float widest = 0f;
        var vehicles = GameRefs.Vehicles;
        if (vehicles != null)
            foreach (var v in vehicles)
                if (v != null && v.isActiveAndEnabled)
                    widest = Mathf.Max(widest, v.GetColliderBoundingRadiusWorld());
        if (widest <= 0f) widest = 0.35f;
        return ExtractionCostField.FootprintFromRadius(widest, cellWorld);
    }

    private float CellCarveCost(Vector2Int cell) =>
        1f / Mathf.Max(0.05f, 1f - Mathf.Clamp01(GetLiveCarveResistance01(cell)));
}
