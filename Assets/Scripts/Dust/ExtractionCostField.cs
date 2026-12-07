using System;
using System.Collections.Generic;
using UnityEngine;

// =========================================================================
//  ExtractionCostField  (TRAPPED_NOTES_AUDIT.md §8, trap difficulty Layer B)
//
//  Whole-grid answer to "what does it cost a ship to reach a note at cell X?",
//  in filler-cell units (a cell of resistance r costs 1 / (1 − r)).
//
//  1. Main open region: open cells a ship of the given clearance can touch
//     from the seeds (ship cells, Star cells) without carving. Uses
//     DustReachability with dust treated as a wall, so a 1-cell gap a ship
//     can't fit through does not connect a pocket to the main region.
//  2. Multi-source Dijkstra from that region. Entering
//       • a dust cell costs its carve weight (one carve);
//       • an open cell the ship can't stand in (its clearance disk holds dust)
//         costs the cheapest dust cell in that disk (widening the gap; one carve);
//       • a roomy open cell costs 0.
//     Hard cells (Cosmic Blocks, uncarveable dust, the record vault) never pass.
//  3. Kind per cell: Free (main region), Buried (dust), SealedPocket (open but
//     off the main region), Inaccessible (no route at all, or a hard cell).
//
//  Pure: all inputs are sampled once through predicates, so the editor's trap
//  difficulty report can run it on generated fields. ~40×18 grid → one build is
//  a flood plus a small heap Dijkstra; buffers are reused, nothing allocates once warm.
// =========================================================================
public enum ExtractionKind : byte { Free = 0, Buried = 1, SealedPocket = 2, Inaccessible = 3 }

public readonly struct ExtractionSample
{
    public readonly ExtractionKind kind;
    /// <summary>Carves on the cheapest route: dust cells plus gap-widening carves (0 when Free).</summary>
    public readonly int depthCells;
    /// <summary>Weighted carve cost of the cheapest route, filler-cell units (0 when Free).</summary>
    public readonly float cost;

    public ExtractionSample(ExtractionKind kind, int depthCells, float cost)
    {
        this.kind = kind; this.depthCells = depthCells; this.cost = cost;
    }

    /// <summary>Buried or in a sealed pocket: the ship must carve to reach it.</summary>
    public bool IsTrapped => kind == ExtractionKind.Buried || kind == ExtractionKind.SealedPocket;

    public static readonly ExtractionSample None = new ExtractionSample(ExtractionKind.Free, 0, 0f);
}

public sealed class ExtractionCostField
{
    private int _w, _h, _rc;
    private bool[] _hard, _dust, _free;
    private float[] _cellCost, _enterCost, _cost;
    private int[] _depth;
    private readonly DustReachability _touch = new DustReachability();
    private readonly List<Vector2Int> _disk = new List<Vector2Int>();
    private int _diskRc = -1;

    // Binary min-heap of (cost, index) with lazy deletion.
    private float[] _heapCost;
    private int[] _heapIdx;
    private int _heapCount;

    public int Width => _w;
    public int Height => _h;
    public int ClearanceCells => _rc;
    public bool IsBuilt { get; private set; }

    /// <param name="seeds">Cells ships start from (ship cells, Star cells). Seeds always count.</param>
    /// <param name="isHard">Never carvable: Cosmic Blocks, uncarveable dust, the record vault.</param>
    /// <param name="isDust">Carvable dust.</param>
    /// <param name="dustCellCost">Carve weight of a dust cell, 1 / (1 − resistance).</param>
    public void Build(int w, int h, int clearanceCells, IReadOnlyList<Vector2Int> seeds,
                      Func<Vector2Int, bool> isHard, Func<Vector2Int, bool> isDust,
                      Func<Vector2Int, float> dustCellCost)
    {
        _w = Mathf.Max(0, w); _h = Mathf.Max(0, h);
        _rc = Mathf.Max(0, clearanceCells);
        int n = _w * _h;
        EnsureBuffers(n);
        BuildDisk(_rc);
        IsBuilt = true;
        if (n == 0) return;

        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            var p = new Vector2Int(x, y);
            int i = y * _w + x;
            _hard[i] = isHard != null && isHard(p);
            _dust[i] = !_hard[i] && isDust != null && isDust(p);
            _cellCost[i] = _dust[i] && dustCellCost != null ? Mathf.Max(1f, dustCellCost(p)) : 1f;
            _cost[i] = float.PositiveInfinity;
            _depth[i] = 0;
        }

        // 1. Main open region (no carving): dust is a wall here.
        _touch.Run(_w, _h, _rc, seeds, p => { int i = p.y * _w + p.x; return _hard[i] || _dust[i]; });

