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

    private static readonly Queue<Vector2Int> s_fpQueue = new(64);
    private static readonly HashSet<Vector2Int> s_fpSeen = new();

    /// <summary>
    /// Room for a ship in the open pocket around <paramref name="start"/>: the number of N×N ship
    /// positions (anchor = bottom-left cell) that cover <paramref name="start"/> or connect to one
    /// that does by single-cell steps, counting at most <paramref name="cap"/>. A cell is open when
    /// it is on-grid, dust-free and passes <paramref name="isOpen"/> (e.g. inside the play frame).
    /// A one-cell strip along the grid edge measures 0 for N ≥ 2, however long it is: no hull fits.
    /// <paramref name="intoCells"/> (optional) is cleared and receives every cell a counted
    /// position covers.
    /// </summary>
    public static int MeasureFootprint(DrumTrack drum, Vector2Int start, int n, int cap,
                                       Func<Vector2Int, bool> isOpen, HashSet<Vector2Int> intoCells = null)
    {
        intoCells?.Clear();
        if (drum == null || cap <= 0) return 0;
        n = Mathf.Max(1, n);
        int w = drum.GetSpawnGridWidth();
        int h = drum.GetSpawnGridHeight();
        if (!InGrid(start, w, h)) return 0;

        bool Open(Vector2Int c) => InGrid(c, w, h) && !drum.HasDustAt(c) && (isOpen == null || isOpen(c));
        bool Fits(Vector2Int a)
        {
            for (int dx = 0; dx < n; dx++)
                for (int dy = 0; dy < n; dy++)
                    if (!Open(new Vector2Int(a.x + dx, a.y + dy))) return false;
            return true;
        }

        s_fpQueue.Clear();
        s_fpSeen.Clear();
        for (int dx = 0; dx < n; dx++)
            for (int dy = 0; dy < n; dy++)
            {
                var a = new Vector2Int(start.x - dx, start.y - dy);
                if (s_fpSeen.Add(a) && Fits(a)) s_fpQueue.Enqueue(a);
            }

        int size = 0;
        while (s_fpQueue.Count > 0 && size < cap)
        {
            var a = s_fpQueue.Dequeue();
            size++;
            if (intoCells != null)
                for (int dx = 0; dx < n; dx++)
                    for (int dy = 0; dy < n; dy++)
                        intoCells.Add(new Vector2Int(a.x + dx, a.y + dy));
            foreach (var d in DustGridMath.Dirs4)
            {
                var nb = a + d;
                if (s_fpSeen.Add(nb) && Fits(nb)) s_fpQueue.Enqueue(nb);
            }
        }
        s_fpQueue.Clear();
        s_fpSeen.Clear();
        return size;
    }

    private static bool InGrid(Vector2Int c, int w, int h) => c.x >= 0 && c.y >= 0 && c.x < w && c.y < h;
}
