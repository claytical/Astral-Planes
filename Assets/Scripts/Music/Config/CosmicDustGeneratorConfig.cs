using UnityEngine.Serialization;
using UnityEngine;

/// <summary>
/// Gameplay side of the dust field: collision clearance, regrowth and its veto, gravity-void rings,
/// filler resistance, role territory, topology, motif density normalization and the void density
/// throttle. How dust looks (core/haze, hardness grain, tints, zap fade, tint diffusion) lives on
/// CosmicDustLookConfig.
/// </summary>
[CreateAssetMenu(fileName = "CosmicDustGeneratorConfig", menuName = "Astral Planes/Dust & Maze/Cosmic Dust Generator Config")]
public class CosmicDustGeneratorConfig : ScriptableObject
{
    [Header("Grid & Collision")]
    [Tooltip("World-units clearance inside each cell (collider size). 0 = watertight. (Also drives the look.)")]
    public float cellClearanceWorld = 0f;

    [Header("Spawn")]
    [Tooltip("Frame budget for initial maze spawn (milliseconds). Tune for target hardware.")]
    public float maxSpawnMillisPerFrame = 1.2f;

    [Header("Regrowth")]
    [Tooltip("Seconds a cleared cell waits before regrowing. One constant for every role, cell and clear source " +
             "(per-role / per-maze / density-eased delays removed 2026-11-25 — docs/audits/DUST_LIFECYCLE_AUDIT.md).")]
    [Min(0f)] public float regrowDelaySeconds = 3f;
    [Tooltip("Carved role dust regrows (with a flower: Star food) only while that role's Stars still need food. Carves beyond that stay open " +
             "for the motif, so where you carve reshapes the maze for good (playtest 12-12). Off = every carved role cell regrows. No live Star for the role = regrows.")]
    public bool regrowOnlyWhatStarsNeed = true;
    [Min(0), Tooltip("Flowers allowed beyond the Stars' remaining zaps (some flowers end up out of a vine's reach).")]
    public int foodRegrowSurplus = 2;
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

    // Everything about the gravity void except the vehicle side (VehicleConfig → "Gravity Void
    // Detection", "Gravity Void Refuel", and voidEjectExitSpeedMultiplier under Recovery).
    // Density easing of new rings: "Regrow Density Easing" below.
    [Min(1), Tooltip("Width (grid cells) of each concentric ring the gravity void imprints into the dust as it expands.")]
    public int voidRingWidthCells = 1;
    [Tooltip("Seconds between gravity void imprint ticks (how fast the void's rings spread through the dust).")]
    public float gravityVoidImprintTickSeconds = 0.05f;
    [Tooltip("Sprite scale-in and tint fade duration for gravity void dust. The collider waits for it. (Also drives the look.)")]
    [Range(0.1f, 2f)] public float voidDustGrowInSeconds = 0.40f;
    [Tooltip("Fraction of a ring burst's growInSeconds spent rippling outward from the inner edge before each cell starts its own grow-in tween. 0 = old synchronous pop. Delays when each cell turns solid. (Also drives the look.)")]
    [Range(0f, 0.6f)] public float voidRingRippleFraction = 0.35f;

    [Header("Cell Animation Timing")]
    [Tooltip("Per-cell grow/shrink/fade durations for regrow and vehicle-carve clears. " +
             "(Was the separate DustVisualTimingSettings asset.) clearFadeOutSeconds is also the vehicle carve fade, which sets how long a cell stays Clearing and drains speed. (Also drives the look.)")]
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

    // Each role gets a cell budget, then grows connected through maze cells (TerritoryPlanner).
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
    [Tooltip("Log [MAZE:TERRITORY] shape metrics and harvest supply for every motif maze build. Independent of VerboseLogging.")]
    public bool logTerritoryComparison = false;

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

    [Header("Gravity Void Density Throttle")]
    [Tooltip("Solid fraction at which new Gravity Void growth rings start halving.")]
    [Range(0f, 1f)] public float densityThrottleHalfAt = 0.5f;
    [Tooltip("Solid fraction at which new Gravity Void growth rings are skipped entirely.")]
    [Range(0f, 1f)] public float densityThrottleSkipAt = 0.8f;
}
