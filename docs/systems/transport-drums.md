# Transport & drums

## Purpose
`DrumTrack` is the single DSP time authority. It plays the drum loop on two scheduled decks, advances the loop anchor at every boundary, fires the step and boundary events every other system keys off, and chooses drum clips from how hard the players are carving. `TransportClock` is the one way to ask "which step / bar / loop position is it at DSP time t".

## Owning code
| File | Responsibility |
|---|---|
| `Music/DrumTrack.cs` | Fields, events (`OnStepChanged`, `OnLoopBoundary`), `ManualStart`, `BeginMotifTransport`, `WaitForNextLoopBoundary`, `SetBinCount`, star spawn request, discovery-node registry, grid forwarders |
| `Music/DrumTrack.Transport.cs` | DSP tick, boundary catch-up, deck swap (`TickDeckSwap`), `Clock`, `TryGetBeatClock`, `TryGetNextBaseStepDsp`, leader multiplier |
| `Music/DrumTrack.MotifApplication.cs` | `MotifApplyMode`, `MotifDelta`, `SetMotifBeatSequence`, `ApplyMotif`, deferred timing commit, seamless handoff (`CanContinueInto`, `PrepareContinuousHandoff`, `BeginOrContinueMotifTransport`) |
| `Music/DrumTrack.BeatIntensity.cs` | `EvaluateAndScheduleClip`: carve energy → intensity axes → nearest tagged clip |
| `Music/DrumTrack.BassDrop.cs` | Bass note → heaviest clip held `bassDropHoldLoops`; shockwave when audible |
| `Music/DrumTrack.BinFillPolling.cs` | `ClipPollMode.BinFill`: re-evaluate the clip whenever a bin fills |
| `Music/DrumClock.cs` | The drum clip is the loop clock: bar / step seconds from the playing clip's real length (whole-number ratio to the authored bar). Shared with the carousel preview (`RingPlaybackPlan`) |
| `Music/TransportClock.cs` | Read-only struct: `AnchorDsp`, `LeaderLoopSec`, `LeaderSteps`, `StepsPerBar`, plus step/bar/position helpers |
| `Music/DrumTrackGridMapper.cs` | World ↔ grid mapping, play-area lock, spawn-grid sizing (no timing dependency) |
| `Dust/CarveEnergyAccumulator.cs` | Leaky, weighted pool of recent vehicle carves (decay applied lazily) |
| `Music/Motif/IntensityClipTag.cs` | Per-clip `depth01` / `breadth01` / `pressure01`, `maxConsecutiveLoopSeconds`, `requiresFullCoverage` |
| `Utilities/SessionAspectLock.cs` | Letterbox / pillarbox box the grid is sized into |

## Lifecycle
1. **`ManualStart`** at run setup prepares the decks. The intro and maze build are drum-silent.
2. **`BeginMotifTransport(who)`** hard-(re)starts on the motif's entry clip so step 0 lands now, dropping any armed swap or crossfade. `SceneFlowCoordinator` calls it at the session's first motif and at each motif start once the maze and star are ready. `BeginOrContinueMotifTransport` skips the restart after a seamless handoff.
3. **Per frame (`DrumTrack.Transport.cs`):** compute the step from the clock; fire `OnStepChanged(step, leaderSteps)` on change. At a boundary, advance the anchor by the leader loop, bump `_boundarySerial`, fire `OnLoopBoundary`. A catch-up loop handles hitches.
4. **Clip swaps** are scheduled on the inactive deck at a bar (`PlayScheduled` / `SetScheduledEndTime`), then finalized in `TickDeckSwap`. Pending BPM or step-count changes commit only once the swap is audible.
5. **Motif change:** `SetMotifBeatSequence(motif, MotifApplyMode, who)` → `ApplyMotif`. `Immediate` swaps now (forced to `NextBoundary` if a timing change would hit a running transport), `NextBoundary` stages it, `Restart` stops both decks and restarts on the entry clip. `MotifDelta` (changed, steps/BPM changed, old values) is computed once.
6. **Seamless handoff:** if the next motif has the same BPM and steps (`CanContinueInto`), `PrepareContinuousHandoff` records the playing clip's intensity tag; `ApplyMotif` then arms the new motif's nearest intensity clip instead of an entry loop and the transport keeps running.

## Data flow
**Events**
| Event | Consumers |
|---|---|
| `OnStepChanged(step, leaderSteps)` | `InstrumentTrackCompositionSpawner`, ring travel-dot launch, `Collectable` ghost pulse, Star swim, `CarryoverLoopPlayer`, `InterstitialScoreAnimator` |
| `OnLoopBoundary` | `TrackNode` expiry, `PhaseStar`, `HarmonyDirector`, `SoloVoice`, `LoopCollapseController`, `TrackExpansionController`, `Wisp`, `NoteAscensionDirector`, `InstrumentTrackController` |

Use `WaitForNextLoopBoundary(abort)` in coroutines: it unsubscribes in a `finally`, so a stopped coroutine can't leak its handler. The vehicle and the NoteVisualizer playhead poll the clock instead of subscribing.

