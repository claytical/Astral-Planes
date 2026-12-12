# Rings & records

## Purpose
The motif's music is shown as a **record**: concentric rings, one band per completed bin, each tinted by role with a contour line that dips at every note. During play the record sits sealed in a dust vault in the maze, lights up on the beat and gains a ring per filled bin. When the motif completes, the vault explodes, a ship collects the record, and it spins off as the bridge to the next motif. The same ring renderer draws saved records in the carousel, the TrackFinished display and album-art exports.

## Owning code
| File | Responsibility |
|---|---|
| `Visualizers/MotifRingGlyphApplicator.cs` | Ring collections, fit, teardown (`DestroyAllChildren`), registration |
| `MotifRingGlyphApplicator.GameplayRings.cs` | Per-bin rings during play, next-up placeholder palette + strain, pending note tethers, ring breaking, record fade-out |
| `MotifRingGlyphApplicator.RecordRings.cs` | Snapshot rendering, playing-bin highlight, selection backdrop, fireworks |
| `MotifRingGlyphApplicator.RingBuilder.cs` | Mesh + GameObject construction; sorting-order stack |
| `MotifRingGlyphApplicator.Animation.cs` | Draw-in, travel dot, contour tween, shake coroutines |
| `MotifRingGlyphApplicator.Wave.cs` | Carousel note-pulse mode and rotation |
| `MotifRingGlyphApplicator.SpinOff.cs` | Spin / tilt / roll-off exit (`SpinAndRollOffActiveRings`) |
| `MotifRingGlyphApplicator.Dock.cs`, `.Beat.cs` | Record docked in its vault; beat throb, lunges, ring glow |
| `MotifRingGlyphApplicator.Knock.cs`, `.Scatter.cs`, `.TimelineFountains.cs`; `Vehicle.CloseUpFade.cs` | Collect: shove; scatter wobble + collect; timeline fireworks (each note a fountain base, streams + shell bursts up the screen, step order on the 16th grid, above the dim); ships fade out on the hit |
| `MotifRingGlyphApplicator.RingCompleteFlare.cs` | Last note lands → burst + pulse + ripple through placeholders |
| `MotifRingGlyphApplicator.Still.cs` | Still render for album art |
| `Visualizers/MotifRingGlyphGenerator.cs`, `GlyphPolyline.cs` | Contour geometry |
| `Visualizers/RingGlyphConfig.cs` (abstract base: layout, fill/contour, placeholders, draw-in, backdrop discs) → `InGameRingGlyphConfig.cs` (gameplay record) / `PlaybackRingGlyphConfig.cs` (carousel, preview, TrackFinished, album art); `Editor/RingGlyphConfigEditor.cs` (contour warnings) | Ring look per context. `MotifRingGlyphApplicator.config` is the base type; gameplay partials read `GameCfg`, playback partials (RecordRings/Wave/Still/fixed-fit) read `PlayCfg` — wrong type logs `[RINGGLYPH]` once and uses defaults |
| `Visualizers/BinRingController.cs` | Drives gameplay ring spawn off `OnBinFilled` and the playhead; forwards record reveal; notifies `CosmicBlockField` |
| `Visualizers/CameraZoomDirector.cs` | Camera zoom / dim (`HoldTracked`, `HoldCentered`, `IsSettled`) |
| `Managers/RecordRecoveryCoordinator.cs` (`GameFlowManager.Records`) | Vault spec, intro, per-ring focus/retint, record ready, explode, collect, exit zoom, palette, reset |
| `Dust/RecordVaultPlanner.cs` | Pure vault shape templates, anchor scoring, placement search |
| `Dust/CosmicDustGenerator.RecordDock.cs` | Vault build, repair, hatch, retint, explode |
| `Utilities/MotifSnapshot.cs`, `RingSessionStore.cs` | Snapshot model and disk persistence (see [menus-settings-saves.md](menus-settings-saves.md)) |
| `UI/SolarSystemRecordDisplay.cs`, `UI/PhaseLibraryCarousel.cs`, `UI/RingPreviewPlayer.cs`, `UI/MotifOrbitLineRenderer.cs` | Record display and carousel |

