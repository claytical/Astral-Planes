using System;
using System.Collections.Generic;
using UnityEngine;

public enum NoteDisplayMode { Particles, Wave }
public enum NoteWaveLayering { Blended, NewestInFront }

// ── Note wave (experiment) ──────────────────────────────────────────────
// Alternative to the particle markers: each track gets its own horizontal lane and draws a line
// across the whole timeline in its role colour, flat where silent, swelling where it has notes.
// While a vehicle carries a note, the other tracks dim.
// A note's envelope eases up to velocity/127 × waveRestHeight01 and eases down over its duration
// (NoteWaveCurve, smoothstep attack/decay). Carrier style (default) fills that envelope with an
// oscillation whose density follows the note's pitch, centred like an audio clip, drawn with an
// additive gradient fill and a feathered outline that brightens while the note plays. As the
// playhead plays a note it swells toward wavePlayHeight01 (the top) and settles back. Ascending notes fade and shrink in lockstep with their rising marker
// (NoteAscensionDirector.GetAscendFade01) and drop out when the note leaves the loop.
// Placed notes show no marker (the wave is the note). While a vehicle carries a track's note,
// that track's open slots show as white ringed dots whose height previews the velocity a
// release would commit right now (Vehicle.TryGetReleaseWindowVelocity): lowest at rest, rising
// to the top on the step. Other tracks' notes sounding over an open slot duck so it stays clear.
// Waves rebuild every frame from track data, so every removal path (ascension, collapse,
// motif clear) is picked up without event wiring.
public partial class NoteVisualizer
{
    [Header("Note Display (experiment)")]
    [Tooltip("Particles = original rising particle markers. Wave = per-track filled envelopes; placed notes show no marker, open slots show as white dots while carrying.")]
    [SerializeField] private NoteDisplayMode displayMode = NoteDisplayMode.Particles;
    [Tooltip("Carrier = an oscillation inside the envelope, centred like an audio clip (pitch sets the wiggle density). Envelope = one-sided smooth shape from the bottom edge.")]
    [SerializeField] private NoteWaveStyle waveStyle = NoteWaveStyle.Carrier;
    [Tooltip("Additive blending: overlapping instruments mix like light (Resources/Materials/NoteWaveFill / NoteWaveLine). Off = plain alpha blend.")]
    [SerializeField] private bool waveAdditive = true;
    [Tooltip("Carrier: oscillation cycles per beat (4 steps) for middle C (MIDI 60). Lower = broader, calmer waves.")]
    [SerializeField, Min(0.05f)] private float waveCarrierCyclesPerBeatAtC4 = 1f;
    [Tooltip("Carrier: how strongly pitch changes the wave density. 1 = doubles per octave, 0.3 = gentle, 0 = same for all notes.")]
    [SerializeField, Range(0f, 1f)] private float waveCarrierPitchSpread = 0.3f;
    [Tooltip("Carrier: how fast the oscillation drifts (cycles per second).")]
    [SerializeField] private float waveScrollCyclesPerSecond = 0.25f;
    [Tooltip("How much a playing note's envelope shimmers (fraction of its height).")]
    [SerializeField, Range(0f, 0.5f)] private float waveShimmerAmount = 0.05f;
    [Tooltip("Centre line of the bottom instrument's lane, as a fraction of the visualizer height. Other lanes are spaced evenly up to Wave Lane Top.")]
    [SerializeField, Range(0f, 1f)] private float waveLaneBottom01 = 0.12f;
    [Tooltip("Centre line of the top instrument's lane, as a fraction of the visualizer height.")]
    [SerializeField, Range(0f, 1f)] private float waveLaneTop01 = 0.55f;
    [Tooltip("How far a full-swell note reaches from its lane's centre line, as a fraction of the visualizer height. Larger than half the lane spacing = neighbouring peaks overlap.")]
    [SerializeField, Range(0.02f, 0.5f)] private float waveAmplitude01 = 0.2f;
    [Tooltip("While a vehicle carries a note, instruments not being placed dim to this brightness.")]
    [SerializeField, Range(0f, 1f)] private float waveUnfocusedDim = 0.35f;
    [Tooltip("Fill alpha at the centre line (Carrier) / bottom (Envelope), as a fraction of the fill alpha at the wave's edge.")]
    [SerializeField, Range(0f, 1f)] private float waveFillInnerAlpha = 0.15f;
    [Tooltip("Outline alpha at rest (fraction of Wave Outline Alpha); it brightens to full while the playhead plays the note.")]
    [SerializeField, Range(0f, 1f)] private float waveOutlineRestAlpha = 0.35f;
    [Tooltip("Blended = tracks layer in controller order. NewestInFront = the track that most recently committed a note draws on top.")]
    [SerializeField] private NoteWaveLayering waveLayering = NoteWaveLayering.Blended;
    [Tooltip("Alpha of each wave's fill (role colour).")]
    [SerializeField, Range(0f, 1f)] private float waveFillAlpha = 0.3f;
    [Tooltip("Alpha of each wave's outline (role colour).")]
    [SerializeField, Range(0f, 1f)] private float waveOutlineAlpha = 1f;
    [Tooltip("Line thickness in timeline (canvas) units. The line is feathered, so its bright core is about half this.")]
    [SerializeField, Min(0f)] private float waveLineWidth = 8f;
    [Tooltip("Rise time into each note, in steps (eases up from whatever was sounding). Clamped to half the note.")]
    [SerializeField, Min(0f)] private float waveAttackSteps = 0.4f;
    [Tooltip("Curve samples per step. Higher = smoother curve, more vertices.")]
    [SerializeField, Range(2, 64)] private int waveSamplesPerStep = 24;
    [Tooltip("Colour of an open placement slot (placeholder) in wave mode. Shown only while a vehicle carries that track's note.")]
    [SerializeField] private Color wavePlaceholderColor = new Color(1f, 1f, 1f, 0.9f);
    [Tooltip("Placeholder dot scale in wave mode (fraction of the marker sprite's normal size).")]
    [SerializeField, Range(0.05f, 2f)] private float wavePlaceholderSize = 0.9f;
    [Tooltip("How far an open slot's fill tints from Wave Placeholder Color toward the placed note's role colour (0 = untinted, 1 = role colour).")]
    [SerializeField, Range(0f, 1f)] private float wavePlaceholderTint01 = 0.5f;
    [Tooltip("Wave height (fraction of the band) of a full-velocity note at rest. Quieter notes scale down from here.")]
    [SerializeField, Range(0f, 1f)] private float waveRestHeight01 = 0.5f;
    [Tooltip("Wave height of a full-velocity note while the playhead is playing it. Quieter notes scale down from here.")]
    [SerializeField, Range(0f, 1f)] private float wavePlayHeight01 = 1f;
    [Tooltip("Steps for a note to swell up once the playhead reaches it.")]
    [SerializeField, Min(0.01f)] private float waveLiveAttackSteps = 0.25f;
    [Tooltip("Minimum steps a played note takes to settle back to rest (longer notes settle over their duration).")]
    [SerializeField, Min(0.1f)] private float waveLiveMinReleaseSteps = 1.5f;
    [Tooltip("Other tracks' notes sounding over an open slot scale to this (fraction of their height) so the slot stays legible.")]
    [SerializeField, Range(0f, 1f)] private float waveDuckScale = 0.6f;
    [Tooltip("How fast notes duck under / recover from an open slot (per second).")]
    [SerializeField, Min(0.1f)] private float waveDuckSpeed = 6f;
    [Tooltip("Log a [WAVE] line per track whenever its wave rebuilds (also on with GameFlowManager.VerboseLogging).")]
    [SerializeField] private bool waveDebugLog = false;
    [Tooltip("Sorting layer for the wave meshes. Markers draw on Default, order 0.")]
    [SerializeField] private string waveSortingLayer = "Default";
    [Tooltip("Sorting order of the back-most wave; each further layer adds 2 (fill, outline). Keep below the markers' 0.")]
    [SerializeField] private int waveBaseSortingOrder = -20;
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
    private NoteDisplayMode _appliedDisplayMode = NoteDisplayMode.Particles;
    private float _wavePlayheadNorm01; // playhead position across the timeline this frame
    // Tracks a vehicle is carrying a note for: frame stamp from UpdateCarryHighlights.
    private readonly Dictionary<InstrumentTrack, int> _waveCarriedTracks = new();
    // Visible open slots this frame (carried track, placeholder step).
    private readonly List<(InstrumentTrack track, int step)> _waveOpenSlots = new(16);
    // Per-note duck multiplier (1 = full height), eased toward its target.
    private readonly Dictionary<(InstrumentTrack, int), float> _waveDuck = new();
    private readonly HashSet<(InstrumentTrack, int)> _waveDuckSeen = new();
    private readonly List<(InstrumentTrack, int)> _waveDuckStale = new(16);
    private bool _waveActiveThisFrame;
    private bool _waveChromeApplied;
    // Lane per track: index among non-null controller tracks (bottom → top), and lane count.
    private readonly Dictionary<InstrumentTrack, int> _waveLaneIndex = new();
    private int _waveLaneCount = 1;
    private float _waveFocusCur = 1f; // focus of the layer being built

