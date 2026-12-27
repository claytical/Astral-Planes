# Astral Planes — Subsystem Ecosystem

How the systems interlock. New here? Read [GAME_DESIGN.md](docs/design/GAME_DESIGN.md) first: what the game asks of the player, on one page. Each system has its own doc in [`docs/systems/`](docs/systems/README.md); this file holds the layer map, the index and the flows that cross systems. Dated audits are in [`docs/audits/`](docs/audits/), design guides in [`docs/design/`](docs/design/), and undecided design questions in [OPEN_DECISIONS.md](docs/design/OPEN_DECISIONS.md).

**Core loop:** a ship carves coloured dust → a role's Star drains the bloomed dust and charges → a poke ejects a discovery node → ramming it releases a burst of notes → ships catch the notes into the loop → filled bins become rings on the record → the record is collected and spins off → players pick the next motif on an interstitial road.

---

## Layer Map

```
[GameFlowManager] ─── persistent facade: scene refs (read via GameRefs), vehicles, flow actions
       │
       ├─► [SessionStateCoordinator]   ─── players, GameState, GameMode, bridge / ghost-cycle flags
       ├─► [BridgeCoordinator]         ─── bridge: freeze, snapshot, save, ring spin-off
       ├─► [SceneFlowCoordinator]      ─── scenes, run setup, motif starts (Banner, PathEntrySequence)
       ├─► [PathChoiceCoordinator]     ─── interstitial maze + exit roads between motifs
       ├─► [RecordRecoveryCoordinator] ─── record vault, intro, collect, exit (GameFlowManager.Records)
       │
       ├─► [PhaseTransitionManager] ─── phase/motif cursor; pre-builds NoteSets per bin
       │
       ├─► [DrumTrack] ─── DSP clock (TransportClock), step/boundary events, drum clips, spawn grid
       │         │
       │    [InstrumentTrackController] ─── tracks per voice, audible bin, frontier, gravity void, SFX
       │         │
       │    [InstrumentTrack ×voices] ─── MIDI loop, bins, bursts, commit
       │
       ├─► [CosmicDustGenerator] ─── authoritative cell grid, territory, regrowth, blocks, vault
       │
       ├─► [StarPool] ─── one Star per role, ejection budget + single in-flight gate, bridge gate
       │         │
       │    [PhaseStar] ─── swim, vine tentacles drain bloomed dust, eject on poke
       │         │
       │    [DiscoveryTrackNode] / [SuperNode] ─── chased; resolve → burst / instant fill
       │         │
       │    [Collectable] ─── note flight → drift → pickup → DSP deposit (or discard → time bomb)
       │
       ├─► [Vehicle] ─── ship physics, fuel, plow, manual release
       │         │
       │    [MotifFuelBudget] / [GameModifiers] ─── what a burst's notes pay; what happens at an empty tank
       │
       └─► [NoteVisualizer] / [MotifRingGlyphApplicator] ─── timeline HUD; rings and record
```
Passive observers (not wired into the map): `MazeTelemetryRecorder`, `SteamStatsManager`, `NarratedTutorialController` (listens to `TutorialEvents`).

---

## System index

