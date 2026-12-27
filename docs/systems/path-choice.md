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
| `Dust/CosmicDustGenerator.InterstitialScore.cs`, `InterstitialScoreLayout.cs`, `InterstitialScoreAnimator.cs` | Score maze: walls drawn from the finished motif as a piano roll, hardened role colours, per-note reactions on the drum step |
| `Dust/MazePathExit.cs`, `PathExitPortal.cs` | Exit trigger and capture |
| `Dust/PathExitConfig.cs`, `PathExitGeometry.cs`, `PathExitGeometryFactory.cs`, `PathExitParticleBuilder.cs` | One designer asset; road geometry; striped "rainbow road" particles |
| `Dust/Wisp.cs`, `WispExitPathfinder.cs`, `WispConfig.cs` | Exit preview wisp |
| `Dust/BridgeSampleFader.cs` | Fades a bridge sample on its own DontDestroyOnLoad object so the fade survives teardown |
| `Phase/MotifMaze.cs` | `MazeArm` (Up = next phase, Down = previous, Left/Right = motif around the ring) and `MotifMazeGraph` exits |

## Lifecycle
1. **Build.** After the spin-off (Flow C), `RunPathChoiceAndAdvance` builds the interstitial maze. The just-finished loop keeps playing (markers are gone with the record). Interstitial walls are `Solid` (unbreakable); a hull-width reachability carve guarantees every hole and exit fits the widest ship.
   - **Score maze** (default): the finished motif's snapshot (`BridgeCoordinator.MotifSnapshots[^1]` → `RingPlaybackPlan`) is drawn as a piano roll: step → x, pitch → y (low notes low), one stroke per note in its role's shape (Bass thick bars, Harmony chords joined into blocks, Lead a continuous contour line, Groove stubs, Rhythm dots). Coverage is held in a band by thickening sparse scores and thinning dense ones. Walls are hardened role dust: role/voice colour darkened by `hardenedDarken01`, in block form; role stays `None`, so colour never hints at an exit. The outer wall takes the nearest stroke's role; a sealed losing exit takes the nearest wall's colour.
   - While the loop plays, `InterstitialScoreAnimator` re-fires each note on its step (`DrumTrack.OnStepChanged`) in its own stroke: Bass swell + ripple, Harmony chord bloom in voice colours, Lead spark running along the line, Groove bounce, Rhythm tick. Strength = velocity, length = note duration. Each role idles between notes (breathe, hue drift, twinkle, sway, off-beat tick). The wisp's rainbow pulse pauses it; `ClearMaze` and the end of the path choice stop it.
   - No snapshot or no notes → the old blind Tunnels maze in the inert-block colour.
2. **Exits.** One road per option. **Scope:** a motif in this phase vs. a different phase. **Explored:** colour = new, black-and-white = already played. In-phase exits are the next two forward, wrapping only to unplayed motifs. Landing in a new phase picks its first playable motif (an empty `roleNoteConfigs` motif is skipped).
3. **Locked exits.** A phase-change exit withheld by `AllMotifsRecordedInPhase` gets a `PathExitLockedStub`: dust across the edge's centre band shimmers (`TryFlashSolidCell`) with intensity = recorded / total motifs in the phase.
4. **Wisp.** One wisp (not one per exit) spawns where the record shrank away (fallback: a route band). `PickWispExit` aims it at the next unexplored motif (Right first, then Left), or the next-phase (Up) exit once the phase is done. It walks a `WispExitPathfinder` route to that exit, playing the option's bridge sample. Grabbing it refills **every living ship's** tank; touching it never makes the choice. An uncaught wisp rides along only if the players take its exit; it then wanders the new maze until the first loop boundary and shrinks away quietly (`Wisp.ExpireFade`). The explosion plays only on a catch.
5. **Choose.** The first ship into a portal picks it (`OnVehicleReachedExit`); others are redirected (`RedirectLosersAndAdvance`). `SceneFlowCoordinator.StartChosenMotifOrPhase` then builds the new maze and `PathEntrySequence` drives ships in from off-screen along the road. Stubs are destroyed on choice and at the end of `RunPathChoiceAndAdvance`.
6. **Tutorial signals.** `TutorialEvents.InterstitialMazeReady` (exits open, ships steerable), `NextMotifPortalApproached` (once, a ship within `approachDistanceCells` of an exit) and `NextMotifPortalEntered`. In the tutorial only, the next motif waits for `NarratedTutorialController.OutroActive` to clear, then the narration's fade to black lifts as the new maze grows and its last line fades with it.

## Config & tuning
`Resources/Config/Path Exit/Gameplay/PathExitConfig.asset` (gameplay):
| Section | What |
|---|---|
| 1. Placement | Centre-third Top/Bottom exits, side inset, capture depth, trigger size, `approachDistanceCells` 10 (tutorial cue only) |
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

Score maze: `Resources/Config/Dust & Maze/Gameplay/InterstitialScoreConfig.asset` (on/off, margin, rows per semitone, chord-join limit, coverage band, grow-in order, per-role stroke shape) and `Resources/Config/Dust & Maze/Visual/InterstitialScoreLookConfig.asset` (hardened darkening; per-role reaction and idle).

Wisps: `Resources/Config/Dust & Maze/Gameplay/WispConfig.asset` (motion, spawn, `expireFadeSeconds`); the consume rainbow pulse is on `CosmicDustLookConfig`.

## Debug & tools
- `[PATH]`, `[MAZE:DIAG] interstitial-built … claimsByOwner=(…)` (`interstitial-score-built` for a score maze).
- `[MAZE:SCORE]`: notes and cells per role, coverage before → after, dilate/thin/drop passes, cells lost to the passability carves.

## Open items
- `PathChoiceCoordinator.RedirectLosersAndAdvance` (165 lines) is on the long-method list.
- Interstitial's 0-1 BFS picks the first-popped goal; switching to `DustReachability` would change carved mazes, so it stays separate.
- Wisp-at-record-vanish-point and forward exits: compiled, not playtested.
- Score maze (2026-12-21): compiled, not playtested.
- History: [LEGIBILITY_AUDIT.md](../audits/LEGIBILITY_AUDIT.md) E2, [MAZE_VAULT_AUDIT.md](../audits/MAZE_VAULT_AUDIT.md).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
