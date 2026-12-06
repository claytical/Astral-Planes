using UnityEngine;

// ── Record on the beat (trapped record) ────────────────────────────────────
// While the record sits docked in its vault it is locked to the drums:
//  • Every beat (the motif's BPM) the whole record — recorded rings and placeholders — lights up
//    (RingUnlit _BeatGlow) and throbs. The bar's downbeat hits hardest; at high drum intensity an
//    extra pulse lands on the 8th between beats.
//  • How hard it glows/throbs, and how often it lunges at its shell (Dock.cs DockDriftRoutine), follow
//    the intensity of the drums being heard (DrumTrack.AudibleIntensity01).
//  • A ship near the vault makes it lunge toward that ship on every beat and lean against that side.
// The beat clock is read from DSP time (DrumTrack.TryGetBeatClock), so nothing happens before the
// transport starts: the record wakes up when the music does.
// Glow is written per renderer in LateUpdate, after the coroutine colour writers, so it rides on top
// of SetFillColor / the next-up cycle without fighting them.
public partial class MotifRingGlyphApplicator
{
    private static readonly int BeatGlowPropId           = Shader.PropertyToID("_BeatGlow");
    private static readonly int BeatGlowAlphaFloorPropId = Shader.PropertyToID("_BeatGlowAlphaFloor");

    private MaterialPropertyBlock _beatMpb;
    private float _beatIntensity01;
    private bool  _beatGlowApplied;
    private bool  _beatThrobApplied;

    // Transform owners that take precedence over the beat throb/glow.
    private bool BeatFxSuspended => _dockMoving || _gameplayFadingOut || _spinOffPending || _knockActive;

    /// <summary>Beat clock of the live drums, only while the record is docked in-game.</summary>
    private bool TryGetRecordBeat(out double beatPos, out float beatSec)
    {
        beatPos = 0.0; beatSec = 0f;
        if (!_docked || config == null) return false;
        var drum = GameFlowManager.Instance != null ? GameFlowManager.Instance.activeDrumTrack : null;
        return drum != null && drum.TryGetBeatClock(out beatPos, out beatSec) && beatSec > 0.01f;
    }

    // Beats between lunges for the current drum intensity (a nearby ship forces every beat).
    private int LungeCadenceBeats(bool playerNear)
    {
        if (playerNear) return 1;
        return _beatIntensity01 >= config.dockLungeEveryBeatIntensity ? 1 : Mathf.Max(1, config.dockLungeBeatsCalm);
    }

    /// <summary>
    /// Direction from the record toward the nearest live ship within dockLungePlayerRadius chamber
    /// radii. False when no ship is that close.
    /// </summary>
    private bool TryGetNearbyPlayerDir(out Vector2 dir)
    {
        dir = Vector2.zero;
        var gfm = GameFlowManager.Instance;
        var vehicles = gfm != null ? gfm.GetVehicles() : null;
        if (vehicles == null) return false;

        float reach = Mathf.Max(_dockChamberRadius, _dockWorldRadius) * Mathf.Max(0f, config.dockLungePlayerRadius);
        float best  = reach * reach;
        bool  found = false;
        Vector2 center = _dockWorldPos;
        foreach (var v in vehicles)
        {
            if (v == null || !v.isActiveAndEnabled) continue;
            Vector2 d = (Vector2)v.transform.position - center;
            float sq = d.sqrMagnitude;
            if (sq > best || sq < 1e-6f) continue;
            best  = sq;
            dir   = d / Mathf.Sqrt(sq);
            found = true;
        }
        return found;
    }

