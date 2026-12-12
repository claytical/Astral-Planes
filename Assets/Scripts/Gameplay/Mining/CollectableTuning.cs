using System;
using UnityEngine;

/// <summary>
/// Shared collectable rules: motion, deposit timing, the idle/play pulses (they scale the root
/// transform, so the pickup collider breathes with them), dust collision, bomb damage/knockback and
/// landing placement. How notes look (ink contrast, trap shell, absorb VFX, carried-trail glow, arrival
/// desaturation, bomb telegraph) lives on CollectableLookConfig.
/// </summary>
[CreateAssetMenu(fileName = "CollectableTuning", menuName = "Astral Planes/Collectables/Collectable Tuning")]
public class CollectableTuning : ScriptableObject
{
    [Header("Base Motion")]
    public BaseMotionParams baseMotion = new();

    [Header("Deposit Timing")]
    public DepositTimingParams depositTiming = new();

    [Header("Idle Pulse (scales the root transform: the pickup collider breathes with it)")]
    public IdlePulseParams idlePulse = new();

    [Header("Note Play Pulse")]
    public NotePlayPulseParams notePlayPulse = new();

    [Header("Note Trail (Manual Release + Drift)")]
    public NoteTrailParams noteTrail = new();

    [Header("Dust Collision")]
    public DustCollisionParams dustCollision = new();

    [Header("Discard → Time Bomb")]
    public BombParams bomb = new();

    [Header("Spawn Arrival Flight")]
    public ArrivalFlightParams arrivalFlight = new();

    public void Validate()
    {
        arrivalFlight ??= new ArrivalFlightParams();
        depositTiming ??= new DepositTimingParams();
        idlePulse ??= new IdlePulseParams();
        notePlayPulse ??= new NotePlayPulseParams();
        noteTrail ??= new NoteTrailParams();
        dustCollision ??= new DustCollisionParams();
        baseMotion ??= new BaseMotionParams();
        bomb ??= new BombParams();

        depositTiming.Validate();
        dustCollision.Validate();
        bomb.Validate();
        notePlayPulse.Validate();
    }

    private void OnValidate() => Validate();
}

/// <summary>
/// "Not catchable yet" tell: a note in its protected spawn-arrival flight is drawn
/// desaturated, then blooms back to its role colour when it lands and becomes catchable.
/// </summary>
[Serializable]
public sealed class ArrivalFlightParams
{

    [Tooltip("Keep note landing cells off the porous border wall (left/right columns, top row). Without it, every step-0 note lands in the left wall and each riff's highest pitch in the top wall, trapping 15–50% of notes by accident (docs/audits/TRAPPED_NOTES_AUDIT.md). Trapping on purpose is MotifProfile.trappedNoteShare01.")]
    public bool landingAvoidsBorder = true;

    [Tooltip("A sealed trap note opens once a boosting ship has spent this many seconds (in total) with its hull within one cell of the note's cell, even if the cell somehow never carved. Guarantees boosting in always digs a trapped note out; each forced open logs [TRAP:SEAL] forced with the cell's state so the real cause shows up. 0 = off.")]
    [Min(0f)] public float sealForceOpenBoostSeconds = 0.75f;
}

[Serializable]
public sealed class BaseMotionParams
{
    [Tooltip("World units/sec of linear drift at referenceBpm and multiplier 1.0 (before tempo, role and MIDI-velocity scaling).")]
    public float baseLinearSpeed = 2.4f;

    [Header("Tempo Scaling")]
    [Tooltip("Motif BPM at which the tempo speed scale is 1. Faster motifs move collectables faster, slower motifs slower. 120 sits mid-range of current motifs (75–189 bpm).")]
    [Min(1f)] public float referenceBpm = 120f;

    [Tooltip("Shape of the tempo scale: (bpm / referenceBpm) ^ exponent. 1 = linear, 0.5 = gentler, 0 = BPM has no effect. Note-duration pulses (bass slam, harmony surge, lead pulse) already follow tempo and are not scaled again.")]
    [Range(0f, 2f)] public float tempoSpeedExponent = 1f;

    [Tooltip("Lower clamp on the tempo speed scale.")]
    [Min(0f)] public float minTempoSpeedMul = 0.5f;

    [Tooltip("Upper clamp on the tempo speed scale.")]
    [Min(0f)] public float maxTempoSpeedMul = 1.75f;

    /// <summary>Tempo multiplier on collectable base speed for a motif running at <paramref name="bpm"/>.</summary>
    public float TempoSpeedMul(float bpm)
    {
        if (bpm <= 1f || referenceBpm <= 1f) return 1f;
        float mul = UnityEngine.Mathf.Pow(bpm / referenceBpm, tempoSpeedExponent);
        return UnityEngine.Mathf.Clamp(mul, minTempoSpeedMul, UnityEngine.Mathf.Max(minTempoSpeedMul, maxTempoSpeedMul));
    }

    [Tooltip("Rigidbody2D linear damping applied to every Collectable once in-grid movement begins — ambient drag that helps velocity bleed off naturally (dust-trapped braking, post-bounce settling) instead of snapping to zero.")]
    [Range(0f, 2f)] public float linearDamping = 0.2f;

    [Tooltip("Headroom multiplier over the current steering accel / desired speed when clamping the force-based steering AddForce magnitude. Prevents a large single-frame velocity delta (e.g. right after a dust-bounce impulse) from injecting an oversized corrective force.")]
    [Range(1f, 5f)] public float forceAccelHeadroomMul = 2.5f;

