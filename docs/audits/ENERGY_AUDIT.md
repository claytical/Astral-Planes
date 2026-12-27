# Energy (Fuel) Audit (2026-12-04)

**What this is:** how much ship fuel each motif asks for, and how far each ship's tank goes, solo and with 2–4 ships. It is meant for balancing ships against motifs.

**Companions:**
- `ENERGY_AUDIT_TABLES.md`: generated numbers. Regenerate with **Tools → Astral Planes → Report Motif Energy Budget** (`Assets/Editor/MotifEnergyReport.cs`).
- `DIFFICULTY_SCALE.md`: Work and Pressure axes.
- `PUZZLE_DESIGN_GUIDE.md`: the harvest loop.

**Confidence:**
- Zap counts, note income, ship stats and per-cell costs are **computed** from live assets and mirror the runtime code. The maze wall % comes from running the real `MazeTopologyService` headless.
- How long players boost through open space is an **assumption**: 2 s per harvest by default. It dominates the gross totals (see §3).
- Nothing here has been playtested.

---

## 0. Bug fixed in this pass: the boost burn ran once per physics tick

- **The bug:** `Vehicle.cs:360-368` charged `trigger × burnRate` once per `FixedUpdate` with no `dt`. At 50 Hz physics, `burnRate` 0.5 really burned **25 fuel/s**. The tooltip said "units/sec". The ship-select fuel stat and every reading of `burnRate` were off by 50×. The drain also depended on the physics rate.
- **The fix:**
  - The cost is now `× dt`.
  - Every ship's `burnRate` is ×50, so the feel is unchanged: Howler/Cruz 40, Zip 25, Swoop 20, Chonky/Squiggle 15, Sandwave/Tumble 12.5.
  - The field range is now 5–100 with a per-second tooltip.
  - The `PlayerSelect.cs:155` divisor went from 700 to 14, so the radar chart is unchanged.
- **Check in play:** a full-tank boost should last as long as before (Swoop ≈ 8.75 s, Cruz ≈ 1.7 s).

---

## 1. Fuel economy map

### Drains
Every drain goes through `Vehicle.ConsumeEnergy` (`Vehicle.Energy.cs:99`).

| Source | Rate | Code |
|---|---|---|
| **Boost (flat)** | `burnRate` × trigger (min 0.2) per second. Ships with spool-up (Cruz 1 s, Squiggle 1.5 s) start at 25% and ramp to 100%. It keeps burning during bridges; only a recovery glide stops it. | `Vehicle.cs:360-368`, trigger `:573` |
| **Hull contact while boosting** | Per touching cell, **stacking**: `1/s × lerp(1, 0.1, drainRes) × lerp(1, 5, carveRes)`. That is ≈3.2/s for Bass, 0.7 Lead, 0.3 Rhythm, 1.0 filler. No drain when not boosting. | `CosmicDust.Collision.cs:33-53`; base 1/s on `Cosmic Potential.prefab` |
| **Time-bomb blast** | 10 × lerp(1, 0.1, role drainRes), × 0.25 at the edge. Hits every ship in the radius. | `Collectable.Bomb.cs:224-239` |

Not drains: impacts (they only damage nodes), plow chipping itself, and `carveVelocityDrainPerCell` (it slows the ship but costs no fuel).

### Gains (all capped at capacity)

| Source | Amount | Code |
|---|---|---|
| **Note caught** | **+10** each | `Collectable.Collection.cs:124`, `Note.prefab` amount |
| Failed or sacrificed release | +2.5 | `Vehicle.NoteRelease.cs:227/248/299` |
| Gravity void | +5/s while inside | `Vehicle.Recovery.cs:187-197`, `DefaultVehicleConfig` |
| SuperNode shard | capacity ÷ shard count | `SuperNodeTrackNode.cs:384` |
| **Exit wisp** | **full tank, only for the ship that grabs it** | `Wisp.cs:436` |
| Tutorial / sandbox | refill on sandbox end; running dry resets to 50% instead of dying | `ControlSandboxDirector.cs:117`, `Vehicle.Energy.cs:88-112` |

### Zero fuel and resets
- **At zero (outside the tutorial):** the ship dies and drops its notes. That ship is used up for the session (`Hangar.cs:42`).
  - **Co-op with 2+ players:** a 30 s window opens to pick another ship.
  - **Game over:** only when every player is out (`SessionStateCoordinator.cs:109-123`).
