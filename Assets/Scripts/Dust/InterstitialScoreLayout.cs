using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The completed motif as a wall layout: a piano roll of the loop. Built by InterstitialScoreLayout,
/// owned by CosmicDustGenerator for the life of one path-choice interstitial, animated by
/// InterstitialScoreAnimator.
/// </summary>
public sealed class InterstitialScore
{
    public struct Cell
    {
        public MusicalRole role;
        public int voice;
        public int note;    // index into Notes; -1 = outer-wall cell (idle only)
    }

    public sealed class Note
    {
        public MusicalRole role;
        public int voice;          // order within its role's chord on that step (0 = lowest)
        public int step;           // snapshot step, 0..TotalSteps-1
        public float durSteps;
        public float vel01;
        public int pitch;
        public int x0, x1, y;      // stroke span (x1 inclusive) and pitch row
        public readonly List<Vector2Int> Cells = new List<Vector2Int>(); // owned cells, x-major order
    }

    public readonly Dictionary<Vector2Int, Cell> Cells = new Dictionary<Vector2Int, Cell>();
    public readonly List<Note> Notes = new List<Note>();
    public List<Note>[] NotesByStep;
    public readonly Dictionary<MusicalRole, List<Vector2Int>> CellsByRole = new Dictionary<MusicalRole, List<Vector2Int>>();
    public readonly Dictionary<MusicalRole, MusicalRoleProfile> Profiles = new Dictionary<MusicalRole, MusicalRoleProfile>();
    public int TotalSteps;
    public float StepSeconds;

    // Diagnostics ([MAZE:SCORE])
    public float CoverageBefore, CoverageAfter;
    public int DilatePasses, DroppedNotes;
    public bool Thinned;

    /// <summary>The role's full colour for a voice: chordVoiceColors[voice-1] for voice ≥ 1 when the role
    /// has them, else its dust base colour. Alpha untouched (callers set it).</summary>
    public Color VoiceColor(MusicalRole role, int voice)
    {
        Profiles.TryGetValue(role, out var prof);
        if (prof == null) prof = MusicalRoleProfileLibrary.GetProfile(role);
        if (prof == null) return Color.gray;
        var look = prof.Presentation;
        if (voice > 0 && look.chordVoiceColors != null && look.chordVoiceColors.Length > 0)
            return look.chordVoiceColors[(voice - 1) % look.chordVoiceColors.Length];
        return look.dustColors.baseColor;
    }

    /// <summary>One of the role's colours at random: its base colour or any chord-voice colour.</summary>
    public Color RandomVoiceColor(MusicalRole role)
    {
        Profiles.TryGetValue(role, out var prof);
        if (prof == null) prof = MusicalRoleProfileLibrary.GetProfile(role);
        if (prof == null) return Color.gray;
        var look = prof.Presentation;
        int n = look.chordVoiceColors != null ? look.chordVoiceColors.Length : 0;
        int pick = Random.Range(0, n + 1);
        return pick == 0 ? look.dustColors.baseColor : look.chordVoiceColors[pick - 1];
    }

    /// <summary>Gives each outer-wall cell the role of the nearest score cell (note = -1).</summary>
    public void AssignBorder(IEnumerable<Vector2Int> border)
    {
        var scoreCells = new List<KeyValuePair<Vector2Int, Cell>>(Cells);
        if (scoreCells.Count == 0) return;
        foreach (var b in border)
        {
            if (Cells.ContainsKey(b)) continue;
            int best = int.MaxValue;
            Cell bestCell = default;
            for (int i = 0; i < scoreCells.Count; i++)
            {
                var d = scoreCells[i].Key - b;
                int dist = d.x * d.x + d.y * d.y;
                if (dist < best) { best = dist; bestCell = scoreCells[i].Value; }
            }
            Cells[b] = new Cell { role = bestCell.role, voice = bestCell.voice, note = -1 };
        }
    }

