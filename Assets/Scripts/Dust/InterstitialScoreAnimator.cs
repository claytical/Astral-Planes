using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays the score maze (CosmicDustGenerator.InterstitialScore.cs) in time with the finished loop,
/// which keeps sounding through the interstitial. On every drum step (DrumTrack.OnStepChanged)
/// each note starting there fires its role's reaction in its own stroke
/// (InterstitialScoreLookConfig.Reaction), and each role runs its idle motion between notes.
///
/// Ownership: visuals only. It touches dust through two existing lanes, BeginColorFlash (tint)
/// and PulseBlockSize (block size), and re-checks that a cell is still solid right before it
/// touches it, so cells carved by the passability passes or the exit seal are skipped.
/// </summary>
public sealed class InterstitialScoreAnimator : MonoBehaviour
{
    private struct Pending
    {
        public float at;
        public Vector2Int cell;
        public Color flashColor;
        public float flashSeconds;  // 0 = no flash
        public float sizePeak;      // ≤ 1 = no swell
        public float sizeRise, sizeFall;
    }

    private CosmicDustGenerator _gen;
    private InterstitialScore _score;
    private DrumTrack _drums;
    private InterstitialScoreLookConfig _look;
    private float _pausedUntil;

    private readonly List<Pending> _pending = new List<Pending>(256);
    private readonly Dictionary<Vector2Int, float> _busyUntil = new Dictionary<Vector2Int, float>();
    private readonly HashSet<Vector2Int> _rippleSeen = new HashSet<Vector2Int>();
    private readonly Queue<(Vector2Int cell, int d)> _rippleQueue = new Queue<(Vector2Int, int)>();
    private readonly List<Vector2Int> _pickScratch = new List<Vector2Int>(32);

    public bool IsPlaying => _score != null;

    public void Begin(CosmicDustGenerator gen, InterstitialScore score, DrumTrack drums, InterstitialScoreLookConfig look)
    {
        End();
        if (gen == null || score == null || drums == null || look == null) return;
        _gen = gen;
        _score = score;
        _drums = drums;
        _look = look;
        _pausedUntil = 0f;
        _drums.OnStepChanged += OnStep;
    }

    public void End()
    {
        if (_drums != null) _drums.OnStepChanged -= OnStep;
        _drums = null;
        _score = null;
        _pending.Clear();
        _busyUntil.Clear();
    }

    /// <summary>No new reactions (and none queued) for <paramref name="seconds"/>.</summary>
    public void PauseFor(float seconds)
    {
        _pausedUntil = Mathf.Max(_pausedUntil, Time.time + Mathf.Max(0f, seconds));
        _pending.Clear();
    }

    private void OnDestroy() => End();

    // ------------------------------------------------------------------
    // Clock
    // ------------------------------------------------------------------

    private void OnStep(int leaderStep, int leaderSteps)
    {
        if (_score == null || _gen == null) return;
        if (Time.time < _pausedUntil) return;

        int total = _score.TotalSteps;
        int L = leaderSteps > 0 ? leaderSteps : total;
        // Snapshot steps falling inside this leader step (ceil so a coarser leader still fires each one once).
        int from = Mathf.CeilToInt(leaderStep * (float)total / L);
        int to   = Mathf.CeilToInt((leaderStep + 1) * (float)total / L);
        for (int s = from; s < to; s++)
        {
            var list = _score.NotesByStep[((s % total) + total) % total];
            if (list == null) continue;
            for (int i = 0; i < list.Count; i++) FireNote(list[i]);
        }

        Idle(leaderStep);
    }

