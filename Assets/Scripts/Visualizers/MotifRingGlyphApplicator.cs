using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// =========================================================================
//  MotifRingGlyphApplicator
//
//  Each ring has two visual layers sharing one parent transform:
//
//  Fill    — semi-transparent filled annulus (MeshRenderer) tinted by the
//            musical role color; multiple rings stack like record tracks.
//
//  Contour — note-tug LineRenderer at the outer rim of the filled annulus,
//            sitting in the space just above it. Note travel-dot animations
//            fire from NoteVisualizer markers to the tug points during the
//            record draw-in.
//
//  The parent GO is rotated by the contour animation coroutine, so fill and
//  contour rotate together.
//
//  _gameplayRings  — one ring per completed bin, spawned during play
//  _remainingRings — gray placeholders for motif progress not yet completed
//  _recordRings    — full-motif snapshot: bridge display, TrackFinished's session replay,
//                    and the PhaseLibrary carousel's glyphs (selected / vinyl / locked)
//
//  Split across partials: GameplayRings.cs (per-bin rings, tether breaking, record
//  fade-out), RecordRings.cs (snapshot rendering, playing-bin highlight, selection
//  backdrop, firework), Wave.cs (carousel note-pulse mode), SpinOff.cs (roll-off exit
//  animation), RingBuilder.cs (mesh/GameObject construction), Animation.cs (draw-in,
//  travel-dot, contour-tween and shake coroutines), Dock.cs (trapped record, beat-synced
//  lunges), Beat.cs (docked record's beat glow/throb), Knock.cs, Scatter.cs, RecordLanes.cs
//  (collect close-up lanes the record rides out on), RingCompleteFlare.cs, Still.cs.
// =========================================================================
public partial class MotifRingGlyphApplicator : MonoBehaviour
{
    [Header("Config")]
    public RingGlyphConfig config;

    // Mode views of `config`. Gameplay partials read InGame fields through GameCfg; the playback
    // partials (RecordRings / Wave / Still / fixed-fit) read Playback fields through PlayCfg. A null
    // or wrong-typed config falls back to that mode's defaults (warned once when wrong-typed).
    public InGameRingGlyphConfig GameCfg
    {
        get
        {
            if (config is InGameRingGlyphConfig g) return g;
            WarnWrongConfigType(nameof(InGameRingGlyphConfig));
            return InGameRingGlyphConfig.Defaults;
        }
    }

    public PlaybackRingGlyphConfig PlayCfg
    {
        get
        {
            if (config is PlaybackRingGlyphConfig p) return p;
            WarnWrongConfigType(nameof(PlaybackRingGlyphConfig));
            return PlaybackRingGlyphConfig.Defaults;
        }
    }

    private RingGlyphConfig _warnedWrongConfig;
    private void WarnWrongConfigType(string wanted)
    {
        if (config == null || ReferenceEquals(config, _warnedWrongConfig)) return;
        _warnedWrongConfig = config;
        Debug.LogWarning($"[RINGGLYPH] {name}: config '{config.name}' is a {config.GetType().Name} but this path reads " +
                         $"{wanted} fields — using {wanted} defaults.", this);
    }
    [Tooltip("Record knock physics. Optional; empty = Resources/Config/Rings & Records/Gameplay/RecordKnockConfig.")]
    [SerializeField] private RecordKnockConfig knockConfig;
    private RecordKnockConfig KnockCfg => RecordKnockConfig.OrDefault(knockConfig, this);

    [Tooltip("Material for contour LineRenderers (Sprites/Default works well).")]
    public Material lineMaterial;

    [Tooltip("NoteVisualizer whose noteMarkers provide travel-dot start positions for gameplay rings.")]
    [SerializeField] private NoteVisualizer noteVisualizer;

    [Tooltip("Prefab instantiated for each note travel dot. Must have a LineRenderer or SpriteRenderer to receive the note color.")]
    [SerializeField] private GameObject noteTravelDotPrefab;

