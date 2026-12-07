using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// =========================================================================
//  TerritoryPlanner — role territory assignment, pure (no scene, no dust GameObjects)
//
//  Moved verbatim out of CosmicDustGenerator (MazeGeneration.cs + TerritoryConnected.cs) on
//  2026-12-06 so the editor trap difficulty report can build the same territories the runtime
//  does (trap difficulty plan, decision 1). Behaviour and UnityEngine.Random call order are
//  unchanged: CosmicDustGenerator builds a planner from its motif state and calls BuildRoutine.
//  Strategy notes: ROLE_SHAPE_AUDIT.md (F3/F4/F5/F6/F7/F8/F10/F11).
//
//  Inputs: generator config, the motif's note-density snapshot, per-role geo overrides, maze
//  pattern type, generic filler ratio, a role-profile resolver (Glade picks the softest other
//  role) and the toroidal wrap (null = none). Output: a TerritoryMap (owner / filler / budget /
//  floor / reseeds), which the generator applies to its imprints.
// =========================================================================
public sealed class TerritoryPlanner
{
    private readonly CosmicDustGeneratorConfig config;
    private readonly DustMotifDensitySnapshot _densitySnapshot;
    private readonly List<MazeRoleGeoConfig> _roleGeoConfigs;
    private readonly MazePatternType _activePatternType;
    private readonly float _genericFillRatio01;
    private readonly Func<RoleVoiceKey, MusicalRoleProfile> _resolveProfile;
    private readonly Func<Vector2Int, Vector2Int> _wrap;
    private readonly string _territoryMotifName;
    private static bool _gladeAsContinentLogged;

    private Func<Vector2Int, Vector2Int> TerritoryWrap => _wrap;

    public TerritoryPlanner(
        CosmicDustGeneratorConfig config,
        DustMotifDensitySnapshot densitySnapshot,
        List<MazeRoleGeoConfig> roleGeoConfigs,
        MazePatternType patternType,
        float genericFillRatio01,
        Func<RoleVoiceKey, MusicalRoleProfile> resolveProfile,
        Func<Vector2Int, Vector2Int> wrap,
        string motifName)
    {
        this.config = config;
        _densitySnapshot = densitySnapshot;
        _roleGeoConfigs = roleGeoConfigs != null && roleGeoConfigs.Count > 0 ? roleGeoConfigs : null;
        _activePatternType = patternType;
        _genericFillRatio01 = Mathf.Clamp01(genericFillRatio01);
        _resolveProfile = resolveProfile ?? (_ => null);
        _wrap = wrap;
        _territoryMotifName = string.IsNullOrEmpty(motifName) ? "(none)" : motifName;
    }

    /// <summary>
    /// Fills <paramref name="map"/> with the chosen strategy. BudgetedConnected runs to completion
    /// inside this call and returns null; LegacyVoronoi returns its (frame-sliced) routine for the
    /// caller to yield, exactly as CosmicDustGenerator did before the extraction — no extra
    /// coroutine nesting level, so frame timing is unchanged.
    /// </summary>
    public IEnumerator BuildRoutine(
        TerritoryMap map,
        List<Vector2Int> occupied,
        List<RoleVoiceKey> voicesList,
        Vector2Int starCell,
        TerritoryStrategy strategy,
        FillerPlacement fillerMode)
    {
        if (strategy == TerritoryStrategy.BudgetedConnected)
        {
            BuildConnectedTerritory(map, occupied, voicesList, starCell, fillerMode);
            return null;
        }
        return BuildLegacyTerritoryRoutine(map, occupied, voicesList, starCell, fillerMode);
    }

    /// <summary>Synchronous <see cref="BuildRoutine"/> (editor tooling, shadow comparison runs).</summary>
    public void Build(
        TerritoryMap map,
        List<Vector2Int> occupied,
        List<RoleVoiceKey> voicesList,
        Vector2Int starCell,
        TerritoryStrategy strategy,
        FillerPlacement fillerMode)
    {
        var routine = BuildRoutine(map, occupied, voicesList, starCell, strategy, fillerMode);
        if (routine != null) RunEnumeratorSync(routine);
    }

    /// <summary>Geo feature a role grows as (authored override, else pattern/density default).</summary>
    public MazeGeoFeature GetGeoFeature(MusicalRole role, List<RoleVoiceKey> voicesList)
    {
        var idx = BuildRoleIndexByRole(voicesList);
        return ResolveGeoFeature(role, idx.TryGetValue(role, out var i) ? i : 0);
    }

    private float GetWeightNorm01ByVoice(RoleVoiceKey voice) =>
        _densitySnapshot?.GetWeightNorm01ByVoice(voice) ?? 0.5f;

    private float GetWeightNorm01ByRole(MusicalRole role) =>
        _densitySnapshot?.GetWeightNorm01ByRole(role) ?? 0.5f;

    private bool TryGetGeoConfig(MusicalRole role, out MazeRoleGeoConfig config)
    {
        config = null;
        if (_roleGeoConfigs == null) return false;
        for (int i = 0; i < _roleGeoConfigs.Count; i++)
            if (_roleGeoConfigs[i].role == role) { config = _roleGeoConfigs[i]; return true; }
        return false;
    }

