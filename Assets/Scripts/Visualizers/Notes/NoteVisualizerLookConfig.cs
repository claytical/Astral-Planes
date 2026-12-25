using System;
using UnityEngine;

/// <summary>
/// How the note visualizer looks: the per-track note waves, the open-slot ink dots, the note
/// tethers, the ascent line target and the record-departure swirl. Presentation only — nothing
/// here changes what notes play or when. One asset (Resources/Config/Music/Visual/NoteVisualizerLookConfig),
/// read by NoteVisualizer, VisualNoteMarker, NoteTether and NoteAscensionDirector.
/// (docs/audits/NOTE_VISUALIZER_AUDIT.md)
/// </summary>
[CreateAssetMenu(fileName = "NoteVisualizerLookConfig", menuName = "Astral Planes/Music/Note Visualizer Look Config")]
public class NoteVisualizerLookConfig : ScriptableObject
{
    private const string ResourcesPath = "Config/Music/Visual/NoteVisualizerLookConfig";
    private static NoteVisualizerLookConfig s_default;

    /// <summary>The assigned config, else Resources/Config/Music/Visual/NoteVisualizerLookConfig, else field defaults. Never null.</summary>
    public static NoteVisualizerLookConfig OrDefault(NoteVisualizerLookConfig assigned, UnityEngine.Object context)
    {
        if (assigned != null) return assigned;
        if (s_default == null)
        {
            s_default = Resources.Load<NoteVisualizerLookConfig>(ResourcesPath);
            if (s_default == null)
            {
                Debug.LogError($"[NoteVisualizerLookConfig] {(context ? context.name : "?")}: no config assigned and none at Resources/{ResourcesPath}; using field defaults.");
                s_default = CreateInstance<NoteVisualizerLookConfig>();
                s_default.hideFlags = HideFlags.HideAndDontSave;
            }
        }
        return s_default;
    }

    // ───────────────────────── Layout ─────────────────────────

    [Header("Layout")]
    [Tooltip("Canvas units of empty space left and right of the note timeline, so edge steps aren't clipped by the screen edge. The playhead sweeps the same inset span.")]
    [Min(0f)] public float timelineSidePadding = 60f;

    // ───────────────────────── Wave ─────────────────────────

    [Serializable]
    public sealed class WaveLook
    {
        [Header("Shape")]
        [Tooltip("Carrier = an oscillation inside the envelope, centred like an audio clip (pitch sets the wiggle density). Envelope = one-sided smooth shape from the bottom edge.")]
        public NoteWaveStyle style = NoteWaveStyle.Carrier;
        [Tooltip("Blended = tracks layer in controller order. NewestInFront = the track that most recently committed a note draws on top.")]
        public NoteWaveLayering layering = NoteWaveLayering.Blended;
        [Tooltip("Carrier: oscillation cycles per beat (4 steps) for middle C (MIDI 60). Lower = broader, calmer waves.")]
        [Min(0.05f)] public float carrierCyclesPerBeatAtC4 = 1f;
        [Tooltip("Carrier: how strongly pitch changes the wave density. 1 = doubles per octave, 0.3 = gentle, 0 = same for all notes.")]
        [Range(0f, 1f)] public float carrierPitchSpread = 0.3f;
        [Tooltip("Carrier: how fast the oscillation drifts (cycles per second).")]
        public float scrollCyclesPerSecond = 0.25f;
        [Tooltip("How much a playing note's envelope shimmers (fraction of its height).")]
        [Range(0f, 0.5f)] public float shimmerAmount = 0.05f;
        [Tooltip("Rise time into each note, in steps (eases up from whatever was sounding). Clamped to half the note.")]
        [Min(0f)] public float attackSteps = 0.4f;
        [Tooltip("Shortest note the wave draws, in steps.")]
        [Min(0.05f)] public float minNoteSteps = 0.25f;
        [Tooltip("Curve samples per step. Higher = smoother curve, more vertices.")]
        [Range(2, 64)] public int samplesPerStep = 24;

        [Header("Lanes")]
        [Tooltip("Centre line of the bottom instrument's lane, as a fraction of the visualizer height. Other lanes are spaced evenly up to Lane Top.")]
        [Range(0f, 1f)] public float laneBottom01 = 0.12f;
        [Tooltip("Centre line of the top instrument's lane, as a fraction of the visualizer height.")]
        [Range(0f, 1f)] public float laneTop01 = 0.55f;
        [Tooltip("How far a full-swell note reaches from its lane's centre line, as a fraction of the visualizer height. Larger than half the lane spacing = neighbouring peaks overlap.")]
        [Range(0.02f, 0.5f)] public float amplitude01 = 0.2f;

        [Header("Height & playhead swell")]
        [Tooltip("Wave height (fraction of the band) of a full-velocity note at rest. Quieter notes scale down from here.")]
        [Range(0f, 1f)] public float restHeight01 = 0.5f;
        [Tooltip("Wave height of a full-velocity note while the playhead is playing it. Quieter notes scale down from here.")]
        [Range(0f, 1f)] public float playHeight01 = 1f;
        [Tooltip("Steps for a note to swell up once the playhead reaches it.")]
        [Min(0.01f)] public float liveAttackSteps = 0.25f;
        [Tooltip("Minimum steps a played note takes to settle back to rest (longer notes settle over their duration).")]
        [Min(0.1f)] public float liveMinReleaseSteps = 1.5f;

