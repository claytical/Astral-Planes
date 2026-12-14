using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum TrapShape { Circle, Box }

/// <summary>
/// A complete musical motif: beat mood + chord progression + role strategies + per-role NoteSet configs.
/// This is what a PhaseStar should reference.
/// </summary>
[CreateAssetMenu(
    fileName = "MotifProfile",
    menuName = "Astral Planes/Music/Motif/Motif Profile")]
public class MotifProfile : ScriptableObject
{
    [Header("Identity")]
    public string motifId;                  // Stable identifier (e.g. "RockSteady_A")
    [Tooltip("Designer-friendly name shown in the phase/motif carousel.")]
    public string displayName;             // Designer-friendly label

    [Tooltip("Key root as a MIDI note (60 = C4). Riffs and chord progressions are transposed to this root.")]
    public int keyRootMidi = 60;   // default C4
    [Header("Audio")]
    [Tooltip("Drum loops, intensity mapping and the Wisp bridging sample for this motif (MotifAudioProfile, next to this asset). Unassigned = silent drums. The entry loop's clip length is also the transport clock: it must fit bpm × stepsPerLoop (checked on validate).")]
    public MotifAudioProfile audio;

    /// <summary>This motif's audio asset, or a silent stand-in when none is linked. Never null.</summary>
    public MotifAudioProfile Audio => audio != null ? audio : MotifAudioProfile.Empty;

    [Header("Timing")]
    [Tooltip("Tempo of this motif (beats per minute).")]
    public float bpm = 120f;
    [Tooltip("Grid steps per drum loop (16 = sixteenth notes over one bar).")]
    public int stepsPerLoop = 16;
    [Min(0), Tooltip("Overrides DrumTrackConfig.defaultTransitionPhraseLengthLoops for transitions INTO this motif: how many completed leader-loop boundaries to wait before the swap is allowed to arm. 0 = use the config default.")]
    public int phraseLengthLoopsOverride = 0;

    [Header("Star Structure")]
    [Min(1), Tooltip("Total successful node harvests for this motif, shared across all active roles. Stars spawn reactively per role but never beyond this budget; expired/escaped/SuperNode outcomes refund their slot. The bridge unlocks once this many mine bursts have been collected.")]
    public int nodesPerStar = 4;

    [Tooltip("Star behavior profile for this motif (speed, drift, keep-clear, safety bubble, etc.). Used for every Star when Star Personalities is empty, and for motif-wide dust/spawn settings.")]
    public PhaseStarBehaviorProfile starBehavior;

    [Tooltip("Optional mix of Star personalities. Each Star spawned in this motif draws one profile, weighted (stable per session). Empty = every Star uses Star Behavior. See docs/audits/STAR_GAMEPLAY_AUDIT.md §4.")]
    public List<WeightedStarBehavior> starPersonalities = new();

    /// <summary>
    /// The behaviour profile for one Star: a weighted draw from <see cref="starPersonalities"/>,
    /// or <see cref="starBehavior"/> when the list is empty or has no positive weight.
    /// </summary>
    public PhaseStarBehaviorProfile DrawStarBehavior(System.Random rng)
    {
        float total = 0f;
        if (starPersonalities != null)
            foreach (var e in starPersonalities)
                if (e != null && e.profile != null && e.weight > 0f) total += e.weight;
        if (total <= 0f) return starBehavior;

        double pick = rng.NextDouble() * total;
        foreach (var e in starPersonalities)
        {
            if (e == null || e.profile == null || e.weight <= 0f) continue;
            pick -= e.weight;
            if (pick <= 0) return e.profile;
        }
        return starBehavior;
    }

    [Header("Maze")]
    [Tooltip("Pattern config for maze generation while this motif is active. If null, falls back to FullFill.")]
    public MazePatternConfig mazePattern;

    [Header("Maze Geography")]
    [Tooltip("Per-role geographic feature overrides. When empty, feature defaults are derived from mazePattern.patternType (e.g. RingChokepoints → Rings, DrunkenStrokes → Archipelago). Add entries here only to break the natural pairing.")]
    public List<MazeRoleGeoConfig> roleGeoConfigs = new();

