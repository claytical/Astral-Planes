using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class HarmonyDirector : MonoBehaviour
{
    
    [SerializeField] private ChordProgressionProfile profile;
    public ChordProgressionProfile ActiveProfile => profile;

    // Live scene refs. Looked up each time (not cached from Initialize, which is also called
    // with nulls on teardown) so a scene reload can't leave them stale.
    private static GameFlowManager Gfm => GameFlowManager.Instance;
    private static InstrumentTrackController Controller => GameRefs.Tracks;
    private static PhaseTransitionManager Ptm => GameRefs.Phases;
    private static DrumTrack Drum => GameRefs.Drums;
    [SerializeField] private int cursor = 0;

    // Rotation applied to per-bin chord-index resolution (InstrumentTrack.ResolveChordRegionIndex),
    // recomputed fresh at every profile swap — see ComputeProgressionOffset. Not persistent state;
    // it exists only to pivot smoothly into whichever chord was sounding right before the swap.
    private int _progressionOffset = 0;
    public int ProgressionOffset => _progressionOffset;

    private bool _hasPendingProfileSwap;
    // Whether the staged swap may pivot (rotate) into the new progression. Only mid-motif swaps
    // (the alternate progression) pivot. A motif's own progression always starts unrotated,
    // because NoteSetFactory bakes each bin's riff against chordSequence[bin] with no offset.
    private bool _pendingPivot;

    // Re-key offset so TryGetChordAt agrees with NoteSetFactory's authored register:
    // NoteSetFactory rekeys chordSequence[0].rootNote to the current motif's keyRootMidi
    // when it first builds a track's notes (see NoteSetFactory.cs "chordDelta"). Without
    // mirroring that here, every HarmonyDirector-driven retune (chord swaps, flipping back
    // to the base progression) would transpose against the profile's raw, un-rekeyed root
    // instead of the register notes were actually authored in.
    private int _keyRekeyDelta = 0;

    private int ResolveCurrentKeyRootMidi()
    {
        var motif = Ptm?.currentMotif;
        return motif != null ? motif.keyRootMidi : 0;
    }

    private void RecomputeKeyRekeyDelta()
    {
        if (profile?.chordSequence != null && profile.chordSequence.Count > 0)
        {
            int keyRoot = ResolveCurrentKeyRootMidi();
            _keyRekeyDelta = keyRoot > 0 ? keyRoot - profile.chordSequence[0].rootNote : 0;
        }
        else
        {
            _keyRekeyDelta = 0;
        }
    }

    private readonly Dictionary<InstrumentTrack, List<int>> _trackSeq = new();
    private readonly Dictionary<InstrumentTrack, int> _trackPos = new();
    private ChordProgressionProfile _pendingProfile;

    [Header("Motif Integration")]
    [SerializeField] private bool useMotifChordProfiles = true;

    [Tooltip("If true, on Start() we snap immediately to the current motif's profile, if any.")]
    [SerializeField] private bool applyInitialMotifProfileImmediately = true;

    private DrumTrack _subscribedDrumTrack;

    void OnEnable()
    {
        var drum = Drum;
        if (drum != null)
        {
            drum.OnLoopBoundary -= OnLoopBoundary;
            drum.OnLoopBoundary += OnLoopBoundary;
            _subscribedDrumTrack = drum;
        }
    }
    void OnDisable()
    {
        if (_subscribedDrumTrack != null)
        {
            _subscribedDrumTrack.OnLoopBoundary -= OnLoopBoundary;
            _subscribedDrumTrack = null;
        }
    }
    public void Initialize(DrumTrack d, InstrumentTrackController t) {
        if (d != null)
        {
            d.OnLoopBoundary -= OnLoopBoundary;
            d.OnLoopBoundary += OnLoopBoundary;
            _subscribedDrumTrack = d;
        }

        if (Controller?.tracks != null)
        {
            _trackSeq.Clear();
            _trackPos.Clear();
            foreach (var tr in Controller.tracks)
            {
                if (tr == null) continue;
                _trackSeq[tr] = new List<int> { 0 };
                _trackPos[tr] = 0;
            }
        }
    }
    public void AdvanceChordAndRetuneAll(int steps = 1)
    {
        if (steps == 0)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log("[CHORD][HD] AdvanceChordAndRetuneAll called with steps=0; ignoring");
            return;
        }
        if (profile == null)
        {
            Debug.LogWarning("[CHORD][HD] No ChordProgressionProfile set; cannot advance");
            return;
        }
        if (profile.chordSequence == null || profile.chordSequence.Count == 0)
        {
            Debug.LogWarning("[CHORD][HD] Profile has empty chordSequence; cannot advance");
            return;
        }

        int old = cursor;
        cursor = (cursor + steps) % profile.chordSequence.Count;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[CHORD][HD] Advance {steps} → cursor {old} → {cursor} (seq len {profile.chordSequence.Count})");

        ApplyChordToAllTracks(cursor);
    }
    void Start()
{
    var ptm = Ptm;
    if (ptm != null)
    {
        ptm.OnPhaseChanged += HandlePhaseChangedBridgeAware;
        ptm.OnMotifChanged += HandleMotifChanged;

        // Optionally snap to the current motif's chord profile at startup.
        if (useMotifChordProfiles &&
            applyInitialMotifProfileImmediately &&
            ptm.currentMotif != null &&
            ptm.currentMotif.chordProgression != null)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log($"[CHORD][HD] Initializing from motif '{ptm.currentMotif.name}' profile '{ptm.currentMotif.chordProgression.name}'.");
            SetActiveProfile(ptm.currentMotif.chordProgression, applyImmediately: true, pivot: false);
        }
    }
}
    void OnDestroy()
{
    var ptm = Ptm;
    if (ptm != null)
    {
        ptm.OnPhaseChanged -= HandlePhaseChangedBridgeAware;
        ptm.OnMotifChanged -= HandleMotifChanged;
    }
}
    private void HandleMotifChanged(MotifProfile oldMotif, MotifProfile newMotif)
{
    if (!useMotifChordProfiles) return;
    if (newMotif?.chordProgression == null) return;
    // The new motif's NoteSets are generated right after this event with no rotation, so drop
    // any pivot left over from the previous motif's alternate swap now, not at the next boundary.
    _progressionOffset = 0;
    if (newMotif.chordProgression == profile) return;
    SetActiveProfile(newMotif.chordProgression, applyImmediately: false, pivot: false);
}
    private void HandlePhaseChangedBridgeAware()
{
    // 1) If enabled, stage the motif's chord progression as the next profile.
    MotifProfile motif = null;
    var ptm = Ptm;

    if (useMotifChordProfiles && ptm != null)
    {
        motif = ptm.currentMotif;
        if (motif != null && motif.chordProgression != null)
        {
            // Stage for swap at the next commit (do not apply immediately here).
            SetActiveProfile(motif.chordProgression, applyImmediately: false, pivot: false);
        }
    }

    // 2) The staged profile swaps in at the next loop boundary (_hasPendingProfileSwap). The old
    //    PhaseBridgeSignature start/mid-bridge timings and the CommitNextChordNow force flag were
    //    never reachable (BridgeLibrary.Default() always returned AtBridgeEnd) and were removed.
}
    /// <param name="pivot">True for a mid-motif swap (alternate progression): rotate the new
    /// progression to pivot on the chord sounding now. False for a motif's own progression,
    /// which must stay unrotated to match the riffs NoteSetFactory baked for each bin.</param>
    public void SetActiveProfile(ChordProgressionProfile profile, bool applyImmediately, bool pivot = true)
    {
        if (profile == null) return;

        if (applyImmediately)
        {
            // Swap NOW and snap everyone to chord 0
            _progressionOffset = pivot ? ComputeProgressionOffset(profile, GetPlayheadBinSafe()) : 0;
            this.profile = profile;
            RecomputeKeyRekeyDelta();

            if (Controller?.tracks != null && this.profile.chordSequence.Count > 0)
            {
                foreach (var tr in Controller.tracks)
                {
                    if (tr == null) continue;
                    _trackSeq[tr] = new List<int> { 0 };
                    _trackPos[tr] = 0;
                    if (tr.GetPersistentLoopNotes().Count > 0)
                        tr.RetuneLoopToCurrentProgression();
                }
            }
        }
        else
        {
            // Stage for the next downbeat commit
            _pendingProfile        = profile;
            _hasPendingProfileSwap = true;
            _pendingPivot          = pivot;
        }
    }
    private int GetPlayheadBinSafe()
    {
        var ctrl = Controller;
        return ctrl != null ? ctrl.GetTransportFrame().playheadBin : 0;
    }

    // Picks the rotation into newProfile.chordSequence that lands the closest-matching chord
    // (by shared/near pitch classes) at playheadBin, relative to whatever this.profile (the OLD
    // profile) has sounding there right now — a common-tone pivot instead of always resetting to
    // chordSequence[0]. Ties favor the smallest rotation for determinism.
    private int ComputeProgressionOffset(ChordProgressionProfile newProfile, int playheadBin)
    {
        var newSeq = newProfile?.chordSequence;
        if (newSeq == null || newSeq.Count <= 1) return 0;

        if (!TryGetChordAt(playheadBin, out var currentChord)) return 0;

        int newLen = newSeq.Count;
        int bestR = 0;
        float bestDist = float.MaxValue;
        for (int r = 0; r < newLen; r++)
        {
            var candidate = newSeq[((playheadBin + r) % newLen + newLen) % newLen];
            float dist = ChordPitchClassDistance(currentChord, candidate);
            if (dist < bestDist) { bestDist = dist; bestR = r; }
        }
        return bestR;
    }

    private static float ChordPitchClassDistance(Chord a, Chord b)
    {
        var pcsA = PitchClasses(a);
        var pcsB = PitchClasses(b);
        if (pcsA.Count == 0 || pcsB.Count == 0) return float.MaxValue;

        float total = 0f;
        foreach (int pa in pcsA)
        {
            int best = 12;
            foreach (int pb in pcsB) best = Mathf.Min(best, CircularPcDistance(pa, pb));
            total += best;
        }
        return total;
    }

    private static HashSet<int> PitchClasses(Chord c)
    {
        var pcs = new HashSet<int>();
        int root = MathUtil.PosMod(c.rootNote, 12);
        if (c.intervals == null || c.intervals.Count == 0) { pcs.Add(root); return pcs; }
        foreach (int iv in c.intervals) pcs.Add(((root + iv) % 12 + 12) % 12);
        return pcs;
    }

    private static int CircularPcDistance(int pcA, int pcB)
    {
        int d = Mathf.Abs(pcA - pcB) % 12;
        return Mathf.Min(d, 12 - d);
    }

    public bool TryGetChordAt(int index, out Chord chord)
    {
        chord = default;
        if (profile == null || profile.chordSequence == null || profile.chordSequence.Count == 0)
            return false;

        int i = MathUtil.PosMod(index, profile.chordSequence.Count);
        chord = profile.chordSequence[i];
        chord.rootNote += _keyRekeyDelta;
        return true;
    }
    public int ProgressionLength
    {
        get
        {
            if (profile == null || profile.chordSequence == null) return 0;
            return profile.chordSequence.Count;
        }
    }
    private void ApplyChordToAllTracks(int chordIndex)
    {
        if (profile == null || Controller == null || Controller.tracks == null) return;
        var seq = profile.chordSequence;
        if (seq == null || seq.Count == 0) return;

        var chord = seq[chordIndex % seq.Count];
        if (GameFlowManager.VerboseLogging) Debug.Log($"[CHORD][HD] RetuneAll (per-bin) baselineChord[{chordIndex}]={chord.rootNote}");
        foreach (var tr in Controller.tracks)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log($"Applying progression retune on track={tr.name} role={tr.assignedRole}");
            if (GameFlowManager.VerboseLogging) Debug.Log($"[CHORD][HD] Retuned track={tr.name} role={tr.assignedRole} mode=RetuneLoopToCurrentProgression");
            // IMPORTANT: Retune to per-bin chord assignments, not a single global chord.
            // Using RetuneLoopToChord(...) here flattens bin harmony (e.g., I-II -> I-I).
            tr.RetuneLoopToCurrentProgression();
        }
    }
    private void ResetLoopFlags()
    {
    }
    private void OnLoopBoundary()
    {
        if (profile == null || Controller.tracks == null)
        {
            ResetLoopFlags();
            return;
        }

        // === Phase/Chord COMMIT path (system-driven) ===
        if (GameFlowManager.VerboseLogging) Debug.Log($"[CHORD][HD][Boundary] pendingSwap={_hasPendingProfileSwap} profile={(profile != null ? profile.name : "<null>")}");
        if (_hasPendingProfileSwap)
        {
            bool appliedProfileSwap = false;

            // Swap to pending profile if any.
            // IMPORTANT: only a real profile swap should reset all tracks to chord 0.
            if (_hasPendingProfileSwap && _pendingProfile != null)
            {
                _progressionOffset = _pendingPivot
                    ? ComputeProgressionOffset(_pendingProfile, GetPlayheadBinSafe())
                    : 0;
                profile = _pendingProfile;
                RecomputeKeyRekeyDelta();
                _pendingProfile = null;
                _hasPendingProfileSwap = false;
                appliedProfileSwap = true;
            }

            if (appliedProfileSwap && profile.chordSequence != null && profile.chordSequence.Count > 0)
            {
                // New profile committed: reset personal sequences and retune per-bin.
                // forceHarmonyDirector=true bypasses the NoteSet's stale chordRegion (baked
                // from the old profile) so notes snap to the new progression's actual chords.
                foreach (var tr in Controller.tracks)
                {
                    if (tr == null) continue;
                    _trackSeq[tr] = new List<int> { 0 };
                    _trackPos[tr] = 0;

                    if (tr.GetPersistentLoopNotes().Count > 0)
                        tr.RetuneLoopToCurrentProgression(forceHarmonyDirector: true);
                }


                // Reset ascension phrasings so notes don't arrive at the line mid-phrase
                // after a chord swap — they restart their countdown from current position.
                var nv = Controller?.noteVisualizer;
                nv?.ResetAscensionPhrasing();
            }

            ResetLoopFlags();
            return; // Important: skip the player-build step this boundary
        }
    }
    
}