    public NoteDisplayMode DisplayMode
    {
        get => displayMode;
        set => displayMode = value;
    }

    private void TickNoteWave(double leaderStartDsp)
    {
        if (displayMode != _appliedDisplayMode || !_waveChromeApplied)
        {
            if (displayMode != _appliedDisplayMode && displayMode == NoteDisplayMode.Particles) RestoreParticleMarkers();
            _appliedDisplayMode = displayMode;
            ApplyWaveModeChrome(displayMode == NoteDisplayMode.Wave);
        }

        bool on = displayMode == NoteDisplayMode.Wave && !_loopMarkersDetached && _ctrl != null && _ctrl.tracks != null;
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
        float focusK = 1f - Mathf.Exp(-waveDuckSpeed * Time.deltaTime);
        if (waveLayering == NoteWaveLayering.NewestInFront)
            _waveOrder.Sort((a, b) => GetOrCreateWaveLayer(a).lastCommitTime.CompareTo(GetOrCreateWaveLayer(b).lastCommitTime));

        for (int i = 0; i < _waveOrder.Count; i++)
        {
            var track = _waveOrder[i];
            var layer = GetOrCreateWaveLayer(track);
            int order = waveBaseSortingOrder + i * 2;
            layer.fillMr.sortingOrder = order;
            layer.lineMr.sortingOrder = order + 1;
            ApplyWaveMaterials(layer);

            float focusTarget = anyCarried && !IsWaveTrackCarried(track) ? waveUnfocusedDim : 1f;
            layer.focus01 = Mathf.Lerp(layer.focus01, focusTarget, focusK);
            _waveFocusCur = layer.focus01;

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
                style = waveStyle,
                attackSteps = waveAttackSteps,
                samplesPerStep = waveSamplesPerStep,
                phaseOffsetCycles = -Time.time * waveScrollCyclesPerSecond,
                shimmer = waveShimmerAmount,
                time = Time.time,
            };
            NoteWaveCurve.Build(_waveNotes, leaderSteps, leaderSteps, leaderSteps, style, _wavePts);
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
    }

