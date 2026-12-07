# Complexity Audit — 2026-12-07

This pass looks at **complexity**: duplicated logic, systems that overlap, god classes, and legacy paths that are still around. It does not cover performance or bugs. It covers `Assets/Scripts` and `Assets/Editor` (third-party MPTK excluded): 392 files and about 87k lines, up from about 330 files and 65k lines at the [Code Health Audit](CODE_HEALTH_AUDIT.md) on 11-17.

**Status key:**
- **FIXED**: changed in this pass, on branch `complexity-audit`. `Assembly-CSharp` compiles with msbuild. Nothing is playtested yet.
- **OPEN**: flagged only.

**Scope chosen (12-07):** all of tier 1, plus legacy territory removal (T2-10). Everything else in tiers 2 and 3 is OPEN.

Line numbers drift, so methods are named and can be found with grep. Sizes are rough lines changed or removed.

---

## 0. Baseline metrics

| Metric | Value |
|---|---|
| Lines by folder | Dust 18.7k (76 files) · Music 12.5k · Visualizers 9.9k · Phase 9.7k · Gameplay 9.5k · UI 9.0k · Managers 7.1k |
| `GameFlowManager.Instance` | 300 hits in 98 files. 79 are the `if (_gfm == null) _gfm = GameFlowManager.Instance;` lazy pattern. Most-read members: `activeDrumTrack` ~74 · `dustGenerator` ~66 · `phaseTransitionManager` ~37 · `controller` ~30 · `GetVehicles` ~17 |
| `Find*Object*` calls | 52 in 26 files |
| Partial-class fan-out | CosmicDustGenerator 19 · CosmicDust 17 · MotifRingGlyphApplicator 15 · PhaseStar 12 · InstrumentTrackController 11 · Vehicle 10 · InstrumentTrack 10 |
| Hand-rolled grid searches | about 10, despite `DustReachability` |
| `if (GameFlowManager.VerboseLogging) Debug.Log` | 282 copies |
| DSP anchor fallback `leaderStartDspTime > 0 ? … : startDspTime` | 13 copies in 9 files, which disagree on loop length |

**Main themes**
1. **GameFlowManager acts as a service locator.** Most of the ~300 hits only fetch a scene object.
2. **Transport math is re-derived per caller.** That is where the past timing bugs came from.
3. **Grid algorithms are copied, not shared.** This covers BFS, disks, 4/8-neighbour tables and hex directions.
4. **Constructors are built from delegates.** One has 35 delegates and another 13, although `IExpansionHost` already shows the cleaner way.
5. **Legacy paths outlived their switch.** These are the territory strategy, the old trap probe, and the maze builder delegates.

---

## Tier 1: mechanical, low risk

### T1-A. Vestigial code

| # | Where | What | Status |
|---|---|---|---|
| A1 | `SceneFlowCoordinator.StartNextPhaseMazeAndStar(doHardReset)` | All 4 callers pass `false`, so the hard-reset branch never runs. | OPEN |
| A2 | `GameFlowManager.demoMode` | Read only in a log line. | OPEN |
| A3 | `GameFlowManager.QuantizeToColor32` | No references. | OPEN |
| A4 | `GameFlowManager._activeTracks` / `ClearActiveTracks` | Cleared, but never filled or read. | OPEN |
| A5 | `GameFlowManager` PathExitConfig pass-throughs (~10 members, 13 callers) | Kept only "so callers don't change". Callers should read `PathExitConfig` directly. | OPEN |
| A6 | `GameFlowManager.TransitionToScene` | A one-line wrapper sitting under an orphaned doc comment. | OPEN |
| A7 | `GameFlowManager.OnRecordReady`, `RingAudioExporter.OnFinished` | Raised, but no code subscribes. | OPEN |
| A8 | `CosmicDustGenerator.TrapProbe.TryMeasureTrapLocal` | The pre-12-06 probe. It only runs when there's no grid. | OPEN |
| A9 | `CosmicDustGenerator.IsDustSpawnBlocked` | The same check as `IsKeepClearCell`. | OPEN |
| A10 | `CosmicDustGenerator.BulkSpawn.GetHexDirections` | The same table as `HexGrid.Directions`, plus a List allocation per call. | OPEN |
| A11 | `MusicalRoleProfile` field marked "UNUSED since 2026-11-23" | Dead serialized field. | OPEN |
| A12 | `drumTrack != null ? drumTrack.totalSteps : BinSize()` (CollectionResolution ×2, TrackExpansionController ×2) | `BinSize()` already returns that. `LoopCollapseController`'s comment on this is stale. | OPEN |
| A13 | `Effects/GlowPulseText.cs` | Does nothing (its material is never assigned), but it is placed in Main and TrackSelection. | OPEN (needs scene edit) |
| A14 | `ModeSelectPanel`, `SettingsPanelController` | Shims kept so scene references still resolve. | OPEN (needs scene edit) |

