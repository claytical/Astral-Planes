using System.Collections.Generic;
using UnityEngine;

public enum NoteWaveStyle
{
    /// <summary>One-sided smooth envelope rising from the bottom edge.</summary>
    Envelope,
    /// <summary>An oscillation (pitch-dependent frequency) inside the envelope, centred like an audio clip.</summary>
    Carrier,
}

/// <summary>
/// Pure geometry for the note wave (NoteVisualizer.Wave): turns one track's loop notes into a
/// smooth envelope sampled at a fixed density. Each note eases up from whatever was already
/// sounding (attack, smoothstep blend) to its peak (velocity height × ascent fade), then eases
/// down to the baseline across its duration (1 − smoothstep), so there are no vertical edges or
/// corners. The latest-started sounding note wins where notes overlap; silence sits on the
/// baseline. The loop is cyclic, so a note that runs past the loop end continues from step 0.
///
/// Carrier style fills the envelope with an oscillation: phase is integrated along the timeline
/// from each note's cyclesPerStep (pitch), so it stays continuous across pitch changes and
/// silence, and signal = envelope × sin(phase).
///
/// Positions are in "display steps": display position p sits at u = p / leaderSteps on the
/// timeline, and a note on step s starts at p = s + 0.5 — the centre of its step, where its
/// marker sits (NoteVisualizer.ComputeXLocalForTrack).
/// </summary>
public static class NoteWaveCurve
{
    public struct Note
    {
        public float start;          // step index
        public float dur;            // steps (> 0)
        public float peak01;         // velocity / 127 × rest/play height × duck
        public float fade01;         // 1 = not ascending, → 0 as the ascent counts down
        public float cyclesPerStep;  // carrier frequency (pitch)
        public float live01;         // playhead swell (0 rest, 1 playing)
    }

    public struct Point
    {
        public float u;        // 0..1 along the timeline
        public float signal;   // −env..+env (Carrier) or env (Envelope)
        public float env01;    // envelope magnitude (fade applied)
        public float alpha01;  // fade of the note this point belongs to (1 on silence)
        public float live01;   // playhead swell of the note this point belongs to
    }

    public struct Style
    {
        public NoteWaveStyle style;
        public float attackSteps;       // rise time into each note (clamped to half the note)
        public int samplesPerStep;      // minimum sample density
        public float phaseOffsetCycles; // carrier phase at p = 0 (animated for drift)
        public float shimmer;           // envelope wobble while a note plays (fraction)
        public float time;              // seconds, drives shimmer noise
    }

    private const float Eps = 1e-4f;
    private const float TwoPi = Mathf.PI * 2f;
    private const int MinSamplesPerCycle = 16;

    private struct Sample
    {
        public float env, alpha, live, cps;
    }

    /// <param name="loopSteps">The track's loop length (the cycle notes wrap within).</param>
    /// <param name="domainSteps">How far along the timeline the curve is drawn (loopSteps, or leaderSteps when tiling).</param>
    /// <param name="leaderSteps">Timeline width in steps (u = p / leaderSteps).</param>
    public static void Build(List<Note> notes, float loopSteps, float domainSteps, float leaderSteps,
                             in Style st, List<Point> outPts)
    {
        outPts.Clear();
        if (loopSteps <= 0f || leaderSteps <= 0f) return;
        if (notes == null || notes.Count == 0)
        {
            // Silent track: a flat resting line across the whole timeline.
            outPts.Add(new Point { u = 0f, alpha01 = 1f });
            outPts.Add(new Point { u = 1f, alpha01 = 1f });
            return;
        }
        domainSteps = Mathf.Clamp(domainSteps, 0f, leaderSteps);
        float attackSteps = Mathf.Max(0f, st.attackSteps);
        bool carrier = st.style == NoteWaveStyle.Carrier;

        int samplesPerStep = Mathf.Max(1, st.samplesPerStep);
        if (carrier)
        {
            float maxCps = 0f;
            for (int i = 0; i < notes.Count; i++) maxCps = Mathf.Max(maxCps, notes[i].cyclesPerStep);
            samplesPerStep = Mathf.Max(samplesPerStep, Mathf.CeilToInt(maxCps * MinSamplesPerCycle));
        }

        // Loop shorter than the timeline (not tiled): ease out to the baseline after its end,
        // then run flat to the right edge.
        bool tail = domainSteps < leaderSteps - Eps;
        float easeOut = Mathf.Max(attackSteps, 0.25f);
        float drawEnd = tail ? Mathf.Min(leaderSteps, domainSteps + easeOut) : domainSteps;

        int count = Mathf.Max(2, Mathf.CeilToInt(drawEnd * samplesPerStep) + 1);
        Sample end = new Sample { alpha = 1f, cps = FirstCps(notes) };
        float lastCps = end.cps;
        float phase = TwoPi * st.phaseOffsetCycles;
        float prevP = 0f;

        for (int i = 0; i < count; i++)
        {
            float p = drawEnd * i / (count - 1);
            Sample s;
            if (p <= domainSteps)
            {
                s = Eval(notes, loopSteps, p - 0.5f, attackSteps, lastCps);
                end = s;
            }
            else
            {
                float k = 1f - Smooth01((p - domainSteps) / easeOut);
                s = new Sample { env = end.env * k, alpha = Mathf.Lerp(1f, end.alpha, k), live = end.live * k, cps = end.cps };
            }
            lastCps = s.cps;

            if (st.shimmer > 0f && s.live > 0f)
                s.env = Mathf.Clamp01(s.env * (1f + st.shimmer * s.live * (2f * Mathf.PerlinNoise(p * 2f, st.time * 3f) - 1f)));

            phase += TwoPi * s.cps * (p - prevP);
            prevP = p;

            float signal = carrier ? s.env * Mathf.Sin(phase) : s.env;
            outPts.Add(new Point { u = p / leaderSteps, signal = signal, env01 = s.env, alpha01 = s.alpha, live01 = s.live });
        }

        if (tail && drawEnd < leaderSteps - Eps)
            outPts.Add(new Point { u = 1f, signal = 0f, env01 = 0f, alpha01 = 1f, live01 = 0f });
    }

