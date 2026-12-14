# Energy Audit — Generated Tables

_Generated 2026-12-13 11:23 by Tools/Astral Planes/Report Motif Energy Budget (Assets/Editor/MotifEnergyReport.cs). Do not hand-edit; see docs/audits/ENERGY_AUDIT.md for the analysis._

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
| Swoop | 175 | 20.0 | 8.75 | 0.0 | 3 | 2 | 2 | 0.00 | 0.79 | 0.87 | 1.00 | 1.22 | 1.26 |
| Tumble | 50 | 12.5 | 4.00 | 0.0 | 3 | 2 | 1 | 0.00 | 0.25 | 0.30 | 0.39 | 0.57 | 0.61 |
| Zip | 100 | 25.0 | 4.00 | 0.0 | 3 | 2 | 2 | 0.00 | 0.43 | 0.48 | 0.55 | 0.66 | 0.68 |

## Role energy — ship × role (fuel per role cell, docs/audits/ENERGY_AUDIT.md §7–8)

Role Energy ON: note fuel 5.0→16.0, carve 1.00/cell × pressure (h × (1 − bypass) / chip^0.75), pushback max 0.60, fresh yield 0.10→0.60 (lerp by hardness h).

Each cell: **fresh net** (yield − chip cost, first carve) / **regrown cost** (chip cost only). Positive = the ship gains fuel carving that role. Boost burn while carving is extra.

| Ship | chip / bypass | Rhythm h0.10 | Lead h0.30 | Harmony h0.50 | Groove (soft) h0.55 | Bass h0.78 | Groove (hard) h0.85 |
|---|---|---|---|---|---|---|---|
| Chonky | 2 / 0.8 | -0.11 / −0.26 | -0.04 / −0.29 | +0.04 / −0.31 | +0.06 / −0.32 | +0.15 / −0.34 | +0.17 / −0.35 |
| Cruz | 3 / 0.0 | -0.14 / −0.29 | -0.13 / −0.38 | -0.12 / −0.47 | -0.12 / −0.49 | -0.10 / −0.59 | -0.10 / −0.62 |
| Howler | 3 / 0.0 | -0.14 / −0.29 | -0.13 / −0.38 | -0.12 / −0.47 | -0.12 / −0.49 | -0.10 / −0.59 | -0.10 / −0.62 |
| Sandwave | 1 / 0.0 | -0.20 / −0.35 | -0.30 / −0.55 | -0.40 / −0.75 | -0.43 / −0.80 | -0.54 / −1.03 | -0.58 / −1.10 |
| Squiggle | 1 / 0.0 | -0.20 / −0.35 | -0.30 / −0.55 | -0.40 / −0.75 | -0.43 / −0.80 | -0.54 / −1.03 | -0.58 / −1.10 |
| Swoop | 2 / 0.0 | -0.16 / −0.31 | -0.18 / −0.43 | -0.20 / −0.55 | -0.20 / −0.58 | -0.22 / −0.71 | -0.23 / −0.76 |
| Tumble | 1 / 0.0 | -0.20 / −0.35 | -0.30 / −0.55 | -0.40 / −0.75 | -0.43 / −0.80 | -0.54 / −1.03 | -0.58 / −1.10 |
| Zip | 2 / 0.0 | -0.16 / −0.31 | -0.18 / −0.43 | -0.20 / −0.55 | -0.20 / −0.58 | -0.22 / −0.71 | -0.23 / −0.76 |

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
| Simple Loops | Tutorial Motif | 2 | 4 | Lead 2/2/2/2@0.30 | Strokes - Boulder Scatter | 39 | 0.00 | 4.0 | 4 | 33 | 85 |  |
| Phase One | Platform Zero | 2 | 8 | Bass 3/3/3/3@0.78, Lead 1/1/1/1@0.30 | Tunnels - Boulevards | 33 | 0.00 | 4.0 | 2 | 49 | 86 |  |
| Phase One | Ascending | 3 | 8 | Bass 7/7/7/7@0.78, Lead 4/4/4/4@0.30 | Tunnels - Long Hallways | 34 | 0.25 | 16.5 | 12 | 192 | 145 |  |
| Phase One | Arrival | 2 | 8 | Bass 4/4/4/4@0.78, Lead 5/5/5/5@0.30 | Tunnels - Braided Loops | 35 | 0.18 | 9.0 | 10 | 96 | 93 |  |
| Phase One | Space | 2 | 8 | Bass 3/3/3/3@0.78, Lead 5/5/5/5@0.30 | Tunnels - Gentle Chambers | 48 | 0.14 | 8.0 | 10 | 82 | 92 |  |
| Phase One | Adventure Awaits | 4 | 8 | Bass 4/4/4/4@0.78, Lead 8/8/8/8@0.30 | Tunnels - Braided Loops Existing | 45 | 0.29 | 24.0 | 32 | 241 | 194 |  |
| Phase One | A New Discovery | 3 | 12 | Bass 5/5/5/5@0.78, Lead 8/8/8/8@0.30, Harmony 4/4/4/4@0.58 | Tunnels - Braided Loops Existing | 45 | 0.27 | 17.0 | 12 | 180 | 145 |  |
| New World | Curiosities | 3 | 12 | Bass 5/5/5/5@0.78, Lead 17/17/17/17@0.30, Harmony 4/4/4/4@0.58 | Rings - Nested Boxes | 40 | 0.49 | 26.0 | 12 | 254 | 154 |  |
| New World | Picking Up | 3 | 12 | Bass 14/14/14/14@0.78, Lead 11/11/11/11@0.30, Harmony 5/5/5/5@0.58 | Rings - Nested Boxes | 40 | 0.57 | 30.0 | 15 | 338 | 165 |  |
| New World | Grand Entrance | 3 | 12 | Bass 2/2/2/2@0.78, Lead 24/24/24/24@0.30, Harmony 8/8/8/8@0.58 | Rings - Nested Boxes | 41 | 0.67 | 34.0 | 6 | 317 | 162 |  |
| New World | The View | 4 | 12 | Bass 3/3/3/3@0.78, Lead 10/10/10/10@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 40 | 0.55 | 38.7 | 12 | 407 | 213 |  |
| New World | Reminisce | 3 | 12 | Bass 3/3/3/3@0.78, Lead 16/16/16/16@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 41 | 0.69 | 35.0 | 9 | 355 | 167 |  |
| Somnambulist Station | Switchyard | 5 | 32 | Bass 5/5/5/5@0.78, Rhythm 3/3/3/3@0.10, Rhythm#1 5/5/5/5@0.10, Rhythm#2 3/3/3/3@0.10, Rhythm#3 6/6/6/6@0.10, Lead 5/3/3/5@0.25, Groove 4/4/4/4@0.55, Harmony 2/2/2/2@0.48 | Tunnels - Long Hallways | 34 | 0.23 | 20.0 | 15 | 167 | 223 |  |
| Somnambulist Station | Last Light Boogie | 6 | 16 | Bass 6/6/6/6@0.78, Rhythm 2/4/4/3@0.10, Harmony 4/4/4/4@0.48, Lead 10/10/5/5@0.25 | Tunnels - Braided Loops | 35 | 0.22 | 31.1 | 21 | 300 | 280 |  |
| Somnambulist Station | Platform Zero Remix | 6 | 16 | Bass 3/3/3/3@0.78, Harmony 3/3/3/3@0.48, Rhythm 2/2/2/2@0.10, Lead 16/1/16/1@0.25 | Tunnels - Boulevards | 24 | 0.15 | 24.8 | 14 | 224 | 266 |  |
| Tranceway | Phantom Strut | 8 | 24 | Bass 5/5/5/5@0.78, Lead 7/7/7/7@0.30, Rhythm 4/4/4/4@0.10, Rhythm#1 4/4/4/4@0.10, Rhythm#2 4/4/4/4@0.10, Groove 4/4/4/4@0.85 | Lanes - Wavy Currents | 26 | 0.18 | 37.3 | 32 | 342 | 363 |  |
| Tranceway | Assembly Line Shuffle | 8 | 16 | Bass 6/6/6/6@0.78, Groove 4/4/4/4@0.85, Lead 14/14/14/14@0.30, Harmony 1/1/1/1@0.58 | Lanes - Dashed Strafes | 24 | 0.31 | 50.0 | 60 | 533 | 387 |  |
| Tranceway | Machine Room | 4 | 24 | Bass 8/8/8/8@0.78, Harmony 8/8/8/8@0.58, Lead 16/16/16/16@0.30, Rhythm 10/10/10/10@0.10, Rhythm#1 8/8/8/8@0.10, Rhythm#2 8/8/8/8@0.10 | Lanes - Fat Ribbons | 35 | 0.54 | 38.7 | 32 | 327 | 205 |  |
| Tranceway | Midnight Junction | 7 | 16 | Bass 3/3/3/3@0.78, Harmony 5/5/5/5@0.58, Lead 6/6/6/6@0.30, Rhythm 3/3/3/3@0.10 | Lanes - Diamond Lattice | 23 | 0.17 | 29.8 | 30 | 290 | 314 |  |
| Hypnagogic Array | Silhouette Ballroom | 6 | 12 | Harmony 4/4/4/4@0.48, Bass 6/6/6/6@0.78, Lead 4/4/4/4@0.30 | Boxes - Round Clearings | 54 | 0.17 | 28.0 | 24 | 311 | 287 |  |
| Hypnagogic Array | Parallax Garden | 12 | 20 | Bass 7/7/7/7@0.78, Groove 6/6/6/6@0.55, Harmony 2/2/2/2@0.48, Rhythm 6/6/6/6@0.10, Rhythm#1 4/4/4/4@0.10 | Boxes - Plus Plazas | 69 | 0.47 | 60.0 | 48 | 583 | 580 |  |
| Reverie Cluster | Funhouse Stumble | 8 | 16 | Bass 5/5/5/5@0.78, Harmony 6/6/6/6@0.48, Groove 5/5/5/5@0.55, Lead 6/7/4/6@0.70 | Rings - Spiral Gates | 33 | 0.25 | 43.5 | 44 | 515 | 386 |  |
| Reverie Cluster | Opalite | 8 | 28 | Bass 7/7/7/7@0.78, Groove 4/4/4/4@0.85, Harmony 3/3/3/3@0.58, Lead 14/14/14/14@0.30, Rhythm 2/2/2/2@0.10, Rhythm#1 2/2/2/2@0.10, Rhythm#2 2/2/2/2@0.10 | Rings - Widening Orbits | 33 | 0.20 | 38.9 | 16 | 388 | 371 |  |
| Fugue Frontier | Rooftop Hop | 8 | 24 | Lead 9/9/9/9@0.30, Rhythm 6/6/6/6@0.10, Rhythm#1 6/6/6/6@0.10, Rhythm#2 7/7/7/7@0.10, Groove 2/2/2/2@0.85, Bass 6/6/6/6@0.78 | Strokes - Starburst | 31 | 0.28 | 48.0 | 48 | 401 | 374 |  |

`*` = wall fraction from the fallback table (maze sim unavailable).

## Tank ratio, 1 player — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 1.30 (0.63) | 1.68 (1.01) | 1.38 (1.11) | 0.76 (0.32) | 0.87 (0.21) | 0.53 (0.35) | 1.13 (0.46) | 1.08 (0.75) |
| Platform Zero | 1.30 (0.32) | 1.69 (0.71) | 1.38 (0.99) | 0.81 (0.16) | 0.92 (-0.06) | 0.54 (0.26) | 1.17 (0.19) | 1.09 (0.60) |
| Ascending | 2.09 (-1.76) | 2.81 (-1.04) ! | 2.21 (0.67) | 1.48 (-1.08) | 1.71 (-2.14) | 0.93 (-0.17) | 2.07 (-1.78) | 1.78 (-0.14) |
| Arrival | 1.36 (-0.55) | 1.81 (-0.11) | 1.44 (0.67) | 0.91 (-0.37) | 1.04 (-0.87) | 0.59 (0.04) | 1.29 (-0.63) | 1.15 (0.19) |
| Space | 1.36 (-0.28) | 1.81 (0.16) | 1.44 (0.78) | 0.88 (-0.21) | 1.02 (-0.63) | 0.59 (0.12) | 1.27 (-0.38) | 1.15 (0.33) |
| Adventure Awaits | 2.82 (-2.00) | 3.79 (-1.03) | 2.97 (1.04) | 1.92 (-1.30) | 2.22 (-2.61) | 1.26 (-0.12) | 2.73 (-2.10) | 2.39 (-0.02) |
| A New Discovery | 2.11 (-1.49) | 2.83 (-0.76) | 2.22 (0.79) | 1.44 (-0.96) | 1.66 (-1.93) | 0.94 (-0.09) | 2.04 (-1.55) | 1.79 (-0.01) |
| Curiosities | 2.21 (-2.88) | 3.01 (-2.08) ! | 2.31 (0.28) | 1.57 (-1.82) | 1.83 (-3.26) | 1.01 (-0.44) | 2.21 (-2.87) | 1.88 (-0.67) |
| Picking Up | 2.27 (-4.49) | 3.17 (-3.59) ! | 2.39 (-0.31) | 1.79 (-2.71) | 2.09 (-4.67) | 1.08 (-0.85) | 2.45 (-4.31) ! | 1.97 (-1.41) |
| Grand Entrance | 2.31 (-4.03) | 3.17 (-3.17) ! | 2.40 (-0.14) | 1.67 (-2.56) | 1.96 (-4.38) | 1.08 (-0.73) | 2.36 (-3.98) ! | 1.96 (-1.21) |
| The View | 3.00 (-5.13) | 4.13 (-4.00) ! | 3.15 (-0.11) | 2.23 (-3.19) | 2.59 (-5.54) | 1.40 (-0.92) | 3.12 (-5.01) ! | 2.57 (-1.49) |
| Reminisce | 2.32 (-4.77) | 3.23 (-3.86) ! | 2.43 (-0.41) | 1.76 (-2.97) | 2.06 (-5.03) | 1.11 (-0.92) | 2.46 (-4.63) ! | 2.00 (-1.55) |
| Switchyard | 3.36 (0.02) | 4.39 (1.05) | 3.53 (2.20) | 2.07 (-0.15) | 2.38 (-0.96) | 1.42 (0.46) | 3.02 (-0.32) | 2.81 (1.14) |
| Last Light Boogie | 4.13 (-1.88) | 5.48 (-0.53) ! | 4.35 (1.94) | 2.71 (-1.29) | 3.13 (-2.88) | 1.79 (0.08) | 3.89 (-2.12) | 3.48 (0.48) |
| Platform Zero Remix | 3.99 (-0.49) | 5.22 (0.73) ! | 4.21 (2.42) | 2.50 (-0.49) | 2.87 (-1.61) | 1.68 (0.40) | 3.63 (-0.85) | 3.35 (1.11) |
| Phantom Strut | 5.41 (-1.44) | 7.11 (0.26) | 5.69 (2.96) | 3.48 (-1.08) | 4.03 (-2.81) | 2.30 (0.35) | 5.00 (-1.84) | 4.54 (1.12) |
| Assembly Line Shuffle | 5.58 (-5.08) | 7.48 (-3.17) ! | 5.88 (1.62) | 3.91 (-3.19) | 4.55 (-6.10) | 2.47 (-0.57) | 5.50 (-5.15) | 4.75 (-0.58) |
| Machine Room | 2.97 (-3.57) | 4.02 (-2.53) ! | 3.08 (0.47) | 2.04 (-2.32) | 2.38 (-4.16) | 1.34 (-0.52) | 2.90 (-3.64) | 2.50 (-0.77) |
| Midnight Junction | 4.68 (-1.11) | 6.14 (0.35) | 4.94 (2.63) | 2.99 (-0.87) | 3.44 (-2.35) | 1.98 (0.33) | 4.33 (-1.46) | 3.94 (1.05) |
| Silhouette Ballroom | 4.17 (-2.05) | 5.60 (-0.62) ! | 4.42 (1.93) | 2.82 (-1.33) | 3.25 (-2.97) | 1.86 (0.08) | 4.01 (-2.22) | 3.54 (0.43) |
| Parallax Garden | 8.50 (-3.16) | 11.41 (-0.24) ! | 8.95 (4.29) | 5.61 (-2.16) | 6.47 (-5.19) | 3.80 (0.47) | 8.00 (-3.66) | 7.16 (1.33) |
| Funhouse Stumble | 5.55 (-4.75) | 7.47 (-2.83) | 5.88 (1.76) | 3.91 (-2.96) | 4.49 (-5.81) | 2.47 (-0.47) | 5.50 (-4.80) | 4.75 (-0.40) |
| Opalite | 5.47 (-2.29) | 7.25 (-0.51) ! | 5.77 (2.67) | 3.61 (-1.56) | 4.17 (-3.58) | 2.37 (0.15) | 5.16 (-2.60) | 4.62 (0.74) |
| Rooftop Hop | 5.56 (-2.46) | 7.35 (-0.67) | 5.82 (2.61) | 3.59 (-1.76) | 4.16 (-3.86) | 2.40 (0.11) | 5.16 (-2.86) | 4.66 (0.65) |

## Tank ratio, 2 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.65 (0.32) | 0.84 (0.51) | 0.69 (0.55) | 0.38 (0.16) | 0.44 (0.10) | 0.27 (0.17) | 0.56 (0.23) | 0.54 (0.38) |
| Platform Zero | 0.65 (0.16) | 0.84 (0.35) | 0.69 (0.49) | 0.41 (0.08) | 0.46 (-0.03) | 0.27 (0.13) | 0.59 (0.10) | 0.55 (0.30) |
| Ascending | 1.04 (-0.88) | 1.41 (-0.52) | 1.10 (0.34) | 0.74 (-0.54) | 0.85 (-1.07) | 0.47 (-0.08) | 1.04 (-0.89) | 0.89 (-0.07) |
| Arrival | 0.68 (-0.28) | 0.90 (-0.05) | 0.72 (0.34) | 0.45 (-0.19) | 0.52 (-0.44) | 0.30 (0.02) | 0.65 (-0.31) | 0.58 (0.10) |
| Space | 0.68 (-0.14) | 0.90 (0.08) | 0.72 (0.39) | 0.44 (-0.11) | 0.51 (-0.31) | 0.30 (0.06) | 0.63 (-0.19) | 0.58 (0.16) |
| Adventure Awaits | 1.41 (-1.00) | 1.90 (-0.52) | 1.49 (0.52) | 0.96 (-0.65) | 1.11 (-1.30) | 0.63 (-0.06) | 1.36 (-1.05) | 1.20 (-0.01) |
| A New Discovery | 1.05 (-0.74) | 1.42 (-0.38) | 1.11 (0.39) | 0.72 (-0.48) | 0.83 (-0.97) | 0.47 (-0.04) | 1.02 (-0.78) | 0.89 (0.00) |
| Curiosities | 1.10 (-1.44) | 1.50 (-1.04) | 1.16 (0.14) | 0.78 (-0.91) | 0.91 (-1.63) | 0.50 (-0.22) | 1.11 (-1.44) | 0.94 (-0.33) |
| Picking Up | 1.14 (-2.24) | 1.58 (-1.80) | 1.20 (-0.16) | 0.90 (-1.36) | 1.04 (-2.34) | 0.54 (-0.42) | 1.23 (-2.15) | 0.98 (-0.71) |
| Grand Entrance | 1.15 (-2.02) | 1.59 (-1.58) | 1.20 (-0.07) | 0.83 (-1.28) | 0.98 (-2.19) | 0.54 (-0.37) | 1.18 (-1.99) | 0.98 (-0.61) |
| The View | 1.50 (-2.57) | 2.07 (-2.00) | 1.57 (-0.05) | 1.11 (-1.60) | 1.30 (-2.77) | 0.70 (-0.46) | 1.56 (-2.51) | 1.29 (-0.75) |
| Reminisce | 1.16 (-2.38) | 1.62 (-1.93) | 1.21 (-0.21) | 0.88 (-1.48) | 1.03 (-2.52) | 0.55 (-0.46) | 1.23 (-2.32) | 1.00 (-0.78) |
| Switchyard | 1.68 (0.01) | 2.19 (0.52) | 1.77 (1.10) | 1.04 (-0.08) | 1.19 (-0.48) | 0.71 (0.23) | 1.51 (-0.16) | 1.40 (0.57) |
| Last Light Boogie | 2.06 (-0.94) | 2.74 (-0.27) | 2.17 (0.97) | 1.36 (-0.65) | 1.56 (-1.44) | 0.90 (0.04) | 1.94 (-1.06) | 1.74 (0.24) |
| Platform Zero Remix | 2.00 (-0.25) | 2.61 (0.37) | 2.11 (1.21) | 1.25 (-0.24) | 1.44 (-0.81) | 0.84 (0.20) | 1.82 (-0.43) | 1.68 (0.55) |
| Phantom Strut | 2.70 (-0.72) | 3.55 (0.13) | 2.85 (1.48) | 1.74 (-0.54) | 2.01 (-1.41) | 1.15 (0.17) | 2.50 (-0.92) | 2.27 (0.56) |
| Assembly Line Shuffle | 2.79 (-2.54) | 3.74 (-1.59) | 2.94 (0.81) | 1.96 (-1.60) | 2.28 (-3.05) | 1.24 (-0.29) | 2.75 (-2.58) | 2.38 (-0.29) |
| Machine Room | 1.49 (-1.78) | 2.01 (-1.26) | 1.54 (0.23) | 1.02 (-1.16) | 1.19 (-2.08) | 0.67 (-0.26) | 1.45 (-1.82) | 1.25 (-0.39) |
| Midnight Junction | 2.34 (-0.56) | 3.07 (0.17) | 2.47 (1.31) | 1.50 (-0.43) | 1.72 (-1.18) | 0.99 (0.16) | 2.16 (-0.73) | 1.97 (0.52) |
| Silhouette Ballroom | 2.09 (-1.02) | 2.80 (-0.31) | 2.21 (0.96) | 1.41 (-0.66) | 1.63 (-1.49) | 0.93 (0.04) | 2.00 (-1.11) | 1.77 (0.22) |
| Parallax Garden | 4.25 (-1.58) | 5.71 (-0.12) | 4.47 (2.14) | 2.80 (-1.08) | 3.23 (-2.59) | 1.90 (0.23) | 4.00 (-1.83) | 3.58 (0.67) |
| Funhouse Stumble | 2.77 (-2.38) | 3.74 (-1.41) | 2.94 (0.88) | 1.95 (-1.48) | 2.24 (-2.91) | 1.24 (-0.24) | 2.75 (-2.40) | 2.37 (-0.20) |
| Opalite | 2.73 (-1.14) | 3.62 (-0.25) | 2.88 (1.33) | 1.80 (-0.78) | 2.09 (-1.79) | 1.18 (0.08) | 2.58 (-1.30) | 2.31 (0.37) |
| Rooftop Hop | 2.78 (-1.23) | 3.67 (-0.34) | 2.91 (1.31) | 1.79 (-0.88) | 2.08 (-1.93) | 1.20 (0.06) | 2.58 (-1.43) | 2.33 (0.32) |

## Tank ratio, 4 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.32 (0.16) | 0.42 (0.25) | 0.34 (0.28) | 0.19 (0.08) | 0.22 (0.05) | 0.13 (0.09) | 0.28 (0.12) | 0.27 (0.19) |
| Platform Zero | 0.32 (0.08) | 0.42 (0.18) | 0.34 (0.25) | 0.20 (0.04) | 0.23 (-0.01) | 0.14 (0.07) | 0.29 (0.05) | 0.27 (0.15) |
| Ascending | 0.52 (-0.44) | 0.70 (-0.26) | 0.55 (0.17) | 0.37 (-0.27) | 0.43 (-0.53) | 0.23 (-0.04) | 0.52 (-0.44) | 0.45 (-0.04) |
| Arrival | 0.34 (-0.14) | 0.45 (-0.03) | 0.36 (0.17) | 0.23 (-0.09) | 0.26 (-0.22) | 0.15 (0.01) | 0.32 (-0.16) | 0.29 (0.05) |
| Space | 0.34 (-0.07) | 0.45 (0.04) | 0.36 (0.20) | 0.22 (-0.05) | 0.25 (-0.16) | 0.15 (0.03) | 0.32 (-0.09) | 0.29 (0.08) |
| Adventure Awaits | 0.71 (-0.50) | 0.95 (-0.26) | 0.74 (0.26) | 0.48 (-0.32) | 0.56 (-0.65) | 0.31 (-0.03) | 0.68 (-0.53) | 0.60 (-0.01) |
| A New Discovery | 0.53 (-0.37) | 0.71 (-0.19) | 0.56 (0.20) | 0.36 (-0.24) | 0.42 (-0.48) | 0.23 (-0.02) | 0.51 (-0.39) | 0.45 (0.00) |
| Curiosities | 0.55 (-0.72) | 0.75 (-0.52) | 0.58 (0.07) | 0.39 (-0.46) | 0.46 (-0.81) | 0.25 (-0.11) | 0.55 (-0.72) | 0.47 (-0.17) |
| Picking Up | 0.57 (-1.12) | 0.79 (-0.90) | 0.60 (-0.08) | 0.45 (-0.68) | 0.52 (-1.17) | 0.27 (-0.21) | 0.61 (-1.08) | 0.49 (-0.35) |
| Grand Entrance | 0.58 (-1.01) | 0.79 (-0.79) | 0.60 (-0.03) | 0.42 (-0.64) | 0.49 (-1.09) | 0.27 (-0.18) | 0.59 (-1.00) | 0.49 (-0.30) |
| The View | 0.75 (-1.28) | 1.03 (-1.00) | 0.79 (-0.03) | 0.56 (-0.80) | 0.65 (-1.38) | 0.35 (-0.23) | 0.78 (-1.25) | 0.64 (-0.37) |
| Reminisce | 0.58 (-1.19) | 0.81 (-0.97) | 0.61 (-0.10) | 0.44 (-0.74) | 0.52 (-1.26) | 0.28 (-0.23) | 0.62 (-1.16) | 0.50 (-0.39) |
| Switchyard | 0.84 (0.00) | 1.10 (0.26) | 0.88 (0.55) | 0.52 (-0.04) | 0.60 (-0.24) | 0.35 (0.12) | 0.76 (-0.08) | 0.70 (0.28) |
| Last Light Boogie | 1.03 (-0.47) | 1.37 (-0.13) | 1.09 (0.49) | 0.68 (-0.32) | 0.78 (-0.72) | 0.45 (0.02) | 0.97 (-0.53) | 0.87 (0.12) |
| Platform Zero Remix | 1.00 (-0.12) | 1.30 (0.18) | 1.05 (0.61) | 0.63 (-0.12) | 0.72 (-0.40) | 0.42 (0.10) | 0.91 (-0.21) | 0.84 (0.28) |
| Phantom Strut | 1.35 (-0.36) | 1.78 (0.07) | 1.42 (0.74) | 0.87 (-0.27) | 1.01 (-0.70) | 0.58 (0.09) | 1.25 (-0.46) | 1.14 (0.28) |
| Assembly Line Shuffle | 1.39 (-1.27) | 1.87 (-0.79) | 1.47 (0.41) | 0.98 (-0.80) | 1.14 (-1.53) | 0.62 (-0.14) | 1.38 (-1.29) | 1.19 (-0.14) |
| Machine Room | 0.74 (-0.89) | 1.00 (-0.63) | 0.77 (0.12) | 0.51 (-0.58) | 0.60 (-1.04) | 0.34 (-0.13) | 0.72 (-0.91) | 0.62 (-0.19) |
| Midnight Junction | 1.17 (-0.28) | 1.53 (0.09) | 1.24 (0.66) | 0.75 (-0.22) | 0.86 (-0.59) | 0.50 (0.08) | 1.08 (-0.37) | 0.99 (0.26) |
| Silhouette Ballroom | 1.04 (-0.51) | 1.40 (-0.15) | 1.10 (0.48) | 0.71 (-0.33) | 0.81 (-0.74) | 0.46 (0.02) | 1.00 (-0.55) | 0.89 (0.11) |
| Parallax Garden | 2.12 (-0.79) | 2.85 (-0.06) | 2.24 (1.07) | 1.40 (-0.54) | 1.62 (-1.30) | 0.95 (0.12) | 2.00 (-0.91) | 1.79 (0.33) |
| Funhouse Stumble | 1.39 (-1.19) | 1.87 (-0.71) | 1.47 (0.44) | 0.98 (-0.74) | 1.12 (-1.45) | 0.62 (-0.12) | 1.38 (-1.20) | 1.19 (-0.10) |
| Opalite | 1.37 (-0.57) | 1.81 (-0.13) | 1.44 (0.67) | 0.90 (-0.39) | 1.04 (-0.89) | 0.59 (0.04) | 1.29 (-0.65) | 1.15 (0.18) |
| Rooftop Hop | 1.39 (-0.61) | 1.84 (-0.17) | 1.45 (0.65) | 0.90 (-0.44) | 1.04 (-0.97) | 0.60 (0.03) | 1.29 (-0.72) | 1.16 (0.16) |

