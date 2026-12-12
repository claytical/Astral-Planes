# ScriptableObject Audit: Gameplay vs Presentation (2026-12-09)

**Goal:** every ScriptableObject field is sorted by what it changes. Values that change play sit apart from values that only change how the game looks or sounds. A balance pass should only need the gameplay assets, and a look pass should only need the presentation assets.

**Status:** the nine config splits in §2 and the dead-field removal in §5 were merged to main on 2026-12-09 (8d90ade6) after a clean Unity import. The content SO splits in §4 (MotifAudioProfile, MusicalRolePresentation) are on branch `content-so-split`. Each split is its own commit. Values were copied verbatim from the old YAML, and a parity script checked every moved key. All of it compiles with msbuild. **Not playtested yet** (see §6).

Conventions: paths are relative to `Assets/`. Each single-asset config lives in `Resources/Config/<System>/<Gameplay|Visual|Audio|Meta>/` (§8) and is loaded with the same `OrDefault(assigned, context)` pattern as PhaseStarConfig. The consuming component also has an optional serialized field, but it is left empty, so no prefab or scene needed rewiring.

---

## 0. Buckets and rules

| Tag | Meaning | Example |
|---|---|---|
| **G** | Gameplay: changes the simulation (physics, collision, timing windows, energy, spawn counts, damage, maze layout, which notes exist). Scripted waits that hold up play are tagged **G (pacing)**. | `blastRadius`, `regrowDelaySeconds`, `timingWindowSteps` |
| **L** | Legibility: in code it is only visual or audio, but players use it to read game state. | release cue ring, bomb telegraph, dust core/haze, road kind colours |
| **V** | Visual presentation | tentacle width, fuel bar wobble, tint diffusion |
| **A** | Audio presentation | pickup tick clips, occupied-step accent, drum clip choice |
| **M** | Meta, editor, debug or telemetry | `logEnergyBreakdown`, telemetry URL |

**Rule 1: shared fields stay gameplay.** If a field changes the simulation at all, it stays in the gameplay SO even when it also drives visuals. Its tooltip ends with **"(Also drives the look.)"**. No code was untangled to split such fields.

**Rule 2: legibility lives with presentation, flagged.** In every presentation SO, the `Legibility: …` headers come first, then `Visual: …`, then `Audio: …`. A tuning pass that changes what players can read should check the Legibility headers.

---

## 1. All ScriptableObject types

