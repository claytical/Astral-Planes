using System.Collections.Generic;
using UnityEngine;

// ── Trapped-note probe (TRAPPED_NOTES_AUDIT.md) ──────────────────────────────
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

    private readonly struct TrapProbeNode
    {
        public readonly Vector2Int cell;
        public readonly float cost;
        public readonly int depth;
        public TrapProbeNode(Vector2Int cell, float cost, int depth) { this.cell = cell; this.cost = cost; this.depth = depth; }
    }

    private readonly List<TrapProbeNode> _trapProbeOpen = new();
    private readonly Dictionary<Vector2Int, float> _trapProbeBest = new();

    private static readonly Vector2Int[] kTrapProbeDirs =
        { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    /// <summary>True for the grid's left/right columns and top row: the porous border wall.</summary>
    public bool IsBorderCell(Vector2Int cell)
    {
        int w = _gridState.Width, h = _gridState.Height;
        if (w <= 0 || h <= 0) return false;
        return cell.x == 0 || cell.x == w - 1 || cell.y == h - 1;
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
    /// weighted cost (filler = 1, Bass ≈ 4.5). Falls back to the old dust-only probe when the
    /// field can't be built (no grid yet).
    /// </summary>
    public bool TryMeasureTrap(Vector2Int cell, int maxDepth, out int depthCells, out float carveCost)
    {
        if (TryMeasureExtraction(cell, out var s))
        {
            depthCells = s.IsTrapped ? Mathf.Min(s.depthCells, Mathf.Max(1, maxDepth)) : 0;
            carveCost = s.IsTrapped ? s.cost : 0f;
            return s.IsTrapped;
        }
        return TryMeasureTrapLocal(cell, maxDepth, out depthCells, out carveCost);
    }

    // Pre-2026-12-06 probe: cheapest 4-neighbour carve route from a dust cell to the first open
    // in-bounds cell. Misses sealed pockets and ignores ship width; fallback only.
    private bool TryMeasureTrapLocal(Vector2Int cell, int maxDepth, out int depthCells, out float carveCost)
    {
        depthCells = 0;
        carveCost = 0f;
        if (!HasDustAt(cell) || IsBlockAt(cell)) return false;

        _trapProbeOpen.Clear();
        _trapProbeBest.Clear();
        _trapProbeOpen.Add(new TrapProbeNode(cell, CellCarveCost(cell), 1));
        _trapProbeBest[cell] = CellCarveCost(cell);
        maxDepth = Mathf.Max(1, maxDepth);

        while (_trapProbeOpen.Count > 0)
        {
            // Small search (bounded by maxDepth) — a linear min-pick is fine.
            int bi = 0;
            for (int i = 1; i < _trapProbeOpen.Count; i++)
                if (_trapProbeOpen[i].cost < _trapProbeOpen[bi].cost) bi = i;
            var cur = _trapProbeOpen[bi];
            _trapProbeOpen.RemoveAt(bi);
            if (_trapProbeBest.TryGetValue(cur.cell, out float best) && cur.cost > best) continue;

            for (int d = 0; d < kTrapProbeDirs.Length; d++)
            {
                var nb = cur.cell + kTrapProbeDirs[d];
                if (!IsCellInBounds(nb) || IsBlockAt(nb)) continue;
                if (!HasDustAt(nb))
                {
                    depthCells = cur.depth;
                    carveCost = cur.cost;
                    return true;
                }
                if (cur.depth >= maxDepth) continue;
                float nc = cur.cost + CellCarveCost(nb);
                if (_trapProbeBest.TryGetValue(nb, out float prev) && prev <= nc) continue;
                _trapProbeBest[nb] = nc;
                _trapProbeOpen.Add(new TrapProbeNode(nb, nc, cur.depth + 1));
            }
        }

        // Nothing open within maxDepth: report the cap (approximate; fallback path only).
        depthCells = maxDepth;
        carveCost = maxDepth * CellCarveCost(cell);
        return true;
    }

    // Ship footprint side N = ceil(widest hull diameter / cell size); default hull 0.35 radius.
    private int ComputeShipFootprintCells()
    {
        float cellWorld = drums != null ? Mathf.Max(0.01f, drums.GetCellWorldSize()) : 1f;
        float widest = 0f;
        var vehicles = GameFlowManager.Instance != null ? GameFlowManager.Instance.GetVehicles() : null;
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
