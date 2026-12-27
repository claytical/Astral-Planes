# Instrument tracks: loops, bins, bursts, harmony

## Purpose
Each active voice in a motif has an `InstrumentTrack` that holds its MIDI loop, plays it against the drum transport, and grows it bin by bin as players commit notes. `InstrumentTrackController` builds the tracks for each motif and coordinates what crosses tracks: the audible bin, bin frontier, gravity void, pickup SFX and chord advance. `HarmonyDirector` owns the chord progression.

## Owning code
| File | Responsibility |
|---|---|
| `Music/InstrumentTrackController.cs` | Track array, `OnTracksRebuilt`, `GetBinForNextSpawn`, SFX hooks |
| `…Controller.TrackCoordination.cs` | `ConfigureTracksFromShips`, `RebuildTracksForMotif`, `BeginNewMotif` hard reset, game-over fade |
| `…Controller.Transport.cs` | `GetTransportFrame()`: audible bin from DSP time (cached per DSP sample + boundary serial); leader-bin resync |
| `…Controller.BinAggregate.cs` | Cross-track bin content for the drum breadth axis; `HasFullRoleCoverage` |
| `…Controller.ChordProgression.cs` | "All tracks maxed" → chord advance; `NotifySuperNodeResolved` |
| `…Controller.PickupSfx.cs`, `.CollectPickupScheduling.cs` | Pickup tick; pickup audio quantized to the next step, throttled per vehicle |
| `…Controller.DustChordVoicing.cs`, `.DustPluckScheduling.cs` | Dust-collision chord plucks, one per vehicle per step |
| `…Controller.VisualizerSync.cs` | Hash-gated marker resync to each track's loop |
| `…Controller.TrapBudget.cs` | One `TrapBudgetLedger` per motif run (see [traps.md](traps.md)) |
| `Music/InstrumentTrack.cs` | Loop notes (`persistentLoopNotes`, `List<LoopNote>`), events, `SpawnCollectableBurst`, `RemovePersistentNoteAtStep` |
| `InstrumentTrack.Lifecycle.cs` | Per-frame playback of the audible bin (single transport authority) |
| `InstrumentTrack.BinState.cs` | Allocated vs filled bins, `SyncSpanFromBins`, `BeginNewMotifHardClear` |
| `InstrumentTrack.CollectionResolution.cs` | Auto deposit (`OnCollectableCollected`), manual commit (`CommitManualReleasedNote`), `AddNoteToLoop` |
| `InstrumentTrack.HarmonyChord.cs` | Per-bin chord region, chord quantize, retune |
| `InstrumentTrack.BurstLifecycle.cs` | Burst participant accounting → `OnCollectableBurstCleared` |
| `InstrumentTrack.SuperNodeInstant.cs` | `InstantFillAllBins` (SuperNode), clear-notes-keep-allocation |
| `InstrumentTrack.DustCoupling.cs` | SuperNode fill clears and holds the role's dust until notes ascend |
| `InstrumentTrack.CompetitiveScoring.cs` | Per-burst multiplier holder and collectors (versus) |
| `InstrumentTrack.SpawnHost.cs`, `.ExpansionHost.cs` | Explicit `ISpawnHost` / `IExpansionHost` / `ICollapseHost` views for helpers |
| `Music/InstrumentTrackCompositionSpawner.cs` | NoteSet → step-sequenced launch queue; fires collectables on `OnStepChanged` |
| `Music/SpawnCellResolver.cs` | Each note's landing cell + the burst's trap-enclosure state |
| `Music/MusicalLandingMapper.cs` | Music → space: column = step across grid width, row = pitch within riff range |
| `Music/TrackExpansionController.cs` | One staged expand per track, committed at the next loop boundary |
| `Music/LoopCollapseController.cs` | Shrinks a loop by one bin at the next boundary |
| `Music/GravityVoidController.cs` | Gravity-void VFX + dust ring while an expand is pending |
| `Music/BinFrontierAllocator.cs` | Which bin the next spawn targets; hole-filling; the "allow advance" token |
| `Music/BurstRequest.cs` | One burst's parameters (`BurstRequest.For(noteSet)` gives defaults) |
| `Music/LoopNote.cs` | Step, MIDI note, duration, velocity, authored root (tuple-compatible) |
| `Music/HarmonyDirector.cs` | Active `ChordProgressionProfile`, chord cursor, staged swaps at a boundary, re-key to the motif root |
| `Music/SoloVoice.cs` | Transient procedural solo from the loop's note pool (no loop mutation) |
| `Music/CarryoverLoopPlayer.cs` | Keeps the previous motif's loops sounding through a seamless handoff until the first new burst |
| `Music/Theory/NoteSet.cs`, `NoteSetFactory.cs` | A bin's notes; generation from riff + chord + key |
| `Music/Motif/*` | `MotifProfile`, `RoleMotifNoteSetConfig`, `RiffAsset`, `RiffTypes`, `IntensityClipTag` |
| `Music/Profiles/*` | `MusicalRoleProfile` (+ library), `MusicalRoleMovementProfile`, `ChordProgressionProfile`, `ShipMusicalProfile` (+ loader), `VehicleConfig`, `RoleVoiceKey` |

