using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// =========================================================================
//  CosmicDustGenerator.TerritoryConnected — role territory strategies (ROLE_SHAPE_AUDIT.md)
//
//  F11  Budget first, shape second. Each voice gets a cell budget:
//         exact-count voices → max(minCellCount, round(avgNotes × notesToCellsMultiplier)),
//         otherwise          → a density-weighted share of the maze (densityShareFloor01).
//  F3   Shape = competitive growth from the usual seeds (SelectRoleSeedsWithGeo), through maze
//       cells only (hex neighbours), so a territory follows corridors instead of jumping walls.
//       Step cost per feature: Ridge prefers the long axis, Rings stays near its bearing round
//       the star, everything else grows by path distance. Growth takes turns by fill ratio so
//       no voice floods the maze first.
//  F8   PickFillerOutsideCores: filler is chosen after assignment, weighted toward territory
//       seams (shared with the legacy strategy).
//
//  Comparison: with VerboseLogging + config.logTerritoryComparison, the strategy that ISN'T
//  active also runs on the same cells (never applied) and both are logged as [MAZE:TERRITORY].
// =========================================================================
public partial class CosmicDustGenerator
{
    private TerritoryStrategy _motifTerritoryStrategy = TerritoryStrategy.Default;
    private FillerPlacement _motifFillerPlacement = FillerPlacement.Default;
    private string _territoryMotifName = "(none)";
    private bool _gladeAsContinentLogged;

    private Func<Vector2Int, Vector2Int> TerritoryWrap => toroidal ? WrapCell : (Func<Vector2Int, Vector2Int>)null;

    private TerritoryStrategy ResolveTerritoryStrategy()
    {
        if (config != null && config.forceTerritoryStrategy != TerritoryStrategy.Default) return config.forceTerritoryStrategy;
        if (_motifTerritoryStrategy != TerritoryStrategy.Default) return _motifTerritoryStrategy;
        if (config != null && config.defaultTerritoryStrategy != TerritoryStrategy.Default) return config.defaultTerritoryStrategy;
        return TerritoryStrategy.LegacyVoronoi;
    }

    private FillerPlacement ResolveFillerPlacement()
    {
        if (_motifFillerPlacement != FillerPlacement.Default) return _motifFillerPlacement;
        if (config != null && config.defaultFillerPlacement != FillerPlacement.Default) return config.defaultFillerPlacement;
        return FillerPlacement.Random;
    }

    // ------------------------------------------------------------------
    // BudgetedConnected
    // ------------------------------------------------------------------

    private void BuildConnectedTerritory(
        TerritoryMap map,
        List<Vector2Int> occupied,
        List<RoleVoiceKey> voicesList,
        Vector2Int starCell,
        FillerPlacement fillerMode)
    {
        int total = occupied.Count;
        if (total == 0 || voicesList.Count == 0) return;
        int fillerTarget = Mathf.Clamp(Mathf.RoundToInt(total * _genericFillRatio01), 0, total);

        // Random filler mirrors legacy: stipple first, grow in what's left.
        var pool = occupied;
        if (fillerMode == FillerPlacement.Random && fillerTarget > 0)
            pool = ReserveUniversalGenericFill(map, occupied);

        List<RoleVoiceKey> exactVoices = null;
        for (int i = 0; i < voicesList.Count; i++)
            if (TryGetGeoConfig(voicesList[i].role, out var ec) && ec.useExactNoteCount)
                (exactVoices ??= new List<RoleVoiceKey>()).Add(voicesList[i]);
        bool exactMode = exactVoices != null && exactVoices.Count > 0;
        var growVoices = exactMode ? exactVoices : voicesList;

        if (!exactMode && growVoices.Count == 1)
        {
            map.budget[growVoices[0]] = pool.Count;
            foreach (var c in pool) map.SetOwner(c, growVoices[0]);
        }
        else
        {
            var (seedCells, seedVoices, seedCount) = SelectRoleSeedsWithGeo(pool, growVoices, starCell);

            // Exact-count claims keep the filler target out of reach (legacy reserved it first);
            // density shares cover the whole pool and OutsideCores re-picks filler afterwards.
            int capacity = pool.Count - (exactMode && fillerMode == FillerPlacement.OutsideCores ? fillerTarget : 0);
            ComputeTerritoryBudgets(map, growVoices, exactMode, Mathf.Max(0, capacity), seedVoices, seedCount);
            GrowConnectedTerritories(map, pool, growVoices, seedCells, seedVoices, seedCount, starCell);
        }

        // Whatever no budget claimed (exact-count leftovers, rounding) is filler.
        foreach (var c in pool)
            if (!map.owner.ContainsKey(c)) map.SetFiller(c);

        if (fillerMode == FillerPlacement.OutsideCores)
            PickFillerOutsideCores(map, fillerTarget - map.filler.Count);
    }

