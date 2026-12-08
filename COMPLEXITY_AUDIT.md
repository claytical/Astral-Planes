# Complexity Audit — 2026-12-07

This pass looks at **complexity**: duplicated logic, systems that overlap, god classes, and legacy paths that are still around. It does not cover performance or bugs. It covers `Assets/Scripts` and `Assets/Editor` (third-party MPTK excluded): 392 files and about 87k lines, up from about 330 files and 65k lines at the [Code Health Audit](CODE_HEALTH_AUDIT.md) on 11-17.

**Status key:**
- **FIXED**: changed in this pass, on branch `complexity-audit`. `Assembly-CSharp` compiles with msbuild. Nothing is playtested yet.
- **OPEN**: flagged only.

**Scope chosen (12-07):** all of tier 1, plus legacy territory removal (T2-10). Everything else in tiers 2 and 3 is OPEN.

**Second pass (12-07, low-risk tier 2 batch):** T2-4, T2-5 and T2-11 are FIXED, T2-6 is PARTIAL, and T2-2 and T2-9 were SKIPPED (reasons in their rows).

**Result (12-07):** 7 commits on `complexity-audit`. 115 files changed, about 1,690 lines removed and 710 added. Both `Assembly-CSharp` and `Assembly-CSharp-Editor` compile with msbuild. Nothing is playtested yet.

**Corrections made while implementing:** three items in the scan were wrong. Each one is noted in its row: A7 (one of the two events has a subscriber), A11 (the field was still read; now pinned) and C5 (most of the "near copies" are not disks).

**New files without `.meta` files yet:**
- `Utilities/MathUtil.cs`, `ColorExt.cs`, `Tween.cs`, `LineRendererFactory.cs`, `SaveIO.cs`
- `Music/BurstRequest.cs`
- `Music/InstrumentTrack.SpawnHost.cs`, `Dust/CosmicDustGenerator.ReservationHost.cs` (second pass)
- `Music/TransportClock.cs`, `Managers/GameRefs.cs`, `Managers/BoundaryEdge.cs`, `Managers/PathEntrySequence.cs`, `Managers/IntroBannerPresenter.cs` (third pass)
- `Dust/RecordVaultPlanner.cs`, `Music/SpawnCellResolver.cs`, `UI/PreviewDrumDeck.cs`, `Managers/RecordRecoveryCoordinator.cs` (Tier 3)

Unity creates the `.meta` files the first time the project opens. Commit them then. They were added by hand to the gitignored `Assembly-CSharp.csproj` so msbuild could compile.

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
| A1 | `SceneFlowCoordinator.StartNextPhaseMazeAndStar(doHardReset)` | All 4 callers passed `false`, so the hard-reset branch never ran. | FIXED: parameter and branch removed |
| A2 | `GameFlowManager.demoMode` | Read only in a log line. | FIXED. Main.unity keeps a stale `demoMode:` key, which Unity ignores. |
| A3 | `GameFlowManager.QuantizeToColor32` | No references. | FIXED |
| A4 | `GameFlowManager._activeTracks` / `ClearActiveTracks` | Cleared, but never filled or read. | FIXED |
| A5 | `GameFlowManager` PathExitConfig pass-throughs | Kept only "so callers don't change". | FIXED: 10 members removed; 17 call sites now read `PathExitConfig.x` |
| A6 | `GameFlowManager.TransitionToScene` | A one-line wrapper under an orphaned doc comment. | FIXED |
| A7 | `GameFlowManager.OnRecordReady` | Raised, but nothing subscribes. | FIXED. **Correction:** `RingAudioExporter.OnFinished` *is* subscribed (`RingSessionManagerWindow`), so it was kept. |
| A8 | `CosmicDustGenerator.TrapProbe.TryMeasureTrapLocal` | The pre-12-06 fallback probe. It only ran with no grid, which also means no dust. | FIXED: returns false instead (about 65 lines) |
| A9 | `CosmicDustGenerator.IsDustSpawnBlocked` | The same check as `IsKeepClearCell`. VoidGrowth ran the same claim check 3 times in a row. | FIXED |
| A10 | Hex direction tables | `BulkSpawn.GetHexDirections` (allocated a List per call) and copies in `MotifEnergyReport` and `MotifTrapDifficultyReport` duplicated `HexGrid.Directions`. | FIXED: `HexGrid` is the one table, and maze builders call it directly |
| A11 | `MusicalRoleProfile.maxEnergyUnits`, tooltip "UNUSED since 2026-11-23" | **Correction: it was not unused.** `CosmicDustGenerator.PaintDustExhaust` (the DiscoveryTrackNode exhaust trail) read it, so painted cells could hold 1–10 units. Both of its callers are currently commented out. | FIXED: exhaust is pinned to 1 unit at full charge (the `energyFraction` parameter was dropped), and the tooltip now says truthfully that nothing reads the field. |
| A12 | `drumTrack != null ? drumTrack.totalSteps : BinSize()` | `BinSize()` already returns that. | FIXED: 4 sites, plus the stale `LoopCollapseController` comment |
| A13 | `Effects/GlowPulseText.cs` | Does nothing (its material is never assigned), but it is placed in Main and TrackSelection. | OPEN (needs scene edit) |
| A14 | `ModeSelectPanel`, `SettingsPanelController` | Shims kept so scene references still resolve. | OPEN (needs scene edit) |

