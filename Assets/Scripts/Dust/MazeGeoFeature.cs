using UnityEngine;

// What each feature ACTUALLY produces (ROLE_SHAPE_AUDIT.md F2). Territories are a straight-line
// nearest-seed (Voronoi) split of the maze pattern's solid cells — distance ignores walls, so a
// territory can span corridors and come out as several fragments. Names kept (serialized enum).
public enum MazeGeoFeature
{
    Continent,    // 1 seed, no radius cap: one unconstrained Voronoi region (big, roughly one blob)
    Island,       // 1 seed + radius cap (radiusCells): a small disc; cells past the radius go to other roles
    Archipelago,  // seedCount seeds (2–8) + radius cap: several separate discs of the same role
    Ridge,        // 2 seeds at the two ENDS of the maze's long axis: two end caps, not a continuous strip
    Glade,        // Continent with gladeCount discs punched out and handed to the softest OTHER role
    Rings,        // 1 seed per role, placed by angle around the star: a pie WEDGE, not a concentric band
}

[System.Serializable]
public class MazeRoleGeoConfig
{
    public MusicalRole role;
    public MazeGeoFeature feature = MazeGeoFeature.Continent;

    [Min(2), UnityEngine.Tooltip("Archipelago: number of island clusters (clamped 2–8).")]
    public int seedCount = 2;

    [Min(1f), UnityEngine.Tooltip("Island/Archipelago: max cluster radius in cells. Cells farther than this from their seed are reassigned. " +
        "LegacyVoronoi only — under BudgetedConnected the role's cell budget sets its size.")]
    public float radiusCells = 6f;

    [Min(1f), UnityEngine.Tooltip("Glade: radius of each punch-out clearing in cells.")]
    public float gladeRadius = 3f;

    [Min(1), UnityEngine.Tooltip("Glade: number of punch-out clearings.")]
    public int gladeCount = 2;

    [UnityEngine.Tooltip("If true, this role's territory size is computed directly from its average note count for this motif instead of the relative density-weight formula. Roles NOT flagged this way get no territory at all in a motif where at least one role uses this — their would-be cells become generic MusicalRole.None dust instead.")]
    public bool useExactNoteCount = false;

    [Min(0f), UnityEngine.Tooltip("Exact-count mode only: cellCount = round(avgNoteCount * this).")]
    public float notesToCellsMultiplier = 1f;

    [Min(0), UnityEngine.Tooltip("Exact-count mode only: this role claims up to this many cells FIRST, before any " +
        "exact-count role's density-driven notesToCellsMultiplier claim runs — guarantees a real minimum footprint " +
        "regardless of claim order or how small this role's own note-density claim would otherwise be. 0 (default) " +
        "disables the floor.")]
    public int minCellCount = 0;

    [Range(0f, 1f), UnityEngine.Tooltip("Exact-count mode only: once this role's claimed territory covers at least " +
        "centerBiasMinDensity01 of the maze, seed placement is restricted to the innermost this-fraction " +
        "of unclaimed cells (by distance to the maze's bounding-box center) instead of the default farthest-" +
        "point-from-star search. 0 (default) disables center bias.")]
    public float centerBiasFraction01 = 0f;

    [Range(0f, 1f), UnityEngine.Tooltip("Exact-count mode only: minimum claimed-territory fraction (targetCount / total " +
        "maze cells) required before centerBiasFraction01 takes effect.")]
    public float centerBiasMinDensity01 = 0.35f;
}
