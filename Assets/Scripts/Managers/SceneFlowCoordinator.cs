using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MidiPlayerTK;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

/// <summary>
/// Ownership: SceneFlowCoordinator may mutate only scene lifecycle concerns
/// (scene transitions, GeneratedTrack setup/teardown, and world rebuild orchestration).
/// </summary>
public sealed class SceneFlowCoordinator
{
    private readonly GameFlowManager _gameFlow;
    private readonly SessionStateCoordinator _session;
    private readonly BridgeCoordinator _bridge;
    private readonly List<Vector2Int> _vehicleCellsScratch = new(8);
    private readonly Dictionary<string, Action> _sceneHandlers;
    private bool _setupInFlight;
    private bool _setupDone;

    private const float IntroFadeInDuration  = 1.0f;
    private const float IntroHoldDuration    = 2.0f;
    private const float IntroFadeOutDuration = 0.8f;

    // Maze staggered-spawn duration — shared so the first-motif record fade-out
    // (concurrent with maze generation) can't drift out of sync with the maze itself.
    private const float MazeSpawnDuration = 1.0f;

    // Fallback if the record hold duration can't be read from RingGlyphConfig (config missing) —
    // the real tunable is RingGlyphConfig.recordHoldDuration, surfaced via BinRingController.GetRecordHoldDuration().
    private const float RecordHoldDurationFallback = 1.5f;

    private CanvasGroup _screenFadeOverlay;
    private Coroutine _motifBannerRoutine;
    private Coroutine _feedbackRoutine;
    private readonly List<GameObject> _bannerHidden = new();

    public SceneFlowCoordinator(GameFlowManager gameFlow, SessionStateCoordinator session, BridgeCoordinator bridge)
    {
        _gameFlow = gameFlow;
        _session = session;
        _bridge = bridge;

        _sceneHandlers = new()
        {
            { "TrackFinished", HandleTrackFinishedSceneSetup },
            { "TrackSelection", HandleTrackSelectionSceneSetup },
        };
    }

    public void BeginGeneratedTrackSetup()
    {
        if (_setupDone || _setupInFlight) return;
        _gameFlow.StartCoroutine(HandleTrackSceneSetupAsync());
    }

    /// <summary>
    /// Called after GameFlowManager stops its coroutines to abort a session mid-flow: clears the
    /// setup guard and any half-finished screen fade / motif banner those coroutines owned.
    /// </summary>
    public void ResetAfterAbortedFlows()
    {
        _setupInFlight = false;
        _motifBannerRoutine = null;
        _feedbackRoutine = null;
        _gameFlow.RunControlSandbox = false;
        GameFlowManager.SandboxActive = false;
        _enteringTrackThroughBlack = false;
        if (_screenFadeOverlay != null)
        {
            _screenFadeOverlay.alpha = 0f;
            _screenFadeOverlay.gameObject.SetActive(false);
        }
    }

    public IEnumerator QuitToSelection()
    {
        if (GameFlowManager.VerboseLogging) Debug.Log($"[GFM] QuitToSelection: destroying players and resetting state (demoMode={_gameFlow.demoMode})");
        yield return _session.DestroyPlayersForSelection();

        _gameFlow.ClearVehicles();
        _gameFlow.ClearActiveTracks();
        _session.ResetForNewRun();

        _gameFlow.phaseTransitionManager = null;
        _gameFlow.activeDrumTrack = null;
        _gameFlow.controller = null;
        _gameFlow.dustGenerator = null;
        _gameFlow.spawnGrid = null;
        _gameFlow.ClearPlayerStatsGrid();

        _setupDone = false;
        _setupInFlight = false;

        yield return _gameFlow.StartCoroutine(TransitionToScene("Main"));
    }

    /// <summary>
    /// Lighter than QuitToSelection(): aborts the current session (tutorial back-out) by
    /// destroying all joined players and reloading TrackSelection directly, rather than Main.
    /// This preserves any pending PhaseLibraryStartConfig motif choice, since it's only
    /// consumed by HandleTrackSceneSetupAsync() on the GeneratedTrack path.
    /// </summary>
    public IEnumerator ReturnToJoinScreen()
    {
        yield return _session.DestroyPlayersForSelection();
        var hangar = Hangar.Instance;
        if (hangar != null) hangar.ResetForNewSession();
        yield return _gameFlow.StartCoroutine(TransitionToScene("TrackSelection"));
    }

    private bool _enteringTrackThroughBlack;

    /// <summary>
    /// Ship select → GeneratedTrack (tutorial/sandbox and normal starts alike): cuts to black, loads under the cover (the load blocks for a
    /// second or two and would otherwise leave the dimmed selection screen frozen on screen), and
    /// fades back in once the track scene's setup has its core references.
    /// </summary>
    public IEnumerator TransitionToGeneratedTrackThroughBlack()
    {
        if (_enteringTrackThroughBlack) yield break; // a second all-ready check during the fade
        _enteringTrackThroughBlack = true;

        // Cut straight to black (no fade-out from the dimmed menu), and let that black frame be
        // presented before the blocking load freezes whatever is on screen.
        SnapScreenBlack();
        yield return new WaitForEndOfFrame();
        yield return null;
        yield return TransitionToScene("GeneratedTrack");

        // Stay black through setup's wait for the scene's tracks bundle (same 8 s cap it uses).
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 8f &&
               !(SceneManager.GetActiveScene().name == "GeneratedTrack" && HaveAllCoreRefs()))
            yield return null;
        // A couple of frames for the first scene frame's spikes (dust/grid init) to settle.
        yield return null;
        yield return null;

