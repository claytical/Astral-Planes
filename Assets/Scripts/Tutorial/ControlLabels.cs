using System.Collections.Generic;
using UnityEngine.InputSystem;

/// <summary>
/// Player-facing names for controls in narration text ("{button}" in the tutorial scripts).
/// Place (ReleaseNote) is buttonSouth on Xbox/PlayStation/Generic pads and buttonEast (the "A"
/// button) on a native Switch pad; under Steam Input Switch A also arrives as South. So it reads
/// "A" everywhere except PlayStation.
///
/// To swap text for button art later, change these strings to TMP rich text such as
/// &lt;sprite name="btn_a"&gt; once a TMP Sprite Asset is assigned to the tutorial label's font.
/// </summary>
public static class ControlLabels
{
    // Note: "×" (U+00D7), not "✕" (U+2715): the latter isn't in the Liberation Sans fallback.
    public const string PlaceNintendo    = "A";
    public const string PlaceXbox        = "A";
    public const string PlacePlayStation = "×";
    public const string PlaceSteam       = "A";
    public const string PlaceGenericPad  = "A";
    public const string PlaceKeyboard    = "[SPACE]";
    public const string PlaceMouse       = "[RIGHT CLICK]";

    /// <summary>The Place control for one player, from their device (KBM: the half they're steering with).</summary>
    public static string PlaceLabel(LocalPlayer p)
    {
        if (p == null) return PlaceGenericPad;
        if (p.IsKbmPlayer) return p.ActiveKbmScheme == KbmScheme.Mouse ? PlaceMouse : PlaceKeyboard;

        Gamepad pad = p.PrimaryGamepad();
        return SteamInputManager.BrandOf(pad) switch
        {
            ControllerBrand.Switch          => PlaceNintendo,
            ControllerBrand.Xbox            => PlaceXbox,
            ControllerBrand.PlayStation     => PlacePlayStation,
            ControllerBrand.SteamDeck       => PlaceSteam,
            ControllerBrand.SteamController => PlaceSteam,
            _                               => PlaceGenericPad,
        };
    }

    /// <summary>Distinct Place labels across players, in join order, joined with " / " ("A / [SPACE]").</summary>
    public static string PlaceLabelForAll(IEnumerable<LocalPlayer> players)
    {
        var labels = new List<string>();
        if (players != null)
            foreach (var p in players)
            {
                if (p == null) continue;
                string l = PlaceLabel(p);
                if (!labels.Contains(l)) labels.Add(l);
            }
        return labels.Count == 0 ? PlaceGenericPad : string.Join(" / ", labels);
    }
}