    /// <summary>Rebuilds CellsByRole and every note's owned-cell list from Cells.</summary>
    public void RebuildIndexes()
    {
        CellsByRole.Clear();
        foreach (var n in Notes) n.Cells.Clear();
        foreach (var kv in Cells)
        {
            if (!CellsByRole.TryGetValue(kv.Value.role, out var list))
                CellsByRole[kv.Value.role] = list = new List<Vector2Int>();
            list.Add(kv.Key);
            if (kv.Value.note >= 0 && kv.Value.note < Notes.Count) Notes[kv.Value.note].Cells.Add(kv.Key);
        }
        foreach (var n in Notes)
            n.Cells.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
    }
}

/// <summary>
/// Turns a finished motif (RingPlaybackPlan: resolved roles, velocities, durations) into interstitial
/// walls. Step → x across the interior, pitch → y (low notes low), each note a stroke in its role's
/// shape (InterstitialScoreConfig.roleStrokes). Coverage is kept inside [minCoverage01, maxCoverage01]
/// by thickening sparse scores and thinning dense ones. Pure: no scene access.
/// </summary>
public static class InterstitialScoreLayout
{
    /// <summary>Null when there's nothing to draw or the interior is too small (caller falls back to Tunnels).</summary>
    public static InterstitialScore Build(
        RingPlaybackPlan plan, int w, int h, HashSet<Vector2Int> reserved, InterstitialScoreConfig cfg)
    {
        if (plan == null || plan.Steps == null || plan.TotalSteps <= 0 || cfg == null) return null;

        int margin = 1 + Mathf.Max(0, cfg.edgeMarginCells); // outer wall row + free gutter
        int x0 = margin, x1 = w - 1 - margin, y0 = margin, y1 = h - 1 - margin;
        int innerW = x1 - x0 + 1, innerH = y1 - y0 + 1;
        if (innerW < 4 || innerH < 4) return null;

        var score = new InterstitialScore { TotalSteps = plan.TotalSteps, StepSeconds = Mathf.Max(0.01f, plan.StepDurationSec) };
        foreach (var kv in plan.RoleProfiles) score.Profiles[kv.Key] = kv.Value;

        // --- Notes ---------------------------------------------------------------------------
        int minP = int.MaxValue, maxP = int.MinValue;
        for (int s = 0; s < plan.Steps.Count; s++)
        {
            var row = plan.Steps[s];
            if (row == null) continue;
            // Voice = order within this role's notes on this step, lowest pitch first.
            var byRole = new Dictionary<MusicalRole, List<RingPlaybackPlan.NoteEvent>>();
            foreach (var e in row)
            {
                if (e.role == MusicalRole.None) continue;
                if (!byRole.TryGetValue(e.role, out var l)) byRole[e.role] = l = new List<RingPlaybackPlan.NoteEvent>();
                l.Add(e);
            }
            foreach (var kv in byRole)
            {
                kv.Value.Sort((a, b) => a.note.CompareTo(b.note));
                for (int v = 0; v < kv.Value.Count; v++)
                {
                    var e = kv.Value[v];
                    float durSteps = e.durationMs > 0 ? e.durationMs / 1000f / score.StepSeconds : 1f;
                    score.Notes.Add(new InterstitialScore.Note
                    {
                        role = e.role, voice = v, step = s, pitch = e.note,
                        durSteps = Mathf.Max(1f, durSteps),
                        vel01 = Mathf.Clamp01(e.vel127 / 127f),
                    });
                    minP = Mathf.Min(minP, e.note);
                    maxP = Mathf.Max(maxP, e.note);
                }
            }
        }
        if (score.Notes.Count == 0) return null;

        score.NotesByStep = new List<InterstitialScore.Note>[score.TotalSteps];
        foreach (var n in score.Notes)
        {
            int s = Mathf.Clamp(n.step, 0, score.TotalSteps - 1);
            (score.NotesByStep[s] ??= new List<InterstitialScore.Note>()).Add(n);
        }

        // --- Axes ----------------------------------------------------------------------------
        float colsPerStep = innerW / (float)score.TotalSteps;
        int range = (maxP - minP + 1) + 2; // padded by a semitone each side
        int lowP = minP - 1;
        System.Func<int, int> yOf;
        if (range <= innerH)
        {
            int rps = Mathf.Clamp(innerH / range, 1, Mathf.Max(1, cfg.rowsPerSemitoneMax));
            int used = range * rps;
            int yBase = y0 + (innerH - used) / 2;
            yOf = p => Mathf.Clamp(yBase + (p - lowP) * rps + rps / 2, y0, y1);
        }
        else
        {
            yOf = p => Mathf.Clamp(y0 + Mathf.RoundToInt((p - lowP) / (float)(range - 1) * (innerH - 1)), y0, y1);
        }

        foreach (var n in score.Notes)
        {
            var stroke = cfg.GetStroke(n.role);
            n.x0 = Mathf.Clamp(x0 + Mathf.FloorToInt(n.step * colsPerStep), x0, x1);
            int len = stroke.sustain
                ? Mathf.Max(1, Mathf.RoundToInt(n.durSteps * colsPerStep))
                : Mathf.Max(1, stroke.stubCols);
            n.x1 = Mathf.Min(x1, n.x0 + len - 1);
            n.y = yOf(n.pitch);
        }

        bool Inside(Vector2Int c) => c.x >= x0 && c.x <= x1 && c.y >= y0 && c.y <= y1 &&
                                     (reserved == null || !reserved.Contains(c));
        int interior = innerW * innerH;

        // --- Rasterize ----------------------------------------------------------------------
        var excluded = new HashSet<int>();
        Rasterize(score, cfg, thicknessOverride: 0, excluded, Inside);
        score.CoverageBefore = score.Cells.Count / (float)interior;
        float cov = score.CoverageBefore;

        if (cov < cfg.minCoverage01)
        {
            while (cov < cfg.minCoverage01 && score.DilatePasses < cfg.maxDilatePasses)
            {
                if (!DilateVertical(score, Inside)) break;
                score.DilatePasses++;
                cov = score.Cells.Count / (float)interior;
            }
        }
        else if (cov > cfg.maxCoverage01)
        {
            Rasterize(score, cfg, thicknessOverride: 1, excluded, Inside);
            score.Thinned = true;
            cov = score.Cells.Count / (float)interior;
            if (cov > cfg.maxCoverage01)
            {
                // Quietest Groove/Rhythm stubs drop out first.
                var droppable = new List<int>();
                for (int i = 0; i < score.Notes.Count; i++)
                    if (score.Notes[i].role == MusicalRole.Groove || score.Notes[i].role == MusicalRole.Rhythm)
                        droppable.Add(i);
                droppable.Sort((a, b) => score.Notes[a].vel01.CompareTo(score.Notes[b].vel01));
                var toRemove = new List<Vector2Int>();
                foreach (int idx in droppable)
                {
                    if (cov <= cfg.maxCoverage01) break;
                    toRemove.Clear();
                    foreach (var kv in score.Cells) if (kv.Value.note == idx) toRemove.Add(kv.Key);
                    foreach (var c in toRemove) score.Cells.Remove(c);
                    score.DroppedNotes++;
                    cov = score.Cells.Count / (float)interior;
                }
            }
        }
        score.CoverageAfter = cov;
        score.RebuildIndexes();
        return score;
    }

