using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public partial class CosmicDustGenerator
{
    private List<MazeRoleGeoConfig> _roleGeoConfigs;
    private MazePatternType _activePatternType = MazePatternType.FullFill;

    // The star cell the current phase maze was built around (ring centre for RingChokepoints).
    // Read by PhaseStar navigation (MazeNavGeometry) — not cleared by ClearMaze, overwritten
    // by the next GenerateMazeForPhaseWithPaths.
    private Vector2Int _lastMazeAnchorCell;
    private bool _hasMazeAnchorCell;

    public bool TryGetMazeAnchorCell(out Vector2Int cell)
    {
        cell = _lastMazeAnchorCell;
        return _hasMazeAnchorCell;
    }
    private DustMotifDensitySnapshot _densitySnapshot;
    private float _genericFillRatio01 = 0f;

    public void ApplyMotifGeoConfig(MotifProfile motif, IReadOnlyList<InstrumentTrack> tracks = null)
    {
        _roleGeoConfigs = motif?.roleGeoConfigs != null && motif.roleGeoConfigs.Count > 0
            ? new List<MazeRoleGeoConfig>(motif.roleGeoConfigs)
            : null;
        _activePatternType = motif?.mazePattern?.patternType ?? MazePatternType.FullFill;
        _motifTerritoryStrategy = motif != null ? motif.territoryStrategy : TerritoryStrategy.Default;
        _motifFillerPlacement   = motif != null ? motif.fillerPlacement : FillerPlacement.Default;
        _territoryMotifName     = motif != null ? motif.name : "(none)";
        // Composed with the maze pattern's own floor (never below it, motif authoring can only add
        // more gray) rather than read from _activeMazePattern — that field is set later in
        // GenerateMazeForPhaseWithPaths, so reading motif.mazePattern directly here avoids any
        // ordering dependency between the two independent call sites.
        float patternFloor = motif?.mazePattern != null ? Mathf.Clamp01(motif.mazePattern.minGenericFillRatio01) : 0f;
        _genericFillRatio01 = Mathf.Max(motif != null ? Mathf.Clamp01(motif.genericFillRatio01) : 0f, patternFloor);
        _densitySnapshot = MotifNoteDensityAnalyzer.Analyze(
            motif,
            tracks,
            config != null ? config.minNotesPerBinPerVoice : 2f,
            config != null ? config.maxNotesPerBinPerVoice : 16f,
            config != null ? config.minBpmForDensity : 80f,
            config != null ? config.maxBpmForDensity : 160f,
            config != null ? config.noteDensityWeight : 1f,
            config != null ? config.bpmDensityWeight : 0f);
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

    private void ClearMaze()
    {
        // Own the "grid is now truly empty" guarantee here rather than relying on callers to
        // have run HardStopRegrowthForBridge first — a coroutine left running past this point
        // (regrow timer, void-grow, commit-regrow) would otherwise materialize a stray cell in
        // the next motif at old coordinates. Safe to call even if HardStopRegrowthForBridge
        // already ran (idempotent: dictionaries already empty, StopCoroutine(null) no-ops).
        CancelAllInFlightDustCoroutines();
        HideAllCarveSeeds();

        // Safety net: no Cosmic Block may survive into a new maze. Normally they already reverted
        // with the departing record (CosmicBlockField) / HardStopRegrowthForBridge.
        ReleaseRoleBlock();
        ResetRecordVault(); // the record's dock/vault belongs to the old maze

        // Claims belong to the maze they were made in. The last Star's keep-clear pocket and the
        // old travel lanes used to survive into the next maze's build, where BuildMazeGrowthFromConfig
        // skips claimed cells: an empty disk / stripe in the new maze. No regrow requests here.
        // (Ship keep-clear pockets and trails are live and stay.)
        _vehicleReservation.ReleaseStarKeepClear(requestRegrow: false);
        _corridorReservation.ReleaseCorridors(requestRegrow: false);

        try
        {
            for (int x = 0; x < _gridState.Width; x++)
            {
                for (int y = 0; y < _gridState.Height; y++)
                {
                    var gp = new Vector2Int(x, y);
                    if (TryGetCellGo(gp, out var go) && go != null)
                        RemoveActiveAt(gp, go);
                }
            }
            _permanentClearCells.Clear();
            _heldRegrowCells.Clear();
        }
        finally
        {
        }
        _imprints?.Clear();
        _registry.ClearAllFlags();
        _gridState.AllSolidCount    = 0;
        _gridState.RegrowingCount   = 0;
        _mazePatternCells = null;
        _carveAccumulator.Clear();
        _roleYieldSpent.Clear();
        _pendingRegrowSource.Clear();
        _pendingRegrowDelay.Clear();
        ResetRoleRegrowth(); // motif begins: every role regrows normally

        if (GameFlowManager.VerboseLogging)
            Debug.Assert(_regrow.InFlightGrowCount == 0,
                "[MAZE] ClearMaze: scheduler coroutine dictionaries not empty after cancellation.");
    }

    private List<(Vector2Int grid, Vector3 world)> BuildMazeGrowthFromConfig(
        MazePatternConfig config,
        Vector2Int starCell,
        HashSet<Vector2Int> reservedCells,
        float? busyness01Override = null)
    {
        return BuildMazeGrowthFromConfig(config, starCell, reservedCells, out _, busyness01Override);
    }

    // Same as above, but also returns the porous-border gap cell groups computed in this same
    // pass (see MazeTopologyService.BuildSolidCells's out-param overload).
    // busyness01Override forces a specific Context.Busyness01 instead of reading the current
    // motif's density snapshot — used by GenerateInterstitialMaze (CosmicDustGenerator.Interstitial.cs)
    // so its blind, role-less path-choice tunnels never inherit stale cross-motif density state.
    private List<(Vector2Int grid, Vector3 world)> BuildMazeGrowthFromConfig(
        MazePatternConfig config,
        Vector2Int starCell,
        HashSet<Vector2Int> reservedCells,
        out List<List<Vector2Int>> gapGroupsOut,
        float? busyness01Override = null)
    {
        config?.Validate();
        if (drums == null) { gapGroupsOut = new List<List<Vector2Int>>(); return new List<(Vector2Int, Vector3)>(); }

        int w = drums.GetSpawnGridWidth();
        int h = drums.GetSpawnGridHeight();
        if (w <= 0 || h <= 0) { gapGroupsOut = new List<List<Vector2Int>>(); return new List<(Vector2Int, Vector3)>(); }

        Func<int, List<Vector2Int>> getDirsByRow = row => GetHexDirections(row);
        Func<int, int, bool> isCellAvailable = (x, y) => drums.IsSpawnCellAvailable(x, y);
        var context = new MazeTopologyService.Context
        {
            Width = w,
            Height = h,
            StarCell = starCell,
            GetHexDirectionsByRow = getDirsByRow,
            IsCellAvailable = isCellAvailable,
            IsBlocked = cell =>
            {
                if ((uint)cell.x >= (uint)w || (uint)cell.y >= (uint)h) return true;
                if (cell == starCell) return true;
                if (!drums.IsSpawnCellAvailable(cell.x, cell.y)) return true;
                if (reservedCells != null && reservedCells.Contains(cell)) return true;
                if (_permanentClearCells != null && _permanentClearCells.Contains(cell)) return true;
                if (IsKeepClearCell(cell)) return true;
                return false;
            },
            NormalizeCell = toroidal ? WrapCell : null,
            Busyness01 = busyness01Override ?? _densitySnapshot?.MotifBusyness01 ?? 0.5f
        };

        var solidCells = _mazeTopologyService.BuildSolidCells(config, context, out gapGroupsOut);
        var growth = new List<(Vector2Int cell, Vector3 world)>(solidCells.Count);
        foreach (var gp in solidCells)
        {
            var world = drums.GridToWorldPosition(gp);
            if (!IsWorldPositionInsideScreen(world)) continue;
            growth.Add((gp, world));
        }

        var filtered = new List<(Vector2Int, Vector3)>(growth.Count);
        for (int i = 0; i < growth.Count; i++)
        {
            var gp = growth[i].cell;
            if (reservedCells != null && reservedCells.Contains(gp)) continue;
            if (_permanentClearCells != null && _permanentClearCells.Contains(gp)) continue;
            if (IsKeepClearCell(gp)) continue;
            filtered.Add((growth[i].cell, growth[i].world));
        }

        return filtered;
    }

    private IEnumerator BuildMazeRoleImprintsRoutine(
        Vector2Int starCell,
        List<(Vector2Int cell, Vector3 world)> cells)
    {
        if (cells == null || cells.Count == 0) yield break;
        if (drums == null) yield break;

        _imprints.EnsureAllocated(cells.Count * 2);

        IReadOnlyList<RoleVoiceKey> voices = (_roleDensity.ActiveVoices != null && _roleDensity.ActiveVoices.Count > 0)
            ? _roleDensity.ActiveVoices
            : new List<RoleVoiceKey>
            {
                MusicalRole.Bass,
                MusicalRole.Harmony,
                MusicalRole.Lead,
                MusicalRole.Groove,
                MusicalRole.Rhythm
            };

        var voicesList = voices is List<RoleVoiceKey> vl ? vl : new List<RoleVoiceKey>(voices);
        if (voicesList.Count == 0)
            yield break;

        foreach (var (gp, _) in cells)
        {
            _imprints[gp] = new DustImprint
            {
                role               = MusicalRole.None,
                hiddenRole         = MusicalRole.None, // set by the Voronoi pass; default(MusicalRole) is Bass
                color              = config.mazeTint,
                carveResistance01  = config.noneCarveResistance01,
                drainResistance01  = config.noneDrainResistance01,
                maxEnergyUnits     = config.noneMaxEnergyUnits,
                healDelay          = 0f
            };
        }

        var occupied = BuildOccupiedCells(cells);

        // Every strategy writes a TerritoryMap; only ApplyTerritoryMap touches the imprints
        // (ROLE_SHAPE_AUDIT.md F3/F8/F11 — lets the comparison log shadow-run the other strategy).
        var strategy   = ResolveTerritoryStrategy();
        var fillerMode = ResolveFillerPlacement();
        var map = new TerritoryMap();
        if (strategy == TerritoryStrategy.BudgetedConnected)
            BuildConnectedTerritory(map, occupied, voicesList, starCell, fillerMode);
        else
            yield return BuildLegacyTerritoryRoutine(map, occupied, voicesList, starCell, fillerMode);

        ApplyTerritoryMap(map);
        ApplyHiddenColorPreview(occupied);

        if (GameFlowManager.VerboseLogging)
        {
            var counts = new Dictionary<RoleVoiceKey, int>();
            foreach (var kv in map.owner)
                counts[kv.Value] = (counts.TryGetValue(kv.Value, out var n) ? n : 0) + 1;
            string summary = string.Join(", ", counts.Select(kv => $"{kv.Key}={kv.Value}"));
            Debug.Log($"[MAZE] BuildMazeRoleImprints: strategy={strategy} filler={fillerMode}, cells={cells.Count}, " +
                      $"hidden voices={map.owner.Count}, filler={map.filler.Count}, distribution=({summary})");
        }

        // Own switch, independent of VerboseLogging (one block per motif maze build).
        if (config != null && config.logTerritoryComparison)
            LogTerritoryComparison(map, strategy, fillerMode, occupied, voicesList, starCell);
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

    private void ApplyTerritoryMap(TerritoryMap map)
    {
        foreach (var kv in map.owner)
            _imprints.SetHiddenRole(kv.Key, kv.Value.role, kv.Value.voiceIndex);
        foreach (var c in map.filler)
            _imprints.SetHiddenRoleGenericFill(c, config.genericFillTint);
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

    // Cosmetic only — leaves imprint.role at MusicalRole.None (and therefore Role/targeting/
    // star-arming) untouched. When config.hideDustColorAtSpawn is false (default), gives each
    // cell a darkened preview of its secret hiddenRole color instead of flat mazeTint, so a
    // motif's dust reads as "roughly what it is" before any carving. Carving still promotes the
    // real Role and full color exactly as today (FinalizeVehicleCarve / PromoteHiddenRole).
    private void ApplyHiddenColorPreview(List<Vector2Int> cells)
    {
        if (config.hideDustColorAtSpawn) return;
        if (cells == null) return;

        float mazeAlpha = config.mazeTint.a;
        float darken = Mathf.Clamp01(config.hiddenRoleColorDarken01);

        for (int i = 0; i < cells.Count; i++)
        {
            var gp = cells[i];
            if (!_imprints.TryGetValue(gp, out var imp) || imp.hiddenRole == MusicalRole.None) continue;

            var profile = _roleDensity.GetResolvedRoleProfile(imp.hiddenRole);
            if (profile == null) continue;

            Color trueColor = profile.GetBaseColor();
            Color preview = Color.Lerp(trueColor, Color.black, darken);
            preview.a = mazeAlpha;

            imp.color = preview;
            _imprints[gp] = imp;
        }
    }

    private static List<Vector2Int> BuildOccupiedCells(List<(Vector2Int cell, Vector3 world)> cells)
    {
        var occupied = new List<Vector2Int>(cells.Count);
        for (int i = 0; i < cells.Count; i++)
            occupied.Add(cells[i].cell);
        return occupied;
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
                    var prof = _roleDensity.GetResolvedRoleProfile(voicesList[vi2]);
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

    // DIAGNOSTIC: one line per maze build (motif and interstitial), always on, tallying why cells
    // were vetoed (spawn-grid occupancy, permanent clear, claims by owner) and how many ended up
    // Solid. Originally for the control-sandbox "only the border grew" report; kept for the
    // 2026-11-25 "interstitial corner empty" report (MAZE_VAULT_AUDIT.md A1).
    private void LogMazeDiag(string phase, Vector2Int starCell, int w, int h, int mazeCount, int preinject,
                             MazePatternConfig patternOverride = null)
    {
        var pattern = patternOverride != null ? patternOverride : _activeMazePattern;
        int solid = 0, spawnOccupied = 0, permClear = 0, keepClear = 0, dustThere = 0, voidGrow = 0;
        var grid = _gfm != null ? _gfm.spawnGrid : null;
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            var c = new Vector2Int(x, y);
            if (HasDustAt(c)) { solid++; dustThere++; }
            if (grid != null && !grid.IsCellAvailable(x, y)) spawnOccupied++;
            if (_permanentClearCells.Contains(c)) permClear++;
            if (IsKeepClearCell(c)) keepClear++;
            if (HasCellFlag(c, CellFlags.VoidGrow)) voidGrow++;
        }
        Debug.Log($"[MAZE:DIAG] {phase} motif='{phaseTransitionManager?.currentMotif?.name}' " +
                  $"pattern='{pattern?.name}' type={pattern?.patternType} grid={w}x{h} star={starCell} " +
                  $"busy={(_densitySnapshot != null ? _densitySnapshot.MotifBusyness01 : -1f):F2} mazeCells={mazeCount} preinject={preinject} " +
                  $"solid={solid} spawnGridOccupied={spawnOccupied} permClear={permClear} keepClear={keepClear} voidGrow={voidGrow} " +
                  $"sandbox={GameFlowManager.SandboxActive} bridge={_gfm?.BridgePending} rootActive={(activeDustRoot != null && activeDustRoot.gameObject.activeInHierarchy)} " +
                  $"claimsByOwner=({DescribeClaimOwners()})");
    }

    private readonly Dictionary<string, int> _claimTallyScratch = new Dictionary<string, int>();

    // keepClear above counts claimed cells; this says whose claims they are (a stale
    // "PhaseStarPocket" or "Corridor" here means a claim outlived its maze).
    private string DescribeClaimOwners()
    {
        if (dustClaims == null) return "none";
        dustClaims.TallyClaimedCellsByOwner(_claimTallyScratch);
        if (_claimTallyScratch.Count == 0) return "none";
        return string.Join(", ", _claimTallyScratch.Select(kv => $"{kv.Key}={kv.Value}"));
    }

    public void ResetMazeGenerationFlag()
    {
        _mazeAlreadyGenerated = false;
    }

    public IEnumerator GenerateMazeForPhaseWithPaths(Vector2Int starCell, IReadOnlyList<Vector2Int> vehicleCells, float totalSpawnDuration = 1.0f, System.Action<List<(Vector2Int, Vector3)>> onBeforeGrowth = null)
    {
        _isBootstrappingMaze = true;
        if (_mazeAlreadyGenerated)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log($"[MAZE] Maze is already generated, skipping.");
            yield break;
        }

        _mazeAlreadyGenerated = true;
        if (drums == null)
        {
            Debug.LogError("[MAZE] No DrumTrack available; cannot build maze.");
            _isBootstrappingMaze = false;
            yield break;
        }

        yield return new WaitUntil(() =>
            drums.HasSpawnGrid() &&
            drums.GetSpawnGridWidth()  > 0 &&
            drums.GetSpawnGridHeight() > 0 &&
            Camera.main != null);

        if (activeDustRoot != null && !activeDustRoot.gameObject.activeSelf)
            activeDustRoot.gameObject.SetActive(true);

        ClearMaze();
        drums.SyncTileWithScreen();
        EnsureCellGrid();
        int w = drums.GetSpawnGridWidth();
        int h = drums.GetSpawnGridHeight();
        if (GameFlowManager.VerboseLogging) Debug.Log($"[MAZE] Maze grid size: {w}x{h}");

        _activeMazePattern = phaseTransitionManager?.currentMotif?.mazePattern;
        _lastMazeAnchorCell = starCell;
        _hasMazeAnchorCell = true;
        var reserved = new HashSet<Vector2Int> { starCell };

        var cellsToFill = new List<(Vector2Int grid, Vector3 world)>();
        onBeforeGrowth?.Invoke(cellsToFill);
        int preinjectCount = cellsToFill.Count;
        for (int pi = 0; pi < preinjectCount; pi++)
            reserved.Add(cellsToFill[pi].grid);

        _permanentClearCells.Add(starCell);
        const int startupVehicleReserveRadiusCells = 2;
        if (vehicleCells != null) {
            for (int i = 0; i < vehicleCells.Count; i++) {
                var v = vehicleCells[i];
                for (int dx = -startupVehicleReserveRadiusCells; dx <= startupVehicleReserveRadiusCells; dx++) {
                    for (int dy = -startupVehicleReserveRadiusCells; dy <= startupVehicleReserveRadiusCells; dy++) {
                        if (dx * dx + dy * dy > startupVehicleReserveRadiusCells * startupVehicleReserveRadiusCells)
                            continue;
                        var gp = new Vector2Int(v.x + dx, v.y + dy);
                        if (!IsInBounds(gp)) continue;
                        reserved.Add(gp);
                        _permanentClearCells.Add(gp);
                    }
                }
            }
        }

        const int starHoleRadiusCells    = 3;
        const int vehicleHoleRadiusCells = 2;

        // The record's vault (RecordDock.cs). Edge/Interior placement comes first and the pattern is
        // laid out around it. PatternAnchor placement is planned after the pattern has computed its
        // walls (nothing has grown yet), so the vault can sit in a room / clearing / ring wall /
        // between lanes / in the rock, and the pattern's cells under it are dropped.
        bool anchorVault  = ResolveVaultPlacement() == VaultPlacement.PatternAnchor;
        bool vaultPlanned = !anchorVault &&
                            PlanRecordVaultForMaze(starCell, vehicleCells, reserved, starHoleRadiusCells, vehicleHoleRadiusCells);

        var mazeResult = BuildMazeGrowthFromConfig(_activeMazePattern, starCell, reserved);
        if (anchorVault)
        {
            var patternSolid = new HashSet<Vector2Int>();
            foreach (var e in mazeResult) patternSolid.Add(e.grid);
            vaultPlanned = PlanRecordVaultForMaze(starCell, vehicleCells, reserved, starHoleRadiusCells,
                                                  vehicleHoleRadiusCells, patternSolid);
        }
        if (vaultPlanned) mazeResult.RemoveAll(e => IsRecordVaultCell(e.grid));
        if (GameFlowManager.VerboseLogging) Debug.Log($"[MAZE] maze cell count={mazeResult.Count} ring cell count={preinjectCount}");
        LogMazeDiag("built", starCell, w, h, mazeResult.Count, preinjectCount);

        _mazePatternCells = new HashSet<Vector2Int>(mazeResult.Count);
        foreach (var (cell, _) in mazeResult)
            _mazePatternCells.Add(cell);

        yield return BuildMazeRoleImprintsRoutine(starCell, mazeResult);

        cellsToFill.AddRange(mazeResult);
        if (vaultPlanned) cellsToFill.RemoveAll(e => IsRecordVaultCell(e.grid));

        // Vault walls and the docked record appear first; the maze then grows in around them.
        BuildPlannedRecordVault();

        float spawnDuration = Mathf.Clamp(totalSpawnDuration, 0.05f, 3.0f);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[MAZE] StaggeredGrowthFitDuration with spawnDuration={spawnDuration}");
        if (_spawnRoutine != null) {
            StopCoroutine(_spawnRoutine);
            _spawnRoutine = null;
        }
        for (int s = cellsToFill.Count - 1; s > 0; s--)
        {
            int r = Random.Range(0, s + 1);
            var tmp = cellsToFill[s];
            cellsToFill[s] = cellsToFill[r];
            cellsToFill[r] = tmp;
        }
        _spawnRoutine = StartCoroutine(StaggeredGrowthFitDuration(cellsToFill, spawnDuration));
        yield return _spawnRoutine;
        EnterRuntimeVoidOnlyDustCreationMode();
        _spawnRoutine = null;
        LogMazeDiag("grown", starCell, w, h, mazeResult.Count, preinjectCount);

        CarvePermanentDisk(starCell, starHoleRadiusCells);
        if (vehicleCells != null)
        {
            foreach (var vehCell in vehicleCells)
                CarvePermanentDisk(vehCell, vehicleHoleRadiusCells);
        }
        _isBootstrappingMaze = false;
    }

}
