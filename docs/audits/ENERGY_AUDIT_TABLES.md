# Energy Audit — Generated Tables

_Generated 2026-12-08 17:53 by Tools/Astral Planes/Report Motif Energy Budget (Assets/Editor/MotifEnergyReport.cs). Do not hand-edit; see docs/audits/ENERGY_AUDIT.md for the analysis._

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
| Chonky | 2 / 0.8 | +0.14 / −0.01 | +0.21 / −0.04 | +0.29 / −0.06 | +0.31 / −0.07 | +0.40 / −0.09 | +0.42 / −0.10 |
| Cruz | 3 / 0.0 | +0.11 / −0.04 | +0.12 / −0.13 | +0.13 / −0.22 | +0.13 / −0.24 | +0.15 / −0.34 | +0.15 / −0.37 |
| Howler | 3 / 0.0 | +0.11 / −0.04 | +0.12 / −0.13 | +0.13 / −0.22 | +0.13 / −0.24 | +0.15 / −0.34 | +0.15 / −0.37 |
| Sandwave | 1 / 0.0 | +0.05 / −0.10 | -0.05 / −0.30 | -0.15 / −0.50 | -0.18 / −0.55 | -0.29 / −0.78 | -0.33 / −0.85 |
| Squiggle | 1 / 0.0 | +0.05 / −0.10 | -0.05 / −0.30 | -0.15 / −0.50 | -0.18 / −0.55 | -0.29 / −0.78 | -0.33 / −0.85 |
| Swoop | 2 / 0.0 | +0.09 / −0.06 | +0.07 / −0.18 | +0.05 / −0.30 | +0.05 / −0.33 | +0.03 / −0.46 | +0.02 / −0.51 |
| Tumble | 1 / 0.0 | +0.05 / −0.10 | -0.05 / −0.30 | -0.15 / −0.50 | -0.18 / −0.55 | -0.29 / −0.78 | -0.33 / −0.85 |
| Zip | 2 / 0.0 | +0.09 / −0.06 | +0.07 / −0.18 | +0.05 / −0.30 | +0.05 / −0.33 | +0.03 / −0.46 | +0.02 / −0.51 |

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
| Simple Loops | Tutorial Motif | 2 | 4 | Lead 2/2/2/2@0.30 | Strokes - Boulder Scatter | 39 | 0.00 | 4.0 | 4 | 33 | 84 |  |
| Phase One | Platform Zero | 2 | 8 | Bass 3/3/3/3@0.78, Lead 1/1/1/1@0.30 | Tunnels - Boulevards | 33 | 0.00 | 4.0 | 2 | 49 | 85 |  |
| Phase One | Ascending | 3 | 8 | Bass 7/7/7/7@0.78, Lead 4/4/4/4@0.30 | Tunnels - Long Hallways | 34 | 0.25 | 16.5 | 12 | 192 | 140 |  |
| Phase One | Arrival | 2 | 8 | Bass 4/4/4/4@0.78, Lead 5/5/5/5@0.30 | Tunnels - Braided Loops | 35 | 0.18 | 9.0 | 10 | 96 | 90 |  |
| Phase One | Space | 2 | 8 | Bass 3/3/3/3@0.78, Lead 5/5/5/5@0.30 | Tunnels - Gentle Chambers | 48 | 0.14 | 8.0 | 10 | 82 | 90 |  |
| Phase One | Adventure Awaits | 4 | 8 | Bass 4/4/4/4@0.78, Lead 8/8/8/8@0.30 | Tunnels - Braided Loops Existing | 45 | 0.29 | 24.0 | 32 | 241 | 187 |  |
| Phase One | A New Discovery | 3 | 12 | Bass 5/5/5/5@0.78, Lead 8/8/8/8@0.30, Harmony 4/4/4/4@0.58 | Tunnels - Braided Loops Existing | 45 | 0.27 | 17.0 | 12 | 180 | 140 |  |
| New World | Curiosities | 3 | 12 | Bass 5/5/5/5@0.78, Lead 17/17/17/17@0.30, Harmony 4/4/4/4@0.58 | Rings - Nested Boxes | 40 | 0.49 | 26.0 | 12 | 254 | 146 |  |
| New World | Picking Up | 3 | 12 | Bass 14/14/14/14@0.78, Lead 11/11/11/11@0.30, Harmony 5/5/5/5@0.58 | Rings - Nested Boxes | 40 | 0.57 | 30.0 | 15 | 338 | 156 |  |
| New World | Grand Entrance | 3 | 12 | Bass 2/2/2/2@0.78, Lead 24/24/24/24@0.30, Harmony 8/8/8/8@0.58 | Rings - Nested Boxes | 41 | 0.67 | 34.0 | 6 | 317 | 152 |  |
| New World | The View | 4 | 12 | Bass 3/3/3/3@0.78, Lead 10/10/10/10@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 40 | 0.55 | 38.7 | 12 | 407 | 201 |  |
| New World | Reminisce | 3 | 12 | Bass 3/3/3/3@0.78, Lead 16/16/16/16@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 41 | 0.69 | 35.0 | 9 | 355 | 156 |  |
| Somnambulist Station | Switchyard | 5 | 32 | Bass 5/5/5/5@0.78, Rhythm 3/3/3/3@0.10, Rhythm#1 5/5/5/5@0.10, Rhythm#2 3/3/3/3@0.10, Rhythm#3 6/6/6/6@0.10, Lead 5/3/3/5@0.25, Groove 4/4/4/4@0.55, Harmony 2/2/2/2@0.48 | Tunnels - Long Hallways | 34 | 0.23 | 20.0 | 15 | 167 | 217 |  |
| Somnambulist Station | Last Light Boogie | 6 | 16 | Bass 6/6/6/6@0.78, Rhythm 2/4/4/3@0.10, Harmony 4/4/4/4@0.48, Lead 10/10/5/5@0.25 | Tunnels - Braided Loops | 35 | 0.22 | 31.1 | 21 | 300 | 270 |  |
| Somnambulist Station | Platform Zero Remix | 6 | 16 | Bass 3/3/3/3@0.78, Harmony 3/3/3/3@0.48, Rhythm 2/2/2/2@0.10, Lead 16/1/16/1@0.25 | Tunnels - Boulevards | 24 | 0.15 | 24.8 | 14 | 224 | 258 |  |
| Tranceway | Phantom Strut | 8 | 24 | Bass 5/5/5/5@0.78, Lead 7/7/7/7@0.30, Rhythm 4/4/4/4@0.10, Rhythm#1 4/4/4/4@0.10, Rhythm#2 4/4/4/4@0.10, Groove 4/4/4/4@0.85 | Lanes - Wavy Currents | 26 | 0.18 | 37.3 | 32 | 342 | 352 |  |
| Tranceway | Assembly Line Shuffle | 8 | 16 | Bass 6/6/6/6@0.78, Groove 4/4/4/4@0.85, Lead 14/14/14/14@0.30, Harmony 1/1/1/1@0.58 | Lanes - Dashed Strafes | 24 | 0.31 | 50.0 | 60 | 533 | 371 |  |
| Tranceway | Machine Room | 4 | 24 | Bass 8/8/8/8@0.78, Harmony 8/8/8/8@0.58, Lead 16/16/16/16@0.30, Rhythm 10/10/10/10@0.10, Rhythm#1 8/8/8/8@0.10, Rhythm#2 8/8/8/8@0.10 | Lanes - Fat Ribbons | 35 | 0.54 | 38.7 | 32 | 327 | 193 |  |
| Tranceway | Midnight Junction | 7 | 16 | Bass 3/3/3/3@0.78, Harmony 5/5/5/5@0.58, Lead 6/6/6/6@0.30, Rhythm 3/3/3/3@0.10 | Lanes - Diamond Lattice | 23 | 0.17 | 29.8 | 30 | 290 | 305 |  |
| Hypnagogic Array | Silhouette Ballroom | 6 | 12 | Harmony 4/4/4/4@0.48, Bass 6/6/6/6@0.78, Lead 4/4/4/4@0.30 | Boxes - Round Clearings | 54 | 0.17 | 28.0 | 24 | 311 | 278 |  |
| Hypnagogic Array | Parallax Garden | 12 | 20 | Bass 7/7/7/7@0.78, Groove 6/6/6/6@0.55, Harmony 2/2/2/2@0.48, Rhythm 6/6/6/6@0.10, Rhythm#1 4/4/4/4@0.10 | Boxes - Plus Plazas | 69 | 0.47 | 60.0 | 48 | 583 | 561 |  |
| Reverie Cluster | Funhouse Stumble | 8 | 16 | Bass 5/5/5/5@0.78, Harmony 6/6/6/6@0.48, Groove 5/5/5/5@0.55, Lead 6/7/4/6@0.70 | Rings - Spiral Gates | 33 | 0.25 | 43.5 | 44 | 515 | 372 |  |
| Reverie Cluster | Opalite | 8 | 28 | Bass 7/7/7/7@0.78, Groove 4/4/4/4@0.85, Harmony 3/3/3/3@0.58, Lead 14/14/14/14@0.30, Rhythm 2/2/2/2@0.10, Rhythm#1 2/2/2/2@0.10, Rhythm#2 2/2/2/2@0.10 | Rings - Widening Orbits | 33 | 0.20 | 38.9 | 16 | 388 | 359 |  |
| Fugue Frontier | Rooftop Hop | 8 | 24 | Lead 9/9/9/9@0.30, Rhythm 6/6/6/6@0.10, Rhythm#1 6/6/6/6@0.10, Rhythm#2 7/7/7/7@0.10, Groove 2/2/2/2@0.85, Bass 6/6/6/6@0.78 | Strokes - Starburst | 31 | 0.28 | 48.0 | 48 | 401 | 359 |  |

`*` = wall fraction from the fallback table (maze sim unavailable).

## Tank ratio, 1 player — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 1.27 (0.61) | 1.65 (0.99) | 1.37 (1.10) | 0.75 (0.30) | 0.85 (0.18) | 0.53 (0.34) | 1.10 (0.44) | 1.07 (0.74) |
| Platform Zero | 1.27 (0.29) | 1.66 (0.68) | 1.37 (0.98) | 0.79 (0.14) | 0.90 (-0.08) | 0.53 (0.25) | 1.15 (0.17) | 1.08 (0.59) |
| Ascending | 1.98 (-1.86) | 2.71 (-1.14) | 2.17 (0.63) | 1.41 (-1.15) | 1.61 (-2.24) | 0.90 (-0.20) | 1.97 (-1.88) | 1.73 (-0.19) |
| Arrival | 1.31 (-0.61) | 1.75 (-0.16) | 1.42 (0.65) | 0.87 (-0.41) | 0.99 (-0.93) | 0.58 (0.03) | 1.23 (-0.68) | 1.13 (0.17) |
| Space | 1.31 (-0.33) | 1.76 (0.11) | 1.42 (0.76) | 0.85 (-0.25) | 0.97 (-0.68) | 0.58 (0.11) | 1.22 (-0.43) | 1.13 (0.30) |
| Adventure Awaits | 2.67 (-2.15) | 3.64 (-1.18) | 2.91 (0.98) | 1.82 (-1.40) | 2.07 (-2.76) | 1.22 (-0.16) | 2.58 (-2.25) | 2.32 (-0.10) |
| A New Discovery | 2.00 (-1.59) | 2.72 (-0.87) | 2.18 (0.74) | 1.37 (-1.03) | 1.56 (-2.04) | 0.91 (-0.12) | 1.94 (-1.66) | 1.74 (-0.06) |
| Curiosities | 2.05 (-3.04) | 2.84 (-2.24) ! | 2.25 (0.21) | 1.46 (-1.93) | 1.67 (-3.42) | 0.96 (-0.49) | 2.05 (-3.04) | 1.80 (-0.75) |
| Picking Up | 2.08 (-4.68) | 2.98 (-3.78) ! | 2.32 (-0.39) | 1.67 (-2.84) | 1.90 (-4.86) | 1.03 (-0.90) | 2.27 (-4.49) | 1.87 (-1.51) |
| Grand Entrance | 2.10 (-4.24) | 2.96 (-3.38) ! | 2.31 (-0.22) | 1.53 (-2.70) | 1.75 (-4.59) | 1.02 (-0.79) | 2.15 (-4.19) | 1.85 (-1.32) |
| The View | 2.76 (-5.38) | 3.89 (-4.24) ! | 3.05 (-0.20) | 2.07 (-3.36) | 2.35 (-5.78) | 1.33 (-0.99) | 2.88 (-5.25) | 2.45 (-1.61) |
| Reminisce | 2.11 (-4.99) | 3.01 (-4.08) ! | 2.34 (-0.50) | 1.62 (-3.11) | 1.85 (-5.25) | 1.04 (-0.98) | 2.24 (-4.85) | 1.89 (-1.66) |
| Switchyard | 3.23 (-0.11) | 4.26 (0.92) | 3.48 (2.15) | 1.99 (-0.24) | 2.26 (-1.08) | 1.38 (0.43) | 2.90 (-0.45) | 2.74 (1.07) |
| Last Light Boogie | 3.93 (-2.08) | 5.28 (-0.73) | 4.27 (1.87) | 2.58 (-1.42) | 2.93 (-3.08) | 1.74 (0.02) | 3.69 (-2.32) | 3.38 (0.38) |
| Platform Zero Remix | 3.84 (-0.65) | 5.06 (0.58) ! | 4.15 (2.36) | 2.40 (-0.59) | 2.72 (-1.77) | 1.64 (0.36) | 3.48 (-1.01) | 3.27 (1.03) |
| Phantom Strut | 5.17 (-1.67) | 6.87 (0.03) | 5.60 (2.86) | 3.33 (-1.23) | 3.80 (-3.05) | 2.24 (0.28) | 4.77 (-2.07) | 4.43 (1.01) |
| Assembly Line Shuffle | 5.27 (-5.39) | 7.17 (-3.48) ! | 5.76 (1.50) | 3.70 (-3.40) | 4.24 (-6.41) | 2.38 (-0.66) | 5.19 (-5.47) | 4.60 (-0.73) |
| Machine Room | 2.73 (-3.81) | 3.77 (-2.77) ! | 2.99 (0.37) | 1.88 (-2.48) | 2.14 (-4.40) | 1.28 (-0.59) | 2.66 (-3.88) | 2.38 (-0.89) |
| Midnight Junction | 4.49 (-1.30) | 5.95 (0.16) | 4.87 (2.55) | 2.87 (-0.99) | 3.25 (-2.54) | 1.93 (0.27) | 4.14 (-1.65) | 3.85 (0.95) |
| Silhouette Ballroom | 4.00 (-2.22) | 5.43 (-0.79) | 4.35 (1.86) | 2.71 (-1.44) | 3.08 (-3.15) | 1.81 (0.03) | 3.83 (-2.39) | 3.46 (0.34) |
| Parallax Garden | 8.12 (-3.53) | 11.04 (-0.62) ! | 8.80 (4.14) | 5.36 (-2.41) | 6.09 (-5.56) | 3.69 (0.36) | 7.62 (-4.03) | 6.97 (1.15) |
| Funhouse Stumble | 5.28 (-5.03) | 7.20 (-3.10) | 5.77 (1.65) | 3.73 (-3.14) | 4.22 (-6.08) | 2.39 (-0.55) | 5.23 (-5.07) | 4.61 (-0.54) |
| Opalite | 5.22 (-2.53) | 7.00 (-0.75) ! | 5.67 (2.57) | 3.45 (-1.72) | 3.93 (-3.82) | 2.30 (0.08) | 4.91 (-2.84) | 4.50 (0.62) |
| Rooftop Hop | 5.26 (-2.76) | 7.05 (-0.97) | 5.70 (2.49) | 3.39 (-1.96) | 3.86 (-4.16) | 2.32 (0.03) | 4.86 (-3.16) | 4.51 (0.50) |

## Tank ratio, 2 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.64 (0.30) | 0.83 (0.49) | 0.68 (0.55) | 0.37 (0.15) | 0.42 (0.09) | 0.26 (0.17) | 0.55 (0.22) | 0.54 (0.37) |
| Platform Zero | 0.64 (0.15) | 0.83 (0.34) | 0.68 (0.49) | 0.40 (0.07) | 0.45 (-0.04) | 0.27 (0.13) | 0.57 (0.08) | 0.54 (0.30) |
| Ascending | 0.99 (-0.93) | 1.35 (-0.57) | 1.08 (0.31) | 0.71 (-0.58) | 0.80 (-1.12) | 0.45 (-0.10) | 0.98 (-0.94) | 0.87 (-0.10) |
| Arrival | 0.65 (-0.31) | 0.88 (-0.08) | 0.71 (0.33) | 0.43 (-0.20) | 0.49 (-0.47) | 0.29 (0.01) | 0.62 (-0.34) | 0.56 (0.08) |
| Space | 0.66 (-0.17) | 0.88 (0.06) | 0.71 (0.38) | 0.43 (-0.12) | 0.48 (-0.34) | 0.29 (0.05) | 0.61 (-0.21) | 0.56 (0.15) |
| Adventure Awaits | 1.34 (-1.08) | 1.82 (-0.59) | 1.46 (0.49) | 0.91 (-0.70) | 1.04 (-1.38) | 0.61 (-0.08) | 1.29 (-1.13) | 1.16 (-0.05) |
| A New Discovery | 1.00 (-0.80) | 1.36 (-0.43) | 1.09 (0.37) | 0.68 (-0.51) | 0.78 (-1.02) | 0.45 (-0.06) | 0.97 (-0.83) | 0.87 (-0.03) |
| Curiosities | 1.02 (-1.52) | 1.42 (-1.12) | 1.12 (0.11) | 0.73 (-0.97) | 0.83 (-1.71) | 0.48 (-0.24) | 1.03 (-1.52) | 0.90 (-0.37) |
| Picking Up | 1.04 (-2.34) | 1.49 (-1.89) | 1.16 (-0.19) | 0.83 (-1.42) | 0.95 (-2.43) | 0.52 (-0.45) | 1.13 (-2.25) | 0.94 (-0.75) |
| Grand Entrance | 1.05 (-2.12) | 1.48 (-1.69) | 1.16 (-0.11) | 0.76 (-1.35) | 0.87 (-2.30) | 0.51 (-0.40) | 1.07 (-2.10) | 0.93 (-0.66) |
| The View | 1.38 (-2.69) | 1.95 (-2.12) | 1.52 (-0.10) | 1.03 (-1.68) | 1.18 (-2.89) | 0.67 (-0.50) | 1.44 (-2.63) | 1.23 (-0.81) |
| Reminisce | 1.05 (-2.49) | 1.51 (-2.04) | 1.17 (-0.25) | 0.81 (-1.56) | 0.92 (-2.62) | 0.52 (-0.49) | 1.12 (-2.43) | 0.94 (-0.83) |
| Switchyard | 1.62 (-0.05) | 2.13 (0.46) | 1.74 (1.07) | 1.00 (-0.12) | 1.13 (-0.54) | 0.69 (0.21) | 1.45 (-0.22) | 1.37 (0.54) |
| Last Light Boogie | 1.97 (-1.04) | 2.64 (-0.36) | 2.14 (0.93) | 1.29 (-0.71) | 1.47 (-1.54) | 0.87 (0.01) | 1.85 (-1.16) | 1.69 (0.19) |
| Platform Zero Remix | 1.92 (-0.32) | 2.53 (0.29) | 2.08 (1.18) | 1.20 (-0.30) | 1.36 (-0.88) | 0.82 (0.18) | 1.74 (-0.50) | 1.64 (0.52) |
| Phantom Strut | 2.59 (-0.83) | 3.44 (0.01) | 2.80 (1.43) | 1.66 (-0.62) | 1.90 (-1.52) | 1.12 (0.14) | 2.38 (-1.04) | 2.21 (0.50) |
| Assembly Line Shuffle | 2.63 (-2.70) | 3.59 (-1.74) | 2.88 (0.75) | 1.85 (-1.70) | 2.12 (-3.21) | 1.19 (-0.33) | 2.60 (-2.73) | 2.30 (-0.37) |
| Machine Room | 1.37 (-1.90) | 1.89 (-1.38) | 1.49 (0.19) | 0.94 (-1.24) | 1.07 (-2.20) | 0.64 (-0.30) | 1.33 (-1.94) | 1.19 (-0.45) |
| Midnight Junction | 2.25 (-0.65) | 2.98 (0.08) | 2.43 (1.28) | 1.43 (-0.50) | 1.63 (-1.27) | 0.96 (0.14) | 2.07 (-0.83) | 1.92 (0.48) |
| Silhouette Ballroom | 2.00 (-1.11) | 2.71 (-0.40) | 2.17 (0.93) | 1.35 (-0.72) | 1.54 (-1.57) | 0.90 (0.01) | 1.92 (-1.20) | 1.73 (0.17) |
| Parallax Garden | 4.06 (-1.77) | 5.52 (-0.31) | 4.40 (2.07) | 2.68 (-1.21) | 3.05 (-2.78) | 1.84 (0.18) | 3.81 (-2.02) | 3.49 (0.57) |
| Funhouse Stumble | 2.64 (-2.51) | 3.60 (-1.55) | 2.89 (0.83) | 1.86 (-1.57) | 2.11 (-3.04) | 1.20 (-0.27) | 2.61 (-2.54) | 2.31 (-0.27) |
| Opalite | 2.61 (-1.27) | 3.50 (-0.38) | 2.83 (1.28) | 1.72 (-0.86) | 1.97 (-1.91) | 1.15 (0.04) | 2.46 (-1.42) | 2.25 (0.31) |
| Rooftop Hop | 2.63 (-1.38) | 3.52 (-0.49) | 2.85 (1.25) | 1.69 (-0.98) | 1.93 (-2.08) | 1.16 (0.01) | 2.43 (-1.58) | 2.25 (0.25) |

## Tank ratio, 4 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.32 (0.15) | 0.41 (0.25) | 0.34 (0.27) | 0.19 (0.08) | 0.21 (0.05) | 0.13 (0.08) | 0.28 (0.11) | 0.27 (0.18) |
| Platform Zero | 0.32 (0.07) | 0.42 (0.17) | 0.34 (0.24) | 0.20 (0.04) | 0.22 (-0.02) | 0.13 (0.06) | 0.29 (0.04) | 0.27 (0.15) |
| Ascending | 0.50 (-0.47) | 0.68 (-0.28) | 0.54 (0.16) | 0.35 (-0.29) | 0.40 (-0.56) | 0.23 (-0.05) | 0.49 (-0.47) | 0.43 (-0.05) |
| Arrival | 0.33 (-0.15) | 0.44 (-0.04) | 0.35 (0.16) | 0.22 (-0.10) | 0.25 (-0.23) | 0.14 (0.01) | 0.31 (-0.17) | 0.28 (0.04) |
| Space | 0.33 (-0.08) | 0.44 (0.03) | 0.36 (0.19) | 0.21 (-0.06) | 0.24 (-0.17) | 0.14 (0.03) | 0.30 (-0.11) | 0.28 (0.08) |
| Adventure Awaits | 0.67 (-0.54) | 0.91 (-0.30) | 0.73 (0.25) | 0.46 (-0.35) | 0.52 (-0.69) | 0.30 (-0.04) | 0.64 (-0.56) | 0.58 (-0.02) |
| A New Discovery | 0.50 (-0.40) | 0.68 (-0.22) | 0.55 (0.19) | 0.34 (-0.26) | 0.39 (-0.51) | 0.23 (-0.03) | 0.48 (-0.41) | 0.43 (-0.02) |
| Curiosities | 0.51 (-0.76) | 0.71 (-0.56) | 0.56 (0.05) | 0.36 (-0.48) | 0.42 (-0.86) | 0.24 (-0.12) | 0.51 (-0.76) | 0.45 (-0.19) |
| Picking Up | 0.52 (-1.17) | 0.75 (-0.94) | 0.58 (-0.10) | 0.42 (-0.71) | 0.48 (-1.21) | 0.26 (-0.23) | 0.57 (-1.12) | 0.47 (-0.38) |
| Grand Entrance | 0.52 (-1.06) | 0.74 (-0.84) | 0.58 (-0.06) | 0.38 (-0.67) | 0.44 (-1.15) | 0.25 (-0.20) | 0.54 (-1.05) | 0.46 (-0.33) |
| The View | 0.69 (-1.34) | 0.97 (-1.06) | 0.76 (-0.05) | 0.52 (-0.84) | 0.59 (-1.44) | 0.33 (-0.25) | 0.72 (-1.31) | 0.61 (-0.40) |
| Reminisce | 0.53 (-1.25) | 0.75 (-1.02) | 0.59 (-0.12) | 0.40 (-0.78) | 0.46 (-1.31) | 0.26 (-0.25) | 0.56 (-1.21) | 0.47 (-0.42) |
| Switchyard | 0.81 (-0.03) | 1.07 (0.23) | 0.87 (0.54) | 0.50 (-0.06) | 0.56 (-0.27) | 0.35 (0.11) | 0.72 (-0.11) | 0.69 (0.27) |
| Last Light Boogie | 0.98 (-0.52) | 1.32 (-0.18) | 1.07 (0.47) | 0.65 (-0.36) | 0.73 (-0.77) | 0.43 (0.01) | 0.92 (-0.58) | 0.85 (0.09) |
| Platform Zero Remix | 0.96 (-0.16) | 1.27 (0.14) | 1.04 (0.59) | 0.60 (-0.15) | 0.68 (-0.44) | 0.41 (0.09) | 0.87 (-0.25) | 0.82 (0.26) |
| Phantom Strut | 1.29 (-0.42) | 1.72 (0.01) | 1.40 (0.72) | 0.83 (-0.31) | 0.95 (-0.76) | 0.56 (0.07) | 1.19 (-0.52) | 1.11 (0.25) |
| Assembly Line Shuffle | 1.32 (-1.35) | 1.79 (-0.87) | 1.44 (0.37) | 0.93 (-0.85) | 1.06 (-1.60) | 0.60 (-0.17) | 1.30 (-1.37) | 1.15 (-0.18) |
| Machine Room | 0.68 (-0.95) | 0.94 (-0.69) | 0.75 (0.09) | 0.47 (-0.62) | 0.53 (-1.10) | 0.32 (-0.15) | 0.66 (-0.97) | 0.59 (-0.22) |
| Midnight Junction | 1.12 (-0.32) | 1.49 (0.04) | 1.22 (0.64) | 0.72 (-0.25) | 0.81 (-0.63) | 0.48 (0.07) | 1.04 (-0.41) | 0.96 (0.24) |
| Silhouette Ballroom | 1.00 (-0.56) | 1.36 (-0.20) | 1.09 (0.46) | 0.68 (-0.36) | 0.77 (-0.79) | 0.45 (0.01) | 0.96 (-0.60) | 0.86 (0.09) |
| Parallax Garden | 2.03 (-0.88) | 2.76 (-0.15) | 2.20 (1.03) | 1.34 (-0.60) | 1.52 (-1.39) | 0.92 (0.09) | 1.91 (-1.01) | 1.74 (0.29) |
| Funhouse Stumble | 1.32 (-1.26) | 1.80 (-0.78) | 1.44 (0.41) | 0.93 (-0.79) | 1.05 (-1.52) | 0.60 (-0.14) | 1.31 (-1.27) | 1.15 (-0.13) |
| Opalite | 1.31 (-0.63) | 1.75 (-0.19) | 1.42 (0.64) | 0.86 (-0.43) | 0.98 (-0.96) | 0.57 (0.02) | 1.23 (-0.71) | 1.12 (0.15) |
| Rooftop Hop | 1.32 (-0.69) | 1.76 (-0.24) | 1.42 (0.62) | 0.85 (-0.49) | 0.96 (-1.04) | 0.58 (0.01) | 1.22 (-0.79) | 1.13 (0.12) |

