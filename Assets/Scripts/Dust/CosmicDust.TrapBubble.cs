using System.Collections;
using UnityEngine;

// Trap bubble (TRAPPED_NOTES_AUDIT.md §8.7, change 5). Dust around a sealed trap note draws its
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

    // Pool reuse / teardown: back to rest (the generator re-applies if still near a sealed note).
    private void ResetTrapBubbleImmediate()
    {
        if (_bubbleRoutine != null) { StopCoroutine(_bubbleRoutine); _bubbleRoutine = null; }
        if (!_bubbleRestCaptured) return;
        _bubbleOffsetLocal = Vector3.zero;
        _dustSpriteBaseLocalPos = _bubbleRestLocalPos;
        var ps = visual.particleSystem;
        if (ps != null) ps.transform.localPosition = _bubbleRestLocalPos;
    }
}
