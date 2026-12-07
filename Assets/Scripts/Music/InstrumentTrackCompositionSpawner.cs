using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Composition-mode burst spawning: turns a NoteSet into a step-sequenced queue of
/// collectable launches, resolves each collectable's destination grid cell, and fires
/// them one at a time as the drum transport reaches their authored step. Owns the
/// pending-launch queue, the step-listener subscription, and the one-shot spawn-effect
/// particle instance. Extracted from InstrumentTrack.cs; talks back to the host only
/// through the delegates passed at construction, mirroring the CosmicDustGenerator
/// collaborator pattern (see CosmicDustCellRegistry.cs).
/// </summary>
public sealed class InstrumentTrackCompositionSpawner
{
    private struct PendingCompositionLaunch
    {
        public int absStep;
        public int note;
        public int duration;
        public float velocity127;
        public Vector3 originWorld;
        public Vector3 targetWorld;
        public Vector2Int targetCell;
        public bool cellHasDust;
        public NoteSet noteSet;
        public int burstId;
        // Trap placement record ([TRAP] telemetry). musicalCell = where the music put it;
        // decidedCost = extraction cost at decision time; wantedCost < 0 unless tier-guided.
        public Vector2Int musicalCell;
        public float decidedCost;
        public float wantedCost;
        public bool guidedFallback;
        // Intentional trap landing in dust: the note is sealed inside the landing cell.
        public bool sealInDust;
        // Enclosure (TrapEnclosure): open sides to pad with filler on landing, the side kept open,
        // and whether an intentional trap in dust was left unsealed because it couldn't be enclosed.
        public Vector2Int[] padCells;
        public Vector2Int? exitCell;
        public bool encloseFailed;
        // Extra cost booked because the cheapest way in was padded shut (one filler carve).
        public float padCostBump;
    }

    private enum TrapIntent { None, Want, Avoid }

    // [TRAP] telemetry: per-burst landing stats, logged once the burst's last note launches.
    private sealed class TrapBurstStats
    {
        public int notes, trapped, border, depthSum, buried, sealedPocket, inaccessible;
        public float costSum, maxCost;
        public string roles = "";
        public int guidedNotes, guidedFallbacks;
        public float wantedSum, decidedSum;
        public int moved;
        public float dispSum, maxDisp, rawCostSum;
        public int sealedIn, padPlanned, encloseFailed;
    }

    private static readonly Unity.Profiling.ProfilerMarker s_trapPlaceMarker = new("Trap.Place");
    private readonly Dictionary<int, TrapBurstStats> _trapStatsByBurst = new();

    // Enclosure planning (TrapEnclosure): cells promised to notes and pads planned this burst
    // (pads must avoid both), and a scratch list for one plan.
    private HashSet<Vector2Int> _encloseUsedCells;
    private readonly HashSet<Vector2Int> _burstPadCells = new();
    private readonly List<Vector2Int> _padScratch = new(4);

    private static int MinEnclosedSides => TrapDifficultyTable.Instance.minEnclosedSides;
    private static int TargetEnclosedSides => TrapDifficultyTable.Instance.targetEnclosedSides;

    private bool EncloseBlocked(Vector2Int gp) =>
        _burstPadCells.Contains(gp) || (_encloseUsedCells != null && _encloseUsedCells.Contains(gp));

    // An intentional trap could be sealed here: dust, not a block, and enclosable (padding included).
    private bool Sealable(CosmicDustGenerator dustGen, Vector2Int gp) =>
        dustGen != null && dustGen.HasDustAt(gp) && !dustGen.IsBlockAt(gp) &&
        dustGen.TryPlanTrapEnclosure(gp, MinEnclosedSides, TargetEnclosedSides, EncloseBlocked, null, out _, out _);

    private readonly List<PendingCompositionLaunch> _pendingCompositionLaunches = new();
    private bool _compositionStepListenerActive;
    private ParticleSystem _compositionSpawnEffect;
    private int _nextBurstId;
    private readonly List<int> _scratchSteps = new List<int>(1);

    private readonly Func<string> _getName;
    private readonly Func<GameObject> _getCollectablePrefab;
    private readonly Func<Transform> _getCollectableParent;
    private readonly Func<LayerMask> _getSpawnBlockedMask;
    private readonly Func<ParticleSystem> _getCompositionSpawnEffectPrefab;
    private readonly Func<Color> _getDisplayColor;
    private readonly Func<Vector3> _getHostPosition;
    private readonly Func<int> _getLoopMultiplier;
    private readonly Func<InstrumentTrackController> _getController;
    private readonly Func<DrumTrack> _getDrumTrack;
    private readonly Func<TrackExpansionController> _getExpansionCtrl;
    private readonly Func<int> _getCurrentBurstId;
    private readonly Action<int> _setCurrentBurstId;
    private readonly Action<bool> _setCurrentBurstArmed;
    private readonly Action<int> _setCurrentBurstRemaining;
    private readonly Func<int, bool> _hasAnyNoteInBin;
    private readonly Func<int> _getNextBinForSpawn;
    private readonly Action<int, bool> _setBinAllocated;
    private readonly Action<int> _advanceCursorPastBin;
    private readonly Func<int> _getBinSize;
    private readonly Action<Collectable> _hookCollectableDestroyHandler;
    private readonly Action<NoteVisualizer, Collectable, int, int> _placeAndBindPlaceholderMarker;
    private readonly Action<int, float, int> _playOneShotMidi;
    private readonly Action<int, int, int> _registerBurstState; // (burstId, queuedCount, targetBin)
    private readonly Func<int, int> _getBurstTargetBinOrZero;
    private readonly Action<int, bool> _raiseBurstCleared;
    private readonly Func<int> _resolveTargetBinFromController; // () => controller?.GetBinForNextSpawn(host) ?? GetNextBinForSpawn()
    private readonly Func<bool> _isExpansionPending;
    private readonly Action<Vector3> _beginGravityVoidForPendingExpandIfEligible;
    private readonly Action _endGravityVoidForPendingExpandIfOwner;
    private readonly Action<Collectable> _assignInstrumentTrack; // c => c.assignedInstrumentTrack = this
    private readonly Action<Collectable> _applyTrackVisuals; // c => c.ApplyTrackVisuals(this)
    private readonly Action<Collectable, Vector3, Vector3, int, int, NoteSet, List<int>> _beginSpawnArrival;
    private readonly Func<NoteSet, int, int> _getNoteForPhaseAndRole; // (noteSet, step) => noteSet.GetNoteForPhaseAndRole(host, step)
    private readonly Action _canonicalizeOwnMarkers; // () => noteVisualizer?.CanonicalizeTrackMarkers(host, currentBurstId)
    private readonly List<GameObject> _spawnedCollectables;

