using System.Collections;
using UnityEngine;

// ── Record knock (record recovery: the collected record gets shoved) ─────
// A ship collecting the finished record shoves it (GameFlowManager.TryCollectRecord → Knock). The
// record slides with the ship's momentum, spins on Z and rocks in 3D (a damped X/Y tumble that
// settles flat), bounces off solid maze dust and the play-area edges, and slows to a rest point.
// Each ring also flings out of the plane, tumbles and collects itself on the beat (Scatter.cs),
// filmed in close-up (GameFlowManager.RecordRecovery.cs).
// Only then does the motif bridge start and the spin → tilt → rise-and-shrink exit play from there
// (RunSpinRollScale starts from the rest Z angle). Hits while it slides shove it again
// (Vehicle.Damage.cs). Kinematic: no Rigidbody2D. Like the trapped drift, it moves the static
// ring collider by transform, and dust collision reads the grid (DrumTrack.HasDustAt), not colliders.
public partial class MotifRingGlyphApplicator
{
    private bool      _knockActive;
    private Coroutine _knockRoutine;
    private Vector2   _knockVel;          // world units / s
    private float     _knockSpinZ;        // deg / s
    private float     _knockZAngle;       // deg
    private Vector2   _knockTumble;       // X/Y tilt, deg
    private Vector2   _knockTumbleVel;    // deg / s

    /// <summary>True while the shoved record is still sliding, spinning or rocking.</summary>
    public bool IsKnockActive => _knockActive;

    /// <summary>
    /// Where the sliding record will come to rest (ignoring bounces): position + v / drag under
    /// the knock's linear drag. The record's position when it isn't sliding. The collect close-up
    /// aims here so the camera glides to the stop instead of chasing the slide.
    /// </summary>
    public Vector2 KnockRestEstimate
    {
        get
        {
            Vector2 p = transform.position;
            float drag = KnockCfg.knockLinearDrag;
            if (!_knockActive || drag <= 0.01f) return p;
            return p + _knockVel / drag;
        }
    }

    /// <summary>
    /// Shoves the docked record away from <paramref name="hitFrom"/>. <paramref name="impactSpeed"/>
    /// is the hit's speed (world units/s); <paramref name="shipVelocity"/> bends the push toward the
    /// ship's travel direction and sets the spin for off-centre hits. A second knock while it's
    /// still moving bounces it off the ship and adds the new shove.
    /// </summary>
    public void Knock(Vector2 hitFrom, float impactSpeed, Vector2 shipVelocity)
    {
        if (!_docked || config == null || !isActiveAndEnabled) return;

        float cell = KnockCellSize();
        Vector2 pos = transform.position;
        Vector2 dir = pos - hitFrom;
        dir = dir.sqrMagnitude > 0.000001f ? dir.normalized : Random.insideUnitCircle.normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
        if (shipVelocity.sqrMagnitude > 0.01f)
        {
            Vector2 travel = shipVelocity.normalized;
            if (Vector2.Dot(travel, dir) > 0f)
                dir = Vector2.Lerp(dir, travel, 0.35f).normalized;
        }

        float minSpeed = KnockCfg.knockMinSpeedCells * cell;
        float maxSpeed = KnockCfg.knockMaxSpeedCells * cell;
        float shove    = Mathf.Max(0f, impactSpeed) * KnockCfg.knockSpeedFromShip;

        if (!_knockActive)
        {
            // Take over from the drift / any shake at the record's current spot.
            StopDockDrift(easeBack: false);
            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                _shakeCoroutine = null;
                transform.localPosition = _shakeBase;
                pos = transform.position;
            }
            _knockZAngle    = transform.eulerAngles.z;
            _knockTumble    = Vector2.zero;
            _knockTumbleVel = Vector2.zero;
            _knockSpinZ     = 0f;
            _knockVel       = dir * Mathf.Clamp(shove, minSpeed, maxSpeed);
        }
        else
        {
            // Already sliding: bounce off the ship first, then add the new shove.
            float vn = Vector2.Dot(_knockVel, dir);
            if (vn < 0f) _knockVel -= (1f + KnockCfg.knockRestitution) * vn * dir;
            _knockVel += dir * shove;
            if (_knockVel.magnitude > maxSpeed) _knockVel = _knockVel.normalized * maxSpeed;
        }

