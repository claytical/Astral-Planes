using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What one vehicle chip did, for presentation (see CosmicDustGenerator.ChipDustByVehicle).</summary>
public struct VehicleChipResult
{
    public int   unitsRemoved; // dust energy units chipped this call (0 = nothing carved)
    public bool  broke;        // the cell hit zero and was carved out
    public Color color;        // dust colour as the player sees it (role base colour, undrained)
}

public partial class CosmicDustGenerator
{
    public void OnDustVisualFadedOut(CosmicDust dust)
    {
        if (dust == null) return;

        SetDustCollision(dust, false);
        Vector2Int gp = default;
        bool have = _registry.GoToCell.TryGetValue(dust.gameObject, out gp);
        if (!have && drums != null)
        {
            gp = drums.WorldToGridPosition(dust.transform.position);
            have = IsInBounds(gp);
        }

        if (have)
        {
            if (TryGetCellState(gp, out var st) && st == DustCellState.Clearing)
                SetCellState(gp, DustCellState.Empty);
        }
        dust.FinalizeClearedVisuals();
    }

    private GameObject GetOrCreateCellGO(Vector2Int gp)
    {
        EnsureCellGrid();
        if (!IsInBounds(gp)) return null;
        Transform root = activeDustRoot != null ? activeDustRoot : transform;

        if (root != null && !root.gameObject.activeSelf)
            root.gameObject.SetActive(true);

        var existing = _gridState.CellGo[gp.x, gp.y];
        if (existing != null)
        {
            if (!existing.activeSelf)
                existing.SetActive(true);

            // Pooled GOs live forever, but the grid↔world mapping can change between mazes
            // (SyncTileWithScreen). Re-seat on reuse so the collider sits on its logical cell.
            if (drums != null)
            {
                Vector3 want = drums.GridToWorldPosition(gp);
                if (((Vector2)(existing.transform.position - want)).sqrMagnitude > 1e-6f)
                {
                    existing.transform.position = want;
                    var reused = _gridState.CellDust[gp.x, gp.y];
                    if (reused != null)
                        reused.SetCellSizeDrivenScale(Mathf.Max(0.001f, drums.GetCellWorldSize()), LookCfg.dustFootprintMul, cellClearanceWorld);
                }
            }
            return existing;
        }
        if (dustPrefab == null) return null;

        var go = Instantiate(dustPrefab, drums != null ? drums.GridToWorldPosition(gp) : Vector3.zero, Quaternion.identity, root);
        go.name = $"Cosmic Dust ({gp.x},{gp.y})";

        var dust = go.GetComponent<CosmicDust>();
        if (dust != null)
        {
            dust.SetTrackBundle(this, drums);
            dust.SetCellSizeDrivenScale(Mathf.Max(0.001f, drums.GetCellWorldSize()), LookCfg.dustFootprintMul, cellClearanceWorld);
            dust.HideVisualsInstant();
            SetDustCollision(dust, false);
        }

        _gridState.CellGo[gp.x, gp.y] = go;
        _gridState.CellDust[gp.x, gp.y] = dust;
        _registry.GoToCell[go] = gp;
        SetCellState(gp, DustCellState.Empty);

        return go;
    }

    public void CarveDustByVehicle(Vector2Int cell, float fadeSeconds, ShipMusicalProfile shipProfile = null)
    {
        if (!IsInBounds(cell)) return;
        if (IsUnbreakable(cell)) return; // bypass-proof (interstitial wall / Cosmic Block): no ship carveResistanceBypass01 can defeat this
        if (!TryGetCellState(cell, out var st) || st != DustCellState.Solid) return;

        var cellDust = _gridState.CellDust?[cell.x, cell.y];
        if (cellDust != null) SetDustCollision(cellDust, false);

        FinalizeVehicleCarve(cell, fadeSeconds, shipProfile);
    }

    // False for bypass-proof dust ChipDustByVehicle will always refuse — the plow must not
    // suppress those colliders, or the vehicle slides into a cell it can never carve out of.
    public bool CanVehicleChip(Vector2Int cell) => IsInBounds(cell) && !IsUnbreakable(cell);

