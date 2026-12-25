using System.Collections;
using System.Collections.Generic;
using MidiPlayerTK;
using UnityEngine;

/// <summary>
/// Plays back a saved MotifSnapshot as a looping MIDI preview in the PhaseLibraryCarousel.
/// Uses per-role MIDI channels so each instrument sounds correct, and resolves
/// timing from the MotifProfile rather than requiring a DrumTrack in the scene.
///
/// Mixes like the live game: each role gets its own MidiStreamPlayer (cloned from the serialized
/// template at Awake) routed to that role's AudioMixConfig bus, and volumeMultiplier is applied as
/// MPTK channel gain (same as MidiVoice.SetGainTrim), not velocity. Can optionally run the motif's
/// drum loops underneath (off by default; the AudioBalanceDebugPanel turns it on).
/// </summary>
[DisallowMultipleComponent]
public class RingPreviewPlayer : MonoBehaviour
{
    [Tooltip("Template player. Cloned once per role that AudioMixConfig maps to a bus; unmapped roles play on it directly.")]
    [SerializeField] private MidiStreamPlayer midiStreamPlayer;
    [SerializeField] private PhaseLibrary phaseLibrary;
    [Tooltip("Same RingGlyphConfig asset the carousel slots' MotifRingGlyphApplicator use — keeps " +
             "OnNoteFired's angle in sync with ringStartAngleOffset so the firework lands on the " +
             "ring's actual (rotated) rim position instead of the un-rotated default.")]
    [SerializeField] private RingGlyphConfig ringGlyphConfig;

    private static Dictionary<MusicalRole, int> RoleChannel => RingPlaybackPlan.RoleChannel;

    private bool   _playing;
    private int    _totalSteps;
    private double _loopStartDsp;
    private float  _loopLengthSec;
    private float  _stepDurationSec;
    private int    _lastStep = -1;
    private int    _stepsPerLoop;
    private int    _currentBinIndex = -1;

    /// <summary>Fired when playback crosses into a new bin (or when playback stops, with -1).</summary>
    public event System.Action<int> OnBinIndexChanged;

    /// <summary>Fired at most once per role per step that has a note, giving the ring-local angle
    /// (radians, same convention as the note-dip placement in MotifRingGlyphApplicator) where that
    /// role's ring should show it — used to spawn a positional VFX on the matching ring.</summary>
    public event System.Action<MusicalRole, int, float> OnNoteFired;

    /// <summary>Fired once per role per step with a note: (role, binIndex, localStep within the bin,
    /// the step's scheduled dsp time, longest note duration in seconds at that step). Drives the
    /// ring dip pulse, which swells for the note's sounding length.</summary>
    public event System.Action<MusicalRole, int, int, double, float> OnNotePulse;

    /// <summary>Fired ahead of a role's next note on its ring: (role, binIndex, localStep of that
    /// note, its scheduled dsp time, dsp time the ring starts moving — the previous note's start). Lets the ring sweep into place before
    /// the pulse starts.</summary>
    public event System.Action<MusicalRole, int, int, double, double> OnNoteApproach;

    // [step] → notes starting on that step (from RingPlaybackPlan).
    private List<List<RingPlaybackPlan.NoteEvent>> _stepTable;
    private RingPlaybackPlan _plan;

    // Preset per channel, cached so FireStep can re-assert without a library call each frame.
    private int[] _channelPresets;

    // ── Per-role players (mixer routing) ─────────────────────────────────────────
    private readonly Dictionary<MusicalRole, MidiStreamPlayer> _rolePlayers = new();
    private readonly List<MidiStreamPlayer> _allPlayers = new();
    private readonly List<GameObject> _clonedPlayers = new();

    // ── Gain trim ────────────────────────────────────────────────────────────────
    // The plan's per-role profile volumeMultiplier is read live every prime so balance edits are
    // heard on the next note; the snapshot's saved trim is the fallback.
    private readonly List<MusicalRole> _activeRoles = new();