### T1-B. Maze builders

| # | Where | What | Proposal | Status |
|---|---|---|---|---|
| B1 | `CosmicDustMazePatterns` builders, `MazeTopologyService` | Every call passes `gridToWorld: _ => Vector3.zero` and `includeWorld: _ => true`. Builders return `List<(Vector2Int, Vector3)>`, but the caller reads only `.cell`. The null-guard on those delegates is repeated 16 times. The calls are 10–17 positional arguments copied out of the params objects. | Drop both delegates and return cells only. Next step (OPEN): pass the params object plus a `MazeBuildContext`, and look patterns up through an `IMazePattern` table. | OPEN |

### T1-C. Shared helpers

| # | Helper | Replaces | Status |
|---|---|---|---|
| C1 | `MathUtil.PosMod` | 17 inline `((x % n) + n) % n`, plus the private `CosmicDustMazePatterns.PosMod` and `InstrumentTrack.WrapIndex` | OPEN |
| C2 | `ColorExt.WithAlpha` / `LerpRgbKeepAlpha` | 12+ `new Color(c.r,c.g,c.b,a)`; the local `WithAlpha` in ring Animation; `RingCompleteFlare.LerpRgbKeepAlpha` | OPEN |
| C3 | `Tween.Alpha(CanvasGroup, …)` | 6 identical unscaled CanvasGroup fade loops: ModalMenu, TutorialPromptView, IntroTitleFader, and SceneFlowCoordinator `FadeScreen` / `FadeFeedbackPanel` / `FadeIntroScreen` | OPEN |
| C4 | `LineRendererFactory.Create` | The 8–10 line LineRenderer setup in RingBuilder, NoteBloom ×2, ring Animation and NoteTether | OPEN |
| C5 | `DustGridMath.ForEachInDisk` | `CosmicDustCorridorReservationController.DilateInto` (an exact copy of `FillDisk`) plus near copies in DiscardBlast, VoidGrowth, TintDiffusion ×2, WispExitPathfinder | OPEN |
| C6 | `SaveIO.WriteAtomic` + `SaveIO.TelemetryDir` | The .tmp-then-replace write in GameSettings and RingSessionStore; the `GreaterMazeTelemetry` path in 4 files | OPEN |

### T1-D. Small consolidations

| # | Where | What | Proposal | Status |
|---|---|---|---|---|
| D1 | `CosmicDust.TintPulse.cs` | 4 copies of the rise/hold/fall coroutine (Charge, ColorFlash, Rainbow, Tint), each repeating its cancel/token/start lines | One `PulseRoutine(…, Func<float,Color> peakAt)` | OPEN |
| D2 | `CosmicDustGenerator.Clearing.ClearCell` | 11 positional parameters. `ClearCellByInteraction` builds a `DustClearRequest` and then unpacks it again. The regrow block is copied 3 times. | `ClearCell(cell, in DustClearRequest)` plus a local `ScheduleRegrow` | OPEN |
| D3 | `TrapPad.CanPadCell` / `PadBlockReason` | Duplicates `PadBlockReason` line for line, including a double claims check | `CanPadCell => PadBlockReason(gp) == null` | OPEN |
| D4 | `InstrumentTrackController.DustPluckScheduling` vs `CollectPickupScheduling` | Near-identical throttle routines | One routine with a `minGap` parameter | OPEN |
| D5 | Burst signature (`InstrumentTrack.SpawnCollectableBurst`, `CompositionSpawner.SpawnBurst`, `IExpansionHost.SpawnBurstNow`) | 12 positional arguments in 4 APIs; `TrackExpansionController.PendingBurstData` already holds them | Promote it to a top-level `BurstRequest` | OPEN |
| D6 | Lazy `_gfm` lookups (79), `MotifRingGlyphApplicator` drum lookup (12), `HarmonyDirector` (15 Instance hops while ignoring its `Initialize(…, t)` argument), `BinRingController` (5 applicator re-fetches) | Boilerplate | Per-class `Gfm` / `Drum` properties; store `t` | OPEN |

---

## Tier 2: structural, medium risk

