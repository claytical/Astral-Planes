using System.Collections.Generic;
using UnityEngine;

// Explicit ISpawnHost implementation — the narrow view InstrumentTrackCompositionSpawner sees of
// this track (replaces the 35 delegates its constructor used to take). Same pattern as
// InstrumentTrack.ExpansionHost.cs.
public partial class InstrumentTrack
{
    string ISpawnHost.GetName() => name;
    GameObject ISpawnHost.GetCollectablePrefab() => collectablePrefab;
    Transform ISpawnHost.GetCollectableParent() => collectableParent;
    LayerMask ISpawnHost.GetSpawnBlockedMask() => spawnBlockedMask;
    ParticleSystem ISpawnHost.GetCompositionSpawnEffectPrefab() => compositionSpawnEffectPrefab;
    Color ISpawnHost.GetDisplayColor() => DisplayColor;
    Vector3 ISpawnHost.GetHostPosition() => transform.position;
    int ISpawnHost.GetLoopMultiplier() => loopMultiplier;
    InstrumentTrackController ISpawnHost.GetController() => controller;
    DrumTrack ISpawnHost.GetDrumTrack() => drumTrack;
    TrackExpansionController ISpawnHost.GetExpansionCtrl() => _expansionCtrl;
    int ISpawnHost.GetCurrentBurstId() => currentBurstId;
    void ISpawnHost.SetCurrentBurstId(int v) => currentBurstId = v;
    void ISpawnHost.SetCurrentBurstArmed(bool v) => _currentBurstArmed = v;
    void ISpawnHost.SetCurrentBurstRemaining(int v) => _currentBurstRemaining = v;
    bool ISpawnHost.HasAnyNoteInBin(int bin) => HasAnyNoteInBin(bin);
    int ISpawnHost.GetNextBinForSpawn() => GetNextBinForSpawn();
    void ISpawnHost.SetBinAllocated(int bin, bool v) => SetBinAllocated(bin, v);
    void ISpawnHost.AdvanceCursorPastBin(int bin) => AdvanceCursorPastBin(bin);
    int ISpawnHost.GetBinSize() => BinSize();
    void ISpawnHost.HookCollectableDestroyHandler(Collectable c) => HookCollectableDestroyHandler(c);
    void ISpawnHost.PlaceAndBindPlaceholderMarker(NoteVisualizer nv, Collectable c, int absStep, int burstId) => PlaceAndBindPlaceholderMarker(nv, c, absStep, burstId);
    void ISpawnHost.PlayOneShotMidi(int note, float velocity127, int durationTicks) => PlayOneShotMidi(note, velocity127, durationTicks);
    void ISpawnHost.RegisterBurstState(int burstId, int queuedCount, int targetBin) => _bursts[burstId] = new BurstState { remaining = queuedCount, totalSpawned = queuedCount, targetBin = targetBin };
    int ISpawnHost.GetBurstTargetBinOrZero(int burstId) => _bursts.TryGetValue(burstId, out var bs) ? bs.targetBin : 0;
    void ISpawnHost.RaiseBurstCleared(int burstId, bool hadNotes) => RaiseBurstCleared(burstId, hadNotes);
    int ISpawnHost.ResolveTargetBinFromController() => controller != null ? controller.GetBinForNextSpawn(this) : GetNextBinForSpawn();
    bool ISpawnHost.IsExpansionPending() => IsExpansionPending;
    void ISpawnHost.EndGravityVoidForPendingExpandIfOwner() => controller?.EndGravityVoidForPendingExpand(this);
    void ISpawnHost.ApplyTrackVisuals(Collectable c) => c.ApplyTrackVisuals(this);
    void ISpawnHost.BeginSpawnArrival(Collectable c, Vector3 origin, Vector3 target, int note, int duration, NoteSet noteSet, List<int> steps) => c.BeginSpawnArrival(origin, target, note, duration, this, noteSet, steps);
    int ISpawnHost.GetNoteForPhaseAndRole(NoteSet noteSet, int step) => noteSet.GetNoteForPhaseAndRole(this, step);
    void ISpawnHost.CanonicalizeOwnMarkers() => controller?.noteVisualizer?.CanonicalizeTrackMarkers(this, currentBurstId);
    List<GameObject> ISpawnHost.SpawnedCollectables => spawnedCollectables;

    void ISpawnHost.BeginGravityVoidForPendingExpandIfEligible(Vector3 voidPos)
    {
        var rpByVoice = _activeProfile ?? MusicalRoleProfileLibrary.GetProfile(assignedRole);
        bool isByVoice = rpByVoice != null && rpByVoice.configSelectionMode == RoleConfigSelectionMode.ByVoice;
        if (!isByVoice && controller != null && drumTrack != null)
            controller.BeginGravityVoidForPendingExpand(this, voidPos, drumTrack.WorldToGridPosition(voidPos));
    }

    void ISpawnHost.AssignInstrumentTrack(Collectable c)
    {
        c.assignedInstrumentTrack = this;
        AssignNextOriginCell(c);
    }
}