    private MazeGeoFeature ResolveGeoFeature(MusicalRole role, int roleIndex)
    {
        if (TryGetGeoConfig(role, out var cfg)) return cfg.feature;

        // Never keyed on WHICH role this is — only pattern type, list order (Tunnels) and the
        // role's note-density rank. Shapes per feature: see MazeGeoFeature / ROLE_SHAPE_AUDIT.md.
        return _activePatternType switch
        {
            MazePatternType.RingChokepoints => MazeGeoFeature.Rings,
            MazePatternType.DrunkenStrokes  => MazeGeoFeature.Archipelago,
            MazePatternType.DiagonalLanes   => MazeGeoFeature.Archipelago,
            // ClearBoxes deliberately has no roleIndex==0 special-case (unlike Tunnels below):
            // Glade actively donates territory to whichever active role has the lowest carve
            // resistance, so auto-selecting it for "whichever role happens to be listed first"
            // silently starved that role regardless of its actual note density. Glade remains
            // available, just opt-in only via an authored MazeRoleGeoConfig entry.
            MazePatternType.Tunnels         => roleIndex == 0 ? MazeGeoFeature.Ridge : DensityRankFeature(role),
            _                               => DensityRankFeature(role),
        };
    }

    private const float DensityFeatureBandHigh = 0.66f;
    private const float DensityFeatureBandLow  = 0.33f;

    // Replaces the old flat "always Continent" catch-all: a role's relative note density (see
    // MotifNoteDensityAnalyzer) picks between a sprawling single territory (busy), a few
    // scattered footholds (typical), or one compact cluster (sparse).
    private MazeGeoFeature DensityRankFeature(MusicalRole role)
    {
        float w = GetWeightNorm01ByRole(role);
        if (w >= DensityFeatureBandHigh) return MazeGeoFeature.Continent;
        if (w <= DensityFeatureBandLow) return MazeGeoFeature.Island;
        return MazeGeoFeature.Archipelago;
    }

    private MazeRoleGeoConfig ResolveGeoConfig(MusicalRole role)
    {
        TryGetGeoConfig(role, out var cfg);
        return cfg;
    }

    // Geo shape (Archipelago/Ridge/etc.) is authored per-ROLE, not per-voice — two voices of the
    // same role (e.g. two Bass variants) share the same shape and roleIndex, but get independently
    // seeded/evicted territories within it (see SelectRoleSeedsWithGeo/PostProcessGeoImprints).
    // This maps each voice's role to its first-appearance index among the distinct roles in
    // voicesList, so existing single-voice-per-role content resolves identically to before.
    private static Dictionary<MusicalRole, int> BuildRoleIndexByRole(List<RoleVoiceKey> voicesList)
    {
        var map = new Dictionary<MusicalRole, int>();
        for (int i = 0; i < voicesList.Count; i++)
        {
            var r = voicesList[i].role;
            if (!map.ContainsKey(r)) map[r] = map.Count;
        }
        return map;
    }

    /// <summary>
    /// The pre-2026-11-30 assignment, writing into <paramref name="map"/> instead of the imprints.
    /// With FillerPlacement.Random the result is the same as before; OutsideCores skips the
    /// up-front stipple and picks filler from territory seams afterwards (F8).
    /// </summary>
    private IEnumerator BuildLegacyTerritoryRoutine(
        TerritoryMap map,
        List<Vector2Int> occupiedAll,
        List<RoleVoiceKey> voicesList,
        Vector2Int starCell,
        FillerPlacement fillerMode)
    {
        var occupied = occupiedAll;
        int fillerTarget = Mathf.Clamp(Mathf.RoundToInt(occupiedAll.Count * _genericFillRatio01), 0, occupiedAll.Count);
        int reservedFloorCount = 0;
        if (fillerMode == FillerPlacement.Random && _genericFillRatio01 > 0f && occupied.Count > 0)
        {
            int preReservationCount = occupied.Count;
            occupied = ReserveUniversalGenericFill(map, occupied);
            reservedFloorCount = preReservationCount - occupied.Count;
        }

        List<RoleVoiceKey> exactVoices = null;
        for (int i = 0; i < voicesList.Count; i++)
            if (TryGetGeoConfig(voicesList[i].role, out var exactCfg) && exactCfg.useExactNoteCount)
                (exactVoices ??= new List<RoleVoiceKey>()).Add(voicesList[i]);

        if (exactVoices != null && exactVoices.Count > 0)
        {
            ClaimExactCountTerritoryAndFillGeneric(map, occupied, exactVoices, starCell, reservedFloorCount);
        }
        else if (voicesList.Count == 1)
        {
            RoleVoiceKey onlyVoice = voicesList[0];
            for (int i = 0; i < occupied.Count; i++)
                map.SetOwner(occupied[i], onlyVoice);
        }
        else
        {
            var (seedCells, seedVoices, actualSeedCount) = SelectRoleSeedsWithGeo(occupied, voicesList, starCell);
            yield return AssignHiddenImprintsByNearestSeedRoutine(map, occupied, seedCells, seedVoices, actualSeedCount);
            PostProcessGeoImprints(map, occupied, seedCells, seedVoices, actualSeedCount, voicesList);
        }

        // OutsideCores: exact-count leftovers already count toward the filler target.
        if (fillerMode == FillerPlacement.OutsideCores)
            PickFillerOutsideCores(map, fillerTarget - map.filler.Count);
    }