| System | Doc | Main code |
|---|---|---|
| Backbone & run flow | [backbone.md](docs/systems/backbone.md) | `Managers/GameFlowManager*`, `*Coordinator`, `GameRefs`, `Phase/PhaseTransitionManager` |
| Transport & drums | [transport-drums.md](docs/systems/transport-drums.md) | `Music/DrumTrack*`, `TransportClock` |
| Instrument tracks | [instrument-tracks.md](docs/systems/instrument-tracks.md) | `Music/InstrumentTrack*`, `HarmonyDirector`, `Theory/`, `Motif/`, `Profiles/` |
| Audio mix | [audio-mix.md](docs/systems/audio-mix.md) | `Music/Config/AudioMixConfig`, `Utilities/MidiVoice` |
| Dust grid | [dust-grid.md](docs/systems/dust-grid.md) | `Dust/CosmicDustGenerator*`, `CosmicDust*`, `CosmicBlockField` |
| Mazes & territory | [mazes-territory.md](docs/systems/mazes-territory.md) | `Dust/MazePatternConfig`, `TerritoryPlanner`, `MazeTopologyService` |
| Traps | [traps.md](docs/systems/traps.md) | `Music/Trap*`, `Dust/ExtractionCostField`, `…TrapPad` |
| Stars | [stars.md](docs/systems/stars.md) | `Phase/Star/*` |
| Track nodes | [track-nodes.md](docs/systems/track-nodes.md) | `Gameplay/Mining/TrackNode`, `DiscoveryTrackNode*`, `SuperNode*` |
| Collectables | [collectables.md](docs/systems/collectables.md) | `Gameplay/Mining/Collectable*` |
| Vehicle & energy | [vehicle-energy.md](docs/systems/vehicle-energy.md) | `Gameplay/Core/Vehicle*`, `VehicleConfig`, `ShipMusicalProfile`, `MotifFuelBudget`, `GameModifiers`, `UI/Boundaries` |
| Note visualizer | [note-visualizer.md](docs/systems/note-visualizer.md) | `Visualizers/Notes/*`, `Managers/NoteAscensionDirector*` |
| Rings & records | [rings-records.md](docs/systems/rings-records.md) | `Visualizers/MotifRingGlyphApplicator*`, `RecordRecoveryCoordinator`, `RecordVaultPlanner` |
| Path choice | [path-choice.md](docs/systems/path-choice.md) | `Managers/PathChoiceCoordinator`, `Dust/PathExit*`, `Wisp*` |
| Input | [input.md](docs/systems/input.md) | `Input/*`, `TrackSelectionJoinController`, `MenuNav` |
| Menus, settings & saves | [menus-settings-saves.md](docs/systems/menus-settings-saves.md) | `UI/*Menu*`, `GameSettings`, `RingSessionStore`, `PhaseLibraryCarousel` |
| Tutorial | [tutorial.md](docs/systems/tutorial.md) | `Tutorial/*`, `ControlTutorialDirector` |
| Multiplayer | [multiplayer.md](docs/systems/multiplayer.md) | `GameMode`, `CompetitiveScoring`, `GameFlowManager.MatchEnd`, `.Rematch` |
| Telemetry & Steam | [telemetry-steam.md](docs/systems/telemetry-steam.md) | `Telemetry/*`, `Steam*Manager`, `SteamAppIds` |
| Shared utilities | [shared-utilities.md](docs/systems/shared-utilities.md) | `Utilities/*`, `GameRefs`, `DustGridMath` |

---

## Cross-System Data Flows

### Flow A — Note Birth → Loop Commit
```
StarPool keeps a PhaseStar per active role → tentacles drain bloomed role cells (1 zap per cell)
  → zap quota met → star ReadyLatched (role regrowth suspended) → ship pokes → StarPool.CanStarCommitEjection
      [DiscoveryTrackNode] chased (role × maze tuned; Lead dodges) → strength 0
                           → InstrumentTrack.SpawnCollectableBurst(BurstRequest)
                           → MotifFuelBudget prices the burst's notes for the ship that caught the node
      [SuperNode]          → target track InstantFillAllBins(); other tracks chased via SuperNodeTrackNode
  → notes fly to landing cells (step → column, pitch → row; trap mode may nudge/seal)
  → ship catches a Collectable
      [Auto]   → BeginCarryThenDepositAtDsp() → committed when it reaches its step
      [Manual] → Vehicle.EnqueuePendingCollectedNote() → release in window → CommitManualReleasedNote()
  → the catch pays that note's fuel into the ship's tank
  → AddNoteToLoop → NoteVisualizer lights the marker
  → last note resolved → InstrumentTrack.OnCollectableBurstCleared → StarPool clears its gate; PhaseStar sees no notes in flight and re-arms
```

