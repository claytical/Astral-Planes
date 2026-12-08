using UnityEngine;

// Record recovery lives in RecordRecoveryCoordinator (Records). This partial holds only its
// serialized tuning, which stays on GameFlowManager so the scene keeps it.
public partial class GameFlowManager
{
    [Tooltip("Record recovery: vault size, the record's size in it, and the record camera.")]
    [SerializeField] private RecordRecoveryTuning recordRecovery = new RecordRecoveryTuning();

    /// <summary>Record recovery (co-op / solo): vault, record intro, ring focus, collect close-up.</summary>
    public RecordRecoveryCoordinator Records { get; private set; }
}
