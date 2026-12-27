using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ModalMenuOption
{
    public string label;
    public Action onChosen;
    /// <summary>Optional; while this option is highlighted it replaces the spec's description.</summary>
    public string description;
    public ModalMenuOption(string label, Action onChosen = null, string description = null)
    {
        this.label = label;
        this.onChosen = onChosen;
        this.description = description;
    }
}

public sealed class ModalMenuSpec
{
    public string title;
    /// <summary>Optional; hidden when null/empty.</summary>
    public string description;
    public List<ModalMenuOption> options = new List<ModalMenuOption>();
    public int defaultIndex;
    /// <summary>East / Escape close the modal (and invoke <see cref="onCancel"/>).</summary>
    public bool cancelable = true;
    public Action onCancel;
    /// <summary>Gamepad allowed to drive the modal. Null = any connected gamepad.</summary>
    public Gamepad pad;
    /// <summary>Polled every frame while open; returning false closes the modal (no onCancel).</summary>
    public Func<bool> keepOpen;
    /// <summary>Fired once whenever this spec stops being shown — chosen, cancelled, replaced or
    /// closed externally. Runs before any onChosen/onCancel.</summary>
    public Action onClosed;
    /// <summary>Seconds after opening during which presses are ignored, for prompts that interrupt play.</summary>
    public float inputDelaySeconds;
}

/// <summary>
/// Generic overlay modal: title, optional description (per highlighted option, or one for the
/// whole modal), vertical list of options, on its own
/// Screen Space Overlay canvas with a near-opaque black background. Call <see cref="Show"/> from
/// anywhere; the prefab (Resources/UI/ModalMenu.prefab, edited by hand — its builder is gone) is
/// loaded and kept alive across scenes on demand. MainMenu and OptionsScreen reuse its fonts and
/// ButtonTemplate (see <see cref="Prefab"/>).
///
/// Input is raw-polled through <see cref="MenuNav"/> (the same rules as MainMenu/OptionsScreen) —
/// the EventSystem's UI actions asset is unreliable in these scenes, and polling keeps one input
/// path for every scene. Up/Down/Tab and Left/Right all move the highlight.
/// Any open modal locks gameplay: input handlers check <see cref="ShouldSuppressInput"/>.
/// </summary>
public class ModalMenu : MonoBehaviour
{
    const string ResourcePath = "UI/ModalMenu";

    /// <summary>True while this modal or another full-screen menu (OptionsScreen, via
    /// <see cref="NotifyExternalOpen"/>) owns input.</summary>
    public static bool IsOpen => _shown || _externalOpen > 0;

    static bool _shown;
    static int _externalOpen;
    static int _openedFrame = -1;
    static int _closedFrame = -1;
    /// <summary>True while open, and on the frames it opened or closed (so that press can't leak into gameplay).</summary>
    public static bool ShouldSuppressInput =>
        IsOpen || Time.frameCount == _closedFrame || Time.frameCount == _openedFrame;

    static ModalMenu _instance;
    static bool _loadFailed;

    [SerializeField] CanvasGroup group;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text description;
    [SerializeField] RectTransform buttonList;
    [SerializeField] ModalMenuButton buttonTemplate;
    [SerializeField] float fadeSeconds = 0.15f;

    readonly List<ModalMenuButton> _rows = new List<ModalMenuButton>();
    ModalMenuSpec _spec;
    int _selected;
    float _acceptInputAt;
    readonly MenuNav _nav = new MenuNav();
    Coroutine _fade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { _shown = false; _externalOpen = 0; _openedFrame = _closedFrame = -1; }

    /// <summary>Another full-screen menu opened (true) or closed (false). Counts toward
    /// <see cref="IsOpen"/>/<see cref="ShouldSuppressInput"/>, so every gameplay guard that checks
    /// the modal also respects it.</summary>
    internal static void NotifyExternalOpen(bool open)
    {
        if (open) { _externalOpen++; _openedFrame = Time.frameCount; }
        else if (_externalOpen > 0) { _externalOpen--; _closedFrame = Time.frameCount; }
    }

    static ModalMenu _prefab;
    /// <summary>The prefab asset (not an instance), for menus that borrow its fonts and row template.</summary>
    internal static ModalMenu Prefab => _prefab != null ? _prefab : (_prefab = Resources.Load<ModalMenu>(ResourcePath));
    internal TMP_Text TitleText => title;
    internal TMP_Text DescriptionText => description;
    internal ModalMenuButton ButtonTemplate => buttonTemplate;

    /// <summary>The spec currently shown, or null. Lets callers toggle their own modal.</summary>
    public static ModalMenuSpec Current => _shown && _instance != null ? _instance._spec : null;

    /// <summary>Shows <paramref name="spec"/>, replacing whatever modal is open. Returns false if the prefab is missing.</summary>
    public static bool Show(ModalMenuSpec spec)
    {
        if (spec == null || spec.options == null || spec.options.Count == 0)
        {
            Debug.LogWarning("[ModalMenu] Show called without options.");
            return false;
        }
        var inst = GetInstance();
        if (inst == null) return false;
        inst.ShowInternal(spec);
        return true;
    }

    /// <summary>Closes the open modal without invoking any callback.</summary>
    public static void Close()
    {
        if (_shown && _instance != null) _instance.CloseInternal();
    }

