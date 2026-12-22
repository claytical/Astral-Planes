using System.Collections.Generic;
using UnityEngine;

// =========================================================================
//  CosmicDustGenerator.InterstitialScore — the score maze
//
//  When the path-choice interstitial follows a finished motif, its walls are
//  that motif drawn as a piano roll (InterstitialScoreLayout): step → x,
//  pitch → y, one stroke per note in its role's shape. Every wall is
//  hardened dust in its role's colour (darkened, block-form swell) and stays
//  CellFlags.Solid, so nothing can carve it. While the finished loop keeps
//  playing, InterstitialScoreAnimator re-fires each note in its own stroke.
//
//  The usual interstitial passes (vehicle holes, connectors, hull clearance)
//  run unchanged on top, so passability is guaranteed; the animator skips
//  any cell they carved. No snapshot / no notes → the old blind Tunnels maze.
// =========================================================================
public partial class CosmicDustGenerator
{
    [Header("Score maze (interstitial)")]
    [Tooltip("Optional. Empty = Resources/Config/Dust & Maze/Gameplay/InterstitialScoreConfig.")]
    [SerializeField] private InterstitialScoreConfig interstitialScoreConfig;
    [Tooltip("Optional. Empty = Resources/Config/Dust & Maze/Visual/InterstitialScoreLookConfig.")]
    [SerializeField] private InterstitialScoreLookConfig interstitialScoreLookConfig;

    public InterstitialScoreConfig ScoreCfg => InterstitialScoreConfig.OrDefault(interstitialScoreConfig, this);
    public InterstitialScoreLookConfig ScoreLookCfg => InterstitialScoreLookConfig.OrDefault(interstitialScoreLookConfig, this);

    private InterstitialScore _interstitialScore;
    private InterstitialScoreAnimator _scoreAnimator;

    /// <summary>True while the current interstitial is a score maze.</summary>
    public bool HasInterstitialScore => _interstitialScore != null;

    // Builds the score walls + the porous border (same border call MazeTopologyService makes when
    // exit sides are set). Null when the plan has nothing to draw: the caller falls back to Tunnels.
    private InterstitialScore BuildInterstitialScoreCells(
        RingPlaybackPlan plan, MazePatternConfig pattern, HashSet<Vector2Int> reserved, int w, int h,
        out List<(Vector2Int grid, Vector3 world)> mazeResult, out List<List<Vector2Int>> gapGroups)
    {
        mazeResult = null;
        gapGroups = new List<List<Vector2Int>>();

        var score = InterstitialScoreLayout.Build(plan, w, h, reserved, ScoreCfg);
        if (score == null || score.Cells.Count == 0) return null;

        var border = CosmicDustMazePatterns.BuildPorousBorderCellsForSides(
            w, h, pattern.porousBorder.exitSides, (x, y) => drums.IsSpawnCellAvailable(x, y), out gapGroups,
            pattern.porousBorder.topBottomCenterBand);
        border.RemoveWhere(c => reserved != null && reserved.Contains(c));
        score.AssignBorder(border);
        score.RebuildIndexes();

        mazeResult = new List<(Vector2Int, Vector3)>(score.Cells.Count);
        foreach (var gp in score.Cells.Keys)
        {
            if (!drums.IsSpawnCellAvailable(gp.x, gp.y)) continue;
            if (reserved != null && reserved.Contains(gp)) continue;
            if (_permanentClearCells.Contains(gp) || IsKeepClearCell(gp)) continue;
            var world = drums.GridToWorldPosition(gp);
            if (!IsWorldPositionInsideScreen(world)) continue;
            mazeResult.Add((gp, world));
        }

        if (ScoreCfg.growInStepOrder)
            mazeResult.Sort((a, b) => a.grid.x != b.grid.x ? a.grid.x.CompareTo(b.grid.x) : a.grid.y.CompareTo(b.grid.y));
        return score;
    }

