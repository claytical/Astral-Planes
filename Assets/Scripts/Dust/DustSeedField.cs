using System;
using System.Collections.Generic;
using UnityEngine;

// =========================================================================
//  DustSeedField — carve → seed → flower
//
//  A cell carved by a blooming source (VehiclePlow / CollectableBombBlast) regrows a few
//  seconds later with a flower bud that its role's Star can eat. Without a tell the hole just
//  sits empty, so nothing ties the carve to the food it makes. While such a cell waits to
//  regrow, it holds a small dim seed: a single diamond (the flower is two) in the role's colour,
//  darkened like latent dust so it never reads as ripe, growing over the regrow delay. When the
//  cell commits Solid the flower blooms in its place.
//
//  Owned by CosmicDustGenerator: Show() from RequestRegrowCellAt once every veto has passed;
//  a 5 Hz validity poll (generator predicate) drops seeds whose regrow was cancelled,
//  suspended, walled or superseded, so no cancel path needs its own hook. HideAll() on bridge
//  hard-stop and maze clear. Pooled SpriteRenderers, one Update loop, no per-seed coroutines.
// =========================================================================
public sealed class DustSeedField : MonoBehaviour
{
    [Tooltip("Seed diameter when it appears, in cells.")]
    [SerializeField] private float startSizeCells = 0.12f;
    [Tooltip("Seed diameter just before the cell regrows, in cells.")]
    [SerializeField] private float endSizeCells = 0.34f;
    [Range(0f, 1f)] [SerializeField] private float alpha = 0.7f;
    [SerializeField] private float spinDegreesPerSecond = 25f;
    [Tooltip("Gentle breathing on top of the growth, as a fraction of size.")]
    [Range(0f, 0.5f)] [SerializeField] private float breatheAmount = 0.08f;
    [SerializeField] private float breatheHz = 0.8f;
    [SerializeField] private float validateIntervalSeconds = 0.2f;

    private struct Seed
    {
        public SpriteRenderer sr;
        public float start;
        public float duration;
        public float phase;
    }

    private readonly Dictionary<Vector2Int, Seed> _live = new Dictionary<Vector2Int, Seed>();
    private readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
    private readonly List<Vector2Int> _scratch = new List<Vector2Int>(32);
    private Func<Vector2Int, bool> _isStillValid;
    private Func<Vector2Int, Vector3> _cellToWorld;
    private Func<float> _cellWorldSize;
    private float _nextValidate;

    private static Sprite s_diamondSprite;

    public int Count => _live.Count;

    public void Init(Func<Vector2Int, bool> isStillValid, Func<Vector2Int, Vector3> cellToWorld, Func<float> cellWorldSize)
    {
        _isStillValid = isStillValid;
        _cellToWorld = cellToWorld;
        _cellWorldSize = cellWorldSize;
    }

    /// <summary>Shows (or keeps) the seed at <paramref name="cell"/>. A re-request keeps its growth.</summary>
    public void Show(Vector2Int cell, Color color, float seconds)
    {
        if (_cellToWorld == null) return;
        color.a = alpha;
        if (_live.TryGetValue(cell, out var existing))
        {
            existing.sr.color = color;
            return;
        }

        var sr = _pool.Count > 0 ? _pool.Pop() : CreateRenderer();
        sr.gameObject.SetActive(true);
        sr.color = color;
        var p = _cellToWorld(cell);
        sr.transform.position = new Vector3(p.x, p.y, transform.position.z);
        sr.transform.localRotation = Quaternion.identity;
        sr.transform.localScale = Vector3.zero;
        if (CosmicDust.TryGetFlowerSorting(out int layerId, out int order))
        {
            sr.sortingLayerID = layerId;
            sr.sortingOrder = order - 1;
        }
        _live[cell] = new Seed
        {
            sr = sr,
            start = Time.time,
            duration = Mathf.Max(0.05f, seconds),
            phase = UnityEngine.Random.value * Mathf.PI * 2f,
        };
    }

    public void Hide(Vector2Int cell)
    {
        if (!_live.TryGetValue(cell, out var s)) return;
        _live.Remove(cell);
        Release(s.sr);
    }

    public void HideAll()
    {
        foreach (var kv in _live) Release(kv.Value.sr);
        _live.Clear();
    }

    private void Update()
    {
        if (_live.Count == 0) return;

        if (Time.time >= _nextValidate && _isStillValid != null)
        {
            _nextValidate = Time.time + validateIntervalSeconds;
            _scratch.Clear();
            foreach (var kv in _live)
                if (!_isStillValid(kv.Key)) _scratch.Add(kv.Key);
            for (int i = 0; i < _scratch.Count; i++) Hide(_scratch[i]);
            if (_live.Count == 0) return;
        }

        float cell = _cellWorldSize != null ? Mathf.Max(0.001f, _cellWorldSize()) : 1f;
        float now = Time.time;
        foreach (var kv in _live)
        {
            var s = kv.Value;
            float t = Mathf.Clamp01((now - s.start) / s.duration);
            float size = Mathf.Lerp(startSizeCells, endSizeCells, Mathf.SmoothStep(0f, 1f, t));
            size *= 1f + breatheAmount * Mathf.Sin(now * breatheHz * Mathf.PI * 2f + s.phase);
            float w = size * cell;
            var tr = s.sr.transform;
            tr.localScale = new Vector3(w, w, 1f);
            tr.localRotation = Quaternion.Euler(0f, 0f, (now - s.start) * spinDegreesPerSecond);
        }
    }

    private void OnDisable() => HideAll();

    private void Release(SpriteRenderer sr)
    {
        if (sr == null) return;
        sr.gameObject.SetActive(false);
        _pool.Push(sr);
    }

    private SpriteRenderer CreateRenderer()
    {
        var go = new GameObject("Seed");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetDiamondSprite();
        return sr;
    }

    // One world unit wide at scale 1 (pixelsPerUnit = texture size), soft-edged diamond.
    private static Sprite GetDiamondSprite()
    {
        if (s_diamondSprite != null) return s_diamondSprite;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        float half = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = (Mathf.Abs(x - half) + Mathf.Abs(y - half)) / half; // 0 centre → 1 edge
            float a = Mathf.Clamp01((1f - d) / 0.15f);
            px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        s_diamondSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return s_diamondSprite;
    }
}
