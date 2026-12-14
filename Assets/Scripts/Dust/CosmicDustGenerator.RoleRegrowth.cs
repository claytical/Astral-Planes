using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =========================================================================
//  CosmicDustGenerator.RoleRegrowth — per-role regrowth state
//
//  Dust lifecycle rules (docs/audits/DUST_LIFECYCLE_AUDIT.md §0b):
//   Motif begins            → every role regrows normally (ClearMaze resets state).
//   Dust is carved          → cell empties and schedules regrowth.
//   Dust regrows with buds  → eligible for star consumption.
//   Star consumes dust      → cell empties (held by its discovery node).
//   Star becomes active     → regrowth SUSPENDED for that role (zapped enough energy:
//                             PhaseStar.ZapState readyNow). Hold passes to the ejected discovery;
//                             captured → stays suspended; escaped/expired → resumes once no
//                             other hold of the role is live.
//   Ring is completed       → remaining dust of that role becomes Cosmic Blocks; empty cells
//                             stay empty (ApplyRoleBlock → MarkRoleBlocked).
//   Role is released        → blocks become ordinary dust; empty cells resume regrowth
//                             (CosmicBlockField → ResumeRoleRegrowth).
//
//  The gate lives in RequestRegrowCellAt: a cell whose territory role isn't Normal never
//  schedules regrowth, whatever cleared it — so star-consumed and player-carved cells are
//  treated identically. Suspended empty cells simply stay Empty; ResumeRoleRegrowth re-scans
//  the role's territory and re-requests them. No separate dormant set.
// =========================================================================
public enum RoleRegrowState { Normal, Suspended, Blocked }

public partial class CosmicDustGenerator
{
    private readonly Dictionary<MusicalRole, RoleRegrowState> _roleRegrowState = new();
    // Live regrowth holds per role (a charged Star, then the discovery it ejects), and roles
    // whose discovery was captured.
    private readonly Dictionary<MusicalRole, int> _liveDiscoveries = new();
    private readonly HashSet<MusicalRole> _harvestedRoles = new();

    /// <summary>
    /// A Star of <paramref name="role"/> zapped enough energy to become active: the role's regrowth
    /// is suspended from now on. The hold passes from the Star to the discovery it ejects
    /// (PhaseStar.AcquireRegrowHold → DiscoveryTrackNode.AdoptRoleRegrowthHold).
    /// </summary>
    public void AcquireRoleRegrowthHold(MusicalRole role)
    {
        if (role == MusicalRole.None) return;
        _liveDiscoveries.TryGetValue(role, out int n);
        _liveDiscoveries[role] = n + 1;
        SuspendRoleRegrowth(role);
    }

    /// <summary>
    /// A hold ended. Captured discovery → the role stays suspended until its ring completes and is
    /// released. Escaped/expired discovery, a lost charge or a destroyed Star → once no other hold
    /// of the role is live (and none was captured), the role regrows normally again.
    /// </summary>
    public void ReleaseRoleRegrowthHold(MusicalRole role, bool captured)
    {
        if (role == MusicalRole.None) return;
        _liveDiscoveries.TryGetValue(role, out int n);
        n = Mathf.Max(0, n - 1);
        if (n == 0) _liveDiscoveries.Remove(role); else _liveDiscoveries[role] = n;

        if (captured)
        {
            _harvestedRoles.Add(role);
            SuspendRoleRegrowth(role); // no-op if already suspended/blocked
            return;
        }
        // Failed attempt: the role's standing flowers wilt back to uncarved (not star food), and
        // the empty territory regrows role-tinted but budless — fresh dust to carve
        // (ResumeRoleRegrowthBudless). A harvested flag left over from an earlier capture whose
        // burst already ended (NotifyRoleBurstCleared is one-shot and can miss) must not block this.
        if (n == 0 && _harvestedRoles.Contains(role) && !IsHarvestStillLive(role))
        {
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[DUST:ROLE] role={role} stale harvest flag cleared on failed attempt", this);
            _harvestedRoles.Remove(role);
        }
        if (n == 0 && !_harvestedRoles.Contains(role))
        {
            WiltRoleFlowers(role);
            if (GetRoleRegrowState(role) == RoleRegrowState.Suspended)
                ResumeRoleRegrowthBudless(role);
        }
    }

