using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public enum DustInteractionMode
{
    Carve,
    Zap
}

public enum DustClearMode
{
    FadeAndHide,
    HideInstant
}

public readonly struct DustClearRequest
{
    public readonly DustInteractionMode InteractionMode;
    public readonly DustClearMode ClearMode;
    public readonly float FadeSeconds;
    public readonly bool ScheduleRegrow;
    public readonly DustClearSource Source;
    public readonly float RegrowDelaySeconds;
    public readonly bool RunPreExplode;
    public readonly Color? ExplosionTintOverride;
    public readonly Vector2 BurstDirection;          // zero = radial burst
    public readonly float PreExplodeScaleOutSeconds; // <= 0 = DustTimings.clearSpriteScaleOutSeconds

    public DustClearRequest(DustInteractionMode interactionMode, DustClearMode clearMode, float fadeSeconds, bool scheduleRegrow, DustClearSource source, float regrowDelaySeconds, bool runPreExplode, Color? explosionTintOverride = null, Vector2 burstDirection = default, float preExplodeScaleOutSeconds = -1f)
    {
        InteractionMode = interactionMode;
        ClearMode = clearMode;
        FadeSeconds = fadeSeconds;
        ScheduleRegrow = scheduleRegrow;
        Source = source;
        RegrowDelaySeconds = regrowDelaySeconds;
        RunPreExplode = runPreExplode;
        ExplosionTintOverride = explosionTintOverride;
        BurstDirection = burstDirection;
        PreExplodeScaleOutSeconds = preExplodeScaleOutSeconds;
    }
}

public partial class CosmicDustGenerator : MonoBehaviour, IVehicleReservationHost
{
    private GameFlowManager _gfm;
    // Lazy: GameFlowManager may not exist yet in Awake. Unity null check (not ??=), so a destroyed one re-resolves.
    private GameFlowManager Gfm => _gfm != null ? _gfm : (_gfm = GameFlowManager.Instance);
    private bool _isBootstrappingMaze = false;
    public GameObject dustPrefab;
    public Transform activeDustRoot;
    private readonly DustImprintStore _imprints = new DustImprintStore();
    private bool _cellGridReady;
    [Header("Config")]
    [SerializeField] public CosmicDustGeneratorConfig config;
    [Tooltip("How dust looks (core/haze, grain, tints, zap fade, diffusion). Optional; empty = Resources/Config/Dust & Maze/Visual/CosmicDustLookConfig.")]
    [SerializeField] private CosmicDustLookConfig lookConfig;
    /// <summary>Dust look tuning. Never null.</summary>
    public CosmicDustLookConfig LookCfg => CosmicDustLookConfig.OrDefault(lookConfig, this);
    public bool toroidal => config != null ? config.toroidal : false;
    public float cellClearanceWorld => config != null ? config.cellClearanceWorld : 0f;
    private bool _mazeAlreadyGenerated = false;
    private bool _regrowthSuppressed = false;

    private CosmicDustCellRegistry _registryBacking;
    private CosmicDustCellRegistry _registry => _registryBacking ??= new CosmicDustCellRegistry(
        _gridState,
        () => toroidal,
        () => drums != null ? drums.GetSpawnGridWidth() : 0,
        () => drums != null ? drums.GetSpawnGridHeight() : 0,
        cell => _imprints.TryGetValue(cell, out var imp) ? imp.hiddenRole : MusicalRole.None,
        (cell, becomesSolid) =>
        {
            _roleDensity.TrackRoleDensityChange(cell, becomesSolid);
            OnCellSolidTransitionForBlocks(cell, becomesSolid); // role-wide Cosmic Blocks (Blocks.cs)
            if (becomesSolid)
            {
                RefreshHardnessVisual(cell);                     // carve-resistance grain (CoreHaze.cs)
                if (_trapBubbles.Count > 0) RefreshTrapBubbleAt(cell, 0f); // regrown beside a sealed note (TrapPad.cs)
                if (_seeds != null) _seeds.Hide(cell);           // the flower blooms in the seed's place
            }
            // Any route to Solid (regrow commit, void growth, maze spawn) ends the pending
            // regrow cycle — a stale VehiclePlow source must never grant a later, non-carved
            // regrow its flower bud.
            if (becomesSolid)
            {
                _pendingRegrowSource.Remove(cell);
                _pendingRegrowDelay.Remove(cell);
            }
        });

    private DustResistanceResolver _resistanceBacking;
    private DustResistanceResolver _resistance => _resistanceBacking ??= new DustResistanceResolver(
        _imprints,
        cell => { TryGetDustAt(cell, out var d); return d; },
        role => _roleDensity.GetResolvedRoleProfile(role));

    private DustRoleDensityTracker _roleDensityBacking;
    private DustRoleDensityTracker _roleDensity => _roleDensityBacking ??= new DustRoleDensityTracker(
        _imprints,
        _gridState,
        gp => HasCellFlag(gp, CellFlags.ForceGrayRegrow),
        gp => TryGetCellState(gp, out var st) && st == DustCellState.Solid,
        cell => { TryGetDustAt(cell, out var d); return d; });

    // Cached once (method-group-to-delegate conversion isn't cached automatically by C#) so
    // passing this to ApplyHiddenHintToDust at per-cell spawn/regrow sites doesn't allocate a
    // fresh delegate every call — those sites fire for the majority of cells in a fresh maze.
    private Func<MusicalRole, MusicalRoleProfile> _resolveRoleProfileDelegateBacking;
    private Func<MusicalRole, MusicalRoleProfile> _resolveRoleProfileDelegate =>
        _resolveRoleProfileDelegateBacking ??= _roleDensity.GetResolvedRoleProfile;

    // Cell animation timings live on CosmicDustGeneratorConfig → "Cell Animation Timing".
    private DustVisualTimings DustTimings => config != null
        ? config.dustTimings.Sanitized()
        : DustVisualTimings.Default;
    
    // --- Extracted controllers (refactor targets) ---
    private CosmicDustTintDiffusionSystem _tintDiffusionSystem;