        // Spin: torque from where the ship hit (r × u), plus a little either way so a dead-centre
        // hit still turns.
        float speedCells = _knockVel.magnitude / Mathf.Max(0.0001f, cell);
        Vector2 r = (hitFrom - pos);
        r = r.sqrMagnitude > 0.000001f ? r.normalized : -dir;
        Vector2 u = shipVelocity.sqrMagnitude > 0.01f ? shipVelocity.normalized : dir;
        float torque = r.x * u.y - r.y * u.x;
        float baseSpin = speedCells * KnockCfg.knockSpinDegPerCell;
        _knockSpinZ += torque * baseSpin + (Random.value < 0.5f ? -1f : 1f) * 0.25f * baseSpin;

        // 3D rock: tip about the axis perpendicular to the push (the leading edge dips).
        float strength01 = speedCells / Mathf.Max(0.01f, KnockCfg.knockMaxSpeedCells);
        KickTumble(dir, strength01);

        // The hit breaks the record apart: every ring flings out of the plane, tumbles, then
        // collects itself on the beat (Scatter.cs). A re-hit only rattles the loose rings.
        BeginHitScatter(dir, strength01);

        if (!_knockActive)
        {
            _knockActive = true;
            if (_knockRoutine != null) StopCoroutine(_knockRoutine);
            _knockRoutine = StartCoroutine(KnockRoutine());
        }
    }

    /// <summary>
    /// Brings a still-sliding record to rest now (the close-up is ready to move on); the tilt
    /// settles flat over the knock's usual short settle.
    /// </summary>
    public void EndKnockNow()
    {
        if (!_knockActive) return;
        _knockVel       = Vector2.zero;
        _knockSpinZ     = 0f;
        _knockTumbleVel = Vector2.zero;
        _knockTumble    = Vector2.zero;
        if (_knockRoutine != null) { StopCoroutine(_knockRoutine); _knockRoutine = null; }
        transform.rotation = Quaternion.Euler(0f, 0f, _knockZAngle);
        _knockActive = false;
    }

    // Exit's vanishing point for the collect close-up (set just before the escape; SpinOff.cs).
    private Vector3? _exitHorizon;

    /// <summary>Where the record's escape rises to (world). Cleared once the exit has used it.</summary>
    public void SetExitHorizon(Vector3 world) => _exitHorizon = world;

    private float KnockCellSize()
    {
        var drum = Drum;
        return drum != null ? Mathf.Max(0.01f, drum.GetCellWorldSize()) : 0.5f;
    }

    // Peak tilt ≈ kick / ω0 for a lightly damped oscillator, so scale the kick by ω0.
    private void KickTumble(Vector2 pushDir, float strength01)
    {
        float omega0 = 2f * Mathf.PI * Mathf.Max(0.05f, KnockCfg.knockTumbleFrequency);
        float kick   = KnockCfg.knockTumbleDegrees * Mathf.Clamp01(strength01) * omega0;
        // Rotation about X tips the record's top/bottom, about Y its left/right: a push along +x
        // dips the right edge (rotate about +Y), a push along +y dips the top (rotate about −X).
        _knockTumbleVel += new Vector2(-pushDir.y, pushDir.x) * kick;
    }

    private IEnumerator KnockRoutine()
    {
        var drum   = Drum;
        float cell = KnockCellSize();
        float maxT = Mathf.Max(0.25f, KnockCfg.knockMaxSeconds);
        float z    = transform.position.z;

        // Cell rect half-extents (tiles may be non-square).
        Vector2 half = new Vector2(cell, cell) * 0.5f;
        if (drum != null)
        {
            Vector2 o  = drum.GridToWorldPosition(Vector2Int.zero);
            Vector2 ox = drum.GridToWorldPosition(new Vector2Int(1, 0));
            Vector2 oy = drum.GridToWorldPosition(new Vector2Int(0, 1));
            float tx = Mathf.Abs(ox.x - o.x), ty = Mathf.Abs(oy.y - o.y);
            if (tx > 0.0001f && ty > 0.0001f) half = new Vector2(tx, ty) * 0.5f;
        }

        float elapsed = 0f;
        while (_knockActive && _docked)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            float radius = Mathf.Max(0.01f, _dockWorldRadius);

            // ── Translation (substepped so no step skips a cell) ──
            Vector2 p = transform.position;
            float travel = _knockVel.magnitude * dt;
            int steps = Mathf.Clamp(Mathf.CeilToInt(travel / Mathf.Max(0.001f, cell * 0.4f)), 1, 8);
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                p += _knockVel * h;
                for (int iter = 0; iter < 3; iter++)
                {
                    if (!FindKnockContact(drum, p, radius, half, out var n, out float depth, out var hitCell, out bool isDust))
                        break;
                    p += n * depth;
                    float vn = Vector2.Dot(_knockVel, n);
                    if (vn >= 0f) continue; // already separating: just depenetrate
                    ResolveKnockImpact(n, vn, radius);
                    if (isDust && -vn >= GameCfg.knockImpactFlashSpeedCells * cell)
                        FlashKnockedDust(drum, hitCell, -vn / Mathf.Max(0.0001f, KnockCfg.knockMaxSpeedCells * cell));
                }
            }

            // Linear drag.
            _knockVel *= Mathf.Exp(-Mathf.Max(0f, KnockCfg.knockLinearDrag) * dt);

            // ── Rotation ──
            _knockSpinZ  *= Mathf.Exp(-Mathf.Max(0f, KnockCfg.knockAngularDrag) * dt);
            _knockZAngle += _knockSpinZ * dt;
            float omega0 = 2f * Mathf.PI * Mathf.Max(0.05f, KnockCfg.knockTumbleFrequency);
            Vector2 acc  = -omega0 * omega0 * _knockTumble - Mathf.Max(0f, KnockCfg.knockTumbleDamping) * _knockTumbleVel;
            _knockTumbleVel += acc * dt;
            _knockTumble    += _knockTumbleVel * dt;

            // Keep the dock state on the record, so any refit mid-slide (FitDocked) and the
            // zoom/exit read the live spot.
            _dockWorldPos     = new Vector3(p.x, p.y, _dockWorldPos.z);
            _dockDriftOffset  = Vector3.zero;
            transform.position = new Vector3(p.x, p.y, z);
            transform.rotation = Quaternion.Euler(_knockTumble.x, _knockTumble.y, _knockZAngle);

            bool slow    = _knockVel.magnitude < KnockCfg.knockRestSpeedCells * cell;
            bool still   = Mathf.Abs(_knockSpinZ) < 20f;
            bool flat    = _knockTumble.magnitude < 0.75f && _knockTumbleVel.magnitude < 8f;
            if ((slow && still && flat) || elapsed >= maxT) break;
            yield return null;
        }

        // Settle: ease any leftover tilt flat (keep the Z angle the exit spins from).
        _knockVel = Vector2.zero;
        Vector2 tiltFrom = _knockTumble;
        float spinLeft = _knockSpinZ;
        const float settle = 0.25f;
        for (float t = 0f; t < settle && _docked && tiltFrom.sqrMagnitude > 0.01f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / settle);
            _knockZAngle += spinLeft * (1f - k) * Time.deltaTime;
            Vector2 tilt = Vector2.Lerp(tiltFrom, Vector2.zero, k);
            transform.rotation = Quaternion.Euler(tilt.x, tilt.y, _knockZAngle);
            yield return null;
        }
        _knockTumble    = Vector2.zero;
        _knockTumbleVel = Vector2.zero;
        _knockSpinZ     = 0f;
        transform.rotation = Quaternion.Euler(0f, 0f, _knockZAngle);
        _knockActive  = false;
        _knockRoutine = null;
    }

    // Bounce off a contact with outward normal n (vn = v·n < 0): reflect with restitution, scrub
    // some slide, let the rim grip spin the record like a rolling disc, and rock it.
    private void ResolveKnockImpact(Vector2 n, float vn, float radius)
    {
        Vector2 vt = _knockVel - vn * n;
        _knockVel = vt * (1f - Mathf.Clamp01(KnockCfg.knockTangentFriction))
                    - vn * Mathf.Clamp01(KnockCfg.knockRestitution) * n;

        // Rolling without slip along the wall: ω = s / R, with s the speed along t = (−n.y, n.x).
        Vector2 t = new Vector2(-n.y, n.x);
        float rollSpin = Vector2.Dot(vt, t) / Mathf.Max(0.01f, radius) * Mathf.Rad2Deg;
        _knockSpinZ = Mathf.Lerp(_knockSpinZ, rollSpin, Mathf.Clamp01(KnockCfg.knockRollGrip));

        float cell = KnockCellSize();
        float hit01 = -vn / Mathf.Max(0.0001f, KnockCfg.knockMaxSpeedCells * cell);
        KickTumble(-n, 0.6f * hit01);
        // A wall bounce rattles the loose rings (no effect once they are collecting).
        RattleRings(-n, hit01);
    }

    // Deepest overlap of the record's circle with solid dust (or a Cosmic Block) or the play-area
    // edges. n points out of the obstacle toward the record.
    private bool FindKnockContact(DrumTrack drum, Vector2 p, float radius, Vector2 half,
                                  out Vector2 n, out float depth, out Vector2Int hitCell, out bool isDust)
    {
        n = Vector2.zero; depth = 0f; hitCell = default; isDust = false;
        if (drum == null) return false;

        if (drum.TryGetPlayAreaWorld(out var area))
        {
            if (area.width > 2f * radius)
            {
                float l = area.left + radius - p.x;   if (l > depth) { depth = l; n = Vector2.right; isDust = false; }
                float r = p.x - (area.right - radius); if (r > depth) { depth = r; n = Vector2.left;  isDust = false; }
            }
            if (area.height > 2f * radius)
            {
                float b = area.bottom + radius - p.y; if (b > depth) { depth = b; n = Vector2.up;   isDust = false; }
                float t = p.y - (area.top - radius);  if (t > depth) { depth = t; n = Vector2.down; isDust = false; }
            }
        }

        Vector2Int c = drum.WorldToGridPosition(p);
        int rx = Mathf.CeilToInt(radius / Mathf.Max(0.001f, half.x * 2f)) + 1;
        int ry = Mathf.CeilToInt(radius / Mathf.Max(0.001f, half.y * 2f)) + 1;
        for (int dx = -rx; dx <= rx; dx++)
        for (int dy = -ry; dy <= ry; dy++)
        {
            var cell = new Vector2Int(c.x + dx, c.y + dy);
            if (!drum.HasDustAt(cell)) continue;
            Vector2 cc = drum.GridToWorldPosition(cell);
            Vector2 closest = new Vector2(Mathf.Clamp(p.x, cc.x - half.x, cc.x + half.x),
                                          Mathf.Clamp(p.y, cc.y - half.y, cc.y + half.y));
            Vector2 d = p - closest;
            float dist = d.magnitude;
            if (dist >= radius) continue;
            Vector2 cn; float cd;
            if (dist > 0.0001f) { cn = d / dist; cd = radius - dist; }
            else
            {
                // Centre inside the cell: push out the nearest face.
                Vector2 off = p - cc;
                cn = Mathf.Abs(off.x) / half.x > Mathf.Abs(off.y) / half.y
                    ? new Vector2(Mathf.Sign(off.x), 0f) : new Vector2(0f, Mathf.Sign(off.y));
                cd = radius + Mathf.Min(half.x - Mathf.Abs(off.x), half.y - Mathf.Abs(off.y));
            }
            if (cd > depth) { depth = cd; n = cn; hitCell = cell; isDust = true; }
        }
        return depth > 0f;
    }

    // In-world tell: the dust the record slammed into flashes its own colour, lifted toward white.
    private static void FlashKnockedDust(DrumTrack drum, Vector2Int cell, float strength01)
    {
        if (drum == null || !drum.TryGetDustAt(cell, out var dust) || dust == null) return;
        Color baseC = dust.RestTintRaw;
        Color flash = Color.Lerp(baseC, Color.white, Mathf.Lerp(0.35f, 0.8f, Mathf.Clamp01(strength01)));
        flash.a = Mathf.Max(baseC.a, 0.9f);
        dust.BeginColorFlash(flash, 0.35f);
    }
}
