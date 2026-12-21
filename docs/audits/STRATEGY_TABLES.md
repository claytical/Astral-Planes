# Strategy tables (generated)

Generated 2026-12-16 10:16 by **Tools/Astral Planes/Report Motif Strategy**. Don't edit by hand; the reading is in [STRATEGY_AUDIT.md](STRATEGY_AUDIT.md).

- **Orders**: legal sequences of N harvests (no role twice running, unless it is the only one with empty bins).
- **Work**: flowers ÷ (1 − carve resistance), summed over the motif: cheapest / mean / dearest order.
- **Live roles**: mean work within 2.5× the second-cheapest role.
- **Race**: fill one role's 4 bins and reach its SuperNode before N runs out. The motif ends early only if every SuperNode shard is caught.
- **Race work**: up to the SuperNode, without the chase. Compare it with the cheapest order.

## Motifs

| Phase | Motif | Roles | N | Orders | Work | Live | Race | Race work | Maze (walls) | Stars | Flags |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Simple Loops | Tutorial Motif | 1 | 2 | 1 | 5.7 / 5.7 / 5.7 | 1/1 | none | – | Strokes - Boulder Scatter (39%) | Default Star Behavior | one role: nothing to choose |
| Phase One | Platform Zero | 2 | 2 | 2 | 15.1 / 15.1 / 15.1 | 2/2 | no (7 short) | – | Tunnels - Boulevards (33%) | Curious Star | two roles: only the first pick is a choice |
| Phase One | Ascending | 2 | 3 | 2 | 43.2 / 56.3 / 69.4 | 2/2 | no (6 short) | – | Tunnels - Long Hallways (34%) | Curious Star | two roles: only the first pick is a choice |
| Phase One | Arrival | 2 | 2 | 2 | 25.3 / 25.3 / 25.3 | 2/2 | no (7 short) | – | Tunnels - Braided Loops (35%) | Curious Star | two roles: only the first pick is a choice |
| Phase One | Space | 2 | 2 | 2 | 20.8 / 20.8 / 20.8 | 2/2 | no (7 short) | – | Tunnels - Gentle Chambers (48%) | Curious Star | two roles: only the first pick is a choice |
| Phase One | Adventure Awaits | 2 | 4 | 2 | 59.2 / 59.2 / 59.2 | 2/2 | no (5 short) | – | Tunnels - Braided Loops Existing (45%) | Curious Star | two roles: only the first pick is a choice |
| Phase One | A New Discovery | 3 | 3 | 12 | 30.3 / 43.6 / 56.9 | 3/3 | no (6 short) | – | Tunnels - Braided Loops Existing (45%) | Curious Star | same maze as the motif before it |
| Phase One, Somnambulist Station | Building | 4 | 8 | 8,748 | 38.1 / 78.6 / 119.1 | 3/4 | no (1 short) | – | Windows (76%) | Dancer Star | Bass is a dead choice (23 work); race is one harvest short |
| New World | Curiosities | 3 | 3 | 12 | 41.6 / 56.4 / 71.3 | 3/3 | no (6 short) | – | Rings - Nested Boxes (40%) | Patroller Star |  |
| New World | Picking Up | 3 | 3 | 12 | 39.2 / 91.1 / 143 | 2/3 | no (6 short) | – | Rings - Nested Boxes (40%) | Patroller Star | Bass is a dead choice (64 work); same maze as the motif before it |
| New World | Grand Entrance | 3 | 3 | 12 | 37 / 62.2 / 87.4 | 3/3 | no (6 short) | – | Rings - Nested Boxes (41%) | Patroller Star | same maze as the motif before it |
| New World | The View | 3 | 4 | 24 | 55.8 / 87.4 / 103.9 | 2/3 | no (5 short) | – | Rings - Nested Boxes (40%) | Patroller Star | Harmony is a dead choice (38 work); same maze as the motif before it |
| New World | Reminisce | 3 | 3 | 12 | 50.1 / 74.1 / 98.2 | 3/3 | no (6 short) | – | Rings - Nested Boxes (41%) | Patroller Star | same maze as the motif before it |
| Somnambulist Station | Switchyard | 5 | 5 | 1,280 | 19.8 / 45.3 / 86 | 4/5 | no (4 short) | – | Tunnels - Long Hallways (34%) | Teaser Star | Bass is a dead choice (23 work); Rhythm has 4 voices: poor race target |
| Somnambulist Station | Last Light Boogie | 4 | 6 | 972 | 34 / 76.4 / 116.1 | 3/4 | no (3 short) | – | Tunnels - Braided Loops (35%) | Teaser Star | Bass is a dead choice (27 work) |
| Somnambulist Station | Platform Zero Remix | 4 | 6 | 972 | 23.8 / 54.2 / 84.9 | 4/4 | no (3 short) | – | Tunnels - Boulevards (24%) | Teaser Star |  |
| Tranceway | Phantom Strut | 4 | 8 | 8,748 | 57.8 / 127.7 / 197.6 | 3/4 | no (1 short) | – | Lanes - Wavy Currents (26%) | Burrower Star | Groove is a dead choice (27 work); Rhythm has 3 voices: poor race target; race is one harvest short |
| Tranceway | Assembly Line Shuffle | 4 | 8 | 8,748 | 89.4 / 152.6 / 215.8 | 4/4 | no (1 short) | – | Lanes - Dashed Strafes (24%) | Burrower Star | race is one harvest short |
| Tranceway | Machine Room | 4 | 4 | 108 | 57.6 / 88.7 / 118.4 | 4/4 | no (5 short) | – | Lanes - Fat Ribbons (35%) | Burrower Star | Rhythm has 3 voices: poor race target |
| Tranceway | Midnight Junction | 4 | 7 | 2,916 | 39 / 65.3 / 89.8 | 4/4 | no (2 short) | – | Lanes - Diamond Lattice (23%) | Burrower Star |  |
| Hypnagogic Array | Silhouette Ballroom | 3 | 6 | 96 | 40 / 81.2 / 104.7 | 2/3 | no (3 short) | – | Boxes - Round Clearings (54%) | Skittish Star | Bass is a dead choice (27 work) |
| Hypnagogic Array | Parallax Garden | 4 | 12 | 547,434 | 75.2 / 162 / 202.8 | 3/4 | yes: saves 4, strays 3 | 37.5 via Harmony | Boxes - Plus Plazas (69%) | Skittish Star | Bass is a dead choice (32 work); Rhythm has 2 voices: poor race target |
| Reverie Cluster | Funhouse Stumble | 4 | 8 | 8,748 | 90.2 / 131 / 167.6 | 4/4 | no (1 short) | – | Rings - Spiral Gates (33%) | Nester Star | race is one harvest short |
| Reverie Cluster | Opalite | 5 | 8 | 81,920 | 37.1 / 140.4 / 233.9 | 2/5 | no (1 short) | – | Rings - Widening Orbits (32%) | Nester Star | Bass is a dead choice (32 work); Groove is a dead choice (27 work); Lead is a dead choice (20 work); Rhythm has 3 voices: poor race target; race is one harvest short |
| Fugue Frontier | Rooftop Hop | 4 | 8 | 8,748 | 79.2 / 120.6 / 162.4 | 4/4 | no (1 short) | – | Strokes - Starburst (31%) | Dancer Star | Rhythm has 3 voices: poor race target; race is one harvest short |

