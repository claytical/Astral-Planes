using System;
using System.Collections.Generic;
using UnityEngine;

public enum NoteWaveLayering { Blended, NewestInFront }

// ── Note wave ───────────────────────────────────────────────────────────
// The note display: each track gets its own horizontal lane and draws a line across the whole
// timeline in its role colour, flat where silent, swelling where it has notes. While a vehicle
// carries a note, the other tracks dim.
// A note's envelope eases up to velocity/127 × restHeight01 and eases down over its duration
// (NoteWaveCurve, smoothstep attack/decay). Carrier style (default) fills that envelope with an
// oscillation whose density follows the note's pitch, centred like an audio clip, drawn with an
// additive gradient fill and a feathered outline that brightens while the note plays. As the
// playhead plays a note it swells toward playHeight01 and settles back. Ascending notes fade and
// shrink in lockstep with their rising marker (NoteAscensionDirector.GetAscendFade01) and drop
// out when the note leaves the loop.
// Placed notes show no marker (the wave is the note). While a vehicle carries a track's note,
// that track's open slots show as ink dots whose height previews the velocity a release would
// commit right now (Vehicle.TryGetReleaseWindowVelocity): lowest at rest, rising to the top on
// the step. Other tracks' notes sounding over an open slot duck so it stays clear.
// Waves rebuild every frame from track data, so every removal path (ascension, collapse,
// motif clear) is picked up without event wiring. Tuning: NoteVisualizerLookConfig → Wave.
public partial class NoteVisualizer
{
    // Tuning: NoteVisualizerLookConfig → Wave (WaveCfg). Scene-only bits stay here.
    [Header("Note Wave")]
    [Tooltip("Log a [WAVE] line per track whenever its wave rebuilds (also on with GameFlowManager.VerboseLogging).")]
    [SerializeField] private bool waveDebugLog = false;
    [Tooltip("Override material for wave fill and outline (vertex colour). Empty = NoteWaveFill / NoteWaveLine (additive) or Sprites/Default.")]
    [SerializeField] private Material waveMaterial;

    private const float TicksPerStep = 120f; // 480 per quarter, 16th-note steps (InstrumentTrack.TicksToSeconds)

    private sealed class WaveLayer
    {
        public GameObject go;
        public Mesh fill, line;
        public MeshRenderer fillMr, lineMr;
        public int hash;
        public float lastCommitTime;
        public float focus01 = 1f; // dims while another track is being placed
        public Action<InstrumentTrack, int> onCommitted;
    }

    private readonly Dictionary<InstrumentTrack, WaveLayer> _waveLayers = new();
    private readonly List<NoteWaveCurve.Note> _waveNotes = new(64);
    private readonly List<NoteWaveCurve.Point> _wavePts = new(256);
    private readonly List<Vector3> _waveVerts = new(1024);
    private readonly List<Color> _waveCols = new(1024);
    private readonly List<Vector2> _waveUVs = new(1024);
    private Material _waveFillMatAdd, _waveLineMatAdd;
    private readonly List<int> _waveTris = new(2048);
    private readonly List<InstrumentTrack> _waveOrder = new(8);
    private readonly List<InstrumentTrack> _waveStale = new(4);
    private float _wavePlayheadNorm01; // playhead position across the timeline this frame
    // Tracks a vehicle is carrying a note for: frame stamp from UpdateCarryHighlights.
    private readonly Dictionary<InstrumentTrack, int> _waveCarriedTracks = new();
    // Original (authored) steps of each vehicle's on-deck note: frame stamp from MarkOnDeckStep.
    // That open slot draws as an inverted ink dot; every other open slot is solid.
    private readonly Dictionary<(InstrumentTrack, int), int> _waveOnDeckSteps = new();
    private readonly List<(InstrumentTrack, int)> _waveOnDeckStale = new(4);
    // Visible open slots this frame (carried track, placeholder step).
    private readonly List<(InstrumentTrack track, int step)> _waveOpenSlots = new(16);
    // Per-note duck multiplier (1 = full height), eased toward its target.
    private readonly Dictionary<(InstrumentTrack, int), float> _waveDuck = new();
    private readonly HashSet<(InstrumentTrack, int)> _waveDuckSeen = new();
    private readonly List<(InstrumentTrack, int)> _waveDuckStale = new(16);
    private bool _waveActiveThisFrame;
    // Lane per track: index among non-null controller tracks (bottom → top), and lane count.
    private readonly Dictionary<InstrumentTrack, int> _waveLaneIndex = new();
    private int _waveLaneCount = 1;
    private float _waveFocusCur = 1f; // focus of the layer being built

