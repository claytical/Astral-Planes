using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The motif-entry half of a path-choice transition: stages each vehicle off-screen on the
/// mirrored edge, opens the entry road, and drives the vehicles in along it once the new maze is
/// ready. The exit half lives in PathChoiceCoordinator. Moved out of SceneFlowCoordinator
/// (docs/audits/COMPLEXITY_AUDIT.md T2-7); SceneFlowCoordinator.StartChosenMotifOrPhase sequences it.
/// </summary>
public sealed class PathEntrySequence
{
    private readonly GameFlowManager _gameFlow;
    private readonly SessionStateCoordinator _session;

    public PathEntrySequence(GameFlowManager gameFlow, SessionStateCoordinator session)
    {
        _gameFlow = gameFlow;
        _session = session;
    }

    // Generalizes the bottom-row-only spawn placement LocalPlayer.SelectionLaunch.cs uses at
    // initial launch to an arbitrary edge, so a vehicle can enter a new maze from wherever the
    // mirrored exit of the interstitial it just left puts it. Rather than teleporting straight to
    // that entry cell, stages each vehicle off-screen along the same row/column and locks its
    // input; StartChosenMotifOrPhase drives it in from there once the maze — generated against
    // these same returned cells, not live position — is ready, so entry reads as a slide-in
    // instead of an instant pop. Deliberately does NOT carve a keep-clear pocket here:
    // StartNextPhaseMazeAndStar's own ClearMaze()+GenerateMazeForPhaseWithPaths call carves each
    // vehicle's landing disk itself (CarvePermanentDisk) using the cells returned here, and
    // Vehicle's own per-frame RefreshVehicleKeepClearIfNeeded() is intentionally a no-op for the
    // whole bridge sequence (gfm.BridgePending), so there's no window where dust could bury one.
    public Dictionary<Vehicle, Vector2Int> StageVehiclesOffscreenAtEdge(
        BoundaryWrap.BoundarySide edge, Vector2Int exitAnchorCell, List<LocalPlayer> lockedOwners)
    {
        var entryCells = new Dictionary<Vehicle, Vector2Int>();

        var drums = _gameFlow.activeDrumTrack;
        if (drums == null) return entryCells;

        int w = drums.GetSpawnGridWidth();
        int h = drums.GetSpawnGridHeight();
        if (w <= 0 || h <= 0) return entryCells;

        // Carry the exit's along-edge position over to the entry point instead of picking a
        // random spot on the mirrored edge: exiting bottom-right should land bottom-left, not
        // wherever chance puts it on the left edge.
        int row = Mathf.Clamp(exitAnchorCell.y, 1, Mathf.Max(1, h - 2));
        int col = Mathf.Clamp(exitAnchorCell.x, 0, Mathf.Max(0, w - 1));
        float margin = _gameFlow.PathExitConfig.offscreenMargin;

        foreach (var v in _gameFlow.GetVehicles())
        {
            if (v == null) continue;

            var cell = edge switch
            {
                BoundaryWrap.BoundarySide.Left  => new Vector2Int(0, row),
                BoundaryWrap.BoundarySide.Right => new Vector2Int(w - 1, row),
                BoundaryWrap.BoundarySide.Top   => new Vector2Int(col, h - 1),
                _ /* Bottom */                  => new Vector2Int(col, 1),
            };
            entryCells[v] = cell;

            // Already false from PathChoiceCoordinator's exit-carry, but stay defensive here
            // too — this is the method actually responsible for a vehicle sitting off-screen,
            // and it must not collide with the boundary wall while staged there.
            BoundaryEdge.SetVehicleSolid(v, false);

            Vector2 stagingPos = BoundaryEdge.OffscreenPointAlong(drums.GridToWorldPosition(cell), edge, margin);
            if (v.rb != null)
            {
                v.rb.position = stagingPos;
                v.rb.linearVelocity = Vector2.zero;
            }
            else
            {
                v.transform.position = stagingPos;
            }

            // Teleporting would otherwise draw a trail line across the screen, and the vehicle
            // stays shrunk (from being swallowed) until it emerges from the entry hole.
            v.ClearTrailForWrap();
            VehicleSwallowScale.Apply(v, VehicleSwallowScale.Swallowed);

            foreach (var lp in _session.Players)
            {
                if (lp != null && lp.plane == v)
                {
                    lp.SetInputLocked(InputLockOwner.PathFlow, true);
                    lockedOwners.Add(lp);
                    break;
                }
            }
        }

        return entryCells;
    }

