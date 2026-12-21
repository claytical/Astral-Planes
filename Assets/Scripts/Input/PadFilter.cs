using System.Linq;
using UnityEngine.InputSystem;

/// <summary>
/// One rule for "which gamepads count as a real, joinable controller", shared by the join screen
/// (TrackSelectionJoinController), MainMenu's VERSUS availability and ControllerGlyphProvider.
///   - Disabled pads never count: SteamInputManager disables the native pads while Steam Input
///     drives them through SteamInputGamepad.
///   - A SteamInputGamepad counts only while Steam Input drives gameplay. Otherwise the native pads
///     are the real ones, and it must neither join nor shadow them.
///   - A raw HID pad is redundant when a non-HID (Steam Virtual) pad also exists: it is the same
///     physical controller in its native button layout (Switch Pro: physical A = buttonEast).
/// </summary>
public static class PadFilter
{
    /// <summary>True for a raw HID pad shadowed by a Steam Virtual (non-HID) pad.</summary>
    public static bool IsRedundantHid(Gamepad gp)
    {
        if (gp == null || gp.description.interfaceName != "HID") return false;
        return InputSystem.devices.OfType<Gamepad>()
            .Any(g => g.enabled && g is not SteamInputGamepad && g.description.interfaceName != "HID");
    }

    /// <summary>Enabled, not a redundant HID duplicate, and not an idle SteamInputGamepad.</summary>
    public static bool IsUsable(Gamepad gp)
        => gp != null && gp.enabled && !IsRedundantHid(gp)
           && (gp is not SteamInputGamepad || SteamInputManager.DrivesGameplay);

    /// <summary>Number of usable gamepads currently connected.</summary>
    public static int UsableCount() => Gamepad.all.Count(IsUsable);
}
