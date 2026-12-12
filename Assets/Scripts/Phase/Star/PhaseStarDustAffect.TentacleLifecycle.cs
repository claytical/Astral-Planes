using UnityEngine;

public partial class PhaseStarDustAffect
{
    private void TickTentacle(Tentacle tentacle, float dt)
    {
        var gen    = GameRefs.Dust;
        var drum   = GameRefs.Drums;
        Vector2 starPos = transform.position;

        if (tentacle.state != TentacleState.Draining) tentacle.drainRate = 1f;
        tentacle.flowPhase = (tentacle.flowPhase + dt * tentacleFlowSpeed * tentacle.drainRate) % 1f;

        switch (tentacle.state)
        {
            case TentacleState.Idle:
            {
                break;
            }

            case TentacleState.Growing:
            {
                if (drum != null)
                    tentacle.targetWorldPos = drum.GridToWorldPosition(tentacle.targetCell);

                // A locked vine never swaps its route mid-growth: if the target is lost it
                // withdraws along its path, and the idle tentacle re-acquires a new target.
                if (!TryValidateOrHoldTarget(tentacle, dt, out var invalidReason))
                {
                    BeginRetractingTentacle(tentacle, starPos, invalidReason);
                    break;
                }

                UpdateVineRoot(tentacle, starPos, drum);
                if (!TickVineGrowth(tentacle, dt, drum, gen, starPos))
                {
                    MarkTargetBlocked(tentacle.targetCell);
                    BeginRetractingTentacle(tentacle, starPos, "vine blocked");
                    break;
                }

                tentacle.growProgress = tentacle.route.TotalLength > 1e-4f
                    ? Mathf.Clamp01(tentacle.route.GrownLength / tentacle.route.TotalLength)
                    : 1f;
                tentacle.tipPos = tentacle.route.Sample(tentacle.route.GrownLength);
                UpdateTentacleLine(tentacle, starPos, dt);

                if (tentacle.route.FrontDistFromTarget <= 1e-4f)
                {
                    tentacle.tipPos      = tentacle.targetWorldPos;
                    TransitionTentacleState(tentacle, TentacleState.Draining, "reached target");
                    tentacle.contactTimer = 0f;
                    tentacle.lengthAtLock = tentacle.route.TotalLength;
                    tentacle.drainRate    = 1f;

                    if (!tentacle.notifiedDrainLock)
                    {
                        _navigator?.NotifyDraining(tentacle.targetCell);
                        tentacle.notifiedDrainLock = true;
                    }
                }

                break;
            }

            case TentacleState.Draining:
            {
                if (!TryValidateOrHoldTarget(tentacle, dt, out var invalidReason))
                {
                    BeginRetractingTentacle(tentacle, starPos, invalidReason);
                    break;
                }

                UpdateVineRoot(tentacle, starPos, drum);
                tentacle.tipPos          = tentacle.targetWorldPos;
                tentacle.drainFlashTimer = Mathf.Max(0f, tentacle.drainFlashTimer - dt);
                TickSiphon(tentacle, dt);

                // Push to drain: the shorter the vine has become since it locked on (star pushed
                // in toward the target), the faster contact + buildup run.
                tentacle.drainRate = ComputeDrainRate(tentacle, drum);

                UpdateTentacleLine(tentacle, starPos, dt);

                tentacle.contactTimer += dt * tentacle.drainRate;
                if (tentacle.contactTimer >= minContactTime)
                {
                    if (!tentacle.buildupStarted)
                    {
                        tentacle.buildupStarted = true;
                        // Cell HP is drain-time flavor: harder cells take proportionally
                        // longer to drain, but every cell still counts as exactly one zap.
                        tentacle.effectiveBuildupSeconds = drainBuildupSeconds;
                        if (gen != null &&
                            gen.TryGetDustAt(tentacle.targetCell, out var buildupDust) && buildupDust != null)
                        {
                            tentacle.effectiveBuildupSeconds =
                                drainBuildupSeconds * Mathf.Max(1, buildupDust.maxEnergyUnits);
                            if (tentacle.effectiveBuildupSeconds > 0f)
                                buildupDust.BeginDrainBuildup(tentacle.effectiveBuildupSeconds);
                        }
                    }

                    if (tentacle.contactTimer >= minContactTime + tentacle.effectiveBuildupSeconds)
                        HandleDrainContactAndClear(tentacle, dt, starPos);
                }

                break;
            }

            case TentacleState.Retracting:
            {
                // Withdraw back along the vine's own route, root still riding the star.
                var route = tentacle.route;
                UpdateVineRoot(tentacle, starPos, drum);
                tentacle.drainFlashTimer = Mathf.Max(0f, tentacle.drainFlashTimer - dt);
                TickSiphon(tentacle, dt); // packet launched by the zap still rides home
                route.FrontDistFromTarget = Mathf.Min(route.TotalLength,
                    route.FrontDistFromTarget + tentacleRetractSpeed * dt);
                tentacle.tipPos = route.Sample(route.GrownLength);
                UpdateTentacleLine(tentacle, starPos, dt);

                if (route.GrownLength < 0.05f)
                {
                    TransitionTentacleState(tentacle, TentacleState.Idle, "fully retracted");
                    tentacle.line.enabled = false;
                    TryNotifyAllTentaclesRetracted();
                }

                break;
            }

            case TentacleState.Dissolving:
            {
                ReleaseDrainLock(tentacle);
                ReleaseReservation(tentacle, tentacle.targetCell);

                tentacle.dissolveTimer  += dt;
                tentacle.drainFlashTimer = Mathf.Max(0f, tentacle.drainFlashTimer - dt);
                TickSiphon(tentacle, dt);
                tentacle.alphaScale      = Mathf.Clamp01(1f - tentacle.dissolveTimer / dissolveDuration);
                UpdateVineRoot(tentacle, starPos, drum);
                tentacle.tipPos          = tentacle.route.Sample(tentacle.route.GrownLength);
                UpdateTentacleLine(tentacle, starPos, dt);

                if (tentacle.dissolveTimer >= dissolveDuration)
                {
                    TransitionTentacleState(tentacle, TentacleState.Idle, "dissolve complete");
                    tentacle.alphaScale   = 1f;
                    tentacle.dissolveTimer = 0f;
                    tentacle.growProgress = 0f;
                    tentacle.line.enabled = false;
                    tentacle.line.widthMultiplier = tentacleWidth;
                }

                break;
            }
        }
    }

