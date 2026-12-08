using UnityEngine;

public partial class DiscoveryTrackNode
{
    private void ApplyLocomotion(float speedIntensity01, float speedScale)
    {
        var profile = _activeLocomotionProfile;
        if (profile == null)
        {
            // No DiscoveryTrackNodeLocomotionProfile resolved (e.g. MusicalRole.None) — degenerate path, uses a fixed mid-speed feel.
            const float kNoProfileSpeed = 0.5f;
            float fallback = Mathf.Max(Mathf.Lerp(0.5f, 2.5f, kNoProfileSpeed) * speedScale, kMinSpeedFloor);
            Vector2 fallbackForce = (_carveDir * fallback - _rb.linearVelocity) * Mathf.Lerp(3f, 20f, kNoProfileSpeed) * _rb.mass;
            _rb.AddForce(fallbackForce, ForceMode2D.Force);
            _currentDesiredSpeed = fallback;
            return;
        }

        // Per-maze scaling (DiscoveryNavigationParams): drifting vs fleeing (incl. stun dash).
        float mazeSpeed = State == DiscoveryTrackNodeState.Fleeing ? _mazeNav.fleeSpeedMultiplier : _mazeNav.speedMultiplier;
        bool dodging = Time.time < _dodgeUntil;
        float dodgeMul = dodging ? (_roleProfile?.movementArchetype?.dodgeSpeedMultiplier ?? 1.8f) : 1f;
        float targetSpeed = Mathf.Max(profile.EvaluateTargetSpeed(speedIntensity01) * speedScale * mazeSpeed * dodgeMul, kMinSpeedFloor);
        if (_dustInteractor == null) _dustInteractor = GetComponent<DiscoveryTrackNodeDustInteractor>();
        if (_dustInteractor != null && _dustInteractor.IsInDustAtCurrentCell())
        {
            float drag = Mathf.Clamp01(_dustInteractor.dustDragScalar);
            float penalty = Mathf.Clamp01(profile.dustPenalty);
            targetSpeed *= Mathf.Lerp(1f, drag, penalty);
        }

        _currentDesiredSpeed = targetSpeed;

        Vector2 desiredVelocity = _carveDir * targetSpeed;
        float turnBlend = 1f - Mathf.Clamp01(profile.hesitation);
        // A dodge snaps straight onto its sidestep heading (no turn lerp) — that's the dodge.
        if (!dodging && _rb.linearVelocity.sqrMagnitude > 0.001f)
            desiredVelocity = Vector2.Lerp(_rb.linearVelocity, desiredVelocity,
                Mathf.Clamp01(profile.turnRate * _mazeNav.turnRateMultiplier * turnBlend * Time.fixedDeltaTime));
        Vector2 delta = desiredVelocity - _rb.linearVelocity;
        Vector2 accelForce = Vector2.ClampMagnitude(delta * profile.acceleration * _rb.mass, profile.maxSpeed * _rb.mass);
        _rb.AddForce(accelForce, ForceMode2D.Force);

        if (_rb.linearVelocity.magnitude > targetSpeed)
            _rb.AddForce(-_rb.linearVelocity * profile.braking, ForceMode2D.Force);
    }

    private DiscoveryTrackNodeLocomotionProfile ResolveLocomotionProfile(MusicalRoleProfile roleProfile)
    {
        return roleProfile != null ? roleProfile.mineNodeLocomotionProfile : null;
    }