    // Exact-count mode: each exact-flagged voice claims exactly round(avgNoteCount * multiplier)
    // cells nearest to a set of greedily-spread seed points, instead of Voronoi-partitioning the
    // whole maze. Every cell left over once all exact voices have claimed their share — including
    // whatever non-exact active roles would otherwise have taken — becomes generic None dust.
    //
    // Two passes, not one: if combined density-driven demand exceeds the shared pool, claiming
    // strictly in exactVoices order would let a voice listed later come up short of even its own
    // authored minCellCount floor. Pass 1 lets every voice claim its floor first, in list order,
    // before any voice's (possibly much larger) multiplier-driven demand can exhaust the pool.
    // Pass 2 then claims each voice's remaining demand from what's left, same as before.
    private void ClaimExactCountTerritoryAndFillGeneric(
        TerritoryMap map,
        List<Vector2Int> occupied,
        List<RoleVoiceKey> exactVoices,
        Vector2Int starCell,
        int reservedFloorCount = 0)
    {
        var unclaimed = new List<Vector2Int>(occupied);
        var counts = new Dictionary<RoleVoiceKey, int>();
        Vector2 gridCenter = ComputeBoundsCenter(occupied);
        // ROLE_SHAPE_AUDIT.md F5: a voice keeps the seeds it picked in pass 1 for pass 2 (fresh
        // pass-2 seeds split it into two blobs), and new seeds keep away from every seed already
        // placed (else every voice seeded at the same far-from-star side: disc, crescent, crescent…).
        var seedsByVoice = new Dictionary<RoleVoiceKey, List<Vector2Int>>();
        var allSeeds = new List<Vector2Int>();

        foreach (var voice in exactVoices) counts[voice] = 0;

        foreach (var voice in exactVoices)
        {
            TryGetGeoConfig(voice.role, out var cfg);
            int floorWant = cfg != null ? Mathf.Min(cfg.minCellCount, unclaimed.Count) : 0;
            if (floorWant <= 0 || unclaimed.Count == 0) continue;

            counts[voice] += ClaimNearestCells(map, voice, cfg, floorWant, unclaimed, gridCenter, starCell, occupied.Count, seedsByVoice, allSeeds);
        }

        foreach (var voice in exactVoices)
        {
            TryGetGeoConfig(voice.role, out var cfg);
            float avgCount = _densitySnapshot?.GetAvgNoteCount(voice) ?? 0f;
            float multiplier = cfg != null ? cfg.notesToCellsMultiplier : 1f;
            int targetCount = Mathf.Clamp(Mathf.RoundToInt(avgCount * multiplier), 0, occupied.Count);
            int remaining = Mathf.Min(Mathf.Max(0, targetCount - counts[voice]), unclaimed.Count);
            if (remaining <= 0 || unclaimed.Count == 0) continue;

            counts[voice] += ClaimNearestCells(map, voice, cfg, remaining, unclaimed, gridCenter, starCell, occupied.Count, seedsByVoice, allSeeds);
        }

        // Shuffle leftover order (kept from the old two-sub-type split; harmless now).
        for (int s = unclaimed.Count - 1; s > 0; s--)
        {
            int r = Random.Range(0, s + 1);
            (unclaimed[s], unclaimed[r]) = (unclaimed[r], unclaimed[s]);
        }
        // One filler type (LEGIBILITY_AUDIT.md A3): every leftover cell is permanent filler.
        for (int i = 0; i < unclaimed.Count; i++)
            map.SetFiller(unclaimed[i]);

        if (GameFlowManager.VerboseLogging)
        {
            string summary = string.Join(", ", counts.Select(kv => $"{kv.Key}={kv.Value}"));
            int totalCells = occupied.Count + reservedFloorCount;
            int totalGray = unclaimed.Count + reservedFloorCount;
            float totalGrayFrac01 = totalCells > 0 ? (float)totalGray / totalCells : 0f;
            Debug.Log($"[MAZE] BuildMazeRoleImprints: exact-count mode, cells={occupied.Count}, claimed=({summary}), " +
                $"generic(None, permanent)={unclaimed.Count}, " +
                $"totalGray={totalGray}/{totalCells} ({totalGrayFrac01:P0}) [reservedFloor={reservedFloorCount}, leftover={unclaimed.Count}]");
        }
    }

