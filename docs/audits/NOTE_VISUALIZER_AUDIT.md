# Note Visualizer Audit (2026-12-10)

**Scope:** `Visualizers/Notes/*` (NoteVisualizer partials, VisualNoteMarker, MarkerLight, NoteTether, NoteWaveCurve, NoteMarkerRegistry) and `Managers/NoteAscensionDirector*`.
**Decisions (user):** delete the Particles display mode and keep Wave only. Keep Wave's own A/B switches (style Carrier/Envelope, layering Blended/NewestInFront). Move tuning into a ScriptableObject.
**Status:** compiled (msbuild), **not playtested**. Current-state reference: [note-visualizer.md](../systems/note-visualizer.md).

## 1. Findings

- **The live scene already ran Wave** (`GeneratedTrack.unity` `displayMode: 1`), but a lot of Particles work still ran every frame with nothing visible:
  - playhead trail emission, energy, step colour and release pulse (the renderer was off);
  - first-play confirm orbs, cloned from the Line of Ascent "Top" particle system, whose renderer was off;
  - the ambient line tint on that same suppressed system;
  - `MarkerLight` colour calls, which `SetWaveDot` / `SetWaveHidden` overwrite every frame;
  - marker particle systems and the placeholder ring;
  - `NoteAscensionDirector.FadeMarkerParticles` and `LineCharge01`.
- **Tuning was spread over five components:** about 70 inspector fields on `NoteVisualizer`, `NoteAscensionDirector`, `NoteTether`, `VisualNoteMarker` and `MarkerLight`, plus hard-coded numbers in the tether curve and the record swirl. The scene also carried stale keys (`waveOutlineWidth`, `waveTileShortLoops`, `waveDotScale`).
- **Dead code:** `RegisterCollectedMarker`, `GetAscendTargetWorldY` (the NoteVisualizer copy), `DisplayMode`, `VisualNoteMarker.LightUp`/`IsLit`, `_stepBurst`, `_playheadBaseHeight`, `_trackStepWorldPositions` (never filled), and `BlastManualReleaseCue` (an alias of `ClearManualReleaseCue`).
- **`VehicleReleaseCue` is not part of this system.** It lives on the Vehicle and is tuned by `VehicleLookConfig`, so it was left alone.

## 2. What changed

**Deleted:**
- The mode enum and switch, and `RestoreParticleMarkers`.
- `NoteVisualizer.AnimationTasks.cs` and `NoteAscensionDirector.FirstPlayTasks.cs`.
- Playhead particle trail, emission, energy, step colour and release pulse.
- `MarkGhostPadding` and its `IExpansionHost` plumbing.
- `MarkerLight.cs`; its component was also removed from `Note Ping Visualizer.prefab`.
- The particle half of `UpdateCarryHighlights`.
- `LineCharge01`, `FadeMarkerParticles` and `SetAscentParticlesSuppressed`.
- The dead code listed in §1.

**Callers cleaned:**
- `InstrumentTrack.CollectionResolution`: first-play confirm, note-play tint, `PulseMarkerSpecial`, release pulse and playhead energy.
- `InstrumentTrack` (note-play tint, marker light-up) and `InstrumentTrack.BurstLifecycle` (placeholder grey).
- `TrackExpansionController`.
- `Collectable.Carry` (marker pulse) and `MarkerTag.CachedMarkerLight`.
- `Vehicle.NoteRelease` now calls `ClearManualReleaseCue`.

**Simplified:**
- `VisualNoteMarker` is wave-only (about 290 → 100 lines):
  - ink dot, hide, and a scale-in;
  - legacy particle children in the prefab are stopped and their renderers turned off in `Awake`.
- `ApplyWaveChrome` runs once at `Initialize` and turns off any particle system under `PlayheadLine`.
- `NoteAscensionDirector` always keeps the Line of Ascent's particles off; other renderers still follow `SetAscentLineVisible`.
- `UpdateNoteMarkerPositions` became `PruneDeadMarkerEntries` (the position half never ran).

**Split:** `NoteVisualizer.Wave.cs` (683 lines) is now three partials:
- `Wave.cs`: fields and the per-frame build;
- `WaveMesh.cs`: meshes, materials and layers;
- `WaveMarkers.cs`: the `LateUpdate` marker pass.

**Size:** the visualizer plus ascension code went from about 5.0k to about 4.2k lines; that count includes the new 240-line config.

## 3. Where each knob lives now

`Resources/Config/Music/Visual/NoteVisualizerLookConfig.asset`. Defaults equal the values that were live before.