| # | Item | Proposal | Size | Status |
|---|---|---|---|---|
| T2-1 | GameFlowManager as a service locator | Static null-safe `Run` facade (`Run.Drums`, `Run.Dust`, `Run.Phases`, `Run.Tracks`, `Run.Vehicles`, `Run.Session`). Move `TryFillTracksBundleIfMissing` / `HaveAllCoreRefs` into `Run.ResolveAll()`. GameFlowManager then only handles flow, and its public scene-reference fields become private. | ~300 sites, staged | OPEN |
| T2-2 | Logging gate | `Log.Verbose(tag, msg)` with `[Conditional]`, and the flag lives outside GameFlowManager | 282 sites | OPEN |
| T2-3 | Transport math (13 anchor copies, ~10 step derivations: ITC.Transport, DrumTrack.Transport, InstrumentTrack.Lifecycle/BinState, GravityVoid, NoteVisualizer.Playhead, CarryoverLoopPlayer, RingPreviewPlayer, BridgeCoordinator, DiscoveryTrackNode.Drifting) | A `TransportClock` on DrumTrack (`AnchorDsp`, `StepSec`, `LeaderLoopSec`, `StepAt(dsp)`, `DspOfStep(n)`, `SecondsToNextBoundary`). Migrate one caller at a time behind an old-vs-new `[CLOCK]` compare log. | ~250 | OPEN |
| T2-4 | Loop-boundary waits hand-rolled 3 times (ChordProgression, GameplayRings, SpinOff) | `DrumTrack.WaitForNextLoopBoundary(abort)` with a built-in `finally`. The ChordProgression copy leaks its handler when the coroutine is stopped. | ~40 | OPEN |
| T2-5 | Delegate-built helpers: CompositionSpawner (35 delegates), LoopCollapseController (13), CosmicDustGenerator sub-controllers (6–11 each) | `ISpawnHost` / `ICollapseHost`, modelled on `IExpansionHost`; `IDustGridHost` | ~200 | OPEN |
| T2-6 | About 10 hand-rolled grid searches (WispExitPathfinder ×2, StarSpawnReachabilityWeighter, PhaseStarGridPathfinder, StarPool.Spawning ×2, Interstitial flood + 0-1 BFS, RecordDock, RoleTerritory, TrapProbe), 5 copies of the 4-direction table, and 7 8-neighbour loops in RecordDock | A `GridSearch` helper (`Dirs4`, `Dirs8`, `Bfs`, `TracePath`). StarPool and Interstitial use `DustReachability`. | ~250 | OPEN |
| T2-7 | SceneFlowCoordinator (1307 lines, 6 jobs) | Static `BoundaryEdge` geometry next to `BoundaryWrap`. Entry staging moves to `PathChoiceCoordinator`. An `IntroBannerPresenter` takes the intro/caption/banner UI. One `EnterMotif` replaces the twin StartNext/StartChosen paths. | ~800 moved | OPEN |
| T2-8 | Hold-to-confirm (5 copies) and narration (Narrated vs Sandbox) | `HoldGesture` + `HoldPromptPresenter`; a shared `NarrationRunner` | ~270 | OPEN |
| T2-9 | 12 singleton boilerplates | `PersistentSingleton<T>` / `RuntimeHost.Get<T>()` | ~60 | OPEN |
| T2-10 | Legacy territory strategy | See below | ~450 | — |
| T2-11 | Folder layout | Helpers/ holds only ControlTutorialHighlight (move it to Tutorial/) and 3 anchors (move them to Scene/). `GameFlowManager.BridgeVisuals` goes to Managers/. LocalPlayer goes to Gameplay/ or Input/. Use `git mv` so the `.meta` files move too. | — | OPEN |
| T2-12 | Run-start intent spread over `StartIntent`, `PhaseLibraryStartConfig`, `RunControlSandbox` and `SandboxActive` | One `RunStartRequest` that is consumed once | ~60 | OPEN |
| T2-13 | "May dust grow here?" asked 5 ways (BulkSpawn, MazeGeneration ×2, RoleSupply, Seeds) | One `IsReservedOpen(cell)` | ~40 | OPEN |
| T2-14 | Maze generation entry points (`GenerateMazeForPhaseWithPaths`, `GenerateInterstitialMaze`) | A shared "prepare holes + context" step | ~60 | OPEN |
| T2-15 | About 66 config forwarders (`float x => Cfg.x`) in PhaseStarDustAffect, Motion2D, Visuals2D and others, plus `Validate()` methods that repeat their `[Min]`/`[Range]` attributes | Read `Cfg.x` directly, or group the fields into sub-structs | ~80 | OPEN |

### T2-10. Legacy territory removal