    // Shared by both ClaimExactCountTerritoryAndFillGeneric passes: claims up to wantCount cells
    // nearest a freshly-picked seed set for one voice, removes them from unclaimed, and writes
    // their hidden-role imprint. totalOccupiedCount is the pre-claim pool size (not unclaimed.Count,
    // which shrinks across calls) so centerBias density reads consistently in both passes.
    private int ClaimNearestCells(
        TerritoryMap map,
        RoleVoiceKey voice,
        MazeRoleGeoConfig cfg,
        int wantCount,
        List<Vector2Int> unclaimed,
        Vector2 gridCenter,
        Vector2Int starCell,
        int totalOccupiedCount,
        Dictionary<RoleVoiceKey, List<Vector2Int>> seedsByVoice,
        List<Vector2Int> allSeeds)
    {
        if (wantCount <= 0 || unclaimed.Count == 0) return 0;

        if (!seedsByVoice.TryGetValue(voice, out var seeds))
        {
            int seedCount = (cfg != null && cfg.feature == MazeGeoFeature.Archipelago)
                ? Mathf.Clamp(cfg.seedCount, 1, unclaimed.Count)
                : 1;

            var seedPool = unclaimed;
            float density = totalOccupiedCount > 0 ? (float)wantCount / totalOccupiedCount : 0f;
            if (cfg != null && cfg.centerBiasFraction01 > 0f && density >= cfg.centerBiasMinDensity01)
            {
                var byCenterDist = new List<Vector2Int>(unclaimed);
                byCenterDist.Sort((a, b) =>
                    ((Vector2)a - gridCenter).sqrMagnitude.CompareTo(((Vector2)b - gridCenter).sqrMagnitude));
                int keep = Mathf.Clamp(Mathf.RoundToInt(unclaimed.Count * cfg.centerBiasFraction01), seedCount, unclaimed.Count);
                seedPool = byCenterDist.GetRange(0, keep);
            }

            seeds = PickFarthestSeeds(seedPool, starCell, seedCount, allSeeds);
            seedsByVoice[voice] = seeds;
            allSeeds.AddRange(seeds);
        }

        unclaimed.Sort((a, b) => MinSqrDistToAny(a, seeds).CompareTo(MinSqrDistToAny(b, seeds)));

        int claim = Mathf.Min(wantCount, unclaimed.Count);
        for (int i = 0; i < claim; i++)
            map.SetOwner(unclaimed[i], voice);
        unclaimed.RemoveRange(0, claim);
        return claim;
    }

    // Universal filler pre-step: runs before role assignment in every mode (default Voronoi,
    // single-voice, exact-count). Uses the same Fisher-Yates-shuffle-then-take-N idiom as the
    // exact-count leftover split (below) rather than a seed+claim scatter (PickFarthestSeeds/
    // SelectRoleSeedsWithGeo), since those produce contiguous blob territories — the wrong shape
    // for isolated stippled filler cells.
    private List<Vector2Int> ReserveUniversalGenericFill(TerritoryMap map, List<Vector2Int> occupied)
    {
        var pool = new List<Vector2Int>(occupied);
        for (int s = pool.Count - 1; s > 0; s--)
        {
            int r = Random.Range(0, s + 1);
            (pool[s], pool[r]) = (pool[r], pool[s]);
        }

        int fillCount = Mathf.Clamp(Mathf.RoundToInt(occupied.Count * _genericFillRatio01), 0, occupied.Count);
        // One filler type (LEGIBILITY_AUDIT.md A3): every reserved cell is permanent filler.
        for (int i = 0; i < fillCount; i++)
            map.SetFiller(pool[i]);

        var remaining = new List<Vector2Int>(occupied.Count - fillCount);
        for (int i = fillCount; i < pool.Count; i++) remaining.Add(pool[i]);

        if (GameFlowManager.VerboseLogging)
        {
            float fillFrac01 = occupied.Count > 0 ? (float)fillCount / occupied.Count : 0f;
            Debug.Log($"[MAZE] ReserveUniversalGenericFill: reserved={fillCount}/{occupied.Count} ({fillFrac01:P0}) " +
                $"(permanent filler) before role claims, " +
                $"ratio01={_genericFillRatio01:F2}");
        }

        return remaining;
    }

    // Greedy farthest-point seeding scoped to an arbitrary cell pool: first seed is farthest from
    // starCell, each subsequent seed maximizes its minimum distance to seeds already chosen.
    // Mirrors the same idiom used by SelectRoleSeedsWithGeo's fallback pass, just pool-scoped.
    // avoidSeeds: seeds other voices already placed. The first seed then maximizes its minimum
    // distance to the star AND those seeds, and later seeds keep away from them too — so voices
    // spread around the maze instead of all seeding on the same far side.
    private static List<Vector2Int> PickFarthestSeeds(List<Vector2Int> pool, Vector2Int starCell, int seedCount,
                                                      List<Vector2Int> avoidSeeds = null)
    {
        var chosen = new List<Vector2Int>();
        if (pool.Count == 0) return chosen;
        bool avoid = avoidSeeds != null && avoidSeeds.Count > 0;

        int bestIdx = 0;
        float bestDist = -1f;
        for (int i = 0; i < pool.Count; i++)
        {
            float d = (pool[i] - starCell).sqrMagnitude;
            if (avoid) d = Mathf.Min(d, MinSqrDistToAny(pool[i], avoidSeeds));
            if (d > bestDist) { bestDist = d; bestIdx = i; }
        }
        chosen.Add(pool[bestIdx]);

        while (chosen.Count < seedCount && chosen.Count < pool.Count)
        {
            int nextIdx = -1;
            float nextBest = -1f;
            for (int i = 0; i < pool.Count; i++)
            {
                var candidate = pool[i];
                if (chosen.Contains(candidate)) continue;
                float minDist = MinSqrDistToAny(candidate, chosen);
                if (avoid) minDist = Mathf.Min(minDist, MinSqrDistToAny(candidate, avoidSeeds));
                if (minDist > nextBest) { nextBest = minDist; nextIdx = i; }
            }
            if (nextIdx < 0) break;
            chosen.Add(pool[nextIdx]);
        }
        return chosen;
    }

