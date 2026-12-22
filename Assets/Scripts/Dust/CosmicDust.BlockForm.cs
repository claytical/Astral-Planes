using System.Collections;
using UnityEngine;

// Cosmic Block form (role-wide blocks, CosmicDustGenerator.Blocks.cs). A blocked cell is this same
// dust cell transformed in place: its particles swell to a much larger start size (the old Cosmic
// Block prefab authored startSize 2 vs Cosmic Potential's 0.5 → ×4 by default), reading as a dense
// wall. Indestructibility lives on the generator (CellFlags.RoleBlocked); this partial is the look
// plus "never a star target".
//
// The multiplier is layered on top of the cell-relative base size (ApplyCellRelativeParticleSizing)
// and survives CaptureBaseVisual / ResetVisualToBase, which divide/multiply it back out.
public partial class CosmicDust
{
    private const float kBlockFormLerpSeconds = 0.4f;
    // A ring completion converts a whole role at once (hundreds of cells). Each cell starts its
    // swell after a random delay in [0, this] so the work, and the look, ripples in over a few
    // frames instead of landing in one. Gameplay state (IsBlockForm, flags, collision) is
    // immediate; only the visual is staggered.
    private const float kBlockFormMaxStaggerSeconds = 0.3f;

    private float _blockSizeMul = 1f;            // currently applied multiplier
    private Coroutine _blockFormRoutine;
    private ParticleSystem.Particle[] _blockFormParticleBuffer;

    public bool IsBlockForm { get; private set; }

    // Next-wall preview (CosmicBlockField → CosmicDustGenerator.SetPreBlockPreview): while a burst
    // is live, its role's dust swells part-way toward block form so the player can see where the
    // next wall will rise. Same size lane as the block swell, so SetBlockForm(true) continues the
    // swell from wherever the preview left it (BlockFormRoutine lerps from _blockSizeMul).
    private float _preBlockTarget = 1f;
    private const float kPreBlockMaxStaggerSeconds = 0.15f;

    /// <summary>Partial block swell (1 = none). Ignored while the cell is (or is becoming) a real block.</summary>
    public void SetPreBlock(float sizeMul)
    {
        if (IsBlockForm) return;
        CancelBlockPulse();
        sizeMul = Mathf.Max(1f, sizeMul);
        if (Mathf.Abs(sizeMul - _preBlockTarget) < 0.01f) return;
        _preBlockTarget = sizeMul;
        if (_blockFormRoutine != null) { StopCoroutine(_blockFormRoutine); _blockFormRoutine = null; }
        if (!isActiveAndEnabled) { ApplyBlockSizeMul(sizeMul); return; }
        _blockFormRoutine = StartCoroutine(BlockFormRoutine(sizeMul, Random.Range(0f, kPreBlockMaxStaggerSeconds)));
    }

    public void SetBlockForm(bool on, float sizeMul = 1f) // sizeMul only matters when on; callers pass their config value
    {
        CancelBlockPulse();
        IsBlockForm = on;
        _preBlockTarget = 1f; // the real form (on or off) supersedes any next-wall preview
        // A block shows no flower bud and never reads as bright star food. The bloom itself is
        // kept (HasBloomedFlower), so a cell that reverts to dust gets its earned bud back.
        if (flowerRoot != null) flowerRoot.SetActive(!on && HasBloomedFlower);
        float target = on ? Mathf.Max(1f, sizeMul) : 1f;
        if (_blockFormRoutine != null) { StopCoroutine(_blockFormRoutine); _blockFormRoutine = null; }
        if (!isActiveAndEnabled)
        {
            RefreshLegibleRestTint();
            ApplyBlockSizeMul(target);
            return;
        }
        _blockFormRoutine = StartCoroutine(BlockFormRoutine(target, Random.Range(0f, kBlockFormMaxStaggerSeconds)));
    }

