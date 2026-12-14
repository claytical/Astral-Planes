# Energy Audit — Generated Tables

_Generated 2026-12-14 11:49 by Tools/Astral Planes/Report Motif Energy Budget (Assets/Editor/MotifEnergyReport.cs). Do not hand-edit; see docs/audits/ENERGY_AUDIT.md for the analysis._

## Assumptions

| Parameter | Value | Meaning |
|---|---|---|
| Access cells per harvest | 12 × wall fraction | filler carved to reach flowers and leave (estimate) |
| Retry factor | 1.25 | zaps re-paid after wilts |
| Cruise boost per harvest | 2 s | boosting through open space (chase node, carry home) |
| Sweep efficiency | 0.5 | share of plow width hitting target cells |
| Hull contact cells | 1 | dust cells touching hull while carving |
| Mean boost hold | 1.5 s | for the spool-up average |
| Cell world size | 0.45 | grid 40×18 |
| Note fuel | role-scaled (see Role energy); flat fallback +10 | Collectable.Collection.cs:124, VehicleConfig.NoteFuel |
| Hull drain base | 1/s per cell | Cosmic Potential.prefab energyDrainPerSecond |
| Bins per role | 4 | InstrumentTrackConfig.maxLoopMultiplier |

Not modelled: gravity-void refuel (+5/s), bombs, failed-release refunds (+2.5), SuperNode shards, exit-wisp refill (full tank, grabbing ship only), routing skill.

## Ships

Fuel per carved cell = boost seconds per cell × fuel per boost second. Columns: filler (0), Lead (0.3), Harmony (0.5), Bass (0.8), Groove (0.85).

| Ship | Tank | Burn/s | Full-boost s | Spool s | Sweep | Depth | Chip | Bypass | fuel/cell 0 | 0.3 | 0.5 | 0.8 | 0.85 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Chonky | 50 | 15.0 | 3.33 | 0.0 | 5 | 4 | 2 | 0.80 | 0.26 | 0.26 | 0.29 | 0.32 | 0.32 |
| Cruz | 50 | 25.0 | 2.67 | 1.0 | 3 | 2 | 3 | 0.00 | 0.49 | 0.53 | 0.60 | 0.70 | 0.71 |
| Howler | 125 | 40.0 | 3.13 | 0.0 | 3 | 3 | 3 | 0.00 | 0.68 | 0.76 | 0.86 | 1.01 | 1.04 |
| Sandwave | 75 | 12.5 | 6.00 | 0.0 | 3 | 1 | 1 | 0.00 | 0.29 | 0.41 | 0.59 | 1.08 | 1.21 |
| Squiggle | 50 | 15.0 | 5.33 | 1.5 | 1 | 1 | 1 | 0.00 | 0.23 | 0.28 | 0.36 | 0.63 | 0.89 |
| Swoop | 110 | 20.0 | 5.50 | 0.0 | 3 | 2 | 2 | 0.00 | 0.79 | 0.87 | 1.00 | 1.22 | 1.26 |
| Tumble | 50 | 12.5 | 4.00 | 0.0 | 3 | 2 | 1 | 0.00 | 0.25 | 0.30 | 0.39 | 0.57 | 0.61 |
| Zip | 100 | 25.0 | 4.00 | 0.0 | 3 | 2 | 2 | 0.00 | 0.43 | 0.48 | 0.55 | 0.66 | 0.68 |

## Role energy — ship × role (fuel per role cell, docs/audits/ENERGY_AUDIT.md §7–8)

Role Energy ON: note fuel 5.0→16.0, carve 1.00/cell × pressure (h × (1 − bypass) / chip^0.75), pushback max 0.60, fresh yield 0.10→0.60 (lerp by hardness h).

Each cell: **fresh net** (yield − chip cost, first carve) / **regrown cost** (chip cost only). Positive = the ship gains fuel carving that role. Boost burn while carving is extra.

| Ship | chip / bypass | Rhythm h0.10 | Lead h0.30 | Harmony h0.50 | Groove (soft) h0.55 | Bass h0.78 | Groove (hard) h0.85 |
|---|---|---|---|---|---|---|---|
| Chonky | 2 / 0.8 | -0.61 / −0.76 | -0.54 / −0.79 | -0.46 / −0.81 | -0.44 / −0.82 | -0.35 / −0.84 | -0.33 / −0.85 |
| Cruz | 3 / 0.0 | -0.64 / −0.79 | -0.63 / −0.88 | -0.62 / −0.97 | -0.62 / −0.99 | -0.60 / −1.09 | -0.60 / −1.12 |
| Howler | 3 / 0.0 | -0.64 / −0.79 | -0.63 / −0.88 | -0.62 / −0.97 | -0.62 / −0.99 | -0.60 / −1.09 | -0.60 / −1.12 |
| Sandwave | 1 / 0.0 | -0.70 / −0.85 | -0.80 / −1.05 | -0.90 / −1.25 | -0.93 / −1.30 | -1.04 / −1.53 | -1.08 / −1.60 |
| Squiggle | 1 / 0.0 | -0.70 / −0.85 | -0.80 / −1.05 | -0.90 / −1.25 | -0.93 / −1.30 | -1.04 / −1.53 | -1.08 / −1.60 |
| Swoop | 2 / 0.0 | -0.66 / −0.81 | -0.68 / −0.93 | -0.70 / −1.05 | -0.70 / −1.08 | -0.72 / −1.21 | -0.73 / −1.26 |
| Tumble | 1 / 0.0 | -0.70 / −0.85 | -0.80 / −1.05 | -0.90 / −1.25 | -0.93 / −1.30 | -1.04 / −1.53 | -1.08 / −1.60 |
| Zip | 2 / 0.0 | -0.66 / −0.81 | -0.68 / −0.93 | -0.70 / −1.05 | -0.70 / −1.08 | -0.72 / −1.21 | -0.73 / −1.26 |

Carve pressure / boost speed while carving (docs/audits/ENERGY_AUDIT.md §8):

| Ship | Rhythm | Lead | Harmony | Groove (soft) | Bass | Groove (hard) |
|---|---|---|---|---|---|---|
| Chonky | 0.01 / 99% | 0.04 / 98% | 0.06 / 96% | 0.07 / 96% | 0.09 / 94% | 0.10 / 94% |
| Cruz | 0.04 / 97% | 0.13 / 92% | 0.22 / 87% | 0.24 / 86% | 0.34 / 79% | 0.37 / 78% |
| Howler | 0.04 / 97% | 0.13 / 92% | 0.22 / 87% | 0.24 / 86% | 0.34 / 79% | 0.37 / 78% |
| Sandwave | 0.10 / 94% | 0.30 / 82% | 0.50 / 70% | 0.55 / 67% | 0.78 / 53% | 0.85 / 49% |
| Squiggle | 0.10 / 94% | 0.30 / 82% | 0.50 / 70% | 0.55 / 67% | 0.78 / 53% | 0.85 / 49% |
| Swoop | 0.06 / 96% | 0.18 / 89% | 0.30 / 82% | 0.33 / 80% | 0.46 / 72% | 0.51 / 70% |
| Tumble | 0.10 / 94% | 0.30 / 82% | 0.50 / 70% | 0.55 / 67% | 0.78 / 53% | 0.85 / 49% |
| Zip | 0.06 / 96% | 0.18 / 89% | 0.30 / 82% | 0.33 / 80% | 0.46 / 72% | 0.51 / 70% |

Note fuel by role h: Rhythm 6.1, Lead 8.3, Harmony 10.5, Groove (soft) 11.1, Bass 13.6, Groove (hard) 14.4.

## Motifs

Zaps = flowers eaten = notes released (one per distinct bin-local step). Income per motif = zaps × note fuel. Cheapest = lowest-Work legal sequence (bins fill in order per voice); Mean = N × mean bin.

| Phase | Motif | N | Bins | Voices | Maze | Wall % | Busy | Mean zaps | Cheapest zaps | Mean income | Ref demand (mean ship) | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Simple Loops | Tutorial Motif | 2 | 4 | Lead 2/2/2/2@0.30 | Strokes - Boulder Scatter | 39 | 0.00 | 4.0 | 4 | 33 | 87 |  |
| Phase One | Platform Zero | 2 | 8 | Bass 3/3/3/3@0.78, Lead 1/1/1/1@0.30 | Tunnels - Boulevards | 33 | 0.00 | 4.0 | 2 | 49 | 89 |  |
| Phase One | Ascending | 3 | 8 | Bass 7/7/7/7@0.78, Lead 4/4/4/4@0.30 | Tunnels - Long Hallways | 34 | 0.25 | 16.5 | 12 | 192 | 156 |  |
| Phase One | Arrival | 2 | 8 | Bass 4/4/4/4@0.78, Lead 5/5/5/5@0.30 | Tunnels - Braided Loops | 35 | 0.18 | 9.0 | 10 | 96 | 98 |  |
| Phase One | Space | 2 | 8 | Bass 3/3/3/3@0.78, Lead 5/5/5/5@0.30 | Tunnels - Gentle Chambers | 48 | 0.14 | 8.0 | 10 | 82 | 97 |  |
| Phase One | Adventure Awaits | 4 | 8 | Bass 4/4/4/4@0.78, Lead 8/8/8/8@0.30 | Tunnels - Braided Loops Existing | 45 | 0.29 | 24.0 | 32 | 241 | 209 |  |
| Phase One | A New Discovery | 3 | 12 | Bass 5/5/5/5@0.78, Lead 8/8/8/8@0.30, Harmony 4/4/4/4@0.58 | Tunnels - Braided Loops Existing | 45 | 0.27 | 17.0 | 12 | 180 | 156 |  |
| New World | Curiosities | 3 | 12 | Bass 5/5/5/5@0.78, Lead 17/17/17/17@0.30, Harmony 4/4/4/4@0.58 | Rings - Nested Boxes | 40 | 0.49 | 26.0 | 12 | 254 | 170 |  |
| New World | Picking Up | 3 | 12 | Bass 14/14/14/14@0.78, Lead 11/11/11/11@0.30, Harmony 5/5/5/5@0.58 | Rings - Nested Boxes | 40 | 0.57 | 30.0 | 15 | 338 | 184 |  |
| New World | Grand Entrance | 3 | 12 | Bass 2/2/2/2@0.78, Lead 24/24/24/24@0.30, Harmony 8/8/8/8@0.58 | Rings - Nested Boxes | 41 | 0.67 | 34.0 | 6 | 317 | 184 |  |
| New World | The View | 4 | 12 | Bass 3/3/3/3@0.78, Lead 10/10/10/10@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 40 | 0.55 | 38.7 | 12 | 407 | 237 |  |
| New World | Reminisce | 3 | 12 | Bass 3/3/3/3@0.78, Lead 16/16/16/16@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 41 | 0.69 | 35.0 | 9 | 355 | 188 |  |
| Somnambulist Station | Switchyard | 5 | 32 | Bass 5/5/5/5@0.78, Rhythm 3/3/3/3@0.10, Rhythm#1 5/5/5/5@0.10, Rhythm#2 3/3/3/3@0.10, Rhythm#3 6/6/6/6@0.10, Lead 5/3/3/5@0.25, Groove 4/4/4/4@0.55, Harmony 2/2/2/2@0.48 | Tunnels - Long Hallways | 34 | 0.23 | 20.0 | 15 | 167 | 235 |  |
| Somnambulist Station | Last Light Boogie | 6 | 16 | Bass 6/6/6/6@0.78, Rhythm 2/4/4/3@0.10, Harmony 4/4/4/4@0.48, Lead 10/10/5/5@0.25 | Tunnels - Braided Loops | 35 | 0.22 | 31.1 | 21 | 300 | 299 |  |
| Somnambulist Station | Platform Zero Remix | 6 | 16 | Bass 3/3/3/3@0.78, Harmony 3/3/3/3@0.48, Rhythm 2/2/2/2@0.10, Lead 16/1/16/1@0.25 | Tunnels - Boulevards | 24 | 0.15 | 24.8 | 14 | 224 | 282 |  |
| Tranceway | Phantom Strut | 8 | 24 | Bass 5/5/5/5@0.78, Lead 7/7/7/7@0.30, Rhythm 4/4/4/4@0.10, Rhythm#1 4/4/4/4@0.10, Rhythm#2 4/4/4/4@0.10, Groove 4/4/4/4@0.85 | Lanes - Wavy Currents | 26 | 0.18 | 37.3 | 32 | 342 | 387 |  |
| Tranceway | Assembly Line Shuffle | 8 | 16 | Bass 6/6/6/6@0.78, Groove 4/4/4/4@0.85, Lead 14/14/14/14@0.30, Harmony 1/1/1/1@0.58 | Lanes - Dashed Strafes | 24 | 0.31 | 50.0 | 60 | 533 | 418 |  |
| Tranceway | Machine Room | 4 | 24 | Bass 8/8/8/8@0.78, Harmony 8/8/8/8@0.58, Lead 16/16/16/16@0.30, Rhythm 10/10/10/10@0.10, Rhythm#1 8/8/8/8@0.10, Rhythm#2 8/8/8/8@0.10 | Lanes - Fat Ribbons | 35 | 0.54 | 38.7 | 32 | 327 | 229 |  |
| Tranceway | Midnight Junction | 7 | 16 | Bass 3/3/3/3@0.78, Harmony 5/5/5/5@0.58, Lead 6/6/6/6@0.30, Rhythm 3/3/3/3@0.10 | Lanes - Diamond Lattice | 23 | 0.17 | 29.8 | 30 | 290 | 333 |  |
| Hypnagogic Array | Silhouette Ballroom | 6 | 12 | Harmony 4/4/4/4@0.48, Bass 6/6/6/6@0.78, Lead 4/4/4/4@0.30 | Boxes - Round Clearings | 54 | 0.17 | 28.0 | 24 | 311 | 304 |  |
| Hypnagogic Array | Parallax Garden | 12 | 20 | Bass 7/7/7/7@0.78, Groove 6/6/6/6@0.55, Harmony 2/2/2/2@0.48, Rhythm 6/6/6/6@0.10, Rhythm#1 4/4/4/4@0.10 | Boxes - Plus Plazas | 69 | 0.47 | 60.0 | 48 | 583 | 617 |  |
| Reverie Cluster | Funhouse Stumble | 8 | 16 | Bass 5/5/5/5@0.78, Harmony 6/6/6/6@0.48, Groove 5/5/5/5@0.55, Lead 6/7/4/6@0.70 | Rings - Spiral Gates | 33 | 0.25 | 43.5 | 44 | 515 | 413 |  |
| Reverie Cluster | Opalite | 8 | 28 | Bass 7/7/7/7@0.78, Groove 4/4/4/4@0.85, Harmony 3/3/3/3@0.58, Lead 14/14/14/14@0.30, Rhythm 2/2/2/2@0.10, Rhythm#1 2/2/2/2@0.10, Rhythm#2 2/2/2/2@0.10 | Rings - Widening Orbits | 33 | 0.20 | 38.9 | 16 | 388 | 395 |  |
| Fugue Frontier | Rooftop Hop | 8 | 24 | Lead 9/9/9/9@0.30, Rhythm 6/6/6/6@0.10, Rhythm#1 6/6/6/6@0.10, Rhythm#2 7/7/7/7@0.10, Groove 2/2/2/2@0.85, Bass 6/6/6/6@0.78 | Strokes - Starburst | 31 | 0.28 | 48.0 | 48 | 401 | 404 |  |

`*` = wall fraction from the fallback table (maze sim unavailable).

## Tank ratio, 1 player — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 1.35 (0.68) | 1.73 (1.06) | 1.40 (1.13) | 0.80 (0.35) | 0.92 (0.26) | 0.87 (0.57) | 1.18 (0.51) | 1.11 (0.78) |
| Platform Zero | 1.35 (0.37) | 1.74 (0.76) | 1.40 (1.01) | 0.84 (0.19) | 0.97 (-0.01) | 0.88 (0.44) | 1.22 (0.24) | 1.12 (0.63) |
| Ascending | 2.29 (-1.56) | 3.02 (-0.83) ! | 2.29 (0.75) | 1.62 (-0.95) | 1.91 (-1.93) | 1.57 (-0.17) | 2.28 (-1.57) | 1.89 (-0.04) |
| Arrival | 1.47 (-0.44) | 1.92 (0.00) | 1.49 (0.72) | 0.98 (-0.30) | 1.15 (-0.76) | 0.99 (0.12) | 1.40 (-0.51) | 1.21 (0.25) |
| Space | 1.46 (-0.18) | 1.91 (0.26) | 1.48 (0.82) | 0.95 (-0.15) | 1.12 (-0.53) | 0.99 (0.24) | 1.37 (-0.28) | 1.20 (0.38) |
| Adventure Awaits | 3.12 (-1.70) | 4.09 (-0.73) ! | 3.09 (1.16) | 2.12 (-1.10) | 2.52 (-2.31) | 2.14 (-0.06) | 3.03 (-1.80) | 2.54 (0.13) |
| A New Discovery | 2.32 (-1.27) | 3.04 (-0.55) ! | 2.31 (0.87) | 1.58 (-0.81) | 1.87 (-1.72) | 1.59 (-0.04) | 2.25 (-1.34) | 1.89 (0.10) |
| Curiosities | 2.53 (-2.55) ! | 3.33 (-1.76) ! | 2.44 (0.41) | 1.78 (-1.61) | 2.15 (-2.93) | 1.75 (-0.56) | 2.54 (-2.55) ! | 2.04 (-0.50) |
| Picking Up | 2.65 (-4.11) ! | 3.54 (-3.22) ! | 2.54 (-0.16) | 2.04 (-2.46) | 2.46 (-4.30) ! | 1.90 (-1.18) | 2.83 (-3.93) ! | 2.16 (-1.22) |
| Grand Entrance | 2.73 (-3.61) ! | 3.60 (-2.74) ! | 2.57 (0.03) ! | 1.95 (-2.27) | 2.38 (-3.95) ! | 1.91 (-0.97) | 2.78 (-3.56) ! | 2.17 (-1.00) |
| The View | 3.48 (-4.65) ! | 4.62 (-3.52) ! | 3.34 (0.09) | 2.55 (-2.87) | 3.08 (-5.05) ! | 2.45 (-1.25) | 3.60 (-4.53) ! | 2.81 (-1.25) |
| Reminisce | 2.76 (-4.33) ! | 3.67 (-3.42) ! | 2.60 (-0.24) | 2.05 (-2.68) | 2.50 (-4.59) ! | 1.96 (-1.27) | 2.90 (-4.20) ! | 2.21 (-1.33) |
| Switchyard | 3.61 (0.27) | 4.64 (1.30) ! | 3.63 (2.30) | 2.24 (0.01) | 2.63 (-0.71) | 2.37 (0.85) | 3.27 (-0.07) | 2.93 (1.26) |
| Last Light Boogie | 4.52 (-1.49) | 5.87 (-0.14) ! | 4.50 (2.10) | 2.97 (-1.03) | 3.52 (-2.49) | 3.03 (0.30) | 4.28 (-1.73) | 3.68 (0.67) |
| Platform Zero Remix | 4.30 (-0.19) ! | 5.53 (1.04) ! | 4.34 (2.54) | 2.71 (-0.28) | 3.18 (-1.30) | 2.81 (0.78) | 3.94 (-0.54) ! | 3.51 (1.26) |
| Phantom Strut | 5.87 (-0.97) | 7.57 (0.73) ! | 5.88 (3.14) | 3.80 (-0.77) | 4.50 (-2.35) | 3.88 (0.77) | 5.47 (-1.37) | 4.78 (1.36) |
| Assembly Line Shuffle | 6.20 (-4.45) | 8.11 (-2.55) ! | 6.13 (1.87) | 4.33 (-2.77) | 5.18 (-5.48) | 4.21 (-0.63) | 6.13 (-4.53) | 5.06 (-0.26) |
| Machine Room | 3.46 (-3.08) ! | 4.50 (-2.04) ! | 3.28 (0.66) | 2.36 (-2.00) | 2.86 (-3.68) | 2.36 (-0.61) | 3.38 (-3.16) ! | 2.74 (-0.53) |
| Midnight Junction | 5.05 (-0.74) | 6.51 (0.72) | 5.09 (2.77) | 3.24 (-0.62) | 3.81 (-1.98) | 3.32 (0.69) | 4.70 (-1.09) | 4.13 (1.23) |
| Silhouette Ballroom | 4.52 (-1.70) | 5.95 (-0.27) ! | 4.56 (2.07) | 3.06 (-1.09) | 3.60 (-2.62) | 3.11 (0.28) | 4.36 (-1.87) | 3.72 (0.61) |
| Parallax Garden | 9.25 (-2.41) | 12.16 (0.51) ! | 9.25 (4.59) | 6.11 (-1.66) | 7.22 (-4.44) | 6.38 (1.08) | 8.75 (-2.91) | 7.54 (1.71) |
| Funhouse Stumble | 6.09 (-4.21) | 8.02 (-2.28) ! | 6.10 (1.98) | 4.27 (-2.60) | 5.03 (-5.27) | 4.18 (-0.50) | 6.05 (-4.26) | 5.02 (-0.13) |
| Opalite | 5.95 (-1.80) | 7.73 (-0.02) ! | 5.96 (2.86) | 3.93 (-1.24) | 4.66 (-3.09) | 3.99 (0.46) | 5.64 (-2.11) | 4.86 (0.98) |
| Rooftop Hop | 6.16 (-1.86) | 7.95 (-0.07) ! | 6.06 (2.85) | 3.99 (-1.36) | 4.76 (-3.26) | 4.10 (0.45) | 5.76 (-2.26) | 4.96 (0.95) |

## Tank ratio, 2 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.67 (0.34) | 0.86 (0.53) | 0.70 (0.56) | 0.40 (0.18) | 0.46 (0.13) | 0.44 (0.29) | 0.59 (0.26) | 0.55 (0.39) |
| Platform Zero | 0.67 (0.18) | 0.87 (0.38) | 0.70 (0.50) | 0.42 (0.10) | 0.49 (0.00) | 0.44 (0.22) | 0.61 (0.12) | 0.56 (0.31) |
| Ascending | 1.15 (-0.78) | 1.51 (-0.42) | 1.15 (0.38) | 0.81 (-0.47) | 0.96 (-0.97) | 0.79 (-0.09) | 1.14 (-0.78) | 0.94 (-0.02) |
| Arrival | 0.74 (-0.22) | 0.96 (0.00) | 0.74 (0.36) | 0.49 (-0.15) | 0.58 (-0.38) | 0.50 (0.06) | 0.70 (-0.26) | 0.60 (0.13) |
| Space | 0.73 (-0.09) | 0.95 (0.13) | 0.74 (0.41) | 0.48 (-0.07) | 0.56 (-0.26) | 0.49 (0.12) | 0.68 (-0.14) | 0.60 (0.19) |
| Adventure Awaits | 1.56 (-0.85) | 2.05 (-0.37) | 1.55 (0.58) | 1.06 (-0.55) | 1.26 (-1.15) | 1.07 (-0.03) | 1.51 (-0.90) | 1.27 (0.06) |
| A New Discovery | 1.16 (-0.64) | 1.52 (-0.27) | 1.15 (0.44) | 0.79 (-0.41) | 0.94 (-0.86) | 0.79 (-0.02) | 1.13 (-0.67) | 0.95 (0.05) |
| Curiosities | 1.27 (-1.28) | 1.67 (-0.88) | 1.22 (0.20) | 0.89 (-0.80) | 1.08 (-1.47) | 0.88 (-0.28) | 1.27 (-1.27) | 1.02 (-0.25) |
| Picking Up | 1.32 (-2.06) | 1.77 (-1.61) | 1.27 (-0.08) | 1.02 (-1.23) | 1.23 (-2.15) | 0.95 (-0.59) | 1.41 (-1.97) | 1.08 (-0.61) |
| Grand Entrance | 1.37 (-1.80) | 1.80 (-1.37) | 1.28 (0.02) | 0.98 (-1.14) | 1.19 (-1.98) | 0.95 (-0.49) | 1.39 (-1.78) | 1.09 (-0.50) |
| The View | 1.74 (-2.33) | 2.31 (-1.76) | 1.67 (0.04) | 1.27 (-1.44) | 1.54 (-2.53) | 1.22 (-0.62) | 1.80 (-2.26) | 1.41 (-0.63) |
| Reminisce | 1.38 (-2.17) | 1.83 (-1.71) | 1.30 (-0.12) | 1.03 (-1.34) | 1.25 (-2.30) | 0.98 (-0.63) | 1.45 (-2.10) | 1.11 (-0.67) |
| Switchyard | 1.80 (0.13) | 2.32 (0.65) | 1.82 (1.15) | 1.12 (0.01) | 1.32 (-0.35) | 1.18 (0.43) | 1.64 (-0.04) | 1.47 (0.63) |
| Last Light Boogie | 2.26 (-0.75) | 2.93 (-0.07) | 2.25 (1.05) | 1.49 (-0.52) | 1.76 (-1.25) | 1.52 (0.15) | 2.14 (-0.87) | 1.84 (0.34) |
| Platform Zero Remix | 2.15 (-0.09) | 2.76 (0.52) | 2.17 (1.27) | 1.35 (-0.14) | 1.59 (-0.65) | 1.41 (0.39) | 1.97 (-0.27) | 1.75 (0.63) |
| Phantom Strut | 2.94 (-0.48) | 3.79 (0.36) | 2.94 (1.57) | 1.90 (-0.38) | 2.25 (-1.17) | 1.94 (0.38) | 2.73 (-0.69) | 2.39 (0.68) |
| Assembly Line Shuffle | 3.10 (-2.23) | 4.05 (-1.27) | 3.07 (0.94) | 2.16 (-1.39) | 2.59 (-2.74) | 2.11 (-0.31) | 3.06 (-2.26) | 2.53 (-0.13) |
| Machine Room | 1.73 (-1.54) | 2.25 (-1.02) | 1.64 (0.33) | 1.18 (-1.00) | 1.43 (-1.84) | 1.18 (-0.31) | 1.69 (-1.58) | 1.37 (-0.27) |
| Midnight Junction | 2.53 (-0.37) | 3.26 (0.36) | 2.55 (1.39) | 1.62 (-0.31) | 1.90 (-0.99) | 1.66 (0.35) | 2.35 (-0.55) | 2.06 (0.62) |
| Silhouette Ballroom | 2.26 (-0.85) | 2.98 (-0.13) | 2.28 (1.03) | 1.53 (-0.55) | 1.80 (-1.31) | 1.56 (0.14) | 2.18 (-0.93) | 1.86 (0.30) |
| Parallax Garden | 4.62 (-1.20) | 6.08 (0.25) | 4.62 (2.29) | 3.05 (-0.83) | 3.61 (-2.22) | 3.19 (0.54) | 4.37 (-1.45) | 3.77 (0.85) |
| Funhouse Stumble | 3.05 (-2.11) | 4.01 (-1.14) | 3.05 (0.99) | 2.13 (-1.30) | 2.52 (-2.63) | 2.09 (-0.25) | 3.02 (-2.13) | 2.51 (-0.07) |
| Opalite | 2.98 (-0.90) | 3.87 (-0.01) | 2.98 (1.43) | 1.97 (-0.62) | 2.33 (-1.55) | 1.99 (0.23) | 2.82 (-1.06) | 2.43 (0.49) |
| Rooftop Hop | 3.08 (-0.93) | 3.97 (-0.04) | 3.03 (1.43) | 1.99 (-0.68) | 2.38 (-1.63) | 2.05 (0.23) | 2.88 (-1.13) | 2.48 (0.47) |

