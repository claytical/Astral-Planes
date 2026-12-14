using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── Timeline fountains (collect close-up: the timeline's notes light up the screen) ─
// End of transmission: the timeline releases the signal it stored. The wave has already let go
// (it fades on the hit, NoteVisualizer.FadeOutWavesOnCollect). During the close-up's spiral shot
// (RecordRecoveryCoordinator.RecordExitRoutine), every committed note comes back as a dense, opaque
// solid dot (VisualNoteMarker.ShowFountainDot): it rises from below the screen into its place
// (pinned hidden by NoteVisualizer.TakeLoopMarkersForReplay), starting large, then squeezes down to
// nothing as it fires, as if pressing out the sparks it streams up the screen and the shells that
// burst near the top. Rises sweep in step order; each dot fires as the transport's playhead passes
// its step on the timeline (NoteVisualizer.TimelineFraction01, DrumTrack.Clock). The display fills
// the screen, then clears, and only then do the rings collect (the caller reschedules the collect to the returned clear time). Nothing flies to the rings: they keep
// their gameplay dents.
//
// The timeline is a Screen Space - Camera canvas, so the zoom's dim (Foreground order 6) covers it.
// The markers and the sparks are lifted to Foreground order 9 (above the dim and the spotlight, 8).
// The sparks come from two shared ParticleSystems parented to that canvas (Local simulation,
// Hierarchy scaling): fast streams with strong gravity, and slow drag-y bursts. Both follow the
// camera and keep their on-screen size through the zoom. Units are the canvas's own: H = its height.
public partial class MotifRingGlyphApplicator
{
    // The timeline's markers already celebrated in the collect close-up, so the spin-off doesn't
    // send them after the record (SpinOff.cs).
    private bool _markersSentEarly;

    private const string FountainSortingLayer = "Foreground";
    private const int    FountainSortingOrder = 9;   // sparks
    private const int    FountainDotOrder     = 10;  // dots over their sparks: the jets leave from under the rim
    private const float  ShedFadeSeconds      = 0.35f;
    private const float  StreamStreak         = 4f;    // stream spark length × its size (Stretch render)

    private ParticleSystem _streamPs, _burstPs;
    private Material       _fountainMat;

    /// <summary>
    /// Each committed note's timeline marker becomes a fountain, in step order, across
    /// <paramref name="window"/> seconds after <paramref name="startDelay"/> (quantised to 16ths of
    /// the scatter beat). Takes ownership of <paramref name="markers"/> (keyed by track, step); every
    /// marker is shed after its fountain. Returns the Time.time at which the display has cleared.
    /// </summary>
    public float CelebrateTimelineNotes(Dictionary<(InstrumentTrack, int), Transform> markers,
                                        float startDelay, float window)
    {
        float now = Time.time;
        _markersSentEarly = true;
        if (markers == null || markers.Count == 0 || config == null)
        {
            if (markers != null) foreach (var m in markers.Values) if (m != null) Destroy(m.gameObject);
            return now;
        }

        var entries = new List<(InstrumentTrack track, int step, Transform marker)>();
        int maxStep = 0;
        foreach (var kv in markers)
        {
            if (kv.Value == null) continue;
            entries.Add((kv.Key.Item1, kv.Key.Item2, kv.Value));
            if (kv.Key.Item2 > maxStep) maxStep = kv.Key.Item2;
        }
        if (entries.Count == 0) return now;
        entries.Sort((a, b) => a.step.CompareTo(b.step));

        var canvas = entries[0].marker.GetComponentInParent<Canvas>();
        var host   = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (host == null)
        {
            foreach (var e in entries) ShedMarker(e.marker);
            return now;
        }
        float H = Mathf.Max(1f, host.rect.height);
        DestroyTimelineFountains();
        _streamPs = BuildFountainSystem(host, "TimelineFountainStreams", GameCfg.fountainGravity * H, 0f, StreamStreak);
        _burstPs  = BuildFountainSystem(host, "TimelineFountainBursts",  GameCfg.fountainBurstGravity * H,
                                        GameCfg.fountainBurstDrag, 1.5f);

        float span      = Mathf.Max(0.1f, window);
        float loopSteps = maxStep + 1f;
        float sixteenth = Mathf.Max(0.02f, ScatterBeatSeconds * 0.25f);
        float rise      = Mathf.Max(0.05f, GameCfg.fountainRiseSeconds);
        float stagger   = Mathf.Max(0f, GameCfg.fountainRiseStaggerSeconds);
        float riseFrom  = Mathf.Max(0f, startDelay);
        // Every dot has landed before the first one fires.
        float delay     = riseFrom + stagger + rise;
        float last      = now;
        var   viz       = entries[0].track != null && entries[0].track.controller != null ? entries[0].track.controller.noteVisualizer : null;
        float dotScale  = viz != null ? viz.WaveDotScale : 1f;

        // Fire on the playhead: each note goes off on the transport's next pass over its step on the
        // timeline (same clock and step → timeline mapping as the NoteVisualizer), once every dot has
        // landed. No clock → the old private sweep across `window`, on the 16th grid.
        double dspNow   = AudioSettings.dspTime;
        var    drum     = Drum;
        bool   onClock  = viz != null && drum != null && drum.IsTransportRunning && drum.Clock.IsValid;
        var    clk      = onClock ? drum.Clock : default;
        double earliestDsp = dspNow + delay;

        foreach (var (track, step, marker) in entries)
        {
            double fireDsp;
            if (onClock)
            {
                double L = clk.LeaderLoopSec;
                double t = clk.AnchorDsp + viz.TimelineFraction01(track, step) * L;
                double k = System.Math.Ceiling((earliestDsp - t) / L);
                fireDsp  = t + System.Math.Max(0.0, k) * L;
                if (fireDsp < earliestDsp) fireDsp += L; // float edge
            }
            else
            {
                float rel = delay + step / loopSteps * span;
                rel = Mathf.Max(delay, Mathf.Round(rel / sixteenth) * sixteenth);
                fireDsp = dspNow + rel;
            }
            last = Mathf.Max(last, now + (float)(fireDsp - dspNow));
            LiftAboveDim(marker);
            float riseAt = now + riseFrom + step / loopSteps * stagger;
            Color c = track != null ? track.DisplayColor : MarkerColor(marker);
            StartCoroutine(FountainRoutine(marker, host, c, dotScale, riseAt, rise, fireDsp));
        }

        // Clear: the last stream ends, its highest shell reaches the top, and its burst dies away.
        float maxRise = Mathf.Sqrt(2f * Mathf.Max(0.2f, GameCfg.fountainReachMax) / Mathf.Max(0.05f, GameCfg.fountainGravity));
        float clearAt = last + GameCfg.fountainStreamSeconds + maxRise + GameCfg.fountainBurstLifetime;
        var streamGo = _streamPs.gameObject; var burstGo = _burstPs.gameObject;
        Destroy(streamGo, clearAt - now + 1f);
        Destroy(burstGo,  clearAt - now + 1f);
        return clearAt;
    }

    /// <summary>Removes the close-up's fountain sparks at once (reset, spin-off).</summary>
    public void DestroyTimelineFountains()
    {
        if (_streamPs != null) Destroy(_streamPs.gameObject);
        if (_burstPs  != null) Destroy(_burstPs.gameObject);
        _streamPs = null; _burstPs = null;
    }

    private IEnumerator FountainRoutine(Transform marker, RectTransform host, Color color, float dotScale,
                                        float riseAt, float riseSeconds, double atDsp)
    {
        while (Time.time < riseAt)
        {
            if (marker == null) yield break;
            yield return null;
        }
        if (marker == null || host == null) yield break;

        // ── Rise: an opaque dot comes up from below the screen into its place, starting large ──
        Vector3 s0     = marker.localScale;
        Vector3 sBig   = s0 * Mathf.Max(1f, GameCfg.fountainBaseScale);
        Vector3 target = marker.localPosition;
        Vector3 from   = BelowScreen(marker, host, target);
        marker.localPosition = from;
        marker.localScale    = sBig;
        if (marker.TryGetComponent<VisualNoteMarker>(out var vnm)) vnm.ShowFountainDot(color, dotScale);

        // easeOutBack; c1 ≈ 17 × overshoot gives about that fraction of the rise as overshoot.
        float c1 = Mathf.Max(0f, GameCfg.fountainRiseOvershoot) * 17f;
        float c3 = c1 + 1f;
        for (float t = 0f; t < riseSeconds; t += Time.deltaTime)
        {
            if (marker == null) yield break;
            float u = Mathf.Clamp01(t / riseSeconds) - 1f;
            float k = 1f + c3 * u * u * u + c1 * u * u;
            marker.localPosition = Vector3.LerpUnclamped(from, target, k);
            yield return null;
        }
        if (marker == null) yield break;
        marker.localPosition = target;

        // Fire on the audio clock, so frame timing can't push it off the step.
        while (AudioSettings.dspTime < atDsp)
        {
            if (marker == null) yield break;
            yield return null;
        }
        if (marker == null || host == null) yield break;

        // ── Squeeze: the dot presses its sparks out and shrinks to nothing ──
        float H      = Mathf.Max(1f, host.rect.height);
        float g      = GameCfg.fountainGravity * H;
        float stream = Mathf.Max(0.05f, GameCfg.fountainStreamSeconds);
        float cone   = GameCfg.fountainConeDeg * Mathf.Deg2Rad;
        float rate   = Mathf.Max(1f, GameCfg.fountainStreamRate);
        float ease   = Mathf.Max(0.1f, GameCfg.fountainSqueezeEase);
        int   shells = Mathf.Max(0, GameCfg.fountainShellsPerNote);
        var   shellAt = new float[shells];
        for (int k = 0; k < shells; k++) shellAt[k] = stream * (k + Random.Range(0.1f, 0.8f)) / shells;
        int   nextShell = 0;
        float carry     = 0f;

        for (float t = 0f; t < stream; t += Time.deltaTime)
        {
            if (marker == null || host == null || _streamPs == null) break;

            marker.localScale = sBig * (1f - Mathf.Pow(Mathf.Clamp01(t / stream), ease));

            Vector3 mouth = host.InverseTransformPoint(marker.position);
            float   room  = Mathf.Max(H * 0.1f, host.rect.yMax - mouth.y); // distance to the screen's top

            // Stream: a steady jet of sparks, each rising most of the way up and fading at its peak.
            carry += rate * Time.deltaTime;
            for (; carry >= 1f; carry -= 1f)
            {
                float reach = Random.Range(GameCfg.fountainReachMin, Mathf.Max(GameCfg.fountainReachMin, GameCfg.fountainReachMax));
                float v     = Mathf.Sqrt(2f * g * room * reach);
                float a     = Random.Range(-cone, cone);
                var   vel   = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * v;
                float life  = v / g * Random.Range(0.9f, 1.15f);
                EmitFromMouth(mouth, vel, SparkColor(color), GameCfg.fountainSparkSize * H * Random.Range(0.7f, 1.2f), life);
            }

            // Shells: a bright spark rides the jet to near the top and bursts there.
            while (nextShell < shells && t >= shellAt[nextShell])
            {
                float reach = Mathf.Lerp(GameCfg.fountainReachMin, GameCfg.fountainReachMax, Random.Range(0.6f, 1f));
                StartCoroutine(ShellRoutine(mouth, room * reach, g, H, color, cone));
                nextShell++;
            }
            yield return null;
        }

        // Emptied: gone (the sparks live on their own systems).
        if (marker != null) Destroy(marker.gameObject);
    }

    // Same x as the marker, just below the bottom of the canvas (the screen), in the marker's parent space.
    private static Vector3 BelowScreen(Transform marker, RectTransform host, Vector3 localTarget)
    {
        Vector3 hp = host.InverseTransformPoint(marker.position);
        float   margin = Mathf.Max(1f, host.rect.height) * 0.08f;
        hp.y = host.rect.yMin - margin;
        Vector3 world = host.TransformPoint(hp);
        return marker.parent != null ? marker.parent.InverseTransformPoint(world) : world;
    }

    private IEnumerator ShellRoutine(Vector3 mouth, float height, float g, float H, Color color, float cone)
    {
        if (_streamPs == null) yield break;
        float v   = Mathf.Sqrt(2f * g * height);
        float a   = Random.Range(-cone, cone);
        var   vel = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * v;
        float rise = v / g;
        var   head = Color.Lerp(color, Color.white, 0.6f);
        EmitFromMouth(mouth, vel, head, GameCfg.fountainSparkSize * H * 1.6f, rise);

        yield return new WaitForSeconds(rise);
        if (_burstPs == null) yield break;
        // Where a spark launched at vel is at its peak (constant pull, no drag on the stream).
        Vector3 apex  = mouth + new Vector3(vel.x * rise, height, 0f);
        int     n     = Mathf.Max(1, GameCfg.fountainBurstCount);
        float   speed = GameCfg.fountainBurstSpeed * H;
        float   size  = GameCfg.fountainBurstSparkSize * H;
        float   life  = GameCfg.fountainBurstLifetime;
        float   spin  = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < n; i++)
        {
            float th = spin + i / (float)n * Mathf.PI * 2f + Random.Range(-0.08f, 0.08f);
            var   d  = new Vector3(Mathf.Cos(th), Mathf.Sin(th), 0f);
            Emit(_burstPs, apex, d * speed * Random.Range(0.75f, 1.05f), SparkColor(color),
                 size * Random.Range(0.7f, 1.2f), life * Random.Range(0.75f, 1.05f));
        }
    }

    // A stretched spark is centred on its position, so a spark emitted at the mouth would trail
    // half its length below the dot. Start it half a length along its flight: the tail sits on the
    // dot's centre and the jet leaves the dot itself.
    private void EmitFromMouth(Vector3 mouth, Vector3 vel, Color c, float size, float life)
    {
        Vector3 dir = vel.sqrMagnitude > 1e-6f ? vel.normalized : Vector3.up;
        Emit(_streamPs, mouth + dir * (size * StreamStreak * 0.5f), vel, c, size, life);
    }

    private static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, Color c, float size, float life)
    {
        if (ps == null) return;
        var ep = new ParticleSystem.EmitParams
        {
            position      = pos,
            velocity      = vel,
            startColor    = c,
            startSize     = size,
            startLifetime = life,
        };
        ps.Emit(ep, 1);
    }

    // Role colour with a random hue shift; a few sparks lifted toward white.
    private Color SparkColor(Color baseColor)
    {
        Color.RGBToHSV(baseColor, out float h, out float s, out float v);
        float j = GameCfg.fountainHueJitter;
        h = Mathf.Repeat(h + Random.Range(-j, j), 1f);
        s = Mathf.Clamp01(s * Random.Range(0.85f, 1.1f));
        v = Mathf.Clamp01(Mathf.Max(v, 0.7f) * Random.Range(0.95f, 1.15f));
        var c = Color.HSVToRGB(h, s, v);
        if (Random.value < 0.2f) c = Color.Lerp(c, Color.white, 0.6f);
        c.a = 1f;
        return c;
    }

    private static Color MarkerColor(Transform marker)
    {
        var sr = marker != null ? marker.GetComponentInChildren<SpriteRenderer>(true) : null;
        return sr != null ? sr.color : Color.white;
    }

    // Draw the marker above the zoom's dim and over its own sparks.
    private static void LiftAboveDim(Transform marker)
    {
        if (marker == null) return;
        foreach (var r in marker.GetComponentsInChildren<Renderer>(true))
        {
            r.sortingLayerName = FountainSortingLayer;
            r.sortingOrder     = FountainDotOrder;
        }
    }

    private ParticleSystem BuildFountainSystem(RectTransform host, string name, float gravity, float drag,
                                               float streak)
    {
        var go = new GameObject(name);
        go.layer = host.gameObject.layer;
        go.transform.SetParent(host, worldPositionStays: false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale    = Vector3.one;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake     = false;
        main.loop            = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode     = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles    = 8000;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        // Gravity in canvas units, so the arc scales with the canvas.
        var force = ps.forceOverLifetime;
        force.enabled = true;
        force.space   = ParticleSystemSimulationSpace.Local;
        force.x = new ParticleSystem.MinMaxCurve(0f);
        force.y = new ParticleSystem.MinMaxCurve(-gravity);
        force.z = new ParticleSystem.MinMaxCurve(0f);

        if (drag > 0f)
        {
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen  = drag;
            limit.limit   = new ParticleSystem.MinMaxCurve(1e6f);
        }

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size    = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0.3f)));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode       = ParticleSystemRenderMode.Stretch;
        r.lengthScale      = streak;
        r.velocityScale    = 0f;
        r.sharedMaterial   = FountainMaterial();
        r.sortingLayerName = FountainSortingLayer;
        r.sortingOrder     = FountainSortingOrder;

        ps.Play();
        return ps;
    }

    // Spark look: borrow the note firework's material; else a plain sprite material.
    private Material FountainMaterial()
    {
        if (_fountainMat != null) return _fountainMat;
        if (notePlaybackFireworkPrefab != null)
        {
            var pr = notePlaybackFireworkPrefab.GetComponentInChildren<ParticleSystemRenderer>(true);
            if (pr != null && pr.sharedMaterial != null) return _fountainMat = pr.sharedMaterial;
        }
        var sh = Shader.Find("Sprites/Default");
        return _fountainMat = sh != null ? new Material(sh) { hideFlags = HideFlags.HideAndDontSave } : null;
    }

    // ── Shed: the marker stays at its timeline spot and dies down ──
    private void ShedMarker(Transform marker)
    {
        if (marker == null) return;
        foreach (var ps in marker.GetComponentsInChildren<ParticleSystem>(true))
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(ShedRoutine(marker));
    }

    private IEnumerator ShedRoutine(Transform marker)
    {
        var srs = marker.GetComponentsInChildren<SpriteRenderer>(true);
        var a0  = new float[srs.Length];
        for (int i = 0; i < srs.Length; i++) a0[i] = srs[i] != null ? srs[i].color.a : 0f;
        for (float t = 0f; t < ShedFadeSeconds; t += Time.deltaTime)
        {
            if (marker == null) yield break;
            float k = 1f - t / ShedFadeSeconds;
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] == null) continue;
                var c = srs[i].color; c.a = a0[i] * k; srs[i].color = c;
            }
            yield return null;
        }
        for (int i = 0; i < srs.Length; i++) if (srs[i] != null) srs[i].enabled = false;
        // Let the last flame particles burn out before the marker goes.
        float wait = 0f;
        foreach (var ps in marker.GetComponentsInChildren<ParticleSystem>(true))
            wait = Mathf.Max(wait, ps.main.startLifetime.constantMax);
        yield return new WaitForSeconds(Mathf.Min(wait, 1.5f));
        if (marker != null) Destroy(marker.gameObject);
    }

    // Current camera view height relative to home (1 = not zoomed).
    private static float CameraViewFactor()
    {
        var z = CameraZoomDirector.Current;
        if (z == null || !z.HasHome || z.HomeHalfHeight <= 0f) return 1f;
        return Mathf.Clamp(z.ViewHalfHeight / z.HomeHalfHeight, 0.05f, 1f);
    }
}
