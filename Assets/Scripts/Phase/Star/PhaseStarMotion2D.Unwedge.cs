using System.Collections.Generic;
using UnityEngine;

// ── Sealed-in escape (STAR_NODE_MOTION_AUDIT S14; playtest 12-12) ────────────────────────
// A Star boxed into a pocket no ship can reach (a dust trap's enclosure, a gap it turned solid
// in, a one-cell strip between a trap and the grid edge) locks its role out for the motif.
// After swim.sealedEscapeSeconds sealed in, it picks the nearest roomy, trap-free open cell and
// swims there through the dust, reusing the entrance (kinematic swim, solid again only inside
// the target's pocket). It moves visibly; it never teleports.
//
// 12-12: runs in every non-parked state (an armed Star waiting to be poked used to be skipped),
// "sealed" is measured in ship footprints rather than cells, and the target must have ship room.
// With no roomy target it falls back to smaller ones instead of staying put.
public sealed partial class PhaseStarMotion2D
{
    private const float kSealedCheckSeconds = 0.5f;
    private const float kEscapeStarClearCells = 3f;

    private float _sealedCheckTimer;
    private float _sealedFor;

    private readonly Queue<Vector2Int> _escapeQueue = new(128);
    private readonly HashSet<Vector2Int> _escapeSeen = new();
    private readonly HashSet<Vector2Int> _ownPocket = new();
    private readonly HashSet<Vector2Int> _pocketScratch = new();
    private readonly Dictionary<Vector2Int, bool> _roomyMemo = new();
    private System.Func<Vector2Int, bool> _cellInsideFrame;
    private int _footprintN = 2;

    // Escape swim on a Star that isn't a dormant ghost (armed / waiting for a poke): FixedUpdate
    // must not cancel it the way it cancels an entrance once ghost mode ends.
    private bool _escaping;

    private void TickSealedEscape(float dt)
    {
        if (_entering || _parked || _star == null || swim.sealedEscapeSeconds <= 0f)
        {
            _sealedFor = 0f;
            return;
        }

        _sealedCheckTimer -= dt;
        if (_sealedCheckTimer > 0f) return;
        _sealedCheckTimer = kSealedCheckSeconds;

        var drum = GameRefs.Drums;
        if (drum == null) return;
        var gen = GameRefs.Dust;
        _footprintN = gen != null ? Mathf.Max(1, gen.ComputeShipFootprintCells()) : 2;
        _cellInsideFrame ??= c => IsCellInsideFrame(c);

        Vector2Int cell = drum.WorldToGridPosition(_rb.position);
        int cap = Mathf.Max(1, swim.sealedPocketMaxCells + 1);
        int room = DustOpenPocket.MeasureFootprint(drum, cell, _footprintN, cap, _cellInsideFrame, _ownPocket);
        if (room >= cap)
        {
            _sealedFor = 0f;
            return;
        }
        // The Star's own open cells (a strip too thin for a ship still counts as "its" pocket):
        // the escape target must lie outside them.
        if (_ownPocket.Count == 0) DustOpenPocket.Measure(drum, cell, 64, _ownPocket);

        _sealedFor += kSealedCheckSeconds;
        if (_sealedFor < swim.sealedEscapeSeconds) return;
        _sealedFor = 0f;

        int minRoom = Mathf.Max(1, swim.minSpawnOpenCells);
        bool found = TryFindEscapeCell(drum, cell, minRoom, true, out Vector2Int target);
        string how = "roomy";
        // Fallbacks: never leave a Star where no ship can reach it.
        if (!found) { found = TryFindEscapeCell(drum, cell, Mathf.Max(1, cap), true, out target); how = "fallback(small)"; }
        if (!found) { found = TryFindEscapeCell(drum, cell, 1, false, out target); how = "fallback(any)"; }
        Debug.Log($"[STAR:SEALED] role={_star.AttunedRole} cell={cell} shipRoom={room} n={_footprintN} " +
                  $"zap={_star.RequiredZapCount - _star.RemainingZapCount}/{_star.RequiredZapCount} " +
                  $"state={_star.CurrentStateForDiagnostics} ghost={GhostWanted} → " +
                  (found ? $"escape to {target} ({how})" : "no open cell with ship room; staying"), this);
        if (!found) return;
        bool armed = !GhostWanted;
        BeginEntrance(drum.GridToWorldPosition(target), requestGhost: !armed);
        _escaping = armed;
    }

