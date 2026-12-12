using System;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System.Linq;

public partial class DrumTrack : MonoBehaviour
{
    private int _boundarySerial = 0;
    public GameObject phaseStarPrefab;
    public GameObject mineNodePrefab;
    private float _pendingBpm;
    private int _pendingTotalSteps;
    private bool _pendingTimingValid;
    private int  _pendingTimingSinceSerial = -1;   // boundary serial when pending timing was first seen
    private bool _pendingTimingStuckLogged;
    [SerializeField] private bool logBeatSeqGates = false;
    private int _motifSetSerial = 0;
    private float _lateBindMotifTimer = 0f;
    private const float kLateBindMotifInterval = 1.0f;
    private double _lastApplyMotifDsp = -1.0;
    private string _lastApplyMotifId = "";
    [HideInInspector]
    public float drumLoopBPM = 120f;
    [HideInInspector]
    public int totalSteps = 16;
    public AudioSource drumAudioSource;
    [Header("Config")]
    [SerializeField] public DrumTrackConfig config;
    [Tooltip("Grid sizing + pickup timing window. Optional; empty = Resources/Config/Music/Gameplay/PlayfieldConfig.")]
    [SerializeField] private PlayfieldConfig playfieldConfig;
    public PlayfieldConfig Playfield => PlayfieldConfig.OrDefault(playfieldConfig, this);
    public float timingWindowSteps => Playfield.timingWindowSteps;
    [HideInInspector]
    public double startDspTime;
    private AudioSource _drumA; // primary deck
    private AudioSource _drumB; // secondary deck (created at runtime if missing)
    private AudioSource _activeDrum; // currently audible deck
    private AudioSource _inactiveDrum;
    public double leaderStartDspTime { get; private set; }
    [HideInInspector]
    public List<DiscoveryTrackNode> activeMineNodes = new List<DiscoveryTrackNode>();
    [HideInInspector]
    public int currentStep;

    [Tooltip("Optional RectTransform whose top world-Y overrides PlayfieldConfig.uiBottomPaddingPx for grid bottom — set to NoteVisualizer RT for pixel-perfect alignment with the physical boundary.")]
    [SerializeField] private RectTransform _playAreaBottomAnchor;

    [Tooltip("Optional RectTransform whose bottom world-Y overrides the maze's top boundary — set to GameStats RT for pixel-perfect alignment so the maze never overlaps the player-stats grid.")]
    [SerializeField] private RectTransform _playAreaTopAnchor;

    public int completedLoops { get; private set; } = 0;
    private float _gridCheckTimer;
    private readonly float _gridCheckInterval = 10f;
    private float _clipLengthSec;
    private const float kMinLen = 1e-4f; // guard for zero/denorm lengths
    private bool HasValidClipLen => _clipLengthSec > kMinLen;

    private bool _started;
    private AudioClip _pendingDrumLoop;
    private GameFlowManager _gfm;
    private SpawnGrid _spawnGrid;
    private CosmicDustGenerator _dust;
    private InstrumentTrackController _trackController;
    [HideInInspector]
    public StarPool _starPool;
    private PhaseTransitionManager _phaseTransitionManager;

    private int _binIdx = -1;
    private int _binCount = 1; // 1 bin until ArmCohortsOnLoopBoundary / ResyncLeaderBinsNow sets it

    private MotifProfile _motif;
    private List<AudioClip> _entryLoops;
    private List<IntensityClipTag> _intensityTags;

    // Clips whose PCM has already been decoded via LoadAudioData(), so scheduled playback
    // never has to decode a cold CompressedInMemory clip near its swap/arm time.
    private readonly HashSet<AudioClip> _preloadedClips = new();

    private int _entryLoopsRemaining;
    private bool _carryLatched; // one-way: set once any vehicle carries a collectable (or auto-deposits one)

    /// <summary>Auto placement never "carries" via the vehicle lock; latch the intro hold on first catch instead.</summary>
    public void NotifyFirstCollect() { _carryLatched = true; }

