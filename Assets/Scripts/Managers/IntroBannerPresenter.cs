using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// On-screen text around a run: the full Intro Screen at session start, the mid-session motif-name
/// banner, and the top-right "Feedback Message" caption. Coroutines run on GameFlowManager.
/// Moved out of SceneFlowCoordinator (docs/audits/COMPLEXITY_AUDIT.md T2-7).
/// </summary>
public sealed class IntroBannerPresenter
{
    private const float IntroFadeInDuration  = 1.0f;
    private const float IntroHoldDuration    = 2.0f;
    private const float IntroFadeOutDuration = 0.8f;

    private readonly GameFlowManager _gameFlow;
    private Coroutine _motifBannerRoutine;
    private Coroutine _feedbackRoutine;
    private readonly List<GameObject> _bannerHidden = new();

    public IntroBannerPresenter(GameFlowManager gameFlow) => _gameFlow = gameFlow;

    /// <summary>The Feedback Message panel is authored visible with placeholder text; it only shows for a caption.</summary>
    public void HideFeedbackPanel()
    {
        var panel = FindFeedbackPanel();
        if (panel != null) panel.SetActive(false);
    }

    /// <summary>Forget routines GameFlowManager has just stopped (session abort).</summary>
    public void ResetAfterAbortedFlows()
    {
        _motifBannerRoutine = null;
        _feedbackRoutine = null;
    }

    public IEnumerator PlayIntroScreenSequenceAsync()
    {
        var introGo = FindIntroScreen();
        if (introGo == null)
        {
            Debug.LogWarning("[SceneFlow] 'Intro Screen' not found — skipping intro sequence.");
            yield break;
        }

        ApplyCurrentMotifName(introGo);
        yield return FadeIntroScreen(introGo, motifNameOnly: false);
    }

    /// <summary>
    /// Mid-session motif start: fades the Intro Screen's "Motif Name" text in with the new
    /// motif's name, holds, and fades it out. Other Intro Screen children stay hidden so only
    /// the name shows over gameplay. Not yielded by callers; a newer banner cancels an older one.
    /// </summary>
    public Coroutine ShowMotifNameBanner()
    {
        // Tutorial motif: no name/phase banner. It only shows at the start and fights the
        // record-zoom animation that plays then.
        if (IsTutorialMotif()) return null;
        var introGo = FindIntroScreen();
        if (introGo == null) return null;
        if (ApplyCurrentMotifName(introGo) == null) return null;
        return StartBanner(introGo);
    }

    /// <summary>Header line of the caption shown as the collected record shrinks away.</summary>
    public const string LibraryCaptionHeader = "Discography Updated";

    /// <summary>"{0}" is the phase name, "{1}" the motif name. Shown as the collected record shrinks away.</summary>
    public const string LibraryCaptionFormat = LibraryCaptionHeader + "\n{0}: {1}";

    /// <summary>
    /// Shows <paramref name="text"/> in the top-right "Feedback Message" panel (progress messages),
    /// fading in, holding and fading out. A newer caption cancels an older one; independent of the
    /// motif-name banner. Not yielded by callers.
    /// </summary>
    public Coroutine ShowCaption(string text)
    {
        var panel = FindFeedbackPanel();
        if (panel == null)
        {
            Debug.LogWarning("[SceneFlow] 'Feedback Message' panel not found for a caption.");
            return null;
        }
        var label = panel.GetComponentInChildren<TMP_Text>(includeInactive: true);
        if (label == null)
        {
            Debug.LogWarning("[SceneFlow] No TMP text under 'Feedback Message' for a caption.");
            return null;
        }
        label.text = text;

        // Captions play under a record zoom (the library caption always does), and the zoom's dim
        // covers camera-space UI. Anchors are preserved, so the panel stays top-right.
        CameraZoomDirector.MoveToOverlay(panel.transform as RectTransform);
        if (_feedbackRoutine != null) _gameFlow.StopCoroutine(_feedbackRoutine);
        _feedbackRoutine = _gameFlow.StartCoroutine(FadeFeedbackPanel(panel));
        return _feedbackRoutine;
    }

    private IEnumerator FadeFeedbackPanel(GameObject panel)
    {
        var cg = panel.GetOrAddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        panel.SetActive(true);
        cg.alpha = 0f;

        yield return Tween.Alpha(cg, 1f, IntroFadeInDuration, unscaled: false);
        if (!panel) yield break;

        yield return new WaitForSeconds(IntroHoldDuration);

        yield return Tween.Alpha(cg, 0f, IntroFadeOutDuration, unscaled: false);
        if (!panel) yield break;
        panel.SetActive(false);
        _feedbackRoutine = null;
    }