    public InstrumentTrackCompositionSpawner(
        Func<string> getName,
        Func<GameObject> getCollectablePrefab, Func<Transform> getCollectableParent,
        Func<LayerMask> getSpawnBlockedMask, Func<ParticleSystem> getCompositionSpawnEffectPrefab,
        Func<Color> getDisplayColor, Func<Vector3> getHostPosition,
        Func<int> getLoopMultiplier,
        Func<InstrumentTrackController> getController, Func<DrumTrack> getDrumTrack,
        Func<TrackExpansionController> getExpansionCtrl,
        Func<int> getCurrentBurstId, Action<int> setCurrentBurstId,
        Action<bool> setCurrentBurstArmed, Action<int> setCurrentBurstRemaining,
        Func<int, bool> hasAnyNoteInBin, Func<int> getNextBinForSpawn,
        Action<int, bool> setBinAllocated, Action<int> advanceCursorPastBin, Func<int> getBinSize,
        Action<Collectable> hookCollectableDestroyHandler,
        Action<NoteVisualizer, Collectable, int, int> placeAndBindPlaceholderMarker,
        Action<int, float, int> playOneShotMidi,
        Action<int, int, int> registerBurstState,
        Func<int, int> getBurstTargetBinOrZero,
        Action<int, bool> raiseBurstCleared,
        Func<int> resolveTargetBinFromController,
        Func<bool> isExpansionPending,
        Action<Vector3> beginGravityVoidForPendingExpandIfEligible,
        Action endGravityVoidForPendingExpandIfOwner,
        Action<Collectable> assignInstrumentTrack,
        Action<Collectable> applyTrackVisuals,
        Action<Collectable, Vector3, Vector3, int, int, NoteSet, List<int>> beginSpawnArrival,
        Func<NoteSet, int, int> getNoteForPhaseAndRole,
        Action canonicalizeOwnMarkers,
        List<GameObject> spawnedCollectables)
    {
        _getName = getName;
        _getCollectablePrefab = getCollectablePrefab;
        _getCollectableParent = getCollectableParent;
        _getSpawnBlockedMask = getSpawnBlockedMask;
        _getCompositionSpawnEffectPrefab = getCompositionSpawnEffectPrefab;
        _getDisplayColor = getDisplayColor;
        _getHostPosition = getHostPosition;
        _getLoopMultiplier = getLoopMultiplier;
        _getController = getController;
        _getDrumTrack = getDrumTrack;
        _getExpansionCtrl = getExpansionCtrl;
        _getCurrentBurstId = getCurrentBurstId;
        _setCurrentBurstId = setCurrentBurstId;
        _setCurrentBurstArmed = setCurrentBurstArmed;
        _setCurrentBurstRemaining = setCurrentBurstRemaining;
        _hasAnyNoteInBin = hasAnyNoteInBin;
        _getNextBinForSpawn = getNextBinForSpawn;
        _setBinAllocated = setBinAllocated;
        _advanceCursorPastBin = advanceCursorPastBin;
        _getBinSize = getBinSize;
        _hookCollectableDestroyHandler = hookCollectableDestroyHandler;
        _placeAndBindPlaceholderMarker = placeAndBindPlaceholderMarker;
        _playOneShotMidi = playOneShotMidi;
        _registerBurstState = registerBurstState;
        _getBurstTargetBinOrZero = getBurstTargetBinOrZero;
        _raiseBurstCleared = raiseBurstCleared;
        _resolveTargetBinFromController = resolveTargetBinFromController;
        _isExpansionPending = isExpansionPending;
        _beginGravityVoidForPendingExpandIfEligible = beginGravityVoidForPendingExpandIfEligible;
        _endGravityVoidForPendingExpandIfOwner = endGravityVoidForPendingExpandIfOwner;
        _assignInstrumentTrack = assignInstrumentTrack;
        _applyTrackVisuals = applyTrackVisuals;
        _beginSpawnArrival = beginSpawnArrival;
        _getNoteForPhaseAndRole = getNoteForPhaseAndRole;
        _canonicalizeOwnMarkers = canonicalizeOwnMarkers;
        _spawnedCollectables = spawnedCollectables;
    }

