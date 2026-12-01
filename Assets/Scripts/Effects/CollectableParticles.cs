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
    /// Tints newly emitted particles: the main fountain's colour-over-lifetime gradient
    /// (with a soft white core) and the core system's start colour. Already-live particles
    /// keep their colour and age out.
    /// </summary>
    public void SetTint(Color c)
    {
        if (coreParticleSystem != null)
        {
            ParticleSystem.MainModule core = coreParticleSystem.main;
            core.startColor = c;
        }
        if (!particleSystem) return;

        // The prefab's start colour is authored green; colour-over-lifetime multiplies with it,
        // so neutralise it and let the role gradient alone decide the hue.
        ParticleSystem.MainModule main = particleSystem.main;
        main.startColor = Color.white;

        var g = new Gradient();
        g.SetKeys(
            new [] {
                new GradientColorKey(c, 0f),
                new GradientColorKey(Color.Lerp(c, Color.white, 0.2f), 0.45f),
                new GradientColorKey(c, 1f)
            },
            new [] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.9f, 0.12f),
                new GradientAlphaKey(0.75f, 0.85f),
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
    float secPerStep   = loopSeconds / totalSteps;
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
    main.startSize       = new ParticleSystem.MinMaxCurve(isLong ? 0.12f : 0.08f,
                                                          isLong ? 0.26f : 0.16f);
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
    emis.rateOverTime = isShort ? 0f : Mathf.Clamp(4f + durSteps * 0.8f, 2f, 10f);

    // Short pop without SetBursts (avoids the crash)
    if (isShort)
    {
        if (!particleSystem.isPlaying) particleSystem.Play();
        int burstCount = Mathf.Clamp(6 + durSteps, 4, 18);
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
