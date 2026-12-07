using UnityEngine;

public partial class DiscoveryTrackNode
{
    private void EnforceGridContainment(Vector2 fromPos, Vector2 toPos)
    {
        var hit = GridSweepContainmentUtility.FindFirstBlockedCrossing(_drumTrack, fromPos, toPos);
        if (!hit.hit) return;

        Vector2 wallNormal = hit.normal.sqrMagnitude > 0.0001f ? hit.normal.normalized : Vector2.zero;
        // impactPoint is the last open sample; back off a hair further along the normal (which
        // points to open space). This used to subtract it, parking the node inside the wall.
        Vector2 target = hit.impactPoint + wallNormal * 0.02f;
        _rb.position = target;
        didContainmentThisTick = true;
        _hardCorrectionsThisTick++;

        float inwardSpeed = Vector2.Dot(_rb.linearVelocity, -wallNormal);
        if (inwardSpeed > 0f)
            _rb.linearVelocity += wallNormal * inwardSpeed;

        if (_carveDir.sqrMagnitude > 0.001f)
        {
            Vector2 tangent = new Vector2(-wallNormal.y, wallNormal.x);
            _carveDir = Vector2.Lerp(_carveDir, tangent * Mathf.Sign(Vector2.Dot(_carveDir, tangent)), 0.6f).normalized;
        }

        if (debugSweepContainment)
            if (GameFlowManager.VerboseLogging) Debug.Log($"[DiscoveryTrackNode] blockedCell={hit.blockedCell} normal={wallNormal} target={target}");
    }

    private bool ShouldSkipBoundaryClampThisTick()
    {
        // When swept dust containment already performed a hard correction this tick,
        // skip the subsequent play-area hard clamp to preserve single-correction ownership.
        return didContainmentThisTick;
    }

    private void RunBoundaryClamp(bool clampX, bool clampY)
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        const float pad = 0.5f;
        Vector2 pos  = _rb.position;
        Vector2 minB = GameplayFrame.ViewportToWorld(Vector2.zero); // unzoomed frame
        Vector2 maxB = GameplayFrame.ViewportToWorld(Vector2.one);
        bool hit = false;

        if (clampX)
        {
            if      (pos.x < minB.x + pad) { pos.x = minB.x + pad; _carveDir.x =  Mathf.Abs(_carveDir.x); hit = true; }
            else if (pos.x > maxB.x - pad) { pos.x = maxB.x - pad; _carveDir.x = -Mathf.Abs(_carveDir.x); hit = true; }
        }
        if (clampY)
        {
            if      (pos.y < minB.y + pad) { pos.y = minB.y + pad; _carveDir.y =  Mathf.Abs(_carveDir.y); hit = true; }
            else if (pos.y > maxB.y - pad) { pos.y = maxB.y - pad; _carveDir.y = -Mathf.Abs(_carveDir.y); hit = true; }
        }

        if (hit)
        {
            // Clamped onto the screen frame, which can be a dust cell on a solid border.
            pos = NudgeOutOfDust(pos);
            _rb.position = pos;
            _rb.linearVelocity = _carveDir * _rb.linearVelocity.magnitude;
            didContainmentThisTick = true;
            _hardCorrectionsThisTick++;
            if (assertSingleHardCorrectionPerTick && _hardCorrectionsThisTick > 1)
                Debug.LogAssertion($"[DiscoveryTrackNode] Multiple hard corrections in one tick on {name}: {_hardCorrectionsThisTick}", this);
        }
    }

    private static readonly Vector2Int[] kOpenNeighbours8 =
    {
        new(-1, 0), new(1, 0), new(0, -1), new(0, 1),
        new(-1,-1), new(1,-1), new(-1, 1), new(1, 1),
    };

    /// <summary>
    /// A hard-clamp target that lands in a dust cell is moved to the centre of the nearest open
    /// neighbour, preferring the cell the node was last in (STAR_NODE_MOTION_AUDIT N2). Returns
    /// <paramref name="pos"/> unchanged when its cell is open or no neighbour is.
    /// </summary>
    private Vector2 NudgeOutOfDust(Vector2 pos)
    {
        if (_drumTrack == null) return pos;
        Vector2Int cell = _drumTrack.WorldToGridPosition(pos);
        if (!_drumTrack.HasDustAt(cell)) return pos;

        if (_hasPrevPhysicsPos)
        {
            Vector2Int prev = _drumTrack.WorldToGridPosition(_prevPhysicsPos);
            if (prev != cell && !_drumTrack.HasDustAt(prev) &&
                Mathf.Abs(prev.x - cell.x) <= 1 && Mathf.Abs(prev.y - cell.y) <= 1)
                return _drumTrack.GridToWorldPosition(prev);
        }

        int w = _drumTrack.GetSpawnGridWidth(), h = _drumTrack.GetSpawnGridHeight();
        float best = float.MaxValue;
        Vector2 bestPos = pos;
        for (int i = 0; i < kOpenNeighbours8.Length; i++)
        {
            Vector2Int n = cell + kOpenNeighbours8[i];
            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h) continue;
            if (_drumTrack.HasDustAt(n)) continue;
            Vector2 c = _drumTrack.GridToWorldPosition(n);
            float d = (c - pos).sqrMagnitude;
            if (d < best) { best = d; bestPos = c; }
        }
        return bestPos;
    }
}
