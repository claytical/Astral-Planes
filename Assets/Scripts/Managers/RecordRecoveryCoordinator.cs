using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


// =========================================================================
//  Record recovery (co-op / solo). RecordRecoveryCoordinator, owned by GameFlowManager as
//  `Records` (moved out of the GameFlowManager partial, docs/audits/COMPLEXITY_AUDIT.md T3-1).
//
//  Maze generation (OnRecordVaultBuilt): before the maze is laid out, the generator plans a
//  sealed vault against the field's edge (CosmicDustGenerator.RecordDock.cs): a chamber ringed by
//  a shell of bright Cosmic Block dust, ceil(nodesPerStar / 4) cells deep (1..4). There is no way
//  in. The vault grows first and the record docks in its chamber (smaller than the chamber, so it
//  can drift and lunge at the shell, trapped) with its placeholder rings; the maze then grows in
//  around them. The next-up placeholder lerps between the roles that could fill it right now
//  (RefreshNextUpRingPalette: active roles minus the one walled into Cosmic Blocks).
//
//  Motif start (IntroduceRecord, once the maze exists): the camera spotlights the record
//  (CameraZoomDirector: anchored zoom, so the record grows in place; everything but the record and
//  the note tethers fades out), holds while the innermost placeholder pulses, and pulls back.
//
//  Each recorded ring (FocusRecordForRing, from BinRingController.OnBinFilled): the camera stays
//  home while the ring's notes land on the record; then the whole shell takes that ring's role
//  colour, rippling outward.
//
//  Motif complete (OnMotifHarvestComplete, from StarPool's bridge gate): RecordReady. Spotlight,
//  the final ring lands, pull back, the shell explodes outward, and the record is collectable.
//  A ship touching it (TryCollectRecord) shoves it (MotifRingGlyphApplicator.Knock.cs) and the
//  camera CUTS to a close-up of the record, everything else black, the ships frozen. Its rings
//  fling out of the plane, tumble, and collect themselves on the beat (Scatter.cs); the whole
//  record pulses for a beat; then the bridge starts and it escapes (spin / tilt / rise-and-shrink
//  toward the top of the frame). The camera CUTS back once the interstitial maze has grown
//  around the players (ReleaseRecordExitZoom).
//
//  The camera zoom is presentation only; gameplay reads GameplayFrame. The collect close-up plays
//  in all co-op/solo play; the only other record zoom is the narrated tutorial's welcome spotlight
//  (BeginNarrationSpotlight). Recorded rings never zoom.
//
//  Competitive modes skip all of this: the intro fades and the motif bridges immediately, as
//  before — those players compete over notes and stars, not over reaching the next motif.
//  If the record can't dock, the intro fades and completion falls back to revealing the record
//  and flying it to a dock spot (or bridging immediately), so a motif can never stall here.
// =========================================================================
/// <summary>Record-recovery tuning, serialized on GameFlowManager (field <c>recordRecovery</c>).</summary>
[Serializable]
public sealed class RecordRecoveryTuning
{
    [Header("Record Recovery")]
    [Tooltip("Radius, in grid cells, of the chamber the docked record sits in (its shell starts one cell outside it).")]
    public int recordDockRadiusCells = 2;
    [Tooltip("The vault must be at least this many cells from every ship.")]
    public int recordDockMinShipDistanceCells = 5;
    [Tooltip("The record's radius as a fraction of its chamber's; the rest is the room it drifts and lunges in.")]
    [Range(0.4f, 1f)] public float recordSizeInChamber = 0.5f;
    [Tooltip("Longest the camera stays on the collected record after its exit animation, waiting for the interstitial maze.")]
    public float recordExitMaxHoldSeconds = 8f;
    [Tooltip("A ship whose hull stops within this many cells of the record's edge still collects it (measured " +
             "shape to shape). Keep it small: anything bigger collects before the ship visibly arrives.")]
    [Range(0f, 0.5f)] public float recordCollectGraceCells = 0.15f;

    [Header("Record Camera")]
    [Tooltip("Zoomed-in framing: half the view height, as a multiple of the record's radius.")]
    public float recordZoomFraming = 2.6f;
    [Tooltip("Collect close-up: the record's radius as a share of the held frame's half-height (the rest is black " +
             "room for the wobble and the escape).")]
    [Range(0.2f, 1f)] public float recordCollectFill = 0.55f;
    [Tooltip("Collect close-up, shot 1: the camera eases in on the ship and the record together. It pushes in on " +
             "the record once their gap reaches this many record radii (within the min/max seconds below).")]
    public float recordCollectPushGapRadii = 2f;
    [Tooltip("Shortest time the ship and the record share the frame after the hit (seconds).")]
    public float recordCollectTwoShotMinSeconds = 0.6f;
    [Tooltip("Longest time the ship and the record share the frame after the hit (seconds).")]
    public float recordCollectTwoShotMaxSeconds = 1.6f;
    [Tooltip("Seconds the camera takes to ease in on the ship + record after the hit.")]
    public float recordCollectTwoShotSmooth = 0.35f;
    [Tooltip("Collect close-up, shot 2 (rings spiralling out): the frame as a multiple of the final close-up's. " +
             "The camera closes in from this to the close-up while the record collects itself.")]
    public float recordCollectSpiralFraming = 1.6f;
    [Tooltip("Seconds the push-in on the record takes (zoom and the dim that hides everything else).")]
    public float recordCollectPushSmooth = 0.7f;
    [Tooltip("Seconds the camera takes to settle on the record before the intro hold starts.")]
    public float recordZoomSettleSeconds = 0.9f;
    [Tooltip("Seconds after a ring's notes have all landed before the vault shell re-tints.")]
    public float recordRingHoldSeconds = 0.6f;
    [Tooltip("Longest the wait for a ring's notes to land may last, in drum loops (notes land in time with playback).")]
    public float recordRingMaxLoops = 1.25f;
}