    private static float MinSqrDistToAny(Vector2Int cell, List<Vector2Int> seeds)
    {
        float best = float.MaxValue;
        for (int i = 0; i < seeds.Count; i++)
        {
            float d = (cell - seeds[i]).sqrMagnitude;
            if (d < best) best = d;
        }
        return best;
    }

    private static Vector2 ComputeBoundsCenter(List<Vector2Int> cells)
    {
        if (cells.Count == 0) return Vector2.zero;
        int minX = cells[0].x, maxX = cells[0].x, minY = cells[0].y, maxY = cells[0].y;
        for (int i = 1; i < cells.Count; i++)
        {
            if (cells[i].x < minX) minX = cells[i].x;
            if (cells[i].x > maxX) maxX = cells[i].x;
            if (cells[i].y < minY) minY = cells[i].y;
            if (cells[i].y > maxY) maxY = cells[i].y;
        }
        return new Vector2((minX + maxX) / 2f, (minY + maxY) / 2f);
    }

    // Cells-per-frame budget for the O(occupied cells x seed count) nearest-seed scan below.
    // Seed count scales with active-role count (2-8 seeds per Archipelago role), so with
    // several roles active this loop can be large enough to cause a visible hitch if run
    // as one uninterrupted block — spreading it across frames keeps each frame's slice
    // bounded. Safe to do here specifically because the only caller
    // (BuildMazeRoleImprintsRoutine) awaits this via `yield return` before anything reads
    // the imprints it writes or before the staggered growth reveal coroutine is started —
    // no cell can visually reveal with an unassigned/wrong hidden role as a result.
    private const int kHiddenImprintCellsPerFrame = 400;

