using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Generic callout bindings: any number of on-screen parts per semantic ButtonId. The gamepad prefab
// uses the named image fields (ButtonVisuals.cs) plus a binding for Select. The keyboard & mouse
// diagram (Resources/UI/Control Scheme KBM, hand-edited prefab; its one-shot builder is gone) is
// wired only through bindings: one entry per key or mouse button. SchemeFilter mirrors KbmScheme
// plus Any; it stays separate because it is serialized in that prefab.
public partial class ControlTutorialHighlight
{
    public enum SchemeFilter { Any, Keyboard, Mouse }

    [Serializable]
    public class ButtonBinding
    {
        public ButtonId button;
        [Tooltip("Keyboard / Mouse: only lights up under that KBM scheme (drawn faint otherwise). Any: always.")]
        public SchemeFilter scheme;
        [Tooltip("Each target pulses, and every Graphic under it (keycap + label) is tinted.")]
        public RectTransform[] targets;
    }

    [Header("Generic Bindings (keyboard & mouse diagram, extra callouts)")]
    [SerializeField] private List<ButtonBinding> bindings = new List<ButtonBinding>();
    [Tooltip("Alpha multiplier for parts that belong to the other KBM scheme (e.g. W/A/S/D in Mouse mode).")]
    [SerializeField, Range(0f, 1f)] private float inactiveSchemeAlpha = 0.3f;

    [Header("Drift Motion (mouse)")]
    [Tooltip("Moved in a figure 8 while Drift is lit on the Mouse scheme (KBM: the Mouse group). Its Drift parts don't pulse.")]
    [SerializeField] private RectTransform driftMotionTarget;
    [SerializeField, Min(0f)] private float driftMotionAmplitude = 18f;
    [SerializeField, Min(0.2f)] private float driftMotionPeriod = 2.2f;

    [Header("Reference Cycle (Options → Controls)")]
    [SerializeField] private string backText = "Back";
    [SerializeField] private string optionsText = "Options";
    [Tooltip("Second line under the action name in the reference cycle (prefab's Description text).")]
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private string driftDescription   = "Drift through the field";
    [SerializeField] private string boostDescription   = "Charge through the dust";
    [SerializeField] private string releaseDescription = "Place notes in the loop";
    [SerializeField] private string backDescription    = "Go back";
    [SerializeField] private string optionsDescription = "Change game settings";
    [Tooltip("Skip the Options step. KBM: Esc is both Back and Options, so the Back step's description covers both.")]
    [SerializeField] private bool referenceSkipOptions;
    [SerializeField, Min(0.2f)] private float referenceStepSeconds = 1.4f;

    private static readonly int ButtonCount = Enum.GetValues(typeof(ButtonId)).Length;
    private static readonly ButtonId[] ReferenceButtons =
        { ButtonId.Stick, ButtonId.Boost, ButtonId.South, ButtonId.East, ButtonId.Select };

    private sealed class BindingTarget
    {
        public RectTransform rt;
        public Vector3 baseScale;
        public Graphic[] graphics;
        public Color[] baseColors;
        public readonly List<ButtonBinding> owners = new List<ButtonBinding>();
    }

    private readonly List<BindingTarget> _bindTargets = new List<BindingTarget>();
    private float[] _bindTarget = new float[ButtonCount];
    private float[] _bindW = new float[ButtonCount];
    private KbmScheme _kbmScheme;
    private bool _referenceActive;
    private Coroutine _referenceCo;

    private Func<KbmScheme> _kbmSchemeProvider;
    private Vector2 _driftBasePos;
    private float _driftPhase;

    /// <summary>Which half of keyboard &amp; mouse the diagram describes (fixed). Defaults to Keyboard.</summary>
    public void SetKbmScheme(KbmScheme scheme) { _kbmScheme = scheme; _kbmSchemeProvider = null; }

    /// <summary>Live: the diagram follows a player's current steering device (sandbox).</summary>
    public void SetKbmSchemeProvider(Func<KbmScheme> provider) => _kbmSchemeProvider = provider;

    private KbmScheme CurrentKbmScheme => _kbmSchemeProvider != null ? _kbmSchemeProvider() : _kbmScheme;

    private bool BindingActive(ButtonBinding b) =>
        b.scheme == SchemeFilter.Any ||
        (b.scheme == SchemeFilter.Keyboard ? CurrentKbmScheme == KbmScheme.Keyboard : CurrentKbmScheme == KbmScheme.Mouse);

    private void CacheBindings()
    {
        _bindTargets.Clear();
        if (driftMotionTarget) _driftBasePos = driftMotionTarget.anchoredPosition;
        if (bindings == null) return;

        // One entry per target, so a part shared by several bindings isn't driven twice.
        var byRect = new Dictionary<RectTransform, BindingTarget>();
        foreach (var b in bindings)
        {
            if (b?.targets == null) continue;
            foreach (var rt in b.targets)
            {
                if (!rt) continue;
                if (!byRect.TryGetValue(rt, out var t))
                {
                    var g = rt.GetComponentsInChildren<Graphic>(true);
                    var c = new Color[g.Length];
                    for (int i = 0; i < g.Length; i++) c[i] = g[i].color;
                    t = new BindingTarget { rt = rt, baseScale = rt.localScale, graphics = g, baseColors = c };
                    byRect[rt] = t;
                    _bindTargets.Add(t);
                }
                t.owners.Add(b);
            }
        }
    }

    private void SetBindingTarget(ButtonId button, bool immediate)
    {
        int i = (int)button;
        if (i <= 0 || i >= ButtonCount) return;
        _bindTarget[i] = 1f;
        if (immediate) _bindW[i] = 1f;
    }

