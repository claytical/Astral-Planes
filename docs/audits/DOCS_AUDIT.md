# Documentation audit (2026-12-26)

**Scope:** `ECOSYSTEM.md`, `docs/systems/` (20 docs and the README) and `docs/design/` (three guides), checked against the working tree on top of `d06ec808`. 33 script commits had landed since the system docs were rewritten on 2026-12-08.
**Changed:** documentation only. No code, assets, scenes or prefabs. Nothing was run in Unity.

## Method
1. A script compared every identifier, link, anchor, asset path and `.cs` file name in the docs with the repo.
2. Rules, defaults, event consumers and "Open items" were read against the owning code. Values come from the asset first, then the C# default when the key isn't serialized.
3. Per-motif values came from the `MotifProfile` assets and `Phase Library.asset`, including uncommitted edits.
4. Where two docs disagreed, the code decided.

## What had drifted
The structure held up: nearly every identifier and link still resolved. The drift was in rules and values.

| Area | The docs said | The code does |
|---|---|---|
| Regrowth | A carved role cell always regrows in 3 s | Only while its Stars need food; surplus carves stay open for the motif |
| Note fuel | 5–16 by role hardness; "a note pays about 10× what carving costs" | A per-burst budget, 2–25 per note × `energyTightness`; a 0.75 fee on every broken cell |
| Exit wisp | Refuels one ship, or every ship (docs disagreed) | Every living ship |
| Drum level | 0.79 | 1 |
| Path choice | Portal approach at 6 cells | 10 (uncommitted asset edit) |
| Phase order | Platform Zero opens Phase One; Building ends it | Platform Zero is its own tutorial phase; Building ends Get to Work |
| Star behaviour | Default / Fast / Quick per motif | Weighted personalities per motif |
| Difficulty scores | Old capture windows, Stars and harvest counts | Work and Pressure recomputed |

**Missing from the docs, now covered:** empty-tank order (refills, prompt, stun), fuel budget, handicap, screen edges, sealed-note force-open, sealed-Star escape, vault edge gap, seed wilting and orphan heal, clash avoidance, the demo build, rejected uploads, the MODIFIERS menu and the rematch flow.

## New docs
- [GAME_DESIGN.md](../design/GAME_DESIGN.md): the whole game in one read. Its pillars are inferred and need confirming.
- [OPEN_DECISIONS.md](../design/OPEN_DECISIONS.md): 19 undecided design questions, each with a recommendation.

## Problems found in the project (not fixed)
| # | Problem | Effect |
|---|---|---|
| 1 | `TelemetryConfig.asset` `phaseIdMapping` lists an older phase set. Simple Loops, Phase One and New World are missing | A run that visits any of them is refused (`unknown_phase_id`) and its file moves to `Rejected/`. The warning shows only with verbose logging. The new numbers must match the server's |
| 2 | No motif in the Phase Library reaches `nodesPerStar` 9 | SuperNodes can't appear in play ([OPEN_DECISIONS](../design/OPEN_DECISIONS.md) 8) |
| 3 | `DiscoveryTrackNodeConfig.exhaustEnergyFraction` does nothing; `PaintDustExhaust` has no live caller | A dead knob |
| 4 | `Utilities/PhaseSessionData.cs` holds only comments | Clutter |
| 5 | Platform Zero Remix's display name is also "Platform Zero" | Two motifs with one name, if both ship |
| 6 | Maze and dust assets keep keys no code reads (`dustTiming`, `territoryStrategy`), and the fuel-budget and surplus-regrow knobs aren't written to their assets yet | Harmless; a reserialize fixes both |

## Needs Unity
**Rerun these reports.** Their tables predate A New Discovery's retune, the new mazes and harvest counts on Midnight Junction and Silhouette Ballroom, Phantom Strut at 6 harvests, and the new phase order.

| Report (Tools/Astral Planes/) | Table | Last run |
|---|---|---|
| Report Motif Energy Budget | [ENERGY_AUDIT_TABLES](ENERGY_AUDIT_TABLES.md) | 2026-12-14 |
| Report Motif Trap Difficulty | [TRAP_DIFFICULTY_TABLES](TRAP_DIFFICULTY_TABLES.md) | 2026-12-14 |
| Report Motif Strategy | [STRATEGY_TABLES](STRATEGY_TABLES.md) | 2026-12-16 |
| Report Motif Composition | [COMPOSITION_TABLE](COMPOSITION_TABLE.md) | 2026-12-16 |

**Needs a person:**
- Navigation and Territory scores for Midnight Junction and Silhouette Ballroom on their new mazes ([DIFFICULTY_SCALE](../design/DIFFICULTY_SCALE.md)). Their composites are blank until then.
- Scores for Phase One, New World and Building.
- Playtests: most behaviour added since 2026-12-07 is compiled but not played. Each system doc's Open items says what.

## Limits
- The new Work and Pressure scores are mechanical: old work scaled by harvest count, and averaged tier, Star and speed scores.
- Payback figures in COMPOSING_FOR_MAZES §8 come from the 2026-12-14 table.
- "Works" here means "the code reads that way", not "seen in play".