    [Tooltip("One-shot particle prefab instantiated at both ends of a broken tether (timeline marker and ring landing point). Must self-destroy (e.g. via Explosion.cs) and expose a ParticleSystem to receive the track color.")]
    [SerializeField] private GameObject tetherBreakEffectPrefab;

    [Tooltip("One-shot particle prefab spawned at a note's position on its ring while RingPreviewPlayer plays it back (PhaseLibrary carousel preview only). Must self-destroy (e.g. via Explosion.cs) and expose a ParticleSystem to receive the ring's role color.")]
    [SerializeField] private GameObject notePlaybackFireworkPrefab;

    [Tooltip("One-shot particle prefab spawned around a gameplay ring when its last note lands (RingCompleteFlare.cs; count = InGameRingGlyphConfig.ringCompleteBurstPoints). Must self-destroy and expose a ParticleSystem to receive the ring's colour. Falls back to notePlaybackFireworkPrefab when unset.")]
    [SerializeField] private GameObject ringCompleteBurstPrefab;

    [Tooltip("Mixer group for launch/impact one-shot SFX (see PlayOneShotRouted in Animation.cs).")]
    [SerializeField] private AudioMixerGroup effectsMixerGroup;

    /// <summary>
    /// Fires once per note at the moment it is recorded onto a gameplay bin ring (the
    /// travel dot launches and the contour grows to include it). Notes whose tether the
    /// vehicle breaks never fire. Args: (role, ring color, binIndex, note, dent world position
    /// at impact). CosmicBlockField listens to send an echo spark from the dent into the maze
    /// and raise one Cosmic Block per recorded note.
    /// </summary>
    public event System.Action<MusicalRole, Color, int, MotifSnapshot.NoteEntry, Vector3> OnNoteRecordedToRing;

    /// <summary>Fires when the motif's finished record begins its spin/roll-off exit, after the final ring's notes have all landed.</summary>
    public event System.Action OnRecordSpinOffStarted;

    /// <summary>Fires when the exiting record, spun and tilted, begins its final scale-out.</summary>
    public event System.Action OnRecordShrinkStarted;

    // World position where the last finished record shrank to nothing (set at the end of
    // SpinAndRollOffActiveRings). The interstitial maze's wisp appears here (PathChoiceCoordinator).
    private Vector3? _lastRecordVanishWorldPos;

    /// <summary>Returns and clears where the last record vanished, so a stale point is never reused.</summary>
    public bool TryTakeLastRecordVanishPos(out Vector2 pos)
    {
        pos = _lastRecordVanishWorldPos ?? Vector3.zero;
        bool has = _lastRecordVanishWorldPos.HasValue;
        _lastRecordVanishWorldPos = null;
        return has;
    }

    /// <summary>True from the start of the record's spin-off exit until its rings are destroyed.</summary>
    public bool IsRecordLeaving => _gameplayFadingOut;

    private static readonly int BasePropId  = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorPropId = Shader.PropertyToID("_Color");

    // Dot-launch lead when the drum track can't report a step duration.
    private const int FallbackLeadSteps = 2;

    private struct RingEntry
    {
        public GameObject    Root;
        public MeshRenderer  Fill;
        public LineRenderer  Contour;
        public Color         BaseColor;
        public int[]         FullTris;
        public List<Vector2> ContourPoints;
        public int           BinIndex;
        public MusicalRole   Role;
        public float         OuterRadius;
        // Outer radius right now (0 = still the built OuterRadius). Differs while the playing bin's
        // band has been swapped to another slot — see AnimateRingSlots.
        public float         CurOuter;
        // This ring's position in its own stack (0 = innermost), NOT BinIndex — multiple rings
        // can share (or lack) a meaningful BinIndex (e.g. every locked-preview/remaining-progress
        // placeholder ring uses -1), so this is what BuildRingEntry uses to stagger each ring's
        // contour seam angle — see RingOrdinalAngleJitter in MotifRingGlyphGenerator.cs.
        public int           RingOrdinal;
        // Fill annulus mesh — owned by this entry; destroying Root does not free it (see DestroyEntry).
        public Mesh          FillMesh;
        // In-game rings: the contour width in the stack's LOCAL units. LineRenderer width ignores
        // the transform's scale, so LateUpdate re-applies it × lossyScale (SyncGameplayLineWidths).
        public float         LocalLineWidth;
    }