    private AudioClip _currentDrumClip;

    public event System.Action OnLoopBoundary; // fire in LoopRoutines()

    /// <summary>
    /// Coroutine: waits for the next <see cref="OnLoopBoundary"/>, or until <paramref name="abort"/>
    /// returns true. The handler is removed in a finally, so stopping the calling coroutine
    /// mid-wait can't leak it.
    /// </summary>
    public System.Collections.IEnumerator WaitForNextLoopBoundary(System.Func<bool> abort = null)
    {
        bool fired = false;
        System.Action onBoundary = () => fired = true;
        OnLoopBoundary += onBoundary;
        try
        {
            while (!fired && (abort == null || !abort()))
                yield return null;
        }
        finally
        {
            OnLoopBoundary -= onBoundary;
        }
    }
    public event System.Action<int, int> OnStepChanged; // (stepIndex, leaderSteps)

    private int _lastStepIdx = -1;
    private bool _driveFromDensity;

    // Smoothed depth/breadth/pressure axis values, for hysteresis between evaluations.
    private float _lastDepth01 = 0f;
    private float _lastBreadth01 = 0f;
    private float _lastPressure01 = 0f;

    // Min-dwell gate: last dsp time an intensity clip swap actually finalized (audible).
    private double _lastClipSwapFinalizedDsp = -1.0;

    public float EffectiveLoopLengthSec => (_trackController != null) ? _trackController.GetEffectiveLoopLengthInSeconds() : GetBarSeconds();
    public float GetLoopLengthInSeconds() => EffectiveLoopLengthSec;
    public float GetClipLengthInSeconds() => _clipLengthSec; // new helper for audio-bound code

    // Exact length (samples / frequency) of the clip the transport is cut on. Set with
    // _clipLengthSec wherever the audible clip changes (BeginMotifTransport, deck swap, restart,
    // watchdog), so the step grid changes exactly when the audio does.
    private double _clockClipSec;

    // Seconds per step (16th-note grid). The drum clip is the loop clock (DrumClock): the decks
    // loop natively, so the step comes from the playing clip's real length, with drumLoopBPM /
    // totalSteps only choosing the whole-number clip:bar ratio. Before the transport starts
    // (no clip yet) this is the authored 60/bpm/4.
    public float GetStepSeconds() => (float)DrumClock.StepSeconds(_clockClipSec, drumLoopBPM, totalSteps);

    // One totalSteps bar as the playing clip defines it. Canonical bar unit for all step/note timing.
    public float GetBarSeconds() => (float)DrumClock.BarSeconds(_clockClipSec, drumLoopBPM, totalSteps);

    public struct PlayArea
    {
        public float left;
        public float right;
        public float bottom;
        public float top;
        public float width  => right - left;
        public float height => top - bottom;
    }

    private bool _pendingDrumLoopArmed;
    private double _pendingDrumLoopDspStart;
    private int _pendingSwapPhraseTarget = 1;
    private int _pendingSwapLoopsElapsed = 0;

    private double _crossfadeStartDsp = -1.0;
    private double _crossfadeEndDsp = -1.0;
    private float _crossfadeBaseVolume = 1f;   // outgoing deck's level at crossfade start
    private float _crossfadeTargetVolume = 1f; // incoming deck's level (its motif's drum volume)
    private bool _mixConfigApplied;
    private float _sceneDrumVolume = -1f;      // inspector level of deck A; fallback if AudioMixConfig is missing

    // Level for the current motif's drum loops: AudioMixConfig.drumVolume × motif.Audio.drumVolumeMultiplier.
    private float MotifDrumVolume() =>
        AudioMixConfig.DrumVolumeOrDefault(_motif, _sceneDrumVolume >= 0f ? _sceneDrumVolume : 1f);