public sealed class RecordRecoveryCoordinator
{
    private readonly GameFlowManager _gfm;
    private readonly SessionStateCoordinator _session;
    private readonly RecordRecoveryTuning _t;

    public RecordRecoveryCoordinator(GameFlowManager gfm, SessionStateCoordinator session, RecordRecoveryTuning tuning)
    {
        _gfm = gfm;
        _session = session;
        _t = tuning ?? new RecordRecoveryTuning();
    }


    /// <summary>True from the bridge gate passing until a ship collects the record (or the run resets).</summary>
    public bool RecordReady { get; private set; }

    /// <summary>True once the record can actually be collected (final ring landed, vault shell burst open).</summary>
    public bool RecordCollectable { get; private set; }

    private Coroutine _recordReadyRoutine;
    private Coroutine _ringFocusRoutine;
    private float     _dockRadiusWorld;   // the chamber's radius (zoom framing, reaching the record)
    private Vector3   _dockWorldPos;
    private Color     _lastRingColor;       // colour of the most recently recorded ring (shell tint)
    private bool      _hasLastRingColor;
    private Vector2   _lastDockBumpDir;     // where the trapped record last struck its shell (ignites the vault's chain)
    private int       _recordExitZoomId;
    private Coroutine _recordExitRoutine;

    /// <summary>True from a ship collecting the record until the camera pulls back from its exit.</summary>
    public bool RecordExitZoomActive { get; private set; }

    private bool CanUseRecordRecovery => _session == null || !_session.IsCompetitive;

    // ── Motif start ──────────────────────────────────────────────────────────

    /// <summary>
    /// Motif start, after the maze exists. Co-op/solo: dock the record in its vault, show its
    /// placeholders there, spotlight it and pull back. Competitive (or no vault spot): show the record
    /// full-size, hold, and fade it out as before. Raises IntroRecordHidden once the intro is over.
    /// </summary>
    public IEnumerator IntroduceRecord()
    {
        var binRings = _gfm.GetBinRingController();
        var rings    = _gfm.GetMotifRingGlyphApplicator();

        bool canDock = CanUseRecordRecovery && rings != null && binRings != null
                       && _gfm.dustGenerator != null && _gfm.activeDrumTrack != null;

        // Normally the record already sits in its vault, built with the maze (OnRecordVaultBuilt).
        bool docked = canDock && _gfm.dustGenerator.HasRecordVault && rings.IsDocked;
        Vector3 dockPos = _dockWorldPos;
        if (canDock && !docked)
        {
            // Fallback: the maze had no room for it up front; carve a vault into the grown maze.
            ResetDockFeedback();
            if (TryClaimDockSpot(RecordVaultThickness(), out dockPos, out float chamberRadius))
            {
                rings.PlaceDocked(dockPos, chamberRadius * _t.recordSizeInChamber, chamberRadius);
                binRings.ShowInitialRecord();
                BeginTrappedRecord(rings);
                docked = true;
            }
        }

        if (docked)
        {
            // No timed intro zoom: in the tutorial the narration zooms in and
            // out on its own lines (BeginNarrationSpotlight); in normal play the record just sits
            // in its vault with no zoom or dim.
            TutorialEvents.RaiseIntroRecordHidden();
            yield break;
        }

        // Old flow: full-size record, hold, fade (fade raises IntroRecordHidden itself).
        if (binRings == null) { TutorialEvents.RaiseIntroRecordHidden(); yield break; }
        binRings.ShowInitialRecord();
        yield return new WaitForSeconds(binRings.GetRecordHoldDuration());
        binRings.FadeInitialRecordOut();
    }

    // Chamber radius in world units (shared by the up-front vault and the fallback dock).
    private float DockRadiusWorld() =>
        Mathf.Max(1, _t.recordDockRadiusCells) * Mathf.Max(0.01f, _gfm.activeDrumTrack.GetCellWorldSize());

    // Fresh dock: forget the previous record's ring colour and bump direction.
    private void ResetDockFeedback()
    {
        _hasLastRingColor = false;
        _lastDockBumpDir  = Vector2.zero;
    }

    // Shell depth from the motif's length: up to 4 rings → 1 cell, 8 → 2, 12 → 3, 16 → 4.
    private int RecordVaultThickness()
    {
        int rings = Mathf.Max(1, _gfm.phaseTransitionManager?.currentMotif?.nodesPerStar ?? 1);
        return Mathf.Clamp(Mathf.CeilToInt(rings / 4f), 1, 4);
    }

    // Picks the vault spot, clears the chamber (and grows a shell `thickness` deep; 0 = a plain
    // clearing), converts to a world position and radius.
    private bool TryClaimDockSpot(int thickness, out Vector3 dockPos, out float dockRadiusWorld)
    {
        dockPos = default; dockRadiusWorld = 0f;
        if (!_gfm.dustGenerator.TryClearRecordDock(_t.recordDockRadiusCells, _t.recordDockMinShipDistanceCells, out var dockCell,
                                              thickness))
            return false;
        dockPos = _gfm.activeDrumTrack.GridToWorldPosition(dockCell);
        dockRadiusWorld  = DockRadiusWorld();
        _dockRadiusWorld = dockRadiusWorld;
        _dockWorldPos    = dockPos;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[RECORD] Dock at cell {dockCell} (radius {dockRadiusWorld:F2}, thickness={thickness}).");
        return true;
    }