### T1-B. Maze builders

| # | Where | What | Proposal | Status |
|---|---|---|---|---|
| B1 | `CosmicDustMazePatterns` builders, `MazeTopologyService` | **FIXED** (delegates and hex table): every call passed `gridToWorld: _ => Vector3.zero` and `includeWorld: _ => true`. Builders return `List<(Vector2Int, Vector3)>`, but the caller reads only `.cell`. The null-guard on those delegates is repeated 16 times. The calls are 10–17 positional arguments copied out of the params objects. | Drop both delegates and return cells only. Next step (OPEN): pass the params object plus a `MazeBuildContext`, and look patterns up through an `IMazePattern` table. | FIXED (part one) |

### T1-C. Shared helpers

| # | Helper | Replaces | Status |
|---|---|---|---|
| C1 | `MathUtil.PosMod` (`Utilities/MathUtil.cs`; returns 0 when m ≤ 0) | 27 inline copies, plus `CosmicDustMazePatterns.PosMod` and `InstrumentTrack.WrapIndex` | FIXED |
| C2 | `ColorExt.WithAlpha` / `LerpRgbKeepAlpha` | 28 `new Color(c.r,c.g,c.b,a)`, the local `WithAlpha` in ring Animation, and `RingCompleteFlare.LerpRgbKeepAlpha` | FIXED |
| C3 | `Tween.Run` / `Tween.Alpha(CanvasGroup, …)` | 6 fade loops: ModalMenu, TutorialPromptView, IntroTitleFader, and SceneFlowCoordinator ×3. The intro fades keep scaled time. | FIXED. Other alpha lerps (`MazePathExit.SealFadeRoutine`, `BridgeSampleFader`) are OPEN. |
| C4 | `LineRendererFactory.Create` | RingBuilder contour, NoteBloom ×2, ring travel dot, tentacles, SuperNode ring, orbit line | FIXED. NoteTether adds its renderer to itself, so it doesn't use the factory. |
| C5 | `DustGridMath.FillDisk` | `CosmicDustCorridorReservationController.DilateInto` was an exact copy | FIXED. **Correction:** the other "near copies" (TintDiffusion, Wisp) are square scans with different bodies, and a callback helper would add closures in a per-tick path. Not worth it. |
| C6 | `SaveIO.WriteAtomic` + `SaveIO.TelemetryDir` | GameSettings and RingSessionStore atomic writes; the telemetry path in 5 places | FIXED |

### T1-D. Small consolidations