    // Called from LateUpdate (before line widths are synced, so they follow the throb).
    private void TickRecordBeat()
    {
        if (BeatFxSuspended || !TryGetRecordBeat(out double beatPos, out float beatSec))
        {
            ClearBeatFx();
            return;
        }

        var drum = GameFlowManager.Instance.activeDrumTrack;
        float k = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, config.recordBeatIntensitySmoothSeconds));
        _beatIntensity01 = Mathf.Lerp(_beatIntensity01, drum.AudibleIntensity01, k);

        float env   = BeatEnvelope(beatPos);
        float glow  = Mathf.Clamp01(env * Mathf.Lerp(config.recordBeatGlowCalm, config.recordBeatGlowIntense, _beatIntensity01))
                      * CloseUpGlowScale(); // zoomed in, the glowing lines fill far more of the screen
        float peak  = Mathf.Lerp(config.recordBeatThrobCalm, config.recordBeatThrobIntense, _beatIntensity01);
        float throb = 1f + (Mathf.Max(1f, peak) - 1f) * env;

        if (_fitScale.sqrMagnitude > 0.0001f)
        {
            transform.localScale = new Vector3(_fitScale.x * throb, _fitScale.y * throb, _fitScale.z);
            _beatThrobApplied = true;
        }
        ApplyBeatGlow(glow);
    }

    // 0..1 pulse shape for the current beat position: downbeat strongest, other beats offbeatShare,
    // plus a half-strength 8th at high intensity.
    private float BeatEnvelope(double beatPos)
    {
        double beatFloor = System.Math.Floor(beatPos);
        long   beat      = (long)beatFloor;
        float  phase     = (float)(beatPos - beatFloor);
        float  decay     = Mathf.Max(0.05f, config.recordBeatDecayShare);
        float  strength  = (beat % 4 == 0) ? 1f : config.recordBeatOffbeatShare;
        float  env       = strength * BeatPulse(phase, decay);

        if (_beatIntensity01 >= config.recordBeatEighthsThreshold && phase >= 0.5f)
            env = Mathf.Max(env, 0.5f * config.recordBeatOffbeatShare * BeatPulse(phase - 0.5f, decay * 0.5f));
        return env;
    }

    // Quick attack, exponential decay (~5% left after `decay` beats).
    private static float BeatPulse(float phase, float decay)
    {
        const float attack = 0.03f;
        if (phase < attack) return phase / attack;
        return Mathf.Exp(-3f * (phase - attack) / decay);
    }

    private void ApplyBeatGlow(float glow)
    {
        _beatMpb ??= new MaterialPropertyBlock();
        float floor = config.recordBeatGlowAlphaFloor;
        for (int i = 0; i < _gameplayRings.Count; i++)  SetBeatGlow(_gameplayRings[i], glow, floor);
        for (int i = 0; i < _remainingRings.Count; i++) SetBeatGlow(_remainingRings[i], glow, floor);
        _beatGlowApplied = glow > 0f;
    }

    private void SetBeatGlow(RingEntry e, float glow, float floor)
    {
        if (e.Fill != null)    SetBeatGlow(e.Fill, glow, floor);
        if (e.Contour != null) SetBeatGlow(e.Contour, glow, floor);
    }

    private void SetBeatGlow(Renderer r, float glow, float floor)
    {
        r.GetPropertyBlock(_beatMpb);
        _beatMpb.SetFloat(BeatGlowPropId, glow);
        _beatMpb.SetFloat(BeatGlowAlphaFloorPropId, floor);
        r.SetPropertyBlock(_beatMpb);
    }

    // Beat stopped (no drums, exit, knock, undocked): drop the glow and hand the scale back.
    private void ClearBeatFx()
    {
        if (_beatGlowApplied)
        {
            ApplyBeatGlow(0f);
            _beatGlowApplied = false;
        }
        if (_beatThrobApplied)
        {
            _beatThrobApplied = false;
            // Only while nothing else owns the scale (a knock leaves it alone; exits/fades set their own).
            if (_docked && !_dockMoving && !_gameplayFadingOut && !_spinOffPending && _fitScale.sqrMagnitude > 0.0001f)
                transform.localScale = _fitScale;
        }
        if (!_docked) _beatIntensity01 = 0f;
    }
}