    /// <summary>
    /// Failed attempt: every standing flower of the role is removed, so the cell reads as uncarved
    /// latent dust again and the next Star can't eat it — the player has to carve again. Cells
    /// still growing in are retagged so they finish without a bud.
    /// </summary>
    private void WiltRoleFlowers(MusicalRole role)
    {
        if (role == MusicalRole.None || _imprints == null) return;
        _roleRegrowScratch.Clear();
        foreach (var kv in _imprints)
        {
            var imp = kv.Value;
            if (imp.hiddenRoleIsGenericFill) continue;
            var territory = imp.role != MusicalRole.None ? imp.role : imp.hiddenRole;
            if (territory == role) _roleRegrowScratch.Add(kv.Key);
        }

        int wilted = 0;
        foreach (var cell in _roleRegrowScratch)
        {
            if (TryGetDustAt(cell, out var dust) && dust != null && dust.HasBloomedFlower)
            {
                dust.HideFlower();
                wilted++;
            }
            if (TryGetCellState(cell, out var st) && st != DustCellState.Solid && _pendingRegrowSource.ContainsKey(cell))
                _pendingRegrowSource[cell] = DustClearSource.DiscoveryFailed; // finish growing budless
        }

        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[DUST:ROLE] role={role} failed attempt → wilted {wilted} flower(s)", this);
        _roleRegrowScratch.Clear();
    }

    /// <summary>
    /// A track's collectable burst ended. If it was a captured harvest whose ring never filled
    /// (notes discarded or lost), nothing else would ever release the role — treat it as a failed
    /// attempt. Waits two frames so a ring that DID fill has already walled/released the role
    /// (BinRingController.OnBinFilled → CosmicBlockField.LateUpdate).
    /// </summary>
    public void NotifyRoleBurstCleared(InstrumentTrack track)
    {
        if (track == null || track.assignedRole == MusicalRole.None || !isActiveAndEnabled) return;
        StartCoroutine(ReleaseUnfilledHarvestAfterSwap(track));
    }

    private IEnumerator ReleaseUnfilledHarvestAfterSwap(InstrumentTrack track)
    {
        yield return null;
        yield return null;
        if (track == null) yield break;
        var role = track.assignedRole;
        if (!_harvestedRoles.Contains(role)) yield break;
        if (GetRoleRegrowState(role) != RoleRegrowState.Suspended) yield break;
        if (_liveDiscoveries.ContainsKey(role)) yield break;
        if (IsTrackHarvestLive(track)) yield break;

        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[DUST:ROLE] role={role} harvest ended without a ring → treated as a failed attempt", this);
        WiltRoleFlowers(role);
        ResumeRoleRegrowthBudless(role);
    }

    /// <summary>
    /// Failed discovery attempt: every empty cell of the role's territory regrows in the role's
    /// colour but WITHOUT a bud (and no carve seed) — plenty of new dust, but the player still has
    /// to carve it for star food. The ring-release path (ResumeRoleRegrowth) keeps its buds.
    /// </summary>
    private void ResumeRoleRegrowthBudless(MusicalRole role)
    {
        if (role == MusicalRole.None) return;
        if (GetRoleRegrowState(role) == RoleRegrowState.Normal) return;
        _roleRegrowState.Remove(role);
        _harvestedRoles.Remove(role);

        int n = RegrowTerritoryBudless(role);
        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[DUST:ROLE] role={role} failed attempt → budless regrow n={n}", this);
    }