    // Owns world↔grid coordinate mapping and spawn-grid delegation; fully decoupled from
    // DSP/motif state, mirroring how CosmicDustGenerator owns CosmicDustCellRegistry.
    private DrumTrackGridMapper _gridMapperBacking;
    private DrumTrackGridMapper _gridMapper => _gridMapperBacking ??= new DrumTrackGridMapper(
        () => Playfield,
        () => _spawnGrid,
        () => _dust,
        () => _gfm,
        () => _playAreaBottomAnchor,
        () => _playAreaTopAnchor);

    public bool TryGetPlayAreaWorld(out PlayArea area) => _gridMapper.TryGetPlayAreaWorld(out area);
    public Vector2 GridToWorldPosition(Vector2Int cell) => _gridMapper.GridToWorldPosition(cell);
    public Vector2Int WorldToGridPosition(Vector3 worldPos) => _gridMapper.WorldToGridPosition(worldPos);
    public Vector2Int WrapGridCell(Vector2Int gp) => _gridMapper.WrapGridCell(gp);
    public float GetCellWorldSize() => _gridMapper.GetCellWorldSize();
    public Vector2Int CellOf(Vector3 world) => _gridMapper.CellOf(world);
    public void OccupySpawnCell(int x, int y, GridObjectType type) => _gridMapper.OccupySpawnCell(x, y, type);
    public int GetSpawnGridWidth() => _gridMapper.GetSpawnGridWidth();
    public int GetSpawnGridHeight() => _gridMapper.GetSpawnGridHeight();
    public bool HasDustAt(Vector2Int cell) => _gridMapper.HasDustAt(cell);
    public bool TryGetDustAt(Vector2Int cell, out CosmicDust dust) => _gridMapper.TryGetDustAt(cell, out dust);
    public bool IsSpawnCellAvailable(int x, int y) => _gridMapper.IsSpawnCellAvailable(x, y);
    public bool HasSpawnGrid() => _gridMapper.HasSpawnGrid();
    public void ResetSpawnCellBehavior(int x, int y) => _gridMapper.ResetSpawnCellBehavior(x, y);
    public void FreeSpawnCell(int x, int y) => _gridMapper.FreeSpawnCell(x, y);
    public Vector2Int GetRandomAvailableCell() => _gridMapper.GetRandomAvailableCell();
    public void RefreshPlayAreaLock() => _gridMapper.RefreshPlayAreaLock();
    public void SyncTileWithScreen() => _gridMapper.SyncTileWithScreen();

    public int GetCommittedBinCount() => Mathf.Max(1, _binCount);
    public int GetBoundarySerial() => _boundarySerial;
    public void SetBinCount(int bins)
    {
        // Bin count here is used for *visual/logic binning inside the leader loop* (OnBinChanged),
        // not for capacity. Do NOT override to a track's maxLoopMultiplier (capacity), because that
        // causes the system to behave as if bins 2..N exist even when they have not been committed.
        //
        // Authority:
        // - InstrumentTrackController (or callers) decide the current *committed* leader bin count.
        // - DrumTrack simply clamps and applies it.
        int prev = _binCount;
        _binCount = Mathf.Max(1, bins);
    }