## Key concepts
- **Roles:** `MusicalRole` = Bass, Harmony, Lead, Groove, Rhythm (was Texture), None. A motif can have several voices of one role; tracks are keyed by `RoleVoiceKey(role, voiceIndex)` and rebuilt per motif (`RebuildTracksForMotif`), not authored in the scene.
- **Bin** = one drum bar (`BinSize()` = `drum.totalSteps`, usually 16). `loopMultiplier` is the audible bin count, capped by `maxLoopMultiplier` (4). Notes use absolute steps; `bin = step / BinSize()`.
- **Allocated vs filled:** a bin is *allocated* when a burst spawns into it (span never shrinks implicitly) and *filled* when notes are committed (it becomes audible). A zero-note burst rolls its allocation back.
- **Deposit time** is computed in leader-step space (`ComputeDepositDsp`), so an expansion can't shift notes already placed.

## Lifecycle
1. **Motif start:** `PhaseTransitionManager.ConfigureTracksForCurrentPhaseAndMotif` → `RebuildTracksForMotif` → for each track and bin, `NoteSetFactory.GenerateForBin` pre-builds the NoteSet (deterministic, seeded by `SessionGenome`). A riff longer than one bar starts the track at the matching multiplier. `GameFlowManager.GenerateNotes` returns the pre-built set.
2. **Burst:** a resolved discovery node calls `SpawnCollectableBurst(BurstRequest)`. The spawner resolves the target bin (`BinFrontierAllocator`), each note's landing cell (`SpawnCellResolver`), and launches one collectable per note on its step.
3. **Expansion (Flow B):** target bin ≥ `loopMultiplier` → `TrackExpansionController.TryStageExpand` → gravity void grows → at the next boundary the expand commits (`SetLoopMultiplier`, `ResyncLeaderBinsNow`, ghost padding) and the staged burst spawns.
4. **Commit:** auto (`OnCollectableCollected`, committed when the note arrives at its step) or manual (`CommitManualReleasedNote`). `AddNoteToLoop` fits the pitch, replaces-or-adds at the step, lights the marker. **Pitch fit:** a riff note keeps its authored pitch, passing tones included, unless it clashes with a note already sounding on another track (minor 2nd, major 7th or tritone); only then does it snap to a chord tone (`AvoidClashAtStep`, `[CLASH]`). Retunes follow the same idea (`KeepPassingToneOrSnap`). Each note pushes the role's `volumeMultiplier` as a channel gain trim.
5. **Burst clear:** last participant resolves → `OnCollectableBurstCleared(track, burstId, hadNotes)` → `StarPool` clears its gate; the `PhaseStar` sees no notes in flight and re-arms. Markers ascend after `ascendLoops`; on expiry `RemovePersistentNoteAtStep` empties the bin (keeps allocation) and the next spawn refills it first.
6. **Chords at motif start:** the motif's own progression starts on its first chord. Only a mid-motif swap to the alternate progression rotates it to match what's playing.
7. **Motif end:** `BeginNewMotif` hard reset (or carryover on a seamless handoff).

