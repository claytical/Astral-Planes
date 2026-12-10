using UnityEngine;

// Star personalities that react to the nearest ship: Curious, Teaser, Skittish
// (docs/audits/STAR_GAMEPLAY_AUDIT.md §4). Charging bends the shared ghost swim through a
// SwimIntent; ready (solid) motion is a desired velocity that PhaseStarMotion2D steers toward.

public sealed class CuriousBehavior : StarPersonalityBehavior
{
    private CuriousParams P => Profile != null ? Profile.curious : s_defaults;
    private static readonly CuriousParams s_defaults = new();

    public CuriousBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile) { }
    public override StarPersonality Kind => StarPersonality.Curious;

    public override SwimIntent Charging(float dt)
    {
        var intent = SwimIntent.Neutral;
        intent.RepelMul = 0f; // never shy
        if (Host.TryNearestShip(out Vector2 ship, out float dist) && dist < P.noticeRadiusCells * Host.PersonaCell)
        {
            intent.OverrideHeading = true;
            intent.Heading = (ship - Host.PersonaPos).normalized;
            intent.CuriousMul = 0f; // already heading to it
            intent.StrokeMul = P.strokeMul;
        }
        return intent;
    }

    public override bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        desiredVelocity = Vector2.zero;
        accel = Host.PersonaMaxAccel * 1.5f;
        float cell = Host.PersonaCell;
        if (!Host.TryNearestShip(out Vector2 ship, out float dist) || dist > P.noticeRadiusCells * cell)
            return false; // nobody around: wander

        float gap = dist - P.standoffCells * cell;
        if (gap <= 0f) return true; // hover by the ship (and get poked)
        Vector2 dir = Host.PersonaOpenHeading(ship - Host.PersonaPos, out _);
        desiredVelocity = dir * Mathf.Min(P.approachSpeed, gap * 2f); // ease in on arrival
        return true;
    }
}

public sealed class TeaserBehavior : StarPersonalityBehavior
{
    private TeaserParams P => Profile != null ? Profile.teaser : s_defaults;
    private static readonly TeaserParams s_defaults = new();

    private readonly PhaseStarGridPathfinder _path = new();
    private int _retreats;
    private bool _retreating;
    private float _retreatT;

    public TeaserBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile) { }
    public override StarPersonality Kind => StarPersonality.Teaser;

    private float Shrink => _retreats * P.shrinkPerRetreatCells;
    private float BandMin => Mathf.Max(0f, P.bandCells.x - Shrink);
    private float BandMax => Mathf.Max(BandMin + 1f, P.bandCells.y - Shrink);
    private bool GaveUp => BandMin < P.giveUpBelowCells;

    public override void OnPhaseChanged(bool ready)
    {
        _retreats = 0;
        _retreating = false;
        _path.Clear();
    }

    public override SwimIntent Charging(float dt)
    {
        var intent = SwimIntent.Neutral;
        if (!Host.TryNearestShip(out Vector2 ship, out float dist)) return intent;
        float dc = dist / Mathf.Max(0.0001f, Host.PersonaCell);
        Vector2 toShip = (ship - Host.PersonaPos).normalized;
        if (dc > P.bandCells.y)
        {
            intent.OverrideHeading = true; intent.Heading = toShip;
            intent.CuriousMul = 0f; intent.RepelMul = 0f;
        }
        else if (dc < P.bandCells.x)
        {
            intent.OverrideHeading = true; intent.Heading = -toShip;
            intent.RepelMul = 1.5f; intent.CuriousMul = 0f;
        }
        return intent;
    }

    public override bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        desiredVelocity = Vector2.zero;
        accel = Host.PersonaMaxAccel * 2f;

        if (_retreating)
        {
            _retreatT += dt;
            Vector2 along = Host.PersonaFollowPath(_path);
            if (along.sqrMagnitude < 0.0001f || _retreatT > 3f) _retreating = false;
            else { desiredVelocity = along * P.retreatSpeed; return true; }
        }

        if (!Host.TryNearestShip(out Vector2 ship, out float dist)) return false;
        float cell = Mathf.Max(0.0001f, Host.PersonaCell);
        float dc = dist / cell;

        if (dc > BandMax)
        {
            desiredVelocity = Host.PersonaOpenHeading(ship - Host.PersonaPos, out _) * P.approachSpeed;
            return true;
        }
        if (dc < BandMin && !GaveUp)
        {
            var drum = GameRefs.Drums;
            if (drum != null && _path.TryPickFarthestFrom(drum, drum.WorldToGridPosition(Host.PersonaPos),
                    drum.WorldToGridPosition(ship), P.retreatHops, 1f, out _, minOpenNeighbours: 2))
            {
                _retreats++;
                _retreating = true;
                _retreatT = 0f;
                if (GameFlowManager.VerboseLogging)
                    Debug.Log($"[STAR:PERSONA] Teaser retreat #{_retreats} (band now {BandMin:0.#}–{BandMax:0.#} cells{(GaveUp ? ", gives up" : "")})");
            }
        }
        return true; // inside the band (or cornered, or given up): hover and let the ship come
    }
}

