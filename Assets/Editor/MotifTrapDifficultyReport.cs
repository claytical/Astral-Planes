using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Report-only trap difficulty analysis (trap difficulty plan, Stage 2; TRAPPED_NOTES_AUDIT.md).
/// For every motif in the Phase Library it generates the motif's real maze field many times, places
/// each burst's notes the way the runtime spawner does, and measures how hard they are to reach:
///   Layer A — geometric: carves per note, ignoring resistance.
///   Layer B — weighted extraction cost: filler-cell units, 1 / (1 − carve resistance) per cell.
/// Writes TRAP_DIFFICULTY_TABLES.md at the repo root. Nothing is modified.
///
/// Field per seed (mirrors CosmicDustGenerator.GenerateMazeForPhaseWithPaths):
///   real grid size per aspect (DrumTrackGridMapper.AutoSizeSpawnGridIfEnabled), random Star cell,
///   MazeTopologyService walls at the motif's busyness, TerritoryPlanner roles/filler, the Star
///   hole (radius 3) carved afterwards, per-voice role-profile resistance.
/// Placement per burst (InstrumentTrackCompositionSpawner): MusicalLandingMapper cell, outward
///   scan past cells used earlier in the burst, border dust only as a last resort.
/// Measurement: ExtractionCostField (the runtime [TRAP] probe); main open area = largest open
/// region + the Star's (same rule as runtime). Layer A (geometric) is cell-level (footprint 1),
/// matching the spec's provisional tier thresholds and the 12-03 audit; Layer B (weighted) uses the
/// real hull, a Params.ShipFootprintCells² footprint.
///
/// NOT modelled (state at the moment of a burst in play): carving already done, Cosmic Blocks,
/// the record vault, ship holes, notes from other bursts, chord/octave retuning of pitches
/// (rows use the riff's authored pitches, which only matters when retuning reorders them).
/// So these are fresh-maze numbers: an upper bound on the first harvest, pessimistic later on.
/// </summary>
public static class MotifTrapDifficultyReport
{
    // ───────────────────────────── Assumptions ─────────────────────────────
    private static class Params
    {
        public const int Seeds = 30;
        public const int SeedBase = 20261206;
        // Ship footprint N = ceil(hull diameter / cell): default hull 0.35 radius → 0.70 wide on a
        // ~0.44 cell (40 columns) → 2. Runtime computes it from the widest live ship.
        public const int ShipFootprintCells = 2;
        public const int StarHoleRadiusCells = 3;     // GenerateMazeForPhaseWithPaths
        public const float ReferenceHeightPx = 1080f;
        // Standardized input for the maze-baseline table: every shipping motif's musical cells.
        public const float BaselineBusyness01 = 0.5f;
    }

    private static readonly (string label, float aspect)[] Aspects =
    {
        ("16:9", 16f / 9f),
        ("21:9", 64f / 27f),
    };

    // Provisional Layer A tiers (geometric carves per note). Spec §4; recalibrated in Stage 3.
    private static readonly (float max, string name)[] GeoTiers =
    {
        (0.30f, "1 Drift"), (0.60f, "2 Current"), (1.10f, "3 Undertow"), (2.50f, "4 Riptide"),
        (float.PositiveInfinity, "5 Maelstrom"),
    };

    // Warning thresholds.
    private const int LowNoteCount = 8;                // expected notes per motif below this → % tuning unreliable
    private const float SpikeRatio = 4f;               // max single trap ≥ this × mean trapped cost
    private const float SpikeAbsolute = 12f;           // …and at least this many filler units
    private const float ExcessiveDisplacementCells = 2f;

    // Layer B trap tiers: TrapDifficultyTable (Resources/Config, built-in defaults = the 2026-12-06
    // calibration, TRAPPED_NOTES_AUDIT.md §8), filler units for the real hull. LOAD = mean weighted
    // cost per note; SEVERITY = p90 single trapped-note cost. Shared with runtime guided placement.
    private static TrapDifficultyTable Table => TrapDifficultyTable.Instance;
    private static int Tiers => TrapDifficultyTable.TierCount;

    // Trap tier a run grades at: Load tier, or Severity tier for low-note / single-bin motifs.
    private static int GradeTier(MotifReport r, float costPerNote, float p90)
    {
        bool low = r.expectedNotes < LowNoteCount || r.bins <= 1;
        return low ? Table.SeverityTier(p90) : Table.LoadTier(costPerNote);
    }

    // Guided simulation (Stage 4): per tier, the same TrapBudgetLedger + TrapTargetPlacer the
    // runtime spawner uses, one ledger per seed run across all of the motif's bursts.
    private sealed class GuidedStats
    {
        public readonly List<float> costPerNote = new();
        public readonly List<float> trappedCosts = new();
        public int notes, fallbacks, inaccessiblePicks, sealedTraps, padCells, encloseFailed;
        public float dispSum, maxDisp;
    }

    // ───────────────────────────── Data ─────────────────────────────
    private struct BurstNote { public int step; public int midi; }

    private sealed class Burst
    {
        public RoleVoiceKey voice;
        public int bin;
        public int binSize;
        public List<BurstNote> notes = new();
        public int minMidi, maxMidi;
        public bool hasRange;
    }

    private sealed class NoteResult
    {
        public ExtractionKind kind;
        public float cost;          // weighted
        public int geoCarves;       // unweighted route carves
        public float displacement;  // musical → chosen cell
        public float achMin, achMax; // weighted cost range reachable within the nudge radius
        public string role;
        public bool manualMoved;
    }

    private sealed class SeedStats
    {
        public float wallCoverage, buriedShare, trapShare, geoPerNote, avgGeoDepth;
        public float costPerNote, costPerTrapped, maxCost, meanDisp, maxDisp, rawCostPerNote;
        public float achMinPerNote, achMaxPerNote;
        public float manualTrapShare = -1f, manualCostPerNote = -1f;
        public int notes, inaccessible;
    }

    private sealed class MotifReport
    {
        public string phase, motif, maze, strategy, aspect;
        public Vector2Int grid;
        public float busyness;
        public int harvests, bins, burstCount;
        public float meanNotesPerBurst, expectedNotes;
        public List<SeedStats> seeds = new();
        public List<NoteResult> pooled = new();
        public Dictionary<string, (int n, float cost)> byRole = new();
        public float manualShare;
        public int nudgeRadius;
        public List<string> warnings = new();
        public string error;
        public GuidedStats[] guided; // index 0..4 = tier 1..5
        public int tierTarget;       // MotifProfile.trapDifficultyTier (0 = none)
    }

    private sealed class MazeBaseline
    {
        public string name;
        public List<float> wall = new(), trap = new(), depth = new(), geo = new();
        public string error;
    }

    // ───────────────────────────── Entry points ─────────────────────────────
    [MenuItem("Tools/Astral Planes/Report Motif Trap Difficulty")]
    public static void Run()
    {
        string path = Generate(out string summary);
        Debug.Log($"[TrapReport] wrote {path}\n{summary}");
    }

