using System;
using System.Collections.Generic;
using UnityEngine;

// ── Trap padding (docs/audits/TRAPPED_NOTES_AUDIT.md §8.7, change 4) ─────────────────────
// An intentional trap note sealed in a thin strip of dust gets filler dust grown into its open
// sides (TrapEnclosure), so it sits inside a mass instead of hanging in a strip. A deliberate,
// user-approved exception to "never generate additional dust": only around sealed notes, only
// generic filler (no role supply, territories untouched), carved once → permanent clear (never
// regrows). Ordinary dust is never a ship reachability wall, so accessibility is unaffected.
public partial class CosmicDustGenerator
{

    /// <summary>
    /// An open cell that may receive trap padding: interior (never the border wall, so path exits
    /// and border gaps stay as they are), outside the maze pattern (no imprint), no dust, and nothing the regrow veto protects — keep-clear
    /// (Star / ship pockets, trails, corridors), notes, the vault / blocks / nodes (spawn grid),
    /// ships — nor a permanent clear, a claim, or a cell already growing.
    /// </summary>
    public bool CanPadCell(Vector2Int gp) => PadVetoAt(gp) == PadVeto.None;

    private enum PadVeto { None, Oob, Border, EdgeStrip, Dust, Block, Vault, Regrowing, PermClear, MazeCell, Claim, Growing, TrapExit, KeepClear, Note, SpawnGrid, Ship, Star }

    // The one list of pad vetoes; CanPadCell and PadBlockReason both read it.
    private PadVeto PadVetoAt(Vector2Int gp)
    {
        if (!IsInBounds(gp)) return PadVeto.Oob;
        // All four grid edges (IsBorderCell leaves out the bottom row: it is the landing inset's
        // porous-wall rule, not a "keep pads off the edge" rule). Playtest 12-12.
        if (IsGridEdgeCell(gp)) return PadVeto.Border;
        if (HasDustAt(gp)) return PadVeto.Dust;
        if (IsBlockAt(gp)) return PadVeto.Block;
        if (IsSealedVaultShell(gp)) return PadVeto.Vault;
        if (TryGetCellState(gp, out var st) && st == DustCellState.Regrowing) return PadVeto.Regrowing;
        if (_permanentClearCells.Contains(gp)) return PadVeto.PermClear;
        // Only cells the maze never filled: a carved maze cell keeps its imprint for regrow, and
        // padding over it would overwrite its role territory.
        if (_imprints != null && _imprints.ContainsKey(gp)) return PadVeto.MazeCell;
        if (dustClaims != null && dustClaims.IsBlocked(gp)) return PadVeto.Claim;
        if (_regrow.IsVoidGrowing(gp) || HasCellFlag(gp, CellFlags.VoidGrow)) return PadVeto.Growing;
        if (Collectable.IsSealedExitCell(gp)) return PadVeto.TrapExit; // another trap's way in
        // The rest is IsRegrowBlocked, split out for the diagnostic reason.
        if (IsKeepClearCell(gp)) return PadVeto.KeepClear;
        if (!Collectable.IsCellFreeStatic(gp)) return PadVeto.Note;
        if (drums == null || !drums.IsSpawnCellAvailable(gp.x, gp.y)) return PadVeto.SpawnGrid;
        if (IsVehicleOverlappingCell(gp)) return PadVeto.Ship;
        if (IsNearStarForPadding(gp)) return PadVeto.Star;
        if (LeavesEdgeStrip(gp)) return PadVeto.EdgeStrip;
        return PadVeto.None;
    }

    private bool IsGridEdgeCell(Vector2Int gp)
    {
        int w = _gridState.Width, h = _gridState.Height;
        return gp.x == 0 || gp.y == 0 || gp.x == w - 1 || gp.y == h - 1;
    }

    // A pad must not leave a run of open cells between itself and the grid edge too thin for a
    // ship (N cells): a Star or note in that strip is unreachable (playtest 12-12: a Star was
    // stranded between a trap and the bottom edge).
    private bool LeavesEdgeStrip(Vector2Int gp)
    {
        int n = ComputeShipFootprintCells();
        if (n <= 1) return false;
        int w = _gridState.Width, h = _gridState.Height;
        foreach (var d in DustGridMath.Dirs4)
        {
            int open = 0;
            var c = gp + d;
            while (c.x >= 0 && c.y >= 0 && c.x < w && c.y < h && !HasDustAt(c) && !IsBlockAt(c) && open < n)
            {
                open++;
                c += d;
            }
            bool reachedEdge = c.x < 0 || c.y < 0 || c.x >= w || c.y >= h;
            if (reachedEdge && open > 0 && open < n) return true;
        }
        return false;
    }

    // Pad still growing in (TryPadTrapCells → VoidGrowCellNow): re-checked against Stars at the
    // moment it would go solid, since a Star can swim next to it during the grow-in.
    private readonly HashSet<Vector2Int> _padsGrowing = new();

