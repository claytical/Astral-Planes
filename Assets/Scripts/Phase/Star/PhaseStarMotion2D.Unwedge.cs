using System.Collections.Generic;
using UnityEngine;

// ── Sealed-in escape (STAR_NODE_MOTION_AUDIT S14) ─────────────────────────────────────────
// A charging Star boxed into a tiny open pocket (a dust trap's enclosure, a gap it turned solid
// in) can't swim, and before this the only way out was dragging it in the editor. After
// swim.sealedEscapeSeconds sealed in, it picks the nearest roomy, trap-free open cell and swims
// there through the dust, reusing the entrance (kinematic ghost swim, solid again only inside
// the target's pocket). It moves visibly; it never teleports.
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
        Vector2Int cell = drum.WorldToGridPosition(_rb.position);
        int cap = Mathf.Max(1, swim.sealedPocketMaxCells + 1);
        int pocket = DustOpenPocket.Measure(drum, cell, cap, _ownPocket);
        if (pocket >= cap)
        {
            _sealedFor = 0f;
            return;
        }

        _sealedFor += kSealedCheckSeconds;
        if (_sealedFor < swim.sealedEscapeSeconds) return;
        _sealedFor = 0f;

        bool found = TryFindEscapeCell(drum, cell, out Vector2Int target);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[STAR:SEALED] role={_star.AttunedRole} cell={cell} pocket={pocket} " +
                  $"zap={_star.RequiredZapCount - _star.RemainingZapCount}/{_star.RequiredZapCount} " +
                  $"state={_star.CurrentStateForDiagnostics} → " +
                  (found ? $"escape to {target}" : "no roomy open cell; staying"), this);
        if (found) BeginEntrance(drum.GridToWorldPosition(target));
    }

    // Nearest cell (grid steps, through anything) that is open, spawn-available, outside the
    // Star's own pocket, not a trap cell, inside the frame, clear of other Stars, and in an open
    // pocket of at least minSpawnOpenCells.
    private bool TryFindEscapeCell(DrumTrack drum, Vector2Int from, out Vector2Int target)
    {
        target = from;
        int w = drum.GetSpawnGridWidth();
        int h = drum.GetSpawnGridHeight();
        if (w <= 0 || h <= 0) return false;
        var gen = GameRefs.Dust;
        int minRoom = Mathf.Max(1, swim.minSpawnOpenCells);
        float cellWorld = SwimCellWorld();
        float starClear = kEscapeStarClearCells * cellWorld;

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
        int size = DustOpenPocket.Measure(drum, c, minRoom, _pocketScratch);
        roomy = size >= minRoom;
        foreach (var p in _pocketScratch) _roomyMemo[p] = roomy; // same pocket, same answer
        return roomy;
    }
}