| # | Where | What | Proposal | Status |
|---|---|---|---|---|
| D1 | `CosmicDust.TintPulse.cs` | Charge and ColorFlash were the same rise/fall routine. `TintPulseRoutine` had no callers. | Both now go through one `TintFlashRoutine`, and the dead routine was removed (630 → 516 lines). Rainbow stays separate: it has a hue hold and drives the particles. | FIXED |
| D2 | `CosmicDustGenerator.Clearing.ClearCell` | 11 positional parameters; the request was unpacked again; the regrow block was copied 3 times | The core is `ClearCell(cell, in DustClearRequest)`. The named-argument overload stays as a one-line wrapper for the 6 direct callers, and `ScheduleRegrowIfRequested` is written once. | FIXED |
| D3 | `TrapPad.CanPadCell` / `PadBlockReason` | Line-for-line duplicates | `PadVetoAt` returns an enum. `CanPadCell` = no veto, and the reason string is built only for diagnostics (the claim description no longer allocates on the hot path). | FIXED |
| D4 | Dust pluck vs pickup throttle | Near-identical routines | The dust pluck goes through `QuantizedThrottledPickupRoutine(…, minGapSeconds)` | FIXED |
| D5 | Burst signature | 12 positional arguments in 4 APIs, plus `PendingBurstData` | A top-level `BurstRequest` (`BurstRequest.For(noteSet)` holds the defaults). Post-expand re-spawns use `WithFreePlacementDefaults`. | FIXED |
| D6 | Lazy `_gfm` lookups, MRGA drum lookups, HarmonyDirector chains | Boilerplate | 14 classes have a `Gfm` property (76 lines removed). MRGA has one `Drum` property (9 sites). HarmonyDirector has live `Controller` / `Ptm` / `Drum` properties; `t` isn't stored because `Initialize(null, null)` is also called. `BinRingController` is OPEN. | FIXED |

---

## Tier 2: structural, medium risk