    private CosmicDustVehicleReservationController _vehicleReservationBacking;
    private CosmicDustVehicleReservationController _vehicleReservation => _vehicleReservationBacking ??= new CosmicDustVehicleReservationController(this);

    private CosmicDustCorridorReservationController _corridorReservationBacking;
    private CosmicDustCorridorReservationController _corridorReservation => _corridorReservationBacking ??= new CosmicDustCorridorReservationController(this);

    private CosmicDustColliderSuppressionController _colliderSuppressionBacking;
    private CosmicDustColliderSuppressionController _colliderSuppression => _colliderSuppressionBacking ??= new CosmicDustColliderSuppressionController(
        _gridState,
        IsInBounds,
        gp => TryGetCellState(gp, out var st) && st == DustCellState.Solid,
        () => drums != null,
        () => drums != null ? drums.GetCellWorldSize() : 0f,
        gp => drums != null ? drums.GridToWorldPosition(gp) : Vector3.zero,
        () => vehicleMask,
        () => config.regrowVetoBoxMul,
        () => config.regrowVetoMaxHits,
        SetDustCollision,
        YieldPlowSuppressedCellToVehicle);

    // Hard-cap fallback for a plow-suppressed cell a vehicle is still sitting in: finish the carve
    // through the normal vehicle path (regrow scheduled; regrow already defers while a vehicle
    // overlaps) instead of re-enabling the collider around the vehicle. Returns false if the cell
    // couldn't be carved (e.g. bypass-proof CellFlags.Solid), so the caller keeps old behavior.
    private bool YieldPlowSuppressedCellToVehicle(Vector2Int gp)
    {
        CarveDustByVehicle(gp, DustTimings.clearFadeOutSeconds);
        return !(TryGetCellState(gp, out var st) && st == DustCellState.Solid);
    }

    [Header("Tile Sizing")]
    [SerializeField] private float tileDiameterWorld = 1f;          // cached from dustfab.hitbox

    // ------------------------------------------------------------------
    // Authoritative grid (no pooling). The grid is the traffic cop.
    // Ownership contract:
    // CosmicDustGenerator owns: grid cell state (DustGridState), imprint dictionary, regrowth schedule.
    // CosmicDust owns: visual fields (_currentTint, energy units, sprite scale, collision state).
    // Generator drives CosmicDust via public API; CosmicDust never queries Generator directly.
    // When recycling a cell: call PrepareForReuse() on the CosmicDust component AND update the
    // grid via SetCellState() — both sides must agree or queries to either will diverge.
    // ------------------------------------------------------------------
    private readonly DustGridState _gridState = new();

    private MazePatternConfig _activeMazePattern;
    private readonly MazeTopologyService _mazeTopologyService = new();

    private HashSet<Vector2Int> _permanentClearCells = new HashSet<Vector2Int>();
    // Cells drained by a PhaseStar whose energy is "held" by a DiscoveryTrackNode: no regrow
    // until ReleaseHeldCells (node death) or a maze flush supersedes them.
    private readonly HashSet<Vector2Int> _heldRegrowCells = new HashSet<Vector2Int>();
    private Dictionary<Vector2Int, float> _carveAccumulator = new();
    // Persists the DustClearSource that triggered a cell's pending regrow, from clear-time
    // (ClearCell) through to regrow-time (CommitRegrowCell), so the flower bloom can be gated
    // to specific sources (VehiclePlow, CollectableBombBlast). Written whenever a regrow is
    // scheduled; read-and-removed once.
    private readonly Dictionary<Vector2Int, DustClearSource> _pendingRegrowSource = new();
    // The regrow delay recorded for a cell's pending regrow cycle, so keep-clear releases
    // (vehicle footprint/trail, star pocket, corridors) that re-request with no delay keep the
    // cycle's delay. With one constant delay (config.regrowDelaySeconds) this only matters if
    // an explicit override was passed; kept as the hook for the composition overhaul.
    // Cleared when the cell goes Solid.
    private readonly Dictionary<Vector2Int, float> _pendingRegrowDelay = new();
    private Coroutine _spawnRoutine;
    private DrumTrack drums;
    private PhaseTransitionManager phaseTransitionManager;

    // Density conservation: target solid count set at maze init; -1 = inactive.
    // Pattern oracle: wall cells intended by the current archetype. Null when no maze is active.
    private HashSet<Vector2Int> _mazePatternCells;
    // Cells currently transitioning in (Regrowing state). Added to Solid count
    // for committed-count checks so original cells are suppressed before
    // compensation cells finish growing in. Stored in _gridState.RegrowingCount.
    public float TileDiameterWorld
    {
        get => tileDiameterWorld;
        set => tileDiameterWorld = value;
    }
    [Header("Regrow Veto (Vehicle Overlap)")]
    [Tooltip("If a vehicle overlaps a cell, regrow/spawn is deferred to prevent collider penetration shoves.")]
    [SerializeField] private LayerMask vehicleMask;

    [SerializeField] private DustClaimManager dustClaims;

    // Back-compat hooks (no-op now that composite rebuilds are removed).

    /// <summary>
    /// Stops every coroutine that could still be animating dust in or out: maze-growth
    /// stagger, pending per-cell regrow-delay timers, in-flight void-grow, and in-flight
    /// commit-regrow. Shared by HardStopRegrowthForBridge (bridge transitions) and ClearMaze
    /// (any full-grid reset) so a stray coroutine can never survive a "the grid is now empty"
    /// moment regardless of which call path reached it.
    /// </summary>
    private void CancelAllInFlightDustCoroutines()
    {
        // Stop maze-growth/stagger routines tied to the outgoing motif.
        if (_spawnRoutine != null)
        {
            StopCoroutine(_spawnRoutine);
            _spawnRoutine = null;
        }

        // Stop every regrow-delay, commit-regrow and void-grow coroutine and the step queue.
        _regrow.CancelAll();
    }

