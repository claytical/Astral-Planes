using UnityEngine;

/// <summary>
/// Screen-edge geometry and vehicle helpers shared by the path-choice exit and the motif entry:
/// mirroring a boundary side, "off-screen" points and thresholds, pulling a vehicle onto a road's
/// centre line, and making a vehicle pass through walls. Moved out of SceneFlowCoordinator
/// (docs/audits/COMPLEXITY_AUDIT.md T2-7).
/// </summary>
public static class BoundaryEdge
{
    // Mirror of the boundary side a vehicle exited from: right<->left, top<->bottom.
    public static BoundaryWrap.BoundarySide MirrorSide(BoundaryWrap.BoundarySide side) => side switch
    {
        BoundaryWrap.BoundarySide.Left  => BoundaryWrap.BoundarySide.Right,
        BoundaryWrap.BoundarySide.Right => BoundaryWrap.BoundarySide.Left,
        BoundaryWrap.BoundarySide.Top   => BoundaryWrap.BoundarySide.Bottom,
        _                                => BoundaryWrap.BoundarySide.Top,
    };

    // Disables/enables a vehicle's own collider so it can be pulled straight through a solid
    // boundary wall during the scripted exit/entry transition. Move()-driven physics otherwise
    // collides with the wall like any other obstacle and bounces the vehicle back onto the
    // screen instead of carrying it through — this is what actually lets the "grab and pull
    // off-screen" / "sucked into the new maze" motion cross the boundary at all.
    public static void SetVehicleSolid(Vehicle v, bool solid)
    {
        if (v == null) return;
        var col = v.GetComponent<Collider2D>();
        if (col != null) col.enabled = solid;
    }

    /// <summary>
    /// Snaps a vehicle toward a road's centre line (the line through <paramref name="linePoint"/>
    /// along the road, i.e. perpendicular to <paramref name="tangent"/>): its sideways offset and
    /// sideways velocity both decay at <paramref name="strength"/> per second, so it locks onto
    /// the middle of the road without fighting its motion along it. Used both while being sucked
    /// out of the interstitial and while riding the entry road into the next motif.
    /// </summary>
    public static void PullOntoRoadCenter(Vehicle v, Vector2 linePoint, Vector2 tangent, float strength)
    {
        if (v == null || strength <= 0f) return;
        float k = 1f - Mathf.Exp(-strength * Time.deltaTime);
        Vector2 pos = v.transform.position;
        float offset = Vector2.Dot(linePoint - pos, tangent);
        Vector2 shift = tangent * (offset * k);
        if (v.rb != null)
        {
            v.rb.position += shift;
            float lateralVel = Vector2.Dot(v.rb.linearVelocity, tangent);
            v.rb.linearVelocity -= tangent * (lateralVel * k);
        }
        else
        {
            v.transform.position = pos + shift;
        }
    }

    // World-space direction pointing away from the maze through `side` — the negation of
    // PathExitGeometry.Inward vector, shared here so
    // exit-carry and entry-staging agree on which way is "out."
    public static Vector2 OutwardDirection(BoundaryWrap.BoundarySide side) => side switch
    {
        BoundaryWrap.BoundarySide.Left  => Vector2.left,
        BoundaryWrap.BoundarySide.Right => Vector2.right,
        BoundaryWrap.BoundarySide.Top   => Vector2.up,
        _ /* Bottom */                   => Vector2.down,
    };