    private IEnumerator BlockFormRoutine(float target, float delay)
    {
        float until = Time.time + delay;              // no WaitForSeconds alloc per cell
        while (Time.time < until) yield return null;

        // The rest-tint refresh is a full particle rewrite — deferred to here so it staggers too.
        RefreshLegibleRestTint();

        float from = _blockSizeMul;
        float t = 0f;
        while (t < kBlockFormLerpSeconds)
        {
            t += Time.deltaTime;
            ApplyBlockSizeMul(Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / kBlockFormLerpSeconds)), budgeted: true);
            yield return null;
        }
        ApplyBlockSizeMul(target);
        _blockFormRoutine = null;
    }

    // Rewrites startSize (future emissions) and resizes live particles, so the swell reads
    // immediately instead of waiting a particle lifetime. Budgeted calls (intermediate lerp
    // frames) may skip the live rewrite; with constant start size the live write is absolute,
    // so a skipped frame loses nothing and the next allowed write (or the final one) catches up.
    private void ApplyBlockSizeMul(float mul, bool budgeted = false)
    {
        mul = Mathf.Max(0.0001f, mul);
        float ratio = mul / Mathf.Max(0.0001f, _blockSizeMul);
        _blockSizeMul = mul;

        var ps = visual.particleSystem;
        if (ps == null || Mathf.Approximately(ratio, 1f)) return;

        var main = ps.main;
        bool constantSize = main.startSize.mode == ParticleSystemCurveMode.Constant;
        float newStart = Mathf.Max(0.0001f, main.startSize.constant * ratio);
        main.startSize = newStart;

        int count = ps.particleCount;
        if (count <= 0) return;
        // Non-constant start size can only be updated relatively, so it can't skip frames.
        if (constantSize && !AllowLiveRewrite(budgeted)) return;
        if (_blockFormParticleBuffer == null || _blockFormParticleBuffer.Length < count)
            _blockFormParticleBuffer = new ParticleSystem.Particle[Mathf.Max(count, 16)];
        int n = ps.GetParticles(_blockFormParticleBuffer);
        for (int i = 0; i < n; i++)
        {
            if (constantSize) _blockFormParticleBuffer[i].startSize = newStart;
            else _blockFormParticleBuffer[i].startSize *= ratio;
        }
        ps.SetParticles(_blockFormParticleBuffer, n);
    }

    // Snap back to normal form with no animation (pool reuse / teardown).
    private void ResetBlockFormImmediate()
    {
        if (_blockFormRoutine != null) { StopCoroutine(_blockFormRoutine); _blockFormRoutine = null; }
        if (_blockPulseRoutine != null) { StopCoroutine(_blockPulseRoutine); _blockPulseRoutine = null; }
        IsBlockForm = false;
        _preBlockTarget = 1f;
        ApplyBlockSizeMul(1f);
    }

    // ------------------------------------------------------------------
    // Transient size pulse (score maze, InterstitialScoreAnimator)
    // ------------------------------------------------------------------
    // Rides the same size lane as block form: swells from the size the lane rests at (the block
    // or preview target) up to rest × peak, then eases back. A real form change (SetBlockForm /
    // SetPreBlock) cancels it first, and a pulse never starts while the form swell is running.
    private Coroutine _blockPulseRoutine;
    private float _blockPulseRestMul = 1f;

    /// <summary>Swell to <paramref name="peakMul"/> × the resting size over <paramref name="rise"/>
    /// seconds, then back over <paramref name="fall"/>. A new pulse replaces one in flight.</summary>
    public void PulseBlockSize(float peakMul, float rise, float fall)
    {
        if (!isActiveAndEnabled || _blockFormRoutine != null || peakMul <= 1.001f) return;
        if (_blockPulseRoutine != null) StopCoroutine(_blockPulseRoutine);
        else _blockPulseRestMul = _blockSizeMul;
        _blockPulseRoutine = StartCoroutine(BlockPulseRoutine(peakMul, Mathf.Max(0.01f, rise), Mathf.Max(0.01f, fall)));
    }

    private IEnumerator BlockPulseRoutine(float peakMul, float rise, float fall)
    {
        float rest = _blockPulseRestMul;
        float from = _blockSizeMul;
        float to = rest * peakMul;
        float t = 0f;
        while (t < rise)
        {
            t += Time.deltaTime;
            ApplyBlockSizeMul(Mathf.Lerp(from, to, Mathf.Clamp01(t / rise)), budgeted: true);
            yield return null;
        }
        t = 0f;
        while (t < fall)
        {
            t += Time.deltaTime;
            ApplyBlockSizeMul(Mathf.Lerp(to, rest, Mathf.SmoothStep(0f, 1f, t / fall)), budgeted: true);
            yield return null;
        }
        ApplyBlockSizeMul(rest);
        _blockPulseRoutine = null;
    }

    private void CancelBlockPulse()
    {
        if (_blockPulseRoutine == null) return;
        StopCoroutine(_blockPulseRoutine);
        _blockPulseRoutine = null;
        ApplyBlockSizeMul(_blockPulseRestMul);
    }
}