    public void HardStopRegrowthForBridge(bool hideTransientDust = true)
    {
        _regrowthSuppressed = true;
        HideAllCarveSeeds();
        // Blocks revert before the bridge fades the maze (their ClearCell gate would otherwise
        // keep them standing through the fade).
        ReleaseRoleBlock();
        // The regenerated maze supersedes any node-held drain batches.
        _heldRegrowCells.Clear();

        CancelAllInFlightDustCoroutines();

        // Dismiss transient cells from the outgoing motif using the same dissipation visual as
        // vehicle carving — no abrupt pop/cut.
        EnsureCellGrid();
        if (_gridState.CellState != null && _gridState.CellGo != null)
        {
            for (int x = 0; x < _gridState.Width; x++)
            {
                for (int y = 0; y < _gridState.Height; y++)
                {
                    var st = _gridState.CellState[x, y];
                    if (st == DustCellState.PendingRegrow)
                    {
                        // Not yet visible — instant hide is fine.
                        _gridState.CellState[x, y] = DustCellState.Empty;
                        var go = _gridState.CellGo[x, y];
                        if (hideTransientDust && go != null)
                            HideCellGO(go);
                    }
                    else if (st == DustCellState.Regrowing)
                    {
                        // Was growing in — fade out instead of cutting off.
                        _gridState.CellState[x, y] = DustCellState.Clearing;
                        var go = _gridState.CellGo[x, y];
                        if (hideTransientDust && go != null)
                            FadeAndHideCellGO(go);
                    }
                    else if (st == DustCellState.Clearing)
                    {
                        // DissipateAndHideVisualOnly is already running — let it complete.
                        // OnDustVisualFadedOut will transition the state to Empty.
                    }
                }
            }
        }

        // CancelAllInFlightDustCoroutines above already emptied the controller's timers and
        // step queue; _regrowthSuppressed keeps new requests out until ResumeRegrowthAfterBridge.
    }

     public void ResumeRegrowthAfterBridge()
    {
        _regrowthSuppressed = false;
        // Motif begins: every role regrows normally. ClearMaze already reset this on a fresh
        // maze; a motif that grows in place (no ClearMaze) releases its leftover roles here.
        ResumeAllRoleRegrowth();
    }

    private void SetDustCollision(CosmicDust dust, bool _enabled)
        {
            if (dust == null) return;
            dust.SetTerrainColliderEnabled(_enabled);
        }

    public void DisableCellCollider(Vector2Int cell) => _colliderSuppression.DisableCellCollider(cell);

    public void SuppressCellColliderForPlow(Vector2Int cell) => _colliderSuppression.SuppressCellColliderForPlow(cell);

    private bool IsKeepClearCell(Vector2Int cell) => dustClaims != null && dustClaims.IsBlocked(cell);

    private bool HasCellFlag(Vector2Int cell, CellFlags flag) => _registry.HasCellFlag(cell, flag);
    private void SetCellFlag(Vector2Int cell, CellFlags flag) => _registry.SetCellFlag(cell, flag);
    private bool ClearCellFlag(Vector2Int cell, CellFlags flag) => _registry.ClearCellFlag(cell, flag);

    public void SetVehicleKeepClear(int ownerId, Vector2Int centerCell, int radiusCells, bool forceRemoveExisting, float forceRemoveFadeSeconds = 0.20f) =>
        _vehicleReservation.SetVehicleKeepClear(ownerId, centerCell, radiusCells, forceRemoveExisting, forceRemoveFadeSeconds);

    public void ReleaseVehicleKeepClear(int ownerId) => _vehicleReservation.ReleaseVehicleKeepClear(ownerId);
    private void Start()
    {
        // In some scenes the generator may be instantiated before the GameFlowManager
        // is fully ready. We do a best-effort bind here, and also lazily re-bind elsewhere.
        _imprints.EnsureAllocated();
        // Dust brightness legibility (CosmicDust.Legibility.cs) must darken exactly like the
        // spawn-time hidden-role preview (ApplyHiddenColorPreview).
        CosmicDust.SetLegibilityParams(LookCfg.hiddenRoleColorDarken01, !LookCfg.hideDustColorAtSpawn);
        // Core/haze split (CosmicDust.CoreHaze.cs) — must precede the first cell Instantiate.
        CosmicDust.SetCoreHazeParams(LookCfg.dustCoreEnabled, LookCfg.dustCoreFootprintMul, LookCfg.dustCoreScatter,
                                     LookCfg.dustCoreEmissionMul, LookCfg.dustCoreAlphaMul, LookCfg.dustHazeAlphaMul,
                                     LookCfg.dustCoreParticleSize);
        CosmicDust.SetHardnessGrainParams(LookCfg.hardnessGrainEnabled, LookCfg.coreSoftEmissionMul,
                                          LookCfg.coreHardEmissionMul, LookCfg.coreHardSizeMul);
        TryEnsureRefs();
        EnsureCellGrid();
        // Init extracted systems (no pooling/legacy queues required).
        if (_tintDiffusionSystem == null)
            _tintDiffusionSystem = new CosmicDustTintDiffusionSystem(
                cell => { // If a DiscoveryTrackNode has imprinted this cell, keep that tint stable until something else changes it.
                    if (_imprints != null && _imprints.ContainsKey(cell)) 
                        return null; 
                    TryGetDustAt(cell, out var d); 
                    return d;
                },
                GetCellVisualColor);

        // Flow field sizing is lazy and handled in Update once drums is valid.
    }
    // Created on first use; lives for the generator's lifetime (bridges/maze resets call
    // CancelAll instead of dropping it). Delegates read config/drums lazily.
    private CosmicDustRegrowthController _regrowBacking;
    private CosmicDustRegrowthController _regrow => _regrowBacking ??= new CosmicDustRegrowthController(
        host: this,
        isInBounds: IsInBounds,
        isPermanentClear: gp => _permanentClearCells.Contains(gp),
        hasDustAt: HasDustAt,
        isKeepClearCell: IsKeepClearCell,
        isRegrowBlocked: IsRegrowBlocked,
        tryGetPendingRegrow: gp => TryGetCellState(gp, out var st) && st == DustCellState.PendingRegrow,
        setCellEmpty: gp => SetCellState(gp, DustCellState.Empty),
        setCellPendingRegrow: gp => SetCellState(gp, DustCellState.PendingRegrow),
        commitRegrowCell: CommitRegrowCell,
        getRegrowVetoRetryDelaySeconds: () => Mathf.Max(0.05f, config.regrowVetoRetryDelaySeconds),
        getRegrowCellsPerStep: () => Mathf.Max(0, config.regrowCellsPerStep));

