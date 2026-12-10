using UnityEngine;

// Carve trail: while the ship carves dust, its trail ribbon takes on the colour of that dust (then
// eases back to the ship's own gradient), and a carve spray bursts from the trail in the dust colour,
// with as many particles as the dust being chipped. Both carve paths report here via
// CosmicDustGenerator.ChipDustByVehicle's VehicleChipResult: the plow footprint (Vehicle.Plow.cs)
// and hull contact (CosmicDust.Collision.cs). Tuning: VehicleLookConfig "Visual: carve trail".
public partial class Vehicle
{
    private struct CarveBucket
    {
        public Color color;
        public float units;
        public int   breaks;
    }

    private const int   kCarveBucketCap       = 4;
    private const float kCarveColorMergeSqr   = 0.0025f; // colours this close share one bucket
    private const float kCarveHoldSeconds     = 0.1f;    // gap between chips that still counts as "carving"
    private const float kCarveRateSmoothing   = 10f;     // 1/s, exponential

    private readonly CarveBucket[] _carveBuckets = new CarveBucket[kCarveBucketCap];
    private int   _carveBucketCount;
    private float _lastCarveTime = float.NegativeInfinity;
    private float _carveRateSmoothed;
    private float _carveTintBlend;
    private Color _carveTintColor = Color.white;

    // Ribbon gradient: the ship's own keys (cached once) + a reused tinted copy.
    private GradientColorKey[] _trailBaseColorKeys;
    private GradientAlphaKey[] _trailBaseAlphaKeys;
    private GradientMode       _trailBaseMode;
    private GradientColorKey[] _trailTintColorKeys;
    private Gradient           _trailTintGradient;
    private float _appliedTintBlend = 0f;
    private Color _appliedTintColor = Color.white;

    private ParticleSystem _carveSpray;
    private float          _carveSprayBaseSize = 1f;

    /// <summary>One vehicle chip, from either carve path. Accumulated until the next Update.</summary>
    public void ReportCarve(in VehicleChipResult r)
    {
        if (r.unitsRemoved <= 0) return;
        _lastCarveTime = Time.time;

        for (int i = 0; i < _carveBucketCount; i++)
        {
            var b = _carveBuckets[i];
            if (ColorDistSqr(b.color, r.color) > kCarveColorMergeSqr) continue;
            b.units  += r.unitsRemoved;
            b.breaks += r.broke ? 1 : 0;
            _carveBuckets[i] = b;
            return;
        }
        if (_carveBucketCount == kCarveBucketCap)
        {
            // Full: fold into the last bucket (rare: more than 4 dust colours in one frame).
            _carveBuckets[kCarveBucketCap - 1].units  += r.unitsRemoved;
            _carveBuckets[kCarveBucketCap - 1].breaks += r.broke ? 1 : 0;
            return;
        }
        _carveBuckets[_carveBucketCount++] = new CarveBucket { color = r.color, units = r.unitsRemoved, breaks = r.broke ? 1 : 0 };
    }

    /// <summary>Called right after the trail prefab is instantiated (Fly): cache its own colours, add the spray.</summary>
    private void InitCarveTrail()
    {
        if (_activeTrailRenderer != null)
        {
            var g = _activeTrailRenderer.colorGradient; // getter returns a copy
            _trailBaseColorKeys = g.colorKeys;
            _trailBaseAlphaKeys = g.alphaKeys;
            _trailBaseMode      = g.mode;
            _trailTintColorKeys = (GradientColorKey[])_trailBaseColorKeys.Clone();
            _trailTintGradient  = new Gradient { mode = _trailBaseMode };
            _appliedTintBlend   = 0f;
        }

        var prefab = Look.carveSprayPrefab;
        if (prefab != null && _carveSpray == null && activeTrail != null)
        {
            _carveSpray = Instantiate(prefab, activeTrail.transform);
            _carveSpray.transform.localPosition = Vector3.zero;
            var main = _carveSpray.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake     = false;
            _carveSprayBaseSize  = main.startSizeMultiplier;
            var emission = _carveSpray.emission;
            emission.enabled = false; // emitted by hand below
            _carveSpray.Play();
        }
    }

