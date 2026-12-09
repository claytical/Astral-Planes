using UnityEngine;

[CreateAssetMenu(menuName = "Astral Planes/Music/Roles/Musical Role Movement Profile", fileName = "NewMusicalRoleMovementProfile")]
public class MusicalRoleMovementProfile : ScriptableObject
{
    [Header("Orbital (Harmony)")]
    [Tooltip("Orbital (Harmony): weight added to perpendicular-curve directions in corridor scoring. 0 = no orbital bias.")]
    [Range(0f, 1.5f)] public float orbitalTurnBias = 0.6f;
    [Tooltip("Harmony only: arc (deg) swept around the home ring over one note duration during the pulse. Short notes dart; long chords sweep slowly.")]
    [Range(30f, 720f)] public float collectableOrbitArcDegreesPerNote = 240f;
    [Tooltip("Harmony only: fraction of role speed while orbiting between pulses (0 = rest still).")]
    [Range(0f, 1f)] public float collectableOrbitRestSpeedMul = 0.35f;

    [Header("Rhythmic (Groove)")]
    [Tooltip("Rhythmic (Groove): seconds at burst speed before snapping to next beat boundary.")]
    [Min(0.1f)] public float burstDuration = 0.4f;
    [Tooltip("Rhythmic (Groove): seconds at near-standstill after each burst.")]
    [Min(0.05f)] public float pauseDuration = 0.35f;

    [Header("Hop (Rhythm collectables)")]
    [Tooltip("Rhythm notes hop on each pulse (the playhead crossing their step) in one of 4 directions, then stop dead until the next pulse. Hop length in seconds; capped at half the note's duration so a hop always ends before the next one.")]
    [Min(0.05f)] public float collectableHopSeconds = 0.15f;
    [Tooltip("Rhythm hop distance, in multiples of the note's home (cage) radius.")]
    [Range(0.25f, 3f)] public float collectableHopRadii = 1f;

    [Header("Discovery Node — Territory (all roles; Deliberate/Bass leans on it)")]
    [Tooltip("Discovery node corridor scoring: bonus for headings into this role's own territory. " +
             "0.3 = legacy. Bass (Deliberate) holds its corridors with ~1.2, so it is met inside its own expensive dust.")]
    [Range(0f, 3f)] public float territoryAffinityWeight = 0.3f;

    [Header("Discovery Node — Dodge (Darting/Lead)")]
    [Tooltip("Darting nodes only: when the nearest ship is inside evasionCells and closing faster than this (u/s), " +
             "the node sidesteps immediately, ignoring its path commitment.")]
    [Min(0f)] public float dodgeClosingSpeed = 3f;
    [Tooltip("Darting nodes only: speed multiplier for the dodge burst.")]
    [Min(1f)] public float dodgeSpeedMultiplier = 1.8f;
    [Tooltip("Darting nodes only: seconds the dodge burst lasts.")]
    [Min(0.05f)] public float dodgeBurstSeconds = 0.35f;
    [Tooltip("Darting nodes only: seconds before another dodge. A feint draws the dodge; commit while it's cooling down.")]
    [Min(0.1f)] public float dodgeCooldownSeconds = 1.2f;

    [Header("Darting (Lead)")]
    [Tooltip("Lead only: straight-line reach per pulse, in home-radius units. 1 = each pulse sweeps about one radius (before swerve curl); higher = bolder excursions.")]
    [Range(0.25f, 3f)] public float collectableTravelRadiiPerNote = 1.5f;
    [Tooltip("Lead only: peak swerve angle (deg) off the base heading for the serpentine weave.")]
    [Range(0f, 90f)] public float collectableSwerveDegrees = 65f;
    [Tooltip("Lead only: S-cycles completed over one note duration. Short notes flick quickly; long notes trace lazy curves.")]
    [Min(0.25f)] public float collectableSwerveCyclesPerNote = 1.5f;

    [Header("Spawn Launch Trajectory")]
    [Tooltip("Groove only: lateral sine-wave offset amplitude for the spawn launch, as a fraction of the straight-line launch distance.")]
    [Range(0f, 0.5f)] public float launchSineAmplitude = 0.12f;
    [Tooltip("Groove only: number of full lateral sine cycles traced over the launch flight.")]
    [Range(0.5f, 4f)] public float launchSineCycles = 1.5f;
    [Tooltip("Harmony only: minimum perpendicular bow/curl offset for the firework-tail launch arc, as a fraction of the straight-line launch distance. Actual magnitude is drawn randomly per launch between min and max, with a randomized curl side, so simultaneous Harmony launches fan out uniquely.")]
    [Range(0f, 1f)] public float launchCurlAmplitudeMin = 0.15f;
    [Tooltip("Harmony only: maximum perpendicular bow/curl offset fraction (see launchCurlAmplitudeMin).")]
    [Range(0f, 1f)] public float launchCurlAmplitudeMax = 0.45f;
    [Tooltip("Lead only: corkscrew radius for the spawn launch, as a fraction of the straight-line launch distance.")]
    [Range(0f, 0.3f)] public float launchCorkscrewAmplitude = 0.06f;
    [Tooltip("Lead only: corkscrew turns completed over the launch flight.")]
    [Range(1f, 6f)] public float launchCorkscrewCycles = 3f;
}
