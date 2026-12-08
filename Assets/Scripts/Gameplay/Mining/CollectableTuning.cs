using System;
using UnityEngine;

[CreateAssetMenu(fileName = "CollectableTuning", menuName = "Astral Planes/Collectables/Collectable Tuning")]
public class CollectableTuning : ScriptableObject
{
    [Header("Base Motion")]
    public BaseMotionParams baseMotion = new();

    [Header("Deposit Timing")]
    public DepositTimingParams depositTiming = new();

    [Header("Absorb Shield Effect")]
    public AbsorbVfxParams absorbVfx = new();

    [Header("Idle Pulse")]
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

    [Header("Trap Shell (sealed trap notes)")]
    public TrapShellParams trapShell = new();

    [Header("Note Contrast (ink rims + two-tone motes)")]
    public NoteContrastParams noteContrast = new();

    public void Validate()
    {
        arrivalFlight ??= new ArrivalFlightParams();
        trapShell ??= new TrapShellParams();
        noteContrast ??= new NoteContrastParams();
        depositTiming ??= new DepositTimingParams();
        absorbVfx ??= new AbsorbVfxParams();
        idlePulse ??= new IdlePulseParams();
        notePlayPulse ??= new NotePlayPulseParams();
        noteTrail ??= new NoteTrailParams();
        dustCollision ??= new DustCollisionParams();
        baseMotion ??= new BaseMotionParams();
        bomb ??= new BombParams();

        depositTiming.Validate();
        absorbVfx.Validate();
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
    [Tooltip("Colour saturation while the note is in its uncatchable spawn flight. 0 = grey, 1 = full role colour.")]
    [Range(0f, 1f)] public float flightSaturation01 = 0.15f;

    [Tooltip("Seconds for the colour to bloom back to full saturation after the note lands.")]
    [Min(0f)] public float landColorBloomSeconds = 0.3f;

    [Tooltip("Keep note landing cells off the porous border wall (left/right columns, top row). Without it, every step-0 note lands in the left wall and each riff's highest pitch in the top wall, trapping 15–50% of notes by accident (docs/audits/TRAPPED_NOTES_AUDIT.md). Trapping on purpose is MotifProfile.trappedNoteShare01.")]
    public bool landingAvoidsBorder = true;
}

/// <summary>
/// Keeps a note readable against dust of its own role colour (sealed trap cells are full role colour).
/// Each fountain/core mote is drawn with a dark ink rim (procedural texture; the role tint only colours
/// the centre), and a share of motes are a lighter contrast tone so the note shimmers two-tone.
/// Read when a note's particles are tinted (spawn / landing bloom), so edits apply to new notes.
/// </summary>
[Serializable]
public sealed class NoteContrastParams
{
    [Tooltip("Width of each mote's dark rim, as a fraction of its radius. 0 = no rim (plain soft dot).")]
    [Range(0f, 0.8f)] public float inkRimWidth01 = 0.4f;

    [Tooltip("Brightness of the rim. 0 = black, 1 = same as the centre (rim invisible).")]
    [Range(0f, 1f)] public float inkValue = 0.05f;

    [Tooltip("Share of motes drawn in the contrast tone instead of the role colour.")]
    [Range(0f, 1f)] public float contrastShare01 = 0.3f;

    [Tooltip("How far the contrast tone moves from the role colour toward white.")]
    [Range(0f, 1f)] public float contrastLighten01 = 0.6f;

    [Tooltip("Hue rotation for the contrast tone, in degrees. Keep near 0: the complement of one role's colour " +
             "tends to be another role's colour (Lead pink ↔ Harmony green, Rhythm orange ↔ Bass blue).")]
    [Range(-180f, 180f)] public float contrastHueShiftDegrees = 0f;

    [Tooltip("Fountain mote size multiplier. Ink-rimmed motes are solid almost to their edge (the old default texture was a soft glow), so they read larger than the same size used to.")]
    [Range(0.2f, 2f)] public float moteSizeMul = 0.65f;

    [Tooltip("Core mote size multiplier, on top of the prefab's authored core size.")]
    [Range(0.2f, 2f)] public float coreSizeMul = 0.65f;

