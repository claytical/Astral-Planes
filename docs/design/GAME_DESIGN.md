# Astral Planes: game design overview

The whole game in one read: what the player does, what each system asks of them, and why the pieces are there. Numbers appear only where a rule makes no sense without them; the linked docs hold the rest.

- How the code fits together: [ECOSYSTEM.md](../../ECOSYSTEM.md), then [docs/systems/](../systems/README.md).
- Designing a level: [PUZZLE_DESIGN_GUIDE.md](PUZZLE_DESIGN_GUIDE.md), [COMPOSING_FOR_MAZES.md](COMPOSING_FOR_MAZES.md), [DIFFICULTY_SCALE.md](DIFFICULTY_SCALE.md).
- Not decided yet: [OPEN_DECISIONS.md](OPEN_DECISIONS.md).

## 1. In one paragraph
One to four players fly ships through a maze of cosmic dust and build a piece of music by playing it. Carving dust feeds **Stars**. A fed Star, once poked, throws off a **discovery node**; ramming the node releases a phrase of notes; catching the notes puts them in the loop. Each finished phrase becomes a ring on a **record**. When the motif's harvests are done the record breaks out of its vault, the players collect it, and they fly through an exit into the next motif.

## 2. Pillars

1. **Play makes the music.** Everything heard in the loop was caught by a player. Drums follow how hard the players are carving.
2. **The music makes the level.** Riffs, roles and tempo set the territory, the note positions, the Stars' appetite and the chase speeds. A motif is a song and a maze at once.
3. **The challenge is where to carve, not how much.** Fuel exists to make a route a decision. It shouldn't be a tax on playing.
4. **The world tells you.** State is shown by glow, shape, motion and sound on the thing itself, not by bars, pips or counters.
5. **Bombs change the maze.** A dropped note becomes a bomb that opens a hole; a lost node leaves its role's dust standing but without food. Play continues from there.

## 3. Core loop
| Step | The player | The system's answer | Details |
|---|---|---|---|
| 1. **Carve** | Boosts through dust | Reveals which role owns it. It regrows with a flower while that role's Stars still need food; extra carves stay open | [dust-grid](../systems/dust-grid.md) |
| 2. **Feed** | Picks which role to feed | That role's Star drains the flowers, one per note it will release | [stars](../systems/stars.md) |
| 3. **Poke** | Bumps the full Star | It ejects a discovery node | [stars](../systems/stars.md) |
| 4. **Chase** | Rams the node before its window closes | The node evades in its role's style, then bursts into notes | [track-nodes](../systems/track-nodes.md) |
| 5. **Catch** | Collects each note, digging out the trapped ones | Each catch pays fuel | [collectables](../systems/collectables.md), [traps](../systems/traps.md) |
| 6. **Place** | Lets the note deposit itself, or releases it on time | The note joins the loop | [vehicle-energy](../systems/vehicle-energy.md) |
| 7. **Ring** | Can ram the ring to undo a note before it lands | The phrase lands on the record. That role's dust hardens into **Cosmic Blocks** and the previous wall softens | [rings-records](../systems/rings-records.md) |
| 8. **Record** | Collects the record once the vault bursts | Close-up, then the record leaves and is saved | [rings-records](../systems/rings-records.md) |
| 9. **Choose** | Flies through an exit | The next motif's maze grows around the ships | [path-choice](../systems/path-choice.md) |

Steps 1–7 repeat `nodesPerStar` times per motif (2 to 8 in the motifs in play). The same role can't be harvested twice running, because its dust is the current wall. That rule turns "feed the nearest Star" into an ordering puzzle.

## 4. What the player can do
| Verb | Costs | Good for |
|---|---|---|
| **Drift** (steer without boost) | Nothing | Travel through open space |
| **Boost** | Fuel per second | Chasing, carving, ramming |
| **Carve** (boost into dust) | Fuel per broken cell, and speed in hard dust | Food, shortcuts, digging out notes |
| **Ram** | A chase | Nodes, Stars, rings, the record |
| **Release** (Groove Commander only) | Timing | Placing a note; a miss makes a bomb |

**Groove style** is chosen per player. In **Cozy Co-Pilot** (default) caught notes place themselves. In **Groove Commander** the player releases each one in its window: an outline means wait, a pulsing disc means now.

**Ships** differ in speed, mass, tank, burn, plow size, and how well they cut hard dust. They are meant as styles of play. The balance isn't there yet: Cruz and Howler burn far more than the rest ([OPEN_DECISIONS](OPEN_DECISIONS.md) 6).

## 5. What each system asks
| System | The question it puts to the player |
|---|---|
| Maze pattern | Go round, or cut through? |
| Territory | Whose dust is this, and do I need it? |
| Star personality | How do I get to this Star? (Some come to you, some back away, some hop on the beat) |
| Cosmic Blocks | If I harvest this role now, what do I wall off? |
| Discovery node | Can I catch it in time, and what do I cut on the way? |
| Trapped notes | Is this one worth digging for? |
| Fuel | Can I afford this route? |
| Exits | Where next: something new, or a replay? |

## 6. Roles
A role is a musical part with a physical character. Players should learn it by feel.

