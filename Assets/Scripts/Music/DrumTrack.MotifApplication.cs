using System;
using UnityEngine;

/// <summary>How DrumTrack takes a new motif's drums.</summary>
public enum MotifApplyMode
{
    /// <summary>Swap now (only before the transport starts; a running timing change is forced to NextBoundary).</summary>
    Immediate,
    /// <summary>Stage the swap for the next leader-loop boundary (after the motif's phrase length).</summary>
    NextBoundary,
    /// <summary>Stop both decks and restart the transport on the entry clip (hard reset).</summary>
    Restart,
}

public partial class DrumTrack
{
    // Floor for the incoming/outgoing deck crossfade window when ArmPendingDrumLoopForNextLeaderBoundary's
    // fallback engages (see the crossStart collapse check below) — keeps the two decks from converging
    // in near-zero time even under a stale-timing race.
    private const double kMinFadeWindowSec = 0.025;

    // ── Continuous motif handoff ────────────────────────────────────────────
    // Set by PrepareContinuousHandoff when the next motif shares this one's BPM and steps: the
    // transport is not restarted, ApplyMotif arms the new motif's intensity clip nearest the one
    // playing (not an entry loop), and BeginOrContinueMotifTransport leaves the clock alone.
    private bool _continuousHandoff;
    private float _handoffDepth01, _handoffBreadth01, _handoffPressure01;

    public bool IsContinuousHandoff => _continuousHandoff;

    /// <summary>True when the transport can run straight on into <paramref name="next"/>.</summary>
    public bool CanContinueInto(MotifProfile next)
    {
        if (!_started || next == null || _pendingTimingValid) return false;
        return Mathf.Abs(next.bpm - drumLoopBPM) <= 0.001f && Mathf.Max(1, next.stepsPerLoop) == totalSteps;
    }

    /// <summary>
    /// Call before InstrumentTrackController.BeginNewMotif / PTM.StartChapter at a motif change.
    /// Arms a seamless handoff when timing matches; otherwise clears it (hard restart as before).
    /// </summary>
    public bool PrepareContinuousHandoff(MotifProfile next, string who)
    {
        _continuousHandoff = CanContinueInto(next);
        if (!_continuousHandoff) return false;

        // Match by the clip that's playing: its tag in the outgoing motif gives the target point.
        // Off-tag (e.g. still on an entry loop) → the live smoothed axes.
        _handoffDepth01 = _lastDepth01;
        _handoffBreadth01 = _lastBreadth01;
        _handoffPressure01 = _lastPressure01;
        if (_intensityTags != null && _currentDrumClip != null)
        {
            foreach (var t in _intensityTags)
            {
                if (t.clip != _currentDrumClip) continue;
                _handoffDepth01 = t.depth01;
                _handoffBreadth01 = t.breadth01;
                _handoffPressure01 = t.pressure01;
                break;
            }
        }

        if (GameFlowManager.VerboseLogging) Debug.Log($"[DRUM] continuous handoff armed by {who}: {(_motif ? _motif.motifId : "null")} → {next.motifId} " +
                  $"clip={(_currentDrumClip ? _currentDrumClip.name : "null")} axes=({_handoffDepth01:F2},{_handoffBreadth01:F2},{_handoffPressure01:F2})");
        return true;
    }

    /// <summary>
    /// Motif play-start. After a continuous handoff the drums keep running on their grid (no step-0
    /// reset); otherwise identical to BeginMotifTransport.
    /// </summary>
    public void BeginOrContinueMotifTransport(string who)
    {
        if (_continuousHandoff && _started)
        {
            _continuousHandoff = false;
            if (logBeatSeqGates || GameFlowManager.VerboseLogging)
                Debug.Log($"[DRUM] ContinueMotifTransport by {who}: motif={(_motif ? _motif.motifId : "null")} clip={(_currentDrumClip ? _currentDrumClip.name : "null")} pending={(_pendingDrumLoop ? _pendingDrumLoop.name : "none")}");
            return;
        }
        BeginMotifTransport(who);
    }

    private AudioClip ChooseEntryClip()
    {
        if (_entryLoops == null || _entryLoops.Count == 0) return null;
        int i = UnityEngine.Random.Range(0, _entryLoops.Count);
        return _entryLoops[i];
    }

