# Config Audit — Designer Legibility (2026-11-17)

**Goal:** a designer can answer "where do I tune X?" without reading code. This doc is the map. It also records where the same concept is split across several assets, and ranks the merges that would fix that.

**Status:** Tiers 1–3 were implemented 2026-11-17/18 and compile; the prefabs were checked in Unity, but nothing has been playtested yet. Remaining items are the smaller T3 notes in §3.

**2026-12-09:** presentation fields were split out of the mixed configs into `*LookConfig` assets, plus PlayfieldConfig and RecordKnockConfig ([SO_GAMEPLAY_PRESENTATION_AUDIT.md](SO_GAMEPLAY_PRESENTATION_AUDIT.md)). §1 and §2 below are updated to match. The tier history in §5 describes the layout as it was at the time.

Conventions: asset paths are relative to `Assets/`. "Inspector header" is the bold `[Header]` group you'll see when you select the asset. All config types are created from **Create → Astral Planes → …**.

---

## 1. "Where do I tune…?"

### Ship feel & fuel
| Knob family | Where | Inspector header |
|---|---|---|
| Speed, accel, boost, drag, coasting, mass | `Resources/Profiles/Vehicles/<Ship>.asset` (ShipMusicalProfile, **per ship**) | Movement / Coast-Stop / Physics |
| Impact damage curve | same | Impact |
| Fuel tank, burn rate, boost spool-up | same | Fuel Tradeoffs |
| Plow footprint & carving feel | same | Plow — Footprint / Carving Feel |
| Soul sprite fade (timing pulse copy of the ship art) | `Resources/Config/Ship/Visual/VehicleLookConfig.asset` (**all ships**) | Legibility: soul sprite (`soulAlphaMin/Max`) |
| Angular-velocity safety cap, input timeout | `Resources/Config/Ship/Gameplay/DefaultVehicleConfig.asset` (VehicleConfig, **all ships**) | Physics Safety / Input |
| Low-fuel & void-refuel colors, Hz, threshold (ship glow **and** fuel bar) | `Resources/Config/Ship/Visual/VehicleLookConfig.asset` | Legibility: fuel status tells |
| Fuel **bar UI** (swell, squeeze, shake, tints, status pulses) | VehicleLookConfig | Visual: fuel bar ×2, Legibility: fuel bar status pulses |
| Recovery (out of bounds / stuck in void) | DefaultVehicleConfig | Recovery |
| Turbulence through a dormant star | DefaultVehicleConfig | Turbulence |

### Note carry & manual release
| Knob family | Where | Inspector header |
|---|---|---|
| Queue size, arm window, grace, auto-commit | DefaultVehicleConfig | Manual Note Release |
| Ring-break impact speed | DefaultVehicleConfig | Manual Note Release |
| Ghost alpha while phasing through a ring | VehicleLookConfig | Legibility: ring phase-through |
| **Release cue: approach ring + open-window disc** (size, opacity, pulse, thickness, draw order) | VehicleLookConfig | Legibility: release cue (draw order: Visual: ship) |
| How early the approach ring appears | VehicleLookConfig | Legibility: release cue (`releaseApproachLookaheadSeconds`) |
| Tether start point on hull | VehicleLookConfig | Visual: ship (`tetherHullRadiusScale`) |
| Occupied-step release accent (velocity, octave) | VehicleLookConfig | Audio: occupied-step release |
| Tether look (sag, noise, shimmer, widths, drip) | `Prefabs/Effects/Collection/Tether Effect.prefab` → NoteTether (single prefab, tooltipped; *T3-3*) | — |

