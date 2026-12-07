using System;
using System.Collections.Generic;
using UnityEngine;

// =========================================================================
//  ExtractionCostField  (TRAPPED_NOTES_AUDIT.md, trap difficulty Layer B)
//
//  Whole-grid answer to "what does it cost a ship to reach a note at cell X?",
//  in filler-cell units (a cell of resistance r costs 1 / (1 − r)).
//
//  Ship footprint: an N×N square of cells, N = ceil(ship diameter / cell size)
//  (2 for the default 0.35-radius hull on a ~0.44 cell). A cell is "roomy" when
//  some N×N all-open square covers it — the ship fits there without carving.
//
//  1. Main open area (approved 2026-12-06): the largest connected region of roomy
//     squares, plus any region holding a seed (the Star). Same rule in the editor
//     report and the runtime [TRAP] probe, so predictions and play logs compare.
//     Free = open cells covered by the main area, or touching it (a ship can reach
//     into a one-cell notch it borders). Only covered cells seed step 2, so space
//     beyond a one-cell gap still pays to widen the gap.
//  2. Multi-source Dijkstra from the main-area cells. Entering
//       • a dust cell costs its carve weight (one carve);
//       • an open cell no N×N open square covers (a gap narrower than the ship)
//         costs the cheapest way to widen it: the least dust weight over the N×N
//         squares containing it, divided by N — sliding the footprint one cell only
//         uncovers one new row/column of the square (a 1-wide channel at N = 2 costs
//         one flank cell per step, not two);
//       • a roomy open cell costs 0.
//     Hard cells (Cosmic Blocks, uncarveable dust, the record vault) never pass.
//  3. Kind per cell: Free, Buried (dust), SealedPocket (open, off the main area),
//     Inaccessible (no route at all, or a hard cell).
//
//  N = 1 reduces to the 12-03 audit's cell-level model. Pure: inputs are sampled
//  once through predicates; buffers are reused, nothing allocates once warm.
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
    private int _w, _h, _n;
    private bool[] _hard, _dust, _free, _roomy, _mainCovered;
    private float[] _cellCost, _enterCost, _cost;
    private int[] _depth;

    // N×N squares, indexed by their bottom-left anchor (aw × ah anchors).
    private int _aw, _ah;
    private bool[] _squareOpen;
    private int[] _squareComp;
    private readonly List<int> _compSize = new List<int>();
    private readonly List<bool> _compMain = new List<bool>();
    private int[] _queue;

    // Binary min-heap of (cost, index) with lazy deletion.
    private float[] _heapCost;
    private int[] _heapIdx;
    private int _heapCount;

    public int Width => _w;
    public int Height => _h;
    /// <summary>Ship footprint side, in cells.</summary>
    public int FootprintCells => _n;
    public bool IsBuilt { get; private set; }

    /// <summary>N = ceil(ship diameter / cell size), at least 1.</summary>
    public static int FootprintFromRadius(float shipRadiusWorld, float cellWorld) =>
        Mathf.Max(1, Mathf.CeilToInt(2f * Mathf.Max(0f, shipRadiusWorld) / Mathf.Max(0.01f, cellWorld) - 1e-3f));

    /// <param name="footprintCells">Ship footprint side N (≥ 1).</param>
    /// <param name="seeds">Cells whose open region always counts as main (the Star). May be empty.</param>
    /// <param name="isHard">Never carvable: Cosmic Blocks, uncarveable dust, the record vault.</param>
    /// <param name="isDust">Carvable dust.</param>
    /// <param name="dustCellCost">Carve weight of a dust cell, 1 / (1 − resistance).</param>
    public void Build(int w, int h, int footprintCells, IReadOnlyList<Vector2Int> seeds,
                      Func<Vector2Int, bool> isHard, Func<Vector2Int, bool> isDust,
                      Func<Vector2Int, float> dustCellCost)
    {
        _w = Mathf.Max(0, w); _h = Mathf.Max(0, h);
        _n = Mathf.Clamp(footprintCells, 1, Mathf.Max(1, Mathf.Min(_w, _h)));
        int cells = _w * _h;
        EnsureBuffers(cells);
        IsBuilt = true;
        if (cells == 0) return;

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
            _free[i] = false;
            _roomy[i] = false;
            _mainCovered[i] = false;
        }

        BuildSquares();
        MarkMainArea(seeds);

        // Cost to enter each cell from a neighbour.
        for (int i = 0; i < cells; i++)
        {
            if (_hard[i]) { _enterCost[i] = float.PositiveInfinity; continue; }
            if (_dust[i]) { _enterCost[i] = _cellCost[i]; continue; }
            _enterCost[i] = _roomy[i] ? 0f : WidenCost(i % _w, i / _w);
        }

        // Dijkstra from the cells the ship actually fits in (main-area squares). Notch cells that
        // are Free only by touch are NOT sources: what lies past a one-cell gap still pays to widen it.
        _heapCount = 0;
        for (int i = 0; i < cells; i++)
            if (_mainCovered[i]) { _cost[i] = 0f; _depth[i] = 0; HeapPush(0f, i); }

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
        if (_free[i]) return ExtractionSample.None;
        if (_hard[i] || float.IsPositiveInfinity(_cost[i]))
            return new ExtractionSample(ExtractionKind.Inaccessible, 0, 0f);
        var kind = _dust[i] ? ExtractionKind.Buried : ExtractionKind.SealedPocket;
        return new ExtractionSample(kind, _depth[i], _cost[i]);
    }

    // ---- N×N squares and the main open area ----

    private bool CellOpen(int x, int y) { int i = y * _w + x; return !_hard[i] && !_dust[i]; }

    private void BuildSquares()
    {
        _aw = _w - _n + 1; _ah = _h - _n + 1;
        int squares = Mathf.Max(0, _aw) * Mathf.Max(0, _ah);
        if (_squareOpen == null || _squareOpen.Length < squares)
        {
            _squareOpen = new bool[squares];
            _squareComp = new int[squares];
        }
        if (_queue == null || _queue.Length < Mathf.Max(squares, _w * _h)) _queue = new int[Mathf.Max(squares, _w * _h)];

        for (int ay = 0; ay < _ah; ay++)
        for (int ax = 0; ax < _aw; ax++)
        {
            bool open = true;
            for (int dy = 0; dy < _n && open; dy++)
            for (int dx = 0; dx < _n && open; dx++)
                open = CellOpen(ax + dx, ay + dy);
            int s = ay * _aw + ax;
            _squareOpen[s] = open;
            _squareComp[s] = -1;
            if (!open) continue;
            for (int dy = 0; dy < _n; dy++)
            for (int dx = 0; dx < _n; dx++)
                _roomy[(ay + dy) * _w + ax + dx] = true;
        }

        // Connected regions of open squares (4-adjacent anchors overlap, so the ship can slide).
        _compSize.Clear();
        _compMain.Clear();
        for (int s0 = 0; s0 < _aw * _ah; s0++)
        {
            if (!_squareOpen[s0] || _squareComp[s0] >= 0) continue;
            int comp = _compSize.Count;
            int head = 0, tail = 0, size = 0;
            _queue[tail++] = s0; _squareComp[s0] = comp;
            while (head < tail)
            {
                int s = _queue[head++]; size++;
                int ax = s % _aw, ay = s / _aw;
                for (int k = 0; k < 4; k++)
                {
                    int nx = ax + (k == 0 ? 1 : k == 1 ? -1 : 0);
                    int ny = ay + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= _aw || ny >= _ah) continue;
                    int ns = ny * _aw + nx;
                    if (!_squareOpen[ns] || _squareComp[ns] >= 0) continue;
                    _squareComp[ns] = comp;
                    _queue[tail++] = ns;
                }
            }
            _compSize.Add(size);
            _compMain.Add(false);
        }
    }

    private void MarkMainArea(IReadOnlyList<Vector2Int> seeds)
    {
        int largest = -1;
        for (int c = 0; c < _compSize.Count; c++)
            if (largest < 0 || _compSize[c] > _compSize[largest]) largest = c;
        if (largest >= 0) _compMain[largest] = true;

        // Seed regions: every square covering a seed cell.
        if (seeds != null)
            for (int k = 0; k < seeds.Count; k++)
            {
                var sd = seeds[k];
                for (int dy = 0; dy < _n; dy++)
                for (int dx = 0; dx < _n; dx++)
                {
                    int ax = sd.x - dx, ay = sd.y - dy;
                    if (ax < 0 || ay < 0 || ax >= _aw || ay >= _ah) continue;
                    int s = ay * _aw + ax;
                    if (_squareOpen[s] && _squareComp[s] >= 0) _compMain[_squareComp[s]] = true;
                }
            }

        // Cells covered by a main square are Free…
        for (int s = 0; s < _aw * _ah; s++)
        {
            if (!_squareOpen[s] || !_compMain[_squareComp[s]]) continue;
            int ax = s % _aw, ay = s / _aw;
            for (int dy = 0; dy < _n; dy++)
            for (int dx = 0; dx < _n; dx++)
            {
                int i = (ay + dy) * _w + ax + dx;
                _free[i] = true;
                _mainCovered[i] = true;
            }
        }
        // …and so are open cells touching them (a notch the ship can reach into).
        // Collected first and applied after, so it reaches exactly one cell out (no cascade).
        int cells = _w * _h, added = 0;
        for (int i = 0; i < cells; i++)
        {
            int x = i % _w, y = i / _w;
            if (_free[i] || !CellOpen(x, y)) continue;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0);
                int ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                if (_free[ny * _w + nx]) { _queue[added++] = i; break; }
            }
        }
        for (int k = 0; k < added; k++) _free[_queue[k]] = true;
    }

    // Least dust weight among the N×N squares containing (x, y), per step (÷ N: consecutive
    // squares share N − 1 of their columns). Squares with a hard cell or off the grid don't count.
    // +inf when no square can ever be opened.
    private float WidenCost(int x, int y)
    {
        float best = float.PositiveInfinity;
        for (int ay = y - _n + 1; ay <= y; ay++)
        for (int ax = x - _n + 1; ax <= x; ax++)
        {
            if (ax < 0 || ay < 0 || ax + _n > _w || ay + _n > _h) continue;
            float sum = 0f;
            bool ok = true;
            for (int dy = 0; dy < _n && ok; dy++)
            for (int dx = 0; dx < _n && ok; dx++)
            {
                int i = (ay + dy) * _w + ax + dx;
                if (_hard[i]) ok = false;
                else if (_dust[i]) sum += _cellCost[i];
            }
            if (ok && sum < best) best = sum;
        }
        return float.IsPositiveInfinity(best) ? best : best / _n;
    }

    private void EnsureBuffers(int cells)
    {
        if (_hard != null && _hard.Length == cells) return;
        _hard = new bool[cells]; _dust = new bool[cells]; _free = new bool[cells]; _roomy = new bool[cells];
        _mainCovered = new bool[cells];
        _cellCost = new float[cells]; _enterCost = new float[cells]; _cost = new float[cells];
        _depth = new int[cells];
        _heapCost = new float[Mathf.Max(16, cells * 2)];
        _heapIdx = new int[Mathf.Max(16, cells * 2)];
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