    private readonly List<RingEntry> _gameplayRings  = new();
    private readonly List<RingEntry> _recordRings    = new();
    private readonly List<RingEntry> _remainingRings = new(); // gray placeholders for motif progress not yet completed

    // Currently-playing-bin highlight (RecordRings.cs) — indices into _recordRings.
    private readonly HashSet<int> _highlightedRingIndices = new();
    private readonly Dictionary<int, Coroutine> _ringPulseCoroutines = new();

    private bool    _recordFadingOut;
    private bool    _gameplayFadingOut;    // stops rotation coroutines; set when spin animation begins
    private bool    _superNodeMode;
    private bool    _spinOffPending;       // spin is imminent; prevents per-deformation hide during wait
    private Vector3 _fitScale;
    private int     _pendingDeformationCount;
    private Coroutine _gameplayHideCoroutine;
    private Coroutine _nextUpColorCoroutine;
    private Coroutine _recordFadeOutCoroutine;
    private Color     _nextUpCurrentColor; // live lerped RGB of the next-up ring, for fade-out to read

    // Solid backdrop discs behind the whole ring stack — inner one sized to placed
    // (completed) rings, outer one sized to the entire record (placed + remaining).
    private MeshRenderer _placedBgDisc;
    private MeshRenderer _fullBgDisc;
    private MaterialPropertyBlock _placedBgMpb;
    private MaterialPropertyBlock _fullBgMpb;

    // Physical collision for gameplay bin rings only — never added for library-card
    // (RecordRings) instances, since only SpawnBinRing lazily creates it.
    private CircleCollider2D _ringCollider;

    // Exposed so Vehicle can grant itself brief collision immunity right after depositing a
    // note — depositing leaves the vehicle sitting at the ring, and OnCollisionEnter2D would
    // otherwise treat that near-guaranteed self-collision as a TryBreakNextPendingTether hit
    // on the note it just committed. Null until SpawnBinRing lazily creates the collider.
    public CircleCollider2D RingCollider => _ringCollider;

    // A note whose preview tether is still live (created, not yet departed toward the ring).
    // Populated/retired by DeformBinRingCoroutine; consumed by TryBreakNextPendingTether when
    // the vehicle collides with _ringCollider (see MotifRingGlyphApplicator.GameplayRings.cs).
    private class PendingRingNote
    {
        public NoteTether       Tether;
        public GameObject       Anchor;
        public InstrumentTrack  Track;
        public int              Step;
        public bool[]           CancelFlag; // shared with the WaitAndLaunchDot closure
        // Lets the owning DeformBinRingCoroutine know this note will never reach onLaunch, so its
        // completion wait doesn't hang forever waiting for a note that's been broken.
        public System.Action    OnCancelled;
    }
    private readonly List<PendingRingNote> _pendingRingNotes = new();

    private struct NoteAnimInfo
    {
        public InstrumentTrack         Track;
        public int                     AbsStep;
        public float                   NoteAngle;
        public Vector3                 RingLocalPos;
        public Vector3                 TugLocalPos;
        public Color                   DotColor;
        public MotifSnapshot.NoteEntry SourceNote; // for tween-in on the last ring
    }

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void Start() => GameFlowManager.Instance?.RegisterRingGlyphApplicator(this);

    // The live drum track (null outside a run, e.g. the carousel preview). Used by every partial.
    private static DrumTrack Drum =>
        GameRefs.Drums;

    /// <summary>Destroy every child (rings, background discs, selection backdrop) and null the cached refs.
    /// Destroy is deferred to end of frame, so the refs must be nulled here — otherwise a same-frame
    /// SetSelectedBackdrop would reuse the doomed backdrop.</summary>
    private void DestroyAllChildren()
    {
        DestroyList(_recordRings);
        DestroyList(_gameplayRings);
        DestroyList(_remainingRings);
        DestroyDisc(ref _placedBgDisc);
        DestroyDisc(ref _fullBgDisc);
        foreach (Transform child in transform) Destroy(child.gameObject);
        _selectionBackdrop = null;
    }

