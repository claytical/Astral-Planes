using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where each note of a composition burst lands. The musical cell comes from step → column and
/// pitch → row. Then the placement rules apply: not on a note, block, vault or physics blocker;
/// reachable by the widest ship; off the border dust; and the trap nudge (a share-based
/// Want/Avoid, or the tier-guided cost target). Also owns the burst's trap-enclosure planning
/// state, so pads never land on notes or on each other. Moved out of
/// InstrumentTrackCompositionSpawner (docs/audits/COMPLEXITY_AUDIT.md T3-3).
/// </summary>
public sealed class SpawnCellResolver
{
    public enum TrapIntent { None, Want, Avoid }

    private readonly ISpawnHost _host;

    public SpawnCellResolver(ISpawnHost host) => _host = host;

    /// <summary>Set by the guided nudge (TrapTargetPlacer's verdict) for the note being placed.</summary>
    public bool LastGuidedFallback { get; set; }

    /// <summary>Start a burst: <paramref name="usedCells"/> are the cells promised to its notes so far (live set).</summary>
    public void BeginBurst(HashSet<Vector2Int> usedCells)
    {
        _encloseUsedCells = usedCells;
        _burstPadCells.Clear();
    }

    public void EndBurst()
    {
        _encloseUsedCells = null;
        _burstPadCells.Clear();
    }

    /// <summary>Reserve a planned pad (or a trap's exit cell) so later enclosures avoid it.</summary>
    public void AddPad(Vector2Int cell) => _burstPadCells.Add(cell);

    /// <summary>Plans an enclosure for a note sealed at <paramref name="cell"/>; <paramref name="pads"/> is reused scratch.</summary>
    public bool TryPlanEnclosure(CosmicDustGenerator dustGen, Vector2Int cell, out List<Vector2Int> pads,
                                 out Vector2Int exit, out bool closedCheapest)
    {
        pads = _padScratch;
        return dustGen.TryPlanTrapEnclosure(cell, MinEnclosedSides, TargetEnclosedSides, EncloseBlocked, _padScratch,
                                            out exit, out closedCheapest);
    }

    // Enclosure planning (TrapEnclosure): cells promised to notes and pads planned this burst
    // (pads must avoid both), and a scratch list for one plan.
    private HashSet<Vector2Int> _encloseUsedCells;
    private readonly HashSet<Vector2Int> _burstPadCells = new();
    private readonly List<Vector2Int> _padScratch = new(4);

    private static int MinEnclosedSides => TrapDifficultyTable.Instance.minEnclosedSides;
    private static int TargetEnclosedSides => TrapDifficultyTable.Instance.targetEnclosedSides;

    private bool EncloseBlocked(Vector2Int gp) =>
        _burstPadCells.Contains(gp) || (_encloseUsedCells != null && _encloseUsedCells.Contains(gp));

    // An intentional trap could be sealed here: dust, not a block, and enclosable (padding included).
    private bool Sealable(CosmicDustGenerator dustGen, Vector2Int gp) =>
        dustGen != null && dustGen.HasDustAt(gp) && !dustGen.IsBlockAt(gp) &&
        dustGen.TryPlanTrapEnclosure(gp, MinEnclosedSides, TargetEnclosedSides, EncloseBlocked, null, out _, out _);

