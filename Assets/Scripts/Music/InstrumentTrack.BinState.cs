using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class InstrumentTrack
{
    private void InitializeBinChords(int maxBins)
    {
        _binFillOrder = new List<int>(new int[maxBins]);
        _binChordIndex = new List<int>(Enumerable.Repeat(-1, maxBins));
        _nextFillOrdinal = 1;
    }
    private void EnsureBinList()
    {
        int want = Mathf.Max(1, maxLoopMultiplier);

        if (_binFilled == null)
            _binFilled = new List<bool>(want);

        while (_binFilled.Count < want)
            _binFilled.Add(false);

        if (_binFilled.Count > want)
            _binFilled.RemoveRange(want, _binFilled.Count - want);

        // Keep _binCompletionTime in sync with _binFilled size.
        if (_binCompletionTime == null || _binCompletionTime.Length != want)
        {
            var old = _binCompletionTime;
            _binCompletionTime = new float[want];
            for (int i = 0; i < want; i++)
                _binCompletionTime[i] = (old != null && i < old.Length) ? old[i] : -1f;
        }

        if (binAllocated == null || binAllocated.Length != maxLoopMultiplier) {
            var old = binAllocated;
            binAllocated = new bool[maxLoopMultiplier];
            if (old != null) {
                int n = Mathf.Min(old.Length, binAllocated.Length);
                for (int i = 0; i < n; i++) binAllocated[i] = old[i];
            }
        }
        if (_binEverFilled == null || _binEverFilled.Length != want)
        {
            var old = _binEverFilled;
            _binEverFilled = new bool[want];
            for (int i = 0; old != null && i < Mathf.Min(old.Length, want); i++)
                _binEverFilled[i] = old[i];
        }
        Harmony_Bins_EnsureSize(_binFilled.Count);
    }

    // Bins that have completed a ring at least once in this motif. Unlike _binFilled, a bin stays
    // marked after its notes ascend; cleared when the bin is collapsed away or the motif resets.
    private bool[] _binEverFilled;

    /// <summary>
    /// True when the loop is at full width and every bin has completed a ring this motif. This is
    /// the SuperNode condition. Width alone isn't enough: a riff longer than the bar starts the
    /// track wide, and a burst lost entirely leaves the track wide with an empty bin.
    /// </summary>
    public bool IsFullyExpanded
    {
        get
        {
            int max = Mathf.Max(1, maxLoopMultiplier);
            if (loopMultiplier < max || _binEverFilled == null || _binEverFilled.Length < max) return false;
            for (int b = 0; b < max; b++)
                if (!_binEverFilled[b]) return false;
            return true;
        }
    }

    public bool IsBinAllocated(int bin) {
        if (binAllocated == null) return false;
        if (bin < 0 || bin >= binAllocated.Length) return false;
        return binAllocated[bin];
    }
    private void SetBinAllocated(int bin, bool v) {
        EnsureBinList();
        if (bin < 0 || bin >= binAllocated.Length) return;
        binAllocated[bin] = v;
    }

    private int HighestFilledBinIndex()
    {
        EnsureBinList();
        for (int i = _binFilled.Count - 1; i >= 0; i--)
            if (_binFilled[i]) return i;
        return -1;
    }

    private int HighestAllocatedBinIndex()
    {
        EnsureBinList();
        int hi = GetHighestAllocatedBin(); // already respects binAllocated[]
        return hi;
    }

    /// <summary>
    /// Track span should be derived from ALLOCATED bins (timeline stability),
    /// not FILLED bins (content). Filled bins control silence vs sound.
    /// </summary>
    // Clears allocation, fill flag, completion time, and harmony state for every bin
    // from fromBin (inclusive) up to maxLoopMultiplier. Used by both collapse paths.
    private void ClearBinsAbove(int fromBin)
    {
        EnsureBinList();
        for (int b = fromBin; b < maxLoopMultiplier; b++)
        {
            SetBinAllocated(b, false);
            if (b < _binFilled.Count) _binFilled[b] = false;
            _binEverFilled[b] = false;
            if (_binCompletionTime != null && b < _binCompletionTime.Length) _binCompletionTime[b] = -1f;
            Harmony_OnBinEmptied(b);
        }
    }

    /// <summary>
    /// First bin within the active span that was emptied by note ascension: allocated but
    /// unfilled, with no committed notes and no in-flight burst (allocated-but-unfilled is
    /// also the state of a bin whose burst hasn't been collected yet — those are excluded
    /// via HasOutstandingNotesInRange). Returns -1 when no such bin exists.
    /// </summary>
    public int GetFirstEmptyAllocatedBin()
    {
        EnsureBinList();
        int binSize = Mathf.Max(1, BinSize());
        int span = Mathf.Clamp(loopMultiplier, 1, _binFilled.Count);
        for (int b = 0; b < span; b++)
        {
            if (!IsBinAllocated(b) || _binFilled[b]) continue;
            if (HasAnyNoteInBin(b)) continue;
            if (HasOutstandingNotesInRange(b * binSize, (b + 1) * binSize)) continue;
            return b;
        }
        return -1;
    }

    // Advances the bin cursor to at least targetBin+1, clamped to loopMultiplier.
    // ByVoice tracks suppress cursor movement — their cursor advances via NotifyBinFilled.
    private void AdvanceCursorPastBin(int targetBin)
    {
        var rp = _activeProfile ?? MusicalRoleProfileLibrary.GetProfile(assignedRole);
        if (rp != null && rp.configSelectionMode == RoleConfigSelectionMode.ByVoice) return;
        if (GetBinCursor() <= targetBin) SetBinCursor(targetBin + 1);
        if (loopMultiplier > 0 && GetBinCursor() > loopMultiplier) SetBinCursor(loopMultiplier);
    }

    private int EffectiveLoopBins()
    {
        int maxBins = Mathf.Max(1, maxLoopMultiplier);

        int hiAlloc = HighestAllocatedBinIndex();
        int binsFromAlloc = Mathf.Clamp(hiAlloc + 1, 1, maxBins);

        int hiFill = HighestFilledBinIndex();
        int binsFromFill = Mathf.Clamp(hiFill + 1, 1, maxBins);

        // While expanding/mapping, never let the span contract.
        if (_expansionCtrl != null && _expansionCtrl.IsExpandingAndMapping)
            return Mathf.Max(binsFromAlloc, Mathf.Max(1, loopMultiplier));
        // IMPORTANT: span = allocation (stable). Fill just makes bins audible or silent.
        return Mathf.Max(1, binsFromAlloc);
    }

    private void SyncSpanFromBins()
    {
        // Span is allocation-driven; do not shrink here.
        int want = EffectiveLoopBins();
        if (want > loopMultiplier)
            loopMultiplier = want;

        _totalSteps = loopMultiplier * BinSize();
    }

    private void SetBinFilled(int bin, bool filled)
    {
        EnsureBinList();
        if (bin < 0 || bin >= _binFilled.Count) return;
        if (filled) _binEverFilled[bin] = true;
        if (_binFilled[bin] == filled) return;

        _binFilled[bin] = filled;

        // Record wall-clock completion time for the bridge visualizer.
        if (filled && _binCompletionTime != null && bin < _binCompletionTime.Length)
            _binCompletionTime[bin] = Time.time;

        // Commit the audible span to match filled bins.
        SyncSpanFromBins();

        // Force cache rebuild so PlayLoopedNotesInBin hears this bin immediately.
        if (filled) _loopCacheDirtyPending = true;

        if (filled) { OnBinFilled?.Invoke(this, bin); TutorialEvents.RaiseRingCompleted(); }
    }

    // Bar and leader lengths come from the drum's TransportClock: the same anchor and loop the
    // drum's own boundaries use. (Before 2026-12-07 these were rebuilt here from the clip bar ×
    // the controller's multiplier; an earlier version compounded the multiplier, giving a 9-bar
    // "leader" for a 3-bin loop and trimming notes to 10 ms.)
    private float BaseLoopSeconds() => drumTrack != null ? (float)drumTrack.Clock.BarSec : 0f;
    private int   MyMultiplier()     => Mathf.Max(1, loopMultiplier);
    // Bar × the widest track's multiplier: the span this track's notes are windowed against.
    // (Equal to the drum's leader loop except during a deferred step change.)
    private float LeaderLengthSec() =>
        drumTrack != null ? (float)drumTrack.Clock.BarSec * Mathf.Max(1, controller?.GetMaxLoopMultiplier() ?? 1) : 0f;
    private float TimeInLeader() {
        if (drumTrack == null) return 0f;
        float L = LeaderLengthSec();
        if (L <= 0f) return 0f;
        // Anchored on the rolling loop boundary (resets at each real boundary), clamped at 0
        // before a scheduled start.
        double elapsed = drumTrack.Clock.Elapsed(AudioSettings.dspTime);
        return elapsed <= 0.0 ? 0f : (float)(elapsed % L);
    }

    private float RemainingActiveWindowSec() {
        float my = BaseLoopSeconds() * MyMultiplier();
        float L  = LeaderLengthSec();
        if (L <= 0f) return float.MaxValue;
        float tin = TimeInLeader();
        return Mathf.Max(0f, my - tin);
    }

    public int GetHighestAllocatedBin()
    {
        if (binAllocated == null) return -1;

        // IMPORTANT: allocation is a stable frontier; do NOT clamp by loopMultiplier.
        for (int i = binAllocated.Length - 1; i >= 0; i--)
            if (binAllocated[i]) return i;

        return -1;
    }
    public int GetHighestFilledBin()
    {
        EnsureBinList();

        // IMPORTANT: filled is a content frontier; do NOT clamp by loopMultiplier either.
        // (You can choose to clamp for "audible span" decisions elsewhere, but not for frontier detection.)
        for (int i = _binFilled.Count - 1; i >= 0; i--)
            if (_binFilled[i]) return i;

        return -1;
    }
    public bool IsBinFilled(int binIndex)
    {
        EnsureBinList();

        return binIndex >= 0
               && binIndex < _binFilled.Count
               && _binFilled[binIndex];
    }
    public int GetFilledBinCount()
    {
        EnsureBinList();
        return _binFilled?.Count(b => b) ?? 0;
    }
    /// <summary>
    /// Returns the Time.time value at which the given bin was marked filled,
    /// or -1 if the bin has not been filled yet.
    /// </summary>
    public float GetBinCompletionTime(int binIndex)
    {
        if (_binCompletionTime == null || binIndex < 0 || binIndex >= _binCompletionTime.Length)
            return -1f;
        return _binCompletionTime[binIndex];
    }
    public void ResetBinsForPhase()
    {
        // Hard reset of bin span + allocation for a clean new phase/motif.
        int want = Mathf.Max(1, maxLoopMultiplier);

        _binFilled = Enumerable.Repeat(false, want).ToList();
        _binCompletionTime = Enumerable.Repeat(-1f, want).ToArray();
        _binEverFilled = new bool[want];

        // Allocation drives span (EffectiveLoopBins). Ensure we clear it too.
        binAllocated = new bool[want];

        // Harmony bookkeeping per-bin should restart clean.
        InitializeBinChords(want);

        ResetBinCursor();
        loopMultiplier = 1;                    // tracks don't pre-expand; width grows on demand
        _totalSteps    = BinSize() * loopMultiplier;
    }
    public void ResetBinStateForNewPhase()
    {
        // Cursor-mode
        SetBinCursor(0);

        // Loop span: force a single bin wide loop (no hidden carryover)
        loopMultiplier = 1;

        _binFilled.Clear();
        _binEverFilled = null;

        _expansionCtrl?.ResetForNewPhase();

    }
    /// <summary>
    /// Single hard reset entry point for motif boundaries.
    /// Clears loop content, bin allocation, burst state, and expansion/mapping flags.
    /// Intended to be called exactly once by the motif authority (e.g., GameFlowManager).
    /// </summary>
    public void BeginNewMotifHardClear(string reason = "BeginNewMotif")
    {
        _binNoteSets = null;
        Debug.LogWarning(
            $"[TRK:CLEAR_LOOP] track={name} fn=BeginNewMotifHardClear reason={reason} " +
            $"persistentCount={(persistentLoopNotes != null ? persistentLoopNotes.Count : -1)} " +
            $"spawnedNotesCount={(_spawnedNotes != null ? _spawnedNotes.Count : -1)} " +
            $"burstRemainingCount={_bursts?.Count ?? -1}\n" +
            Environment.StackTrace);

        persistentLoopNotes?.Clear();
        _loopCacheDirtyPending = true;

        // Provenance belongs to the old maze; the interstitial maze rebuilds the grid.
        _noteOriginCells.Clear();
        _originCellQueue.Clear();
        _lastOriginBatch.Clear();
        _lastOriginBatchCursor = 0;

        _loopNotes?.Clear();
        _spawnedNotes?.Clear();

        _bursts?.Clear();

        ResetBinStateForNewPhase();
        ResetBinsForPhase();
    }
}
