using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Trapped-note telemetry beyond the [TRAP] launch line (trap difficulty plan, Stage 5; Layer C).
/// Observation only: nothing here changes placement, dust, or energy.
///
///   [TRAP:SETTLE] one line per burst, once every note has been sampled after its arrival tunnel
///                 had time to regrow (landing + regrowDelaySeconds + 1 s). Reports what the
///                 notes are actually sitting in then, against the launch-time prediction.
///   [TRAP:CATCH]  per note (verbose only): predicted and settled cost, seconds since landing,
///                 and the catching ship's energy spent by source since its previous catch.
///   [TRAP:RUN]    one line per motif run (flushed when the next maze is generated): totals,
///                 plus catches of settled-trapped notes with no carve spend since the ship's
///                 previous catch — evidence on whether one-cell pockets beside open space are
///                 touchable without carving (docs/audits/TRAPPED_NOTES_AUDIT.md §8.6–8.7).
/// </summary>
public static class TrapTelemetry
{
    private sealed class NoteRec
    {
        public Collectable note;
        public string track;
        public int burstId;
        public Vector2Int cell;
        public ExtractionKind predKind;
        public float predCost;
        public float landTime = -1f;
        public bool settled;
        public ExtractionKind settledKind;
        public float settledCost;
        public bool caught;
    }

    private sealed class BurstRec
    {
        public string motif, track;
        public int burstId;
        public readonly List<NoteRec> notes = new();
        public bool allLaunched, logged;
    }

    private sealed class RunStats
    {
        public string motif;
        public int launched, predTrapped, settledN, settledTrapped, settledSealed, caught, caughtTrapped, caughtTrappedNoCarve, caughtThroughDust, padPlanned, padded, sealedLanded;
        public float predCost, settledCost, caughtPredCost;
        public readonly float[] spent = new float[6];
        public float refunded;
    }

    private static readonly Dictionary<Collectable, NoteRec> s_notes = new();
    private static readonly Dictionary<(string, int), BurstRec> s_bursts = new();
    private static readonly Dictionary<Vehicle, float[]> s_lastCatchSpent = new();
    private static readonly Dictionary<Vehicle, float> s_lastCatchRefund = new();
    private static RunStats s_run = new();
    private static readonly int SourceCount = System.Enum.GetValues(typeof(EnergySource)).Length;

    /// <summary>How long after landing a note is sampled for [TRAP:SETTLE].</summary>
    public static float SettleDelaySeconds
    {
        get
        {
            var dust = GameRefs.Dust;
            float regrow = dust != null && dust.config != null ? dust.config.regrowDelaySeconds : 3f;
            return regrow + 1f;
        }
    }

    public static bool IsTracked(Collectable c) => c != null && s_notes.ContainsKey(c);

    /// <summary>Spawner: a note left the burst origin toward <paramref name="cell"/> (launch-time measurement).</summary>
    public static void OnLaunch(Collectable c, string motif, string track, int burstId, Vector2Int cell, ExtractionSample predicted)
    {
        if (c == null) return;
        if (string.IsNullOrEmpty(s_run.motif)) s_run.motif = motif;
        var key = (track, burstId);
        if (!s_bursts.TryGetValue(key, out var b))
            s_bursts[key] = b = new BurstRec { motif = motif, track = track, burstId = burstId };
        var rec = new NoteRec
        {
            note = c, track = track, burstId = burstId, cell = cell,
            predKind = predicted.kind, predCost = TrapTargetPlacer.CostOf(predicted),
        };
        b.notes.Add(rec);
        s_notes[c] = rec;
        s_run.launched++;
        if (predicted.IsTrapped) { s_run.predTrapped++; s_run.predCost += rec.predCost; }
    }

    /// <summary>Collectable: a trap note sealed on landing; <paramref name="padded"/> of
    /// <paramref name="planned"/> enclosure pads grew (the rest were blocked by then).</summary>
    public static void OnPadded(Collectable c, int planned, int padded)
    {
        s_run.sealedLanded++;
        s_run.padPlanned += Mathf.Max(0, planned);
        s_run.padded += Mathf.Max(0, padded);
    }