    static ModalMenu GetInstance()
    {
        if (_instance != null) return _instance;
        if (_loadFailed) return null;

        var prefab = Prefab;
        if (prefab == null)
        {
            Debug.LogWarning("[ModalMenu] Resources/" + ResourcePath + " not found.");
            _loadFailed = true;
            return null;
        }
        _instance = Instantiate(prefab);
        _instance.name = "ModalMenu";
        DontDestroyOnLoad(_instance.gameObject);
        if (_instance.buttonTemplate != null) _instance.buttonTemplate.gameObject.SetActive(false);
        return _instance;
    }

    void ShowInternal(ModalMenuSpec spec)
    {
        if (_shown && _spec != null && _spec != spec) EndSpec(); // replaced: the old spec is done
        _spec = spec;
        _selected = Mathf.Clamp(spec.defaultIndex, 0, spec.options.Count - 1);
        _nav.pad = spec.pad;
        _nav.RequireRelease(); // ignore a stick/direction already held at open
        _shown = true;
        _openedFrame = Time.frameCount;
        _acceptInputAt = Time.unscaledTime + spec.inputDelaySeconds;

        if (title != null) title.text = spec.title ?? string.Empty;
        BuildRows(spec.options);
        RefreshHighlight();

        if (!gameObject.activeSelf)
        {
            if (group != null) group.alpha = 0f;
            gameObject.SetActive(true);
        }
        if (group != null) group.blocksRaycasts = true;
        StartFade(1f);
    }

    void CloseInternal()
    {
        EndSpec();
        _shown = false;
        _closedFrame = Time.frameCount;
        _spec = null;
        if (group != null) group.blocksRaycasts = false;
        StartFade(0f);
    }

    /// <summary>Fires the current spec's onClosed exactly once.</summary>
    void EndSpec()
    {
        var s = _spec;
        if (s == null || s.onClosed == null) return;
        var cb = s.onClosed;
        s.onClosed = null; // a spec reshown later re-arms it via its builder
        cb();
    }

    void BuildRows(List<ModalMenuOption> options)
    {
        if (buttonTemplate == null || buttonList == null) return;
        while (_rows.Count < options.Count)
        {
            var row = Instantiate(buttonTemplate, buttonList);
            row.name = "Option" + _rows.Count;
            _rows.Add(row);
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            bool used = i < options.Count;
            _rows[i].gameObject.SetActive(used);
            if (used) _rows[i].SetLabel(options[i].label);
        }
    }

    void RefreshHighlight()
    {
        if (_spec == null) return;
        for (int i = 0; i < _spec.options.Count && i < _rows.Count; i++)
            _rows[i].SetSelected(i == _selected);
        RefreshDescription();
    }

    /// <summary>The highlighted option's own description if it has one, else the spec's.</summary>
    void RefreshDescription()
    {
        if (description == null || _spec == null) return;
        string text = _selected >= 0 && _selected < _spec.options.Count ? _spec.options[_selected].description : null;
        if (string.IsNullOrEmpty(text)) text = _spec.description;
        bool hasDesc = !string.IsNullOrEmpty(text);
        description.gameObject.SetActive(hasDesc);
        if (hasDesc) description.text = text;
    }

    void OnDisable()
    {
        // Deactivated externally: never leave gameplay locked.
        if (_shown) { EndSpec(); _shown = false; _closedFrame = Time.frameCount; _spec = null; }
        _fade = null;
    }

    void OnDestroy()
    {
        if (_instance == this) { _instance = null; _shown = false; }
    }

    void Update()
    {
        if (!_shown || _spec == null) return;

        if (_spec.keepOpen != null && !_spec.keepOpen()) { CloseInternal(); return; }

        // The press that opened us must not also act on us.
        if (Time.frameCount == _openedFrame || Time.unscaledTime < _acceptInputAt) return;

        // The pad this menu belongs to disconnected: let any pad drive it.
        if (_nav.pad != null && !_nav.pad.added) _nav.pad = null;

        var f = _nav.Poll();
        // Vertical wins; a fresh Left/Right press (not a repeat tick) also moves (Yes/No prompts).
        int step = f.vertical != 0 ? f.vertical : (f.hRepeat ? 0 : f.horizontal);

        int count = _spec.options.Count;
        if (step != 0)
        {
            _selected = (_selected + step + count) % count;
            RefreshHighlight();
        }

        if (f.confirm)
        {
            var chosen = _spec.options[_selected];
            CloseInternal(); // close first so the callback may open another modal
            chosen.onChosen?.Invoke();
        }
        else if (f.back && _spec.cancelable)
        {
            var onCancel = _spec.onCancel;
            CloseInternal();
            onCancel?.Invoke();
        }
    }

    void StartFade(float target)
    {
        if (_fade != null) StopCoroutine(_fade);
        if (!isActiveAndEnabled || group == null)
        {
            if (group != null) group.alpha = target;
            if (target <= 0f && !_shown) gameObject.SetActive(false);
            return;
        }
        _fade = StartCoroutine(FadeTo(target));
    }

    IEnumerator FadeTo(float target)
    {
        yield return Tween.Alpha(group, target, fadeSeconds);
        _fade = null;
        if (target <= 0f && !_shown) gameObject.SetActive(false);
    }
}
