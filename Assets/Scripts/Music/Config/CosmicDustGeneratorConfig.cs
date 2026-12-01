using UnityEngine.Serialization;
using UnityEngine;

[CreateAssetMenu(fileName = "CosmicDustGeneratorConfig", menuName = "Astral Planes/Dust & Maze/Cosmic Dust Generator Config")]
public class CosmicDustGeneratorConfig : ScriptableObject
{
    [Header("Grid & Collision")]
    [Tooltip("World-units clearance inside each cell. 0 = watertight.")]
    public float cellClearanceWorld = 0f;
    [Tooltip("Sprite footprint relative to one grid cell. >1.0 = overlap with neighbours, blending the grid into a dustier cloud.")]
    [Range(0.8f, 1.6f)] public float dustFootprintMul = 1.4f;

    [Header("Core / Haze (open-vs-closed legibility)")]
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

    [Header("Spawn")]
    [Tooltip("Frame budget for initial maze spawn (milliseconds). Tune for target hardware.")]
    public float maxSpawnMillisPerFrame = 1.2f;
    [Tooltip("Visual grow-in duration per cell when spawning a maze hex.")]
    public float hexGrowInSeconds = 0.45f;

    [Header("Regrowth")]
    [Tooltip("Seconds a cleared cell waits before regrowing. One constant for every role, cell and clear source " +
             "(per-role / per-maze / density-eased delays removed 2026-11-25 — DUST_LIFECYCLE_AUDIT.md).")]
    [Min(0f)] public float regrowDelaySeconds = 3f;
    [Tooltip("Max cells that transition from PendingRegrow to Solid per drum step.")]
    public int regrowCellsPerStep = 1;
    [Tooltip("Seconds after a cell becomes visible before its collider re-enables.")]
    public float regrowColliderEnableDelaySeconds = 0.20f;

    [Header("Regrow Veto (Vehicle Overlap)")]
    [Tooltip("Delay before retrying a vetoed regrow cell.")]
    public float regrowVetoRetryDelaySeconds = 0.5f;
    [Tooltip("Overlap box size as a fraction of cell world size.")]
    [Range(0.25f, 1.25f)] public float regrowVetoBoxMul = 0.85f;
    public int regrowVetoMaxHits = 8;

    [Header("Gravity Void")]
    // Everything about the gravity void except the vehicle side (VehicleConfig → "Gravity Void
    // Detection", "Gravity Void Refuel", and voidEjectExitSpeedMultiplier under Recovery).
    // Density easing of new rings: "Regrow Density Easing" below.
    [Tooltip("Visual scale multiplier on the gravity void prefab when it spawns. Detection radius is VehicleConfig.voidProbeRadiusWorld.")]
    public float gravityVoidScale = 1f;
    [Min(1), Tooltip("Width (grid cells) of each concentric ring the gravity void imprints into the dust as it expands.")]
    public int voidRingWidthCells = 1;
    [Tooltip("Seconds between gravity void imprint ticks (how fast the void's rings spread through the dust).")]
    public float gravityVoidImprintTickSeconds = 0.05f;
    [Tooltip("Sprite scale-in and tint fade duration for gravity void dust.")]
    [Range(0.1f, 2f)] public float voidDustGrowInSeconds = 0.40f;
    [Tooltip("Fraction of a ring burst's growInSeconds spent rippling outward from the inner edge before each cell starts its own grow-in tween. 0 = old synchronous pop.")]
    [Range(0f, 0.6f)] public float voidRingRippleFraction = 0.35f;

    [Header("Zap Clear")]
    [Tooltip("Visual fade duration when a star zap clears a dust cell.")]
    public float zapFadeSeconds = 1.5f;
    [Tooltip("Sprite scale-out duration when a star drain clears a cell. Shorter = punchier.")]
    [Min(0.01f)] public float zapScaleOutSeconds = 0.12f;

    [Header("Commit Tightening")]

    [Header("Cell Animation Timing")]
    [Tooltip("Per-cell grow/shrink/fade durations for regrow and vehicle-carve clears. " +
             "(Was the separate DustVisualTimingSettings asset.)")]
    public DustVisualTimings dustTimings = DustVisualTimings.Default;

    [Header("Generic Fill Resistance")]
    [Range(0f, 1f), Tooltip("Baseline carve resistance for MusicalRole.None dust, baked into the " +
        "imprint at spawn/regrow time instead of the previous hardcoded 0. Default 0 reproduces " +
        "current behavior (instant carve).")]
    public float noneCarveResistance01 = 0f;
    [Range(0f, 1f), Tooltip("Baseline drain resistance for MusicalRole.None dust. Default 0 reproduces current behavior.")]
    public float noneDrainResistance01 = 0f;
    [Min(1), Tooltip("Baseline max energy units for MusicalRole.None dust. Default 1 reproduces current behavior.")]
    public int noneMaxEnergyUnits = 1;

