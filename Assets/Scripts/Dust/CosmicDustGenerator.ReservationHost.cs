using UnityEngine;

// Explicit IVehicleReservationHost / IDustReservationHost implementation: what the vehicle and
// corridor reservation controllers see of the generator (replaces the delegates their
// constructors used to take).
public partial class CosmicDustGenerator
{
    int IDustReservationHost.GridWidth  => drums != null ? drums.GetSpawnGridWidth() : 0;
    int IDustReservationHost.GridHeight => drums != null ? drums.GetSpawnGridHeight() : 0;
    DustClaimManager IDustReservationHost.Claims => dustClaims;
    bool IDustReservationHost.IsPermanentClearCell(Vector2Int cell) => _permanentClearCells.Contains(cell);
    void IDustReservationHost.RequestRegrowCellAt(Vector2Int cell) => RequestRegrowCellAt(cell, -1f, true);
    bool IDustReservationHost.IsRecordVaultCell(Vector2Int cell) => IsRecordVaultCell(cell);

    bool IVehicleReservationHost.HasDustAt(Vector2Int cell) => HasDustAt(cell);
    void IVehicleReservationHost.CarveDustByVehicle(Vector2Int cell, float fadeSeconds) => CarveDustByVehicle(cell, fadeSeconds);
    GameObject IVehicleReservationHost.GetCellGo(Vector2Int cell) { TryGetCellGo(cell, out var go); return go; }
    void IVehicleReservationHost.ClearCell(Vector2Int cell, DustClearMode mode, float fadeSeconds, bool scheduleRegrow) =>
        ClearCell(cell, mode, fadeSeconds, scheduleRegrow);
}
