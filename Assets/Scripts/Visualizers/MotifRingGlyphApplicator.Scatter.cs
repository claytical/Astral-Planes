using System.Collections.Generic;
using UnityEngine;

// ── Record hit scatter (the collected record breaks out of the plane, then collects itself) ─
// Played under the collect close-up (GameFlowManager.RecordRecovery.cs cuts the camera in on the hit):
//   Burst   — every ring flings out of the 2D plane about its own axis (fanned off the push; outer
//             rings wider). On the orthographic camera each ring reads as a turning ellipse.
//   Tumble  — each ring's tilt axis precesses round at its own rate and direction (a tangle of
//             gyroscopes), breathing slightly. Wall bounces (Knock.cs) rattle them.
//   Collect — innermost first, ring by ring, each tilt eases to flat while its precession speeds up
//             (a settling coin) and lands on an 8th with a burst + pulse; the outermost lands on a beat.
// Timed from the drum beat clock at the hit (Time.time schedule), so the landings sit on the music.
//
// Render-only layer. Other code rotates the ring Roots about local Z (SpinRingContinuous,
// SpinUntilStopped, the beat rotation in Wave.cs) and expects a flat ring, so:
//   Update     — put each scattered ring back to its flat rotation (coroutines then see pure Z);
//   LateUpdate — capture that flat rotation and render tilt × flat.
public partial class MotifRingGlyphApplicator
{
    private sealed class RingScatter
    {
        public RingEntry  Entry;
        public int        Ordinal;       // 0 = innermost
        public float      Peak;          // deg
        public float      Axis;          // deg, in-plane direction of the tilt axis
        public float      Precess;       // deg / s (signed)
        public float      BreathePhase;  // rad
        public float      CollectStart;  // Time.time
        public float      Land;          // Time.time
        public float      AmpAtCollect = -1f;
        public float      Rattle;        // deg, decays
        public Quaternion Flat = Quaternion.identity;
        public bool       HasFlat;
        public Quaternion TiltQ = Quaternion.identity; // render tilt last frame
    }

    private const float ScatterMaxTiltDeg   = 88f;
    private const float ScatterBreatheShare = 0.12f;
    private const float ScatterRattleDecay  = 6f;   // 1/s
    private const float CollectPrecessBoost = 2.5f; // precession × this by the moment a ring lands

    private readonly Dictionary<Transform, RingScatter> _scatter = new();
    private readonly List<Transform> _scatterRemove = new();
    private float _scatterStart;
    private float _scatterBurstEnd;
    private float _scatterBeatSec = 0.5f;

    /// <summary>True while any ring is still out of the record's plane.</summary>
    public bool IsScatterActive => _scatter.Count > 0;

    /// <summary>Time.time at which the last ring lands and the record is whole again.</summary>
    public float ScatterWholeTime { get; private set; }

    /// <summary>Time.time at which the innermost ring starts collecting (the tumble's end, on a beat).</summary>
    public float ScatterCollectStartTime { get; private set; }

    /// <summary>Seconds per beat the scatter was scheduled with (drums, or a 0.5 s fallback).</summary>
    public float ScatterBeatSeconds => _scatterBeatSec;