    private void RunCorridorLookahead(Vector2Int myCell)
    {
        RefreshTrackedVehicle();
        if (TryDodge()) return;

        if (Time.time < _nextDirectionDecisionAt || Time.time < _pathCommitUntil)
        {
            if (_behaviorIntent != DiscoveryTrackNodeBehaviorIntent.Committing)
                SetBehaviorIntent(DiscoveryTrackNodeBehaviorIntent.Committing);
            return;
        }

        if (_behaviorIntent != DiscoveryTrackNodeBehaviorIntent.Thinking)
            SetBehaviorIntent(DiscoveryTrackNodeBehaviorIntent.Thinking);

        _rescanTimer -= Time.fixedDeltaTime;

        bool wallAhead = false;
        for (int i = 1; i <= 3; i++)
        {
            var probe = myCell + new Vector2Int(Mathf.RoundToInt(_carveDir.x * i), Mathf.RoundToInt(_carveDir.y * i));
            if (_drumTrack.HasDustAt(probe)) { wallAhead = true; break; }
        }

        if (!wallAhead)
        {
            Vector2 velN = _rb.linearVelocity.sqrMagnitude > 0.04f ? _rb.linearVelocity.normalized : Vector2.zero;
            if (velN.sqrMagnitude > 0.0001f)
            {
                for (int i = 1; i <= 2; i++)
                {
                    var probe = myCell + new Vector2Int(Mathf.RoundToInt(velN.x * i), Mathf.RoundToInt(velN.y * i));
                    if (_drumTrack.HasDustAt(probe)) { wallAhead = true; break; }
                }
            }
        }

        if (wallAhead || _rescanTimer <= 0f)
        {
            _rescanTimer = 0.6f;
            RunDirectionScan(_rb.position);
            SetBehaviorIntent(DiscoveryTrackNodeBehaviorIntent.Committing);
        }
    }

    protected override float ScoreDirection(Vector2 pos, Vector2 dir)
    {
        Vector2Int myCell = _drumTrack.WorldToGridPosition(pos);
        float score = 0f;
        for (int i = 1; i <= 3; i++)
        {
            var probe = myCell + new Vector2Int(Mathf.RoundToInt(dir.x * i), Mathf.RoundToInt(dir.y * i));
            if (!_drumTrack.HasDustAt(probe)) score += 1f;
            else break;
        }
        for (int d = 1; d <= 3; d++)
        {
            var lc = myCell + new Vector2Int(Mathf.RoundToInt(-dir.y * d), Mathf.RoundToInt( dir.x * d));
            var rc = myCell + new Vector2Int(Mathf.RoundToInt( dir.y * d), Mathf.RoundToInt(-dir.x * d));
            if (_drumTrack.HasDustAt(lc) || _drumTrack.HasDustAt(rc))
            {
                score += 1.5f / d;
                break;
            }
        }
        // Boundary awareness: top/bottom are always solid; left/right are a porous border —
        // solid only where CosmicDust is actually present, mirroring BoundaryWrap's live dust
        // check at the screen edge. HasDustAt returns false past the grid edge, so without this
        // term any direction pointed off-grid (including top/bottom) scores as open space.
        int gridW = Mathf.Max(1, _drumTrack.GetSpawnGridWidth());
        int gridH = Mathf.Max(1, _drumTrack.GetSpawnGridHeight());
        Vector2Int edgeProbe = myCell + new Vector2Int(Mathf.RoundToInt(dir.x * 3), Mathf.RoundToInt(dir.y * 3));
        bool towardTopBottom = edgeProbe.y < 0 || edgeProbe.y >= gridH;
        bool towardLeftRight = edgeProbe.x < 0 || edgeProbe.x >= gridW;
        if (towardTopBottom)
        {
            score -= 2f;
        }
        else if (towardLeftRight)
        {
            int edgeX = edgeProbe.x < 0 ? 0 : gridW - 1;
            int rowY  = Mathf.Clamp(myCell.y, 0, gridH - 1);
            if (_drumTrack.HasDustAt(new Vector2Int(edgeX, rowY)))
                score -= 2f;
        }

        float dustRiskTolerance = _activeLocomotionProfile != null ? _activeLocomotionProfile.dustRiskTolerance : kDefaultDustRiskTolerance;
        float riskBias = Mathf.Lerp(-0.7f, 0.7f, dustRiskTolerance);
        score += riskBias * Mathf.Clamp01(score / 3f);
        // Territory affinity
        if (_dustGenerator != null)
        {
            // Deliberate (Bass) holds its own corridors via a higher weight (docs/audits/DISCOVERY_NODE_BEHAVIOR.md §2).
            float affinityWeight = _roleProfile?.movementArchetype != null ? _roleProfile.movementArchetype.territoryAffinityWeight : 0.3f;
            var affinityProbe = myCell + new Vector2Int(Mathf.RoundToInt(dir.x * 2), Mathf.RoundToInt(dir.y * 2));
            if (_dustGenerator.GetZoneRole(affinityProbe) == _role) score += affinityWeight;
        }
        // Orbital bias (Harmony): 2.0 base + profile fine-tune; competes meaningfully with clearance scores
        if (_behaviorCategory == DiscoveryTrackNodeBehaviorCategory.Orbital)
        {
            float orbitalBias = 2.0f + (_roleProfile?.movementArchetype?.orbitalTurnBias ?? 0.6f);
            var perp = new Vector2(-_carveDir.y * _orbitSign, _carveDir.x * _orbitSign).normalized;
            score += orbitalBias * Mathf.Max(0f, Vector2.Dot(dir.normalized, perp));
        }
        // Proximity evasion: every role reacts to the player now, scaled by its own evasionCells.
        if (_trackedVehicle != null)
        {
            float worldRadius = EvasionRadiusWorld();
            float dist = Vector2.Distance(_rb.position, _trackedVehicle.transform.position);
            if (dist < worldRadius)
            {
                Vector2 away = (_rb.position - (Vector2)_trackedVehicle.transform.position).normalized;
                score += 0.6f * Mathf.Max(0f, Vector2.Dot(dir.normalized, away));
            }
        }
        if (Vector2.Dot(dir, _carveDir) < -0.5f) score *= 0.1f;
        return score;
    }

