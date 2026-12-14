using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed partial class PhaseStarDustAffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Material tentacleMaterial;

    [Tooltip("Shared PhaseStar tuning (Resources/Config/Phase & Star/Gameplay/PhaseStarConfig). Unassigned = that asset is loaded.")]
    [SerializeField] private PhaseStarConfig config;
    private PhaseStarConfig _cfg;
    private PhaseStarConfig Cfg => _cfg ??= PhaseStarConfig.OrDefault(config, this);
    [Tooltip("How the star looks. Optional; empty = Resources/Config/Phase & Star/Visual/PhaseStarLookConfig.")]
    [SerializeField] private PhaseStarLookConfig lookConfig;
    private PhaseStarLookConfig _lookCfg;
    private PhaseStarLookConfig LookCfg => _lookCfg ??= PhaseStarLookConfig.OrDefault(lookConfig, this);
    // Shared tuning (PhaseStarConfig → 5. Tentacles)
    private float minContactTime => Cfg.minContactTime;
    private float colorTransitionTime => LookCfg.colorTransitionTime;
    private float drainBuildupSeconds => Cfg.drainBuildupSeconds;
    private float siphonTravelSeconds => LookCfg.siphonTravelSeconds;
    private float siphonBrightness => LookCfg.siphonBrightness;
    private float tentacleGrowSpeed => Cfg.tentacleGrowSpeed;
    private float tentacleRetractSpeed => Cfg.tentacleRetractSpeed;
    private float tentacleFlowSpeed => LookCfg.tentacleFlowSpeed;
    private float tentacleWidth => LookCfg.tentacleWidth;
    private float dissolveDuration => Cfg.dissolveDuration;
    private int fallbackTentaclesPerRole => Cfg.fallbackTentaclesPerRole;
    private int invalidTargetRetryFrames => Cfg.invalidTargetRetryFrames;
    private float invalidTargetRetryMs => Cfg.invalidTargetRetryMs;
    private float growingRootAlpha => LookCfg.growingRootAlpha;
    private float growingTipAlpha => LookCfg.growingTipAlpha;
    private float drainingBaseAlpha => LookCfg.drainingBaseAlpha;
    private float boreSeconds => Cfg.boreSeconds;
    private float boreFadeSeconds => Cfg.boreFadeSeconds;
    private float boreTimeout => Cfg.boreTimeout;
    private float vineFollowSharpness => LookCfg.vineFollowSharpness;
    private float vineMeander => Cfg.vineMeander;
    private float vineMeanderMaxCells => Cfg.vineMeanderMaxCells;
    private float vineMeanderSpacingCells => Cfg.vineMeanderSpacingCells;
    private float vineRootSlackCells => Cfg.vineRootSlackCells;
    private float proximityMaxDrainSpeedup => Cfg.proximityMaxDrainSpeedup;
    private float proximityFullCells => Cfg.proximityFullCells;
    private float noiseAmp => LookCfg.noiseAmp;
    private float noiseSpeed => LookCfg.noiseSpeed;
    private float weaveAmplitude => LookCfg.weaveAmplitude;
    private float weaveWavelength => LookCfg.weaveWavelength;
    private float weaveSpeed => LookCfg.weaveSpeed;
    private bool shimmerEnabled => LookCfg.shimmerEnabled;
    private float shimmerRatePerUnit => LookCfg.shimmerRatePerUnit;
    private float shimmerLifetime => LookCfg.shimmerLifetime;
    private float shimmerSize => LookCfg.shimmerSize;
    private float shimmerAlpha => LookCfg.shimmerAlpha;
    private float interTentacleStartInterval => Cfg.interTentacleStartInterval;

    private const int   SplinePoints      = 32;
    private const float KeepClearTick     = 0.15f;
    private const float DrainFlashDuration = 0.15f;
    private const float DiamondTipOffset  = 0.3f;

    private enum TentacleState
    {
        Idle,
        Growing,
        Draining,
        Retracting,
        Dissolving
    }

    private sealed class Tentacle
    {
        public MusicalRole role;
        public int tipIndex;
        public TentacleState state = TentacleState.Idle;
        public Vector2Int targetCell;
        public Vector2 targetWorldPos;
        public Vector2 tipPos;
        public LineRenderer line;
        public ParticleSystem shimmerPS;
        public float flowOffset;
        public Vector3[] linePts;
        public Gradient gradient;

        public float growProgress;
        public float contactTimer;
        public float dissolveTimer;
        public float alphaScale = 1f;
        public float drainFlashTimer;
        public bool notifiedDrainLock;
        public int lineIndexInRole;
        public int invalidTargetFrames;
        public float invalidTargetMs;
        public bool clearStarted;
        public bool buildupStarted;
        public float effectiveBuildupSeconds; // drainBuildupSeconds × cell HP, set at buildup start
        public bool siphonActive;
        public float siphonT; // 1 = at tip, 0 = arrived at star root
        public float lengthAtLock;      // route length when the vine reached its target (push-to-drain baseline)
        public float drainRate = 1f;    // ≥ 1: drain timers run faster as the vine is shortened (pushed in)
        public float flowPhase;         // accumulated ambient flow-pulse phase (speeds up with drainRate)

        // Vine routing (PhaseStarDustAffect.Vine.cs)
        public readonly TentacleVineRoute route = new TentacleVineRoute();
        public float growUnitsPerSec;
        public bool boring;
        public Vector2Int boreCell;
        public float boreTimer;
        public Vector2 lastRootPos;
        public int rootCrumbs;          // breadcrumb corners at nodes[1..rootCrumbs], added by star movement
        public int lineCount;           // valid entries in linePts (variable: pinned to the route's corners)
        public Vector3[] rootRenderPts; // spring-smoothed star-end segment
        public bool rootRenderInit;

        // Idle bud (PhaseStarDustAffect.Buds.cs): one per flower the star still needs.
        public bool budVisible;
        public float budAngle;
        public float budGrow01;
        public bool budCurveApplied;
    }

    public Action<MusicalRole, float> onDelivery;
    public event Action<MusicalRole> OnAttuned;
    public event Action OnAllTentaclesRetracted;

    private PhaseStarBehaviorProfile _profile;
    private PhaseStar _star;
    private PhaseStarCravingNavigator _navigator;
    private MusicalRole _attunedRole = MusicalRole.None;
    /// <summary>The role this Star feeds on (None until attuned). Read by the regrow veto's own-food exemption.</summary>
    public MusicalRole AttunedRole => _attunedRole;
    private readonly TentacleVinePlanner _vinePlanner = new TentacleVinePlanner();

    private bool _tentaclesActive;
    private bool _acquisitionEnabled = true;
    private bool _isRetractAllInProgress;
    private readonly List<Tentacle> _tentacles = new();
    private float _lastTentacleStartTime = 0f;

    private float _keepClearTimer;
    private readonly Dictionary<Vector2Int, Tentacle> _reservedCells = new();
    private readonly HashSet<Vector2Int> _zappedThisCycle = new();

    // Perf-only throttle on AssignIdleTentacleTargets' "is anything idle and worth
    // scanning for" check — distinct from interTentacleStartInterval (a player-visible
    // pacing knob). Tentacle growth itself ramps over real time, so a ~0.06s delay here
    // before a target is even considered is not perceptible.
    private const float kAcquisitionScanCooldown = 0.06f;
    private float _nextAcquisitionScanAt;

    // Reused across AssignIdleTentacleTargets calls instead of allocating fresh
    // collections every frame while any tentacle needs a target.
    private readonly List<Tentacle> _idleTentaclesScratch = new();
    private readonly List<Vector2Int> _seededTargetsScratch = new();
    private readonly HashSet<Vector2Int> _excludedCellsScratch = new();

    // Maze-aware navigation (StarNavigationParams on the motif's MazePatternConfig).
    private StarNavigationParams _nav = StarNavigationParams.Default;
    private PhaseStarNavMode _navMode = PhaseStarNavMode.Direct;
    private float _burrowTimer;
    private Rigidbody2D _rb;
    private readonly HashSet<Vector2Int> _burrowCellsScratch = new();

    public void Initialize(
        PhaseStarBehaviorProfile profile,
        PhaseStar star,
        StarNavigationParams nav = null,
        PhaseStarNavMode navMode = PhaseStarNavMode.Direct)
    {
        _nav = nav ?? StarNavigationParams.Default;
        _navMode = navMode;
        _burrowTimer = 0f;
        _rb = GetComponent<Rigidbody2D>();

        _attunedRole = MusicalRole.None;
        _profile = profile;
        _star = star;
        _navigator = GetComponent<PhaseStarCravingNavigator>();

        RebuildTentaclesForRole(_attunedRole);

        star.OnDisarmed += _ => SetTentaclesActive(false);
    }

    public void SetAttunedRole(MusicalRole role)
    {
        _attunedRole = role;
        RebuildTentaclesForRole(role);
        ResetTentacles();
    }

    public void SetTentaclesActive(bool active)
    {
        _tentaclesActive = active;
        SetAcquisitionEnabled(active, "set-tentacles-active");

        if (!active)
            ResetTentacles();
    }

    public void SetAcquisitionEnabled(bool enabled, string reason)
    {
        _acquisitionEnabled = enabled;
        if (!enabled) HideAllBuds();
        _navigator?.SetHuntingEnabled(enabled && _tentaclesActive);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[PhaseStarDust] acquisition enabled={_acquisitionEnabled} tentaclesActive={_tentaclesActive} reason={reason}");
    }

    public void BeginRetractionForActiveTentacles()
    {
        SetAcquisitionEnabled(false, "begin-retract-all");
        _isRetractAllInProgress = true;

        Vector2 starPos = transform.position;
        foreach (var tentacle in _tentacles)
        {
            if (tentacle.state == TentacleState.Idle) continue;
            BeginRetractingTentacle(tentacle, starPos, "phase-star-waiting-for-retract");
        }

        TryNotifyAllTentaclesRetracted();
    }

    public void ResetTentacles()
    {
        Vector2 starPos = transform.position;

        foreach (var tentacle in _tentacles)
            ResetTentacleState(tentacle, starPos, destroyVisual: false);

        _lastTentacleStartTime = 0f;
        _blockedUntil.Clear();
        _failedTargets.Clear();
        TryNotifyAllTentaclesRetracted();
    }

    public bool HasActiveTentacles
    {
        get
        {
            foreach (var tentacle in _tentacles)
            {
                if (tentacle.state == TentacleState.Growing  ||
                    tentacle.state == TentacleState.Draining ||
                    tentacle.state == TentacleState.Retracting ||
                    tentacle.state == TentacleState.Dissolving)
                    return true;
            }
            return false;
        }
    }

    public void GetDiamondLockState(int diamondIndex, out bool locked, out float lockAngleDeg, out bool isDraining)
    {
        locked       = false;
        lockAngleDeg = 0f;
        isDraining   = false;

        Tentacle best    = null;
        int      bestPri = -1;

        foreach (var tentacle in _tentacles)
        {
            int diamondForTentacle = (tentacle.tipIndex == 0 || tentacle.tipIndex == 2) ? 0 : 1;
            if (diamondForTentacle != diamondIndex) continue;

            int priority = tentacle.state == TentacleState.Draining ? 2 :
                           tentacle.state == TentacleState.Growing   ? 1 : -1;
            if (priority < 0) continue;

            if (priority > bestPri)
            {
                bestPri = priority;
                best    = tentacle;
            }
        }

        if (best == null) return;

        var drum = GameRefs.Drums;
        if (drum == null) return;

        // Aim where the vine actually leaves the star (it may route around dust), not straight at the target.
        Vector2 starPos  = transform.position;
        Vector2 targetPt = best.route.Count >= 2
            ? best.route.Sample(Mathf.Min(best.route.TotalLength, Mathf.Max(0.01f, drum.GetCellWorldSize())))
            : best.targetWorldPos;
        Vector2 dir      = targetPt - starPos;
        dir = dir.sqrMagnitude > 0.0001f
            ? dir.normalized * (dir.magnitude + DiamondTipOffset)
            : Vector2.up * DiamondTipOffset;

        float baseAngle = Mathf.Atan2(-dir.x, dir.y) * Mathf.Rad2Deg;
        lockAngleDeg = (best.tipIndex >= 2) ? baseAngle + 180f : baseAngle;
        locked     = true;
        isDraining = best.state == TentacleState.Draining;
    }

    private void Update()
    {
        // Burrow runs whenever the star moves (swimming or drifting), not just while tentacles are out:
        // in Burrow mazes (FullFill) for every Star, and anywhere for a Burrower personality.
        bool burrowerPersona = _profile != null && _profile.personality == StarPersonality.Burrower;
        if (Burrows)
        {
            float interval = burrowerPersona ? _profile.burrower.carveIntervalSeconds : _nav.burrowCarveInterval;
            int radius = burrowerPersona ? _profile.burrower.carveRadiusCells : _nav.burrowCarveRadiusCells;
            _burrowTimer += Time.deltaTime;
            if (_burrowTimer >= interval)
            {
                _burrowTimer = 0f;
                TickBurrow(radius);
            }
        }

        float dt = Time.deltaTime;

        // Keep-clear pocket follows the Star whenever it is solid on screen — charging AND ready.
        // It used to tick only while tentacles were out, so a ready Star being chased left its
        // pocket behind and the tunnels around it regrew shut (STAR_NODE_MOTION_AUDIT S12).
        _keepClearTimer += dt;
        if (_keepClearTimer >= KeepClearTick)
        {
            _keepClearTimer = 0f;
            TickKeepClear();
        }

        // Idle tendrils (one per note still needed) show for the star's whole hungry life, not
        // only while it is acquiring: the pool and buds tick before the acquisition gate.
        EnsureTentaclePoolForRole();
        if (!_tentaclesActive)
        {
            TickBuds(dt);
            return;
        }

        _zappedThisCycle.Clear();

        AssignIdleTentacleTargets();

        foreach (var tentacle in _tentacles)
            TickTentacle(tentacle, dt);

        TickBuds(dt);
    }

    private void EnsureTentaclePoolForRole()
    {
        if (_attunedRole == MusicalRole.None) return;

        int desiredCount = DetermineDesiredTentacleCount();
        int currentCount = 0;
        for (int i = 0; i < _tentacles.Count; i++)
            if (_tentacles[i].role == _attunedRole) currentCount++;

        if (currentCount == desiredCount) return;

        Vector2 starPos = transform.position;

        while (currentCount < desiredCount)
        {
            int roleIndex = currentCount;
            var tentacle = new Tentacle
            {
                role = _attunedRole,
                tipIndex = roleIndex % 4,
                lineIndexInRole = roleIndex,
                flowOffset = UnityEngine.Random.value,
                tipPos = transform.position
            };
            AllocateTentacleBuffers(tentacle);
            tentacle.line = CreateTentacleLine(_attunedRole, tentacle);
            _tentacles.Add(tentacle);
            currentCount++;
        }

        for (int i = _tentacles.Count - 1; i >= 0 && currentCount > desiredCount; i--)
        {
            var t = _tentacles[i];
            if (t.role != _attunedRole || t.state != TentacleState.Idle) continue;
            ResetTentacleState(t, starPos, destroyVisual: true);
            _tentacles.RemoveAt(i);
            currentCount--;
        }
    }

    private void TickKeepClear()
    {
        if (_profile == null || !_profile.starKeepsDustClear)
            return;

        var gen  = GameRefs.Dust;
        var drum = GameRefs.Drums;
        if (gen == null || drum == null) return;

        // Hidden/parked (node or burst in flight, colliders off): no pocket. It is reclaimed
        // where the Star stands when it comes back.
        var motion = _star != null ? _star.Motion : null;
        if (motion != null && motion.IsParked)
        {
            ReleaseKeepClearPocket();
            return;
        }

        Vector2Int center = drum.WorldToGridPosition(transform.position);
        int radius = Mathf.Max(0, _profile.starKeepClearRadiusCells + _nav.keepClearRadiusOffset);
        gen.SetStarKeepClear(this, center, radius, forceRemoveExisting: false);
        _ownsKeepClearPocket = true;
    }

    private void ReleaseKeepClearPocket()
    {
        if (!_ownsKeepClearPocket) return;
        _ownsKeepClearPocket = false;
        var gen = GameRefs.Dust;
        if (gen != null) gen.ReleaseStarKeepClear(this);
    }

    // True once this Star has claimed a keep-clear pocket; released when it goes away so the
    // pocket can't outlive it (it used to survive into the interstitial and the next maze).
    private bool _ownsKeepClearPocket;

    private void OnDisable() => ReleaseKeepClearPocket();

    // Burrow nav mode: carve a small disk one cell ahead of the star's heading so it can tunnel
    // through mazes with no corridors (FullFill). Regrows normally via DustClearSource.StarBurrow.
    // Leaves the attuned role's cells and any tentacle-reserved cells alone — those are the
    // star's own zap targets and carving them would throw away their energy.
    /// <summary>This Star digs through dust (Burrow maze mode or the Burrower personality). Drives its tells.</summary>
    public bool Burrows => _navMode == PhaseStarNavMode.Burrow
                           || (_profile != null && _profile.personality == StarPersonality.Burrower);

    /// <summary>Time.time of the last burrow carve that removed at least one cell (the crown spins up).</summary>
    public float LastBurrowCarveTime { get; private set; } = -999f;

    // Cells already shuddering as "next to be dug", with when they started (so each shudders once).
    private readonly Dictionary<Vector2Int, float> _burrowShuddered = new();
    private readonly List<Vector2Int> _burrowShudderPrune = new();
    private readonly HashSet<Vector2Int> _burrowShudderScratch = new();

    private bool CanBurrowCarve(CosmicDustGenerator gen, Vector2Int cell)
    {
        if (_reservedCells.ContainsKey(cell)) return false;
        if (!gen.HasDustAt(cell)) return false;
        if (gen.IsStarImpassable(cell)) return false; // ClearCell would refuse it anyway
        // Never dig its own role's dust, revealed or not: an unrevealed cell still reads
        // dust.Role == None while showing (and hiding) this role, so use the shown role.
        if (_attunedRole != MusicalRole.None && gen.GetCellShownRole(cell) == _attunedRole)
            return false;
        return true;
    }

    private void TickBurrow(int radiusCells)
    {
        if (_rb == null) return;
        Vector2 vel = _rb.linearVelocity;
        if (vel.sqrMagnitude < 0.01f) return;

        var gen  = GameRefs.Dust;
        var drum = GameRefs.Drums;
        if (gen == null || drum == null) return;

        int w = drum.GetSpawnGridWidth();
        int h = drum.GetSpawnGridHeight();
        if (w <= 0 || h <= 0) return;

        Vector2Int starCell = drum.WorldToGridPosition(transform.position);
        Vector2 dir = vel.normalized;
        var ahead = new Vector2Int(
            starCell.x + Mathf.RoundToInt(dir.x),
            starCell.y + Mathf.RoundToInt(dir.y));

        _burrowCellsScratch.Clear();
        DustGridMath.FillDisk(_burrowCellsScratch, ahead, radiusCells, w, h);

        var look = LookCfg;
        // Debris tell: the dug cell bursts outward along the heading, in the Star's own colour.
        // The dug dust is never the Star's role, so its own tint is a dark grey/darkened preview
        // that vanished against the background (2026-12-09 playtest); the default carve puff is
        // also faint and short, hence the full burst option.
        Color? debrisTint = null;
        if (_star != null && _attunedRole != MusicalRole.None)
            debrisTint = _star.BodyTint(_star.GetResolvedRoleColor(_attunedRole));
        var debrisMode = look.burrowDebrisFullBurst ? DustInteractionMode.Zap : DustInteractionMode.Carve;
        bool carved = false;
        foreach (var cell in _burrowCellsScratch)
        {
            if (!CanBurrowCarve(gen, cell)) continue;

            // ClearCell itself skips cells that aren't solid (empty / clearing / pending regrow).
            gen.ClearCell(cell, DustClearMode.FadeAndHide, fadeSeconds: 0.2f, scheduleRegrow: true,
                source: DustClearSource.StarBurrow, runPreExplode: look.burrowDebris,
                explosionTintOverride: debrisTint, burstDirection: dir, interactionMode: debrisMode);
            _burrowShuddered.Remove(cell);
            carved = true;
        }
        if (carved) LastBurrowCarveTime = Time.time;

        // Intent tell: dust further along the heading shudders and brightens before it is dug.
        int lead = look.burrowShudderAheadCells;
        if (lead > 0)
        {
            var next = new Vector2Int(
                starCell.x + Mathf.RoundToInt(dir.x * (1 + lead)),
                starCell.y + Mathf.RoundToInt(dir.y * (1 + lead)));
            _burrowShudderScratch.Clear();
            DustGridMath.FillDisk(_burrowShudderScratch, next, radiusCells, w, h);
            foreach (var cell in _burrowShudderScratch)
            {
                if (_burrowShuddered.ContainsKey(cell) || !CanBurrowCarve(gen, cell)) continue;
                if (!gen.TryGetDustAt(cell, out var d) || d == null) continue;
                d.BeginDrainBuildup(look.burrowShudderLeadSeconds);
                _burrowShuddered[cell] = Time.time;
            }
        }

        // Forget shudders the Star turned away from, so the cell can warn again later.
        if (_burrowShuddered.Count > 0)
        {
            _burrowShudderPrune.Clear();
            foreach (var kv in _burrowShuddered)
                if (Time.time - kv.Value > 1f) _burrowShudderPrune.Add(kv.Key);
            for (int i = 0; i < _burrowShudderPrune.Count; i++) _burrowShuddered.Remove(_burrowShudderPrune[i]);
        }
    }

    private void AllocateTentacleBuffers(Tentacle tentacle)
    {
        tentacle.linePts   = new Vector3[SplinePoints];
        tentacle.rootRenderPts = new Vector3[kVineSubdivisions + 1];
        tentacle.gradient  = new Gradient();
        tentacle.alphaScale = 1f;
        tentacle.notifiedDrainLock = false;
        tentacle.clearStarted = false;
    }

    private void RebuildTentaclesForRole(MusicalRole role)
    {
        Vector2 starPos = transform.position;
        foreach (var t in _tentacles)
            ResetTentacleState(t, starPos, destroyVisual: true);
        _tentacles.Clear();

        if (role == MusicalRole.None) return;

        int tentacleCount = DetermineDesiredTentacleCount();
        for (int i = 0; i < tentacleCount; i++)
        {
            var tentacle = new Tentacle
            {
                role = role,
                tipIndex = i % 4,
                lineIndexInRole = i,
                flowOffset = UnityEngine.Random.value,
                tipPos = transform.position
            };
            AllocateTentacleBuffers(tentacle);
            tentacle.line = CreateTentacleLine(role, tentacle);
            _tentacles.Add(tentacle);
        }
    }

    private int DetermineDesiredTentacleCount()
    {
        // Pool = the node payload: one tentacle per note the next DiscoveryTrackNode will carry.
        // Concurrency below the cap is governed by AssignIdleTentacleTargets' zap budget.
        // Capped: a star whose readiness is blocked reports int.MaxValue as its requirement.
        const int kMaxTentacles = 64;
        return Mathf.Clamp(_star != null ? _star.GetDesiredTentacleCount() : fallbackTentaclesPerRole, 1, kMaxTentacles);
    }

    private LineRenderer CreateTentacleLine(MusicalRole role, Tentacle tentacle)
    {
        var lr = LineRendererFactory.Create(transform, $"Tentacle_{role}", useWorldSpace: true,
            tentacleMaterial != null ? tentacleMaterial : SharedMaterials.SpriteDefault);
        var go = lr.gameObject;
        lr.positionCount      = 2;
        lr.widthMultiplier    = tentacleWidth;

        lr.numCornerVertices = 5;
        lr.numCapVertices    = 5;
        lr.widthCurve = VineWidthCurve;
        // Ground layer of the star: above dust, below ships (they ride over the vines) and below
        // the star's diamonds (which cover the roots so vine and body read as one creature).
        lr.sortingOrder = LookCfg.tentacleSortingOrder;

        lr.SetPosition(0, transform.position);
        lr.SetPosition(1, transform.position);
        lr.enabled = false;

        // Shimmer particle system
        if (shimmerEnabled)
        {
            var shimGo = new GameObject("ShimmerPS");
            shimGo.transform.SetParent(go.transform, worldPositionStays: false);
            var ps = shimGo.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop             = false;
            main.simulationSpace  = ParticleSystemSimulationSpace.World;
            main.startLifetime    = Mathf.Max(0.25f, shimmerLifetime);
            main.startSize        = Mathf.Max(0.04f, shimmerSize);
            main.maxParticles     = 1024;

            Color rc = GetRoleColor(role);
            main.startColor = new ParticleSystem.MinMaxGradient(
                rc.WithAlpha(shimmerAlpha),
                Color.white
            );

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial   = SharedMaterials.SpriteDefault;
            // Same layer as the vine, just above it, so the sparkle stays under ships too.
            rend.sortingLayerID   = lr.sortingLayerID;
            rend.sortingOrder     = LookCfg.tentacleSortingOrder + 1;

            tentacle.shimmerPS = ps;
        }

        return lr;
    }
}
