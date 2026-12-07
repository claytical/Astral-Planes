using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// =========================================================================
//  Role territory — shared types for maze role assignment (ROLE_SHAPE_AUDIT.md F3/F8/F11).
//
//  Every assignment strategy writes a TerritoryMap (cell → owning voice, plus a filler set);
//  CosmicDustGenerator.ApplyTerritoryMap is the only thing that writes hidden imprints. That
//  lets the comparison log run the non-active strategy as a "shadow" on the same maze cells
//  without touching the live grid.
// =========================================================================

/// <summary>How maze cells are divided among roles. Default = defer (motif → config).</summary>
public enum TerritoryStrategy
{
    Default = 0,
    /// <summary>Straight-line nearest-seed split + post-process (the pre-2026-11-30 behaviour).</summary>
    LegacyVoronoi = 1,
    /// <summary>Per-role cell budget (density share / exact count), then connected growth through maze cells shaped by feature.</summary>
    BudgetedConnected = 2,
}

/// <summary>Where permanent filler cells go. Default = defer (motif → config).</summary>
public enum FillerPlacement
{
    Default = 0,
    /// <summary>Uniform random stipple reserved before roles are assigned (pre-2026-11-30 behaviour).</summary>
    Random = 1,
    /// <summary>Picked after assignment, weighted toward territory seams/edges so wall cores stay solid.</summary>
    OutsideCores = 2,
}

/// <summary>Result of one role-assignment pass. Cells in neither collection are unassigned (shouldn't happen).</summary>
public sealed class TerritoryMap
{
    public readonly Dictionary<Vector2Int, RoleVoiceKey> owner = new Dictionary<Vector2Int, RoleVoiceKey>();
    public readonly HashSet<Vector2Int> filler = new HashSet<Vector2Int>();
    /// <summary>Planned cell budget per voice (BudgetedConnected only; empty for legacy).</summary>
    public readonly Dictionary<RoleVoiceKey, int> budget = new Dictionary<RoleVoiceKey, int>();
    /// <summary>Harvest floor per voice (BudgetedConnected density mode): filler never takes a voice below it.</summary>
    public readonly Dictionary<RoleVoiceKey, int> floor = new Dictionary<RoleVoiceKey, int>();
    /// <summary>Times a voice had to re-seed because its growth front was walled in.</summary>
    public readonly Dictionary<RoleVoiceKey, int> reseeds = new Dictionary<RoleVoiceKey, int>();

    public void SetOwner(Vector2Int c, RoleVoiceKey v) { filler.Remove(c); owner[c] = v; }
    public void SetFiller(Vector2Int c) { owner.Remove(c); filler.Add(c); }
    public bool TryGetOwner(Vector2Int c, out RoleVoiceKey v) => owner.TryGetValue(c, out v);
}

/// <summary>Hex neighbours for the dust grid (even-q offset). The one shared table: maze builders, territory and editor reports all use it..</summary>
public static class HexGrid
{
    private static readonly Vector2Int[] EvenRow =
        { new(1, 0), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1), new(0, -1) };
    private static readonly Vector2Int[] OddRow =
        { new(1, 0), new(1, 1), new(0, 1), new(-1, 0), new(0, -1), new(1, -1) };

    public static Vector2Int[] Directions(int row) => (row & 1) == 0 ? EvenRow : OddRow;

    /// <summary>Calls <paramref name="visit"/> for each neighbour; <paramref name="wrap"/> may be null.</summary>
    public static void ForEachNeighbor(Vector2Int c, Func<Vector2Int, Vector2Int> wrap, Action<Vector2Int> visit)
    {
        var dirs = Directions(c.y);
        for (int i = 0; i < dirs.Length; i++)
        {
            var n = c + dirs[i];
            visit(wrap != null ? wrap(n) : n);
        }
    }
}

/// <summary>Small binary min-heap (no PriorityQueue on this runtime). Ties pop in insertion order.</summary>
public sealed class MinHeap<T>
{
    private readonly List<(float key, long seq, T item)> _a = new List<(float, long, T)>();
    private long _seq;

    public int Count => _a.Count;
    public void Clear() { _a.Clear(); _seq = 0; }

    public void Push(float key, T item)
    {
        _a.Add((key, _seq++, item));
        int i = _a.Count - 1;
        while (i > 0)
        {
            int p = (i - 1) >> 1;
            if (!Less(i, p)) break;
            (_a[i], _a[p]) = (_a[p], _a[i]);
            i = p;
        }
    }

