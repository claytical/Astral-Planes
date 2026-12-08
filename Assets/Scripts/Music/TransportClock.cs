using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One snapshot of the drum transport, taken with <see cref="DrumTrack.Clock"/>. Every "which step
/// / bar / loop position is it at this DSP time" question goes through here, so they all share one
/// anchor and one step length.
///
/// The numbers are the ones DrumTrack's own loop-boundary tick uses:
/// <list type="bullet">
/// <item><see cref="AnchorDsp"/>: start of the current leader loop. DrumTrack advances it by
///   <see cref="LeaderLoopSec"/> at every boundary, falling back to startDspTime before the
///   first boundary.</item>
/// <item><see cref="LeaderLoopSec"/> = EffectiveLoopLengthSec, the loop the boundaries are cut on.</item>
/// <item><see cref="LeaderSteps"/> = GetLeaderSteps(), the bar's steps × the leader multiplier.</item>
/// <item><see cref="StepsPerBar"/>: the committed steps in one bar (bin), i.e. drum.totalSteps, which is
///   also what BinSize() returns. During a deferred step change (until the next deck swap) the
///   leader steps already use the pending count, so LeaderSteps / StepsPerBar can briefly be a
///   different ratio. That matches the pre-clock behaviour.</item>
/// </list>
/// Before 2026-12-07 about ten call sites re-derived these numbers. Some used the clip's bar length,
/// and some used startDspTime (COMPLEXITY_AUDIT.md T2-3).
/// </summary>
public readonly struct TransportClock
{
    public readonly double AnchorDsp;
    public readonly double LeaderLoopSec;
    public readonly int    LeaderSteps;
    public readonly int    StepsPerBar;

    public TransportClock(double anchorDsp, double leaderLoopSec, int leaderSteps, int stepsPerBar)
    {
        AnchorDsp     = anchorDsp;
        LeaderLoopSec = leaderLoopSec;
        LeaderSteps   = Math.Max(1, leaderSteps);
        StepsPerBar   = Math.Max(1, stepsPerBar);
    }

    /// <summary>Anchored, with a usable loop length. False before the drums start.</summary>
    public bool IsValid => AnchorDsp > 0.0 && LeaderLoopSec > 1e-4;

    public double StepSec => LeaderLoopSec / LeaderSteps;
    public double BarSec  => StepSec * StepsPerBar;
    /// <summary>Leader steps ÷ bar steps, rounded (an integer except briefly during a deferred step change).</summary>
    public int    LeaderBars => Math.Max(1, (int)Math.Round(LeaderSteps / (double)StepsPerBar, MidpointRounding.ToEven));

    /// <summary>The same clock read from another anchor (e.g. a cached one while the drums re-anchor).</summary>
    public TransportClock WithAnchor(double anchorDsp) => new TransportClock(anchorDsp, LeaderLoopSec, LeaderSteps, StepsPerBar);

    /// <summary>Seconds since the anchor. Negative while a scheduled start is still ahead.</summary>
    public double Elapsed(double dsp) => dsp - AnchorDsp;

    /// <summary>Seconds into the leader loop, wrapped into [0, LeaderLoopSec).</summary>
    public double PosInLeader(double dsp) => PosMod(Elapsed(dsp), LeaderLoopSec);

    /// <summary>Continuous step position within the leader loop, in [0, LeaderSteps).</summary>
    public double RawStepInLeader(double dsp) => PosInLeader(dsp) / StepSec;

    /// <summary>Whole step within the leader loop, in [0, LeaderSteps).</summary>
    public int StepInLeader(double dsp) => ClampFloor(RawStepInLeader(dsp), LeaderSteps);

    /// <summary>Seconds into the current bar, wrapped into [0, BarSec).</summary>
    public double PosInBar(double dsp) => PosMod(Elapsed(dsp), BarSec);

    /// <summary>Whole step within the current bar, in [0, StepsPerBar).</summary>
    public int StepInBar(double dsp) => ClampFloor(PosInBar(dsp) / StepSec, StepsPerBar);

    /// <summary>Bars since the anchor (unwrapped; negative before a scheduled start).</summary>
    public int BarIndex(double dsp) => (int)Math.Floor(Elapsed(dsp) / BarSec);

    /// <summary>DSP time of step <paramref name="stepsFromAnchor"/> counted from the anchor.</summary>
    public double DspOfStep(double stepsFromAnchor) => AnchorDsp + stepsFromAnchor * StepSec;

    /// <summary>DSP time the current leader loop ends (the next OnLoopBoundary).</summary>
    public double LoopEndDsp => AnchorDsp + LeaderLoopSec;

    public double SecondsToLoopEnd(double dsp) => LeaderLoopSec - PosInLeader(dsp);
    public double SecondsToBarEnd(double dsp)  => BarSec - PosInBar(dsp);

    private static double PosMod(double v, double m)
    {
        if (m <= 0.0) return 0.0;
        double r = v % m;
        return r < 0.0 ? r + m : r;
    }

    private static int ClampFloor(double v, int count)
    {
        int i = (int)Math.Floor(v);
        return i < 0 ? 0 : (i >= count ? count - 1 : i);
    }

    // ------------------------------------------------------------------
    // [CLOCK] migration check (temporary; remove with the old math after a playtest)
    // ------------------------------------------------------------------

    /// <summary>
    /// While true, migrated call sites also compute their pre-clock value and log a [CLOCK] line
    /// when it differs from the clock's beyond <c>tolerance</c>. Editor only.
    /// </summary>
#if UNITY_EDITOR
    public static bool CompareEnabled = true;
#else
    public const bool CompareEnabled = false;
#endif

    private static readonly Dictionary<string, int> s_mismatchCounts = new();

    /// <summary>Logs the first 10 mismatches per site, then every 200th, so a constant offset is visible but not spammy.</summary>
    public static void Compare(string site, double oldValue, double newValue, double tolerance)
    {
        if (!CompareEnabled || Math.Abs(oldValue - newValue) <= tolerance) return;
        s_mismatchCounts.TryGetValue(site, out int n);
        s_mismatchCounts[site] = ++n;
        if (n <= 10 || n % 200 == 0)
            Debug.Log($"[CLOCK] {site} old={oldValue:F5} new={newValue:F5} diff={newValue - oldValue:+0.00000;-0.00000} (mismatch #{n})");
    }

    /// <summary><see cref="Compare"/> for positions on a loop of length <paramref name="period"/> (63.99 vs 0.01 is a 0.02 diff).</summary>
    public static void CompareWrapped(string site, double oldValue, double newValue, double period, double tolerance)
    {
        if (!CompareEnabled || period <= 0.0) return;
        double d = Math.Abs(oldValue - newValue) % period;
        if (Math.Min(d, period - d) <= tolerance) return;
        Compare(site, oldValue, newValue, 0.0);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => s_mismatchCounts.Clear();
}
