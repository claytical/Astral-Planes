using UnityEngine;

public partial class NoteVisualizer
{
    // Visual clock MUST match the audio clock: use leader loop length for both x-position and step sampling.
    // GetLeaderSteps() returns the expanded step count (e.g. 32 for a 2-bin loop).
    private void MovePlayheadLine(double leaderStartDsp)
    {
        var clk = _drum.Clock.WithAnchor(leaderStartDsp);
        float globalNormalized = (float)(clk.PosInLeader(AudioSettings.dspTime) / clk.LeaderLoopSec);
        GetTimelineSpanForPlayhead(out float xLeft, out float xRight);
        float xPos = Mathf.Lerp(xLeft, xRight, Mathf.Clamp01(globalNormalized));
        playheadLine.anchoredPosition = new Vector2(xPos, playheadLine.anchoredPosition.y);
    }

    private static readonly Vector3[] s_timelineCorners = new Vector3[4];

    // The timeline's (NoteRows) left/right edges in the playhead's anchoredPosition space, so the
    // playhead sweeps exactly the span the markers are laid out across (side padding included).
    // The playhead is anchored to its parent's bottom-left, so anchored x = local x − parent xMin.
    private void GetTimelineSpanForPlayhead(out float xLeft, out float xRight)
    {
        var parent = playheadLine.parent as RectTransform;
        if (parent == null)
        {
            xLeft = 0f;
            xRight = GetScreenWidth();
            return;
        }
        if (_selfRect == null) _selfRect = (RectTransform)transform;
        _selfRect.GetWorldCorners(s_timelineCorners); // [0]=BL [3]=BR
        float xMin = parent.rect.xMin;
        xLeft  = parent.InverseTransformPoint(s_timelineCorners[0]).x - xMin;
        xRight = parent.InverseTransformPoint(s_timelineCorners[3]).x - xMin;
    }

    private bool RefreshCoreRefs(bool force = false)
    {
        // Cache the singleton once (still cheap, but avoid repeating per-frame)
        if (Gfm == null) return false;

        // Pull current references from GFM
        var newDrum = GameRefs.Drums;
        var newCtrl = GameRefs.Tracks;

        // If we have never bound, or something changed (scene swap / re-register), update caches.
        if (force || _drum != newDrum || _ctrl != newCtrl)
        {
            _drum = newDrum;
            _ctrl = newCtrl;
        }
        ascensionDirector?.Initialize(_drum);

        return (_drum != null && _ctrl != null && _ctrl.tracks != null);
    }

    // Returns false if no usable anchor is available (Update should return early).
    // Writes the resolved anchor DSP time into leaderStartDsp.
    private bool TickAnchorGuard(out double leaderStartDsp)
    {
        leaderStartDsp =
            (_drum.leaderStartDspTime > 0.0) ? _drum.leaderStartDspTime :
            (_drum.startDspTime > 0.0)       ? _drum.startDspTime :
                                               0.0;

        if (leaderStartDsp <= 0.0)
        {
            if (!_hasCachedDrumAnchor)
                return false;
            leaderStartDsp = _cachedLeaderStartDspTime;
        }
        else
        {
            _hasCachedDrumAnchor = true;
            _cachedLeaderStartDspTime = leaderStartDsp;
        }
        return true;
    }

    private Canvas _screenWidthCanvas;
    private RectTransform _screenWidthRect;

    private float GetScreenWidth() {
        if (_screenWidthCanvas != _worldSpaceCanvas || _screenWidthRect == null)
        {
            _screenWidthCanvas = _worldSpaceCanvas;
            _screenWidthRect = _worldSpaceCanvas.GetComponent<RectTransform>();
        }
        return _screenWidthRect.rect.width;
    }
}
