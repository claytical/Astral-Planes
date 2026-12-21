using UnityEngine;

/// <summary>
/// Opt-in handicaps/assists from Options → Modifiers (all off by default). Gameplay reads them
/// here, never from GameSettings directly, so the "co-op only" rule lives in one place:
/// Versus (any competitive session) ignores every modifier.
/// </summary>
public static class GameModifiers
{
    static bool Applies
    {
        get
        {
            var session = GameRefs.Session;
            return session == null || !session.IsCompetitive;
        }
    }

    /// <summary>
    /// Versus → Score: running dry stuns the ship while its tank refills (Vehicle.Stun.cs) instead of
    /// eliminating it, so every ship finishes the motif. Not a player modifier, a mode rule; it lives
    /// here so all "what happens at empty" gates sit together. Survival keeps permadeath.
    /// </summary>
    public static bool StunRefillOnEmpty
    {
        get
        {
            var session = GameRefs.Session;
            return session != null && session.IsCompetitive && session.Mode == GameMode.CompetitiveMotif;
        }
    }

    /// <summary>Tank Refills = Infinite: the tank never drains, so energy can't end the run.</summary>
    public static bool InfiniteEnergy => Applies && GameSettings.TankRefills == GameSettings.InfiniteRefills;

    /// <summary>Full-tank refills each ship gets for the run (captured at spawn). 0 when off or Infinite.</summary>
    public static int TankRefillsPerRun => Applies ? Mathf.Max(0, GameSettings.TankRefills) : 0;
}
