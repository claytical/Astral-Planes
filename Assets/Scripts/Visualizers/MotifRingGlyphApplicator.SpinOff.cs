using System.Collections;
using System.Linq;
using UnityEngine;

// ── Spin-off / roll-off exit animations ─────────────────────────────────
public partial class MotifRingGlyphApplicator
{
    /// <summary>
    /// Spin-and-roll-off the accumulated gameplay rings (used at bridge time).
    /// Restores visibility first if the record was hidden after the last deformation.
    /// <paramref name="skipLoopWait"/>: start at once instead of waiting for the loop pass to end
    /// (a collected record: its last ring already landed, and the camera is zoomed in on it).
    /// </summary>
    public IEnumerator SpinAndRollOffActiveRings(float spinDuration, float rollDuration, bool skipLoopWait = false)
    {
        // A shoved record (Knock.cs) normally rests before the bridge starts; if not, let it land.
        if (_knockActive)
        {
            float cap = config != null ? KnockCfg.knockMaxSeconds + 0.5f : 3f;
            for (float w = 0f; _knockActive && w < cap; w += Time.deltaTime)
                yield return null;
        }
        StopDockDrift(easeBack: false);
        // Prevent per-deformation scale-to-zero while waiting, but keep rings rotating so
        // the record stays animated during the wait (rings look live, not frozen).
        _spinOffPending = true;

        // The per-deformation auto-hide may already have scaled the stack to zero (or be mid-way
        // through doing so) by the time the bridge starts. Cancel it and restore the stack now,
        // so the record stays visible through the wait instead of popping back at spin start.
        if (_gameplayHideCoroutine != null)
        {
            StopCoroutine(_gameplayHideCoroutine);
            _gameplayHideCoroutine = null;
        }
        transform.localScale = _fitScale.sqrMagnitude > 0.0001f ? _fitScale : Vector3.one;
        // Restored stack is flat and solid again until the tilt phase drops collision — except a
        // collected record, whose close-up already made it non-solid (the ships are frozen, unseen).
        if (!skipLoopWait) EnableRingColliderAndPhase();

        // Motif completion can land anywhere in the currently-playing pass. Wait for the pass
        // to actually finish (all bins played) before doing anything else. This has to happen
        // here, first — not in the caller — because _spinOffPending (set above) is the only
        // thing stopping HideGameplayRingStackAfterLoopBoundary's ordinary per-bin auto-hide
        // from scaling the stack to zero mid-pass; a wait performed before this coroutine even
        // starts wouldn't be covered by that guard.
        var drum = Drum;
        var clk = drum != null ? drum.Clock : default;
        if (!skipLoopWait && clk.IsValid)
        {
            double loopBoundaryDsp = clk.LoopEndDsp;
            while (AudioSettings.dspTime < loopBoundaryDsp)
                yield return null;
        }

        // Wait for any in-flight deformations so the final ring fully deforms before spin-off.
        // Notes only fire in sync with actual playback (WaitAndLaunchDot waits for the drum to
        // reach each note's real trigger step), so a bin filled with notes whose steps already
        // went by this lap can take up to one full loop pass to finish. Cap the wait at a full
        // loop length (instead of the short spin/roll duration) so a last-instant bin always
        // gets to deform in sync rather than being torn down mid-wait.
        if (_pendingDeformationCount > 0)
        {
            float maxWait = Mathf.Max(spinDuration + rollDuration,
                drum != null ? drum.GetLoopLengthInSeconds() : 0f);
            float waited  = 0f;
            while (_pendingDeformationCount > 0 && waited < maxWait)
            {
                waited += Time.deltaTime;
                yield return null;
            }
        }

        // Deformations settled (or timed out): now stop rotation and begin spin animation.
        _gameplayFadingOut = true;
        _spinOffPending    = false;

        // The final ring has recorded all its notes — the record is leaving. Fired here (not at
        // OnMotifCompleted) so listeners like CosmicBlockField clear only after the last ring's
        // notes have landed, together with the record's exit.
        OnRecordSpinOffStarted?.Invoke();

        // The timeline's notes follow the record into the distance. The loop keeps playing
        // (unseen) through the interstitial maze until a path is chosen and BeginNewMotif clears it.
        var gfmForViz = GameFlowManager.Instance;
        var viz = gfmForViz != null ? gfmForViz.noteViz : null;
        if (viz != null && !_markersSentEarly) // the collect close-up already sent them in
            viz.SendLoopMarkersWithRecord(
                transform, spinDuration,
                spinDuration + rollDuration + (config != null ? GameCfg.scaleDownDuration : 0.5f));

        // Restore to full scale — handles both "hidden after deformation" and "mid-fade interrupted".
        transform.localScale = _fitScale.sqrMagnitude > 0.0001f ? _fitScale : Vector3.one;

        DetachPendingRingTethers(config != null ? GameCfg.noteTetherTransitionDuration : 0.25f);

        yield return RunSpinRollScale(
            _gameplayRings.Concat(_remainingRings).ToArray(), spinDuration, rollDuration);

        // The exit rises toward the horizon before it vanishes (clamped inside the play area), so
        // this is where it dwindled away — the interstitial wisp spawns here.
        _lastRecordVanishWorldPos = transform.position;

        DestroyList(_gameplayRings);
        DestroyList(_remainingRings);
        _gameplayFadingOut       = false;
        _superNodeMode           = false;
        _docked                  = false;
        _markersSentEarly        = false;
        DestroyRecordLanes(); // normally already collapsing on its own (RunSpinRollScale)
        SetRecordFaceSolid(false);
        _pendingDeformationCount = 0;
        transform.localScale     = Vector3.zero;
        transform.rotation       = Quaternion.identity;
    }

