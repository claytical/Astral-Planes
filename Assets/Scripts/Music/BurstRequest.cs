using UnityEngine;

/// <summary>
/// Everything one collectable burst needs. Passed through InstrumentTrack.SpawnCollectableBurst,
/// InstrumentTrackCompositionSpawner.SpawnBurst and IExpansionHost.SpawnBurstNow, and staged by
/// TrackExpansionController until a loop expansion commits. Start from <see cref="For"/>, which
/// carries the defaults, and set what differs.
/// </summary>
public struct BurstRequest
{
    public NoteSet  noteSet;
    public int      maxToSpawn;            // -1 = all
    public int      burstId;               // <= 0 = allocate a new id
    public Vector3? originWorld;
    public Vector3? repelFromWorld;
    public float    burstImpulse;
    public float    spreadAngleDeg;
    public float    spawnJitterRadius;
    public InstrumentTrack.BurstPlacementMode placementMode;
    public int      trapSearchRadiusCells;
    public int      trapBufferCells;
    public int      targetBin;             // -1 = let the track choose
    public Vehicle  discoverer;            // ship that hit the DiscoveryNode: sizes the burst's note fuel (MotifFuelBudget); null = system burst

    public static BurstRequest For(NoteSet noteSet) => new BurstRequest
    {
        noteSet               = noteSet,
        maxToSpawn            = -1,
        burstId               = -1,
        burstImpulse          = 0f,
        spreadAngleDeg        = 180f,
        spawnJitterRadius     = 0.25f,
        placementMode         = InstrumentTrack.BurstPlacementMode.Free,
        trapSearchRadiusCells = 10,
        trapBufferCells       = 1,
        targetBin             = -1,
    };
}
