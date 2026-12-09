using UnityEngine;

/// <summary>
/// How path-choice exit roads look: the four road kinds (new/visited × phase/motif), road texture,
/// the gravitational vibration of the sides, the capture surge, and how fast a road unrolls, swells
/// and closes. The road kind (colour = new, black-and-white = explored; phase vs motif) is
/// <b>legibility</b>: players read where an exit leads from it. Nothing here changes the trigger, the
/// forces on vehicles or the transition waits; those live on PathExitConfig.
/// One asset (Resources/Config/Path Exit/Visual/PathExitLookConfig). (docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md)
/// </summary>
[CreateAssetMenu(menuName = "Astral Planes/Path Exit/Path Exit Look Config", fileName = "PathExitLookConfig")]
public class PathExitLookConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Path Exit/Visual/PathExitLookConfig";
    private static PathExitLookConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Path Exit/Visual/PathExitLookConfig, else field defaults. Never null.</summary>
    public static PathExitLookConfig OrDefault(PathExitLookConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<PathExitLookConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[PathExitLookConfig] {(context ? context.name : "?")}: no config at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<PathExitLookConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    public enum RoadPalette
    {
        Spectrum,    // full 7-colour spectrum
        MotifRoles   // the target motif's own role colours
    }

    public enum RoadPattern
    {
        Chevrons,    // outward-pointing chevrons flowing along the road
        Streaks      // long straight streaks flowing along each stripe
    }

    [System.Serializable]
    public class RoadLook
    {
        [Header("Colour")]
        [Tooltip("Which colours make up the road's stripes.")]
        public RoadPalette palette = RoadPalette.Spectrum;
        [Tooltip("Black-and-white version of the palette (used for explored roads).")]
        public bool monochrome = false;

        [Header("Shape & motion")]
        [Tooltip("Texture flowing along the road.")]
        public RoadPattern pattern = RoadPattern.Chevrons;
        [Tooltip("Road width as a multiple of the exit's passable opening. The capture trigger is unaffected.")]
        [Range(0.3f, 1.5f)] public float widthScale = 1f;
        [Tooltip("Road opacity (at and beyond the maze wall).")]
        [Range(0f, 1f)] public float roadAlpha = 0.9f;
        [Tooltip("Extra white in the flowing highlights (0 = flat stripes).")]
        [Range(0f, 1f)] public float highlight = 0.35f;
        [Tooltip("How fast the road texture flows outward (texture repeats per second).")]
        [Min(0f)] public float flowSpeed = 0.9f;

        [Header("Streamers (speed-lines along the road)")]
        [Tooltip("Streamers per second fired from the road's mouth.")]
        [Min(0f)] public float streamerRate = 20f;
        [Tooltip("Streamer thickness in world units.")]
        [Min(0.005f)] public float streamerSize = 0.03f;
        [Tooltip("Streamer length in world units (fixed; does not grow with speed).")]
        [Min(0.02f)] public float streamerLength = 0.5f;
        [Tooltip("Streamer opacity (0 = invisible). Independent of particleAlpha, no minimum.")]
        [Range(0f, 1f)] public float streamerAlpha = 0.25f;

        [Header("Halo (motes pulled into the mouth)")]
        [Tooltip("Halo motes per second.")]
        [Min(0f)] public float haloRate = 6f;
        [Tooltip("Halo mote size in world units.")]
        [Min(0.02f)] public float haloSize = 0.07f;
        [Tooltip("Seconds for a mote to fall into the road's mouth.")]
        [Min(0.3f)] public float haloFallSeconds = 1.4f;
        [Tooltip("Orbital swirl (radians/second) as motes fall in.")]
        public float haloSwirl = 0.4f;
        [Tooltip("Jitter on halo motes.")]
        [Range(0f, 2f)] public float haloNoise = 0.5f;
        [Tooltip("Strays (weak pull, they escape) as a fraction of the halo rate.")]
        [Range(0f, 0.6f)] public float haloStrayFraction = 0.15f;

        [Tooltip("Opacity of halo motes (floored at 0.6 for visibility). Streamers use streamerAlpha.")]
        [Range(0.1f, 1f)] public float particleAlpha = 1f;
    }

    // ── 2. Road kinds ─────────────────────────────────────────────────────────

    [Header("Legibility: road kinds (players read where an exit leads)")]
    [Tooltip("Road into a phase none of whose motifs has been played.")]
    public RoadLook newPhase = new RoadLook
    {
        palette = RoadPalette.Spectrum, monochrome = false, pattern = RoadPattern.Chevrons,
        widthScale = 1f, roadAlpha = 1f, highlight = 0.5f, flowSpeed = 1.3f,
        streamerRate = 22f, streamerSize = 0.03f, streamerLength = 0.6f, streamerAlpha = 0.3f,
        haloRate = 11f, haloSize = 0.09f, haloFallSeconds = 1.1f, haloSwirl = 0.6f,
        haloNoise = 0.6f, haloStrayFraction = 0.12f, particleAlpha = 1f
    };

    [Tooltip("Road into a phase already visited (e.g. the previous phase).")]
    public RoadLook visitedPhase = new RoadLook
    {
        palette = RoadPalette.Spectrum, monochrome = true, pattern = RoadPattern.Chevrons,
        widthScale = 1f, roadAlpha = 0.8f, highlight = 0.3f, flowSpeed = 0.9f,
        streamerRate = 12f, streamerSize = 0.025f, streamerLength = 0.5f, streamerAlpha = 0.2f,
        haloRate = 6f, haloSize = 0.08f, haloFallSeconds = 1.4f, haloSwirl = 0.4f,
        haloNoise = 0.5f, haloStrayFraction = 0.15f, particleAlpha = 0.8f
    };

    [Tooltip("Road to a motif in this phase that hasn't been played.")]
    public RoadLook newMotif = new RoadLook
    {
        palette = RoadPalette.MotifRoles, monochrome = false, pattern = RoadPattern.Streaks,
        widthScale = 0.7f, roadAlpha = 0.95f, highlight = 0.4f, flowSpeed = 1f,
        streamerRate = 18f, streamerSize = 0.025f, streamerLength = 0.5f, streamerAlpha = 0.25f,
        haloRate = 7f, haloSize = 0.07f, haloFallSeconds = 1.4f, haloSwirl = 0.4f,
        haloNoise = 0.5f, haloStrayFraction = 0.15f, particleAlpha = 0.95f
    };

    [Tooltip("Road to a motif in this phase that has already been played.")]
    public RoadLook visitedMotif = new RoadLook
    {
        palette = RoadPalette.MotifRoles, monochrome = true, pattern = RoadPattern.Streaks,
        widthScale = 0.7f, roadAlpha = 0.75f, highlight = 0.25f, flowSpeed = 0.7f,
        streamerRate = 10f, streamerSize = 0.02f, streamerLength = 0.4f, streamerAlpha = 0.15f,
        haloRate = 4f, haloSize = 0.06f, haloFallSeconds = 1.8f, haloSwirl = 0.3f,
        haloNoise = 0.4f, haloStrayFraction = 0.2f, particleAlpha = 0.75f
    };

    // ── 3. Road texture ───────────────────────────────────────────────────────

    [Header("Visual: road texture")]
    [Tooltip("Fraction of each stripe (per side) that blends softly into its neighbour.")]
    [Range(0f, 0.5f)] public float stripeBlend = 0.35f;
    [Tooltip("How close to white each stripe's glowing core gets.")]
    [Range(0f, 1f)] public float coreGlow = 0.55f;
    [Tooltip("Core sharpness: higher = thinner bright core with a longer soft falloff.")]
    [Range(1f, 6f)] public float corePower = 2.2f;
    [Tooltip("Texture repeats per world unit along the road.")]
    [Min(0.05f)] public float textureTilesPerUnit = 0.5f;
    [Tooltip("How far (world units) the road continues past the screen edge.")]
    [Min(0f)] public float offscreenTailLength = 6f;

    // ── 4. Gravity vibration ──────────────────────────────────────────────────

    [Header("Visual: gravity vibration (road sides)")]
    [Tooltip("Fraction of the road's width on each side that feathers out softly instead of a hard edge.")]
    [Range(0f, 0.3f)] public float edgeFeather = 0.14f;
    [Tooltip("How far the road's sides ripple, as a fraction of its width.")]
    [Range(0f, 0.3f)] public float vibrationAmplitude = 0.07f;
    [Tooltip("Ripple waves per world unit along the road.")]
    [Min(0f)] public float vibrationFrequency = 1.6f;
    [Tooltip("How fast the ripples travel outward (world units/second).")]
    [Min(0f)] public float vibrationSpeed = 3.5f;

    // ── Capture FX ────────────────────────────────────────────────────────────

    [Header("Visual: capture (a vehicle enters the trigger)")]
    [Tooltip("How much wider the chosen road gets (x its width).")]
    [Range(1f, 2.2f)] public float swallowWidthScale = 1.35f;
    [Tooltip("Particle emission multiplier once captured.")]
    [Range(1f, 10f)] public float captureEmissionBoost = 4f;
    [Tooltip("Particles burst from each emitter the instant of capture.")]
    [Min(0)] public int captureBurst = 40;
    [Tooltip("Road progress (0 = road's inner end, 1 = screen edge) at which the vehicle starts shrinking away.")]
    [Range(0f, 0.95f)] public float shrinkStartProgress = 0.35f;

    // ── Timing (visual only; nothing waits on these) ──────────────────────────

    [Header("Visual: road timing")]
    [Tooltip("Seconds for a road to unroll when it opens.")]
    [Min(0.01f)] public float openSeconds = 0.5f;
    [Tooltip("Seconds for the chosen road to widen and brighten on capture.")]
    [Min(0.01f)] public float swallowSeconds = 0.6f;
    [Tooltip("Seconds the entry road on the next maze's mirrored edge takes to close once vehicles are spat out.")]
    [Min(0f)] public float entryRoadCloseSeconds = 0.6f;

    public RoadLook Look(PathExitKind kind) => kind switch
    {
        PathExitKind.NewPhase     => newPhase,
        PathExitKind.VisitedPhase => visitedPhase,
        PathExitKind.VisitedMotif => visitedMotif,
        _                         => newMotif
    };
}