    [Tooltip("Where permanent filler goes. Default = CosmicDustGeneratorConfig.defaultFillerPlacement.")]
    public FillerPlacement fillerPlacement = FillerPlacement.Default;

    [Range(0f, 1f), Tooltip("Fraction of ALL occupied maze cells — every generation mode (density shares, single-voice, exact-count) — becomes generic filler; the effective ratio is max(this, the maze's minGenericFillRatio01). With FillerPlacement.OutsideCores (the default) filler is taken from territory seams after growth, never below a voice's harvest floor. 0 = no universal filler (default; existing motifs unaffected). Composes additively with exact-count mode's own per-voice leftover-becomes-filler math: cells reserved here are removed from the pool exact-count voices claim from, so an exact-count motif can end up with MORE total filler than this ratio alone implies. All filler is permanent once cleared (single filler type since 2026-11-17).")]
    public float genericFillRatio01 = 0f;


    [Header("Harmony")]
    [Tooltip("Chord progression used while this motif is active.")]
    public ChordProgressionProfile chordProgression;

    [Tooltip("If set, collecting all SuperNode shards triggers this progression at the next loop boundary.")]
    public ChordProgressionProfile alternateChordProgressionProfile;

    [Header("Per-role NoteSet configs")]
    [Tooltip("Per-role NoteSet generation configs for this motif.")]
    public List<RoleMotifNoteSetConfig> roleNoteConfigs = new List<RoleMotifNoteSetConfig>();

    

    [Header("Vehicle Trap")]
    [Tooltip("If true, a ring or box of dust grows in around each vehicle as part of this motif's maze build (SceneFlowCoordinator trap callback → InjectTrapCells*), so it arrives with the maze rather than popping in afterward.")]
    public bool spawnVehicleTrap = false;
    [Tooltip("Shape of the dust trap grown around each vehicle when Spawn Vehicle Trap is on.")]
    public TrapShape trapShape = TrapShape.Circle;
    [Min(1), Tooltip("Ring radius in grid cells (circle) or half-side length (box).")]
    public int trapRadius = 3;
    [Tooltip("Hidden role of the trap dust: shown as that role's darkened (latent) color like any uncarved cell; carving reveals it.")]
    public MusicalRole trapRole = MusicalRole.None;

    [Header("Trapped Notes")]
    [Tooltip("Difficulty lever: the share of each burst's notes that land buried in dust, so the ship must carve to reach them. -1 = off: notes land where the music puts them (step → column, pitch → row) and the maze decides. 0 = nudge every buried note out to open space. 1 = bury every note. Nudges stay within Trap Nudge Radius of the musical cell. See docs/audits/TRAPPED_NOTES_AUDIT.md.")]
    [Range(-1f, 1f)] public float trappedNoteShare01 = -1f;
    [Min(1), Tooltip("How far (grid cells) a note may be moved from its musical landing cell to meet Trapped Note Share or Trap Difficulty Tier.")]
    public int trapNudgeRadiusCells = 3;
    [Range(0, 5), Tooltip("Tier-guided trap placement. 0 = off (Trapped Note Share, or Natural). 1 Drift, 2 Current, 3 Undertow, 4 Riptide, 5 Maelstrom: each note is nudged (within Trap Nudge Radius) toward the extraction cost that keeps the whole motif run on the tier's target cost per note (TrapDifficultyTable). Overrides Trapped Note Share. Never changes the music; if the maze offers nothing near the musical cell, the note stays put. Run Tools/Astral Planes/Report Motif Trap Difficulty to see what each tier achieves on this motif's maze.")]
    public int trapDifficultyTier = 0;

    [Header("Capture Window")]
    [Tooltip("Difficulty lever: how long a discovery node lives before it expires. Each tier guarantees a minimum life in seconds " +
             "(DiscoveryTrackNodeConfig: Onboarding 14, Gentle 10, Standard 7, Challenging 5, Mastery 3.5); the node then expires on the next loop boundary, " +
             "so tempo and loop length no longer change the difficulty. Standard = the default skill level (Ascending). See docs/design/DIFFICULTY_SCALE.md.")]
    public CaptureWindowTier captureWindow = CaptureWindowTier.Standard;

