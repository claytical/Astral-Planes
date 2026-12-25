# Note visualizer (timeline HUD)

## Purpose
The timeline at the bottom of the screen. Each track draws a **note wave** in its own lane: a line in the role colour across the whole timeline, flat where silent, swelling where it has notes and again as the DSP-synced playhead plays them. While a ship carries a note, that track's open slots show as ink dots whose height previews the release velocity, and the other tracks dim. Committed notes rise and fade (ascension) before they leave the loop. It reads the same clock as the audio, so the visual loop cannot drift from what plays.

The marker GameObjects still exist under the track rows, one per step: they are the data/anchor layer (tethers, vehicle trails, ascension, record departure use their transforms). Placed markers are hidden but ride their note on the wave every frame (`SnapMarkerToWaveNote`: step centre, top of the resting envelope), so ring preview tethers and ring travel dots start on the wave. Only open slots of a carried track draw (as ink dots).

## Owning code
| File | Responsibility |
|---|---|
| `Visualizers/Notes/NoteVisualizer.cs` | Fields, init (timeline stretch, wave chrome), `BeginNewMotif_ClearAll`, `RetireFromTimeline` (the one marker-destroy path), `Update` |
| `NoteVisualizer.Wave.cs` | Wave fields, `TickNoteWave`: lanes, carried tracks, note collection, live swell, ducking |
| `NoteVisualizer.WaveMesh.cs` | Fill + feathered outline meshes, materials, wave layer lifetime |
| `NoteVisualizer.WaveDeparture.cs` | Notes leaving with the record: wave fade (`FadeOutWaves`, `FadeOutWavesOnCollect` on the record hit), markers pinned onto their waves (shown for the spin-off, hidden for the collect close-up's lanes) |
| `NoteVisualizer.WaveMarkers.cs` | `LateUpdate` marker pass: hide placed notes, open-slot dots at the release-velocity preview height |
| `Visualizers/Notes/NoteWaveCurve.cs` | Pure envelope/carrier math |
| `NoteVisualizer.Layout.cs` | Row layout, `RecomputeTrackLayout`, `RequestLeaderGridChange`, per-frame dead-entry prune |
| `NoteVisualizer.MarkerPlacement.cs` | `PlacePersistentNoteMarker` (reuse in place; ascending markers untouched; new open slots scale in) |
| `NoteVisualizer.MarkerLifecycle.cs` | `RemoveCommittedMarkerAtStep`, burst / step-range ascend, placeholder cleanup, release-cue clear |
| `NoteVisualizer.MarkerSync.cs` | `ForceSyncMarkersToPersistentLoop`, `CanonicalizeTrackMarkers` |
| `NoteVisualizer.MarkerQueries.cs` | `TryGetNextUnlitStepExcluding`, `TryGetNearestUnlitStepExcluding`, `SetManualReleaseCuePosition`, `UpdateCarryHighlights` (records carried tracks) |
| `NoteVisualizer.Playhead.cs` | Playhead line, timeline span, anchor guard |
| `NoteVisualizer.RecordDeparture.cs` | `SendLoopMarkersWithRecord`: markers swirl into the record and leave with it; `TakeLoopMarkersForReplay`: hands the committed markers to the collect close-up (`MotifRingGlyphApplicator.RecordLanes.cs`) |
| `Visualizers/Notes/NoteMarkerRegistry.cs` | `(track, step) → Transform` storage |
| `Visualizers/Notes/VisualNoteMarker.cs`, `Utilities/MarkerTag.cs` | Marker look (ink dot / hidden / scale-in) and state (`isPlaceholder`, `isAscending`, `burstId`) |
| `Visualizers/Notes/NoteTether.cs` | Shared cable renderer (carry tether, release cue, ring preview tethers) |
| `Visualizers/Notes/NoteVisualizerLookConfig.cs` | All look tuning (below) |
| `Managers/NoteAscensionDirector.cs` (+ `.AscendTasks`, `.BinCollapse`) | Time-sequenced ascension, `GetAscendFade01`, collapse; keeps the Line of Ascent's particles off |
| `Managers/TracksBundleAnchor.cs`, `PlayerStatsGridAnchor.cs` | Scene anchors the setup waits for |

## Lifecycle
- **Playhead:** `normalized = ((dspNow − anchor) % loopLen) / loopLen` from `DrumTrack.Clock`, the same loop length the audio uses. The wave's swell uses the same normalisation.
- **Waves:** rebuilt every frame from each track's persistent loop notes, so every removal path (ascension, collapse, motif clear) shows without event wiring. Every track spans the leader timeline; unfilled bins are silence. The notes sit on the inset timeline (side padding), but each lane line runs flat out to the canvas edges.
- **Markers:** placeholders when a burst spawns (hidden unless a ship carries that track's note) → committed (`AddNoteToLoop` → `PlacePersistentNoteMarker`, hidden: the wave shows the note) → ascend when their burst completes (`TriggerBurstAscend`; loops = config `ascendLoops` + `ascensionLoopsPerExtraBin` per extra bin, rounded up to a leader-bin multiple; the wave fades with `GetAscendFade01`) → removed. A second burst on the same track resets every ascending countdown on that track.
- **Retirement:** every marker destroy goes through `RetireFromTimeline`, which drops the registry entry and takes the marker out of its row *before* the deferred `Destroy`.
- **Grid resize:** `RequestLeaderGridChange` at each boundary after an expand or collapse; `ForceSyncMarkersToPersistentLoop` repositions without deleting ascending markers. `InstrumentTrackController.VisualizerSync` calls it only when a track's loop hash changes.
- **Collect close-up:** the whole wave and lane lines fade the moment a ship hits the record (`FadeOutWavesOnCollect`, `recordDeparture.waveCollectFadeSeconds`). `TakeLoopMarkersForReplay` then pins each committed note's marker at its wave height, hidden; the close-up raises them in and smears each into a lane (RecordLanes.cs). The spin-off then skips its swirl.
- **Record departure:** at the bridge (when no close-up took the markers), the note dots are pinned on the waves, swirl into the spinning-off record and leave with it while the waves fade over part of the converge time. Then the waves hide (departure state Gone) and layout/placement stay off until `BeginNewMotif_ClearAll`; the loop keeps playing through the interstitial.

## Data flow
| Caller | Method |
|---|---|
| `InstrumentTrack` | `PlacePersistentNoteMarker`, `CanonicalizeTrackMarkers`, `RemoveCommittedMarkerAtStep` (cancels ascension first via `NoteAscensionDirector.CancelAscension`) |
| `InstrumentTrackController` | `RecomputeTrackLayout`, `ForceSyncMarkersToPersistentLoop`, `BeginNewMotif_ClearAll` |
| `Vehicle` | `UpdateCarryHighlights` (every frame), `SetManualReleaseCuePosition`, `ClearManualReleaseCue`, `TryGetNextUnlitStepExcluding` (also used for Auto placement) |
| `MotifRingGlyphApplicator` | Tether start points (`BindStartByStep`), `RemoveCommittedMarkerAtStep` on a ring break |
| `BridgeCoordinator` | `SendLoopMarkersWithRecord` |
| `PathChoiceCoordinator` | `NoteAscensionDirector.SetAscentLineVisible` |

## Config & tuning
- **`Resources/Config/Music/Visual/NoteVisualizerLookConfig.asset`** (Tool Suite → Music): Layout (timeline side padding), Wave (style, layering, carrier, lanes, heights, swell, fill/outline, dimming/ducking, open-slot dots, sorting), Marker (scale-in, ink-dot texture), Tether (curve, style, sorting, shimmer, drip, pluck, endpoint grace), Ascension (line padding), Record departure (swirl ranges). Each consumer has an optional `lookConfig` override slot.
- Ink-dot rim/ink/fill: `CollectableLookConfig` → Note Contrast (shared with the Note collectable body).
- Scene-only on `NoteVisualizer`: `playheadLine`, prefabs, `trackRows`, `waveMaterial` override, `waveDebugLog`.
- Ascension timing is gameplay: `InstrumentTrackConfig` (`defaultAscendLoops`, `ascensionLoopsPerExtraBin`) and `RoleMotifNoteSetConfig.ascendLoops`. `NoteAscensionDirector.ascendLoops` is only a fallback.

## Debug & tools
- `waveDebugLog` (or VerboseLogging): a `[WAVE]` line per track when its wave rebuilds.

## Open items
- 12-10 audit wave gaps (fountain, swirl, ring tethers/travel dots) all fixed; not playtested. See [NOTE_VISUALIZER_AUDIT.md](../audits/NOTE_VISUALIZER_AUDIT.md).
- The marker sync passes encode rules a single diff would have to restate (ascending untouchable, current-burst placeholders kept, density-injection guard). Left as is.
- History: [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) T3-8, [NOTE_VISUALIZER_AUDIT.md](../audits/NOTE_VISUALIZER_AUDIT.md).

---
Last verified against code: 2026-12-10 (Wave-only streamline; compiled, not playtested).
