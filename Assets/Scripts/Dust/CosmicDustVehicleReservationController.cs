using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Orchestrates vehicle and PhaseStar keep-clear footprints: diffs a disk of cells against
/// a <see cref="ClaimedFootprint"/> per vehicle (diffed into DustClaimManager), and requests
/// regrow on released cells (optionally force-clearing newly claimed ones). The exclusion map
/// itself stays pure data per its own doc comment; this controller owns the orchestration around it.
/// </summary>
public interface IVehicleReservationHost : IDustReservationHost
{
    bool HasDustAt(Vector2Int cell);
    void CarveDustByVehicle(Vector2Int cell, float fadeSeconds);
    GameObject GetCellGo(Vector2Int cell);
    void ClearCell(Vector2Int cell, DustClearMode mode, float fadeSeconds, bool scheduleRegrow);
}

public sealed class CosmicDustVehicleReservationController
{
    private readonly Dictionary<int, ClaimedFootprint> _vehicleFootprints = new Dictionary<int, ClaimedFootprint>();
    // One keep-clear pocket per Star (keyed by the owning component). A single shared pocket used to be
    // overwritten by every Star's tick, so with 2+ Stars it jumped between them and dust regrew
    // around whichever Star didn't own it at that instant (STAR_NODE_MOTION_AUDIT S11).
    private readonly Dictionary<UnityEngine.Object, ClaimedFootprint> _starPockets = new Dictionary<UnityEngine.Object, ClaimedFootprint>();
    private int _starPocketSerial;
    private readonly IVehicleReservationHost _host;

    private readonly List<Vector2Int> _tmpReleased = new List<Vector2Int>(512);
    private readonly List<Vector2Int> _tmpClaimed = new List<Vector2Int>(512);
    private readonly List<Vector2Int> _reservedVehicleCells = new List<Vector2Int>(64);

    // Scratch footprint (the exclusion map copies it, so one set can be reused) and cached
    // claim-owner keys: keep-clear refreshes run every ~0.1s per ship / 0.15s per star.
    private readonly HashSet<Vector2Int> _nextFootprint = new HashSet<Vector2Int>();
    private readonly Dictionary<int, string> _vehicleOwnerKeys = new Dictionary<int, string>();
    private readonly Dictionary<int, string> _trailOwnerKeys = new Dictionary<int, string>();

    private string VehicleOwnerKey(int ownerId)
    {
        if (!_vehicleOwnerKeys.TryGetValue(ownerId, out var key))
            _vehicleOwnerKeys[ownerId] = key = $"Vehicle#{ownerId}";
        return key;
    }

    private string TrailOwnerKey(int ownerId)
    {
        if (!_trailOwnerKeys.TryGetValue(ownerId, out var key))
            _trailOwnerKeys[ownerId] = key = $"VehicleTrail#{ownerId}";
        return key;
    }

