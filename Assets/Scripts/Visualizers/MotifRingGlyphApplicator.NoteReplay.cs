using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── Note replay (collect close-up: the timeline's notes re-carve the record) ─
// During the close-up's pulled-back spiral shot (GameFlowManager.RecordRecovery.cs) the record's rings
// ease flat, then every committed note leaves its marker's spot on the timeline (screen bottom) and
// flies, in step order, to its own dent on its own ring — following the ring's live 3D tilt
// (Scatter.cs RingPointWorld). Each impact re-dents that ring's contour with the note added (the
// same generator + tween as recording, DeformBinRingCoroutine) and sparks the dent. The loop is
// replayed compressed into the window, so the last note lands in the final ring.
//
// Each marker's flame stays on the timeline and dies down; a crisp star-seed flies in its place and
// blooms into the dent (NoteBloom.cs).
public partial class MotifRingGlyphApplicator
{
    private sealed class RingRecordData
    {
        public InstrumentTrack Track;
        public MusicalRole     Role;
        public Color           Color;
        public int             BinSteps;
        public float           OuterR;
        public readonly List<MotifSnapshot.NoteEntry> Revealed = new();
    }

    // What each gameplay ring recorded (landed notes only; broken ones never land), by ring Root.
    private readonly Dictionary<Transform, RingRecordData> _ringRecords = new();
    private readonly Dictionary<Transform, Coroutine> _replayTweens = new();

    // The timeline's markers already went into the record (the collect close-up), so the spin-off
    // doesn't send them again (SpinOff.cs).
    private bool _markersSentEarly;

    private const float ReplayFlattenSeconds = 0.3f;
    private const float ReplayDentSeconds    = 0.25f;
    private const float ReplayAbsorbSeconds  = 0.15f;
    private const float ReplayArc            = 0.15f; // sideways bow of the flight, × its length

    private void RememberRingNote(RingEntry ring, InstrumentTrack track, MusicalRole role, Color color,
                                  int binSteps, float outerR, MotifSnapshot.NoteEntry note)
    {
        if (ring.Root == null) return;
        var key = ring.Root.transform;
        if (!_ringRecords.TryGetValue(key, out var rec))
        {
            rec = new RingRecordData();
            _ringRecords[key] = rec;
        }
        rec.Track = track; rec.Role = role; rec.Color = color; rec.BinSteps = Mathf.Max(1, binSteps); rec.OuterR = outerR;
        rec.Revealed.RemoveAll(n => n.Step == note.Step);
        rec.Revealed.Add(note);
    }

    /// <summary>
    /// Replays the record's notes into it: rings ease flat, then each note flies from its timeline
    /// marker to its dent, in step order, launching across <paramref name="window"/> seconds after
    /// <paramref name="startDelay"/>. Takes ownership of <paramref name="markers"/> (keyed by track,
    /// step); any left unused are destroyed. Returns the Time.time at which the last note lands.
    /// </summary>
    public float ReplayNotesIntoRecord(Dictionary<(InstrumentTrack, int), Transform> markers,
                                       float startDelay, float window)
    {
        float now = Time.time;
        _markersSentEarly = true;
        markers ??= new Dictionary<(InstrumentTrack, int), Transform>();

        var entries = new List<(RingEntry ring, RingRecordData rec, MotifSnapshot.NoteEntry note)>();
        int maxStep = 0;
        foreach (var ring in _gameplayRings)
        {
            if (ring.Root == null || !_ringRecords.TryGetValue(ring.Root.transform, out var rec)) continue;
            if (rec.Revealed.Count == 0) continue;
            FlattenRingContour(ring);
            foreach (var n in rec.Revealed)
            {
                entries.Add((ring, rec, n));
                if (n.Step > maxStep) maxStep = n.Step;
            }
        }

        if (entries.Count == 0 || config == null)
        {
            foreach (var m in markers.Values) if (m != null) Destroy(m.gameObject);
            return now;
        }

        entries.Sort((a, b) => a.note.Step.CompareTo(b.note.Step));
        float travel    = Mathf.Clamp(config.noteTravelDuration, 0.25f, 1f);
        float span      = Mathf.Max(0.1f, window - travel);
        float loopSteps = maxStep + 1f;
        float lastLand  = now;

        var replayed = new Dictionary<Transform, List<MotifSnapshot.NoteEntry>>();
        for (int i = 0; i < entries.Count; i++)
        {
            var (ring, rec, note) = entries[i];
            var key = ring.Root.transform;
            if (!replayed.TryGetValue(key, out var list)) replayed[key] = list = new List<MotifSnapshot.NoteEntry>();

            float launchAt = now + Mathf.Max(0f, startDelay) + (note.Step / loopSteps) * span;
            lastLand = Mathf.Max(lastLand, launchAt + travel);

            Transform marker = null;
            var mk = (rec.Track, note.Step);
            if (rec.Track != null && markers.TryGetValue(mk, out marker)) markers.Remove(mk);
            StartCoroutine(ReplayNoteFlight(ring, rec, note, marker, launchAt, travel, list,
                                           isFinal: i == entries.Count - 1));
        }
        foreach (var m in markers.Values) if (m != null) Destroy(m.gameObject);
        return lastLand;
    }

    // Ease a ring's contour back to its undented circle.
    private void FlattenRingContour(RingEntry ring)
    {
        if (ring.Contour == null || ring.ContourPoints == null || ring.ContourPoints.Count == 0) return;
        StartReplayTween(ring, ring.ContourPoints, ReplayFlattenSeconds);
    }

    private void StartReplayTween(RingEntry ring, List<Vector2> to, float seconds)
    {
        var key = ring.Root.transform;
        if (_replayTweens.TryGetValue(key, out var running) && running != null) StopCoroutine(running);
        if (ring.Contour.positionCount != to.Count)
        {
            ApplyContourPoints(ring.Contour, to);
            _replayTweens.Remove(key);
            return;
        }
        _replayTweens[key] = StartCoroutine(TweenContour(ring.Contour, to, seconds));
    }

    private IEnumerator ReplayNoteFlight(RingEntry ring, RingRecordData rec, MotifSnapshot.NoteEntry note,
                                         Transform marker, float launchAt, float travel,
                                         List<MotifSnapshot.NoteEntry> replayed, bool isFinal)
    {
        while (Time.time < launchAt)
        {
            if (ring.Root == null) { if (marker != null) Destroy(marker.gameObject); yield break; }
            yield return null;
        }
        if (ring.Root == null) { if (marker != null) Destroy(marker.gameObject); yield break; }

        var   root      = ring.Root.transform;
        int   localStep = ((note.Step % rec.BinSteps) + rec.BinSteps) % rec.BinSteps;
        float angle     = localStep / (float)rec.BinSteps * Mathf.PI * 2f
                          + config.ringStartAngleOffset + MotifRingGlyphGenerator.RingOrdinalAngleJitter(ring.RingOrdinal);
        var   dir       = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        var   rimLocal  = dir * rec.OuterR;
        var   tugLocal  = dir * (rec.OuterR * (1f - config.tugDepthFraction));

        // ── Shed + seed: the flame stays on the timeline and dies down; a star-seed leaves it ──
        Vector3 start = marker != null ? marker.position : RingPointWorld(root, dir * (rec.OuterR * 1.5f));
        ShedMarker(marker);
        var seed = SpawnNoteSeed(start, rec.Color, ring);

        // ── Flight: from the timeline spot to the ring's rim, as the ring is drawn ──
        for (float t = 0f; t < travel; t += Time.deltaTime)
        {
            if (ring.Root == null || seed.Go == null) { DestroySeed(seed); yield break; }
            float   u      = Mathf.Clamp01(t / travel);
            float   e      = u * u * (3f - 2f * u);
            Vector3 target = RingPointWorld(root, rimLocal);
            Vector3 d      = target - start;
            Vector3 side   = new Vector3(-d.y, d.x, 0f) * ReplayArc * Mathf.Sin(Mathf.PI * u);
            seed.Position  = Vector3.Lerp(start, target, e) + side;
            seed.Tick(SeedWorldSize(), SeedTwinkleSpeed());
            yield return null;
        }
        if (ring.Root == null) { DestroySeed(seed); yield break; }

        // ── Bloom: the note digs its dent back in; the contour swells and springs into it ──
        replayed.Add(note);
        var poly = MotifRingGlyphGenerator.GenerateSingleRingAtRadius(
            rec.Role, ring.BinIndex, rec.Color, replayed, rec.BinSteps, rec.OuterR, config, ring.RingOrdinal);
        if (poly?.Points != null) StartSwellThenSettle(ring, poly.Points, dir, rec.OuterR);
        int   petals = isFinal ? config.finalBloomPetals : config.bloomPetals;
        float scale  = isFinal ? config.finalBloomScale  : 1f;
        StartCoroutine(BloomAt(ring, dir, rec.OuterR, petals, scale));

        // ── Absorb: the seed sinks into the dent ──
        Vector3 from = seed.Position;
        for (float t = 0f; t < ReplayAbsorbSeconds; t += Time.deltaTime)
        {
            if (ring.Root == null || seed.Go == null) break;
            float u = Mathf.Clamp01(t / ReplayAbsorbSeconds);
            seed.Position = Vector3.Lerp(from, RingPointWorld(root, tugLocal), u);
            seed.Scale    = 1f - u;
            seed.Tick(SeedWorldSize(), SeedTwinkleSpeed());
            yield return null;
        }
        DestroySeed(seed);
    }

    // Current camera view height relative to home (1 = not zoomed).
    private static float CameraViewFactor()
    {
        var z = CameraZoomDirector.Current;
        if (z == null || !z.HasHome || z.HomeHalfHeight <= 0f) return 1f;
        return Mathf.Clamp(z.ViewHalfHeight / z.HomeHalfHeight, 0.05f, 1f);
    }
}
