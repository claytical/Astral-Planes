using UnityEditor;

/// <summary>
/// Tools/Astral Planes/Star Personality/…: force every newly spawned Star to one personality for
/// playtesting (StarPersonalityOverride). Resets when the editor domain reloads.
/// </summary>
public static class StarPersonalityOverrideMenu
{
    private const string Root = "Tools/Astral Planes/Star Personality/";

    [MenuItem(Root + "Off (use motif)", priority = 0)]    private static void Off()        => Set(null);
    [MenuItem(Root + "Wanderer", priority = 20)]          private static void Wanderer()   => Set(StarPersonality.Wanderer);
    [MenuItem(Root + "Curious", priority = 21)]           private static void Curious()    => Set(StarPersonality.Curious);
    [MenuItem(Root + "Teaser", priority = 22)]            private static void Teaser()     => Set(StarPersonality.Teaser);
    [MenuItem(Root + "Skittish", priority = 23)]          private static void Skittish()   => Set(StarPersonality.Skittish);
    [MenuItem(Root + "Beat Dancer", priority = 24)]       private static void BeatDancer() => Set(StarPersonality.BeatDancer);
    [MenuItem(Root + "Nester", priority = 25)]            private static void Nester()     => Set(StarPersonality.Nester);
    [MenuItem(Root + "Patroller", priority = 26)]         private static void Patroller()  => Set(StarPersonality.Patroller);
    [MenuItem(Root + "Burrower", priority = 27)]          private static void Burrower()   => Set(StarPersonality.Burrower);

    [MenuItem(Root + "Off (use motif)", true)]  private static bool OffCheck()        => Check(null);
    [MenuItem(Root + "Wanderer", true)]         private static bool WandererCheck()   => Check(StarPersonality.Wanderer);
    [MenuItem(Root + "Curious", true)]          private static bool CuriousCheck()    => Check(StarPersonality.Curious);
    [MenuItem(Root + "Teaser", true)]           private static bool TeaserCheck()     => Check(StarPersonality.Teaser);
    [MenuItem(Root + "Skittish", true)]         private static bool SkittishCheck()   => Check(StarPersonality.Skittish);
    [MenuItem(Root + "Beat Dancer", true)]      private static bool BeatDancerCheck() => Check(StarPersonality.BeatDancer);
    [MenuItem(Root + "Nester", true)]           private static bool NesterCheck()     => Check(StarPersonality.Nester);
    [MenuItem(Root + "Patroller", true)]        private static bool PatrollerCheck()  => Check(StarPersonality.Patroller);
    [MenuItem(Root + "Burrower", true)]         private static bool BurrowerCheck()   => Check(StarPersonality.Burrower);

    private static void Set(StarPersonality? p)
    {
        StarPersonalityOverride.Forced = p;
        UnityEngine.Debug.Log($"[STAR:PERSONA] override = {(p.HasValue ? p.Value.ToString() : "off")} (applies to Stars spawned from now on)");
    }

    private static bool Check(StarPersonality? p)
    {
        string path = p.HasValue ? Root + Label(p.Value) : Root + "Off (use motif)";
        Menu.SetChecked(path, StarPersonalityOverride.Forced == p);
        return true;
    }

    private static string Label(StarPersonality p) => p == StarPersonality.BeatDancer ? "Beat Dancer" : p.ToString();
}
