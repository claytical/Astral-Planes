using UnityEngine;

// Versus end-of-match choices (MatchResultsPanel's menu): Retry the same motif, pick a New Motif
// in the carousel, or Main Menu (QuitToSelection). Retry and New Motif keep the joined players,
// their ships, colours, groove styles and the Versus mode, and skip join, ship select and the
// control sandbox: the track setup goes straight to the record hold and the motif.
public partial class GameFlowManager
{
    /// <summary>Retry: the motif this match started on, same players and ships.</summary>
    public void RetryVersusMotif()
    {
        PrepareRematch();
        if (!VersusRematch.RequestCapturedStart())
            Debug.LogWarning("[GFM] Rematch: no captured start motif; the track setup will resolve its default start.");
        LaunchRematch();
    }

    /// <summary>New Motif: Main with the players kept; MainMenu opens the carousel directly.</summary>
    public void VersusNewMotif()
    {
        PrepareRematch();
        VersusRematch.PendingCarousel = true;
        foreach (var lp in SessionState.Players)
            if (lp != null) lp.SetRematchInputActive(false);
        StartCoroutine(SceneFlow.TransitionToScene("Main"));
    }

    /// <summary>The carousel confirmed a motif (it already set PhaseLibraryStartConfig).</summary>
    public void BeginRematchFromCarousel()
    {
        VersusRematch.PendingCarousel = false;
        LaunchRematch();
    }

    /// <summary>Back out of the rematch carousel: the players leave, as after Main Menu.</summary>
    public void CancelRematchToTitle()
    {
        VersusRematch.PendingCarousel = false;
        StartCoroutine(SessionState.DestroyPlayersForSelection());
        Hangar.Instance?.ResetForNewSession();
        StartIntent.Clear();
    }

    private void PrepareRematch()
    {
        // Same order as QuitToSelection: stop every session coroutine before the refs go.
        AbortSessionCoroutines();
        Wisp.FadeOutActiveBridgeSamples(0.25f);
        if (ModalMenu.IsOpen) ModalMenu.Close();
        SceneFlow.ResetForRematch();
        PhaseLibraryStartConfig.Consume();

        // Survival marked lost ships as used for the session; every player gets theirs back.
        var hangar = Hangar.Instance;
        if (hangar != null) hangar.ResetForNewSession();

        foreach (var lp in SessionState.Players)
        {
            if (lp == null) continue;
            lp.PrepareForRematch();
            if (hangar != null && lp.PlayerVehiclePrefab != null) hangar.MarkPlaneInUse(lp.PlayerVehiclePrefab, true);
        }
        Debug.Log($"[GFM] Relaunching the run: {SessionState.Players.Count} player(s) kept, mode {SessionState.Mode}");
    }

    private void LaunchRematch()
    {
        foreach (var lp in SessionState.Players)
            if (lp != null) lp.SetRematchInputActive(true);
        RunControlSandbox = false;
        SandboxActive = false;
        SessionGenome.BootNewSessionSeed((int)Random.Range(0, 1000f));
        StartCoroutine(SceneFlow.TransitionToGeneratedTrackThroughBlack());
    }
}