    public void SpawnBurst(
        NoteSet noteSet,
        int maxToSpawn,
        int forcedBurstId,
        Vector3? originWorld,
        Vector3? repelFromWorld,
        float burstImpulse,
        float spreadAngleDeg,
        float spawnJitterRadius,
        InstrumentTrack.BurstPlacementMode placementMode,
        int trapSearchRadiusCells,
        int trapBufferCells,
        int forcedTargetBin)
    {
        string name = _getName();
        var controller = _getController();
        var drumTrack = _getDrumTrack();
        var collectablePrefab = _getCollectablePrefab();

        // --- Entry guards ---
        if (noteSet == null)
        {
            Debug.LogWarning($"[TRK:BURST] OUTCOME=ABORT track={name} reason=noteSet_null maxToSpawn={maxToSpawn}");
            return;
        }
        if (collectablePrefab == null)
        {
            Debug.LogWarning($"[TRK:BURST] OUTCOME=ABORT track={name} reason=collectablePrefab_null noteSet={noteSet} maxToSpawn={maxToSpawn}");
            return;
        }
        if (controller == null || controller.noteVisualizer == null)
        {
            Debug.LogWarning($"[TRK:BURST] OUTCOME=ABORT track={name} reason=controller_or_noteVisualizer_null controllerNull={(controller == null)} noteVizNull={(controller != null && controller.noteVisualizer == null)} noteSet={noteSet} maxToSpawn={maxToSpawn}");
            return;
        }

        // --- Burst ID: choose exactly once; never change it mid-function ---
        int burstId = forcedBurstId > 0 ? forcedBurstId : ++_nextBurstId;
        if (forcedBurstId > 0) _nextBurstId = Mathf.Max(_nextBurstId, forcedBurstId);
        _setCurrentBurstId(burstId);

        // Sweep sibling tracks for stale placeholders from their own prior bursts
        if (controller.tracks != null && controller.noteVisualizer != null)
        {
            foreach (var sibling in controller.tracks)
            {
                if (sibling == null) continue;
                controller.noteVisualizer.CanonicalizeTrackMarkers(sibling, sibling.currentBurstId);
            }
        }

        int loopMultiplier = _getLoopMultiplier();

        if (GameFlowManager.VerboseLogging) Debug.Log($"[TRKDBG] {name} SpawnCollectableBurst: burstId={_getCurrentBurstId()} noteSet={noteSet} " +
                  $"stepCount={(noteSet?.GetStepList()?.Count ?? -1)} noteCount={(noteSet?.GetNoteList()?.Count ?? -1)} " +
                  $"loopMul={loopMultiplier} pendingExpand={_isExpansionPending()} MaxSpawnCount: {maxToSpawn}");

        var stepList = noteSet.GetStepList();
        var noteList = noteSet.GetNoteList();

        if (stepList == null || stepList.Count == 0)
        {
            Debug.LogWarning($"[TRK:BURST] OUTCOME=ABORT track={name} burstId={burstId} reason=stepList_empty");
            return;
        }
        if (noteList == null || noteList.Count == 0)
        {
            Debug.LogWarning($"[TRK:BURST] OUTCOME=ABORT track={name} burstId={burstId} reason=noteList_empty");
            return;
        }

        _setCurrentBurstArmed(true);
        _setCurrentBurstRemaining(0);

        int binSize = _getBinSize();

        // --- Step normalization: deduplicate and clamp to bin-local space ---
        int rawCount = stepList.Count;
        bool hadOutOfRange = false;
        var localSteps = new List<int>(rawCount);
        var seenLocal = new HashSet<int>();

        for (int i = 0; i < rawCount; i++)
        {
            int raw = stepList[i];
            if (raw < 0) continue;
            if (raw >= binSize) hadOutOfRange = true;
            int local = raw % binSize;
            if (seenLocal.Add(local)) localSteps.Add(local);
        }

        if (hadOutOfRange || localSteps.Count != rawCount)
            Debug.LogWarning($"[TRK:STEP_NORMALIZE] track={name} burstId={burstId} binSize={binSize} " +
                             $"rawSteps={rawCount} localUnique={localSteps.Count} hadOutOfRange={hadOutOfRange} " +
                             $"sampleRaw={string.Join(",", stepList.GetRange(0, Mathf.Min(8, rawCount)))} " +
                             $"sampleLocal={string.Join(",", localSteps.GetRange(0, Mathf.Min(8, localSteps.Count)))}");

        // --- Target bin: forcedTargetBin > expansion override > controller selection ---
        var expansionCtrl = _getExpansionCtrl();
        int targetBin;
        if (forcedTargetBin >= 0)
        {
            targetBin = Mathf.Clamp(forcedTargetBin, 0, Mathf.Max(0, loopMultiplier - 1));
            if (targetBin != forcedTargetBin)
                Debug.LogWarning($"[TRK:BURST] forcedTargetBin={forcedTargetBin} clamped to {targetBin} (loopMul={loopMultiplier}) track={name} burstId={burstId}");
        }
        else if (expansionCtrl != null && expansionCtrl.OverrideNextSpawnBin >= 0)
        {
            targetBin = expansionCtrl.ConsumeOverrideNextSpawnBin();
        }
        else
        {
            targetBin = _resolveTargetBinFromController();
        }

        // --- Expansion staging: target bin exceeds committed loop width ---
        if (targetBin >= loopMultiplier)
        {
            if (GameFlowManager.VerboseLogging) Debug.Log(
                $"[TRK:BURST] OUTCOME=STAGE_EXPAND track={name} burstId={burstId} " +
                $"targetBin={targetBin} loopMul={loopMultiplier} binSize={binSize} maxToSpawn={maxToSpawn}");

            var stagedBurst = new TrackExpansionController.PendingBurstData
            {
                noteSet = noteSet, maxToSpawn = maxToSpawn, burstId = burstId,
                originWorld = originWorld, repelFromWorld = repelFromWorld,
                burstImpulse = burstImpulse, spreadAngleDeg = spreadAngleDeg,
                spawnJitterRadius = spawnJitterRadius, placementMode = placementMode,
                trapSearchRadiusCells = trapSearchRadiusCells, trapBufferCells = trapBufferCells,
                intendedTargetBin = targetBin,
            };

            Vector3 voidPos = originWorld ?? repelFromWorld ?? _getHostPosition();
            bool staged = expansionCtrl.TryStageExpand(stagedBurst, targetBin, voidPos);

            if (staged)
            {
                _beginGravityVoidForPendingExpandIfEligible(voidPos);

                // Spawn the origin effect now, at DiscoveryTrackNode destruction time, rather than
                // waiting for the deferred commit at the next loop boundary — otherwise it only ever
                // appears for the first time right at that boundary, reading as a restart/recreate.
                SpawnOriginEffectIfNeeded(voidPos);

                foreach (var t in controller.tracks)
                {
                    if (GameFlowManager.VerboseLogging) Debug.Log($"[RECOMPUTE] Attempting to recompute track {t}");
                    if (t != null) controller.noteVisualizer.RecomputeTrackLayout(t);
                }
                return;
            }

            // Stage rejected (expansion already pending) — fall through to density spawn
            if (GameFlowManager.VerboseLogging) Debug.Log($"[TRK:BURST] STAGE_EXPAND rejected (already pending) → density spawn track={name} burstId={burstId}");
            targetBin = Mathf.Clamp(_getNextBinForSpawn(), 0, Mathf.Max(0, loopMultiplier - 1));
        }

        // --- Backfill empty bins before the target so they don't stay silent after ascension ---
        if (forcedTargetBin < 0)
            BackfillEmptyBins(noteSet, targetBin, maxToSpawn, originWorld, repelFromWorld,
                burstImpulse, spreadAngleDeg, spawnJitterRadius, placementMode,
                trapSearchRadiusCells, trapBufferCells);

        if (GameFlowManager.VerboseLogging) Debug.Log($"[TRK:BURST] OUTCOME=SPAWN_NOW track={name} burstId={burstId} targetBin={targetBin} loopMul={loopMultiplier} binSize={binSize} maxToSpawn={maxToSpawn}");

        // --- Step-sequenced spawning (the only spawn path) ---
        EnqueueCompositionSpawns(noteSet, localSteps, targetBin, binSize, maxToSpawn,
            originWorld, spawnJitterRadius, burstId, placementMode, trapSearchRadiusCells);
    }