        _enteringTrackThroughBlack = false;
        if (_screenFadeOverlay != null && _screenFadeOverlay.gameObject.activeSelf)
            yield return FadeScreen(toBlack: false, duration: 0.6f);
    }

    public IEnumerator TransitionToScene(string sceneName)
    {
        // Wisp bridge samples live on DontDestroyOnLoad objects so they can span a motif bridge,
        // which never crosses a scene load — so any scene change (quit, back-out, game over,
        // session start) must silence them or they keep playing in the menus.
        Wisp.FadeOutActiveBridgeSamples(0.25f);
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        yield return null;

        if (_sceneHandlers.TryGetValue(sceneName, out var handler))
            if (handler != null) handler.Invoke();
    }

    // Lives under GameFlowManager's DontDestroyOnLoad object, so it survives the
    // LoadSceneMode.Single swap and can cover both the fade-out and fade-in around it.
    private void EnsureScreenFadeOverlay()
    {
        if (_screenFadeOverlay != null) return;

        var go = new GameObject("ScreenFadeOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(Image));
        go.transform.SetParent(_gameFlow.transform, worldPositionStays: false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var image = go.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _screenFadeOverlay = go.GetComponent<CanvasGroup>();
        _screenFadeOverlay.alpha = 0f;
        go.SetActive(false);
    }

    /// <summary>Full black immediately (the overlay stays up until a FadeScreen(toBlack: false)).</summary>
    public void SnapScreenBlack()
    {
        EnsureScreenFadeOverlay();
        _screenFadeOverlay.gameObject.SetActive(true);
        _screenFadeOverlay.alpha = 1f;
    }

    public IEnumerator FadeScreen(bool toBlack, float duration = 0.6f)
    {
        EnsureScreenFadeOverlay();
        if (toBlack) _screenFadeOverlay.gameObject.SetActive(true);

        float from = toBlack ? 0f : 1f;
        float to = toBlack ? 1f : 0f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            // Unscaled: a paused/slowed timeScale must never strand the screen half-black.
            elapsed += Time.unscaledDeltaTime;
            _screenFadeOverlay.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        _screenFadeOverlay.alpha = to;
        if (!toBlack) _screenFadeOverlay.gameObject.SetActive(false);
    }

    public void RegisterPlayerStatsGrid(Transform grid)
    {
        if (!grid) return;
        _gameFlow.SetPlayerStatsGrid(grid);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[GFM] Registered PlayerStatsGrid from scene '{grid.gameObject.scene.name}'.");
    }

    public void UnregisterPlayerStatsGrid(Transform grid)
    {
        if (_gameFlow.PlayerStatsGrid == grid)
        {
            _gameFlow.ClearPlayerStatsGrid();
            if (GameFlowManager.VerboseLogging) Debug.Log("[GFM] PlayerStatsGrid unregistered (scene unload?).");
        }
    }

    public void RegisterTracksBundle(TracksBundleAnchor a)
    {
        if (!a) return;

        _gameFlow.phaseTransitionManager = a.phaseTransitionManager;
        _gameFlow.activeDrumTrack = a.drumTrack;
        _gameFlow.controller = a.controller;
        _gameFlow.dustGenerator = a.dustGenerator;
        _gameFlow.spawnGrid = a.spawnGrid;

        if (GameFlowManager.VerboseLogging) Debug.Log("[GFM] Tracks bundle registered from Generated Track scene.");
        BindSceneVoicesToTimingAuthority();
    }

    public void UnregisterTracksBundle(TracksBundleAnchor a)
    {
        if (!a) return;
        if (_gameFlow.phaseTransitionManager == a.phaseTransitionManager) _gameFlow.phaseTransitionManager = null;
        if (_gameFlow.activeDrumTrack == a.drumTrack) _gameFlow.activeDrumTrack = null;
        if (_gameFlow.controller == a.controller) _gameFlow.controller = null;
        if (_gameFlow.dustGenerator == a.dustGenerator) _gameFlow.dustGenerator = null;
        if (_gameFlow.spawnGrid == a.spawnGrid) _gameFlow.spawnGrid = null;
    }

    // Arms (or clears) DrumTrack's seamless same-tempo handoff into the motif about to start. Must
    // run before controller.BeginNewMotif, which captures the outgoing loops when it's armed.
    private void PrepareDrumHandoff(MotifProfile next, string who)
    {
        var drums = _gameFlow.activeDrumTrack;
        if (drums != null) drums.PrepareContinuousHandoff(next, who);
    }

    public IEnumerator StartNextMotifInPhase()
    {
        // A collected record's exit spotlight never outlives the motif it belonged to.
        _gameFlow.ReleaseRecordExitZoom("next motif");
        if (_gameFlow.dustGenerator != null)
            _gameFlow.dustGenerator.ResumeRegrowthAfterBridge();

        _bridge.StampMotifStartTime();
        var ptmNext = _gameFlow.phaseTransitionManager;
        PrepareDrumHandoff(ptmNext != null ? ptmNext.PeekMotif(ptmNext.CurrentPhaseIndex, ptmNext.currentMotifIndex + 1) : null,
                           "GFM/StartNextMotifInPhase");
        if (_gameFlow.controller != null) _gameFlow.controller.BeginNewMotif("MotifBridge");

        if (_gameFlow.phaseTransitionManager == null)
        {
            Debug.LogWarning("[GFM] No PhaseTransitionManager; cannot advance motif.");
            yield break;
        }

        var newMotif = _gameFlow.phaseTransitionManager.AdvanceMotif("GFM/StartNextMotifInPhase");

        if (newMotif == null)
        {
            _gameFlow.phaseTransitionManager.AdvancePhase("GFM/StartNextMotifInPhase(Exhausted)");
            yield return _gameFlow.StartCoroutine(StartNextPhaseMazeAndStar(doHardReset: false));
            if (_gameFlow.activeDrumTrack != null) _gameFlow.activeDrumTrack.BeginOrContinueMotifTransport("GFM/StartNextMotifInPhase(Exhausted)");
            _gameFlow.StartCoroutine(RevealAndFadeRecordAfterMaze());
            yield break;
        }

        yield return _gameFlow.StartCoroutine(StartNextPhaseMazeAndStar(doHardReset: false));
        // Play begins now: restart the drums so the playhead's step 0 lines up with it — unless the
        // tempo carried straight across, in which case the drums just keep going.
        if (_gameFlow.activeDrumTrack != null) _gameFlow.activeDrumTrack.BeginOrContinueMotifTransport("GFM/StartNextMotifInPhase");
        // Not yielded — mirrors StartChosenMotifOrPhase: the name → record sequence plays
        // over gameplay instead of holding up the bridge.
        _gameFlow.StartCoroutine(RevealAndFadeRecordAfterMaze());
    }

    // Ordinary/path-choice motif transitions: the new maze has already fully finished
    // generating by the time this runs, so the record shows over it, holds at full
    // opacity so the player registers it, then fades on the config default timer
    // instead of being synced to maze-generation duration.
    private IEnumerator RevealAndFadeRecordAfterMaze()
    {
        // Name fades in, holds, and fades out first; the record ring only appears after.
        var banner = ShowMotifNameBanner();
        if (banner != null) yield return banner;

        // Co-op/solo: the record appears trapped in its vault in the field and the camera zooms in
        // on it, then out (GameFlowManager.IntroduceRecord). Competitive: full-size, hold, fade.
        yield return _gameFlow.IntroduceRecord();
    }

    public void HandleTrackFinishedSceneSetup()
    {
        _session.SetGameOverState();
        if (_gameFlow.harmony != null) _gameFlow.harmony.Initialize(null, null);
    }

    public void HandleTrackSelectionSceneSetup()
    {
        _session.ResetForTrackSelection();
    }

    public IEnumerator HandleTrackSceneSetupAsync()
    {
        _setupInFlight = true;
        _gameFlow.ClearVehicles();

        if (SceneManager.GetActiveScene().name != "GeneratedTrack")
        {
            _setupInFlight = false;
            yield break;
        }

        _session.CleanupDestroyedPlayers();
        if (_session.Players.Count == 0)
        {
            _setupInFlight = false;
            yield break;
        }

        // The Feedback Message panel is authored visible with placeholder text; it only shows for a caption.
        var feedbackPanel = FindFeedbackPanel();
        if (feedbackPanel != null) feedbackPanel.SetActive(false);

        _bridge.ClearSessionMotifs();
        _gameFlow.ResetRecordRecovery();

        float hardTimeout = 8f;
        float startTime = Time.time;

        TryFillTracksBundleIfMissing();
        yield return new WaitUntil(() => HaveAllCoreRefs() || Time.time - startTime > hardTimeout);
        TryFillTracksBundleIfMissing();
        if (!HaveAllCoreRefs())
        {
            _setupInFlight = false;
            yield break;
        }

        var shipProfiles = _session.Players
            .Select(p => ShipMusicalProfileLoader.GetProfile(p.GetSelectedShipName()))
            .ToList();

        _gameFlow.controller.ConfigureTracksFromShips(shipProfiles);

        if (PhaseLibraryStartConfig.HasPendingStart)
        {
            _gameFlow.phaseTransitionManager.StartChapterById(PhaseLibraryStartConfig.PhaseId, PhaseLibraryStartConfig.PhaseIndex, "GFM/Setup/Library");
            _gameFlow.phaseTransitionManager.JumpToMotif(PhaseLibraryStartConfig.MotifId, PhaseLibraryStartConfig.MotifIndex, "GFM/Setup/Library");
            PhaseLibraryStartConfig.Consume();
        }
        else if (_gameFlow.phaseTransitionManager.TryResolveResumeStart(
                     out var resumePhaseId, out int resumePhase, out var resumeMotifId, out int resumeMotif))
        {
            // No carousel pick (e.g. a route that skips the motif carousel), but the tutorial is
            // done: resume where the carousel would open instead of replaying the tutorial.
            Debug.Log($"[MOTIF] No library pick; resuming at phase {resumePhase} motif {resumeMotif} ({resumeMotifId}).");
            _gameFlow.phaseTransitionManager.StartChapterById(resumePhaseId, resumePhase, "GFM/Setup/Resume");
            _gameFlow.phaseTransitionManager.JumpToMotif(resumeMotifId, resumeMotif, "GFM/Setup/Resume");
        }
        else
        {
            _gameFlow.phaseTransitionManager.StartChapter(_gameFlow.phaseTransitionManager.FirstPhaseIndex, "GFM/Setup");
        }

        // New session from TrackSelection: open in the control sandbox. Its path into the
        // resolved motif replaces the intro screen / record / maze sequence below.
        GameFlowManager.SandboxActive = _gameFlow.RunControlSandbox;
        if (_gameFlow.RunControlSandbox)
        {
            _gameFlow.RunControlSandbox = false;
            yield return _gameFlow.StartCoroutine(RunControlSandboxThenFirstMotif());
            _session.SetCurrentState(GameState.Playing);
            _setupDone = true;
            _setupInFlight = false;
            yield break;
        }

        // Runs after the chapter/motif is resolved so the intro shows the actual starting
        // motif's name. Transport hasn't started yet (BeginMotifTransport after the maze
        // below), so nothing plays underneath it.
        yield return _gameFlow.StartCoroutine(PlayIntroScreenSequenceAsync());

        _gameFlow.noteViz.Initialize();
        _gameFlow.harmony.Initialize(_gameFlow.activeDrumTrack, _gameFlow.controller);
        _gameFlow.activeDrumTrack.ManualStart();
        _gameFlow.dustGenerator.ManualStart();
        _gameFlow.SetupBinRingController();

        // Competitive: the record shows (in darkness) and holds before the ships launch.
        yield return _gameFlow.StartCoroutine(ShowCompetitiveFirstRecordAndHold());

        foreach (var lp in _session.Players)
            if (lp != null) lp.Launch();

        yield return null;

        if (_gameFlow.phaseTransitionManager.currentMotif != null)
            _gameFlow.harmony.SetActiveProfile(_gameFlow.phaseTransitionManager.currentMotif.chordProgression, true);

        yield return _gameFlow.StartCoroutine(GrowFirstMotifInPlace("GFM/Setup"));

        _session.SetCurrentState(GameState.Playing);
        _setupDone = true;
        _setupInFlight = false;
    }

    // Control sandbox (ControlSandboxDirector): vehicles + role dust on an empty field, no
    // PhaseStar (so no tentacles), no transport. When the lesson ends, the already-resolved motif
    // (Tutorial Motif for a first solo run; the carousel pick / resume in multiplayer) grows in
    // around the ships — no interstitial — via GrowFirstMotifInPlace, like the normal setup.
    private IEnumerator RunControlSandboxThenFirstMotif()
    {
        var ptm = _gameFlow.phaseTransitionManager;

        _gameFlow.noteViz.Initialize();
        _gameFlow.harmony.Initialize(_gameFlow.activeDrumTrack, _gameFlow.controller);
        _gameFlow.activeDrumTrack.ManualStart();
        _gameFlow.dustGenerator.ManualStart();
        _gameFlow.dustGenerator.ApplyActiveRoles(ptm.currentMotif);
        _gameFlow.SetupBinRingController();

        foreach (var lp in _session.Players)
            if (lp != null) lp.Launch();
        yield return null;

        // Same as the normal first-motif setup: the motif's chord progression must be active
        // before its maze/transport start (StartChosenMotifOrPhase doesn't set it).
        if (ptm.currentMotif != null)
            _gameFlow.harmony.SetActiveProfile(ptm.currentMotif.chordProgression, true);

        // SandboxActive is already on (raised in BeginGameAfterTutorial, confirmed in setup above).
        var director = ControlSandboxDirector.Create(_gameFlow, _session.Players, ptm.currentMotif);
        yield return director.Run();

        // No interstitial: the motif (Tutorial Motif for a first solo run, the chosen one in
        // multiplayer) grows in right around the ships. SandboxActive stays on through the grow-in
        // (fuel rescue, narration hold-off) and drops once play begins.
        _bridge.StampMotifStartTime();
        ShowMotifNameBanner();
        yield return _gameFlow.StartCoroutine(ShowCompetitiveFirstRecordAndHold());
        yield return _gameFlow.StartCoroutine(GrowFirstMotifInPlace("GFM/Sandbox"));

        GameFlowManager.SandboxActive = false;
        if (director != null) UnityEngine.Object.Destroy(director.gameObject);
    }

    // Competitive first motif: show the record immediately, in darkness, and hold it before the
    // maze exists. GrowFirstMotifInPlace fades it while the maze grows in. No-op for co-op/solo.
    private IEnumerator ShowCompetitiveFirstRecordAndHold()
    {
        if (_session == null || !_session.IsCompetitive) yield break;
        var firstMotifBinRings = _gameFlow.GetBinRingController();
        if (firstMotifBinRings != null) firstMotifBinRings.ShowInitialRecord();
        yield return new WaitForSeconds(firstMotifBinRings != null ? firstMotifBinRings.GetRecordHoldDuration(RecordHoldDurationFallback) : RecordHoldDurationFallback);
    }

    // The session's first motif arriving where the ships already are — shared by the normal setup
    // and the post-sandbox hand-off (no interstitial). Competitive: the record shown by
    // ShowCompetitiveFirstRecordAndHold fades while the maze grows in. Co-op/solo: the record
    // appears in its vault once the maze exists and the camera zooms in on it (IntroduceRecord).
    // Drums start only after the maze so bar 1 step 0 is where play begins.
    private IEnumerator GrowFirstMotifInPlace(string transportReason)
    {
        bool dockIntro = _session == null || !_session.IsCompetitive;
        if (!dockIntro)
        {
            var ringsToFade = _gameFlow.GetBinRingController();
            if (ringsToFade != null) ringsToFade.FadeInitialRecordOut(MazeSpawnDuration);
        }

        yield return _gameFlow.StartCoroutine(StartNextPhaseMazeAndStar(doHardReset: false));
        if (dockIntro) _gameFlow.StartCoroutine(_gameFlow.IntroduceRecord());
        if (_gameFlow.activeDrumTrack != null) _gameFlow.activeDrumTrack.BeginMotifTransport(transportReason);
        yield return null;
    }

    private IEnumerator PlayIntroScreenSequenceAsync()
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
    private Coroutine ShowMotifNameBanner()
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

        float elapsed = 0f;
        while (elapsed < IntroFadeInDuration)
        {
            if (!panel) yield break;
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Clamp01(elapsed / IntroFadeInDuration);
            yield return null;
        }
        cg.alpha = 1f;

        yield return new WaitForSeconds(IntroHoldDuration);

        elapsed = 0f;
        while (elapsed < IntroFadeOutDuration)
        {
            if (!panel) yield break;
            elapsed += Time.deltaTime;
            cg.alpha = 1f - Mathf.Clamp01(elapsed / IntroFadeOutDuration);
            yield return null;
        }
        if (!panel) yield break;
        cg.alpha = 0f;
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

        float elapsed = 0f;
        while (elapsed < IntroFadeInDuration)
        {
            if (!introGo) yield break;
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Clamp01(elapsed / IntroFadeInDuration);
            yield return null;
        }
        cg.alpha = 1f;

        yield return new WaitForSeconds(IntroHoldDuration);

        elapsed = 0f;
        while (elapsed < IntroFadeOutDuration)
        {
            if (!introGo) yield break;
            elapsed += Time.deltaTime;
            cg.alpha = 1f - Mathf.Clamp01(elapsed / IntroFadeOutDuration);
            yield return null;
        }
        if (!introGo) yield break;
        cg.alpha = 0f;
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
    private bool IsTutorialMotif()
    {
        var ptm = _gameFlow != null ? _gameFlow.phaseTransitionManager : null;
        return ptm != null && ptm.currentMotif != null && ptm.CurrentPhaseIndex == 0;
    }

    private void BindSceneVoicesToTimingAuthority()
    {
        if (_gameFlow.activeDrumTrack == null) return;

        var voices = UnityEngine.Object.FindObjectsByType<MidiVoice>(FindObjectsInactive.Include);
        foreach (var v in voices)
        {
            if (v == null) continue;
            if (v.GetComponentInParent<InstrumentTrack>() != null) continue;
            v.SetDrumTrack(_gameFlow.activeDrumTrack);
            var player = v.TryGetComponent(out MidiStreamPlayer own) ? own : v.GetComponentInParent<MidiStreamPlayer>(); // not ??: Unity fake-null
            if (player != null) v.SetMidiStreamPlayer(player);
        }
    }

    private bool HaveAllCoreRefs() =>
        _gameFlow.activeDrumTrack && _gameFlow.controller && _gameFlow.dustGenerator &&
        _gameFlow.noteViz && _gameFlow.harmony && _gameFlow.phaseTransitionManager &&
        _gameFlow.spawnGrid && _gameFlow.PlayerStatsGrid;

    private void TryFillTracksBundleIfMissing()
    {
        _gameFlow.activeDrumTrack = _gameFlow.activeDrumTrack
            ? _gameFlow.activeDrumTrack
            : UnityEngine.Object.FindAnyObjectByType<DrumTrack>(FindObjectsInactive.Include);
        _gameFlow.controller = _gameFlow.controller
            ? _gameFlow.controller
            : UnityEngine.Object.FindAnyObjectByType<InstrumentTrackController>(FindObjectsInactive.Include);
        _gameFlow.dustGenerator = _gameFlow.dustGenerator
            ? _gameFlow.dustGenerator
            : UnityEngine.Object.FindAnyObjectByType<CosmicDustGenerator>(FindObjectsInactive.Include);
        _gameFlow.noteViz = _gameFlow.noteViz
            ? _gameFlow.noteViz
            : UnityEngine.Object.FindAnyObjectByType<NoteVisualizer>(FindObjectsInactive.Include);
        _gameFlow.harmony = _gameFlow.harmony
            ? _gameFlow.harmony
            : UnityEngine.Object.FindAnyObjectByType<HarmonyDirector>(FindObjectsInactive.Include);
        _gameFlow.phaseTransitionManager = _gameFlow.phaseTransitionManager
            ? _gameFlow.phaseTransitionManager
            : UnityEngine.Object.FindAnyObjectByType<PhaseTransitionManager>(FindObjectsInactive.Include);
        _gameFlow.spawnGrid = _gameFlow.spawnGrid
            ? _gameFlow.spawnGrid
            : UnityEngine.Object.FindAnyObjectByType<SpawnGrid>(FindObjectsInactive.Include);

        if (!_gameFlow.PlayerStatsGrid)
        {
            var anchor = UnityEngine.Object.FindAnyObjectByType<PlayerStatsGridAnchor>(FindObjectsInactive.Include);
            if (anchor) RegisterPlayerStatsGrid(anchor.transform);
        }
    }

    private void ResetPhaseBinStateAndGrid()
    {
        if (_gameFlow.controller?.tracks != null)
            foreach (var t in _gameFlow.controller.tracks)
                if (t) t.ResetBinStateForNewPhase();

        if (_gameFlow.activeDrumTrack && _gameFlow.noteViz)
        {
            int leaderSteps = Mathf.Max(1, _gameFlow.activeDrumTrack.totalSteps);
            _gameFlow.noteViz.RequestLeaderGridChange(leaderSteps);
        }
    }

    /// <summary>
    /// Applies a path-choice interstitial's outcome: starts PhaseTransitionManager at the chosen
    /// phase and motif, repositions every vehicle to the mirrored entry edge of wherever they
    /// exited the interstitial, then runs the ordinary maze/star regeneration. Mirrors
    /// StartNextMotifInPhase line-for-line except for the PTM call and the edge reposition.
    /// </summary>
    /// <param name="exitAnchorCell">
    /// The winning exit's grid cell in the interstitial maze. Its along-edge coordinate (row for
    /// Left/Right, column for Top/Bottom) carries over to the entry point on the mirrored edge of
    /// the new maze, so exiting bottom-right lands you bottom-left, not at a random spot on the
    /// left edge.
    /// </param>
    public IEnumerator StartChosenMotifOrPhase(int phaseIndex, int motifIndex, BoundaryWrap.BoundarySide entryEdge, Vector2Int exitAnchorCell, PathExitKind entryKind = PathExitKind.NewMotif)
    {
        if (_gameFlow.dustGenerator != null)
            _gameFlow.dustGenerator.ResumeRegrowthAfterBridge();

        _bridge.StampMotifStartTime();
        PrepareDrumHandoff(_gameFlow.phaseTransitionManager != null
                               ? _gameFlow.phaseTransitionManager.PeekMotif(phaseIndex, motifIndex) : null,
                           "GFM/PathChoice");
        if (_gameFlow.controller != null) _gameFlow.controller.BeginNewMotif("MotifBridge");

        if (_gameFlow.phaseTransitionManager == null)
        {
            Debug.LogWarning("[GFM] No PhaseTransitionManager; cannot start chosen motif/phase.");
            yield break;
        }

        // Every motif-maze move changes phase (inward, outward, or the outer-ring loop), so this
        // always enters a chapter directly at the chosen motif.
        _gameFlow.phaseTransitionManager.StartChapter(phaseIndex, "GFM/PathChoice", motifIndex);

        var lockedOwners = new List<LocalPlayer>();
        var entryCells = StageVehiclesOffscreenAtEdge(entryEdge, exitAnchorCell, lockedOwners);

        // A matching rainbow road opens on the mirrored edge while the new maze grows; the
        // vehicles ride in on it and are spat out of its inner end into the new motif.
        var entryPortal = SpawnEntryPortal(entryEdge, entryCells, phaseIndex, motifIndex, entryKind, out var entryGeo);

        yield return _gameFlow.StartCoroutine(StartNextPhaseMazeAndStar(doHardReset: false, vehicleCellOverrides: entryCells));
        if (entryPortal != null) entryPortal.Swallow();   // road surges to life as the vehicles come through
        yield return _gameFlow.StartCoroutine(DriveVehiclesInFromOffscreen(entryCells, entryPortal, entryGeo));

        if (entryPortal != null)
            entryPortal.CloseAndDestroy(_gameFlow.PathEntryPortalCloseSeconds);

        // Play begins now. Same tempo as the motif left behind → the drums never stopped and keep
        // their grid (crossing to the new motif's matching intensity clip); otherwise restart on the
        // entry clip so step 0 lines up. Before the wisp carry so it lives one full new loop.
        if (_gameFlow.activeDrumTrack != null) _gameFlow.activeDrumTrack.BeginOrContinueMotifTransport("GFM/PathChoice");

        // An uncaught wisp whose exit the player followed reappears now (despawns at first loop boundary).
        Vector2Int wispEntryCell = default;
        bool haveEntryCell = false;
        if (entryCells != null)
            foreach (var kv in entryCells) { wispEntryCell = kv.Value; haveEntryCell = true; break; }
        Wisp.BeginPendingCarry(haveEntryCell ? _gameFlow.activeDrumTrack : null, entryEdge, wispEntryCell);

        foreach (var lp in lockedOwners)
            if (lp != null) lp.SetInputLocked(false);

        _gameFlow.PlayVehiclePhaseInFx();
        // Not yielded — starts once input is back and the drive-in/FX have the player's
        // attention on the play field, so the hold+fade window is actually visible instead of
        // ticking down while the vehicle is still off-screen and input is locked.
        _gameFlow.StartCoroutine(RevealAndFadeRecordAfterMaze());
        if (_gameFlow.GetVehiclePhaseInDelaySeconds() > 0f)
            yield return new WaitForSeconds(_gameFlow.GetVehiclePhaseInDelaySeconds());
    }

    // Mirror of the boundary side a vehicle exited from: right<->left, top<->bottom.
    public static BoundaryWrap.BoundarySide MirrorSide(BoundaryWrap.BoundarySide side) => side switch
    {
        BoundaryWrap.BoundarySide.Left  => BoundaryWrap.BoundarySide.Right,
        BoundaryWrap.BoundarySide.Right => BoundaryWrap.BoundarySide.Left,
        BoundaryWrap.BoundarySide.Top   => BoundaryWrap.BoundarySide.Bottom,
        _                                => BoundaryWrap.BoundarySide.Top,
    };

    // Disables/enables a vehicle's own collider so it can be pulled straight through a solid
    // boundary wall during the scripted exit/entry transition. Move()-driven physics otherwise
    // collides with the wall like any other obstacle and bounces the vehicle back onto the
    // screen instead of carrying it through — this is what actually lets the "grab and pull
    // off-screen" / "sucked into the new maze" motion cross the boundary at all.
    public static void SetVehicleSolid(Vehicle v, bool solid)
    {
        if (v == null) return;
        var col = v.GetComponent<Collider2D>();
        if (col != null) col.enabled = solid;
    }

    /// <summary>
    /// Snaps a vehicle toward a road's centre line (the line through <paramref name="linePoint"/>
    /// along the road, i.e. perpendicular to <paramref name="tangent"/>): its sideways offset and
    /// sideways velocity both decay at <paramref name="strength"/> per second, so it locks onto
    /// the middle of the road without fighting its motion along it. Used both while being sucked
    /// out of the interstitial and while riding the entry road into the next motif.
    /// </summary>
    public static void PullOntoRoadCenter(Vehicle v, Vector2 linePoint, Vector2 tangent, float strength)
    {
        if (v == null || strength <= 0f) return;
        float k = 1f - Mathf.Exp(-strength * Time.deltaTime);
        Vector2 pos = v.transform.position;
        float offset = Vector2.Dot(linePoint - pos, tangent);
        Vector2 shift = tangent * (offset * k);
        if (v.rb != null)
        {
            v.rb.position += shift;
            float lateralVel = Vector2.Dot(v.rb.linearVelocity, tangent);
            v.rb.linearVelocity -= tangent * (lateralVel * k);
        }
        else
        {
            v.transform.position = pos + shift;
        }
    }

    // World-space direction pointing away from the maze through `side` — the negation of
    // PathExitGeometry.Inward vector, shared here so
    // exit-carry and entry-staging agree on which way is "out."
    public static Vector2 OutwardDirection(BoundaryWrap.BoundarySide side) => side switch
    {
        BoundaryWrap.BoundarySide.Left  => Vector2.left,
        BoundaryWrap.BoundarySide.Right => Vector2.right,
        BoundaryWrap.BoundarySide.Top   => Vector2.up,
        _ /* Bottom */                   => Vector2.down,
    };

    // The true screen-edge coordinate on the boundary-normal axis for `side`. Left/Right pull
    // from the real wall collider bounds (Boundaries.cs derives those straight from
    // orthographicSize*aspect with no UI adjustment, so they already equal the true edge);
    // Top/Bottom pull from the camera's orthographic size instead, since those walls are
    // deliberately pulled in below/above the UI bars (see PathChoiceCoordinator.
    // SnapToPhysicalBoundary). Null if no camera/Boundaries instance exists yet.
    private static float? TrueEdgeCoordinate(BoundaryWrap.BoundarySide side)
    {
        var cam = Camera.main;
        var boundaries = Boundaries.Instance;
        switch (side)
        {
            case BoundaryWrap.BoundarySide.Left:
                if (boundaries != null && boundaries.leftBoundary != null) return boundaries.leftBoundary.bounds.max.x;
                return cam != null ? GameplayFrame.Center.x - GameplayFrame.HalfWidth : (float?)null;
            case BoundaryWrap.BoundarySide.Right:
                if (boundaries != null && boundaries.rightBoundary != null) return boundaries.rightBoundary.bounds.min.x;
                return cam != null ? GameplayFrame.Center.x + GameplayFrame.HalfWidth : (float?)null;
            case BoundaryWrap.BoundarySide.Top:
                return cam != null ? GameplayFrame.Center.y + GameplayFrame.HalfHeight : (float?)null;
            default: // Bottom
                return cam != null ? GameplayFrame.Center.y - GameplayFrame.HalfHeight : (float?)null;
        }
    }

    // Pushes `worldPos` past `side`'s true edge by `margin` along the boundary-normal axis,
    // keeping the along-edge coordinate unchanged — the off-screen staging point for an entry,
    // and (by construction) exactly the threshold IsPastOffscreenThreshold checks against for
    // an exit, so both stages agree on what "off-screen" means.
    public static Vector2 OffscreenPointAlong(Vector2 worldPos, BoundaryWrap.BoundarySide side, float margin)
    {
        float? edge = TrueEdgeCoordinate(side);
        // Fail toward "definitely off-screen," never toward the caller's original (on-screen)
        // position — silently returning worldPos unchanged here would stage/carry a vehicle at
        // its visible target instead of hiding it, the exact "reappeared where I shouldn't have"
        // symptom this method exists to prevent.
        if (edge == null) return FallbackOffscreenPoint(worldPos, side, margin);

        float signedMargin = (side == BoundaryWrap.BoundarySide.Left || side == BoundaryWrap.BoundarySide.Bottom) ? -margin : margin;
        if (side == BoundaryWrap.BoundarySide.Left || side == BoundaryWrap.BoundarySide.Right)
            worldPos.x = edge.Value + signedMargin;
        else
            worldPos.y = edge.Value + signedMargin;
        return worldPos;
    }

    // Used only when TrueEdgeCoordinate can't determine the real screen edge (no Camera.main /
    // no Boundaries.Instance yet) — pushes far enough in the outward direction to guarantee
    // "off screen" for any reasonable camera setup, rather than silently handing back the
    // caller's original (on-screen) position.
    private static Vector2 FallbackOffscreenPoint(Vector2 worldPos, BoundaryWrap.BoundarySide side, float margin)
    {
        const float safeFallbackDistance = 100f;
        return worldPos + OutwardDirection(side) * Mathf.Max(margin, safeFallbackDistance);
    }

    // True once `worldPos` has cleared `side`'s true edge by at least `margin`.
    public static bool IsPastOffscreenThreshold(Vector2 worldPos, BoundaryWrap.BoundarySide side, float margin)
    {
        float? edge = TrueEdgeCoordinate(side);
        // Fail toward "keep driving it outward," not "already off-screen" — the latter would
        // let the exit-carry loop stop immediately while the vehicle is still fully visible.
        if (edge == null) return false;

        return side switch
        {
            BoundaryWrap.BoundarySide.Left  => worldPos.x <= edge.Value - margin,
            BoundaryWrap.BoundarySide.Right => worldPos.x >= edge.Value + margin,
            BoundaryWrap.BoundarySide.Top   => worldPos.y >= edge.Value + margin,
            _ /* Bottom */                   => worldPos.y <= edge.Value - margin,
        };
    }

    // Generalizes the bottom-row-only spawn placement LocalPlayer.SelectionLaunch.cs uses at
    // initial launch to an arbitrary edge, so a vehicle can enter a new maze from wherever the
    // mirrored exit of the interstitial it just left puts it. Rather than teleporting straight to
    // that entry cell, stages each vehicle off-screen along the same row/column and locks its
    // input; StartChosenMotifOrPhase drives it in from there once the maze — generated against
    // these same returned cells, not live position — is ready, so entry reads as a slide-in
    // instead of an instant pop. Deliberately does NOT carve a keep-clear pocket here:
    // StartNextPhaseMazeAndStar's own ClearMaze()+GenerateMazeForPhaseWithPaths call carves each
    // vehicle's landing disk itself (CarvePermanentDisk) using the cells returned here, and
    // Vehicle's own per-frame RefreshVehicleKeepClearIfNeeded() is intentionally a no-op for the
    // whole bridge sequence (gfm.BridgePending), so there's no window where dust could bury one.
    private Dictionary<Vehicle, Vector2Int> StageVehiclesOffscreenAtEdge(
        BoundaryWrap.BoundarySide edge, Vector2Int exitAnchorCell, List<LocalPlayer> lockedOwners)
    {
        var entryCells = new Dictionary<Vehicle, Vector2Int>();

        var drums = _gameFlow.activeDrumTrack;
        if (drums == null) return entryCells;

        int w = drums.GetSpawnGridWidth();
        int h = drums.GetSpawnGridHeight();
        if (w <= 0 || h <= 0) return entryCells;

        // Carry the exit's along-edge position over to the entry point instead of picking a
        // random spot on the mirrored edge: exiting bottom-right should land bottom-left, not
        // wherever chance puts it on the left edge.
        int row = Mathf.Clamp(exitAnchorCell.y, 1, Mathf.Max(1, h - 2));
        int col = Mathf.Clamp(exitAnchorCell.x, 0, Mathf.Max(0, w - 1));
        float margin = _gameFlow.PathTransitionOffscreenMargin;

        foreach (var v in _gameFlow.GetVehicles())
        {
            if (v == null) continue;

            var cell = edge switch
            {
                BoundaryWrap.BoundarySide.Left  => new Vector2Int(0, row),
                BoundaryWrap.BoundarySide.Right => new Vector2Int(w - 1, row),
                BoundaryWrap.BoundarySide.Top   => new Vector2Int(col, h - 1),
                _ /* Bottom */                  => new Vector2Int(col, 1),
            };
            entryCells[v] = cell;

            // Already false from PathChoiceCoordinator's exit-carry, but stay defensive here
            // too — this is the method actually responsible for a vehicle sitting off-screen,
            // and it must not collide with the boundary wall while staged there.
            SetVehicleSolid(v, false);

            Vector2 stagingPos = OffscreenPointAlong(drums.GridToWorldPosition(cell), edge, margin);
            if (v.rb != null)
            {
                v.rb.position = stagingPos;
                v.rb.linearVelocity = Vector2.zero;
            }
            else
            {
                v.transform.position = stagingPos;
            }

            // Teleporting would otherwise draw a trail line across the screen, and the vehicle
            // stays shrunk (from being swallowed) until it emerges from the entry hole.
            v.ClearTrailForWrap();
            VehicleSwallowScale.Apply(v, VehicleSwallowScale.Swallowed);

            foreach (var lp in _session.Players)
            {
                if (lp != null && lp.plane == v)
                {
                    lp.SetInputLocked(true);
                    lockedOwners.Add(lp);
                    break;
                }
            }
        }

        return entryCells;
    }

    // Drives each staged vehicle from its off-screen point (set by StageVehiclesOffscreenAtEdge)
    // in along the entry road — the mirror of PathChoiceCoordinator's exit-carry: locked onto the
    // road's centre line, growing back to full size by the maze wall, and then spat out of the
    // road's inner end into the new maze with a burst of speed (it's solid again from there).
    private IEnumerator DriveVehiclesInFromOffscreen(
        Dictionary<Vehicle, Vector2Int> entryCells, PathExitPortal road, PathExitGeometry geo)
    {
        var drums = _gameFlow.activeDrumTrack;
        if (drums == null || entryCells.Count == 0) yield break;

        var cfg = _gameFlow.PathExitConfig;
        bool haveRoad = geo.OpeningWidth > 0f;
        Vector2 inward = haveRoad ? geo.Inward : -OutwardDirection(geo.Side);
        // Where the road ends inside the maze (screen-edge anchor + its inner length): the spit point.
        float roadInnerDist = road != null ? road.InnerDistance : (haveRoad ? geo.ScreenEdgeDistance + geo.CaptureDepth * cfg.roadInnerLength : 0f);
        float wallDist = haveRoad ? geo.ScreenEdgeDistance : 0f;
        float margin = _gameFlow.PathTransitionOffscreenMargin;

        float timeout = _gameFlow.PathTransitionTravelTimeout;
        var pending = new List<Vehicle>(entryCells.Keys);
        float elapsed = 0f;

        while (elapsed < timeout && pending.Count > 0)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var v = pending[i];
                if (v == null) { pending.RemoveAt(i); continue; }

                if (!haveRoad)
                {
                    // No road geometry: just drive to the entry cell.
                    Vector2 target = drums.GridToWorldPosition(entryCells[v]);
                    Vector2 to = target - (Vector2)v.transform.position;
                    if (to.sqrMagnitude <= 0.75f * 0.75f) { SpitOut(v, Vector2.zero, 0f); pending.RemoveAt(i); continue; }
                    v.Move(to.normalized);
                    continue;
                }

                // Distance travelled in from the screen edge along the road.
                float along = Vector2.Dot((Vector2)v.transform.position - geo.VisualCenter, inward);
                if (along >= roadInnerDist)
                {
                    SpitOut(v, inward, cfg.spitSpeed);
                    pending.RemoveAt(i);
                    continue;
                }

                // Emerge: grow from swallowed (off-screen) to full size by the maze wall.
                float grow = Mathf.InverseLerp(-margin, Mathf.Max(wallDist, 0.01f), along);
                VehicleSwallowScale.Apply(v, Mathf.Lerp(VehicleSwallowScale.Swallowed, 1f, Mathf.SmoothStep(0f, 1f, grow)));

                PullOntoRoadCenter(v, geo.Center, geo.Tangent, cfg.centerPull);
                v.Move(inward);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Timeout safety net: don't leave anyone stranded on the road or outside the maze.
        foreach (var v in pending)
        {
            if (v == null) continue;
            Vector2 landing = haveRoad
                ? geo.VisualCenter + inward * roadInnerDist
                : drums.GridToWorldPosition(entryCells[v]);
            SnapVehicleTo(v, landing);
            SpitOut(v, inward, haveRoad ? cfg.spitSpeed : 0f);
        }
    }

    // Off the end of the entry road: full size, solid again, flung into the maze.
    private static void SpitOut(Vehicle v, Vector2 direction, float speed)
    {
        VehicleSwallowScale.Restore(v);
        SetVehicleSolid(v, true);
        if (v.rb != null && speed > 0f)
            v.rb.linearVelocity = direction * speed;
    }

    // Opens the entry rainbow road on the mirrored edge, at the along-edge position the vehicles
    // will enter from. Colors come from the motif being entered; the look matches the kind of
    // road the vehicles left through (colour vs. B&W, motif vs. phase).
    private PathExitPortal SpawnEntryPortal(
        BoundaryWrap.BoundarySide edge, Dictionary<Vehicle, Vector2Int> entryCells,
        int phaseIndex, int motifIndex, PathExitKind kind, out PathExitGeometry geo)
    {
        geo = default;
        var drums = _gameFlow.activeDrumTrack;
        if (drums == null || entryCells.Count == 0) return null;

        Vector2Int cell = default;
        foreach (var kv in entryCells) { cell = kv.Value; break; }

        float cellSize = Mathf.Max(0.01f, drums.GetCellWorldSize());
        float opening = 4f * cellSize;   // gap span + carve radius, same as an exit's passable opening
        float depth = Mathf.Max(cellSize, _gameFlow.PathExitCaptureDepthCells * cellSize);
        geo = PathExitGeometryFactory.Create(edge, drums.GridToWorldPosition(cell), opening, depth,
            _gameFlow.PathExitConfig.leftRightExitInset);

        var motif = _gameFlow.phaseTransitionManager != null
            ? _gameFlow.phaseTransitionManager.PeekMotif(phaseIndex, motifIndex)
            : null;
        var root = PathExitParticleBuilder.Build(
            geo, kind, motif?.GetActiveRoleColors(), _gameFlow.PathExitConfig, null, entry: true);
        root.name = "PathEntryVisual";
        return root.GetComponent<PathExitPortal>();
    }

    private static void SnapVehicleTo(Vehicle v, Vector2 worldPos)
    {
        if (v.rb != null)
        {
            v.rb.position = worldPos;
            v.rb.linearVelocity = Vector2.zero;
        }
        else
        {
            v.transform.position = worldPos;
        }
    }

    public IEnumerator StartNextPhaseMazeAndStar(
        bool doHardReset = true, IReadOnlyDictionary<Vehicle, Vector2Int> vehicleCellOverrides = null)
    {
        var drums = _gameFlow.activeDrumTrack;
        var dust = _gameFlow.dustGenerator;

        if (doHardReset)
        {
            if (_gameFlow.controller != null) _gameFlow.controller.BeginNewMotif("Next PhaseStart");
            if (_gameFlow.noteViz != null) _gameFlow.noteViz.BeginNewMotif_ClearAll(true);
        }

        if (drums == null || dust == null)
            yield break;

        ResetPhaseBinStateAndGrid();

        yield return new WaitUntil(() =>
            drums.HasSpawnGrid() && drums.GetSpawnGridWidth() > 0 && drums.GetSpawnGridHeight() > 0 && Camera.main != null);

        var starCell = drums.GetRandomAvailableCell();
        if (starCell.x < 0) yield break;

        // When called from the path-choice entry sequence, vehicles are deliberately staged
        // off-screen at this point (see StageVehiclesOffscreenAtEdge) — their live transform
        // position would carve/reserve the wrong cells, so prefer the intended entry cell.
        Vector2Int CellFor(Vehicle v) =>
            vehicleCellOverrides != null && vehicleCellOverrides.TryGetValue(v, out var overrideCell)
                ? overrideCell
                : drums.WorldToGridPosition(v.transform.position);

        _vehicleCellsScratch.Clear();
        foreach (var v in _gameFlow.GetVehicles())
            if (v != null && v.isActiveAndEnabled)
                _vehicleCellsScratch.Add(CellFor(v));

        dust.SetReservedVehicleCells(_vehicleCellsScratch);

        var profileForPhase = _gameFlow.phaseTransitionManager?.currentMotif?.starBehavior;
        if (profileForPhase != null) dust.ApplyProfile(profileForPhase);
        dust.ApplyActiveRoles(_gameFlow.phaseTransitionManager?.currentMotif);
        dust.ApplyMotifGeoConfig(_gameFlow.phaseTransitionManager?.currentMotif, _gameFlow.controller?.tracks);

        var trapMotif = _gameFlow.phaseTransitionManager?.currentMotif;
        System.Action<List<(Vector2Int, Vector3)>> trapCallback = null;
        if (trapMotif != null && trapMotif.spawnVehicleTrap)
        {
            trapCallback = cellsToFill =>
            {
                var allVehicles = _gameFlow.GetVehicles();
                var vehicleList = allVehicles != null && allVehicles.Count > 0
                    ? new List<Vehicle>(allVehicles)
                    : new List<Vehicle>(UnityEngine.Object.FindObjectsByType<Vehicle>());
                foreach (var v in vehicleList)
                {
                    if (v == null || !v.isActiveAndEnabled) continue;
                    Vector2Int center = CellFor(v);
                    if (trapMotif.trapShape == TrapShape.Circle)
                    {
                        int inner = Mathf.Max(0, trapMotif.trapRadius - 1);
                        dust.InjectTrapCellsIntoStagger(
                            cellsToFill, center, trapMotif.trapRadius, inner,
                            trapMotif.trapRole);
                    }
                    else
                    {
                        int r = trapMotif.trapRadius;
                        var perim = new List<Vector2Int>(r * 8);
                        for (int dx = -r; dx <= r; dx++)
                        {
                            perim.Add(new Vector2Int(center.x + dx, center.y + r));
                            perim.Add(new Vector2Int(center.x + dx, center.y - r));
                        }
                        for (int dy = -r + 1; dy <= r - 1; dy++)
                        {
                            perim.Add(new Vector2Int(center.x - r, center.y + dy));
                            perim.Add(new Vector2Int(center.x + r, center.y + dy));
                        }
                        dust.InjectTrapCellsFromList(cellsToFill, perim, trapMotif.trapRole);
                    }
                }
            };
        }

        yield return _gameFlow.StartCoroutine(dust.GenerateMazeForPhaseWithPaths(starCell, _vehicleCellsScratch, MazeSpawnDuration, onBeforeGrowth: trapCallback));

        // A fresh maze is a fresh motif run: restart the tier-guided trap budget (also on a
        // same-motif restart, which raises no motif-changed event).
        TrapTelemetry.FlushRun("maze generated");
        if (_gameFlow.controller != null)
            _gameFlow.controller.ResetTrapLedger(_gameFlow.phaseTransitionManager?.currentMotif, "maze generated");

        dust.SetTravelCorridors(_vehicleCellsScratch, starCell, radiusCells: 1);

        // When vehicleCellOverrides is set, vehicles are still staged off-screen (path-choice
        // entry) — StartChosenMotifOrPhase plays the phase-in FX itself once they've actually
        // slid into position, so firing it here would burst at the wrong (off-screen) spot.
        if (vehicleCellOverrides == null)
        {
            _gameFlow.PlayVehiclePhaseInFx();

            if (_gameFlow.GetVehiclePhaseInDelaySeconds() > 0f)
                yield return new WaitForSeconds(_gameFlow.GetVehiclePhaseInDelaySeconds());
        }

        drums.RequestPhaseStar(starCell);
        dust.ResetMazeGenerationFlag();
    }
}