## Tank ratio, 4 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.34 (0.17) | 0.43 (0.27) | 0.35 (0.28) | 0.20 (0.09) | 0.23 (0.06) | 0.22 (0.14) | 0.29 (0.13) | 0.28 (0.19) |
| Platform Zero | 0.34 (0.09) | 0.43 (0.19) | 0.35 (0.25) | 0.21 (0.05) | 0.24 (0.00) | 0.22 (0.11) | 0.31 (0.06) | 0.28 (0.16) |
| Ascending | 0.57 (-0.39) | 0.75 (-0.21) | 0.57 (0.19) | 0.40 (-0.24) | 0.48 (-0.48) | 0.39 (-0.04) | 0.57 (-0.39) | 0.47 (-0.01) |
| Arrival | 0.37 (-0.11) | 0.48 (0.00) | 0.37 (0.18) | 0.25 (-0.07) | 0.29 (-0.19) | 0.25 (0.03) | 0.35 (-0.13) | 0.30 (0.06) |
| Space | 0.37 (-0.05) | 0.48 (0.07) | 0.37 (0.21) | 0.24 (-0.04) | 0.28 (-0.13) | 0.25 (0.06) | 0.34 (-0.07) | 0.30 (0.09) |
| Adventure Awaits | 0.78 (-0.43) | 1.02 (-0.18) | 0.77 (0.29) | 0.53 (-0.27) | 0.63 (-0.58) | 0.53 (-0.01) | 0.76 (-0.45) | 0.64 (0.03) |
| A New Discovery | 0.58 (-0.32) | 0.76 (-0.14) | 0.58 (0.22) | 0.40 (-0.20) | 0.47 (-0.43) | 0.40 (-0.01) | 0.56 (-0.33) | 0.47 (0.02) |
| Curiosities | 0.63 (-0.64) | 0.83 (-0.44) | 0.61 (0.10) | 0.45 (-0.40) | 0.54 (-0.73) | 0.44 (-0.14) | 0.63 (-0.64) | 0.51 (-0.13) |
| Picking Up | 0.66 (-1.03) | 0.89 (-0.80) | 0.64 (-0.04) | 0.51 (-0.62) | 0.62 (-1.07) | 0.47 (-0.29) | 0.71 (-0.98) | 0.54 (-0.31) |
| Grand Entrance | 0.68 (-0.90) | 0.90 (-0.69) | 0.64 (0.01) | 0.49 (-0.57) | 0.60 (-0.99) | 0.48 (-0.24) | 0.70 (-0.89) | 0.54 (-0.25) |
| The View | 0.87 (-1.16) | 1.15 (-0.88) | 0.83 (0.02) | 0.64 (-0.72) | 0.77 (-1.26) | 0.61 (-0.31) | 0.90 (-1.13) | 0.70 (-0.31) |
| Reminisce | 0.69 (-1.08) | 0.92 (-0.86) | 0.65 (-0.06) | 0.51 (-0.67) | 0.63 (-1.15) | 0.49 (-0.32) | 0.72 (-1.05) | 0.55 (-0.33) |
| Switchyard | 0.90 (0.07) | 1.16 (0.32) | 0.91 (0.57) | 0.56 (0.00) | 0.66 (-0.18) | 0.59 (0.21) | 0.82 (-0.02) | 0.73 (0.32) |
| Last Light Boogie | 1.13 (-0.37) | 1.47 (-0.04) | 1.13 (0.53) | 0.74 (-0.26) | 0.88 (-0.62) | 0.76 (0.07) | 1.07 (-0.43) | 0.92 (0.17) |
| Platform Zero Remix | 1.07 (-0.05) | 1.38 (0.26) | 1.08 (0.64) | 0.68 (-0.07) | 0.80 (-0.33) | 0.70 (0.19) | 0.99 (-0.14) | 0.88 (0.32) |
| Phantom Strut | 1.47 (-0.24) | 1.89 (0.18) | 1.47 (0.79) | 0.95 (-0.19) | 1.12 (-0.59) | 0.97 (0.19) | 1.37 (-0.34) | 1.19 (0.34) |
| Assembly Line Shuffle | 1.55 (-1.11) | 2.03 (-0.64) | 1.53 (0.47) | 1.08 (-0.69) | 1.29 (-1.37) | 1.05 (-0.16) | 1.53 (-1.13) | 1.27 (-0.07) |
| Machine Room | 0.86 (-0.77) | 1.12 (-0.51) | 0.82 (0.17) | 0.59 (-0.50) | 0.72 (-0.92) | 0.59 (-0.15) | 0.85 (-0.79) | 0.69 (-0.13) |
| Midnight Junction | 1.26 (-0.18) | 1.63 (0.18) | 1.27 (0.69) | 0.81 (-0.16) | 0.95 (-0.50) | 0.83 (0.17) | 1.17 (-0.27) | 1.03 (0.31) |
| Silhouette Ballroom | 1.13 (-0.42) | 1.49 (-0.07) | 1.14 (0.52) | 0.76 (-0.27) | 0.90 (-0.66) | 0.78 (0.07) | 1.09 (-0.47) | 0.93 (0.15) |
| Parallax Garden | 2.31 (-0.60) | 3.04 (0.13) | 2.31 (1.15) | 1.53 (-0.42) | 1.80 (-1.11) | 1.60 (0.27) | 2.19 (-0.73) | 1.88 (0.43) |
| Funhouse Stumble | 1.52 (-1.05) | 2.00 (-0.57) | 1.52 (0.49) | 1.07 (-0.65) | 1.26 (-1.32) | 1.04 (-0.13) | 1.51 (-1.06) | 1.25 (-0.03) |
| Opalite | 1.49 (-0.45) | 1.93 (-0.01) | 1.49 (0.71) | 0.98 (-0.31) | 1.16 (-0.77) | 1.00 (0.12) | 1.41 (-0.53) | 1.21 (0.25) |
| Rooftop Hop | 1.54 (-0.46) | 1.99 (-0.02) | 1.51 (0.71) | 1.00 (-0.34) | 1.19 (-0.82) | 1.02 (0.11) | 1.44 (-0.57) | 1.24 (0.24) |

## Fuel budget — per-note fuel by discovering ship (docs/audits/ENERGY_AUDIT.md §9)

Budget ON. Default tightness 1.00, cruise 0.20 s/note, access 0.08 cells per dust/note (cap 8), clamp 2–25. Flat = the old role-scaled NoteFuel (mean over bins). Dust = wall fraction × grid; trap = tier target cost/note.

| Phase | Motif | Tight | Dust | Notes/round | Trap/note | Flat | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Simple Loops | Tutorial Motif | 1.00 | 281 | 2 | 0.0 | 8.3 | 25.0 | 25.0 | 25.0 | 22.8 | 9.2 | 25.0 | 22.2 | 25.0 |
| Phase One | Platform Zero | 1.00 | 240 | 4 | 0.5 | 10.9 | 25.0 | 20.3 | 23.2 | 17.2 | 7.0 | 24.6 | 16.7 | 19.5 |
| Phase One | Ascending | 0.32 | 246 | 11 | 4.5 | 10.9 | 9.9 | 7.4 | 8.4 | 6.3 | 2.6 | 8.8 | 6.1 | 7.1 |
| Phase One | Arrival | 1.00 | 251 | 9 | 2.0 | 10.9 | 20.8 | 16.0 | 18.6 | 13.2 | 5.5 | 19.9 | 12.8 | 15.2 |
| Phase One | Space | 1.00 | 343 | 8 | 2.0 | 10.9 | 25.0 | 19.3 | 22.2 | 16.3 | 6.7 | 23.5 | 15.8 | 18.5 |
| Phase One | Adventure Awaits | 1.00 | 324 | 12 | 4.5 | 10.9 | 25.0 | 24.0 | 25.0 | 20.7 | 8.4 | 25.0 | 20.1 | 23.1 |
| Phase One | A New Discovery | 1.00 | 324 | 17.3 | 9.0 | 11.1 | 25.0 | 25.0 | 25.0 | 25.0 | 11.6 | 25.0 | 25.0 | 25.0 |
| New World | Curiosities | 1.00 | 286 | 26.7 | 0.0 | 11.1 | 7.3 | 6.7 | 8.7 | 4.7 | 2.2 | 9.6 | 4.3 | 6.2 |
| New World | Picking Up | 1.00 | 286 | 30 | 0.0 | 11.1 | 6.9 | 6.5 | 8.5 | 4.4 | 2.1 | 9.3 | 4.1 | 5.9 |
| New World | Grand Entrance | 1.00 | 296 | 34 | 0.0 | 11.1 | 6.6 | 6.3 | 8.3 | 4.3 | 2.0 | 9.1 | 3.9 | 5.8 |
| New World | The View | 1.00 | 286 | 29 | 0.0 | 11.1 | 7.0 | 6.5 | 8.5 | 4.5 | 2.1 | 9.4 | 4.2 | 6.0 |
| New World | Reminisce | 1.00 | 296 | 35 | 0.0 | 11.1 | 6.5 | 6.2 | 8.2 | 4.2 | 2.0 | 9.1 | 3.9 | 5.7 |
| Somnambulist Station | Switchyard | 1.00 | 246 | 41.8 | 0.0 | 8.4 | 5.7 | 5.7 | 7.6 | 3.7 | 2.0 | 8.4 | 3.4 | 5.2 |
| Somnambulist Station | Last Light Boogie | 1.00 | 251 | 20.4 | 0.0 | 9.4 | 7.8 | 7.1 | 9.1 | 5.0 | 2.3 | 10.0 | 4.6 | 6.5 |
| Somnambulist Station | Platform Zero Remix | 1.00 | 173 | 16.5 | 0.0 | 9.4 | 7.2 | 6.7 | 8.7 | 4.6 | 2.1 | 9.5 | 4.3 | 6.1 |
| Tranceway | Phantom Strut | 1.00 | 184 | 27.4 | 0.0 | 9.1 | 6.0 | 5.8 | 7.8 | 3.9 | 2.0 | 8.6 | 3.5 | 5.3 |
| Tranceway | Assembly Line Shuffle | 1.00 | 175 | 25.5 | 0.0 | 11.9 | 6.0 | 5.9 | 7.8 | 3.9 | 2.0 | 8.7 | 3.6 | 5.4 |
| Tranceway | Machine Room | 1.00 | 254 | 57.2 | 0.0 | 8.6 | 5.2 | 5.4 | 7.3 | 3.4 | 2.0 | 8.1 | 3.1 | 4.8 |
| Tranceway | Midnight Junction | 1.00 | 164 | 17.5 | 0.0 | 9.8 | 6.8 | 6.4 | 8.4 | 4.4 | 2.0 | 9.3 | 4.1 | 5.9 |
| Hypnagogic Array | Silhouette Ballroom | 1.00 | 391 | 13 | 0.0 | 10.7 | 13.5 | 11.0 | 13.3 | 8.6 | 3.7 | 14.3 | 8.2 | 10.3 |
| Hypnagogic Array | Parallax Garden | 1.00 | 495 | 43 | 0.0 | 9.4 | 7.5 | 6.9 | 8.9 | 4.8 | 2.2 | 9.8 | 4.5 | 6.4 |
| Reverie Cluster | Funhouse Stumble | 1.00 | 241 | 22.1 | 0.0 | 11.9 | 7.3 | 6.8 | 8.8 | 4.7 | 2.2 | 9.7 | 4.4 | 6.2 |
| Reverie Cluster | Opalite | 1.00 | 234 | 33.7 | 0.0 | 9.4 | 6.0 | 5.9 | 7.9 | 3.9 | 2.0 | 8.7 | 3.6 | 5.4 |
| Fugue Frontier | Rooftop Hop | 1.00 | 224 | 35.8 | 0.0 | 9.1 | 5.8 | 5.7 | 7.7 | 3.8 | 2.0 | 8.5 | 3.4 | 5.2 |

## Full data (CSV)

<details><summary>phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio</summary>