    /// <summary>The hardened (resting) colour of a score wall: its role/voice colour darkened.</summary>
    private Color HardenedScoreTint(InterstitialScore.Cell cell)
    {
        var c = _interstitialScore != null ? _interstitialScore.VoiceColor(cell.role, cell.voice) : LookCfg.inertBlockTint;
        c = Color.Lerp(c, Color.black, ScoreLookCfg.hardenedDarken01);
        c.a = LookCfg.inertBlockTint.a;
        return c;
    }

    // Swells every grown score wall into block form (staggered by SetBlockForm itself).
    private void HardenInterstitialScoreCells()
    {
        if (_interstitialScore == null) return;
        foreach (var gp in _interstitialScore.Cells.Keys)
            if (TryGetScoreDust(gp, out var dust))
                dust.SetBlockForm(true, roleBlockParticleSizeMul);
    }

    private void BeginInterstitialScoreAnimation()
    {
        if (_interstitialScore == null || drums == null) return;
        if (_scoreAnimator == null) _scoreAnimator = gameObject.GetOrAddComponent<InterstitialScoreAnimator>();
        _scoreAnimator.Begin(this, _interstitialScore, drums, ScoreLookCfg);
    }

    /// <summary>Stops the score animation and forgets the score (idempotent). The walls stay until the
    /// next maze clears them.</summary>
    public void EndInterstitialScore()
    {
        if (_scoreAnimator != null) _scoreAnimator.End();
        _interstitialScore = null;
    }

    /// <summary>Pauses score reactions (e.g. the wisp's maze-wide rainbow pulse owns the tint lane).</summary>
    public void PauseInterstitialScore(float seconds)
    {
        if (_scoreAnimator != null) _scoreAnimator.PauseFor(seconds);
    }

    /// <summary>The live dust at a cell if it is still solid (cells carved since are skipped).</summary>
    internal bool TryGetScoreDust(Vector2Int gp, out CosmicDust dust)
    {
        dust = null;
        if (_gridState.CellState == null) return false;
        if (gp.x < 0 || gp.y < 0 || gp.x >= _gridState.Width || gp.y >= _gridState.Height) return false;
        if (_gridState.CellState[gp.x, gp.y] != DustCellState.Solid) return false;
        return TryGetDustAt(gp, out dust) && dust != null;
    }

    /// <summary>
    /// Colour for dust sealing a losing exit: in a score maze, the hardened colour of the nearest
    /// score wall; otherwise the inert wall tint.
    /// </summary>
    public Color InterstitialWallColorNear(Vector2Int cell)
    {
        if (_interstitialScore == null || _interstitialScore.Cells.Count == 0) return LookCfg.inertBlockTint;
        int best = int.MaxValue;
        InterstitialScore.Cell bestCell = default;
        foreach (var kv in _interstitialScore.Cells)
        {
            var d = kv.Key - cell;
            int dist = d.x * d.x + d.y * d.y;
            if (dist < best) { best = dist; bestCell = kv.Value; }
        }
        return HardenedScoreTint(bestCell);
    }

    private void LogInterstitialScore()
    {
        var s = _interstitialScore;
        if (s == null) return;
        var notesPerRole = new Dictionary<MusicalRole, int>();
        foreach (var n in s.Notes)
            notesPerRole[n.role] = (notesPerRole.TryGetValue(n.role, out var k) ? k : 0) + 1;
        var parts = new List<string>();
        int lost = 0;
        foreach (var kv in s.CellsByRole)
        {
            int alive = 0;
            foreach (var gp in kv.Value)
                if (TryGetCellState(gp, out var st) && st == DustCellState.Solid) alive++;
            lost += kv.Value.Count - alive;
            notesPerRole.TryGetValue(kv.Key, out var nc);
            parts.Add($"{kv.Key}: notes={nc} cells={kv.Value.Count} solid={alive}");
        }
        Debug.Log($"[MAZE:SCORE] steps={s.TotalSteps} notes={s.Notes.Count} coverage {s.CoverageBefore:P0}->{s.CoverageAfter:P0} " +
                  $"dilate={s.DilatePasses} thinned={s.Thinned} dropped={s.DroppedNotes} lostToCarves={lost} | {string.Join(", ", parts)}");
    }
}
