using UnityEngine;

/// <summary>
/// Scales each MazePatternConfig knob around its authored value by MazeTopologyService.Context.
/// Busyness01 (motif-wide note density, see MotifNoteDensityAnalyzer). Every multiplier passes
/// through Around(), so each knob is exactly its authored value at busyness01=0.5 (Context's
/// default) and reaches its sparse/busy endpoint at 0 / 1. (Before 2026-12-08 a plain Lerp left
/// box size ×1.025 and ring thickness ×1.05 at 0.5.) One exception: TunnelsCorridorWidth keeps its
/// plain Lerp (×0.95 at 0.5) — see the note there. Never mutates the MazePatternConfig instance passed
/// in — config assets are shared across multiple motifs.
/// </summary>
public static class MazeDensityModulation
{
    /// <summary>Multiplier that is <paramref name="sparseMul"/> at busyness 0, exactly 1 at 0.5,
    /// and <paramref name="busyMul"/> at 1, linear on each half.</summary>
    public static float Around(float sparseMul, float busyMul, float busyness01)
    {
        float b = Mathf.Clamp01(busyness01);
        return b <= 0.5f ? Mathf.Lerp(sparseMul, 1f, b * 2f) : Mathf.Lerp(1f, busyMul, (b - 0.5f) * 2f);
    }

    // Multiplicative (not additive) so a sparse motif can genuinely escape an authored baseline
    // that's already extreme (e.g. 0.829) instead of only ever nudging by a flat +/-0.15 — see
    // the "CellularAutomata's density lever was too weak" plan addendum.
    public static float CellularAutomataFillChance(float authored, float busyness01) =>
        Mathf.Clamp01(authored * Around(0.3f, 1.7f, busyness01));

    // BuildCA's survive-on-[2,4]/born-on-3 rule is homeostatic: an initial fill above ~0.66
    // (hex grid, 6 neighbors/cell) puts average neighbor count above the survive-4 ceiling, so
    // the first iteration culls it back toward the rule's natural stable density regardless of
    // exactly how high the seed was. Iterations is a second, independent lever — fewer iterations
    // means the seed noise never gets the chance to homeostatically re-densify.
    public static int CellularAutomataIterations(int authored, float busyness01) =>
        Mathf.Clamp(Mathf.RoundToInt(authored * Around(0.4f, 1.6f, busyness01)), 1, 10);

    public static int RingSpacing(int authored, float busyness01) =>
        Mathf.Max(1, Mathf.RoundToInt(authored * Around(1.3f, 0.7f, busyness01)));

    // Clamped strictly below the (already-modulated) spacing so rings can never merge into full solid.
    public static int RingThickness(int modulatedSpacing, int authoredThickness, float busyness01) =>
        Mathf.Min(
            Mathf.Max(1, Mathf.RoundToInt(authoredThickness * Around(0.8f, 1.3f, busyness01))),
            Mathf.Max(1, modulatedSpacing - 1));

    public static int DrunkenStrokesCount(int authored, float busyness01) =>
        Mathf.Max(1, Mathf.RoundToInt(authored * Around(0.7f, 1.3f, busyness01)));

    // Same multiplicative fix as CellularAutomataFillChance — the additive form left this stuck
    // near the authored baseline for any motif whose dilate value isn't already close to 0.5.
    public static float DrunkenStrokesDilate(float authored, float busyness01) =>
        Mathf.Clamp01(authored * Around(0.3f, 1.7f, busyness01));

    public static int DiagonalLanesStep(int authored, float busyness01) =>
        Mathf.Max(2, Mathf.RoundToInt(authored * Around(1.3f, 0.7f, busyness01)));

    public static int TunnelsCorridorWidth(int authored, float busyness01) =>
        // Deliberate exception to Around(): Tunnels keeps its original plain Lerp (×0.95 at 0.5).
        // Corridor width interacts with BuildPacManTunnels' evenly-spread room anchors, so one cell
        // of width can change the whole room lattice (Boulevards at busyness 0.15: 5 wide → 6×3
        // rooms; 6 wide → 5×2 rooms around a ~6-cell solid band). Kept so shipped Tunnels mazes
        // stay as designed (2026-12-08).
        Mathf.Max(1, Mathf.RoundToInt(authored * Mathf.Lerp(1.15f, 0.75f, busyness01)));

    // Keeps the modulated width <= step, applied to locals only — the authored asset's fields
    // are never written (BuildPacManTunnels further floors step at width + 1).
    public static int TunnelsCorridorStep(int authoredStep, int modulatedWidth) =>
        modulatedWidth > authoredStep ? modulatedWidth : authoredStep;

    // BuildClearBoxes' boxes are holes punched into an otherwise-solid field, so busier motifs
    // get FEWER/SMALLER boxes (less open space), inverted from every other pattern's direction.
    public static int ClearBoxesCount(int authored, float busyness01) =>
        Mathf.Max(1, Mathf.RoundToInt(authored * Around(1.3f, 0.7f, busyness01)));

    public static int ClearBoxesWidth(int authored, float busyness01) =>
        Mathf.Max(1, Mathf.RoundToInt(authored * Around(1.25f, 0.8f, busyness01)));

    public static int ClearBoxesHeight(int authored, float busyness01) =>
        Mathf.Max(1, Mathf.RoundToInt(authored * Around(1.25f, 0.8f, busyness01)));
}
