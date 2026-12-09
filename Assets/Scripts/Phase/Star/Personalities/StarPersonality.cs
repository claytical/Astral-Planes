using UnityEngine;

/// <summary>
/// How a Star behaves before it is captured, in both of its phases (docs/audits/STAR_GAMEPLAY_AUDIT.md §4).
/// Set on PhaseStarBehaviorProfile.personality; a motif lists weighted profiles (MotifProfile.starPersonalities)
/// and each Star draws one when it spawns.
/// </summary>
public enum StarPersonality
{
    Wanderer   = 0, // today's swim while charging, today's drift when ready
    Curious    = 1, // swims toward ships; hovers by one when ready
    Teaser     = 2, // keeps a distance band from the nearest ship and leads it
    Skittish   = 3, // flees ships in dashes that cost stamina, then rests
    BeatDancer = 4, // sharp stroke every beat; hops one cell per beat when ready
    Nester     = 5, // settles in a reachable pocket near its dust
    Patroller  = 6, // loops a fixed circuit
    Burrower   = 7, // swims and wanders through dust, carving
}

/// <summary>
/// What a personality asks of the charging (ghost) swim this tick. The musical stroke itself
/// (timing, eased thrust, glide, wall probing, entrance, soft bump) stays shared in
/// PhaseStarMotion2D.Swim.cs; the intent only bends it. <see cref="Neutral"/> leaves the swim
/// exactly as it was before personalities existed.
/// </summary>
public struct SwimIntent
{
    /// <summary>Use <see cref="Heading"/> instead of the shared slow wander heading.</summary>
    public bool OverrideHeading;
    public Vector2 Heading;
    /// <summary>Multiplies swim.curiousHeadingBlend (lean toward a curious-range ship).</summary>
    public float CuriousMul;
    /// <summary>Multiplies swim.repelAccel (push away from a close ship).</summary>
    public float RepelMul;
    /// <summary>Multiplies the role's strokeImpulse.</summary>
    public float StrokeMul;
    /// <summary>Multiplies the role's glideDrag.</summary>
    public float DragMul;
    /// <summary>&gt; 0: stroke every N drum steps (offset 0) instead of the role's rhythm.</summary>
    public int StepsPerStroke;
    /// <summary>No thrust this stroke: pulse in place (still contracts on the beat).</summary>
    public bool Hold;
    /// <summary>Burrower: ignore dust when steering and gliding (the dust ahead is carved, see PhaseStarDustAffect).</summary>
    public bool ThroughDust;

    public static SwimIntent Neutral => new SwimIntent
    {
        CuriousMul = 1f, RepelMul = 1f, StrokeMul = 1f, DragMul = 1f,
    };
}

/// <summary>
/// One Star's personality. Created per Star from its behaviour profile; PhaseStarMotion2D calls
/// <see cref="Charging"/> every swim tick and <see cref="TryReady"/> every ready (solid) tick.
/// Every personality must stay catchable.
/// </summary>
public abstract class StarPersonalityBehavior
{
    protected readonly PhaseStarMotion2D Host;
    protected readonly PhaseStarBehaviorProfile Profile;

    protected StarPersonalityBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile)
    {
        Host = host;
        Profile = profile;
    }

    public abstract StarPersonality Kind { get; }

    /// <summary>Charging swim this tick. Default: neutral (the shared swim).</summary>
    public virtual SwimIntent Charging(float dt) => SwimIntent.Neutral;

    /// <summary>
    /// Ready (solid) motion this tick. Return false to use the shared wander. Otherwise
    /// <paramref name="desiredVelocity"/> is steered toward at <paramref name="accel"/> (world u/s²).
    /// <paramref name="wanderSpeed"/> is the profile's drift speed after maze multipliers.
    /// </summary>
    public virtual bool TryReady(float dt, float wanderSpeed, out Vector2 desiredVelocity, out float accel)
    {
        desiredVelocity = Vector2.zero;
        accel = 0f;
        return false;
    }

    /// <summary>Called when the Star changes phase (charging ↔ ready) so a personality can reset state.</summary>
    public virtual void OnPhaseChanged(bool ready) { }

    public static StarPersonalityBehavior Create(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile)
    {
        var kind = profile != null ? profile.personality : StarPersonality.Wanderer;
        switch (kind)
        {
            case StarPersonality.Curious:  return new CuriousBehavior(host, profile);
            case StarPersonality.Teaser:   return new TeaserBehavior(host, profile);
            case StarPersonality.Skittish: return new SkittishBehavior(host, profile);
            case StarPersonality.BeatDancer: return new BeatDancerBehavior(host, profile);
            case StarPersonality.Nester:     return new NesterBehavior(host, profile);
            case StarPersonality.Patroller:  return new PatrollerBehavior(host, profile);
            case StarPersonality.Burrower:   return new BurrowerBehavior(host, profile);
            default:
                return new WandererBehavior(host, profile);
        }
    }
}

/// <summary>Today's Star: the shared jellyfish swim while charging, the shared drift when ready.</summary>
public sealed class WandererBehavior : StarPersonalityBehavior
{
    public WandererBehavior(PhaseStarMotion2D host, PhaseStarBehaviorProfile profile) : base(host, profile) { }
    public override StarPersonality Kind => StarPersonality.Wanderer;
}
