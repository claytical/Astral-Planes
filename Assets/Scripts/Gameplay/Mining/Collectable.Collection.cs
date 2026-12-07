using System;
using UnityEngine;

public partial class Collectable
{
    private static double EffectiveLoopStart(double transportStartDsp, double loopLen, double dspNow)
    {
        if (transportStartDsp <= 0.0 || loopLen <= 0.0) return 0.0;

        double loopsElapsed = Math.Floor((dspNow - transportStartDsp) / loopLen);
        double effective = transportStartDsp + loopsElapsed * loopLen;

        if (effective > dspNow) effective -= loopLen;

        return effective;
    }

    private void OnTriggerEnter2D(Collider2D coll)
    {
        // Protected flight: the note is untouchable until it lands on its cell.
        if (_inSpawnArrival || _handled) return;
        // Armed time bomb: no longer collectable, only drifts toward detonation.
        if (_isBomb) return;

        var vehicle = coll.GetComponent<Vehicle>();
        if (vehicle == null) return;

        if (!vehicle.CanAcceptCollectable(assignedInstrumentTrack)) return;

        // Ship can't carry any more (LEGIBILITY_AUDIT.md C1): refuse the pickup and bounce off.
        // Previously the oldest carried note was silently dropped and became a time bomb.
        if (vehicle.ManualNoteReleaseEnabled && vehicle.IsManualReleaseQueueFull)
        {
            BounceOffFullVehicle(vehicle);
            return;
        }

        _collector = vehicle.transform;

        if (assignedInstrumentTrack == null)
        {
            Debug.LogWarning($"[COLLECT] Ignored: assignedInstrumentTrack is null (name={name}).");
            return;
        }

        var drumTrack = assignedInstrumentTrack.drumTrack;
        if (drumTrack == null)
        {
            Debug.LogWarning($"[COLLECT] Ignored: track '{assignedInstrumentTrack.name}' has no DrumTrack yet (name={name}).");
            return;
        }

        double dspNow = AudioSettings.dspTime;

        double loopLen = drumTrack.GetLoopLengthInSeconds();
        if (loopLen <= 0.0)
        {
            Debug.LogWarning($"[COLLECT] Deferred: loopLen <= 0 (loopLen={loopLen:F6}) name={name}");
            return;
        }

        double transportStart = drumTrack.leaderStartDspTime;
        if (transportStart <= 0.0) transportStart = drumTrack.startDspTime;
        if (transportStart <= 0.0)
        {
            Debug.LogWarning($"[COLLECT] Deferred: drum transport not anchored yet. name={name}");
            return;
        }

        double loopStart = EffectiveLoopStart(transportStart, loopLen, dspNow);
        if (loopStart <= 0.0)
        {
            Debug.LogWarning($"[COLLECT] Deferred: effective loopStart invalid. name={name}");
            return;
        }

        _handled = true;
        UnbindTimelineStep(); // carried notes go silent until committed
        CollectionSoundManager.Instance?.PlayCaptureLock(_role);

        if (_spawnArrivalRoutine != null)
        {
            StopCoroutine(_spawnArrivalRoutine);
            _spawnArrivalRoutine = null;
            SetSpawnArrivalProtection(false);
            _colorSat01 = 1f; // collected mid-flight: carry it in full colour
            ApplySaturationTint(assignedInstrumentTrack);
            if (_rb != null && _rb.bodyType == RigidbodyType2D.Kinematic)
                _rb.bodyType = RigidbodyType2D.Dynamic;
        }
        ReleaseSeal("caught"); // caught while still sealed in dust: carry/deposit own a Dynamic body

        int baseSteps   = Mathf.Max(1, drumTrack.totalSteps);
        int leaderSteps = Mathf.Max(1, drumTrack.GetLeaderSteps());

        int mul = Mathf.Max(1, Mathf.RoundToInt(leaderSteps / (float)baseSteps));

        double tPos = dspNow - loopStart;
        if (tPos < 0) tPos = 0;
        if (tPos >= loopLen) tPos %= loopLen;

        double leaderStepDur = loopLen / leaderSteps;
        double timingWin = leaderStepDur * (drumTrack.timingWindowSteps * mul) * 0.5;

        int matchedStep = -1;
        double bestErr = timingWin;

        for (int i = 0; i < sharedTargetSteps.Count; i++)
        {
            int baseStep = sharedTargetSteps[i];
            int leaderStep = baseStep * mul;
            double stepPos = (leaderStep * leaderStepDur) % loopLen;

            double delta = Math.Abs(stepPos - tPos);
            if (delta > loopLen * 0.5) delta = loopLen - delta;

            if (delta < bestErr)
            {
                bestErr = delta;
                matchedStep = baseStep;
            }
        }

        float force = vehicle.GetForceAsMidiVelocity();
        TrapTelemetry.OnCaught(this, vehicle); // [TRAP:CATCH]: energy spent since the ship's last catch
        vehicle.CollectEnergy(vehicle.NoteFuelFor(this)); // role-scaled (VehicleConfig → Role Energy)
        int stepToReportBase =
            (matchedStep >= 0) ? matchedStep :
            (intendedStep >= 0) ? (((intendedStep % baseSteps) + baseSteps) % baseSteps) :
            0;
        assignedInstrumentTrack.controller?.PlayQuantizedCollectNote(
            vehicle, assignedInstrumentTrack, stepToReportBase, assignedNote, noteDurationTicks, force);
        float velocity127 = ComputeHitVelocity127(vehicle);

        if (vehicle.ManualNoteReleaseEnabled)
        {
            HandleManualPickup(vehicle, stepToReportBase, velocity127);
            return;
        }

        HandleAutoDeposit(vehicle, stepToReportBase, velocity127, force, baseSteps, drumTrack);
    }