    // Shared 3-phase exit animation: spin the parent 360° clockwise over spinDuration
    // (rings spin independently), tilt the X axis to GameCfg.tiltXDegrees over rollDuration,
    // then scale the parent to zero over GameCfg.scaleDownDuration. Through the tilt and shrink the
    // record also rises toward a vanishing point (GameCfg.horizonRiseCells, eased by horizonEase),
    // so it reads as flying off into the distance. Riding the collect close-up's lanes, it shrinks
    // only to the size of the slot waiting there, locks into it, and the two leave together
    // (LockIntoSlot). Callers own pre-wait,
    // flag setup, ring-list selection, and post-call teardown/scale-reset.
    private IEnumerator RunSpinRollScale(RingEntry[] rings, float spinDuration, float rollDuration)
    {
        float   tiltDeg       = config != null ? GameCfg.tiltXDegrees     : 75f;
        float   scaleDur      = config != null ? GameCfg.scaleDownDuration : 0.5f;
        float   speedBase     = config != null ? config.rotSpeedMax       : 300f;
        Vector3 originalScale = transform.localScale;
        // The hit's ring scatter (Scatter.cs) has landed before the escape; if something cut it
        // short, snap the rings flat so the exit leaves as one record.
        ClearScatter();
        // Start from wherever the record rests (a shoved record lands turned; Knock.cs).
        float   startZ        = transform.eulerAngles.z;
        Vector3 risePos0      = transform.position;
        Vector3 risePos1      = HorizonTarget(risePos0);
        float   riseDur       = Mathf.Max(0.01f, rollDuration + scaleDur);
        float   riseElapsed   = 0f;
        // Collect close-up: the record rides the lanes its notes laid (RecordLanes.cs). They
        // converge on exactly where it is going.
        if (_recordLanes != null) _recordLanes.FreezeVanish(risePos1);
        // Riding the lanes, the record recedes along the same perspective as they do: its size
        // follows its screen distance to the vanishing point, from the start of the tilt.
        bool    rideLanes     = _recordLanes != null;
        // It lands at the size of the slot waiting there, not at nothing.
        float   landShare     = rideLanes && config != null ? GameCfg.laneSlotRecordShare : 0f;
        PlaceLaneSlot(originalScale);

        // Capture each ring's current Z rotation and assign staggered exit speeds.
        // Alternating direction + index spread creates the "deformed but in-sync" wobble.
        var ringZRots  = new float[rings.Length];
        var ringSpeeds = new float[rings.Length];
        for (int i = 0; i < rings.Length; i++)
        {
            ringZRots[i]  = rings[i].Root != null ? rings[i].Root.transform.localEulerAngles.z : 0f;
            float spd     = speedBase * (1f + i * 0.2f);
            ringSpeeds[i] = i % 2 == 0 ? spd : -spd;
        }

        // Phase 1: spin parent 360° clockwise over spinDuration; rings spin independently
        float elapsed = 0f;
        while (elapsed < spinDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / spinDuration);
            transform.rotation = Quaternion.Euler(0f, 0f, startZ - 360f * t);
            AdvanceRingZRots(rings, ringZRots, ringSpeeds);
            yield return null;
        }
        transform.rotation = Quaternion.Euler(0f, 0f, startZ);

