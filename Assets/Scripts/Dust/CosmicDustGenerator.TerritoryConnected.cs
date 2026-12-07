using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// =========================================================================
//  CosmicDustGenerator.TerritoryConnected — role territory strategies (ROLE_SHAPE_AUDIT.md)
//
//  Since 2026-12-06 the assignment code lives in TerritoryPlanner.cs (pure, shared with editor
//  tooling); this file keeps strategy resolution, the planner factory and the comparison logs.
//  The notes below describe the strategy as implemented there.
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

    // The assignment itself lives in TerritoryPlanner (pure; shared with editor tooling).
    private TerritoryPlanner CreateTerritoryPlanner() => new TerritoryPlanner(
        config, _densitySnapshot, _roleGeoConfigs, _activePatternType, _genericFillRatio01,
        v => _roleDensity.GetResolvedRoleProfile(v), TerritoryWrap, _territoryMotifName);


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
        CreateTerritoryPlanner().Build(shadow, occupied, voicesList, starCell, other, fillerMode);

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

}
