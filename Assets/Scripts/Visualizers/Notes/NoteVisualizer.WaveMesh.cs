using System;
using System.Collections.Generic;
using UnityEngine;

// Note wave meshes: per-track fill + feathered outline strips, materials, layer lifetime.
// Fields live in NoteVisualizer.Wave.cs.
public partial class NoteVisualizer
{
    // rect = the track's wave frame (lane centre ± amplitude). Carrier: centred on the lane line,
    // signal spans ±amplitude. Envelope: rises from the frame's bottom edge.
    private float WaveBaseY(Rect rect) => WaveCfg.style == NoteWaveStyle.Carrier ? rect.center.y : rect.yMin;
    private float WaveScaleY(Rect rect) => WaveCfg.style == NoteWaveStyle.Carrier ? rect.height * 0.5f : rect.height;

    // Gradient fill between the base line and the signal: brightest at the wave's edge, fading
    // to WaveCfg.fillInnerAlpha at the base so the shape reads as energy, not a solid block.
    private void BuildWaveFill(Mesh mesh, Rect rect, Color c)
    {
        _waveVerts.Clear(); _waveCols.Clear(); _waveTris.Clear(); _waveUVs.Clear();
        float baseY = WaveBaseY(rect), scaleY = WaveScaleY(rect);
        for (int i = 0; i < _wavePts.Count; i++)
        {
            var p = _wavePts[i];
            float x = Mathf.LerpUnclamped(rect.xMin, rect.xMax, p.u);
            var edge = c; edge.a = WaveCfg.fillAlpha * p.alpha01 * _waveFocusCur;
            var inner = edge; inner.a *= WaveCfg.fillInnerAlpha;
            _waveVerts.Add(new Vector3(x, baseY, 0f));
            _waveVerts.Add(new Vector3(x, baseY + p.signal * scaleY, 0f));
            _waveCols.Add(inner);
            _waveCols.Add(edge);
            if (i == 0) continue;
            int b = (i - 1) * 2;
            _waveTris.Add(b); _waveTris.Add(b + 1); _waveTris.Add(b + 3);
            _waveTris.Add(b); _waveTris.Add(b + 3); _waveTris.Add(b + 2);
        }
        ApplyWaveMesh(mesh, withUVs: false);
    }

    // Outline as one continuous strip along the signal: each point is offset ±half-width along
    // the normal of its neighbours' chord. UV.y runs 0→1 across the width so RingUnlit's
    // _EdgeSoftness feathers it into a soft glowing line. Faint at rest, bright while playing;
    // dimmed while another track is being placed. Per-vertex colour carries the ascent fade, which a
    // LineRenderer gradient (8 keys max) couldn't.
    private void BuildWaveLine(Mesh mesh, Rect rect, Color c)
    {
        _waveVerts.Clear(); _waveCols.Clear(); _waveTris.Clear(); _waveUVs.Clear();
        float hw = WaveCfg.lineWidth * 0.5f;
        int n = _wavePts.Count;
        if (hw > 0f && n >= 2)
        {
            for (int i = 0; i < n; i++)
            {
                var pt = _wavePts[i];
                Vector2 prev = WavePos(rect, _wavePts[Mathf.Max(0, i - 1)]);
                Vector2 next = WavePos(rect, _wavePts[Mathf.Min(n - 1, i + 1)]);
                Vector2 pos = WavePos(rect, pt);
                Vector2 d = next - prev;
                if (d.sqrMagnitude < 1e-8f) d = Vector2.right;
                d.Normalize();
                Vector2 off = new Vector2(-d.y, d.x) * hw;
                _waveVerts.Add(pos - off);
                _waveVerts.Add(pos + off);
                float u = pt.u;
                _waveUVs.Add(new Vector2(u, 0f));
                _waveUVs.Add(new Vector2(u, 1f));
                // Drawn edge to edge, silent stretches included (a flat resting line).
                float glow = Mathf.Lerp(WaveCfg.outlineRestAlpha, 1f, pt.live01);
                var col = c; col.a = WaveCfg.outlineAlpha * glow * pt.alpha01 * _waveFocusCur;
                _waveCols.Add(col);
                _waveCols.Add(col);
                if (i == 0) continue;
                int b = (i - 1) * 2;
                _waveTris.Add(b); _waveTris.Add(b + 1); _waveTris.Add(b + 3);
                _waveTris.Add(b); _waveTris.Add(b + 3); _waveTris.Add(b + 2);
            }
        }
        ApplyWaveMesh(mesh, withUVs: true);
    }

