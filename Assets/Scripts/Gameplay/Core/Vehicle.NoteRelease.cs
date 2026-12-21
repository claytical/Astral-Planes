using UnityEngine;
using System.Collections.Generic;

public partial class Vehicle
{
    public static bool AnyVehicleCarrying() => _s_vehiclesCarrying > 0;
    public static int DebugCarryingCount() => _s_vehiclesCarrying;
    public static bool AnyVehicleCarryingTrack(InstrumentTrack track)
        => _s_vehiclesCarryingByTrack.TryGetValue(track, out var count) && count > 0;

    /// <summary>Manual-release queue is at capacity — further pickups are refused (Collectable bounces off).</summary>
    public bool IsManualReleaseQueueFull =>
        _pendingNotes.Count >= Mathf.Max(1, vehicleConfig != null ? vehicleConfig.manualReleaseQueueCapacity : 9);

    /// <summary>
    /// Would this ship pick up a note of <paramref name="track"/> right now? False while dead,
    /// carry-locked to a different track, or (manual mode) holding a full queue. Used by
    /// Collectable's ghost tell (docs/audits/LEGIBILITY_AUDIT.md C2).
    /// </summary>
    public bool CanTakeNoteNow(InstrumentTrack track) =>
        !_isDead && isActiveAndEnabled && CanAcceptCollectable(track)
        && !(ManualNoteReleaseEnabled && IsManualReleaseQueueFull);

    public bool CanAcceptCollectable(InstrumentTrack track) =>
        _lockedTrack == null || _lockedTrack == track;

    private void AcquireTrackLock(InstrumentTrack track)
    {
        if (_lockedTrack != null) return;
        _lockedTrack = track;
        _s_vehiclesCarrying++;
        if (track != null)
            _s_vehiclesCarryingByTrack[track] =
                (_s_vehiclesCarryingByTrack.TryGetValue(track, out int c) ? c : 0) + 1;
    }

    private void ReleaseTrackLock()
    {
        if (_lockedTrack == null) return;
        if (_lockedTrack != null && _s_vehiclesCarryingByTrack.TryGetValue(_lockedTrack, out int c))
            _s_vehiclesCarryingByTrack[_lockedTrack] = Mathf.Max(0, c - 1);
        _lockedTrack = null;
        _s_vehiclesCarrying = Mathf.Max(0, _s_vehiclesCarrying - 1);
    }

    public void ClearPendingNotesForBridge()
    {
        _pendingNotes.Clear();
        _armedReleases.Clear();
        _releaseButtonHeld = false;
        _lastArmWasFromHold = false;
        ReleaseTrackLock();
        DestroyVehicleTether();
    }

    private void DiscardCarriedCollectables()
    {
        foreach (var armed in _armedReleases)
        {
            armed.note.collectable?.OnManualReleaseDiscarded(armed.note.authoredAbsStep);
            armed.note.track?.NotifyNoteDiscarded(armed.note.burstId, armed.note.authoredAbsStep);
        }
        _armedReleases.Clear();

        foreach (var pending in _pendingNotes)
        {
            pending.collectable?.OnManualReleaseDiscarded(pending.authoredAbsStep);
            pending.track?.NotifyNoteDiscarded(pending.burstId, pending.authoredAbsStep);
        }
        _pendingNotes.Clear();

        _releaseButtonHeld = false;
        _lastArmWasFromHold = false;
        ReleaseTrackLock();
        DestroyVehicleTether();
    }

    private void DestroyVehicleTether()
    {
        if (_vehicleTether == null) return;
        Destroy(_vehicleTether.gameObject);
        _vehicleTether = null;

        if (gfm == null) gfm = GameFlowManager.Instance;
        gfm?.noteViz?.ClearManualReleaseCue(transform);
    }

    private void ResolvePlaybackNote(PendingCollectedNote p, int atStep, out int midi, out int dur)
    {
        midi = p.collectedMidi;
        dur  = p.track.ResolveTemplateDuration(atStep, p.durationTicks);
    }

    private void DiscardPendingNote(PendingCollectedNote p)
    {
        _pendingNotes.Dequeue();
        if (p.collectable != null) p.collectable.OnManualReleaseDiscarded(p.authoredAbsStep);
        p.track.NotifyNoteDiscarded(p.burstId, p.authoredAbsStep);

        // Tear the tether down synchronously here rather than waiting on the next
        // TickNoteTrail() tick — Vehicle and InstrumentTrack have no declared execution
        // order, so leaving this to "notice nothing's left next Update" races against
        // InstrumentTrack's own EnqueueNextFrame-deferred placeholder-marker removal.
        if (_pendingNotes.Count == 0 && _armedReleases.Count == 0)
            DestroyVehicleTether();
    }