    [Tooltip("Peak opacity of the fountain/trail motes (rim included), so the trail sits quietly behind the note body. 1 = the old near-opaque trail.")]
    [Range(0f, 1f)] public float trailAlpha = 0.4f;

    [Tooltip("Particle count multiplier for the fountain (rate and short-note burst) and the core's emission rate. Solid motes read as more numerous than soft ones.")]
    [Range(0.1f, 2f)] public float moteCountMul = 0.5f;

    [Header("Body (the note itself)")]
    [Tooltip("Draw the note as one solid circle (role-colour fill, ink outline) instead of the soft glow sprite. The fountain particles stay as its trail.")]
    public bool solidBody = true;

    [Tooltip("Body circle diameter in world units before the prefab's sprite scale (0.25) and the role's collectableVisualScaleMul. 1.2 ≈ 0.3 units on screen.")]
    [Range(0.2f, 3f)] public float bodyDiameter = 1.2f;

    [Tooltip("Body outline width as a fraction of the circle's radius.")]
    [Range(0f, 0.5f)] public float bodyRimWidth01 = 0.16f;

    [Tooltip("Opacity of the body's role-colour fill. The ink outline stays fully opaque.")]
    [Range(0f, 1f)] public float bodyFillAlpha = 0.5f;

    [Tooltip("Whole-body opacity at rest (fill and outline). The idle pulse breathes scale only; alpha still drops for the unreachable-ghost and carry tells.")]
    [Range(0f, 1f)] public float bodyAlpha = 1f;

    [Tooltip("Keep the core particle blobs. Off: they read as extra copies of the note when it pulses.")]
    public bool showCoreMotes = false;

    [Tooltip("Keep the soft white haze particles around the note (Particle System Outline).")]
    public bool showHaze = false;
}

/// <summary>
/// While a trap note is sealed inside a dust cell, that cell reads as a hardened crust around it
/// (CosmicDust.TrapShell.cs) instead of leftover filler. Always darkened: brightness means "ripe".
/// </summary>
[Serializable]
public sealed class TrapShellParams
{
    [Tooltip("Show the crust on the dust cell a trap note is sealed in.")]
    public bool enabled = true;

    [Tooltip("How packed the cell's core grain looks while sealed. 0 = the cell's own hardness, 1 = fully packed.")]
    [Range(0f, 1f)] public float emphasis01 = 0.8f;

    [Tooltip("How far the sealed cell's colour moves to its bright role colour (the note's if the cell has none). 0 = its usual colour.")]
    [Range(0f, 1f)] public float crustTint01 = 1f;

    [Tooltip("Bubble: the 8 dust cells around a sealed note draw their particles pushed away from it by this fraction of a cell, " +
             "so the note reads as sitting in its own cell instead of the neighbour its glow overlaps. Visual only (colliders stay). 0 = off.")]
    [Range(0f, 0.6f)] public float bubblePushCells = 0.3f;

    [Tooltip("Seconds for the bubble to open when the note seals (and close when it's released).")]
    [Min(0f)] public float bubbleEaseSeconds = 0.35f;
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
public sealed class AbsorbVfxParams
{
    [Tooltip("Duration of the scale-up/move-toward-vehicle phase (seconds).")]
    public float absorbGrowSeconds = 0.05f;

    [Tooltip("Pause at peak scale before shrinking back down (seconds).")]
    public float absorbHoldSeconds = 0.5f;

    [Tooltip("Duration of the scale-down/move-to-destination phase (seconds).")]
    public float absorbShrinkSeconds = 0.16f;

    [Tooltip("Extra multiplier applied on top of the vehicle-matched peak scale (1 = exact match).")]
    public float absorbScalePeakMultiplier = 1.1f;

    [Tooltip("Color the collectable snaps to at the peak-hold instant — the 'locked in' flash. Settles toward a tinted armed color (see capturedTintAmount) over lockFlashSeconds, not fully back to the role color, so 'captured' reads as visibly distinct from 'wild' for the rest of the carry.")]
    public Color lockFlashColor = Color.white;