    // F11: how many cells each voice gets, independent of what shape it grows into.
    private void ComputeTerritoryBudgets(
        TerritoryMap map,
        List<RoleVoiceKey> voices,
        bool exactMode,
        int capacity,
        RoleVoiceKey[] seedVoices,
        int seedCount)
    {
        var raw = new Dictionary<RoleVoiceKey, float>();
        if (exactMode)
        {
            // Floors first (legacy pass-1 rule): minCellCount is a guarantee, so only the demand
            // ABOVE each floor is scaled down when the maze can't hold everything. If the floors
            // alone don't fit, they share the room in proportion.
            var floorOf = new Dictionary<RoleVoiceKey, float>();
            float floorSum = 0f, excessSum = 0f;
            foreach (var v in voices)
            {
                TryGetGeoConfig(v.role, out var cfg);
                float avg = _densitySnapshot?.GetAvgNoteCount(v) ?? 0f;
                float mult = cfg != null ? cfg.notesToCellsMultiplier : 1f;
                float want = Mathf.Round(avg * mult);
                float floor = cfg != null ? Mathf.Max(0, cfg.minCellCount) : 0f;
                floorOf[v] = floor;
                raw[v] = Mathf.Max(floor, want);
                floorSum += floor;
                excessSum += raw[v] - floor;
            }
            if (floorSum >= capacity)
            {
                float k = floorSum > 0f ? capacity / floorSum : 0f;
                foreach (var v in voices) raw[v] = floorOf[v] * k;
            }
            else if (floorSum + excessSum > capacity && excessSum > 0f)
            {
                float k = (capacity - floorSum) / excessSum;
                foreach (var v in voices) raw[v] = floorOf[v] + (raw[v] - floorOf[v]) * k;
            }
        }
        else
        {
            // Density share per ROLE, then split across that role's voices by seed slots
            // (same per-role fairness as SelectRoleSeedsWithGeo's desiredCounts).
            float floor01 = config != null ? Mathf.Clamp01(config.densityShareFloor01) : 0.35f;
            var roleWeight = new Dictionary<MusicalRole, float>();
            foreach (var v in voices)
                if (!roleWeight.ContainsKey(v.role))
                    roleWeight[v.role] = Mathf.Lerp(floor01, 1f, GetWeightNorm01ByRole(v.role));
            float wSum = 0f;
            foreach (var kv in roleWeight) wSum += kv.Value;

            var seedsByVoice = new Dictionary<RoleVoiceKey, int>();
            var seedsByRole = new Dictionary<MusicalRole, int>();
            for (int s = 0; s < seedCount; s++)
            {
                seedsByVoice[seedVoices[s]] = (seedsByVoice.TryGetValue(seedVoices[s], out var a) ? a : 0) + 1;
                seedsByRole[seedVoices[s].role] = (seedsByRole.TryGetValue(seedVoices[s].role, out var b) ? b : 0) + 1;
            }

            foreach (var v in voices)
            {
                float roleCells = wSum > 0f ? capacity * roleWeight[v.role] / wSum : 0f;
                int vs = seedsByVoice.TryGetValue(v, out var x) ? x : 0;
                int rs = seedsByRole.TryGetValue(v.role, out var y) ? y : 0;
                // A role whose seeds all got truncated still gets its share on its first voice
                // (growth will reseed it).
                float share = rs > 0 ? (float)vs / rs : (IsFirstVoiceOfRole(voices, v) ? 1f : 0f);
                raw[v] = roleCells * share;
            }
        }

        // Largest-remainder rounding so budgets sum to the rounded total.
        int target = 0;
        float rawSum = 0f;
        foreach (var kv in raw) rawSum += kv.Value;
        target = Mathf.Min(capacity, Mathf.RoundToInt(rawSum));
        int assigned = 0;
        var order = new List<RoleVoiceKey>(voices);
        foreach (var v in voices)
        {
            int b = Mathf.FloorToInt(raw[v]);
            map.budget[v] = b;
            assigned += b;
        }
        order.Sort((a, b) => (raw[b] - Mathf.Floor(raw[b])).CompareTo(raw[a] - Mathf.Floor(raw[a])));
        for (int i = 0; assigned < target && order.Count > 0; i = (i + 1) % order.Count)
        {
            map.budget[order[i]]++;
            assigned++;
        }
    }