    // Role cells already carved once since the maze grew: they no longer pay fresh-dust fuel
    // (stops carve→regrow farming; regrown bud/flower cells are spent). Cleared in ClearMaze.
    private readonly HashSet<Vector2Int> _roleYieldSpent = new();

    /// <summary>
    /// One chip application by a vehicle. Returns the fuel delta for the vehicle (docs/audits/ENERGY_AUDIT.md §7–8):
    /// nothing until the cell breaks; then −carve cost (× carve pressure for this ship) + fresh-dust yield
    /// when a never-carved role cell breaks. 0 when energyCfg is null or role energy is off.
    /// </summary>
    public float ChipDustByVehicle(Vector2Int cell, int energyAmount, float fadeSeconds, float resistanceBypass01 = 0f,
        ShipMusicalProfile shipProfile = null, VehicleConfig energyCfg = null)
        => ChipDustByVehicle(cell, energyAmount, fadeSeconds, resistanceBypass01, shipProfile, energyCfg, out _);

    /// <summary>
    /// Same as the overload above, also reporting what the chip did for presentation (the ship's
    /// carve-tinted trail + carve spray, Vehicle.CarveTrail.cs). result.unitsRemoved == 0 = nothing carved.
    /// </summary>
    public float ChipDustByVehicle(Vector2Int cell, int energyAmount, float fadeSeconds, float resistanceBypass01,
        ShipMusicalProfile shipProfile, VehicleConfig energyCfg, out VehicleChipResult result)
    {
        result = default;
        if (!IsInBounds(cell)) return 0f;
        if (IsUnbreakable(cell)) return 0f; // bypass-proof (interstitial wall / Cosmic Block): no ship carveResistanceBypass01 can defeat this
        if (!TryGetCellState(cell, out var st) || st != DustCellState.Solid) return 0f;

        var cellGo = _gridState.CellGo?[cell.x, cell.y];
        // Orphans (playtest 12-12: a sealed note never opened however long the ship boosted in):
        // a Solid cell with no dust behind it, or dust already at 0 units, can never be chipped
        // and stays a wall forever. A ship carving it breaks it instead.
        if (cellGo == null || !cellGo.TryGetComponent<CosmicDust>(out var dust) || dust == null)
        {
            Debug.LogWarning($"[DUST:ORPHAN] cell={cell} reason={(cellGo == null ? "noGo" : "noDust")} → cleared by vehicle carve");
            ClearCell(cell, DustClearMode.FadeAndHide, fadeSeconds, scheduleRegrow: true, source: DustClearSource.VehiclePlow);
            result.broke = true;
            return 0f;
        }
        if (dust.currentEnergyUnits <= 0)
        {
            Debug.LogWarning($"[DUST:ORPHAN] cell={cell} reason=zeroUnits max={dust.maxEnergyUnits} role={dust.Role} " +
                             $"pad={HasCellFlag(cell, CellFlags.VoidGrow)} → finalized by vehicle carve", dust);
            _carveAccumulator.Remove(cell);
            result.broke = true;
            FinalizeVehicleCarve(cell, fadeSeconds, shipProfile);
            return 0f;
        }

        var resistProfile = ResolveResistanceProfile(cell, dust.Role, "ChipByVehicle");
        float effectiveResistance = resistProfile.carveResistance01 * (1f - Mathf.Clamp01(resistanceBypass01));
        float resistMul = 1f - effectiveResistance;

        _carveAccumulator.TryGetValue(cell, out float acc);
        acc += energyAmount * resistMul;
        int effectiveChip = Mathf.FloorToInt(acc);
        _carveAccumulator[cell] = acc - effectiveChip;
        if (effectiveChip <= 0) return 0f;

        // Colour before chipping: ChipEnergy lerps the tint toward gray.
        Color carveColor = ResolveCarveColor(cell, dust);
        int removed = dust.ChipEnergy(effectiveChip);
        if (removed <= 0) return 0f;
        result.unitsRemoved = removed;
        result.color        = carveColor;
        result.broke        = dust.currentEnergyUnits <= 0;

        float fuelDelta = 0f;

        if (dust.currentEnergyUnits <= 0)
        {
            _carveAccumulator.Remove(cell);
            if (energyCfg != null)
                fuelDelta -= energyCfg.CarveCellFuelCost(energyCfg.CarvePressure01(resistProfile.carveResistance01, shipProfile));
            // Read the role before FinalizeVehicleCarve promotes/restores the imprint.
            if (energyCfg != null && GetProspectiveRegrowRole(cell) != MusicalRole.None && _roleYieldSpent.Add(cell))
                fuelDelta += energyCfg.FreshDustYield(resistProfile.carveResistance01);
            FinalizeVehicleCarve(cell, fadeSeconds, shipProfile);
        }
        return fuelDelta;
    }

