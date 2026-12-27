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


    // Maze staggered-spawn duration — shared so the first-motif record fade-out
    // (concurrent with maze generation) can't drift out of sync with the maze itself.
    private const float MazeSpawnDuration = 1.0f;

    // Fallback if the record hold duration can't be read from InGameRingGlyphConfig (config missing) —
    // the real tunable is InGameRingGlyphConfig.recordHoldDuration, surfaced via BinRingController.GetRecordHoldDuration().
    private const float RecordHoldDurationFallback = 1.5f;

    private CanvasGroup _screenFadeOverlay;
    private Canvas _screenFadeCanvas;
    // Below the narration panel (zoom-safe overlay canvas, order 100), so its line reads over the black.
    private const int NarrationFadeOrder = 90;
    private bool _narrationFadeUp;
    private Coroutine _narrationFadeRoutine;

    /// <summary>Intro screen, motif-name banner and captions.</summary>
    public IntroBannerPresenter Banner { get; }
    private readonly PathEntrySequence _entry;

    public SceneFlowCoordinator(GameFlowManager gameFlow, SessionStateCoordinator session, BridgeCoordinator bridge)
    {
        _gameFlow = gameFlow;
        _session = session;
        _bridge = bridge;
        Banner = new IntroBannerPresenter(gameFlow);
        _entry = new PathEntrySequence(gameFlow, session);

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
        Banner.ResetAfterAbortedFlows();
        _gameFlow.RunControlSandbox = false;
        RunHandicap.CancelRetry();
        GameFlowManager.SandboxActive = false;
        _enteringTrackThroughBlack = false;
        ClearNarrationFade();
        if (_screenFadeOverlay != null)
        {
            _screenFadeOverlay.alpha = 0f;
            _screenFadeOverlay.gameObject.SetActive(false);
        }
    }

    public IEnumerator QuitToSelection()
    {
        if (GameFlowManager.VerboseLogging) Debug.Log($"[GFM] QuitToSelection: destroying players and resetting state");
        yield return _session.DestroyPlayersForSelection();

        _gameFlow.ClearVehicles();
        _session.ResetForNewRun();
        ClearSessionSceneRefs();

        yield return _gameFlow.StartCoroutine(TransitionToScene("Main"));
    }

    /// <summary>
    /// Versus rematch: the same teardown as <see cref="QuitToSelection"/> minus destroying the
    /// players, so the next GeneratedTrack load runs a full track setup for them again.
    /// </summary>
    public void ResetForRematch()
    {
        _gameFlow.ClearVehicles();
        _session.ResetForNewRun();
        ClearSessionSceneRefs();
    }

    // Scene refs of the GeneratedTrack session being left, and the setup guards, so the next
    // GeneratedTrack load sets up from scratch.
    private void ClearSessionSceneRefs()
    {
        _gameFlow.phaseTransitionManager = null;
        _gameFlow.activeDrumTrack = null;
        _gameFlow.controller = null;
        _gameFlow.dustGenerator = null;
        _gameFlow.spawnGrid = null;
        _gameFlow.ClearPlayerStatsGrid();

        _setupDone = false;
        _setupInFlight = false;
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
        ClearNarrationFade(); // quit mid-outro: the next scene must not start black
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
        _screenFadeCanvas = canvas;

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
        _screenFadeCanvas.sortingOrder = short.MaxValue;
        _screenFadeOverlay.gameObject.SetActive(true);
        _screenFadeOverlay.alpha = 1f;
    }

    /// <summary>
    /// Tutorial outro: fades everything but the narration panel to black. Runs on GameFlowManager and
    /// stays black until <see cref="EndNarrationFade"/> (or a scene change / session abort).
    /// </summary>
    public void BeginNarrationFade(float duration)
    {
        ClearNarrationFade();
        _narrationFadeUp = true;
        _narrationFadeRoutine = _gameFlow.StartCoroutine(FadeScreen(toBlack: true, duration, underNarration: true));
    }

    /// <summary>True from <see cref="BeginNarrationFade"/> until the black starts to lift (or is dropped).</summary>
    public bool NarrationFadeUp => _narrationFadeUp;

    /// <summary>Lifts the narration fade. No-op when none is up.</summary>
    public void EndNarrationFade(float duration = 0.6f)
    {
        if (!_narrationFadeUp) return;
        _narrationFadeUp = false;
        if (_narrationFadeRoutine != null) _gameFlow.StopCoroutine(_narrationFadeRoutine);
        _narrationFadeRoutine = _gameFlow.StartCoroutine(FadeScreen(toBlack: false, duration, underNarration: true));
    }

    // Drops a narration fade at once, in either direction.
    private void ClearNarrationFade()
    {
        _narrationFadeUp = false;
        if (_narrationFadeRoutine == null) return;
        _gameFlow.StopCoroutine(_narrationFadeRoutine);
        _narrationFadeRoutine = null;
        // Another fade may own the overlay by now; only clear it while it is still ours.
        if (_screenFadeOverlay == null || _screenFadeCanvas.sortingOrder != NarrationFadeOrder) return;
        _screenFadeOverlay.alpha = 0f;
        _screenFadeOverlay.gameObject.SetActive(false);
    }

    public IEnumerator FadeScreen(bool toBlack, float duration = 0.6f, bool underNarration = false)
    {
        EnsureScreenFadeOverlay();
        _screenFadeCanvas.sortingOrder = underNarration ? NarrationFadeOrder : short.MaxValue;
        if (toBlack) _screenFadeOverlay.gameObject.SetActive(true);

        // Unscaled (Tween default): a paused/slowed timeScale must never strand the screen half-black.
        _screenFadeOverlay.alpha = toBlack ? 0f : 1f;
        yield return Tween.Alpha(_screenFadeOverlay, toBlack ? 1f : 0f, duration);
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

    // Shared start of every motif change (next-in-phase and path-choice): regrowth back on, the
    // motif clock stamped, the drum handoff armed for `next`, and the tracks reset. False when
    // there is no PhaseTransitionManager to advance.
    private bool BeginMotifChange(MotifProfile next, string who)
    {
        if (_gameFlow.dustGenerator != null)
            _gameFlow.dustGenerator.ResumeRegrowthAfterBridge();

        _bridge.StampMotifStartTime();
        PrepareDrumHandoff(next, who);
        if (_gameFlow.controller != null) _gameFlow.controller.BeginNewMotif("MotifBridge");

        if (_gameFlow.phaseTransitionManager == null)
        {
            Debug.LogWarning($"[GFM] No PhaseTransitionManager; cannot start the next motif ({who}).");
            return false;
        }
        return true;
    }

    public IEnumerator StartNextMotifInPhase()
    {
        // A collected record's exit spotlight never outlives the motif it belonged to.
        _gameFlow.Records.ReleaseRecordExitZoom("next motif");

        const string kWho = "GFM/StartNextMotifInPhase";
        var ptm = _gameFlow.phaseTransitionManager;
        if (!BeginMotifChange(ptm != null ? ptm.PeekMotif(ptm.CurrentPhaseIndex, ptm.currentMotifIndex + 1) : null, kWho))
            yield break;

        // Out of motifs in this phase → move on to the next phase's first motif.
        string who = kWho;
        if (ptm.AdvanceMotif(kWho) == null)
        {
            who = kWho + "(Exhausted)";
            ptm.AdvancePhase(who);
        }

        yield return _gameFlow.StartCoroutine(StartNextPhaseMazeAndStar());
        // Play begins now: restart the drums so the playhead's step 0 lines up with it — unless the
        // tempo carried straight across, in which case the drums just keep going.
        if (_gameFlow.activeDrumTrack != null) _gameFlow.activeDrumTrack.BeginOrContinueMotifTransport(who);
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
        var banner = Banner.ShowMotifNameBanner();
        if (banner != null) yield return banner;

        // Co-op/solo: the record appears trapped in its vault in the field and the camera zooms in
        // on it, then out (GameFlowManager.IntroduceRecord). Competitive: full-size, hold, fade.
        yield return _gameFlow.Records.IntroduceRecord();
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

        Banner.HideFeedbackPanel();

        _bridge.ClearSessionMotifs();
        RunHandicap.BeginRun(); // before any ship spawns
        _gameFlow.Records.ResetRecordRecovery();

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

        // Versus: remember the motif this match starts on, for the end-of-match Retry.
        if (_session.IsCompetitive)
        {
            var ptm = _gameFlow.phaseTransitionManager;
            VersusRematch.CaptureStart(ptm.CurrentPhaseId, ptm.CurrentPhaseIndex, ptm.currentMotifIndex,
                                       ptm.currentMotif != null ? ptm.currentMotif.motifId : null);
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
        yield return _gameFlow.StartCoroutine(Banner.PlayIntroScreenSequenceAsync());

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
        Banner.ShowMotifNameBanner();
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

        yield return _gameFlow.StartCoroutine(StartNextPhaseMazeAndStar());
        if (dockIntro) _gameFlow.StartCoroutine(_gameFlow.Records.IntroduceRecord());
        if (_gameFlow.activeDrumTrack != null) _gameFlow.activeDrumTrack.BeginMotifTransport(transportReason);
        yield return null;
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
    /// exited the interstitial, then runs the ordinary maze/star regeneration. Shares
    /// BeginMotifChange with StartNextMotifInPhase; differs in the PTM call and the edge entry.
    /// </summary>
    /// <param name="exitAnchorCell">
    /// The winning exit's grid cell in the interstitial maze. Its along-edge coordinate (row for
    /// Left/Right, column for Top/Bottom) carries over to the entry point on the mirrored edge of
    /// the new maze, so exiting bottom-right lands you bottom-left, not at a random spot on the
    /// left edge.
    /// </param>
    public IEnumerator StartChosenMotifOrPhase(int phaseIndex, int motifIndex, BoundaryWrap.BoundarySide entryEdge, Vector2Int exitAnchorCell, PathExitKind entryKind = PathExitKind.NewMotif)
    {
        var ptmPeek = _gameFlow.phaseTransitionManager;
        if (!BeginMotifChange(ptmPeek != null ? ptmPeek.PeekMotif(phaseIndex, motifIndex) : null, "GFM/PathChoice"))
            yield break;

        // Every motif-maze move changes phase (inward, outward, or the outer-ring loop), so this
        // always enters a chapter directly at the chosen motif.
        _gameFlow.phaseTransitionManager.StartChapter(phaseIndex, "GFM/PathChoice", motifIndex);

        var lockedOwners = new List<LocalPlayer>();
        var entryCells = _entry.StageVehiclesOffscreenAtEdge(entryEdge, exitAnchorCell, lockedOwners);

        // A matching rainbow road opens on the mirrored edge while the new maze grows; the
        // vehicles ride in on it and are spat out of its inner end into the new motif.
        var entryPortal = _entry.SpawnEntryPortal(entryEdge, entryCells, phaseIndex, motifIndex, entryKind, out var entryGeo);

        yield return _gameFlow.StartCoroutine(StartNextPhaseMazeAndStar(vehicleCellOverrides: entryCells));
        if (entryPortal != null) entryPortal.Swallow();   // road surges to life as the vehicles come through
        yield return _gameFlow.StartCoroutine(_entry.DriveVehiclesInFromOffscreen(entryCells, entryPortal, entryGeo));

        if (entryPortal != null)
            entryPortal.CloseAndDestroy(PathExitLookConfig.OrDefault(null, null).entryRoadCloseSeconds);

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

        // Release the path-flow lock for every player, not only the ones whose ship was staged:
        // path choice locked them all, and a player it locked but entry didn't stage would
        // otherwise stay without steering or boost.
        foreach (var lp in lockedOwners)
            if (lp != null) lp.SetInputLocked(InputLockOwner.PathFlow, false);
        if (_session != null)
            foreach (var lp in _session.Players)
                if (lp != null) lp.SetInputLocked(InputLockOwner.PathFlow, false);

        _gameFlow.PlayVehiclePhaseInFx();
        // Not yielded — starts once input is back and the drive-in/FX have the player's
        // attention on the play field, so the hold+fade window is actually visible instead of
        // ticking down while the vehicle is still off-screen and input is locked.
        _gameFlow.StartCoroutine(RevealAndFadeRecordAfterMaze());
        if (_gameFlow.PathExitConfig.vehiclePhaseInDelaySeconds > 0f)
            yield return new WaitForSeconds(_gameFlow.PathExitConfig.vehiclePhaseInDelaySeconds);
    }

    public IEnumerator StartNextPhaseMazeAndStar(
        IReadOnlyDictionary<Vehicle, Vector2Int> vehicleCellOverrides = null)
    {
        var drums = _gameFlow.activeDrumTrack;
        var dust = _gameFlow.dustGenerator;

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

            if (_gameFlow.PathExitConfig.vehiclePhaseInDelaySeconds > 0f)
                yield return new WaitForSeconds(_gameFlow.PathExitConfig.vehiclePhaseInDelaySeconds);
        }

        drums.RequestPhaseStar(starCell);
        dust.ResetMazeGenerationFlag();
    }
}
