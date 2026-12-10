using System.Collections.Generic;
using UnityEngine;

public sealed partial class StarPool
{
    // Guard against spawning the same role twice in a single Tick().
    private readonly HashSet<MusicalRole> _spawningThisFrame = new();

    private MotifProfile _cachedRolesMotif;
    private List<MusicalRole> _cachedActiveRoles;

    // A spawn that found no free cell (e.g. the maze is still growing) waits this long before
    // retrying, instead of re-scanning the grid every frame.
    private const float kSpawnRetrySeconds = 0.5f;
    private readonly Dictionary<MusicalRole, float> _spawnRetryAt = new();

    // Throttles the per-role diagnostic dump below to ~1/sec so it doesn't spam every frame.
    private float _lastDiagLogTime;

    // Roles that already got their motif-start star this motif (cleared in Initialize). The first
    // wave spawns spread across the whole maze instead of near the ship.
    private readonly HashSet<MusicalRole> _motifStartSpawned = new();

    private PhaseStarConfig.SwimTuning SwimCfg => PhaseStarConfig.OrDefault(null, this).swim;

    // ── Tick: Star spawning ───────────────────────────────────────────────────
    // Every active role keeps a star waiting from motif start — its buds show how many flowers
    // it needs before any dust is carved. No grid scan here: a slot refills as soon as it's
    // empty and its role isn't mid-sequence, walled, or out of budget.

    private void Tick()
    {
        if (_dustGen == null) _dustGen = GameRefs.Dust;
        if (_dustGen == null || _drum == null) return;
        if (_remainingEjectionsTotal <= 0) return;

        // GetActiveRoles() allocates a HashSet + List; motif role configs don't change at runtime,
        // so cache per motif instead of rebuilding every frame.
        if (!ReferenceEquals(_activeMotif, _cachedRolesMotif))
        {
            _cachedRolesMotif = _activeMotif;
            _cachedActiveRoles = _activeMotif != null ? _activeMotif.GetActiveRoles() : null;
        }
        var roles = _cachedActiveRoles;
        if (roles == null || roles.Count == 0) return;

        // Diagnostic-only: dumps every active role's gating state on a throttled cadence,
        // independent of whether it can spawn — the success-only log below can't explain a
        // role that's stuck blocked (e.g. the pink/Lead-never-spawns report), since a blocked
        // role never reaches that line.
        bool logDiagThisTick = GameFlowManager.VerboseLogging && Time.time - _lastDiagLogTime > 1f;
        if (logDiagThisTick) _lastDiagLogTime = Time.time;

        foreach (var role in roles)
        {
            // Budget is committed at EJECT time (CanStarCommitEjection), not at spawn —
            // every role gets a star so the player chooses which roles spend the
            // nodesPerStar total. Leftover stars despawn when the budget hits zero.

            bool mineBlocked = role == _lastEjectedRole && (_mineNodePending || HasUnresolvedMineNodeSequence());

            bool slotEmpty = !_activeStars.TryGetValue(role, out var live) || live == null;
            bool alreadySpawning = _spawningThisFrame.Contains(role);
            // The role walled by the last completed ring is all Cosmic Blocks — never star food.
            bool walled = _dustGen.BlockedRole != MusicalRole.None && _dustGen.BlockedRole == role;
            bool coolingDown = _spawnRetryAt.TryGetValue(role, out float retryAt) && Time.time < retryAt;
            bool canSpawn = !mineBlocked && slotEmpty && !alreadySpawning && !walled && !coolingDown;

            if (logDiagThisTick)
                Debug.Log($"[StarPool] Tick diag role={role} lastEjected={_lastEjectedRole} mineBlocked={mineBlocked} minePending={_mineNodePending} unresolved={HasUnresolvedMineNodeSequence()} slotEmpty={slotEmpty} alreadySpawning={alreadySpawning} walled={walled} canSpawn={canSpawn} remainingEjections={_remainingEjectionsTotal}");

            if (canSpawn)
            {
                if (GameFlowManager.VerboseLogging) Debug.Log($"[StarPool] Tick spawn role={role} minePending={_mineNodePending} remainingEjections={_remainingEjectionsTotal} flowers={_dustGen.FlowerCount(role)}");
                _spawningThisFrame.Add(role);
                SpawnStarForRole(role);
            }
        }
    }