    protected override float TurnJitterDegrees() =>
        _activeLocomotionProfile != null ? _activeLocomotionProfile.turnJitter : kDefaultTurnJitter;

    protected override float NextReactionDelay() =>
        _activeLocomotionProfile != null ? _activeLocomotionProfile.SampleReactionDelay() : kDefaultReactionDelay;

    protected override float NextPathCommitDuration() =>
        Mathf.Max(0.05f, (_activeLocomotionProfile != null ? _activeLocomotionProfile.pathCommitmentDuration : kDefaultPathCommitmentDuration)
                         * _mazeNav.commitMultiplier);

    private float EvasionRadiusWorld()
    {
        float cells = (_roleProfile != null && _roleProfile.evasionCells > 0f) ? _roleProfile.evasionCells : 3f;
        return cells * _mazeNav.evasionMultiplier * GetCellSize();
    }

    // Darting (Lead) — "hard to reach, easy to finish": an un-hit Lead sidesteps a ship closing on
    // it, ignoring its path commitment, then can't dodge again for a cooldown. Feint to draw the
    // dodge, commit while it cools down (docs/audits/DISCOVERY_NODE_BEHAVIOR.md §2).
    private bool TryDodge()
    {
        if (_behaviorCategory != DiscoveryTrackNodeBehaviorCategory.Darting) return false;
        if (State != DiscoveryTrackNodeState.Drifting || _stunTimer > 0f) return false;
        if (Time.time < _nextDodgeAt || _trackedVehicle == null || _trackedVehicle.rb == null) return false;

        Vector2 toNode = _rb.position - _trackedVehicle.rb.position;
        float dist = toNode.magnitude;
        if (dist < 0.0001f || dist > EvasionRadiusWorld()) return false;
        Vector2 away = toNode / dist;

        var arch = _roleProfile?.movementArchetype;
        float closing = Vector2.Dot(_trackedVehicle.rb.linearVelocity - _rb.linearVelocity, away);
        if (closing < (arch != null ? arch.dodgeClosingSpeed : 3f)) return false;

        // Best open heading biased across the ship's line of approach; never back toward it.
        Vector2 across = new Vector2(-away.y, away.x);
        Vector2 pos = _rb.position;
        float bestScore = float.MinValue;
        Vector2 bestDir = across;
        foreach (var d in EightDirections)
        {
            float toward = Vector2.Dot(d, away);
            if (toward < -0.25f) continue;
            float s = ScoreDirection(pos, d) + 2f * Mathf.Abs(Vector2.Dot(d, across)) + 0.5f * Mathf.Max(0f, toward);
            if (s > bestScore) { bestScore = s; bestDir = d; }
        }

        float burst = arch != null ? arch.dodgeBurstSeconds : 0.35f;
        _carveDir = bestDir.normalized;
        _dodgeUntil = Time.time + burst;
        _nextDodgeAt = Time.time + (arch != null ? arch.dodgeCooldownSeconds : 1.2f);
        _nextDirectionDecisionAt = Time.time + burst;
        _pathCommitUntil = Time.time + burst;
        SetBehaviorIntent(DiscoveryTrackNodeBehaviorIntent.Committing);
        return true;
    }

