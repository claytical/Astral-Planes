# Audio mix & voices

## Purpose
Where every sound is routed and how loud it is. One ScriptableObject maps each musical role and the drums to a mixer bus; MIDI voices play through MPTK with a per-role gain trim; player volume settings drive mixer parameters.

## Owning code
| File | Responsibility |
|---|---|
| `Music/Config/AudioMixConfig.cs` | `roleBuses` (role → `AudioMixerGroup`), `drumsGroup`, `effectsGroup`, `drumVolume`; `DrumVolumeFor(motif)`, `ResolveEffects`. Loaded from `Resources/Config/Music/Audio/AudioMixConfig` (`AudioMixConfig.Instance`) |
| `Utilities/MidiVoice.cs` | One MPTK voice: preset, mixer group, `SetGainTrim`, `PlayNoteTicks`, `PlayOneShotMs127`, volume ramps |
| `Managers/AudioManager.cs` | Plain one-shot player routed to the Effects bus |
| `Managers/CollectionSoundManager.cs` | Collection sound one-shots |
| `Music/InstrumentTrackController.PickupSfx.cs` (+ `.CollectPickupScheduling`, `.DustPluckScheduling`, `.DustChordVoicing`) | Pickup ticks and dust plucks, quantized to the step grid and throttled per vehicle |
| `UI/GameSettings.cs` | Master (`AudioListener.volume`), Music (`MusicVol`) and Effects (`EffectsVol`) mixer params, in dB |
| `UI/AudioBalanceDebugPanel.cs` | Dev-only balance panel (toggle **D**) |
| `UI/PreviewDrumDeck.cs`, `UI/RingPreviewPlayer.cs` | Carousel preview playback through the same buses |
| `Utilities/WavCaptureTap.cs`, `WavWriter.cs` | Live capture for ring audio export (see [menus-settings-saves.md](menus-settings-saves.md)) |

## How volume is layered
```
drum AudioSource volume = AudioMixConfig.drumVolume × MotifAudioProfile.drumVolumeMultiplier   (capped at 1)
note channel volume     = MusicalRolePresentation.volumeMultiplier as MPTK channel gain trim  (MidiVoice.SetGainTrim)
bus                     = AudioMixConfig.roleBuses[role]  /  drumsGroup  /  effectsGroup
player                  = Master × Music (or Effects) mixer params from settings.json
```
The gain trim is pushed with each note instead of scaling velocity, so velocity still shapes timbre. Live `InstrumentTrack`s, `DrumTrack` and the carousel's `RingPreviewPlayer` all use the same table, so a role sounds the same in play and in preview.

## Config & tuning
| Knob | Where |
|---|---|
| Bus per role, drum bus, effects bus, drum level (default 0.79) | `Resources/Config/Music/Audio/AudioMixConfig.asset` |
| Per-motif drum level | `MotifAudioProfile.drumVolumeMultiplier` (0–2) |
| Per-role level, MIDI preset and range | `MusicalRoleProfile` → Audio Mix / Presets / MIDI Range |
| Pickup tick clips, volume (1.15), pitch jitter (0.066) | `AudioMixConfig` → SFX: Collection (moved from InstrumentTrackControllerConfig 2026-12-09) |
| Player volumes | Options → AUDIO (Master / Music / Effects) |

## Debug & tools
- **Balance panel (D):** in the carousel it plays the selected motif's drum loop under its MIDI through the real buses and trims, steps through drum loops, and edits drum level and role trims (4×/dB). In Editor / dev builds a live instance also lists the tracks in play.
- **Tools/Astral Planes/Report Unrouted Audio Sources** (`Assets/Editor/AudioRoutingReport.cs`): lists AudioSources that bypass the Music / Effects buses, so the Options sliders would miss them.

## Open items
- Pickup SFX live on `InstrumentTrackControllerConfig`, an odd home; moving them to `AudioMixConfig` is proposed (config audit §3).
- `effectsMixerGroup` is unset on the ring glyph applicators in every scene/prefab, so ring launch/impact one-shots bypass the Effects group.
- History: [OPTIONS_MENU_DESIGN.md](../audits/OPTIONS_MENU_DESIGN.md) §7.3, [CONFIG_AUDIT.md](../audits/CONFIG_AUDIT.md).

---
Last verified against code: 2026-12-08 (6a6e1e2c).
