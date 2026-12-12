using System.Collections.Generic;
using UnityEngine;

// Tentacles as living vines: each tentacle grows along a world-space route (TentacleVineRoute)
// that goes around cosmic dust, breaks through dust only when no open route exists, and keeps
// its path to the target when the star is bumped — only the root end stretches/bends to follow.
public partial class PhaseStarDustAffect
{
    private readonly List<Vector2> _vineNodesScratch = new List<Vector2>(32);

    private float CellWorld(DrumTrack drum) => drum != null ? Mathf.Max(0.01f, drum.GetCellWorldSize()) : 1f;

    /// <summary>
    /// Plans a dust-avoiding route star → target. First pass protects the attuned role's dust
    /// (breaking it would throw away the star's own zap energy); falls back to allowing it.
    /// Returns the number of dust cells the route crosses.
    /// </summary>
    private int PlanVineRoute(Tentacle tentacle, Vector2 starPos, DrumTrack drum, List<Vector2> outNodes)
    {
        var target = tentacle.targetCell;

        // Wall predicates are cached delegates over these fields (planning is synchronous), so a
        // tentacle start doesn't allocate closures.
        _planGen = GameRefs.Dust;
        _planTentacle = tentacle;
        _hardCommon ??= HardCommon;
        _hardProtectRole ??= HardProtectRole;

        try
        {
            if (_vinePlanner.TryPlan(drum, starPos, target, _hardProtectRole, outNodes, out int crossings))
                return crossings;
            _vinePlanner.TryPlan(drum, starPos, target, _hardCommon, outNodes, out crossings);
            return crossings;
        }
        finally
        {
            _planGen = null;
            _planTentacle = null;
        }
    }

    private CosmicDustGenerator _planGen;
    private Tentacle _planTentacle;
    private System.Func<Vector2Int, bool> _hardCommon;
    private System.Func<Vector2Int, bool> _hardProtectRole;

    // Walls a vine can't break (Cosmic Blocks, record vault shell) or another tentacle's target.
    private bool HardCommon(Vector2Int c) =>
        (_planGen != null && _planGen.IsStarImpassable(c)) || IsReservedByAnotherTentacle(c, _planTentacle);

    private bool HardProtectRole(Vector2Int c)
    {
        if (HardCommon(c)) return true;
        return _attunedRole != MusicalRole.None && _planGen != null &&
               _planGen.TryGetDustAt(c, out var d) && d != null && d.Role == _attunedRole;
    }

    private void BeginVineRoute(Tentacle tentacle, Vector2 starPos, DrumTrack drum)
    {
        PlanVineRoute(tentacle, starPos, drum, _vineNodesScratch);
        float cellW = CellWorld(drum);
        _vinePlanner.AddMeander(drum, _vineNodesScratch, vineMeander, vineMeanderMaxCells * cellW,
            vineMeanderSpacingCells * cellW,
            (tentacle.lineIndexInRole + (tentacle.flowOffset > 0.5f ? 1 : 0)) % 2 == 0 ? 1f : -1f);
        tentacle.route.SetNodes(_vineNodesScratch);
        tentacle.route.FrontDistFromTarget = tentacle.route.TotalLength;

        // Every vine grows its whole planned route (meander bends and detours included) in
        // 1/tentacleGrowSpeed seconds; only bore stalls add time on top.
        float planned = Mathf.Max(CellWorld(drum), tentacle.route.TotalLength);
        tentacle.growUnitsPerSec = Mathf.Max(0.01f, tentacleGrowSpeed * planned);

        tentacle.boring = false;
        tentacle.boreTimer = 0f;
        tentacle.lastRootPos = starPos;
        tentacle.rootCrumbs = 0;
        tentacle.rootRenderInit = false;
    }

