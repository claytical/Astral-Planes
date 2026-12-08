# Input

## Purpose
Turns devices into players. One `LocalPlayer` per joined device owns its input, ship choice, placement style and leave/pause flows. Controllers come through native Steam Input when it's running and Unity's native devices otherwise. Keyboard and mouse is a single hybrid style. Menus poll input directly.

## Owning code
| File | Responsibility |
|---|---|
| `Input/LocalPlayer.cs` | Per-player state persisted across scene loads and respawns (ship, `NotePlacementMethod`) |
| `Input/LocalPlayer.Input.cs` | Move / thrust / place / boost; hybrid KBM (`IsKbmPlayer`, `ActiveKbmScheme`) |
| `Input/LocalPlayer.SelectionLaunch.cs` | Ship select; `Launch()`; writes Groove Style back to settings |
| `Input/LocalPlayer.ConfirmFlow.cs`, `.LeaveFlow.cs`, `.Pause.cs`, `.PathChoice.cs` | Ready/confirm, leave (hold), pause, path-choice input |
| `Input/KbmScheme.cs` | Which half of KBM is steering (keys vs. mouse) |
| `Input/SteamInputGamepad.cs`, `Managers/SteamInputManager.cs` | One semantic gamepad per Steam Input controller, fed from ISteamInput action data |
| `Input/PadSemantics.cs` | Semantic confirm/back for raw polls (Switch A confirms) |
| `Input/PadFilter.cs` | The one "which pads count" rule (enabled, not a raw-HID duplicate of a Steam Virtual pad) |
| `Managers/TrackSelectionJoinController.cs` | Per-frame join scanning (replaces `PlayerInputManager` auto-join) |
| `UI/MenuNav.cs` | Raw-polled D-pad / arrows / stick + confirm/back for menus; `ClaimEscape` |
| `UI/GlobalEscapeQuitListener.cs` | Keyboard Escape arbitration |
| `UI/ControllerGlyphProvider.cs`, `Tutorial/ControlLabels.cs` | Per-device button glyphs and labels |
| `Assets/AstralPlanes.inputactions` | Action maps |

## How it works
- **PlayerInput (Send Messages)** on `Prefabs/Local Player.prefab`, one per joined device. Maps: **Selection** (Next / Previous / Choose / Leave), **Play** (Move, Turn/Drive keys, Thrust, Choose, ReleaseNote, Leave, Pause, Quit), **Global** (OpenSettings: gamepad Select, F1 / O). Schemes: Generic Gamepad, Switch, Xbox, Playstation, Keyboard (mouse bindings are in Keyboard). Look actions up qualified (`"Play/Choose"`); bare names bind to whichever map is enabled at lookup time.
- **Joining** (TrackSelection): any button joins except Select and stick directions; the keyboard joins on any key except Esc / F1 / O, or any mouse button, always as `"Keyboard"` with the mouse paired. This works around Steam registering one controller as several Unity devices.
- **Keyboard & mouse:** the last device used steers. WASD / arrows steer by screen direction; moving the mouse past `mouseEngagePixels` switches to fly-to-cursor (a Star under the cursor is chased, never "arrived at"). Shift / left click boost, Space / right click place. There is no control-scheme setting.
- **Steam Input:** while active, `SteamInputManager` feeds `SteamInputGamepad`s and disables the native pads; otherwise the game falls back to native devices.
- **Menus:** `MenuNav` handles `MainMenu`, `OptionsScreen` and `ModalMenu`. `PhaseLibraryCarousel` keeps its own horizontal poll. No mouse navigation in menus.
- **Escape:** a 3 s hold is the Leave / give-up flow; a tap opens Paused (in a run) or the Quit prompt, unless a menu claimed it as Back (`MenuNav.ClaimEscape`).
- **Modal lock:** any open modal suppresses gameplay input (`ModalMenu.ShouldSuppressInput`).

## Config & tuning
- `VehicleConfig` → Input (timeout). Mouse engage threshold on `LocalPlayer`.
- Steam Input action sets: `Assets/StreamingAssets/steam_input/` (see its README). Partner-site configuration is pending.

## Open items
- The PlayerInput `m_ActionEvents` list on `Local Player.prefab` names long-gone actions. It's inert in Send Messages mode; to clear it, switch to Invoke Unity Events, empty the list, switch back and save.
- Hold-to-confirm is implemented 5 times (complexity T2-8, open).
- History: [SETTINGS_AUDIT.md](../audits/SETTINGS_AUDIT.md).

---
Last verified against code: 2026-12-08 (6a6e1e2c).
