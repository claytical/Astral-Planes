using UnityEngine;

/// <summary>Colour helpers that used to be re-written inline (<c>new Color(c.r, c.g, c.b, a)</c>).</summary>
public static class ColorExt
{
    /// <summary>The same RGB with alpha replaced.</summary>
    public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }

    /// <summary>Lerps RGB from <paramref name="from"/> toward <paramref name="to"/>, keeping <paramref name="from"/>'s alpha.</summary>
    public static Color LerpRgbKeepAlpha(Color from, Color to, float k)
    {
        var c = Color.Lerp(from, to, k);
        c.a = from.a;
        return c;
    }
}
