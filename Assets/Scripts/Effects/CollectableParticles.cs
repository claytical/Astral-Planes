using UnityEngine;

public class CollectableParticles : MonoBehaviour
{
    public ParticleSystem particleSystem; // Assign in prefab
    public ParticleSystem coreParticleSystem;
    public ParticleSystem outlineParticleSystem;
    private NoteTether _tetherRef;
    [SerializeField] private float pullStrength = 0.7f;  // force toward tether
    [SerializeField] private float baseUpSpeed  = 0.35f; // fountain upward component

    void Awake()
    {
        if (particleSystem == null)
            particleSystem = GetComponentInChildren<ParticleSystem>();
    }

    private static readonly NoteContrastParams s_defaultContrast = new();
    private Collectable _owner;

    public NoteContrastParams Contrast
    {
        get
        {
            if (_owner == null) TryGetComponent(out _owner);
            var t = _owner != null ? _owner.Look : CollectableLookConfig.OrDefault(null, this);
            return t != null && t.noteContrast != null ? t.noteContrast : s_defaultContrast;
        }
    }

    // ---- Ink-rimmed mote material -------------------------------------------------------
    // One shared texture/material for every note: a soft dot whose RGB is white in the centre
    // and dark at the rim. Sprites/Default multiplies the texture by the particle's vertex
    // colour, so the role tint lands on the centre and the rim stays dark for every role (and
    // through the grey arrival flight). Rebuilt only when the rim knobs change.
    private const int MoteTexSize = 64;
    private static Material s_moteMaterial;
    private static float s_moteRimWidth = -1f, s_moteInk = -1f;

