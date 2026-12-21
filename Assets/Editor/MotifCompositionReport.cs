using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Report-only composition table: one row per motif, one column per musical role, with the notes
/// a harvest of that role releases (a range when its riffs differ). No maze, instrument or scoring,
/// so motifs can be compared purely as music. Reads the Phase Library and writes
/// docs/audits/COMPOSITION_TABLE.md. Nothing is modified.
/// </summary>
public static class MotifCompositionReport
{
    private static readonly MusicalRole[] Columns =
        { MusicalRole.Bass, MusicalRole.Groove, MusicalRole.Harmony, MusicalRole.Lead, MusicalRole.Rhythm };

    [MenuItem("Tools/Astral Planes/Report Motif Composition")]
    public static void Run() => Debug.Log($"[CompositionReport] wrote {Generate()}");

    /// <summary>Batch entry: Unity -batchmode -quit -projectPath … -executeMethod MotifCompositionReport.RunBatch</summary>
    public static void RunBatch()
    {
        try { Run(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    private static string Generate()
    {
        var library = MotifEnergyReport.LoadFirst<PhaseLibrary>("Phase Library");
        if (library == null) throw new Exception("No PhaseLibrary asset found.");
        var itCfg = MotifEnergyReport.LoadFirst<InstrumentTrackConfig>("InstrumentTrackConfig");
        int maxBins = itCfg != null ? Mathf.Max(1, itCfg.maxLoopMultiplier) : 4;

        var motifs = new List<(MotifProfile motif, string phases)>();
        foreach (var phase in library.phases)
        {
            if (phase?.motifs == null) continue;
            foreach (var motif in phase.motifs)
            {
                if (motif == null) continue;
                int i = motifs.FindIndex(m => m.motif == motif); // a motif can sit in several phases
                if (i < 0) motifs.Add((motif, phase.phaseName));
                else motifs[i] = (motif, motifs[i].phases + ", " + phase.phaseName);
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine("# Motif composition (generated)");
        sb.AppendLine();
        sb.AppendLine($"Generated {DateTime.Now:yyyy-MM-dd HH:mm} by **Tools/Astral Planes/Report Motif Composition**. Don't edit by hand.");
        sb.AppendLine();
        sb.AppendLine("- **Number**: notes released per harvest. Riffs longer than the loop fold into it, and notes on the same step count once.");
        sb.AppendLine("- **Range**: fewest to most across the riffs that role can play in the motif.");
        sb.AppendLine("- **(n written)**: notes in the riff itself, shown only when that differs.");
        sb.AppendLine("- **×n voices**: each riff is its own voice, harvested separately.");
        sb.AppendLine("- **–**: the motif doesn't use that role.");
        sb.AppendLine();
        sb.AppendLine("| Phase | Motif | " + string.Join(" | ", Columns) + " |");
        sb.AppendLine("|---|---|" + string.Concat(Columns.Select(_ => "---|")));
        foreach (var (motif, phases) in motifs)
            sb.AppendLine($"| {phases} | {motif.name} | " + string.Join(" | ", Columns.Select(r => Cell(motif, r, maxBins))) + " |");

        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs/audits/COMPOSITION_TABLE.md"));
        File.WriteAllText(path, sb.ToString());
        return path;
    }

    private static string Cell(MotifProfile motif, MusicalRole role, int maxBins)
    {
        var voices = motif.GetActiveVoices().Where(v => v.role == role).ToList();
        // Only riffs a bin can reach: a round-robin role with more riffs than bins never plays the rest.
        var configs = voices
            .SelectMany(v => Enumerable.Range(0, maxBins).SelectMany(b => MotifEnergyReport.ConfigsForBin(motif, v, b, maxBins)))
            .Distinct().ToList();
        if (configs.Count == 0) return "–";

        int binSize = Mathf.Max(1, motif.stepsPerLoop);
        var played = configs.Select(c => MotifEnergyReport.DistinctSteps(c, binSize)).ToList();
        var written = configs.Select(c => c.riff != null && c.riff.riff.events != null ? c.riff.riff.events.Count : 0).ToList();

        string cell = Span(played);
        if (!played.SequenceEqual(written)) cell += $" ({Span(written)} written)";
        if (voices.Count > 1) cell += $" ×{voices.Count} voices";
        return cell;
    }

    private static string Span(List<int> n) => n.Min() == n.Max() ? $"{n.Min()}" : $"{n.Min()}–{n.Max()}";
}
