using System;
using System.Collections;
using UnityEngine;

public partial class CosmicDust
{
    private bool _isDespawned;
    private Coroutine  _fadeRoutine, _growInRoutine, _growInAlphaRoutine;
    private float _growInOverride = -1f;
    private Coroutine _emissionMulRoutine;

    [Tooltip("Steady-state emission multiplier a revealed (Role != None) cell settles into after " +
             "grow-in, vs. 1x for still-hidden None-role cells — carved dust reads as persistently " +
             "denser/thicker, not just briefly (see TriggerCarveEmissionSpike, CosmicDust.Collision.cs).")]
    [SerializeField] private float revealedEmissionMultiplier = 1.35f;

    public void SetGrowInDuration(float seconds)
    {
        _growInOverride = Mathf.Max(0.05f, seconds);
    }
    public void Begin()
    {
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning($"[COSMIC DUST] Begin called while inactive on {name}", this);
            return;
        }

        RunSpawnVisuals(ResolveGrowDurationSeconds());
    }
    public void DissipateAndHideVisualOnly(float fadeSeconds = -1f)
    {
        if (_isDespawned) return;
        _isDespawned = true;

        float d = (fadeSeconds > 0f) ? fadeSeconds : _timings.clearSpriteScaleOutSeconds;
        RunClearVisuals(d);

        // Notify generator after the carve-out read, so it can finalize state bookkeeping.
        if (_fadeRoutine != null) { StopCoroutine(_fadeRoutine); _fadeRoutine = null; }
        _fadeRoutine = StartCoroutine(NotifyGeneratorAfter(d));
    }
    internal float ResolveGrowDurationSeconds()
    {
        if (!_visualTimingsInitialized)
            throw new InvalidOperationException($"CosmicDust '{name}' must be initialized with InitializeVisuals before Begin.");
        float growSeconds = (_growInOverride > 0f) ? _growInOverride : _timings.regrowSpriteScaleInSeconds;
        growSeconds = Mathf.Max(0.01f, growSeconds);
        _growInOverride = -1f;
        return growSeconds;
    }
    private IEnumerator NotifyGeneratorAfter(float seconds)
    {
        if (seconds > 0f) yield return new WaitForSeconds(seconds);

        if (gen != null) gen.OnDustVisualFadedOut(this);
        _fadeRoutine = null;
    }
    internal void RunSpawnVisuals(float growSeconds)
    {
        // Brightness rides the same grow curve as scale/emission — starts dark, every particle
        // color write in between is scaled by the ramp (SetDustColorAllParticles).
        if (!_baseCaptured) CaptureBaseVisual(); // before the ramp dims startColor
        _growInAlpha01 = 0f;
        if (_growInAlphaRoutine != null) StopCoroutine(_growInAlphaRoutine);
        _growInAlphaRoutine = StartCoroutine(GrowInAlphaRoutine(growSeconds));
        SetVisualsEnabled(true);
        SetColorVariance();
        CaptureBaseVisual();
        ResetSpriteScaleTo(0f);
        AnimateSpriteScale(0f, _spriteScaleTarget, growSeconds);
        _particles.EnsureParticlesPlaying();
        SetEmissionMultiplier(Role != MusicalRole.None ? revealedEmissionMultiplier : 1f, seconds: growSeconds);
        // No trailing ApplyTintVisual: SetColorVariance → SetTint already applied _currentTint to
        // every particle (and startColor for the ones EnsureParticlesPlaying emits), and nothing in
        // between changes the tint — the repeat was a second full rewrite per regrowing cell.
    }
    private IEnumerator GrowInAlphaRoutine(float seconds)
    {
        seconds = Mathf.Max(0.01f, seconds);
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            _growInAlpha01 = Mathf.SmoothStep(0f, 1f, t / seconds);
            // Re-push whatever is currently displayed so the fade advances even when no other
            // writer touches the particles this frame. Budgeted: a regrow wave would otherwise
            // rewrite every regrowing cell's particles every frame (final write below always lands).
            ApplyDisplayedTintAnimated(_displayTint);
            yield return null;
        }
        _growInAlpha01 = 1f;
        ApplyDisplayedTint(_displayTint);
        _growInAlphaRoutine = null;
    }
    private void EndGrowInAlphaRamp()
    {
        if (_growInAlphaRoutine != null) { StopCoroutine(_growInAlphaRoutine); _growInAlphaRoutine = null; }
        _growInAlpha01 = 1f;
    }
    internal void RunClearVisuals(float fadeSeconds)
    {
        EndGrowInAlphaRamp();
        // The clear owns the visuals from here: a still-running drain buildup would
        // stomp the scale-out through SetBaseSpriteScale. Stop it without restoring.
        HideFlower();
        if (_drainBuildupRoutine != null) { StopCoroutine(_drainBuildupRoutine); _drainBuildupRoutine = null; }
        SetTerrainColliderEnabled(false);
        AnimateSpriteScale(1f, 0f, fadeSeconds);
        SetEmissionMultiplier(0f, seconds: fadeSeconds);
        // Kill in-flight particles immediately so they don't outlive the sprite fade.
        var systems = _particles.GetAllParticleSystems();
        if (systems != null)
            for (int i = 0; i < systems.Length; i++)
                if (systems[i] != null) systems[i].Clear(true);
    }
    // Called by the generator when a Clearing -> Empty transition is finalized.
    public void FinalizeClearedVisuals()
    {
        SetTerrainColliderEnabled(false);
        var dormantTint = _currentTint;
        dormantTint.a = 0.35f;
        ApplyDisplayedTint(dormantTint);
        SetVisualsEnabled(true);
        ResetSpriteScaleTo(0f);
        _particles.ApplyEmissionMultiplierImmediate(0f);

    }
    private void StopAllVisualCoroutines()
    {
        if (_fadeRoutine        != null) { StopCoroutine(_fadeRoutine);        _fadeRoutine        = null; }
        if (_growInRoutine      != null) { StopCoroutine(_growInRoutine);      _growInRoutine      = null; }
        if (_growInAlphaRoutine != null) { StopCoroutine(_growInAlphaRoutine); _growInAlphaRoutine = null; }
        if (_spriteScaleRoutine != null) { StopCoroutine(_spriteScaleRoutine); _spriteScaleRoutine = null; }
        if (_emissionMulRoutine != null) { StopCoroutine(_emissionMulRoutine); _emissionMulRoutine = null; }
        if (_drainBuildupRoutine != null) { StopCoroutine(_drainBuildupRoutine); _drainBuildupRoutine = null; }
        if (_retintOverRoutine  != null) { StopCoroutine(_retintOverRoutine);  _retintOverRoutine  = null; }
        if (_tintFadeInRoutine  != null) { StopCoroutine(_tintFadeInRoutine);  _tintFadeInRoutine  = null; }
        if (_flowerGrowInRoutine != null) { StopCoroutine(_flowerGrowInRoutine); _flowerGrowInRoutine = null; }
        StopPreviewPulse();
        CancelTintPulse(restoreToBase: false);
    }
    public void PrepareForReuse()
    {
        StopAllVisualCoroutines();
        // StopAllVisualCoroutines cancels any tint pulse with restoreToBase: false (this
        // method sets its own dormant tint below instead), which skips the particle
        // cleanup RestoreDisplayToBaseTint would normally do — a cell pooled mid-rainbow-
        // pulse (e.g. the interstitial maze tearing down before the ~1s pulse finished)
        // would otherwise carry a stray hue into its next reuse in the following motif.
        ClearRainbowParticleDirtyIfNeeded();
        _isBreaking = false;
        if (!_baseCaptured) CaptureBaseVisual(); // before the ramp dims startColor
        _growInAlpha01 = 0f; // invisible until Begin() starts the grow-in ramp
        _isDespawned = false;
        HideFlower();
        ResetBlockFormImmediate();
        ResetPassageFormImmediate();
        ResetTrapShellImmediate();
        ResetTrapBubbleImmediate();
        ResetHardnessGrain();
        _nonBoostClearSeconds = 0f;
        _growInOverride = -1f;
        _hiddenHintColor = Color.clear;
        SetWorkSigned01(0f);

        // Restore captured prefab/base scale instead of Vector3.one
        transform.localScale = (_baseLocalScale.sqrMagnitude > 0.0001f)
            ? _baseLocalScale
            : (visual.prefabReferenceScale.sqrMagnitude > 0.0001f ? visual.prefabReferenceScale : Vector3.one);

        // Invisible until Begin() is called.
        SetTerrainColliderEnabled(false);
        SetVisualsEnabled(true);
        ResetSpriteScaleTo(0f);

        // Re-enable particle renderers (HideVisualsInstant disables them; PrepareForReuse must
        // restore them so Begin()'s emission ramp is actually visible).
        if (visual.particleSystem != null)
        {
            var systems = _particles.GetAllParticleSystems();
            if (systems != null)
                for (int _i = 0; _i < systems.Length; _i++)
                {
                    if (systems[_i] == null) continue;
                    var _r = systems[_i].GetComponent<ParticleSystemRenderer>();
                    if (_r != null) _r.enabled = true;
                }
        }

        // Keep particles running but quiet until Begin() restores default emission.
        _particles.EnsureParticlesPlaying();
        _particles.ApplyEmissionMultiplierImmediate(0f);
        var dormantTint = _currentTint;
        dormantTint.a = 0.35f;
        ApplyDisplayedTint(dormantTint);
        clearing.drainResistance01 = 0f;
        _maxEnergyUnits            = 1;
        _currentEnergyUnits        = 1;
    }
    private void SetEmissionMultiplier(float targetMul, float seconds = 0f)
{
    targetMul = Mathf.Max(0f, targetMul);

    if (_emissionMulRoutine != null)
    {
        StopCoroutine(_emissionMulRoutine);
        _emissionMulRoutine = null;
    }

    if (seconds <= 0f)
    {
        _particles.ApplyEmissionMultiplierImmediate(targetMul);
        return;
    }

    _emissionMulRoutine = StartCoroutine(RunEmissionMultiplierLerp(targetMul, seconds));
}

    private IEnumerator RunEmissionMultiplierLerp(float targetMul, float seconds)
{
    yield return _particles.LerpEmissionMultiplier(_particles.CurrentMultiplier, targetMul, seconds);
    _emissionMulRoutine = null;
}

    public void HideVisualsInstant()
    {
        // Jiggle resumes after bridge root-reactivation and overwrites the zero scale set below.
        // Must be stopped here (not just in PrepareForReuse) because HideVisualsInstant is called
        // for solid cells that may never go through PrepareForReuse if they aren't in the new maze.
        HideFlower();
        StopAllVisualCoroutines();
        EndGrowInAlphaRamp();

        // Disable collisions immediately.
        SetTerrainColliderEnabled(false);

        // Zero the visual scale (authoritative for "solid" dust).
        // Use SetBaseSpriteScale(zero) instead of directly writing transform.localScale so that
        // _dustSpriteBaseVisualScale is also zeroed. TickVehicleCompression (Update) reads
        // _dustSpriteBaseVisualScale and writes it to srt.localScale every frame; if only the
        // transform is zeroed here, TickVehicleCompression will immediately restore a non-zero
        // scale after the bridge completes and the particle renderer is re-enabled.
        SetBaseSpriteScale(Vector3.zero);

        // For pooling / true hiding, stop particles completely.
        if (visual.particleSystem != null)
        {
            var systems = _particles.GetAllParticleSystems();
            if (systems != null)
            {
                for (int i = 0; i < systems.Length; i++)
                {
                    var ps = systems[i];
                    if (ps == null) continue;

                    var em = ps.emission;
                    em.enabled = false;

                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Clear(true);

                    var r = ps.GetComponent<ParticleSystemRenderer>();
                    if (r != null) r.enabled = false;
                }
            }
        }
    }
}
