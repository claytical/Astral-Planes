using System.Collections.Generic;
using UnityEngine;

// Star personalities that read the beat or the maze: Beat Dancer, Nester, Patroller
// (docs/audits/STAR_GAMEPLAY_AUDIT.md §4).

public sealed class BeatDancerBehavior : StarPersonalityBehavior
{
    private BeatDancerParams P => Profile != null ? Profile.beatDancer : s_defaults;
    private static readonly BeatDancerParams s_defaults = new();

    private static readonly Vector2[] kDirs =
    {
        new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
        new(0.7071f, 0.7071f), new(-0.7071f, 0.7071f), new(0.7071f, -0.7071f), new(-0.7071f, -0.7071f),
    };

    private int _seenSerial = -1;
    private float _hopT;
    private Vector2 _hopDir = Vector2.right;

    public BeatDancerBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile) { }
    public override StarPersonality Kind => StarPersonality.BeatDancer;

    public override void OnPhaseChanged(bool ready)
    {
        _seenSerial = Host.PersonaDrumStepSerial;
        _hopT = 0f;
    }

    public override SwimIntent Charging(float dt)
    {
        var intent = SwimIntent.Neutral;
        intent.StepsPerStroke = Mathf.Max(1, P.chargingStepsPerStroke);
        intent.StrokeMul = P.chargingStrokeMul;
        intent.DragMul = P.chargingDragMul;
        return intent;
    }

    public override bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        accel = 120f; // crisp: hop, then stand still
        int serial = Host.PersonaDrumStepSerial;
        if (serial != _seenSerial)
        {
            _seenSerial = serial;
            if (Host.PersonaLastDrumStep % Mathf.Max(1, P.hopEverySteps) == 0) StartHop();
        }

        if (_hopT > 0f)
        {
            _hopT -= dt;
            float cell = Host.PersonaCell;
            desiredVelocity = _hopDir * (P.hopCells * cell / Mathf.Max(0.05f, P.hopSeconds));
        }
        else desiredVelocity = Vector2.zero;
        return true;
    }

    private void StartHop()
    {
        float cell = Host.PersonaCell;
        float need = P.hopCells * cell * 0.9f;
        Vector2 away = Vector2.zero;
        if (Host.TryNearestShip(out Vector2 ship, out float dist) && dist < 3f * cell && dist > 0.0001f)
            away = (Host.PersonaPos - ship) / dist;

        float best = float.NegativeInfinity;
        Vector2 bestDir = Vector2.zero;
        for (int i = 0; i < kDirs.Length; i++)
        {
            Vector2 d = kDirs[i];
            if (Host.PersonaRoomAhead(d) < need) continue;
            float score = Random.value
                          + 0.35f * Vector2.Dot(d, _hopDir)          // keeps a little momentum
                          + P.awayFromShipBias * Vector2.Dot(d, away)
                          + 0.5f * Vector2.Dot(d, Host.PersonaEdgeRepulsion());
            if (score > best) { best = score; bestDir = d; }
        }
        if (bestDir == Vector2.zero) return; // boxed in: dance in place
        _hopDir = bestDir;
        _hopT = P.hopSeconds;
    }
}

public sealed class NesterBehavior : StarPersonalityBehavior
{
    private NesterParams P => Profile != null ? Profile.nester : s_defaults;
    private static readonly NesterParams s_defaults = new();

    private readonly PhaseStarGridPathfinder _path = new();
    private readonly List<Vector2Int> _cells = new(512);
    private readonly Dictionary<Vector2Int, int> _hops = new(512);
    private readonly List<Vector2Int> _shipCells = new(2048);
    private readonly HashSet<Vector2Int> _shipReach = new();
    private bool _hasNest;
    private Vector2Int _nest;
    private float _recheckT;

