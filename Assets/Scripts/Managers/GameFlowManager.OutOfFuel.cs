using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Player-directed difficulty: a ship that runs dry before the run's first motif is finished asks the
// player to Retry or Refill instead of exploding. Each Refill raises the run's handicap by one
// (RunHandicap), up to GameSettings.MaxTankRefills; after that the ship explodes as usual. The word
// "handicap" stays out of the run: the player first hears of it when the run is over
// (RunHandicap.PromptToKeep). Co-op/solo only. The prompt is a soft pause, like Paused: input is off, time and music keep running, and the
// waiting ship can't be drained (Vehicle.Energy.cs).
public partial class GameFlowManager
{
    /// <summary>True until the run has a finished motif. The tutorial motif (phase 0) doesn't count.</summary>
    private bool OnFirstMotifOfRun()
    {
        var done = BridgeFlow?.MotifSnapshots;
        if (done == null) return true;
        for (int i = 0; i < done.Count; i++)
            if (done[i] != null && done[i].PhaseIndex > 0) return false;
        return true;
    }

    private bool FuelPromptAllowed => CurrentState == GameState.Playing && !GhostCycleInProgress;

    /// <summary>Starts the out-of-fuel prompt for a ship that has spent <paramref name="refillsUsed"/>
    /// refills. False when this ship should just explode.</summary>
    public bool TryOfferRefill(Vehicle vehicle, LocalPlayer player, int refillsUsed)
    {
        if (!GameModifiers.RefillPromptsEnabled || refillsUsed >= GameSettings.MaxTankRefills) return false;
        if (!FuelPromptAllowed || !OnFirstMotifOfRun() || ModalMenu.Prefab == null) return false;
        StartCoroutine(OutOfFuelRoutine(vehicle, player, refillsUsed));
        return true;
    }

    private IEnumerator OutOfFuelRoutine(Vehicle vehicle, LocalPlayer player, int refillsUsed)
    {
        yield return null; // the ship marks itself as waiting right after this call returns

        // Another menu (Paused, Options, a second ship's prompt) goes first.
        while (ModalMenu.ShouldSuppressInput) yield return null;
        if (vehicle == null) yield break;

        // The motif finished while waiting: nothing left to retry, so the ship just carries on.
        if (!FuelPromptAllowed) { vehicle.ResolveOutOfFuel(spendRefill: false); yield break; }

        // Another ship's Refill raised the handicap while this one waited: it has a refill now.
        if (refillsUsed < GameModifiers.TankRefillsThisRun) { vehicle.ResolveOutOfFuel(spendRefill: true); yield break; }

        int next = refillsUsed + 1;
        bool chosen = false;
        var spec = new ModalMenuSpec
        {
            title = "Out of Fuel",
            options = new List<ModalMenuOption>
            {
                new ModalMenuOption("Retry", () => { chosen = true; RetryRun(); },
                    "Start over from the beginning."),
                new ModalMenuOption("Refill Tank", () =>
                {
                    chosen = true;
                    if (vehicle == null) return;
                    RunHandicap.RaiseTo(next);
                    vehicle.ResolveOutOfFuel(spendRefill: true);
                }, "Fill your tank and keep going."),
            },
            cancelable = false,
            inputDelaySeconds = 0.6f, // the press that was flying the ship must not answer this
            // In co-op the player who ran dry answers.
            pad = player != null && SessionState.Players.Count > 1 ? player.PrimaryGamepad() : null,
            keepOpen = () => vehicle != null && FuelPromptAllowed,
        };

        if (ModalMenu.Show(spec))
            while (ModalMenu.Current == spec) yield return null;

        if (!chosen && vehicle != null) vehicle.ResolveOutOfFuel(spendRefill: false);
    }

    /// <summary>Restarts the run on the motif being played, with the same players, ships and handicap.</summary>
    private void RetryRun()
    {
        var ptm = phaseTransitionManager; // read before PrepareRematch drops the scene refs
        string phaseId = ptm != null ? ptm.CurrentPhaseId : null;
        int phase = ptm != null ? ptm.CurrentPhaseIndex : 0;
        int motif = ptm != null ? ptm.currentMotifIndex : 0;
        string motifId = ptm != null && ptm.currentMotif != null ? ptm.currentMotif.motifId : null;

        PrepareRematch();
        if (!string.IsNullOrEmpty(motifId))
            PhaseLibraryStartConfig.RequestStart(phaseId, phase, motif, motifId);
        RunHandicap.KeepForRetry();
        LaunchRematch();
    }
}