    /// <summary>
    /// Starts the hit scatter: burst → tumble → collect, scheduled on the beat. A second call while
    /// one is running only rattles it.
    /// </summary>
    private void BeginHitScatter(Vector2 pushDir, float strength01)
    {
        if (config == null) return;
        if (IsScatterActive) { RattleRings(pushDir, strength01); return; }

        int total = _gameplayRings.Count + _remainingRings.Count;
        if (total == 0) return;
        strength01 = Mathf.Clamp01(strength01);
        if (pushDir.sqrMagnitude < 0.000001f) pushDir = Random.insideUnitCircle.normalized;
        pushDir.Normalize();

        float now   = Time.time;
        float burst = Mathf.Max(0.05f, config.ringScatterBurstSeconds);
        _scatterStart    = now;
        _scatterBurstEnd = now + burst;

        // ── Per-ring script ──
        Vector2 baseAxis = new Vector2(-pushDir.y, pushDir.x); // leading edge dips (as KickTumble)
        float baseAxisDeg = Mathf.Atan2(baseAxis.y, baseAxis.x) * Mathf.Rad2Deg;
        float spread  = Mathf.Max(0f, config.ringScatterAxisSpreadDeg);
        float peakDeg = Mathf.Lerp(config.ringScatterMinDeg, config.ringScatterMaxDeg, strength01);
        float pMin    = Mathf.Min(config.ringPrecessMin, config.ringPrecessMax);
        float pMax    = Mathf.Max(config.ringPrecessMin, config.ringPrecessMax);

        for (int i = 0; i < total; i++)
        {
            var e = i < _gameplayRings.Count ? _gameplayRings[i] : _remainingRings[i - _gameplayRings.Count];
            if (e.Root == null) continue;

            float sign = (i % 2 == 0) ? 1f : -1f;
            float ord  = total > 1 ? i / (float)(total - 1) : 1f;

            _scatter[e.Root.transform] = new RingScatter
            {
                Entry        = e,
                Ordinal      = i,
                Peak         = Mathf.Min(ScatterMaxTiltDeg,
                                   peakDeg * Mathf.Lerp(Mathf.Clamp01(config.ringScatterInnerScale), 1f, ord)),
                Axis         = baseAxisDeg + sign * Random.Range(0.3f, 1f) * spread,
                Precess      = -sign * Random.Range(pMin, pMax),
                BreathePhase = Random.value * Mathf.PI * 2f,
            };
        }
        _scatterRingCount = total;

        // Default schedule: the tumble counts from the end of the burst. The collect close-up
        // pushes it back until its replayed notes have landed (RescheduleScatterCollectAt).
        ScheduleScatterCollect(burst);
    }

    private int _scatterRingCount;

    /// <summary>
    /// Holds the rings loose until at least <paramref name="earliestFromNow"/> seconds from now: the
    /// collect starts on the first beat after that (the replayed notes have all landed by then).
    /// Ignored once any ring has begun collecting.
    /// </summary>
    public void RescheduleScatterCollectAt(float earliestFromNow)
    {
        if (_scatter.Count == 0 || config == null) return;
        float now = Time.time;
        foreach (var s in _scatter.Values)
            if (now >= s.CollectStart) return;
        float beat = Mathf.Max(0.01f, _scatterBeatSec);
        ScheduleScatterCollect(Mathf.Max(0f, earliestFromNow - Mathf.Max(0f, config.collectTumbleBeats) * beat));
    }

    /// <summary>
    /// Where a point in a ring's local space is drawn right now — on the ring as tilted by the
    /// scatter (render-only, so the ring's own transform still reads flat), else the plain transform.
    /// </summary>
    private Vector3 RingPointWorld(Transform root, Vector3 local)
    {
        if (root == null) return transform.position;
        if (_scatter.TryGetValue(root, out var s) && s.HasFlat && root.parent != null)
        {
            var rot = s.TiltQ * root.localRotation;
            var lp  = root.localPosition + rot * Vector3.Scale(root.localScale, local);
            return root.parent.TransformPoint(lp);
        }
        return root.TransformPoint(local);
    }