    public NesterBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile) { }
    public override StarPersonality Kind => StarPersonality.Nester;

    public override void OnPhaseChanged(bool ready) => _recheckT = 0f; // re-check the nest at once

    public override SwimIntent Charging(float dt)
    {
        var intent = SwimIntent.Neutral;
        Tick(dt);
        if (!_hasNest) return intent;
        if (AtNest())
        {
            intent.Hold = true;       // settled: pulse in place while the vines work
            intent.CuriousMul = 0.5f;
            return intent;
        }
        intent.OverrideHeading = true;
        intent.Heading = HeadingToNest();
        return intent;
    }

    public override bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        desiredVelocity = Vector2.zero;
        accel = Host.PersonaMaxAccel * 2f;
        Tick(dt);
        if (!_hasNest) return false; // nowhere to nest: wander
        if (!AtNest()) desiredVelocity = HeadingToNest() * P.nestSpeed;
        return true;
    }

    private bool AtNest()
    {
        var drum = GameRefs.Drums;
        return drum != null && (drum.GridToWorldPosition(_nest) - Host.PersonaPos).magnitude <= P.arriveCells * Host.PersonaCell;
    }

    private Vector2 HeadingToNest()
    {
        Vector2 along = Host.PersonaFollowPath(_path);
        if (along.sqrMagnitude > 0.0001f) return along;
        var drum = GameRefs.Drums;
        Vector2 to = drum != null ? drum.GridToWorldPosition(_nest) - Host.PersonaPos : Vector2.zero;
        return to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.zero;
    }

    private void Tick(float dt)
    {
        _recheckT -= dt;
        var drum = GameRefs.Drums;
        if (drum == null) return;
        bool sealedOff = _hasNest && drum.HasDustAt(_nest);
        if (_recheckT > 0f && !sealedOff) return;
        _recheckT = P.recheckSeconds;
        PickNest(drum);
    }

    private void PickNest(DrumTrack drum)
    {
        var gen = GameRefs.Dust;
        Vector2Int from = drum.WorldToGridPosition(Host.PersonaPos);
        _path.CollectReachable(drum, from, 1200, _cells, _hops);

        _shipReach.Clear();
        if (Host.TryNearestShip(out Vector2 ship, out _))
        {
            _path.CollectReachable(drum, drum.WorldToGridPosition(ship), 4000, _shipCells, null);
            for (int i = 0; i < _shipCells.Count; i++) _shipReach.Add(_shipCells[i]);
        }

        MusicalRole role = Host.PersonaStar != null ? Host.PersonaStar.AttunedRole : MusicalRole.None;
        float best = float.NegativeInfinity;
        Vector2Int bestCell = default;
        bool found = false;
        for (int i = 0; i < _cells.Count; i++)
        {
            var c = _cells[i];
            int hops = _hops[c];
            if (hops > P.searchHops) continue;
            if (_shipReach.Count > 0 && !_shipReach.Contains(c)) continue; // a ship must be able to get here

            int enclosure = 0;
            bool ownRole = false;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var n = new Vector2Int(c.x + dx, c.y + dy);
                if (!drum.HasDustAt(n)) continue;
                enclosure++;
                if (gen != null && role != MusicalRole.None && gen.GetCellTerritoryRole(n) == role) ownRole = true;
            }
            if (enclosure < P.minEnclosure) continue;
            float score = enclosure + (ownRole ? P.ownRoleBonus : 0f) - 0.08f * hops;
            if (score > best) { best = score; bestCell = c; found = true; }
        }

        if (!found) { _hasNest = false; _path.Clear(); return; }
        if (_hasNest && bestCell == _nest && !drum.HasDustAt(_nest)) return; // keep the current path
        _hasNest = true;
        _nest = bestCell;
        _path.TryPathTo(drum, from, _nest);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[STAR:PERSONA] Nester nest → {_nest} (score {best:0.0})");
    }
}

public sealed class PatrollerBehavior : StarPersonalityBehavior
{
    private PatrollerParams P => Profile != null ? Profile.patroller : s_defaults;
    private static readonly PatrollerParams s_defaults = new();

    private readonly PhaseStarGridPathfinder _path = new();
    private readonly List<Vector2Int> _cells = new(1024);
    private readonly Dictionary<Vector2Int, int> _hops = new(1024);
    private readonly List<Vector2Int> _corners = new(6);
    private int _next;
    private float _rebuildT;
    private bool _ringMode;
    private float _ringRadius;
    private float _ringSign = 1f;