    /// <summary>
    /// The one regrow veto, checked by the delay coroutine, the step gate and CommitRegrowCell
    /// (before grow-in and again before going Solid). A cell may not regrow while it is:
    /// claimed / keep-clear (DustClaimManager),
    /// occupied by a collectable, unavailable on the spawn grid (nodes, notes, record vault),
    /// or under a vehicle. Permanent clears are handled separately (they end the cycle).
    /// </summary>
    private bool IsRegrowBlocked(Vector2Int gp) => RegrowVetoAt(gp) != RegrowVeto.None;

    private enum RegrowVeto { None, KeepClear, Note, Vault, SpawnGrid, Star, Ship }

    // The one list of regrow vetoes; IsRegrowBlocked and the stuck-seed log (Seeds.cs) both read it.
    private RegrowVeto RegrowVetoAt(Vector2Int gp)
    {
        if (IsKeepClearCell(gp) && !IsOwnFoodInStarPocket(gp)) return RegrowVeto.KeepClear;
        if (!Collectable.IsCellFreeStatic(gp)) return RegrowVeto.Note;
        if (drums == null || !drums.IsSpawnCellAvailable(gp.x, gp.y))
            return IsRecordVaultCell(gp) ? RegrowVeto.Vault : RegrowVeto.SpawnGrid;
        if (IsStarOverlappingCell(gp)) return RegrowVeto.Star;
        return IsVehicleOverlappingCell(gp) ? RegrowVeto.Ship : RegrowVeto.None;
    }

    // A Star's keep-clear pocket doesn't block its OWN food (playtest 12-13): a carve bud of the
    // Star's attuned role may regrow inside the pocket, because the Star eats it. Without this, a
    // Curious Star (standoff ~1.25 cells, pocket radius 3) kept every Bass cell the player carved
    // near it from ever blooming. Only when the pockets are the cell's sole claims and every one
    // belongs to a Star of that role; other roles' dust, plain (budless) regrowth, ship pockets and
    // notes are still vetoed, and the Star-body overlap veto below still applies. The surplus gate
    // (KeepCarveOpenAsSurplus) caps how many buds regrow at the Star's need + 2, which bounds how
    // much solid dust can come back around it.
    private bool IsOwnFoodInStarPocket(Vector2Int gp)
    {
        if (!_pendingRegrowSource.TryGetValue(gp, out var src) || !IsBloomingSource(src)) return false;
        var role = GetProspectiveRegrowRole(gp);
        if (role == MusicalRole.None) return false;
        return _vehicleReservation.IsClaimedOnlyByStarPocketsAccepting(gp,
            owner => owner is PhaseStarDustAffect affect && affect != null && affect.AttunedRole == role);
    }

    // A visible (solid) Star must never have dust regrow on it: the cell's collider would turn on
    // inside the body and physics would pop the Star out (STAR_NODE_MOTION_AUDIT S10).
    private bool IsStarOverlappingCell(Vector2Int gp)
    {
        var stars = PhaseStar.Live;
        if (stars.Count == 0 || drums == null) return false;
        float half = Mathf.Max(0.01f, drums.GetCellWorldSize()) * 0.5f;
        Vector2 c = drums.GridToWorldPosition(gp);
        foreach (var star in stars)
        {
            if (star == null) continue;
            var motion = star.Motion;
            if (motion == null || motion.IsParked) continue;
            float r = motion.BodyRadius + half * 0.2f; // small skin
            Vector2 p = motion.transform.position;
            // Circle vs cell square.
            float dx = Mathf.Max(Mathf.Abs(p.x - c.x) - half, 0f);
            float dy = Mathf.Max(Mathf.Abs(p.y - c.y) - half, 0f);
            if (dx * dx + dy * dy < r * r) return true;
        }
        return false;
    }

    private void TryEnsureRefs()
    {
        if (drums != null && phaseTransitionManager != null) return;

        if (Gfm == null) return;

        if (drums == null) drums = GameRefs.Drums;
        if (phaseTransitionManager == null) phaseTransitionManager = GameRefs.Phases;
    }
    public void ManualStart()
    {
        drums = GameRefs.Drums;
        TryEnsureRefs();
        if (dustClaims == null) dustClaims = FindAnyObjectByType<DustClaimManager>();
        if (_tintDiffusionSystem == null)
            _tintDiffusionSystem = new CosmicDustTintDiffusionSystem(
                cell =>
                {
                    TryGetDustAt(cell, out var d); 
                    if (GameFlowManager.VerboseLogging) Debug.Log($"[DUST] {d.name} with {GetCellVisualColor(cell)}");
                    return d;
                },
                GetCellVisualColor);
        
    }
    
    void Update()
    {
        TryEnsureRefs();

        if (!_cellGridReady)
        {
            EnsureCellGrid();
            _cellGridReady = (_gridState.CellGo != null); // or a stronger condition
            if (!_cellGridReady) return;
        }

        if (!drums) return;
        _colliderSuppression.Tick();
        if (_regrowthSuppressed)
            return;
        // Tint diffusion: keep visual seams soft around recent changes.
        ProcessTintDiffusion(Time.deltaTime);
        TickRoleStarvationGuard(); // failed-discovery backstop (RoleRegrowth.cs)

        if (drums == null) return;


        // Regrow step gate: promote PendingRegrow -> Regrowing/Solid rhythmically on drum steps.
        _regrow.ProcessStepGate(drums.currentStep);
    }

    private bool IsVehicleOverlappingCell(Vector2Int gp) => _colliderSuppression.IsVehicleOverlappingCell(gp);

