using UnityEngine;

// Ring glyph look for playback of a finished/unfinished record outside gameplay: the PhaseLibrary
// carousel (selected + unselected slots), RingPreviewPlayer, the TrackFinished unfinished record
// and the album-art export. Read by MotifRingGlyphApplicator's RecordRings.cs / Wave.cs / Still.cs
// through PlayCfg. Shared layout/fill/contour fields live on RingGlyphConfig.
[CreateAssetMenu(fileName = "PlaybackRingGlyphConfig", menuName = "Astral Planes/Rings & Records/Playback Ring Glyph Config")]
public class PlaybackRingGlyphConfig : RingGlyphConfig
{
    static PlaybackRingGlyphConfig _defaults;
    /// <summary>Default-valued instance used when an applicator holds the wrong config type.</summary>
    public static PlaybackRingGlyphConfig Defaults
    {
        get
        {
            if (_defaults == null)
            {
                _defaults = CreateInstance<PlaybackRingGlyphConfig>();
                _defaults.hideFlags = HideFlags.HideAndDontSave;
            }
            return _defaults;
        }
    }

    [Header("Record Bands")]
    [Tooltip("Gap between one bin's ring band and the next (AnimateApply/ApplyVinyl), distinct from " +
             "ringSpacing's within-band meaning. Should be noticeably larger than ringSpacing, and tuned " +
             "large enough relative to tugDepthFraction that one band's note dips don't visually reach " +
             "into the next band. Locked-preview rings ignore this and use ringSpacing uniformly.")]
    public float interBinSpacing = 0.1f;

    [Tooltip("Contour width for record rings (AnimateApply/ApplyVinyl/ApplyStill) — wider than lineWidth so the " +
             "ethereal edge-softness gradient (RingLineEthereal.mat) is actually visible instead of collapsing " +
             "into a few pixels. Placeholder rings use remainingRingLineWidth.")]
    public float recordLineWidth = 0.012f;

    [Header("Playback Highlight (Fill + Contour)")]
    [Tooltip("Scale multiplier applied to a ring while its bin is the one currently playing in RingPreviewPlayer.")]
    public float highlightScaleMultiplier = 1.15f;

    [Range(0f, 1f)]
    [Tooltip("How far to lerp a highlighted ring's Fill/Contour color toward white. 0 = no brightening, 1 = fully white.")]
    public float highlightBrightness = 0.5f;

    [Tooltip("Selected glyph: the playing bin's rings slide to the outermost slots and the other bands " +
             "shift inward (same order), returning to the recorded order when playback stops.")]
    public bool playingBinToOuter = true;

    [Min(0f)]
    [Tooltip("Seconds for the bands to slide to their new slots when the playing bin changes.")]
    public float binSwapDuration = 0.5f;

    [Tooltip("Seconds to lerp a ring's scale and color in when its playing-bin highlight turns on.")]
    public float highlightPulseDuration = 0.15f;

    [Tooltip("Seconds to lerp a ring's scale and color back down when its playing-bin highlight turns " +
             "off. Kept separate from highlightPulseDuration so the outgoing ring can be made to clear " +
             "away faster than the incoming one brightens — set low (or 0 for an instant snap) if " +
             "overlapping fade windows are reading as a lingering 'other bin' ring during playback.")]
    public float nonHighlightedTransitionDuration = 0.15f;

    [Range(0f, 1f)]
    [Tooltip("How far to darken a NON-highlighted ring's Fill/Contour color toward black while another bin is playing. 0 = no darkening, 1 = fully black.")]
    public float nonHighlightedDarkenAmount = 0.6f;

    [Range(0f, 1f)]
    [Tooltip("Multiplier on a NON-highlighted ring's normal alpha (ringAlpha/contourAlpha) while another bin is playing — lower = more transparent.")]
    public float nonHighlightedAlphaMultiplier = 0.35f;

    [Header("Rotation")]
    [Tooltip("Rotation speed (deg/sec) at a 0 density+match-ratio score (see rotSpeedMax for the score-1 end).")]
    public float rotSpeedBase = 20f;

    [Range(0f, 1f)]
    [Tooltip("A ring's MatchRatio must meet this to spin in the default (positive) direction; below it, " +
             "the ring spins reversed. Distinguishes clean/matched bins from improvised/unmatched-heavy ones.")]
    public float directionMatchRatioThreshold = 0.5f;

    [Header("Note Pulse (sounding ring)")]
    [Range(-1f, 1f)]
    [Tooltip("Fraction of a note's full dip depth while the note isn't sounding. 0 = dips flatten between " +
             "notes, 1 = no pulse, negative = the note rests as an outward bump of that fraction of the dip " +
             "depth and each hit swings it through to full depth.")]
    public float waveRestDepth = -0.4f;

    [Min(0.001f)]
    [Tooltip("Seconds for a dip to swell from rest to full depth when its note starts.")]
    public float notePulseAttackSec = 0.03f;

    [Min(0f)]
    [Tooltip("Shortest time a pulse takes to relax back to rest, so very short notes still read.")]
    public float notePulseMinSec = 0.12f;

    [Tooltip("Seconds to delay the pulse to line up with the synth's audible output latency. " +
             "Raise it if the line moves before you hear the note.")]
    public float notePulseLatencySec = 0f;

    [Tooltip("When a note fires, turn its ring so that note's dip sits at the top. The ring turns " +
             "clockwise continuously, so each note is at 12 as it pulses and the ring keeps moving toward the next.")]
    public bool notePulseRotateToTop = true;

    [Range(0f, 360f)]
    [Tooltip("Where on the glyph the sounding note sits as it pulses, in degrees counter-clockwise from " +
             "3 o'clock: 90 = 12 o'clock, 180 = 9, 270 = 6 o'clock. The ring still turns clockwise.")]
    public float notePulseCueDeg = 180f;
}
