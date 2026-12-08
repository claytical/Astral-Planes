using System.Collections;
using UnityEngine;

// Trap bubble (docs/audits/TRAPPED_NOTES_AUDIT.md §8.7, change 5). Dust around a sealed trap note draws its
// particles nudged away from the note, so the note sits in a clear bubble inside the mass and
// reads as belonging to its own cell — not to whichever neighbour its glow overlaps (playtest
// 12-07, Adventure Awaits: a 2-wide column where the note looked like it sat in the next cell).
// Visual only: the particle transform moves (local-space simulation, so live particles move with
// it); the collider, grid cell and carving stay where they are. Driven by CosmicDustGenerator
// (TrapBubbles), which sums pushes from every sealed note nearby.
public partial class CosmicDust
{
    private Vector3 _bubbleRestLocalPos;
    private bool _bubbleRestCaptured;
    private Vector3 _bubbleOffsetLocal;
    private Coroutine _bubbleRoutine;

    /// <summary>Eases this cell's particle visuals to <paramref name="offsetWorld"/> from rest.</summary>
    public void SetTrapBubbleOffset(Vector2 offsetWorld, float easeSeconds)
    {
        var ps = visual.particleSystem;
        if (ps == null || ps.gameObject == gameObject) return; // particles on the root: would move the collider
        if (!_bubbleRestCaptured) { _bubbleRestLocalPos = _dustSpriteBaseLocalPos; _bubbleRestCaptured = true; }

        var srt = ps.transform;
        Vector3 target = srt.parent != null ? srt.parent.InverseTransformVector(offsetWorld) : (Vector3)offsetWorld;
        target.z = 0f;
        if ((target - _bubbleOffsetLocal).sqrMagnitude < 1e-8f) return;

        if (_bubbleRoutine != null) { StopCoroutine(_bubbleRoutine); _bubbleRoutine = null; }
        if (easeSeconds <= 0f || !isActiveAndEnabled) { ApplyBubbleOffset(target); return; }
        _bubbleRoutine = StartCoroutine(BubbleRoutine(_bubbleOffsetLocal, target, easeSeconds));
    }

    private IEnumerator BubbleRoutine(Vector3 from, Vector3 to, float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            ApplyBubbleOffset(Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        ApplyBubbleOffset(to);
        _bubbleRoutine = null;
    }

    // The nose-compression squash (VehicleCompression.cs) poses around _dustSpriteBaseLocalPos,
    // so the bubble moves that base; at rest the squash doesn't rewrite it, so write it here.
    private void ApplyBubbleOffset(Vector3 offsetLocal)
    {
        _bubbleOffsetLocal = offsetLocal;
        _dustSpriteBaseLocalPos = _bubbleRestLocalPos + offsetLocal;
        var ps = visual.particleSystem;
        if (ps != null && _noseAtRest) ps.transform.localPosition = _dustSpriteBaseLocalPos;
    }

    // ── Highlight ── the ring around a sealed note shows its role colour at full brightness
    // (CosmicDust.Legibility.cs). Display only: role, bloom, buds and star food are unchanged.
    public bool IsTrapHighlight { get; private set; }
    private Color _trapHighlightFallback;

    public void SetTrapHighlight(bool on, Color fallbackRgb)
    {
        if (on == IsTrapHighlight && (!on || _trapHighlightFallback == fallbackRgb)) return;
        IsTrapHighlight = on;
        _trapHighlightFallback = fallbackRgb;
        // A pad still in its grow-in fade would finish on the gray it started toward: end it here.
        if (_tintFadeInRoutine != null) { StopCoroutine(_tintFadeInRoutine); _tintFadeInRoutine = null; }
        RefreshLegibleRestTint();
    }

    /// <summary>This cell's role colour, undarkened: its role, else its hidden-role hint. False for plain filler.</summary>
    public bool TryGetRoleRgbRaw(out Color rgb)
    {
        if (Role != MusicalRole.None) { rgb = _restRgbRaw; return true; }
        if (_hiddenHintColor.a > 0f) { rgb = _hiddenHintColor; return true; }
        rgb = default;
        return false;
    }

    private Color TrapHighlightRgb(Color raw)
    {
        Color c = TryGetRoleRgbRaw(out var rc) ? rc : _trapHighlightFallback;
        c.a = raw.a;
        return c;
    }

    /// <summary>Visual collapsed to zero scale with no grow-in running (a solid cell drawn invisible).</summary>
    public bool IsVisuallyCollapsed =>
        visual.particleSystem != null && _spriteScaleRoutine == null &&
        visual.particleSystem.transform.localScale.sqrMagnitude < 1e-6f;

    /// <summary>Re-runs the grow-in visuals on a solid cell that ended up invisible.</summary>
    public void RepairCollapsedVisual()
    {
        if (!isActiveAndEnabled || !_visualTimingsInitialized) return;
        RunSpawnVisuals(ResolveGrowDurationSeconds());
    }

    // Pool reuse / teardown: back to rest (the generator re-applies if still near a sealed note).
    private void ResetTrapBubbleImmediate()
    {
        if (_bubbleRoutine != null) { StopCoroutine(_bubbleRoutine); _bubbleRoutine = null; }
        IsTrapHighlight = false;
        if (!_bubbleRestCaptured) return;
        _bubbleOffsetLocal = Vector3.zero;
        _dustSpriteBaseLocalPos = _bubbleRestLocalPos;
        var ps = visual.particleSystem;
        if (ps != null) ps.transform.localPosition = _bubbleRestLocalPos;
    }
}
