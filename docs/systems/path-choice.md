# Path choice & interstitial maze

## Purpose
Between motifs, after the record spins off, players drive through a small **interstitial maze** whose exits are roads to the next motif or phase. One wisp leads toward the recommended exit, playing that option's bridge sample. The first ship to reach an exit chooses; the others are pulled along, and every ship rides the road into the new maze.

## Owning code
| File | Responsibility |
|---|---|
| `Managers/PathChoiceCoordinator.cs` | `RunPathChoiceAndAdvance`, exit targets, `OnVehicleReachedExit`, `RedirectLosersAndAdvance`, locked-exit stubs |
| `Managers/PathEntrySequence.cs` | Stages ships off-screen, opens the entry road, drives them in |
| `Managers/BoundaryEdge.cs` | Edge geometry, vehicle wall-pass and road-pull helpers |
| `Managers/PathExitLockedStub.cs` | Dust gate on a withheld phase exit |
| `Dust/CosmicDustGenerator.Interstitial.cs` | Interstitial maze build, hull-width clearance carve, unbreakable walls |
| `Dust/MazePathExit.cs`, `PathExitPortal.cs` | Exit trigger and capture |
| `Dust/PathExitConfig.cs`, `PathExitGeometry.cs`, `PathExitGeometryFactory.cs`, `PathExitParticleBuilder.cs` | One designer asset; road geometry; striped "rainbow road" particles |
| `Dust/Wisp.cs`, `WispExitPathfinder.cs`, `WispConfig.cs` | Exit preview wisp |
| `Dust/BridgeSampleFader.cs` | Fades a bridge sample on its own DontDestroyOnLoad object so the fade survives teardown |
| `Phase/MotifMaze.cs` | `MazeArm` (Up = next phase, Down = previous, Left/Right = motif around the ring) and `MotifMazeGraph` exits |

## Lifecycle
1. **Build.** After the spin-off (Flow C), `RunPathChoiceAndAdvance` builds the interstitial maze. The just-finished loop keeps playing (markers are gone with the record). Interstitial walls are `Solid` (unbreakable) in the inert-block colour; a hull-width reachability carve guarantees every hole and exit fits the widest ship.
2. **Exits.** One road per option. **Scope:** a motif in this phase vs. a different phase. **Explored:** colour = new, black-and-white = already played. In-phase exits are the next two forward, wrapping only to unplayed motifs. Landing in a new phase picks its first playable motif (an empty `roleNoteConfigs` motif is skipped).
3. **Locked exits.** A phase-change exit withheld by `AllMotifsRecordedInPhase` gets a `PathExitLockedStub`: dust across the edge's centre band shimmers (`TryFlashSolidCell`) with intensity = recorded / total motifs in the phase.
4. **Wisp.** One wisp (not one per exit) spawns where the record shrank away (fallback: a route band). `PickWispExit` aims it at the next unexplored motif (Right first, then Left), or the next-phase (Up) exit once the phase is done. It walks a `WispExitPathfinder` route to that exit, playing the option's bridge sample. Grabbing it refills that ship's tank; touching it never makes the choice. An uncaught wisp rides along only if the players take its exit.
5. **Choose.** The first ship into a portal picks it (`OnVehicleReachedExit`); others are redirected (`RedirectLosersAndAdvance`). `SceneFlowCoordinator.StartChosenMotifOrPhase` then builds the new maze and `PathEntrySequence` drives ships in from off-screen along the road. Stubs are destroyed on choice and at the end of `RunPathChoiceAndAdvance`.

## Config & tuning
`Resources/Config/Path Exit/Gameplay/PathExitConfig.asset` (gameplay):
| Section | What |
|---|---|
| 1. Placement | Centre-third Top/Bottom exits, side inset, capture depth, trigger size |
| 5. Capture | `pullAcceleration`, `centerPull` |
| 6. Entry | `spitSpeed` |
| 7. Timing | Seal/close/dissolve waits, `vehiclePhaseInDelaySeconds` 1.2, `motifBridgeHoldSeconds` 2, off-screen margin, travel timeout |

`Resources/Config/Path Exit/Visual/PathExitLookConfig.asset` (presentation):
| Section | What |
|---|---|
| Legibility: road kinds | Colour, shape & motion, streamers, halo per kind (new/visited × phase/motif) |
| Visual: road texture, gravity vibration | Stripes, road-side vibration |
| Visual: capture | Swallow swell, emission surge, burst, vehicle shrink |
| Visual: road timing | Open, swallow, entry-road close |

Wisps: `Resources/Config/Dust & Maze/Gameplay/WispConfig.asset` (motion and spawn); the consume rainbow pulse is on `CosmicDustLookConfig`.

## Debug & tools
- `[PATH]`, `[MAZE:DIAG] interstitial-built … claimsByOwner=(…)`.

## Open items
- `PathChoiceCoordinator.RedirectLosersAndAdvance` (165 lines) is on the long-method list.
- Interstitial's 0-1 BFS picks the first-popped goal; switching to `DustReachability` would change carved mazes, so it stays separate.
- Wisp-at-record-vanish-point and forward exits: compiled, not playtested.
- History: [LEGIBILITY_AUDIT.md](../audits/LEGIBILITY_AUDIT.md) E2, [MAZE_VAULT_AUDIT.md](../audits/MAZE_VAULT_AUDIT.md).

---
Last verified against code: 2026-12-08 (6a6e1e2c).