    // Spawns a collectable for each preceding empty bin so they don't stay silent after ascension.
    // Only called for top-level (non-forced) bursts to prevent infinite recursion.
    private void BackfillEmptyBins(
        NoteSet noteSet, int targetBin, int maxToSpawn,
        Vector3? originWorld, Vector3? repelFromWorld,
        float burstImpulse, float spreadAngleDeg, float spawnJitterRadius,
        InstrumentTrack.BurstPlacementMode placementMode, int trapSearchRadiusCells, int trapBufferCells)
    {
        int loopMultiplier = _getLoopMultiplier();
        for (int b = 0; b < targetBin; b++)
        {
            if (b < loopMultiplier && !_hasAnyNoteInBin(b))
            {
                SpawnBurst(noteSet, maxToSpawn, -1,
                    originWorld, repelFromWorld, burstImpulse, spreadAngleDeg, spawnJitterRadius,
                    placementMode, trapSearchRadiusCells, trapBufferCells,
                    forcedTargetBin: b);
            }
        }
    }

    /// <summary>Destination cells of queued (not yet launched) notes — kept reachable by Cosmic Block doorways.</summary>
    public void GetPendingTargetCells(List<Vector2Int> outCells)
    {
        outCells.Clear();
        for (int i = 0; i < _pendingCompositionLaunches.Count; i++)
            outCells.Add(_pendingCompositionLaunches[i].targetCell);
    }

    /// <summary>
    /// Deterministic destination: absStep maps to the X column (0 = left edge, finalStep = right edge),
    /// pitch maps to the Y row across the NoteSet's note range (lowest = bottom, highest = top).
    /// Dust does not block — landing in dust is the intentional trapped-spawn case. The landing
    /// inset keeps it off the border wall, and the trap intent (MotifProfile.trappedNoteShare01)
    /// may nudge it into or out of dust within a few cells.
    /// </summary>
    private bool TryResolveSpawnDestinationCell(
        DrumTrack drumTrack,
        HashSet<Vector2Int> usedCellsThisBurst,
        int absStep,
        int finalStep,
        int note,
        NoteSet noteSet,
        TrapIntent trapIntent,
        int trapRadiusCells,
        bool avoidBorder,
        TrapBudgetLedger guidedLedger,
        out Vector2Int chosenCell,
        out Vector2Int musicalCellOut)
    {
        chosenCell = default;
        musicalCellOut = default;

        int w = drumTrack != null ? drumTrack.GetSpawnGridWidth() : 0;
        int h = drumTrack != null ? drumTrack.GetSpawnGridHeight() : 0;
        if (w <= 0 || h <= 0) return false;

        float cellWorld = Mathf.Max(0.001f, drumTrack.GetCellWorldSize());
        Vector2 halfExtents = Vector2.one * (cellWorld * 0.45f);

        // Landing inset: map into the interior so step 0 doesn't land in the left border wall
        // and a riff's top pitch doesn't land in the top border wall (TRAPPED_NOTES_AUDIT.md).
        // The bottom row has no border wall, so it stays in range.
        bool inset = MusicalLandingMapper.UsesInset(avoidBorder, w, h);
        var musicalCell = MusicalLandingMapper.Map(absStep, finalStep, note, noteSet, w, h, avoidBorder);
        musicalCellOut = musicalCell;
        int cx = musicalCell.x, cy = musicalCell.y;

        var spawnBlockedMask = _getSpawnBlockedMask();

        var dustGen = GameFlowManager.Instance != null ? GameFlowManager.Instance.dustGenerator : null;

        bool IsHardBlocked(Vector2Int gp)
        {
            if (usedCellsThisBurst != null && usedCellsThisBurst.Contains(gp)) return true;
            if (!Collectable.IsCellFreeStatic(gp)) return true;
            // Never inside a Cosmic Block (an indestructible wall).
            if (dustGen != null && dustGen.IsBlockAt(gp)) return true;
            // Never inside the record's vault (sealed until the motif completes).
            if (dustGen != null && dustGen.IsRecordVaultCell(gp)) return true;
            Vector2 wp = (Vector2)drumTrack.GridToWorldPosition(gp);
            return Physics2D.OverlapBox(wp, halfExtents * 2f, 0f, spawnBlockedMask) != null;
        }

        // Also reachable: a ship as wide as the widest active one can get there without
        // passing a Cosmic Block. Cached per frame by the generator, so a whole burst shares
        // one search.
        bool IsReachable(Vector2Int gp) => dustGen == null || dustGen.IsCellReachableForShips(gp);

        // With the inset on, a border dust cell is only a last resort (behind every interior cell).
        bool IsAvoidedBorder(Vector2Int gp) =>
            inset && (gp.x == 0 || gp.x == w - 1 || gp.y == h - 1) && dustGen != null && dustGen.HasDustAt(gp);

        Vector2Int? fallback = null;
        Vector2Int? borderFallback = null;

        // Scan outward from the exact cell; every same-column candidate beats any
        // one-column-away candidate so repeated notes stack vertically before drifting sideways.
        for (int adx = 0; adx < w; adx++)
        {
            for (int sx = 0; sx < (adx == 0 ? 1 : 2); sx++)
            {
                int x = cx + (sx == 0 ? adx : -adx);
                if (x < 0 || x >= w) continue;
                for (int ady = 0; ady < h; ady++)
                {
                    for (int sy = 0; sy < (ady == 0 ? 1 : 2); sy++)
                    {
                        int y = cy + (sy == 0 ? ady : -ady);
                        if (y < 0 || y >= h) continue;
                        var gp = new Vector2Int(x, y);
                        if (IsHardBlocked(gp)) continue;
                        if (!IsReachable(gp)) { fallback ??= gp; continue; }
                        if (IsAvoidedBorder(gp)) { borderFallback ??= gp; continue; }
                        chosenCell = guidedLedger != null ? ApplyTrapTarget(gp) : ApplyTrapIntent(gp);
                        return true;
                    }
                }
            }
        }

        if (borderFallback.HasValue)
        {
            chosenCell = borderFallback.Value;
            return true;
        }

        // Trap-share nudge: move the musical cell to the nearest cell (within trapRadiusCells)
        // that is buried in dust (Want) or open (Avoid), keeping every placement rule above.
        // No match in range → the musical cell stands.
        Vector2Int ApplyTrapIntent(Vector2Int musical)
        {
            if (trapIntent == TrapIntent.None || dustGen == null) return musical;
            bool want = trapIntent == TrapIntent.Want;
            // Want = a cell the note can be sealed in (enclosed, padding included); Avoid = open.
            bool IsBuried(Vector2Int gp) => want ? Sealable(dustGen, gp) : dustGen.HasDustAt(gp) && !dustGen.IsBlockAt(gp);
            if (IsBuried(musical) == want) return musical;

            int r = Mathf.Max(1, trapRadiusCells);
            Vector2Int best = musical;
            int bestD2 = int.MaxValue;
            for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
            {
                int d2 = dx * dx + dy * dy;
                if (d2 == 0 || d2 > r * r || d2 >= bestD2) continue;
                var gp = new Vector2Int(musical.x + dx, musical.y + dy);
                if (gp.x < 0 || gp.x >= w || gp.y < 0 || gp.y >= h) continue;
                if (IsBuried(gp) != want) continue;
                if (IsHardBlocked(gp) || IsAvoidedBorder(gp) || !IsReachable(gp)) continue;
                best = gp;
                bestD2 = d2;
            }
            return best;
        }

        // Tier-guided (MotifProfile.trapDifficultyTier): within the same radius, move to the cell
        // whose extraction cost best matches what the motif's trap budget wants for this note,
        // keeping every placement rule above. Never an Inaccessible cell; nothing valid in range →
        // the musical cell stands. Scoring is shared with the editor report (TrapTargetPlacer).
        Vector2Int ApplyTrapTarget(Vector2Int musical)
        {
            if (dustGen == null) return musical;
            var table = TrapDifficultyTable.Instance;
            TrapTargetPlacer.Choose(musical, trapRadiusCells, w, h, guidedLedger.WantedCost(),
                guidedLedger.TargetPerNote, guidedLedger.MaxSingleCost,
                table.displacementWeight, table.fallbackTolerance,
                // Sealed (buried) only where the note can be enclosed; elsewhere what it settles into.
                gp => dustGen.TryMeasureLanding(gp, Sealable(dustGen, gp), out var s) ? s : ExtractionSample.None,
                gp => !IsHardBlocked(gp) && !IsAvoidedBorder(gp) && IsReachable(gp),
                out var chosen, out _, out bool fallback);
            _lastGuidedFallback = fallback;
            return chosen;
        }

        // Nothing reachable anywhere: take the nearest open cell and open a ship-wide doorway
        // through the Cosmic Blocks to it.
        if (fallback.HasValue)
        {
            chosenCell = fallback.Value;
            dustGen?.OpenDoorwayTo(chosenCell);
            return true;
        }
        return false;
    }

