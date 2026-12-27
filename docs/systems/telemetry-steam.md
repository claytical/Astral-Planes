# Telemetry & Steam

## Purpose
Two separate observers that never change gameplay. **Maze telemetry** records each run's path through phases and motifs and the exact musical solution of each completed motif (for a future public "greater maze" visualization), and uploads it only with consent. **Steam** initializes Steamworks, reports the progression funnel as stats, and hosts native Steam Input.

## Owning code
| File | Responsibility |
|---|---|
| `Telemetry/MazeTelemetryRecorder.cs` | Lazily wires to session events; builds `MazeRunRecord`s |
| `Telemetry/TelemetryModels.cs` | `MazeRunRecord`, `MotifVisit`, `MotifTransition`, `MotifSolution` |
| `Telemetry/MazeTelemetryStore.cs` | One JSON file per run in `SaveIO.TelemetryDir` (`persistentDataPath/GreaterMazeTelemetry/`), never overwritten |
| `Telemetry/TelemetryConsent.cs` | Opt-in, stored in `settings.json`; `TelemetryConsent.Decide()` |
| `Telemetry/MazeTelemetryUploader.cs`, `TelemetryUploadQueue.cs` | Flight Plan API upload; offline retry |
| `Telemetry/FlightPlanPayloadBuilder.cs`, `MotifSolutionCanonicalizer.cs`, `FlightPlanResponseModels.cs` | Payload shaping |
| `Telemetry/PublisherIdentity.cs` | Anonymous, withdrawable publisher id (no Steam or machine identity) |
| `Telemetry/TelemetryConfig.cs` | Endpoint, testing switches, phase GUID → phase number map |
| `Managers/SteamAppIds.cs` | App ids (`FullGame`, `Demo`; `Current` follows the `ASTRAL_DEMO` define) and `SteamStore.OpenFullGameStorePage` |
| `Managers/SteamManager.cs` | Steamworks init (prefab also hosts the recorder and `SteamInputManager`) |
| `Managers/SteamStatsManager.cs` (+ `.Hooks.cs`), `SteamStatNames.cs`, `SteamStatsExclusionList.cs` | Progression funnel stats; dev accounts excluded |
| `Managers/SteamInputManager.cs` | Native Steam Input (see [input.md](input.md)) |

## Maze telemetry wiring
Polled lazily in `Update()` because `GameFlowManager`, `SessionState` and the `PhaseTransitionManager` aren't guaranteed at `Awake()`:
| Event | Recorder does |
|---|---|
| `SessionStateCoordinator.GameStateChanged` | `Playing` → new run (GUID, UTC start); `GameOver` → write (`Completed`); any other transition mid-run (quit) → write (`QuitEarly`) |
| `PhaseTransitionManager.OnMotifChanged(old, new)` | Append a `MotifVisit`; if a prior visit exists, a `MotifTransition` edge |
| `GameFlowManager.OnMotifCompleted` | Build a `MotifSolution` from each track's `GetPersistentLoopNotes()` + `IsBinFilled()` |

The `PhaseTransitionManager` is new every run, so the recorder resets its wiring on each `Playing` transition. The run's first `OnMotifChanged` can fire before the recorder subscribes; `HandleMotifCompleted` backfills the missing first visit.

**Solution capture is deliberately narrow:** per voice, role, voice index, committed notes (step, MIDI note, duration, velocity) and bin fill. Untouched voices are skipped. Movement, carving, failed placements, time, energy and collisions are never read. Voices are sorted by (role, voice) and notes by (step, note) so equal solutions serialize identically.

**Upload queue.** Each finished run waits as a file. An accepted run moves to `Sent/`; one that can never be accepted (unreadable, refused, or with an unmapped phase) moves to `Rejected/` so it can't block retries. Demo runs send their build number with `-demo` on the end.

## Steam
- **Demo build:** the `ASTRAL_DEMO` scripting define switches the app id, adds the Wishlist title row and tags telemetry.
- **Releasing:** `Tools/Astral Planes/Steam Release` (`Assets/Editor/SteamReleaseWindow.cs`, logic in `SteamReleaseBuilder.cs`), demo only for now:
  1. **Build** sets the version, builds Windows, Mac (universal) and Linux to `Builds/Steam/`, and replaces the folders in `ContentBuilder/content/demo/` only if every selected platform succeeds. `release.json` there records version and commit (not uploaded).
  2. Test the builds, then **Upload to Steam** runs steamcmd in Terminal with `scripts/astralplanes/app_build_demo.vdf`.
  3. Set the build live on the partner site.
- **No space in the executable name:** the tool builds to `AstralPlanes.exe`, and Unity names `AstralPlanes_Data` after it. Never take the space out of `productName` instead: it is part of the save path.
- Stats are wired the same lazy way, once per process (only first-time milestones), named in `SteamStatNames`: `gameplay_started`, `first_commit_completed`, `tutorial_completed`, `motif_1`–`motif_3` started / completed, `natural_run_end_reached`, `motifs_completed_lifetime`.
- Ring saves sync through Steam Auto-Cloud (see [menus-settings-saves.md](menus-settings-saves.md)).

## Config & tuning
- `Resources/Config/Platform/Meta/TelemetryConfig.asset` (the only copy). `phaseIdMapping` must list every phase in the Phase Library: a run that visits an unlisted phase is refused.
- `Settings/Platform/SteamStatsExclusionList.asset`.
- Consent: Options → DATA, or the Living Score first-run prompt.

## Open items
- **Likely bug: most runs can't publish.** `phaseIdMapping` still lists the older phase set. Of the current library it knows only Get to Work (as 1); Simple Loops, Phase One and New World are missing, so any run through them is refused (`unknown_phase_id`) and moved to `Rejected/`. The numbers have to match the server's.
- A ready-to-collect time field for record recovery is proposed.
- Steam Input configs and partner-site setup are pending.

---
Last verified against code: 2026-12-27 (d06ec808 + working tree).