## Roles

Hair-trigger = 3 flowers or fewer: the Star charges almost by accident.

| Motif | Role | Voices | Flowers per harvest | Work per harvest | Share of walls | Notes |
|---|---|---|---|---|---|---|
| Tutorial Motif | Lead | 1 | 2 | 2.9 | 100% | hair-trigger |
| Platform Zero | Lead | 1 | 1 | 1.4 | 38% | hair-trigger |
| Platform Zero | Bass | 1 | 3 | 13.6 | 62% | hair-trigger |
| Ascending | Lead | 1 | 4 | 5.7 | 43% |  |
| Ascending | Bass | 1 | 7 | 31.8 | 57% |  |
| Arrival | Lead | 1 | 5 | 7.1 | 53% |  |
| Arrival | Bass | 1 | 4 | 18.2 | 47% |  |
| Space | Lead | 1 | 5 | 7.1 | 56% |  |
| Space | Bass | 1 | 3 | 13.6 | 44% | hair-trigger |
| Adventure Awaits | Lead | 1 | 8 | 11.4 | 58% |  |
| Adventure Awaits | Bass | 1 | 4 | 18.2 | 42% |  |
| A New Discovery | Harmony | 1 | 4 | 9.4 | 28% |  |
| A New Discovery | Lead | 1 | 8 | 11.4 | 40% |  |
| A New Discovery | Bass | 1 | 5 | 22.7 | 32% |  |
| Building | Lead | 1 | 2 | 2.9 | 19% | hair-trigger |
| Building | Rhythm | 1 | 6 | 6.7 | 31% |  |
| Building | Harmony | 1 | 3 | 7.1 | 22% | hair-trigger |
| Building | Bass | 1 | 5 | 22.7 | 28% | dead choice |
| Curiosities | Harmony | 1 | 4 | 9.4 | 25% |  |
| Curiosities | Bass | 1 | 5 | 22.7 | 26% |  |
| Curiosities | Lead | 1 | 17 | 24.3 | 49% |  |
| Picking Up | Harmony | 1 | 5 | 11.8 | 25% |  |
| Picking Up | Lead | 1 | 11 | 15.7 | 35% |  |
| Picking Up | Bass | 1 | 14 | 63.6 | 40% | dead choice |
| Grand Entrance | Bass | 1 | 2 | 9.1 | 21% | hair-trigger |
| Grand Entrance | Harmony | 1 | 8 | 18.8 | 29% |  |
| Grand Entrance | Lead | 1 | 24 | 34.3 | 50% |  |
| The View | Bass | 1 | 3 | 13.6 | 22% | hair-trigger |
| The View | Lead | 1 | 10 | 14.3 | 34% |  |
| The View | Harmony | 1 | 16 | 37.6 | 44% | dead choice |
| Reminisce | Bass | 1 | 3 | 13.6 | 21% | hair-trigger |
| Reminisce | Lead | 1 | 16 | 22.9 | 39% |  |
| Reminisce | Harmony | 1 | 16 | 37.6 | 39% |  |
| Switchyard | Harmony | 1 | 2 | 3.8 | 14% | hair-trigger |
| Switchyard | Rhythm | 4 | 4.3 | 4.7 | 21% |  |
| Switchyard | Lead | 1 | 4 | 5.3 | 22% |  |
| Switchyard | Groove | 1 | 4 | 8.9 | 21% |  |
| Switchyard | Bass | 1 | 5 | 22.7 | 22% | dead choice |
| Last Light Boogie | Rhythm | 1 | 3.3 | 3.6 | 21% |  |
| Last Light Boogie | Harmony | 1 | 4 | 7.6 | 22% |  |
| Last Light Boogie | Lead | 1 | 7.5 | 10 | 31% |  |
| Last Light Boogie | Bass | 1 | 6 | 27.3 | 26% | dead choice |
| Platform Zero Remix | Rhythm | 1 | 2 | 2.2 | 19% | hair-trigger |
| Platform Zero Remix | Harmony | 1 | 3 | 5.7 | 22% | hair-trigger |
| Platform Zero Remix | Lead | 1 | 8.5 | 11.3 | 37% |  |
| Platform Zero Remix | Bass | 1 | 3 | 13.6 | 22% | hair-trigger |
| Phantom Strut | Rhythm | 3 | 4 | 4.4 | 23% |  |
| Phantom Strut | Lead | 1 | 7 | 10 | 30% |  |
| Phantom Strut | Bass | 1 | 5 | 22.7 | 25% |  |
| Phantom Strut | Groove | 1 | 4 | 26.7 | 23% | dead choice |
| Assembly Line Shuffle | Harmony | 1 | 1 | 2.4 | 16% | hair-trigger |
| Assembly Line Shuffle | Lead | 1 | 14 | 20 | 38% |  |
| Assembly Line Shuffle | Groove | 1 | 4 | 26.7 | 21% |  |
| Assembly Line Shuffle | Bass | 1 | 6 | 27.3 | 24% |  |
| Machine Room | Rhythm | 3 | 8.7 | 9.6 | 23% |  |
| Machine Room | Harmony | 1 | 8 | 18.8 | 23% |  |
| Machine Room | Lead | 1 | 16 | 22.9 | 32% |  |
| Machine Room | Bass | 1 | 8 | 36.4 | 22% |  |
| Midnight Junction | Rhythm | 1 | 3 | 3.3 | 21% | hair-trigger |
| Midnight Junction | Lead | 1 | 6 | 8.6 | 31% |  |
| Midnight Junction | Harmony | 1 | 5 | 11.8 | 27% |  |
| Midnight Junction | Bass | 1 | 3 | 13.6 | 21% | hair-trigger |
| Silhouette Ballroom | Lead | 1 | 4 | 5.7 | 32% |  |
| Silhouette Ballroom | Harmony | 1 | 4 | 7.6 | 30% |  |
| Silhouette Ballroom | Bass | 1 | 6 | 27.3 | 38% | dead choice |
| Parallax Garden | Harmony | 1 | 2 | 3.8 | 18% | hair-trigger |
| Parallax Garden | Rhythm | 2 | 5 | 5.6 | 22% |  |
| Parallax Garden | Groove | 1 | 6 | 13.3 | 29% |  |
| Parallax Garden | Bass | 1 | 7 | 31.8 | 30% | dead choice |
| Funhouse Stumble | Groove | 1 | 5 | 11.1 | 25% |  |
| Funhouse Stumble | Harmony | 1 | 6 | 11.4 | 25% |  |
| Funhouse Stumble | Lead | 1 | 5.8 | 19.2 | 25% |  |
| Funhouse Stumble | Bass | 1 | 5 | 22.7 | 25% |  |
| Opalite | Rhythm | 3 | 2 | 2.2 | 14% | hair-trigger |
| Opalite | Harmony | 1 | 3 | 7.1 | 16% | hair-trigger |
| Opalite | Lead | 1 | 14 | 20 | 29% | dead choice |
| Opalite | Groove | 1 | 4 | 26.7 | 18% | dead choice |
| Opalite | Bass | 1 | 7 | 31.8 | 24% | dead choice |
| Rooftop Hop | Rhythm | 3 | 6.3 | 7 | 26% |  |
| Rooftop Hop | Lead | 1 | 9 | 12.9 | 32% |  |
| Rooftop Hop | Groove | 1 | 2 | 13.3 | 16% | hair-trigger |
| Rooftop Hop | Bass | 1 | 6 | 27.3 | 25% |  |