    private IEnumerator CommitRegrowCell(Vector2Int gp)
    {
        if (_regrowthSuppressed)
        {
            if (TryGetCellGo(gp, out var existing) && existing != null)
                HideCellGO(existing);

            SetCellState(gp, DustCellState.Empty);
            _regrow.CommitFinished(gp);
            yield break;
        }

        // Shared regrow veto (IsRegrowBlocked) — conditions may have changed since the step
        // gate dequeued this cell. Re-enqueue as PendingRegrow so the step gate retries later.
        if (_regrow.IsRegrowBlocked(gp))
        {
            SetCellState(gp, DustCellState.PendingRegrow);
            EnqueueStepRegrow(gp);
            _regrow.CommitFinished(gp);
            yield break;
        }

        var go = GetOrCreateCellGO(gp);
        if (go == null) { _regrow.CommitFinished(gp); yield break; }
        if (!go.activeSelf)
            go.SetActive(true);
        // Visual comes back first.
        SetCellState(gp, DustCellState.Regrowing);
        CosmicDust dust = null;
        MusicalRole regrowRole = MusicalRole.None;
        ClearCellFlag(gp, CellFlags.PlayerCarved);
        if (go.TryGetComponent<CosmicDust>(out dust) && dust != null)
        {
            dust.PrepareForReuse();
            dust.InitializeVisuals(DustTimings);
            dust.SetGrowInDuration(DustTimings.regrowParticleGrowInSeconds);

            ClearCellFlag(gp, CellFlags.ZapForceGray);
            regrowRole = _roleDensity.ResolveRegrowRole(gp);
            ClearCellFlag(gp, CellFlags.ForceGrayRegrow);
            // TEMP DIAGNOSTIC: pin down the dust-color-drift-on-regrow report.
            if (GameFlowManager.VerboseLogging)
            {
                DustImprint diagImp = default;
                bool hadImprint = _imprints != null && _imprints.TryGetValue(gp, out diagImp);
                Debug.Log($"[CommitRegrowCell] gp={gp} hadImprint={hadImprint} " +
                    $"existingRole={(hadImprint ? diagImp.role.ToString() : "n/a")} " +
                    $"existingHiddenRole={(hadImprint ? diagImp.hiddenRole.ToString() : "n/a")} " +
                    $"resolvedRegrowRole={regrowRole}");
            }

            // --- Color from role profile (authoritative source) ---
            var roleProfile = _roleDensity.GetResolvedRoleProfile(regrowRole);
            Color regrowTint = (roleProfile != null) ? roleProfile.GetRandomVoiceColor() : LookCfg.mazeTint;

            // Which DustClearSource triggered this regrow cycle — determines whether the
            // flower bloom tell is allowed to show (VehiclePlow only).
            // Read only — NOT removed here. If the post-delay gate below bounces this cell back
            // to PendingRegrow (vehicle overlap / keep-clear), the step-gate retry must still see
            // VehiclePlow, or the retried regrow loses its flower bud and the role never becomes
            // star-eligible. Removed once the cell actually commits Solid (registry callback).
            _pendingRegrowSource.TryGetValue(gp, out var regrowSource);

            // Write / update the imprint so future regrows of this cell remember the role.
            // Preserve hiddenRole (permanent Voronoi ground-truth) across the rewrite.
            _imprints.EnsureAllocated();
            _imprints.TryGetValue(gp, out var existingImp);

            _imprints[gp] = new DustImprint
            {
                color               = regrowTint,
                carveResistance01   = (roleProfile != null ? roleProfile.carveResistance01 : config.noneCarveResistance01),
                drainResistance01   = (roleProfile != null ? roleProfile.drainResistance01 : config.noneDrainResistance01),
                maxEnergyUnits      = roleProfile != null ? 1 : config.noneMaxEnergyUnits,
                role                = regrowRole,
                healDelay           = 0f,
                hiddenRole          = existingImp.hiddenRole,
            };

            var resistance = ResolveResistanceProfile(gp, regrowRole, context: "CommitRegrowCell");
            dust.clearing.drainResistance01 = resistance.drainResistance01;
            // Every dust cell is 1 HP (2026-11-23): regrown/flowered cells used to take the role's
            // maxEnergyUnits (up to 10) while first-growth cells had 1, so the same colour carved
            // 5-10x slower once it had regrown. Hardness is carveResistance01 alone.
            int maxUnits = roleProfile != null ? 1 : config.noneMaxEnergyUnits;
            // Brightness: PrepareForReuse zeroed the grow-in alpha ramp and Begin() below runs it
            // over the grow duration, so the full-brightness writes below (and the collider-enable
            // write after the settle delay) all fade in instead of popping.
            // Regrow at full charge. baseAlpha is a rendering knob, not a charge fraction —
            // passing regrowTint.a here previously let baseAlpha*maxEnergyUnits round to 0
            // energy for some role profiles, leaving them permanently un-driveable.
            dust.ApplyRoleAndCharge(regrowRole, regrowTint, 1f, maxUnits);

            if ((regrowSource == DustClearSource.VehiclePlow || regrowSource == DustClearSource.CollectableBombBlast)
                && regrowRole != MusicalRole.None)
                dust.BloomFlower(regrowTint);

            if (regrowRole == MusicalRole.None)
                _imprints.ApplyHiddenHintToDust(gp, dust, _resolveRoleProfileDelegate);

            Color denyColor = Color.darkGray;
            if (roleProfile != null)
            {
                var shadow = roleProfile.Presentation.dustColors.shadowColor;
                denyColor = (shadow != Color.clear && shadow != Color.magenta) ? shadow : Color.darkGray;
            }
            dust.SetFeedbackColors(Color.white, denyColor);
            dust.Begin();
            SetDustCollision(dust, false);
        }

        // Let the visual settle before collisions are reintroduced.
        if (config.regrowColliderEnableDelaySeconds > 0f)
            yield return GetRegrowColliderDelayWait(config.regrowColliderEnableDelaySeconds);

        // Abort if conditions changed.
        if (_permanentClearCells.Contains(gp))
        {
            SetCellState(gp, DustCellState.Empty);
            FadeAndHideCellGO(go);
            _regrow.CommitFinished(gp);
            yield break;
        }

        if (_regrow.IsRegrowBlocked(gp))
        {
            SetCellState(gp, DustCellState.PendingRegrow);
            FadeAndHideCellGO(go);              // stays active, but invisible + non-colliding
            EnqueueStepRegrow(gp);
            _regrow.CommitFinished(gp);
            yield break;
        }

        SetCellState(gp, DustCellState.Solid); // solid-transition callback clears pending source/delay
        if (dust != null)
        {
            dust.EnsureMinSolidAlpha(0.30f);
            SetDustCollision(dust, true);
        }
        _regrow.CommitFinished(gp);
    }

