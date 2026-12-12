using UnityEngine;

/// <summary>
/// The drum clip is the loop clock. The drum decks loop natively (AudioSource.loop), so the step
/// grid must come from the playing clip's real length or the two drift apart every loop (a C78 mp3
/// that is 13 ms longer than its BPM implies slides ~190 ms a minute against the playhead).
///
/// BPM / stepsPerLoop only pick the whole-number ratio between clip and bar, so a clip can be a
/// fraction of the bar (loops N times underneath it) or a multiple of it (one clip spans N bars).
/// Shared by DrumTrack (game) and RingPlaybackPlan (carousel preview).
///
/// History: until 2026-09-09 (50e4e080) the grid was clipLen / totalSteps; that commit switched to
/// 60/bpm/4, which drifted against any clip that isn't sample-exact. Restored 2026-12-11.
/// </summary>
public static class DrumClock
{
    /// <summary>Authored bar length: stepsPerBar 16th-notes at <paramref name="bpm"/>.</summary>
    public static double AuthoredBarSeconds(float bpm, int stepsPerBar) =>
        Mathf.Max(1, stepsPerBar) * (60.0 / Mathf.Max(1f, bpm)) / 4.0;

    /// <summary>Exact clip length from its sample count (clip.length is a rounded float).</summary>
    public static double ClipSeconds(AudioClip clip) =>
        (clip != null && clip.frequency > 0) ? (double)clip.samples / clip.frequency : 0.0;

    /// <summary>
    /// One bar's length as the clip plays it: the clip's length scaled by the nearest whole-number
    /// ratio to the authored bar. Falls back to the authored bar when there is no clip.
    /// </summary>
    public static double BarSeconds(double clipSec, float bpm, int stepsPerBar)
    {
        double authored = AuthoredBarSeconds(bpm, stepsPerBar);
        if (clipSec <= 1e-4) return authored;
        if (clipSec < authored)
            return clipSec * System.Math.Max(1, System.Math.Round(authored / clipSec));
        return clipSec / System.Math.Max(1, System.Math.Round(clipSec / authored));
    }

    public static double StepSeconds(double clipSec, float bpm, int stepsPerBar) =>
        BarSeconds(clipSec, bpm, stepsPerBar) / Mathf.Max(1, stepsPerBar);
}
