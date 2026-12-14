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
//
//  Stalled seeds: once the regrow delay is over, a cell can still be held empty by a regrow veto
//  (keep-clear pocket/claim, note, spawn grid, vault, Star or ship on it). Then no flower is
//  coming, so the seed wilts (shrinks, greys, fades, stops turning) after a short grace, and
//  recovers if the veto lifts. A seed stalled past stuckLogSeconds logs [DUST:SEED] once with the
//  veto reason (VerboseLogging), and again when it finally unsticks.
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

    [Header("Stalled (regrow vetoed after the delay)")]
    [Tooltip("Seconds a seed must stay vetoed before it starts to wilt, so a ship skimming past doesn't flicker it.")]
    [SerializeField] private float wiltGraceSeconds = 0.6f;
    [Tooltip("Seconds to ease fully into (or out of) the wilted look.")]
    [SerializeField] private float wiltEaseSeconds = 0.8f;
    [Tooltip("Size multiplier when fully wilted.")]
    [Range(0f, 1f)] [SerializeField] private float wiltedScale = 0.55f;
    [Tooltip("Alpha multiplier when fully wilted.")]
    [Range(0f, 1f)] [SerializeField] private float wiltedAlphaMul = 0.35f;
    [Tooltip("How far the wilted seed drains to grey (0 = keeps its colour).")]
    [Range(0f, 1f)] [SerializeField] private float wiltedDesaturate01 = 0.8f;
    [Tooltip("Stalled this long → one [DUST:SEED] log with the veto reason (always on).")]
    [SerializeField] private float stuckLogSeconds = 3f;

    // Class, not struct: Update writes wilt state back while iterating the dictionary.
    private sealed class Seed
    {
        public SpriteRenderer sr;
        public Color color;
        public float start;
        public float duration;
        public float phase;
        public float spinAngle;
        public float wilt01;
        public float stalledSince = -1f; // -1 = not stalled
        public string stallReason;
        public bool stuckLogged;
    }

    private readonly Dictionary<Vector2Int, Seed> _live = new Dictionary<Vector2Int, Seed>();
    private readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
    private readonly List<Vector2Int> _scratch = new List<Vector2Int>(32);
    private Func<Vector2Int, bool> _isStillValid;
    private Func<Vector2Int, string> _stallReason;
    private Func<Vector2Int, Vector3> _cellToWorld;
    private Func<float> _cellWorldSize;
    private float _nextValidate;

    private static Sprite s_diamondSprite;

    public int Count => _live.Count;

    /// <param name="stallReason">Why the cell can't regrow right now, or null if nothing vetoes it.</param>
    public void Init(Func<Vector2Int, bool> isStillValid, Func<Vector2Int, string> stallReason,
                     Func<Vector2Int, Vector3> cellToWorld, Func<float> cellWorldSize)
    {
        _isStillValid = isStillValid;
        _stallReason = stallReason;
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
            existing.color = color;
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
            color = color,
            start = Time.time,
            duration = Mathf.Max(0.05f, seconds),
            phase = UnityEngine.Random.value * Mathf.PI * 2f,
        };
    }

    public void Hide(Vector2Int cell)
    {
        if (!_live.TryGetValue(cell, out var s)) return;
        _live.Remove(cell);
        LogUnstuck(cell, s, "seed dropped");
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
            PollStalls(Time.time);
        }

        float cell = _cellWorldSize != null ? Mathf.Max(0.001f, _cellWorldSize()) : 1f;
        float now = Time.time;
        float dt = Time.deltaTime;
        float easeRate = 1f / Mathf.Max(0.01f, wiltEaseSeconds);
        foreach (var kv in _live)
        {
            var s = kv.Value;

            bool wilting = s.stalledSince >= 0f && now - s.stalledSince >= wiltGraceSeconds;
            s.wilt01 = Mathf.MoveTowards(s.wilt01, wilting ? 1f : 0f, easeRate * dt);
            float w01 = Mathf.SmoothStep(0f, 1f, s.wilt01);

            float t = Mathf.Clamp01((now - s.start) / s.duration);
            float size = Mathf.Lerp(startSizeCells, endSizeCells, Mathf.SmoothStep(0f, 1f, t));
            // A wilted seed stops breathing too: it reads as dormant, not alive-and-waiting.
            size *= 1f + breatheAmount * (1f - w01) * Mathf.Sin(now * breatheHz * Mathf.PI * 2f + s.phase);
            size *= Mathf.Lerp(1f, wiltedScale, w01);
            float w = size * cell;
            var tr = s.sr.transform;
            tr.localScale = new Vector3(w, w, 1f);
            // Spin slows to a stop as it wilts (accumulated, so recovering doesn't snap the angle).
            s.spinAngle += spinDegreesPerSecond * (1f - w01) * dt;
            tr.localRotation = Quaternion.Euler(0f, 0f, s.spinAngle);

            Color c = s.color;
            float grey = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            c = Color.Lerp(c, new Color(grey, grey, grey, c.a), wiltedDesaturate01 * w01);
            c.a = s.color.a * Mathf.Lerp(1f, wiltedAlphaMul, w01);
            s.sr.color = c;
        }
    }

    // Stall check runs on the validity cadence (5 Hz), and only for seeds whose regrow delay is
    // over -- before that the regrow isn't even checking its vetoes yet.
    private void PollStalls(float now)
    {
        if (_stallReason == null) return;
        foreach (var kv in _live)
        {
            var s = kv.Value;
            string reason = now - s.start >= s.duration ? _stallReason(kv.Key) : null;
            if (reason == null)
            {
                if (s.stalledSince >= 0f) LogUnstuck(kv.Key, s, "regrowing");
                s.stalledSince = -1f;
                s.stallReason = null;
                s.stuckLogged = false;
                continue;
            }

            if (s.stalledSince < 0f) s.stalledSince = now;
            bool reasonChanged = s.stuckLogged && reason != s.stallReason;
            s.stallReason = reason;
            if ((!s.stuckLogged && now - s.stalledSince >= stuckLogSeconds) || reasonChanged)
            {
                s.stuckLogged = true;
                // Always on (one line per stalled seed): a bud that never blooms is the main
                // "carved but nothing to zap" symptom, and the veto reason names the cause.
                Debug.Log($"[DUST:SEED] stuck cell={kv.Key} for {now - s.stalledSince:0.0}s " +
                              $"(delay {s.duration:0.0}s over) veto={reason}");
            }
        }
    }

    private static void LogUnstuck(Vector2Int cell, Seed s, string how)
    {
        if (!s.stuckLogged) return;
        Debug.Log($"[DUST:SEED] unstuck cell={cell} after {Time.time - s.stalledSince:0.0}s ({how}; was {s.stallReason})");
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