    public CosmicDustVehicleReservationController(IVehicleReservationHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    private ClaimedFootprint VehicleFootprint(int ownerId)
    {
        if (!_vehicleFootprints.TryGetValue(ownerId, out var fp))
            _vehicleFootprints[ownerId] = fp = new ClaimedFootprint(VehicleOwnerKey(ownerId), DustClaimType.KeepClear);
        return fp;
    }

    public void SetVehicleKeepClear(int ownerId, Vector2Int centerCell, int radiusCells, bool forceRemoveExisting, float forceRemoveFadeSeconds = 0.20f)
    {
        int w = _host.GridWidth;
        int h = _host.GridHeight;
        if (w <= 0 || h <= 0) return;

        centerCell.x = Mathf.Clamp(centerCell.x, 0, w - 1);
        centerCell.y = Mathf.Clamp(centerCell.y, 0, h - 1);

        int r = Mathf.Max(0, radiusCells);

        // Build new footprint (disk).
        var next = _nextFootprint;
        next.Clear();
        DustGridMath.FillDisk(next, centerCell, r, w, h);

        // DustClaimManager is the authority for keep-clear vetoes; the footprint diffs into it.
        VehicleFootprint(ownerId).Set(next, _host.Claims, _tmpReleased, _tmpClaimed);

        // Released: allow regrow.
        for (int i = 0; i < _tmpReleased.Count; i++)
        {
            var cell = _tmpReleased[i];
            if (_host.IsPermanentClearCell(cell)) continue;
            _host.RequestRegrowCellAt(cell);
        }

        // Claimed: optionally force-remove dust for legibility (boosting behavior).
        if (forceRemoveExisting)
        {
            float fade = Mathf.Max(0.01f, forceRemoveFadeSeconds);

            for (int i = 0; i < _tmpClaimed.Count; i++)
            {
                var cell = _tmpClaimed[i];
                if (_host.IsPermanentClearCell(cell)) continue;

                if (_host.HasDustAt(cell))
                {
                    // This path handles visual fade + authoritative state.
                    _host.CarveDustByVehicle(cell, fade);
                }

                // Ensure a regrow attempt exists (it will self-delay while the keep-clear claim is active).
                _host.RequestRegrowCellAt(cell);
            }
        }
    }

    public void ReleaseVehicleKeepClear(int ownerId)
    {
        _tmpReleased.Clear();
        if (_vehicleFootprints.TryGetValue(ownerId, out var fp))
        {
            fp.Release(_host.Claims, _tmpReleased);
            _vehicleFootprints.Remove(ownerId);
        }

        for (int i = 0; i < _tmpReleased.Count; i++)
        {
            var cell = _tmpReleased[i];
            if (_host.IsPermanentClearCell(cell)) continue;
            _host.RequestRegrowCellAt(cell);
        }
    }

    private ClaimedFootprint StarPocket(UnityEngine.Object owner)
    {
        if (!_starPockets.TryGetValue(owner, out var fp))
            _starPockets[owner] = fp = new ClaimedFootprint($"PhaseStarPocket#{++_starPocketSerial}", DustClaimType.KeepClear);
        return fp;
    }

    /// <summary>
    /// True when every claim on <paramref name="cell"/> is a Star keep-clear pocket and each of those
    /// pockets' owners passes <paramref name="accepts"/>. Any other claim (a ship's pocket, a note,
    /// a corridor) or a refusing Star → false. Used to let a Star's own food regrow in its pocket.
    /// </summary>
    public bool IsClaimedOnlyByStarPocketsAccepting(Vector2Int cell, System.Func<UnityEngine.Object, bool> accepts)
    {
        var claims = _host.Claims;
        if (claims == null || accepts == null) return false;
        int pockets = 0;
        foreach (var kv in _starPockets)
        {
            if (!kv.Value.Contains(cell)) continue;
            if (!accepts(kv.Key)) return false;
            pockets++;
        }
        return pockets > 0 && pockets == claims.ClaimCount(cell);
    }

    public void SetStarKeepClear(UnityEngine.Object owner, Vector2Int centerCell, int radiusCells, bool forceRemoveExisting)
    {
        int w = _host.GridWidth;
        int h = _host.GridHeight;
        if (w <= 0 || h <= 0) return;

        radiusCells = Mathf.Max(0, radiusCells);

        var next = _nextFootprint;
        next.Clear();
        DustGridMath.FillDisk(next, centerCell, radiusCells, w, h);

        StarPocket(owner).Set(next, _host.Claims, _tmpReleased, _tmpClaimed);

        for (int i = 0; i < _tmpReleased.Count; i++)
        {
            var cell = _tmpReleased[i];
            _host.RequestRegrowCellAt(cell);
        }

        if (forceRemoveExisting)
        {
            for (int i = 0; i < _tmpClaimed.Count; i++)
            {
                var cell = _tmpClaimed[i];
                var go = _host.GetCellGo(cell);
                if (go != null)
                    _host.ClearCell(cell, DustClearMode.FadeAndHide, 2f, false);
            }
        }
    }

    /// <summary>
    /// Drops one Star's keep-clear pocket (the Star died, was hidden, or the maze is being torn down).
    /// SetStarKeepClear only ever diffs the pocket against the next one, so without this the
    /// last Star's pocket (radius 3–5) outlived it: an empty disk in the interstitial and the
    /// next motif's maze. requestRegrow: false during ClearMaze (nothing may regrow into the next maze).
    /// Cells another Star's pocket still claims wait for that release (IsRegrowBlocked).
    /// </summary>
    public void ReleaseStarKeepClear(UnityEngine.Object owner, bool requestRegrow)
    {
        // ReferenceEquals lookup: a destroyed owner still finds its pocket.
        if (owner is null || !_starPockets.TryGetValue(owner, out var fp)) return;
        _starPockets.Remove(owner);
        fp.Release(_host.Claims, _tmpReleased);
        if (!requestRegrow) return;
        for (int i = 0; i < _tmpReleased.Count; i++)
        {
            var cell = _tmpReleased[i];
            if (_host.IsPermanentClearCell(cell)) continue;
            _host.RequestRegrowCellAt(cell);
        }
    }

    /// <summary>Drops every Star's pocket (maze teardown).</summary>
    public void ReleaseAllStarKeepClear(bool requestRegrow)
    {
        if (_starPockets.Count == 0) return;
        var ids = new List<UnityEngine.Object>(_starPockets.Keys);
        foreach (var id in ids) ReleaseStarKeepClear(id, requestRegrow);
    }

    // Short decaying "wake" behind a moving vehicle: claims a recently-visited cell for a few
    // seconds so backtracking never gets boxed in, without carving a permanent scar. Distinct from
    // SetVehicleKeepClear (which protects the vehicle's *current* footprint) — this protects a
    // trailing history of past cells. Reuses KeepClear rather than a new claim type since the
    // veto semantics are identical; DustClaimManager's own TTL (Claim.expiresAt) does the decay.
    public void ClaimTrailCell(int ownerId, Vector2Int cell, float ttlSeconds)
    {
        var dustClaims = _host.Claims;
        if (dustClaims == null) return;
        dustClaims.ClaimCell(TrailOwnerKey(ownerId), cell, DustClaimType.KeepClear, seconds: Mathf.Max(0.01f, ttlSeconds), refresh: true);
    }

    // Called when a cell ages out of the trail's ring buffer. TTL expiry alone is passive (only
    // checked lazily on the next IsBlocked/ClaimCell/ReleaseCell for that cell), so explicitly
    // release and request regrow here rather than relying on it to happen on its own.
    public void ReleaseTrailCell(int ownerId, Vector2Int cell)
    {
        var dustClaims = _host.Claims;
        dustClaims?.ReleaseCell(TrailOwnerKey(ownerId), cell, DustClaimType.KeepClear);
        if (_host.IsPermanentClearCell(cell)) return;
        _host.RequestRegrowCellAt(cell);
    }

    public void SetReservedVehicleCells(IReadOnlyList<Vector2Int> cells)
    {
        _reservedVehicleCells.Clear();
        if (cells == null) return;
        for (int i = 0; i < cells.Count; i++)
            _reservedVehicleCells.Add(cells[i]);
    }
}