| Section | Was on | Contents |
|---|---|---|
| Layout | NoteVisualizer | `timelineSidePadding` |
| Wave | NoteVisualizer (all `wave*` fields) | style, layering, carrier, shimmer, attack, samples, lanes, rest/play height, live swell, fill/outline, line width, dim, duck, placeholder colour/tint/size, sorting. New fields: `minNoteSteps` (was 0.25) and `carriedGraceFrames` (was 2) |
| Marker | VisualNoteMarker (hard-coded) | `scaleInSeconds`, `inkDotTextureSize` (128) |
| Tether | NoteTether prefab (all values matched code defaults) | segments, sag, noise, `wobbleTaperStart01` (was 0.8), `lateCommitExponent` (was 2.2), width, idle colour, release widths, sorting layer/orders (were "Foreground" 10 / 40), shimmer, drip, pluck (0.4 s / 18 px / 14 Hz), endpoint grace |
| Ascension | NoteAscensionDirector | `lineWorldPadding` |
| Record departure | RecordDeparture.cs (hard-coded) | delay, duration, twist, pull, sweep exponent, wobble, end scale |

**Stays on the components:**
- Scene references: `playheadLine`, prefabs, `trackRows`, `waveMaterial`, `lineOfAscent`, cameras.
- `waveDebugLog`.
- `NoteTether.worldZOverride`.
- `NoteAscensionDirector.ascendLoops`: gameplay, and only a fallback (see `InstrumentTrackConfig`).

**Left as code:**
- `NoteWaveCurve` internals (16 samples per cycle, ease-out floor, shimmer noise frequencies). They are part of the algorithm, not a look.
- The tether's px conversions and gradient alpha keys.

**Behaviour change:** new open slots now grow in over `scaleInSeconds` (0.35 s). Before, the 2 s scale-in only ran for lit markers, which are hidden in the wave view.

## 4. Open items

**12-10 follow-up:** items 1 and 2 are fixed (compiled, not playtested). On handoff, committed note markers are pinned onto their waves as role-coloured dots. The waves keep drawing while the notes leave, lifted above the close-up dim: each fountain releases its note's part of the wave as it fires, and the swirl fades the waves over part of the converge time (`NoteVisualizer.WaveDeparture.cs`, config Record departure → "Waves while the notes leave"). Lane lines now also run flat to the canvas edges; before, they stopped at the 60-unit timeline side padding, which left a gap at 16:9. Item 3 is fixed too: hidden committed markers are kept on their note's wave every frame (`NoteVisualizer.WaveMarkers.cs` → `SnapMarkerToWaveNote`), so ring preview tethers and ring travel dots start there.

**12-11:** when the fountain display starts, every wave dot flips from inverted to a solid ink dot (`VisualNoteMarker.SetSolidDot`), and the stream sparks start half a streak ahead so they leave the dot itself (stretched sparks were trailing below it). It stays opaque until the shed fade; `InGameRingGlyphConfig.fountainBaseAlpha` was removed.


1. **Collect close-up fountain** (`MotifRingGlyphApplicator.TimelineFountains.cs`): it recolours and scales the committed marker sprites, but the wave view has already hidden them. The marker flash/grow is invisible (the sparks still emit at the baseline), and the waves vanish when the markers detach.
2. **Record spin-off swirl** (`RecordDeparture`, `MotifRingGlyphApplicator.SpinOff`): it animates markers that are all hidden. Its tuning moved to the config anyway.
3. **Ring preview tethers and ring travel dots** start at the hidden marker's baseline position, not on the wave.

## 5. Editor checklist (Unity)

- [ ] `Prefabs/UI/Note Ping Visualizer.prefab`: delete the "Particle System" and "Pre Capture" children. They are already silenced at runtime. The `MarkerLight` component was removed in YAML.
- [ ] `GeneratedTrack.unity`: delete PlayheadLine → "Particle System". The Line of Ascent "Top" particle system is now unused (always off); delete it if nothing else needs it.
- [ ] Save the scene and prefabs so stale keys drop (`displayMode`, `wave*`, playhead and ring fields, NoteTether look fields).
- [ ] Check that `Resources/Config/Music/Visual/NoteVisualizerLookConfig` imports. It was written by hand with only the script reference, so Unity fills in defaults on first save.

## 6. Playtest

- Wave lanes, carrier and duck look the same as before.
- Open-slot dots appear (now with a short grow-in) and follow the velocity preview while a note is carried.
- Tether and release cue look unchanged, and the pluck still twangs.
- Ascent fade and bin collapse still happen.
- No console errors about missing particle refs.
- Changing a config value in Play mode takes effect live. The tether `segments` value and the marker ink-dot size are read once when each object is created.
