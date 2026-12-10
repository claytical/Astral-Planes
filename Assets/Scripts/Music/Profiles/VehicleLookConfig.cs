using UnityEngine;

/// <summary>
/// How every ship looks and sounds, shared across the fleet: the manual-release cue, placement
/// resonance, drain/fuel tells (ship glow + HUD fuel bar), and the occupied-step accent. Most of it is
/// <b>legibility</b> (players read release windows and fuel state from it). Nothing here changes how a
/// ship moves, carves, spends fuel or places notes; those live on VehicleConfig (shared rules) and
/// ShipMusicalProfile (per-ship feel). One asset (Resources/Config/Ship/Visual/VehicleLookConfig), read by Vehicle,
/// VehicleReleaseCue and the HUD Fuel bar. (docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md)
/// </summary>
[CreateAssetMenu(fileName = "VehicleLookConfig", menuName = "Astral Planes/Ship/Vehicle Look Config (all ships)")]
public class VehicleLookConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Ship/Visual/VehicleLookConfig";
    private static VehicleLookConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Ship/Visual/VehicleLookConfig, else field defaults. Never null.</summary>
    public static VehicleLookConfig OrDefault(VehicleLookConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<VehicleLookConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[VehicleLookConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<VehicleLookConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    [Header("Legibility: release cue (approach ring → open-window disc)")]
    [Min(0.05f), Tooltip("Seconds before a manual release window opens that the approach ring appears around the ship and starts closing in (docs/audits/LEGIBILITY_AUDIT.md C3).")]
    public float releaseApproachLookaheadSeconds = 1.25f;
    [Tooltip("Approach ring radius when it first appears (Release Approach Lookahead Seconds before the window), as a multiple of the ship sprite's radius.")]
    public float releaseRingStartRadiusMul = 2.5f;
    [Tooltip("Approach ring radius at the moment the window opens, as a multiple of the ship sprite's radius (just outside the hull).")]
    public float releaseRingEndRadiusMul = 1.15f;
    [Range(0f, 1f), Tooltip("Approach ring opacity when it first appears (far from the window).")]
    public float releaseRingAlphaStart = 0.10f;
    [Range(0f, 1f), Tooltip("Approach ring opacity just before the window opens.")]
    public float releaseRingAlphaEnd = 0.75f;
    [Range(0.01f, 0.5f), Tooltip("Approach ring line thickness as a fraction of its radius.")]
    public float releaseCueRingThickness01 = 0.07f;
    [Tooltip("Filled disc radius while the release window is open, as a multiple of the ship sprite's radius. Match Release Ring End Radius Mul so the outline fills in place.")]
    public float releaseDiscRadiusMul = 1.15f;
    [Range(0f, 1f), Tooltip("Open-window disc opacity at the dim end of its pulse. The disc is centered on the ship's note anchor and tinted with the carried note's track color.")]
    public float releaseDiscAlphaMin = 0.05f;
    [Range(0f, 1f), Tooltip("Open-window disc opacity at the bright end of its pulse.")]
    public float releaseDiscAlphaMax = 0.15f;
    [Min(0.01f), Tooltip("Open-window disc pulse rate (Hz).")]
    public float releaseDiscPulseHz = 3f;
    [Range(0f, 1f), Tooltip("Opacity of the Energy Cue — the small circle that rides the tether toward the note's placeholder step (NoteVisualizer's releaseCuePrefab).")]
    public float energyCueAlpha = 1f;

    [Header("Legibility: ring phase-through")]
    [Range(0f, 1f)]
    [Tooltip("Sprite alpha while the vehicle is phasing through a ring stack that appeared on top of it (see Vehicle.RingPhase.cs).")]
    public float ringPhaseGhostAlpha = 0.45f;

    [Header("Legibility: placement resonance (ship tints toward the carried note while a window exists)")]
    [Tooltip("Tint the ship toward the carried note's track color while a valid placement window exists.")]
    public bool useVehiclePlacementResonance = true;
    [Tooltip("How quickly the vehicle sprite color moves toward the target color.")]
    public float vehiclePlacementColorLerpSpeed = 10f;
    [Range(0f, 1f)]
    [Tooltip("Minimum tint amount once a valid placement window exists.")]
    public float vehiclePlacementMinTint = 0.08f;

    [Header("Legibility: drain feedback")]
    [Range(0.1f, 1f)]
    [Tooltip("Scale the vehicle shrinks to at the bottom of the flicker/pulse when hit by an energy-draining blast (e.g. a discarded-note bomb). 1 = no shrink.")]
    public float drainFeedbackShrinkScale = 0.7f;
    [Tooltip("Duration of the shrink-and-recover flicker/pulse triggered by a drain hit.")]
    public float drainFeedbackDuration = 0.25f;

    [Header("Legibility: fuel status tells (ship glow + HUD fuel bar)")]
    [Range(0.01f, 0.9f), Tooltip("Fuel fraction below which the ship glow AND the HUD fuel bar show the low-fuel warning.")]
    public float lowFuelThreshold01 = 0.2f;
    [Tooltip("Low-fuel warning color — ship glow and HUD fuel bar tint.")]
    public Color lowFuelGlowColor = new Color(1f, 0.35f, 0.2f, 1f);
    [Tooltip("Low-fuel pulse rate at the threshold (Hz), ship glow and fuel bar; speeds toward Low Fuel Pulse Hz Empty as fuel nears zero.")]
    public float lowFuelPulseHz = 1.2f;
    [Tooltip("Low-fuel pulse rate (Hz) as fuel reaches zero.")]
    public float lowFuelPulseHzEmpty = 3.5f;
    [Tooltip("Refuel color while inside a gravity void — steady ship glow and HUD fuel bar shimmer tint.")]
    public Color voidRefuelGlowColor = new Color(0.75f, 0.95f, 1f, 1f);

    [Header("Legibility: fuel bar status pulses (colors/Hz/threshold come from the tells above)")]
    [Range(0f, 1f), Tooltip("How far the bar is tinted toward Low Fuel Glow Color at the peak of each pulse.")]
    public float fuelBarLowFuelTintMax = 0.75f;
    [Tooltip("Bar scale pulse amount while low on fuel.")]
    public float fuelBarLowFuelScalePulse = 0.06f;
    [Tooltip("Bar shimmer rate (Hz) while refuelling in a gravity void.")]
    public float fuelBarRefuelShimmerHz = 2f;
    [Range(0f, 1f), Tooltip("How far the bar is tinted toward Void Refuel Glow Color at the peak of the shimmer.")]
    public float fuelBarRefuelTintMax = 0.55f;
    [Tooltip("Bar scale pulse amount while refuelling.")]
    public float fuelBarRefuelScalePulse = 0.04f;

    [Header("Legibility: soul sprite (grows and brightens as a note becomes placeable)")]
    [Tooltip("Local scale for the ship's soul sprite at the first hint of placement readiness (and when hidden). Shared by every ship.")]
    public float soulMinScale = 0.3f;
    [Tooltip("Local scale for the soul sprite at full placement readiness.")]
    public float soulMaxScale = 1.0f;
    [Tooltip("How quickly the soul sprite scale follows the pulse.")]
    public float soulScaleLerpSpeed = 7f;
    [Range(0f, 1f)]
    [Tooltip("Soul alpha at the first visible hint of placement availability.")]
    public float soulAlphaMin = 0.0f;
    [Range(0f, 1f)]
    [Tooltip("Soul alpha at full placement readiness.")]
    public float soulAlphaMax = 0.5f;

    [Header("Visual: ship")]
    [Tooltip("Radius of the soft status glow behind the ship, as a multiple of the ship sprite's radius. Centered on the note core anchor.")]
    public float statusGlowRadiusMul = 1.6f;
    [Range(0f, 1f)] public float statusGlowMaxAlpha = 0.45f;
    [Tooltip("Sorting order of the ring/disc relative to the ship sprite. Positive = drawn over the hull, negative = behind it. Read when the cue is first created.")]
    public int releaseCueSortingOffset = 1;
    [Tooltip("Multiplier on the ship sprite's half-size where the note tether leaves the hull. <1 pulls the start inward, >1 pushes it outward.")]
    public float tetherHullRadiusScale = 0.9f;

    [Header("Visual: carve trail (ribbon takes the carved dust's colour; spray scales with carve amount)")]
    [Tooltip("Particle burst emitted from the trail while carving, tinted with the dust colour. World-space, emission rate 0 (Vehicle.CarveTrail.cs emits by hand). Empty = ribbon tint only.")]
    public ParticleSystem carveSprayPrefab;
    [Range(0f, 1f), Tooltip("How far the ship's trail ribbon is tinted toward the carved dust colour (alpha shape is always kept).")]
    public float carveTrailTintStrength = 0.85f;
    [Min(0.1f), Tooltip("How fast the ribbon tints toward the dust colour once carving starts (per second).")]
    public float carveTrailTintInSpeed = 12f;
    [Min(0.01f), Tooltip("Seconds for the ribbon to fade back to the ship's own colours after carving stops.")]
    public float carveTrailTintReleaseSeconds = 0.5f;
    [Min(0.01f), Tooltip("Dust energy units carved per second that count as full intensity (spray size and speed max out).")]
    public float carveTrailFullIntensityUnitsPerSec = 40f;
    [Min(0f), Tooltip("Spray particles per dust energy unit chipped.")]
    public float carveSprayParticlesPerUnit = 1.5f;
    [Min(0), Tooltip("Extra spray particles each time a cell breaks.")]
    public int carveSprayParticlesPerBreak = 6;
    [Min(1), Tooltip("Cap on spray particles emitted in one frame.")]
    public int carveSprayMaxPerFrame = 24;
    [Tooltip("Spray speed (world units/s) at low → full intensity. Sprays back along the trail.")]
    public Vector2 carveSpraySpeedRange = new Vector2(1.5f, 4f);
    [Range(0f, 180f), Tooltip("Full spread angle of the spray cone, in degrees.")]
    public float carveSprayConeDegrees = 70f;
    [Tooltip("Spray particle size at low → full intensity (multiplies the prefab's start size).")]
    public Vector2 carveSpraySizeRange = new Vector2(0.7f, 1.4f);

    [Header("Visual: fuel bar change FX")]
    [Tooltip("Ignore fuel-ratio changes smaller than this (float noise).")]
    public float fuelBarChangeEpsilon = 0.0005f;
    [Tooltip("Fuel-ratio change that maps to full FX intensity (1).")]
    public float fuelBarIntensityPerFullDelta = 0.05f;
    [Tooltip("How fast the bar's FX intensity decays back to rest (per second).")]
    public float fuelBarIntensityDecayPerSecond = 3.5f;
    [Tooltip("Peak scale offset when fuel is gained.")]
    public float fuelBarSwellScale = 0.15f;
    [Tooltip("Peak scale offset (shrink) when fuel drains.")]
    public float fuelBarSqueezeScale = 0.1f;
    [Tooltip("Peak wobble (degrees) when fuel is gained.")]
    public float fuelBarGainShakeDegrees = 1f;
    [Tooltip("Wobble frequency (Hz) when fuel is gained.")]
    public float fuelBarGainShakeFrequency = 9f;
    [Tooltip("Wobble frequency while draining against near-zero resistance (drainWeight01 = 0).")]
    public float fuelBarLightDrainShakeFrequency = 2f;
    [Tooltip("Wobble frequency while draining against max resistance (drainWeight01 = 1, e.g. Bass dust).")]
    public float fuelBarHeavyDrainShakeFrequency = 15f;
    [Tooltip("Bar flashes toward this color on gain.")]
    public Color fuelBarGainTint = Color.white;
    [Tooltip("Bar darkens toward this color on drain.")]
    public Color fuelBarDrainTint = Color.black;
    [Range(0f, 1f), Tooltip("Max lerp toward the gain/drain tint at full intensity.")]
    public float fuelBarMaxTintLerp = 0.6f;

    [Header("Visual: fuel bar drain heaviness (plowing resistant dust)")]
    [Tooltip("Baseline shake/squeeze intensity while draining against near-zero resistance (drainWeight01 = 0).")]
    public float fuelBarMinResistanceIntensity = 0.02f;
    [Tooltip("Baseline shake/squeeze intensity while draining against max resistance (drainWeight01 = 1, e.g. Bass dust).")]
    public float fuelBarMaxResistanceIntensity = 1f;
    [Tooltip("Wobble peak degrees vs drainWeight01 (0 = lightest material, 1 = heaviest). " +
             "Default keys: Rhythm~0.1→~0.1°, Lead~0.275→~0.25°, mid Harmony/Groove~0.6→~1°, Bass~0.815→~2°.")]
    public AnimationCurve fuelBarShakeByResistance = new AnimationCurve(
        new Keyframe(0f,     0.1f),
        new Keyframe(0.275f, 0.25f),
        new Keyframe(0.6f,   1f),
        new Keyframe(0.815f, 2f),
        new Keyframe(1f,     2.3f));
    [Range(0f, 1f), Tooltip("Fraction of Max Tint Lerp reached at drainWeight01 = 0; heavier drains darken closer to the full drain tint.")]
    public float fuelBarMinHeavyTintMul = 0.5f;

    [Header("Audio: occupied-step release")]
    [Tooltip("When releasing onto an already-occupied step, multiply committed velocity by this factor.")]
    public float occupiedStepVelocityMultiplier = 1.25f;
    [Tooltip("On occupied-step releases, play a one-shot octave accent (+12) in addition to the committed note.")]
    public bool occupiedStepOctaveAccent = true;
}
