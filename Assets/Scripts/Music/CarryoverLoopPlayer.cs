using System.Collections;
using System.Collections.Generic;
using MidiPlayerTK;
using UnityEngine;

/// <summary>
/// Keeps the previous motif's committed loops sounding into the next motif when the drum transport
/// carries straight across (same BPM / steps — see DrumTrack.PrepareContinuousHandoff). Captured by
/// InstrumentTrackController.BeginNewMotif just before the old tracks are cleared, it adopts each old
/// track's MidiStreamPlayer (so notes already ringing aren't cut) and replays the frozen loop on the
/// old grid, clocked from the old leader-loop anchor, until the new motif's first discovery burst
/// (InstrumentTrack.SpawnCollectableBurst / AddNoteToLoop → EndActive).
///
/// Ownership: plays notes only. Never touches tracks, bins, visuals or the drum transport.
/// </summary>
public sealed class CarryoverLoopPlayer : MonoBehaviour
{
    private const float kRingOutSeconds = 3f;

    private sealed class CarriedVoice
    {
        public MusicalRole role;
        public GameObject holder;
        public MidiVoice voice;
        public MidiStreamPlayer stream;
        public int loopMultiplier;
        public int minVel127, maxVel127;
        public MusicalRoleProfile profile; // volumeMultiplier read live so balance-panel edits reach carried loops
        public float GainTrim => profile != null ? profile.Presentation.volumeMultiplier : 1f;
        // absolute step within the old loop → notes on it
        public readonly Dictionary<int, List<(int note, int duration, float velocity)>> byStep = new();
    }

    private static CarryoverLoopPlayer _active;

    private readonly List<CarriedVoice> _voices = new();
    private DrumTrack _drums;
    private double _anchorDsp;
    private double _stepSec;
    private int _stepsPerBin;
    private int _leaderBins;
    private long _lastAbsStep = long.MinValue;

    public bool IsPlaying => _voices.Count > 0;

    /// <summary>Stops whichever carry-over is playing (idempotent; no-op when none).</summary>
    public static void EndActive(string reason)
    {
        if (_active != null) _active.End(reason);
    }

    /// <summary>
    /// Adopts the old tracks' loops. Call before the tracks are hard-cleared. Each adopted track's
    /// midiStreamPlayer is detached (set to null) so RebuildTracksForMotif doesn't destroy it.
    /// </summary>
    public void Capture(InstrumentTrack[] oldTracks, DrumTrack drums)
    {
        End("recapture");
        if (oldTracks == null || drums == null) return;

        _drums = drums;
        var clk = drums.Clock;
        _stepsPerBin = clk.StepsPerBar;
        _stepSec = clk.StepSec;
        _anchorDsp = clk.AnchorDsp; // start of the old full leader loop
        _leaderBins = 1;
        _lastAbsStep = long.MinValue;

        foreach (var t in oldTracks)
        {
            if (t == null || t.midiStreamPlayer == null) continue;
            var notes = t.GetPersistentLoopNotes();
            if (notes == null || notes.Count == 0) continue;

            var prof = t.ActiveProfile ?? MusicalRoleProfileLibrary.GetProfile(t.assignedRole);
            var cv = new CarriedVoice
            {
                role = t.assignedRole,
                loopMultiplier = Mathf.Max(1, t.loopMultiplier),
                minVel127 = prof?.Presentation.minVelocity ?? 60,
                maxVel127 = prof?.Presentation.maxVelocity ?? 127,
                profile = prof,
            };
            foreach (var n in notes)
            {
                if (!cv.byStep.TryGetValue(n.stepIndex, out var list))
                    cv.byStep[n.stepIndex] = list = new List<(int, int, float)>(1);
                list.Add((n.note, n.duration, n.velocity));
            }

            cv.holder = new GameObject($"CarryVoice_{t.assignedRole}");
            cv.holder.transform.SetParent(transform, false);
            cv.stream = t.midiStreamPlayer;
            cv.stream.transform.SetParent(cv.holder.transform, true);
            t.midiStreamPlayer = null; // ownership moves here; the old track is destroyed without it

            cv.voice = cv.holder.AddComponent<MidiVoice>();
            cv.voice.Bind(cv.stream, drums, null, prof?.Presentation.midiPreset ?? 0);
            cv.voice.SetVolume(1f);
            cv.voice.SetMixerGroup(AudioMixConfig.Instance?.GetGroup(cv.role));
            cv.voice.SetGainTrim(cv.GainTrim);

            _leaderBins = Mathf.Max(_leaderBins, cv.loopMultiplier);
            _voices.Add(cv);
        }

        if (_voices.Count == 0) return;

        _drums.OnStepChanged += HandleStep;
        _active = this;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[CARRY] capture tracks={_voices.Count} leaderBins={_leaderBins} stepsPerBin={_stepsPerBin} anchorDsp={_anchorDsp:F3}");
    }

    private void HandleStep(int _, int __)
    {
        if (_voices.Count == 0 || _stepSec <= 0.0) return;

        long absStep = (long)System.Math.Floor((AudioSettings.dspTime - _anchorDsp) / _stepSec);
        if (absStep < 0 || absStep == _lastAbsStep) return;
        _lastAbsStep = absStep;

        int loopSteps = _leaderBins * _stepsPerBin;
        int step = (int)(absStep % loopSteps);
        int bin = step / _stepsPerBin;

        foreach (var cv in _voices)
        {
            // Same rule as InstrumentTrack.PlayLoopedNotesInBin: silent past the track's own extent.
            if (bin >= cv.loopMultiplier) continue;
            if (!cv.byStep.TryGetValue(step, out var list)) continue;
            foreach (var (note, duration, velocity) in list)
            {
                int vel127 = Mathf.Clamp(Mathf.RoundToInt(LoopPattern.RemapVelocity(velocity, cv.minVel127, cv.maxVel127)), 1, 127);
                if (cv.stream == null || cv.stream.MPTK_Channels == null) continue;
                cv.voice.SetGainTrim(cv.GainTrim);
                cv.voice.PlayNoteTicks(note, duration, vel127);
            }
        }
    }

    /// <summary>Stops triggering carried notes; sounding notes ring out before the voices are freed.</summary>
    public void End(string reason)
    {
        if (_drums != null) _drums.OnStepChanged -= HandleStep;
        if (_active == this) _active = null;
        if (_voices.Count == 0) return;

        if (GameFlowManager.VerboseLogging) Debug.Log($"[CARRY] end reason={reason} tracks={_voices.Count}");
        var holders = new List<GameObject>(_voices.Count);
        foreach (var cv in _voices)
            if (cv.holder != null) holders.Add(cv.holder);
        _voices.Clear();

        if (isActiveAndEnabled) StartCoroutine(DestroyAfterRingOut(holders));
        else foreach (var h in holders) Destroy(h);
    }

    private static IEnumerator DestroyAfterRingOut(List<GameObject> holders)
    {
        yield return new WaitForSecondsRealtime(kRingOutSeconds);
        foreach (var h in holders)
            if (h != null) Destroy(h);
    }

    private void OnDestroy()
    {
        if (_drums != null) _drums.OnStepChanged -= HandleStep;
        if (_active == this) _active = null;
    }
}