- **No reset on motif or phase change.** A ship starts full when it spawns. After that its tank refills only from the gains above.

---

## 2. Model (what the report computes)

**Per motif:**
- Walk every voice's 4 bins (`GetConfigForRoleAtBin`; RandomPerBin is averaged).
- **zaps** = distinct bin-local steps. This equals the notes released, which is also the fuel income: the same counting as `PhaseStar.EjectionLogic.cs:488`.
- Two harvest sequences of `nodesPerStar` harvests:
  - **mean:** N × the mean bin;
  - **cheapest:** the lowest-Work legal order, with bins filled in order per voice.

**Per harvest and ship:**
- Cells carved:
  - role cells = zaps × 1.25 (retries after wilts);
  - access cells = 12 × wall fraction (filler).
- Boost seconds per cell = max(travel time per cell, chip ticks × 0.02 ÷ (depth+1)) ÷ (sweep width × 0.5).
  - Chip ticks = ⌈1 / (chip × (1 − res × (1 − bypass)))⌉.
- Fuel per boost second = `burnRate` × spool average + hull drain (1 contact cell).
- Plus **2 s of cruise boost** (chasing the node, carrying notes home).

**Players:** work and income split evenly; each ship keeps its own tank.

**Not modelled:** void refuel, bombs, failed-release refunds, SuperNode shards, the wisp refill, routing skill.

---

## 3. Findings

### F1. Carving costs almost no fuel. Boosting through open space is what costs.
Fuel per carved cell (ENERGY_AUDIT_TABLES.md, Ships):

| Ship | Filler | Bass 0.8 | Groove 0.85 |
|---|---|---|---|
| Chonky | 0.26 | 0.30 | 0.30 |
| Tumble | 0.25 | 0.35 | 0.49 |
| Squiggle | 0.23 | 0.63 | 0.89 |
| Swoop | 0.79 | 0.87 | 0.88 |

- Every ship pays **under 1 fuel per cell**. A note pays **10**, so each flower carved pays back about 10–40× its own cost.
- Plow depth gives every cell several ticks under the plow, so for most ships carve resistance only slows the ship. It barely shows up in fuel. Only the 1-chip, shallow ships (Squiggle, Tumble, Sandwave) feel Bass and Groove in fuel, and even they pay at most 2–3× the filler cost.
- With the default 2 s cruise per harvest, cruise is **≈ 85–95% of every gross total** in the tables. **The gross tank ratios are mostly a statement about that assumption.** Treat them as relative, not absolute.

### F2. Better metric: boost seconds each harvest pays for
Income per harvest ÷ ship burn per second = how long a ship can boost per harvest and still break even. This doesn't depend on the cruise guess.

| Motif (zaps/harvest) | Cruz | Howler | Zip | Swoop | Chonky | Tumble/Sandwave | Squiggle |
|---|---|---|---|---|---|---|---|
| Tutorial, P1 Platform Zero (2.0) | **0.7** | **0.5** | **0.8** | 1.0 | 1.3 | 1.6 | 2.1 |
| P1 Space / Switchyard (4.0) | 1.3 | 1.0 | 1.6 | 2.0 | 2.7 | 3.2 | 4.3 |
| Midnight Junction / Remix (4.1–4.3) | 1.4 | 1.0–1.1 | 1.7 | 2.1 | 2.8 | 3.3–3.4 | 4.4–4.5 |
| Most Tranceway / Reverie / Hypnagogic (4.7–6.2) | 1.6–2.1 | 1.2–1.6 | 1.9–2.5 | 2.3–3.1 | 3.1–4.2 | 3.7–5.0 | 5.0–6.7 |
| New World + Machine Room (8.7–11.7) | 2.9–3.9 | 2.2–2.9 | 3.5–4.7 | 4.3–5.8 | 5.8–7.8 | 6.9–9.3 | 9.2–12.4 |

Full per-motif table: §6.

What this shows:
- **The fuel curve runs backwards.** The two tightest motifs are **the Tutorial and Phase One Platform Zero**, the first things a player meets (2 notes per harvest). Cruz, Howler and Zip all burn through those notes' fuel in under a second of boost. New World is the loosest phase in the game: its Lead and Harmony bins of 16–24 notes pay for 3–12 s of boost per harvest. Somnambulist Station and later sit in between, around 4–6 zaps per harvest.
- **Income depends on note density, not difficulty.** Parallax Garden (tier 5) pays the same per harvest as Opalite. Grand Entrance (unscored) pays twice as much as either. Fuel pressure is set by **zaps per harvest**, not by `nodesPerStar` or the maze.