    /// <summary>
    /// Asked by the dust generator before it lays out a motif maze: whether to build the record's
    /// vault into it, and its size. False in competitive modes or without a record to dock.
    /// </summary>
    public bool TryGetRecordVaultSpec(out int chamberRadiusCells, out int minShipDistanceCells,
                                      out int thickness)
    {
        chamberRadiusCells   = _t.recordDockRadiusCells;
        minShipDistanceCells = _t.recordDockMinShipDistanceCells;
        thickness            = RecordVaultThickness();
        return CanUseRecordRecovery && _gfm.GetMotifRingGlyphApplicator() != null && _gfm.GetBinRingController() != null
               && _gfm.activeDrumTrack != null;
    }

    /// <summary>
    /// The dust generator built the vault (walls growing, maze about to grow around it): dock the
    /// record in its chamber with its placeholder rings, before the maze appears.
    /// </summary>
    public void OnRecordVaultBuilt(Vector2Int centerCell)
    {
        var rings    = _gfm.GetMotifRingGlyphApplicator();
        var binRings = _gfm.GetBinRingController();
        if (rings == null || binRings == null || _gfm.activeDrumTrack == null) return;

        ResetDockFeedback();
        _dockWorldPos    = _gfm.activeDrumTrack.GridToWorldPosition(centerCell);
        _dockRadiusWorld = DockRadiusWorld();

        rings.PlaceDocked(_dockWorldPos, _dockRadiusWorld * _t.recordSizeInChamber, _dockRadiusWorld);
        binRings.ShowInitialRecord();
        BeginTrappedRecord(rings);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[RECORD] Record docked in its vault at cell {centerCell} as the maze grows.");
    }

    // The record is sealed in: it drifts and lunges at its shell, and its next-up ring cycles the
    // roles that could fill it.
    private void BeginTrappedRecord(MotifRingGlyphApplicator rings)
    {
        rings.OnDockBump -= HandleRecordDockBump;
        rings.OnDockBump += HandleRecordDockBump;
        rings.StartDockDrift();
        RefreshNextUpRingPalette();
    }

    // The trapped record hit its shell: the shell cells it hit flash.
    private void HandleRecordDockBump(Vector2 dir)
    {
        if (_gfm.dustGenerator == null || !_gfm.dustGenerator.IsRecordVaultSealed) return;
        _lastDockBumpDir = dir;
        var shell  = _gfm.dustGenerator.RecordVaultInnerShell;
        var center = (Vector2)_gfm.dustGenerator.RecordVaultCenter;
        int flashed = 0;
        foreach (var c in shell)
        {
            var d = (Vector2)c - center;
            if (d.sqrMagnitude < 0.0001f || Vector2.Dot(d.normalized, dir) < 0.85f) continue;
            if (_gfm.dustGenerator.TryFlashSolidCell(c, _gfm.dustGenerator.RecordVaultFlashColor, 0.4f) && ++flashed >= 4) break;
        }
    }

    // ── Next-up ring palette ─────────────────────────────────────────────────

    /// <summary>
    /// True when <paramref name="t"/> is one of the motif's active roles and still has an unfilled
    /// bin (shared with CosmicBlockField's deadlock rule).
    /// </summary>
    public static bool TrackCanStillProgress(InstrumentTrack t, List<MusicalRole> activeRoles)
    {
        if (t == null || t.assignedRole == MusicalRole.None) return false;
        if (activeRoles != null && !activeRoles.Contains(t.assignedRole)) return false;
        return t.GetFilledBinCount() < Mathf.Max(1, t.maxLoopMultiplier);
    }

    private readonly List<Color>       _paletteScratch = new List<Color>(4);
    private readonly List<MusicalRole> _paletteRoles   = new List<MusicalRole>(4);

    /// <summary>
    /// The next-up placeholder ring lerps between the colours of the roles that could fill it now:
    /// the motif's active roles that still have an unfilled bin, minus the role walled into Cosmic
    /// Blocks. Called whenever the wall moves and whenever a harvest lands.
    /// </summary>
    public void RefreshNextUpRingPalette()
    {
        var rings = _gfm.GetMotifRingGlyphApplicator();
        if (rings == null) return;
        var tracks = _gfm.controller != null ? _gfm.controller.tracks : null;
        var activeRoles = _gfm.phaseTransitionManager?.currentMotif?.GetActiveRoles();
        var blocked = _gfm.dustGenerator != null ? _gfm.dustGenerator.BlockedRole : MusicalRole.None;

        _paletteScratch.Clear();
        _paletteRoles.Clear();
        if (tracks != null)
            foreach (var t in tracks)
            {
                if (!TrackCanStillProgress(t, activeRoles)) continue;
                if (t.assignedRole == blocked || _paletteRoles.Contains(t.assignedRole)) continue;
                _paletteRoles.Add(t.assignedRole);
                _paletteScratch.Add(t.DisplayColor);
            }
        rings.SetNextUpPalette(_paletteScratch);
        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[RECORD] Next-up palette: {string.Join(",", _paletteRoles)} (walled={blocked})");
    }

