using UnityEngine;

// Carve → seed → flower (DustSeedField.cs). A cell cleared by a blooming source shows a seed in
// its role's latent colour until it regrows with its flower bud.
public partial class CosmicDustGenerator
{
    [Header("Carve seeds")]
    [Tooltip("Show a small seed in carved cells that will regrow with a flower bud (star food).")]
    [SerializeField] private bool carveSeedsEnabled = true;

    private DustSeedField _seeds;

    private DustSeedField Seeds
    {
        get
        {
            if (_seeds != null || !carveSeedsEnabled) return _seeds;
            _seeds = GetComponent<DustSeedField>();
            if (_seeds == null) _seeds = gameObject.AddComponent<DustSeedField>();
            _seeds.Init(IsSeedStillValid,
                        SeedStallReason,
                        cell => drums != null ? (Vector3)drums.GridToWorldPosition(cell) : Vector3.zero,
                        () => drums != null ? drums.GetCellWorldSize() : 1f);
            return _seeds;
        }
    }

    private static bool IsBloomingSource(DustClearSource source) =>
        source == DustClearSource.VehiclePlow || source == DustClearSource.CollectableBombBlast;

    // Called from RequestRegrowCellAt once every veto has passed and the regrow is scheduled.
    private void TryShowCarveSeed(Vector2Int cell, float delaySeconds)
    {
        if (!carveSeedsEnabled) return;
        if (!_pendingRegrowSource.TryGetValue(cell, out var source) || !IsBloomingSource(source)) return;
        // A reserved lane (CosmicDustCorridorReservationController) stays open for the motif, so a
        // carve inside it never regrows: no seed, like a carve kept open as surplus. Before this the
        // seed showed, stalled ~40 s on keepClear(Corridor) and dropped (playtest 12-13).
        if (_corridorReservation.Contains(cell)) return;
        var role = GetProspectiveRegrowRole(cell);
        if (role == MusicalRole.None) return;
        var profile = _roleDensity.GetResolvedRoleProfile(role);
        if (profile == null) return;

        // Darkened exactly like latent dust (CosmicDust.Legibility.cs): a seed is never ripe.
        Color c = Color.Lerp(profile.GetBaseColor(), Color.black, Mathf.Clamp01(LookCfg.hiddenRoleColorDarken01));
        Seeds?.Show(cell, c, delaySeconds);
    }

    // Polled by DustSeedField: a seed lives only while its cell is really on its way back with a bud.
    private bool IsSeedStillValid(Vector2Int cell)
    {
        if (_regrowthSuppressed) return false;
        if (!_pendingRegrowSource.TryGetValue(cell, out var source) || !IsBloomingSource(source)) return false;
        if (_corridorReservation.Contains(cell)) return false; // a lane was laid over it: never regrows
        if (!TryGetCellState(cell, out var st)) return false;
        if (st == DustCellState.Solid) return false;
        if (_heldRegrowCells.Contains(cell) || _permanentClearCells.Contains(cell)) return false;
        if (IsRegrowthSuspended(cell)) return false;
        return GetProspectiveRegrowRole(cell) != MusicalRole.None;
    }

    // Polled by DustSeedField once a seed's regrow delay is over: why the cell still can't regrow
    // (the seed wilts and [DUST:SEED] logs it), or null when nothing vetoes it.
    private string SeedStallReason(Vector2Int cell)
    {
        var veto = RegrowVetoAt(cell);
        if (veto == RegrowVeto.None) return null;
        string why = veto == RegrowVeto.KeepClear && dustClaims != null
            ? $"keepClear({dustClaims.DescribeClaims(cell)})"
            : veto.ToString();
        return $"{why} role={GetProspectiveRegrowRole(cell)}";
    }

    private void HideAllCarveSeeds()
    {
        if (_seeds != null) _seeds.HideAll();
    }
}