    private static float FirstCps(List<Note> notes)
    {
        float best = float.PositiveInfinity, cps = 1f;
        for (int i = 0; i < notes.Count; i++)
            if (notes[i].start < best) { best = notes[i].start; cps = notes[i].cyclesPerStep; }
        return cps;
    }

    // Envelope at cyclic note-time t: the latest-started sounding note (best) eases in from the
    // next most recent one still sounding (second), or from the baseline. Silence keeps the
    // previous frequency so the carrier phase never jumps.
    private static Sample Eval(List<Note> notes, float loopSteps, float t, float attackSteps, float silentCps)
    {
        int best = -1, second = -1;
        float bestX = float.PositiveInfinity, secondX = float.PositiveInfinity;
        for (int i = 0; i < notes.Count; i++)
        {
            float dur = Mathf.Min(notes[i].dur, loopSteps);
            if (dur <= Eps) continue;
            float x = Mod(t - notes[i].start, loopSteps);
            if (x >= dur) continue;
            if (x < bestX)
            {
                second = best; secondX = bestX;
                best = i; bestX = x;
            }
            else if (x < secondX)
            {
                second = i; secondX = x;
            }
        }

        if (best < 0) return new Sample { env = 0f, alpha = 1f, live = 0f, cps = silentCps };

        var nb = notes[best];
        float hb = Shape(nb, loopSteps, bestX);
        float ab = Mathf.Clamp01(nb.fade01);

        float hs = 0f, as_ = 1f, ls = 0f, cs = nb.cyclesPerStep;
        if (second >= 0)
        {
            var ns = notes[second];
            hs = Shape(ns, loopSteps, secondX);
            as_ = Mathf.Clamp01(ns.fade01);
            ls = ns.live01;
            cs = ns.cyclesPerStep;
        }

        float dBest = Mathf.Min(nb.dur, loopSteps);
        float atk = Mathf.Min(attackSteps, dBest * 0.5f);
        float w = atk > Eps ? Smooth01(bestX / atk) : 1f;
        return new Sample
        {
            env = Mathf.Lerp(hs, hb, w),
            alpha = Mathf.Lerp(as_, ab, w),
            live = Mathf.Lerp(ls, nb.live01, w),
            cps = Mathf.Lerp(cs, nb.cyclesPerStep, w),
        };
    }

    // One note on its own: peak, easing to the baseline over its duration.
    private static float Shape(Note n, float loopSteps, float x)
    {
        float dur = Mathf.Min(n.dur, loopSteps);
        return Mathf.Clamp01(n.peak01) * (1f - Smooth01(x / dur)) * Mathf.Clamp01(n.fade01);
    }

    private static float Smooth01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private static float Mod(float a, float m)
    {
        float r = a % m;
        if (r < 0f) r += m;
        if (r >= m - Eps) r = 0f;
        return r;
    }
}
