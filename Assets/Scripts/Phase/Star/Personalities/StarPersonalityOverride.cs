using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Playtest override: every newly spawned Star uses one personality, whatever its motif lists.
/// Set from Tools/Astral Planes/Star Personality/… (editor only); never active in a build.
/// Uses the first behaviour profile in Resources/Profiles/Star Behavior with that personality,
/// else a runtime copy of the Star's drawn profile with the personality switched (params at defaults).
/// </summary>
public static class StarPersonalityOverride
{
#if UNITY_EDITOR
    public static StarPersonality? Forced;
#else
    public static StarPersonality? Forced => null;
#endif

    private static readonly Dictionary<StarPersonality, PhaseStarBehaviorProfile> s_runtimeCopies = new();

    /// <summary>The drawn profile, or the override's profile when one is forced.</summary>
    public static PhaseStarBehaviorProfile Apply(PhaseStarBehaviorProfile drawn)
    {
        if (Forced == null) return drawn;
        var want = Forced.Value;
        if (drawn != null && drawn.personality == want) return drawn;

        foreach (var p in Resources.LoadAll<PhaseStarBehaviorProfile>("Profiles/Star Behavior"))
            if (p != null && p.personality == want) return p;

        if (!s_runtimeCopies.TryGetValue(want, out var copy) || copy == null)
        {
            copy = drawn != null ? Object.Instantiate(drawn) : ScriptableObject.CreateInstance<PhaseStarBehaviorProfile>();
            copy.name = $"{want} (override)";
            copy.personality = want;
            copy.hideFlags = HideFlags.HideAndDontSave;
            s_runtimeCopies[want] = copy;
        }
        return copy;
    }
}