### F3. Ship spread: Cruz is the outlier; Howler and Zip are next
Seconds of full boost on a full tank, before any income:
- Swoop 8.75
- Sandwave 6.0
- Squiggle 5.3
- Tumble 4.0, Zip 4.0
- Chonky 3.3
- Howler 3.1
- **Cruz 1.7**

**Cruz:**
- The model flags Cruz `!` on every motif solo: one mean harvest costs more than its whole tank.
- With 2 players it still spends more than it earns (net ratio > 0) on 18 of 24 motifs, and runs dry (net > 1) on 8 of them.
- Its 40/s burn on a 50 tank is the same burn as Howler's on a 125 tank.

**Howler and Zip:**
- With the cruise assumption, these are the other ships that end net-positive (spending more than they earn) on most motifs from Somnambulist Station on.
- Howler's bigger tank hides this only for the first motif.

**Tumble, Sandwave, Squiggle and Chonky:** heavily net-negative (they earn more than they spend) on every motif except the Tutorial and Phase One Platform Zero. Once they are catching notes, fuel stops mattering for them.

### F4. `carveResistanceBypass01` doesn't reduce hull drain
- Bypass only cuts chip resistance (`DustResistanceResolver.cs:41-42`). Hull drain still uses the raw resistance (`CosmicDust.Collision.cs:33-53`).
- Chonky (bypass 0.8, 5×5 footprint) clears any dust in 1 tick, so it rarely touches hard dust for long. Its fuel per cell is the flattest in the fleet (0.26–0.30).
- This is fine as it is. It just means "bypass" is a time stat, not a fuel stat.

### F5. Hull drain stacks per touching cell
- `CosmicDust.Collision.cs` drains once per cell in `OnCollisionStay2D`. A ship wedged against six Bass cells while boosting loses ≈19/s on top of its burn. That is roughly another Howler-sized burn.
- The model assumes 1 contact cell. Wedges are where fuel really spikes. Check this with the calibration log (§5).

### F6. In multiplayer, the exit wisp refills only one ship
- `Wisp.Consume` refills the ship that grabs it. Every other ship carries its leftover fuel into the next motif.
- Solo play gets a fresh tank every motif. A 4-player crew effectively gets ¼ of a refill each.
- Combined with F3, a Cruz that didn't grab the wisp can start a motif near empty.

### F7. Smaller items
- `MusicalRoleProfile.maxEnergyUnits` is unused (every cell has 1 HP since 2026-11-23), but it is still on every role asset.
- `PlayerStatsTracking.RecordFuelUsed` has no callers, and `maxEnergy` is hard-coded to 0. End-of-run fuel stats are always empty.
- `Parlallax Garden` filename typo.
- `nodesPerStar` (12) is under its bins available (20) but is the highest in the game.

---

## 4. Recommendations

> **Applied 2026-12-04 (compiled, not playtested):**
> - **R1:** Cruz `burnRate` 40 → 25. Full boost is now ≈2.7 s; payback per harvest is 1.1–6.2 s. Capacity stays 50.
> - **R3:** `Wisp.Consume` now refills every living ship (`RefillAllLivingVehicles`, through `GameFlowManager.GetVehicles()`; new `Vehicle.IsDead`).
>
> The tables in §2–§3, §6 and `ENERGY_AUDIT_TABLES.md` still show the old Cruz numbers. Re-run the report to refresh them. The rest are still suggestions.

