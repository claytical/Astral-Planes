using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class PhaseStar
{
    private void OnCollisionEnter2D(Collision2D coll)
    {
        if (!coll.gameObject.TryGetComponent<Vehicle>(out _)) return;

        // Charging: vehicle collisions are ignored by ghost drift, so this rarely fires (e.g. the
        // tick a star enters Dormant); never a push, flash, or state change.
        if (_state == PhaseStarState.Dormant) return;

        // Every rejected poke gets the same "not now" head shake (PhaseStar.PokeFeedback.cs);
        // the sleeping look explains when another sequence is the reason. Internal guards stay silent.

        // Disarmed while its own node/notes resolve.
        if (!_isArmed
            && _state == PhaseStarState.WaitingForPoke
            && !_ejectionInFlight)
        {
            HandleDisarmedVehicleHit(coll);
            return;
        }

        // Notes are being picked up: the star stays a visible, same-size, pushable obstacle.
        // No disarm/hide/state change, and never an ejection.
        if (IsPickupLocked())
        {
            HandleDisarmedVehicleHit(coll);
            Trace("OnCollisionEnter2D: pickup-locked — pushed star, no eject");
            return;
        }

        if (AnyExpansionPendingGlobal())
        {
            RespondToRejectedPoke();
            Trace("OnCollisionEnter2D: expansion pending — ignoring poke, star stays armed");
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=expansion-pending " +
                          $"anyVehicleCarrying={Vehicle.AnyVehicleCarrying()} pendingTracks=({DebugExpansionPendingTracks()})");
            return;
        }

        if (_state != PhaseStarState.WaitingForPoke)
        {
            Trace($"OnCollision: ignored, state={_state}");
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=bad-state state={_state} isArmed={_isArmed} ejectionInFlight={_ejectionInFlight}");
            return;
        }

        if (_ejectionInFlight)
        {
            Trace("OnCollision: ignored, busy flags");
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=ejection-in-flight " +
                          $"activeNode={(_activeNode ? _activeNode.name : "null")} activeSuperNode={(_activeSuperNode ? _activeSuperNode.name : "null")}");
            return;
        }
        if (!IsEjectionReady())
        {
            if (_attunedRole != MusicalRole.None
                && (!_plannedEjectionDescriptor.IsValid || !_requiredZapNoteSetAvailable))
            {
                var attunedTrack = FindTrackByRole(_attunedRole);
                if (attunedTrack != null)
                {
                    TryRefreshRequiredZapCountForPlannedRole(
                        _attunedRole,
                        attunedTrack,
                        resetCurrentZapCount: false,
                        reason: "collision-recovery-refresh");
                }
            }

            if (_attunedRole != MusicalRole.None && zappedCount >= RequiredZapCount)
            {
                TransitionZapState(ZapProgressState.ReadyLatched, _attunedRole, "collision-recovery-latch");
            }
            else
            {
                RespondToRejectedPoke();
                Trace("OnCollisionEnter2D: ignored poke — zap requirement not met yet");
                if (GameFlowManager.VerboseLogging)
                    Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=zaps-not-met " +
                              $"zapState={_zapProgressState} zapped={zappedCount}/{RequiredZapCount}");
                return;
            }
        }
        if (_activeNode != null)
        {
            RespondToRejectedPoke();
            Trace("OnCollision: ignored, activeNode != null");
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=active-node activeNode={_activeNode.name}");
            return;
        }

        if (Time.frameCount == _lastPokeFrame)
        {
            Trace("OnCollision: ignored, same frame");
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=same-frame frame={Time.frameCount}");
            return;
        }

        _lastPokeFrame = Time.frameCount;

        if (_cachedTrack == null)
            PrepareNextDirective();
        if (_cachedTrack == null)
        {
            Trace("OnCollision: no directive/track → disarm and wait");
            Disarm(PhaseStarDisarmReason.NodeResolving, _lockedTint);
            return;
        }

        // Block expansion-triggering ejections while any notes are still live
        // — carried by a vehicle, or floating unresolved from any track.
        if (_cachedTrack.GetBinCursor() >= _cachedTrack.loopMultiplier
            && (Vehicle.AnyVehicleCarryingTrack(_cachedTrack)
                || Collectable.AnyLiveForTrack(_cachedTrack)
                || Collectable.AnyLiveFromOtherTracks(_cachedTrack)))
        {
            RespondToRejectedPoke();
            Trace("OnCollisionEnter2D: new-bin expansion blocked — notes still in play");
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=bin-full-notes-in-play " +
                          $"track={_cachedTrack.name} binCursor={_cachedTrack.GetBinCursor()} loopMultiplier={_cachedTrack.loopMultiplier} " +
                          $"vehicleCarryingThisTrack={Vehicle.AnyVehicleCarryingTrack(_cachedTrack)} " +
                          $"liveOnThisTrack={Collectable.AnyLiveForTrack(_cachedTrack)} " +
                          $"liveOnOtherTracks={Collectable.AnyLiveFromOtherTracks(_cachedTrack)}");
            return;
        }

        if (_disarmReason == PhaseStarDisarmReason.SiblingActive)
        {
            if (GameFlowManager.VerboseLogging)
                Debug.Log($"[PS:SILENT] {name} role={_attunedRole} reason=sibling-active previewRole={_previewRole}");
            return;
        }
        TutorialEvents.RaiseStarPoked();
        EjectActivePreviewShardAndFlow(coll);
    }

    private void HandleDisarmedVehicleHit(Collision2D coll)
    {
        if (motion != null)
        {
            Vector2 starPos   = transform.position;
            Vector2 pushDir   = coll.contacts.Length > 0
                ? (starPos - (Vector2)coll.contacts[0].point).normalized
                : ((starPos - (Vector2)coll.transform.position).normalized);
            float   pushSpeed = Mathf.Clamp(coll.relativeVelocity.magnitude * disarmedPushScale,
                                             0f, MaxImpactStrength);
            motion.ApplyPushImpulse(pushDir * pushSpeed);
        }
        RespondToRejectedPoke();
    }

    bool SpawnNodeCommon(Vector2 contactPoint, InstrumentTrack usedTrack)
    {
        LastNodeWasSuperNode = false;
        LastNodeWasExpired   = false;
        LastNodeWasEscaped   = false;
        LastNodeWasCaptured  = false;
        int ticket = ++_spawnTicket;
        _ejectionInFlight = true;
        visuals?.EjectParticles(behaviorProfile?.ejectionPrefab);

        Color spawnTint = _previewVisual != null ? _previewColor : usedTrack.DisplayColor;
        _lockedTint = spawnTint;

        var node = DirectSpawnMineNode(contactPoint, usedTrack, spawnTint);
        if (node == null)
        {
            _ejectionInFlight = false;
            _activeNode = null;
            Debug.LogWarning($"[PhaseStar] DiscoveryTrackNode spawn failed (no free grid cell) — recovering for retry. star={name} role={usedTrack.assignedRole}");
            return false;
        }

        _activeNode = node;
        _ejectionInFlight = false;

        // The node now holds the dust energy drained to build it; those cells regrow
        // when the node resolves or is destroyed.
        node.AttachHeldDustBatch(_heldDrainCells);
        _heldDrainCells.Clear();
        // ...and the role's regrowth hold this star took when it became active.
        node.AdoptRoleRegrowthHold(TakeRegrowHold());

        bool handledResolve = false;

        node.OnResolved += (_, outcome) =>
        {
            if (ticket != _spawnTicket) return;
            if (handledResolve) return;
            handledResolve = true;

            _activeNode = null;

            LastNodeWasCaptured = outcome == DiscoveryTrackNodeOutcome.Captured;
            LastNodeWasEscaped  = outcome == DiscoveryTrackNodeOutcome.Escaped;
            LastNodeWasExpired  = outcome == DiscoveryTrackNodeOutcome.Expired;

            if (outcome != DiscoveryTrackNodeOutcome.Captured) TutorialEvents.RaiseDiscoveryEscaped();
            OnMineNodeResolved?.Invoke(this, _attunedRole);

            if (this == null) return;

            EnterAwaitCollectableClear(spawnTint, "OnResolved");
        };

        CollectionSoundManager.Instance?.PlayPhaseStarImpact(usedTrack, usedTrack.GetCurrentNoteSet(), 0.8f);
        PrepareNextDirective();
        Trace("SpawnNodeCommon: end");
        return true;
    }

    void EjectActivePreviewShardAndFlow(Collision2D coll)
    {
        if (behaviorProfile == null || visuals == null) return;

        MusicalRole ejectedRole = _attunedRole;
        if (ejectedRole == MusicalRole.None) return;

        InstrumentTrack ejectedTrack = FindTrackByRole(ejectedRole);
        if (ejectedTrack == null)
        {
            Debug.LogError($"[PhaseStar] Missing track for ejected role={ejectedRole} (cannot spawn node).");
            return;
        }

        bool isSuperNodeEjection = ShouldSpawnSuperNodeForTrack(ejectedTrack);
        if (CanCommitEjection != null && !CanCommitEjection(ejectedRole, isSuperNodeEjection))
        {
            // Another sequence is still unresolved (or the harvest budget is spent). Keep
            // the zap latch and stay armed — the poke retries once that sequence resolves.
            RespondToRejectedPoke();
            if (GameFlowManager.VerboseLogging) Debug.Log($"[PhaseStar] Eject deferred — sequence in flight or no harvest budget (role={ejectedRole}).");
            return;
        }

        _displayedCharge01 = 0f;
        var contact = coll.GetContact(0).point;
        var starPos = (Vector2)transform.position;
        var vehiclePos = coll.rigidbody != null ? coll.rigidbody.position : contact;

        Vector2 incoming = (starPos - vehiclePos);
        _lastImpactDir = (incoming.sqrMagnitude > 0.0001f) ? incoming.normalized : Vector2.right;
        _lastImpactStrength = Mathf.Clamp(coll.relativeVelocity.magnitude, 0f, MaxImpactStrength);

        visuals?.HideAll();
        dust?.ResetTentacles();

        Disarm(PhaseStarDisarmReason.NodeResolving, ejectedTrack.DisplayColor);

        if (GameFlowManager.VerboseLogging) Debug.Log($"[MNDBG] EjectActive: contact={contact}, role={ejectedTrack.assignedRole}");
        TransitionZapState(ZapProgressState.Ejecting, ejectedRole, "spawn-start");
        bool spawned = isSuperNodeEjection
            ? SpawnSuperNodeCommon(contact, ejectedTrack)
            : SpawnNodeCommon(contact, ejectedTrack);

        if (!spawned)
        {
            // Re-latch so the next poke retries. OnEjected must NOT fire — StarPool would
            // set _mineNodePending with no node to ever resolve it, permanently reserving
            // an ejection slot.
            TransitionZapState(ZapProgressState.ReadyLatched, ejectedRole, "spawn-failed-relatch");
            ArmNext();
            Trace("EjectActive: node spawn failed — star recovered, no OnEjected");
            return;
        }

        TransitionZapState(ZapProgressState.Seeking, ejectedRole, "ejection-succeeded");
        dust?.SetAcquisitionEnabled(true, "post-eject-new-cycle");

        OnEjected?.Invoke(this, ejectedRole);
    }

    private bool SpawnSuperNodeCommon(Vector2 contactWorld, InstrumentTrack targetTrack)
    {
        LastNodeWasSuperNode = true;
        if (superNodePrefab == null)
        {
            Debug.LogError("[PhaseStar] superNodePrefab is null.");
            return false;
        }

        if (soloVoice == null)
        {
            soloVoice = FindAnyObjectByType<SoloVoice>();
            if (soloVoice == null)
            {
                Debug.LogError("[PhaseStar] SoloVoice not found.");
                return false;
            }
        }

        var go = Instantiate(superNodePrefab, contactWorld, Quaternion.identity);

        var sn = go.GetComponent<SuperNode>();
        if (sn == null)
        {
            Debug.LogError("[PhaseStar] SuperNode prefab missing SuperNode component.");
            Destroy(go);
            return false;
        }
        Color spawnTint = targetTrack != null ? targetTrack.DisplayColor : Color.white;

        var activeRoles = _assignedMotif?.GetActiveRoles() ?? new System.Collections.Generic.List<MusicalRole>();
        var ctrl        = _gfm?.controller;
        var shardTracks = new System.Collections.Generic.List<InstrumentTrack>();
        if (ctrl?.tracks != null)
            foreach (var t in ctrl.tracks)
                if (t != null && t != targetTrack
                    && activeRoles.Contains(t.assignedRole)
                    && t.loopMultiplier < t.maxLoopMultiplier)
                    shardTracks.Add(t);

        var alternateProg = _assignedMotif?.alternateChordProgressionProfile;

        var starPool = _gfm != null ? FindAnyObjectByType<StarPool>() : null;
        int captured   = starPool?.NodesCapturedThisMotif ?? 0;
        int total      = Mathf.Max(1, _assignedMotif?.nodesPerStar ?? 1);
        float difficulty01 = 1f - Mathf.Clamp01((float)captured / total);

        go.GetComponent<Explode>()?.SetTint(spawnTint);

        _activeSuperNode = sn;
        sn.OnResolved += () =>
        {
            _activeSuperNode = null;
            // A SuperNode fills the ring itself (→ blocked) or is missed; either way this star's
            // regrowth hold ends here.
            DropRegrowHold();

            // Mirror SuperNodeTrackNode.Collect() for the initiating/fully-expanded track —
            // shard tracks (if any) handle their own InstantFillAllBins via their
            // SuperNodeTrackNode.Collect(), but targetTrack itself is never a shard, so it
            // needs the same "fill + advance" treatment here.
            if (targetTrack != null)
            {
                var rings = GameRefs.RingGlyphs;
                rings?.SetSuperNodeMode(true);

                var (fromBin, toBin) = targetTrack.InstantFillAllBins(toMaxCapacity: true);

                if (toBin > fromBin)
                {
                    int binSz = targetTrack.BinSize();
                    targetTrack.controller?.StartSuperNodeCompletionSequence(
                        targetTrack, fromBin, toBin, SuperNodeTrackNodeConfig.Default.ascendLoopsOverride, binSz, _drum);
                }
                else
                {
                    targetTrack.controller?.CheckAndTriggerAllTracksMaxed(applyImmediately: false);
                }

                targetTrack.controller?.StageAltChordIfAllTracksMaxed();
                targetTrack.controller?.NotifySuperNodeResolved(sn.AllShardsCaught);
            }

            OnMineNodeResolved?.Invoke(this, _attunedRole);

            if (this == null) return;

            EnterAwaitCollectableClear(spawnTint, "OnSuperNodeResolved");
        };

        // Initialize AFTER subscribing — when shardTracks is empty, Initialize() resolves
        // synchronously (FireResolvedOnce inside Initialize), and the subscriber above must
        // already be attached to receive that event.
        sn.Initialize(soloVoice, _drum, targetTrack, shardTracks, alternateProg, difficulty01);

        PrepareNextDirective();
        return true;
    }

    private bool ShouldSpawnSuperNodeForTrack(InstrumentTrack track)
    {
        if (track == null) return false;
        if (_assignedMotif?.alternateChordProgressionProfile == null) return false;

        int  maxBins       = Mathf.Max(1, track.maxLoopMultiplier);
        bool fullyExpanded = track.loopMultiplier >= maxBins;

        if (!fullyExpanded)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log(
                $"[SuperNodeGate] NO: track={track.name} role={track.assignedRole} loopMul={track.loopMultiplier} maxBins={maxBins}"
            );
            return false;
        }

        // Shard tracks (other active-role tracks still below max) are optional bonus content,
        // not a prerequisite — SuperNode fires once this track is fully expanded and an
        // alternate chord progression exists, even for single-active-role motifs.
        var activeRoles = _assignedMotif.GetActiveRoles();
        var ctrl = _gfm?.controller;
        bool anyShards = false;
        if (ctrl?.tracks != null)
            foreach (var t in ctrl.tracks)
                if (t != null && t != track && activeRoles.Contains(t.assignedRole) && t.loopMultiplier < t.maxLoopMultiplier)
                { anyShards = true; break; }

        if (GameFlowManager.VerboseLogging) Debug.Log(
            $"[SuperNodeGate] YES ({(anyShards ? "with shards" : "no shards available")}): " +
            $"track={track.name} role={track.assignedRole} loopMul={track.loopMultiplier} maxBins={maxBins}"
        );

        return true;
    }

    private DiscoveryTrackNode DirectSpawnMineNode(Vector3 spawnFrom, InstrumentTrack track, Color color)
    {
        if (track == null || _drum == null) return null;

        Vector2Int cell = _drum.GetRandomAvailableCell();
        if (cell.x < 0) return null;
        _drum.OccupySpawnCell(cell.x, cell.y, GridObjectType.Node);
        var go = Instantiate(_drum.mineNodePrefab, spawnFrom, Quaternion.identity);
        var node = go.GetComponent<DiscoveryTrackNode>();
        if (!node)
        {
            Destroy(go);
            _drum.FreeSpawnCell(cell.x, cell.y);
            return null;
        }

        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr) sr.color = color;
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb != null && _lastImpactDir.sqrMagnitude > 0.0001f && _lastImpactStrength > 0f)
        {
            rb.linearVelocity = _lastImpactDir * _lastImpactStrength;
        }
        ResolveGameFlowManager();
        // Eject the NoteSet the zaps were priced from (TryRefreshRequiredZapCountForPlannedRole),
        // not a fresh lookup: the price freezes at the first zap, so re-reading the track's next
        // bin here could hand over a different-sized NoteSet than the player paid for (RandomPerBin
        // set A = 2 notes vs set B = 10). The fresh lookup is only the fallback, and a mismatch is
        // logged so a drifting bin shows up in play.
        var fresh = _gfm != null ? _gfm.GenerateNotes(track, 0) : null;
        var planned = (_plannedEjectionDescriptor.IsValid
                       && ReferenceEquals(_plannedEjectionDescriptor.track, track))
            ? _plannedEjectionDescriptor.noteSet
            : null;
        var noteSet = planned ?? fresh;
        if (planned != null && fresh != null && !ReferenceEquals(planned, fresh))
            Debug.LogWarning($"[PhaseStar:Zap] track {track.name}'s next bin changed after pricing: " +
                             $"ejecting the priced NoteSet ({CountDiscoveryNotes(planned, track)} notes, paid {zappedCount} zaps) " +
                             $"instead of the current bin's ({CountDiscoveryNotes(fresh, track)} notes).", this);
        _currentBurstRequiredZaps = noteSet != null ? CountDiscoveryNotes(noteSet, track) : 0;
        if (_currentBurstRequiredZaps <= 0 &&
            !TryResolveAuthoritativeZapCount(track.assignedRole, track, out _currentBurstRequiredZaps))
            _currentBurstRequiredZaps = 1;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[DiscoveryTrackNode] Initializing track {track.name} with {track.assignedRole}");
        node.Initialize(track, noteSet, color, cell, diamondSprite: visuals?.diamond);
        return node;
    }

    private bool TryResolveAuthoritativeZapCount(MusicalRole role, InstrumentTrack track, out int noteCount)
    {
        noteCount = 0;
        if (_assignedMotif == null || track == null || role == MusicalRole.None)
        {
            Debug.LogWarning($"[PhaseStar:ZapCount] Early exit: motif={_assignedMotif != null} track={track != null} role={role}");
            return false;
        }

        int totalBins = Mathf.Max(1, track.maxLoopMultiplier);
        // The bin this discovery will fill (same non-consuming peek GameFlowManager.GenerateNotes uses).
        int bin = track.controller != null ? track.controller.PeekBinForNextSpawn(track) : track.GetBinCursor();
        bin = Mathf.Clamp(bin, 0, totalBins - 1);
        var cfg = _assignedMotif.GetConfigForRoleAtBin(role, bin, totalBins, track.voiceIndex);
        if (cfg == null)
        {
            Debug.LogWarning($"[PhaseStar:ZapCount] cfg null for role={role} voiceIndex={track.voiceIndex} totalBins={totalBins} motif={_assignedMotif.name}");
            return false;
        }

        if (cfg.riff != null && cfg.riff.riff.events != null && cfg.riff.riff.events.Count > 0)
        {
            noteCount = cfg.riff.riff.events.Count;
            if (GameFlowManager.VerboseLogging) Debug.Log($"[PhaseStar:ZapCount] role={role} voiceIndex={track.voiceIndex} riff={cfg.riff.name} events={noteCount}");
            return true;
        }

        Debug.LogWarning($"[PhaseStar:ZapCount] riff empty/null for role={role} cfg={cfg} riff={cfg.riff?.name ?? "null"}");
        return false;
    }

    /// <summary>
    /// Collectables the discovery will release for this NoteSet: one per distinct bin-local step,
    /// exactly as InstrumentTrackCompositionSpawner.SpawnBurst normalizes its step list. This is
    /// the star's flower requirement — one flower (and one tentacle) per note.
    /// </summary>
    private static int CountDiscoveryNotes(NoteSet noteSet, InstrumentTrack track)
    {
        var steps = noteSet?.GetStepList();
        if (steps == null || steps.Count == 0) return 0;
        int binSize = Mathf.Max(1, track != null ? track.BinSize() : 16);
        var seen = new HashSet<int>();
        for (int i = 0; i < steps.Count; i++)
            if (steps[i] >= 0) seen.Add(steps[i] % binSize);
        return seen.Count;
    }

    // Shared tail for DiscoveryTrackNode/SuperNode resolution: park the star off-screen and hold
    // the gate until the resulting collectable burst clears.
    private void EnterAwaitCollectableClear(Color tint, string logTag)
    {
        _awaitingCollectableClear = true;
        ResolveGameFlowManager();
        _awaitingCollectableClearSinceLoop = (_drum != null)
            ? _drum.completedLoops
            : (_gfm?.activeDrumTrack?.completedLoops ?? -1);
        HideInPlaceForBurst();
        Disarm(PhaseStarDisarmReason.NodeResolving, tint);
        LogState(logTag);
    }

    private void EnableColliders()
    {
        if (_isDisposing || this == null) return;
        var cols = GetComponentsInChildren<Collider2D>(true);
        foreach (var c in cols)
        {
            if (!c) continue;
            c.enabled = true;
        }
        motion?.SetParked(false);
    }

    private void DisableColliders()
    {
        if (_isDisposing || this == null) return;
        var cols = GetComponentsInChildren<Collider2D>(true);
        foreach (var c in cols)
        {
            if (!c) continue;
            c.enabled = false;
        }
        // No collider = no dust contact: hold still until solid again (STAR_NODE_MOTION_AUDIT S1).
        motion?.SetParked(true);
    }
}