    private void OnDestroy()
    {
        DestroyAllChildren();
        ResetHighlightState();
        DestroyRecordLanes(); // a scene-root object, not a child
        DestroyLaneOrbTextures();
    }

    // Stops any in-flight playing-bin pulse coroutines and clears their bookkeeping. Must run
    // whenever _recordRings is rebuilt (indices into it would otherwise go stale) or destroyed.
    private void ResetHighlightState()
    {
        foreach (var co in _ringPulseCoroutines.Values)
            if (co != null) StopCoroutine(co);
        _ringPulseCoroutines.Clear();
        _highlightedRingIndices.Clear();
        _slotCoroutine = null;
        _recordKeys    = null;
        ResetIdleState();
    }

    // A placeholder ring has no contour, so its filled band is the line: thin it to
    // remainingRingLineWidth (or, in-game, the shared GameplayLineWidth), centred on the same outer edge.
    // widthScale multiplies that width (locked preview: undoes the free layout's enlargement of small stacks).
    private void ApplyPlaceholderLineWidth(ref float innerR, ref float outerR, bool gameplay = false, float widthScale = 1f)
    {
        float w = (gameplay ? GameplayLineWidth() : config.remainingRingLineWidth) * widthScale;
        if (w <= 0f || w >= outerR - innerR) return;
        float edge = outerR;
        innerR = edge - w * 0.5f;
        outerR = edge + w * 0.5f;
    }

    // In-game record line weight: committed contours and placeholder bands all use lineWidth. The
    // cap is taken from the INNERMOST ring's radius (its dips are the tightest) and applied to every
    // ring, so the whole stack shares one width and the gaps between lines stay even.
    private float GameplayLineWidth()
    {
        float w = config.lineWidth;
        if (GameCfg.maxLineWidthToRadius <= 0f) return w;
        float innermostOuter = RingInnerRadius(0) + config.ringThickness;
        return Mathf.Min(w, innermostOuter * GameCfg.maxLineWidthToRadius);
    }

    private float RingInnerRadius(int idx) =>
        config.innerRadius + idx * (config.ringThickness + config.ringSpacing);

    // ── Gameplay collision ──────────────────────────────────────────────────
    // Solid only while the ring stack is visible and flat (spawn, deformation, spin-off
    // wait); disabled when the stack scales away after a loop, and once the tilt-exit
    // phase begins (RunSpinRollScale) so the vehicle can phase through. Static,
    // non-trigger — Unity's physics solver pushes the vehicle out, same as CosmicDust.
    // LateUpdate enforces the invariant: never a solid collider on a ~zero-scale stack.

    private void LateUpdate()
    {
        if (_ringCollider != null && _ringCollider.enabled
            && Mathf.Abs(transform.lossyScale.x) < 1e-3f)
            _ringCollider.enabled = false;
        TickRecordBeat(); // docked record throb/glow (Beat.cs); before line widths so they follow it
        TickRingScatter(); // hit rings tipped out of plane (Scatter.cs); after every Z writer this frame
        SyncGameplayLineWidths();
    }

    private float _lineWidthScale = -1f;
    private int   _lineWidthRingCount = -1;

    // LineRenderer width is in world units whatever the transform's scale, while the ring meshes
    // shrink with the stack. The docked record is scaled far down, so unscaled lines came out as
    // wide as the rings themselves (filled circles). Keep each in-game contour at its local width
    // × the stack's scale, so it scales with the record (including the spin-off's scale-out).
    // Zoomed in, the lines would thicken with the record on screen (and glow over far more of it);
    // GameCfg.closeUpLineWidthCompensation takes back part of that.
    private void SyncGameplayLineWidths()
    {
        float s = Mathf.Abs(transform.lossyScale.x);
        float comp = config is InGameRingGlyphConfig g ? Mathf.Clamp01(g.closeUpLineWidthCompensation) : 0f;
        s *= Mathf.Lerp(1f, CameraViewFactor(), comp);
        if (Mathf.Approximately(s, _lineWidthScale) && _gameplayRings.Count == _lineWidthRingCount) return;
        _lineWidthScale     = s;
        _lineWidthRingCount = _gameplayRings.Count;
        for (int i = 0; i < _gameplayRings.Count; i++)
        {
            var e = _gameplayRings[i];
            if (e.Contour != null && e.LocalLineWidth > 0f) e.Contour.widthMultiplier = e.LocalLineWidth * s;
        }
    }