    public T Pop(out float key)
    {
        var top = _a[0];
        key = top.key;
        int last = _a.Count - 1;
        _a[0] = _a[last];
        _a.RemoveAt(last);
        int i = 0;
        while (true)
        {
            int l = 2 * i + 1, r = l + 1, m = i;
            if (l < _a.Count && Less(l, m)) m = l;
            if (r < _a.Count && Less(r, m)) m = r;
            if (m == i) break;
            (_a[i], _a[m]) = (_a[m], _a[i]);
            i = m;
        }
        return top.item;
    }

    private bool Less(int i, int j) =>
        _a[i].key < _a[j].key || (_a[i].key == _a[j].key && _a[i].seq < _a[j].seq);
}

/// <summary>Pure shape metrics for a TerritoryMap — the comparison log's numbers.</summary>
public static class TerritoryMetrics
{
    public struct VoiceStats
    {
        public int cells, fragments, largest, budget, reseeds;
        public float meanDepth;
    }

    public struct Result
    {
        public int total, filler, wallHoles;
        public Dictionary<RoleVoiceKey, VoiceStats> voices;
        /// <summary>Same stats per ROLE (all voices merged) — what a Cosmic Block wall actually is.</summary>
        public Dictionary<MusicalRole, VoiceStats> roles;
    }

    /// <summary>
    /// Per voice: cell count, connected fragments (hex, same owner), largest fragment, mean depth
    /// (steps to the nearest cell not owned by that voice). Filler "wall holes" = filler cells whose
    /// owned neighbours all belong to one ROLE (a hole in that role's block wall).
    /// </summary>
    public static Result Compute(TerritoryMap map, Func<Vector2Int, Vector2Int> wrap)
    {
        var res = new Result { voices = new Dictionary<RoleVoiceKey, VoiceStats>(), roles = new Dictionary<MusicalRole, VoiceStats>() };
        res.total = map.owner.Count + map.filler.Count;
        res.filler = map.filler.Count;

        // Fragments.
        var seen = new HashSet<Vector2Int>();
        var stack = new Stack<Vector2Int>();
        foreach (var kv in map.owner)
        {
            var v = kv.Value;
            res.voices.TryGetValue(v, out var st);
            st.cells++;
            if (seen.Add(kv.Key))
            {
                st.fragments++;
                int size = 0;
                stack.Push(kv.Key);
                while (stack.Count > 0)
                {
                    var c = stack.Pop();
                    size++;
                    HexGrid.ForEachNeighbor(c, wrap, n =>
                    {
                        if (!seen.Contains(n) && map.owner.TryGetValue(n, out var nv) && nv.Equals(v))
                        { seen.Add(n); stack.Push(n); }
                    });
                }
                if (size > st.largest) st.largest = size;
            }
            res.voices[v] = st;
        }

        // Role fragments (voices of one role merged).
        var seenR = new HashSet<Vector2Int>();
        foreach (var kv in map.owner)
        {
            var role = kv.Value.role;
            res.roles.TryGetValue(role, out var rst);
            rst.cells++;
            if (seenR.Add(kv.Key))
            {
                rst.fragments++;
                int size = 0;
                stack.Push(kv.Key);
                while (stack.Count > 0)
                {
                    var c = stack.Pop();
                    size++;
                    HexGrid.ForEachNeighbor(c, wrap, n =>
                    {
                        if (!seenR.Contains(n) && map.owner.TryGetValue(n, out var nv) && nv.role == role)
                        { seenR.Add(n); stack.Push(n); }
                    });
                }
                if (size > rst.largest) rst.largest = size;
            }
            res.roles[role] = rst;
        }

        // Depth (role-based).
        var depth = ComputeDepth(map, wrap);
        var depthSum = new Dictionary<RoleVoiceKey, long>();
        var roleDepthSum = new Dictionary<MusicalRole, long>();
        foreach (var kv in map.owner)
        {
            depthSum[kv.Value] = (depthSum.TryGetValue(kv.Value, out var s) ? s : 0) + depth[kv.Key];
            roleDepthSum[kv.Value.role] = (roleDepthSum.TryGetValue(kv.Value.role, out var rs) ? rs : 0) + depth[kv.Key];
        }
        var roleKeys = new List<MusicalRole>(res.roles.Keys);
        foreach (var r in roleKeys)
        {
            var rst = res.roles[r];
            rst.meanDepth = rst.cells > 0 ? (float)roleDepthSum[r] / rst.cells : 0f;
            res.roles[r] = rst;
        }

        var keys = new List<RoleVoiceKey>(res.voices.Keys);
        foreach (var v in keys)
        {
            var st = res.voices[v];
            st.meanDepth = st.cells > 0 ? (float)depthSum[v] / st.cells : 0f;
            st.budget = map.budget.TryGetValue(v, out var b) ? b : -1;
            st.reseeds = map.reseeds.TryGetValue(v, out var r) ? r : 0;
            res.voices[v] = st;
        }

        // Wall holes.
        foreach (var c in map.filler)
        {
            bool any = false, mixed = false;
            MusicalRole first = MusicalRole.None;
            HexGrid.ForEachNeighbor(c, wrap, n =>
            {
                if (!map.owner.TryGetValue(n, out var nv)) return;
                if (!any) { any = true; first = nv.role; }
                else if (nv.role != first) mixed = true;
            });
            if (any && !mixed) res.wallHoles++;
        }
        return res;
    }