## Full data (CSV)

<details><summary>phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio</summary>

```csv
phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio
Simple Loops,Tutorial Motif,Chonky,1,mean,63.7,33.2,4.24,32.0,50,1.274,0.610
Simple Loops,Tutorial Motif,Chonky,2,mean,31.8,16.6,2.12,16.0,50,0.637,0.305
Simple Loops,Tutorial Motif,Chonky,3,mean,21.2,11.1,1.41,10.7,50,0.425,0.203
Simple Loops,Tutorial Motif,Chonky,4,mean,15.9,8.3,1.06,8.0,50,0.318,0.152
Simple Loops,Tutorial Motif,Chonky,1,cheapest,63.4,33.2,4.24,32.0,50,1.269,0.605
Simple Loops,Tutorial Motif,Chonky,2,cheapest,31.7,16.6,2.12,16.0,50,0.634,0.302
Simple Loops,Tutorial Motif,Chonky,3,cheapest,21.1,11.1,1.41,10.7,50,0.423,0.202
Simple Loops,Tutorial Motif,Chonky,4,cheapest,15.9,8.3,1.06,8.0,50,0.317,0.151
Simple Loops,Tutorial Motif,Cruz,1,mean,82.7,33.2,4.37,41.5,50,1.654,0.990
Simple Loops,Tutorial Motif,Cruz,2,mean,41.3,16.6,2.19,20.7,50,0.827,0.495
Simple Loops,Tutorial Motif,Cruz,3,mean,27.6,11.1,1.46,13.8,50,0.551,0.330
Simple Loops,Tutorial Motif,Cruz,4,mean,20.7,8.3,1.09,10.4,50,0.413,0.247
Simple Loops,Tutorial Motif,Cruz,1,cheapest,82.4,33.2,4.37,41.5,50,1.649,0.985
Simple Loops,Tutorial Motif,Cruz,2,cheapest,41.2,16.6,2.19,20.7,50,0.824,0.492
Simple Loops,Tutorial Motif,Cruz,3,cheapest,27.5,11.1,1.46,13.8,50,0.550,0.328
Simple Loops,Tutorial Motif,Cruz,4,cheapest,20.6,8.3,1.09,10.4,50,0.412,0.246
Simple Loops,Tutorial Motif,Howler,1,mean,170.6,33.2,4.25,85.4,125,1.365,1.099
Simple Loops,Tutorial Motif,Howler,2,mean,85.3,16.6,2.13,42.7,125,0.683,0.550
Simple Loops,Tutorial Motif,Howler,3,mean,56.9,11.1,1.42,28.5,125,0.455,0.366
Simple Loops,Tutorial Motif,Howler,4,mean,42.7,8.3,1.06,21.4,125,0.341,0.275
Simple Loops,Tutorial Motif,Howler,1,cheapest,170.4,33.2,4.25,85.4,125,1.363,1.097
Simple Loops,Tutorial Motif,Howler,2,cheapest,85.2,16.6,2.13,42.7,125,0.682,0.549
Simple Loops,Tutorial Motif,Howler,3,cheapest,56.8,11.1,1.42,28.5,125,0.454,0.366
Simple Loops,Tutorial Motif,Howler,4,cheapest,42.6,8.3,1.06,21.4,125,0.341,0.274
Simple Loops,Tutorial Motif,Sandwave,1,mean,56.0,33.2,4.35,28.1,75,0.747,0.304
Simple Loops,Tutorial Motif,Sandwave,2,mean,28.0,16.6,2.18,14.1,75,0.373,0.152
Simple Loops,Tutorial Motif,Sandwave,3,mean,18.7,11.1,1.45,9.4,75,0.249,0.101
Simple Loops,Tutorial Motif,Sandwave,4,mean,14.0,8.3,1.09,7.0,75,0.187,0.076
Simple Loops,Tutorial Motif,Sandwave,1,cheapest,55.7,33.2,4.35,28.1,75,0.743,0.301
Simple Loops,Tutorial Motif,Sandwave,2,cheapest,27.9,16.6,2.18,14.1,75,0.372,0.150
Simple Loops,Tutorial Motif,Sandwave,3,cheapest,18.6,11.1,1.45,9.4,75,0.248,0.100
Simple Loops,Tutorial Motif,Sandwave,4,cheapest,13.9,8.3,1.09,7.0,75,0.186,0.075
Simple Loops,Tutorial Motif,Squiggle,1,mean,42.3,33.2,4.35,21.3,50,0.846,0.182
Simple Loops,Tutorial Motif,Squiggle,2,mean,21.2,16.6,2.17,10.6,50,0.423,0.091
Simple Loops,Tutorial Motif,Squiggle,3,mean,14.1,11.1,1.45,7.1,50,0.282,0.061
Simple Loops,Tutorial Motif,Squiggle,4,mean,10.6,8.3,1.09,5.3,50,0.212,0.046
Simple Loops,Tutorial Motif,Squiggle,1,cheapest,42.1,33.2,4.35,21.3,50,0.841,0.177
Simple Loops,Tutorial Motif,Squiggle,2,cheapest,21.0,16.6,2.17,10.6,50,0.421,0.089
Simple Loops,Tutorial Motif,Squiggle,3,cheapest,14.0,11.1,1.45,7.1,50,0.280,0.059
Simple Loops,Tutorial Motif,Squiggle,4,cheapest,10.5,8.3,1.09,5.3,50,0.210,0.044
Simple Loops,Tutorial Motif,Swoop,1,mean,92.4,33.2,4.56,46.3,175,0.528,0.338
Simple Loops,Tutorial Motif,Swoop,2,mean,46.2,16.6,2.28,23.2,175,0.264,0.169
Simple Loops,Tutorial Motif,Swoop,3,mean,30.8,11.1,1.52,15.4,175,0.176,0.113
Simple Loops,Tutorial Motif,Swoop,4,mean,23.1,8.3,1.14,11.6,175,0.132,0.085
Simple Loops,Tutorial Motif,Swoop,1,cheapest,92.1,33.2,4.56,46.3,175,0.526,0.337
Simple Loops,Tutorial Motif,Swoop,2,cheapest,46.1,16.6,2.28,23.2,175,0.263,0.168
Simple Loops,Tutorial Motif,Swoop,3,cheapest,30.7,11.1,1.52,15.4,175,0.175,0.112
Simple Loops,Tutorial Motif,Swoop,4,cheapest,23.0,8.3,1.14,11.6,175,0.132,0.084
Simple Loops,Tutorial Motif,Tumble,1,mean,55.1,33.2,4.29,27.7,50,1.103,0.439
Simple Loops,Tutorial Motif,Tumble,2,mean,27.6,16.6,2.15,13.8,50,0.551,0.219
Simple Loops,Tutorial Motif,Tumble,3,mean,18.4,11.1,1.43,9.2,50,0.368,0.146
Simple Loops,Tutorial Motif,Tumble,4,mean,13.8,8.3,1.07,6.9,50,0.276,0.110
Simple Loops,Tutorial Motif,Tumble,1,cheapest,54.9,33.2,4.29,27.7,50,1.098,0.434
Simple Loops,Tutorial Motif,Tumble,2,cheapest,27.4,16.6,2.15,13.8,50,0.549,0.217
Simple Loops,Tutorial Motif,Tumble,3,cheapest,18.3,11.1,1.43,9.2,50,0.366,0.145
Simple Loops,Tutorial Motif,Tumble,4,cheapest,13.7,8.3,1.07,6.9,50,0.274,0.108
Simple Loops,Tutorial Motif,Zip,1,mean,107.1,33.2,4.25,53.7,100,1.071,0.739
Simple Loops,Tutorial Motif,Zip,2,mean,53.6,16.6,2.12,26.8,100,0.536,0.370
Simple Loops,Tutorial Motif,Zip,3,mean,35.7,11.1,1.42,17.9,100,0.357,0.246
Simple Loops,Tutorial Motif,Zip,4,mean,26.8,8.3,1.06,13.4,100,0.268,0.185
Simple Loops,Tutorial Motif,Zip,1,cheapest,106.9,33.2,4.25,53.7,100,1.069,0.737
Simple Loops,Tutorial Motif,Zip,2,cheapest,53.4,16.6,2.12,26.8,100,0.534,0.368
Simple Loops,Tutorial Motif,Zip,3,cheapest,35.6,11.1,1.42,17.9,100,0.356,0.246
Simple Loops,Tutorial Motif,Zip,4,cheapest,26.7,8.3,1.06,13.4,100,0.267,0.184
Phase One,Platform Zero,Chonky,1,mean,63.6,49.0,4.22,32.6,50,1.271,0.291
Phase One,Platform Zero,Chonky,2,mean,31.8,24.5,2.11,16.3,50,0.636,0.145
Phase One,Platform Zero,Chonky,3,mean,21.2,16.3,1.41,10.9,50,0.424,0.097
Phase One,Platform Zero,Chonky,4,mean,15.9,12.3,1.05,8.1,50,0.318,0.073
Phase One,Platform Zero,Chonky,1,cheapest,62.6,16.6,4.17,31.4,50,1.252,0.920
Phase One,Platform Zero,Chonky,2,cheapest,31.3,8.3,2.09,15.7,50,0.626,0.460
Phase One,Platform Zero,Chonky,3,cheapest,20.9,5.5,1.39,10.5,50,0.417,0.307
Phase One,Platform Zero,Chonky,4,cheapest,15.6,4.2,1.04,7.9,50,0.313,0.230
Phase One,Platform Zero,Cruz,1,mean,83.2,49.0,4.35,43.3,50,1.664,0.684
Phase One,Platform Zero,Cruz,2,mean,41.6,24.5,2.18,21.7,50,0.832,0.342
Phase One,Platform Zero,Cruz,3,mean,27.7,16.3,1.45,14.4,50,0.555,0.228
Phase One,Platform Zero,Cruz,4,mean,20.8,12.3,1.09,10.8,50,0.416,0.171
Phase One,Platform Zero,Cruz,1,cheapest,80.4,16.6,4.27,40.3,50,1.607,1.275
Phase One,Platform Zero,Cruz,2,cheapest,40.2,8.3,2.13,20.2,50,0.804,0.638
Phase One,Platform Zero,Cruz,3,cheapest,26.8,5.5,1.42,13.4,50,0.536,0.425
Phase One,Platform Zero,Cruz,4,cheapest,20.1,4.2,1.07,10.1,50,0.402,0.319
Phase One,Platform Zero,Howler,1,mean,171.2,49.0,4.24,87.8,125,1.370,0.977
Phase One,Platform Zero,Howler,2,mean,85.6,24.5,2.12,43.9,125,0.685,0.489
Phase One,Platform Zero,Howler,3,mean,57.1,16.3,1.41,29.3,125,0.457,0.326
Phase One,Platform Zero,Howler,4,mean,42.8,12.3,1.06,21.9,125,0.342,0.244
Phase One,Platform Zero,Howler,1,cheapest,167.5,16.6,4.18,83.9,125,1.340,1.207
Phase One,Platform Zero,Howler,2,cheapest,83.7,8.3,2.09,41.9,125,0.670,0.603
Phase One,Platform Zero,Howler,3,cheapest,55.8,5.5,1.39,28.0,125,0.447,0.402
Phase One,Platform Zero,Howler,4,cheapest,41.9,4.2,1.05,21.0,125,0.335,0.302
Phase One,Platform Zero,Sandwave,1,mean,59.6,49.0,4.46,33.0,75,0.794,0.141
Phase One,Platform Zero,Sandwave,2,mean,29.8,24.5,2.23,16.5,75,0.397,0.070
Phase One,Platform Zero,Sandwave,3,mean,19.9,16.3,1.49,11.0,75,0.265,0.047
Phase One,Platform Zero,Sandwave,4,mean,14.9,12.3,1.11,8.2,75,0.199,0.035
Phase One,Platform Zero,Sandwave,1,cheapest,53.8,16.6,4.25,27.0,75,0.718,0.496
Phase One,Platform Zero,Sandwave,2,cheapest,26.9,8.3,2.12,13.5,75,0.359,0.248
Phase One,Platform Zero,Sandwave,3,cheapest,17.9,5.5,1.42,9.0,75,0.239,0.165
Phase One,Platform Zero,Sandwave,4,cheapest,13.5,4.2,1.06,6.8,75,0.179,0.124
Phase One,Platform Zero,Squiggle,1,mean,44.9,49.0,4.40,25.0,50,0.899,-0.082
Phase One,Platform Zero,Squiggle,2,mean,22.5,24.5,2.20,12.5,50,0.449,-0.041
Phase One,Platform Zero,Squiggle,3,mean,15.0,16.3,1.47,8.3,50,0.300,-0.027
Phase One,Platform Zero,Squiggle,4,mean,11.2,12.3,1.10,6.2,50,0.225,-0.020
Phase One,Platform Zero,Squiggle,1,cheapest,40.6,16.6,4.25,20.4,50,0.811,0.479
Phase One,Platform Zero,Squiggle,2,cheapest,20.3,8.3,2.12,10.2,50,0.406,0.240
Phase One,Platform Zero,Squiggle,3,cheapest,13.5,5.5,1.42,6.8,50,0.270,0.160
Phase One,Platform Zero,Squiggle,4,cheapest,10.1,4.2,1.06,5.1,50,0.203,0.120
Phase One,Platform Zero,Swoop,1,mean,93.4,49.0,4.55,49.4,175,0.534,0.254
Phase One,Platform Zero,Swoop,2,mean,46.7,24.5,2.27,24.7,175,0.267,0.127
Phase One,Platform Zero,Swoop,3,mean,31.1,16.3,1.52,16.5,175,0.178,0.085
Phase One,Platform Zero,Swoop,4,mean,23.4,12.3,1.14,12.4,175,0.133,0.063
Phase One,Platform Zero,Swoop,1,cheapest,88.7,16.6,4.41,44.5,175,0.507,0.412
Phase One,Platform Zero,Swoop,2,cheapest,44.3,8.3,2.20,22.2,175,0.253,0.206
Phase One,Platform Zero,Swoop,3,cheapest,29.6,5.5,1.47,14.8,175,0.169,0.137
Phase One,Platform Zero,Swoop,4,cheapest,22.2,4.2,1.10,11.1,175,0.127,0.103
Phase One,Platform Zero,Tumble,1,mean,57.3,49.0,4.31,31.0,50,1.147,0.166
Phase One,Platform Zero,Tumble,2,mean,28.7,24.5,2.16,15.5,50,0.573,0.083
Phase One,Platform Zero,Tumble,3,mean,19.1,16.3,1.44,10.3,50,0.382,0.055
Phase One,Platform Zero,Tumble,4,mean,14.3,12.3,1.08,7.8,50,0.287,0.042
Phase One,Platform Zero,Tumble,1,cheapest,53.3,16.6,4.21,26.8,50,1.066,0.734
Phase One,Platform Zero,Tumble,2,cheapest,26.6,8.3,2.10,13.4,50,0.533,0.367
Phase One,Platform Zero,Tumble,3,cheapest,17.8,5.5,1.40,8.9,50,0.355,0.245
Phase One,Platform Zero,Tumble,4,cheapest,13.3,4.2,1.05,6.7,50,0.266,0.183
Phase One,Platform Zero,Zip,1,mean,108.0,49.0,4.24,55.9,100,1.080,0.590
Phase One,Platform Zero,Zip,2,mean,54.0,24.5,2.12,28.0,100,0.540,0.295
Phase One,Platform Zero,Zip,3,mean,36.0,16.3,1.41,18.6,100,0.360,0.197
Phase One,Platform Zero,Zip,4,mean,27.0,12.3,1.06,14.0,100,0.270,0.148
Phase One,Platform Zero,Zip,1,cheapest,104.9,16.6,4.18,52.6,100,1.049,0.883
Phase One,Platform Zero,Zip,2,cheapest,52.4,8.3,2.09,26.3,100,0.524,0.441
Phase One,Platform Zero,Zip,3,cheapest,35.0,5.5,1.39,17.5,100,0.350,0.294
Phase One,Platform Zero,Zip,4,cheapest,26.2,4.2,1.05,13.1,100,0.262,0.221
Phase One,Ascending,Chonky,1,mean,99.1,192.4,6.55,34.6,50,1.983,-1.865
Phase One,Ascending,Chonky,2,mean,49.6,96.2,3.28,17.3,50,0.991,-0.932
Phase One,Ascending,Chonky,3,mean,33.0,64.1,2.18,11.5,50,0.661,-0.622
Phase One,Ascending,Chonky,4,mean,24.8,48.1,1.64,8.7,50,0.496,-0.466
Phase One,Ascending,Chonky,1,cheapest,96.7,99.6,6.45,32.6,50,1.934,-0.058
Phase One,Ascending,Chonky,2,cheapest,48.3,49.8,3.23,16.3,50,0.967,-0.029
Phase One,Ascending,Chonky,3,cheapest,32.2,33.2,2.15,10.9,50,0.645,-0.019
Phase One,Ascending,Chonky,4,cheapest,24.2,24.9,1.61,8.1,50,0.483,-0.015
Phase One,Ascending,Cruz,1,mean,135.4,192.4,6.92,48.6,50,2.708,-1.140
Phase One,Ascending,Cruz,2,mean,67.7,96.2,3.46,24.3,50,1.354,-0.570
Phase One,Ascending,Cruz,3,mean,45.1,64.1,2.31,16.2,50,0.903,-0.380
Phase One,Ascending,Cruz,4,mean,33.9,48.1,1.73,12.1,50,0.677,-0.285
Phase One,Ascending,Cruz,1,cheapest,127.5,99.6,6.71,42.8,50,2.549,0.557
Phase One,Ascending,Cruz,2,cheapest,63.7,49.8,3.36,21.4,50,1.275,0.279
Phase One,Ascending,Cruz,3,cheapest,42.5,33.2,2.24,14.3,50,0.850,0.186
Phase One,Ascending,Cruz,4,cheapest,31.9,24.9,1.68,10.7,50,0.637,0.139
Phase One,Ascending,Howler,1,mean,271.1,192.4,6.65,94.5,125,2.168,0.629
Phase One,Ascending,Howler,2,mean,135.5,96.2,3.32,47.3,125,1.084,0.315
Phase One,Ascending,Howler,3,mean,90.4,64.1,2.22,31.5,125,0.723,0.210
Phase One,Ascending,Howler,4,mean,67.8,48.1,1.66,23.6,125,0.542,0.157
Phase One,Ascending,Howler,1,cheapest,260.8,99.6,6.49,87.3,125,2.087,1.290
Phase One,Ascending,Howler,2,cheapest,130.4,49.8,3.24,43.6,125,1.043,0.645
Phase One,Ascending,Howler,3,cheapest,86.9,33.2,2.16,29.1,125,0.696,0.430
Phase One,Ascending,Howler,4,cheapest,65.2,24.9,1.62,21.8,125,0.522,0.322
Phase One,Ascending,Sandwave,1,mean,106.0,192.4,7.36,42.1,75,1.414,-1.152
Phase One,Ascending,Sandwave,2,mean,53.0,96.2,3.68,21.0,75,0.707,-0.576
Phase One,Ascending,Sandwave,3,mean,35.3,64.1,2.45,14.0,75,0.471,-0.384
Phase One,Ascending,Sandwave,4,mean,26.5,48.1,1.84,10.5,75,0.353,-0.288
Phase One,Ascending,Sandwave,1,cheapest,88.1,99.6,6.72,29.7,75,1.175,-0.153
Phase One,Ascending,Sandwave,2,cheapest,44.1,49.8,3.36,14.9,75,0.588,-0.076
Phase One,Ascending,Sandwave,3,cheapest,29.4,33.2,2.24,9.9,75,0.392,-0.051
Phase One,Ascending,Sandwave,4,cheapest,22.0,24.9,1.68,7.4,75,0.294,-0.038
Phase One,Ascending,Squiggle,1,mean,80.3,192.4,7.14,32.0,50,1.605,-2.242
Phase One,Ascending,Squiggle,2,mean,40.1,96.2,3.57,16.0,50,0.803,-1.121
Phase One,Ascending,Squiggle,3,mean,26.8,64.1,2.38,10.7,50,0.535,-0.747
Phase One,Ascending,Squiggle,4,mean,20.1,48.1,1.78,8.0,50,0.401,-0.561
Phase One,Ascending,Squiggle,1,cheapest,66.8,99.6,6.69,22.6,50,1.335,-0.657
Phase One,Ascending,Squiggle,2,cheapest,33.4,49.8,3.34,11.3,50,0.668,-0.328
Phase One,Ascending,Squiggle,3,cheapest,22.3,33.2,2.23,7.5,50,0.445,-0.219
Phase One,Ascending,Squiggle,4,cheapest,16.7,24.9,1.67,5.6,50,0.334,-0.164
Phase One,Ascending,Swoop,1,mean,157.8,192.4,7.46,57.8,175,0.902,-0.198
Phase One,Ascending,Swoop,2,mean,78.9,96.2,3.73,28.9,175,0.451,-0.099
Phase One,Ascending,Swoop,3,mean,52.6,64.1,2.49,19.3,175,0.301,-0.066
Phase One,Ascending,Swoop,4,mean,39.4,48.1,1.86,14.5,175,0.225,-0.049
Phase One,Ascending,Swoop,1,cheapest,144.4,99.6,7.09,48.5,175,0.825,0.256
Phase One,Ascending,Swoop,2,cheapest,72.2,49.8,3.55,24.2,175,0.413,0.128
Phase One,Ascending,Swoop,3,cheapest,48.1,33.2,2.36,16.2,175,0.275,0.085
Phase One,Ascending,Swoop,4,cheapest,36.1,24.9,1.77,12.1,175,0.206,0.064
Phase One,Ascending,Tumble,1,mean,98.5,192.4,6.86,37.7,50,1.969,-1.879
Phase One,Ascending,Tumble,2,mean,49.2,96.2,3.43,18.9,50,0.985,-0.939
Phase One,Ascending,Tumble,3,mean,32.8,64.1,2.29,12.6,50,0.656,-0.626
Phase One,Ascending,Tumble,4,mean,24.6,48.1,1.72,9.4,50,0.492,-0.470
Phase One,Ascending,Tumble,1,cheapest,86.1,99.6,6.57,29.0,50,1.723,-0.269
Phase One,Ascending,Tumble,2,cheapest,43.1,49.8,3.29,14.5,50,0.861,-0.135
Phase One,Ascending,Tumble,3,cheapest,28.7,33.2,2.19,9.7,50,0.574,-0.090
Phase One,Ascending,Tumble,4,cheapest,21.5,24.9,1.64,7.3,50,0.431,-0.067
Phase One,Ascending,Zip,1,mean,173.2,192.4,6.65,61.5,100,1.732,-0.192
Phase One,Ascending,Zip,2,mean,86.6,96.2,3.32,30.8,100,0.866,-0.096
Phase One,Ascending,Zip,3,mean,57.7,64.1,2.22,20.5,100,0.577,-0.064
Phase One,Ascending,Zip,4,mean,43.3,48.1,1.66,15.4,100,0.433,-0.048
Phase One,Ascending,Zip,1,cheapest,164.2,99.6,6.48,55.1,100,1.642,0.646
Phase One,Ascending,Zip,2,cheapest,82.1,49.8,3.24,27.5,100,0.821,0.323
Phase One,Ascending,Zip,3,cheapest,54.7,33.2,2.16,18.4,100,0.547,0.215
Phase One,Ascending,Zip,4,cheapest,41.0,24.9,1.62,13.8,100,0.410,0.161
Phase One,Arrival,Chonky,1,mean,65.3,95.8,4.33,33.1,50,1.306,-0.611
Phase One,Arrival,Chonky,2,mean,32.6,47.9,2.16,16.6,50,0.653,-0.305
Phase One,Arrival,Chonky,3,mean,21.8,31.9,1.44,11.0,50,0.435,-0.204
Phase One,Arrival,Chonky,4,mean,16.3,24.0,1.08,8.3,50,0.326,-0.153
Phase One,Arrival,Chonky,1,cheapest,64.7,83.0,4.35,33.0,50,1.293,-0.367
Phase One,Arrival,Chonky,2,cheapest,32.3,41.5,2.17,16.5,50,0.647,-0.183
Phase One,Arrival,Chonky,3,cheapest,21.6,27.7,1.45,11.0,50,0.431,-0.122
Phase One,Arrival,Chonky,4,cheapest,16.2,20.8,1.09,8.2,50,0.323,-0.092
Phase One,Arrival,Cruz,1,mean,87.6,95.8,4.54,44.7,50,1.752,-0.164
Phase One,Arrival,Cruz,2,mean,43.8,47.9,2.27,22.4,50,0.876,-0.082
Phase One,Arrival,Cruz,3,mean,29.2,31.9,1.51,14.9,50,0.584,-0.055
Phase One,Arrival,Cruz,4,mean,21.9,24.0,1.13,11.2,50,0.438,-0.041
Phase One,Arrival,Cruz,1,cheapest,86.1,83.0,4.55,43.7,50,1.722,0.062
Phase One,Arrival,Cruz,2,cheapest,43.1,41.5,2.27,21.8,50,0.861,0.031
Phase One,Arrival,Cruz,3,cheapest,28.7,27.7,1.52,14.6,50,0.574,0.021
Phase One,Arrival,Cruz,4,cheapest,21.5,20.8,1.14,10.9,50,0.431,0.016
Phase One,Arrival,Howler,1,mean,177.2,95.8,4.37,89.6,125,1.418,0.651
Phase One,Arrival,Howler,2,mean,88.6,47.9,2.19,44.8,125,0.709,0.326
Phase One,Arrival,Howler,3,mean,59.1,31.9,1.46,29.9,125,0.473,0.217
Phase One,Arrival,Howler,4,mean,44.3,24.0,1.09,22.4,125,0.354,0.163
Phase One,Arrival,Howler,1,cheapest,175.7,83.0,4.37,88.5,125,1.405,0.741
Phase One,Arrival,Howler,2,cheapest,87.8,41.5,2.19,44.2,125,0.703,0.371
Phase One,Arrival,Howler,3,cheapest,58.6,27.7,1.46,29.5,125,0.468,0.247
Phase One,Arrival,Howler,4,cheapest,43.9,20.8,1.09,22.1,125,0.351,0.185
Phase One,Arrival,Sandwave,1,mean,65.1,95.8,4.70,35.3,75,0.868,-0.409
Phase One,Arrival,Sandwave,2,mean,32.6,47.9,2.35,17.6,75,0.434,-0.205
Phase One,Arrival,Sandwave,3,mean,21.7,31.9,1.57,11.8,75,0.289,-0.136
Phase One,Arrival,Sandwave,4,mean,16.3,24.0,1.18,8.8,75,0.217,-0.102
Phase One,Arrival,Sandwave,1,cheapest,60.0,83.0,4.56,30.6,75,0.800,-0.307
Phase One,Arrival,Sandwave,2,cheapest,30.0,41.5,2.28,15.3,75,0.400,-0.153
Phase One,Arrival,Sandwave,3,cheapest,20.0,27.7,1.52,10.2,75,0.267,-0.102
Phase One,Arrival,Sandwave,4,cheapest,15.0,20.8,1.14,7.7,75,0.200,-0.077
Phase One,Arrival,Squiggle,1,mean,49.3,95.8,4.61,26.8,50,0.986,-0.930
Phase One,Arrival,Squiggle,2,mean,24.6,47.9,2.30,13.4,50,0.493,-0.465
Phase One,Arrival,Squiggle,3,mean,16.4,31.9,1.54,8.9,50,0.329,-0.310
Phase One,Arrival,Squiggle,4,mean,12.3,24.0,1.15,6.7,50,0.246,-0.233
Phase One,Arrival,Squiggle,1,cheapest,45.4,83.0,4.53,23.3,50,0.908,-0.752
Phase One,Arrival,Squiggle,2,cheapest,22.7,41.5,2.27,11.7,50,0.454,-0.376
Phase One,Arrival,Squiggle,3,cheapest,15.1,27.7,1.51,7.8,50,0.303,-0.251
Phase One,Arrival,Squiggle,4,cheapest,11.4,20.8,1.13,5.8,50,0.227,-0.188
Phase One,Arrival,Swoop,1,mean,100.7,95.8,4.84,51.6,175,0.575,0.028
Phase One,Arrival,Swoop,2,mean,50.3,47.9,2.42,25.8,175,0.288,0.014
Phase One,Arrival,Swoop,3,mean,33.6,31.9,1.61,17.2,175,0.192,0.009
Phase One,Arrival,Swoop,4,mean,25.2,24.0,1.21,12.9,175,0.144,0.007
Phase One,Arrival,Swoop,1,cheapest,98.4,83.0,4.84,49.8,175,0.562,0.088
Phase One,Arrival,Swoop,2,cheapest,49.2,41.5,2.42,24.9,175,0.281,0.044
Phase One,Arrival,Swoop,3,cheapest,32.8,27.7,1.61,16.6,175,0.187,0.029
Phase One,Arrival,Swoop,4,cheapest,24.6,20.8,1.21,12.5,175,0.141,0.022
Phase One,Arrival,Tumble,1,mean,61.7,95.8,4.48,32.7,50,1.235,-0.682
Phase One,Arrival,Tumble,2,mean,30.9,47.9,2.24,16.4,50,0.617,-0.341
Phase One,Arrival,Tumble,3,mean,20.6,31.9,1.49,10.9,50,0.412,-0.227
Phase One,Arrival,Tumble,4,mean,15.4,24.0,1.12,8.2,50,0.309,-0.170
Phase One,Arrival,Tumble,1,cheapest,58.4,83.0,4.44,29.8,50,1.168,-0.492
Phase One,Arrival,Tumble,2,cheapest,29.2,41.5,2.22,14.9,50,0.584,-0.246
Phase One,Arrival,Tumble,3,cheapest,19.5,27.7,1.48,9.9,50,0.389,-0.164
Phase One,Arrival,Tumble,4,cheapest,14.6,20.8,1.11,7.5,50,0.292,-0.123
Phase One,Arrival,Zip,1,mean,112.5,95.8,4.37,57.4,100,1.125,0.167
Phase One,Arrival,Zip,2,mean,56.3,47.9,2.19,28.7,100,0.563,0.083
Phase One,Arrival,Zip,3,mean,37.5,31.9,1.46,19.1,100,0.375,0.056
Phase One,Arrival,Zip,4,mean,28.1,24.0,1.09,14.3,100,0.281,0.042
Phase One,Arrival,Zip,1,cheapest,110.6,83.0,4.37,55.9,100,1.106,0.276
Phase One,Arrival,Zip,2,cheapest,55.3,41.5,2.19,28.0,100,0.553,0.138
Phase One,Arrival,Zip,3,cheapest,36.9,27.7,1.46,18.6,100,0.369,0.092
Phase One,Arrival,Zip,4,cheapest,27.6,20.8,1.09,14.0,100,0.276,0.069
Phase One,Space,Chonky,1,mean,65.7,82.2,4.36,33.4,50,1.314,-0.331
Phase One,Space,Chonky,2,mean,32.9,41.1,2.18,16.7,50,0.657,-0.165
Phase One,Space,Chonky,3,mean,21.9,27.4,1.45,11.1,50,0.438,-0.110
Phase One,Space,Chonky,4,mean,16.4,20.6,1.09,8.3,50,0.329,-0.083
Phase One,Space,Chonky,1,cheapest,65.5,83.0,4.40,33.4,50,1.309,-0.351
Phase One,Space,Chonky,2,cheapest,32.7,41.5,2.20,16.7,50,0.655,-0.175
Phase One,Space,Chonky,3,cheapest,21.8,27.7,1.47,11.1,50,0.436,-0.117
Phase One,Space,Chonky,4,cheapest,16.4,20.8,1.10,8.3,50,0.327,-0.088
Phase One,Space,Cruz,1,mean,88.0,82.2,4.57,44.4,50,1.759,0.114
Phase One,Space,Cruz,2,mean,44.0,41.1,2.29,22.2,50,0.880,0.057
Phase One,Space,Cruz,3,mean,29.3,27.4,1.52,14.8,50,0.586,0.038
Phase One,Space,Cruz,4,mean,22.0,20.6,1.14,11.1,50,0.440,0.029
Phase One,Space,Cruz,1,cheapest,87.6,83.0,4.63,44.4,50,1.753,0.093
Phase One,Space,Cruz,2,cheapest,43.8,41.5,2.31,22.2,50,0.876,0.046
Phase One,Space,Cruz,3,cheapest,29.2,27.7,1.54,14.8,50,0.584,0.031
Phase One,Space,Cruz,4,cheapest,21.9,20.8,1.16,11.1,50,0.438,0.023
Phase One,Space,Howler,1,mean,177.8,82.2,4.39,89.5,125,1.422,0.764
Phase One,Space,Howler,2,mean,88.9,41.1,2.20,44.8,125,0.711,0.382
Phase One,Space,Howler,3,mean,59.3,27.4,1.46,29.8,125,0.474,0.255
Phase One,Space,Howler,4,mean,44.4,20.6,1.10,22.4,125,0.356,0.191
Phase One,Space,Howler,1,cheapest,177.8,83.0,4.43,89.5,125,1.422,0.758
Phase One,Space,Howler,2,cheapest,88.9,41.5,2.21,44.8,125,0.711,0.379
Phase One,Space,Howler,3,cheapest,59.3,27.7,1.48,29.8,125,0.474,0.253
Phase One,Space,Howler,4,cheapest,44.4,20.8,1.11,22.4,125,0.356,0.190
Phase One,Space,Sandwave,1,mean,63.9,82.2,4.68,33.5,75,0.851,-0.245
Phase One,Space,Sandwave,2,mean,31.9,41.1,2.34,16.7,75,0.426,-0.123
Phase One,Space,Sandwave,3,mean,21.3,27.4,1.56,11.2,75,0.284,-0.082
Phase One,Space,Sandwave,4,mean,16.0,20.6,1.17,8.4,75,0.213,-0.061
Phase One,Space,Sandwave,1,cheapest,60.9,83.0,4.63,31.1,75,0.812,-0.295
Phase One,Space,Sandwave,2,cheapest,30.4,41.5,2.31,15.5,75,0.406,-0.147
Phase One,Space,Sandwave,3,cheapest,20.3,27.7,1.54,10.4,75,0.271,-0.098
Phase One,Space,Sandwave,4,cheapest,15.2,20.8,1.16,7.8,75,0.203,-0.074
Phase One,Space,Squiggle,1,mean,48.4,82.2,4.62,25.4,50,0.968,-0.677
Phase One,Space,Squiggle,2,mean,24.2,41.1,2.31,12.7,50,0.484,-0.339
Phase One,Space,Squiggle,3,mean,16.1,27.4,1.54,8.5,50,0.323,-0.226
Phase One,Space,Squiggle,4,mean,12.1,20.6,1.15,6.3,50,0.242,-0.169
Phase One,Space,Squiggle,1,cheapest,46.1,83.0,4.60,23.7,50,0.923,-0.737
Phase One,Space,Squiggle,2,cheapest,23.1,41.5,2.30,11.8,50,0.461,-0.369
Phase One,Space,Squiggle,3,cheapest,15.4,27.7,1.53,7.9,50,0.308,-0.246
Phase One,Space,Squiggle,4,cheapest,11.5,20.8,1.15,5.9,50,0.231,-0.184
Phase One,Space,Swoop,1,mean,101.1,82.2,4.89,51.1,175,0.578,0.108
Phase One,Space,Swoop,2,mean,50.6,41.1,2.44,25.5,175,0.289,0.054
Phase One,Space,Swoop,3,mean,33.7,27.4,1.63,17.0,175,0.193,0.036
Phase One,Space,Swoop,4,mean,25.3,20.6,1.22,12.8,175,0.144,0.027
Phase One,Space,Swoop,1,cheapest,100.9,83.0,4.95,51.1,175,0.576,0.102
Phase One,Space,Swoop,2,cheapest,50.4,41.5,2.48,25.5,175,0.288,0.051
Phase One,Space,Swoop,3,cheapest,33.6,27.7,1.65,17.0,175,0.192,0.034
Phase One,Space,Swoop,4,cheapest,25.2,20.8,1.24,12.8,175,0.144,0.026
Phase One,Space,Tumble,1,mean,61.0,82.2,4.49,31.4,50,1.220,-0.425
Phase One,Space,Tumble,2,mean,30.5,41.1,2.24,15.7,50,0.610,-0.213
Phase One,Space,Tumble,3,mean,20.3,27.4,1.50,10.5,50,0.407,-0.142
Phase One,Space,Tumble,4,mean,15.2,20.6,1.12,7.9,50,0.305,-0.106
Phase One,Space,Tumble,1,cheapest,59.2,83.0,4.50,30.2,50,1.183,-0.477
Phase One,Space,Tumble,2,cheapest,29.6,41.5,2.25,15.1,50,0.592,-0.238
Phase One,Space,Tumble,3,cheapest,19.7,27.7,1.50,10.1,50,0.394,-0.159
Phase One,Space,Tumble,4,cheapest,14.8,20.8,1.13,7.6,50,0.296,-0.119
Phase One,Space,Zip,1,mean,112.6,82.2,4.39,56.7,100,1.126,0.303
Phase One,Space,Zip,2,mean,56.3,41.1,2.20,28.3,100,0.563,0.152
Phase One,Space,Zip,3,mean,37.5,27.4,1.46,18.9,100,0.375,0.101
Phase One,Space,Zip,4,mean,28.1,20.6,1.10,14.2,100,0.281,0.076
Phase One,Space,Zip,1,cheapest,111.9,83.0,4.42,56.6,100,1.119,0.289
Phase One,Space,Zip,2,cheapest,56.0,41.5,2.21,28.3,100,0.560,0.145
Phase One,Space,Zip,3,cheapest,37.3,27.7,1.47,18.9,100,0.373,0.096
Phase One,Space,Zip,4,cheapest,28.0,20.8,1.11,14.1,100,0.280,0.072
Phase One,Adventure Awaits,Chonky,1,mean,133.7,241.4,8.86,34.4,50,2.674,-2.154
Phase One,Adventure Awaits,Chonky,2,mean,66.9,120.7,4.43,17.2,50,1.337,-1.077
Phase One,Adventure Awaits,Chonky,3,mean,44.6,80.5,2.95,11.5,50,0.891,-0.718
Phase One,Adventure Awaits,Chonky,4,mean,33.4,60.4,2.22,8.6,50,0.669,-0.539
Phase One,Adventure Awaits,Chonky,1,cheapest,135.6,265.6,9.02,34.4,50,2.712,-2.600
Phase One,Adventure Awaits,Chonky,2,cheapest,67.8,132.8,4.51,17.2,50,1.356,-1.300
Phase One,Adventure Awaits,Chonky,3,cheapest,45.2,88.5,3.01,11.5,50,0.904,-0.867
Phase One,Adventure Awaits,Chonky,4,cheapest,33.9,66.4,2.26,8.6,50,0.678,-0.650
Phase One,Adventure Awaits,Cruz,1,mean,182.2,241.4,9.40,46.8,50,3.644,-1.185
Phase One,Adventure Awaits,Cruz,2,mean,91.1,120.7,4.70,23.4,50,1.822,-0.592
Phase One,Adventure Awaits,Cruz,3,mean,60.7,80.5,3.13,15.6,50,1.215,-0.395
Phase One,Adventure Awaits,Cruz,4,mean,45.6,60.4,2.35,11.7,50,0.911,-0.296
Phase One,Adventure Awaits,Cruz,1,cheapest,185.1,265.6,9.63,46.8,50,3.701,-1.611
Phase One,Adventure Awaits,Cruz,2,cheapest,92.5,132.8,4.81,23.4,50,1.851,-0.805
Phase One,Adventure Awaits,Cruz,3,cheapest,61.7,88.5,3.21,15.6,50,1.234,-0.537
Phase One,Adventure Awaits,Cruz,4,cheapest,46.3,66.4,2.41,11.7,50,0.925,-0.403
Phase One,Adventure Awaits,Howler,1,mean,364.1,241.4,8.97,92.6,125,2.913,0.981
Phase One,Adventure Awaits,Howler,2,mean,182.1,120.7,4.48,46.3,125,1.456,0.491
Phase One,Adventure Awaits,Howler,3,mean,121.4,80.5,2.99,30.9,125,0.971,0.327
Phase One,Adventure Awaits,Howler,4,mean,91.0,60.4,2.24,23.2,125,0.728,0.245
Phase One,Adventure Awaits,Howler,1,cheapest,368.6,265.6,9.11,92.6,125,2.949,0.824
Phase One,Adventure Awaits,Howler,2,cheapest,184.3,132.8,4.56,46.3,125,1.474,0.412
Phase One,Adventure Awaits,Howler,3,cheapest,122.9,88.5,3.04,30.9,125,0.983,0.275
Phase One,Adventure Awaits,Howler,4,cheapest,92.1,66.4,2.28,23.2,125,0.737,0.206
Phase One,Adventure Awaits,Sandwave,1,mean,136.6,241.4,9.74,35.6,75,1.821,-1.398
Phase One,Adventure Awaits,Sandwave,2,mean,68.3,120.7,4.87,17.8,75,0.910,-0.699
Phase One,Adventure Awaits,Sandwave,3,mean,45.5,80.5,3.25,11.9,75,0.607,-0.466
Phase One,Adventure Awaits,Sandwave,4,mean,34.1,60.4,2.43,8.9,75,0.455,-0.350
Phase One,Adventure Awaits,Sandwave,1,cheapest,132.5,265.6,9.69,33.6,75,1.767,-1.775
Phase One,Adventure Awaits,Sandwave,2,cheapest,66.2,132.8,4.85,16.8,75,0.883,-0.887
Phase One,Adventure Awaits,Sandwave,3,cheapest,44.2,88.5,3.23,11.2,75,0.589,-0.592
Phase One,Adventure Awaits,Sandwave,4,cheapest,33.1,66.4,2.42,8.4,75,0.442,-0.444
Phase One,Adventure Awaits,Squiggle,1,mean,103.7,241.4,9.53,27.1,50,2.074,-2.755
Phase One,Adventure Awaits,Squiggle,2,mean,51.8,120.7,4.77,13.5,50,1.037,-1.378
Phase One,Adventure Awaits,Squiggle,3,mean,34.6,80.5,3.18,9.0,50,0.691,-0.918
Phase One,Adventure Awaits,Squiggle,4,mean,25.9,60.4,2.38,6.8,50,0.518,-0.689
Phase One,Adventure Awaits,Squiggle,1,cheapest,101.1,265.6,9.58,25.8,50,2.022,-3.290
Phase One,Adventure Awaits,Squiggle,2,cheapest,50.6,132.8,4.79,12.9,50,1.011,-1.645
Phase One,Adventure Awaits,Squiggle,3,cheapest,33.7,88.5,3.19,8.6,50,0.674,-1.097
Phase One,Adventure Awaits,Squiggle,4,cheapest,25.3,66.4,2.40,6.4,50,0.506,-0.822
Phase One,Adventure Awaits,Swoop,1,mean,212.7,241.4,10.17,54.7,175,1.215,-0.164
Phase One,Adventure Awaits,Swoop,2,mean,106.3,120.7,5.08,27.4,175,0.608,-0.082
Phase One,Adventure Awaits,Swoop,3,mean,70.9,80.5,3.39,18.2,175,0.405,-0.055
Phase One,Adventure Awaits,Swoop,4,mean,53.2,60.4,2.54,13.7,175,0.304,-0.041
Phase One,Adventure Awaits,Swoop,1,cheapest,216.9,265.6,10.49,54.7,175,1.240,-0.278
Phase One,Adventure Awaits,Swoop,2,cheapest,108.5,132.8,5.24,27.4,175,0.620,-0.139
Phase One,Adventure Awaits,Swoop,3,cheapest,72.3,88.5,3.50,18.2,175,0.413,-0.093
Phase One,Adventure Awaits,Swoop,4,cheapest,54.2,66.4,2.62,13.7,175,0.310,-0.070
Phase One,Adventure Awaits,Tumble,1,mean,128.9,241.4,9.21,33.0,50,2.577,-2.252
Phase One,Adventure Awaits,Tumble,2,mean,64.4,120.7,4.61,16.5,50,1.289,-1.126
Phase One,Adventure Awaits,Tumble,3,mean,43.0,80.5,3.07,11.0,50,0.859,-0.751
Phase One,Adventure Awaits,Tumble,4,mean,32.2,60.4,2.30,8.3,50,0.644,-0.563
Phase One,Adventure Awaits,Tumble,1,cheapest,127.6,265.6,9.32,32.4,50,2.551,-2.761
Phase One,Adventure Awaits,Tumble,2,cheapest,63.8,132.8,4.66,16.2,50,1.276,-1.380
Phase One,Adventure Awaits,Tumble,3,cheapest,42.5,88.5,3.11,10.8,50,0.850,-0.920
Phase One,Adventure Awaits,Tumble,4,cheapest,31.9,66.4,2.33,8.1,50,0.638,-0.690
Phase One,Adventure Awaits,Zip,1,mean,231.7,241.4,8.96,58.9,100,2.317,-0.097
Phase One,Adventure Awaits,Zip,2,mean,115.8,120.7,4.48,29.5,100,1.158,-0.049
Phase One,Adventure Awaits,Zip,3,mean,77.2,80.5,2.99,19.6,100,0.772,-0.032
Phase One,Adventure Awaits,Zip,4,mean,57.9,60.4,2.24,14.7,100,0.579,-0.024
Phase One,Adventure Awaits,Zip,1,cheapest,233.7,265.6,9.11,58.9,100,2.337,-0.319
Phase One,Adventure Awaits,Zip,2,cheapest,116.8,132.8,4.55,29.5,100,1.168,-0.160
Phase One,Adventure Awaits,Zip,3,cheapest,77.9,88.5,3.04,19.6,100,0.779,-0.106
Phase One,Adventure Awaits,Zip,4,cheapest,58.4,66.4,2.28,14.7,100,0.584,-0.080
Phase One,A New Discovery,Chonky,1,mean,100.0,179.6,6.63,34.4,50,2.000,-1.592
Phase One,A New Discovery,Chonky,2,mean,50.0,89.8,3.31,17.2,50,1.000,-0.796
Phase One,A New Discovery,Chonky,3,mean,33.3,59.9,2.21,11.5,50,0.667,-0.531
Phase One,A New Discovery,Chonky,4,mean,25.0,44.9,1.66,8.6,50,0.500,-0.398
Phase One,A New Discovery,Chonky,1,cheapest,97.8,135.9,6.52,33.1,50,1.957,-0.761
Phase One,A New Discovery,Chonky,2,cheapest,48.9,68.0,3.26,16.6,50,0.978,-0.381
Phase One,A New Discovery,Chonky,3,cheapest,32.6,45.3,2.17,11.0,50,0.652,-0.254
Phase One,A New Discovery,Chonky,4,cheapest,24.5,34.0,1.63,8.3,50,0.489,-0.190
Phase One,A New Discovery,Cruz,1,mean,136.2,179.6,7.02,46.8,50,2.725,-0.867
Phase One,A New Discovery,Cruz,2,mean,68.1,89.8,3.51,23.4,50,1.362,-0.434
Phase One,A New Discovery,Cruz,3,mean,45.4,59.9,2.34,15.6,50,0.908,-0.289
Phase One,A New Discovery,Cruz,4,mean,34.1,44.9,1.76,11.7,50,0.681,-0.217
Phase One,A New Discovery,Cruz,1,cheapest,131.5,135.9,6.85,44.3,50,2.630,-0.088
Phase One,A New Discovery,Cruz,2,cheapest,65.7,68.0,3.42,22.2,50,1.315,-0.044
Phase One,A New Discovery,Cruz,3,cheapest,43.8,45.3,2.28,14.8,50,0.877,-0.029
Phase One,A New Discovery,Cruz,4,cheapest,32.9,34.0,1.71,11.1,50,0.657,-0.022
Phase One,A New Discovery,Howler,1,mean,272.5,179.6,6.71,92.6,125,2.180,0.743
Phase One,A New Discovery,Howler,2,mean,136.3,89.8,3.35,46.3,125,1.090,0.372
Phase One,A New Discovery,Howler,3,mean,90.8,59.9,2.24,30.9,125,0.727,0.248
Phase One,A New Discovery,Howler,4,mean,68.1,44.9,1.68,23.2,125,0.545,0.186
Phase One,A New Discovery,Howler,1,cheapest,266.3,135.9,6.59,89.3,125,2.130,1.043
Phase One,A New Discovery,Howler,2,cheapest,133.1,68.0,3.29,44.6,125,1.065,0.522
Phase One,A New Discovery,Howler,3,cheapest,88.8,45.3,2.20,29.8,125,0.710,0.348
Phase One,A New Discovery,Howler,4,cheapest,66.6,34.0,1.65,22.3,125,0.533,0.261
Phase One,A New Discovery,Sandwave,1,mean,102.6,179.6,7.30,37.9,75,1.368,-1.027
Phase One,A New Discovery,Sandwave,2,mean,51.3,89.8,3.65,19.0,75,0.684,-0.513
Phase One,A New Discovery,Sandwave,3,mean,34.2,59.9,2.43,12.6,75,0.456,-0.342
Phase One,A New Discovery,Sandwave,4,mean,25.6,44.9,1.82,9.5,75,0.342,-0.257
Phase One,A New Discovery,Sandwave,1,cheapest,96.1,135.9,7.04,32.6,75,1.281,-0.531
Phase One,A New Discovery,Sandwave,2,cheapest,48.1,68.0,3.52,16.3,75,0.641,-0.265
Phase One,A New Discovery,Sandwave,3,cheapest,32.0,45.3,2.35,10.9,75,0.427,-0.177
Phase One,A New Discovery,Sandwave,4,cheapest,24.0,34.0,1.76,8.1,75,0.320,-0.133
Phase One,A New Discovery,Squiggle,1,mean,77.8,179.6,7.12,28.8,50,1.555,-2.037
Phase One,A New Discovery,Squiggle,2,mean,38.9,89.8,3.56,14.4,50,0.778,-1.018
Phase One,A New Discovery,Squiggle,3,mean,25.9,59.9,2.37,9.6,50,0.518,-0.679
Phase One,A New Discovery,Squiggle,4,mean,19.4,44.9,1.78,7.2,50,0.389,-0.509
Phase One,A New Discovery,Squiggle,1,cheapest,72.5,135.9,6.88,24.7,50,1.450,-1.268
Phase One,A New Discovery,Squiggle,2,cheapest,36.2,68.0,3.44,12.3,50,0.725,-0.634
Phase One,A New Discovery,Squiggle,3,cheapest,24.2,45.3,2.29,8.2,50,0.483,-0.423
Phase One,A New Discovery,Squiggle,4,cheapest,18.1,34.0,1.72,6.2,50,0.362,-0.317
Phase One,A New Discovery,Swoop,1,mean,158.8,179.6,7.59,54.7,175,0.908,-0.119
Phase One,A New Discovery,Swoop,2,mean,79.4,89.8,3.79,27.4,175,0.454,-0.059
Phase One,A New Discovery,Swoop,3,mean,52.9,59.9,2.53,18.2,175,0.303,-0.040
Phase One,A New Discovery,Swoop,4,mean,39.7,44.9,1.90,13.7,175,0.227,-0.030
Phase One,A New Discovery,Swoop,1,cheapest,151.2,135.9,7.31,50.9,175,0.864,0.088
Phase One,A New Discovery,Swoop,2,cheapest,75.6,68.0,3.66,25.5,175,0.432,0.044
Phase One,A New Discovery,Swoop,3,cheapest,50.4,45.3,2.44,17.0,175,0.288,0.029
Phase One,A New Discovery,Swoop,4,cheapest,37.8,34.0,1.83,12.7,175,0.216,0.022
Phase One,A New Discovery,Tumble,1,mean,96.8,179.6,6.90,34.7,50,1.935,-1.657
Phase One,A New Discovery,Tumble,2,mean,48.4,89.8,3.45,17.3,50,0.968,-0.828
Phase One,A New Discovery,Tumble,3,mean,32.3,59.9,2.30,11.6,50,0.645,-0.552
Phase One,A New Discovery,Tumble,4,mean,24.2,44.9,1.72,8.7,50,0.484,-0.414
Phase One,A New Discovery,Tumble,1,cheapest,92.0,135.9,6.73,31.2,50,1.840,-0.878
Phase One,A New Discovery,Tumble,2,cheapest,46.0,68.0,3.37,15.6,50,0.920,-0.439
Phase One,A New Discovery,Tumble,3,cheapest,30.7,45.3,2.24,10.4,50,0.613,-0.293
Phase One,A New Discovery,Tumble,4,cheapest,23.0,34.0,1.68,7.8,50,0.460,-0.219
Phase One,A New Discovery,Zip,1,mean,173.5,179.6,6.71,59.3,100,1.735,-0.061
Phase One,A New Discovery,Zip,2,mean,86.8,89.8,3.35,29.7,100,0.868,-0.030
Phase One,A New Discovery,Zip,3,mean,57.8,59.9,2.24,19.8,100,0.578,-0.020
Phase One,A New Discovery,Zip,4,mean,43.4,44.9,1.68,14.8,100,0.434,-0.015
Phase One,A New Discovery,Zip,1,cheapest,168.8,135.9,6.58,56.8,100,1.688,0.329
Phase One,A New Discovery,Zip,2,cheapest,84.4,68.0,3.29,28.4,100,0.844,0.164
Phase One,A New Discovery,Zip,3,cheapest,56.3,45.3,2.19,18.9,100,0.563,0.110
Phase One,A New Discovery,Zip,4,cheapest,42.2,34.0,1.65,14.2,100,0.422,0.082
New World,Curiosities,Chonky,1,mean,102.3,254.3,6.78,37.6,50,2.046,-3.040
New World,Curiosities,Chonky,2,mean,51.1,127.2,3.39,18.8,50,1.023,-1.520
New World,Curiosities,Chonky,3,mean,34.1,84.8,2.26,12.5,50,0.682,-1.013
New World,Curiosities,Chonky,4,mean,25.6,63.6,1.70,9.4,50,0.511,-0.760
New World,Curiosities,Chonky,1,cheapest,97.3,135.9,6.49,33.0,50,1.947,-0.771
New World,Curiosities,Chonky,2,cheapest,48.7,68.0,3.25,16.5,50,0.973,-0.386
New World,Curiosities,Chonky,3,cheapest,32.4,45.3,2.16,11.0,50,0.649,-0.257
New World,Curiosities,Chonky,4,cheapest,24.3,34.0,1.62,8.2,50,0.487,-0.193
New World,Curiosities,Cruz,1,mean,142.2,254.3,7.28,53.9,50,2.843,-2.243
New World,Curiosities,Cruz,2,mean,71.1,127.2,3.64,26.9,50,1.422,-1.121
New World,Curiosities,Cruz,3,mean,47.4,84.8,2.43,18.0,50,0.948,-0.748
New World,Curiosities,Cruz,4,mean,35.5,63.6,1.82,13.5,50,0.711,-0.561
New World,Curiosities,Cruz,1,cheapest,130.6,135.9,6.80,44.0,50,2.611,-0.107
New World,Curiosities,Cruz,2,cheapest,65.3,68.0,3.40,22.0,50,1.306,-0.053
New World,Curiosities,Cruz,3,cheapest,43.5,45.3,2.27,14.7,50,0.870,-0.036
New World,Curiosities,Cruz,4,cheapest,32.6,34.0,1.70,11.0,50,0.653,-0.027
New World,Curiosities,Howler,1,mean,280.7,254.3,6.89,102.3,125,2.246,0.212
New World,Curiosities,Howler,2,mean,140.4,127.2,3.44,51.2,125,1.123,0.106
New World,Curiosities,Howler,3,mean,93.6,84.8,2.30,34.1,125,0.749,0.071
New World,Curiosities,Howler,4,mean,70.2,63.6,1.72,25.6,125,0.561,0.053
New World,Curiosities,Howler,1,cheapest,265.0,135.9,6.56,88.9,125,2.120,1.033
New World,Curiosities,Howler,2,cheapest,132.5,68.0,3.28,44.4,125,1.060,0.516
New World,Curiosities,Howler,3,cheapest,88.3,45.3,2.19,29.6,125,0.707,0.344
New World,Curiosities,Howler,4,cheapest,66.3,34.0,1.64,22.2,125,0.530,0.258
New World,Curiosities,Sandwave,1,mean,109.4,254.3,7.60,41.4,75,1.459,-1.932
New World,Curiosities,Sandwave,2,mean,54.7,127.2,3.80,20.7,75,0.730,-0.966
New World,Curiosities,Sandwave,3,mean,36.5,84.8,2.53,13.8,75,0.486,-0.644
New World,Curiosities,Sandwave,4,mean,27.4,63.6,1.90,10.3,75,0.365,-0.483
New World,Curiosities,Sandwave,1,cheapest,95.6,135.9,7.00,32.4,75,1.274,-0.538
New World,Curiosities,Sandwave,2,cheapest,47.8,68.0,3.50,16.2,75,0.637,-0.269
New World,Curiosities,Sandwave,3,cheapest,31.9,45.3,2.33,10.8,75,0.425,-0.179
New World,Curiosities,Sandwave,4,cheapest,23.9,34.0,1.75,8.1,75,0.319,-0.134
New World,Curiosities,Squiggle,1,mean,83.3,254.3,7.39,32.1,50,1.665,-3.421
New World,Curiosities,Squiggle,2,mean,41.6,127.2,3.69,16.1,50,0.833,-1.710
New World,Curiosities,Squiggle,3,mean,27.8,84.8,2.46,10.7,50,0.555,-1.140
New World,Curiosities,Squiggle,4,mean,20.8,63.6,1.85,8.0,50,0.416,-0.855
New World,Curiosities,Squiggle,1,cheapest,72.1,135.9,6.84,24.5,50,1.441,-1.277
New World,Curiosities,Squiggle,2,cheapest,36.0,68.0,3.42,12.3,50,0.721,-0.638
New World,Curiosities,Squiggle,3,cheapest,24.0,45.3,2.28,8.2,50,0.480,-0.426
New World,Curiosities,Squiggle,4,cheapest,18.0,34.0,1.71,6.1,50,0.360,-0.319
New World,Curiosities,Swoop,1,mean,168.6,254.3,7.99,66.0,175,0.963,-0.490
New World,Curiosities,Swoop,2,mean,84.3,127.2,4.00,33.0,175,0.482,-0.245
New World,Curiosities,Swoop,3,mean,56.2,84.8,2.66,22.0,175,0.321,-0.163
New World,Curiosities,Swoop,4,mean,42.2,63.6,2.00,16.5,175,0.241,-0.122
New World,Curiosities,Swoop,1,cheapest,149.8,135.9,7.24,50.4,175,0.856,0.079
New World,Curiosities,Swoop,2,cheapest,74.9,68.0,3.62,25.2,175,0.428,0.040
New World,Curiosities,Swoop,3,cheapest,49.9,45.3,2.41,16.8,175,0.285,0.026
New World,Curiosities,Swoop,4,cheapest,37.4,34.0,1.81,12.6,175,0.214,0.020
New World,Curiosities,Tumble,1,mean,102.5,254.3,7.12,39.0,50,2.050,-3.036
New World,Curiosities,Tumble,2,mean,51.3,127.2,3.56,19.5,50,1.025,-1.518
New World,Curiosities,Tumble,3,mean,34.2,84.8,2.37,13.0,50,0.683,-1.012
New World,Curiosities,Tumble,4,mean,25.6,63.6,1.78,9.8,50,0.513,-0.759
New World,Curiosities,Tumble,1,cheapest,91.5,135.9,6.70,31.0,50,1.831,-0.887
New World,Curiosities,Tumble,2,cheapest,45.8,68.0,3.35,15.5,50,0.915,-0.444
New World,Curiosities,Tumble,3,cheapest,30.5,45.3,2.23,10.3,50,0.610,-0.296
New World,Curiosities,Tumble,4,cheapest,22.9,34.0,1.67,7.8,50,0.458,-0.222
New World,Curiosities,Zip,1,mean,179.5,254.3,6.88,66.1,100,1.795,-0.748
New World,Curiosities,Zip,2,mean,89.8,127.2,3.44,33.0,100,0.898,-0.374
New World,Curiosities,Zip,3,mean,59.8,84.8,2.29,22.0,100,0.598,-0.249
New World,Curiosities,Zip,4,mean,44.9,63.6,1.72,16.5,100,0.449,-0.187
New World,Curiosities,Zip,1,cheapest,168.0,135.9,6.55,56.5,100,1.680,0.321
New World,Curiosities,Zip,2,cheapest,84.0,68.0,3.28,28.3,100,0.840,0.160
New World,Curiosities,Zip,3,cheapest,56.0,45.3,2.18,18.8,100,0.560,0.107
New World,Curiosities,Zip,4,cheapest,42.0,34.0,1.64,14.1,100,0.420,0.080
New World,Picking Up,Chonky,1,mean,104.2,338.0,6.87,38.4,50,2.085,-4.676
New World,Picking Up,Chonky,2,mean,52.1,169.0,3.44,19.2,50,1.042,-2.338
New World,Picking Up,Chonky,3,mean,34.7,112.7,2.29,12.8,50,0.695,-1.559
New World,Picking Up,Chonky,4,mean,26.1,84.5,1.72,9.6,50,0.521,-1.169
New World,Picking Up,Chonky,1,cheapest,98.2,169.9,6.55,33.4,50,1.965,-1.433
New World,Picking Up,Chonky,2,cheapest,49.1,84.9,3.28,16.7,50,0.982,-0.716
New World,Picking Up,Chonky,3,cheapest,32.7,56.6,2.18,11.1,50,0.655,-0.478
New World,Picking Up,Chonky,4,cheapest,24.6,42.5,1.64,8.3,50,0.491,-0.358
New World,Picking Up,Cruz,1,mean,149.1,338.0,7.47,57.9,50,2.981,-3.780
New World,Picking Up,Cruz,2,mean,74.5,169.0,3.73,29.0,50,1.491,-1.890
New World,Picking Up,Cruz,3,mean,49.7,112.7,2.49,19.3,50,0.994,-1.260
New World,Picking Up,Cruz,4,mean,37.3,84.5,1.87,14.5,50,0.745,-0.945
New World,Picking Up,Cruz,1,cheapest,133.3,169.9,6.91,45.1,50,2.666,-0.731
New World,Picking Up,Cruz,2,cheapest,66.7,84.9,3.46,22.5,50,1.333,-0.366
New World,Picking Up,Cruz,3,cheapest,44.4,56.6,2.30,15.0,50,0.889,-0.244
New World,Picking Up,Cruz,4,cheapest,33.3,42.5,1.73,11.3,50,0.667,-0.183
New World,Picking Up,Howler,1,mean,289.7,338.0,7.03,106.7,125,2.318,-0.387
New World,Picking Up,Howler,2,mean,144.8,169.0,3.52,53.4,125,1.159,-0.193
New World,Picking Up,Howler,3,mean,96.6,112.7,2.34,35.6,125,0.773,-0.129
New World,Picking Up,Howler,4,mean,72.4,84.5,1.76,26.7,125,0.579,-0.097
New World,Picking Up,Howler,1,cheapest,268.8,169.9,6.63,90.3,125,2.151,0.792
New World,Picking Up,Howler,2,cheapest,134.4,84.9,3.32,45.1,125,1.075,0.396
New World,Picking Up,Howler,3,cheapest,89.6,56.6,2.21,30.1,125,0.717,0.264
New World,Picking Up,Howler,4,cheapest,67.2,42.5,1.66,22.6,125,0.538,0.198
New World,Picking Up,Sandwave,1,mean,125.2,338.0,8.17,58.2,75,1.670,-2.837
New World,Picking Up,Sandwave,2,mean,62.6,169.0,4.09,29.1,75,0.835,-1.419
New World,Picking Up,Sandwave,3,mean,41.7,112.7,2.72,19.4,75,0.557,-0.946
New World,Picking Up,Sandwave,4,mean,31.3,84.5,2.04,14.5,75,0.417,-0.709
New World,Picking Up,Sandwave,1,cheapest,99.7,169.9,7.17,33.9,75,1.329,-0.936
New World,Picking Up,Sandwave,2,cheapest,49.8,84.9,3.58,16.9,75,0.664,-0.468
New World,Picking Up,Sandwave,3,cheapest,33.2,56.6,2.39,11.3,75,0.443,-0.312
New World,Picking Up,Sandwave,4,cheapest,24.9,42.5,1.79,8.5,75,0.332,-0.234
New World,Picking Up,Squiggle,1,mean,95.1,338.0,7.79,44.5,50,1.902,-4.858
New World,Picking Up,Squiggle,2,mean,47.6,169.0,3.89,22.3,50,0.951,-2.429
New World,Picking Up,Squiggle,3,mean,31.7,112.7,2.60,14.8,50,0.634,-1.619
New World,Picking Up,Squiggle,4,mean,23.8,84.5,1.95,11.1,50,0.476,-1.215
New World,Picking Up,Squiggle,1,cheapest,75.2,169.9,6.97,25.7,50,1.503,-1.894
New World,Picking Up,Squiggle,2,cheapest,37.6,84.9,3.48,12.9,50,0.752,-0.947
New World,Picking Up,Squiggle,3,cheapest,25.1,56.6,2.32,8.6,50,0.501,-0.631
New World,Picking Up,Squiggle,4,cheapest,18.8,42.5,1.74,6.4,50,0.376,-0.474
New World,Picking Up,Swoop,1,mean,180.4,338.0,8.32,73.0,175,1.031,-0.901
New World,Picking Up,Swoop,2,mean,90.2,169.0,4.16,36.5,175,0.515,-0.451
New World,Picking Up,Swoop,3,mean,60.1,112.7,2.77,24.3,175,0.344,-0.300
New World,Picking Up,Swoop,4,mean,45.1,84.5,2.08,18.2,175,0.258,-0.225
New World,Picking Up,Swoop,1,cheapest,154.4,169.9,7.42,52.1,175,0.882,-0.088
New World,Picking Up,Swoop,2,cheapest,77.2,84.9,3.71,26.1,175,0.441,-0.044
New World,Picking Up,Swoop,3,cheapest,51.5,56.6,2.47,17.4,175,0.294,-0.029
New World,Picking Up,Swoop,4,cheapest,38.6,42.5,1.86,13.0,175,0.221,-0.022
New World,Picking Up,Tumble,1,mean,113.4,338.0,7.38,49.5,50,2.267,-4.493
New World,Picking Up,Tumble,2,mean,56.7,169.0,3.69,24.8,50,1.134,-2.247
New World,Picking Up,Tumble,3,mean,37.8,112.7,2.46,16.5,50,0.756,-1.498
New World,Picking Up,Tumble,4,mean,28.3,84.5,1.84,12.4,50,0.567,-1.123
New World,Picking Up,Tumble,1,cheapest,94.8,169.9,6.81,32.2,50,1.895,-1.502
New World,Picking Up,Tumble,2,cheapest,47.4,84.9,3.40,16.1,50,0.948,-0.751
New World,Picking Up,Tumble,3,cheapest,31.6,56.6,2.27,10.7,50,0.632,-0.501
New World,Picking Up,Tumble,4,cheapest,23.7,42.5,1.70,8.1,50,0.474,-0.376
New World,Picking Up,Zip,1,mean,187.4,338.0,7.03,71.6,100,1.874,-1.506
New World,Picking Up,Zip,2,mean,93.7,169.0,3.52,35.8,100,0.937,-0.753
New World,Picking Up,Zip,3,mean,62.5,112.7,2.34,23.9,100,0.625,-0.502
New World,Picking Up,Zip,4,mean,46.9,84.5,1.76,17.9,100,0.469,-0.377
New World,Picking Up,Zip,1,cheapest,170.9,169.9,6.63,57.6,100,1.709,0.011
New World,Picking Up,Zip,2,cheapest,85.5,84.9,3.32,28.8,100,0.855,0.005
New World,Picking Up,Zip,3,cheapest,57.0,56.6,2.21,19.2,100,0.570,0.004
New World,Picking Up,Zip,4,cheapest,42.7,42.5,1.66,14.4,100,0.427,0.003
New World,Grand Entrance,Chonky,1,mean,104.8,317.0,6.96,40.2,50,2.095,-4.244
New World,Grand Entrance,Chonky,2,mean,52.4,158.5,3.48,20.1,50,1.048,-2.122
New World,Grand Entrance,Chonky,3,mean,34.9,105.7,2.32,13.4,50,0.698,-1.415
New World,Grand Entrance,Chonky,4,mean,26.2,79.2,1.74,10.1,50,0.524,-1.061
New World,Grand Entrance,Chonky,1,cheapest,96.0,81.5,6.37,32.3,50,1.919,0.289
New World,Grand Entrance,Chonky,2,cheapest,48.0,40.7,3.19,16.2,50,0.960,0.145
New World,Grand Entrance,Chonky,3,cheapest,32.0,27.2,2.12,10.8,50,0.640,0.096
New World,Grand Entrance,Chonky,4,cheapest,24.0,20.4,1.59,8.1,50,0.480,0.072
New World,Grand Entrance,Cruz,1,mean,148.0,317.0,7.56,59.7,50,2.961,-3.379
New World,Grand Entrance,Cruz,2,mean,74.0,158.5,3.78,29.9,50,1.480,-1.689
New World,Grand Entrance,Cruz,3,mean,49.3,105.7,2.52,19.9,50,0.987,-1.126
New World,Grand Entrance,Cruz,4,mean,37.0,79.2,1.89,14.9,50,0.740,-0.845
New World,Grand Entrance,Cruz,1,cheapest,126.6,81.5,6.61,42.5,50,2.531,0.902
New World,Grand Entrance,Cruz,2,cheapest,63.3,40.7,3.30,21.3,50,1.266,0.451
New World,Grand Entrance,Cruz,3,cheapest,42.2,27.2,2.20,14.2,50,0.844,0.301
New World,Grand Entrance,Cruz,4,cheapest,31.6,20.4,1.65,10.6,50,0.633,0.225
New World,Grand Entrance,Howler,1,mean,289.0,317.0,7.08,110.2,125,2.312,-0.224
New World,Grand Entrance,Howler,2,mean,144.5,158.5,3.54,55.1,125,1.156,-0.112
New World,Grand Entrance,Howler,3,mean,96.3,105.7,2.36,36.7,125,0.771,-0.075
New World,Grand Entrance,Howler,4,mean,72.3,79.2,1.77,27.6,125,0.578,-0.056
New World,Grand Entrance,Howler,1,cheapest,259.2,81.5,6.42,86.7,125,2.074,1.422
New World,Grand Entrance,Howler,2,cheapest,129.6,40.7,3.21,43.4,125,1.037,0.711
New World,Grand Entrance,Howler,3,cheapest,86.4,27.2,2.14,28.9,125,0.691,0.474
New World,Grand Entrance,Howler,4,cheapest,64.8,20.4,1.61,21.7,125,0.518,0.355
New World,Grand Entrance,Sandwave,1,mean,114.5,317.0,7.86,47.6,75,1.526,-2.700
New World,Grand Entrance,Sandwave,2,mean,57.2,158.5,3.93,23.8,75,0.763,-1.350
New World,Grand Entrance,Sandwave,3,mean,38.2,105.7,2.62,15.9,75,0.509,-0.900
New World,Grand Entrance,Sandwave,4,mean,28.6,79.2,1.97,11.9,75,0.382,-0.675
New World,Grand Entrance,Sandwave,1,cheapest,91.9,81.5,6.81,31.0,75,1.226,0.139
New World,Grand Entrance,Sandwave,2,cheapest,46.0,40.7,3.41,15.5,75,0.613,0.070
New World,Grand Entrance,Sandwave,3,cheapest,30.6,27.2,2.27,10.3,75,0.409,0.046
New World,Grand Entrance,Sandwave,4,cheapest,23.0,20.4,1.70,7.7,75,0.306,0.035
New World,Grand Entrance,Squiggle,1,mean,87.4,317.0,7.62,37.2,50,1.747,-4.592
New World,Grand Entrance,Squiggle,2,mean,43.7,158.5,3.81,18.6,50,0.874,-2.296
New World,Grand Entrance,Squiggle,3,mean,29.1,105.7,2.54,12.4,50,0.582,-1.531
New World,Grand Entrance,Squiggle,4,mean,21.8,79.2,1.91,9.3,50,0.437,-1.148
New World,Grand Entrance,Squiggle,1,cheapest,69.3,81.5,6.71,23.4,50,1.386,-0.244
New World,Grand Entrance,Squiggle,2,cheapest,34.6,40.7,3.35,11.7,50,0.693,-0.122
New World,Grand Entrance,Squiggle,3,cheapest,23.1,27.2,2.24,7.8,50,0.462,-0.081
New World,Grand Entrance,Squiggle,4,cheapest,17.3,20.4,1.68,5.9,50,0.346,-0.061
New World,Grand Entrance,Swoop,1,mean,178.1,317.0,8.42,75.3,175,1.018,-0.793
New World,Grand Entrance,Swoop,2,mean,89.1,158.5,4.21,37.7,175,0.509,-0.397
New World,Grand Entrance,Swoop,3,mean,59.4,105.7,2.81,25.1,175,0.339,-0.264
New World,Grand Entrance,Swoop,4,mean,44.5,79.2,2.10,18.8,175,0.254,-0.198
New World,Grand Entrance,Swoop,1,cheapest,143.2,81.5,6.94,48.1,175,0.818,0.353
New World,Grand Entrance,Swoop,2,cheapest,71.6,40.7,3.47,24.0,175,0.409,0.176
New World,Grand Entrance,Swoop,3,cheapest,47.7,27.2,2.31,16.0,175,0.273,0.118
New World,Grand Entrance,Swoop,4,cheapest,35.8,20.4,1.74,12.0,175,0.205,0.088
New World,Grand Entrance,Tumble,1,mean,107.3,317.0,7.34,44.3,50,2.145,-4.194
New World,Grand Entrance,Tumble,2,mean,53.6,158.5,3.67,22.2,50,1.073,-2.097
New World,Grand Entrance,Tumble,3,mean,35.8,105.7,2.45,14.8,50,0.715,-1.398
New World,Grand Entrance,Tumble,4,mean,26.8,79.2,1.83,11.1,50,0.536,-1.049
New World,Grand Entrance,Tumble,1,cheapest,87.8,81.5,6.54,29.6,50,1.755,0.126
New World,Grand Entrance,Tumble,2,cheapest,43.9,40.7,3.27,14.8,50,0.878,0.063
New World,Grand Entrance,Tumble,3,cheapest,29.3,27.2,2.18,9.9,50,0.585,0.042
New World,Grand Entrance,Tumble,4,cheapest,21.9,20.4,1.64,7.4,50,0.439,0.031
New World,Grand Entrance,Zip,1,mean,185.3,317.0,7.07,71.9,100,1.853,-1.316
New World,Grand Entrance,Zip,2,mean,92.7,158.5,3.54,35.9,100,0.927,-0.658
New World,Grand Entrance,Zip,3,mean,61.8,105.7,2.36,24.0,100,0.618,-0.439
New World,Grand Entrance,Zip,4,mean,46.3,79.2,1.77,18.0,100,0.463,-0.329
New World,Grand Entrance,Zip,1,cheapest,163.8,81.5,6.42,54.9,100,1.638,0.823
New World,Grand Entrance,Zip,2,cheapest,81.9,40.7,3.21,27.5,100,0.819,0.412
New World,Grand Entrance,Zip,3,cheapest,54.6,27.2,2.14,18.3,100,0.546,0.274
New World,Grand Entrance,Zip,4,cheapest,40.9,20.4,1.60,13.7,100,0.409,0.206
New World,The View,Chonky,1,mean,137.8,406.6,9.13,38.1,50,2.755,-5.376
New World,The View,Chonky,2,mean,68.9,203.3,4.57,19.1,50,1.378,-2.688
New World,The View,Chonky,3,mean,45.9,135.5,3.04,12.7,50,0.918,-1.792
New World,The View,Chonky,4,mean,34.4,101.6,2.28,9.5,50,0.689,-1.344
New World,The View,Chonky,1,cheapest,129.7,163.0,8.57,32.8,50,2.593,-0.666
New World,The View,Chonky,2,cheapest,64.8,81.5,4.29,16.4,50,1.297,-0.333
New World,The View,Chonky,3,cheapest,43.2,54.3,2.86,10.9,50,0.864,-0.222
New World,The View,Chonky,4,cheapest,32.4,40.7,2.14,8.2,50,0.648,-0.167
New World,The View,Cruz,1,mean,194.5,406.6,9.87,56.6,50,3.890,-4.242
New World,The View,Cruz,2,mean,97.3,203.3,4.94,28.3,50,1.945,-2.121
New World,The View,Cruz,3,mean,64.8,135.5,3.29,18.9,50,1.297,-1.414
New World,The View,Cruz,4,mean,48.6,101.6,2.47,14.1,50,0.973,-1.060
New World,The View,Cruz,1,cheapest,173.4,163.0,8.95,43.7,50,3.469,0.210
New World,The View,Cruz,2,cheapest,86.7,81.5,4.47,21.9,50,1.734,0.105
New World,The View,Cruz,3,cheapest,57.8,54.3,2.98,14.6,50,1.156,0.070
New World,The View,Cruz,4,cheapest,43.4,40.7,2.24,10.9,50,0.867,0.052
New World,The View,Howler,1,mean,381.1,406.6,9.31,105.6,125,3.049,-0.204
New World,The View,Howler,2,mean,190.6,203.3,4.65,52.8,125,1.525,-0.102
New World,The View,Howler,3,mean,127.0,135.5,3.10,35.2,125,1.016,-0.068
New World,The View,Howler,4,mean,95.3,101.6,2.33,26.4,125,0.762,-0.051
New World,The View,Howler,1,cheapest,351.7,163.0,8.67,88.3,125,2.814,1.510
New World,The View,Howler,2,cheapest,175.9,81.5,4.33,44.1,125,1.407,0.755
New World,The View,Howler,3,cheapest,117.2,54.3,2.89,29.4,125,0.938,0.503
New World,The View,Howler,4,cheapest,87.9,40.7,2.17,22.1,125,0.703,0.377
New World,The View,Sandwave,1,mean,154.9,406.6,10.48,50.3,75,2.066,-3.355
New World,The View,Sandwave,2,mean,77.5,203.3,5.24,25.2,75,1.033,-1.678
New World,The View,Sandwave,3,mean,51.6,135.5,3.49,16.8,75,0.689,-1.118
New World,The View,Sandwave,4,mean,38.7,101.6,2.62,12.6,75,0.516,-0.839
New World,The View,Sandwave,1,cheapest,131.3,163.0,9.40,33.2,75,1.751,-0.422
New World,The View,Sandwave,2,cheapest,65.6,81.5,4.70,16.6,75,0.875,-0.211
New World,The View,Sandwave,3,cheapest,43.8,54.3,3.13,11.1,75,0.584,-0.141
New World,The View,Sandwave,4,cheapest,32.8,40.7,2.35,8.3,75,0.438,-0.106
New World,The View,Squiggle,1,mean,117.6,406.6,10.05,38.5,50,2.353,-5.779
New World,The View,Squiggle,2,mean,58.8,203.3,5.03,19.3,50,1.176,-2.890
New World,The View,Squiggle,3,mean,39.2,135.5,3.35,12.8,50,0.784,-1.926
New World,The View,Squiggle,4,mean,29.4,101.6,2.51,9.6,50,0.588,-1.445
New World,The View,Squiggle,1,cheapest,99.1,163.0,9.18,25.1,50,1.982,-1.277
New World,The View,Squiggle,2,cheapest,49.6,81.5,4.59,12.6,50,0.991,-0.638
New World,The View,Squiggle,3,cheapest,33.0,54.3,3.06,8.4,50,0.661,-0.426
New World,The View,Squiggle,4,cheapest,24.8,40.7,2.29,6.3,50,0.496,-0.319
New World,The View,Swoop,1,mean,233.1,406.6,10.93,70.5,175,1.332,-0.991
New World,The View,Swoop,2,mean,116.5,203.3,5.47,35.2,175,0.666,-0.496
New World,The View,Swoop,3,mean,77.7,135.5,3.64,23.5,175,0.444,-0.330
New World,The View,Swoop,4,mean,58.3,101.6,2.73,17.6,175,0.333,-0.248
New World,The View,Swoop,1,cheapest,198.6,163.0,9.50,50.0,175,1.135,0.204
New World,The View,Swoop,2,cheapest,99.3,81.5,4.75,25.0,175,0.567,0.102
New World,The View,Swoop,3,cheapest,66.2,54.3,3.17,16.7,175,0.378,0.068
New World,The View,Swoop,4,cheapest,49.7,40.7,2.37,12.5,175,0.284,0.051
New World,The View,Tumble,1,mean,143.8,406.6,9.68,45.5,50,2.877,-5.255
New World,The View,Tumble,2,mean,71.9,203.3,4.84,22.7,50,1.438,-2.627
New World,The View,Tumble,3,mean,47.9,135.5,3.23,15.2,50,0.959,-1.752
New World,The View,Tumble,4,mean,36.0,101.6,2.42,11.4,50,0.719,-1.314
New World,The View,Tumble,1,cheapest,123.4,163.0,8.89,31.2,50,2.467,-0.792
New World,The View,Tumble,2,cheapest,61.7,81.5,4.44,15.6,50,1.234,-0.396
New World,The View,Tumble,3,cheapest,41.1,54.3,2.96,10.4,50,0.822,-0.264
New World,The View,Tumble,4,cheapest,30.8,40.7,2.22,7.8,50,0.617,-0.198
New World,The View,Zip,1,mean,245.1,406.6,9.30,69.8,100,2.451,-1.615
New World,The View,Zip,2,mean,122.6,203.3,4.65,34.9,100,1.226,-0.807
New World,The View,Zip,3,mean,81.7,135.5,3.10,23.3,100,0.817,-0.538
New World,The View,Zip,4,mean,61.3,101.6,2.33,17.5,100,0.613,-0.404
New World,The View,Zip,1,cheapest,223.5,163.0,8.66,56.2,100,2.235,0.606
New World,The View,Zip,2,cheapest,111.8,81.5,4.33,28.1,100,1.118,0.303
New World,The View,Zip,3,cheapest,74.5,54.3,2.89,18.7,100,0.745,0.202
New World,The View,Zip,4,cheapest,55.9,40.7,2.17,14.1,100,0.559,0.151
New World,Reminisce,Chonky,1,mean,105.3,354.7,6.98,38.1,50,2.106,-4.989
New World,Reminisce,Chonky,2,mean,52.7,177.4,3.49,19.1,50,1.053,-2.494
New World,Reminisce,Chonky,3,mean,35.1,118.2,2.33,12.7,50,0.702,-1.663
New World,Reminisce,Chonky,4,mean,26.3,88.7,1.75,9.5,50,0.527,-1.247
New World,Reminisce,Chonky,1,cheapest,97.0,122.2,6.44,32.8,50,1.940,-0.505
New World,Reminisce,Chonky,2,cheapest,48.5,61.1,3.22,16.4,50,0.970,-0.252
New World,Reminisce,Chonky,3,cheapest,32.3,40.7,2.15,10.9,50,0.647,-0.168
New World,Reminisce,Chonky,4,cheapest,24.2,30.6,1.61,8.2,50,0.485,-0.126
New World,Reminisce,Cruz,1,mean,150.7,354.7,7.62,56.7,50,3.014,-4.081
New World,Reminisce,Cruz,2,mean,75.3,177.4,3.81,28.3,50,1.507,-2.041
New World,Reminisce,Cruz,3,mean,50.2,118.2,2.54,18.9,50,1.005,-1.360
New World,Reminisce,Cruz,4,mean,37.7,88.7,1.91,14.2,50,0.753,-1.020
New World,Reminisce,Cruz,1,cheapest,130.0,122.2,6.72,43.8,50,2.599,0.155
New World,Reminisce,Cruz,2,cheapest,65.0,61.1,3.36,21.9,50,1.300,0.077
New World,Reminisce,Cruz,3,cheapest,43.3,40.7,2.24,14.6,50,0.866,0.052
New World,Reminisce,Cruz,4,cheapest,32.5,30.6,1.68,11.0,50,0.650,0.039
New World,Reminisce,Howler,1,mean,292.5,354.7,7.13,105.7,125,2.340,-0.498
New World,Reminisce,Howler,2,mean,146.3,177.4,3.57,52.9,125,1.170,-0.249
New World,Reminisce,Howler,3,mean,97.5,118.2,2.38,35.2,125,0.780,-0.166
New World,Reminisce,Howler,4,mean,73.1,88.7,1.78,26.4,125,0.585,-0.124
New World,Reminisce,Howler,1,cheapest,263.7,122.2,6.51,88.4,125,2.110,1.132
New World,Reminisce,Howler,2,cheapest,131.9,61.1,3.25,44.2,125,1.055,0.566
New World,Reminisce,Howler,3,cheapest,87.9,40.7,2.17,29.5,125,0.703,0.377
New World,Reminisce,Howler,4,cheapest,65.9,30.6,1.63,22.1,125,0.527,0.283
New World,Reminisce,Sandwave,1,mean,121.3,354.7,8.10,50.4,75,1.617,-3.113
New World,Reminisce,Sandwave,2,mean,60.6,177.4,4.05,25.2,75,0.808,-1.557
New World,Reminisce,Sandwave,3,mean,40.4,118.2,2.70,16.8,75,0.539,-1.038
New World,Reminisce,Sandwave,4,mean,30.3,88.7,2.02,12.6,75,0.404,-0.778
New World,Reminisce,Sandwave,1,cheapest,98.2,122.2,7.06,33.2,75,1.310,-0.320
New World,Reminisce,Sandwave,2,cheapest,49.1,61.1,3.53,16.6,75,0.655,-0.160
New World,Reminisce,Sandwave,3,cheapest,32.7,40.7,2.35,11.1,75,0.437,-0.107
New World,Reminisce,Sandwave,4,cheapest,24.6,30.6,1.77,8.3,75,0.327,-0.080
New World,Reminisce,Squiggle,1,mean,92.3,354.7,7.76,38.6,50,1.846,-5.249
New World,Reminisce,Squiggle,2,mean,46.1,177.4,3.88,19.3,50,0.923,-2.625
New World,Reminisce,Squiggle,3,mean,30.8,118.2,2.59,12.9,50,0.615,-1.750
New World,Reminisce,Squiggle,4,mean,23.1,88.7,1.94,9.6,50,0.461,-1.312
New World,Reminisce,Squiggle,1,cheapest,74.1,122.2,6.90,25.2,50,1.482,-0.963
New World,Reminisce,Squiggle,2,cheapest,37.0,61.1,3.45,12.6,50,0.741,-0.481
New World,Reminisce,Squiggle,3,cheapest,24.7,40.7,2.30,8.4,50,0.494,-0.321
New World,Reminisce,Squiggle,4,cheapest,18.5,30.6,1.72,6.3,50,0.370,-0.241
New World,Reminisce,Swoop,1,mean,182.7,354.7,8.53,70.6,175,1.044,-0.983
New World,Reminisce,Swoop,2,mean,91.3,177.4,4.27,35.3,175,0.522,-0.492
New World,Reminisce,Swoop,3,mean,60.9,118.2,2.84,23.5,175,0.348,-0.328
New World,Reminisce,Swoop,4,mean,45.7,88.7,2.13,17.7,175,0.261,-0.246
New World,Reminisce,Swoop,1,cheapest,149.0,122.2,7.14,50.1,175,0.851,0.153
New World,Reminisce,Swoop,2,cheapest,74.5,61.1,3.57,25.1,175,0.426,0.076
New World,Reminisce,Swoop,3,cheapest,49.7,40.7,2.38,16.7,175,0.284,0.051
New World,Reminisce,Swoop,4,cheapest,37.2,30.6,1.78,12.5,175,0.213,0.038
New World,Reminisce,Tumble,1,mean,112.1,354.7,7.44,45.5,50,2.243,-4.852
New World,Reminisce,Tumble,2,mean,56.1,177.4,3.72,22.8,50,1.121,-2.426
New World,Reminisce,Tumble,3,mean,37.4,118.2,2.48,15.2,50,0.748,-1.617
New World,Reminisce,Tumble,4,mean,28.0,88.7,1.86,11.4,50,0.561,-1.213
New World,Reminisce,Tumble,1,cheapest,92.3,122.2,6.67,31.2,50,1.845,-0.599
New World,Reminisce,Tumble,2,cheapest,46.1,61.1,3.34,15.6,50,0.923,-0.299
New World,Reminisce,Tumble,3,cheapest,30.8,40.7,2.22,10.4,50,0.615,-0.200
New World,Reminisce,Tumble,4,cheapest,23.1,30.6,1.67,7.8,50,0.461,-0.150
New World,Reminisce,Zip,1,mean,188.6,354.7,7.13,69.9,100,1.886,-1.661
New World,Reminisce,Zip,2,mean,94.3,177.4,3.56,35.0,100,0.943,-0.831
New World,Reminisce,Zip,3,mean,62.9,118.2,2.38,23.3,100,0.629,-0.554
New World,Reminisce,Zip,4,mean,47.2,88.7,1.78,17.5,100,0.472,-0.415
New World,Reminisce,Zip,1,cheapest,167.5,122.2,6.51,56.3,100,1.675,0.453
New World,Reminisce,Zip,2,cheapest,83.7,61.1,3.25,28.2,100,0.837,0.226
New World,Reminisce,Zip,3,cheapest,55.8,40.7,2.17,18.8,100,0.558,0.151
New World,Reminisce,Zip,4,cheapest,41.9,30.6,1.63,14.1,100,0.419,0.113
Somnambulist Station,Switchyard,Chonky,1,mean,161.7,167.0,10.75,33.6,50,3.233,-0.107
Somnambulist Station,Switchyard,Chonky,2,mean,80.8,83.5,5.38,16.8,50,1.617,-0.054
Somnambulist Station,Switchyard,Chonky,3,mean,53.9,55.7,3.58,11.2,50,1.078,-0.036
Somnambulist Station,Switchyard,Chonky,4,mean,40.4,41.8,2.69,8.4,50,0.808,-0.027
Somnambulist Station,Switchyard,Chonky,1,cheapest,159.4,91.5,10.64,32.1,50,3.188,1.358
Somnambulist Station,Switchyard,Chonky,2,cheapest,79.7,45.8,5.32,16.0,50,1.594,0.679
Somnambulist Station,Switchyard,Chonky,3,cheapest,53.1,30.5,3.55,10.7,50,1.063,0.453
Somnambulist Station,Switchyard,Chonky,4,cheapest,39.9,22.9,2.66,8.0,50,0.797,0.340
Somnambulist Station,Switchyard,Cruz,1,mean,213.2,167.0,11.19,46.0,50,4.264,0.924
Somnambulist Station,Switchyard,Cruz,2,mean,106.6,83.5,5.60,23.0,50,2.132,0.462
Somnambulist Station,Switchyard,Cruz,3,mean,71.1,55.7,3.73,15.3,50,1.421,0.308
Somnambulist Station,Switchyard,Cruz,4,mean,53.3,41.8,2.80,11.5,50,1.066,0.231
Somnambulist Station,Switchyard,Cruz,1,cheapest,206.7,91.5,10.99,41.5,50,4.134,2.304
Somnambulist Station,Switchyard,Cruz,2,cheapest,103.4,45.8,5.50,20.8,50,2.067,1.152
Somnambulist Station,Switchyard,Cruz,3,cheapest,68.9,30.5,3.66,13.8,50,1.378,0.768
Somnambulist Station,Switchyard,Cruz,4,cheapest,51.7,22.9,2.75,10.4,50,1.034,0.576
Somnambulist Station,Switchyard,Howler,1,mean,435.6,167.0,10.82,91.2,125,3.484,2.148
Somnambulist Station,Switchyard,Howler,2,mean,217.8,83.5,5.41,45.6,125,1.742,1.074
Somnambulist Station,Switchyard,Howler,3,mean,145.2,55.7,3.61,30.4,125,1.161,0.716
Somnambulist Station,Switchyard,Howler,4,mean,108.9,41.8,2.70,22.8,125,0.871,0.537
Somnambulist Station,Switchyard,Howler,1,cheapest,427.0,91.5,10.67,85.6,125,3.416,2.684
Somnambulist Station,Switchyard,Howler,2,cheapest,213.5,45.8,5.33,42.8,125,1.708,1.342
Somnambulist Station,Switchyard,Howler,3,cheapest,142.3,30.5,3.56,28.5,125,1.139,0.895
Somnambulist Station,Switchyard,Howler,4,cheapest,106.8,22.9,2.67,21.4,125,0.854,0.671
Somnambulist Station,Switchyard,Sandwave,1,mean,149.3,167.0,11.30,37.5,75,1.991,-0.236
Somnambulist Station,Switchyard,Sandwave,2,mean,74.7,83.5,5.65,18.8,75,0.996,-0.118
Somnambulist Station,Switchyard,Sandwave,3,mean,49.8,55.7,3.77,12.5,75,0.664,-0.079
Somnambulist Station,Switchyard,Sandwave,4,mean,37.3,41.8,2.83,9.4,75,0.498,-0.059
Somnambulist Station,Switchyard,Sandwave,1,cheapest,137.7,91.5,10.89,27.7,75,1.836,0.616
Somnambulist Station,Switchyard,Sandwave,2,cheapest,68.8,45.8,5.44,13.9,75,0.918,0.308
Somnambulist Station,Switchyard,Sandwave,3,cheapest,45.9,30.5,3.63,9.2,75,0.612,0.205
Somnambulist Station,Switchyard,Sandwave,4,cheapest,34.4,22.9,2.72,6.9,75,0.459,0.154
Somnambulist Station,Switchyard,Squiggle,1,mean,112.9,167.0,11.21,28.5,50,2.258,-1.083
Somnambulist Station,Switchyard,Squiggle,2,mean,56.4,83.5,5.61,14.3,50,1.129,-0.541
Somnambulist Station,Switchyard,Squiggle,3,mean,37.6,55.7,3.74,9.5,50,0.753,-0.361
Somnambulist Station,Switchyard,Squiggle,4,mean,28.2,41.8,2.80,7.1,50,0.564,-0.271
Somnambulist Station,Switchyard,Squiggle,1,cheapest,103.9,91.5,10.91,21.0,50,2.077,0.247
Somnambulist Station,Switchyard,Squiggle,2,cheapest,51.9,45.8,5.45,10.5,50,1.039,0.124
Somnambulist Station,Switchyard,Squiggle,3,cheapest,34.6,30.5,3.64,7.0,50,0.692,0.082
Somnambulist Station,Switchyard,Squiggle,4,cheapest,26.0,22.9,2.73,5.2,50,0.519,0.062
Somnambulist Station,Switchyard,Swoop,1,mean,241.8,167.0,11.83,53.7,175,1.382,0.427
Somnambulist Station,Switchyard,Swoop,2,mean,120.9,83.5,5.92,26.8,175,0.691,0.214
Somnambulist Station,Switchyard,Swoop,3,mean,80.6,55.7,3.94,17.9,175,0.461,0.142
Somnambulist Station,Switchyard,Swoop,4,mean,60.5,41.8,2.96,13.4,175,0.345,0.107
Somnambulist Station,Switchyard,Swoop,1,cheapest,231.1,91.5,11.50,46.4,175,1.321,0.798
Somnambulist Station,Switchyard,Swoop,2,cheapest,115.6,45.8,5.75,23.2,175,0.660,0.399
Somnambulist Station,Switchyard,Swoop,3,cheapest,77.0,30.5,3.83,15.5,175,0.440,0.266
Somnambulist Station,Switchyard,Swoop,4,cheapest,57.8,22.9,2.87,11.6,175,0.330,0.199
Somnambulist Station,Switchyard,Tumble,1,mean,144.8,167.0,10.98,34.4,50,2.895,-0.446
Somnambulist Station,Switchyard,Tumble,2,mean,72.4,83.5,5.49,17.2,50,1.448,-0.223
Somnambulist Station,Switchyard,Tumble,3,mean,48.3,55.7,3.66,11.5,50,0.965,-0.149
Somnambulist Station,Switchyard,Tumble,4,mean,36.2,41.8,2.75,8.6,50,0.724,-0.111
Somnambulist Station,Switchyard,Tumble,1,cheapest,135.9,91.5,10.76,27.4,50,2.719,0.889
Somnambulist Station,Switchyard,Tumble,2,cheapest,68.0,45.8,5.38,13.7,50,1.359,0.444
Somnambulist Station,Switchyard,Tumble,3,cheapest,45.3,30.5,3.59,9.1,50,0.906,0.296
Somnambulist Station,Switchyard,Tumble,4,cheapest,34.0,22.9,2.69,6.8,50,0.680,0.222
Somnambulist Station,Switchyard,Zip,1,mean,274.5,167.0,10.81,58.7,100,2.745,1.074
Somnambulist Station,Switchyard,Zip,2,mean,137.2,83.5,5.41,29.4,100,1.372,0.537
Somnambulist Station,Switchyard,Zip,3,mean,91.5,55.7,3.60,19.6,100,0.915,0.358
Somnambulist Station,Switchyard,Zip,4,mean,68.6,41.8,2.70,14.7,100,0.686,0.269
Somnambulist Station,Switchyard,Zip,1,cheapest,267.3,91.5,10.67,53.6,100,2.673,1.758
Somnambulist Station,Switchyard,Zip,2,cheapest,133.6,45.8,5.33,26.8,100,1.336,0.879
Somnambulist Station,Switchyard,Zip,3,cheapest,89.1,30.5,3.56,17.9,100,0.891,0.586
Somnambulist Station,Switchyard,Zip,4,cheapest,66.8,22.9,2.67,13.4,100,0.668,0.439
Somnambulist Station,Last Light Boogie,Chonky,1,mean,196.6,300.5,13.07,34.6,50,3.933,-2.077
Somnambulist Station,Last Light Boogie,Chonky,2,mean,98.3,150.2,6.53,17.3,50,1.966,-1.039
Somnambulist Station,Last Light Boogie,Chonky,3,mean,65.5,100.2,4.36,11.5,50,1.311,-0.692
Somnambulist Station,Last Light Boogie,Chonky,4,mean,49.2,75.1,3.27,8.7,50,0.983,-0.519
Somnambulist Station,Last Light Boogie,Chonky,1,cheapest,192.5,161.1,12.85,32.7,50,3.850,0.628
Somnambulist Station,Last Light Boogie,Chonky,2,cheapest,96.2,80.6,6.42,16.4,50,1.925,0.314
Somnambulist Station,Last Light Boogie,Chonky,3,cheapest,64.2,53.7,4.28,10.9,50,1.283,0.209
Somnambulist Station,Last Light Boogie,Chonky,4,cheapest,48.1,40.3,3.21,8.2,50,0.962,0.157
Somnambulist Station,Last Light Boogie,Cruz,1,mean,264.1,300.5,13.73,47.3,50,5.283,-0.727
Somnambulist Station,Last Light Boogie,Cruz,2,mean,132.1,150.2,6.86,23.7,50,2.641,-0.364
Somnambulist Station,Last Light Boogie,Cruz,3,mean,88.0,100.2,4.58,15.8,50,1.761,-0.242
Somnambulist Station,Last Light Boogie,Cruz,4,mean,66.0,75.1,3.43,11.8,50,1.321,-0.182
Somnambulist Station,Last Light Boogie,Cruz,1,cheapest,252.1,161.1,13.33,43.4,50,5.042,1.820
Somnambulist Station,Last Light Boogie,Cruz,2,cheapest,126.1,80.6,6.66,21.7,50,2.521,0.910
Somnambulist Station,Last Light Boogie,Cruz,3,cheapest,84.0,53.7,4.44,14.5,50,1.681,0.607
Somnambulist Station,Last Light Boogie,Cruz,4,cheapest,63.0,40.3,3.33,10.9,50,1.261,0.455
Somnambulist Station,Last Light Boogie,Howler,1,mean,533.9,300.5,13.19,93.5,125,4.271,1.867
Somnambulist Station,Last Light Boogie,Howler,2,mean,266.9,150.2,6.60,46.7,125,2.136,0.934
Somnambulist Station,Last Light Boogie,Howler,3,mean,178.0,100.2,4.40,31.2,125,1.424,0.622
Somnambulist Station,Last Light Boogie,Howler,4,mean,133.5,75.1,3.30,23.4,125,1.068,0.467
Somnambulist Station,Last Light Boogie,Howler,1,cheapest,517.9,161.1,12.90,88.0,125,4.143,2.854
Somnambulist Station,Last Light Boogie,Howler,2,cheapest,258.9,80.6,6.45,44.0,125,2.072,1.427
Somnambulist Station,Last Light Boogie,Howler,3,cheapest,172.6,53.7,4.30,29.3,125,1.381,0.951
Somnambulist Station,Last Light Boogie,Howler,4,cheapest,129.5,40.3,3.23,22.0,125,1.036,0.714
Somnambulist Station,Last Light Boogie,Sandwave,1,mean,193.8,300.5,14.13,39.8,75,2.584,-1.423
Somnambulist Station,Last Light Boogie,Sandwave,2,mean,96.9,150.2,7.06,19.9,75,1.292,-0.711
Somnambulist Station,Last Light Boogie,Sandwave,3,mean,64.6,100.2,4.71,13.3,75,0.861,-0.474
Somnambulist Station,Last Light Boogie,Sandwave,4,mean,48.4,75.1,3.53,10.0,75,0.646,-0.356
Somnambulist Station,Last Light Boogie,Sandwave,1,cheapest,172.3,161.1,13.32,31.2,75,2.297,0.149
Somnambulist Station,Last Light Boogie,Sandwave,2,cheapest,86.1,80.6,6.66,15.6,75,1.148,0.074
Somnambulist Station,Last Light Boogie,Sandwave,3,cheapest,57.4,53.7,4.44,10.4,75,0.766,0.050
Somnambulist Station,Last Light Boogie,Sandwave,4,cheapest,43.1,40.3,3.33,7.8,75,0.574,0.037
Somnambulist Station,Last Light Boogie,Squiggle,1,mean,146.7,300.5,13.88,30.3,50,2.935,-3.075
Somnambulist Station,Last Light Boogie,Squiggle,2,mean,73.4,150.2,6.94,15.1,50,1.467,-1.538
Somnambulist Station,Last Light Boogie,Squiggle,3,mean,48.9,100.2,4.63,10.1,50,0.978,-1.025
Somnambulist Station,Last Light Boogie,Squiggle,4,mean,36.7,75.1,3.47,7.6,50,0.734,-0.769
Somnambulist Station,Last Light Boogie,Squiggle,1,cheapest,130.1,161.1,13.27,23.7,50,2.602,-0.620
Somnambulist Station,Last Light Boogie,Squiggle,2,cheapest,65.0,80.6,6.63,11.9,50,1.301,-0.310
Somnambulist Station,Last Light Boogie,Squiggle,3,cheapest,43.4,53.7,4.42,7.9,50,0.867,-0.207
Somnambulist Station,Last Light Boogie,Squiggle,4,cheapest,32.5,40.3,3.32,5.9,50,0.650,-0.155
Somnambulist Station,Last Light Boogie,Swoop,1,mean,304.1,300.5,14.68,55.8,175,1.738,0.021
Somnambulist Station,Last Light Boogie,Swoop,2,mean,152.1,150.2,7.34,27.9,175,0.869,0.010
Somnambulist Station,Last Light Boogie,Swoop,3,mean,101.4,100.2,4.89,18.6,175,0.579,0.007
Somnambulist Station,Last Light Boogie,Swoop,4,mean,76.0,75.1,3.67,14.0,175,0.434,0.005
Somnambulist Station,Last Light Boogie,Swoop,1,cheapest,284.2,161.1,14.02,49.4,175,1.624,0.703
Somnambulist Station,Last Light Boogie,Swoop,2,cheapest,142.1,80.6,7.01,24.7,175,0.812,0.352
Somnambulist Station,Last Light Boogie,Swoop,3,cheapest,94.7,53.7,4.67,16.5,175,0.541,0.234
Somnambulist Station,Last Light Boogie,Swoop,4,cheapest,71.0,40.3,3.51,12.4,175,0.406,0.176
Somnambulist Station,Last Light Boogie,Tumble,1,mean,184.6,300.5,13.49,36.1,50,3.692,-2.318
Somnambulist Station,Last Light Boogie,Tumble,2,mean,92.3,150.2,6.75,18.0,50,1.846,-1.159
Somnambulist Station,Last Light Boogie,Tumble,3,mean,61.5,100.2,4.50,12.0,50,1.231,-0.773
Somnambulist Station,Last Light Boogie,Tumble,4,mean,46.2,75.1,3.37,9.0,50,0.923,-0.579
Somnambulist Station,Last Light Boogie,Tumble,1,cheapest,168.8,161.1,13.06,30.2,50,3.375,0.153
Somnambulist Station,Last Light Boogie,Tumble,2,cheapest,84.4,80.6,6.53,15.1,50,1.688,0.077
Somnambulist Station,Last Light Boogie,Tumble,3,cheapest,56.3,53.7,4.35,10.1,50,1.125,0.051
Somnambulist Station,Last Light Boogie,Tumble,4,cheapest,42.2,40.3,3.26,7.5,50,0.844,0.038
Somnambulist Station,Last Light Boogie,Zip,1,mean,338.5,300.5,13.19,60.2,100,3.385,0.380
Somnambulist Station,Last Light Boogie,Zip,2,mean,169.2,150.2,6.60,30.1,100,1.692,0.190
Somnambulist Station,Last Light Boogie,Zip,3,mean,112.8,100.2,4.40,20.1,100,1.128,0.127
Somnambulist Station,Last Light Boogie,Zip,4,mean,84.6,75.1,3.30,15.0,100,0.846,0.095
Somnambulist Station,Last Light Boogie,Zip,1,cheapest,325.3,161.1,12.90,55.8,100,3.253,1.642
Somnambulist Station,Last Light Boogie,Zip,2,cheapest,162.7,80.6,6.45,27.9,100,1.627,0.821
Somnambulist Station,Last Light Boogie,Zip,3,cheapest,108.4,53.7,4.30,18.6,100,1.084,0.547
Somnambulist Station,Last Light Boogie,Zip,4,cheapest,81.3,40.3,3.22,14.0,100,0.813,0.411
Somnambulist Station,Platform Zero Remix,Chonky,1,mean,191.8,224.2,12.80,36.4,50,3.836,-0.649
Somnambulist Station,Platform Zero Remix,Chonky,2,mean,95.9,112.1,6.40,18.2,50,1.918,-0.325
Somnambulist Station,Platform Zero Remix,Chonky,3,mean,63.9,74.7,4.27,12.1,50,1.279,-0.216
Somnambulist Station,Platform Zero Remix,Chonky,4,mean,47.9,56.1,3.20,9.1,50,0.959,-0.162
Somnambulist Station,Platform Zero Remix,Chonky,1,cheapest,188.3,110.2,12.58,32.0,50,3.766,1.563
Somnambulist Station,Platform Zero Remix,Chonky,2,cheapest,94.2,55.1,6.29,16.0,50,1.883,0.782
Somnambulist Station,Platform Zero Remix,Chonky,3,cheapest,62.8,36.7,4.19,10.7,50,1.255,0.521
Somnambulist Station,Platform Zero Remix,Chonky,4,cheapest,47.1,27.5,3.14,8.0,50,0.942,0.391
Somnambulist Station,Platform Zero Remix,Cruz,1,mean,253.1,224.2,13.29,51.3,50,5.063,0.578
Somnambulist Station,Platform Zero Remix,Cruz,2,mean,126.6,112.1,6.65,25.6,50,2.531,0.289
Somnambulist Station,Platform Zero Remix,Cruz,3,mean,84.4,74.7,4.43,17.1,50,1.688,0.193
Somnambulist Station,Platform Zero Remix,Cruz,4,mean,63.3,56.1,3.32,12.8,50,1.266,0.145
Somnambulist Station,Platform Zero Remix,Cruz,1,cheapest,243.4,110.2,12.90,41.8,50,4.867,2.664
Somnambulist Station,Platform Zero Remix,Cruz,2,cheapest,121.7,55.1,6.45,20.9,50,2.434,1.332
Somnambulist Station,Platform Zero Remix,Cruz,3,cheapest,81.1,36.7,4.30,13.9,50,1.622,0.888
Somnambulist Station,Platform Zero Remix,Cruz,4,cheapest,60.8,27.5,3.23,10.5,50,1.217,0.666
Somnambulist Station,Platform Zero Remix,Howler,1,mean,519.1,224.2,12.89,99.0,125,4.153,2.359
Somnambulist Station,Platform Zero Remix,Howler,2,mean,259.6,112.1,6.45,49.5,125,2.077,1.180
Somnambulist Station,Platform Zero Remix,Howler,3,mean,173.0,74.7,4.30,33.0,125,1.384,0.786
Somnambulist Station,Platform Zero Remix,Howler,4,mean,129.8,56.1,3.22,24.7,125,1.038,0.590
Somnambulist Station,Platform Zero Remix,Howler,1,cheapest,505.7,110.2,12.61,85.9,125,4.046,3.165
Somnambulist Station,Platform Zero Remix,Howler,2,cheapest,252.9,55.1,6.31,42.9,125,2.023,1.582
Somnambulist Station,Platform Zero Remix,Howler,3,cheapest,168.6,36.7,4.20,28.6,125,1.349,1.055
Somnambulist Station,Platform Zero Remix,Howler,4,cheapest,126.4,27.5,3.15,21.5,125,1.011,0.791
Somnambulist Station,Platform Zero Remix,Sandwave,1,mean,179.8,224.2,13.51,38.2,75,2.398,-0.592
Somnambulist Station,Platform Zero Remix,Sandwave,2,mean,89.9,112.1,6.76,19.1,75,1.199,-0.296
Somnambulist Station,Platform Zero Remix,Sandwave,3,mean,59.9,74.7,4.50,12.7,75,0.799,-0.197
Somnambulist Station,Platform Zero Remix,Sandwave,4,mean,45.0,56.1,3.38,9.5,75,0.599,-0.148
Somnambulist Station,Platform Zero Remix,Sandwave,1,cheapest,165.3,110.2,12.91,29.6,75,2.204,0.735
Somnambulist Station,Platform Zero Remix,Sandwave,2,cheapest,82.7,55.1,6.45,14.8,75,1.102,0.368
Somnambulist Station,Platform Zero Remix,Sandwave,3,cheapest,55.1,36.7,4.30,9.9,75,0.735,0.245
Somnambulist Station,Platform Zero Remix,Sandwave,4,cheapest,41.3,27.5,3.23,7.4,75,0.551,0.184
Somnambulist Station,Platform Zero Remix,Squiggle,1,mean,135.8,224.2,13.36,29.5,50,2.717,-1.768
Somnambulist Station,Platform Zero Remix,Squiggle,2,mean,67.9,112.1,6.68,14.7,50,1.358,-0.884
Somnambulist Station,Platform Zero Remix,Squiggle,3,mean,45.3,74.7,4.45,9.8,50,0.906,-0.589
Somnambulist Station,Platform Zero Remix,Squiggle,4,mean,34.0,56.1,3.34,7.4,50,0.679,-0.442
Somnambulist Station,Platform Zero Remix,Squiggle,1,cheapest,124.6,110.2,12.87,22.4,50,2.491,0.288
Somnambulist Station,Platform Zero Remix,Squiggle,2,cheapest,62.3,55.1,6.43,11.2,50,1.246,0.144
Somnambulist Station,Platform Zero Remix,Squiggle,3,cheapest,41.5,36.7,4.29,7.5,50,0.830,0.096
Somnambulist Station,Platform Zero Remix,Squiggle,4,cheapest,31.1,27.5,3.22,5.6,50,0.623,0.072
Somnambulist Station,Platform Zero Remix,Swoop,1,mean,286.4,224.2,14.00,61.9,175,1.636,0.355
Somnambulist Station,Platform Zero Remix,Swoop,2,mean,143.2,112.1,7.00,30.9,175,0.818,0.178
Somnambulist Station,Platform Zero Remix,Swoop,3,mean,95.5,74.7,4.67,20.6,175,0.545,0.118
Somnambulist Station,Platform Zero Remix,Swoop,4,mean,71.6,56.1,3.50,15.5,175,0.409,0.089
Somnambulist Station,Platform Zero Remix,Swoop,1,cheapest,270.0,110.2,13.38,46.9,175,1.543,0.914
Somnambulist Station,Platform Zero Remix,Swoop,2,cheapest,135.0,55.1,6.69,23.4,175,0.772,0.457
Somnambulist Station,Platform Zero Remix,Swoop,3,cheapest,90.0,36.7,4.46,15.6,175,0.514,0.305
Somnambulist Station,Platform Zero Remix,Swoop,4,cheapest,67.5,27.5,3.34,11.7,175,0.386,0.228
Somnambulist Station,Platform Zero Remix,Tumble,1,mean,173.9,224.2,13.10,36.3,50,3.479,-1.006
Somnambulist Station,Platform Zero Remix,Tumble,2,mean,87.0,112.1,6.55,18.2,50,1.739,-0.503
Somnambulist Station,Platform Zero Remix,Tumble,3,mean,58.0,74.7,4.37,12.1,50,1.160,-0.335
Somnambulist Station,Platform Zero Remix,Tumble,4,mean,43.5,56.1,3.27,9.1,50,0.870,-0.252
Somnambulist Station,Platform Zero Remix,Tumble,1,cheapest,162.8,110.2,12.72,28.8,50,3.257,1.054
Somnambulist Station,Platform Zero Remix,Tumble,2,cheapest,81.4,55.1,6.36,14.4,50,1.628,0.527
Somnambulist Station,Platform Zero Remix,Tumble,3,cheapest,54.3,36.7,4.24,9.6,50,1.086,0.351
Somnambulist Station,Platform Zero Remix,Tumble,4,cheapest,40.7,27.5,3.18,7.2,50,0.814,0.263
Somnambulist Station,Platform Zero Remix,Zip,1,mean,327.5,224.2,12.89,63.4,100,3.275,1.033
Somnambulist Station,Platform Zero Remix,Zip,2,mean,163.7,112.1,6.44,31.7,100,1.637,0.516
Somnambulist Station,Platform Zero Remix,Zip,3,mean,109.2,74.7,4.30,21.1,100,1.092,0.344
Somnambulist Station,Platform Zero Remix,Zip,4,mean,81.9,56.1,3.22,15.9,100,0.819,0.258
Somnambulist Station,Platform Zero Remix,Zip,1,cheapest,317.2,110.2,12.61,54.3,100,3.172,2.070
Somnambulist Station,Platform Zero Remix,Zip,2,cheapest,158.6,55.1,6.31,27.1,100,1.586,1.035
Somnambulist Station,Platform Zero Remix,Zip,3,cheapest,105.7,36.7,4.20,18.1,100,1.057,0.690
Somnambulist Station,Platform Zero Remix,Zip,4,cheapest,79.3,27.5,3.15,13.6,100,0.793,0.518
Tranceway,Phantom Strut,Chonky,1,mean,258.7,342.1,17.19,33.4,50,5.174,-1.669
Tranceway,Phantom Strut,Chonky,2,mean,129.3,171.1,8.59,16.7,50,2.587,-0.834
Tranceway,Phantom Strut,Chonky,3,mean,86.2,114.0,5.73,11.1,50,1.725,-0.556
Tranceway,Phantom Strut,Chonky,4,mean,64.7,85.5,4.30,8.4,50,1.293,-0.417
Tranceway,Phantom Strut,Chonky,1,cheapest,255.8,195.2,17.06,32.1,50,5.116,1.212
Tranceway,Phantom Strut,Chonky,2,cheapest,127.9,97.6,8.53,16.1,50,2.558,0.606
Tranceway,Phantom Strut,Chonky,3,cheapest,85.3,65.1,5.69,10.7,50,1.705,0.404
Tranceway,Phantom Strut,Chonky,4,cheapest,63.9,48.8,4.26,8.0,50,1.279,0.303
Tranceway,Phantom Strut,Cruz,1,mean,343.6,342.1,17.92,45.5,50,6.872,0.030
Tranceway,Phantom Strut,Cruz,2,mean,171.8,171.1,8.96,22.7,50,3.436,0.015
Tranceway,Phantom Strut,Cruz,3,mean,114.5,114.0,5.97,15.2,50,2.291,0.010
Tranceway,Phantom Strut,Cruz,4,mean,85.9,85.5,4.48,11.4,50,1.718,0.007
Tranceway,Phantom Strut,Cruz,1,cheapest,332.2,195.2,17.64,41.7,50,6.645,2.741
Tranceway,Phantom Strut,Cruz,2,cheapest,166.1,97.6,8.82,20.8,50,3.322,1.370
Tranceway,Phantom Strut,Cruz,3,cheapest,110.7,65.1,5.88,13.9,50,2.215,0.914
Tranceway,Phantom Strut,Cruz,4,cheapest,83.1,48.8,4.41,10.4,50,1.661,0.685
Tranceway,Phantom Strut,Howler,1,mean,699.9,342.1,17.33,90.5,125,5.599,2.862
Tranceway,Phantom Strut,Howler,2,mean,350.0,171.1,8.66,45.2,125,2.800,1.431
Tranceway,Phantom Strut,Howler,3,mean,233.3,114.0,5.78,30.2,125,1.866,0.954
Tranceway,Phantom Strut,Howler,4,mean,175.0,85.5,4.33,22.6,125,1.400,0.716
Tranceway,Phantom Strut,Howler,1,cheapest,685.2,195.2,17.10,85.8,125,5.482,3.920
Tranceway,Phantom Strut,Howler,2,cheapest,342.6,97.6,8.55,42.9,125,2.741,1.960
Tranceway,Phantom Strut,Howler,3,cheapest,228.4,65.1,5.70,28.6,125,1.827,1.307
Tranceway,Phantom Strut,Howler,4,cheapest,171.3,48.8,4.28,21.5,125,1.370,0.980
Tranceway,Phantom Strut,Sandwave,1,mean,249.6,342.1,18.42,37.2,75,3.329,-1.233
Tranceway,Phantom Strut,Sandwave,2,mean,124.8,171.1,9.21,18.6,75,1.664,-0.617
Tranceway,Phantom Strut,Sandwave,3,mean,83.2,114.0,6.14,12.4,75,1.110,-0.411
Tranceway,Phantom Strut,Sandwave,4,mean,62.4,85.5,4.61,9.3,75,0.832,-0.308
Tranceway,Phantom Strut,Sandwave,1,cheapest,222.2,195.2,17.48,27.9,75,2.963,0.360
Tranceway,Phantom Strut,Sandwave,2,cheapest,111.1,97.6,8.74,14.0,75,1.481,0.180
Tranceway,Phantom Strut,Sandwave,3,cheapest,74.1,65.1,5.83,9.3,75,0.988,0.120
Tranceway,Phantom Strut,Sandwave,4,cheapest,55.5,48.8,4.37,7.0,75,0.741,0.090
Tranceway,Phantom Strut,Squiggle,1,mean,189.8,342.1,18.23,28.3,50,3.795,-3.047
Tranceway,Phantom Strut,Squiggle,2,mean,94.9,171.1,9.12,14.1,50,1.898,-1.524
Tranceway,Phantom Strut,Squiggle,3,mean,63.3,114.0,6.08,9.4,50,1.265,-1.016
Tranceway,Phantom Strut,Squiggle,4,mean,47.4,85.5,4.56,7.1,50,0.949,-0.762
Tranceway,Phantom Strut,Squiggle,1,cheapest,167.8,195.2,17.51,21.1,50,3.356,-0.548
Tranceway,Phantom Strut,Squiggle,2,cheapest,83.9,97.6,8.75,10.6,50,1.678,-0.274
Tranceway,Phantom Strut,Squiggle,3,cheapest,55.9,65.1,5.84,7.0,50,1.119,-0.183
Tranceway,Phantom Strut,Squiggle,4,cheapest,42.0,48.8,4.38,5.3,50,0.839,-0.137
Tranceway,Phantom Strut,Swoop,1,mean,391.5,342.1,18.98,52.8,175,2.237,0.282
Tranceway,Phantom Strut,Swoop,2,mean,195.7,171.1,9.49,26.4,175,1.119,0.141
Tranceway,Phantom Strut,Swoop,3,mean,130.5,114.0,6.33,17.6,175,0.746,0.094
Tranceway,Phantom Strut,Swoop,4,mean,97.9,85.5,4.74,13.2,175,0.559,0.071
Tranceway,Phantom Strut,Swoop,1,cheapest,372.1,195.2,18.47,46.7,175,2.126,1.011
Tranceway,Phantom Strut,Swoop,2,cheapest,186.0,97.6,9.24,23.3,175,1.063,0.505
Tranceway,Phantom Strut,Swoop,3,cheapest,124.0,65.1,6.16,15.6,175,0.709,0.337
Tranceway,Phantom Strut,Swoop,4,cheapest,93.0,48.8,4.62,11.7,175,0.532,0.253
Tranceway,Phantom Strut,Tumble,1,mean,238.5,342.1,17.67,34.1,50,4.769,-2.073
Tranceway,Phantom Strut,Tumble,2,mean,119.2,171.1,8.84,17.1,50,2.385,-1.037
Tranceway,Phantom Strut,Tumble,3,mean,79.5,114.0,5.89,11.4,50,1.590,-0.691
Tranceway,Phantom Strut,Tumble,4,mean,59.6,85.5,4.42,8.5,50,1.192,-0.518
Tranceway,Phantom Strut,Tumble,1,cheapest,219.2,195.2,17.26,27.6,50,4.385,0.481
Tranceway,Phantom Strut,Tumble,2,cheapest,109.6,97.6,8.63,13.8,50,2.192,0.240
Tranceway,Phantom Strut,Tumble,3,cheapest,73.1,65.1,5.75,9.2,50,1.462,0.160
Tranceway,Phantom Strut,Tumble,4,cheapest,54.8,48.8,4.31,6.9,50,1.096,0.120
Tranceway,Phantom Strut,Zip,1,mean,442.7,342.1,17.32,58.3,100,4.427,1.006
Tranceway,Phantom Strut,Zip,2,mean,221.4,171.1,8.66,29.1,100,2.214,0.503
Tranceway,Phantom Strut,Zip,3,mean,147.6,114.0,5.77,19.4,100,1.476,0.335
Tranceway,Phantom Strut,Zip,4,mean,110.7,85.5,4.33,14.6,100,1.107,0.251
Tranceway,Phantom Strut,Zip,1,cheapest,429.3,195.2,17.10,53.8,100,4.293,2.341
Tranceway,Phantom Strut,Zip,2,cheapest,214.6,97.6,8.55,26.9,100,2.146,1.170
Tranceway,Phantom Strut,Zip,3,cheapest,143.1,65.1,5.70,17.9,100,1.431,0.780
Tranceway,Phantom Strut,Zip,4,cheapest,107.3,48.8,4.27,13.5,100,1.073,0.585
Tranceway,Assembly Line Shuffle,Chonky,1,mean,263.3,532.8,17.44,36.0,50,5.266,-5.390
Tranceway,Assembly Line Shuffle,Chonky,2,mean,131.6,266.4,8.72,18.0,50,2.633,-2.695
Tranceway,Assembly Line Shuffle,Chonky,3,mean,87.8,177.6,5.81,12.0,50,1.755,-1.797
Tranceway,Assembly Line Shuffle,Chonky,4,mean,65.8,133.2,4.36,9.0,50,1.316,-1.348
Tranceway,Assembly Line Shuffle,Chonky,1,cheapest,264.8,510.1,17.64,36.0,50,5.297,-4.905
Tranceway,Assembly Line Shuffle,Chonky,2,cheapest,132.4,255.1,8.82,18.0,50,2.648,-2.453
Tranceway,Assembly Line Shuffle,Chonky,3,cheapest,88.3,170.0,5.88,12.0,50,1.766,-1.635
Tranceway,Assembly Line Shuffle,Chonky,4,cheapest,66.2,127.5,4.41,9.0,50,1.324,-1.226
Tranceway,Assembly Line Shuffle,Cruz,1,mean,358.6,532.8,18.40,50.5,50,7.172,-3.484
Tranceway,Assembly Line Shuffle,Cruz,2,mean,179.3,266.4,9.20,25.2,50,3.586,-1.742
Tranceway,Assembly Line Shuffle,Cruz,3,mean,119.5,177.6,6.13,16.8,50,2.391,-1.161
Tranceway,Assembly Line Shuffle,Cruz,4,mean,89.7,133.2,4.60,12.6,50,1.793,-0.871
Tranceway,Assembly Line Shuffle,Cruz,1,cheapest,358.0,510.1,18.63,50.5,50,7.161,-3.041
Tranceway,Assembly Line Shuffle,Cruz,2,cheapest,179.0,255.1,9.32,25.2,50,3.580,-1.521
Tranceway,Assembly Line Shuffle,Cruz,3,cheapest,119.3,170.0,6.21,16.8,50,2.387,-1.014
Tranceway,Assembly Line Shuffle,Cruz,4,cheapest,89.5,127.5,4.66,12.6,50,1.790,-0.760
Tranceway,Assembly Line Shuffle,Howler,1,mean,719.9,532.8,17.69,97.7,125,5.759,1.497
Tranceway,Assembly Line Shuffle,Howler,2,mean,359.9,266.4,8.84,48.8,125,2.880,0.748
Tranceway,Assembly Line Shuffle,Howler,3,mean,240.0,177.6,5.90,32.6,125,1.920,0.499
Tranceway,Assembly Line Shuffle,Howler,4,mean,180.0,133.2,4.42,24.4,125,1.440,0.374
Tranceway,Assembly Line Shuffle,Howler,1,cheapest,720.4,510.1,17.81,97.7,125,5.763,1.682
Tranceway,Assembly Line Shuffle,Howler,2,cheapest,360.2,255.1,8.90,48.8,125,2.882,0.841
Tranceway,Assembly Line Shuffle,Howler,3,cheapest,240.1,170.0,5.94,32.6,125,1.921,0.561
Tranceway,Assembly Line Shuffle,Howler,4,cheapest,180.1,127.5,4.45,24.4,125,1.441,0.421
Tranceway,Assembly Line Shuffle,Sandwave,1,mean,277.9,532.8,19.44,39.5,75,3.705,-3.399
Tranceway,Assembly Line Shuffle,Sandwave,2,mean,138.9,266.4,9.72,19.7,75,1.852,-1.700
Tranceway,Assembly Line Shuffle,Sandwave,3,mean,92.6,177.6,6.48,13.2,75,1.235,-1.133
Tranceway,Assembly Line Shuffle,Sandwave,4,mean,69.5,133.2,4.86,9.9,75,0.926,-0.850
Tranceway,Assembly Line Shuffle,Sandwave,1,cheapest,258.3,510.1,18.88,38.2,75,3.444,-3.357
Tranceway,Assembly Line Shuffle,Sandwave,2,cheapest,129.2,255.1,9.44,19.1,75,1.722,-1.679
Tranceway,Assembly Line Shuffle,Sandwave,3,cheapest,86.1,170.0,6.29,12.7,75,1.148,-1.119
Tranceway,Assembly Line Shuffle,Sandwave,4,cheapest,64.6,127.5,4.72,9.6,75,0.861,-0.839
Tranceway,Assembly Line Shuffle,Squiggle,1,mean,212.1,532.8,19.02,30.0,50,4.242,-6.414
Tranceway,Assembly Line Shuffle,Squiggle,2,mean,106.0,266.4,9.51,15.0,50,2.121,-3.207
Tranceway,Assembly Line Shuffle,Squiggle,3,mean,70.7,177.6,6.34,10.0,50,1.414,-2.138
Tranceway,Assembly Line Shuffle,Squiggle,4,mean,53.0,133.2,4.76,7.5,50,1.060,-1.604
Tranceway,Assembly Line Shuffle,Squiggle,1,cheapest,196.6,510.1,18.62,29.5,50,3.932,-6.270
Tranceway,Assembly Line Shuffle,Squiggle,2,cheapest,98.3,255.1,9.31,14.8,50,1.966,-3.135
Tranceway,Assembly Line Shuffle,Squiggle,3,cheapest,65.5,170.0,6.21,9.8,50,1.311,-2.090
Tranceway,Assembly Line Shuffle,Squiggle,4,cheapest,49.2,127.5,4.65,7.4,50,0.983,-1.567
Tranceway,Assembly Line Shuffle,Swoop,1,mean,416.7,532.8,19.78,60.6,175,2.381,-0.664
Tranceway,Assembly Line Shuffle,Swoop,2,mean,208.3,266.4,9.89,30.3,175,1.190,-0.332
Tranceway,Assembly Line Shuffle,Swoop,3,mean,138.9,177.6,6.59,20.2,175,0.794,-0.221
Tranceway,Assembly Line Shuffle,Swoop,4,mean,104.2,133.2,4.95,15.2,175,0.595,-0.166
Tranceway,Assembly Line Shuffle,Swoop,1,cheapest,414.6,510.1,20.05,60.6,175,2.369,-0.546
Tranceway,Assembly Line Shuffle,Swoop,2,cheapest,207.3,255.1,10.03,30.3,175,1.185,-0.273
Tranceway,Assembly Line Shuffle,Swoop,3,cheapest,138.2,170.0,6.68,20.2,175,0.790,-0.182
Tranceway,Assembly Line Shuffle,Swoop,4,cheapest,103.6,127.5,5.01,15.2,175,0.592,-0.136
Tranceway,Assembly Line Shuffle,Tumble,1,mean,259.5,532.8,18.22,36.3,50,5.190,-5.466
Tranceway,Assembly Line Shuffle,Tumble,2,mean,129.8,266.4,9.11,18.1,50,2.595,-2.733
Tranceway,Assembly Line Shuffle,Tumble,3,mean,86.5,177.6,6.07,12.1,50,1.730,-1.822
Tranceway,Assembly Line Shuffle,Tumble,4,mean,64.9,133.2,4.56,9.1,50,1.298,-1.366
Tranceway,Assembly Line Shuffle,Tumble,1,cheapest,249.0,510.1,18.18,36.3,50,4.980,-5.222
Tranceway,Assembly Line Shuffle,Tumble,2,cheapest,124.5,255.1,9.09,18.1,50,2.490,-2.611
Tranceway,Assembly Line Shuffle,Tumble,3,cheapest,83.0,170.0,6.06,12.1,50,1.660,-1.741
Tranceway,Assembly Line Shuffle,Tumble,4,cheapest,62.2,127.5,4.55,9.1,50,1.245,-1.306
Tranceway,Assembly Line Shuffle,Zip,1,mean,459.5,532.8,17.68,62.8,100,4.595,-0.733
Tranceway,Assembly Line Shuffle,Zip,2,mean,229.8,266.4,8.84,31.4,100,2.298,-0.367
Tranceway,Assembly Line Shuffle,Zip,3,mean,153.2,177.6,5.89,20.9,100,1.532,-0.244
Tranceway,Assembly Line Shuffle,Zip,4,mean,114.9,133.2,4.42,15.7,100,1.149,-0.183
Tranceway,Assembly Line Shuffle,Zip,1,cheapest,456.8,510.1,17.80,62.8,100,4.568,-0.533
Tranceway,Assembly Line Shuffle,Zip,2,cheapest,228.4,255.1,8.90,31.4,100,2.284,-0.267
Tranceway,Assembly Line Shuffle,Zip,3,cheapest,152.3,170.0,5.93,20.9,100,1.523,-0.178
Tranceway,Assembly Line Shuffle,Zip,4,cheapest,114.2,127.5,4.45,15.7,100,1.142,-0.133
Tranceway,Machine Room,Chonky,1,mean,136.7,327.1,9.09,37.1,50,2.733,-3.809
Tranceway,Machine Room,Chonky,2,mean,68.3,163.5,4.54,18.5,50,1.367,-1.904
Tranceway,Machine Room,Chonky,3,mean,45.6,109.0,3.03,12.4,50,0.911,-1.270
Tranceway,Machine Room,Chonky,4,mean,34.2,81.8,2.27,9.3,50,0.683,-0.952
Tranceway,Machine Room,Chonky,1,cheapest,133.8,195.2,8.94,33.8,50,2.676,-1.228
Tranceway,Machine Room,Chonky,2,cheapest,66.9,97.6,4.47,16.9,50,1.338,-0.614
Tranceway,Machine Room,Chonky,3,cheapest,44.6,65.1,2.98,11.3,50,0.892,-0.409
Tranceway,Machine Room,Chonky,4,cheapest,33.5,48.8,2.23,8.4,50,0.669,-0.307
Tranceway,Machine Room,Cruz,1,mean,188.7,327.1,9.75,52.8,50,3.774,-2.768
Tranceway,Machine Room,Cruz,2,mean,94.3,163.5,4.87,26.4,50,1.887,-1.384
Tranceway,Machine Room,Cruz,3,mean,62.9,109.0,3.25,17.6,50,1.258,-0.923
Tranceway,Machine Room,Cruz,4,mean,47.2,81.8,2.44,13.2,50,0.943,-0.692
Tranceway,Machine Room,Cruz,1,cheapest,178.5,195.2,9.45,44.9,50,3.570,-0.334
Tranceway,Machine Room,Cruz,2,cheapest,89.2,97.6,4.73,22.5,50,1.785,-0.167
Tranceway,Machine Room,Cruz,3,cheapest,59.5,65.1,3.15,15.0,50,1.190,-0.111
Tranceway,Machine Room,Cruz,4,cheapest,44.6,48.8,2.36,11.2,50,0.892,-0.084
Tranceway,Machine Room,Howler,1,mean,373.5,327.1,9.20,100.8,125,2.988,0.371
Tranceway,Machine Room,Howler,2,mean,186.8,163.5,4.60,50.4,125,1.494,0.186
Tranceway,Machine Room,Howler,3,mean,124.5,109.0,3.07,33.6,125,0.996,0.124
Tranceway,Machine Room,Howler,4,mean,93.4,81.8,2.30,25.2,125,0.747,0.093
Tranceway,Machine Room,Howler,1,cheapest,360.1,195.2,8.98,90.3,125,2.881,1.319
Tranceway,Machine Room,Howler,2,cheapest,180.0,97.6,4.49,45.2,125,1.440,0.659
Tranceway,Machine Room,Howler,3,cheapest,120.0,65.1,2.99,30.1,125,0.960,0.440
Tranceway,Machine Room,Howler,4,cheapest,90.0,48.8,2.24,22.6,125,0.720,0.330
Tranceway,Machine Room,Sandwave,1,mean,140.8,327.1,10.04,44.4,75,1.877,-2.484
Tranceway,Machine Room,Sandwave,2,mean,70.4,163.5,5.02,22.2,75,0.938,-1.242
Tranceway,Machine Room,Sandwave,3,mean,46.9,109.0,3.35,14.8,75,0.626,-0.828
Tranceway,Machine Room,Sandwave,4,mean,35.2,81.8,2.51,11.1,75,0.469,-0.621
Tranceway,Machine Room,Sandwave,1,cheapest,120.0,195.2,9.32,30.3,75,1.600,-1.003
Tranceway,Machine Room,Sandwave,2,cheapest,60.0,97.6,4.66,15.2,75,0.800,-0.501
Tranceway,Machine Room,Sandwave,3,cheapest,40.0,65.1,3.11,10.1,75,0.533,-0.334
Tranceway,Machine Room,Sandwave,4,cheapest,30.0,48.8,2.33,7.6,75,0.400,-0.251
Tranceway,Machine Room,Squiggle,1,mean,107.0,327.1,9.83,33.8,50,2.139,-4.403
Tranceway,Machine Room,Squiggle,2,mean,53.5,163.5,4.91,16.9,50,1.070,-2.201
Tranceway,Machine Room,Squiggle,3,mean,35.7,109.0,3.28,11.3,50,0.713,-1.468
Tranceway,Machine Room,Squiggle,4,mean,26.7,81.8,2.46,8.5,50,0.535,-1.101
Tranceway,Machine Room,Squiggle,1,cheapest,91.0,195.2,9.34,23.1,50,1.821,-2.083
Tranceway,Machine Room,Squiggle,2,cheapest,45.5,97.6,4.67,11.5,50,0.910,-1.042
Tranceway,Machine Room,Squiggle,3,cheapest,30.3,65.1,3.11,7.7,50,0.607,-0.694
Tranceway,Machine Room,Squiggle,4,cheapest,22.8,48.8,2.33,5.8,50,0.455,-0.521
Tranceway,Machine Room,Swoop,1,mean,223.3,327.1,10.70,64.3,175,1.276,-0.593
Tranceway,Machine Room,Swoop,2,mean,111.6,163.5,5.35,32.1,175,0.638,-0.297
Tranceway,Machine Room,Swoop,3,mean,74.4,109.0,3.57,21.4,175,0.425,-0.198
Tranceway,Machine Room,Swoop,4,mean,55.8,81.8,2.67,16.1,175,0.319,-0.148
Tranceway,Machine Room,Swoop,1,cheapest,206.1,195.2,10.19,51.8,175,1.178,0.062
Tranceway,Machine Room,Swoop,2,cheapest,103.1,97.6,5.10,25.9,175,0.589,0.031
Tranceway,Machine Room,Swoop,3,cheapest,68.7,65.1,3.40,17.3,175,0.393,0.021
Tranceway,Machine Room,Swoop,4,cheapest,51.5,48.8,2.55,13.0,175,0.294,0.016
Tranceway,Machine Room,Tumble,1,mean,132.8,327.1,9.48,39.4,50,2.657,-3.885
Tranceway,Machine Room,Tumble,2,mean,66.4,163.5,4.74,19.7,50,1.328,-1.942
Tranceway,Machine Room,Tumble,3,mean,44.3,109.0,3.16,13.1,50,0.886,-1.295
Tranceway,Machine Room,Tumble,4,mean,33.2,81.8,2.37,9.9,50,0.664,-0.971
Tranceway,Machine Room,Tumble,1,cheapest,117.3,195.2,9.12,29.6,50,2.346,-1.558
Tranceway,Machine Room,Tumble,2,cheapest,58.7,97.6,4.56,14.8,50,1.173,-0.779
Tranceway,Machine Room,Tumble,3,cheapest,39.1,65.1,3.04,9.9,50,0.782,-0.519
Tranceway,Machine Room,Tumble,4,cheapest,29.3,48.8,2.28,7.4,50,0.587,-0.389
Tranceway,Machine Room,Zip,1,mean,237.8,327.1,9.20,65.0,100,2.378,-0.893
Tranceway,Machine Room,Zip,2,mean,118.9,163.5,4.60,32.5,100,1.189,-0.447
Tranceway,Machine Room,Zip,3,mean,79.3,109.0,3.07,21.7,100,0.793,-0.298
Tranceway,Machine Room,Zip,4,mean,59.4,81.8,2.30,16.2,100,0.594,-0.223
Tranceway,Machine Room,Zip,1,cheapest,226.0,195.2,8.97,56.8,100,2.260,0.308
Tranceway,Machine Room,Zip,2,cheapest,113.0,97.6,4.49,28.4,100,1.130,0.154
Tranceway,Machine Room,Zip,3,cheapest,75.3,65.1,2.99,18.9,100,0.753,0.103
Tranceway,Machine Room,Zip,4,cheapest,56.5,48.8,2.24,14.2,100,0.565,0.077
Tranceway,Midnight Junction,Chonky,1,mean,224.7,289.6,14.94,33.0,50,4.495,-1.296
Tranceway,Midnight Junction,Chonky,2,mean,112.4,144.8,7.47,16.5,50,2.247,-0.648
Tranceway,Midnight Junction,Chonky,3,mean,74.9,96.5,4.98,11.0,50,1.498,-0.432
Tranceway,Midnight Junction,Chonky,4,mean,56.2,72.4,3.74,8.2,50,1.124,-0.324
Tranceway,Midnight Junction,Chonky,1,cheapest,223.7,222.6,14.94,33.0,50,4.475,0.023
Tranceway,Midnight Junction,Chonky,2,cheapest,111.9,111.3,7.47,16.5,50,2.237,0.011
Tranceway,Midnight Junction,Chonky,3,cheapest,74.6,74.2,4.98,11.0,50,1.492,0.008
Tranceway,Midnight Junction,Chonky,4,cheapest,55.9,55.7,3.73,8.2,50,1.119,0.006
Tranceway,Midnight Junction,Cruz,1,mean,297.7,289.6,15.53,44.1,50,5.954,0.162
Tranceway,Midnight Junction,Cruz,2,mean,148.8,144.8,7.77,22.0,50,2.977,0.081
Tranceway,Midnight Junction,Cruz,3,mean,99.2,96.5,5.18,14.7,50,1.985,0.054
Tranceway,Midnight Junction,Cruz,4,mean,74.4,72.4,3.88,11.0,50,1.488,0.041
Tranceway,Midnight Junction,Cruz,1,cheapest,292.9,222.6,15.47,43.8,50,5.857,1.405
Tranceway,Midnight Junction,Cruz,2,cheapest,146.4,111.3,7.74,21.9,50,2.929,0.703
Tranceway,Midnight Junction,Cruz,3,cheapest,97.6,74.2,5.16,14.6,50,1.952,0.468
Tranceway,Midnight Junction,Cruz,4,cheapest,73.2,55.7,3.87,10.9,50,1.464,0.351
Tranceway,Midnight Junction,Howler,1,mean,608.4,289.6,15.06,88.9,125,4.867,2.551
Tranceway,Midnight Junction,Howler,2,mean,304.2,144.8,7.53,44.4,125,2.434,1.275
Tranceway,Midnight Junction,Howler,3,mean,202.8,96.5,5.02,29.6,125,1.622,0.850
Tranceway,Midnight Junction,Howler,4,mean,152.1,72.4,3.77,22.2,125,1.217,0.638
Tranceway,Midnight Junction,Howler,1,cheapest,602.4,222.6,15.00,88.6,125,4.819,3.039
Tranceway,Midnight Junction,Howler,2,cheapest,301.2,111.3,7.50,44.3,125,2.410,1.519
Tranceway,Midnight Junction,Howler,3,cheapest,200.8,74.2,5.00,29.5,125,1.606,1.013
Tranceway,Midnight Junction,Howler,4,cheapest,150.6,55.7,3.75,22.1,125,1.205,0.760
Tranceway,Midnight Junction,Sandwave,1,mean,215.2,289.6,15.91,33.3,75,2.869,-0.992
Tranceway,Midnight Junction,Sandwave,2,mean,107.6,144.8,7.95,16.6,75,1.434,-0.496
Tranceway,Midnight Junction,Sandwave,3,mean,71.7,96.5,5.30,11.1,75,0.956,-0.331
Tranceway,Midnight Junction,Sandwave,4,mean,53.8,72.4,3.98,8.3,75,0.717,-0.248
Tranceway,Midnight Junction,Sandwave,1,cheapest,200.6,222.6,15.46,31.1,75,2.675,-0.293
Tranceway,Midnight Junction,Sandwave,2,cheapest,100.3,111.3,7.73,15.5,75,1.337,-0.147
Tranceway,Midnight Junction,Sandwave,3,cheapest,66.9,74.2,5.15,10.4,75,0.892,-0.098
Tranceway,Midnight Junction,Sandwave,4,cheapest,50.1,55.7,3.87,7.8,75,0.669,-0.073
Tranceway,Midnight Junction,Squiggle,1,mean,162.6,289.6,15.65,25.2,50,3.252,-2.540
Tranceway,Midnight Junction,Squiggle,2,mean,81.3,144.8,7.83,12.6,50,1.626,-1.270
Tranceway,Midnight Junction,Squiggle,3,mean,54.2,96.5,5.22,8.4,50,1.084,-0.847
Tranceway,Midnight Junction,Squiggle,4,mean,40.6,72.4,3.91,6.3,50,0.813,-0.635
Tranceway,Midnight Junction,Squiggle,1,cheapest,151.7,222.6,15.41,23.7,50,3.035,-1.417
Tranceway,Midnight Junction,Squiggle,2,cheapest,75.9,111.3,7.70,11.9,50,1.517,-0.709
Tranceway,Midnight Junction,Squiggle,3,cheapest,50.6,74.2,5.14,7.9,50,1.012,-0.472
Tranceway,Midnight Junction,Squiggle,4,cheapest,37.9,55.7,3.85,5.9,50,0.759,-0.354
Tranceway,Midnight Junction,Swoop,1,mean,337.6,289.6,16.38,50.5,175,1.929,0.275
Tranceway,Midnight Junction,Swoop,2,mean,168.8,144.8,8.19,25.3,175,0.965,0.137
Tranceway,Midnight Junction,Swoop,3,mean,112.5,96.5,5.46,16.8,175,0.643,0.092
Tranceway,Midnight Junction,Swoop,4,mean,84.4,72.4,4.10,12.6,175,0.482,0.069
Tranceway,Midnight Junction,Swoop,1,cheapest,329.5,222.6,16.25,50.0,175,1.883,0.611
Tranceway,Midnight Junction,Swoop,2,cheapest,164.7,111.3,8.12,25.0,175,0.941,0.305
Tranceway,Midnight Junction,Swoop,3,cheapest,109.8,74.2,5.42,16.7,175,0.628,0.204
Tranceway,Midnight Junction,Swoop,4,cheapest,82.4,55.7,4.06,12.5,175,0.471,0.153
Tranceway,Midnight Junction,Tumble,1,mean,207.0,289.6,15.33,31.7,50,4.140,-1.651
Tranceway,Midnight Junction,Tumble,2,mean,103.5,144.8,7.67,15.9,50,2.070,-0.825
Tranceway,Midnight Junction,Tumble,3,mean,69.0,96.5,5.11,10.6,50,1.380,-0.550
Tranceway,Midnight Junction,Tumble,4,mean,51.8,72.4,3.83,7.9,50,1.035,-0.413
Tranceway,Midnight Junction,Tumble,1,cheapest,196.8,222.6,15.17,30.2,50,3.936,-0.516
Tranceway,Midnight Junction,Tumble,2,cheapest,98.4,111.3,7.59,15.1,50,1.968,-0.258
Tranceway,Midnight Junction,Tumble,3,cheapest,65.6,74.2,5.06,10.1,50,1.312,-0.172
Tranceway,Midnight Junction,Tumble,4,cheapest,49.2,55.7,3.79,7.6,50,0.984,-0.129
Tranceway,Midnight Junction,Zip,1,mean,384.9,289.6,15.06,56.7,100,3.849,0.953
Tranceway,Midnight Junction,Zip,2,mean,192.4,144.8,7.53,28.4,100,1.924,0.477
Tranceway,Midnight Junction,Zip,3,mean,128.3,96.5,5.02,18.9,100,1.283,0.318
Tranceway,Midnight Junction,Zip,4,mean,96.2,72.4,3.76,14.2,100,0.962,0.238
Tranceway,Midnight Junction,Zip,1,cheapest,378.6,222.6,15.00,56.1,100,3.786,1.560
Tranceway,Midnight Junction,Zip,2,cheapest,189.3,111.3,7.50,28.1,100,1.893,0.780
Tranceway,Midnight Junction,Zip,3,cheapest,126.2,74.2,5.00,18.7,100,1.262,0.520
Tranceway,Midnight Junction,Zip,4,cheapest,94.7,55.7,3.75,14.0,100,0.947,0.390
Hypnagogic Array,Silhouette Ballroom,Chonky,1,mean,200.0,311.2,13.24,34.8,50,3.999,-2.224
Hypnagogic Array,Silhouette Ballroom,Chonky,2,mean,100.0,155.6,6.62,17.4,50,2.000,-1.112
Hypnagogic Array,Silhouette Ballroom,Chonky,3,mean,66.7,103.7,4.41,11.6,50,1.333,-0.741
Hypnagogic Array,Silhouette Ballroom,Chonky,4,mean,50.0,77.8,3.31,8.7,50,1.000,-0.556
Hypnagogic Array,Silhouette Ballroom,Chonky,1,cheapest,197.1,214.6,13.14,33.3,50,3.943,-0.349
Hypnagogic Array,Silhouette Ballroom,Chonky,2,cheapest,98.6,107.3,6.57,16.7,50,1.971,-0.175
Hypnagogic Array,Silhouette Ballroom,Chonky,3,cheapest,65.7,71.5,4.38,11.1,50,1.314,-0.116
Hypnagogic Array,Silhouette Ballroom,Chonky,4,cheapest,49.3,53.7,3.29,8.3,50,0.986,-0.087
Hypnagogic Array,Silhouette Ballroom,Cruz,1,mean,271.5,311.2,14.01,48.5,50,5.429,-0.794
Hypnagogic Array,Silhouette Ballroom,Cruz,2,mean,135.7,155.6,7.00,24.2,50,2.715,-0.397
Hypnagogic Array,Silhouette Ballroom,Cruz,3,mean,90.5,103.7,4.67,16.2,50,1.810,-0.265
Hypnagogic Array,Silhouette Ballroom,Cruz,4,mean,67.9,77.8,3.50,12.1,50,1.357,-0.198
Hypnagogic Array,Silhouette Ballroom,Cruz,1,cheapest,262.9,214.6,13.81,44.6,50,5.257,0.965
Hypnagogic Array,Silhouette Ballroom,Cruz,2,cheapest,131.4,107.3,6.90,22.3,50,2.629,0.483
Hypnagogic Array,Silhouette Ballroom,Cruz,3,cheapest,87.6,71.5,4.60,14.9,50,1.752,0.322
Hypnagogic Array,Silhouette Ballroom,Cruz,4,cheapest,65.7,53.7,3.45,11.1,50,1.314,0.241
Hypnagogic Array,Silhouette Ballroom,Howler,1,mean,543.5,311.2,13.39,94.5,125,4.348,1.859
Hypnagogic Array,Silhouette Ballroom,Howler,2,mean,271.8,155.6,6.69,47.3,125,2.174,0.929
Hypnagogic Array,Silhouette Ballroom,Howler,3,mean,181.2,103.7,4.46,31.5,125,1.449,0.620
Hypnagogic Array,Silhouette Ballroom,Howler,4,mean,135.9,77.8,3.35,23.6,125,1.087,0.465
Hypnagogic Array,Silhouette Ballroom,Howler,1,cheapest,532.7,214.6,13.23,89.6,125,4.261,2.544
Hypnagogic Array,Silhouette Ballroom,Howler,2,cheapest,266.3,107.3,6.61,44.8,125,2.131,1.272
Hypnagogic Array,Silhouette Ballroom,Howler,3,cheapest,177.6,71.5,4.41,29.9,125,1.420,0.848
Hypnagogic Array,Silhouette Ballroom,Howler,4,cheapest,133.2,53.7,3.31,22.4,125,1.065,0.636
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,mean,203.0,311.2,14.53,40.5,75,2.707,-1.442
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,mean,101.5,155.6,7.26,20.3,75,1.353,-0.721
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,mean,67.7,103.7,4.84,13.5,75,0.902,-0.481
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,mean,50.8,77.8,3.63,10.1,75,0.677,-0.360
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,cheapest,183.1,214.6,13.85,31.9,75,2.442,-0.420
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,cheapest,91.6,107.3,6.92,16.0,75,1.221,-0.210
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,cheapest,61.0,71.5,4.62,10.6,75,0.814,-0.140
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,cheapest,45.8,53.7,3.46,8.0,75,0.610,-0.105
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,mean,153.9,311.2,14.22,30.8,50,3.078,-3.146
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,mean,76.9,155.6,7.11,15.4,50,1.539,-1.573
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,mean,51.3,103.7,4.74,10.3,50,1.026,-1.049
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,mean,38.5,77.8,3.55,7.7,50,0.769,-0.786
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,cheapest,138.8,214.6,13.74,24.3,50,2.776,-1.516
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,cheapest,69.4,107.3,6.87,12.1,50,1.388,-0.758
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,cheapest,46.3,71.5,4.58,8.1,50,0.925,-0.505
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,cheapest,34.7,53.7,3.44,6.1,50,0.694,-0.379
Hypnagogic Array,Silhouette Ballroom,Swoop,1,mean,316.0,311.2,15.12,57.7,175,1.805,0.027
Hypnagogic Array,Silhouette Ballroom,Swoop,2,mean,158.0,155.6,7.56,28.8,175,0.903,0.014
Hypnagogic Array,Silhouette Ballroom,Swoop,3,mean,105.3,103.7,5.04,19.2,175,0.602,0.009
Hypnagogic Array,Silhouette Ballroom,Swoop,4,mean,79.0,77.8,3.78,14.4,175,0.451,0.007
Hypnagogic Array,Silhouette Ballroom,Swoop,1,cheapest,301.7,214.6,14.76,51.3,175,1.724,0.498
Hypnagogic Array,Silhouette Ballroom,Swoop,2,cheapest,150.9,107.3,7.38,25.6,175,0.862,0.249
Hypnagogic Array,Silhouette Ballroom,Swoop,3,cheapest,100.6,71.5,4.92,17.1,175,0.575,0.166
Hypnagogic Array,Silhouette Ballroom,Swoop,4,cheapest,75.4,53.7,3.69,12.8,175,0.431,0.124
Hypnagogic Array,Silhouette Ballroom,Tumble,1,mean,191.5,311.2,13.75,36.6,50,3.831,-2.392
Hypnagogic Array,Silhouette Ballroom,Tumble,2,mean,95.8,155.6,6.88,18.3,50,1.915,-1.196
Hypnagogic Array,Silhouette Ballroom,Tumble,3,mean,63.8,103.7,4.58,12.2,50,1.277,-0.797
Hypnagogic Array,Silhouette Ballroom,Tumble,4,mean,47.9,77.8,3.44,9.2,50,0.958,-0.598
Hypnagogic Array,Silhouette Ballroom,Tumble,1,cheapest,177.9,214.6,13.45,30.8,50,3.557,-0.735
Hypnagogic Array,Silhouette Ballroom,Tumble,2,cheapest,88.9,107.3,6.73,15.4,50,1.779,-0.367
Hypnagogic Array,Silhouette Ballroom,Tumble,3,cheapest,59.3,71.5,4.48,10.3,50,1.186,-0.245
Hypnagogic Array,Silhouette Ballroom,Tumble,4,cheapest,44.5,53.7,3.36,7.7,50,0.889,-0.184
Hypnagogic Array,Silhouette Ballroom,Zip,1,mean,345.6,311.2,13.39,61.2,100,3.456,0.345
Hypnagogic Array,Silhouette Ballroom,Zip,2,mean,172.8,155.6,6.69,30.6,100,1.728,0.172
Hypnagogic Array,Silhouette Ballroom,Zip,3,mean,115.2,103.7,4.46,20.4,100,1.152,0.115
Hypnagogic Array,Silhouette Ballroom,Zip,4,mean,86.4,77.8,3.35,15.3,100,0.864,0.086
Hypnagogic Array,Silhouette Ballroom,Zip,1,cheapest,335.8,214.6,13.23,56.8,100,3.358,1.212
Hypnagogic Array,Silhouette Ballroom,Zip,2,cheapest,167.9,107.3,6.61,28.4,100,1.679,0.606
Hypnagogic Array,Silhouette Ballroom,Zip,3,cheapest,111.9,71.5,4.41,18.9,100,1.119,0.404
Hypnagogic Array,Silhouette Ballroom,Zip,4,cheapest,83.9,53.7,3.31,14.2,100,0.839,0.303
Hypnagogic Array,Parallax Garden,Chonky,1,mean,406.1,582.7,26.89,35.7,50,8.121,-3.533
Hypnagogic Array,Parallax Garden,Chonky,2,mean,203.0,291.4,13.44,17.9,50,4.061,-1.767
Hypnagogic Array,Parallax Garden,Chonky,3,mean,135.4,194.2,8.96,11.9,50,2.707,-1.178
Hypnagogic Array,Parallax Garden,Chonky,4,mean,101.5,145.7,6.72,8.9,50,2.030,-0.883
Hypnagogic Array,Parallax Garden,Chonky,1,cheapest,400.2,325.8,26.61,34.1,50,8.005,1.489
Hypnagogic Array,Parallax Garden,Chonky,2,cheapest,200.1,162.9,13.31,17.1,50,4.002,0.744
Hypnagogic Array,Parallax Garden,Chonky,3,cheapest,133.4,108.6,8.87,11.4,50,2.668,0.496
Hypnagogic Array,Parallax Garden,Chonky,4,cheapest,100.1,81.5,6.65,8.5,50,2.001,0.372
Hypnagogic Array,Parallax Garden,Cruz,1,mean,551.8,582.7,28.60,50.6,50,11.035,-0.619
Hypnagogic Array,Parallax Garden,Cruz,2,mean,275.9,291.4,14.30,25.3,50,5.518,-0.310
Hypnagogic Array,Parallax Garden,Cruz,3,mean,183.9,194.2,9.53,16.9,50,3.678,-0.206
Hypnagogic Array,Parallax Garden,Cruz,4,mean,137.9,145.7,7.15,12.7,50,2.759,-0.155
Hypnagogic Array,Parallax Garden,Cruz,1,cheapest,531.1,325.8,28.04,45.6,50,10.622,4.106
Hypnagogic Array,Parallax Garden,Cruz,2,cheapest,265.5,162.9,14.02,22.8,50,5.311,2.053
Hypnagogic Array,Parallax Garden,Cruz,3,cheapest,177.0,108.6,9.35,15.2,50,3.541,1.369
Hypnagogic Array,Parallax Garden,Cruz,4,cheapest,132.8,81.5,7.01,11.4,50,2.655,1.026
Hypnagogic Array,Parallax Garden,Howler,1,mean,1099.7,582.7,27.15,97.4,125,8.798,4.136
Hypnagogic Array,Parallax Garden,Howler,2,mean,549.9,291.4,13.58,48.7,125,4.399,2.068
Hypnagogic Array,Parallax Garden,Howler,3,mean,366.6,194.2,9.05,32.5,125,2.933,1.379
Hypnagogic Array,Parallax Garden,Howler,4,mean,274.9,145.7,6.79,24.3,125,2.199,1.034
Hypnagogic Array,Parallax Garden,Howler,1,cheapest,1073.0,325.8,26.72,91.2,125,8.584,5.977
Hypnagogic Array,Parallax Garden,Howler,2,cheapest,536.5,162.9,13.36,45.6,125,4.292,2.989
Hypnagogic Array,Parallax Garden,Howler,3,cheapest,357.7,108.6,8.91,30.4,125,2.861,1.992
Hypnagogic Array,Parallax Garden,Howler,4,cheapest,268.2,81.5,6.68,22.8,125,2.146,1.494
Hypnagogic Array,Parallax Garden,Sandwave,1,mean,401.8,582.7,29.26,43.3,75,5.357,-2.413
Hypnagogic Array,Parallax Garden,Sandwave,2,mean,200.9,291.4,14.63,21.6,75,2.678,-1.206
Hypnagogic Array,Parallax Garden,Sandwave,3,mean,133.9,194.2,9.75,14.4,75,1.786,-0.804
Hypnagogic Array,Parallax Garden,Sandwave,4,mean,100.4,145.7,7.31,10.8,75,1.339,-0.603
Hypnagogic Array,Parallax Garden,Sandwave,1,cheapest,356.9,325.8,27.71,30.4,75,4.758,0.414
Hypnagogic Array,Parallax Garden,Sandwave,2,cheapest,178.4,162.9,13.86,15.2,75,2.379,0.207
Hypnagogic Array,Parallax Garden,Sandwave,3,cheapest,119.0,108.6,9.24,10.1,75,1.586,0.138
Hypnagogic Array,Parallax Garden,Sandwave,4,cheapest,89.2,81.5,6.93,7.6,75,1.190,0.104
Hypnagogic Array,Parallax Garden,Squiggle,1,mean,304.5,582.7,28.79,33.0,50,6.091,-5.564
Hypnagogic Array,Parallax Garden,Squiggle,2,mean,152.3,291.4,14.39,16.5,50,3.045,-2.782
Hypnagogic Array,Parallax Garden,Squiggle,3,mean,101.5,194.2,9.60,11.0,50,2.030,-1.855
Hypnagogic Array,Parallax Garden,Squiggle,4,mean,76.1,145.7,7.20,8.2,50,1.523,-1.391
Hypnagogic Array,Parallax Garden,Squiggle,1,cheapest,270.5,325.8,27.74,23.2,50,5.411,-1.105
Hypnagogic Array,Parallax Garden,Squiggle,2,cheapest,135.3,162.9,13.87,11.6,50,2.705,-0.553
Hypnagogic Array,Parallax Garden,Squiggle,3,cheapest,90.2,108.6,9.25,7.7,50,1.804,-0.368
Hypnagogic Array,Parallax Garden,Squiggle,4,cheapest,67.6,81.5,6.93,5.8,50,1.353,-0.276
Hypnagogic Array,Parallax Garden,Swoop,1,mean,645.6,582.7,31.08,61.1,175,3.689,0.359
Hypnagogic Array,Parallax Garden,Swoop,2,mean,322.8,291.4,15.54,30.5,175,1.844,0.179
Hypnagogic Array,Parallax Garden,Swoop,3,mean,215.2,194.2,10.36,20.4,175,1.230,0.120
Hypnagogic Array,Parallax Garden,Swoop,4,mean,161.4,145.7,7.77,15.3,175,0.922,0.090
Hypnagogic Array,Parallax Garden,Swoop,1,cheapest,610.6,325.8,30.11,52.9,175,3.489,1.627
Hypnagogic Array,Parallax Garden,Swoop,2,cheapest,305.3,162.9,15.05,26.4,175,1.744,0.814
Hypnagogic Array,Parallax Garden,Swoop,3,cheapest,203.5,108.6,10.04,17.6,175,1.163,0.542
Hypnagogic Array,Parallax Garden,Swoop,4,cheapest,152.6,81.5,7.53,13.2,175,0.872,0.407
Hypnagogic Array,Parallax Garden,Tumble,1,mean,381.2,582.7,27.86,38.8,50,7.624,-4.031
Hypnagogic Array,Parallax Garden,Tumble,2,mean,190.6,291.4,13.93,19.4,50,3.812,-2.015
Hypnagogic Array,Parallax Garden,Tumble,3,mean,127.1,194.2,9.29,12.9,50,2.541,-1.344
Hypnagogic Array,Parallax Garden,Tumble,4,mean,95.3,145.7,6.96,9.7,50,1.906,-1.008
Hypnagogic Array,Parallax Garden,Tumble,1,cheapest,348.9,325.8,27.12,29.8,50,6.979,0.463
Hypnagogic Array,Parallax Garden,Tumble,2,cheapest,174.5,162.9,13.56,14.9,50,3.489,0.231
Hypnagogic Array,Parallax Garden,Tumble,3,cheapest,116.3,108.6,9.04,9.9,50,2.326,0.154
Hypnagogic Array,Parallax Garden,Tumble,4,cheapest,87.2,81.5,6.78,7.4,50,1.745,0.116
Hypnagogic Array,Parallax Garden,Zip,1,mean,697.3,582.7,27.15,63.3,100,6.973,1.146
Hypnagogic Array,Parallax Garden,Zip,2,mean,348.7,291.4,13.57,31.7,100,3.487,0.573
Hypnagogic Array,Parallax Garden,Zip,3,mean,232.4,194.2,9.05,21.1,100,2.324,0.382
Hypnagogic Array,Parallax Garden,Zip,4,mean,174.3,145.7,6.79,15.8,100,1.743,0.286
Hypnagogic Array,Parallax Garden,Zip,1,cheapest,673.6,325.8,26.71,57.3,100,6.736,3.478
Hypnagogic Array,Parallax Garden,Zip,2,cheapest,336.8,162.9,13.36,28.7,100,3.368,1.739
Hypnagogic Array,Parallax Garden,Zip,3,cheapest,224.5,108.6,8.90,19.1,100,2.245,1.159
Hypnagogic Array,Parallax Garden,Zip,4,cheapest,168.4,81.5,6.68,14.3,100,1.684,0.870
Reverie Cluster,Funhouse Stumble,Chonky,1,mean,263.8,515.1,17.46,34.4,50,5.275,-5.026
Reverie Cluster,Funhouse Stumble,Chonky,2,mean,131.9,257.5,8.73,17.2,50,2.638,-2.513
Reverie Cluster,Funhouse Stumble,Chonky,3,mean,87.9,171.7,5.82,11.5,50,1.758,-1.675
Reverie Cluster,Funhouse Stumble,Chonky,4,mean,65.9,128.8,4.36,8.6,50,1.319,-1.256
Reverie Cluster,Funhouse Stumble,Chonky,1,cheapest,263.2,466.4,17.46,33.5,50,5.264,-4.064
Reverie Cluster,Funhouse Stumble,Chonky,2,cheapest,131.6,233.2,8.73,16.8,50,2.632,-2.032
Reverie Cluster,Funhouse Stumble,Chonky,3,cheapest,87.7,155.5,5.82,11.2,50,1.755,-1.355
Reverie Cluster,Funhouse Stumble,Chonky,4,cheapest,65.8,116.6,4.36,8.4,50,1.316,-1.016
Reverie Cluster,Funhouse Stumble,Cruz,1,mean,360.0,515.1,18.43,47.8,50,7.200,-3.101
Reverie Cluster,Funhouse Stumble,Cruz,2,mean,180.0,257.5,9.22,23.9,50,3.600,-1.550
Reverie Cluster,Funhouse Stumble,Cruz,3,mean,120.0,171.7,6.14,15.9,50,2.400,-1.034
Reverie Cluster,Funhouse Stumble,Cruz,4,mean,90.0,128.8,4.61,11.9,50,1.800,-0.775
Reverie Cluster,Funhouse Stumble,Cruz,1,cheapest,356.3,466.4,18.39,45.3,50,7.127,-2.201
Reverie Cluster,Funhouse Stumble,Cruz,2,cheapest,178.2,233.2,9.20,22.6,50,3.563,-1.101
Reverie Cluster,Funhouse Stumble,Cruz,3,cheapest,118.8,155.5,6.13,15.1,50,2.376,-0.734
Reverie Cluster,Funhouse Stumble,Cruz,4,cheapest,89.1,116.6,4.60,11.3,50,1.782,-0.550
Reverie Cluster,Funhouse Stumble,Howler,1,mean,721.6,515.1,17.71,93.6,125,5.773,1.653
Reverie Cluster,Funhouse Stumble,Howler,2,mean,360.8,257.5,8.85,46.8,125,2.887,0.826
Reverie Cluster,Funhouse Stumble,Howler,3,mean,240.5,171.7,5.90,31.2,125,1.924,0.551
Reverie Cluster,Funhouse Stumble,Howler,4,mean,180.4,128.8,4.43,23.4,125,1.443,0.413
Reverie Cluster,Funhouse Stumble,Howler,1,cheapest,717.1,466.4,17.66,90.5,125,5.737,2.005
Reverie Cluster,Funhouse Stumble,Howler,2,cheapest,358.5,233.2,8.83,45.3,125,2.868,1.003
Reverie Cluster,Funhouse Stumble,Howler,3,cheapest,239.0,155.5,5.89,30.2,125,1.912,0.668
Reverie Cluster,Funhouse Stumble,Howler,4,cheapest,179.3,116.6,4.42,22.6,125,1.434,0.501
Reverie Cluster,Funhouse Stumble,Sandwave,1,mean,279.4,515.1,19.47,39.5,75,3.725,-3.142
Reverie Cluster,Funhouse Stumble,Sandwave,2,mean,139.7,257.5,9.74,19.8,75,1.863,-1.571
Reverie Cluster,Funhouse Stumble,Sandwave,3,mean,93.1,171.7,6.49,13.2,75,1.242,-1.047
Reverie Cluster,Funhouse Stumble,Sandwave,4,mean,69.9,128.8,4.87,9.9,75,0.931,-0.785
Reverie Cluster,Funhouse Stumble,Sandwave,1,cheapest,265.3,466.4,18.97,33.7,75,3.537,-2.681
Reverie Cluster,Funhouse Stumble,Sandwave,2,cheapest,132.6,233.2,9.49,16.8,75,1.769,-1.341
Reverie Cluster,Funhouse Stumble,Sandwave,3,cheapest,88.4,155.5,6.32,11.2,75,1.179,-0.894
Reverie Cluster,Funhouse Stumble,Sandwave,4,cheapest,66.3,116.6,4.74,8.4,75,0.884,-0.670
Reverie Cluster,Funhouse Stumble,Squiggle,1,mean,210.9,515.1,18.81,29.8,50,4.218,-6.083
Reverie Cluster,Funhouse Stumble,Squiggle,2,mean,105.5,257.5,9.41,14.9,50,2.109,-3.041
Reverie Cluster,Funhouse Stumble,Squiggle,3,mean,70.3,171.7,6.27,9.9,50,1.406,-2.028
Reverie Cluster,Funhouse Stumble,Squiggle,4,mean,52.7,128.8,4.70,7.5,50,1.055,-1.521
Reverie Cluster,Funhouse Stumble,Squiggle,1,cheapest,200.9,466.4,18.51,25.7,50,4.019,-5.309
Reverie Cluster,Funhouse Stumble,Squiggle,2,cheapest,100.5,233.2,9.25,12.8,50,2.009,-2.655
Reverie Cluster,Funhouse Stumble,Squiggle,3,cheapest,67.0,155.5,6.17,8.6,50,1.340,-1.770
Reverie Cluster,Funhouse Stumble,Squiggle,4,cheapest,50.2,116.6,4.63,6.4,50,1.005,-1.327
Reverie Cluster,Funhouse Stumble,Swoop,1,mean,418.9,515.1,19.83,56.5,175,2.393,-0.550
Reverie Cluster,Funhouse Stumble,Swoop,2,mean,209.4,257.5,9.92,28.2,175,1.197,-0.275
Reverie Cluster,Funhouse Stumble,Swoop,3,mean,139.6,171.7,6.61,18.8,175,0.798,-0.183
Reverie Cluster,Funhouse Stumble,Swoop,4,mean,104.7,128.8,4.96,14.1,175,0.598,-0.137
Reverie Cluster,Funhouse Stumble,Swoop,1,cheapest,412.1,466.4,19.73,52.4,175,2.355,-0.310
Reverie Cluster,Funhouse Stumble,Swoop,2,cheapest,206.1,233.2,9.86,26.2,175,1.178,-0.155
Reverie Cluster,Funhouse Stumble,Swoop,3,cheapest,137.4,155.5,6.58,17.5,175,0.785,-0.103
Reverie Cluster,Funhouse Stumble,Swoop,4,cheapest,103.0,116.6,4.93,13.1,175,0.589,-0.078
Reverie Cluster,Funhouse Stumble,Tumble,1,mean,261.5,515.1,18.25,36.3,50,5.230,-5.071
Reverie Cluster,Funhouse Stumble,Tumble,2,mean,130.7,257.5,9.13,18.1,50,2.615,-2.536
Reverie Cluster,Funhouse Stumble,Tumble,3,mean,87.2,171.7,6.08,12.1,50,1.743,-1.690
Reverie Cluster,Funhouse Stumble,Tumble,4,mean,65.4,128.8,4.56,9.1,50,1.307,-1.268
Reverie Cluster,Funhouse Stumble,Tumble,1,cheapest,253.0,466.4,18.09,32.2,50,5.060,-4.268
Reverie Cluster,Funhouse Stumble,Tumble,2,cheapest,126.5,233.2,9.04,16.1,50,2.530,-2.134
Reverie Cluster,Funhouse Stumble,Tumble,3,cheapest,84.3,155.5,6.03,10.7,50,1.687,-1.423
Reverie Cluster,Funhouse Stumble,Tumble,4,cheapest,63.2,116.6,4.52,8.1,50,1.265,-1.067
Reverie Cluster,Funhouse Stumble,Zip,1,mean,461.1,515.1,17.70,60.6,100,4.611,-0.539
Reverie Cluster,Funhouse Stumble,Zip,2,mean,230.6,257.5,8.85,30.3,100,2.306,-0.270
Reverie Cluster,Funhouse Stumble,Zip,3,mean,153.7,171.7,5.90,20.2,100,1.537,-0.180
Reverie Cluster,Funhouse Stumble,Zip,4,mean,115.3,128.8,4.43,15.2,100,1.153,-0.135
Reverie Cluster,Funhouse Stumble,Zip,1,cheapest,456.3,466.4,17.66,57.8,100,4.563,-0.101
Reverie Cluster,Funhouse Stumble,Zip,2,cheapest,228.2,233.2,8.83,28.9,100,2.282,-0.050
Reverie Cluster,Funhouse Stumble,Zip,3,cheapest,152.1,155.5,5.89,19.3,100,1.521,-0.034
Reverie Cluster,Funhouse Stumble,Zip,4,cheapest,114.1,116.6,4.41,14.4,100,1.141,-0.025
Reverie Cluster,Opalite,Chonky,1,mean,261.2,387.7,17.33,36.2,50,5.224,-2.530
Reverie Cluster,Opalite,Chonky,2,mean,130.6,193.8,8.67,18.1,50,2.612,-1.265
Reverie Cluster,Opalite,Chonky,3,mean,87.1,129.2,5.78,12.1,50,1.741,-0.843
Reverie Cluster,Opalite,Chonky,4,mean,65.3,96.9,4.33,9.1,50,1.306,-0.633
Reverie Cluster,Opalite,Chonky,1,cheapest,252.9,97.6,16.84,31.7,50,5.057,3.105
Reverie Cluster,Opalite,Chonky,2,cheapest,126.4,48.8,8.42,15.8,50,2.529,1.553
Reverie Cluster,Opalite,Chonky,3,cheapest,84.3,32.5,5.61,10.6,50,1.686,1.035
Reverie Cluster,Opalite,Chonky,4,cheapest,63.2,24.4,4.21,7.9,50,1.264,0.776
Reverie Cluster,Opalite,Cruz,1,mean,350.1,387.7,18.17,51.0,50,7.003,-0.751
Reverie Cluster,Opalite,Cruz,2,mean,175.1,193.8,9.08,25.5,50,3.501,-0.376
Reverie Cluster,Opalite,Cruz,3,mean,116.7,129.2,6.06,17.0,50,2.334,-0.250
Reverie Cluster,Opalite,Cruz,4,mean,87.5,96.9,4.54,12.7,50,1.751,-0.188
Reverie Cluster,Opalite,Cruz,1,cheapest,325.5,97.6,17.29,40.8,50,6.510,4.558
Reverie Cluster,Opalite,Cruz,2,cheapest,162.7,48.8,8.65,20.4,50,3.255,2.279
Reverie Cluster,Opalite,Cruz,3,cheapest,108.5,32.5,5.76,13.6,50,2.170,1.519
Reverie Cluster,Opalite,Cruz,4,cheapest,81.4,24.4,4.32,10.2,50,1.627,1.139
Reverie Cluster,Opalite,Howler,1,mean,708.7,387.7,17.50,98.3,125,5.670,2.568
Reverie Cluster,Opalite,Howler,2,mean,354.4,193.8,8.75,49.2,125,2.835,1.284
Reverie Cluster,Opalite,Howler,3,mean,236.2,129.2,5.83,32.8,125,1.890,0.856
Reverie Cluster,Opalite,Howler,4,mean,177.2,96.9,4.38,24.6,125,1.417,0.642
Reverie Cluster,Opalite,Howler,1,cheapest,675.6,97.6,16.87,84.5,125,5.405,4.624
Reverie Cluster,Opalite,Howler,2,cheapest,337.8,48.8,8.43,42.3,125,2.702,2.312
Reverie Cluster,Opalite,Howler,3,cheapest,225.2,32.5,5.62,28.2,125,1.802,1.541
Reverie Cluster,Opalite,Howler,4,cheapest,168.9,24.4,4.22,21.1,125,1.351,1.156
Reverie Cluster,Opalite,Sandwave,1,mean,258.5,387.7,18.78,42.0,75,3.447,-1.722
Reverie Cluster,Opalite,Sandwave,2,mean,129.3,193.8,9.39,21.0,75,1.724,-0.861
Reverie Cluster,Opalite,Sandwave,3,mean,86.2,129.2,6.26,14.0,75,1.149,-0.574
Reverie Cluster,Opalite,Sandwave,4,mean,64.6,96.9,4.70,10.5,75,0.862,-0.431
Reverie Cluster,Opalite,Sandwave,1,cheapest,216.6,97.6,17.15,27.1,75,2.888,1.586
Reverie Cluster,Opalite,Sandwave,2,cheapest,108.3,48.8,8.57,13.6,75,1.444,0.793
Reverie Cluster,Opalite,Sandwave,3,cheapest,72.2,32.5,5.72,9.0,75,0.963,0.529
Reverie Cluster,Opalite,Sandwave,4,cheapest,54.1,24.4,4.29,6.8,75,0.722,0.397
Reverie Cluster,Opalite,Squiggle,1,mean,196.6,387.7,18.50,32.0,50,3.931,-3.823
Reverie Cluster,Opalite,Squiggle,2,mean,98.3,193.8,9.25,16.0,50,1.966,-1.911
Reverie Cluster,Opalite,Squiggle,3,mean,65.5,129.2,6.17,10.7,50,1.310,-1.274
Reverie Cluster,Opalite,Squiggle,4,mean,49.1,96.9,4.63,8.0,50,0.983,-0.956
Reverie Cluster,Opalite,Squiggle,1,cheapest,163.3,97.6,17.18,20.5,50,3.267,1.315
Reverie Cluster,Opalite,Squiggle,2,cheapest,81.7,48.8,8.59,10.2,50,1.633,0.657
Reverie Cluster,Opalite,Squiggle,3,cheapest,54.4,32.5,5.73,6.8,50,1.089,0.438
Reverie Cluster,Opalite,Squiggle,4,cheapest,40.8,24.4,4.30,5.1,50,0.817,0.329
Reverie Cluster,Opalite,Swoop,1,mean,402.2,387.7,19.37,61.4,175,2.298,0.083
Reverie Cluster,Opalite,Swoop,2,mean,201.1,193.8,9.69,30.7,175,1.149,0.041
Reverie Cluster,Opalite,Swoop,3,mean,134.1,129.2,6.46,20.5,175,0.766,0.028
Reverie Cluster,Opalite,Swoop,4,mean,100.5,96.9,4.84,15.4,175,0.575,0.021
Reverie Cluster,Opalite,Swoop,1,cheapest,361.0,97.6,17.95,45.2,175,2.063,1.505
Reverie Cluster,Opalite,Swoop,2,cheapest,180.5,48.8,8.97,22.6,175,1.031,0.752
Reverie Cluster,Opalite,Swoop,3,cheapest,120.3,32.5,5.98,15.1,175,0.688,0.502
Reverie Cluster,Opalite,Swoop,4,cheapest,90.2,24.4,4.49,11.3,175,0.516,0.376
Reverie Cluster,Opalite,Tumble,1,mean,245.6,387.7,17.91,37.7,50,4.912,-2.842
Reverie Cluster,Opalite,Tumble,2,mean,122.8,193.8,8.95,18.8,50,2.456,-1.421
Reverie Cluster,Opalite,Tumble,3,mean,81.9,129.2,5.97,12.6,50,1.637,-0.947
Reverie Cluster,Opalite,Tumble,4,mean,61.4,96.9,4.48,9.4,50,1.228,-0.710
Reverie Cluster,Opalite,Tumble,1,cheapest,214.4,97.6,16.98,26.9,50,4.288,2.336
Reverie Cluster,Opalite,Tumble,2,cheapest,107.2,48.8,8.49,13.4,50,2.144,1.168
Reverie Cluster,Opalite,Tumble,3,cheapest,71.5,32.5,5.66,9.0,50,1.429,0.779
Reverie Cluster,Opalite,Tumble,4,cheapest,53.6,24.4,4.25,6.7,50,1.072,0.584
Reverie Cluster,Opalite,Zip,1,mean,449.5,387.7,17.50,63.2,100,4.495,0.618
Reverie Cluster,Opalite,Zip,2,mean,224.8,193.8,8.75,31.6,100,2.248,0.309
Reverie Cluster,Opalite,Zip,3,mean,149.8,129.2,5.83,21.1,100,1.498,0.206
Reverie Cluster,Opalite,Zip,4,mean,112.4,96.9,4.37,15.8,100,1.124,0.155
Reverie Cluster,Opalite,Zip,1,cheapest,422.9,97.6,16.87,52.9,100,4.229,3.253
Reverie Cluster,Opalite,Zip,2,cheapest,211.4,48.8,8.43,26.5,100,2.114,1.626
Reverie Cluster,Opalite,Zip,3,cheapest,141.0,32.5,5.62,17.6,100,1.410,1.084
Reverie Cluster,Opalite,Zip,4,cheapest,105.7,24.4,4.22,13.2,100,1.057,0.813
Fugue Frontier,Rooftop Hop,Chonky,1,mean,263.1,401.0,17.49,34.3,50,5.262,-2.759
Fugue Frontier,Rooftop Hop,Chonky,2,mean,131.6,200.5,8.75,17.2,50,2.631,-1.379
Fugue Frontier,Rooftop Hop,Chonky,3,mean,87.7,133.7,5.83,11.4,50,1.754,-0.920
Fugue Frontier,Rooftop Hop,Chonky,4,mean,65.8,100.3,4.37,8.6,50,1.316,-0.690
Fugue Frontier,Rooftop Hop,Chonky,1,cheapest,261.9,292.8,17.48,33.0,50,5.237,-0.619
Fugue Frontier,Rooftop Hop,Chonky,2,cheapest,130.9,146.4,8.74,16.5,50,2.619,-0.309
Fugue Frontier,Rooftop Hop,Chonky,3,cheapest,87.3,97.6,5.83,11.0,50,1.746,-0.206
Fugue Frontier,Rooftop Hop,Chonky,4,cheapest,65.5,73.2,4.37,8.2,50,1.309,-0.155
Fugue Frontier,Rooftop Hop,Cruz,1,mean,352.4,401.0,18.39,47.1,50,7.049,-0.972
Fugue Frontier,Rooftop Hop,Cruz,2,mean,176.2,200.5,9.19,23.5,50,3.524,-0.486
Fugue Frontier,Rooftop Hop,Cruz,3,mean,117.5,133.7,6.13,15.7,50,2.350,-0.324
Fugue Frontier,Rooftop Hop,Cruz,4,mean,88.1,100.3,4.60,11.8,50,1.762,-0.243
Fugue Frontier,Rooftop Hop,Cruz,1,cheapest,344.9,292.8,18.29,43.3,50,6.899,1.043
Fugue Frontier,Rooftop Hop,Cruz,2,cheapest,172.5,146.4,9.14,21.7,50,3.449,0.521
Fugue Frontier,Rooftop Hop,Cruz,3,cheapest,115.0,97.6,6.10,14.4,50,2.300,0.348
Fugue Frontier,Rooftop Hop,Cruz,4,cheapest,86.2,73.2,4.57,10.8,50,1.725,0.261
Fugue Frontier,Rooftop Hop,Howler,1,mean,712.4,401.0,17.64,92.6,125,5.699,2.491
Fugue Frontier,Rooftop Hop,Howler,2,mean,356.2,200.5,8.82,46.3,125,2.850,1.245
Fugue Frontier,Rooftop Hop,Howler,3,mean,237.5,133.7,5.88,30.9,125,1.900,0.830
Fugue Frontier,Rooftop Hop,Howler,4,mean,178.1,100.3,4.41,23.2,125,1.425,0.623
Fugue Frontier,Rooftop Hop,Howler,1,cheapest,703.1,292.8,17.54,88.1,125,5.625,3.283
Fugue Frontier,Rooftop Hop,Howler,2,cheapest,351.6,146.4,8.77,44.1,125,2.812,1.641
Fugue Frontier,Rooftop Hop,Howler,3,cheapest,234.4,97.6,5.85,29.4,125,1.875,1.094
Fugue Frontier,Rooftop Hop,Howler,4,cheapest,175.8,73.2,4.38,22.0,125,1.406,0.821
Fugue Frontier,Rooftop Hop,Sandwave,1,mean,254.1,401.0,18.77,39.7,75,3.388,-1.959
Fugue Frontier,Rooftop Hop,Sandwave,2,mean,127.1,200.5,9.39,19.8,75,1.694,-0.979
Fugue Frontier,Rooftop Hop,Sandwave,3,mean,84.7,133.7,6.26,13.2,75,1.129,-0.653
Fugue Frontier,Rooftop Hop,Sandwave,4,mean,63.5,100.3,4.69,9.9,75,0.847,-0.490
Fugue Frontier,Rooftop Hop,Sandwave,1,cheapest,231.3,292.8,18.08,29.1,75,3.084,-0.820
Fugue Frontier,Rooftop Hop,Sandwave,2,cheapest,115.6,146.4,9.04,14.6,75,1.542,-0.410
Fugue Frontier,Rooftop Hop,Sandwave,3,cheapest,77.1,97.6,6.03,9.7,75,1.028,-0.273
Fugue Frontier,Rooftop Hop,Sandwave,4,cheapest,57.8,73.2,4.52,7.3,75,0.771,-0.205
Fugue Frontier,Rooftop Hop,Squiggle,1,mean,193.0,401.0,18.57,30.2,50,3.860,-4.161
Fugue Frontier,Rooftop Hop,Squiggle,2,mean,96.5,200.5,9.29,15.1,50,1.930,-2.080
Fugue Frontier,Rooftop Hop,Squiggle,3,mean,64.3,133.7,6.19,10.1,50,1.287,-1.387
Fugue Frontier,Rooftop Hop,Squiggle,4,mean,48.2,100.3,4.64,7.5,50,0.965,-1.040
Fugue Frontier,Rooftop Hop,Squiggle,1,cheapest,175.1,292.8,18.11,22.1,50,3.502,-2.354
Fugue Frontier,Rooftop Hop,Squiggle,2,cheapest,87.5,146.4,9.05,11.1,50,1.751,-1.177
Fugue Frontier,Rooftop Hop,Squiggle,3,cheapest,58.4,97.6,6.04,7.4,50,1.167,-0.785
Fugue Frontier,Rooftop Hop,Squiggle,4,cheapest,43.8,73.2,4.53,5.5,50,0.875,-0.589
Fugue Frontier,Rooftop Hop,Swoop,1,mean,405.6,401.0,19.68,55.4,175,2.318,0.026
Fugue Frontier,Rooftop Hop,Swoop,2,mean,202.8,200.5,9.84,27.7,175,1.159,0.013
Fugue Frontier,Rooftop Hop,Swoop,3,mean,135.2,133.7,6.56,18.5,175,0.773,0.009
Fugue Frontier,Rooftop Hop,Swoop,4,mean,101.4,100.3,4.92,13.9,175,0.579,0.007
Fugue Frontier,Rooftop Hop,Swoop,1,cheapest,392.7,292.8,19.45,49.3,175,2.244,0.571
Fugue Frontier,Rooftop Hop,Swoop,2,cheapest,196.3,146.4,9.73,24.7,175,1.122,0.285
Fugue Frontier,Rooftop Hop,Swoop,3,cheapest,130.9,97.6,6.48,16.4,175,0.748,0.190
Fugue Frontier,Rooftop Hop,Swoop,4,cheapest,98.2,73.2,4.86,12.3,175,0.561,0.143
Fugue Frontier,Rooftop Hop,Tumble,1,mean,243.0,401.0,18.01,35.9,50,4.860,-3.161
Fugue Frontier,Rooftop Hop,Tumble,2,mean,121.5,200.5,9.01,18.0,50,2.430,-1.580
Fugue Frontier,Rooftop Hop,Tumble,3,mean,81.0,133.7,6.00,12.0,50,1.620,-1.054
Fugue Frontier,Rooftop Hop,Tumble,4,mean,60.8,100.3,4.50,9.0,50,1.215,-0.790
Fugue Frontier,Rooftop Hop,Tumble,1,cheapest,227.1,292.8,17.76,28.6,50,4.542,-1.314
Fugue Frontier,Rooftop Hop,Tumble,2,cheapest,113.5,146.4,8.88,14.3,50,2.271,-0.657
Fugue Frontier,Rooftop Hop,Tumble,3,cheapest,75.7,97.6,5.92,9.5,50,1.514,-0.438
Fugue Frontier,Rooftop Hop,Tumble,4,cheapest,56.8,73.2,4.44,7.2,50,1.135,-0.329
Fugue Frontier,Rooftop Hop,Zip,1,mean,450.6,401.0,17.63,60.0,100,4.506,0.496
Fugue Frontier,Rooftop Hop,Zip,2,mean,225.3,200.5,8.82,30.0,100,2.253,0.248
Fugue Frontier,Rooftop Hop,Zip,3,mean,150.2,133.7,5.88,20.0,100,1.502,0.165
Fugue Frontier,Rooftop Hop,Zip,4,mean,112.6,100.3,4.41,15.0,100,1.126,0.124
Fugue Frontier,Rooftop Hop,Zip,1,cheapest,440.9,292.8,17.53,55.3,100,4.409,1.481
Fugue Frontier,Rooftop Hop,Zip,2,cheapest,220.5,146.4,8.77,27.7,100,2.205,0.741
Fugue Frontier,Rooftop Hop,Zip,3,cheapest,147.0,97.6,5.84,18.4,100,1.470,0.494
Fugue Frontier,Rooftop Hop,Zip,4,cheapest,110.2,73.2,4.38,13.8,100,1.102,0.370
```

</details>
