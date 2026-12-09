# Note visualizer (timeline HUD)

## Purpose
The timeline at the bottom of the screen: one row per track, one marker per step, a DSP-synced playhead, the manual-release ghost cue, and the ascension animation that retires committed notes. It reads the same clock as the audio, so the visual loop cannot drift from what plays.

## Owning code
| File | Responsibility |
|---|---|
| `Visualizers/Notes/NoteVisualizer.cs` | Init, `BeginNewMotif_ClearAll`, `RetireFromTimeline` (the one marker-destroy path) |
| `NoteVisualizer.Layout.cs` | Row layout, `RecomputeTrackLayout`, `RequestLeaderGridChange` |
| `NoteVisualizer.MarkerPlacement.cs` | `PlacePersistentNoteMarker` (reuse in place; ascending markers untouched) |
| `NoteVisualizer.MarkerLifecycle.cs` | `RegisterCollectedMarker`, `RemoveCommittedMarkerAtStep`, burst / step-range ascend, placeholder cleanup, release-cue clear/blast |
| `NoteVisualizer.MarkerSync.cs` | `ForceSyncMarkersToPersistentLoop`, `CanonicalizeTrackMarkers` |
| `NoteVisualizer.MarkerQueries.cs` | `TryGetNextUnlitStepExcluding`, `TryGetNearestUnlitStepExcluding`, `SetManualReleaseCuePosition`, carry highlights |
| `NoteVisualizer.Playhead.cs` | Playhead, release pulse, `MarkGhostPadding` |
| `NoteVisualizer.AnimationTasks.cs` | First-play confirm orbs, note-play tint |
| `NoteVisualizer.RecordDeparture.cs` | `SendLoopMarkersWithRecord`: markers swirl into the record and leave with it; `TakeLoopMarkersForReplay`: hands the committed markers to the collect close-up, where each becomes a fountain base (`MotifRingGlyphApplicator.TimelineFountains.cs`) |
| `Visualizers/Notes/NoteMarkerRegistry.cs` | `(track, step) → Transform` storage |
| `Visualizers/Notes/VisualNoteMarker.cs`, `MarkerLight.cs`, `Utilities/MarkerTag.cs` | Marker look and state (`isPlaceholder`, `isAscending`, `burstId`) |
| `Visualizers/Notes/NoteTether.cs` | Shared cable renderer (carry tether, release cue, ring preview tethers) |
| `Managers/NoteAscensionDirector.cs` (+ `.AscendTasks`, `.FirstPlayTasks`, `.BinCollapse`) | Time-sequenced ascension, first-play tasks, collapse animation |
| `Managers/TracksBundleAnchor.cs`, `PlayerStatsGridAnchor.cs` | Scene anchors the setup waits for |

## Lifecycle
- **Playhead:** `normalized = ((dspNow − anchor) % loopLen) / loopLen` from `DrumTrack.Clock`, the same loop length the audio uses.
- **Markers:** grey placeholders when a burst spawns (and ghost padding for a newly allocated bin) → lit in the track colour when the note commits (`AddNoteToLoop` → `PlacePersistentNoteMarker`) → ascend when their burst completes (`TriggerBurstAscend`; loops = config `ascendLoops` + `ascensionLoopsPerExtraBin` per extra bin, rounded up to a leader-bin multiple) → removed. A second burst on the same track resets every ascending countdown on that track.
- **Retirement:** every marker destroy goes through `RetireFromTimeline`, which drops the registry entry and takes the marker out of its row *before* the deferred `Destroy`. This removed the old class of bugs where a doomed marker was re-picked as a step's canonical marker in the same frame.
- **Grid resize:** `RequestLeaderGridChange` at each boundary after an expand or collapse; `ForceSyncMarkersToPersistentLoop` repositions without deleting ascending markers. `InstrumentTrackController.VisualizerSync` calls it only when a track's loop hash changes.
- **Collect close-up:** when a ship collects the record, the committed markers are handed over (`TakeLoopMarkersForReplay`), lifted above the zoom's dim, and each fires a fountain of fireworks up the screen before fading out; the spin-off then skips its swirl (`_markersSentEarly`).
- **Record departure:** at the bridge (when no close-up took the markers), markers swirl into the spinning-off record, reparent onto it, tilt and scale away, and are destroyed. While `_loopMarkersDetached` is set, layout, canonicalize, sync and placement are no-ops; the loop keeps playing through the interstitial with no markers until `BeginNewMotif_ClearAll`.

## Data flow
| Caller | Method |
|---|---|
| `InstrumentTrack` | `RegisterCollectedMarker`, `PlacePersistentNoteMarker`, `CanonicalizeTrackMarkers`, `RemoveCommittedMarkerAtStep` (cancels ascension first via `NoteAscensionDirector.CancelAscension`) |
| `InstrumentTrackController` | `RecomputeTrackLayout`, `MarkGhostPadding`, `ForceSyncMarkersToPersistentLoop`, `BeginNewMotif_ClearAll` |
| `Vehicle` | `SetManualReleaseCuePosition`, `BlastManualReleaseCue`, `ClearManualReleaseCue`, `TryGetNextUnlitStepExcluding` (also used for Auto placement) |
| `MotifRingGlyphApplicator` | Tether start points (`BindStartByStep`), `RemoveCommittedMarkerAtStep` on a ring break |
| `BridgeCoordinator` | `SendLoopMarkersWithRecord` |

## Config & tuning
- `NoteVisualizer` component in the scene (7 tooltipped knobs: playhead, release pulse, trail).
- `NoteTether` on `Prefabs/Effects/Collection/Tether Effect.prefab` (sag, noise, shimmer, widths, drip).
- Ascension: `InstrumentTrackConfig` (`defaultAscendLoops`, `ascensionLoopsPerExtraBin`) and `RoleMotifNoteSetConfig.ascendLoops`. `NoteAscensionDirector.ascendLoops` is only a fallback.

## Debug & tools
- VerboseLogging marker logs. The `[MARKER:DRIFT]` probes were removed after a clean playtest (12-07).

## Open items
- The marker sync passes encode rules a single diff would have to restate (ascending untouchable, current-burst placeholders kept, density-injection guard). Left as is.
- History: [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) T3-8.

---
Last verified against code: 2026-12-08 (6a6e1e2c).
