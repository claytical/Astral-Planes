using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── Note bloom (collect close-up: the free record's creation moment) ─────────
// The replayed notes (NoteReplay.cs) leave their timeline flame behind and fly in as crisp star
// seeds, then bloom into their ring: petals of light open from the dent while the contour swells
// out and springs back into the dented shape. Seeds and petals are LineRenderers, drawn like the
// ring lines, so they stay sharp at any zoom (particles turned to smudges up close).
public partial class MotifRingGlyphApplicator
{
    private const float ShedFadeSeconds = 0.2f;
    private const float SwellSeconds    = 0.12f;
    private const float SettleSeconds   = 0.3f;
    private const int   PetalSegments   = 18;

    // ── Shed: the marker's flame stays at its timeline spot and dies down ──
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

    // ── Seed: a bright point with two slowly turning, twinkling rays ──
    private sealed class NoteSeed
    {
        public GameObject   Go;
        public LineRenderer Core, RayA, RayB;
        public Vector3      Position;
        public float        Scale = 1f; // shrinks it into the dent
        public float        Phase;

        public void Tick(float worldSize, float twinkleSpeed)
        {
            if (Go == null) return;
            Phase += Time.deltaTime * twinkleSpeed;
            float s   = worldSize * Scale;
            float tw  = 0.8f + 0.2f * Mathf.Sin(Phase * 2.3f);
            float rot = Phase * 0.6f;

            Core.widthMultiplier = s;
            Core.SetPosition(0, Position + Vector3.left  * s * 0.01f);
            Core.SetPosition(1, Position + Vector3.right * s * 0.01f);

            float len = s * 1.6f * tw;
            var   da  = new Vector3(Mathf.Cos(rot), Mathf.Sin(rot), 0f) * len;
            var   db  = new Vector3(-da.y, da.x, 0f) * 0.75f;
            RayA.widthMultiplier = s * 0.22f;
            RayB.widthMultiplier = s * 0.18f;
            RayA.SetPosition(0, Position - da); RayA.SetPosition(1, Position + da);
            RayB.SetPosition(0, Position - db); RayB.SetPosition(1, Position + db);
        }
    }

    private NoteSeed SpawnNoteSeed(Vector3 world, Color color, RingEntry ring)
    {
        var go = new GameObject("NoteSeed");
        go.transform.SetParent(transform, worldPositionStays: false); // inside the record's spotlight
        float lift  = config != null ? Mathf.Clamp01(config.seedWhiteLift) : 0.45f;
        var   seedC = Color.Lerp(color, Color.white, lift); seedC.a = 1f;
        var   rayC  = seedC; rayC.a = 0.85f;
        var seed = new NoteSeed
        {
            Go       = go,
            Position = world,
            Phase    = Random.value * 10f,
            Core     = MakeSeedLine(go.transform, ring, "Core", seedC, null, 10),
            RayA     = MakeSeedLine(go.transform, ring, "RayA", rayC, RayTaper, 0),
            RayB     = MakeSeedLine(go.transform, ring, "RayB", rayC, RayTaper, 0),
        };
        seed.Tick(SeedWorldSize(), 0f);
        return seed;
    }

    private static readonly AnimationCurve RayTaper = new(
        new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));

    private LineRenderer MakeSeedLine(Transform parent, RingEntry ring, string name, Color c,
                                      AnimationCurve width, int caps)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace   = true;
        lr.positionCount   = 2;
        lr.numCapVertices  = caps;
        lr.widthCurve      = width ?? AnimationCurve.Constant(0f, 1f, 1f);
        lr.startColor      = c;
        lr.endColor        = c;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows  = false;
        StyleLikeContour(lr, ring);
        return lr;
    }

    private static void StyleLikeContour(LineRenderer lr, RingEntry ring)
    {
        if (ring.Contour != null)
        {
            lr.sharedMaterial = ring.Contour.sharedMaterial;
            lr.sortingLayerID = ring.Contour.sortingLayerID;
        }
        else if (ring.Fill != null) lr.sortingLayerID = ring.Fill.sortingLayerID;
        lr.sortingOrder = TravelDotSortingOrder;
    }

    // Constant on screen: a fraction of the current view's half-height.
    private float SeedWorldSize()
    {
        float frac = config != null ? config.seedScreenSize : 0.035f;
        var   z    = CameraZoomDirector.Current;
        float half = z != null && z.ViewHalfHeight > 0f ? z.ViewHalfHeight
                   : Camera.main != null ? Camera.main.orthographicSize : 5f;
        return frac * half;
    }

    private float SeedTwinkleSpeed() => config != null ? config.seedTwinkleSpeed : 3f;

    private static void DestroySeed(NoteSeed seed)
    {
        if (seed?.Go != null) Destroy(seed.Go);
    }

    // ── Bloom: petals of light open from the dent, then fade outward ──
    private IEnumerator BloomAt(RingEntry ring, Vector3 dentDir, float outerR, int petals, float scale)
    {
        if (ring.Root == null || config == null) yield break;
        petals = Mathf.Max(1, petals);
        var root = ring.Root.transform;

        float L      = Mathf.Max(0.01f, config.bloomPetalLength) * outerR * scale;
        float halfW  = Mathf.Clamp(config.bloomPetalHalfWidthDeg, 5f, 80f) * Mathf.Deg2Rad;
        float open   = Mathf.Max(0.05f, config.bloomOpenSeconds);
        float fade   = Mathf.Max(0.05f, config.bloomFadeSeconds);
        float baseA  = Mathf.Atan2(dentDir.y, dentDir.x);
        // Fan the petals outward from the rim: one straight out, the rest splayed either side.
        float fan    = petals == 1 ? 0f : Mathf.Min(Mathf.PI * 0.9f, halfW * 1.6f * (petals - 1));
        Vector3 basePt = dentDir * outerR;

        var lrs   = new LineRenderer[petals];
        var axes  = new float[petals];
        var color = Color.Lerp(ring.BaseColor, Color.white, 0.35f);
        for (int p = 0; p < petals; p++)
        {
            float u = petals == 1 ? 0.5f : p / (float)(petals - 1);
            axes[p] = baseA + Mathf.Lerp(-fan * 0.5f, fan * 0.5f, u);
            var go = new GameObject("BloomPetal");
            go.transform.SetParent(root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace     = false;
            lr.loop              = true;
            lr.positionCount     = PetalSegments;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows    = false;
            StyleLikeContour(lr, ring);
            lrs[p] = lr;
        }

        float total = open + fade;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            if (ring.Root == null) break;
            float len, alpha, drift;
            if (t < open)
            {
                float u = t / open;
                len   = EaseOutBack(Mathf.Clamp01(u));
                alpha = 1f;
                drift = 0f;
            }
            else
            {
                float u = (t - open) / fade;
                len   = 1f + 0.12f * u;
                alpha = 1f - u * u;
                drift = 0.15f * u;
            }
            float width = ring.Contour != null ? ring.Contour.widthMultiplier * 0.8f : 0.02f;
            for (int p = 0; p < petals; p++)
            {
                var lr = lrs[p];
                if (lr == null) continue;
                // Petals sit side-by-side, so the side ones lean less than the centre one is long.
                float side = petals == 1 ? 1f : 1f - 0.25f * Mathf.Abs(axes[p] - baseA) / Mathf.Max(0.01f, fan * 0.5f);
                float pl   = L * len * side;
                var   off  = new Vector3(Mathf.Cos(axes[p]), Mathf.Sin(axes[p]), 0f) * (drift * L);
                for (int i = 0; i < PetalSegments; i++)
                {
                    float th = Mathf.Lerp(-halfW, halfW, i / (float)(PetalSegments - 1));
                    float r  = pl * Mathf.Cos(th * Mathf.PI / (2f * halfW));
                    float a  = axes[p] + th;
                    lr.SetPosition(i, basePt + off + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r);
                }
                lr.widthMultiplier = width;
                var c = color; c.a *= alpha;
                lr.startColor = c; lr.endColor = c;
            }
            yield return null;
        }
        foreach (var lr in lrs) if (lr != null) Destroy(lr.gameObject);
    }

    // ── Contour: swell out around the dent, then spring into the dented shape ──
    private void StartSwellThenSettle(RingEntry ring, List<Vector2> target, Vector3 dentDir, float outerR)
    {
        if (ring.Contour == null || target == null) return;
        var key = ring.Root.transform;
        if (_replayTweens.TryGetValue(key, out var running) && running != null) StopCoroutine(running);
        if (ring.Contour.positionCount != target.Count)
        {
            ApplyContourPoints(ring.Contour, target);
            _replayTweens.Remove(key);
            return;
        }
        _replayTweens[key] = StartCoroutine(SwellThenSettle(ring.Contour, target, dentDir, outerR));
    }

    private IEnumerator SwellThenSettle(LineRenderer lr, List<Vector2> target, Vector3 dentDir, float outerR)
    {
        if (lr == null || target == null || lr.positionCount != target.Count) yield break;
        int n = target.Count;
        var from = new Vector2[n];
        for (int i = 0; i < n; i++) { var p = lr.GetPosition(i); from[i] = new Vector2(p.x, p.y); }

        float swellAmt = (config != null ? config.bloomSwellFraction : 0.06f) * outerR;
        float spread   = Mathf.Max(1f, config != null ? config.bloomSwellSpreadDeg : 35f) * Mathf.Deg2Rad;
        float dentA    = Mathf.Atan2(dentDir.y, dentDir.x);
        var swollen = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            var   q  = target[i];
            float m  = q.magnitude;
            if (m < 1e-5f) { swollen[i] = q; continue; }
            float d  = Mathf.DeltaAngle(Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg, dentA * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float w  = Mathf.Exp(-(d * d) / (2f * spread * spread * 0.25f));
            swollen[i] = q + q / m * (swellAmt * w);
        }

        for (float t = 0f; t < SwellSeconds; t += Time.deltaTime)
        {
            if (lr == null || lr.positionCount != n) yield break;
            float u = t / SwellSeconds; u = 1f - (1f - u) * (1f - u);
            for (int i = 0; i < n; i++) { var p = Vector2.Lerp(from[i], swollen[i], u); lr.SetPosition(i, new Vector3(p.x, p.y, 0f)); }
            yield return null;
        }
        for (float t = 0f; t < SettleSeconds; t += Time.deltaTime)
        {
            if (lr == null || lr.positionCount != n) yield break;
            float u = EaseOutBack(Mathf.Clamp01(t / SettleSeconds));
            for (int i = 0; i < n; i++) { var p = Vector2.LerpUnclamped(swollen[i], target[i], u); lr.SetPosition(i, new Vector3(p.x, p.y, 0f)); }
            yield return null;
        }
        if (lr != null && lr.positionCount == n) ApplyContourPoints(lr, target);
    }
}