    private static bool IsFirstVoiceOfRole(List<RoleVoiceKey> voices, RoleVoiceKey v)
    {
        foreach (var o in voices)
            if (o.role == v.role) return o.Equals(v);
        return false;
    }

    // F3: competitive growth through maze cells, shaped per feature.
    private void GrowConnectedTerritories(
        TerritoryMap map,
        List<Vector2Int> pool,
        List<RoleVoiceKey> voices,
        Vector2Int[] seedCells,
        RoleVoiceKey[] seedVoices,
        int seedCount,
        Vector2Int starCell)
    {
        var poolSet = new HashSet<Vector2Int>(pool);
        var wrap = TerritoryWrap;
        var roleIndexByRole = BuildRoleIndexByRole(voices);

        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (var c in pool)
        {
            if (c.x < minX) minX = c.x; if (c.x > maxX) maxX = c.x;
            if (c.y < minY) minY = c.y; if (c.y > maxY) maxY = c.y;
        }
        bool widerX = (maxX - minX) >= (maxY - minY);
        float crossCost = config != null ? Mathf.Max(1f, config.ridgeCrossAxisCost) : 3f;
        float angCost = config != null ? Mathf.Max(0f, config.ringAngularCost) : 4f;

        int n = voices.Count;
        var feature = new MazeGeoFeature[n];
        var heaps = new MinHeap<(Vector2Int cell, float g)>[n];
        var bestG = new Dictionary<Vector2Int, float>[n];
        var seedBearing = new float[n];
        var anchor = new Vector2Int[n];
        var hasAnchor = new bool[n];
        var claimed = new int[n];
        var budget = new int[n];
        var indexOf = new Dictionary<RoleVoiceKey, int>();
        for (int i = 0; i < n; i++)
        {
            indexOf[voices[i]] = i;
            feature[i] = ResolveGeoFeature(voices[i].role, roleIndexByRole[voices[i].role]);
            if (feature[i] == MazeGeoFeature.Glade)
            {
                feature[i] = MazeGeoFeature.Continent;
                if (!_gladeAsContinentLogged && GameFlowManager.VerboseLogging)
                {
                    _gladeAsContinentLogged = true;
                    Debug.Log("[MAZE:TERRITORY] Glade has no BudgetedConnected shape yet — grown as Continent.");
                }
            }
            heaps[i] = new MinHeap<(Vector2Int, float)>();
            bestG[i] = new Dictionary<Vector2Int, float>();
            budget[i] = map.budget.TryGetValue(voices[i], out var b) ? b : 0;
        }

        float Bearing(Vector2Int c) => Mathf.Atan2(c.y - starCell.y, c.x - starCell.x);

        float Key(int vi, Vector2Int c, float g)
        {
            if (feature[vi] != MazeGeoFeature.Rings) return g;
            return g + angCost * Mathf.Abs(Mathf.DeltaAngle(Bearing(c) * Mathf.Rad2Deg, seedBearing[vi] * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
        }

        float StepCost(int vi, Vector2Int from, Vector2Int to)
        {
            if (feature[vi] != MazeGeoFeature.Ridge) return 1f;
            bool alongX = to.y == from.y;            // hex: pure-x steps keep the row
            bool along = widerX ? alongX : !alongX;
            return along ? 1f : crossCost;
        }

        void PushSeed(int vi, Vector2Int c)
        {
            if (!hasAnchor[vi]) { hasAnchor[vi] = true; anchor[vi] = c; seedBearing[vi] = Bearing(c); }
            bestG[vi][c] = 0f;
            heaps[vi].Push(Key(vi, c, 0f), (c, 0f));
        }

        for (int s = 0; s < seedCount; s++)
            if (indexOf.TryGetValue(seedVoices[s], out int vi) && budget[vi] > 0)
                PushSeed(vi, seedCells[s]);

        // Voices the per-role seed budget left without a seed (e.g. Rhythm#1..#3 of a ByVoice
        // Rhythm): start beside a sibling voice so the role's wall stays one region — blocks are
        // role-wide. No seeded sibling: start as far from every seed as possible (never at the star).
        var usedSeedCells = new HashSet<Vector2Int>();
        for (int s = 0; s < seedCount; s++) usedSeedCells.Add(seedCells[s]);
        for (int i = 0; i < n; i++)
        {
            if (hasAnchor[i] || budget[i] <= 0) continue;
            int sib = -1;
            for (int j = 0; j < n; j++)
                if (j != i && hasAnchor[j] && voices[j].role == voices[i].role) { sib = j; break; }

            Vector2Int best = default;
            float bestScore = float.MaxValue;
            bool found = false;
            foreach (var c in poolSet)
            {
                if (usedSeedCells.Contains(c)) continue;
                float score;
                if (sib >= 0) score = (c - anchor[sib]).sqrMagnitude;               // nearest the sibling
                else
                {
                    float md = (c - starCell).sqrMagnitude;
                    foreach (var u in usedSeedCells) md = Mathf.Min(md, (c - u).sqrMagnitude);
                    score = -md;                                                     // farthest from all
                }
                if (score < bestScore) { bestScore = score; best = c; found = true; }
            }
            if (!found) continue;
            usedSeedCells.Add(best);
            PushSeed(i, best);
        }

        var taken = new HashSet<Vector2Int>();
        int unclaimedLeft = poolSet.Count;
        int guard = poolSet.Count * 8 + 64;

        while (unclaimedLeft > 0 && guard-- > 0)
        {
            // Fairest voice with work to do: lowest claimed/budget.
            int pick = -1;
            float bestRatio = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (claimed[i] >= budget[i] || heaps[i].Count == 0) continue;
                float r = (float)claimed[i] / budget[i];
                if (r < bestRatio) { bestRatio = r; pick = i; }
            }

            if (pick < 0)
            {
                // Everyone is done or walled in. Reseed one starving voice next to its own
                // territory (nearest unclaimed cell to its anchor) — a new, but nearby, fragment.
                int starving = -1;
                for (int i = 0; i < n; i++)
                    if (claimed[i] < budget[i] && heaps[i].Count == 0) { starving = i; break; }
                if (starving < 0) break;

                Vector2Int from = hasAnchor[starving] ? anchor[starving] : starCell;
                Vector2Int best = default;
                float bestD = float.MaxValue;
                bool found = false;
                foreach (var c in poolSet)
                {
                    if (taken.Contains(c)) continue;
                    float d = (c - from).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = c; found = true; }
                }
                if (!found) break;
                map.reseeds[voices[starving]] = (map.reseeds.TryGetValue(voices[starving], out var rs) ? rs : 0) + 1;
                PushSeed(starving, best);
                continue;
            }

            var (cell, g) = heaps[pick].Pop(out _);
            if (taken.Contains(cell)) continue;
            if (bestG[pick].TryGetValue(cell, out var known) && known < g) continue; // stale entry

            taken.Add(cell);
            unclaimedLeft--;
            claimed[pick]++;
            map.SetOwner(cell, voices[pick]);

            int vi2 = pick;
            HexGrid.ForEachNeighbor(cell, wrap, nb =>
            {
                if (!poolSet.Contains(nb) || taken.Contains(nb)) return;
                float ng = g + StepCost(vi2, cell, nb);
                if (bestG[vi2].TryGetValue(nb, out var old) && old <= ng) return;
                bestG[vi2][nb] = ng;
                heaps[vi2].Push(Key(vi2, nb, ng), (nb, ng));
            });
        }
    }

