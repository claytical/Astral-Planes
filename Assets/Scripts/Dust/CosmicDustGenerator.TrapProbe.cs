using System.Collections.Generic;
using UnityEngine;

// ── Trapped-note probe (TRAPPED_NOTES_AUDIT.md) ──────────────────────────────
// Read-only measurements of how buried a cell is, used by the note spawner's [TRAP]
// telemetry and its trap-share nudge. Never changes dust state.
public partial class CosmicDustGenerator
{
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

    /// <summary>
    /// Measures how buried <paramref name="cell"/> is: the cheapest carve route (4-neighbour,
    /// through dust only, never through Cosmic Blocks) from the cell to the nearest open in-bounds
    /// cell. <paramref name="depthCells"/> counts the dust cells on that route (including the cell
    /// itself); <paramref name="carveCost"/> sums 1/(1 − resistance) over them, so filler = 1,
    /// Bass ≈ 4.5. Returns false (depth 0) when the cell isn't dust.
    /// </summary>
    public bool TryMeasureTrap(Vector2Int cell, int maxDepth, out int depthCells, out float carveCost)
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

        // Nothing open within maxDepth: report the cap.
        depthCells = maxDepth;
        carveCost = maxDepth * CellCarveCost(cell);
        return true;
    }

    private float CellCarveCost(Vector2Int cell) =>
        1f / Mathf.Max(0.05f, 1f - Mathf.Clamp01(GetLiveCarveResistance01(cell)));
}