    // ── Drum loop decks ──────────────────────────────────────────────────────────
    private const double kScheduleLeadSec = 0.1;
    // The drum loop under the preview (PreviewDrumDeck.cs). Lazy: the beat toggle can reach it
    // before this component's Awake when the preview object starts inactive.
    private PreviewDrumDeck _drumsBacking;
    private PreviewDrumDeck _drums => _drumsBacking ??= new PreviewDrumDeck(gameObject);
    private MotifProfile _motif;

    public MotifProfile CurrentMotif => _motif;
    public bool IsPlaying => _playing;

    /// <summary>dsp time of step 0 of the current playback (0 when stopped).</summary>
    public double LoopStartDsp => _loopStartDsp;
    public float LoopLengthSec => _loopLengthSec;

    /// <summary>The MIDI player each role sounds on (a per-bus clone, or the shared template).</summary>
    public MidiStreamPlayer GetRolePlayer(MusicalRole role) => PlayerFor(role);

    /// <summary>Roles that have notes in the current snapshot, in RoleChannel order.</summary>
    public IReadOnlyList<MusicalRole> ActiveRoles => _activeRoles;

    /// <summary>The profile whose volumeMultiplier is applied to this role's preview channel.</summary>
    public MusicalRoleProfile GetRoleProfile(MusicalRole role) =>
        _plan != null && _plan.RoleProfiles.TryGetValue(role, out var p) ? p : null;

    /// <summary>The current motif's drum loops: entryDrumLoops then intensityClipTags, de-duplicated.</summary>
    public IReadOnlyList<AudioClip> DrumLoops => _drums.Loops;
    public int DrumLoopIndex => _drums.Index;

    /// <summary>Drum loop under the preview. Off by default so the player-facing carousel is MIDI only.</summary>
    public bool DrumsEnabled
    {
        get => _drums.Enabled;
        set
        {
            if (_drums.Enabled == value) return;
            _drums.Enabled = value;
            if (value && _playing) _drums.Schedule(_drums.Index, _loopStartDsp);
            else if (!value) _drums.Stop();
        }
    }

    /// <summary>When set, each newly previewed motif starts on a medium/high-intensity loop
    /// (PickHighIntensityLoopIndex) instead of its first entry loop. Driven by the player beat toggle.</summary>
    public bool PreferHighIntensity => _drums.PreferHighIntensity;

    /// <summary>Player-facing beat toggle: on = drums under the preview on a medium/high-intensity loop.</summary>
    public void SetBeat(bool on)
    {
        _drums.PreferHighIntensity = on;
        if (on)
        {
            int idx = _drums.PickHighIntensityLoopIndex();
            if (idx >= 0) _drums.Index = idx;
        }
        DrumsEnabled = on;
    }

    /// <inheritdoc cref="PreviewDrumDeck.PickHighIntensityLoopIndex"/>
    public int PickHighIntensityLoopIndex() => _drums.PickHighIntensityLoopIndex();

    public void SetDrumLoop(int index)
    {
        if (_drums.Loops.Count == 0) return;
        _drums.Index = MathUtil.PosMod(index, _drums.Loops.Count);
        if (_drums.Enabled && _playing) _drums.Schedule(_drums.Index, _loopStartDsp);
    }

    /// <summary>Re-applies the current motif's drum level (AudioMixConfig.drumVolume × motif.Audio.drumVolumeMultiplier) to both decks.</summary>
    public void RefreshDrumVolume() => _drums.RefreshVolume();

    private void Awake()
    {
        BuildRolePlayers();
        _ = _drums; // build the decks up front
    }

    private void OnDestroy()
    {
        foreach (var go in _clonedPlayers)
            if (go != null) Destroy(go);
        _clonedPlayers.Clear();
    }

