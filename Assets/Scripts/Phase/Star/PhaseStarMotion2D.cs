using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public sealed partial class PhaseStarMotion2D : MonoBehaviour
{
    public event Action<Vector2> OnVelocityChanged;

    private PhaseStar _star;

    public Func<IReadOnlyList<Vector2>> VehiclePositionsProvider;

    [Tooltip("Shared PhaseStar tuning (Resources/Config/Phase & Star/Gameplay/PhaseStarConfig). Unassigned = that asset is loaded.")]
    [SerializeField] private PhaseStarConfig config;
    private PhaseStarConfig _cfg;
    private PhaseStarConfig Cfg => _cfg ??= PhaseStarConfig.OrDefault(config, this);
    [Tooltip("How the star looks. Optional; empty = Resources/Config/Phase & Star/Visual/PhaseStarLookConfig.")]
    [SerializeField] private PhaseStarLookConfig lookConfig;
    private PhaseStarLookConfig _lookCfg;
    private PhaseStarLookConfig LookCfg => _lookCfg ??= PhaseStarLookConfig.OrDefault(lookConfig, this);
    // Shared tuning (PhaseStarConfig → 3. Motion). Dormant stars are ghosts: ships pass through,
    // get buffeted, and scatter the star elsewhere (ghost.*).
    private PhaseStarConfig.ScreenBoundsTuning bounds => Cfg.bounds;
    private PhaseStarConfig.VehicleAvoidanceTuning avoidance => Cfg.avoidance;
    private PhaseStarConfig.SteeringTuning steering => Cfg.steering;
    private PhaseStarConfig.NavigatorBlendTuning navBlend => Cfg.navBlend;
    private PhaseStarConfig.GhostDriftTuning ghost => Cfg.ghost;
    private float pushDecayPerSecond => Cfg.pushDecayPerSecond;
    private float frozenSettleDeceleration => Cfg.frozenSettleDeceleration;
    private float hardClampOvershootWorld => Cfg.hardClampOvershootWorld;
    private float softEdgeVelocityDamp => Cfg.softEdgeVelocityDamp;

    private Vector2 _pushVelocity = Vector2.zero;
    private float _speedMul = 1f;

    private bool _frozen;

    // Ghost drift: requested by PhaseStar while dormant; _ghostCollisionsIgnored tracks whether
    // vehicle<->star collisions are currently ignored (stays on until no ship overlaps, so the
    // star never turns solid inside a hull).
    private bool _ghostRequested;
    private bool _ghostCollisionsIgnored;
    private Collider2D[] _starColliders;
    private readonly List<Collider2D> _ghostIgnoredVehicleCols = new();
    private readonly List<Collider2D> _vehicleColScratch = new();

    public void SetGhostDrift(bool on) => _ghostRequested = on;

    private Vector2? _overrideTarget;
    public void SetOverrideTarget(Vector2? target) { _overrideTarget = target; }

    public void SetSpeedMultiplier(float mul) => _speedMul = Mathf.Max(0f, mul);

    // Parked = the star's colliders are off (hidden for a burst / while a node is alive). It
    // must not move then: with no collider it swam or hunted straight through dust and
    // reappeared on the far side of a wall (STAR_NODE_MOTION_AUDIT S1). Driven by
    // PhaseStar.EnableColliders/DisableColliders; independent of Enable/SetFrozen.
    private bool _parked;
    public bool IsParked => _parked;
    public void SetParked(bool parked)
    {
        if (_parked == parked) return;
        _parked = parked;
        _pushVelocity = Vector2.zero;
        if (parked && _rb)
        {
            EndEntrance(snapToTarget: true);
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
        }
    }

    public void SetFrozen(bool frozen)
    {
        if (_frozen == frozen) return;

        _frozen = frozen;
        _pushVelocity = Vector2.zero;

        if (frozen && _rb)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            // Frozen = no self-steering, NOT immovable: a position-locked (FreezeAll) star acts as
            // an infinite-mass wall, and a ship overlapping or wedged against one gets pinned in
            // place (X-agong stuck-on-dormant-star bug). FixedUpdate settles shoves back to rest.
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        else if (!frozen && _enabled && _rb)
        {
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    private Rigidbody2D _rb;
    private PhaseStarBehaviorProfile _profile;
    private bool _enabled;
    private Vector2 _driftDir;
    private float _rechooseTimer;
    private Camera _cam;

    private PhaseStarCravingNavigator _navigator;
    private readonly List<Vector2> _vehiclePositionsScratch = new();

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        // Smooth rendering between physics ticks (the prefab ships with interpolation off).
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        _cam = Camera.main;
        _driftDir = Random.insideUnitCircle.normalized;
        _rechooseTimer = 0f;

        ApplyBodyType();
    }

    private void ApplyBodyType()
    {
        if (!_rb) return;
        _rb.bodyType = bounds.kinematicMode ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    public void ApplyPushImpulse(Vector2 velocity)
    {
        _pushVelocity = velocity;
    }

    public void SetCravingNavigator(PhaseStarCravingNavigator navigator)
    {
        _navigator = navigator;
    }

    // Maze-aware navigation (StarNavigationParams on the motif's MazePatternConfig). The
    // profile is the star's personality; these stack on top for the current maze.
    private StarNavigationParams _nav = StarNavigationParams.Default;
    private PhaseStarNavMode _navMode = PhaseStarNavMode.Direct;
    private MazeNavGeometry _geom;

    // This Star's personality (STAR_GAMEPLAY_AUDIT §4). Bends the charging swim (Swim.cs) and may
    // take over the ready motion below. Wanderer leaves both exactly as before.
    private StarPersonalityBehavior _persona;
    private bool _personaReady;
    public StarPersonality Personality => _persona != null ? _persona.Kind : StarPersonality.Wanderer;

    private void SetPersonaPhase(bool ready)
    {
        if (ready == _personaReady) return;
        _personaReady = ready;
        _persona?.OnPhaseChanged(ready);
    }

    private float EffDriftSpeed  => Mathf.Max(0f, _profile.starDriftSpeed)  * _nav.speedMultiplier;
    private float EffHungrySpeed => Mathf.Max(0f, _profile.starHungrySpeed) * _nav.hungrySpeedMultiplier;
    private float EffJitter      => Mathf.Max(0f, _profile.starDriftJitter) * _nav.jitterMultiplier;
    private float EffOrbitBias   => Mathf.Clamp01((_profile != null ? _profile.orbitBias : 0f) + _nav.orbitBiasOffset);

    public void Initialize(
        PhaseStarBehaviorProfile profile,
        PhaseStar star,
        StarNavigationParams nav = null,
        PhaseStarNavMode navMode = PhaseStarNavMode.Direct,
        MazeNavGeometry geom = default)
    {
        _profile = profile;
        _enabled = true;
        _star = star;
        _nav = nav ?? StarNavigationParams.Default;
        _navMode = navMode == PhaseStarNavMode.Auto ? PhaseStarNavMode.Direct : navMode;
        _geom = geom;
        _persona = StarPersonalityBehavior.Create(this, profile);
        _personaReady = false;

        VehiclePositionsProvider ??= DefaultVehiclePositionsProvider;

        ApplyBodyType();
        Enable(true);
    }

    // Reuses _vehiclePositionsScratch instead of allocating a new List every call — this
    // runs every FixedUpdate via ComputeVehicleAvoidance, once per active star (up to 4
    // with all roles active).
    private IReadOnlyList<Vector2> DefaultVehiclePositionsProvider()
    {
        _vehiclePositionsScratch.Clear();
        if (GameRefs.Players == null) return _vehiclePositionsScratch;

        for (int i = 0; i < GameRefs.Players.Count; i++)
        {
            var lp = GameRefs.Players[i];
            if (lp == null) continue;
            var v = lp.plane;
            if (v == null) continue;
            _vehiclePositionsScratch.Add((Vector2)v.transform.position);
        }
        return _vehiclePositionsScratch;
    }

    public void Enable(bool on)
    {
        _enabled = on;
        if (!_rb) return;

        _pushVelocity = Vector2.zero;

        if (!on)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeAll;
            return;
        }

        SoftContainInsideScreen();
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation; // frozen stays pushable — see SetFrozen
    }

    private Vector2 _hopProbePrev;
    private bool _hasHopProbePrev;

    private void ProbeHop()
    {
        Vector2 now = _rb.position;
        if (_hasHopProbePrev && MotionHopProbe.Enabled)
        {
            string flags = $"enabled={_enabled} frozen={_frozen} ghost={GhostWanted} parked={_parked} " +
                           $"entering={_entering} solidEntry={_entranceSolid} nav={_navMode} body={_rb.bodyType} " +
                           $"state={(_star != null ? _star.CurrentStateForDiagnostics : "?")}";
            MotionHopProbe.Check(this, "Star", _hopProbePrev, now, flags);
        }
        _hopProbePrev = now;
        _hasHopProbePrev = true;
    }

    private void FixedUpdate()
    {
        if (!_rb) return;
        ProbeHop();
        SyncGhostCollisions();
        EnsureSwimDrumSubscription();
        if (!_enabled || _profile == null) return;

        if (_parked)
        {
            _rb.linearVelocity = Vector2.zero;
            RelaxSwim(Time.fixedDeltaTime);
            return;
        }

        // Swim (jellyfish stroke) only while a dormant ghost; an entrance is abandoned otherwise —
        // except a sealed-in escape on an armed Star, which swims out the same way (Unwedge.cs).
        if (!GhostWanted)
        {
            if (_escaping && _entering)
            {
                TickSwim(Time.fixedDeltaTime);
                OnVelocityChanged?.Invoke(_rb.linearVelocity);
                return;
            }
            EndEntrance(snapToTarget: true);
            RelaxSwim(Time.fixedDeltaTime);
            // Armed / frozen-solid Stars can be boxed in too (playtest 12-12: an armed Star stuck
            // between a trap and the bottom edge locked its role out for the motif).
            TickSealedEscape(Time.fixedDeltaTime);
            if (_escaping && _entering) return;
        }

        if (_frozen && _ghostRequested)
        {
            SetPersonaPhase(false);
            TickGhostDrift(Time.fixedDeltaTime);
            return;
        }

        if (_frozen)
        {
            // Let collisions shove it, then glide back to rest instead of snapping to zero.
            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, Vector2.zero,
                frozenSettleDeceleration * Time.fixedDeltaTime);
            return;
        }

        float dt = Time.fixedDeltaTime;
        float hunger = (_star != null) ? _star.GetHungerLevel() : 0f;
        float speed = Mathf.Lerp(EffDriftSpeed, EffHungrySpeed, hunger) * _speedMul;

        float jitter = EffJitter * _speedMul;

        SetPersonaPhase(true);
        if (_persona != null && (_star == null || _star.IsCatchableNow)
            && _persona.TryReady(dt, speed, out Vector2 personaVel, out float personaAccel))
        {
            Vector2 v = Vector2.MoveTowards(_rb.linearVelocity, personaVel * _speedMul, personaAccel * dt);
            v = ApplyPushVelocity(v, dt);
            ApplyVelocity(v, dt);
            return;
        }

        // Ready-star wander (the only unfrozen motion: charging stars are frozen into the swim).
        // A "hunt toward dust" branch lived here; it needed tentacles out while unfrozen, which
        // never happens (STAR_GAMEPLAY_AUDIT §2), so it was removed with its knobs.
        Vector2 desiredDirDrift = ResolveDesiredDriftDirection(_rb.position, jitter);
        Vector2 desiredVelDrift = desiredDirDrift * speed;
        Vector2 curVel = _rb.linearVelocity;
        float driftAccel = (curVel.sqrMagnitude > speed * speed * 1.5f)
            ? steering.huntAccel
            : steering.maxAccel;

        Vector2 newVelDrift = Vector2.MoveTowards(curVel, desiredVelDrift, driftAccel * dt);
        newVelDrift = ApplyPushVelocity(newVelDrift, dt);
        ApplyVelocity(newVelDrift, dt);
    }

    private Vector2 ResolveDesiredDriftDirection(Vector2 currentPos, float jitter)
    {
        if (_overrideTarget.HasValue)
        {
            Vector2 toTarget = _overrideTarget.Value - currentPos;
            if (toTarget.sqrMagnitude < 0.5f * 0.5f)
            {
                _overrideTarget = null;
            }
            else
            {
                _driftDir = toTarget.normalized;
                _rechooseTimer = 1f;
            }
        }

        _rechooseTimer -= Time.fixedDeltaTime;
        if (_rechooseTimer <= 0f)
            PickNewDriftDir();

        Vector2 j = Random.insideUnitCircle * jitter;
        Vector2 drift = _driftDir + j;
        if (drift.sqrMagnitude > 0.0001f) drift.Normalize();

        Vector2 avoidDrift = ComputeVehicleAvoidance(currentPos);
        Vector2 avoidTangent = (avoidDrift.sqrMagnitude > 0.0001f)
            ? Vector2.Perpendicular(avoidDrift).normalized * EffOrbitBias
            : Vector2.zero;

        Vector2 navContrib = Vector2.zero;
        if (_navigator != null)
        {
            Vector2 snifferDir = _navigator.GetDominantSnifferDir();
            if (snifferDir.sqrMagnitude > 0.0001f)
                navContrib += snifferDir * navBlend.snifferWeight;
        }

        Vector2 baseDrift = navContrib.sqrMagnitude > 0.0001f
            ? navContrib.normalized
            : drift;
        baseDrift = ShapeForMaze(baseDrift, currentPos);

        Vector2 desiredDirDrift = baseDrift + avoidDrift * avoidance.strength + avoidTangent;

        if (desiredDirDrift.sqrMagnitude < 0.0001f)
            desiredDirDrift = drift;
        else
            desiredDirDrift.Normalize();

        Vector2 edgeRepulsionDrift = ComputeEdgeRepulsion(currentPos);
        desiredDirDrift += edgeRepulsionDrift;
        if (desiredDirDrift.sqrMagnitude > 0.0001f)
            desiredDirDrift.Normalize();

        return desiredDirDrift;
    }

    // Per-maze direction shaping (before vehicle avoidance / edge repulsion).
    //   LaneGlide: snap toward whichever lane axis is closest to the desired heading.
    //   RingOrbit: add a swirl around the ring centre, faded out when the heading is radial
    //              (i.e. the path is threading a gap between rings).
    private Vector2 ShapeForMaze(Vector2 dir, Vector2 pos)
    {
        if (dir.sqrMagnitude < 0.0001f) return dir;

        switch (_navMode)
        {
            case PhaseStarNavMode.LaneGlide when _geom.HasLaneAxis:
            {
                Vector2 axis = _geom.LaneAxis;
                if (_geom.HasSecondLaneAxis &&
                    Mathf.Abs(Vector2.Dot(dir, _geom.LaneAxis2)) > Mathf.Abs(Vector2.Dot(dir, axis)))
                    axis = _geom.LaneAxis2;

                float sign = Vector2.Dot(dir, axis) >= 0f ? 1f : -1f;
                Vector2 shaped = Vector2.Lerp(dir, axis * sign, _nav.laneAlignStrength);
                return shaped.sqrMagnitude > 0.0001f ? shaped.normalized : dir;
            }

            case PhaseStarNavMode.RingOrbit when _geom.HasRingCentre:
            {
                Vector2 radial = pos - _geom.RingCentre;
                if (radial.sqrMagnitude < 0.0001f) return dir;
                radial.Normalize();

                Vector2 tangent = Vector2.Perpendicular(radial);
                float sign = Vector2.Dot(dir, tangent) >= 0f ? 1f : -1f;
                float tangentialness = 1f - Mathf.Abs(Vector2.Dot(dir, radial));
                Vector2 shaped = dir + tangent * sign * _nav.ringTangentialStrength * tangentialness;
                return shaped.sqrMagnitude > 0.0001f ? shaped.normalized : dir;
            }

            default:
                return dir;
        }
    }

    private Vector2 ApplyPushVelocity(Vector2 baseVelocity, float dt)
    {
        if (_pushVelocity.sqrMagnitude <= 0.0001f)
            return baseVelocity;

        Vector2 result = baseVelocity + _pushVelocity;
        _pushVelocity = Vector2.MoveTowards(_pushVelocity, Vector2.zero, pushDecayPerSecond * dt);
        return result;
    }

    private void ApplyVelocity(Vector2 velocity, float dt)
    {
        if (bounds.kinematicMode)
            _rb.MovePosition(_rb.position + velocity * dt);
        else
            _rb.linearVelocity = StripVelocityIntoDust(_rb.position, velocity);

        SoftContainInsideScreen();
        OnVelocityChanged?.Invoke(bounds.kinematicMode ? velocity : _rb.linearVelocity);
    }

    private Vector2 ComputeEdgeRepulsion(Vector2 pos)
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return Vector2.zero;

        // Unzoomed gameplay frame — a presentation zoom must not squeeze stars (GameplayFrame).
        var min = (Vector2)GameplayFrame.ViewportToWorld(Vector2.zero);
        var max = (Vector2)GameplayFrame.ViewportToWorld(Vector2.one);

        float margin = bounds.screenPadding + 1.5f;
        Vector2 push = Vector2.zero;

        float dL = pos.x - min.x;
        if (dL < margin) push.x += Mathf.Pow(1f - Mathf.Clamp01(dL / margin), 2f);

        float dR = max.x - pos.x;
        if (dR < margin) push.x -= Mathf.Pow(1f - Mathf.Clamp01(dR / margin), 2f);

        float dB = pos.y - min.y;
        if (dB < margin) push.y += Mathf.Pow(1f - Mathf.Clamp01(dB / margin), 2f);

        float dT = max.y - pos.y;
        if (dT < margin) push.y -= Mathf.Pow(1f - Mathf.Clamp01(dT / margin), 2f);

        return push * 3.0f;
    }

    private void SoftContainInsideScreen()
    {
        if (_entering) return; // swimming in from off-screen — containment resumes on arrival
        if (_cam == null) _cam = Camera.main;
        if (_cam == null || _rb == null) return;

        Vector2 min = (Vector2)GameplayFrame.ViewportToWorld(Vector2.zero) + Vector2.one * bounds.screenPadding;
        Vector2 max = (Vector2)GameplayFrame.ViewportToWorld(Vector2.one) - Vector2.one * bounds.screenPadding;

        Vector2 pos = _rb.position;

        if (bounds.kinematicMode)
        {
            bool changed = false;

            if (pos.x < min.x) { pos.x = min.x; changed = true; }
            else if (pos.x > max.x) { pos.x = max.x; changed = true; }

            if (pos.y < min.y) { pos.y = min.y; changed = true; }
            else if (pos.y > max.y) { pos.y = max.y; changed = true; }

            if (changed) _rb.position = pos;
            return;
        }

        Vector2 vel = _rb.linearVelocity;
        bool outside = false;
        float overshoot = 0f;
        // Outside the padded frame: never keep heading out, and spring back in with a speed that
        // grows with the overshoot. Glides, never a position write (STAR_NODE_MOTION_AUDIT S9) —
        // the old hard clamp teleported the Star onto the edge (and then one more cell off dust).
        float k = Mathf.Max(1f, softEdgeVelocityDamp) / Mathf.Max(0.01f, hardClampOvershootWorld);

        if (pos.x < min.x)
        {
            outside = true;
            float o = min.x - pos.x; overshoot = Mathf.Max(overshoot, o);
            vel.x = Mathf.Max(vel.x, 0f, Mathf.Min(o * k, kMaxEdgeReturnSpeed));
        }
        else if (pos.x > max.x)
        {
            outside = true;
            float o = pos.x - max.x; overshoot = Mathf.Max(overshoot, o);
            vel.x = Mathf.Min(vel.x, 0f, -Mathf.Min(o * k, kMaxEdgeReturnSpeed));
        }

        if (pos.y < min.y)
        {
            outside = true;
            float o = min.y - pos.y; overshoot = Mathf.Max(overshoot, o);
            vel.y = Mathf.Max(vel.y, 0f, Mathf.Min(o * k, kMaxEdgeReturnSpeed));
        }
        else if (pos.y > max.y)
        {
            outside = true;
            float o = pos.y - max.y; overshoot = Mathf.Max(overshoot, o);
            vel.y = Mathf.Min(vel.y, 0f, -Mathf.Min(o * k, kMaxEdgeReturnSpeed));
        }

        // STAR_NODE_MOTION_AUDIT S3: this used to write _rb.position (and damp velocity) every
        // tick even when nothing was out of bounds — a teleport per tick that reset interpolation
        // and contacts, so a star pressed against a wall jittered and sank into it.
        if (!outside) return;

        // Last resort: the frame itself moved far away (zoom / aspect change) — the Star is well
        // off-screen, so placing it back in is not a visible hop.
        float cell = SwimCellWorld();
        if (overshoot > kEdgeSnapCells * cell)
        {
            Vector2 inside = new Vector2(Mathf.Clamp(pos.x, min.x, max.x), Mathf.Clamp(pos.y, min.y, max.y));
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[MOTION:HOP] Star edge snap overshoot={overshoot:0.00} from={pos} to={inside}", this);
            _rb.position = NearestOpenCellIfDust(inside);
            _rb.linearVelocity = Vector2.zero;
            return;
        }

        _rb.linearVelocity = vel;
    }

    private const float kMaxEdgeReturnSpeed = 4f;
    private const float kEdgeSnapCells = 4f;

    // A hard-clamp target on a dust cell (solid border rows/columns) moves to the nearest open
    // neighbour's centre instead of sitting inside the wall.
    private Vector2 NearestOpenCellIfDust(Vector2 pos)
    {
        var drum = GameRefs.Drums;
        if (drum == null) return pos;
        Vector2Int cell = drum.WorldToGridPosition(pos);
        if (!drum.HasDustAt(cell)) return pos;

        int w = drum.GetSpawnGridWidth(), h = drum.GetSpawnGridHeight();
        float best = float.MaxValue;
        Vector2 bestPos = pos;
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
            if (dx == 0 && dy == 0) continue;
            var n = new Vector2Int(cell.x + dx, cell.y + dy);
            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || drum.HasDustAt(n)) continue;
            Vector2 c = drum.GridToWorldPosition(n);
            float d = (c - pos).sqrMagnitude;
            if (d < best) { best = d; bestPos = c; }
        }
        return bestPos;
    }

    private Vector2 ComputeVehicleAvoidance(Vector2 starPos)
    {
        var provider = VehiclePositionsProvider;
        if (provider == null) return Vector2.zero;

        var vehicles = provider();
        if (vehicles == null || vehicles.Count == 0) return Vector2.zero;

        float R = Mathf.Max(0.01f, avoidance.radius);
        float p = Mathf.Max(0.1f, avoidance.exponent);

        Vector2 sum = Vector2.zero;
        for (int i = 0; i < vehicles.Count; i++)
        {
            Vector2 d = starPos - vehicles[i];
            float r = d.magnitude;
            if (r <= 0.0001f || r >= R) continue;

            Vector2 dir = d / r;
            float t = Mathf.Clamp01(1f - (r / R));
            sum += dir * Mathf.Pow(t, p);
        }

        return sum;
    }

    // ---------------- Dormant ghost drift ----------------

    private bool GhostWanted => _ghostRequested && _frozen && _enabled;

    private void SyncGhostCollisions()
    {
        if (GhostWanted)
        {
            // Re-applied every tick: picks up ships that joined/respawned, and Unity can drop a
            // pair's ignore state when either collider is disabled/re-enabled (the star toggles
            // its colliders on state changes). A handful of pairs — cheap.
            SetVehicleCollisionsIgnored(true);
            return;
        }

        if (!_ghostCollisionsIgnored) return;

        // Leaving ghost mode: don't go solid while a ship is inside the star — keep scattering
        // away until clear, then restore collisions.
        if (AnyVehicleOverlapping(out var v))
        {
            ScatterFrom(v);
            return;
        }
        SetVehicleCollisionsIgnored(false);
    }

    private void TickGhostDrift(float dt)
    {
        // Ships and charging stars soft-bump: a springy push apart instead of a hard contact
        // (a hard collider can pin a ship) or a pass-through (PhaseStarMotion2D.Swim.cs).
        TickSoftBump(dt);

        // Boxed into a tiny pocket (a dust trap): swim out through the dust (Unwedge.cs, S14).
        TickSealedEscape(dt);

        // Jellyfish swim in time with the music (PhaseStarMotion2D.Swim.cs); a scatter glides off
        // under the same drag.
        TickSwim(dt);
        SoftContainInsideScreen();
        OnVelocityChanged?.Invoke(_rb.linearVelocity);
    }

    private void ScatterFrom(Vehicle vehicle)
    {
        if (vehicle == null || vehicle.rb == null) return;
        Vector2 away = _rb.position - vehicle.rb.position;
        away = away.sqrMagnitude > 0.0001f ? away.normalized : Random.insideUnitCircle.normalized;

        Vector2 shipVel = vehicle.rb.linearVelocity;
        Vector2 dir = shipVel.sqrMagnitude > 0.01f
            ? Vector2.Lerp(away, shipVel.normalized, ghost.scatterFollowsShip)
            : away;
        if (dir.sqrMagnitude < 0.0001f) dir = away;
        dir.Normalize();

        // Gentle nudge, applied every tick while overlapping (an acceleration, not a velocity set),
        // so a ship drifting through a star eases it aside instead of flinging it.
        _rb.linearVelocity += dir * (Mathf.Max(0f, ghost.scatterSpeed) * Time.fixedDeltaTime);
        _driftDir = dir; // keep wandering the way it was knocked
        _swimHeading = dir;
        _swimHeadingTimer = Random.Range(1.2f, 2.4f);
        _rechooseTimer = Random.Range(1.2f, 2.4f);
    }

    private void CacheStarColliders()
    {
        if (_starColliders == null || _starColliders.Length == 0)
            _starColliders = GetComponentsInChildren<Collider2D>(true);
    }

    private void CollectVehicleColliders()
    {
        _vehicleColScratch.Clear();
        if (GameRefs.Players == null) return;
        for (int i = 0; i < GameRefs.Players.Count; i++)
        {
            var lp = GameRefs.Players[i];
            var v = lp != null ? lp.plane : null;
            if (v == null) continue;
            v.GetComponentsInChildren(true, _tmpCols);
            _vehicleColScratch.AddRange(_tmpCols);
        }
    }
    private readonly List<Collider2D> _tmpCols = new();

    private void SetVehicleCollisionsIgnored(bool ignore)
    {
        CacheStarColliders();
        if (ignore)
        {
            CollectVehicleColliders();
            for (int i = 0; i < _vehicleColScratch.Count; i++)
            {
                var vc = _vehicleColScratch[i];
                if (!vc) continue;
                for (int s = 0; s < _starColliders.Length; s++)
                    if (_starColliders[s]) Physics2D.IgnoreCollision(_starColliders[s], vc, true);
                if (!_ghostIgnoredVehicleCols.Contains(vc)) _ghostIgnoredVehicleCols.Add(vc);
            }
            _ghostCollisionsIgnored = true;
            return;
        }

        for (int i = 0; i < _ghostIgnoredVehicleCols.Count; i++)
        {
            var vc = _ghostIgnoredVehicleCols[i];
            if (!vc) continue;
            for (int s = 0; s < _starColliders.Length; s++)
                if (_starColliders[s]) Physics2D.IgnoreCollision(_starColliders[s], vc, false);
        }
        _ghostIgnoredVehicleCols.Clear();
        _ghostCollisionsIgnored = false;
    }

    private bool OverlapsStar(Collider2D other)
    {
        CacheStarColliders();
        for (int s = 0; s < _starColliders.Length; s++)
        {
            var sc = _starColliders[s];
            if (!sc || !sc.enabled || sc.isTrigger) continue;
            // Geometric query — works even while the pair's collisions are ignored.
            if (sc.Distance(other).isOverlapped) return true;
        }
        return false;
    }

    private bool AnyVehicleOverlapping(out Vehicle vehicle)
    {
        vehicle = null;
        for (int i = 0; i < _ghostIgnoredVehicleCols.Count; i++)
        {
            var vc = _ghostIgnoredVehicleCols[i];
            if (!vc || !vc.enabled || vc.isTrigger) continue;
            if (!OverlapsStar(vc)) continue;
            vehicle = vc.GetComponentInParent<Vehicle>();
            if (vehicle != null) return true;
        }
        return false;
    }

    private void PickNewDriftDir()
    {
        Vector2 rnd = Random.insideUnitCircle.normalized;
        float bias = EffOrbitBias;
        _driftDir = Vector2.Lerp(rnd, Vector2.Perpendicular(rnd).normalized, bias).normalized;
        _rechooseTimer = Random.Range(1.2f, 2.4f);
    }

}