    /// <summary>VoidGrowCellNow, at the moment a cell would go solid: true = abort (a pad a Star has since swum next to).</summary>
    private bool ShouldAbortPadGrow(Vector2Int gp)
    {
        if (!_padsGrowing.Remove(gp)) return false;
        if (!IsNearStarForPadding(gp)) return false;
        ClearCellFlag(gp, CellFlags.VoidGrow);
        _imprints?.Remove(gp);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[TRAP:PAD] aborted cell={gp} reason=star");
        return true;
    }

    // Pads must never box a Star in (STAR_NODE_MOTION_AUDIT S14). The keep-clear pocket only
    // exists once a Star is solid, so this also covers one still swimming in: its body plus one
    // cell, and its entrance target plus one cell.
    private bool IsNearStarForPadding(Vector2Int gp)
    {
        var stars = PhaseStar.Live;
        if (stars.Count == 0 || drums == null) return false;
        float cellWorld = Mathf.Max(0.01f, drums.GetCellWorldSize());
        float half = cellWorld * 0.5f;
        Vector2 c = drums.GridToWorldPosition(gp);
        foreach (var star in stars)
        {
            if (star == null) continue;
            var motion = star.Motion;
            if (motion == null || motion.IsParked) continue;
            if (motion.IsEntering)
            {
                var t = drums.WorldToGridPosition(motion.EntranceTarget);
                if (Mathf.Abs(t.x - gp.x) <= 1 && Mathf.Abs(t.y - gp.y) <= 1) return true;
            }
            float r = motion.BodyRadius + cellWorld; // body + one cell
            Vector2 p = motion.transform.position;
            float dx = Mathf.Max(Mathf.Abs(p.x - c.x) - half, 0f);
            float dy = Mathf.Max(Mathf.Abs(p.y - c.y) - half, 0f);
            if (dx * dx + dy * dy < r * r) return true;
        }
        return false;
    }

    /// <summary>
    /// True on and around a sealed trap note: the sealed cell, its 8 neighbours (the bubble ring,
    /// where pads grow) and its exit cell. Stars never spawn or settle there (S14).
    /// </summary>
    public bool IsTrapCell(Vector2Int gp)
    {
        if (Collectable.IsSealedExitCell(gp)) return true;
        if (_trapBubbles.Count == 0) return false;
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
            if (_trapBubbles.ContainsKey(new Vector2Int(gp.x + dx, gp.y + dy))) return true;
        return false;
    }

    /// <summary>
    /// Enclosure plan for sealing a note at <paramref name="cell"/> on the live field (see
    /// <see cref="TrapEnclosure"/>). <paramref name="alsoBlocked"/> adds caller exclusions
    /// (cells promised to other notes, pads already planned this burst). False = not sealable.
    /// </summary>
    public bool TryPlanTrapEnclosure(Vector2Int cell, int minSides, int targetSides, Func<Vector2Int, bool> alsoBlocked,
                                     List<Vector2Int> pads, out Vector2Int exit, out bool closedCheapest)
    {
        exit = cell;
        closedCheapest = false;
        pads?.Clear();
        if (!EnsureExtractionField() || !HasDustAt(cell) || IsBlockAt(cell)) return false;
        return TrapEnclosure.PlanOnField(_extractionField, cell, minSides, targetSides,
            n => CanPadCell(n) && (alsoBlocked == null || !alsoBlocked(n)), pads, out exit, out closedCheapest);
    }

    /// <summary>Carve cost of one pad (generic filler), in filler-cell units.</summary>
    public float PadCarveCost =>
        1f / Mathf.Max(0.05f, 1f - Mathf.Clamp01(config != null ? config.noneCarveResistance01 : 0f));

    /// <summary>Why <see cref="CanPadCell"/> refuses a cell (diagnostics; null when it can be padded).</summary>
    public string PadBlockReason(Vector2Int gp)
    {
        var veto = PadVetoAt(gp);
        return veto switch
        {
            PadVeto.None  => null,
            PadVeto.Claim => $"claim({dustClaims.DescribeClaims(gp)})",
            _             => char.ToLowerInvariant(veto.ToString()[0]) + veto.ToString().Substring(1),
        };
    }

    /// <summary>
    /// Grows generic filler dust into each of <paramref name="cells"/> that still passes
    /// <see cref="CanPadCell"/> (re-checked: ships and notes move during the arrival flight).
    /// Appends the cells actually padded to <paramref name="padded"/>.
    /// </summary>
    public void TryPadTrapCells(IReadOnlyList<Vector2Int> cells, List<Vector2Int> padded)
    {
        if (cells == null || cells.Count == 0 || config == null) return;
        EnsureCellGrid();
        _imprints.EnsureAllocated(256);
        for (int i = 0; i < cells.Count; i++)
        {
            var gp = cells[i];
            if (!CanPadCell(gp)) continue;

            // Generic filler, exactly like the maze's own filler cells: inert gray, filler
            // resistance, and permanent once carved (RequestRegrowCellAt → _permanentClearCells).
            _imprints[gp] = new DustImprint
            {
                role              = MusicalRole.None,
                hiddenRole        = MusicalRole.None,
                color             = LookCfg.mazeTint,
                carveResistance01 = config.noneCarveResistance01,
                drainResistance01 = config.noneDrainResistance01,
                maxEnergyUnits    = config.noneMaxEnergyUnits,
                healDelay         = 0f,
            };
            _imprints.SetHiddenRoleGenericFill(gp, LookCfg.genericFillTint);

            Color tint = GetCellVisualColor(gp);
            tint.a = 1f;
            SetCellFlag(gp, CellFlags.VoidGrow);
            _padsGrowing.Add(gp);
            _regrow.StartVoidGrow(gp, VoidGrowCellNow(gp, MusicalRole.None, tint, config.voidDustGrowInSeconds));
            padded?.Add(gp);
            StartCoroutine(CheckPadVisibleAfter(gp, config.voidDustGrowInSeconds + 0.5f));
        }
        if (padded != null && padded.Count > 0) InvalidateExtractionField();
    }
}