    // Enqueue a collected note for manual release. Returns true if queued.
    private bool EnqueuePendingCollectedNote(PendingCollectedNote p)
    {
        int cap = Mathf.Max(1, vehicleConfig.manualReleaseQueueCapacity);

        // Defensive only: Collectable.OnTriggerEnter2D refuses pickups once the queue is full
        // (IsManualReleaseQueueFull → the note bounces off), so this should never run. If some
        // other path enqueues past capacity, fall back to dropping the oldest.
        while (_pendingNotes.Count >= cap)
        {
            var dropped = _pendingNotes.Dequeue();
            if (dropped.collectable != null)
                dropped.collectable.OnManualReleaseDiscarded(dropped.authoredAbsStep);
            dropped.track?.NotifyNoteDiscarded(dropped.burstId, dropped.authoredAbsStep);
        }

        AcquireTrackLock(p.track);
        _pendingNotes.Enqueue(p);
        return true;
    }


    public bool HasCapturedCollectablesPendingRelease()
    {
        return _pendingNotes.Count > 0 || _armedReleases.Count > 0;
    }

    // Back-compat with earlier patches / external callers.
    public bool EnqueuePendingNote(PendingCollectedNote p) => EnqueuePendingCollectedNote(p);

    /// <summary>Read-only snapshot of the manual-release timing window for the head queued note.</summary>
    public struct ReleaseWindowState
    {
        public bool            hasPendingNote;
        public bool            isOpen;            // a press right now would be accepted
        public InstrumentTrack track;
        public int             targetAbsStep;     // placeholder the note would land on
        public float           secondsUntilOpen;  // 0 when already open
        public float           secondsUntilClose; // time to the end of the grace period after the beat
    }

    /// <summary>
    /// Mirrors the pass/fail window math in <see cref="TryReleaseQueuedNote"/> without touching any
    /// state (no dequeue, discard, sacrifice or arming). Used by the tutorial to time its "Now!" cue.
    /// KEEP IN SYNC with TryReleaseQueuedNote's gate: target pick, fwd, armSteps, grace.
    /// </summary>
    public bool TryGetReleaseWindowState(out ReleaseWindowState s)
    {
        s = default;
        if (_pendingNotes.Count <= 0) return false;
        s.hasPendingNote = true;

        var p = _pendingNotes.Peek();
        if (p.track == null || p.track.controller == null || p.track.drumTrack == null) return true;
        if (!p.track.controller.TryGetRawPlayheadAbsStep(out double rawAbs, out int floorAbs, out int totalSteps)) return true;

        if (gfm == null) gfm = GameFlowManager.Instance;
        var viz = (gfm != null) ? gfm.noteViz : null;
        if (viz == null) return true;

        var spokenFor = new HashSet<int>();
        foreach (var ar in _armedReleases) spokenFor.Add(ar.targetAbsStep);

        int effectiveTotal = Mathf.Max(totalSteps, p.track.GetTotalSteps());
        if (!viz.TryGetNextUnlitStepExcluding(p.track, rawAbs, effectiveTotal, spokenFor, out int target)) return true;

        double fwd = (target - rawAbs + effectiveTotal) % effectiveTotal;
        double stepDur = ComputeStepDuration(p.track.drumTrack, effectiveTotal);
        float armSteps = vehicleConfig.EffectiveArmAheadSteps(stepDur);
        float grace = vehicleConfig.manualReleaseGracePeriodSteps;

        bool open = fwd <= armSteps || (grace > 0f && (effectiveTotal - fwd) <= grace);
        if (!open && viz.TryGetNearestUnlitStepExcluding(p.track, rawAbs, effectiveTotal, spokenFor, out int nearest, out double nearestFwd))
        {
            if (nearestFwd <= armSteps || (grace > 0f && (effectiveTotal - nearestFwd) <= grace))
            {
                target = nearest; fwd = nearestFwd; open = true;
            }
        }

        s.track = p.track;
        s.targetAbsStep = target;
        s.isOpen = open;
        s.secondsUntilOpen = open ? 0f : (float)(System.Math.Max(0.0, fwd - armSteps) * stepDur);
        // Past the beat (fwd wrapped to ~total) means we're in the grace tail: close = remaining grace.
        double afterBeat = effectiveTotal - fwd;
        s.secondsUntilClose = open
            ? (float)((afterBeat <= grace ? System.Math.Max(0.0, grace - afterBeat) : fwd + grace) * stepDur)
            : 0f;
        return true;
    }