    /// <summary>
    /// The colour a player sees for this dust while carving it: the role's true (undrained) base
    /// colour when the cell has or will reveal a role, else the dust's own rest tint (filler/maze).
    /// Shared by the carve explosion (FinalizeVehicleCarve) and the ship's carve trail.
    /// </summary>
    private Color ResolveCarveColor(Vector2Int cell, CosmicDust dust)
    {
        MusicalRole role = GetProspectiveRegrowRole(cell);
        if (role != MusicalRole.None)
        {
            var rp = _roleDensity.GetResolvedRoleProfile(role);
            if (rp != null) { var c = rp.GetBaseColor(); c.a = 1f; return c; }
        }
        if (dust != null) { var c = dust.RestTintRaw; c.a = 1f; return c; }
        return Color.white;
    }

    private void FinalizeVehicleCarve(Vector2Int cell, float fadeSeconds, ShipMusicalProfile shipProfile = null)
    {
        // dust.CurrentTint has usually been lerped toward gray by prior ChipEnergy calls
        // (see CosmicDust.Energy.cs) by the time this fires — capture the role's true,
        // undrained color for the explosion burst instead, mirroring how the tentacle-zap
        // path captures its tint before draining (PhaseStarDustAffect.TentacleLifecycle.cs).
        // Must use GetProspectiveRegrowRole, not dust.Role: a cell showing its darkened
        // hidden-role preview (StaggeredGrowthFitDuration's "gray start" branch) still has
        // dust.Role == None until this carve promotes it — dust.Role alone can't see the
        // color the player is actually looking at for an as-yet-unrevealed cell.
        Color? explosionTint = null;
        MusicalRole prospectiveRole = GetProspectiveRegrowRole(cell);
        MusicalRoleProfile roleProfile = null;
        if (prospectiveRole != MusicalRole.None)
        {
            roleProfile = _roleDensity.GetResolvedRoleProfile(prospectiveRole);
            if (roleProfile != null) explosionTint = roleProfile.GetBaseColor();
        }
        // Drum intensity throttle: every vehicle carve (filler/None dust included) pumps energy.
        _carveEnergy.Register(DrumIntensityTuning.CarveWeight(roleProfile, prospectiveRole));

        _colliderSuppression.ClearSuppression(cell);
        _imprints.EnsureAllocated();
        if (!_imprints.RestoreVoronoiImprint(cell))
            _imprints.PromoteHiddenRole(cell);

        SetCellFlag(cell, CellFlags.PlayerCarved);
        TutorialEvents.RaiseCellCarvedByVehicle();
        TutorialEvents.RaiseRoleCellCarvedByVehicle(prospectiveRole);

        bool wasVoidCell = ClearCellFlag(cell, CellFlags.VoidGrow);
        if (wasVoidCell) _imprints.Remove(cell);

        CarveCell(cell, fadeSeconds, scheduleRegrow: true, source: DustClearSource.VehiclePlow, runPreExplode: true, explosionTintOverride: explosionTint);
    }

    /// <summary>
    /// Regrow delay is one constant: CosmicDustGeneratorConfig.regrowDelaySeconds, for every role,
    /// cell and clear source. An explicit per-call override (>= 0) still wins, but no caller
    /// passes one today — it's kept as an internal hook for the composition-based regrowth
    /// overhaul (docs/audits/DUST_LIFECYCLE_AUDIT.md).
    ///
    /// Removed 2026-11-25: MusicalRoleProfile.regrowthDelay (per-role speed), the maze pattern's
    /// DustTimingParams.regrowDelay (role-less cells), density easing (up to 2.5x slower when
    /// crowded) and the regrow-speed colour preview.
    /// </summary>
    private float ResolveRegrowDelay(Vector2Int cell, float explicitOverride)
    {
        if (explicitOverride >= 0f)
            return explicitOverride;
        return Mathf.Max(0f, config.regrowDelaySeconds);
    }

