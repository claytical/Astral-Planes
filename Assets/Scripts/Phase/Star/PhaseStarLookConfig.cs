using System;
using UnityEngine;

/// <summary>
/// How every PhaseStar looks: charge display and disarmed/not-ready/sleeping states (legibility),
/// body spin and tilt, the tentacle line look, siphon, shimmer, and the idle tendrils (one per note
/// still needed). Nothing here changes how the star moves, what it targets, or when a zap lands;
/// those live on PhaseStarConfig. One asset (Resources/Config/Phase & Star/Visual/PhaseStarLookConfig), read by PhaseStar,
/// PhaseStarVisuals2D, PhaseStarMotion2D (tendril swim accents) and PhaseStarDustAffect.
/// (docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md)
/// </summary>
[CreateAssetMenu(fileName = "PhaseStarLookConfig", menuName = "Astral Planes/Phase & Star/PhaseStar Look Config (all stars)")]
public class PhaseStarLookConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Phase & Star/Visual/PhaseStarLookConfig";
    private static PhaseStarLookConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Phase & Star/Visual/PhaseStarLookConfig, else field defaults. Never null.</summary>
    public static PhaseStarLookConfig OrDefault(PhaseStarLookConfig assigned, UnityEngine.Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<PhaseStarLookConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[PhaseStarLookConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<PhaseStarLookConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    /// <summary>One role's tendril pull-in on the swim stroke (the stroke rhythm itself is PhaseStarConfig.swim).</summary>
    [Serializable]
    public sealed class RoleTendrilStyle
    {
        public MusicalRole role;
        [Tooltip("How far the tendrils pull in on the stroke (0 = not at all, 1 = fully).")]
        [Range(0f, 1f)] public float contractAmount = 0.45f;

        public RoleTendrilStyle() { }
        public RoleTendrilStyle(MusicalRole r, float contract) { role = r; contractAmount = contract; }
    }

    /// <summary>Tendril accents of the jellyfish swim: pull-in, beat flick, glide trail, lean toward ships.</summary>
    [Serializable]
    public sealed class SwimLookTuning
    {
        [Tooltip("Per-role tendril pull-in. A role missing here uses the first entry.")]
        public RoleTendrilStyle[] roles =
        {
            new RoleTendrilStyle(MusicalRole.Bass,    0.55f),
            new RoleTendrilStyle(MusicalRole.Harmony, 0.45f),
            new RoleTendrilStyle(MusicalRole.Lead,    0.35f),
            new RoleTendrilStyle(MusicalRole.Groove,  0.45f),
        };
            [Tooltip("Sideways flick added to the tendrils on beats that aren't stroke steps (× budWiggleAmplitude).")]
            [Min(0f)] public float beatFlickAmount = 2.5f;
            [Tooltip("How strongly gliding tendrils stream behind the star (0 = keep their resting spread).")]
            [Range(0f, 1f)] public float trailStrength = 0.6f;
            [Tooltip("Glide speed (world units/s) at which the trail is fully applied.")]
            [Min(0.05f)] public float trailFullSpeed = 1.2f;
            [Tooltip("How far tendrils lean toward a curious-range ship (0..1 of a full turn toward it).")]
            [Range(0f, 1f)] public float curiousTendrilLean = 0.45f;

        public RoleTendrilStyle For(MusicalRole role)
        {
            if (roles == null || roles.Length == 0) return null;
            for (int i = 0; i < roles.Length; i++)
                if (roles[i] != null && roles[i].role == role) return roles[i];
            return roles[0];
        }
    }

    [Header("Visual: swim tendril accents")]
    public SwimLookTuning swim = new();

    [Header("Legibility: charge & state (disarmed, not ready, sleeping)")]
    [Tooltip("Lerp speed for the visual charge fill (units/sec in 0-1 space). Lower = slower, smoother rise from empty to full.")]
    [Min(0.1f)] public float chargeDisplayLerpSpeed = 2.5f;
    [Tooltip("Shard tint at zero charge (gray) and the alpha used while dim/hidden. Charging lerps from this to the role color.")]
    public Color dimShardTint = new Color(0.3584906f, 0.3584906f, 0.3584906f, 0.6431373f);
    [Tooltip("Disarmed look: RGB multiplier applied to the dim color (lower = darker).")]
    [Range(0f, 1f)] public float dimRgbMul = 0.08f;
    [Tooltip("Disarmed look: on = darken Dim Shard Tint; off = darken the role color.")]
    public bool dimUsesFixedTint = false;
    [Min(0.05f)] public float notReadyShakeSeconds = 0.35f;
    [Min(0f)] public float notReadyShakeDeg = 18f;
    [Min(0.5f)] public float notReadyShakeHz = 7f;
    [Range(0f, 1f)] public float sleepDesaturate01 = 0.65f;
    [Range(0f, 1f)] public float sleepAlphaMul = 0.6f;

    [Header("Legibility: tentacle drain + idle tendrils (one per note still needed)")]
    [Tooltip("Blend duration from seek colors into active drain colors.")]
    public float colorTransitionTime = 0.75f;
    [Tooltip("Most tendrils shown at once (a star blocked on its count can't sprout dozens).")]
    [Range(1, 64)] public int budMaxShown = 16;
    [Tooltip("Tutorial callout (StarArmed stage): bud opacity at the peak of its pulse.")]
    [Range(0f, 1f)] public float budHighlightAlpha = 1f;
    [Tooltip("Tutorial callout: bud width multiplier at the peak of its pulse.")]
    [Min(1f)] public float budHighlightWidthMul = 2.6f;
    [Tooltip("Tutorial callout: pulses per second.")]
    [Min(0.01f)] public float budHighlightPulseHz = 1.2f;

    [Header("Visual: body")]
    [Tooltip("Accumulator diamond spin (deg/s). It turns opposite to the scout diamond.")]
    [Range(10f, 360f)] public float accumulatorRotSpeed = 90f;
    [Tooltip("Max tilt (± degrees) of the accumulator diamond while draining.")]
    public float drainTiltDeg = 5f;
    [Tooltip("Drain tilt oscillation (cycles/s).")]
    public float drainTiltSpeed = 1.8f;
    [Tooltip("Seconds for the applied visual angle to settle to a new target angle.")]
    [Min(0.01f)] public float diamondAngleSmoothTime = 0.06f;

    [Header("Visual: tentacle siphon + flow")]
    [Tooltip("Travel time of the siphon energy packet from tentacle tip to the star root.")]
    [Min(0.05f)] public float siphonTravelSeconds = 0.5f;
    [Tooltip("How far the siphon packet color is pushed toward white.")]
    [Range(0f, 1f)] public float siphonBrightness = 0.85f;
    [Tooltip("Speed the color gradient flows along the tentacle.")]
    public float tentacleFlowSpeed = 0.5f;

    [Header("Visual: tentacle line look")]
    public float tentacleWidth = 0.15f;
    [Tooltip("Sorting order (Default layer) of tentacles, tendrils and their shimmer. Keep above dust/flowers (0–1) and below notes (150) and ship hulls (200) so ships ride over the vines; the star body (2000) covers the roots.")]
    public int tentacleSortingOrder = 100;
    [Tooltip("Opacity where a tentacle leaves the body. 1 = the root is as solid as the diamonds, so vine and star read as one creature.")]
    [Range(0f, 1f)] public float tentacleRootAlpha = 1f;
    [Tooltip("Fraction of the tentacle (from where it leaves the body) held at the body's colour and root opacity before the gradient begins.")]
    [Range(0f, 0.45f)] public float tentacleRootHold = 0.15f;
    [Tooltip("The diamonds are translucent, so tentacles are invisible under the body's centre and fade up to root opacity along the points. 1 = full opacity right at the longest point's tip; lower = reaches full opacity earlier (more line shows through the points).")]
    [Range(0.3f, 1.2f)] public float tentacleBodyFadeOuter = 0.9f;
    [Range(0f, 1f)] public float growingRootAlpha = 0.669f;
    [Range(0f, 1f)] public float growingTipAlpha = 0.554f;
    [Range(0f, 1f)] public float drainingBaseAlpha = 0.751f;
    [Tooltip("Sideways wobble amplitude (× cell size, capped).")]
    public float noiseAmp = 0.15f;
    public float noiseSpeed = 1.5f;
    public float weaveAmplitude = 0.15f;
    [Min(0.01f)] public float weaveWavelength = 2f;
    public float weaveSpeed = 1.01f;
    [Tooltip("How quickly the drawn vine catches up to its route when the star is bumped. Lower = looser, more whip.")]
    [Min(0.5f)] public float vineFollowSharpness = 10f;

    [Header("Visual: tentacle shimmer particles")]
    public bool shimmerEnabled = true;
    public float shimmerRatePerUnit = 5f;
    public float shimmerLifetime = 0.35f;
    public float shimmerSize = 0.04f;
    public float shimmerAlpha = 0.45f;

    [Header("Visual: idle tendrils")]
    [Tooltip("Length of each idle tendril, in cells.")]
    [Min(0.05f)] public float budLengthCells = 1.2f;
    [Tooltip("Tendril opacity at the root (the tip fades to 60%).")]
    [Range(0f, 1f)] public float budAlpha = 0.85f;
    [Tooltip("Gap between the star's centre and where the tendrils start, in cells. 0 = they grow out from under the body.")]
    [Min(0f)] public float budRootOffsetCells = 0f;
    [Tooltip("How far each tendril curls sideways toward its tip, in cells.")]
    [Min(0f)] public float budCurlAmplitude = 0.3f;
    [Tooltip("Tendril width at the root, in world units (tapers toward the tip).")]
    [Min(0.005f)] public float budWidthWorld = 0.07f;
    [Tooltip("Tendril opacity multiplier while the star sleeps or is paused for a sibling.")]
    [Range(0f, 1f)] public float budDimmedAlphaMul = 0.4f;
    [Tooltip("Sideways wiggle at the bud tip, in cells.")]
    [Min(0f)] public float budWiggleAmplitude = 0.08f;
    [Tooltip("How fast the ring of buds slowly turns (degrees per second).")]
    public float budSpinDegreesPerSecond = 12f;

    // ── Read by PhaseStar.BurrowCrown.cs and PhaseStarDustAffect.TickBurrow ──
    [Header("Legibility: Burrower (the only Star that digs dust)")]
    [Tooltip("Shards in the drill crown around a burrowing Star (shown from spawn, both phases).")]
    [Range(3, 12)] public int burrowCrownShards = 6;
    [Tooltip("Crown radius in grid cells.")]
    [Min(0.1f)] public float burrowCrownRadiusCells = 0.55f;
    [Tooltip("Shard sprite scale (x = width, y = length) relative to the body diamond sprite.")]
    public Vector2 burrowCrownShardScale = new Vector2(0.16f, 0.42f);
    [Tooltip("Crown spin (degrees/s) while not digging.")]
    public float burrowCrownSpinDegPerSec = 90f;
    [Tooltip("Spin multiplier while the Star is actually carving dust.")]
    [Min(1f)] public float burrowCrownDigSpinMul = 4f;
    [Range(0f, 1f)] public float burrowCrownAlpha = 0.9f;
    [Tooltip("Dust this many cells beyond the carve shudders and brightens first (where it will dig next).")]
    [Range(0, 4)] public int burrowShudderAheadCells = 2;
    [Tooltip("Seconds of that shudder.")]
    [Min(0.05f)] public float burrowShudderLeadSeconds = 0.25f;
    [Tooltip("Dug cells burst outward along the Star's heading (in the Star's colour) instead of a plain fade.")]
    public bool burrowDebris = true;
    [Tooltip("On: the dust's full explosion (bigger, longer). Off: the faint carve puff a ship's carve uses.")]
    public bool burrowDebrisFullBurst = true;
}
