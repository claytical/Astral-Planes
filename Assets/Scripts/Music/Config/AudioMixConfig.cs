using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Single authority for where each musical role and the drum loop are mixed. Live InstrumentTracks,
/// DrumTrack and the carousel's RingPreviewPlayer all route through this table, so every profile of a
/// role lands on the same ProceduralMixer bus. Loaded from Resources/Config/Music/Audio/AudioMixConfig.
/// </summary>
[CreateAssetMenu(fileName = "AudioMixConfig", menuName = "Astral Planes/Music/Tracks & Mix/Audio Mix Config")]
public class AudioMixConfig : ScriptableObject
{
    [Serializable]
    public struct RoleBus
    {
        public MusicalRole role;
        public AudioMixerGroup group;
    }

    [Tooltip("Mixer bus per role. A role left out keeps whatever its MidiStreamPlayer is already routed to.")]
    public List<RoleBus> roleBuses = new();

    [Tooltip("Bus the drum loop AudioSources route to (live DrumTrack decks and the carousel preview).")]
    public AudioMixerGroup drumsGroup;

    [Tooltip("Sound-effects bus (ProceduralMixer/Effects). Options → Effects volume drives it; components whose own effectsMixerGroup is unassigned fall back to this (ResolveEffects).")]
    public AudioMixerGroup effectsGroup;

    [Range(0f, 1f)]
    [Tooltip("Base AudioSource volume of the drum loop, live and in the carousel preview.")]
    public float drumVolume = DefaultDrumVolume;

    // Pickup SFX moved here from InstrumentTrackControllerConfig (2026-12-09, SO_GAMEPLAY_PRESENTATION_AUDIT).
    [Header("SFX: Collection (pickup tick)")]
    [Range(0f, 2f)] public float pickupTickVolume = 1.15f;
    [Range(0f, 0.15f)] public float pickupTickPitchJitter = 0.03f;
    [Tooltip("Fallback clip if role-specific clips are not set.")]
    public AudioClip pickupTickDefault;
    [Tooltip("Pickup tick for Bass notes (falls back to Pickup Tick Default).")]
    public AudioClip pickupTickBass;
    [Tooltip("Pickup tick for Lead notes (falls back to Pickup Tick Default).")]
    public AudioClip pickupTickLead;
    [Tooltip("Pickup tick for Harmony notes (falls back to Pickup Tick Default).")]
    public AudioClip pickupTickHarmony;
    [Tooltip("Pickup tick for Groove notes (falls back to Pickup Tick Default).")]
    public AudioClip pickupTickGroove;

    /// <summary>The pickup tick clip for a role, falling back to pickupTickDefault.</summary>
    public AudioClip PickupTickFor(MusicalRole role)
    {
        AudioClip c = role switch
        {
            MusicalRole.Bass    => pickupTickBass,
            MusicalRole.Lead    => pickupTickLead,
            MusicalRole.Harmony => pickupTickHarmony,
            MusicalRole.Groove  => pickupTickGroove,
            _                   => null,
        };
        return c != null ? c : pickupTickDefault;
    }

    /// <summary>Drum level used when no AudioMixConfig asset is found.</summary>
    public const float DefaultDrumVolume = 0.79f;

    private const string ResourcePath = "Config/Music/Audio/AudioMixConfig";
    private static AudioMixConfig _instance;
    private static bool _warnedMissing;

    public static AudioMixConfig Instance
    {
        get
        {
            if (_instance != null) return _instance;
            _instance = Resources.Load<AudioMixConfig>(ResourcePath);
            if (_instance == null && !_warnedMissing)
            {
                _warnedMissing = true;
                Debug.LogWarning($"[AudioMixConfig] missing at Resources/{ResourcePath}; mixer routing left unchanged.");
            }
            return _instance;
        }
    }

    /// <summary>Drum AudioSource volume for a motif: global drumVolume × the motif's drumVolumeMultiplier, capped at 1.</summary>
    public float DrumVolumeFor(MotifProfile motif) =>
        Mathf.Clamp01(drumVolume * (motif != null ? Mathf.Max(0f, motif.Audio.drumVolumeMultiplier) : 1f));

    /// <summary>Same as DrumVolumeFor, falling back to <paramref name="fallback"/> when no config asset exists.</summary>
    public static float DrumVolumeOrDefault(MotifProfile motif, float fallback)
    {
        var cfg = Instance;
        return cfg != null ? cfg.DrumVolumeFor(motif) : fallback;
    }

    /// <summary><paramref name="serialized"/> if assigned, else the config's effectsGroup, so SFX
    /// sources never bypass the mixer (and the Effects volume) just because a field was left empty.</summary>
    public static AudioMixerGroup ResolveEffects(AudioMixerGroup serialized) =>
        serialized != null ? serialized : Instance?.effectsGroup;

    public AudioMixerGroup GetGroup(MusicalRole role)
    {
        if (roleBuses == null) return null;
        foreach (var rb in roleBuses)
            if (rb.role == role) return rb.group;
        return null;
    }

    /// <summary>Editor-only: persist a runtime edit (e.g. from the balance panel) to the asset on disk.</summary>
    public static void SaveAsset(UnityEngine.Object asset)
    {
#if UNITY_EDITOR
        if (asset == null) return;
        UnityEditor.EditorUtility.SetDirty(asset);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
#endif
    }
}
