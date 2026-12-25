using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ownership: PathChoiceCoordinator may mutate only the path-choice interstitial (growing the
/// choice maze, tracking exit triggers, picking a winner, redirecting other vehicles, and
/// handing off to PhaseTransitionManager/SceneFlowCoordinator once a path is chosen).
/// </summary>
public sealed class PathChoiceCoordinator
{
    private readonly GameFlowManager _gameFlow;
    private readonly SessionStateCoordinator _session;
    private readonly SceneFlowCoordinator _sceneFlow;

    private readonly List<MazePathExit> _allExits = new();
    // Sealed markers for phase exits that aren't unlocked yet (docs/audits/LEGIBILITY_AUDIT.md E2).
    private readonly List<PathExitLockedStub> _lockedStubs = new();
    private MazePathExit _winnerExit;
    private Vehicle _winnerVehicle;
    // MotifIndex rides along because slots in a phase can share a motifId (copied assets); see IsPlayed.
    private HashSet<(string phaseId, string motifId, int motifIndex)> _playedKeys = new();

    public PathChoiceCoordinator(GameFlowManager gameFlow, SessionStateCoordinator session, SceneFlowCoordinator sceneFlow)
    {
        _gameFlow = gameFlow;
        _session = session;
        _sceneFlow = sceneFlow;
    }

    /// <summary>
    /// Called between the ring spin-off and the next motif. If the motif maze offers no move at
    /// all, falls straight through to the existing linear path unchanged. Otherwise grows a
    /// blind interstitial maze with one exit per open maze direction (a single exit is just a
    /// one-way corridor) and waits for a vehicle to reach one before resuming.
    /// </summary>
    public IEnumerator RunPathChoiceAndAdvance()
    {
        // The bottom exit sits right on the NoteViz "Line of Ascent"; nothing ascends during the
        // interstitial, so hide it for the duration and always restore it (idempotent).
        var ascension = Object.FindAnyObjectByType<NoteAscensionDirector>();
        ascension?.SetAscentLineVisible(false);
        yield return _gameFlow.StartCoroutine(RunPathChoiceAndAdvanceInner());
        _gameFlow.Records.ReleaseRecordExitZoom("path choice over"); // idempotent backstop
        _sceneFlow.EndNarrationFade(); // idempotent backstop
        DestroyLockedStubs(); // idempotent; covers every exit path out of the inner routine
        ascension?.SetAscentLineVisible(true);
    }

    private IEnumerator RunPathChoiceAndAdvanceInner()
    {
        var ptm = _gameFlow.phaseTransitionManager;
        var dust = _gameFlow.dustGenerator;
        var drums = _gameFlow.activeDrumTrack;

        if (ptm == null || dust == null || drums == null)
        {
            _gameFlow.Records.ReleaseRecordExitZoom("no interstitial");
            yield return _gameFlow.StartCoroutine(_sceneFlow.StartNextMotifInPhase());
            yield break;
        }

        // Phase exits (Up/Down) come from the motif maze; in-phase exits (Right/Left) are the next
        // two motifs forward (see PickForwardMotifs). Each sits on the screen edge matching its
        // direction. Only a library with nothing to move to skips the interstitial.
        _playedKeys = new HashSet<(string, string, int)>();
        foreach (var r in RingSessionStore.LoadAllRingsFromDisk())
            _playedKeys.Add((r.PhaseId, r.MotifId, r.MotifIndex));

        var mazeExits = ptm.GetMazeExits();

        // Phase-change exits (Up/Down) only appear once EVERY motif of the current phase has a
        // recorded ring. (The tutorial phase has one motif, so its Up road opens right away.)
        // Those held back by this rule (not the permanent phase-1 Down rule below) still get a
        // sealed stub on their edge once the interstitial is up — see SpawnLockedStubs.
        var lockedPhaseDirs = new List<MazeArm>();
        if (!AllMotifsRecordedInPhase(ptm))
        {
            foreach (var e in mazeExits)
            {
                bool phaseDir = e.Dir == MazeArm.Up || e.Dir == MazeArm.Down;
                bool permanentlyClosed = e.Dir == MazeArm.Down && ptm.CurrentPhaseIndex <= 1;
                if (phaseDir && !permanentlyClosed && !lockedPhaseDirs.Contains(e.Dir))
                    lockedPhaseDirs.Add(e.Dir);
            }
            mazeExits.RemoveAll(e => e.Dir == MazeArm.Up || e.Dir == MazeArm.Down);
        }

        // No travelling back out of phase 1: MotifMazeGraph's inward move from phase 1 wraps to
        // the outermost orbit (and the tutorial below it is gone once played). Scoped here, not
        // in the graph, because PhaseLibraryCarousel browses with that same graph.
        if (ptm.CurrentPhaseIndex <= 1)
            mazeExits.RemoveAll(e => e.Dir == MazeArm.Down);

        // Within a phase the interstitial only moves forward: Right = next motif, Left = the one
        // after. The graph's Left/Right are ring neighbours (Left from motif 0 wraps to the last
        // motif), which suits the carousel but not progression, so they're replaced here.
        if (ptm.CurrentPhaseIndex >= 1)
        {
            mazeExits.RemoveAll(e => e.Dir == MazeArm.Left || e.Dir == MazeArm.Right);
            var forward = PickForwardMotifs(ptm);
            if (forward.Count > 0) mazeExits.Add(new MotifMazeGraph.Exit(MazeArm.Right, ptm.CurrentPhaseIndex, forward[0]));
            if (forward.Count > 1) mazeExits.Add(new MotifMazeGraph.Exit(MazeArm.Left, ptm.CurrentPhaseIndex, forward[1]));
        }

        // A phase with no recorded ring starts at its start: retarget Up/Down from the graph's
        // position-mapped motif to that phase's first playable one (same rule as the carousel,
        // MotifMazeGraph.ResolveMotif — this graph treats every motif as completed, so it can't).
        for (int i = 0; i < mazeExits.Count; i++)
        {
            var e = mazeExits[i];
            if ((e.Dir != MazeArm.Up && e.Dir != MazeArm.Down) || IsPhaseVisited(e.Phase)) continue;
            int count = ptm.PeekMotifCount(e.Phase);
            for (int m = 0; m < count; m++)
            {
                if (!IsPlayableSlot(ptm, e.Phase, m)) continue;
                mazeExits[i] = new MotifMazeGraph.Exit(e.Dir, e.Phase, m);
                break;
            }
        }

        if (mazeExits.Count == 0)
        {
            yield return _gameFlow.StartCoroutine(_sceneFlow.StartNextMotifInPhase());
            yield break;
        }

        var targets = new List<ExitTarget>(mazeExits.Count);
        foreach (var e in mazeExits)
            targets.Add(new ExitTarget(MotifMaze.SideOf(e.Dir), e.Phase, e.Motif, ClassifyExit(e)));

        yield return _gameFlow.StartCoroutine(RunExitsAndAdvance(targets, lockedPhaseDirs, spawnWisp: true,
            onNoExits: () => _sceneFlow.StartNextMotifInPhase()));
    }

    // The motif the players just finished (BridgeCoordinator adds its snapshot before the path
    // choice) as a playback plan: the score maze draws its walls from it. Null = blind Tunnels.
    private RingPlaybackPlan BuildFinishedMotifPlan(PhaseTransitionManager ptm)
    {
        var snaps = _gameFlow.BridgeFlow != null ? _gameFlow.BridgeFlow.MotifSnapshots : null;
        if (snaps == null || snaps.Count == 0 || ptm == null || ptm.Library == null) return null;
        try { return RingPlaybackPlan.Build(snaps[snaps.Count - 1], ptm.Library); }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[MAZE:SCORE] Could not build the finished motif's plan; using Tunnels. {e.Message}");
            return null;
        }
    }

    private readonly struct ExitTarget
    {
        public readonly BoundaryWrap.BoundarySide Side;
        public readonly int Phase, Motif;
        public readonly PathExitKind Kind;
        public ExitTarget(BoundaryWrap.BoundarySide side, int phase, int motif, PathExitKind kind)
        { Side = side; Phase = phase; Motif = motif; Kind = kind; }
    }

    // Shared tail of every path choice: interstitial maze with one exit per target, wait for a
    // vehicle to take one, carry everyone out, start the chosen motif.
    private IEnumerator RunExitsAndAdvance(List<ExitTarget> targets, List<MazeArm> lockedPhaseDirs,
        bool spawnWisp, System.Func<IEnumerator> onNoExits)
    {
        var ptm = _gameFlow.phaseTransitionManager;
        var dust = _gameFlow.dustGenerator;
        var drums = _gameFlow.activeDrumTrack;

        bool prevWrap = Boundaries.WrapEnabled;
        Boundaries.SetWrapEnabled(false); // no accidental screen-wrap through a tunnel mouth

        var vehicleCells = new List<Vector2Int>();
        float widestVehicleRadiusWorld = 0f;
        foreach (var v in _gameFlow.GetVehicles())
        {
            if (v == null || !v.isActiveAndEnabled) continue;
            vehicleCells.Add(drums.WorldToGridPosition(v.transform.position));
            widestVehicleRadiusWorld = Mathf.Max(widestVehicleRadiusWorld, v.GetColliderBoundingRadiusWorld());
        }

        // Corridor width is authored in grid cells, but a cell's world size is
        // resolution-dependent (DrumTrackGridMapper.GetTileDiameterWorld()) while ship size is
        // fixed in world units — so the width has to be derived from the widest active ship at
        // generation time, not a flat cell count, or it can end up narrower than a ship's hull
        // at some grid resolutions. See Vehicle.Plow.cs's identical collider-to-cells pattern.
        float cellWorld = Mathf.Max(0.01f, drums.GetCellWorldSize());
        float clearanceWorld = widestVehicleRadiusWorld * 2f + cellWorld * 0.3f; // ship diameter + margin
        int minCorridorWidthCells = Mathf.Max(3, Mathf.CeilToInt(clearanceWorld / cellWorld));

        // GenerateInterstitialMaze always modulates at a fixed busyness01=0.5 (see its
        // busyness01Override below), so grow the authored width until the modulated result
        // still clears the widest active ship, instead of assuming the ~0.95x factor away
        // (Tunnels width is the one knob not neutral at 0.5; see MazeDensityModulation).
        int corridorWidth = minCorridorWidthCells;
        while (MazeDensityModulation.TunnelsCorridorWidth(corridorWidth, 0.5f) < minCorridorWidthCells)
            corridorWidth++;

        var pattern = ScriptableObject.CreateInstance<MazePatternConfig>();
        pattern.patternType = MazePatternType.Tunnels;
        pattern.tunnels.corridorWidth = corridorWidth;
        pattern.tunnels.corridorStep = corridorWidth + 3; // thick-dust walls around the vehicle
        pattern.porousBorder.exitCount = targets.Count;
        pattern.porousBorder.topBottomCenterBand = _gameFlow.PathExitConfig.topBottomExitCenterBand;
        foreach (var t in targets)
            pattern.porousBorder.exitSides.Add(t.Side);

        _allExits.Clear();
        _winnerExit = null;
        _winnerVehicle = null;

        List<CosmicDustGenerator.PathExitInfo> exitInfos = null;
        yield return _gameFlow.StartCoroutine(dust.GenerateInterstitialMaze(
            vehicleCells, pattern, totalSpawnDuration: 1.0f,
            onExitsComputed: infos => exitInfos = infos,
            scorePlan: BuildFinishedMotifPlan(ptm)));

        // The players now stand in the interstitial maze: the collected record's exit spotlight
        // lifts and everything fades back in (RecordRecovery.cs).
        _gameFlow.Records.ReleaseRecordExitZoom("interstitial maze grown");

        Object.Destroy(pattern);

        if (exitInfos == null || exitInfos.Count == 0)
        {
            Boundaries.SetWrapEnabled(prevWrap);
            yield return _gameFlow.StartCoroutine(onNoExits());
            yield break;
        }

        // Match by edge, not list order: the generator reports one exit per requested side.
        foreach (var target in targets)
        {
            var side = target.Side;
            int infoIdx = exitInfos.FindIndex(i => i.Side == side);
            if (infoIdx < 0) continue;
            _allExits.Add(CreateExitTrigger(drums, exitInfos[infoIdx], target.Phase, target.Motif, target.Kind));
        }

        if (spawnWisp) SpawnWisp(drums, vehicleCells, ptm);
        if (lockedPhaseDirs != null) SpawnLockedStubs(drums, lockedPhaseDirs, ptm);

        var exitAnchors = new List<Vector2Int>(_allExits.Count);
        foreach (var e in _allExits) exitAnchors.Add(e.AnchorCell);
        _laneRadiusCells = Mathf.Max(1, Mathf.CeilToInt(widestVehicleRadiusWorld / cellWorld));
        dust.SetTravelCorridors(vehicleCells, exitAnchors, radiusCells: _laneRadiusCells);

        // The record animation is over, the ships are steerable and the exits are open.
        TutorialEvents.RaiseInterstitialMazeReady();
        float approachWorld = _gameFlow.PathExitConfig.approachDistanceCells * cellWorld;
        bool approached = false;
        while (_winnerExit == null && !_session.AllPlayersOutOfEnergy())
        {
            if (!approached && AnyVehicleNearExit(approachWorld))
            {
                approached = true;
                TutorialEvents.RaiseNextMotifPortalApproached();
            }
            yield return null;
        }

        if (_winnerExit == null)
        {
            // Every player ran out of energy before reaching an exit — bail out of the path
            // choice instead of hanging forever, so the deferred game-over check (suppressed
            // while GhostCycleInProgress is true) can fire once BridgeCoordinator clears it.
            foreach (var exit in _allExits)
                if (exit != null) Object.Destroy(exit.gameObject);
            _allExits.Clear();
            ResolveWispAtMazeEnd(null);
            dust.EndInterstitialScore();
            Boundaries.SetWrapEnabled(prevWrap);
            yield break;
        }

        yield return _gameFlow.StartCoroutine(RedirectLosersAndAdvance(vehicleCells, dust, drums));
        dust.EndInterstitialScore(); // idempotent; the next maze's ClearMaze also ends it

        Boundaries.SetWrapEnabled(prevWrap);
    }

    private bool AnyVehicleNearExit(float distanceWorld)
    {
        foreach (var v in _gameFlow.GetVehicles())
        {
            if (v == null || !v.isActiveAndEnabled) continue;
            foreach (var e in _allExits)
                if (e != null && Vector2.Distance(v.transform.position, e.Geometry.Center) <= distanceWorld)
                    return true;
        }
        return false;
    }

    // Called by MazePathExit.OnTriggerEnter2D. First vehicle to reach any exit wins; every other
    // exit's collider is disabled in the same call so no later same-frame trigger can race it.
    public void OnVehicleReachedExit(MazePathExit exit, Vehicle vehicle)
    {
        if (_winnerExit != null) return;
        _winnerExit = exit;
        _winnerVehicle = vehicle;

        exit.BeginSwallow();
        foreach (var e in _allExits)
            if (e != exit) e.SetSealed(true);
        DestroyLockedStubs();
        TutorialEvents.RaiseNextMotifPortalEntered();
    }

    // ── Locked phase-exit dust gates (docs/audits/LEGIBILITY_AUDIT.md E2) ───────────────────────────
    // The dust wall across the centre band of a locked Up/Down edge — exactly where that road
    // would open (same topBottomExitCenterBand the real exits use) — shimmers, harder with each
    // motif recorded in the phase.
    private const int kGateDepthCells = 3;
    private static readonly Color kLockedGateColor = new Color(0.82f, 0.82f, 0.9f, 1f);

    private void SpawnLockedStubs(DrumTrack drums, List<MazeArm> lockedDirs, PhaseTransitionManager ptm)
    {
        DestroyLockedStubs();
        var dust = _gameFlow.dustGenerator;
        if (lockedDirs == null || lockedDirs.Count == 0 || drums == null || dust == null) return;

        int w = drums.GetSpawnGridWidth(), h = drums.GetSpawnGridHeight();
        if (w <= 0 || h <= 0) return;

        float band = _gameFlow.PathExitConfig != null ? Mathf.Clamp01(_gameFlow.PathExitConfig.topBottomExitCenterBand) : 1f / 3f;
        int half = Mathf.Max(1, Mathf.RoundToInt(w * band * 0.5f));
        int cx = w / 2;

        CountRecordedInPhase(ptm, out int recorded, out int total);
        foreach (var dir in lockedDirs)
        {
            bool top = MotifMaze.SideOf(dir) == BoundaryWrap.BoundarySide.Top;
            var cells = new List<Vector2Int>();
            for (int d = 0; d < kGateDepthCells; d++)
            {
                int y = top ? h - 1 - d : d;
                for (int x = Mathf.Max(0, cx - half); x <= Mathf.Min(w - 1, cx + half); x++)
                    cells.Add(new Vector2Int(x, y));
            }
            _lockedStubs.Add(PathExitLockedStub.Create(dust, cells, recorded, total, kLockedGateColor));
        }
    }

    private void DestroyLockedStubs()
    {
        foreach (var s in _lockedStubs)
            if (s != null) Object.Destroy(s.gameObject);
        _lockedStubs.Clear();
    }

    // Library slots that can actually be played: a motif with no roleNoteConfigs has no tracks and
    // never spawns a Star, so it's treated like an empty slot (never offered, never blocks the phase).
    private readonly HashSet<string> _warnedUnplayable = new HashSet<string>();
    private bool IsPlayableSlot(PhaseTransitionManager ptm, int phase, int motifIndex)
    {
        var m = ptm.PeekMotif(phase, motifIndex);
        if (m == null) return false;
        if (m.IsPlayable) return true;
        if (_warnedUnplayable.Add(m.motifId))
            Debug.LogWarning($"[PATH] skipping unplayable motif '{m.motifId}' (no roleNoteConfigs)");
        return false;
    }

    private void CountRecordedInPhase(PhaseTransitionManager ptm, out int recorded, out int total)
    {
        recorded = 0; total = 0;
        int phase = ptm.CurrentPhaseIndex;
        int count = ptm.PeekMotifCount(phase);
        for (int i = 0; i < count; i++)
        {
            if (!IsPlayableSlot(ptm, phase, i)) continue; // empty library slot
            total++;
            if (IsPlayed(phase, i)) recorded++;
        }
    }

    // Wisp the current interstitial spawned (null once consumed/destroyed/carried).
    private Wisp _wisp;

    // Spawns one wisp (not one per exit) targeting the "correct" exit — see PickWispExit. Touching
    // the wisp never resolves the choice itself, only OnVehicleReachedExit does that.
    private void SpawnWisp(DrumTrack drums, List<Vector2Int> vehicleCells, PhaseTransitionManager ptm)
    {
        var prefab = _gameFlow.WispPrefab;
        if (prefab == null || _allExits.Count == 0 || vehicleCells.Count == 0) return;

        var targetExit = PickWispExit();
        if (targetExit == null) return;

        // Resolve the bridging sample from the motif the assigned exit leads into (not the
        // outgoing motif). Falls back to the current motif if the peek misses.
        MotifProfile targetMotif = ptm.PeekMotif(targetExit.TargetPhaseIndex, targetExit.TargetMotifIndex) ?? ptm.currentMotif;

        // The wisp appears where the finished record just vanished (nearest open cell).
        var rings = _gameFlow.GetMotifRingGlyphApplicator();
        Vector2Int? recordCell = rings != null && rings.TryTakeLastRecordVanishPos(out var recordPos)
            ? drums.WorldToGridPosition(recordPos)
            : (Vector2Int?)null;

        var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
        bool placed = go.TryGetComponent<Wisp>(out var wisp) &&
                      wisp.Initialize(drums, vehicleCells[0], targetExit.AnchorCell, targetMotif,
                                      targetExit.TargetPhaseIndex, targetExit.TargetMotifIndex,
                                      recordCell);
        if (!placed)
        {
            Object.Destroy(go);
            return;
        }

        _wisp = wisp;
        if (GameFlowManager.VerboseLogging) Debug.Log($"[Wisp] assigned to {targetExit.Side} exit -> phase {targetExit.TargetPhaseIndex} motif {targetExit.TargetMotifIndex} kind={targetExit.Kind}");
    }

    // The wisp leads toward the path that hasn't been explored in this phase (Right = next motif
    // forward, preferred over Left = the one after). Once the phase is exhausted it leads to the next-phase (Up) exit.
    private MazePathExit PickWispExit()
    {
        var rightSide = MotifMaze.SideOf(MazeArm.Right);
        var upSide = MotifMaze.SideOf(MazeArm.Up);

        MazePathExit unexploredRight = null, unexploredOther = null, up = null, any = null;
        foreach (var e in _allExits)
        {
            if (e == null) continue;
            any ??= e;
            if (e.Kind == PathExitKind.NewMotif)
            {
                if (e.Side == rightSide) unexploredRight ??= e;
                else unexploredOther ??= e;
            }
            else if (e.Kind == PathExitKind.NewPhase && e.Side == upSide)
                up ??= e;
        }
        return unexploredRight ?? unexploredOther ?? up ?? any;
    }

    // Called once the winning exit is known and the maze is about to be left behind. An uncaught
    // wisp rides along only if the player took the exit it was leading toward.
    private void ResolveWispAtMazeEnd(MazePathExit winnerExit)
    {
        var wisp = _wisp;
        _wisp = null;
        if (wisp == null) return;

        if (winnerExit != null && wisp.IsAssignedTo(winnerExit.TargetPhaseIndex, winnerExit.TargetMotifIndex))
            wisp.CarryOverToNextMotif();
        else
            wisp.Dismiss();
    }

    private MazePathExit CreateExitTrigger(DrumTrack drums, CosmicDustGenerator.PathExitInfo info, int phaseIdx, int motifIdx, PathExitKind kind)
    {
        var geo = BuildGeometry(drums, info);

        var go = new GameObject($"PathExit_{info.Side}_{info.AnchorCell.x}_{info.AnchorCell.y}");
        go.transform.position = geo.Center;

        // Particle lane and carry-out line come from `geo`. The capture trigger is deliberately
        // smaller than that lane: flush with the wall face, centred on the road, only
        // triggerDepthCells deep and triggerWidthFraction of the opening wide — so ships flying
        // past a side exit (e.g. on the way to the top one) don't get captured by brushing it.
        var exitCfg = _gameFlow.PathExitConfig;
        float cellSize = Mathf.Max(0.01f, drums.GetCellWorldSize());
        float trigDepth = Mathf.Max(cellSize * 0.5f, exitCfg.triggerDepthCells * cellSize);
        float trigWidth = Mathf.Max(cellSize * 0.5f, geo.OpeningWidth * exitCfg.triggerWidthFraction);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = geo.HorizontalWall
            ? new Vector2(trigWidth, trigDepth)
            : new Vector2(trigDepth, trigWidth);
        col.offset = geo.Inward * (trigDepth * 0.5f);

        var targetMotif = _gameFlow.phaseTransitionManager.PeekMotif(phaseIdx, motifIdx);
        var visualInstance = PathExitParticleBuilder.Build(
            geo, kind, targetMotif?.GetActiveRoleColors(), _gameFlow.PathExitConfig, go.transform);

        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[PathExit] {info.Side} -> phase {phaseIdx} motif {motifIdx} ('{targetMotif?.name}') kind={kind}");

        var exit = go.AddComponent<MazePathExit>();
        exit.Configure(this, info.AnchorCell, new List<Vector2Int>(info.GapCells), info.Side, phaseIdx, motifIdx,
            geo, visualInstance, _gameFlow.PathExitConfig.sealFadeSeconds, kind);
        return exit;
    }

    // One geometry for the whole exit. Center is the midpoint of the gap cells along the wall
    // (NOT info.AnchorCell, which is just group[0]) snapped onto the physical wall face; the
    // opening width is the gap span widened by the carve radius, i.e. what is actually passable.
    private PathExitGeometry BuildGeometry(DrumTrack drums, CosmicDustGenerator.PathExitInfo info)
    {
        float cellSize = Mathf.Max(0.01f, drums.GetCellWorldSize());

        Vector2 min = drums.GridToWorldPosition(info.GapCells[0]);
        Vector2 max = min;
        foreach (var gc in info.GapCells)
        {
            Vector2 wp = drums.GridToWorldPosition(gc);
            min = Vector2.Min(min, wp);
            max = Vector2.Max(max, wp);
        }

        bool horizontalWall = info.Side == BoundaryWrap.BoundarySide.Top || info.Side == BoundaryWrap.BoundarySide.Bottom;
        int n = info.GapCells.Count;

        // Real tangential cell pitch, measured between gap cells (the grid's x/y tiles differ
        // slightly, so GetCellWorldSize() alone would be a few percent off along the wall).
        float pitch = cellSize;
        if (n > 1)
        {
            float span = horizontalWall ? max.x - min.x : max.y - min.y;
            pitch = Mathf.Max(cellSize * 0.5f, span / (n - 1));
        }

        int passRadius = Mathf.Max(1, info.PassRadiusCells);
        float opening = (n + 2 * passRadius) * pitch;
        float depth = Mathf.Max(cellSize, _gameFlow.PathExitConfig.captureDepthCells * cellSize);
        return PathExitGeometryFactory.Create(info.Side, (min + max) * 0.5f, opening, depth,
            _gameFlow.PathExitConfig.leftRightExitInset);
    }

    // ── Exit kind (revisit / new motif / new phase) ───────────────────────────

    private bool IsPlayed(int phaseIdx, int motifIdx)
    {
        var ptm = _gameFlow.phaseTransitionManager;
        var motif = ptm.PeekMotif(phaseIdx, motifIdx);
        var phaseId = ptm.PeekPhaseId(phaseIdx);
        if (motif == null || phaseId == null) return false;

        // Slots sharing a motifId (a copied asset whose id wasn't changed) are told apart by the
        // saved ring's MotifIndex — same rule as PhaseLibraryCarousel.FindSnapshot. A unique id
        // matches on id alone so rings survive a motif reorder.
        int sharing = 0;
        int count = ptm.PeekMotifCount(phaseIdx);
        for (int i = 0; i < count; i++)
            if (ptm.PeekMotif(phaseIdx, i)?.motifId == motif.motifId) sharing++;

        foreach (var key in _playedKeys)
        {
            if (key.phaseId != phaseId || key.motifId != motif.motifId) continue;
            if (sharing > 1 && key.motifIndex != motifIdx) continue;
            return true;
        }
        return false;
    }

    // The next motifs forward round the current phase, in order. Motifs ahead of the current one
    // are offered played or not; once the walk wraps past the end only unplayed ones qualify, so
    // the last motif leads back to anything skipped (or to nothing, leaving just the phase exit).
    private List<int> PickForwardMotifs(PhaseTransitionManager ptm, int max = 2)
    {
        var picks = new List<int>(max);
        int phase = ptm.CurrentPhaseIndex;
        int cur = ptm.currentMotifIndex;
        int count = ptm.PeekMotifCount(phase);
        if (cur < 0 || count <= 1) return picks;

        for (int k = 1; k < count && picks.Count < max; k++)
        {
            int j = (cur + k) % count;
            if (!IsPlayableSlot(ptm, phase, j)) continue; // empty library slot
            bool wrapped = j < cur;
            if (wrapped && IsPlayed(phase, j)) continue;
            picks.Add(j);
        }
        return picks;
    }

    private bool AllMotifsRecordedInPhase(PhaseTransitionManager ptm)
    {
        int phase = ptm.CurrentPhaseIndex;
        int count = ptm.PeekMotifCount(phase);
        for (int i = 0; i < count; i++)
        {
            if (!IsPlayableSlot(ptm, phase, i)) continue;   // empty library slot
            if (!IsPlayed(phase, i)) return false;
        }
        return true;
    }

    // A phase counts as visited once any of its motifs has a recorded ring.
    private bool IsPhaseVisited(int phaseIdx)
    {
        var phaseId = _gameFlow.phaseTransitionManager.PeekPhaseId(phaseIdx);
        if (phaseId == null) return false;
        foreach (var key in _playedKeys)
            if (key.phaseId == phaseId) return true;
        return false;
    }

    // Two axes: scope (motif in this phase vs. a phase change) x explored (colour vs. B&W road).
    private PathExitKind ClassifyExit(MotifMazeGraph.Exit exit)
    {
        var ptm = _gameFlow.phaseTransitionManager;
        if (exit.Phase != ptm.CurrentPhaseIndex || exit.Dir == MazeArm.Up || exit.Dir == MazeArm.Down)
            return IsPhaseVisited(exit.Phase) ? PathExitKind.VisitedPhase : PathExitKind.NewPhase;
        return IsPlayed(exit.Phase, exit.Motif) ? PathExitKind.VisitedMotif : PathExitKind.NewMotif;
    }

    // Travel-lane radius sized to the widest active hull; reused when redirecting losers.
    private int _laneRadiusCells = 1;

    private IEnumerator RedirectLosersAndAdvance(List<Vector2Int> vehicleCells, CosmicDustGenerator dust, DrumTrack drums)
    {
        var winnerExit = _winnerExit;
        var winnerVehicle = _winnerVehicle;

        // Releases every losing lane via the same diff-on-recompute logic SetTravelCorridors
        // already uses (cells that fall out of the new set get released and regrow requested).
        dust.SetTravelCorridors(vehicleCells, winnerExit.AnchorCell, radiusCells: Mathf.Max(1, _laneRadiusCells));

        foreach (var exit in _allExits)
        {
            if (exit == winnerExit || exit == null) continue;
            dust.SpawnDustAtCells(exit.GapCells, MusicalRole.None, dust.InterstitialWallColorNear(exit.AnchorCell),
                                  energy01: 1f, growInSeconds: 0.5f, solid: true);
        }

        var geo = winnerExit.Geometry;
        var side = winnerExit.Side;
        Vector2 outward = geo.Outward;
        Vector2 tangentialAxis = geo.Tangent;
        float offscreenMargin = _gameFlow.PathExitConfig.offscreenMargin;

        // Two stages, driven in the same loop. Every vehicle (winner included) first aligns to
        // the lit lane's center line (geo.Center — the SAME point the trigger and particles are
        // built around, not the first gap cell), then is carried outward through the wall until
        // it clears the true screen edge. During the carry the lateral error keeps being
        // corrected (proportional on offset, damped on lateral velocity), so momentum or a
        // slightly off-center hand-off can't bend the exit line away from the particles.
        // The winner isn't skipped straight to the carry stage: it may have touched the (now
        // opening-wide) trigger off-center or from an angle. All vehicles get input locked so the
        // pull-in reads as a scripted exit rather than fighting player input.
        var aligning = new List<Vehicle>();
        var carrying = new List<Vehicle>();
        foreach (var v in _gameFlow.GetVehicles())
        {
            if (v == null) continue;

            foreach (var lp in _session.Players)
            {
                if (lp != null && lp.plane == v)
                {
                    lp.SetInputLocked(InputLockOwner.PathFlow, true);
                    break;
                }
            }

            // The winner is already in the trigger: it's sucked straight onto the road (non-solid
            // so it glides through corridor-side wall cells while the centre pull locks it on).
            // Losers converging from elsewhere in the maze align first, then get carried.
            if (v == winnerVehicle)
            {
                BoundaryEdge.SetVehicleSolid(v, false);
                carrying.Add(v);
                continue;
            }

            aligning.Add(v);
        }

        float timeout = _gameFlow.PathExitConfig.travelTimeoutSeconds;
        // Quarter of the opening each side of center — tight enough that the carry starts
        // visibly inside the lit lane, loose enough that bang-bang alignment settles quickly.
        float arriveTangentialOffset = Mathf.Max(0.12f, geo.OpeningWidth * 0.25f);
        // Outward acceleration added on top of the vehicle's own drive while it rides the rainbow
        // road, ramping up with road progress so it reads as being sucked out.
        var exitCfg = _gameFlow.PathExitConfig;
        float pullAccel = exitCfg.pullAcceleration;
        float shrinkStart = PathExitLookConfig.OrDefault(null, null).shrinkStartProgress;
        float centerPull = exitCfg.centerPull;
        float roadInnerDist = Mathf.Max(0.1f, winnerExit.RoadInnerDistance);
        float elapsed = 0f;
        while (elapsed < timeout && (aligning.Count > 0 || carrying.Count > 0))
        {
            for (int i = aligning.Count - 1; i >= 0; i--)
            {
                var v = aligning[i];
                if (v == null) { aligning.RemoveAt(i); continue; }

                float tangentialOffset = geo.OffsetToCenter(v.transform.position);
                if (Mathf.Abs(tangentialOffset) <= arriveTangentialOffset)
                {
                    aligning.RemoveAt(i);
                    carrying.Add(v);
                    BoundaryEdge.SetVehicleSolid(v, false);
                    continue;
                }
                v.Move(tangentialAxis * Mathf.Sign(tangentialOffset));
            }

            for (int i = carrying.Count - 1; i >= 0; i--)
            {
                var v = carrying[i];
                if (v == null) { carrying.RemoveAt(i); continue; }

                if (BoundaryEdge.IsPastOffscreenThreshold(v.transform.position, side, offscreenMargin))
                {
                    VehicleSwallowScale.Apply(v, VehicleSwallowScale.Swallowed);
                    v.ClearTrailForWrap();
                    carrying.RemoveAt(i);
                    continue;
                }

                // Progress along the rainbow road: 0 at its inner end, 1 at the screen edge where
                // it vanishes. The vehicle keeps full size for the first stretch, then shrinks into
                // the vanishing point so it reads as being pulled down the road, not driving off.
                float toEdge = Vector2.Dot(geo.VisualCenter - (Vector2)v.transform.position, outward);
                float progress = Mathf.InverseLerp(roadInnerDist, 0f, toEdge);
                float shrink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shrinkStart, 1f, progress));
                VehicleSwallowScale.Apply(v, Mathf.Lerp(1f, VehicleSwallowScale.Swallowed, shrink));
                if (progress > 0.9f) v.ClearTrailForWrap();

                // Locked onto the middle of the road, driving straight down it, accelerating as
                // it's sucked out (collider is already off, so nothing pushes back).
                BoundaryEdge.PullOntoRoadCenter(v, geo.Center, tangentialAxis, centerPull);
                v.Move(outward);
                if (v.rb != null)
                    v.rb.linearVelocity += outward * (pullAccel * (0.3f + progress) * Time.deltaTime);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // Timeout backstop: never leave a vehicle on screen beside the lit lane. Anything still
        // aligning/carrying is placed just off-screen along the lane's center line.
        foreach (var v in aligning) SnapOffscreenAlongLane(v, geo, offscreenMargin);
        foreach (var v in carrying) SnapOffscreenAlongLane(v, geo, offscreenMargin);

        // Anyone the timeout backstop teleported is still full-size/visible-scaled: hide it
        // inside the hole's scale too. (Input stays locked — staging for the next motif owns the unlock.)
        foreach (var v in _gameFlow.GetVehicles())
            if (v != null) { VehicleSwallowScale.Apply(v, VehicleSwallowScale.Swallowed); v.ClearTrailForWrap(); }

        // The vehicles are gone: let the swallow land for a beat, then close the winning hole
        // and dissolve the old maze TOGETHER, so nothing on screen pops out in a single frame.
        // The hole is only destroyed after its close has fully played.
        float closeSeconds = _gameFlow.PathExitConfig.closeSeconds;
        float dissolveSeconds = _gameFlow.PathExitConfig.dissolveSeconds;
        float beat = _gameFlow.PathExitConfig.postSwallowBeatSeconds;
        if (beat > 0f) yield return new WaitForSeconds(beat);

        winnerExit.BeginClose(closeSeconds);
        dust.DissolveAllVisuals(dissolveSeconds);
        if (GameFlowManager.VerboseLogging)
            Debug.Log($"[PathExitFade] carry-out took {elapsed:F2}s; closing winner over {closeSeconds:F2}s, dissolving maze over {dissolveSeconds:F2}s");
        yield return new WaitForSeconds(Mathf.Max(closeSeconds, dissolveSeconds, _gameFlow.PathExitConfig.sealFadeSeconds));

        // Tutorial outro: its last line holds over a fade to black before the next motif begins.
        while (NarratedTutorialController.OutroActive) yield return null;

        int chosenPhase = winnerExit.TargetPhaseIndex;
        int chosenMotif = winnerExit.TargetMotifIndex;
        var chosenKind = winnerExit.Kind;
        var mirroredEdge = BoundaryEdge.MirrorSide(winnerExit.Side);
        var exitAnchorCell = winnerExit.AnchorCell;

        ResolveWispAtMazeEnd(winnerExit);

        foreach (var exit in _allExits)
            if (exit != null) Object.Destroy(exit.gameObject);
        _allExits.Clear();
        _winnerExit = null;
        _winnerVehicle = null;

        // Bring the Line of Ascent back before the next motif starts (the wrapper also restores it).
        Object.FindAnyObjectByType<NoteAscensionDirector>()?.SetAscentLineVisible(true);

        _sceneFlow.EndNarrationFade(); // no-op unless the tutorial faded out; lifts as the new maze grows
        yield return _gameFlow.StartCoroutine(_sceneFlow.StartChosenMotifOrPhase(chosenPhase, chosenMotif, mirroredEdge, exitAnchorCell, chosenKind));
    }

    private static void SnapOffscreenAlongLane(Vehicle v, PathExitGeometry geo, float margin)
    {
        if (v == null) return;
        Debug.LogWarning($"[PathExit] {v.name} didn't clear {geo.Side} exit in time; snapping off-screen along the lane.");

        Vector2 pos = v.transform.position;
        pos += geo.Tangent * geo.OffsetToCenter(pos);   // onto the lane center line
        pos = BoundaryEdge.OffscreenPointAlong(pos, geo.Side, margin);
        BoundaryEdge.SetVehicleSolid(v, false);
        if (v.rb != null)
        {
            v.rb.position = pos;
            v.rb.linearVelocity = Vector2.zero;
        }
        else
        {
            v.transform.position = pos;
        }
    }
}