    // Beat-locked collect schedule: the tumble ends on a beat collectTumbleBeats after
    // `tumbleFromSec` (seconds from now); rings land innermost-first on 8ths, the last on a beat.
    private void ScheduleScatterCollect(float tumbleFromSec)
    {
        float now     = Time.time;
        float beatSec = 0.5f;
        double beatPos = 0.0;
        var drum = GameFlowManager.Instance != null ? GameFlowManager.Instance.activeDrumTrack : null;
        bool clock = drum != null && drum.TryGetBeatClock(out beatPos, out beatSec) && beatSec > 0.01f;
        if (!clock) { beatSec = 0.5f; beatPos = 0.0; }
        _scatterBeatSec = beatSec;

        // Seconds from now until the first beat at or after `secondsFromNow`.
        float NextBeatAfter(float secondsFromNow)
        {
            double b = beatPos + secondsFromNow / beatSec;
            double nb = System.Math.Ceiling(b - 1e-4);
            return (float)((nb - beatPos) * beatSec);
        }

        int   total     = Mathf.Max(1, _scatterRingCount);
        float tumbleEnd = NextBeatAfter(tumbleFromSec + Mathf.Max(0f, config.collectTumbleBeats) * beatSec);
        float collect   = Mathf.Max(0.1f, config.ringCollectBeats * beatSec);
        float stagger   = beatSec * 0.5f; // land on 8ths
        float lastLand  = NextBeatAfter(tumbleEnd + collect + (total - 1) * stagger);
        ScatterWholeTime        = now + lastLand;
        ScatterCollectStartTime = now + lastLand - (total - 1) * stagger - collect;

        foreach (var s in _scatter.Values)
        {
            s.Land         = now + lastLand - (total - 1 - s.Ordinal) * stagger;
            s.CollectStart = s.Land - collect;
        }
    }

    /// <summary>A wall bounce while the rings are loose: they rattle wider for a moment.</summary>
    private void RattleRings(Vector2 dir, float strength01)
    {
        if (config == null || _scatter.Count == 0) return;
        float add = Mathf.Max(0f, config.ringScatterBounceScale) * Mathf.Clamp01(strength01) * config.ringScatterMaxDeg;
        if (add <= 0f) return;
        float now = Time.time;
        foreach (var s in _scatter.Values)
            if (now < s.CollectStart) s.Rattle = Mathf.Max(s.Rattle, add * Random.Range(0.6f, 1f));
    }

    /// <summary>Drops the scatter and leaves every ring flat at its in-plane angle.</summary>
    private void ClearScatter()
    {
        foreach (var kv in _scatter)
            if (kv.Key != null && kv.Value.HasFlat) kv.Key.localRotation = kv.Value.Flat;
        _scatter.Clear();
        _scatterPulsing.Clear(); // StopAllCoroutines in ClearGameplayRings kills the pulses without their finally
    }

    // Undo last frame's render tilt before the rotation coroutines resume.
    private void Update()
    {
        if (_scatter.Count == 0) return;
        foreach (var kv in _scatter)
            if (kv.Key != null && kv.Value.HasFlat) kv.Key.localRotation = kv.Value.Flat;
    }

    // Evaluate each ring's script and render tilt × flat. Called from LateUpdate.
    private void TickRingScatter()
    {
        if (_scatter.Count == 0) return;
        float now = Time.time;
        float dt  = Time.deltaTime;

        _scatterRemove.Clear();
        foreach (var kv in _scatter)
        {
            var t = kv.Key;
            var s = kv.Value;
            if (t == null) { _scatterRemove.Add(t); continue; }

            s.Flat    = t.localRotation;
            s.HasFlat = true;

            if (now >= s.Land)
            {
                // Landed: flat, with a click.
                _scatterRemove.Add(t);
                PlayRingLandClick(s.Entry);
                continue;
            }

            s.Rattle *= Mathf.Exp(-ScatterRattleDecay * dt);
            float amp;
            float rate = s.Precess;
            if (now < _scatterBurstEnd)
            {
                float u = Mathf.Clamp01((now - _scatterStart) / Mathf.Max(0.01f, _scatterBurstEnd - _scatterStart));
                amp = s.Peak * EaseOutBack(u);
            }
            else
            {
                float breathe = 1f + ScatterBreatheShare * Mathf.Sin(s.BreathePhase + (now - _scatterStart) * 2.3f);
                float loose   = Mathf.Min(ScatterMaxTiltDeg, s.Peak * breathe + s.Rattle);
                if (now < s.CollectStart) amp = loose;
                else
                {
                    if (s.AmpAtCollect < 0f) s.AmpAtCollect = loose;
                    float u = Mathf.Clamp01((now - s.CollectStart) / Mathf.Max(0.01f, s.Land - s.CollectStart));
                    amp  = s.AmpAtCollect * (1f - EaseInOutCubic(u));
                    rate = s.Precess * Mathf.Lerp(1f, CollectPrecessBoost, u);
                }
            }
            s.Axis += rate * dt;

            float a = s.Axis * Mathf.Deg2Rad;
            var axis = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            s.TiltQ = Quaternion.AngleAxis(amp, axis);
            t.localRotation = s.TiltQ * s.Flat;
        }
        foreach (var t in _scatterRemove) _scatter.Remove(t);
    }

