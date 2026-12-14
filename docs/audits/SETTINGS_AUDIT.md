# SETTINGS_AUDIT — Player-Changeable Surface (2026-11-26)

> **Superseded 2026-11-29.** This is the pre-rework inventory that drove OPTIONS_MENU_DESIGN.md. Since then:
> - One store: `UI/GameSettings.cs` → `settings.json` (versioned, atomic). It holds volumes, Default Groove Style, Preview Beat and publish consent. `control_prefs.json` and `publish_consent.json` are migrated and deleted.
> - The keyboard-vs-mouse scheme setting is **gone**: keyboard & mouse is one hybrid style (last device used wins).
> - Settings and Pause are replaced by the two-pane Options screen (`OptionsMenu` / `OptionsScreen`) plus an in-run Paused modal (Resume / Options / Quit to Main Menu). Run Tutorial is removed.
> - The game mode comes from MainMenu's VERSUS row (`StartIntent`), not ship select.
> - Audio has Master / Music / Effects (ProceduralMixer exposes `MusicVol` / `EffectsVol`). Display has a Window Mode row, and `SessionAspectLock` letterboxes non-default aspects.
>
> Current behaviour is described in ECOSYSTEM.md → **Input Layer** and **Menus & Settings**. The tables below are left as the historical snapshot; §G has a status column.

## Context
Goal: to simplify and merge the game's settings (controls, audio, publishing, save reset). Before designing anything, this lists everything a player can change and how. This document is an inventory only; no code was changed.

Paths are relative to `Assets/Scripts/` unless noted otherwise.

---

## A. Persisted settings (survive a relaunch)
There is no PlayerPrefs anywhere. All persistence is hand-written JSON under `persistentDataPath`.

| Setting | File | Writer | UI | Write style |
|---|---|---|---|---|
| Keyboard vs Mouse scheme (int 0/1) | `control_prefs.json` | `UI/ControlPrefs.cs:31,96` | Settings and Pause, "Keyboard Controls" | .tmp then Delete+Move |
| Publish flight plans (bool) + HasDecided | `GreaterMazeTelemetry/publish_consent.json` | `Telemetry/TelemetryConsent.cs:83` | Settings "Publish", Living Score first-run prompt | Plain write, **twice per choice** |
| Publisher ID/token | `GreaterMazeTelemetry/publisher_identity.json` | `Telemetry/PublisherIdentity.cs:59` | None (not reset) | Plain write |
| Rings (progress) | `RingSessions/ring_{phase}_{motif}.json` | `Utilities/RingSessionStore.cs:41` | Carousel; Reset | Atomic `File.Replace`; Steam Auto-Cloud |

> 2026-12-13: settings now live in `settings.json` (`UI/GameSettings.cs`), which also stores the **Tank Refills** modifier (`tankRefills`, Options → Modifiers).

Tutorial completion, "can skip the sandbox", and where the carousel starts are all **worked out from whether ring files exist**. None of them is stored as a flag.

## B. Session-only choices (lost when you leave the scene or quit)
| Choice | Where | Input |
|---|---|---|
| Ship / vehicle | `UI/PlayerSelect.cs:61`, `Hangar.cs:77` | D-pad L/R, Confirm |
| Groove Style (Auto "Cozy Co-Pilot" / Manual "Groove Commander") | `PlayerSelect.cs:79`; default `Gameplay/Core/NotePlacementMethod.cs:14` | D-pad L/R; **resets to Auto every session** |
| Game mode (Co-op / Elim / Motif competitive) | `Managers/SessionStateCoordinator.cs:51`, `UI/ModeSelectPanel.cs` | 2+ players only, L/R + Confirm |
| Carousel motif/phase pick | `UI/PhaseLibraryCarousel.cs:736` → static `PhaseLibraryStartConfig` | D-pad, Confirm |
| Preview beat toggle | `UI/PreviewBeatToggle.cs:13` | **B** key only, keyboard only, no persistence |
| Player color | prefab `planeIcon.color` | Not a choice |
| Join / rejoin / continue after death | `Managers/TrackSelectionJoinController.cs`, `LocalPlayer.ConfirmFlow.cs:149` | Confirm, hold Confirm 1s, Confirm within 30s |

## C. Menus that exist today
| Menu | Opened by | Options | Scope |
|---|---|---|---|
| **Settings** `UI/SettingsPanelController.cs:70` | Select, F1, O | Publish, Keyboard Controls, Reset All Progress | **Main.unity only** |
| **Pause** `UI/PauseMenuController.cs:27` | Select, P (only while Playing) | Resume, Keyboard Controls (keyboard players only), Run Tutorial, Quit | In-run; soft pause (music keeps playing) |
| **Quit prompt** `UI/QuitPrompt.cs` | Escape tap (everywhere), Pause→Quit | Yes/No | Global |
| **Living Score first-run** `UI/LivingScorePanel.cs:58` | Automatic while `!HasDecided` | Publish / Don't | Separate UI, not ModalMenu |

