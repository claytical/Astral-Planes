using UnityEngine;

// The star's "personality" for a motif (MotifProfile.starBehavior). HOW it moves through the
// current maze — nav mode (Direct / CorridorFollow / LaneGlide / RingOrbit / Burrow) plus
// multipliers on the speed/jitter/orbit/replan/keep-clear values below — comes from the motif's
// MazePatternConfig.starNavigation (StarNavigationParams) and stacks on top of this profile.
[CreateAssetMenu(menuName = "Astral Planes/Phase & Star/PhaseStar Behavior Profile", fileName = "PhaseStarBehaviorProfile")]
public class PhaseStarBehaviorProfile : ScriptableObject
{
    [Header("Personality")]
    [Tooltip("How this Star behaves before capture, both while charging (ghost swim) and once ready to poke. " +
             "Wanderer = the original swim and drift. See docs/audits/STAR_GAMEPLAY_AUDIT.md §4.")]
    public StarPersonality personality = StarPersonality.Wanderer;

    [Header("Only for Curious")]
    public CuriousParams curious = new();
    [Header("Only for Teaser")]
    public TeaserParams teaser = new();
    [Header("Only for Skittish")]
    public SkittishParams skittish = new();
    [Header("Only for Beat Dancer")]
    public BeatDancerParams beatDancer = new();
    [Header("Only for Nester")]
    public NesterParams nester = new();
    [Header("Only for Patroller")]
    public PatrollerParams patroller = new();
    [Header("Only for Burrower")]
    public BurrowerParams burrower = new();

    // =====================================================================
    // Core star gameplay levers (PhaseStar.cs)
    // =====================================================================

    [Tooltip("If enabled, the PhaseStar requests a keep-clear pocket in the dust so players always have maneuvering space near it.")]
    public bool starKeepsDustClear = true;

    [Min(0)]
    [Tooltip("Radius in grid cells for the keep-clear pocket when the star is idle/armed. Each maze adds MazePatternConfig.starNavigation.keepClearRadiusOffset on top. (The ship's own pocket is ShipMusicalProfile.vehicleKeepClearRadiusCells.)")]
    public int starKeepClearRadiusCells = 2;


    // =====================================================================
    // Star body motion (PhaseStarMotion2D)
    // =====================================================================
    [Header("Star Motion (PhaseStarMotion2D)")]
    [Tooltip("Base drift speed of the PhaseStar body (not the nodes).")]
    public float starDriftSpeed = 0.6f;

    [Tooltip("Speed when the star is hungry (no role at threshold). Blends down to starDriftSpeed when satiated.")]
    public float starHungrySpeed = 2.5f;

    [Tooltip("Random steering jitter; higher feels erratic/trickster.")]
    public float starDriftJitter = 0.15f;

    [Range(0f, 1f)]
    [Tooltip("Tendency to arc around avoidance vectors (0 = straight avoidance, 1 = strong tangential orbit).")]
    public float orbitBias = 0f;


    [Tooltip("Optional prefab used for ejection VFX/markers.")]
    public GameObject ejectionPrefab;

    [Header("Charge Readiness (PhaseStar)")]
    [Tooltip("Accumulator rotation speed multiplier when charge is ready.")]
    [Min(1f)] public float readyRotSpeedMul = 2.5f;

    [Header("Spawn Reachability Bias (StarSpawnReachabilityWeighter)")]
    [Tooltip("How strongly spawn selection favors dust-free cells reachable through the player's already-carved corridors, by hop distance from the nearest vehicle. Higher = stronger bias toward nearby/connected cells; 0 = no bias (uniform random).")]
    [Min(0f)] public float spawnReachabilityFalloff = 0.35f;

    [Range(0f, 1f)]
    [Tooltip("Flat fallback weight given to candidate cells that aren't reachable through any carved path from a vehicle (walled off by solid dust). Never 0 — keeps rare 'lucky' spawns in disconnected pockets possible.")]
    public float spawnUnreachableFloorWeight01 = 0.05f;

    [Header("Advanced (plumbing)")]
    [Min(0)]
    [Tooltip("If waiting for collectables to clear but nothing is in flight, re-arm/advance after this many loop boundaries. 0 disables.")]
    public int collectableClearTimeoutLoops = 2;
    [Tooltip("Seconds between hunt-target replans (a BFS path replan in CorridorFollow/RingOrbit mazes, " +
             "a straight-line nearest-cell pick otherwise). Lower = more responsive; higher = cheaper. " +
             "Scaled per maze by MazePatternConfig.starNavigation.replanIntervalMultiplier. Typical range: 0.3–1.0s.")]
    [Min(0.1f)]
    public float mazeNavReplanInterval = 0.5f;
}

// ── Personality parameters (STAR_GAMEPLAY_AUDIT §4). Only the block matching the profile's
// personality is read. Distances are in grid cells, speeds in world units/s. ──

[System.Serializable]
public class CuriousParams
{
    [Tooltip("A ship within this many cells draws the Star toward it (both phases).")]
    [Min(1f)] public float noticeRadiusCells = 9f;
    [Tooltip("Ready: the Star hovers this far from the ship it follows.")]
    [Min(0f)] public float standoffCells = 1.25f;
    [Tooltip("Ready: approach speed (world u/s).")]
    [Min(0f)] public float approachSpeed = 1.6f;
    [Tooltip("Charging: stroke strength while swimming toward a ship (× the role's stroke).")]
    [Min(0f)] public float strokeMul = 1.2f;
}

