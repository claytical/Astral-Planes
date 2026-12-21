# Strategy audit: Building as the exemplar (2026-12-16)

**Question:** Building (`Tranceway/Building.asset`) is the first motif where *which role you harvest* matters. What makes it work, which other motifs have it, and how should role count, `nodesPerStar` and maze be chosen?

**Basis:** code and assets, not playtests. The numbers come from a one-off script, checked against the first tool run on 2026-12-16 (small rounding differences). The tool is **Tools/Astral Planes/Report Motif Strategy**. It writes [STRATEGY_TABLES.md](STRATEGY_TABLES.md) from the live assets; if the two disagree, trust the tool.

**Terms**
- **N**: `nodesPerStar`, the harvests that finish a motif, shared by all roles.
- **Order**: a legal sequence of N harvests. A role can't be harvested twice running, because its dust is walled, unless no other role has an empty bin.
- **Work**: flowers ÷ (1 − carve resistance). A riff longer than the loop folds into one bar, so flowers are its distinct steps within the bar.
- **Live role**: mean work within 2.5× the second-cheapest role. A role above that is a **dead choice**: you only take it when forced.
- **Race**: filling one role's 4 bins so its next Star ejects a SuperNode, then catching every shard to end the motif early.

---

## 1. What makes Building work

4 roles, N = 8, Windows maze (78% walls), Beat Dancer Stars.

| Role | Flowers | Work | Share of walls | Part it plays |
|---|---|---|---|---|
| Lead (Contact) | 2 | 2.9 | 19% | Cheapest, and charges almost by accident |
| Rhythm (Jazz Keys) | 6 | 6.7 | 31% | Cheap to carve, but walls off the most map |
| Harmony (Soul Oohs) | 3 | 7.1 | 22% | Middle |
| Bass (Upright Bass) | 5 | 22.7 | 28% | Over 3× any other role: a dead choice |

Five things combine:
1. **Many orders, with stakes.** 8,748 legal orders; the dearest costs 3.1× the cheapest (38 to 119 work).
2. **The wall forces a plan.** You always need a second role, so every pick also decides what is open next.
3. **Geography answers back.** In a nearly solid field, walling a role really changes where you can go.
4. **Stars can interfere.** A stray touch on a charged Star ejects its node.
   - *Caught:* a harvest is spent. Straight after your main role that is the gap harvest you needed anyway; otherwise it is wasted.
   - *Ignored:* no harvest is spent, but that role's flowers wilt and no other Star can eject until the node expires.
5. **A shortcut to race for.** This is the part that doesn't quite work yet (§2).

## 2. The race needs N ≥ 9

Filling role A takes A·B·A·B·A·B·A, which is 7 harvests. A is then walled, so an 8th harvest from another role has to bring its Star back. At N = 8 that 8th harvest ends the motif normally.

| N | Race |
|---|---|
| ≤ 8 | Not possible |
| 9 | Possible, with no stray harvest allowed |
| 10 | One stray allowed, saves 2 harvests |
| 12 | Three strays allowed, saves 4 |

- General rule: harvests saved = N − 8; strays allowed = N − 9.
- A role with several voices (Rhythm in Phantom Strut, Rooftop Hop, Opalite, Machine Room, Switchyard, Parallax Garden) needs 4 harvests per voice, so it is a poor race target.
- N = 9 is also where alternating two roles runs out of bins (4 + 4). From there the player must race or open a third role.
- **Only Parallax Garden (N = 12) offers the race today.** Six motifs sit exactly one harvest short: Building, Phantom Strut, Assembly Line Shuffle, Funhouse Stumble, Opalite and Rooftop Hop.

## 3. Scorecard

"Spread" is dearest ÷ cheapest order. "Race work" runs up to the SuperNode, without the chase.

