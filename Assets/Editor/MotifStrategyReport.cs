using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Bin = MotifEnergyReport.Bin;
using MotifRow = MotifEnergyReport.MotifRow;

/// <summary>
/// Report-only strategy audit (docs/audits/STRATEGY_AUDIT.md). For every motif in the Phase
/// Library: how many harvest orders are legal, how much the choice of role changes the work, and
/// whether the SuperNode race can be won before nodesPerStar runs out. Reads the live assets
/// through MotifEnergyReport's rows and writes docs/audits/STRATEGY_TABLES.md. Nothing is modified.
///
/// Model: a role can't be harvested twice running (its dust is walled) unless no other role has an
/// empty bin (CosmicBlockField.AnyOtherRoleCanProgress). Each harvest fills one bin, and a role
/// holds (voices × max bins) harvests. Not modelled: lost bursts, ring ascension, the SuperNode chase.
/// </summary>
public static class MotifStrategyReport
{
    private const float LiveRoleFactor = 2.5f; // live = mean work ≤ this × the second-cheapest role
    private const int HairTriggerFlowers = 3;  // a Star this cheap charges almost by accident

    private sealed class RoleStat
    {
        public MusicalRole role;
        public int voices;
        public List<float> work = new();  // in fill order
        public float meanWork, meanFlowers, meanEvents, territory;
        public bool live;
    }

    private struct PathStat { public double count, total; public float min, max; }

    private sealed class Row
    {
        public MotifRow src;
        public string phases;
        public List<RoleStat> roles = new();
        public double orders;
        public float workMin, workMean, workMax;
        public RoleStat raceRole;         // cheapest target; null = no target role possible
        public int raceHarvests;          // harvests spent before that role's SuperNode Star is back
        public float raceWork;
        public readonly List<string> flags = new();

        public int N => src.harvests;
        public bool RacePossible => raceRole != null && N > raceHarvests;
    }

    [MenuItem("Tools/Astral Planes/Report Motif Strategy")]
    public static void Run()
    {
        string path = Generate(out string summary);
        Debug.Log($"[StrategyReport] wrote {path}\n{summary}");
    }

