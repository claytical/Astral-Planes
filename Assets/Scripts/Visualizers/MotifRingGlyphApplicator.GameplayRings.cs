using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ── Gameplay ring API ────────────────────────────────────────────────────
public partial class MotifRingGlyphApplicator
{
    // Called by SuperNodeTrackNode.Collect() before InstantFillAllBins fires OnBinFilled.
    // Ring spawning for the new bins happens via the OnBinFilled event path — not via any
    // explicit SpawnBinRing loop here.
    public void SetSuperNodeMode(bool active) => _superNodeMode = active;

    /// <summary>
    /// Called when the vehicle collides with this ring's collider. Breaks whichever pending note's
    /// preview tether landing point is closest to the collision contact point: retracts/destroys
    /// the tether, cancels its dot-launch, and removes the note from the loop so it's neither heard
    /// again nor included in the ring's eventual persisted record. Returns false (no-op) if no
    /// tether is currently pending.
    /// </summary>
    /// <remarks>
    /// _pendingRingNotes is shared across every bin/track currently mid-deformation (this
    /// applicator represents the whole ring stack behind one collider, not one ring each) — so
    /// picking by proximity to the actual contact point, rather than always the oldest entry,
    /// is what keeps a hit on one ring from breaking a note that belongs to a different bin.
    /// </remarks>
    public bool TryBreakNextPendingTether(Vector3 contactPoint)
    {
        if (_pendingRingNotes.Count == 0) return false;

        int bestIdx = NearestPendingIndex(contactPoint);

        var entry = _pendingRingNotes[bestIdx];
        _pendingRingNotes.RemoveAt(bestIdx);
        entry.CancelFlag[0] = true;
        entry.OnCancelled?.Invoke();

        // Capture break-effect positions before the tether/anchor retract out from under them.
        Vector3? markerPos = entry.Tether != null && entry.Tether.start != null ? entry.Tether.start.position : (Vector3?)null;
        Vector3? anchorPos = entry.Anchor != null ? entry.Anchor.transform.position : (Vector3?)null;

        if (entry.Tether != null) entry.Tether.RetractAndDestroy(GameCfg.noteTetherTransitionDuration);
        // Keep the anchor (the tether's 'end') alive through the retract animation — destroying
        // it now would null 'end' with no rebind info, tripping NoteTether's own "hopeless"
        // self-destruct on the next frame before the retract can play.
        if (entry.Anchor != null) Destroy(entry.Anchor, GameCfg.noteTetherTransitionDuration);

        entry.Track?.RemovePersistentNoteAtStep(entry.Step);
        noteVisualizer?.RemoveCommittedMarkerAtStep(entry.Track, entry.Step);

        PlayBreakShake();
        if (tetherBreakEffectPrefab != null)
        {
            if (markerPos.HasValue) SpawnBreakEffect(markerPos.Value, entry.Track);
            if (anchorPos.HasValue) SpawnBreakEffect(anchorPos.Value, entry.Track);
        }

        return true;
    }

    // Pending note whose ring-side anchor is closest to the contact point (0 if none have anchors).
    private int NearestPendingIndex(Vector3 contactPoint)
    {
        int bestIdx = 0;
        float bestDistSqr = float.MaxValue;
        for (int i = 0; i < _pendingRingNotes.Count; i++)
        {
            var anchor = _pendingRingNotes[i].Anchor;
            if (anchor == null) continue;
            float d = (anchor.transform.position - contactPoint).sqrMagnitude;
            if (d < bestDistSqr) { bestDistSqr = d; bestIdx = i; }
        }
        return bestIdx;
    }

    /// <summary>
    /// Too-soft ring bump (docs/audits/LEGIBILITY_AUDIT.md C5): if a note is pending, pluck the tether that a
    /// harder hit would break and return true — the caller skips the denial shake, which is now
    /// reserved for "nothing to break". Changes no state.
    /// </summary>
    public bool TryPluckNearestPendingTether(Vector3 contactPoint)
    {
        if (_pendingRingNotes.Count == 0) return false;
        var entry = _pendingRingNotes[NearestPendingIndex(contactPoint)];
        if (entry.Tether == null) return false;
        entry.Tether.Pluck();
        return true;
    }

    /// <summary>
    /// Gracefully retracts every still-pending note tether (preview tethers whose notes haven't
    /// departed yet) instead of leaving them to the deformation coroutines' normal onDepart timing.
    /// Called right as the ring begins its end-of-motif spin so tethers detach in sync with the
    /// record turning, rather than lingering or vanishing abruptly. Unlike TryBreakNextPendingTether,
    /// this doesn't remove notes from the persistent loop or play break effects — the notes already
    /// completed; only their in-flight preview visuals are being wound down.
    /// </summary>
    // Bumped on every detach so a DeformBinRingCoroutine still building its tethers (it spreads
    // them over a few frames) stops creating new ones once the record starts leaving.
    private int _tetherDetachGeneration;

