using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The drum loop under RingPreviewPlayer: two AudioSource decks swapped sample-accurately, the
/// motif's loop list (entry loops then intensity tags), the high-intensity pick for the beat
/// toggle, decode-before-schedule, and the drum side of a continuous (carousel auto-advance)
/// switch, which carries onto the incoming motif's nearest-intensity clip. The preview player
/// owns the clock; every schedule call takes its step-0 DSP time. Moved out of RingPreviewPlayer
/// (docs/audits/COMPLEXITY_AUDIT.md T3-5).
/// </summary>
public sealed class PreviewDrumDeck
{
    private const double kScheduleLeadSec = 0.1;

    private AudioSource _active, _idle;
    private readonly List<AudioClip> _loops = new();
    private readonly List<AudioClip> _scratchClips = new();
    private MotifProfile _motif;
    private int _pendingIndex = -1;        // loop waiting for its clip to decode
    private AudioClip _switchClip;         // continuous switch: clip to start on the boundary
    private bool _switchScheduled;

    public PreviewDrumDeck(GameObject host)
    {
        var mix = AudioMixConfig.Instance;
        _active = MakeDeck(host, mix);
        _idle   = MakeDeck(host, mix);
    }

    public IReadOnlyList<AudioClip> Loops => _loops;
    public int  Index   { get; set; }
    public bool Enabled { get; set; }

    /// <summary>Each newly previewed motif starts on a medium/high-intensity loop (beat toggle).</summary>
    public bool PreferHighIntensity { get; set; }

    /// <summary>Extra gain on both decks for RingPreviewPlayer.FadeTo; 1 = the motif's own level.</summary>
    public float FadeGain
    {
        get => _fadeGain;
        set { _fadeGain = value; RefreshVolume(); }
    }
    private float _fadeGain = 1f;

    private static AudioSource MakeDeck(GameObject host, AudioMixConfig mix)
    {
        var src = host.AddComponent<AudioSource>();
        src.playOnAwake  = false;
        src.loop         = true;
        src.spatialBlend = 0f;
        src.volume       = mix != null ? mix.drumVolume : AudioMixConfig.DefaultDrumVolume;
        if (mix != null && mix.drumsGroup != null) src.outputAudioMixerGroup = mix.drumsGroup;
        return src;
    }

    /// <summary>Loads <paramref name="motif"/>'s loops (kept if it's the same motif), picks a high-intensity
    /// loop for a new motif when preferred, and re-applies the motif's drum level.</summary>
    public void ApplyMotif(MotifProfile motif)
    {
        bool motifChanged = motif != _motif;
        if (!(motif == _motif && _loops.Count > 0)) // same motif: keep the chosen loop
        {
            _loops.Clear();
            Index = 0;
            if (motif != null)
            {
                CollectLoops(motif, _loops);
                // Drum clips import with preloadAudioData off (compressed). PlayScheduled on an
                // undecoded clip starts late by the decode time, so decode them all up front —
                // same as DrumTrack.PreloadClip.
                foreach (var c in _loops)
                    if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            }
        }
        _motif = motif;
        if (motifChanged && PreferHighIntensity) Index = Mathf.Max(0, PickHighIntensityLoopIndex());
        RefreshVolume();
    }

    /// <summary>Re-applies the current motif's drum level (AudioMixConfig.drumVolume × motif.Audio.drumVolumeMultiplier).</summary>
    public void RefreshVolume()
    {
        float volume = AudioMixConfig.DrumVolumeOrDefault(_motif, AudioMixConfig.DefaultDrumVolume) * _fadeGain;
        if (_active != null) _active.volume = volume;
        if (_idle   != null) _idle.volume   = volume;
    }

    /// <summary>
    /// A random clip from the back half (ceil(n/2)) of the motif's intensityClipTags — authored
    /// low → high intensity — as an index into Loops. The last loop when there are no tags; -1 with no loops.
    /// </summary>
    public int PickHighIntensityLoopIndex()
    {
        if (_loops.Count == 0) return -1;
        var clip = PickHighIntensityClip(_motif);
        if (clip == null) return _loops.Count - 1;
        int index = _loops.IndexOf(clip);
        return index >= 0 ? index : _loops.Count - 1;
    }

    private static AudioClip PickHighIntensityClip(MotifProfile motif)
    {
        var tagged = new List<AudioClip>();
        if (motif != null && motif.Audio.intensityClipTags != null)
            foreach (var t in motif.Audio.intensityClipTags)
                if (t.clip != null) tagged.Add(t.clip);
        if (tagged.Count == 0) return null;
        int take = (tagged.Count + 1) / 2;
        return tagged[tagged.Count - take + Random.Range(0, take)];
    }

    // A motif's drum loops in Loops order: entryDrumLoops then intensityClipTags, de-duplicated.
    private static void CollectLoops(MotifProfile motif, List<AudioClip> into)
    {
        if (motif == null) return;
        if (motif.Audio.entryDrumLoops != null)
            foreach (var c in motif.Audio.entryDrumLoops)
                if (c != null && !into.Contains(c)) into.Add(c);
        if (motif.Audio.intensityClipTags != null)
            foreach (var t in motif.Audio.intensityClipTags)
                if (t.clip != null && !into.Contains(t.clip)) into.Add(t.clip);
    }

    /// <summary>Starts decoding a motif's clips ahead of a queued switch to it.</summary>
    public void Preload(MotifProfile motif)
    {
        _scratchClips.Clear();
        CollectLoops(motif, _scratchClips);
        foreach (var c in _scratchClips)
            if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
        _scratchClips.Clear();
    }

