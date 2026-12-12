using System.Collections.Generic;
using UnityEngine;

// ── Wave departure ──────────────────────────────────────────────────────
// When the record leaves (collect close-up fountains, or the spin-off swirl), the notes leave the
// waves instead of vanishing with them: each committed note's marker is pinned onto its wave as a
// role-coloured dot (the fountain's mouth / the swirling note), and the waves keep drawing while
// each note's part fades out as it fires or flies off. Lifted above the zoom's dim while it runs.
// States: None (normal) → Departing → Gone (hidden until BeginNewMotif_ClearAll).
public partial class NoteVisualizer
{
    private enum WaveDepartState { None, Departing, Gone }

    private WaveDepartState _waveDepart = WaveDepartState.None;
    private readonly Dictionary<(InstrumentTrack, int), (float start, float dur)> _waveReleased = new();
    private float _waveReleaseAllAt = float.PositiveInfinity;
    private float _waveReleaseAllFade = 0.5f;
    private float _waveDepartAlive = 1f;     // brightest departing note last frame (fades the lane lines)
    private float _waveDepartAliveNext;

    private bool WaveDeparting => _waveDepart == WaveDepartState.Departing;

    /// <summary>
    /// Starts (or shortens) the departure: every note not yet released fades out over
    /// <paramref name="fadeSeconds"/> starting <paramref name="releaseAllAfter"/> seconds from now.
    /// </summary>
    public void FadeOutWaves(float releaseAllAfter, float fadeSeconds)
    {
        if (_waveDepart == WaveDepartState.Gone) return;
        float at = Time.time + Mathf.Max(0f, releaseAllAfter);
        if (_waveDepart == WaveDepartState.None)
        {
            _waveDepart = WaveDepartState.Departing;
            _waveReleased.Clear();
            _waveDepartAlive = 1f;
            _waveReleaseAllAt = float.PositiveInfinity;
        }
        if (at < _waveReleaseAllAt)
        {
            _waveReleaseAllAt = at;
            _waveReleaseAllFade = Mathf.Max(0.01f, fadeSeconds);
        }
    }

    /// <summary>One note leaves its wave (its fountain fired): its part of the wave fades out.</summary>
    public void ReleaseWaveNote(InstrumentTrack track, int step, float fadeSeconds)
    {
        if (!WaveDeparting || track == null) return;
        var key = (track, step);
        if (!_waveReleased.ContainsKey(key))
            _waveReleased[key] = (Time.time, Mathf.Max(0.01f, fadeSeconds));
    }

    // 1 = still on the wave, → 0 as the note leaves. Also tracks the brightest note this frame.
    private float WaveDepartureFade(InstrumentTrack track, int step)
    {
        if (_waveDepart == WaveDepartState.None) return 1f;
        if (_waveDepart == WaveDepartState.Gone) return 0f;
        float now = Time.time;
        float f = 1f;
        if (_waveReleased.TryGetValue((track, step), out var r))
            f = 1f - Mathf.Clamp01((now - r.start) / r.dur);
        if (now >= _waveReleaseAllAt)
            f = Mathf.Min(f, 1f - Mathf.Clamp01((now - _waveReleaseAllAt) / _waveReleaseAllFade));
        if (f > _waveDepartAliveNext) _waveDepartAliveNext = f;
        return f;
    }

    private void BeginWaveDepartureFrame() => _waveDepartAliveNext = 0f;

    // Lane lines fade with the last notes; once everything has left, the waves hide until the next motif.
    private void EndWaveDepartureFrame()
    {
        if (!WaveDeparting) return;
        _waveDepartAlive = _waveDepartAliveNext;
        if (_waveDepartAlive <= 0f)
        {
            _waveDepart = WaveDepartState.Gone;
            SetAllWaveLayersVisible(false);
        }
    }

    private void ResetWaveDeparture()
    {
        _waveDepart = WaveDepartState.None;
        _waveReleased.Clear();
        _waveReleaseAllAt = float.PositiveInfinity;
        _waveDepartAlive = 1f;
    }

    // Each committed note's marker moves onto its wave (the top of its resting envelope, as the
    // open-slot dots sit) and shows as a role-coloured dot; every other marker stays hidden.
    private void PinNoteMarkersToWave(Dictionary<(InstrumentTrack, int), Transform> keyed, IEnumerable<Transform> all)
    {
        if (all != null)
            foreach (var m in all)
                if (m != null && m.TryGetComponent<VisualNoteMarker>(out var hide)) hide.SetWaveHidden(true);
        if (keyed == null) return;

        float bottomY = GetBottomWorldY();
        float topY = GetTopWorldY();
        foreach (var kv in keyed)
        {
            var tf = kv.Value;
            var track = kv.Key.Item1;
            if (tf == null || track == null) continue;
            if (!SnapMarkerToWaveNote(tf, track, kv.Key.Item2, bottomY, topY)) continue;

            if (tf.TryGetComponent<VisualNoteMarker>(out var vnm))
                vnm.SetWaveDot(GetWaveColor(track), WaveCfg.placeholderSize);
        }
    }

    /// <summary>
    /// Moves a committed note's marker onto its wave: same x (the step centre), y at the top of
    /// the note's resting envelope in its lane. False if the track has no note at that step.
    /// </summary>
    private bool SnapMarkerToWaveNote(Transform tf, InstrumentTrack track, int step, float bottomY, float topY)
    {
        if (tf == null || track == null || !TryGetNoteVelocity(track, step, out float vel)) return false;
        GetWaveLaneSpan(track, bottomY, topY, out float laneMin, out float laneMax);
        bool carrier = WaveCfg.style == NoteWaveStyle.Carrier;
        float baseY = carrier ? (laneMin + laneMax) * 0.5f : laneMin;
        float scaleY = carrier ? (laneMax - laneMin) * 0.5f : laneMax - laneMin;
        var wp = tf.position;
        wp.y = baseY + Mathf.Clamp01(vel / 127f) * WaveCfg.restHeight01 * scaleY;
        tf.position = wp;
        return true;
    }

    private static bool TryGetNoteVelocity(InstrumentTrack track, int step, out float velocity)
    {
        velocity = 0f;
        var notes = track.GetPersistentLoopNotes();
        if (notes == null) return false;
        for (int i = 0; i < notes.Count; i++)
            if (notes[i].stepIndex == step) { velocity = notes[i].velocity; return true; }
        return false;
    }
}