## Ring model
- Three collections: `_gameplayRings` (one per completed bin, live), `_remainingRings` (gray placeholders for progress not yet made; built with `skipContour`), `_recordRings` (a full snapshot for displays).
- Each `RingEntry` owns its fill mesh; `DestroyAllChildren` is the single teardown.
- Sorting stack: background discs (1–2) → ring fill (3) → contour (4) → travel dot (5) → `NoteTether` (Foreground, 10). Two opaque backdrop discs keep the record from reading as a wireframe.
- **Contour:** each note is a `cos²` bell of half-width `tugHalfWidthRad` (scaled 0.7–1.3× by commit time) and depth `tugDepthFraction` × radius. The deepest note wins (no summing). The same depth positions travel-dot landings, tethers and fireworks. Contours are baked at build time, so editing a config in Play mode doesn't change rings already on screen.

## Lifecycle (gameplay)
1. **Vault.** Maze generation plans a sealed vault first (`TryGetRecordVaultSpec` → `RecordVaultPlanner`), builds it, docks the record, then grows the maze around it. Shape per maze (`MazePatternConfig.recordVault`, Auto: Tunnels → RoomCell, ClearBoxes → Box, Lanes → Capsule, CA/Strokes → Geode, Rings/FullFill → Ring). Shell thickness = `ceil(nodesPerStar / 4)`, 1–4. The shell is inert-block coloured Cosmic Block form; vault cells refuse clearing, ignore claims and are never `IsCellEmpty` for recovery. Never against the bottom edge. Fallbacks: carve into the finished maze, else the old fade intro.
2. **Intro.** `SceneFlowCoordinator` shows the record after the banner (`Records.IntroduceRecord`). Placeholder rings come from `SetRemainingProgressRings(nodesPerStar)`; the innermost one cycles through the active roles that could fill it now (minus the walled role).
3. **On the beat.** The docked record throbs and its rings glow each beat (`DrumTrack.TryGetBeatClock`; downbeat strongest) and lunges toward a nearby ship on the beat. Only the next-up placeholder strains outward.
4. **Each bin filled.** `OnBinFilled` → `SpawnBinRing` → `DeformBinRingCoroutine`: each note gets a `NoteTether` from its timeline marker to its ring anchor; the travel dot launches on the note's step. The shell retints toward the ring's role. The last note lands with the ring-complete flare.
5. **Ring breaking (Flow G).** A ship that hits the ring collider deliberately (boosting, or `relativeVelocity ≥ VehicleConfig.ringBreakMinImpactSpeed`) breaks the nearest pending tether: the note is undone (`RemovePersistentNoteAtStep` + `RemoveCommittedMarkerAtStep`), with a spring shake and burst. A soft hit plucks the tether; a hit with nothing pending plays a stiff denial shake. When the stack snaps to full height over a ship, the ship phases through (`Vehicle.BeginRingPhase`) instead of teleporting. A refilled bin replaces its ring in place.
6. **Record ready.** StarPool's gate passes → role walls release, dust stops growing, the final ring's notes land, the shell takes the final colour and explodes as a chain reaction (~1.8 s cap). The record is collectable.
7. **Collect.** The ship shoves the record (slide, spin, 3D rock off dust and edges). The collect close-up (any mode, not tutorial-gated) runs in this order:
   1. **Hit:** the ships fade out at once (`Vehicle.FadeForCloseUp`, 0.15–0.4 s; hull, soul, glow, trails, particles, tether), the timeline wave fades (`NoteVisualizer.FadeOutWavesOnCollect`), and the tutorial narration fades out. The camera eases in on ship + record; as the shove opens the gap, the frame's centre slides onto the record's predicted rest point (`KnockRestEstimate` = position + v / drag), and shots 2–3 aim there with position and zoom on one smooth time, so it reads as one move with no sideways catch-up pan.
   2. **Wobble:** push in to a medium frame as the rings burst out of plane and precess (`Scatter.cs`).
   3. **Fireworks:** the timeline's committed notes (`NoteVisualizer.TakeLoopMarkersForReplay`) fire in step order, the loop compressed into `collectTumbleBeats` and quantised to 16ths. The wave has already faded on the hit. Each note comes back as an opaque solid dot (`VisualNoteMarker.ShowFountainDot`, full-alpha fill) that rises from below the screen into its place at `fountainBaseScale` size (`fountainRiseSeconds`, staggered in step order over `fountainRiseStaggerSeconds`, easeOutBack `fountainRiseOvershoot`); every dot lands before the first fires. As each fires it squeezes down to nothing (`1 − t^fountainSqueezeEase`) while it streams sparks, then is destroyed; dots sort at Foreground 10, over their sparks (9). Stream sparks start half a streak ahead so they leave the dot itself (stretched sparks are centred on their position), streams sparks most of the way to the top of the screen and throws shells that burst near the top. The display fills the screen like a refresh. Dots and sparks sort above the dim (6) and spotlight (8). The sparks come from two code-built ParticleSystems on the timeline's camera-space canvas (Local sim, Hierarchy scale), so they keep their on-screen size through the zoom. Nothing flies to the rings; they keep their gameplay dents.
   4. **Settle:** once the display has cleared (`CelebrateTimelineNotes` returns the clear time → `RescheduleScatterCollectAt`), the rings collect innermost-first on the beat, the whole record pulses for `wholeHoldBeats`.
   5. **Exit:** the record rises toward the horizon and the camera cuts home when the interstitial maze has grown; the ships reappear on the cut (`RestoreFromCloseUp`, also on reset / disable).

   Then the record spins off (0.8 s spin, 1.2 s tilt, 1.5 s shrink) with the loop markers, and the bridge starts once the camera settles. The exit zoom releases at the next motif, end of path choice, `recordExitMaxHoldSeconds`, or game over.