| # | Lever | Change | Effect (F2 metric / tank) |
|---|---|---|---|
| R1 ✅ applied 12-04 (burn 25) | **Cruz** | capacity 50 → 100, or burnRate 40 → 25 | Full-boost 1.7 s → 3.3 s (capacity) or 2.7 s (burn). Burn 25 also lifts payback from 0.7–3.9 s to 1.1–6.2 s. Keep the spool-up as its identity. |
| R2 | **Tutorial / P1 Platform Zero** | More notes per bin (Lead riff 1 → 3–4 notes), or let tutorial-style 50% "dry" refill cover Phase One Platform Zero | Payback 0.5–2 s → 1.5–6 s. The first real motif stops being the fuel-tightest. |
| R3 ✅ applied 12-04 | **Wisp** | Refill every living ship (or top up all to ≥ 50%) on wisp consume | Removes the F6 multiplayer carry-over gap. |
| R4 | **Howler** | Decide whether heavy burn + big tank is its identity. If not, burnRate 40 → ≈20 (Swoop's level). | At 32 it still ends net-positive on Somnambulist Station motifs (Switchyard net 1.85 → ≈1.2). It reaches ≈0.1 (break-even) only at ≈20. |
| R5 | **Low-density, high-N motifs** (Switchyard, Midnight Junction, Platform Zero Remix, Phantom Strut, Silhouette) | Fine as a deliberate fuel squeeze. If unintended, add a gravity void (+5/s) or lower N | — |
| R6 | **Dead fields** | Remove `maxEnergyUnits` from MusicalRoleProfile; wire `RecordFuelUsed` from `ConsumeEnergy` or delete it | Clean-up |

---

## 5. Calibration follow-up (not built)

Add a per-motif `[ENERGY]` summary to `Vehicle.ConsumeEnergy` (`Vehicle.Energy.cs:99`), the single place every drain passes through, plus the gains. Per ship, split fuel into boost-open-space, boost-carving, hull contact, bomb and income. Then:
- Replace the report's 2 s cruise and 12-cell access guesses (`MotifEnergyReport.Params`) with measured medians.
- Check F5's wedge spikes.

---

## 6. Payback seconds per harvest, every motif

Mean zaps per harvest × 10 ÷ (burn × spool average). Spool average: Cruz 0.75, Squiggle 0.63, others 1.

| Motif | N | zaps/harvest | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 2 | 2.0 | 1.3 | 0.7 | 0.5 | 1.6 | 2.1 | 1.0 | 1.6 | 0.8 |
| Platform Zero (P1) | 2 | 2.0 | 1.3 | 0.7 | 0.5 | 1.6 | 2.1 | 1.0 | 1.6 | 0.8 |
| Ascending | 3 | 5.5 | 3.7 | 1.8 | 1.4 | 4.4 | 5.9 | 2.8 | 4.4 | 2.2 |
| Arrival | 2 | 4.5 | 3.0 | 1.5 | 1.1 | 3.6 | 4.8 | 2.2 | 3.6 | 1.8 |
| Space | 2 | 4.0 | 2.7 | 1.3 | 1.0 | 3.2 | 4.3 | 2.0 | 3.2 | 1.6 |
| Adventure Awaits | 4 | 6.0 | 4.0 | 2.0 | 1.5 | 4.8 | 6.4 | 3.0 | 4.8 | 2.4 |
| A New Discovery | 3 | 5.7 | 3.8 | 1.9 | 1.4 | 4.5 | 6.0 | 2.8 | 4.5 | 2.3 |
| Curiosities | 3 | 8.7 | 5.8 | 2.9 | 2.2 | 6.9 | 9.2 | 4.3 | 6.9 | 3.5 |
| Picking Up | 3 | 10.0 | 6.7 | 3.3 | 2.5 | 8.0 | 10.7 | 5.0 | 8.0 | 4.0 |
| Grand Entrance | 3 | 11.3 | 7.6 | 3.8 | 2.8 | 9.1 | 12.1 | 5.7 | 9.1 | 4.5 |
| The View | 4 | 9.7 | 6.5 | 3.2 | 2.4 | 7.7 | 10.3 | 4.8 | 7.7 | 3.9 |
| Reminisce | 3 | 11.7 | 7.8 | 3.9 | 2.9 | 9.3 | 12.4 | 5.8 | 9.3 | 4.7 |
| Switchyard | 5 | 4.0 | 2.7 | 1.3 | 1.0 | 3.2 | 4.3 | 2.0 | 3.2 | 1.6 |
| Last Light Boogie | 6 | 5.2 | 3.5 | 1.7 | 1.3 | 4.1 | 5.5 | 2.6 | 4.1 | 2.1 |
| Platform Zero Remix | 6 | 4.1 | 2.8 | 1.4 | 1.0 | 3.3 | 4.4 | 2.1 | 3.3 | 1.7 |
| Phantom Strut | 8 | 4.7 | 3.1 | 1.6 | 1.2 | 3.7 | 5.0 | 2.3 | 3.7 | 1.9 |
| Assembly Line Shuffle | 8 | 6.2 | 4.2 | 2.1 | 1.6 | 5.0 | 6.7 | 3.1 | 5.0 | 2.5 |
| Machine Room | 4 | 9.7 | 6.5 | 3.2 | 2.4 | 7.7 | 10.3 | 4.8 | 7.7 | 3.9 |
| Midnight Junction | 7 | 4.3 | 2.8 | 1.4 | 1.1 | 3.4 | 4.5 | 2.1 | 3.4 | 1.7 |
| Silhouette Ballroom | 6 | 4.7 | 3.1 | 1.6 | 1.2 | 3.7 | 5.0 | 2.3 | 3.7 | 1.9 |
| Parlallax Garden | 12 | 5.0 | 3.3 | 1.7 | 1.2 | 4.0 | 5.3 | 2.5 | 4.0 | 2.0 |
| Funhouse Stumble | 8 | 5.4 | 3.6 | 1.8 | 1.4 | 4.3 | 5.8 | 2.7 | 4.3 | 2.2 |
| Opalite | 8 | 4.9 | 3.2 | 1.6 | 1.2 | 3.9 | 5.2 | 2.4 | 3.9 | 1.9 |
| Rooftop Hop | 8 | 6.0 | 4.0 | 2.0 | 1.5 | 4.8 | 6.4 | 3.0 | 4.8 | 2.4 |

In multiplayer, payback per harvest doesn't change (each catcher earns what they catch). The number of harvests per ship drops by 1/P, so total fuel per ship falls the same way, minus the F6 wisp gap.

---

## 7. Role energy: harder dust is richer (2026-12-04; compiled, not playtested)

> **Superseded for note pay by §9 (2026-12-12).** Notes now pay a per-burst budget, not a rate by role hardness; that rate is only the fallback. Current rules: [vehicle-energy.md](../systems/vehicle-energy.md).

**Goal:** make which role you carve, with which ship, a fuel decision. Before this, every role cost under 1 fuel per cell and every note paid a flat +10.

**Rule:** everything scales with the role's `carveResistance01` (h). Players already read h from the dust core's grain, so there's no new UI. The fuel bar's existing gain and drain FX are the tell.

**Knobs** (all on `DefaultVehicleConfig` → **Role Energy**; `roleEnergyEnabled` off restores the old economy):

| Knob | Default | What it does |
|---|---|---|
| Note fuel | `lerp(5, 16, h)` | Rhythm 6.1 · Lead 8.3 · Harmony 10.5 · Groove 11.1–14.4 · Bass 13.6 (2.4× spread). It replaces the flat +10 (`Collectable.amount` still drives bomb damage). Failed-release refunds are 25% of the same value. |
| Carve cost | ~~`0.4 × effective resistance` per chip application~~ **superseded by §8** (per broken cell × carve pressure) | effective resistance = h × (1 − ship bypass). Ships with a bigger `plowChipAmount` need fewer applications, and bypass shrinks each one. **This is where ship stats enter.** |
| Fresh-dust yield | `lerp(0.1, 0.6, h)` | Paid once per role cell: the first carve since the maze grew. Regrown bud/flower cells and filler pay nothing, so there's no carve→regrow farming. Untouched territory is a resource. |

**Code:**
- `CosmicDustGenerator.ChipDustByVehicle` now returns the fuel delta. `_roleYieldSpent` tracks spent cells and is cleared in `ClearMaze`.
- `Vehicle.ApplyCarveFuel` applies it: summed once per plow tick in `DoPlowTick`, and per contact in `CosmicDust.HandleBoostCollision`.
- `Vehicle.NoteFuelFor` gives the note value, from `Collectable.Collection.cs` and `Vehicle.NoteRelease.cs`.

### Ship × role, fuel per role cell
Fresh net = yield − carve cost; regrown cost = carve cost only. Boost burn while carving comes on top. Source: ENERGY_AUDIT_TABLES.md "Role energy".

| Ship (chip / bypass) | Rhythm | Lead | Harmony | Bass | Hard Groove |
|---|---|---|---|---|---|
| Chonky (2 / 0.8) | +0.14 | +0.23 | +0.31 | **+0.43** | **+0.46** |
| Howler, Cruz (3 / 0) | +0.11 | +0.13 | +0.15 | −0.13 | −0.49 |
| Zip, Swoop (2 / 0) | +0.11 | +0.13 | +0.15 | −0.45 | −0.84 |
| Squiggle, Tumble, Sandwave (1 / 0) | +0.07 | +0.01 | −0.05 | **−1.07** | **−1.86** |

What this means in play:
- **Chonky** is the hard-dust miner. Fresh Bass and Groove territory refuels it.
- **The 1-chip ships** should feed on Rhythm and Lead. Cutting a 30-cell Bass territory costs them ≈ 32 fuel on fresh dust and ≈ 47 on regrown dust, before the boost burn. That's 40–60% of a 50 or 75 tank. Their reward for still going after Bass is the richest notes (13.6 each).
- **Mid ships** break even on soft and medium roles and pay a modest toll on hard ones.

### Per-motif effect (payback seconds of boost per harvest, mean sequence)

| Motif | Fuel per harvest, flat → role | Howler | Zip | Chonky | Squiggle |
|---|---|---|---|---|---|
| Tutorial (Lead only) | 20 → **16** | 0.5 → 0.4 | 0.8 → 0.7 | 1.3 → 1.1 | 2.1 → 1.8 |
| P1 Platform Zero | 20 → 24 | 0.5 → 0.6 | 0.8 → 1.0 | 1.3 → 1.6 | 2.1 → 2.6 |
| Switchyard (Rhythm-heavy) | 40 → **33** | 1.0 → 0.8 | 1.6 → 1.3 | 2.7 → 2.2 | 4.3 → 3.6 |
| Ascending (Bass 7) | 55 → 64 | 1.4 → 1.6 | 2.2 → 2.6 | 3.7 → 4.3 | 5.9 → 6.8 |
| Picking Up (Bass 14) | 100 → 113 | 2.5 → 2.8 | 4.0 → 4.5 | 6.7 → 7.5 | 10.7 → 12.0 |

- Bass-heavy motifs now pay more, and soft-role motifs less.
- **Open items:**
  - The Tutorial and Switchyard got leaner. The Tutorial's 50% dry-refill covers it.
  - Howler's payback is still under 1 s on the Tutorial, Platform Zero, Switchyard and the Remix. That was already true before.
  - If either is unwanted, raise `noteFuelMin` (e.g. 5 → 7) to lift soft roles without flattening the spread much, or apply R4 (Howler burn).

**Check in play:**
- Squiggle carving fresh Bass should visibly sag the fuel bar; on Rhythm it shouldn't.
- Chonky gains a little on fresh Bass.
- A Bass note swells the bar more than a Rhythm note.
- Re-carving regrown cells gives no yield.
- `roleEnergyEnabled` off feels like before.

---

## 8. Carve pressure: hardness felt as pushback first, fuel second (2026-12-07; compiled, not playtested)

**Problem (playtest, Tumble on Adventure Awaits):**
- Bass drained the fuel bar hard and Lead barely touched it, but the ship moved through both at full speed.
- Cause 1: plow-suppressed colliders let ships pass through unbroken dust. `carveVelocityDrainPerCell` was 0 on 6 of 8 ships.
- Cause 2: the §7 cost was charged per chip application on every footprint cell. That made it grow like 1/(1−h) (Tumble paid 1.6 per Bass cell, 0.24 per Lead).
- Cause 3: chip ≥ 2 ships broke everything up to Harmony in one tick, so the feel was binary (free or costly).

**Rule:** one number per (dust hardness h, ship):

```
pressure = h × (1 − bypass) / plowChipAmount^chipPressureExponent   (exponent 0.75)
```

| Ship (chip / bypass) | Rhythm .1 | Lead .3 | Harmony .5 | Groove .7 | Bass .8 |
|---|---|---|---|---|---|
| Tumble, Squiggle, Sandwave (1/0) | .10 | .30 | .50 | .70 | .80 |
| Zip, Swoop (2/0) | .06 | .18 | .30 | .42 | .48 |
| Howler, Cruz (3/0) | .04 | .13 | .22 | .31 | .35 |
| Chonky (2/.8) | .01 | .04 | .06 | .08 | .10 |

Pressure drives:
1. **Pushback.** While boosting through dust, the target speed is `max × (1 − carvePushbackMax × pressure)` (0.6). Tumble in Bass runs at 52%, Zip at 71%, Chonky at 94%. A one-time **bite** on entering harder dust applies velocity × (1 − `carveBiteSpeedLoss` × pressure) (0.3) when pressure rises more than `carveBiteThreshold` (0.15) in a tick. The per-ship `carveVelocityDrainPerCell` still stacks on top as archetype flavour.
2. **Carve fuel.** `carveFuelPerCell × pressure` (1.0), charged once when a cell breaks. Tumble pays 0.8 per Bass cell, Zip 0.48, Chonky 0.10. Fresh-dust yield is unchanged, so Chonky still profits on fresh Bass. Slower travel also lowers the fuel per second.
3. **Hull-contact drain.** `lerp(1, 5, pressure)` instead of `lerp(1, 5, h)`, so ship stats count here too.

**Code:**
- `VehicleConfig.CarvePressure01` / `CarvePushbackSpeedMul` / `CarveCellFuelCost`. Knobs are under **Carve Pressure** on `DefaultVehicleConfig`.
- `ChipDustByVehicle` charges on break.
- `Vehicle.Plow.cs` tracks the footprint pressure. `CosmicDust.HandleBoostCollision` reports contact pressure; it's latched across the physics step because `OnCollisionStay2D` runs after `FixedUpdate`.
- `Vehicle.cs` handles the pushback (`desiredVel`) and the bite (`ApplyCarveBite`).

**Calibration:** `logEnergyBreakdown` prints `[ENERGY]` once per second while boosting: per-source spend, carve refund, max pressure, min speed %, fuel.

**Check in play:**
- Tumble boosting into Bass slows visibly with a bite on entry. Lead slows a little. Open space doesn't slow it.
- `[ENERGY] plowCarve` on Bass is a few times Lead's, not ~7×.
- Zip feels Bass moderately. Chonky barely slows.
- With `carvePushbackMax` = 0 and `carveBiteSpeedLoss` = 0, movement is as before (fuel change only).

## 9. Fuel budget: note fuel sized to the work (2026-12-12; compiled, not playtested)

Playtest 12-12 (Chonky, solo): difficulty was too easy because notes paid too much. Before this, a
note paid `Lerp(5, 16, h)` whatever the motif asked of the ship.

**Model** (`Assets/Scripts/Music/MotifFuelBudget.cs`, shared with this report's Fuel budget table):
for each burst, the ship that hit the DiscoveryNode is the reference. In multiplayer its value is
what everyone who catches those notes gets. Per note:

| Term | Formula | Knob (VehicleConfig "Fuel Budget") |
|---|---|---|
| Cruise | seconds × burnRate × spool | `budgetCruiseSecondsPerNote` 0.15 (was 0.4) |
| Access | min(cap, k × live dust ÷ possible notes) × fuel per filler cell | `budgetAccessCellsPerDustPerNote` 0.25, cap 8 |
| Trap | the note's extraction route (depth cells at mean hardness) × fuel per cell **for this ship** | measured at placement (`TryMeasureLanding`) |

- Fuel per cell = boost seconds to break and pass it (chip, bypass, pushback, plow width) × (burn + hull drain), plus the role-energy carve cost.
- Each note pays clamp(mean demand × tightness, 2, 25).
- "Possible notes" = Σ over voices of their mean notes per bin (one round of discovery).
- Live dust is counted when the burst is placed, so the ratio follows the maze as it's carved.

**Lever:** `MotifProfile.energyTightness` = income ÷ demand. −1 uses `defaultEnergyTightness` (1.0, break even). 0.7 is tight: the player leans on wisps, voids and route choice. 1.5 is generous. `fuelBudgetEnabled` off restores the flat role lerp.

**Hand estimate at 1.0, typical maze** (35 % dust, 16 notes per round, tier 2): Chonky ≈ 7.5 fuel per note, Tumble ≈ 6, Cruz ≈ 9. The old flat rule averaged about 10. Trap-heavy bursts and weak carvers in hard dust pay more. Run the report for every motif and ship.

**Calibrate:** every burst logs `[ENERGY:BURST] track by n trapped trapCost dust possibleNotes access/note demand/note tight → fuel/note` (`logFuelBudget`). Cruise seconds is the softest assumption.

### 9a. Recalibration from Ascending playtests (2026-12-13)
At tightness 0.25, three ships' logged spend against the budget's estimate:

| Ship | Real spend | Estimate | Estimate ÷ spend |
|---|---|---|---|
| Swoop | 196 | ~360 | 1.9× |
| Chonky | 77 | 380 | 4.9× |
| Sandwave | 92 | 345 | 3.75× |

So one tightness value repaid Swoop about half its spend, and Chonky and Sandwave nearly all of it.

Changes:
- **Access:** `budgetAccessCellsPerDustPerNote` 0.25 → **0.08**. At 0.25 the term priced about 10 fuel per note; real carving was 3–4.
- **Chase:** cruise seconds now scale with ship speed, `budgetCruiseSecondsPerNote` (0.15 → **0.2**) × `budgetChaseRefSpeed` (14) ÷ `arcadeMaxSpeed` (`MotifFuelBudget.CruiseSecondsPerNote`). Swoop at speed 8 gets 0.35 s, Zip at 18 gets 0.16 s.
- **Ascending:** `energyTightness` 0.25 → **0.32**. This keeps Swoop's income about where it was (~95).
- **Void log:** each visit to the gravity void logs `[ENERGY] <ship> void +N over Ts`.

Modelled from the logs, not yet played. Under the new estimate, income at 0.32 as a share of real spend:

| Ship | Before (at 0.25) | Modelled now |
|---|---|---|
| Swoop | ~48% | ~48% |
| Sandwave | ~94% | ~77% |
| Chonky | ~123% | ~95% |

**Remaining gap:** the trap term. It still overestimates the heavy diggers (Chonky's 5-wide plow, chip 2), so they stay close to break-even.

### 9b. Carve fee (2026-12-12, second playtest pass)

With Sandwave at 1.0, boosting wasn't a challenge: filler had carve pressure 0, so a cut cost only boost time (≈0.3 fuel/cell against a 75 tank), and the budget paid mostly for cruising.

- **Carve fee:** `VehicleConfig.carveFuelBasePerCell` 0.25 is charged on **every** broken cell, filler included: `CarveCellFuelCost = base + carveFuelPerCell × pressure`.
- **Wide plows pay more:** a wide plow breaks more cells per path cell. The budget's `FuelPerPathCell` charges the fee × (2·plowHalfWidth + 1).
- **Estimate:** Sandwave pays ≈ 1 fuel per path cell, so plowing straight across the maze costs about half a tank. At 1.0 it earns ≈ 7 per note.
- **Persistence:** carves beyond what the role's Stars still need to eat no longer regrow (DUST_LIFECYCLE_AUDIT §0d).

## 10. Tank Refills modifier (2026-12-13; compiled, not playtested)
Options → Modifiers → **Tank Refills**: Off (default) / 1 / 2 / 3 / Infinite. Read through `GameModifiers`, which returns "off" in any competitive session, so Versus is unaffected.
- **Finite:** each ship counts the refills it has spent (`_tankRefillsUsed`) against the run's count (`GameModifiers.TankRefillsThisRun`). In `Vehicle.ConsumeEnergy`, hitting 0 spends one refill: full tank, refuel-coloured bloom on the status glow (`TriggerRefillFlash`), `[ENERGY] … tank refilled, N of M used`. The tutorial/sandbox rescue runs first, so refills aren't spent there. A new count applies from the next run.
- **Infinite:** `ConsumeEnergy` still records spend per `EnergySource` (the `[ENERGY]`/`[TRAP]` logs stay meaningful), then keeps the tank full and returns. It is checked live, so switching it mid-run takes effect immediately. The boost gate, low-fuel glow and `GetFleetFuelRatio01` all just see a full tank.
- **Player-directed handicap (12-24; compiled, not playtested):** co-op/solo. Running dry before the run's first motif is finished (the tutorial motif doesn't count), with no refills left, opens an **Out of Fuel** prompt instead of exploding (`GameFlowManager.OutOfFuel.cs`).
  - **Retry** restarts on the same motif with the same players, ships and handicap. It never raises the handicap.
  - **Refill Tank** fills the tank and raises the run's handicap (`RunHandicap`) by one, up to 3. After 3 the ship explodes. Nothing on screen mentions a handicap during the run.
  - The raised count behaves like the setting: after a Retry the ship refills by itself that many times before the prompt returns.
  - The saved setting is untouched until the end of the run, when TrackFinished introduces the handicap and asks whether to keep the raised count or stay at the default. Quitting mid-run keeps the old setting without asking.
- **Versus → Score (12-20):** not a modifier but the same seam. Running dry stuns the ship for 5 s while the tank refills, and carried notes drop. It is never eliminated, so both ships finish the motif (`GameModifiers.StunRefillOnEmpty`, `Vehicle.Stun.cs`). Survival keeps permadeath.