    [Header("Visual")]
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

    [Header("Role Territory (ROLE_SHAPE_AUDIT.md F3/F8/F11)")]
    [Tooltip("Strategy used when a motif's territoryStrategy is Default. LegacyVoronoi = straight-line nearest-seed split " +
             "(pre-2026-11-30). BudgetedConnected = each role gets a cell budget, then grows connected through maze cells.")]
    public TerritoryStrategy defaultTerritoryStrategy = TerritoryStrategy.LegacyVoronoi;
    [Tooltip("A/B switch: anything but Default overrides every motif's territory strategy.")]
    public TerritoryStrategy forceTerritoryStrategy = TerritoryStrategy.Default;
    [Tooltip("Filler placement when a motif's fillerPlacement is Default. OutsideCores = filler picked after role assignment, " +
             "weighted toward territory seams so wall cores stay solid. Random = the old up-front stipple.")]
    public FillerPlacement defaultFillerPlacement = FillerPlacement.OutsideCores;
    [Range(0f, 1f), Tooltip("BudgetedConnected density share: the sparsest role's weight relative to the busiest (1 = equal shares).")]
    public float densityShareFloor01 = 0.35f;
    [Min(0f), Tooltip("BudgetedConnected density mode: each role's territory is at least its largest bin's note count × this, " +
             "so it can always grow enough flowers for a harvest and still leave a wall. Taken from roles above their floor. 0 = off.")]
    public float harvestCellsPerNote = 3f;
    [Tooltip("BudgetedConnected: the role with the largest cell budget grows its whole territory before the others start, " +
             "so it forms solid regions instead of being boxed into fragments. Off = all roles take turns by fill ratio.")]
    public bool growLargestBudgetFirst = true;
    [Min(1f), Tooltip("BudgetedConnected Ridge growth: cost of a step across the maze's long axis (along = 1). Higher = thinner spine.")]
    public float ridgeCrossAxisCost = 3f;
    [Min(0f), Tooltip("BudgetedConnected Rings growth: extra cost per radian away from the seed's bearing around the star. Higher = narrower, cleaner wedges.")]
    public float ringAngularCost = 4f;
    [Min(0.25f), Tooltip("OutsideCores filler: weight = exp(-depth / this). Smaller = filler hugs seams more tightly.")]
    public float fillerCoreDepthCells = 2f;
    [Tooltip("Log [MAZE:TERRITORY] metrics for every motif maze build, and also run the other territory strategy on the same maze (never applied) as a SHADOW line. Independent of VerboseLogging.")]
    public bool logTerritoryComparison = true;

    [Header("Topology")]
    [Tooltip("When enabled, the dust grid wraps toroidally — cells at one edge connect to the opposite edge.")]
    public bool toroidal = false;

    [Header("Motif Density Normalization")]
    [Tooltip("Average notes-per-bin per active voice at/below which a motif reads as fully sparse (busyness01=0). Reference scale, not per-motif authoring.")]
    public float minNotesPerBinPerVoice = 2f;
    [Tooltip("Average notes-per-bin per active voice at/above which a motif's busyness01 saturates to 1.")]
    public float maxNotesPerBinPerVoice = 16f;
    [Tooltip("Motif bpm at/below which drum-tempo busyness reads as 0. Reference scale, not per-motif authoring.")]
    public float minBpmForDensity = 80f;
    [Tooltip("Motif bpm at/above which drum-tempo busyness saturates to 1.")]
    public float maxBpmForDensity = 160f;
    [Tooltip("Weight of note-density busyness in the final MotifBusyness01 blend. Paired with bpmDensityWeight; both normalize internally so they need not sum to 1.")]
    public float noteDensityWeight = 1f;
    [Tooltip("Weight of drum-tempo (MotifProfile.bpm) busyness in the final MotifBusyness01 blend. 0 = current behavior (note-density only).")]
    public float bpmDensityWeight = 0f;

    [Header("Tint Diffusion")]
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

    [Header("Gravity Void Density Throttle")]
    [Tooltip("Solid fraction at which new Gravity Void growth rings start halving.")]
    [Range(0f, 1f)] public float densityThrottleHalfAt = 0.5f;
    [Tooltip("Solid fraction at which new Gravity Void growth rings are skipped entirely.")]
    [Range(0f, 1f)] public float densityThrottleSkipAt = 0.8f;
}