    private void BeginGrowingTentacle(Tentacle tentacle, Vector2Int cell, DrumTrack drum, Vector2 starPos)
    {
        if (tentacle.targetCell != cell)
            ReleaseReservation(tentacle, tentacle.targetCell);

        TutorialEvents.RaiseTentacleAppeared(transform);
        tentacle.budVisible     = false; // the bud grows out as this vine
        if (tentacle.line != null) tentacle.line.widthCurve = VineWidthCurve;
        tentacle.budCurveApplied = false;
        tentacle.targetCell     = cell;
        tentacle.targetWorldPos = drum.GridToWorldPosition(cell);
        tentacle.tipPos         = starPos;
        tentacle.growProgress   = 0f;
        tentacle.contactTimer   = 0f;
        tentacle.dissolveTimer  = 0f;
        tentacle.alphaScale     = 1f;
        tentacle.notifiedDrainLock = false;
        tentacle.clearStarted = false;
        tentacle.buildupStarted = false;
        tentacle.effectiveBuildupSeconds = 0f;
        tentacle.siphonActive = false;
        tentacle.siphonT = 0f;

        Vector3 root3 = new Vector3(starPos.x, starPos.y, transform.position.z);
        for (int i = 0; i < SplinePoints; i++)
            tentacle.linePts[i] = root3;

        BeginVineRoute(tentacle, starPos, drum);

        TransitionTentacleState(tentacle, TentacleState.Growing, "acquired target");
        tentacle.line.enabled = true;
        UpdateTentacleLine(tentacle, starPos, 0f);
    }

    // Advances the siphon energy packet from tip toward root; on arrival, fires the
    // existing root drain flash as the "energy absorbed by star" beat.
    private void TickSiphon(Tentacle tentacle, float dt)
    {
        if (!tentacle.siphonActive) return;

        tentacle.siphonT -= dt / Mathf.Max(0.05f, siphonTravelSeconds);
        if (tentacle.siphonT <= 0f)
        {
            tentacle.siphonActive = false;
            tentacle.siphonT = 0f;
            tentacle.drainFlashTimer = DrainFlashDuration;
        }
    }

    private void HandleDrainContactAndClear(Tentacle tentacle, float dt, Vector2 starPos)
    {
        var gen = GameRefs.Dust;

        if (!tentacle.clearStarted)
        {
            tentacle.clearStarted = true;

            if (gen != null && gen.TryGetDustAt(tentacle.targetCell, out var dust) && dust != null)
            {
                // Capture the vivid role tint BEFORE ChipEnergy lerps it toward gray,
                // so the clear explosion fires in the cell's true color.
                Color preDrainTint = dust.CurrentTint;
                // Drain the cell's full remaining energy — one cell = one zap; the cell's
                // HP already paid its cost as drain time.
                int drainedUnits = dust.ChipEnergy(dust.maxEnergyUnits);
                if (drainedUnits > 0)
                {
                    // Drained energy is held by the DiscoveryTrackNode the star builds from it;
                    // the cell regrows when that node dies (or the star is destroyed first).
                    Vector2 burstDir = starPos - tentacle.targetWorldPos; // blow toward the star
                    gen.ZapClearCellHeld(tentacle.targetCell, preDrainTint, burstDir);
                    _star?.RegisterHeldDrainCell(tentacle.targetCell);
                    tentacle.siphonActive = true;
                    tentacle.siphonT = 1f;
                    CreditZap(tentacle, drainedUnits);
                }
            }
        }

        // The zap is credited and the clear/siphon visuals run on their own: withdraw right away
        // rather than holding the vine on the emptied cell for the clear duration.
        BeginRetractingTentacle(tentacle, starPos, "zapped");
    }

