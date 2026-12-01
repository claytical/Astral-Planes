using UnityEngine;
using UnityEngine.InputSystem;

// Resolves which controller brand is in use (a given pad, the first joined player's, or the first
// usable gamepad), for the control diagram's brand-specific face-button art. Singleton, co-located
// on the SteamManager prefab alongside SteamManager / SteamStatsManager / SteamInputManager so any
// scene can reach it via Instance. (Its old Select-button glyph lookup for the retired
// SelectGlyphHint was removed 2026-11-29.)
public class ControllerGlyphProvider : MonoBehaviour
{
    public static ControllerGlyphProvider Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    public ControllerBrand GetActiveControllerBrand(Gamepad pad = null)
    {
        pad ??= ResolvePad();
        if (pad != null) return SteamInputManager.BrandOf(pad);

        if (SteamInputManager.Initialized && SteamInputManager.Instance != null)
            return SteamInputManager.Instance.GetControllerBrand();

        return ControllerBrand.Unknown;
    }

    // First joined player's gamepad, else the first enabled gamepad (disabled natives are
    // skipped, so under Steam Input this is a SteamInputGamepad).
    private static Gamepad ResolvePad()
    {
        var players = GameFlowManager.Instance != null ? GameFlowManager.Instance.localPlayers : null;
        if (players != null)
        {
            foreach (var player in players)
            {
                if (player == null) continue;
                var playerInput = player.GetComponent<PlayerInput>();
                if (playerInput == null) continue;
                foreach (var device in playerInput.devices)
                    if (device is Gamepad gp && gp.enabled) return gp;
            }
        }

        foreach (var gp in Gamepad.all)
            if (PadFilter.IsUsable(gp)) return gp;
        return null;
    }
}
