using UnityEngine;

/// <summary>
/// Physics of a collected record being shoved: a kinematic slide that moves the ring collider,
/// bounces off dust, edges and ships, and must come to rest before the record's exit starts.
/// Moved out of RingGlyphConfig (which is presentation) because it moves a collider and gates
/// pacing. One asset (Resources/Config/Rings & Records/Gameplay/RecordKnockConfig), read by MotifRingGlyphApplicator.Knock /
/// .SpinOff. (docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md)
/// </summary>
[CreateAssetMenu(fileName = "RecordKnockConfig", menuName = "Astral Planes/Rings & Records/Record Knock Config")]
public class RecordKnockConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Rings & Records/Gameplay/RecordKnockConfig";
    private static RecordKnockConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Rings & Records/Gameplay/RecordKnockConfig, else field defaults. Never null.</summary>
    public static RecordKnockConfig OrDefault(RecordKnockConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<RecordKnockConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[RecordKnockConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<RecordKnockConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    [Header("Shove and slide")]
    [Tooltip("Fraction of the ship's impact speed the record takes when a ship collects (or re-hits) it.")]
    public float knockSpeedFromShip = 0.6f;

    [Tooltip("Slowest first shove, in grid cells per second (a gentle touch still pushes it).")]
    public float knockMinSpeedCells = 3f;

    [Tooltip("Fastest the shoved record can slide, in grid cells per second.")]
    public float knockMaxSpeedCells = 14f;

    [Tooltip("Linear drag (1/s). Slide distance ≈ start speed / drag.")]
    public float knockLinearDrag = 2f;

    [Tooltip("Bounciness off dust, edges and ships (0 = dead stop, 1 = no loss).")]
    [Range(0f, 1f)] public float knockRestitution = 0.55f;

    [Tooltip("Share of sliding speed along a wall scrubbed off per bounce.")]
    [Range(0f, 1f)] public float knockTangentFriction = 0.15f;

    [Tooltip("Z spin from a hit, in degrees per second per cell/s of shove (off-centre hits spin more).")]
    public float knockSpinDegPerCell = 45f;

    [Tooltip("Angular drag on the Z spin (1/s).")]
    public float knockAngularDrag = 1.5f;

    [Tooltip("How much a wall bounce sets the spin to a rolling disc's (0 = keep spin, 1 = roll exactly).")]
    [Range(0f, 1f)] public float knockRollGrip = 0.5f;

    [Header("3D rock (the exit waits for it to settle flat, so it is gameplay pacing)")]
    [Tooltip("Peak 3D rock (X/Y tilt, degrees) from a full-speed shove. (Also drives the look.)")]
    public float knockTumbleDegrees = 12f;

    [Tooltip("Rock frequency (Hz).")]
    public float knockTumbleFrequency = 1.6f;

    [Tooltip("Rock damping (1/s). Higher settles flat sooner.")]
    public float knockTumbleDamping = 4f;

    [Header("Rest (gates the record's exit)")]
    [Tooltip("Below this speed (cells/s), with the spin and rock settled, the record is at rest and its exit starts.")]
    public float knockRestSpeedCells = 0.25f;

    [Tooltip("Longest the record slides before it's treated as at rest (seconds).")]
    public float knockMaxSeconds = 3f;
}