    // Nearest-match selection: picks whichever tagged clip's (depth,breadth,pressure) target
    // is closest to the live-computed axis point. Squared distance avoids a sqrt per
    // candidate since only comparisons are needed. Ties resolve to the first-in-list entry,
    // matching the determinism guarantee this pool needs (same as GetConfigForRoleAtBin).
    // excludeClip lets a caller drop the currently-overstaying clip (see IntensityClipTag.
    // maxConsecutiveLoopSeconds) out of the search so a different tag can take over.
    // requiresFullCoverage tags (double-time tier) are skipped unless allowCoverageGated.
    private AudioClip ResolveNearestIntensityClip(float depth01, float breadth01, float pressure01,
                                                  AudioClip excludeClip = null, bool allowCoverageGated = false)
    {
        if (_intensityTags == null || _intensityTags.Count == 0) return null;

        float bestDist = float.MaxValue;
        AudioClip best = null;
        for (int i = 0; i < _intensityTags.Count; i++)
        {
            var t = _intensityTags[i];
            if (t.clip == null) continue;
            if (excludeClip != null && t.clip == excludeClip) continue;
            if (t.requiresFullCoverage && !allowCoverageGated) continue;
            float dd = depth01 - t.depth01;
            float db = breadth01 - t.breadth01;
            float dp = pressure01 - t.pressure01;
            float dist = dd * dd + db * db + dp * dp;
            if (dist < bestDist)
            {
                bestDist = dist;
                best = t.clip;
            }
        }
        return best;
    }

    // Looks up the authored max-consecutive-loop cap for a given clip (0 = no cap). If
    // multiple tags reference the same physical clip, only the first match is consulted.
    private float GetMaxConsecutiveLoopSeconds(AudioClip clip)
    {
        if (_intensityTags == null || clip == null) return 0f;
        for (int i = 0; i < _intensityTags.Count; i++)
            if (_intensityTags[i].clip == clip) return _intensityTags[i].maxConsecutiveLoopSeconds;
        return 0f;
    }

    // Decodes this motif's drum clips up front (well ahead of ArmPendingDrumLoopForNextLeaderBoundary
    // scheduling them), so the dual-deck crossfade never has to decode a cold CompressedInMemory
    // clip in the ~50-150ms window between clip assignment and PlayScheduled.
    private void PreloadMotifDrumClips()
    {
        if (_entryLoops != null)
        {
            for (int i = 0; i < _entryLoops.Count; i++)
                PreloadClip(_entryLoops[i]);
        }
        if (_intensityTags != null)
        {
            for (int i = 0; i < _intensityTags.Count; i++)
                PreloadClip(_intensityTags[i].clip);
        }
    }

    private void PreloadClip(AudioClip clip)
    {
        if (clip == null || _preloadedClips.Contains(clip)) return;
        clip.LoadAudioData();
        _preloadedClips.Add(clip);
    }

    // What changed between the motif playing and the one being applied (computed once per apply).
    private readonly struct MotifDelta
    {
        public readonly bool  Changed, StepsChanged, BpmChanged;
        public readonly int   OldSteps;
        public readonly float OldBpm;
        public bool TimingChanged => StepsChanged || BpmChanged;

        public MotifDelta(MotifProfile oldMotif, MotifProfile motif, int currentSteps, float currentBpm)
        {
            Changed      = oldMotif != motif;
            StepsChanged = motif != null && oldMotif != null && oldMotif.stepsPerLoop != motif.stepsPerLoop;
            BpmChanged   = motif != null && oldMotif != null && Mathf.Abs(oldMotif.bpm - motif.bpm) > 0.001f;
            OldSteps     = oldMotif != null ? oldMotif.stepsPerLoop : currentSteps;
            OldBpm       = oldMotif != null ? oldMotif.bpm : currentBpm;
        }
    }

