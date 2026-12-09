using UnityEngine;

/// <summary>
/// How a discovery node looks: outline sprite and the character animation (spin, face turn, wobble),
/// plus the SuperNode's face turn and wobble.
/// Nothing here changes how the node moves or what it does; that lives on DiscoveryTrackNodeConfig and
/// the per-role DiscoveryTrackNodeLocomotionProfile. One asset (Resources/Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig).
/// (docs/audits/SO_GAMEPLAY_PRESENTATION_AUDIT.md)
/// </summary>
[CreateAssetMenu(fileName = "DiscoveryNodeLookConfig", menuName = "Astral Planes/Discovery Nodes/Discovery Node Look Config")]
public class DiscoveryNodeLookConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig";
    private static DiscoveryNodeLookConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig, else field defaults. Never null.</summary>
    public static DiscoveryNodeLookConfig OrDefault(DiscoveryNodeLookConfig assigned, Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<DiscoveryNodeLookConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[DiscoveryNodeLookConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<DiscoveryNodeLookConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    [Header("Visual")]
    [Tooltip("Outline sprite override for Rhythm-role nodes. All other roles keep the default outline sprite.")]
    public Sprite outlineSpriteRhythm;

    // ── Used by DiscoveryTrackNodeCharacterVis (rotates sprite pivots only; the collider does not turn) ──
    [Header("Visual: Character Animation")]
    [Tooltip("Spin speed (deg/s) of the inner sprite while the node is 'thinking' (choosing a direction).")]
    public float defaultThinkingSpinDegPerSec = 480f;
    [Tooltip("How fast (deg/s) the node's face turns toward its travel direction.")]
    public float defaultFaceTurnDegPerSec = 420f;
    [Tooltip("Peak wobble angle (degrees) while moving.")]
    public float defaultWobbleDeg = 12f;
    [Tooltip("Wobble frequency (Hz) from slow (x) to full speed (y).")]
    public Vector2 wobbleHzRange = new Vector2(2.5f, 4.5f);
    [Tooltip("Inner pivot counter-rotation as a fraction of the outer wobble (negative = opposite direction).")]
    public float innerCounterFactor = -0.4f;
    [Tooltip("Spin multiplier while the node is fleeing / escaping.")]
    public float escapeSpinBoost = 1.2f;

    // ── Used by SuperNodeTrackNode (rotates its Sprite Pivot child only; the root and its collider do not turn) ──
    [Header("Visual: SuperNode")]
    [Tooltip("How fast (deg/s) the SuperNode's sprite turns toward its travel direction.")]
    public float superNodeFaceTurnRate = 420f;
    [Tooltip("Peak SuperNode wobble angle (degrees).")]
    public float superNodeWobbleDeg = 12f;
    [Tooltip("SuperNode wobble frequency (Hz) from stopped (x) to SuperNodeTrackNodeConfig.maxSpeed (y).")]
    public Vector2 superNodeWobbleHzRange = new Vector2(2.5f, 4.5f);
}