    // -------------------------------------------------------------------------
    // Composition Mode: step-sequenced burst helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Pre-allocates grid cells for a burst and queues one PendingCompositionLaunch per step.
    /// Each collectable launches (with SFX) when the loop's step counter reaches its absStep.
    /// </summary>
    private void EnqueueCompositionSpawns(
        NoteSet noteSet,
        List<int> localSteps,
        int targetBin,
        int binSize,
        int maxToSpawn,
        Vector3? originWorld,
        float spawnJitterRadius,
        int burstId,
        InstrumentTrack.BurstPlacementMode placementMode = InstrumentTrack.BurstPlacementMode.Free,
        int trapSearchRadiusCells = 0)
    {
        string name = _getName();
        var gfm = GameFlowManager.Instance;
        var dustGen = gfm?.dustGenerator;
        var drumTrack = _getDrumTrack();
        int gridW = drumTrack != null ? drumTrack.GetSpawnGridWidth() : 0;
        int gridH = drumTrack != null ? drumTrack.GetSpawnGridHeight() : 0;

        if (gridW <= 0 || gridH <= 0 || dustGen == null || drumTrack == null)
        {
            _setCurrentBurstArmed(false);
            _setCurrentBurstRemaining(0);
            Debug.LogWarning($"[TRK:COMP] ABORT track={name} burstId={burstId} reason=grid_or_dust_invalid");
            return;
        }

        // Cells already promised to other notes: every track's queued (not yet launched) targets,
        // this track's earlier bursts included, and notes still in their arrival flight. Landed
        // notes are caught by Collectable.IsCellFreeStatic; without this, two tracks bursting
        // close together could pick the same destination cell.
        var usedCells = new HashSet<Vector2Int>();
        CollectReservedLandingCells(usedCells);
        _encloseUsedCells = usedCells;
        _burstPadCells.Clear();
        var usedAbsSteps = new HashSet<int>();
        int queued = 0;

        // Trap share (MotifProfile.trappedNoteShare01; the TrappedInDustNearOrigin placement
        // mode forces 1). Error diffusion with a random start spreads the buried notes evenly
        // through the burst while still hitting the share exactly over many notes.
        var motif = gfm != null && gfm.phaseTransitionManager != null ? gfm.phaseTransitionManager.currentMotif : null;
        float trapShare = motif != null ? motif.trappedNoteShare01 : -1f;
        int trapRadius = motif != null ? motif.trapNudgeRadiusCells : 3;
        if (placementMode == InstrumentTrack.BurstPlacementMode.TrappedInDustNearOrigin)
        {
            trapShare = 1f;
            if (trapSearchRadiusCells > 0) trapRadius = trapSearchRadiusCells;
        }
        float trapAccum = UnityEngine.Random.value;

        // Tier-guided (MotifProfile.trapDifficultyTier > 0) replaces the share above; the
        // TrappedInDustNearOrigin placement mode still forces Manual. One budget per motif run,
        // shared across tracks and bursts (InstrumentTrackController.GetTrapLedger).
        TrapBudgetLedger ledger = null;
        if (motif != null && motif.TrapMode == MotifProfile.TrapPlacementMode.Guided
            && placementMode != InstrumentTrack.BurstPlacementMode.TrappedInDustNearOrigin)
        {
            ledger = _getController()?.GetTrapLedger(motif);
            if (ledger != null && ledger.IsActive) trapShare = -1f;
            else ledger = null;
        }
        var prefabNote = _getCollectablePrefab() is GameObject pf && pf != null ? pf.GetComponent<Collectable>() : null;
        bool avoidBorder = prefabNote == null || prefabNote.Tuning == null || prefabNote.Tuning.arrivalFlight.landingAvoidsBorder;

        foreach (int step in localSteps)
        {
            if (maxToSpawn > 0 && queued >= maxToSpawn) break;

            int absStep = targetBin * binSize + step;
            if (!usedAbsSteps.Add(absStep)) continue;

            int note = _getNoteForPhaseAndRole(noteSet, step);
            int dur;
            float vel127;
            if (!noteSet.TryGetTemplateTimingAtStep(step, out dur, out vel127))
            {
                dur = 480;
                vel127 = 100f;
            }

            int finalStep = (targetBin + 1) * binSize;

            var intent = TrapIntent.None;
            if (trapShare >= 0f)
            {
                trapAccum += Mathf.Clamp01(trapShare);
                if (trapAccum >= 1f) { trapAccum -= 1f; intent = TrapIntent.Want; }
                else intent = TrapIntent.Avoid;
            }

            float wanted = ledger != null ? ledger.WantedCost() : -1f;
            _lastGuidedFallback = true; // stays true if placement never reached the guided nudge
            Vector2Int cell, musicalCell;
            float decidedCost;
            bool seal, encloseFailed = false;
            float padCostBump = 0f;
            Vector2Int[] padCells = null;
            Vector2Int? exitCell = null;
            using (s_trapPlaceMarker.Auto())
            {
                if (!TryResolveSpawnDestinationCell(drumTrack, usedCells, absStep, finalStep, note, noteSet,
                        intent, trapRadius, avoidBorder, ledger, out cell, out musicalCell)) continue;
                // Intentional traps (guided, or a share "want") that land in dust are sealed in —
                // if the cell is (or can be padded to be) enclosed; otherwise it lands as usual.
                seal = (ledger != null || intent == TrapIntent.Want) && dustGen.HasDustAt(cell) && !dustGen.IsBlockAt(cell);
                if (seal)
                {
                    usedCells.Add(cell); // a pad never goes on this note's own cell
                    if (dustGen.TryPlanTrapEnclosure(cell, MinEnclosedSides, TargetEnclosedSides, EncloseBlocked, _padScratch,
                            out var exit, out bool closedCheapest))
                    {
                        if (closedCheapest) padCostBump = dustGen.PadCarveCost;
                        exitCell = exit != cell ? exit : (Vector2Int?)null;
                        if (_padScratch.Count > 0)
                        {
                            padCells = _padScratch.ToArray();
                            foreach (var pc in padCells) { _burstPadCells.Add(pc); usedCells.Add(pc); } // no note lands on a pad
                        }
                        if (exitCell.HasValue) _burstPadCells.Add(exitCell.Value); // later pads keep it open
                    }
                    else { seal = false; encloseFailed = true; }
                }
                // Book the decision-time extraction cost (the budget's error diffusion runs on it).
                decidedCost = dustGen.TryMeasureLanding(cell, seal, out var decided) ? TrapTargetPlacer.CostOf(decided) : 0f;
                if (seal) decidedCost += padCostBump;
            }
            usedCells.Add(cell);
            bool guidedFallback = false;
            if (ledger != null)
            {
                guidedFallback = _lastGuidedFallback;
                ledger.Record(decidedCost, guidedFallback);
            }

            Vector3 targetWorld = drumTrack.GridToWorldPosition(cell);
            // Sealed trap notes land dead centre: jitter (up to 0.25 world units) pushed them toward
            // a neighbour cell, so the note read as sitting in that cell's dust (playtest 12-07).
            if (originWorld.HasValue && spawnJitterRadius > 0f && !seal)
                targetWorld += (Vector3)(UnityEngine.Random.insideUnitCircle * spawnJitterRadius);

            _pendingCompositionLaunches.Add(new PendingCompositionLaunch
            {
                absStep = absStep,
                note = note,
                duration = dur,
                velocity127 = vel127,
                originWorld = originWorld ?? _getHostPosition(),
                targetWorld = targetWorld,
                targetCell = cell,
                cellHasDust = dustGen.HasDustAt(cell),
                noteSet = noteSet,
                burstId = burstId,
                musicalCell = musicalCell,
                decidedCost = decidedCost,
                wantedCost = wanted,
                guidedFallback = guidedFallback,
                sealInDust = seal,
                padCells = padCells,
                exitCell = exitCell,
                encloseFailed = encloseFailed,
                padCostBump = padCostBump,
            });
            queued++;
        }

        _encloseUsedCells = null;
        _burstPadCells.Clear();

        if (queued <= 0)
        {
            _setCurrentBurstArmed(false);
            _setCurrentBurstRemaining(0);
            _raiseBurstCleared(burstId, false);
            Debug.LogWarning($"[TRK:COMP] EMPTY track={name} burstId={burstId}");

            // No notes queued means there's nothing left to wait for — end the void now
            // rather than leaving it stranded with no future OnCompositionStepFired event.
            _endGravityVoidForPendingExpandIfOwner?.Invoke();
            return;
        }

        // Burst bookkeeping (mirrors existing SPAWN_NOW path).
        _registerBurstState(burstId, queued, targetBin);
        _setCurrentBurstRemaining(queued);

        _setBinAllocated(targetBin, true);
        _advanceCursorPastBin(targetBin);

        // Subscribe to per-step events (idempotent).
        if (!_compositionStepListenerActive && drumTrack != null)
        {
            drumTrack.OnStepChanged += OnCompositionStepFired;
            _compositionStepListenerActive = true;
        }

        // Spawn the origin effect at DiscoveryTrackNode destruction time (now), not at first step launch.
        // No-op if an expansion-staged burst already spawned it earlier (see SpawnBurst's STAGE_EXPAND branch).
        SpawnOriginEffectIfNeeded(originWorld ?? _getHostPosition());

        if (GameFlowManager.VerboseLogging) Debug.Log($"[TRK:COMP] QUEUED track={name} burstId={burstId} count={queued} targetBin={targetBin}");
    }

