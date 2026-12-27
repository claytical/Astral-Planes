using UnityEngine;

// Base look shared by every ring glyph: the layout of the ring stack, the two visual layers each
// ring has — a "Guide Circle" (the filled annulus, "Fill" in code) and a "Notation Line" (the
// LineRenderer contour that dips inward at each note, "Contour" in code) — placeholder rings,
// draw-in timing and the backdrop discs.
//
// Abstract: every asset is one of two concrete modes —
//   InGameRingGlyphConfig   — the gameplay record (bin rings, travel dots, dock, beat, collect close-up, exit)
//   PlaybackRingGlyphConfig — the PhaseLibrary carousel / RingPreviewPlayer / album art (bands, highlight, note pulse)
// MotifRingGlyphApplicator holds one `config` and reads mode fields through GameCfg / PlayCfg.
public abstract class RingGlyphConfig : ScriptableObject
{
    [Header("Layout")]
    [Tooltip("Size of the hole at the centre: inner edge radius of the innermost ring, in local units. " +
             "Honored literally by the carousel's selected glyph and by gameplay rings (which are then " +
             "scaled to the play area). Ignored by carousel unselected glyphs, which are fixed-fit.")]
    public float innerRadius = 0.08f;

    [Tooltip("Radial thickness of each filled ring in local units. Ignored by carousel unselected " +
             "glyphs (fixed-fit picks its own thickness).")]
    public float ringThickness = 0.04f;

    [Tooltip("Gap between the outer edge of one ring and the inner edge of the next. Gameplay and " +
             "locked-preview rings use it as the uniform gap everywhere. Playback record rings " +
             "(AnimateApply/ApplyVinyl) use it only WITHIN a bin's band — see PlaybackRingGlyphConfig." +
             "interBinSpacing for the gap between bands; in fixed-fit only their ratio matters.")]
    public float ringSpacing = 0.02f;

    [Range(64, 512)]
    [Tooltip("Number of vertices per ring. Higher values = smoother notch curves. Feeds the Fill mesh's " +
             "triangle count, the Contour's point count, and the background discs' mesh resolution.")]
    public int segments = 256;

    [Tooltip("Radians added to every ring-angle calculation (contour points, note dips, travel-dot/" +
             "tether landing spots, the note-fired firework, and the draw-in sweep's progress angle), " +
             "rotating where angle=0 sits for the WHOLE stack — purely cosmetic (which point the " +
             "draw-in sweep visibly starts from; 0 is 3 o'clock, Mathf.PI/2 the default is 12 " +
             "o'clock). Every angle formula in the ring-glyph pipeline adds this same base offset, " +
             "so changing it rotates the whole system together. Each ring ALSO gets its own extra " +
             "stagger on top of this shared base — see MotifRingGlyphGenerator.RingOrdinalAngleJitter " +
             "— since the Contour's coincident start/end point (BuildRingPoints duplicates the first " +
             "point to close the ring; see MotifRingGlyphApplicator.RingBuilder.cs for why loop=true " +
             "isn't used instead) leaves a faint per-ring seam kink, and every ring in a stack sharing " +
             "this one base offset would otherwise line their kinks up into one visible radial line.")]
    public float ringStartAngleOffset = Mathf.PI / 2f;

    [Header("Guide Circle — Fill")]
    [Tooltip("Material for filled annulus rings. Must support alpha blending. " +
             "Assign a URP Unlit/Transparent or Sprites/Default material. Also applied to the two " +
             "background backdrop discs (CreateBackgroundDisc) — not just the ring fills.")]
    public Material ringMeshMaterial;

    [Range(0f, 1f)]
    [Tooltip("Base alpha applied to all filled rings. Low values allow rings to stack " +
             "on top of each other without fully obscuring what is behind.")]
    public float ringAlpha = 0.45f;

    [Header("Notation Line — Contour")]
    [Range(0f, 1f)]
    [Tooltip("Alpha for the contour LineRenderer. 1 = fully opaque track color.")]
    public float contourAlpha = 1f;

