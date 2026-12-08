using System.Collections.Generic;

/// <summary>
/// Null-safe lookups for the run's scene objects, which GameFlowManager holds. Use these instead of
/// <c>GameFlowManager.Instance != null ? GameFlowManager.Instance.x : null</c> or a cached
/// <c>_gfm</c>. Each one returns null when there is no GameFlowManager (menus, carousel, editor tools).
/// Flow actions (QuitToSelection, RegisterPlayer, …) stay on GameFlowManager.Instance.
/// (docs/audits/COMPLEXITY_AUDIT.md T2-1. Named GameRefs, not Run, because several classes have a Run() method.)
/// </summary>
public static class GameRefs
{
    /// <summary>The GameFlowManager, or null (Unity-null aware).</summary>
    public static GameFlowManager Flow
    {
        get { var g = GameFlowManager.Instance; return g != null ? g : null; }
    }

    public static DrumTrack                 Drums      { get { var g = Flow; return g != null ? g.activeDrumTrack : null; } }
    public static CosmicDustGenerator       Dust       { get { var g = Flow; return g != null ? g.dustGenerator : null; } }
    public static PhaseTransitionManager    Phases     { get { var g = Flow; return g != null ? g.phaseTransitionManager : null; } }
    public static InstrumentTrackController Tracks     { get { var g = Flow; return g != null ? g.controller : null; } }
    public static NoteVisualizer            NoteViz    { get { var g = Flow; return g != null ? g.noteViz : null; } }
    public static HarmonyDirector           Harmony    { get { var g = Flow; return g != null ? g.harmony : null; } }
    public static SpawnGrid                 SpawnGrid  { get { var g = Flow; return g != null ? g.spawnGrid : null; } }
    public static SessionStateCoordinator   Session    { get { var g = Flow; return g != null ? g.SessionState : null; } }
    public static MotifRingGlyphApplicator  RingGlyphs { get { var g = Flow; return g != null ? g.GetMotifRingGlyphApplicator() : null; } }

    /// <summary>Live vehicles; null when there is no run.</summary>
    public static IReadOnlyList<Vehicle>     Vehicles   { get { var g = Flow; return g != null ? g.GetVehicles() : null; } }
    public static List<LocalPlayer>          Players    { get { var g = Flow; return g != null ? g.localPlayers : null; } }

    /// <summary>The current motif, or null.</summary>
    public static MotifProfile CurrentMotif { get { var p = Phases; return p != null ? p.currentMotif : null; } }
}
