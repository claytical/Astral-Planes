using UnityEngine;
using UnityEngine.Serialization;

public partial class ControlTutorialHighlight
{
    [Header("Input Follow (Drift / Charge)")]
    [Tooltip("During Drift and Charge the diagram's parts move with the live input; the frame itself stays put.")]
    [FormerlySerializedAs("tiltWithInput")]
    [SerializeField] private bool followInput = true;
    [Tooltip("How far (canvas units) the stick image travels at full deflection.")]
    [SerializeField, Min(0f)] private float stickTravel = 14f;
    [Tooltip("How far (canvas units) the trigger image presses down at full squeeze.")]
    [SerializeField, Min(0f)] private float triggerTravel = 6f;
    [Tooltip("KBM, Keyboard scheme: the keyboard group slides this far toward the WASD direction.")]
    [SerializeField, Min(0f)] private float keyboardNudge = 10f;
    [Tooltip("KBM: the keyboard group (parent of W/A/S/D). Nudged with WASD during Drift / Charge.")]
    [SerializeField] private RectTransform keyboardMotionTarget;
    [SerializeField] private float pivotLerpSpeed    = 8f;

    [Header("Root Fade + Alpha Pulse")]
    [SerializeField] private float rootFadeInSeconds    = 0.35f;
    [SerializeField] private float rootAlphaPulseAmount = 0.07f;
    [SerializeField] private float rootAlphaPulseSpeed  = 1.5f;

    [Header("Return-to-origin")]
    [SerializeField] private float flyPositionSpeed = 6f;

    // Smoothed live input the parts follow (zero outside Drift / Charge).
    private Vector2 _followStick;
    private float   _followThrust;
    private Vector2 _stickBasePos, _boostBasePos, _keyboardBasePos;

    private void CacheFollowBases()
    {
        if (stickImage) _stickBasePos = stickImage.rectTransform.anchoredPosition;
        if (boostImage) _boostBasePos = boostImage.rectTransform.anchoredPosition;
        if (keyboardMotionTarget) _keyboardBasePos = keyboardMotionTarget.anchoredPosition;
    }

    private void UpdatePivotFeedback()
    {
        var instr = CurrentInstruction;
        bool following = followInput && (instr == Instruction.Drift || instr == Instruction.Boost);

        Vector2 targetStick  = following ? Vector2.ClampMagnitude(_liveStick, 1f) : Vector2.zero;
        float   targetThrust = following && instr == Instruction.Boost ? Mathf.Clamp01(_liveThrust) : 0f;

        float k = 1f - Mathf.Exp(-pivotLerpSpeed * Time.unscaledDeltaTime);
        _followStick  = Vector2.Lerp(_followStick, targetStick, k);
        _followThrust = Mathf.Lerp(_followThrust, targetThrust, k);

        ApplyFollowOffsets();

        // The frame stays put: no rotation, base scale held (as before the follow rework).
        var pivot = controlSchemePivot ? controlSchemePivot : transform;
        pivot.localRotation = Quaternion.identity;
        // With no separate pivot assigned (the Control Scheme prefab), the pivot is the panel
        // itself, and in the sandbox its scale is pinned by the sandbox pose (Dock.cs).
        if (!(_sandboxMode && pivot == transform))
            pivot.localScale = _pivotBaseScale;
    }

    private void ApplyFollowOffsets()
    {
        if (stickImage) stickImage.rectTransform.anchoredPosition = _stickBasePos + _followStick * stickTravel;
        if (boostImage) boostImage.rectTransform.anchoredPosition = _boostBasePos + new Vector2(0f, -_followThrust * triggerTravel);
        if (keyboardMotionTarget)
        {
            Vector2 nudge = CurrentKbmScheme == KbmScheme.Keyboard ? _followStick * keyboardNudge : Vector2.zero;
            keyboardMotionTarget.anchoredPosition = _keyboardBasePos + nudge;
        }
    }

    private void ResetFollow()
    {
        _followStick  = Vector2.zero;
        _followThrust = 0f;
        ApplyFollowOffsets();
    }

    private void FadeRootIn()  => _rootAlphaTarget = 1f;
    private void FadeRootOut() => _rootAlphaTarget = 0f;

    private void UpdateRootAlpha()
    {
        if (!_rootCanvasGroup) return;
        float dt = Time.unscaledDeltaTime;
        // Sandbox: steady, deliberate fades both ways (the exponential ramp below reads as a pop).
        float sandboxFade = !_sandboxMode ? 0f
            : (_rootAlphaTarget > _rootAlpha ? _sandboxFadeInSeconds
            : _rootAlphaTarget < _rootAlpha ? _sandboxFadeOutSeconds : 0f);
        if (sandboxFade > 0f)
        {
            _rootAlpha = Mathf.MoveTowards(_rootAlpha, _rootAlphaTarget, dt / sandboxFade);
            float p = Mathf.Sin(_t * rootAlphaPulseSpeed * Mathf.PI * 2f) * rootAlphaPulseAmount;
            _rootCanvasGroup.alpha = Mathf.Clamp01(Mathf.SmoothStep(0f, 1f, _rootAlpha) * (1f + p));
            return;
        }
        float fadeSeconds = (_rootAlphaTarget >= _rootAlpha)
            ? Mathf.Max(0.0001f, rootFadeInSeconds)
            : Mathf.Max(0.0001f, rootFadeOutSeconds);
        float k = 1f - Mathf.Exp(-(1f / fadeSeconds) * dt);
        _rootAlpha = Mathf.Lerp(_rootAlpha, _rootAlphaTarget, k);
        float pulse = Mathf.Sin(_t * rootAlphaPulseSpeed * Mathf.PI * 2f) * rootAlphaPulseAmount;
        _rootCanvasGroup.alpha = Mathf.Clamp01(_rootAlpha + _rootAlpha * pulse);
    }

    private void UpdatePositionAnimation()
    {
        if (!_rootRectTransform) return;
        if (UpdateSandboxPose()) return; // control sandbox: pinned centred pose (Dock.cs)
        // Outside the sandbox the panel rests at its origin (the old stick-follow Drift step is gone).
        float k = 1f - Mathf.Exp(-flyPositionSpeed * Time.unscaledDeltaTime);
        _rootRectTransform.anchoredPosition = Vector2.Lerp(_rootRectTransform.anchoredPosition, _originPosition, k);
    }
}
