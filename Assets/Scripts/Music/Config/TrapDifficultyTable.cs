using System;
using UnityEngine;

/// <summary>
/// The five trap difficulty tiers (docs/audits/TRAPPED_NOTES_AUDIT.md §8, docs/design/DIFFICULTY_SCALE.md §3.5) and what
/// tier-guided note placement aims for at each. Units are filler cells for the real hull:
/// one carve through generic filler = 1, through Bass ≈ 4.5 (1 / (1 − carve resistance)).
///
/// LOAD = mean weighted extraction cost per note (free notes count 0).
/// SEVERITY = cost of a single trapped note (the report grades by its p90).
///
/// Read by the note spawner (MotifProfile.trapDifficultyTier → TrapBudgetLedger) and by the
/// editor Motif Trap Difficulty report, so grading and placement share one table. Loaded from
/// Resources/Config/Dust & Maze/Gameplay/TrapDifficultyTable; built-in defaults (the 2026-12-06 calibration) apply
/// when the asset is missing.
/// </summary>
[CreateAssetMenu(fileName = "TrapDifficultyTable", menuName = "Astral Planes/Dust & Maze/Trap Difficulty Table")]
public class TrapDifficultyTable : ScriptableObject
{
    [Serializable]
    public struct Tier
    {
        public string name;
        [Tooltip("Upper edge of this tier's LOAD band: mean extraction cost per note. The top tier's value is ignored (open-ended).")]
        public float loadMax;
        [Tooltip("Upper edge of this tier's SEVERITY band: p90 cost of one trapped note. The top tier's value is ignored (open-ended).")]
        public float severityMax;
        [Tooltip("What guided placement aims for: mean extraction cost per note across the whole motif run.")]
        public float targetCostPerNote;
        [Tooltip("Ceiling for any single note in guided placement: the budget never asks one note for more than this, and a note is never moved into a cell costlier than this.")]
        public float maxSingleCost;
    }

    public const int TierCount = 5;

    [Tooltip("Tiers 1–5 in order: Drift, Current, Undertow, Riptide, Maelstrom.")]
    public Tier[] tiers = DefaultTiers();

    [Min(0f), Tooltip("Guided placement: how strongly staying near the musical cell beats a closer cost match. " +
                      "Score = |cost − wanted| + this × distance / radius, both in filler units: a full-radius move is worth this much cost error.")]
    public float displacementWeight = 0.35f;

    [Min(0f), Tooltip("Guided placement: a note counts as a fallback in [TRAP] when the cost its budget wants lies outside the range of costs within the nudge radius by more than this × max(1, tier target).")]
    public float fallbackTolerance = 0.5f;

    [Range(0, 4), Tooltip("Intentional traps (sealed in their landing cell's dust) need at least this many of the cell's 4 sides " +
                          "to be dust, wall or grid edge, so the note reads as inside a mass rather than hanging in a thin strip. " +
                          "Thin spots are padded with filler dust (TrapEnclosure); a cell that can't reach this isn't sealed. 0 = off.")]
    public int minEnclosedSides = 3;

    [Range(0, 4), Tooltip("Sides a sealed trap is padded up to when it can be (4 = boxed in on every side; the costliest sides are " +
                          "padded first, so a side that must stay open is the cheapest way in). Never below minEnclosedSides.")]
    public int targetEnclosedSides = 4;

    public static Tier[] DefaultTiers() => new[]
    {
        new Tier { name = "Drift",     loadMax = 1f,  severityMax = 5f,  targetCostPerNote = 0.5f, maxSingleCost = 5f  },
        new Tier { name = "Current",   loadMax = 3f,  severityMax = 10f, targetCostPerNote = 2f,   maxSingleCost = 10f },
        new Tier { name = "Undertow",  loadMax = 6f,  severityMax = 20f, targetCostPerNote = 4.5f, maxSingleCost = 20f },
        new Tier { name = "Riptide",   loadMax = 12f, severityMax = 35f, targetCostPerNote = 9f,   maxSingleCost = 35f },
        new Tier { name = "Maelstrom", loadMax = float.PositiveInfinity, severityMax = float.PositiveInfinity, targetCostPerNote = 16f, maxSingleCost = 60f },
    };

    private const string ResourcePath = "Config/Dust & Maze/Gameplay/TrapDifficultyTable";
    private static TrapDifficultyTable _instance;

    /// <summary>The Resources asset, or an in-memory table with the built-in defaults.</summary>
    public static TrapDifficultyTable Instance
    {
        get
        {
            if (_instance != null) return _instance;
            _instance = Resources.Load<TrapDifficultyTable>(ResourcePath);
            if (_instance == null)
            {
                _instance = CreateInstance<TrapDifficultyTable>();
                _instance.name = "TrapDifficultyTable (defaults)";
                _instance.hideFlags = HideFlags.DontSave;
            }
            return _instance;
        }
    }

    /// <summary>Tier 1–5 (clamped).</summary>
    public Tier Get(int tier)
    {
        var t = tiers != null && tiers.Length == TierCount ? tiers : DefaultTiers();
        return t[Mathf.Clamp(tier, 1, TierCount) - 1];
    }

    /// <summary>"1 Drift" … "5 Maelstrom".</summary>
    public string Label(int tier) => $"{Mathf.Clamp(tier, 1, TierCount)} {Get(tier).name}";

    /// <summary>Tier (1–5) whose LOAD band contains <paramref name="costPerNote"/>.</summary>
    public int LoadTier(float costPerNote)
    {
        for (int i = 1; i < TierCount; i++) if (costPerNote <= Get(i).loadMax) return i;
        return TierCount;
    }

    /// <summary>Tier (1–5) whose SEVERITY band contains <paramref name="singleCost"/>.</summary>
    public int SeverityTier(float singleCost)
    {
        for (int i = 1; i < TierCount; i++) if (singleCost <= Get(i).severityMax) return i;
        return TierCount;
    }

    private void OnValidate()
    {
        if (tiers == null || tiers.Length != TierCount)
            Debug.LogWarning($"[TrapDifficultyTable] {name}: expected {TierCount} tiers; built-in defaults are used until fixed.", this);
    }
}
