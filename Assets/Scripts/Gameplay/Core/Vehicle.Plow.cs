using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public partial class Vehicle
{
    // Decaying trail: recently-visited cells stay briefly protected from regrowth so backtracking
    // never gets boxed in. Distinct from the keep-clear pocket below, which only protects the
    // vehicle's *current* cell.
    private readonly Queue<Vector2Int> _trailCells = new Queue<Vector2Int>();
    private Vector2Int _lastTrailCell;
    private bool _hasLastTrailCell;

    private void UpdateVehicleTrail(CosmicDustGenerator gen, int ownerId, Vector2Int centerCell)
    {
        if (_hasLastTrailCell && centerCell == _lastTrailCell) return;
        _hasLastTrailCell = true;
        _lastTrailCell = centerCell;

        gen.ClaimVehicleTrailCell(ownerId, centerCell, vehicleConfig.trailDecaySeconds);
        _trailCells.Enqueue(centerCell);

        int maxLength = Mathf.Max(1, vehicleConfig.trailLength);
        while (_trailCells.Count > maxLength)
            gen.ReleaseVehicleTrailCell(ownerId, _trailCells.Dequeue());
    }

    private void RefreshVehicleKeepClearIfNeeded() {
        if (gfm.BridgePending || gfm.GhostCycleInProgress) return;

        // Throttle refresh — collision safety clearance, not a dust design feature
        if (Time.time < _nextVehicleKeepClearRefreshAt) return;
        _nextVehicleKeepClearRefreshAt = Time.time + Mathf.Max(0.02f, vehicleConfig.vehicleKeepClearRefreshSeconds);
        if (gfm == null) return;

        var gen = gfm.dustGenerator;
        var drum = gfm.activeDrumTrack;
        if (gen == null || drum == null) return;

        int ownerId = _id;

        Vector2Int centerCell = drum.WorldToGridPosition(rb.position);
        UpdateVehicleTrail(gen, ownerId, centerCell);

        if (!boosting)
        {
            // Claim just the center cell (radius=0, no force-remove) so dust can never
            // regrow directly under the vehicle, without actively clearing any dust.
            gen.SetVehicleKeepClear(ownerId, centerCell, 0, forceRemoveExisting: false);
            return;
        }

        // While boosting, claim the pocket (prevents regrowth) but don't force-remove existing
        // dust — the plow owns carving with resistance applied. forceRemoveExisting is only
        // used for the one-time spawn rest pocket, not for live carving.
        gen.SetVehicleKeepClear(
            ownerId,
            centerCell,
            Mathf.Max(0, vehicleKeepClearRadiusCells),
            forceRemoveExisting: false
        );
    }
    private IEnumerator Co_CarveSpawnRestPocket()
    {
        yield return null; // one frame so the dust grid exists

        if (gfm == null) yield break;

        var gen = gfm.dustGenerator;

        if (gen == null || drumTrack == null) yield break;

        // Compute which cell we're currently in.
        Vector2 pos = (rb != null) ? rb.position : (Vector2)transform.position;
        Vector2Int centerCell = drumTrack.WorldToGridPosition(pos);

        // Choose a radius that guarantees we are not born overlapping walls.
        int radiusCells = Mathf.Max(0, vehicleConfig.spawnRestPocketRadiusCells);
        if (vehicleConfig.spawnRestPocketAutoRadius)
        {
            float cellWorld = Mathf.Max(0.01f, drumTrack.GetCellWorldSize());
            float rWorld = GetColliderBoundingRadiusWorld();

            // Expand by a small margin so resting contacts don't continuously resolve.
            float rWithMargin = rWorld + (cellWorld * 0.15f);
            radiusCells = Mathf.Max(0, Mathf.CeilToInt(rWithMargin / cellWorld));
        }

        // Carve a small pocket *once*, then release keep-clear so regrowth behaves normally.
        // This creates a "rest" volume without creating a tunnel or permanently preventing regrowth.
        int ownerId = _id;
        gen.SetVehicleKeepClear(
            ownerId,
            centerCell,
            radiusCells,
            forceRemoveExisting: true,
            forceRemoveFadeSeconds: Mathf.Max(0.01f, vehicleConfig.spawnRestPocketFadeSeconds)
        );
        gen.ReleaseVehicleKeepClear(ownerId);
    }

    // Shallow lookahead depth for the scouting preview — deliberately much shorter than the
    // actual plow footprint so it reads as "what's just ahead," not "see the whole maze."
    private const int kScoutingPreviewDepthCells = 2;

    private enum FootprintMode { ScoutingPreview, Carve }

    // Role-energy fuel delta summed over this tick's footprint (DoPlowTick).
    private float _tickCarveFuel;

    // Walks a forward-facing rectangle of grid cells — halfWidthCells wide, from minDepthCells to
    // maxDepthCells deep ahead of the vehicle along `forward` — converting each sampled world
    // position to a grid cell and applying the per-cell logic for `mode` inline. Shared by
    // DoPlowTick (carve) and UpdateScoutingPreview (non-destructive telegraph) so both stay in
    // lockstep if footprint shape ever changes. Takes the mode's per-call state directly
    // (instead of an Action<Vector2Int> callback) so this doesn't allocate a closure every
    // FixedUpdate — this runs once per vehicle per physics tick.
    private void ForEachFootprintCell(
        Vector2 forward, int minDepthCells, int maxDepthCells, int halfWidthCells, float cellSize,
        FootprintMode mode, CosmicDustGenerator gen, bool canCarve, int chipAmount, float fade,
        ref float totalVelocityDrain)
    {
        Vector2 perp = new Vector2(-forward.y, forward.x);
        for (int d = minDepthCells; d <= maxDepthCells; d++)
        {
            for (int s = -halfWidthCells; s <= halfWidthCells; s++)
            {
                Vector2 sampleWorld = rb.position
                    + forward * (d * cellSize)
                    + perp    * (s * cellSize);
                Vector2Int cell = drumTrack.WorldToGridPosition(sampleWorld);

                if (mode == FootprintMode.ScoutingPreview)
                {
                    if (!gen.TryGetCellState(cell, out var previewState) || previewState != DustCellState.Solid) continue;

                    float resistance = gen.GetLiveCarveResistance01(cell);
                    if (resistance <= 0f) continue;
                    if (gen.TryGetDustAt(cell, out var dust) && dust != null)
                        dust.PreviewResistance(resistance);
                    continue;
                }

                if (!gen.TryGetCellState(cell, out var cellState)) continue;
                bool isSolid    = cellState == DustCellState.Solid;
                bool isClearing = cellState == DustCellState.Clearing;
                if (!isSolid && !isClearing) continue;

                float liveRes      = gen.GetLiveCarveResistance01(cell);
                float effectiveRes = liveRes * (1f - Mathf.Clamp01(profile.carveResistanceBypass01));

                // Drag only from dust this ship could actually carve: an uncarveable wall is a wall,
                // not mud (it was braking ships that brushed one, e.g. Sandwave).
                if (profile.carveVelocityDrainPerCell > 0f && gen.CanVehicleChip(cell))
                    totalVelocityDrain = Mathf.Max(totalVelocityDrain, liveRes * profile.carveVelocityDrainPerCell);

                // Carve pressure (docs/audits/ENERGY_AUDIT.md §8): how hard this dust is for this ship. Drives the
                // boost pushback in UpdateMovementAndFuel. Counts Clearing cells too, so the hold
                // lasts while the ship is still chewing through.
                if (gen.CanVehicleChip(cell) && vehicleConfig != null)
                    _carvePressure01 = Mathf.Max(_carvePressure01, vehicleConfig.CarvePressure01(liveRes, profile));

                if (!isSolid) continue;
                if (effectiveRes >= 1f) continue;
                if (!canCarve) continue;
                if (!gen.CanVehicleChip(cell)) continue; // uncarveable: stays a real wall

                gen.SuppressCellColliderForPlow(cell);
                _tickCarveFuel += gen.ChipDustByVehicle(cell, chipAmount, fade, profile.carveResistanceBypass01, profile, vehicleConfig, out var chip);
                ReportCarve(chip);
                _isActivePlow = true;
                _dustResistance01 = Mathf.Max(_dustResistance01, effectiveRes);
            }
        }
    }

    // Non-destructive resistance telegraph: packs upcoming solid cells' core grain by predicted resistance
    // before contact, so route choice is visible instead of discovered by draining fuel. Runs
    // whenever the vehicle isn't boosting — boosting already gives direct carve feedback via
    // DoPlowTick, so showing both would be redundant.
    private void UpdateScoutingPreview()
    {
        if (boosting) return;
        if (gfm == null || gfm.dustGenerator == null || drumTrack == null) return;
        if (gfm.BridgePending || gfm.GhostCycleInProgress) return;

        Vector2 dir = rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity : _lastNonZeroInput;
        if (dir.sqrMagnitude < 0.0001f) return;

        var gen = gfm.dustGenerator;
        float cellSize  = Mathf.Max(0.001f, drumTrack.GetCellWorldSize());
        Vector2 forward = dir.normalized;
        int halfW       = Mathf.Max(0, profile.plowHalfWidthCells);

        float unusedDrain = 0f;
        ForEachFootprintCell(forward, 1, kScoutingPreviewDepthCells, halfW, cellSize,
            FootprintMode.ScoutingPreview, gen, canCarve: false, chipAmount: 0, fade: 0f, ref unusedDrain);
    }

    private void DoPlowTick()
    {
        _plowVelocityDrain = 0f;
        if (gfm == null || gfm.dustGenerator == null || drumTrack == null) return;
        if (gfm.BridgePending || gfm.GhostCycleInProgress) return;
        if (!boosting) return;

        Vector2 vel = rb.linearVelocity;
        var gen = gfm.dustGenerator;
        float cellSize  = Mathf.Max(0.001f, drumTrack.GetCellWorldSize());
        float fade      = Mathf.Max(0.01f, vehicleConfig.plowFadeSeconds);
        int halfW       = Mathf.Max(0, profile.plowHalfWidthCells);
        int depth       = Mathf.Max(0, profile.plowDepthCells);
        int chipAmount  = Mathf.Max(1, profile.plowChipAmount);

        // At speed the plow faces along velocity. Below plowMinSpeed — including a dead stop
        // when wedged in dust — it faces where the player is aiming (live stick, else last aim,
        // else the hull's facing), so charging can always dig the vehicle out.
        bool atSpeed = vel.magnitude >= profile.plowMinSpeed;
        Vector2 forward;
        if (atSpeed)
            forward = vel.normalized;
        else if (_moveInput.sqrMagnitude > 0.0001f)
            forward = _moveInput.normalized;
        else if (_lastNonZeroInput.sqrMagnitude > 0.0001f)
            forward = _lastNonZeroInput;
        else
            forward = transform.up;

        // Charging always carves; drain is still felt at every speed.
        const bool canCarve = true;
        float totalVelocityDrain = 0f;
        _tickCarveFuel = 0f;

        ForEachFootprintCell(forward, 0, depth, halfW, cellSize,
            FootprintMode.Carve, gen, canCarve, chipAmount, fade, ref totalVelocityDrain);

        _plowVelocityDrain = totalVelocityDrain;
        // Role energy: one summed delta per tick so the fuel bar reads it as a single gain/drain.
        ApplyCarveFuel(_tickCarveFuel, EnergySource.PlowCarve);
    }
}