    // The particle-mode chrome — the playhead's trail particles (bottom) and the Line of Ascent's
    // particles (top) — has no place over the waves. Renderers only: Playhead.cs keeps emitting
    // every frame, and the ascent line's RectTransform still sets the ascent target.
    private void ApplyWaveModeChrome(bool wave)
    {
        _waveChromeApplied = true;
        if (playheadParticles != null)
        {
            var r = playheadParticles.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.enabled = !wave;
            if (wave) playheadParticles.Clear(true);
        }
        ascensionDirector?.SetAscentParticlesSuppressed(wave);
    }

    private bool IsWaveTrackCarried(InstrumentTrack track) =>
        track != null && _waveCarriedTracks.TryGetValue(track, out int frame) && Time.frameCount - frame <= 2;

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
        h.Add(waveFillAlpha);
        h.Add(waveOutlineAlpha);
        h.Add(waveLineWidth);
        h.Add(waveAttackSteps);
        h.Add(waveSamplesPerStep);
        h.Add(waveStyle);
        h.Add(waveAdditive);

        // Playhead in leader steps (every track's wave spans the leader timeline).
        float playInLoop = Mathf.Repeat(_wavePlayheadNorm01 * leaderSteps, leaderSteps);

        var notes = track.GetPersistentLoopNotes();
        if (notes == null) return h.ToHashCode();
        for (int i = 0; i < notes.Count; i++)
        {
            var n = notes[i];
            if (n.stepIndex < 0 || n.stepIndex >= totalSteps) continue;
            float fade = ascensionDirector != null ? ascensionDirector.GetAscendFade01(track, n.stepIndex) : 1f;
            float dur = Mathf.Max(0.25f, n.duration / TicksPerStep);
            float live = LiveSwell01(Mathf.Repeat(playInLoop - n.stepIndex, leaderSteps), dur);
            float amp = Mathf.Clamp01(n.velocity / 127f) * Mathf.Lerp(waveRestHeight01, wavePlayHeight01, live);

            var key = (track, n.stepIndex);
            float duckTarget = NoteCoversOtherTracksSlot(track, n.stepIndex, dur, leaderSteps) ? waveDuckScale : 1f;
            float duck = _waveDuck.TryGetValue(key, out float d) ? d : 1f;
            duck = Mathf.Lerp(duck, duckTarget, 1f - Mathf.Exp(-waveDuckSpeed * Time.deltaTime));
            _waveDuck[key] = duck;
            _waveDuckSeen.Add(key);
            amp *= duck;
            var wn = new NoteWaveCurve.Note
            {
                start = n.stepIndex,
                dur = dur,
                peak01 = amp,
                fade01 = fade,
                cyclesPerStep = waveCarrierCyclesPerBeatAtC4 * 0.25f * Mathf.Pow(2f, (n.note - 60) / 12f * waveCarrierPitchSpread),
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

    // 0 at rest → 1 as the playhead reaches the note (over waveLiveAttackSteps), then eases back
    // to rest over the note's duration (at least waveLiveMinReleaseSteps).
    private float LiveSwell01(float stepsSinceStart, float durSteps)
    {
        float atk = Mathf.Max(0.01f, waveLiveAttackSteps);
        if (stepsSinceStart < atk) return Smooth01(stepsSinceStart / atk);
        float rel = Mathf.Max(durSteps, waveLiveMinReleaseSteps);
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
    // from waveLaneBottom01 to waveLaneTop01, bottom → top in controller order), extending
    // ±waveAmplitude01 of the height, so neighbouring lanes' peaks may overlap.
    private void GetWaveLaneSpan(InstrumentTrack track, float bottom, float top, out float laneMin, out float laneMax)
    {
        int lane = track != null && _waveLaneIndex.TryGetValue(track, out int li) ? li : 0;
        float height = top - bottom;
        float t = _waveLaneCount > 1 ? lane / (float)(_waveLaneCount - 1) : 0.5f;
        float centre = bottom + height * Mathf.Lerp(waveLaneBottom01, waveLaneTop01, t);
        float amp = height * waveAmplitude01;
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
                  $"style={waveStyle} additive={waveAdditive} notes={_waveNotes.Count} maxVel={maxVel:F0} fade=[{minFade:F2},{maxFade:F2}] maxH={maxH:F2} pts={_wavePts.Count} " +
                  $"steps={totalSteps}/{leaderSteps} color=#{ColorUtility.ToHtmlStringRGB(c)} order={layer.fillMr.sortingOrder}/{layer.lineMr.sortingOrder} " +
                  $"layer={layer.fillMr.sortingLayerName} active={layer.go.activeInHierarchy} x=[{r.xMin:F0},{r.xMax:F0}] y=[{r.yMin:F0},{r.yMax:F0}]");
    }

    // rect = the track's wave frame (lane centre ± amplitude). Carrier: centred on the lane line,
    // signal spans ±amplitude. Envelope: rises from the frame's bottom edge.
    private float WaveBaseY(Rect rect) => waveStyle == NoteWaveStyle.Carrier ? rect.center.y : rect.yMin;
    private float WaveScaleY(Rect rect) => waveStyle == NoteWaveStyle.Carrier ? rect.height * 0.5f : rect.height;

    // Gradient fill between the base line and the signal: brightest at the wave's edge, fading
    // to waveFillInnerAlpha at the base so the shape reads as energy, not a solid block.
    private void BuildWaveFill(Mesh mesh, Rect rect, Color c)
    {
        _waveVerts.Clear(); _waveCols.Clear(); _waveTris.Clear(); _waveUVs.Clear();
        float baseY = WaveBaseY(rect), scaleY = WaveScaleY(rect);
        for (int i = 0; i < _wavePts.Count; i++)
        {
            var p = _wavePts[i];
            float x = Mathf.Lerp(rect.xMin, rect.xMax, p.u);
            var edge = c; edge.a = waveFillAlpha * p.alpha01 * _waveFocusCur;
            var inner = edge; inner.a *= waveFillInnerAlpha;
            _waveVerts.Add(new Vector3(x, baseY, 0f));
            _waveVerts.Add(new Vector3(x, baseY + p.signal * scaleY, 0f));
            _waveCols.Add(inner);
            _waveCols.Add(edge);
            if (i == 0) continue;
            int b = (i - 1) * 2;
            _waveTris.Add(b); _waveTris.Add(b + 1); _waveTris.Add(b + 3);
            _waveTris.Add(b); _waveTris.Add(b + 3); _waveTris.Add(b + 2);
        }
        ApplyWaveMesh(mesh, withUVs: false);
    }

    // Outline as one continuous strip along the signal: each point is offset ±half-width along
    // the normal of its neighbours' chord. UV.y runs 0→1 across the width so RingUnlit's
    // _EdgeSoftness feathers it into a soft glowing line. Faint at rest, bright while playing;
    // dimmed while another track is being placed. Per-vertex colour carries the ascent fade, which a
    // LineRenderer gradient (8 keys max) couldn't.
    private void BuildWaveLine(Mesh mesh, Rect rect, Color c)
    {
        _waveVerts.Clear(); _waveCols.Clear(); _waveTris.Clear(); _waveUVs.Clear();
        float hw = waveLineWidth * 0.5f;
        int n = _wavePts.Count;
        if (hw > 0f && n >= 2)
        {
            for (int i = 0; i < n; i++)
            {
                var pt = _wavePts[i];
                Vector2 prev = WavePos(rect, _wavePts[Mathf.Max(0, i - 1)]);
                Vector2 next = WavePos(rect, _wavePts[Mathf.Min(n - 1, i + 1)]);
                Vector2 pos = WavePos(rect, pt);
                Vector2 d = next - prev;
                if (d.sqrMagnitude < 1e-8f) d = Vector2.right;
                d.Normalize();
                Vector2 off = new Vector2(-d.y, d.x) * hw;
                _waveVerts.Add(pos - off);
                _waveVerts.Add(pos + off);
                float u = pt.u;
                _waveUVs.Add(new Vector2(u, 0f));
                _waveUVs.Add(new Vector2(u, 1f));
                // Drawn edge to edge, silent stretches included (a flat resting line).
                float glow = Mathf.Lerp(waveOutlineRestAlpha, 1f, pt.live01);
                var col = c; col.a = waveOutlineAlpha * glow * pt.alpha01 * _waveFocusCur;
                _waveCols.Add(col);
                _waveCols.Add(col);
                if (i == 0) continue;
                int b = (i - 1) * 2;
                _waveTris.Add(b); _waveTris.Add(b + 1); _waveTris.Add(b + 3);
                _waveTris.Add(b); _waveTris.Add(b + 3); _waveTris.Add(b + 2);
            }
        }
        ApplyWaveMesh(mesh, withUVs: true);
    }

    private Vector2 WavePos(Rect rect, NoteWaveCurve.Point p) =>
        new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, p.u), WaveBaseY(rect) + p.signal * WaveScaleY(rect));

