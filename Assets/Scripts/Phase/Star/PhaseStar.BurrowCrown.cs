using System.Collections.Generic;
using UnityEngine;

// Burrower tell, part 1 of 3 (PhaseStarLookConfig → "Legibility: Burrower"): a drill crown of
// thin shards ringing a Star that digs through dust. Shown from spawn in both phases (a charging
// Star can be a bare tendril tangle with no diamonds yet), in the body colour, spinning faster
// while it actually carves. Parts 2–3 (dust ahead shudders, dug cells burst) are in
// PhaseStarDustAffect.TickBurrow. Child renderers, so PhaseStarVisuals2D hides/shows them with
// the body; registered as star diamonds so the generic shard tint leaves their colour alone.
public partial class PhaseStar
{
    private Transform _burrowCrown;
    private readonly List<SpriteRenderer> _burrowCrownShards = new();
    private float _burrowCrownAngle;
    private float _burrowCrownSpinMul = 1f;

    private void UpdateBurrowCrown(float dt)
    {
        bool want = dust != null && dust.Burrows && visuals != null && visuals.diamond != null;
        if (!want)
        {
            if (_burrowCrown != null) DestroyBurrowCrown();
            return;
        }

        var look = LookCfg;
        if (_burrowCrown == null || _burrowCrownShards.Count != look.burrowCrownShards) BuildBurrowCrown(look);

        // Faster while digging (eased so it spins up and winds down rather than snapping).
        bool digging = Time.time - dust.LastBurrowCarveTime < 0.3f;
        float targetMul = digging ? look.burrowCrownDigSpinMul : 1f;
        _burrowCrownSpinMul = Mathf.MoveTowards(_burrowCrownSpinMul, targetMul, dt * 8f);
        _burrowCrownAngle = Mathf.Repeat(_burrowCrownAngle + look.burrowCrownSpinDegPerSec * _burrowCrownSpinMul * dt, 360f);
        _burrowCrown.localRotation = Quaternion.Euler(0f, 0f, _burrowCrownAngle);

        // Radius in cells, whatever the star's own scale.
        var drum = GameRefs.Drums;
        float cell = drum != null ? Mathf.Max(0.01f, drum.GetCellWorldSize()) : 1f;
        float s = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        float r = look.burrowCrownRadiusCells * cell / s;

        Color c = BodyTint(_previewRole != MusicalRole.None ? _previewColor : Color.gray);
        c.a *= look.burrowCrownAlpha;
        int n = _burrowCrownShards.Count;
        for (int i = 0; i < n; i++)
        {
            var sr = _burrowCrownShards[i];
            if (sr == null) continue;
            float a = i * 360f / n;
            Vector2 outward = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            var tr = sr.transform;
            tr.localPosition = outward * r;
            tr.localRotation = Quaternion.Euler(0f, 0f, a - 90f); // long axis points outward
            tr.localScale = new Vector3(look.burrowCrownShardScale.x, look.burrowCrownShardScale.y, 1f);
            sr.color = c;
        }
    }

    private void BuildBurrowCrown(PhaseStarLookConfig look)
    {
        DestroyBurrowCrown();
        var root = new GameObject("BurrowCrown").transform;
        root.SetParent(transform, false);
        _burrowCrown = root;

        bool visible = !_burstOffScreen && !_isDisposing;
        for (int i = 0; i < Mathf.Max(3, look.burrowCrownShards); i++)
        {
            var go = new GameObject($"CrownShard_{i}");
            go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = visuals.diamond;
            sr.sortingOrder = BaseSortingOrder;
            sr.enabled = visible;
            visuals.RegisterStarDiamond(sr);
            _burrowCrownShards.Add(sr);
        }
        visuals.InvalidateShardCache();
        if (GameFlowManager.VerboseLogging) Debug.Log($"[STAR:PERSONA] {name}: burrow crown ({_burrowCrownShards.Count} shards)");
    }

    private void DestroyBurrowCrown()
    {
        foreach (var sr in _burrowCrownShards)
            if (sr != null) visuals?.UnregisterStarDiamond(sr);
        _burrowCrownShards.Clear();
        if (_burrowCrown != null) Destroy(_burrowCrown.gameObject);
        _burrowCrown = null;
        visuals?.InvalidateShardCache();
    }
}