    // ------------------------------------------------------------------
    // F8: filler outside territory cores (both strategies)
    // ------------------------------------------------------------------

    /// <summary>
    /// Moves <paramref name="count"/> owned cells to filler, weighted toward territory seams and
    /// edges: weight = exp(-(depth-1) / fillerCoreDepthCells), sampled without replacement
    /// (Efraimidis–Spirakis), so it's still a stipple but wall cores stay solid.
    /// </summary>
    private void PickFillerOutsideCores(TerritoryMap map, int count)
    {
        if (count <= 0 || map.owner.Count == 0) return;
        var depth = TerritoryMetrics.ComputeDepth(map, TerritoryWrap);
        float k = config != null ? Mathf.Max(0.25f, config.fillerCoreDepthCells) : 2f;

        var keyed = new List<(float key, Vector2Int cell)>(map.owner.Count);
        foreach (var kv in map.owner)
        {
            float w = Mathf.Exp(-(depth[kv.Key] - 1) / k);
            float u = Mathf.Clamp(Random.value, 1e-6f, 1f);
            keyed.Add((Mathf.Log(u) / Mathf.Max(1e-6f, w), kv.Key)); // larger = picked first
        }
        keyed.Sort((a, b) => b.key.CompareTo(a.key));
        int take = Mathf.Min(count, keyed.Count);
        for (int i = 0; i < take; i++) map.SetFiller(keyed[i].cell);
    }