    private void TickCarveTrail(float dt)
    {
        var look = Look;
        float totalUnits = 0f;
        Vector4 weighted = Vector4.zero;
        for (int i = 0; i < _carveBucketCount; i++)
        {
            totalUnits += _carveBuckets[i].units;
            weighted   += (Vector4)_carveBuckets[i].color * _carveBuckets[i].units;
        }

        // Carve rate → intensity (spray speed/size).
        float rate = dt > 0f ? totalUnits / dt : 0f;
        _carveRateSmoothed = Mathf.Lerp(_carveRateSmoothed, rate, 1f - Mathf.Exp(-kCarveRateSmoothing * dt));
        float intensity01 = Mathf.Clamp01(_carveRateSmoothed / Mathf.Max(0.01f, look.carveTrailFullIntensityUnitsPerSec));

        // Ribbon tint: in fast while carving, out over the release time, holding the last colour.
        bool carving = Time.time - _lastCarveTime <= kCarveHoldSeconds;
        if (totalUnits > 0f)
        {
            Color target = (Color)(weighted / totalUnits);
            _carveTintColor = _carveTintBlend <= 0.001f
                ? target
                : Color.Lerp(_carveTintColor, target, 1f - Mathf.Exp(-look.carveTrailTintInSpeed * dt));
        }
        _carveTintBlend = carving
            ? Mathf.MoveTowards(_carveTintBlend, 1f, look.carveTrailTintInSpeed * dt)
            : Mathf.MoveTowards(_carveTintBlend, 0f, dt / Mathf.Max(0.01f, look.carveTrailTintReleaseSeconds));
        ApplyTrailTint(_carveTintBlend * Mathf.Clamp01(look.carveTrailTintStrength), _carveTintColor);

        if (totalUnits > 0f && _carveSpray != null && !_closeUpFaded)
            EmitCarveSpray(look, intensity01);

        _carveBucketCount = 0;
    }

    private void ApplyTrailTint(float blend, Color color)
    {
        if (_activeTrailRenderer == null || _trailBaseColorKeys == null) return;
        if (Mathf.Abs(blend - _appliedTintBlend) < 0.004f && ColorDistSqr(color, _appliedTintColor) < 0.0001f) return;
        _appliedTintBlend = blend;
        _appliedTintColor = color;

        for (int i = 0; i < _trailBaseColorKeys.Length; i++)
        {
            var k = _trailBaseColorKeys[i];
            _trailTintColorKeys[i] = new GradientColorKey(Color.Lerp(k.color, color, blend), k.time);
        }
        // Alpha keys untouched: each ship keeps its own trail shape (e.g. Rainbow Thruster's fade).
        _trailTintGradient.SetKeys(_trailTintColorKeys, _trailBaseAlphaKeys);
        _activeTrailRenderer.colorGradient = _trailTintGradient;
    }

    private void EmitCarveSpray(VehicleLookConfig look, float intensity01)
    {
        Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;
        Vector2 forward = vel.sqrMagnitude > 0.01f ? vel.normalized : (Vector2)transform.up;
        Vector2 tail = (rb != null ? rb.position : (Vector2)transform.position) - forward * (VehicleBodyRadius() * 0.8f);

        float speed   = Mathf.Lerp(look.carveSpraySpeedRange.x, look.carveSpraySpeedRange.y, intensity01);
        float sizeMul = Mathf.Lerp(look.carveSpraySizeRange.x, look.carveSpraySizeRange.y, intensity01);
        float halfCone = look.carveSprayConeDegrees * 0.5f;
        int budget = Mathf.Max(1, look.carveSprayMaxPerFrame);

        var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < _carveBucketCount && budget > 0; i++)
        {
            var b = _carveBuckets[i];
            float want = b.units * look.carveSprayParticlesPerUnit + b.breaks * look.carveSprayParticlesPerBreak;
            int n = Mathf.FloorToInt(want);
            if (Random.value < want - n) n++; // fractional remainder → chance, so light grazes still sprinkle
            n = Mathf.Min(n, budget);
            budget -= n;

            ep.startColor = b.color;
            for (int p = 0; p < n; p++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, Random.Range(-halfCone, halfCone)) * -forward;
                ep.position  = tail;
                ep.velocity  = dir * (speed * Random.Range(0.6f, 1.2f)) + vel * 0.25f;
                ep.startSize = _carveSprayBaseSize * sizeMul * Random.Range(0.75f, 1.25f);
                _carveSpray.Emit(ep, 1);
            }
        }
    }

    private static float ColorDistSqr(Color a, Color b)
    {
        float dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
        return dr * dr + dg * dg + db * db;
    }
}