    /// <summary>Batch entry: Unity -batchmode -quit -projectPath … -executeMethod MotifStrategyReport.RunBatch</summary>
    public static void RunBatch()
    {
        try { Run(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    private static string Generate(out string summary)
    {
        var library = MotifEnergyReport.LoadFirst<PhaseLibrary>("Phase Library");
        if (library == null) throw new Exception("No PhaseLibrary asset found.");
        var dustCfg = MotifEnergyReport.LoadFirst<CosmicDustGeneratorConfig>("CosmicDustGeneratorConfig");
        var itCfg = MotifEnergyReport.LoadFirst<InstrumentTrackConfig>("InstrumentTrackConfig");
        int maxBins = itCfg != null ? Mathf.Max(1, itCfg.maxLoopMultiplier) : 4;
        var grid = MotifEnergyReport.GridSize(MotifEnergyReport.LoadFirst<PlayfieldConfig>("PlayfieldConfig"));

        var src = MotifEnergyReport.BuildRows(library, maxBins, dustCfg, grid);
        var rows = new List<Row>();
        MotifRow prev = null;
        foreach (var m in src)
        {
            bool sameMaze = prev != null && prev.phase == m.phase && prev.motif.mazePattern == m.motif.mazePattern;
            prev = m;
            var row = rows.FirstOrDefault(r => r.src.motif == m.motif);
            if (row == null) rows.Add(row = Analyze(m, maxBins));
            else row.phases += ", " + m.phase; // a motif can sit in several phases
            if (sameMaze) row.flags.Add("same maze as the motif before it");
        }

        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs/audits/STRATEGY_TABLES.md"));
        File.WriteAllText(outPath, WriteDoc(rows, maxBins));

        summary = string.Join("\n", rows.Select(r =>
            $"{r.src.motif.name}: N={r.N} roles={r.roles.Count} orders={Num(r.orders)} live={r.roles.Count(x => x.live)} race={RaceText(r)}"));
        return outPath;
    }

    // ───────────────────────────── Analysis ─────────────────────────────
    private static Row Analyze(MotifRow m, int maxBins)
    {
        var row = new Row { src = m, phases = m.phase };
        foreach (var g in m.binsByVoice.GroupBy(v => v[0].voice.role))
        {
            var voices = g.ToList();
            var all = voices.SelectMany(v => v).ToList();
            var stat = new RoleStat { role = g.Key, voices = voices.Count };
            // ByVoice roles fill one bin across all voices before moving on (NotifyBinFilled).
            for (int b = 0; b < maxBins; b++)
                foreach (var v in voices)
                    if (b < v.Count) stat.work.Add(v[b].Work);
            stat.meanWork = all.Average(b => b.Work);
            stat.meanFlowers = (float)all.Average(b => b.zaps);
            stat.meanEvents = all.Average(b => b.events);
            row.roles.Add(stat);
        }
        if (row.roles.Count == 0) { row.flags.Add("no playable roles"); return row; }

        AssignTerritory(row.roles);

        float reference = row.roles.Select(r => r.meanWork).OrderBy(w => w).Skip(row.roles.Count > 1 ? 1 : 0).First();
        foreach (var r in row.roles) r.live = r.meanWork <= reference * LiveRoleFactor;

        CountOrders(row);
        foreach (var r in row.roles) ConsiderRace(row, r, maxBins);
        AddFlags(row);
        return row;
    }

    // BudgetedConnected growth: share ∝ lerp(0.35, 1, note weight), weight = notes ÷ motif mean ÷ 2.
    private static void AssignTerritory(List<RoleStat> roles)
    {
        float mean = roles.Sum(r => r.meanEvents * r.voices) / Mathf.Max(1, roles.Sum(r => r.voices));
        float Share(RoleStat r) => Mathf.Lerp(0.35f, 1f, mean > 0.0001f ? Mathf.Clamp01(r.meanEvents / mean / 2f) : 0.5f);
        float total = roles.Sum(Share);
        foreach (var r in roles) r.territory = Share(r) / total;
    }

    // Every legal order of N harvests, by (harvests per role, last role).
    private static void CountOrders(Row row)
    {
        var roles = row.roles;
        var current = new Dictionary<string, (int[] taken, int last, PathStat s)>
            { ["start"] = (new int[roles.Count], -1, new PathStat { count = 1 }) };

        for (int step = 0; step < row.N; step++)
        {
            var next = new Dictionary<string, (int[] taken, int last, PathStat s)>();
            foreach (var (taken, last, s) in current.Values)
                for (int i = 0; i < roles.Count; i++)
                {
                    if (taken[i] >= roles[i].work.Count) continue;
                    if (i == last && OtherRoleHasRoom(roles, taken, i)) continue; // walled
                    float w = roles[i].work[taken[i]];
                    var t = (int[])taken.Clone();
                    t[i]++;
                    var add = new PathStat { count = s.count, total = s.total + s.count * w, min = s.min + w, max = s.max + w };
                    string key = string.Join(",", t) + "|" + i;
                    if (next.TryGetValue(key, out var have))
                    {
                        add.count += have.s.count;
                        add.total += have.s.total;
                        add.min = Mathf.Min(add.min, have.s.min);
                        add.max = Mathf.Max(add.max, have.s.max);
                    }
                    next[key] = (t, i, add);
                }
            if (next.Count == 0)
            {
                row.orders = 0;
                row.flags.Add($"N is more than the {step} bins available");
                return;
            }
            current = next;
        }

        row.orders = current.Values.Sum(v => v.s.count);
        row.workMin = current.Values.Min(v => v.s.min);
        row.workMax = current.Values.Max(v => v.s.max);
        row.workMean = (float)(current.Values.Sum(v => v.s.total) / row.orders);
    }

    private static bool OtherRoleHasRoom(List<RoleStat> roles, int[] taken, int self)
    {
        for (int i = 0; i < roles.Count; i++)
            if (i != self && taken[i] < roles[i].work.Count) return true;
        return false;
    }

    // Race = fill one role's every bin, a different role between each, plus one more so its wall
    // lifts and its Star (now a SuperNode) comes back. That is 2 × the role's bins.
    private static void ConsiderRace(Row row, RoleStat target, int maxBins)
    {
        if (row.src.motif.alternateChordProgressionProfile == null) return;
        int bins = target.voices * maxBins;
        if (target.work.Count < bins) return;
        float others = CheapestFill(row.roles.Where(r => r != target).ToList(), bins);
        if (float.IsPositiveInfinity(others)) return; // too few other bins to alternate with
        int harvests = bins * 2;
        float work = target.work.Take(bins).Sum() + others;
        if (row.raceRole != null && (harvests > row.raceHarvests || (harvests == row.raceHarvests && work >= row.raceWork))) return;
        row.raceRole = target;
        row.raceHarvests = harvests;
        row.raceWork = work;
    }

    // Least work to take n harvests from these roles, each filling its bins in order.
    private static float CheapestFill(List<RoleStat> roles, int n)
    {
        var best = Enumerable.Repeat(float.PositiveInfinity, n + 1).ToArray();
        best[0] = 0f;
        foreach (var r in roles)
        {
            var next = (float[])best.Clone();
            float sum = 0f;
            for (int take = 1; take <= Mathf.Min(n, r.work.Count); take++)
            {
                sum += r.work[take - 1];
                for (int k = take; k <= n; k++) next[k] = Mathf.Min(next[k], best[k - take] + sum);
            }
            best = next;
        }
        return best[n];
    }

    private static void AddFlags(Row row)
    {
        if (row.roles.Count == 1) row.flags.Add("one role: nothing to choose");
        else if (row.roles.Count == 2) row.flags.Add("two roles: only the first pick is a choice");
        foreach (var r in row.roles.Where(r => !r.live)) row.flags.Add($"{r.role} is a dead choice ({r.meanWork:0} work)");
        foreach (var r in row.roles.Where(r => r.voices > 1)) row.flags.Add($"{r.role} has {r.voices} voices: poor race target");
        if (row.raceRole != null && row.N == row.raceHarvests) row.flags.Add("race is one harvest short");
        if (row.raceRole != null && row.N == row.raceHarvests + 1) row.flags.Add("race allows no stray harvest");
    }

    // ───────────────────────────── Output ─────────────────────────────
    private static string RaceText(Row r)
    {
        if (r.raceRole == null) return "none";
        int spare = r.N - r.raceHarvests;
        if (spare <= 0) return $"no ({1 - spare} short)";
        return $"yes: saves {spare}, strays {spare - 1}";
    }

    private static string WriteDoc(List<Row> rows, int maxBins)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Strategy tables (generated)");
        sb.AppendLine();
        sb.AppendLine($"Generated {DateTime.Now:yyyy-MM-dd HH:mm} by **Tools/Astral Planes/Report Motif Strategy**. Don't edit by hand; the reading is in [STRATEGY_AUDIT.md](STRATEGY_AUDIT.md).");
        sb.AppendLine();
        sb.AppendLine("- **Orders**: legal sequences of N harvests (no role twice running, unless it is the only one with empty bins).");
        sb.AppendLine("- **Work**: flowers ÷ (1 − carve resistance), summed over the motif: cheapest / mean / dearest order.");
        sb.AppendLine($"- **Live roles**: mean work within {F(LiveRoleFactor)}× the second-cheapest role.");
        sb.AppendLine($"- **Race**: fill one role's {maxBins} bins and reach its SuperNode before N runs out. The motif ends early only if every SuperNode shard is caught.");
        sb.AppendLine("- **Race work**: up to the SuperNode, without the chase. Compare it with the cheapest order.");
        sb.AppendLine();
        sb.AppendLine("## Motifs");
        sb.AppendLine();
        sb.AppendLine("| Phase | Motif | Roles | N | Orders | Work | Live | Race | Race work | Maze (walls) | Stars | Flags |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var r in rows)
        {
            var m = r.src.motif;
            string race = r.RacePossible ? $"{F(r.raceWork)} via {r.raceRole.role}" : "–";
            sb.AppendLine($"| {r.phases} | {m.name} | {r.roles.Count} | {r.N} | {Num(r.orders)} | {F(r.workMin)} / {F(r.workMean)} / {F(r.workMax)} | " +
                          $"{r.roles.Count(x => x.live)}/{r.roles.Count} | {RaceText(r)} | {race} | " +
                          $"{(m.mazePattern != null ? m.mazePattern.name : "none")} ({Mathf.RoundToInt(r.src.wallFraction * 100f)}%) | {Stars(m)} | {string.Join("; ", r.flags)} |");
        }
        sb.AppendLine();
        sb.AppendLine("## Roles");
        sb.AppendLine();
        sb.AppendLine($"Hair-trigger = {HairTriggerFlowers} flowers or fewer: the Star charges almost by accident.");
        sb.AppendLine();
        sb.AppendLine("| Motif | Role | Voices | Flowers per harvest | Work per harvest | Share of walls | Notes |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var r in rows)
            foreach (var x in r.roles.OrderBy(x => x.meanWork))
            {
                var notes = new List<string>();
                if (x.meanFlowers <= HairTriggerFlowers) notes.Add("hair-trigger");
                if (!x.live) notes.Add("dead choice");
                sb.AppendLine($"| {r.src.motif.name} | {x.role} | {x.voices} | {F(x.meanFlowers)} | {F(x.meanWork)} | {Mathf.RoundToInt(x.territory * 100f)}% | {string.Join(", ", notes)} |");
            }
        return sb.ToString();
    }

    private static string Stars(MotifProfile m)
    {
        var mix = m.starPersonalities?.Where(e => e != null && e.profile != null && e.weight > 0f).ToList();
        if (mix != null && mix.Count > 0) return string.Join(", ", mix.Select(e => e.profile.name));
        return m.starBehavior != null ? m.starBehavior.name : "default";
    }

    private static string F(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);
    private static string Num(double v) => v.ToString("#,0", CultureInfo.InvariantCulture);
}