    [Header("Energy")]
    [Range(-1f, 3f), Tooltip("Difficulty lever: income ÷ demand for this motif's notes. Each burst's notes pay the fuel the discovering ship is estimated to need to collect them (open-space boosting + access carving from the motif's dust : notes ratio + each note's actual trap cost), × this. 1 = break even; 0.7 = tight (lean on wisps, voids and route choice); 1.5 = generous. −1 = VehicleConfig.defaultEnergyTightness. See docs/audits/ENERGY_AUDIT.md §9.")]
    public float energyTightness = -1f;

    /// <summary>The tightness this motif runs at (its own, else the fallback).</summary>
    public float ResolveEnergyTightness(float fallback) => energyTightness > 0f ? energyTightness : fallback;

    public enum TrapPlacementMode { Natural, Manual, Guided }

    /// <summary>Guided when a tier is set, else Manual when a trapped share is set, else Natural.</summary>
    public TrapPlacementMode TrapMode =>
        trapDifficultyTier > 0 ? TrapPlacementMode.Guided
        : trappedNoteShare01 >= 0f ? TrapPlacementMode.Manual
        : TrapPlacementMode.Natural;

    private void OnValidate() {
        if (trapDifficultyTier > 0 && trappedNoteShare01 >= 0f)
            Debug.LogWarning($"[MotifProfile] {name}: Trap Difficulty Tier ({trapDifficultyTier}) overrides Trapped Note Share ({trappedNoteShare01:0.00}). Set the share to -1 to silence this.", this);
        if (audio != null) audio.ValidateClipsAgainst(bpm, stepsPerLoop, this);
        if (!IsPlayable)
            Debug.LogWarning($"[MotifProfile:{name}] no roleNoteConfigs — this motif has no tracks and can't spawn a Star. " +
                             "Import its MIDI with Tools/Astral Planes/MIDI → Riff Importer (Target MotifProfile = this motif).");
    }

    /// <summary>Has at least one role to play. Without one the motif has no tracks and never spawns a Star.</summary>
    public bool IsPlayable => roleNoteConfigs != null && GetActiveRoles().Count > 0;

    /// <summary>
    /// True when a clip's length is a whole-number ratio of the phrase in either direction:
    /// a short clip loops N times underneath one phrase (phrase / N), or a long clip spans N
    /// phrases (phrase × N; DrumTrack swaps land on clip boundaries, so it stays on the grid).
    /// Only a non-integer ratio makes audio-bound and note-duration timing disagree.
    /// <paramref name="expectedDesc"/> names the nearest valid length, for warnings.
    /// </summary>
    public static bool ClipFitsPhrase(float clipSec, float phraseSec, out string expectedDesc)
    {
        expectedDesc = null;
        if (clipSec <= 0f || phraseSec <= 0f) return true;
        bool longer = clipSec >= phraseSec;
        int n = Mathf.Max(1, Mathf.RoundToInt(longer ? clipSec / phraseSec : phraseSec / clipSec));
        float expectedSec = longer ? phraseSec * n : phraseSec / n;
        float tol = Mathf.Max(0.02f, expectedSec * 0.02f);
        if (Mathf.Abs(clipSec - expectedSec) <= tol) return true;
        expectedDesc = longer ? $"{n} phrases = {expectedSec:F3}s" : $"1/{n} phrase = {expectedSec:F3}s";
        return false;
    }

