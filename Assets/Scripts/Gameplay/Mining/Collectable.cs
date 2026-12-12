using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public partial class Collectable : MonoBehaviour
{
    private static int _nextId;
    private readonly int _id = System.Threading.Interlocked.Increment(ref _nextId);

    [Header("Core References")]
    [Tooltip("Track that spawned this collectable and receives collection callbacks.")]
    public InstrumentTrack assignedInstrumentTrack; // 🎼 The track that spawned this collectable

    [Tooltip("Primary sprite used for glow, tint, and release feedback.")]
    public SpriteRenderer energySprite;

    [Tooltip("Burst identifier used by spawn/accounting systems.")]
    public int burstId;
    // Fuel this note pays when caught, sized by the ship that discovered its burst
    // (MotifFuelBudget via InstrumentTrackCompositionSpawner). 0 = use the role-scaled NoteFuel.
    [System.NonSerialized] public float budgetNoteFuel;

    [Tooltip("Authoritative burst bin assigned at spawn; used to resolve absolute sequencer step on deposit.")]
    public int intendedBin = -1;

    // Provenance: the star-drained dust cell whose energy this note carries (assigned at spawn by
    // InstrumentTrack.AssignNextOriginCell). Carried to the committed note → ring → Cosmic Block.
    [NonSerialized] public Vector2Int originCell;
    [NonSerialized] public bool hasOriginCell;

    [Header("Tuning")]
    [Tooltip("Non-role-varying tuning knobs shared by every spawned Collectable. Per-role movement tuning stays on MusicalRoleProfile.")]
    [SerializeField] private CollectableTuning tuning;
    /// <summary>The shared tuning asset (read by the note spawner off the prefab).</summary>
    public CollectableTuning Tuning => tuning;
    [Tooltip("How notes look (contrast, trap shell, absorb VFX, trail glow, bomb telegraph). Optional; empty = Resources/Config/Collectables/Visual/CollectableLookConfig.")]
    [SerializeField] private CollectableLookConfig lookConfig;
    /// <summary>The shared look config. Never null.</summary>
    public CollectableLookConfig Look => CollectableLookConfig.OrDefault(lookConfig, this);

    private void EnsureTuning()
    {
        if (tuning != null) return;
        Debug.LogError($"{gameObject.name}: CollectableTuning not assigned on the Note prefab — using ScriptableObject field defaults as a fallback. Assign a CollectableTuning asset in the Inspector.");
        tuning = ScriptableObject.CreateInstance<CollectableTuning>();
    }

    // ---- Dust collision tuning ----
    private float dustCollisionEnterImpulse => tuning.dustCollision.dustCollisionEnterImpulse;
    private float dustCollisionStayForce => tuning.dustCollision.dustCollisionStayForce;
// ---- Spawn Arrival Intro ----
    private float arrivalCarveFadeSeconds => tuning.dustCollision.arrivalCarveFadeSeconds;
    private float escapeCheckSeconds => tuning.dustCollision.escapeCheckSeconds;
    private Coroutine _spawnArrivalRoutine;
    private bool _inSpawnArrival;              // in protected flight: vehicles pass through, no collection
    private Collider2D[] _solidColliders;      // non-trigger colliders, disabled during flight

    /// <summary>
    /// The spawn flight is the note's protected first statement: it sounds at launch
    /// and streaks to its cell untouchable — vehicles pass through (solid colliders off)
    /// and OnTriggerEnter2D refuses collection until it lands.
    /// </summary>
    private void SetSpawnArrivalProtection(bool on)
    {
        _inSpawnArrival = on;

        if (_solidColliders == null)
        {
            // InChildren: the real solid, non-trigger dust-collision collider lives on the
            // "Cube" child, not the root — the root only carries the pickup trigger collider.
            var all = GetComponentsInChildren<Collider2D>(true);
            int solid = 0;
            for (int i = 0; i < all.Length; i++) if (!all[i].isTrigger) solid++;
            _solidColliders = new Collider2D[solid];
            for (int i = 0, j = 0; i < all.Length; i++)
                if (!all[i].isTrigger) _solidColliders[j++] = all[i];
        }

        for (int i = 0; i < _solidColliders.Length; i++)
            if (_solidColliders[i] != null) _solidColliders[i].enabled = !on;
    }
// ---- Deposit timing knobs ----
    private float depositTravelSeconds => tuning.depositTiming.depositTravelSeconds;
    private float minDepositTravelSeconds => tuning.depositTiming.minDepositTravelSeconds;
    private float maxDepositTravelSeconds => tuning.depositTiming.maxDepositTravelSeconds;
    private float carryMinLeadSeconds => tuning.depositTiming.carryMinLeadSeconds;
    public int amount = 5;
    private int noteDurationTicks = 4; // 🎵 Default to 1/16th note duration
    private int assignedNote;          // 🎵 The MIDI note value
    public Transform ribbonMarker;           // assigned when spawned
    public int intendedStep = -1;       // set at spawn (authoritative target)

    private float absorbGrowSeconds => Look.absorbVfx.absorbGrowSeconds;
    private float absorbHoldSeconds => Look.absorbVfx.absorbHoldSeconds;
    private float absorbShrinkSeconds => Look.absorbVfx.absorbShrinkSeconds;
    private float absorbScalePeakMultiplier => Look.absorbVfx.absorbScalePeakMultiplier;
    private Color lockFlashColor => Look.absorbVfx.lockFlashColor;
    private float lockFlashSeconds => Look.absorbVfx.lockFlashSeconds;
    private float capturedTintAmount => Look.absorbVfx.capturedTintAmount;

    private Transform _carryParent;
    // Idempotency flags
    private bool _handled;            // prevents double processing on trigger
    private bool _destroyNotified;    // prevents double OnDestroyed

    private float pulseSpeed => tuning.idlePulse.pulseSpeed;
    private float minAlpha => SolidBody ? Look.noteContrast.bodyAlpha : Look.idlePulse.minAlpha;
    private float maxAlpha => SolidBody ? Look.noteContrast.bodyAlpha : Look.idlePulse.maxAlpha;
    private bool SolidBody => Look.noteContrast != null && Look.noteContrast.solidBody;

    // Solid body (NoteContrastParams.solidBody): swap the soft glow for one ink-outlined circle.
    // The role tint (energySprite.color) fills the centre; the outline stays dark for every role.
    private Sprite _glowBodySprite;
    private void ApplyBodySprite()
    {
        if (energySprite == null) return;
        if (_glowBodySprite == null) _glowBodySprite = energySprite.sprite;
        var p = Look.noteContrast;
        energySprite.sprite = p != null && p.solidBody
            ? InkDot.Sprite(128, p.bodyRimWidth01, p.inkValue, p.bodyDiameter, p.bodyFillAlpha)
            : _glowBodySprite;
    }
    private float pulseScale => tuning.idlePulse.pulseScale;
    private Coroutine _pulseRoutine;
    private float notePlayPeakScaleMul => tuning.notePlayPulse.peakScaleMultiplier;
    private Coroutine _notePlayPulseRoutine;
    // Collectable.cs (top-level in class)
    static readonly Dictionary<Vector2Int, Collectable> _occupantByCell = new();
    static readonly object _lock = new object(); // optional; Unity main thread makes this mostly unnecessary
    private static readonly Dictionary<InstrumentTrack, int> _s_liveByTrack = new();

    public static bool AnyLiveFromOtherTracks(InstrumentTrack excl)
    {
        foreach (var kv in _s_liveByTrack)
            if (kv.Key != excl && kv.Value > 0) return true;
        return false;
    }

    // Auto-deposit notes between catch and landing. Auto mode never takes the Vehicle carry-lock,
    // so this is what defers bin expansion while a note is still flying to its target step.
    private static readonly HashSet<Collectable> _s_inDepositFlight = new();
    public static bool AnyInDepositFlight()
    {
        _s_inDepositFlight.RemoveWhere(c => c == null);
        return _s_inDepositFlight.Count > 0;
    }

    // Diagnostic only: summary of leak-prone static counters (see drum boundary log).
    public static string DebugLiveSummary()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var kv in _s_liveByTrack)
            if (kv.Value > 0) sb.Append(kv.Key != null ? kv.Key.name : "null").Append('=').Append(kv.Value).Append(' ');
        return $"live[{sb}] depositFlight={_s_inDepositFlight.Count}";
    }

    public static bool AnyLiveForTrack(InstrumentTrack track)
        => _s_liveByTrack.TryGetValue(track, out var count) && count > 0;

    // Guards against double-decrementing _s_liveByTrack when a collectable is removed from
    // play and later actually destroyed (e.g. ForceDestroyCollectablesInFlight /
    // FreezeGameplayForBridge).
    private bool _countedAsLive;
    private void MarkNoLongerLive()
    {
        if (!_countedAsLive) return;
        _countedAsLive = false;
        if (assignedInstrumentTrack != null && _s_liveByTrack.TryGetValue(assignedInstrumentTrack, out int lc))
            _s_liveByTrack[assignedInstrumentTrack] = Mathf.Max(0, lc - 1);
    }
    private DustClaimManager _dustClaims;
    private DustClaimManager GetDustClaims() => _dustClaims != null ? _dustClaims : (_dustClaims = FindAnyObjectByType<DustClaimManager>());
    Vector2Int _currentCell;

    private Transform _collector;
    private Coroutine _carryRoutine;
    private bool _inCarry;