    // One shared WaitForSeconds instead of one per regrowing cell (it's immutable, so sharing is
    // safe); rebuilt only if the config value changes.
    private WaitForSeconds _regrowColliderDelayWait;
    private float _regrowColliderDelayWaitSeconds = -1f;
    private WaitForSeconds GetRegrowColliderDelayWait(float seconds)
    {
        if (_regrowColliderDelayWait == null || !Mathf.Approximately(seconds, _regrowColliderDelayWaitSeconds))
        {
            _regrowColliderDelayWait = new WaitForSeconds(seconds);
            _regrowColliderDelayWaitSeconds = seconds;
        }
        return _regrowColliderDelayWait;
    }

    private void EnqueueStepRegrow(Vector2Int gp) => _regrow.EnqueueStepRegrow(gp);


    // ------------------------------------------------------------------
    // Authoritative cell grid helpers
    // ------------------------------------------------------------------
    // EnsureCellGrid runs from every TryGetCellState/TryGetCellGo/SetCellState call, and those
    // are hit thousands of times per frame by grid searches. Once a frame has confirmed the grid
    // matches the current DrumTrack's dimensions, skip the re-check for the rest of that frame.
    private int _cellGridOkFrame = -1;
    private DrumTrack _cellGridOkDrums;

    private void EnsureCellGrid()
{
    if (_cellGridOkFrame == Time.frameCount && drums != null && ReferenceEquals(drums, _cellGridOkDrums)
        && _gridState.CellGo != null)
        return;

    _permanentClearCells ??= new HashSet<Vector2Int>();
    _imprints.EnsureAllocated(256);


    TryEnsureRefs();

    if (!drums)
    {
        drums = Gfm != null ? Gfm.ResolveDrumTrack() : FindAnyObjectByType<DrumTrack>();
        if (!drums) return;
    }

    int w, h;
    try
    {
        w = drums.GetSpawnGridWidth();
        h = drums.GetSpawnGridHeight();
    }
    catch (NullReferenceException)
    {
        return;
    }

    if (w <= 0 || h <= 0) return;
    _cellGridOkFrame = Time.frameCount;
    _cellGridOkDrums = drums;
    if (_gridState.CellGo != null && _gridState.Width == w && _gridState.Height == h) return;

    _gridState.Allocate(w, h);
    _registry.GoToCell.Clear();

    var root = (activeDustRoot != null) ? activeDustRoot : transform;
    var existing = root.GetComponentsInChildren<CosmicDust>(true);

    for (int i = 0; i < existing.Length; i++)
    {
        var d = existing[i];
        if (d == null) continue;

        var go = d.gameObject;
        Vector2Int gp = drums.WorldToGridPosition(go.transform.position);
        if ((uint)gp.x >= (uint)w || (uint)gp.y >= (uint)h) continue;

        if (_gridState.CellGo[gp.x, gp.y] != null && _gridState.CellGo[gp.x, gp.y] != go)
        {
            FadeAndHideCellGO(go);
            continue;
        }

        _gridState.CellGo[gp.x, gp.y] = go;
        _gridState.CellDust[gp.x, gp.y] = d;
        _registry.GoToCell[go] = gp;

        go.transform.position = drums.GridToWorldPosition(gp);
        d.SetCellSizeDrivenScale(Mathf.Max(0.001f, drums.GetCellWorldSize()), LookCfg.dustFootprintMul, cellClearanceWorld);

        bool blocks =
            d.terrainCollider != null &&
            d.terrainCollider.enabled &&
            !d.terrainCollider.isTrigger &&
            go.activeInHierarchy;

        _gridState.CellState[gp.x, gp.y] = blocks ? DustCellState.Solid : DustCellState.Empty;
    }
}

    public bool TryGetCellGo(Vector2Int gp, out GameObject go)
    {
        EnsureCellGrid();
        return _registry.TryGetCellGo(gp, out go);
    }

    public bool TryGetCellState(Vector2Int gp, out DustCellState st)
    {
        EnsureCellGrid();
        return _registry.TryGetCellState(gp, out st);
    }
    private void SetCellState(Vector2Int gp, DustCellState st)
    {
        EnsureCellGrid();
        _registry.SetCellState(gp, st);
    }
    /// <summary>
    /// Called by CosmicDust when its fade-out completes. Finalizes the
    /// authoritative cell as Empty and hides the GO. This replaces pooling.
    /// </summary>
    public bool HasDustAt(Vector2Int gridPos)
    {
        return TryGetCellState(gridPos, out var st) && st == DustCellState.Solid;
    }

    /// <summary>
    /// Populates <paramref name="results"/> with every Solid cell whose CosmicDust role is not None.
    /// Clears the list before filling.
    /// </summary>
    public void GetColoredDustCells(List<Vector2Int> results) => _registry.GetColoredDustCells(results);
    private bool IsInBounds(Vector2Int gp) => _registry.IsInBounds(gp);
    /// <summary>Public bounds check for recovery code (off-grid cells are never "empty").</summary>
    public bool IsCellInBounds(Vector2Int gp) => _registry.IsInBounds(gp);
    /// <summary>The registry's own cell for a dust GameObject (not re-derived from its world position).</summary>
    public bool TryGetCellOfDust(GameObject go, out Vector2Int gp)
    {
        gp = default;
        return go != null && _registry.GoToCell.TryGetValue(go, out gp);
    }

    /// <summary>
    /// Wraps a grid coordinate toroidally when <see cref="toroidal"/> is enabled.
    /// Returns the input unchanged in non-toroidal mode.
    /// </summary>
    public Vector2Int WrapCell(Vector2Int gp) => _registry.WrapCell(gp);