    public PatrollerBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile) { }
    public override StarPersonality Kind => StarPersonality.Patroller;

    public override void OnPhaseChanged(bool ready) => _rebuildT = 0f;

    public override SwimIntent Charging(float dt)
    {
        var intent = SwimIntent.Neutral;
        Vector2 dir = Route(dt);
        if (dir.sqrMagnitude < 0.0001f) return intent;
        intent.OverrideHeading = true;
        intent.Heading = dir;
        intent.CuriousMul = 0.3f; // stays on its route
        intent.RepelMul = 0.6f;
        return intent;
    }

    public override bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        accel = Host.PersonaMaxAccel * 2f;
        Vector2 dir = Route(dt);
        desiredVelocity = dir * P.patrolSpeed;
        return dir.sqrMagnitude > 0.0001f; // no loop possible: wander
    }

    private Vector2 Route(float dt)
    {
        var drum = GameRefs.Drums;
        if (drum == null) return Vector2.zero;
        _rebuildT -= dt;
        if (_rebuildT <= 0f) { _rebuildT = P.rebuildSeconds; Build(drum); }

        if (_ringMode)
        {
            Vector2 radial = Host.PersonaPos - Host.PersonaGeom.RingCentre;
            float r = radial.magnitude;
            if (r < 0.0001f) return Vector2.zero;
            radial /= r;
            Vector2 tangent = Vector2.Perpendicular(radial) * _ringSign;
            Vector2 want = (tangent + radial * Mathf.Clamp((_ringRadius - r) / Host.PersonaCell, -1f, 1f) * 0.5f).normalized;
            Vector2 open = Host.PersonaOpenHeading(want, out float room);
            if (room < Host.PersonaCell * 0.5f) _ringSign = -_ringSign; // blocked: turn around
            return open;
        }

        if (_corners.Count < 2) return Vector2.zero;
        Vector2 along = Host.PersonaFollowPath(_path);
        if (along.sqrMagnitude > 0.0001f) return along;

        // Reached (or lost) this leg: path to the next corner, skipping unreachable ones.
        Vector2Int from = drum.WorldToGridPosition(Host.PersonaPos);
        for (int tries = 0; tries < _corners.Count; tries++)
        {
            _next = (_next + 1) % _corners.Count;
            if (_path.TryPathTo(drum, from, _corners[_next]))
            {
                along = Host.PersonaFollowPath(_path);
                if (along.sqrMagnitude > 0.0001f) return along;
            }
        }
        return Vector2.zero;
    }

    private void Build(DrumTrack drum)
    {
        _ringMode = P.orbitRings && Host.PersonaGeom.HasRingCentre;
        if (_ringMode)
        {
            _ringRadius = (Host.PersonaPos - Host.PersonaGeom.RingCentre).magnitude;
            return;
        }

        Vector2Int from = drum.WorldToGridPosition(Host.PersonaPos);
        _path.CollectReachable(drum, from, 2000, _cells, _hops);
        _corners.Clear();
        if (_cells.Count < 4) return;

        // Farthest-point sampling: first the farthest cell by path, then whichever cell is
        // farthest from every corner chosen so far.
        Vector2Int first = from; int far = -1;
        foreach (var c in _cells) if (_hops[c] > far) { far = _hops[c]; first = c; }
        _corners.Add(first);
        while (_corners.Count < P.corners)
        {
            float bestMin = -1f; Vector2Int best = default;
            foreach (var c in _cells)
            {
                float m = float.MaxValue;
                foreach (var k in _corners) m = Mathf.Min(m, (c - k).magnitude);
                if (m > bestMin) { bestMin = m; best = c; }
            }
            if (bestMin < P.minCornerSpacingCells) break;
            _corners.Add(best);
        }
        if (_corners.Count < 2) { _corners.Clear(); return; }

        // Visit corners in angular order around their centroid so the route is a loop.
        Vector2 centroid = Vector2.zero;
        foreach (var k in _corners) centroid += (Vector2)k;
        centroid /= _corners.Count;
        _corners.Sort((a, b) => Mathf.Atan2(a.y - centroid.y, a.x - centroid.x)
            .CompareTo(Mathf.Atan2(b.y - centroid.y, b.x - centroid.x)));

        // Start with the nearest corner.
        int nearest = 0; float nd = float.MaxValue;
        for (int i = 0; i < _corners.Count; i++)
        {
            float d = (_corners[i] - from).sqrMagnitude;
            if (d < nd) { nd = d; nearest = i; }
        }
        _next = nearest - 1; // Route advances to it
        _path.Clear();
        if (GameFlowManager.VerboseLogging) Debug.Log($"[STAR:PERSONA] Patroller loop: {string.Join(" → ", _corners)}");
    }
}

public sealed class BurrowerBehavior : StarPersonalityBehavior
{
    private BurrowerParams P => Profile != null ? Profile.burrower : s_defaults;
    private static readonly BurrowerParams s_defaults = new();

    private Vector2 _heading = Vector2.right;
    private float _headingT;

    public BurrowerBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile)
    {
        _heading = Random.insideUnitCircle.normalized;
        if (_heading.sqrMagnitude < 0.0001f) _heading = Vector2.right;
    }
    public override StarPersonality Kind => StarPersonality.Burrower;

    // Straight runs through dust, turning every few seconds and away from the play-area edges.
    private Vector2 Heading(float dt)
    {
        _headingT -= dt;
        if (_headingT <= 0f)
        {
            _headingT = Random.Range(P.headingSeconds.x, Mathf.Max(P.headingSeconds.x, P.headingSeconds.y));
            Vector2 rnd = Random.insideUnitCircle.normalized;
            _heading = Vector2.Lerp(_heading, rnd, 0.7f).normalized;
        }
        Vector2 h = _heading + Host.PersonaEdgeRepulsion();
        if (h.sqrMagnitude > 0.0001f) { h.Normalize(); _heading = h; }
        return _heading;
    }

    public override SwimIntent Charging(float dt)
    {
        var intent = SwimIntent.Neutral;
        intent.OverrideHeading = true;
        intent.Heading = Heading(dt);
        intent.ThroughDust = true;
        intent.StrokeMul = P.chargingStrokeMul;
        return intent;
    }

    public override bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        accel = Host.PersonaMaxAccel;
        desiredVelocity = Heading(dt) * P.readySpeed;
        return true;
    }
}