    private bool IsCellInsideFrame(Vector2Int c)
    {
        var drum = GameRefs.Drums;
        if (drum == null) return true;
        Vector2 world = drum.GridToWorldPosition(c);
        var min = (Vector2)GameplayFrame.ViewportToWorld(Vector2.zero) + Vector2.one * bounds.screenPadding;
        var max = (Vector2)GameplayFrame.ViewportToWorld(Vector2.one) - Vector2.one * bounds.screenPadding;
        return world.x >= min.x && world.y >= min.y && world.x <= max.x && world.y <= max.y;
    }

    // Nearest cell (grid steps, through anything) that is open, spawn-available, outside the
    // Star's own pocket, not a trap cell, inside the frame, clear of other Stars (when
    // keepStarClear), and in an open pocket with room for at least minRoom ship positions.
    private bool TryFindEscapeCell(DrumTrack drum, Vector2Int from, int minRoom, bool keepStarClear, out Vector2Int target)
    {
        target = from;
        int w = drum.GetSpawnGridWidth();
        int h = drum.GetSpawnGridHeight();
        if (w <= 0 || h <= 0) return false;
        var gen = GameRefs.Dust;
        minRoom = Mathf.Max(1, minRoom);
        float cellWorld = SwimCellWorld();
        float starClear = keepStarClear ? kEscapeStarClearCells * cellWorld : 0f;

        _escapeQueue.Clear();
        _escapeSeen.Clear();
        _roomyMemo.Clear();
        var start = new Vector2Int(Mathf.Clamp(from.x, 0, w - 1), Mathf.Clamp(from.y, 0, h - 1));
        _escapeSeen.Add(start);
        _escapeQueue.Enqueue(start);
        bool ok = false;
        while (_escapeQueue.Count > 0)
        {
            var c = _escapeQueue.Dequeue();
            if (IsEscapeCandidate(drum, gen, c, minRoom, starClear))
            {
                target = c;
                ok = true;
                break;
            }
            foreach (var d in DustGridMath.Dirs4)
            {
                var nb = c + d;
                if (nb.x < 0 || nb.y < 0 || nb.x >= w || nb.y >= h) continue;
                if (_escapeSeen.Add(nb)) _escapeQueue.Enqueue(nb);
            }
        }
        _escapeQueue.Clear();
        _escapeSeen.Clear();
        _roomyMemo.Clear();
        return ok;
    }

    private bool IsEscapeCandidate(DrumTrack drum, CosmicDustGenerator gen, Vector2Int c, int minRoom, float starClear)
    {
        if (_ownPocket.Contains(c)) return false;
        if (drum.HasDustAt(c) || !drum.IsSpawnCellAvailable(c.x, c.y)) return false;
        if (gen != null && gen.IsTrapCell(c)) return false;
        Vector2 world = drum.GridToWorldPosition(c);
        if (!IsOpenInsideFrame(world)) return false;

        foreach (var other in PhaseStar.Live)
        {
            if (other == null || other == _star) continue;
            if (((Vector2)other.transform.position - world).sqrMagnitude < starClear * starClear) return false;
        }

        if (_roomyMemo.TryGetValue(c, out bool roomy)) return roomy;
        int size = DustOpenPocket.MeasureFootprint(drum, c, _footprintN, minRoom, _cellInsideFrame, _pocketScratch);
        roomy = size >= minRoom;
        if (roomy) foreach (var p in _pocketScratch) _roomyMemo[p] = true; // same pocket, same answer
        else _roomyMemo[c] = false;
        return roomy;
    }
}