| Type | Assets | Loaded by | Verdict | Action |
|---|---|---|---|---|
| VehicleConfig | 1 | `Vehicle.vehicleConfig` (8 fleet prefabs) | was mixed (45 G / 30 L / 19 V / 2 A) | **split** → VehicleLookConfig |
| **VehicleLookConfig** *(new)* | 1 | `Vehicle.Look`, VehicleReleaseCue, UI/Fuel | L/V/A | new |
| ShipMusicalProfile | 8 | `Vehicle.profile` | G (5 L soul fields moved out) | **soul fields** → VehicleLookConfig (§4) |
| CollectableTuning | 1 | `Collectable.tuning` (Note.prefab) | was mixed (22 G / 20 L / 33 V) | **split** → CollectableLookConfig |
| **CollectableLookConfig** *(new)* | 1 | `Collectable.Look`, CollectableParticles | L/V | new |
| PhaseStarConfig | 1 | 5 star components | was mixed (59 G / 15 L / 42 V) | **split** → PhaseStarLookConfig |
| **PhaseStarLookConfig** *(new)* | 1 | PhaseStar, Visuals2D, Motion2D (swim accents), DustAffect | L/V | new |
| **NoteVisualizerLookConfig** *(new 12-10)* | 1 | NoteVisualizer (wave, layout, record departure), VisualNoteMarker, NoteTether, NoteAscensionDirector | L/V | new ([NOTE_VISUALIZER_AUDIT.md](NOTE_VISUALIZER_AUDIT.md)) |
| PhaseStarBehaviorProfile | 3 | `MotifProfile.starBehavior` | G (+1 V `ejectionPrefab`, +1 L `readyRotSpeedMul`) | deferred (§4) |
| CosmicDustGeneratorConfig | 1 | `CosmicDustGenerator.config` | was mixed (~30 G / 16 L / 14 V) | **split** → CosmicDustLookConfig |
| **CosmicDustLookConfig** *(new)* | 1 | `CosmicDustGenerator.LookCfg`, InstrumentTrackController (void scale), Wisp | L/V | new |
| WispConfig | 1 | Wisp.prefab | G (wisp motion/spawn) | 4 maze-pulse fields → CosmicDustLookConfig |
| PathExitConfig | 1 | `GameFlowManager.PathExitConfig` | was mixed | **split** → PathExitLookConfig |
| **PathExitLookConfig** *(new)* | 1 | PathExitParticleBuilder, PathExitPortal, 2 coordinators | L/V | new |
| DiscoveryTrackNodeConfig | 1 | Discovery.prefab | was 6 G / 7 V | **split** → DiscoveryNodeLookConfig |
| **DiscoveryNodeLookConfig** *(new)* | 1 | DiscoveryTrackNodeCharacterVis, DiscoveryTrackNode (outline) | V | new |
| DiscoveryTrackNodeLocomotionProfile | 5 | `MusicalRoleProfile.mineNodeLocomotionProfile` | pure G | keep |
| SuperNodeTrackNodeConfig | 1 | Idea.prefab + static Default | G (3 V face/wobble moved out) | **face/wobble** → DiscoveryNodeLookConfig (§4) |
| DrumTrackConfig | 1 | `DrumTrack.config` | was ~11 G grid/timing + 16 A + 4 L/V | **split** → PlayfieldConfig (reverse: gameplay moved out) |
| **PlayfieldConfig** *(new)* | 1 | `DrumTrack.Playfield`, DrumTrackGridMapper, 2 editor reports | G | new |
| RingGlyphConfig | 4 | applicator, carousel, preview, solar display | ~95 V / 17 L / 4 A / 12 G / ~9 G (pacing) | knock physics → RecordKnockConfig (reverse) |
| **RecordKnockConfig** *(new)* | 1 | MotifRingGlyphApplicator.Knock/SpinOff | G | new |
| AudioMixConfig | 1 | static `Instance` | all A | now also holds pickup SFX |
| ~~InstrumentTrackControllerConfig~~ | 0 | — | was all A | **merged** into AudioMixConfig, type deleted |
| InstrumentTrackConfig | 1 | InstrumentTrack.prefab | pure G | keep |
| MotifProfile | 24 | PhaseLibrary | was mixed (~27 G / ~15 A / 2 M) | **split** → MotifAudioProfile (§4) |
| **MotifAudioProfile** *(new)* | 24 (one per motif, `<Motif> Audio.asset`) | `MotifProfile.Audio` | A | new |
| RiffAsset | 166 | RoleMotifNoteSetConfig | G content (A rides along; velocity even changes note speed) | keep |
| RoleMotifNoteSetConfig | 167 | MotifProfile | pure G | keep |
| ChordProgressionProfile | 29 | MotifProfile, HarmonyDirector | G+A content | keep |
| MusicalRoleProfile | 36 | `LoadAll` + note sets | was mixed (~24 G / ~6 A / ~4 L/V) | **split** → MusicalRolePresentation (§4) |
| **MusicalRolePresentation** *(new)* | 36 (one per instrument, `<Instrument> Presentation.asset`) | `MusicalRoleProfile.Presentation` | L/V/A | new |
| MusicalRoleMovementProfile | 4 | MusicalRoleProfile | pure G | keep |
| MazePatternConfig | 45 | `MotifProfile.mazePattern` | pure G (83) | keep |
| TrapDifficultyTable | 1 | static `Instance` | G + editor-only M | keep |
| PhaseLibrary | 1 | PhaseTransitionManager, carousel | G structure + M ids | keep |
| ControlSandboxConfig | 1 | static `LoadOrDefault` | mostly G, 2 L, 1 V, all in one director | keep (not worth splitting) |
| NarratedTutorialScript | 0 (JSON) | `CreateInstance` + `FromJsonOverwrite` | L content | keep (a JSON container, not a tuning SO) |
| TelemetryConfig | 1 | MazeTelemetryUploader | all M | keep |
| SteamStatsExclusionList | 1 | SteamStatsManager | all M | keep |
| PathExitParticleBuilder | — | — | **not an SO** (static class of consts) | — |

---

## 2. What moved where