        [Header("Fill & outline")]
        [Tooltip("Additive blending: overlapping instruments mix like light (Resources/Materials/NoteWaveFill / NoteWaveLine). Off = plain alpha blend.")]
        public bool additive = true;
        [Tooltip("Alpha of each wave's fill (role colour).")]
        [Range(0f, 1f)] public float fillAlpha = 0.3f;
        [Tooltip("Fill alpha at the centre line (Carrier) / bottom (Envelope), as a fraction of the fill alpha at the wave's edge.")]
        [Range(0f, 1f)] public float fillInnerAlpha = 0.15f;
        [Tooltip("Alpha of each wave's outline (role colour).")]
        [Range(0f, 1f)] public float outlineAlpha = 1f;
        [Tooltip("Outline alpha at rest (fraction of Outline Alpha); it brightens to full while the playhead plays the note.")]
        [Range(0f, 1f)] public float outlineRestAlpha = 0.35f;
        [Tooltip("Line thickness in timeline (canvas) units. The line is feathered, so its bright core is about half this.")]
        [Min(0f)] public float lineWidth = 8f;

        [Header("Placing a note")]
        [Tooltip("While a vehicle carries a note, instruments not being placed dim to this brightness.")]
        [Range(0f, 1f)] public float unfocusedDim = 0.35f;
        [Tooltip("Other tracks' notes sounding over an open slot scale to this (fraction of their height) so the slot stays legible.")]
        [Range(0f, 1f)] public float duckScale = 0.6f;
        [Tooltip("How fast notes duck under / recover from an open slot, and tracks dim / undim (per second).")]
        [Min(0.1f)] public float duckSpeed = 6f;
        [Tooltip("Frames a track still counts as carried after the last vehicle report (bridges a missed frame).")]
        [Min(1)] public int carriedGraceFrames = 2;

        [Header("Open slots (placeholders)")]
        [Tooltip("Colour of an open placement slot. Shown only while a vehicle carries that track's note.")]
        public Color placeholderColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("How far an open slot tints from Placeholder Color toward the track's role colour (0 = untinted, 1 = role colour).")]
        [Range(0f, 1f)] public float placeholderTint01 = 0.5f;
        [Tooltip("Open-slot dot scale (fraction of the marker sprite's normal size).")]
        [Range(0.05f, 2f)] public float placeholderSize = 0.9f;