| # | Item | Proposal | Size | Status |
|---|---|---|---|---|
| T2-1 | GameFlowManager as a service locator | **`GameRefs`** (Managers/GameRefs.cs). It is named GameRefs, not `Run`, because several classes have a `Run()` method, and inside them `Run.X` would resolve to that method. It provides Unity-null-aware `Drums`, `Dust`, `Phases`, `Tracks`, `NoteViz`, `Harmony`, `SpawnGrid`, `Session`, `RingGlyphs`, `Vehicles`, `Players` and `CurrentMotif`. It replaces 171 reach-throughs (`Instance?.x`, the `!= null` ternary and per-class `Gfm?.x`), and the 7 `Gfm` properties that became unused were removed. `GameFlowManager.Instance` dropped from 300 uses to 112, which are flow actions and state. **Left as is:** about 150 places that cache `var gfm = GameFlowManager.Instance` and mix refs with flow calls. GameFlowManager's public scene-reference fields stay public, because they're serialized and the coordinators assign them. | ~170 sites | FIXED |
| T2-2 | Logging gate | **Won't do as proposed.** The 282 `if (GameFlowManager.VerboseLogging) Debug.Log($"…")` sites check the flag *before* building the string (CODE_HEALTH_AUDIT §A). A `Log.Verbose(msg)` helper would build every string even with logging off, and `[Conditional]` would turn a runtime Inspector toggle into a compile-time define. | — | SKIPPED |
| T2-3 | Transport math (13 anchor copies, ~10 step derivations) | **`DrumTrack.Clock` → `TransportClock`** (Music/TransportClock.cs): anchor, leader loop, leader steps and steps per bar, taken from the values DrumTrack's own boundary tick uses. 17 call sites migrated, including DrumTrack's step tick, beat clock and next-step DSP. **Bugs fixed:** (1) `Vehicle.ComputeStepDuration` multiplied the full leader loop by the bin count again, so on an N-bin loop the 0.5 s manual-release arm floor shrank to 1/N and the cue timers read N× too long. (2) CollectableParticles divided the leader loop by the track's own step count. Dead code removed: `GetTimeToLoopEnd`, `TimeSinceStart`, `GetDspStepIndexInBar`, `EffectiveLoopStart`, `Vehicle.loopStartDSPTime`. `[CLOCK]` compare logs ran old and new math side by side through playtesting, then were removed after a clean run (12-07). **Correction (first playtest, 12-07):** the clock's bar first used the *pending* step count. During a deferred 16→32 step change that doubled the bar (`[CLOCK] ITC.TransportFrame.barSec 3.50→7.01`), which would have played tracks against the wrong bins until the deck swap. The bar is now the committed `totalSteps`, matching `BinSize()` and the clip still playing. Collectable rounding and the track's note window keep their old formulas exactly. A new one-time `[DRUM] Deferred timing still pending after N loop boundaries` warning fires if a pending change is never committed. | ~250 | FIXED (playtested clean) |
| T2-4 | Loop-boundary waits hand-rolled 3 times | `DrumTrack.WaitForNextLoopBoundary(abort)` with a built-in `finally` replaces ChordProgression ×2 (that copy leaked its handler when stopped) and the GameplayRings hide wait. SpinOff waits on a DSP timestamp, which is a different contract, so it stays. | ~40 | FIXED |
| T2-5 | Delegate-built helpers | `ISpawnHost` (InstrumentTrack.SpawnHost.cs) replaces CompositionSpawner's 35 delegates. `ICollapseHost` replaces LoopCollapseController's 13. `ITrackLoopHost` holds the members shared with `IExpansionHost`. `IDustReservationHost` / `IVehicleReservationHost` (CosmicDustGenerator.ReservationHost.cs) replace the reservation controllers' 6 and 9. The other generator collaborators (registry, resistance, density, collider suppression) each take a different small set, so they keep their delegates. | ~200 | FIXED |
| T2-6 | About 10 hand-rolled grid searches | `DustGridMath.Dirs4` replaces 8 identical direction tables. StarPool's reachability step uses `DustReachability` (clearance 0, with a new exact `IsReached`). **The rest stay:** Wisp stops when the target is discovered, the Star pathfinder probes non-passable targets and reuses cached buffers, and others use dequeue budgets or distance caps. A generic callback BFS would change those results or add closures on a tuned path. Interstitial's 0-1 BFS picks the *first-popped* goal, and DustReachability would break ties differently, which changes carved mazes. | ~60 | PARTIAL |
| T2-7 | SceneFlowCoordinator (1262 lines) | Now 728 lines. **`BoundaryEdge`** (static) holds the edge geometry and the vehicle wall-pass/road-pull helpers, shared by the exit, the entry, Wisp and the exit geometry. **`PathEntrySequence`** stages vehicles off-screen, opens the entry road and drives them in. It's its own class, not folded into PathChoiceCoordinator, which would have grown to about 950 lines. **`IntroBannerPresenter`** holds the intro screen, the motif-name banner and captions (callers use `SceneFlow.Banner.ShowCaption`). **`BeginMotifChange`** is the shared prologue of both motif starts, and the exhausted-phase branch no longer repeats the tail. | ~530 moved | FIXED |
| T2-8 | Hold-to-confirm (5 copies) and narration (Narrated vs Sandbox) | `HoldGesture` + `HoldPromptPresenter`; a shared `NarrationRunner` | ~270 | OPEN |
| T2-9 | 12 singleton boilerplates | **Won't do.** They aren't the same pattern. Some call Destroy(this) and others Destroy(gameObject); some are DontDestroyOnLoad and some aren't; Hangar hands planeSelection to the survivor; ControlTutorialDirector hooks sceneLoaded; and the runtime-created ones use a prefab, a Canvas or hideFlags. A base class would need hooks for each, to save about 4 lines per class. | — | SKIPPED |
| T2-10 | Legacy territory strategy | See below | ~560 | FIXED |
| T2-11 | Folder layout | Helpers/ is removed. ControlTutorialHighlight moved to Tutorial/, HideParentTextForChild to UI/, and the anchors to Managers/ (no new folder). `GameFlowManager.BridgeVisuals` moved to Managers/ and LocalPlayer to Input/. Moved with their `.meta` files, so GUIDs are unchanged. | — | FIXED |
| T2-12 | Run-start intent spread over `StartIntent`, `PhaseLibraryStartConfig`, `RunControlSandbox` and `SandboxActive` | One `RunStartRequest` that is consumed once | ~60 | OPEN |
| T2-13 | "May dust grow here?" asked 5 ways (BulkSpawn, MazeGeneration ×2, RoleSupply, Seeds) | One `IsReservedOpen(cell)` | ~40 | OPEN |
| T2-14 | Maze generation entry points (`GenerateMazeForPhaseWithPaths`, `GenerateInterstitialMaze`) | A shared "prepare holes + context" step | ~60 | OPEN |
| T2-15 | About 66 config forwarders (`float x => Cfg.x`) in PhaseStarDustAffect, Motion2D, Visuals2D and others, plus `Validate()` methods that repeat their `[Min]`/`[Range]` attributes | Read `Cfg.x` directly, or group the fields into sub-structs | ~80 | OPEN |