    private void TickNoteWave(double leaderStartDsp)
    {
        // Markers gone with the record: the waves stay only while their notes are departing.
        bool on = (!_loopMarkersDetached || WaveDeparting) && _ctrl != null && _ctrl.tracks != null;
        _waveActiveThisFrame = on;
        if (!on)
        {
            SetAllWaveLayersVisible(false);
            return;
        }

        var tracks = _ctrl.tracks;
        // Same clock and normalisation as MovePlayheadLine, so the swell sits under the playhead.
        var clk = _drum.Clock.WithAnchor(leaderStartDsp);
        _wavePlayheadNorm01 = clk.LeaderLoopSec > 0
            ? Mathf.Repeat((float)(clk.PosInLeader(AudioSettings.dspTime) / clk.LeaderLoopSec), 1f)
            : 0f;
        GatherOpenSlots();
        _waveDuckSeen.Clear();
        BeginWaveDepartureFrame();
        bool departing = WaveDeparting;
        var departLook = LookCfg.recordDeparture;
        if (_selfRect == null) _selfRect = (RectTransform)transform;
        Rect rect = _selfRect.rect;

        // Lanes (controller order, bottom → top) and layer order (back → front).
        _waveOrder.Clear();
        _waveLaneIndex.Clear();
        for (int i = 0; i < tracks.Length; i++)
            if (tracks[i] != null) { _waveLaneIndex[tracks[i]] = _waveOrder.Count; _waveOrder.Add(tracks[i]); }
        _waveLaneCount = Mathf.Max(1, _waveOrder.Count);
        bool anyCarried = false;
        for (int i = 0; i < _waveOrder.Count && !anyCarried; i++) anyCarried = IsWaveTrackCarried(_waveOrder[i]);
        float focusK = 1f - Mathf.Exp(-WaveCfg.duckSpeed * Time.deltaTime);
        if (WaveCfg.layering == NoteWaveLayering.NewestInFront)
            _waveOrder.Sort((a, b) => GetOrCreateWaveLayer(a).lastCommitTime.CompareTo(GetOrCreateWaveLayer(b).lastCommitTime));

        for (int i = 0; i < _waveOrder.Count; i++)
        {
            var track = _waveOrder[i];
            var layer = GetOrCreateWaveLayer(track);
            // Departing: lifted above the collect close-up's dim, under the lane dots (Foreground 10).
            string sortLayer = departing ? departLook.waveLiftSortingLayer : WaveCfg.sortingLayer;
            int order = departing ? departLook.waveLiftSortingOrder : WaveCfg.baseSortingOrder + i * 2;
            if (layer.fillMr.sortingLayerName != sortLayer) layer.fillMr.sortingLayerName = sortLayer;
            if (layer.lineMr.sortingLayerName != sortLayer) layer.lineMr.sortingLayerName = sortLayer;
            layer.fillMr.sortingOrder = order;
            layer.lineMr.sortingOrder = departing ? order : order + 1;
            ApplyWaveMaterials(layer);

            float focusTarget = anyCarried && !IsWaveTrackCarried(track) ? WaveCfg.unfocusedDim : 1f;
            layer.focus01 = Mathf.Lerp(layer.focus01, focusTarget, focusK);
            _waveFocusCur = layer.focus01 * (departing ? _waveDepartAlive : 1f);

            // Every track draws a line across the whole timeline, flat where it's silent.
            int hash = CollectWaveNotes(track, rect, out int totalSteps, out int leaderSteps);
            layer.go.SetActive(true);
            Rect r = GetWaveRect(track, rect);
            Color c = GetWaveColor(track);
            // Rebuilt every frame (the playhead animates it); the hash only gates the debug log.
            // Every track spans the leader timeline: a track whose filled bins end early is
            // silent (flat) after them, as it sounds — nothing repeats, notes wrap at the leader end.
            var style = new NoteWaveCurve.Style
            {
                style = WaveCfg.style,
                attackSteps = WaveCfg.attackSteps,
                samplesPerStep = WaveCfg.samplesPerStep,
                phaseOffsetCycles = -Time.time * WaveCfg.scrollCyclesPerSecond,
                shimmer = WaveCfg.shimmerAmount,
                time = Time.time,
            };
            NoteWaveCurve.Build(_waveNotes, leaderSteps, leaderSteps, leaderSteps, style, _wavePts);
            ExtendWaveToCanvasEdges(r);
            BuildWaveFill(layer.fill, r, c);
            BuildWaveLine(layer.line, r, c);
            hash = HashCode.Combine(hash, r.xMin, r.xMax, c);
            if (hash != layer.hash)
            {
                layer.hash = hash;
                if (WaveLogOn) LogWaveRebuild(track, layer, r, c, totalSteps, leaderSteps);
            }
        }

        // Drop layers whose track left the controller.
        _waveStale.Clear();
        foreach (var kv in _waveLayers)
            if (kv.Key == null || Array.IndexOf(tracks, kv.Key) < 0) _waveStale.Add(kv.Key);
        for (int i = 0; i < _waveStale.Count; i++) DestroyWaveLayer(_waveStale[i]);

        // Forget duck state for notes that are gone.
        _waveDuckStale.Clear();
        foreach (var k in _waveDuck.Keys)
            if (!_waveDuckSeen.Contains(k)) _waveDuckStale.Add(k);
        for (int i = 0; i < _waveDuckStale.Count; i++) _waveDuck.Remove(_waveDuckStale[i]);

        EndWaveDepartureFrame();
    }