    /// <summary>
    /// Deterministic destination: absStep maps to the X column (0 = left edge, finalStep = right edge),
    /// pitch maps to the Y row across the NoteSet's note range (lowest = bottom, highest = top).
    /// Dust does not block — landing in dust is the intentional trapped-spawn case. The landing
    /// inset keeps it off the border wall, and the trap intent (MotifProfile.trappedNoteShare01)
    /// may nudge it into or out of dust within a few cells.
    /// </summary>
    public bool TryResolve(
        DrumTrack drumTrack,
        HashSet<Vector2Int> usedCellsThisBurst,
        int absStep,
        int finalStep,
        int note,
        NoteSet noteSet,
        TrapIntent trapIntent,
        int trapRadiusCells,
        bool avoidBorder,
        TrapBudgetLedger guidedLedger,
        out Vector2Int chosenCell,
        out Vector2Int musicalCellOut)
    {
        chosenCell = default;
        musicalCellOut = default;

        int w = drumTrack != null ? drumTrack.GetSpawnGridWidth() : 0;
        int h = drumTrack != null ? drumTrack.GetSpawnGridHeight() : 0;
        if (w <= 0 || h <= 0) return false;

        float cellWorld = Mathf.Max(0.001f, drumTrack.GetCellWorldSize());
        Vector2 halfExtents = Vector2.one * (cellWorld * 0.45f);

        // Landing inset: map into the interior so step 0 doesn't land in the left border wall
        // and a riff's top pitch doesn't land in the top border wall (docs/audits/TRAPPED_NOTES_AUDIT.md).
        // The bottom row has no border wall, so it stays in range.
        bool inset = MusicalLandingMapper.UsesInset(avoidBorder, w, h);
        var musicalCell = MusicalLandingMapper.Map(absStep, finalStep, note, noteSet, w, h, avoidBorder);
        musicalCellOut = musicalCell;
        int cx = musicalCell.x, cy = musicalCell.y;

        var spawnBlockedMask = _host.GetSpawnBlockedMask();

        var dustGen = GameRefs.Dust;

        bool IsHardBlocked(Vector2Int gp)
        {
            if (usedCellsThisBurst != null && usedCellsThisBurst.Contains(gp)) return true;
            if (!Collectable.IsCellFreeStatic(gp)) return true;
            // Never inside a Cosmic Block (an indestructible wall).
            if (dustGen != null && dustGen.IsBlockAt(gp)) return true;
            // Never inside the record's vault (sealed until the motif completes).
            if (dustGen != null && dustGen.IsRecordVaultCell(gp)) return true;
            Vector2 wp = (Vector2)drumTrack.GridToWorldPosition(gp);
            return Physics2D.OverlapBox(wp, halfExtents * 2f, 0f, spawnBlockedMask) != null;
        }

        // Also reachable: a ship as wide as the widest active one can get there without passing
        // a Cosmic Block or uncarveable dust (the record vault's shell, interstitial walls), with
        // the grid edge counted as a wall. Runs even with no Cosmic Blocks standing (playtest
        // 12-13: notes landed in 1- and 2-cell strips between the vault and the bottom edge that
        // the Sandwave couldn't enter). Cached per frame, so a whole burst shares one search.
        bool IsReachable(Vector2Int gp) => dustGen == null || dustGen.IsCellReachableForLanding(gp);

        // With the inset on, a border dust cell is only a last resort (behind every interior cell).
        bool IsAvoidedBorder(Vector2Int gp) =>
            inset && (gp.x == 0 || gp.x == w - 1 || gp.y == h - 1) && dustGen != null && dustGen.HasDustAt(gp);

        Vector2Int? fallback = null;
        Vector2Int? borderFallback = null;

        // Scan outward from the exact cell; every same-column candidate beats any
        // one-column-away candidate so repeated notes stack vertically before drifting sideways.
        for (int adx = 0; adx < w; adx++)
        {
            for (int sx = 0; sx < (adx == 0 ? 1 : 2); sx++)
            {
                int x = cx + (sx == 0 ? adx : -adx);
                if (x < 0 || x >= w) continue;
                for (int ady = 0; ady < h; ady++)
                {
                    for (int sy = 0; sy < (ady == 0 ? 1 : 2); sy++)
                    {
                        int y = cy + (sy == 0 ? ady : -ady);
                        if (y < 0 || y >= h) continue;
                        var gp = new Vector2Int(x, y);
                        if (IsHardBlocked(gp)) continue;
                        if (!IsReachable(gp)) { fallback ??= gp; continue; }
                        if (IsAvoidedBorder(gp)) { borderFallback ??= gp; continue; }
                        chosenCell = guidedLedger != null ? ApplyTrapTarget(gp) : ApplyTrapIntent(gp);
                        return true;
                    }
                }
            }
        }

        if (borderFallback.HasValue)
        {
            chosenCell = borderFallback.Value;
            return true;
        }

        // Trap-share nudge: move the musical cell to the nearest cell (within trapRadiusCells)
        // that is buried in dust (Want) or open (Avoid), keeping every placement rule above.
        // No match in range → the musical cell stands.
        Vector2Int ApplyTrapIntent(Vector2Int musical)
        {
            if (trapIntent == TrapIntent.None || dustGen == null) return musical;
            bool want = trapIntent == TrapIntent.Want;
            // Want = a cell the note can be sealed in (enclosed, padding included); Avoid = open.
            bool IsBuried(Vector2Int gp) => want ? Sealable(dustGen, gp) : dustGen.HasDustAt(gp) && !dustGen.IsBlockAt(gp);
            if (IsBuried(musical) == want) return musical;

            int r = Mathf.Max(1, trapRadiusCells);
            Vector2Int best = musical;
            int bestD2 = int.MaxValue;
            for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
            {
                int d2 = dx * dx + dy * dy;
                if (d2 == 0 || d2 > r * r || d2 >= bestD2) continue;
                var gp = new Vector2Int(musical.x + dx, musical.y + dy);
                if (gp.x < 0 || gp.x >= w || gp.y < 0 || gp.y >= h) continue;
                if (IsBuried(gp) != want) continue;
                if (IsHardBlocked(gp) || IsAvoidedBorder(gp) || !IsReachable(gp)) continue;
                best = gp;
                bestD2 = d2;
            }
            return best;
        }

        // Tier-guided (MotifProfile.trapDifficultyTier): within the same radius, move to the cell
        // whose extraction cost best matches what the motif's trap budget wants for this note,
        // keeping every placement rule above. Never an Inaccessible cell; nothing valid in range →
        // the musical cell stands. Scoring is shared with the editor report (TrapTargetPlacer).
        Vector2Int ApplyTrapTarget(Vector2Int musical)
        {
            if (dustGen == null) return musical;
            var table = TrapDifficultyTable.Instance;
            TrapTargetPlacer.Choose(musical, trapRadiusCells, w, h, guidedLedger.WantedCost(),
                guidedLedger.TargetPerNote, guidedLedger.MaxSingleCost,
                table.displacementWeight, table.fallbackTolerance,
                // Sealed (buried) only where the note can be enclosed; elsewhere what it settles into.
                gp => dustGen.TryMeasureLanding(gp, Sealable(dustGen, gp), out var s) ? s : ExtractionSample.None,
                gp => !IsHardBlocked(gp) && !IsAvoidedBorder(gp) && IsReachable(gp),
                out var chosen, out _, out bool fallback);
            LastGuidedFallback = fallback;
            return chosen;
        }

        // Nothing reachable anywhere: take the nearest open cell and open a ship-wide doorway
        // through the Cosmic Blocks to it.
        if (fallback.HasValue)
        {
            chosenCell = fallback.Value;
            dustGen?.OpenDoorwayTo(chosenCell);
            return true;
        }
        return false;
    }
}
