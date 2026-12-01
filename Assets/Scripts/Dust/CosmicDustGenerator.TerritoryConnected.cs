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
            ApplyHarvestFloors(map, raw, voices, capacity);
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

    // Density shares ignore what a harvest needs. Floor each voice at its largest bin's notes ×
    // harvestCellsPerNote (enough flowers for one harvest, with a wall left over), taking the
    // difference proportionally from voices above their floors. Same floors-then-excess rule as
    // exact-count mode. Floors are recorded on the map so filler can't undo them.
    private void ApplyHarvestFloors(TerritoryMap map, Dictionary<RoleVoiceKey, float> raw, List<RoleVoiceKey> voices, int capacity)
    {
        float perNote = config != null ? Mathf.Max(0f, config.harvestCellsPerNote) : 0f;
        if (perNote <= 0f || _densitySnapshot == null || capacity <= 0) return;

        var floorOf = new Dictionary<RoleVoiceKey, float>();
        float floorSum = 0f;
        foreach (var v in voices)
        {
            float f = Mathf.Ceil(_densitySnapshot.GetMaxNoteCount(v) * perNote);
            floorOf[v] = f;
            floorSum += f;
        }
        if (floorSum <= 0f) return;

        if (floorSum >= capacity)
        {
            float k = capacity / floorSum;
            foreach (var v in voices) { raw[v] = floorOf[v] * k; floorOf[v] = raw[v]; }
            Debug.LogWarning($"[MAZE:TERRITORY] harvest floors ({floorSum:F0} cells) exceed the maze ({capacity}) — scaled ×{k:F2}. " +
                             $"Lower harvestCellsPerNote or use a denser wall pattern. motif='{_territoryMotifName}'");
        }
        else
        {
            float need = 0f, excess = 0f;
            foreach (var v in voices)
            {
                if (raw[v] < floorOf[v]) need += floorOf[v] - raw[v];
                else excess += raw[v] - floorOf[v];
            }
            if (need > 0f && excess > 0f)
            {
                float k = Mathf.Min(1f, need / excess);
                foreach (var v in voices)
                    raw[v] = raw[v] < floorOf[v] ? floorOf[v] : raw[v] - (raw[v] - floorOf[v]) * k;
            }
        }
        foreach (var v in voices) map.floor[v] = Mathf.FloorToInt(floorOf[v]);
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

        // Largest role budget grows first (config.growLargestBudgetFirst): the role whose harvests
        // need the most flowers claims one solid region before smaller roles can box it in and
        // scatter it into fragments. The rest then share the remaining cells fairly.
        var first = new bool[n];
        bool anyFirst = false;
        if (config == null || config.growLargestBudgetFirst)
        {
            var roleBudget = new Dictionary<MusicalRole, int>();
            for (int i = 0; i < n; i++)
                roleBudget[voices[i].role] = (roleBudget.TryGetValue(voices[i].role, out var rb) ? rb : 0) + budget[i];
            var topRole = MusicalRole.None;
            int topBudget = 0, secondBudget = 0;
            foreach (var kv in roleBudget)
            {
                if (kv.Value > topBudget) { secondBudget = topBudget; topBudget = kv.Value; topRole = kv.Key; }
                else if (kv.Value > secondBudget) secondBudget = kv.Value;
            }
            if (topRole != MusicalRole.None && topBudget > secondBudget && roleBudget.Count > 1)
                for (int i = 0; i < n; i++)
                    if (voices[i].role == topRole && budget[i] > 0) { first[i] = true; anyFirst = true; }
        }

        var taken = new HashSet<Vector2Int>();
        int unclaimedLeft = poolSet.Count;
        int guard = poolSet.Count * 8 + 64;

        while (unclaimedLeft > 0 && guard-- > 0)
        {
            // While the first-growing role still owes cells, only it grows (reseeding itself
            // when walled in). Afterwards: fairest voice with work to do, lowest claimed/budget.
            bool firstPhase = false;
            if (anyFirst)
                for (int i = 0; i < n; i++)
                    if (first[i] && claimed[i] < budget[i]) { firstPhase = true; break; }

            int pick = -1;
            float bestRatio = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (firstPhase && !first[i]) continue;
                if (claimed[i] >= budget[i] || heaps[i].Count == 0) continue;
                float r = (float)claimed[i] / budget[i];
                if (r < bestRatio) { bestRatio = r; pick = i; }
            }

            if (pick < 0)
            {
                // Everyone (in this phase) is done or walled in. Reseed one starving voice next to
                // its own territory (nearest unclaimed cell to its anchor) — a new, but nearby, fragment.
                int starving = -1;
                for (int i = 0; i < n; i++)
                {
                    if (firstPhase && !first[i]) continue;
                    if (claimed[i] < budget[i] && heaps[i].Count == 0) { starving = i; break; }
                }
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

        // Harvest floors (ApplyHarvestFloors): filler never takes a voice below its floor.
        Dictionary<RoleVoiceKey, int> left = null;
        if (map.floor.Count > 0)
        {
            left = new Dictionary<RoleVoiceKey, int>();
            foreach (var kv in map.owner)
                left[kv.Value] = (left.TryGetValue(kv.Value, out var n) ? n : 0) + 1;
        }

        int taken = 0;
        for (int i = 0; i < keyed.Count && taken < count; i++)
        {
            var cell = keyed[i].cell;
            if (left != null && map.owner.TryGetValue(cell, out var v))
            {
                if (map.floor.TryGetValue(v, out var fl) && left[v] <= fl) continue;
                left[v]--;
            }
            map.SetFiller(cell);
            taken++;
        }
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
        LogHarvestSupply(active, voicesList);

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

    // Per role: territory cells vs. what its biggest harvest eats. wallAfterHarvest is the rough
    // Cosmic Block size after that harvest (solid cells left; post-charge carving and doorways
    // make it smaller).
    private void LogHarvestSupply(TerritoryMap map, List<RoleVoiceKey> voicesList)
    {
        if (_densitySnapshot == null) return;
        var cells = new Dictionary<MusicalRole, int>();
        foreach (var kv in map.owner)
            cells[kv.Value.role] = (cells.TryGetValue(kv.Value.role, out var n) ? n : 0) + 1;
        var maxNotes = new Dictionary<MusicalRole, int>();
        var floors = new Dictionary<MusicalRole, int>();
        foreach (var v in voicesList)
        {
            maxNotes[v.role] = Mathf.Max(maxNotes.TryGetValue(v.role, out var m) ? m : 0, _densitySnapshot.GetMaxNoteCount(v));
            if (map.floor.TryGetValue(v, out var f)) floors[v.role] = (floors.TryGetValue(v.role, out var fs) ? fs : 0) + f;
        }
        var sb = new System.Text.StringBuilder();
        foreach (var kv in maxNotes)
        {
            int c = cells.TryGetValue(kv.Key, out var cc) ? cc : 0;
            bool hasFloor = floors.TryGetValue(kv.Key, out var fl);
            sb.Append($"\n[MAZE:TERRITORY]   HARVEST {kv.Key} cells={c} maxBinNotes={kv.Value} floor={(hasFloor ? fl.ToString() : "-")} " +
                      $"wallAfterHarvest≈{Mathf.Max(0, c - kv.Value)}");
            if (c < kv.Value) sb.Append("  WARN: fewer cells than one harvest needs");
            else if (hasFloor && c < fl) sb.Append("  WARN: below harvest floor (territory walled in?)");
        }
        if (sb.Length > 0) Debug.Log("[MAZE:TERRITORY] harvest supply" + sb, this);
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
