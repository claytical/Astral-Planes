using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// How dust looks: the core/haze split and hardness grain (players read open-vs-closed and carve
/// resistance from them), maze/filler/inert tints and the hidden-role preview, sprite footprint and
/// grow-in, zap-clear fade, tint diffusion, and the maze rainbow pulse when a wisp is consumed.
/// Nothing here changes colliders, regrowth or carving; those live on CosmicDustGeneratorConfig.
/// One asset (Resources/Config/Dust & Maze/Visual/CosmicDustLookConfig), read by CosmicDustGenerator, GravityVoidController
/// (via InstrumentTrackController) and Wisp. (docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md)
/// </summary>
[CreateAssetMenu(fileName = "CosmicDustLookConfig", menuName = "Astral Planes/Dust & Maze/Cosmic Dust Look Config")]
public class CosmicDustLookConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Dust & Maze/Visual/CosmicDustLookConfig";
    private static CosmicDustLookConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Dust & Maze/Visual/CosmicDustLookConfig, else field defaults. Never null.</summary>
    public static CosmicDustLookConfig OrDefault(CosmicDustLookConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<CosmicDustLookConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[CosmicDustLookConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<CosmicDustLookConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    [Header("Legibility: core / haze (open-vs-closed)")]
    [Tooltip("Adds a dense 'core' particle layer to each dust cell, sized to the collider, under the overlapping " +
             "'haze' bloom. Read when cells spawn — toggling mid-run only affects newly created cells.")]
    public bool dustCoreEnabled = true;
    [Tooltip("Side of the core's square emitter, in cells (1.0 = exactly the collider). Adjacent solid cores tile " +
             "into a continuous field. The haze keeps dustFootprintMul.")]
    [Range(0.5f, 1.3f)] public float dustCoreFootprintMul = 0.95f;
    [Tooltip("Extra random offset per core particle, in cells. Lower = crisper corridor edge; higher = softer, " +
             "but walls creep into corridors by about this much.")]
    [Range(0f, 0.5f)] public float dustCoreScatter = 0.05f;
    [Tooltip("Core particle diameter, in cells. Larger fills seams more but softens/extends wall edges by ~half this.")]
    [Range(0.1f, 1.5f)] public float dustCoreParticleSize = 0.6f;
    [Tooltip("Core emission rate relative to the haze's.")]
    [Range(0f, 2f)] public float dustCoreEmissionMul = 0.6f;
    [Tooltip("Core alpha relative to the cell's tint alpha.")]
    [Range(0f, 2f)] public float dustCoreAlphaMul = 1f;
    [Tooltip("Haze alpha relative to the cell's tint alpha (only when a core exists). Lower = clearer corridors, thinner bloom.")]
    [Range(0f, 1f)] public float dustHazeAlphaMul = 0.4f;

    [Header("Legibility: hardness grain (carve resistance, read as core grain)")]
    [Tooltip("Show carve resistance as core grain: hard dust packed (denser, finer core), soft dust loose. " +
             "Own axis — never touches hue/brightness, which mean star readiness.")]
    public bool hardnessGrainEnabled = true;
    [Tooltip("Core emission at resistance 0 (filler, soft roles), relative to the core's normal rate.")]
    [Range(0f, 2f)] public float coreSoftEmissionMul = 0.45f;
    [Tooltip("Core emission at resistance 1, relative to the core's normal rate.")]
    [Range(0f, 3f)] public float coreHardEmissionMul = 1.6f;
    [Tooltip("Core particle size at resistance 1, relative to dustCoreParticleSize. Kept ≤ 1 so hard walls " +
             "don't creep into corridors.")]
    [Range(0.3f, 1f)] public float coreHardSizeMul = 0.8f;

    [Header("Legibility: tints")]
    public Color mazeTint = new Color(0.7f, 0.7f, 0.7f, 0.25f);
    [Tooltip("Distinct darker gray for cells deliberately filled with permanent generic MusicalRole.None dust (exact-count mode's leftover territory) — visually distinguishes 'permanent filler, never regrows this motif' cells from ordinary quick-regrowing gray dust (mazeTint), from the moment the maze spawns.")]
    public Color genericFillTint = new Color(0.35f, 0.35f, 0.35f, 0.25f);
    [Tooltip("THE colour of uncarveable dust with no musical role — dust that won't budge: the " +
             "path-choice interstitial walls, resealed losing tunnels, and the record vault's shell " +
             "(until a ring tints it). Change it here and all of them follow. Kept off near-black on " +
             "purpose: dust is particle-only, and a near-black startColor read as invisible under the " +
             "particle material's blend mode.")]
    [FormerlySerializedAs("solidDustTint")]
    public Color inertBlockTint = new Color(0.28f, 0.25f, 0.32f, 1f);
    [Tooltip("Cosmetic only — never affects Role/targeting/star-arming, only pre-carve display color. " +
             "When false (default), a motif's dust shows a darkened preview of its secret role color " +
             "immediately instead of flat mazeTint gray; carving still reveals the full color as today. " +
             "When true, restores the original fully-hidden flat-gray look.")]
    public bool hideDustColorAtSpawn = false;
    [Range(0f, 1f), Tooltip("How far the darkened spawn-time preview color blends toward black. " +
             "Only used when hideDustColorAtSpawn is false.")]
    public float hiddenRoleColorDarken01 = 0.55f;

    [Header("Visual: cell look")]
    [Tooltip("Sprite footprint relative to one grid cell. >1.0 = overlap with neighbours, blending the grid into a dustier cloud.")]
    [Range(0.8f, 1.6f)] public float dustFootprintMul = 1.4f;
    [Tooltip("Visual grow-in duration per cell when spawning a maze hex.")]
    public float hexGrowInSeconds = 0.45f;
    [Tooltip("Visual scale multiplier on the gravity void prefab when it spawns. Detection radius is VehicleConfig.voidProbeRadiusWorld.")]
    public float gravityVoidScale = 1f;

    [Header("Visual: zap clear (collider is off at once; nothing regrows from this)")]
    [Tooltip("Visual fade duration when a star zap clears a dust cell.")]
    public float zapFadeSeconds = 1.5f;
    [Tooltip("Sprite scale-out duration when a star drain clears a cell. Shorter = punchier.")]
    [Min(0.01f)] public float zapScaleOutSeconds = 0.12f;

    [Header("Visual: tint diffusion")]
    [Tooltip("If enabled, recently modified cells gradually blend toward their neighbours.")]
    public bool enableTintDiffusion = true;
    [Tooltip("Seconds between diffusion passes. Lower = smoother but more CPU.")]
    [Range(0.02f, 0.5f)] public float tintDiffusionInterval = 0.12f;
    [Tooltip("Max cells processed per diffusion pass.")]
    [Range(16, 2048)] public int tintDiffusionMaxCellsPerTick = 256;
    [Tooltip("Neighbourhood radius for diffusion averaging (1 = 8-neighbourhood).")]
    [Range(0, 3)] public int tintDiffusionRadius = 1;
    [Tooltip("How strongly each pass nudges a cell toward the neighbourhood average.")]
    [Range(0f, 1f)] public float tintDiffusionStrength = 0.12f;
    [Tooltip("When a cell changes materially due to diffusion, enqueue its immediate neighbours.")]
    public bool tintDiffusionPropagateOnChange = true;
    [Tooltip("Minimum per-channel delta required to apply a diffusion step.")]
    [Range(0f, 0.05f)] public float tintDiffusionMinDelta = 0.0025f;
    [Tooltip("How far out to mark cells dirty when a tint-affecting event occurs.")]
    [Range(0, 3)] public int tintDirtyMarkRadius = 1;

    [Header("Visual: maze rainbow pulse (when a wisp is consumed)")]
    [Tooltip("Seconds the whole maze rainbow-pulses for when this wisp is consumed.")]
    [Min(0f)] public float mazePulseSeconds = 1.2f;
    [Tooltip("How many full rainbow hue cycles per second during the pulse.")]
    [Min(0f)] public float mazePulseHueCyclesPerSecond = 0.8f;
    [Range(0f, 1f)] public float mazePulseSaturation = 0.85f;
    [Range(0f, 1f)] public float mazePulseValue = 1f;
}