    [Tooltip("Fraction of the current steering accel used as extra braking force whenever the Collectable is moving faster than its desired speed, or while fully trapped in dust (braking to rest).")]
    [Range(0f, 1f)] public float forceBrakingFraction = 0.25f;
}

[Serializable]
public sealed class DepositTimingParams
{
    [Tooltip("How long the tether travel should take under normal circumstances (seconds).")]
    public float depositTravelSeconds = 1.6f;

    [Tooltip("Hard minimum travel time, unless the deposit moment is sooner than this.")]
    public float minDepositTravelSeconds = 1.0f;

    [Tooltip("Hard maximum travel time (prevents overly slow zips).")]
    public float maxDepositTravelSeconds = 2.2f;

    [Tooltip("Minimum lead time so travel doesn't start 'late' due to frame jitter.")]
    public float carryMinLeadSeconds = 0.02f;

    public void Validate()
    {
        minDepositTravelSeconds = Mathf.Max(0.01f, minDepositTravelSeconds);
        maxDepositTravelSeconds = Mathf.Max(minDepositTravelSeconds, maxDepositTravelSeconds);
        depositTravelSeconds = Mathf.Clamp(depositTravelSeconds, minDepositTravelSeconds, maxDepositTravelSeconds);
        carryMinLeadSeconds = Mathf.Max(0f, carryMinLeadSeconds);
    }
}

[Serializable]
public sealed class IdlePulseParams
{
    [Tooltip("Idle breathing rate. (Also drives the look.)")]
    public float pulseSpeed = 1.6f;
    [Tooltip("Idle breathing peak scale; the pickup collider grows with it. (Also drives the look.)")]
    public float pulseScale = 1.1f;
}

[Serializable]
public sealed class NotePlayPulseParams
{
    [Tooltip("Peak scale multiplier the collectable swells to at the midpoint of the note's duration while it plays, before shrinking back to its resting size. The pickup collider grows proportionally since it shares the same transform. (Also drives the look.)")]
    public float peakScaleMultiplier = 1.6f;

    public void Validate() => peakScaleMultiplier = Mathf.Max(1f, peakScaleMultiplier);
}

[Serializable]
public sealed class NoteTrailParams
{

    [Tooltip("Impulse a collectable gets when it bounces off a ship whose manual-release queue is full (the pickup is refused instead of dropping the oldest carried note into a time bomb).")]
    public float queueFullBounceImpulse = 2.5f;
}

[Serializable]
public sealed class DustCollisionParams
{
    public float dustCollisionEnterImpulse = 0.85f;
    public float dustCollisionStayForce = 2.25f;

    [Tooltip("Fade time for dust cells carved along the arrival flight path.")]
    public float arrivalCarveFadeSeconds = 0.15f;

    [Tooltip("Seconds between checks for whether any ship can still reach this note. Notes never clear dust while moving; only a note walled off by Cosmic Blocks or uncarveable dust breaks itself out (CosmicDustGenerator.OpenNoteEscape).")]
    [Min(0.1f)] public float escapeCheckSeconds = 0.5f;

    public void Validate()
    {
        escapeCheckSeconds = Mathf.Max(0.1f, escapeCheckSeconds);
        dustCollisionEnterImpulse = Mathf.Max(0f, dustCollisionEnterImpulse);
        dustCollisionStayForce = Mathf.Max(0f, dustCollisionStayForce);
        arrivalCarveFadeSeconds = Mathf.Max(0f, arrivalCarveFadeSeconds);
    }
}

[Serializable]
public sealed class BombParams
{
    [Tooltip("World-unit radius scanned for vehicles at detonation. The telegraph ring and detonation flash are sized to it. (Also drives the look.)")]
    public float blastRadius = 5f;

    [Tooltip("Base drain, as a multiplier of the note's own processed energy value (Collectable.amount).")]
    public float drainMultiplier = 2f;

    [Tooltip("Fraction of full drain dealt at the edge of the blast radius (1 = no falloff, full damage everywhere in range).")]
    [Range(0f, 1f)] public float edgeDamageFraction = 0.25f;

    [Tooltip("Minimum seconds between discard and detonation, regardless of how close the encoded step already was.")]
    public float minFuseSeconds = 0.75f;

    [Tooltip("Seconds after arming during which a vehicle bump is ignored instead of triggering early detonation. While carried, the note's Rigidbody2D is not simulated, so it can end up positioned overlapping the discarding vehicle with no collision detected; ArmAsTimeBomb re-enables simulation immediately, and without this grace window that overlap reads as a brand-new bump the instant the bomb is armed. Physics still naturally separates the (Kinematic bomb, Dynamic vehicle) pair during this window.")]
    public float earlyDetonationGraceSeconds = 0.25f;

    [Tooltip("Impulse magnitude (Rigidbody2D.AddForce, ForceMode2D.Impulse) applied to each vehicle in the blast radius at detonation, directed away from the blast center. Mass-respecting.")]
    public float knockbackImpulse = 6f;

    [Tooltip("Fraction of full knockback dealt at the edge of the blast radius (same linear falloff shape as edgeDamageFraction).")]
    [Range(0f, 1f)] public float knockbackEdgeFraction = 0.2f;

    public void Validate()
    {
        blastRadius = Mathf.Max(0f, blastRadius);
        drainMultiplier = Mathf.Max(0f, drainMultiplier);
        minFuseSeconds = Mathf.Max(0.05f, minFuseSeconds);
        earlyDetonationGraceSeconds = Mathf.Max(0f, earlyDetonationGraceSeconds);
        knockbackImpulse = Mathf.Max(0f, knockbackImpulse);
        knockbackEdgeFraction = Mathf.Clamp01(knockbackEdgeFraction);
    }
}