    private void ApplyMotif(MotifProfile motif, MotifApplyMode mode, string who)
    {
        string incomingId = motif ? motif.motifId : "null";
        TrackMotifApplication(incomingId, who);

        var delta = new MotifDelta(_motif, motif, totalSteps, drumLoopBPM);
        bool restart = mode == MotifApplyMode.Restart;

        bool handoff = _continuousHandoff && _started && !restart;
        bool wasLatched = _carryLatched;
        CommitMotifRefs(motif, delta, restart);

        AudioClip clip;
        if (handoff)
        {
            // Seamless motif change: no entry window, keep the carry latch, and cross to the
            // incoming motif's intensity clip nearest the one playing now. The incoming motif's
            // bins start empty, so coverage-gated (double-time) tags aren't eligible yet.
            _carryLatched = wasLatched;
            _entryLoopsRemaining = 0;
            _lastDepth01 = _handoffDepth01;
            _lastBreadth01 = _handoffBreadth01;
            _lastPressure01 = _handoffPressure01;
            clip = ResolveNearestIntensityClip(_handoffDepth01, _handoffBreadth01, _handoffPressure01)
                   ?? ChooseEntryClip();
        }
        else
        {
            clip = ChooseEntryClip();
        }

        mode = ResolveTimingCommit(motif, mode, delta, clip, who);

        if (handoff && (clip == null || clip == _currentDrumClip))
        {
            // Already on the right clip (or nothing to cross to): keep it rolling, cancel any armed swap.
            if (_pendingDrumLoopDspStart <= 0.0) { _pendingDrumLoop = null; _pendingDrumLoopArmed = false; }
            if (GameFlowManager.VerboseLogging) Debug.Log($"[DRUM][MOTIF] handoff keeps clip={(_currentDrumClip ? _currentDrumClip.name : "null")} by {who}");
            return;
        }
        ScheduleClipChange(clip, mode, who);
    }