    private Color GetCellVisualColor(Vector2Int cell)
    {
        // DiscoveryTrackNode imprint should override everything while it's present.
        if (_imprints != null && _imprints.TryGetValue(cell, out var imp))
            return imp.color;

        // Only treat live dust tint as authoritative when the cell is actually Solid.
        // (During PendingRegrow/Regrowing/Clearing, the dust GO may exist but its tint/alpha
        // is in flux and should not override maze tint.)
        if (TryGetCellState(cell, out var st) && st == DustCellState.Solid)
        {
            if (TryGetDustAt(cell, out var dust) && dust != null)
                return dust.RestTintRaw;
        }

        // Default: current maze tint (CosmicDustLookConfig.mazeTint).
        return LookCfg.mazeTint;
    }

    private DustResistanceProfile ResolveResistanceProfile(Vector2Int cell, MusicalRole fallbackRole, string context) =>
        _resistance.Resolve(cell, fallbackRole, context);

    public float GetLiveCarveResistance01(Vector2Int cell) => _resistance.GetLiveCarveResistance01(cell);

    // Carve resistance shown as the dust core's grain (CosmicDust.CoreHaze.cs). Runs on every
    // transition to Solid (maze spawn, regrow, void growth), after the cell's role/imprint is set;
    // the resolver reads revealed role > hidden role > baked imprint, so uncarved territory
    // already shows how hard it is.
    private void RefreshHardnessVisual(Vector2Int cell)
    {
        if (TryGetDustAt(cell, out var dust) && dust != null)
            dust.SetHardness01(GetLiveCarveResistance01(cell));
    }

    // Fraction of the grid currently Solid, for callers that want to pace/throttle spawning
    // (e.g. GravityVoidController) as a motif's dust accumulates.
    public float GetSolidFraction()
    {
        int w = _gridState.Width;
        int h = _gridState.Height;
        if (w <= 0 || h <= 0) return 0f;
        return Mathf.Clamp01(_roleDensity.TotalSolidCount() / (float)(w * h));
    }

    // Claims a persistent, guaranteed-open lane between each vehicle's current cell and the
    // phase's objective cell (the PhaseStar). Call once per phase/motif start after the maze has
    // been (re)generated; recomputing releases any cells that fell out of the new corridor.
    public void SetTravelCorridors(IReadOnlyList<Vector2Int> fromCells, Vector2Int toCell, int radiusCells = 1) =>
        _corridorReservation.SetCorridors(fromCells, toCell, radiusCells);

    // Same as above, but keeps a simultaneous guaranteed lane open to every destination cell
    // (used by the path-choice interstitial, where each exit must stay reachable at once).
    public void SetTravelCorridors(IReadOnlyList<Vector2Int> fromCells, IReadOnlyList<Vector2Int> toCells, int radiusCells = 1) =>
        _corridorReservation.SetCorridors(fromCells, toCells, radiusCells);

    public void ClaimVehicleTrailCell(int ownerId, Vector2Int cell, float ttlSeconds) =>
        _vehicleReservation.ClaimTrailCell(ownerId, cell, ttlSeconds);

    public void ReleaseVehicleTrailCell(int ownerId, Vector2Int cell) =>
        _vehicleReservation.ReleaseTrailCell(ownerId, cell);

    public bool TryGetDustAt(Vector2Int cell, out CosmicDust dust) {
        dust = null;
        if (!TryGetCellGo(cell, out var go) || go == null) return false;
        return go.TryGetComponent(out dust) && dust != null;
    }

    public Color MazeColor()
    {
        return LookCfg.mazeTint;
    }

    public Color InertBlockColor()
    {
        return LookCfg.inertBlockTint;
    }
    public void ApplyActiveRoles(MotifProfile motif)
    {
        _roleDensity.SetActiveRoles(motif?.GetActiveRoles());
        _roleDensity.SetActiveVoices(motif);
        _carveEnergy.Reset();
    }

    // Pooled, role-weighted recent vehicle-carve energy (0..1) — the drum intensity throttle.
    private readonly CarveEnergyAccumulator _carveEnergy = new CarveEnergyAccumulator();
    public float GetCarveEnergy01(float halfLifeSeconds, float saturation)
        => _carveEnergy.GetEnergy01(halfLifeSeconds, saturation);

    public MusicalRole GetZoneRole(Vector2Int cell) => _registry.GetZoneRole(cell);

    public void ApplyProfile(PhaseStarBehaviorProfile profile)
    {
        if (profile == null) return;

        _resistance.ClearLoggedContexts();

        // If dust already exists (e.g., generator persists between phases), immediately
        // nudge visuals to match the new profile so we don't leave any tiles at prefab/default.
        RetintExisting(seconds: 0.20f);
    }
    
