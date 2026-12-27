using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── Record lanes (collect close-up: the timeline's notes lay the road the record rides away on) ─
// End of transmission: the timeline releases the signal it stored. The wave has already let go
// (it fades on the hit, NoteVisualizer.FadeOutWavesOnCollect). During the close-up's spiral shot
// (RecordRecoveryCoordinator.RecordExitRoutine), every committed note comes back as a dense, opaque
// solid dot (VisualNoteMarker.ShowFountainDot): it rises from below the screen into its place
// (pinned hidden by NoteVisualizer.TakeLoopMarkersForReplay). Rises sweep in step order. Each dot
// waits for the transport's playhead to pass its step on the timeline (NoteVisualizer.TimelineFraction01,
// DrumTrack.Clock), then smears into its lane: a streak in the motif exit-road look that shoots from
// the dot up to the record's vanishing point (RecordLaneField). The road builds over one loop pass;
// the rings collect once it is laid (the caller reschedules the collect to the returned time). The
// lanes hold, flashing on each later pass of their step, until the record escapes along them
// (SpinOff.cs: the tails follow it up, and it locks into the tilted slot waiting at the vanishing point).
//
// The timeline is a Screen Space - Camera canvas, so the zoom's dim (Foreground order 6) covers it.
// The dots are lifted to Foreground order 10; the lanes sort at 7, under the record's spotlight (8).
public partial class MotifRingGlyphApplicator
{
    // The timeline's markers already went into the collect close-up's lanes, so the spin-off
    // doesn't send them after the record (SpinOff.cs).
    private bool _markersSentEarly;

    private const string LaneDotSortingLayer = "Foreground";
    private const int    LaneDotOrder        = 10;
    private const float  ShedFadeSeconds     = 0.35f;
    private const float  SmearStretch        = 3f;    // how long the dot pulls out, × its size

    private RecordLaneField _recordLanes;
    private float           _laneVanishLift;
    // One glowing-orb texture per role colour (PathExitParticleBuilder.BuildOrbTexture); kept for
    // the applicator's life (a handful of colours), destroyed in OnDestroy.
    private readonly Dictionary<Color32, Texture2D> _laneOrbTextures = new();

    /// <summary>
    /// Each committed note's timeline marker becomes a lane, in step order: the dots rise in after
    /// <paramref name="startDelay"/>, and each smears into its lane on the transport's next pass over
    /// its step (no clock: across <paramref name="window"/> seconds, quantised to 16ths of the scatter
    /// beat). The lanes converge <paramref name="vanishLift"/> world units above the record (clamped to
    /// the play area, as the escape's horizon is). Takes ownership of <paramref name="markers"/>
    /// (keyed by track, step). Returns the Time.time at which the road is laid.
    /// </summary>
    public float LayRecordLanes(Dictionary<(InstrumentTrack, int), Transform> markers,
                                float startDelay, float window, float vanishLift)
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

        DestroyRecordLanes();
        _laneVanishLift = Mathf.Max(0f, vanishLift);
        _recordLanes    = RecordLaneField.Create(GameCfg, LaneVanishPoint, gameObject.layer);
        // The record rides on top of its lanes: a solid face (no lane colour through it), a shadow
        // on the lanes beneath it, and the lanes' glow on its rim.
        SetRecordFaceSolid(true);
        {
            Vector4 sum = Vector4.zero;
            int     n   = 0;
            foreach (var (track, _, _) in entries)
                if (track != null) { Color c = track.DisplayColor; sum += new Vector4(c.r, c.g, c.b, 1f); n++; }
            Color avg = n > 0 ? new Color(sum.x / n, sum.y / n, sum.z / n, 1f) : Color.white;
            Color rim = Color.Lerp(avg, Color.white, Mathf.Clamp01(GameCfg.laneRimWhite));
            _recordLanes.SetCaster(transform, StackOuterLocal(_gameplayRings.Count + _remainingRings.Count),
                                   lineMaterial, config.lineWidth, rim);
            // The slot it will land in, already lying at the angle it arrives at.
            PlaceLaneSlot(_fitScale.sqrMagnitude > 0.0001f ? _fitScale : transform.localScale);
            // Every band gets its own bevel (lit outer edge, shaded inner edge): gameplay rings,
            // then the grey placeholders outside them.
            AddRingLights(_gameplayRings);
            AddRingLights(_remainingRings);
        }

        float span      = Mathf.Max(0.1f, window);
        float loopSteps = maxStep + 1f;
        float sixteenth = Mathf.Max(0.02f, ScatterBeatSeconds * 0.25f);
        float rise      = Mathf.Max(0.05f, GameCfg.laneRiseSeconds);
        float stagger   = Mathf.Max(0f, GameCfg.laneRiseStaggerSeconds);
        float riseFrom  = Mathf.Max(0f, startDelay);
        // Every dot has landed before the first one smears.
        float delay     = riseFrom + stagger + rise;
        float last      = now;
        var   viz       = entries[0].track != null && entries[0].track.controller != null ? entries[0].track.controller.noteVisualizer : null;
        float dotScale  = viz != null ? viz.WaveDotScale : 1f;

        // Fire on the playhead: each note smears on the transport's next pass over its step on the
        // timeline (same clock and step → timeline mapping as the NoteVisualizer), once every dot has
        // landed. No clock → a private sweep across `window`, on the 16th grid, and no re-flashes.
        double dspNow   = AudioSettings.dspTime;
        var    drum     = Drum;
        bool   onClock  = viz != null && drum != null && drum.IsTransportRunning && drum.Clock.IsValid;
        var    clk      = onClock ? drum.Clock : default;
        double loopSec  = onClock ? clk.LeaderLoopSec : 0.0;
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
            StartCoroutine(LaneDotRoutine(marker, host, c, dotScale, riseAt, rise, fireDsp, loopSec));
        }

        return last + Mathf.Max(0.05f, GameCfg.laneGrowSeconds) + Mathf.Max(0f, GameCfg.laneSettleSeconds);
    }

    private Texture2D LaneOrbTexture(Color color)
    {
        Color32 key = color;
        key.a = 255;
        if (_laneOrbTextures.TryGetValue(key, out var tex) && tex != null) return tex;
        tex = PathExitParticleBuilder.BuildOrbTexture(color, PathExitLookConfig.OrDefault(null, this));
        _laneOrbTextures[key] = tex;
        return tex;
    }

    private void DestroyLaneOrbTextures()
    {
        foreach (var t in _laneOrbTextures.Values) if (t != null) Destroy(t);
        _laneOrbTextures.Clear();
    }

    // One bevel per ring band; the band is [outer − ringThickness, outer] (CurOuter while a slot is swapped).
    private void AddRingLights(List<RingEntry> rings)
    {
        if (_recordLanes == null || config == null) return;
        foreach (var e in rings)
        {
            if (e.Root == null) continue;
            float outer = e.CurOuter > 0f ? e.CurOuter : e.OuterRadius;
            if (outer <= 0f) continue;
            _recordLanes.AddRingLight(e.Root.transform, Mathf.Max(0f, outer - config.ringThickness), outer);
        }
    }

    // The slot at the vanishing point: the record's outline as it lands (RunSpinRollScale), at its
    // final tilt and laneSlotRecordShare of <paramref name="recordScale"/> (its local scale as it leaves).
    private void PlaceLaneSlot(Vector3 recordScale)
    {
        if (_recordLanes == null || config == null) return;
        float outer  = StackOuterLocal(_gameplayRings.Count + _remainingRings.Count) + config.lineWidth * 0.5f;
        var   parent = transform.parent;
        float scale  = Mathf.Abs(recordScale.x) * (parent != null ? Mathf.Abs(parent.lossyScale.x) : 1f);
        var   tilt   = Quaternion.Euler(GameCfg.tiltXDegrees, 0f, 0f);
        _recordLanes.SetSlot(parent != null ? parent.rotation * tilt : tilt,
                             outer * scale * GameCfg.laneSlotRecordShare);
    }

    /// <summary>Removes the close-up's lanes at once (reset, or the escape didn't use them).</summary>
    public void DestroyRecordLanes()
    {
        if (_recordLanes != null) Destroy(_recordLanes.gameObject);
        _recordLanes = null;
    }

    // Where the lanes converge before the escape: above where the record is (or will stop, while
    // it slides), clamped as the escape's own horizon is (SpinOff.cs ResolveHorizon).
    private Vector3 LaneVanishPoint()
    {
        Vector3 anchor = _knockActive ? (Vector3)KnockRestEstimate : transform.position;
        anchor.z = transform.position.z;
        return ResolveHorizon(anchor, anchor + Vector3.up * _laneVanishLift);
    }

    private IEnumerator LaneDotRoutine(Transform marker, RectTransform host, Color color, float dotScale,
                                       float riseAt, float riseSeconds, double atDsp, double loopSec)
    {
        while (Time.time < riseAt)
        {
            if (marker == null) yield break;
            yield return null;
        }
        if (marker == null || host == null) yield break;

        // ── Rise: an opaque dot comes up from below the screen into its place, starting large ──
        Vector3 s0     = marker.localScale;
        Vector3 sBig   = s0 * Mathf.Max(1f, GameCfg.laneDotScale);
        Vector3 target = marker.localPosition;
        Vector3 from   = BelowScreen(marker, host, target);
        marker.localPosition = from;
        marker.localScale    = sBig;
        // A soft glowing orb, no rim: the lane's own glow, about to turn into it.
        if (marker.TryGetComponent<VisualNoteMarker>(out var vnm)) vnm.ShowGlowOrb(LaneOrbTexture(color), dotScale);

        // easeOutBack; c1 ≈ 17 × overshoot gives about that fraction of the rise as overshoot.
        float c1 = Mathf.Max(0f, GameCfg.laneRiseOvershoot) * 17f;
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

        // Smear on the audio clock, so frame timing can't push it off the step.
        while (AudioSettings.dspTime < atDsp)
        {
            if (marker == null) yield break;
            yield return null;
        }
        if (marker == null) yield break;

        // ── Smear: the lane shoots out of the dot; the dot pulls out toward the horizon and thins ──
        var cam = Camera.main;
        if (_recordLanes != null && cam != null)
        {
            Vector3 vp = cam.WorldToViewportPoint(marker.position);
            _recordLanes.AddLane(new Vector2(vp.x, vp.y), color, atDsp, loopSec);
        }

        // Tip back, then stretch: over the first share of the smear the dot's length along the lane
        // squashes to cos(tip-back) (a disc tilting away, seen as an ellipse); then it pulls out
        // toward the vanishing point while narrowing toward the lane's base width, fading as the
        // lane takes over.
        var   srs   = marker.GetComponentsInChildren<SpriteRenderer>(true);
        var   a0    = new float[srs.Length];
        for (int i = 0; i < srs.Length; i++) a0[i] = srs[i] != null ? srs[i].color.a : 0f;
        float smear = Mathf.Max(0.05f, GameCfg.laneGrowSeconds);
        float tipK  = Mathf.Cos(Mathf.Clamp(GameCfg.laneDotTipBackDeg, 0f, 85f) * Mathf.Deg2Rad);
        const float TipShare = 0.3f;
        // Narrow toward the lane's base width (× view height), as a share of the dot's on-screen size.
        float dotW  = marker.GetComponentInChildren<SpriteRenderer>() is { } dsr ? dsr.bounds.size.x : 0f;
        float laneW = cam != null && cam.orthographic ? GameCfg.laneBaseWidth * 2f * cam.orthographicSize : 0f;
        float thin  = dotW > 1e-4f && laneW > 0f ? Mathf.Clamp(laneW / dotW, 0.15f, 1f) : 0.35f;
        Quaternion r0 = marker.rotation;
        for (float t = 0f; t < smear; t += Time.deltaTime)
        {
            if (marker == null) yield break;
            float u = Mathf.Clamp01(t / smear);
            // Point the dot's long axis at the vanishing point (the canvas faces the camera, so
            // world x/y is screen x/y).
            if (_recordLanes != null)
            {
                Vector3 dir = _recordLanes.VanishPoint - marker.position;
                dir.z = 0f;
                if (dir.sqrMagnitude > 1e-6f)
                    marker.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized) * r0;
            }
            float sx, sy;
            if (u < TipShare)
            {
                float e = Mathf.SmoothStep(0f, 1f, u / TipShare);
                sx = 1f;
                sy = Mathf.Lerp(1f, tipK, e);
            }
            else
            {
                float v = (u - TipShare) / (1f - TipShare);
                float e = 1f - (1f - v) * (1f - v);
                sx = Mathf.Lerp(1f, thin, e);
                sy = Mathf.Lerp(tipK, SmearStretch, e);
            }
            marker.localScale = new Vector3(sBig.x * sx, sBig.y * sy, sBig.z);
            float fade = u < TipShare ? 1f : 1f - Mathf.Pow((u - TipShare) / (1f - TipShare), 2f);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] == null) continue;
                var c = srs[i].color; c.a = a0[i] * fade; srs[i].color = c;
            }
            yield return null;
        }

        // Emptied into its lane: gone.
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

    private static Color MarkerColor(Transform marker)
    {
        var sr = marker != null ? marker.GetComponentInChildren<SpriteRenderer>(true) : null;
        return sr != null ? sr.color : Color.white;
    }

    // Draw the marker above the zoom's dim.
    private static void LiftAboveDim(Transform marker)
    {
        if (marker == null) return;
        foreach (var r in marker.GetComponentsInChildren<Renderer>(true))
        {
            r.sortingLayerName = LaneDotSortingLayer;
            r.sortingOrder     = LaneDotOrder;
        }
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