    // Live tracks each own a MidiStreamPlayer routed to their role's bus; the preview needs the
    // same, because one AudioSource can only feed one mixer group.
    private void BuildRolePlayers()
    {
        _rolePlayers.Clear();
        _allPlayers.Clear();
        if (midiStreamPlayer == null) return;

        _allPlayers.Add(midiStreamPlayer);
        var mix = AudioMixConfig.Instance;
        foreach (var kvp in RoleChannel)
        {
            var group = mix != null ? mix.GetGroup(kvp.Key) : null;
            if (group == null) { _rolePlayers[kvp.Key] = midiStreamPlayer; continue; }

            var clone = Instantiate(midiStreamPlayer, midiStreamPlayer.transform.parent);
            clone.name = $"{midiStreamPlayer.name} [{kvp.Key}]";
            var src = clone.GetComponent<AudioSource>();
            if (src != null) src.outputAudioMixerGroup = group;

            _rolePlayers[kvp.Key] = clone;
            _allPlayers.Add(clone);
            _clonedPlayers.Add(clone.gameObject);
        }
    }

    private MidiStreamPlayer PlayerFor(MusicalRole role) =>
        _rolePlayers.TryGetValue(role, out var p) && p != null ? p : midiStreamPlayer;

    /// <summary>Starts decoding a motif's drum clips ahead of a queued switch to it, so the new
    /// loop can be scheduled sample-accurately on the boundary.</summary>
    public void PreloadDrums(MotifProfile motif) => _drums.Preload(motif);

    // Live path parity: MusicalRolePresentation.volumeMultiplier → MPTK channel gain.
    private float TrimFor(MusicalRole role) => _plan != null ? _plan.TrimFor(role) : 1f;

    public void Play(MotifSnapshot snap)
    {
        Stop();

        var plan = RingPlaybackPlan.Build(snap, phaseLibrary);
        if (plan == null) return;

        ApplyPlan(plan);
        PrimeChannels();

        // Small lead so the drum deck can be PlayScheduled sample-accurately on step 0;
        // Update() waits while elapsed < 0.
        _loopStartDsp    = AudioSettings.dspTime + kScheduleLeadSec;
        _lastStep        = -1;
        _currentBinIndex = -1;
        _playing         = true;

        if (_drums.Enabled) _drums.Schedule(_drums.Index, _loopStartDsp);
    }

    // ── Continuous switch (carousel auto-advance) ────────────────────────────────
    // Like the live game's same-tempo motif handoff: the next ring's step 0 lands exactly on a loop
    // boundary of the one playing, sounding notes ring out instead of being cut, and the drums carry
    // straight on — onto the incoming motif's intensity clip nearest the one playing now.

    private RingPlaybackPlan _pendingPlan;
    private double    _pendingStartDsp;

    /// <summary>True between QueueContinuous and the boundary it switches on.</summary>
    public bool HasPendingSwitch => _pendingPlan != null;

    /// <summary>
    /// Queues <paramref name="snap"/> to take over at <paramref name="atDsp"/> (a loop boundary of the
    /// current playback) without a restart. False — nothing queued — when nothing is playing or the
    /// rings don't share a step grid (different tempo / steps per bin); the caller then uses Play.
    /// </summary>
    public bool QueueContinuous(MotifSnapshot snap, double atDsp)
    {
        if (!_playing || _stepTable == null) return false;
        var plan = RingPlaybackPlan.Build(snap, phaseLibrary);
        if (plan == null) return false;
        if (plan.StepsPerLoop != _stepsPerLoop) return false;
        if (Mathf.Abs(plan.StepDurationSec - _stepDurationSec) > _stepDurationSec * 0.001f) return false;

        _pendingPlan          = plan;
        _pendingStartDsp      = atDsp;
        _drums.QueueSwitch(plan.Motif);
        _drums.TrySchedulePendingSwitch(_pendingStartDsp);
        return true;
    }

    private void ClearPending()
    {
        _pendingPlan = null;
        _drums.ClearSwitch();
    }

