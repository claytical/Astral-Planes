using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The run's Tank Refills count ("handicap"), which the player can raise from the out-of-fuel prompt
/// (GameFlowManager.OutOfFuel.cs). It starts at the saved setting and survives a Retry. The saved
/// setting only changes if the player says so when the run ends (<see cref="PromptToKeep"/>).
/// Gameplay reads it through <see cref="GameModifiers"/>.
/// </summary>
public static class RunHandicap
{
    /// <summary>Tank refills each ship gets this run.</summary>
    public static int Current { get; private set; }

    static bool _raised;
    static bool _keepForRetry;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Current = 0; _raised = _keepForRetry = false; }

    /// <summary>Track setup: a new run starts from the saved setting; a Retry keeps what it had.</summary>
    public static void BeginRun()
    {
        bool retry = _keepForRetry;
        _keepForRetry = false;
        if (retry) return;
        Current = Mathf.Max(0, GameSettings.TankRefills);
        _raised = false;
    }

    /// <summary>The next track setup is a Retry of this run.</summary>
    public static void KeepForRetry() => _keepForRetry = true;

    /// <summary>The session was abandoned, possibly while a Retry was still loading.</summary>
    public static void CancelRetry() => _keepForRetry = false;

    public static void RaiseTo(int refills)
    {
        refills = Mathf.Min(refills, GameSettings.MaxTankRefills);
        if (refills <= Current) return;
        Current = refills;
        _raised = true;
        Debug.Log($"[ENERGY] run handicap raised to {Current} tank refill(s)");
    }

    /// <summary>The player raised the handicap this run and hasn't been asked about keeping it.</summary>
    public static bool HasUnsavedChange =>
        _raised && GameSettings.TankRefills != GameSettings.InfiniteRefills && Current > GameSettings.TankRefills;

    /// <summary>
    /// End of the run: asks whether the raised handicap becomes the saved Tank Refills setting, then
    /// runs <paramref name="then"/>. Asked once per run. False (and <paramref name="then"/> not run)
    /// when there is nothing to ask.
    /// </summary>
    public static bool PromptToKeep(Action then = null)
    {
        if (!HasUnsavedChange) return false;
        _raised = false;

        int raised = Current;
        int saved = GameSettings.TankRefills;
        string intro = $"You refilled your tank along the way, which set your handicap to {raised}. ";
        return ModalMenu.Show(new ModalMenuSpec
        {
            title = "Handicap",
            options = new List<ModalMenuOption>
            {
                new ModalMenuOption($"Keep It at {raised}", () =>
                {
                    GameSettings.TankRefills = raised;
                    GameSettings.Flush();
                    then?.Invoke();
                }, intro + $"Keep it, and every run starts with {ExtraTanks(raised)} of fuel."),
                new ModalMenuOption($"Stay at the Default ({saved})", () => then?.Invoke(),
                    intro + $"Stay at the default, and your next run starts with {ExtraTanks(saved)}."),
            },
            cancelable = false,
            inputDelaySeconds = 0.5f,
        });
    }

    static string ExtraTanks(int n) => n <= 0 ? "no extra tanks" : n == 1 ? "1 extra tank" : n + " extra tanks";
}