## Fuel budget — per-note fuel by discovering ship (docs/audits/ENERGY_AUDIT.md §9)

Budget ON. Default tightness 1.00, cruise 0.15 s/note, access 0.25 cells per dust/note (cap 8), clamp 2–25. Flat = the old role-scaled NoteFuel (mean over bins). Dust = wall fraction × grid; trap = tier target cost/note.

| Phase | Motif | Tight | Dust | Notes/round | Trap/note | Flat | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Simple Loops | Tutorial Motif | 1.00 | 281 | 2 | 0.0 | 8.3 | 14.3 | 12.8 | 17.5 | 10.2 | 5.3 | 15.3 | 9.9 | 13.2 |
| Phase One | Platform Zero | 1.00 | 240 | 4 | 0.5 | 10.9 | 15.9 | 14.0 | 18.9 | 11.2 | 5.8 | 16.8 | 10.9 | 14.4 |
| Phase One | Ascending | 1.00 | 246 | 11 | 0.5 | 10.9 | 12.2 | 11.0 | 15.4 | 8.7 | 4.6 | 13.1 | 8.5 | 11.5 |
| Phase One | Arrival | 1.00 | 251 | 9 | 2.0 | 10.9 | 15.8 | 14.0 | 18.9 | 11.2 | 5.7 | 16.8 | 10.9 | 14.4 |
| Phase One | Space | 1.00 | 343 | 8 | 2.0 | 10.9 | 17.4 | 15.3 | 20.3 | 12.3 | 6.2 | 18.4 | 11.9 | 15.6 |
| Phase One | Adventure Awaits | 1.00 | 324 | 12 | 4.5 | 10.9 | 20.0 | 17.4 | 22.8 | 14.1 | 7.1 | 21.1 | 13.7 | 17.7 |
| Phase One | A New Discovery | 1.00 | 324 | 17.3 | 9.0 | 11.1 | 22.9 | 19.8 | 25.0 | 16.1 | 8.0 | 24.0 | 15.6 | 19.9 |
| New World | Curiosities | 1.00 | 286 | 26.7 | 0.0 | 11.1 | 6.3 | 6.1 | 9.8 | 4.7 | 2.7 | 7.1 | 4.6 | 6.9 |
| New World | Picking Up | 1.00 | 286 | 30 | 0.0 | 11.1 | 5.9 | 5.8 | 9.4 | 4.4 | 2.6 | 6.7 | 4.3 | 6.6 |
| New World | Grand Entrance | 1.00 | 296 | 34 | 0.0 | 11.1 | 5.5 | 5.5 | 9.1 | 4.1 | 2.5 | 6.3 | 4.1 | 6.3 |
| New World | The View | 1.00 | 286 | 29 | 0.0 | 11.1 | 6.0 | 5.9 | 9.5 | 4.4 | 2.6 | 6.8 | 4.3 | 6.7 |
| New World | Reminisce | 1.00 | 296 | 35 | 0.0 | 11.1 | 5.4 | 5.4 | 9.0 | 4.1 | 2.4 | 6.3 | 4.0 | 6.3 |
| Somnambulist Station | Switchyard | 1.00 | 246 | 41.8 | 0.0 | 8.4 | 4.5 | 4.6 | 8.1 | 3.4 | 2.1 | 5.3 | 3.3 | 5.5 |
| Somnambulist Station | Last Light Boogie | 1.00 | 251 | 20.4 | 0.0 | 9.4 | 6.9 | 6.6 | 10.4 | 5.1 | 2.9 | 7.7 | 5.0 | 7.4 |
| Somnambulist Station | Platform Zero Remix | 1.00 | 173 | 16.5 | 0.0 | 9.4 | 6.2 | 6.1 | 9.8 | 4.6 | 2.7 | 7.0 | 4.5 | 6.9 |
| Tranceway | Phantom Strut | 1.00 | 184 | 27.4 | 0.0 | 9.1 | 4.8 | 4.9 | 8.4 | 3.6 | 2.2 | 5.6 | 3.6 | 5.7 |
| Tranceway | Assembly Line Shuffle | 1.00 | 175 | 25.5 | 0.0 | 11.9 | 4.8 | 4.9 | 8.5 | 3.7 | 2.2 | 5.6 | 3.6 | 5.8 |
| Tranceway | Machine Room | 1.00 | 254 | 57.2 | 0.0 | 8.6 | 3.9 | 4.2 | 7.6 | 3.0 | 2.0 | 4.7 | 3.0 | 5.1 |
| Tranceway | Midnight Junction | 1.00 | 164 | 17.5 | 0.0 | 9.8 | 5.8 | 5.7 | 9.4 | 4.3 | 2.5 | 6.6 | 4.2 | 6.5 |
| Hypnagogic Array | Silhouette Ballroom | 1.00 | 391 | 13 | 0.0 | 10.7 | 13.6 | 12.2 | 16.8 | 9.7 | 5.0 | 14.6 | 9.4 | 12.6 |
| Hypnagogic Array | Parallax Garden | 1.00 | 495 | 43 | 0.0 | 9.4 | 6.6 | 6.4 | 10.1 | 4.9 | 2.8 | 7.4 | 4.8 | 7.2 |
| Reverie Cluster | Funhouse Stumble | 1.00 | 241 | 22.1 | 0.0 | 11.9 | 6.4 | 6.2 | 9.9 | 4.7 | 2.7 | 7.2 | 4.6 | 7.0 |
| Reverie Cluster | Opalite | 1.00 | 234 | 33.7 | 0.0 | 9.4 | 4.9 | 5.0 | 8.5 | 3.7 | 2.2 | 5.7 | 3.6 | 5.8 |
| Fugue Frontier | Rooftop Hop | 1.00 | 224 | 35.8 | 0.0 | 9.1 | 4.6 | 4.8 | 8.2 | 3.5 | 2.2 | 5.4 | 3.4 | 5.6 |

## Full data (CSV)

<details><summary>phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio</summary>