    /// <summary>
    /// Cheap pre-commit guess of the role a cell will regrow as: imprint role, else hidden
    /// Voronoi role, else None (gray). Commit-time ResolveRegrowRole stays authoritative.
    /// </summary>
    /// <summary>
    /// The role a solid cell belongs to as the player sees it: its live role, else the role its
    /// imprint will reveal (an unrevealed cell shows a darkened preview of that role while
    /// dust.Role is still None). None for filler / role-less dust.
    /// </summary>
    public MusicalRole GetCellShownRole(Vector2Int gp)
    {
        if (TryGetDustAt(gp, out var dust) && dust != null && dust.Role != MusicalRole.None) return dust.Role;
        return GetProspectiveRegrowRole(gp);
    }

    private MusicalRole GetProspectiveRegrowRole(Vector2Int gp)
    {
        if (_imprints != null && _imprints.TryGetValue(gp, out var imp))
        {
            if (imp.role != MusicalRole.None) return imp.role;
            if (imp.hiddenRole != MusicalRole.None) return imp.hiddenRole;
        }
        return MusicalRole.None;
    }

    public void BeginSlowFadeAllDust(float durationSeconds)
    {
        if (_gridState.CellState == null || _gridState.CellGo == null || _gridState.Width <= 0 || _gridState.Height <= 0) return;

        for (int x = 0; x < _gridState.Width; x++)
        for (int y = 0; y < _gridState.Height; y++)
        {
            if (_gridState.CellState[x, y] != DustCellState.Solid) continue;
            var go = _gridState.CellGo[x, y];
            if (go == null) continue;
            float delay = Random.Range(0f, durationSeconds * 0.75f);
            StartCoroutine(DelayedFadeCell(new Vector2Int(x, y), delay));
        }
    }

    /// <summary>
    /// Fades every still-solid cell immediately (no stagger). Safety net at record spin-off so
    /// nothing from BeginSlowFadeAllDust's stagger outlives the record's exit; pending
    /// DelayedFadeCell coroutines no-op once their cell is no longer Solid.
    /// </summary>
    public void FadeOutRemainingSolidDust(float fadeSeconds)
    {
        if (_gridState.CellState == null || _gridState.CellGo == null || _gridState.Width <= 0 || _gridState.Height <= 0) return;

        for (int x = 0; x < _gridState.Width; x++)
        for (int y = 0; y < _gridState.Height; y++)
        {
            if (_gridState.CellState[x, y] != DustCellState.Solid) continue;
            if (_gridState.CellGo[x, y] == null) continue;
            ClearCell(new Vector2Int(x, y), DustClearMode.FadeAndHide, fadeSeconds: fadeSeconds, scheduleRegrow: false);
        }
    }

    private IEnumerator DelayedFadeCell(Vector2Int gp, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        if (_gridState.CellState == null || _gridState.CellState[gp.x, gp.y] != DustCellState.Solid) yield break;
        ClearCell(gp, DustClearMode.FadeAndHide, fadeSeconds: 0.5f, scheduleRegrow: false);
    }

    // Sibling of BeginSlowFadeAllDust, but pulses every currently-solid cell's displayed
    // tint through a rainbow hue-cycle instead of fading it out — used by Wisp.Consume()
    // so the whole maze reacts visually, not just the wisp itself. Deliberately no
    // per-cell stagger (unlike the fade above): the maze should read as pulsing in
    // unison. Iterates the raw grid rather than GetColoredDustCells, since that helper
    // filters to Role != MusicalRole.None and would skip every wall in a blind
    // path-choice maze (built with role = MusicalRole.None) — exactly the cells that
    // need to pulse here.
    public void BeginRainbowPulseAllDust(float durationSeconds, float hueCyclesPerSecond, float saturation, float value)
    {
        if (_gridState.CellState == null || _gridState.CellGo == null || _gridState.Width <= 0 || _gridState.Height <= 0) return;
        PauseInterstitialScore(durationSeconds); // score reactions share the tint lane

        for (int x = 0; x < _gridState.Width; x++)
        for (int y = 0; y < _gridState.Height; y++)
        {
            if (_gridState.CellState[x, y] != DustCellState.Solid) continue;
            var go = _gridState.CellGo[x, y];
            if (go == null) continue;
            var dust = go.GetComponent<CosmicDust>();
            dust?.BeginRainbowPulse(durationSeconds, hueCyclesPerSecond, saturation, value);
        }
    }