| Role | Its dust | Its node | Its notes |
|---|---|---|---|
| **Bass** | Hardest: slow and dear to cut | Holds its ground, takes several hits | Slowest; biggest bomb. Placing one triggers the drum drop |
| **Groove** | Hard (one instrument is medium) | Bursts and pauses on the beat | Short dashes |
| **Harmony** | Medium | Circles, loops back | Orbits |
| **Lead** | Soft (Guitar Wah is hard) | Dodges once, falls to one good hit | Fast |
| **Rhythm** | Softest | Bursts and pauses on the beat | Short hops |

Wall **shape** isn't part of a role's identity yet ([OPEN_DECISIONS](OPEN_DECISIONS.md) 1).

## 7. Fuel
Fuel is the run's survival resource: a ship starts full and isn't refilled between motifs.

- **Spent on** boosting, and on every cell broken. Drifting is free.
- **Earned from** catching notes. Each burst is priced to repay the work it is expected to take, for the ship that caught the node.
- **Topped up by** gravity voids (while the loop is about to grow) and the **wisp** in the space between motifs, which refills every living ship.
- **The dial** is `energyTightness` per motif: 1 repays the estimated work, lower is tighter. Only Ascending is tuned (0.32) and playtested.

So a careful route turns a profit, and cutting more than the Stars need is what empties a tank. Full model: [vehicle-energy](../systems/vehicle-energy.md).

## 8. Failure and assists
**Small failures cost time and fuel, not the run**
| What happened | Result |
|---|---|
| The node escapes or expires, or every note of a burst is lost | The harvest is refunded, but the role's flowers wilt. Feed it again from fresh dust |
| A note is dropped or released badly | A quarter of its fuel back, and a time bomb. The blast hurts ships and opens a hole that can feed Stars |
| Every route to a note is walled off | The note breaks itself out |

**An empty tank** depends on the mode:
| Where | Result |
|---|---|
| Tutorial and sandbox | Back to half a tank |
| Co-op with **Tank Refills** on (Options → Modifiers: Off, 1–3, Infinite) | Automatic refill while any remain |
| Co-op, first motif of a run | **Out of Fuel** prompt: Retry, or Refill (up to 3). At the end the game asks whether to keep the extra refills as the setting |
| Co-op, later | The ship is lost. With 2+ players, 30 s to pick another. The run ends when nobody is left |
| Versus: Score | Stunned for 5 s while the tank refills |
| Versus: Survival | Out for the match |

The assists are offered when needed and never labelled as easy mode during play.

## 9. Modes
| Mode | Players | Goal |
|---|---|---|
| **Co-op** (START / CONTINUE) | 1–4 | Finish motifs, collect records |
| **Versus: Survival** | 2–4 | Be the last ship flying |
| **Versus: Score** | 2–4 | Most points in one motif. A note is 1 point, doubled for the player who caught that burst's node |

Versus ignores modifiers and has no record vault. Results lead to Retry, New Motif or Main Menu. Details: [multiplayer](../systems/multiplayer.md).

## 10. Progression
1. **Control sandbox:** drive, boost and carve in an empty field. Once for a solo player, always for a group.
2. **Narrated tutorial:** the first phase, *Simple Loops*, is one motif (Platform Zero) with a narrator who reacts to what the player does.
3. **Phases:** Phase One → New World → Get to Work, five motifs each. Finishing the tutorial opens Phase One. Each later phase opens once every motif before it has a record.
4. **Within a run:** exits offer the next motifs forward. Colour marks new ground; black and white marks motifs already played. The last phase leads back to Phase One.
5. **Between runs:** every record is saved. The carousel plays them back and starts a run from any unlocked motif. A finished run ends by replaying its own records.

**What the order teaches.** Platform Zero and four of Phase One's five motifs have two roles, so they teach carving, routing and fuel. A New Discovery, the last, is the first with a real choice of order. New World keeps three roles but uses one maze throughout. Get to Work asks for planning. The curve has known gaps ([OPEN_DECISIONS](OPEN_DECISIONS.md) 8–10).

## 11. Difficulty levers
| Lever | Makes harder |
|---|---|
| Maze pattern, filler | Routing |
| Role set and note counts | Ordering, amount of carving |
| `nodesPerStar` | Length, planning |
| `trapDifficultyTier` (0–5) | Digging |
| `captureWindow` (Onboarding to Mastery) | The chase |
| Star personality | Reaching the Star |
| `energyTightness` | Fuel |
| Tempo | Reaction |

Raise one or two at a time. Scores and the tier reference: [DIFFICULTY_SCALE](DIFFICULTY_SCALE.md).

## 12. Feedback principles
- **Tell it in the world.** A low tank is a pulse on the ship, hardness is the grain of the dust, the next wall is dust already swelling. Avoid new HUD elements.
- **Warn before you punish.** Bombs show their true blast radius, the coming wall previews itself while it can still be cut, and a node shows how many loops it has left.
- **On the beat.** Pulses, hops and landings follow the drum clock, so the visuals can be read as rhythm.
- **One colour, one meaning.** Role colours mean roles. Dust that can't be cut and has no role uses the single inert colour.
- **Words.** Player-facing text says "Star", "record" and "note". Class names stay in the code.

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