public sealed class SkittishBehavior : StarPersonalityBehavior
{
    private SkittishParams P => Profile != null ? Profile.skittish : s_defaults;
    private static readonly SkittishParams s_defaults = new();

    private readonly PhaseStarGridPathfinder _path = new();
    private float _stamina;
    private float _regenT;
    private float _restT;
    private bool _dashing;
    private float _dashT;

    public SkittishBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile)
    {
        _stamina = P.stamina;
    }
    public override StarPersonality Kind => StarPersonality.Skittish;

    public override void OnPhaseChanged(bool ready)
    {
        _stamina = P.stamina;
        _regenT = 0f;
        _restT = 0f;
        _dashing = false;
        _path.Clear();
    }

    public override SwimIntent Charging(float dt)
    {
        var intent = SwimIntent.Neutral;
        intent.CuriousMul = 0f; // never leans toward ships
        if (Host.TryNearestShip(out _, out float dist) && dist < P.alertRadiusCells * Host.PersonaCell)
        {
            intent.RepelMul = P.repelMul;
            intent.StrokeMul = P.alertStrokeMul;
        }
        return intent;
    }

    public override bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        desiredVelocity = Vector2.zero;
        accel = Host.PersonaMaxAccel * 3f;

        bool hasShip = Host.TryNearestShip(out Vector2 ship, out float dist);
        bool alerted = hasShip && dist < P.alertRadiusCells * Host.PersonaCell;

        if (!alerted && !_dashing)
        {
            _regenT += dt;
            if (_regenT >= P.staminaRegenSeconds) { _regenT = 0f; _stamina = Mathf.Min(P.stamina, _stamina + 1f); }
        }

        if (_restT > 0f)
        {
            _restT -= dt;
            if (_restT <= 0f) _stamina = Mathf.Max(_stamina, 1f); // one more dash after a rest
            return true; // resting in place: the catch window
        }

        if (_dashing)
        {
            _dashT += dt;
            Vector2 along = Host.PersonaFollowPath(_path);
            if (along.sqrMagnitude < 0.0001f || _dashT > P.dashMaxSeconds)
            {
                _dashing = false;
                if (_stamina < 1f) StartRest();
            }
            else
            {
                desiredVelocity = along * P.dashSpeed;
                return true;
            }
        }

        if (!alerted) return false; // calm: wander

        _regenT = 0f;
        if (_stamina < 1f) { StartRest(); return true; }

        var drum = GameRefs.Drums;
        if (drum != null && _path.TryPickFarthestFrom(drum, drum.WorldToGridPosition(Host.PersonaPos),
                drum.WorldToGridPosition(ship), P.dashHops, 1.5f, out _, minOpenNeighbours: 2))
        {
            _stamina -= 1f;
            _dashing = true;
            _dashT = 0f;
            if (GameFlowManager.VerboseLogging) Debug.Log($"[STAR:PERSONA] Skittish dash (stamina left {_stamina:0})");
        }
        return true; // cornered: freeze
    }

    private void StartRest()
    {
        _restT = P.restSeconds;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[STAR:PERSONA] Skittish tired: resting {P.restSeconds:0.#}s");
    }
}
