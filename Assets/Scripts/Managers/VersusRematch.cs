using UnityEngine;

/// <summary>
/// Versus rematch state (the end-of-match Retry / New Motif / Main Menu menu, MatchResultsPanel).
///   - The motif the match started on, captured by SceneFlowCoordinator's track setup, so Retry
///     can request it again (Survival restarts from its first motif).
///   - <see cref="PendingCarousel"/>: New Motif loaded Main with the players kept alive. MainMenu
///     opens the motif carousel straight away, and the carousel's confirm goes back into the
///     game (GameFlowManager.BeginRematchFromCarousel) instead of join / ship select.
/// </summary>
public static class VersusRematch
{
    public static bool   HasStart        { get; private set; }
    public static string StartPhaseId    { get; private set; }
    public static int    StartPhaseIndex { get; private set; }
    public static int    StartMotifIndex { get; private set; }
    public static string StartMotifId    { get; private set; }

    public static bool PendingCarousel { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        HasStart = false;
        StartPhaseId = StartMotifId = null;
        StartPhaseIndex = StartMotifIndex = -1;
        PendingCarousel = false;
    }

    public static void CaptureStart(string phaseId, int phaseIndex, int motifIndex, string motifId)
    {
        StartPhaseId = phaseId;
        StartPhaseIndex = phaseIndex;
        StartMotifIndex = motifIndex;
        StartMotifId = motifId;
        HasStart = !string.IsNullOrEmpty(motifId) && phaseIndex >= 0;
    }

    /// <summary>Queues the captured motif as the next track setup's start. False if none was captured.</summary>
    public static bool RequestCapturedStart()
    {
        if (!HasStart) return false;
        PhaseLibraryStartConfig.RequestStart(StartPhaseId, StartPhaseIndex, StartMotifIndex, StartMotifId);
        return true;
    }
}
