using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural "ink dot" textures/sprites for notes: white centre, dark rim, soft alpha edge.
/// Renderers multiply the texture by their colour (SpriteRenderer.color / particle vertex colour),
/// so the role tint lands on the centre while the rim stays dark for every role. Cached per
/// (size, rim width, ink value) and shared by every note. See CollectableLookConfig.noteContrast.
/// </summary>
public static class InkDot
{
    private static readonly Dictionary<(int, float, float, float, bool), Texture2D> s_textures = new();
    private static readonly Dictionary<(int, float, float, float, float, bool), Sprite> s_sprites = new();

    /// <param name="rimWidth01">Rim width as a fraction of the radius (0 = no rim).</param>
    /// <param name="inkValue">Rim brightness: 0 = black, 1 = same as the centre.</param>
    /// <param name="fillAlpha">Opacity of the centre; the rim stays fully opaque.</param>
    /// <param name="inverted">Swap the values: dark (inkValue) centre, white (tinted) rim.</param>
    public static Texture2D Texture(int size, float rimWidth01, float inkValue, float fillAlpha = 1f, bool inverted = false)
    {
        var key = (size, Quantize(rimWidth01), Quantize(inkValue), Quantize(fillAlpha), inverted);
        if (s_textures.TryGetValue(key, out var cached) && cached != null) return cached;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Ink Dot", wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
        };
        float px1 = 2f / size;                              // one texel, in [-1,1] units
        float outer = 1f - 1.5f * px1;                      // alpha edge (antialiased over ~1.5 texels)
        float inkEnd = outer - px1;                         // rim reaches full ink just inside the edge
        float inkStart = Mathf.Max(0f, inkEnd - rimWidth01);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size * 2f - 1f;
            float v = (y + 0.5f) / size * 2f - 1f;
            float r = Mathf.Sqrt(u * u + v * v);
            float ink = rimWidth01 <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inkStart, inkStart + Mathf.Min(rimWidth01, 3f * px1), r));
            float rgb = inverted ? Mathf.Lerp(inkValue, 1f, ink) : Mathf.Lerp(1f, inkValue, ink);
            float a = Mathf.Lerp(fillAlpha, 1f, ink) * (1f - Mathf.Clamp01((r - outer) / (1.5f * px1)));
            byte b = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(rgb));
            pixels[y * size + x] = new Color32(b, b, b, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(a)));
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        s_textures[key] = tex;
        return tex;
    }

    /// <summary>Ink-dot sprite whose full diameter is <paramref name="worldDiameter"/> units at scale 1.</summary>
    public static Sprite Sprite(int size, float rimWidth01, float inkValue, float worldDiameter, float fillAlpha = 1f,
                                bool inverted = false)
    {
        var key = (size, Quantize(rimWidth01), Quantize(inkValue), Quantize(worldDiameter), Quantize(fillAlpha), inverted);
        if (s_sprites.TryGetValue(key, out var cached) && cached != null) return cached;
        var tex = Texture(size, rimWidth01, inkValue, fillAlpha, inverted);
        float ppu = size / Mathf.Max(0.01f, worldDiameter);
        var sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        sprite.name = "Ink Dot";
        sprite.hideFlags = HideFlags.HideAndDontSave;
        s_sprites[key] = sprite;
        return sprite;
    }

    private static float Quantize(float v) => Mathf.Round(v * 1000f) / 1000f;
}
