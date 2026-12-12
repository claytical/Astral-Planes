using UnityEngine;
using UnityEngine.Serialization;

// Ring glyph look for the gameplay record: per-bin rings filling the play area, note travel dots,
// tethers, the ring-complete flare, the spin-off exit, the docked/trapped record and its beat
// throb, and the collect close-up (scatter + timeline fountains). Read by MotifRingGlyphApplicator's
// gameplay partials through GameCfg. Shared layout/fill/contour fields live on RingGlyphConfig.
[CreateAssetMenu(fileName = "InGameRingGlyphConfig", menuName = "Astral Planes/Rings & Records/In-Game Ring Glyph Config")]
public class InGameRingGlyphConfig : RingGlyphConfig
{
    static InGameRingGlyphConfig _defaults;
    /// <summary>Default-valued instance used when an applicator holds the wrong config type.</summary>
    public static InGameRingGlyphConfig Defaults
    {
        get
        {
            if (_defaults == null)
            {
                _defaults = CreateInstance<InGameRingGlyphConfig>();
                _defaults.hideFlags = HideFlags.HideAndDontSave;
            }
            return _defaults;
        }
    }

    [Header("Layout")]
    [Range(0f, 0.4f)]
    [Tooltip("Fraction of the play area height reserved as padding on each side. " +
             "0.05 = 5% padding, so the outermost ring fills 90% of the play area height.")]
    public float fitPaddingFraction = 0.05f;

    [Header("Notation Line — Contour")]
    [Range(0f, 1f)]
    [Tooltip("Every ring's line is capped at this fraction of the INNERMOST ring's outer " +
             "radius (its note dips are the tightest), so the line can't fold over itself there and all rings " +
             "share one width. 0 = no cap.")]
    public float maxLineWidthToRadius = 0.25f;

    [Header("Note Travel Dot & SFX")]
    [Tooltip("Radius of the mini-ring dot that travels from note marker to tug point (in ring-local units).")]
    public float noteDotRadius = 0.02f;

    [Tooltip("Duration in seconds for each note-to-tug travel animation.")]
    public float noteTravelDuration = 0.35f;

    [Tooltip("Percussive AudioClip played when a note travel dot launches.")]
    public AudioClip launchSfx;

    [Range(0f, 1f)]
    [Tooltip("Volume for the launch SFX.")]
    public float launchSfxVolume = 0.6f;

    [Tooltip("Percussive AudioClip played when a note travel dot impacts the ring surface.")]
    public AudioClip impactSfx;

    [Range(0f, 1f)]
    [Tooltip("Volume for the impact SFX.")]
    public float impactSfxVolume = 0.6f;

    [Header("Note Tether")]
    [FormerlySerializedAs("noteTetherGrowDuration")]
    [Tooltip("Seconds for a note's preview tether to animate — both growing in from the timeline marker " +
             "to its ring landing spot, and retracting/detaching when broken or departing.")]
    public float noteTetherTransitionDuration = 0.25f;

    // Three sequential phases of one gameplay-ring exit sequence: spin, then tilt, then scale to
    // zero. Read by BridgeCoordinator.cs (durations) and MotifRingGlyphApplicator.SpinOff.cs.
    [Header("Gameplay Ring Exit (Spin → Tilt → Scale)")]
    [Tooltip("Phase 1 (360° spin) duration of the gameplay ring exit sequence, immediately followed by " +
             "rollOffDuration's tilt phase — the two run back-to-back, not as alternatives.")]
    public float spinOffDuration = 0.45f;

    [Tooltip("Phase 2 (tilt) duration of the gameplay ring exit sequence — lerps the ring to tiltXDegrees " +
             "before it scales to zero.")]
    public float rollOffDuration = 1.5f;

    [Tooltip("Target X-axis rotation (degrees) for the tilt-exit phase.")]
    public float tiltXDegrees = 75f;

    [Tooltip("Phase 3: duration (seconds) for the ring to scale from its current size to zero after the tilt.")]
    public float scaleDownDuration = 0.5f;

    [Tooltip("How far (grid cells) the record rises toward its vanishing point while it tilts back and shrinks — " +
             "it flies off into the distance. Clamped a cell inside the play area. 0 = shrink in place.")]
    public float horizonRiseCells = 6f;

    [Tooltip("Collect close-up: how far up the held frame (share of its half-height) the record rises before it vanishes.")]
    [Range(0f, 1f)] public float horizonFrameFraction = 0.6f;