### Dust & maze
| Knob family | Where |
|---|---|
| Collision clearance, regrow delays and veto, None-dust resistance | `Resources/Config/Dust & Maze/Gameplay/CosmicDustGeneratorConfig.asset` |
| Dust look: core/haze, hardness grain, maze/filler/inert tints, hidden-role preview, footprint, zap fade, tint diffusion | `Resources/Config/Dust & Maze/Visual/CosmicDustLookConfig.asset` |
| Gravity void: ring width, spread speed, dust grow-in, ripple | CosmicDustGeneratorConfig → Gravity Void *(T3-2)*; visual scale on CosmicDustLookConfig; the ship side (probe radius, refuel, eject) is on DefaultVehicleConfig |
| Dust grow/clear/fade animation timing | CosmicDustGeneratorConfig → Cell Animation Timing *(T2-1)* |
| Per-role dust resistance, energy, regrowth, bomb | `Resources/Profiles/Musical Roles/<Role>/<Instrument>.asset` (MusicalRoleProfile) |
| Per-instrument colour, note size, soundfont preset, gain, velocity range | `…/<Instrument> Presentation.asset` (MusicalRolePresentation) |
| Maze layout per pattern + star navigation per maze | `Resources/Mazes/<Pattern>.asset` (MazePatternConfig) |
| Filler floor per pattern (overrides a lower motif `genericFillRatio01`) | MazePatternConfig `minGenericFillRatio01` |
| Role territory size, harvest floor, growth order | CosmicDustGeneratorConfig → Role Territory (`densityShareFloor01`, `harvestCellsPerNote`, `growLargestBudgetFirst`, `logTerritoryComparison`); per motif `roleGeoConfigs` / exact-count |
| Wisps | `Resources/Config/Dust & Maze/Gameplay/WispConfig.asset`; the maze rainbow pulse on consume is on CosmicDustLookConfig |

### Music
| Knob family | Where |
|---|---|
| A level: BPM, key, maze, chords, riffs, trap | `Resources/Profiles/Motifs/**/<Motif>.asset` (MotifProfile) |
| A level's drums, drum level, bridge sample | `…/<Motif> Audio.asset` (MotifAudioProfile) |
| Per-role riff, discovery-node expiry, ascend loops for a motif | RoleMotifNoteSetConfig assets referenced by the motif |
| Grid sizing (columns, UI bands, aspect), pickup timing window | `Resources/Config/Music/Gameplay/PlayfieldConfig.asset` |
| Carve→drum intensity, bass drop, clip swapping | `Resources/Config/Music/Audio/DrumTrackConfig.asset` |
| Double-time drum tier (only when every allocated bin holds every instrument) | MotifAudioProfile → Intensity Clip Tags → `requiresFullCoverage` on an authored double-time clip (same BPM/length) |
| Mix bus per role, drum level | `Resources/Config/Music/Audio/AudioMixConfig.asset` (layered with `MotifAudioProfile.drumVolumeMultiplier` and `MusicalRolePresentation.volumeMultiplier`) |
| Ascension default, loop multiplier | `Resources/Config/Music/Gameplay/InstrumentTrackConfig.asset` |
| Pickup ticks | AudioMixConfig → SFX: Collection (InstrumentTrackControllerConfig removed 2026-12-09) |