    // Spotlight the record: anchored on it, framed to show all of it, the record above the dim.
    private int HoldOnRecord(CameraZoomDirector zoom, MotifRingGlyphApplicator rings, Vector3 center)
    {
        if (zoom == null) return 0;
        float r = Mathf.Max(0.5f, _dockRadiusWorld) * 1.15f;
        var bounds = new Bounds(new Vector3(center.x, center.y, 0f), new Vector3(2f * r, 2f * r, 1f));
        return zoom.Hold(center, RecordZoomHalfHeight(), bounds, rings != null ? rings.gameObject : null);
    }

    /// <summary>
    /// Narration-driven spotlight on the docked record (the tutorial's "zoom in on this line").
    /// Stacks with the ring spotlight on the same anchor, so it can outlast it. Returns 0 when
    /// there is no docked record to show (competitive, record ready, no vault).
    /// </summary>
    public int BeginNarrationSpotlight()
    {
        if (!CanUseRecordRecovery || RecordReady) return 0;
        var rings = _gfm.GetMotifRingGlyphApplicator();
        if (rings == null || !rings.IsDocked) return 0;
        return HoldOnRecord(CameraZoomDirector.GetOrCreate(), rings, rings.DockWorldPosition);
    }

    public void EndNarrationSpotlight(int id)
    {
        if (id == 0) return;
        var zoom = CameraZoomDirector.Current;
        if (zoom != null) zoom.Release(id);
    }

    /// <summary>No spotlight held and the camera has eased back to its normal view.</summary>
    public bool IsCameraHome
    {
        get
        {
            var zoom = CameraZoomDirector.Current;
            return zoom == null || (!zoom.IsFocused && zoom.IsSettled);
        }
    }

    /// <summary>The camera has arrived on a held spotlight.</summary>
    public bool IsSpotlightSettled
    {
        get
        {
            var zoom = CameraZoomDirector.Current;
            return zoom == null || (zoom.IsFocused && zoom.IsSettled);
        }
    }

    private float RecordZoomHalfHeight() =>
        Mathf.Max(0.5f, _dockRadiusWorld) * Mathf.Max(1.2f, _t.recordZoomFraming);

    // ── Each recorded ring ───────────────────────────────────────────────────

    /// <summary>
    /// A ring was recorded (BinRingController.OnBinFilled): wait for its notes to land on the
    /// docked record (no camera zoom), then re-tint the vault's shell in the ring's colour. Rings
    /// recorded during the wait extend it; the shell takes the latest colour.
    /// </summary>
    public void FocusRecordForRing(Color ringColor)
    {
        if (!CanUseRecordRecovery || RecordReady) return;
        var rings = _gfm.GetMotifRingGlyphApplicator();
        if (rings == null || !rings.IsDocked) return;

        _lastRingColor    = ringColor;
        _hasLastRingColor = true;
        if (_ringFocusRoutine == null)
            _ringFocusRoutine = _gfm.StartCoroutine(RingFocusRoutine(rings));
    }

    /// <summary>
    /// StarPool counted a harvest (a burst that put notes in a loop): the one number the record's
    /// placeholders and the motif's completion read. <paramref name="remaining"/> is the harvest
    /// budget left after this one.
    /// </summary>
    public void OnMotifHarvestCounted(InstrumentTrack track, int remaining)
    {
        remaining = Mathf.Max(0, remaining);
        var rings = _gfm.GetMotifRingGlyphApplicator();
        if (rings != null) rings.SetRemainingProgressRings(remaining);
        RefreshNextUpRingPalette();

        if (!CanUseRecordRecovery || RecordReady || rings == null || !rings.IsDocked) return;
        if (track != null) { _lastRingColor = track.DisplayColor; _hasLastRingColor = true; }
        // Once the ring's notes land, the shell re-tints (no camera zoom). The final harvest gets
        // none: the ready sequence plays in the normal view.
        if (remaining > 0 && _ringFocusRoutine == null)
            _ringFocusRoutine = _gfm.StartCoroutine(RingFocusRoutine(rings));
    }