### T2-10. Legacy territory removal

Before this pass, 23 motifs used `territoryStrategy: 2` (BudgetedConnected). Tutorial Motif used `0` (Default), which fell through to `CosmicDustGeneratorConfig.defaultTerritoryStrategy = LegacyVoronoi`. The Legacy path is everything below. All of it was deleted:
- `TerritoryPlanner.BuildLegacyTerritoryRoutine`, `ClaimExactCountTerritoryAndFillGeneric`, `ClaimNearestCells`, `PickFarthestSeeds`, `AssignHiddenImprintsByNearestSeedRoutine`, `PostProcessGeoImprints`, and `RunEnumeratorSync`
- the shadow comparison in `CosmicDustGenerator.TerritoryConnected`
- the LegacyVoronoi-only `MazeRoleGeoConfig.radiusCells`
- the `TerritoryStrategy` enum, with `MotifProfile.territoryStrategy` and the config's `default`/`forceTerritoryStrategy` fields
- the SHADOW comparison run in the editor trap report (the ACTIVE and harvest-supply logs remain)

**Status:** FIXED. Every motif, the Tutorial included, now uses BudgetedConnected. Stale keys stay in 24 assets until each asset is next saved, and Unity ignores them. `ROLE_SHAPE_AUDIT.md` and `PUZZLE_DESIGN_GUIDE.md` are updated.

---

## Tier 3: god-class splits, higher risk, gated on playtest

**Pass 12-07:**
- The splits T3-1, T3-2, T3-3 and T3-5 are done.
- T3-4 and T3-9 were declined; the reasons are in their rows.
- T3-7 (PhaseStar state model) is done, scoped as described in its row.
- T3-8 (marker sync) is done: root cause fixed, then idle passes removed after a clean drift-log playtest.
- T3-6 (reservation stores) is done, scoped as described in its row.
- T3-10 (note shapes) is done, scoped as described in its row.
- T3-11 (motif application) is done, scoped as described in its row.
- T3-12 (legacy snapshots) is done; nothing needed migrating.
- **Every Tier 3 item is now resolved** (done, scoped, or declined with reasons).