// ---- Note Trail (Manual Release) ----
    private float trailFollowLerp => Look.noteTrail.trailFollowLerp;
    private float trailIdleScaleMin => Look.noteTrail.trailIdleScaleMin;
    private float trailReadyScaleMax => Look.noteTrail.trailReadyScaleMax;
    private float trailReadyPulseSpeed => Look.noteTrail.trailReadyPulseSpeed;
    private float trailDriftRadius => Look.noteTrail.trailDriftRadius;
    private float trailDriftSpeed => Look.noteTrail.trailDriftSpeed;
    private float trailDriftFocusMul => Look.noteTrail.trailDriftFocusMul;
    private float trailIdleAlpha => Look.noteTrail.trailIdleAlpha;
    private float trailReadyAlpha => Look.noteTrail.trailReadyAlpha;
    private float trailAlphaLerp => Look.noteTrail.trailAlphaLerp;

    /// <summary>
    /// The prefab's particle systems all use Scaling Mode = Local (each reads only its own
    /// transform.localScale, ignoring ancestor scale) — animating a parent transform alone is
    /// invisible on them. This caches each attached particle system's base local scale once,
    /// then re-applies it times a ratio every frame a caller's own transform scale changes, to
    /// keep the particles visually in lockstep with whatever scale pulse is driving them.
    /// </summary>
    private struct ParticleScaleLockstep
    {
        private ParticleSystem[] _systems;
        private Vector3[] _baseScales;

        public void Capture(Collectable owner)
        {
            owner.EnsureParticleBaseScales();
            _systems = owner._particleSystemsCache;
            _baseScales = owner._particleBaseScalesCache;
        }

        public void Apply(float ratio)
        {
            if (_systems == null) return;
            for (int i = 0; i < _systems.Length; i++)
                if (_systems[i] != null)
                    _systems[i].transform.localScale = _baseScales[i] * ratio;
        }

        public void StopEmission()
        {
            if (_systems == null) return;
            for (int i = 0; i < _systems.Length; i++)
                if (_systems[i] != null)
                    _systems[i].Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private Vector3 _trailWorldTarget;
    private bool _trailFollowActive;
    // When set, the note rides locked at this transform's position (the vehicle's hollow
    // core) instead of easing toward _trailWorldTarget. Cleared by SetTrailTarget.
    private Transform _coreAnchor;
    private bool _coreLocked; // true once the note has settled into the core (hard lock, no lerp)
    private float _trailReleasePulse01; // 0=idle, 1=release imminent
    private Coroutine _trailFollowRoutine;
    private Vector3 _trailBaseScale;
    private bool _trailBaseScaleCaptured;
    private float _trailDriftPhase;      // randomised per-instance so collectables don't orbit in sync
    public bool ReportedCollected { get; private set; }

    /// <summary>
    /// Call before manually consuming a collectable so OnCollectableDestroyed does not
    /// double-decrement burst remaining. The commit path already handles burst accounting.
    /// </summary>
    public void MarkAsReportedCollected() => ReportedCollected = true;
    public event Action OnDestroyed;               // for bookkeeping (track cleans lists, etc.)
    public void BindMarkerAtSpawn(Transform marker, int anchorStep)
    {
        ribbonMarker = marker;
    }

    [Header("Sequencer Link")]
    [Tooltip("Candidate step anchors this collectable may resolve to when attaching to the track ribbon.")]
    public List<int> sharedTargetSteps = new List<int>();
    // --- Movement (intent-driven velocity steering) ---
    [NonSerialized] public float spawnVelocity127 = 100f; // authored MIDI velocity from the riff template; modulates the role's speed ±25%

    private Camera _cam;
    private Rigidbody2D _rb;
    private float _profileSpeedMul = 1f;    // profile collectableSpeed — role multiplier on all motion
    private float _tempoSpeedMul = 1f;      // motif BPM / referenceBpm scale (CollectableTuning) — applied to _speed only
    private float _speed;                   // baseLinearSpeed × tempo × role multiplier × velocity modulation, resolved at Initialize
    private float _steerAccel = 20f;        // _speed / collectableAccelSeconds — full speed on every note length
    private System.Random _rng;
    private MusicalRole _role = MusicalRole.None;
    private MusicalRoleProfile _roleProfile;
    private float _orbitalChirality = 1f;   // +1 CCW, -1 CW — locked per instance
    private bool _grooveBurstActive = true;
    private float _groovePhaseTimer = 0f;
    private float _rhythmHopTimer = 0f;       // > 0 while a Rhythm hop is moving; 0 = stopped
    private float _rhythmHopSpeed;
    private Vector2 _intentDir = Vector2.zero; // current directional intent (unit)
    private float _intentTimer;                // counts down to the next intent pick
    private float _intentInterval = 1f;        // seconds; the note's duration in musical time
    private float _bounceRecoverTimer;         // > 0 right after a dust hit — steering weakened
    private int _bassChargeSign = 1;           // +1 up / -1 down, alternates per intent
    private float _bassChargeSpeed;            // per-pulse: spans to the opposite cage edge in one note duration
    private float _accelSeconds = 0.12f;       // time-to-speed; steering accel scales with the desired speed
    private float _leadHeadingDeg;             // Lead: drifting base heading; swerve oscillates across it
    private float _leadSwervePhase;            // Lead: radians into the sine weave
    private Vector2 _homeWorld;                // arrival position — the note's gravitational anchor
    private float _homeFreeRadius;             // world units of pull-free movement around home
    private float _fleeRadiusWorld;            // vehicle distance that triggers fleeing (0 = fearless)
    private bool _isFleeing;                   // hysteresis: fleeing until 1.5× the trigger radius
    private DrumTrack _boundStepDrums;         // OnStepChanged subscription for the timeline ghost pulse
    private Vector2 _moveBoundsMin;            // play-area clamp (bottom sits above the ascension-line UI band)
    private Vector2 _moveBoundsMax;
    private bool _hasMoveBounds;

    public int GetNote() => assignedNote;

    private CircleCollider2D _pickupCollider;
    private float _baseCatchRadius;
    private Vector3 _baseVisualScale;
    private bool _baseSizeCaptured;

    // The root transform's true resting scale, captured once before any pulse coroutine
    // ever touches transform.localScale. Every pulse routine (idle breathe, note-play
    // swell, capture absorb) reads this instead of transform.localScale at start-up,
    // since StopCoroutine leaves scale mid-Lerp with no cleanup, and trusting the live
    // value would let each handoff freeze on (and compound) a wrong "base".
    private Vector3 _baseRootScale;

    // Particle children's true resting local scales, captured once. ParticleScaleLockstep
    // must never read live child scale: a pulse stopped mid-swell leaves children inflated,
    // and re-capturing that compounds every cycle (unbounded growth while waiting).
    private ParticleSystem[] _particleSystemsCache;
    private Vector3[] _particleBaseScalesCache;

    private void EnsureParticleBaseScales()
    {
        if (_particleBaseScalesCache != null) return;
        _particleSystemsCache = GetComponentsInChildren<ParticleSystem>();
        _particleBaseScalesCache = new Vector3[_particleSystemsCache.Length];
        for (int i = 0; i < _particleSystemsCache.Length; i++)
            _particleBaseScalesCache[i] = _particleSystemsCache[i].transform.localScale;
    }

    private void CaptureBaseSizeIfNeeded()
    {
        if (_baseSizeCaptured) return;

        if (_pickupCollider == null) TryGetComponent(out _pickupCollider);
        if (_pickupCollider != null) _baseCatchRadius = _pickupCollider.radius;
        if (energySprite != null) _baseVisualScale = energySprite.transform.localScale;

        _baseSizeCaptured = true;
    }

    public void ApplyTrackVisuals(InstrumentTrack track)
    {
        if (track == null) return;
        _baseRootScale = transform.localScale;
        if (TryGetComponent(out CollectableParticles particleScript))
        {
            particleScript.ConfigureByDuration(noteDurationTicks, track);
            if (_colorSat01 < 1f) particleScript.SetTint(VisualTint(track.DisplayColor));
        }

        if (energySprite != null)
        {
            ApplyBodySprite();
            var c = VisualTint(track.DisplayColor);
            c.a = Mathf.Clamp01(maxAlpha);
            energySprite.color = c;

            if (_pulseRoutine != null) StopCoroutine(_pulseRoutine);
            if (_notePlayPulseRoutine != null) { StopCoroutine(_notePlayPulseRoutine); _notePlayPulseRoutine = null; }
            _pulseRoutine = StartCoroutine(PulseEnergySprite());
        }

        var explode = GetComponent<Explode>();
        if (explode != null)
            explode.SetTint(track.DisplayColor, multiply: true);

        CaptureBaseSizeIfNeeded();
        if (_pickupCollider != null)
            _pickupCollider.radius = _baseCatchRadius * (_roleProfile != null ? Mathf.Max(0.01f, _roleProfile.collectableCatchRadiusMul) : 1f);
        if (energySprite != null)
            energySprite.transform.localScale = _baseVisualScale * (_roleProfile != null ? Mathf.Max(0.01f, _roleProfile.Presentation.collectableVisualScaleMul) : 1f);
    }

    private static (MusicalRole role, MusicalRoleProfile profile) ResolveRoleAndProfile(InstrumentTrack track)
    {
        MusicalRole role = track != null ? track.assignedRole : MusicalRole.None;
        MusicalRoleProfile profile = (track != null && track.ActiveProfile != null)
            ? track.ActiveProfile
            : MusicalRoleProfileLibrary.GetProfile(role);
        return (role, profile);
    }

    private void Initialize(int note, int duration, InstrumentTrack track, NoteSet noteSet, List<int> steps)
    {
        EnsureTuning();
        assignedNote              = note;
        noteDurationTicks         = duration;
        assignedInstrumentTrack   = track;

        sharedTargetSteps = (steps != null && steps.Count > 0)
            ? new List<int>(steps)
            : new List<int>();

        if (sharedTargetSteps.Count == 0)
            Debug.LogWarning($"{gameObject.name} - No target steps provided.");

        // Prefer the motif-selected profile installed on the track; the library keeps only
        // the first-loaded asset per role, so it can't see per-motif tuning. Resolved before
        // ApplyTrackVisuals so its catch-radius/visual-scale multipliers are available.
        (_role, _roleProfile) = ResolveRoleAndProfile(assignedInstrumentTrack);
        _orbitalChirality = (_id & 1) == 0 ? 1f : -1f;
        if (assignedInstrumentTrack != null)
        {
            _s_liveByTrack[assignedInstrumentTrack] =
                (_s_liveByTrack.TryGetValue(assignedInstrumentTrack, out int lc) ? lc : 0) + 1;
            _countedAsLive = true;
        }

        ApplyTrackVisuals(track);
        if (assignedInstrumentTrack == null)
            Debug.LogError($"Collectable {gameObject.name} - assignedInstrumentTrack is NULL on initialization!");

        if (_rb == null) TryGetComponent(out _rb);
        if (_rb != null) _rb.linearDamping = tuning.baseMotion.linearDamping;
        _rng ??= new System.Random(StableSeed());
        _leadHeadingDeg = (float)(_rng.NextDouble() * 360.0);

        var drums = assignedInstrumentTrack != null ? assignedInstrumentTrack.drumTrack : null;
        float bpm = (drums != null && drums.drumLoopBPM > 1f) ? drums.drumLoopBPM : 120f;

        // Speed: base linear speed × motif tempo scale × role multiplier × MIDI-velocity
        // modulation (±25%). Tempo applies to _speed only — note-duration pulses (bass slam,
        // harmony surge, lead pulse) already follow tempo via _intentInterval.
        _tempoSpeedMul = tuning.baseMotion.TempoSpeedMul(bpm);
        _profileSpeedMul = _roleProfile != null ? Mathf.Max(0f, _roleProfile.collectableSpeed) : 1f;
        float velMod = Mathf.Lerp(0.75f, 1.25f, Mathf.Clamp01(spawnVelocity127 / 127f));
        _speed = tuning.baseMotion.baseLinearSpeed * _tempoSpeedMul * _profileSpeedMul * velMod;

        // Steering accel: reach full speed in collectableAccelSeconds, on every note length.
        // Duration-derived pulse speeds (bass slam, harmony surge) can exceed _speed, so
        // MovementRoutine scales the accel with the desired speed using _accelSeconds.
        _accelSeconds = Mathf.Max(0.02f, _roleProfile != null ? _roleProfile.collectableAccelSeconds : 0.12f);
        _steerAccel = _speed / _accelSeconds;

        // Intent interval: the note's duration in musical time (ticks @ 480/quarter).
        _intentInterval = Mathf.Clamp(noteDurationTicks * 60f / (bpm * 480f), 0.25f, 6f);
        _intentTimer = 0f; // rest until the playhead first crosses this note's step

        // Timeline ghost pulse: when the playhead crosses this note's step, it sounds
        // softly and dances for its duration. Unbound at pickup and on destroy/disable.
        if (drums != null)
        {
            _boundStepDrums = drums;
            drums.OnStepChanged += HandleTimelineStep;
        }

        // Home tether: the arrival position (the deterministic step/pitch cell) anchors the note.
        _homeWorld = _rb != null ? _rb.position : (Vector2)transform.position;
        float cellSize = drums != null ? Mathf.Max(0.001f, drums.GetCellWorldSize()) : 1f;
        float homeRadiusCells = _roleProfile != null ? _roleProfile.collectableHomeRadiusCells : 1.5f;
        _homeFreeRadius = homeRadiusCells * cellSize;
        float fleeRadiusCells = _roleProfile != null ? _roleProfile.collectableFleeRadiusCells : 2f;
        _fleeRadiusWorld = fleeRadiusCells * cellSize;

        // Movement stays inside the play area (its bottom is above the ascension-line band),
        // cached once — TryGetPlayAreaWorld can allocate, and the area is stable in-session.
        if (drums != null && drums.TryGetPlayAreaWorld(out var playArea))
        {
            const float boundsPad = 0.4f;
            _moveBoundsMin = new Vector2(playArea.left + boundsPad, playArea.bottom + boundsPad);
            _moveBoundsMax = new Vector2(playArea.right - boundsPad, playArea.top - boundsPad);
            _hasMoveBounds = _moveBoundsMax.x > _moveBoundsMin.x && _moveBoundsMax.y > _moveBoundsMin.y;
        }

        StartCoroutine(MovementRoutine());

        var dt = assignedInstrumentTrack ? assignedInstrumentTrack.drumTrack : null;
        if (dt != null)
        {
            _currentCell = dt.CellOf(transform.position);
            RegisterOccupant(_currentCell);
            GetDustClaims()?.ClaimCell($"Collectable#{_id}", _currentCell, DustClaimType.Occupancy, seconds: -1f);
            // No landing clear: the spawn flight already carved this cell, and notes only clear
            // dust otherwise when no ship can reach them (Collectable.Movement.cs TickEscapeCheck).
        }
    }

    private void NotifyDestroyedOnce()
    {
        if (_destroyNotified) return;
        _destroyNotified = true;
        OnDestroyed?.Invoke();
    }

    private void OnEnable()
    {
        _handled = false;
        _destroyNotified = false;
    }

    private void OnDestroy()
    {
        _s_inDepositFlight.Remove(this);
        MarkNoLongerLive();
        UnbindTimelineStep();
        UnregisterOccupant();
        ClearSealVisuals();
        GetDustClaims()?.ReleaseOwner($"Collectable#{_id}");
        NotifyDestroyedOnce();
    }

    private void OnDisable()
    {
        UnbindTimelineStep();
        UnregisterOccupant();
        ClearSealVisuals();
        GetDustClaims()?.ReleaseOwner($"Collectable Released");
        NotifyDestroyedOnce();
    }
}