    private IEnumerator RingFocusRoutine(MotifRingGlyphApplicator rings)
    {
        // Wait a frame before zooming: the final ring's OnBinFilled fires just before StarPool's
        // bridge gate sets RecordReady in the same frame. The final ring gets no zoom — its notes
        // land, the vault recolours and explodes in the normal view (RecordReadyRoutine).
        yield return null; // (also: the ring's deformation registers this frame)
        if (RecordReady || rings == null) { _ringFocusRoutine = null; yield break; }

        // No camera zoom (tutorial or not): the camera stays home while the notes land.
        float loop    = _gfm.activeDrumTrack != null ? _gfm.activeDrumTrack.GetLoopLengthInSeconds() : 2f;
        float maxWait = Mathf.Max(_t.recordZoomSettleSeconds, loop * Mathf.Max(0.25f, _t.recordRingMaxLoops));
        float waited  = 0f;
        // At least long enough to arrive; then until every recorded note has landed.
        while (rings != null && waited < maxWait
               && (waited < _t.recordZoomSettleSeconds || rings.PendingDeformationCount > 0))
        {
            waited += Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(_t.recordRingHoldSeconds);

        // The shell takes the ring's colour.
        if (_hasLastRingColor && _gfm.dustGenerator != null && !RecordReady)
            _gfm.dustGenerator.RetintRecordVault(_lastRingColor);
        _ringFocusRoutine = null;
    }

    // ── Motif complete ───────────────────────────────────────────────────────

    /// <summary>
    /// Called by StarPool when the bridge gate passes. Co-op and solo: ready the record and wait
    /// for a ship to collect it. Competitive: bridge immediately.
    /// </summary>
    public void OnMotifHarvestComplete(string who)
    {
        if (_gfm.GhostCycleInProgress || _gfm.BridgePending || RecordReady) return;

        if (!CanUseRecordRecovery)
        {
            _gfm.BeginMotifBridge(who);
            return;
        }

        var rings = _gfm.GetMotifRingGlyphApplicator();
        if (rings == null || !rings.HasGameplayRings || _gfm.dustGenerator == null || _gfm.activeDrumTrack == null)
        {
            Debug.LogWarning($"[RECORD] Can't ready the record (rings={rings != null}, hasRings={rings != null && rings.HasGameplayRings}, " +
                             $"dust={_gfm.dustGenerator != null}, drums={_gfm.activeDrumTrack != null}); bridging immediately.");
            _gfm.BeginMotifBridge(who);
            return;
        }

        RecordReady       = true;
        RecordCollectable = false;

        // The route to the record must be open: role walls stop here (CosmicBlockField also
        // refuses new walls while RecordReady).
        _gfm.dustGenerator.BlockField?.ReleaseAll();
        // The motif is done: the field stops growing. Pending regrowth is dropped, half-grown
        // cells fade out, and nothing regrows behind the ships on the way to the record. The
        // next motif's start resumes it (SceneFlowCoordinator → ResumeRegrowthAfterBridge).
        _gfm.dustGenerator.HardStopRegrowthForBridge(hideTransientDust: true);

        // An earlier ring's note-landing wait still running: drop it (the ready sequence re-tints).
        if (_ringFocusRoutine != null) { _gfm.StopCoroutine(_ringFocusRoutine); _ringFocusRoutine = null; }

        TutorialEvents.RaiseRecordFilled();
        _recordReadyRoutine = _gfm.StartCoroutine(RecordReadyRoutine(rings, who));
    }

    private IEnumerator RecordReadyRoutine(MotifRingGlyphApplicator rings, string who)
    {
        if (rings.IsDocked)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log("[RECORD] Motif complete — readying the record in its vault.");

            // All in the normal view (no zoom): the final ring's notes land…
            yield return rings.DockForCollection(default, 0f);

            // …the shell takes the final ring's colour, like every ring before it…
            Color burst = _hasLastRingColor ? _lastRingColor : _gfm.dustGenerator.InertBlockColor();
            if (_hasLastRingColor)
            {
                float ripple = _gfm.dustGenerator.RetintRecordVault(_lastRingColor);
                if (ripple > 0f) yield return new WaitForSeconds(ripple);
            }

            // …and bursts open: a chain reaction that starts where the record last struck the shell.
            float cascade = _gfm.dustGenerator.ExplodeRecordVault(burst, _lastDockBumpDir);
            yield return new WaitForSeconds(cascade);

            if (!RecordReady) { _recordReadyRoutine = null; yield break; }
            RecordCollectable = true;
            if (GameFlowManager.VerboseLogging) Debug.Log("[RECORD] Record ready to collect.");
            TutorialEvents.RaiseRecordAccessible();

            // Reaching the record collects it, even if the ship stops just short of the ring itself.
            yield return WatchForShipAtRecord(rings);
            _recordReadyRoutine = null;
            yield break;
        }

        // Fallback: never docked — reveal the finished record and fly it to a (new, plain) dock.
        if (!TryClaimDockSpot(0, out var dockPos, out float dockRadiusWorld))
        {
            Debug.LogWarning("[RECORD] No dock spot found; bridging immediately.");
            RecordReady = false;
            _recordReadyRoutine = null;
            _gfm.BeginMotifBridge(who);
            yield break;
        }

        // Nested (not StartCoroutine) so ResetRecordRecovery's StopCoroutine also stops the dock animation.
        yield return rings.DockForCollection(dockPos, dockRadiusWorld * _t.recordSizeInChamber);

        _recordReadyRoutine = null;
        if (!RecordReady) yield break; // reset while docking
        RecordCollectable = true;
        if (GameFlowManager.VerboseLogging) Debug.Log("[RECORD] Record ready to collect.");
        TutorialEvents.RaiseRecordAccessible();
    }

