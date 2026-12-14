using UnityEngine;

/// <summary>
/// How long a discovery node lives before it expires: the motif's capture-window difficulty
/// (MotifProfile.captureWindow; docs/design/DIFFICULTY_SCALE.md "Capture window"). Each tier
/// guarantees a minimum life in seconds; the node then expires on the next loop boundary, so the
/// real window is W to W + one loop. Standard = Ascending's tuning (playtest 2026-12-13).
/// </summary>
public enum CaptureWindowTier { Onboarding = 0, Gentle = 1, Standard = 2, Challenging = 3, Mastery = 4 }

[CreateAssetMenu(fileName = "DiscoveryTrackNodeConfig", menuName = "Astral Planes/Discovery Nodes/Discovery Track Node Config")]
public class DiscoveryTrackNodeConfig : ScriptableObject
{
    [Header("Expiry")]
    [Tooltip("Radius in grid cells within which hidden dust matching this node's role is revealed on expiry.")]
    [Min(0)] public int expireBlastRadiusCells = 5;

    [Header("Capture Window (seconds a node is guaranteed to live; MotifProfile.captureWindow picks the tier)")]
    [Tooltip("Learning the loop: plenty of time.")]
    [Min(0.5f)] public float onboardingWindowSeconds = 14f;
    [Tooltip("First real motifs.")]
    [Min(0.5f)] public float gentleWindowSeconds = 10f;
    [Tooltip("The default skill level: Ascending's tuning (7–10.5 s at 137 bpm / 32 steps).")]
    [Min(0.5f)] public float standardWindowSeconds = 7f;
    [Tooltip("Boost often to catch.")]
    [Min(0.5f)] public float challengingWindowSeconds = 5f;
    [Tooltip("Mastery label: every catch is a chase.")]
    [Min(0.5f)] public float masteryWindowSeconds = 3.5f;

    public float SecondsFor(CaptureWindowTier tier) => tier switch
    {
        CaptureWindowTier.Onboarding  => onboardingWindowSeconds,
        CaptureWindowTier.Gentle      => gentleWindowSeconds,
        CaptureWindowTier.Challenging => challengingWindowSeconds,
        CaptureWindowTier.Mastery     => masteryWindowSeconds,
        _                             => standardWindowSeconds,
    };

    /// <summary>Code defaults, for when no config is assigned.</summary>
    public static float DefaultSecondsFor(CaptureWindowTier tier) => tier switch
    {
        CaptureWindowTier.Onboarding  => 14f,
        CaptureWindowTier.Gentle      => 10f,
        CaptureWindowTier.Challenging => 5f,
        CaptureWindowTier.Mastery     => 3.5f,
        _                             => 7f,
    };

    [Header("NoteSet-Driven Motion")]
    public bool driveCarvingMotionFromNoteSet = true;

    // ── Used by DiscoveryTrackNodeDustInteractor ──
    [Header("In Dust")]
    [Tooltip("Environment feedback scalar consumed by DiscoveryTrackNode locomotion while in dust.")]
    [Range(0f, 1f)] public float dustDragScalar = 0.85f;
    [Tooltip("Extra braking applied per FixedUpdate while inside dust.")]
    public float extraBrake = 0f;
    [Tooltip("Force applied to push the node back out when it is grid-inside a dust cell.")]
    public float escapePushForce = 5f;
    [Tooltip("Max exhaust-paint energy fraction applied to a dust cell the node grazes past while cornering along it (0 = off). Kept low — a graze, not a full recolor.")]
    [Range(0f, 0.4f)] public float exhaustEnergyFraction = 0.15f;

    // Outline sprite and character animation moved to DiscoveryNodeLookConfig (SO_GAMEPLAY_PRESENTATION_AUDIT).
}