    // Every Empty cell of the role's territory schedules a role-tinted, budless regrow.
    // Returns the number of cells requested. Caller owns the role state. skipCountingDown leaves
    // cells already in their regrow delay alone (keeps their timer and their source, e.g. a bud).
    private int RegrowTerritoryBudless(MusicalRole role, bool skipCountingDown = false)
    {
        CollectTerritoryCells(role, includePendingAndClearing: false);
        int n = 0;
        foreach (var cell in _roleRegrowScratch)
        {
            if (skipCountingDown && _regrow.IsRegrowDelayPending(cell)) continue;
            _pendingRegrowSource[cell] = DustClearSource.DiscoveryFailed; // not a blooming source
            ClearCellFlag(cell, CellFlags.ForceGrayRegrow);               // regrow role-tinted
            ClearCellFlag(cell, CellFlags.ZapForceGray);
            RequestRegrowCellAt(cell, -1f, refreshIfPending: true);
            if (_regrow.IsRegrowDelayPending(cell)) n++; // permanent/held cells don't count
        }
        _roleRegrowScratch.Clear();
        return n;
    }

    // ---- Harvest liveness -------------------------------------------------------------------

    /// <summary>True while a captured burst of this role still has notes in flight / on the grid.</summary>
    private bool IsHarvestStillLive(MusicalRole role)
    {
        var tracks = GameRefs.Tracks?.tracks;
        if (tracks == null) return false;
        foreach (var t in tracks)
            if (t != null && t.assignedRole == role && IsTrackHarvestLive(t)) return true;
        return false;
    }

    private static bool IsTrackHarvestLive(InstrumentTrack track)
    {
        if (track.HasLiveBursts) return true;
        if (track.spawnedCollectables != null)
            foreach (var go in track.spawnedCollectables)
                if (go != null) return true;
        return false;
    }

    // ---- Starvation guard -------------------------------------------------------------------
    //  Backstop for the one-shot failed-attempt resume: a Star that still needs food must never
    //  be left with a role that has nothing to carve. Checked ~1 s (Update, not while suppressed).

    private const float RoleStarvationCheckSeconds = 1f;
    private float _nextRoleStarvationCheckAt;
    private static readonly HashSet<MusicalRole> _hungryRoleScratch = new();

    private void TickRoleStarvationGuard()
    {
        if (Time.time < _nextRoleStarvationCheckAt) return;
        _nextRoleStarvationCheckAt = Time.time + RoleStarvationCheckSeconds;
        if (_imprints == null) return;

        _hungryRoleScratch.Clear();
        foreach (var star in PhaseStar.Live)
            if (star != null && star.ShowsHungerTendrils && star.AttunedRole != MusicalRole.None)
                _hungryRoleScratch.Add(star.AttunedRole);

        foreach (var role in _hungryRoleScratch)
        {
            var state = GetRoleRegrowState(role);
            if (state == RoleRegrowState.Blocked) continue; // walled by design
            if (_liveDiscoveries.ContainsKey(role)) continue; // a live hold resolves it
            if (IsHarvestStillLive(role)) continue;

            if (state == RoleRegrowState.Suspended)
            {
                Debug.LogWarning($"[DUST:ROLE] starvation guard role={role} reason=orphan-suspend " +
                                 $"harvested={_harvestedRoles.Contains(role)}", this);
                WiltRoleFlowers(role);
                ResumeRoleRegrowthBudless(role);
                continue;
            }

            var supply = ScanRoleSupply(role);
            if (supply.bloomed + supply.revealed + supply.unrevealed > 0 || supply.held > 0) continue;
            int n = RegrowTerritoryBudless(role, skipCountingDown: true);
            if (n > 0)
                Debug.LogWarning($"[DUST:ROLE] starvation guard role={role} reason=no-carvable n={n} " +
                                 $"({supply.Describe(role)})", this);
        }
        _hungryRoleScratch.Clear();
    }

    // ---- Regrow only what Stars need (playtest 12-12) ---------------------------------------
    //  Flowers come only from carved role dust regrowing (CommitRegrowCell, blooming sources).
    //  Once a role's flowers + blooming regrows cover its Stars' remaining zaps (+ surplus), a
    //  further carve stays open for the motif: carving beyond the food reshapes the maze for good.
    //  No carve seed shows on such a cell, so "no seed" reads as "stays open". Separate from
    //  _permanentClearCells so ScanRoleSupply still counts it as territory, and any non-blooming
    //  regrow request (budless resume, starvation guard) lifts it.
    private readonly HashSet<Vector2Int> _surplusClearCells = new();
    private int _surplusKeptThisMotif;