    private static Material GetMoteMaterial(float rimWidth01, float inkValue)
    {
        if (s_moteMaterial != null && s_moteMaterial.mainTexture != null
            && Mathf.Approximately(s_moteRimWidth, rimWidth01) && Mathf.Approximately(s_moteInk, inkValue))
            return s_moteMaterial;

        var tex = new Texture2D(MoteTexSize, MoteTexSize, TextureFormat.RGBA32, false)
        {
            name = "Note Mote (ink rim)", wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
        };
        const float outer = 0.92f;                       // rim reaches full ink here
        float inner = Mathf.Max(0f, outer - rimWidth01); // centre is pure white inside this
        var px = new Color32[MoteTexSize * MoteTexSize];
        for (int y = 0; y < MoteTexSize; y++)
        for (int x = 0; x < MoteTexSize; x++)
        {
            float u = x / (float)(MoteTexSize - 1) * 2f - 1f;
            float v = y / (float)(MoteTexSize - 1) * 2f - 1f;
            float r = Mathf.Sqrt(u * u + v * v);
            float ink = rimWidth01 <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, r));
            float rgb = Mathf.Lerp(1f, inkValue, ink);
            float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(outer, 1f, r));
            byte b = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(rgb));
            px[y * MoteTexSize + x] = new Color32(b, b, b, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(a)));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);

        if (s_moteMaterial == null)
            s_moteMaterial = new Material(Shader.Find("Sprites/Default"))
                { name = "Note Mote (ink rim, runtime)", hideFlags = HideFlags.HideAndDontSave };
        else if (s_moteMaterial.mainTexture != null)
            Destroy(s_moteMaterial.mainTexture);
        s_moteMaterial.mainTexture = tex;
        s_moteRimWidth = rimWidth01;
        s_moteInk = inkValue;
        return s_moteMaterial;
    }

    // Core's authored size/rate, captured once so repeated SetTint calls don't compound the multipliers.
    private bool _coreBaseCaptured;
    private float _coreBaseSizeMul, _coreBaseRateMul;

    private void ApplyMoteMaterial(NoteContrastParams p)
    {
        var mat = GetMoteMaterial(p.inkRimWidth01, p.inkValue);
        if (particleSystem != null && particleSystem.TryGetComponent(out ParticleSystemRenderer fr)) fr.sharedMaterial = mat;
        if (outlineParticleSystem != null && outlineParticleSystem.TryGetComponent(out ParticleSystemRenderer hr))
            hr.enabled = p.showHaze;
        if (coreParticleSystem != null)
        {
            if (coreParticleSystem.TryGetComponent(out ParticleSystemRenderer cr))
            {
                cr.sharedMaterial = mat;
                cr.enabled = p.showCoreMotes;
            }

            var coreMain = coreParticleSystem.main;
            var coreEmis = coreParticleSystem.emission;
            if (!_coreBaseCaptured)
            {
                _coreBaseSizeMul  = coreMain.startSizeMultiplier;
                _coreBaseRateMul  = coreEmis.rateOverTimeMultiplier;
                _coreBaseCaptured = true;
            }
            coreMain.startSizeMultiplier   = _coreBaseSizeMul * Mathf.Max(0.01f, p.coreSizeMul);
            coreEmis.rateOverTimeMultiplier = _coreBaseRateMul * Mathf.Max(0f, p.moteCountMul);
        }
    }

    /// <summary>The lighter tone a share of fountain motes take (NoteContrastParams).</summary>
    private static Color ContrastTone(Color c, NoteContrastParams p)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        h = Mathf.Repeat(h + p.contrastHueShiftDegrees / 360f, 1f);
        Color shifted = Color.HSVToRGB(h, s, v);
        Color tone = Color.Lerp(shifted, Color.white, p.contrastLighten01);
        tone.a = c.a;
        return tone;
    }
    void LateUpdate()
    {
        if (!particleSystem) return;

        // Pull everything slightly toward the tether endpoint (if present)
        var fol = particleSystem.forceOverLifetime;
        if (_tetherRef && _tetherRef.end)  // attraction target = marker end
        {
            Vector3 dir = (_tetherRef.end.position - transform.position).normalized;
            fol.enabled = true;
            fol.space   = ParticleSystemSimulationSpace.World;

            // apply a constant directional force (small!)
            fol.x = new ParticleSystem.MinMaxCurve(dir.x * pullStrength);
            fol.y = new ParticleSystem.MinMaxCurve(dir.y * pullStrength);
            fol.z = new ParticleSystem.MinMaxCurve(dir.z * pullStrength);
        }
        else
        {
            fol.enabled = false; // no tether yet: pure fountain
        }
    }
    /// <summary>
    /// Tints newly emitted particles. Fountain: each mote is either the role colour or (for
    /// NoteContrastParams.contrastShare01 of them) a lighter contrast tone, picked at emission
    /// via a random-from-fixed-gradient start colour; colour-over-lifetime only shapes alpha.
    /// Core: solid role colour (Collectable.Bomb reads it back). Both draw ink-rimmed motes.
    /// Already-live particles keep their colour and age out.
    /// </summary>
    public void SetTint(Color c)
    {
        var p = Contrast;
        ApplyMoteMaterial(p);

        if (coreParticleSystem != null)
        {
            ParticleSystem.MainModule core = coreParticleSystem.main;
            core.startColor = c;
        }
        if (!particleSystem) return;

        // Fixed-mode gradient sampled at a random point per particle: role colour below the
        // split, contrast tone above it.
        float share = Mathf.Clamp01(p.contrastShare01);
        var pick = new Gradient { mode = GradientMode.Fixed };
        pick.SetKeys(
            new[] {
                new GradientColorKey(c, Mathf.Clamp(1f - share, 0.0001f, 1f)),
                new GradientColorKey(ContrastTone(c, p), 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );
        ParticleSystem.MainModule main = particleSystem.main;
        main.startColor = new ParticleSystem.MinMaxGradient(pick) { mode = ParticleSystemGradientMode.RandomColor };

        float trailAlpha = Mathf.Clamp01(p.trailAlpha); // trail sits behind the body, subdued
        var g = new Gradient();
        g.SetKeys(
            new [] {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new [] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.9f * trailAlpha, 0.12f),
                new GradientAlphaKey(0.75f * trailAlpha, 0.85f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        var col = particleSystem.colorOverLifetime;
        col.enabled = true;
        col.color   = g;
    }

    public void ConfigureByDuration(int durationTicks, InstrumentTrack track)
{
    if (!particleSystem || track == null) return;

    // --- duration in seconds (respects loop multipliers) ---
    int totalSteps     = Mathf.Max(1, track.GetTotalSteps());
    float stepsPerBeat = Mathf.Max(1f, totalSteps / 4f);
    int ticksPerStep   = Mathf.Max(1, Mathf.RoundToInt(480f / stepsPerBeat));
    int durSteps       = Mathf.Max(1, durationTicks / ticksPerStep);

    float loopSeconds  = Mathf.Max(0.0001f, track.drumTrack.GetLoopLengthInSeconds());
    // One drum step (the leader loop ÷ the track's own steps was too short when the track is
    // narrower than the leader loop).
    float secPerStep   = (float)track.drumTrack.Clock.StepSec;
    float durationSec  = Mathf.Clamp(durSteps * secPerStep, 0.05f, loopSeconds);

    // Modules (always fetch fresh)
    var main  = particleSystem.main;
    var emis  = particleSystem.emission;
    var shape = particleSystem.shape;
    var sizeL = particleSystem.sizeOverLifetime;
    var noise = particleSystem.noise;

    // Color/gradient (track tint with a soft white core)
    SetTint(track.DisplayColor);

    bool isShort = durationSec <= 0.20f;
    bool isLong  = durationSec >= 0.60f;

    // --- Fountain baseline ---
    main.simulationSpace = ParticleSystemSimulationSpace.World;
    main.startLifetime   = Mathf.Clamp(durationSec * (isLong ? 1.1f : 0.8f), 0.14f, 2.0f);
    main.startSpeed      = baseUpSpeed * (isLong ? 0.8f : 1.2f); // short pops rise a bit quicker
    float sizeMul        = Mathf.Max(0.01f, Contrast.moteSizeMul); // rims eat into the lit centre
    main.startSize       = new ParticleSystem.MinMaxCurve((isLong ? 0.12f : 0.08f) * sizeMul,
                                                          (isLong ? 0.26f : 0.16f) * sizeMul);
    main.maxParticles    = Mathf.Max(1024, main.maxParticles);
    main.gravityModifier = 0f;

    // Upward cone with a narrow angle (feels “pressurized”)
    shape.enabled   = true;
    shape.shapeType = ParticleSystemShapeType.Cone;
    shape.radius    = 0.025f;
    shape.angle     = 12f;
    shape.position  = Vector3.zero;
    shape.rotation  = Vector3.zero; // local +Y

    // Gentle turbulence so it feels raw
    noise.enabled     = true;
    noise.strength    = 0.1f;
    noise.frequency   = 0.4f;
    noise.scrollSpeed = 0.3f;

    // Breath over lifetime
    sizeL.enabled = true;
    sizeL.size = new ParticleSystem.MinMaxCurve(
        1f,
        new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.18f, 1f),
            new Keyframe(0.85f, isLong ? 0.9f : 0.7f),
            new Keyframe(1f, 0f)
        )
    );

    // Emission: sustained for long notes, one-shot for very short
    emis.enabled = true;
    float countMul    = Mathf.Max(0f, Contrast.moteCountMul); // solid motes read as more numerous
    emis.rateOverTime = isShort ? 0f : Mathf.Clamp(4f + durSteps * 0.8f, 2f, 10f) * countMul;

    // Short pop without SetBursts (avoids the crash)
    if (isShort)
    {
        if (!particleSystem.isPlaying) particleSystem.Play();
        int burstCount = Mathf.Max(1, Mathf.RoundToInt(Mathf.Clamp(6 + durSteps, 4, 18) * countMul));
        particleSystem.Emit(burstCount);
    }
    else if (!particleSystem.isPlaying)
    {
        particleSystem.Play();
    }
}

    public void Captured()
    {
        outlineParticleSystem.Stop();
        particleSystem.Stop();

    }

    public void SetDripDirection(Vector3 worldDir, float baseSpeed, float gravity = 0f)
    {
        if (!particleSystem) return;

        worldDir = worldDir.sqrMagnitude < 1e-6f ? Vector3.down : worldDir.normalized;

        var main = particleSystem.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;

        var vel = particleSystem.velocityOverLifetime;
        vel.enabled = true;

        // push along line, then ease out
        vel.x = new ParticleSystem.MinMaxCurve(worldDir.x);
        vel.y = new ParticleSystem.MinMaxCurve(worldDir.y);
        vel.z = new ParticleSystem.MinMaxCurve(worldDir.z);

        var speed = new AnimationCurve(
            new Keyframe(0f, baseSpeed * 1.0f),
            new Keyframe(0.25f, baseSpeed * 0.8f),
            new Keyframe(1f, baseSpeed * 0.2f)
        );
        vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, speed);

        var limit = particleSystem.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.dampen  = 0.6f; // keeps them hugging the line
    }

}