    private static GameObject FindFeedbackPanel()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var match = root.GetComponentsInChildren<Transform>(includeInactive: true)
                            .FirstOrDefault(t => t.name == "Feedback Message");
            if (match != null) return match.gameObject;
        }
        return null;
    }

    private Coroutine StartBanner(GameObject introGo)
    {
        // Banners can play under a record zoom, and the zoom's dim covers camera-space UI.
        CameraZoomDirector.MoveToOverlay(introGo.transform as RectTransform);
        if (_motifBannerRoutine != null)
        {
            _gameFlow.StopCoroutine(_motifBannerRoutine);
            RestoreBannerHidden();
        }
        _motifBannerRoutine = _gameFlow.StartCoroutine(FadeIntroScreen(introGo, motifNameOnly: true));
        return _motifBannerRoutine;
    }

    private IEnumerator FadeIntroScreen(GameObject introGo, bool motifNameOnly)
    {
        var cg = introGo.GetOrAddComponent<CanvasGroup>();

        // When showing just the name, temporarily hide every Intro Screen child that isn't on
        // the Motif Name branch, restoring their prior active state afterwards.
        var hidden = _bannerHidden;
        hidden.Clear();
        var nameText = FindMotifNameText(introGo);
        if (motifNameOnly && nameText != null)
        {
            foreach (Transform child in introGo.transform)
            {
                if (!child.gameObject.activeSelf) continue;
                if (nameText.transform == child || nameText.transform.IsChildOf(child)) continue;
                child.gameObject.SetActive(false);
                hidden.Add(child.gameObject);
            }
        }
        if (nameText != null) nameText.gameObject.SetActive(true);

        introGo.SetActive(true);
        cg.alpha = 0f;

        yield return Tween.Alpha(cg, 1f, IntroFadeInDuration, unscaled: false);
        if (!introGo) yield break;

        yield return new WaitForSeconds(IntroHoldDuration);

        yield return Tween.Alpha(cg, 0f, IntroFadeOutDuration, unscaled: false);
        if (!introGo) yield break;
        introGo.SetActive(false);

        RestoreBannerHidden();
        if (motifNameOnly) _motifBannerRoutine = null;
    }

    private void RestoreBannerHidden()
    {
        foreach (var go in _bannerHidden)
            if (go) go.SetActive(true);
        _bannerHidden.Clear();
    }

    private static GameObject FindIntroScreen()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var match = root.GetComponentsInChildren<Transform>(includeInactive: true)
                            .FirstOrDefault(t => t.name == "Intro Screen");
            if (match != null) return match.gameObject;
        }
        return null;
    }

    // Prefers a TMP text named "Motif Name"; falls back to the first TMP text under Intro Screen.
    private static TMP_Text FindMotifNameText(GameObject introGo)
    {
        var texts = introGo.GetComponentsInChildren<TMP_Text>(includeInactive: true);
        return texts.FirstOrDefault(t => t.name == "Motif Name") ?? texts.FirstOrDefault();
    }

    private TMP_Text ApplyCurrentMotifName(GameObject introGo)
    {
        var text = FindMotifNameText(introGo);
        if (text == null)
        {
            Debug.LogWarning("[SceneFlow] No 'Motif Name' TMP text under 'Intro Screen'.");
            return null;
        }

        var ptm = _gameFlow.phaseTransitionManager;
        var motif = ptm != null ? ptm.currentMotif : null;
        if (IsTutorialMotif()) text.text = string.Empty; // full intro screen still plays, minus the name
        else if (motif != null)
        {
            string motifName = !string.IsNullOrEmpty(motif.displayName) ? motif.displayName : motif.motifId;
            string phaseName = ptm.CurrentPhaseName;
            if (string.IsNullOrEmpty(phaseName)) phaseName = ptm.CurrentPhaseId;
            text.text = string.IsNullOrEmpty(phaseName) ? motifName : $"{motifName}\n{phaseName}";
        }
        return text;
    }

    // Phase 0 is the tutorial motif (same test Vehicle.Energy / NarratedTutorialController use).
    public bool IsTutorialMotif()
    {
        var ptm = _gameFlow != null ? _gameFlow.phaseTransitionManager : null;
        return ptm != null && ptm.currentMotif != null && ptm.CurrentPhaseIndex == 0;
    }
}