    private float GetCellSize()
    {
        if (_drumTrack != null)
            return Vector2.Distance(
                _drumTrack.GridToWorldPosition(Vector2Int.zero),
                _drumTrack.GridToWorldPosition(Vector2Int.right));
        return 1f;
    }

    private void RunStallEscape(Vector2Int myCell)
    {
        float vMag  = _rb.linearVelocity.magnitude;
        float align = (vMag > 0.0001f) ? Vector2.Dot(_rb.linearVelocity.normalized, _carveDir) : 0f;
        bool pressedNow = (vMag < kStallSpeed) || (align < kStuckDot);

        bool confirmedStall = TrySampleStall(_rb.position, kStallSamplePeriod, kStallDistanceEps,
                                              requiredHits: 1, extraGate: pressedNow);

        if (!confirmedStall || Time.time < _nextEscapeAllowedTime) return;

        float stallRecoveryAggressiveness = _activeLocomotionProfile != null ? _activeLocomotionProfile.stallRecoveryAggressiveness : kDefaultStallRecoveryAggressiveness;
        float recoveryScale = Mathf.Lerp(1.25f, 0.4f, stallRecoveryAggressiveness);
        _nextEscapeAllowedTime = Time.time + (kEscapeCooldown * recoveryScale);
        ResetStallSample();

        Vector2 fwd   = (_carveDir.sqrMagnitude > 0.001f) ? _carveDir.normalized : Vector2.right;
        Vector2 left  = new Vector2(-fwd.y,  fwd.x);
        Vector2 right = new Vector2( fwd.y, -fwd.x);
        int w = _drumTrack.GetSpawnGridWidth();
        int h = _drumTrack.GetSpawnGridHeight();
        Vector2 toCenter = new Vector2(w * 0.5f - myCell.x, h * 0.5f - myCell.y);
        if (toCenter.sqrMagnitude > 0.001f) toCenter.Normalize();

        float lDot = Vector2.Dot(left,  toCenter);
        float rDot = Vector2.Dot(right, toCenter);
        _carveDir = (lDot > rDot) ? left : right;

        if (vMag > 0.05f)
        {
            Vector2 vN = _rb.linearVelocity.normalized;
            float l = Mathf.Abs(Vector2.Dot(vN, left));
            float r = Mathf.Abs(Vector2.Dot(vN, right));
            _carveDir = (l < r) ? left : right;
        }
        else
        {
            _carveDir = Rotate(fwd, UnityEngine.Random.Range(150f, 210f)).normalized;
        }

        float jitter = Mathf.Lerp(kEscapeJitterDeg * 0.5f, kEscapeJitterDeg * 1.5f, stallRecoveryAggressiveness);
        _carveDir = Rotate(_carveDir, UnityEngine.Random.Range(-jitter, jitter)).normalized;
        _rb.linearVelocity *= 0.5f;
    }

    private void CacheAuthoredStepsFromNoteSet()
    {
        _stepsPerLoop = 16;
        if (_drumTrack == null || _noteSet == null) return;
        var steps = _noteSet.GetStepList();
        if (steps == null || steps.Count == 0) return;
        int max = -1;
        for (int i = 0; i < steps.Count; i++) max = Mathf.Max(max, steps[i]);
        _stepsPerLoop = Mathf.Max(1, max + 1);
        int bar = 16;
        if (_stepsPerLoop % bar != 0) _stepsPerLoop = ((_stepsPerLoop / bar) + 1) * bar;
    }

    public void ReflectCarveDir(bool reflectX)
    {
        if (reflectX) _carveDir.x = -_carveDir.x;
        else          _carveDir.y = -_carveDir.y;
    }
}