### Flow B — Bin Expansion
```
burst spawns → InstrumentTrackCompositionSpawner resolves the target bin (BinFrontierAllocator)
  → targetBin >= loopMultiplier → TrackExpansionController.TryStageExpand(burst, targetBin, voidPos)
      (one staged expand per track; waits for the next DrumTrack.OnLoopBoundary)
  → InstrumentTrackController.BeginGravityVoidForPendingExpand()
      → CosmicDustGenerator.GrowVoidDustDiskFromGrid() (visual signal + refuel zone)
  → next boundary: commit → SetLoopMultiplier / SetTotalSteps / SetBinAllocated, ResyncLeaderBinsNow
      → NoteVisualizer.MarkGhostPadding() / RecomputeAllTrackLayouts()
      → staged burst spawns (SpawnBurstNow) into the new bin
  → EndGravityVoidForPendingExpand()
```

### Flow C — Bridge / Motif Transition
```
StarPool.CheckBridgeGate() passes (budget spent, no live/paused stars, no unresolved node) + no notes in flight
  → record ready: walls release, final ring lands, vault explodes → a ship collects the record (close-up)
  → GameFlowManager.BeginMotifBridge() (passes endMatch in CompetitiveMotif)
      fires OnMotifCompleted synchronously   ← MazeTelemetryRecorder captures the solution here
  → BridgeCoordinator.PlayMotifBridgeAndRestart():
      SessionState ghost-cycle + bridge-pending on
      FreezeGameplayForBridge() — tethers, pending notes, live notes/nodes, StarPool destroyed
      BuildPhaseSnapshotForBridge() → MotifSnapshot → RingSessionStore.SaveRingToDisk()
      CosmicDustGenerator.HardStopRegrowthForBridge() + BeginSlowFadeAllDust()
      MotifRingGlyphApplicator.SpinAndRollOffActiveRings()  (markers leave with the record)
      [CompetitiveMotif] → MatchResultsPanel instead of continuing → Retry / New Motif / Main Menu
                           (competitive modes have no vault: the record shows, holds and fades)
      PathChoiceCoordinator.RunPathChoiceAndAdvance()  (interstitial maze; the loop keeps playing)
      SceneFlowCoordinator.StartChosenMotifOrPhase() / StartNextMotifInPhase()
          BeginMotifChange → PhaseTransitionManager.AdvanceMotif / AdvancePhase / JumpToMotif
            fires OnMotifChanged(old, new)  ← telemetry visit + transition edge
            DrumTrack.SetMotifBeatSequence(motif, MotifApplyMode) → ApplyMotif
            tracks rebuilt per voice; NoteSets pre-built per bin
          NoteVisualizer.BeginNewMotif_ClearAll(); dust regrowth resumes
          maze + vault + Star built → DrumTrack.BeginOrContinueMotifTransport()
      ghost-cycle + bridge-pending off
```