    /// <summary>
    /// 1 at the length the vine locked on with, rising to proximityMaxDrainSpeedup as the vine
    /// shortens to proximityFullCells. A vine that locked on already that short gets no bonus;
    /// a vine stretched longer than at lock never drains slower than 1×.
    /// </summary>
    private float ComputeDrainRate(Tentacle tentacle, DrumTrack drum)
    {
        float full = proximityFullCells * CellWorld(drum);
        if (tentacle.lengthAtLock <= full + 1e-4f) return 1f;
        float closeness01 = Mathf.InverseLerp(tentacle.lengthAtLock, full, tentacle.route.TotalLength);
        return Mathf.Lerp(1f, Mathf.Max(1f, proximityMaxDrainSpeedup), closeness01);
    }

    // Credits the zap the moment the cell is consumed. The siphon/retraction that follows
    // is purely visual — a disarm or dissolve mid-siphon can no longer lose a paid-for zap.
    private void CreditZap(Tentacle tentacle, int drainedUnits)
    {
        if (_star != null)
        {
            bool wasUnattuned = _star.AttunedRole == MusicalRole.None;
            onDelivery?.Invoke(tentacle.role, drainedUnits);
            if (wasUnattuned)
                OnAttuned?.Invoke(tentacle.role);
        }

        tentacle.drainFlashTimer = DrainFlashDuration;
        Vector2Int zappedCell = tentacle.targetCell;
        _zappedThisCycle.Add(zappedCell);
        _navigator?.NotifyCellZappedThisCycle(zappedCell);
        _navigator?.ClearLockOn(zappedCell);
        tentacle.notifiedDrainLock = false;
        _star?.OnTentacleZapResolved(tentacle.role, zappedCell);
    }

    private void BeginRetractingTentacle(Tentacle tentacle, Vector2 starPos, string reason)
    {
        // Buildup started but the drain never fired (target lost/invalidated):
        // restore the cell's normal scale and tint. If the clear started, the
        // clear visuals own the cell — leave it alone.
        if (tentacle.buildupStarted && !tentacle.clearStarted)
        {
            var gen = GameRefs.Dust;
            if (gen != null && gen.TryGetDustAt(tentacle.targetCell, out var buildupDust) && buildupDust != null)
                buildupDust.CancelDrainBuildup();
        }
        tentacle.buildupStarted = false;

        ReleaseDrainLock(tentacle);
        ReleaseReservation(tentacle, tentacle.targetCell);

        // Retract from wherever the grow front actually is (mid-growth vines no longer snap to the target).
        tentacle.boring = false;
        tentacle.tipPos = tentacle.route.Count >= 2 ? tentacle.route.Sample(tentacle.route.GrownLength) : starPos;
        tentacle.contactTimer = 0f;

        TransitionTentacleState(tentacle, TentacleState.Retracting, reason);
        tentacle.line.enabled = true;
        UpdateTentacleLine(tentacle, starPos, 0f);
    }

    private void TransitionTentacleState(Tentacle tentacle, TentacleState nextState, string reason)
    {
        if (tentacle.state == nextState) return;
        tentacle.state = nextState;
        ResetInvalidTargetRetry(tentacle);
    }

    private void ResetTentacleState(Tentacle tentacle, Vector2 starPos, bool destroyVisual)
    {
        ReleaseDrainLock(tentacle);
        ReleaseReservation(tentacle, tentacle.targetCell);
        TransitionTentacleState(tentacle, TentacleState.Idle, "reset");
        tentacle.tipPos       = starPos;
        tentacle.growProgress = 0f;
        tentacle.contactTimer = 0f;
        tentacle.dissolveTimer = 0f;
        tentacle.alphaScale   = 1f;
        tentacle.drainFlashTimer = 0f;
        tentacle.clearStarted = false;
        tentacle.buildupStarted = false;
        tentacle.effectiveBuildupSeconds = 0f;
        tentacle.siphonActive = false;
        tentacle.siphonT = 0f;
        tentacle.route.Clear();
        tentacle.boring = false;
        tentacle.rootRenderInit = false;
        tentacle.rootCrumbs = 0;
        tentacle.lineCount = 0;
        tentacle.budVisible = false;
        tentacle.budGrow01 = 0f;

        if (tentacle.line != null)
        {
            if (destroyVisual)
                Destroy(tentacle.line.gameObject);
            else
            {
                tentacle.line.enabled         = false;
                tentacle.line.widthMultiplier = tentacleWidth;
            }
        }
    }

    private void ReleaseDrainLock(Tentacle tentacle)
    {
        if (!tentacle.notifiedDrainLock) return;
        _navigator?.ClearLockOn(tentacle.targetCell);
        tentacle.notifiedDrainLock = false;
    }

    private void TryNotifyAllTentaclesRetracted()
    {
        if (!_isRetractAllInProgress)
            return;

        foreach (var tentacle in _tentacles)
        {
            if (tentacle.state != TentacleState.Idle)
                return;

            // An idle bud's line is a count tell, not an outstanding vine.
            if (tentacle.line != null && tentacle.line.enabled && !tentacle.budVisible)
                return;
        }

        _isRetractAllInProgress = false;
        OnAllTentaclesRetracted?.Invoke();
    }
}