    private void ApplyWaveMesh(Mesh mesh, bool withUVs)
    {
        mesh.Clear();
        mesh.SetVertices(_waveVerts);
        mesh.SetColors(_waveCols);
        if (withUVs) mesh.SetUVs(0, _waveUVs);
        // Both materials are Cull Off, so strip winding doesn't matter.
        mesh.SetTriangles(_waveTris, 0, calculateBounds: true);
    }

    // waveMaterial overrides both; otherwise the additive RingUnlit materials or Sprites/Default.
    private void ApplyWaveMaterials(WaveLayer layer)
    {
        Material fill, line;
        if (waveMaterial != null) { fill = line = waveMaterial; }
        else if (waveAdditive)
        {
            if (_waveFillMatAdd == null) _waveFillMatAdd = Resources.Load<Material>("Materials/NoteWaveFill");
            if (_waveLineMatAdd == null) _waveLineMatAdd = Resources.Load<Material>("Materials/NoteWaveLine");
            fill = _waveFillMatAdd != null ? _waveFillMatAdd : SharedMaterials.SpriteDefault;
            line = _waveLineMatAdd != null ? _waveLineMatAdd : SharedMaterials.SpriteDefault;
        }
        else { fill = line = SharedMaterials.SpriteDefault; }
        if (layer.fillMr.sharedMaterial != fill) layer.fillMr.sharedMaterial = fill;
        if (layer.lineMr.sharedMaterial != line) layer.lineMr.sharedMaterial = line;
    }