    // Tethers created per frame by DeformBinRingCoroutine. Each one is an anchor GameObject, an
    // instantiated tether and a shimmer ParticleSystem; a full bin built them all in one frame.
    private const int kTethersPerFrame = 4;

    public void DetachPendingRingTethers(float retractDuration)
    {
        _tetherDetachGeneration++;
        if (_pendingRingNotes.Count == 0) return;

        foreach (var entry in _pendingRingNotes)
        {
            entry.CancelFlag[0] = true;
            entry.OnCancelled?.Invoke();
            if (entry.Tether != null) entry.Tether.RetractAndDestroy(retractDuration);
            if (entry.Anchor != null) Destroy(entry.Anchor, retractDuration);
        }
        _pendingRingNotes.Clear();
    }

    /// <summary>
    /// Heartbeat flash at a recorded note's dent on its gameplay ring, fired when that note plays
    /// in the loop (CosmicBlockField, alongside its Cosmic Block and timeline marker). No-op while
    /// the ring stack is hidden (scaled to zero between deformations) or leaving.
    /// </summary>
    public void FlashDent(MusicalRole role, int binIndex, int stepAbs, int binSteps)
    {
        if (config == null || _gameplayFadingOut) return;
        if (transform.lossyScale.sqrMagnitude < 0.0001f) return;

        int ringIdx = _gameplayRings.FindIndex(r => r.BinIndex == binIndex && r.Role == role);
        if (ringIdx < 0) return;
        var ring = _gameplayRings[ringIdx];
        if (ring.Root == null || !ring.Root.activeInHierarchy) return;

        // Same placement math as DeformBinRingCoroutine's tugLocal.
        binSteps = Mathf.Max(1, binSteps);
        int   localStep = MathUtil.PosMod(stepAbs, binSteps);
        float outerR    = RingInnerRadius(ringIdx) + config.ringThickness;
        float tugR      = outerR * (1f - config.tugDepthFraction);
        float angle     = localStep / (float)binSteps * Mathf.PI * 2f
            + config.ringStartAngleOffset + MotifRingGlyphGenerator.RingOrdinalAngleJitter(ring.RingOrdinal);
        var worldPos = ring.Root.transform.TransformPoint(
            new Vector3(Mathf.Cos(angle) * tugR, Mathf.Sin(angle) * tugR, 0f));

        SpawnDentFirework(ring, worldPos);
    }