    // The true screen-edge coordinate on the boundary-normal axis for `side`. Left/Right pull
    // from the real wall collider bounds (Boundaries.cs derives those straight from
    // orthographicSize*aspect with no UI adjustment, so they already equal the true edge);
    // Top/Bottom pull from the camera's orthographic size instead, since those walls are
    // deliberately pulled in below/above the UI bars (see PathChoiceCoordinator.
    // SnapToPhysicalBoundary). Null if no camera/Boundaries instance exists yet.
    private static float? TrueEdgeCoordinate(BoundaryWrap.BoundarySide side)
    {
        var cam = Camera.main;
        var boundaries = Boundaries.Instance;
        switch (side)
        {
            case BoundaryWrap.BoundarySide.Left:
                if (boundaries != null && boundaries.leftBoundary != null) return boundaries.leftBoundary.bounds.max.x;
                return cam != null ? GameplayFrame.Center.x - GameplayFrame.HalfWidth : (float?)null;
            case BoundaryWrap.BoundarySide.Right:
                if (boundaries != null && boundaries.rightBoundary != null) return boundaries.rightBoundary.bounds.min.x;
                return cam != null ? GameplayFrame.Center.x + GameplayFrame.HalfWidth : (float?)null;
            case BoundaryWrap.BoundarySide.Top:
                return cam != null ? GameplayFrame.Center.y + GameplayFrame.HalfHeight : (float?)null;
            default: // Bottom
                return cam != null ? GameplayFrame.Center.y - GameplayFrame.HalfHeight : (float?)null;
        }
    }

    // Pushes `worldPos` past `side`'s true edge by `margin` along the boundary-normal axis,
    // keeping the along-edge coordinate unchanged — the off-screen staging point for an entry,
    // and (by construction) exactly the threshold IsPastOffscreenThreshold checks against for
    // an exit, so both stages agree on what "off-screen" means.
    public static Vector2 OffscreenPointAlong(Vector2 worldPos, BoundaryWrap.BoundarySide side, float margin)
    {
        float? edge = TrueEdgeCoordinate(side);
        // Fail toward "definitely off-screen," never toward the caller's original (on-screen)
        // position — silently returning worldPos unchanged here would stage/carry a vehicle at
        // its visible target instead of hiding it, the exact "reappeared where I shouldn't have"
        // symptom this method exists to prevent.
        if (edge == null) return FallbackOffscreenPoint(worldPos, side, margin);

        float signedMargin = (side == BoundaryWrap.BoundarySide.Left || side == BoundaryWrap.BoundarySide.Bottom) ? -margin : margin;
        if (side == BoundaryWrap.BoundarySide.Left || side == BoundaryWrap.BoundarySide.Right)
            worldPos.x = edge.Value + signedMargin;
        else
            worldPos.y = edge.Value + signedMargin;
        return worldPos;
    }

    // Used only when TrueEdgeCoordinate can't determine the real screen edge (no Camera.main /
    // no Boundaries.Instance yet) — pushes far enough in the outward direction to guarantee
    // "off screen" for any reasonable camera setup, rather than silently handing back the
    // caller's original (on-screen) position.
    private static Vector2 FallbackOffscreenPoint(Vector2 worldPos, BoundaryWrap.BoundarySide side, float margin)
    {
        const float safeFallbackDistance = 100f;
        return worldPos + OutwardDirection(side) * Mathf.Max(margin, safeFallbackDistance);
    }

    // True once `worldPos` has cleared `side`'s true edge by at least `margin`.
    public static bool IsPastOffscreenThreshold(Vector2 worldPos, BoundaryWrap.BoundarySide side, float margin)
    {
        float? edge = TrueEdgeCoordinate(side);
        // Fail toward "keep driving it outward," not "already off-screen" — the latter would
        // let the exit-carry loop stop immediately while the vehicle is still fully visible.
        if (edge == null) return false;

        return side switch
        {
            BoundaryWrap.BoundarySide.Left  => worldPos.x <= edge.Value - margin,
            BoundaryWrap.BoundarySide.Right => worldPos.x >= edge.Value + margin,
            BoundaryWrap.BoundarySide.Top   => worldPos.y >= edge.Value + margin,
            _ /* Bottom */                   => worldPos.y <= edge.Value - margin,
        };
    }

    public static void SnapVehicleTo(Vehicle v, Vector2 worldPos)
    {
        if (v.rb != null)
        {
            v.rb.position = worldPos;
            v.rb.linearVelocity = Vector2.zero;
        }
        else
        {
            v.transform.position = worldPos;
        }
    }
}