    public void ManualStart()
    {
        _gfm = GameFlowManager.Instance;
        if (_gfm != null)
        {
            _spawnGrid = _gfm.spawnGrid;
            _dust = _gfm.dustGenerator;
            _trackController = _gfm.controller;
            _phaseTransitionManager = _gfm.phaseTransitionManager;
        }

        _gridMapper.AutoSizeSpawnGridIfEnabled();

        // Optional debug: grid to screen scale sanity
        if (_gfm != null && _spawnGrid != null && _dust != null)
        {
            float tile = _gridMapper.GetCellWorldSize();
            int w = _spawnGrid.gridWidth;
            float worldW = tile * (w - 1);
            float scrW = _gridMapper.GetScreenWorldWidth();
            if (GameFlowManager.VerboseLogging) Debug.Log($"[GridScale] tile={tile:F3}, worldWide(grid)={worldW:F3}, screenWide={scrW:F3}, ratio={worldW / Mathf.Max(0.0001f, scrW):F3}");
        }

        if (_started) return;

        if (drumAudioSource == null)
        {
            Debug.LogError("[BOOT] DrumTrack.ManualStart: No AudioSource assigned (drumAudioSource is null).");
            return;
        }

        // Ensure dual-deck scheduling is available (A/B decks).
        EnsureDualDrumSources();
        if (_activeDrum == null)
        {
            Debug.LogError("[BOOT] DrumTrack.ManualStart: dual-drum source init failed (_activeDrum is null).");
            return;
        }

        // -------------------------------
        // Motif boot: DRIVEN BY PTM
        // -------------------------------
        MotifProfile bootMotif = null;
        if (_phaseTransitionManager != null)
            bootMotif = _phaseTransitionManager.currentMotif;

        if (bootMotif == null)
        {
            Debug.LogWarning(
                "[BOOT] DrumTrack.ManualStart: PTM.currentMotif is null.\n" +
                "Expected GameFlowManager to call PTM.StartPhase(...) before ManualStart.\n" +
                "Falling back to AudioSource.clip timing (may play inspector/default loop)."
            );
        }

    // Ensure our internal motif state is applied consistently with later transitions
    // IMPORTANT: PTM.StartPhase already applied the motif to DrumTrack during TrackSetup.
    // ManualStart should NOT re-apply unless DrumTrack somehow missed it.
        if (_motif != null)
        {
            if (ReferenceEquals(_motif, bootMotif))
            {
                if (GameFlowManager.VerboseLogging) Debug.Log($"[BOOT] DrumTrack.ManualStart: motif already applied by PTM ({_motif.motifId}); skipping ApplyMotif.");
            }
            else
            {
                ApplyMotif(bootMotif, MotifApplyMode.Immediate, "DrumTrack/ManualStart");
            }
        }
        else if (bootMotif != null)
        {
            ApplyMotif(bootMotif, MotifApplyMode.Immediate, "DrumTrack/ManualStart");
        }

        // Prevent hearing the inspector/default loop. Playback itself waits for
        // BeginMotifTransport (called by SceneFlowCoordinator once the maze + star are up), so
        // bar 1 step 0 lines up with the start of play instead of the intro/record hold.
        // Until then _clipLengthSec stays 0, which keeps Update out of the transport ticks.
        try { _activeDrum.Stop(); } catch { }
        try { if (_inactiveDrum != null) _inactiveDrum.Stop(); } catch { }
        StopAllOtherDrumSources(keepPlaying: null);
        _pendingDrumLoop = null;
        _pendingDrumLoopArmed = false;
    }

