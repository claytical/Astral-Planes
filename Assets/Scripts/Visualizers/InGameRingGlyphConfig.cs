using UnityEngine;
using UnityEngine.Serialization;

// Ring glyph look for the gameplay record: per-bin rings filling the play area, note travel dots,
// tethers, the ring-complete flare, the spin-off exit, the docked/trapped record and its beat
// throb, and the collect close-up (scatter + record lanes). Read by MotifRingGlyphApplicator's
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

    [Header("Close-Up Record Lanes (collect close-up)")]
    [Tooltip("Each timeline note comes back as an opaque dot that rises in at its size × this, then smears " +
             "into its lane: a streak from its place on the timeline up to the record's vanishing point.")]
    [FormerlySerializedAs("fountainBaseScale")]
    [Range(1f, 4f)] public float laneDotScale = 1.6f;
    [Tooltip("Seconds each dot takes to rise from below the screen into its place on the timeline.")]
    [FormerlySerializedAs("fountainRiseSeconds")]
    [Range(0.1f, 2f)] public float laneRiseSeconds = 0.6f;
    [Tooltip("Spread of the dots' rise starts, in step order (0 = all rise together).")]
    [FormerlySerializedAs("fountainRiseStaggerSeconds")]
    [Range(0f, 2f)] public float laneRiseStaggerSeconds = 0.4f;
    [Tooltip("How far a rising dot overshoots its place before settling, × the rise distance.")]
    [FormerlySerializedAs("fountainRiseOvershoot")]
    [Range(0f, 0.3f)] public float laneRiseOvershoot = 0.08f;
    [Tooltip("Seconds for a note's lane to shoot from its dot up to the vanishing point once its step plays.")]
    [Range(0.05f, 2f)] public float laneGrowSeconds = 0.35f;
    [Tooltip("Progress of a lane's head over laneGrowSeconds (0→1). Ease-out = it shoots, then reaches.")]
    public AnimationCurve laneGrowEase = new AnimationCurve(
        new Keyframe(0f, 0f, 2.5f, 2.5f), new Keyframe(1f, 1f, 0f, 0f));
    [Tooltip("Lane width at the timeline, × the camera's view height.")]
    [Range(0.002f, 0.1f)] public float laneBaseWidth = 0.03f;
    [Tooltip("Lane width where it starts hazing into the distance, × the camera's view height; it narrows " +
             "on to laneSlotMergeWidth of this at the rim of the slot on the horizon.")]
    [Range(0f, 0.05f)] public float laneTipWidth = 0.004f;
    [Tooltip("Share of each lane's run (nearest the horizon) over which it narrows to its merge width at the " +
             "slot's rim. It keeps its opacity up to the rim and runs in under the slot's face.")]
    [Range(0.05f, 0.8f)] public float laneHorizonFade = 0.3f;
    [Tooltip("Perspective strength: 0 = flat, the texture and streamers move evenly; toward 1 the dashes " +
             "bunch up and the streamers slow as they recede, as on a road running to infinity. The record " +
             "riding them out recedes on the same curve (its size = its screen distance to the vanishing point).")]
    [Range(0f, 0.97f)] public float laneDepthCurve = 0.85f;
    [Tooltip("Soft glow where the lanes meet the horizon (hides their meeting point), × the view height. Lies at the " +
             "record's final tilt; never smaller than 1.6 × the slot the record lands in.")]
    [Range(0f, 0.5f)] public float laneHorizonGlowSize = 0.12f;
    [Tooltip("Horizon glow opacity (pulses with the lane flashes, flares as the record rides into it, flashes on the lock).")]
    [Range(0f, 1f)] public float laneHorizonGlowAlpha = 0.55f;
    [Tooltip("Size the record has shrunk to when it lands in the slot at the horizon, × its size as it leaves. " +
             "The slot is sized to match, so the record always fits it.")]
    [Range(0.05f, 0.6f)] public float laneSlotRecordShare = 0.22f;
    [Tooltip("Thickness of the slot's rim (just outside the landed record's edge), × the slot's radius.")]
    [Range(0.02f, 0.5f)] public float laneSlotRimWidth = 0.1f;
    [Tooltip("Slot rim opacity while it waits for the record.")]
    [Range(0f, 1f)] public float laneSlotRimAlpha = 0.8f;
    [Tooltip("Opacity of the slot's glowing face. 1 = the lanes run in under it; lower shows their ends inside the circle.")]
    [Range(0f, 1f)] public float laneSlotFaceAlpha = 1f;
    [Tooltip("Lane width where it crosses the slot's rim, × laneTipWidth.")]
    [Range(0.05f, 1f)] public float laneSlotMergeWidth = 0.4f;
    [Tooltip("Flash of the slot's rim and glow as the record locks in (0 = none). Decays over laneFlashDecaySeconds.")]
    [Range(0f, 1.5f)] public float laneLockFlash = 1f;
    [Tooltip("Peak scale of the record and its slot as they lock together (1 = no pulse).")]
    [Range(1f, 1.5f)] public float laneLockPulse = 1.12f;
    [Tooltip("Seconds the locked record holds (the pulse plays over this).")]
    [Range(0f, 2f)] public float laneLockHoldSeconds = 0.3f;
    [Tooltip("Seconds the locked record and its slot then take to shrink away together.")]
    [Range(0.02f, 2f)] public float laneLockOutSeconds = 0.2f;
    [Tooltip("Opacity of a laid lane between flashes.")]
    [Range(0f, 1f)] public float laneHoldAlpha = 0.75f;
    [Tooltip("Flash when a lane is born (lifts it toward white and full opacity, then decays).")]
    [Range(0f, 1.5f)] public float laneBirthFlash = 1f;
    [Tooltip("Flash each time the playhead passes a laid lane's step again (0 = off).")]
    [Range(0f, 1f)] public float laneRepeatFlash = 0.35f;
    [Tooltip("Seconds a lane flash takes to decay.")]
    [Range(0.05f, 2f)] public float laneFlashDecaySeconds = 0.45f;
    [Tooltip("How fast the lane texture flows toward the vanishing point (texture tiles per second).")]
    [Range(0f, 5f)] public float laneFlowSpeed = 1.2f;
    [Tooltip("Lane texture tiles along a lane's full length.")]
    [Range(0.25f, 8f)] public float laneTextureTiles = 2f;
    [Tooltip("Seconds after the last lane lands before the rings start collecting.")]
    [Range(0f, 3f)] public float laneSettleSeconds = 0.5f;
    [Tooltip("While the record rides away the road reels in behind it: the share of the ride by which " +
             "it is fully reeled in.")]
    [Range(0.1f, 1f)] public float laneRideTailLead = 0.9f;
    [Tooltip("Share of the record's ride at which the lanes (and their particles, shadow and ring bevels) " +
             "start to fade; they reach nothing as the record lands in its slot.")]
    [Range(0f, 0.95f)] public float laneRideFadeStart = 0.7f;
    [Tooltip("Fallback when the escape is cut short: seconds for what is left of the lanes to drain into the vanishing point.")]
    [Range(0.05f, 2f)] public float laneCollapseSeconds = 0.4f;
    [Tooltip("Ripple waves along a lane's soft sides (the exit road's gravity vibration; its amplitude and " +
             "edge feather come from PathExitLookConfig).")]
    [Range(0f, 12f)] public float laneRippleWaves = 4f;
    [Tooltip("How fast the side ripples travel toward the vanishing point (waves per second).")]
    [Range(0f, 6f)] public float laneRippleSpeed = 1.5f;
    [Tooltip("Streamers (exit-road speed-lines) per second per laid lane, racing up it.")]
    [Range(0f, 20f)] public float laneStreamerRate = 4f;
    [Tooltip("Streamer base speed in lane-lengths per second (they accelerate 0.4→2.5× over their life, as on the road).")]
    [Range(0.1f, 4f)] public float laneStreamerSpeed = 0.9f;
    [Tooltip("Streamer thickness, × the lane's local width.")]
    [Range(0.02f, 1f)] public float laneStreamerWidth = 0.22f;
    [Tooltip("Streamer length, × the lane's length.")]
    [Range(0.01f, 0.4f)] public float laneStreamerLength = 0.08f;
    [Tooltip("Streamer opacity.")]
    [Range(0f, 1f)] public float laneStreamerAlpha = 0.5f;
    [Tooltip("Stray motes per second per laid lane, drifting off its sides.")]
    [Range(0f, 10f)] public float laneStrayRate = 1.5f;
    [Tooltip("Stray mote size, × the lane's local width.")]
    [Range(0.05f, 2f)] public float laneStraySize = 0.45f;
    [Tooltip("Seconds a stray mote lives.")]
    [Range(0.2f, 4f)] public float laneStrayLife = 1.6f;
    [Tooltip("How far a stray drifts out past the lane's edge over its life, in lane widths.")]
    [Range(0f, 5f)] public float laneStrayDrift = 1.5f;
    [Tooltip("As a dot starts to smear it tips back by this angle (its length along the lane squashes to cos(angle)) " +
             "before it stretches into its lane.")]
    [Range(0f, 85f)] public float laneDotTipBackDeg = 65f;
    [Tooltip("While its lanes are up the record's face is solid (no lane colour shows through) and casts a soft " +
             "shadow on the lanes beneath it. Shadow opacity.")]
    [Range(0f, 1f)] public float laneShadowAlpha = 0.7f;
    [Tooltip("How far below the record (toward the bottom of the screen) its shadow falls, × its radius.")]
    [Range(0f, 1f)] public float laneShadowOffset = 0.35f;
    [Tooltip("Shadow size, × the record's footprint (it flattens and shrinks with the record's tilt-back and escape).")]
    [Range(0.5f, 2f)] public float laneShadowScale = 1.05f;
    [Tooltip("Ring bevel: the lanes' glow catching each ring's outer edge (brightest on the side facing the road). Opacity.")]
    [Range(0f, 1f)] public float laneRimAlpha = 0.85f;
    [Tooltip("Ring bevel line width (lit and shaded edges), × the ring line width.")]
    [Range(0.1f, 3f)] public float laneRimWidth = 0.6f;
    [Tooltip("Rim light colour: the committed tracks' average colour lifted toward white by this much.")]
    [Range(0f, 1f)] public float laneRimWhite = 0.5f;
    [Tooltip("Lit edge brightness on the side away from the road, × the near side.")]
    [Range(0f, 1f)] public float laneRimTopDim = 0.3f;
    [Tooltip("Ring bevel: how dark each ring's inner edge is on the side facing the road (it faces away from the light).")]
    [Range(0f, 1f)] public float laneBevelShadeAlpha = 0.55f;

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
