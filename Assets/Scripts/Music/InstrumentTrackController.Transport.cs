using UnityEngine;

// Transport/timing: derives the current audible bin from DSP time, plus leader-bin resync.
public partial class InstrumentTrackController
{
    /// <summary>
    /// Single source of truth for which bin is currently audible, derived from DSP time and the
    /// drum's <see cref="TransportClock"/> (bar = one bin).
    /// </summary>
    public TransportFrame GetTransportFrame()
    {
        var drum = Gfm?.activeDrumTrack;
        if (drum == null) return default;

        double dspNow = AudioSettings.dspTime;

        // Short-circuit: if called multiple times within the same DSP sample (multiple tracks per frame),
        // return the cached result instead of recalculating.
        // Also invalidate if leaderStartDspTime advanced mid-frame (loop boundary fired after some
        // InstrumentTracks already ran Update), which would cause stale barIndex + fresh start mismatch.
        var clk = drum.Clock;
        double leaderDspNow = clk.AnchorDsp;
        if (_hasLastTransport && dspNow == _lastTransportDsp && leaderDspNow == _lastTransportLeaderDsp)
            return _lastTransport;

        double start = leaderDspNow;
        if (start <= 0.0) return default;

        double clipLen = clk.BarSec;
        if (clipLen <= 0.0) return default;
        TransportClock.Compare("ITC.TransportFrame.barSec", drum.GetAuthoredBaseLoopSeconds(), clipLen, 1e-4);

        // --- tolerate "start is slightly in the future" due to PlayScheduled lead time ---
        const double kFutureStartEpsilon = 0.050; // 50ms
        double delta = dspNow - start;

        if (delta < 0.0)
        {
            if (delta > -kFutureStartEpsilon)
            {
                dspNow = start;
                delta = 0.0;
            }
            else
            {
                return new TransportFrame
                {
                    barIndex = 0,
                    playheadBin = 0,
                    boundarySerial = drum.GetBoundarySerial()
                };
            }
        }

        int barIndex = (int)System.Math.Floor(delta / clipLen);

        // IMPORTANT: use committed/audible bins, not visual bins.
        int leaderBins = Mathf.Max(1, drum.GetCommittedBinCount());
        int playheadBin = (leaderBins <= 1) ? 0 : (barIndex % leaderBins);

        var tf = new TransportFrame
        {
            barIndex = barIndex,
            playheadBin = playheadBin,
            boundarySerial = drum.GetBoundarySerial()
        };

        _lastTransport = tf;
        _lastTransportDsp = dspNow;
        _lastTransportLeaderDsp = leaderDspNow;
        _hasLastTransport = true;
        return tf;
    }

    /// <summary>
    /// Returns the current playhead position as an absolute step within the current leader loop.
    /// This is a continuous value (rawAbsStep) plus its floor (floorAbsStep) and total length (totalAbsSteps).
    /// Safe to call during transient transport re-wiring; returns false if timing can't be resolved.
    /// </summary>
    public bool TryGetRawPlayheadAbsStep(out double rawAbsStep, out int floorAbsStep, out int totalAbsSteps)
    {
        rawAbsStep = 0;
        floorAbsStep = 0;
        totalAbsSteps = 0;

        var drum = Gfm?.activeDrumTrack;
        if (drum == null) return false;

        // Manual release timing is evaluated on the *leader* loop timeline (all bins), not one bar.
        var clk = drum.Clock;
        if (!clk.IsValid) return false;

        double dspNow = AudioSettings.dspTime;
        totalAbsSteps = clk.LeaderSteps;
        rawAbsStep    = clk.RawStepInLeader(dspNow);
        floorAbsStep  = clk.StepInLeader(dspNow);

        if (TransportClock.CompareEnabled)
        {
            // Pre-clock math: leader length = committed bar × ceil(leaderSteps / committed bar steps).
            double baseLoopLen = drum.GetAuthoredBaseLoopSeconds();
            int binSize = Mathf.Max(1, drum.totalSteps);
            double oldLoop = baseLoopLen * Mathf.Max(1, Mathf.CeilToInt(totalAbsSteps / (float)binSize));
            double oldPos = (dspNow - clk.AnchorDsp) % oldLoop; if (oldPos < 0) oldPos += oldLoop;
            TransportClock.CompareWrapped("ITC.RawPlayheadAbsStep", oldPos / (oldLoop / totalAbsSteps), rawAbsStep, totalAbsSteps, 0.01);
        }
        return true;
    }

    /// <summary>
    /// Immediate re-sync of drum binning + note grid to the committed leader bins.
    /// Call this when a track commits an expand/collapse mid-frame so the UI/audio
    /// cannot spend a whole loop visually desynchronized.
    /// </summary>
    public void ResyncLeaderBinsNow()
    {
        var drum = Gfm?.activeDrumTrack;
        if (drum == null) return;

        int bins = Mathf.Max(1, GetMaxActiveLoopMultiplier());
        drum.SetBinCount(bins);

        if (noteVisualizer != null)
        {
            int baseSteps = Mathf.Max(1, drum.totalSteps);
            noteVisualizer.RequestLeaderGridChange(bins * baseSteps);
        }
    }

    public int GetCommittedLeaderBins()
    {
        var drum = Gfm?.activeDrumTrack;
        if (drum == null) { if (GameFlowManager.VerboseLogging) Debug.Log("[ITC:GET_LEADER_BINS] drum=NULL → returning 1"); return 1; }
        int count = drum.GetCommittedBinCount();
        return Mathf.Max(1, count);
    }

    public float GetEffectiveLoopLengthInSeconds()
    {
        var drum = Gfm != null ? Gfm.activeDrumTrack : null;
        if (drum == null)
            return 0f;

        // BPM-derived, not clip-length-derived: GetAuthoredStepSeconds() reads drumLoopBPM
        // directly (not through EffectiveLoopLengthSec/GetLoopLengthInSeconds(), which would
        // recurse back into this method). A drum clip shorter than one totalSteps bar is
        // expected to loop natively underneath this — see DrumTrack.GetAuthoredBaseLoopSeconds().
        float stepDuration = drum.GetAuthoredStepSeconds();
        if (stepDuration <= 0f)
            return 0f;

        // LeaderSteps already looks at track loopMultipliers
        int leaderSteps = drum.GetLeaderSteps();
        if (leaderSteps <= 0)
            return 0f;

        return stepDuration * leaderSteps;
    }
}