    [Tooltip("Seconds over which the lock-flash color settles into the armed carry tint, at the start of the peak hold.")]
    public float lockFlashSeconds = 0.12f;

    [Tooltip("How far the carried note's persistent color sits between the role color (0) and lockFlashColor (1) once armed. This is the 'captured/armed' state's lingering signature, distinguishing it from the pre-pickup role color — the note is destroyed at commit, so nothing reverts it.")]
    [Range(0f, 1f)] public float capturedTintAmount = 0.35f;

    public void Validate()
    {
        absorbGrowSeconds = Mathf.Max(0.001f, absorbGrowSeconds);
        absorbHoldSeconds = Mathf.Max(0f, absorbHoldSeconds);
        absorbShrinkSeconds = Mathf.Max(0.001f, absorbShrinkSeconds);
        lockFlashSeconds = Mathf.Clamp(lockFlashSeconds, 0f, absorbHoldSeconds);
    }
}

[Serializable]
public sealed class IdlePulseParams
{
    public float pulseSpeed = 1.6f;
    public float minAlpha = 0.25f;
    public float maxAlpha = 0.65f;
    public float pulseScale = 1.1f;
}

[Serializable]
public sealed class NotePlayPulseParams
{
    [Tooltip("Peak scale multiplier the collectable swells to at the midpoint of the note's duration while it plays, before shrinking back to its resting size. The pickup collider grows proportionally since it shares the same transform.")]
    public float peakScaleMultiplier = 1.6f;

    public void Validate() => peakScaleMultiplier = Mathf.Max(1f, peakScaleMultiplier);
}

[Serializable]
public sealed class NoteTrailParams
{
    [Tooltip("How quickly the note lerps toward its trail slot position (world space).")]
    public float trailFollowLerp = 16f;

    [Tooltip("Scale pulse min when idle in trail.")]
    public float trailIdleScaleMin = 0.85f;

    [Tooltip("Scale pulse max at full release-ready glow.")]
    public float trailReadyScaleMax = 1.25f;

    [Tooltip("Glow pulse speed (radians/sec) when release window is near.")]
    public float trailReadyPulseSpeed = 6f;

    [Tooltip("Max world-space radius of idle drift orbit around the slot position.")]
    public float trailDriftRadius = 0.1f;

    [Tooltip("Speed of the drift orbit (radians/sec). Each collectable gets a random phase.")]
    public float trailDriftSpeed = 1.1f;

    [Tooltip("Drift radius shrinks to this fraction as release pulse approaches 1 (energy focuses).")]
    public float trailDriftFocusMul = 0.15f;

    [Range(0f, 1f), Tooltip("Carried-note opacity while idle in the trail (release window far away).")]
    public float trailIdleAlpha = 0.45f;

    [Range(0f, 1f), Tooltip("Carried-note opacity at full release-ready glow.")]
    public float trailReadyAlpha = 0.95f;

    [Range(0.01f, 1f), Tooltip("Per-frame smoothing toward the target opacity (higher = snappier).")]
    public float trailAlphaLerp = 0.15f;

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
    [Tooltip("World-unit radius scanned for vehicles at detonation.")]
    public float blastRadius = 5f;

    [Tooltip("Base drain, as a multiplier of the note's own processed energy value (Collectable.amount).")]
    public float drainMultiplier = 2f;

    [Tooltip("Fraction of full drain dealt at the edge of the blast radius (1 = no falloff, full damage everywhere in range).")]
    [Range(0f, 1f)] public float edgeDamageFraction = 0.25f;

    [Tooltip("Minimum seconds between discard and detonation, regardless of how close the encoded step already was.")]
    public float minFuseSeconds = 0.75f;

    [Tooltip("Seconds after arming during which a vehicle bump is ignored instead of triggering early detonation. While carried, the note's Rigidbody2D is not simulated, so it can end up positioned overlapping the discarding vehicle with no collision detected; ArmAsTimeBomb re-enables simulation immediately, and without this grace window that overlap reads as a brand-new bump the instant the bomb is armed. Physics still naturally separates the (Kinematic bomb, Dynamic vehicle) pair during this window.")]
    public float earlyDetonationGraceSeconds = 0.25f;