    /// <summary>Schedules a loop that was waiting on its decode, once it has decoded.</summary>
    public void TickPending(bool playing, double loopStartDsp)
    {
        if (_pendingIndex < 0) return;
        if (!Enabled || !playing) { _pendingIndex = -1; return; }
        var clip = _pendingIndex < _loops.Count ? _loops[_pendingIndex] : null;
        if (clip == null || clip.loadState == AudioDataLoadState.Failed) { _pendingIndex = -1; return; }
        if (clip.loadState != AudioDataLoadState.Loaded) return;

        int idx = _pendingIndex;
        _pendingIndex = -1;
        Schedule(idx, loopStartDsp);
    }

    /// <summary>
    /// Starts loop <paramref name="index"/> on the idle deck at the next point on that clip's own
    /// length grid, measured from the preview's step 0, so it lands phase-aligned with the MIDI;
    /// the active deck is cut at the same instant (no gap, no overlap).
    /// </summary>
    public void Schedule(int index, double loopStartDsp)
    {
        if (index < 0 || index >= _loops.Count || _idle == null) return;
        var clip = _loops[index];
        if (clip == null || clip.length <= 0f) return;

        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            _pendingIndex = index; // TickPending schedules it once decoded
            return;
        }
        _pendingIndex = -1;

        double now = AudioSettings.dspTime + kScheduleLeadSec;
        double at  = loopStartDsp;
        if (now > at)
            at = loopStartDsp + System.Math.Ceiling((now - loopStartDsp) / clip.length) * clip.length;
        StartOnIdleDeck(clip, at);
    }

    private void StartOnIdleDeck(AudioClip clip, double atDsp)
    {
        _idle.Stop();
        _idle.clip = clip;
        _idle.loop = true;
        _idle.PlayScheduled(atDsp);
        if (_active != null && _active.isPlaying) _active.SetScheduledEndTime(atDsp);
        (_active, _idle) = (_idle, _active);
    }

    public void Stop()
    {
        _pendingIndex = -1;
        if (_active != null) _active.Stop();
        if (_idle   != null) _idle.Stop();
    }

    // ── Continuous switch ────────────────────────────────────────────────────────

    private AudioClip CurrentClip =>
        _active != null && _active.isPlaying ? _active.clip
        : (Index >= 0 && Index < _loops.Count ? _loops[Index] : null);

    /// <summary>Picks the incoming motif's clip for a continuous switch (null when drums are off).</summary>
    public void QueueSwitch(MotifProfile next)
    {
        _switchClip      = Enabled ? ResolveContinuationClip(next) : null;
        _switchScheduled = false;
    }

    public void ClearSwitch()
    {
        _switchClip      = null;
        _switchScheduled = false;
    }

    // Same rule as DrumTrack's continuous handoff: the playing clip's (depth, breadth, pressure) tag
    // in the outgoing motif picks the incoming motif's nearest tagged clip. A clip both motifs share
    // just keeps rolling; an untagged (entry) clip falls back to what a fresh preview would pick.
    private AudioClip ResolveContinuationClip(MotifProfile next)
    {
        if (next == null) return null;
        var cur = CurrentClip;

        _scratchClips.Clear();
        CollectLoops(next, _scratchClips);
        if (_scratchClips.Count == 0) return null;
        if (cur != null && _scratchClips.Contains(cur)) return cur;

        if (cur != null && _motif != null && _motif.Audio.intensityClipTags != null && next.Audio.intensityClipTags != null)
        {
            foreach (var tag in _motif.Audio.intensityClipTags)
            {
                if (tag.clip != cur) continue;
                AudioClip best = null;
                float bestDist = float.MaxValue;
                foreach (var t in next.Audio.intensityClipTags)
                {
                    if (t.clip == null) continue;
                    float dd = tag.depth01 - t.depth01, db = tag.breadth01 - t.breadth01, dp = tag.pressure01 - t.pressure01;
                    float dist = dd * dd + db * db + dp * dp;
                    if (dist < bestDist) { bestDist = dist; best = t.clip; }
                }
                if (best != null) return best;
                break;
            }
        }

        if (PreferHighIntensity)
        {
            var high = PickHighIntensityClip(next);
            return high != null ? high : _scratchClips[_scratchClips.Count - 1];
        }
        return _scratchClips[0];
    }

    /// <summary>
    /// Puts the incoming clip on the idle deck to start exactly on the boundary (cutting the active
    /// deck there) once it has decoded. Too late for that → <see cref="CommitSwitch"/> lands it on the grid.
    /// </summary>
    public void TrySchedulePendingSwitch(double boundaryDsp)
    {
        if (_switchScheduled || _switchClip == null || !Enabled || _idle == null) return;

        var clip = _switchClip;
        if (clip == CurrentClip && _active != null && _active.isPlaying)
        {
            _switchScheduled = true; // same loop on the same grid: keep it rolling
            return;
        }
        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return;
        }
        if (AudioSettings.dspTime + kScheduleLeadSec > boundaryDsp) return;

        StartOnIdleDeck(clip, boundaryDsp);
        _switchScheduled = true;
    }

    /// <summary>At the boundary, after the new motif's loops are applied: point Index at the switched
    /// clip, and schedule it on the grid if it couldn't be pre-scheduled.</summary>
    public void CommitSwitch(double loopStartDsp)
    {
        var clip = _switchClip;
        bool ready = _switchScheduled;
        ClearSwitch();
        if (clip == null) return;
        int i = _loops.IndexOf(clip);
        if (i >= 0) Index = i;
        if (!ready && Enabled) Schedule(Index, loopStartDsp);
    }
}
