using System;
using System.Collections.Generic;
using UnityEngine;

public partial class NoteVisualizer
{
    // Scratch collections for the sync/canonicalize passes (burst and expansion events).
    // None of these passes re-enter each other while a scratch is being iterated.
    private readonly List<(InstrumentTrack, int)> _syncKeyScratch = new List<(InstrumentTrack, int)>(64);
    private readonly HashSet<int> _canonicalLoopSteps = new HashSet<int>();
    private readonly HashSet<Transform> _orphanOwnedScratch = new HashSet<Transform>();
    private readonly List<GameObject> _orphanDestroyScratch = new List<GameObject>(32);

   public void ForceSyncMarkersToPersistentLoop(InstrumentTrack track)
{
    if (track == null) return;
    // Loop markers left with the record; the loop still plays but stays off the timeline.
    if (_loopMarkersDetached) return;
    if (_ctrl == null || _ctrl.tracks == null) return;

    int trackIndex = Array.IndexOf(_ctrl.tracks, track);
    if (trackIndex < 0 || trackIndex >= trackRows.Count) return;

    int totalSteps = Mathf.Max(1, track.GetTotalSteps());

    // Build authoritative set of loop-owned steps (what should exist visually).
    var loopNotes = track.GetPersistentLoopNotes();
    var loopSteps = new HashSet<int>();
    if (loopNotes != null)
    {
        foreach (var (step, _, _, _, _) in loopNotes)
        {
            if (step >= 0 && step < totalSteps)
                loopSteps.Add(step);
        }
    }

    // 1) Remove stale dictionary markers (steps no longer in the persistent loop OR out of range).
    //    Do NOT destroy ascending markers mid-flight.
    if (noteMarkers != null)
    {
        var keys = _syncKeyScratch;
        keys.Clear();
        foreach (var k in noteMarkers.Keys)
            if (k.Item1 == track) keys.Add(k);
        foreach (var key in keys)
        {

            int step = key.Item2;

            bool outOfRange = (step < 0 || step >= totalSteps);
            bool notInLoop  = !loopSteps.Contains(step);

            if (!outOfRange && !notInLoop) continue;

            if (noteMarkers.TryGetValue(key, out var tr) && tr != null)
            {
                if (tr.TryGetComponent<MarkerTag>(out var tag) && tag.isAscending)
                    continue; // keep in-flight ascension markers intact

                // Safe to destroy (orphan / out-of-window)
                SafeDestroy(tr.gameObject);
            }

            noteMarkers.Remove(key);
        }
    }

    // 2) Remove stale row children that are loop-owned but not present in the dictionary anymore.
    //    This catches any UI stragglers not tracked in noteMarkers.
    var row = trackRows[trackIndex];
    for (int i = row.childCount - 1; i >= 0; i--)
    {
        var child = row.GetChild(i);
        if (!child) continue;

        if (!child.TryGetComponent<MarkerTag>(out var tag)) continue;
        if (tag.track != track) continue;
        if (tag.isAscending) continue;

        int step = tag.step;

        bool outOfRange = (step < 0 || step >= totalSteps);
        bool notInLoop  = !loopSteps.Contains(step);

        // IMPORTANT: only hard-remove "loop-owned" markers here.
        // Burst-owned markers (burstId >= 0) are governed by burst cleanup logic.
        bool loopOwned = tag.burstId < 0;

        if ((outOfRange || notInLoop) && loopOwned)
        {
            SafeDestroy(child.gameObject);
        }
    }

    // 3) Ensure every loop step has a marker (re-add missing ones).
    foreach (int step in loopSteps)
        PlacePersistentNoteMarker(track, step, lit: true, burstId: -1);

    // 4) Relayout after removals/additions.
    RecomputeTrackLayout(track);
    CheckMarkerConsistency(track, "force-sync");
}

