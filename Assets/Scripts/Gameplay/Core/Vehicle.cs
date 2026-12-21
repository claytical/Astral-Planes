using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public partial class Vehicle : MonoBehaviour
{

    private static int _nextId;
    private readonly int _id = System.Threading.Interlocked.Increment(ref _nextId);

    private bool  _isDead;
    public bool IsDead => _isDead;
    private bool  _isActivePlow;
    private float _plowVelocityDrain;
    // Current tick's dust resistance (0=light, 1=max), from either plow-chip carving (DoPlowTick)
    // or physical contact (CosmicDust -> ReportCollisionResistance); feeds the fuel-bar "heaviness"
    // FX. Reset once per tick in FixedUpdate (not by either writer) so both can safely Mathf.Max
    // into it regardless of which fires first this tick.
    private float _dustResistance01;
    // Carve pressure (docs/audits/ENERGY_AUDIT.md §8): how hard the dust being carved is for this ship.
    // _carvePressure01 = plow footprint this tick (DoPlowTick). Hull contacts arrive in
    // OnCollisionStay2D, which runs AFTER FixedUpdate, so they accumulate in _contactCarvePressure01
    // and are latched into _lastContactCarvePressure01 at the next tick start.
    private float _carvePressure01;
    private float _contactCarvePressure01;
    private float _lastContactCarvePressure01;
    private float _prevAppliedCarvePressure01;
    private float _appliedCarvePressure01;
    private float _lastPressureFactor;
    private static readonly Collider2D[] _pressureHits = new Collider2D[8];
    private int _mineNodeLayerMask;
    private ContactFilter2D _pressureFilter;
    public ShipMusicalProfile profile;
    [SerializeField] private VehicleConfig vehicleConfig;
    public VehicleConfig Config => vehicleConfig;
    [Tooltip("Release cue, fuel tells, resonance, occupied-step accent. Optional; empty = Resources/Config/Ship/Visual/VehicleLookConfig.")]
    [SerializeField] private VehicleLookConfig lookConfig;
    /// <summary>Shared look/sound tuning for ships. Never null.</summary>
    public VehicleLookConfig Look => VehicleLookConfig.OrDefault(lookConfig, this);
    [HideInInspector] public float capacity = 10f;
    private float _burnRateMultiplier = 1f; // Multiplier for the burn rate based on trigger pressure
    [HideInInspector] public float arcadeMaxSpeed = 14f;
    [HideInInspector] [SerializeField] private int vehicleKeepClearRadiusCells = 0;
    private float _nextVehicleKeepClearRefreshAt = 0f;

    [Tooltip("Child SpriteRenderer clone of the vehicle art. Normally hidden. Scales up as placement becomes available.")]
    [SerializeField] private SpriteRenderer soulSprite;

    [Header("Gravity Void Detection")]
    [SerializeField] private LayerMask gravityVoidMask; // set in inspector; 0 disables gravity-void detection

    private Vector3 _lastSafeWorld;
    private Vector2Int _lastSafeCell;
    private bool _hasSafeAnchor = false;

    private float _lastRecoverAt = -999f;
    private float _timeStuckInVoid = 0f;
    private float _timeBelowMoveThreshold = 0f;
    private bool _movementLocked = false;
    private Coroutine _recoveryRoutine;

    private GameFlowManager gfm;
    float   _lastMoveStamp;
    private Vector2 _moveInput;
    public float energyLevel;
    public bool boosting = false;
    /// <summary>Trigger held, whether or not there is energy to actually boost (tutorial gates read this).</summary>
    public bool BoostRequested { get; private set; }
    private float _boostHeldSeconds;
    public float BoostHeldSeconds => _boostHeldSeconds;
    private Vector2 _lastNonZeroInput; // remembers the last aim direction
    public GameObject trail; // Trail prefab
    public AudioClip thrustClip;
    public PlayerStats playerStatsUI; // Reference to the PlayerStats UI element
    public PlayerStatsTracking playerStats;

    private GameObject activeTrail; // Reference to the currently active trail instance
    private TrailRenderer _activeTrailRenderer;
    public Rigidbody2D rb;
    private AudioManager audioManager;
    private SpriteRenderer baseSprite;
    private Vector3 lastPosition;
    private DrumTrack drumTrack;
    private float _lastDamageTime = -1f;
    private Coroutine flickerPulseRoutine;
    private bool isFlickering = false;



    private Coroutine _spawnRestPocketCo;

    private Color _vehicleDefaultColor = Color.white;
    private struct ArmedRelease
    {
        public PendingCollectedNote note;
        public int targetAbsStep;
        public int totalAbsSteps;
        public double gapDurationDsp;   // wall-clock seconds from arm moment to target; stable across bin expansion
        public float releaseVelocity;   // timing-based velocity captured at the moment the player armed the release
    }

    // Armed releases commit automatically as the playhead reaches the target.
    private readonly Queue<ArmedRelease> _armedReleases = new Queue<ArmedRelease>(8);
    // Single Vehicle-owned tether — created on first collect, destroyed when all notes gone.
    private NoteTether _vehicleTether;
    private double _lastRawAbsStep = 0.0;
    private bool _hasLastRawAbsStep = false;
    private bool _releaseButtonHeld;
    private bool _lastArmWasFromHold;

    public void SetReleaseButtonHeld(bool held)
    {
        _releaseButtonHeld = held;
    }

    [Header("Release Cue")]
    [Tooltip("Manual-release approach ring. Optional — added at runtime if missing (Vehicle.TickReleaseApproachCue).")]
    [SerializeField] private VehicleReleaseCue releaseCue;

    [Header("Note Carry")]
    [Tooltip("Optional child transform placed at the center of the sprite's transparent core. Carried notes lock here. Leave empty to use the vehicle's pivot.")]
    [SerializeField] private Transform noteCoreAnchor;

    /// <summary>Where carried notes sit: the authored core anchor, or the vehicle pivot if none is set.</summary>
    public Transform NoteCoreAnchor => noteCoreAnchor != null ? noteCoreAnchor : transform;

    /// <summary>Per-player placement method; set by LocalPlayer at spawn from the ship-select choice.</summary>
    public NotePlacementMethod PlacementMethod { get; set; } = NotePlacementDefaults.Default;
    public bool ManualNoteReleaseEnabled => PlacementMethod == NotePlacementMethod.Manual;
    public float OccupiedStepVelocityMultiplier => Look.occupiedStepVelocityMultiplier;
    public bool OccupiedStepOctaveAccent => Look.occupiedStepOctaveAccent;
    /// <summary>Called by InstrumentTrack when an auto-deposited note lands (mirrors the manual-commit side effect).</summary>
    public void NotifyAutoNoteCommitted() => GrantPostCommitRingCollisionImmunity();

    public struct PendingCollectedNote
    {
        public InstrumentTrack track;
        public Collectable collectable;
        public int authoredAbsStep;      // authored/assigned absolute step at pickup (may be -1 if unknown)
        public int authoredLocalStep;    // authored step within bin (0..binSize-1)
        public int collectedMidi;        // collectable.GetNote()
        public int durationTicks;
        public float velocity127;
        public int authoredRootMidi;     // root in the same register as collectedMidi (used for mismatch substitution)
        public int burstId;              // used for decrement/completion logic at commit
        public Vector2Int originCell;    // provenance (copied from the collectable; it may be destroyed before commit)
        public bool hasOriginCell;
    }

    private readonly Queue<PendingCollectedNote> _pendingNotes = new Queue<PendingCollectedNote>();
    private readonly HashSet<InstrumentTrack> _carriedTracksScratch = new HashSet<InstrumentTrack>();
    private readonly HashSet<int> _spokenForScratch = new HashSet<int>();

    private InstrumentTrack _lockedTrack = null;
    private static int _s_vehiclesCarrying = 0;
    private static readonly Dictionary<InstrumentTrack, int> _s_vehiclesCarryingByTrack = new();

    // ------------------------------------------------------------
    // Manual-release cue (visual guidance)
    // ------------------------------------------------------------
    /// <summary>The ship's authored scale, captured before anything animates it. Hit feedback
    /// (thud/pulse) and the path-exit shrink both return to this, never to a live mid-animation scale.</summary>
    public Vector3 BaseLocalScale { get; private set; } = Vector3.one;

    private void Awake()
    {
        baseSprite = GetComponent<SpriteRenderer>();
        BaseLocalScale = transform.localScale;
    }

    void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            // Render between physics ticks instead of stepping at 50 Hz (only Tumble had this on).
            if (rb != null) rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            gfm = GameFlowManager.Instance;
            _mineNodeLayerMask = LayerMask.GetMask("DiscoveryTrackNode");
            _pressureFilter.SetLayerMask(_mineNodeLayerMask);
            _pressureFilter.useTriggers = Physics2D.queriesHitTriggers;
            var col = GetComponent<Collider2D>();
            if (GameFlowManager.VerboseLogging) Debug.Log(
                $"[VEHICLE:INIT] '{name}' layer={gameObject.layer} " +
                $"col={(col ? col.GetType().Name : "NULL")} col.isTrigger={(col ? col.isTrigger : false)} " +
                $"rb={(rb ? rb.bodyType.ToString() : "NULL")}",
                this
            );

            if (baseSprite != null)
                _vehicleDefaultColor = baseSprite.color;

            if (soulSprite != null)
            {
                soulSprite.transform.localScale = Vector3.one * Look.soulMinScale;

                var c = soulSprite.color;
                c.a = 0f;
                soulSprite.color = c;
                soulSprite.enabled = false;
            }
            audioManager = GetComponent<AudioManager>();
            ApplyShipProfile(profile);
            if (rb == null)
            {
                Debug.LogError("❌ Rigidbody2D component is missing.");
                enabled = false;
                return;
            }
            rb.gravityScale    = 0f;
            rb.linearVelocity  = Vector2.zero;
            rb.angularVelocity = 0f;

            if (audioManager == null)
            {
                Debug.LogError("❌ AudioManager component is missing.");
                enabled = false;
                return;
            }

            if (playerStatsUI == null)
            {
                Debug.LogError("❌ PlayerStats UI reference not assigned.");
                enabled = false;
                return;
            }

            if (playerStats == null)
            {
                Debug.LogError("❌ PlayerStatsTracking component is missing.");
                enabled = false;
                return;
            }

            energyLevel = capacity; // Start at full energy
            _tankRefillsLeft = GameModifiers.TankRefillsPerRun; // per player, per run (vehicle spawns once per run)
            lastPosition = transform.position;
            SyncEnergyUI();

            // --- Spawn rest pocket ---
            // The vehicle often spawns inside a solid dust tile by design (teaches boosting),
            // but we still need a tiny free volume so we don't start interpenetrating colliders.
            if (vehicleConfig.carveSpawnRestPocket)
            {
                if (_spawnRestPocketCo != null) StopCoroutine(_spawnRestPocketCo);
                _spawnRestPocketCo = StartCoroutine(Co_CarveSpawnRestPocket());
            }
        }
    void FixedUpdate() {

        if (_isDead) return;

        float dt = Time.fixedDeltaTime;

        ClearStaleMovementLock();

        _isActivePlow = false;   // always reset; DoPlowTick sets true only when cells are carved
        _dustResistance01 = 0f;  // always reset; DoPlowTick and CosmicDust.ReportCollisionResistance both feed it this tick
        _carvePressure01 = 0f;
        _lastContactCarvePressure01 = _contactCarvePressure01;
        _contactCarvePressure01 = 0f;

        TickEmptyTankStun(dt); // Score mode: refill + brake while stunned (Vehicle.Stun.cs)
        DoPlowTick();
        UpdateScoutingPreview();
        RefreshVehicleKeepClearIfNeeded();

        if (!boosting) _plowVelocityDrain = 0f;
        // --- Input hygiene: if Move() hasn't been called recently, treat as zero ---
        if (Time.time - _lastMoveStamp > vehicleConfig.inputTimeout) _moveInput = Vector2.zero;

        UpdatePressureInstability();
        UpdateMovementAndFuel(dt);
        UpdateHeading(dt);
        UpdateVoidEnergyRecovery(dt);
        UpdateIdleTracking();
        UpdateEnergyBreakdownLog(dt);

// Stats + audio

    UpdateDistanceCovered();
    ClampAngularVelocity();
    audioManager.AdjustPitch(rb.linearVelocity.magnitude * 0.1f);
    // Suspended during motif bridges/path-choice transitions (gfm.BridgePending) and ghost
    // cycles: a vehicle deliberately carried off-screen through a maze exit looks identical to
    // one that's drifted out of bounds by accident, and this system was snapping it straight
    // back to its last near-edge position every ~0.75s, fighting the scripted exit/entry travel.
    if (vehicleConfig.enableRecovery && !gfm.BridgePending && !gfm.GhostCycleInProgress)
    {
        UpdateSafeAnchor();
        RecoverIfNeeded();
    }
    // A ship wedged on (or embedded in) a wall it can't carve has no other way out: interstitial
    // maze walls during the bridge, Cosmic Blocks / vault walls / bypass-proof Solid dust otherwise.
    UpdateWallUnwedge();

}

    private void UpdatePressureInstability()
    {
        if (profile.pressureInstabilityRadius <= 0f || profile.pressureInstabilityStrength01 <= 0f)
        {
            _lastPressureFactor = 0f;
            return;
        }
        int pCount = Physics2D.OverlapCircle(rb.position, profile.pressureInstabilityRadius,
                                             _pressureFilter, _pressureHits);
        if (pCount == 0) { _lastPressureFactor = 0f; return; }

        float minSqrDist = float.MaxValue;
        for (int i = 0; i < pCount; i++)
        {
            if (_pressureHits[i] == null) continue;
            float sqr = ((Vector2)_pressureHits[i].transform.position - rb.position).sqrMagnitude;
            if (sqr < minSqrDist) minSqrDist = sqr;
        }
        _lastPressureFactor = 1f - Mathf.InverseLerp(0f, profile.pressureInstabilityRadius, Mathf.Sqrt(minSqrDist));
    }

    private void UpdateMovementAndFuel(float dt)
    {
        // A recovery glide (Vehicle.Recovery.cs) has sole authority over rb.position/linearVelocity
        // while it runs — suspending accel/steering/coast-brake/boost here prevents it fighting
        // the scripted return.
        if (_movementLocked) return;

        if (boosting) _boostHeldSeconds += dt;

        bool hasInput = _moveInput.sqrMagnitude > 0.0001f;

        if (hasInput || boosting)
        {
            Vector2 steerDir = hasInput
                ? _moveInput.normalized
                : (_lastNonZeroInput.sqrMagnitude > 0f ? _lastNonZeroInput : (Vector2)transform.up);

            float authority = GetEffectiveAuthority();
            Vector2 effectiveDir = (authority >= 1f || rb.linearVelocity.sqrMagnitude < 0.01f)
                ? steerDir
                : BlendSteerDirection(rb.linearVelocity.normalized, steerDir, authority);

            Vector2 desiredVel = effectiveDir * arcadeMaxSpeed * CarvePushbackSpeedMul();
            float   accelUsed  = boosting ? profile.arcadeBoostAccel : profile.arcadeAccel;
            if (accelUsed > 0f)
            {
                Vector2 dv      = desiredVel - rb.linearVelocity;
                float   maxStep = accelUsed * dt;
                rb.linearVelocity += (dv.sqrMagnitude > maxStep * maxStep) ? dv.normalized * maxStep : dv;
            }
        }
        else
        {
            Vector2 v = rb.linearVelocity;
            if (v.sqrMagnitude > 0f && profile.coastBrakeForce > 0f)
                rb.AddForce(-v * profile.coastBrakeForce, ForceMode2D.Force);
            if (v.magnitude < profile.stopSpeed && Mathf.Abs(rb.angularVelocity) < profile.stopAngularSpeed)
            {
                rb.linearVelocity  = Vector2.zero;
                rb.angularVelocity = 0f;
            }
        }

        ApplyTurbulenceBuffet(dt);

        // Plow drag: applied after acceleration so high-resistance cells create real terminal velocity
        if (_plowVelocityDrain > 0f && rb.linearVelocity.sqrMagnitude > 0.01f)
            rb.linearVelocity *= Mathf.Max(0f, 1f - _plowVelocityDrain);

        ApplyCarveBite();

        if (boosting && energyLevel > 0f)
        {
            float flatBoostCost = _burnRateMultiplier * profile.burnRate * dt; // burnRate is fuel/sec
            if (profile.boostSpoolUpSeconds > 0f)
            {
                float spoolUp01 = Mathf.Clamp01(_boostHeldSeconds / profile.boostSpoolUpSeconds);
                flatBoostCost *= Mathf.Lerp(0.25f, 1f, spoolUp01);
            }
            ConsumeEnergy(flatBoostCost, EnergySource.Boost);
        }
    }

    // ---- Carve pushback (docs/audits/ENERGY_AUDIT.md §8) ----
    // Pressure applied this tick: plow footprint now, hull contact from the last physics step.
    // Only while boosting — coasting into dust is handled by the dust's own colliders.
    private float CurrentCarvePressure01() =>
        boosting ? Mathf.Max(_carvePressure01, _lastContactCarvePressure01) : 0f;

    private float CarvePushbackSpeedMul()
    {
        _appliedCarvePressure01 = CurrentCarvePressure01();
        return vehicleConfig != null ? vehicleConfig.CarvePushbackSpeedMul(_appliedCarvePressure01) : 1f;
    }

    // One-shot speed loss when the ship first bites into harder dust (pressure jumps in a tick).
    private void ApplyCarveBite()
    {
        float p = CurrentCarvePressure01();
        float prev = _prevAppliedCarvePressure01;
        // Decaying memory: pressure must fall away for ~0.5 s before a full bite can fire again,
        // so flicker at dust edges (cells breaking, footprint grazing) doesn't stutter the ship.
        _prevAppliedCarvePressure01 = Mathf.Max(p, prev - Time.fixedDeltaTime * 2f);
        if (vehicleConfig == null || vehicleConfig.carveBiteSpeedLoss <= 0f) return;
        if (p - prev < vehicleConfig.carveBiteThreshold) return;
        if (rb.linearVelocity.sqrMagnitude <= 0.01f) return;
        rb.linearVelocity *= Mathf.Max(0f, 1f - vehicleConfig.carveBiteSpeedLoss * p);
    }

    // ---- Heading ----
    // The nose used to snap to the raw post-solve velocity every tick. Against a wall the
    // solver's push-out velocity flips direction tick to tick, the nose followed it, and the
    // rotated polygon hull dug back into the wall — a jitter loop. Now:
    //   idle (no drift input, no charge) + touching → heading held, rotation frozen, push-out
    //     speed capped, so the nose stays put while the contact settles;
    //   steering + touching → turn toward the input, not the solver's deflected velocity;
    //   free flight → turn toward the velocity heading (above a minimum speed);
    // always at a capped turn rate via MoveRotation, so it interpolates.
    private bool _headingFrozenForContact;

    private void UpdateHeading(float dt)
    {
        if (rb == null) return;
        if (_movementLocked || rb.bodyType != RigidbodyType2D.Dynamic)
        {
            ReleaseContactHeadingFreeze();
            return;
        }

        bool hasInput = _moveInput.sqrMagnitude > 0.0001f;
        bool steering = hasInput || boosting;
        bool touching = rb.GetContacts(_stuckContacts) > 0;

        if (!steering && touching)
        {
            // Only freeze (and later release) what we add — never clear an authored constraint.
            if (!_headingFrozenForContact && (rb.constraints & RigidbodyConstraints2D.FreezeRotation) == 0)
            {
                rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
                _headingFrozenForContact = true;
            }
            rb.angularVelocity = 0f;
            float cap = vehicleConfig != null ? vehicleConfig.contactIdleMaxSpeed : 0.5f;
            if (cap > 0f && rb.linearVelocity.sqrMagnitude > cap * cap)
                rb.linearVelocity = rb.linearVelocity.normalized * cap;
            return;
        }

        ReleaseContactHeadingFreeze();

        Vector2 dir;
        float minSpeed = vehicleConfig != null ? vehicleConfig.headingMinSpeed : 0.25f;
        if (touching || rb.linearVelocity.sqrMagnitude < minSpeed * minSpeed)
        {
            // Pressing into something (or nearly stopped): face where the player is steering.
            if (hasInput) dir = _moveInput.normalized;
            else if (boosting && _lastNonZeroInput.sqrMagnitude > 0f) dir = _lastNonZeroInput;
            else return;
        }
        else
        {
            dir = rb.linearVelocity.normalized;
        }

        float target  = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        float turn    = vehicleConfig != null ? vehicleConfig.headingTurnRateDegPerSec : 720f;
        float next    = turn > 0f ? Mathf.MoveTowardsAngle(rb.rotation, target, turn * dt) : target;
        rb.angularVelocity = 0f;
        rb.MoveRotation(next);
    }

    private void ReleaseContactHeadingFreeze()
    {
        if (!_headingFrozenForContact || rb == null) return;
        rb.constraints &= ~RigidbodyConstraints2D.FreezeRotation;
        _headingFrozenForContact = false;
    }

    private void Update()
    {
        TickManualReleaseCue();
        TickNoteTrail();
        TickCarveTrail(Time.deltaTime);
        TickStatusGlow(Time.deltaTime);
        TickReleaseApproachCue();
    }

    public void SetDrumTrack(DrumTrack drums)
        {
            drumTrack = drums;
        }

    // Turns the velocity heading toward the steer direction by authority × the angle between them.
    // (A straight Lerp of unit vectors collapses when they're opposed: below 0.5 authority it kept
    // pointing along the OLD velocity, so a hard reversal boosted the wrong way and the ship never
    // turned around.) Small angles behave the same as the Lerp did.
    private static Vector2 BlendSteerDirection(Vector2 velDir, Vector2 steerDir, float authority)
    {
        float ang = Vector2.SignedAngle(velDir, steerDir);
        if (Mathf.Abs(ang) > 179.9f) ang = 180f; // exactly opposite: pick a side and keep turning
        float rad = ang * Mathf.Clamp01(authority) * Mathf.Deg2Rad;
        float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
        return new Vector2(velDir.x * c - velDir.y * s, velDir.x * s + velDir.y * c);
    }

    private float GetEffectiveAuthority()
    {
        float auth = profile.directionalAuthority01;

        if (profile.plowSteeringPenalty01 > 0f && _isActivePlow)
            auth *= 1f - profile.plowSteeringPenalty01;

        if (profile.pressureInstabilityStrength01 > 0f && _lastPressureFactor > 0f)
            auth *= 1f - _lastPressureFactor * profile.pressureInstabilityStrength01;

        float turb = CurrentTurbulence01;
        if (turb > 0f)
            auth *= 1f - turb * vehicleConfig.turbulenceAuthorityPenalty01;

        if (profile.speedInstabilityStrength01 > 0f)
        {
            float speedFactor = Mathf.Clamp01(rb.linearVelocity.magnitude / profile.arcadeMaxSpeed);
            auth *= 1f - speedFactor * profile.speedInstabilityStrength01;
        }

        return Mathf.Clamp01(auth);
    }

    // ---- Turbulence (e.g. flying through a dormant PhaseStar's ghost) ----
    // Strength holds at its peak while refreshed, then fades linearly to 0 over the linger window.
    private float _turbulencePeak01;
    private float _turbulenceStartFadeAt;
    private float _turbulenceEndAt;
    // Per-ship noise offset (Random can't be called from a MonoBehaviour field initializer).
    private float TurbulenceSeed => (_id * 97.31f) % 1000f;

    private float CurrentTurbulence01
    {
        get
        {
            float now = Time.time;
            if (now >= _turbulenceEndAt) return 0f;
            if (now <= _turbulenceStartFadeAt) return _turbulencePeak01;
            return _turbulencePeak01 * Mathf.InverseLerp(_turbulenceEndAt, _turbulenceStartFadeAt, now);
        }
    }

    /// <summary>Buffets the ship sideways and loosens its steering for a moment. Call every tick
    /// while the source is in contact; it lingers for lingerSeconds after the last call.</summary>
    public void ApplyTurbulence(float strength01, float lingerSeconds)
    {
        float s = Mathf.Max(CurrentTurbulence01, Mathf.Clamp01(strength01));
        _turbulencePeak01 = s;
        _turbulenceStartFadeAt = Time.time;
        _turbulenceEndAt = Time.time + Mathf.Max(0.01f, lingerSeconds);
    }

    private void ApplyTurbulenceBuffet(float dt)
    {
        float turb = CurrentTurbulence01;
        if (turb <= 0f || vehicleConfig.turbulenceLateralAccel <= 0f) return;

        Vector2 v = rb.linearVelocity;
        Vector2 side = v.sqrMagnitude > 0.01f
            ? Vector2.Perpendicular(v.normalized)
            : (Vector2)transform.right;
        float t = Time.time * Mathf.Max(0.01f, vehicleConfig.turbulenceFrequency);
        float lateral = Mathf.PerlinNoise(t, TurbulenceSeed) * 2f - 1f;
        float surge   = Mathf.PerlinNoise(TurbulenceSeed, t) * 2f - 1f;
        Vector2 forward = v.sqrMagnitude > 0.01f ? v.normalized : (Vector2)transform.up;
        rb.linearVelocity += (side * lateral + forward * surge * 0.35f)
                             * (vehicleConfig.turbulenceLateralAccel * turb * dt);
    }

    public void Move(Vector2 direction)
    {
        // Locked during an animated recovery glide (Vehicle.Recovery.cs) — works regardless of
        // input driver (local player, AI, ...) since the lock lives here rather than on any one
        // input source.
        if (_movementLocked) return;
        if (IsStunned) return; // empty-tank stun (Score): no steering; _moveInput times out to zero

        if (direction.magnitude < profile.inputDeadzone) direction = Vector2.zero;

        _moveInput     = direction;
        if (direction.sqrMagnitude > 0f) _lastNonZeroInput = direction.normalized;
        _lastMoveStamp = Time.time;
        // Facing a stopped ship toward its input is UpdateHeading's job (turn-rate capped).
    }
    private void Fly()
        {
            if (trail != null && activeTrail == null)
            {
                activeTrail = Instantiate(trail, transform);
                _activeTrailRenderer = activeTrail.GetComponent<TrailRenderer>();
                InitCarveTrail();
            }

            if (_activeTrailRenderer != null)
                _activeTrailRenderer.emitting = true;
        }
    public void TurnOnBoost(float triggerValue)
    {
        if (IsStunned) return; // empty-tank stun (Score): the polled trigger re-engages boost after
        BoostRequested = true;

        if (energyLevel > 0 && !boosting)        {
            boosting = true;
            _boostHeldSeconds = 0f;

            if (audioManager != null && thrustClip != null)
                audioManager.PlayLoopingSound(thrustClip, .1f);
            Fly();
        }
        _burnRateMultiplier = Mathf.Max(0.2f, triggerValue);
    }
    public void TurnOffBoost()
    {
        BoostRequested = false;
        if (audioManager != null)
        {
            audioManager.StopSound();
        }
        boosting = false;
        _isActivePlow = false;
        _boostHeldSeconds = 0f;
        _burnRateMultiplier = 0f; // Reset the multiplier when not boosting

        if (_activeTrailRenderer != null)
            _activeTrailRenderer.emitting = false;
    }
    void OnDisable()
    {
        // A recovery glide stops with the object; without this its movement lock (which also
        // blocks boost) would outlive it.
        if (_recoveryRoutine != null || _movementLocked)
        {
            _recoveryRoutine = null;
            _movementLocked = false;
        }
        CancelRingPhase();
        RestoreFromCloseUp();
        if (gfm == null || gfm.dustGenerator == null) return;

        gfm.dustGenerator.ReleaseVehicleKeepClear(_id);
    }
    private void OnDestroy()
    {
        ReleaseTrackLock();

        if (gfm == null) gfm = GameFlowManager.Instance;

        var gen = (gfm != null) ? gfm.dustGenerator : null;
        if (gen == null) return;

        gen.ReleaseVehicleKeepClear(_id);
    }
    private void UpdateDistanceCovered()
    {
        // Calculate the distance covered since the last frame
        float distance = Vector3.Distance(transform.position, lastPosition);
        playerStats.distanceCovered += (int)distance;
        playerStats.AddScore((int)distance); // Award points for distance

        lastPosition = transform.position;
    }

    private void ClampAngularVelocity()
        {
            float maxAngularVelocity = vehicleConfig.maxAngularVelocityDegPerSec;
            if (rb != null)
            {
                rb.angularVelocity = Mathf.Clamp(rb.angularVelocity, -maxAngularVelocity, maxAngularVelocity);
            }
        }

    public Sprite GetBaseSprite()
    {
        return baseSprite.sprite;
    }

    public Bounds GetVisualBounds() => baseSprite != null ? baseSprite.bounds : default;

    /// <summary>
    /// World-space radius of the ship's hull, used to start the note tether at the hull edge.
    /// Uses the sprite's local (unrotated) bounds so the radius stays stable as the ship turns.
    /// </summary>
    public float GetHullRadiusWorld()
    {
        float scale = Look.tetherHullRadiusScale;
        if (baseSprite != null && baseSprite.sprite != null)
        {
            Vector3 ext = baseSprite.sprite.bounds.extents;
            Vector3 ls = baseSprite.transform.lossyScale;
            float r = Mathf.Min(ext.x * Mathf.Abs(ls.x), ext.y * Mathf.Abs(ls.y));
            if (r > 0f) return r * scale;
        }
        return GetColliderBoundingRadiusWorld() * scale;
    }

    private Collider2D _boundsCollider;

    /// <summary>The ship's own hull collider (the one on this GameObject).</summary>
    public Collider2D BoundsCollider
    {
        get
        {
            if (_boundsCollider == null) _boundsCollider = GetComponent<Collider2D>();
            return _boundsCollider;
        }
    }

    public float GetColliderBoundingRadiusWorld()
    {
        if (_boundsCollider == null) _boundsCollider = GetComponent<Collider2D>();
        var col = _boundsCollider;
        return col != null ? Mathf.Max(col.bounds.extents.x, col.bounds.extents.y) : 0.35f;
    }
}