### Flow D — Carving → Drum Intensity (+ Bass Drop)
```
loop boundary (or poll, per ClipPollMode) → DrumTrack.EvaluateAndScheduleClip()
  gates: no bass drop holding, driveBeatsFromDensity, entry-loop window elapsed, carry latch, tags present
  → I = CosmicDustGenerator.GetCarveEnergy01()   leaky pool of recent ship carves (Bass 1.0, others 0.5)
  → target (depth·I, breadth·I, I) → nearest IntensityClipTag → scheduled on the inactive deck → TickDeckSwap
committed Bass note → DrumTrack.BassDrop: heaviest clip armed at the next bar, held bassDropHoldLoops
  → when audible: CosmicDustGenerator.BeginShockwaveFromCenter(bass colour)
```
`ApplyMotif()` is the separate motif-change path; it picks an entry clip (or, on a seamless handoff, the new motif's nearest intensity clip).

### Flow E — Dust Energy Economy
```
ship plow-carves dust → every broken cell costs fuel (0.75 fee + pressure); role revealed
  → Stars of that role still need food? cell regrows in role colour after 3 s with a flower (bud)
    already enough flowers (need + 2)?  cell stays open for the rest of the motif (KeepCarveOpenAsSurplus)
    generic filler?                     cell stays open for the rest of the motif
  → Star grows one tentacle per bloomed cell (up to its payload) → ZapClearCellHeld: held, zap credited
  → quota met → role regrowth Suspended → node ejected holding the drained cells
  → captured: role stays suspended until its ring completes (then Blocked → Cosmic Blocks)
    escaped / expired / failed burst: cells released, role resumes BUDLESS (no flowers; must re-carve)
```
Note flights, note escapes and SuperNode chasers clear dust gray and never bloom flowers: they open corridors but never feed a Star.

**Fuel over a motif:** boosting and carving spend it. Catches repay it from a per-burst budget (estimated cost × `energyTightness`), and gravity voids and the exit wisp top it up. At empty, `Vehicle.ConsumeEnergy` picks the outcome: refill, prompt, stun or death ([vehicle-energy.md](docs/systems/vehicle-energy.md) step 5).

### Flow F — Discard → Time Bomb → Blast
```
ship drops a carried note (missed window / sacrifice / death; a full ship refuses the pickup instead)
  → Collectable.ArmAsTimeBomb(step): Kinematic pin, fuse = ComputeDepositDsp(step) − now (≥ minFuseSeconds),
    radius resolved once so the telegraph ring shows the true blast
  → Detonate() on fuse-out or ship bump
      radius = CollectableTuning.bomb.blastRadius × MusicalRoleProfile.bombBlastRadiusMul
      each ship in radius: DrainEnergy (× role drainResistance, falloff), TriggerDrainFeedback, ApplyKnockback
      CosmicDustGenerator.TriggerDiscardBlast(source CollectableBombBlast, bombPermanentClearRatio01)
        → non-block solid cells carved; that share become permanent craters; the rest regrow (and bloom)
  → FlashThenImplode() → Destroy()
```
An armed bomb counts as a note in flight, so bridge gates wait for it.

### Flow G — Ring Note Preview → Vehicle Break
```
bin fills → MotifRingGlyphApplicator.SpawnBinRing() → DeformBinRingCoroutine(), per note:
    NoteTether.GrowIn() from the timeline marker to the ring anchor → _pendingRingNotes
    → WaitAndLaunchDot() waits for the note's step
  [ship hits the ring deliberately before that step]
    → Vehicle.OnCollisionEnter2D → TryBreakNextPendingTether(contactPoint)
        → tether retracts; InstrumentTrack.RemovePersistentNoteAtStep();
          NoteVisualizer.RemoveCommittedMarkerAtStep() (cancels ascension first); break shake + burst
  [soft hit] → tether pluck     [nothing pending] → denial shake
  [step reached first] → dot launches; the note joins the ring's contour (and the snapshot)
```
A bin emptied by a break re-fires `OnBinFilled` when refilled; `SpawnBinRing` replaces the ring in place.

---

## Removed / Dormant Systems
- **Coral** visualizer: fully removed. `SetBridgeCinematicMode()` no longer exists.
- **2D glyph** (`GlyphApplicator`, `MotifGlyphRegistrar`, `MotifGlyphPreview`, `MotifGlyphGenerator`): removed; `GlyphPolyline` survives in `Visualizers/GlyphPolyline.cs`.
- **LegacyVoronoi territory** and the `TerritoryStrategy` switch: removed 12-07.
- **Note-driven Cosmic Blocks** (`CosmicBlock.cs`, one prefab per note): replaced by role-wide blocks.
- **`ConstellationMemoryStore`**: never existed in this codebase; rings persist through `RingSessionStore`.
- **Cosmic plasma metaball**: paused, not rendering ([COSMIC_PLASMA_STATUS.md](docs/audits/COSMIC_PLASMA_STATUS.md)).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
