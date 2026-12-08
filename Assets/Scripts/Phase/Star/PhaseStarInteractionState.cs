using System;

[Serializable]
public sealed class PhaseStarInteractionState
{
    [Serializable]
    public sealed class InteractionStatus
    {
        public bool BurstOffScreen;
        public bool AwaitingCollectableClear;
        public PhaseStarArm Arm;

        public override string ToString() =>
            $"arm={Arm} burstOff={BurstOffScreen} awaitClr={AwaitingCollectableClear}";
    }

    [Serializable]
    public sealed class ChargeVisualStatus
    {
        public bool HasReceivedEnergy;
        public float DisplayedCharge01;
        public bool DormantSeedVisualPrimed;

        public override string ToString() =>
            $"hasEnergy={HasReceivedEnergy} shown={DisplayedCharge01:0.00} seedPrimed={DormantSeedVisualPrimed}";
    }

    public InteractionStatus Interaction = new();
    public ChargeVisualStatus ChargeVisual = new();

    public string ToDebugString() => $"{Interaction} | {ChargeVisual}";
}

/// <summary>A PhaseStar's arm state: armed, unarmed, or disarmed for a reason (PhaseStar.cs state model).</summary>
public enum PhaseStarArm
{
    Unarmed = 0,
    Armed,
    NodeResolving,
    CollectablesInFlight,
    ExpansionPending,
    SiblingActive,
}

public enum PhaseStarDisarmReason
{
    None = 0,
    NodeResolving,
    CollectablesInFlight,
    ExpansionPending,
    SiblingActive
}