Before this pass, 23 motifs used `territoryStrategy: 2` (BudgetedConnected). Tutorial Motif used `0` (Default), which fell through to `CosmicDustGeneratorConfig.defaultTerritoryStrategy = LegacyVoronoi`. The Legacy path is everything below. The plan is to switch Tutorial and delete all of it:
- `TerritoryPlanner.BuildLegacyTerritoryRoutine`, `ClaimExactCountTerritoryAndFillGeneric`, `ClaimNearestCells`, `PickFarthestSeeds`, `AssignHiddenImprintsByNearestSeedRoutine`, `PostProcessGeoImprints`, and `RunEnumeratorSync`
- the shadow comparison in `CosmicDustGenerator.TerritoryConnected`
- the LegacyVoronoi-only fields in `MazeGeoFeature`

**Status:** OPEN

---

## Tier 3: god-class splits, higher risk, gated on playtest

| # | Class | Split |
|---|---|---|
| T3-1 | `GameFlowManager.RecordRecovery` (783) | A `RecordRecoveryCoordinator` (plain C#, like `BridgeCoordinator`). Its 15 camera fields move into a `RecordCameraConfig` SO (needs serialized-field migration). `RecordExitRoutine` splits into two-shot / push-in / exit. |
| T3-2 | `CosmicDustGenerator.RecordDock` (1124) | `RecordVaultPlanner` (pure layout geometry, ~400 lines) + `RecordVaultFx` (retint, explode chain) |
| T3-3 | `InstrumentTrackCompositionSpawner` (1003) | Extract `SpawnCellResolver` (trap/guided ledger, mostly pure). The launch queue would be next. |
| T3-4 | `PhaseLibraryCarousel` (1163) | `OrbitLayout` (pure math), `CarouselAutoplay`; its input goes through `MenuNav` |
| T3-5 | `RingPreviewPlayer` (760) | `DrumDeckScheduler` |
| T3-6 | Cell reservation stores (DustClaimManager, ExclusionMap, the two reservation controllers, `_permanentClearCells` / `_heldRegrowCells`, the CravingNavigator and vine reservations) | One `CellReservations` facade over `DustClaimManager`. The reservation controllers share a diff-then-release base. |
| T3-7 | `PhaseStar` lifecycle | `PhaseStarState` has 2 values while 17 bools hold the real state. Fold them into the enum. `IPhaseStarStateController` has one implementation, so inline it. |
| T3-8 | NoteVisualizer marker sync | About 11 reconcile/prune/adopt passes. Replace them with one `SyncTrack` diff of desired steps against the registry. |
| T3-9 | `Vehicle` (701 + 9 partials) | A plain `VehicleLocomotion` class for movement, carve and turbulence |
| T3-10 | Note shapes | A `LoopNote` struct replaces the 5-tuple, which is written out inline in about 8 places. `StepCursor` replaces the 3 hand-rolled sequencers. Velocity remapping moves to `MusicalRoleProfile.MapVelocity`. |
| T3-11 | DrumTrack motif application | A `MotifApplyMode` enum plus a `MotifDelta` struct replace the boolean flags. DrumTrack's 17 grid forwarders become `DrumTrack.Grid`. |
| T3-12 | Legacy snapshot fallbacks (`RingPlaybackPlan.Build`, `RecordRings` `seenLegacy`) | Migrate old snapshots once on load in `RingSessionStore`, then delete both fallbacks |

**Long methods to split once the work above lands:**

| Area | Methods (lines) |
|---|---|
| Dust | `TerritoryPlanner.GrowConnectedTerritories` (214), `SelectRoleSeedsWithGeo` (212); `BulkSpawn.StaggeredGrowthFitDuration` (210) |
| Music | `NoteSetFactory.GenerateFromMotifConfig` (211); `CompositionSpawner.EnqueueCompositionSpawns` (202); `TrackExpansionController.OnDrumDownbeat_CommitExpand` (200) |
| Gameplay | `Collectable.SpawnArrivalRoutine` (180) |
| Managers | `PathChoiceCoordinator.RedirectLosersAndAdvance` (165) |
| Phase | `PhaseStarMotion2D.TickSwim` (149) |

---

## Playtest checklist (for the FIXED items)
- [ ] Tutorial maze generates with the BudgetedConnected territory and reads well (T2-10).
- [ ] Modal, tutorial prompt, intro title and screen fades look the same as before (C3).
- [ ] Dust tint pulses (charge, flash, rainbow, plain) look the same as before (D1).
- [ ] Carving, zapping and regrow behave the same (D2).
- [ ] Trap padding still pads (D3).
- [ ] Dust pluck and pickup sounds still land on the grid (D4).
- [ ] Every maze pattern still generates (B1).
