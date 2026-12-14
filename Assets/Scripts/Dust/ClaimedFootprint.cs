using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One owner's set of claimed cells in DustClaimManager (a vehicle's keep-clear pocket, the
/// PhaseStar's pocket, the travel corridors), replaced as a whole. <see cref="Set"/> diffs the
/// next set against the current one: claims are dropped for cells that left and added for cells
/// that arrived, and the caller gets both lists (to request regrow, force-clear, etc.). Replaces
/// CosmicDustExclusionMap (whose per-cell refcounts were never read) and the corridor's own
/// copy of the same diff (docs/audits/COMPLEXITY_AUDIT.md T3-6). DustClaimManager stays the one store that
/// answers "is this cell reserved?".
/// </summary>
public sealed class ClaimedFootprint
{
    private readonly string _owner;
    private readonly DustClaimType _type;
    private readonly HashSet<Vector2Int> _cells = new HashSet<Vector2Int>();

    public ClaimedFootprint(string owner, DustClaimType type)
    {
        _owner = owner;
        _type = type;
    }

    public IReadOnlyCollection<Vector2Int> Cells => _cells;
    public bool Contains(Vector2Int cell) => _cells.Contains(cell);

    /// <param name="next">The new footprint (null = empty).</param>
    /// <param name="claims">Claim store; null updates only the bookkeeping.</param>
    /// <param name="released">Filled with cells that left (may be null).</param>
    /// <param name="claimed">Filled with cells that arrived (may be null).</param>
    /// <param name="reclaimAll">Re-claim every cell in <paramref name="next"/>, not just new ones.</param>
    public void Set(HashSet<Vector2Int> next, DustClaimManager claims,
                    List<Vector2Int> released, List<Vector2Int> claimed, bool reclaimAll = false)
    {
        released?.Clear();
        claimed?.Clear();

        foreach (var cell in _cells)
        {
            if (next != null && next.Contains(cell)) continue;
            claims?.ReleaseCell(_owner, cell, _type);
            released?.Add(cell);
        }

        if (next != null)
        {
            foreach (var cell in next)
            {
                bool isNew = !_cells.Contains(cell);
                if (isNew) claimed?.Add(cell);
                if (isNew || reclaimAll) claims?.ClaimCell(_owner, cell, _type, seconds: -1f, refresh: true);
            }
        }

        _cells.Clear();
        if (next != null) _cells.UnionWith(next);
    }

    /// <summary>Drops the whole footprint; <paramref name="released"/> gets every cell it held.</summary>
    public void Release(DustClaimManager claims, List<Vector2Int> released) => Set(null, claims, released, null);
}