**The clip is the clock (DrumClock)**
The decks loop natively (`AudioSource.loop`), so the grid must come from the audio or the two drift apart every loop. `DrumTrack.GetStepSeconds()` / `GetBarSeconds()` take the playing clip's exact length (`samples / frequency`, kept in `_clockClipSec`, which is set wherever the audible clip changes: `BeginMotifTransport`, deck swap, restart, watchdog). BPM × `stepsPerLoop` only picks the whole-number ratio: a clip shorter than the bar loops N times under it, a longer one spans N bars. Before the first clip plays, the authored 60/bpm/4 is used. `EffectiveLoopLengthSec` = step × leader steps; note lengths (`InstrumentTrack.TicksToSeconds`), the ring's saved `StepDurationSec`, and the carousel preview (step from the motif's entry clip) all use the same basis.

**TransportClock rules**
- Get it from `DrumTrack.Clock`. `AnchorDsp` = start of the current leader loop (falls back to `startDspTime` before the first boundary). `LeaderLoopSec` = the loop boundaries are cut on. `LeaderSteps` = `GetLeaderSteps()`. `StepsPerBar` = the *committed* `totalSteps` (= `BinSize()`).
- During a deferred step-count change, leader steps already use the pending count while the bar uses the committed one, matching the clip still playing.
- Don't re-derive `leaderStartDspTime > 0 ? … : startDspTime` or step lengths by hand; that's where past timing bugs came from.

**Intensity (Flow D)** — carve energy only:
```
loop boundary (or poll, per ClipPollMode) → EvaluateAndScheduleClip()
  gates: no bass drop holding, motif.Audio.driveBeatsFromDensity, entry-loop window elapsed,
         carry latch (first carry/catch, NotifyFirstCollect), intensity tags present
  I = CosmicDustGenerator.GetCarveEnergy01()   (CarveEnergyAccumulator, weighted per role)
  target axes (depth·I, breadth·I, I) → nearest IntensityClipTag → schedule on the inactive deck
```
`requiresFullCoverage` clips (the double-time tier) are skipped unless every allocated bin holds every role (`InstrumentTrackController.HasFullRoleCoverage`).

**Bass drop:** each committed Bass note arms the heaviest-pressure clip at the next bar, held for `bassDropHoldLoops` (refreshed per Bass note). When it becomes audible, `AnnounceBassDropIfAudible` → `CosmicDustGenerator.BeginShockwaveFromCenter` flashes a ring through solid dust in the Bass colour.

**Grid:** grid columns scale with aspect between `minColumns`/`maxColumns` (36 / 80). Narrower than the minimum aspect letterboxes and wider than the maximum pillarboxes through `SessionAspectLock`; `UI/Boundaries.cs` follows the locked box.

## Config & tuning
`Resources/Config/Music/Gameplay/PlayfieldConfig.asset` (gameplay):
| Header | Knobs |
|---|---|
| Grid Sizing | `referenceColumns` 40, `scaleColumnsWithAspect`, `minColumns` 36, `maxColumns` 80, UI padding, `gridPadding` 0.1, `lockPlayAreaAfterInit` |
| Beat Timing | `timingWindowSteps` 4 |

`Resources/Config/Music/Audio/DrumTrackConfig.asset` (drum audio; no gameplay system reads drum intensity):
| Header | Knobs |
|---|---|
| Carve-Driven Intensity | `carveActivityHalfLifeSeconds` 3, `carveActivitySaturation` 12, `bassCarveWeight` 1, `otherCarveWeight` 0.5 (a per-role override on `MusicalRoleProfile` wins when enabled), `intensityPollIntervalSeconds`, `intensitySmoothFactor` |
| Bass Drop | `bassDropEnabled`, `bassDropHoldLoops` 2; Legibility: shockwave speed / flash / whiten |
| Axis Smoothing | `axisSmoothFactor` 0.35, `axisHysteresis` 0.08, `minClipDwellSeconds` 4 |
| Clip Poll Mode | `clipPollMode` (LoopBoundary / BinFill / Continuous), `binFillPollDebounceSeconds` |
| Transitions | `defaultTransitionPhraseLengthLoops` 1, `deckCrossfadeSeconds` 0.15 |

Per motif (`MotifProfile`): BPM, `stepsPerLoop`. Its drums (`MotifAudioProfile`, `<Motif> Audio.asset`): `entryDrumLoops` (the entry clip is also the loop clock, see Tools/Astral Planes/Validate Content Siblings), intensity clip tags, `entryLoopCount`, `driveBeatsFromDensity`, `drumVolumeMultiplier`. Drum mix level: [audio-mix.md](audio-mix.md).

## Debug & tools
- `[DRUM]` logs (handoff, continue, deferred timing). `logBeatSeqGates` on DrumTrack logs which intensity gate blocked a swap.
- `[DRUM] Deferred timing still pending after N loop boundaries` (one-time warning) means a pending tempo/step change never committed.
- Editor-only: if the editor loses focus, `Update` stalls while the DSP clock runs; drums wobble and recover at the next boundary.

## Open items
- The 17 grid forwarders on `DrumTrack` could become a `DrumTrack.Grid` property (declined: ~60 call sites, no behaviour gain).
- History: 2026-09-09 (`50e4e080`) switched the grid from `clipLen / totalSteps` to BPM-only (60/bpm/4) to allow short clips. Any clip that wasn't sample-exact then drifted against the playhead, notes and release gate (New World C78 mp3s +13 ms per loop). Restored the clip clock 2026-12-11 (`DrumClock`), keeping short/long clip ratios.
- History: [COMPLEXITY_AUDIT.md](../audits/COMPLEXITY_AUDIT.md) T2-3 (TransportClock, playtested clean 12-07), T2-4, T3-11.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
