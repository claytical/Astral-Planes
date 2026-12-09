using UnityEngine;

[DisallowMultipleComponent]
public class SuperNodeTrackNode : TrackNode
{
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private Explode        _explode;

    [Tooltip("Movement, lifetime and look. Shared asset: Resources/Config/Discovery Nodes/Gameplay/SuperNodeTrackNodeConfig.")]
    [SerializeField] private SuperNodeTrackNodeConfig config;

    private SuperNodeTrackNodeConfig Cfg
    {
        get
        {
            if (config != null) return config;
            Debug.LogError($"{name}: SuperNodeTrackNodeConfig not assigned — using field defaults. Assign one in the Inspector.");
            config = ScriptableObject.CreateInstance<SuperNodeTrackNodeConfig>();
            return config;
        }
    }

    private float minSpeed => Cfg.minSpeed;
    private float maxSpeed => Cfg.maxSpeed;
    private int maxLifetimeLoops => Cfg.maxLifetimeLoops;
    private int minLifetimeLoops => Cfg.minLifetimeLoops;
    private float reactionDelayMin => Cfg.reactionDelayMin;
    private float reactionDelayMax => Cfg.reactionDelayMax;
    private float pathCommitDuration => Cfg.pathCommitDuration;
    private float continuityBias => Cfg.continuityBias;
    private float turnJitterDeg => Cfg.turnJitterDeg;
    private float burstDuration => Cfg.burstDuration;
    private float pauseDuration => Cfg.pauseDuration;
    private float burstSpeedMultiplier => Cfg.burstSpeedMultiplier;
    private float pauseSpeedMultiplier => Cfg.pauseSpeedMultiplier;
    private float turnRate => Cfg.turnRate;
    private float hesitation => Cfg.hesitation;
    private float lookaheadDistance => Cfg.lookaheadDistance;
    private float wallHugBonus => Cfg.wallHugBonus;
    private float sideCheckDistance => Cfg.sideCheckDistance;
    private float stallCheckInterval => Cfg.stallCheckInterval;
    private float stallMoveThreshold => Cfg.stallMoveThreshold;
    private float fleeRadius => Cfg.fleeRadius;
    private float fleeSpeedMultiplier => Cfg.fleeSpeedMultiplier;
    private float spawnGraceSeconds => Cfg.spawnGraceSeconds;
    private int ascendLoopsOverride => Cfg.ascendLoopsOverride;
    private float dustFadeSeconds => Cfg.dustFadeSeconds;

    [Tooltip("Face turn and wobble. Unassigned = Resources/Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig.")]
    [SerializeField] private DiscoveryNodeLookConfig lookConfig;
    private DiscoveryNodeLookConfig _look;
    private DiscoveryNodeLookConfig Look => _look ??= DiscoveryNodeLookConfig.OrDefault(lookConfig, this);

    [Header("Visual")]
    [SerializeField] private ParticleSystem _particles;
    [Tooltip("Child that carries the sprite. Face turn and wobble rotate only this, so the root's colliders never turn.")]
    [SerializeField] private Transform _spritePivot;

    public InstrumentTrack AssignedTrack { get; private set; }
    public System.Action<bool> OnResolved;

    private float _spawnTime;
    private bool  _collected;
    private float _speed;
    private int   _totalShardCount;

    private Rigidbody2D         _rb;
    private DrumTrack           _drum;
    private CosmicDustGenerator _dustGen;

    private bool  _isInBurst;
    private float _burstTimer;

    private Vector2 _lastStallCheckPos;
    private float   _nextStallCheckAt;
    // Shadows TrackNode._stallHits — RunStallCheck below still owns its own
    // stall detection/escape; unified onto the base's TrySampleStall in Phase C2.
    private new int _stallHits;

    private float _facedAngle;
    private float _wobblePhase;

    private static readonly RaycastHit2D[] _lookaheadBuffer = new RaycastHit2D[8];

    private void Reset()
    {
        _renderer  = GetComponentInChildren<SpriteRenderer>();
        _explode   = GetComponent<Explode>();
        _particles = GetComponentInChildren<ParticleSystem>();
        if (_renderer != null && _renderer.transform != transform) _spritePivot = _renderer.transform;
    }

