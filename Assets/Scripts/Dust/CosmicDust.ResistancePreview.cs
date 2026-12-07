using System.Collections;
using UnityEngine;

public partial class CosmicDust
{
    // Non-destructive preview cue for Vehicle's scouting telegraph (see Vehicle.Plow.cs
    // UpdateScoutingPreview): briefly packs the cell's core grain tighter, more so for more
    // resistant cells, so players can see a route's cost before contact instead of discovering
    // it by draining fuel. It works on the hardness-grain axis (CosmicDust.CoreHaze.cs), never on
    // colour: brightness means "ripe star food" (CosmicDust.Legibility.cs), and the old brighten
    // pulse made hard walls flash as if they were ripe.
    // The scouting telegraph calls this every physics tick (50 Hz) for every cell in a ship's
    // footprint, so an in-flight pulse is left to run instead of restarting each tick.
    private Coroutine _previewPulseRoutine;
    private float _previewPulseStartTime;

    public void PreviewResistance(float resistance01, float pulseSeconds = 0.18f)
    {
        float r = Mathf.Clamp01(resistance01);
        if (r <= 0f || pulseSeconds <= 0f || _coreParticleSystem == null || !isActiveAndEnabled) return;
        if (_previewPulseRoutine != null && Time.time - _previewPulseStartTime < pulseSeconds * 0.6f) return;

        if (_previewPulseRoutine != null) StopCoroutine(_previewPulseRoutine);
        _previewPulseStartTime = Time.time;
        _previewPulseRoutine = StartCoroutine(PreviewGrainRoutine(r, pulseSeconds));
    }

    private IEnumerator PreviewGrainRoutine(float r, float seconds)
    {
        // Up and back down in a single sine hump; peak emphasis scales with resistance.
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            float pulse = 0.5f * r * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / seconds));
            ApplyHardnessGrain(Hardness01, Mathf.Max(TrapShellEmphasis, pulse));
            yield return null;
        }
        ApplyHardnessGrain(Hardness01, TrapShellEmphasis);
        _previewPulseRoutine = null;
    }

    private void StopPreviewPulse()
    {
        if (_previewPulseRoutine == null) return;
        StopCoroutine(_previewPulseRoutine);
        _previewPulseRoutine = null;
    }
}
