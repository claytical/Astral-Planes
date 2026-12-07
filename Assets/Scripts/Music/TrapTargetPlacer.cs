using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tier-guided trap placement scorer (trap difficulty plan, Stage 4). Pure: the runtime spawner
/// and the editor Motif Trap Difficulty report both call it, so the report's Guided numbers are
/// what play does on the same field.
///
/// Candidates are every cell within <c>radius</c> of the placement the music already chose
/// (the musical cell after the spawner's collision scan). Each is scored on the extraction-cost
/// field, cheapest first:
///   score = |cost − wanted| / max(1, wanted) + displacementWeight × distance / radius
/// then validated in score order with the caller's placement rules (the expensive physics check
/// runs only for the few candidates that get that far). Never picks an Inaccessible cell and
/// never looks past the radius. If nothing in range is valid, the musical placement stands.
/// </summary>
public static class TrapTargetPlacer
{
    private struct Candidate
    {
        public Vector2Int cell;
        public float cost;
        public float score;
        public int d2;
    }

    private static readonly List<Candidate> s_scratch = new List<Candidate>(64);
    // Ties: nearer first, then by cell, so the pick is deterministic (List.Sort is unstable).
    private static readonly Comparison<Candidate> s_byScore = (a, b) =>
    {
        int c = a.score.CompareTo(b.score);
        if (c != 0) return c;
        c = a.d2.CompareTo(b.d2);
        if (c != 0) return c;
        c = a.cell.x.CompareTo(b.cell.x);
        return c != 0 ? c : a.cell.y.CompareTo(b.cell.y);
    };

    /// <summary>Extraction cost the budget books for a sample: 0 when Free, the route cost when trapped.</summary>
    public static float CostOf(in ExtractionSample s) => s.IsTrapped ? s.cost : 0f;

    /// <param name="origin">The placement the music already chose; assumed valid by the caller.</param>
    /// <param name="sample">Extraction sample for a cell (the live or editor field).</param>
    /// <param name="isValid">The caller's placement rules for a cell other than <paramref name="origin"/>.</param>
    /// <param name="chosen">Best valid cell (origin when nothing better is valid).</param>
    /// <param name="chosenCost">Its booked cost (see <see cref="CostOf"/>).</param>
    /// <param name="fallback">True when the chosen cost misses <paramref name="wanted"/> by more than the tolerance.</param>
    public static void Choose(
        Vector2Int origin, int radius, int gridW, int gridH,
        float wanted, float displacementWeight, float fallbackTolerance,
        Func<Vector2Int, ExtractionSample> sample, Func<Vector2Int, bool> isValid,
        out Vector2Int chosen, out float chosenCost, out bool fallback)
    {
        int r = Mathf.Max(1, radius);
        float norm = Mathf.Max(1f, wanted);
        s_scratch.Clear();
        for (int dx = -r; dx <= r; dx++)
        for (int dy = -r; dy <= r; dy++)
        {
            int d2 = dx * dx + dy * dy;
            if (d2 > r * r) continue;
            var gp = new Vector2Int(origin.x + dx, origin.y + dy);
            if (gp.x < 0 || gp.y < 0 || gp.x >= gridW || gp.y >= gridH) continue;
            var s = sample(gp);
            if (s.kind == ExtractionKind.Inaccessible) continue;
            float cost = CostOf(s);
            s_scratch.Add(new Candidate
            {
                cell = gp,
                cost = cost,
                d2 = d2,
                score = Mathf.Abs(cost - wanted) / norm + displacementWeight * Mathf.Sqrt(d2) / r,
            });
        }
        s_scratch.Sort(s_byScore);

        chosen = origin;
        chosenCost = CostOf(sample(origin));
        bool found = false;
        for (int i = 0; i < s_scratch.Count; i++)
        {
            var c = s_scratch[i];
            if (c.cell != origin && !isValid(c.cell)) continue;
            chosen = c.cell;
            chosenCost = c.cost;
            found = true;
            break;
        }
        fallback = !found || Mathf.Abs(chosenCost - wanted) > fallbackTolerance * norm;
        s_scratch.Clear();
    }
}
