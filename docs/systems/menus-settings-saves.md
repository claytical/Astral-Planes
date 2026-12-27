# Menus, settings & saves

## Purpose
The title menu and start flow, the Options / Paused screens, the generic modal, the motif carousel, player preferences, saved rings (records), and export of rings to images, MIDI and audio.

## Owning code
| File | Responsibility |
|---|---|
| `UI/MainMenu.cs` | Title menu: START or CONTINUE, VERSUS, OPTIONS, WISHLIST (`ASTRAL_DEMO` builds only: the full game's store page), QUIT |
| `Managers/StartIntent.cs` | The title choice → session `GameMode` (co-op unless VERSUS); `TutorialComplete` = any ring saved |
| `UI/OptionsMenu.cs`, `UI/OptionsScreen.cs` | Option rows; two-pane screen (AUDIO / CONTROLS / DISPLAY / MODIFIERS / DATA) |
| `UI/SettingsPanelController.cs` | Bootstrap on Main.unity that installs the options screen and subscribes to Global/OpenSettings |
| `UI/ModalMenu.cs`, `ModalMenuButton.cs`, `MenuKit.cs`, `MenuNav.cs` | Generic overlay modal (`ModalMenuSpec`, `ModalMenuOption`); shared fonts/row template; input |
| `UI/QuitPrompt.cs`, `GlobalEscapeQuitListener.cs`, `AbortHoldPrompt.cs`, `ContinueCountdown.cs` | Quit / leave / continue prompts |
| `UI/GameSettings.cs` | Every preference in `persistentDataPath/settings.json` |
| `UI/PhaseLibraryCarousel.cs` | Motif carousel (CONTINUE pick), idle autoplay |
| `UI/RingPreviewPlayer.cs`, `UI/PreviewDrumDeck.cs`, `UI/RingPlaybackPlan.cs`, `UI/PreviewBeatToggle.cs` | Saved-ring playback; drum decks; shared playback plan; beat toggle |
| `UI/PlayerSelect.cs`, `UI/Hangar.cs`, `UI/VehicleStatDisplay.cs` | Ship select (see [multiplayer.md](multiplayer.md)) |
| `UI/IntroTitleFader.cs`, `UI/LivingScorePanel.cs` | Intro title; Living Score first-run prompt (telemetry consent) |
| `Utilities/SaveIO.cs` | `WriteAtomic` (.tmp + replace), `TelemetryDir` |
| `Utilities/RingSessionStore.cs` | `SaveRingToDisk`, `LoadAllRingsFromDisk`, `DeleteAll`, `RehomeOrphan`; `CurrentSaveVersion` |
| `Utilities/SaveDataReset.cs` | Reset All Progress |
| `Utilities/MotifSnapshot.cs` | Saved ring model (`TrackBinData`, `NoteEntry`) |
| `UI/RingAudioExporter.cs`, `Utilities/WavCaptureTap.cs`, `WavWriter.cs` | Live WAV / stems / MP3 capture (Play mode) |
| `Editor/RingSessionManagerWindow.cs`, `RingMidiExporter.cs`, `RingAlbumArtRenderer.cs` | Ring Session Manager: MIDI export, 1400² album art |

## Start flow
1. **Main:** START until any ring is saved, then CONTINUE (carousel pick → `PhaseLibraryStartConfig`). VERSUS needs 2+ usable pads (`PadFilter`) and asks Survival / Score in a modal. OPTIONS opens the options screen.
2. **TrackSelection:** join + ship select. The mode comes from `StartIntent` (ship select has no mode picker). Ship select starts on the saved Groove Style and writes the choice back.
3. **GeneratedTrack:** see [backbone.md](backbone.md); the control sandbox runs first for a first solo run or any multiplayer session ([tutorial.md](tutorial.md)).
4. **TrackFinished:** plays this session's completed records back phase by phase ([rings-records.md](rings-records.md)), then returns to Main by itself; a button press returns early. With no completed motif it returns after `emptySessionSeconds` (6). If out-of-fuel refills raised the handicap during the run, it first asks whether to keep it as the Tank Refills setting (`RunHandicap.PromptToKeep`; an early button press asks too).

## Options & pause
- Categories: **AUDIO** (Master / Music / Effects; PREVIEW BEAT shows only while the carousel is engaged), **CONTROLS** (Default Groove Style: *Cozy Co-Pilot* = Auto, *Groove Commander* = Manual; CONTROL REFERENCE cycles the gamepad / KBM diagram), **DISPLAY** (hidden on mobile; Window Mode: Fullscreen / Windowed, remembered by Unity rather than settings.json), **MODIFIERS** (Tank Refills: Off / 1–3 / Infinite; co-op only, see [vehicle-energy.md](vehicle-energy.md)), **DATA** (Main only, outside a run: Publish Flight Records, Restore Default Settings, Reset All Progress).
- **Reset All Progress** offers Erase Progress and, while publishing is on, Erase & Withdraw Published Records. If the withdrawal fails, nothing is erased and the player can retry or erase progress only.
- While open it counts as a modal (`ModalMenu.NotifyExternalOpen`).
- **Paused** (in a run: gamepad Select, or Escape / F1 / O): Resume / Options / Quit to Main Menu. Soft pause: time and music keep running; only gameplay input is locked.
- **ModalMenu** prefab lives at `Resources/UI/ModalMenu.prefab` (hand-edited), loaded on demand and kept across scenes. Up/Down/Left/Right move; East / Escape cancel.

## Settings storage
`GameSettings`: `MasterVolume`, `MusicVolume`, `EffectsVolume`, `PreviewBeat`, `GrooveStyle`, `TankRefills`, telemetry consent. One versioned `settings.json` (`CurrentVersion` 1), written atomically and flushed when a menu closes; consent saves immediately. Old `control_prefs.json` / `publish_consent.json` are migrated and deleted. No PlayerPrefs anywhere.

## Saved rings
- `BridgeCoordinator.BuildPhaseSnapshotForBridge()` builds a `MotifSnapshot` from each track's persistent loop notes and bin fill; `RingSessionStore.SaveRingToDisk` writes `persistentDataPath/RingSessions/ring_{phase}_{motif}.json` (atomic; one file per slot, overwritten). A failed write is logged and never stops the bridge.
- **Versioning:** each ring carries `SaveVersion`; rings from an older version are discarded. **Bump `CurrentSaveVersion` whenever the format changes.**
- **Steam Auto-Cloud** (partner-site config) syncs `RingSessions/ring_*.json`; not Steam-tested.
- `RehomeOrphan` places a ring with no PhaseId by its motif.

## Carousel
- Shows saved rings and the next unplayed motif (locked preview). Up/Down change phase; landing in an unvisited phase goes to its first playable motif; Confirm refuses an unplayable motif.
- **Unlock:** finishing the tutorial phase opens all of phase 1; each later phase opens once every playable motif in the phase before it has a record (`MotifMazeGraph.IsVisible`, same rule as the in-run exits). A recorded motif always stays selectable.
- **Orbit height** is capped (`ShapeFor`) so that on wide screens the back record clears the next phase's front one.
- **Idle autoplay:** after `idleBeforeAutoplaySec` (10) without input, it cycles through completed motifs in the phase, two loops each, with boundary-synced seamless drums.
- Rendering details: [rings-records.md](rings-records.md).

## Exports
- **Album art:** Ring Session Manager → 1400² PNG per ring (`ApplyStill` + a preview-scene render).
- **MIDI:** editor, from `RingPlaybackPlan`.
- **WAV / stems / MP3:** live capture in Play mode (`RingAudioExporter`, `WavCaptureTap`).

## Open items
- The Living Score prompt is still its own panel, not a `ModalMenu` (options design Q5): [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md). The `ModeSelectPanel` and `SettingsPanelController` shims stay until a scene edit removes them; `GlowPulseText` does nothing but is still placed in Main and TrackSelection. `HideParentTextForChild` is a small scene helper.
- `PhaseLibraryCarousel` (1163 lines) was not split: input, autoplay and orbit math all need most of the class.
- Unfinished-record rings get role None and default speed: [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md).
- History: [SETTINGS_AUDIT.md](../audits/SETTINGS_AUDIT.md), [OPTIONS_MENU_DESIGN.md](../audits/OPTIONS_MENU_DESIGN.md), [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) T3-4/T3-5/T3-12.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