8. **Bridge.** `BridgeCoordinator` builds the `MotifSnapshot`, saves it, and calls `SpinAndRollOffActiveRings`. `DetachPendingRingTethers` retracts any still-pending tethers without undoing notes.

**Camera zooms are tutorial-only** for the intro and per-ring spotlight (`RecordZoomsEnabled` = `NarratedTutorialController.IsRunning`); the collect close-up is exempt. Competitive modes have no vault: the record shows full-size, holds and fades.

## Displays
- **TrackFinished:** `SolarSystemRecordDisplay` adds an applicator per record and calls `AnimateApply(snapshot)` on this session's snapshots. After a mid-motif game over it plays `BridgeFlow.CaptureUnfinishedSnapshot()` carousel-style through `RingPreviewPlayer` (not saved to disk).
- **Carousel:** `PhaseLibraryCarousel` loads saved rings (`RingSessionStore.LoadAllRingsFromDisk`), draws the centred glyph with `AnimateApply(…, notePulse: true)`, others with `ApplyVinyl`, unplayed with `ApplyLockedPreview`. The selected glyph turns clockwise so each note reaches the cue point as it sounds (`OnNoteApproach`, `notePulseCueDeg`); the playing bin moves to the outer slots; `MotifOrbitLineRenderer` wobbles orbit lines from the needle with a ripple per note. Selected vs. unselected use different configs; `Settle` rebuilds a glyph when its selection flips.

