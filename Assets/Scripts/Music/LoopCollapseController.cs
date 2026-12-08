using System;

// Owns the "shrink this track's loop by one bin at the next loop boundary" concern.
// Extracted from InstrumentTrack — purely event-driven via DrumTrack.OnLoopBoundary, no
// coroutines, so unlike GravityVoidController this needs no `host: MonoBehaviour`.
/// <summary>The narrow view LoopCollapseController has of its track (InstrumentTrack.ExpansionHost.cs).</summary>
public interface ICollapseHost : ITrackLoopHost
{
    bool IsExpansionPending { get; }
    DrumTrack DrumTrack { get; }
    InstrumentTrackController Controller { get; }
    void ClearBinsAbove(int multiplier);
    void RemoveLoopNotesAtOrAfterStep(int totalSteps);
    void MarkLoopCacheDirtyPending();
    void RecomputeBinsFromLoop();
    void SyncVisualizerAfterCollapse(int totalStepsFallback);
}

public sealed class LoopCollapseController
{
    private readonly ICollapseHost _host;

    private bool _pendingCollapse;
    private int  _collapseTargetMultiplier = 1;
    private bool _hookedBoundaryForCollapse;

    public LoopCollapseController(ICollapseHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    private void UnhookCollapseBoundary()
    {
        var drumTrack = _host.DrumTrack;
        if (!_hookedBoundaryForCollapse || drumTrack == null) return;
        drumTrack.OnLoopBoundary -= OnDrumDownbeat_CommitCollapse;
        _hookedBoundaryForCollapse = false;
    }

    private void OnDrumDownbeat_CommitCollapse()
    {
        if (!_pendingCollapse) { UnhookCollapseBoundary(); return; }

        var drumTrack = _host.DrumTrack;
        var controller = _host.Controller;
        int loopMultiplier = _host.LoopMultiplier;

        int newMult = Math.Clamp(_collapseTargetMultiplier, 1, loopMultiplier);
        if (newMult != loopMultiplier)
        {
            _host.SetLoopMultiplier(newMult);

            // Clear allocation/filled flags above the collapsed width so EffectiveLoopBins won't re-grow.
            _host.ClearBinsAbove(newMult);

            // Bin size (= DrumTrack.totalSteps) × the collapsed width.
            int totalSteps = _host.BinSize * newMult;
            _host.SetTotalSteps(totalSteps);

            // Remove any loop notes that are now outside the audible window
            _host.RemoveLoopNotesAtOrAfterStep(totalSteps);

            _host.MarkLoopCacheDirtyPending();
            _host.RecomputeBinsFromLoop();

            // ---- VISUAL AUTHORITY (subtractive-safe) ----
            // 1) snap the grid to the new leader width immediately (prevents stale X mapping)
            // 2) prune any stale loop-owned markers and re-add missing ones
            _host.SyncVisualizerAfterCollapse(totalSteps);

            // Let controller update other tracks if needed (hash-driven).
            controller?.UpdateVisualizer();

            // Sync DrumTrack._binCount so audio transport and committed-leader queries agree.
            controller?.ResyncLeaderBinsNow();
        }

        _pendingCollapse = false;
        UnhookCollapseBoundary();
        _host.ResetStepCursors();
    }

    /// <summary>
    /// Requests that this track's loop shrink by one bin at the next loop boundary.
    /// Safe to call multiple times — ignored if already at minimum or a collapse is pending.
    /// </summary>
    public void RequestLoopCollapseByOne()
    {
        int loopMultiplier = _host.LoopMultiplier;
        if (loopMultiplier <= 1 || _pendingCollapse || _host.IsExpansionPending) return;
        _collapseTargetMultiplier = loopMultiplier - 1;
        _pendingCollapse = true;

        var drumTrack = _host.DrumTrack;
        if (!_hookedBoundaryForCollapse && drumTrack != null)
        {
            drumTrack.OnLoopBoundary += OnDrumDownbeat_CommitCollapse;
            _hookedBoundaryForCollapse = true;
        }
    }
}
