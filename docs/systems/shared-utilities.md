# Shared utilities

## Purpose
Small helpers every system should reuse instead of re-writing. Most of them replaced many inline copies during the 12-07 complexity pass. **Use these before writing a new loop, modulo, fade or line.**

## Helpers
| Helper | File | Use it for |
|---|---|---|
| `GameRefs.Drums / Dust / Phases / Tracks / NoteViz / Harmony / SpawnGrid / Session / RingGlyphs / Vehicles / Players / CurrentMotif` | `Managers/GameRefs.cs` | Reaching the run's scene objects (null outside a run). Not for flow actions |
| `DrumTrack.Clock` → `TransportClock` | `Music/TransportClock.cs` | Any step / bar / loop-position question at a DSP time ([transport-drums.md](transport-drums.md)) |
| `DrumTrack.WaitForNextLoopBoundary(abort)` | `Music/DrumTrack.cs` | Waiting for a boundary in a coroutine (unsubscribes in `finally`) |
| `MathUtil.PosMod(v, m)` | `Utilities/MathUtil.cs` | Non-negative modulo for steps, bins, cells (returns 0 when m ≤ 0) |
| `ColorExt.WithAlpha`, `LerpRgbKeepAlpha` | `Utilities/ColorExt.cs` | Instead of `new Color(c.r, c.g, c.b, a)` |
| `Tween.Run(seconds, step, unscaled, alive)`, `Tween.Alpha(CanvasGroup, …)` | `Utilities/Tween.cs` | The "elapsed += dt; Lerp; yield" loop |
| `LineRendererFactory.Create(parent, name, useWorldSpace, …)` | `Utilities/LineRendererFactory.cs` | Every runtime LineRenderer (contours, petals, dots, tentacles, orbit lines) |
| `SharedMaterials.SpriteDefault` | `Utilities/SharedMaterials.cs` | Fallback material for runtime renderers |
| `SaveIO.WriteAtomic(path, contents)`, `SaveIO.TelemetryDir` | `Utilities/SaveIO.cs` | Any save file (writes `.tmp`, then swaps) |
| `BurstRequest.For(noteSet)` | `Music/BurstRequest.cs` | Building a collectable burst with defaults |
| `LoopNote` | `Music/LoopNote.cs` | One loop note (tuple-compatible) |
| `LoopPattern.RemapVelocity` | `Utilities/LoopPattern.cs` | Role velocity remap; loop cache (bin / local step) |
| `DustGridMath.Dirs4`, `FillDisk`; `HexGrid.Directions` | `Dust/DustGridMath.cs` | Neighbour tables and disks; never declare another direction table |
| `DustReachability` | `Dust/DustReachability.cs` | Clearance-aware 0-1 BFS (allocation-free after warm-up) |
| `DustOpenPocket` | `Dust/DustOpenPocket.cs` | How roomy an open pocket is, in ship footprints; the nearest roomy one |
| `ClaimedFootprint` | `Dust/ClaimedFootprint.cs` | Diffing a moving reservation into `DustClaimManager` |
| `BoundaryEdge` | `Managers/BoundaryEdge.cs` | Screen-edge geometry and wall-pass / road-pull helpers |
| `GameplayFrame` | `Utilities/GameplayFrame.cs` | The unzoomed gameplay view rectangle |
| `SessionAspectLock` | `Utilities/SessionAspectLock.cs` | The session's letterbox / pillarbox box |
| `SessionGenome.For(scope)` | `Utilities/SessionGenome.cs` | Deterministic per-session `System.Random` |
| `MidiVoice` | `Utilities/MidiVoice.cs` | Playing MIDI ([audio-mix.md](audio-mix.md)) |
| `Explode`, `VisualFeedbackUtility`, `UnityObjectExtensions` | `Utilities/` | Burst FX; feedback helpers; Unity-null helpers |
| `InkDot`, `CollectableParticles`, `Explosion` | `Effects/` | Note dot sprites; particle tint; explosion |

## Conventions
- **Logging:** guard with `if (GameFlowManager.VerboseLogging) Debug.Log($"…")`. The flag is checked before the string is built; a helper would build every string even with logging off.
- **Coroutines that subscribe to events** must unsubscribe in `try/finally`.
- **Dust animations:** budgeted rewrite on intermediate frames, unbudgeted on the last ([dust-grid.md](dust-grid.md)).
- **New `.cs` files** need a `.meta`; Unity creates it on first open. Commit it then.
- **New `DustImprint`** must set `hiddenRole`, or the dust gets a darkened Bass tint (the `MusicalRole` default).
- **Player-facing text** says "Star", never "PhaseStar".
- **In-world tells, not UI overlays:** no pips/bars/counters; use shimmer, translucent shapes, glow.
- **Editor menus** go under `Tools/Astral Planes/`.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
