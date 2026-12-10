using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The open (dust-free) pocket around a cell: the 4-connected flood of cells with no dust
/// (<see cref="DrumTrack.HasDustAt"/>, which counts Cosmic Blocks), stopped at a cap so it stays
/// cheap. Used by Star spawning, the Star entrance and the sealed-Star escape
/// (STAR_NODE_MOTION_AUDIT S14).
/// </summary>
public static class DustOpenPocket
{
    private static readonly Queue<Vector2Int> s_queue = new(64);
    private static readonly HashSet<Vector2Int> s_seen = new();

    /// <summary>
    /// Size of the open pocket containing <paramref name="start"/>, counting at most
    /// <paramref name="cap"/> cells (0 when <paramref name="start"/> itself has dust or is off-grid).
    /// <paramref name="into"/> (optional) is cleared and receives the cells visited.
    /// <paramref name="touches"/> (optional) is tested on every visited cell and its 4 neighbours;
    /// <paramref name="touched"/> is true if it ever matched.
    /// </summary>
    public static int Measure(DrumTrack drum, Vector2Int start, int cap, HashSet<Vector2Int> into,
                              Func<Vector2Int, bool> touches, out bool touched)
    {
        touched = false;
        into?.Clear();
        if (drum == null || cap <= 0) return 0;
        int w = drum.GetSpawnGridWidth();
        int h = drum.GetSpawnGridHeight();
        if (!InGrid(start, w, h) || drum.HasDustAt(start)) return 0;

        s_queue.Clear();
        s_seen.Clear();
        s_seen.Add(start);
        s_queue.Enqueue(start);
        int size = 0;
        while (s_queue.Count > 0 && size < cap)
        {
            var c = s_queue.Dequeue();
            size++;
            into?.Add(c);
            if (touches != null && !touched && touches(c)) touched = true;
            foreach (var d in DustGridMath.Dirs4)
            {
                var nb = c + d;
                if (!InGrid(nb, w, h)) continue;
                if (touches != null && !touched && touches(nb)) touched = true;
                if (!s_seen.Add(nb) || drum.HasDustAt(nb)) continue;
                s_queue.Enqueue(nb);
            }
        }
        s_queue.Clear();
        s_seen.Clear();
        return size;
    }

    public static int Measure(DrumTrack drum, Vector2Int start, int cap, HashSet<Vector2Int> into = null)
        => Measure(drum, start, cap, into, null, out _);

    private static bool InGrid(Vector2Int c, int w, int h) => c.x >= 0 && c.y >= 0 && c.x < w && c.y < h;
}
