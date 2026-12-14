using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Record-vault layout: shape templates (offsets from the record's cell) and the placement search
/// that slides a template across the grid and scores spots. Pure: it reads only what the request
/// carries. CosmicDustGenerator.RecordDock builds, repairs, re-tints and explodes the vault it
/// picks. Moved out of CosmicDustGenerator.RecordDock (docs/audits/COMPLEXITY_AUDIT.md T3-2).
/// </summary>
public static class RecordVaultPlanner
{
    public sealed class VaultLayout
    {
        public Vector2Int Center;
        public int        Thickness;
        public readonly HashSet<Vector2Int> Interior = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> Walls    = new HashSet<Vector2Int>();
        public readonly List<Vector2Int>    Approach = new List<Vector2Int>(); // field-facing first
        public readonly HashSet<Vector2Int> All      = new HashSet<Vector2Int>();

        public void Clear()
        {
            Interior.Clear(); Walls.Clear(); Approach.Clear(); All.Clear();
        }
    }

    // ── Shape templates ──────────────────────────────────────────────────────
    // A vault's shape doesn't depend on where it goes, so it is built once as offsets from the
    // record's cell and then slid across the grid. The chamber is the shape; the shell is every
    // cell within `thickness` (Euclidean) of the chamber, plus every 8-neighbour of the chamber, so
    // no chamber cell ever touches the outside diagonally (a 1-cell round shell used to meet itself
    // only at corners there). The record itself always drifts in a round chamber of radius r
    // (GameFlowManager.DockRadiusWorld), which every shape contains.

    public sealed class VaultTemplate
    {
        public VaultShape Shape;
        public int Thickness;
        public readonly List<Vector2Int> Interior = new List<Vector2Int>();
        public readonly List<Vector2Int> Walls    = new List<Vector2Int>();
        public readonly List<Vector2Int> Approach = new List<Vector2Int>();
        public int MinX, MaxX, MinY, MaxY; // bounding box of Interior ∪ Walls
    }

    /// <summary>PatternAnchor scoring weights (each 0..1, normalised by their sum).</summary>
    public struct VaultAnchorPrefs
    {
        public float InteriorOpen;  // the chamber sits where the pattern left open space (a room)
        public float InteriorSolid; // the chamber is carved out of the pattern's rock
        public float WallsSolid;    // the shell lands on the pattern's own walls
        public float FarFromStar;   // out at the rim (outer ring of a Rings maze)
    }

    public static VaultAnchorPrefs AnchorPrefsFor(MazePatternType t) => t switch
    {
        MazePatternType.Tunnels          => new VaultAnchorPrefs { InteriorOpen = 1f, WallsSolid = 1f },
        MazePatternType.ClearBoxes       => new VaultAnchorPrefs { InteriorOpen = 1f, WallsSolid = 1f },
        MazePatternType.RingChokepoints  => new VaultAnchorPrefs { WallsSolid = 1f, FarFromStar = 0.5f },
        MazePatternType.DiagonalLanes    => new VaultAnchorPrefs { InteriorOpen = 1f, WallsSolid = 0.25f },
        MazePatternType.CellularAutomata => new VaultAnchorPrefs { InteriorSolid = 1f, WallsSolid = 1f },
        _                                => new VaultAnchorPrefs { InteriorOpen = 0.5f, WallsSolid = 0.5f },
    };

    // The template for this maze's vault shape.
    public static VaultTemplate BuildVaultTemplate(MazePatternConfig p, int r, int thickness, out VaultAnchorPrefs prefs)
    {
        var type = p != null ? p.patternType : MazePatternType.FullFill;
        prefs = AnchorPrefsFor(type);
        var shape = p != null && p.recordVault != null ? p.recordVault.ResolveShape(type) : VaultShape.Ring;
        return BuildVaultTemplateFor(p, shape, r, thickness);
    }

    public static VaultTemplate BuildVaultTemplateFor(MazePatternConfig p, VaultShape shape, int r, int thickness)
    {
        var vp = p != null ? p.recordVault : null;
        var t  = new VaultTemplate { Shape = shape == VaultShape.Auto ? VaultShape.Ring : shape, Thickness = thickness };
        r = Mathf.Max(1, r);

        // Chamber test per shape, as offsets (dx, dy) from the record's cell; `ext` bounds the search.
        System.Func<int, int, bool> inChamber;
        int ext;
        switch (t.Shape)
        {
            case VaultShape.Box:
            {
                // Same outline as the maze's clearings, same aspect (never narrower than the record).
                var cb = p != null ? p.clearBoxes : null;
                float aspect = cb != null ? cb.clearBoxWidth / (float)Mathf.Max(1, cb.clearBoxHeight) : 1f;
                int rx = Mathf.RoundToInt(r * Mathf.Clamp(aspect, 1f, 1.6f));
                int ry = Mathf.RoundToInt(r * Mathf.Clamp(1f / Mathf.Max(0.01f, aspect), 1f, 1.6f));
                var outline = cb != null ? cb.shape : ClearBoxShape.Rectangle;
                int arm = Mathf.CeilToInt(r * 0.5f);
                inChamber = (dx, dy) =>
                {
                    float u = Mathf.Abs(dx) / (rx + 0.5f), v = Mathf.Abs(dy) / (ry + 0.5f);
                    bool core = u * u + v * v <= 1f; // the record's round room is always inside
                    return core || outline switch
                    {
                        ClearBoxShape.Ellipse => false,
                        ClearBoxShape.Diamond => u + v <= 1.15f,
                        // A square room with stubby arms (the pattern's thin cross is too small for the record).
                        ClearBoxShape.Plus    => (Mathf.Abs(dx) <= rx && Mathf.Abs(dy) <= ry)
                                                 || (Mathf.Abs(dx) <= arm && Mathf.Abs(dy) <= ry + arm)
                                                 || (Mathf.Abs(dy) <= arm && Mathf.Abs(dx) <= rx + arm),
                        _                     => Mathf.Abs(dx) <= rx && Mathf.Abs(dy) <= ry,
                    };
                };
                ext = Mathf.Max(rx, ry) + arm + 1;
                break;
            }
            case VaultShape.RoomCell:
                inChamber = (dx, dy) => Mathf.Abs(dx) <= r && Mathf.Abs(dy) <= r;
                ext = r + 1;
                break;
            case VaultShape.Capsule:
            {
                // Long axis along the lanes: lanes are lines of constant slopeX*x + slopeY*y.
                var dl = p != null ? p.diagonalLanes : null;
                Vector2 axis = dl != null ? new Vector2(dl.slopeY, -dl.slopeX) : Vector2.right;
                if (axis.sqrMagnitude < 0.0001f) axis = Vector2.right;
                axis.Normalize();
                float half = r * Mathf.Max(0f, (vp != null ? vp.capsuleLength : 1.8f) - 1f);
                inChamber = (dx, dy) =>
                {
                    var q = new Vector2(dx, dy);
                    float along = Mathf.Clamp(Vector2.Dot(q, axis), -half, half);
                    return (q - axis * along).sqrMagnitude <= (r + 0.25f) * (r + 0.25f);
                };
                ext = Mathf.CeilToInt(r + half) + 1;
                break;
            }
            case VaultShape.Geode:
            {
                // Radius wobbles with angle (a few random harmonics) but never dips under r.
                float rough = vp != null ? vp.geodeRoughness01 : 0.45f;
                var amp = new float[3]; var phase = new float[3];
                for (int i = 0; i < 3; i++) { amp[i] = UnityEngine.Random.Range(0.3f, 1f); phase[i] = UnityEngine.Random.Range(0f, Mathf.PI * 2f); }
                float ampSum = amp[0] + amp[1] + amp[2];
                inChamber = (dx, dy) =>
                {
                    float a = Mathf.Atan2(dy, dx), n = 0f;
                    for (int i = 0; i < 3; i++) n += amp[i] * Mathf.Sin((i + 2) * a + phase[i]);
                    float rr = r * (1f + rough * 0.5f * (1f + n / ampSum)); // r .. r*(1+rough)
                    return dx * dx + dy * dy <= rr * rr + 0.25f;
                };
                ext = Mathf.CeilToInt(r * (1f + rough)) + 1;
                break;
            }
            default: // Ring
                inChamber = (dx, dy) => dx * dx + dy * dy <= r * r;
                ext = r;
                break;
        }

        var interior = new HashSet<Vector2Int>();
        for (int dy = -ext; dy <= ext; dy++)
        for (int dx = -ext; dx <= ext; dx++)
            if (inChamber(dx, dy)) interior.Add(new Vector2Int(dx, dy));
        t.Interior.AddRange(interior);

        var walls = new HashSet<Vector2Int>();
        if (thickness > 0)
        {
            int outer = ext + thickness + 1;
            float tSq = thickness * thickness + 0.01f;
            for (int dy = -outer; dy <= outer; dy++)
            for (int dx = -outer; dx <= outer; dx++)
            {
                var c = new Vector2Int(dx, dy);
                if (interior.Contains(c)) continue;
                foreach (var i in interior)
                    if ((c - i).sqrMagnitude <= tSq) { walls.Add(c); break; }
            }
            // Close diagonal joints: no chamber cell may touch the outside, even at a corner.
            foreach (var i in interior)
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var n = new Vector2Int(i.x + dx, i.y + dy);
                    if (!interior.Contains(n)) walls.Add(n);
                }
            t.Walls.AddRange(walls);

            // Just outside the shell (8-neighbours of the shell).
            var approach = new HashSet<Vector2Int>();
            foreach (var c in walls)
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var n = new Vector2Int(c.x + dx, c.y + dy);
                    if (!walls.Contains(n) && !interior.Contains(n)) approach.Add(n);
                }
            t.Approach.AddRange(approach);
        }

        t.MinX = t.MinY = int.MaxValue; t.MaxX = t.MaxY = int.MinValue;
        foreach (var c in t.Interior) Grow(t, c);
        foreach (var c in t.Walls) Grow(t, c);
        return t;

        static void Grow(VaultTemplate tt, Vector2Int c)
        {
            if (c.x < tt.MinX) tt.MinX = c.x; if (c.x > tt.MaxX) tt.MaxX = c.x;
            if (c.y < tt.MinY) tt.MinY = c.y; if (c.y > tt.MaxY) tt.MaxY = c.y;
        }
    }

    // Lays the template out at `center` (approach clipped to the grid). False if any chamber or
    // shell cell falls outside the visible field.
    public static bool PlaceVaultTemplate(VaultTemplate t, Vector2Int center, RectInt visible, int w, int h, VaultLayout k)
    {
        k.Clear();
        if (center.x + t.MinX < visible.xMin || center.x + t.MaxX > visible.xMax ||
            center.y + t.MinY < visible.yMin || center.y + t.MaxY > visible.yMax)
            return false;
        k.Center = center; k.Thickness = t.Thickness;
        foreach (var o in t.Interior) k.Interior.Add(center + o);
        foreach (var o in t.Walls)    k.Walls.Add(center + o);
        var fieldCentre = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
        foreach (var o in t.Approach)
        {
            var c = center + o;
            if ((uint)c.x < (uint)w && (uint)c.y < (uint)h) k.Approach.Add(c);
        }
        // Nearest the field's centre first.
        k.Approach.Sort((a, b) => ((Vector2)a - fieldCentre).sqrMagnitude.CompareTo(((Vector2)b - fieldCentre).sqrMagnitude));
        k.All.UnionWith(k.Interior);
        k.All.UnionWith(k.Walls);
        return true;
    }

    public sealed class VaultPickRequest
    {
        // Grid and live-field inputs (filled by CosmicDustGenerator.NewVaultPickRequest).
        public int Width, Height;
        public RectInt Visible;                        // on-screen cell bounds
        public System.Func<Vector2Int, bool> IsOccupied; // existing walls / claimed keep-clear cells
        public DustReachability Reach;                 // read when HaveReach
        public VaultTemplate Template;
        public int MinShipDist;
        // Shell-to-visible-edge gaps between 1 and MinEdgeGap−1 cells are refused: a strip that thin
        // is a dead zone no ship fits into (notes / Stars stranded there). 0 = rule off.
        public int MinEdgeGap;
        public bool EdgeGapRelaxed; // out: no spot met the rule, so it was dropped
        public List<Vector2Int> ShipCells;
        public bool HaveReach;
        public VaultPlacement Mode;
        public HashSet<Vector2Int> Avoid;
        public HashSet<Vector2Int> PatternSolid; // PatternAnchor only
        public VaultAnchorPrefs Prefs;
        public Vector2Int StarCell;
        // Out:
        public bool  UsedFallback;
        public float BestScore;
    }

    // The requested placement, then (relaxed) fallbacks: ship distance dropped, then edge
    // placement, then anywhere.
    public static bool TryPickVaultWithFallbacks(VaultPickRequest req, VaultLayout best)
    {
        int minShip = req.MinShipDist;
        var mode = req.Mode == VaultPlacement.Auto ? VaultPlacement.Edge : req.Mode;
        req.EdgeGapRelaxed = false;
        if (TryPickVault(req, mode, minShip, best)) return true;
        req.UsedFallback = true;
        if (TryPickVault(req, mode, 0, best)) return true;
        if (mode != VaultPlacement.Edge && TryPickVault(req, VaultPlacement.Edge, 0, best)) return true;
        if (TryPickVault(req, VaultPlacement.Interior, 0, best, anywhere: true)) return true;
        // Last resort: drop the edge-gap rule rather than fail to place the vault (note landing
        // still refuses cells no ship can reach, so a thin strip can't strand a note).
        if (req.MinEdgeGap <= 1) return false;
        int gap = req.MinEdgeGap;
        req.MinEdgeGap = 0;
        bool ok = TryPickVault(req, VaultPlacement.Interior, 0, best, anywhere: true);
        req.MinEdgeGap = gap;
        req.EdgeGapRelaxed = ok;
        return ok;
    }

    // True when the shell would leave a strip between itself and a visible edge that is open but
    // thinner than a ship (1..MinEdgeGap−1 cells). Touching the edge (gap 0) is fine.
    private static bool LeavesThinEdgeStrip(VaultTemplate t, Vector2Int c, RectInt vis, int minGap)
    {
        if (minGap <= 1) return false;
        int left   = c.x + t.MinX - vis.xMin;
        int right  = vis.xMax - (c.x + t.MaxX);
        int bottom = c.y + t.MinY - vis.yMin;
        int top    = vis.yMax - (c.y + t.MaxY);
        return Thin(left) || Thin(right) || Thin(bottom) || Thin(top);
        bool Thin(int g) => g > 0 && g < minGap;
    }

    // Picks a random qualifying spot for the template.
    //  Edge: the shell touches the top, left or right edge of the visible field (never the
    //        bottom: the motif maze's porous border doesn't wall the bottom row, so a vault there
    //        isn't fused to anything — docs/audits/MAZE_VAULT_AUDIT.md B2).
    //  Interior: clear of every edge (anywhere: no edge rule at all).
    //  PatternAnchor: every spot is scored against the pattern; a random pick among the best.
    private static bool TryPickVault(VaultPickRequest req, VaultPlacement mode, int minShipDist, VaultLayout best,
                              bool anywhere = false)
    {
        var t = req.Template;
        int w = req.Width, h = req.Height;
        var vis = req.Visible;
        int minShipDistSq = minShipDist * minShipDist;
        var k = new VaultLayout();
        var candidates = new List<Vector2Int>();
        var scores = new List<float>();
        float maxDim = Mathf.Max(1f, new Vector2(w, h).magnitude * 0.5f);

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var gp = new Vector2Int(x, y);

            if (!anywhere)
            {
                bool touchesEdge = x + t.MinX == vis.xMin || x + t.MaxX == vis.xMax || y + t.MaxY == vis.yMax;
                if (mode == VaultPlacement.Edge && !touchesEdge) continue;
                if (mode == VaultPlacement.Interior && touchesEdge) continue;
            }

            bool nearShip = false;
            foreach (var s in req.ShipCells)
                if ((s - gp).sqrMagnitude < minShipDistSq) { nearShip = true; break; }
            if (nearShip) continue;

            if (LeavesThinEdgeStrip(t, gp, vis, req.MinEdgeGap)) continue;
            if (!PlaceVaultTemplate(t, gp, vis, w, h, k)) continue;

            // Not on top of other walls, claims (corridors, star pocket), or a ship.
            bool blocked = false;
            foreach (var c in k.All)
                if (req.IsOccupied(c) || (req.Avoid != null && req.Avoid.Contains(c)))
                { blocked = true; break; }
            foreach (var s in req.ShipCells)
            {
                if (blocked) break;
                for (int dy = -1; dy <= 1 && !blocked; dy++)
                for (int dx = -1; dx <= 1 && !blocked; dx++)
                    if (k.All.Contains(s + new Vector2Int(dx, dy))) blocked = true;
            }
            if (blocked) continue;

            // A ship has to be able to reach the vault's outside (or the record, with no shell).
            if (req.HaveReach)
            {
                bool reachable = false;
                if (k.Approach.Count > 0) { foreach (var c in k.Approach) if (req.Reach.IsReachableNear(c)) { reachable = true; break; } }
                else reachable = req.Reach.IsReachableNear(gp);
                if (!reachable) continue;
            }

            candidates.Add(gp);
            scores.Add(mode == VaultPlacement.PatternAnchor && req.PatternSolid != null
                ? ScoreVaultAnchor(k, req, maxDim) : 0f);
        }

        if (candidates.Count == 0) return false;

        // Random among the near-best (PatternAnchor), or among all (other modes: scores are all 0).
        float top = float.NegativeInfinity;
        foreach (var s in scores) top = Mathf.Max(top, s);
        var pool = new List<Vector2Int>();
        for (int i = 0; i < candidates.Count; i++) if (scores[i] >= top - 0.08f) pool.Add(candidates[i]);
        var pick = pool[UnityEngine.Random.Range(0, pool.Count)];
        req.BestScore = top;
        return PlaceVaultTemplate(t, pick, vis, w, h, best);
    }

    // 0..1: how well the vault at this spot agrees with the pattern (see VaultAnchorPrefs).
    private static float ScoreVaultAnchor(VaultLayout k, VaultPickRequest req, float maxDim)
    {
        var p = req.Prefs;
        var solid = req.PatternSolid;
        int inSolid = 0, wallSolid = 0;
        foreach (var c in k.Interior) if (solid.Contains(c)) inSolid++;
        foreach (var c in k.Walls)    if (solid.Contains(c)) wallSolid++;
        float inSolid01   = k.Interior.Count > 0 ? inSolid / (float)k.Interior.Count : 0f;
        float wallSolid01 = k.Walls.Count > 0 ? wallSolid / (float)k.Walls.Count : 0f;
        float far01       = Mathf.Clamp01((k.Center - req.StarCell).magnitude / maxDim);

        float sum = p.InteriorOpen + p.InteriorSolid + p.WallsSolid + p.FarFromStar;
        if (sum <= 0f) return 0f;
        return (p.InteriorOpen * (1f - inSolid01) + p.InteriorSolid * inSolid01 +
                p.WallsSolid * wallSolid01 + p.FarFromStar * far01) / sum;
    }
}
