using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── Close-up fade (record collect close-up) ──────────────────────────────
// As the camera pushes in on the collected record (RecordRecoveryCoordinator, Shot 2), every ship
// fades out and stays hidden until the cut back to the game. The fade runs after Update (yield
// null, as RingPhaseRoutine does) so it wins over the per-frame tints in NoteTrailVisuals,
// RingPhase and StatusGlow, and once faded it keeps the renderers off each frame because the soul
// sprite and the status glow re-enable themselves.
public partial class Vehicle
{
    private struct CloseUpRendererState
    {
        public Renderer R;
        public bool     Enabled;
        public float    Alpha; // SpriteRenderer only
        public float    Width; // Line/TrailRenderer only
        public bool     Emitting; // TrailRenderer only
    }

    private readonly List<CloseUpRendererState> _closeUpStates    = new();
    private readonly List<ParticleSystem>       _closeUpStoppedPs = new();
    private Coroutine _closeUpFadeRoutine;
    private bool      _closeUpFaded;

    /// <summary>Fade the whole ship (hull, soul, glow, trails, particles) out over
    /// <paramref name="seconds"/>, then keep it hidden until <see cref="RestoreFromCloseUp"/>.</summary>
    public void FadeForCloseUp(float seconds)
    {
        if (_closeUpFaded || !isActiveAndEnabled) return;
        _closeUpFaded = true;

        _closeUpStates.Clear();
        var renderers = new List<Renderer>(GetComponentsInChildren<Renderer>(true));
        if (_vehicleTether != null) renderers.AddRange(_vehicleTether.GetComponentsInChildren<Renderer>(true)); // not parented
        foreach (var r in renderers)
        {
            if (r == null) continue;
            var st = new CloseUpRendererState { R = r, Enabled = r.enabled };
            switch (r)
            {
                case SpriteRenderer sr: st.Alpha = sr.color.a; break;
                case LineRenderer lr:   st.Width = lr.widthMultiplier; break;
                case TrailRenderer tr:  st.Width = tr.widthMultiplier; st.Emitting = tr.emitting; tr.emitting = false; break;
            }
            _closeUpStates.Add(st);
        }

        _closeUpStoppedPs.Clear();
        foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps == null || !ps.isEmitting) continue;
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            _closeUpStoppedPs.Add(ps);
        }

        if (_closeUpFadeRoutine != null) StopCoroutine(_closeUpFadeRoutine);
        _closeUpFadeRoutine = StartCoroutine(CloseUpFadeRoutine(Mathf.Max(0.05f, seconds)));
    }

    private IEnumerator CloseUpFadeRoutine(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = 1f - Mathf.SmoothStep(0f, 1f, t / seconds);
            foreach (var st in _closeUpStates)
            {
                if (st.R == null) continue;
                switch (st.R)
                {
                    case SpriteRenderer sr:
                        var c = sr.color; c.a = Mathf.Min(c.a, st.Alpha * k); sr.color = c; break;
                    case LineRenderer lr:  lr.widthMultiplier = st.Width * k; break;
                    case TrailRenderer tr: tr.widthMultiplier = st.Width * k; break;
                }
            }
            yield return null;
        }
        while (_closeUpFaded)
        {
            foreach (var st in _closeUpStates) if (st.R != null) st.R.enabled = false;
            yield return null;
        }
    }

    /// <summary>Undo <see cref="FadeForCloseUp"/> at once (the cut back to the game). Idempotent.</summary>
    public void RestoreFromCloseUp()
    {
        if (!_closeUpFaded) return;
        _closeUpFaded = false;
        if (_closeUpFadeRoutine != null) { StopCoroutine(_closeUpFadeRoutine); _closeUpFadeRoutine = null; }

        foreach (var st in _closeUpStates)
        {
            if (st.R == null) continue;
            st.R.enabled = st.Enabled;
            switch (st.R)
            {
                case SpriteRenderer sr:
                    var c = sr.color;
                    c.a = sr == baseSprite ? _vehicleDefaultColor.a : st.Alpha;
                    sr.color = c;
                    break;
                case LineRenderer lr:  lr.widthMultiplier = st.Width; break;
                case TrailRenderer tr: tr.widthMultiplier = st.Width; tr.emitting = st.Emitting; tr.Clear(); break;
            }
        }
        _closeUpStates.Clear();

        foreach (var ps in _closeUpStoppedPs) if (ps != null) ps.Play(false);
        _closeUpStoppedPs.Clear();
    }
}
