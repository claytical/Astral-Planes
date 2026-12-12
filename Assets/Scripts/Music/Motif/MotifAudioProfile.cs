using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// The sound side of a motif: drum loops, drum intensity mapping and the Wisp bridging sample.
/// One per MotifProfile (linked from MotifProfile.audio), so a mix pass touches only these assets.
/// See docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md §4.
///
/// Watch out: the entry drum loop's clip length is also the transport clock. MotifProfile.OnValidate
/// checks every clip here against the motif's bpm × stepsPerLoop, and Tools/Astral Planes/Validate
/// Content Siblings checks all motifs at once, so swapping a clip can't silently change loop timing.
/// </summary>
[CreateAssetMenu(fileName = "MotifAudioProfile", menuName = "Astral Planes/Music/Motif/Motif Audio Profile")]
public class MotifAudioProfile : ScriptableObject
{
    [Header("Drums")]
    [Tooltip("Entry loops: minimal / nearly silent. One will be chosen at motif start. Its clip length is also the transport clock — keep it a whole-number ratio of the motif's bpm × stepsPerLoop phrase.")]
    public List<AudioClip> entryDrumLoops = new();

    [Tooltip("Intensity loops tagged with a target (depth, breadth, pressure) point. Selection picks whichever tag is nearest the live-computed axis values.")]
    public List<IntensityClipTag> intensityClipTags = new();

    [Range(0f, 2f), Tooltip("Per-motif drum level: multiplies AudioMixConfig.drumVolume for every drum loop of this motif (live and carousel preview). 1 = unchanged. The resulting AudioSource volume caps at 1.")]
    public float drumVolumeMultiplier = 1f;

    [Min(0), Tooltip("How many full drum loops to stay in the entry loop(s) before mapping intensity.")]
    public int entryLoopCount = 1;

    [Tooltip("When this motif starts, re-arm the first-carry hold: the entry loop plays until a vehicle carries a collectable again. If false, a session's first carry keeps intensity mapping active through this motif.")]
    public bool resetFirstCarryOnStart = false;

    [FormerlySerializedAs("driveBeatsFromEnergy")]
    [Tooltip("If true, the drum loop follows live intensity: recent carving energy (Bass carves weigh double), loop depth and bin coverage pick the nearest intensityClipTags entry. False = intensity mapping off.")]
    public bool driveBeatsFromDensity = true;

    [Header("Bridging Sample")]
    [Tooltip("One-shot sample(s) played when a vehicle touches a Wisp whose assigned exit leads into this motif — picked at random if more than one. Can be long (up to ~60s): meant to keep sounding as a bridge into this motif.")]
    public List<AudioClip> bridgeSamples = new();

    [Range(0f, 1f)] public float bridgeSampleVolume = 1f;

    [Tooltip("If true, delays playback to the next beat boundary (via DrumTrack.TryGetNextBaseStepDsp) instead of firing immediately on contact.")]
    public bool quantizeBridgeSampleToBeat = true;

    private void OnValidate()
    {
        entryDrumLoops ??= new List<AudioClip>();
        intensityClipTags ??= new List<IntensityClipTag>();
        bridgeSamples ??= new List<AudioClip>();
    }

    /// <summary>
    /// Warns for every drum clip whose length isn't a whole-number ratio of the phrase that
    /// bpm × stepsPerLoop implies (see MotifProfile.ClipFitsPhrase). Returns the number of bad clips.
    /// </summary>
    public int ValidateClipsAgainst(float bpm, int stepsPerLoop, Object context)
    {
        if (bpm <= 0f || stepsPerLoop <= 0) return 0;
        float impliedLoopSec = stepsPerLoop * (60f / bpm) / 4f; // 4 steps/quarter (16th-note grid)
        int bad = 0;

        void Check(AudioClip clip, string label)
        {
            if (clip == null || clip.length <= 0f) return;
            if (MotifProfile.ClipFitsPhrase(clip.length, impliedLoopSec, out var expected)) return;
            bad++;
            Debug.LogWarning($"[MotifAudioProfile:{name}] {context?.name}: bpm={bpm} stepsPerLoop={stepsPerLoop} implies phrase={impliedLoopSec:F3}s (nearest valid length: {expected}) but '{label}' clip '{clip.name}' is {clip.length:F3}s. The clip sets the loop clock (DrumClock), so the motif will play off-tempo.", context);
        }

        if (entryDrumLoops != null) foreach (var c in entryDrumLoops) Check(c, "entryDrumLoops");
        if (intensityClipTags != null) foreach (var t in intensityClipTags) Check(t.clip, "intensityClipTags");
        return bad;
    }

    private static MotifAudioProfile s_empty;

    /// <summary>Silent stand-in for a motif with no audio asset linked: no loops, no bridge sample, class defaults.</summary>
    public static MotifAudioProfile Empty
    {
        get
        {
            if (s_empty == null)
            {
                s_empty = CreateInstance<MotifAudioProfile>();
                s_empty.name = "MotifAudioProfile (empty)";
                s_empty.hideFlags = HideFlags.HideAndDontSave;
            }
            return s_empty;
        }
    }
}