        // Cost to enter each cell from a neighbour.
        for (int i = 0; i < n; i++)
        {
            var p = new Vector2Int(i % _w, i / _w);
            _free[i] = !_hard[i] && !_dust[i] && _touch.IsReachableNear(p);
            if (_hard[i]) { _enterCost[i] = float.PositiveInfinity; continue; }
            if (_dust[i]) { _enterCost[i] = _cellCost[i]; continue; }
            _enterCost[i] = NarrowWidenCost(p); // 0 when roomy
        }

        // 2. Dijkstra from the main region.
        _heapCount = 0;
        for (int i = 0; i < n; i++)
            if (_free[i]) { _cost[i] = 0f; _depth[i] = 0; HeapPush(0f, i); }

        while (_heapCount > 0)
        {
            HeapPop(out float c, out int cur);
            if (c > _cost[cur]) continue;
            int cx = cur % _w, cy = cur / _w;
            for (int k = 0; k < 4; k++)
            {
                int nx = cx + (k == 0 ? 1 : k == 1 ? -1 : 0);
                int ny = cy + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                int ni = ny * _w + nx;
                float step = _enterCost[ni];
                if (float.IsPositiveInfinity(step)) continue;
                float nc = c + step;
                if (nc >= _cost[ni]) continue;
                _cost[ni] = nc;
                _depth[ni] = _depth[cur] + (step > 0f ? 1 : 0);
                HeapPush(nc, ni);
            }
        }
    }

    public void Invalidate() => IsBuilt = false;

    public ExtractionSample Sample(Vector2Int cell)
    {
        if (!IsBuilt || cell.x < 0 || cell.y < 0 || cell.x >= _w || cell.y >= _h)
            return ExtractionSample.None;
        int i = cell.y * _w + cell.x;
        if (_hard[i] || float.IsPositiveInfinity(_cost[i]))
            return new ExtractionSample(ExtractionKind.Inaccessible, 0, 0f);
        if (_free[i]) return ExtractionSample.None;
        var kind = _dust[i] ? ExtractionKind.Buried : ExtractionKind.SealedPocket;
        return new ExtractionSample(kind, _depth[i], _cost[i]);
    }

    // An open cell whose clearance disk holds dust or hard cells: a ship has to widen the gap
    // to stand there, which costs the cheapest dust cell in the disk. Only hard cells → never.
    private float NarrowWidenCost(Vector2Int p)
    {
        bool narrow = false;
        float cheapest = float.PositiveInfinity;
        for (int d = 0; d < _disk.Count; d++)
        {
            var q = p + _disk[d];
            if (q.x < 0 || q.y < 0 || q.x >= _w || q.y >= _h) continue; // play-area edge isn't a wall
            int qi = q.y * _w + q.x;
            if (_dust[qi]) { narrow = true; cheapest = Mathf.Min(cheapest, _cellCost[qi]); }
            else if (_hard[qi]) narrow = true;
        }
        return narrow ? cheapest : 0f;
    }

    private void EnsureBuffers(int n)
    {
        if (_hard != null && _hard.Length == n) return;
        _hard = new bool[n]; _dust = new bool[n]; _free = new bool[n];
        _cellCost = new float[n]; _enterCost = new float[n]; _cost = new float[n];
        _depth = new int[n];
        _heapCost = new float[Mathf.Max(16, n * 2)];
        _heapIdx = new int[Mathf.Max(16, n * 2)];
    }

    private void BuildDisk(int rc)
    {
        if (rc == _diskRc) return;
        _diskRc = rc;
        _disk.Clear();
        for (int dy = -rc; dy <= rc; dy++)
        for (int dx = -rc; dx <= rc; dx++)
            if (dx * dx + dy * dy <= rc * rc) _disk.Add(new Vector2Int(dx, dy));
    }

    private void HeapPush(float c, int idx)
    {
        if (_heapCount == _heapCost.Length)
        {
            Array.Resize(ref _heapCost, _heapCount * 2);
            Array.Resize(ref _heapIdx, _heapCount * 2);
        }
        int i = _heapCount++;
        while (i > 0)
        {
            int parent = (i - 1) >> 1;
            if (_heapCost[parent] <= c) break;
            _heapCost[i] = _heapCost[parent]; _heapIdx[i] = _heapIdx[parent];
            i = parent;
        }
        _heapCost[i] = c; _heapIdx[i] = idx;
    }

    private void HeapPop(out float c, out int idx)
    {
        c = _heapCost[0]; idx = _heapIdx[0];
        int last = --_heapCount;
        if (last == 0) return;
        float lc = _heapCost[last]; int li = _heapIdx[last];
        int i = 0;
        while (true)
        {
            int l = 2 * i + 1;
            if (l >= last) break;
            int r = l + 1;
            int m = (r < last && _heapCost[r] < _heapCost[l]) ? r : l;
            if (_heapCost[m] >= lc) break;
            _heapCost[i] = _heapCost[m]; _heapIdx[i] = _heapIdx[m];
            i = m;
        }
        _heapCost[i] = lc; _heapIdx[i] = li;
    }
}
