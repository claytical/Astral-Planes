using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Score maze (gameplay): the path-choice interstitial's walls are drawn from the motif the players
/// just finished, as a piano roll (step → x, pitch → y), one stroke per note in its role's shape.
/// Everything here changes where walls stand. The reactions/colours live on InterstitialScoreLookConfig.
/// One asset (Resources/Config/Dust & Maze/Gameplay/InterstitialScoreConfig), read by CosmicDustGenerator
/// (CosmicDustGenerator.InterstitialScore.cs → InterstitialScoreLayout).
/// </summary>
[CreateAssetMenu(fileName = "InterstitialScoreConfig", menuName = "Astral Planes/Dust & Maze/Interstitial Score Config")]
public class InterstitialScoreConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Dust & Maze/Gameplay/InterstitialScoreConfig";
    private static InterstitialScoreConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Dust & Maze/Gameplay/InterstitialScoreConfig, else field defaults. Never null.</summary>
    public static InterstitialScoreConfig OrDefault(InterstitialScoreConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<InterstitialScoreConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[InterstitialScoreConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<InterstitialScoreConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    [System.Serializable]
    public struct RoleStroke
    {
        public MusicalRole role;
        [Tooltip("Wall rows per note (centred on the note's pitch row).")]
        [Min(1)] public int thicknessRows;
        [Tooltip("On: the stroke runs the note's full duration. Off: a stub of stubCols at the onset.")]
        public bool sustain;
        [Tooltip("Stub length in columns when sustain is off.")]
        [Min(1)] public int stubCols;
        [Tooltip("Notes of this role starting on the same step are joined vertically (chords read as blocks), " +
                 "when no more than maxChordJoinRows apart.")]
        public bool chordJoin;
        [Tooltip("A line runs from the end of each note to the start of the next note of this role (melody contour).")]
        public bool contourLine;

        public RoleStroke(MusicalRole role, int thicknessRows, bool sustain, int stubCols, bool chordJoin, bool contourLine)
        {
            this.role = role; this.thicknessRows = thicknessRows; this.sustain = sustain;
            this.stubCols = stubCols; this.chordJoin = chordJoin; this.contourLine = contourLine;
        }
    }

    [Header("Score maze")]
    [Tooltip("Off: the interstitial is the old blind Tunnels maze in inertBlockTint.")]
    public bool enabled = true;

    [Header("Layout")]
    [Tooltip("Free cells kept between the outer wall and the score on every side.")]
    [Min(0)] public int edgeMarginCells = 1;
    [Tooltip("Most grid rows per semitone. Fewer when the motif's pitch range doesn't fit; never fewer than 1 " +
             "unless the range is taller than the grid (then pitch is scaled to fit).")]
    [Range(1, 4)] public int rowsPerSemitoneMax = 2;
    [Tooltip("Chord joins are skipped between notes further apart than this many rows (no full-height walls).")]
    [Min(1)] public int maxChordJoinRows = 6;

    [Header("Density (note count)")]
    [Tooltip("Below this share of interior cells as wall, strokes are thickened one row at a time.")]
    [Range(0f, 1f)] public float minCoverage01 = 0.18f;
    [Tooltip("Above this share, strokes thin to one row, then the quietest Groove/Rhythm stubs drop out.")]
    [Range(0f, 1f)] public float maxCoverage01 = 0.45f;
    [Min(0)] public int maxDilatePasses = 2;

    [Header("Grow-in")]
    [Tooltip("Walls grow in left → right (the score plays itself in) instead of in random order.")]
    public bool growInStepOrder = true;

    [Header("Role strokes")]
    public List<RoleStroke> roleStrokes = new List<RoleStroke>
    {
        new RoleStroke(MusicalRole.Bass,    2, true,  1, false, false),
        new RoleStroke(MusicalRole.Harmony, 1, true,  1, true,  false),
        new RoleStroke(MusicalRole.Lead,    1, true,  1, false, true),
        new RoleStroke(MusicalRole.Groove,  1, false, 2, false, false),
        new RoleStroke(MusicalRole.Rhythm,  2, false, 2, false, false),
    };

    public RoleStroke GetStroke(MusicalRole role)
    {
        if (roleStrokes != null)
            for (int i = 0; i < roleStrokes.Count; i++)
                if (roleStrokes[i].role == role) return roleStrokes[i];
        return new RoleStroke(role, 1, true, 1, false, false);
    }
}