| From (stays) | To | What moved | Left behind, tagged "(Also drives the look.)" |
|---|---|---|---|
| VehicleConfig | **VehicleLookConfig** | Release cue ring/disc + lookahead + energy cue (L); ring-phase ghost alpha (L); placement resonance (L); drain feedback (L); fuel status tells (L); fuel bar status pulses (L); status glow, cue sorting, tether hull scale (V); fuel bar change FX and drain heaviness (V); occupied-step velocity/octave accent (A). **49 fields** | `manualReleaseArmAheadSteps/MinSeconds` (also sizes ring/tether windows), `plowFadeSeconds`, `recoveryReturnSeconds`, `spawnRestPocketFadeSeconds` |
| CollectableTuning | **CollectableLookConfig** | `noteContrast`, `trapShell`, `absorbVfx` (whole structs; carry physics is off); `arrivalFlight` saturation/bloom; `noteTrail` glow/drift (not the bounce impulse); `idlePulse` alpha; `bomb` countdown, telegraph, flash, implosion. **55 fields** | `idlePulse.pulseSpeed/pulseScale` and `notePlayPulse` (they scale the root, so the pickup collider breathes), `bomb.blastRadius`, `depositTiming` |
| PhaseStarConfig | **PhaseStarLookConfig** | Charge display, disarmed/not-ready/sleeping tells, `colorTransitionTime`, bud count/highlight (L); body spin/tilt, angle smoothing, siphon, flow, tentacle line look, shimmer, `vineFollowSharpness`, bud look (V); swim tendril accents: per-role `contractAmount`, beat flick, trail, lean (V). **53 fields** | tentacle grow/retract, `dissolveDuration`, `drainBuildupSeconds`, `boreFadeSeconds`, `vineMeander*` and `vineRootSlackCells` (change route length, so zap timing), `contractSeconds`, `curiousRadiusCells` |
| CosmicDustGeneratorConfig (+ WispConfig) | **CosmicDustLookConfig** | Core/haze (L); hardness grain (L); maze/filler/inert tints and hidden-role preview (L); footprint, hex grow-in, void visual scale, zap fade/scale-out, tint diffusion (V); wisp maze rainbow pulse (V). **29 + 4 fields** | `cellClearanceWorld`, `voidDustGrowInSeconds`, `voidRingRippleFraction`, `dustTimings` (its `clearFadeOutSeconds` is the vehicle carve fade, which sets how long a cell stays Clearing) |
| PathExitConfig | **PathExitLookConfig** | The 4 `RoadLook` kinds (L); road texture, vibration, capture FX, `shrinkStartProgress`, open/swallow/entry-close seconds (V). `RoadLook`, `RoadPalette` and `RoadPattern` moved with them. **20 fields** | `leftRightExitInset`, `roadInnerLength`, `sealFadeSeconds`, `closeSeconds`, `dissolveSeconds` |
| DiscoveryTrackNodeConfig | **DiscoveryNodeLookConfig** | Rhythm outline sprite + 6 character-animation fields (sprite pivots only). **7 fields** | — |
| DrumTrackConfig → drum audio | **PlayfieldConfig** (gameplay) | Grid sizing (10) + `timingWindowSteps`. **11 fields** | — (DrumTrackConfig keeps the bass-drop shockwave under a Legibility header) |
| RingGlyphConfig → presentation | **RecordKnockConfig** (gameplay) | Knock slide/bounce/spin/rest, plus the 3D rock (it gates rest, so the exit). **14 fields** | `knockImpactFlashSpeedCells` stays on RingGlyphConfig (V) |
| InstrumentTrackControllerConfig | **AudioMixConfig** | Pickup tick clips, volume, pitch jitter. **7 fields**; old type and asset deleted | — |

**Migration notes**
- `inertBlockTint` was still serialized under its old name `solidDustTint`. The new asset writes it as `inertBlockTint`, and `[FormerlySerializedAs("solidDustTint")]` is kept.
- PhaseStar's per-role `contractAmount` moved from `swim.roles[]` to `PhaseStarLookConfig.swim.roles[]`, with the same roles in the same order.
- Collectable sub-structs that were split keep their field names under the same parent name (`Look.bomb.warningColor`, `Look.noteTrail.trailIdleAlpha`). New look-only classes: `ArrivalFlightLookParams`, `NoteTrailLookParams`, `IdlePulseLookParams`, `BombLookParams`. `NoteContrastParams`, `TrapShellParams` and `AbsorbVfxParams` moved whole.
- Unity keeps stale keys until it reserializes, so moved keys were also cut from the old assets by hand. The scenes and prefabs that pointed at the deleted InstrumentTrackControllerConfig still hold a dangling `config:` line on InstrumentTrackController. It is harmless and Unity drops it on the next save.