    private bool KeepCarveOpenAsSurplus(Vector2Int cell)
    {
        bool blooming = _pendingRegrowSource.TryGetValue(cell, out var src) && IsBloomingSource(src);
        if (!blooming)
        {
            _surplusClearCells.Remove(cell); // budless / system regrow: territory comes back
            return false;
        }
        if (config == null || !config.regrowOnlyWhatStarsNeed) return false;
        if (_surplusClearCells.Contains(cell)) return true;

        var role = GetProspectiveRegrowRole(cell);
        if (role == MusicalRole.None) return false;

        int need = 0;
        int usable = 0;
        bool anyStar = false;
        foreach (var star in PhaseStar.Live)
        {
            if (star == null || star.AttunedRole != role) continue;
            anyStar = true;
            need += star.RemainingZapCount;
            // Count only flowers this Star can feed on: walled-in flowers, or ones its vines
            // already failed to reach, aren't food on its way (playtest 12-13: a Star with 2
            // zaps left starved while every fresh Bass carve stayed open). Stars of one role
            // share the same flowers, so take the best Star's view rather than summing.
            var affect = star.DustAffect;
            usable = Mathf.Max(usable, affect != null ? affect.CountUsableFlowers(role) : FlowerCount(role));
        }
        if (!anyStar) return false; // tutorial / sandbox / between Stars: regrow as before

        int coming = usable + CountPendingBloomingRegrows(role, cell);
        if (coming < need + Mathf.Max(0, config.foodRegrowSurplus)) return false;

        _surplusClearCells.Add(cell);
        _surplusKeptThisMotif++;
        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[DUST:PERSIST] cell={cell} role={role} need={need} coming={coming} (usable flowers {usable} of {FlowerCount(role)}) → kept open", this);
        return true;
    }

    // Role cells on their way back with a bud (blooming source, regrow scheduled or growing).
    private int CountPendingBloomingRegrows(MusicalRole role, Vector2Int except)
    {
        int n = 0;
        foreach (var kv in _pendingRegrowSource)
        {
            if (kv.Key == except || !IsBloomingSource(kv.Value)) continue;
            bool onTheWay = _regrow.IsRegrowDelayPending(kv.Key)
                            || (TryGetCellState(kv.Key, out var st) && (st == DustCellState.PendingRegrow || st == DustCellState.Regrowing));
            if (!onTheWay) continue;
            // A vetoed regrow (keep-clear pocket, the Star's body, a ship or note on the cell) isn't
            // food on its way: a Curious Star hovers ~1.25 cells from the ship, so its radius-3
            // pocket can hold every fresh carve near the player indefinitely (playtest 12-13).
            if (RegrowVetoAt(kv.Key) != RegrowVeto.None) continue;
            if (GetProspectiveRegrowRole(kv.Key) == role) n++;
        }
        return n;
    }

    private void ResetSurplusCarves()
    {
        if (_surplusKeptThisMotif > 0)
            Debug.Log($"[DUST:PERSIST] motif total kept open={_surplusKeptThisMotif} (carves beyond Star food)", this);
        _surplusClearCells.Clear();
        _surplusKeptThisMotif = 0;
    }

    // Motif begins (ClearMaze): every role regrows normally.
    private void ResetRoleRegrowth()
    {
        _roleRegrowState.Clear();
        _liveDiscoveries.Clear();
        _harvestedRoles.Clear();
    }
    private static readonly List<Vector2Int> _roleRegrowScratch = new List<Vector2Int>(256);

    public RoleRegrowState GetRoleRegrowState(MusicalRole role) =>
        _roleRegrowState.TryGetValue(role, out var s) ? s : RoleRegrowState.Normal;

    /// <summary>The role whose territory a cell belongs to: painted role, else hidden Voronoi role. Generic fill = None.</summary>
    private MusicalRole GetTerritoryRole(Vector2Int cell)
    {
        if (_imprints == null || !_imprints.TryGetValue(cell, out var imp)) return MusicalRole.None;
        if (imp.hiddenRoleIsGenericFill) return MusicalRole.None;
        return imp.role != MusicalRole.None ? imp.role : imp.hiddenRole;
    }

