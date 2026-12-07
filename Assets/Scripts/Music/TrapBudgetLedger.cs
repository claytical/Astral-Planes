using UnityEngine;

/// <summary>
/// Tier-guided trap placement budget for one motif run (trap difficulty plan, Stage 4). Shared by
/// every track of the motif (owned by InstrumentTrackController) and reset where the maze is
/// generated, so a fresh start and a same-motif restart both begin from zero.
///
/// Error diffusion on extraction cost: each note asks for whatever keeps the running total on
/// target, wanted = target × (notes + 1) − cost so far, clamped to [0, the tier's max single cost].
/// A note that lands cheaper than wanted carries the shortfall to the next note — in any burst,
/// on any track — so a four-note motif can meet its load through one deep trap rather than four
/// shallow ones, and a motif whose maze offers no dust near the music simply stays under target.
/// The start offset (±half a note's target) comes from SessionGenome, so runs are reproducible
/// per session seed but bursts don't all open on the same foot.
/// </summary>
public sealed class TrapBudgetLedger
{
    public MotifProfile Motif { get; private set; }
    public int Tier { get; private set; }
    public float TargetPerNote { get; private set; }
    public float MaxSingleCost { get; private set; }
    public int NotesPlaced { get; private set; }
    public float CostPlaced { get; private set; }
    public int Fallbacks { get; private set; }
    public int Resets { get; private set; }

    private float _offset;

    public bool IsActive => Motif != null && Tier > 0;

    /// <summary>Mean cost per note placed so far (0 before the first note).</summary>
    public float AchievedPerNote => NotesPlaced > 0 ? CostPlaced / NotesPlaced : 0f;

    /// <summary>Starts a fresh run for <paramref name="motif"/> (inactive when its tier is 0).</summary>
    public void Reset(MotifProfile motif, string reason)
    {
        Motif = motif;
        Resets++;
        int tier = motif != null ? Mathf.Clamp(motif.trapDifficultyTier, 0, TrapDifficultyTable.TierCount) : 0;
        float offset01 = tier > 0 ? (float)SessionGenome.For($"trap-ledger:{motif.motifId}:{Resets}").NextDouble() : 0.5f;
        Begin(tier, offset01);

        if (Tier > 0 && GameFlowManager.VerboseLogging)
            Debug.Log($"[TRAP] ledger reset motif={motif.motifId} tier={TrapDifficultyTable.Instance.Label(Tier)} " +
                      $"target={TargetPerNote:0.0}/note maxSingle={MaxSingleCost:0.0} offset={_offset:0.00} reason={reason}");
    }

    /// <summary>
    /// Starts a run at <paramref name="tier"/> (0 = off) with a start offset in [0,1) (0.5 = none).
    /// The editor report calls this directly to simulate every tier on one motif.
    /// </summary>
    public void Begin(int tier, float offset01)
    {
        Tier = Mathf.Clamp(tier, 0, TrapDifficultyTable.TierCount);
        NotesPlaced = 0;
        CostPlaced = 0f;
        Fallbacks = 0;
        if (Tier <= 0) { TargetPerNote = 0f; MaxSingleCost = 0f; _offset = 0f; return; }

        var band = TrapDifficultyTable.Instance.Get(Tier);
        TargetPerNote = Mathf.Max(0f, band.targetCostPerNote);
        MaxSingleCost = Mathf.Max(TargetPerNote, band.maxSingleCost);
        _offset = (Mathf.Clamp01(offset01) - 0.5f) * TargetPerNote;
    }

    /// <summary>Resets when the live motif differs from the one this run belongs to.</summary>
    public void EnsureFor(MotifProfile motif)
    {
        if (motif != Motif || (motif != null && Mathf.Clamp(motif.trapDifficultyTier, 0, TrapDifficultyTable.TierCount) != Tier))
            Reset(motif, "motif changed");
    }

    /// <summary>Extraction cost the next note should aim for.</summary>
    public float WantedCost() =>
        Mathf.Clamp(TargetPerNote * (NotesPlaced + 1) + _offset - CostPlaced, 0f, MaxSingleCost);

    /// <summary>Books a placed note at its decision-time extraction cost (0 when free).</summary>
    public void Record(float cost, bool fallback)
    {
        NotesPlaced++;
        CostPlaced += Mathf.Max(0f, cost);
        if (fallback) Fallbacks++;
    }
}