    /// <summary>
    /// Multi-source BFS depth for every owned cell, measured through maze cells of the same ROLE
    /// (voices of a role form one wall): 1 = touches another role or filler, 2 = one step
    /// further along/into the wall, etc. Open (non-maze) neighbours don't count as an edge —
    /// in thin corridor mazes every cell touches open space, which made depth meaningless; this
    /// way depth reads as "distance from the nearest role boundary along the wall".
    /// A role region touching no other role/filler at all gets maxDepth + 1 (pure core).
    /// </summary>
    public static Dictionary<Vector2Int, int> ComputeDepth(TerritoryMap map, Func<Vector2Int, Vector2Int> wrap)
    {
        var depth = new Dictionary<Vector2Int, int>(map.owner.Count);
        var q = new Queue<Vector2Int>();
        foreach (var kv in map.owner)
        {
            bool edge = false;
            var role = kv.Value.role;
            HexGrid.ForEachNeighbor(kv.Key, wrap, n =>
            {
                if (map.filler.Contains(n)) edge = true;
                else if (map.owner.TryGetValue(n, out var nv) && nv.role != role) edge = true;
            });
            if (edge) { depth[kv.Key] = 1; q.Enqueue(kv.Key); }
        }
        int maxDepth = 1;
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            int d = depth[c];
            var role = map.owner[c].role;
            HexGrid.ForEachNeighbor(c, wrap, n =>
            {
                if (depth.ContainsKey(n)) return;
                if (!map.owner.TryGetValue(n, out var nv) || nv.role != role) return;
                depth[n] = d + 1;
                if (d + 1 > maxDepth) maxDepth = d + 1;
                q.Enqueue(n);
            });
        }
        foreach (var kv in map.owner)
            if (!depth.ContainsKey(kv.Key)) depth[kv.Key] = maxDepth + 1;
        return depth;
    }

    public static string Format(string label, TerritoryStrategy strategy, FillerPlacement filler, string motif, Result r)
    {
        var sb = new StringBuilder();
        float holes = r.filler > 0 ? 100f * r.wallHoles / r.filler : 0f;
        sb.Append($"[MAZE:TERRITORY] {label}={strategy} motif='{motif}' filler={filler} total={r.total} " +
                  $"fillerCells={r.filler} ({(r.total > 0 ? 100f * r.filler / r.total : 0f):F0}%) wallHoles={holes:F0}%");
        var roleKeys = new List<MusicalRole>(r.roles.Keys);
        roleKeys.Sort();
        foreach (var role in roleKeys)
        {
            var s = r.roles[role];
            sb.Append($"\n[MAZE:TERRITORY]   ROLE {role} cells={s.cells} frags={s.fragments} " +
                      $"largest={(s.cells > 0 ? 100f * s.largest / s.cells : 0f):F0}% depth={s.meanDepth:F1}");
        }
        var keys = new List<RoleVoiceKey>(r.voices.Keys);
        keys.Sort((a, b) => a.role != b.role ? a.role.CompareTo(b.role) : a.voiceIndex.CompareTo(b.voiceIndex));
        foreach (var v in keys)
        {
            var s = r.voices[v];
            sb.Append($"\n[MAZE:TERRITORY]     voice {v} cells={s.cells} budget={(s.budget >= 0 ? s.budget.ToString() : "-")} " +
                      $"frags={s.fragments} largest={(s.cells > 0 ? 100f * s.largest / s.cells : 0f):F0}% depth={s.meanDepth:F1}" +
                      (s.reseeds > 0 ? $" reseeds={s.reseeds}" : ""));
        }
        return sb.ToString();
    }
}