```csv
phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio
Simple Loops,Tutorial Motif,Chonky,1,mean,67.4,33.2,4.24,33.8,50,1.349,0.685
Simple Loops,Tutorial Motif,Chonky,2,mean,33.7,16.6,2.12,16.9,50,0.674,0.342
Simple Loops,Tutorial Motif,Chonky,3,mean,22.5,11.1,1.41,11.3,50,0.450,0.228
Simple Loops,Tutorial Motif,Chonky,4,mean,16.9,8.3,1.06,8.5,50,0.337,0.171
Simple Loops,Tutorial Motif,Chonky,1,cheapest,67.2,33.2,4.24,33.8,50,1.344,0.680
Simple Loops,Tutorial Motif,Chonky,2,cheapest,33.6,16.6,2.12,16.9,50,0.672,0.340
Simple Loops,Tutorial Motif,Chonky,3,cheapest,22.4,11.1,1.41,11.3,50,0.448,0.227
Simple Loops,Tutorial Motif,Chonky,4,cheapest,16.8,8.3,1.06,8.5,50,0.336,0.170
Simple Loops,Tutorial Motif,Cruz,1,mean,86.4,33.2,4.37,43.3,50,1.729,1.065
Simple Loops,Tutorial Motif,Cruz,2,mean,43.2,16.6,2.19,21.7,50,0.864,0.532
Simple Loops,Tutorial Motif,Cruz,3,mean,28.8,11.1,1.46,14.4,50,0.576,0.355
Simple Loops,Tutorial Motif,Cruz,4,mean,21.6,8.3,1.09,10.8,50,0.432,0.266
Simple Loops,Tutorial Motif,Cruz,1,cheapest,86.2,33.2,4.37,43.3,50,1.724,1.060
Simple Loops,Tutorial Motif,Cruz,2,cheapest,43.1,16.6,2.19,21.7,50,0.862,0.530
Simple Loops,Tutorial Motif,Cruz,3,cheapest,28.7,11.1,1.46,14.4,50,0.575,0.353
Simple Loops,Tutorial Motif,Cruz,4,cheapest,21.5,8.3,1.09,10.8,50,0.431,0.265
Simple Loops,Tutorial Motif,Howler,1,mean,174.4,33.2,4.25,87.3,125,1.395,1.129
Simple Loops,Tutorial Motif,Howler,2,mean,87.2,16.6,2.13,43.7,125,0.698,0.565
Simple Loops,Tutorial Motif,Howler,3,mean,58.1,11.1,1.42,29.1,125,0.465,0.376
Simple Loops,Tutorial Motif,Howler,4,mean,43.6,8.3,1.06,21.8,125,0.349,0.282
Simple Loops,Tutorial Motif,Howler,1,cheapest,174.1,33.2,4.25,87.3,125,1.393,1.127
Simple Loops,Tutorial Motif,Howler,2,cheapest,87.1,16.6,2.13,43.7,125,0.697,0.564
Simple Loops,Tutorial Motif,Howler,3,cheapest,58.0,11.1,1.42,29.1,125,0.464,0.376
Simple Loops,Tutorial Motif,Howler,4,cheapest,43.5,8.3,1.06,21.8,125,0.348,0.282
Simple Loops,Tutorial Motif,Sandwave,1,mean,59.7,33.2,4.35,30.0,75,0.797,0.354
Simple Loops,Tutorial Motif,Sandwave,2,mean,29.9,16.6,2.18,15.0,75,0.398,0.177
Simple Loops,Tutorial Motif,Sandwave,3,mean,19.9,11.1,1.45,10.0,75,0.266,0.118
Simple Loops,Tutorial Motif,Sandwave,4,mean,14.9,8.3,1.09,7.5,75,0.199,0.088
Simple Loops,Tutorial Motif,Sandwave,1,cheapest,59.5,33.2,4.35,30.0,75,0.793,0.351
Simple Loops,Tutorial Motif,Sandwave,2,cheapest,29.7,16.6,2.18,15.0,75,0.397,0.175
Simple Loops,Tutorial Motif,Sandwave,3,cheapest,19.8,11.1,1.45,10.0,75,0.264,0.117
Simple Loops,Tutorial Motif,Sandwave,4,cheapest,14.9,8.3,1.09,7.5,75,0.198,0.088
Simple Loops,Tutorial Motif,Squiggle,1,mean,46.1,33.2,4.35,23.2,50,0.921,0.257
Simple Loops,Tutorial Motif,Squiggle,2,mean,23.0,16.6,2.17,11.6,50,0.461,0.129
Simple Loops,Tutorial Motif,Squiggle,3,mean,15.4,11.1,1.45,7.7,50,0.307,0.086
Simple Loops,Tutorial Motif,Squiggle,4,mean,11.5,8.3,1.09,5.8,50,0.230,0.064
Simple Loops,Tutorial Motif,Squiggle,1,cheapest,45.8,33.2,4.35,23.2,50,0.916,0.252
Simple Loops,Tutorial Motif,Squiggle,2,cheapest,22.9,16.6,2.17,11.6,50,0.458,0.126
Simple Loops,Tutorial Motif,Squiggle,3,cheapest,15.3,11.1,1.45,7.7,50,0.305,0.084
Simple Loops,Tutorial Motif,Squiggle,4,cheapest,11.5,8.3,1.09,5.8,50,0.229,0.063
Simple Loops,Tutorial Motif,Swoop,1,mean,96.1,33.2,4.56,48.2,110,0.874,0.572
Simple Loops,Tutorial Motif,Swoop,2,mean,48.1,16.6,2.28,24.1,110,0.437,0.286
Simple Loops,Tutorial Motif,Swoop,3,mean,32.0,11.1,1.52,16.1,110,0.291,0.191
Simple Loops,Tutorial Motif,Swoop,4,mean,24.0,8.3,1.14,12.0,110,0.218,0.143
Simple Loops,Tutorial Motif,Swoop,1,cheapest,95.9,33.2,4.56,48.2,110,0.872,0.570
Simple Loops,Tutorial Motif,Swoop,2,cheapest,47.9,16.6,2.28,24.1,110,0.436,0.285
Simple Loops,Tutorial Motif,Swoop,3,cheapest,32.0,11.1,1.52,16.1,110,0.291,0.190
Simple Loops,Tutorial Motif,Swoop,4,cheapest,24.0,8.3,1.14,12.0,110,0.218,0.142
Simple Loops,Tutorial Motif,Tumble,1,mean,58.9,33.2,4.29,29.6,50,1.178,0.514
Simple Loops,Tutorial Motif,Tumble,2,mean,29.4,16.6,2.15,14.8,50,0.589,0.257
Simple Loops,Tutorial Motif,Tumble,3,mean,19.6,11.1,1.43,9.9,50,0.393,0.171
Simple Loops,Tutorial Motif,Tumble,4,mean,14.7,8.3,1.07,7.4,50,0.294,0.128
Simple Loops,Tutorial Motif,Tumble,1,cheapest,58.6,33.2,4.29,29.6,50,1.173,0.509
Simple Loops,Tutorial Motif,Tumble,2,cheapest,29.3,16.6,2.15,14.8,50,0.586,0.254
Simple Loops,Tutorial Motif,Tumble,3,cheapest,19.5,11.1,1.43,9.9,50,0.391,0.170
Simple Loops,Tutorial Motif,Tumble,4,cheapest,14.7,8.3,1.07,7.4,50,0.293,0.127
Simple Loops,Tutorial Motif,Zip,1,mean,110.9,33.2,4.25,55.6,100,1.109,0.777
Simple Loops,Tutorial Motif,Zip,2,mean,55.4,16.6,2.12,27.8,100,0.554,0.388
Simple Loops,Tutorial Motif,Zip,3,mean,37.0,11.1,1.42,18.5,100,0.370,0.259
Simple Loops,Tutorial Motif,Zip,4,mean,27.7,8.3,1.06,13.9,100,0.277,0.194
Simple Loops,Tutorial Motif,Zip,1,cheapest,110.6,33.2,4.25,55.6,100,1.106,0.774
Simple Loops,Tutorial Motif,Zip,2,cheapest,55.3,16.6,2.12,27.8,100,0.553,0.387
Simple Loops,Tutorial Motif,Zip,3,cheapest,36.9,11.1,1.42,18.5,100,0.369,0.258
Simple Loops,Tutorial Motif,Zip,4,cheapest,27.7,8.3,1.06,13.9,100,0.277,0.194
Phase One,Platform Zero,Chonky,1,mean,67.3,49.0,4.22,35.4,50,1.346,0.366
Phase One,Platform Zero,Chonky,2,mean,33.7,24.5,2.11,17.7,50,0.673,0.183
Phase One,Platform Zero,Chonky,3,mean,22.4,16.3,1.41,11.8,50,0.449,0.122
Phase One,Platform Zero,Chonky,4,mean,16.8,12.3,1.05,8.8,50,0.337,0.091
Phase One,Platform Zero,Chonky,1,cheapest,64.5,16.6,4.17,32.4,50,1.289,0.957
Phase One,Platform Zero,Chonky,2,cheapest,32.2,8.3,2.09,16.2,50,0.645,0.479
Phase One,Platform Zero,Chonky,3,cheapest,21.5,5.5,1.39,10.8,50,0.430,0.319
Phase One,Platform Zero,Chonky,4,cheapest,16.1,4.2,1.04,8.1,50,0.322,0.239
Phase One,Platform Zero,Cruz,1,mean,87.0,49.0,4.35,46.2,50,1.739,0.759
Phase One,Platform Zero,Cruz,2,mean,43.5,24.5,2.18,23.1,50,0.870,0.379
Phase One,Platform Zero,Cruz,3,mean,29.0,16.3,1.45,15.4,50,0.580,0.253
Phase One,Platform Zero,Cruz,4,mean,21.7,12.3,1.09,11.5,50,0.435,0.190
Phase One,Platform Zero,Cruz,1,cheapest,82.2,16.6,4.27,41.2,50,1.645,1.313
Phase One,Platform Zero,Cruz,2,cheapest,41.1,8.3,2.13,20.6,50,0.822,0.656
Phase One,Platform Zero,Cruz,3,cheapest,27.4,5.5,1.42,13.7,50,0.548,0.438
Phase One,Platform Zero,Cruz,4,cheapest,20.6,4.2,1.07,10.3,50,0.411,0.328
Phase One,Platform Zero,Howler,1,mean,174.9,49.0,4.24,90.6,125,1.400,1.007
Phase One,Platform Zero,Howler,2,mean,87.5,24.5,2.12,45.3,125,0.700,0.504
Phase One,Platform Zero,Howler,3,mean,58.3,16.3,1.41,30.2,125,0.467,0.336
Phase One,Platform Zero,Howler,4,mean,43.7,12.3,1.06,22.6,125,0.350,0.252
Phase One,Platform Zero,Howler,1,cheapest,169.3,16.6,4.18,84.8,125,1.355,1.222
Phase One,Platform Zero,Howler,2,cheapest,84.7,8.3,2.09,42.4,125,0.677,0.611
Phase One,Platform Zero,Howler,3,cheapest,56.4,5.5,1.39,28.3,125,0.452,0.407
Phase One,Platform Zero,Howler,4,cheapest,42.3,4.2,1.05,21.2,125,0.339,0.305
Phase One,Platform Zero,Sandwave,1,mean,63.3,49.0,4.46,35.8,75,0.844,0.191
Phase One,Platform Zero,Sandwave,2,mean,31.7,24.5,2.23,17.9,75,0.422,0.095
Phase One,Platform Zero,Sandwave,3,mean,21.1,16.3,1.49,11.9,75,0.281,0.064
Phase One,Platform Zero,Sandwave,4,mean,15.8,12.3,1.11,8.9,75,0.211,0.048
Phase One,Platform Zero,Sandwave,1,cheapest,55.7,16.6,4.25,28.0,75,0.743,0.521
Phase One,Platform Zero,Sandwave,2,cheapest,27.9,8.3,2.12,14.0,75,0.371,0.261
Phase One,Platform Zero,Sandwave,3,cheapest,18.6,5.5,1.42,9.3,75,0.248,0.174
Phase One,Platform Zero,Sandwave,4,cheapest,13.9,4.2,1.06,7.0,75,0.186,0.130
Phase One,Platform Zero,Squiggle,1,mean,48.7,49.0,4.40,27.8,50,0.974,-0.007
Phase One,Platform Zero,Squiggle,2,mean,24.3,24.5,2.20,13.9,50,0.487,-0.003
Phase One,Platform Zero,Squiggle,3,mean,16.2,16.3,1.47,9.3,50,0.325,-0.002
Phase One,Platform Zero,Squiggle,4,mean,12.2,12.3,1.10,6.9,50,0.243,-0.002
Phase One,Platform Zero,Squiggle,1,cheapest,42.4,16.6,4.25,21.3,50,0.849,0.517
Phase One,Platform Zero,Squiggle,2,cheapest,21.2,8.3,2.12,10.7,50,0.424,0.258
Phase One,Platform Zero,Squiggle,3,cheapest,14.1,5.5,1.42,7.1,50,0.283,0.172
Phase One,Platform Zero,Squiggle,4,cheapest,10.6,4.2,1.06,5.3,50,0.212,0.129
Phase One,Platform Zero,Swoop,1,mean,97.2,49.0,4.55,52.2,110,0.884,0.438
Phase One,Platform Zero,Swoop,2,mean,48.6,24.5,2.27,26.1,110,0.442,0.219
Phase One,Platform Zero,Swoop,3,mean,32.4,16.3,1.52,17.4,110,0.295,0.146
Phase One,Platform Zero,Swoop,4,mean,24.3,12.3,1.14,13.1,110,0.221,0.109
Phase One,Platform Zero,Swoop,1,cheapest,90.6,16.6,4.41,45.4,110,0.823,0.672
Phase One,Platform Zero,Swoop,2,cheapest,45.3,8.3,2.20,22.7,110,0.412,0.336
Phase One,Platform Zero,Swoop,3,cheapest,30.2,5.5,1.47,15.1,110,0.274,0.224
Phase One,Platform Zero,Swoop,4,cheapest,22.6,4.2,1.10,11.4,110,0.206,0.168
Phase One,Platform Zero,Tumble,1,mean,61.1,49.0,4.31,33.8,50,1.222,0.241
Phase One,Platform Zero,Tumble,2,mean,30.5,24.5,2.16,16.9,50,0.611,0.121
Phase One,Platform Zero,Tumble,3,mean,20.4,16.3,1.44,11.3,50,0.407,0.080
Phase One,Platform Zero,Tumble,4,mean,15.3,12.3,1.08,8.5,50,0.305,0.060
Phase One,Platform Zero,Tumble,1,cheapest,55.2,16.6,4.21,27.7,50,1.103,0.771
Phase One,Platform Zero,Tumble,2,cheapest,27.6,8.3,2.10,13.9,50,0.552,0.386
Phase One,Platform Zero,Tumble,3,cheapest,18.4,5.5,1.40,9.2,50,0.368,0.257
Phase One,Platform Zero,Tumble,4,cheapest,13.8,4.2,1.05,6.9,50,0.276,0.193
Phase One,Platform Zero,Zip,1,mean,111.8,49.0,4.24,58.7,100,1.118,0.628
Phase One,Platform Zero,Zip,2,mean,55.9,24.5,2.12,29.4,100,0.559,0.314
Phase One,Platform Zero,Zip,3,mean,37.3,16.3,1.41,19.6,100,0.373,0.209
Phase One,Platform Zero,Zip,4,mean,27.9,12.3,1.06,14.7,100,0.279,0.157
Phase One,Platform Zero,Zip,1,cheapest,106.7,16.6,4.18,53.5,100,1.067,0.901
Phase One,Platform Zero,Zip,2,cheapest,53.4,8.3,2.09,26.7,100,0.534,0.451
Phase One,Platform Zero,Zip,3,cheapest,35.6,5.5,1.39,17.8,100,0.356,0.300
Phase One,Platform Zero,Zip,4,cheapest,26.7,4.2,1.05,13.4,100,0.267,0.225
Phase One,Ascending,Chonky,1,mean,114.6,192.4,6.55,41.2,50,2.292,-1.556
Phase One,Ascending,Chonky,2,mean,57.3,96.2,3.28,20.6,50,1.146,-0.778
Phase One,Ascending,Chonky,3,mean,38.2,64.1,2.18,13.7,50,0.764,-0.519
Phase One,Ascending,Chonky,4,mean,28.7,48.1,1.64,10.3,50,0.573,-0.389
Phase One,Ascending,Chonky,1,cheapest,107.9,99.6,6.45,36.3,50,2.159,0.167
Phase One,Ascending,Chonky,2,cheapest,54.0,49.8,3.23,18.2,50,1.079,0.083
Phase One,Ascending,Chonky,3,cheapest,36.0,33.2,2.15,12.1,50,0.720,0.056
Phase One,Ascending,Chonky,4,cheapest,27.0,24.9,1.61,9.1,50,0.540,0.042
Phase One,Ascending,Cruz,1,mean,150.9,192.4,6.92,55.1,50,3.017,-0.830
Phase One,Ascending,Cruz,2,mean,75.4,96.2,3.46,27.6,50,1.509,-0.415
Phase One,Ascending,Cruz,3,mean,50.3,64.1,2.31,18.4,50,1.006,-0.277
Phase One,Ascending,Cruz,4,mean,37.7,48.1,1.73,13.8,50,0.754,-0.208
Phase One,Ascending,Cruz,1,cheapest,138.7,99.6,6.71,46.6,50,2.774,0.782
Phase One,Ascending,Cruz,2,cheapest,69.4,49.8,3.36,23.3,50,1.387,0.391
Phase One,Ascending,Cruz,3,cheapest,46.2,33.2,2.24,15.5,50,0.925,0.261
Phase One,Ascending,Cruz,4,cheapest,34.7,24.9,1.68,11.6,50,0.694,0.196
Phase One,Ascending,Howler,1,mean,286.5,192.4,6.65,101.1,125,2.292,0.753
Phase One,Ascending,Howler,2,mean,143.3,96.2,3.32,50.5,125,1.146,0.377
Phase One,Ascending,Howler,3,mean,95.5,64.1,2.22,33.7,125,0.764,0.251
Phase One,Ascending,Howler,4,mean,71.6,48.1,1.66,25.3,125,0.573,0.188
Phase One,Ascending,Howler,1,cheapest,272.1,99.6,6.49,91.0,125,2.177,1.380
Phase One,Ascending,Howler,2,cheapest,136.0,49.8,3.24,45.5,125,1.088,0.690
Phase One,Ascending,Howler,3,cheapest,90.7,33.2,2.16,30.3,125,0.726,0.460
Phase One,Ascending,Howler,4,cheapest,68.0,24.9,1.62,22.8,125,0.544,0.345
Phase One,Ascending,Sandwave,1,mean,121.5,192.4,7.36,48.6,75,1.620,-0.945
Phase One,Ascending,Sandwave,2,mean,60.7,96.2,3.68,24.3,75,0.810,-0.473
Phase One,Ascending,Sandwave,3,mean,40.5,64.1,2.45,16.2,75,0.540,-0.315
Phase One,Ascending,Sandwave,4,mean,30.4,48.1,1.84,12.2,75,0.405,-0.236
Phase One,Ascending,Sandwave,1,cheapest,99.4,99.6,6.72,33.5,75,1.325,-0.003
Phase One,Ascending,Sandwave,2,cheapest,49.7,49.8,3.36,16.7,75,0.663,-0.001
Phase One,Ascending,Sandwave,3,cheapest,33.1,33.2,2.24,11.2,75,0.442,-0.001
Phase One,Ascending,Sandwave,4,cheapest,24.8,24.9,1.68,8.4,75,0.331,-0.001
Phase One,Ascending,Squiggle,1,mean,95.7,192.4,7.14,38.6,50,1.915,-1.933
Phase One,Ascending,Squiggle,2,mean,47.9,96.2,3.57,19.3,50,0.957,-0.967
Phase One,Ascending,Squiggle,3,mean,31.9,64.1,2.38,12.9,50,0.638,-0.644
Phase One,Ascending,Squiggle,4,mean,23.9,48.1,1.78,9.6,50,0.479,-0.483
Phase One,Ascending,Squiggle,1,cheapest,78.0,99.6,6.69,26.3,50,1.560,-0.432
Phase One,Ascending,Squiggle,2,cheapest,39.0,49.8,3.34,13.2,50,0.780,-0.216
Phase One,Ascending,Squiggle,3,cheapest,26.0,33.2,2.23,8.8,50,0.520,-0.144
Phase One,Ascending,Squiggle,4,cheapest,19.5,24.9,1.67,6.6,50,0.390,-0.108
Phase One,Ascending,Swoop,1,mean,173.2,192.4,7.46,64.4,110,1.575,-0.174
Phase One,Ascending,Swoop,2,mean,86.6,96.2,3.73,32.2,110,0.787,-0.087
Phase One,Ascending,Swoop,3,mean,57.7,64.1,2.49,21.5,110,0.525,-0.058
Phase One,Ascending,Swoop,4,mean,43.3,48.1,1.86,16.1,110,0.394,-0.044
Phase One,Ascending,Swoop,1,cheapest,155.6,99.6,7.09,52.2,110,1.415,0.509
Phase One,Ascending,Swoop,2,cheapest,77.8,49.8,3.55,26.1,110,0.707,0.255
Phase One,Ascending,Swoop,3,cheapest,51.9,33.2,2.36,17.4,110,0.472,0.170
Phase One,Ascending,Swoop,4,cheapest,38.9,24.9,1.77,13.1,110,0.354,0.127
Phase One,Ascending,Tumble,1,mean,113.9,192.4,6.86,44.3,50,2.279,-1.569
Phase One,Ascending,Tumble,2,mean,57.0,96.2,3.43,22.1,50,1.139,-0.785
Phase One,Ascending,Tumble,3,mean,38.0,64.1,2.29,14.8,50,0.760,-0.523
Phase One,Ascending,Tumble,4,mean,28.5,48.1,1.72,11.1,50,0.570,-0.392
Phase One,Ascending,Tumble,1,cheapest,97.4,99.6,6.57,32.8,50,1.948,-0.044
Phase One,Ascending,Tumble,2,cheapest,48.7,49.8,3.29,16.4,50,0.974,-0.022
Phase One,Ascending,Tumble,3,cheapest,32.5,33.2,2.19,10.9,50,0.649,-0.015
Phase One,Ascending,Tumble,4,cheapest,24.3,24.9,1.64,8.2,50,0.487,-0.011
Phase One,Ascending,Zip,1,mean,188.7,192.4,6.65,68.1,100,1.887,-0.037
Phase One,Ascending,Zip,2,mean,94.3,96.2,3.32,34.0,100,0.943,-0.018
Phase One,Ascending,Zip,3,mean,62.9,64.1,2.22,22.7,100,0.629,-0.012
Phase One,Ascending,Zip,4,mean,47.2,48.1,1.66,17.0,100,0.472,-0.009
Phase One,Ascending,Zip,1,cheapest,175.4,99.6,6.48,58.8,100,1.754,0.758
Phase One,Ascending,Zip,2,cheapest,87.7,49.8,3.24,29.4,100,0.877,0.379
Phase One,Ascending,Zip,3,cheapest,58.5,33.2,2.16,19.6,100,0.585,0.253
Phase One,Ascending,Zip,4,cheapest,43.9,24.9,1.62,14.7,100,0.439,0.190
Phase One,Arrival,Chonky,1,mean,73.7,95.8,4.33,37.6,50,1.475,-0.442
Phase One,Arrival,Chonky,2,mean,36.9,47.9,2.16,18.8,50,0.737,-0.221
Phase One,Arrival,Chonky,3,mean,24.6,31.9,1.44,12.5,50,0.492,-0.147
Phase One,Arrival,Chonky,4,mean,18.4,24.0,1.08,9.4,50,0.369,-0.110
Phase One,Arrival,Chonky,1,cheapest,74.0,83.0,4.35,37.6,50,1.481,-0.179
Phase One,Arrival,Chonky,2,cheapest,37.0,41.5,2.17,18.8,50,0.740,-0.090
Phase One,Arrival,Chonky,3,cheapest,24.7,27.7,1.45,12.5,50,0.494,-0.060
Phase One,Arrival,Chonky,4,cheapest,18.5,20.8,1.09,9.4,50,0.370,-0.045
Phase One,Arrival,Cruz,1,mean,96.0,95.8,4.54,48.5,50,1.921,0.005
Phase One,Arrival,Cruz,2,mean,48.0,47.9,2.27,24.2,50,0.960,0.002
Phase One,Arrival,Cruz,3,mean,32.0,31.9,1.51,16.2,50,0.640,0.002
Phase One,Arrival,Cruz,4,mean,24.0,24.0,1.13,12.1,50,0.480,0.001
Phase One,Arrival,Cruz,1,cheapest,95.5,83.0,4.55,48.4,50,1.910,0.250
Phase One,Arrival,Cruz,2,cheapest,47.7,41.5,2.27,24.2,50,0.955,0.125
Phase One,Arrival,Cruz,3,cheapest,31.8,27.7,1.52,16.1,50,0.637,0.083
Phase One,Arrival,Cruz,4,cheapest,23.9,20.8,1.14,12.1,50,0.477,0.062
Phase One,Arrival,Howler,1,mean,185.7,95.8,4.37,93.3,125,1.485,0.719
Phase One,Arrival,Howler,2,mean,92.8,47.9,2.19,46.7,125,0.743,0.359
Phase One,Arrival,Howler,3,mean,61.9,31.9,1.46,31.1,125,0.495,0.240
Phase One,Arrival,Howler,4,mean,46.4,24.0,1.09,23.3,125,0.371,0.180
Phase One,Arrival,Howler,1,cheapest,185.0,83.0,4.37,93.1,125,1.480,0.816
Phase One,Arrival,Howler,2,cheapest,92.5,41.5,2.19,46.6,125,0.740,0.408
Phase One,Arrival,Howler,3,cheapest,61.7,27.7,1.46,31.0,125,0.493,0.272
Phase One,Arrival,Howler,4,cheapest,46.3,20.8,1.09,23.3,125,0.370,0.204
Phase One,Arrival,Sandwave,1,mean,73.5,95.8,4.70,39.0,75,0.981,-0.297
Phase One,Arrival,Sandwave,2,mean,36.8,47.9,2.35,19.5,75,0.490,-0.148
Phase One,Arrival,Sandwave,3,mean,24.5,31.9,1.57,13.0,75,0.327,-0.099
Phase One,Arrival,Sandwave,4,mean,18.4,24.0,1.18,9.8,75,0.245,-0.074
Phase One,Arrival,Sandwave,1,cheapest,69.4,83.0,4.56,35.3,75,0.925,-0.182
Phase One,Arrival,Sandwave,2,cheapest,34.7,41.5,2.28,17.7,75,0.462,-0.091
Phase One,Arrival,Sandwave,3,cheapest,23.1,27.7,1.52,11.8,75,0.308,-0.061
Phase One,Arrival,Sandwave,4,cheapest,17.3,20.8,1.14,8.8,75,0.231,-0.045
Phase One,Arrival,Squiggle,1,mean,57.7,95.8,4.61,30.5,50,1.155,-0.762
Phase One,Arrival,Squiggle,2,mean,28.9,47.9,2.30,15.3,50,0.577,-0.381
Phase One,Arrival,Squiggle,3,mean,19.2,31.9,1.54,10.2,50,0.385,-0.254
Phase One,Arrival,Squiggle,4,mean,14.4,24.0,1.15,7.6,50,0.289,-0.190
Phase One,Arrival,Squiggle,1,cheapest,54.8,83.0,4.53,28.0,50,1.096,-0.564
Phase One,Arrival,Squiggle,2,cheapest,27.4,41.5,2.27,14.0,50,0.548,-0.282
Phase One,Arrival,Squiggle,3,cheapest,18.3,27.7,1.51,9.3,50,0.365,-0.188
Phase One,Arrival,Squiggle,4,cheapest,13.7,20.8,1.13,7.0,50,0.274,-0.141
Phase One,Arrival,Swoop,1,mean,109.1,95.8,4.84,55.4,110,0.992,0.121
Phase One,Arrival,Swoop,2,mean,54.6,47.9,2.42,27.7,110,0.496,0.060
Phase One,Arrival,Swoop,3,mean,36.4,31.9,1.61,18.5,110,0.331,0.040
Phase One,Arrival,Swoop,4,mean,27.3,24.0,1.21,13.8,110,0.248,0.030
Phase One,Arrival,Swoop,1,cheapest,107.8,83.0,4.84,54.5,110,0.980,0.226
Phase One,Arrival,Swoop,2,cheapest,53.9,41.5,2.42,27.3,110,0.490,0.113
Phase One,Arrival,Swoop,3,cheapest,35.9,27.7,1.61,18.2,110,0.327,0.075
Phase One,Arrival,Swoop,4,cheapest,27.0,20.8,1.21,13.6,110,0.245,0.056
Phase One,Arrival,Tumble,1,mean,70.2,95.8,4.48,36.5,50,1.404,-0.513
Phase One,Arrival,Tumble,2,mean,35.1,47.9,2.24,18.2,50,0.702,-0.256
Phase One,Arrival,Tumble,3,mean,23.4,31.9,1.49,12.2,50,0.468,-0.171
Phase One,Arrival,Tumble,4,mean,17.5,24.0,1.12,9.1,50,0.351,-0.128
Phase One,Arrival,Tumble,1,cheapest,67.8,83.0,4.44,34.5,50,1.355,-0.305
Phase One,Arrival,Tumble,2,cheapest,33.9,41.5,2.22,17.3,50,0.678,-0.152
Phase One,Arrival,Tumble,3,cheapest,22.6,27.7,1.48,11.5,50,0.452,-0.102
Phase One,Arrival,Tumble,4,cheapest,16.9,20.8,1.11,8.6,50,0.339,-0.076
Phase One,Arrival,Zip,1,mean,120.9,95.8,4.37,61.1,100,1.209,0.251
Phase One,Arrival,Zip,2,mean,60.5,47.9,2.19,30.6,100,0.605,0.126
Phase One,Arrival,Zip,3,mean,40.3,31.9,1.46,20.4,100,0.403,0.084
Phase One,Arrival,Zip,4,mean,30.2,24.0,1.09,15.3,100,0.302,0.063
Phase One,Arrival,Zip,1,cheapest,120.0,83.0,4.37,60.6,100,1.200,0.370
Phase One,Arrival,Zip,2,cheapest,60.0,41.5,2.19,30.3,100,0.600,0.185
Phase One,Arrival,Zip,3,cheapest,40.0,27.7,1.46,20.2,100,0.400,0.123
Phase One,Arrival,Zip,4,cheapest,30.0,20.8,1.09,15.2,100,0.300,0.092
Phase One,Space,Chonky,1,mean,73.2,82.2,4.36,38.0,50,1.464,-0.181
Phase One,Space,Chonky,2,mean,36.6,41.1,2.18,19.0,50,0.732,-0.090
Phase One,Space,Chonky,3,mean,24.4,27.4,1.45,12.7,50,0.488,-0.060
Phase One,Space,Chonky,4,mean,18.3,20.6,1.09,9.5,50,0.366,-0.045
Phase One,Space,Chonky,1,cheapest,74.8,83.0,4.40,38.0,50,1.497,-0.163
Phase One,Space,Chonky,2,cheapest,37.4,41.5,2.20,19.0,50,0.748,-0.082
Phase One,Space,Chonky,3,cheapest,24.9,27.7,1.47,12.7,50,0.499,-0.054
Phase One,Space,Chonky,4,cheapest,18.7,20.8,1.10,9.5,50,0.374,-0.041
Phase One,Space,Cruz,1,mean,95.5,82.2,4.57,49.1,50,1.909,0.264
Phase One,Space,Cruz,2,mean,47.7,41.1,2.29,24.6,50,0.955,0.132
Phase One,Space,Cruz,3,mean,31.8,27.4,1.52,16.4,50,0.636,0.088
Phase One,Space,Cruz,4,mean,23.9,20.6,1.14,12.3,50,0.477,0.066
Phase One,Space,Cruz,1,cheapest,97.0,83.0,4.63,49.1,50,1.940,0.280
Phase One,Space,Cruz,2,cheapest,48.5,41.5,2.31,24.6,50,0.970,0.140
Phase One,Space,Cruz,3,cheapest,32.3,27.7,1.54,16.4,50,0.647,0.093
Phase One,Space,Cruz,4,cheapest,24.3,20.8,1.16,12.3,50,0.485,0.070
Phase One,Space,Howler,1,mean,185.3,82.2,4.39,94.2,125,1.482,0.824
Phase One,Space,Howler,2,mean,92.6,41.1,2.20,47.1,125,0.741,0.412
Phase One,Space,Howler,3,mean,61.8,27.4,1.46,31.4,125,0.494,0.275
Phase One,Space,Howler,4,mean,46.3,20.6,1.10,23.5,125,0.371,0.206
Phase One,Space,Howler,1,cheapest,187.1,83.0,4.43,94.2,125,1.497,0.833
Phase One,Space,Howler,2,cheapest,93.6,41.5,2.21,47.1,125,0.749,0.417
Phase One,Space,Howler,3,cheapest,62.4,27.7,1.48,31.4,125,0.499,0.278
Phase One,Space,Howler,4,cheapest,46.8,20.8,1.11,23.5,125,0.374,0.208
Phase One,Space,Sandwave,1,mean,71.4,82.2,4.68,36.3,75,0.951,-0.145
Phase One,Space,Sandwave,2,mean,35.7,41.1,2.34,18.1,75,0.476,-0.073
Phase One,Space,Sandwave,3,mean,23.8,27.4,1.56,12.1,75,0.317,-0.048
Phase One,Space,Sandwave,4,mean,17.8,20.6,1.17,9.1,75,0.238,-0.036
Phase One,Space,Sandwave,1,cheapest,70.3,83.0,4.63,35.8,75,0.937,-0.170
Phase One,Space,Sandwave,2,cheapest,35.1,41.5,2.31,17.9,75,0.468,-0.085
Phase One,Space,Sandwave,3,cheapest,23.4,27.7,1.54,11.9,75,0.312,-0.057
Phase One,Space,Sandwave,4,cheapest,17.6,20.8,1.16,8.9,75,0.234,-0.042
Phase One,Space,Squiggle,1,mean,55.9,82.2,4.62,28.4,50,1.118,-0.527
Phase One,Space,Squiggle,2,mean,27.9,41.1,2.31,14.2,50,0.559,-0.264
Phase One,Space,Squiggle,3,mean,18.6,27.4,1.54,9.5,50,0.373,-0.176
Phase One,Space,Squiggle,4,mean,14.0,20.6,1.15,7.1,50,0.279,-0.132
Phase One,Space,Squiggle,1,cheapest,55.5,83.0,4.60,28.4,50,1.110,-0.550
Phase One,Space,Squiggle,2,cheapest,27.8,41.5,2.30,14.2,50,0.555,-0.275
Phase One,Space,Squiggle,3,cheapest,18.5,27.7,1.53,9.5,50,0.370,-0.183
Phase One,Space,Squiggle,4,cheapest,13.9,20.8,1.15,7.1,50,0.278,-0.137
Phase One,Space,Swoop,1,mean,108.6,82.2,4.89,55.7,110,0.988,0.240
Phase One,Space,Swoop,2,mean,54.3,41.1,2.44,27.9,110,0.494,0.120
Phase One,Space,Swoop,3,mean,36.2,27.4,1.63,18.6,110,0.329,0.080
Phase One,Space,Swoop,4,mean,27.2,20.6,1.22,13.9,110,0.247,0.060
Phase One,Space,Swoop,1,cheapest,110.2,83.0,4.95,55.7,110,1.002,0.248
Phase One,Space,Swoop,2,cheapest,55.1,41.5,2.48,27.9,110,0.501,0.124
Phase One,Space,Swoop,3,cheapest,36.7,27.7,1.65,18.6,110,0.334,0.083
Phase One,Space,Swoop,4,cheapest,27.6,20.8,1.24,13.9,110,0.251,0.062
Phase One,Space,Tumble,1,mean,68.5,82.2,4.49,34.9,50,1.370,-0.275
Phase One,Space,Tumble,2,mean,34.2,41.1,2.24,17.4,50,0.685,-0.138
Phase One,Space,Tumble,3,mean,22.8,27.4,1.50,11.6,50,0.457,-0.092
Phase One,Space,Tumble,4,mean,17.1,20.6,1.12,8.7,50,0.342,-0.069
Phase One,Space,Tumble,1,cheapest,68.5,83.0,4.50,34.9,50,1.371,-0.289
Phase One,Space,Tumble,2,cheapest,34.3,41.5,2.25,17.4,50,0.685,-0.145
Phase One,Space,Tumble,3,cheapest,22.8,27.7,1.50,11.6,50,0.457,-0.096
Phase One,Space,Tumble,4,cheapest,17.1,20.8,1.13,8.7,50,0.343,-0.072
Phase One,Space,Zip,1,mean,120.1,82.2,4.39,61.3,100,1.201,0.378
Phase One,Space,Zip,2,mean,60.0,41.1,2.20,30.6,100,0.600,0.189
Phase One,Space,Zip,3,mean,40.0,27.4,1.46,20.4,100,0.400,0.126
Phase One,Space,Zip,4,mean,30.0,20.6,1.10,15.3,100,0.300,0.095
Phase One,Space,Zip,1,cheapest,121.3,83.0,4.42,61.3,100,1.213,0.383
Phase One,Space,Zip,2,cheapest,60.7,41.5,2.21,30.6,100,0.607,0.192
Phase One,Space,Zip,3,cheapest,40.4,27.7,1.47,20.4,100,0.404,0.128
Phase One,Space,Zip,4,cheapest,30.3,20.8,1.11,15.3,100,0.303,0.096
Phase One,Adventure Awaits,Chonky,1,mean,156.2,241.4,8.86,41.9,50,3.124,-1.704
Phase One,Adventure Awaits,Chonky,2,mean,78.1,120.7,4.43,20.9,50,1.562,-0.852
Phase One,Adventure Awaits,Chonky,3,mean,52.1,80.5,2.95,14.0,50,1.041,-0.568
Phase One,Adventure Awaits,Chonky,4,mean,39.1,60.4,2.22,10.5,50,0.781,-0.426
Phase One,Adventure Awaits,Chonky,1,cheapest,165.6,265.6,9.02,41.9,50,3.312,-2.000
Phase One,Adventure Awaits,Chonky,2,cheapest,82.8,132.8,4.51,20.9,50,1.656,-1.000
Phase One,Adventure Awaits,Chonky,3,cheapest,55.2,88.5,3.01,14.0,50,1.104,-0.667
Phase One,Adventure Awaits,Chonky,4,cheapest,41.4,66.4,2.26,10.5,50,0.828,-0.500
Phase One,Adventure Awaits,Cruz,1,mean,204.7,241.4,9.40,54.3,50,4.094,-0.735
Phase One,Adventure Awaits,Cruz,2,mean,102.4,120.7,4.70,27.1,50,2.047,-0.367
Phase One,Adventure Awaits,Cruz,3,mean,68.2,80.5,3.13,18.1,50,1.365,-0.245
Phase One,Adventure Awaits,Cruz,4,mean,51.2,60.4,2.35,13.6,50,1.024,-0.184
Phase One,Adventure Awaits,Cruz,1,cheapest,215.1,265.6,9.63,54.3,50,4.301,-1.011
Phase One,Adventure Awaits,Cruz,2,cheapest,107.5,132.8,4.81,27.1,50,2.151,-0.505
Phase One,Adventure Awaits,Cruz,3,cheapest,71.7,88.5,3.21,18.1,50,1.434,-0.337
Phase One,Adventure Awaits,Cruz,4,cheapest,53.8,66.4,2.41,13.6,50,1.075,-0.253
Phase One,Adventure Awaits,Howler,1,mean,386.6,241.4,8.97,100.1,125,3.093,1.161
Phase One,Adventure Awaits,Howler,2,mean,193.3,120.7,4.48,50.1,125,1.546,0.581
Phase One,Adventure Awaits,Howler,3,mean,128.9,80.5,2.99,33.4,125,1.031,0.387
Phase One,Adventure Awaits,Howler,4,mean,96.7,60.4,2.24,25.0,125,0.773,0.290
Phase One,Adventure Awaits,Howler,1,cheapest,398.6,265.6,9.11,100.1,125,3.189,1.064
Phase One,Adventure Awaits,Howler,2,cheapest,199.3,132.8,4.56,50.1,125,1.594,0.532
Phase One,Adventure Awaits,Howler,3,cheapest,132.9,88.5,3.04,33.4,125,1.063,0.355
Phase One,Adventure Awaits,Howler,4,cheapest,99.6,66.4,2.28,25.0,125,0.797,0.266
Phase One,Adventure Awaits,Sandwave,1,mean,159.1,241.4,9.74,41.1,75,2.121,-1.098
Phase One,Adventure Awaits,Sandwave,2,mean,79.5,120.7,4.87,20.6,75,1.060,-0.549
Phase One,Adventure Awaits,Sandwave,3,mean,53.0,80.5,3.25,13.7,75,0.707,-0.366
Phase One,Adventure Awaits,Sandwave,4,mean,39.8,60.4,2.43,10.3,75,0.530,-0.275
Phase One,Adventure Awaits,Sandwave,1,cheapest,162.5,265.6,9.69,41.1,75,2.167,-1.375
Phase One,Adventure Awaits,Sandwave,2,cheapest,81.2,132.8,4.85,20.6,75,1.083,-0.687
Phase One,Adventure Awaits,Sandwave,3,cheapest,54.2,88.5,3.23,13.7,75,0.722,-0.458
Phase One,Adventure Awaits,Sandwave,4,cheapest,40.6,66.4,2.42,10.3,75,0.542,-0.344
Phase One,Adventure Awaits,Squiggle,1,mean,126.2,241.4,9.53,33.3,50,2.524,-2.305
Phase One,Adventure Awaits,Squiggle,2,mean,63.1,120.7,4.77,16.6,50,1.262,-1.153
Phase One,Adventure Awaits,Squiggle,3,mean,42.1,80.5,3.18,11.1,50,0.841,-0.768
Phase One,Adventure Awaits,Squiggle,4,mean,31.5,60.4,2.38,8.3,50,0.631,-0.576
Phase One,Adventure Awaits,Squiggle,1,cheapest,131.1,265.6,9.58,33.3,50,2.622,-2.690
Phase One,Adventure Awaits,Squiggle,2,cheapest,65.6,132.8,4.79,16.6,50,1.311,-1.345
Phase One,Adventure Awaits,Squiggle,3,cheapest,43.7,88.5,3.19,11.1,50,0.874,-0.897
Phase One,Adventure Awaits,Squiggle,4,cheapest,32.8,66.4,2.40,8.3,50,0.656,-0.672
Phase One,Adventure Awaits,Swoop,1,mean,235.2,241.4,10.17,62.2,110,2.138,-0.057
Phase One,Adventure Awaits,Swoop,2,mean,117.6,120.7,5.08,31.1,110,1.069,-0.028
Phase One,Adventure Awaits,Swoop,3,mean,78.4,80.5,3.39,20.7,110,0.713,-0.019
Phase One,Adventure Awaits,Swoop,4,mean,58.8,60.4,2.54,15.6,110,0.534,-0.014
Phase One,Adventure Awaits,Swoop,1,cheapest,246.9,265.6,10.49,62.2,110,2.245,-0.170
Phase One,Adventure Awaits,Swoop,2,cheapest,123.5,132.8,5.24,31.1,110,1.122,-0.085
Phase One,Adventure Awaits,Swoop,3,cheapest,82.3,88.5,3.50,20.7,110,0.748,-0.057
Phase One,Adventure Awaits,Swoop,4,cheapest,61.7,66.4,2.62,15.6,110,0.561,-0.042
Phase One,Adventure Awaits,Tumble,1,mean,151.4,241.4,9.21,39.9,50,3.027,-1.802
Phase One,Adventure Awaits,Tumble,2,mean,75.7,120.7,4.61,19.9,50,1.514,-0.901
Phase One,Adventure Awaits,Tumble,3,mean,50.5,80.5,3.07,13.3,50,1.009,-0.601
Phase One,Adventure Awaits,Tumble,4,mean,37.8,60.4,2.30,10.0,50,0.757,-0.450
Phase One,Adventure Awaits,Tumble,1,cheapest,157.6,265.6,9.32,39.9,50,3.151,-2.161
Phase One,Adventure Awaits,Tumble,2,cheapest,78.8,132.8,4.66,19.9,50,1.576,-1.080
Phase One,Adventure Awaits,Tumble,3,cheapest,52.5,88.5,3.11,13.3,50,1.050,-0.720
Phase One,Adventure Awaits,Tumble,4,cheapest,39.4,66.4,2.33,10.0,50,0.788,-0.540
Phase One,Adventure Awaits,Zip,1,mean,254.2,241.4,8.96,66.4,100,2.542,0.128
Phase One,Adventure Awaits,Zip,2,mean,127.1,120.7,4.48,33.2,100,1.271,0.064
Phase One,Adventure Awaits,Zip,3,mean,84.7,80.5,2.99,22.1,100,0.847,0.043
Phase One,Adventure Awaits,Zip,4,mean,63.5,60.4,2.24,16.6,100,0.635,0.032
Phase One,Adventure Awaits,Zip,1,cheapest,263.7,265.6,9.11,66.4,100,2.637,-0.019
Phase One,Adventure Awaits,Zip,2,cheapest,131.8,132.8,4.55,33.2,100,1.318,-0.010
Phase One,Adventure Awaits,Zip,3,cheapest,87.9,88.5,3.04,22.1,100,0.879,-0.006
Phase One,Adventure Awaits,Zip,4,cheapest,65.9,66.4,2.28,16.6,100,0.659,-0.005
Phase One,A New Discovery,Chonky,1,mean,115.9,179.6,6.63,41.9,50,2.318,-1.274
Phase One,A New Discovery,Chonky,2,mean,58.0,89.8,3.31,20.9,50,1.159,-0.637
Phase One,A New Discovery,Chonky,3,mean,38.6,59.9,2.21,14.0,50,0.773,-0.425
Phase One,A New Discovery,Chonky,4,mean,29.0,44.9,1.66,10.5,50,0.580,-0.318
Phase One,A New Discovery,Chonky,1,cheapest,109.1,135.9,6.52,36.9,50,2.182,-0.536
Phase One,A New Discovery,Chonky,2,cheapest,54.5,68.0,3.26,18.4,50,1.091,-0.268
Phase One,A New Discovery,Chonky,3,cheapest,36.4,45.3,2.17,12.3,50,0.727,-0.179
Phase One,A New Discovery,Chonky,4,cheapest,27.3,34.0,1.63,9.2,50,0.545,-0.134
Phase One,A New Discovery,Cruz,1,mean,152.2,179.6,7.02,54.3,50,3.043,-0.549
Phase One,A New Discovery,Cruz,2,mean,76.1,89.8,3.51,27.1,50,1.522,-0.274
Phase One,A New Discovery,Cruz,3,mean,50.7,59.9,2.34,18.1,50,1.014,-0.183
Phase One,A New Discovery,Cruz,4,mean,38.0,44.9,1.76,13.6,50,0.761,-0.137
Phase One,A New Discovery,Cruz,1,cheapest,142.7,135.9,6.85,48.1,50,2.855,0.137
Phase One,A New Discovery,Cruz,2,cheapest,71.4,68.0,3.42,24.0,50,1.427,0.068
Phase One,A New Discovery,Cruz,3,cheapest,47.6,45.3,2.28,16.0,50,0.952,0.046
Phase One,A New Discovery,Cruz,4,cheapest,35.7,34.0,1.71,12.0,50,0.714,0.034
Phase One,A New Discovery,Howler,1,mean,288.4,179.6,6.71,100.1,125,2.308,0.871
Phase One,A New Discovery,Howler,2,mean,144.2,89.8,3.35,50.1,125,1.154,0.435
Phase One,A New Discovery,Howler,3,mean,96.1,59.9,2.24,33.4,125,0.769,0.290
Phase One,A New Discovery,Howler,4,mean,72.1,44.9,1.68,25.0,125,0.577,0.218
Phase One,A New Discovery,Howler,1,cheapest,277.5,135.9,6.59,93.0,125,2.220,1.133
Phase One,A New Discovery,Howler,2,cheapest,138.8,68.0,3.29,46.5,125,1.110,0.567
Phase One,A New Discovery,Howler,3,cheapest,92.5,45.3,2.20,31.0,125,0.740,0.378
Phase One,A New Discovery,Howler,4,cheapest,69.4,34.0,1.65,23.3,125,0.555,0.283
Phase One,A New Discovery,Sandwave,1,mean,118.5,179.6,7.30,42.6,75,1.580,-0.814
Phase One,A New Discovery,Sandwave,2,mean,59.3,89.8,3.65,21.3,75,0.790,-0.407
Phase One,A New Discovery,Sandwave,3,mean,39.5,59.9,2.43,14.2,75,0.527,-0.271
Phase One,A New Discovery,Sandwave,4,mean,29.6,44.9,1.82,10.7,75,0.395,-0.204
Phase One,A New Discovery,Sandwave,1,cheapest,107.4,135.9,7.04,36.3,75,1.431,-0.381
Phase One,A New Discovery,Sandwave,2,cheapest,53.7,68.0,3.52,18.2,75,0.716,-0.190
Phase One,A New Discovery,Sandwave,3,cheapest,35.8,45.3,2.35,12.1,75,0.477,-0.127
Phase One,A New Discovery,Sandwave,4,cheapest,26.8,34.0,1.76,9.1,75,0.358,-0.095
Phase One,A New Discovery,Squiggle,1,mean,93.7,179.6,7.12,33.5,50,1.874,-1.718
Phase One,A New Discovery,Squiggle,2,mean,46.9,89.8,3.56,16.7,50,0.937,-0.859
Phase One,A New Discovery,Squiggle,3,mean,31.2,59.9,2.37,11.2,50,0.625,-0.573
Phase One,A New Discovery,Squiggle,4,mean,23.4,44.9,1.78,8.4,50,0.469,-0.429
Phase One,A New Discovery,Squiggle,1,cheapest,83.7,135.9,6.88,28.4,50,1.675,-1.043
Phase One,A New Discovery,Squiggle,2,cheapest,41.9,68.0,3.44,14.2,50,0.837,-0.522
Phase One,A New Discovery,Squiggle,3,cheapest,27.9,45.3,2.29,9.5,50,0.558,-0.348
Phase One,A New Discovery,Squiggle,4,cheapest,20.9,34.0,1.72,7.1,50,0.419,-0.261
Phase One,A New Discovery,Swoop,1,mean,174.8,179.6,7.59,62.2,110,1.589,-0.044
Phase One,A New Discovery,Swoop,2,mean,87.4,89.8,3.79,31.1,110,0.794,-0.022
Phase One,A New Discovery,Swoop,3,mean,58.3,59.9,2.53,20.7,110,0.530,-0.015
Phase One,A New Discovery,Swoop,4,mean,43.7,44.9,1.90,15.6,110,0.397,-0.011
Phase One,A New Discovery,Swoop,1,cheapest,162.5,135.9,7.31,54.7,110,1.477,0.242
Phase One,A New Discovery,Swoop,2,cheapest,81.2,68.0,3.66,27.3,110,0.739,0.121
Phase One,A New Discovery,Swoop,3,cheapest,54.2,45.3,2.44,18.2,110,0.492,0.081
Phase One,A New Discovery,Swoop,4,cheapest,40.6,34.0,1.83,13.7,110,0.369,0.060
Phase One,A New Discovery,Tumble,1,mean,112.7,179.6,6.90,39.9,50,2.254,-1.338
Phase One,A New Discovery,Tumble,2,mean,56.4,89.8,3.45,19.9,50,1.127,-0.669
Phase One,A New Discovery,Tumble,3,mean,37.6,59.9,2.30,13.3,50,0.751,-0.446
Phase One,A New Discovery,Tumble,4,mean,28.2,44.9,1.72,10.0,50,0.564,-0.334
Phase One,A New Discovery,Tumble,1,cheapest,103.3,135.9,6.73,34.9,50,2.065,-0.653
Phase One,A New Discovery,Tumble,2,cheapest,51.6,68.0,3.37,17.5,50,1.033,-0.326
Phase One,A New Discovery,Tumble,3,cheapest,34.4,45.3,2.24,11.6,50,0.688,-0.218
Phase One,A New Discovery,Tumble,4,cheapest,25.8,34.0,1.68,8.7,50,0.516,-0.163
Phase One,A New Discovery,Zip,1,mean,189.4,179.6,6.71,66.4,100,1.894,0.098
Phase One,A New Discovery,Zip,2,mean,94.7,89.8,3.35,33.2,100,0.947,0.049
Phase One,A New Discovery,Zip,3,mean,63.1,59.9,2.24,22.1,100,0.631,0.033
Phase One,A New Discovery,Zip,4,mean,47.4,44.9,1.68,16.6,100,0.474,0.025
Phase One,A New Discovery,Zip,1,cheapest,180.0,135.9,6.58,60.5,100,1.800,0.441
Phase One,A New Discovery,Zip,2,cheapest,90.0,68.0,3.29,30.3,100,0.900,0.221
Phase One,A New Discovery,Zip,3,cheapest,60.0,45.3,2.19,20.2,100,0.600,0.147
Phase One,A New Discovery,Zip,4,cheapest,45.0,34.0,1.65,15.1,100,0.450,0.110
New World,Curiosities,Chonky,1,mean,126.7,254.3,6.78,53.5,50,2.533,-2.553
New World,Curiosities,Chonky,2,mean,63.3,127.2,3.39,26.8,50,1.267,-1.276
New World,Curiosities,Chonky,3,mean,42.2,84.8,2.26,17.8,50,0.844,-0.851
New World,Curiosities,Chonky,4,mean,31.7,63.6,1.70,13.4,50,0.633,-0.638
New World,Curiosities,Chonky,1,cheapest,108.6,135.9,6.49,36.7,50,2.172,-0.546
New World,Curiosities,Chonky,2,cheapest,54.3,68.0,3.25,18.4,50,1.086,-0.273
New World,Curiosities,Chonky,3,cheapest,36.2,45.3,2.16,12.2,50,0.724,-0.182
New World,Curiosities,Chonky,4,cheapest,27.1,34.0,1.62,9.2,50,0.543,-0.137
New World,Curiosities,Cruz,1,mean,166.5,254.3,7.28,69.8,50,3.331,-1.755
New World,Curiosities,Cruz,2,mean,83.3,127.2,3.64,34.9,50,1.665,-0.878
New World,Curiosities,Cruz,3,mean,55.5,84.8,2.43,23.3,50,1.110,-0.585
New World,Curiosities,Cruz,4,mean,41.6,63.6,1.82,17.5,50,0.833,-0.439
New World,Curiosities,Cruz,1,cheapest,141.8,135.9,6.80,47.8,50,2.836,0.118
New World,Curiosities,Cruz,2,cheapest,70.9,68.0,3.40,23.9,50,1.418,0.059
New World,Curiosities,Cruz,3,cheapest,47.3,45.3,2.27,15.9,50,0.945,0.039
New World,Curiosities,Cruz,4,cheapest,35.5,34.0,1.70,11.9,50,0.709,0.030
New World,Curiosities,Howler,1,mean,305.1,254.3,6.89,118.2,125,2.441,0.407
New World,Curiosities,Howler,2,mean,152.6,127.2,3.44,59.1,125,1.220,0.203
New World,Curiosities,Howler,3,mean,101.7,84.8,2.30,39.4,125,0.814,0.136
New World,Curiosities,Howler,4,mean,76.3,63.6,1.72,29.6,125,0.610,0.102
New World,Curiosities,Howler,1,cheapest,276.3,135.9,6.56,92.6,125,2.210,1.123
New World,Curiosities,Howler,2,cheapest,138.1,68.0,3.28,46.3,125,1.105,0.561
New World,Curiosities,Howler,3,cheapest,92.1,45.3,2.19,30.9,125,0.737,0.374
New World,Curiosities,Howler,4,cheapest,69.1,34.0,1.64,23.2,125,0.553,0.281
New World,Curiosities,Sandwave,1,mean,133.8,254.3,7.60,57.3,75,1.784,-1.607
New World,Curiosities,Sandwave,2,mean,66.9,127.2,3.80,28.7,75,0.892,-0.803
New World,Curiosities,Sandwave,3,mean,44.6,84.8,2.53,19.1,75,0.595,-0.536
New World,Curiosities,Sandwave,4,mean,33.5,63.6,1.90,14.3,75,0.446,-0.402
New World,Curiosities,Sandwave,1,cheapest,106.8,135.9,7.00,36.1,75,1.424,-0.388
New World,Curiosities,Sandwave,2,cheapest,53.4,68.0,3.50,18.1,75,0.712,-0.194
New World,Curiosities,Sandwave,3,cheapest,35.6,45.3,2.33,12.0,75,0.475,-0.129
New World,Curiosities,Sandwave,4,cheapest,26.7,34.0,1.75,9.0,75,0.356,-0.097
New World,Curiosities,Squiggle,1,mean,107.6,254.3,7.39,48.1,50,2.153,-2.933
New World,Curiosities,Squiggle,2,mean,53.8,127.2,3.69,24.0,50,1.076,-1.467
New World,Curiosities,Squiggle,3,mean,35.9,84.8,2.46,16.0,50,0.718,-0.978
New World,Curiosities,Squiggle,4,mean,26.9,63.6,1.85,12.0,50,0.538,-0.733
New World,Curiosities,Squiggle,1,cheapest,83.3,135.9,6.84,28.3,50,1.666,-1.052
New World,Curiosities,Squiggle,2,cheapest,41.7,68.0,3.42,14.1,50,0.833,-0.526
New World,Curiosities,Squiggle,3,cheapest,27.8,45.3,2.28,9.4,50,0.555,-0.351
New World,Curiosities,Squiggle,4,cheapest,20.8,34.0,1.71,7.1,50,0.417,-0.263
New World,Curiosities,Swoop,1,mean,193.0,254.3,7.99,82.0,110,1.754,-0.557
New World,Curiosities,Swoop,2,mean,96.5,127.2,4.00,41.0,110,0.877,-0.279
New World,Curiosities,Swoop,3,mean,64.3,84.8,2.66,27.3,110,0.585,-0.186
New World,Curiosities,Swoop,4,mean,48.2,63.6,2.00,20.5,110,0.439,-0.139
New World,Curiosities,Swoop,1,cheapest,161.0,135.9,7.24,54.2,110,1.464,0.228
New World,Curiosities,Swoop,2,cheapest,80.5,68.0,3.62,27.1,110,0.732,0.114
New World,Curiosities,Swoop,3,cheapest,53.7,45.3,2.41,18.1,110,0.488,0.076
New World,Curiosities,Swoop,4,cheapest,40.3,34.0,1.81,13.5,110,0.366,0.057
New World,Curiosities,Tumble,1,mean,126.9,254.3,7.12,54.9,50,2.538,-2.548
New World,Curiosities,Tumble,2,mean,63.4,127.2,3.56,27.5,50,1.269,-1.274
New World,Curiosities,Tumble,3,mean,42.3,84.8,2.37,18.3,50,0.846,-0.849
New World,Curiosities,Tumble,4,mean,31.7,63.6,1.78,13.7,50,0.634,-0.637
New World,Curiosities,Tumble,1,cheapest,102.8,135.9,6.70,34.8,50,2.056,-0.662
New World,Curiosities,Tumble,2,cheapest,51.4,68.0,3.35,17.4,50,1.028,-0.331
New World,Curiosities,Tumble,3,cheapest,34.3,45.3,2.23,11.6,50,0.685,-0.221
New World,Curiosities,Tumble,4,cheapest,25.7,34.0,1.67,8.7,50,0.514,-0.166
New World,Curiosities,Zip,1,mean,203.9,254.3,6.88,82.0,100,2.039,-0.504
New World,Curiosities,Zip,2,mean,102.0,127.2,3.44,41.0,100,1.020,-0.252
New World,Curiosities,Zip,3,mean,68.0,84.8,2.29,27.3,100,0.680,-0.168
New World,Curiosities,Zip,4,mean,51.0,63.6,1.72,20.5,100,0.510,-0.126
New World,Curiosities,Zip,1,cheapest,179.2,135.9,6.55,60.3,100,1.792,0.433
New World,Curiosities,Zip,2,cheapest,89.6,68.0,3.28,30.1,100,0.896,0.217
New World,Curiosities,Zip,3,cheapest,59.7,45.3,2.18,20.1,100,0.597,0.144
New World,Curiosities,Zip,4,cheapest,44.8,34.0,1.64,15.1,100,0.448,0.108
New World,Picking Up,Chonky,1,mean,132.4,338.0,6.87,51.5,50,2.647,-4.113
New World,Picking Up,Chonky,2,mean,66.2,169.0,3.44,25.8,50,1.324,-2.057
New World,Picking Up,Chonky,3,mean,44.1,112.7,2.29,17.2,50,0.882,-1.371
New World,Picking Up,Chonky,4,mean,33.1,84.5,1.72,12.9,50,0.662,-1.028
New World,Picking Up,Chonky,1,cheapest,112.3,169.9,6.55,38.1,50,2.246,-1.152
New World,Picking Up,Chonky,2,cheapest,56.1,84.9,3.28,19.0,50,1.123,-0.576
New World,Picking Up,Chonky,3,cheapest,37.4,56.6,2.18,12.7,50,0.749,-0.384
New World,Picking Up,Chonky,4,cheapest,28.1,42.5,1.64,9.5,50,0.561,-0.288
New World,Picking Up,Cruz,1,mean,177.2,338.0,7.47,71.1,50,3.544,-3.217
New World,Picking Up,Cruz,2,mean,88.6,169.0,3.73,35.5,50,1.772,-1.609
New World,Picking Up,Cruz,3,mean,59.1,112.7,2.49,23.7,50,1.181,-1.072
New World,Picking Up,Cruz,4,mean,44.3,84.5,1.87,17.8,50,0.886,-0.804
New World,Picking Up,Cruz,1,cheapest,147.4,169.9,6.91,49.8,50,2.948,-0.450
New World,Picking Up,Cruz,2,cheapest,73.7,84.9,3.46,24.9,50,1.474,-0.225
New World,Picking Up,Cruz,3,cheapest,49.1,56.6,2.30,16.6,50,0.983,-0.150
New World,Picking Up,Cruz,4,cheapest,36.8,42.5,1.73,12.4,50,0.737,-0.112
New World,Picking Up,Howler,1,mean,317.8,338.0,7.03,119.9,125,2.543,-0.162
New World,Picking Up,Howler,2,mean,158.9,169.0,3.52,59.9,125,1.271,-0.081
New World,Picking Up,Howler,3,mean,105.9,112.7,2.34,40.0,125,0.848,-0.054
New World,Picking Up,Howler,4,mean,79.5,84.5,1.76,30.0,125,0.636,-0.040
New World,Picking Up,Howler,1,cheapest,282.9,169.9,6.63,94.9,125,2.263,0.904
New World,Picking Up,Howler,2,cheapest,141.4,84.9,3.32,47.5,125,1.132,0.452
New World,Picking Up,Howler,3,cheapest,94.3,56.6,2.21,31.6,125,0.754,0.301
New World,Picking Up,Howler,4,cheapest,70.7,42.5,1.66,23.7,125,0.566,0.226
New World,Picking Up,Sandwave,1,mean,153.4,338.0,8.17,71.3,75,2.045,-2.462
New World,Picking Up,Sandwave,2,mean,76.7,169.0,4.09,35.6,75,1.022,-1.231
New World,Picking Up,Sandwave,3,mean,51.1,112.7,2.72,23.8,75,0.682,-0.821
New World,Picking Up,Sandwave,4,mean,38.3,84.5,2.04,17.8,75,0.511,-0.616
New World,Picking Up,Sandwave,1,cheapest,113.7,169.9,7.17,38.6,75,1.516,-0.749
New World,Picking Up,Sandwave,2,cheapest,56.9,84.9,3.58,19.3,75,0.758,-0.374
New World,Picking Up,Sandwave,3,cheapest,37.9,56.6,2.39,12.9,75,0.505,-0.250
New World,Picking Up,Sandwave,4,cheapest,28.4,42.5,1.79,9.6,75,0.379,-0.187
New World,Picking Up,Squiggle,1,mean,123.2,338.0,7.79,57.6,50,2.465,-4.296
New World,Picking Up,Squiggle,2,mean,61.6,169.0,3.89,28.8,50,1.232,-2.148
New World,Picking Up,Squiggle,3,mean,41.1,112.7,2.60,19.2,50,0.822,-1.432
New World,Picking Up,Squiggle,4,mean,30.8,84.5,1.95,14.4,50,0.616,-1.074
New World,Picking Up,Squiggle,1,cheapest,89.2,169.9,6.97,30.4,50,1.785,-1.613
New World,Picking Up,Squiggle,2,cheapest,44.6,84.9,3.48,15.2,50,0.892,-0.806
New World,Picking Up,Squiggle,3,cheapest,29.7,56.6,2.32,10.1,50,0.595,-0.538
New World,Picking Up,Squiggle,4,cheapest,22.3,42.5,1.74,7.6,50,0.446,-0.403
New World,Picking Up,Swoop,1,mean,208.5,338.0,8.32,86.1,110,1.895,-1.178
New World,Picking Up,Swoop,2,mean,104.2,169.0,4.16,43.0,110,0.948,-0.589
New World,Picking Up,Swoop,3,mean,69.5,112.7,2.77,28.7,110,0.632,-0.393
New World,Picking Up,Swoop,4,mean,52.1,84.5,2.08,21.5,110,0.474,-0.294
New World,Picking Up,Swoop,1,cheapest,168.5,169.9,7.42,56.8,110,1.531,-0.013
New World,Picking Up,Swoop,2,cheapest,84.2,84.9,3.71,28.4,110,0.766,-0.006
New World,Picking Up,Swoop,3,cheapest,56.2,56.6,2.47,18.9,110,0.510,-0.004
New World,Picking Up,Swoop,4,cheapest,42.1,42.5,1.86,14.2,110,0.383,-0.003
New World,Picking Up,Tumble,1,mean,141.5,338.0,7.38,62.7,50,2.830,-3.931
New World,Picking Up,Tumble,2,mean,70.7,169.0,3.69,31.3,50,1.415,-1.965
New World,Picking Up,Tumble,3,mean,47.2,112.7,2.46,20.9,50,0.943,-1.310
New World,Picking Up,Tumble,4,mean,35.4,84.5,1.84,15.7,50,0.707,-0.983
New World,Picking Up,Tumble,1,cheapest,108.8,169.9,6.81,36.9,50,2.176,-1.221
New World,Picking Up,Tumble,2,cheapest,54.4,84.9,3.40,18.5,50,1.088,-0.611
New World,Picking Up,Tumble,3,cheapest,36.3,56.6,2.27,12.3,50,0.725,-0.407
New World,Picking Up,Tumble,4,cheapest,27.2,42.5,1.70,9.2,50,0.544,-0.305
New World,Picking Up,Zip,1,mean,215.6,338.0,7.03,84.7,100,2.156,-1.225
New World,Picking Up,Zip,2,mean,107.8,169.0,3.52,42.4,100,1.078,-0.612
New World,Picking Up,Zip,3,mean,71.9,112.7,2.34,28.2,100,0.719,-0.408
New World,Picking Up,Zip,4,mean,53.9,84.5,1.76,21.2,100,0.539,-0.306
New World,Picking Up,Zip,1,cheapest,185.0,169.9,6.63,62.3,100,1.850,0.151
New World,Picking Up,Zip,2,cheapest,92.5,84.9,3.32,31.2,100,0.925,0.076
New World,Picking Up,Zip,3,cheapest,61.7,56.6,2.21,20.8,100,0.617,0.050
New World,Picking Up,Zip,4,cheapest,46.2,42.5,1.66,15.6,100,0.462,0.038
New World,Grand Entrance,Chonky,1,mean,136.6,317.0,6.96,62.7,50,2.733,-3.607
New World,Grand Entrance,Chonky,2,mean,68.3,158.5,3.48,31.4,50,1.366,-1.803
New World,Grand Entrance,Chonky,3,mean,45.5,105.7,2.32,20.9,50,0.911,-1.202
New World,Grand Entrance,Chonky,4,mean,34.2,79.2,1.74,15.7,50,0.683,-0.902
New World,Grand Entrance,Chonky,1,cheapest,101.6,81.5,6.37,34.2,50,2.032,0.402
New World,Grand Entrance,Chonky,2,cheapest,50.8,40.7,3.19,17.1,50,1.016,0.201
New World,Grand Entrance,Chonky,3,cheapest,33.9,27.2,2.12,11.4,50,0.677,0.134
New World,Grand Entrance,Chonky,4,cheapest,25.4,20.4,1.59,8.5,50,0.508,0.100
New World,Grand Entrance,Cruz,1,mean,179.9,317.0,7.56,82.2,50,3.598,-2.741
New World,Grand Entrance,Cruz,2,mean,90.0,158.5,3.78,41.1,50,1.799,-1.371
New World,Grand Entrance,Cruz,3,mean,60.0,105.7,2.52,27.4,50,1.199,-0.914
New World,Grand Entrance,Cruz,4,mean,45.0,79.2,1.89,20.6,50,0.900,-0.685
New World,Grand Entrance,Cruz,1,cheapest,132.2,81.5,6.61,44.4,50,2.644,1.014
New World,Grand Entrance,Cruz,2,cheapest,66.1,40.7,3.30,22.2,50,1.322,0.507
New World,Grand Entrance,Cruz,3,cheapest,44.1,27.2,2.20,14.8,50,0.881,0.338
New World,Grand Entrance,Cruz,4,cheapest,33.0,20.4,1.65,11.1,50,0.661,0.254
New World,Grand Entrance,Howler,1,mean,320.9,317.0,7.08,132.7,125,2.567,0.031
New World,Grand Entrance,Howler,2,mean,160.4,158.5,3.54,66.4,125,1.284,0.016
New World,Grand Entrance,Howler,3,mean,107.0,105.7,2.36,44.2,125,0.856,0.010
New World,Grand Entrance,Howler,4,mean,80.2,79.2,1.77,33.2,125,0.642,0.008
New World,Grand Entrance,Howler,1,cheapest,264.8,81.5,6.42,88.6,125,2.119,1.467
New World,Grand Entrance,Howler,2,cheapest,132.4,40.7,3.21,44.3,125,1.059,0.733
New World,Grand Entrance,Howler,3,cheapest,88.3,27.2,2.14,29.5,125,0.706,0.489
New World,Grand Entrance,Howler,4,cheapest,66.2,20.4,1.61,22.2,125,0.530,0.367
New World,Grand Entrance,Sandwave,1,mean,146.3,317.0,7.86,70.1,75,1.951,-2.275
New World,Grand Entrance,Sandwave,2,mean,73.2,158.5,3.93,35.1,75,0.976,-1.137
New World,Grand Entrance,Sandwave,3,mean,48.8,105.7,2.62,23.4,75,0.650,-0.758
New World,Grand Entrance,Sandwave,4,mean,36.6,79.2,1.97,17.5,75,0.488,-0.569
New World,Grand Entrance,Sandwave,1,cheapest,97.5,81.5,6.81,32.8,75,1.301,0.214
New World,Grand Entrance,Sandwave,2,cheapest,48.8,40.7,3.41,16.4,75,0.650,0.107
New World,Grand Entrance,Sandwave,3,cheapest,32.5,27.2,2.27,10.9,75,0.434,0.071
New World,Grand Entrance,Sandwave,4,cheapest,24.4,20.4,1.70,8.2,75,0.325,0.054
New World,Grand Entrance,Squiggle,1,mean,119.2,317.0,7.62,59.7,50,2.385,-3.955
New World,Grand Entrance,Squiggle,2,mean,59.6,158.5,3.81,29.9,50,1.192,-1.977
New World,Grand Entrance,Squiggle,3,mean,39.7,105.7,2.54,19.9,50,0.795,-1.318
New World,Grand Entrance,Squiggle,4,mean,29.8,79.2,1.91,14.9,50,0.596,-0.989
New World,Grand Entrance,Squiggle,1,cheapest,74.9,81.5,6.71,25.3,50,1.498,-0.131
New World,Grand Entrance,Squiggle,2,cheapest,37.5,40.7,3.35,12.6,50,0.749,-0.066
New World,Grand Entrance,Squiggle,3,cheapest,25.0,27.2,2.24,8.4,50,0.499,-0.044
New World,Grand Entrance,Squiggle,4,cheapest,18.7,20.4,1.68,6.3,50,0.375,-0.033
New World,Grand Entrance,Swoop,1,mean,210.0,317.0,8.42,97.8,110,1.909,-0.972
New World,Grand Entrance,Swoop,2,mean,105.0,158.5,4.21,48.9,110,0.955,-0.486
New World,Grand Entrance,Swoop,3,mean,70.0,105.7,2.81,32.6,110,0.636,-0.324
New World,Grand Entrance,Swoop,4,mean,52.5,79.2,2.10,24.5,110,0.477,-0.243
New World,Grand Entrance,Swoop,1,cheapest,148.8,81.5,6.94,49.9,110,1.353,0.612
New World,Grand Entrance,Swoop,2,cheapest,74.4,40.7,3.47,25.0,110,0.676,0.306
New World,Grand Entrance,Swoop,3,cheapest,49.6,27.2,2.31,16.6,110,0.451,0.204
New World,Grand Entrance,Swoop,4,cheapest,37.2,20.4,1.74,12.5,110,0.338,0.153
New World,Grand Entrance,Tumble,1,mean,139.1,317.0,7.34,66.8,50,2.783,-3.557
New World,Grand Entrance,Tumble,2,mean,69.6,158.5,3.67,33.4,50,1.391,-1.778
New World,Grand Entrance,Tumble,3,mean,46.4,105.7,2.45,22.3,50,0.928,-1.186
New World,Grand Entrance,Tumble,4,mean,34.8,79.2,1.83,16.7,50,0.696,-0.889
New World,Grand Entrance,Tumble,1,cheapest,93.4,81.5,6.54,31.5,50,1.868,0.238
New World,Grand Entrance,Tumble,2,cheapest,46.7,40.7,3.27,15.7,50,0.934,0.119
New World,Grand Entrance,Tumble,3,cheapest,31.1,27.2,2.18,10.5,50,0.623,0.079
New World,Grand Entrance,Tumble,4,cheapest,23.3,20.4,1.64,7.9,50,0.467,0.060
New World,Grand Entrance,Zip,1,mean,217.2,317.0,7.07,94.4,100,2.172,-0.998
New World,Grand Entrance,Zip,2,mean,108.6,158.5,3.54,47.2,100,1.086,-0.499
New World,Grand Entrance,Zip,3,mean,72.4,105.7,2.36,31.5,100,0.724,-0.333
New World,Grand Entrance,Zip,4,mean,54.3,79.2,1.77,23.6,100,0.543,-0.249
New World,Grand Entrance,Zip,1,cheapest,169.4,81.5,6.42,56.8,100,1.694,0.879
New World,Grand Entrance,Zip,2,cheapest,84.7,40.7,3.21,28.4,100,0.847,0.440
New World,Grand Entrance,Zip,3,cheapest,56.5,27.2,2.14,18.9,100,0.565,0.293
New World,Grand Entrance,Zip,4,cheapest,42.4,20.4,1.60,14.2,100,0.424,0.220
New World,The View,Chonky,1,mean,174.0,406.6,9.13,53.1,50,3.480,-4.651
New World,The View,Chonky,2,mean,87.0,203.3,4.57,26.6,50,1.740,-2.326
New World,The View,Chonky,3,mean,58.0,135.5,3.04,17.7,50,1.160,-1.550
New World,The View,Chonky,4,mean,43.5,101.6,2.28,13.3,50,0.870,-1.163
New World,The View,Chonky,1,cheapest,140.9,163.0,8.57,35.6,50,2.818,-0.441
New World,The View,Chonky,2,cheapest,70.5,81.5,4.29,17.8,50,1.409,-0.221
New World,The View,Chonky,3,cheapest,47.0,54.3,2.86,11.9,50,0.939,-0.147
New World,The View,Chonky,4,cheapest,35.2,40.7,2.14,8.9,50,0.705,-0.110
New World,The View,Cruz,1,mean,230.8,406.6,9.87,71.6,50,4.615,-3.517
New World,The View,Cruz,2,mean,115.4,203.3,4.94,35.8,50,2.308,-1.758
New World,The View,Cruz,3,mean,76.9,135.5,3.29,23.9,50,1.538,-1.172
New World,The View,Cruz,4,mean,57.7,101.6,2.47,17.9,50,1.154,-0.879
New World,The View,Cruz,1,cheapest,184.7,163.0,8.95,46.5,50,3.694,0.435
New World,The View,Cruz,2,cheapest,92.3,81.5,4.47,23.3,50,1.847,0.217
New World,The View,Cruz,3,cheapest,61.6,54.3,2.98,15.5,50,1.231,0.145
New World,The View,Cruz,4,cheapest,46.2,40.7,2.24,11.6,50,0.923,0.109
New World,The View,Howler,1,mean,417.4,406.6,9.31,120.6,125,3.339,0.086
New World,The View,Howler,2,mean,208.7,203.3,4.65,60.3,125,1.670,0.043
New World,The View,Howler,3,mean,139.1,135.5,3.10,40.2,125,1.113,0.029
New World,The View,Howler,4,mean,104.3,101.6,2.33,30.2,125,0.835,0.022
New World,The View,Howler,1,cheapest,363.0,163.0,8.67,91.1,125,2.904,1.600
New World,The View,Howler,2,cheapest,181.5,81.5,4.33,45.6,125,1.452,0.800
New World,The View,Howler,3,cheapest,121.0,54.3,2.89,30.4,125,0.968,0.533
New World,The View,Howler,4,cheapest,90.7,40.7,2.17,22.8,125,0.726,0.400
New World,The View,Sandwave,1,mean,191.2,406.6,10.48,65.3,75,2.549,-2.872
New World,The View,Sandwave,2,mean,95.6,203.3,5.24,32.7,75,1.275,-1.436
New World,The View,Sandwave,3,mean,63.7,135.5,3.49,21.8,75,0.850,-0.957
New World,The View,Sandwave,4,mean,47.8,101.6,2.62,16.3,75,0.637,-0.718
New World,The View,Sandwave,1,cheapest,142.5,163.0,9.40,36.0,75,1.901,-0.272
New World,The View,Sandwave,2,cheapest,71.3,81.5,4.70,18.0,75,0.950,-0.136
New World,The View,Sandwave,3,cheapest,47.5,54.3,3.13,12.0,75,0.634,-0.091
New World,The View,Sandwave,4,cheapest,35.6,40.7,2.35,9.0,75,0.475,-0.068
New World,The View,Squiggle,1,mean,153.9,406.6,10.05,53.5,50,3.078,-5.054
New World,The View,Squiggle,2,mean,76.9,203.3,5.03,26.8,50,1.539,-2.527
New World,The View,Squiggle,3,mean,51.3,135.5,3.35,17.8,50,1.026,-1.685
New World,The View,Squiggle,4,mean,38.5,101.6,2.51,13.4,50,0.769,-1.264
New World,The View,Squiggle,1,cheapest,110.4,163.0,9.18,28.0,50,2.207,-1.052
New World,The View,Squiggle,2,cheapest,55.2,81.5,4.59,14.0,50,1.104,-0.526
New World,The View,Squiggle,3,cheapest,36.8,54.3,3.06,9.3,50,0.736,-0.351
New World,The View,Squiggle,4,cheapest,27.6,40.7,2.29,7.0,50,0.552,-0.263
New World,The View,Swoop,1,mean,269.3,406.6,10.93,85.5,110,2.449,-1.248
New World,The View,Swoop,2,mean,134.7,203.3,5.47,42.7,110,1.224,-0.624
New World,The View,Swoop,3,mean,89.8,135.5,3.64,28.5,110,0.816,-0.416
New World,The View,Swoop,4,mean,67.3,101.6,2.73,21.4,110,0.612,-0.312
New World,The View,Swoop,1,cheapest,209.9,163.0,9.50,52.8,110,1.908,0.426
New World,The View,Swoop,2,cheapest,104.9,81.5,4.75,26.4,110,0.954,0.213
New World,The View,Swoop,3,cheapest,70.0,54.3,3.17,17.6,110,0.636,0.142
New World,The View,Swoop,4,cheapest,52.5,40.7,2.37,13.2,110,0.477,0.107
New World,The View,Tumble,1,mean,180.1,406.6,9.68,60.5,50,3.602,-4.530
New World,The View,Tumble,2,mean,90.0,203.3,4.84,30.2,50,1.801,-2.265
New World,The View,Tumble,3,mean,60.0,135.5,3.23,20.2,50,1.201,-1.510
New World,The View,Tumble,4,mean,45.0,101.6,2.42,15.1,50,0.900,-1.132
New World,The View,Tumble,1,cheapest,134.6,163.0,8.89,34.0,50,2.692,-0.567
New World,The View,Tumble,2,cheapest,67.3,81.5,4.44,17.0,50,1.346,-0.283
New World,The View,Tumble,3,cheapest,44.9,54.3,2.96,11.3,50,0.897,-0.189
New World,The View,Tumble,4,cheapest,33.7,40.7,2.22,8.5,50,0.673,-0.142
New World,The View,Zip,1,mean,281.4,406.6,9.30,84.8,100,2.814,-1.252
New World,The View,Zip,2,mean,140.7,203.3,4.65,42.4,100,1.407,-0.626
New World,The View,Zip,3,mean,93.8,135.5,3.10,28.3,100,0.938,-0.417
New World,The View,Zip,4,mean,70.3,101.6,2.33,21.2,100,0.703,-0.313
New World,The View,Zip,1,cheapest,234.8,163.0,8.66,59.1,100,2.348,0.718
New World,The View,Zip,2,cheapest,117.4,81.5,4.33,29.5,100,1.174,0.359
New World,The View,Zip,3,cheapest,78.3,54.3,2.89,19.7,100,0.783,0.239
New World,The View,Zip,4,cheapest,58.7,40.7,2.17,14.8,100,0.587,0.180
New World,Reminisce,Chonky,1,mean,138.1,354.7,6.98,53.1,50,2.762,-4.332
New World,Reminisce,Chonky,2,mean,69.1,177.4,3.49,26.6,50,1.381,-2.166
New World,Reminisce,Chonky,3,mean,46.0,118.2,2.33,17.7,50,0.921,-1.444
New World,Reminisce,Chonky,4,mean,34.5,88.7,1.75,13.3,50,0.691,-1.083
New World,Reminisce,Chonky,1,cheapest,105.4,122.2,6.44,35.6,50,2.109,-0.336
New World,Reminisce,Chonky,2,cheapest,52.7,61.1,3.22,17.8,50,1.054,-0.168
New World,Reminisce,Chonky,3,cheapest,35.1,40.7,2.15,11.9,50,0.703,-0.112
New World,Reminisce,Chonky,4,cheapest,26.4,30.6,1.61,8.9,50,0.527,-0.084
New World,Reminisce,Cruz,1,mean,183.5,354.7,7.62,71.7,50,3.670,-3.425
New World,Reminisce,Cruz,2,mean,91.7,177.4,3.81,35.8,50,1.835,-1.712
New World,Reminisce,Cruz,3,mean,61.2,118.2,2.54,23.9,50,1.223,-1.142
New World,Reminisce,Cruz,4,mean,45.9,88.7,1.91,17.9,50,0.917,-0.856
New World,Reminisce,Cruz,1,cheapest,138.4,122.2,6.72,46.6,50,2.768,0.323
New World,Reminisce,Cruz,2,cheapest,69.2,61.1,3.36,23.3,50,1.384,0.162
New World,Reminisce,Cruz,3,cheapest,46.1,40.7,2.24,15.5,50,0.923,0.108
New World,Reminisce,Cruz,4,cheapest,34.6,30.6,1.68,11.7,50,0.692,0.081
New World,Reminisce,Howler,1,mean,325.3,354.7,7.13,120.7,125,2.603,-0.235
New World,Reminisce,Howler,2,mean,162.7,177.4,3.57,60.4,125,1.301,-0.118
New World,Reminisce,Howler,3,mean,108.4,118.2,2.38,40.2,125,0.868,-0.078
New World,Reminisce,Howler,4,mean,81.3,88.7,1.78,30.2,125,0.651,-0.059
New World,Reminisce,Howler,1,cheapest,272.2,122.2,6.51,91.2,125,2.177,1.200
New World,Reminisce,Howler,2,cheapest,136.1,61.1,3.25,45.6,125,1.089,0.600
New World,Reminisce,Howler,3,cheapest,90.7,40.7,2.17,30.4,125,0.726,0.400
New World,Reminisce,Howler,4,cheapest,68.0,30.6,1.63,22.8,125,0.544,0.300
New World,Reminisce,Sandwave,1,mean,154.1,354.7,8.10,65.4,75,2.054,-2.676
New World,Reminisce,Sandwave,2,mean,77.0,177.4,4.05,32.7,75,1.027,-1.338
New World,Reminisce,Sandwave,3,mean,51.4,118.2,2.70,21.8,75,0.685,-0.892
New World,Reminisce,Sandwave,4,mean,38.5,88.7,2.02,16.3,75,0.514,-0.669
New World,Reminisce,Sandwave,1,cheapest,106.7,122.2,7.06,36.1,75,1.422,-0.207
New World,Reminisce,Sandwave,2,cheapest,53.3,61.1,3.53,18.0,75,0.711,-0.104
New World,Reminisce,Sandwave,3,cheapest,35.6,40.7,2.35,12.0,75,0.474,-0.069
New World,Reminisce,Sandwave,4,cheapest,26.7,30.6,1.77,9.0,75,0.356,-0.052
New World,Reminisce,Squiggle,1,mean,125.1,354.7,7.76,53.6,50,2.502,-4.593
New World,Reminisce,Squiggle,2,mean,62.5,177.4,3.88,26.8,50,1.251,-2.296
New World,Reminisce,Squiggle,3,mean,41.7,118.2,2.59,17.9,50,0.834,-1.531
New World,Reminisce,Squiggle,4,mean,31.3,88.7,1.94,13.4,50,0.625,-1.148
New World,Reminisce,Squiggle,1,cheapest,82.5,122.2,6.90,28.0,50,1.650,-0.794
New World,Reminisce,Squiggle,2,cheapest,41.3,61.1,3.45,14.0,50,0.825,-0.397
New World,Reminisce,Squiggle,3,cheapest,27.5,40.7,2.30,9.3,50,0.550,-0.265
New World,Reminisce,Squiggle,4,cheapest,20.6,30.6,1.72,7.0,50,0.413,-0.199
New World,Reminisce,Swoop,1,mean,215.5,354.7,8.53,85.6,110,1.959,-1.266
New World,Reminisce,Swoop,2,mean,107.7,177.4,4.27,42.8,110,0.980,-0.633
New World,Reminisce,Swoop,3,mean,71.8,118.2,2.84,28.5,110,0.653,-0.422
New World,Reminisce,Swoop,4,mean,53.9,88.7,2.13,21.4,110,0.490,-0.316
New World,Reminisce,Swoop,1,cheapest,157.4,122.2,7.14,53.0,110,1.431,0.320
New World,Reminisce,Swoop,2,cheapest,78.7,61.1,3.57,26.5,110,0.715,0.160
New World,Reminisce,Swoop,3,cheapest,52.5,40.7,2.38,17.7,110,0.477,0.107
New World,Reminisce,Swoop,4,cheapest,39.3,30.6,1.78,13.2,110,0.358,0.080
New World,Reminisce,Tumble,1,mean,145.0,354.7,7.44,60.5,50,2.899,-4.196
New World,Reminisce,Tumble,2,mean,72.5,177.4,3.72,30.3,50,1.450,-2.098
New World,Reminisce,Tumble,3,mean,48.3,118.2,2.48,20.2,50,0.966,-1.399
New World,Reminisce,Tumble,4,mean,36.2,88.7,1.86,15.1,50,0.725,-1.049
New World,Reminisce,Tumble,1,cheapest,100.7,122.2,6.67,34.1,50,2.014,-0.430
New World,Reminisce,Tumble,2,cheapest,50.4,61.1,3.34,17.0,50,1.007,-0.215
New World,Reminisce,Tumble,3,cheapest,33.6,40.7,2.22,11.4,50,0.671,-0.143
New World,Reminisce,Tumble,4,cheapest,25.2,30.6,1.67,8.5,50,0.504,-0.108
New World,Reminisce,Zip,1,mean,221.4,354.7,7.13,84.9,100,2.214,-1.333
New World,Reminisce,Zip,2,mean,110.7,177.4,3.56,42.5,100,1.107,-0.667
New World,Reminisce,Zip,3,mean,73.8,118.2,2.38,28.3,100,0.738,-0.444
New World,Reminisce,Zip,4,mean,55.4,88.7,1.78,21.2,100,0.554,-0.333
New World,Reminisce,Zip,1,cheapest,175.9,122.2,6.51,59.1,100,1.759,0.537
New World,Reminisce,Zip,2,cheapest,88.0,61.1,3.25,29.6,100,0.880,0.269
New World,Reminisce,Zip,3,cheapest,58.6,40.7,2.17,19.7,100,0.586,0.179
New World,Reminisce,Zip,4,cheapest,44.0,30.6,1.63,14.8,100,0.440,0.134
Somnambulist Station,Switchyard,Chonky,1,mean,180.4,167.0,10.75,38.7,50,3.608,0.268
Somnambulist Station,Switchyard,Chonky,2,mean,90.2,83.5,5.38,19.3,50,1.804,0.134
Somnambulist Station,Switchyard,Chonky,3,mean,60.1,55.7,3.58,12.9,50,1.203,0.089
Somnambulist Station,Switchyard,Chonky,4,mean,45.1,41.8,2.69,9.7,50,0.902,0.067
Somnambulist Station,Switchyard,Chonky,1,cheapest,173.5,91.5,10.64,34.9,50,3.470,1.640
Somnambulist Station,Switchyard,Chonky,2,cheapest,86.7,45.8,5.32,17.4,50,1.735,0.820
Somnambulist Station,Switchyard,Chonky,3,cheapest,57.8,30.5,3.55,11.6,50,1.157,0.547
Somnambulist Station,Switchyard,Chonky,4,cheapest,43.4,22.9,2.66,8.7,50,0.867,0.410
Somnambulist Station,Switchyard,Cruz,1,mean,232.0,167.0,11.19,50.7,50,4.639,1.299
Somnambulist Station,Switchyard,Cruz,2,mean,116.0,83.5,5.60,25.3,50,2.320,0.649
Somnambulist Station,Switchyard,Cruz,3,mean,77.3,55.7,3.73,16.9,50,1.546,0.433
Somnambulist Station,Switchyard,Cruz,4,mean,58.0,41.8,2.80,12.7,50,1.160,0.325
Somnambulist Station,Switchyard,Cruz,1,cheapest,220.8,91.5,10.99,44.3,50,4.415,2.585
Somnambulist Station,Switchyard,Cruz,2,cheapest,110.4,45.8,5.50,22.2,50,2.208,1.293
Somnambulist Station,Switchyard,Cruz,3,cheapest,73.6,30.5,3.66,14.8,50,1.472,0.862
Somnambulist Station,Switchyard,Cruz,4,cheapest,55.2,22.9,2.75,11.1,50,1.104,0.646
Somnambulist Station,Switchyard,Howler,1,mean,454.3,167.0,10.82,95.9,125,3.634,2.298
Somnambulist Station,Switchyard,Howler,2,mean,227.2,83.5,5.41,47.9,125,1.817,1.149
Somnambulist Station,Switchyard,Howler,3,mean,151.4,55.7,3.61,32.0,125,1.211,0.766
Somnambulist Station,Switchyard,Howler,4,mean,113.6,41.8,2.70,24.0,125,0.909,0.575
Somnambulist Station,Switchyard,Howler,1,cheapest,441.1,91.5,10.67,88.4,125,3.529,2.797
Somnambulist Station,Switchyard,Howler,2,cheapest,220.5,45.8,5.33,44.2,125,1.764,1.398
Somnambulist Station,Switchyard,Howler,3,cheapest,147.0,30.5,3.56,29.5,125,1.176,0.932
Somnambulist Station,Switchyard,Howler,4,cheapest,110.3,22.9,2.67,22.1,125,0.882,0.699
Somnambulist Station,Switchyard,Sandwave,1,mean,168.1,167.0,11.30,42.2,75,2.241,0.014
Somnambulist Station,Switchyard,Sandwave,2,mean,84.0,83.5,5.65,21.1,75,1.121,0.007
Somnambulist Station,Switchyard,Sandwave,3,mean,56.0,55.7,3.77,14.1,75,0.747,0.005
Somnambulist Station,Switchyard,Sandwave,4,mean,42.0,41.8,2.83,10.6,75,0.560,0.004
Somnambulist Station,Switchyard,Sandwave,1,cheapest,151.7,91.5,10.89,30.5,75,2.023,0.803
Somnambulist Station,Switchyard,Sandwave,2,cheapest,75.9,45.8,5.44,15.3,75,1.012,0.402
Somnambulist Station,Switchyard,Sandwave,3,cheapest,50.6,30.5,3.63,10.2,75,0.674,0.268
Somnambulist Station,Switchyard,Sandwave,4,cheapest,37.9,22.9,2.72,7.6,75,0.506,0.201
Somnambulist Station,Switchyard,Squiggle,1,mean,131.6,167.0,11.21,33.2,50,2.633,-0.708
Somnambulist Station,Switchyard,Squiggle,2,mean,65.8,83.5,5.61,16.6,50,1.316,-0.354
Somnambulist Station,Switchyard,Squiggle,3,mean,43.9,55.7,3.74,11.1,50,0.878,-0.236
Somnambulist Station,Switchyard,Squiggle,4,mean,32.9,41.8,2.80,8.3,50,0.658,-0.177
Somnambulist Station,Switchyard,Squiggle,1,cheapest,117.9,91.5,10.91,23.8,50,2.358,0.528
Somnambulist Station,Switchyard,Squiggle,2,cheapest,59.0,45.8,5.45,11.9,50,1.179,0.264
Somnambulist Station,Switchyard,Squiggle,3,cheapest,39.3,30.5,3.64,7.9,50,0.786,0.176
Somnambulist Station,Switchyard,Squiggle,4,cheapest,29.5,22.9,2.73,5.9,50,0.590,0.132
Somnambulist Station,Switchyard,Swoop,1,mean,260.6,167.0,11.83,58.3,110,2.369,0.851
Somnambulist Station,Switchyard,Swoop,2,mean,130.3,83.5,5.92,29.2,110,1.184,0.425
Somnambulist Station,Switchyard,Swoop,3,mean,86.9,55.7,3.94,19.4,110,0.790,0.284
Somnambulist Station,Switchyard,Swoop,4,mean,65.1,41.8,2.96,14.6,110,0.592,0.213
Somnambulist Station,Switchyard,Swoop,1,cheapest,245.2,91.5,11.50,49.2,110,2.229,1.397
Somnambulist Station,Switchyard,Swoop,2,cheapest,122.6,45.8,5.75,24.6,110,1.115,0.699
Somnambulist Station,Switchyard,Swoop,3,cheapest,81.7,30.5,3.83,16.4,110,0.743,0.466
Somnambulist Station,Switchyard,Swoop,4,cheapest,61.3,22.9,2.87,12.3,110,0.557,0.349
Somnambulist Station,Switchyard,Tumble,1,mean,163.5,167.0,10.98,39.1,50,3.270,-0.071
Somnambulist Station,Switchyard,Tumble,2,mean,81.8,83.5,5.49,19.5,50,1.635,-0.035
Somnambulist Station,Switchyard,Tumble,3,mean,54.5,55.7,3.66,13.0,50,1.090,-0.024
Somnambulist Station,Switchyard,Tumble,4,mean,40.9,41.8,2.75,9.8,50,0.818,-0.018
Somnambulist Station,Switchyard,Tumble,1,cheapest,150.0,91.5,10.76,30.2,50,3.000,1.170
Somnambulist Station,Switchyard,Tumble,2,cheapest,75.0,45.8,5.38,15.1,50,1.500,0.585
Somnambulist Station,Switchyard,Tumble,3,cheapest,50.0,30.5,3.59,10.1,50,1.000,0.390
Somnambulist Station,Switchyard,Tumble,4,cheapest,37.5,22.9,2.69,7.5,50,0.750,0.293
Somnambulist Station,Switchyard,Zip,1,mean,293.2,167.0,10.81,63.4,100,2.932,1.262
Somnambulist Station,Switchyard,Zip,2,mean,146.6,83.5,5.41,31.7,100,1.466,0.631
Somnambulist Station,Switchyard,Zip,3,mean,97.7,55.7,3.60,21.1,100,0.977,0.421
Somnambulist Station,Switchyard,Zip,4,mean,73.3,41.8,2.70,15.9,100,0.733,0.315
Somnambulist Station,Switchyard,Zip,1,cheapest,281.3,91.5,10.67,56.4,100,2.813,1.898
Somnambulist Station,Switchyard,Zip,2,cheapest,140.7,45.8,5.33,28.2,100,1.407,0.949
Somnambulist Station,Switchyard,Zip,3,cheapest,93.8,30.5,3.56,18.8,100,0.938,0.633
Somnambulist Station,Switchyard,Zip,4,cheapest,70.3,22.9,2.67,14.1,100,0.703,0.475
Somnambulist Station,Last Light Boogie,Chonky,1,mean,225.8,300.5,13.07,44.0,50,4.516,-1.494
Somnambulist Station,Last Light Boogie,Chonky,2,mean,112.9,150.2,6.53,22.0,50,2.258,-0.747
Somnambulist Station,Last Light Boogie,Chonky,3,mean,75.3,100.2,4.36,14.7,50,1.505,-0.498
Somnambulist Station,Last Light Boogie,Chonky,4,mean,56.5,75.1,3.27,11.0,50,1.129,-0.373
Somnambulist Station,Last Light Boogie,Chonky,1,cheapest,212.2,161.1,12.85,36.5,50,4.243,1.021
Somnambulist Station,Last Light Boogie,Chonky,2,cheapest,106.1,80.6,6.42,18.2,50,2.122,0.511
Somnambulist Station,Last Light Boogie,Chonky,3,cheapest,70.7,53.7,4.28,12.2,50,1.414,0.340
Somnambulist Station,Last Light Boogie,Chonky,4,cheapest,53.0,40.3,3.21,9.1,50,1.061,0.255
Somnambulist Station,Last Light Boogie,Cruz,1,mean,293.3,300.5,13.73,56.6,50,5.866,-0.144
Somnambulist Station,Last Light Boogie,Cruz,2,mean,146.7,150.2,6.86,28.3,50,2.933,-0.072
Somnambulist Station,Last Light Boogie,Cruz,3,mean,97.8,100.2,4.58,18.9,50,1.955,-0.048
Somnambulist Station,Last Light Boogie,Cruz,4,mean,73.3,75.1,3.43,14.2,50,1.467,-0.036
Somnambulist Station,Last Light Boogie,Cruz,1,cheapest,271.8,161.1,13.33,47.2,50,5.436,2.214
Somnambulist Station,Last Light Boogie,Cruz,2,cheapest,135.9,80.6,6.66,23.6,50,2.718,1.107
Somnambulist Station,Last Light Boogie,Cruz,3,cheapest,90.6,53.7,4.44,15.7,50,1.812,0.738
Somnambulist Station,Last Light Boogie,Cruz,4,cheapest,67.9,40.3,3.33,11.8,50,1.359,0.553
Somnambulist Station,Last Light Boogie,Howler,1,mean,563.1,300.5,13.19,102.8,125,4.505,2.101
Somnambulist Station,Last Light Boogie,Howler,2,mean,281.5,150.2,6.60,51.4,125,2.252,1.050
Somnambulist Station,Last Light Boogie,Howler,3,mean,187.7,100.2,4.40,34.3,125,1.502,0.700
Somnambulist Station,Last Light Boogie,Howler,4,mean,140.8,75.1,3.30,25.7,125,1.126,0.525
Somnambulist Station,Last Light Boogie,Howler,1,cheapest,537.6,161.1,12.90,91.8,125,4.301,3.012
Somnambulist Station,Last Light Boogie,Howler,2,cheapest,268.8,80.6,6.45,45.9,125,2.150,1.506
Somnambulist Station,Last Light Boogie,Howler,3,cheapest,179.2,53.7,4.30,30.6,125,1.434,1.004
Somnambulist Station,Last Light Boogie,Howler,4,cheapest,134.4,40.3,3.23,22.9,125,1.075,0.753
Somnambulist Station,Last Light Boogie,Sandwave,1,mean,223.0,300.5,14.13,45.5,75,2.973,-1.034
Somnambulist Station,Last Light Boogie,Sandwave,2,mean,111.5,150.2,7.06,22.7,75,1.486,-0.517
Somnambulist Station,Last Light Boogie,Sandwave,3,mean,74.3,100.2,4.71,15.2,75,0.991,-0.345
Somnambulist Station,Last Light Boogie,Sandwave,4,mean,55.7,75.1,3.53,11.4,75,0.743,-0.258
Somnambulist Station,Last Light Boogie,Sandwave,1,cheapest,191.9,161.1,13.32,35.0,75,2.559,0.411
Somnambulist Station,Last Light Boogie,Sandwave,2,cheapest,96.0,80.6,6.66,17.5,75,1.280,0.206
Somnambulist Station,Last Light Boogie,Sandwave,3,cheapest,64.0,53.7,4.44,11.7,75,0.853,0.137
Somnambulist Station,Last Light Boogie,Sandwave,4,cheapest,48.0,40.3,3.33,8.7,75,0.640,0.103
Somnambulist Station,Last Light Boogie,Squiggle,1,mean,175.9,300.5,13.88,35.9,50,3.518,-2.492
Somnambulist Station,Last Light Boogie,Squiggle,2,mean,88.0,150.2,6.94,18.0,50,1.759,-1.246
Somnambulist Station,Last Light Boogie,Squiggle,3,mean,58.6,100.2,4.63,12.0,50,1.173,-0.831
Somnambulist Station,Last Light Boogie,Squiggle,4,mean,44.0,75.1,3.47,9.0,50,0.880,-0.623
Somnambulist Station,Last Light Boogie,Squiggle,1,cheapest,149.8,161.1,13.27,27.5,50,2.996,-0.226
Somnambulist Station,Last Light Boogie,Squiggle,2,cheapest,74.9,80.6,6.63,13.7,50,1.498,-0.113
Somnambulist Station,Last Light Boogie,Squiggle,3,cheapest,49.9,53.7,4.42,9.2,50,0.999,-0.075
Somnambulist Station,Last Light Boogie,Squiggle,4,cheapest,37.4,40.3,3.32,6.9,50,0.749,-0.057
Somnambulist Station,Last Light Boogie,Swoop,1,mean,333.3,300.5,14.68,64.9,110,3.030,0.298
Somnambulist Station,Last Light Boogie,Swoop,2,mean,166.7,150.2,7.34,32.5,110,1.515,0.149
Somnambulist Station,Last Light Boogie,Swoop,3,mean,111.1,100.2,4.89,21.6,110,1.010,0.099
Somnambulist Station,Last Light Boogie,Swoop,4,mean,83.3,75.1,3.67,16.2,110,0.758,0.075
Somnambulist Station,Last Light Boogie,Swoop,1,cheapest,303.9,161.1,14.02,53.2,110,2.762,1.298
Somnambulist Station,Last Light Boogie,Swoop,2,cheapest,151.9,80.6,7.01,26.6,110,1.381,0.649
Somnambulist Station,Last Light Boogie,Swoop,3,cheapest,101.3,53.7,4.67,17.7,110,0.921,0.433
Somnambulist Station,Last Light Boogie,Swoop,4,cheapest,76.0,40.3,3.51,13.3,110,0.691,0.324
Somnambulist Station,Last Light Boogie,Tumble,1,mean,213.8,300.5,13.49,42.1,50,4.276,-1.734
Somnambulist Station,Last Light Boogie,Tumble,2,mean,106.9,150.2,6.75,21.0,50,2.138,-0.867
Somnambulist Station,Last Light Boogie,Tumble,3,mean,71.3,100.2,4.50,14.0,50,1.425,-0.578
Somnambulist Station,Last Light Boogie,Tumble,4,mean,53.4,75.1,3.37,10.5,50,1.069,-0.434
Somnambulist Station,Last Light Boogie,Tumble,1,cheapest,188.4,161.1,13.06,33.9,50,3.769,0.547
Somnambulist Station,Last Light Boogie,Tumble,2,cheapest,94.2,80.6,6.53,17.0,50,1.884,0.273
Somnambulist Station,Last Light Boogie,Tumble,3,cheapest,62.8,53.7,4.35,11.3,50,1.256,0.182
Somnambulist Station,Last Light Boogie,Tumble,4,cheapest,47.1,40.3,3.26,8.5,50,0.942,0.137
Somnambulist Station,Last Light Boogie,Zip,1,mean,367.6,300.5,13.19,68.8,100,3.676,0.672
Somnambulist Station,Last Light Boogie,Zip,2,mean,183.8,150.2,6.60,34.4,100,1.838,0.336
Somnambulist Station,Last Light Boogie,Zip,3,mean,122.5,100.2,4.40,22.9,100,1.225,0.224
Somnambulist Station,Last Light Boogie,Zip,4,mean,91.9,75.1,3.30,17.2,100,0.919,0.168
Somnambulist Station,Last Light Boogie,Zip,1,cheapest,345.0,161.1,12.90,59.6,100,3.450,1.839
Somnambulist Station,Last Light Boogie,Zip,2,cheapest,172.5,80.6,6.45,29.8,100,1.725,0.920
Somnambulist Station,Last Light Boogie,Zip,3,cheapest,115.0,53.7,4.30,19.9,100,1.150,0.613
Somnambulist Station,Last Light Boogie,Zip,4,cheapest,86.3,40.3,3.22,14.9,100,0.863,0.460
Somnambulist Station,Platform Zero Remix,Chonky,1,mean,215.0,224.2,12.80,51.4,50,4.300,-0.185
Somnambulist Station,Platform Zero Remix,Chonky,2,mean,107.5,112.1,6.40,25.7,50,2.150,-0.093
Somnambulist Station,Platform Zero Remix,Chonky,3,mean,71.7,74.7,4.27,17.1,50,1.433,-0.062
Somnambulist Station,Platform Zero Remix,Chonky,4,mean,53.7,56.1,3.20,12.9,50,1.075,-0.046
Somnambulist Station,Platform Zero Remix,Chonky,1,cheapest,201.4,110.2,12.58,34.8,50,4.029,1.826
Somnambulist Station,Platform Zero Remix,Chonky,2,cheapest,100.7,55.1,6.29,17.4,50,2.014,0.913
Somnambulist Station,Platform Zero Remix,Chonky,3,cheapest,67.1,36.7,4.19,11.6,50,1.343,0.609
Somnambulist Station,Platform Zero Remix,Chonky,4,cheapest,50.4,27.5,3.14,8.7,50,1.007,0.456
Somnambulist Station,Platform Zero Remix,Cruz,1,mean,276.3,224.2,13.29,66.3,50,5.527,1.042
Somnambulist Station,Platform Zero Remix,Cruz,2,mean,138.2,112.1,6.65,33.1,50,2.763,0.521
Somnambulist Station,Platform Zero Remix,Cruz,3,mean,92.1,74.7,4.43,22.1,50,1.842,0.347
Somnambulist Station,Platform Zero Remix,Cruz,4,mean,69.1,56.1,3.32,16.6,50,1.382,0.261
Somnambulist Station,Platform Zero Remix,Cruz,1,cheapest,256.5,110.2,12.90,44.6,50,5.130,2.927
Somnambulist Station,Platform Zero Remix,Cruz,2,cheapest,128.2,55.1,6.45,22.3,50,2.565,1.463
Somnambulist Station,Platform Zero Remix,Cruz,3,cheapest,85.5,36.7,4.30,14.9,50,1.710,0.976
Somnambulist Station,Platform Zero Remix,Cruz,4,cheapest,64.1,27.5,3.23,11.2,50,1.282,0.732
Somnambulist Station,Platform Zero Remix,Howler,1,mean,542.3,224.2,12.89,114.0,125,4.339,2.545
Somnambulist Station,Platform Zero Remix,Howler,2,mean,271.2,112.1,6.45,57.0,125,2.169,1.272
Somnambulist Station,Platform Zero Remix,Howler,3,mean,180.8,74.7,4.30,38.0,125,1.446,0.848
Somnambulist Station,Platform Zero Remix,Howler,4,mean,135.6,56.1,3.22,28.5,125,1.085,0.636
Somnambulist Station,Platform Zero Remix,Howler,1,cheapest,518.8,110.2,12.61,88.7,125,4.151,3.270
Somnambulist Station,Platform Zero Remix,Howler,2,cheapest,259.4,55.1,6.31,44.3,125,2.075,1.635
Somnambulist Station,Platform Zero Remix,Howler,3,cheapest,172.9,36.7,4.20,29.6,125,1.384,1.090
Somnambulist Station,Platform Zero Remix,Howler,4,cheapest,129.7,27.5,3.15,22.2,125,1.038,0.817
Somnambulist Station,Platform Zero Remix,Sandwave,1,mean,203.0,224.2,13.51,53.2,75,2.707,-0.283
Somnambulist Station,Platform Zero Remix,Sandwave,2,mean,101.5,112.1,6.76,26.6,75,1.354,-0.141
Somnambulist Station,Platform Zero Remix,Sandwave,3,mean,67.7,74.7,4.50,17.7,75,0.902,-0.094
Somnambulist Station,Platform Zero Remix,Sandwave,4,mean,50.8,56.1,3.38,13.3,75,0.677,-0.071
Somnambulist Station,Platform Zero Remix,Sandwave,1,cheapest,178.4,110.2,12.91,32.4,75,2.379,0.910
Somnambulist Station,Platform Zero Remix,Sandwave,2,cheapest,89.2,55.1,6.45,16.2,75,1.190,0.455
Somnambulist Station,Platform Zero Remix,Sandwave,3,cheapest,59.5,36.7,4.30,10.8,75,0.793,0.303
Somnambulist Station,Platform Zero Remix,Sandwave,4,cheapest,44.6,27.5,3.23,8.1,75,0.595,0.228
Somnambulist Station,Platform Zero Remix,Squiggle,1,mean,159.0,224.2,13.36,44.5,50,3.181,-1.304
Somnambulist Station,Platform Zero Remix,Squiggle,2,mean,79.5,112.1,6.68,22.2,50,1.590,-0.652
Somnambulist Station,Platform Zero Remix,Squiggle,3,mean,53.0,74.7,4.45,14.8,50,1.060,-0.435
Somnambulist Station,Platform Zero Remix,Squiggle,4,mean,39.8,56.1,3.34,11.1,50,0.795,-0.326
Somnambulist Station,Platform Zero Remix,Squiggle,1,cheapest,137.7,110.2,12.87,25.2,50,2.754,0.551
Somnambulist Station,Platform Zero Remix,Squiggle,2,cheapest,68.8,55.1,6.43,12.6,50,1.377,0.275
Somnambulist Station,Platform Zero Remix,Squiggle,3,cheapest,45.9,36.7,4.29,8.4,50,0.918,0.184
Somnambulist Station,Platform Zero Remix,Squiggle,4,cheapest,34.4,27.5,3.22,6.3,50,0.688,0.138
Somnambulist Station,Platform Zero Remix,Swoop,1,mean,309.6,224.2,14.00,76.9,110,2.814,0.776
Somnambulist Station,Platform Zero Remix,Swoop,2,mean,154.8,112.1,7.00,38.4,110,1.407,0.388
Somnambulist Station,Platform Zero Remix,Swoop,3,mean,103.2,74.7,4.67,25.6,110,0.938,0.259
Somnambulist Station,Platform Zero Remix,Swoop,4,mean,77.4,56.1,3.50,19.2,110,0.704,0.194
Somnambulist Station,Platform Zero Remix,Swoop,1,cheapest,283.2,110.2,13.38,49.7,110,2.574,1.573
Somnambulist Station,Platform Zero Remix,Swoop,2,cheapest,141.6,55.1,6.69,24.8,110,1.287,0.786
Somnambulist Station,Platform Zero Remix,Swoop,3,cheapest,94.4,36.7,4.46,16.6,110,0.858,0.524
Somnambulist Station,Platform Zero Remix,Swoop,4,cheapest,70.8,27.5,3.34,12.4,110,0.644,0.393
Somnambulist Station,Platform Zero Remix,Tumble,1,mean,197.1,224.2,13.10,51.3,50,3.943,-0.542
Somnambulist Station,Platform Zero Remix,Tumble,2,mean,98.6,112.1,6.55,25.7,50,1.971,-0.271
Somnambulist Station,Platform Zero Remix,Tumble,3,mean,65.7,74.7,4.37,17.1,50,1.314,-0.181
Somnambulist Station,Platform Zero Remix,Tumble,4,mean,49.3,56.1,3.27,12.8,50,0.986,-0.136
Somnambulist Station,Platform Zero Remix,Tumble,1,cheapest,176.0,110.2,12.72,31.6,50,3.519,1.316
Somnambulist Station,Platform Zero Remix,Tumble,2,cheapest,88.0,55.1,6.36,15.8,50,1.760,0.658
Somnambulist Station,Platform Zero Remix,Tumble,3,cheapest,58.7,36.7,4.24,10.5,50,1.173,0.439
Somnambulist Station,Platform Zero Remix,Tumble,4,cheapest,44.0,27.5,3.18,7.9,50,0.880,0.329
Somnambulist Station,Platform Zero Remix,Zip,1,mean,350.7,224.2,12.89,78.4,100,3.507,1.265
Somnambulist Station,Platform Zero Remix,Zip,2,mean,175.3,112.1,6.44,39.2,100,1.753,0.632
Somnambulist Station,Platform Zero Remix,Zip,3,mean,116.9,74.7,4.30,26.1,100,1.169,0.422
Somnambulist Station,Platform Zero Remix,Zip,4,mean,87.7,56.1,3.22,19.6,100,0.877,0.316
Somnambulist Station,Platform Zero Remix,Zip,1,cheapest,330.3,110.2,12.61,57.1,100,3.303,2.202
Somnambulist Station,Platform Zero Remix,Zip,2,cheapest,165.2,55.1,6.31,28.5,100,1.652,1.101
Somnambulist Station,Platform Zero Remix,Zip,3,cheapest,110.1,36.7,4.20,19.0,100,1.101,0.734
Somnambulist Station,Platform Zero Remix,Zip,4,cheapest,82.6,27.5,3.15,14.3,100,0.826,0.550
Tranceway,Phantom Strut,Chonky,1,mean,293.7,342.1,17.19,40.0,50,5.874,-0.969
Tranceway,Phantom Strut,Chonky,2,mean,146.8,171.1,8.59,20.0,50,2.937,-0.484
Tranceway,Phantom Strut,Chonky,3,mean,97.9,114.0,5.73,13.3,50,1.958,-0.323
Tranceway,Phantom Strut,Chonky,4,mean,73.4,85.5,4.30,10.0,50,1.468,-0.242
Tranceway,Phantom Strut,Chonky,1,cheapest,285.8,195.2,17.06,35.9,50,5.716,1.812
Tranceway,Phantom Strut,Chonky,2,cheapest,142.9,97.6,8.53,17.9,50,2.858,0.906
Tranceway,Phantom Strut,Chonky,3,cheapest,95.3,65.1,5.69,12.0,50,1.905,0.604
Tranceway,Phantom Strut,Chonky,4,cheapest,71.4,48.8,4.26,9.0,50,1.429,0.453
Tranceway,Phantom Strut,Cruz,1,mean,378.6,342.1,17.92,51.3,50,7.572,0.730
Tranceway,Phantom Strut,Cruz,2,mean,189.3,171.1,8.96,25.7,50,3.786,0.365
Tranceway,Phantom Strut,Cruz,3,mean,126.2,114.0,5.97,17.1,50,2.524,0.243
Tranceway,Phantom Strut,Cruz,4,mean,94.7,85.5,4.48,12.8,50,1.893,0.182
Tranceway,Phantom Strut,Cruz,1,cheapest,362.2,195.2,17.64,45.4,50,7.245,3.341
Tranceway,Phantom Strut,Cruz,2,cheapest,181.1,97.6,8.82,22.7,50,3.622,1.670
Tranceway,Phantom Strut,Cruz,3,cheapest,120.7,65.1,5.88,15.1,50,2.415,1.114
Tranceway,Phantom Strut,Cruz,4,cheapest,90.6,48.8,4.41,11.4,50,1.811,0.835
Tranceway,Phantom Strut,Howler,1,mean,734.9,342.1,17.33,96.5,125,5.879,3.142
Tranceway,Phantom Strut,Howler,2,mean,367.5,171.1,8.66,48.2,125,2.940,1.571
Tranceway,Phantom Strut,Howler,3,mean,245.0,114.0,5.78,32.2,125,1.960,1.047
Tranceway,Phantom Strut,Howler,4,mean,183.7,85.5,4.33,24.1,125,1.470,0.786
Tranceway,Phantom Strut,Howler,1,cheapest,715.2,195.2,17.10,89.6,125,5.722,4.160
Tranceway,Phantom Strut,Howler,2,cheapest,357.6,97.6,8.55,44.8,125,2.861,2.080
Tranceway,Phantom Strut,Howler,3,cheapest,238.4,65.1,5.70,29.9,125,1.907,1.387
Tranceway,Phantom Strut,Howler,4,cheapest,178.8,48.8,4.28,22.4,125,1.430,1.040
Tranceway,Phantom Strut,Sandwave,1,mean,284.6,342.1,18.42,41.9,75,3.795,-0.766
Tranceway,Phantom Strut,Sandwave,2,mean,142.3,171.1,9.21,21.0,75,1.898,-0.383
Tranceway,Phantom Strut,Sandwave,3,mean,94.9,114.0,6.14,14.0,75,1.265,-0.255
Tranceway,Phantom Strut,Sandwave,4,mean,71.2,85.5,4.61,10.5,75,0.949,-0.192
Tranceway,Phantom Strut,Sandwave,1,cheapest,252.2,195.2,17.48,31.7,75,3.363,0.760
Tranceway,Phantom Strut,Sandwave,2,cheapest,126.1,97.6,8.74,15.8,75,1.681,0.380
Tranceway,Phantom Strut,Sandwave,3,cheapest,84.1,65.1,5.83,10.6,75,1.121,0.253
Tranceway,Phantom Strut,Sandwave,4,cheapest,63.0,48.8,4.37,7.9,75,0.841,0.190
Tranceway,Phantom Strut,Squiggle,1,mean,224.8,342.1,18.23,33.0,50,4.495,-2.347
Tranceway,Phantom Strut,Squiggle,2,mean,112.4,171.1,9.12,16.5,50,2.248,-1.174
Tranceway,Phantom Strut,Squiggle,3,mean,74.9,114.0,6.08,11.0,50,1.498,-0.782
Tranceway,Phantom Strut,Squiggle,4,mean,56.2,85.5,4.56,8.2,50,1.124,-0.587
Tranceway,Phantom Strut,Squiggle,1,cheapest,197.8,195.2,17.51,24.9,50,3.956,0.052
Tranceway,Phantom Strut,Squiggle,2,cheapest,98.9,97.6,8.75,12.4,50,1.978,0.026
Tranceway,Phantom Strut,Squiggle,3,cheapest,65.9,65.1,5.84,8.3,50,1.319,0.017
Tranceway,Phantom Strut,Squiggle,4,cheapest,49.5,48.8,4.38,6.2,50,0.989,0.013
Tranceway,Phantom Strut,Swoop,1,mean,426.5,342.1,18.98,58.1,110,3.877,0.767
Tranceway,Phantom Strut,Swoop,2,mean,213.2,171.1,9.49,29.1,110,1.939,0.383
Tranceway,Phantom Strut,Swoop,3,mean,142.2,114.0,6.33,19.4,110,1.292,0.256
Tranceway,Phantom Strut,Swoop,4,mean,106.6,85.5,4.74,14.5,110,0.969,0.192
Tranceway,Phantom Strut,Swoop,1,cheapest,402.1,195.2,18.47,50.4,110,3.655,1.881
Tranceway,Phantom Strut,Swoop,2,cheapest,201.0,97.6,9.24,25.2,110,1.828,0.940
Tranceway,Phantom Strut,Swoop,3,cheapest,134.0,65.1,6.16,16.8,110,1.218,0.627
Tranceway,Phantom Strut,Swoop,4,cheapest,100.5,48.8,4.62,12.6,110,0.914,0.470
Tranceway,Phantom Strut,Tumble,1,mean,273.5,342.1,17.67,38.8,50,5.469,-1.373
Tranceway,Phantom Strut,Tumble,2,mean,136.7,171.1,8.84,19.4,50,2.735,-0.687
Tranceway,Phantom Strut,Tumble,3,mean,91.2,114.0,5.89,12.9,50,1.823,-0.458
Tranceway,Phantom Strut,Tumble,4,mean,68.4,85.5,4.42,9.7,50,1.367,-0.343
Tranceway,Phantom Strut,Tumble,1,cheapest,249.2,195.2,17.26,31.3,50,4.985,1.081
Tranceway,Phantom Strut,Tumble,2,cheapest,124.6,97.6,8.63,15.7,50,2.492,0.540
Tranceway,Phantom Strut,Tumble,3,cheapest,83.1,65.1,5.75,10.4,50,1.662,0.360
Tranceway,Phantom Strut,Tumble,4,cheapest,62.3,48.8,4.31,7.8,50,1.246,0.270
Tranceway,Phantom Strut,Zip,1,mean,477.7,342.1,17.32,63.6,100,4.777,1.356
Tranceway,Phantom Strut,Zip,2,mean,238.9,171.1,8.66,31.8,100,2.389,0.678
Tranceway,Phantom Strut,Zip,3,mean,159.2,114.0,5.77,21.2,100,1.592,0.452
Tranceway,Phantom Strut,Zip,4,mean,119.4,85.5,4.33,15.9,100,1.194,0.339
Tranceway,Phantom Strut,Zip,1,cheapest,459.3,195.2,17.10,57.6,100,4.593,2.641
Tranceway,Phantom Strut,Zip,2,cheapest,229.6,97.6,8.55,28.8,100,2.296,1.320
Tranceway,Phantom Strut,Zip,3,cheapest,153.1,65.1,5.70,19.2,100,1.531,0.880
Tranceway,Phantom Strut,Zip,4,cheapest,114.8,48.8,4.27,14.4,100,1.148,0.660
Tranceway,Assembly Line Shuffle,Chonky,1,mean,310.2,532.8,17.44,49.1,50,6.203,-4.453
Tranceway,Assembly Line Shuffle,Chonky,2,mean,155.1,266.4,8.72,24.6,50,3.102,-2.226
Tranceway,Assembly Line Shuffle,Chonky,3,mean,103.4,177.6,5.81,16.4,50,2.068,-1.484
Tranceway,Assembly Line Shuffle,Chonky,4,mean,77.5,133.2,4.36,12.3,50,1.551,-1.113
Tranceway,Assembly Line Shuffle,Chonky,1,cheapest,321.1,510.1,17.64,49.1,50,6.422,-3.780
Tranceway,Assembly Line Shuffle,Chonky,2,cheapest,160.5,255.1,8.82,24.6,50,3.211,-1.890
Tranceway,Assembly Line Shuffle,Chonky,3,cheapest,107.0,170.0,5.88,16.4,50,2.141,-1.260
Tranceway,Assembly Line Shuffle,Chonky,4,cheapest,80.3,127.5,4.41,12.3,50,1.605,-0.945
Tranceway,Assembly Line Shuffle,Cruz,1,mean,405.5,532.8,18.40,63.6,50,8.110,-2.546
Tranceway,Assembly Line Shuffle,Cruz,2,mean,202.7,266.4,9.20,31.8,50,4.055,-1.273
Tranceway,Assembly Line Shuffle,Cruz,3,mean,135.2,177.6,6.13,21.2,50,2.703,-0.849
Tranceway,Assembly Line Shuffle,Cruz,4,mean,101.4,133.2,4.60,15.9,50,2.027,-0.637
Tranceway,Assembly Line Shuffle,Cruz,1,cheapest,414.3,510.1,18.63,63.6,50,8.286,-1.916
Tranceway,Assembly Line Shuffle,Cruz,2,cheapest,207.1,255.1,9.32,31.8,50,4.143,-0.958
Tranceway,Assembly Line Shuffle,Cruz,3,cheapest,138.1,170.0,6.21,21.2,50,2.762,-0.639
Tranceway,Assembly Line Shuffle,Cruz,4,cheapest,103.6,127.5,4.66,15.9,50,2.071,-0.479
Tranceway,Assembly Line Shuffle,Howler,1,mean,766.8,532.8,17.69,110.8,125,6.134,1.872
Tranceway,Assembly Line Shuffle,Howler,2,mean,383.4,266.4,8.84,55.4,125,3.067,0.936
Tranceway,Assembly Line Shuffle,Howler,3,mean,255.6,177.6,5.90,36.9,125,2.045,0.624
Tranceway,Assembly Line Shuffle,Howler,4,mean,191.7,133.2,4.42,27.7,125,1.534,0.468
Tranceway,Assembly Line Shuffle,Howler,1,cheapest,776.6,510.1,17.81,110.8,125,6.213,2.132
Tranceway,Assembly Line Shuffle,Howler,2,cheapest,388.3,255.1,8.90,55.4,125,3.107,1.066
Tranceway,Assembly Line Shuffle,Howler,3,cheapest,258.9,170.0,5.94,36.9,125,2.071,0.711
Tranceway,Assembly Line Shuffle,Howler,4,cheapest,194.2,127.5,4.45,27.7,125,1.553,0.533
Tranceway,Assembly Line Shuffle,Sandwave,1,mean,324.7,532.8,19.44,51.3,75,4.330,-2.774
Tranceway,Assembly Line Shuffle,Sandwave,2,mean,162.4,266.4,9.72,25.7,75,2.165,-1.387
Tranceway,Assembly Line Shuffle,Sandwave,3,mean,108.2,177.6,6.48,17.1,75,1.443,-0.925
Tranceway,Assembly Line Shuffle,Sandwave,4,mean,81.2,133.2,4.86,12.8,75,1.082,-0.694
Tranceway,Assembly Line Shuffle,Sandwave,1,cheapest,314.6,510.1,18.88,51.3,75,4.194,-2.607
Tranceway,Assembly Line Shuffle,Sandwave,2,cheapest,157.3,255.1,9.44,25.7,75,2.097,-1.304
Tranceway,Assembly Line Shuffle,Sandwave,3,cheapest,104.9,170.0,6.29,17.1,75,1.398,-0.869
Tranceway,Assembly Line Shuffle,Sandwave,4,cheapest,78.6,127.5,4.72,12.8,75,1.049,-0.652
Tranceway,Assembly Line Shuffle,Squiggle,1,mean,259.0,532.8,19.02,42.7,50,5.179,-5.477
Tranceway,Assembly Line Shuffle,Squiggle,2,mean,129.5,266.4,9.51,21.3,50,2.590,-2.738
Tranceway,Assembly Line Shuffle,Squiggle,3,mean,86.3,177.6,6.34,14.2,50,1.726,-1.826
Tranceway,Assembly Line Shuffle,Squiggle,4,mean,64.7,133.2,4.76,10.7,50,1.295,-1.369
Tranceway,Assembly Line Shuffle,Squiggle,1,cheapest,252.9,510.1,18.62,42.7,50,5.057,-5.145
Tranceway,Assembly Line Shuffle,Squiggle,2,cheapest,126.4,255.1,9.31,21.3,50,2.529,-2.572
Tranceway,Assembly Line Shuffle,Squiggle,3,cheapest,84.3,170.0,6.21,14.2,50,1.686,-1.715
Tranceway,Assembly Line Shuffle,Squiggle,4,cheapest,63.2,127.5,4.65,10.7,50,1.264,-1.286
Tranceway,Assembly Line Shuffle,Swoop,1,mean,463.5,532.8,19.78,73.8,110,4.214,-0.630
Tranceway,Assembly Line Shuffle,Swoop,2,mean,231.8,266.4,9.89,36.9,110,2.107,-0.315
Tranceway,Assembly Line Shuffle,Swoop,3,mean,154.5,177.6,6.59,24.6,110,1.405,-0.210
Tranceway,Assembly Line Shuffle,Swoop,4,mean,115.9,133.2,4.95,18.4,110,1.053,-0.157
Tranceway,Assembly Line Shuffle,Swoop,1,cheapest,470.8,510.1,20.05,73.8,110,4.280,-0.357
Tranceway,Assembly Line Shuffle,Swoop,2,cheapest,235.4,255.1,10.03,36.9,110,2.140,-0.178
Tranceway,Assembly Line Shuffle,Swoop,3,cheapest,156.9,170.0,6.68,24.6,110,1.427,-0.119
Tranceway,Assembly Line Shuffle,Swoop,4,cheapest,117.7,127.5,5.01,18.4,110,1.070,-0.089
Tranceway,Assembly Line Shuffle,Tumble,1,mean,306.4,532.8,18.22,49.4,50,6.128,-4.528
Tranceway,Assembly Line Shuffle,Tumble,2,mean,153.2,266.4,9.11,24.7,50,3.064,-2.264
Tranceway,Assembly Line Shuffle,Tumble,3,mean,102.1,177.6,6.07,16.5,50,2.043,-1.509
Tranceway,Assembly Line Shuffle,Tumble,4,mean,76.6,133.2,4.56,12.4,50,1.532,-1.132
Tranceway,Assembly Line Shuffle,Tumble,1,cheapest,305.2,510.1,18.18,49.4,50,6.105,-4.097
Tranceway,Assembly Line Shuffle,Tumble,2,cheapest,152.6,255.1,9.09,24.7,50,3.052,-2.049
Tranceway,Assembly Line Shuffle,Tumble,3,cheapest,101.7,170.0,6.06,16.5,50,2.035,-1.366
Tranceway,Assembly Line Shuffle,Tumble,4,cheapest,76.3,127.5,4.55,12.4,50,1.526,-1.024
Tranceway,Assembly Line Shuffle,Zip,1,mean,506.4,532.8,17.68,75.9,100,5.064,-0.264
Tranceway,Assembly Line Shuffle,Zip,2,mean,253.2,266.4,8.84,38.0,100,2.532,-0.132
Tranceway,Assembly Line Shuffle,Zip,3,mean,168.8,177.6,5.89,25.3,100,1.688,-0.088
Tranceway,Assembly Line Shuffle,Zip,4,mean,126.6,133.2,4.42,19.0,100,1.266,-0.066
Tranceway,Assembly Line Shuffle,Zip,1,cheapest,513.0,510.1,17.80,75.9,100,5.130,0.029
Tranceway,Assembly Line Shuffle,Zip,2,cheapest,256.5,255.1,8.90,38.0,100,2.565,0.015
Tranceway,Assembly Line Shuffle,Zip,3,cheapest,171.0,170.0,5.93,25.3,100,1.710,0.010
Tranceway,Assembly Line Shuffle,Zip,4,cheapest,128.3,127.5,4.45,19.0,100,1.283,0.007
Tranceway,Machine Room,Chonky,1,mean,172.9,327.1,9.09,52.1,50,3.458,-3.084
Tranceway,Machine Room,Chonky,2,mean,86.5,163.5,4.54,26.0,50,1.729,-1.542
Tranceway,Machine Room,Chonky,3,mean,57.6,109.0,3.03,17.4,50,1.153,-1.028
Tranceway,Machine Room,Chonky,4,mean,43.2,81.8,2.27,13.0,50,0.865,-0.771
Tranceway,Machine Room,Chonky,1,cheapest,163.8,195.2,8.94,41.3,50,3.276,-0.628
Tranceway,Machine Room,Chonky,2,cheapest,81.9,97.6,4.47,20.6,50,1.638,-0.314
Tranceway,Machine Room,Chonky,3,cheapest,54.6,65.1,2.98,13.8,50,1.092,-0.209
Tranceway,Machine Room,Chonky,4,cheapest,41.0,48.8,2.23,10.3,50,0.819,-0.157
Tranceway,Machine Room,Cruz,1,mean,224.9,327.1,9.75,67.8,50,4.499,-2.043
Tranceway,Machine Room,Cruz,2,mean,112.5,163.5,4.87,33.9,50,2.249,-1.022
Tranceway,Machine Room,Cruz,3,mean,75.0,109.0,3.25,22.6,50,1.500,-0.681
Tranceway,Machine Room,Cruz,4,mean,56.2,81.8,2.44,16.9,50,1.125,-0.511
Tranceway,Machine Room,Cruz,1,cheapest,208.5,195.2,9.45,52.4,50,4.170,0.266
Tranceway,Machine Room,Cruz,2,cheapest,104.2,97.6,4.73,26.2,50,2.085,0.133
Tranceway,Machine Room,Cruz,3,cheapest,69.5,65.1,3.15,17.5,50,1.390,0.089
Tranceway,Machine Room,Cruz,4,cheapest,52.1,48.8,2.36,13.1,50,1.042,0.066
Tranceway,Machine Room,Howler,1,mean,409.8,327.1,9.20,115.8,125,3.278,0.661
Tranceway,Machine Room,Howler,2,mean,204.9,163.5,4.60,57.9,125,1.639,0.331
Tranceway,Machine Room,Howler,3,mean,136.6,109.0,3.07,38.6,125,1.093,0.220
Tranceway,Machine Room,Howler,4,mean,102.4,81.8,2.30,29.0,125,0.820,0.165
Tranceway,Machine Room,Howler,1,cheapest,390.1,195.2,8.98,97.8,125,3.121,1.559
Tranceway,Machine Room,Howler,2,cheapest,195.0,97.6,4.49,48.9,125,1.560,0.779
Tranceway,Machine Room,Howler,3,cheapest,130.0,65.1,2.99,32.6,125,1.040,0.520
Tranceway,Machine Room,Howler,4,cheapest,97.5,48.8,2.24,24.5,125,0.780,0.390
Tranceway,Machine Room,Sandwave,1,mean,177.0,327.1,10.04,55.3,75,2.360,-2.001
Tranceway,Machine Room,Sandwave,2,mean,88.5,163.5,5.02,27.7,75,1.180,-1.001
Tranceway,Machine Room,Sandwave,3,mean,59.0,109.0,3.35,18.4,75,0.787,-0.667
Tranceway,Machine Room,Sandwave,4,mean,44.3,81.8,2.51,13.8,75,0.590,-0.500
Tranceway,Machine Room,Sandwave,1,cheapest,150.0,195.2,9.32,37.8,75,2.000,-0.603
Tranceway,Machine Room,Sandwave,2,cheapest,75.0,97.6,4.66,18.9,75,1.000,-0.301
Tranceway,Machine Room,Sandwave,3,cheapest,50.0,65.1,3.11,12.6,75,0.667,-0.201
Tranceway,Machine Room,Sandwave,4,cheapest,37.5,48.8,2.33,9.5,75,0.500,-0.151
Tranceway,Machine Room,Squiggle,1,mean,143.2,327.1,9.83,46.3,50,2.864,-3.678
Tranceway,Machine Room,Squiggle,2,mean,71.6,163.5,4.91,23.1,50,1.432,-1.839
Tranceway,Machine Room,Squiggle,3,mean,47.7,109.0,3.28,15.4,50,0.955,-1.226
Tranceway,Machine Room,Squiggle,4,mean,35.8,81.8,2.46,11.6,50,0.716,-0.919
Tranceway,Machine Room,Squiggle,1,cheapest,121.0,195.2,9.34,30.6,50,2.421,-1.483
Tranceway,Machine Room,Squiggle,2,cheapest,60.5,97.6,4.67,15.3,50,1.210,-0.742
Tranceway,Machine Room,Squiggle,3,cheapest,40.3,65.1,3.11,10.2,50,0.807,-0.494
Tranceway,Machine Room,Squiggle,4,cheapest,30.3,48.8,2.33,7.6,50,0.605,-0.371
Tranceway,Machine Room,Swoop,1,mean,259.5,327.1,10.70,79.3,110,2.359,-0.614
Tranceway,Machine Room,Swoop,2,mean,129.8,163.5,5.35,39.6,110,1.180,-0.307
Tranceway,Machine Room,Swoop,3,mean,86.5,109.0,3.57,26.4,110,0.786,-0.205
Tranceway,Machine Room,Swoop,4,mean,64.9,81.8,2.67,19.8,110,0.590,-0.154
Tranceway,Machine Room,Swoop,1,cheapest,236.1,195.2,10.19,59.3,110,2.147,0.372
Tranceway,Machine Room,Swoop,2,cheapest,118.1,97.6,5.10,29.7,110,1.073,0.186
Tranceway,Machine Room,Swoop,3,cheapest,78.7,65.1,3.40,19.8,110,0.716,0.124
Tranceway,Machine Room,Swoop,4,cheapest,59.0,48.8,2.55,14.8,110,0.537,0.093
Tranceway,Machine Room,Tumble,1,mean,169.1,327.1,9.48,53.1,50,3.382,-3.160
Tranceway,Machine Room,Tumble,2,mean,84.5,163.5,4.74,26.6,50,1.691,-1.580
Tranceway,Machine Room,Tumble,3,mean,56.4,109.0,3.16,17.7,50,1.127,-1.053
Tranceway,Machine Room,Tumble,4,mean,42.3,81.8,2.37,13.3,50,0.845,-0.790
Tranceway,Machine Room,Tumble,1,cheapest,147.3,195.2,9.12,37.1,50,2.946,-0.958
Tranceway,Machine Room,Tumble,2,cheapest,73.7,97.6,4.56,18.6,50,1.473,-0.479
Tranceway,Machine Room,Tumble,3,cheapest,49.1,65.1,3.04,12.4,50,0.982,-0.319
Tranceway,Machine Room,Tumble,4,cheapest,36.8,48.8,2.28,9.3,50,0.737,-0.239
Tranceway,Machine Room,Zip,1,mean,274.0,327.1,9.20,80.0,100,2.740,-0.531
Tranceway,Machine Room,Zip,2,mean,137.0,163.5,4.60,40.0,100,1.370,-0.265
Tranceway,Machine Room,Zip,3,mean,91.3,109.0,3.07,26.7,100,0.913,-0.177
Tranceway,Machine Room,Zip,4,mean,68.5,81.8,2.30,20.0,100,0.685,-0.133
Tranceway,Machine Room,Zip,1,cheapest,256.0,195.2,8.97,64.3,100,2.560,0.608
Tranceway,Machine Room,Zip,2,cheapest,128.0,97.6,4.49,32.2,100,1.280,0.304
Tranceway,Machine Room,Zip,3,cheapest,85.3,65.1,2.99,21.4,100,0.853,0.203
Tranceway,Machine Room,Zip,4,cheapest,64.0,48.8,2.24,16.1,100,0.640,0.152
Tranceway,Midnight Junction,Chonky,1,mean,252.6,289.6,14.94,38.6,50,5.053,-0.739
Tranceway,Midnight Junction,Chonky,2,mean,126.3,144.8,7.47,19.3,50,2.526,-0.369
Tranceway,Midnight Junction,Chonky,3,mean,84.2,96.5,4.98,12.9,50,1.684,-0.246
Tranceway,Midnight Junction,Chonky,4,mean,63.2,72.4,3.74,9.6,50,1.263,-0.185
Tranceway,Midnight Junction,Chonky,1,cheapest,251.9,222.6,14.94,38.6,50,5.037,0.585
Tranceway,Midnight Junction,Chonky,2,cheapest,125.9,111.3,7.47,19.3,50,2.519,0.293
Tranceway,Midnight Junction,Chonky,3,cheapest,84.0,74.2,4.98,12.9,50,1.679,0.195
Tranceway,Midnight Junction,Chonky,4,cheapest,63.0,55.7,3.73,9.6,50,1.259,0.146
Tranceway,Midnight Junction,Cruz,1,mean,325.6,289.6,15.53,49.4,50,6.512,0.720
Tranceway,Midnight Junction,Cruz,2,mean,162.8,144.8,7.77,24.7,50,3.256,0.360
Tranceway,Midnight Junction,Cruz,3,mean,108.5,96.5,5.18,16.5,50,2.171,0.240
Tranceway,Midnight Junction,Cruz,4,mean,81.4,72.4,3.88,12.4,50,1.628,0.180
Tranceway,Midnight Junction,Cruz,1,cheapest,321.0,222.6,15.47,49.4,50,6.420,1.968
Tranceway,Midnight Junction,Cruz,2,cheapest,160.5,111.3,7.74,24.7,50,3.210,0.984
Tranceway,Midnight Junction,Cruz,3,cheapest,107.0,74.2,5.16,16.5,50,2.140,0.656
Tranceway,Midnight Junction,Cruz,4,cheapest,80.2,55.7,3.87,12.4,50,1.605,0.492
Tranceway,Midnight Junction,Howler,1,mean,636.3,289.6,15.06,94.2,125,5.090,2.774
Tranceway,Midnight Junction,Howler,2,mean,318.1,144.8,7.53,47.1,125,2.545,1.387
Tranceway,Midnight Junction,Howler,3,mean,212.1,96.5,5.02,31.4,125,1.697,0.925
Tranceway,Midnight Junction,Howler,4,mean,159.1,72.4,3.77,23.6,125,1.273,0.693
Tranceway,Midnight Junction,Howler,1,cheapest,630.5,222.6,15.00,94.2,125,5.044,3.264
Tranceway,Midnight Junction,Howler,2,cheapest,315.3,111.3,7.50,47.1,125,2.522,1.632
Tranceway,Midnight Junction,Howler,3,cheapest,210.2,74.2,5.00,31.4,125,1.681,1.088
Tranceway,Midnight Junction,Howler,4,cheapest,157.6,55.7,3.75,23.6,125,1.261,0.816
Tranceway,Midnight Junction,Sandwave,1,mean,243.1,289.6,15.91,38.0,75,3.241,-0.620
Tranceway,Midnight Junction,Sandwave,2,mean,121.5,144.8,7.95,19.0,75,1.620,-0.310
Tranceway,Midnight Junction,Sandwave,3,mean,81.0,96.5,5.30,12.7,75,1.080,-0.207
Tranceway,Midnight Junction,Sandwave,4,mean,60.8,72.4,3.98,9.5,75,0.810,-0.155
Tranceway,Midnight Junction,Sandwave,1,cheapest,228.7,222.6,15.46,36.7,75,3.050,0.082
Tranceway,Midnight Junction,Sandwave,2,cheapest,114.4,111.3,7.73,18.4,75,1.525,0.041
Tranceway,Midnight Junction,Sandwave,3,cheapest,76.2,74.2,5.15,12.2,75,1.017,0.027
Tranceway,Midnight Junction,Sandwave,4,cheapest,57.2,55.7,3.87,9.2,75,0.762,0.020
Tranceway,Midnight Junction,Squiggle,1,mean,190.5,289.6,15.65,29.9,50,3.809,-1.982
Tranceway,Midnight Junction,Squiggle,2,mean,95.2,144.8,7.83,15.0,50,1.905,-0.991
Tranceway,Midnight Junction,Squiggle,3,mean,63.5,96.5,5.22,10.0,50,1.270,-0.661
Tranceway,Midnight Junction,Squiggle,4,mean,47.6,72.4,3.91,7.5,50,0.952,-0.495
Tranceway,Midnight Junction,Squiggle,1,cheapest,179.9,222.6,15.41,29.3,50,3.597,-0.855
Tranceway,Midnight Junction,Squiggle,2,cheapest,89.9,111.3,7.70,14.7,50,1.799,-0.427
Tranceway,Midnight Junction,Squiggle,3,cheapest,60.0,74.2,5.14,9.8,50,1.199,-0.285
Tranceway,Midnight Junction,Squiggle,4,cheapest,45.0,55.7,3.85,7.3,50,0.899,-0.214
Tranceway,Midnight Junction,Swoop,1,mean,365.5,289.6,16.38,55.6,110,3.323,0.690
Tranceway,Midnight Junction,Swoop,2,mean,182.8,144.8,8.19,27.8,110,1.661,0.345
Tranceway,Midnight Junction,Swoop,3,mean,121.8,96.5,5.46,18.5,110,1.108,0.230
Tranceway,Midnight Junction,Swoop,4,mean,91.4,72.4,4.10,13.9,110,0.831,0.173
Tranceway,Midnight Junction,Swoop,1,cheapest,357.6,222.6,16.25,55.6,110,3.251,1.227
Tranceway,Midnight Junction,Swoop,2,cheapest,178.8,111.3,8.12,27.8,110,1.625,0.614
Tranceway,Midnight Junction,Swoop,3,cheapest,119.2,74.2,5.42,18.5,110,1.084,0.409
Tranceway,Midnight Junction,Swoop,4,cheapest,89.4,55.7,4.06,13.9,110,0.813,0.307
Tranceway,Midnight Junction,Tumble,1,mean,234.9,289.6,15.33,36.4,50,4.698,-1.093
Tranceway,Midnight Junction,Tumble,2,mean,117.5,144.8,7.67,18.2,50,2.349,-0.546
Tranceway,Midnight Junction,Tumble,3,mean,78.3,96.5,5.11,12.1,50,1.566,-0.364
Tranceway,Midnight Junction,Tumble,4,mean,58.7,72.4,3.83,9.1,50,1.175,-0.273
Tranceway,Midnight Junction,Tumble,1,cheapest,224.9,222.6,15.17,35.8,50,4.498,0.046
Tranceway,Midnight Junction,Tumble,2,cheapest,112.5,111.3,7.59,17.9,50,2.249,0.023
Tranceway,Midnight Junction,Tumble,3,cheapest,75.0,74.2,5.06,11.9,50,1.499,0.015
Tranceway,Midnight Junction,Tumble,4,cheapest,56.2,55.7,3.79,9.0,50,1.125,0.012
Tranceway,Midnight Junction,Zip,1,mean,412.8,289.6,15.06,61.7,100,4.128,1.232
Tranceway,Midnight Junction,Zip,2,mean,206.4,144.8,7.53,30.9,100,2.064,0.616
Tranceway,Midnight Junction,Zip,3,mean,137.6,96.5,5.02,20.6,100,1.376,0.411
Tranceway,Midnight Junction,Zip,4,mean,103.2,72.4,3.76,15.4,100,1.032,0.308
Tranceway,Midnight Junction,Zip,1,cheapest,406.7,222.6,15.00,61.7,100,4.067,1.841
Tranceway,Midnight Junction,Zip,2,cheapest,203.4,111.3,7.50,30.9,100,2.034,0.921
Tranceway,Midnight Junction,Zip,3,cheapest,135.6,74.2,5.00,20.6,100,1.356,0.614
Tranceway,Midnight Junction,Zip,4,cheapest,101.7,55.7,3.75,15.4,100,1.017,0.460
Hypnagogic Array,Silhouette Ballroom,Chonky,1,mean,226.2,311.2,13.24,40.4,50,4.524,-1.699
Hypnagogic Array,Silhouette Ballroom,Chonky,2,mean,113.1,155.6,6.62,20.2,50,2.262,-0.849
Hypnagogic Array,Silhouette Ballroom,Chonky,3,mean,75.4,103.7,4.41,13.5,50,1.508,-0.566
Hypnagogic Array,Silhouette Ballroom,Chonky,4,mean,56.6,77.8,3.31,10.1,50,1.131,-0.425
Hypnagogic Array,Silhouette Ballroom,Chonky,1,cheapest,219.6,214.6,13.14,37.1,50,4.393,0.101
Hypnagogic Array,Silhouette Ballroom,Chonky,2,cheapest,109.8,107.3,6.57,18.5,50,2.196,0.050
Hypnagogic Array,Silhouette Ballroom,Chonky,3,cheapest,73.2,71.5,4.38,12.4,50,1.464,0.034
Hypnagogic Array,Silhouette Ballroom,Chonky,4,cheapest,54.9,53.7,3.29,9.3,50,1.098,0.025
Hypnagogic Array,Silhouette Ballroom,Cruz,1,mean,297.7,311.2,14.01,54.1,50,5.954,-0.269
Hypnagogic Array,Silhouette Ballroom,Cruz,2,mean,148.9,155.6,7.00,27.0,50,2.977,-0.134
Hypnagogic Array,Silhouette Ballroom,Cruz,3,mean,99.2,103.7,4.67,18.0,50,1.985,-0.090
Hypnagogic Array,Silhouette Ballroom,Cruz,4,mean,74.4,77.8,3.50,13.5,50,1.489,-0.067
Hypnagogic Array,Silhouette Ballroom,Cruz,1,cheapest,285.4,214.6,13.81,48.3,50,5.707,1.415
Hypnagogic Array,Silhouette Ballroom,Cruz,2,cheapest,142.7,107.3,6.90,24.2,50,2.854,0.708
Hypnagogic Array,Silhouette Ballroom,Cruz,3,cheapest,95.1,71.5,4.60,16.1,50,1.902,0.472
Hypnagogic Array,Silhouette Ballroom,Cruz,4,cheapest,71.3,53.7,3.45,12.1,50,1.427,0.354
Hypnagogic Array,Silhouette Ballroom,Howler,1,mean,569.8,311.2,13.39,100.1,125,4.558,2.069
Hypnagogic Array,Silhouette Ballroom,Howler,2,mean,284.9,155.6,6.69,50.1,125,2.279,1.034
Hypnagogic Array,Silhouette Ballroom,Howler,3,mean,189.9,103.7,4.46,33.4,125,1.519,0.690
Hypnagogic Array,Silhouette Ballroom,Howler,4,mean,142.4,77.8,3.35,25.0,125,1.140,0.517
Hypnagogic Array,Silhouette Ballroom,Howler,1,cheapest,555.2,214.6,13.23,93.4,125,4.441,2.724
Hypnagogic Array,Silhouette Ballroom,Howler,2,cheapest,277.6,107.3,6.61,46.7,125,2.221,1.362
Hypnagogic Array,Silhouette Ballroom,Howler,3,cheapest,185.1,71.5,4.41,31.1,125,1.480,0.908
Hypnagogic Array,Silhouette Ballroom,Howler,4,cheapest,138.8,53.7,3.31,23.3,125,1.110,0.681
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,mean,229.3,311.2,14.53,46.1,75,3.057,-1.092
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,mean,114.6,155.6,7.26,23.1,75,1.528,-0.546
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,mean,76.4,103.7,4.84,15.4,75,1.019,-0.364
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,mean,57.3,77.8,3.63,11.5,75,0.764,-0.273
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,cheapest,205.6,214.6,13.85,35.7,75,2.742,-0.120
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,cheapest,102.8,107.3,6.92,17.8,75,1.371,-0.060
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,cheapest,68.5,71.5,4.62,11.9,75,0.914,-0.040
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,cheapest,51.4,53.7,3.46,8.9,75,0.685,-0.030
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,mean,180.1,311.2,14.22,36.5,50,3.603,-2.621
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,mean,90.1,155.6,7.11,18.2,50,1.801,-1.310
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,mean,60.0,103.7,4.74,12.2,50,1.201,-0.874
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,mean,45.0,77.8,3.55,9.1,50,0.901,-0.655
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,cheapest,161.3,214.6,13.74,28.0,50,3.226,-1.066
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,cheapest,80.7,107.3,6.87,14.0,50,1.613,-0.533
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,cheapest,53.8,71.5,4.58,9.3,50,1.075,-0.355
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,cheapest,40.3,53.7,3.44,7.0,50,0.807,-0.266
Hypnagogic Array,Silhouette Ballroom,Swoop,1,mean,342.2,311.2,15.12,63.3,110,3.111,0.282
Hypnagogic Array,Silhouette Ballroom,Swoop,2,mean,171.1,155.6,7.56,31.6,110,1.555,0.141
Hypnagogic Array,Silhouette Ballroom,Swoop,3,mean,114.1,103.7,5.04,21.1,110,1.037,0.094
Hypnagogic Array,Silhouette Ballroom,Swoop,4,mean,85.6,77.8,3.78,15.8,110,0.778,0.071
Hypnagogic Array,Silhouette Ballroom,Swoop,1,cheapest,324.2,214.6,14.76,55.0,110,2.947,0.996
Hypnagogic Array,Silhouette Ballroom,Swoop,2,cheapest,162.1,107.3,7.38,27.5,110,1.474,0.498
Hypnagogic Array,Silhouette Ballroom,Swoop,3,cheapest,108.1,71.5,4.92,18.3,110,0.982,0.332
Hypnagogic Array,Silhouette Ballroom,Swoop,4,cheapest,81.1,53.7,3.69,13.8,110,0.737,0.249
Hypnagogic Array,Silhouette Ballroom,Tumble,1,mean,217.8,311.2,13.75,42.3,50,4.356,-1.867
Hypnagogic Array,Silhouette Ballroom,Tumble,2,mean,108.9,155.6,6.88,21.1,50,2.178,-0.934
Hypnagogic Array,Silhouette Ballroom,Tumble,3,mean,72.6,103.7,4.58,14.1,50,1.452,-0.622
Hypnagogic Array,Silhouette Ballroom,Tumble,4,mean,54.4,77.8,3.44,10.6,50,1.089,-0.467
Hypnagogic Array,Silhouette Ballroom,Tumble,1,cheapest,200.4,214.6,13.45,34.5,50,4.007,-0.285
Hypnagogic Array,Silhouette Ballroom,Tumble,2,cheapest,100.2,107.3,6.73,17.3,50,2.004,-0.142
Hypnagogic Array,Silhouette Ballroom,Tumble,3,cheapest,66.8,71.5,4.48,11.5,50,1.336,-0.095
Hypnagogic Array,Silhouette Ballroom,Tumble,4,cheapest,50.1,53.7,3.36,8.6,50,1.002,-0.071
Hypnagogic Array,Silhouette Ballroom,Zip,1,mean,371.9,311.2,13.39,66.8,100,3.719,0.607
Hypnagogic Array,Silhouette Ballroom,Zip,2,mean,185.9,155.6,6.69,33.4,100,1.859,0.304
Hypnagogic Array,Silhouette Ballroom,Zip,3,mean,124.0,103.7,4.46,22.3,100,1.240,0.202
Hypnagogic Array,Silhouette Ballroom,Zip,4,mean,93.0,77.8,3.35,16.7,100,0.930,0.152
Hypnagogic Array,Silhouette Ballroom,Zip,1,cheapest,358.3,214.6,13.23,60.6,100,3.583,1.437
Hypnagogic Array,Silhouette Ballroom,Zip,2,cheapest,179.1,107.3,6.61,30.3,100,1.791,0.718
Hypnagogic Array,Silhouette Ballroom,Zip,3,cheapest,119.4,71.5,4.41,20.2,100,1.194,0.479
Hypnagogic Array,Silhouette Ballroom,Zip,4,cheapest,89.6,53.7,3.31,15.1,100,0.896,0.359
Hypnagogic Array,Parallax Garden,Chonky,1,mean,462.3,582.7,26.89,42.3,50,9.246,-2.408
Hypnagogic Array,Parallax Garden,Chonky,2,mean,231.2,291.4,13.44,21.1,50,4.623,-1.204
Hypnagogic Array,Parallax Garden,Chonky,3,mean,154.1,194.2,8.96,14.1,50,3.082,-0.803
Hypnagogic Array,Parallax Garden,Chonky,4,mean,115.6,145.7,6.72,10.6,50,2.312,-0.602
Hypnagogic Array,Parallax Garden,Chonky,1,cheapest,445.2,325.8,26.61,39.8,50,8.905,2.389
Hypnagogic Array,Parallax Garden,Chonky,2,cheapest,222.6,162.9,13.31,19.9,50,4.452,1.194
Hypnagogic Array,Parallax Garden,Chonky,3,cheapest,148.4,108.6,8.87,13.3,50,2.968,0.796
Hypnagogic Array,Parallax Garden,Chonky,4,cheapest,111.3,81.5,6.65,9.9,50,2.226,0.597
Hypnagogic Array,Parallax Garden,Cruz,1,mean,608.0,582.7,28.60,57.2,50,12.160,0.506
Hypnagogic Array,Parallax Garden,Cruz,2,mean,304.0,291.4,14.30,28.6,50,6.080,0.253
Hypnagogic Array,Parallax Garden,Cruz,3,mean,202.7,194.2,9.53,19.1,50,4.053,0.169
Hypnagogic Array,Parallax Garden,Cruz,4,mean,152.0,145.7,7.15,14.3,50,3.040,0.126
Hypnagogic Array,Parallax Garden,Cruz,1,cheapest,576.1,325.8,28.04,51.2,50,11.522,5.006
Hypnagogic Array,Parallax Garden,Cruz,2,cheapest,288.0,162.9,14.02,25.6,50,5.761,2.503
Hypnagogic Array,Parallax Garden,Cruz,3,cheapest,192.0,108.6,9.35,17.1,50,3.841,1.669
Hypnagogic Array,Parallax Garden,Cruz,4,cheapest,144.0,81.5,7.01,12.8,50,2.880,1.251
Hypnagogic Array,Parallax Garden,Howler,1,mean,1156.0,582.7,27.15,103.9,125,9.248,4.586
Hypnagogic Array,Parallax Garden,Howler,2,mean,578.0,291.4,13.58,52.0,125,4.624,2.293
Hypnagogic Array,Parallax Garden,Howler,3,mean,385.3,194.2,9.05,34.6,125,3.083,1.529
Hypnagogic Array,Parallax Garden,Howler,4,mean,289.0,145.7,6.79,26.0,125,2.312,1.146
Hypnagogic Array,Parallax Garden,Howler,1,cheapest,1118.0,325.8,26.72,96.8,125,8.944,6.337
Hypnagogic Array,Parallax Garden,Howler,2,cheapest,559.0,162.9,13.36,48.4,125,4.472,3.169
Hypnagogic Array,Parallax Garden,Howler,3,cheapest,372.7,108.6,8.91,32.3,125,2.981,2.112
Hypnagogic Array,Parallax Garden,Howler,4,cheapest,279.5,81.5,6.68,24.2,125,2.236,1.584
Hypnagogic Array,Parallax Garden,Sandwave,1,mean,458.0,582.7,29.26,49.8,75,6.107,-1.663
Hypnagogic Array,Parallax Garden,Sandwave,2,mean,229.0,291.4,14.63,24.9,75,3.053,-0.831
Hypnagogic Array,Parallax Garden,Sandwave,3,mean,152.7,194.2,9.75,16.6,75,2.036,-0.554
Hypnagogic Array,Parallax Garden,Sandwave,4,mean,114.5,145.7,7.31,12.5,75,1.527,-0.416
Hypnagogic Array,Parallax Garden,Sandwave,1,cheapest,401.9,325.8,27.71,36.1,75,5.358,1.014
Hypnagogic Array,Parallax Garden,Sandwave,2,cheapest,200.9,162.9,13.86,18.0,75,2.679,0.507
Hypnagogic Array,Parallax Garden,Sandwave,3,cheapest,134.0,108.6,9.24,12.0,75,1.786,0.338
Hypnagogic Array,Parallax Garden,Sandwave,4,cheapest,100.5,81.5,6.93,9.0,75,1.340,0.254
Hypnagogic Array,Parallax Garden,Squiggle,1,mean,360.8,582.7,28.79,39.6,50,7.216,-4.439
Hypnagogic Array,Parallax Garden,Squiggle,2,mean,180.4,291.4,14.39,19.8,50,3.608,-2.220
Hypnagogic Array,Parallax Garden,Squiggle,3,mean,120.3,194.2,9.60,13.2,50,2.405,-1.480
Hypnagogic Array,Parallax Garden,Squiggle,4,mean,90.2,145.7,7.20,9.9,50,1.804,-1.110
Hypnagogic Array,Parallax Garden,Squiggle,1,cheapest,315.5,325.8,27.74,28.8,50,6.311,-0.205
Hypnagogic Array,Parallax Garden,Squiggle,2,cheapest,157.8,162.9,13.87,14.4,50,3.155,-0.103
Hypnagogic Array,Parallax Garden,Squiggle,3,cheapest,105.2,108.6,9.25,9.6,50,2.104,-0.068
Hypnagogic Array,Parallax Garden,Squiggle,4,cheapest,78.9,81.5,6.93,7.2,50,1.578,-0.051
Hypnagogic Array,Parallax Garden,Swoop,1,mean,701.8,582.7,31.08,67.7,110,6.380,1.082
Hypnagogic Array,Parallax Garden,Swoop,2,mean,350.9,291.4,15.54,33.8,110,3.190,0.541
Hypnagogic Array,Parallax Garden,Swoop,3,mean,233.9,194.2,10.36,22.6,110,2.127,0.361
Hypnagogic Array,Parallax Garden,Swoop,4,mean,175.5,145.7,7.77,16.9,110,1.595,0.271
Hypnagogic Array,Parallax Garden,Swoop,1,cheapest,655.6,325.8,30.11,58.5,110,5.960,2.998
Hypnagogic Array,Parallax Garden,Swoop,2,cheapest,327.8,162.9,15.05,29.2,110,2.980,1.499
Hypnagogic Array,Parallax Garden,Swoop,3,cheapest,218.5,108.6,10.04,19.5,110,1.987,0.999
Hypnagogic Array,Parallax Garden,Swoop,4,cheapest,163.9,81.5,7.53,14.6,110,1.490,0.749
Hypnagogic Array,Parallax Garden,Tumble,1,mean,437.5,582.7,27.86,45.3,50,8.749,-2.906
Hypnagogic Array,Parallax Garden,Tumble,2,mean,218.7,291.4,13.93,22.7,50,4.375,-1.453
Hypnagogic Array,Parallax Garden,Tumble,3,mean,145.8,194.2,9.29,15.1,50,2.916,-0.969
Hypnagogic Array,Parallax Garden,Tumble,4,mean,109.4,145.7,6.96,11.3,50,2.187,-0.726
Hypnagogic Array,Parallax Garden,Tumble,1,cheapest,393.9,325.8,27.12,35.4,50,7.879,1.363
Hypnagogic Array,Parallax Garden,Tumble,2,cheapest,197.0,162.9,13.56,17.7,50,3.939,0.681
Hypnagogic Array,Parallax Garden,Tumble,3,cheapest,131.3,108.6,9.04,11.8,50,2.626,0.454
Hypnagogic Array,Parallax Garden,Tumble,4,cheapest,98.5,81.5,6.78,8.8,50,1.970,0.341
Hypnagogic Array,Parallax Garden,Zip,1,mean,753.6,582.7,27.15,69.9,100,7.536,1.708
Hypnagogic Array,Parallax Garden,Zip,2,mean,376.8,291.4,13.57,34.9,100,3.768,0.854
Hypnagogic Array,Parallax Garden,Zip,3,mean,251.2,194.2,9.05,23.3,100,2.512,0.569
Hypnagogic Array,Parallax Garden,Zip,4,mean,188.4,145.7,6.79,17.5,100,1.884,0.427
Hypnagogic Array,Parallax Garden,Zip,1,cheapest,718.6,325.8,26.71,62.9,100,7.186,3.928
Hypnagogic Array,Parallax Garden,Zip,2,cheapest,359.3,162.9,13.36,31.5,100,3.593,1.964
Hypnagogic Array,Parallax Garden,Zip,3,cheapest,239.5,108.6,8.90,21.0,100,2.395,1.309
Hypnagogic Array,Parallax Garden,Zip,4,cheapest,179.7,81.5,6.68,15.7,100,1.797,0.982
Reverie Cluster,Funhouse Stumble,Chonky,1,mean,304.5,515.1,17.46,40.9,50,6.091,-4.210
Reverie Cluster,Funhouse Stumble,Chonky,2,mean,152.3,257.5,8.73,20.5,50,3.045,-2.105
Reverie Cluster,Funhouse Stumble,Chonky,3,mean,101.5,171.7,5.82,13.6,50,2.030,-1.403
Reverie Cluster,Funhouse Stumble,Chonky,4,mean,76.1,128.8,4.36,10.2,50,1.523,-1.053
Reverie Cluster,Funhouse Stumble,Chonky,1,cheapest,304.5,466.4,17.46,39.1,50,6.089,-3.239
Reverie Cluster,Funhouse Stumble,Chonky,2,cheapest,152.2,233.2,8.73,19.6,50,3.045,-1.619
Reverie Cluster,Funhouse Stumble,Chonky,3,cheapest,101.5,155.5,5.82,13.0,50,2.030,-1.080
Reverie Cluster,Funhouse Stumble,Chonky,4,cheapest,76.1,116.6,4.36,9.8,50,1.522,-0.810
Reverie Cluster,Funhouse Stumble,Cruz,1,mean,400.8,515.1,18.43,54.3,50,8.016,-2.285
Reverie Cluster,Funhouse Stumble,Cruz,2,mean,200.4,257.5,9.22,27.2,50,4.008,-1.142
Reverie Cluster,Funhouse Stumble,Cruz,3,mean,133.6,171.7,6.14,18.1,50,2.672,-0.762
Reverie Cluster,Funhouse Stumble,Cruz,4,mean,100.2,128.8,4.61,13.6,50,2.004,-0.571
Reverie Cluster,Funhouse Stumble,Cruz,1,cheapest,397.6,466.4,18.39,50.9,50,7.952,-1.376
Reverie Cluster,Funhouse Stumble,Cruz,2,cheapest,198.8,233.2,9.20,25.4,50,3.976,-0.688
Reverie Cluster,Funhouse Stumble,Cruz,3,cheapest,132.5,155.5,6.13,17.0,50,2.651,-0.459
Reverie Cluster,Funhouse Stumble,Cruz,4,cheapest,99.4,116.6,4.60,12.7,50,1.988,-0.344
Reverie Cluster,Funhouse Stumble,Howler,1,mean,762.4,515.1,17.71,100.2,125,6.099,1.979
Reverie Cluster,Funhouse Stumble,Howler,2,mean,381.2,257.5,8.85,50.1,125,3.050,0.989
Reverie Cluster,Funhouse Stumble,Howler,3,mean,254.1,171.7,5.90,33.4,125,2.033,0.660
Reverie Cluster,Funhouse Stumble,Howler,4,mean,190.6,128.8,4.43,25.1,125,1.525,0.495
Reverie Cluster,Funhouse Stumble,Howler,1,cheapest,758.3,466.4,17.66,96.1,125,6.067,2.335
Reverie Cluster,Funhouse Stumble,Howler,2,cheapest,379.2,233.2,8.83,48.1,125,3.033,1.168
Reverie Cluster,Funhouse Stumble,Howler,3,cheapest,252.8,155.5,5.89,32.0,125,2.022,0.778
Reverie Cluster,Funhouse Stumble,Howler,4,cheapest,189.6,116.6,4.42,24.0,125,1.517,0.584
Reverie Cluster,Funhouse Stumble,Sandwave,1,mean,320.2,515.1,19.47,46.1,75,4.269,-2.598
Reverie Cluster,Funhouse Stumble,Sandwave,2,mean,160.1,257.5,9.74,23.1,75,2.135,-1.299
Reverie Cluster,Funhouse Stumble,Sandwave,3,mean,106.7,171.7,6.49,15.4,75,1.423,-0.866
Reverie Cluster,Funhouse Stumble,Sandwave,4,mean,80.0,128.8,4.87,11.5,75,1.067,-0.650
Reverie Cluster,Funhouse Stumble,Sandwave,1,cheapest,306.5,466.4,18.97,39.3,75,4.087,-2.131
Reverie Cluster,Funhouse Stumble,Sandwave,2,cheapest,153.3,233.2,9.49,19.7,75,2.044,-1.066
Reverie Cluster,Funhouse Stumble,Sandwave,3,cheapest,102.2,155.5,6.32,13.1,75,1.362,-0.710
Reverie Cluster,Funhouse Stumble,Sandwave,4,cheapest,76.6,116.6,4.74,9.8,75,1.022,-0.533
Reverie Cluster,Funhouse Stumble,Squiggle,1,mean,251.7,515.1,18.81,36.4,50,5.034,-5.267
Reverie Cluster,Funhouse Stumble,Squiggle,2,mean,125.8,257.5,9.41,18.2,50,2.517,-2.634
Reverie Cluster,Funhouse Stumble,Squiggle,3,mean,83.9,171.7,6.27,12.1,50,1.678,-1.756
Reverie Cluster,Funhouse Stumble,Squiggle,4,mean,62.9,128.8,4.70,9.1,50,1.258,-1.317
Reverie Cluster,Funhouse Stumble,Squiggle,1,cheapest,242.2,466.4,18.51,31.3,50,4.844,-4.484
Reverie Cluster,Funhouse Stumble,Squiggle,2,cheapest,121.1,233.2,9.25,15.7,50,2.422,-2.242
Reverie Cluster,Funhouse Stumble,Squiggle,3,cheapest,80.7,155.5,6.17,10.4,50,1.615,-1.495
Reverie Cluster,Funhouse Stumble,Squiggle,4,cheapest,60.5,116.6,4.63,7.8,50,1.211,-1.121
Reverie Cluster,Funhouse Stumble,Swoop,1,mean,459.6,515.1,19.83,63.0,110,4.179,-0.504
Reverie Cluster,Funhouse Stumble,Swoop,2,mean,229.8,257.5,9.92,31.5,110,2.089,-0.252
Reverie Cluster,Funhouse Stumble,Swoop,3,mean,153.2,171.7,6.61,21.0,110,1.393,-0.168
Reverie Cluster,Funhouse Stumble,Swoop,4,mean,114.9,128.8,4.96,15.8,110,1.045,-0.126
Reverie Cluster,Funhouse Stumble,Swoop,1,cheapest,453.4,466.4,19.73,58.0,110,4.122,-0.118
Reverie Cluster,Funhouse Stumble,Swoop,2,cheapest,226.7,233.2,9.86,29.0,110,2.061,-0.059
Reverie Cluster,Funhouse Stumble,Swoop,3,cheapest,151.1,155.5,6.58,19.3,110,1.374,-0.039
Reverie Cluster,Funhouse Stumble,Swoop,4,cheapest,113.3,116.6,4.93,14.5,110,1.030,-0.030
Reverie Cluster,Funhouse Stumble,Tumble,1,mean,302.3,515.1,18.25,42.8,50,6.045,-4.256
Reverie Cluster,Funhouse Stumble,Tumble,2,mean,151.1,257.5,9.13,21.4,50,3.023,-2.128
Reverie Cluster,Funhouse Stumble,Tumble,3,mean,100.8,171.7,6.08,14.3,50,2.015,-1.419
Reverie Cluster,Funhouse Stumble,Tumble,4,mean,75.6,128.8,4.56,10.7,50,1.511,-1.064
Reverie Cluster,Funhouse Stumble,Tumble,1,cheapest,294.2,466.4,18.09,37.8,50,5.885,-3.443
Reverie Cluster,Funhouse Stumble,Tumble,2,cheapest,147.1,233.2,9.04,18.9,50,2.942,-1.722
Reverie Cluster,Funhouse Stumble,Tumble,3,cheapest,98.1,155.5,6.03,12.6,50,1.962,-1.148
Reverie Cluster,Funhouse Stumble,Tumble,4,cheapest,73.6,116.6,4.52,9.5,50,1.471,-0.861
Reverie Cluster,Funhouse Stumble,Zip,1,mean,501.9,515.1,17.70,67.2,100,5.019,-0.132
Reverie Cluster,Funhouse Stumble,Zip,2,mean,250.9,257.5,8.85,33.6,100,2.509,-0.066
Reverie Cluster,Funhouse Stumble,Zip,3,mean,167.3,171.7,5.90,22.4,100,1.673,-0.044
Reverie Cluster,Funhouse Stumble,Zip,4,mean,125.5,128.8,4.43,16.8,100,1.255,-0.033
Reverie Cluster,Funhouse Stumble,Zip,1,cheapest,497.6,466.4,17.66,63.4,100,4.976,0.312
Reverie Cluster,Funhouse Stumble,Zip,2,cheapest,248.8,233.2,8.83,31.7,100,2.488,0.156
Reverie Cluster,Funhouse Stumble,Zip,3,cheapest,165.9,155.5,5.89,21.1,100,1.659,0.104
Reverie Cluster,Funhouse Stumble,Zip,4,cheapest,124.4,116.6,4.41,15.8,100,1.244,0.078
Reverie Cluster,Opalite,Chonky,1,mean,297.6,387.7,17.33,49.4,50,5.952,-1.801
Reverie Cluster,Opalite,Chonky,2,mean,148.8,193.8,8.67,24.7,50,2.976,-0.901
Reverie Cluster,Opalite,Chonky,3,mean,99.2,129.2,5.78,16.5,50,1.984,-0.600
Reverie Cluster,Opalite,Chonky,4,mean,74.4,96.9,4.33,12.3,50,1.488,-0.450
Reverie Cluster,Opalite,Chonky,1,cheapest,267.9,97.6,16.84,33.6,50,5.357,3.405
Reverie Cluster,Opalite,Chonky,2,cheapest,133.9,48.8,8.42,16.8,50,2.679,1.703
Reverie Cluster,Opalite,Chonky,3,cheapest,89.3,32.5,5.61,11.2,50,1.786,1.135
Reverie Cluster,Opalite,Chonky,4,cheapest,67.0,24.4,4.21,8.4,50,1.339,0.851
Reverie Cluster,Opalite,Cruz,1,mean,386.6,387.7,18.17,64.1,50,7.731,-0.023
Reverie Cluster,Opalite,Cruz,2,mean,193.3,193.8,9.08,32.0,50,3.866,-0.011
Reverie Cluster,Opalite,Cruz,3,mean,128.9,129.2,6.06,21.4,50,2.577,-0.008
Reverie Cluster,Opalite,Cruz,4,mean,96.6,96.9,4.54,16.0,50,1.933,-0.006
Reverie Cluster,Opalite,Cruz,1,cheapest,340.5,97.6,17.29,42.6,50,6.810,4.858
Reverie Cluster,Opalite,Cruz,2,cheapest,170.2,48.8,8.65,21.3,50,3.405,2.429
Reverie Cluster,Opalite,Cruz,3,cheapest,113.5,32.5,5.76,14.2,50,2.270,1.619
Reverie Cluster,Opalite,Cruz,4,cheapest,85.1,24.4,4.32,10.7,50,1.702,1.214
Reverie Cluster,Opalite,Howler,1,mean,745.1,387.7,17.50,111.5,125,5.961,2.859
Reverie Cluster,Opalite,Howler,2,mean,372.6,193.8,8.75,55.7,125,2.981,1.430
Reverie Cluster,Opalite,Howler,3,mean,248.4,129.2,5.83,37.2,125,1.987,0.953
Reverie Cluster,Opalite,Howler,4,mean,186.3,96.9,4.38,27.9,125,1.490,0.715
Reverie Cluster,Opalite,Howler,1,cheapest,690.6,97.6,16.87,86.4,125,5.525,4.744
Reverie Cluster,Opalite,Howler,2,cheapest,345.3,48.8,8.43,43.2,125,2.762,2.372
Reverie Cluster,Opalite,Howler,3,cheapest,230.2,32.5,5.62,28.8,125,1.842,1.581
Reverie Cluster,Opalite,Howler,4,cheapest,172.6,24.4,4.22,21.6,125,1.381,1.186
Reverie Cluster,Opalite,Sandwave,1,mean,295.0,387.7,18.78,51.6,75,3.933,-1.236
Reverie Cluster,Opalite,Sandwave,2,mean,147.5,193.8,9.39,25.8,75,1.966,-0.618
Reverie Cluster,Opalite,Sandwave,3,mean,98.3,129.2,6.26,17.2,75,1.311,-0.412
Reverie Cluster,Opalite,Sandwave,4,mean,73.7,96.9,4.70,12.9,75,0.983,-0.309
Reverie Cluster,Opalite,Sandwave,1,cheapest,231.6,97.6,17.15,29.0,75,3.088,1.786
Reverie Cluster,Opalite,Sandwave,2,cheapest,115.8,48.8,8.57,14.5,75,1.544,0.893
Reverie Cluster,Opalite,Sandwave,3,cheapest,77.2,32.5,5.72,9.7,75,1.029,0.595
Reverie Cluster,Opalite,Sandwave,4,cheapest,57.9,24.4,4.29,7.3,75,0.772,0.447
Reverie Cluster,Opalite,Squiggle,1,mean,233.0,387.7,18.50,42.9,50,4.660,-3.094
Reverie Cluster,Opalite,Squiggle,2,mean,116.5,193.8,9.25,21.4,50,2.330,-1.547
Reverie Cluster,Opalite,Squiggle,3,mean,77.7,129.2,6.17,14.3,50,1.553,-1.031
Reverie Cluster,Opalite,Squiggle,4,mean,58.2,96.9,4.63,10.7,50,1.165,-0.774
Reverie Cluster,Opalite,Squiggle,1,cheapest,178.3,97.6,17.18,22.4,50,3.567,1.615
Reverie Cluster,Opalite,Squiggle,2,cheapest,89.2,48.8,8.59,11.2,50,1.783,0.807
Reverie Cluster,Opalite,Squiggle,3,cheapest,59.4,32.5,5.73,7.5,50,1.189,0.538
Reverie Cluster,Opalite,Squiggle,4,cheapest,44.6,24.4,4.30,5.6,50,0.892,0.404
Reverie Cluster,Opalite,Swoop,1,mean,438.6,387.7,19.37,74.5,110,3.987,0.463
Reverie Cluster,Opalite,Swoop,2,mean,219.3,193.8,9.69,37.3,110,1.994,0.231
Reverie Cluster,Opalite,Swoop,3,mean,146.2,129.2,6.46,24.8,110,1.329,0.154
Reverie Cluster,Opalite,Swoop,4,mean,109.6,96.9,4.84,18.6,110,0.997,0.116
Reverie Cluster,Opalite,Swoop,1,cheapest,376.0,97.6,17.95,47.1,110,3.418,2.531
Reverie Cluster,Opalite,Swoop,2,cheapest,188.0,48.8,8.97,23.5,110,1.709,1.265
Reverie Cluster,Opalite,Swoop,3,cheapest,125.3,32.5,5.98,15.7,110,1.139,0.844
Reverie Cluster,Opalite,Swoop,4,cheapest,94.0,24.4,4.49,11.8,110,0.854,0.633
Reverie Cluster,Opalite,Tumble,1,mean,282.0,387.7,17.91,49.7,50,5.641,-2.113
Reverie Cluster,Opalite,Tumble,2,mean,141.0,193.8,8.95,24.8,50,2.820,-1.057
Reverie Cluster,Opalite,Tumble,3,mean,94.0,129.2,5.97,16.6,50,1.880,-0.704
Reverie Cluster,Opalite,Tumble,4,mean,70.5,96.9,4.48,12.4,50,1.410,-0.528
Reverie Cluster,Opalite,Tumble,1,cheapest,229.4,97.6,16.98,28.8,50,4.588,2.636
Reverie Cluster,Opalite,Tumble,2,cheapest,114.7,48.8,8.49,14.4,50,2.294,1.318
Reverie Cluster,Opalite,Tumble,3,cheapest,76.5,32.5,5.66,9.6,50,1.529,0.879
Reverie Cluster,Opalite,Tumble,4,cheapest,57.4,24.4,4.25,7.2,50,1.147,0.659
Reverie Cluster,Opalite,Zip,1,mean,485.9,387.7,17.50,76.3,100,4.859,0.982
Reverie Cluster,Opalite,Zip,2,mean,243.0,193.8,8.75,38.2,100,2.430,0.491
Reverie Cluster,Opalite,Zip,3,mean,162.0,129.2,5.83,25.4,100,1.620,0.327
Reverie Cluster,Opalite,Zip,4,mean,121.5,96.9,4.37,19.1,100,1.215,0.246
Reverie Cluster,Opalite,Zip,1,cheapest,437.9,97.6,16.87,54.8,100,4.379,3.403
Reverie Cluster,Opalite,Zip,2,cheapest,218.9,48.8,8.43,27.4,100,2.189,1.701
Reverie Cluster,Opalite,Zip,3,cheapest,146.0,32.5,5.62,18.3,100,1.460,1.134
Reverie Cluster,Opalite,Zip,4,cheapest,109.5,24.4,4.22,13.7,100,1.095,0.851
Fugue Frontier,Rooftop Hop,Chonky,1,mean,308.1,401.0,17.49,42.8,50,6.162,-1.859
Fugue Frontier,Rooftop Hop,Chonky,2,mean,154.1,200.5,8.75,21.4,50,3.081,-0.929
Fugue Frontier,Rooftop Hop,Chonky,3,mean,102.7,133.7,5.83,14.3,50,2.054,-0.620
Fugue Frontier,Rooftop Hop,Chonky,4,mean,77.0,100.3,4.37,10.7,50,1.541,-0.465
Fugue Frontier,Rooftop Hop,Chonky,1,cheapest,306.9,292.8,17.48,38.6,50,6.137,0.281
Fugue Frontier,Rooftop Hop,Chonky,2,cheapest,153.4,146.4,8.74,19.3,50,3.069,0.141
Fugue Frontier,Rooftop Hop,Chonky,3,cheapest,102.3,97.6,5.83,12.9,50,2.046,0.094
Fugue Frontier,Rooftop Hop,Chonky,4,cheapest,76.7,73.2,4.37,9.6,50,1.534,0.070
Fugue Frontier,Rooftop Hop,Cruz,1,mean,397.4,401.0,18.39,55.2,50,7.949,-0.072
Fugue Frontier,Rooftop Hop,Cruz,2,mean,198.7,200.5,9.19,27.6,50,3.974,-0.036
Fugue Frontier,Rooftop Hop,Cruz,3,mean,132.5,133.7,6.13,18.4,50,2.650,-0.024
Fugue Frontier,Rooftop Hop,Cruz,4,mean,99.4,100.3,4.60,13.8,50,1.987,-0.018
Fugue Frontier,Rooftop Hop,Cruz,1,cheapest,389.9,292.8,18.29,49.0,50,7.799,1.943
Fugue Frontier,Rooftop Hop,Cruz,2,cheapest,195.0,146.4,9.14,24.5,50,3.899,0.971
Fugue Frontier,Rooftop Hop,Cruz,3,cheapest,130.0,97.6,6.10,16.3,50,2.600,0.648
Fugue Frontier,Rooftop Hop,Cruz,4,cheapest,97.5,73.2,4.57,12.2,50,1.950,0.486
Fugue Frontier,Rooftop Hop,Howler,1,mean,757.4,401.0,17.64,101.1,125,6.059,2.851
Fugue Frontier,Rooftop Hop,Howler,2,mean,378.7,200.5,8.82,50.5,125,3.030,1.425
Fugue Frontier,Rooftop Hop,Howler,3,mean,252.5,133.7,5.88,33.7,125,2.020,0.950
Fugue Frontier,Rooftop Hop,Howler,4,mean,189.4,100.3,4.41,25.3,125,1.515,0.713
Fugue Frontier,Rooftop Hop,Howler,1,cheapest,748.1,292.8,17.54,93.7,125,5.985,3.643
Fugue Frontier,Rooftop Hop,Howler,2,cheapest,374.1,146.4,8.77,46.9,125,2.992,1.821
Fugue Frontier,Rooftop Hop,Howler,3,cheapest,249.4,97.6,5.85,31.2,125,1.995,1.214
Fugue Frontier,Rooftop Hop,Howler,4,cheapest,187.0,73.2,4.38,23.4,125,1.496,0.911
Fugue Frontier,Rooftop Hop,Sandwave,1,mean,299.1,401.0,18.77,45.3,75,3.988,-1.359
Fugue Frontier,Rooftop Hop,Sandwave,2,mean,149.6,200.5,9.39,22.7,75,1.994,-0.679
Fugue Frontier,Rooftop Hop,Sandwave,3,mean,99.7,133.7,6.26,15.1,75,1.329,-0.453
Fugue Frontier,Rooftop Hop,Sandwave,4,mean,74.8,100.3,4.69,11.3,75,0.997,-0.340
Fugue Frontier,Rooftop Hop,Sandwave,1,cheapest,276.3,292.8,18.08,34.8,75,3.684,-0.220
Fugue Frontier,Rooftop Hop,Sandwave,2,cheapest,138.1,146.4,9.04,17.4,75,1.842,-0.110
Fugue Frontier,Rooftop Hop,Sandwave,3,cheapest,92.1,97.6,6.03,11.6,75,1.228,-0.073
Fugue Frontier,Rooftop Hop,Sandwave,4,cheapest,69.1,73.2,4.52,8.7,75,0.921,-0.055
Fugue Frontier,Rooftop Hop,Squiggle,1,mean,238.0,401.0,18.57,35.8,50,4.760,-3.261
Fugue Frontier,Rooftop Hop,Squiggle,2,mean,119.0,200.5,9.29,17.9,50,2.380,-1.630
Fugue Frontier,Rooftop Hop,Squiggle,3,mean,79.3,133.7,6.19,11.9,50,1.587,-1.087
Fugue Frontier,Rooftop Hop,Squiggle,4,mean,59.5,100.3,4.64,9.0,50,1.190,-0.815
Fugue Frontier,Rooftop Hop,Squiggle,1,cheapest,220.1,292.8,18.11,27.7,50,4.402,-1.454
Fugue Frontier,Rooftop Hop,Squiggle,2,cheapest,110.0,146.4,9.05,13.9,50,2.201,-0.727
Fugue Frontier,Rooftop Hop,Squiggle,3,cheapest,73.4,97.6,6.04,9.2,50,1.467,-0.485
Fugue Frontier,Rooftop Hop,Squiggle,4,cheapest,55.0,73.2,4.53,6.9,50,1.100,-0.364
Fugue Frontier,Rooftop Hop,Swoop,1,mean,450.6,401.0,19.68,63.2,110,4.097,0.451
Fugue Frontier,Rooftop Hop,Swoop,2,mean,225.3,200.5,9.84,31.6,110,2.048,0.225
Fugue Frontier,Rooftop Hop,Swoop,3,mean,150.2,133.7,6.56,21.1,110,1.366,0.150
Fugue Frontier,Rooftop Hop,Swoop,4,mean,112.7,100.3,4.92,15.8,110,1.024,0.113
Fugue Frontier,Rooftop Hop,Swoop,1,cheapest,437.7,292.8,19.45,54.9,110,3.979,1.317
Fugue Frontier,Rooftop Hop,Swoop,2,cheapest,218.8,146.4,9.73,27.5,110,1.989,0.658
Fugue Frontier,Rooftop Hop,Swoop,3,cheapest,145.9,97.6,6.48,18.3,110,1.326,0.439
Fugue Frontier,Rooftop Hop,Swoop,4,cheapest,109.4,73.2,4.86,13.7,110,0.995,0.329
Fugue Frontier,Rooftop Hop,Tumble,1,mean,288.0,401.0,18.01,41.6,50,5.760,-2.261
Fugue Frontier,Rooftop Hop,Tumble,2,mean,144.0,200.5,9.01,20.8,50,2.880,-1.130
Fugue Frontier,Rooftop Hop,Tumble,3,mean,96.0,133.7,6.00,13.9,50,1.920,-0.754
Fugue Frontier,Rooftop Hop,Tumble,4,mean,72.0,100.3,4.50,10.4,50,1.440,-0.565
Fugue Frontier,Rooftop Hop,Tumble,1,cheapest,272.1,292.8,17.76,34.2,50,5.442,-0.414
Fugue Frontier,Rooftop Hop,Tumble,2,cheapest,136.0,146.4,8.88,17.1,50,2.721,-0.207
Fugue Frontier,Rooftop Hop,Tumble,3,cheapest,90.7,97.6,5.92,11.4,50,1.814,-0.138
Fugue Frontier,Rooftop Hop,Tumble,4,cheapest,68.0,73.2,4.44,8.6,50,1.360,-0.104
Fugue Frontier,Rooftop Hop,Zip,1,mean,495.6,401.0,17.63,67.5,100,4.956,0.946
Fugue Frontier,Rooftop Hop,Zip,2,mean,247.8,200.5,8.82,33.7,100,2.478,0.473
Fugue Frontier,Rooftop Hop,Zip,3,mean,165.2,133.7,5.88,22.5,100,1.652,0.315
Fugue Frontier,Rooftop Hop,Zip,4,mean,123.9,100.3,4.41,16.9,100,1.239,0.236
Fugue Frontier,Rooftop Hop,Zip,1,cheapest,485.9,292.8,17.53,61.0,100,4.859,1.931
Fugue Frontier,Rooftop Hop,Zip,2,cheapest,243.0,146.4,8.77,30.5,100,2.430,0.966
Fugue Frontier,Rooftop Hop,Zip,3,cheapest,162.0,97.6,5.84,20.3,100,1.620,0.644
Fugue Frontier,Rooftop Hop,Zip,4,cheapest,121.5,73.2,4.38,15.2,100,1.215,0.483
```

</details>