    private IEnumerator AssignHiddenImprintsByNearestSeedRoutine(
        TerritoryMap map,
        List<Vector2Int> occupied,
        Vector2Int[] seedCells,
        RoleVoiceKey[] seedVoices,
        int actualSeedCount)
    {
        int sinceYield = 0;
        for (int i = 0; i < occupied.Count; i++)
        {
            Vector2Int gp = occupied[i];

            float best = float.MaxValue;
            int bestSeed = 0;

            for (int s = 0; s < actualSeedCount; s++)
            {
                float d = (gp - seedCells[s]).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    bestSeed = s;
                }
            }

            map.SetOwner(gp, seedVoices[bestSeed]);

            if (++sinceYield >= kHiddenImprintCellsPerFrame)
            {
                sinceYield = 0;
                yield return null;
            }
        }
    }

    // Geo-aware seed selection. Returns an expanded seed list where Archipelago voices appear
    // seedCount times, Ridge voices appear twice, and Ring voices get radius-based positions.
    private (Vector2Int[] seedCells, RoleVoiceKey[] seedVoices, int actualSeedCount) SelectRoleSeedsWithGeo(
        List<Vector2Int> occupied,
        List<RoleVoiceKey> voicesList,
        Vector2Int starCell)
    {
        if (occupied.Count == 0) return (System.Array.Empty<Vector2Int>(), System.Array.Empty<RoleVoiceKey>(), 0);

        var roleIndexByRole = BuildRoleIndexByRole(voicesList);

        int minX = occupied[0].x, maxX = occupied[0].x;
        int minY = occupied[0].y, maxY = occupied[0].y;
        for (int i = 1; i < occupied.Count; i++)
        {
            if (occupied[i].x < minX) minX = occupied[i].x;
            if (occupied[i].x > maxX) maxX = occupied[i].x;
            if (occupied[i].y < minY) minY = occupied[i].y;
            if (occupied[i].y > maxY) maxY = occupied[i].y;
        }

        float maxDistFromStar = 0f;
        for (int i = 0; i < occupied.Count; i++)
        {
            float d = (occupied[i] - starCell).sqrMagnitude;
            if (d > maxDistFromStar) maxDistFromStar = d;
        }
        maxDistFromStar = Mathf.Sqrt(maxDistFromStar);

        // Desired slot count per voice, then interleaved round-robin (not appended as sequential
        // per-voice blocks) so that if occupied.Count ever truncates the list below, every active
        // voice loses slots evenly instead of the last voice in voicesList order losing all of its own.
        //
        // The seed BUDGET itself is a per-ROLE quantity (seedCount/density banding is authored/
        // computed at role granularity), so a role with multiple ByVoice voices (e.g. a 3-voice
        // chord Rhythm part) must not get that budget applied once per voice — that would give it
        // 3x the territory of a single-voice role for the same authored/density-implied budget.
        // Compute the total once per distinct role, then split it as evenly as possible across
        // that role's own voices.
        //
        // The Rings and Ridge passes below follow the same budget (ROLE_SHAPE_AUDIT.md F6/F7):
        // Rings used to seed one wedge per VOICE while totalSlots counted one per ROLE, so with a
        // 3-voice ByVoice Rhythm (Opalite) the `filled < totalSlots` cap left the last-listed
        // voices seedless and the angles were spaced for wedges that never got placed. Ridge used
        // to seed 2 ends per voice.
        var voiceCountByRole = new Dictionary<MusicalRole, int>();
        foreach (var v in voicesList)
            voiceCountByRole[v.role] = voiceCountByRole.TryGetValue(v.role, out var c) ? c + 1 : 1;

        var roleTotals = new Dictionary<MusicalRole, int>();
        var roleVoiceOrdinal = new Dictionary<MusicalRole, int>();
        var desiredCounts = new int[voicesList.Count];
        for (int vi = 0; vi < voicesList.Count; vi++)
        {
            var voice = voicesList[vi];
            int roleIdx = roleIndexByRole[voice.role];

            if (!roleTotals.TryGetValue(voice.role, out int roleTotal))
            {
                MazeGeoFeature feature = ResolveGeoFeature(voice.role, roleIdx);
                MazeRoleGeoConfig cfg = ResolveGeoConfig(voice.role);
                roleTotal = feature switch
                {
                    MazeGeoFeature.Archipelago => cfg != null
                        ? Mathf.Clamp(cfg.seedCount, 2, 8)
                        : Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(2, 8, GetWeightNorm01ByRole(voice.role))), 2, 8),
                    MazeGeoFeature.Ridge => 2,
                    _ => 1,
                };
                roleTotals[voice.role] = roleTotal;
            }

            int voiceCount = voiceCountByRole[voice.role];
            int ordinal = roleVoiceOrdinal.TryGetValue(voice.role, out var o) ? o : 0;
            roleVoiceOrdinal[voice.role] = ordinal + 1;
            desiredCounts[vi] = roleTotal / voiceCount + (ordinal < roleTotal % voiceCount ? 1 : 0);
        }
        int maxCount = desiredCounts.Length > 0 ? desiredCounts.Max() : 0;
        var slotVoices = new List<RoleVoiceKey>();
        for (int round = 0; round < maxCount; round++)
            for (int vi = 0; vi < voicesList.Count; vi++)
                if (round < desiredCounts[vi]) slotVoices.Add(voicesList[vi]);

        int totalSlots = Mathf.Min(slotVoices.Count, occupied.Count);
        var seedCells = new Vector2Int[totalSlots];
        var seedVoices = new RoleVoiceKey[totalSlots];
        var chosen = new HashSet<Vector2Int>();

        // One wedge per ROLE: only the voice holding the role's budget slot (desiredCounts > 0)
        // gets a wedge, exactly like a Continent/Island role's single seed.
        var ringVoices = new List<RoleVoiceKey>();
        for (int vi = 0; vi < voicesList.Count; vi++)
            if (desiredCounts[vi] > 0 &&
                ResolveGeoFeature(voicesList[vi].role, roleIndexByRole[voicesList[vi].role]) == MazeGeoFeature.Rings)
                ringVoices.Add(voicesList[vi]);

        int filled = 0;
        if (ringVoices.Count > 0 && occupied.Count > 0)
        {
            // Rings-pattern mazes don't reliably carve one distinct radius band per active role —
            // on this project's compact grid, cell population collapses into far fewer real bands
            // than there are roles (see CosmicDustMazePatterns.BuildRingChokepoints), so dividing
            // by radius (continuous or by population quantile) has no way to keep roles apart
            // within a shared band: the sort/scan key carries no angular information, and an
            // unstable sort can hand two roles angularly-adjacent cells there. The Euclidean
            // nearest-seed Voronoi then starves whichever one loses that shared sliver. Placing
            // seeds by target ANGLE around the star instead guarantees N roles get N genuinely
            // separated directions, which is what actually drives a fair Voronoi split on a
            // compact map — regardless of how the radial bands happen to fall.
            int ringCount = ringVoices.Count;
            for (int k = 0; k < ringCount && filled < totalSlots; k++)
            {
                float targetAngle = (k + 0.5f) * (Mathf.PI * 2f / ringCount);
                Vector2 targetDir = new Vector2(Mathf.Cos(targetAngle), Mathf.Sin(targetAngle));
                int bestIdx = -1;
                float bestScore = float.NegativeInfinity;
                for (int i = 0; i < occupied.Count; i++)
                {
                    if (chosen.Contains(occupied[i])) continue;
                    Vector2 offset = occupied[i] - starCell;
                    float score = Vector2.Dot(offset, targetDir);
                    if (score > bestScore) { bestScore = score; bestIdx = i; }
                }
                if (bestIdx < 0) continue;
                seedCells[filled] = occupied[bestIdx];
                seedVoices[filled] = ringVoices[k];
                chosen.Add(occupied[bestIdx]);
                filled++;
            }
        }

        // Ridge: a role's two seeds sit at the two ends of the maze's long axis. They're shared
        // across the role's voices (desiredCounts already split the budget of 2), alternating
        // max end / min end per role, so a multi-voice Ridge role doesn't fan out to 2 per voice.
        bool widerX = (maxX - minX) >= (maxY - minY);
        var ridgeEndByRole = new Dictionary<MusicalRole, int>();
        for (int vi = 0; vi < voicesList.Count && filled < totalSlots; vi++)
        {
            if (ResolveGeoFeature(voicesList[vi].role, roleIndexByRole[voicesList[vi].role]) != MazeGeoFeature.Ridge) continue;
            for (int k = 0; k < desiredCounts[vi] && filled < totalSlots; k++)
            {
                var ridgeRole = voicesList[vi].role;
                int pass = ridgeEndByRole.TryGetValue(ridgeRole, out var re) ? re : 0;
                ridgeEndByRole[ridgeRole] = (pass + 1) % 2;
                int bestIdx2 = -1;
                float bestVal = pass == 0 ? float.MinValue : float.MaxValue;
                for (int i = 0; i < occupied.Count; i++)
                {
                    if (chosen.Contains(occupied[i])) continue;
                    float v = widerX ? occupied[i].x : occupied[i].y;
                    if (pass == 0 && v > bestVal) { bestVal = v; bestIdx2 = i; }
                    if (pass == 1 && v < bestVal) { bestVal = v; bestIdx2 = i; }
                }
                if (bestIdx2 < 0) continue;
                seedCells[filled] = occupied[bestIdx2];
                seedVoices[filled] = voicesList[vi];
                chosen.Add(occupied[bestIdx2]);
                filled++;
            }
        }

        for (int s = 0; s < totalSlots && filled < totalSlots; s++)
        {
            RoleVoiceKey slotVoice = slotVoices[s];
            bool alreadyFilledBySpecialPass = false;
            int specialCount = 0;
            for (int f = 0; f < filled; f++)
                if (seedVoices[f].Equals(slotVoice)) specialCount++;
            int slotsBeforeS = 0;
            for (int k = 0; k < s; k++)
                if (slotVoices[k].Equals(slotVoice)) slotsBeforeS++;
            if (slotsBeforeS < specialCount) { alreadyFilledBySpecialPass = true; }
            if (alreadyFilledBySpecialPass) continue;

            int bestIdx3 = -1;
            float bestMinDist = float.MinValue;

            for (int i = 0; i < occupied.Count; i++)
            {
                Vector2Int candidate = occupied[i];
                if (chosen.Contains(candidate)) continue;

                float minDistToChosen;
                if (chosen.Count == 0)
                {
                    minDistToChosen = (candidate - starCell).sqrMagnitude;
                }
                else
                {
                    minDistToChosen = float.MaxValue;
                    foreach (var c in chosen)
                    {
                        float d = (candidate - c).sqrMagnitude;
                        if (d < minDistToChosen) minDistToChosen = d;
                    }
                }

                if (minDistToChosen > bestMinDist) { bestMinDist = minDistToChosen; bestIdx3 = i; }
            }

            if (bestIdx3 < 0) break;
            seedCells[filled] = occupied[bestIdx3];
            seedVoices[filled] = slotVoice;
            chosen.Add(occupied[bestIdx3]);
            filled++;
        }

        string geoSummary = string.Join(", ", System.Linq.Enumerable.Range(0, voicesList.Count)
            .Select(vi => $"{voicesList[vi]}={ResolveGeoFeature(voicesList[vi].role, roleIndexByRole[voicesList[vi].role])}"));
        if (GameFlowManager.VerboseLogging) Debug.Log($"[MAZE] SelectRoleSeedsWithGeo: pattern={_activePatternType}, seeds={filled}, geoFeatures=({geoSummary})");

        return (seedCells, seedVoices, filled);
    }

    private void PostProcessGeoImprints(
        TerritoryMap map,
        List<Vector2Int> occupied,
        Vector2Int[] seedCells,
        RoleVoiceKey[] seedVoices,
        int seedCount,
        List<RoleVoiceKey> voicesList)
    {
        // Every voice's eviction/glade decision below is computed by reading _imprints, but the
        // decision is only ever applied to cells whose ORIGINAL hidden voice equals that voice's
        // own. So no two voices' decisions can ever target the same cell — but if writes were
        // applied immediately, voices processed later in voicesList order would see earlier
        // voices' evictions and could re-evict cells that were just handed to them, leaving the
        // LAST voice in voicesList systematically starved of territory. Deferring every write
        // until all voices have been evaluated against the same pre-loop snapshot removes that
        // order dependency.
        var pendingReassignments = new List<(Vector2Int cell, RoleVoiceKey newVoice)>();
        var roleIndexByRole = BuildRoleIndexByRole(voicesList);

        // Same per-role-budget-then-split rationale as SelectRoleSeedsWithGeo's desiredCounts:
        // a Glade role's clearing count is authored/computed at role granularity, so a multi-voice
        // (ByVoice) role must not give away that many clearings PER voice.
        var voiceCountByRole = new Dictionary<MusicalRole, int>();
        foreach (var v in voicesList)
            voiceCountByRole[v.role] = voiceCountByRole.TryGetValue(v.role, out var c) ? c + 1 : 1;
        var gladeRoleTotals = new Dictionary<MusicalRole, int>();
        var gladeRoleOrdinal = new Dictionary<MusicalRole, int>();

        // Per-voice cluster radius (squared); +inf for voices with no radius cap. Used both for a
        // voice's own eviction and to pick where an evicted cell goes (ROLE_SHAPE_AUDIT.md F4).
        var clusterRadiusSqByVoice = new Dictionary<RoleVoiceKey, float>();
        for (int vi = 0; vi < voicesList.Count; vi++)
        {
            var v = voicesList[vi];
            var f = ResolveGeoFeature(v.role, roleIndexByRole[v.role]);
            if (f == MazeGeoFeature.Island || f == MazeGeoFeature.Archipelago)
            {
                var c = ResolveGeoConfig(v.role);
                float r = c != null ? c.radiusCells : Mathf.Lerp(4f, 9f, GetWeightNorm01ByVoice(v));
                clusterRadiusSqByVoice[v] = r * r;
            }
            else clusterRadiusSqByVoice[v] = float.PositiveInfinity;
        }

        for (int vi = 0; vi < voicesList.Count; vi++)
        {
            RoleVoiceKey voice = voicesList[vi];
            MazeGeoFeature feature = ResolveGeoFeature(voice.role, roleIndexByRole[voice.role]);
            MazeRoleGeoConfig cfg = ResolveGeoConfig(voice.role);

            if (feature == MazeGeoFeature.Island || feature == MazeGeoFeature.Archipelago)
            {
                float radiusSq = clusterRadiusSqByVoice[voice];

                for (int i = 0; i < occupied.Count; i++)
                {
                    Vector2Int gp = occupied[i];
                    if (!map.TryGetOwner(gp, out var geoVoice) || !geoVoice.Equals(voice)) continue;

                    float minOwnSeedDistSq = float.MaxValue;
                    for (int s = 0; s < seedCount; s++)
                        if (seedVoices[s].Equals(voice))
                        {
                            float d = (gp - seedCells[s]).sqrMagnitude;
                            if (d < minOwnSeedDistSq) minOwnSeedDistSq = d;
                        }

                    if (minOwnSeedDistSq <= radiusSq) continue;

                    // Hand the cell to the nearest other seed that can actually hold it: one whose
                    // voice has no radius cap or whose own radius covers the cell. The old "nearest
                    // other seed, any" rule dropped far-flung orphan fragments into capped
                    // neighbours' territory. Plain nearest is the fallback when nothing qualifies.
                    float bestOtherDist = float.MaxValue, bestFitDist = float.MaxValue;
                    int bestOtherSeed = -1, bestFitSeed = -1;
                    for (int s = 0; s < seedCount; s++)
                    {
                        if (seedVoices[s].Equals(voice)) continue;
                        float d = (gp - seedCells[s]).sqrMagnitude;
                        if (d < bestOtherDist) { bestOtherDist = d; bestOtherSeed = s; }
                        float cap = clusterRadiusSqByVoice.TryGetValue(seedVoices[s], out var rsq) ? rsq : float.PositiveInfinity;
                        if (d <= cap && d < bestFitDist) { bestFitDist = d; bestFitSeed = s; }
                    }
                    int target = bestFitSeed >= 0 ? bestFitSeed : bestOtherSeed;
                    if (target >= 0)
                        pendingReassignments.Add((gp, seedVoices[target]));
                }
            }
            else if (feature == MazeGeoFeature.Glade)
            {
                RoleVoiceKey softVoice = voice;
                float softestResistance = float.MaxValue;
                for (int vi2 = 0; vi2 < voicesList.Count; vi2++)
                {
                    // Another voice of the same role isn't "another role": a clearing handed to it
                    // would still be this role's territory (ROLE_SHAPE_AUDIT.md F10).
                    if (voicesList[vi2].role == voice.role) continue;
                    var prof = _resolveProfile(voicesList[vi2]);
                    float r = prof != null ? prof.carveResistance01 : 0.5f;
                    if (r < softestResistance) { softestResistance = r; softVoice = voicesList[vi2]; }
                }

                var territory = new List<Vector2Int>();
                for (int i = 0; i < occupied.Count; i++)
                    if (map.TryGetOwner(occupied[i], out var gladeVoice) && gladeVoice.Equals(voice))
                        territory.Add(occupied[i]);

                if (territory.Count == 0) continue;

                // Glade means yielding territory to another role, so — inverted vs. Island/
                // Archipelago's radius growth — a busy/dominant voice yields LESS (fewer, smaller
                // clearings) while a sparse voice yields more.
                if (!gladeRoleTotals.TryGetValue(voice.role, out int gladeRoleTotal))
                {
                    float gladeRoleWeight = GetWeightNorm01ByRole(voice.role);
                    gladeRoleTotal = cfg != null ? cfg.gladeCount : Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(4, 1, gladeRoleWeight)), 1, 4);
                    gladeRoleTotals[voice.role] = gladeRoleTotal;
                }
                int gladeVoiceCount = voiceCountByRole[voice.role];
                int gladeOrdinal = gladeRoleOrdinal.TryGetValue(voice.role, out var go) ? go : 0;
                gladeRoleOrdinal[voice.role] = gladeOrdinal + 1;
                int gladeCount2 = gladeRoleTotal / gladeVoiceCount + (gladeOrdinal < gladeRoleTotal % gladeVoiceCount ? 1 : 0);

                float gladeWeight = GetWeightNorm01ByVoice(voice);
                float gladeRadius2 = cfg != null ? cfg.gladeRadius : Mathf.Lerp(4f, 2f, gladeWeight);
                float gladeRadiusSq = gladeRadius2 * gladeRadius2;

                for (int g = 0; g < gladeCount2; g++)
                {
                    Vector2Int center = territory[UnityEngine.Random.Range(0, territory.Count)];

                    for (int i = 0; i < territory.Count; i++)
                    {
                        if ((territory[i] - center).sqrMagnitude <= gladeRadiusSq)
                            pendingReassignments.Add((territory[i], softVoice));
                    }
                }
            }
        }

        foreach (var (cell, newVoice) in pendingReassignments)
            map.SetOwner(cell, newVoice);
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

    // Drains a coroutine (and any IEnumerators it yields) in one go.
    public static void RunEnumeratorSync(IEnumerator root)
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
