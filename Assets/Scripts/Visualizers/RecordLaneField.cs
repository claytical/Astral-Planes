using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The collect close-up's record lanes (MotifRingGlyphApplicator.RecordLanes.cs): one streak per
/// committed note, from the note's place on the timeline up to the record's vanishing point, in
/// the motif exit-road look (PathExitParticleBuilder.BuildLaneTexture). Each lane shoots up when
/// its step plays, then holds; it flashes again each later pass of its step. When the record
/// escapes it rides them: the tails follow it up (SetRide) and it lands in a slot at the vanishing
/// point, a glow and rim lying at the record's final tilt (SetSlot, Lock). They leave together
/// (SetSlotOut) and the field destroys itself. Collapse drains whatever is left if the escape is cut short.
///
/// Like an exit road (PathExitPortal / PathExitParticleBuilder), each lane has feathered sides that
/// ripple with a wave travelling toward its far end plus a fine hum, streamers racing up it, and
/// stray motes drifting off its sides. The road's ripple amplitude, edge feather and stray jitter
/// come from PathExitLookConfig; counts, speeds and sizes are lane-relative (InGameRingGlyphConfig).
///
/// A lane's base is fixed on screen (the timeline is a camera-space canvas) and its tip is a world
/// point, so both ends are re-resolved every frame after the camera has moved
/// (CameraZoomDirector runs at 32000). For the same reason the streamers and strays are simulated
/// in lane space (t along, s across; ±1 = the edges) rather than as world ParticleSystems, which
/// would slide off the lanes during the zoom. Width is × the camera's view height, so the taper
/// holds through the zoom. Sorts at Foreground 7: above the zoom's dim (6), under the record's
/// spotlight (8); the particles sit a hair nearer the camera so they draw over the lanes, and the
/// record's shadow nearer still. Lanes fire both ways from their dot: the back end runs off the
/// screen edge behind it, widening toward the viewer, so the road comes from offscreen.
/// </summary>
[DefaultExecutionOrder(32001)]
public sealed class RecordLaneField : MonoBehaviour
{
    private const string SortingLayer = "Foreground";
    private const int    SortingOrder = 7;
    private const int    Segments     = 48;     // columns along a lane, packed toward the horizon (DepthColumn)
    private const float  HeadFade     = 0.06f;  // share of the length the head softens over
    private const float  TailFade     = 0.08f;  // … the tail, once it has left the timeline
    private const float  BackMargin   = 0.12f;  // the back end runs this far (viewport) past the screen edge
    private const float  CasterRampSeconds = 0.5f; // shadow + rim fade in after the first lane
    private const float  ParticleLift = 0.01f;  // particles this much nearer the camera than the lanes
    private const float  StreamerSpread = 0.84f; // streamers start within this share of the half-width (road: 0.42 × width)

    private sealed class Mote
    {
        public float t, s, age, life, size, side, seed;
    }

    private sealed class Lane
    {
        public Vector2 viewport;
        public Color   tint;    // particle tint: the lane colour, kept bright
        public float   bornAt;
        public float   flash;
        public double  nextFlashDsp;
        public double  loopSec;
        public float   seed;
        public float   streamerCarry, strayCarry;
        public readonly List<Mote> streamers = new();
        public readonly List<Mote> strays = new();
    }

    private sealed class Group
    {
        public readonly List<Lane> lanes = new();
        public Mesh mesh;
        public Material mat;
        public Texture2D tex;
    }

    private sealed class MeshBuf
    {
        public Mesh mesh;
        public readonly List<Vector3> verts = new();
        public readonly List<Vector2> uvs = new();
        public readonly List<Color> colors = new();
        public readonly List<int> tris = new();
        public void Clear() { verts.Clear(); uvs.Clear(); colors.Clear(); tris.Clear(); }
        public void Flush()
        {
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }
    }

    private readonly Dictionary<Color32, Group> _groups = new();
    private readonly MeshBuf _laneBuf = new();
    private MeshBuf _streakBuf, _bubbleBuf;
    // The glow where the lanes meet the horizon.
    private MeshBuf   _glowBuf;
    private Material  _glowMat;
    private Texture2D _glowTex;
    // The slot the record lands in, at the vanishing point: a disc lying at the record's final tilt.
    private bool       _hasSlot;
    private Quaternion _slotRotation = Quaternion.identity;
    private float      _slotRadius;
    private float      _slotScale = 1f;  // lock pulse, then the shrink away
    private float      _slotFade  = 1f;
    private float      _lockedAt  = -1f;
    private MeshBuf    _slotRimBuf;
    private Material   _slotRimMat;
    private InGameRingGlyphConfig _cfg;
    private PathExitLookConfig _lookCfg;
    private PathExitLookConfig.RoadLook _look;
    private Func<Vector3> _vanish;
    private Vector3? _frozenVanish;
    private float _ride01;
    private float _collapseAt = -1f;
    private float _collapseSeconds = 0.4f;
    private float _scroll;
    private float _ripplePhase;
    private int   _layer;
    private float _peakFlash;      // brightest lane flash this frame (pulses the rim)
    private float _firstLaneAt = -1f;

    // The record riding the lanes: its shadow on them and the lanes' glow on its rim.
    private Transform    _caster;
    private float        _casterLocalRadius;
    private Color        _rimColor;
    private Material     _rimMat;
    private float        _rimBaseWidth;

    // One per ring: a lit outer edge and a shaded inner edge, children of the ring's root so they
    // tumble and spin with it; turned each frame so their bright/dark side faces the road.
    private sealed class RingLight
    {
        public Transform    root;
        public LineRenderer lit, shade;
        public float        inner, outer;
    }
    private readonly List<RingLight> _ringLights = new();
    private float        _casterScale0;
    private MeshBuf      _shadowBuf;
    private Material     _shadowMat;
    private Texture2D    _shadowTex;

