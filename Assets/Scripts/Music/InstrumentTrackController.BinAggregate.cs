using UnityEngine;

// Cross-track bin-content aggregate for the drum breadth axis (see DrumTrack.BeatIntensity.cs).
public partial class InstrumentTrackController
{
    // Fraction of allocated bins (across all live tracks) that are also filled.
    // Denominator is allocated-bin count, not maxLoopMultiplier*trackCount, because
    // allocation (current structure), not capacity, is what breadth measures fill against.
    public float GetBinCompletionFraction()
    {
        if (tracks == null || tracks.Length == 0) return 0f;

        int allocated = 0, filled = 0;
        foreach (var t in tracks)
        {
            if (t == null) continue;
            int hiAlloc = t.GetHighestAllocatedBin();
            for (int b = 0; b <= hiAlloc; b++)
            {
                allocated++;
                if (t.IsBinFilled(b)) filled++;
            }
        }
        return allocated > 0 ? Mathf.Clamp01(filled / (float)allocated) : 0f;
    }

    // Full role coverage: every bin up to the highest one any track has allocated is filled by
    // EVERY track (one track per motif voice). Unlike GetBinCompletionFraction, a track that
    // hasn't allocated a bin counts as missing there. Gates IntensityClipTag.requiresFullCoverage.
    public bool HasFullRoleCoverage()
    {
        if (tracks == null || tracks.Length == 0) return false;

        int hi = -1;
        foreach (var t in tracks)
            if (t != null) hi = Mathf.Max(hi, t.GetHighestAllocatedBin());
        if (hi < 0) return false;

        for (int b = 0; b <= hi; b++)
            foreach (var t in tracks)
                if (t != null && !t.IsBinFilled(b)) return false;
        return true;
    }

    public InstrumentTrack FindTrackForRole(MusicalRole role)
    {
        if (tracks == null) return null;
        foreach (var t in tracks)
            if (t != null && t.assignedRole == role) return t;
        return null;
    }
}