    [Tooltip("Progress of the rise over the tilt + shrink (0→1). Ease-in = it accelerates away.")]
    public AnimationCurve horizonEase = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2.2f, 2.2f));

    [Header("Ring Collision Feedback")]
    [Tooltip("Seconds the ring shakes for after successfully breaking a pending tether.")]
    public float breakShakeDuration = 0.35f;

    [Tooltip("Peak position offset (local units) for the break shake.")]
    public float breakShakeAmplitude = 0.18f;

    [Tooltip("Perlin-noise sample frequency for the break shake — lower reads as a looser, springier wobble.")]
    public float breakShakeFrequency = 18f;

    [Tooltip("Seconds the ring shakes for on a denied collision (no pending tether to break).")]
    public float denialShakeDuration = 0.14f;

    [Tooltip("Peak position offset (local units) for the denial shake.")]
    public float denialShakeAmplitude = 0.07f;

    [Tooltip("Perlin-noise sample frequency for the denial shake — higher reads as a stiff, clipped jitter.")]
    public float denialShakeFrequency = 40f;

    [Header("Ring Complete Flare")]
    [Tooltip("When a gameplay ring's last note lands: particle burst around the ring, a few pulses, " +
             "and a brightness wave in its colour rippling outward through the remaining placeholder rings.")]
    public bool enableRingCompleteFlare = true;

    [Tooltip("Burst prefabs spawned evenly around the completed ring.")]
    [Min(1)] public int ringCompleteBurstPoints = 12;

    [Tooltip("Peak scale of each pulse of the completed ring (1 = no swell).")]
    public float ringCompletePulseScale = 1.08f;

    [Tooltip("Number of swells over ringCompletePulseDuration.")]
    [Min(1)] public int ringCompletePulseCount = 2;

    [Tooltip("Seconds for all of the completed ring's pulses together.")]
    public float ringCompletePulseDuration = 0.9f;

    [Tooltip("Seconds between each placeholder ring lighting up, innermost first (the ripple's speed).")]
    public float ringCompleteRippleStepDelay = 0.08f;

    [Tooltip("Seconds for one placeholder ring to brighten to the flare colour.")]
    public float ringCompleteRippleRise = 0.12f;

    [Tooltip("Seconds for one placeholder ring to fade back to its normal look.")]
    public float ringCompleteRippleFall = 0.6f;

    [Tooltip("Fill alpha of a placeholder ring at the peak of the ripple.")]
    [Range(0f, 1f)] public float ringCompleteFlareAlpha = 1f;

    [Header("Record Hold / Fade Out")]
    [Tooltip("Seconds the completed record stays fully visible (100% opacity) before it starts " +
             "fading out, once shown at the start of a new motif.")]
    public float recordHoldDuration = 1.5f;

    [Tooltip("Default seconds for the initial record to fade out when not synced to maze generation " +
             "(ordinary/path-choice motif transitions, where the new maze is already fully generated " +
             "by the time the record reappears).")]
    public float recordFadeOutDuration = 0.75f;

    [Header("Next-Up Placeholder Ring")]
    [Tooltip("Seconds to lerp from one active role color to the next on the next-up placeholder ring.")]
    public float nextUpColorCycleDuration = 1.5f;

    [Tooltip("Fallback for the next-up placeholder ring's colour cycle when no role colours are supplied " +
             "(SetNextUpPalette): it pulses between remainingRingColor and this.")]
    public Color nextUpHighlightColor = new Color(0.95f, 0.95f, 1f, 1f);

    [Range(0f, 1f)]
    [Tooltip("Opacity of the next-up placeholder ring (the one cycling role colours). Separate from " +
             "remainingRingAlpha so the cycle can read at full strength while the other placeholders stay faint.")]
    public float nextUpRingAlpha = 1f;

    [Tooltip("Show the next-up ring's role colours at full brightness (hue and saturation kept, value pushed to 1), " +
             "so each role reads clearly even when its profile colour is dark.")]
    public bool nextUpMaximizeBrightness = true;

    [Tooltip("Seconds per strain pulse of the next-up placeholder ring (it swells outward, as if trying to get out, then settles). " +
             "Only used before the drums start: once they run, the strain swells on the beat.")]
    public float nextUpStrainPeriod = 1.2f;

    [Tooltip("Peak scale of the next-up placeholder ring's strain pulse (1 = none).")]
    public float nextUpStrainScale = 1.06f;

    [Header("Record Knock: look (knock physics live on RecordKnockConfig)")]
    [Tooltip("Impacts with dust faster than this (cells/s) flash the struck cell.")]
    public float knockImpactFlashSpeedCells = 1.5f;

    [Header("Record Hit Scatter (collect close-up: rings break out of the plane, then collect themselves)")]
    [Tooltip("Out-of-plane tilt (degrees) of the outermost ring from the gentlest hit.")]
    public float ringScatterMinDeg = 60f;

    [Tooltip("Out-of-plane tilt (degrees) of the outermost ring from a full-speed hit (90 = edge-on).")]
    public float ringScatterMaxDeg = 85f;

    [Tooltip("Innermost ring's share of the tilt (outer rings swing the full amount).")]
    [Range(0f, 1f)] public float ringScatterInnerScale = 0.7f;

    [Tooltip("How far (degrees) each ring's tip axis fans off the push direction, alternating ring by ring.")]
    public float ringScatterAxisSpreadDeg = 60f;

    [Tooltip("Seconds for the rings to fling out to full tilt after the hit.")]
    public float ringScatterBurstSeconds = 0.3f;

    [Tooltip("Slowest a loose ring's tilt axis precesses round (degrees per second).")]
    public float ringPrecessMin = 120f;

    [Tooltip("Fastest a loose ring's tilt axis precesses round (degrees per second).")]
    public float ringPrecessMax = 260f;

    [Tooltip("Beats the rings tumble loose before they start collecting (the tumble ends on a beat).")]
    public float collectTumbleBeats = 4f;

    [Tooltip("Beats each ring takes to settle flat. Rings land innermost-first on 8ths; the last lands on a beat.")]
    public float ringCollectBeats = 1.5f;

    [Tooltip("Beats the whole record holds, pulsing, before it escapes.")]
    public float wholeHoldBeats = 1f;

    [Tooltip("Extra wobble from a wall bounce while the rings are loose, as a share of ringScatterMaxDeg × hit strength.")]
    public float ringScatterBounceScale = 0.4f;

    [Tooltip("Zoomed-in record: share of the zoom's line thickening taken back (0 = lines thicken with the zoom, " +
             "1 = lines keep their normal on-screen width).")]
    [Range(0f, 1f)] public float closeUpLineWidthCompensation = 0.7f;

    [Tooltip("Zoomed-in record: beat glow and pulse brightening scale at full zoom (1 = as in play).")]
    [Range(0f, 1f)] public float closeUpGlowScale = 0.4f;

    [Tooltip("Zoomed-in record: opacity of sparks and note-marker particles at full zoom (1 = as authored).")]
    [Range(0f, 1f)] public float closeUpParticleAlpha = 0.5f;

    [Header("Close-Up Timeline Fountains (collect close-up)")]
    [Tooltip("Each timeline note becomes a fountain base: an opaque dot that rises in at its size × this, " +
             "then squeezes down to nothing as it fires (bigger = a more tangible squeeze).")]
    [Range(1f, 4f)] public float fountainBaseScale = 1.6f;
    [Tooltip("Seconds each dot takes to rise from below the screen into its place on the timeline.")]
    [Range(0.1f, 2f)] public float fountainRiseSeconds = 0.6f;
    [Tooltip("Spread of the dots' rise starts, in step order (0 = all rise together).")]
    [Range(0f, 2f)] public float fountainRiseStaggerSeconds = 0.4f;
    [Tooltip("How far a rising dot overshoots its place before settling, × the rise distance.")]
    [Range(0f, 0.3f)] public float fountainRiseOvershoot = 0.08f;
    [Tooltip("Squeeze curve while firing: scale = 1 − t^this (>1 = gives slowly, then empties).")]
    [Range(0.5f, 4f)] public float fountainSqueezeEase = 1.6f;
    [Tooltip("Seconds each note's fountain streams sparks upward.")]
    [Range(0.1f, 3f)] public float fountainStreamSeconds = 0.7f;
    [Tooltip("Stream sparks per second per note.")]
    [Range(5f, 300f)] public float fountainStreamRate = 70f;
    [Tooltip("Half-angle of the stream's upward cone, in degrees.")]
    [Range(0f, 45f)] public float fountainConeDeg = 6f;
    [Tooltip("Pull on the stream, × the screen height per second² (higher = faster, snappier rise).")]
    [Range(0.2f, 8f)] public float fountainGravity = 2.4f;
    [Tooltip("How far up the screen the stream reaches, as a fraction of the distance to the top (min..max).")]
    [Range(0.2f, 1f)] public float fountainReachMin = 0.7f;
    [Range(0.2f, 1.2f)] public float fountainReachMax = 0.98f;
    [Tooltip("Stream spark size, × the screen height.")]
    [Range(0.002f, 0.08f)] public float fountainSparkSize = 0.018f;
    [Tooltip("Shells per note: sparks that rise to the top of the stream and burst there.")]
    [Range(0, 6)] public int fountainShellsPerNote = 2;
    [Tooltip("Sparks in each shell's burst.")]
    [Range(4, 120)] public int fountainBurstCount = 40;
    [Tooltip("Burst spark speed, × the screen height per second.")]
    [Range(0.05f, 1.5f)] public float fountainBurstSpeed = 0.4f;
    [Tooltip("Seconds each burst spark lives (the display clears once the last one is gone).")]
    [Range(0.3f, 3f)] public float fountainBurstLifetime = 1.4f;
    [Tooltip("Pull on burst sparks, × the screen height per second² (low = they hang and drift down).")]
    [Range(0f, 3f)] public float fountainBurstGravity = 0.25f;
    [Tooltip("Air drag on burst sparks (0 = none).")]
    [Range(0f, 0.3f)] public float fountainBurstDrag = 0.06f;
    [Tooltip("Burst spark size, × the screen height.")]
    [Range(0.002f, 0.08f)] public float fountainBurstSparkSize = 0.014f;
    [Tooltip("Random hue shift of each spark around its role colour (0..0.5 of the hue wheel).")]
    [Range(0f, 0.5f)] public float fountainHueJitter = 0.12f;

    [Header("Record Dock (trapped drift)")]
    [Tooltip("Speed of the docked record's slow wander inside its chamber.")]
    public float dockDriftWanderSpeed = 0.35f;

    [Tooltip("Fraction of the free room in the chamber the slow wander uses (lunges use all of it).")]
    [Range(0f, 1f)] public float dockDriftWanderShare = 0.45f;

    [Tooltip("Longest one lunge takes (seconds): a quick push to the shell, then a spring back. Lunges are " +
             "beat-synced, so at fast tempos or every-beat cadence they are shortened to fit between beats.")]
    public float dockLungeSeconds = 0.7f;

    [Header("Record Beat (trapped record, synced to the drums)")]
    [Tooltip("Beats between lunges when the drums are calm (intensity 0, entry loop). The record always " +
             "hits its shell exactly on a beat.")]
    [Min(1)] public int dockLungeBeatsCalm = 2;

    [Tooltip("Drum intensity (audible clip's pressure tag, 0..1) at and above which the record lunges every beat.")]
    [Range(0f, 1f)] public float dockLungeEveryBeatIntensity = 0.35f;

    [Tooltip("A ship within this many chamber radii of the record makes it lunge toward that ship on every beat.")]
    public float dockLungePlayerRadius = 4f;

    [Tooltip("Between lunges, the share of the free room the record leans toward a nearby ship (presses against that side).")]
    [Range(0f, 1f)] public float dockLeanTowardPlayerShare = 0.5f;

    [Tooltip("Seconds to smooth the drum intensity the record reacts to, so clip swaps ease in.")]
    public float recordBeatIntensitySmoothSeconds = 0.4f;

    [Tooltip("Peak brightness boost on each beat (0..1) at drum intensity 0. The ring colours are pushed toward full brightness.")]
    [Range(0f, 1f)] public float recordBeatGlowCalm = 0.35f;

    [Tooltip("Peak brightness boost on each beat at drum intensity 1.")]
    [Range(0f, 1f)] public float recordBeatGlowIntense = 0.9f;

    [Tooltip("While glowing, faint rings (placeholders) are lifted toward this opacity so they visibly light up.")]
    [Range(0f, 1f)] public float recordBeatGlowAlphaFloor = 0.85f;

    [Tooltip("Peak scale of the whole record's throb on each beat at drum intensity 0 (1 = none).")]
    public float recordBeatThrobCalm = 1.02f;

    [Tooltip("Peak throb scale at drum intensity 1.")]
    public float recordBeatThrobIntense = 1.06f;

    [Tooltip("Strength of beats 2-4 relative to the bar's downbeat.")]
    [Range(0f, 1f)] public float recordBeatOffbeatShare = 0.6f;

    [Tooltip("Share of a beat the glow/throb takes to decay after each hit.")]
    [Range(0.1f, 1f)] public float recordBeatDecayShare = 0.6f;

    [Tooltip("At or above this drum intensity a half-strength pulse is added on the 8th between beats.")]
    [Range(0f, 1f)] public float recordBeatEighthsThreshold = 0.7f;

    [Tooltip("Verbose [RECORD:BEAT] log per lunge (beat, cadence, intensity, aimed at a ship).")]
    public bool logRecordBeat = false;

    // Record recovery (MotifRingGlyphApplicator.Dock.cs): when the motif completes, the finished
    // record is shown full-size, then shrinks and moves to its dock spot to be collected.
    [Header("Record Dock (collection)")]
    [Tooltip("Seconds the finished record stays shown full-size before it shrinks to its dock spot.")]
    public float dockHoldDuration = 1.0f;

    [Tooltip("Seconds the finished record takes to shrink and move to its dock spot.")]
    public float dockMoveDuration = 1.2f;
}