## Data flow
| Event | Consumers |
|---|---|
| `OnCollectableBurstCleared(track, burstId, hadNotes)` | `StarPool`, `InstrumentTrackController` (→ `CosmicDustGenerator.NotifyRoleBurstCleared`), `SteamStatsManager` |
| `OnBinFilled(track, bin)` | `BinRingController` (ring spawn, then tells `CosmicBlockField` to move the wall), DrumTrack bin-fill poll |
| `OnNoteCommitted(track, burstId)` | Bass drop, note wave (tutorial gates use `TutorialEvents` instead) |
| `OnTracksRebuilt(tracks)` | `SteamStatsManager` (re-subscribes per motif) |

Calls out: `NoteVisualizer` (markers), `MidiVoice` (playback), `CosmicDustGenerator.GrowVoidDustDiskFromGrid` (void), `HarmonyDirector` (chord lookups).

## Config & tuning
| Knob | Where |
|---|---|
| BPM, key, steps, roles, riffs, chords | `MotifProfile` (`roleNoteConfigs`, `chordProgression`, `alternateChordProgressionProfile` gates SuperNodes) |
| Per-role riff, ascend loops | `RoleMotifNoteSetConfig` (`riff`, `ascendLoops`); node expiry is `MotifProfile.captureWindow` |
| Ascension default, loops per extra bin, chord root shift, max bins | `Resources/Config/Music/Gameplay/InstrumentTrackConfig.asset` (`defaultAscendLoops` 4, `ascensionLoopsPerExtraBin` 2, `rootShiftNotesByChord`, `maxLoopMultiplier` 4) |
| Pickup tick clips, volume, jitter | `Resources/Config/Music/Audio/AudioMixConfig.asset` → Pickup SFX |
| Role colours, MIDI preset/range, mix trim, collectable motion, bomb, drum carve weight | `MusicalRoleProfile` (`Resources/Profiles/Musical Roles/`) |
| Gravity void size / ring / tick | `CosmicDustGeneratorConfig` → Gravity Void (world side); `VehicleConfig` (refuel side) |

Precedence: node expiry = `MotifProfile.captureWindow` tier → seconds (`DiscoveryTrackNodeConfig`). Ascend loops = config `ascendLoops` when > 0, else `defaultAscendLoops`, plus `ascensionLoopsPerExtraBin` per extra bin. Known quirk, kept on purpose: callers pass `BinSize()` (steps) as the bin count, so a 32-step ring lasts about 66 loops ([STRATEGY_AUDIT §7](../audits/STRATEGY_AUDIT.md)).

## Debug & tools
- `[GFM:GenerateNotes]` warns when a pre-built NoteSet is missing.
- `Tools/Astral Planes/` → MIDI → Riff importer (`Assets/Editor/MidiToRiffImporterWindow.cs`): step = 16th always, loop = `motif.stepsPerLoop`.

## Open items
- `NoteCommit` struct for `AddNoteToLoop` / `CommitManualReleasedNote` (not done), `StepCursor` (declined: three sequencers wrap differently).
- Long methods: `NoteSetFactory.GenerateFromMotifConfig`, `EnqueueCompositionSpawns`, `TrackExpansionController.OnDrumDownbeat_CommitExpand`.
- MIDI riff re-imports pending after the loop-length fix.
- History: [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) D5, T2-5, T3-3, T3-10.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