All except the Living Score prompt are vertical lists in `UI/ModalMenu.cs`, with no sliders or toggles.

## D. Things players cannot change (gaps a settings screen usually covers)
- **Audio volume:** none. Both mixers have `m_ExposedParameters: []`, and nothing calls `SetFloat` or sets `AudioListener.volume`. The levels are designer-only assets (`Music/Config/AudioMixConfig.cs` drumVolume 0.79, `MotifProfile.drumVolumeMultiplier`, `MidiVoice.SetGainTrim`).
- **Display:** none. Fixed to 1920×1080 exclusive fullscreen; vSync depends on the quality level; no `Screen.*` / `QualitySettings` code.
- **Controls:** no rebinding, invert, sensitivity or deadzone setting (deadzone 0.20 is fixed in `ShipMusicalProfile.cs:34`). Gamepad remapping is left to Steam Input. The A/B swap on Switch pads is automatic (`Input/PadSemantics.cs`).
- **Language and accessibility:** none.
- **Export (MIDI, album art, WAV/stems/MP3):** editor-only, in the Ring Session Manager. `UI/RingAudioExporter.cs` compiles into player builds but is never used there.

## E. Back, leave and quit: many different gestures
| Gesture | Effect |
|---|---|
| Escape tap | Quit prompt (`GlobalEscapeQuitListener.cs`) |
| East, one step at a time (ship select) | Ready → groove → vehicle → leave; 1.5s hold when 2+ players |
| Hold East 1.5s, nobody joined | Back to Main |
| Hold East 3s, in tutorial | That player leaves ("Quitting") |
| Hold East 3s, in a run | Give up → Main |
| Hold South | Skip the Control Sandbox (only once a ring is saved) |
| Commit with nothing carried | Skip one narration line |

## F. Debug and dev surfaces
- `UI/AudioBalanceDebugPanel.cs` opens with **D** (there is no F2 key, so the memory note is wrong). It is compiled only in the editor and in DEVELOPMENT_BUILD, and **is live in tester dev builds**.
- `PhaseLibrary.unity` is in the build list but nothing loads it.
- `TelemetryConfig` has dev toggles (bypassConsentForTesting, allowInsecureHttp).

## G. Inconsistencies (input for the design)
| # | Issue (2026-11-26) | Status 2026-11-29 |
|---|---|---|
| 1 | **Settings and Pause share the Select button but have different contents.** | Done: one Options screen; Paused = Resume / Options / Quit. |
| 2 | **Settings exists only in Main.** | Done: Options opens everywhere (DATA stays Main-only by design). |
| 3 | **Settings always shows "Keyboard Controls"**, even with no keyboard player. | Done: the scheme setting was removed (hybrid KBM). |
| 4 | **Groove Style resets every session.** | Done: Default Groove Style is saved; ship select writes it back. |
| 5 | **Consent is written twice and not atomically.** | Done: one atomic write into `settings.json` (`TelemetryConsent.Decide`). |
| 6 | **Reset leaves cloud and identity data behind.** | Partly: Reset offers to forget the publisher identity while publishing (Q1). Steam Cloud deletion timing not re-checked. |
| 7 | **Preview beat is a hidden keyboard toggle** (B). | Done: Options → Audio → Preview Beat (shown while the carousel is engaged); B still works. |
| 8 | **Stale comments** in `ControlPrefs.cs` / `TelemetryConsent.cs`. | Done: `ControlPrefs.cs` is now `Input/KbmScheme.cs`; comments fixed. |

## H. Consolidation directions to weigh (not decisions)
- **One preferences store.** A single `settings.json` (versioned, atomic) holding scheme, publish, groove-style default, and any new audio/display values. It could be added to the Steam Cloud pattern so preferences follow the player across machines.
- **One Options menu, reachable from Main, Pause and TrackSelection**, with context-specific extras (Run Tutorial and Quit only in a run).
- **Audio:** at minimum Master / Music / Effects sliders. This needs exposed mixer params and a slider row type in ModalMenu, since ModalMenu currently has only buttons.
- **Controls section:** show keyboard or mouse only when a keyboard is present; a read-only control reference for the gamepad.
- **Groove Style:** save the last choice per device, or move it into Settings as a default.
- **Data section:** Publish + Reset together; decide whether Reset also rotates the publisher identity.

---