    /// <summary>
    /// Returns the config to use for a given role and bin index. Governs note/riff CONTENT only —
    /// for the track's frozen instrument identity (soundfont, color, register), use
    /// GetInstrumentProfileForVoice instead, which pins one profile for the whole motif even when
    /// this method pools content from several competing profiles bin to bin.
    ///
    /// One config  → same config for every bin (only harmonic shift varies between bins).
    /// N configs, ByBin        → configs[binIndex % N] so each bin gets a distinct variation in round-robin order.
    /// N configs, RandomPerBin → one config drawn independently at random per bin, seeded from
    ///                           SessionGenome so the draw is stable for the whole play session
    ///                           but varies across separate playthroughs.
    ///
    /// Both modes are deterministic given (session, role, binIndex, voiceIndex): repeated calls with
    /// the same arguments always return the same config, which is essential for saturation detection
    /// and for DiscoveryTrackNode re-spawns being consistent with what was originally placed.
    /// </summary>
    public RoleMotifNoteSetConfig GetConfigForRoleAtBin(MusicalRole role, int binIndex, int totalBins, int voiceIndex = 0)
    {
        var matches = GatherMatches(role);
        if (matches == null || matches.Count == 0) return null;

        // Single config: same pattern every bin and every voice.
        if (matches.Count == 1) return matches[0];

        // ByVoice roles: voice 0 always gets config[0], voice 1 gets config[1], etc.
        // Bins within a voice all use the same authored RiffAsset (chord tone stays constant).
        // Read the mode off the actually-matched config's own profile, not an arbitrary
        // same-role profile from MusicalRoleProfileLibrary (which can differ from this motif's).
        if (matches[0].roleProfile != null && matches[0].roleProfile.configSelectionMode == RoleConfigSelectionMode.ByVoice)
        {
            int idx = Mathf.Abs(voiceIndex) % matches.Count;
            return matches[idx];
        }

        // RandomPerBin: independent random draw per bin, seeded from the session so it stays
        // consistent across every call site/re-application within one playthrough but varies
        // across separate playthroughs.
        if (matches[0].roleProfile != null && matches[0].roleProfile.configSelectionMode == RoleConfigSelectionMode.RandomPerBin)
        {
            var rng = SessionGenome.For($"{name}-{role}-bin{binIndex}-voice{voiceIndex}");
            return matches[rng.Next(matches.Count)];
        }

        // Default ByBin: deterministic round-robin so bin 0 → cfg[0], bin 1 → cfg[1], etc.
        int binIdx = Mathf.Abs(binIndex) % matches.Count;
        return matches[binIdx];
    }

    private List<RoleMotifNoteSetConfig> GatherMatches(MusicalRole role)
    {
        if (roleNoteConfigs == null || roleNoteConfigs.Count == 0) return null;
        List<RoleMotifNoteSetConfig> matches = null;
        for (int i = 0; i < roleNoteConfigs.Count; i++)
        {
            var cfg = roleNoteConfigs[i];
            if (cfg != null && cfg.role == role)
            {
                matches ??= new List<RoleMotifNoteSetConfig>();
                matches.Add(cfg);
            }
        }
        return matches;
    }

    /// <summary>
    /// Returns the single MusicalRoleProfile that plays this (role, voiceIndex) for the whole
    /// motif — the track's frozen instrument identity (soundfont, mixer routing, register,
    /// dust/visual color). Deliberately independent of GetConfigForRoleAtBin, which keeps
    /// pooling and drawing note/riff CONTENT from every competing config every bin regardless
    /// of which profile wins here.
    ///
    /// - Single distinct profile backing this (role, voiceIndex): returned directly, no randomness.
    /// - ByVoice mode: unaffected by winner selection — voice index maps 1:1 to its own config's
    ///   profile, same as GetConfigForRoleAtBin.
    /// - Multiple DISTINCT MusicalRoleProfile assets competing under ByBin/RandomPerBin: one is
    ///   picked ONCE per motif with EQUAL weight per distinct profile (not weighted by how many
    ///   configs/riffs a profile happens to author), via SessionGenome scoped WITHOUT binIndex so
    ///   the pick is stable for the motif's duration but varies session-to-session.
    /// </summary>
    public MusicalRoleProfile GetInstrumentProfileForVoice(MusicalRole role, int voiceIndex = 0)
    {
        var matches = GatherMatches(role);
        if (matches == null || matches.Count == 0) return null;
        if (matches.Count == 1) return matches[0].roleProfile;

        if (matches[0].roleProfile != null && matches[0].roleProfile.configSelectionMode == RoleConfigSelectionMode.ByVoice)
        {
            int idx = Mathf.Abs(voiceIndex) % matches.Count;
            return matches[idx].roleProfile;
        }

        // Dedup by distinct profile IDENTITY (not by config count) so authoring more riffs under
        // one profile doesn't skew its odds of winning the instrument slot.
        var distinctProfiles = new List<MusicalRoleProfile>();
        foreach (var cfg in matches)
        {
            if (cfg.roleProfile != null && !distinctProfiles.Contains(cfg.roleProfile))
                distinctProfiles.Add(cfg.roleProfile);
        }
        if (distinctProfiles.Count <= 1)
            return distinctProfiles.Count == 1 ? distinctProfiles[0] : matches[0].roleProfile;

        // Scope excludes binIndex on purpose: one stable answer for the whole motif.
        var rng = SessionGenome.For($"{name}-{role}-voice{voiceIndex}-instrument");
        return distinctProfiles[rng.Next(distinctProfiles.Count)];
    }

