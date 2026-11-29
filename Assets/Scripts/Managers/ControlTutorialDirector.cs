using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class ControlTutorialDirector : MonoBehaviour
{
    public static ControlTutorialDirector Instance { get; private set; }

    private enum PrimaryMode
    {
        Hidden,
        PressAnyAuto,
        JoinSouth,
        Sandbox      // GeneratedTrack control sandbox: ControlSandboxDirector drives the panel
    }

    [Header("Primary (global)")]
    [Tooltip("Prefab that contains a ControlTutorialHighlight (or has one in children). Re-instantiated per scene.")]
    [SerializeField] private GameObject primaryPrefab;

    [Tooltip("Keyboard & mouse version of the primary prompt, used by the control sandbox when every player is on keyboard/mouse. Empty = Resources/UI/Control Scheme KBM (Tools/Astral Planes/Build KBM Control Scheme Prefab).")]
    [SerializeField] private GameObject primaryPrefabKbm;

    public const string KbmPrefabResourcePath = "UI/Control Scheme KBM";

    /// <summary>The gamepad control diagram (Control Scheme.prefab). Options → Controls shows it.</summary>
    public GameObject PrimaryPrefab => primaryPrefab;

    /// <summary>The keyboard & mouse control diagram.</summary>
    public GameObject PrimaryPrefabKbm =>
        primaryPrefabKbm ? primaryPrefabKbm : (primaryPrefabKbm = Resources.Load<GameObject>(KbmPrefabResourcePath));

    private bool _primaryIsKbm;

    [Tooltip("Name of a scene object used as the parent for the primary tutorial UI (place one in each scene).")]
    [SerializeField] private string primaryAnchorName = "PrimaryTutorialAnchor";

    [Header("Primary behavior")]
    [SerializeField, Min(0.1f)] private float pressAnyStepSeconds = 1.0f;
    [SerializeField] private bool pressAnyLoop = true;

    [SerializeField] private Vector3 primaryFullScale    = Vector3.one;
    [SerializeField] private Vector3 primaryCompactScale = new Vector3(0.5f, 0.5f, 1f);

    // The current scene instance of the primary UI (destroyed on scene load, re-instantiated).
    private ControlTutorialHighlight primaryInstance;

    // The persistent desired state (re-applied after each scene load / re-instantiation).
    private PrimaryMode _desiredMode = PrimaryMode.Hidden;
    private bool _primaryTutorialRunning;
    public bool IsPrimaryTutorialRunning => _primaryTutorialRunning;

    // Mini instances per LocalPlayer (these live inside player UI, not global).
    private readonly Dictionary<LocalPlayer, ControlTutorialHighlight> _mini = new();
    private List<LocalPlayer> _tutorialPlayers = new();

    private void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        TickJoinText();
        if (!_primaryTutorialRunning || !primaryInstance || _tutorialPlayers.Count == 0) return;

        Vector2 bestStick  = Vector2.zero;
        float   bestThrust = 0f;
        bool    anyButton  = false;

        foreach (var p in _tutorialPlayers)
        {
            if (!p) continue;
            Vector2 s = p.GetMoveInput();
            if (s.magnitude > bestStick.magnitude) bestStick = s;
            bestThrust = Mathf.Max(bestThrust, p.GetThrustInput());
            anyButton |= p.GetChooseInput();
        }

        primaryInstance.SetLiveInput(bestStick, bestThrust, anyButton);
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        // New scene => the old primary instance is gone (scene unload). Rebuild it from prefab + anchor.
        RebuildPrimaryInstanceForScene();

        // Decide desired mode by scene name (edit freely)
        switch (s.name)
        {
            case "Main":
                // The title menu (MainMenu) replaces the press-any prompt, and its OPTIONS row
                // replaces the Select-for-settings hint.
                _primaryTutorialRunning = false;
                _desiredMode = PrimaryMode.Hidden;
                HideFreshGameMainClutter();
                break;

            case "TrackSelection":
                _primaryTutorialRunning = false;
                _desiredMode = PrimaryMode.JoinSouth;
                break;

            case "GeneratedTrack":
                _primaryTutorialRunning = false;
                _desiredMode = PrimaryMode.Hidden;
                break;

            case "TrackFinished":
                _primaryTutorialRunning = false;
                _desiredMode = PrimaryMode.PressAnyAuto;
                break;

            default:
                _primaryTutorialRunning = false;
                _desiredMode = PrimaryMode.Hidden;
                break;
        }

        ApplyDesiredPrimaryMode();
    }

    // ======================================================================
    // Primary lifecycle
    // ======================================================================
    private void RebuildPrimaryInstanceForScene(bool kbm = false)
    {
        var prefab = kbm && PrimaryPrefabKbm ? PrimaryPrefabKbm : primaryPrefab;
        _primaryIsKbm = prefab != primaryPrefab;

        // Destroy any prior instance (should already be destroyed by scene unload, but be safe)
        if (primaryInstance != null)
        {
            try { Destroy(primaryInstance.gameObject); } catch { }
            primaryInstance = null;
        }
        _abortHoldPrompt = null;
        _joinText = null; // lived under the previous scene's anchor

        if (!prefab)
        {
            Debug.LogWarning("[CTD] No primaryPrefab assigned.");
            return;
        }

        var anchor = FindAnchorInScene(primaryAnchorName);
        if (!anchor)
        {
            Debug.LogWarning($"[CTD] No anchor '{primaryAnchorName}' found in scene '{SceneManager.GetActiveScene().name}'. Primary UI will not spawn.");
            return;
        }

        var go = Instantiate(prefab, anchor);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
//        go.transform.localScale = Vector3.one;

        primaryInstance = go.GetComponentInChildren<ControlTutorialHighlight>(true);
        if (!primaryInstance)
        {
            Debug.LogWarning("[CTD] primaryPrefab does not contain ControlTutorialHighlight (in self or children).");
            return;
        }

        // Ensure callback wired once per instance
        primaryInstance.OnTutorialFinished -= HandlePrimaryTutorialFinished;
        primaryInstance.OnTutorialFinished += HandlePrimaryTutorialFinished;

        // Optional: authored in the Editor as a child of this same (Primary) sub-hierarchy.
        _abortHoldPrompt = go.GetComponentInChildren<AbortHoldPrompt>(true);
    }

    // Hides the old settings affordances on Main (the title menu has an OPTIONS row).
    private static void HideFreshGameMainClutter()
    {
        foreach (var name in new[] { "Settings Glyph Hint", "Settings Panel Root" })
        {
            var trs = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < trs.Length; i++)
            {
                var t = trs[i];
                if (t && t.gameObject.scene.IsValid() && t.name == name)
                    t.gameObject.SetActive(false);
            }
        }
    }

    private Transform FindAnchorInScene(string anchorName)
    {
        if (string.IsNullOrEmpty(anchorName)) return null;

        // include inactive; only scene objects (not assets)
        var trs = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < trs.Length; i++)
        {
            var t = trs[i];
            if (!t) continue;
            if (!t.gameObject.scene.IsValid()) continue;
            if (t.name == anchorName) return t;
        }
        return null;
    }

    private void ApplyDesiredPrimaryMode()
    {
        // The join screen shows a plain text prompt, never a controller diagram: anyone can join
        // with any key or button, and the diagram would only suggest one device.
        SetJoinTextVisible(_desiredMode == PrimaryMode.JoinSouth);
        if (!primaryInstance) return;

        // Never assume active; enforce it here.
        primaryInstance.gameObject.SetActive(true);

        primaryInstance.transform.localScale =
            (_desiredMode == PrimaryMode.Sandbox ||
             _desiredMode == PrimaryMode.JoinSouth)
                ? primaryFullScale
                : primaryCompactScale;

        switch (_desiredMode)
        {
            case PrimaryMode.Hidden:
                primaryInstance.HideAndClear(immediate: true);
                break;

            case PrimaryMode.PressAnyAuto:
                primaryInstance.SetVisible(true);
                primaryInstance.BeginPressAnyButtonGuideAuto(
                    immediateFirst: true,
                    text: "",
                    stepSeconds: pressAnyStepSeconds,
                    loop: pressAnyLoop
                );
                break;

            case PrimaryMode.JoinSouth:
                primaryInstance.HideAndClear(immediate: true); // text-only prompt (SetJoinTextVisible)
                break;

            case PrimaryMode.Sandbox:
                // ControlSandboxDirector owns the panel from here (BeginSandboxPanel).
                primaryInstance.SetVisible(true);
                break;
        }
    }

    // ======================================================================
    // External API: send messages to primary / minis
    // ======================================================================
    public ControlTutorialHighlight GetPrimary() => primaryInstance;

    public ControlTutorialHighlight GetMini(LocalPlayer lp)
    {
        if (!lp) return null;
        _mini.TryGetValue(lp, out var m);
        return m;
    }

    public void SendToPrimary(Action<ControlTutorialHighlight> fn)
    {
        if (primaryInstance && fn != null) fn(primaryInstance);
    }

    public void SendToMini(LocalPlayer lp, Action<ControlTutorialHighlight> fn)
    {
        var m = GetMini(lp);
        if (m && fn != null) fn(m);
    }

    public void SendToAllMinis(Action<ControlTutorialHighlight> fn)
    {
        if (fn == null) return;
        foreach (var kv in _mini)
        {
            if (kv.Value) fn(kv.Value);
        }
    }

    // ======================================================================
    // Minis
    // ======================================================================
    /// Registers a mini highlight that already exists (typically instantiated by LocalPlayer),
    /// with optional re-parenting + local pose so it lines up in PlayerSelectShip UI.
    public void RegisterMini(
        LocalPlayer lp,
        ControlTutorialHighlight mini,
        Transform parentOverride = null,
        Vector3? localPos = null,
        Vector3? localScale = null,
        Quaternion? localRot = null)
    {
        if (!lp || !mini) return;

        _mini[lp] = mini;
        mini.SetControllerContext(lp.PrimaryGamepad()); // per-player Nintendo A/B swap

        // If caller provided a parent override, re-parent now (for precise UI alignment).
        if (parentOverride)
        {
            mini.transform.SetParent(parentOverride, worldPositionStays: false);
            mini.transform.localPosition = localPos ?? Vector3.zero;
            mini.transform.localRotation = localRot ?? Quaternion.identity;
            mini.transform.localScale    = localScale ?? Vector3.one;
        }

        // TrackSelection behavior: once any player joins, hide primary (global).
        if (primaryInstance) primaryInstance.HideAndClear(immediate: true);

        mini.gameObject.SetActive(true);
        mini.ShowWaitingFor(ControlTutorialHighlight.ButtonId.Arrows, immediate: true, overrideText: "choose");
    }

    public void Mini_SetConfirmStage(LocalPlayer lp)
    {
        var mini = GetMini(lp);
        if (!mini) return;

        mini.ShowWaitingFor(ControlTutorialHighlight.ButtonId.South, immediate: true, overrideText: "confirm");
    }

    public void Mini_Clear(LocalPlayer lp)
    {
        var mini = GetMini(lp);
        if (!mini) return;
        mini.Clear(immediate: true, hideText: true);
    }

    /// Removes a player's mini highlight (e.g. they backed out of ship select) and destroys it.
    public void UnregisterMini(LocalPlayer lp)
    {
        if (!lp) return;
        if (_mini.TryGetValue(lp, out var mini))
        {
            _mini.Remove(lp);
            if (mini) Destroy(mini.gameObject);
        }
        _tutorialPlayers.Remove(lp);
    }

    // ======================================================================
    // Primary tutorial gating
    // ======================================================================
    /// <summary>
    /// GeneratedTrack control sandbox: hands the primary panel to ControlSandboxDirector, which
    /// fades each command in and out, centred. Live stick/trigger input from <paramref name="players"/> keeps
    /// flowing into it every frame (Update). Returns null if the scene has no panel.
    /// </summary>
    public ControlTutorialHighlight BeginSandboxPanel(IEnumerable<LocalPlayer> players)
    {
        _tutorialPlayers = new List<LocalPlayer>();
        if (players != null)
            foreach (var lp in players)
                if (lp) _tutorialPlayers.Add(lp);

        // Keyboard/mouse-only sandbox: swap in the keyboard & mouse diagram (the next scene load
        // rebuilds the gamepad one). Mixed groups keep the gamepad art.
        bool kbm = _tutorialPlayers.Count > 0 && _tutorialPlayers.All(p => p.IsKbmPlayer);
        if (kbm != _primaryIsKbm || !primaryInstance) RebuildPrimaryInstanceForScene(kbm);
        if (primaryInstance && kbm)
        {
            // The diagram follows whichever half (keys / mouse) the player is steering with.
            var kbmPlayer = _tutorialPlayers[0];
            primaryInstance.SetKbmSchemeProvider(() => kbmPlayer ? kbmPlayer.ActiveKbmScheme : KbmScheme.Keyboard);
        }

        _desiredMode = PrimaryMode.Sandbox;
        _primaryTutorialRunning = true;
        ApplyDesiredPrimaryMode();
        if (!primaryInstance) return null;

        primaryInstance.BeginSandbox();
        return primaryInstance;
    }

    /// <summary>Ends the control sandbox. <paramref name="completed"/> = played through (not skipped/aborted).</summary>
    public void EndSandboxPanel(bool completed)
    {
        bool wasRunning = _desiredMode == PrimaryMode.Sandbox;
        _primaryTutorialRunning = false;
        _desiredMode = PrimaryMode.Hidden;
        _tutorialPlayers.Clear();
        if (primaryInstance) primaryInstance.EndSandbox(immediate: false);
        if (wasRunning && completed) OnTutorialCompleted?.Invoke();
    }

    public void HidePrimary()
    {
        _desiredMode = PrimaryMode.Hidden;
        _primaryTutorialRunning = false;
        ApplyDesiredPrimaryMode();
    }

    /// Re-shows the "Press South to Join" prompt without a scene reload — used when the last
    /// joined player backs out of ship select mid-scene (TrackSelection's own OnSceneLoaded
    /// handler covers the normal case of a fresh scene load).
    public void ShowJoinPrompt()
    {
        _desiredMode = PrimaryMode.JoinSouth;
        ApplyDesiredPrimaryMode();
    }

    /// <summary>Someone joined: the "Press any button to join" text goes away.</summary>
    public void HideJoinPrompt()
    {
        if (_desiredMode == PrimaryMode.JoinSouth) _desiredMode = PrimaryMode.Hidden;
        SetJoinTextVisible(false);
    }

    // ---- Text-only join prompt (TrackSelection) ----
    private const string JoinPromptText = "Press any button to join";
    private TMPro.TextMeshProUGUI _joinText;
    private bool _joinTextVisible;

    private void SetJoinTextVisible(bool visible)
    {
        _joinTextVisible = visible;
        if (visible && !_joinText)
        {
            var anchor = FindAnchorInScene(primaryAnchorName);
            if (!anchor) return;
            _joinText = MenuKit.Text(anchor, "Join Prompt", MenuKit.BodyFont, 56f,
                TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 120f));
            _joinText.text = JoinPromptText;
        }
        if (_joinText) _joinText.gameObject.SetActive(visible);
    }

    // Gentle breathing so the prompt reads as alive without any extra UI.
    private void TickJoinText()
    {
        if (!_joinTextVisible || !_joinText) return;
        var c = _joinText.color;
        c.a = 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f));
        _joinText.color = c;
    }

    /// Aborts an in-progress tutorial (player held East to back out). Unlike
    /// HandlePrimaryTutorialFinished, this does NOT proceed into gameplay — the caller
    /// (GameFlowManager.AbortTutorialSession) is responsible for tearing down players and
    /// returning to the join screen.
    public void AbortPrimaryTutorial()
    {
        _primaryTutorialRunning = false;

        foreach (var lp in new List<LocalPlayer>(_mini.Keys))
            UnregisterMini(lp);
        _tutorialPlayers.Clear();

        if (Hangar.Instance != null) Hangar.Instance.SetSelectionVisible(true);
        if (primaryInstance) primaryInstance.HideAndClear(immediate: true);
    }

    /// <summary>Fired once the primary tutorial reaches its actual completed state (not on abort/skip).</summary>
    public event Action OnTutorialCompleted;

    private void HandlePrimaryTutorialFinished()
    {
        // The control lesson now runs as the GeneratedTrack sandbox (EndSandboxPanel), which
        // never raises OnTutorialFinished; this only tidies up if some other mode ends a sequence.
        _primaryTutorialRunning = false;
        if (primaryInstance) primaryInstance.HideAndClear(immediate: true);
    }
}