    [Tooltip("Pulse frequency (Hz) at the start of the fuse.")]
    public float minPulseHz = 0.6f;

    [Tooltip("Pulse frequency (Hz) right before detonation.")]
    public float maxPulseHz = 4f;

    [Tooltip("Peak scale multiplier the collectable (and its particle systems, kept in lockstep) swells to right before detonation. 2 = about twice its normal size.")]
    public float maxPulseScale = 2f;

    [Tooltip("Color the collectable and its core particle system tint toward as the fuse burns down, and flash to at the moment of detonation.")]
    public Color warningColor = new Color(1f, 0.2f, 0.2f, 0.85f);

    [Tooltip("Seconds the detonation flash takes: right after damage is dealt, the collectable (and its particle systems) scale up from wherever the countdown swell left them to a size matching the real blastRadius, before the implosion collapse begins.")]
    public float detonationFlashSeconds = 0.15f;

    [Tooltip("Seconds the post-detonation collapse takes: the flashed-out collectable (and its particle systems) shrink back to nothing together before being destroyed.")]
    public float implosionSeconds = 0.25f;

    [Tooltip("Peak alpha the blast-radius telegraph ring reaches at fuse end. The ring is sized to the true blast radius throughout the fuse (unlike the body/particle swell, which is a fixed cosmetic multiplier), so this is the player's actual read on the danger zone.")]
    [Range(0f, 1f)] public float telegraphMaxAlpha = 0.35f;

    [Tooltip("Color the telegraph ring and blast-footprint overlay sit at when urgency is 0 (more than dangerWindowSeconds remain before detonation). Lerped toward warningColor as urgency rises.")]
    public Color calmColor = new Color(0.05f, 0.05f, 0.08f, 0.9f);

    [Tooltip("Seconds before detonation during which the ring/overlay ramp from calm to full warning intensity. Outside this window (more than this many seconds remain) everything sits at the calm baseline regardless of total fuse length. A fuse shorter than this starts already partway (or fully) urgent — there's no time to be calm about it.")]
    public float dangerWindowSeconds = 2.5f;

    [Tooltip("Alpha of the interior blast-footprint overlay the instant the bomb arms (urgency01 = 0) — kept above 0 so the true blast radius is visible immediately, unlike the ring, which stays fully invisible until urgency rises.")]
    [Range(0f, 1f)] public float overlayMinAlpha = 0.12f;

    [Tooltip("Alpha of the interior blast-footprint overlay at full urgency (about to detonate).")]
    [Range(0f, 1f)] public float overlayMaxAlpha = 0.55f;

    [Tooltip("Pulse frequency (Hz) of the telegraph ring — independent of the body's ramping pulse.")]
    public float telegraphPulseHz = 1.5f;

    [Tooltip("Minimum scale multiplier of the ring's pulse. Max is always exactly 1.0 (true radius), so the ring never overstates the real danger zone.")]
    [Range(0.5f, 1f)] public float telegraphPulseMin = 0.9f;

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
        minPulseHz = Mathf.Max(0.01f, minPulseHz);
        maxPulseHz = Mathf.Max(minPulseHz, maxPulseHz);
        maxPulseScale = Mathf.Max(1f, maxPulseScale);
        detonationFlashSeconds = Mathf.Max(0.01f, detonationFlashSeconds);
        implosionSeconds = Mathf.Max(0.01f, implosionSeconds);
        telegraphMaxAlpha = Mathf.Clamp01(telegraphMaxAlpha);
        dangerWindowSeconds = Mathf.Max(0.05f, dangerWindowSeconds);
        overlayMinAlpha = Mathf.Clamp01(overlayMinAlpha);
        overlayMaxAlpha = Mathf.Clamp(overlayMaxAlpha, overlayMinAlpha, 1f);
        telegraphPulseHz = Mathf.Max(0.01f, telegraphPulseHz);
        telegraphPulseMin = Mathf.Clamp(telegraphPulseMin, 0.5f, 1f);
        knockbackImpulse = Mathf.Max(0f, knockbackImpulse);
        knockbackEdgeFraction = Mathf.Clamp01(knockbackEdgeFraction);
    }
}
