using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds a child GameObject with a LineRenderer set up the way every runtime line in the game
/// wants: shadows off, no shadow receiving, the given space/material/sorting. Callers set the
/// rest (width, colour, corner/cap vertices, points).
/// </summary>
public static class LineRendererFactory
{
    public static LineRenderer Create(Transform parent, string name, bool useWorldSpace,
                                      Material sharedMaterial = null, int? sortingOrder = null,
                                      bool worldPositionStays = false)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, worldPositionStays);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace     = useWorldSpace;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows    = false;
        if (sharedMaterial != null) lr.sharedMaterial = sharedMaterial;
        if (sortingOrder.HasValue) lr.sortingOrder = sortingOrder.Value;
        return lr;
    }
}