    private void TickBindings(float lerp)
    {
        for (int i = 0; i < ButtonCount; i++) _bindW[i] = Mathf.Lerp(_bindW[i], _bindTarget[i], lerp);
        float k = 1f - Mathf.Exp(-scaleReturnSpeed * Time.unscaledDeltaTime);

        foreach (var t in _bindTargets)
        {
            if (!t.rt) continue;
            float w = 0f, pulseW = 0f;
            bool active = false;
            bool inDrift = driftMotionTarget && t.rt.IsChildOf(driftMotionTarget);
            foreach (var b in t.owners)
            {
                if (!BindingActive(b)) continue;
                active = true;
                float bw = _bindW[(int)b.button];
                w = Mathf.Max(w, bw);
                if (!(inDrift && b.button == ButtonId.Stick)) pulseW = Mathf.Max(pulseW, bw);
            }
            ApplyTargetTint(t, active ? w : 0f, active ? 1f : inactiveSchemeAlpha);

            // Keys inside the nudged keyboard group stop throbbing while WASD moves the group.
            if (keyboardMotionTarget && t.rt.IsChildOf(keyboardMotionTarget) && CurrentKbmScheme == KbmScheme.Keyboard)
                pulseW *= 1f - Mathf.Clamp01(_followStick.magnitude);

            float p = pulseW > 0.001f ? Mathf.Sin(_t * pulseSpeed) * pulseAmount * pulseW : 0f;
            t.rt.localScale = Vector3.Lerp(t.rt.localScale, t.baseScale * (1f + p), k);
        }
        TickDriftMotion();
    }

    // Figure 8 (x = sin φ, y = ½ sin 2φ), starting from rest at the centre and easing in/out with Drift's weight.
    // While the player steers, the mouse follows the live direction instead; idle → back to the demo.
    private void TickDriftMotion()
    {
        if (!driftMotionTarget) return;
        bool mouse = CurrentKbmScheme == KbmScheme.Mouse;
        float w = mouse ? _bindW[(int)ButtonId.Stick] : 0f;
        Vector2 demo = Vector2.zero;
        if (w <= 0.001f) _driftPhase = 0f;
        else
        {
            _driftPhase += Time.unscaledDeltaTime * (Mathf.PI * 2f / driftMotionPeriod);
            float a = driftMotionAmplitude * w;
            demo = new Vector2(Mathf.Sin(_driftPhase) * a, Mathf.Sin(2f * _driftPhase) * a * 0.5f);
        }
        // Live follow (Drift and Charge): _followStick is already zero outside those steps.
        Vector2 live = mouse ? _followStick : Vector2.zero;
        float follow = Mathf.Clamp01(live.magnitude);
        driftMotionTarget.anchoredPosition = _driftBasePos + Vector2.Lerp(demo, live * driftMotionAmplitude, follow);
    }

    // Multiplies each graphic's authored colour, so dark key labels stay readable on a lit keycap.
    private void ApplyTargetTint(BindingTarget t, float w, float alphaMul)
    {
        Color tint = Color.Lerp(baseTint, highlightTint, w);
        tint.a *= alphaMul;
        for (int i = 0; i < t.graphics.Length; i++)
            if (t.graphics[i]) t.graphics[i].color = t.baseColors[i] * tint;
    }

    private void ClearBindings(bool immediate)
    {
        for (int i = 0; i < ButtonCount; i++)
        {
            _bindTarget[i] = 0f;
            if (immediate) _bindW[i] = 0f;
        }
        if (!immediate) return;
        foreach (var t in _bindTargets)
        {
            if (!t.rt) continue;
            bool active = false;
            foreach (var b in t.owners) active |= BindingActive(b);
            ApplyTargetTint(t, 0f, active ? 1f : inactiveSchemeAlpha);
            t.rt.localScale = t.baseScale;
        }
    }

    // ============================================================
    // Reference cycle: a self-explaining diagram for Options → Controls
    // ============================================================

    /// <summary>Loops Drift → Charge → Place → Back → Options, lighting one control at a time with
    /// its action name in the instruction label.</summary>
    public void BeginReferenceCycle()
    {
        StopAllModes();
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        _referenceActive = true;
        FadeRootIn();
        _referenceCo = StartCoroutine(ReferenceRoutine());
    }

    private void StopReferenceCycle()
    {
        _referenceActive = false;
        if (_referenceCo != null) { StopCoroutine(_referenceCo); _referenceCo = null; }
        if (descriptionText) descriptionText.text = "";
    }

    private IEnumerator ReferenceRoutine()
    {
        int i = 0;
        while (_referenceActive)
        {
            var id = ReferenceButtons[i % ReferenceButtons.Length];
            if (referenceSkipOptions && id == ButtonId.Select) { i++; continue; }
            Clear(immediate: i == 0, hideText: false);
            HighlightButton(id, immediate: i == 0);
            if (instructionText)
            {
                instructionText.text = ReferenceLabel(id);
                if (descriptionText) descriptionText.text = ReferenceDescription(id);
                FadeLabelTo(1f, labelFadeInSeconds);
            }
            i++;
            yield return new WaitForSecondsRealtime(referenceStepSeconds);
        }
        _referenceCo = null;
    }

    private string ReferenceLabel(ButtonId id) => id switch
    {
        ButtonId.Stick => driftText,
        ButtonId.Boost => boostText,
        ButtonId.South => releaseText,
        ButtonId.East => backText,
        ButtonId.Select => optionsText,
        _ => "",
    };

    private string ReferenceDescription(ButtonId id) => id switch
    {
        ButtonId.Stick => driftDescription,
        ButtonId.Boost => boostDescription,
        ButtonId.South => releaseDescription,
        ButtonId.East => backDescription,
        ButtonId.Select => optionsDescription,
        _ => "",
    };
}