    // Set by the guided nudge (TrapTargetPlacer's verdict) for the note being placed.
    private bool _lastGuidedFallback;

    private readonly List<Vector2Int> _reservedScratch = new List<Vector2Int>(32);

    private void CollectReservedLandingCells(HashSet<Vector2Int> into)
    {
        var tracks = _getController()?.tracks;
        if (tracks == null) return;
        foreach (var t in tracks)
        {
            if (t == null) continue;
            t.GetPendingSpawnCells(_reservedScratch);
            for (int i = 0; i < _reservedScratch.Count; i++) into.Add(_reservedScratch[i]);
            if (t.spawnedCollectables == null) continue;
            foreach (var go in t.spawnedCollectables)
                if (go != null && go.TryGetComponent<Collectable>(out var c) && c.TryGetArrivalTargetCell(out var cell))
                    into.Add(cell);
        }
    }

    // Instantiates the composition-burst origin VFX at the given position, unless one is
    // already alive for this track (idempotent — safe to call from both the immediate
    // spawn path and the expansion-staging path without double-spawning).
    private void SpawnOriginEffectIfNeeded(Vector3 effectPos)
    {
        var compositionSpawnEffectPrefab = _getCompositionSpawnEffectPrefab();
        if (_compositionSpawnEffect != null || compositionSpawnEffectPrefab == null) return;

        _compositionSpawnEffect = UnityEngine.Object.Instantiate(compositionSpawnEffectPrefab, effectPos, Quaternion.identity);
        var main = _compositionSpawnEffect.main;
        main.startColor = new ParticleSystem.MinMaxGradient(_getDisplayColor());
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.loop = true; // outlives its short authored cycle until the burst's manual Stop() ends it
        _compositionSpawnEffect.Play();
    }