    /// <summary>Batch entry: Unity -batchmode -quit -projectPath … -executeMethod MotifTrapDifficultyReport.RunBatch</summary>
    public static void RunBatch()
    {
        try { Run(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    private sealed class Ctx
    {
        public CosmicDustGeneratorConfig dust;
        public DrumTrackConfig drum;
        public int maxBins;
        public bool avoidBorder;
    }

    private static string Generate(out string summary)
    {
        var library = LoadFirst<PhaseLibrary>("Phase Library");
        if (library == null) throw new Exception("No PhaseLibrary asset found.");

        var ctx = new Ctx
        {
            dust = LoadFirst<CosmicDustGeneratorConfig>("CosmicDustGeneratorConfig"),
            drum = LoadFirst<DrumTrackConfig>("DrumTrackConfig"),
        };
        var itCfg = LoadFirst<InstrumentTrackConfig>("InstrumentTrackConfig");
        ctx.maxBins = itCfg != null ? Mathf.Max(1, itCfg.maxLoopMultiplier) : 4;
        var tuning = LoadFirst<CollectableTuning>("CollectableTuning");
        ctx.avoidBorder = tuning == null || tuning.arrivalFlight.landingAvoidsBorder;

        var saved = UnityEngine.Random.state;
        var reports = new List<MotifReport>();
        var allMusicalBursts = new List<Burst>();
        try
        {
            foreach (var phase in library.phases)
            {
                if (phase?.motifs == null) continue;
                foreach (var motif in phase.motifs)
                {
                    if (motif == null) continue;
                    var bursts = BuildBursts(motif, ctx.maxBins, 0);
                    allMusicalBursts.AddRange(bursts);
                    foreach (var (label, aspect) in Aspects)
                        reports.Add(AnalyzeMotif(phase.phaseName, motif, label, GridSize(ctx.drum, aspect), ctx));
                }
            }

            var baselines = BuildMazeBaselines(allMusicalBursts, GridSize(ctx.drum, Aspects[0].aspect), ctx);

            var sb = new StringBuilder();
            WriteDoc(sb, reports, baselines, ctx);
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TRAP_DIFFICULTY_TABLES.md"));
            File.WriteAllText(outPath, sb.ToString());
            summary = BuildSummary(reports);
            return outPath;
        }
        finally { UnityEngine.Random.state = saved; }
    }

    // ───────────────────────────── Music → bursts ─────────────────────────────
    // One burst per (voice, bin): the bin's riff, deduplicated to bin-local steps (SpawnBurst's
    // step normalization). variant picks among RandomPerBin configs (round-robin over seeds).
    private static List<Burst> BuildBursts(MotifProfile motif, int maxBins, int variant)
    {
        var result = new List<Burst>();
        int binSize = Mathf.Max(1, motif.stepsPerLoop);
        foreach (var voice in motif.GetActiveVoices())
        {
            for (int b = 0; b < maxBins; b++)
            {
                var cfg = ConfigForBin(motif, voice, b, maxBins, variant);
                var events = cfg?.riff != null ? cfg.riff.riff.events : null;
                if (events == null || events.Count == 0) continue;
                var burst = new Burst { voice = voice, bin = b, binSize = binSize, minMidi = int.MaxValue, maxMidi = int.MinValue };
                var seen = new HashSet<int>();
                foreach (var e in events)
                {
                    if (e.step < 0) continue;
                    burst.minMidi = Mathf.Min(burst.minMidi, e.midiNote);
                    burst.maxMidi = Mathf.Max(burst.maxMidi, e.midiNote);
                    int local = e.step % binSize;
                    if (seen.Add(local)) burst.notes.Add(new BurstNote { step = local, midi = e.midiNote });
                }
                burst.hasRange = burst.notes.Count > 0 && burst.maxMidi > burst.minMidi;
                if (burst.notes.Count > 0) result.Add(burst);
            }
        }
        return result;
    }

    private static RoleMotifNoteSetConfig ConfigForBin(MotifProfile motif, RoleVoiceKey voice, int bin, int totalBins, int variant)
    {
        var matches = motif.roleNoteConfigs.Where(c => c != null && c.role == voice.role).ToList();
        if (matches.Count > 1 && matches[0].roleProfile != null
            && matches[0].roleProfile.configSelectionMode == RoleConfigSelectionMode.RandomPerBin)
            return matches[(bin + variant) % matches.Count];
        return motif.GetConfigForRoleAtBin(voice.role, bin, totalBins, voice.voiceIndex);
    }

    // MotifNoteDensityAnalyzer.Analyze, from riff event counts instead of live NoteSets.
    private static DustMotifDensitySnapshot BuildDensity(MotifProfile motif, List<Burst> bursts, CosmicDustGeneratorConfig dust)
    {
        var snap = new DustMotifDensitySnapshot();
        var avg = new Dictionary<RoleVoiceKey, float>();
        foreach (var g in bursts.GroupBy(b => b.voice))
        {
            avg[g.Key] = (float)g.Average(b => b.notes.Count);
            snap.AvgNoteCountByVoice[g.Key] = avg[g.Key];
            snap.MaxNoteCountByVoice[g.Key] = g.Max(b => b.notes.Count);
        }
        float minN = dust != null ? dust.minNotesPerBinPerVoice : 2f, maxN = dust != null ? dust.maxNotesPerBinPerVoice : 16f;
        float minB = dust != null ? dust.minBpmForDensity : 80f, maxB = dust != null ? dust.maxBpmForDensity : 160f;
        float nW = dust != null ? dust.noteDensityWeight : 1f, bW = dust != null ? dust.bpmDensityWeight : 0f;
        float mean = avg.Count > 0 ? avg.Values.Average() : 0f;
        float noteBusy = avg.Count == 0 ? 0f : Mathf.Clamp01(maxN > minN ? Mathf.InverseLerp(minN, maxN, mean) : 0.5f);
        float bpmBusy = (maxB > minB && motif.bpm > 0f) ? Mathf.Clamp01(Mathf.InverseLerp(minB, maxB, motif.bpm)) : 0.5f;
        snap.MotifBusyness01 = Mathf.Clamp01((noteBusy * nW + bpmBusy * bW) / Mathf.Max(0.0001f, nW + bW));
        foreach (var kv in avg)
            snap.WeightNorm01ByVoice[kv.Key] = Mathf.Clamp01((mean > 0.0001f ? kv.Value / mean : 1f) / 2f);
        foreach (var g in avg.GroupBy(kv => kv.Key.role))
        {
            float roleAvg = g.Average(kv => kv.Value);
            snap.WeightNorm01ByRole[g.Key] = Mathf.Clamp01((mean > 0.0001f ? roleAvg / mean : 1f) / 2f);
        }
        return snap;
    }

    // ───────────────────────────── Field ─────────────────────────────
    private sealed class Field
    {
        public int w, h;
        public Vector2Int star;
        public bool[] dust;
        public float[] cost;            // weighted carve cost per dust cell
        public string[] role;           // territory label per dust cell
        public ExtractionCostField weighted = new(), geometric = new();
        public float wallCoverage;
    }

    private static Field BuildField(MazePatternConfig pattern, Vector2Int grid, float busyness01,
        TerritoryPlanner planner, List<RoleVoiceKey> voices, TerritoryStrategy strategy, FillerPlacement filler,
        Func<RoleVoiceKey, float> voiceResistance, float fillerResistance, Func<Vector2Int, Vector2Int> wrap)
    {
        int w = grid.x, h = grid.y;
        // GetRandomAvailableCell: any spawn cell; keep it off the outer ring like the border wall.
        var star = new Vector2Int(UnityEngine.Random.Range(1, w - 1), UnityEngine.Random.Range(1, h - 1));
        var svc = new MazeTopologyService();
        var ctx = new MazeTopologyService.Context
        {
            Width = w, Height = h, StarCell = star,
            GetHexDirectionsByRow = HexDirections,
            IsCellAvailable = (x, y) => true,
            IsBlocked = c => (uint)c.x >= (uint)w || (uint)c.y >= (uint)h || c == star,
            NormalizeCell = wrap,
            Busyness01 = busyness01,
        };
        var solid = svc.BuildSolidCells(pattern, ctx);
        var occupied = new List<Vector2Int>(solid);

        var map = new TerritoryMap();
        if (planner != null && voices != null && voices.Count > 0)
            planner.Build(map, occupied, voices, star, strategy, filler);

        var f = new Field { w = w, h = h, star = star, dust = new bool[w * h], cost = new float[w * h], role = new string[w * h] };
        foreach (var c in occupied)
        {
            int i = c.y * w + c.x;
            f.dust[i] = true;
            float r = fillerResistance;
            string label = "Filler";
            if (map.owner.TryGetValue(c, out var v)) { r = voiceResistance(v); label = v.role.ToString(); }
            f.cost[i] = 1f / Mathf.Max(0.05f, 1f - Mathf.Clamp01(r));
            f.role[i] = label;
        }
        // Star hole, carved after growth.
        int rr = Params.StarHoleRadiusCells;
        for (int dx = -rr; dx <= rr; dx++)
        for (int dy = -rr; dy <= rr; dy++)
        {
            if (dx * dx + dy * dy > rr * rr) continue;
            int x = star.x + dx, y = star.y + dy;
            if (x < 0 || y < 0 || x >= w || y >= h) continue;
            f.dust[y * w + x] = false;
        }
        int dustCount = f.dust.Count(d => d);
        f.wallCoverage = dustCount / (float)(w * h);

        var seeds = new List<Vector2Int> { star };
        f.weighted.Build(w, h, Params.ShipFootprintCells, seeds, _ => false, p => f.dust[p.y * w + p.x], p => f.cost[p.y * w + p.x]);
        f.geometric.Build(w, h, 1, seeds, _ => false, p => f.dust[p.y * w + p.x], _ => 1f);
        return f;
    }

    // ───────────────────────────── Placement ─────────────────────────────
    // TryResolveSpawnDestinationCell on a fresh field: the musical cell unless an earlier note of
    // the burst took it; same-column cells first; border dust only as a last resort.
    private static Vector2Int PlaceNatural(Field f, Vector2Int musical, HashSet<Vector2Int> used, bool avoidBorder)
    {
        int w = f.w, h = f.h;
        bool inset = MusicalLandingMapper.UsesInset(avoidBorder, w, h);
        bool AvoidedBorder(Vector2Int gp) => inset && (gp.x == 0 || gp.x == w - 1 || gp.y == h - 1) && f.dust[gp.y * w + gp.x];
        Vector2Int? borderFallback = null;
        for (int adx = 0; adx < w; adx++)
        for (int sx = 0; sx < (adx == 0 ? 1 : 2); sx++)
        {
            int x = musical.x + (sx == 0 ? adx : -adx);
            if (x < 0 || x >= w) continue;
            for (int ady = 0; ady < h; ady++)
            for (int sy = 0; sy < (ady == 0 ? 1 : 2); sy++)
            {
                int y = musical.y + (sy == 0 ? ady : -ady);
                if (y < 0 || y >= h) continue;
                var gp = new Vector2Int(x, y);
                if (used.Contains(gp)) continue;
                if (AvoidedBorder(gp)) { borderFallback ??= gp; continue; }
                return gp;
            }
        }
        return borderFallback ?? musical;
    }

    private static bool IsBuried(Field f, Vector2Int gp) => f.dust[gp.y * f.w + gp.x];

    // Enclosure (TrapEnclosure, as the runtime spawner): an intentional trap is sealed in its dust
    // cell only where ≥ minEnclosedSides sides are dust / wall / edge, padding open interior sides
    // with filler (never the border, the Star cell, or a cell promised to a note).
    private static bool CanPadEditor(Field f, Vector2Int n, HashSet<Vector2Int> used) =>
        n.x > 0 && n.x < f.w - 1 && n.y < f.h - 1 && n.y >= 0 &&
        !f.dust[n.y * f.w + n.x] && n != f.star && (used == null || !used.Contains(n));

    private static bool Sealable(Field f, Vector2Int gp, HashSet<Vector2Int> used, List<Vector2Int> pads = null) =>
        Sealable(f, gp, used, pads, out _);

    private static bool Sealable(Field f, Vector2Int gp, HashSet<Vector2Int> used, List<Vector2Int> pads, out bool closedCheapest) =>
        TrapEnclosure.PlanOnField(f.weighted, gp, Table.minEnclosedSides, Table.targetEnclosedSides,
            n => CanPadEditor(f, n, used), pads, out _, out closedCheapest);

    // ApplyTrapIntent (Manual mode): nearest cell within r that is buried (want) or open (avoid).
    private static Vector2Int ApplyManualIntent(Field f, Vector2Int cell, bool want, int r, HashSet<Vector2Int> used, bool avoidBorder)
    {
        // Want = a dust cell the note can be sealed in (enclosable); Avoid = open.
        bool Match(Vector2Int gp) => want ? Sealable(f, gp, used) : !IsBuried(f, gp);
        if (Match(cell)) return cell;
        bool inset = MusicalLandingMapper.UsesInset(avoidBorder, f.w, f.h);
        r = Mathf.Max(1, r);
        Vector2Int best = cell; int bestD2 = int.MaxValue;
        for (int dx = -r; dx <= r; dx++)
        for (int dy = -r; dy <= r; dy++)
        {
            int d2 = dx * dx + dy * dy;
            if (d2 == 0 || d2 > r * r || d2 >= bestD2) continue;
            var gp = new Vector2Int(cell.x + dx, cell.y + dy);
            if (gp.x < 0 || gp.x >= f.w || gp.y < 0 || gp.y >= f.h) continue;
            if (used.Contains(gp) || !Match(gp)) continue;
            if (inset && (gp.x == 0 || gp.x == f.w - 1 || gp.y == f.h - 1) && IsBuried(f, gp)) continue;
            best = gp; bestD2 = d2;
        }
        return best;
    }

    // Weighted cost range a placement could reach within the nudge radius (valid, accessible cells).
    private static void AchievableRange(Field f, Vector2Int musical, int r, HashSet<Vector2Int> used, bool avoidBorder,
                                        out float min, out float max)
    {
        bool inset = MusicalLandingMapper.UsesInset(avoidBorder, f.w, f.h);
        min = float.PositiveInfinity; max = 0f;
        r = Mathf.Max(0, r);
        for (int dx = -r; dx <= r; dx++)
        for (int dy = -r; dy <= r; dy++)
        {
            if (dx * dx + dy * dy > r * r) continue;
            var gp = new Vector2Int(musical.x + dx, musical.y + dy);
            if (gp.x < 0 || gp.x >= f.w || gp.y < 0 || gp.y >= f.h || used.Contains(gp)) continue;
            if (inset && (gp.x == 0 || gp.x == f.w - 1 || gp.y == f.h - 1) && IsBuried(f, gp)) continue;
            var s = f.weighted.SampleLanding(gp, Sealable(f, gp, used)); // what guided placement could reach
            if (s.kind == ExtractionKind.Inaccessible) continue;
            min = Mathf.Min(min, s.cost); max = Mathf.Max(max, s.cost);
        }
        if (float.IsPositiveInfinity(min)) { min = 0f; max = 0f; }
    }

    // ───────────────────────────── Motif analysis ─────────────────────────────
    private static MotifReport AnalyzeMotif(string phase, MotifProfile motif, string aspectLabel, Vector2Int grid, Ctx ctx)
    {
        var dust = ctx.dust;
        var rep = new MotifReport
        {
            phase = phase, motif = motif.name, aspect = aspectLabel, grid = grid,
            maze = motif.mazePattern != null ? motif.mazePattern.name : "(none)",
            harvests = Mathf.Max(1, motif.nodesPerStar),
            manualShare = motif.trappedNoteShare01, nudgeRadius = Mathf.Max(1, motif.trapNudgeRadiusCells),
            guided = Enumerable.Range(0, TrapDifficultyTable.TierCount).Select(_ => new GuidedStats()).ToArray(),
        };
        rep.tierTarget = motif.trapDifficultyTier;
        var voices = motif.GetActiveVoices();
        var bursts0 = BuildBursts(motif, ctx.maxBins, 0);
        if (motif.mazePattern == null) { rep.error = "no maze pattern"; return rep; }
        if (voices == null || voices.Count == 0 || bursts0.Count == 0) { rep.error = "no playable roles"; return rep; }

        rep.burstCount = bursts0.Count;
        rep.bins = bursts0.Select(b => b.bin).Distinct().Count();
        rep.meanNotesPerBurst = (float)bursts0.Average(b => b.notes.Count);
        rep.expectedNotes = rep.harvests * rep.meanNotesPerBurst;

        var density = BuildDensity(motif, bursts0, dust);
        rep.busyness = density.MotifBusyness01;
        float patternFloor = Mathf.Clamp01(motif.mazePattern.minGenericFillRatio01);
        float fillRatio = Mathf.Max(Mathf.Clamp01(motif.genericFillRatio01), patternFloor);
        var strategy = ResolveStrategy(dust, motif.territoryStrategy);
        var filler = ResolveFiller(dust, motif.fillerPlacement);
        rep.strategy = strategy.ToString();

        var profileByVoice = new Dictionary<RoleVoiceKey, MusicalRoleProfile>();
        foreach (var v in voices)
            profileByVoice[v] = motif.GetInstrumentProfileForVoice(v.role, v.voiceIndex) ?? MusicalRoleProfileLibrary.GetProfile(v.role);
        MusicalRoleProfile Resolve(RoleVoiceKey v) =>
            profileByVoice.TryGetValue(v, out var p) && p != null ? p : MusicalRoleProfileLibrary.GetProfile(v.role);
        float VoiceResistance(RoleVoiceKey v) { var p = Resolve(v); return p != null ? p.carveResistance01 : 0.5f; }
        float fillerRes = dust != null ? dust.noneCarveResistance01 : 0f;

        int w = grid.x, h = grid.y;
        Func<Vector2Int, Vector2Int> wrap = dust != null && dust.toroidal
            ? c => new Vector2Int(((c.x % w) + w) % w, ((c.y % h) + h) % h)
            : (Func<Vector2Int, Vector2Int>)null;
        var planner = new TerritoryPlanner(dust, density, motif.roleGeoConfigs, motif.mazePattern.patternType,
            fillRatio, Resolve, wrap, motif.name);
        var voiceList = new List<RoleVoiceKey>(voices);
        int binSize = Mathf.Max(1, motif.stepsPerLoop);

        for (int s = 0; s < Params.Seeds; s++)
        {
            Field f;
            try
            {
                UnityEngine.Random.InitState(Params.SeedBase + s * 31);
                f = BuildField(motif.mazePattern, grid, rep.busyness, planner, voiceList, strategy, filler,
                    VoiceResistance, fillerRes, wrap);
            }
            catch (Exception e) { rep.error = $"field failed: {e.Message}"; return rep; }

            var bursts = s == 0 ? bursts0 : BuildBursts(motif, ctx.maxBins, s);
            var st = new SeedStats { wallCoverage = f.wallCoverage };
            int buried = 0, trapped = 0, geoSum = 0, geoTrappedSum = 0, geoTrapped = 0, manualTrapped = 0;
            float costSum = 0f, dispSum = 0f, achMin = 0f, achMax = 0f, manualCost = 0f, rawCostSum = 0f;
            var rng = new System.Random(Params.SeedBase ^ (s * 7919));
            var ledgers = new TrapBudgetLedger[Tiers];
            for (int t = 0; t < Tiers; t++)
            {
                ledgers[t] = new TrapBudgetLedger();
                ledgers[t].Begin(t + 1, (float)rng.NextDouble());
            }
            var guidedCost = new float[Tiers];
            var guidedNotes = new int[Tiers];

            foreach (var burst in bursts)
            {
                var used = new HashSet<Vector2Int>();
                var usedManual = new HashSet<Vector2Int>();
                var padScratch = new List<Vector2Int>(4);
                var usedGuided = new HashSet<Vector2Int>[Tiers];
                for (int t = 0; t < Tiers; t++) usedGuided[t] = new HashSet<Vector2Int>();
                float trapAccum = (float)rng.NextDouble();
                int finalStep = (burst.bin + 1) * binSize;
                foreach (var note in burst.notes)
                {
                    int absStep = burst.bin * binSize + note.step;
                    var musical = MusicalLandingMapper.Map(absStep, finalStep, note.midi, burst.hasRange,
                        burst.minMidi, burst.maxMidi, w, h, ctx.avoidBorder);
                    var cell = PlaceNatural(f, musical, used, ctx.avoidBorder);
                    AchievableRange(f, musical, rep.nudgeRadius, used, ctx.avoidBorder, out float aMin, out float aMax);
                    used.Add(cell);

                    // Settled model (2026-12-07): the landing cell is held open, so the ship only
                    // has to touch it. wraw = the cell as dust (the pre-12-07 model), for comparison.
                    var ws = f.weighted.SampleSettled(cell);
                    var wraw = f.weighted.Sample(cell);
                    var gs = f.geometric.SampleSettled(cell);
                    bool landedInDust = wraw.kind == ExtractionKind.Buried;
                    var nr = new NoteResult
                    {
                        kind = ws.kind, cost = ws.IsTrapped ? ws.cost : 0f,
                        geoCarves = gs.IsTrapped ? gs.depthCells : 0,
                        displacement = Vector2Int.Distance(musical, cell),
                        achMin = aMin, achMax = aMax,
                        role = !ws.IsTrapped ? "-" : landedInDust ? f.role[cell.y * w + cell.x] ?? "Filler" : "Pocket",
                    };
                    rep.pooled.Add(nr);
                    st.notes++;
                    rawCostSum += TrapTargetPlacer.CostOf(wraw);
                    if (landedInDust) buried++;
                    if (ws.kind == ExtractionKind.Inaccessible) st.inaccessible++;
                    if (ws.IsTrapped)
                    {
                        trapped++;
                        costSum += ws.cost;
                        st.maxCost = Mathf.Max(st.maxCost, ws.cost);
                        var key = nr.role;
                        rep.byRole.TryGetValue(key, out var acc);
                        rep.byRole[key] = (acc.n + 1, acc.cost + ws.cost);
                    }
                    geoSum += nr.geoCarves;
                    if (nr.geoCarves > 0) { geoTrapped++; geoTrappedSum += nr.geoCarves; }
                    dispSum += nr.displacement;
                    st.maxDisp = Mathf.Max(st.maxDisp, nr.displacement);
                    achMin += aMin; achMax += aMax;

                    // Manual mode (trappedNoteShare01 ≥ 0): the runtime's per-burst error diffusion.
                    if (motif.trappedNoteShare01 >= 0f)
                    {
                        var mCell = PlaceNatural(f, musical, usedManual, ctx.avoidBorder);
                        trapAccum += Mathf.Clamp01(motif.trappedNoteShare01);
                        bool want = trapAccum >= 1f;
                        if (want) trapAccum -= 1f;
                        mCell = ApplyManualIntent(f, mCell, want, rep.nudgeRadius, usedManual, ctx.avoidBorder);
                        usedManual.Add(mCell);
                        var ms = f.weighted.SampleLanding(mCell, want && Sealable(f, mCell, usedManual)); // an enclosable "want" in dust is sealed in
                        if (ms.IsTrapped) { manualTrapped++; manualCost += ms.cost; }
                    }

                    // Guided mode at every tier.
                    for (int t = 0; t < Tiers; t++)
                    {
                        var ug = usedGuided[t];
                        var gOrigin = PlaceNatural(f, musical, ug, ctx.avoidBorder);
                        float wanted = ledgers[t].WantedCost();
                        bool inset = MusicalLandingMapper.UsesInset(ctx.avoidBorder, w, h);
                        TrapTargetPlacer.Choose(gOrigin, rep.nudgeRadius, w, h, wanted,
                            ledgers[t].TargetPerNote, ledgers[t].MaxSingleCost,
                            Table.displacementWeight, Table.fallbackTolerance,
                            gp => f.weighted.SampleLanding(gp, Sealable(f, gp, ug)), // guided traps are sealed in where enclosable
                            gp => !ug.Contains(gp) && !(inset && (gp.x == 0 || gp.x == w - 1 || gp.y == h - 1) && IsBuried(f, gp)),
                            out var gCell, out float gCost, out bool gFallback);
                        var gs2 = rep.guided[t];
                        ug.Add(gCell);
                        bool gSeal = false, closedCheapest = false;
                        if (IsBuried(f, gCell))
                        {
                            gSeal = Sealable(f, gCell, ug, padScratch, out closedCheapest);
                            if (gSeal)
                            {
                                gs2.sealedTraps++;
                                gs2.padCells += padScratch.Count;
                                foreach (var pc in padScratch) ug.Add(pc); // no later note lands on a pad
                            }
                            else gs2.encloseFailed++;
                        }
                        var gSample = f.weighted.SampleLanding(gCell, gSeal);
                        gCost = TrapTargetPlacer.CostOf(gSample);
                        // Cheapest way in padded shut: about one more filler carve.
                        if (gSeal && closedCheapest) gCost += 1f / Mathf.Max(0.05f, 1f - Mathf.Clamp01(ctx.dust != null ? ctx.dust.noneCarveResistance01 : 0f));
                        ledgers[t].Record(gCost, gFallback);
                        if (gSample.kind == ExtractionKind.Inaccessible) gs2.inaccessiblePicks++;
                        if (gSample.IsTrapped) gs2.trappedCosts.Add(gSample.cost);
                        if (gFallback) gs2.fallbacks++;
                        gs2.notes++;
                        // Nudge distance from the spawner's own placement (the scan-adjusted musical
                        // cell), which is what the radius bounds — as in Manual mode.
                        float gd = Vector2Int.Distance(gOrigin, gCell);
                        gs2.dispSum += gd;
                        gs2.maxDisp = Mathf.Max(gs2.maxDisp, gd);
                        guidedCost[t] += gCost;
                        guidedNotes[t]++;
                    }
                }
            }

            int n = Mathf.Max(1, st.notes);
            st.buriedShare = buried / (float)n;
            st.trapShare = trapped / (float)n;
            st.geoPerNote = geoSum / (float)n;
            st.avgGeoDepth = geoTrapped > 0 ? geoTrappedSum / (float)geoTrapped : 0f;
            st.costPerNote = costSum / n;
            st.rawCostPerNote = rawCostSum / n;
            st.costPerTrapped = trapped > 0 ? costSum / trapped : 0f;
            st.meanDisp = dispSum / n;
            st.achMinPerNote = achMin / n;
            st.achMaxPerNote = achMax / n;
            if (motif.trappedNoteShare01 >= 0f)
            {
                st.manualTrapShare = manualTrapped / (float)n;
                st.manualCostPerNote = manualCost / n;
            }
            for (int t = 0; t < Tiers; t++)
                rep.guided[t].costPerNote.Add(guidedCost[t] / Mathf.Max(1, guidedNotes[t]));
            rep.seeds.Add(st);
        }

        AddWarnings(rep);
        return rep;
    }

    private static void AddWarnings(MotifReport rep)
    {
        if (rep.seeds.Count == 0) return;
        if (rep.expectedNotes < LowNoteCount || rep.bins <= 1)
            rep.warnings.Add($"low note count (~{rep.expectedNotes:0} notes, {rep.bins} bin(s)): judge by single-trap severity, not trap %");

        var geo = rep.seeds.Select(s => s.geoPerNote).ToList();
        int t10 = TierIndex(Pct(geo, 0.1f)), t90 = TierIndex(Pct(geo, 0.9f));
        if (t90 - t10 >= 2)
            rep.warnings.Add($"seed-dependent: geometric tier spans {GeoTiers[t10].name} → {GeoTiers[t90].name} (p10–p90)");

        var trappedCosts = rep.pooled.Where(p => p.kind == ExtractionKind.Buried || p.kind == ExtractionKind.SealedPocket)
                                     .Select(p => p.cost).ToList();
        if (trappedCosts.Count > 0)
        {
            float mean = trappedCosts.Average(), max = trappedCosts.Max();
            if (max >= SpikeAbsolute && max >= SpikeRatio * mean)
                rep.warnings.Add($"cost spikes: worst single trap {max:0.0} vs mean trapped {mean:0.0}");
        }
        float meanDisp = rep.seeds.Average(s => s.meanDisp);
        if (meanDisp >= ExcessiveDisplacementCells)
            rep.warnings.Add($"natural placement already displaces notes {meanDisp:0.0} cells on average (crowded bursts)");
        int inacc = rep.seeds.Sum(s => s.inaccessible);
        if (inacc > 0)
            rep.warnings.Add($"{inacc} note landing(s) Inaccessible across seeds (no carve route; runtime opens an escape)");
        if (rep.manualShare >= 0f)
        {
            float got = rep.seeds.Average(s => s.manualTrapShare);
            if (Mathf.Abs(got - rep.manualShare) > 0.15f)
                rep.warnings.Add($"manual trap share {rep.manualShare:0.00} achieves {got:0.00} within radius {rep.nudgeRadius}");
        }
    }

    // ───────────────────────────── Maze baselines (Layer A, standardized input) ─────────────────────────────
    private static List<MazeBaseline> BuildMazeBaselines(List<Burst> allBursts, Vector2Int grid, Ctx ctx)
    {
        var result = new List<MazeBaseline>();
        var patterns = AssetDatabase.FindAssets("t:MazePatternConfig")
            .Select(g => AssetDatabase.LoadAssetAtPath<MazePatternConfig>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null).OrderBy(p => p.name).ToList();
        int w = grid.x, h = grid.y;

        // Standardized landing set: every shipping burst's musical cells, at its own bin and bin size.
        var landings = new List<List<Vector2Int>>();
        foreach (var b in allBursts)
        {
            var cells = new List<Vector2Int>();
            int binSize = Mathf.Max(1, b.binSize);
            int finalStep = (b.bin + 1) * binSize;
            foreach (var n in b.notes)
                cells.Add(MusicalLandingMapper.Map(b.bin * binSize + n.step, finalStep, n.midi,
                    b.hasRange, b.minMidi, b.maxMidi, w, h, ctx.avoidBorder));
            landings.Add(cells);
        }

        foreach (var pattern in patterns)
        {
            var mb = new MazeBaseline { name = pattern.name };
            for (int s = 0; s < Params.Seeds; s++)
            {
                Field f;
                try
                {
                    UnityEngine.Random.InitState(Params.SeedBase + s * 31);
                    f = BuildField(pattern, grid, Params.BaselineBusyness01, null, null,
                        TerritoryStrategy.LegacyVoronoi, FillerPlacement.Random, _ => 0f, 0f, null);
                }
                catch (Exception e) { mb.error = e.Message; break; }

                int notes = 0, trapped = 0, geo = 0;
                foreach (var cells in landings)
                {
                    var used = new HashSet<Vector2Int>();
                    foreach (var musical in cells)
                    {
                        var cell = PlaceNatural(f, musical, used, ctx.avoidBorder);
                        used.Add(cell);
                        var gs = f.geometric.SampleSettled(cell);
                        notes++;
                        if (gs.IsTrapped) { trapped++; geo += gs.depthCells; }
                    }
                }
                int n = Mathf.Max(1, notes);
                mb.wall.Add(f.wallCoverage);
                mb.trap.Add(trapped / (float)n);
                mb.depth.Add(trapped > 0 ? geo / (float)trapped : 0f);
                mb.geo.Add(geo / (float)n);
            }
            result.Add(mb);
        }
        return result;
    }

    // ───────────────────────────── Output ─────────────────────────────
    private static void WriteDoc(StringBuilder sb, List<MotifReport> reports, List<MazeBaseline> baselines, Ctx ctx)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.AppendLine("# Trap Difficulty Tables (generated)");
        sb.AppendLine();
        sb.AppendLine($"Generated by `Tools/Astral Planes/Report Motif Trap Difficulty` ({nameof(MotifTrapDifficultyReport)}.cs) on {DateTime.Now:yyyy-MM-dd HH:mm}. Do not edit by hand.");
        sb.AppendLine();
        sb.AppendLine("**Method.**");
        sb.AppendLine($"- {Params.Seeds} seeds per motif and aspect.");
        sb.AppendLine($"- Each seed builds the real maze (`MazeTopologyService`) at the motif's busyness, assigns territories with `TerritoryPlanner`, and carves the Star hole at a random Star cell.");
        sb.AppendLine("- Notes land via `MusicalLandingMapper` plus the spawner's outward scan.");
        sb.AppendLine($"- Each note's cost comes from `ExtractionCostField` (the runtime `[TRAP]` probe). The ship is a {Params.ShipFootprintCells}×{Params.ShipFootprintCells} footprint; gaps narrower than that cost a carve to widen.");
        sb.AppendLine("- **Main open area** = the largest open region plus the Star's. A note anywhere else in open space counts as a *sealed pocket*.");
        sb.AppendLine("- **Where a note ends up (since 2026-12-07).** Two cases:");
        sb.AppendLine("  - *Intentional traps* (Guided placement, or a Trapped Note Share \"want\") that land in dust are **sealed in**: the flight keeps the landing cell's dust and the note sits inside it, so it costs the full route.");
        sb.AppendLine($"  - A sealed cell must be enclosed on ≥ {Table.minEnclosedSides} of 4 sides (dust, wall or edge). Thin strips are padded with filler on their open interior sides, keeping the cheapest side open as the way in; a cell that can't be enclosed isn't sealed (since 2026-12-07).");
        sb.AppendLine("  - *Every other note* holds its landing cell open, so the ship only has to touch it. It costs the cheapest ship position covering a neighbour, and is free when a neighbour is in the main open area.");
        sb.AppendLine("  - Natural columns use the second rule; the Guided table and the achievable range use the first. *Raw cost/note* is every Natural note measured as if sealed in, for comparison.");
        sb.AppendLine($"- Landing inset: {(ctx.avoidBorder ? "on" : "off")}. Bins per voice: {ctx.maxBins}.");
        sb.AppendLine();
        sb.AppendLine("**Not modelled.**");
        sb.AppendLine("- Carving already done, Cosmic Blocks, the vault, ship holes, and other bursts' notes.");
        sb.AppendLine("- So these are **fresh-maze** numbers. Read them as relative, not absolute.");
        sb.AppendLine();
        sb.AppendLine("**Units.**");
        sb.AppendLine("- *Geo* = carves per note, ignoring hardness and ship width (Layer A, cell-level, as in the 12-03 audit).");
        sb.AppendLine($"- *Cost* = weighted carve cost in filler-cell units, 1/(1−resistance) so Bass ≈ 4.5, for the real {Params.ShipFootprintCells}×{Params.ShipFootprintCells} hull (Layer B).");
        sb.AppendLine("- *Trapped* % uses the hull (Layer B), so it can exceed what *Geo* implies: a gap the hull can't fit through traps a note at zero cell-level depth.");
        sb.AppendLine("- *Landed in dust* = notes whose landing cell was dust at launch. After settling they are pockets or free, never buried.");
        sb.AppendLine("- Free notes count as 0.");
        sb.AppendLine("- Values are mean [p10–p90] across seeds.");
        sb.AppendLine();
        sb.AppendLine("**Geometric tiers (provisional):** Drift ≤ 0.30 < Current ≤ 0.60 < Undertow ≤ 1.10 < Riptide ≤ 2.50 < Maelstrom.");
        sb.AppendLine();

        // 1. Motif table
        foreach (var (label, _) in Aspects)
        {
            var rows = reports.Where(r => r.aspect == label).ToList();
            if (rows.Count == 0) continue;
            sb.AppendLine($"## 1. Motifs — {label} ({rows[0].grid.x}×{rows[0].grid.y})");
            sb.AppendLine();
            sb.AppendLine("| Phase | Motif | Maze | Busy | Harv | Notes (exp) | Wall | Landed in dust | Trapped | Geo/note | Geo tier | Cost/note | Raw cost/note | Cost/trap | Max trap | Est. total | Achievable cost/note (r) |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var r in rows)
            {
                if (r.error != null)
                {
                    sb.AppendLine($"| {r.phase} | {r.motif} | {r.maze} | | | | | | | | | | | | | | *{r.error}* |");
                    continue;
                }
                var S = r.seeds;
                float geo = S.Average(s => s.geoPerNote);
                float cpn = S.Average(s => s.costPerNote);
                sb.AppendLine(string.Format(inv,
                    "| {0} | {1} | {2} | {3:0.00} | {4} | {5:0} | {6} | {7} | {8} | {9} | {10} | {11} | {18:0.00} | {12:0.0} | {13:0.0} | {14:0} | {15:0.0}–{16:0.0} (r={17}) |",
                    r.phase, r.motif, r.maze, r.busyness, r.harvests, r.expectedNotes,
                    Band(S.Select(s => s.wallCoverage), true), Band(S.Select(s => s.buriedShare), true),
                    Band(S.Select(s => s.trapShare), true), Band(S.Select(s => s.geoPerNote), false),
                    GeoTiers[TierIndex(geo)].name, Band(S.Select(s => s.costPerNote), false),
                    S.Average(s => s.costPerTrapped), S.Max(s => s.maxCost), cpn * r.expectedNotes,
                    S.Average(s => s.achMinPerNote), S.Average(s => s.achMaxPerNote), r.nudgeRadius,
                    S.Average(s => s.rawCostPerNote)));
            }
            sb.AppendLine();

            // Trap tiers (Layer B). Low-note motifs are judged by severity (single-trap cost),
            // everything else by load (cost per note); both are shown.
            sb.AppendLine($"### Trap tiers — {label}");
            sb.AppendLine();
            sb.AppendLine($"Provisional bands from `{Table.name}`, in filler units for the real hull:");
            sb.AppendLine("- **Load** (cost per note): " + BandLine(i => Table.Get(i).loadMax) + ".");
            sb.AppendLine("- **Severity** (p90 cost of one trapped note): " + BandLine(i => Table.Get(i).severityMax) + ".");
            sb.AppendLine($"- **Trap tier** = Load tier, or Severity tier when the motif has fewer than {LowNoteCount} expected notes or one bin.");
            sb.AppendLine();
            sb.AppendLine("| Phase | Motif | Cost/note | Load tier | p90 trap | Severity tier | **Trap tier** | Δ |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var r in rows)
            {
                if (r.error != null || r.seeds.Count == 0) continue;
                float cpn = r.seeds.Average(x => x.costPerNote);
                float p90 = P90Trapped(r);
                int lt = Table.LoadTier(cpn), st = Table.SeverityTier(p90);
                bool low = r.expectedNotes < LowNoteCount || r.bins <= 1;
                int tt = low ? st : lt;
                string delta = Mathf.Abs(st - lt) >= 2 ? "⚠ load/severity differ by 2+" : "";
                sb.AppendLine(string.Format(inv, "| {0} | {1} | {2:0.00} | {3} | {4:0.0} | {5} | **{6}**{7} | {8} |",
                    r.phase, r.motif, cpn, Table.Label(lt), p90, Table.Label(st), Table.Label(tt), low ? " (severity)" : "", delta));
            }
            sb.AppendLine();
        }

        // 1b. Guided placement per tier
        foreach (var (label, _) in Aspects)
        {
            var rows = reports.Where(r => r.aspect == label && r.error == null && r.seeds.Count > 0).ToList();
            if (rows.Count == 0) continue;
            sb.AppendLine($"### Guided placement — {label}");
            sb.AppendLine();
            sb.AppendLine("What each Trap Difficulty Tier would achieve on this motif, simulated with the runtime's budget (`TrapBudgetLedger`) and scorer (`TrapTargetPlacer`) on the same seeds.");
            sb.AppendLine("- Each cell shows cost per note and the tier it grades at (load, or severity for low-note motifs). ✓ = graded tier equals the target.");
            sb.AppendLine($"- Targets per note: " + string.Join(", ", Enumerable.Range(1, Tiers).Select(t => string.Format(inv, "{0} {1:0.#}", Table.Get(t).name, Table.Get(t).targetCostPerNote))) +
                          $". Displacement weight {Table.displacementWeight:0.##}; nudge radius per motif.");
            sb.AppendLine("- *Fallback* = share of notes where nothing within the radius could serve the budget: the wanted cost lay outside the range of costs on offer by more than the tolerance.");
            sb.AppendLine("- *Max disp* = the furthest a guided nudge moved a note from the spawner's own placement (bounded by the radius).");
            sb.AppendLine($"- *Pads/trap (T1→T5)* = filler cells grown around each sealed trap so it has ≥ {Table.minEnclosedSides} enclosed sides (thin strips). *Unsealed* = guided notes in dust that couldn't be enclosed, so they landed as ordinary notes.");
            sb.AppendLine();
            sb.AppendLine("| Phase | Motif | Set | Natural | " + string.Join(" | ", Enumerable.Range(1, Tiers).Select(t => Table.Label(t))) + " | Fallback (T1→T5) | Pads/trap (T1→T5) | Unsealed | Max disp | Notes |");
            sb.AppendLine("|---|---|---|---|" + string.Concat(Enumerable.Repeat("---|", Tiers)) + "---|---|---|---|---|");
            foreach (var r in rows)
            {
                float natCpn = r.seeds.Average(x => x.costPerNote);
                int natTier = GradeTier(r, natCpn, P90Trapped(r));
                var cells = new List<string>();
                var flags = new List<string>();
                float prev = -1f;
                float maxDisp = 0f;
                int inacc = 0;
                for (int t = 0; t < Tiers; t++)
                {
                    var g = r.guided[t];
                    float cpn = g.costPerNote.Count > 0 ? g.costPerNote.Average() : 0f;
                    float p90 = g.trappedCosts.Count > 0 ? Pct(g.trappedCosts, 0.9f) : 0f;
                    int graded = GradeTier(r, cpn, p90);
                    cells.Add(string.Format(inv, "{0:0.00} → {1}{2}", cpn, graded, graded == t + 1 ? " ✓" : ""));
                    if (prev >= 0f && cpn < prev - 0.05f) flags.Add($"T{t + 1} below T{t}");
                    prev = cpn;
                    maxDisp = Mathf.Max(maxDisp, g.maxDisp);
                    inacc += g.inaccessiblePicks;
                }
                string fb = string.Join("/", r.guided.Select(g => g.notes > 0 ? ((int)Mathf.Round(100f * g.fallbacks / g.notes)).ToString(inv) : "-")) + "%";
                string pads = string.Join("/", r.guided.Select(g => g.sealedTraps > 0 ? (g.padCells / (float)g.sealedTraps).ToString("0.0", inv) : "-"));
                int unsealed = r.guided.Sum(g => g.encloseFailed);
                if (inacc > 0) flags.Add($"⚠ {inacc} inaccessible picks");
                if (maxDisp > r.nudgeRadius + 0.01f) flags.Add($"⚠ displacement > r={r.nudgeRadius}");
                int supported = Enumerable.Range(0, Tiers).Count(t =>
                {
                    var g = r.guided[t];
                    float cpn = g.costPerNote.Count > 0 ? g.costPerNote.Average() : 0f;
                    float p90 = g.trappedCosts.Count > 0 ? Pct(g.trappedCosts, 0.9f) : 0f;
                    return GradeTier(r, cpn, p90) == t + 1;
                });
                flags.Insert(0, $"{supported}/{Tiers} tiers reachable");
                sb.AppendLine(string.Format(inv, "| {0} | {1} | {2} | {3:0.00} → {4} | {5} | {6} | {7} | {8} | {9:0.0} | {10} |",
                    r.phase, r.motif, r.tierTarget > 0 ? Table.Label(r.tierTarget) : "—", natCpn, natTier,
                    string.Join(" | ", cells), fb, pads, unsealed, maxDisp, string.Join("; ", flags)));
            }
            sb.AppendLine();
        }

        // 2. Per-motif detail (16:9)
        sb.AppendLine($"## 2. Motif detail ({Aspects[0].label})");
        sb.AppendLine();
        foreach (var r in reports.Where(r => r.aspect == Aspects[0].label && r.error == null))
        {
            var S = r.seeds;
            var trappedCosts = r.pooled.Where(p => p.kind == ExtractionKind.Buried || p.kind == ExtractionKind.SealedPocket)
                                       .Select(p => p.cost).OrderBy(c => c).ToList();
            float sealedShare = r.pooled.Count > 0 ? r.pooled.Count(p => p.kind == ExtractionKind.SealedPocket) / (float)r.pooled.Count : 0f;
            sb.AppendLine($"### {r.phase} / {r.motif}");
            sb.AppendLine();
            sb.AppendLine($"- **Maze:** {r.maze}. Territory: {r.strategy}. Busyness {r.busyness:0.00}.");
            sb.AppendLine($"- **Harvests:** {r.harvests}. {r.burstCount} (voice, bin) bursts available, {r.bins} bin(s), {r.meanNotesPerBurst:0.0} notes per burst.");
            sb.AppendLine(string.Format(inv,
                "- **Natural placement:** buried {0:P0}, in sealed pockets {1:P0}, average cell-level carves per geometrically trapped note {2:0.0}.",
                S.Average(s => s.buriedShare), sealedShare, S.Average(s => s.avgGeoDepth)));
            sb.AppendLine(string.Format(inv,
                "- **Musical displacement:** mean {0:0.00} cells, max {1:0.0}.",
                S.Average(s => s.meanDisp), S.Max(s => s.maxDisp)));
            if (trappedCosts.Count > 0)
                sb.AppendLine(string.Format(inv,
                    "- **Trapped-note cost:** p50 {0:0.0}, p90 {1:0.0}, max {2:0.0} ({3} trapped landings across seeds).",
                    Pct(trappedCosts, 0.5f), Pct(trappedCosts, 0.9f), trappedCosts.Last(), trappedCosts.Count));
            if (r.byRole.Count > 0)
            {
                float total = r.byRole.Values.Sum(v => v.cost);
                var parts = r.byRole.OrderByDescending(kv => kv.Value.cost)
                    .Select(kv => string.Format(inv, "{0} {1:P0} (n={2}, avg {3:0.0})", kv.Key,
                        total > 0 ? kv.Value.cost / total : 0f, kv.Value.n, kv.Value.cost / Mathf.Max(1, kv.Value.n)));
                sb.AppendLine("- **Cost by territory:** " + string.Join(", ", parts) + ".");
            }
            sb.AppendLine(r.manualShare >= 0f && r.tierTarget <= 0
                ? string.Format(inv, "- **Mode:** Manual (share {0:0.00}, radius {1}). Achieved trapped share {2:0.00}, cost per note {3:0.00}.",
                    r.manualShare, r.nudgeRadius, S.Average(s => s.manualTrapShare), S.Average(s => s.manualCostPerNote))
                : r.tierTarget > 0
                    ? $"- **Mode:** Guided, tier {Table.Label(r.tierTarget)} (see Guided placement table)."
                    : $"- **Mode:** Natural. Tier target: none.");
            foreach (var wmsg in r.warnings) sb.AppendLine($"- ⚠ {wmsg}");
            sb.AppendLine();
        }

        // 3. Maze baselines
        var grid0 = GridSize(ctx.drum, Aspects[0].aspect);
        sb.AppendLine($"## 3. Maze baselines (Layer A, standardized input, {Aspects[0].label} {grid0.x}×{grid0.y}, busyness {Params.BaselineBusyness01:0.0})");
        sb.AppendLine();
        sb.AppendLine("Every maze pattern asset uses the same note landings: every shipping motif's bursts. Roles and hardness are ignored here.");
        sb.AppendLine();
        sb.AppendLine("| Maze | Wall | Trapped | Depth when trapped | Geo/note | Tier | Seed spread |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var mb in baselines.OrderBy(m => m.geo.Count > 0 ? m.geo.Average() : float.MaxValue))
        {
            if (mb.geo.Count == 0) { sb.AppendLine($"| {mb.name} | | | | | | *{mb.error ?? "no data"}* |"); continue; }
            float g = mb.geo.Average();
            int t10 = TierIndex(Pct(mb.geo, 0.1f)), t90 = TierIndex(Pct(mb.geo, 0.9f));
            sb.AppendLine(string.Format(inv, "| {0} | {1:P0} | {2:P0} | {3:0.0} | {4} | {5} | {6} |",
                mb.name, mb.wall.Average(), mb.trap.Average(), mb.depth.Average(), Band(mb.geo, false),
                GeoTiers[TierIndex(g)].name, t90 - t10 >= 2 ? "⚠ crosses 2+ tiers" : t90 != t10 ? "1 tier" : "stable"));
        }
        sb.AppendLine();
    }

    private static string BuildSummary(List<MotifReport> reports)
    {
        var sb = new StringBuilder();
        foreach (var r in reports.Where(r => r.aspect == Aspects[0].label))
        {
            if (r.error != null) { sb.AppendLine($"  {r.motif}: {r.error}"); continue; }
            float geo = r.seeds.Average(s => s.geoPerNote);
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-28} geo/note {1:0.00} ({2}) cost/note {3:0.00} trapped {4:P0}{5}",
                r.motif, geo, GeoTiers[TierIndex(geo)].name, r.seeds.Average(s => s.costPerNote),
                r.seeds.Average(s => s.trapShare), r.warnings.Count > 0 ? $"  ⚠{r.warnings.Count}" : ""));
        }
        return sb.ToString();
    }

    // ───────────────────────────── Helpers ─────────────────────────────
    // "Drift ≤ 1 < Current ≤ 3 < … < Maelstrom"
    private static string BandLine(Func<int, float> max)
    {
        var parts = new List<string>();
        for (int t = 1; t < Tiers; t++)
            parts.Add(string.Format(CultureInfo.InvariantCulture, "{0} ≤ {1:0.##}", Table.Get(t).name, max(t)));
        parts.Add(Table.Get(Tiers).name);
        return string.Join(" < ", parts);
    }

    private static float P90Trapped(MotifReport r)
    {
        var c = r.pooled.Where(p => p.kind == ExtractionKind.Buried || p.kind == ExtractionKind.SealedPocket)
                        .Select(p => p.cost).ToList();
        return c.Count > 0 ? Pct(c, 0.9f) : 0f;
    }

    private static int TierIndex(float geoPerNote)
    {
        for (int i = 0; i < GeoTiers.Length; i++) if (geoPerNote <= GeoTiers[i].max) return i;
        return GeoTiers.Length - 1;
    }

    private static float Pct(IEnumerable<float> values, float q)
    {
        var v = values.OrderBy(x => x).ToList();
        if (v.Count == 0) return 0f;
        float idx = q * (v.Count - 1);
        int lo = Mathf.FloorToInt(idx), hi = Mathf.CeilToInt(idx);
        return Mathf.Lerp(v[lo], v[hi], idx - lo);
    }

    private static string Band(IEnumerable<float> values, bool percent)
    {
        var v = values.ToList();
        if (v.Count == 0) return "-";
        string F(float x) => percent ? (x * 100f).ToString("0", CultureInfo.InvariantCulture) + "%" : x.ToString("0.00", CultureInfo.InvariantCulture);
        return $"{F(v.Average())} [{F(Pct(v, 0.1f))}–{F(Pct(v, 0.9f))}]";
    }

    private static TerritoryStrategy ResolveStrategy(CosmicDustGeneratorConfig cfg, TerritoryStrategy motifStrategy)
    {
        // CosmicDustGenerator.ResolveTerritoryStrategy
        if (cfg != null && cfg.forceTerritoryStrategy != TerritoryStrategy.Default) return cfg.forceTerritoryStrategy;
        if (motifStrategy != TerritoryStrategy.Default) return motifStrategy;
        if (cfg != null && cfg.defaultTerritoryStrategy != TerritoryStrategy.Default) return cfg.defaultTerritoryStrategy;
        return TerritoryStrategy.LegacyVoronoi;
    }

    private static FillerPlacement ResolveFiller(CosmicDustGeneratorConfig cfg, FillerPlacement motifFiller)
    {
        // CosmicDustGenerator.ResolveFillerPlacement
        if (motifFiller != FillerPlacement.Default) return motifFiller;
        if (cfg != null && cfg.defaultFillerPlacement != FillerPlacement.Default) return cfg.defaultFillerPlacement;
        return FillerPlacement.Random;
    }

    // DrumTrackGridMapper.AutoSizeSpawnGridIfEnabled for a given screen aspect.
    private static Vector2Int GridSize(DrumTrackConfig cfg, float aspect)
    {
        int refCols = cfg != null && cfg.referenceColumns > 0 ? cfg.referenceColumns : 36;
        int refWidth = cfg != null && cfg.referenceWidthPx > 0 ? cfg.referenceWidthPx : 1920;
        float cellPx = refWidth / (float)refCols;
        int usable = Mathf.RoundToInt(Params.ReferenceHeightPx)
                     - Mathf.Max(0, cfg != null ? cfg.uiBottomPaddingPx : 160) - Mathf.Max(0, cfg != null ? cfg.uiTopPaddingPx : 52);
        int rows = Mathf.Max(1, Mathf.RoundToInt(usable / cellPx));
        float refAspect = refWidth / Params.ReferenceHeightPx;
        int cols = refCols;
        if ((cfg == null || cfg.scaleColumnsWithAspect) && refCols > 1)
        {
            int minCols = Mathf.Max(2, cfg != null ? cfg.minColumns : 36);
            int maxCols = Mathf.Max(minCols, cfg != null ? cfg.maxColumns : 80);
            cols = Mathf.Clamp(1 + Mathf.RoundToInt((refCols - 1) * (aspect / refAspect)), minCols, maxCols);
        }
        return new Vector2Int(cols, rows);
    }

    // Copy of CosmicDustGenerator GetHexDirections (even-q offset), as in MotifEnergyReport.
    private static List<Vector2Int> HexDirections(int row) => row % 2 == 0
        ? new List<Vector2Int> { new(1, 0), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1), new(0, -1) }
        : new List<Vector2Int> { new(1, 0), new(1, 1), new(0, 1), new(-1, 0), new(0, -1), new(1, -1) };

    private static T LoadFirst<T>(string nameHint) where T : UnityEngine.Object
    {
        T fallback = null;
        foreach (var g in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g));
            if (a == null) continue;
            if (a.name == nameHint) return a;
            fallback ??= a;
        }
        return fallback;
    }
}
