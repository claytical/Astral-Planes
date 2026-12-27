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
| `MotifRingGlyphApplicator.Knock.cs`, `.Scatter.cs`, `.RecordLanes.cs`; `RecordLaneField.cs`; `Vehicle.CloseUpFade.cs` | Collect: shove; scatter wobble + collect; record lanes (each note's dot smears into a streak to the vanishing point on its step; the record rides them out); ships fade out on the hit |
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
| `UI/PhaseLibraryCarousel.cs` (+ `.SessionReplay.cs`), `UI/TrackFinishedSequence.cs`, `UI/RingPreviewPlayer.cs`, `UI/MotifOrbitLineRenderer.cs` | Record display and carousel |

## Ring model
- Three collections: `_gameplayRings` (one per completed bin, live), `_remainingRings` (gray placeholders for progress not yet made; built with `skipContour`), `_recordRings` (a full snapshot for displays).
- Each `RingEntry` owns its fill mesh; `DestroyAllChildren` is the single teardown.
- Sorting stack: background discs (1–2) → ring fill (3) → contour (4) → travel dot (5) → `NoteTether` (Foreground, 10). Two opaque backdrop discs keep the record from reading as a wireframe.
- **Contour:** each note is a `cos²` bell of half-width `tugHalfWidthRad` (scaled 0.7–1.3× by commit time) and depth `tugDepthFraction` × radius. The deepest note wins (no summing). The same depth positions travel-dot landings, tethers and fireworks. Contours are baked at build time, so editing a config in Play mode doesn't change rings already on screen.

## Lifecycle (gameplay)
1. **Vault.** Maze generation plans a sealed vault first (`TryGetRecordVaultSpec` → `RecordVaultPlanner`), builds it, docks the record, then grows the maze around it. Shape per maze (`MazePatternConfig.recordVault`, Auto: Tunnels → RoomCell, ClearBoxes → Box, Lanes → Capsule, CA/Strokes → Geode, Rings/FullFill → Ring). Shell thickness = `ceil(nodesPerStar / 4)`, 1–4. The shell is inert-block coloured Cosmic Block form; vault cells refuse clearing, ignore claims and are never `IsCellEmpty` for recovery. Never against the bottom edge. A spot that would leave a gap between shell and grid edge too thin for a ship is refused (`MinEdgeGap`; touching the edge is fine) unless nothing else fits (`edgeGapRule=relaxed` in the `[VAULT]` log). Fallbacks: carve into the finished maze, else the old fade intro.
2. **Intro.** `SceneFlowCoordinator` shows the record after the banner (`Records.IntroduceRecord`). Placeholder rings come from `SetRemainingProgressRings(nodesPerStar)`; the innermost one cycles through the active roles that could fill it now (minus the walled role).
3. **On the beat.** The docked record throbs and its rings glow each beat (`DrumTrack.TryGetBeatClock`; downbeat strongest) and lunges toward a nearby ship on the beat. Only the next-up placeholder strains outward.
4. **Each bin filled.** `OnBinFilled` → `SpawnBinRing` → `DeformBinRingCoroutine`: each note gets a `NoteTether` from its timeline marker to its ring anchor; the travel dot launches on the note's step. The shell retints toward the ring's role. The last note lands with the ring-complete flare.
5. **Ring breaking (Flow G).** A ship that hits the ring collider deliberately (boosting, or `relativeVelocity ≥ VehicleConfig.ringBreakMinImpactSpeed`) breaks the nearest pending tether: the note is undone (`RemovePersistentNoteAtStep` + `RemoveCommittedMarkerAtStep`), with a spring shake and burst. A soft hit plucks the tether; a hit with nothing pending plays a stiff denial shake. When the stack snaps to full height over a ship, the ship phases through (`Vehicle.BeginRingPhase`) instead of teleporting. A refilled bin replaces its ring in place.
6. **Record ready.** StarPool's gate passes → role walls release, dust stops growing, the final ring's notes land, the shell takes the final colour and explodes as a chain reaction (~1.8 s cap). The record is collectable.
7. **Collect.** The ship shoves the record (slide, spin, 3D rock off dust and edges). The collect close-up (any mode, not tutorial-gated) runs in this order:
   1. **Hit:** the ships fade out at once (`Vehicle.FadeForCloseUp`, 0.15–0.4 s; hull, soul, glow, trails, particles, tether), the timeline wave fades (`NoteVisualizer.FadeOutWavesOnCollect`), and the tutorial narration fades out. The camera eases in on ship + record; as the shove opens the gap, the frame's centre slides onto the record's predicted rest point (`KnockRestEstimate` = position + v / drag), and shots 2–3 aim there with position and zoom on one smooth time, so it reads as one move with no sideways catch-up pan.
   2. **Wobble:** push in to a medium frame as the rings burst out of plane and precess (`Scatter.cs`).
   3. **Lanes:** the loop's notes become a road to the horizon, built over one loop pass (`RecordLaneField`, a scene-root mesh per role colour, rebuilt each LateUpdate after the camera).
      - **Dots rise.** The timeline's committed notes (`NoteVisualizer.TakeLoopMarkersForReplay`) come back as soft glowing orbs with no rim (`VisualNoteMarker.ShowGlowOrb`, `PathExitParticleBuilder.BuildOrbTexture`: the lane's glow as a circle). They rise from below the screen into place at `laneDotScale` size (`laneRiseSeconds`, staggered in step order over `laneRiseStaggerSeconds`, easeOutBack `laneRiseOvershoot`). Every dot lands before the first one smears.
      - **Each dot smears** on the transport's next pass over its step (`TimelineFraction01` on `DrumTrack.Clock`; with no clock, swept across `collectTumbleBeats` on 16ths). It tips back (its length along the lane squashes to cos `laneDotTipBackDeg`, a disc seen tilting away), pulls out toward the vanishing point, narrows to the lane's width and fades.
      - **Its lane shoots both ways:** forward to the vanishing point, and backward off the nearest screen edge behind the dot (`RecordLaneField.BackExtent`, widening toward the viewer), so each lane reads as a road from offscreen to the horizon (`laneGrowSeconds`, `laneGrowEase`, birth flash `laneBirthFlash`).
      - **Look.** One streak per note in the motif exit-road look (`PathExitParticleBuilder.BuildLaneTexture`: one stripe, ethereal core, Streaks dash). Texture flows toward the tip (`laneFlowSpeed`, `laneTextureTiles`). Hold opacity is `laneHoldAlpha`, with a re-flash (`laneRepeatFlash`) on each later pass of the step.
      - **Vanishing point.** Bases are fixed on screen at the dot's spot; tips converge at `horizonFrameFraction` × close-up half-height above the record (its predicted rest while it slides), clamped like the escape horizon (`ResolveHorizon`).
      - **Perspective.** Width tapers `laneBaseWidth` → `laneTipWidth` × view height. Columns pack toward the horizon (`DepthColumn`), and texture dashes and streamers are compressed by perspective (`laneDepthCurve`).
      - **The slot.** A soft horizon glow (`laneHorizonGlowSize`/`Alpha`, lane colours blended, flaring as the record rides in) hides where the lanes meet. It lies at the record's final tilt (`tiltXDegrees`) from the start, with a thin rim (`laneSlotRimWidth`/`Alpha`): the slot the record will land in (`PlaceLaneSlot` → `RecordLaneField.SetSlot`).
      - **Lanes run into the slot.** Over the last `laneHorizonFade` of the run each lane narrows to `laneSlotMergeWidth` × the tip width at the slot's rim (`SlotEdge`). It stays opaque up to the rim and runs in under the slot's solid glowing face (`laneSlotFaceAlpha`, `AddSlotFace`), which hides its end.
      - **Sides, streamers, strays.** Like an exit road, each lane has feathered sides (4-row strip, `PathExitLookConfig.edgeFeather`) that ripple with a wave travelling toward the tip plus a fine hum (`vibrationAmplitude` × local width; `laneRippleWaves`/`laneRippleSpeed`). Streamers race up it (`laneStreamer*`, road needle texture) and stray motes drift off its sides (`laneStray*`, road bubble texture, jitter `haloNoise`). Both are simulated in lane space, so they stay on their lanes through the zoom, and the ride and collapse swallow them with the lane.
      - **The record rides on top** while the lanes are up. Its full backdrop disc goes opaque (`SetRecordFaceSolid`). It casts a drop shadow on the lanes: a firm-edged disc of its projected footprint, pushed toward the screen bottom so a dark crescent shows under its lower half, flattening and shrinking with the tilt and escape. Every ring band, placeholders included, gets a bevel lit from the road (`RecordLaneField.AddRingLight`: two LineRenderers on the ring's root, a lit outer edge and a shaded inner edge, turned each frame so the road side faces screen-down through spin and tumble, pulsing with lane flashes).
      - **Sorting:** dots at Foreground 10; lanes at 7 (above the dim, 6; under the record's spotlight, 8); the shadow at Foreground 7 nearest the camera; bevels at 9000 (lit) and 8999 (shaded).
      - Nothing flies to the rings; they keep their gameplay dents.
   4. **Settle:** once the road is laid (`LayRecordLanes` returns last smear + `laneGrowSeconds` + `laneSettleSeconds` → `RescheduleScatterCollectAt`), the rings collect innermost-first on the beat, the whole record pulses for `wholeHoldBeats`. The lanes stay lit.
   5. **Exit:** the record rides the lanes out (`RunSpinRollScale`).
      - The lanes' vanishing point freezes on the record's rise target.
      - The record recedes on the lanes' perspective: `horizonEase` progress is taken as road distance through `laneDepthCurve` (`PerspectiveScreen`). Its scale follows its screen distance to the vanishing point, from full size down to `laneSlotRecordShare`, shrinking from the start of the tilt, not just the final scale phase.
      - The lanes reel in from their offscreen back ends as it rises, fully reeled in by `laneRideTailLead` of the ride.
      - From `laneRideFadeStart` of the ride, the lanes, their particles, the shadow and the ring bevels fade to nothing. The lanes keep their width, so they stay joined to the slot, and only the slot is left when the record arrives.
      - **Lock-in** (`LockIntoSlot`): the rings stop, the rim and glow flash (`laneLockFlash`), record and slot pulse together (`laneLockPulse` over `laneLockHoldSeconds`), then shrink away together (`laneLockOutSeconds`) and the field destroys itself, before the maze.
      - The camera cuts home when the interstitial maze has grown; the ships reappear on the cut (`RestoreFromCloseUp`, also on reset / disable).

   Then the record spins off (0.8 s spin, 1.2 s tilt, 1.5 s shrink, then about 0.5 s locked in its slot when it rode the lanes) with the loop markers, and the bridge starts once the camera settles. The exit zoom releases at the next motif, end of path choice, `recordExitMaxHoldSeconds`, or game over.
8. **Bridge.** `BridgeCoordinator` builds the `MotifSnapshot`, saves it, and calls `SpinAndRollOffActiveRings`. `DetachPendingRingTethers` retracts any still-pending tethers without undoing notes.

**Camera zooms.** The collect close-up plays in every mode with a vault. The only other record zoom is the tutorial narration's spotlight (`Records.BeginNarrationSpotlight`); in normal play the record is introduced without one, and landed rings never zoom. Competitive modes have no vault: the record shows full-size, holds and fades.

## Displays
- **TrackFinished:** `TrackFinishedSequence` hands this session's completed snapshots to `PhaseLibraryCarousel.PlaySession` (`sessionReplay` on, no input). Consecutive records from one phase form a "song": they share an orbit in played order (session records only, no locked previews), and the ring turns every `replayLoopsPerMotif` (2) loops with the idle auto-advance's boundary timing, drums always on. At the end of a song the audio fades to silence on the loop boundary (`RingPreviewPlayer.FadeTo`, `songFadeSeconds`), the view moves up (`phaseShiftSeconds`) and the next song fades in. The songs are the phases of a runtime `PhaseLibrary`. After the last record it waits for any open prompt, then `GameFlowManager.FadeOutToMainMenu`. A motif left unfinished at game over is not shown.
- **Carousel:** `PhaseLibraryCarousel` loads saved rings (`RingSessionStore.LoadAllRingsFromDisk`), draws the centred glyph with `AnimateApply(…, notePulse: true)`, others with `ApplyVinyl`, unplayed with `ApplyLockedPreview`. The selected glyph turns clockwise so each note reaches the cue point as it sounds (`OnNoteApproach`, `notePulseCueDeg`); the playing bin moves to the outer slots; `MotifOrbitLineRenderer` wobbles orbit lines from the needle with a ripple per note. Selected vs. unselected use different configs; `Settle` rebuilds a glyph when its selection flips.

## Config & tuning
| Knob | Where |
|---|---|
| Ring look per context | `Resources/Config/Rings & Records/Visual/` — Playback: `RingGlyph Canvas.asset` (carousel selected + RingPreviewPlayer + album art), `RingGlyph Canvas Not Selected.asset` (side slots), `Final Rings.asset` (unused since the session replay; TrackFinished uses the carousel's assets); In-Game: `In Game Ring Glyph.asset` |
| Layout | `innerRadius`, `ringThickness`, `ringSpacing`, `interBinSpacing` (literal in free layout; ratio only in fixed-fit; proportions in gameplay) |
| Contour | `tugDepthFraction`, `tugHalfWidthRad` (0, π], `waveRestDepth`, `segments`; editor warns at depth ≥ 0.95, half-width ≥ 1.2, segments < 128 |
| Record hold / fade, next-up cycle, strain, dock drift, beat | `InGameRingGlyphConfig` (`recordHoldDuration`, `recordFadeOutDuration`, `nextUpColorCycleDuration`, `nextUpStrain*`, `dockDrift*`), ring collision feedback knobs |
| Vault size, record size, exit hold, camera | `GameFlowManager` → `RecordRecoveryTuning` (`recordDockRadiusCells` 2, `recordDockMinShipDistanceCells` 5, `recordSizeInChamber` 0.5, `recordExitMaxHoldSeconds` 8, Record Camera framing/fill/two-shot/spiral/settle) |
| Vault shape per maze | `MazePatternConfig.recordVault` |
| Record knock (slide, bounce, spin, 3D rock, rest that gates the exit) | `Resources/Config/Rings & Records/Gameplay/RecordKnockConfig.asset` (gameplay); impact flash threshold stays on `InGameRingGlyphConfig` |
| Vault look | `CosmicDustGenerator` (`recordVaultParticleSizeMul` 3, `recordVaultRoleTint01` 0.45, `recordVaultFlashLift01` 0.35); `CosmicDustLookConfig.inertBlockTint` |
| Collect close-up record lanes | `In Game Ring Glyph.asset` → "Close-Up Record Lanes": `laneDotScale`, `laneRise*`, `laneGrowSeconds`/`laneGrowEase`, `laneBaseWidth`/`laneTipWidth`, `laneHoldAlpha`, `laneBirthFlash`/`laneRepeatFlash`/`laneFlashDecaySeconds`, `laneFlowSpeed`/`laneTextureTiles`, `laneSettleSeconds`, `laneRideTailLead`, `laneRideFadeStart`, `laneHorizonFade`, `laneDepthCurve`, `laneHorizonGlowSize`/`Alpha`, `laneSlotRecordShare`, `laneSlotRimWidth`/`Alpha`, `laneSlotMergeWidth`, `laneSlotFaceAlpha`, `laneLockFlash`/`Pulse`/`HoldSeconds`/`OutSeconds`, `laneCollapseSeconds` (only if there is no slot), `laneRippleWaves`/`Speed`, `laneStreamerRate`/`Speed`/`Width`/`Length`/`Alpha`, `laneStrayRate`/`Size`/`Life`/`Drift`, `laneDotTipBackDeg`, `laneShadowAlpha`/`Offset`/`Scale`, `laneRimAlpha`/`Width`/`White`/`TopDim`, `laneBevelShadeAlpha`. Ripple amplitude, edge feather and stray jitter = `PathExitLookConfig` (`vibrationAmplitude`, `edgeFeather`, NewMotif `haloNoise`). Vanishing point = `horizonFrameFraction`. Lane colours/texture = `PathExitLookConfig` NewMotif look |
| Carousel tilt/spin/spacing | `PhaseLibraryCarousel` component (26 knobs) |

## Debug & tools
- `[RECORD]`, `[RECORD:BEAT]`, `[RECORD:HIT]` (collision path), `[RECORD:NEAR]` (TEMP, proximity path), `[VAULT]` (build, retint, explode, hatch, `SHIP INSIDE`), `[MAZE:DIAG]`.
- **Ring Session Manager** window (`Assets/Editor/RingSessionManagerWindow.cs`): album art, MIDI and audio export.

## Open items
- 12-09: early collects (before the ship reached the record) traced to the proximity watcher: centre distance − ship AABB half-extent + ½-cell grace overshot, most for side-on/diagonal approaches. It now measures shape-to-shape (`Physics2D.Distance`, ship hull ↔ record circle) with a `recordCollectGraceCells` grace (0.15, GameFlowManager → Record Recovery). Compiled, not playtested; `[RECORD:NEAR]` now logs `shapeGap`/`method`.
- 12-09 (later): it recurred — the real cause was a **stale ring-collider pose**. Physics2D `autoSyncTransforms` is off; the record is placed in its vault while its collider is disabled, and on re-enable the shape came back at its last synced pose (play-area centre, where the previous record was shown) and stayed there while the record sat still. Both the collision and proximity paths then "touched" an invisible record near the centre. `EnableRingColliderAndPhase` now resyncs (`ResyncRingColliderPose`, logs `[RECORD:DESYNC]` if a rebuild was needed), and both collect paths require `RingColliderInSync()`. `[RECORD:NEAR]`/`[RECORD:HIT]` log `colCenter`. Compiled, not playtested.
- Playtest matrix: every maze pattern, `nodesPerStar` 2/4/8/12/16, multiplayer, SuperNode motif, zero-capture restart, game over while ready and during the exit zoom.
- Note angle and polar math are duplicated in 6 places; track-colour matching 4 ways.
- `ShakeRoutine` resets `localPosition` to zero, correct only if the applicator's parent sits at the origin.
- The collect close-up (ship fade on hit, record lanes, slot lock-in) compiles but is not playtested. `In Game Ring Glyph.asset` still holds the removed `seed*`/`bloom*` keys until it is reserialized.
- `RecordExitRoutine` phase split and `RecordVaultFx` extraction are open.
- Unfinished-record rings get role None and default speed: [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md).
- History: [RECORD_RECOVERY_STATUS.md](../audits/RECORD_RECOVERY_STATUS.md), [MAZE_VAULT_AUDIT.md](../audits/MAZE_VAULT_AUDIT.md), [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) T3-1/T3-2/T3-12.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
