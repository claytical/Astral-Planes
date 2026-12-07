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
            _trapBubbles.Clear(); // sealed notes of the old maze are gone (TrapPad.cs)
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
        var territoryRoutine = CreateTerritoryPlanner().BuildRoutine(map, occupied, voicesList, starCell, strategy, fillerMode);
        if (territoryRoutine != null) yield return territoryRoutine;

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


    private void ApplyTerritoryMap(TerritoryMap map)
    {
        foreach (var kv in map.owner)
            _imprints.SetHiddenRole(kv.Key, kv.Value.role, kv.Value.voiceIndex);
        foreach (var c in map.filler)
            _imprints.SetHiddenRoleGenericFill(c, config.genericFillTint);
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
