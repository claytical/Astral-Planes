using UnityEngine;

// Versus → Score: running dry no longer eliminates a ship (playtest 12-20). It is stunned instead:
// no steering or boost and no further drain, while the tank refills over
// VehicleConfig.emptyTankStunSeconds. Carried notes are dropped (the cost). The ship stays
// simulated and collidable, so it drifts to a stop and can still be shoved. The tells are in-world
// (refuel-coloured glow that grows as the tank fills, fuel bar shimmer, refill bloom at the end),
// with no counter. Gate: GameModifiers.StunRefillOnEmpty. Survival keeps permadeath.
public partial class Vehicle
{
    private float _stunRemaining;
    private float _stunDuration;

    /// <summary>True while an empty-tank stun is refilling the tank (Score mode only).</summary>
    public bool IsStunned => _stunRemaining > 0f;

    /// <summary>0 at the start of the stun, 1 when the tank is full again.</summary>
    private float StunRefill01 => _stunDuration > 0f ? Mathf.Clamp01(1f - _stunRemaining / _stunDuration) : 1f;

    private void BeginEmptyTankStun()
    {
        TurnOffBoost();
        DiscardCarriedCollectables();
        _moveInput = Vector2.zero;
        energyLevel = 0f;

        _stunDuration = vehicleConfig != null ? vehicleConfig.emptyTankStunSeconds : 5f;
        _stunRemaining = _stunDuration;
        Debug.Log($"[ENERGY] {(profile != null ? profile.name : name)} ran dry: stunned {_stunDuration:F1}s while the tank refills (Score)");

        SetVoidRefueling(true); // fuel bar shimmer + the refuel glow colour (Vehicle.StatusGlow.cs)
        if (_stunRemaining <= 0f) EndEmptyTankStun();
    }

    // FixedUpdate, before movement: fill the tank in step with the stun and bleed off speed.
    private void TickEmptyTankStun(float dt)
    {
        if (!IsStunned) return;

        _stunRemaining = Mathf.Max(0f, _stunRemaining - dt);
        energyLevel = capacity * StunRefill01;
        _moveInput = Vector2.zero;

        float brake = vehicleConfig != null ? vehicleConfig.emptyTankStunBrake : 4f;
        if (brake > 0f && rb != null)
        {
            rb.linearVelocity *= Mathf.Exp(-brake * dt);
            rb.angularVelocity *= Mathf.Exp(-brake * dt);
        }

        if (playerStatsUI != null) playerStatsUI.UpdateFuel(energyLevel, capacity, _dustResistance01);

        if (_stunRemaining <= 0f) EndEmptyTankStun();
    }

    private void EndEmptyTankStun()
    {
        _stunRemaining = 0f;
        energyLevel = capacity;
        SetVoidRefueling(false);
        TriggerRefillFlash();
        if (playerStatsUI != null) playerStatsUI.UpdateFuel(energyLevel, capacity, _dustResistance01);
        Debug.Log($"[ENERGY] {(profile != null ? profile.name : name)} stun over, tank full");
    }
}
