using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Report-only fuel budget audit (docs/audits/ENERGY_AUDIT.md). For every motif in the Phase Library, estimates
/// the boost fuel a crew spends to finish it and the note income it earns back, per ship and for
/// 1–4 players, from the live assets. Writes docs/audits/ENERGY_AUDIT_TABLES.md and logs a
/// summary. Nothing is modified.
///
/// This is a MODEL, not a simulation: every formula below mirrors a named piece of runtime code,
/// but routing skill, void refuels, bombs and failed releases are not modelled. The tunable
/// assumptions live in <see cref="Params"/>; calibrate them against play before trusting absolutes.
/// Relative comparisons (motif vs motif, ship vs ship) are the point.
/// </summary>
public static class MotifEnergyReport
{
    // ───────────────────────────── Assumptions (calibrate in play) ─────────────────────────────
    private static class Params
    {
        // Filler/wall cells carved per harvest to reach the role's flowers and get back out,
        // at 100% wall coverage. Scaled by the maze pattern's wall fraction. Estimate.
        public const float AccessCellsPerHarvest = 12f;
        // Zaps re-paid after failed attempts wilt flowers (RoleRegrowth.cs:109-167). 1 = never fail.
        public const float RetryFactor = 1.25f;
        // Seconds of boosting through open space per harvest (chasing the node, carrying notes home).
        public const float CruiseBoostSecondsPerHarvest = 2f;
        // Share of the plow's sweep width that lands on useful (target) cells. Flowers are scattered.
        public const float SweepEfficiency01 = 0.5f;
        // Dust cells touching the hull on average while carving (hull drain stacks per cell,
        // CosmicDust.Collision.cs:33-53).
        public const float HullContactCells = 1f;
        // Typical length of one boost hold, for the spool-up average (Vehicle.cs:360-368).
        public const float MeanBoostHoldSeconds = 1.5f;
        // Grid cell spacing in world units: ortho size 5 → 10 world tall; 40 cols over 16:9 ≈ 0.45.
        public const float CellWorldSize = 0.45f;
        // Maze seeds averaged for each pattern's wall fraction.
        public const int MazeSeeds = 6;
    }

    // Mirrors of fixed runtime constants.
    private const float FixedDt = 0.02f;                // ProjectSettings/TimeManager.asset
    private const int DefaultNoteAmount = 10;          // Note.prefab Collectable.amount (fuel per note caught)
    private const float DefaultEnergyDrainPerSecond = 1f; // Cosmic Potential.prefab CosmicDust.energyDrainPerSecond

    // Fallback wall fractions (docs/audits/TRAPPED_NOTES_AUDIT.md §7, busyness 0.5), by MazePatternConfig asset name
    // keyword, used only when the topology service can't run headless.
    private static readonly (string key, float frac)[] FallbackWallFractions =
    {
        ("Boulevard", 0.24f), ("Diamond", 0.23f), ("Dashed", 0.25f), ("Wavy", 0.28f),
        ("Hallway", 0.34f), ("Fat Ribbon", 0.34f), ("Braided Loops Existing", 0.44f), ("Braided", 0.34f),
        ("Starburst", 0.35f), ("Widening", 0.36f), ("Spiral", 0.37f), ("Nested", 0.38f),
        ("Gentle", 0.47f), ("Boulder", 0.55f), ("Round Clearing", 0.62f), ("Plus Plaza", 0.65f),
    };

    // ───────────────────────────── Data ─────────────────────────────
    internal sealed class Bin
    {
        public RoleVoiceKey voice;
        public int binIndex;
        public string riffName;
        public float events;      // authored riff events (territory weight; zaps fold long riffs into one bar)
        public int zaps;          // = notes released = flowers eaten (PhaseStar.EjectionLogic CountDiscoveryNotes)
        public float carve;       // MusicalRoleProfile.carveResistance01
        public float drain;       // MusicalRoleProfile.drainResistance01
        public float noteFuel;    // fuel per note caught (VehicleConfig.NoteFuel, role-scaled)
        public float Work => zaps / Mathf.Max(0.05f, 1f - carve); // docs/design/DIFFICULTY_SCALE.md "Work" unit
    }

    internal sealed class MotifRow
    {
        public string phase;
        public MotifProfile motif;
        public int harvests;          // nodesPerStar
        public int binsAvailable;
        public float wallFraction;
        public bool wallFromSim;
        public float busyness01;
        public float possibleNotes;   // Σ voices' mean notes per bin (CosmicDustGenerator.PossibleNotesPerRound)
        public List<List<Bin>> binsByVoice = new();
        public List<Bin> cheapest = new();
        public float meanZapsPerHarvest;
        public string warning;
    }

    private sealed class ShipCost
    {
        public float demand;          // crew fuel spent over the motif
        public float income;          // crew fuel earned from notes caught
        public float maxHarvest;      // costliest single harvest (fuel before its notes pay back)
        public float boostSeconds;
    }

    private static VehicleConfig s_cfg; // DefaultVehicleConfig — Role Energy knobs
    private static int s_noteAmount = DefaultNoteAmount;