    private void RequestRegrowCellAt(Vector2Int gridPos, float delaySeconds = -1f, bool refreshIfPending = false)
    {
        if (_regrowthSuppressed)
            return;
        if (!IsInBounds(gridPos)) {
            _regrow.CancelRegrow(gridPos);
            return;
        }

        // Held by a DiscoveryTrackNode's energy economy: only ReleaseHeldCells may schedule regrow
        // (it removes the cell from the set before requesting).
        if (_heldRegrowCells.Contains(gridPos))
            return;

        // Role lifecycle gate (CosmicDustGenerator.RoleRegrowth.cs): once a role's discovery is
        // harvested, and while it is walled, its cleared cells stay empty — whatever cleared them.
        if (IsRegrowthSuspended(gridPos))
        {
            _regrow.CancelRegrow(gridPos);
            return;
        }

        // Generic filler (None) dust is permanent once cleared — carving it is progress that
        // holds for the rest of the motif. ClearMaze()'s _permanentClearCells.Clear() lifts this
        // at the next motif's maze generation.
        if (_imprints != null && _imprints.TryGetValue(gridPos, out var fillImp)
            && fillImp.hiddenRoleIsGenericFill)
        {
            _permanentClearCells.Add(gridPos);
            _regrow.CancelRegrow(gridPos);
            return;
        }

        bool shouldSchedule = !_permanentClearCells.Contains(gridPos);

        if (shouldSchedule && HasDustAt(gridPos))
            shouldSchedule = false;

        if (shouldSchedule && (_imprints == null || !_imprints.ContainsKey(gridPos)))
            shouldSchedule = false;

        if (!shouldSchedule)
            return;

        // Regrow only what Stars need (RoleRegrowth.cs): a carve beyond the food this role's
        // Stars still need stays open for the motif.
        if (KeepCarveOpenAsSurplus(gridPos))
        {
            _regrow.CancelRegrow(gridPos);
            return;
        }

        float delay;
        if (delaySeconds >= 0f)
        {
            delay = delaySeconds;
            _pendingRegrowDelay[gridPos] = delaySeconds;
        }
        else if (_pendingRegrowDelay.TryGetValue(gridPos, out var remembered))
        {
            // Refresh after a keep-clear release: keep this cycle's authored delay.
            delay = remembered;
        }
        else
        {
            // No authored delay on record: resolve it the same way a clear would.
            delay = ResolveRegrowDelay(gridPos, -1f);
            _pendingRegrowDelay[gridPos] = delay;
        }

        _regrow.RequestRegrowCellAt(gridPos, delay, refreshIfPending);
        TryShowCarveSeed(gridPos, delay);
    }

    /// <summary>Claims / moves this Star's own keep-clear pocket (one per Star, keyed by <paramref name="owner"/>).</summary>
    public void SetStarKeepClear(Object owner, Vector2Int centerCell, int radiusCells, bool forceRemoveExisting)
    {
        if (owner == null) return;
        _vehicleReservation.SetStarKeepClear(owner, centerCell, radiusCells, forceRemoveExisting);
    }

    /// <summary>The Star is gone: drop its keep-clear pocket (its cells may regrow).</summary>
    public void ReleaseStarKeepClear(Object owner)
    {
        if (owner is null) return; // a destroyed owner still releases its pocket
        _vehicleReservation.ReleaseStarKeepClear(owner, requestRegrow: true);
    }

    private void CarvePermanentDisk(Vector2Int center, int radiusCells)
    {
        if (drums == null) return;

        int w = drums.GetSpawnGridWidth();
        int h = drums.GetSpawnGridHeight();

        var cells = new HashSet<Vector2Int>();
        DustGridMath.FillDisk(cells, center, radiusCells, w, h);
        foreach (var gp in cells)
            DespawnDustAtAndMarkPermanent(gp);
    }
}