    public void CanonicalizeTrackMarkers(InstrumentTrack track, int currentBurstId)
    {
        if (track == null || _loopMarkersDetached) return;

        int trackIndex = Array.IndexOf(_ctrl.tracks, track);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[CANONICALIZE TRACK MARKERS] {track.name} for {currentBurstId}");
        if (trackIndex < 0 || trackIndex >= trackRows.Count) return;
        var row = trackRows[trackIndex];

        var loopSteps = _canonicalLoopSteps;
        loopSteps.Clear();
        var loopNotes = track.GetPersistentLoopNotes();
        if (loopNotes != null)
            foreach (var n in loopNotes) loopSteps.Add(n.Item1);

        RemoveStaleMarkerEntries(track);
        NormalizeTagsOnRow(row, track, loopSteps, currentBurstId);
        // (A second dead-entry prune used to run here. SafeDestroy now drops a marker's registry
        // entry as it destroys it, so NormalizeTagsOnRow can't leave one behind.)

        RecomputeTrackLayout(track);
        int activeBurst = (currentBurstId >= 0) ? currentBurstId : track.currentBurstId;
        DestroyOrphanRowMarkers(track, activeBurst);
        CheckMarkerConsistency(track, "canonicalize");
    }

    private void RemoveStaleMarkerEntries(InstrumentTrack track)
    {
        var toRemove = _syncKeyScratch;
        toRemove.Clear();
        foreach (var kv in noteMarkers)
        {
            if (kv.Key.Item1 == track && (kv.Value == null || kv.Value.gameObject == null))
                toRemove.Add(kv.Key);
        }
        foreach (var k in toRemove)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log($"[CANONICALIZE TRACK MARKERS] Remove {k.Item1}");
            noteMarkers.Remove(k);
        }
    }

    private void NormalizeTagsOnRow(RectTransform row, InstrumentTrack track, HashSet<int> loopSteps, int currentBurstId)
    {
        var tags = row.GetComponentsInChildren<MarkerTag>(includeInactive: true);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[CANONICALIZE TRACK MARKERS] Tags: {tags.Length}");

        foreach (var tag in tags)
        {
            if (!tag || tag.track != track) continue;
            if (tag.isAscending) continue;

            bool isLoop = loopSteps.Contains(tag.step);
            bool inFilledBin = SafeIsStepInFilledBin(track, tag.step);
            if (!isLoop && tag.isPlaceholder)
            {
                // Keep placeholders that belong to this canonicalization burst even if bin
                // isn’t filled yet — prevents just-placed expansion markers from being
                // destroyed immediately (which broke NoteTether end targets).
                if (tag.burstId == currentBurstId)
                {
                    var key = (track, tag.step);
                    noteMarkers[key] = tag.transform;
                    var ml = tag.gameObject.GetOrAddComponent<MarkerLight>();
                    ml.SetGrey(track.DisplayColor);
                    continue;
                }

                if (!inFilledBin)
                {
                    SafeDestroy(tag.gameObject);
                    continue;
                }
            }
            if (isLoop)
            {
                // Density-injection guard: placeholder for current burst whose step is
                // already committed by a previous burst — preserve placeholder so Vehicle
                // can still target it for release.
                if (tag.isPlaceholder && tag.burstId == currentBurstId)
                {
                    noteMarkers[(track, tag.step)] = tag.transform;
                    continue;
                }

                tag.isPlaceholder = false;
                var key = (track, tag.step);
                noteMarkers[key] = tag.transform;
                continue;
            }

            if (tag.isPlaceholder)
            {
                if (GameFlowManager.VerboseLogging) Debug.Log($"[CANONICALIZE TRACK MARKERS] Placeholder Tag: {tag.gameObject.name}");

                if (tag.burstId != currentBurstId)
                {
                    if (GameFlowManager.VerboseLogging) Debug.Log($"[CANONICALIZE TRACK MARKERS] Placeholder Tag: {tag.gameObject.name} BurstID is not Current BurstID");
                    SafeDestroy(tag.gameObject);
                    continue;
                }

                tag.burstId = currentBurstId;
                var key = (track, tag.step);
                noteMarkers[key] = tag.transform;
            }
            else
            {
                // Non-placeholder not in loop — neutralize to loop for safety, don’t destroy.
                tag.burstId = -1;
                tag.isPlaceholder = false;
                var key = (track, tag.step);
                noteMarkers[key] = tag.transform;
            }
        }
    }


    private static bool SafeIsStepInFilledBin(InstrumentTrack track, int stepIndex)
    {
        try
        {
            // New API name
            if (track != null && track.IsStepInFilledBin(stepIndex)) return true;
            return false;
        }
        catch
        {
            // Older builds without IsStepInFilledBin → assume filled so UI doesn’t disappear
            return true;
        }
    }

    private void DestroyOrphanRowMarkers(InstrumentTrack track, int activeBurstId)
{
    int trackIndex = Array.IndexOf(_ctrl.tracks, track);
    if (trackIndex < 0 || trackIndex >= trackRows.Count) return;

    var row = trackRows[trackIndex];

    // Build dict-owned set for this track once (prevents O(n^2) checks)
    var owned = _orphanOwnedScratch;
    owned.Clear();
    foreach (var kv in noteMarkers)
    {
        if (kv.Key.Item1 != track) continue;
        if (kv.Value) owned.Add(kv.Value);
    }

    var toDestroy = _orphanDestroyScratch;
    toDestroy.Clear();

    for (int i = 0; i < row.childCount; i++)
    {
        var child = row.GetChild(i);
        if (!child) continue;

        child.TryGetComponent<MarkerTag>(out var tag);

        // If untagged and not dict-owned, it's unmanaged "mystery" content.
        if (tag == null)
        {
            bool isOwned = owned.Contains(child);
            if (!isOwned)
            {
                // Treat as orphan candidate (safe because we only act within the row)
                toDestroy.Add(child.gameObject);
            }
            continue;
        }

        // Never treat an in-flight ascent marker as an orphan.
        if (tag.isAscending)
            continue;

        var key = (track, tag.step);

        bool hasKey = noteMarkers.TryGetValue(key, out var tr) && tr;
        bool sameObject = hasKey && tr.gameObject == child.gameObject;

        bool inFilledBin = SafeIsStepInFilledBin(track, tag.step);

        // Only consider destroying placeholders if their bin is filled.
        bool stalePlaceholder = tag.isPlaceholder && inFilledBin && (tag.burstId >= 0) && (tag.burstId != activeBurstId);

        // Duplicate object (dict has key, but points to a different GO)
        bool duplicateForKey = hasKey && !sameObject;

        // Extra safety: if the dict-owned marker is ascending, do not destroy anything for this key.
        if (duplicateForKey)
        {
            if (tr.TryGetComponent<MarkerTag>(out var dictTag) && dictTag.isAscending)
                duplicateForKey = false;
        }

        if (duplicateForKey && GameFlowManager.VerboseLogging)
            Debug.Log($"[MARKER:DRIFT] duplicate-for-step destroyed after relayout: {track.name} step={tag.step} " +
                      $"tagTrack={(tag.track ? tag.track.name : "null")}");
        if (stalePlaceholder || duplicateForKey)
            toDestroy.Add(child.gameObject);

    }

    foreach (var go in toDestroy)
        SafeDestroy(go);
    toDestroy.Clear();
    owned.Clear();
}

    // [MARKER:DRIFT] (VerboseLogging only): after a sync, every non-ascending marker this track's
    // row holds should be the registry's marker for its step, one per step. A line here means a
    // pass left the row and noteMarkers disagreeing. If playtests show none, the defensive passes
    // (DestroyOrphanRowMarkers' duplicate rule, TryAdoptMarker) can be deleted.
    private readonly HashSet<int> _driftSeenSteps = new HashSet<int>();

    private void CheckMarkerConsistency(InstrumentTrack track, string where)
    {
        if (!GameFlowManager.VerboseLogging || track == null || _ctrl?.tracks == null) return;
        int trackIndex = Array.IndexOf(_ctrl.tracks, track);
        if (trackIndex < 0 || trackIndex >= trackRows.Count) return;
        var row = trackRows[trackIndex];
        _driftSeenSteps.Clear();
        for (int i = 0; i < row.childCount; i++)
        {
            var child = row.GetChild(i);
            if (!child || !child.gameObject.activeSelf) continue;
            if (!child.TryGetComponent<MarkerTag>(out var tag) || tag.track != track || tag.isAscending) continue;
            if (!_driftSeenSteps.Add(tag.step))
                Debug.Log($"[MARKER:DRIFT] {where}: two markers for {track.name} step={tag.step}");
            if (!noteMarkers.TryGetValue((track, tag.step), out var tr) || tr != child)
                Debug.Log($"[MARKER:DRIFT] {where}: {track.name} step={tag.step} marker in row is not the registry's ({(tr ? tr.name : "none")})");
        }
    }
}