---

## 3. Field classification (types that were not split)

Readers were confirmed by grep, not guessed from names. The fields that moved are in §2.

**MotifProfile (24).**
- G: `keyRootMidi` (+A), `bpm` (+A), `stepsPerLoop`, `nodesPerStar`, `starBehavior`, `mazePattern`, `roleGeoConfigs[]`, `fillerPlacement`, `genericFillRatio01`, both chord progressions (+A), `roleNoteConfigs`, all trap fields.
- A: `entryDrumLoops` (the clip is also the transport clock), `intensityClipTags[]`, `drumVolumeMultiplier` (0.27–2.0 per motif), `entryLoopCount`, `resetFirstCarryOnStart`, `bridgeSamples`, `bridgeSampleVolume`, `quantizeBridgeSampleToBeat`, `driveBeatsFromDensity`.
- A/G?: `phraseLengthLoopsOverride` (delays the drum deck swap).
- M: `motifId` (also seeds the trap ledger RNG), `displayName`.

**MusicalRoleProfile (36).**
- G: `role`, `carveResistance01`, `drainResistance01`, locomotion and movement refs, `evasionCells`, every `collectable*` motion field, `collectableCatchRadiusMul`, bomb multipliers, `configSelectionMode`.
- G+A: `lowestNote`/`highestNote` (register → pitch → landing row), `sameRootAcrossBins`.
- A: `midiPreset`, `volumeMultiplier`, `min/maxVelocity`, `overrideDrumIntensity`/`drumCarveWeight` (drum energy only; no asset turns it on).
- L+V: `dustColors.baseColor` (role identity), `dustColors.shadowColor`, `chordVoiceColors`.
- V: `baseAlpha`, `collectableVisualScaleMul`.

**ShipMusicalProfile (8).**
- G: movement, impact damage, fuel, plow and instability fields.
- A: `hitVelocityMultiplier` (pickup MIDI velocity, not damage).
- L (moved to VehicleLookConfig, §4): `soulMinScale`, `soulMaxScale`, `soulScaleLerpSpeed`, `soulAlphaMin`, `soulAlphaMax`.
- M: `shipName`, `description` (no reader; designer note).

**PhaseStarBehaviorProfile (3).** All G except `ejectionPrefab` (V) and `readyRotSpeedMul` (L, ready tell).

**SuperNodeTrackNodeConfig (1).**
- All G. `faceTurnRate`, `wobbleDeg` and `wobbleHzRange` (V) moved to DiscoveryNodeLookConfig once the rotation moved to a child sprite pivot (§4).
- `dustFadeSeconds` is G+V.

**DrumTrackConfig (after split).**
- A: carve-driven intensity, axis smoothing, clip poll mode, bass drop, transitions. No gameplay system reads drum intensity; only the record glow does.
- L: bass-drop shockwave (enabled, speed, flash).
- V: shockwave whiten.

**RingGlyphConfig (4, after split).**
- V: layout, fill/contour, carousel highlight, draw-in, rotation, note pulse, travel dot, tether, background, exit tilt/horizon, ring-complete flare, scatter, bloom, dock drift, record beat glow.
- L: placeholder colours and next-up ring, `directionMatchRatioThreshold`, break vs denial shakes, `dockLungePlayerRadius`, `dockLeanTowardPlayerShare`.
- A: launch/impact SFX.
- G (pacing), read by coordinators: `spinOffDuration`, `rollOffDuration`, `recordHoldDuration`, `collectTumbleBeats`, `wholeHoldBeats`, `dockHoldDuration`.
- G+V: `fitPaddingFraction` (sets the world size of the solid ring collider).

**WispConfig (1, after split).** All G: seek/steer, wander, spawn bands.

**ControlSandboxConfig (1).** G gates and pacing (`driftPracticeSeconds`, `chargePracticeSeconds`, `inputThreshold`, patch size, `skipHoldSeconds`), plus 2 L (`introDelaySeconds`, `stuckHintSeconds`) and 1 V (`panelFadeInSeconds`). They are all read in one coroutine, so it is left whole.