    // ------------------------------------------------------------------
    // Comparison log
    // ------------------------------------------------------------------

    private void LogTerritoryComparison(
        TerritoryMap active,
        TerritoryStrategy strategy,
        FillerPlacement fillerMode,
        List<Vector2Int> occupied,
        List<RoleVoiceKey> voicesList,
        Vector2Int starCell)
    {
        var wrap = TerritoryWrap;
        Debug.Log(TerritoryMetrics.Format("ACTIVE", strategy, fillerMode, _territoryMotifName,
            TerritoryMetrics.Compute(active, wrap)));

        var other = strategy == TerritoryStrategy.BudgetedConnected
            ? TerritoryStrategy.LegacyVoronoi
            : TerritoryStrategy.BudgetedConnected;
        var shadow = new TerritoryMap();
        if (other == TerritoryStrategy.BudgetedConnected)
            BuildConnectedTerritory(shadow, occupied, voicesList, starCell, fillerMode);
        else
            RunEnumeratorSync(BuildLegacyTerritoryRoutine(shadow, occupied, voicesList, starCell, fillerMode));

        Debug.Log(TerritoryMetrics.Format("SHADOW", other, fillerMode, _territoryMotifName,
            TerritoryMetrics.Compute(shadow, wrap)));
    }

    // Drains a coroutine (and any IEnumerators it yields) in one go.
    private static void RunEnumeratorSync(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            if (!top.MoveNext()) { stack.Pop(); continue; }
            if (top.Current is IEnumerator inner) stack.Push(inner);
        }
    }
}