| Phase | Motif | Roles | N | Orders | Work (min / mean / max) | Spread | Live | Dead choice | Race |
|---|---|---|---|---|---|---|---|---|---|
| Simple Loops | Tutorial | 1 | 2 | 1 | 6 / 6 / 6 | 1.0 | 1/1 | | – |
| Phase One | Platform Zero | 2 | 2 | 2 | 15 / 15 / 15 | 1.0 | 2/2 | | – |
| | Ascending | 2 | 3 | 2 | 43 / 56 / 69 | 1.6 | 2/2 | | – |
| | Arrival | 2 | 2 | 2 | 25 / 25 / 25 | 1.0 | 2/2 | | – |
| | Space | 2 | 2 | 2 | 21 / 21 / 21 | 1.0 | 2/2 | | – |
| | Adventure Awaits | 2 | 4 | 2 | 59 / 59 / 59 | 1.0 | 2/2 | | – |
| | A New Discovery *(before the retune in §6)* | 3 | 3 | 12 | 30 / 45 / 60 | 2.0 | 3/3 | | – |
| Phase One, Somnambulist | **Building** | 4 | 8 | 8,748 | 38 / 79 / 119 | 3.1 | 3/4 | Bass | one short |
| New World | Curiosities | 3 | 3 | 12 | 43 / 58 / 72 | 1.7 | 3/3 | | – |
| | Picking Up | 3 | 3 | 12 | 39 / 91 / 143 | 3.6 | 2/3 | Bass | – |
| | Grand Entrance | 3 | 3 | 12 | 37 / 62 / 87 | 2.4 | 3/3 | | – |
| | The View | 3 | 4 | 24 | 56 / 87 / 104 | 1.9 | 2/3 | Harmony | – |
| | Reminisce | 3 | 3 | 12 | 50 / 74 / 98 | 2.0 | 3/3 | | – |
| Somnambulist | Switchyard | 5 | 5 | 1,280 | 20 / 44 / 81 | 4.1 | 4/5 | Bass | – |
| | Last Light Boogie | 4 | 6 | 972 | 34 / 74 / 112 | 3.3 | 3/4 | Bass | – |
| | Platform Zero Remix | 4 | 6 | 972 | 24 / 54 / 85 | 3.6 | 4/4 | | – |
| Tranceway | Phantom Strut | 4 | 8 | 8,748 | 56 / 124 / 193 | 3.5 | 3/4 | Groove | one short |
| | Assembly Line Shuffle | 4 | 8 | 8,748 | 95 / 153 / 210 | 2.2 | 4/4 | | one short |
| | Machine Room | 4 | 4 | 108 | 58 / 86 / 114 | 2.0 | 4/4 | | – |
| | Midnight Junction | 4 | 7 | 2,916 | 41 / 67 / 90 | 2.2 | 4/4 | | – |
| Hypnagogic | Silhouette Ballroom | 3 | 6 | 96 | 37 / 75 / 95 | 2.6 | 2/3 | Bass | – |
| | Parallax Garden | 4 | 12 | 547,434 | 75 / 162 / 203 | 2.7 | 3/4 | Bass | **yes**: 37 race work vs 75 |
| Reverie | Funhouse Stumble | 4 | 8 | 8,748 | 91 / 134 / 174 | 1.9 | 4/4 | | one short |
| | Opalite (Deja Vu Disco) | 5 | 8 | 81,920 | 37 / 140 / 234 | 6.3 | 2/5 | Bass, Groove, Lead | one short |
| Fugue | Rooftop Hop | 4 | 8 | 8,748 | 79 / 121 / 162 | 2.1 | 4/4 | | one short |

## 4. Findings

1. **Phase One jumps from 12 orders to 8,748.** Five of its motifs have two roles, where only the first pick is a choice, and in four of those both orders cost the same. A New Discovery is the only step before Building.
2. **The dead choice is usually Bass** (7 of the 9 motifs that have one). Upright Bass resistance (0.78) multiplies each note by about 4.5, so 5 Bass notes cost more than 15 Lead notes. Three or four notes is usually the most that keeps Bass live.
3. **More roles doesn't mean more choice.** Opalite has five roles but two live ones. Platform Zero Remix, with four, has the better decision.
4. **New World is one puzzle five times:** same maze (Nested Boxes), same Stars, three roles, N 3–4.
5. **Maze decides whether the wall matters.** In thin or open mazes (Boulevards, Diamond Lattice, Wavy Currents) walling a role is mostly cosmetic. In thick or solid ones (Windows, Plus Plazas, Round Clearings, Fat Ribbons) it redraws the map. Judged from wall share and trap tables, not play.
6. **DIFFICULTY_SCALE probably overstates Parallax Garden's Work.** Its "9 notes per bin" matches unfolded 64-step riffs; folded to the 32-step loop it averages about 5 flowers.

## 5. Design rules