    // At the boundary: finish the outgoing loop's last steps, then swap in the queued ring on the
    // same clock without NoteOffs, so the handoff is seamless.
    private void CommitPendingSwitch()
    {
        if (_stepTable != null && _lastStep >= 0)
            for (int s = _lastStep + 1; s < _totalSteps; s++) FireStep(s);

        var plan  = _pendingPlan;
        double at = _pendingStartDsp;
        _pendingPlan = null;   // the deck's queued clip is committed below, after the new loops load

        ApplyPlan(plan);
        PrimeChannels();
        _loopStartDsp    = at;
        _lastStep        = -1;
        _approachPrimed  = false;
        _currentBinIndex = -1;
        _playing         = true;

        _drums.CommitSwitch(_loopStartDsp);
    }

    // Loads a plan's timing, roles, presets and drum loops (no clock or transport changes).
    private void ApplyPlan(RingPlaybackPlan plan)
    {
        var motif = plan.Motif;

        _stepDurationSec = plan.StepDurationSec;
        _totalSteps      = plan.TotalSteps;
        _loopLengthSec   = plan.LoopLengthSec;
        _stepsPerLoop    = plan.StepsPerLoop;

        _drums.ApplyMotif(motif);
        _motif = motif;

        _plan           = plan;
        _channelPresets = plan.ChannelPresets;
        _stepTable      = plan.Steps;

        _activeRoles.Clear();
        _activeRoles.AddRange(plan.ActiveRoles);
    }

    /// <summary>Stops scheduling new notes but leaves sounding ones to finish their own duration and
    /// release (unlike Stop, which sends NoteOff to everything). Used by RingAudioExporter for the tail.</summary>
    public void StopFiring()
    {
        ClearPending();
        _playing = false;
        _drums.Stop();
    }

    public void Stop()
    {
        ClearPending();
        _playing        = false;
        _approachPrimed = false;
        _lastStep       = -1;
        _loopStartDsp = 0.0;
        _stepTable    = null;

        // Send NoteOff for any still-sounding notes so the synth's authored release plays out
        // rather than being left to ring indefinitely.
        foreach (var p in _allPlayers)
            if (p != null) p.MPTK_ClearAllSound();
        _drums.Stop();

        _currentBinIndex = -1;
        OnBinIndexChanged?.Invoke(-1);
    }

    // Release time for MPTK_ClearAllSound's NoteOff is unbounded (its own doc: "can take a few
    // seconds") — waiting it out isn't reliable. Fading CoreAudioSource's own volume to zero
    // guarantees no residual amplitude by the time the caller destroys this GameObject via a
    // scene unload, regardless of how long the synth's release envelope actually takes.
    private const float kStopFadeSec = 0.08f;