// ── Trap bubble (change 5) ───────────────────────────────────────────────────
// Sealed notes push the particle visuals of their 8 neighbouring dust cells away from them
// (CosmicDust.TrapBubble.cs). Pushes from several notes add up, capped at the largest single
// push. Re-applied when a neighbour regrows or pads grow in (solid transition).
// The same ring is highlighted: each cell shows its role colour at full brightness (no bud), so
// the dust holding a trapped note is unmistakable rather than gray leftover filler (playtest
// 12-07). Role-less cells (filler, pads) take the colour of the dust the note is sealed in.
public partial class CosmicDustGenerator
{
    private readonly struct TrapBubble
    {
        public readonly Vector2 center;
        public readonly float pushWorld;
        public readonly Color highlight;
        public TrapBubble(Vector2 c, float p, Color h) { center = c; pushWorld = p; highlight = h; }
    }

    private readonly Dictionary<Vector2Int, TrapBubble> _trapBubbles = new();
    private float _trapBubbleEase = 0.35f;

    /// <param name="noteColor">Highlight for role-less neighbours when the sealed cell has no role either.</param>
    public void AddTrapBubble(Vector2Int cell, Vector2 noteWorld, float pushWorld, float easeSeconds, Color noteColor)
    {
        // Role-less neighbours borrow the sealed cell's role colour (the strip the note is in).
        Color hl = noteColor;
        if (TryGetDustAt(cell, out var sealedDust) && sealedDust != null && sealedDust.TryGetRoleRgbRaw(out var rc)) hl = rc;
        hl.a = 1f;
        _trapBubbles[cell] = new TrapBubble(noteWorld, Mathf.Max(0f, pushWorld), hl);
        _trapBubbleEase = Mathf.Max(0f, easeSeconds);
        RefreshTrapBubblesAround(cell, _trapBubbleEase);
    }

    public void RemoveTrapBubble(Vector2Int cell)
    {
        if (!_trapBubbles.Remove(cell)) return;
        RefreshTrapBubblesAround(cell, _trapBubbleEase);
    }

    // A solid (colliding) cell next to a sealed note must be visible: playtest 12-07 found one
    // gray and scaled to zero while still blocking. Cause not yet found — log it and re-grow it.
    private void RepairIfCollapsed(Vector2Int cell, CosmicDust dust, string context)
    {
        if (dust == null || !TryGetCellState(cell, out var st) || st != DustCellState.Solid) return;
        if (!dust.IsVisuallyCollapsed) return;
        Debug.LogWarning($"[TRAP:PAD] invisible solid dust cell={cell} context={context} pad={HasCellFlag(cell, CellFlags.VoidGrow)} " +
                         $"imprint={(_imprints != null && _imprints.ContainsKey(cell))} role={dust.Role} — re-growing visuals", dust);
        dust.RepairCollapsedVisual();
    }

    private System.Collections.IEnumerator CheckPadVisibleAfter(Vector2Int cell, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (TryGetDustAt(cell, out var dust)) RepairIfCollapsed(cell, dust, "padGrown");
    }

    private void RefreshTrapBubblesAround(Vector2Int cell, float ease)
    {
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
            if (dx != 0 || dy != 0) RefreshTrapBubbleAt(new Vector2Int(cell.x + dx, cell.y + dy), ease);
    }

    private void RefreshTrapBubbleAt(Vector2Int cell, float ease)
    {
        if (drums == null || !IsInBounds(cell)) return;
        if (!TryGetDustAt(cell, out var dust) || dust == null) return;

        Vector2 here = drums.GridToWorldPosition(cell);
        Vector2 sum = Vector2.zero;
        float cap = 0f;
        bool lit = false;
        Color hl = default;
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
            if (dx == 0 && dy == 0) continue;
            if (!_trapBubbles.TryGetValue(new Vector2Int(cell.x + dx, cell.y + dy), out var b)) continue;
            if (!lit) { lit = true; hl = b.highlight; }
            Vector2 away = here - b.center;
            if (away.sqrMagnitude < 1e-6f) continue;
            sum += away.normalized * b.pushWorld;
            cap = Mathf.Max(cap, b.pushWorld);
        }
        if (sum.magnitude > cap) sum = sum.normalized * cap;
        dust.SetTrapBubbleOffset(sum, ease);
        dust.SetTrapHighlight(lit, hl);
        RepairIfCollapsed(cell, dust, "bubble");
    }
}