## Config & tuning
| Knob | Where |
|---|---|
| Ring look per context | `Resources/Config/Rings & Records/Visual/` — Playback: `RingGlyph Canvas.asset` (carousel selected + RingPreviewPlayer + album art), `RingGlyph Canvas Not Selected.asset` (side slots), `Final Rings.asset` (TrackFinished); In-Game: `In Game Ring Glyph.asset` |
| Layout | `innerRadius`, `ringThickness`, `ringSpacing`, `interBinSpacing` (literal in free layout; ratio only in fixed-fit; proportions in gameplay) |
| Contour | `tugDepthFraction`, `tugHalfWidthRad` (0, π], `waveRestDepth`, `segments`; editor warns at depth ≥ 0.95, half-width ≥ 1.2, segments < 128 |
| Record hold / fade, next-up cycle, strain, dock drift, beat | `InGameRingGlyphConfig` (`recordHoldDuration`, `recordFadeOutDuration`, `nextUpColorCycleDuration`, `nextUpStrain*`, `dockDrift*`), ring collision feedback knobs |
| Vault size, record size, exit hold, camera | `GameFlowManager` → `RecordRecoveryTuning` (`recordDockRadiusCells` 2, `recordDockMinShipDistanceCells` 5, `recordSizeInChamber` 0.5, `recordExitMaxHoldSeconds` 8, Record Camera framing/fill/two-shot/spiral/settle) |
| Vault shape per maze | `MazePatternConfig.recordVault` |
| Record knock (slide, bounce, spin, 3D rock, rest that gates the exit) | `Resources/Config/Rings & Records/Gameplay/RecordKnockConfig.asset` (gameplay); impact flash threshold stays on `InGameRingGlyphConfig` |
| Vault look | `CosmicDustGenerator` (`recordVaultParticleSizeMul` 3, `recordVaultRoleTint01` 0.45, `recordVaultFlashLift01` 0.35); `CosmicDustLookConfig.inertBlockTint` |
| Collect close-up fireworks | `In Game Ring Glyph.asset` → "Close-Up Timeline Fountains": `fountainBaseScale`/`BaseAlpha`, `fountainStreamSeconds`/`StreamRate`/`ConeDeg`, `fountainGravity`, `fountainReachMin/Max`, `fountainSparkSize`, `fountainShellsPerNote`, `fountainBurstCount`/`Speed`/`Lifetime`/`Gravity`/`Drag`/`SparkSize`, `fountainHueJitter`. Wave length = `collectTumbleBeats` |
| Carousel tilt/spin/spacing | `PhaseLibraryCarousel` component (26 knobs) |

## Debug & tools
- `[RECORD]`, `[RECORD:BEAT]`, `[RECORD:HIT]` (collision path), `[RECORD:NEAR]` (TEMP, proximity path), `[VAULT]` (build, retint, explode, hatch, `SHIP INSIDE`), `[MAZE:DIAG]`.
- **Ring Session Manager** window (`Assets/Editor/RingSessionManagerWindow.cs`): album art, MIDI and audio export.

## Open items
- 12-09: early collects (before the ship reached the record) traced to the proximity watcher: centre distance − ship AABB half-extent + ½-cell grace overshot, most for side-on/diagonal approaches. It now measures shape-to-shape (`Physics2D.Distance`, ship hull ↔ record circle) with a `recordCollectGraceCells` grace (0.15, GameFlowManager → Record Recovery). Compiled, not playtested; `[RECORD:NEAR]` now logs `shapeGap`/`method`.
- 12-09 (later): it recurred — the real cause was a **stale ring-collider pose**. Physics2D `autoSyncTransforms` is off; the record is placed in its vault while its collider is disabled, and on re-enable the shape came back at its last synced pose (play-area centre, where the previous record was shown) and stayed there while the record sat still. Both the collision and proximity paths then "touched" an invisible record near the centre. `EnableRingColliderAndPhase` now resyncs (`ResyncRingColliderPose`, logs `[RECORD:DESYNC]` if a rebuild was needed), and both collect paths require `RingColliderInSync()`. `[RECORD:NEAR]`/`[RECORD:HIT]` log `colCenter`. Compiled, not playtested.
- Playtest matrix: every maze pattern, `nodesPerStar` 2/4/8/12/16, multiplayer, SuperNode motif, zero-capture restart, game over while ready and during the exit zoom.
- Note angle and polar math are duplicated in 6 places; track-colour matching 4 ways. `SolarSystemRecordDisplay.CountRingKeys` mirrors private applicator logic.
- `ShakeRoutine` resets `localPosition` to zero, correct only if the applicator's parent sits at the origin.
- 12-09 collect close-up rework (ship fade on hit, timeline fireworks) compiles but is not playtested. `In Game Ring Glyph.asset` still holds the removed `seed*`/`bloom*` keys until it is reserialized.
- `RecordExitRoutine` phase split and `RecordVaultFx` extraction are open.
- Unfinished-record rings get role None and default speed (open question).
- History: [RECORD_RECOVERY_STATUS.md](../audits/RECORD_RECOVERY_STATUS.md), [MAZE_VAULT_AUDIT.md](../audits/MAZE_VAULT_AUDIT.md), [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) T3-1/T3-2/T3-12.

---
Last verified against code: 2026-12-08 (6a6e1e2c).
