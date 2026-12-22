using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Score maze (look): how the hardened role walls of the path-choice interstitial look and move.
/// Each note of the finished loop re-fires on its step as its role's reaction in its own stroke
/// (InterstitialScoreAnimator); between notes each role keeps an idle motion. Nothing here moves a wall.
/// One asset (Resources/Config/Dust & Maze/Visual/InterstitialScoreLookConfig).
/// </summary>
[CreateAssetMenu(fileName = "InterstitialScoreLookConfig", menuName = "Astral Planes/Dust & Maze/Interstitial Score Look Config")]
public class InterstitialScoreLookConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Dust & Maze/Visual/InterstitialScoreLookConfig";
    private static InterstitialScoreLookConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Dust & Maze/Visual/InterstitialScoreLookConfig, else field defaults. Never null.</summary>
    public static InterstitialScoreLookConfig OrDefault(InterstitialScoreLookConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<InterstitialScoreLookConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[InterstitialScoreLookConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<InterstitialScoreLookConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    public enum Reaction
    {
        None,
        Swell,       // heavy block-size swell + deep flash, ripples into neighbouring walls of the role
        ChordBloom,  // whole stroke glows in its chord-voice colour for the note's length
        Spark,       // a bright head runs along the stroke (and its contour line) over the note's length
        Bounce,      // quick swell-and-snap, alternate cells offset
        Tick,        // crisp short flash, no swell
    }

    public enum Idle
    {
        None,
        Breathe,     // every cell of the role swells slowly once per period
        HueDrift,    // a share of cells drift toward one of the role's chord-voice colours each period
        Twinkle,     // a few random cells glint every step
        Sway,        // alternate columns lean (small swell) on each period
        OffbeatTick, // a share of cells tick halfway through each period
    }

    [System.Serializable]
    public class RoleLook
    {
        public MusicalRole role;

        [Header("Note reaction")]
        public Reaction reaction = Reaction.Tick;
        [Tooltip("Peak block-size multiplier at full velocity (Swell / ChordBloom / Bounce).")]
        [Min(1f)] public float swellPeak = 1.2f;
        [Min(0.01f)] public float riseSeconds = 0.05f;
        [Tooltip("Fall/decay seconds. 0 = the note's own length.")]
        [Min(0f)] public float fallSeconds = 0f;
        [Tooltip("Flash length. 0 = the note's own length.")]
        [Min(0f)] public float flashSeconds = 0f;
        [Tooltip("How far the flash goes from the role colour toward white, at full velocity.")]
        [Range(0f, 1f)] public float flashWhiteMix01 = 0.25f;
        [Tooltip("Clamp on 'the note's own length'.")]
        [Min(0.02f)] public float minSeconds = 0.15f;
        [Min(0.02f)] public float maxSeconds = 2f;
        [Tooltip("Swell only: cells of the same role this far from the stroke echo it, weaker and later.")]
        [Min(0)] public int rippleCells = 0;
        [Min(0f)] public float rippleDelaySeconds = 0.06f;
        [Tooltip("Bounce: delay on every other cell. Spark: flash length of each cell the head passes.")]
        [Min(0f)] public float staggerSeconds = 0.04f;

        [Header("Idle (between notes)")]
        public Idle idle = Idle.None;
        [Tooltip("Steps per idle cycle (16 = one bar on a 16th grid).")]
        [Min(1)] public int idlePeriodSteps = 4;
        [Tooltip("Breathe/Sway: extra block size (0.06 = +6%). HueDrift/Twinkle/OffbeatTick: colour mix 0..1.")]
        [Min(0f)] public float idleAmount = 0.06f;
        [Tooltip("Share of the role's cells an idle cycle touches (HueDrift, Twinkle, OffbeatTick).")]
        [Range(0f, 1f)] public float idleShare01 = 0.2f;
    }

    [Header("Legibility: hardened walls")]
    [Tooltip("How far a wall's role colour is darkened toward black at rest (the hardened state). " +
             "Notes flash it back up to the full role colour.")]
    [Range(0f, 1f)] public float hardenedDarken01 = 0.45f;

    [Header("Visual: per-role motion")]
    public List<RoleLook> roles = new List<RoleLook>
    {
        new RoleLook { role = MusicalRole.Bass,    reaction = Reaction.Swell,      swellPeak = 1.35f, riseSeconds = 0.06f, flashWhiteMix01 = 0.15f,
                       minSeconds = 0.25f, maxSeconds = 2.5f, rippleCells = 3, rippleDelaySeconds = 0.06f,
                       idle = Idle.Breathe,  idlePeriodSteps = 16, idleAmount = 0.06f },
        new RoleLook { role = MusicalRole.Harmony, reaction = Reaction.ChordBloom, swellPeak = 1.12f, riseSeconds = 0.1f,  flashWhiteMix01 = 0.1f,
                       minSeconds = 0.4f,  maxSeconds = 3f,
                       idle = Idle.HueDrift, idlePeriodSteps = 8,  idleAmount = 0.5f, idleShare01 = 0.2f },
        new RoleLook { role = MusicalRole.Lead,    reaction = Reaction.Spark,      flashWhiteMix01 = 0.5f, staggerSeconds = 0.3f,
                       minSeconds = 0.15f, maxSeconds = 2f,
                       idle = Idle.Twinkle,  idlePeriodSteps = 1,  idleAmount = 0.4f, idleShare01 = 0.02f },
        new RoleLook { role = MusicalRole.Groove,  reaction = Reaction.Bounce,     swellPeak = 1.25f, riseSeconds = 0.03f, fallSeconds = 0.18f,
                       flashSeconds = 0.2f, flashWhiteMix01 = 0.25f, staggerSeconds = 0.04f,
                       idle = Idle.Sway,     idlePeriodSteps = 4,  idleAmount = 0.05f },
        new RoleLook { role = MusicalRole.Rhythm,  reaction = Reaction.Tick,       flashSeconds = 0.12f, flashWhiteMix01 = 0.6f,
                       idle = Idle.OffbeatTick, idlePeriodSteps = 4, idleAmount = 0.3f, idleShare01 = 0.15f },
    };

    private static readonly RoleLook s_fallback = new RoleLook();

    public RoleLook For(MusicalRole role)
    {
        if (roles != null)
            for (int i = 0; i < roles.Count; i++)
                if (roles[i] != null && roles[i].role == role) return roles[i];
        return s_fallback;
    }
}
