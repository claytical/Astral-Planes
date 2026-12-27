# Open design decisions

Questions about how the game *should* behave that nobody has settled. Each has what happens today, the options, and a recommendation. Recommendations are suggestions from reading the code and audits; none has been playtested.

When one is decided, move the rule into its system doc or guide and the row into [Decided](#decided). Engineering debt stays in the system docs' "Open items".

## Identity and readability
| # | Question | Today | Options | Recommendation | Source |
|---|---|---|---|---|---|
| 1 | Should each role have a signature wall shape? | Shape comes from the maze pattern and the motif, never the role. Bass walls look different in every motif | (a) Default shape per role: Bass Ridge, Harmony Continent, Lead Archipelago, Groove Glade, Rhythm Island. (b) Keep per motif | **(a)**, as a default a motif can override, tried on two motifs first. Dust, nodes and notes already have a role character; walls are the exception | [ROLE_SHAPE_AUDIT](../audits/ROLE_SHAPE_AUDIT.md) F1 |
| 2 | How should an unfinished record look? | A record cut short draws its rings with no role and at default speed | (a) Keep. (b) Role colours for finished rings, a visible gap for the rest | **(b)**: the player did earn those rings | [rings-records](../systems/rings-records.md) |

## Fuel and ships
| # | Question | Today | Options | Recommendation | Source |
|---|---|---|---|---|---|
| 3 | How tight should each motif be? | Only Ascending is tuned (0.32). The rest use 1.0, which pays well above what a careful player spends | (a) Tune each by playtest. (b) Lower the default for all | **(a)** for Phase One, reading `[ENERGY:BURST]`. Change the default only if they all land near the same value | [vehicle-energy](../systems/vehicle-energy.md) |
| 4 | Should digging pay back heavy ships so well? | At Ascending's tuning, Chonky earns back about 95% of what it spends, Swoop about 48% (modelled) | (a) Scale the trap part by plow size and chip. (b) Accept it as Chonky's strength | **(a)**. The budget exists to even ships out | [ENERGY_AUDIT](../audits/ENERGY_AUDIT.md) §9a |
| 5 | Should boosting against several cells drain once per cell? | Yes, it stacks, so a ship wedged in a corner drains several times faster | (a) Charge only the hardest cell. (b) Cap the total. (c) Keep | **(a)**. A wedge is usually an accident, and the player can't read the difference | [ENERGY_AUDIT](../audits/ENERGY_AUDIT.md) F5 |
| 6 | Is ship choice a style or a difficulty setting? | Cruz (50 tank, 25/s) and Howler (125 tank, 40/s) burn far more than the others | (a) Bring both nearer the pack. (b) Keep, and label them as expert ships | **(a)**, starting with Howler's burn (R4) | [ENERGY_AUDIT](../audits/ENERGY_AUDIT.md) R4, [PUZZLE guide](PUZZLE_DESIGN_GUIDE.md) §12.8 |
| 7 | Should light ships need 5 hits to catch a Bass node? | Yes, at strength 180 | (a) Lower to about 150. (b) Keep | **Playtest first**, then (a) if the chase drags | [track-nodes](../systems/track-nodes.md) |

## Levels and progression
| # | Question | Today | Options | Recommendation | Source |
|---|---|---|---|---|---|
| 8 | Should players be able to reach a SuperNode? | It needs `nodesPerStar` ≥ 9. Only Parallax Garden has that, and it isn't in the Phase Library, so **nobody can** | (a) Building to 10 harvests, Bass from 5 notes to 3. (b) Put Parallax Garden back. (c) Lower the requirement. (d) Shelve SuperNodes | **(a)**. It also gives the last motif a goal of its own | [STRATEGY_AUDIT](../audits/STRATEGY_AUDIT.md) §6 |
| 9 | When should order choice be taught? | Platform Zero and four of Phase One's five motifs have two roles, so the first real choice is A New Discovery | (a) A third role in Arrival or Space. (b) Keep it as the phase's finale | **(a)**, on one motif | [PUZZLE guide](PUZZLE_DESIGN_GUIDE.md) §12.8 |
| 10 | Should New World stay on one maze? | All five motifs use Nested Boxes and Patroller Stars, with 3–4 harvests | (a) A different maze for most, harvests rising 3 to 6. (b) Keep, as a rest between phases | **(a)** | [STRATEGY_AUDIT](../audits/STRATEGY_AUDIT.md) §4, §6 |
| 11 | What fills difficulty tiers 1 and 4? | No scored motif sits in either. Phase One, New World and Building aren't scored, so the real curve is unknown | (a) Score what's in the Phase Library first. (b) Retune Funhouse Stumble into tier 4 now | **(a)**. Re-judge Midnight Junction and Silhouette Ballroom at the same time; their mazes changed | [DIFFICULTY_SCALE](DIFFICULTY_SCALE.md) |

## Dust, traps and bombs
| # | Question | Today | Options | Recommendation | Source |
|---|---|---|---|---|---|
| 12 | May a ship hold a cell open by nosing it? | Yes. Clearing an empty cell again restarts its regrow timer | (a) Keep. (b) Let the timer run | **(a)**, written down as a rule. It costs the player position, and surplus carves already stay open | [dust-grid](../systems/dust-grid.md) F5 |
| 13 | Can a note in a one-cell pocket be grabbed without carving? | Unknown. The trap model assumes not. If it can, thin walls don't trap and most of Phase One's traps vanish | (a) Accept. (b) Seal such notes | **Measure first**: compare `caughtTrappedNoCarve` with `caughtTrapped` in `[TRAP:RUN]` | [TRAPPED_NOTES_AUDIT](../audits/TRAPPED_NOTES_AUDIT.md) §8.8 |
| 14 | Is a deliberately missed Bass note a valid tool? | It opens a room-sized hole, much of it permanent, and plants Bass food, for three quarters of a note's fuel | (a) Embrace it. (b) Shrink the permanent share (0.40) | **(a)**. It fits "a mistake changes the maze". Check it isn't the best move in thick-walled motifs | [PUZZLE guide](PUZZLE_DESIGN_GUIDE.md) §12.8 |

## Built but unused: keep or remove
| # | Question | Today | Recommendation | Source |
|---|---|---|---|---|
| 15 | Screen wrap | The code exists; `wrapEnabled` is off in GeneratedTrack | **Remove**, unless a mode wants it. Exits and note landing both assume solid edges | [vehicle-energy](../systems/vehicle-energy.md) Screen edges |
| 16 | Regrow delay per call | Every caller passes "use the default" | **Remove** the parameter | [dust-grid](../systems/dust-grid.md) F3 |
| 17 | Node exhaust fuel (`exhaustEnergyFraction`) | Does nothing; exhaust painting has no live caller | **Remove** | [track-nodes](../systems/track-nodes.md) |
| 18 | Glowing title text (`GlowPulseText`) | Placed in Main and TrackSelection, does nothing | **Remove**, or restore the glow if it's missed | [menus](../systems/menus-settings-saves.md) |
| 19 | Living Score prompt in its own panel | The only prompt outside `ModalMenu` | **Move it** into ModalMenu for one look and one set of controls | [OPTIONS_MENU_DESIGN](../audits/OPTIONS_MENU_DESIGN.md) Q5 |

## Decided
| Question | Decision |
|---|---|
| Rings last about 66 loops because the code passes steps where it expects bins | Keep the feel (2026-12-16). Fixing it would add a clock to every motif and need a full retune ([STRATEGY_AUDIT](../audits/STRATEGY_AUDIT.md) §7). Revisit only alongside 8 |
| Who does the exit wisp refuel? | Every living ship (2026-12-04) |
| Should surplus carves regrow? | No, they stay open for the motif (2026-12-12) |
| Is Ascending the reference for Standard difficulty? | Yes (2026-12-13) |
| Does a dry tank eliminate a ship in Versus: Score? | No, it stuns the ship (2026-12-20) |

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