    // Drives each staged vehicle from its off-screen point (set by StageVehiclesOffscreenAtEdge)
    // in along the entry road — the mirror of PathChoiceCoordinator's exit-carry: locked onto the
    // road's centre line, growing back to full size by the maze wall, and then spat out of the
    // road's inner end into the new maze with a burst of speed (it's solid again from there).
    public IEnumerator DriveVehiclesInFromOffscreen(
        Dictionary<Vehicle, Vector2Int> entryCells, PathExitPortal road, PathExitGeometry geo)
    {
        var drums = _gameFlow.activeDrumTrack;
        if (drums == null || entryCells.Count == 0) yield break;

        var cfg = _gameFlow.PathExitConfig;
        bool haveRoad = geo.OpeningWidth > 0f;
        Vector2 inward = haveRoad ? geo.Inward : -BoundaryEdge.OutwardDirection(geo.Side);
        // Where the road ends inside the maze (screen-edge anchor + its inner length): the spit point.
        float roadInnerDist = road != null ? road.InnerDistance : (haveRoad ? geo.ScreenEdgeDistance + geo.CaptureDepth * cfg.roadInnerLength : 0f);
        float wallDist = haveRoad ? geo.ScreenEdgeDistance : 0f;
        float margin = _gameFlow.PathExitConfig.offscreenMargin;

        float timeout = _gameFlow.PathExitConfig.travelTimeoutSeconds;
        var pending = new List<Vehicle>(entryCells.Keys);
        float elapsed = 0f;

        while (elapsed < timeout && pending.Count > 0)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var v = pending[i];
                if (v == null) { pending.RemoveAt(i); continue; }

                if (!haveRoad)
                {
                    // No road geometry: just drive to the entry cell.
                    Vector2 target = drums.GridToWorldPosition(entryCells[v]);
                    Vector2 to = target - (Vector2)v.transform.position;
                    if (to.sqrMagnitude <= 0.75f * 0.75f) { SpitOut(v, Vector2.zero, 0f); pending.RemoveAt(i); continue; }
                    v.Move(to.normalized);
                    continue;
                }

                // Distance travelled in from the screen edge along the road.
                float along = Vector2.Dot((Vector2)v.transform.position - geo.VisualCenter, inward);
                if (along >= roadInnerDist)
                {
                    SpitOut(v, inward, cfg.spitSpeed);
                    pending.RemoveAt(i);
                    continue;
                }

                // Emerge: grow from swallowed (off-screen) to full size by the maze wall.
                float grow = Mathf.InverseLerp(-margin, Mathf.Max(wallDist, 0.01f), along);
                VehicleSwallowScale.Apply(v, Mathf.Lerp(VehicleSwallowScale.Swallowed, 1f, Mathf.SmoothStep(0f, 1f, grow)));

                BoundaryEdge.PullOntoRoadCenter(v, geo.Center, geo.Tangent, cfg.centerPull);
                v.Move(inward);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Timeout safety net: don't leave anyone stranded on the road or outside the maze.
        foreach (var v in pending)
        {
            if (v == null) continue;
            Vector2 landing = haveRoad
                ? geo.VisualCenter + inward * roadInnerDist
                : drums.GridToWorldPosition(entryCells[v]);
            BoundaryEdge.SnapVehicleTo(v, landing);
            SpitOut(v, inward, haveRoad ? cfg.spitSpeed : 0f);
        }
    }

    // Off the end of the entry road: full size, solid again, flung into the maze.
    private static void SpitOut(Vehicle v, Vector2 direction, float speed)
    {
        VehicleSwallowScale.Restore(v);
        BoundaryEdge.SetVehicleSolid(v, true);
        if (v.rb != null && speed > 0f)
            v.rb.linearVelocity = direction * speed;
    }

    // Opens the entry rainbow road on the mirrored edge, at the along-edge position the vehicles
    // will enter from. Colors come from the motif being entered; the look matches the kind of
    // road the vehicles left through (colour vs. B&W, motif vs. phase).
    public PathExitPortal SpawnEntryPortal(
        BoundaryWrap.BoundarySide edge, Dictionary<Vehicle, Vector2Int> entryCells,
        int phaseIndex, int motifIndex, PathExitKind kind, out PathExitGeometry geo)
    {
        geo = default;
        var drums = _gameFlow.activeDrumTrack;
        if (drums == null || entryCells.Count == 0) return null;

        Vector2Int cell = default;
        foreach (var kv in entryCells) { cell = kv.Value; break; }

        float cellSize = Mathf.Max(0.01f, drums.GetCellWorldSize());
        float opening = 4f * cellSize;   // gap span + carve radius, same as an exit's passable opening
        float depth = Mathf.Max(cellSize, _gameFlow.PathExitConfig.captureDepthCells * cellSize);
        geo = PathExitGeometryFactory.Create(edge, drums.GridToWorldPosition(cell), opening, depth,
            _gameFlow.PathExitConfig.leftRightExitInset);

        var motif = _gameFlow.phaseTransitionManager != null
            ? _gameFlow.phaseTransitionManager.PeekMotif(phaseIndex, motifIndex)
            : null;
        var root = PathExitParticleBuilder.Build(
            geo, kind, motif?.GetActiveRoleColors(), _gameFlow.PathExitConfig, null, entry: true);
        root.name = "PathEntryVisual";
        return root.GetComponent<PathExitPortal>();
    }
}