    // Push the note away from a full ship; the weak-steer recovery window (same one dust hits
    // use) lets the bounce visibly play out before its movement intent reasserts.
    private void BounceOffFullVehicle(Vehicle vehicle)
    {
        if (_rb == null) TryGetComponent(out _rb);
        if (_rb == null || !_rb.simulated || _rb.bodyType != RigidbodyType2D.Dynamic) return;

        Vector2 away = _rb.position - (Vector2)vehicle.transform.position;
        if (away.sqrMagnitude < 0.0001f) away = UnityEngine.Random.insideUnitCircle;
        away.Normalize();

        float impulse = tuning != null ? tuning.noteTrail.queueFullBounceImpulse : 2.5f;
        _rb.AddForce(away * impulse, ForceMode2D.Impulse);
        _bounceRecoverTimer = _roleProfile != null ? _roleProfile.collectableBounceRecoverSeconds : 0.45f;
    }

    private void HandleManualPickup(Vehicle vehicle, int stepToReportBase, float velocity127)
    {
        assignedInstrumentTrack.OnCollectablePickedUpForManualRelease(vehicle, this, stepToReportBase, noteDurationTicks, velocity127);

        if (_rb == null) TryGetComponent(out _rb);
        if (_rb != null) _rb.simulated = false;
        if (TryGetComponent(out Collider2D c2d)) c2d.enabled = false;

        var ex = GetComponent<Explode>();
        if (ex != null) ex.Permanent(false);

        transform.SetParent(null, worldPositionStays: true);
        _trailWorldTarget = transform.position;
        _coreAnchor = vehicle.NoteCoreAnchor;
        _coreLocked = false;
        _trailFollowActive = true;
        _trailReleasePulse01 = 0f;
        _trailDriftPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        if (!_trailBaseScaleCaptured) { _trailBaseScale = transform.localScale; _trailBaseScaleCaptured = true; }
        if (_trailFollowRoutine != null) StopCoroutine(_trailFollowRoutine);
        _trailFollowRoutine = StartCoroutine(AbsorbThenTrailFollowRoutine(vehicle));
    }

    private void HandleAutoDeposit(Vehicle vehicle, int stepToReportBase, float velocity127, float force, int baseSteps, DrumTrack drumTrack)
    {
        // Auto mode never takes the vehicle carry-lock, so release the drum intro hold here.
        if (drumTrack != null) drumTrack.NotifyFirstCollect();

        // Schedules the single carry+deposit; the note is committed to the loop on arrival.
        bool scheduled = assignedInstrumentTrack.OnCollectableCollected(vehicle, this, stepToReportBase, noteDurationTicks, velocity127);

        if (_rb == null) TryGetComponent(out _rb);
        if (_rb != null) _rb.simulated = false;
        if (TryGetComponent(out Collider2D col)) col.enabled = false;

        var explode = GetComponent<Explode>();
        if (explode != null) explode.Permanent(false);

        // No valid target step: nothing was scheduled, so just fly off and clean up.
        if (!scheduled)
            BeginCarryThenDepositAtDsp(AudioSettings.dspTime + minDepositTravelSeconds, noteDurationTicks, force, onArrived: null);
    }

    private float ComputeHitVelocity127(Vehicle vehicle)
    {
        if (vehicle == null) return 127f;

        var vRb = vehicle.rb;
        if (vRb == null) return 127f;

        Vector2 relVel = vRb.linearVelocity;
        if (_rb != null)
            relVel -= _rb.linearVelocity;

        Vector2 to = (Vector2)transform.position - vRb.position;
        float dist = to.magnitude;
        if (dist > 0.0001f) to /= dist;
        else to = Vector2.zero;

        float approachSpeed = Mathf.Max(0f, Vector2.Dot(relVel, to));
        float maxApproach = Mathf.Max(0.01f, vehicle.arcadeMaxSpeed * vehicle.HitVelocityMultiplier);

        float x = Mathf.Clamp01(approachSpeed / maxApproach);
        x = Mathf.Pow(x, 0.7f);

        return Mathf.Lerp(60f, 120f, x);
    }
}
