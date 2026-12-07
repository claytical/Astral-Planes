using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enclosure rule for intentional (sealed) trap notes (TRAPPED_NOTES_AUDIT.md §8.7, change 4).
/// Pure: the runtime spawner and the editor Motif Trap Difficulty report both call it.
///
/// A note sealed in a thin strip of dust (open on two or more sides) reads as a token hanging
/// over leftover dust, not as trapped (playtest 12-07, Adventure Awaits). So a sealed cell must
/// have at least <c>minSides</c> of its 4 sides enclosed — dust, a hard cell, or the grid edge.
/// Where it doesn't, the open neighbours are padded with filler dust, except the EXIT side: the
/// open neighbour on the cheapest extraction route, kept open so the trap stays one carve from
/// where a ship already is and its booked cost doesn't move. Pads go on the costliest open
/// sides first. If padding can't reach <c>minSides</c>, the cell isn't sealable.
/// </summary>
public static class TrapEnclosure
{
    private static readonly Vector2Int[] kDirs =
        { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    private static readonly List<(Vector2Int cell, float cost)> s_open = new(4);

    /// <param name="cell">The dust cell the note would be sealed in.</param>
    /// <param name="encloses">Dust or hard cell (called for in-grid neighbours only).</param>
    /// <param name="canPad">An open in-grid neighbour may receive filler dust.</param>
    /// <param name="routeCost">Extraction route cost of an open neighbour (lower = better exit).</param>
    /// <param name="pads">Cleared, then filled with the cells to pad (empty when already enclosed).</param>
    /// <param name="exit">The open side left as the way in (cell itself when fully enclosed).</param>
    /// <returns>True when the cell is (or can be padded to be) enclosed on at least minSides sides.</returns>
    public static bool Plan(
        Vector2Int cell, int gridW, int gridH, int minSides,
        Func<Vector2Int, bool> encloses, Func<Vector2Int, bool> canPad, Func<Vector2Int, float> routeCost,
        List<Vector2Int> pads, out Vector2Int exit)
    {
        pads?.Clear();
        exit = cell;
        minSides = Mathf.Clamp(minSides, 0, 4);

        int enclosed = 0;
        s_open.Clear();
        for (int k = 0; k < 4; k++)
        {
            var n = cell + kDirs[k];
            if (n.x < 0 || n.y < 0 || n.x >= gridW || n.y >= gridH || encloses(n)) { enclosed++; continue; }
            s_open.Add((n, routeCost != null ? routeCost(n) : 0f));
        }
        if (s_open.Count == 0) return enclosed >= minSides;

        // Cheapest open side first: index 0 is the exit. Ties → fixed direction order (stable).
        for (int i = 1; i < s_open.Count; i++)
        {
            var x = s_open[i];
            int j = i - 1;
            while (j >= 0 && s_open[j].cost > x.cost) { s_open[j + 1] = s_open[j]; j--; }
            s_open[j + 1] = x;
        }
        exit = s_open[0].cell;

        int need = minSides - enclosed;
        if (need <= 0) return true;

        // Pad the costliest open sides first (never the exit).
        for (int i = s_open.Count - 1; i >= 1 && need > 0; i--)
        {
            var n = s_open[i].cell;
            if (canPad != null && !canPad(n)) continue;
            pads?.Add(n);
            need--;
        }
        if (need > 0) { pads?.Clear(); return false; }
        return true;
    }

    /// <summary><see cref="Plan"/> over an <see cref="ExtractionCostField"/>: encloses = dust or hard,
    /// exit = lowest <see cref="ExtractionCostField.RouteCost"/>.</summary>
    public static bool PlanOnField(
        ExtractionCostField field, Vector2Int cell, int minSides, Func<Vector2Int, bool> canPad,
        List<Vector2Int> pads, out Vector2Int exit)
    {
        exit = cell;
        pads?.Clear();
        if (field == null || !field.IsBuilt || !field.IsDust(cell)) return false;
        return Plan(cell, field.Width, field.Height, minSides,
            n => field.IsDust(n) || field.IsHard(n), canPad, field.RouteCost, pads, out exit);
    }
}