### Phase star, discovery nodes, collectables
| Knob family | Where |
|---|---|
| Star personality (how it moves before capture), drift speed, keep-clear, spawn bias | `Resources/Profiles/Star Behavior/*.asset` (PhaseStarBehaviorProfile: `personality` + its "Only for …" block) |
| Which personalities a motif's Stars draw | `MotifProfile.starPersonalities` (weighted; empty = `starBehavior`) |
| Star speed, keep-clear, ejection prefab (**per star type**) | PhaseStarBehaviorProfile (above) |
| Star charge timing, motion, targeting, tentacle/vine cadence and routing (**all stars**) | `Resources/Config/Phase & Star/Gameplay/PhaseStarConfig.asset`, sections 1–5 *(T3-1)* |
| Star look: charge display, disarmed/sleep tells, tentacle line, shimmer, idle tendrils, swim tendril accents (**all stars**) | `Resources/Config/Phase & Star/Visual/PhaseStarLookConfig.asset` |
| Discovery node motion, strength, stun, knockback per role | `Resources/Config/Discovery Nodes/Gameplay/<Role> Discovery Profile.asset` (Bass, Harmony, Lead, Groove, Rhythm; each instrument's `MusicalRoleProfile.mineNodeLocomotionProfile` points at its role's asset) |
| Discovery node territory hold (Bass), Lead dodge | `Resources/Profiles/Movement Archetypes/<Role> Movement.asset` → "Discovery Node" headers (`territoryAffinityWeight`, `dodge*`) |
| Discovery node evasion radius | `MusicalRoleProfile.evasionCells` (per instrument) |
| Discovery node per-maze scaling (speed / flee / turn / commit / evasion) | `MazePatternConfig` → Discovery Navigation (`Auto` = preset per pattern in `DiscoveryNavigationParams.ResolveFor`; set Custom to author) |
| Discovery node hit damage / knockback base | `ShipMusicalProfile` damage curve (`impactSpeedCap`, `min/maxImpactDamage`, …); knockback × LocomotionProfile `knockbackScale` |
| Discovery node expiry blast, dust drag | `Resources/Config/Discovery Nodes/Gameplay/DiscoveryTrackNodeConfig.asset` (Expiry / In Dust) *(T2-2)* |
| Discovery node spin/wobble, Rhythm outline sprite | `Resources/Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig.asset` |
| SuperNode motion, lifetime (26 knobs) | `Resources/Config/Discovery Nodes/Gameplay/SuperNodeTrackNodeConfig.asset` *(T2-3)* |
| SuperNode face turn, wobble | `Resources/Config/Discovery Nodes/Visual/DiscoveryNodeLookConfig.asset` → Visual: SuperNode (2026-12-09) |
| Collectable motion/deposit/pulses/bomb damage (shared) | `Resources/Config/Collectables/Gameplay/CollectableTuning.asset` |
| Collectable look: contrast/body, trap shell, absorb VFX, carried-trail glow, arrival grey, bomb telegraph | `Resources/Config/Collectables/Visual/CollectableLookConfig.asset` |
| How often a note checks whether ships can still reach it (its only dust clearing besides the spawn flight) | CollectableTuning → Dust Collision (`escapeCheckSeconds`) |
| Collectable motion per role | MusicalRoleProfile + `Resources/Profiles/Movement Archetypes/*.asset` |

### Rings, records, path exits, platform
| Knob family | Where |
|---|---|
| Ring glyph layout/alpha/draw-in/shake (4 contexts) | `Resources/Config/{RingGlyph Canvas, RingGlyph Canvas Not Selected, Final Rings, In Game Ring Glyph}.asset` |
| Record knock (slide, bounce, spin, rock, rest) | `Resources/Config/Rings & Records/Gameplay/RecordKnockConfig.asset` |
| Carousel tilt/spin/spacing | `PhaseLibraryCarousel` component ⚠ |
| Path exits: placement, trigger, pull/spit, transition waits, phase-in delay, bridge fallback hold | `Resources/Config/Path Exit/Gameplay/PathExitConfig.asset` (7. Timing) |
| Path exit road looks (4 kinds), texture, vibration, capture FX | `Resources/Config/Path Exit/Visual/PathExitLookConfig.asset` |
| Control sandbox: panel present/dock, practice gates, role dust patches, skip hold | `Resources/Config/Tutorial/Gameplay/ControlSandboxConfig.asset` (dialogue: `Resources/Tutorial/ControlSandbox.json`) |
| Competitive points per note, discovery multiplier | GameFlowManager in `Main.unity` → Competitive Mode |
| Phase/chapter order | `Resources/Phase Library.asset` |
| Telemetry | `Resources/Config/Platform/Meta/TelemetryConfig.asset` (the only copy now) |
| Steam stats exclusion list | `Settings/Platform/SteamStatsExclusionList.asset` (moved from `Audio/`) |

### In-world visual tells: where each one's look is set
| Tell | Opacity / color / size set in | Kind |
|---|---|---|
| Release approach ring (outline closing on hull) | VehicleLookConfig → Legibility: release cue | ✅ config |
| Release open-window disc (filled pulsing disc on note anchor) | VehicleLookConfig → Legibility: release cue (`releaseDiscAlphaMin/Max`) | ✅ config |
| Status glow (low fuel / void refuel) | VehicleLookConfig → Legibility: fuel status tells | ✅ config |
| Placement resonance tint on hull | VehicleLookConfig → Legibility: placement resonance | ✅ config |
| Ring phase-through ghost | VehicleLookConfig (`ringPhaseGhostAlpha`) | ✅ config |
| Soul sprite pulse | VehicleLookConfig → Legibility: soul sprite (all ships; was per ship, identical on all 8); only FloTilla and Tumble assign a soul sprite | ✅ config |
| Bass-drop shockwave | DrumTrackConfig → Legibility: bass-drop shockwave | ✅ config |
| Energy Cue (circle riding the tether) | VehicleLookConfig → Legibility: release cue (`energyCueAlpha`); color/sprite still on `Prefabs/Effects/Energy Cue.prefab` | ✅ config |
| Carried-note pulse on tether | CollectableLookConfig → Legibility: carried-note trail (`trailIdleAlpha`, `trailReadyAlpha`, `trailAlphaLerp`) | ✅ config |
| Tether line | `Tether Effect.prefab` → NoteTether | single prefab *(T3-3)* |