    /// <summary>
    /// Hard-(re)starts the drum transport on the current motif's entry clip so the leader loop's
    /// step 0 lands now. Used for the first start of the session and at every motif start
    /// (after the new maze + star are ready), replacing whatever was playing or armed.
    /// </summary>
    public void BeginMotifTransport(string who)
    {
        if (drumAudioSource == null)
        {
            Debug.LogError($"[DRUM] BeginMotifTransport by {who}: drumAudioSource is null.");
            return;
        }

        EnsureDualDrumSources();
        if (_activeDrum == null)
        {
            Debug.LogError($"[DRUM] BeginMotifTransport by {who}: dual-drum source init failed (_activeDrum is null).");
            return;
        }

        AudioClip entryClip = ChooseEntryClip();
        if (entryClip == null) entryClip = _currentDrumClip != null ? _currentDrumClip : drumAudioSource.clip;
        if (entryClip == null)
        {
            Debug.LogError($"[DRUM] BeginMotifTransport by {who}: no drum clip available (ChooseEntryClip + fallbacks are null).");
            return;
        }

        // A hard restart ends any seamless handoff and the old motif's carried-over loops.
        _continuousHandoff = false;
        CarryoverLoopPlayer.EndActive("transport restart");

        // Drop everything in flight: decks, armed/scheduled swap, crossfade.
        try { _activeDrum.Stop(); } catch { }
        try { if (_inactiveDrum != null) _inactiveDrum.Stop(); } catch { }
        StopAllOtherDrumSources(keepPlaying: null);
        _pendingDrumLoop = null;
        _pendingDrumLoopArmed = false;
        _pendingDrumLoopDspStart = -1.0;
        _pendingSwapLoopsElapsed = 0;
        _crossfadeStartDsp = -1.0;
        _crossfadeEndDsp = -1.0;

        // Commit the motif's authored timing now (no deck swap will do it for us).
        if (_motif != null)
        {
            drumLoopBPM = _motif.bpm;
            totalSteps  = Mathf.Max(1, _motif.stepsPerLoop);
        }
        _pendingTimingValid = false;

        _activeDrum.clip = entryClip;
        _activeDrum.loop = true;
        _activeDrum.playOnAwake = false;
        _activeDrum.volume = MotifDrumVolume();
        _clipLengthSec = Mathf.Max(entryClip.length, 0f);
        _clockClipSec = DrumClock.ClipSeconds(entryClip);

        double dspStart = AudioSettings.dspTime + 0.05;
        _activeDrum.PlayScheduled(dspStart);
        drumAudioSource = _activeDrum;

        startDspTime = dspStart;
        leaderStartDspTime = dspStart;
        _currentDrumClip = entryClip;
        _started = true;

        // Fresh motif start: intro window counts from here, and no drop carries across.
        _entryLoopsRemaining = _motif != null ? Mathf.Max(0, _motif.Audio.entryLoopCount) : 0;
        ClearBassDropState();

        if (logBeatSeqGates || GameFlowManager.VerboseLogging)
            Debug.Log($"[DRUM] BeginMotifTransport by {who}: motif={(_motif ? _motif.motifId : "null")} clip={entryClip.name} dspStart={dspStart:F3} bpm={drumLoopBPM} steps={totalSteps} " +
                      $"clipSec={_clockClipSec:F4} barSec={GetBarSeconds():F4} (authored {DrumClock.AuthoredBarSeconds(drumLoopBPM, totalSteps):F4}) stepSec={GetStepSeconds():F5}");
    }

    public void RequestPhaseStar(Vector2Int? cellHint = null)
    {
        if (_starPool != null)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log("[SpawnGuard] StarPool already active; abort.");
            return;
        }

        if (!phaseStarPrefab)
        {
            Debug.LogError("[Spawn] PhaseStar prefab is NULL.");
            return;
        }

        if (!_trackController || _trackController.tracks == null || _trackController.tracks.Length == 0)
        {
            var m = _phaseTransitionManager != null ? _phaseTransitionManager.currentMotif : null;
            Debug.LogError($"[Spawn] No instrument tracks available (motif '{(m ? m.motifId : "null")}' has " +
                           $"{(m != null && m.roleNoteConfigs != null ? m.roleNoteConfigs.Count : 0)} roleNoteConfigs).");
            return;
        }

        var profileAsset = _phaseTransitionManager?.currentMotif?.starBehavior;
        if (_dust && profileAsset) _dust.ApplyProfile(profileAsset);
        if (_gfm && _dust)        _dust.RetintExisting(0.4f);

        IEnumerable<InstrumentTrack> targets = _trackController.tracks.Where(t => t != null);

        MotifProfile motif = _phaseTransitionManager?.currentMotif;
        if (motif == null)
            Debug.LogWarning("[Spawn] No current motif found on PhaseTransitionManager.");

        var poolGo = new GameObject("StarPool");
        _starPool = poolGo.AddComponent<StarPool>();
        _starPool.Initialize(this, motif, profileAsset, targets);

        if (GameFlowManager.VerboseLogging) Debug.Log("[DrumTrack] StarPool created and initialized.");
    }

    public void RegisterMineNode(DiscoveryTrackNode obj)
    {
        if (!activeMineNodes.Contains(obj))
        {
            activeMineNodes.Add(obj);
        }
    }

    public void UnregisterMineNode(DiscoveryTrackNode obj)
    {
        activeMineNodes.Remove(obj);
    }
}