    /// <summary>
    /// Fires when the drum transport advances a step. Launches any pending collectable
    /// whose absStep matches the current step index.
    /// </summary>
    private int _tutorialLastBurstId = int.MinValue;

    private void OnCompositionStepFired(int step, int leaderSteps)
    {
        var controller = _getController();
        var drumTrack = _getDrumTrack();
        var collectablePrefab = _getCollectablePrefab();
        var collectableParent = _getCollectableParent();

        for (int i = _pendingCompositionLaunches.Count - 1; i >= 0; i--)
        {
            var launch = _pendingCompositionLaunches[i];
            if (launch.absStep != step) continue;

            _pendingCompositionLaunches.RemoveAt(i);

            bool lastOfBurst = LogTrapLanding(launch, out var launchSample);

            var nv = controller?.noteVisualizer;

            // Instantiate collectable at the DiscoveryTrackNode origin.
            var go = UnityEngine.Object.Instantiate(collectablePrefab, launch.originWorld, Quaternion.identity, collectableParent);
            if (!go) continue;
            if (!go.TryGetComponent(out Collectable c)) { UnityEngine.Object.Destroy(go); continue; }

            c.burstId = launch.burstId;
            c.intendedStep = launch.absStep;
            c.intendedBin = _getBurstTargetBinOrZero(launch.burstId);
            _assignInstrumentTrack(c);
            c.spawnVelocity127 = launch.velocity127;
            c.SealInDustOnLanding = launch.sealInDust;
            c.SealPadCells = launch.sealInDust ? launch.padCells : null;
            c.SealExitCell = launch.sealInDust ? launch.exitCell : null;

            _hookCollectableDestroyHandler(c);
            _placeAndBindPlaceholderMarker(nv, c, launch.absStep, launch.burstId);

            _applyTrackVisuals(c);

            // SFX: play the authored note as the collectable launches (one-time MIDI playthrough).
            _playOneShotMidi(launch.note, launch.velocity127, launch.duration);

            // Begin intro flight from origin to grid cell.
            _scratchSteps.Clear();
            _scratchSteps.Add(launch.absStep);
            _beginSpawnArrival(c, launch.originWorld, launch.targetWorld, launch.note, launch.duration, launch.noteSet, _scratchSteps);

            _spawnedCollectables.Add(go);

            // Stage 5 telemetry: follow the note through landing, settle and catch.
            var gfmT = GameFlowManager.Instance;
            var motifT = gfmT != null && gfmT.phaseTransitionManager != null ? gfmT.phaseTransitionManager.currentMotif : null;
            TrapTelemetry.OnLaunch(c, motifT != null ? motifT.motifId : "?", _getName(), launch.burstId, launch.targetCell, launchSample);
            if (lastOfBurst) TrapTelemetry.OnBurstLaunched(_getName(), launch.burstId);

            // Tutorial callout: the first note of each burst to launch.
            if (launch.burstId != _tutorialLastBurstId)
            {
                _tutorialLastBurstId = launch.burstId;
                TutorialEvents.RaiseFirstNoteSpawned(c);
            }
        }

        // Unsubscribe once all pending launches have fired.
        if (_pendingCompositionLaunches.Count == 0 && _compositionStepListenerActive)
        {
            if (drumTrack != null) drumTrack.OnStepChanged -= OnCompositionStepFired;
            _compositionStepListenerActive = false;
            _canonicalizeOwnMarkers();

            if (_compositionSpawnEffect != null)
            {
                _compositionSpawnEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                _compositionSpawnEffect = null;
            }

            // The final queued note (across any concurrently active bursts for this track)
            // has now ejected. If this track is still the gravity void's owner, end it here
            // rather than at expansion-commit time so the void persists through the whole
            // burst instead of vanishing before the notes finish launching.
            _endGravityVoidForPendingExpandIfOwner?.Invoke();
        }
    }