    // A ring snapping back into the record: its ring-complete burst and pulse (no placeholder ripple).
    private void PlayRingLandClick(RingEntry ring)
    {
        if (ring.Root == null || config == null) return;
        SpawnRingCompleteBurst(ring, ring.CurOuter > 0f ? ring.CurOuter : ring.OuterRadius);
        PulseRingOnce(ring);
    }

    // RingCompletePulseRoutine captures the ring's rest scale/colour when it starts, so two at once
    // on the same ring would leave it swollen: one pulse per ring at a time.
    private readonly HashSet<Transform> _scatterPulsing = new();

    private void PulseRingOnce(RingEntry ring)
    {
        if (ring.Root == null) return;
        var tr = ring.Root.transform;
        if (!_scatterPulsing.Add(tr)) return;
        StartCoroutine(PulseRingOnceRoutine(ring, tr));
    }

    private System.Collections.IEnumerator PulseRingOnceRoutine(RingEntry ring, Transform tr)
    {
        try { yield return RingCompletePulseRoutine(ring); }
        finally { _scatterPulsing.Remove(tr); }
    }

    // Particle effects shown while the camera is zoomed in keep their normal on-screen size and
    // spread (their prefabs use Local scaling, so world size is fixed and would swell with the zoom)
    // and are toned down (closeUpParticleAlpha). Call after any startColor is set.
    // <paramref name="clear"/>: drop particles already emitted at the old size (a looping marker).
    private void MatchParticlesToZoom(GameObject go, bool clear = false)
    {
        if (go == null) return;
        float k = CameraViewFactor();
        if (k > 0.999f) return;
        float alpha = config != null ? Mathf.Lerp(Mathf.Clamp01(config.closeUpParticleAlpha), 1f, k) : 1f;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var m = ps.main;
            if (m.startSize3D)
            {
                m.startSizeXMultiplier *= k;
                m.startSizeYMultiplier *= k;
                m.startSizeZMultiplier *= k;
            }
            else m.startSizeMultiplier *= k;
            m.startSpeedMultiplier *= k;
            m.startColor = ScaleAlpha(m.startColor, alpha);

            var shape = ps.shape;
            if (shape.enabled) shape.radius *= k;
            var trails = ps.trails;
            if (trails.enabled) trails.widthOverTrailMultiplier *= k;

            if (clear) ps.Clear(withChildren: false);
        }
    }

    private static ParticleSystem.MinMaxGradient ScaleAlpha(ParticleSystem.MinMaxGradient g, float a)
    {
        switch (g.mode)
        {
            case ParticleSystemGradientMode.Color:
            {
                var c = g.color; c.a *= a; g.color = c; break;
            }
            case ParticleSystemGradientMode.TwoColors:
            {
                var lo = g.colorMin; lo.a *= a; g.colorMin = lo;
                var hi = g.colorMax; hi.a *= a; g.colorMax = hi;
                break;
            }
        }
        return g;
    }

    // How much brightening (beat glow, pulse flash) the record gets at the current zoom.
    private float CloseUpGlowScale()
        => config != null ? Mathf.Lerp(Mathf.Clamp01(config.closeUpGlowScale), 1f, CameraViewFactor()) : 1f;

    /// <summary>The record is whole again: every ring pulses together — its last moment as a record.</summary>
    public void PlayWholePulse()
    {
        if (config == null) return;
        foreach (var e in _gameplayRings)  PulseRingOnce(e);
        foreach (var e in _remainingRings) PulseRingOnce(e);
    }

    private static float EaseOutBack(float u)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = u - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    private static float EaseInOutCubic(float u)
        => u < 0.5f ? 4f * u * u * u : 1f - Mathf.Pow(-2f * u + 2f, 3f) / 2f;
}