    private static int Priority(MusicalRole r) => RingPlaybackPlan.ChannelFor(r); // Bass first

    private static void Paint(InterstitialScore score, Vector2Int c, int noteIdx, System.Func<Vector2Int, bool> inside)
    {
        if (!inside(c)) return;
        var n = score.Notes[noteIdx];
        if (score.Cells.TryGetValue(c, out var ex) && Priority(ex.role) <= Priority(n.role)) return;
        score.Cells[c] = new InterstitialScore.Cell { role = n.role, voice = n.voice, note = noteIdx };
    }

    private static void Rasterize(InterstitialScore score, InterstitialScoreConfig cfg, int thicknessOverride,
        HashSet<int> excluded, System.Func<Vector2Int, bool> inside)
    {
        score.Cells.Clear();
        var notes = score.Notes;

        // Note bars / stubs.
        for (int i = 0; i < notes.Count; i++)
        {
            if (excluded.Contains(i)) continue;
            var n = notes[i];
            int t = thicknessOverride > 0 ? thicknessOverride : Mathf.Max(1, cfg.GetStroke(n.role).thicknessRows);
            int off = (t - 1) / 2;
            for (int x = n.x0; x <= n.x1; x++)
                for (int k = 0; k < t; k++)
                    Paint(score, new Vector2Int(x, n.y + k - off), i, inside);
        }

        // Chord joins: consecutive notes of a role on one step, joined at the onset column.
        foreach (var stepNotes in score.NotesByStep)
        {
            if (stepNotes == null || stepNotes.Count < 2) continue;
            for (int a = 0; a < stepNotes.Count; a++)
            {
                var na = stepNotes[a];
                if (!cfg.GetStroke(na.role).chordJoin) continue;
                // Next voice up in the same role.
                InterstitialScore.Note nb = null;
                foreach (var cand in stepNotes)
                    if (cand.role == na.role && cand.voice == na.voice + 1) { nb = cand; break; }
                if (nb == null || Mathf.Abs(nb.y - na.y) > cfg.maxChordJoinRows) continue;
                int ia = notes.IndexOf(na);
                if (excluded.Contains(ia) || excluded.Contains(notes.IndexOf(nb))) continue;
                int lo = Mathf.Min(na.y, nb.y), hi = Mathf.Max(na.y, nb.y);
                for (int y = lo; y <= hi; y++) Paint(score, new Vector2Int(na.x0, y), ia, inside);
            }
        }

        // Contour lines: end of each note → start of the next note of the same role.
        var byRole = new Dictionary<MusicalRole, List<int>>();
        for (int i = 0; i < notes.Count; i++)
        {
            if (excluded.Contains(i) || !cfg.GetStroke(notes[i].role).contourLine) continue;
            if (!byRole.TryGetValue(notes[i].role, out var l)) byRole[notes[i].role] = l = new List<int>();
            l.Add(i);
        }
        foreach (var kv in byRole)
        {
            var l = kv.Value;
            l.Sort((a, b) => notes[a].step != notes[b].step ? notes[a].step.CompareTo(notes[b].step)
                                                             : notes[b].pitch.CompareTo(notes[a].pitch));
            for (int k = 0; k + 1 < l.Count; k++)
            {
                var a = notes[l[k]];
                var b = notes[l[k + 1]];
                if (b.step <= a.step || b.x0 <= a.x1) continue; // chords / overlapping notes: no line
                Line(new Vector2Int(a.x1, a.y), new Vector2Int(b.x0, b.y), c => Paint(score, c, l[k], inside));
            }
        }
    }