[System.Serializable]
public class TeaserParams
{
    [Tooltip("Keeps the nearest ship between these distances (cells): closes in when farther, backs off when nearer.")]
    public Vector2 bandCells = new Vector2(3f, 6f);
    [Tooltip("Ready: each retreat shrinks the band by this many cells, so the Star lets a persistent ship get closer.")]
    [Min(0f)] public float shrinkPerRetreatCells = 0.75f;
    [Tooltip("Ready: once the band's near edge drops below this, the Star stops retreating and can be caught.")]
    [Min(0f)] public float giveUpBelowCells = 1f;
    [Tooltip("Ready: retreat speed along the corridor (world u/s).")]
    [Min(0f)] public float retreatSpeed = 2.4f;
    [Tooltip("Ready: approach speed when the ship is beyond the band (world u/s).")]
    [Min(0f)] public float approachSpeed = 1.4f;
    [Tooltip("Ready: how far (path cells) one retreat may run.")]
    [Min(2)] public int retreatHops = 6;
}

[System.Serializable]
public class SkittishParams
{
    [Tooltip("A ship within this many cells startles the Star (both phases).")]
    [Min(1f)] public float alertRadiusCells = 4.5f;
    [Tooltip("Charging: shyness strength (× the swim's repel).")]
    [Min(0f)] public float repelMul = 2.5f;
    [Tooltip("Charging: stroke strength while a ship is within the alert radius.")]
    [Min(0f)] public float alertStrokeMul = 1.6f;
    [Tooltip("Ready: dash speed (world u/s). Keep well under ship cruise speed (8–20).")]
    [Min(0f)] public float dashSpeed = 4f;
    [Tooltip("Ready: how far (path cells) one dash may run, to the reachable cell farthest from the ship.")]
    [Min(2)] public int dashHops = 8;
    [Tooltip("Ready: seconds one dash may last.")]
    [Min(0.2f)] public float dashMaxSeconds = 2f;
    [Tooltip("Ready: dashes before the Star is tired.")]
    [Min(1)] public int stamina = 3;
    [Tooltip("Ready: seconds a tired Star rests in place before it can dash again.")]
    [Min(0f)] public float restSeconds = 3.5f;
    [Tooltip("Ready: seconds without being startled to regain one dash.")]
    [Min(0.1f)] public float staminaRegenSeconds = 5f;
}

[System.Serializable]
public class BeatDancerParams
{
    [Tooltip("Charging: stroke every N drum steps (4 = every beat), replacing the role's rhythm.")]
    [Min(1)] public int chargingStepsPerStroke = 4;
    [Tooltip("Charging: stroke strength (× the role's stroke).")]
    [Min(0f)] public float chargingStrokeMul = 0.8f;
    [Tooltip("Charging: glide drag (× the role's). High = stops dead between beats.")]
    [Min(0.1f)] public float chargingDragMul = 3.5f;
    [Tooltip("Ready: hop every N drum steps (4 = every beat).")]
    [Min(1)] public int hopEverySteps = 4;
    [Tooltip("Ready: hop length in cells.")]
    [Min(0.25f)] public float hopCells = 1f;
    [Tooltip("Ready: seconds a hop takes. The rest of the beat it stands still: the catch window.")]
    [Min(0.05f)] public float hopSeconds = 0.16f;
    [Tooltip("Ready: how much hops lean away from a ship within 3 cells (0 = ignores ships).")]
    [Range(0f, 1f)] public float awayFromShipBias = 0.3f;
}

[System.Serializable]
public class NesterParams
{
    [Tooltip("How far (path cells) the Star looks for a nest.")]
    [Min(2)] public int searchHops = 14;
    [Tooltip("A nest needs at least this many dust cells among its 8 neighbours (a pocket or dead end).")]
    [Range(0, 8)] public int minEnclosure = 4;
    [Tooltip("Score bonus for a nest touching dust of the Star's own role.")]
    [Min(0f)] public float ownRoleBonus = 1.5f;
    [Tooltip("Seconds between nest re-checks (re-picks if the nest is sealed or no ship can reach it).")]
    [Min(0.5f)] public float recheckSeconds = 5f;
    [Tooltip("Ready: speed back to the nest (world u/s).")]
    [Min(0f)] public float nestSpeed = 1.2f;
    [Tooltip("Within this many cells of the nest the Star settles.")]
    [Min(0.1f)] public float arriveCells = 0.5f;
}

[System.Serializable]
public class PatrollerParams
{
    [Tooltip("Corners of the patrol loop (outside Rings mazes).")]
    [Range(2, 6)] public int corners = 4;
    [Tooltip("Corners at least this many cells apart.")]
    [Min(1f)] public float minCornerSpacingCells = 6f;
    [Tooltip("Ready: patrol speed (world u/s). Steady, so a ship can read the route and intercept.")]
    [Min(0f)] public float patrolSpeed = 1.6f;
    [Tooltip("In a Rings maze, circle the ring centre instead of corner-to-corner.")]
    public bool orbitRings = true;
    [Tooltip("Seconds between loop rebuilds (carving changes the open space).")]
    [Min(2f)] public float rebuildSeconds = 15f;
}

[System.Serializable]
public class BurrowerParams
{
    [Tooltip("Cells carved ahead of the Star (radius). Never carves its own role's dust, the vault or Cosmic Blocks; tunnels regrow (StarBurrow).")]
    [Range(0, 2)] public int carveRadiusCells = 1;
    [Tooltip("Seconds between carves.")]
    [Min(0.02f)] public float carveIntervalSeconds = 0.12f;
    [Tooltip("Charging: stroke strength (× the role's stroke).")]
    [Min(0f)] public float chargingStrokeMul = 1f;
    [Tooltip("Ready: wander speed through dust (world u/s).")]
    [Min(0f)] public float readySpeed = 1.1f;
    [Tooltip("Seconds between heading changes (min, max).")]
    public Vector2 headingSeconds = new Vector2(2f, 4f);
}

