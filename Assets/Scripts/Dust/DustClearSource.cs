/// <summary>
/// Identifies what removed a dust cell. Not used for regrow timing (one constant,
/// CosmicDustGeneratorConfig.regrowDelaySeconds); still gates flower bloom / ForceGray behaviour.
/// </summary>
public enum DustClearSource
{
    System = 0,          // internal maze ops / unspecified — always uses the base delay
    VehiclePlow,
    StarDrain,           // held by the DiscoveryTrackNode built from the drained energy; delay applies on release
    Zap,                 // non-held zap fallback
    CollectableArrival,
    CollectableEscape,   // a note no ship can reach breaking out through blocks / uncarveable dust
    Jail,
    SuperNode,
    CollectableDiscard,  // detonation blast of a discarded carried note
    TrackFilled,         // role-wide sweep held until that InstrumentTrack's notes ascend
    CollectableBombBlast, // detonation blast of a time bomb collectable
    StarBurrow,          // PhaseStar tunnelling through dust (StarNavigationParams Burrow mode)
    DiscoveryFailed,     // a role's failed discovery attempt: its territory regrows role-tinted, budless
}
