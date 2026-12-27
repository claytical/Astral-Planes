# Tutorial: control sandbox & narrated tutorial

## Purpose
Teaches a new player in two steps: a **control sandbox** (drive, boost, carve on an empty field) and a **narrated tutorial** over the first real motif (carve → star → poke → catch → place → ring → record), then through the interstitial maze to the first exit. The narration only listens to gameplay events; gameplay never waits on it, except the next motif waiting out the outro line.

## Owning code
| File | Responsibility |
|---|---|
| `Tutorial/ControlSandboxDirector.cs`, `ControlSandboxConfig.cs` | The sandbox lesson; copy in `Resources/Tutorial/ControlSandbox.json` |
| `Tutorial/NarratedTutorialController.cs`, `NarratedTutorialScript.cs` | Narration stages from `Resources/Tutorial/NarratedTutorial.json`; `IsRunning`, `OutroActive`, static `Completed` |
| `Tutorial/TutorialEvents.cs` | Static gameplay events (no-ops with zero subscribers) |
| `Tutorial/TutorialPromptView.cs` | Lower-third text; `ExpandTokens` |
| `Tutorial/TutorialHighlightRing.cs` | Callout rings |
| `Tutorial/ControlLabels.cs` | Per-device Place label for `{button}` |
| `Tutorial/ControlTutorialHighlight.cs` + 7 partials (`.Bindings`, `.ButtonVisuals`, `.Feedback3D`, `.Label`, `.PressAnyGuide`, `.TutorialSequence`, `.Visibility`) | Gamepad (`Prefabs/UI/Control Scheme.prefab`) and KBM (`Resources/UI/Control Scheme KBM.prefab`) diagrams |
| `Managers/ControlTutorialDirector.cs` (+ `.AbortHold.cs`) | Panels: join prompt, press-any on TrackFinished, sandbox diagram, per-player minis, hold-to-skip/abort bar, rejoin slot |

## Flow
1. **Main:** START (CONTINUE once any ring is saved). Both go to TrackSelection.
2. **Join screen:** "Press any button to join" and a mini control diagram per player. When everyone is ready, `GameFlowManager.BeginGameAfterTutorial` sets `RunControlSandbox` for a first solo run (tutorial not done) or **any** multiplayer session, raises `GameFlowManager.SandboxActive`, and loads GeneratedTrack.
3. **Control sandbox** (`SceneFlowCoordinator.RunControlSandboxThenFirstMotif`): lower-third narration with the Drift and Charge diagrams (`ControlTutorialDirector.BeginSandboxPanel`, pinned centred; each fades in `panelDelaySeconds` after its line, and both stay up until the input is detected), then a dust lesson with role-coloured patches. No Star, no transport. Returning players hold South to skip. Tanks are topped up, a wrap-up line plays, leftover dust dissolves, and the resolved first motif **grows in place** around the ships (no interstitial); only then is `SandboxActive` cleared. Holding East leaves for that player only; the full abort to the join screen (`AbortTutorialSession`) happens only when nobody would remain.
4. **Narrated tutorial:** auto-created on every GeneratedTrack load; waits for `SandboxActive` to clear, runs only on phase 0 (Simple Loops, whose one motif is now Platform Zero; destroys itself otherwise), after `IntroRecordHidden`. Gameplay raises `TutorialEvents`, the controller latches them, and the stage is derived from the latches, so narration never lags. Gates: carve, tentacle, star armed, poke, burst, catch, place, ring, record filled / accessible / collected, interstitial maze ready, portal approached, portal entered. A stage with no lines is silent (panel hidden until its gate fires); `fadeLastLine` fades the last line after `holdSeconds`. Interruptions: discovery escaped, note discarded, out of energy (the tutorial motif rescues the ship at 0 energy). `cueLineIndex` turns a line into a Now!/Here! loop synced to the release window; `linesAuto` is the Auto-placement copy.
5. **Tokens:** `{s}` (plural) and `{button}` (per-device Place label) expand in `TutorialPromptView.ExpandTokens`.
6. **Record zooms are tutorial-only:** the only record zoom outside the collect close-up is the narration's own spotlight (stage `spotlightLine` / `spotlightEndLine` / `spotlightBeatSeconds` → `Records.BeginNarrationSpotlight`), currently just the `01_welcome` beat: the camera zooms in as the first line fades in, holds `spotlightBeatSeconds`, and pulls back with the line still up; the next line shows once the camera is home. Recorded rings never zoom (removed 2026-12-09, including `09_record`'s spotlight).
7. **Finish:** collecting the record hides the narration, which resumes in the interstitial maze ([path-choice.md](path-choice.md)). Coming near an exit cuts straight to the portal line, dropping whatever maze line was up. Taking the exit starts the outro: that line stays up for `holdSeconds` while everything else fades to black (`SceneFlowCoordinator.BeginNarrationFade`, sorted under the panel); the next motif waits on `OutroActive`. The line stays over the black until it lifts on the new maze (`NarrationFadeUp`), then fades over `outroFadeSeconds`. Then the controller raises `NarratedTutorialController.Completed` (Steam `tutorial_completed`) and destroys itself. Competitive motif mode has no interstitial, so it finishes on the record. The saved ring marks the tutorial done, so later solo sessions skip the sandbox and phase-0 narration.

## Config & tuning
| Knob | Where |
|---|---|
| Sandbox panel present/dock, practice gates, role dust patches, skip hold, pacing (`panelDelaySeconds` 1) | `Resources/Config/Tutorial/Gameplay/ControlSandboxConfig.asset` |
| Sandbox copy | `Resources/Tutorial/ControlSandbox.json` |
| Narration copy, gates, spotlight lines, cue lines, Auto variants, `outroFadeSeconds` 1 | `Resources/Tutorial/NarratedTutorial.json` |
| Diagram label/button animation | `ControlTutorialHighlight` components (23 knobs, tutorial-only) |

## Open items
- Tutorial timing issues predate the complexity branch and are tracked separately (12-08 playtest).
- Narration is implemented twice (Narrated vs. Sandbox); a shared `NarrationRunner` is proposed (complexity T2-8).
- Main.unity still has an inactive "Start Text" object that nothing activates.
- History: [LEGIBILITY_AUDIT.md](../audits/LEGIBILITY_AUDIT.md).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