    private void Awake()
    {
        _rb        = GetComponent<Rigidbody2D>();
        _spawnTime = Time.time;

        if (_renderer  == null) _renderer  = GetComponentInChildren<SpriteRenderer>();
        if (_explode   == null) _explode   = GetComponent<Explode>();
        if (_particles == null) _particles = GetComponentInChildren<ParticleSystem>();
        if (_spritePivot == null && _renderer != null && _renderer.transform != transform)
            _spritePivot = _renderer.transform;
        if (_spritePivot == null)
            Debug.LogWarning($"{name}: no Sprite Pivot child — the SuperNode won't face its heading or wobble (the root must not rotate, it carries the colliders).", this);

        if (_rb != null)
        {
            _rb.gravityScale   = 0f;
            _rb.linearDamping  = 0f;
            _rb.angularDamping = 0f;
            _rb.constraints    = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    public void Setup(InstrumentTrack track, float difficulty01, DrumTrack drum, int totalShardCount)
    {
        AssignedTrack     = track;
        _drum             = drum;
        _spawnTime        = Time.time;
        _loopsSinceSpawn  = 0;
        _totalShardCount  = totalShardCount;

        _speed            = Mathf.Lerp(minSpeed, maxSpeed, difficulty01);
        _expireAfterLoops = Mathf.RoundToInt(Mathf.Lerp(maxLifetimeLoops, minLifetimeLoops, difficulty01));

        if (track != null)
        {
            if (_renderer != null) _renderer.color = track.DisplayColor;
            _explode?.SetTint(track.DisplayColor);
        }

        if (drum != null)
        {
            SubscribeLoopBoundary(drum);
            _dustGen = drum.GetComponentInChildren<CosmicDustGenerator>()
                       ?? Object.FindAnyObjectByType<CosmicDustGenerator>();
        }

        if (_particles != null)
        {
            var main = _particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
        }

        _carveDir                = Random.insideUnitCircle.normalized;
        _isInBurst               = true;
        _burstTimer              = burstDuration;
        _nextDirectionDecisionAt = Time.time;
        _pathCommitUntil         = 0f;
        _lastStallCheckPos       = transform.position;
        _nextStallCheckAt        = Time.time + stallCheckInterval;
        _stallHits               = 0;

        RunDirectionScan(_rb != null ? _rb.position : (Vector2)transform.position);
    }

    private void OnDisable()
    {
        UnsubscribeLoopBoundary();
    }

    private void OnDestroy()
    {
        UnsubscribeLoopBoundary();
    }

    private void FixedUpdate()
    {
        if (_collected || _rb == null) return;

        Vector2 myPos = _rb.position;

        // Flee overrides everything
        var fleeVehicle = GetNearestVehicleWithin(myPos, fleeRadius);
        if (fleeVehicle != null)
        {
            Vector2 away = myPos - (Vector2)fleeVehicle.transform.position;
            if (away.sqrMagnitude < 0.001f) away = Random.insideUnitCircle;
            ApplyVelocityBlend(away.normalized * (_speed * fleeSpeedMultiplier));
            ApplyVisualRotation();
            ClampToBounds();
            return;
        }

        UpdateBurstPause();

        // Rescan when commitment window expires and reaction delay has elapsed,
        // or immediately when non-matching dust is directly ahead
        bool commitExpired = Time.time >= _pathCommitUntil;
        bool scanReady     = Time.time >= _nextDirectionDecisionAt;
        bool wallAhead     = HasNonMatchingDustAhead(myPos, _carveDir);

        if ((commitExpired && scanReady) || wallAhead)
            RunDirectionScan(myPos);

        float speedMult = _isInBurst ? burstSpeedMultiplier : pauseSpeedMultiplier;
        ApplyVelocityBlend(_carveDir * (_speed * speedMult));

        ApplyVisualRotation();
        RunStallCheck(myPos);
        ClampToBounds();
    }

    private void UpdateBurstPause()
    {
        _burstTimer -= Time.fixedDeltaTime;
        if (_burstTimer > 0f) return;

        _isInBurst  = !_isInBurst;
        _burstTimer = _isInBurst ? burstDuration : pauseDuration;

        if (_isInBurst)
        {
            _explode?.SetBurstDirection(_carveDir);
            _explode?.PreExplode();
            RunDirectionScan(_rb != null ? _rb.position : (Vector2)transform.position);
        }
    }

    protected override float TurnJitterDegrees() => turnJitterDeg;
    protected override float NextReactionDelay() => Random.Range(reactionDelayMin, reactionDelayMax);
    protected override float NextPathCommitDuration() => pathCommitDuration;

    protected override float ScoreDirection(Vector2 pos, Vector2 dir)
    {
        float score = 0f;

        float dot = Vector2.Dot(dir, _carveDir);
        if (dot < -0.5f) return 0.1f;  // U-turn rejection
        if (dot > 0f) score += continuityBias * dot;

        // Forward lookahead
        Vector2 rayStart = pos + dir * 0.25f;
        int count = Physics2D.Raycast(rayStart, dir, ContactFilter2D.noFilter, _lookaheadBuffer, lookaheadDistance * 2f);
        for (int i = 0; i < count; i++)
        {
            var hit = _lookaheadBuffer[i];
            if (!hit.collider) continue;
            if (hit.collider.attachedRigidbody == _rb) continue;
            var dust = hit.collider.GetComponent<CosmicDust>();
            if (dust == null) continue;

            if (AssignedTrack != null && dust.Role == AssignedTrack.assignedRole)
                score += 3.5f;   // strong pull toward matching territory
            else
                score -= 1.0f;   // mild penalty; physics bounce handles the deflection
            break;
        }

        // Side wall check — reward staying near any dust (wall-hugging)
        Vector2 perp = new Vector2(-dir.y, dir.x);
        if (QuickDustCheck(pos, perp, sideCheckDistance) || QuickDustCheck(pos, -perp, sideCheckDistance))
            score += wallHugBonus;

        return score;
    }

    private bool QuickDustCheck(Vector2 pos, Vector2 dir, float distance)
    {
        int count = Physics2D.Raycast(pos + dir * 0.1f, dir, ContactFilter2D.noFilter, _lookaheadBuffer, distance);
        for (int i = 0; i < count; i++)
        {
            var hit = _lookaheadBuffer[i];
            if (!hit.collider) continue;
            if (hit.collider.attachedRigidbody == _rb) continue;
            if (hit.collider.GetComponent<CosmicDust>() != null) return true;
        }
        return false;
    }

    private void RunStallCheck(Vector2 myPos)
    {
        if (Time.time < _nextStallCheckAt) return;
        _nextStallCheckAt = Time.time + stallCheckInterval;

        float moved = Vector2.Distance(myPos, _lastStallCheckPos);
        _lastStallCheckPos = myPos;

        if (moved < stallMoveThreshold)
        {
            _stallHits++;
            if (_stallHits >= 2)
            {
                float escapeRad = Random.Range(140f, 200f) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(escapeRad), sin = Mathf.Sin(escapeRad);
                _carveDir = new Vector2(
                    _carveDir.x * cos - _carveDir.y * sin,
                    _carveDir.x * sin + _carveDir.y * cos).normalized;

                _stallHits       = 0;
                _isInBurst       = true;
                _burstTimer      = burstDuration;
                _pathCommitUntil = 0f;
                RunDirectionScan(myPos);
            }
        }
        else
        {
            _stallHits = 0;
        }
    }

    private void ApplyVelocityBlend(Vector2 desiredVel)
    {
        float blend = Mathf.Clamp01(turnRate * (1f - hesitation) * Time.fixedDeltaTime);
        _rb.linearVelocity = Vector2.Lerp(_rb.linearVelocity, desiredVel, blend);
    }

    // Rotates the Sprite Pivot child only. The root carries the Rigidbody and the diamond dust
    // collider; turning it made the collision footprint swing with the wobble.
    private void ApplyVisualRotation()
    {
        if (_spritePivot == null) return;
        float spd = _rb.linearVelocity.magnitude;
        if (spd < 0.05f) return;

        float targetAngle = Mathf.Atan2(_rb.linearVelocity.y, _rb.linearVelocity.x) * Mathf.Rad2Deg - 90f;
        var look = Look;
        _facedAngle = Mathf.MoveTowardsAngle(_facedAngle, targetAngle, look.superNodeFaceTurnRate * Time.fixedDeltaTime);

        float wobbleHz = Mathf.Lerp(look.superNodeWobbleHzRange.x, look.superNodeWobbleHzRange.y, Mathf.Clamp01(spd / maxSpeed));
        _wobblePhase += Time.fixedDeltaTime * wobbleHz * Mathf.PI * 2f;

        _spritePivot.rotation = Quaternion.Euler(0f, 0f, _facedAngle + Mathf.Sin(_wobblePhase) * look.superNodeWobbleDeg);
    }

    private void ClampToBounds()
    {
        if (_drum != null && _drum.TryGetPlayAreaWorld(out var area))
            SuperNodeSteeringMath.ClampToBounds(_rb,
                Rect.MinMaxRect(area.left, area.bottom, area.right, area.top));
    }

    private bool HasNonMatchingDustAhead(Vector2 pos, Vector2 dir)
    {
        Vector2 rayStart = pos + dir * 0.25f;
        int count = Physics2D.Raycast(rayStart, dir, ContactFilter2D.noFilter, _lookaheadBuffer, lookaheadDistance);
        for (int i = 0; i < count; i++)
        {
            var hit = _lookaheadBuffer[i];
            if (!hit.collider) continue;
            if (hit.collider.attachedRigidbody == _rb) continue;
            var dust = hit.collider.GetComponent<CosmicDust>();
            if (!dust) continue;
            if (AssignedTrack != null && dust.Role == AssignedTrack.assignedRole) continue;
            return true;
        }
        return false;
    }

    private Vehicle GetNearestVehicleWithin(Vector2 pos, float radius)
    {
        // Vehicle count is always small (<=4), so a direct scan is strictly cheaper than a
        // Physics2D.OverlapCircle query plus a GetComponentInParent walk per hit — same
        // idiom as Collectable.Movement.cs TryGetFleeThreat. Runs every FixedUpdate per
        // active SuperNodeTrackNode (up to one per role).
        var vehicles = GameRefs.Vehicles;
        if (vehicles == null || vehicles.Count == 0) return null;

        Vehicle nearest   = null;
        float   nearestSq = radius * radius;
        for (int i = 0; i < vehicles.Count; i++)
        {
            var v = vehicles[i];
            if (v == null) continue;
            float dsq = ((Vector2)v.transform.position - pos).sqrMagnitude;
            if (dsq < nearestSq) { nearestSq = dsq; nearest = v; }
        }
        return nearest;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected || Time.time - _spawnTime < spawnGraceSeconds) return;
        var vehicle = other.GetComponentInParent<Vehicle>();
        if (vehicle != null)
            Collect(vehicle);
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (_dustGen == null || _drum == null || col.collider == null) return;
        var dust = col.collider.GetComponent<CosmicDust>();
        if (dust == null) return;
        if (AssignedTrack != null && dust.Role != AssignedTrack.assignedRole) return;
        Vector2Int cell = _drum.WorldToGridPosition(dust.transform.position);
        _dustGen.CarveCellPreserveGray(cell, dustFadeSeconds, DustClearSource.SuperNode);
    }

    private void Collect(Vehicle vehicle)
    {
        _collected = true;

        if (vehicle != null && _totalShardCount > 0)
            vehicle.CollectEnergy(vehicle.capacity / _totalShardCount);

        if (AssignedTrack != null)
        {
            var rings = GameRefs.RingGlyphs;
            rings?.SetSuperNodeMode(true);
            var (fromBin, toBin) = AssignedTrack.InstantFillAllBins(toMaxCapacity: true);

            if (toBin > fromBin)
            {
                int binSz = AssignedTrack.BinSize();
                AssignedTrack.controller?.StartSuperNodeCompletionSequence(
                    AssignedTrack, fromBin, toBin, ascendLoopsOverride, binSz, _drum);
            }
            else
            {
                AssignedTrack.controller?.CheckAndTriggerAllTracksMaxed(applyImmediately: false);
            }

            AssignedTrack.controller?.StageAltChordIfAllTracksMaxed();
        }

        Resolve(wasCaught: true);
    }

    protected override void Expire()
    {
        _collected = true;
        Resolve(wasCaught: false);
    }

    protected override bool IsResolvedOrHandled => _collected;

    private void Resolve(bool wasCaught)
    {
        if (!TryMarkResolved()) return;
        OnResolved?.Invoke(wasCaught);
        _explode?.Permanent();
        if (_explode == null) Destroy(gameObject);
    }
}
