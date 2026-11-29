using UnityEngine;

/// <summary>
/// Freezes the gameplay camera's aspect ratio for a session.
///
/// The spawn grid's column count is derived from the aspect when the session starts
/// (DrumTrackGridMapper.AutoSizeSpawnGridIfEnabled) and pooled dust, boundaries and the
/// locked play area are all built from it. If the window changes shape mid-run
/// (Windowed↔Fullscreen on an ultrawide, a window resize), re-deriving all of that is not
/// safe — so instead the camera's viewport rect is pillarboxed/letterboxed back to the
/// locked aspect. Unity's Camera.aspect follows the rect, so GameplayFrame and Boundaries
/// keep reading the session's shape. The next session re-locks to the new screen.
///
/// The lock is also clamped to a [min, max] aspect (from DrumTrackConfig min/maxColumns):
/// a window narrower than the minimum grid width is letterboxed so the whole game view
/// (dust, vehicles, UI on the camera canvas) scales down together instead of losing columns;
/// one wider than the maximum is pillarboxed.
/// </summary>
[DisallowMultipleComponent]
public sealed class SessionAspectLock : MonoBehaviour
{
    private Camera _cam;
    private Camera _bars;
    private float _lockedAspect;
    private int _lastW, _lastH;

    /// <summary>Raised after the boxed viewport (and so Camera.aspect) changes.</summary>
    public static event System.Action ViewportChanged;

    /// <summary>
    /// Locks the current screen aspect, clamped to [<paramref name="minAspect"/>,
    /// <paramref name="maxAspect"/>], for this session, boxes <paramref name="cam"/>'s
    /// viewport to it and returns the locked aspect. Safe to call at every session start.
    /// Non-positive bounds are ignored.
    /// </summary>
    public static float LockToCurrentScreen(Camera cam, float minAspect = 0f, float maxAspect = 0f)
    {
        float aspect = ScreenAspect();
        if (minAspect > 0f) aspect = Mathf.Max(aspect, minAspect);
        if (maxAspect > 0f) aspect = Mathf.Min(aspect, Mathf.Max(maxAspect, minAspect));
        if (cam == null) return aspect;

        var lk = cam.gameObject.GetOrAddComponent<SessionAspectLock>();
        lk._cam = cam;
        lk._lockedAspect = aspect;
        lk._lastW = Screen.width;
        lk._lastH = Screen.height;
        lk.Apply();
        return aspect;
    }

    private static float ScreenAspect() =>
        Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;

    private void OnDestroy()
    {
        if (_bars != null) Destroy(_bars.gameObject);
    }

    private void LateUpdate()
    {
        if (_cam == null || _lockedAspect <= 0f) return;
        if (Screen.width == _lastW && Screen.height == _lastH) return;
        _lastW = Screen.width;
        _lastH = Screen.height;
        Apply();
    }

    private void Apply()
    {
        float screen = ScreenAspect();
        Rect r;
        if (Mathf.Abs(screen - _lockedAspect) < 0.001f)
            r = new Rect(0f, 0f, 1f, 1f);
        else if (screen > _lockedAspect)
        {
            // Screen is wider than the session: pillarbox (bars left/right).
            float w = _lockedAspect / screen;
            r = new Rect((1f - w) * 0.5f, 0f, w, 1f);
        }
        else
        {
            // Screen is taller than the session: letterbox (bars top/bottom).
            float h = screen / _lockedAspect;
            r = new Rect(0f, (1f - h) * 0.5f, 1f, h);
        }

        bool changed = _cam.rect != r;
        _cam.rect = r;
        bool boxed = r.width < 0.999f || r.height < 0.999f;
        SetBarsActive(boxed);
        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[AspectLock] screen={Screen.width}x{Screen.height} locked={_lockedAspect:F3} rect={r}");
        if (changed) ViewportChanged?.Invoke();
    }

    // A camera rect only clears its own viewport, so the bars would show stale frames.
    // A culling-nothing camera underneath clears the whole screen to black.
    private void SetBarsActive(bool on)
    {
        if (!on)
        {
            if (_bars != null) _bars.enabled = false;
            return;
        }
        if (_bars == null)
        {
            var go = new GameObject("SessionAspectLock Bars");
            go.transform.SetParent(transform, false);
            _bars = go.AddComponent<Camera>();
            _bars.clearFlags = CameraClearFlags.SolidColor;
            _bars.backgroundColor = Color.black;
            _bars.cullingMask = 0;
            _bars.orthographic = true;
            _bars.rect = new Rect(0f, 0f, 1f, 1f);
            _bars.tag = "Untagged"; // never becomes Camera.main
        }
        _bars.depth = _cam.depth - 1f;
        _bars.enabled = true;
    }
}