    public const float ReleaseVelocityMin = 40f;
    public const float ReleaseVelocityMax = 127f;

    /// <summary>
    /// Commit velocity for a release made now, given the playhead's distance to the target step:
    /// <paramref name="fwdSteps"/> ahead of it (arm window) or <paramref name="backSteps"/> past it
    /// (grace). Rises from ReleaseVelocityMin as the window opens to ReleaseVelocityMax on the step.
    /// Returns false (velocity = min) outside both windows. Shared with the note wave's open-slot
    /// preview (NoteVisualizer.Wave) so the slot height always matches what a release commits.
    /// </summary>
    public static bool TryGetReleaseWindowVelocity(double fwdSteps, double backSteps, float armSteps, float graceSteps, out float velocity127)
    {
        bool inAhead = fwdSteps <= armSteps;
        bool inGrace = graceSteps > 0f && backSteps <= graceSteps;
        float t = inAhead
            ? 1f - Mathf.Clamp01((float)(fwdSteps / Mathf.Max(0.001f, armSteps)))
            : inGrace
                ? 1f - Mathf.Clamp01((float)(backSteps / Mathf.Max(0.001f, graceSteps)))
                : 0f;
        velocity127 = Mathf.Lerp(ReleaseVelocityMin, ReleaseVelocityMax, t);
        return inAhead || inGrace;
    }

