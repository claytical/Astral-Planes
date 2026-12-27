# Backbone: GameFlowManager, coordinators, run setup

## Purpose
The backbone owns the run: which scene is loaded, which players are in it, what state the session is in, and the order in which a motif starts, bridges and hands off to the next. `GameFlowManager` is a persistent (DontDestroyOnLoad) facade that holds the scene references. Sequencing lives in five plain C# coordinators it constructs in `Awake`.

## Owning code
| File | Responsibility |
|---|---|
| `Managers/GameFlowManager.cs` | Singleton facade. Public scene refs (`activeDrumTrack`, `dustGenerator`, `controller`, `noteViz`, `harmony`, `spawnGrid`, `phaseTransitionManager`), vehicle list, `AnyCollectablesInFlightGlobal()`, `QuitToSelection()`, `CleanupAllNoteTethers()`, `GenerateNotes()`, `VerboseLogging` flag |
| `Managers/GameFlowManager.LifeCycle.cs` | `Awake` builds the coordinators; `OnSceneLoaded` resets ship select on TrackSelection |
| `Managers/GameFlowManager.PlayerFlow.cs` | Player register/unregister, ready check, `BeginGameAfterTutorial`, tutorial abort (per player and whole session) |
| `Managers/GameFlowManager.BridgeOrchestration.cs` | `BeginMotifBridge(who)`: fires `OnMotifCompleted`, then starts the bridge coroutine (passes `endMatch` in CompetitiveMotif) |
| `Managers/GameFlowManager.BridgeVisuals.cs` | Bridge visual mode toggles |
| `Managers/GameFlowManager.MatchEnd.cs` | Competitive match end (see [multiplayer.md](multiplayer.md)) |
| `Managers/GameFlowManager.Rematch.cs` | Versus Retry / New Motif (see [multiplayer.md](multiplayer.md)) |
| `Managers/GameFlowManager.OutOfFuel.cs` | Out of Fuel prompt (see [vehicle-energy.md](vehicle-energy.md)) |
| `Managers/GameFlowManager.QuitFlow.cs` | Quit confirmation setup |
| `Managers/GameFlowManager.RecordRecovery.cs` | Holds only the serialized `RecordRecoveryTuning` and the `Records` property |
| `Managers/GameRefs.cs` | Static, Unity-null-aware lookups for the run's scene objects |
| `Managers/SessionStateCoordinator.cs` | Players, `GameState`, `GameMode`, bridge-pending / ghost-cycle flags, game-over gate |
| `Managers/BridgeCoordinator.cs` | Motif bridge sequence and the session's `MotifSnapshot` list |
| `Managers/SceneFlowCoordinator.cs` | Scene transitions, fades, session setup, motif starts |
| `Managers/IntroBannerPresenter.cs` | Intro screen, motif-name banner, captions (`SceneFlow.Banner`) |
| `Managers/PathEntrySequence.cs` | Stages vehicles off-screen, opens the entry road, drives them in |
| `Managers/BoundaryEdge.cs` | Static edge geometry and vehicle wall-pass / road-pull helpers (exit, entry, Wisp) |
| `Managers/PathChoiceCoordinator.cs` | Interstitial maze between motifs (see [path-choice.md](path-choice.md)) |
| `Managers/RecordRecoveryCoordinator.cs` | Record vault, intro, collect, exit (see [rings-records.md](rings-records.md)) |
| `Managers/StartIntent.cs` | Title-menu choice (`StartKind`: Start / Continue / Versus) → session `GameMode` |
| `Managers/GameMode.cs` | `GameMode` {Coop, CompetitiveElimination, CompetitiveMotif}, `MatchEndReason` |
| `Phase/PhaseTransitionManager.cs` | Chapter/motif cursor: `StartChapter`, `StartChapterById`, `AdvanceMotif`, `AdvancePhase`, `JumpToMotif`, `TryResolveResumeStart`; events `OnPhaseChanged`, `OnMotifChanged(old, new)` |
| `Phase/PhaseLibrary.cs` | The phase → motif catalogue (`Resources/Phase Library.asset`) |
| `Phase/PhaseLibraryStartConfig.cs` | Static hand-off of a carousel pick into GeneratedTrack setup |
| `Phase/MotifMaze.cs` | `MazeArm` directions and `MotifMazeGraph` exits between motifs/phases |
| `Utilities/SessionGenome.cs` | Per-session seed; `SessionGenome.For(scope)` gives a deterministic `System.Random` |

## Scenes
`Main` (title menu, options) → `TrackSelection` (join + ship select) → `GeneratedTrack` (the run) → `TrackFinished` (records display). The carousel runs in Main and TrackFinished; the old `PhaseLibrary` scene is disabled in the build list. `GameFlowManager` lives in `Main.unity` and persists.

## Lifecycle
**Construction (`GameFlowManager.Awake`):** `SessionState` → `BridgeFlow` → `Records` → `SceneFlow` (which builds `Banner` and the `PathEntrySequence`) → `PathChoice`. All session coroutines run on the `GameFlowManager` object.