    private static readonly Vector3[] s_canvasCorners = new Vector3[4];

    // The timeline is inset from the screen edges (timelineSidePadding) so edge notes aren't
    // clipped; the lane lines carry on flat out to the canvas edges so they span the screen.
    // u beyond [0,1] maps outside the row span (the mesh builders lerp unclamped).
    private void ExtendWaveToCanvasEdges(Rect r)
    {
        if (_wavePts.Count < 2 || r.width <= 1e-3f || _worldSpaceCanvas == null) return;
        var canvasRect = _worldSpaceCanvas.rootCanvas.transform as RectTransform;
        if (canvasRect == null) return;
        canvasRect.GetWorldCorners(s_canvasCorners); // [0]=BL [3]=BR
        float left  = transform.InverseTransformPoint(s_canvasCorners[0]).x;
        float right = transform.InverseTransformPoint(s_canvasCorners[3]).x;
        float uL = (left - r.xMin) / r.width;
        float uR = (right - r.xMin) / r.width;
        if (uL < _wavePts[0].u - 1e-4f)
            _wavePts.Insert(0, new NoteWaveCurve.Point { u = uL, alpha01 = 1f });
        if (uR > _wavePts[_wavePts.Count - 1].u + 1e-4f)
            _wavePts.Add(new NoteWaveCurve.Point { u = uR, alpha01 = 1f });
    }

    // The playhead line itself stays; any particle system under it (pre-wave scene chrome) is
    // switched off. The Line of Ascent keeps its particles off itself (NoteAscensionDirector).
    private void ApplyWaveChrome()
    {
        if (playheadLine == null) return;
        foreach (var ps in playheadLine.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.enabled = false;
        }
    }

    private bool IsWaveTrackCarried(InstrumentTrack track) =>
        track != null && _waveCarriedTracks.TryGetValue(track, out int frame) && Time.frameCount - frame <= WaveCfg.carriedGraceFrames;

    private bool IsWaveOnDeckStep(InstrumentTrack track, int step) =>
        track != null && _waveOnDeckSteps.TryGetValue((track, step), out int frame) && Time.frameCount - frame <= WaveCfg.carriedGraceFrames;

    // Drops on-deck stamps past the grace window so the map doesn't grow over a session.
    private void PruneWaveOnDeckSteps()
    {
        if (_waveOnDeckSteps.Count == 0) return;
        _waveOnDeckStale.Clear();
        foreach (var kv in _waveOnDeckSteps)
            if (kv.Key.Item1 == null || Time.frameCount - kv.Value > WaveCfg.carriedGraceFrames) _waveOnDeckStale.Add(kv.Key);
        for (int i = 0; i < _waveOnDeckStale.Count; i++) _waveOnDeckSteps.Remove(_waveOnDeckStale[i]);
    }

