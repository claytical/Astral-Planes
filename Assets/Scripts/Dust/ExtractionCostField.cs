using System;
using System.Collections.Generic;
using UnityEngine;

// =========================================================================
//  ExtractionCostField  (docs/audits/TRAPPED_NOTES_AUDIT.md, trap difficulty Layer B)
//
//  Whole-grid answer to "what does it cost a ship to reach a note at cell X?",
//  in filler-cell units (a cell of resistance r costs 1 / (1 − r)).
//
//  Ship footprint: an N×N square of cells, N = ceil(ship diameter / cell size)
//  (2 for the default 0.35-radius hull on a ~0.44 cell). The ship fits wherever an
//  N×N square is all open.
//
//  1. Main open area (approved 2026-12-06): the largest connected region of open
//     N×N squares (adjacent squares overlap, so the ship can slide between them),
//     plus any region holding a seed (the Star). Same rule in the editor
//     report and the runtime [TRAP] probe, so predictions and play logs compare.
//     Free = open cells covered by the main area, or touching it (a ship can reach
//     into a one-cell notch it borders).
//  2. Multi-source Dijkstra over ship POSITIONS (N×N squares) from the main-area
//     squares. Sliding one cell uncovers one new row/column of N cells and costs
//     their dust weight (one carve per dust cell; a hard cell blocks the move).
//     A cell costs the cheapest position covering it. Hard cells (Cosmic Blocks,
//     uncarveable dust, the record vault) never pass.
//  3. Kind per cell: Free, Buried (dust), SealedPocket (open, off the main area),
//     Inaccessible (no route at all, or a hard cell).
//
//  4. SampleSettled (2026-12-07): what a landed note actually sits in. Its landing cell
//     is held open, so the ship only has to touch it: cost of the cheapest position
//     covering a neighbour. Placement, the [TRAP] prediction and the report use this;
//     Sample (the cell as dust) stays for the raw launch-time picture.
//  5. SampleLanding (2026-12-07): intentional traps (guided / share "want") are SEALED —
//     the flight keeps the landing cell's dust and the note sits inside it — so a sealed
//     note in dust costs the full Sample; everything else is SampleSettled.
//
//  N = 1 reduces to the 12-03 audit's cell-level model. Pure: inputs are sampled
//  once through predicates; buffers are reused, nothing allocates once warm.
// =========================================================================
public enum ExtractionKind : byte { Free = 0, Buried = 1, SealedPocket = 2, Inaccessible = 3 }