    // Stars query this at poke time — budget is committed at ejection, not spawn, so every
    // role with dust keeps a star while the total number of harvests can't overshoot
    // nodesPerStar. Only ONE sequence (of any kind) may be in flight at a time: the
    // burst-identification state (_lastEjectedRole/_mineNodeResolved) is single-slot, and
    // overlapping sequences overwrite it, losing harvest decrements. Mine ejections
    // additionally need unspent budget; SuperNode ejections never spend any. Expired/
    // escaped/empty-burst outcomes clear _mineNodePending without spending, so refunds
    // keep working.
    private bool CanStarCommitEjection(bool isSuperNode)
        => !_mineNodePending && !HasUnresolvedMineNodeSequence()
           && (isSuperNode || _remainingEjectionsTotal > 0);

    // ── Star spawning ─────────────────────────────────────────────────────────

    private Vector2Int PickSpawnCellAvoidingDust(MusicalRole role, bool motifStartWave, PhaseStarBehaviorProfile profile)
    {
        int w = _drum.GetSpawnGridWidth();
        int h = _drum.GetSpawnGridHeight();
        var candidates = new List<Vector2Int>(w * h);
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
            if (_drum.IsSpawnCellAvailable(x, y))
                candidates.Add(new Vector2Int(x, y));
        if (candidates.Count == 0) return new Vector2Int(-1, -1);

        candidates = FilterReachableWithRoom(candidates, w, h);
        if (candidates.Count == 0) return new Vector2Int(-1, -1); // only traps / sealed pockets: retry
        candidates = FilterBySeparation(candidates, role);

        // Motif start: nothing is carved yet, so the near-ship bias would line every star up
        // around the ship. Spread them across the maze instead.
        if (motifStartWave)
            return candidates[UnityEngine.Random.Range(0, candidates.Count)];

        // Bias toward cells reachable through the player's already-carved corridors, so
        // deliberate carving pays off on average without ever guaranteeing a reachable spawn.
        var vehicles = GameRefs.Vehicles;
        if (vehicles != null && vehicles.Count > 0)
        {
            var vehicleCells = new List<Vector2Int>(vehicles.Count);
            foreach (var v in vehicles)
                if (v != null) vehicleCells.Add(_drum.WorldToGridPosition(v.transform.position));

            if (vehicleCells.Count > 0)
            {
                float falloff = profile != null ? profile.spawnReachabilityFalloff : 0.35f;
                float floor = profile != null ? profile.spawnUnreachableFloorWeight01 : 0.05f;
                return StarSpawnReachabilityWeighter.PickWeighted(_drum, candidates, vehicleCells, falloff, floor);
            }
        }

        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }


    // Keeps candidates a ship can eventually reach (carving dust is fine; Cosmic Blocks and the
    // sealed vault shell are not) that also sit in an open pocket big enough to swim in.
    // Never a dust trap (STAR_NODE_MOTION_AUDIT S14): a candidate on/around a sealed trap note, or
    // in a small pocket touching one, is dropped. Falls back to reachable-only; with nothing
    // left the spawn waits and retries (empty list) instead of taking any cell at all.
    private readonly DustReachability _spawnReach = new DustReachability();
    private readonly List<Vector2Int> _spawnReachSeeds = new List<Vector2Int>(4);