**TrapDifficultyTable (1).** G: `targetCostPerNote`, `maxSingleCost`, `displacementWeight`, `min/targetEnclosedSides`. M: tier `name`, `loadMax`, `severityMax`, `fallbackTolerance` (editor grading and logs only).

**Pure G, nothing to split:**
- MazePatternConfig
- InstrumentTrackConfig
- MusicalRoleMovementProfile (only 2 fields are actually serialized on its 4 assets; the rest run on class defaults)
- DiscoveryTrackNodeLocomotionProfile
- RiffAsset
- RoleMotifNoteSetConfig
- ChordProgressionProfile
- PhaseLibrary

**Pure M:** TelemetryConfig, SteamStatsExclusionList.

---

## 4. Content SOs

These are per-content assets (one per motif or instrument), so each split adds a **sibling asset** next to the original, linked by a field. Siblings sit in the same folder with a suffix, so they are easy to find. Loaders use typed `LoadAll<T>`, so the siblings never get picked up as motifs or roles.

**Done (branch `content-so-split`):**
- **MotifProfile → MotifAudioProfile** (24 siblings, `<Motif> Audio.asset`, linked from `MotifProfile.audio`).
  - Moved: `entryDrumLoops`, `intensityClipTags`, `drumVolumeMultiplier`, `entryLoopCount`, `resetFirstCarryOnStart`, `driveBeatsFromDensity`, `bridgeSamples`, `bridgeSampleVolume`, `quantizeBridgeSampleToBeat`.
  - Readers use `motif.Audio.X`. `Audio` is never null: with no asset linked it returns a silent stand-in (no loops, class defaults).
  - **Transport clock:** the entry loop's clip length is also the loop clock. `MotifProfile.OnValidate` checks every clip on the linked audio asset against `bpm × stepsPerLoop` (`MotifAudioProfile.ValidateClipsAgainst`). Editing the audio asset alone doesn't trigger that check, so run **Tools/Astral Planes/Validate Content Siblings** after swapping clips.
  - Stays on MotifProfile: `bpm`, `stepsPerLoop`, `keyRootMidi` and `phraseLengthLoopsOverride` (they set timing for play, not just sound).
- **MusicalRoleProfile → MusicalRolePresentation** (36 siblings, `<Instrument> Presentation.asset`, linked from `MusicalRoleProfile.presentation`).
  - Moved: Legibility `dustColors`, `baseAlpha`, `chordVoiceColors`; Visual `collectableVisualScaleMul`; Audio `midiPreset`, `volumeMultiplier`, `minVelocity`, `maxVelocity`.
  - Readers use `profile.Presentation.X`. The colour helpers (`GetBaseColor`, `GetColorForVoice`, `GetRandomVoiceColor`) stayed on MusicalRoleProfile and read through it, so most colour readers didn't change.
  - `Presentation` is never null: with no asset linked it logs one error and returns a **magenta** stand-in, so a missing link is obvious in play.
  - Stays on MusicalRoleProfile: carve/drain resistance, locomotion and movement refs, `evasionCells`, every collectable motion field, `collectableCatchRadiusMul`, bomb multipliers, `lowestNote`/`highestNote`, chord-voice selection, drum carve weight.
  - **Correction to the earlier design:** option (b), per-role gameplay assets, assumed gameplay values were identical within a role. They aren't. Carve resistance varies by instrument in every role (Groove: 0.55–0.85), and one Bass, one Lead and one Harmony instrument have their own collectable home radius/pull. Flattening them would change play, so the split is per instrument (option a).
