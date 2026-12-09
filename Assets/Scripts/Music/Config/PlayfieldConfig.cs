using UnityEngine;

/// <summary>
/// The playfield: how many grid cells fit the screen (cell size, UI bands, aspect scaling) and the
/// on-beat window for collectable pickups. Moved out of DrumTrackConfig, which is now drum audio only.
/// One asset (Resources/Config/Music/Gameplay/PlayfieldConfig), read by DrumTrack / DrumTrackGridMapper and the editor
/// reports. (docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md)
/// </summary>
[CreateAssetMenu(fileName = "PlayfieldConfig", menuName = "Astral Planes/Music/Tracks & Mix/Playfield Config")]
public class PlayfieldConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Music/Gameplay/PlayfieldConfig";
    private static PlayfieldConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Music/Gameplay/PlayfieldConfig, else field defaults. Never null.</summary>
    public static PlayfieldConfig OrDefault(PlayfieldConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<PlayfieldConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[PlayfieldConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<PlayfieldConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    [Header("Grid Sizing")]
    [Tooltip("Reference screen width (px) for grid auto-sizing; with Reference Columns this fixes the cell size in pixels.")]
    public int referenceWidthPx = 1920;
    [Tooltip("Number of grid columns at the reference width. Cell px = Reference Width Px / Reference Columns.")]
    public int referenceColumns = 36;
    [Tooltip("Pixels reserved at the bottom of the screen (note visualizer strip) that the play area must not cover.")]
    public int uiBottomPaddingPx = 160;
    [Tooltip("Pixels reserved at the top of the screen that the play area must not cover.")]
    public int uiTopPaddingPx = 52;
    [Tooltip("Extra world-unit inset applied to each edge of the play area.")]
    public float gridPadding = 0f;
    [Tooltip("Compute grid columns/rows from the screen size using the reference values above.")]
    public bool autoSizeSpawnGridToScreen = true;
    [Tooltip("Freeze the play area once computed so a resolution/camera change mid-session doesn't shift the grid.")]
    public bool lockPlayAreaAfterInit = true;
    [Tooltip("Scale the column count with the screen aspect ratio (Reference Columns at the reference aspect) so cells stay square and ultrawide screens get extra playfield instead of stretched cells.")]
    public bool scaleColumnsWithAspect = true;
    [Tooltip("Minimum grid width. A window narrower than this many columns keeps them and is letterboxed, so dust, vehicles and UI all scale down together (36 ≈ 16:10 / Steam Deck).")]
    [Min(2)] public int minColumns = 36;
    [Tooltip("Maximum grid width (32:9 ≈ 71). Wider screens are pillarboxed.")]
    [Min(2)] public int maxColumns = 80;

    [Header("Beat Timing")]
    [Tooltip("Width (in steps) of the on-beat timing window used when judging collectable pickup timing.")]
    public float timingWindowSteps = 0.25f;
}
