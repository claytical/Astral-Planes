using UnityEngine;

public partial class PhaseStarDustAffect
{
    // Key builders: Gradient.SetKeys copies its arrays and needs them sized exactly, so keys are
    // collected in these buffers and copied into a cached array of the matching length.
    private static readonly GradientColorKey[] s_ckBuf = new GradientColorKey[8];
    private static readonly GradientAlphaKey[] s_akBuf = new GradientAlphaKey[8];
    private static readonly GradientColorKey[][] s_ckBySize = new GradientColorKey[9][];
    private static readonly GradientAlphaKey[][] s_akBySize = new GradientAlphaKey[9][];
    private int _ckN, _akN;

    private void C(Color c, float t) { if (_ckN < 8) s_ckBuf[_ckN++] = new GradientColorKey(c, Mathf.Clamp01(t)); }
    private void A(float a, float t) { if (_akN < 8) s_akBuf[_akN++] = new GradientAlphaKey(a, Mathf.Clamp01(t)); }

    private void ApplyKeys(Gradient g)
    {
        var ck = s_ckBySize[_ckN] ??= new GradientColorKey[_ckN];
        var ak = s_akBySize[_akN] ??= new GradientAlphaKey[_akN];
        System.Array.Copy(s_ckBuf, ck, _ckN);
        System.Array.Copy(s_akBuf, ak, _akN);
        g.SetKeys(ck, ak);
        _ckN = 0; _akN = 0;
    }

    /// <summary>
    /// Colour and opacity where a tentacle leaves the body: the diamonds' own tint (sleep-dimmed
    /// with them) at tentacleRootAlpha. Not scaled by alphaScale, so a fading vine stays attached.
    /// </summary>
    private Color RootTint(MusicalRole role, out float rootAlpha)
    {
        Color rc = GetRoleColor(role);
        Color body = _star != null ? _star.BodyTint(rc) : rc.WithAlpha(1f);
        rootAlpha = LookCfg.tentacleRootAlpha * body.a;
        return body;
    }

    /// <summary>
    /// Where along a line of world length <paramref name="lineLen"/> (drawn from the star's centre,
    /// or from <paramref name="startOffset"/> out) it passes under the body: invisible until
    /// <paramref name="hub01"/> (the solid middle), full root opacity at <paramref name="edge01"/>
    /// (out along the points). The diamonds are translucent, so this is what hides the root.
    /// </summary>
    private void BodyFade(float lineLen, float startOffset, out float hub01, out float edge01)
    {
        hub01 = 0f; edge01 = 0f;
        if (_star == null || lineLen <= 1e-4f) return;
        _star.GetBodyRadii(out float hub, out float outer);
        if (outer <= 1e-4f) return;
        outer *= LookCfg.tentacleBodyFadeOuter;
        hub = Mathf.Min(hub, outer * 0.9f);
        // Capped so the tentacle's own gradient (flare, pulse, dust tip) keeps room past the body.
        edge01 = Mathf.Clamp((outer - startOffset) / lineLen, 0f, 0.4f);
        hub01  = Mathf.Clamp((hub - startOffset) / lineLen, 0f, edge01 * 0.9f);
    }

    /// <summary>Root alpha keys: hidden under the body's middle, root opacity where it emerges.</summary>
    private void RootAlphaKeys(float rootA, float hub01, float edge01)
    {
        if (edge01 > 1e-4f)
        {
            A(0f, 0f);
            if (hub01 > 1e-4f) A(0f, hub01);
            A(rootA, edge01);
        }
        else A(rootA, 0f);
    }

    private void BuildGrowingGradient(Tentacle tentacle, Color roleColor, float hub01, float edge01)
    {
        float alpha = tentacle.alphaScale;
        Color root = RootTint(tentacle.role, out float rootA);
        float hold = Mathf.Min(edge01 + LookCfg.tentacleRootHold, 0.45f);

        // Body-coloured root out to `hold`, then the white flare and role-coloured tip.
        C(root, 0f);
        C(root, hold);
        C(Color.white, 0.5f);
        C(roleColor, 1f);
        RootAlphaKeys(rootA, hub01, edge01);
        A(Mathf.Max(rootA, growingRootAlpha * alpha), hold);
        A(drainingBaseAlpha * alpha,      0.5f);
        A(growingTipAlpha * alpha * 0.7f, 0.88f);
        A(0f,                             1f);
        ApplyKeys(tentacle.gradient);
    }