- **New tools:** Tools/Astral Planes/**Validate Content Siblings** (missing links + clip/phrase check) and **Create Missing Content Siblings** (makes an empty sibling next to each unlinked motif/instrument). A new motif or instrument made from the Create menu needs its sibling: make it with the second tool, then fill it in.

- **ShipMusicalProfile soul fields → VehicleLookConfig** (`Legibility: soul sprite` header). All 8 ships had identical values, so they moved into the one shared look config instead of 8 per-ship siblings. Readers: `Vehicle.NoteTrailVisuals` and `Vehicle` (initial scale) now read `Look.soul*`. If a ship ever needs its own soul look, add a per-ship override then.

- **SuperNode face/wobble → DiscoveryNodeLookConfig** (`Visual: SuperNode`, fields `superNodeFaceTurnRate`, `superNodeWobbleDeg`, `superNodeWobbleHzRange`).
  - `Idea.prefab`: the SpriteRenderer and the particle blast child moved onto a new `Sprite Pivot` child. `SuperNodeTrackNode.ApplyVisualRotation` turns only that child; the root (Rigidbody, colliders) never rotates.
  - **Gameplay change (user's choice):** the solid dust collider was a 0.5 × 0.8 diamond that turned to face travel. It is now a **circle, radius 0.25**: the same 0.5 width across the path in every direction, without the 0.4 nose. The catch trigger (circle r 0.5) is unchanged.

**Still deferred:**
- **PhaseStarBehaviorProfile.** `ejectionPrefab` and `readyRotSpeedMul` differ per star type. Leave them unless a star-look-per-type SO is wanted.

---

## 5. Dead and inert fields

**Removed in this pass** (grepped for every reader first):
- `MusicalRoleProfile.maxEnergyUnits`: never read; every role cell is 1 unit. Stripped from 36 assets.
- `MotifProfile.beatIntroCount`: only clamped in OnValidate. Stripped from 24 assets.

**Still there, flagged:**
- `DiscoveryTrackNodeConfig.exhaustEnergyFraction`: `RunSkimPaint` reads it, but both `PaintDustExhaust` calls are commented out, so it has no effect. Removing it means deleting RunSkimPaint too.
- `ShipMusicalProfileLoader`: loads `Resources/ShipProfiles`, which doesn't exist, and `ConfigureTracksFromShips` ignores the list (SceneFlowCoordinator.cs:365).
- `ShipMusicalProfile.description`: no runtime reader. Kept as a designer note.
- `CollectableLookConfig.idlePulse.minAlpha/maxAlpha`: unused while `noteContrast.solidBody` is on (it is). `coreSizeMul` and part of `moteCountMul` do nothing while `showCoreMotes` is off.
- `MazePatternConfig.discoveryNavigation`: the 5 multipliers are ignored unless `preset == Custom`.
- `Riff.id`, `RoleMotifNoteSetConfig.id`, `Chord.label`: written by tools, never read at runtime.
- Same value on every asset (read, but never varied):
  - MotifProfile: `phraseLengthLoopsOverride` (0), `resetFirstCarryOnStart` (0), `quantizeBridgeSampleToBeat` (1), `driveBeatsFromDensity` (1).
  - MusicalRoleProfile: `overrideDrumIntensity` (off).
- **Correction to the field survey:** `PhaseStarConfig.shimmerEnabled` looked unused but is read through a private property in PhaseStarDustAffect. It moved to PhaseStarLookConfig and still works.

---

## 6. Verification and playtest checklist

**Done:**
- A parity script compared every moved key in the new assets against `c4987b82` (the pre-split commit): 0 mismatches, 0 moved keys left in the old assets, and `m_Script` GUIDs match the new `.cs.meta` files.
- For each split, the set of fields removed from the old class equals the set added to the new one.
- msbuild compiles Assembly-CSharp and Assembly-CSharp-Editor with no errors after each commit.

**Needs Unity (open the project, let it import the 8 new scripts/assets, then play Phase One / Platform Zero):**
- [ ] No `[…LookConfig] no config assigned and none at Resources/…` errors in the console.
- [ ] Manual release: approach ring contracts, disc pulses on window open, energy cue on the tether.
- [ ] Fuel bar swell/squeeze/shake; low-fuel pulse on ship glow and bar; void refuel shimmer.
- [ ] Notes: ink rim, solid body, trail glow while carried, absorb flash, grey arrival flight, then bloom on landing.
- [ ] Bomb: countdown swell, warning colour, telegraph ring + footprint overlay, flash and implosion.
- [ ] Star: charge fill, disarmed dim, not-ready shake, sleeping desaturation, tentacle look and shimmer, buds and tutorial bud highlight, tendril pull-in on strokes.
- [ ] Dust: core/haze, hardness grain, maze/filler/inert tints, hidden-role preview, zap fade, tint diffusion, gravity void scale.
- [ ] Path exits: new vs visited road looks, vibration, capture swell, shrink on carry-out, entry road close.
- [ ] Wisp consume rainbow pulse.
- [ ] Discovery node wobble/spin; Rhythm outline sprite.
- [ ] Record knock: slide, bounces, spin, rock settles, then exit.
- [ ] Pickup ticks still play.
- [ ] Grid column count unchanged at 16:9 and ultrawide; carousel and tutorial scenes still size the grid.

**Content split (branch `content-so-split`):**
- [ ] Tools/Astral Planes/Validate Content Siblings reports 0 problems (any clip/phrase warnings it prints were already true before the split).
- [ ] No magenta dust, notes or tracks anywhere (magenta = an instrument with no presentation linked).
- [ ] Drums: entry loop, intensity changes, per-motif drum level, first-carry hold, all as before; the loop doesn't drift.
- [ ] Wisp bridge sample plays (and lands on the beat) going into a motif.
- [ ] Each role's instrument sound, loudness and colour match before; ByVoice chord voices (e.g. Opalite Rhythm) keep their per-voice colours.
- [ ] Carousel preview and the D-key audio balance panel still play and save drum level and role gain.
- [x] Soul sprite (FloTilla, Tumble) still grows and brightens as a note becomes placeable, then fades out. (Playtested 12-09.)
- [ ] SuperNode: sprite faces its heading and wobbles as before; it slides along dust walls and fits the same gaps; catching it still works; the particle blast fires from its nose.

---

## 7. Adding a new knob

1. Does it change physics, collision, a timer the game waits on, energy, damage, spawn counts or placement? → the gameplay SO. If it also drives visuals, end the tooltip with "(Also drives the look.)".
2. Otherwise, can a player read game state from it? → the matching `*LookConfig`, under a `Legibility: …` header.
3. Otherwise → a `Visual: …` or `Audio: …` header on the look config (audio routing and SFX go to AudioMixConfig).
4. Per motif or per instrument rather than global? Same test, but the look/sound side goes on the sibling: MotifAudioProfile or MusicalRolePresentation.

---

## 8. Where config assets live

Single-asset configs (one asset for the whole game) sit in `Resources/Config/<System>/<Kind>/`. The system folder uses the same name as the asset's Create-menu category (Astral Planes/<System>/…), so the menu, the Tool Suite and the disk agree. The kind is the asset's bucket: **Gameplay** (G), **Visual** (L/V), **Audio** (A) or **Meta** (M).

| System | Gameplay | Visual | Audio | Meta |
|---|---|---|---|---|
| Ship | DefaultVehicleConfig | VehicleLookConfig | | |
| Collectables | CollectableTuning | CollectableLookConfig | | |
| Phase & Star | PhaseStarConfig | PhaseStarLookConfig | | |
| Discovery Nodes | DiscoveryTrackNodeConfig, SuperNodeTrackNodeConfig, 5 × `<Role> Discovery Profile` | DiscoveryNodeLookConfig | | |
| Dust & Maze | CosmicDustGeneratorConfig, WispConfig, TrapDifficultyTable | CosmicDustLookConfig | | |
| Path Exit | PathExitConfig | PathExitLookConfig | | |
| Rings & Records | RecordKnockConfig | In Game Ring Glyph, Final Rings, RingGlyph Canvas, RingGlyph Canvas Not Selected | | |
| Music | PlayfieldConfig, InstrumentTrackConfig | NoteVisualizerLookConfig (12-10) | AudioMixConfig, DrumTrackConfig | |
| Tutorial | ControlSandboxConfig | | | |
| Platform | | | | TelemetryConfig |

- **Moved 2026-12-09** with their `.meta` files, so GUIDs (and every prefab/scene link) are unchanged. Every `Resources.Load` path (the `ResourcesPath` constants) was updated and checked against the files.
- **Content stays where it was:** per-ship, per-motif, per-instrument and per-maze assets live under `Resources/Profiles/…` and `Resources/Mazes/`, with their siblings next to them. Riff content (`RiffAsset`s and their source MIDI) lives in `Resources/Riffs/` (moved out of `Config/` on 2026-12-09).
- **Moving a config later:** a `git mv` of the asset and its `.meta` keeps links; then grep for its `"Config/<Name>"` load path and `Resources/Config/<Name>` mentions in tooltips and docs.
- **Tool Suite** (`Tools/Astral Planes/Tool Suite`): groups follow the order above, and "Create New…" opens in the matching folder (`DefaultFolderByTypeName`).