*Also in [PUZZLE_DESIGN_GUIDE §10](../design/PUZZLE_DESIGN_GUIDE.md), next to the other levers. Keep the two in step.*

| Intent | Roles | N | Maze |
|---|---|---|---|
| Teach the loop | 2 | 2–3 | Thin Tunnels, Lanes |
| Teach order choice | 3, all live | 4–5 | Braided Tunnels, gated Rings |
| Order puzzle | 4, at least 3 live | 6–8 | Thick Lanes, Rings, Gentle Chambers |
| Race | 4, at least 3 live, one a single-voice target | 10, or 12 to be forgiving | Solid: Windows, Boxes |

**Roles**
- Three is the minimum for a real choice. A fifth role helps only if it is live.
- Keep every role within 2.5× the second-cheapest, unless one is a deliberate toll. Change the note count first; resistance is shared with other motifs.
- Give one role 2–3 notes as the stray risk. More than one makes Stars go off constantly.
- Make the best race target awkward in another way: a large territory, or far from the start.

**nodesPerStar**
- Pick it from the table in §2, not by feel. Avoid 9.
- N = 8 is fine for an order puzzle. Just don't expect the SuperNode.

**Maze**
- If role choice is the point, use a closed maze.
- Raise one thing at a time: a solid maze already adds digging, traps and fuel cost.

## 6. Recommended retunes

Only A New Discovery's is applied (2026-12-16). "After" values are from the same model; all need playtesting.

| Motif | Change | After |
|---|---|---|
| **Building** | N 8 → 10; Bass 5 → 3 notes | 4/4 live. Race 38 work vs 52 for the cheapest normal finish, one stray allowed |
| **A New Discovery** ✓ applied | N 3 → 5; trap tier 4 → 3 to offset the length | 48 orders: a real step towards Building |
| **Funhouse Stumble** | N 8 → 10 | Race 91 vs 134. All roles already live. May also fill the empty difficulty tier 4 |
| **Parallax Garden** | Bass to 3 flowers per bar | 4/4 live, race unchanged |
| **Opalite** | Harmony 3 → 4, Bass 7 → 4, Groove 4 → 3 notes | 5/5 live (was 2/5) |
| **New World** | A different maze for most motifs; N 3, 4, 4, 5, 6 in play order | 12 → 96 orders instead of five repeats |
| Picking Up | Bass 14 → 8 notes | 3/3 live |
| The View | Harmony 16 → 12 notes | 3/3 live |
| Last Light Boogie | Bass averaging 4 notes | 4/4 live |
| Silhouette Ballroom | Bass averaging 3 notes | 3/3 live |
| Phantom Strut | Groove 4 → 3 notes | 4/4 live |
| Assembly Line Shuffle, Midnight Junction, Remix, Rooftop Hop | None | Good order puzzles without a race |

Start with Building and A New Discovery: they decide whether Phase One teaches the idea. Raising N also raises fuel use, so rerun the energy and trap reports after any change.

## 7. Code changes made with this audit (2026-12-16)

Compiled; **not playtested**.

- **A SuperNode needs four rings, not just a wide loop.** New `InstrumentTrack.IsFullyExpanded`: full width, and every bin completed at least once this motif. Before, Switchyard's Lead could start at full width because of a 128-step riff, making its first Star a SuperNode; losing every note of a 4th burst also unlocked one.
- **A partial catch no longer strands the motif.** The end-of-motif cleanup (clear Stars, zero the harvest budget, fade the dust) now runs only on a full sweep. After a partial catch, the filled rings stay for a normal ring's lifetime and the remaining harvests still count.

**Left alone: rings barely decay.** `CompleteBurst` passes `BinSize()` (steps) where `ComputeEffectiveAscendLoops` expects a bin count, so Building's rings last about 66 loops instead of 4–10. Decision 2026-12-16: keep the current feel. Fixing it would add a clock to the race and need a full retune. `InstrumentTrack.HarvestAscendLoops` uses the same value on purpose.

**Play checks**
- [ ] Switchyard: the first Lead Star has no striped ring and ejects a normal node.
- [ ] Building with N set to 10: alternate two roles. The striped ring appears on the main role's Star after the 8th harvest.
- [ ] Catch all the shards: the motif ends.
- [ ] Miss one: Stars and dust stay, the record looks right with the extra rings, and the motif can still be finished.
- [ ] Lose every note of a role's 4th burst: its next Star ejects a normal node.