    /// <summary>Spawner: the burst's last note has launched.</summary>
    public static void OnBurstLaunched(string track, int burstId)
    {
        if (s_bursts.TryGetValue((track, burstId), out var b)) { b.allLaunched = true; TryLogSettle(b); }
    }

    /// <summary>Collectable: the arrival flight landed.</summary>
    public static void OnLanded(Collectable c)
    {
        if (c != null && s_notes.TryGetValue(c, out var r)) r.landTime = Time.time;
    }

    /// <summary>Collectable: sampled after the arrival tunnel had time to regrow.</summary>
    public static void OnSettled(Collectable c, Vector2Int cell, ExtractionSample s)
    {
        if (c == null || !s_notes.TryGetValue(c, out var r) || r.settled || r.caught) return;
        r.settled = true;
        r.cell = cell;
        r.settledKind = s.kind;
        r.settledCost = TrapTargetPlacer.CostOf(s);
        s_run.settledN++;
        if (s.IsTrapped)
        {
            s_run.settledTrapped++;
            s_run.settledCost += r.settledCost;
            if (s.kind == ExtractionKind.SealedPocket) s_run.settledSealed++;
        }
        if (s_bursts.TryGetValue((r.track, r.burstId), out var b)) TryLogSettle(b);
    }

    /// <summary>Collectable: a ship caught the note (before the energy reward is paid).</summary>
    public static void OnCaught(Collectable c, Vehicle v)
    {
        if (c == null || !s_notes.TryGetValue(c, out var r) || r.caught) return;
        r.caught = true;

        float[] now = new float[SourceCount];
        float[] delta = new float[SourceCount];
        float refundNow = 0f, refundDelta = 0f;
        if (v != null)
        {
            s_lastCatchSpent.TryGetValue(v, out var prev);
            for (int i = 0; i < SourceCount; i++)
            {
                now[i] = v.GetEnergySpent((EnergySource)i);
                delta[i] = now[i] - (prev != null ? prev[i] : 0f);
                s_run.spent[i] += delta[i];
            }
            refundNow = v.EnergyRefundedByCarve;
            s_lastCatchRefund.TryGetValue(v, out float prevRefund);
            refundDelta = refundNow - prevRefund;
            s_run.refunded += refundDelta;
            s_lastCatchSpent[v] = now;
            s_lastCatchRefund[v] = refundNow;
        }

        // Was the note's cell still dust at the moment of the catch? True = the ship reached it
        // through dust without digging it out (sealed notes have pickup off, so expect 0).
        bool throughDust = false;
        var gfm = GameFlowManager.Instance;
        var dust = gfm != null ? gfm.dustGenerator : null;
        var drums = c.assignedInstrumentTrack != null ? c.assignedInstrumentTrack.drumTrack : null;
        if (dust != null && drums != null)
            throughDust = dust.HasDustAt(drums.WorldToGridPosition(c.transform.position));
        if (throughDust) s_run.caughtThroughDust++;

        // Settled state if sampled, else the launch prediction.
        var kind = r.settled ? r.settledKind : r.predKind;
        float cost = r.settled ? r.settledCost : r.predCost;
        bool trapped = kind == ExtractionKind.Buried || kind == ExtractionKind.SealedPocket;
        float carveSpend = delta[(int)EnergySource.PlowCarve] + delta[(int)EnergySource.HullChip] + delta[(int)EnergySource.BoostContact];
        s_run.caught++;
        s_run.caughtPredCost += r.predCost;
        if (trapped && r.settled)
        {
            s_run.caughtTrapped++;
            if (carveSpend <= 0.0001f) s_run.caughtTrappedNoCarve++;
        }

        if (GameFlowManager.VerboseLogging)
        {
            var sb = new StringBuilder(160);
            sb.Append($"[TRAP:CATCH] track={r.track} burstId={r.burstId} cell={r.cell} ");
            sb.Append($"predKind={r.predKind} predCost={r.predCost:0.0} ");
            sb.Append(r.settled ? $"settledKind={r.settledKind} settledCost={r.settledCost:0.0} " : "settled=no ");
            sb.Append($"sinceLand={(r.landTime >= 0f ? Time.time - r.landTime : -1f):0.0}s ship={(v != null ? v.name : "?")} spent[");
            for (int i = 0; i < SourceCount; i++) sb.Append($"{(i > 0 ? " " : "")}{(EnergySource)i}={delta[i]:0.00}");
            sb.Append($"] carveRefund={refundDelta:0.00} carveSpend={carveSpend:0.00} throughDust={throughDust}");
            Debug.Log(sb.ToString());
        }

        if (s_bursts.TryGetValue((r.track, r.burstId), out var b)) TryLogSettle(b);
    }

