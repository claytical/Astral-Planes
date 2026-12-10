using UnityEngine;

/// <summary>
/// The look and sound of one instrument (one MusicalRoleProfile): role colours, note body scale,
/// soundfont preset, channel gain and velocity range. One per MusicalRoleProfile (linked from
/// MusicalRoleProfile.presentation). Everything that changes play — carve/drain resistance,
/// collectable motion, catch radius, bombs, MIDI range — stays on the MusicalRoleProfile.
/// See docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md §4.
/// </summary>
[CreateAssetMenu(menuName = "Astral Planes/Music/Roles/Musical Role Presentation", fileName = "NewMusicalRolePresentation")]
public class MusicalRolePresentation : ScriptableObject
{
    [Header("Legibility: role colour (players read which role a cell, note or track is)")]
    [Tooltip("Dust colors for this role: Base = normal presence, Shadow = regrowth / memory / deny feedback.")]
    public DustColorSet dustColors;
    [Range(0f, 1f)]
    [Tooltip("Baseline alpha for this role when used as a semantic color (track / DiscoveryTrackNode / imprints).")]
    public float baseAlpha = 0.25f;
    [Tooltip("Override colors for chord voices 1, 2, … (voice 0 uses dustColors.baseColor). Only relevant when the profile's configSelectionMode = ByVoice.")]
    public Color[] chordVoiceColors;

    [Header("Visual")]
    [Tooltip("Multiplier on the energy sprite's baked-in prefab scale. 1 = unchanged. The pickup trigger is sized separately (MusicalRoleProfile.collectableCatchRadiusMul).")]
    [Range(0.5f, 3f)] public float collectableVisualScaleMul = 1f;

    [Header("Audio: instrument")]
    [Tooltip("MPTK soundfont preset this instrument plays.")]
    public int midiPreset;
    // Mixer bus is per role, not per instrument: see AudioMixConfig (Resources/Config/Music/Audio/AudioMixConfig).
    [Range(0f, 2f)]
    [Tooltip("Per-role MPTK channel volume trim (pure gain multiply, applied per note without altering velocity/timbre). 1 = unchanged.")]
    public float volumeMultiplier = 1f;
    [Range(1, 127)]
    [Tooltip("Floor of the velocity clamp applied to this role's notes before playback. Narrowing the min/max range compresses loudness swing between quiet and loud notes.")]
    public int minVelocity = 60;
    [Range(1, 127)]
    [Tooltip("Ceiling of the velocity clamp applied to this role's notes before playback.")]
    public int maxVelocity = 127;

    [Header("Audio: uncollected note pulse")]
    [Tooltip("Off: a floating (uncollected) note's timeline pulse plays at half its velocity. On: it keeps its velocity (clamped to Min/Max Velocity) and is quieter by gain instead — for presets whose low velocities change timbre (e.g. a guitar that palm-mutes below its floor).")]
    public bool overrideUncollectedPulse = false;
    [Range(0f, 1f)]
    [Tooltip("With the override on: channel gain on the uncollected pulse, on top of Volume Multiplier. Velocity (timbre) is unchanged.")]
    public float uncollectedPulseGain = 0.5f;

    /// <summary>Velocity the uncollected-note timeline pulse plays at (see overrideUncollectedPulse).</summary>
    public float UncollectedPulseVelocity(float spawnVel127) =>
        overrideUncollectedPulse ? Mathf.Clamp(spawnVel127, minVelocity, maxVelocity) : spawnVel127 * 0.5f;

    /// <summary>Gain multiplier on the uncollected-note timeline pulse (1 when the override is off).</summary>
    public float UncollectedPulseGain => overrideUncollectedPulse ? Mathf.Clamp01(uncollectedPulseGain) : 1f;

    private static MusicalRolePresentation s_missing;

    /// <summary>
    /// Stand-in for a profile with no presentation linked: white, class defaults, preset 0.
    /// Loud on purpose (magenta) so a missing link is obvious in play.
    /// </summary>
    public static MusicalRolePresentation Missing
    {
        get
        {
            if (s_missing == null)
            {
                s_missing = CreateInstance<MusicalRolePresentation>();
                s_missing.name = "MusicalRolePresentation (missing)";
                s_missing.hideFlags = HideFlags.HideAndDontSave;
                s_missing.dustColors = new DustColorSet { baseColor = Color.magenta, shadowColor = Color.magenta * 0.5f };
                s_missing.baseAlpha = 1f;
            }
            return s_missing;
        }
    }
}