    private void GatherOpenSlots()
    {
        _waveOpenSlots.Clear();
        foreach (var kv in noteMarkers)
        {
            var tf = kv.Value;
            if (tf == null) continue;
            var tag = tf.GetComponent<MarkerTag>();
            if (tag == null || !tag.isPlaceholder || tag.isAscending) continue;
            if (!IsWaveTrackCarried(kv.Key.Item1)) continue;
            _waveOpenSlots.Add((kv.Key.Item1, kv.Key.Item2));
        }
    }

    // A note on another track sounding over an open slot's step ducks.
    private bool NoteCoversOtherTracksSlot(InstrumentTrack track, int start, float dur, int totalSteps)
    {
        for (int i = 0; i < _waveOpenSlots.Count; i++)
        {
            var slot = _waveOpenSlots[i];
            if (slot.track == track) continue;
            if (Mathf.Repeat(slot.step - start, totalSteps) < dur) return true;
        }
        return false;
    }

    // Fills _waveNotes for the track and returns a hash of everything the mesh depends on.
    private int CollectWaveNotes(InstrumentTrack track, Rect rect, out int totalSteps, out int leaderSteps)
    {
        _waveNotes.Clear();
        totalSteps = Mathf.Max(1, track.GetTotalSteps());
        int binSize = Mathf.Max(1, track.BinSize());
        leaderSteps = GetLeaderBinsForPlacement(track, totalSteps, binSize) * binSize;

        var h = new HashCode();
        h.Add(totalSteps);
        h.Add(leaderSteps);
        h.Add(rect.width);
        h.Add(rect.height);
        h.Add(WaveCfg.fillAlpha);
        h.Add(WaveCfg.outlineAlpha);
        h.Add(WaveCfg.lineWidth);
        h.Add(WaveCfg.attackSteps);
        h.Add(WaveCfg.samplesPerStep);
        h.Add(WaveCfg.style);
        h.Add(WaveCfg.additive);

        // Playhead in leader steps (every track's wave spans the leader timeline).
        float playInLoop = Mathf.Repeat(_wavePlayheadNorm01 * leaderSteps, leaderSteps);

        var notes = track.GetPersistentLoopNotes();
        if (notes == null) return h.ToHashCode();
        for (int i = 0; i < notes.Count; i++)
        {
            var n = notes[i];
            if (n.stepIndex < 0 || n.stepIndex >= totalSteps) continue;
            float fade = ascensionDirector != null ? ascensionDirector.GetAscendFade01(track, n.stepIndex) : 1f;
            fade *= WaveDepartureFade(track, n.stepIndex);
            float dur = Mathf.Max(WaveCfg.minNoteSteps, n.duration / TicksPerStep);
            float live = LiveSwell01(Mathf.Repeat(playInLoop - n.stepIndex, leaderSteps), dur);
            float amp = Mathf.Clamp01(n.velocity / 127f) * Mathf.Lerp(WaveCfg.restHeight01, WaveCfg.playHeight01, live);

            var key = (track, n.stepIndex);
            float duckTarget = NoteCoversOtherTracksSlot(track, n.stepIndex, dur, leaderSteps) ? WaveCfg.duckScale : 1f;
            float duck = _waveDuck.TryGetValue(key, out float d) ? d : 1f;
            duck = Mathf.Lerp(duck, duckTarget, 1f - Mathf.Exp(-WaveCfg.duckSpeed * Time.deltaTime));
            _waveDuck[key] = duck;
            _waveDuckSeen.Add(key);
            amp *= duck;
            var wn = new NoteWaveCurve.Note
            {
                start = n.stepIndex,
                dur = dur,
                peak01 = amp,
                fade01 = fade,
                cyclesPerStep = WaveCfg.carrierCyclesPerBeatAtC4 * 0.25f * Mathf.Pow(2f, (n.note - 60) / 12f * WaveCfg.carrierPitchSpread),
                live01 = live,
            };
            _waveNotes.Add(wn);
            h.Add(n.stepIndex);
            h.Add(n.duration);
            h.Add(n.velocity);
            h.Add(Mathf.RoundToInt(fade * 1000f));
        }
        return h.ToHashCode();
    }

    // 0 at rest → 1 as the playhead reaches the note (over WaveCfg.liveAttackSteps), then eases back
    // to rest over the note's duration (at least WaveCfg.liveMinReleaseSteps).
    private float LiveSwell01(float stepsSinceStart, float durSteps)
    {
        float atk = Mathf.Max(0.01f, WaveCfg.liveAttackSteps);
        if (stepsSinceStart < atk) return Smooth01(stepsSinceStart / atk);
        float rel = Mathf.Max(durSteps, WaveCfg.liveMinReleaseSteps);
        return 1f - Smooth01((stepsSinceStart - atk) / rel);
    }