    private Vector2 WavePos(Rect rect, NoteWaveCurve.Point p) =>
        new Vector2(Mathf.LerpUnclamped(rect.xMin, rect.xMax, p.u), WaveBaseY(rect) + p.signal * WaveScaleY(rect));

    private void ApplyWaveMesh(Mesh mesh, bool withUVs)
    {
        mesh.Clear();
        mesh.SetVertices(_waveVerts);
        mesh.SetColors(_waveCols);
        if (withUVs) mesh.SetUVs(0, _waveUVs);
        // Both materials are Cull Off, so strip winding doesn't matter.
        mesh.SetTriangles(_waveTris, 0, calculateBounds: true);
    }

    // waveMaterial overrides both; otherwise the additive RingUnlit materials or Sprites/Default.
    private void ApplyWaveMaterials(WaveLayer layer)
    {
        Material fill, line;
        if (waveMaterial != null) { fill = line = waveMaterial; }
        else if (WaveCfg.additive)
        {
            if (_waveFillMatAdd == null) _waveFillMatAdd = Resources.Load<Material>("Materials/NoteWaveFill");
            if (_waveLineMatAdd == null) _waveLineMatAdd = Resources.Load<Material>("Materials/NoteWaveLine");
            fill = _waveFillMatAdd != null ? _waveFillMatAdd : SharedMaterials.SpriteDefault;
            line = _waveLineMatAdd != null ? _waveLineMatAdd : SharedMaterials.SpriteDefault;
        }
        else { fill = line = SharedMaterials.SpriteDefault; }
        if (layer.fillMr.sharedMaterial != fill) layer.fillMr.sharedMaterial = fill;
        if (layer.lineMr.sharedMaterial != line) layer.lineMr.sharedMaterial = line;
    }

    private WaveLayer GetOrCreateWaveLayer(InstrumentTrack track)
    {
        if (_waveLayers.TryGetValue(track, out var layer) && layer.go != null) return layer;

        layer = new WaveLayer();
        layer.go = new GameObject($"NoteWave_{track.name}");
        layer.go.transform.SetParent(transform, worldPositionStays: false);
        layer.go.transform.localPosition = Vector3.zero;
        layer.go.transform.localRotation = Quaternion.identity;
        layer.go.transform.localScale = Vector3.one;

        layer.fill = CreateWaveChild(layer.go.transform, "Fill", SharedMaterials.SpriteDefault, out layer.fillMr);
        layer.line = CreateWaveChild(layer.go.transform, "Outline", SharedMaterials.SpriteDefault, out layer.lineMr);
        ApplyWaveMaterials(layer);

        layer.onCommitted = (t, _) => layer.lastCommitTime = Time.time;
        track.OnNoteCommitted += layer.onCommitted;

        _waveLayers[track] = layer;
        return layer;
    }

    private Mesh CreateWaveChild(Transform parent, string name, Material mat, out MeshRenderer mr)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, worldPositionStays: false);
        var mesh = new Mesh { name = name };
        mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingLayerName = WaveCfg.sortingLayer;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return mesh;
    }

    private void DestroyWaveLayer(InstrumentTrack track)
    {
        if (!_waveLayers.TryGetValue(track, out var layer)) return;
        _waveLayers.Remove(track);
        if (track != null && layer.onCommitted != null) track.OnNoteCommitted -= layer.onCommitted;
        if (layer.fill != null) Destroy(layer.fill);
        if (layer.line != null) Destroy(layer.line);
        if (layer.go != null) Destroy(layer.go);
    }

    private void SetAllWaveLayersVisible(bool visible)
    {
        foreach (var kv in _waveLayers)
        {
            if (kv.Value.go != null && kv.Value.go.activeSelf != visible) kv.Value.go.SetActive(visible);
            if (!visible) kv.Value.hash = 0; // rebuild on reveal
        }
    }

    /// <summary>Motif reset: wave meshes go with the markers.</summary>
    private void ClearNoteWaves()
    {
        ResetWaveDeparture();
        foreach (var kv in _waveLayers)
        {
            kv.Value.hash = 0;
            if (kv.Value.go != null) kv.Value.go.SetActive(false);
        }
    }
}