    private WaveLayer GetOrCreateWaveLayer(InstrumentTrack track)
    {
        if (_waveLayers.TryGetValue(track, out var layer) && layer.go != null) return layer;

        layer = new WaveLayer();
        layer.go = new GameObject($"NoteWave_{track.name}");
        layer.go.transform.SetParent(transform, worldPositionStays: false);
        layer.go.transform.localPosition = Vector3.zero;
        layer.go.transform.localRotation = Quaternion.identity;
        layer.go.transform.localScale = Vector3.one;

        layer.fill = CreateWaveChild(layer.go.transform, "Fill", SharedMaterials.SpriteDefault, out layer.fillMr);
        layer.line = CreateWaveChild(layer.go.transform, "Outline", SharedMaterials.SpriteDefault, out layer.lineMr);
        ApplyWaveMaterials(layer);

        layer.onCommitted = (t, _) => layer.lastCommitTime = Time.time;
        track.OnNoteCommitted += layer.onCommitted;

        _waveLayers[track] = layer;
        return layer;
    }

    private Mesh CreateWaveChild(Transform parent, string name, Material mat, out MeshRenderer mr)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, worldPositionStays: false);
        var mesh = new Mesh { name = name };
        mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingLayerName = waveSortingLayer;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return mesh;
    }

    private void DestroyWaveLayer(InstrumentTrack track)
    {
        if (!_waveLayers.TryGetValue(track, out var layer)) return;
        _waveLayers.Remove(track);
        if (track != null && layer.onCommitted != null) track.OnNoteCommitted -= layer.onCommitted;
        if (layer.fill != null) Destroy(layer.fill);
        if (layer.line != null) Destroy(layer.line);
        if (layer.go != null) Destroy(layer.go);
    }

    private void SetAllWaveLayersVisible(bool visible)
    {
        foreach (var kv in _waveLayers)
        {
            if (kv.Value.go != null && kv.Value.go.activeSelf != visible) kv.Value.go.SetActive(visible);
            if (!visible) kv.Value.hash = 0; // rebuild on reveal
        }
    }

    /// <summary>Motif reset: wave meshes go with the markers.</summary>
    private void ClearNoteWaves()
    {
        foreach (var kv in _waveLayers)
        {
            kv.Value.hash = 0;
            if (kv.Value.go != null) kv.Value.go.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        _waveStale.Clear();
        _waveStale.AddRange(_waveLayers.Keys);
        for (int i = 0; i < _waveStale.Count; i++) DestroyWaveLayer(_waveStale[i]);
    }

    private void LateUpdate()
    {
        // After vehicles / tethers / MarkerLight have touched markers this frame.
        if (displayMode == NoteDisplayMode.Wave && _waveActiveThisFrame) ApplyWaveMarkers();
    }

    // Placed notes and slots of uncarried tracks: hidden. Open slots of carried tracks: white
    // ringed dot whose height previews the release velocity if committed right now.
    private void ApplyWaveMarkers()
    {
        float bottomY = GetBottomWorldY();
        float topY = GetTopWorldY();
        VehicleConfig cfg = GetWaveVehicleConfig();

        foreach (var kv in noteMarkers)
        {
            var tf = kv.Value;
            if (tf == null) continue;
            var track = kv.Key.Item1;
            var vnm = tf.GetComponent<VisualNoteMarker>();
            var tag = tf.GetComponent<MarkerTag>();
            bool openSlot = tag != null && tag.isPlaceholder && !tag.isAscending && IsWaveTrackCarried(track);

            if (!openSlot)
            {
                if (vnm != null) { vnm.SetWaveMode(true, wavePlaceholderSize); vnm.SetWaveHidden(true); }
                continue;
            }

            if (vnm != null)
            {
                vnm.SetWaveHidden(false);
                // Halfway (by default) toward the colour of the note being placed; alpha from the slot colour.
                var tint = Color.Lerp(wavePlaceholderColor, GetWaveColor(track), wavePlaceholderTint01);
                tint.a = wavePlaceholderColor.a;
                vnm.SetWaveDot(tint, wavePlaceholderSize);
            }

            float vel = PreviewReleaseVelocity(track, kv.Key.Item2, cfg);
            var wp = tf.position;
            // Same frame as the wave: Carrier rises from the lane line, Envelope from the frame
            // bottom, scaled like a full-swell note.
            GetWaveLaneSpan(track, bottomY, topY, out float laneMin, out float laneMax);
            float laneH = laneMax - laneMin;
            bool carrierStyle = waveStyle == NoteWaveStyle.Carrier;
            float baseY = carrierStyle ? (laneMin + laneMax) * 0.5f : laneMin;
            float scaleY = carrierStyle ? laneH * 0.5f : laneH;
            wp.y = baseY + Mathf.Clamp01(vel / 127f) * wavePlayHeight01 * scaleY;
            tf.position = wp;
        }
    }

    // Same gate maths as Vehicle.TryReleaseQueuedNote: distance from the playhead to the slot,
    // through the vehicle's arm-ahead and grace windows.
    private float PreviewReleaseVelocity(InstrumentTrack track, int step, VehicleConfig cfg)
    {
        if (cfg == null || track == null || track.controller == null || _drum == null) return Vehicle.ReleaseVelocityMin;
        if (!track.controller.TryGetRawPlayheadAbsStep(out double rawAbs, out _, out int totalSteps)) return Vehicle.ReleaseVelocityMin;
        int total = Mathf.Max(1, Mathf.Max(totalSteps, track.GetTotalSteps()));
        double fwd = ((step - rawAbs) % total + total) % total;
        double back = total - fwd;
        float armSteps = cfg.EffectiveArmAheadSteps(_drum.Clock.StepSec);
        Vehicle.TryGetReleaseWindowVelocity(fwd, back, armSteps, cfg.manualReleaseGracePeriodSteps, out float vel);
        return vel;
    }

    private static VehicleConfig GetWaveVehicleConfig()
    {
        var vehicles = GameRefs.Vehicles;
        if (vehicles == null) return null;
        for (int i = 0; i < vehicles.Count; i++)
            if (vehicles[i] != null && vehicles[i].Config != null) return vehicles[i].Config;
        return null;
    }

    // Back to particle markers: renderers on, full-size sprite, non-ascending markers on the baseline.
    private void RestoreParticleMarkers()
    {
        SetAllWaveLayersVisible(false);
        float bottomY = GetBottomWorldY();
        foreach (var kv in noteMarkers)
        {
            var tf = kv.Value;
            if (tf == null) continue;
            var vnm = tf.GetComponent<VisualNoteMarker>();
            if (vnm != null) { vnm.SetWaveHidden(false); vnm.SetWaveMode(false, 1f); }
            var tag = tf.GetComponent<MarkerTag>();
            // Undo the wave-dot tint: placeholders back to grey-role, committed to the role colour.
            var track = kv.Key.Item1;
            var ml = tf.GetComponent<MarkerLight>();
            if (track != null && ml != null && ml.sr != null)
            {
                if (tag != null && tag.isPlaceholder) ml.SetGrey(track.DisplayColor);
                else ml.sr.color = track.DisplayColor.WithAlpha(0.5f);
            }
            if (tag != null && tag.isAscending) continue;
            var wp = tf.position;
            wp.y = bottomY;
            tf.position = wp;
        }
    }
}