    /// <summary>
    /// Keeps the vine's root on the star without disturbing the planned route: once a vine has
    /// locked onto its path it holds that shape until it zaps. Only the stretch next to the star
    /// moves — it stretches straight while that line is dust-free, and pins a breadcrumb corner
    /// when the star moves behind dust. Only those breadcrumbs (never planned corners) are removed
    /// again when the star comes back or regains line of sight.
    /// </summary>
    private void UpdateVineRoot(Tentacle tentacle, Vector2 starPos, DrumTrack drum)
    {
        var route = tentacle.route;
        if (route.Count < 2 || drum == null) return;

        float cell  = CellWorld(drum);
        float slack = cell * vineRootSlackCells;
        Vector2Int starCell = drum.WorldToGridPosition(starPos);

        // Pushed back along its own breadcrumbs → drop the ones the star is now past.
        for (int k = Mathf.Min(tentacle.rootCrumbs, route.Count - 2); k >= 2; k--)
        {
            if (Vector2.Distance(starPos, route.nodes[k]) < slack)
            {
                route.RemoveAfterRoot(k - 1);
                tentacle.rootCrumbs -= k - 1;
                break;
            }
        }

        // Moved behind dust relative to the first fixed corner → pin where the root last was,
        // so the vine bends around the obstacle instead of cutting over it.
        Vector2 firstFixed = route.nodes[1];
        Vector2Int firstCell = drum.WorldToGridPosition(firstFixed);
        if (!TentacleVinePlanner.SegmentClear(drum, starPos, firstFixed, starCell, firstCell, cell) &&
            Vector2.Distance(tentacle.lastRootPos, firstFixed) > cell * 0.25f &&
            Vector2.Distance(tentacle.lastRootPos, starPos) > 1e-4f)
        {
            route.InsertAfterRoot(tentacle.lastRootPos);
            tentacle.rootCrumbs++;
        }
        // Line of sight past a breadcrumb regained → that breadcrumb is slack.
        else if (tentacle.rootCrumbs > 0 && route.Count >= 3)
        {
            Vector2 second = route.nodes[2];
            if (Vector2.Distance(starPos, route.nodes[1]) > slack &&
                TentacleVinePlanner.SegmentClear(drum, starPos, second, starCell, drum.WorldToGridPosition(second), cell))
            {
                route.RemoveAfterRoot(1);
                tentacle.rootCrumbs--;
            }
        }

        route.SetRoot(starPos);
        route.FrontDistFromTarget = Mathf.Min(route.FrontDistFromTarget, route.TotalLength);

        TryRootShortcut(tentacle, starPos, drum, starCell, cell);
        tentacle.lastRootPos = starPos;
    }

    /// <summary>
    /// Pushed in toward the target: when the star has a dust-free line past fixed corners of the
    /// already-grown vine, those corners collapse so the vine actually gets shorter. Only the root
    /// end changes (the far structure still holds until it zaps), never ahead of the grow front,
    /// and one corner per tick so the sprung root segment eases over instead of snapping.
    /// </summary>
    private void TryRootShortcut(Tentacle tentacle, Vector2 starPos, DrumTrack drum, Vector2Int starCell, float cell)
    {
        var route = tentacle.route;
        if (route.Count < 3) return;

        // Skip corner nodes[1] when the star sees nodes[2] directly (nodes[2] may be the target).
        float grown = route.GrownLength;
        if (route.CumAt(2) > grown + 1e-4f) return;
        Vector2 n2 = route.nodes[2];
        if (!TentacleVinePlanner.SegmentClear(drum, starPos, n2, starCell, drum.WorldToGridPosition(n2), cell))
            return;
        // Only collapse when it actually shortens the vine meaningfully (avoids churn on near-straight bends).
        float via   = Vector2.Distance(starPos, route.nodes[1]) + Vector2.Distance(route.nodes[1], n2);
        float direct = Vector2.Distance(starPos, n2);
        if (via - direct < cell * 0.1f) return;

        route.RemoveAfterRoot(1);
        if (tentacle.rootCrumbs > 0) tentacle.rootCrumbs--;
    }

    /// <summary>
    /// Advances the grow front along the route. When the next stretch of route is dust, the vine
    /// stalls, breaks that cell (normal StarBurrow regrow) and continues. Returns false when the
    /// vine is hard-blocked (Cosmic Block / uncarveable / another tentacle's target) past the timeout.
    /// </summary>
    private bool TickVineGrowth(Tentacle tentacle, float dt, DrumTrack drum, CosmicDustGenerator gen, Vector2 starPos)
    {
        var route = tentacle.route;
        if (route.Count < 2 || drum == null) { route.FrontDistFromTarget = 0f; return true; }

        float cell = CellWorld(drum);

        if (tentacle.boring)
        {
            tentacle.boreTimer += dt;
            bool stillSolid = drum.HasDustAt(tentacle.boreCell);
            if (!stillSolid && tentacle.boreTimer >= boreSeconds)
                tentacle.boring = false;
            else if (stillSolid && tentacle.boreTimer >= boreTimeout)
                return false;
            else
                return true; // stalled at the wall
        }

        // Probe half a cell ahead of the front for dust standing in the way (planned bore cells
        // and dust that regrew onto the route after planning are handled the same way).
        float grown = route.GrownLength;
        float probe = grown + cell * 0.5f;
        if (probe < route.TotalLength)
        {
            Vector2Int ahead = drum.WorldToGridPosition(route.Sample(probe));
            Vector2Int starCell = drum.WorldToGridPosition(starPos);
            if (ahead != tentacle.targetCell && ahead != starCell && drum.HasDustAt(ahead))
            {
                tentacle.boring = true;
                tentacle.boreCell = ahead;
                tentacle.boreTimer = 0f;

                bool breakable = gen != null && !gen.IsStarImpassable(ahead) && !IsReservedByAnotherTentacle(ahead, tentacle);
                if (breakable)
                    gen.CarveCell(ahead, fadeSeconds: boreFadeSeconds, scheduleRegrow: true,
                        source: DustClearSource.StarBurrow, runPreExplode: true);
                return true;
            }
        }

        route.FrontDistFromTarget = Mathf.Max(0f, route.FrontDistFromTarget - tentacle.growUnitsPerSec * dt);
        return true;
    }
}