    private List<Vector2Int> FilterReachableWithRoom(List<Vector2Int> candidates, int w, int h)
    {
        if (w <= 0 || h <= 0 || candidates.Count == 0) return candidates;

        // 1) Ship reachability through anything but impassable walls (no clearance: a cell counts
        //    if any route of single cells reaches it; seeds count even if wedged).
        bool haveReach = false;
        var vehicles = GameRefs.Vehicles;
        if (vehicles != null && vehicles.Count > 0 && _dustGen != null)
        {
            _spawnReachSeeds.Clear();
            foreach (var v in vehicles)
            {
                if (v == null) continue;
                var c = _drum.WorldToGridPosition(v.transform.position);
                _spawnReachSeeds.Add(new Vector2Int(Mathf.Clamp(c.x, 0, w - 1), Mathf.Clamp(c.y, 0, h - 1)));
            }
            _spawnReach.Run(w, h, 0, _spawnReachSeeds, _dustGen.IsStarImpassable);
            haveReach = true;
        }

        // 2) Open-pocket size (capped at minRoom; DrumTrack.HasDustAt counts blocks) and whether
        //    a small pocket touches a trap. Cells of one pocket share the answer.
        int minRoom = Mathf.Max(1, SwimCfg.minSpawnOpenCells);
        var gen = _dustGen;
        System.Func<Vector2Int, bool> isTrap = gen != null ? gen.IsTrapCell : null;
        var pocketOf = new Dictionary<Vector2Int, (bool roomy, bool trap)>();
        var pocketCells = new HashSet<Vector2Int>();
        (bool roomy, bool trap) PocketOf(Vector2Int start)
        {
            if (pocketOf.TryGetValue(start, out var known)) return known;
            int size = DustOpenPocket.Measure(_drum, start, minRoom, pocketCells, isTrap, out bool touched);
            var r = (size >= minRoom, size < minRoom && touched); // a roomy pocket isn't a trap
            foreach (var p in pocketCells) pocketOf[p] = r;
            pocketOf[start] = r;
            return r;
        }

        var reachable = new List<Vector2Int>(candidates.Count);
        var roomy = new List<Vector2Int>(candidates.Count);
        foreach (var c in candidates)
        {
            if (haveReach && !_spawnReach.IsReached(c)) continue;
            if (gen != null && gen.IsTrapCell(c)) continue;
            var pk = PocketOf(c);
            if (pk.trap) continue;
            reachable.Add(c);
            if (pk.roomy) roomy.Add(c);
        }

        if (roomy.Count > 0) return roomy;
        return reachable; // may be empty: the caller retries later
    }

    // Drops candidates within minStarSeparationCells of another live star. If that leaves none,
    // keeps the single candidate farthest from every other star.
    private List<Vector2Int> FilterBySeparation(List<Vector2Int> candidates, MusicalRole role)
    {
        float minSep = SwimCfg.minStarSeparationCells;
        if (minSep <= 0f) return candidates;

        var others = new List<Vector2Int>(4);
        foreach (var kv in _activeStars)
        {
            if (kv.Key == role || kv.Value == null) continue;
            var m = kv.Value.Motion;
            // An entering Star (fresh spawn or sealed-in escape) counts at where it's swimming to.
            if (m != null && m.IsEntering)
                others.Add(_drum.WorldToGridPosition(m.EntranceTarget));
            else
                others.Add(_drum.WorldToGridPosition(kv.Value.transform.position));
        }
        if (others.Count == 0) return candidates;

        float minSq = minSep * minSep;
        var kept = new List<Vector2Int>(candidates.Count);
        Vector2Int farthest = candidates[0];
        float farthestSq = -1f;
        foreach (var c in candidates)
        {
            float nearestSq = float.MaxValue;
            foreach (var o in others)
                nearestSq = Mathf.Min(nearestSq, (c - o).sqrMagnitude);
            if (nearestSq >= minSq) kept.Add(c);
            if (nearestSq > farthestSq) { farthestSq = nearestSq; farthest = c; }
        }
        if (kept.Count == 0) kept.Add(farthest);
        return kept;
    }

    // Just outside the nearest left/right/top edge of the play area: the star swims in from
    // there (kinematic, through walls). Never the bottom — that's the NoteVisualizer band
    // below the line of ascension. Null = no entrance (appear in place).
    private Vector2? EntranceStartFor(Vector2 target)
    {
        if (!SwimCfg.entranceEnabled) return null;
        if (!_drum.TryGetPlayAreaWorld(out var area) || area.width <= 0f || area.height <= 0f) return null;

        float outside = SwimCfg.entranceStartOutsideCells * Mathf.Max(0.01f, _drum.GetCellWorldSize());
        float dL = target.x - area.left, dR = area.right - target.x, dT = area.top - target.y;
        if (dL <= dR && dL <= dT) return new Vector2(area.left - outside, target.y);
        if (dR <= dT)             return new Vector2(area.right + outside, target.y);
        return new Vector2(target.x, area.top + outside);
    }

    // Counts Star spawns this motif so each draw gets its own seed.
    private int _starSpawnSerial;