    private void Update()
    {
        if (_pending.Count == 0) return;
        float now = Time.time;
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            if (_pending[i].at > now) continue;
            Apply(_pending[i]);
            _pending[i] = _pending[_pending.Count - 1];
            _pending.RemoveAt(_pending.Count - 1);
        }
    }

    private void Apply(in Pending p)
    {
        if (_gen == null || !_gen.TryGetScoreDust(p.cell, out var dust)) return;
        if (p.flashSeconds > 0f) dust.BeginColorFlash(p.flashColor, p.flashSeconds);
        if (p.sizePeak > 1.001f) dust.PulseBlockSize(p.sizePeak, p.sizeRise, p.sizeFall);
    }

    private void Schedule(float delay, Vector2Int cell, Color color, float flashSeconds, float sizePeak, float rise, float fall)
    {
        var p = new Pending
        {
            at = Time.time + Mathf.Max(0f, delay), cell = cell,
            flashColor = color, flashSeconds = flashSeconds,
            sizePeak = sizePeak, sizeRise = rise, sizeFall = fall,
        };
        if (delay <= 0f) Apply(p); else _pending.Add(p);

        float busy = p.at + Mathf.Max(flashSeconds, sizePeak > 1.001f ? rise + fall : 0f);
        if (!_busyUntil.TryGetValue(cell, out var b) || b < busy) _busyUntil[cell] = busy;
    }

    private bool IsBusy(Vector2Int cell) => _busyUntil.TryGetValue(cell, out var b) && b > Time.time;

    // ------------------------------------------------------------------
    // Note reactions
    // ------------------------------------------------------------------

    private void FireNote(InterstitialScore.Note note)
    {
        if (note.Cells.Count == 0) return;
        var rl = _look.For(note.role);
        float vel = note.vel01;
        float noteSec = Mathf.Clamp(note.durSteps * _score.StepSeconds, rl.minSeconds, Mathf.Max(rl.minSeconds, rl.maxSeconds));
        float flashSec = rl.flashSeconds > 0f ? rl.flashSeconds : noteSec;
        float fallSec = rl.fallSeconds > 0f ? rl.fallSeconds : noteSec;
        Color bright = _score.VoiceColor(note.role, note.voice);
        Color flash = Color.Lerp(bright, Color.white, rl.flashWhiteMix01 * vel);
        float peak = Mathf.Lerp(1f, rl.swellPeak, vel);

        switch (rl.reaction)
        {
            case InterstitialScoreLookConfig.Reaction.Swell:
                foreach (var c in note.Cells) Schedule(0f, c, flash, flashSec, peak, rl.riseSeconds, fallSec);
                if (rl.rippleCells > 0) Ripple(note, rl, flash, flashSec, peak, fallSec);
                break;

            case InterstitialScoreLookConfig.Reaction.ChordBloom:
                foreach (var c in note.Cells) Schedule(0f, c, flash, flashSec, peak, rl.riseSeconds, fallSec);
                break;

            case InterstitialScoreLookConfig.Reaction.Spark:
            {
                // The head crosses the whole stroke (bar, then contour line) over the note's length.
                int n = note.Cells.Count;
                float each = rl.staggerSeconds > 0f ? rl.staggerSeconds : 0.25f;
                for (int k = 0; k < n; k++)
                    Schedule(noteSec * k / n, note.Cells[k], flash, each, 1f, 0f, 0f);
                break;
            }

            case InterstitialScoreLookConfig.Reaction.Bounce:
                for (int k = 0; k < note.Cells.Count; k++)
                {
                    var c = note.Cells[k];
                    float delay = ((c.x + c.y) & 1) == 1 ? rl.staggerSeconds : 0f;
                    Schedule(delay, c, flash, flashSec, peak, rl.riseSeconds, fallSec);
                }
                break;

            case InterstitialScoreLookConfig.Reaction.Tick:
                foreach (var c in note.Cells) Schedule(0f, c, flash, flashSec, 1f, 0f, 0f);
                break;
        }
    }

    // Echo into the role's other walls: rings of distance 1..rippleCells, later and weaker.
    private void Ripple(InterstitialScore.Note note, InterstitialScoreLookConfig.RoleLook rl,
        Color flash, float flashSec, float peak, float fallSec)
    {
        _rippleSeen.Clear();
        _rippleQueue.Clear();
        foreach (var c in note.Cells) { _rippleSeen.Add(c); _rippleQueue.Enqueue((c, 0)); }
        while (_rippleQueue.Count > 0)
        {
            var (cur, d) = _rippleQueue.Dequeue();
            if (d >= rl.rippleCells) continue;
            foreach (var dir in DustGridMath.Dirs4)
            {
                var nb = cur + dir;
                if (!_rippleSeen.Add(nb)) continue;
                if (!_score.Cells.TryGetValue(nb, out var sc) || sc.role != note.role) continue;
                int nd = d + 1;
                float k = 1f - nd / (float)(rl.rippleCells + 1);
                Schedule(nd * rl.rippleDelaySeconds, nb, Color.Lerp(HardenedApprox(note.role, sc.voice), flash, k),
                         flashSec * k, Mathf.Lerp(1f, peak, k), rl.riseSeconds, fallSec * k);
                _rippleQueue.Enqueue((nb, nd));
            }
        }
    }

    private Color HardenedApprox(MusicalRole role, int voice) =>
        Color.Lerp(_score.VoiceColor(role, voice), Color.black, _look.hardenedDarken01);

    // ------------------------------------------------------------------
    // Idle
    // ------------------------------------------------------------------

    private void Idle(int step)
    {
        float stepSec = _score.StepSeconds;
        foreach (var kv in _score.CellsByRole)
        {
            var role = kv.Key;
            var cells = kv.Value;
            if (cells.Count == 0) continue;
            var rl = _look.For(role);
            int period = Mathf.Max(1, rl.idlePeriodSteps);
            float periodSec = period * stepSec;

            switch (rl.idle)
            {
                case InterstitialScoreLookConfig.Idle.Breathe:
                    if (step % period != 0) break;
                    foreach (var c in cells)
                        if (!IsBusy(c) && _gen.TryGetScoreDust(c, out var d))
                            d.PulseBlockSize(1f + rl.idleAmount, periodSec * 0.45f, periodSec * 0.45f);
                    break;

                case InterstitialScoreLookConfig.Idle.HueDrift:
                    if (step % period != 0) break;
                    PickIdle(cells, rl.idleShare01);
                    foreach (var c in _pickScratch)
                    {
                        if (!_score.Cells.TryGetValue(c, out var sc)) continue;
                        Color target = Color.Lerp(HardenedApprox(role, sc.voice), _score.RandomVoiceColor(role), rl.idleAmount);
                        Flash(c, target, periodSec);
                    }
                    break;

                case InterstitialScoreLookConfig.Idle.Twinkle:
                    if (step % period != 0) break;
                    PickIdle(cells, rl.idleShare01);
                    foreach (var c in _pickScratch)
                    {
                        if (!_score.Cells.TryGetValue(c, out var sc)) continue;
                        Flash(c, Color.Lerp(_score.VoiceColor(role, sc.voice), Color.white, rl.idleAmount), 0.3f);
                    }
                    break;

                case InterstitialScoreLookConfig.Idle.Sway:
                {
                    if (step % period != 0) break;
                    int parity = (step / period) & 1;
                    foreach (var c in cells)
                        if ((c.x & 1) == parity && !IsBusy(c) && _gen.TryGetScoreDust(c, out var d))
                            d.PulseBlockSize(1f + rl.idleAmount, 0.05f, periodSec * 0.8f);
                    break;
                }

                case InterstitialScoreLookConfig.Idle.OffbeatTick:
                    if (step % period != period / 2) break;
                    PickIdle(cells, rl.idleShare01);
                    foreach (var c in _pickScratch)
                    {
                        if (!_score.Cells.TryGetValue(c, out var sc)) continue;
                        Flash(c, Color.Lerp(HardenedApprox(role, sc.voice), _score.VoiceColor(role, sc.voice), rl.idleAmount * 2f), 0.12f);
                    }
                    break;
            }
        }
    }

    private void Flash(Vector2Int c, Color color, float seconds)
    {
        if (_gen.TryGetScoreDust(c, out var d)) d.BeginColorFlash(color, seconds);
    }

    // A random share of the role's cells that aren't mid-reaction, into _pickScratch.
    private void PickIdle(List<Vector2Int> cells, float share01)
    {
        _pickScratch.Clear();
        int want = Mathf.Max(1, Mathf.RoundToInt(cells.Count * Mathf.Clamp01(share01)));
        int tries = want * 3;
        while (_pickScratch.Count < want && tries-- > 0)
        {
            var c = cells[Random.Range(0, cells.Count)];
            if (IsBusy(c) || _pickScratch.Contains(c)) continue;
            _pickScratch.Add(c);
        }
    }
}