    /// <summary>
    /// Returns distinct MusicalRoles present in roleNoteConfigs, in first-appearance order.
    /// Order matters for territory only on Tunnels mazes, where the first role becomes the Ridge
    /// (dust at both ends of the long axis). Territory size comes from note density, not order.
    /// </summary>
    public List<MusicalRole> GetActiveRoles()
    {
        var seen = new HashSet<MusicalRole>();
        var result = new List<MusicalRole>();
        for (int i = 0; i < roleNoteConfigs.Count; i++)
        {
            var cfg = roleNoteConfigs[i];
            if (cfg != null && cfg.role != MusicalRole.None && seen.Add(cfg.role))
                result.Add(cfg.role);
        }
        return result;
    }

    /// <summary>
    /// Base color of each active role (see GetActiveRoles()), in the same order, pulled from
    /// this motif's own roleNoteConfigs entries — not MusicalRoleProfileLibrary — so it always
    /// matches whatever profile this motif actually plays.
    /// </summary>
    public List<Color> GetActiveRoleColors()
    {
        var roles = GetActiveRoles();
        var colors = new List<Color>(roles.Count);
        foreach (var role in roles)
        {
            for (int i = 0; i < roleNoteConfigs.Count; i++)
            {
                var cfg = roleNoteConfigs[i];
                if (cfg != null && cfg.role == role && cfg.roleProfile != null)
                {
                    colors.Add(cfg.roleProfile.GetBaseColor());
                    break;
                }
            }
        }
        return colors;
    }

    /// <summary>
    /// Returns distinct (role, voiceIndex) voices present in roleNoteConfigs, in first-appearance
    /// role order. A role only produces more than one voice (index &gt; 0) when it has multiple
    /// configs AND its profile's configSelectionMode is ByVoice — the same flag GetConfigForRoleAtBin
    /// and InstrumentTrackController.ResolveMotifRoleProfile already use to pin per-voice configs, so
    /// what the player hears (voice-panned chord identity) and what they'll see (maze territory) stay
    /// consistent. ByBin and RandomPerBin roles always give a single voice 0; a ByVoice role with N
    /// configs gives N voices (e.g. Opalite's Rhythm).
    /// </summary>
    public List<RoleVoiceKey> GetActiveVoices()
    {
        var configsByRole = new Dictionary<MusicalRole, List<RoleMotifNoteSetConfig>>();
        var roleOrder = new List<MusicalRole>();
        for (int i = 0; i < roleNoteConfigs.Count; i++)
        {
            var cfg = roleNoteConfigs[i];
            if (cfg == null || cfg.role == MusicalRole.None) continue;
            if (!configsByRole.TryGetValue(cfg.role, out var list))
            {
                list = new List<RoleMotifNoteSetConfig>();
                configsByRole[cfg.role] = list;
                roleOrder.Add(cfg.role);
            }
            list.Add(cfg);
        }

        var result = new List<RoleVoiceKey>();
        foreach (var role in roleOrder)
        {
            var configs = configsByRole[role];
            bool byVoice = configs.Count > 1 && configs[0].roleProfile != null
                && configs[0].roleProfile.configSelectionMode == RoleConfigSelectionMode.ByVoice;
            if (!byVoice) { result.Add(new RoleVoiceKey(role, 0)); continue; }
            for (int v = 0; v < configs.Count; v++) result.Add(new RoleVoiceKey(role, v));
        }
        return result;
    }

}

/// <summary>One entry of MotifProfile.starPersonalities.</summary>
[Serializable]
public class WeightedStarBehavior
{
    public PhaseStarBehaviorProfile profile;
    [Min(0f)] public float weight = 1f;
}
