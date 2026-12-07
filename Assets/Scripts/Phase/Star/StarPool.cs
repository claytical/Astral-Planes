using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Manages a pool of PhaseStar husks — one slot per distinct MusicalRole in the active motif.
/// Keeps one Star waiting per active role from motif start (respawned when its slot empties and the
/// role isn't mid-sequence or walled); its buds show how many flowers it needs.
/// Orchestrates pause/resume across Stars during active DiscoveryTrackNode processing.
/// Owns the bridge gate — fires GameFlowManager.BeginMotifBridge when all ejections complete.
/// </summary>
[DisallowMultipleComponent]
public sealed partial class StarPool : MonoBehaviour
{
    // ── Runtime refs (set by Initialize) ─────────────────────────────────────
    private GameFlowManager _gfm;
    // Lazy: GameFlowManager may not exist yet in Awake. Unity null check (not ??=), so a destroyed one re-resolves.
    private GameFlowManager Gfm => _gfm != null ? _gfm : (_gfm = GameFlowManager.Instance);
    private DrumTrack _drum;
    private MotifProfile _activeMotif;
    private PhaseStarBehaviorProfile _behaviorProfile;
    private InstrumentTrack[] _tracks;
    private CosmicDustGenerator _dustGen;

    // ── Phase plan ────────────────────────────────────────────────────────────
    // Total DiscoveryTrackNode/SuperNode ejections still needed this motif (role-agnostic).
    // The player drives which roles eject by carving role-colored dust.
    private int _remainingEjectionsTotal;
    // Nodes the Vehicle successfully captured (burst had notes placed into the loop) this motif.
    private int _nodesCapturedThisMotif;
    public int NodesCapturedThisMotif => _nodesCapturedThisMotif;

    // ── Active Stars ──────────────────────────────────────────────────────────
    // At most one live Star per role.
    private readonly Dictionary<MusicalRole, PhaseStar> _activeStars = new();

    /// <summary>Nearest live, on-screen, non-dimmed Star within <paramref name="radius"/> of
    /// <paramref name="worldPos"/> (mouse star snap). Paused/sibling-locked stars are skipped.</summary>
    public bool TryGetNearestStar(Vector2 worldPos, float radius, out Vector2 starPos)
    {
        starPos = default;
        float best = radius * radius;
        bool found = false;
        foreach (var star in _activeStars.Values)
        {
            if (star == null || !star.isActiveAndEnabled) continue;
            if (star.IsParkedOffScreen || star.IsDimmedVisual) continue;
            Vector2 p = star.transform.position;
            float sq = (p - worldPos).sqrMagnitude;
            if (sq <= best) { best = sq; starPos = p; found = true; }
        }
        return found;
    }

    // Stars that are paused while a sibling's DiscoveryTrackNode is active.
    private readonly List<PhaseStar> _pausedStars = new();

    // Role of the most recent ejecting Star — used for rollback when a burst had no notes.
    private MusicalRole _lastEjectedRole = MusicalRole.None;
    // True from ejection until the burst fully clears; blocks new star spawning.
    private bool _mineNodePending;
    // Set when HandleCollectableBurstCleared clears _mineNodePending but collectables are
    // still active (manual-release path fires event before vehicle deactivates them).
    // Polled in Update() so ResumeAll/CheckBridgeGate fire once they actually clear.
    private bool _pendingGateCheck;

    // ── Lifecycle ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (_drum == null) return;
        _spawningThisFrame.Clear();

        if (_pendingGateCheck && !_mineNodePending && !HasUnresolvedMineNodeSequence())
        {
            _pendingGateCheck = false;
            ResumeAll();
            CheckBridgeGate();
        }

        Tick();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Initialize(
        DrumTrack drum,
        MotifProfile motif,
        PhaseStarBehaviorProfile profile,
        IEnumerable<InstrumentTrack> tracks)
    {
        _drum = drum;
        _activeMotif = motif;
        _behaviorProfile = profile;
        _tracks = tracks?.Where(t => t != null).ToArray() ?? System.Array.Empty<InstrumentTrack>();
        _dustGen = Gfm?.dustGenerator;

        BuildPhasePlan();
        SubscribeToTracks();
        _motifStartSpawned.Clear();
        _starSpawnCells.Clear();

        if (GameFlowManager.VerboseLogging) Debug.Log($"[StarPool] Initialized — total ejections={_remainingEjectionsTotal}");
    }

    public void ExplodeAndClearAll()
    {
        foreach (var star in _activeStars.Values)
        {
            if (star == null) continue;
            var explode = star.GetComponent<Explode>();
            if (explode != null) explode.Permanent();
            else Destroy(star.gameObject);
        }
        _activeStars.Clear();

        foreach (var star in _pausedStars)
        {
            if (star == null) continue;
            var explode = star.GetComponent<Explode>();
            if (explode != null) explode.Permanent();
            else Destroy(star.gameObject);
        }
        _pausedStars.Clear();

        _lastEjectingStar = null;
        _lastEjectedRole = MusicalRole.None;
        _mineNodePending = false;
        _mineNodeResolved = false;
        _pendingGateCheck = false;
        _ejectedBurstWasEmpty = false;
        _remainingEjectionsTotal = 0;
        if (GameFlowManager.VerboseLogging) Debug.Log("[StarPool] ExplodeAndClearAll complete.");
    }

    public List<MusicalRole> GetAnyActiveStarMotifRoles()
    {
        return _activeMotif?.GetActiveRoles();
    }

    // ── Phase plan ────────────────────────────────────────────────────────────

    private void BuildPhasePlan()
    {
        _remainingEjectionsTotal = _activeMotif?.nodesPerStar ?? 1;
        _nodesCapturedThisMotif = 0;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[StarPool] BuildPhasePlan: total ejections={_remainingEjectionsTotal} roles=[{string.Join(",", _activeMotif?.GetActiveRoles() ?? new System.Collections.Generic.List<MusicalRole>())}]");
    }

    private void OnDisable()
    {
        UnsubscribeFromTracks();
    }
}