    private static void TryLogSettle(BurstRec b)
    {
        if (b.logged || !b.allLaunched) return;
        int done = 0, settled = 0, caughtFirst = 0, gone = 0, trapped = 0, sealedN = 0, predTrapped = 0, becameFree = 0, becameTrapped = 0;
        float cost = 0f, predCost = 0f;
        foreach (var r in b.notes)
        {
            bool isGone = r.note == null && !r.settled && !r.caught;
            if (!(r.settled || r.caught || isGone)) continue;
            done++;
            if (isGone) { gone++; continue; }
            if (!r.settled) { caughtFirst++; continue; }
            settled++;
            bool predT = r.predKind == ExtractionKind.Buried || r.predKind == ExtractionKind.SealedPocket;
            bool nowT = r.settledKind == ExtractionKind.Buried || r.settledKind == ExtractionKind.SealedPocket;
            if (predT) { predTrapped++; predCost += r.predCost; }
            if (nowT) { trapped++; cost += r.settledCost; }
            if (r.settledKind == ExtractionKind.SealedPocket) sealedN++;
            if (predT && !nowT) becameFree++;
            if (!predT && nowT) becameTrapped++;
        }
        if (done < b.notes.Count) return;
        b.logged = true;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[TRAP:SETTLE] motif={b.motif} track={b.track} burstId={b.burstId} notes={b.notes.Count} " +
                  $"settled={settled} caughtBeforeSettle={caughtFirst} gone={gone} " +
                  $"predTrapped={predTrapped} trapped={trapped} sealed={sealedN} " +
                  $"becameFree={becameFree} becameTrapped={becameTrapped} " +
                  $"predCost={predCost:0.0} cost={cost:0.0} after={SettleDelaySeconds:0.0}s");
        s_bursts.Remove((b.track, b.burstId));
        // Caught notes are finished; settled ones stay tracked until caught ([TRAP:CATCH]).
        foreach (var r in b.notes) if (r.note != null && r.caught) s_notes.Remove(r.note);
    }

    /// <summary>Logs [TRAP:RUN] for the motif run that just ended and starts a fresh one.</summary>
    public static void FlushRun(string reason)
    {
        var r = s_run;
        if (r.launched > 0 && GameFlowManager.VerboseLogging)
        {
            var sb = new StringBuilder(200);
            sb.Append($"[TRAP:RUN] motif={r.motif ?? "?"} reason={reason} launched={r.launched} ");
            sb.Append($"predTrapped={r.predTrapped} predCost={r.predCost:0.0} ");
            sb.Append($"settled={r.settledN} settledTrapped={r.settledTrapped} settledSealed={r.settledSealed} settledCost={r.settledCost:0.0} ");
            sb.Append($"caught={r.caught} caughtTrapped={r.caughtTrapped} caughtTrappedNoCarve={r.caughtTrappedNoCarve} caughtThroughDust={r.caughtThroughDust} sealedLanded={r.sealedLanded} padded={r.padded}/{r.padPlanned} caughtPredCost={r.caughtPredCost:0.0} spent[");
            for (int i = 0; i < SourceCount; i++) sb.Append($"{(i > 0 ? " " : "")}{(EnergySource)i}={r.spent[i]:0.0}");
            sb.Append($"] carveRefund={r.refunded:0.0}");
            Debug.Log(sb.ToString());
        }
        s_run = new RunStats();
        s_notes.Clear();
        s_bursts.Clear();
        // Per-ship catch baselines carry over: the next run's first catch measures from the last.
    }
}