    public void RetintExisting(float seconds = 0.35f) {
        if (!isActiveAndEnabled) return;
        // If this generator is active but its GameObject is not in hierarchy (parent disabled), also bail.
        if (!gameObject.activeInHierarchy) return;

        // Primary: iterate the authoritative grid.
        if (_cellGridReady && _gridState.CellGo != null)
        {
            for (int x = 0; x < _gridState.Width; x++)
            {
                for (int y = 0; y < _gridState.Height; y++)
                {
                    var go = _gridState.CellGo[x, y];
                    if (!go) continue;
                    if (!go.activeInHierarchy) continue;

                    var d = _gridState.CellDust != null ? _gridState.CellDust[x, y] : go.GetComponent<CosmicDust>();
                    if (d == null) continue;
                    if (!d.isActiveAndEnabled) continue;

                    // Skip cells that carry a role imprint — their color is authoritative
                    // (set by BuildMazeRoleImprints / DiscoveryTrackNode carve). Overwriting them with
                    // LookCfg.mazeTint (a flat gray) would erase the 4-color Voronoi layout.
                    // Also skip cells still hidden (role == None) but carrying a hiddenRole — those
                    // show ApplyHiddenColorPreview's darkened preview, not a flat-gray placeholder;
                    // erasing it here was silently reverting every not-yet-carved cell to gray
                    // shortly after spawn, since this guard only used to check the revealed role.
                    // Also skip exact-count mode's generic-fill cells (hiddenRoleIsGenericFill) —
                    // their color is already authoritative (set once by SetHiddenRoleGenericFill to
                    // either genericFillTint or mazeTint per the never-regrow split) even though
                    // hiddenRole stays None for both sub-types since generic fill isn't role-owned.
                    var gp = new Vector2Int(x, y);
                    if (_imprints != null && _imprints.TryGetValue(gp, out var imp)
                        && (imp.role != MusicalRole.None || imp.hiddenRole != MusicalRole.None || imp.hiddenRoleIsGenericFill))
                        continue;

                    d.RetintOverManaged(seconds, LookCfg.mazeTint);
                }
            }
            return;
        }

        // Fallback: if the grid isn't ready yet, scan children under the dust root.
        // This preserves behavior during early initialization / phase transitions.
        if (activeDustRoot != null)
        {
            var dusts = activeDustRoot.GetComponentsInChildren<CosmicDust>(includeInactive: false);
            for (int i = 0; i < dusts.Length; i++)
            {
                var d = dusts[i];
                if (d == null) continue;
                if (!d.isActiveAndEnabled) continue;

                if (d.Role != MusicalRole.None) continue;

                // Same hiddenRole-preview / generic-fill check as the primary path above — d.Role
                // alone can't distinguish a darkened-preview or generic-fill cell from plain gray
                // filler, so resolve grid coords to consult the imprint.
                if (drums != null && _imprints != null)
                {
                    var gp = drums.WorldToGridPosition(d.transform.position);
                    if (_imprints.TryGetValue(gp, out var imp)
                        && (imp.hiddenRole != MusicalRole.None || imp.hiddenRoleIsGenericFill))
                        continue;
                }

                d.RetintOverManaged(seconds, LookCfg.mazeTint);
            }
        }
    }
    /// <summary>
    /// Removes dust topology immediately (opens corridor) but fades visuals and pools afterward.
    /// Boost carving should use this, NOT DespawnDustAt.
    /// </summary>
    public void SetReservedVehicleCells(IReadOnlyList<Vector2Int> cells) => _vehicleReservation.SetReservedVehicleCells(cells);
    private bool IsWorldPositionInsideScreen(Vector3 worldPos)
    {
        var cam = Camera.main;
        if (!cam) return true; // don't cull if camera not ready

        Vector3 viewport = GameplayFrame.WorldToViewport(worldPos); // unzoomed frame

        // NEW: if point is behind/at camera plane, don't trust x/y.
        if (viewport.z <= 0.001f) return false;

        return viewport.x >= 0f && viewport.x <= 1f &&
               viewport.y >= 0f && viewport.y <= 1f;
    }

    private void MarkTintDirty(Vector2Int center, int radius)
    {
        if (_tintDiffusionSystem == null) return;
        _tintDiffusionSystem.MarkDirty(center, radius);
    }
    private void ProcessTintDiffusion(float dt)
    {
        if (!LookCfg.enableTintDiffusion) return;
        if (_tintDiffusionSystem == null) return;
        _tintDiffusionSystem.Tick(
            dt: dt,
            enabled: LookCfg.enableTintDiffusion,
            maxCellsPerTick: LookCfg.tintDiffusionMaxCellsPerTick,
            neighborRadius: LookCfg.tintDiffusionRadius,
            strength: LookCfg.tintDiffusionStrength,
            minDelta: LookCfg.tintDiffusionMinDelta,
            propagateOnChange: LookCfg.tintDiffusionPropagateOnChange,
            intervalSeconds: LookCfg.tintDiffusionInterval);
    }
    /// <summary>
    /// Returns true if any solid dust cell's component Role is non-None.
    /// Consistent with GetColoredDustCells so the star arms only when actual colored
    /// (vehicle-carved) cells exist — not just when imprints have been promoted.
    /// </summary>
    public bool HasAnyDustWithRole() => _registry.FlowerCountAnyRole() > 0;

    public bool HasAnyDustWithRole(MusicalRole role) => _registry.FlowerCount(role) > 0;

    /// <summary>This frame's bloomed (star-drainable) cells of one role, from the shared
    /// once-per-frame scan. Read-only; do not hold across frames.</summary>
    public IReadOnlyList<Vector2Int> GetFlowerCells(MusicalRole role) => _registry.GetFlowerCells(role);

    public int FlowerCount(MusicalRole role) => _registry.FlowerCount(role);

    // Paints existing dust with a role (DiscoveryTrackNode exhaust trail; both callers are
    // currently commented out). Does NOT create new dust — only paints cells that already have
    // solid terrain. Exhaust cells are 1 unit, full charge, like every other role cell (the
    // 2026-11-23 1-HP rule), so a painted cell carves the same as a grown one.
    public void PaintDustExhaust(Vector2Int cell, MusicalRole role)
    {
        if (!TryGetCellState(cell, out var st) || st != DustCellState.Solid) return;
        var profile = _roleDensity.GetResolvedRoleProfile(role);
        if (profile == null) return;

        Color color = profile.GetBaseColor();
        const int maxUnits = 1;

        // Update imprint so regrowth remembers the role assignment. Keep the cell's permanent
        // hidden (Voronoi) role; a bare new DustImprint would reset it to default(MusicalRole) = Bass.
        bool hadImp = _imprints.TryGetValue(cell, out var priorImp);
        _imprints[cell] = new DustImprint
        {
            role                    = role,
            hiddenRole              = hadImp ? priorImp.hiddenRole : MusicalRole.None,
            hiddenVoiceIndex        = hadImp ? priorImp.hiddenVoiceIndex : 0,
            hiddenRoleIsGenericFill = hadImp && priorImp.hiddenRoleIsGenericFill,
            color              = color,
            carveResistance01  = profile.carveResistance01,
            drainResistance01  = profile.drainResistance01,
            maxEnergyUnits     = maxUnits
        };

        if (TryGetDustAt(cell, out var dust))
        {
            var resistance = ResolveResistanceProfile(cell, role, context: "PaintDustExhaust");
            dust.clearing.drainResistance01 = resistance.drainResistance01;
            dust.ApplyRoleAndCharge(role, color, 1f, maxUnits);
            dust.SyncParticleColor();
            dust.SetHardness01(resistance.carveResistance01);
        }
    }

}