---

## 2. Config inventory (34 types, after the 2026-12-09 splits)

| Type | Assets | Menu (Astral Planes/…) | Purpose |
|---|---|---|---|
| ShipMusicalProfile | 8 | Ship/Ship Musical Profile (per ship) | Per-ship movement, impact, fuel, plow |
| VehicleConfig | 1 | Ship/Vehicle Config (all ships) | Shared ship rules: release windows, recovery, void, energy, carve pressure |
| VehicleLookConfig | 1 | Ship/Vehicle Look Config (all ships) | Release cue, fuel tells, fuel bar FX, resonance, soul sprite (2026-12-09) |
| MotifProfile | 24 | Music/Motif/Motif Profile | One level: tempo, maze, chords, riffs, stars, traps |
| MotifAudioProfile | 24 (`<Motif> Audio`, linked from MotifProfile.audio) | Music/Motif/Motif Audio Profile | One level's drum loops, intensity tags, drum level, bridge sample (2026-12-09) |
| RiffAsset | 123 | Music/Motif/Riff Asset | One authored riff |
| RoleMotifNoteSetConfig | 124 | Music/Motif/Role Motif NoteSet Config | Role + riff + node expiry + ascend loops |
| ChordProgressionProfile | 29 | Music/Motif/Chord Progression Profile | Chord sequence |
| MusicalRoleProfile | 36 (loaded via `LoadAll`) | Music/Roles/Musical Role Profile | Per-instrument dust resistance, collectable motion, MIDI range, bomb |
| MusicalRolePresentation | 36 (`<Instrument> Presentation`, linked from MusicalRoleProfile.presentation) | Music/Roles/Musical Role Presentation | Per-instrument colours, note scale, preset, gain, velocities (2026-12-09) |
| MusicalRoleMovementProfile | 4 | Music/Roles/Musical Role Movement Profile | Collectable orbit/dart/launch |
| AudioMixConfig | 1 (Resources load) | Music/Tracks & Mix/Audio Mix Config | Mixer bus per role, drum level |
| DrumTrackConfig | 1 | Music/Tracks & Mix/Drum Track Config | Grid, intensity, bass drop, clip polling |
| InstrumentTrackConfig | 1 | Music/Tracks & Mix/Instrument Track Config | Ascension, root shift, loop multiplier |
| ~~InstrumentTrackControllerConfig~~ | 0 | — | removed 2026-12-09; pickup SFX are on AudioMixConfig |
| PlayfieldConfig | 1 | Music/Tracks & Mix/Playfield Config | Grid sizing + pickup timing window (from DrumTrackConfig, 2026-12-09) |
| CosmicDustGeneratorConfig | 1 | Dust & Maze/Cosmic Dust Generator Config | Dust lifecycle + cell animation timing |
| CosmicDustLookConfig | 1 | Dust & Maze/Cosmic Dust Look Config | Dust look + wisp maze pulse (2026-12-09) |
| MazePatternConfig | 43 | Dust & Maze/Maze Pattern Config | Maze generation + star nav |
| WispConfig | 1 | Dust & Maze/Wisp Config | Wisps |
| PathExitConfig | 1 | Path Exit/Path Exit Config | Exit portals |
| PathExitLookConfig | 1 | Path Exit/Path Exit Look Config | Exit road looks (2026-12-09) |
| ControlSandboxConfig | 1 | Tutorial/Control Sandbox Config | Pre-motif control sandbox |
| PhaseLibrary | 1 | Phase & Star/Phase Chapter Library | Phase order |
| PhaseStarBehaviorProfile | 10 | Phase & Star/PhaseStar Behavior Profile | Per-star personality (Wanderer ×3, Curious, Teaser, Skittish, Dancer, Nester, Patroller, Burrower), speed, keep-clear, ejection |
| PhaseStarConfig | 1 | Phase & Star/PhaseStar Config (all stars) | Shared star charge, motion, targeting, tentacles |
| PhaseStarLookConfig | 1 | Phase & Star/PhaseStar Look Config (all stars) | Shared star look (2026-12-09) |
| DiscoveryTrackNodeLocomotionProfile | 5 | Discovery Nodes/Locomotion Profile (per role) | Node motion, strength, stun, knockback |
| DiscoveryTrackNodeConfig | 1 | Discovery Nodes/Discovery Track Node Config | Expiry blast, in-dust drag |
| DiscoveryNodeLookConfig | 1 | Discovery Nodes/Discovery Node Look Config | Rhythm sprite, character animation (2026-12-09) |
| SuperNodeTrackNodeConfig | 1 | Discovery Nodes/SuperNode Config | SuperNode motion, lifetime |
| CollectableTuning | 1 | Collectables/Collectable Tuning | Shared collectable behavior |
| CollectableLookConfig | 1 | Collectables/Collectable Look Config | Shared note look (2026-12-09) |
| InGameRingGlyphConfig / PlaybackRingGlyphConfig (base RingGlyphConfig) | 1 / 3 | Rings & Records/In-Game · Playback Ring Glyph Config | Ring glyph look: gameplay record vs. carousel/preview/TrackFinished (split 12-09) |
| RecordKnockConfig | 1 | Rings & Records/Record Knock Config | Record knock physics (2026-12-09) |
| TelemetryConfig | 1 | Platform/Telemetry Config | Telemetry endpoint |
| SteamStatsExclusionList | 1 | Platform/Steam Stats Exclusion List | Dev accounts excluded from stats |

