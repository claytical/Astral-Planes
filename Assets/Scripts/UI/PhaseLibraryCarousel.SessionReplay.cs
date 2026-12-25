using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── Session replay (TrackFinished) ───────────────────────────────────────────
// Plays a finished session's records on the carousel's orbits, with no input. Each run of motifs
// recorded in one phase is a "song": its records sit on one orbit in played order, the ring turns to
// the next one every replayLoopsPerMotif loops (timed like the idle auto-advance), and at the end of
// the song the audio fades out, the view moves up to the next song's orbit and the audio fades in.
//
// The songs become the phases of a runtime PhaseLibrary (slot 0, the tutorial's, stays empty), so the
// orbit, label and graph code runs unchanged. The preview player keeps the authored library: it
// resolves each snapshot by its own ids.
public partial class PhaseLibraryCarousel
{
    [Header("Session Replay (TrackFinished)")]
    [Tooltip("On: this carousel shows nothing and takes no input until PlaySession is called " +
             "(TrackFinishedSequence). Off everywhere else.")]
    [SerializeField] private bool sessionReplay = false;

    [Tooltip("Full loops each motif plays before the ring turns to the next one.")]
    [SerializeField, Min(1)] private int replayLoopsPerMotif = 2;

    [Tooltip("Seconds the audio takes to fade out at the end of a phase and in at the start of the next. " +
             "Shortened to half of the last motif's playing time when its loops are very short.")]
    [SerializeField, Min(0f)] private float songFadeSeconds = 1.5f;

    [Tooltip("Seconds the view takes to move up to the next phase.")]
    [SerializeField, Min(0.05f)] private float phaseShiftSeconds = 1.2f;

    private PhaseLibrary _sessionLibrary;

    private void StartForSessionReplay()
    {
        _engaged = false; // no input polling, and Options hides its carousel-only rows
        InitSlotLayout();
        if (pressToStartCue != null) pressToStartCue.SetActive(false);
        if (selectionLabel != null) selectionLabel.gameObject.SetActive(false);
        if (orbitLines != null) orbitLines.Clear();
        foreach (var g in _pool) g.gameObject.SetActive(false);
        SubscribePreviewEvents();
    }

    /// <summary>Plays every record once through, in order, and returns when the last one has faded out.
    /// Returns straight away when none of them can be played.</summary>
    public IEnumerator PlaySession(IReadOnlyList<MotifSnapshot> records)
    {
        if (!sessionReplay || previewPlayer == null || !BuildSessionLibrary(records)) yield break;

        _phase = 1;
        _motif = 0;
        _hasEntries = true;
        if (selectionLabel != null) selectionLabel.gameObject.SetActive(true);
        BuildInitialScene();
        if (_groups.Count == 0) yield break; // no usable camera (already logged)

        previewPlayer.SetBeat(true);
        previewPlayer.FadeTo(0f, 0f);
        UpdatePreviewForCenter();

        int songs = phaseLibrary.phases.Count - 1;
        for (int song = 1; song <= songs; song++)
        {
            if (song > 1) yield return ShiftPhase(1, song, 0, phaseShiftSeconds); // starts its preview on landing
            previewPlayer.FadeTo(1f, songFadeSeconds);

            int count = phaseLibrary.phases[song].motifs.Count;
            for (int m = 0; m < count - 1; m++) yield return TurnToNextRecord(song, m + 1);
            yield return FadeOutSong();
        }
    }

    // Lets the current record finish its loops, then lands the next one on the loop boundary. Records
    // that don't share a tempo can't be switched seamlessly: TurnRing restarts the preview instead.
    private IEnumerator TurnToNextRecord(int song, int next)
    {
        previewPlayer.PreloadDrums(phaseLibrary.phases[song].motifs[next]);

        double boundary  = ReplayEndDsp();
        double slideLead = slideDuration + kAutoSettleMarginSec;
        yield return WaitForDsp(boundary - slideLead - kAutoQueueLeadSec);
        bool queued = previewPlayer.QueueContinuous(GetEntry(song, next).Snapshot, boundary);
        yield return WaitForDsp(boundary - slideLead);
        yield return TurnRing(song, next, previewQueued: queued);

        // Until the queued switch sounds, the player's clock is still the outgoing record's.
        while (previewPlayer.HasPendingSwitch) yield return null;
    }

    // Reaches silence on the record's last loop boundary.
    private IEnumerator FadeOutSong()
    {
        double end  = ReplayEndDsp();
        float  fade = Mathf.Min(songFadeSeconds, replayLoopsPerMotif * previewPlayer.LoopLengthSec * 0.5f);
        yield return WaitForDsp(end - fade);
        previewPlayer.FadeTo(0f, fade);
        yield return WaitForDsp(end);
        previewPlayer.Stop();
    }

    private double ReplayEndDsp() =>
        previewPlayer.LoopStartDsp + replayLoopsPerMotif * (double)previewPlayer.LoopLengthSec;

    private IEnumerator WaitForDsp(double dsp)
    {
        while (previewPlayer.IsPlaying && AudioSettings.dspTime < dsp) yield return null;
    }

    // Groups the playable records into songs and points the carousel at them. False when there are none.
    private bool BuildSessionLibrary(IReadOnlyList<MotifSnapshot> records)
    {
        var authored = phaseLibrary;
        var library  = ScriptableObject.CreateInstance<PhaseLibrary>();
        library.phases.Add(new PhaseLibrary.Phase()); // slot 0 is the tutorial's special case

        _entries.Clear();
        PhaseLibrary.Phase song = null;
        MotifSnapshot previous = null;
        if (records != null)
            foreach (var snap in records)
            {
                var plan = RingPlaybackPlan.Build(snap, authored);
                if (plan == null) continue; // nothing recorded in it, or its motif is gone

                if (previous == null || snap.PhaseId != previous.PhaseId || snap.PhaseIndex != previous.PhaseIndex)
                {
                    song = new PhaseLibrary.Phase { phaseId = snap.PhaseId, phaseName = PhaseNameOf(snap, authored) };
                    library.phases.Add(song);
                }
                previous = snap;

                int p = library.phases.Count - 1, m = song.motifs.Count;
                song.motifs.Add(plan.Motif);
                _entries[(p, m)] = new CarouselEntry
                {
                    Snapshot   = snap,
                    PhaseId    = snap.PhaseId,
                    PhaseIndex = p,
                    MotifIndex = m,
                    MotifId    = snap.MotifId,
                };
            }

        if (song == null)
        {
            Destroy(library);
            return false;
        }

        _sessionLibrary = library;
        phaseLibrary    = library;
        _graph = new MotifMazeGraph(library, (p, m) => _entries.ContainsKey((p, m)));
        // Every song opens on its first record, not the one level with where the last song ended.
        for (int p = 1; p < library.phases.Count; p++) _graph.Remember(p, 0);
        return true;
    }

    private static string PhaseNameOf(MotifSnapshot snap, PhaseLibrary library)
    {
        var phase = string.IsNullOrEmpty(snap.PhaseId) ? null : library.phases.Find(p => p != null && p.phaseId == snap.PhaseId);
        if (phase == null && snap.PhaseIndex >= 0 && snap.PhaseIndex < library.phases.Count) phase = library.phases[snap.PhaseIndex];
        return phase != null ? phase.phaseName : string.Empty;
    }
}