public readonly struct ExtractionSample
{
    public readonly ExtractionKind kind;
    /// <summary>Dust cells carved on the cheapest route, including widening gaps narrower than the ship (0 when Free).</summary>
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
    private bool[] _hard, _dust, _free;
    private float[] _cellCost, _cost;
    private int[] _depth;

    // N×N squares, indexed by their bottom-left anchor (aw × ah anchors).
    private int _aw, _ah;
    private bool[] _squareOpen;
    private int[] _squareComp;
    private float[] _sqCost;
    private int[] _sqDepth;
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
        }

        BuildSquares();
        MarkMainArea(seeds);

        // Dijkstra over ship POSITIONS (N×N squares), not cells: a cell-level search lets two
        // open cells of different regions touch across a diagonal pinch the hull can't pass.
        // Sliding the square one cell uncovers one new row/column of N cells; the move costs
        // their dust weight (hard cell → impossible). Main-area squares start at 0.
        int squares = _aw * _ah;
        for (int s = 0; s < squares; s++) { _sqCost[s] = float.PositiveInfinity; _sqDepth[s] = 0; }
        _heapCount = 0;
        for (int s = 0; s < squares; s++)
            if (_squareOpen[s] && _compMain[_squareComp[s]]) { _sqCost[s] = 0f; HeapPush(0f, s); }

        while (_heapCount > 0)
        {
            HeapPop(out float c, out int cur);
            if (c > _sqCost[cur]) continue;
            int ax = cur % _aw, ay = cur / _aw;
            for (int k = 0; k < 4; k++)
            {
                int dx = k == 0 ? 1 : k == 1 ? -1 : 0;
                int dy = k == 2 ? 1 : k == 3 ? -1 : 0;
                int nx = ax + dx, ny = ay + dy;
                if (nx < 0 || ny < 0 || nx >= _aw || ny >= _ah) continue;
                if (!NewEdgeCost(nx, ny, dx, dy, out float step, out int carves)) continue;
                float nc = c + step;
                int ns = ny * _aw + nx;
                if (nc >= _sqCost[ns]) continue;
                _sqCost[ns] = nc;
                _sqDepth[ns] = _sqDepth[cur] + carves;
                HeapPush(nc, ns);
            }
        }

        // A cell costs the cheapest ship position that covers it.
        for (int s = 0; s < squares; s++)
        {
            float c = _sqCost[s];
            if (float.IsPositiveInfinity(c)) continue;
            int ax = s % _aw, ay = s / _aw;
            for (int dy = 0; dy < _n; dy++)
            for (int dx = 0; dx < _n; dx++)
            {
                int i = (ay + dy) * _w + ax + dx;
                if (c < _cost[i] || (c == _cost[i] && _sqDepth[s] < _depth[i])) { _cost[i] = c; _depth[i] = _sqDepth[s]; }
            }
        }
    }

    // Dust weight of the row/column a square at (ax, ay) gains when it arrived moving (dx, dy).
    // At N = 1 that is the cell itself. False if the new edge holds a hard cell.
    private bool NewEdgeCost(int ax, int ay, int dx, int dy, out float cost, out int carves)
    {
        cost = 0f; carves = 0;
        for (int t = 0; t < _n; t++)
        {
            int x, y;
            if (dx != 0) { x = dx > 0 ? ax + _n - 1 : ax; y = ay + t; }
            else         { y = dy > 0 ? ay + _n - 1 : ay; x = ax + t; }
            int i = y * _w + x;
            if (_hard[i]) return false;
            if (_dust[i]) { cost += _cellCost[i]; carves++; }
        }
        return true;
    }

    public void Invalidate() => IsBuilt = false;

    private bool InGrid(Vector2Int c) => IsBuilt && c.x >= 0 && c.y >= 0 && c.x < _w && c.y < _h;

    /// <summary>Carvable dust at build time (false off-grid).</summary>
    public bool IsDust(Vector2Int c) => InGrid(c) && _dust[c.y * _w + c.x];

    /// <summary>Never carvable at build time: blocks, uncarveable dust, vault (false off-grid).</summary>
    public bool IsHard(Vector2Int c) => InGrid(c) && _hard[c.y * _w + c.x];

    /// <summary>Raw route cost of the cheapest ship position covering the cell (0 in the main
    /// open area, +∞ when unreachable or off-grid). Used to pick a sealed trap's exit side.</summary>
    public float RouteCost(Vector2Int c) => InGrid(c) ? _cost[c.y * _w + c.x] : float.PositiveInfinity;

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

    /// <summary>
    /// What a note landing at <paramref name="cell"/> settles into (the model since 2026-12-07,
    /// from the first trap playtest). The arrival flight carves the landing cell and the landed
    /// note holds it open (Collectable.RegisterOccupant), so the note never sits inside dust:
    /// it sits in a one-cell hole, and a ship reaches it by touching that hole. Settled cost =
    /// the cheapest ship position covering any 4-neighbour of the cell. 0 (Free) when a
    /// neighbour lies in the main open area: a note one cell deep in a wall becomes a notch
    /// beside the corridor. Otherwise SealedPocket at that cost; Inaccessible when no neighbour
    /// can be reached or the cell itself is hard.
    /// A square covering the cell always covers one of its neighbours too (N ≥ 2), so this
    /// never exceeds <see cref="Sample"/>; at N = 1 it is one carve shallower.
    /// </summary>
    public ExtractionSample SampleSettled(Vector2Int cell)
    {
        if (!IsBuilt || cell.x < 0 || cell.y < 0 || cell.x >= _w || cell.y >= _h)
            return ExtractionSample.None;
        int i = cell.y * _w + cell.x;
        if (_hard[i]) return new ExtractionSample(ExtractionKind.Inaccessible, 0, 0f);
        if (_free[i] && !_dust[i]) return ExtractionSample.None;

        float best = float.PositiveInfinity;
        int bestDepth = 0;
        for (int k = 0; k < 4; k++)
        {
            int nx = cell.x + (k == 0 ? 1 : k == 1 ? -1 : 0);
            int ny = cell.y + (k == 2 ? 1 : k == 3 ? -1 : 0);
            if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
            int j = ny * _w + nx;
            if (_hard[j]) continue;
            float c = _cost[j];
            if (c < best || (c == best && _depth[j] < bestDepth)) { best = c; bestDepth = _depth[j]; }
        }
        if (float.IsPositiveInfinity(best)) return new ExtractionSample(ExtractionKind.Inaccessible, 0, 0f);
        if (best <= 0f) return ExtractionSample.None;
        return new ExtractionSample(ExtractionKind.SealedPocket, bestDepth, best);
    }

    /// <summary>
    /// What a note landing at <paramref name="cell"/> ends up in. A SEALED note (an intentional
    /// trap: the flight keeps the landing cell's dust and the note settles inside it) is Buried at
    /// the full <see cref="Sample"/> cost; any other note is <see cref="SampleSettled"/>.
    /// </summary>
    public ExtractionSample SampleLanding(Vector2Int cell, bool sealIfDust)
    {
        if (sealIfDust && IsBuilt && cell.x >= 0 && cell.y >= 0 && cell.x < _w && cell.y < _h && _dust[cell.y * _w + cell.x])
            return Sample(cell);
        return SampleSettled(cell);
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
            _sqCost = new float[squares];
            _sqDepth = new int[squares];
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
                _free[(ay + dy) * _w + ax + dx] = true;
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

    private void EnsureBuffers(int cells)
    {
        if (_hard != null && _hard.Length == cells) return;
        _hard = new bool[cells]; _dust = new bool[cells]; _free = new bool[cells];
        _cellCost = new float[cells]; _cost = new float[cells];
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