`NarratedTutorialScript` also derives ScriptableObject, but it is built from JSON at runtime. It is not a designer config.

---

## 3. One concept, many places

| Concept | Where it is today | Effective rule | Proposed single home |
|---|---|---|---|
| Drum carve weight | DrumTrackConfig `bass/otherCarveWeight` → copied to static `DrumIntensityTuning` → per-role override on MusicalRoleProfile | role override wins if enabled | keep, tooltips now say so |
| Dust animation timing | CosmicDustGeneratorConfig (Spawn, Zap Clear, Cell Animation Timing) | — | ✅ done (T2-1) |
| Dust resistance/energy | MusicalRoleProfile per role; CosmicDustGeneratorConfig `none*` for filler | separate by design | keep; document |
| Collectable motion | CollectableTuning + MusicalRoleProfile + MusicalRoleMovementProfile | layered | T3: move role fields onto the movement profile |
| Collectable bomb | CollectableTuning `blastRadius` × MusicalRoleProfile `bombBlastRadiusMul` | multiply | keep; document |
| Discovery-node expiry | RoleMotifNoteSetConfig `mineNodeExpireAfterLoops` → else LocomotionProfile `expireAfterLoops`; blast radius on DiscoveryTrackNodeConfig | NoteSet wins when > 0 *(tooltips fixed)* | T2-2 |
| Discovery-node tuning | DiscoveryTrackNodeConfig (shared) + LocomotionProfile (per role) + MusicalRoleMovementProfile (category behaviour) + MazePatternConfig DiscoveryNavigationParams (per maze) | layered (`DISCOVERY_NODE_BEHAVIOR.md` §3) | ✅ done (T2-2; maze layer 2026-12-07) |
| Ascend loops | RoleMotifNoteSetConfig `ascendLoops` → else InstrumentTrackConfig `defaultAscendLoops`; NoteAscensionDirector `ascendLoops` is a separate marker default | *(tooltip was wrong, now fixed)* | Done 2026-11-24 (VARIABLE_AUDIT B2): markers keep their own count; the director field is only a fallback |
| Gravity void | CosmicDustGeneratorConfig → Gravity Void (world side) + VehicleConfig (probe, refuel, eject) | split by design, tooltips cross-reference | ✅ done (T3-2) |
| Pickup SFX | InstrumentTrackControllerConfig | odd home | T3: move to AudioMixConfig |
| Ship rules | ShipMusicalProfile (per ship) vs VehicleConfig (shared) | intended split | keep; the rule is "per-ship = feel, shared = rules & tells" |
| Keep-clear radius | PhaseStarBehaviorProfile + MazePatternConfig offset + ShipMusicalProfile (ship's own) | star = profile + maze offset | keep; tooltips now cross-reference |
| Volume | AudioMixConfig × MotifAudioProfile × MusicalRolePresentation | multiply | keep; one table in AudioMixConfig's class doc |
| Phase star | PhaseStarBehaviorProfile (per type) + PhaseStarConfig (shared) + MazePatternConfig StarNavigationParams (per maze) | layered | ✅ done (T3-1) |
| Path-exit timing | PathExitConfig → 7. Timing (GameFlowManager getters forward to it) | — | ✅ done (T2-5) |

---

## 4. Tuning stuck on components (not findable as assets)

| Component | ~Knobs | Covers | Proposed home |
|---|---|---|---|
| CosmicDust (16 partial files) | 35–50 | flower, compression, emission, jiggle | CosmicDustGeneratorConfig "Cell Visuals" |
| PhaseLibraryCarousel | 26 | tilt, spin, spacing | RingGlyphConfig or a new CarouselConfig |
| NoteTether | 18 | sag, noise, shimmer, widths, drip | leave: one prefab, now tooltipped (T3-3) |
| MotifOrbitLineRenderer | 24 | ripple, wobble, pulse | leave: carousel-only, one prefab, already tooltipped |
| ControlTutorialHighlight | 23 | label/button anims | leave (tutorial-only) |
| NoteVisualizer | 7 | playhead, release pulse, trail | leave: one scene object, now tooltipped (T3-3) |

SuperNodeTrackNode and Fuel moved to configs in Tier 2; the carried-note pulse and Energy Cue alphas are now config knobs.

---

## 5. Ranked proposals

### Tier 1: done 2026-11-17 (safe, no gameplay values changed except the cue disc)
- **T1-1** Release cue settings moved from 8 ship prefabs (`VehicleReleaseCue` fields) to `VehicleConfig → Release Cue`, read live every frame. Disc alpha lowered from 0.12–0.30 to **0.05–0.15**; ring alpha keeps the prefab-tuned 0.10–0.75; ring thickness is now a knob. Stale serialized data stripped from the Fleet prefabs.
- **T1-2** Create menu regrouped by design area (Ship / Music / Dust & Maze / Phase & Star / Discovery Nodes / Collectables / Rings & Records / Path Exit / Game Mode / Platform). Only the attribute changed.
- **T1-3** Tooltips added to ~45 undocumented fields in VehicleConfig, ShipMusicalProfile, MusicalRoleProfile, MotifProfile, DrumTrackConfig and InstrumentTrackControllerConfig. Overlap tooltips now give the order of precedence. Two tooltips were **wrong** and are fixed: ascend-loop fallback, node-expiry precedence.
- **T1-4** Deleted `Settings/TelemetryConfig.asset`. It was an unreferenced duplicate with `bypassConsentForTesting` and insecure HTTP on, so someone could easily have edited the wrong one.
- **T1-5** Moved SteamStatsExclusionList out of `Assets/Audio/` to `Assets/Settings/Platform/`. The GUID was kept, so `Main.unity` still references it.

### Tier 2: done 2026-11-17 (values copied from scene/prefab/asset YAML, so behavior is unchanged except where noted)
- **T2-1** DustVisualTimingSettings folded into CosmicDustGeneratorConfig → "Cell Animation Timing" (`dustTimings`). Old type, asset and the GeneratedTrack scene field removed; the stale `zapRegrowDelaySeconds` key dropped from the asset.
- **T2-2** DustInteractorConfig and CharacterVisConfig merged into DiscoveryTrackNodeConfig (headers "In Dust" and "Character Animation"). `Discovery.prefab` re-pointed; the old types and assets deleted.
- **T2-3** New `SuperNodeTrackNodeConfig` asset (`Resources/Config/`) holds SuperNodeTrackNode's 29 knobs, now with tooltips. `Idea.prefab` references it; a missing assignment logs an error and uses defaults.
- **T2-4** Fuel bar knobs moved to VehicleConfig → "Fuel Bar (HUD)" (3 headers). The bar now shares the ship glow's low-fuel threshold, color and Hz, and the void-refuel color. **Visible change:** the bar's refuel tint goes from (0.85, 1, 1) to the glow's (0.75, 0.95, 1). PlayerStats hands the vehicle's config to Fuel; before that, Fuel loads `Resources/Config/Ship/Gameplay/DefaultVehicleConfig`.
- **T2-5** `vehiclePhaseInDelaySeconds` (1.2) and `motifBridgeHoldSeconds` (2, the scene value) moved to PathExitConfig → 7. Timing.
- **T2-6** Carried-note pulse alpha is on CollectableTuning → Note Trail. `energyCueAlpha` on VehicleConfig → Release Cue drives the Energy Cue sprite (default 1 = previous look).
- **Also:** CompetitiveScoringConfig deleted; `pointsPerNote` / `discoveryMultiplier` are fields on GameFlowManager → Competitive Mode (Main.unity: 1, 2). 61 unreferenced RoleMotifNoteSetConfigs and 81 RiffAssets deleted (21 unused outright, 60 used only by those note sets).

### Tier 3: structural
- **T3-1 ✅ done 2026-11-17.** New `Resources/Config/Phase & Star/Gameplay/PhaseStarConfig.asset` holds the 70 shared settings from PhaseStar, PhaseStarVisuals2D, PhaseStarMotion2D, PhaseStarCravingNavigator and PhaseStarDustAffect, in sections 1. Charge & Shards, 2. Look, 3. Motion, 4. Targeting and 5. Tentacles. Values were copied from Star.prefab. Missing tooltips were added.
  - Components keep only references (sprites, particles, tentacle material, subcomponents) and debug toggles. Each component reads the config through properties; if it is unassigned, the Resources asset is loaded.
  - The navigator's replan interval no longer overwrites its own serialized value on Initialize (it compounded if the motif had no behavior profile).
  - The 3 behavior profiles were left alone: they are small and hold what differs per star type (speeds, keep-clear radius).
- **T3-2 ✅ done 2026-11-17.** `gravityVoidScale`, `voidRingWidthCells` and `gravityVoidImprintTickSeconds` moved from InstrumentTrackControllerConfig to CosmicDustGeneratorConfig → "Gravity Void" (values 1 / 1 / 0.05), next to the void dust grow-in and ripple. InstrumentTrackController reads them through `GameFlowManager.dustGenerator.config`. Vehicle-side void settings stay on VehicleConfig; tooltips point both ways.
- **T3-3 ✅ done 2026-11-18 (revised).** A shared NoteVisualsConfig was dropped: each of the three components lives on exactly one prefab/scene object and they belong to different systems (gameplay tether, HUD playhead, menu carousel), so a config would only add a hop. Instead: NoteTether's code defaults now match `Tether Effect.prefab` (they were misleading, e.g. width 0.05 vs 0.25), every knob has a tooltip, and the unused `litColor` / `fadeAfterSeconds` are gone. NoteVisualizer lost the unused `failureColor` and stopped serializing the runtime `_playheadEnergy01`; its remaining knobs have tooltips. MotifOrbitLineRenderer was already tooltipped and is left as is.
- **T3-4 ✅ done 2026-11-18.** Everything in `Resources/Config/Config/` moved up to `Resources/Config/` with `git mv` (GUIDs kept, so every scene/prefab reference still resolves). No `Resources.Load` read from the nested folder, so no load path changed. The empty `Uno`/`Dos`/`Tres` folders were deleted; the Tool Suite's fallback folder now points at `Assets/Resources/Config`.

### Open decisions
- None outstanding. Unreferenced mazes and chord progressions are kept on purpose as a library (§6).

---

## 6. Unreferenced content

| Type | Unreferenced | Status |
|---|---|---|
| MazePatternConfig | 30 of 43 in `Resources/Mazes/` | **kept** (designer library, selectable in a MotifProfile) |
| ChordProgressionProfile | 12 of 29 in `Resources/Profiles/Chord Progressions/` | **kept** |
| RoleMotifNoteSetConfig | 61 | **deleted** in Tier 2 |
| RiffAsset | 81 (21 unused outright, 60 used only by the deleted note sets) | **deleted** in Tier 2 |

Note: everything under `Resources/` ships in the build whether it is referenced or not.