    private void BuildGradient(Tentacle tentacle, Color roleColor, float dustCharge01, float hub01, float edge01)
    {
        float alpha = tentacle.alphaScale;

        if (tentacle.state == TentacleState.Draining)
        {
            float colorFill  = Mathf.Clamp01(tentacle.contactTimer / Mathf.Max(0.001f, colorTransitionTime));
            float colorFront = 1f - colorFill;

            if (colorFill < 0.999f)
            {
                // The colour front travels down to where the vine leaves the body, not into it.
                float lo    = edge01 + 0.01f;
                float edge0 = Mathf.Max(lo, colorFront - 0.08f);
                float edge1 = Mathf.Min(1f, Mathf.Max(edge0 + 0.01f, colorFront + 0.08f));
                Color dustTipColor = Color.Lerp(Color.gray, roleColor, dustCharge01);
                Color root = RootTint(tentacle.role, out float rootA);

                C(root,         0f);
                C(Color.white,  edge0);
                C(roleColor,    edge1);
                C(dustTipColor, 0.92f);
                C(dustTipColor, 1f);
                RootAlphaKeys(rootA, hub01, edge01);
                A(drainingBaseAlpha * alpha,   edge0);
                A(0.85f * alpha,               edge1);
                A(dustCharge01 * 0.5f * alpha, 0.92f);
                A(0f,                          1f);
                ApplyKeys(tentacle.gradient);
                return;
            }

            BuildDrainPulseGradient(tentacle, roleColor, alpha, dustCharge01, edge01, hub01);
            return;
        }

        // Dissolving, or retracting right after a zap while the siphon packet is still riding home.
        if (tentacle.state == TentacleState.Dissolving ||
            (tentacle.state == TentacleState.Retracting && tentacle.siphonActive))
        {
            BuildDrainPulseGradient(tentacle, roleColor, alpha, dustCharge01, edge01, hub01);
            return;
        }

        BuildGrowingGradient(tentacle, roleColor, hub01, edge01);
    }

    private void BuildDrainPulseGradient(Tentacle tentacle, Color roleColor, float alpha, float dustCharge01,
                                         float edge01, float hub01)
    {
        // While a siphon packet is in flight, it replaces the ambient flow pulse:
        // a brighter, wider packet whose position is driven by siphonT (tip -> root)
        // instead of the looping flow phase.
        bool siphon = tentacle.siphonActive;

        float pulse;
        float halfWidth;
        Color bright;
        if (siphon)
        {
            pulse     = Mathf.Clamp01(tentacle.siphonT);
            halfWidth = 0.14f;
            bright    = Color.Lerp(roleColor, Color.white, siphonBrightness);
        }
        else
        {
            // Phase accumulates at tentacleFlowSpeed × drainRate, so a vine pushed in pumps faster.
            float rawT = (tentacle.flowPhase + tentacle.flowOffset) % 1f;
            pulse      = 1f - rawT;
            halfWidth  = 0.1f;
            float flashBoost = tentacle.drainFlashTimer > 0f ? 0.5f : 0.4f;
            bright     = Color.Lerp(roleColor, Color.white, flashBoost);
        }

        // The pulse runs from the tip down to where the vine leaves the body, then sinks in.
        float lo = edge01 + 0.01f;
        float p1 = Mathf.Lerp(lo, 0.92f, pulse);
        float p0 = Mathf.Max(lo, p1 - halfWidth);
        float p2 = Mathf.Min(0.91f, p1 + halfWidth);

        float pulsePeakAlpha = siphon ? 1.0f : 1.0f * alpha;

        Color dustTipColor = Color.Lerp(Color.gray, roleColor, dustCharge01);
        float tipAlpha     = dustCharge01 * 0.6f * alpha;
        Color root         = RootTint(tentacle.role, out float rootA);

        C(root,         0f);
        C(bright,       p1);
        C(roleColor,    p2);
        C(dustTipColor, 0.92f);
        C(dustTipColor, 1f);
        RootAlphaKeys(rootA, hub01, edge01);
        A(drainingBaseAlpha * 0.5f * alpha, p0);
        A(pulsePeakAlpha,                   p1);
        A(drainingBaseAlpha * 0.5f * alpha, p2);
        A(tipAlpha,                         0.92f);
        A(0f,                               1f);
        ApplyKeys(tentacle.gradient);
    }

    private Color GetRoleColor(MusicalRole role)
    {
        if (_star != null) return _star.GetResolvedRoleColor(role);

        var rp = MusicalRoleProfileLibrary.GetProfile(role);
        return rp != null
            ? rp.Presentation.dustColors.baseColor.WithAlpha(1f)
            : Color.white;
    }
}