    /// <summary>A new, empty field. <paramref name="vanish"/> gives the world point every lane converges on.</summary>
    public static RecordLaneField Create(InGameRingGlyphConfig cfg, Func<Vector3> vanish, int layer)
    {
        var go = new GameObject("RecordLanes") { layer = layer };
        var f = go.AddComponent<RecordLaneField>();
        f._cfg     = cfg != null ? cfg : InGameRingGlyphConfig.Defaults;
        f._vanish  = vanish;
        f._layer   = layer;
        f._lookCfg = PathExitLookConfig.OrDefault(null, f);
        f._look    = f._lookCfg.Look(PathExitKind.NewMotif);
        f._streakBuf = f.NewBuffer("Streamers", PathExitParticleBuilder.StreakMaterial);
        f._bubbleBuf = f.NewBuffer("Strays", PathExitParticleBuilder.BubbleMaterial);
        return f;
    }

    /// <summary>The point the lanes converge on now (frozen once the escape has picked its target).</summary>
    public Vector3 VanishPoint => _frozenVanish ?? (_vanish != null ? _vanish() : transform.position);

    /// <summary>
    /// A note's lane, born now: it shoots from <paramref name="viewport"/> (the dot's screen spot) to
    /// the vanishing point over laneGrowSeconds. <paramref name="loopSec"/> &gt; 0 re-flashes it every
    /// loop after <paramref name="fireDsp"/>.
    /// </summary>
    public void AddLane(Vector2 viewport, Color color, double fireDsp, double loopSec)
    {
        Color32 key = color;
        key.a = 255;
        if (!_groups.TryGetValue(key, out var g))
        {
            g = BuildGroup(color);
            _groups[key] = g;
        }
        Color.RGBToHSV(color, out var h, out var s, out var v);
        var tint = Color.HSVToRGB(h, s > 0.05f ? Mathf.Max(s, 0.35f) : s, Mathf.Max(v, 0.85f));
        g.lanes.Add(new Lane
        {
            viewport     = viewport,
            tint         = tint,
            bornAt       = Time.time,
            flash        = Mathf.Max(0f, _cfg.laneBirthFlash),
            loopSec      = loopSec,
            nextFlashDsp = loopSec > 0.05 ? fireDsp + loopSec : double.PositiveInfinity,
            seed         = Random.Range(0f, 100f),
        });
        if (_firstLaneAt < 0f) _firstLaneAt = Time.time;
    }

    /// <summary>
    /// The record that rides the lanes: it casts a drop shadow on them (toward the bottom of the
    /// screen, flattening and shrinking with its tilt and scale), and the lanes' glow lights each
    /// of its rings (<see cref="AddRingLight"/>). Both fade in with the first lane.
    /// </summary>
    public void SetCaster(Transform record, float localRadius, Material lineMat, float lineWidth, Color rimColor)
    {
        if (record == null || localRadius <= 0f) return;
        _caster            = record;
        _casterLocalRadius = localRadius;
        _rimColor          = rimColor;
        _casterScale0      = Mathf.Max(1e-4f, Mathf.Abs(record.lossyScale.x));

        if (_shadowBuf == null)
        {
            _shadowTex = BuildShadowTexture();
            _shadowMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = _shadowTex, hideFlags = HideFlags.HideAndDontSave };
            _shadowBuf = NewBuffer("RecordShadow", _shadowMat);
        }