    /// <summary>True when the cell's territory role is Suspended or Blocked (it must stay empty).</summary>
    private bool IsRegrowthSuspended(Vector2Int cell)
    {
        if (_roleRegrowState.Count == 0) return false;
        var role = GetTerritoryRole(cell);
        return role != MusicalRole.None && GetRoleRegrowState(role) != RoleRegrowState.Normal;
    }

    /// <summary>Discovery harvested: this role's cleared cells stop regrowing (a Blocked role stays Blocked).</summary>
    public void SuspendRoleRegrowth(MusicalRole role)
    {
        if (role == MusicalRole.None) return;
        if (GetRoleRegrowState(role) == RoleRegrowState.Blocked) return;
        SetRoleStateAndHaltRegrowth(role, RoleRegrowState.Suspended);
    }

    /// <summary>Ring completed: the role is walled; its empty cells stay empty until released.</summary>
    private void MarkRoleBlocked(MusicalRole role)
    {
        if (role == MusicalRole.None) return;
        SetRoleStateAndHaltRegrowth(role, RoleRegrowState.Blocked);
    }

    /// <summary>Role released: every empty cell of its territory schedules regrowth again.</summary>
    public void ResumeRoleRegrowth(MusicalRole role)
    {
        if (role == MusicalRole.None) return;
        if (GetRoleRegrowState(role) == RoleRegrowState.Normal) return;
        _roleRegrowState.Remove(role);
        _harvestedRoles.Remove(role);

        CollectTerritoryCells(role, includePendingAndClearing: false);
        foreach (var cell in _roleRegrowScratch)
            RequestRegrowCellAt(cell, -1f, refreshIfPending: true);

        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[DUST:ROLE] role={role} state=Normal resumed={_roleRegrowScratch.Count}", this);
        _roleRegrowScratch.Clear();
    }

    private void ResumeAllRoleRegrowth()
    {
        if (_roleRegrowState.Count == 0) return;
        var roles = new List<MusicalRole>(_roleRegrowState.Keys);
        foreach (var r in roles) ResumeRoleRegrowth(r);
    }

    // Cancels every not-yet-visible regrow of the role. Cells already growing in (Regrowing)
    // finish; under a wall they become blocks via OnCellSolidTransitionForBlocks.
    private void SetRoleStateAndHaltRegrowth(MusicalRole role, RoleRegrowState state)
    {
        _roleRegrowState[role] = state;

        CollectTerritoryCells(role, includePendingAndClearing: true);
        foreach (var cell in _roleRegrowScratch)
        {
            _regrow.CancelRegrow(cell);
            if (TryGetCellState(cell, out var st) && st == DustCellState.PendingRegrow)
                SetCellState(cell, DustCellState.Empty); // the step gate skips non-pending cells
        }

        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[DUST:ROLE] role={role} state={state} halted={_roleRegrowScratch.Count}", this);
        _roleRegrowScratch.Clear();
    }

    // Fills _roleRegrowScratch with the role's territory cells that are Empty (plus Clearing /
    // PendingRegrow when asked). Collected first so callers never mutate while enumerating imprints.
    private void CollectTerritoryCells(MusicalRole role, bool includePendingAndClearing)
    {
        _roleRegrowScratch.Clear();
        if (_imprints == null) return;
        foreach (var kv in _imprints)
        {
            var imp = kv.Value;
            if (imp.hiddenRoleIsGenericFill) continue;
            var territory = imp.role != MusicalRole.None ? imp.role : imp.hiddenRole;
            if (territory != role) continue;
            if (!TryGetCellState(kv.Key, out var st)) continue;
            bool take = st == DustCellState.Empty
                || (includePendingAndClearing && (st == DustCellState.PendingRegrow || st == DustCellState.Clearing));
            if (take) _roleRegrowScratch.Add(kv.Key);
        }
    }
}
