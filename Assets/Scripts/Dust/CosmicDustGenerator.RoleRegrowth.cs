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
        // (ResumeRoleRegrowthBudless).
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
        if (track.HasLiveBursts) yield break;
        if (track.spawnedCollectables != null)
            foreach (var go in track.spawnedCollectables)
                if (go != null) yield break;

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

        CollectTerritoryCells(role, includePendingAndClearing: false);
        foreach (var cell in _roleRegrowScratch)
        {
            _pendingRegrowSource[cell] = DustClearSource.DiscoveryFailed; // not a blooming source
            ClearCellFlag(cell, CellFlags.ForceGrayRegrow);               // regrow role-tinted
            ClearCellFlag(cell, CellFlags.ZapForceGray);
            RequestRegrowCellAt(cell, -1f, refreshIfPending: true);
        }

        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[DUST:ROLE] role={role} failed attempt → budless regrow n={_roleRegrowScratch.Count}", this);
        _roleRegrowScratch.Clear();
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