    private PhaseStarBehaviorProfile DrawStarBehavior(MusicalRole role)
    {
        var drawn = _activeMotif != null
            ? _activeMotif.DrawStarBehavior(SessionGenome.For($"{_activeMotif.name}-star-{role}-{_starSpawnSerial}"))
            : _behaviorProfile;
        if (drawn == null) drawn = _behaviorProfile;
        var used = StarPersonalityOverride.Apply(drawn);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[STAR:PERSONA] {role} Star #{_starSpawnSerial} → {(used ? used.personality.ToString() : "none")} " +
                  $"({(used ? used.name : "no profile")}{(used != drawn ? ", override" : "")})");
        return used;
    }

    private void SpawnStarForRole(MusicalRole role)
    {
        if (_drum == null || !_drum.phaseStarPrefab)
        {
            Debug.LogError($"[StarPool] Cannot spawn Star for {role} — drum or prefab missing.");
            return;
        }

        // This Star's personality: a weighted draw from the motif (stable per session, role and
        // spawn), or the motif's single starBehavior. The playtest override can force one.
        var profile = DrawStarBehavior(role);

        // Pick a dust-free grid cell for the Star's starting position.
        bool motifStartWave = !_motifStartSpawned.Contains(role);
        Vector2Int cell = PickSpawnCellAvoidingDust(role, motifStartWave, profile);
        if (cell.x < 0)
        {
            if (!_spawnRetryAt.ContainsKey(role))
                Debug.LogWarning($"[StarPool] No available dust-free, trap-free grid cell for {role} Star; retrying every {kSpawnRetrySeconds}s.");
            _spawnRetryAt[role] = Time.time + kSpawnRetrySeconds;
            return;
        }
        _spawnRetryAt.Remove(role);

        Vector2 targetWorldPos = _drum.GridToWorldPosition(cell);

        var go = Instantiate(_drum.phaseStarPrefab, (Vector3)targetWorldPos, Quaternion.identity);
        var star = go.GetComponent<PhaseStar>();
        if (star == null)
        {
            Debug.LogError("[StarPool] phaseStarPrefab is missing PhaseStar component.");
            Destroy(go);
            _drum.FreeSpawnCell(cell.x, cell.y);
            return;
        }

        // Apply dust profile.
        var dustGen = GameRefs.Dust;
        if (dustGen && _behaviorProfile) dustGen.ApplyProfile(_behaviorProfile);

        // Wire events before Initialize so subscriptions are in place.
        star.OnEjected += OnStarEjected;
        star.OnMineNodeResolved += OnStarMineNodeResolved;
        star.CanCommitEjection = (_, isSuperNode) => CanStarCommitEjection(isSuperNode);

        // Initialize and enter in-maze (already at target position, invisible, tentacles will grow).
        star.Initialize(_drum, _tracks, profile, _activeMotif);
        _starSpawnSerial++;
        star.PreAttuneTo(role);
        star.EnterInMaze(targetWorldPos, EntranceStartFor(targetWorldPos));

        _activeStars[role] = star;
        _motifStartSpawned.Add(role);
        if (GameFlowManager.VerboseLogging) Debug.Log($"[StarPool] _activeStars[{role}] = {star.name} (set in SpawnStarForRole, remainingTotal={_remainingEjectionsTotal})");

        // If another role's DiscoveryTrackNode is in flight, only pause this star if its next ejection
        // would expand its bin count — same-bin stars are allowed to run concurrently.
        if (_mineNodePending && role != _lastEjectedRole)
        {
            var track = FindTrackForRole(role);
            bool wouldExpand = track == null || track.GetBinCursor() >= track.loopMultiplier;
            if (wouldExpand)
            {
                star.Pause();
                if (!_pausedStars.Contains(star)) _pausedStars.Add(star);
                if (GameFlowManager.VerboseLogging) Debug.Log($"[StarPool] SpawnStarForRole: pre-paused {role} star (expansion conflict) — waiting for {_lastEjectedRole} mine sequence to resolve.");
            }
            else
            {
                if (GameFlowManager.VerboseLogging) Debug.Log($"[StarPool] SpawnStarForRole: {role} star NOT pre-paused — same-bin ejection allowed concurrently.");
            }
        }

        // Free the grid cell when the star is destroyed.
        var relay = go.AddComponent<StarDestroyRelay>();
        relay.Init(cell, _drum);
    }
}