    private void EnsureRingCollider()
    {
        if (_ringCollider != null) return;
        _ringCollider = GetComponent<CircleCollider2D>();
        if (_ringCollider == null) _ringCollider = gameObject.AddComponent<CircleCollider2D>();
        _ringCollider.isTrigger = false;
        _ringCollider.enabled   = false;
        int ringLayer = LayerMask.NameToLayer("RingGlyph");
        if (ringLayer >= 0) gameObject.layer = ringLayer;
    }

    private void UpdateRingColliderRadius(int ringCount)
    {
        if (_ringCollider == null || config == null || ringCount <= 0) return;
        _ringCollider.radius = RingInnerRadius(ringCount - 1) + config.ringThickness;
    }

    // ── Fixed-fit layout (PhaseLibrary carousel) ───────────────────────────────
    // The whole stack fills `worldRadius` whatever its ring count: rings keep one constant thickness
    // and the gaps between them absorb the difference, so a 12-ring motif is tightly packed and a
    // 2-ring motif widely spaced. 0 = off (config radii, ring-count-driven sizing).
    private const float FixedHole      = 0.12f;
    private const float FixedFill      = 0.75f;
    private const int   FixedTightRings = 12;

    private float _fixedFit;
    private float _freeScale;
    private float _freeMinOuter;   // free layout: outer edge never drawn smaller than this (world units)

    public void SetFixedFit(float worldRadius)
    {
        _fixedFit     = Mathf.Max(0f, worldRadius);
        _freeScale    = 0f;
        _freeMinOuter = 0f;
    }

    /// <summary>
    /// Free layout (carousel's selected glyph): no fixed-fit, so the config's innerRadius,
    /// ringThickness, ringSpacing and interBinSpacing are literal local units and the stack's size
    /// follows from its ring count. <paramref name="scale"/> multiplies the whole glyph.
    /// <paramref name="minOuterWorldRadius"/> (0 = off) scales a glyph with few rings up so its
    /// outer edge reaches at least that world radius; larger stacks keep <paramref name="scale"/>.
    /// </summary>
    public void SetFreeLayout(float scale, float minOuterWorldRadius = 0f)
    {
        _fixedFit     = 0f;
        _freeScale    = Mathf.Max(0f, scale);
        _freeMinOuter = Mathf.Max(0f, minOuterWorldRadius);
    }

    // Inner radii in a unit stack (outer edge of the last ring = 1) and the shared ring thickness.
    // With ringKeys, rings in the same bin band tightly and a bin transition gets a gap
    // interBinSpacing/ringSpacing times wider (the fixed fit is unit-less, so only the ratio of the
    // two config gaps applies). Without ringKeys (locked preview) every gap is equal.
    private static float[] ComputeFixedRadii(
        int ringCount,
        List<(int binIndex, MusicalRole role, Color color, float matchRatio, int noteCount)> ringKeys,
        PlaybackRingGlyphConfig config,
        out float thickness)
    {
        var radii = new float[ringCount];
        float span = 1f - FixedHole;
        thickness  = span / FixedTightRings * FixedFill;
        if (ringCount == 0) return radii;
        if (ringCount == 1) { radii[0] = 1f - thickness; return radii; }

        // More rings than fit at the tight thickness: shrink thickness so gaps keep >= (1 - FixedFill) of the span.
        thickness = Mathf.Min(thickness, span * FixedFill / ringCount);

        float ratio = 1f;
        if (ringKeys != null && config != null && config.ringSpacing > 0f)
            ratio = Mathf.Max(1f, config.interBinSpacing / config.ringSpacing);

        // Gap weights between consecutive rings: 1 within a bin, ratio across bins.
        var weights = new float[ringCount - 1];
        float totalWeight = 0f;
        for (int i = 1; i < ringCount; i++)
        {
            bool sameBin = ringKeys == null || ringKeys[i].binIndex == ringKeys[i - 1].binIndex;
            weights[i - 1] = sameBin ? 1f : ratio;
            totalWeight += weights[i - 1];
        }

        float gapUnit = (span - ringCount * thickness) / totalWeight;
        float r = FixedHole;
        for (int i = 0; i < ringCount; i++)
        {
            if (i > 0) r += thickness + gapUnit * weights[i - 1];
            radii[i] = r;
        }
        return radii;
    }