    /// <summary>
    /// [TRAP] telemetry (TRAPPED_NOTES_AUDIT.md). Measured at launch, against the dust as it
    /// stands before the flight carves its tunnel. trapped/carveCost/avgDepth/maxCost are the
    /// predicted END state ([TRAP:SETTLE] checks it): a sealed note (sealedIn, an intentional
    /// trap) stays buried in its landing cell's dust; any other note's landing cell is held open,
    /// so the ship only has to touch it (sealed = such notes left in an open pocket).
    /// buried = notes that landed in dust; rawCost = the dust-included cost of every note. Per-note lines are verbose-only;
    /// one summary line per burst is always logged.
    /// </summary>
    /// <returns>True when this was the burst's last queued note.</returns>
    private bool LogTrapLanding(PendingCompositionLaunch launch, out ExtractionSample launchSample)
    {
        launchSample = ExtractionSample.None;
        var dustGen = GameFlowManager.Instance != null ? GameFlowManager.Instance.dustGenerator : null;
        if (dustGen == null) return false;

        if (!_trapStatsByBurst.TryGetValue(launch.burstId, out var stats))
            _trapStatsByBurst[launch.burstId] = stats = new TrapBurstStats();

        var cell = launch.targetCell;
        bool border = dustGen.IsBorderCell(cell);
        // Prediction = what the note settles into (landing cell held open; the ship only has to
        // touch it). Raw = the cell as it stands at launch, dust included (pre-12-07 model).
        dustGen.TryMeasureLanding(cell, launch.sealInDust, out var settled);
        dustGen.TryMeasureExtraction(cell, out var raw);
        launchSample = settled;
        var kind = settled.kind;
        bool trapped = settled.IsTrapped;
        int depth = trapped ? settled.depthCells : 0;
        float cost = TrapTargetPlacer.CostOf(settled) + (trapped && launch.sealInDust ? launch.padCostBump : 0f);
        bool landedInDust = raw.kind == ExtractionKind.Buried;
        float rawCost = TrapTargetPlacer.CostOf(raw);
        float disp = Vector2Int.Distance(launch.musicalCell, cell);
        var role = landedInDust ? dustGen.GetCellTerritoryRole(cell) : MusicalRole.None;

        stats.notes++;
        if (cell != launch.musicalCell) stats.moved++;
        stats.dispSum += disp;
        stats.maxDisp = Mathf.Max(stats.maxDisp, disp);
        if (launch.wantedCost >= 0f)
        {
            stats.guidedNotes++;
            stats.wantedSum += launch.wantedCost;
            stats.decidedSum += launch.decidedCost;
            if (launch.guidedFallback) stats.guidedFallbacks++;
        }
        if (kind == ExtractionKind.Inaccessible) stats.inaccessible++;
        if (landedInDust) stats.buried++;
        if (launch.sealInDust) stats.sealedIn++;
        if (launch.padCells != null) stats.padPlanned += launch.padCells.Length;
        if (launch.encloseFailed) stats.encloseFailed++;
        stats.rawCostSum += rawCost;
        if (trapped)
        {
            stats.trapped++;
            if (kind == ExtractionKind.SealedPocket) stats.sealedPocket++;
            stats.depthSum += depth;
            stats.costSum += cost;
            stats.maxCost = Mathf.Max(stats.maxCost, cost);
            if (border) stats.border++;
            string label = !landedInDust ? "Pocket" : role == MusicalRole.None ? "Filler" : role.ToString();
            stats.roles += (stats.roles.Length > 0 ? "," : "") + label;
        }

        if (GameFlowManager.VerboseLogging) Debug.Log(
            $"[TRAP] track={_getName()} burstId={launch.burstId} step={launch.absStep} cell={cell} " +
            $"trapped={trapped} kind={kind} landedInDust={landedInDust} sealIn={launch.sealInDust} pads={(launch.padCells != null ? launch.padCells.Length : 0)} encloseFailed={launch.encloseFailed} border={border} role={(landedInDust ? role.ToString() : "-")} depth={depth} cost={cost:0.0} rawCost={rawCost:0.0} " +
            $"musical={launch.musicalCell} final={cell} disp={disp:0.0} costDecide={launch.decidedCost:0.0} costLaunch={cost:0.0}" +
            (launch.wantedCost >= 0f ? $" wanted={launch.wantedCost:0.0} fallback={launch.guidedFallback}" : ""));

        for (int i = 0; i < _pendingCompositionLaunches.Count; i++)
            if (_pendingCompositionLaunches[i].burstId == launch.burstId) return false; // more to come

        _trapStatsByBurst.Remove(launch.burstId);
        var motif = GameFlowManager.Instance.phaseTransitionManager != null ? GameFlowManager.Instance.phaseTransitionManager.currentMotif : null;
        Debug.Log(
            $"[TRAP] burst motif={(motif != null ? motif.motifId : "?")} track={_getName()} burstId={launch.burstId} " +
            $"notes={stats.notes} trapped={stats.trapped} border={stats.border} " +
            $"avgDepth={(stats.trapped > 0 ? (float)stats.depthSum / stats.trapped : 0f):0.0} " +
            $"carveCost={stats.costSum:0.0} roles=[{stats.roles}] " +
            $"buried={stats.buried} sealed={stats.sealedPocket} sealedIn={stats.sealedIn} padPlanned={stats.padPlanned} encloseFailed={stats.encloseFailed} inaccessible={stats.inaccessible} rawCost={stats.rawCostSum:0.0} " +
            $"maxCost={stats.maxCost:0.0} footprint={dustGen.ExtractionFootprintCells} " +
            $"moved={stats.moved} avgDisp={stats.dispSum / Mathf.Max(1, stats.notes):0.00} maxDisp={stats.maxDisp:0.0}" +
            GuidedSuffix(stats, motif));
        return true;
    }

    // Tier-guided fields of the [TRAP] burst line: mode, tier, this burst's wanted vs decided cost
    // sums, fallbacks, and the motif run's budget so far (target vs achieved per note).
    private string GuidedSuffix(TrapBurstStats stats, MotifProfile motif)
    {
        var mode = motif != null ? motif.TrapMode : MotifProfile.TrapPlacementMode.Natural;
        if (stats.guidedNotes == 0) return $" mode={mode}";
        var ledger = _getController()?.GetTrapLedger(motif);
        string run = ledger != null && ledger.IsActive
            ? $" target={ledger.TargetPerNote:0.0} achieved={ledger.AchievedPerNote:0.00} runNotes={ledger.NotesPlaced} runFallbacks={ledger.Fallbacks}"
            : "";
        return $" mode={mode} tier={TrapDifficultyTable.Instance.Label(motif.trapDifficultyTier)} " +
               $"wanted={stats.wantedSum:0.0} decided={stats.decidedSum:0.0} fallback={stats.guidedFallbacks}/{stats.guidedNotes}{run}";
    }

    /// <summary>
    /// Clears any queued launches and unsubscribes the step listener. Called when in-flight
    /// collectables are force-despawned (e.g. scene/track reset).
    /// </summary>
    public void ClearPendingLaunches()
    {
        _pendingCompositionLaunches.Clear();
        _trapStatsByBurst.Clear();
        var drumTrack = _getDrumTrack();
        if (_compositionStepListenerActive && drumTrack != null)
        {
            drumTrack.OnStepChanged -= OnCompositionStepFired;
            _compositionStepListenerActive = false;
        }
        if (_compositionSpawnEffect != null)
        {
            _compositionSpawnEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            _compositionSpawnEffect = null;
        }
    }
}