**Run setup (`SceneFlowCoordinator.HandleTrackSceneSetupAsync`):**
1. Wait (up to 8 s) for all core scene refs, then `InstrumentTrackController.ConfigureTracksFromShips` from the joined players' ships.
2. Resolve the start motif: a carousel pick (`PhaseLibraryStartConfig`), else `TryResolveResumeStart` (tutorial done), else the first phase.
3. If `RunControlSandbox` is set, run the sandbox and grow the first motif in place (see [tutorial.md](tutorial.md)); otherwise play the intro screen.
4. `NoteVisualizer.Initialize`, `HarmonyDirector.Initialize`, `DrumTrack.ManualStart`, `CosmicDustGenerator.ManualStart`, ring controller setup, competitive first-record hold, `LocalPlayer.Launch` for each player.
5. `GrowFirstMotifInPlace` builds the maze and star, then `DrumTrack.BeginMotifTransport` so step 0 lands when play starts. State → `Playing`.

**Motif start (`StartNextMotifInPhase` / `StartChosenMotifOrPhase`):** both open with `BeginMotifChange` (shared prologue). `PhaseTransitionManager.AdvanceMotif` (or `AdvancePhase` when the phase is exhausted) → `StartNextPhaseMazeAndStar` (applies the motif's geo config, generates the maze, spawns the star) → `DrumTrack.BeginOrContinueMotifTransport` (same tempo carries straight across) → banner and record intro, not yielded.

**Bridge:** see Flow C in [ECOSYSTEM.md](../../ECOSYSTEM.md#flow-c--bridge--motif-transition).

**Abort:** `QuitToSelection()` and `AbortTutorialSession()` call `AbortSessionCoroutines()` first: `StopAllCoroutines()` plus `SceneFlow.ResetAfterAbortedFlows()` (clears `_setupInFlight`, half-finished fades and the banner). A second quit while one is in flight is ignored.

## Data flow
- **GameRefs** is the way to reach scene objects: `GameRefs.Drums`, `Dust`, `Phases`, `Tracks`, `NoteViz`, `Harmony`, `SpawnGrid`, `Session`, `RingGlyphs`, `Vehicles`, `Players`, `CurrentMotif`. Each returns null outside a run (menus, carousel, editor tools). Flow *actions* (`QuitToSelection`, `RegisterPlayer`, `BeginMotifBridge`…) stay on `GameFlowManager.Instance`.
- `SessionStateCoordinator.GameStateChanged` is the one state event (telemetry and Steam stats listen).
- `PhaseTransitionManager.OnMotifChanged(old, new)` fires on every real motif transition, including the run's first (old = null).
- `GameFlowManager.OnMotifCompleted` fires synchronously in `BeginMotifBridge`, before any teardown.
- `AnyCollectablesInFlightGlobal()` is the shared "notes still out" query used by `StarPool` and `PhaseStar` bridge gates. Armed bombs count.

## Config & tuning
| Knob | Where |
|---|---|
| Phase / motif order | `Resources/Phase Library.asset` (`PhaseLibrary`). Today: Simple Loops (Platform Zero, the tutorial phase) → Phase One (Ascending, Arrival, Space, Adventure Awaits, A New Discovery) → New World (Curiosities, Picking Up, Grand Entrance, The View, Reminisce) → Get to Work (Funhouse Stumble, Midnight Junction, Phantom Strut, Silhouette Ballroom, Building) |
| A level (BPM, key, drums, maze, chords, riffs, trap) | `MotifProfile` assets under `Resources/Profiles/Motifs/` |
| Record recovery timing and sizes | `GameFlowManager` → Record Recovery (`RecordRecoveryTuning`, serialized group in Main.unity) |
| Competitive points | `GameFlowManager` → Competitive Mode (`pointsPerNote`, `discoveryMultiplier`) |
| Phase-in delay, bridge fallback hold | `PathExitConfig` → 7. Timing |
| Verbose logging | `GameFlowManager.verboseLogging` (Inspector, runtime). Log sites check `GameFlowManager.VerboseLogging` before building the string |

## Debug & tools
- `[GFM]`, `[MOTIF]` setup logs; `[DRUM] Deferred timing still pending` if a tempo/step change never commits.
- `Tools/Astral Planes/` menu holds the editor tool suite (`Assets/Editor/AstralPlanesToolSuiteWindow.cs`; its `.UnusedAssets` partial lists assets nothing references). Smaller tools: `ContentSiblingValidator` (Validate Content Siblings), `ChordPropertyDrawer` (chord editing in the Inspector), `MotifCompositionReport` and `MotifStrategyReport` (generated tables), `StarPersonalityOverrideMenu`.

## Open items
- About 150 sites still cache `var gfm = GameFlowManager.Instance` and mix refs with flow calls (left on purpose).
- Run-start intent is spread over `StartIntent`, `PhaseLibraryStartConfig`, `RunControlSandbox` and `SandboxActive`; a single consumed-once `RunStartRequest` is proposed (complexity audit T2-12, open).
- `GameFlowManager` lives only in `Main.unity`. Any `MotifRingGlyphApplicator` calls `RegisterRingGlyphApplicator` in `Start()`, so a display running alongside gameplay would overwrite the gameplay reference.
- Leftovers: `Utilities/PhaseSessionData.cs` holds only comments; `CosmicPlasmaFeature` / `CosmicPlasmaSetup` belong to the paused plasma experiment ([COSMIC_PLASMA_STATUS.md](../audits/COSMIC_PLASMA_STATUS.md)).
- History: [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) (T2-1 GameRefs, T2-7 SceneFlow split, T3-1 Records).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
