using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Claims a persistent lane of cells between each vehicle's spawn cell and the phase's objective
/// (the active PhaseStar cell) so runtime dust growth (GravityVoidController's void rings, regrow)
/// can never fill it in — at least one guaranteed route stays open for the whole motif. Recomputed
/// once per phase/motif start; cells that leave the corridor are released and regrow is requested
/// on them, the same diff-then-release pattern CosmicDustVehicleReservationController uses for its
/// moving keep-clear pockets.
/// </summary>
/// <summary>What the reservation controllers need from the dust generator (CosmicDustGenerator.ReservationHost.cs).</summary>
public interface IDustReservationHost
{
    int GridWidth { get; }
    int GridHeight { get; }
    DustClaimManager Claims { get; }
    bool IsPermanentClearCell(Vector2Int cell);
    void RequestRegrowCellAt(Vector2Int cell);
    bool IsRecordVaultCell(Vector2Int cell);   // the vault: a corridor through it promises nothing
}

public sealed class CosmicDustCorridorReservationController
{

    private const string kClaimOwner = "Corridor";
    private readonly ClaimedFootprint _corridor = new ClaimedFootprint(kClaimOwner, DustClaimType.CorridorReserved);
    private readonly List<Vector2Int> _released = new List<Vector2Int>(64);

    private readonly IDustReservationHost _host;

    public CosmicDustCorridorReservationController(IDustReservationHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    // fromCells: one anchor per vehicle (spawn/current cell). toCell: the phase objective
    // (PhaseStar) cell. Builds the union of every fromCell->toCell lane in one pass so multiple
    // vehicles (split-screen/co-op) each get a guaranteed route without clobbering each other.
    public void SetCorridors(IReadOnlyList<Vector2Int> fromCells, Vector2Int toCell, int radiusCells)
    {
        SetCorridors(fromCells, new[] { toCell }, radiusCells);
    }

    // Same as above, but unions a lane from every fromCell to every toCell — used to keep
    // several destinations (e.g. multiple path-choice exits) simultaneously reachable.
    public void SetCorridors(IReadOnlyList<Vector2Int> fromCells, IReadOnlyList<Vector2Int> toCells, int radiusCells)
    {
        int w = _host.GridWidth;
        int h = _host.GridHeight;
        if (w <= 0 || h <= 0 || fromCells == null || fromCells.Count == 0 || toCells == null || toCells.Count == 0) return;

        int r = Mathf.Max(1, radiusCells);
        var next = new HashSet<Vector2Int>();
        for (int i = 0; i < fromCells.Count; i++)
            for (int j = 0; j < toCells.Count; j++)
                foreach (var p in BresenhamLine(fromCells[i], toCells[j]))
                    DustGridMath.FillDisk(next, p, r, w, h);

        // The record vault's chamber and shell are never part of a lane. A straight lane through
        // the sealed shell can't be travelled anyway, and a claim on a shell cell used to stop the
        // shell regrowing there.
        next.RemoveWhere(_host.IsRecordVaultCell);

        var dustClaims = _host.Claims;
        if (dustClaims == null) { _corridor.Set(null, null, null, null); return; }

        // Every cell in the new corridor is (re-)claimed; cells that left it may regrow again.
        _corridor.Set(next, dustClaims, _released, null, reclaimAll: true);
        foreach (var cell in _released)
            if (!_host.IsPermanentClearCell(cell)) _host.RequestRegrowCellAt(cell);
    }

    /// <summary>True when the cell lies in a reserved lane (it can't regrow while the lane stands).</summary>
    public bool Contains(Vector2Int cell) => _corridor.Contains(cell);

    // requestRegrow: false when the whole maze is being torn down (ClearMaze) — a regrow request
    // there would grow a stray cell into the next maze at the old lane's coordinates.
    public void ReleaseCorridors(bool requestRegrow = true)
    {
        _corridor.Release(_host.Claims, _released);
        if (!requestRegrow) return;
        foreach (var cell in _released)
            if (!_host.IsPermanentClearCell(cell)) _host.RequestRegrowCellAt(cell);
    }


    // Standard integer Bresenham line between two grid cells (inclusive of both endpoints).
    private static IEnumerable<Vector2Int> BresenhamLine(Vector2Int a, Vector2Int b)
    {
        int x0 = a.x, y0 = a.y, x1 = b.x, y1 = b.y;
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        int x = x0, y = y0;
        while (true)
        {
            yield return new Vector2Int(x, y);
            if (x == x1 && y == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x += sx; }
            if (e2 <= dx) { err += dx; y += sy; }
        }
    }
}
