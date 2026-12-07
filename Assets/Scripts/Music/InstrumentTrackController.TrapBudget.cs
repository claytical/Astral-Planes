/// <summary>
/// Tier-guided trap placement budget (MotifProfile.trapDifficultyTier; trap difficulty plan
/// Stage 4). One ledger per motif run, shared by every track so error diffusion carries across
/// tracks and bursts. Reset by SceneFlowCoordinator when the motif's maze is generated, which
/// covers fresh starts and same-motif restarts; EnsureFor catches a motif change without one.
/// Local co-op runs one simulation, so each note is booked once regardless of player count.
/// </summary>
public partial class InstrumentTrackController
{
    private readonly TrapBudgetLedger _trapLedger = new TrapBudgetLedger();

    /// <summary>The live motif's trap budget, reset first if the motif (or its tier) changed.</summary>
    public TrapBudgetLedger GetTrapLedger(MotifProfile motif)
    {
        _trapLedger.EnsureFor(motif);
        return _trapLedger;
    }

    /// <summary>Starts a fresh trap budget for <paramref name="motif"/> (called at maze generation).</summary>
    public void ResetTrapLedger(MotifProfile motif, string reason) => _trapLedger.Reset(motif, reason);
}