| # | Class | Split |
|---|---|---|
| T3-1 | `GameFlowManager.RecordRecovery` (783) | **FIXED.** Now a `RecordRecoveryCoordinator`, owned as `GameFlowManager.Records` like `BridgeFlow`; callers use `Records.X`. Its 15 tuning fields are a serialized `RecordRecoveryTuning` group on GameFlowManager, not an SO: a new SO asset can't be created without Unity. Defaults equal the scene's current values (`recordSizeInChamber` 0.5), and the old top-level keys in Main.unity are ignored. The `RecordExitRoutine` phase split is OPEN. |
| T3-2 | `CosmicDustGenerator.RecordDock` (1124) | **FIXED** (1124 → 788). A static **`RecordVaultPlanner`** holds the shape templates, anchor scoring and the edge/interior/pattern-anchor placement search. Its request carries the grid size, visible bounds, an occupancy check and the reach run. Retint and explode (`RecordVaultFx`) is OPEN; it's small and shares the shell state. |
| T3-3 | `InstrumentTrackCompositionSpawner` (1003) | **FIXED** (→ 760). **`SpawnCellResolver`** holds the destination search and the burst's trap-enclosure state. The launch queue stays. |
| T3-4 | `PhaseLibraryCarousel` (1163) | **Not split.** The input poll is deliberately its own (horizontal axis, confirm and a same-frame modal guard, as its comment explains). Autoplay drives `TurnRing`, the preview's queued switch, the entries and the phase/motif state. The orbit math reads the component's serialized fields. Each extraction would need most of the class passed back in. |
| T3-5 | `RingPreviewPlayer` (760) | **FIXED** (→ 535). **`PreviewDrumDeck`** holds the two decks, the loop list, the high-intensity pick, decode-then-schedule and the drum side of the continuous switch. The public drum API stays as forwarders, and the deck is created lazily. |
| T3-6 | Cell reservation stores | **FIXED (scoped).** `CosmicDustExclusionMap`'s per-cell refcounts were never read; its only real job was diffing the vehicle and star footprints. The corridor controller had its own copy of that diff. **`ClaimedFootprint`** (owner, claim type, current cells; `Set` diffs into `DustClaimManager` and returns released/claimed) now serves all three, and ExclusionMap is deleted. `DustClaimManager` stays the one store answering "is this cell reserved?". **Kept separate on purpose:** the generator's permanent-clear set ("never regrow") and held-regrow set ("drained, held until its node dies"), plus the star navigator's and tentacles' reservations (target dedupe between stars and tentacles, unrelated to dust growth). Putting those into claims would make them count as keep-clear everywhere `IsBlocked` is checked. |
| T3-7 | `PhaseStar` lifecycle | **FIXED (scoped).** The flags are *not* one hidden enum. They split into two axes, lifecycle (`_state`) and charge (`ZapProgressState`, already an enum), plus overlays that legitimately stack: a Dormant star can be SiblingActive; burst-hidden and awaiting-clear combine; and `_pendingDormantActivation` deliberately survives a dormant re-entry. Folding them all would change behaviour. **Done:** (1) `_isArmed` + `_disarmReason` merged into one `PhaseStarArm` value. They were never both set, and now can't be, with all writes through `ArmNext` / `Disarm` / `SetUnarmed` / `ClearDisarmReason`. (2) The single-implementation `IPhaseStarStateController` and `IPhaseStarBurstCoordinator`, plus the snapshot struct that fed the controller, are inlined as `CanArm` / `ShouldDisarmForGlobalGates` / `TryEnter`/`ExitBurstHidden`. (3) The state model is documented at the top of PhaseStar.cs. **One edge change:** the gate check used `_stateController?.` and was skipped if a loop boundary fired between `Initialize` and `Start`; it now always runs. **Not done:** `_ejectionInFlight` is only true inside the synchronous `SpawnNodeCommon`, so it is effectively never observed; left in place. |
| T3-8 | NoteVisualizer marker sync | **FIXED (both phases).** The 11 passes were patches for one cause: `SafeDestroy`'s `Destroy()` is deferred to frame end, so a doomed marker stayed in its row, and later passes in the same call could re-pick it as a step's canonical marker. That left `noteMarkers` pointing at a destroyed object. Record departure already worked around this by unparenting. **Done:** `RetireFromTimeline` drops the registry entry and takes the marker out of its row before `Destroy`, and every marker destroy goes through it. The duplicate `PruneStaleMarkerDictEntries` is removed. **Not done:** a single `SyncTrack` diff. The passes encode rules a diff would have to restate exactly (ascending markers untouchable, current-burst placeholders kept, the density-injection guard, 'neutralize, don't destroy'). Instead, verbose-only `[MARKER:DRIFT]` logs now sit on the defensive paths (stray adopt, duplicate-for-step destroy) with a consistency check after each sync. **Phase 2 (12-07):** a VerboseLogging playtest logged no drift lines, so the stray-marker adopt path, the duplicate-for-step orphan rule and the check itself were removed. Stale-placeholder and unregistered-child cleanup remain. |
| T3-9 | `Vehicle` (701 + 9 partials) | **Not split.** Movement, fuel, carve bite, heading and turbulence all read and write the same core state (rb, profile, boost, input, movement lock, carve pressure). A `VehicleLocomotion` would take nearly the whole vehicle and risk handling feel with no test coverage. |
| T3-10 | Note shapes | **FIXED (scoped).** **`LoopNote`** (Music/LoopNote.cs) replaces the five-field tuple in InstrumentTrack, HarmonyChord, NoteSet and NoteSetFactory, which used two sets of element names. It keeps tuple behaviour (mutable fields, value equality, deconstruction, implicit conversion from the tuple), so only seven accesses changed. **`LoopPattern.RemapVelocity`** is the shared role velocity remap. **Not done:** `StepCursor`. The three sequencers handle wrap-around differently (the track resets its cursor, the preview plays tail then head, carryover uses absolute steps without catch-up). `MotifSnapshot.NoteEntry` (a save format) and `RingPlaybackPlan.NoteEvent` are different shapes and were left alone. |
| T3-11 | DrumTrack motif application | **FIXED (scoped).** **`MotifApplyMode`** {Immediate, NextBoundary, Restart} replaces the `(armAtNextBoundary, restartTransport)` pair from PhaseTransitionManager through `SetMotifBeatSequence` and `ApplyMotif` down to `ScheduleClipChange`. The arm flag was never read on a restart, so nothing is lost. **`MotifDelta`** (changed, steps/bpm changed, old steps/bpm), computed once, replaces four booleans threaded through `CommitMotifRefs` and `ResolveTimingCommit`, which now returns the possibly forced mode. **Not done:** `DrumTrack.Grid` in place of the 17 grid forwarders (about 60 call sites for no behavioural gain), and a `NoteCommit` struct for `AddNoteToLoop` / `CommitManualReleasedNote`. |
| T3-12 | Legacy snapshot fallbacks | **FIXED; no migration needed.** Every ring that loads is SaveVersion 1 (older saves are discarded), and the fields the fallbacks backfilled all predate versioning: `StepDurationSec`/`LeaderBins` (07-16), `TrackBins` (03-11) and `PhaseId` (08-16), against versioning on 11-22. There are no mock rings. **Done:** the `LeaderBins` inference was removed. The clip-length step fallback became a one-line authored-step guard (60/bpm/4). The capture never records a 0 step. The PhaseId backfill was removed; it guessed from `PhaseIndex`, and `RehomeOrphan` now places an empty-PhaseId ring by its motif. The unused `MotifSnapshot.Build` was deleted. **Kept:** `BuildRingKeys`' "legacy" branch is in fact the live path for unfinished records (no filled bin), so only its comment changed. `TrackBinData.CollectedSteps` is never written, so that filter clause is always false. **Open question:** unfinished-record rings get role None and default speed; using the bins' roles and stats would be a visual change. |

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
- [ ] Dust tint pulses (charge, flash, plain) look the same as before (D1). Rainbow changed 12-08: it should now pulse in unison.
- [ ] Carving, zapping and regrow behave the same (D2).
- [ ] Trap padding still pads (D3).
- [ ] Dust pluck and pickup sounds still land on the grid (D4).
- [ ] Every maze pattern still generates (B1). Run Tools/Astral Planes trap difficulty or energy report as a quick check.
- [ ] Bursts: DiscoveryTrackNode burst, expansion-staged burst, maxed-loop density burst and backfill all spawn as before (D5).
- [ ] Ring visuals: contour lines, note bloom petals, travel dots, SuperNode ring and Star tentacles all render and sort as before (C4).
- [ ] Settings and ring saves still write (C6).
- [ ] SuperNode completion and gameplay-ring hide still wait for the loop boundary (T2-4).
- [ ] Loop expand and collapse, and dust keep-clear around ships and travel corridors (T2-5).
- [ ] Stars still spawn in reachable, roomy pockets (T2-6).
- [ ] **Tier 3 splits:**
  - Record vaults still place correctly and in every shape: edge, interior and pattern anchor.
  - Trapped notes still seal, with padding.
  - The carousel's beat toggle, drum loop picker (D panel) and idle autoplay handoff behave as before.
  - Record recovery:
    - The vault builds.
    - Tutorial zooms play.
    - The record reaches its ring-complete state.
    - Collecting it gives the close-up and the exit.
    - The record still sits at 0.5 of its chamber.
- [ ] **PhaseStar (T3-7):**
  - A star charges, wakes, arms and ejects a node.
  - It hides during the burst, re-arms afterwards, and goes dim and paused while a sibling resolves, then resumes.
- [ ] **Reservations (T3-6):**
  - Dust stays clear around ships (more so when boosting) and around the Star.
  - Corridors to the Star and the path exits stay open.
  - Cells regrow once a ship or the Star leaves.
  - No stray empty disk where a Star died.
- [ ] **Saved rings (T3-12):**
  - The carousel still plays saved rings at the right tempo and loop length.
  - An unfinished (game-over) record still draws its rings.
- [ ] **Motif application (T3-11):**
  - The first motif's drums start.
  - A next motif with a different tempo or step count swaps on the boundary.
  - A same-tempo motif hands off seamlessly.
  - A phase restart hard-restarts the drums.
- [x] **Note markers (T3-8), with VerboseLogging on, clean 12-07; defensive passes removed:**
  - Play through bursts, collects, discards, a loop expand and collapse, and a chord retune.
  - Markers appear, light, grey out and ascend as before, and tethers still find their ends.
  - Report any `[MARKER:DRIFT]` lines. None means the defensive passes can be deleted.
- [x] **TransportClock (T2-3), clean 12-07; compare logs removed:**
  - Play one motif through an expand (2+ bins), a collapse, a seamless motif handoff and a tempo change, and check for `[CLOCK]` lines.
  - Expected: none at all, now that the bar uses the committed step count. Also watch for the `[DRUM] Deferred timing still pending` warning.
  - Notes, playhead, ring beats and collect timing should sound and look the same.
  - Manual release on expanded loops should be *easier*: its 0.5 s window no longer shrinks with the bin count.

### Playtest 12-08: Tutorial + all of Phase One
The user reports the run was largely clean and the carousel fine; Tutorial timing issues predate the branch and are tracked separately. Four oddities were triaged against the branch diff. **None traces to a refactor change:**
- **Record collected while the ship was far away.** Pre-existing: `WatchForShipAtRecord` and `TryCollectRecord` are line-for-line main's, and the 11-24 `[RECORD:HIT]` probe (`Vehicle.Damage.cs`) was added for this same bug. That probe only sees the collision path, so the proximity path now logs `[RECORD:NEAR]` (TEMP) with the gap, reach and positions. Next time it happens, paste both lines.
- **Star had tentacles, jumped, regrew them.** No equivalent change found: T3-7's arm writes map 1:1 to the old pairs, and the StarPool and motion edits are equivalent. Next time, capture the `[MOTION:HOP] owner=Star:…` and `[PhaseStar]` lines with VerboseLogging on.
- **Interstitial rainbow pulse choppy or split into groups.** Pre-existing, now fixed:
  - (1) `RecolorLayer` passed the capped count to `SetParticles`, which killed every live particle past the cap on each rainbow rewrite. It now hands back all of them.
  - (2) The rainbow's intermediate frames went through `DustParticleRewriteBudget`'s per-cell stride, so a maze-wide pulse changed colour in phase groups. The rainbow now does one unbudgeted rewrite per frame, capped at 16 live particles per cell. The redundant budgeted full rewrite is dropped, and the final colour still lands through `RestoreDisplayToBaseTint`.
  - Not yet playtested; watch frame time on a full interstitial maze.
- **Drums wobbled after the editor lost focus, then recovered.** Editor-only: `Update` stalls while the DSP clock runs. It recovers on the next boundary.