    // A ship's hull within a small grace (recordCollectGraceCells) of the record itself, for ships
    // that stop a hair short of touching it. Measured shape to shape (ship polygon ↔ record circle,
    // Physics2D.Distance) from the record's live position — not centre distance minus the ship's
    // AABB half-extent plus half a cell, which overshot (most for side-on/diagonal approaches) and
    // collected while a visible gap was still open. Not the chamber's edge either: a ship resting
    // against the vault's outside must not be "at the record" the moment the shell explodes.
    private IEnumerator WatchForShipAtRecord(MotifRingGlyphApplicator rings)
    {
        float cell  = _gfm.activeDrumTrack != null ? Mathf.Max(0.01f, _gfm.activeDrumTrack.GetCellWorldSize()) : 0.5f;
        float grace = cell * Mathf.Max(0f, _t.recordCollectGraceCells);
        while (RecordReady && RecordCollectable && rings != null)
        {
            Vector2 c = rings.transform.position;
            var ringCol = rings.RingCollider;
            // A shape that isn't centred on the record (stale pose) must not be measured against.
            bool ringOk = ringCol != null && ringCol.enabled && ringCol.gameObject.activeInHierarchy
                          && rings.RingColliderInSync();
            var vehicles = _gfm.GetVehicles();
            if (vehicles != null)
                foreach (var v in vehicles)
                {
                    if (v == null || !v.isActiveAndEnabled) continue;
                    var shipCol = v.BoundsCollider;
                    bool exact  = ringOk && shipCol != null && shipCol.enabled;
                    float gap = exact
                        ? Physics2D.Distance(shipCol, ringCol).distance
                        : Vector2.Distance(v.transform.position, c) - v.GetHullRadiusWorld() - rings.DockWorldRadius;
                    if (gap <= grace)
                    {
                        // TEMP probe (record collected from far away, 2026-11-24; pairs with [RECORD:HIT]
                        // in Vehicle.Damage.cs, which only covers the collision path): remove once explained.
                        if (GameFlowManager.VerboseLogging) Debug.Log($"[RECORD:NEAR] ship={v.name}@{(Vector2)v.transform.position} record={c} " +
                                  $"shapeGap={gap:F3} grace={grace:F3} method={(exact ? "dist" : "fallback")} " +
                                  $"colCenter={(ringCol != null ? (Vector2)ringCol.bounds.center : Vector2.zero)} " +
                                  $"dockR={rings.DockWorldRadius:F3} dockPos={(Vector2)rings.DockWorldPosition} cell={cell:F3}");
                        TryCollectRecord(v);
                        yield break;
                    }
                }
            yield return null;
        }
    }

    /// <summary>
    /// A ship reached the record. If it is collectable: the camera zooms in on it as it does for a
    /// ring, and once settled the motif bridge starts; the record's exit plays under the spotlight,
    /// which lifts once the interstitial maze has grown (<see cref="ReleaseRecordExitZoom"/>).
    /// </summary>
    /// <param name="impactSpeed">The hit's speed (world units/s), e.g. the collision's pre-solve
    /// relative speed; negative = use the ship's current speed.</param>
    public bool TryCollectRecord(Vehicle vehicle, float impactSpeed = -1f)
    {
        if (!RecordReady || !RecordCollectable || RecordExitZoomActive) return false;
        RecordCollectable = false; // RecordReady stays up (no walls, no regrowth) until the bridge starts
        if (GameFlowManager.VerboseLogging) Debug.Log($"[RECORD] Record collected by {(vehicle != null ? vehicle.name : "?")} — shoved; bridging once it rests.");
        TutorialEvents.RaiseRecordCollected();

        var rings = _gfm.GetMotifRingGlyphApplicator();
        RecordExitZoomActive = true; // "collected record is exiting" (BridgeCoordinator)
        _recordExitZoomId    = 0;

        // The hit shoves the record: it slides, spins and rocks (MotifRingGlyphApplicator.Knock.cs),
        // and its rings fling out of the plane, tumble and collect themselves on the beat (Scatter.cs).
        if (rings != null && vehicle != null)
        {
            Vector2 shipVel = vehicle.rb != null ? vehicle.rb.linearVelocity : Vector2.zero;
            float speed = impactSpeed >= 0f ? impactSpeed : shipVel.magnitude;
            rings.Knock(vehicle.transform.position, speed, shipVel);
        }

        // End of transmission: the timeline's wave lets go on the hit (its notes come back as the
        // close-up's lane dots, MotifRingGlyphApplicator.RecordLanes.cs).
        if (_gfm.noteViz != null) _gfm.noteViz.FadeOutWavesOnCollect();

        // Collect close-up (all co-op/solo play, not just the tutorial; RecordExitRoutine films it).
        // The controls go now; the ships coast on their momentum while still in frame.
        FreezePlayersForCloseUp(true);
        // The ships fade out at once, so they are gone by the time the camera closes in on the record.
        FadeVehiclesForCloseUp(Mathf.Clamp(_t.recordCollectTwoShotMinSeconds * 0.6f, 0.15f, 0.4f));

        if (_recordExitRoutine != null) _gfm.StopCoroutine(_recordExitRoutine);
        _recordExitRoutine = _gfm.StartCoroutine(RecordExitRoutine(rings, vehicle));
        return true;
    }

