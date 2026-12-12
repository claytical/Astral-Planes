using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns all time-sequenced note ascension logic extracted from NoteVisualizer.
///
/// Responsibilities:
///   - Stepping per-track ascend tasks on every drum loop boundary.
///   - GetAscendFade01: how far each ascending note has faded (the note wave reads it).
///
/// Non-responsibilities:
///   - Marker placement, layout, or track rows (NoteVisualizer owns those).
///   - Playhead rendering (NoteVisualizer owns it).
///   - DrumTrack subscription lifecycle beyond what Initialize/Teardown provides.
///
/// Setup:
///   Place on the same GameObject as NoteVisualizer (or any persistent manager GO).
///   NoteVisualizer holds a [SerializeField] reference to this component and
///   calls Initialize(drum) once it has a valid DrumTrack, and Teardown() on
///   scene unload / motif clear.
/// </summary>
public sealed partial class NoteAscensionDirector : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Config (mirror of fields that lived in NoteVisualizer)
    // -------------------------------------------------------------------------

    [Header("Ascension Target")]
    [Tooltip("World-space UI reference the notes should rise to (e.g., a RectTransform named 'Line of Ascent').")]
    public RectTransform lineOfAscent;

    [Tooltip("Optional; empty = Resources/Config/Music/Visual/NoteVisualizerLookConfig (Ascension section).")]
    [SerializeField] private NoteVisualizerLookConfig lookConfig;
    private NoteVisualizerLookConfig _lookCfg;
    private NoteVisualizerLookConfig LookCfg => _lookCfg ??= NoteVisualizerLookConfig.OrDefault(lookConfig, this);

    /// <summary>
    /// Fired at the loop boundary when a marker reaches the ascent line (loopsRemaining == 0).
    /// Payload: (InstrumentTrack track, int step, Vector3 worldPosition).
    /// Consumed by InstrumentTrack.DustCoupling's HandleNoteAscendedForDustRelease, which
    /// releases dust cells held since a SuperNode/shard-catch instant-fill once this track's
    /// notes start ascending again.
    /// </summary>
    public static event System.Action<InstrumentTrack, int, Vector3> OnNoteReachedAscent;

    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    private HashSet<InstrumentTrackController> _deferredCollapseControllers;

    private DrumTrack _drum;
    private bool _subscribed;

    // -------------------------------------------------------------------------
    // Lifecycle
    // -------------------------------------------------------------------------

    /// <summary>
    /// Call once NoteVisualizer has resolved a valid DrumTrack.
    /// Safe to call multiple times — will re-subscribe only if drum changed.
    /// </summary>
    public void Initialize(DrumTrack drum)
    {
        if (drum == _drum && _subscribed) return;

        Teardown();
        _drum = drum;

        if (_drum != null)
        {
            _drum.OnLoopBoundary += OnLoopBoundary;
            _subscribed = true;
        }
    }

    /// <summary>
    /// Unsubscribes from the current drum and clears all in-flight tasks.
    /// Call on motif clear, scene unload, or when NoteVisualizer tears down.
    /// </summary>
    public void Teardown()
    {
        if (_drum != null && _subscribed)
        {
            _drum.OnLoopBoundary -= OnLoopBoundary;
        }

        _drum = null;
        _subscribed = false;

        _ascendTasks.Clear();
        _deferredCollapseControllers?.Clear();
    }

    /// <summary>
    /// Clear all ascend tasks without tearing down the drum subscription.
    /// Used by NoteVisualizer.BeginNewMotif_ClearAll().
    /// </summary>
    public void ClearAllTasks()
    {
        _ascendTasks.Clear();
        _deferredCollapseControllers?.Clear();
    }

    private void Awake() => ApplyAscentLineRenderers();

    private void OnDestroy()
    {
        Teardown();
    }

    // -------------------------------------------------------------------------
    // Public queries — used by NoteVisualizer without coupling to _ascendTasks
    // -------------------------------------------------------------------------

    /// <summary>
    /// The world-space Y target that ascending markers travel toward.
    /// Used by NoteVisualizer.GetAscendTargetWorldY() and by TriggerBurstAscend
    /// internally to compute stepY — single source of truth.
    /// </summary>
    public float GetAscendTargetWorldY()
    {
        return GetLineWorldY() + LookCfg.ascension.lineWorldPadding;
    }

    /// <summary>
    /// Shows/hides the Line of Ascent's renderers without disturbing its RectTransform (whose
    /// world position still drives GetAscendTargetWorldY). Hidden during the path-choice
    /// interstitial, where the bottom exit would otherwise sit on top of it.
    /// </summary>
    public void SetAscentLineVisible(bool visible)
    {
        _ascentLineVisible = visible;
        ApplyAscentLineRenderers();
    }

    private bool _ascentLineVisible = true;

    // The note wave has no use for the Line of Ascent's particle systems: they stay off.
    // Other renderers follow SetAscentLineVisible.
    private void ApplyAscentLineRenderers()
    {
        if (lineOfAscent == null) return;
        foreach (var r in lineOfAscent.GetComponentsInChildren<Renderer>(true))
            r.enabled = _ascentLineVisible && r is not ParticleSystemRenderer;
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static readonly Vector3[] s_lineCorners = new Vector3[4];

    private float GetLineWorldY()
    {
        if (lineOfAscent == null) return 0f;

        // RectTransform world corners: [0]=BL [1]=TL [2]=TR [3]=BR
        lineOfAscent.GetWorldCorners(s_lineCorners);
        return (s_lineCorners[0].y + s_lineCorners[1].y) * 0.5f;
    }
}