    private void TrackMotifApplication(string incomingId, string who)
    {
        double dspNow = AudioSettings.dspTime;
        if (_lastApplyMotifId == incomingId && _lastApplyMotifDsp > 0 && (dspNow - _lastApplyMotifDsp) < 10.0)
        {
            Debug.LogWarning(
                $"[DRUM][MOTIF][SPAM] Reapplying motif={incomingId} within {(dspNow - _lastApplyMotifDsp):F3}s by {who}\n" +
                Environment.StackTrace
            );
        }
        _lastApplyMotifId  = incomingId;
        _lastApplyMotifDsp = dspNow;
        _motifSetSerial++;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[DRUM][MOTIF][SET#{_motifSetSerial}] by {who}: incoming motif={incomingId}");
    }

    private void CommitMotifRefs(MotifProfile motif, MotifDelta delta, bool restartTransport)
    {
        _motif               = motif;
        _entryLoops          = _motif?.Audio.entryDrumLoops;
        _intensityTags       = _motif?.Audio.intensityClipTags;
        _driveFromDensity    = _motif != null && _motif.Audio.driveBeatsFromDensity;

        PreloadMotifDrumClips();

        // Carry latch is one-way for the session: survives motif changes unless the incoming
        // motif opts into re-arming the intro hold. A hard transport restart always re-arms.
        if (restartTransport || (delta.Changed && _motif != null && _motif.Audio.resetFirstCarryOnStart))
            _carryLatched = false;

        // Only reset entry window and intensity sampling when the motif actually changed,
        // OR when restartTransport forces hard-reset semantics.
        if (delta.Changed || restartTransport)
        {
            ClearBassDropState();
            _entryLoopsRemaining  =_motif != null ? Mathf.Max(0, _motif.Audio.entryLoopCount) : 0;
            // Preserve intensity when timing is identical — same BPM/steps means no perceptual
            // discontinuity and resetting would cause a spurious intensity dip.
            if (delta.TimingChanged)
            {
                _lastDepth01 = 0f;
                _lastBreadth01 = 0f;
                _lastPressure01 = 0f;
            }
        }

        if (_motif == null) return;
        if (!_motif.Audio.driveBeatsFromDensity)
            Debug.LogWarning($"[DRUM][MOTIF] Motif {_motif.motifId} has driveBeatsFromDensity=FALSE. Beat intensity will never run.");
        int entryCt = _motif.Audio.entryDrumLoops?.Count ?? 0;
        int tagCt   = _motif.Audio.intensityClipTags?.Count ?? 0;
        if (entryCt == 0) Debug.LogWarning($"[DRUM][MOTIF] Motif {_motif.motifId} has 0 entryDrumLoops.");
        if (tagCt   == 0) Debug.LogWarning($"[DRUM][MOTIF] Motif {_motif.motifId} has 0 intensityClipTags. Intensity changes cannot occur.");
    }

    // Applies deferred or immediate timing depending on transport state.
    // Returns the mode ScheduleClipChange should use: Immediate is forced to NextBoundary when
    // the timing changes on a running transport.
    private MotifApplyMode ResolveTimingCommit(MotifProfile motif, MotifApplyMode mode, MotifDelta delta,
        AudioClip clip, string who)
    {
        int oldSteps = delta.OldSteps;
        float oldBpm = delta.OldBpm;
        bool restartTransport = mode == MotifApplyMode.Restart;
        if (_started && delta.TimingChanged && !restartTransport)
        {
            // Timing changed while transport is running — must arm at boundary to avoid mismatch.
            if (mode == MotifApplyMode.Immediate)
            {
                Debug.LogWarning(
                    $"[DRUM][MOTIF] Timing changed (steps {oldSteps}->{(motif ? motif.stepsPerLoop : oldSteps)}, " +
                    $"bpm {oldBpm}->{(motif ? motif.bpm : oldBpm)}) with mode Immediate on a running transport. " +
                    $"Forcing NextBoundary to avoid transport mismatch."
                );
                mode = MotifApplyMode.NextBoundary;
            }

            _pendingBpm         = motif != null ? motif.bpm : drumLoopBPM;
            _pendingTotalSteps  = motif != null ? motif.stepsPerLoop : totalSteps;
            _pendingTimingValid = true;

            if (GameFlowManager.VerboseLogging) Debug.Log(
                $"[DRUM][MOTIF] ApplyMotif(DEFERRED TIMING) by {who}: motif={(motif ? motif.motifId : "null")} " +
                $"steps {oldSteps}->{_pendingTotalSteps} bpm {oldBpm}->{_pendingBpm} " +
                $"clip={(clip ? clip.name : "null")} mode={mode} motifChanged={delta.Changed}"
            );
        }
        else
        {
            // Safe to commit timing immediately: not yet started, restartTransport, or no timing change.
            if (_motif != null)
            {
                drumLoopBPM = _motif.bpm;
                totalSteps  = _motif.stepsPerLoop;
            }
            _pendingTimingValid = false;

            if (GameFlowManager.VerboseLogging) Debug.Log(
                $"[DRUM][MOTIF] ApplyMotif by {who}: motif={(_motif ? _motif.motifId : "null")} " +
                $"entryLoops={_entryLoops?.Count ?? 0} intensityTags={_intensityTags?.Count ?? 0} " +
                $"entryLoopRemaining={_entryLoopsRemaining} drive={_driveFromDensity} " +
                $"bpm={drumLoopBPM} steps={totalSteps} clip={(clip ? clip.name : "null")} " +
                $"mode={mode} motifChanged={delta.Changed}"
            );
        }

        return mode;
    }

    // Applies clip to the transport: Restart hard-restarts the decks; otherwise a pending swap is
    // set up, armed for the next leader boundary when mode is NextBoundary.
    private void ScheduleClipChange(AudioClip clip, MotifApplyMode mode, string who)
    {
        bool armAtNextBoundary = mode == MotifApplyMode.NextBoundary;
        if (clip == null)
        {
            Debug.LogWarning($"[DRUM][MOTIF] No entry clip available for motif '{(_motif ? _motif.motifId : "null")}' (by {who}).");
            return;
        }

        WarnIfClipTimingMismatch(_motif, clip);

        if (!_started)
            return;

        if (mode == MotifApplyMode.Restart)
        {
            try { if (_activeDrum != null) _activeDrum.Stop(); } catch { }
            try { if (_inactiveDrum != null) _inactiveDrum.Stop(); } catch { }
            _pendingDrumLoop = null;
            _pendingDrumLoopArmed = false;

            if (_motif != null)
            {
                drumLoopBPM = _motif.bpm;
                totalSteps  = _motif.stepsPerLoop;
            }
            _pendingTimingValid = false;

            EnsureDualDrumSources();
            if (_activeDrum == null) return;

            _activeDrum.clip = clip;
            _activeDrum.loop = true;
            _activeDrum.volume = MotifDrumVolume();
            _clipLengthSec = Mathf.Max(clip.length, 0f);
            _clockClipSec = DrumClock.ClipSeconds(clip);

            double dspStart = AudioSettings.dspTime + 0.05;
            _activeDrum.PlayScheduled(dspStart);
            drumAudioSource = _activeDrum;
            startDspTime = dspStart;
            leaderStartDspTime = dspStart;
            _currentDrumClip = clip;
            return;
        }

        if (_pendingDrumLoopDspStart > 0.0)
        {
            // A swap is already physically scheduled (inactive deck has a PlayScheduled call
            // pending). Remember the latest target but don't touch the decks again until that
            // swap finishes — stomping it here would desync the in-flight PlayScheduled/
            // SetScheduledEndTime pair.
            if (GameFlowManager.VerboseLogging) Debug.Log($"[DRUM] ScheduleClipChange: swap already in-flight for dsp={_pendingDrumLoopDspStart:F3}; deferring new target clip={clip.name}");
            _pendingDrumLoop = clip;
            _pendingDrumLoopArmed = armAtNextBoundary;
            _pendingSwapPhraseTarget = ResolvePhraseLengthLoops(_motif);
            return;
        }

        _pendingDrumLoop = clip;
        _pendingDrumLoopArmed = armAtNextBoundary;
        _pendingSwapPhraseTarget = ResolvePhraseLengthLoops(_motif);
        _pendingSwapLoopsElapsed = 0;
    }

    // Resolves how many completed leader-loop boundaries to wait before an armed swap is
    // allowed to fire, so a transition gets a full musical phrase of runway instead of
    // arming after just one bar. Per-motif override wins; falls back to the config default.
    private int ResolvePhraseLengthLoops(MotifProfile motif)
    {
        int overrideVal = motif != null ? motif.phraseLengthLoopsOverride : 0;
        if (overrideVal > 0) return overrideVal;
        return config != null ? Mathf.Max(1, config.defaultTransitionPhraseLengthLoops) : 1;
    }

    // Runtime counterpart to MotifProfile.ValidateTimingAgainstClips — needed because
    // intensityClipTags are chosen dynamically (ResolveNearestIntensityClip) and won't
    // re-trigger OnValidate. Whole-number ratios either way are fine (MotifProfile.ClipFitsPhrase).
    // Small mismatches inside the tolerance are harmless: the clip is the loop clock (DrumClock),
    // so a slightly long/short clip just nudges the effective tempo. But when a motif's clips
    // differ in length, the grid shifts at each intensity swap — keep one length per motif.
    private void WarnIfClipTimingMismatch(MotifProfile motif, AudioClip clip)
    {
        if (motif == null || clip == null || clip.length <= 0f || motif.bpm <= 0f || motif.stepsPerLoop <= 0) return;
        float impliedLoopSec = motif.stepsPerLoop * (60f / motif.bpm) / 4f;
        if (!MotifProfile.ClipFitsPhrase(clip.length, impliedLoopSec, out var expected))
            Debug.LogWarning($"[DRUM][MOTIF][TIMING] motif={motif.motifId} bpm={motif.bpm} stepsPerLoop={motif.stepsPerLoop} implies phrase={impliedLoopSec:F3}s (nearest valid length: {expected}) but clip '{clip.name}' is {clip.length:F3}s. The clip sets the loop clock, so this motif will play off-tempo.");
    }

    public void SetMotifBeatSequence(MotifProfile motif, MotifApplyMode mode, string who) =>
        ApplyMotif(motif, mode, who);

    private void ArmPendingDrumLoopForNextLeaderBoundary(double nextBoundaryDsp, double effectiveLoopLen)
    {
        if (!_pendingDrumLoopArmed || _pendingDrumLoop == null)
            return;

        EnsureDualDrumSources();
        if (_activeDrum == null || _inactiveDrum == null)
            return;

        double dspNow = AudioSettings.dspTime;

        // We *want* to change near the leader boundary, but we must not cut a looping drum clip mid-bar.
        // So: pick a swap time at/after nextBoundaryDsp that lands on a drum-bar boundary (clip boundary).
        double swapDsp = nextBoundaryDsp;

        if (_activeDrum.clip != null && _activeDrum.clip.length > 0.0001f)
        {
            double barLen = _activeDrum.clip.length;

            // Anchor bar counting off the current *leader* start so swaps stay musically consistent.
            // IMPORTANT: do NOT re-anchor leaderStartDspTime to a FUTURE swap time (that freezes transport).
            double t = swapDsp - leaderStartDspTime;
            if (t < 0) t = 0;

            // Tolerance: t is BPM-derived (float EffectiveLoopLengthSec) while barLen is the clip's
            // own float length. When they describe the same bar but t lands 1 ulp above barLen,
            // a bare Ceiling rounds 1.0000001 up to 2 and the swap slips a full bar (a whole loop
            // when clip == loop) late. 5ms is far below any real bar but well above float drift.
            const double kBarAlignToleranceSec = 0.005;
            double bars = System.Math.Ceiling(System.Math.Max(0.0, t - kBarAlignToleranceSec) / barLen);
            swapDsp = leaderStartDspTime + bars * barLen;
        }

        // Safety: must schedule in the future. Reaching this branch means the bar-aligned swapDsp
        // computed above landed at/before dspNow (stale leaderStartDspTime after a frame hitch, or
        // FP drift between this method's barLen and EffectiveLoopLengthSec's independently-computed
        // step duration) — the near-instant fallback below can collapse the crossfade window to ~0
        // and race Unity's PlayScheduled/SetScheduledEndTime DSP-buffer latency, which is a
        // suspected cause of an audible dropout at the swap. Gated behind VerboseLogging since the
        // synchronous console write itself, firing right at the swap instant, was found to compound
        // the audible hiccup — flip verboseLogging on if you need to look for this again.
        if (swapDsp <= dspNow + 0.02)
        {
            if (GameFlowManager.VerboseLogging) Debug.LogWarning($"[DRUM] ArmPendingDrumLoopForNextLeaderBoundary: bar-aligned swapDsp={swapDsp:F3} was <= dspNow={dspNow:F3}+0.02 — falling back to near-instant schedule. clip={_pendingDrumLoop?.name} leaderStartDspTime={leaderStartDspTime:F3}");
            swapDsp = dspNow + 0.08;
        }

        var newClip = _pendingDrumLoop;
        if (newClip == null)
        {
            _pendingDrumLoopArmed = false;
            _pendingSwapLoopsElapsed = 0;
            return;
        }

        // Crossfade window straddling the swap: the incoming deck pre-rolls silently and ramps
        // up while the outgoing deck ramps down, both converging exactly at swapDsp — the
        // bar-aligned instant everything else (SetScheduledEndTime, TickDeckSwap's pointer/
        // timing commit) still keys off unchanged. Only the audio pre-roll start moves earlier.
        float fadeWin = config != null ? Mathf.Max(0f, config.deckCrossfadeSeconds) : 0f;
        fadeWin = Mathf.Min(fadeWin, newClip.length * 0.5f);
        double crossStart = swapDsp - fadeWin;
        if (crossStart <= dspNow + 0.01)
        {
            // Floor is no longer near-zero: PreloadMotifDrumClips() (DrumTrack.MotifApplication.cs)
            // now decodes clips at motif-apply time, well before this method runs, so decode time
            // is no longer part of this race — a real ~25ms fade window is safe to guarantee here.
            double collapsed = System.Math.Max(dspNow + 0.01, swapDsp - kMinFadeWindowSec);
            if (GameFlowManager.VerboseLogging) Debug.LogWarning($"[DRUM] ArmPendingDrumLoopForNextLeaderBoundary: crossfade window collapsed (wanted crossStart={crossStart:F3}, using {collapsed:F3}, swapDsp={swapDsp:F3}) — incoming/outgoing decks converge in {(swapDsp - collapsed):F3}s instead of {fadeWin:F3}s.");
            crossStart = collapsed;
            fadeWin = (float)System.Math.Max(0.0, swapDsp - crossStart);
        }

        _inactiveDrum.clip = newClip;
        _inactiveDrum.loop = true;
        _inactiveDrum.playOnAwake = false;
        _inactiveDrum.volume = 0f;

        // Start the incoming deck fadeWin seconds INTO its own bar rather than at sample 0, so its
        // native loop-wrap — i.e. its own downbeat — lands exactly at swapDsp instead of at
        // crossStart. Starting from sample 0 at crossStart would play the new pattern's opening hits
        // fadeWin seconds before the bar-aligned instant every other system (leaderStartDspTime
        // advancement, InstrumentTrack's note grid, SetScheduledEndTime below) treats as the true
        // downbeat — audible as the drums coming in early, ahead of the instrument note timing.
        // The audible content during the fade-in becomes the tail of the new clip's own bar instead,
        // which is rhythmically continuous since every clip for a motif shares the same bar length.
        _inactiveDrum.time = Mathf.Clamp(newClip.length - fadeWin, 0f, Mathf.Max(0f, newClip.length - 0.0001f));

        // Try to end active at the swap boundary (avoids overlaps)
        try
        {
            _activeDrum.SetScheduledEndTime(swapDsp);
        }
        catch (Exception e)
        {
            Debug.LogError($"[DRUM] SetScheduledEndTime FAILED on active clip={(_activeDrum.clip ? _activeDrum.clip.name : "null")} swapDsp={swapDsp:F3}\n{e}");
        }
        // Schedule the new loop, but DO NOT swap references yet.
        // The currently-audible deck must remain authoritative until swapDsp arrives.
        // Note: assigning .clip above already stopped any prior playback on _inactiveDrum,
        // so there is no need to check isPlaying before calling PlayScheduled.
        _inactiveDrum.PlayScheduled(crossStart);

        _crossfadeBaseVolume = _activeDrum.volume;
        _crossfadeTargetVolume = MotifDrumVolume(); // incoming loop belongs to the (already committed) current motif
        _crossfadeStartDsp = crossStart;
        _crossfadeEndDsp = swapDsp;

        _pendingDrumLoopDspStart = swapDsp;

        // Keep flags so Update() can finalize the deck swap when DSP reaches swapDsp.
        _pendingDrumLoopArmed = false;
        _pendingDrumLoop = null;
        _pendingSwapLoopsElapsed = 0;

        // Full-lifecycle trace, gated behind VerboseLogging — captures the volume baseline this
        // whole ramp is keyed off, useful when chasing an audible-dropout report where the arm
        // itself logged a correct clip but nothing was heard. Previously unconditional; gated
        // since firing this synchronous console write right at the arm instant was itself found
        // to compound the audible hiccup being investigated.
        if (GameFlowManager.VerboseLogging) Debug.LogWarning($"[DRUM][TRACE] Armed swap: newClip={newClip.name} swapDsp={swapDsp:F3} crossStart={crossStart:F3} " +
            $"_crossfadeBaseVolume={_crossfadeBaseVolume:F3} activeDrum={_activeDrum.name}(vol={_activeDrum.volume:F3},mute={_activeDrum.mute},clip={(_activeDrum.clip?_activeDrum.clip.name:"null")}) " +
            $"inactiveDrum={_inactiveDrum.name}(vol={_inactiveDrum.volume:F3},mute={_inactiveDrum.mute},clip={(_inactiveDrum.clip?_inactiveDrum.clip.name:"null")},isPlaying={_inactiveDrum.isPlaying})");

        if (GameFlowManager.VerboseLogging) Debug.Log($"[DRUM] Armed drum loop swap for dsp={swapDsp:F3} clip={newClip.name} crossStart={crossStart:F3}");
    }

    private void ScheduleDrumLoopChange(AudioClip newLoop)
    {
        if (newLoop == null)
        {
            Debug.LogWarning("[DrumTrack] ScheduleDrumLoopChange called with null clip.");
            return;
        }

        // Unlike the entry-clip path (ScheduleClipChange), intensity-tag clips picked here by
        // EvaluateAndScheduleClip never went through this check — a mismatched clip silently
        // redefines EffectiveLoopLengthSec (derived from the clip's real length, not from
        // bpm/stepsPerLoop) the moment it becomes active, which reads as the whole motif's
        // tempo drifting mid-playback instead of a one-off warning at the actual cause.
        WarnIfClipTimingMismatch(_motif, newLoop);

        // If a swap is already scheduled (inactive already has PlayScheduled),
        // DO NOT clear _pendingDrumLoopDspStart, or we will never finalize the swap.
        if (_pendingDrumLoopDspStart > 0.0)
        {
            // If you want, you can remember a "next-next" clip here. For now: ignore.
            if (GameFlowManager.VerboseLogging) Debug.Log($"[DRUM] ScheduleDrumLoopChange ignored; swap already scheduled for dsp={_pendingDrumLoopDspStart:F3} new={newLoop.name}");
            return;
        }

        _pendingDrumLoop = newLoop;
        _pendingDrumLoopArmed = true;

        // Only clear this when we are truly arming a not-yet-scheduled swap.
        _pendingDrumLoopDspStart = -1.0;

        // Unlike ScheduleClipChange's pending-path, this was never setting these — meaning every
        // intensity-tag swap ran the phrase-length gate (TickLoopBoundaries) off whatever stale
        // _pendingSwapPhraseTarget/_pendingSwapLoopsElapsed a PRIOR motif/entry-clip change left
        // behind (or, on a fresh session, the raw field initializers), instead of freshly resolving
        // this motif's actual phraseLengthLoopsOverride. Set them here too so every swap path is
        // consistent and phraseLengthLoopsOverride actually takes effect for intensity swaps.
        _pendingSwapPhraseTarget = ResolvePhraseLengthLoops(_motif);
        _pendingSwapLoopsElapsed = 0;
    }

    private void EnsureDualDrumSources()
    {
        if (drumAudioSource == null)
        {
            Debug.LogError("[DrumTrack] EnsureDualDrumSources: drumAudioSource is null.");
            return;
        }

        // Deck A is ALWAYS the inspector-assigned drumAudioSource.
        if (_drumA == null) _drumA = drumAudioSource;

        // Bus + level come from AudioMixConfig (shared with the carousel preview). Applied once,
        // to deck A before deck B clones it — this method re-runs per motif, and re-applying the
        // volume later would stomp an in-flight crossfade's deck levels. Per-motif level changes
        // after this are applied by the restart paths and the crossfade target.
        var mix = _mixConfigApplied ? null : AudioMixConfig.Instance;
        if (!_mixConfigApplied)
        {
            _sceneDrumVolume = _drumA.volume;
            _drumA.volume = MotifDrumVolume();
        }
        if (mix != null && mix.drumsGroup != null) _drumA.outputAudioMixerGroup = mix.drumsGroup;
        _mixConfigApplied = true;

        var go = _drumA.gameObject;
        var all = go.GetComponents<AudioSource>();

        // Find a different AudioSource to use as Deck B.
        AudioSource candidateB = null;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i] != _drumA)
            {
                candidateB = all[i];
                break;
            }
        }

        if (candidateB == null)
        {
            candidateB = go.AddComponent<AudioSource>();

            // Clone core settings
            candidateB.playOnAwake = false;
            candidateB.outputAudioMixerGroup = _drumA.outputAudioMixerGroup;
            candidateB.volume = _drumA.volume;
            candidateB.pitch = _drumA.pitch;
            candidateB.panStereo = _drumA.panStereo;
            candidateB.spatialBlend = _drumA.spatialBlend;
            candidateB.reverbZoneMix = _drumA.reverbZoneMix;
            candidateB.dopplerLevel = _drumA.dopplerLevel;
            candidateB.spread = _drumA.spread;
            candidateB.rolloffMode = _drumA.rolloffMode;
            candidateB.minDistance = _drumA.minDistance;
            candidateB.maxDistance = _drumA.maxDistance;
            candidateB.priority = _drumA.priority;
        }

        _drumB = candidateB;
        if (mix != null && mix.drumsGroup != null) _drumB.outputAudioMixerGroup = mix.drumsGroup;

        if (_activeDrum == null) _activeDrum = _drumA;
        if (_activeDrum != _drumA && _activeDrum != _drumB) _activeDrum = _drumA;

        _inactiveDrum = (_activeDrum == _drumA) ? _drumB : _drumA;

        drumAudioSource = _activeDrum;
    }

    private void StopAllOtherDrumSources(AudioSource keepPlaying)
    {
        var sources = gameObject.GetComponents<AudioSource>();
        for (int i = 0; i < sources.Length; i++)
        {
            var s = sources[i];
            if (s == null) continue;
            if (s == keepPlaying) continue;

            if (s.isPlaying)
            {
                try { s.Stop(); } catch { }
            }
        }
    }
}
