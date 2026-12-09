using UnityEngine;

// Read-outs and steering helpers for Star personalities (Phase/Star/Personalities). They reuse
// the swim's wall-aware probes and the ready drift's maze shaping, so a personality never
// re-implements collision or containment.
public sealed partial class PhaseStarMotion2D
{
    internal Vector2 PersonaPos => _rb ? _rb.position : (Vector2)transform.position;
    internal Vector2 PersonaVel => _rb ? _rb.linearVelocity : Vector2.zero;
    internal float PersonaCell => SwimCellWorld();
    internal PhaseStar PersonaStar => _star;
    internal MazeNavGeometry PersonaGeom => _geom;
    internal PhaseStarNavMode PersonaNavMode => _navMode;
    internal float PersonaMaxSwimSpeed => swim.maxSwimSpeed;
    internal float PersonaMaxAccel => steering.maxAccel;

    private int _drumStepSerial;
    private int _lastDrumStep;
    /// <summary>Increments on every drum step (16th); with <see cref="PersonaLastDrumStep"/>, lets a personality act on beats.</summary>
    internal int PersonaDrumStepSerial => _drumStepSerial;
    internal int PersonaLastDrumStep => _lastDrumStep;

    /// <summary>Nearest ship's position and distance (world). False when there are no ships.</summary>
    internal bool TryNearestShip(out Vector2 shipPos, out float dist)
    {
        shipPos = default;
        dist = float.MaxValue;
        var provider = VehiclePositionsProvider;
        var ships = provider != null ? provider() : null;
        if (ships == null || ships.Count == 0) return false;
        Vector2 pos = PersonaPos;
        for (int i = 0; i < ships.Count; i++)
        {
            float d = (ships[i] - pos).sqrMagnitude;
            if (d < dist) { dist = d; shipPos = ships[i]; }
        }
        dist = Mathf.Sqrt(dist);
        return true;
    }

    /// <summary>Wall-aware version of <paramref name="desired"/> (the swim's 16-ray probe); never reverses.</summary>
    internal Vector2 PersonaOpenHeading(Vector2 desired, out float room)
        => ChooseOpenHeading(PersonaPos, desired, PersonaCell, out room);

    /// <summary>Open distance (world) ahead along <paramref name="dir"/>, body width included.</summary>
    internal float PersonaRoomAhead(Vector2 dir) => OpenRoomAhead(PersonaPos, dir, PersonaCell);

    /// <summary>Push back from the play-area edges (same as the shared drift).</summary>
    internal Vector2 PersonaEdgeRepulsion() => ComputeEdgeRepulsion(PersonaPos);

    /// <summary>Lane / ring shaping for the current maze (same as the shared drift).</summary>
    internal Vector2 PersonaShapeForMaze(Vector2 dir) => ShapeForMaze(dir, PersonaPos);

    /// <summary>
    /// Direction along a BFS path: toward the waypoint <paramref name="lookahead"/> cells ahead,
    /// dropping waypoints already reached. Zero when the path is used up.
    /// </summary>
    internal Vector2 PersonaFollowPath(PhaseStarGridPathfinder path, int lookahead = 2)
    {
        var drum = GameRefs.Drums;
        if (path == null || !path.HasPath || drum == null) return Vector2.zero;
        path.AdvancePast(drum.WorldToGridPosition(PersonaPos));
        var wps = path.Waypoints;
        if (wps.Count == 0) return Vector2.zero;
        int idx = Mathf.Clamp(lookahead - 1, 0, wps.Count - 1);
        Vector2 to = drum.GridToWorldPosition(wps[idx]) - PersonaPos;
        return to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.zero;
    }
}