        // Rotating onto the X axis takes the ring stack out of the flat plane it was
        // solid on — drop collision here so the vehicle can phase through for the
        // remainder of the exit (tilt + scale-down).
        if (_ringCollider != null) _ringCollider.enabled = false;

        // Phase 2: tilt X axis to tiltDeg over rollDuration; rings keep spinning
        elapsed = 0f;
        while (elapsed < rollDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / rollDuration);
            transform.localEulerAngles = new Vector3(Mathf.Lerp(0f, tiltDeg, t), 0f, startZ);
            riseElapsed += Time.deltaTime;
            float rk = StepHorizonRise(risePos0, risePos1, riseElapsed / riseDur, rideLanes);
            if (rideLanes) transform.localScale = originalScale * Mathf.Lerp(1f, landShare, rk);
            AdvanceRingZRots(rings, ringZRots, ringSpeeds);
            yield return null;
        }

        // Phase 3: scale to zero; rings keep spinning
        OnRecordShrinkStarted?.Invoke();
        elapsed = 0f;
        while (elapsed < scaleDur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / scaleDur);
            riseElapsed += Time.deltaTime;
            float rk = StepHorizonRise(risePos0, risePos1, riseElapsed / riseDur, rideLanes);
            transform.localScale = rideLanes
                ? originalScale * Mathf.Lerp(1f, landShare, rk)
                : Vector3.Lerp(originalScale, Vector3.zero, t);
            AdvanceRingZRots(rings, ringZRots, ringSpeeds);
            yield return null;
        }

        if (rideLanes && landShare > 0f)
        {
            StepHorizonRise(risePos0, risePos1, 1f, true);
            transform.localEulerAngles = new Vector3(tiltDeg, 0f, startZ);
            yield return LockIntoSlot(originalScale * landShare);
        }
        else if (_recordLanes != null)
        {
            // No slot to land in: whatever is left of the road drains into the vanishing point.
            _recordLanes.Collapse(GameCfg.laneCollapseSeconds);
        }
        _recordLanes = null; // the field destroys itself
    }

    // The record has arrived in its slot: its rings stop dead, the slot flashes, both pulse once and
    // hold, then shrink away together. Everything stays at the final tilt.
    private IEnumerator LockIntoSlot(Vector3 landedScale)
    {
        transform.localScale = landedScale;
        if (_recordLanes != null) _recordLanes.Lock();

        float hold = Mathf.Max(0f, GameCfg.laneLockHoldSeconds);
        float peak = Mathf.Max(1f, GameCfg.laneLockPulse) - 1f;
        for (float t = 0f; t < hold; t += Time.deltaTime)
        {
            float pulse = 1f + peak * Mathf.Sin(Mathf.Clamp01(t / hold) * Mathf.PI);
            transform.localScale = landedScale * pulse;
            if (_recordLanes != null) _recordLanes.SetSlotPulse(pulse);
            yield return null;
        }

        float outDur = Mathf.Max(0.02f, GameCfg.laneLockOutSeconds);
        for (float t = 0f; t < outDur; t += Time.deltaTime)
        {
            float k = t / outDur;
            k *= k;
            transform.localScale = landedScale * (1f - k);
            if (_recordLanes != null) _recordLanes.SetSlotOut(k);
            yield return null;
        }
        transform.localScale = Vector3.zero;
        if (_recordLanes != null) _recordLanes.SetSlotOut(1f);
    }

    // The vanishing point: straight up the screen by horizonRiseCells, kept a cell inside the
    // play area so the vanish point (and the wisp that spawns there) stays reachable. Uses up the
    // collect close-up's SetExitHorizon.
    private Vector3 HorizonTarget(Vector3 from)
    {
        var frame = _exitHorizon;
        _exitHorizon = null;
        return ResolveHorizon(from, frame);
    }

    // HorizonTarget without consuming anything: also where the close-up's lanes converge
    // before the escape (RecordLanes.cs LaneVanishPoint).
    private Vector3 ResolveHorizon(Vector3 from, Vector3? frameTarget)
    {
        var   drum = Drum;
        float cell = KnockCellSize();
        Vector3 to;
        if (frameTarget.HasValue)
        {
            // Collect close-up: rise toward the top of the held frame.
            to = new Vector3(frameTarget.Value.x, frameTarget.Value.y, from.z);
        }
        else
        {
            float rise = config != null ? Mathf.Max(0f, GameCfg.horizonRiseCells) : 6f;
            if (rise <= 0f) return from;
            to = from + Vector3.up * rise * cell;
        }
        if (drum != null && drum.TryGetPlayAreaWorld(out var area))
        {
            float top    = area.top - cell;
            float bottom = area.bottom + cell;
            if (top > bottom) to.y = Mathf.Clamp(to.y, Mathf.Min(from.y, top), top);
            else              to.y = from.y;
        }
        return to;
    }

    // Returns the rise progress on screen (0 → 1 = at the vanishing point). Riding the lanes, the
    // eased progress is distance along the road, seen through the lanes' perspective
    // (laneDepthCurve): the record recedes fast, then crawls into the horizon as they do.
    private float StepHorizonRise(Vector3 from, Vector3 to, float u01, bool perspective = false)
    {
        u01 = Mathf.Clamp01(u01);
        float k = config != null && GameCfg.horizonEase != null && GameCfg.horizonEase.length > 0
            ? GameCfg.horizonEase.Evaluate(u01) : u01 * u01;
        if (perspective && config != null) k = PerspectiveScreen(Mathf.Clamp01(k), GameCfg.laneDepthCurve);
        Vector3 p = Vector3.LerpUnclamped(from, to, k);
        transform.position = new Vector3(p.x, p.y, from.z);
        // The road reels in behind the record as it climbs.
        if (_recordLanes != null) _recordLanes.SetRide(k);
        // Keep the dock state on the record so a refit or the tutorial zoom follows it up.
        _dockWorldPos    = new Vector3(p.x, p.y, _dockWorldPos.z);
        _dockDriftOffset = Vector3.zero;
        return k;
    }

    // Road distance (0→1 of the way to the horizon) → screen share, inverting RecordLaneField.RoadDepth
    // (depth = t / (1 − c·t)): t = d·D / (1 + c·d·D), D = 1 / (1 − c) the road's full depth.
    private static float PerspectiveScreen(float road01, float curve)
    {
        float c = Mathf.Clamp(curve, 0f, 0.97f);
        float full = 1f / (1f - c);
        float d = road01 * full;
        return Mathf.Clamp01(d / (1f + c * d));
    }

    private void AdvanceRingZRots(RingEntry[] rings, float[] zRots, float[] speeds)
    {
        for (int i = 0; i < rings.Length; i++)
        {
            if (rings[i].Root == null) continue;
            zRots[i] += speeds[i] * Time.deltaTime;
            rings[i].Root.transform.localEulerAngles = new Vector3(0f, 0f, zRots[i]);
        }
    }
}
