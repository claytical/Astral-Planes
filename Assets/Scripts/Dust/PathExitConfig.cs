using UnityEngine;

/// <summary>
/// What a path-choice exit leads to. Two axes, each read at a glance from the road:
/// scope (a motif in the current phase vs. a different phase) and explored (colour = new,
/// black-and-white = already played).
/// </summary>
public enum PathExitKind
{
    NewMotif,      // same-phase motif with no recorded ring yet
    VisitedMotif,  // same-phase motif already played
    NewPhase,      // a phase none of whose motifs has been played
    VisitedPhase   // a phase already visited (e.g. the previous phase)
}

/// <summary>
/// Gameplay side of path-choice exits: where they're placed, trigger size, the forces on captured
/// and entering vehicles, and the transition waits. How the roads look lives on PathExitLookConfig.
/// Consumed by PathChoiceCoordinator / PathEntrySequence / SceneFlowCoordinator /
/// PathExitParticleBuilder via GameFlowManager.PathExitConfig. Every field has a working default,
/// so an empty asset (or none at all) plays fine.
/// </summary>
[CreateAssetMenu(menuName = "Astral Planes/Path Exit/Path Exit Config", fileName = "PathExitConfig")]
public class PathExitConfig : ScriptableObject
{
    // ── 1. Placement ──────────────────────────────────────────────────────────

    [Header("1. Placement")]
    [Tooltip("Top/Bottom exits stay within this centred fraction of the grid width (0.333 = middle third). Left/Right exits are unaffected.")]
    [Range(0.1f, 1f)] public float topBottomExitCenterBand = 1f / 3f;
    [Tooltip("Left/Right exits only: world units the whole exit (trigger, road mouth, carry-out line) is moved in from the side wall along x so it sits on-screen. The road still runs out to the true screen edge. (Also drives the look.)")]
    [Min(0f)] public float leftRightExitInset = 3.4f;
    [Tooltip("How many cells deep (inward from the wall) an exit's lane reaches — sets the road run-up and carry-out progress. The capture collider is sized separately (triggerDepthCells / triggerWidthFraction).")]
    [Min(1)] public int captureDepthCells = 4;
    [Tooltip("How many cells deep (inward from the wall face) the exit's capture collider reaches. Smaller = a ship has to actually enter the mouth to be captured.")]
    [Range(0.5f, 4f)] public float triggerDepthCells = 1.5f;
    [Tooltip("Capture collider width as a fraction of the carved opening width (centred on the road). Smaller = easier to slip past an exit without being captured.")]
    [Range(0.2f, 1f)] public float triggerWidthFraction = 0.6f;
    [Tooltip("A ship within this many cells of an exit's mouth counts as approaching it (cues the tutorial's portal line; no effect on capture).")]
    [Min(1f)] public float approachDistanceCells = 6f;
    [Tooltip("How far the road reaches into the maze before the wall, as a fraction of the trigger depth. It fades from transparent there to fully opaque at the wall. Also sets where an entering vehicle is spat out. (Also drives the look.)")]
    [Range(0.05f, 2f)] public float roadInnerLength = 0.25f;

    // Road looks, texture, vibration, capture FX and road open/swallow timing moved to
    // PathExitLookConfig (SO_GAMEPLAY_PRESENTATION_AUDIT). What stays here changes play: placement,
    // trigger size, pull/spit forces, and the waits that gate the transition.

    // ── 5. Capture ────────────────────────────────────────────────────────────

    [Header("5. Capture (a vehicle enters the trigger)")]
    [Tooltip("Outward acceleration (world units/s²) pulling captured vehicles down the road.")]
    [Min(0f)] public float pullAcceleration = 18f;
    [Tooltip("How hard vehicles on a road are snapped onto its centre line (per second; higher = locks on faster). Applies when sucked in and when riding the entry road in the next motif.")]
    [Min(0f)] public float centerPull = 10f;

    // ── 6. Entry (next motif) ─────────────────────────────────────────────────

    [Header("6. Entry (riding the road into the next motif)")]
    [Tooltip("Speed (world units/s) vehicles are flung into the maze as they come off the end of the entry road.")]
    [Min(0f)] public float spitSpeed = 9f;

    // ── 7. Timing ─────────────────────────────────────────────────────────────

    [Header("7. Timing")]
    [Tooltip("Seconds a losing road takes to narrow away once sealed. The transition waits for it. (Also drives the look.)")]
    [Min(0f)] public float sealFadeSeconds = 0.35f;
    [Tooltip("Seconds the chosen road takes to close after the vehicles are gone. The transition waits for it. (Also drives the look.)")]
    [Min(0f)] public float closeSeconds = 0.6f;
    [Tooltip("Seconds the old interstitial maze takes to dissolve (runs alongside the road closing). The transition waits for it. (Also drives the look.)")]
    [Min(0f)] public float dissolveSeconds = 0.5f;
    [Tooltip("Held beat after the vehicles vanish, before the road closes.")]
    [Min(0f)] public float postSwallowBeatSeconds = 0.2f;
    [Tooltip("World units past the screen edge a vehicle must clear to count as off-screen (exit carry-out and next-maze entry staging).")]
    [Min(0f)] public float offscreenMargin = 2f;
    [Tooltip("Max seconds to drive vehicles out through an exit (or in at the next maze) before snapping them.")]
    [Min(0f)] public float travelTimeoutSeconds = 3f;
    [Tooltip("Seconds to wait after the vehicle phase-in FX before spawning the next PhaseStar — a moment to orient before the star walks in.")]
    [Min(0f)] public float vehiclePhaseInDelaySeconds = 1.2f;
    [Tooltip("Fallback bridge (motif snapshot) hold length in seconds, used only when the loop length can't be read from the track controller.")]
    [Min(0f)] public float motifBridgeHoldSeconds = 2f;
}