    // The spark at a note's dent: the playback firework (parented so it stays glued to the spinning
    // dent, sized for the current camera zoom), or a swelling dot if no firework is wired.
    private void SpawnDentFirework(RingEntry ring, Vector3 worldPos)
    {
        if (ring.Root == null) return;
        if (notePlaybackFireworkPrefab != null)
        {
            var go = Instantiate(notePlaybackFireworkPrefab, worldPos, Quaternion.identity, ring.Root.transform);
            var ps = go.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.startColor = ring.BaseColor;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
                if (psRenderer != null) psRenderer.sortingOrder = TravelDotSortingOrder;
            }
            MatchParticlesToZoom(go);
        }
        else if (noteTravelDotPrefab != null)
        {
            StartCoroutine(FlashDotRoutine(worldPos, ring.Root.transform, ring.BaseColor));
        }
    }

    // Fallback heartbeat when no firework prefab is wired: a travel dot that swells and fades.
    private IEnumerator FlashDotRoutine(Vector3 worldPos, Transform parent, Color color)
    {
        var go = Instantiate(noteTravelDotPrefab, worldPos, Quaternion.identity, parent);
        float baseScale = GameCfg.noteDotRadius * 2f;
        var sr = go.GetComponentInChildren<SpriteRenderer>();
        var lr = go.GetComponentInChildren<LineRenderer>();
        const float dur = 0.35f;
        float t = 0f;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / dur);
            var c = color; c.a = 1f - u;
            if (sr != null) sr.color = c;
            if (lr != null) lr.startColor = lr.endColor = c;
            // Ring-local like TravelNoteDot's applicator-local scale, so it matches the travel dot's size.
            go.transform.localScale = Vector3.one * (baseScale * Mathf.Lerp(1.6f, 0.8f, u));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void SpawnBreakEffect(Vector3 worldPos, InstrumentTrack track)
    {
        var go = Instantiate(tetherBreakEffectPrefab, worldPos, Quaternion.identity);
        var ps = go.GetComponentInChildren<ParticleSystem>();
        if (ps != null && track != null)
        {
            var main = ps.main;
            main.startColor = track.DisplayColor;
        }
    }

    /// <summary>
    /// Spawn one flat circle ring for a just-completed bin. Deformation fires
    /// separately via <see cref="BeginBinRingDeformation"/> when the playhead
    /// reaches the bin's start step.
    /// </summary>
    public void SpawnBinRing(MusicalRole role, int binIndex, Color color, int totalSteps)
    {
        if (config == null) return;

        EnsureRingCollider();

        // A bin can empty (its last pending note broken via TryBreakNextPendingTether, which
        // un-fills the bin so BinFrontierAllocator offers it again) and later refill, re-firing
        // OnBinFilled → SpawnBinRing for the same (binIndex, role). Replace that stale entry in
        // place instead of appending a duplicate, so stacking radii stay consistent and
        // BeginBinRingDeformation's FindIndex targets the fresh ring instead of the old one.
        int existingIdx = _gameplayRings.FindIndex(r => r.BinIndex == binIndex && r.Role == role);
        int idx = existingIdx >= 0 ? existingIdx : _gameplayRings.Count;
        if (existingIdx >= 0) DestroyEntry(_gameplayRings[existingIdx]);

        float innerR = RingInnerRadius(idx);
        float outerR = innerR + config.ringThickness;
        int   segs   = Mathf.Max(16, config.segments);
        float lineW  = GameplayLineWidth();

        var entry = BuildRingEntry($"GameplayRing_Bin{binIndex}_{role}",
            innerR, outerR, segs, color, role, binIndex,
            new List<MotifSnapshot.NoteEntry>(), totalSteps,
            contourWidthOverride: lineW, ringOrdinal: idx,
            // Same thin guide band as the placeholder rings, so a recorded ring reads as an
            // annulus line (with its note dips), not a solid band of colour.
            fillBandWidth: lineW);
        entry.LocalLineWidth = lineW;
        _lineWidthScale = -1f; // re-apply line widths at the current scale (LateUpdate)
        if (existingIdx >= 0) _gameplayRings[existingIdx] = entry;
        else _gameplayRings.Add(entry);

        var   drum            = Drum;
        float stepDurationSec = 0f;
        drum?.TryGetNextBaseStepDsp(out _, out stepDurationSec);
        int   drumTotalSteps  = drum != null ? drum.totalSteps : totalSteps;
        float binDurationSec  = drumTotalSteps * stepDurationSec;
        float rotDeg          = binDurationSec > 0.01f ? 360f / binDurationSec : 120f;
        if (idx % 2 == 1) rotDeg = -rotDeg;

        StartCoroutine(AnimateMeshFill(
            entry.FillMesh, entry.FullTris, segs, delay: 0f, config.ringDrawInDuration));

        // Draw in the flat circle contour, then rotate persistently.
        StartCoroutine(AnimateSingleRing(
            entry.Contour, entry.ContourPoints,
            0f, config.ringDrawInDuration,
            entry.Root.transform, rotDeg,
            shouldStop: () => _gameplayFadingOut));

        // Reset deformation count when the record was hidden — starts a fresh session.
        if (transform.localScale.sqrMagnitude < 0.0001f)
            _pendingDeformationCount = 0;

        int totalRingCount = _gameplayRings.Count + _remainingRings.Count;
        RefreshPlayAreaFit(totalRingCount);
        UpdateBackgroundDiscRadii(_gameplayRings.Count, totalRingCount);
        EnableRingColliderAndPhase();
    }

    // The collider follows the visible, flat ring stack: enable it (sized to the current stack)
    // only when the stack is shown at full scale, and let any ship it just engulfed phase out.
    private void EnableRingColliderAndPhase()
    {
        EnsureRingCollider();
        if (_gameplayRings.Count == 0) return;
        _ringCollider.enabled = true;
        UpdateRingColliderRadius(_gameplayRings.Count);
        ResyncRingColliderPose();
        PhaseVehiclesInsideRing();
    }

    // Physics2D.autoSyncTransforms is off, and moves made while the collider was disabled (the
    // record placed in its vault at motif start) don't reach its shape: re-enabled, it came back at
    // its last synced pose — the play-area centre where the previous record was shown — and stayed
    // there while the record sat still, so a ship far from the record "touched" it (collision and
    // proximity collects both fired). Force the shape onto the record's live transform.
    private void ResyncRingColliderPose()
    {
        if (_ringCollider == null || !_ringCollider.enabled) return;
        Physics2D.SyncTransforms();
        if (RingColliderInSync()) return;

        Vector2 stale = _ringCollider.bounds.center;
        // Mark the transform changed (a same-value write may be ignored) and rebuild the shape.
        Vector3 p = transform.position;
        transform.position = p + new Vector3(0.0001f, 0f, 0f);
        transform.position = p;
        _ringCollider.enabled = false;
        _ringCollider.enabled = true;
        Physics2D.SyncTransforms();
        Debug.LogWarning($"[RECORD:DESYNC] ring collider was at {stale}, record at {(Vector2)p} — " +
                         $"resynced to {(Vector2)_ringCollider.bounds.center} (inSync={RingColliderInSync()}).", this);
    }

    /// <summary>
    /// True when the ring collider's physics shape is centred on the record's transform. Collect
    /// paths check this so a stale shape can never collect a record the ship isn't touching.
    /// </summary>
    public bool RingColliderInSync()
    {
        if (_ringCollider == null) return false;
        float tol = Mathf.Max(0.02f, _ringCollider.bounds.extents.x * 0.1f);
        return ((Vector2)_ringCollider.bounds.center - (Vector2)transform.position).sqrMagnitude <= tol * tol;
    }

    // The stack snaps to near-full play-area height when a bin completes, so it routinely appears
    // on top of a ship. Box2D can't cleanly resolve a body fully inside a solid collider, and any
    // contact would fire Vehicle.Damage.cs's ring-hit handler — so overlapping ships (including
    // ones straddling the rim) ignore the ring and render ghosted until they drive out on their
    // own (Vehicle.RingPhase.cs). No teleport: movement stays predictable regardless of dust.
    private void PhaseVehiclesInsideRing()
    {
        if (_ringCollider == null || !_ringCollider.enabled) return;
        var vehicles = GameRefs.Vehicles;
        if (vehicles == null) return;

        Vector2 center = _ringCollider.bounds.center;
        float   radius = _ringCollider.bounds.extents.x;
        foreach (var v in vehicles)
            if (v != null && v.OverlapsCircle(center, radius)) v.BeginRingPhase(_ringCollider);
    }

    /// <summary>
    /// Fire the drum-step-synced deformation sequence for the ring that was
    /// spawned for <paramref name="binIndex"/>. Called by BinRingController
    /// when the playhead reaches the bin's start step.
    /// </summary>
    public void BeginBinRingDeformation(int binIndex, List<MotifSnapshot.NoteEntry> notes,
        int totalSteps, InstrumentTrack track, MusicalRole role, Color color)
    {
        // Match on both binIndex AND role — multiple roles can share the same binIndex.
        int ringIdx = _gameplayRings.FindIndex(r => r.BinIndex == binIndex && r.Role == role);
        if (ringIdx < 0 || config == null) return;

        // A new bin is starting to deform — cancel any leftover hide/scale-down from a
        // previous bin so it can't shrink the stack out from under these incoming notes.
        if (_gameplayHideCoroutine != null)
        {
            StopCoroutine(_gameplayHideCoroutine);
            _gameplayHideCoroutine = null;
        }

        float innerR = RingInnerRadius(ringIdx);
        float outerR = innerR + config.ringThickness;
        _pendingDeformationCount++;
        StartCoroutine(DeformBinRingCoroutine(
            _gameplayRings[ringIdx], notes, totalSteps, track, role, color, outerR));
    }

    private IEnumerator DeformBinRingCoroutine(
        RingEntry ring, List<MotifSnapshot.NoteEntry> notes,
        int totalSteps, InstrumentTrack track, MusicalRole role, Color color, float outerR)
    {
        if (ring.Root == null) { _pendingDeformationCount--; yield break; }

        int   binSteps    = Mathf.Max(1, totalSteps);
        var   drumRef     = Drum;
        int   leaderSteps = drumRef != null ? drumRef.GetLeaderSteps() : binSteps;

        float stepDur = 0f;
        drumRef?.TryGetNextBaseStepDsp(out _, out stepDur);
        int leadSteps = stepDur > 0.001f
            ? Mathf.Max(1, Mathf.RoundToInt(GameCfg.noteTravelDuration / stepDur))
            : FallbackLeadSteps;

        float tugR = outerR * (1f - config.tugDepthFraction);

        var sortedNotes = notes == null
            ? new List<MotifSnapshot.NoteEntry>()
            : notes.OrderBy(n => n.Step % leaderSteps).ToList();

        var      revealedNotes = new List<MotifSnapshot.NoteEntry>();
        Coroutine contourTween = null;
        // True only while a contour tween is actually in flight — NOT "every note has landed at
        // least once." A note broken via TryBreakNextPendingTether never reaches onLaunch, so if
        // every note in the bin ends up cancelled (trivially true for a 1-note bin), no tween
        // ever starts; this must default to "nothing to settle," not "permanently unsettled" —
        // the old inverted flag (start false, wait to become true) hung this coroutine forever
        // whenever a bin's only note(s) were all broken rather than landed.
        bool      contourTweenActive = false;
        int       cancelledCount = 0; // notes broken by the vehicle never reach onLaunch

        // shouldStop: only hard-clear kills deformation; spin-off lets it finish naturally.
        System.Func<bool> shouldStop = () => ring.Root == null;
        int detachGeneration = _tetherDetachGeneration;
        int tethersThisFrame = 0;

        foreach (var note in sortedNotes)
        {
            if (shouldStop()) break;
            if (tethersThisFrame >= kTethersPerFrame)
            {
                tethersThisFrame = 0;
                yield return null;
                if (shouldStop()) break;
            }

            int   localStep      = note.Step % binSteps;
            float angle          = localStep / (float)binSteps * Mathf.PI * 2f
                + config.ringStartAngleOffset + MotifRingGlyphGenerator.RingOrdinalAngleJitter(ring.RingOrdinal);
            var   tugLocal       = new Vector3(Mathf.Cos(angle) * tugR, Mathf.Sin(angle) * tugR, 0f);

            Transform markerTr = null;
            if (noteVisualizer?.noteMarkers != null && track != null)
                noteVisualizer.noteMarkers.TryGetValue((track, note.Step), out markerTr);

            // Preview tether: grows in from the note's timeline marker to its future landing spot
            // on the ring. Built kTethersPerFrame per frame, so a full bin's tethers appear over
            // a few frames instead of all in one; none are built once the record has detached. Retracts and self-destroys once the note's step is
            // reached (see onDepart below), in sync with its travel dot's departure/arrival.
            NoteTether tether = null;
            GameObject tetherAnchor = null;
            if (noteVisualizer?.noteTetherPrefab != null && track != null && detachGeneration == _tetherDetachGeneration)
            {
                tethersThisFrame++;
                var ringLocalPos = new Vector3(Mathf.Cos(angle) * outerR, Mathf.Sin(angle) * outerR, 0f);
                tetherAnchor = new GameObject($"TetherAnchor_Bin{ring.BinIndex}_Step{note.Step}");
                tetherAnchor.transform.SetParent(ring.Root.transform, worldPositionStays: false);
                tetherAnchor.transform.localPosition = ringLocalPos;

                var tetherGo = Instantiate(noteVisualizer.noteTetherPrefab);
                tether = tetherGo.GetOrAddComponent<NoteTether>();
                tether.SetEndpoints(markerTr, tetherAnchor.transform, note.TrackColor);
                // The marker may not be registered in noteVisualizer.noteMarkers yet — this
                // resolves it immediately if it already exists, otherwise NoteTether polls for
                // it indefinitely (see NoteTether.Update()), so a lagging marker never silently
                // drops the preview the way a fixed-timeout wait here would.
                tether.BindStartByStep(track, note.Step, noteVisualizer);
                tether.GrowIn(GameCfg.noteTetherTransitionDuration);
            }

            var capturedNote = note;
            var capturedTether = tether;
            var capturedAnchor = tetherAnchor;

            // While this note's tether is live (not yet departed), the vehicle can break it by
            // colliding with the ring — see TryBreakNextPendingTether.
            PendingRingNote pendingEntry = null;
            if (tether != null)
            {
                pendingEntry = new PendingRingNote
                {
                    Tether      = tether,
                    Anchor      = tetherAnchor,
                    Track       = track,
                    Step        = note.Step,
                    CancelFlag  = new bool[1],
                    OnCancelled = () => cancelledCount++,
                };
                _pendingRingNotes.Add(pendingEntry);
            }

            StartCoroutine(WaitAndLaunchDot(
                ring.Root.transform, tugLocal, note.TrackColor,
                markerTr, outerR, angle,
                drumRef, note.Step, leadSteps, GameCfg.noteTravelDuration, shouldStop,
                isCancelled: pendingEntry != null ? () => pendingEntry.CancelFlag[0] : null,
                onDepart: () =>
                {
                    if (pendingEntry != null) _pendingRingNotes.Remove(pendingEntry);
                    if (capturedTether != null) capturedTether.RetractAndDestroy(GameCfg.noteTravelDuration);
                    if (capturedAnchor != null) Destroy(capturedAnchor, GameCfg.noteTravelDuration);
                },
                onLaunch: () =>
                {
                    revealedNotes.Add(capturedNote);
                    if (OnNoteRecordedToRing != null)
                    {
                        Vector3 dentWorld = ring.Root != null
                            ? ring.Root.transform.TransformPoint(tugLocal)
                            : transform.position;
                        OnNoteRecordedToRing.Invoke(role, color, ring.BinIndex, capturedNote, dentWorld);
                    }
                    var targetPoly = MotifRingGlyphGenerator.GenerateSingleRingAtRadius(
                        role, ring.BinIndex, color, revealedNotes, binSteps, outerR, config, ring.RingOrdinal);
                    var targetPts = targetPoly?.Points;
                    if (targetPts != null)
                    {
                        contourTweenActive = true;
                        if (contourTween != null) StopCoroutine(contourTween);
                        contourTween = StartCoroutine(
                            TweenContour(ring.Contour, targetPts, GameCfg.noteTravelDuration,
                                onComplete: () => contourTweenActive = false));
                    }
                }));
        }

        while (contourTweenActive || revealedNotes.Count + cancelledCount < sortedNotes.Count)
        {
            if (shouldStop()) { _pendingDeformationCount--; yield break; }
            yield return null;
        }

        _pendingDeformationCount--;

        // Every note has landed: burst + pulse this ring and ripple the remaining placeholders
        // (RingCompleteFlare.cs). A bin whose notes were all broken off never completed visibly.
        if (revealedNotes.Count > 0 && ring.Root != null)
            PlayRingCompleteFlare(ring, outerR);

        // Hide the stack after deformation — only when all concurrent deformations are done
        // and we are not in spin-off or SuperNode mode. Runs as its own coroutine so a newly
        // started bin's deformation can cancel it outright (see BeginBinRingDeformation).
        if (!_superNodeMode && !_gameplayFadingOut && !HoldVisible
            && _pendingDeformationCount == 0)
        {
            _gameplayHideCoroutine = StartCoroutine(HideGameplayRingStackAfterLoopBoundary());
        }
    }

    // Waits for the drum's next full loop boundary (so the stack stays visible through the
    // remainder of the currently-playing loop), then scales the whole ring stack to zero.
    // Bails at any point if a new bin's deformation starts (_pendingDeformationCount > 0) or if
    // BeginBinRingDeformation cancels this coroutine directly.
    private IEnumerator HideGameplayRingStackAfterLoopBoundary()
    {
        var drum = Drum;
        // Routinely stopped mid-wait (BeginBinRingDeformation, ClearGameplayRings); the helper's
        // finally unhooks its handler when that happens.
        if (drum != null)
            yield return drum.WaitForNextLoopBoundary(() =>
                _superNodeMode || _gameplayFadingOut || HoldVisible || _pendingDeformationCount != 0);

        if (_superNodeMode || _gameplayFadingOut || HoldVisible
            || _pendingDeformationCount != 0)
        {
            _gameplayHideCoroutine = null;
            yield break;
        }

        float dur          = config != null ? GameCfg.scaleDownDuration : 0.5f;
        Vector3 startScale = transform.localScale;
        float elapsed      = 0f;
        while (elapsed < dur && !_gameplayFadingOut && !HoldVisible && _pendingDeformationCount == 0)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, elapsed / dur);
            yield return null;
        }
        if (!_gameplayFadingOut && !HoldVisible && _pendingDeformationCount == 0)
        {
            transform.localScale = Vector3.zero;
            // A zero-scaled stack is invisible — its collider would otherwise collapse to a
            // point-sized solid circle at the play-area centre that pins ships (phantom collision).
            if (_ringCollider != null) _ringCollider.enabled = false;
        }

        _gameplayHideCoroutine = null;
    }

    /// <summary>
    /// Show gray/diminished placeholder rings for motif progress not yet completed.
    /// Rebuilds the placeholder stack each call (called once per Collectable set
    /// finishing its landing on the timeline), stacked just outside the current
    /// completed (_gameplayRings) count.
    /// </summary>
    public void SetRemainingProgressRings(int remainingCount)
    {
        if (config == null) return;

        if (_nextUpColorCoroutine != null)
        {
            StopCoroutine(_nextUpColorCoroutine);
            _nextUpColorCoroutine = null;
        }

        DestroyList(_remainingRings);

        remainingCount = Mathf.Max(0, remainingCount);
        int segs = Mathf.Max(16, config.segments);

        for (int i = 0; i < remainingCount; i++)
        {
            int   idx    = _gameplayRings.Count + i;
            float innerR = RingInnerRadius(idx);
            float outerR = innerR + config.ringThickness;
            ApplyPlaceholderLineWidth(ref innerR, ref outerR, gameplay: true);

            var entry = BuildRingEntry($"RemainingRing_{i}", innerR, outerR, segs,
                config.remainingRingColor, default, -1,
                null, 0,
                config.remainingRingAlpha, 0f, ringOrdinal: idx, skipContour: true,
                fillMaterialOverride: config.remainingRingMaterial);
            _remainingRings.Add(entry);

            StartCoroutine(AnimateMeshFill(
                entry.FillMesh, entry.FullTris, segs, delay: i * config.ringStaggerDelay, config.ringDrawInDuration));

            // No Contour at all (skipContour) — a remaining-progress placeholder never has notes,
            // so the filled annulus mesh is the whole visual. See ApplyLockedPreview in RecordRings.cs.
        }

        int totalRingCount = _gameplayRings.Count + _remainingRings.Count;
        RefreshPlayAreaFit(totalRingCount);
        UpdateRingColliderRadius(_gameplayRings.Count);
        UpdateBackgroundDiscRadii(_gameplayRings.Count, totalRingCount);
        PhaseVehiclesInsideRing();

        // Innermost not-yet-filled ring is the next slot. It lerps between the colours of the roles
        // that could fill it right now (SetNextUpPalette: active roles minus the one walled into
        // Cosmic Blocks) and strains outward like it wants out. Rebuilt every call, so completing a
        // bin hands the pulse to the new frontmost placeholder.
        if (_remainingRings.Count > 0)
            _nextUpColorCoroutine = StartCoroutine(AnimateNextUpRingColorCycle(_remainingRings[0]));
    }

    private readonly List<Color> _nextUpPalette = new List<Color>();

    /// <summary>
    /// Roles that could fill the next ring right now (GameFlowManager.RefreshNextUpRingPalette).
    /// The running cycle picks the change up on its next leg. Empty = neutral grey/highlight pulse.
    /// </summary>
    public void SetNextUpPalette(IReadOnlyList<Color> colors)
    {
        _nextUpPalette.Clear();
        if (colors != null) _nextUpPalette.AddRange(colors);
    }

    // The colours for one leg of the cycle, read fresh each leg.
    private void BuildNextUpLegColors(List<Color> into)
    {
        into.Clear();
        if (_nextUpPalette.Count == 0)
        {
            into.Add(config.remainingRingColor);
            into.Add(GameCfg.nextUpHighlightColor);
        }
        else if (_nextUpPalette.Count == 1)
        {
            // Single role: pulse between the role colour and the placeholder grey.
            into.Add(_nextUpPalette[0]);
            into.Add(config.remainingRingColor);
        }
        else into.AddRange(_nextUpPalette);

        if (GameCfg.nextUpMaximizeBrightness && _nextUpPalette.Count > 0)
            for (int i = 0; i < into.Count; i++)
            {
                // Role colours only; the grey partner in a one-role pulse stays grey.
                if (_nextUpPalette.Count == 1 && i == 1) continue;
                into[i] = FullBrightness(into[i]);
            }
    }

    // Same hue and saturation, value pushed to 1: as bright as the colour can be.
    private static Color FullBrightness(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        var b = Color.HSVToRGB(h, s, 1f);
        b.a = c.a;
        return b;
    }

    private IEnumerator AnimateNextUpRingColorCycle(RingEntry ring)
    {
        if (ring.Root == null) yield break;

        var   colors     = new List<Color>(4);
        int   i          = 0;
        float strainT    = 0f;
        var   restScale  = ring.Root.transform.localScale;
        Color from       = _nextUpCurrentColor.a > 0f ? _nextUpCurrentColor : config.remainingRingColor;
        while (ring.Root != null)
        {
            BuildNextUpLegColors(colors);
            i %= colors.Count;
            Color to  = colors[i];
            float dur = Mathf.Max(0.01f, GameCfg.nextUpColorCycleDuration);
            for (float t = 0f; t < dur && ring.Root != null; )
            {
                t += Time.deltaTime;
                ApplyNextUpColor(ring, Color.Lerp(from, to, t / dur));

                // Strain: a quick outward swell, then a slow settle. Once the drums run it swells on
                // the beat (every lunge-cadence beats, so it heaves with the record); before that it
                // free-runs on nextUpStrainPeriod.
                float p;
                if (TryGetRecordBeat(out double beatPos, out _))
                {
                    int cadence = LungeCadenceBeats(TryGetNearbyPlayerDir(out _));
                    double cyc  = beatPos / cadence + 0.2; // swell peaks (p = 0.2) on the beat
                    p = (float)(cyc - System.Math.Floor(cyc));
                }
                else
                {
                    strainT += Time.deltaTime / Mathf.Max(0.05f, GameCfg.nextUpStrainPeriod);
                    p = strainT - Mathf.Floor(strainT);
                }
                float swell = p < 0.2f ? Mathf.SmoothStep(0f, 1f, p / 0.2f) : 1f - Mathf.SmoothStep(0f, 1f, (p - 0.2f) / 0.8f);
                float s = 1f + (Mathf.Max(1f, GameCfg.nextUpStrainScale) - 1f) * swell;
                ring.Root.transform.localScale = new Vector3(restScale.x * s, restScale.y * s, restScale.z);
                yield return null;
            }
            from = to;
            i++;
        }
    }

    private void ApplyNextUpColor(RingEntry ring, Color baseColor)
    {
        _nextUpCurrentColor = baseColor; // un-flared, so the fade-out reads the cycle colour

        if (ring.Fill != null)
        {
            // Ring-complete ripple passing through (RingCompleteFlare.cs).
            var   rgb   = Color.Lerp(baseColor, _nextUpFlareColor, _nextUpFlareK);
            float alpha = Mathf.Lerp(GameCfg.nextUpRingAlpha, GameCfg.ringCompleteFlareAlpha, _nextUpFlareK);
            SetFillColor(ring.Fill, rgb.WithAlpha(alpha), ScratchMpb);
        }
    }

    /// <summary>Destroy all gameplay rings immediately and hide the record.</summary>
    public void ClearGameplayRings()
    {
        StopAllCoroutines(); // prevent ghost decrements from old deformation coroutines
        _shakeCoroutine = null; // StopAllCoroutines above killed it without resetting localPosition
        transform.localPosition = Vector3.zero;
        _gameplayFadingOut       = false;
        _superNodeMode           = false;
        _spinOffPending          = false;
        _docked                  = false;
        _dockMoving              = false;
        _dockDriftRoutine        = null; // killed by StopAllCoroutines above
        _dockDriftOffset         = Vector3.zero;
        ClearScatter();
        _exitHorizon = null;
        _markersSentEarly = false;
        DestroyRecordLanes();
        SetRecordFaceSolid(false);
        if (_knockActive) transform.rotation = Quaternion.identity;
        _knockActive             = false;
        _knockRoutine            = null; // killed by StopAllCoroutines above
        _knockVel                = Vector2.zero;
        _pendingDeformationCount = 0;
        _pendingRingNotes.Clear();
        _ringFlareRippleCoroutine = null; // killed by StopAllCoroutines above
        _nextUpFlareK             = 0f;
        DestroyList(_gameplayRings);
        DestroyList(_remainingRings);
        DestroyDisc(ref _fullBgDisc);
        DestroyDisc(ref _placedBgDisc);
        transform.localScale     = Vector3.zero;
        if (_ringCollider != null) _ringCollider.enabled = false;
    }

    /// <summary>
    /// Fade the entire initial record (placed + remaining placeholder rings, both
    /// background discs) to invisible, then tear the stack down. Used for the
    /// intro reveal at motif start — either synced to maze-generation duration
    /// (first motif) or on the config default (every other motif transition,
    /// where the new maze is already fully generated by the time this runs).
    /// </summary>
    public void FadeRecordOut(float? duration = null)
    {
        if (config == null) return;
        if (_gameplayHideCoroutine != null)
        {
            StopCoroutine(_gameplayHideCoroutine);
            _gameplayHideCoroutine = null;
        }
        if (_recordFadeOutCoroutine != null) StopCoroutine(_recordFadeOutCoroutine);
        _recordFadeOutCoroutine = StartCoroutine(FadeRecordOutRoutine(duration ?? GameCfg.recordFadeOutDuration));
    }

    private IEnumerator FadeRecordOutRoutine(float duration)
    {
        if (_nextUpColorCoroutine != null)
        {
            StopCoroutine(_nextUpColorCoroutine);
            _nextUpColorCoroutine = null;
        }
        StopRingFlareRipple(); // the fade below owns the placeholder fills now

        int total = _gameplayRings.Count + _remainingRings.Count;
        if (total == 0) { _recordFadeOutCoroutine = null; TutorialEvents.RaiseIntroRecordHidden(); yield break; }

        float dur = Mathf.Max(0.01f, duration);
        float t   = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / dur);
            for (int i = 0; i < _gameplayRings.Count; i++)
                FadeEntry(_gameplayRings[i], _gameplayRings[i].BaseColor,
                    config.ringAlpha * k, config.contourAlpha * k);
            for (int i = 0; i < _remainingRings.Count; i++)
            {
                var rgb = (i == 0) ? _nextUpCurrentColor : _remainingRings[i].BaseColor;
                FadeEntry(_remainingRings[i], rgb,
                    (i == 0 ? GameCfg.nextUpRingAlpha : config.remainingRingAlpha) * k, 0f);
            }
            FadeBackgroundDiscs(k);
            yield return null;
        }

        ClearGameplayRings(); // also tears down the two background discs
        _recordFadeOutCoroutine = null;
        TutorialEvents.RaiseIntroRecordHidden();
    }

    private void FadeEntry(RingEntry ring, Color rgb, float fillAlpha, float contourAlpha)
    {
        if (ring.Fill != null)
            SetFillColor(ring.Fill, rgb.WithAlpha(fillAlpha), ScratchMpb);
        if (ring.Contour != null)
        {
            var lc = rgb.WithAlpha(contourAlpha);
            ring.Contour.startColor = lc;
            ring.Contour.endColor   = lc;
        }
    }

    private void FadeBackgroundDiscs(float k)
    {
        if (_placedBgDisc != null)
            SetFillColor(_placedBgDisc,
                config.backgroundDiscColor.WithAlpha(config.placedBackgroundAlpha * k),
                _placedBgMpb);
        if (_fullBgDisc != null)
            SetFillColor(_fullBgDisc,
                config.backgroundDiscColor.WithAlpha(FullBackdropAlpha * k),
                _fullBgMpb);
    }
}
