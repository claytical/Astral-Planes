using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class NoteVisualizer
{
    // Grow-only scratch buffers reused by RepositionAndPruneMarkers/PruneDeadMarkerEntries
    // so snapshotting noteMarkers before mutating doesn't allocate a fresh array every call.
    private KeyValuePair<(InstrumentTrack, int), Transform>[] _repositionScratch =
        Array.Empty<KeyValuePair<(InstrumentTrack, int), Transform>>();
    private KeyValuePair<(InstrumentTrack, int), Transform>[] _positionUpdateScratch =
        Array.Empty<KeyValuePair<(InstrumentTrack, int), Transform>>();

    public void RecomputeTrackLayout(InstrumentTrack track)
    {
        try
        {
            if (track == null) return;
            if (_loopMarkersDetached) return; // record departed: rows are empty until the next motif

            int trackIndex = Array.IndexOf(_ctrl.tracks, track);
            if (trackIndex < 0 || trackIndex >= trackRows.Count) return;

            RectTransform row = trackRows[trackIndex];
            Rect rowRect = row.rect;

            int totalSteps = Mathf.Max(1, track.GetTotalSteps());
            int binSize = Mathf.Max(1, track.BinSize());

            int leaderBinsBase;
            if (_forcedLeaderSteps >= 1)
                leaderBinsBase = Mathf.Max(1, Mathf.CeilToInt(_forcedLeaderSteps / (float)binSize));
            else
                leaderBinsBase = Mathf.Max(1, _ctrl.GetCommittedLeaderBins());

            int trackBins = Mathf.Max(1, Mathf.CeilToInt(totalSteps / (float)binSize));
            int leaderBinsForPlacement = Mathf.Max(leaderBinsBase, trackBins);

            float bottomWorldY = GetBottomWorldY();
            float bottomLocalY = row.InverseTransformPoint(new Vector3(0f, bottomWorldY, 0f)).y;

            var chosenByStep = ReconcileDuplicateMarkersInRow(row, track);
            RepositionAndPruneMarkers(row, track, rowRect, binSize, leaderBinsForPlacement, bottomLocalY, chosenByStep);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[RECOMPUTE] EXCEPTION track={track?.name ?? "NULL"} ex={ex}");
        }
    }

    private readonly Dictionary<int, Transform> _reconcileChosenByStep = new Dictionary<int, Transform>(64);
    private readonly Dictionary<int, MarkerTag> _reconcileChosenTagByStep = new Dictionary<int, MarkerTag>(64);

    // Pass 1: scan row children, pick the canonical marker per step using priority rules,
    // then force noteMarkers to point at the canonical transform.
    private Dictionary<int, Transform> ReconcileDuplicateMarkersInRow(RectTransform row, InstrumentTrack track)
    {
        // Scratch dictionaries: the result is consumed immediately by RepositionAndPruneMarkers.
        var chosenByStep = _reconcileChosenByStep;
        var chosenTagByStep = _reconcileChosenTagByStep;
        chosenByStep.Clear();
        chosenTagByStep.Clear();

        for (int i = 0; i < row.childCount; i++)
        {
            var child = row.GetChild(i);
            if (!child) continue;

            if (!child.TryGetComponent<MarkerTag>(out var tag) || tag.track != track) continue;

            int step = tag.step;
            if (step < 0) continue;

            if (!chosenByStep.TryGetValue(step, out var existingTf) || !existingTf)
            {
                chosenByStep[step] = child;
                chosenTagByStep[step] = tag;
                continue;
            }

            var existingTag = chosenTagByStep[step];

            // Priority: ascending > non-placeholder > higher burstId
            bool aAsc = tag.isAscending;
            bool bAsc = existingTag != null && existingTag.isAscending;
            bool aPH = tag.isPlaceholder;
            bool bPH = existingTag != null && existingTag.isPlaceholder;
            int aBid = tag.burstId;
            int bBid = existingTag != null ? existingTag.burstId : -999999;

            bool takeA = false;
            if (aAsc != bAsc) takeA = aAsc;
            else if (aPH != bPH) takeA = !aPH;
            else if (aBid != bBid) takeA = aBid > bBid;

            if (takeA)
            {
                chosenByStep[step] = child;
                chosenTagByStep[step] = tag;
            }
        }

        foreach (var kv in chosenByStep)
        {
            int step = kv.Key;
            var tf = kv.Value;
            if (!tf) continue;

            var dictKey = (track, step);
            noteMarkers[dictKey] = tf;
        }

        return chosenByStep;
    }

    // Passes 2+3: reposition canonical markers, then destroy non-canonical duplicates.
    private void RepositionAndPruneMarkers(
        RectTransform row, InstrumentTrack track, Rect rowRect,
        int binSize, int leaderBinsForPlacement, float bottomLocalY,
        Dictionary<int, Transform> chosenByStep)
    {
        var kvs = _repositionScratch;
        int kvsCount = noteMarkers.CopyToScratch(ref kvs);
        _repositionScratch = kvs;
        for (int i = 0; i < kvsCount; i++)
        {
            var kv = kvs[i];
            var key = kv.Key;
            var tf = kv.Value;
            if (key.Item1 != track || !tf) continue;

            float xLocal = ComputeXLocalForTrack(rowRect, track, key.Item2, binSize, leaderBinsForPlacement);
            var lp = tf.localPosition;
            float yLocal = IsAscending(tf) ? lp.y : bottomLocalY;
            tf.localPosition = new Vector3(xLocal, yLocal, lp.z);
        }

        for (int i = row.childCount - 1; i >= 0; i--)
        {
            var child = row.GetChild(i);
            if (!child) continue;

            if (!child.TryGetComponent<MarkerTag>(out var tag) || tag.track != track) continue;

            int step = tag.step;
            if (step < 0) continue;
            if (!chosenByStep.TryGetValue(step, out var canonical) || !canonical) continue;
            if (child == canonical) continue;

            SafeDestroy(child.gameObject);
        }
    }

    public void RequestLeaderGridChange(int newLeaderSteps) {
        // Apply immediately to prevent left-half folding during growth.
        // NOTE: This method previously ignored its parameter; it now becomes the single
        // source of truth for "snap the grid to this leader width" moments.
        _forcedLeaderSteps = (newLeaderSteps > 0) ? Mathf.Max(1, newLeaderSteps) : -1;

         if (_ctrl?.tracks == null) return;
         foreach (var t in _ctrl.tracks)
             if (t) RecomputeTrackLayout(t);
    }

    private readonly List<(InstrumentTrack, int)> _deadMarkerKeys = new();

    // Per-frame registry hygiene: drop entries whose marker was destroyed or whose track is gone.
    private void PruneDeadMarkerEntries()
    {
        // Snapshot to avoid "collection modified" issues if other code mutates noteMarkers this frame.
        var kvs = _positionUpdateScratch;
        int kvsCount = noteMarkers.CopyToScratch(ref kvs);
        _positionUpdateScratch = kvs;

        _deadMarkerKeys.Clear();
        for (int i = 0; i < kvsCount; i++)
        {
            var kvp = kvs[i];
            if (kvp.Value == null || kvp.Key.Item1 == null) _deadMarkerKeys.Add(kvp.Key);
        }
        for (int i = 0; i < _deadMarkerKeys.Count; i++)
            noteMarkers.Remove(_deadMarkerKeys[i]);
    }

    private static bool IsAscending(Transform tf)
    {
        if (tf == null) return false;
        return tf.TryGetComponent<MarkerTag>(out var tag) && tag.isAscending;
    }
}