```csv
phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio
Simple Loops,Tutorial Motif,Chonky,1,mean,64.9,33.2,4.24,32.6,50,1.299,0.635
Simple Loops,Tutorial Motif,Chonky,2,mean,32.5,16.6,2.12,16.3,50,0.649,0.317
Simple Loops,Tutorial Motif,Chonky,3,mean,21.6,11.1,1.41,10.9,50,0.433,0.212
Simple Loops,Tutorial Motif,Chonky,4,mean,16.2,8.3,1.06,8.1,50,0.325,0.159
Simple Loops,Tutorial Motif,Chonky,1,cheapest,64.7,33.2,4.24,32.6,50,1.294,0.630
Simple Loops,Tutorial Motif,Chonky,2,cheapest,32.3,16.6,2.12,16.3,50,0.647,0.315
Simple Loops,Tutorial Motif,Chonky,3,cheapest,21.6,11.1,1.41,10.9,50,0.431,0.210
Simple Loops,Tutorial Motif,Chonky,4,cheapest,16.2,8.3,1.06,8.1,50,0.323,0.157
Simple Loops,Tutorial Motif,Cruz,1,mean,83.9,33.2,4.37,42.1,50,1.679,1.015
Simple Loops,Tutorial Motif,Cruz,2,mean,42.0,16.6,2.19,21.0,50,0.839,0.507
Simple Loops,Tutorial Motif,Cruz,3,mean,28.0,11.1,1.46,14.0,50,0.560,0.338
Simple Loops,Tutorial Motif,Cruz,4,mean,21.0,8.3,1.09,10.5,50,0.420,0.254
Simple Loops,Tutorial Motif,Cruz,1,cheapest,83.7,33.2,4.37,42.1,50,1.674,1.010
Simple Loops,Tutorial Motif,Cruz,2,cheapest,41.8,16.6,2.19,21.0,50,0.837,0.505
Simple Loops,Tutorial Motif,Cruz,3,cheapest,27.9,11.1,1.46,14.0,50,0.558,0.337
Simple Loops,Tutorial Motif,Cruz,4,cheapest,20.9,8.3,1.09,10.5,50,0.418,0.252
Simple Loops,Tutorial Motif,Howler,1,mean,171.9,33.2,4.25,86.1,125,1.375,1.109
Simple Loops,Tutorial Motif,Howler,2,mean,85.9,16.6,2.13,43.0,125,0.688,0.555
Simple Loops,Tutorial Motif,Howler,3,mean,57.3,11.1,1.42,28.7,125,0.458,0.370
Simple Loops,Tutorial Motif,Howler,4,mean,43.0,8.3,1.06,21.5,125,0.344,0.277
Simple Loops,Tutorial Motif,Howler,1,cheapest,171.6,33.2,4.25,86.1,125,1.373,1.107
Simple Loops,Tutorial Motif,Howler,2,cheapest,85.8,16.6,2.13,43.0,125,0.687,0.554
Simple Loops,Tutorial Motif,Howler,3,cheapest,57.2,11.1,1.42,28.7,125,0.458,0.369
Simple Loops,Tutorial Motif,Howler,4,cheapest,42.9,8.3,1.06,21.5,125,0.343,0.277
Simple Loops,Tutorial Motif,Sandwave,1,mean,57.2,33.2,4.35,28.7,75,0.763,0.321
Simple Loops,Tutorial Motif,Sandwave,2,mean,28.6,16.6,2.18,14.4,75,0.382,0.160
Simple Loops,Tutorial Motif,Sandwave,3,mean,19.1,11.1,1.45,9.6,75,0.254,0.107
Simple Loops,Tutorial Motif,Sandwave,4,mean,14.3,8.3,1.09,7.2,75,0.191,0.080
Simple Loops,Tutorial Motif,Sandwave,1,cheapest,57.0,33.2,4.35,28.7,75,0.760,0.317
Simple Loops,Tutorial Motif,Sandwave,2,cheapest,28.5,16.6,2.18,14.4,75,0.380,0.159
Simple Loops,Tutorial Motif,Sandwave,3,cheapest,19.0,11.1,1.45,9.6,75,0.253,0.106
Simple Loops,Tutorial Motif,Sandwave,4,cheapest,14.2,8.3,1.09,7.2,75,0.190,0.079
Simple Loops,Tutorial Motif,Squiggle,1,mean,43.6,33.2,4.35,21.9,50,0.871,0.207
Simple Loops,Tutorial Motif,Squiggle,2,mean,21.8,16.6,2.17,11.0,50,0.436,0.104
Simple Loops,Tutorial Motif,Squiggle,3,mean,14.5,11.1,1.45,7.3,50,0.290,0.069
Simple Loops,Tutorial Motif,Squiggle,4,mean,10.9,8.3,1.09,5.5,50,0.218,0.052
Simple Loops,Tutorial Motif,Squiggle,1,cheapest,43.3,33.2,4.35,21.9,50,0.866,0.202
Simple Loops,Tutorial Motif,Squiggle,2,cheapest,21.7,16.6,2.17,11.0,50,0.433,0.101
Simple Loops,Tutorial Motif,Squiggle,3,cheapest,14.4,11.1,1.45,7.3,50,0.289,0.067
Simple Loops,Tutorial Motif,Squiggle,4,cheapest,10.8,8.3,1.09,5.5,50,0.217,0.051
Simple Loops,Tutorial Motif,Swoop,1,mean,93.6,33.2,4.56,46.9,175,0.535,0.345
Simple Loops,Tutorial Motif,Swoop,2,mean,46.8,16.6,2.28,23.5,175,0.267,0.173
Simple Loops,Tutorial Motif,Swoop,3,mean,31.2,11.1,1.52,15.6,175,0.178,0.115
Simple Loops,Tutorial Motif,Swoop,4,mean,23.4,8.3,1.14,11.7,175,0.134,0.086
Simple Loops,Tutorial Motif,Swoop,1,cheapest,93.4,33.2,4.56,46.9,175,0.534,0.344
Simple Loops,Tutorial Motif,Swoop,2,cheapest,46.7,16.6,2.28,23.5,175,0.267,0.172
Simple Loops,Tutorial Motif,Swoop,3,cheapest,31.1,11.1,1.52,15.6,175,0.178,0.115
Simple Loops,Tutorial Motif,Swoop,4,cheapest,23.3,8.3,1.14,11.7,175,0.133,0.086
Simple Loops,Tutorial Motif,Tumble,1,mean,56.4,33.2,4.29,28.3,50,1.128,0.464
Simple Loops,Tutorial Motif,Tumble,2,mean,28.2,16.6,2.15,14.2,50,0.564,0.232
Simple Loops,Tutorial Motif,Tumble,3,mean,18.8,11.1,1.43,9.4,50,0.376,0.155
Simple Loops,Tutorial Motif,Tumble,4,mean,14.1,8.3,1.07,7.1,50,0.282,0.116
Simple Loops,Tutorial Motif,Tumble,1,cheapest,56.1,33.2,4.29,28.3,50,1.123,0.459
Simple Loops,Tutorial Motif,Tumble,2,cheapest,28.1,16.6,2.15,14.2,50,0.561,0.229
Simple Loops,Tutorial Motif,Tumble,3,cheapest,18.7,11.1,1.43,9.4,50,0.374,0.153
Simple Loops,Tutorial Motif,Tumble,4,cheapest,14.0,8.3,1.07,7.1,50,0.281,0.115
Simple Loops,Tutorial Motif,Zip,1,mean,108.4,33.2,4.25,54.3,100,1.084,0.752
Simple Loops,Tutorial Motif,Zip,2,mean,54.2,16.6,2.12,27.2,100,0.542,0.376
Simple Loops,Tutorial Motif,Zip,3,mean,36.1,11.1,1.42,18.1,100,0.361,0.251
Simple Loops,Tutorial Motif,Zip,4,mean,27.1,8.3,1.06,13.6,100,0.271,0.188
Simple Loops,Tutorial Motif,Zip,1,cheapest,108.1,33.2,4.25,54.3,100,1.081,0.749
Simple Loops,Tutorial Motif,Zip,2,cheapest,54.1,16.6,2.12,27.2,100,0.541,0.375
Simple Loops,Tutorial Motif,Zip,3,cheapest,36.0,11.1,1.42,18.1,100,0.360,0.250
Simple Loops,Tutorial Motif,Zip,4,cheapest,27.0,8.3,1.06,13.6,100,0.270,0.187
Phase One,Platform Zero,Chonky,1,mean,64.8,49.0,4.22,33.5,50,1.296,0.316
Phase One,Platform Zero,Chonky,2,mean,32.4,24.5,2.11,16.8,50,0.648,0.158
Phase One,Platform Zero,Chonky,3,mean,21.6,16.3,1.41,11.2,50,0.432,0.105
Phase One,Platform Zero,Chonky,4,mean,16.2,12.3,1.05,8.4,50,0.324,0.079
Phase One,Platform Zero,Chonky,1,cheapest,63.2,16.6,4.17,31.7,50,1.264,0.932
Phase One,Platform Zero,Chonky,2,cheapest,31.6,8.3,2.09,15.9,50,0.632,0.466
Phase One,Platform Zero,Chonky,3,cheapest,21.1,5.5,1.39,10.6,50,0.421,0.311
Phase One,Platform Zero,Chonky,4,cheapest,15.8,4.2,1.04,7.9,50,0.316,0.233
Phase One,Platform Zero,Cruz,1,mean,84.5,49.0,4.35,44.3,50,1.689,0.709
Phase One,Platform Zero,Cruz,2,mean,42.2,24.5,2.18,22.1,50,0.845,0.354
Phase One,Platform Zero,Cruz,3,mean,28.2,16.3,1.45,14.8,50,0.563,0.236
Phase One,Platform Zero,Cruz,4,mean,21.1,12.3,1.09,11.1,50,0.422,0.177
Phase One,Platform Zero,Cruz,1,cheapest,81.0,16.6,4.27,40.6,50,1.620,1.288
Phase One,Platform Zero,Cruz,2,cheapest,40.5,8.3,2.13,20.3,50,0.810,0.644
Phase One,Platform Zero,Cruz,3,cheapest,27.0,5.5,1.42,13.5,50,0.540,0.429
Phase One,Platform Zero,Cruz,4,cheapest,20.2,4.2,1.07,10.2,50,0.405,0.322
Phase One,Platform Zero,Howler,1,mean,172.4,49.0,4.24,88.7,125,1.380,0.987
Phase One,Platform Zero,Howler,2,mean,86.2,24.5,2.12,44.4,125,0.690,0.494
Phase One,Platform Zero,Howler,3,mean,57.5,16.3,1.41,29.6,125,0.460,0.329
Phase One,Platform Zero,Howler,4,mean,43.1,12.3,1.06,22.2,125,0.345,0.247
Phase One,Platform Zero,Howler,1,cheapest,168.1,16.6,4.18,84.2,125,1.345,1.212
Phase One,Platform Zero,Howler,2,cheapest,84.0,8.3,2.09,42.1,125,0.672,0.606
Phase One,Platform Zero,Howler,3,cheapest,56.0,5.5,1.39,28.1,125,0.448,0.404
Phase One,Platform Zero,Howler,4,cheapest,42.0,4.2,1.05,21.0,125,0.336,0.303
Phase One,Platform Zero,Sandwave,1,mean,60.8,49.0,4.46,33.9,75,0.811,0.157
Phase One,Platform Zero,Sandwave,2,mean,30.4,24.5,2.23,17.0,75,0.406,0.079
Phase One,Platform Zero,Sandwave,3,mean,20.3,16.3,1.49,11.3,75,0.270,0.052
Phase One,Platform Zero,Sandwave,4,mean,15.2,12.3,1.11,8.5,75,0.203,0.039
Phase One,Platform Zero,Sandwave,1,cheapest,54.5,16.6,4.25,27.4,75,0.726,0.505
Phase One,Platform Zero,Sandwave,2,cheapest,27.2,8.3,2.12,13.7,75,0.363,0.252
Phase One,Platform Zero,Sandwave,3,cheapest,18.2,5.5,1.42,9.1,75,0.242,0.168
Phase One,Platform Zero,Sandwave,4,cheapest,13.6,4.2,1.06,6.8,75,0.182,0.126
Phase One,Platform Zero,Squiggle,1,mean,46.2,49.0,4.40,25.9,50,0.924,-0.057
Phase One,Platform Zero,Squiggle,2,mean,23.1,24.5,2.20,13.0,50,0.462,-0.028
Phase One,Platform Zero,Squiggle,3,mean,15.4,16.3,1.47,8.6,50,0.308,-0.019
Phase One,Platform Zero,Squiggle,4,mean,11.5,12.3,1.10,6.5,50,0.231,-0.014
Phase One,Platform Zero,Squiggle,1,cheapest,41.2,16.6,4.25,20.7,50,0.824,0.492
Phase One,Platform Zero,Squiggle,2,cheapest,20.6,8.3,2.12,10.4,50,0.412,0.246
Phase One,Platform Zero,Squiggle,3,cheapest,13.7,5.5,1.42,6.9,50,0.275,0.164
Phase One,Platform Zero,Squiggle,4,cheapest,10.3,4.2,1.06,5.2,50,0.206,0.123
Phase One,Platform Zero,Swoop,1,mean,94.7,49.0,4.55,50.3,175,0.541,0.261
Phase One,Platform Zero,Swoop,2,mean,47.3,24.5,2.27,25.2,175,0.271,0.130
Phase One,Platform Zero,Swoop,3,mean,31.6,16.3,1.52,16.8,175,0.180,0.087
Phase One,Platform Zero,Swoop,4,mean,23.7,12.3,1.14,12.6,175,0.135,0.065
Phase One,Platform Zero,Swoop,1,cheapest,89.3,16.6,4.41,44.8,175,0.510,0.415
Phase One,Platform Zero,Swoop,2,cheapest,44.7,8.3,2.20,22.4,175,0.255,0.208
Phase One,Platform Zero,Swoop,3,cheapest,29.8,5.5,1.47,14.9,175,0.170,0.138
Phase One,Platform Zero,Swoop,4,cheapest,22.3,4.2,1.10,11.2,175,0.128,0.104
Phase One,Platform Zero,Tumble,1,mean,58.6,49.0,4.31,31.9,50,1.172,0.191
Phase One,Platform Zero,Tumble,2,mean,29.3,24.5,2.16,16.0,50,0.586,0.096
Phase One,Platform Zero,Tumble,3,mean,19.5,16.3,1.44,10.6,50,0.391,0.064
Phase One,Platform Zero,Tumble,4,mean,14.6,12.3,1.08,8.0,50,0.293,0.048
Phase One,Platform Zero,Tumble,1,cheapest,53.9,16.6,4.21,27.1,50,1.078,0.746
Phase One,Platform Zero,Tumble,2,cheapest,27.0,8.3,2.10,13.5,50,0.539,0.373
Phase One,Platform Zero,Tumble,3,cheapest,18.0,5.5,1.40,9.0,50,0.359,0.249
Phase One,Platform Zero,Tumble,4,cheapest,13.5,4.2,1.05,6.8,50,0.270,0.187
Phase One,Platform Zero,Zip,1,mean,109.3,49.0,4.24,56.9,100,1.093,0.603
Phase One,Platform Zero,Zip,2,mean,54.6,24.5,2.12,28.4,100,0.546,0.301
Phase One,Platform Zero,Zip,3,mean,36.4,16.3,1.41,19.0,100,0.364,0.201
Phase One,Platform Zero,Zip,4,mean,27.3,12.3,1.06,14.2,100,0.273,0.151
Phase One,Platform Zero,Zip,1,cheapest,105.5,16.6,4.18,52.9,100,1.055,0.889
Phase One,Platform Zero,Zip,2,cheapest,52.7,8.3,2.09,26.4,100,0.527,0.444
Phase One,Platform Zero,Zip,3,cheapest,35.2,5.5,1.39,17.6,100,0.352,0.296
Phase One,Platform Zero,Zip,4,cheapest,26.4,4.2,1.05,13.2,100,0.264,0.222
Phase One,Ascending,Chonky,1,mean,104.3,192.4,6.55,36.8,50,2.086,-1.762
Phase One,Ascending,Chonky,2,mean,52.2,96.2,3.28,18.4,50,1.043,-0.881
Phase One,Ascending,Chonky,3,mean,34.8,64.1,2.18,12.3,50,0.695,-0.587
Phase One,Ascending,Chonky,4,mean,26.1,48.1,1.64,9.2,50,0.522,-0.440
Phase One,Ascending,Chonky,1,cheapest,100.4,99.6,6.45,33.8,50,2.009,0.017
Phase One,Ascending,Chonky,2,cheapest,50.2,49.8,3.23,16.9,50,1.004,0.008
Phase One,Ascending,Chonky,3,cheapest,33.5,33.2,2.15,11.3,50,0.670,0.006
Phase One,Ascending,Chonky,4,cheapest,25.1,24.9,1.61,8.5,50,0.502,0.004
Phase One,Ascending,Cruz,1,mean,140.6,192.4,6.92,50.7,50,2.811,-1.037
Phase One,Ascending,Cruz,2,mean,70.3,96.2,3.46,25.4,50,1.406,-0.518
Phase One,Ascending,Cruz,3,mean,46.9,64.1,2.31,16.9,50,0.937,-0.346
Phase One,Ascending,Cruz,4,mean,35.1,48.1,1.73,12.7,50,0.703,-0.259
Phase One,Ascending,Cruz,1,cheapest,131.2,99.6,6.71,44.1,50,2.624,0.632
Phase One,Ascending,Cruz,2,cheapest,65.6,49.8,3.36,22.0,50,1.312,0.316
Phase One,Ascending,Cruz,3,cheapest,43.7,33.2,2.24,14.7,50,0.875,0.211
Phase One,Ascending,Cruz,4,cheapest,32.8,24.9,1.68,11.0,50,0.656,0.158
Phase One,Ascending,Howler,1,mean,276.2,192.4,6.65,96.7,125,2.210,0.671
Phase One,Ascending,Howler,2,mean,138.1,96.2,3.32,48.4,125,1.105,0.335
Phase One,Ascending,Howler,3,mean,92.1,64.1,2.22,32.2,125,0.737,0.224
Phase One,Ascending,Howler,4,mean,69.1,48.1,1.66,24.2,125,0.552,0.168
Phase One,Ascending,Howler,1,cheapest,264.6,99.6,6.49,88.5,125,2.117,1.320
Phase One,Ascending,Howler,2,cheapest,132.3,49.8,3.24,44.3,125,1.058,0.660
Phase One,Ascending,Howler,3,cheapest,88.2,33.2,2.16,29.5,125,0.706,0.440
Phase One,Ascending,Howler,4,cheapest,66.1,24.9,1.62,22.1,125,0.529,0.330
Phase One,Ascending,Sandwave,1,mean,111.2,192.4,7.36,44.3,75,1.482,-1.083
Phase One,Ascending,Sandwave,2,mean,55.6,96.2,3.68,22.1,75,0.741,-0.541
Phase One,Ascending,Sandwave,3,mean,37.1,64.1,2.45,14.8,75,0.494,-0.361
Phase One,Ascending,Sandwave,4,mean,27.8,48.1,1.84,11.1,75,0.371,-0.271
Phase One,Ascending,Sandwave,1,cheapest,91.9,99.6,6.72,31.0,75,1.225,-0.103
Phase One,Ascending,Sandwave,2,cheapest,45.9,49.8,3.36,15.5,75,0.613,-0.051
Phase One,Ascending,Sandwave,3,cheapest,30.6,33.2,2.24,10.3,75,0.408,-0.034
Phase One,Ascending,Sandwave,4,cheapest,23.0,24.9,1.68,7.7,75,0.306,-0.026
Phase One,Ascending,Squiggle,1,mean,85.4,192.4,7.14,34.2,50,1.708,-2.139
Phase One,Ascending,Squiggle,2,mean,42.7,96.2,3.57,17.1,50,0.854,-1.070
Phase One,Ascending,Squiggle,3,mean,28.5,64.1,2.38,11.4,50,0.569,-0.713
Phase One,Ascending,Squiggle,4,mean,21.4,48.1,1.78,8.6,50,0.427,-0.535
Phase One,Ascending,Squiggle,1,cheapest,70.5,99.6,6.69,23.8,50,1.410,-0.582
Phase One,Ascending,Squiggle,2,cheapest,35.3,49.8,3.34,11.9,50,0.705,-0.291
Phase One,Ascending,Squiggle,3,cheapest,23.5,33.2,2.23,7.9,50,0.470,-0.194
Phase One,Ascending,Squiggle,4,cheapest,17.6,24.9,1.67,6.0,50,0.353,-0.145
Phase One,Ascending,Swoop,1,mean,162.9,192.4,7.46,60.0,175,0.931,-0.168
Phase One,Ascending,Swoop,2,mean,81.5,96.2,3.73,30.0,175,0.466,-0.084
Phase One,Ascending,Swoop,3,mean,54.3,64.1,2.49,20.0,175,0.310,-0.056
Phase One,Ascending,Swoop,4,mean,40.7,48.1,1.86,15.0,175,0.233,-0.042
Phase One,Ascending,Swoop,1,cheapest,148.1,99.6,7.09,49.7,175,0.847,0.277
Phase One,Ascending,Swoop,2,cheapest,74.1,49.8,3.55,24.9,175,0.423,0.139
Phase One,Ascending,Swoop,3,cheapest,49.4,33.2,2.36,16.6,175,0.282,0.092
Phase One,Ascending,Swoop,4,cheapest,37.0,24.9,1.77,12.4,175,0.212,0.069
Phase One,Ascending,Tumble,1,mean,103.6,192.4,6.86,39.9,50,2.072,-1.775
Phase One,Ascending,Tumble,2,mean,51.8,96.2,3.43,19.9,50,1.036,-0.888
Phase One,Ascending,Tumble,3,mean,34.5,64.1,2.29,13.3,50,0.691,-0.592
Phase One,Ascending,Tumble,4,mean,25.9,48.1,1.72,10.0,50,0.518,-0.444
Phase One,Ascending,Tumble,1,cheapest,89.9,99.6,6.57,30.3,50,1.798,-0.194
Phase One,Ascending,Tumble,2,cheapest,44.9,49.8,3.29,15.1,50,0.899,-0.097
Phase One,Ascending,Tumble,3,cheapest,30.0,33.2,2.19,10.1,50,0.599,-0.065
Phase One,Ascending,Tumble,4,cheapest,22.5,24.9,1.64,7.6,50,0.449,-0.049
Phase One,Ascending,Zip,1,mean,178.4,192.4,6.65,63.7,100,1.784,-0.140
Phase One,Ascending,Zip,2,mean,89.2,96.2,3.32,31.9,100,0.892,-0.070
Phase One,Ascending,Zip,3,mean,59.5,64.1,2.22,21.2,100,0.595,-0.047
Phase One,Ascending,Zip,4,mean,44.6,48.1,1.66,15.9,100,0.446,-0.035
Phase One,Ascending,Zip,1,cheapest,167.9,99.6,6.48,56.3,100,1.679,0.683
Phase One,Ascending,Zip,2,cheapest,84.0,49.8,3.24,28.2,100,0.840,0.342
Phase One,Ascending,Zip,3,cheapest,56.0,33.2,2.16,18.8,100,0.560,0.228
Phase One,Ascending,Zip,4,cheapest,42.0,24.9,1.62,14.1,100,0.420,0.171
Phase One,Arrival,Chonky,1,mean,68.1,95.8,4.33,34.5,50,1.362,-0.554
Phase One,Arrival,Chonky,2,mean,34.1,47.9,2.16,17.3,50,0.681,-0.277
Phase One,Arrival,Chonky,3,mean,22.7,31.9,1.44,11.5,50,0.454,-0.185
Phase One,Arrival,Chonky,4,mean,17.0,24.0,1.08,8.6,50,0.341,-0.139
Phase One,Arrival,Chonky,1,cheapest,67.8,83.0,4.35,34.5,50,1.356,-0.304
Phase One,Arrival,Chonky,2,cheapest,33.9,41.5,2.17,17.3,50,0.678,-0.152
Phase One,Arrival,Chonky,3,cheapest,22.6,27.7,1.45,11.5,50,0.452,-0.101
Phase One,Arrival,Chonky,4,cheapest,16.9,20.8,1.09,8.6,50,0.339,-0.076
Phase One,Arrival,Cruz,1,mean,90.4,95.8,4.54,46.0,50,1.808,-0.108
Phase One,Arrival,Cruz,2,mean,45.2,47.9,2.27,23.0,50,0.904,-0.054
Phase One,Arrival,Cruz,3,mean,30.1,31.9,1.51,15.3,50,0.603,-0.036
Phase One,Arrival,Cruz,4,mean,22.6,24.0,1.13,11.5,50,0.452,-0.027
Phase One,Arrival,Cruz,1,cheapest,89.2,83.0,4.55,45.2,50,1.785,0.125
Phase One,Arrival,Cruz,2,cheapest,44.6,41.5,2.27,22.6,50,0.892,0.062
Phase One,Arrival,Cruz,3,cheapest,29.7,27.7,1.52,15.1,50,0.595,0.042
Phase One,Arrival,Cruz,4,cheapest,22.3,20.8,1.14,11.3,50,0.446,0.031
Phase One,Arrival,Howler,1,mean,180.0,95.8,4.37,90.8,125,1.440,0.674
Phase One,Arrival,Howler,2,mean,90.0,47.9,2.19,45.4,125,0.720,0.337
Phase One,Arrival,Howler,3,mean,60.0,31.9,1.46,30.3,125,0.480,0.225
Phase One,Arrival,Howler,4,mean,45.0,24.0,1.09,22.7,125,0.360,0.168
Phase One,Arrival,Howler,1,cheapest,178.8,83.0,4.37,90.0,125,1.430,0.766
Phase One,Arrival,Howler,2,cheapest,89.4,41.5,2.19,45.0,125,0.715,0.383
Phase One,Arrival,Howler,3,cheapest,59.6,27.7,1.46,30.0,125,0.477,0.255
Phase One,Arrival,Howler,4,cheapest,44.7,20.8,1.09,22.5,125,0.358,0.192
Phase One,Arrival,Sandwave,1,mean,67.9,95.8,4.70,36.5,75,0.906,-0.372
Phase One,Arrival,Sandwave,2,mean,34.0,47.9,2.35,18.3,75,0.453,-0.186
Phase One,Arrival,Sandwave,3,mean,22.6,31.9,1.57,12.2,75,0.302,-0.124
Phase One,Arrival,Sandwave,4,mean,17.0,24.0,1.18,9.1,75,0.226,-0.093
Phase One,Arrival,Sandwave,1,cheapest,63.1,83.0,4.56,32.2,75,0.842,-0.265
Phase One,Arrival,Sandwave,2,cheapest,31.6,41.5,2.28,16.1,75,0.421,-0.133
Phase One,Arrival,Sandwave,3,cheapest,21.0,27.7,1.52,10.7,75,0.281,-0.088
Phase One,Arrival,Sandwave,4,cheapest,15.8,20.8,1.14,8.0,75,0.210,-0.066
Phase One,Arrival,Squiggle,1,mean,52.1,95.8,4.61,28.0,50,1.042,-0.874
Phase One,Arrival,Squiggle,2,mean,26.1,47.9,2.30,14.0,50,0.521,-0.437
Phase One,Arrival,Squiggle,3,mean,17.4,31.9,1.54,9.3,50,0.347,-0.291
Phase One,Arrival,Squiggle,4,mean,13.0,24.0,1.15,7.0,50,0.261,-0.219
Phase One,Arrival,Squiggle,1,cheapest,48.5,83.0,4.53,24.9,50,0.971,-0.689
Phase One,Arrival,Squiggle,2,cheapest,24.3,41.5,2.27,12.4,50,0.485,-0.345
Phase One,Arrival,Squiggle,3,cheapest,16.2,27.7,1.51,8.3,50,0.324,-0.230
Phase One,Arrival,Squiggle,4,cheapest,12.1,20.8,1.13,6.2,50,0.243,-0.172
Phase One,Arrival,Swoop,1,mean,103.5,95.8,4.84,52.9,175,0.591,0.044
Phase One,Arrival,Swoop,2,mean,51.7,47.9,2.42,26.4,175,0.296,0.022
Phase One,Arrival,Swoop,3,mean,34.5,31.9,1.61,17.6,175,0.197,0.015
Phase One,Arrival,Swoop,4,mean,25.9,24.0,1.21,13.2,175,0.148,0.011
Phase One,Arrival,Swoop,1,cheapest,101.6,83.0,4.84,51.4,175,0.580,0.106
Phase One,Arrival,Swoop,2,cheapest,50.8,41.5,2.42,25.7,175,0.290,0.053
Phase One,Arrival,Swoop,3,cheapest,33.9,27.7,1.61,17.1,175,0.193,0.035
Phase One,Arrival,Swoop,4,cheapest,25.4,20.8,1.21,12.9,175,0.145,0.027
Phase One,Arrival,Tumble,1,mean,64.6,95.8,4.48,34.0,50,1.291,-0.625
Phase One,Arrival,Tumble,2,mean,32.3,47.9,2.24,17.0,50,0.646,-0.313
Phase One,Arrival,Tumble,3,mean,21.5,31.9,1.49,11.3,50,0.430,-0.208
Phase One,Arrival,Tumble,4,mean,16.1,24.0,1.12,8.5,50,0.323,-0.156
Phase One,Arrival,Tumble,1,cheapest,61.5,83.0,4.44,31.4,50,1.230,-0.430
Phase One,Arrival,Tumble,2,cheapest,30.8,41.5,2.22,15.7,50,0.615,-0.215
Phase One,Arrival,Tumble,3,cheapest,20.5,27.7,1.48,10.5,50,0.410,-0.143
Phase One,Arrival,Tumble,4,cheapest,15.4,20.8,1.11,7.8,50,0.308,-0.107
Phase One,Arrival,Zip,1,mean,115.3,95.8,4.37,58.6,100,1.153,0.195
Phase One,Arrival,Zip,2,mean,57.7,47.9,2.19,29.3,100,0.577,0.097
Phase One,Arrival,Zip,3,mean,38.4,31.9,1.46,19.5,100,0.384,0.065
Phase One,Arrival,Zip,4,mean,28.8,24.0,1.09,14.7,100,0.288,0.049
Phase One,Arrival,Zip,1,cheapest,113.7,83.0,4.37,57.5,100,1.137,0.307
Phase One,Arrival,Zip,2,cheapest,56.9,41.5,2.19,28.7,100,0.569,0.154
Phase One,Arrival,Zip,3,cheapest,37.9,27.7,1.46,19.2,100,0.379,0.102
Phase One,Arrival,Zip,4,cheapest,28.4,20.8,1.09,14.4,100,0.284,0.077
Phase One,Space,Chonky,1,mean,68.2,82.2,4.36,34.9,50,1.364,-0.281
Phase One,Space,Chonky,2,mean,34.1,41.1,2.18,17.5,50,0.682,-0.140
Phase One,Space,Chonky,3,mean,22.7,27.4,1.45,11.6,50,0.455,-0.094
Phase One,Space,Chonky,4,mean,17.1,20.6,1.09,8.7,50,0.341,-0.070
Phase One,Space,Chonky,1,cheapest,68.6,83.0,4.40,34.9,50,1.372,-0.288
Phase One,Space,Chonky,2,cheapest,34.3,41.5,2.20,17.5,50,0.686,-0.144
Phase One,Space,Chonky,3,cheapest,22.9,27.7,1.47,11.6,50,0.457,-0.096
Phase One,Space,Chonky,4,cheapest,17.1,20.8,1.10,8.7,50,0.343,-0.072
Phase One,Space,Cruz,1,mean,90.5,82.2,4.57,46.0,50,1.809,0.164
Phase One,Space,Cruz,2,mean,45.2,41.1,2.29,23.0,50,0.905,0.082
Phase One,Space,Cruz,3,mean,30.2,27.4,1.52,15.3,50,0.603,0.055
Phase One,Space,Cruz,4,mean,22.6,20.6,1.14,11.5,50,0.452,0.041
Phase One,Space,Cruz,1,cheapest,90.8,83.0,4.63,46.0,50,1.815,0.155
Phase One,Space,Cruz,2,cheapest,45.4,41.5,2.31,23.0,50,0.908,0.078
Phase One,Space,Cruz,3,cheapest,30.3,27.7,1.54,15.3,50,0.605,0.052
Phase One,Space,Cruz,4,cheapest,22.7,20.8,1.16,11.5,50,0.454,0.039
Phase One,Space,Howler,1,mean,180.3,82.2,4.39,91.1,125,1.442,0.784
Phase One,Space,Howler,2,mean,90.1,41.1,2.20,45.5,125,0.721,0.392
Phase One,Space,Howler,3,mean,60.1,27.4,1.46,30.4,125,0.481,0.261
Phase One,Space,Howler,4,mean,45.1,20.6,1.10,22.8,125,0.361,0.196
Phase One,Space,Howler,1,cheapest,180.9,83.0,4.43,91.1,125,1.447,0.783
Phase One,Space,Howler,2,cheapest,90.4,41.5,2.21,45.5,125,0.724,0.392
Phase One,Space,Howler,3,cheapest,60.3,27.7,1.48,30.4,125,0.482,0.261
Phase One,Space,Howler,4,cheapest,45.2,20.8,1.11,22.8,125,0.362,0.196
Phase One,Space,Sandwave,1,mean,66.4,82.2,4.68,34.4,75,0.885,-0.212
Phase One,Space,Sandwave,2,mean,33.2,41.1,2.34,17.2,75,0.442,-0.106
Phase One,Space,Sandwave,3,mean,22.1,27.4,1.56,11.5,75,0.295,-0.071
Phase One,Space,Sandwave,4,mean,16.6,20.6,1.17,8.6,75,0.221,-0.053
Phase One,Space,Sandwave,1,cheapest,64.0,83.0,4.63,32.6,75,0.853,-0.253
Phase One,Space,Sandwave,2,cheapest,32.0,41.5,2.31,16.3,75,0.427,-0.127
Phase One,Space,Sandwave,3,cheapest,21.3,27.7,1.54,10.9,75,0.284,-0.084
Phase One,Space,Sandwave,4,cheapest,16.0,20.8,1.16,8.2,75,0.213,-0.063
Phase One,Space,Squiggle,1,mean,50.9,82.2,4.62,26.3,50,1.018,-0.627
Phase One,Space,Squiggle,2,mean,25.4,41.1,2.31,13.2,50,0.509,-0.314
Phase One,Space,Squiggle,3,mean,17.0,27.4,1.54,8.8,50,0.339,-0.209
Phase One,Space,Squiggle,4,mean,12.7,20.6,1.15,6.6,50,0.254,-0.157
Phase One,Space,Squiggle,1,cheapest,49.3,83.0,4.60,25.3,50,0.985,-0.675
Phase One,Space,Squiggle,2,cheapest,24.6,41.5,2.30,12.6,50,0.493,-0.337
Phase One,Space,Squiggle,3,cheapest,16.4,27.7,1.53,8.4,50,0.328,-0.225
Phase One,Space,Squiggle,4,cheapest,12.3,20.8,1.15,6.3,50,0.246,-0.169
Phase One,Space,Swoop,1,mean,103.6,82.2,4.89,52.6,175,0.592,0.122
Phase One,Space,Swoop,2,mean,51.8,41.1,2.44,26.3,175,0.296,0.061
Phase One,Space,Swoop,3,mean,34.5,27.4,1.63,17.5,175,0.197,0.041
Phase One,Space,Swoop,4,mean,25.9,20.6,1.22,13.2,175,0.148,0.031
Phase One,Space,Swoop,1,cheapest,104.0,83.0,4.95,52.6,175,0.594,0.120
Phase One,Space,Swoop,2,cheapest,52.0,41.5,2.48,26.3,175,0.297,0.060
Phase One,Space,Swoop,3,cheapest,34.7,27.7,1.65,17.5,175,0.198,0.040
Phase One,Space,Swoop,4,cheapest,26.0,20.8,1.24,13.2,175,0.149,0.030
Phase One,Space,Tumble,1,mean,63.5,82.2,4.49,32.4,50,1.270,-0.375
Phase One,Space,Tumble,2,mean,31.7,41.1,2.24,16.2,50,0.635,-0.188
Phase One,Space,Tumble,3,mean,21.2,27.4,1.50,10.8,50,0.423,-0.125
Phase One,Space,Tumble,4,mean,15.9,20.6,1.12,8.1,50,0.317,-0.094
Phase One,Space,Tumble,1,cheapest,62.3,83.0,4.50,31.8,50,1.246,-0.414
Phase One,Space,Tumble,2,cheapest,31.1,41.5,2.25,15.9,50,0.623,-0.207
Phase One,Space,Tumble,3,cheapest,20.8,27.7,1.50,10.6,50,0.415,-0.138
Phase One,Space,Tumble,4,cheapest,15.6,20.8,1.13,7.9,50,0.311,-0.104
Phase One,Space,Zip,1,mean,115.1,82.2,4.39,58.2,100,1.151,0.328
Phase One,Space,Zip,2,mean,57.5,41.1,2.20,29.1,100,0.575,0.164
Phase One,Space,Zip,3,mean,38.4,27.4,1.46,19.4,100,0.384,0.109
Phase One,Space,Zip,4,mean,28.8,20.6,1.10,14.5,100,0.288,0.082
Phase One,Space,Zip,1,cheapest,115.1,83.0,4.42,58.2,100,1.151,0.321
Phase One,Space,Zip,2,cheapest,57.5,41.5,2.21,29.1,100,0.575,0.160
Phase One,Space,Zip,3,cheapest,38.4,27.7,1.47,19.4,100,0.384,0.107
Phase One,Space,Zip,4,cheapest,28.8,20.8,1.11,14.5,100,0.288,0.080
Phase One,Adventure Awaits,Chonky,1,mean,141.2,241.4,8.86,36.9,50,2.824,-2.004
Phase One,Adventure Awaits,Chonky,2,mean,70.6,120.7,4.43,18.4,50,1.412,-1.002
Phase One,Adventure Awaits,Chonky,3,mean,47.1,80.5,2.95,12.3,50,0.941,-0.668
Phase One,Adventure Awaits,Chonky,4,mean,35.3,60.4,2.22,9.2,50,0.706,-0.501
Phase One,Adventure Awaits,Chonky,1,cheapest,145.6,265.6,9.02,36.9,50,2.912,-2.400
Phase One,Adventure Awaits,Chonky,2,cheapest,72.8,132.8,4.51,18.4,50,1.456,-1.200
Phase One,Adventure Awaits,Chonky,3,cheapest,48.5,88.5,3.01,12.3,50,0.971,-0.800
Phase One,Adventure Awaits,Chonky,4,cheapest,36.4,66.4,2.26,9.2,50,0.728,-0.600
Phase One,Adventure Awaits,Cruz,1,mean,189.7,241.4,9.40,49.3,50,3.794,-1.035
Phase One,Adventure Awaits,Cruz,2,mean,94.9,120.7,4.70,24.6,50,1.897,-0.517
Phase One,Adventure Awaits,Cruz,3,mean,63.2,80.5,3.13,16.4,50,1.265,-0.345
Phase One,Adventure Awaits,Cruz,4,mean,47.4,60.4,2.35,12.3,50,0.949,-0.259
Phase One,Adventure Awaits,Cruz,1,cheapest,195.1,265.6,9.63,49.3,50,3.901,-1.411
Phase One,Adventure Awaits,Cruz,2,cheapest,97.5,132.8,4.81,24.6,50,1.951,-0.705
Phase One,Adventure Awaits,Cruz,3,cheapest,65.0,88.5,3.21,16.4,50,1.300,-0.470
Phase One,Adventure Awaits,Cruz,4,cheapest,48.8,66.4,2.41,12.3,50,0.975,-0.353
Phase One,Adventure Awaits,Howler,1,mean,371.6,241.4,8.97,95.1,125,2.973,1.041
Phase One,Adventure Awaits,Howler,2,mean,185.8,120.7,4.48,47.6,125,1.486,0.521
Phase One,Adventure Awaits,Howler,3,mean,123.9,80.5,2.99,31.7,125,0.991,0.347
Phase One,Adventure Awaits,Howler,4,mean,92.9,60.4,2.24,23.8,125,0.743,0.260
Phase One,Adventure Awaits,Howler,1,cheapest,378.6,265.6,9.11,95.1,125,3.029,0.904
Phase One,Adventure Awaits,Howler,2,cheapest,189.3,132.8,4.56,47.6,125,1.514,0.452
Phase One,Adventure Awaits,Howler,3,cheapest,126.2,88.5,3.04,31.7,125,1.010,0.301
Phase One,Adventure Awaits,Howler,4,cheapest,94.6,66.4,2.28,23.8,125,0.757,0.226
Phase One,Adventure Awaits,Sandwave,1,mean,144.1,241.4,9.74,36.9,75,1.921,-1.298
Phase One,Adventure Awaits,Sandwave,2,mean,72.0,120.7,4.87,18.4,75,0.960,-0.649
Phase One,Adventure Awaits,Sandwave,3,mean,48.0,80.5,3.25,12.3,75,0.640,-0.433
Phase One,Adventure Awaits,Sandwave,4,mean,36.0,60.4,2.43,9.2,75,0.480,-0.325
Phase One,Adventure Awaits,Sandwave,1,cheapest,142.5,265.6,9.69,36.1,75,1.900,-1.641
Phase One,Adventure Awaits,Sandwave,2,cheapest,71.2,132.8,4.85,18.1,75,0.950,-0.821
Phase One,Adventure Awaits,Sandwave,3,cheapest,47.5,88.5,3.23,12.0,75,0.633,-0.547
Phase One,Adventure Awaits,Sandwave,4,cheapest,35.6,66.4,2.42,9.0,75,0.475,-0.410
Phase One,Adventure Awaits,Squiggle,1,mean,111.2,241.4,9.53,28.3,50,2.224,-2.605
Phase One,Adventure Awaits,Squiggle,2,mean,55.6,120.7,4.77,14.2,50,1.112,-1.303
Phase One,Adventure Awaits,Squiggle,3,mean,37.1,80.5,3.18,9.4,50,0.741,-0.868
Phase One,Adventure Awaits,Squiggle,4,mean,27.8,60.4,2.38,7.1,50,0.556,-0.651
Phase One,Adventure Awaits,Squiggle,1,cheapest,111.1,265.6,9.58,28.3,50,2.222,-3.090
Phase One,Adventure Awaits,Squiggle,2,cheapest,55.6,132.8,4.79,14.1,50,1.111,-1.545
Phase One,Adventure Awaits,Squiggle,3,cheapest,37.0,88.5,3.19,9.4,50,0.741,-1.030
Phase One,Adventure Awaits,Squiggle,4,cheapest,27.8,66.4,2.40,7.1,50,0.556,-0.772
Phase One,Adventure Awaits,Swoop,1,mean,220.2,241.4,10.17,57.2,175,1.258,-0.122
Phase One,Adventure Awaits,Swoop,2,mean,110.1,120.7,5.08,28.6,175,0.629,-0.061
Phase One,Adventure Awaits,Swoop,3,mean,73.4,80.5,3.39,19.1,175,0.419,-0.041
Phase One,Adventure Awaits,Swoop,4,mean,55.0,60.4,2.54,14.3,175,0.315,-0.030
Phase One,Adventure Awaits,Swoop,1,cheapest,226.9,265.6,10.49,57.2,175,1.297,-0.221
Phase One,Adventure Awaits,Swoop,2,cheapest,113.5,132.8,5.24,28.6,175,0.648,-0.110
Phase One,Adventure Awaits,Swoop,3,cheapest,75.6,88.5,3.50,19.1,175,0.432,-0.074
Phase One,Adventure Awaits,Swoop,4,cheapest,56.7,66.4,2.62,14.3,175,0.324,-0.055
Phase One,Adventure Awaits,Tumble,1,mean,136.4,241.4,9.21,34.9,50,2.727,-2.102
Phase One,Adventure Awaits,Tumble,2,mean,68.2,120.7,4.61,17.4,50,1.364,-1.051
Phase One,Adventure Awaits,Tumble,3,mean,45.5,80.5,3.07,11.6,50,0.909,-0.701
Phase One,Adventure Awaits,Tumble,4,mean,34.1,60.4,2.30,8.7,50,0.682,-0.525
Phase One,Adventure Awaits,Tumble,1,cheapest,137.6,265.6,9.32,34.9,50,2.751,-2.561
Phase One,Adventure Awaits,Tumble,2,cheapest,68.8,132.8,4.66,17.4,50,1.376,-1.280
Phase One,Adventure Awaits,Tumble,3,cheapest,45.9,88.5,3.11,11.6,50,0.917,-0.854
Phase One,Adventure Awaits,Tumble,4,cheapest,34.4,66.4,2.33,8.7,50,0.688,-0.640
Phase One,Adventure Awaits,Zip,1,mean,239.2,241.4,8.96,61.4,100,2.392,-0.022
Phase One,Adventure Awaits,Zip,2,mean,119.6,120.7,4.48,30.7,100,1.196,-0.011
Phase One,Adventure Awaits,Zip,3,mean,79.7,80.5,2.99,20.5,100,0.797,-0.007
Phase One,Adventure Awaits,Zip,4,mean,59.8,60.4,2.24,15.4,100,0.598,-0.006
Phase One,Adventure Awaits,Zip,1,cheapest,243.7,265.6,9.11,61.4,100,2.437,-0.219
Phase One,Adventure Awaits,Zip,2,cheapest,121.8,132.8,4.55,30.7,100,1.218,-0.110
Phase One,Adventure Awaits,Zip,3,cheapest,81.2,88.5,3.04,20.5,100,0.812,-0.073
Phase One,Adventure Awaits,Zip,4,cheapest,60.9,66.4,2.28,15.4,100,0.609,-0.055
Phase One,A New Discovery,Chonky,1,mean,105.3,179.6,6.63,36.9,50,2.106,-1.486
Phase One,A New Discovery,Chonky,2,mean,52.6,89.8,3.31,18.4,50,1.053,-0.743
Phase One,A New Discovery,Chonky,3,mean,35.1,59.9,2.21,12.3,50,0.702,-0.495
Phase One,A New Discovery,Chonky,4,mean,26.3,44.9,1.66,9.2,50,0.526,-0.372
Phase One,A New Discovery,Chonky,1,cheapest,101.6,135.9,6.52,34.4,50,2.032,-0.686
Phase One,A New Discovery,Chonky,2,cheapest,50.8,68.0,3.26,17.2,50,1.016,-0.343
Phase One,A New Discovery,Chonky,3,cheapest,33.9,45.3,2.17,11.5,50,0.677,-0.229
Phase One,A New Discovery,Chonky,4,cheapest,25.4,34.0,1.63,8.6,50,0.508,-0.172
Phase One,A New Discovery,Cruz,1,mean,141.5,179.6,7.02,49.3,50,2.831,-0.761
Phase One,A New Discovery,Cruz,2,mean,70.8,89.8,3.51,24.6,50,1.415,-0.381
Phase One,A New Discovery,Cruz,3,mean,47.2,59.9,2.34,16.4,50,0.944,-0.254
Phase One,A New Discovery,Cruz,4,mean,35.4,44.9,1.76,12.3,50,0.708,-0.190
Phase One,A New Discovery,Cruz,1,cheapest,135.2,135.9,6.85,45.6,50,2.705,-0.013
Phase One,A New Discovery,Cruz,2,cheapest,67.6,68.0,3.42,22.8,50,1.352,-0.007
Phase One,A New Discovery,Cruz,3,cheapest,45.1,45.3,2.28,15.2,50,0.902,-0.004
Phase One,A New Discovery,Cruz,4,cheapest,33.8,34.0,1.71,11.4,50,0.676,-0.003
Phase One,A New Discovery,Howler,1,mean,277.8,179.6,6.71,95.1,125,2.223,0.786
Phase One,A New Discovery,Howler,2,mean,138.9,89.8,3.35,47.6,125,1.111,0.393
Phase One,A New Discovery,Howler,3,mean,92.6,59.9,2.24,31.7,125,0.741,0.262
Phase One,A New Discovery,Howler,4,mean,69.5,44.9,1.68,23.8,125,0.556,0.196
Phase One,A New Discovery,Howler,1,cheapest,270.0,135.9,6.59,90.5,125,2.160,1.073
Phase One,A New Discovery,Howler,2,cheapest,135.0,68.0,3.29,45.3,125,1.080,0.537
Phase One,A New Discovery,Howler,3,cheapest,90.0,45.3,2.20,30.2,125,0.720,0.358
Phase One,A New Discovery,Howler,4,cheapest,67.5,34.0,1.65,22.6,125,0.540,0.268
Phase One,A New Discovery,Sandwave,1,mean,107.9,179.6,7.30,39.5,75,1.439,-0.956
Phase One,A New Discovery,Sandwave,2,mean,54.0,89.8,3.65,19.7,75,0.719,-0.478
Phase One,A New Discovery,Sandwave,3,mean,36.0,59.9,2.43,13.2,75,0.480,-0.319
Phase One,A New Discovery,Sandwave,4,mean,27.0,44.9,1.82,9.9,75,0.360,-0.239
Phase One,A New Discovery,Sandwave,1,cheapest,99.9,135.9,7.04,33.8,75,1.331,-0.481
Phase One,A New Discovery,Sandwave,2,cheapest,49.9,68.0,3.52,16.9,75,0.666,-0.240
Phase One,A New Discovery,Sandwave,3,cheapest,33.3,45.3,2.35,11.3,75,0.444,-0.160
Phase One,A New Discovery,Sandwave,4,cheapest,25.0,34.0,1.76,8.5,75,0.333,-0.120
Phase One,A New Discovery,Squiggle,1,mean,83.1,179.6,7.12,30.4,50,1.662,-1.930
Phase One,A New Discovery,Squiggle,2,mean,41.5,89.8,3.56,15.2,50,0.831,-0.965
Phase One,A New Discovery,Squiggle,3,mean,27.7,59.9,2.37,10.1,50,0.554,-0.643
Phase One,A New Discovery,Squiggle,4,mean,20.8,44.9,1.78,7.6,50,0.415,-0.483
Phase One,A New Discovery,Squiggle,1,cheapest,76.2,135.9,6.88,25.9,50,1.525,-1.193
Phase One,A New Discovery,Squiggle,2,cheapest,38.1,68.0,3.44,13.0,50,0.762,-0.597
Phase One,A New Discovery,Squiggle,3,cheapest,25.4,45.3,2.29,8.6,50,0.508,-0.398
Phase One,A New Discovery,Squiggle,4,cheapest,19.1,34.0,1.72,6.5,50,0.381,-0.298
Phase One,A New Discovery,Swoop,1,mean,164.2,179.6,7.59,57.2,175,0.938,-0.088
Phase One,A New Discovery,Swoop,2,mean,82.1,89.8,3.79,28.6,175,0.469,-0.044
Phase One,A New Discovery,Swoop,3,mean,54.7,59.9,2.53,19.1,175,0.313,-0.029
Phase One,A New Discovery,Swoop,4,mean,41.0,44.9,1.90,14.3,175,0.235,-0.022
Phase One,A New Discovery,Swoop,1,cheapest,155.0,135.9,7.31,52.2,175,0.886,0.109
Phase One,A New Discovery,Swoop,2,cheapest,77.5,68.0,3.66,26.1,175,0.443,0.055
Phase One,A New Discovery,Swoop,3,cheapest,51.7,45.3,2.44,17.4,175,0.295,0.036
Phase One,A New Discovery,Swoop,4,cheapest,38.7,34.0,1.83,13.0,175,0.221,0.027
Phase One,A New Discovery,Tumble,1,mean,102.1,179.6,6.90,36.3,50,2.042,-1.550
Phase One,A New Discovery,Tumble,2,mean,51.0,89.8,3.45,18.1,50,1.021,-0.775
Phase One,A New Discovery,Tumble,3,mean,34.0,59.9,2.30,12.1,50,0.681,-0.517
Phase One,A New Discovery,Tumble,4,mean,25.5,44.9,1.72,9.1,50,0.510,-0.388
Phase One,A New Discovery,Tumble,1,cheapest,95.8,135.9,6.73,32.4,50,1.915,-0.803
Phase One,A New Discovery,Tumble,2,cheapest,47.9,68.0,3.37,16.2,50,0.958,-0.401
Phase One,A New Discovery,Tumble,3,cheapest,31.9,45.3,2.24,10.8,50,0.638,-0.268
Phase One,A New Discovery,Tumble,4,cheapest,23.9,34.0,1.68,8.1,50,0.479,-0.201
Phase One,A New Discovery,Zip,1,mean,178.8,179.6,6.71,61.4,100,1.788,-0.008
Phase One,A New Discovery,Zip,2,mean,89.4,89.8,3.35,30.7,100,0.894,-0.004
Phase One,A New Discovery,Zip,3,mean,59.6,59.9,2.24,20.5,100,0.596,-0.003
Phase One,A New Discovery,Zip,4,mean,44.7,44.9,1.68,15.4,100,0.447,-0.002
Phase One,A New Discovery,Zip,1,cheapest,172.5,135.9,6.58,58.0,100,1.725,0.366
Phase One,A New Discovery,Zip,2,cheapest,86.3,68.0,3.29,29.0,100,0.863,0.183
Phase One,A New Discovery,Zip,3,cheapest,57.5,45.3,2.19,19.3,100,0.575,0.122
Phase One,A New Discovery,Zip,4,cheapest,43.1,34.0,1.65,14.5,100,0.431,0.092
New World,Curiosities,Chonky,1,mean,110.4,254.3,6.78,42.9,50,2.208,-2.878
New World,Curiosities,Chonky,2,mean,55.2,127.2,3.39,21.5,50,1.104,-1.439
New World,Curiosities,Chonky,3,mean,36.8,84.8,2.26,14.3,50,0.736,-0.959
New World,Curiosities,Chonky,4,mean,27.6,63.6,1.70,10.7,50,0.552,-0.719
New World,Curiosities,Chonky,1,cheapest,101.1,135.9,6.49,34.2,50,2.022,-0.696
New World,Curiosities,Chonky,2,cheapest,50.5,68.0,3.25,17.1,50,1.011,-0.348
New World,Curiosities,Chonky,3,cheapest,33.7,45.3,2.16,11.4,50,0.674,-0.232
New World,Curiosities,Chonky,4,cheapest,25.3,34.0,1.62,8.6,50,0.505,-0.174
New World,Curiosities,Cruz,1,mean,150.3,254.3,7.28,59.2,50,3.006,-2.080
New World,Curiosities,Cruz,2,mean,75.1,127.2,3.64,29.6,50,1.503,-1.040
New World,Curiosities,Cruz,3,mean,50.1,84.8,2.43,19.7,50,1.002,-0.693
New World,Curiosities,Cruz,4,mean,37.6,63.6,1.82,14.8,50,0.751,-0.520
New World,Curiosities,Cruz,1,cheapest,134.3,135.9,6.80,45.3,50,2.686,-0.032
New World,Curiosities,Cruz,2,cheapest,67.2,68.0,3.40,22.6,50,1.343,-0.016
New World,Curiosities,Cruz,3,cheapest,44.8,45.3,2.27,15.1,50,0.895,-0.011
New World,Curiosities,Cruz,4,cheapest,33.6,34.0,1.70,11.3,50,0.672,-0.008
New World,Curiosities,Howler,1,mean,288.9,254.3,6.89,107.6,125,2.311,0.277
New World,Curiosities,Howler,2,mean,144.4,127.2,3.44,53.8,125,1.155,0.138
New World,Curiosities,Howler,3,mean,96.3,84.8,2.30,35.9,125,0.770,0.092
New World,Curiosities,Howler,4,mean,72.2,63.6,1.72,26.9,125,0.578,0.069
New World,Curiosities,Howler,1,cheapest,268.8,135.9,6.56,90.1,125,2.150,1.063
New World,Curiosities,Howler,2,cheapest,134.4,68.0,3.28,45.1,125,1.075,0.531
New World,Curiosities,Howler,3,cheapest,89.6,45.3,2.19,30.0,125,0.717,0.354
New World,Curiosities,Howler,4,cheapest,67.2,34.0,1.64,22.5,125,0.538,0.266
New World,Curiosities,Sandwave,1,mean,117.6,254.3,7.60,46.7,75,1.567,-1.823
New World,Curiosities,Sandwave,2,mean,58.8,127.2,3.80,23.4,75,0.784,-0.912
New World,Curiosities,Sandwave,3,mean,39.2,84.8,2.53,15.6,75,0.522,-0.608
New World,Curiosities,Sandwave,4,mean,29.4,63.6,1.90,11.7,75,0.392,-0.456
New World,Curiosities,Sandwave,1,cheapest,99.3,135.9,7.00,33.6,75,1.324,-0.488
New World,Curiosities,Sandwave,2,cheapest,49.7,68.0,3.50,16.8,75,0.662,-0.244
New World,Curiosities,Sandwave,3,cheapest,33.1,45.3,2.33,11.2,75,0.441,-0.163
New World,Curiosities,Sandwave,4,cheapest,24.8,34.0,1.75,8.4,75,0.331,-0.122
New World,Curiosities,Squiggle,1,mean,91.4,254.3,7.39,37.4,50,1.828,-3.258
New World,Curiosities,Squiggle,2,mean,45.7,127.2,3.69,18.7,50,0.914,-1.629
New World,Curiosities,Squiggle,3,mean,30.5,84.8,2.46,12.5,50,0.609,-1.086
New World,Curiosities,Squiggle,4,mean,22.8,63.6,1.85,9.4,50,0.457,-0.815
New World,Curiosities,Squiggle,1,cheapest,75.8,135.9,6.84,25.8,50,1.516,-1.202
New World,Curiosities,Squiggle,2,cheapest,37.9,68.0,3.42,12.9,50,0.758,-0.601
New World,Curiosities,Squiggle,3,cheapest,25.3,45.3,2.28,8.6,50,0.505,-0.401
New World,Curiosities,Squiggle,4,cheapest,19.0,34.0,1.71,6.4,50,0.379,-0.300
New World,Curiosities,Swoop,1,mean,176.7,254.3,7.99,71.3,175,1.010,-0.443
New World,Curiosities,Swoop,2,mean,88.4,127.2,4.00,35.7,175,0.505,-0.222
New World,Curiosities,Swoop,3,mean,58.9,84.8,2.66,23.8,175,0.337,-0.148
New World,Curiosities,Swoop,4,mean,44.2,63.6,2.00,17.8,175,0.252,-0.111
New World,Curiosities,Swoop,1,cheapest,153.5,135.9,7.24,51.7,175,0.877,0.101
New World,Curiosities,Swoop,2,cheapest,76.8,68.0,3.62,25.8,175,0.439,0.050
New World,Curiosities,Swoop,3,cheapest,51.2,45.3,2.41,17.2,175,0.292,0.034
New World,Curiosities,Swoop,4,cheapest,38.4,34.0,1.81,12.9,175,0.219,0.025
New World,Curiosities,Tumble,1,mean,110.6,254.3,7.12,44.3,50,2.213,-2.873
New World,Curiosities,Tumble,2,mean,55.3,127.2,3.56,22.2,50,1.106,-1.437
New World,Curiosities,Tumble,3,mean,36.9,84.8,2.37,14.8,50,0.738,-0.958
New World,Curiosities,Tumble,4,mean,27.7,63.6,1.78,11.1,50,0.553,-0.718
New World,Curiosities,Tumble,1,cheapest,95.3,135.9,6.70,32.3,50,1.906,-0.812
New World,Curiosities,Tumble,2,cheapest,47.6,68.0,3.35,16.1,50,0.953,-0.406
New World,Curiosities,Tumble,3,cheapest,31.8,45.3,2.23,10.8,50,0.635,-0.271
New World,Curiosities,Tumble,4,cheapest,23.8,34.0,1.67,8.1,50,0.476,-0.203
New World,Curiosities,Zip,1,mean,187.7,254.3,6.88,71.4,100,1.877,-0.666
New World,Curiosities,Zip,2,mean,93.8,127.2,3.44,35.7,100,0.938,-0.333
New World,Curiosities,Zip,3,mean,62.6,84.8,2.29,23.8,100,0.626,-0.222
New World,Curiosities,Zip,4,mean,46.9,63.6,1.72,17.8,100,0.469,-0.167
New World,Curiosities,Zip,1,cheapest,171.7,135.9,6.55,57.8,100,1.717,0.358
New World,Curiosities,Zip,2,cheapest,85.9,68.0,3.28,28.9,100,0.859,0.179
New World,Curiosities,Zip,3,cheapest,57.2,45.3,2.18,19.3,100,0.572,0.119
New World,Curiosities,Zip,4,cheapest,42.9,34.0,1.64,14.4,100,0.429,0.090
New World,Picking Up,Chonky,1,mean,113.6,338.0,6.87,42.8,50,2.272,-4.488
New World,Picking Up,Chonky,2,mean,56.8,169.0,3.44,21.4,50,1.136,-2.244
New World,Picking Up,Chonky,3,mean,37.9,112.7,2.29,14.3,50,0.757,-1.496
New World,Picking Up,Chonky,4,mean,28.4,84.5,1.72,10.7,50,0.568,-1.122
New World,Picking Up,Chonky,1,cheapest,102.9,169.9,6.55,35.0,50,2.058,-1.339
New World,Picking Up,Chonky,2,cheapest,51.5,84.9,3.28,17.5,50,1.029,-0.670
New World,Picking Up,Chonky,3,cheapest,34.3,56.6,2.18,11.7,50,0.686,-0.446
New World,Picking Up,Chonky,4,cheapest,25.7,42.5,1.64,8.7,50,0.515,-0.335
New World,Picking Up,Cruz,1,mean,158.4,338.0,7.47,62.3,50,3.169,-3.592
New World,Picking Up,Cruz,2,mean,79.2,169.0,3.73,31.2,50,1.584,-1.796
New World,Picking Up,Cruz,3,mean,52.8,112.7,2.49,20.8,50,1.056,-1.197
New World,Picking Up,Cruz,4,mean,39.6,84.5,1.87,15.6,50,0.792,-0.898
New World,Picking Up,Cruz,1,cheapest,138.0,169.9,6.91,46.6,50,2.760,-0.637
New World,Picking Up,Cruz,2,cheapest,69.0,84.9,3.46,23.3,50,1.380,-0.319
New World,Picking Up,Cruz,3,cheapest,46.0,56.6,2.30,15.5,50,0.920,-0.212
New World,Picking Up,Cruz,4,cheapest,34.5,42.5,1.73,11.7,50,0.690,-0.159
New World,Picking Up,Howler,1,mean,299.1,338.0,7.03,111.1,125,2.393,-0.312
New World,Picking Up,Howler,2,mean,149.5,169.0,3.52,55.6,125,1.196,-0.156
New World,Picking Up,Howler,3,mean,99.7,112.7,2.34,37.0,125,0.798,-0.104
New World,Picking Up,Howler,4,mean,74.8,84.5,1.76,27.8,125,0.598,-0.078
New World,Picking Up,Howler,1,cheapest,273.5,169.9,6.63,91.8,125,2.188,0.829
New World,Picking Up,Howler,2,cheapest,136.8,84.9,3.32,45.9,125,1.094,0.415
New World,Picking Up,Howler,3,cheapest,91.2,56.6,2.21,30.6,125,0.729,0.276
New World,Picking Up,Howler,4,cheapest,68.4,42.5,1.66,23.0,125,0.547,0.207
New World,Picking Up,Sandwave,1,mean,134.6,338.0,8.17,62.5,75,1.795,-2.712
New World,Picking Up,Sandwave,2,mean,67.3,169.0,4.09,31.3,75,0.897,-1.356
New World,Picking Up,Sandwave,3,mean,44.9,112.7,2.72,20.8,75,0.598,-0.904
New World,Picking Up,Sandwave,4,mean,33.7,84.5,2.04,15.6,75,0.449,-0.678
New World,Picking Up,Sandwave,1,cheapest,104.4,169.9,7.17,35.4,75,1.391,-0.874
New World,Picking Up,Sandwave,2,cheapest,52.2,84.9,3.58,17.7,75,0.696,-0.437
New World,Picking Up,Sandwave,3,cheapest,34.8,56.6,2.39,11.8,75,0.464,-0.291
New World,Picking Up,Sandwave,4,cheapest,26.1,42.5,1.79,8.9,75,0.348,-0.218
New World,Picking Up,Squiggle,1,mean,104.5,338.0,7.79,48.9,50,2.090,-4.671
New World,Picking Up,Squiggle,2,mean,52.2,169.0,3.89,24.4,50,1.045,-2.335
New World,Picking Up,Squiggle,3,mean,34.8,112.7,2.60,16.3,50,0.697,-1.557
New World,Picking Up,Squiggle,4,mean,26.1,84.5,1.95,12.2,50,0.522,-1.168
New World,Picking Up,Squiggle,1,cheapest,79.9,169.9,6.97,27.3,50,1.597,-1.800
New World,Picking Up,Squiggle,2,cheapest,39.9,84.9,3.48,13.6,50,0.799,-0.900
New World,Picking Up,Squiggle,3,cheapest,26.6,56.6,2.32,9.1,50,0.532,-0.600
New World,Picking Up,Squiggle,4,cheapest,20.0,42.5,1.74,6.8,50,0.399,-0.450
New World,Picking Up,Swoop,1,mean,189.7,338.0,8.32,77.3,175,1.084,-0.847
New World,Picking Up,Swoop,2,mean,94.9,169.0,4.16,38.7,175,0.542,-0.424
New World,Picking Up,Swoop,3,mean,63.2,112.7,2.77,25.8,175,0.361,-0.282
New World,Picking Up,Swoop,4,mean,47.4,84.5,2.08,19.3,175,0.271,-0.212
New World,Picking Up,Swoop,1,cheapest,159.1,169.9,7.42,53.7,175,0.909,-0.062
New World,Picking Up,Swoop,2,cheapest,79.5,84.9,3.71,26.8,175,0.455,-0.031
New World,Picking Up,Swoop,3,cheapest,53.0,56.6,2.47,17.9,175,0.303,-0.021
New World,Picking Up,Swoop,4,cheapest,39.8,42.5,1.86,13.4,175,0.227,-0.015
New World,Picking Up,Tumble,1,mean,122.7,338.0,7.38,53.9,50,2.455,-4.306
New World,Picking Up,Tumble,2,mean,61.4,169.0,3.69,27.0,50,1.227,-2.153
New World,Picking Up,Tumble,3,mean,40.9,112.7,2.46,18.0,50,0.818,-1.435
New World,Picking Up,Tumble,4,mean,30.7,84.5,1.84,13.5,50,0.614,-1.076
New World,Picking Up,Tumble,1,cheapest,99.4,169.9,6.81,33.8,50,1.989,-1.409
New World,Picking Up,Tumble,2,cheapest,49.7,84.9,3.40,16.9,50,0.994,-0.704
New World,Picking Up,Tumble,3,cheapest,33.1,56.6,2.27,11.3,50,0.663,-0.470
New World,Picking Up,Tumble,4,cheapest,24.9,42.5,1.70,8.4,50,0.497,-0.352
New World,Picking Up,Zip,1,mean,196.8,338.0,7.03,76.0,100,1.968,-1.412
New World,Picking Up,Zip,2,mean,98.4,169.0,3.52,38.0,100,0.984,-0.706
New World,Picking Up,Zip,3,mean,65.6,112.7,2.34,25.3,100,0.656,-0.471
New World,Picking Up,Zip,4,mean,49.2,84.5,1.76,19.0,100,0.492,-0.353
New World,Picking Up,Zip,1,cheapest,175.6,169.9,6.63,59.2,100,1.756,0.057
New World,Picking Up,Zip,2,cheapest,87.8,84.9,3.32,29.6,100,0.878,0.029
New World,Picking Up,Zip,3,cheapest,58.5,56.6,2.21,19.7,100,0.585,0.019
New World,Picking Up,Zip,4,cheapest,43.9,42.5,1.66,14.8,100,0.439,0.014
New World,Grand Entrance,Chonky,1,mean,115.4,317.0,6.96,47.7,50,2.308,-4.032
New World,Grand Entrance,Chonky,2,mean,57.7,158.5,3.48,23.9,50,1.154,-2.016
New World,Grand Entrance,Chonky,3,mean,38.5,105.7,2.32,15.9,50,0.769,-1.344
New World,Grand Entrance,Chonky,4,mean,28.8,79.2,1.74,11.9,50,0.577,-1.008
New World,Grand Entrance,Chonky,1,cheapest,97.8,81.5,6.37,32.9,50,1.957,0.327
New World,Grand Entrance,Chonky,2,cheapest,48.9,40.7,3.19,16.5,50,0.978,0.163
New World,Grand Entrance,Chonky,3,cheapest,32.6,27.2,2.12,11.0,50,0.652,0.109
New World,Grand Entrance,Chonky,4,cheapest,24.5,20.4,1.59,8.2,50,0.489,0.082
New World,Grand Entrance,Cruz,1,mean,158.7,317.0,7.56,67.2,50,3.173,-3.166
New World,Grand Entrance,Cruz,2,mean,79.3,158.5,3.78,33.6,50,1.587,-1.583
New World,Grand Entrance,Cruz,3,mean,52.9,105.7,2.52,22.4,50,1.058,-1.055
New World,Grand Entrance,Cruz,4,mean,39.7,79.2,1.89,16.8,50,0.793,-0.792
New World,Grand Entrance,Cruz,1,cheapest,128.4,81.5,6.61,43.1,50,2.569,0.939
New World,Grand Entrance,Cruz,2,cheapest,64.2,40.7,3.30,21.6,50,1.284,0.470
New World,Grand Entrance,Cruz,3,cheapest,42.8,27.2,2.20,14.4,50,0.856,0.313
New World,Grand Entrance,Cruz,4,cheapest,32.1,20.4,1.65,10.8,50,0.642,0.235
New World,Grand Entrance,Howler,1,mean,299.6,317.0,7.08,117.7,125,2.397,-0.139
New World,Grand Entrance,Howler,2,mean,149.8,158.5,3.54,58.9,125,1.199,-0.069
New World,Grand Entrance,Howler,3,mean,99.9,105.7,2.36,39.2,125,0.799,-0.046
New World,Grand Entrance,Howler,4,mean,74.9,79.2,1.77,29.4,125,0.599,-0.035
New World,Grand Entrance,Howler,1,cheapest,261.1,81.5,6.42,87.4,125,2.089,1.437
New World,Grand Entrance,Howler,2,cheapest,130.5,40.7,3.21,43.7,125,1.044,0.718
New World,Grand Entrance,Howler,3,cheapest,87.0,27.2,2.14,29.1,125,0.696,0.479
New World,Grand Entrance,Howler,4,cheapest,65.3,20.4,1.61,21.8,125,0.522,0.359
New World,Grand Entrance,Sandwave,1,mean,125.1,317.0,7.86,55.1,75,1.668,-2.558
New World,Grand Entrance,Sandwave,2,mean,62.5,158.5,3.93,27.6,75,0.834,-1.279
New World,Grand Entrance,Sandwave,3,mean,41.7,105.7,2.62,18.4,75,0.556,-0.853
New World,Grand Entrance,Sandwave,4,mean,31.3,79.2,1.97,13.8,75,0.417,-0.640
New World,Grand Entrance,Sandwave,1,cheapest,93.8,81.5,6.81,31.6,75,1.251,0.164
New World,Grand Entrance,Sandwave,2,cheapest,46.9,40.7,3.41,15.8,75,0.625,0.082
New World,Grand Entrance,Sandwave,3,cheapest,31.3,27.2,2.27,10.5,75,0.417,0.055
New World,Grand Entrance,Sandwave,4,cheapest,23.4,20.4,1.70,7.9,75,0.313,0.041
New World,Grand Entrance,Squiggle,1,mean,98.0,317.0,7.62,44.7,50,1.960,-4.380
New World,Grand Entrance,Squiggle,2,mean,49.0,158.5,3.81,22.4,50,0.980,-2.190
New World,Grand Entrance,Squiggle,3,mean,32.7,105.7,2.54,14.9,50,0.653,-1.460
New World,Grand Entrance,Squiggle,4,mean,24.5,79.2,1.91,11.2,50,0.490,-1.095
New World,Grand Entrance,Squiggle,1,cheapest,71.2,81.5,6.71,24.0,50,1.423,-0.206
New World,Grand Entrance,Squiggle,2,cheapest,35.6,40.7,3.35,12.0,50,0.712,-0.103
New World,Grand Entrance,Squiggle,3,cheapest,23.7,27.2,2.24,8.0,50,0.474,-0.069
New World,Grand Entrance,Squiggle,4,cheapest,17.8,20.4,1.68,6.0,50,0.356,-0.052
New World,Grand Entrance,Swoop,1,mean,188.7,317.0,8.42,82.8,175,1.079,-0.733
New World,Grand Entrance,Swoop,2,mean,94.4,158.5,4.21,41.4,175,0.539,-0.366
New World,Grand Entrance,Swoop,3,mean,62.9,105.7,2.81,27.6,175,0.360,-0.244
New World,Grand Entrance,Swoop,4,mean,47.2,79.2,2.10,20.7,175,0.270,-0.183
New World,Grand Entrance,Swoop,1,cheapest,145.1,81.5,6.94,48.7,175,0.829,0.363
New World,Grand Entrance,Swoop,2,cheapest,72.5,40.7,3.47,24.3,175,0.414,0.182
New World,Grand Entrance,Swoop,3,cheapest,48.4,27.2,2.31,16.2,175,0.276,0.121
New World,Grand Entrance,Swoop,4,cheapest,36.3,20.4,1.74,12.2,175,0.207,0.091
New World,Grand Entrance,Tumble,1,mean,117.9,317.0,7.34,51.8,50,2.358,-3.982
New World,Grand Entrance,Tumble,2,mean,58.9,158.5,3.67,25.9,50,1.179,-1.991
New World,Grand Entrance,Tumble,3,mean,39.3,105.7,2.45,17.3,50,0.786,-1.327
New World,Grand Entrance,Tumble,4,mean,29.5,79.2,1.83,13.0,50,0.589,-0.995
New World,Grand Entrance,Tumble,1,cheapest,89.6,81.5,6.54,30.2,50,1.793,0.163
New World,Grand Entrance,Tumble,2,cheapest,44.8,40.7,3.27,15.1,50,0.896,0.082
New World,Grand Entrance,Tumble,3,cheapest,29.9,27.2,2.18,10.1,50,0.598,0.054
New World,Grand Entrance,Tumble,4,cheapest,22.4,20.4,1.64,7.6,50,0.448,0.041
New World,Grand Entrance,Zip,1,mean,195.9,317.0,7.07,79.4,100,1.959,-1.210
New World,Grand Entrance,Zip,2,mean,98.0,158.5,3.54,39.7,100,0.980,-0.605
New World,Grand Entrance,Zip,3,mean,65.3,105.7,2.36,26.5,100,0.653,-0.403
New World,Grand Entrance,Zip,4,mean,49.0,79.2,1.77,19.8,100,0.490,-0.303
New World,Grand Entrance,Zip,1,cheapest,165.7,81.5,6.42,55.5,100,1.657,0.842
New World,Grand Entrance,Zip,2,cheapest,82.8,40.7,3.21,27.8,100,0.828,0.421
New World,Grand Entrance,Zip,3,cheapest,55.2,27.2,2.14,18.5,100,0.552,0.281
New World,Grand Entrance,Zip,4,cheapest,41.4,20.4,1.60,13.9,100,0.414,0.210
New World,The View,Chonky,1,mean,149.8,406.6,9.13,43.1,50,2.997,-5.135
New World,The View,Chonky,2,mean,74.9,203.3,4.57,21.6,50,1.498,-2.567
New World,The View,Chonky,3,mean,49.9,135.5,3.04,14.4,50,0.999,-1.712
New World,The View,Chonky,4,mean,37.5,101.6,2.28,10.8,50,0.749,-1.284
New World,The View,Chonky,1,cheapest,133.4,163.0,8.57,33.7,50,2.668,-0.591
New World,The View,Chonky,2,cheapest,66.7,81.5,4.29,16.9,50,1.334,-0.296
New World,The View,Chonky,3,cheapest,44.5,54.3,2.86,11.2,50,0.889,-0.197
New World,The View,Chonky,4,cheapest,33.4,40.7,2.14,8.4,50,0.667,-0.148
New World,The View,Cruz,1,mean,206.6,406.6,9.87,61.6,50,4.132,-4.000
New World,The View,Cruz,2,mean,103.3,203.3,4.94,30.8,50,2.066,-2.000
New World,The View,Cruz,3,mean,68.9,135.5,3.29,20.5,50,1.377,-1.333
New World,The View,Cruz,4,mean,51.6,101.6,2.47,15.4,50,1.033,-1.000
New World,The View,Cruz,1,cheapest,177.2,163.0,8.95,44.7,50,3.544,0.285
New World,The View,Cruz,2,cheapest,88.6,81.5,4.47,22.3,50,1.772,0.142
New World,The View,Cruz,3,cheapest,59.1,54.3,2.98,14.9,50,1.181,0.095
New World,The View,Cruz,4,cheapest,44.3,40.7,2.24,11.2,50,0.886,0.071
New World,The View,Howler,1,mean,393.2,406.6,9.31,110.6,125,3.146,-0.107
New World,The View,Howler,2,mean,196.6,203.3,4.65,55.3,125,1.573,-0.053
New World,The View,Howler,3,mean,131.1,135.5,3.10,36.9,125,1.049,-0.036
New World,The View,Howler,4,mean,98.3,101.6,2.33,27.7,125,0.786,-0.027
New World,The View,Howler,1,cheapest,355.5,163.0,8.67,89.2,125,2.844,1.540
New World,The View,Howler,2,cheapest,177.7,81.5,4.33,44.6,125,1.422,0.770
New World,The View,Howler,3,cheapest,118.5,54.3,2.89,29.7,125,0.948,0.513
New World,The View,Howler,4,cheapest,88.9,40.7,2.17,22.3,125,0.711,0.385
New World,The View,Sandwave,1,mean,167.0,406.6,10.48,55.3,75,2.227,-3.194
New World,The View,Sandwave,2,mean,83.5,203.3,5.24,27.7,75,1.113,-1.597
New World,The View,Sandwave,3,mean,55.7,135.5,3.49,18.4,75,0.742,-1.065
New World,The View,Sandwave,4,mean,41.8,101.6,2.62,13.8,75,0.557,-0.799
New World,The View,Sandwave,1,cheapest,135.0,163.0,9.40,34.1,75,1.801,-0.372
New World,The View,Sandwave,2,cheapest,67.5,81.5,4.70,17.1,75,0.900,-0.186
New World,The View,Sandwave,3,cheapest,45.0,54.3,3.13,11.4,75,0.600,-0.124
New World,The View,Sandwave,4,cheapest,33.8,40.7,2.35,8.5,75,0.450,-0.093
New World,The View,Squiggle,1,mean,129.7,406.6,10.05,43.5,50,2.594,-5.537
New World,The View,Squiggle,2,mean,64.9,203.3,5.03,21.8,50,1.297,-2.769
New World,The View,Squiggle,3,mean,43.2,135.5,3.35,14.5,50,0.865,-1.846
New World,The View,Squiggle,4,mean,32.4,101.6,2.51,10.9,50,0.649,-1.384
New World,The View,Squiggle,1,cheapest,102.9,163.0,9.18,26.1,50,2.057,-1.202
New World,The View,Squiggle,2,cheapest,51.4,81.5,4.59,13.0,50,1.029,-0.601
New World,The View,Squiggle,3,cheapest,34.3,54.3,3.06,8.7,50,0.686,-0.401
New World,The View,Squiggle,4,cheapest,25.7,40.7,2.29,6.5,50,0.514,-0.300
New World,The View,Swoop,1,mean,245.2,406.6,10.93,75.5,175,1.401,-0.922
New World,The View,Swoop,2,mean,122.6,203.3,5.47,37.7,175,0.701,-0.461
New World,The View,Swoop,3,mean,81.7,135.5,3.64,25.2,175,0.467,-0.307
New World,The View,Swoop,4,mean,61.3,101.6,2.73,18.9,175,0.350,-0.231
New World,The View,Swoop,1,cheapest,202.4,163.0,9.50,51.0,175,1.156,0.225
New World,The View,Swoop,2,cheapest,101.2,81.5,4.75,25.5,175,0.578,0.113
New World,The View,Swoop,3,cheapest,67.5,54.3,3.17,17.0,175,0.385,0.075
New World,The View,Swoop,4,cheapest,50.6,40.7,2.37,12.7,175,0.289,0.056
New World,The View,Tumble,1,mean,155.9,406.6,9.68,50.5,50,3.118,-5.013
New World,The View,Tumble,2,mean,78.0,203.3,4.84,25.2,50,1.559,-2.507
New World,The View,Tumble,3,mean,52.0,135.5,3.23,16.8,50,1.039,-1.671
New World,The View,Tumble,4,mean,39.0,101.6,2.42,12.6,50,0.780,-1.253
New World,The View,Tumble,1,cheapest,127.1,163.0,8.89,32.1,50,2.542,-0.717
New World,The View,Tumble,2,cheapest,63.6,81.5,4.44,16.1,50,1.271,-0.358
New World,The View,Tumble,3,cheapest,42.4,54.3,2.96,10.7,50,0.847,-0.239
New World,The View,Tumble,4,cheapest,31.8,40.7,2.22,8.0,50,0.636,-0.179
New World,The View,Zip,1,mean,257.2,406.6,9.30,74.8,100,2.572,-1.494
New World,The View,Zip,2,mean,128.6,203.3,4.65,37.4,100,1.286,-0.747
New World,The View,Zip,3,mean,85.7,135.5,3.10,24.9,100,0.857,-0.498
New World,The View,Zip,4,mean,64.3,101.6,2.33,18.7,100,0.643,-0.373
New World,The View,Zip,1,cheapest,227.3,163.0,8.66,57.2,100,2.273,0.643
New World,The View,Zip,2,cheapest,113.6,81.5,4.33,28.6,100,1.136,0.322
New World,The View,Zip,3,cheapest,75.8,54.3,2.89,19.1,100,0.758,0.214
New World,The View,Zip,4,cheapest,56.8,40.7,2.17,14.3,100,0.568,0.161
New World,Reminisce,Chonky,1,mean,116.2,354.7,6.98,43.1,50,2.325,-4.770
New World,Reminisce,Chonky,2,mean,58.1,177.4,3.49,21.6,50,1.162,-2.385
New World,Reminisce,Chonky,3,mean,38.7,118.2,2.33,14.4,50,0.775,-1.590
New World,Reminisce,Chonky,4,mean,29.1,88.7,1.75,10.8,50,0.581,-1.192
New World,Reminisce,Chonky,1,cheapest,99.8,122.2,6.44,33.8,50,1.996,-0.448
New World,Reminisce,Chonky,2,cheapest,49.9,61.1,3.22,16.9,50,0.998,-0.224
New World,Reminisce,Chonky,3,cheapest,33.3,40.7,2.15,11.3,50,0.665,-0.149
New World,Reminisce,Chonky,4,cheapest,25.0,30.6,1.61,8.4,50,0.499,-0.112
New World,Reminisce,Cruz,1,mean,161.6,354.7,7.62,61.7,50,3.232,-3.862
New World,Reminisce,Cruz,2,mean,80.8,177.4,3.81,30.8,50,1.616,-1.931
New World,Reminisce,Cruz,3,mean,53.9,118.2,2.54,20.6,50,1.077,-1.287
New World,Reminisce,Cruz,4,mean,40.4,88.7,1.91,15.4,50,0.808,-0.966
New World,Reminisce,Cruz,1,cheapest,132.8,122.2,6.72,44.7,50,2.655,0.211
New World,Reminisce,Cruz,2,cheapest,66.4,61.1,3.36,22.4,50,1.328,0.105
New World,Reminisce,Cruz,3,cheapest,44.3,40.7,2.24,14.9,50,0.885,0.070
New World,Reminisce,Cruz,4,cheapest,33.2,30.6,1.68,11.2,50,0.664,0.053
New World,Reminisce,Howler,1,mean,303.5,354.7,7.13,110.7,125,2.428,-0.410
New World,Reminisce,Howler,2,mean,151.7,177.4,3.57,55.4,125,1.214,-0.205
New World,Reminisce,Howler,3,mean,101.2,118.2,2.38,36.9,125,0.809,-0.137
New World,Reminisce,Howler,4,mean,75.9,88.7,1.78,27.7,125,0.607,-0.103
New World,Reminisce,Howler,1,cheapest,266.5,122.2,6.51,89.3,125,2.132,1.155
New World,Reminisce,Howler,2,cheapest,133.3,61.1,3.25,44.7,125,1.066,0.577
New World,Reminisce,Howler,3,cheapest,88.8,40.7,2.17,29.8,125,0.711,0.385
New World,Reminisce,Howler,4,cheapest,66.6,30.6,1.63,22.3,125,0.533,0.289
New World,Reminisce,Sandwave,1,mean,132.2,354.7,8.10,55.4,75,1.763,-2.967
New World,Reminisce,Sandwave,2,mean,66.1,177.4,4.05,27.7,75,0.881,-1.484
New World,Reminisce,Sandwave,3,mean,44.1,118.2,2.70,18.5,75,0.588,-0.989
New World,Reminisce,Sandwave,4,mean,33.1,88.7,2.02,13.8,75,0.441,-0.742
New World,Reminisce,Sandwave,1,cheapest,101.1,122.2,7.06,34.2,75,1.347,-0.282
New World,Reminisce,Sandwave,2,cheapest,50.5,61.1,3.53,17.1,75,0.674,-0.141
New World,Reminisce,Sandwave,3,cheapest,33.7,40.7,2.35,11.4,75,0.449,-0.094
New World,Reminisce,Sandwave,4,cheapest,25.3,30.6,1.77,8.5,75,0.337,-0.071
New World,Reminisce,Squiggle,1,mean,103.2,354.7,7.76,43.6,50,2.064,-5.030
New World,Reminisce,Squiggle,2,mean,51.6,177.4,3.88,21.8,50,1.032,-2.515
New World,Reminisce,Squiggle,3,mean,34.4,118.2,2.59,14.5,50,0.688,-1.677
New World,Reminisce,Squiggle,4,mean,25.8,88.7,1.94,10.9,50,0.516,-1.258
New World,Reminisce,Squiggle,1,cheapest,76.9,122.2,6.90,26.1,50,1.538,-0.907
New World,Reminisce,Squiggle,2,cheapest,38.4,61.1,3.45,13.1,50,0.769,-0.453
New World,Reminisce,Squiggle,3,cheapest,25.6,40.7,2.30,8.7,50,0.513,-0.302
New World,Reminisce,Squiggle,4,cheapest,19.2,30.6,1.72,6.5,50,0.384,-0.227
New World,Reminisce,Swoop,1,mean,193.6,354.7,8.53,75.6,175,1.106,-0.921
New World,Reminisce,Swoop,2,mean,96.8,177.4,4.27,37.8,175,0.553,-0.460
New World,Reminisce,Swoop,3,mean,64.5,118.2,2.84,25.2,175,0.369,-0.307
New World,Reminisce,Swoop,4,mean,48.4,88.7,2.13,18.9,175,0.277,-0.230
New World,Reminisce,Swoop,1,cheapest,151.8,122.2,7.14,51.1,175,0.867,0.169
New World,Reminisce,Swoop,2,cheapest,75.9,61.1,3.57,25.5,175,0.434,0.084
New World,Reminisce,Swoop,3,cheapest,50.6,40.7,2.38,17.0,175,0.289,0.056
New World,Reminisce,Swoop,4,cheapest,37.9,30.6,1.78,12.8,175,0.217,0.042
New World,Reminisce,Tumble,1,mean,123.1,354.7,7.44,50.5,50,2.462,-4.633
New World,Reminisce,Tumble,2,mean,61.5,177.4,3.72,25.3,50,1.231,-2.317
New World,Reminisce,Tumble,3,mean,41.0,118.2,2.48,16.8,50,0.821,-1.544
New World,Reminisce,Tumble,4,mean,30.8,88.7,1.86,12.6,50,0.615,-1.158
New World,Reminisce,Tumble,1,cheapest,95.1,122.2,6.67,32.2,50,1.902,-0.543
New World,Reminisce,Tumble,2,cheapest,47.5,61.1,3.34,16.1,50,0.951,-0.271
New World,Reminisce,Tumble,3,cheapest,31.7,40.7,2.22,10.7,50,0.634,-0.181
New World,Reminisce,Tumble,4,cheapest,23.8,30.6,1.67,8.0,50,0.475,-0.136
New World,Reminisce,Zip,1,mean,199.6,354.7,7.13,74.9,100,1.996,-1.552
New World,Reminisce,Zip,2,mean,99.8,177.4,3.56,37.5,100,0.998,-0.776
New World,Reminisce,Zip,3,mean,66.5,118.2,2.38,25.0,100,0.665,-0.517
New World,Reminisce,Zip,4,mean,49.9,88.7,1.78,18.7,100,0.499,-0.388
New World,Reminisce,Zip,1,cheapest,170.3,122.2,6.51,57.3,100,1.703,0.481
New World,Reminisce,Zip,2,cheapest,85.1,61.1,3.25,28.6,100,0.851,0.240
New World,Reminisce,Zip,3,cheapest,56.8,40.7,2.17,19.1,100,0.568,0.160
New World,Reminisce,Zip,4,cheapest,42.6,30.6,1.63,14.3,100,0.426,0.120
Somnambulist Station,Switchyard,Chonky,1,mean,167.9,167.0,10.75,35.2,50,3.358,0.018
Somnambulist Station,Switchyard,Chonky,2,mean,84.0,83.5,5.38,17.6,50,1.679,0.009
Somnambulist Station,Switchyard,Chonky,3,mean,56.0,55.7,3.58,11.7,50,1.119,0.006
Somnambulist Station,Switchyard,Chonky,4,mean,42.0,41.8,2.69,8.8,50,0.840,0.004
Somnambulist Station,Switchyard,Chonky,1,cheapest,164.1,91.5,10.64,33.0,50,3.282,1.452
Somnambulist Station,Switchyard,Chonky,2,cheapest,82.1,45.8,5.32,16.5,50,1.641,0.726
Somnambulist Station,Switchyard,Chonky,3,cheapest,54.7,30.5,3.55,11.0,50,1.094,0.484
Somnambulist Station,Switchyard,Chonky,4,cheapest,41.0,22.9,2.66,8.3,50,0.821,0.363
Somnambulist Station,Switchyard,Cruz,1,mean,219.5,167.0,11.19,47.5,50,4.389,1.049
Somnambulist Station,Switchyard,Cruz,2,mean,109.7,83.5,5.60,23.8,50,2.195,0.524
Somnambulist Station,Switchyard,Cruz,3,mean,73.2,55.7,3.73,15.8,50,1.463,0.350
Somnambulist Station,Switchyard,Cruz,4,mean,54.9,41.8,2.80,11.9,50,1.097,0.262
Somnambulist Station,Switchyard,Cruz,1,cheapest,211.4,91.5,10.99,42.5,50,4.228,2.398
Somnambulist Station,Switchyard,Cruz,2,cheapest,105.7,45.8,5.50,21.2,50,2.114,1.199
Somnambulist Station,Switchyard,Cruz,3,cheapest,70.5,30.5,3.66,14.2,50,1.409,0.799
Somnambulist Station,Switchyard,Cruz,4,cheapest,52.8,22.9,2.75,10.6,50,1.057,0.599
Somnambulist Station,Switchyard,Howler,1,mean,441.8,167.0,10.82,92.7,125,3.534,2.198
Somnambulist Station,Switchyard,Howler,2,mean,220.9,83.5,5.41,46.4,125,1.767,1.099
Somnambulist Station,Switchyard,Howler,3,mean,147.3,55.7,3.61,30.9,125,1.178,0.733
Somnambulist Station,Switchyard,Howler,4,mean,110.5,41.8,2.70,23.2,125,0.884,0.550
Somnambulist Station,Switchyard,Howler,1,cheapest,431.7,91.5,10.67,86.5,125,3.454,2.722
Somnambulist Station,Switchyard,Howler,2,cheapest,215.8,45.8,5.33,43.3,125,1.727,1.361
Somnambulist Station,Switchyard,Howler,3,cheapest,143.9,30.5,3.56,28.8,125,1.151,0.907
Somnambulist Station,Switchyard,Howler,4,cheapest,107.9,22.9,2.67,21.6,125,0.863,0.680
Somnambulist Station,Switchyard,Sandwave,1,mean,155.6,167.0,11.30,39.1,75,2.075,-0.152
Somnambulist Station,Switchyard,Sandwave,2,mean,77.8,83.5,5.65,19.5,75,1.037,-0.076
Somnambulist Station,Switchyard,Sandwave,3,mean,51.9,55.7,3.77,13.0,75,0.692,-0.051
Somnambulist Station,Switchyard,Sandwave,4,mean,38.9,41.8,2.83,9.8,75,0.519,-0.038
Somnambulist Station,Switchyard,Sandwave,1,cheapest,142.4,91.5,10.89,28.7,75,1.898,0.678
Somnambulist Station,Switchyard,Sandwave,2,cheapest,71.2,45.8,5.44,14.3,75,0.949,0.339
Somnambulist Station,Switchyard,Sandwave,3,cheapest,47.5,30.5,3.63,9.6,75,0.633,0.226
Somnambulist Station,Switchyard,Sandwave,4,cheapest,35.6,22.9,2.72,7.2,75,0.475,0.170
Somnambulist Station,Switchyard,Squiggle,1,mean,119.1,167.0,11.21,30.1,50,2.383,-0.958
Somnambulist Station,Switchyard,Squiggle,2,mean,59.6,83.5,5.61,15.0,50,1.191,-0.479
Somnambulist Station,Switchyard,Squiggle,3,mean,39.7,55.7,3.74,10.0,50,0.794,-0.319
Somnambulist Station,Switchyard,Squiggle,4,mean,29.8,41.8,2.80,7.5,50,0.596,-0.239
Somnambulist Station,Switchyard,Squiggle,1,cheapest,108.5,91.5,10.91,21.9,50,2.171,0.341
Somnambulist Station,Switchyard,Squiggle,2,cheapest,54.3,45.8,5.45,10.9,50,1.085,0.170
Somnambulist Station,Switchyard,Squiggle,3,cheapest,36.2,30.5,3.64,7.3,50,0.724,0.114
Somnambulist Station,Switchyard,Squiggle,4,cheapest,27.1,22.9,2.73,5.5,50,0.543,0.085
Somnambulist Station,Switchyard,Swoop,1,mean,248.1,167.0,11.83,55.2,175,1.418,0.463
Somnambulist Station,Switchyard,Swoop,2,mean,124.0,83.5,5.92,27.6,175,0.709,0.232
Somnambulist Station,Switchyard,Swoop,3,mean,82.7,55.7,3.94,18.4,175,0.473,0.154
Somnambulist Station,Switchyard,Swoop,4,mean,62.0,41.8,2.96,13.8,175,0.354,0.116
Somnambulist Station,Switchyard,Swoop,1,cheapest,235.8,91.5,11.50,47.3,175,1.348,0.825
Somnambulist Station,Switchyard,Swoop,2,cheapest,117.9,45.8,5.75,23.7,175,0.674,0.412
Somnambulist Station,Switchyard,Swoop,3,cheapest,78.6,30.5,3.83,15.8,175,0.449,0.275
Somnambulist Station,Switchyard,Swoop,4,cheapest,59.0,22.9,2.87,11.8,175,0.337,0.206
Somnambulist Station,Switchyard,Tumble,1,mean,151.0,167.0,10.98,35.9,50,3.020,-0.321
Somnambulist Station,Switchyard,Tumble,2,mean,75.5,83.5,5.49,18.0,50,1.510,-0.160
Somnambulist Station,Switchyard,Tumble,3,mean,50.3,55.7,3.66,12.0,50,1.007,-0.107
Somnambulist Station,Switchyard,Tumble,4,mean,37.8,41.8,2.75,9.0,50,0.755,-0.080
Somnambulist Station,Switchyard,Tumble,1,cheapest,140.6,91.5,10.76,28.3,50,2.813,0.983
Somnambulist Station,Switchyard,Tumble,2,cheapest,70.3,45.8,5.38,14.2,50,1.406,0.491
Somnambulist Station,Switchyard,Tumble,3,cheapest,46.9,30.5,3.59,9.4,50,0.938,0.328
Somnambulist Station,Switchyard,Tumble,4,cheapest,35.2,22.9,2.69,7.1,50,0.703,0.246
Somnambulist Station,Switchyard,Zip,1,mean,280.7,167.0,10.81,60.3,100,2.807,1.137
Somnambulist Station,Switchyard,Zip,2,mean,140.4,83.5,5.41,30.2,100,1.404,0.568
Somnambulist Station,Switchyard,Zip,3,mean,93.6,55.7,3.60,20.1,100,0.936,0.379
Somnambulist Station,Switchyard,Zip,4,mean,70.2,41.8,2.70,15.1,100,0.702,0.284
Somnambulist Station,Switchyard,Zip,1,cheapest,272.0,91.5,10.67,54.6,100,2.720,1.805
Somnambulist Station,Switchyard,Zip,2,cheapest,136.0,45.8,5.33,27.3,100,1.360,0.902
Somnambulist Station,Switchyard,Zip,3,cheapest,90.7,30.5,3.56,18.2,100,0.907,0.602
Somnambulist Station,Switchyard,Zip,4,cheapest,68.0,22.9,2.67,13.6,100,0.680,0.451
Somnambulist Station,Last Light Boogie,Chonky,1,mean,206.4,300.5,13.07,37.8,50,4.127,-1.883
Somnambulist Station,Last Light Boogie,Chonky,2,mean,103.2,150.2,6.53,18.9,50,2.064,-0.941
Somnambulist Station,Last Light Boogie,Chonky,3,mean,68.8,100.2,4.36,12.6,50,1.376,-0.628
Somnambulist Station,Last Light Boogie,Chonky,4,mean,51.6,75.1,3.27,9.4,50,1.032,-0.471
Somnambulist Station,Last Light Boogie,Chonky,1,cheapest,199.0,161.1,12.85,34.0,50,3.981,0.759
Somnambulist Station,Last Light Boogie,Chonky,2,cheapest,99.5,80.6,6.42,17.0,50,1.990,0.379
Somnambulist Station,Last Light Boogie,Chonky,3,cheapest,66.3,53.7,4.28,11.3,50,1.327,0.253
Somnambulist Station,Last Light Boogie,Chonky,4,cheapest,49.8,40.3,3.21,8.5,50,0.995,0.190
Somnambulist Station,Last Light Boogie,Cruz,1,mean,273.9,300.5,13.73,50.4,50,5.477,-0.533
Somnambulist Station,Last Light Boogie,Cruz,2,mean,136.9,150.2,6.86,25.2,50,2.739,-0.266
Somnambulist Station,Last Light Boogie,Cruz,3,mean,91.3,100.2,4.58,16.8,50,1.826,-0.178
Somnambulist Station,Last Light Boogie,Cruz,4,mean,68.5,75.1,3.43,12.6,50,1.369,-0.133
Somnambulist Station,Last Light Boogie,Cruz,1,cheapest,258.7,161.1,13.33,44.7,50,5.173,1.951
Somnambulist Station,Last Light Boogie,Cruz,2,cheapest,129.3,80.6,6.66,22.3,50,2.587,0.976
Somnambulist Station,Last Light Boogie,Cruz,3,cheapest,86.2,53.7,4.44,14.9,50,1.724,0.650
Somnambulist Station,Last Light Boogie,Cruz,4,cheapest,64.7,40.3,3.33,11.2,50,1.293,0.488
Somnambulist Station,Last Light Boogie,Howler,1,mean,543.6,300.5,13.19,96.6,125,4.349,1.945
Somnambulist Station,Last Light Boogie,Howler,2,mean,271.8,150.2,6.60,48.3,125,2.174,0.972
Somnambulist Station,Last Light Boogie,Howler,3,mean,181.2,100.2,4.40,32.2,125,1.450,0.648
Somnambulist Station,Last Light Boogie,Howler,4,mean,135.9,75.1,3.30,24.1,125,1.087,0.486
Somnambulist Station,Last Light Boogie,Howler,1,cheapest,524.5,161.1,12.90,89.3,125,4.196,2.907
Somnambulist Station,Last Light Boogie,Howler,2,cheapest,262.2,80.6,6.45,44.6,125,2.098,1.453
Somnambulist Station,Last Light Boogie,Howler,3,cheapest,174.8,53.7,4.30,29.8,125,1.399,0.969
Somnambulist Station,Last Light Boogie,Howler,4,cheapest,131.1,40.3,3.23,22.3,125,1.049,0.727
Somnambulist Station,Last Light Boogie,Sandwave,1,mean,203.5,300.5,14.13,41.7,75,2.714,-1.293
Somnambulist Station,Last Light Boogie,Sandwave,2,mean,101.8,150.2,7.06,20.9,75,1.357,-0.647
Somnambulist Station,Last Light Boogie,Sandwave,3,mean,67.8,100.2,4.71,13.9,75,0.905,-0.431
Somnambulist Station,Last Light Boogie,Sandwave,4,mean,50.9,75.1,3.53,10.4,75,0.678,-0.323
Somnambulist Station,Last Light Boogie,Sandwave,1,cheapest,178.8,161.1,13.32,32.5,75,2.384,0.236
Somnambulist Station,Last Light Boogie,Sandwave,2,cheapest,89.4,80.6,6.66,16.2,75,1.192,0.118
Somnambulist Station,Last Light Boogie,Sandwave,3,cheapest,59.6,53.7,4.44,10.8,75,0.795,0.079
Somnambulist Station,Last Light Boogie,Sandwave,4,cheapest,44.7,40.3,3.33,8.1,75,0.596,0.059
Somnambulist Station,Last Light Boogie,Squiggle,1,mean,156.5,300.5,13.88,32.2,50,3.129,-2.881
Somnambulist Station,Last Light Boogie,Squiggle,2,mean,78.2,150.2,6.94,16.1,50,1.565,-1.440
Somnambulist Station,Last Light Boogie,Squiggle,3,mean,52.2,100.2,4.63,10.7,50,1.043,-0.960
Somnambulist Station,Last Light Boogie,Squiggle,4,mean,39.1,75.1,3.47,8.0,50,0.782,-0.720
Somnambulist Station,Last Light Boogie,Squiggle,1,cheapest,136.7,161.1,13.27,25.0,50,2.733,-0.489
Somnambulist Station,Last Light Boogie,Squiggle,2,cheapest,68.3,80.6,6.63,12.5,50,1.367,-0.244
Somnambulist Station,Last Light Boogie,Squiggle,3,cheapest,45.6,53.7,4.42,8.3,50,0.911,-0.163
Somnambulist Station,Last Light Boogie,Squiggle,4,cheapest,34.2,40.3,3.32,6.2,50,0.683,-0.122
Somnambulist Station,Last Light Boogie,Swoop,1,mean,313.9,300.5,14.68,58.7,175,1.793,0.076
Somnambulist Station,Last Light Boogie,Swoop,2,mean,156.9,150.2,7.34,29.3,175,0.897,0.038
Somnambulist Station,Last Light Boogie,Swoop,3,mean,104.6,100.2,4.89,19.6,175,0.598,0.025
Somnambulist Station,Last Light Boogie,Swoop,4,mean,78.5,75.1,3.67,14.7,175,0.448,0.019
Somnambulist Station,Last Light Boogie,Swoop,1,cheapest,290.7,161.1,14.02,50.7,175,1.661,0.741
Somnambulist Station,Last Light Boogie,Swoop,2,cheapest,145.4,80.6,7.01,25.3,175,0.831,0.370
Somnambulist Station,Last Light Boogie,Swoop,3,cheapest,96.9,53.7,4.67,16.9,175,0.554,0.247
Somnambulist Station,Last Light Boogie,Swoop,4,cheapest,72.7,40.3,3.51,12.7,175,0.415,0.185
Somnambulist Station,Last Light Boogie,Tumble,1,mean,194.3,300.5,13.49,37.9,50,3.887,-2.123
Somnambulist Station,Last Light Boogie,Tumble,2,mean,97.2,150.2,6.75,19.0,50,1.943,-1.062
Somnambulist Station,Last Light Boogie,Tumble,3,mean,64.8,100.2,4.50,12.6,50,1.296,-0.708
Somnambulist Station,Last Light Boogie,Tumble,4,mean,48.6,75.1,3.37,9.5,50,0.972,-0.531
Somnambulist Station,Last Light Boogie,Tumble,1,cheapest,175.3,161.1,13.06,31.4,50,3.506,0.284
Somnambulist Station,Last Light Boogie,Tumble,2,cheapest,87.7,80.6,6.53,15.7,50,1.753,0.142
Somnambulist Station,Last Light Boogie,Tumble,3,cheapest,58.4,53.7,4.35,10.5,50,1.169,0.095
Somnambulist Station,Last Light Boogie,Tumble,4,cheapest,43.8,40.3,3.26,7.9,50,0.877,0.071
Somnambulist Station,Last Light Boogie,Zip,1,mean,348.2,300.5,13.19,62.6,100,3.482,0.477
Somnambulist Station,Last Light Boogie,Zip,2,mean,174.1,150.2,6.60,31.3,100,1.741,0.238
Somnambulist Station,Last Light Boogie,Zip,3,mean,116.1,100.2,4.40,20.9,100,1.161,0.159
Somnambulist Station,Last Light Boogie,Zip,4,mean,87.0,75.1,3.30,15.6,100,0.870,0.119
Somnambulist Station,Last Light Boogie,Zip,1,cheapest,331.9,161.1,12.90,57.1,100,3.319,1.708
Somnambulist Station,Last Light Boogie,Zip,2,cheapest,165.9,80.6,6.45,28.5,100,1.659,0.854
Somnambulist Station,Last Light Boogie,Zip,3,cheapest,110.6,53.7,4.30,19.0,100,1.106,0.569
Somnambulist Station,Last Light Boogie,Zip,4,cheapest,83.0,40.3,3.22,14.3,100,0.830,0.427
Somnambulist Station,Platform Zero Remix,Chonky,1,mean,199.5,224.2,12.80,41.4,50,3.990,-0.494
Somnambulist Station,Platform Zero Remix,Chonky,2,mean,99.8,112.1,6.40,20.7,50,1.995,-0.247
Somnambulist Station,Platform Zero Remix,Chonky,3,mean,66.5,74.7,4.27,13.8,50,1.330,-0.165
Somnambulist Station,Platform Zero Remix,Chonky,4,mean,49.9,56.1,3.20,10.4,50,0.998,-0.124
Somnambulist Station,Platform Zero Remix,Chonky,1,cheapest,192.7,110.2,12.58,32.9,50,3.854,1.651
Somnambulist Station,Platform Zero Remix,Chonky,2,cheapest,96.3,55.1,6.29,16.5,50,1.927,0.825
Somnambulist Station,Platform Zero Remix,Chonky,3,cheapest,64.2,36.7,4.19,11.0,50,1.285,0.550
Somnambulist Station,Platform Zero Remix,Chonky,4,cheapest,48.2,27.5,3.14,8.2,50,0.963,0.413
Somnambulist Station,Platform Zero Remix,Cruz,1,mean,260.9,224.2,13.29,56.3,50,5.218,0.733
Somnambulist Station,Platform Zero Remix,Cruz,2,mean,130.4,112.1,6.65,28.1,50,2.609,0.366
Somnambulist Station,Platform Zero Remix,Cruz,3,mean,87.0,74.7,4.43,18.8,50,1.739,0.244
Somnambulist Station,Platform Zero Remix,Cruz,4,mean,65.2,56.1,3.32,14.1,50,1.304,0.183
Somnambulist Station,Platform Zero Remix,Cruz,1,cheapest,247.7,110.2,12.90,42.8,50,4.955,2.752
Somnambulist Station,Platform Zero Remix,Cruz,2,cheapest,123.9,55.1,6.45,21.4,50,2.477,1.376
Somnambulist Station,Platform Zero Remix,Cruz,3,cheapest,82.6,36.7,4.30,14.3,50,1.652,0.917
Somnambulist Station,Platform Zero Remix,Cruz,4,cheapest,61.9,27.5,3.23,10.7,50,1.239,0.688
Somnambulist Station,Platform Zero Remix,Howler,1,mean,526.9,224.2,12.89,104.0,125,4.215,2.421
Somnambulist Station,Platform Zero Remix,Howler,2,mean,263.4,112.1,6.45,52.0,125,2.107,1.211
Somnambulist Station,Platform Zero Remix,Howler,3,mean,175.6,74.7,4.30,34.7,125,1.405,0.807
Somnambulist Station,Platform Zero Remix,Howler,4,mean,131.7,56.1,3.22,26.0,125,1.054,0.605
Somnambulist Station,Platform Zero Remix,Howler,1,cheapest,510.1,110.2,12.61,86.8,125,4.081,3.200
Somnambulist Station,Platform Zero Remix,Howler,2,cheapest,255.0,55.1,6.31,43.4,125,2.040,1.600
Somnambulist Station,Platform Zero Remix,Howler,3,cheapest,170.0,36.7,4.20,28.9,125,1.360,1.067
Somnambulist Station,Platform Zero Remix,Howler,4,cheapest,127.5,27.5,3.15,21.7,125,1.020,0.800
Somnambulist Station,Platform Zero Remix,Sandwave,1,mean,187.6,224.2,13.51,43.2,75,2.501,-0.489
Somnambulist Station,Platform Zero Remix,Sandwave,2,mean,93.8,112.1,6.76,21.6,75,1.250,-0.244
Somnambulist Station,Platform Zero Remix,Sandwave,3,mean,62.5,74.7,4.50,14.4,75,0.834,-0.163
Somnambulist Station,Platform Zero Remix,Sandwave,4,mean,46.9,56.1,3.38,10.8,75,0.625,-0.122
Somnambulist Station,Platform Zero Remix,Sandwave,1,cheapest,169.7,110.2,12.91,30.5,75,2.262,0.794
Somnambulist Station,Platform Zero Remix,Sandwave,2,cheapest,84.8,55.1,6.45,15.3,75,1.131,0.397
Somnambulist Station,Platform Zero Remix,Sandwave,3,cheapest,56.6,36.7,4.30,10.2,75,0.754,0.265
Somnambulist Station,Platform Zero Remix,Sandwave,4,cheapest,42.4,27.5,3.23,7.6,75,0.566,0.198
Somnambulist Station,Platform Zero Remix,Squiggle,1,mean,143.6,224.2,13.36,34.5,50,2.872,-1.613
Somnambulist Station,Platform Zero Remix,Squiggle,2,mean,71.8,112.1,6.68,17.2,50,1.436,-0.807
Somnambulist Station,Platform Zero Remix,Squiggle,3,mean,47.9,74.7,4.45,11.5,50,0.957,-0.538
Somnambulist Station,Platform Zero Remix,Squiggle,4,mean,35.9,56.1,3.34,8.6,50,0.718,-0.403
Somnambulist Station,Platform Zero Remix,Squiggle,1,cheapest,128.9,110.2,12.87,23.4,50,2.579,0.376
Somnambulist Station,Platform Zero Remix,Squiggle,2,cheapest,64.5,55.1,6.43,11.7,50,1.289,0.188
Somnambulist Station,Platform Zero Remix,Squiggle,3,cheapest,43.0,36.7,4.29,7.8,50,0.860,0.125
Somnambulist Station,Platform Zero Remix,Squiggle,4,cheapest,32.2,27.5,3.22,5.8,50,0.645,0.094
Somnambulist Station,Platform Zero Remix,Swoop,1,mean,294.1,224.2,14.00,66.9,175,1.681,0.399
Somnambulist Station,Platform Zero Remix,Swoop,2,mean,147.0,112.1,7.00,33.4,175,0.840,0.200
Somnambulist Station,Platform Zero Remix,Swoop,3,mean,98.0,74.7,4.67,22.3,175,0.560,0.133
Somnambulist Station,Platform Zero Remix,Swoop,4,mean,73.5,56.1,3.50,16.7,175,0.420,0.100
Somnambulist Station,Platform Zero Remix,Swoop,1,cheapest,274.4,110.2,13.38,47.8,175,1.568,0.939
Somnambulist Station,Platform Zero Remix,Swoop,2,cheapest,137.2,55.1,6.69,23.9,175,0.784,0.469
Somnambulist Station,Platform Zero Remix,Swoop,3,cheapest,91.5,36.7,4.46,15.9,175,0.523,0.313
Somnambulist Station,Platform Zero Remix,Swoop,4,cheapest,68.6,27.5,3.34,12.0,175,0.392,0.235
Somnambulist Station,Platform Zero Remix,Tumble,1,mean,181.7,224.2,13.10,41.3,50,3.633,-0.851
Somnambulist Station,Platform Zero Remix,Tumble,2,mean,90.8,112.1,6.55,20.7,50,1.817,-0.426
Somnambulist Station,Platform Zero Remix,Tumble,3,mean,60.6,74.7,4.37,13.8,50,1.211,-0.284
Somnambulist Station,Platform Zero Remix,Tumble,4,mean,45.4,56.1,3.27,10.3,50,0.908,-0.213
Somnambulist Station,Platform Zero Remix,Tumble,1,cheapest,167.2,110.2,12.72,29.8,50,3.344,1.141
Somnambulist Station,Platform Zero Remix,Tumble,2,cheapest,83.6,55.1,6.36,14.9,50,1.672,0.571
Somnambulist Station,Platform Zero Remix,Tumble,3,cheapest,55.7,36.7,4.24,9.9,50,1.115,0.380
Somnambulist Station,Platform Zero Remix,Tumble,4,cheapest,41.8,27.5,3.18,7.4,50,0.836,0.285
Somnambulist Station,Platform Zero Remix,Zip,1,mean,335.2,224.2,12.89,68.4,100,3.352,1.110
Somnambulist Station,Platform Zero Remix,Zip,2,mean,167.6,112.1,6.44,34.2,100,1.676,0.555
Somnambulist Station,Platform Zero Remix,Zip,3,mean,111.7,74.7,4.30,22.8,100,1.117,0.370
Somnambulist Station,Platform Zero Remix,Zip,4,mean,83.8,56.1,3.22,17.1,100,0.838,0.277
Somnambulist Station,Platform Zero Remix,Zip,1,cheapest,321.6,110.2,12.61,55.2,100,3.216,2.114
Somnambulist Station,Platform Zero Remix,Zip,2,cheapest,160.8,55.1,6.31,27.6,100,1.608,1.057
Somnambulist Station,Platform Zero Remix,Zip,3,cheapest,107.2,36.7,4.20,18.4,100,1.072,0.705
Somnambulist Station,Platform Zero Remix,Zip,4,cheapest,80.4,27.5,3.15,13.8,100,0.804,0.529
Tranceway,Phantom Strut,Chonky,1,mean,270.4,342.1,17.19,35.6,50,5.407,-1.435
Tranceway,Phantom Strut,Chonky,2,mean,135.2,171.1,8.59,17.8,50,2.704,-0.718
Tranceway,Phantom Strut,Chonky,3,mean,90.1,114.0,5.73,11.9,50,1.802,-0.478
Tranceway,Phantom Strut,Chonky,4,mean,67.6,85.5,4.30,8.9,50,1.352,-0.359
Tranceway,Phantom Strut,Chonky,1,cheapest,265.8,195.2,17.06,33.4,50,5.316,1.412
Tranceway,Phantom Strut,Chonky,2,cheapest,132.9,97.6,8.53,16.7,50,2.658,0.706
Tranceway,Phantom Strut,Chonky,3,cheapest,88.6,65.1,5.69,11.1,50,1.772,0.471
Tranceway,Phantom Strut,Chonky,4,cheapest,66.4,48.8,4.26,8.3,50,1.329,0.353
Tranceway,Phantom Strut,Cruz,1,mean,355.3,342.1,17.92,47.0,50,7.106,0.263
Tranceway,Phantom Strut,Cruz,2,mean,177.6,171.1,8.96,23.5,50,3.553,0.131
Tranceway,Phantom Strut,Cruz,3,mean,118.4,114.0,5.97,15.7,50,2.369,0.088
Tranceway,Phantom Strut,Cruz,4,mean,88.8,85.5,4.48,11.8,50,1.776,0.066
Tranceway,Phantom Strut,Cruz,1,cheapest,342.2,195.2,17.64,42.9,50,6.845,2.941
Tranceway,Phantom Strut,Cruz,2,cheapest,171.1,97.6,8.82,21.5,50,3.422,1.470
Tranceway,Phantom Strut,Cruz,3,cheapest,114.1,65.1,5.88,14.3,50,2.282,0.980
Tranceway,Phantom Strut,Cruz,4,cheapest,85.6,48.8,4.41,10.7,50,1.711,0.735
Tranceway,Phantom Strut,Howler,1,mean,711.6,342.1,17.33,92.1,125,5.693,2.956
Tranceway,Phantom Strut,Howler,2,mean,355.8,171.1,8.66,46.1,125,2.846,1.478
Tranceway,Phantom Strut,Howler,3,mean,237.2,114.0,5.78,30.7,125,1.898,0.985
Tranceway,Phantom Strut,Howler,4,mean,177.9,85.5,4.33,23.0,125,1.423,0.739
Tranceway,Phantom Strut,Howler,1,cheapest,695.2,195.2,17.10,87.1,125,5.562,4.000
Tranceway,Phantom Strut,Howler,2,cheapest,347.6,97.6,8.55,43.5,125,2.781,2.000
Tranceway,Phantom Strut,Howler,3,cheapest,231.7,65.1,5.70,29.0,125,1.854,1.333
Tranceway,Phantom Strut,Howler,4,cheapest,173.8,48.8,4.28,21.8,125,1.390,1.000
Tranceway,Phantom Strut,Sandwave,1,mean,261.3,342.1,18.42,38.8,75,3.484,-1.078
Tranceway,Phantom Strut,Sandwave,2,mean,130.7,171.1,9.21,19.4,75,1.742,-0.539
Tranceway,Phantom Strut,Sandwave,3,mean,87.1,114.0,6.14,12.9,75,1.161,-0.359
Tranceway,Phantom Strut,Sandwave,4,mean,65.3,85.5,4.61,9.7,75,0.871,-0.269
Tranceway,Phantom Strut,Sandwave,1,cheapest,232.2,195.2,17.48,29.2,75,3.096,0.493
Tranceway,Phantom Strut,Sandwave,2,cheapest,116.1,97.6,8.74,14.6,75,1.548,0.247
Tranceway,Phantom Strut,Sandwave,3,cheapest,77.4,65.1,5.83,9.7,75,1.032,0.164
Tranceway,Phantom Strut,Sandwave,4,cheapest,58.0,48.8,4.37,7.3,75,0.774,0.123
Tranceway,Phantom Strut,Squiggle,1,mean,201.4,342.1,18.23,29.8,50,4.029,-2.814
Tranceway,Phantom Strut,Squiggle,2,mean,100.7,171.1,9.12,14.9,50,2.014,-1.407
Tranceway,Phantom Strut,Squiggle,3,mean,67.1,114.0,6.08,9.9,50,1.343,-0.938
Tranceway,Phantom Strut,Squiggle,4,mean,50.4,85.5,4.56,7.5,50,1.007,-0.704
Tranceway,Phantom Strut,Squiggle,1,cheapest,177.8,195.2,17.51,22.4,50,3.556,-0.348
Tranceway,Phantom Strut,Squiggle,2,cheapest,88.9,97.6,8.75,11.2,50,1.778,-0.174
Tranceway,Phantom Strut,Squiggle,3,cheapest,59.3,65.1,5.84,7.5,50,1.185,-0.116
Tranceway,Phantom Strut,Squiggle,4,cheapest,44.5,48.8,4.38,5.6,50,0.889,-0.087
Tranceway,Phantom Strut,Swoop,1,mean,403.2,342.1,18.98,54.4,175,2.304,0.349
Tranceway,Phantom Strut,Swoop,2,mean,201.6,171.1,9.49,27.2,175,1.152,0.174
Tranceway,Phantom Strut,Swoop,3,mean,134.4,114.0,6.33,18.1,175,0.768,0.116
Tranceway,Phantom Strut,Swoop,4,mean,100.8,85.5,4.74,13.6,175,0.576,0.087
Tranceway,Phantom Strut,Swoop,1,cheapest,382.1,195.2,18.47,47.9,175,2.183,1.068
Tranceway,Phantom Strut,Swoop,2,cheapest,191.0,97.6,9.24,24.0,175,1.092,0.534
Tranceway,Phantom Strut,Swoop,3,cheapest,127.4,65.1,6.16,16.0,175,0.728,0.356
Tranceway,Phantom Strut,Swoop,4,cheapest,95.5,48.8,4.62,12.0,175,0.546,0.267
Tranceway,Phantom Strut,Tumble,1,mean,250.1,342.1,17.67,35.7,50,5.003,-1.840
Tranceway,Phantom Strut,Tumble,2,mean,125.1,171.1,8.84,17.8,50,2.501,-0.920
Tranceway,Phantom Strut,Tumble,3,mean,83.4,114.0,5.89,11.9,50,1.668,-0.613
Tranceway,Phantom Strut,Tumble,4,mean,62.5,85.5,4.42,8.9,50,1.251,-0.460
Tranceway,Phantom Strut,Tumble,1,cheapest,229.2,195.2,17.26,28.8,50,4.585,0.681
Tranceway,Phantom Strut,Tumble,2,cheapest,114.6,97.6,8.63,14.4,50,2.292,0.340
Tranceway,Phantom Strut,Tumble,3,cheapest,76.4,65.1,5.75,9.6,50,1.528,0.227
Tranceway,Phantom Strut,Tumble,4,cheapest,57.3,48.8,4.31,7.2,50,1.146,0.170
Tranceway,Phantom Strut,Zip,1,mean,454.4,342.1,17.32,59.9,100,4.544,1.123
Tranceway,Phantom Strut,Zip,2,mean,227.2,171.1,8.66,29.9,100,2.272,0.561
Tranceway,Phantom Strut,Zip,3,mean,151.5,114.0,5.77,20.0,100,1.515,0.374
Tranceway,Phantom Strut,Zip,4,mean,113.6,85.5,4.33,15.0,100,1.136,0.281
Tranceway,Phantom Strut,Zip,1,cheapest,439.3,195.2,17.10,55.1,100,4.393,2.441
Tranceway,Phantom Strut,Zip,2,cheapest,219.6,97.6,8.55,27.5,100,2.196,1.220
Tranceway,Phantom Strut,Zip,3,cheapest,146.4,65.1,5.70,18.4,100,1.464,0.814
Tranceway,Phantom Strut,Zip,4,cheapest,109.8,48.8,4.27,13.8,100,1.098,0.610
Tranceway,Assembly Line Shuffle,Chonky,1,mean,278.9,532.8,17.44,40.4,50,5.578,-5.078
Tranceway,Assembly Line Shuffle,Chonky,2,mean,139.5,266.4,8.72,20.2,50,2.789,-2.539
Tranceway,Assembly Line Shuffle,Chonky,3,mean,93.0,177.6,5.81,13.5,50,1.859,-1.693
Tranceway,Assembly Line Shuffle,Chonky,4,mean,69.7,133.2,4.36,10.1,50,1.395,-1.269
Tranceway,Assembly Line Shuffle,Chonky,1,cheapest,283.6,510.1,17.64,40.4,50,5.672,-4.530
Tranceway,Assembly Line Shuffle,Chonky,2,cheapest,141.8,255.1,8.82,20.2,50,2.836,-2.265
Tranceway,Assembly Line Shuffle,Chonky,3,cheapest,94.5,170.0,5.88,13.5,50,1.891,-1.510
Tranceway,Assembly Line Shuffle,Chonky,4,cheapest,70.9,127.5,4.41,10.1,50,1.418,-1.133
Tranceway,Assembly Line Shuffle,Cruz,1,mean,374.2,532.8,18.40,54.9,50,7.485,-3.171
Tranceway,Assembly Line Shuffle,Cruz,2,mean,187.1,266.4,9.20,27.4,50,3.742,-1.586
Tranceway,Assembly Line Shuffle,Cruz,3,mean,124.7,177.6,6.13,18.3,50,2.495,-1.057
Tranceway,Assembly Line Shuffle,Cruz,4,mean,93.6,133.2,4.60,13.7,50,1.871,-0.793
Tranceway,Assembly Line Shuffle,Cruz,1,cheapest,376.8,510.1,18.63,54.9,50,7.536,-2.666
Tranceway,Assembly Line Shuffle,Cruz,2,cheapest,188.4,255.1,9.32,27.4,50,3.768,-1.333
Tranceway,Assembly Line Shuffle,Cruz,3,cheapest,125.6,170.0,6.21,18.3,50,2.512,-0.889
Tranceway,Assembly Line Shuffle,Cruz,4,cheapest,94.2,127.5,4.66,13.7,50,1.884,-0.667
Tranceway,Assembly Line Shuffle,Howler,1,mean,735.5,532.8,17.69,102.0,125,5.884,1.622
Tranceway,Assembly Line Shuffle,Howler,2,mean,367.8,266.4,8.84,51.0,125,2.942,0.811
Tranceway,Assembly Line Shuffle,Howler,3,mean,245.2,177.6,5.90,34.0,125,1.961,0.541
Tranceway,Assembly Line Shuffle,Howler,4,mean,183.9,133.2,4.42,25.5,125,1.471,0.405
Tranceway,Assembly Line Shuffle,Howler,1,cheapest,739.1,510.1,17.81,102.0,125,5.913,1.832
Tranceway,Assembly Line Shuffle,Howler,2,cheapest,369.6,255.1,8.90,51.0,125,2.957,0.916
Tranceway,Assembly Line Shuffle,Howler,3,cheapest,246.4,170.0,5.94,34.0,125,1.971,0.611
Tranceway,Assembly Line Shuffle,Howler,4,cheapest,184.8,127.5,4.45,25.5,125,1.478,0.458
Tranceway,Assembly Line Shuffle,Sandwave,1,mean,293.5,532.8,19.44,42.6,75,3.913,-3.191
Tranceway,Assembly Line Shuffle,Sandwave,2,mean,146.7,266.4,9.72,21.3,75,1.957,-1.596
Tranceway,Assembly Line Shuffle,Sandwave,3,mean,97.8,177.6,6.48,14.2,75,1.304,-1.064
Tranceway,Assembly Line Shuffle,Sandwave,4,mean,73.4,133.2,4.86,10.6,75,0.978,-0.798
Tranceway,Assembly Line Shuffle,Sandwave,1,cheapest,277.1,510.1,18.88,42.6,75,3.694,-3.107
Tranceway,Assembly Line Shuffle,Sandwave,2,cheapest,138.5,255.1,9.44,21.3,75,1.847,-1.554
Tranceway,Assembly Line Shuffle,Sandwave,3,cheapest,92.4,170.0,6.29,14.2,75,1.231,-1.036
Tranceway,Assembly Line Shuffle,Sandwave,4,cheapest,69.3,127.5,4.72,10.6,75,0.924,-0.777
Tranceway,Assembly Line Shuffle,Squiggle,1,mean,227.7,532.8,19.02,33.9,50,4.554,-6.102
Tranceway,Assembly Line Shuffle,Squiggle,2,mean,113.9,266.4,9.51,17.0,50,2.277,-3.051
Tranceway,Assembly Line Shuffle,Squiggle,3,mean,75.9,177.6,6.34,11.3,50,1.518,-2.034
Tranceway,Assembly Line Shuffle,Squiggle,4,mean,56.9,133.2,4.76,8.5,50,1.139,-1.525
Tranceway,Assembly Line Shuffle,Squiggle,1,cheapest,215.4,510.1,18.62,33.9,50,4.307,-5.895
Tranceway,Assembly Line Shuffle,Squiggle,2,cheapest,107.7,255.1,9.31,17.0,50,2.154,-2.947
Tranceway,Assembly Line Shuffle,Squiggle,3,cheapest,71.8,170.0,6.21,11.3,50,1.436,-1.965
Tranceway,Assembly Line Shuffle,Squiggle,4,cheapest,53.8,127.5,4.65,8.5,50,1.077,-1.474
Tranceway,Assembly Line Shuffle,Swoop,1,mean,432.3,532.8,19.78,65.0,175,2.470,-0.574
Tranceway,Assembly Line Shuffle,Swoop,2,mean,216.1,266.4,9.89,32.5,175,1.235,-0.287
Tranceway,Assembly Line Shuffle,Swoop,3,mean,144.1,177.6,6.59,21.7,175,0.823,-0.191
Tranceway,Assembly Line Shuffle,Swoop,4,mean,108.1,133.2,4.95,16.3,175,0.618,-0.144
Tranceway,Assembly Line Shuffle,Swoop,1,cheapest,433.3,510.1,20.05,65.0,175,2.476,-0.439
Tranceway,Assembly Line Shuffle,Swoop,2,cheapest,216.7,255.1,10.03,32.5,175,1.238,-0.219
Tranceway,Assembly Line Shuffle,Swoop,3,cheapest,144.4,170.0,6.68,21.7,175,0.825,-0.146
Tranceway,Assembly Line Shuffle,Swoop,4,cheapest,108.3,127.5,5.01,16.3,175,0.619,-0.110
Tranceway,Assembly Line Shuffle,Tumble,1,mean,275.1,532.8,18.22,40.7,50,5.503,-5.153
Tranceway,Assembly Line Shuffle,Tumble,2,mean,137.6,266.4,9.11,20.3,50,2.751,-2.577
Tranceway,Assembly Line Shuffle,Tumble,3,mean,91.7,177.6,6.07,13.6,50,1.834,-1.718
Tranceway,Assembly Line Shuffle,Tumble,4,mean,68.8,133.2,4.56,10.2,50,1.376,-1.288
Tranceway,Assembly Line Shuffle,Tumble,1,cheapest,267.7,510.1,18.18,40.7,50,5.355,-4.847
Tranceway,Assembly Line Shuffle,Tumble,2,cheapest,133.9,255.1,9.09,20.3,50,2.677,-2.424
Tranceway,Assembly Line Shuffle,Tumble,3,cheapest,89.2,170.0,6.06,13.6,50,1.785,-1.616
Tranceway,Assembly Line Shuffle,Tumble,4,cheapest,66.9,127.5,4.55,10.2,50,1.339,-1.212
Tranceway,Assembly Line Shuffle,Zip,1,mean,475.1,532.8,17.68,67.2,100,4.751,-0.577
Tranceway,Assembly Line Shuffle,Zip,2,mean,237.6,266.4,8.84,33.6,100,2.376,-0.288
Tranceway,Assembly Line Shuffle,Zip,3,mean,158.4,177.6,5.89,22.4,100,1.584,-0.192
Tranceway,Assembly Line Shuffle,Zip,4,mean,118.8,133.2,4.42,16.8,100,1.188,-0.144
Tranceway,Assembly Line Shuffle,Zip,1,cheapest,475.5,510.1,17.80,67.2,100,4.755,-0.346
Tranceway,Assembly Line Shuffle,Zip,2,cheapest,237.8,255.1,8.90,33.6,100,2.378,-0.173
Tranceway,Assembly Line Shuffle,Zip,3,cheapest,158.5,170.0,5.93,22.4,100,1.585,-0.115
Tranceway,Assembly Line Shuffle,Zip,4,cheapest,118.9,127.5,4.45,16.8,100,1.189,-0.086
Tranceway,Machine Room,Chonky,1,mean,148.7,327.1,9.09,42.1,50,2.975,-3.567
Tranceway,Machine Room,Chonky,2,mean,74.4,163.5,4.54,21.0,50,1.487,-1.784
Tranceway,Machine Room,Chonky,3,mean,49.6,109.0,3.03,14.0,50,0.992,-1.189
Tranceway,Machine Room,Chonky,4,mean,37.2,81.8,2.27,10.5,50,0.744,-0.892
Tranceway,Machine Room,Chonky,1,cheapest,143.8,195.2,8.94,36.3,50,2.876,-1.028
Tranceway,Machine Room,Chonky,2,cheapest,71.9,97.6,4.47,18.1,50,1.438,-0.514
Tranceway,Machine Room,Chonky,3,cheapest,47.9,65.1,2.98,12.1,50,0.959,-0.343
Tranceway,Machine Room,Chonky,4,cheapest,36.0,48.8,2.23,9.1,50,0.719,-0.257
Tranceway,Machine Room,Cruz,1,mean,200.8,327.1,9.75,57.8,50,4.015,-2.526
Tranceway,Machine Room,Cruz,2,mean,100.4,163.5,4.87,28.9,50,2.008,-1.263
Tranceway,Machine Room,Cruz,3,mean,66.9,109.0,3.25,19.3,50,1.338,-0.842
Tranceway,Machine Room,Cruz,4,mean,50.2,81.8,2.44,14.4,50,1.004,-0.632
Tranceway,Machine Room,Cruz,1,cheapest,188.5,195.2,9.45,47.4,50,3.770,-0.134
Tranceway,Machine Room,Cruz,2,cheapest,94.2,97.6,4.73,23.7,50,1.885,-0.067
Tranceway,Machine Room,Cruz,3,cheapest,62.8,65.1,3.15,15.8,50,1.257,-0.045
Tranceway,Machine Room,Cruz,4,cheapest,47.1,48.8,2.36,11.9,50,0.942,-0.034
Tranceway,Machine Room,Howler,1,mean,385.6,327.1,9.20,105.8,125,3.085,0.468
Tranceway,Machine Room,Howler,2,mean,192.8,163.5,4.60,52.9,125,1.542,0.234
Tranceway,Machine Room,Howler,3,mean,128.5,109.0,3.07,35.3,125,1.028,0.156
Tranceway,Machine Room,Howler,4,mean,96.4,81.8,2.30,26.5,125,0.771,0.117
Tranceway,Machine Room,Howler,1,cheapest,370.1,195.2,8.98,92.8,125,2.961,1.399
Tranceway,Machine Room,Howler,2,cheapest,185.0,97.6,4.49,46.4,125,1.480,0.699
Tranceway,Machine Room,Howler,3,cheapest,123.4,65.1,2.99,30.9,125,0.987,0.466
Tranceway,Machine Room,Howler,4,cheapest,92.5,48.8,2.24,23.2,125,0.740,0.350
Tranceway,Machine Room,Sandwave,1,mean,152.8,327.1,10.04,46.9,75,2.038,-2.323
Tranceway,Machine Room,Sandwave,2,mean,76.4,163.5,5.02,23.4,75,1.019,-1.162
Tranceway,Machine Room,Sandwave,3,mean,50.9,109.0,3.35,15.6,75,0.679,-0.774
Tranceway,Machine Room,Sandwave,4,mean,38.2,81.8,2.51,11.7,75,0.509,-0.581
Tranceway,Machine Room,Sandwave,1,cheapest,130.0,195.2,9.32,32.8,75,1.733,-0.869
Tranceway,Machine Room,Sandwave,2,cheapest,65.0,97.6,4.66,16.4,75,0.867,-0.435
Tranceway,Machine Room,Sandwave,3,cheapest,43.3,65.1,3.11,10.9,75,0.578,-0.290
Tranceway,Machine Room,Sandwave,4,cheapest,32.5,48.8,2.33,8.2,75,0.433,-0.217
Tranceway,Machine Room,Squiggle,1,mean,119.1,327.1,9.83,36.3,50,2.381,-4.161
Tranceway,Machine Room,Squiggle,2,mean,59.5,163.5,4.91,18.2,50,1.191,-2.080
Tranceway,Machine Room,Squiggle,3,mean,39.7,109.0,3.28,12.1,50,0.794,-1.387
Tranceway,Machine Room,Squiggle,4,mean,29.8,81.8,2.46,9.1,50,0.595,-1.040
Tranceway,Machine Room,Squiggle,1,cheapest,101.0,195.2,9.34,25.6,50,2.021,-1.883
Tranceway,Machine Room,Squiggle,2,cheapest,50.5,97.6,4.67,12.8,50,1.010,-0.942
Tranceway,Machine Room,Squiggle,3,cheapest,33.7,65.1,3.11,8.5,50,0.674,-0.628
Tranceway,Machine Room,Squiggle,4,cheapest,25.3,48.8,2.33,6.4,50,0.505,-0.471
Tranceway,Machine Room,Swoop,1,mean,235.3,327.1,10.70,69.3,175,1.345,-0.524
Tranceway,Machine Room,Swoop,2,mean,117.7,163.5,5.35,34.6,175,0.672,-0.262
Tranceway,Machine Room,Swoop,3,mean,78.4,109.0,3.57,23.1,175,0.448,-0.175
Tranceway,Machine Room,Swoop,4,mean,58.8,81.8,2.67,17.3,175,0.336,-0.131
Tranceway,Machine Room,Swoop,1,cheapest,216.1,195.2,10.19,54.3,175,1.235,0.120
Tranceway,Machine Room,Swoop,2,cheapest,108.1,97.6,5.10,27.2,175,0.617,0.060
Tranceway,Machine Room,Swoop,3,cheapest,72.0,65.1,3.40,18.1,175,0.412,0.040
Tranceway,Machine Room,Swoop,4,cheapest,54.0,48.8,2.55,13.6,175,0.309,0.030
Tranceway,Machine Room,Tumble,1,mean,144.9,327.1,9.48,43.1,50,2.899,-3.643
Tranceway,Machine Room,Tumble,2,mean,72.5,163.5,4.74,21.6,50,1.449,-1.822
Tranceway,Machine Room,Tumble,3,mean,48.3,109.0,3.16,14.4,50,0.966,-1.214
Tranceway,Machine Room,Tumble,4,mean,36.2,81.8,2.37,10.8,50,0.725,-0.911
Tranceway,Machine Room,Tumble,1,cheapest,127.3,195.2,9.12,32.1,50,2.546,-1.358
Tranceway,Machine Room,Tumble,2,cheapest,63.7,97.6,4.56,16.1,50,1.273,-0.679
Tranceway,Machine Room,Tumble,3,cheapest,42.4,65.1,3.04,10.7,50,0.849,-0.453
Tranceway,Machine Room,Tumble,4,cheapest,31.8,48.8,2.28,8.0,50,0.637,-0.339
Tranceway,Machine Room,Zip,1,mean,249.8,327.1,9.20,70.0,100,2.498,-0.773
Tranceway,Machine Room,Zip,2,mean,124.9,163.5,4.60,35.0,100,1.249,-0.386
Tranceway,Machine Room,Zip,3,mean,83.3,109.0,3.07,23.3,100,0.833,-0.258
Tranceway,Machine Room,Zip,4,mean,62.5,81.8,2.30,17.5,100,0.625,-0.193
Tranceway,Machine Room,Zip,1,cheapest,236.0,195.2,8.97,59.3,100,2.360,0.408
Tranceway,Machine Room,Zip,2,cheapest,118.0,97.6,4.49,29.7,100,1.180,0.204
Tranceway,Machine Room,Zip,3,cheapest,78.7,65.1,2.99,19.8,100,0.787,0.136
Tranceway,Machine Room,Zip,4,cheapest,59.0,48.8,2.24,14.8,100,0.590,0.102
Tranceway,Midnight Junction,Chonky,1,mean,234.0,289.6,14.94,34.8,50,4.681,-1.110
Tranceway,Midnight Junction,Chonky,2,mean,117.0,144.8,7.47,17.4,50,2.340,-0.555
Tranceway,Midnight Junction,Chonky,3,mean,78.0,96.5,4.98,11.6,50,1.560,-0.370
Tranceway,Midnight Junction,Chonky,4,mean,58.5,72.4,3.74,8.7,50,1.170,-0.278
Tranceway,Midnight Junction,Chonky,1,cheapest,233.1,222.6,14.94,34.8,50,4.662,0.210
Tranceway,Midnight Junction,Chonky,2,cheapest,116.6,111.3,7.47,17.4,50,2.331,0.105
Tranceway,Midnight Junction,Chonky,3,cheapest,77.7,74.2,4.98,11.6,50,1.554,0.070
Tranceway,Midnight Junction,Chonky,4,cheapest,58.3,55.7,3.73,8.7,50,1.166,0.053
Tranceway,Midnight Junction,Cruz,1,mean,307.0,289.6,15.53,45.7,50,6.140,0.348
Tranceway,Midnight Junction,Cruz,2,mean,153.5,144.8,7.77,22.8,50,3.070,0.174
Tranceway,Midnight Junction,Cruz,3,mean,102.3,96.5,5.18,15.2,50,2.047,0.116
Tranceway,Midnight Junction,Cruz,4,mean,76.7,72.4,3.88,11.4,50,1.535,0.087
Tranceway,Midnight Junction,Cruz,1,cheapest,302.2,222.6,15.47,45.7,50,6.045,1.593
Tranceway,Midnight Junction,Cruz,2,cheapest,151.1,111.3,7.74,22.8,50,3.022,0.796
Tranceway,Midnight Junction,Cruz,3,cheapest,100.7,74.2,5.16,15.2,50,2.015,0.531
Tranceway,Midnight Junction,Cruz,4,cheapest,75.6,55.7,3.87,11.4,50,1.511,0.398
Tranceway,Midnight Junction,Howler,1,mean,617.7,289.6,15.06,90.5,125,4.942,2.625
Tranceway,Midnight Junction,Howler,2,mean,308.8,144.8,7.53,45.2,125,2.471,1.313
Tranceway,Midnight Junction,Howler,3,mean,205.9,96.5,5.02,30.2,125,1.647,0.875
Tranceway,Midnight Junction,Howler,4,mean,154.4,72.4,3.77,22.6,125,1.235,0.656
Tranceway,Midnight Junction,Howler,1,cheapest,611.8,222.6,15.00,90.5,125,4.894,3.114
Tranceway,Midnight Junction,Howler,2,cheapest,305.9,111.3,7.50,45.2,125,2.447,1.557
Tranceway,Midnight Junction,Howler,3,cheapest,203.9,74.2,5.00,30.2,125,1.631,1.038
Tranceway,Midnight Junction,Howler,4,cheapest,152.9,55.7,3.75,22.6,125,1.224,0.778
Tranceway,Midnight Junction,Sandwave,1,mean,224.5,289.6,15.91,34.8,75,2.993,-0.868
Tranceway,Midnight Junction,Sandwave,2,mean,112.2,144.8,7.95,17.4,75,1.496,-0.434
Tranceway,Midnight Junction,Sandwave,3,mean,74.8,96.5,5.30,11.6,75,0.998,-0.289
Tranceway,Midnight Junction,Sandwave,4,mean,56.1,72.4,3.98,8.7,75,0.748,-0.217
Tranceway,Midnight Junction,Sandwave,1,cheapest,210.0,222.6,15.46,33.0,75,2.800,-0.168
Tranceway,Midnight Junction,Sandwave,2,cheapest,105.0,111.3,7.73,16.5,75,1.400,-0.084
Tranceway,Midnight Junction,Sandwave,3,cheapest,70.0,74.2,5.15,11.0,75,0.933,-0.056
Tranceway,Midnight Junction,Sandwave,4,cheapest,52.5,55.7,3.87,8.2,75,0.700,-0.042
Tranceway,Midnight Junction,Squiggle,1,mean,171.9,289.6,15.65,26.8,50,3.438,-2.354
Tranceway,Midnight Junction,Squiggle,2,mean,85.9,144.8,7.83,13.4,50,1.719,-1.177
Tranceway,Midnight Junction,Squiggle,3,mean,57.3,96.5,5.22,8.9,50,1.146,-0.785
Tranceway,Midnight Junction,Squiggle,4,mean,43.0,72.4,3.91,6.7,50,0.859,-0.588
Tranceway,Midnight Junction,Squiggle,1,cheapest,161.1,222.6,15.41,25.6,50,3.222,-1.230
Tranceway,Midnight Junction,Squiggle,2,cheapest,80.6,111.3,7.70,12.8,50,1.611,-0.615
Tranceway,Midnight Junction,Squiggle,3,cheapest,53.7,74.2,5.14,8.5,50,1.074,-0.410
Tranceway,Midnight Junction,Squiggle,4,cheapest,40.3,55.7,3.85,6.4,50,0.806,-0.307
Tranceway,Midnight Junction,Swoop,1,mean,346.9,289.6,16.38,52.1,175,1.982,0.328
Tranceway,Midnight Junction,Swoop,2,mean,173.5,144.8,8.19,26.0,175,0.991,0.164
Tranceway,Midnight Junction,Swoop,3,mean,115.6,96.5,5.46,17.4,175,0.661,0.109
Tranceway,Midnight Junction,Swoop,4,mean,86.7,72.4,4.10,13.0,175,0.496,0.082
Tranceway,Midnight Junction,Swoop,1,cheapest,338.8,222.6,16.25,51.9,175,1.936,0.664
Tranceway,Midnight Junction,Swoop,2,cheapest,169.4,111.3,8.12,25.9,175,0.968,0.332
Tranceway,Midnight Junction,Swoop,3,cheapest,112.9,74.2,5.42,17.3,175,0.645,0.221
Tranceway,Midnight Junction,Swoop,4,cheapest,84.7,55.7,4.06,13.0,175,0.484,0.166
Tranceway,Midnight Junction,Tumble,1,mean,216.3,289.6,15.33,33.3,50,4.326,-1.465
Tranceway,Midnight Junction,Tumble,2,mean,108.2,144.8,7.67,16.6,50,2.163,-0.732
Tranceway,Midnight Junction,Tumble,3,mean,72.1,96.5,5.11,11.1,50,1.442,-0.488
Tranceway,Midnight Junction,Tumble,4,mean,54.1,72.4,3.83,8.3,50,1.082,-0.366
Tranceway,Midnight Junction,Tumble,1,cheapest,206.2,222.6,15.17,32.1,50,4.123,-0.329
Tranceway,Midnight Junction,Tumble,2,cheapest,103.1,111.3,7.59,16.0,50,2.062,-0.164
Tranceway,Midnight Junction,Tumble,3,cheapest,68.7,74.2,5.06,10.7,50,1.374,-0.110
Tranceway,Midnight Junction,Tumble,4,cheapest,51.5,55.7,3.79,8.0,50,1.031,-0.082
Tranceway,Midnight Junction,Zip,1,mean,394.2,289.6,15.06,58.3,100,3.942,1.046
Tranceway,Midnight Junction,Zip,2,mean,197.1,144.8,7.53,29.2,100,1.971,0.523
Tranceway,Midnight Junction,Zip,3,mean,131.4,96.5,5.02,19.4,100,1.314,0.349
Tranceway,Midnight Junction,Zip,4,mean,98.5,72.4,3.76,14.6,100,0.985,0.262
Tranceway,Midnight Junction,Zip,1,cheapest,388.0,222.6,15.00,58.0,100,3.880,1.654
Tranceway,Midnight Junction,Zip,2,cheapest,194.0,111.3,7.50,29.0,100,1.940,0.827
Tranceway,Midnight Junction,Zip,3,cheapest,129.3,74.2,5.00,19.3,100,1.293,0.551
Tranceway,Midnight Junction,Zip,4,cheapest,97.0,55.7,3.75,14.5,100,0.970,0.413
Hypnagogic Array,Silhouette Ballroom,Chonky,1,mean,208.7,311.2,13.24,36.6,50,4.174,-2.049
Hypnagogic Array,Silhouette Ballroom,Chonky,2,mean,104.4,155.6,6.62,18.3,50,2.087,-1.024
Hypnagogic Array,Silhouette Ballroom,Chonky,3,mean,69.6,103.7,4.41,12.2,50,1.391,-0.683
Hypnagogic Array,Silhouette Ballroom,Chonky,4,mean,52.2,77.8,3.31,9.2,50,1.044,-0.512
Hypnagogic Array,Silhouette Ballroom,Chonky,1,cheapest,204.6,214.6,13.14,34.6,50,4.093,-0.199
Hypnagogic Array,Silhouette Ballroom,Chonky,2,cheapest,102.3,107.3,6.57,17.3,50,2.046,-0.100
Hypnagogic Array,Silhouette Ballroom,Chonky,3,cheapest,68.2,71.5,4.38,11.5,50,1.364,-0.066
Hypnagogic Array,Silhouette Ballroom,Chonky,4,cheapest,51.2,53.7,3.29,8.6,50,1.023,-0.050
Hypnagogic Array,Silhouette Ballroom,Cruz,1,mean,280.2,311.2,14.01,50.3,50,5.604,-0.619
Hypnagogic Array,Silhouette Ballroom,Cruz,2,mean,140.1,155.6,7.00,25.2,50,2.802,-0.309
Hypnagogic Array,Silhouette Ballroom,Cruz,3,mean,93.4,103.7,4.67,16.8,50,1.868,-0.206
Hypnagogic Array,Silhouette Ballroom,Cruz,4,mean,70.1,77.8,3.50,12.6,50,1.401,-0.155
Hypnagogic Array,Silhouette Ballroom,Cruz,1,cheapest,270.4,214.6,13.81,45.8,50,5.407,1.115
Hypnagogic Array,Silhouette Ballroom,Cruz,2,cheapest,135.2,107.3,6.90,22.9,50,2.704,0.558
Hypnagogic Array,Silhouette Ballroom,Cruz,3,cheapest,90.1,71.5,4.60,15.3,50,1.802,0.372
Hypnagogic Array,Silhouette Ballroom,Cruz,4,cheapest,67.6,53.7,3.45,11.5,50,1.352,0.279
Hypnagogic Array,Silhouette Ballroom,Howler,1,mean,552.3,311.2,13.39,96.4,125,4.418,1.929
Hypnagogic Array,Silhouette Ballroom,Howler,2,mean,276.1,155.6,6.69,48.2,125,2.209,0.964
Hypnagogic Array,Silhouette Ballroom,Howler,3,mean,184.1,103.7,4.46,32.1,125,1.473,0.643
Hypnagogic Array,Silhouette Ballroom,Howler,4,mean,138.1,77.8,3.35,24.1,125,1.105,0.482
Hypnagogic Array,Silhouette Ballroom,Howler,1,cheapest,540.2,214.6,13.23,90.9,125,4.321,2.604
Hypnagogic Array,Silhouette Ballroom,Howler,2,cheapest,270.1,107.3,6.61,45.4,125,2.161,1.302
Hypnagogic Array,Silhouette Ballroom,Howler,3,cheapest,180.1,71.5,4.41,30.3,125,1.440,0.868
Hypnagogic Array,Silhouette Ballroom,Howler,4,cheapest,135.0,53.7,3.31,22.7,125,1.080,0.651
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,mean,211.8,311.2,14.53,42.4,75,2.823,-1.325
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,mean,105.9,155.6,7.26,21.2,75,1.412,-0.663
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,mean,70.6,103.7,4.84,14.1,75,0.941,-0.442
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,mean,52.9,77.8,3.63,10.6,75,0.706,-0.331
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,cheapest,190.6,214.6,13.85,33.2,75,2.542,-0.320
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,cheapest,95.3,107.3,6.92,16.6,75,1.271,-0.160
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,cheapest,63.5,71.5,4.62,11.1,75,0.847,-0.107
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,cheapest,47.7,53.7,3.46,8.3,75,0.635,-0.080
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,mean,162.6,311.2,14.22,32.7,50,3.253,-2.971
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,mean,81.3,155.6,7.11,16.4,50,1.626,-1.485
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,mean,54.2,103.7,4.74,10.9,50,1.084,-0.990
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,mean,40.7,77.8,3.55,8.2,50,0.813,-0.743
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,cheapest,146.3,214.6,13.74,25.5,50,2.926,-1.366
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,cheapest,73.2,107.3,6.87,12.8,50,1.463,-0.683
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,cheapest,48.8,71.5,4.58,8.5,50,0.975,-0.455
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,cheapest,36.6,53.7,3.44,6.4,50,0.732,-0.341
Hypnagogic Array,Silhouette Ballroom,Swoop,1,mean,324.7,311.2,15.12,59.5,175,1.855,0.077
Hypnagogic Array,Silhouette Ballroom,Swoop,2,mean,162.4,155.6,7.56,29.8,175,0.928,0.039
Hypnagogic Array,Silhouette Ballroom,Swoop,3,mean,108.2,103.7,5.04,19.8,175,0.618,0.026
Hypnagogic Array,Silhouette Ballroom,Swoop,4,mean,81.2,77.8,3.78,14.9,175,0.464,0.019
Hypnagogic Array,Silhouette Ballroom,Swoop,1,cheapest,309.2,214.6,14.76,52.5,175,1.767,0.541
Hypnagogic Array,Silhouette Ballroom,Swoop,2,cheapest,154.6,107.3,7.38,26.3,175,0.883,0.270
Hypnagogic Array,Silhouette Ballroom,Swoop,3,cheapest,103.1,71.5,4.92,17.5,175,0.589,0.180
Hypnagogic Array,Silhouette Ballroom,Swoop,4,cheapest,77.3,53.7,3.69,13.1,175,0.442,0.135
Hypnagogic Array,Silhouette Ballroom,Tumble,1,mean,200.3,311.2,13.75,38.5,50,4.006,-2.217
Hypnagogic Array,Silhouette Ballroom,Tumble,2,mean,100.1,155.6,6.88,19.3,50,2.003,-1.109
Hypnagogic Array,Silhouette Ballroom,Tumble,3,mean,66.8,103.7,4.58,12.8,50,1.335,-0.739
Hypnagogic Array,Silhouette Ballroom,Tumble,4,mean,50.1,77.8,3.44,9.6,50,1.001,-0.554
Hypnagogic Array,Silhouette Ballroom,Tumble,1,cheapest,185.4,214.6,13.45,32.0,50,3.707,-0.585
Hypnagogic Array,Silhouette Ballroom,Tumble,2,cheapest,92.7,107.3,6.73,16.0,50,1.854,-0.292
Hypnagogic Array,Silhouette Ballroom,Tumble,3,cheapest,61.8,71.5,4.48,10.7,50,1.236,-0.195
Hypnagogic Array,Silhouette Ballroom,Tumble,4,cheapest,46.3,53.7,3.36,8.0,50,0.927,-0.146
Hypnagogic Array,Silhouette Ballroom,Zip,1,mean,354.4,311.2,13.39,63.1,100,3.544,0.432
Hypnagogic Array,Silhouette Ballroom,Zip,2,mean,177.2,155.6,6.69,31.5,100,1.772,0.216
Hypnagogic Array,Silhouette Ballroom,Zip,3,mean,118.1,103.7,4.46,21.0,100,1.181,0.144
Hypnagogic Array,Silhouette Ballroom,Zip,4,mean,88.6,77.8,3.35,15.8,100,0.886,0.108
Hypnagogic Array,Silhouette Ballroom,Zip,1,cheapest,343.3,214.6,13.23,58.1,100,3.433,1.287
Hypnagogic Array,Silhouette Ballroom,Zip,2,cheapest,171.6,107.3,6.61,29.0,100,1.716,0.643
Hypnagogic Array,Silhouette Ballroom,Zip,3,cheapest,114.4,71.5,4.41,19.4,100,1.144,0.429
Hypnagogic Array,Silhouette Ballroom,Zip,4,cheapest,85.8,53.7,3.31,14.5,100,0.858,0.322
Hypnagogic Array,Parallax Garden,Chonky,1,mean,424.8,582.7,26.89,37.9,50,8.496,-3.158
Hypnagogic Array,Parallax Garden,Chonky,2,mean,212.4,291.4,13.44,19.0,50,4.248,-1.579
Hypnagogic Array,Parallax Garden,Chonky,3,mean,141.6,194.2,8.96,12.6,50,2.832,-1.053
Hypnagogic Array,Parallax Garden,Chonky,4,mean,106.2,145.7,6.72,9.5,50,2.124,-0.790
Hypnagogic Array,Parallax Garden,Chonky,1,cheapest,415.2,325.8,26.61,36.0,50,8.305,1.789
Hypnagogic Array,Parallax Garden,Chonky,2,cheapest,207.6,162.9,13.31,18.0,50,4.152,0.894
Hypnagogic Array,Parallax Garden,Chonky,3,cheapest,138.4,108.6,8.87,12.0,50,2.768,0.596
Hypnagogic Array,Parallax Garden,Chonky,4,cheapest,103.8,81.5,6.65,9.0,50,2.076,0.447
Hypnagogic Array,Parallax Garden,Cruz,1,mean,570.5,582.7,28.60,52.8,50,11.410,-0.244
Hypnagogic Array,Parallax Garden,Cruz,2,mean,285.3,291.4,14.30,26.4,50,5.705,-0.122
Hypnagogic Array,Parallax Garden,Cruz,3,mean,190.2,194.2,9.53,17.6,50,3.803,-0.081
Hypnagogic Array,Parallax Garden,Cruz,4,mean,142.6,145.7,7.15,13.2,50,2.853,-0.061
Hypnagogic Array,Parallax Garden,Cruz,1,cheapest,546.1,325.8,28.04,47.5,50,10.922,4.406
Hypnagogic Array,Parallax Garden,Cruz,2,cheapest,273.0,162.9,14.02,23.7,50,5.461,2.203
Hypnagogic Array,Parallax Garden,Cruz,3,cheapest,182.0,108.6,9.35,15.8,50,3.641,1.469
Hypnagogic Array,Parallax Garden,Cruz,4,cheapest,136.5,81.5,7.01,11.9,50,2.730,1.101
Hypnagogic Array,Parallax Garden,Howler,1,mean,1118.5,582.7,27.15,99.6,125,8.948,4.286
Hypnagogic Array,Parallax Garden,Howler,2,mean,559.2,291.4,13.58,49.8,125,4.474,2.143
Hypnagogic Array,Parallax Garden,Howler,3,mean,372.8,194.2,9.05,33.2,125,2.983,1.429
Hypnagogic Array,Parallax Garden,Howler,4,mean,279.6,145.7,6.79,24.9,125,2.237,1.071
Hypnagogic Array,Parallax Garden,Howler,1,cheapest,1088.0,325.8,26.72,93.1,125,8.704,6.097
Hypnagogic Array,Parallax Garden,Howler,2,cheapest,544.0,162.9,13.36,46.5,125,4.352,3.049
Hypnagogic Array,Parallax Garden,Howler,3,cheapest,362.7,108.6,8.91,31.0,125,2.901,2.032
Hypnagogic Array,Parallax Garden,Howler,4,cheapest,272.0,81.5,6.68,23.3,125,2.176,1.524
Hypnagogic Array,Parallax Garden,Sandwave,1,mean,420.5,582.7,29.26,45.5,75,5.607,-2.163
Hypnagogic Array,Parallax Garden,Sandwave,2,mean,210.3,291.4,14.63,22.7,75,2.803,-1.081
Hypnagogic Array,Parallax Garden,Sandwave,3,mean,140.2,194.2,9.75,15.2,75,1.869,-0.721
Hypnagogic Array,Parallax Garden,Sandwave,4,mean,105.1,145.7,7.31,11.4,75,1.402,-0.541
Hypnagogic Array,Parallax Garden,Sandwave,1,cheapest,371.9,325.8,27.71,32.3,75,4.958,0.614
Hypnagogic Array,Parallax Garden,Sandwave,2,cheapest,185.9,162.9,13.86,16.2,75,2.479,0.307
Hypnagogic Array,Parallax Garden,Sandwave,3,cheapest,124.0,108.6,9.24,10.8,75,1.653,0.205
Hypnagogic Array,Parallax Garden,Sandwave,4,cheapest,93.0,81.5,6.93,8.1,75,1.240,0.154
Hypnagogic Array,Parallax Garden,Squiggle,1,mean,323.3,582.7,28.79,35.2,50,6.466,-5.189
Hypnagogic Array,Parallax Garden,Squiggle,2,mean,161.6,291.4,14.39,17.6,50,3.233,-2.595
Hypnagogic Array,Parallax Garden,Squiggle,3,mean,107.8,194.2,9.60,11.7,50,2.155,-1.730
Hypnagogic Array,Parallax Garden,Squiggle,4,mean,80.8,145.7,7.20,8.8,50,1.616,-1.297
Hypnagogic Array,Parallax Garden,Squiggle,1,cheapest,285.5,325.8,27.74,25.0,50,5.711,-0.805
Hypnagogic Array,Parallax Garden,Squiggle,2,cheapest,142.8,162.9,13.87,12.5,50,2.855,-0.403
Hypnagogic Array,Parallax Garden,Squiggle,3,cheapest,95.2,108.6,9.25,8.3,50,1.904,-0.268
Hypnagogic Array,Parallax Garden,Squiggle,4,cheapest,71.4,81.5,6.93,6.3,50,1.428,-0.201
Hypnagogic Array,Parallax Garden,Swoop,1,mean,664.3,582.7,31.08,63.3,175,3.796,0.466
Hypnagogic Array,Parallax Garden,Swoop,2,mean,332.2,291.4,15.54,31.6,175,1.898,0.233
Hypnagogic Array,Parallax Garden,Swoop,3,mean,221.4,194.2,10.36,21.1,175,1.265,0.155
Hypnagogic Array,Parallax Garden,Swoop,4,mean,166.1,145.7,7.77,15.8,175,0.949,0.117
Hypnagogic Array,Parallax Garden,Swoop,1,cheapest,625.6,325.8,30.11,54.7,175,3.575,1.713
Hypnagogic Array,Parallax Garden,Swoop,2,cheapest,312.8,162.9,15.05,27.4,175,1.787,0.856
Hypnagogic Array,Parallax Garden,Swoop,3,cheapest,208.5,108.6,10.04,18.2,175,1.192,0.571
Hypnagogic Array,Parallax Garden,Swoop,4,cheapest,156.4,81.5,7.53,13.7,175,0.894,0.428
Hypnagogic Array,Parallax Garden,Tumble,1,mean,400.0,582.7,27.86,40.9,50,7.999,-3.656
Hypnagogic Array,Parallax Garden,Tumble,2,mean,200.0,291.4,13.93,20.5,50,4.000,-1.828
Hypnagogic Array,Parallax Garden,Tumble,3,mean,133.3,194.2,9.29,13.6,50,2.666,-1.219
Hypnagogic Array,Parallax Garden,Tumble,4,mean,100.0,145.7,6.96,10.2,50,2.000,-0.914
Hypnagogic Array,Parallax Garden,Tumble,1,cheapest,363.9,325.8,27.12,31.6,50,7.279,0.763
Hypnagogic Array,Parallax Garden,Tumble,2,cheapest,182.0,162.9,13.56,15.8,50,3.639,0.381
Hypnagogic Array,Parallax Garden,Tumble,3,cheapest,121.3,108.6,9.04,10.5,50,2.426,0.254
Hypnagogic Array,Parallax Garden,Tumble,4,cheapest,91.0,81.5,6.78,7.9,50,1.820,0.191
Hypnagogic Array,Parallax Garden,Zip,1,mean,716.1,582.7,27.15,65.5,100,7.161,1.333
Hypnagogic Array,Parallax Garden,Zip,2,mean,358.0,291.4,13.57,32.8,100,3.580,0.667
Hypnagogic Array,Parallax Garden,Zip,3,mean,238.7,194.2,9.05,21.8,100,2.387,0.444
Hypnagogic Array,Parallax Garden,Zip,4,mean,179.0,145.7,6.79,16.4,100,1.790,0.333
Hypnagogic Array,Parallax Garden,Zip,1,cheapest,688.6,325.8,26.71,59.2,100,6.886,3.628
Hypnagogic Array,Parallax Garden,Zip,2,cheapest,344.3,162.9,13.36,29.6,100,3.443,1.814
Hypnagogic Array,Parallax Garden,Zip,3,cheapest,229.5,108.6,8.90,19.7,100,2.295,1.209
Hypnagogic Array,Parallax Garden,Zip,4,cheapest,172.2,81.5,6.68,14.8,100,1.722,0.907
Reverie Cluster,Funhouse Stumble,Chonky,1,mean,277.4,515.1,17.46,36.5,50,5.547,-4.754
Reverie Cluster,Funhouse Stumble,Chonky,2,mean,138.7,257.5,8.73,18.3,50,2.774,-2.377
Reverie Cluster,Funhouse Stumble,Chonky,3,mean,92.5,171.7,5.82,12.2,50,1.849,-1.585
Reverie Cluster,Funhouse Stumble,Chonky,4,mean,69.3,128.8,4.36,9.1,50,1.387,-1.188
Reverie Cluster,Funhouse Stumble,Chonky,1,cheapest,277.0,466.4,17.46,35.4,50,5.539,-3.789
Reverie Cluster,Funhouse Stumble,Chonky,2,cheapest,138.5,233.2,8.73,17.7,50,2.770,-1.894
Reverie Cluster,Funhouse Stumble,Chonky,3,cheapest,92.3,155.5,5.82,11.8,50,1.846,-1.263
Reverie Cluster,Funhouse Stumble,Chonky,4,cheapest,69.2,116.6,4.36,8.8,50,1.385,-0.947
Reverie Cluster,Funhouse Stumble,Cruz,1,mean,373.6,515.1,18.43,49.9,50,7.472,-2.829
Reverie Cluster,Funhouse Stumble,Cruz,2,mean,186.8,257.5,9.22,25.0,50,3.736,-1.414
Reverie Cluster,Funhouse Stumble,Cruz,3,mean,124.5,171.7,6.14,16.6,50,2.491,-0.943
Reverie Cluster,Funhouse Stumble,Cruz,4,mean,93.4,128.8,4.61,12.5,50,1.868,-0.707
Reverie Cluster,Funhouse Stumble,Cruz,1,cheapest,370.1,466.4,18.39,47.1,50,7.402,-1.926
Reverie Cluster,Funhouse Stumble,Cruz,2,cheapest,185.0,233.2,9.20,23.6,50,3.701,-0.963
Reverie Cluster,Funhouse Stumble,Cruz,3,cheapest,123.4,155.5,6.13,15.7,50,2.467,-0.642
Reverie Cluster,Funhouse Stumble,Cruz,4,cheapest,92.5,116.6,4.60,11.8,50,1.850,-0.482
Reverie Cluster,Funhouse Stumble,Howler,1,mean,735.2,515.1,17.71,95.8,125,5.882,1.761
Reverie Cluster,Funhouse Stumble,Howler,2,mean,367.6,257.5,8.85,47.9,125,2.941,0.881
Reverie Cluster,Funhouse Stumble,Howler,3,mean,245.1,171.7,5.90,31.9,125,1.961,0.587
Reverie Cluster,Funhouse Stumble,Howler,4,mean,183.8,128.8,4.43,24.0,125,1.470,0.440
Reverie Cluster,Funhouse Stumble,Howler,1,cheapest,730.8,466.4,17.66,92.4,125,5.847,2.115
Reverie Cluster,Funhouse Stumble,Howler,2,cheapest,365.4,233.2,8.83,46.2,125,2.923,1.058
Reverie Cluster,Funhouse Stumble,Howler,3,cheapest,243.6,155.5,5.89,30.8,125,1.949,0.705
Reverie Cluster,Funhouse Stumble,Howler,4,cheapest,182.7,116.6,4.42,23.1,125,1.462,0.529
Reverie Cluster,Funhouse Stumble,Sandwave,1,mean,293.0,515.1,19.47,41.7,75,3.907,-2.961
Reverie Cluster,Funhouse Stumble,Sandwave,2,mean,146.5,257.5,9.74,20.9,75,1.953,-1.480
Reverie Cluster,Funhouse Stumble,Sandwave,3,mean,97.7,171.7,6.49,13.9,75,1.302,-0.987
Reverie Cluster,Funhouse Stumble,Sandwave,4,mean,73.2,128.8,4.87,10.4,75,0.977,-0.740
Reverie Cluster,Funhouse Stumble,Sandwave,1,cheapest,279.0,466.4,18.97,35.6,75,3.721,-2.498
Reverie Cluster,Funhouse Stumble,Sandwave,2,cheapest,139.5,233.2,9.49,17.8,75,1.860,-1.249
Reverie Cluster,Funhouse Stumble,Sandwave,3,cheapest,93.0,155.5,6.32,11.9,75,1.240,-0.833
Reverie Cluster,Funhouse Stumble,Sandwave,4,cheapest,69.8,116.6,4.74,8.9,75,0.930,-0.625
Reverie Cluster,Funhouse Stumble,Squiggle,1,mean,224.5,515.1,18.81,32.0,50,4.490,-5.811
Reverie Cluster,Funhouse Stumble,Squiggle,2,mean,112.2,257.5,9.41,16.0,50,2.245,-2.906
Reverie Cluster,Funhouse Stumble,Squiggle,3,mean,74.8,171.7,6.27,10.7,50,1.497,-1.937
Reverie Cluster,Funhouse Stumble,Squiggle,4,mean,56.1,128.8,4.70,8.0,50,1.122,-1.453
Reverie Cluster,Funhouse Stumble,Squiggle,1,cheapest,214.7,466.4,18.51,27.6,50,4.294,-5.034
Reverie Cluster,Funhouse Stumble,Squiggle,2,cheapest,107.3,233.2,9.25,13.8,50,2.147,-2.517
Reverie Cluster,Funhouse Stumble,Squiggle,3,cheapest,71.6,155.5,6.17,9.2,50,1.431,-1.678
Reverie Cluster,Funhouse Stumble,Squiggle,4,cheapest,53.7,116.6,4.63,6.9,50,1.073,-1.259
Reverie Cluster,Funhouse Stumble,Swoop,1,mean,432.5,515.1,19.83,58.7,175,2.471,-0.472
Reverie Cluster,Funhouse Stumble,Swoop,2,mean,216.2,257.5,9.92,29.3,175,1.236,-0.236
Reverie Cluster,Funhouse Stumble,Swoop,3,mean,144.2,171.7,6.61,19.6,175,0.824,-0.157
Reverie Cluster,Funhouse Stumble,Swoop,4,mean,108.1,128.8,4.96,14.7,175,0.618,-0.118
Reverie Cluster,Funhouse Stumble,Swoop,1,cheapest,425.9,466.4,19.73,54.2,175,2.434,-0.232
Reverie Cluster,Funhouse Stumble,Swoop,2,cheapest,212.9,233.2,9.86,27.1,175,1.217,-0.116
Reverie Cluster,Funhouse Stumble,Swoop,3,cheapest,142.0,155.5,6.58,18.1,175,0.811,-0.077
Reverie Cluster,Funhouse Stumble,Swoop,4,cheapest,106.5,116.6,4.93,13.6,175,0.608,-0.058
Reverie Cluster,Funhouse Stumble,Tumble,1,mean,275.1,515.1,18.25,38.5,50,5.502,-4.799
Reverie Cluster,Funhouse Stumble,Tumble,2,mean,137.5,257.5,9.13,19.2,50,2.751,-2.400
Reverie Cluster,Funhouse Stumble,Tumble,3,mean,91.7,171.7,6.08,12.8,50,1.834,-1.600
Reverie Cluster,Funhouse Stumble,Tumble,4,mean,68.8,128.8,4.56,9.6,50,1.375,-1.200
Reverie Cluster,Funhouse Stumble,Tumble,1,cheapest,266.7,466.4,18.09,34.1,50,5.335,-3.993
Reverie Cluster,Funhouse Stumble,Tumble,2,cheapest,133.4,233.2,9.04,17.0,50,2.667,-1.997
Reverie Cluster,Funhouse Stumble,Tumble,3,cheapest,88.9,155.5,6.03,11.4,50,1.778,-1.331
Reverie Cluster,Funhouse Stumble,Tumble,4,cheapest,66.7,116.6,4.52,8.5,50,1.334,-0.998
Reverie Cluster,Funhouse Stumble,Zip,1,mean,474.7,515.1,17.70,62.8,100,4.747,-0.403
Reverie Cluster,Funhouse Stumble,Zip,2,mean,237.4,257.5,8.85,31.4,100,2.374,-0.202
Reverie Cluster,Funhouse Stumble,Zip,3,mean,158.2,171.7,5.90,20.9,100,1.582,-0.134
Reverie Cluster,Funhouse Stumble,Zip,4,mean,118.7,128.8,4.43,15.7,100,1.187,-0.101
Reverie Cluster,Funhouse Stumble,Zip,1,cheapest,470.1,466.4,17.66,59.6,100,4.701,0.037
Reverie Cluster,Funhouse Stumble,Zip,2,cheapest,235.0,233.2,8.83,29.8,100,2.350,0.018
Reverie Cluster,Funhouse Stumble,Zip,3,cheapest,156.7,155.5,5.89,19.9,100,1.567,0.012
Reverie Cluster,Funhouse Stumble,Zip,4,cheapest,117.5,116.6,4.41,14.9,100,1.175,0.009
Reverie Cluster,Opalite,Chonky,1,mean,273.3,387.7,17.33,40.6,50,5.467,-2.287
Reverie Cluster,Opalite,Chonky,2,mean,136.7,193.8,8.67,20.3,50,2.733,-1.144
Reverie Cluster,Opalite,Chonky,3,mean,91.1,129.2,5.78,13.5,50,1.822,-0.762
Reverie Cluster,Opalite,Chonky,4,mean,68.3,96.9,4.33,10.2,50,1.367,-0.572
Reverie Cluster,Opalite,Chonky,1,cheapest,257.9,97.6,16.84,32.3,50,5.157,3.205
Reverie Cluster,Opalite,Chonky,2,cheapest,128.9,48.8,8.42,16.2,50,2.579,1.603
Reverie Cluster,Opalite,Chonky,3,cheapest,86.0,32.5,5.61,10.8,50,1.719,1.068
Reverie Cluster,Opalite,Chonky,4,cheapest,64.5,24.4,4.21,8.1,50,1.289,0.801
Reverie Cluster,Opalite,Cruz,1,mean,362.3,387.7,18.17,55.3,50,7.245,-0.509
Reverie Cluster,Opalite,Cruz,2,mean,181.1,193.8,9.08,27.7,50,3.623,-0.254
Reverie Cluster,Opalite,Cruz,3,mean,120.8,129.2,6.06,18.4,50,2.415,-0.170
Reverie Cluster,Opalite,Cruz,4,mean,90.6,96.9,4.54,13.8,50,1.811,-0.127
Reverie Cluster,Opalite,Cruz,1,cheapest,330.5,97.6,17.29,41.4,50,6.610,4.658
Reverie Cluster,Opalite,Cruz,2,cheapest,165.2,48.8,8.65,20.7,50,3.305,2.329
Reverie Cluster,Opalite,Cruz,3,cheapest,110.2,32.5,5.76,13.8,50,2.203,1.553
Reverie Cluster,Opalite,Cruz,4,cheapest,82.6,24.4,4.32,10.3,50,1.652,1.164
Reverie Cluster,Opalite,Howler,1,mean,720.8,387.7,17.50,102.7,125,5.767,2.665
Reverie Cluster,Opalite,Howler,2,mean,360.4,193.8,8.75,51.4,125,2.883,1.333
Reverie Cluster,Opalite,Howler,3,mean,240.3,129.2,5.83,34.2,125,1.922,0.888
Reverie Cluster,Opalite,Howler,4,mean,180.2,96.9,4.38,25.7,125,1.442,0.666
Reverie Cluster,Opalite,Howler,1,cheapest,680.6,97.6,16.87,85.1,125,5.445,4.664
Reverie Cluster,Opalite,Howler,2,cheapest,340.3,48.8,8.43,42.6,125,2.722,2.332
Reverie Cluster,Opalite,Howler,3,cheapest,226.9,32.5,5.62,28.4,125,1.815,1.555
Reverie Cluster,Opalite,Howler,4,cheapest,170.1,24.4,4.22,21.3,125,1.361,1.166
Reverie Cluster,Opalite,Sandwave,1,mean,270.7,387.7,18.78,44.2,75,3.609,-1.560
Reverie Cluster,Opalite,Sandwave,2,mean,135.3,193.8,9.39,22.1,75,1.805,-0.780
Reverie Cluster,Opalite,Sandwave,3,mean,90.2,129.2,6.26,14.7,75,1.203,-0.520
Reverie Cluster,Opalite,Sandwave,4,mean,67.7,96.9,4.70,11.1,75,0.902,-0.390
Reverie Cluster,Opalite,Sandwave,1,cheapest,221.6,97.6,17.15,27.8,75,2.954,1.653
Reverie Cluster,Opalite,Sandwave,2,cheapest,110.8,48.8,8.57,13.9,75,1.477,0.827
Reverie Cluster,Opalite,Sandwave,3,cheapest,73.9,32.5,5.72,9.3,75,0.985,0.551
Reverie Cluster,Opalite,Sandwave,4,cheapest,55.4,24.4,4.29,6.9,75,0.739,0.413
Reverie Cluster,Opalite,Squiggle,1,mean,208.7,387.7,18.50,34.2,50,4.174,-3.580
Reverie Cluster,Opalite,Squiggle,2,mean,104.3,193.8,9.25,17.1,50,2.087,-1.790
Reverie Cluster,Opalite,Squiggle,3,mean,69.6,129.2,6.17,11.4,50,1.391,-1.193
Reverie Cluster,Opalite,Squiggle,4,mean,52.2,96.9,4.63,8.5,50,1.043,-0.895
Reverie Cluster,Opalite,Squiggle,1,cheapest,168.3,97.6,17.18,21.1,50,3.367,1.415
Reverie Cluster,Opalite,Squiggle,2,cheapest,84.2,48.8,8.59,10.6,50,1.683,0.707
Reverie Cluster,Opalite,Squiggle,3,cheapest,56.1,32.5,5.73,7.0,50,1.122,0.472
Reverie Cluster,Opalite,Squiggle,4,cheapest,42.1,24.4,4.30,5.3,50,0.842,0.354
Reverie Cluster,Opalite,Swoop,1,mean,414.3,387.7,19.37,65.8,175,2.367,0.152
Reverie Cluster,Opalite,Swoop,2,mean,207.1,193.8,9.69,32.9,175,1.184,0.076
Reverie Cluster,Opalite,Swoop,3,mean,138.1,129.2,6.46,21.9,175,0.789,0.051
Reverie Cluster,Opalite,Swoop,4,mean,103.6,96.9,4.84,16.4,175,0.592,0.038
Reverie Cluster,Opalite,Swoop,1,cheapest,366.0,97.6,17.95,45.8,175,2.091,1.534
Reverie Cluster,Opalite,Swoop,2,cheapest,183.0,48.8,8.97,22.9,175,1.046,0.767
Reverie Cluster,Opalite,Swoop,3,cheapest,122.0,32.5,5.98,15.3,175,0.697,0.511
Reverie Cluster,Opalite,Swoop,4,cheapest,91.5,24.4,4.49,11.5,175,0.523,0.383
Reverie Cluster,Opalite,Tumble,1,mean,257.8,387.7,17.91,40.9,50,5.155,-2.599
Reverie Cluster,Opalite,Tumble,2,mean,128.9,193.8,8.95,20.5,50,2.578,-1.299
Reverie Cluster,Opalite,Tumble,3,mean,85.9,129.2,5.97,13.6,50,1.718,-0.866
Reverie Cluster,Opalite,Tumble,4,mean,64.4,96.9,4.48,10.2,50,1.289,-0.650
Reverie Cluster,Opalite,Tumble,1,cheapest,219.4,97.6,16.98,27.5,50,4.388,2.436
Reverie Cluster,Opalite,Tumble,2,cheapest,109.7,48.8,8.49,13.8,50,2.194,1.218
Reverie Cluster,Opalite,Tumble,3,cheapest,73.1,32.5,5.66,9.2,50,1.463,0.812
Reverie Cluster,Opalite,Tumble,4,cheapest,54.9,24.4,4.25,6.9,50,1.097,0.609
Reverie Cluster,Opalite,Zip,1,mean,461.6,387.7,17.50,67.6,100,4.616,0.740
Reverie Cluster,Opalite,Zip,2,mean,230.8,193.8,8.75,33.8,100,2.308,0.370
Reverie Cluster,Opalite,Zip,3,mean,153.9,129.2,5.83,22.5,100,1.539,0.247
Reverie Cluster,Opalite,Zip,4,mean,115.4,96.9,4.37,16.9,100,1.154,0.185
Reverie Cluster,Opalite,Zip,1,cheapest,427.9,97.6,16.87,53.6,100,4.279,3.303
Reverie Cluster,Opalite,Zip,2,cheapest,213.9,48.8,8.43,26.8,100,2.139,1.651
Reverie Cluster,Opalite,Zip,3,cheapest,142.6,32.5,5.62,17.9,100,1.426,1.101
Reverie Cluster,Opalite,Zip,4,cheapest,107.0,24.4,4.22,13.4,100,1.070,0.826
Fugue Frontier,Rooftop Hop,Chonky,1,mean,278.1,401.0,17.49,37.1,50,5.562,-2.459
Fugue Frontier,Rooftop Hop,Chonky,2,mean,139.1,200.5,8.75,18.6,50,2.781,-1.229
Fugue Frontier,Rooftop Hop,Chonky,3,mean,92.7,133.7,5.83,12.4,50,1.854,-0.820
Fugue Frontier,Rooftop Hop,Chonky,4,mean,69.5,100.3,4.37,9.3,50,1.391,-0.615
Fugue Frontier,Rooftop Hop,Chonky,1,cheapest,276.9,292.8,17.48,34.8,50,5.537,-0.319
Fugue Frontier,Rooftop Hop,Chonky,2,cheapest,138.4,146.4,8.74,17.4,50,2.769,-0.159
Fugue Frontier,Rooftop Hop,Chonky,3,cheapest,92.3,97.6,5.83,11.6,50,1.846,-0.106
Fugue Frontier,Rooftop Hop,Chonky,4,cheapest,69.2,73.2,4.37,8.7,50,1.384,-0.080
Fugue Frontier,Rooftop Hop,Cruz,1,mean,367.4,401.0,18.39,49.6,50,7.349,-0.672
Fugue Frontier,Rooftop Hop,Cruz,2,mean,183.7,200.5,9.19,24.8,50,3.674,-0.336
Fugue Frontier,Rooftop Hop,Cruz,3,mean,122.5,133.7,6.13,16.5,50,2.450,-0.224
Fugue Frontier,Rooftop Hop,Cruz,4,mean,91.9,100.3,4.60,12.4,50,1.837,-0.168
Fugue Frontier,Rooftop Hop,Cruz,1,cheapest,359.9,292.8,18.29,45.2,50,7.199,1.343
Fugue Frontier,Rooftop Hop,Cruz,2,cheapest,180.0,146.4,9.14,22.6,50,3.599,0.671
Fugue Frontier,Rooftop Hop,Cruz,3,cheapest,120.0,97.6,6.10,15.1,50,2.400,0.448
Fugue Frontier,Rooftop Hop,Cruz,4,cheapest,90.0,73.2,4.57,11.3,50,1.800,0.336
Fugue Frontier,Rooftop Hop,Howler,1,mean,727.4,401.0,17.64,95.4,125,5.819,2.611
Fugue Frontier,Rooftop Hop,Howler,2,mean,363.7,200.5,8.82,47.7,125,2.910,1.305
Fugue Frontier,Rooftop Hop,Howler,3,mean,242.5,133.7,5.88,31.8,125,1.940,0.870
Fugue Frontier,Rooftop Hop,Howler,4,mean,181.9,100.3,4.41,23.9,125,1.455,0.653
Fugue Frontier,Rooftop Hop,Howler,1,cheapest,718.1,292.8,17.54,90.0,125,5.745,3.403
Fugue Frontier,Rooftop Hop,Howler,2,cheapest,359.1,146.4,8.77,45.0,125,2.872,1.701
Fugue Frontier,Rooftop Hop,Howler,3,cheapest,239.4,97.6,5.85,30.0,125,1.915,1.134
Fugue Frontier,Rooftop Hop,Howler,4,cheapest,179.5,73.2,4.38,22.5,125,1.436,0.851
Fugue Frontier,Rooftop Hop,Sandwave,1,mean,269.1,401.0,18.77,41.6,75,3.588,-1.759
Fugue Frontier,Rooftop Hop,Sandwave,2,mean,134.6,200.5,9.39,20.8,75,1.794,-0.879
Fugue Frontier,Rooftop Hop,Sandwave,3,mean,89.7,133.7,6.26,13.9,75,1.196,-0.586
Fugue Frontier,Rooftop Hop,Sandwave,4,mean,67.3,100.3,4.69,10.4,75,0.897,-0.440
Fugue Frontier,Rooftop Hop,Sandwave,1,cheapest,246.3,292.8,18.08,31.0,75,3.284,-0.620
Fugue Frontier,Rooftop Hop,Sandwave,2,cheapest,123.1,146.4,9.04,15.5,75,1.642,-0.310
Fugue Frontier,Rooftop Hop,Sandwave,3,cheapest,82.1,97.6,6.03,10.3,75,1.095,-0.207
Fugue Frontier,Rooftop Hop,Sandwave,4,cheapest,61.6,73.2,4.52,7.8,75,0.821,-0.155
Fugue Frontier,Rooftop Hop,Squiggle,1,mean,208.0,401.0,18.57,32.1,50,4.160,-3.861
Fugue Frontier,Rooftop Hop,Squiggle,2,mean,104.0,200.5,9.29,16.0,50,2.080,-1.930
Fugue Frontier,Rooftop Hop,Squiggle,3,mean,69.3,133.7,6.19,10.7,50,1.387,-1.287
Fugue Frontier,Rooftop Hop,Squiggle,4,mean,52.0,100.3,4.64,8.0,50,1.040,-0.965
Fugue Frontier,Rooftop Hop,Squiggle,1,cheapest,190.1,292.8,18.11,24.0,50,3.802,-2.054
Fugue Frontier,Rooftop Hop,Squiggle,2,cheapest,95.0,146.4,9.05,12.0,50,1.901,-1.027
Fugue Frontier,Rooftop Hop,Squiggle,3,cheapest,63.4,97.6,6.04,8.0,50,1.267,-0.685
Fugue Frontier,Rooftop Hop,Squiggle,4,cheapest,47.5,73.2,4.53,6.0,50,0.950,-0.514
Fugue Frontier,Rooftop Hop,Swoop,1,mean,420.6,401.0,19.68,57.5,175,2.404,0.112
Fugue Frontier,Rooftop Hop,Swoop,2,mean,210.3,200.5,9.84,28.8,175,1.202,0.056
Fugue Frontier,Rooftop Hop,Swoop,3,mean,140.2,133.7,6.56,19.2,175,0.801,0.037
Fugue Frontier,Rooftop Hop,Swoop,4,mean,105.2,100.3,4.92,14.4,175,0.601,0.028
Fugue Frontier,Rooftop Hop,Swoop,1,cheapest,407.7,292.8,19.45,51.2,175,2.329,0.656
Fugue Frontier,Rooftop Hop,Swoop,2,cheapest,203.8,146.4,9.73,25.6,175,1.165,0.328
Fugue Frontier,Rooftop Hop,Swoop,3,cheapest,135.9,97.6,6.48,17.1,175,0.776,0.219
Fugue Frontier,Rooftop Hop,Swoop,4,cheapest,101.9,73.2,4.86,12.8,175,0.582,0.164
Fugue Frontier,Rooftop Hop,Tumble,1,mean,258.0,401.0,18.01,37.8,50,5.160,-2.861
Fugue Frontier,Rooftop Hop,Tumble,2,mean,129.0,200.5,9.01,18.9,50,2.580,-1.430
Fugue Frontier,Rooftop Hop,Tumble,3,mean,86.0,133.7,6.00,12.6,50,1.720,-0.954
Fugue Frontier,Rooftop Hop,Tumble,4,mean,64.5,100.3,4.50,9.5,50,1.290,-0.715
Fugue Frontier,Rooftop Hop,Tumble,1,cheapest,242.1,292.8,17.76,30.5,50,4.842,-1.014
Fugue Frontier,Rooftop Hop,Tumble,2,cheapest,121.0,146.4,8.88,15.2,50,2.421,-0.507
Fugue Frontier,Rooftop Hop,Tumble,3,cheapest,80.7,97.6,5.92,10.2,50,1.614,-0.338
Fugue Frontier,Rooftop Hop,Tumble,4,cheapest,60.5,73.2,4.44,7.6,50,1.210,-0.254
Fugue Frontier,Rooftop Hop,Zip,1,mean,465.6,401.0,17.63,61.9,100,4.656,0.646
Fugue Frontier,Rooftop Hop,Zip,2,mean,232.8,200.5,8.82,30.9,100,2.328,0.323
Fugue Frontier,Rooftop Hop,Zip,3,mean,155.2,133.7,5.88,20.6,100,1.552,0.215
Fugue Frontier,Rooftop Hop,Zip,4,mean,116.4,100.3,4.41,15.5,100,1.164,0.161
Fugue Frontier,Rooftop Hop,Zip,1,cheapest,455.9,292.8,17.53,57.2,100,4.559,1.631
Fugue Frontier,Rooftop Hop,Zip,2,cheapest,228.0,146.4,8.77,28.6,100,2.280,0.816
Fugue Frontier,Rooftop Hop,Zip,3,cheapest,152.0,97.6,5.84,19.1,100,1.520,0.544
Fugue Frontier,Rooftop Hop,Zip,4,cheapest,114.0,73.2,4.38,14.3,100,1.140,0.408
```

</details>