        [Header("Sorting")]
        [Tooltip("Sorting layer for the wave meshes. Markers draw on Default, order 0.")]
        public string sortingLayer = "Default";
        [Tooltip("Sorting order of the back-most wave; each further layer adds 2 (fill, outline). Keep below the markers' 0.")]
        public int baseSortingOrder = -20;
    }

    [Tooltip("Per-track note waves (NoteVisualizer.Wave).")]
    public WaveLook wave = new();

    // ───────────────────────── Marker ─────────────────────────

    [Serializable]
    public sealed class MarkerLook
    {
        [Tooltip("Seconds a new open slot takes to grow in. 0 = appears at full size.")]
        [Min(0f)] public float scaleInSeconds = 0.35f;
        [Tooltip("Resolution of the generated ink-dot texture (rim/ink/fill come from CollectableLookConfig → Note Contrast).")]
        [Range(16, 512)] public int inkDotTextureSize = 128;
    }

    [Tooltip("Timeline marker dots (VisualNoteMarker).")]
    public MarkerLook marker = new();

    // ───────────────────────── Tether ─────────────────────────

    [Serializable]
    public sealed class TetherLook
    {
        [Header("Curve")]
        [Tooltip("Points along the cable. Higher = smoother curve, more cost per tether.")]
        [Range(8, 128)] public int segments = 57;
        [Tooltip("How far the cable droops between its ends (×120 screen px, clamped 12–160).")]
        public float sag = 0.2f;
        [Tooltip("Side-to-side wobble of the cable (×35 screen px). Tapers off near the marker end.")]
        public float noiseAmp = 0.3f;
        [Tooltip("How fast the wobble changes.")]
        public float noiseSpeed = 2f;
        [Tooltip("Where along the cable (0–1) the wobble starts tapering to 0 at the marker end.")]
        [Range(0f, 1f)] public float wobbleTaperStart01 = 0.8f;
        [Tooltip("How late the cable commits to the marker: points are spaced by u^this. 1 = even.")]
        [Min(0.1f)] public float lateCommitExponent = 2.2f;

        [Header("Style")]
        [Tooltip("Cable width. The release-progress widening multiplies this.")]
        public float baseWidth = 0.25f;
        [Tooltip("Cable colour before it is bound. Replaced by the note's role colour when connected.")]
        public Color idleColor = new Color(1f, 1f, 1f, 0.6039216f);
        [Tooltip("Width multiplier with plenty of time left to release.")]
        public float releaseWidthMin = 1f;
        [Tooltip("Width multiplier when the release window is closing.")]
        public float releaseWidthMax = 3.5f;
        [Tooltip("Sorting layer for the cable and its sparkles (above ring backing and dust).")]
        public string sortingLayer = "Foreground";
        public int lineSortingOrder = 10;
        public int shimmerSortingOrder = 40;

        [Header("Shimmer (particles)")]
        [Tooltip("Sparkle particles along the cable.")]
        public bool shimmerEnabled = true;
        [Tooltip("Sparkles per second per world unit of cable length.")]
        public float shimmerRatePerUnit = 6f;
        [Tooltip("Seconds each sparkle lives (at least 0.25).")]
        public float shimmerLifetime = 0.35f;
        [Tooltip("Sparkle size in world units (at least 0.06).")]
        public float shimmerSize = 0.03f;
        [Tooltip("Sparkle opacity (randomized down to 60% of this). Colour comes from the role colour.")]
        [Range(0f, 1f)] public float shimmerAlpha = 0.5f;

        [Header("Drip (particles)")]
        [Tooltip("Starting speed of the droplets pushed along the cable from the note end; they slow to 20% over their life.")]
        public float dripBaseSpeed = 0.6f;
        [Tooltip("Particle gravity on the droplets. 0 = no fall; they only follow the cable direction.")]
        public float dripGravity = 0.5f;

        [Header("Pluck (soft ring bump: 'a note is here, hit harder')")]
        [Min(0.05f)] public float pluckSeconds = 0.4f;
        public float pluckAmplitudePx = 18f;
        public float pluckHz = 14f;

        [Header("Plumbing")]
        [Tooltip("Seconds a missing end (e.g. its marker not created yet) is tolerated before the tether destroys itself, unless the end can still be rebound.")]
        [Min(0f)] public float endpointNullGrace = 0.6f;
    }

    [Tooltip("Cables from a carried note / ring preview to its timeline slot (NoteTether).")]
    public TetherLook tether = new();

    // ───────────────────────── Ascension ─────────────────────────

    [Serializable]
    public sealed class AscensionLook
    {
        [Tooltip("World-space Y padding above the Line of Ascent that rising notes aim for.")]
        public float lineWorldPadding = 0f;
    }

    [Tooltip("Rising notes (NoteAscensionDirector). How many loops a note takes to rise is gameplay: NoteAscensionDirector.ascendLoops.")]
    public AscensionLook ascension = new();

    // ───────────────────────── Record departure ─────────────────────────

    [Serializable]
    public sealed class RecordDepartureLook
    {
        [Tooltip("Random start delay per marker, as a fraction of the converge time.")]
        [Range(0f, 0.9f)] public float maxStartDelay01 = 0.35f;
        [Tooltip("Travel time per marker as a fraction of the time left after its delay (random in this range).")]
        public Vector2 durationScale = new(0.65f, 1f);
        [Tooltip("Turns swept around the record centre (random in this range).")]
        public Vector2 twistTurns = new(0.6f, 1.6f);
        [Tooltip("Pull curve exponent (>1 lingers wide, then rushes in; random in this range).")]
        public Vector2 pullExponent = new(1.6f, 3.2f);
        [Tooltip("Exponent on the angular sweep: higher = whips round faster near the centre.")]
        [Min(0.1f)] public float sweepExponent = 1.4f;
        [Tooltip("Wobble across the flow, as a fraction of the start radius (random in this range).")]
        public Vector2 wobbleAmplitude01 = new(0.04f, 0.14f);
        [Tooltip("Wobble cycles over the trip (random in this range).")]
        public Vector2 wobbleCycles = new(2f, 5f);
        [Tooltip("Marker scale when it reaches the record centre (fraction of its start scale).")]
        [Range(0f, 1f)] public float endScale = 0.35f;

        [Header("Waves while the notes leave")]
        [Tooltip("Swirl: the waves fade out over this fraction of the converge time (notes lift off as dots).")]
        [Range(0.05f, 1f)] public float waveFadeOfConverge01 = 0.6f;
        [Tooltip("Fade for whatever is left once every note has gone (and the shortest swirl fade).")]
        [Min(0.01f)] public float waveFinalFadeSeconds = 0.5f;
        [Tooltip("Collect close-up: if the waves were never faded (no hit), they fade after this long anyway.")]
        [Min(1f)] public float waveSafetySeconds = 30f;
        [Tooltip("Collect close-up: seconds for the whole wave and its lane lines to fade out once a ship hits the record.")]
        [Min(0.01f)] public float waveCollectFadeSeconds = 0.6f;
        [Tooltip("While notes leave, the waves draw on this layer/order: above the close-up's dim (Foreground 6), under the collect close-up's lane dots (Foreground 10).")]
        public string waveLiftSortingLayer = "Foreground";
        public int waveLiftSortingOrder = 7;
    }

    [Tooltip("Notes leaving with the record: the spin-off swirl and the waves during the swirl / collect close-up lanes (NoteVisualizer.RecordDeparture, WaveDeparture).")]
    public RecordDepartureLook recordDeparture = new();
}
