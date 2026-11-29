using UnityEngine;

public class Boundaries : MonoBehaviour
{
    public static Boundaries Instance { get; private set; }

    public BoxCollider2D topBoundary;
    public BoxCollider2D bottomBoundary;
    public BoxCollider2D leftBoundary;
    public BoxCollider2D rightBoundary;
    public Camera mainCamera;
    public GameObject warpPrefab;

    [Header("Wrap")]
    [SerializeField] private bool wrapEnabled = true;

    public static bool WrapEnabled { get; private set; } = true;
    public static void SetWrapEnabled(bool enabled) => WrapEnabled = enabled;

    void Awake()
    {
        Instance = this;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[BOUNDARIES] Awake on {gameObject.name}");
    }

    void OnEnable()
    {
        if (GameFlowManager.VerboseLogging) Debug.Log($"[BOUNDARIES] OnEnable on {gameObject.name}");
    }

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        LayoutWalls();

        if (GameFlowManager.VerboseLogging) Debug.Log($"[BOUNDARIES] Boundaries constructed");

        WrapEnabled = wrapEnabled;

        AddWrap(leftBoundary,   BoundaryWrap.WrapAxis.Horizontal, BoundaryWrap.BoundarySide.Left,   rightBoundary);
        AddWrap(rightBoundary,  BoundaryWrap.WrapAxis.Horizontal, BoundaryWrap.BoundarySide.Right,  leftBoundary); 
        // AddWrap(topBoundary,    BoundaryWrap.WrapAxis.Vertical,   BoundaryWrap.BoundarySide.Top,    bottomBoundary);
        // AddWrap(bottomBoundary, BoundaryWrap.WrapAxis.Vertical,   BoundaryWrap.BoundarySide.Bottom, topBoundary);
        StartCoroutine(AlignBottomToNoteVisualizerWhenReady());
        StartCoroutine(AlignTopToPlayerStatsGridWhenReady());
        SessionAspectLock.ViewportChanged += OnViewportChanged;
    }

    void OnDestroy()
    {
        SessionAspectLock.ViewportChanged -= OnViewportChanged;
        if (Instance == this) Instance = null;
    }

    // The session aspect lock boxed the camera (window narrower/wider than the grid's
    // min/max width), so Camera.aspect changed: re-fit the side walls to the new frame and
    // re-align top/bottom once the camera-space canvas has re-laid-out.
    private void OnViewportChanged()
    {
        if (this == null || !isActiveAndEnabled || mainCamera == null) return;
        LayoutWalls();
        StartCoroutine(AlignBottomToNoteVisualizerWhenReady());
        StartCoroutine(AlignTopToPlayerStatsGridWhenReady());
    }

    private void LayoutWalls()
    {
        float screenHalfHeight = mainCamera.orthographicSize;
        float screenHalfWidth  = screenHalfHeight * mainCamera.aspect;

        if (topBoundary != null)
        {
            topBoundary.transform.position =
                new Vector3(0f, screenHalfHeight + (topBoundary.size.y * 0.5f), 0f);
            topBoundary.size =
                new Vector2(screenHalfWidth * 2f, topBoundary.size.y);
        }

        if (leftBoundary != null)
        {
            leftBoundary.transform.position =
                new Vector3(-screenHalfWidth - (leftBoundary.size.x * 0.5f), 0f, 0f);
            leftBoundary.size =
                new Vector2(leftBoundary.size.x, screenHalfHeight * 2f);
        }

        if (rightBoundary != null)
        {
            rightBoundary.transform.position =
                new Vector3(screenHalfWidth + (rightBoundary.size.x * 0.5f), 0f, 0f);
            rightBoundary.size =
                new Vector2(rightBoundary.size.x, screenHalfHeight * 2f);
        }

        if (bottomBoundary != null)
        {
            bottomBoundary.transform.position =
                new Vector3(0f, -screenHalfHeight - (bottomBoundary.size.y * 0.5f), 0f);
            bottomBoundary.size =
                new Vector2(screenHalfWidth * 2f, bottomBoundary.size.y);
        }
    }

    private void AddWrap(
        BoxCollider2D boundary,
        BoundaryWrap.WrapAxis axis,
        BoundaryWrap.BoundarySide side,
        BoxCollider2D opposite)
    {
        if (boundary == null || opposite == null) return;

        var wrap = boundary.gameObject.GetOrAddComponent<BoundaryWrap>();

        wrap.warpPrefab = warpPrefab;
        wrap.axis = axis;
        wrap.side = side;
        wrap.oppositeBoundary = opposite;
    }
    private System.Collections.IEnumerator AlignBottomToNoteVisualizerWhenReady()
    {
        while (GameFlowManager.Instance == null ||
               GameFlowManager.Instance.noteViz == null)
        {
            yield return null;
        }

        yield return null;
        if (GameFlowManager.VerboseLogging) Debug.Log("[BOUNDARIES] Aligning to NoteViz");
        AlignBottomToVisualizer(GameFlowManager.Instance.noteViz);
        // Re-lock DrumTrack play area now that Canvas layout is final and the anchor Y is valid.
        GameFlowManager.Instance?.activeDrumTrack?.RefreshPlayAreaLock();
    }

    private void AlignBottomToVisualizer(NoteVisualizer viz)
    {
        if (!bottomBoundary || viz == null || mainCamera == null)
            return;

        float screenHalfHeight = mainCamera.orthographicSize;
        float screenHalfWidth  = screenHalfHeight * mainCamera.aspect;

        float thickness = bottomBoundary.size.y;
        if (thickness <= 0f) thickness = 1f;

        float topY = viz.GetTopWorldY();
        if (GameFlowManager.VerboseLogging) Debug.Log($"[BOUNDARIES] NoteViz at {topY}");

        float centerY = topY - (thickness * 0.5f);

        bottomBoundary.transform.position =
            new Vector3(0f, centerY, 0f);
        bottomBoundary.size =
            new Vector2(screenHalfWidth * 2f, thickness);
    }

    private System.Collections.IEnumerator AlignTopToPlayerStatsGridWhenReady()
    {
        while (GameFlowManager.Instance == null ||
               GameFlowManager.Instance.PlayerStatsGrid == null)
        {
            yield return null;
        }

        yield return null;
        if (GameFlowManager.VerboseLogging) Debug.Log("[BOUNDARIES] Aligning to PlayerStatsGrid");
        AlignTopToPlayerStatsGrid(GameFlowManager.Instance.PlayerStatsGrid as RectTransform);
        // Re-lock DrumTrack play area now that Canvas layout is final and the anchor Y is valid.
        GameFlowManager.Instance?.activeDrumTrack?.RefreshPlayAreaLock();
    }

    private void AlignTopToPlayerStatsGrid(RectTransform grid)
    {
        if (!topBoundary || grid == null || mainCamera == null)
            return;

        float screenHalfWidth = mainCamera.orthographicSize * mainCamera.aspect;

        float thickness = topBoundary.size.y;
        if (thickness <= 0f) thickness = 1f;

        var corners = new Vector3[4];
        grid.GetWorldCorners(corners);
        float bottomY = corners[0].y; // bottom-left corner of GameStats

        float centerY = bottomY + (thickness * 0.5f);

        topBoundary.transform.position =
            new Vector3(0f, centerY, 0f);
        topBoundary.size =
            new Vector2(screenHalfWidth * 2f, thickness);
    }
}