    private static float Smooth01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    // The track's lane within the visualizer's rect, with x narrowed to the track's row span in
    // visualizer-local space, so the wave lines up with the markers (ComputeXLocalForTrack).
    private Rect GetWaveRect(InstrumentTrack track, Rect rect)
    {
        GetWaveLaneSpan(track, rect.yMin, rect.yMax, out float y0, out float y1);
        int idx = Array.IndexOf(_ctrl.tracks, track);
        if (trackRows == null || idx < 0 || idx >= trackRows.Count || trackRows[idx] == null)
            return Rect.MinMaxRect(rect.xMin, y0, rect.xMax, y1);
        var row = trackRows[idx];
        Rect rr = row.rect;
        float x0 = transform.InverseTransformPoint(row.TransformPoint(new Vector3(rr.xMin, 0f, 0f))).x;
        float x1 = transform.InverseTransformPoint(row.TransformPoint(new Vector3(rr.xMax, 0f, 0f))).x;
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    // The track's wave frame within [bottom, top]: centred on its lane line (lanes evenly spaced
    // from WaveCfg.laneBottom01 to WaveCfg.laneTop01, bottom → top in controller order), extending
    // ±WaveCfg.amplitude01 of the height, so neighbouring lanes' peaks may overlap.
    private void GetWaveLaneSpan(InstrumentTrack track, float bottom, float top, out float laneMin, out float laneMax)
    {
        int lane = track != null && _waveLaneIndex.TryGetValue(track, out int li) ? li : 0;
        float height = top - bottom;
        float t = _waveLaneCount > 1 ? lane / (float)(_waveLaneCount - 1) : 0.5f;
        float centre = bottom + height * Mathf.Lerp(WaveCfg.laneBottom01, WaveCfg.laneTop01, t);
        float amp = height * WaveCfg.amplitude01;
        laneMin = centre - amp;
        laneMax = centre + amp;
    }

    // The motif's own instrument colour (ActiveProfile → voice colour), same as the markers.
    // Not MusicalRoleProfileLibrary.GetProfile(role): each role has many profiles and that
    // returns the alphabetically first one (e.g. a green Harmony when the motif's is purple).
    private static Color GetWaveColor(InstrumentTrack track)
    {
        Color c = track.DisplayColor;
        c.a = 1f;
        return c;
    }

    private bool WaveLogOn => waveDebugLog || GameFlowManager.VerboseLogging;

    private void LogWaveRebuild(InstrumentTrack track, WaveLayer layer, Rect r, Color c, int totalSteps, int leaderSteps)
    {
        float maxVel = 0f, minFade = 1f, maxFade = 0f, maxH = 0f;
        for (int i = 0; i < _waveNotes.Count; i++)
        {
            maxVel = Mathf.Max(maxVel, _waveNotes[i].peak01 * 127f);
            minFade = Mathf.Min(minFade, _waveNotes[i].fade01);
            maxFade = Mathf.Max(maxFade, _waveNotes[i].fade01);
        }
        for (int i = 0; i < _wavePts.Count; i++) maxH = Mathf.Max(maxH, _wavePts[i].env01);
        Debug.Log($"[WAVE] track={track.name} role={track.assignedRole} profile={(track.ActiveProfile != null ? track.ActiveProfile.name : "null")} " +
                  $"style={WaveCfg.style} additive={WaveCfg.additive} notes={_waveNotes.Count} maxVel={maxVel:F0} fade=[{minFade:F2},{maxFade:F2}] maxH={maxH:F2} pts={_wavePts.Count} " +
                  $"steps={totalSteps}/{leaderSteps} color=#{ColorUtility.ToHtmlStringRGB(c)} order={layer.fillMr.sortingOrder}/{layer.lineMr.sortingOrder} " +
                  $"layer={layer.fillMr.sortingLayerName} active={layer.go.activeInHierarchy} x=[{r.xMin:F0},{r.xMax:F0}] y=[{r.yMin:F0},{r.yMax:F0}]");
    }

    private void OnDestroy()
    {
        _waveStale.Clear();
        _waveStale.AddRange(_waveLayers.Keys);
        for (int i = 0; i < _waveStale.Count; i++) DestroyWaveLayer(_waveStale[i]);
    }
}
