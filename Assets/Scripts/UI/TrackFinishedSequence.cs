using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// TrackFinished scene: plays this session's completed records back on the carousel's orbits
/// (PhaseLibraryCarousel.PlaySession), then returns to the main menu by itself. A button press
/// returns early through LocalPlayer (Restart / OnQuit), as before.
/// </summary>
public class TrackFinishedSequence : MonoBehaviour
{
    [Tooltip("The scene's carousel, with Session Replay on.")]
    [SerializeField] private PhaseLibraryCarousel carousel;

    [Tooltip("Living Score publish-consent panel — shown once, until the player has decided.")]
    [SerializeField] private GameObject livingScorePanel;

    [Tooltip("Seconds before returning to the main menu when the session completed no motifs.")]
    [SerializeField, Min(0f)] private float emptySessionSeconds = 6f;

    [Tooltip("With no completed motifs, seconds before asking whether to keep a handicap raised during the run.")]
    [SerializeField, Min(0f)] private float emptySessionPromptSeconds = 1.5f;

    private IEnumerator Start()
    {
        // This session's motifs in the order they were played, not the saved history
        // (that's the main menu carousel's job).
        IReadOnlyList<MotifSnapshot> records = GameFlowManager.Instance?.BridgeFlow?.MotifSnapshots;
        bool any = records != null && records.Count > 0;

        if (any && livingScorePanel != null && !TelemetryConsent.HasDecided)
            livingScorePanel.SetActive(true);

        yield return null; // the carousel's own Start has run

        float started = Time.unscaledTime;
        if (any && carousel != null) yield return carousel.PlaySession(records);

        // Nothing played (or nothing could): leave the closing text up for a moment.
        float minSeconds = !any && RunHandicap.HasUnsavedChange ? emptySessionPromptSeconds : emptySessionSeconds;
        while (Time.unscaledTime - started < minSeconds) yield return null;

        // Never leave from under an open prompt.
        while (LivingScorePanel.ShouldSuppressConfirm || ModalMenu.ShouldSuppressInput) yield return null;

        // Out-of-fuel refills raised the handicap this run: keep it as the setting? (A button press
        // that leaves early asks the same thing through LocalPlayer.)
        if (RunHandicap.PromptToKeep())
            while (ModalMenu.ShouldSuppressInput) yield return null;

        if (GameFlowManager.Instance != null) GameFlowManager.Instance.FadeOutToMainMenu();
    }
}
