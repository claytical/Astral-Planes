using UnityEngine;

public static class GridSweepContainmentUtility
{
    public struct SweepHit
    {
        public bool hit;
        public Vector2Int blockedCell;
        /// <summary>Unit normal of the crossed cell face, pointing back toward open space.</summary>
        public Vector2 normal;
        /// <summary>Last sample on the open side of the crossing (never inside the blocked cell).</summary>
        public Vector2 impactPoint;
        public float travelT;
    }

    // Wrapping policy: all reads route through DrumTrack.WorldToGridPosition / WrapGridCell + HasDustAt,
    // so toroidal tracks wrap and non-toroidal tracks clamp consistently.
    //
    // STAR_NODE_MOTION_AUDIT N1: the impact point is the last OPEN sample and the normal comes
    // from the face actually crossed (prevCell → sampleCell). It used to be the first sample
    // inside the dust cell with a dominant-axis normal, so the containment "correction" parked
    // the node inside the wall, and the dust interactor could then push it out the far side.
    // N3: a diagonal step is refused when EITHER orthogonal neighbour is dust (the centre used
    // to slip past a corner while the body visibly clipped it).
    public static SweepHit FindFirstBlockedCrossing(DrumTrack drumTrack, Vector2 fromPos, Vector2 toPos)
    {
        SweepHit result = default;
        Vector2 delta = toPos - fromPos;
        float maxAxis = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        int steps = Mathf.Clamp(Mathf.CeilToInt(maxAxis * 8f), 1, 128);

        Vector2Int prevCell = drumTrack.WorldToGridPosition(fromPos);
        Vector2 prevSample = fromPos;
        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps;
            Vector2 sample = Vector2.Lerp(fromPos, toPos, t);
            Vector2Int sampleCell = drumTrack.WorldToGridPosition(sample);

            if (sampleCell == prevCell)
            {
                prevSample = sample;
                continue;
            }

            int stepX = sampleCell.x - prevCell.x;
            int stepY = sampleCell.y - prevCell.y;
            if (stepX != 0) stepX = stepX > 0 ? 1 : -1;
            if (stepY != 0) stepY = stepY > 0 ? 1 : -1;

            if (stepX != 0 && stepY != 0)
            {
                Vector2Int sideX = drumTrack.WrapGridCell(prevCell + new Vector2Int(stepX, 0));
                Vector2Int sideY = drumTrack.WrapGridCell(prevCell + new Vector2Int(0, stepY));
                bool blockX = drumTrack.HasDustAt(sideX);
                bool blockY = drumTrack.HasDustAt(sideY);

                if (blockX || blockY)
                {
                    Vector2 n = new Vector2(blockX ? -stepX : 0f, blockY ? -stepY : 0f);
                    return MakeHit(blockX ? sideX : sideY, n, prevSample, (float)(i - 1) / steps);
                }
            }

            if (drumTrack.HasDustAt(sampleCell))
                return MakeHit(sampleCell, new Vector2(-stepX, -stepY), prevSample, (float)(i - 1) / steps);

            prevCell = sampleCell;
            prevSample = sample;
        }

        return result;
    }

    private static SweepHit MakeHit(Vector2Int cell, Vector2 normal, Vector2 impact, float t)
    {
        return new SweepHit
        {
            hit = true,
            blockedCell = cell,
            normal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector2.zero,
            impactPoint = impact,
            travelT = t,
        };
    }
}