    private float[] ComputeRadii(
        List<(int binIndex, MusicalRole role, Color color, float matchRatio, int noteCount)> ringKeys,
        out float thickness)
    {
        if (_fixedFit > 0f) return ComputeFixedRadii(ringKeys.Count, ringKeys, PlayCfg, out thickness);
        thickness = config.ringThickness;
        return ComputeBandedInnerRadii(ringKeys, PlayCfg);
    }

    // Free layout: the configured scale, raised for a small stack so its outer edge reaches _freeMinOuter.
    private float FreeLayoutScale(float outerRadius) =>
        _freeMinOuter > 0f && outerRadius > 0f ? Mathf.Max(_freeScale, _freeMinOuter / outerRadius) : _freeScale;

    private void RefreshPlayAreaFit(int ringCount, float? actualOuterRadiusOverride = null)
    {
        if (config == null || ringCount == 0) return;
        // Docked in the field: keep the outer edge at the dock radius instead of filling the play area.
        if (_docked) { FitDocked(ringCount, actualOuterRadiusOverride); return; }

        var gfm = GameFlowManager.Instance;
        if (gfm?.activeDrumTrack != null && gfm.activeDrumTrack.TryGetPlayAreaWorld(out var area))
        {
            float outerRadius = actualOuterRadiusOverride ?? (RingInnerRadius(ringCount - 1) + config.ringThickness);
            if (outerRadius <= 0f) return;

            float targetRadius = area.height * (0.5f - GameCfg.fitPaddingFraction);
            if (targetRadius <= 0f) return;

            float scale = targetRadius / outerRadius;
            transform.position   = new Vector3(
                (area.left + area.right) * 0.5f,
                (area.bottom + area.top) * 0.5f,
                transform.position.z);
            transform.localScale = new Vector3(scale, scale, 1f);
            _fitScale            = transform.localScale;
            return;
        }

        if (_fixedFit > 0f)
        {
            float outerRadius = actualOuterRadiusOverride ?? (RingInnerRadius(ringCount - 1) + config.ringThickness);
            if (outerRadius <= 0f) return;

            transform.localScale = Vector3.one * (_fixedFit / outerRadius);
            _fitScale            = transform.localScale;
            return;
        }

        if (_freeScale > 0f)
        {
            float outerRadius = actualOuterRadiusOverride ?? (RingInnerRadius(ringCount - 1) + config.ringThickness);
            transform.localScale = Vector3.one * FreeLayoutScale(outerRadius);
            _fitScale            = transform.localScale;
        }
    }

    // Destroys the ring's GameObject and the fill mesh it owns (Destroy(Root) alone leaks the mesh).
    private static void DestroyEntry(RingEntry e)
    {
        if (e.Root != null) Destroy(e.Root);
        if (e.FillMesh != null) Destroy(e.FillMesh);
    }

    private static void DestroyList(List<RingEntry> list)
    {
        foreach (var e in list) DestroyEntry(e);
        list.Clear();
    }

    private static void DestroyDisc(ref MeshRenderer disc)
    {
        if (disc == null) return;
        var mf = disc.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
        Destroy(disc.gameObject);
        disc = null;
    }
}