        _rimMat       = lineMat;
        _rimBaseWidth = Mathf.Max(0.001f, _cfg.laneRimWidth * lineWidth);
    }

    /// <summary>
    /// Lights one ring of the record: a lit outer edge and a shaded inner edge inside its band
    /// [<paramref name="innerLocal"/>, <paramref name="outerLocal"/>] (the ring root's local units),
    /// so each band reads as a raised ring lit from the road below. Call after <see cref="SetCaster"/>.
    /// </summary>
    public void AddRingLight(Transform ringRoot, float innerLocal, float outerLocal)
    {
        if (ringRoot == null || _caster == null || outerLocal <= innerLocal) return;
        float half = _rimBaseWidth * 0.5f; // local units, like the ring contours' width
        var rl = new RingLight
        {
            root  = ringRoot,
            inner = innerLocal,
            outer = outerLocal,
            lit   = NewRingLine(ringRoot, "LaneBevelLit",   RimSortingOrder,     Mathf.Max(innerLocal, outerLocal - half)),
            shade = NewRingLine(ringRoot, "LaneBevelShade", RimSortingOrder - 1, Mathf.Min(outerLocal, innerLocal + half)),
        };
        _ringLights.Add(rl);
        ApplyBevel(rl, 0f);
    }

    private LineRenderer NewRingLine(Transform parent, string name, int order, float radius)
    {
        var lr = LineRendererFactory.Create(parent, name, useWorldSpace: false, _rimMat, order);
        lr.gameObject.layer  = parent.gameObject.layer;
        lr.loop              = true;
        lr.textureMode       = LineTextureMode.Stretch;
        lr.alignment         = LineAlignment.View;
        lr.numCornerVertices = 2;
        lr.widthMultiplier   = _rimBaseWidth * _casterScale0;
        const int n = 96;
        lr.positionCount = n;
        // Point 0 at the bottom (−y), so the gradient's ends face the road.
        for (int i = 0; i < n; i++)
        {
            float a = -Mathf.PI * 0.5f + i / (float)n * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
        }
        return lr;
    }

    private Gradient _bevelGradient;
    private readonly GradientColorKey[] _rimColorKeys = new GradientColorKey[2];
    private readonly GradientAlphaKey[] _rimAlphaKeys = new GradientAlphaKey[5];

    private const int RimSortingOrder = 9000; // over the rings' fills/contours, under the travel dots (10000)

    // k = overall light (ramp × pulse). Lit edge: bright toward the road, dim away. Shade edge:
    // dark toward the road (the inner edge there faces away from the light), clear away.
    private void ApplyBevel(RingLight rl, float k)
    {
        float lightNear = Mathf.Clamp01(k);
        float lightFar  = lightNear * Mathf.Clamp01(_cfg.laneRimTopDim);
        SetLoopGradient(rl.lit, _rimColor, lightNear, lightFar);
        float shadeNear = Mathf.Clamp01(_cfg.laneBevelShadeAlpha) * Mathf.Clamp01(k);
        SetLoopGradient(rl.shade, Color.black, shadeNear, shadeNear * 0.05f);
    }

    private void SetLoopGradient(LineRenderer lr, Color c, float near, float far)
    {
        if (lr == null) return;
        _rimColorKeys[0] = new GradientColorKey(c, 0f);
        _rimColorKeys[1] = new GradientColorKey(c, 1f);
        float mid = Mathf.Lerp(near, far, 0.6f);
        _rimAlphaKeys[0] = new GradientAlphaKey(near, 0f);
        _rimAlphaKeys[1] = new GradientAlphaKey(mid, 0.2f);
        _rimAlphaKeys[2] = new GradientAlphaKey(far, 0.5f);
        _rimAlphaKeys[3] = new GradientAlphaKey(mid, 0.8f);
        _rimAlphaKeys[4] = new GradientAlphaKey(near, 1f);
        _bevelGradient ??= new Gradient();
        _bevelGradient.SetKeys(_rimColorKeys, _rimAlphaKeys);
        lr.colorGradient = _bevelGradient; // the setter copies, so one scratch gradient serves every line
    }

    private void UpdateCaster(float now, float gone01)
    {
        if (_caster == null) { if (_shadowBuf != null) { _shadowBuf.Clear(); _shadowBuf.Flush(); } return; }
        float ramp = _firstLaneAt < 0f ? 0f : Mathf.Clamp01((now - _firstLaneAt) / CasterRampSeconds);
        ramp *= 1f - gone01;

        // Ring bevels: turn each so its road side faces screen-down (through spin and tumble);
        // pulse with the lanes; width in the record's local units (LineRenderer width ignores scale).
        float light = Mathf.Clamp01(_cfg.laneRimAlpha) * (0.7f + 0.3f * Mathf.Clamp01(_peakFlash)) * ramp;
        float width = _rimBaseWidth * Mathf.Abs(_caster.lossyScale.x);
        for (int i = _ringLights.Count - 1; i >= 0; i--)
        {
            var rl = _ringLights[i];
            if (rl.root == null || rl.lit == null || rl.shade == null) { DestroyRingLight(rl); _ringLights.RemoveAt(i); continue; }
            Vector3 d = rl.root.InverseTransformDirection(Vector3.down);
            float ang = (d.x * d.x + d.y * d.y) > 1e-8f ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f : 0f;
            var q = Quaternion.Euler(0f, 0f, ang);
            rl.lit.transform.localRotation   = q;
            rl.shade.transform.localRotation = q;
            rl.lit.widthMultiplier   = width;
            rl.shade.widthMultiplier = width;
            ApplyBevel(rl, light);
        }

        // Shadow: the record's disc as it projects on the screen, pushed toward the bottom.
        _shadowBuf.Clear();
        Vector3 ax = _caster.TransformVector(Vector3.right * _casterLocalRadius); ax.z = 0f;
        Vector3 ay = _caster.TransformVector(Vector3.up    * _casterLocalRadius); ay.z = 0f;
        float worldR = Mathf.Max(ax.magnitude, ay.magnitude);
        float alpha  = Mathf.Clamp01(_cfg.laneShadowAlpha) * ramp;
        if (worldR > 1e-4f && alpha > 0.002f)
        {
            float k = Mathf.Max(0.01f, _cfg.laneShadowScale);
            Vector3 c = _caster.position + Vector3.down * (_cfg.laneShadowOffset * worldR);
            c.z = VanishPoint.z - ShadowLift;
            int v0 = _shadowBuf.verts.Count;
            _shadowBuf.verts.Add(c - ax * k - ay * k); _shadowBuf.uvs.Add(new Vector2(0f, 0f));
            _shadowBuf.verts.Add(c - ax * k + ay * k); _shadowBuf.uvs.Add(new Vector2(0f, 1f));
            _shadowBuf.verts.Add(c + ax * k + ay * k); _shadowBuf.uvs.Add(new Vector2(1f, 1f));
            _shadowBuf.verts.Add(c + ax * k - ay * k); _shadowBuf.uvs.Add(new Vector2(1f, 0f));
            var col = new Color(0f, 0f, 0f, alpha);
            for (int i = 0; i < 4; i++) _shadowBuf.colors.Add(col);
            _shadowBuf.tris.Add(v0); _shadowBuf.tris.Add(v0 + 1); _shadowBuf.tris.Add(v0 + 2);
            _shadowBuf.tris.Add(v0); _shadowBuf.tris.Add(v0 + 2); _shadowBuf.tris.Add(v0 + 3);
        }
        _shadowBuf.Flush();
    }

    private const float ShadowLift = 0.02f; // nearer the camera than the lanes (0) and their particles (0.01)

    // Firm dark disc with a soft edge (tinted by vertex colour): reads as a drop shadow under the record.
    private static Texture2D BuildShadowTexture()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;
            float r = Mathf.Sqrt(fx * fx + fy * fy);
            float a = Smooth01((1f - r) / 0.25f); // solid to r ≈ 0.75, soft edge to 1
            px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * a));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    /// <summary>The record's escape target: the lanes converge here from now on.</summary>
    public void FreezeVanish(Vector3 world) => _frozenVanish = world;

    /// <summary>The record's rise progress (0→1): the lane tails follow it up.</summary>
    public void SetRide(float k01) => _ride01 = Mathf.Max(_ride01, Mathf.Clamp01(k01));

    /// <summary>
    /// The slot the record lands in: a rim just outside <paramref name="worldRadius"/> (the landed
    /// record's radius), lying at <paramref name="rotation"/> (its final tilt). The horizon glow
    /// lies in the same plane.
    /// </summary>
    public void SetSlot(Quaternion rotation, float worldRadius)
    {
        _hasSlot      = worldRadius > 0f;
        _slotRotation = rotation;
        _slotRadius   = Mathf.Max(0f, worldRadius);
    }

    /// <summary>The record has landed in its slot: the rim and glow flash.</summary>
    public void Lock() => _lockedAt = Time.time;

    /// <summary>Slot scale while locked, so it pulses with the record.</summary>
    public void SetSlotPulse(float scale) => _slotScale = Mathf.Max(0f, scale);

    /// <summary>The locked slot shrinks and fades away with the record (0→1); at 1 the field is destroyed.</summary>
    public void SetSlotOut(float k01)
    {
        k01 = Mathf.Clamp01(k01);
        _slotScale = 1f - k01;
        _slotFade  = 1f - k01;
        if (k01 >= 1f) Destroy(gameObject);
    }

    /// <summary>The rest of every lane drains into the vanishing point; then the field is destroyed.</summary>
    public void Collapse(float seconds)
    {
        if (_collapseAt >= 0f) return;
        _collapseAt      = Time.time;
        _collapseSeconds = Mathf.Max(0.01f, seconds);
    }

    private Group BuildGroup(Color color)
    {
        var g = new Group();
        g.tex = PathExitParticleBuilder.BuildLaneTexture(color, _lookCfg);
        var sh = Shader.Find("Sprites/Default");
        g.mat = new Material(sh) { mainTexture = g.tex, hideFlags = HideFlags.HideAndDontSave };
        g.mesh = NewRenderer("Lanes", g.mat);
        return g;
    }

    private MeshBuf NewBuffer(string name, Material shared) => new MeshBuf { mesh = NewRenderer(name, shared) };

    private Mesh NewRenderer(string name, Material mat)
    {
        var mesh = new Mesh { name = "RecordLanes." + name, hideFlags = HideFlags.HideAndDontSave };
        mesh.MarkDynamic();
        var child = new GameObject(name) { layer = _layer };
        child.transform.SetParent(transform, false);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = child.AddComponent<MeshRenderer>();
        mr.sharedMaterial    = mat;
        mr.sortingLayerName  = SortingLayer;
        mr.sortingOrder      = SortingOrder;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows    = false;
        return mesh;
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null || _cfg == null) return;

        // The field lives at the world origin, unrotated: vertices are world positions.
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;

        float now = Time.time;
        float dt  = Time.deltaTime;
        double dsp = AudioSettings.dspTime;
        _scroll      += dt * _cfg.laneFlowSpeed;
        _ripplePhase += dt * _cfg.laneRippleSpeed;

        float collapse01 = 0f;
        bool  emitting   = _collapseAt < 0f;
        if (!emitting)
        {
            collapse01 = Mathf.Clamp01((now - _collapseAt) / _collapseSeconds);
            if (collapse01 >= 1f) { Destroy(gameObject); return; }
            collapse01 = collapse01 * collapse01 * (3f - 2f * collapse01);
        }
        // The ride: the road reels in behind the record and narrows and fades out, gone when it lands.
        // The slot stays lit until the record leaves with it (SetSlotOut).
        if (_ride01 >= 1f && !_hasSlot) { Destroy(gameObject); return; }
        float fadeStart = Mathf.Clamp(_cfg.laneRideFadeStart, 0f, 0.95f);
        float rideFade  = Smooth01((_ride01 - fadeStart) / (1f - fadeStart));
        float gone      = Mathf.Max(rideFade, collapse01);
        if (gone > 0f) emitting = false;

        Vector3 tip    = VanishPoint;
        float   depth  = cam.orthographic ? 0f : Mathf.Abs(tip.z - cam.transform.position.z);
        float   viewH  = cam.orthographic
            ? 2f * cam.orthographicSize
            : 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float   baseW  = Mathf.Max(0f, _cfg.laneBaseWidth) * viewH;
        float   tipW   = Mathf.Max(0f, _cfg.laneTipWidth) * viewH;
        float   grow   = Mathf.Max(0.01f, _cfg.laneGrowSeconds);
        float   decay  = Mathf.Max(0.01f, _cfg.laneFlashDecaySeconds);
        float   hold   = Mathf.Clamp01(_cfg.laneHoldAlpha);
        float   rideTail = Smooth01(_ride01 / Mathf.Max(0.1f, _cfg.laneRideTailLead));
        float   horizon = Mathf.Clamp(_cfg.laneHorizonFade, 0.05f, 0.8f);
        var     ease   = _cfg.laneGrowEase;
        bool    hasEase = ease != null && ease.length > 0;
        float   merge  = Mathf.Clamp01(_cfg.laneSlotMergeWidth);
        SlotAxes(out var slotX, out var slotY);

        Vector3 tipVp = cam.WorldToViewportPoint(tip);
        _peakFlash = 0f;
        _streakBuf.Clear();
        _bubbleBuf.Clear();
        foreach (var g in _groups.Values)
        {
            _laneBuf.Clear();
            foreach (var lane in g.lanes)
            {
                // Flash: decays; re-lit each later pass of the lane's step.
                if (dsp >= lane.nextFlashDsp)
                {
                    lane.flash = Mathf.Max(lane.flash, Mathf.Max(0f, _cfg.laneRepeatFlash));
                    while (lane.nextFlashDsp <= dsp) lane.nextFlashDsp += lane.loopSec;
                }
                lane.flash = Mathf.MoveTowards(lane.flash, 0f, dt / decay * Mathf.Max(1f, lane.flash));

                if (lane.flash > _peakFlash) _peakFlash = lane.flash;
                float u    = Mathf.Clamp01((now - lane.bornAt) / grow);
                float e    = Mathf.Clamp01(hasEase ? ease.Evaluate(u) : 1f - (1f - u) * (1f - u));
                // Fired both ways: the head runs to the vanishing point, the back end the same
                // share of the way off the screen edge behind the dot (nearer = wider). The ride
                // and the collapse reel the road in from that offscreen end.
                float back = BackExtent(lane.viewport, tipVp) * e;
                float tail = Mathf.Lerp(back, 1f, Mathf.Max(rideTail, collapse01));
                // Collapse also pulls an unfinished head the rest of the way in.
                float head = Mathf.Max(e, collapse01);

                Vector3 bottom = cam.ViewportToWorldPoint(new Vector3(lane.viewport.x, lane.viewport.y,
                                                                      cam.orthographic ? cam.nearClipPlane : depth));
                bottom.z = tip.z;
                Vector3 along = tip - bottom;
                if (along.sqrMagnitude < 1e-6f) continue;
                float length = along.magnitude;
                float edge   = _hasSlot ? SlotEdge(along / length, length, slotX, slotY) : 1f;
                var frame = new LaneFrame
                {
                    bottom = bottom, along = along, dir = along.normalized,
                    side = new Vector3(-along.y, along.x, 0f).normalized, length = length,
                    baseW = baseW, tipW = tipW, swell = 1f + 0.5f * lane.flash, tail = tail, head = head,
                    fade = 1f - gone, horizon = horizon,
                    slot = _hasSlot, edge = edge, merge = merge,
                    widthFade = _hasSlot ? 1f : 1f - gone,
                    // Fully grown, only the stretch inside the slot's rim stays soft.
                    headSoft = _hasSlot ? Mathf.Lerp(HeadFade, 1f - edge, Smooth01((head - 0.8f) / 0.2f)) : HeadFade,
                };

                StepMotes(lane, frame, dt, emitting && head > 0.05f);
                if (head - tail <= 0.002f) continue;

                AddLaneStrip(_laneBuf, lane, frame, Mathf.Clamp01(hold + lane.flash));
                foreach (var m in lane.streamers) AddStreamer(lane, frame, m);
                foreach (var m in lane.strays)    AddStray(lane, frame, m, now);
            }
            _laneBuf.mesh = g.mesh;
            _laneBuf.Flush();
        }
        _streakBuf.Flush();
        _bubbleBuf.Flush();
        UpdateCaster(now, gone);
        UpdateHorizonGlow(tip, viewH, now, collapse01);
    }

    // The lanes' meeting point: a soft glow they disappear into, lying at the record's final tilt
    // with a rim the record fits inside. Brightens as the record rides toward it, flashes when it
    // locks in, and goes with it.
    private void UpdateHorizonGlow(Vector3 tip, float viewH, float now, float collapse01)
    {
        if (_glowBuf == null)
        {
            _glowTex = PathExitParticleBuilder.BuildOrbTexture(Color.white, _lookCfg);
            _glowMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = _glowTex, hideFlags = HideFlags.HideAndDontSave };
            _glowBuf = NewBuffer("RecordLaneHorizon", _glowMat);
            _slotRimMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture, hideFlags = HideFlags.HideAndDontSave };
            _slotRimBuf = NewBuffer("RecordSlotRim", _slotRimMat);
        }
        _glowBuf.Clear();
        _slotRimBuf.Clear();
        float size = Mathf.Max(0f, _cfg.laneHorizonGlowSize) * viewH * 0.5f;
        float on   = _firstLaneAt < 0f ? 0f : Smooth01((now - _firstLaneAt) / Mathf.Max(0.05f, _cfg.laneGrowSeconds));
        float flare = 1f + 0.8f * Smooth01(_ride01 / 0.8f);
        // Without a slot to land in, the glow dies as the record dwindles into it.
        float die   = (_hasSlot ? _slotFade : 1f - Smooth01((_ride01 - 0.8f) / 0.2f)) * (1f - collapse01);
        float lockFlash = _lockedAt < 0f ? 0f
            : Mathf.Max(0f, _cfg.laneLockFlash) * (1f - Smooth01((now - _lockedAt) / Mathf.Max(0.01f, _cfg.laneFlashDecaySeconds)));
        if (_hasSlot) size = Mathf.Max(size, _slotRadius * 1.6f) * _slotScale * (1f + 0.35f * lockFlash);
        SlotAxes(out var axX, out var axY);
        float alpha = Mathf.Clamp01(_cfg.laneHorizonGlowAlpha * (0.75f + 0.25f * Mathf.Clamp01(_peakFlash)) * flare + lockFlash) * on * die;
        float rimAlpha = _hasSlot ? Mathf.Clamp01(_cfg.laneSlotRimAlpha + lockFlash) * on * die : 0f;

        // The lanes' blended colour, kept bright; toward white on the lock.
        Vector4 sum = Vector4.zero; int n = 0;
        foreach (var g in _groups.Values)
            foreach (var lane in g.lanes) { sum += (Vector4)lane.tint; n++; }
        Color c = n > 0 ? Color.Lerp((Color)(sum / n), Color.white, 0.35f) : Color.white;
        c = Color.Lerp(c, Color.white, lockFlash);

        if (size > 1e-4f && alpha > 0.002f)
        {
            c.a = alpha;
            // Over the lanes' particles (AddQuad lifts by ParticleLift; this adds half again).
            Vector3 center = tip; center.z -= ParticleLift * 0.5f;
            AddQuad(_glowBuf, center, axY, axX, size, size, c);
        }
        _glowBuf.Flush();

        float slotR = _slotRadius * _slotScale;
        if (_hasSlot && slotR > 1e-4f)
        {
            Vector3 center = tip; center.z -= RimLift;
            Vector3 rx = axX * slotR, ry = axY * slotR;
            float   rimW = Mathf.Max(0.01f, _cfg.laneSlotRimWidth) * (1f + lockFlash);
            // The slot's face covers the lanes inside the rim, so they run in under it and their ends
            // never show. Solid before the first lane arrives; same mesh as the rim, so always under it.
            float faceOn = _firstLaneAt < 0f ? 0f : Smooth01((now - _firstLaneAt) / Mathf.Max(0.05f, _cfg.laneGrowSeconds * 0.5f));
            float faceAlpha = Mathf.Clamp01(_cfg.laneSlotFaceAlpha) * faceOn * die;
            if (faceAlpha > 0.002f)
            {
                Color mid  = Color.Lerp(Color.black, c, Mathf.Lerp(0.9f,  1f, lockFlash)); mid.a  = faceAlpha;
                Color edge = Color.Lerp(Color.black, c, Mathf.Lerp(0.55f, 1f, lockFlash)); edge.a = faceAlpha;
                AddSlotFace(_slotRimBuf, center, rx, ry, SlotClearance + rimW * 0.3f, mid, edge); // to the rim's solid part
            }
            if (rimAlpha > 0.002f)
            {
                c.a = rimAlpha;
                AddSlotRim(_slotRimBuf, center, rx, ry, rimW, c);
            }
        }
        _slotRimBuf.Flush();
    }

    // The slot's plane as it projects on the screen (a tilted disc = an ellipse).
    private void SlotAxes(out Vector3 axX, out Vector3 axY)
    {
        axX = _slotRotation * Vector3.right; axX.z = 0f;
        axY = _slotRotation * Vector3.up;    axY.z = 0f;
    }

    // Lane parameter where a lane heading along dir (unit, screen plane) into the slot's centre
    // crosses its rim.
    private float SlotEdge(Vector3 dir, float length, Vector3 axX, Vector3 axY)
    {
        const float maxEdge = 0.995f; // always leaves a stretch to melt over
        float det = axX.x * axY.y - axX.y * axY.x;
        if (Mathf.Abs(det) < 1e-5f) return maxEdge; // edge-on
        // dir in the slot's own plane, where the rim is a circle.
        float a = (dir.x * axY.y - dir.y * axY.x) / det;
        float b = (axX.x * dir.y - axX.y * dir.x) / det;
        float reach = _slotRadius * SlotClearance / Mathf.Max(1e-5f, Mathf.Sqrt(a * a + b * b));
        return Mathf.Clamp(1f - reach / length, 0.5f, maxEdge);
    }

    private const float RimLift       = 0.03f; // nearest the camera of the field, over the glow and the shadow
    private const float SlotClearance = 1.02f; // the rim starts this far out, × the landed record's radius
    private const int   RimSegments   = 96;

    // A disc in the plane spanned by ax / ay, shaded from its centre to its edge.
    private static void AddSlotFace(MeshBuf buf, Vector3 center, Vector3 ax, Vector3 ay, float radius, Color mid, Color edge)
    {
        int v0 = buf.verts.Count;
        buf.verts.Add(center); buf.uvs.Add(new Vector2(0.5f, 0.5f)); buf.colors.Add(mid);
        for (int i = 0; i <= RimSegments; i++)
        {
            float a = i / (float)RimSegments * Mathf.PI * 2f;
            buf.verts.Add(center + (ax * Mathf.Cos(a) + ay * Mathf.Sin(a)) * radius);
            buf.uvs.Add(new Vector2(0.5f, 0.5f));
            buf.colors.Add(edge);
        }
        for (int i = 0; i < RimSegments; i++)
        {
            buf.tris.Add(v0); buf.tris.Add(v0 + 1 + i); buf.tris.Add(v0 + 2 + i);
        }
    }

    // A feathered band around the unit circle spanned by ax / ay: clear, solid, solid, clear.
    private static void AddSlotRim(MeshBuf buf, Vector3 center, Vector3 ax, Vector3 ay, float width, Color c)
    {
        Color clear = c; clear.a = 0f;
        int v0 = buf.verts.Count;
        for (int i = 0; i <= RimSegments; i++)
        {
            float a = i / (float)RimSegments * Mathf.PI * 2f;
            Vector3 d = ax * Mathf.Cos(a) + ay * Mathf.Sin(a);
            for (int r = 0; r < 4; r++)
            {
                float share = r switch { 0 => 0f, 1 => 0.3f, 2 => 0.6f, _ => 1f };
                buf.verts.Add(center + d * (SlotClearance + width * share));
                buf.uvs.Add(new Vector2(0.5f, 0.5f));
                buf.colors.Add(r == 0 || r == 3 ? clear : c);
            }
        }
        for (int i = 0; i < RimSegments; i++)
        for (int r = 0; r < 3; r++)
        {
            int b0 = v0 + i * 4 + r, b1 = b0 + 1, n0 = b0 + 4, n1 = n0 + 1;
            buf.tris.Add(b0); buf.tris.Add(b1); buf.tris.Add(n1);
            buf.tris.Add(b0); buf.tris.Add(n1); buf.tris.Add(n0);
        }
    }

    // Columns packed toward the horizon: evenly spaced in −ln(1 − t), so the far end, where the
    // lane narrows and hazes, is drawn as finely as the near end and the tip stays smooth.
    private static float DepthColumn(float tail, float head, float u)
    {
        const float eps = 0.002f;
        float g0 = -Mathf.Log(Mathf.Max(eps, 1f - tail));
        float g1 = -Mathf.Log(Mathf.Max(eps, 1f - head));
        return 1f - Mathf.Exp(-Mathf.Lerp(g0, g1, u));
    }

    // Distance along the road for screen parameter t: perspective-compressed toward the tip, so
    // the texture's dashes bunch up as they recede (k = laneDepthCurve; 0 = flat).
    private static float RoadDepth(float t, float k) => t / Mathf.Max(0.03f, 1f - k * Mathf.Min(t, 1f));

    // Lane parameter (≤ 0) where the line from the tip back through the dot leaves the screen
    // (plus a margin), so the lane's back end is always hidden past the edge.
    private static float BackExtent(Vector2 dotVp, Vector3 tipVp)
    {
        float dx = tipVp.x - dotVp.x, dy = tipVp.y - dotVp.y;
        float best = float.NegativeInfinity;
        // Going backwards (t < 0) the point moves by −d per unit t.
        if (dy >  1e-4f) best = Mathf.Max(best, (-BackMargin - dotVp.y) / dy);
        if (dy < -1e-4f) best = Mathf.Max(best, (1f + BackMargin - dotVp.y) / dy);
        if (dx >  1e-4f) best = Mathf.Max(best, (-BackMargin - dotVp.x) / dx);
        if (dx < -1e-4f) best = Mathf.Max(best, (1f + BackMargin - dotVp.x) / dx);
        if (float.IsNegativeInfinity(best)) return 0f;
        return Mathf.Clamp(best, -20f, 0f);
    }

    private struct LaneFrame
    {
        public Vector3 bottom, along, dir, side;
        public float length, baseW, tipW, swell, tail, head;
        public float fade;    // 1 → 0 as the record rides away: fades the strip and its motes
        public float widthFade; // … and narrows them, when there is no slot to stay joined to
        public float headSoft;  // share of the length the head softens over
        public bool  slot;    // the lane runs into the slot at the tip
        public float edge;    // where it crosses the slot's rim
        public float merge;   // its width there, × the tip width
        public float horizon; // share of the run (nearest the tip) that narrows and hazes into the distance
        // Unclamped below 0: behind the dot the lane keeps widening toward the viewer. Into the
        // horizon band it narrows to its merge width at the slot's rim and holds that inside; with
        // no slot, on to nothing at the vanishing point: no blunt end.
        public float Width(float t) => Mathf.Max(0f, Mathf.LerpUnclamped(baseW, tipW, Mathf.Min(t, 1f)))
                                       * (slot ? Mathf.Lerp(merge, 1f, (edge - t) / horizon)
                                               : Mathf.Clamp01((1f - t) / horizon)) * swell * widthFade;
        public Vector3 Point(float t, float s) => bottom + along * t + side * (s * Width(t) * 0.5f);
        // Soft ends: 1 inside the drawn segment, easing to 0 at the head and the tail. Full up to the
        // slot's rim, then ending unseen under its face; with no slot, dimming over the horizon band.
        public float EndFade(float t) => Smooth01((head - t) / headSoft) * Smooth01((t - tail) / TailFade)
                                         * Smooth01((1f - t) / (slot ? 1f - edge : horizon)) * fade;
    }

    // ── The lane: 4 rows (outer edge, feather, feather, outer edge) like the exit road's mesh,
    //    side rows rippling with a wave travelling toward the tip plus a fine hum (PathExitPortal.Vibrate).
    private void AddLaneStrip(MeshBuf buf, Lane lane, in LaneFrame f, float alpha)
    {
        float feather = Mathf.Clamp(_lookCfg.edgeFeather, 0f, 0.45f);
        bool  soft    = feather > 0.001f;
        float vibAmp  = Mathf.Max(0f, _lookCfg.vibrationAmplitude);
        float waves   = Mathf.Max(0f, _cfg.laneRippleWaves);
        float tiles   = Mathf.Max(0.01f, _cfg.laneTextureTiles);
        float depthK  = Mathf.Clamp(_cfg.laneDepthCurve, 0f, 0.97f);
        float now     = Time.time;
        int   cols    = Segments + 1;
        int   v0      = buf.verts.Count;

        for (int i = 0; i < cols; i++)
        {
            float t  = DepthColumn(f.tail, f.head, i / (float)Segments);
            float w  = f.Width(t);
            float a  = alpha * f.EndFade(t);
            float uu = RoadDepth(t, depthK) * tiles - _scroll;
            Vector3 c = f.bottom + f.along * t;
            for (int r = 0; r < 4; r++)
            {
                float v = r switch { 0 => 0f, 1 => feather, 2 => 1f - feather, _ => 1f };
                bool  top   = r >= 2;
                bool  outer = r == 0 || r == 3;
                float sideSeed = (top ? 37.1f : 11.3f) + lane.seed;
                float wave = Mathf.Sin((t * waves - _ripplePhase) * Mathf.PI * 2f + sideSeed);
                float hum  = Mathf.PerlinNoise(t * waves * 3.1f + sideSeed, now * 9f) * 2f - 1f;
                float off  = vibAmp * w * (outer ? 1f : 0.45f) * (0.65f * wave + 0.35f * hum);
                float y    = (v - 0.5f) * w + (top ? off : -off);
                buf.verts.Add(c + f.side * y);
                buf.uvs.Add(new Vector2(uu, v));
                buf.colors.Add(new Color(1f, 1f, 1f, soft && outer ? 0f : a));
            }
        }
        for (int i = 0; i < Segments; i++)
        for (int r = 0; r < 3; r++)
        {
            int b0 = v0 + i * 4 + r, b1 = b0 + 1, n0 = b0 + 4, n1 = n0 + 1;
            buf.tris.Add(b0); buf.tris.Add(b1); buf.tris.Add(n1);
            buf.tris.Add(b0); buf.tris.Add(n1); buf.tris.Add(n0);
        }
    }

    // ── Streamers and strays (lane space) ──
    private void StepMotes(Lane lane, in LaneFrame f, float dt, bool emit)
    {
        float spd    = Mathf.Max(0.01f, _cfg.laneStreamerSpeed);
        float depthK = Mathf.Clamp(_cfg.laneDepthCurve, 0f, 0.97f);
        if (emit && _cfg.laneStreamerRate > 0f)
        {
            lane.streamerCarry += _cfg.laneStreamerRate * dt;
            for (; lane.streamerCarry >= 1f; lane.streamerCarry -= 1f)
                lane.streamers.Add(new Mote
                {
                    t    = f.tail + Random.Range(0f, 0.05f),
                    s    = Random.Range(-StreamerSpread, StreamerSpread),
                    // Average of the 0.4 → 2.5 speed curve is ~1.45: about the drawn span per life.
                    life = (1.1f - f.tail) / (spd * 1.45f) * Random.Range(0.85f, 1.15f),
                    size = Random.Range(0.7f, 1.3f),
                });
        }
        for (int i = lane.streamers.Count - 1; i >= 0; i--)
        {
            var m = lane.streamers[i];
            m.age += dt;
            float a = Mathf.Clamp01(m.age / m.life);
            // Perspective: the same road speed covers less screen as it recedes.
            float recede = 1f - depthK * Mathf.Clamp(m.t, 0f, 1f);
            m.t += spd * Mathf.Lerp(0.4f, 2.5f, Smooth01(a)) * dt * Mathf.Max(0.05f, recede * recede);
            if (m.age >= m.life || m.t > 1f) lane.streamers.RemoveAt(i);
        }

        if (emit && _cfg.laneStrayRate > 0f)
        {
            lane.strayCarry += _cfg.laneStrayRate * dt;
            for (; lane.strayCarry >= 1f; lane.strayCarry -= 1f)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                lane.strays.Add(new Mote
                {
                    // Mostly on screen: the back end runs off past the edge.
                    t    = Random.Range(f.tail < 0f ? f.tail * 0.6f : f.tail, Mathf.Max(0.05f, f.head * 0.95f)),
                    s    = side * Random.Range(0.85f, 1f),
                    side = side,
                    life = Mathf.Max(0.2f, _cfg.laneStrayLife) * Random.Range(0.7f, 1.3f),
                    size = Random.Range(0.5f, 1.3f),
                    seed = Random.Range(0f, 100f),
                });
            }
        }
        for (int i = lane.strays.Count - 1; i >= 0; i--)
        {
            var m = lane.strays[i];
            m.age += dt;
            if (m.age >= m.life) lane.strays.RemoveAt(i);
        }
    }

    private void AddStreamer(Lane lane, in LaneFrame f, Mote m)
    {
        if (m.t < f.tail || m.t > f.head) return;
        float a = Mathf.Clamp01(m.age / m.life);
        float alpha = Mathf.Clamp01(_cfg.laneStreamerAlpha) * Envelope(a, 0.15f, 0.85f) * f.EndFade(m.t);
        if (alpha <= 0.002f) return;
        // Shorter as it recedes, in step with the lane's width.
        float depth01 = f.baseW > 1e-6f ? Mathf.Clamp01(f.Width(m.t) / (f.baseW * f.swell * Mathf.Max(1e-4f, f.widthFade))) : 1f;
        float halfLen = Mathf.Max(0.001f, _cfg.laneStreamerLength) * f.length * 0.5f * Mathf.Lerp(0.25f, 1f, depth01);
        float halfWid = Mathf.Max(0.001f, _cfg.laneStreamerWidth) * f.Width(m.t) * 0.5f * m.size;
        var c = lane.tint; c.a = alpha;
        AddQuad(_streakBuf, f.Point(m.t, m.s), f.dir, f.side, halfLen, halfWid, c);
    }

    private void AddStray(Lane lane, in LaneFrame f, Mote m, float now)
    {
        float a = Mathf.Clamp01(m.age / m.life);
        float noise = Mathf.Clamp(_look.haloNoise, 0f, 2f);
        float t = m.t + 0.05f * a + (Mathf.PerlinNoise(m.seed + 7f, now * 0.6f) * 2f - 1f) * noise * 0.02f;
        if (t < f.tail || t > f.head) return;
        float drift = Mathf.Max(0f, _cfg.laneStrayDrift) * 2f; // lane widths → half-widths (s units)
        float s = m.s + m.side * drift * (1f - (1f - a) * (1f - a))
                  + (Mathf.PerlinNoise(m.seed, now * 0.6f) * 2f - 1f) * noise * 0.5f;
        float alpha = Mathf.Clamp(_look.particleAlpha, 0.6f, 1f) * Envelope(a, 0.1f, 0.85f) * f.EndFade(t);
        if (alpha <= 0.002f) return;
        float half = Mathf.Max(0.001f, _cfg.laneStraySize) * f.Width(t) * 0.5f * m.size * Mathf.Lerp(1f, 0.2f, a);
        var c = lane.tint; c.a = alpha;
        AddQuad(_bubbleBuf, f.Point(t, s), f.dir, f.side, half, half, c);
    }

    private static void AddQuad(MeshBuf buf, Vector3 center, Vector3 along, Vector3 side,
                                float halfLen, float halfWid, Color c)
    {
        center.z -= ParticleLift;
        int v0 = buf.verts.Count;
        Vector3 l = along * halfLen, w = side * halfWid;
        buf.verts.Add(center - l - w); buf.uvs.Add(new Vector2(0f, 0f));
        buf.verts.Add(center - l + w); buf.uvs.Add(new Vector2(0f, 1f));
        buf.verts.Add(center + l + w); buf.uvs.Add(new Vector2(1f, 1f));
        buf.verts.Add(center + l - w); buf.uvs.Add(new Vector2(1f, 0f));
        for (int i = 0; i < 4; i++) buf.colors.Add(c);
        buf.tris.Add(v0); buf.tris.Add(v0 + 1); buf.tris.Add(v0 + 2);
        buf.tris.Add(v0); buf.tris.Add(v0 + 2); buf.tris.Add(v0 + 3);
    }

    // Fade in, hold, fade out (PathExitParticleBuilder.SetEnvelope).
    private static float Envelope(float a, float inEnd, float outStart)
    {
        if (a < inEnd) return a / inEnd;
        if (a > outStart) return Mathf.Clamp01((1f - a) / (1f - outStart));
        return 1f;
    }

    private static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private void OnDestroy()
    {
        foreach (var g in _groups.Values)
        {
            if (g.mesh != null) Destroy(g.mesh);
            if (g.mat  != null) Destroy(g.mat);
            if (g.tex  != null) Destroy(g.tex);
        }
        _groups.Clear();
        // The streamer/stray materials are PathExitParticleBuilder's shared ones: keep them.
        if (_streakBuf != null && _streakBuf.mesh != null) Destroy(_streakBuf.mesh);
        if (_bubbleBuf != null && _bubbleBuf.mesh != null) Destroy(_bubbleBuf.mesh);
        if (_shadowBuf != null && _shadowBuf.mesh != null) Destroy(_shadowBuf.mesh);
        if (_shadowMat != null) Destroy(_shadowMat);
        if (_glowBuf != null && _glowBuf.mesh != null) Destroy(_glowBuf.mesh);
        if (_glowMat != null) Destroy(_glowMat);
        if (_glowTex != null) Destroy(_glowTex);
        if (_slotRimBuf != null && _slotRimBuf.mesh != null) Destroy(_slotRimBuf.mesh);
        if (_slotRimMat != null) Destroy(_slotRimMat);
        if (_shadowTex != null) Destroy(_shadowTex);
        // The bevels live on the rings (they may already be gone with them).
        foreach (var rl in _ringLights) DestroyRingLight(rl);
        _ringLights.Clear();
    }

    private static void DestroyRingLight(RingLight rl)
    {
        if (rl.lit   != null) Destroy(rl.lit.gameObject);
        if (rl.shade != null) Destroy(rl.shade.gameObject);
    }
}