    public bool TryReleaseQueuedNote(bool allowSacrifice = true)
{
    if (!ManualNoteReleaseEnabled) return false;
    if (_pendingNotes.Count <= 0)
    {
        // A real press (not the hold-cascade retry) with nothing carried: let the tutorial skip its delay.
        if (allowSacrifice) TutorialEvents.RaiseCommitPressedWithoutNote();
        return false;
    }

    if (gfm == null) gfm = GameFlowManager.Instance;
    var viz = (gfm != null) ? gfm.noteViz : null;

    // Peek first — only dequeue once we know the window passes.
    // Outside the window: the hold-cascade retry (allowSacrifice=false) leaves the note queued
    // so the cue stays visible; a real press sacrifices it (25% fuel refund → time bomb), by design.
    var p = _pendingNotes.Peek();
    if (p.track == null || p.track.controller == null || p.track.drumTrack == null)
    {
        _pendingNotes.Dequeue();
        if (p.collectable != null) p.collectable.OnManualReleaseConsumed();
        viz?.ClearManualReleaseCue(transform);
        return false;
    }

    if (!p.track.controller.TryGetRawPlayheadAbsStep(out double rawAbs, out int floorAbs, out int totalSteps))
    {
        DiscardPendingNote(p);
        CollectEnergy(NoteFuelFor(p.collectable) * .25f);
//sacrifice note to gain small amount of energy instead of specific failure
        //        viz?.BlastManualReleaseCueFailure(transform, p.track, p.authoredAbsStep);
        return false;
    }

    // Build the set of steps already spoken for by in-flight armed releases.
    // These steps have not committed yet so their markers still say isPlaceholder=true,
    // but they are no longer available targets.
    var spokenFor = new HashSet<int>();
    foreach (var ar in _armedReleases)
        spokenFor.Add(ar.targetAbsStep);

    int effectiveTotal = Mathf.Max(totalSteps, p.track.GetTotalSteps());

    // Find nearest forward unlit placeholder that isn't already armed.
    if (viz == null || !viz.TryGetNextUnlitStepExcluding(p.track, rawAbs, effectiveTotal, spokenFor, out int targetAbsStep))
    {
        ResolvePlaybackNote(p, floorAbs, out int midiNoStep, out int durNoStep);
        p.track.PlayOneShotMidi(midiNoStep, p.velocity127, durNoStep);
        DiscardPendingNote(p);
        if (p.collectable != null) CollectEnergy(NoteFuelFor(p.collectable) * .25f);

        //        viz?.BlastManualReleaseCueFailure(transform, p.track, p.authoredAbsStep);
        CollectionSoundManager.Instance?.PlayReleaseFailure();
        return false;
    }

    double fwdToTarget = (targetAbsStep - rawAbs + effectiveTotal) % effectiveTotal;

    // Hoist stepDur here so effectiveArmSteps can use it for the minimum-seconds floor,
    // and so the arm-lock path below can reuse it without a second GetLoopLengthInSeconds call.
    double stepDur = ComputeStepDuration(p.track.drumTrack, effectiveTotal);
    float effectiveArmSteps = vehicleConfig.EffectiveArmAheadSteps(stepDur);

    bool inAheadWindow = fwdToTarget <= effectiveArmSteps;
    double backFromTarget = effectiveTotal - fwdToTarget;
    bool inGraceWindow = vehicleConfig.manualReleaseGracePeriodSteps > 0f &&
                         backFromTarget <= vehicleConfig.manualReleaseGracePeriodSteps;
    bool pass = inAheadWindow || inGraceWindow;

    if (!pass && viz != null &&
        viz.TryGetNearestUnlitStepExcluding(p.track, rawAbs, effectiveTotal, spokenFor, out int nearestAbsStep, out double nearestFwd))
    {
        double nearestBack = effectiveTotal - nearestFwd;
        bool nearestPass = nearestFwd <= effectiveArmSteps ||
                           (vehicleConfig.manualReleaseGracePeriodSteps > 0f && nearestBack <= vehicleConfig.manualReleaseGracePeriodSteps);
        if (nearestPass)
        {
            targetAbsStep = nearestAbsStep;
            fwdToTarget = nearestFwd;
            backFromTarget = nearestBack;
            inAheadWindow = fwdToTarget <= effectiveArmSteps;
            inGraceWindow = vehicleConfig.manualReleaseGracePeriodSteps > 0f &&
                            backFromTarget <= vehicleConfig.manualReleaseGracePeriodSteps;
            pass = true;
            if (GameFlowManager.VerboseLogging) Debug.Log($"[RELEASE_RETARGET] oldTarget rejected, newTarget={targetAbsStep} rawAbs={rawAbs:F2} fwd={fwdToTarget:F2} back={backFromTarget:F2} PASS=True");
        }
    }
    if (GameFlowManager.VerboseLogging) Debug.Log($"[RELEASE_GATE] target={targetAbsStep} rawAbs={rawAbs:F2} fwd={fwdToTarget:F2} back={backFromTarget:F2} window={effectiveArmSteps:F1} grace={vehicleConfig.manualReleaseGracePeriodSteps:F1} effectiveTotal={effectiveTotal} PASS={pass}");

    if (!pass)
    {
        // Hold-cascade callers pass allowSacrifice=false: leave the note in queue so it
        // can be armed on a later tick when its step enters the window.
        if (!allowSacrifice) return false;

        if (GameFlowManager.VerboseLogging) Debug.Log($"[SACRIFICE] target={targetAbsStep} rawAbs={rawAbs:F2} fwd={fwdToTarget:F2} — note sacrificed outside timing window");
        ResolvePlaybackNote(p, targetAbsStep, out int midiToPlay, out int durToPlay);
        p.track.PlayOneShotMidi(midiToPlay, p.velocity127, durToPlay);
        DiscardPendingNote(p);
        viz?.ClearManualReleaseCue(transform);
        if (p.collectable != null) CollectEnergy(NoteFuelFor(p.collectable) * .25f);
        return false;
    }

    // Window passed — now consume the note.
    _pendingNotes.Dequeue();

    bool lateGracePass = inGraceWindow && !inAheadWindow;

    // Timing-based velocity: earliest window open = ReleaseVelocityMin, exact step = ReleaseVelocityMax.
    TryGetReleaseWindowVelocity(fwdToTarget, backFromTarget, effectiveArmSteps,
        vehicleConfig.manualReleaseGracePeriodSteps, out float releaseVelocity);

    if (pass && vehicleConfig.manualReleaseUseArmLock && !lateGracePass)
    {
        // stepDur and leaderBins already computed above for the gate checks.
        double gapDsp  = fwdToTarget * stepDur;

        _armedReleases.Enqueue(new ArmedRelease
        {
            note            = p,
            targetAbsStep   = targetAbsStep,
            totalAbsSteps   = effectiveTotal,
            gapDurationDsp  = gapDsp,
            releaseVelocity = releaseVelocity
        });
        return true;
    }

    if (pass)
    {
        CommitManualReleaseAtStep(p, targetAbsStep, releaseVelocity);
        viz?.ClearManualReleaseCue(transform);
        return true;
    }

    // Defensive guard: all non-pass paths should have returned above.
    if (GameFlowManager.VerboseLogging) Debug.Log($"[RELEASE_BLOCKED] target={targetAbsStep} rawAbs={rawAbs:F2} fwd={fwdToTarget:F2} window={effectiveArmSteps:F1} PASS=False commitSkipped=True");
    return false;
}
}
