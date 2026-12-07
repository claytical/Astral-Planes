using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [MOTION:HOP] diagnostic (STAR_NODE_MOTION_AUDIT). Called once per FixedUpdate by each grid
/// mover with its position at the previous call: logs when the body moved more than one cell in
/// one tick (teleport/snap) or its centre crossed a dust cell (passed through a wall). Covers the
/// physics step plus any position writes made since the last call. VerboseLogging only;
/// rate-limited per body.
/// </summary>
public static class MotionHopProbe
{
    private const float kMinLogInterval = 0.25f;
    private static readonly Dictionary<Object, float> s_lastLog = new();

    public static bool Enabled => GameFlowManager.VerboseLogging;

    /// <summary>Returns true when a hop was logged.</summary>
    public static bool Check(Object owner, string kind, Vector2 from, Vector2 to, string flags)
    {
        if (!Enabled || owner == null) return false;
        var gfm = GameFlowManager.Instance;
        var drum = gfm != null ? gfm.activeDrumTrack : null;
        if (drum == null) return false;

        Vector2Int a = drum.WorldToGridPosition(from);
        Vector2Int b = drum.WorldToGridPosition(to);
        if (a == b) return false;

        string what = null;
        int cheb = Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        if (cheb > 1)
            what = $"jump{cheb}";
        else if (CentreCrossesDust(drum, from, to, a))
            what = drum.HasDustAt(b) ? "into-dust" : "through-dust";
        if (what == null) return false;

        var id = owner;
        float now = Time.time;
        if (s_lastLog.TryGetValue(id, out float last) && now - last < kMinLogInterval) return false;
        s_lastLog[id] = now;

        Debug.Log($"[MOTION:HOP] owner={kind}:{owner.name} {what} {a}->{b} dist={(to - from).magnitude:0.00} {flags}", owner);
        return true;
    }

    // Centre-line only (no corner rule — rounding a corner past one open side is legal).
    private static bool CentreCrossesDust(DrumTrack drum, Vector2 from, Vector2 to, Vector2Int startCell)
    {
        Vector2 d = to - from;
        int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) * 8f), 1, 128);
        for (int i = 1; i <= steps; i++)
        {
            Vector2Int c = drum.WorldToGridPosition(Vector2.Lerp(from, to, (float)i / steps));
            if (c != startCell && drum.HasDustAt(c)) return true;
        }
        return false;
    }
}