    [Tooltip("LineRenderer width in local units. In-game record: also the width of the placeholder " +
             "(not-yet-recorded) rings, so committed and placeholder rings share one line weight.")]
    public float lineWidth = 0.003f;

    [Range(0f, 1f)]
    [Tooltip("Contour notch depth at a note, as a fraction of that ring's own radius (outer rings dip farther in " +
             "absolute terms). 1 reaches the exact center of the glyph. Also sets where travel dots, tethers and " +
             "fireworks land (outerRadius × (1 − depth)). Where notes overlap the deepest one wins — depths don't add. " +
             "In the carousel's selected glyph the notch shows only waveRestDepth of this between notes (negative = bulged outward). Baked when a " +
             "glyph is built. Subtle ≈ 0.2, pronounced ≈ 0.65.")]
    public float tugDepthFraction = 0.65f;

    [Range(0.02f, Mathf.PI)]
    [Tooltip("Angular half-width of each note's notch, in radians (0.8 ≈ 46°, ~92° total). Scaled 0.7×–1.3× per note " +
             "by its commit time (fast = narrower, slow = wider). Neighboring steps are only ~0.2–0.4 rad apart, so " +
             "values much above 0.3 make adjacent notches merge into one plateau. π makes every note's notch span " +
             "the whole ring. Baked when a glyph is built.")]
    public float tugHalfWidthRad = 0.8f;

    [Header("Remaining / Locked Placeholder Rings")]
    [Tooltip("Fill/contour color for gray placeholder rings representing motif progress not yet completed.")]
    public Color remainingRingColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Range(0f, 1f)]
    [Tooltip("Fill alpha for remaining-progress placeholder rings. These rings never draw a Contour " +
             "(see RecordRings.cs's ApplyLockedPreview / GameplayRings.cs's SetRemainingProgressRings — " +
             "a placeholder never has notes, so there's nothing for the Contour to trace, and skipping " +
             "it avoids a fragile LineRenderer closure entirely), so this Fill alpha is what the whole " +
             "ring's visibility depends on — keep it clearly visible, not just a faint wash.")]
    public float remainingRingAlpha = 0.4f;

    [Min(0f)]
    [Tooltip("Width of the remaining/locked placeholder rings. They are filled meshes with no Contour, so " +
             "the fill band is thinned to this width, centred on the ring's outer edge. 0 = use the full " +
             "ringThickness. Applies to gameplay remaining rings and carousel locked-preview rings; the " +
             "selected carousel glyph keeps this width whatever its ring count.")]
    public float remainingRingLineWidth = 0.012f;

    [Tooltip("Optional material for placeholder ring fills (e.g. RingLineEthereal.mat for the soft-edged " +
             "carousel look). Falls back to ringMeshMaterial when null.")]
    public Material remainingRingMaterial;

    [Header("Draw-In / Reveal Animation")]
    [Tooltip("Seconds for each ring to trace itself in — both the Fill mesh's triangle reveal and the " +
             "Contour's point-count reveal, in lockstep. Used everywhere a ring draws itself in: the " +
             "main record's rings, locked-preview placeholders, freshly-spawned gameplay bin rings, " +
             "and remaining-progress placeholders.")]
    public float ringDrawInDuration = 0.5f;

    [Tooltip("Seconds between the start of successive ring draw-ins.")]
    public float ringStaggerDelay = 0.08f;

    [Header("Rotation")]
    [Tooltip("Maximum rotation speed cap in degrees/sec (playback ring spin and the gameplay record's spin-off).")]
    public float rotSpeedMax = 300f;

    [Header("Background Discs")]
    [Tooltip("Color for the two solid backdrop discs behind the ring stack (alpha is set separately per disc).")]
    public Color backgroundDiscColor = Color.black;

    [Range(0f, 1f)]
    [Tooltip("Alpha for the inner backdrop disc, sized to rings already placed. More opaque than the full-record disc.")]
    public float placedBackgroundAlpha = 0.35f;

    [Range(0f, 1f)]
    [Tooltip("Alpha for the outer backdrop disc, sized to the entire record (placed + remaining). Fainter than the placed disc.")]
    public float fullBackgroundAlpha = 0.15f;
}
