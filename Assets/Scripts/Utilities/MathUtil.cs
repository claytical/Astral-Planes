/// <summary>Small integer helpers shared across music, dust and visuals.</summary>
public static class MathUtil
{
    /// <summary>
    /// Non-negative modulo: wraps <paramref name="v"/> into [0, m). Use it for step/bin/cell
    /// wrap-around, where C#'s % returns negatives for negative input. Returns 0 when m &lt;= 0.
    /// </summary>
    public static int PosMod(int v, int m)
    {
        if (m <= 0) return 0;
        int r = v % m;
        return r < 0 ? r + m : r;
    }
}