    // Thickens every stroke by one row above and below (keeps the piano-roll read). False if nothing grew.
    private static bool DilateVertical(InterstitialScore score, System.Func<Vector2Int, bool> inside)
    {
        var add = new Dictionary<Vector2Int, InterstitialScore.Cell>();
        foreach (var kv in score.Cells)
        {
            for (int dy = -1; dy <= 1; dy += 2)
            {
                var nb = new Vector2Int(kv.Key.x, kv.Key.y + dy);
                if (!inside(nb) || score.Cells.ContainsKey(nb)) continue;
                if (add.TryGetValue(nb, out var ex) && Priority(ex.role) <= Priority(kv.Value.role)) continue;
                add[nb] = kv.Value;
            }
        }
        foreach (var kv in add) score.Cells[kv.Key] = kv.Value;
        return add.Count > 0;
    }

    private static void Line(Vector2Int a, Vector2Int b, System.Action<Vector2Int> plot)
    {
        int dx = Mathf.Abs(b.x - a.x), sx = a.x < b.x ? 1 : -1;
        int dy = -Mathf.Abs(b.y - a.y), sy = a.y < b.y ? 1 : -1;
        int err = dx + dy;
        int x = a.x, y = a.y;
        while (true)
        {
            plot(new Vector2Int(x, y));
            if (x == b.x && y == b.y) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x += sx; }
            if (e2 <= dx) { err += dx; y += sy; }
        }
    }
}
