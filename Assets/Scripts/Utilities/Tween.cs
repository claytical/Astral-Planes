using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Minimal coroutine tweens: the "elapsed += dt; Lerp; yield null" loop, written once.
/// Use from a coroutine: <c>yield return Tween.Alpha(group, 1f, 0.3f);</c>
/// </summary>
public static class Tween
{
    /// <summary>
    /// Calls <paramref name="step"/> with 0..1 progress each frame for <paramref name="seconds"/>,
    /// then once with 1. Stops early (without the final step) when <paramref name="alive"/> returns false.
    /// Unscaled by default so pause/slow-mo can't strand a fade.
    /// </summary>
    public static IEnumerator Run(float seconds, Action<float> step, bool unscaled = true, Func<bool> alive = null)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (alive != null && !alive()) yield break;
            t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            step(Mathf.Clamp01(t / seconds));
            yield return null;
        }
        if (alive == null || alive()) step(1f);
    }

    /// <summary>Fades a CanvasGroup from its current alpha to <paramref name="to"/>. Stops if the group is destroyed.</summary>
    public static IEnumerator Alpha(CanvasGroup group, float to, float seconds, bool unscaled = true)
    {
        if (group == null) yield break;
        float from = group.alpha;
        yield return Run(seconds, k => group.alpha = Mathf.Lerp(from, to, k), unscaled, () => group != null);
    }
}