    private IEnumerator RecordExitRoutine(MotifRingGlyphApplicator rings, Vehicle ship)
    {
        if (rings == null) { _gfm.BeginMotifBridge("RecordCollected"); yield break; }
        var   zoom      = CameraZoomDirector.GetOrCreate();
        float recR      = Mathf.Max(0.25f, rings.DockWorldRadius);
        float closeHalf = recR / Mathf.Max(0.2f, _t.recordCollectFill);
        float twoSm     = Mathf.Max(0.05f, _t.recordCollectTwoShotSmooth);
        float pushSm    = Mathf.Max(0.05f, _t.recordCollectPushSmooth);

        // Shot 1 — the hit: ease in on the ship and the record together (nothing dimmed), the frame
        // following both, until the shove has opened a gap between them.
        // One continuous move: as the shove opens the gap, the two-shot's centre slides from the
        // ship/record midpoint onto where the record will stop, so Shot 2 starts where Shot 1 was
        // already heading (no second, sideways pan).
        float pushGap = Mathf.Max(0.01f, _t.recordCollectPushGapRadii * recR);
        if (zoom != null)
        {
            TwoShotFraming(zoom, rings, ship, recR, closeHalf, 0f, out var c0, out float h0);
            _recordExitZoomId = zoom.HoldTracked(c0, h0, rings.gameObject, 0f, twoSm, twoSm * 0.7f);
        }
        float minT = Mathf.Max(0f, _t.recordCollectTwoShotMinSeconds);
        float maxT = Mathf.Max(minT, _t.recordCollectTwoShotMaxSeconds);
        for (float t = 0f; t < maxT && rings != null; t += Time.deltaTime)
        {
            if (zoom != null && _recordExitZoomId != 0)
            {
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ShipGap(rings, ship, recR) / pushGap));
                TwoShotFraming(zoom, rings, ship, recR, closeHalf, w, out var c, out float h);
                zoom.Retarget(_recordExitZoomId, c, h, 0f, twoSm, twoSm * 0.7f);
            }
            if (t >= minT && ShipGap(rings, ship, recR) >= _t.recordCollectPushGapRadii * recR) break;
            yield return null;
        }
        if (rings == null) { _gfm.BeginMotifBridge("RecordCollected"); yield break; }

        // Shot 2 — the record spirals out into the third dimension: push in to a medium framing
        // (the ships already faded out on the hit, Vehicle.CloseUpFade.cs). While it wobbles, the
        // timeline's committed notes come back as dots, and each smears into a lane up to the
        // record's vanishing point as the playhead passes its step (RecordLanes.cs). The rings only
        // start collecting once the road is laid; the record rides it out in Part 5.
        if (rings.RingCollider != null) rings.RingCollider.enabled = false; // ships leave the scene
        {
            float beatSec = Mathf.Max(0.05f, rings.ScatterBeatSeconds);
            float window  = Mathf.Max(1f, (rings.config != null ? rings.GameCfg.collectTumbleBeats : 4f) * beatSec);
            var   markers = _gfm.noteViz != null ? _gfm.noteViz.TakeLoopMarkersForReplay() : null;
            float lift    = closeHalf * (rings.config != null ? rings.GameCfg.horizonFrameFraction : 0.6f);
            float laidAt  = rings.LayRecordLanes(markers, pushSm * 0.8f, window, lift);
            rings.RescheduleScatterCollectAt(Mathf.Max(pushSm * 1.5f, laidAt - Time.time));
        }
        float spiralHalf = closeHalf * Mathf.Max(1f, _t.recordCollectSpiralFraming);
        float pushStart  = Time.time;
        bool  stopped    = false;
        for (float w = 0f; rings != null && rings.IsScatterActive && Time.time < rings.ScatterCollectStartTime && w < 20f;
             w += Time.deltaTime)
        {
            if (zoom != null && _recordExitZoomId != 0)
                zoom.Retarget(_recordExitZoomId, rings.KnockRestEstimate, spiralHalf, 1f, pushSm, pushSm);
            // Once the dim has hidden them, stop the ships where they are.
            if (!stopped && Time.time - pushStart > pushSm * 1.5f) { StopVehicles(); stopped = true; }
            yield return null;
        }
        if (!stopped) StopVehicles();
        if (rings == null) { _gfm.BeginMotifBridge("RecordCollected"); yield break; }

        // Shot 3 — the record collects itself: it comes to rest and the camera closes in on it
        // slowly while the rings settle flat, landing on the beat.
        rings.EndKnockNow();
        Vector2 restC     = rings.transform.position;
        float   settleFor = Mathf.Max(0.3f, rings.ScatterWholeTime - Time.time);
        if (zoom != null && _recordExitZoomId != 0)
            zoom.Retarget(_recordExitZoomId, restC, closeHalf, 1f, settleFor * 0.4f, settleFor * 0.4f);
        for (float w = 0f; rings != null && rings.IsScatterActive && w < settleFor + 2f; w += Time.deltaTime)
            yield return null;
        if (rings == null) { _gfm.BeginMotifBridge("RecordCollected"); yield break; }

        // Part 4 — in full focus, whole: its last moment as a record.
        rings.PlayWholePulse();
        float beat = rings.ScatterBeatSeconds;
        float hold = Mathf.Max(0f, (rings.config != null ? rings.GameCfg.wholeHoldBeats : 1f) * beat);
        if (hold > 0f) yield return new WaitForSeconds(hold);

        // Part 5 — the escape rises toward the top of the held frame and dwindles away, riding the
        // lanes its notes laid (they converge on the same point; SpinOff.cs).
        if (zoom != null && _recordExitZoomId != 0)
        {
            float frac = rings.config != null ? rings.GameCfg.horizonFrameFraction : 0.6f;
            rings.SetExitHorizon(new Vector3(restC.x, restC.y + closeHalf * frac, rings.transform.position.z));
        }
        _gfm.BeginMotifBridge("RecordCollected");

        // Backstop: the interstitial maze normally releases the camera. Count from the end of the
        // record's exit so a long loop wait can't cut the pull-back short.
        for (float waited = 0f; rings != null && rings.IsDocked && waited < 20f; waited += Time.deltaTime)
            yield return null;
        yield return new WaitForSeconds(Mathf.Max(0.5f, _t.recordExitMaxHoldSeconds));
        _recordExitRoutine = null;
        ReleaseRecordExitZoom("cap");
    }

    /// <summary>
    /// The collected record's exit is over and the players stand in the interstitial maze (or the
    /// run moved on another way): the camera pulls back and everything else fades back in.
    /// Idempotent.
    /// </summary>
    public void ReleaseRecordExitZoom(string reason)
    {
        if (!RecordExitZoomActive) return;
        RecordExitZoomActive = false;
        if (_recordExitRoutine != null) { _gfm.StopCoroutine(_recordExitRoutine); _recordExitRoutine = null; }
        var zoom = CameraZoomDirector.Current;
        // Cut (not ease) back to the game.
        if (zoom != null && _recordExitZoomId != 0) zoom.Release(_recordExitZoomId, cut: true);
        _recordExitZoomId = 0;
        FreezePlayersForCloseUp(false);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[VAULT] Record exit zoom released ({reason}).");
    }

    private bool _closeUpLockedInput;

    // Frame the ship and the record together: centred between them, wide enough for both (with
    // margin) and never tighter than a bit wider than the close-up. toRecord01 slides the centre
    // from the midpoint onto the record's rest point and lets the ship drop out of the framing.
    private static void TwoShotFraming(CameraZoomDirector zoom, MotifRingGlyphApplicator rings, Vehicle ship,
                                       float recR, float closeHalf, float toRecord01,
                                       out Vector2 center, out float half)
    {
        Vector2 rp   = rings.transform.position;
        Vector2 rest = rings.KnockRestEstimate;
        if (ship == null || !ship.isActiveAndEnabled)
        {
            center = Vector2.Lerp(rp, rest, toRecord01);
            half   = closeHalf * 1.6f;
            return;
        }
        Vector2 sp = ship.transform.position;
        float   r  = Mathf.Max(recR, ship.GetColliderBoundingRadiusWorld());
        float   w  = Mathf.Clamp01(toRecord01);
        center = Vector2.Lerp((rp + sp) * 0.5f, rest, w);
        float shipK = 1f - w;
        float needY = Mathf.Max(Mathf.Abs(rp.y - center.y) + recR, (Mathf.Abs(sp.y - center.y) + r) * shipK);
        float needX = Mathf.Max(Mathf.Abs(rp.x - center.x) + recR, (Mathf.Abs(sp.x - center.x) + r) * shipK)
                      / Mathf.Max(0.1f, zoom.Aspect);
        half = Mathf.Max(closeHalf * 1.6f, Mathf.Max(needX, needY) * 1.3f);
    }

    // Gap between the ship's hull and the record's edge (world units); large if there's no ship.
    private static float ShipGap(MotifRingGlyphApplicator rings, Vehicle ship, float recR)
    {
        if (ship == null || !ship.isActiveAndEnabled) return float.MaxValue;
        return Vector2.Distance(ship.transform.position, rings.transform.position)
               - recR - ship.GetColliderBoundingRadiusWorld();
    }

    // The ships fade out as the camera pushes in on the record (and stay hidden until the cut back).
    private void FadeVehiclesForCloseUp(float seconds)
    {
        var vehicles = _gfm.GetVehicles();
        if (vehicles == null) return;
        foreach (var v in vehicles) if (v != null) v.FadeForCloseUp(seconds);
    }

    private void RestoreVehiclesFromCloseUp()
    {
        var vehicles = _gfm.GetVehicles();
        if (vehicles == null) return;
        foreach (var v in vehicles) if (v != null) v.RestoreFromCloseUp();
    }

    private void StopVehicles()
    {
        var vehicles = _gfm.GetVehicles();
        if (vehicles == null) return;
        foreach (var v in vehicles)
        {
            if (v == null || v.rb == null) continue;
            v.rb.linearVelocity  = Vector2.zero;
            v.rb.angularVelocity = 0f;
        }
    }

    // The ships can't be steered during the collect close-up (they coast through the opening shot,
    // then StopVehicles parks them once the dim hides them) until the camera cuts back. Only undoes
    // a lock it made itself.
    private void FreezePlayersForCloseUp(bool freeze)
    {
        if (!freeze) RestoreVehiclesFromCloseUp(); // the cut back: ships reappear at once
        if (freeze == _closeUpLockedInput) return;
        _closeUpLockedInput = freeze;
        if (_gfm.SessionState != null)
            foreach (var lp in _gfm.SessionState.Players)
                if (lp != null) lp.SetInputLocked(InputLockOwner.RecordCloseUp, freeze);
    }

    /// <summary>
    /// Drops any pending record-recovery state, the vault and the camera zoom (bridge, game over,
    /// new session). <paramref name="keepExitZoom"/>: the bridge starting from a collected record
    /// keeps the exit spotlight up (it is released by the interstitial maze).
    /// </summary>
    public void ResetRecordRecovery(bool keepExitZoom = false)
    {
        if (_recordReadyRoutine != null) { _gfm.StopCoroutine(_recordReadyRoutine); _recordReadyRoutine = null; }
        if (_ringFocusRoutine != null)   { _gfm.StopCoroutine(_ringFocusRoutine);   _ringFocusRoutine = null; }
        RecordReady       = false;
        RecordCollectable = false;
        if (_gfm.dustGenerator != null && _gfm.dustGenerator.IsRecordVaultSealed) _gfm.dustGenerator.OpenRecordVault();
        var rings = _gfm.GetMotifRingGlyphApplicator();
        if (rings != null) rings.OnDockBump -= HandleRecordDockBump;

        var zoom = CameraZoomDirector.Current;
        if (!(keepExitZoom && RecordExitZoomActive))
        {
            RecordExitZoomActive = false;
            if (_recordExitRoutine != null) { _gfm.StopCoroutine(_recordExitRoutine); _recordExitRoutine = null; }
            _recordExitZoomId = 0;
            if (zoom != null) zoom.ReleaseAll();
            FreezePlayersForCloseUp(false);
        }
    }
}
