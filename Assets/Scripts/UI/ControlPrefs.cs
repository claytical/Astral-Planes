/// <summary>What the keyboard &amp; mouse player is steering with at the moment. Keyboard and mouse
/// are one hybrid style (last device used wins, see LocalPlayer.Input); this only says which half
/// is live, e.g. for the control diagram.</summary>
public enum KbmScheme
{
    /// <summary>WASD / arrows steer by screen direction, Shift boost, Space place.</summary>
    Keyboard = 0,
    /// <summary>Ship flies toward the cursor (snaps onto a Star under it), left click boost, right click place.</summary>
    Mouse = 1,
}

/// <summary>
/// The keyboard &amp; mouse control scheme name in AstralPlanes.inputactions. Every keyboard and
/// mouse binding is in both the "Keyboard" and "Mouse" binding groups, and the keyboard player
/// always joins with the Keyboard scheme (mouse optional). There is no player-facing choice any
/// more (removed 2026-11-28: a stale Mouse choice left WASD dead).
/// </summary>
public static class ControlPrefs
{
    public const string KeyboardSchemeName = "Keyboard";
}