    // ───────────────────────────── Entry points ─────────────────────────────
    [MenuItem("Tools/Astral Planes/Report Motif Energy Budget")]
    public static void Run()
    {
        string path = Generate(out string summary);
        Debug.Log($"[EnergyReport] wrote {path}\n{summary}");
    }

    /// <summary>Batch entry: Unity -batchmode -quit -projectPath … -executeMethod MotifEnergyReport.RunBatch</summary>
    public static void RunBatch()
    {
        try { Run(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    // ───────────────────────────── Generation ─────────────────────────────
    private static string Generate(out string summary)
    {
        var library = LoadFirst<PhaseLibrary>("Phase Library");
        if (library == null) throw new Exception("No PhaseLibrary asset found.");

        var ships = AssetDatabase.FindAssets("t:ShipMusicalProfile", new[] { "Assets/Resources/Profiles/Vehicles" })
            .Select(g => AssetDatabase.LoadAssetAtPath<ShipMusicalProfile>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(s => s != null).OrderBy(s => s.name).ToList();

        var dustCfg = LoadFirst<CosmicDustGeneratorConfig>("CosmicDustGeneratorConfig");
        var drumCfg = LoadFirst<PlayfieldConfig>("PlayfieldConfig");
        var itCfg = LoadFirst<InstrumentTrackConfig>("InstrumentTrackConfig");
        int maxBins = itCfg != null ? Mathf.Max(1, itCfg.maxLoopMultiplier) : 4;
        int noteAmount = ReadNoteAmount();
        s_cfg = AssetDatabase.LoadAssetAtPath<VehicleConfig>("Assets/Resources/Config/Ship/Gameplay/DefaultVehicleConfig.asset");
        float drainPerSec = ReadEnergyDrainPerSecond();
        Vector2Int grid = GridSize(drumCfg);

        s_noteAmount = noteAmount;
        var rows = BuildRows(library, maxBins, dustCfg, grid);

        var sb = new StringBuilder();
        WriteDoc(sb, rows, ships, noteAmount, drainPerSec, grid, maxBins);
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs/audits/ENERGY_AUDIT_TABLES.md"));
        File.WriteAllText(outPath, sb.ToString());

        summary = BuildSummary(rows, ships, noteAmount, drainPerSec);
        return outPath;
    }

    /// <summary>One row per library entry, in play order (shared with MotifStrategyReport).</summary>
    internal static List<MotifRow> BuildRows(PhaseLibrary library, int maxBins, CosmicDustGeneratorConfig dustCfg, Vector2Int grid)
    {
        var rows = new List<MotifRow>();
        var wallCache = new Dictionary<(MazePatternConfig, float), (float frac, bool sim)>();
        foreach (var phase in library.phases)
        {
            if (phase?.motifs == null) continue;
            foreach (var motif in phase.motifs)
            {
                if (motif == null) continue;
                rows.Add(BuildMotifRow(phase.phaseName, motif, maxBins, dustCfg, grid, wallCache));
            }
        }
        return rows;
    }

    private static MotifRow BuildMotifRow(string phase, MotifProfile motif, int maxBins,
        CosmicDustGeneratorConfig dustCfg, Vector2Int grid,
        Dictionary<(MazePatternConfig, float), (float frac, bool sim)> wallCache)
    {
        var row = new MotifRow { phase = phase, motif = motif, harvests = Mathf.Max(1, motif.nodesPerStar) };
        int binSize = Mathf.Max(1, motif.stepsPerLoop); // bin size = stepsPerLoop (InstrumentTrack.Lifecycle.cs:269)

        float noteSum = 0f; int noteVoices = 0;
        foreach (var voice in motif.GetActiveVoices())
        {
            var bins = new List<Bin>();
            float voiceNotes = 0f;
            for (int b = 0; b < maxBins; b++)
            {
                // RandomPerBin draws from a session seed; use the expectation over its configs instead.
                var configs = ConfigsForBin(motif, voice, b, maxBins);
                if (configs.Count == 0) continue;
                float zaps = 0f, carve = 0f, drain = 0f, notes = 0f, noteFuel = 0f;
                foreach (var cfg in configs)
                {
                    zaps += DistinctSteps(cfg, binSize);
                    notes += cfg.riff != null && cfg.riff.riff.events != null ? cfg.riff.riff.events.Count : 0;
                    carve += cfg.roleProfile != null ? cfg.roleProfile.carveResistance01 : 0f;
                    drain += cfg.roleProfile != null ? cfg.roleProfile.drainResistance01 : 0f;
                    noteFuel += s_cfg != null ? s_cfg.NoteFuel(cfg.roleProfile, s_noteAmount) : s_noteAmount;
                }
                int n = configs.Count;
                voiceNotes += notes / n;
                bins.Add(new Bin
                {
                    voice = voice, binIndex = b, events = notes / n,
                    riffName = n == 1 ? configs[0].riff?.name ?? "(none)" : $"random of {n}",
                    zaps = Mathf.Max(1, Mathf.RoundToInt(zaps / n)),
                    carve = carve / n, drain = drain / n, noteFuel = noteFuel / n,
                });
            }
            if (bins.Count == 0) continue;
            row.binsByVoice.Add(bins);
            noteSum += voiceNotes / bins.Count; noteVoices++;
        }

        // Busyness: same normalisation as MotifNoteDensityAnalyzer (note weight only; bpm weight is 0 in the asset).
        float minN = dustCfg != null ? dustCfg.minNotesPerBinPerVoice : 2f;
        float maxN = dustCfg != null ? dustCfg.maxNotesPerBinPerVoice : 16f;
        row.busyness01 = noteVoices > 0 ? Mathf.Clamp01(Mathf.InverseLerp(minN, maxN, noteSum / noteVoices)) : 0.5f;
        row.possibleNotes = noteSum;

        row.wallFraction = WallFraction(motif.mazePattern, grid, row.busyness01, wallCache, out row.wallFromSim);

        row.binsAvailable = row.binsByVoice.Sum(v => v.Count);
        if (row.binsByVoice.Count == 0)
            row.warning = "no playable roles";
        else if (row.harvests > row.binsAvailable)
            row.warning = $"nodesPerStar {row.harvests} > bins {row.binsAvailable}: cannot complete without refunds";

        row.cheapest = CheapestSequence(row.binsByVoice, Mathf.Min(row.harvests, row.binsAvailable));
        row.meanZapsPerHarvest = row.binsByVoice.Count == 0 ? 0f
            : row.binsByVoice.Average(v => (float)v.Average(b => b.zaps));
        return row;
    }

    // GetConfigForRoleAtBin, except RandomPerBin returns every matching config (expectation).
    internal static List<RoleMotifNoteSetConfig> ConfigsForBin(MotifProfile motif, RoleVoiceKey voice, int bin, int totalBins)
    {
        var matches = motif.roleNoteConfigs.Where(c => c != null && c.role == voice.role).ToList();
        if (matches.Count > 1 && matches[0].roleProfile != null
            && matches[0].roleProfile.configSelectionMode == RoleConfigSelectionMode.RandomPerBin)
            return matches;
        var cfg = motif.GetConfigForRoleAtBin(voice.role, bin, totalBins, voice.voiceIndex);
        return cfg != null ? new List<RoleMotifNoteSetConfig> { cfg } : new List<RoleMotifNoteSetConfig>();
    }

    // Mirrors PhaseStar.EjectionLogic.cs CountDiscoveryNotes: distinct bin-local steps.
    internal static int DistinctSteps(RoleMotifNoteSetConfig cfg, int binSize)
    {
        var events = cfg?.riff != null ? cfg.riff.riff.events : null;
        if (events == null || events.Count == 0) return 0;
        var seen = new HashSet<int>();
        foreach (var e in events) if (e.step >= 0) seen.Add(e.step % binSize);
        return seen.Count;
    }

    // Lowest-Work sequence of N harvests where each voice fills its bins in order (bin 0 first).
    // DP over voices × harvests taken, choosing a prefix length per voice.
    private static List<Bin> CheapestSequence(List<List<Bin>> byVoice, int n)
    {
        var result = new List<Bin>();
        if (n <= 0 || byVoice.Count == 0) return result;
        int V = byVoice.Count;
        var best = new float[V + 1, n + 1];
        var pick = new int[V + 1, n + 1];
        for (int k = 1; k <= n; k++) best[0, k] = float.PositiveInfinity;
        for (int v = 1; v <= V; v++)
        {
            var bins = byVoice[v - 1];
            for (int k = 0; k <= n; k++)
            {
                best[v, k] = float.PositiveInfinity;
                float prefix = 0f;
                for (int t = 0; t <= Mathf.Min(k, bins.Count); t++)
                {
                    if (t > 0) prefix += bins[t - 1].Work;
                    float c = best[v - 1, k - t] + prefix;
                    if (c < best[v, k]) { best[v, k] = c; pick[v, k] = t; }
                }
            }
        }
        int rem = n;
        for (int v = V; v >= 1; v--)
        {
            int t = pick[v, rem];
            for (int i = 0; i < t; i++) result.Add(byVoice[v - 1][i]);
            rem -= t;
        }
        return result;
    }

    // ───────────────────────────── Maze walls ─────────────────────────────
    private static float WallFraction(MazePatternConfig pattern, Vector2Int grid, float busyness01,
        Dictionary<(MazePatternConfig, float), (float frac, bool sim)> cache, out bool fromSim)
    {
        fromSim = false;
        if (pattern == null) return 1f; // generator falls back to FullFill
        // Busyness nudges wall counts; bucket at 0.1 so shared patterns aren't re-simulated per motif.
        float bucket = Mathf.Round(busyness01 * 10f) / 10f;
        if (cache.TryGetValue((pattern, bucket), out var hit)) { fromSim = hit.sim; return hit.frac; }

        float frac = SimulateWallFraction(pattern, grid, bucket);
        bool sim = frac >= 0f;
        if (!sim)
        {
            frac = 0.33f;
            foreach (var (k, f) in FallbackWallFractions)
                if (pattern.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { frac = f; break; }
        }
        cache[(pattern, bucket)] = (frac, sim);
        fromSim = sim;
        return frac;
    }

    // Runs the real MazeTopologyService on an empty grid (no star/ship holes, no vault) and averages
    // the solid share over a few seeds. Returns -1 if it can't run outside a scene.
    private static float SimulateWallFraction(MazePatternConfig pattern, Vector2Int grid, float busyness01)
    {
        var saved = UnityEngine.Random.state;
        try
        {
            var svc = new MazeTopologyService();
            int w = grid.x, h = grid.y;
            var star = new Vector2Int(w / 2, h / 2);
            float total = 0f;
            for (int s = 0; s < Params.MazeSeeds; s++)
            {
                UnityEngine.Random.InitState(9173 + s * 31);
                var ctx = new MazeTopologyService.Context
                {
                    Width = w, Height = h, StarCell = star,
                    IsCellAvailable = (x, y) => true,
                    IsBlocked = c => (uint)c.x >= (uint)w || (uint)c.y >= (uint)h || c == star,
                    NormalizeCell = null,
                    Busyness01 = busyness01,
                };
                var solid = svc.BuildSolidCells(pattern, ctx);
                total += solid.Count / (float)(w * h);
            }
            return total / Params.MazeSeeds;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[EnergyReport] maze sim failed for {pattern.name}, using fallback table: {e.Message}");
            return -1f;
        }
        finally { UnityEngine.Random.state = saved; }
    }


    // DrumTrackGridMapper.AutoSizeSpawnGridIfEnabled at the reference aspect.
    internal static Vector2Int GridSize(PlayfieldConfig cfg)
    {
        int cols = cfg != null && cfg.referenceColumns > 0 ? cfg.referenceColumns : 40;
        float cellPx = (cfg != null && cfg.referenceWidthPx > 0 ? cfg.referenceWidthPx : 1920) / (float)cols;
        int usable = 1080 - (cfg != null ? cfg.uiBottomPaddingPx + cfg.uiTopPaddingPx : 212);
        return new Vector2Int(cols, Mathf.Max(1, Mathf.RoundToInt(usable / cellPx)));
    }

    // ───────────────────────────── Ship cost model ─────────────────────────────
    // Boost seconds to carve one cell of resistance `carve`:
    //   chips/tick = chip × (1 − carve × (1 − bypass))      CosmicDustGenerator.CellLifecycle.cs:96-123
    //   ticks to break (1 HP) = ceil(1 / chips per tick)
    //   a cell sits under the plow for (depth+1) cells of travel   Vehicle.Plow.cs:122-124
    //   travel speed = maxSpeed × (1 − carveVelocityDrainPerCell × carve)  Vehicle.Plow.cs:152
    //   seconds per cell = max(travel per cell, ticks × dt / (depth+1)) / useful sweep width
    // Shared with the runtime fuel budget (Assets/Scripts/Music/MotifFuelBudget.cs) so the two can't drift.
    private static float SecondsPerCell(ShipMusicalProfile s, float carve) =>
        MotifFuelBudget.SecondsPerCell(s, s_cfg, carve, Params.CellWorldSize);

    // Role Energy per role cell (VehicleConfig, CosmicDustGenerator.ChipDustByVehicle):
    //   cost  = carveFuelPerCell × carve pressure, charged once when the cell breaks (§8)
    //   yield = FreshDustYield(h) the first time the cell is carved since the maze grew
    private static float RoleCarveCost(ShipMusicalProfile s, float carve)
    {
        if (s_cfg == null) return 0f;
        return s_cfg.CarveCellFuelCost(s_cfg.CarvePressure01(carve, s));
    }

    private static float FreshYield(float carve) => s_cfg != null ? s_cfg.FreshDustYield(carve) : 0f;

    // Mean share of burnRate paid over one boost hold (Vehicle.cs:360-368: 25%→100% over spool-up).
    private static float SpoolFactor(ShipMusicalProfile s) => MotifFuelBudget.SpoolFactor(s);

    // Fuel per boost second while carving dust of (carve, drain):
    //   flat burn = burnRate × spool factor                         Vehicle.cs:360-368
    //   hull drain = cells × energyDrainPerSecond × (1−0.9·drain) × (1+4·carve)   CosmicDust.Collision.cs:33-53
    private static float FuelPerSecond(ShipMusicalProfile s, float carve, float drain, float drainPerSec)
    {
        float hull = Params.HullContactCells * drainPerSec * Mathf.Lerp(1f, 0.1f, drain) * Mathf.Lerp(1f, 5f, carve);
        return s.burnRate * SpoolFactor(s) + hull;
    }

    // Fuel for one harvest of `bin` (crew total): the role cells it eats (× retries), filler access
    // cells, and cruise boosting. Income = one note (fuel amount) per zap.
    private static float HarvestFuel(ShipMusicalProfile s, Bin bin, float wallFraction, float drainPerSec, out float boostSeconds)
    {
        float roleCells = bin.zaps * Params.RetryFactor;
        float accessCells = Params.AccessCellsPerHarvest * wallFraction;
        float roleSec = roleCells * SecondsPerCell(s, bin.carve);
        float accessSec = accessCells * SecondsPerCell(s, 0f);
        float cruiseSec = Params.CruiseBoostSecondsPerHarvest;
        boostSeconds = roleSec + accessSec + cruiseSec;
        // Role energy: every role cell pays its chip cost; only the voice's first harvest carves
        // fresh (never-carved) territory, later harvests eat regrown cells that yield nothing.
        float roleEnergy = roleCells * RoleCarveCost(s, bin.carve)
                         - (bin.binIndex == 0 ? bin.zaps * FreshYield(bin.carve) : 0f);
        return roleSec * FuelPerSecond(s, bin.carve, bin.drain, drainPerSec)
             + accessSec * FuelPerSecond(s, 0f, 0f, drainPerSec)
             + cruiseSec * s.burnRate * SpoolFactor(s)
             + roleEnergy;
    }

    private static ShipCost CostCheapest(MotifRow row, ShipMusicalProfile s, int noteAmount, float drainPerSec)
    {
        var c = new ShipCost();
        foreach (var bin in row.cheapest)
        {
            float f = HarvestFuel(s, bin, row.wallFraction, drainPerSec, out float sec);
            c.demand += f; c.boostSeconds += sec; c.income += bin.zaps * bin.noteFuel;
            c.maxHarvest = Mathf.Max(c.maxHarvest, f);
        }
        return c;
    }

    // Mean sequence: N harvests at the mean over voices of each voice's mean bin.
    private static ShipCost CostMean(MotifRow row, ShipMusicalProfile s, int noteAmount, float drainPerSec)
    {
        var c = new ShipCost();
        if (row.binsByVoice.Count == 0) return c;
        float fuel = 0f, sec = 0f, inc = 0f, max = 0f;
        foreach (var voice in row.binsByVoice)
        {
            float vf = 0f, vs = 0f, vi = 0f;
            foreach (var bin in voice)
            {
                float f = HarvestFuel(s, bin, row.wallFraction, drainPerSec, out float bs);
                vf += f; vs += bs; vi += bin.zaps * bin.noteFuel;
                max = Mathf.Max(max, f);
            }
            fuel += vf / voice.Count; sec += vs / voice.Count; inc += vi / voice.Count;
        }
        int v = row.binsByVoice.Count;
        c.demand = row.harvests * fuel / v;
        c.boostSeconds = row.harvests * sec / v;
        c.income = row.harvests * inc / v;
        c.maxHarvest = max;
        return c;
    }

    // ───────────────────────────── Output ─────────────────────────────
    private static void WriteDoc(StringBuilder sb, List<MotifRow> rows, List<ShipMusicalProfile> ships,
        int noteAmount, float drainPerSec, Vector2Int grid, int maxBins)
    {
        var ci = CultureInfo.InvariantCulture;
        string F(float v, string fmt = "0.0") => float.IsInfinity(v) ? "∞" : v.ToString(fmt, ci);

        sb.AppendLine("# Energy Audit — Generated Tables");
        sb.AppendLine();
        sb.AppendLine($"_Generated {DateTime.Now:yyyy-MM-dd HH:mm} by Tools/Astral Planes/Report Motif Energy Budget " +
                      "(Assets/Editor/MotifEnergyReport.cs). Do not hand-edit; see docs/audits/ENERGY_AUDIT.md for the analysis._");
        sb.AppendLine();
        sb.AppendLine("## Assumptions");
        sb.AppendLine();
        sb.AppendLine("| Parameter | Value | Meaning |");
        sb.AppendLine("|---|---|---|");
        sb.AppendLine($"| Access cells per harvest | {Params.AccessCellsPerHarvest} × wall fraction | filler carved to reach flowers and leave (estimate) |");
        sb.AppendLine($"| Retry factor | {Params.RetryFactor} | zaps re-paid after wilts |");
        sb.AppendLine($"| Cruise boost per harvest | {Params.CruiseBoostSecondsPerHarvest} s | boosting through open space (chase node, carry home) |");
        sb.AppendLine($"| Sweep efficiency | {Params.SweepEfficiency01} | share of plow width hitting target cells |");
        sb.AppendLine($"| Hull contact cells | {Params.HullContactCells} | dust cells touching hull while carving |");
        sb.AppendLine($"| Mean boost hold | {Params.MeanBoostHoldSeconds} s | for the spool-up average |");
        sb.AppendLine($"| Cell world size | {Params.CellWorldSize} | grid {grid.x}×{grid.y} |");
        sb.AppendLine($"| Note fuel | role-scaled (see Role energy); flat fallback +{noteAmount} | Collectable.Collection.cs:124, VehicleConfig.NoteFuel |");
        sb.AppendLine($"| Hull drain base | {drainPerSec}/s per cell | Cosmic Potential.prefab energyDrainPerSecond |");
        sb.AppendLine($"| Bins per role | {maxBins} | InstrumentTrackConfig.maxLoopMultiplier |");
        sb.AppendLine();
        sb.AppendLine("Not modelled: gravity-void refuel (+5/s), bombs, failed-release refunds (+2.5), SuperNode shards, " +
                      "exit-wisp refill (full tank, grabbing ship only), routing skill.");
        sb.AppendLine();

        // Ships
        sb.AppendLine("## Ships");
        sb.AppendLine();
        sb.AppendLine("Fuel per carved cell = boost seconds per cell × fuel per boost second. Columns: filler (0), Lead (0.3), Harmony (0.5), Bass (0.8), Groove (0.85).");
        sb.AppendLine();
        sb.AppendLine("| Ship | Tank | Burn/s | Full-boost s | Spool s | Sweep | Depth | Chip | Bypass | fuel/cell 0 | 0.3 | 0.5 | 0.8 | 0.85 |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        var probe = new[] { (0f, 0f), (0.3f, 0.75f), (0.5f, 0.4f), (0.8f, 0.25f), (0.85f, 0.25f) };
        foreach (var s in ships)
        {
            float fullBoost = s.capacity / Mathf.Max(0.001f, s.burnRate * SpoolFactor(s));
            sb.Append($"| {s.name} | {F(s.capacity, "0")} | {F(s.burnRate)} | {F(fullBoost, "0.00")} | {F(s.boostSpoolUpSeconds)} | " +
                      $"{2 * s.plowHalfWidthCells + 1} | {s.plowDepthCells} | {s.plowChipAmount} | {F(s.carveResistanceBypass01, "0.00")} |");
            foreach (var (c, d) in probe)
                sb.Append($" {F(SecondsPerCell(s, c) * FuelPerSecond(s, c, d, drainPerSec), "0.00")} |");
            sb.AppendLine();
        }
        sb.AppendLine();

        // Ship × role cheat-sheet
        sb.AppendLine("## Role energy — ship × role (fuel per role cell, docs/audits/ENERGY_AUDIT.md §7–8)");
        sb.AppendLine();
        if (s_cfg != null)
            sb.AppendLine($"Role Energy {(s_cfg.roleEnergyEnabled ? "ON" : "OFF")}: note fuel {F(s_cfg.noteFuelMin)}→{F(s_cfg.noteFuelMax)}, " +
                          $"carve {F(s_cfg.carveFuelPerCell, "0.00")}/cell × pressure (h × (1 − bypass) / chip^{F(s_cfg.chipPressureExponent, "0.00")}), " +
                          $"pushback max {F(s_cfg.carvePushbackMax, "0.00")}, fresh yield {F(s_cfg.freshDustYieldMin, "0.00")}→{F(s_cfg.freshDustYieldMax, "0.00")} (lerp by hardness h).");
        sb.AppendLine();
        sb.AppendLine("Each cell: **fresh net** (yield − chip cost, first carve) / **regrown cost** (chip cost only). Positive = the ship gains fuel carving that role. Boost burn while carving is extra.");
        sb.AppendLine();
        var roleProbe = new[] { ("Rhythm", 0.10f), ("Lead", 0.30f), ("Harmony", 0.50f), ("Groove (soft)", 0.55f), ("Bass", 0.78f), ("Groove (hard)", 0.85f) };
        sb.Append("| Ship | chip / bypass |"); foreach (var (n, h) in roleProbe) sb.Append($" {n} h{F(h, "0.00")} |"); sb.AppendLine();
        sb.Append("|---|---|"); foreach (var _ in roleProbe) sb.Append("---|"); sb.AppendLine();
        foreach (var s in ships)
        {
            sb.Append($"| {s.name} | {s.plowChipAmount} / {F(s.carveResistanceBypass01, "0.0")} |");
            foreach (var (n, h) in roleProbe)
            {
                float cost = RoleCarveCost(s, h);
                sb.Append($" {(FreshYield(h) - cost >= 0 ? "+" : "")}{F(FreshYield(h) - cost, "0.00")} / −{F(cost, "0.00")} |");
            }
            sb.AppendLine();
        }
        sb.AppendLine();
        if (s_cfg != null)
        {
            sb.AppendLine("Carve pressure / boost speed while carving (docs/audits/ENERGY_AUDIT.md §8):");
            sb.AppendLine();
            sb.Append("| Ship |"); foreach (var (n, h) in roleProbe) sb.Append($" {n} |"); sb.AppendLine();
            sb.Append("|---|"); foreach (var _ in roleProbe) sb.Append("---|"); sb.AppendLine();
            foreach (var s in ships)
            {
                sb.Append($"| {s.name} |");
                foreach (var (n, h) in roleProbe)
                {
                    float p = s_cfg.CarvePressure01(h, s);
                    sb.Append($" {F(p, "0.00")} / {F(s_cfg.CarvePushbackSpeedMul(p) * 100f, "0")}% |");
                }
                sb.AppendLine();
            }
            sb.AppendLine();
        }
        sb.AppendLine("Note fuel by role h: " + string.Join(", ", roleProbe.Select(x => $"{x.Item1} {F(s_cfg != null ? Mathf.Lerp(s_cfg.noteFuelMin, s_cfg.noteFuelMax, x.Item2) : noteAmount, "0.0")}")) + ".");
        sb.AppendLine();

        // Motifs
        sb.AppendLine("## Motifs");
        sb.AppendLine();
        sb.AppendLine("Zaps = flowers eaten = notes released (one per distinct bin-local step). Income per motif = zaps × note fuel. " +
                      "Cheapest = lowest-Work legal sequence (bins fill in order per voice); Mean = N × mean bin.");
        sb.AppendLine();
        sb.AppendLine("| Phase | Motif | N | Bins | Voices | Maze | Wall % | Busy | Mean zaps | Cheapest zaps | Mean income | Ref demand (mean ship) | Notes |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var r in rows)
        {
            float refDemand = ships.Count == 0 ? 0f : ships.Average(s => CostMean(r, s, noteAmount, drainPerSec).demand);
            float income = ships.Count == 0 ? 0f : CostMean(r, ships[0], noteAmount, drainPerSec).income;
            string voices = string.Join(", ", r.binsByVoice.Select(v =>
                $"{v[0].voice.role}{(v[0].voice.voiceIndex > 0 ? "#" + v[0].voice.voiceIndex : "")} {string.Join("/", v.Select(b => b.zaps))}@{F(v[0].carve, "0.00")}"));
            sb.AppendLine($"| {r.phase} | {r.motif.name} | {r.harvests} | {r.binsAvailable} | {voices} | " +
                          $"{(r.motif.mazePattern != null ? r.motif.mazePattern.name : "FullFill")} | {F(r.wallFraction * 100f, "0")}{(r.wallFromSim ? "" : "*")} | " +
                          $"{F(r.busyness01, "0.00")} | {F(r.harvests * r.meanZapsPerHarvest)} | {r.cheapest.Sum(b => b.zaps)} | " +
                          $"{F(income, "0")} | {F(refDemand, "0")} | {r.warning ?? ""} |");
        }
        sb.AppendLine();
        sb.AppendLine("`*` = wall fraction from the fallback table (maze sim unavailable).");
        sb.AppendLine();

        // Matrices
        foreach (int players in new[] { 1, 2, 4 })
        {
            sb.AppendLine($"## Tank ratio, {players} player{(players > 1 ? "s" : "")} — mean sequence");
            sb.AppendLine();
            sb.AppendLine("Cell = **gross** fuel burned per ship ÷ tank (net after note income). " +
                          "Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. " +
                          "`!` = one harvest share costs more than a full tank.");
            sb.AppendLine();
            sb.Append("| Motif |"); foreach (var s in ships) sb.Append($" {s.name} |"); sb.AppendLine();
            sb.Append("|---|"); foreach (var _ in ships) sb.Append("---|"); sb.AppendLine();
            foreach (var r in rows)
            {
                sb.Append($"| {r.motif.name} |");
                foreach (var s in ships)
                {
                    var c = CostMean(r, s, noteAmount, drainPerSec);
                    float gross = c.demand / players / s.capacity;
                    float net = (c.demand - c.income) / players / s.capacity;
                    bool bang = c.maxHarvest / players > s.capacity;
                    sb.Append($" {F(gross, "0.00")} ({F(net, "0.00")}){(bang ? " !" : "")} |");
                }
                sb.AppendLine();
            }
            sb.AppendLine();
        }

        WriteBudgetSection(sb, rows, ships, grid, F);

        // CSV
        sb.AppendLine("## Full data (CSV)");
        sb.AppendLine();
        sb.AppendLine("<details><summary>phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio</summary>");
        sb.AppendLine();
        sb.AppendLine("```csv");
        sb.AppendLine("phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio");
        foreach (var r in rows)
        foreach (var s in ships)
        foreach (var (seq, c) in new[] { ("mean", CostMean(r, s, noteAmount, drainPerSec)), ("cheapest", CostCheapest(r, s, noteAmount, drainPerSec)) })
        for (int p = 1; p <= 4; p++)
        {
            sb.AppendLine(string.Join(",", Csv(r.phase), Csv(r.motif.name), s.name, p, seq,
                F(c.demand / p, "0.0"), F(c.income / p, "0.0"), F(c.boostSeconds / p, "0.00"), F(c.maxHarvest / p, "0.0"),
                F(s.capacity, "0"), F(c.demand / p / s.capacity, "0.000"), F((c.demand - c.income) / p / s.capacity, "0.000")));
        }
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("</details>");
    }

    // Runtime fuel budget (MotifFuelBudget, docs/audits/ENERGY_AUDIT.md §9): what one note pays per
    // discovering ship at the motif's tightness, on a fresh maze. Trap cost = the trap tier's target
    // cost per note (0 when untiered: natural trapping varies per burst at runtime).
    private static void WriteBudgetSection(StringBuilder sb, List<MotifRow> rows, List<ShipMusicalProfile> ships,
        Vector2Int grid, Func<float, string, string> F)
    {
        if (s_cfg == null) return;
        var table = TrapDifficultyTable.Instance;
        sb.AppendLine("## Fuel budget — per-note fuel by discovering ship (docs/audits/ENERGY_AUDIT.md §9)");
        sb.AppendLine();
        sb.AppendLine($"Budget {(s_cfg.fuelBudgetEnabled ? "ON" : "OFF")}. Default tightness {F(s_cfg.defaultEnergyTightness, "0.00")}, " +
                      $"cruise {F(s_cfg.budgetCruiseSecondsPerNote, "0.00")} s/note, access {F(s_cfg.budgetAccessCellsPerDustPerNote, "0.00")} cells per dust/note " +
                      $"(cap {F(s_cfg.budgetMaxAccessCellsPerNote, "0")}), clamp {F(s_cfg.budgetMinNoteFuel, "0")}–{F(s_cfg.budgetMaxNoteFuel, "0")}. " +
                      "Flat = the old role-scaled NoteFuel (mean over bins). Dust = wall fraction × grid; trap = tier target cost/note.");
        sb.AppendLine();
        sb.Append("| Phase | Motif | Tight | Dust | Notes/round | Trap/note | Flat |");
        foreach (var s in ships) sb.Append($" {s.name} |");
        sb.AppendLine();
        sb.Append("|---|---|---|---|---|---|---|");
        foreach (var _ in ships) sb.Append("---|");
        sb.AppendLine();
        foreach (var row in rows)
        {
            if (row.binsByVoice.Count == 0) continue;
            float tight = row.motif.ResolveEnergyTightness(s_cfg.defaultEnergyTightness);
            int dust = Mathf.RoundToInt(row.wallFraction * grid.x * grid.y);
            float trap = row.motif.trapDifficultyTier > 0 && table != null ? table.Get(row.motif.trapDifficultyTier).targetCostPerNote : 0f;
            float flat = (float)row.binsByVoice.Average(v => v.Average(b => b.noteFuel));
            var ctx = new MotifFuelBudget.Context
            {
                liveDustCells = dust, possibleNotes = Mathf.Max(1f, row.possibleNotes),
                tightness = tight, cellWorld = Params.CellWorldSize,
            };
            var depths = new[] { Mathf.CeilToInt(trap) };
            var costs = new[] { trap };
            sb.Append($"| {row.phase} | {row.motif.name} | {F(tight, "0.00")} | {dust} | {F(row.possibleNotes, "0.#")} | {F(trap, "0.0")} | {F(flat, "0.0")} |");
            foreach (var s in ships)
                sb.Append($" {F(MotifFuelBudget.BurstNoteFuel(s, s_cfg, ctx, depths, costs, out _), "0.0")} |");
            sb.AppendLine();
        }
        sb.AppendLine();
    }

    private static string BuildSummary(List<MotifRow> rows, List<ShipMusicalProfile> ships, int noteAmount, float drainPerSec)
    {
        var sb = new StringBuilder();
        foreach (var r in rows)
        {
            var ratios = ships.Select(s => (s.name, g: CostMean(r, s, noteAmount, drainPerSec).demand / s.capacity)).ToList();
            var hi = ratios.OrderByDescending(x => x.g).First();
            var lo = ratios.OrderBy(x => x.g).First();
            sb.AppendLine($"  {r.phase} / {r.motif.name}: N={r.harvests} solo gross tank ratio {lo.g:0.00} ({lo.name}) … {hi.g:0.00} ({hi.name}){(r.warning != null ? "  ⚠ " + r.warning : "")}");
        }
        return sb.ToString();
    }

    private static string Csv(string s) => s != null && (s.Contains(',') || s.Contains('"')) ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    // ───────────────────────────── Asset helpers ─────────────────────────────
    internal static T LoadFirst<T>(string nameHint) where T : UnityEngine.Object
    {
        var guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
        T fallback = null;
        foreach (var g in guids)
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g));
            if (a == null) continue;
            if (a.name == nameHint) return a;
            fallback ??= a;
        }
        return fallback;
    }

    private static int ReadNoteAmount()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interactable Objects/Note.prefab");
        var col = prefab != null ? prefab.GetComponentInChildren<Collectable>(true) : null;
        return col != null ? col.amount : DefaultNoteAmount;
    }

    private static float ReadEnergyDrainPerSecond()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interactable Objects/Cosmic Potential.prefab");
        var dust = prefab != null ? prefab.GetComponentInChildren<CosmicDust>(true) : null;
        if (dust == null) return DefaultEnergyDrainPerSecond;
        // interaction is private; read the serialized value.
        var prop = new SerializedObject(dust).FindProperty("interaction.energyDrainPerSecond");
        return prop != null ? prop.floatValue : DefaultEnergyDrainPerSecond;
    }
}