    public IEnumerator StopAndFadeRoutine()
    {
        Stop();

        var srcs = new List<AudioSource>();
        var startVols = new List<float>();
        foreach (var p in _allPlayers)
        {
            var src = p != null ? p.CoreAudioSource : null;
            if (src == null) continue;
            srcs.Add(src);
            startVols.Add(src.volume);
        }
        if (srcs.Count == 0) yield break;

        float t = 0f;
        while (t < kStopFadeSec)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / kStopFadeSec);
            for (int i = 0; i < srcs.Count; i++)
                if (srcs[i] != null) srcs[i].volume = Mathf.Lerp(startVols[i], 0f, k);
            yield return null;
        }
        foreach (var src in srcs)
            if (src != null) src.volume = 0f;
    }

    // ── Fade ─────────────────────────────────────────────────────────────────────
    // Fades the whole preview (notes + drums) without stopping it, for the session replay's songs.
    // MPTK leaves its AudioSource at volume 1 (it ramps there itself after the synth starts), so the
    // level is the source volume, re-asserted every frame until it is back at 1.
    private float _fadeLevel = 1f, _fadeTarget = 1f, _fadePerSec;

    /// <summary>Fades to <paramref name="level"/> (0..1) over <paramref name="seconds"/>; 0 s = at once.
    /// The level survives Play / Stop, so a silent preview can be started and then faded in.</summary>
    public void FadeTo(float level, float seconds)
    {
        _fadeTarget = Mathf.Clamp01(level);
        _fadePerSec = seconds > 0f ? Mathf.Abs(_fadeTarget - _fadeLevel) / seconds : 0f;
        if (seconds <= 0f) _fadeLevel = _fadeTarget;
        ApplyFade();
    }

    private void TickFade()
    {
        if (_fadeLevel >= 1f && _fadeTarget >= 1f) return;
        _fadeLevel = Mathf.MoveTowards(_fadeLevel, _fadeTarget, _fadePerSec * Time.unscaledDeltaTime);
        ApplyFade();
    }

    private void ApplyFade()
    {
        foreach (var p in _allPlayers)
        {
            var src = p != null ? p.CoreAudioSource : null;
            if (src != null) src.volume = _fadeLevel;
        }
        _drums.FadeGain = _fadeLevel;
    }

    private void Update()
    {
        TickFade();
        _drums.TickPending(_playing, _loopStartDsp);
        if (_pendingPlan != null)
        {
            _drums.TrySchedulePendingSwitch(_pendingStartDsp);
            if (_playing && AudioSettings.dspTime >= _pendingStartDsp) CommitPendingSwitch();
        }
        if (!_playing || _allPlayers.Count == 0 || _stepTable == null) return;

        double elapsed = AudioSettings.dspTime - _loopStartDsp;
        if (elapsed < 0.0) return;

        double loopPos   = elapsed % _loopLengthSec;
        int    target    = Mathf.Clamp(Mathf.FloorToInt((float)(loopPos / _stepDurationSec)), 0, _totalSteps - 1);

        if (_lastStep == -1)
        {
            FireStep(target);
        }
        else if (target < _lastStep)
        {
            // Loop boundary crossed — play tail then head.
            for (int s = _lastStep + 1; s < _totalSteps; s++) FireStep(s);
            for (int s = 0; s <= target; s++) FireStep(s);
        }
        else
        {
            for (int s = _lastStep + 1; s <= target; s++) FireStep(s);
        }

        _lastStep = target;

        int bin = target / _stepsPerLoop;
        if (bin != _currentBinIndex)
        {
            _currentBinIndex = bin;
            OnBinIndexChanged?.Invoke(bin);
        }
    }

    // Longest note at this step for a role — a chord shares one ring dip. Scans in place so the
    // per-step hot path doesn't allocate.
    private static int LongestDurationMs(List<RingPlaybackPlan.NoteEvent> notes, MusicalRole role)
    {
        int longest = 0;
        for (int i = 0; i < notes.Count; i++)
            if (notes[i].role == role && notes[i].durationMs > longest) longest = notes[i].durationMs;
        return longest;
    }

    // Reused every step (cleared at the top of FireStep) instead of allocating per step.
    private readonly HashSet<MusicalRole> _firedRoles = new();

    // The step's scheduled time on the preview clock (not this frame's time).
    private double StepStartDsp(int step)
    {
        double stepOffsetSec = step * (double)_stepDurationSec;
        double loopsElapsed  = System.Math.Floor((AudioSettings.dspTime - _loopStartDsp - stepOffsetSec) / _loopLengthSec);
        return _loopStartDsp + loopsElapsed * _loopLengthSec + stepOffsetSec;
    }

    private static bool HasRole(List<RingPlaybackPlan.NoteEvent> notes, MusicalRole role)
    {
        for (int i = 0; i < notes.Count; i++) if (notes[i].role == role) return true;
        return false;
    }

    // Playback just started: each ring (role, bin) gets an approach to its first note, free to
    // move from now, so every ring begins its slow sweep to 12 straight away. Later loops are
    // covered by FireNextApproach wrapping round.
    private void FirePlaybackStartApproaches(int step)
    {
        double nowStepDsp = StepStartDsp(step);
        _approachRings.Clear();
        for (int s = 0; s < _totalSteps; s++)
            foreach (var n in _stepTable[s])
            {
                int bin = s / _stepsPerLoop;
                if (!_approachRings.Add((n.role, bin))) continue;
                int ahead = s >= step ? s - step : s + _totalSteps - step;
                OnNoteApproach.Invoke(n.role, bin, s % _stepsPerLoop,
                    nowStepDsp + ahead * (double)_stepDurationSec, nowStepDsp);
            }
    }

    // After a role's note at `step`, announce its next note on the same ring (same role, same bin).
    // With none later in the bin it wraps to the ring's first note in the next loop, so the ring
    // starts turning as soon as this pulse ends and takes the whole idle gap to get back to 12.
    private void FireNextApproach(int step, MusicalRole role, double stepStartDsp)
    {
        int binStart = step / _stepsPerLoop * _stepsPerLoop;
        int binEnd   = binStart + _stepsPerLoop;
        for (int s = step + 1; s < binEnd + (step - binStart); s++)
        {
            int idx = s < binEnd ? s : binStart + (s - binEnd);        // wraps within the bin
            if (!HasRole(_stepTable[idx], role)) continue;
            int ahead = s < binEnd ? s - step : s - step + (_totalSteps - _stepsPerLoop);
            OnNoteApproach.Invoke(role, binStart / _stepsPerLoop, idx - binStart,
                stepStartDsp + ahead * (double)_stepDurationSec, stepStartDsp);
            return;
        }
    }

    private readonly HashSet<(MusicalRole role, int bin)> _approachRings = new();
    private bool _approachPrimed;

    private void FireStep(int step)
    {
        if (OnNoteApproach != null && !_approachPrimed)
        {
            _approachPrimed = true;
            FirePlaybackStartApproaches(step);
        }

        var notes = _stepTable[step];
        if (notes.Count == 0) return;

        PrimeChannels();

        // Multiple notes (a chord) can share a role at this step — they'd all land at the same
        // ring angle, so only spawn one firework per role per step rather than one per note.
        _firedRoles.Clear();

        foreach (var n in notes)
        {
            var role = n.role;
            PlayerFor(role).MPTK_PlayEvent(new MPTKEvent
            {
                Command  = MPTKCommand.NoteOn,
                Value    = n.note,
                Channel  = n.channel,
                Duration = n.durationMs,
                Velocity = n.vel127,
            });

            if (OnNoteFired == null && OnNotePulse == null && OnNoteApproach == null) continue;
            if (!_firedRoles.Add(role)) continue;

            if (OnNoteApproach != null)
                FireNextApproach(step, role, StepStartDsp(step));

            if (OnNotePulse != null)
            {
                // The step's scheduled time on the preview clock, not this frame's time, so the
                // pulse isn't pushed late by Update's frame quantization.
                double stepOffsetSec = step * (double)_stepDurationSec;
                double loopsElapsed  = System.Math.Floor((AudioSettings.dspTime - _loopStartDsp - stepOffsetSec) / _loopLengthSec);
                double startDsp      = _loopStartDsp + loopsElapsed * _loopLengthSec + stepOffsetSec;
                OnNotePulse.Invoke(role, step / _stepsPerLoop, step % _stepsPerLoop,
                    startDsp, LongestDurationMs(notes, role) / 1000f);
            }

            if (OnNoteFired == null) continue;

            int   localStep = step % _stepsPerLoop;
            float angleRad  = localStep / (float)_stepsPerLoop * Mathf.PI * 2f
                + (ringGlyphConfig != null ? ringGlyphConfig.ringStartAngleOffset : 0f);
            OnNoteFired.Invoke(role, step / _stepsPerLoop, angleRad);
        }
    }

    // Re-asserted before every step (self-heals once MPTK_Channels exists): each role's channel on
    // its own player gets its preset and its profile's live volumeMultiplier as channel gain.
    private void PrimeChannels()
    {
        if (_channelPresets == null) return;

        foreach (var kvp in RoleChannel)
        {
            var player = PlayerFor(kvp.Key);
            if (player == null || player.MPTK_Channels == null) continue;

            int i = kvp.Value;
            if (i < 0 || i >= player.MPTK_Channels.Length || i >= _channelPresets.Length) continue;

            var ch = player.MPTK_Channels[i];
            if (ch == null) continue;
            ch.ForcedPreset = _channelPresets[i];
            ch.ForcedBank   = 0;
            ch.Volume       = TrimFor(kvp.Key);
        }
    }
}
