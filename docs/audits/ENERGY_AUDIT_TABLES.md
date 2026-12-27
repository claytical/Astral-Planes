# Energy Audit — Generated Tables

_Generated 2026-12-26 21:24 by Tools/Astral Planes/Report Motif Energy Budget (Assets/Editor/MotifEnergyReport.cs). Do not hand-edit; see docs/audits/ENERGY_AUDIT.md for the analysis._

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
| Simple Loops | Platform Zero | 2 | 8 | Bass 3/3/3/3@0.78, Lead 1/1/1/1@0.30 | Tunnels - Boulevards | 33 | 0.00 | 4.0 | 2 | 49 | 89 |  |
| Phase One | Ascending | 3 | 8 | Bass 7/7/7/7@0.78, Lead 4/4/4/4@0.30 | Tunnels - Long Hallways | 34 | 0.25 | 16.5 | 12 | 192 | 156 |  |
| Phase One | Arrival | 2 | 8 | Bass 4/4/4/4@0.78, Lead 5/5/5/5@0.30 | Tunnels - Braided Loops | 35 | 0.18 | 9.0 | 10 | 96 | 98 |  |
| Phase One | Space | 2 | 8 | Bass 3/3/3/3@0.78, Lead 5/5/5/5@0.30 | Tunnels - Gentle Chambers | 48 | 0.14 | 8.0 | 10 | 82 | 97 |  |
| Phase One | Adventure Awaits | 4 | 8 | Bass 4/4/4/4@0.78, Lead 8/8/8/8@0.30 | Tunnels - Braided Loops Existing | 45 | 0.29 | 24.0 | 32 | 241 | 209 |  |
| Phase One | A New Discovery | 5 | 12 | Bass 5/5/5/5@0.78, Lead 8/8/8/8@0.30, Harmony 4/4/4/4@0.58 | Tunnels - Braided Loops Existing | 45 | 0.27 | 28.3 | 24 | 299 | 260 |  |
| New World | Curiosities | 3 | 12 | Bass 5/5/5/5@0.78, Lead 17/17/17/17@0.30, Harmony 4/4/4/4@0.58 | Rings - Nested Boxes | 40 | 0.49 | 26.0 | 12 | 254 | 170 |  |
| New World | Picking Up | 3 | 12 | Bass 14/14/14/14@0.78, Lead 11/11/11/11@0.30, Harmony 5/5/5/5@0.58 | Rings - Nested Boxes | 40 | 0.57 | 30.0 | 15 | 338 | 184 |  |
| New World | Grand Entrance | 3 | 12 | Bass 2/2/2/2@0.78, Lead 24/24/24/24@0.30, Harmony 8/8/8/8@0.58 | Rings - Nested Boxes | 41 | 0.67 | 34.0 | 6 | 317 | 184 |  |
| New World | The View | 4 | 12 | Bass 3/3/3/3@0.78, Lead 10/10/10/10@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 40 | 0.55 | 38.7 | 12 | 407 | 237 |  |
| New World | Reminisce | 3 | 12 | Bass 3/3/3/3@0.78, Lead 16/16/16/16@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 41 | 0.69 | 35.0 | 9 | 355 | 188 |  |
| Get to Work | Funhouse Stumble | 8 | 16 | Bass 5/5/5/5@0.78, Harmony 6/6/6/6@0.48, Groove 5/5/5/5@0.55, Lead 6/6/6/6@0.30 | Rings - Spiral Gates | 33 | 0.25 | 44.0 | 44 | 469 | 408 |  |
| Get to Work | Midnight Junction | 6 | 16 | Bass 3/3/3/3@0.78, Harmony 5/5/5/5@0.58, Lead 6/6/6/6@0.30, Rhythm 3/3/3/3@0.10 | CA - Winding Walls | 28 | 0.17 | 25.5 | 24 | 248 | 287 |  |
| Get to Work | Phantom Strut | 6 | 24 | Bass 5/5/5/5@0.78, Lead 7/7/7/7@0.30, Rhythm 4/4/4/4@0.10, Rhythm#1 4/4/4/4@0.10, Rhythm#2 4/4/4/4@0.10, Groove 4/4/4/4@0.85 | Lanes - Wavy Currents | 26 | 0.18 | 28.0 | 24 | 257 | 290 |  |
| Get to Work | Silhouette Ballroom | 4 | 12 | Harmony 4/4/4/4@0.48, Bass 6/6/6/6@0.78, Lead 4/4/4/4@0.30 | CA - Caverns | 24 | 0.17 | 18.7 | 16 | 207 | 197 |  |
| Get to Work | Building | 8 | 16 | Lead 2/2/2/2@0.30, Rhythm 6/6/6/6@0.10, Harmony 3/3/3/3@0.58, Bass 5/5/5/5@0.78 | Windows | 76 | 0.14 | 32.0 | 32 | 310 | 399 |  |

`*` = wall fraction from the fallback table (maze sim unavailable).

## Tank ratio, 1 player — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Platform Zero | 1.35 (0.37) | 1.74 (0.76) | 1.40 (1.01) | 0.84 (0.19) | 0.97 (-0.01) | 0.88 (0.44) | 1.22 (0.24) | 1.12 (0.63) |
| Ascending | 2.29 (-1.56) | 3.02 (-0.83) ! | 2.29 (0.75) | 1.62 (-0.95) | 1.91 (-1.93) | 1.57 (-0.17) | 2.28 (-1.57) | 1.89 (-0.04) |
| Arrival | 1.47 (-0.44) | 1.92 (0.00) | 1.49 (0.72) | 0.98 (-0.30) | 1.15 (-0.76) | 0.99 (0.12) | 1.40 (-0.51) | 1.21 (0.25) |
| Space | 1.46 (-0.18) | 1.91 (0.26) | 1.48 (0.82) | 0.95 (-0.15) | 1.12 (-0.53) | 0.99 (0.24) | 1.37 (-0.28) | 1.20 (0.38) |
| Adventure Awaits | 3.12 (-1.70) | 4.09 (-0.73) ! | 3.09 (1.16) | 2.12 (-1.10) | 2.52 (-2.31) | 2.14 (-0.06) | 3.03 (-1.80) | 2.54 (0.13) |
| A New Discovery | 3.86 (-2.12) | 5.07 (-0.91) ! | 3.85 (1.45) | 2.63 (-1.36) | 3.12 (-2.86) | 2.65 (-0.07) | 3.76 (-2.23) | 3.16 (0.16) |
| Curiosities | 2.53 (-2.55) ! | 3.33 (-1.76) ! | 2.44 (0.41) | 1.78 (-1.61) | 2.15 (-2.93) | 1.75 (-0.56) | 2.54 (-2.55) ! | 2.04 (-0.50) |
| Picking Up | 2.65 (-4.11) ! | 3.54 (-3.22) ! | 2.54 (-0.16) | 2.04 (-2.46) | 2.46 (-4.30) ! | 1.90 (-1.18) | 2.83 (-3.93) ! | 2.16 (-1.22) |
| Grand Entrance | 2.73 (-3.61) ! | 3.60 (-2.74) ! | 2.57 (0.03) ! | 1.95 (-2.27) | 2.38 (-3.95) ! | 1.91 (-0.97) | 2.78 (-3.56) ! | 2.17 (-1.00) |
| The View | 3.48 (-4.65) ! | 4.62 (-3.52) ! | 3.34 (0.09) | 2.55 (-2.87) | 3.08 (-5.05) ! | 2.45 (-1.25) | 3.60 (-4.53) ! | 2.81 (-1.25) |
| Reminisce | 2.76 (-4.33) ! | 3.67 (-3.42) ! | 2.60 (-0.24) | 2.05 (-2.68) | 2.50 (-4.59) ! | 1.96 (-1.27) | 2.90 (-4.20) ! | 2.21 (-1.33) |
| Funhouse Stumble | 6.09 (-3.28) | 7.96 (-1.41) ! | 6.07 (2.32) | 4.13 (-2.12) | 4.89 (-4.48) | 4.13 (-0.13) | 5.91 (-3.46) | 4.98 (0.30) |
| Midnight Junction | 4.35 (-0.62) | 5.62 (0.65) | 4.38 (2.40) | 2.79 (-0.52) | 3.28 (-1.68) | 2.87 (0.62) | 4.04 (-0.92) | 3.55 (1.07) |
| Phantom Strut | 4.41 (-0.73) | 5.68 (0.55) ! | 4.41 (2.36) | 2.85 (-0.57) | 3.37 (-1.76) | 2.91 (0.58) | 4.10 (-1.03) | 3.58 (1.02) |
| Silhouette Ballroom | 2.94 (-1.21) | 3.83 (-0.32) ! | 2.96 (1.30) | 1.98 (-0.78) | 2.33 (-1.81) | 1.97 (0.08) | 2.83 (-1.32) | 2.42 (0.34) |
| Building | 6.00 (-0.21) | 7.88 (1.68) ! | 6.07 (3.58) | 3.87 (-0.27) | 4.54 (-1.66) | 4.13 (1.31) | 5.56 (-0.64) | 4.91 (1.80) |

## Tank ratio, 2 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Platform Zero | 0.67 (0.18) | 0.87 (0.38) | 0.70 (0.50) | 0.42 (0.10) | 0.49 (0.00) | 0.44 (0.22) | 0.61 (0.12) | 0.56 (0.31) |
| Ascending | 1.15 (-0.78) | 1.51 (-0.42) | 1.15 (0.38) | 0.81 (-0.47) | 0.96 (-0.97) | 0.79 (-0.09) | 1.14 (-0.78) | 0.94 (-0.02) |
| Arrival | 0.74 (-0.22) | 0.96 (0.00) | 0.74 (0.36) | 0.49 (-0.15) | 0.58 (-0.38) | 0.50 (0.06) | 0.70 (-0.26) | 0.60 (0.13) |
| Space | 0.73 (-0.09) | 0.95 (0.13) | 0.74 (0.41) | 0.48 (-0.07) | 0.56 (-0.26) | 0.49 (0.12) | 0.68 (-0.14) | 0.60 (0.19) |
| Adventure Awaits | 1.56 (-0.85) | 2.05 (-0.37) | 1.55 (0.58) | 1.06 (-0.55) | 1.26 (-1.15) | 1.07 (-0.03) | 1.51 (-0.90) | 1.27 (0.06) |
| A New Discovery | 1.93 (-1.06) | 2.54 (-0.46) | 1.92 (0.73) | 1.32 (-0.68) | 1.56 (-1.43) | 1.32 (-0.04) | 1.88 (-1.11) | 1.58 (0.08) |
| Curiosities | 1.27 (-1.28) | 1.67 (-0.88) | 1.22 (0.20) | 0.89 (-0.80) | 1.08 (-1.47) | 0.88 (-0.28) | 1.27 (-1.27) | 1.02 (-0.25) |
| Picking Up | 1.32 (-2.06) | 1.77 (-1.61) | 1.27 (-0.08) | 1.02 (-1.23) | 1.23 (-2.15) | 0.95 (-0.59) | 1.41 (-1.97) | 1.08 (-0.61) |
| Grand Entrance | 1.37 (-1.80) | 1.80 (-1.37) | 1.28 (0.02) | 0.98 (-1.14) | 1.19 (-1.98) | 0.95 (-0.49) | 1.39 (-1.78) | 1.09 (-0.50) |
| The View | 1.74 (-2.33) | 2.31 (-1.76) | 1.67 (0.04) | 1.27 (-1.44) | 1.54 (-2.53) | 1.22 (-0.62) | 1.80 (-2.26) | 1.41 (-0.63) |
| Reminisce | 1.38 (-2.17) | 1.83 (-1.71) | 1.30 (-0.12) | 1.03 (-1.34) | 1.25 (-2.30) | 0.98 (-0.63) | 1.45 (-2.10) | 1.11 (-0.67) |
| Funhouse Stumble | 3.05 (-1.64) | 3.98 (-0.70) | 3.04 (1.16) | 2.07 (-1.06) | 2.45 (-2.24) | 2.07 (-0.06) | 2.96 (-1.73) | 2.49 (0.15) |
| Midnight Junction | 2.17 (-0.31) | 2.81 (0.33) | 2.19 (1.20) | 1.40 (-0.26) | 1.64 (-0.84) | 1.44 (0.31) | 2.02 (-0.46) | 1.78 (0.54) |
| Phantom Strut | 2.20 (-0.36) | 2.84 (0.27) | 2.20 (1.18) | 1.42 (-0.29) | 1.69 (-0.88) | 1.45 (0.29) | 2.05 (-0.51) | 1.79 (0.51) |
| Silhouette Ballroom | 1.47 (-0.60) | 1.91 (-0.16) | 1.48 (0.65) | 0.99 (-0.39) | 1.17 (-0.91) | 0.98 (0.04) | 1.42 (-0.66) | 1.21 (0.17) |
| Building | 3.00 (-0.10) | 3.94 (0.84) | 3.03 (1.79) | 1.93 (-0.13) | 2.27 (-0.83) | 2.06 (0.65) | 2.78 (-0.32) | 2.45 (0.90) |

## Tank ratio, 4 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Platform Zero | 0.34 (0.09) | 0.43 (0.19) | 0.35 (0.25) | 0.21 (0.05) | 0.24 (0.00) | 0.22 (0.11) | 0.31 (0.06) | 0.28 (0.16) |
| Ascending | 0.57 (-0.39) | 0.75 (-0.21) | 0.57 (0.19) | 0.40 (-0.24) | 0.48 (-0.48) | 0.39 (-0.04) | 0.57 (-0.39) | 0.47 (-0.01) |
| Arrival | 0.37 (-0.11) | 0.48 (0.00) | 0.37 (0.18) | 0.25 (-0.07) | 0.29 (-0.19) | 0.25 (0.03) | 0.35 (-0.13) | 0.30 (0.06) |
| Space | 0.37 (-0.05) | 0.48 (0.07) | 0.37 (0.21) | 0.24 (-0.04) | 0.28 (-0.13) | 0.25 (0.06) | 0.34 (-0.07) | 0.30 (0.09) |
| Adventure Awaits | 0.78 (-0.43) | 1.02 (-0.18) | 0.77 (0.29) | 0.53 (-0.27) | 0.63 (-0.58) | 0.53 (-0.01) | 0.76 (-0.45) | 0.64 (0.03) |
| A New Discovery | 0.97 (-0.53) | 1.27 (-0.23) | 0.96 (0.36) | 0.66 (-0.34) | 0.78 (-0.72) | 0.66 (-0.02) | 0.94 (-0.56) | 0.79 (0.04) |
| Curiosities | 0.63 (-0.64) | 0.83 (-0.44) | 0.61 (0.10) | 0.45 (-0.40) | 0.54 (-0.73) | 0.44 (-0.14) | 0.63 (-0.64) | 0.51 (-0.13) |
| Picking Up | 0.66 (-1.03) | 0.89 (-0.80) | 0.64 (-0.04) | 0.51 (-0.62) | 0.62 (-1.07) | 0.47 (-0.29) | 0.71 (-0.98) | 0.54 (-0.31) |
| Grand Entrance | 0.68 (-0.90) | 0.90 (-0.69) | 0.64 (0.01) | 0.49 (-0.57) | 0.60 (-0.99) | 0.48 (-0.24) | 0.70 (-0.89) | 0.54 (-0.25) |
| The View | 0.87 (-1.16) | 1.15 (-0.88) | 0.83 (0.02) | 0.64 (-0.72) | 0.77 (-1.26) | 0.61 (-0.31) | 0.90 (-1.13) | 0.70 (-0.31) |
| Reminisce | 0.69 (-1.08) | 0.92 (-0.86) | 0.65 (-0.06) | 0.51 (-0.67) | 0.63 (-1.15) | 0.49 (-0.32) | 0.72 (-1.05) | 0.55 (-0.33) |
| Funhouse Stumble | 1.52 (-0.82) | 1.99 (-0.35) | 1.52 (0.58) | 1.03 (-0.53) | 1.22 (-1.12) | 1.03 (-0.03) | 1.48 (-0.87) | 1.25 (0.07) |
| Midnight Junction | 1.09 (-0.15) | 1.40 (0.16) | 1.10 (0.60) | 0.70 (-0.13) | 0.82 (-0.42) | 0.72 (0.15) | 1.01 (-0.23) | 0.89 (0.27) |
| Phantom Strut | 1.10 (-0.18) | 1.42 (0.14) | 1.10 (0.59) | 0.71 (-0.14) | 0.84 (-0.44) | 0.73 (0.14) | 1.03 (-0.26) | 0.90 (0.25) |
| Silhouette Ballroom | 0.74 (-0.30) | 0.96 (-0.08) | 0.74 (0.32) | 0.50 (-0.20) | 0.58 (-0.45) | 0.49 (0.02) | 0.71 (-0.33) | 0.60 (0.09) |
| Building | 1.50 (-0.05) | 1.97 (0.42) | 1.52 (0.90) | 0.97 (-0.07) | 1.14 (-0.42) | 1.03 (0.33) | 1.39 (-0.16) | 1.23 (0.45) |

## Fuel budget — per-note fuel by discovering ship (docs/audits/ENERGY_AUDIT.md §9)

Budget ON. Default tightness 1.00, cruise 0.20 s/note, access 0.08 cells per dust/note (cap 8), clamp 2–25. Flat = the old role-scaled NoteFuel (mean over bins). Dust = wall fraction × grid; trap = tier target cost/note.

| Phase | Motif | Tight | Dust | Notes/round | Trap/note | Flat | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Simple Loops | Platform Zero | 1.00 | 240 | 4 | 0.5 | 10.9 | 25.0 | 20.3 | 23.2 | 17.2 | 7.0 | 24.6 | 16.7 | 19.5 |
| Phase One | Ascending | 0.32 | 246 | 11 | 4.5 | 10.9 | 9.9 | 7.4 | 8.4 | 6.3 | 2.6 | 8.8 | 6.1 | 7.1 |
| Phase One | Arrival | 1.00 | 251 | 9 | 2.0 | 10.9 | 20.8 | 16.0 | 18.6 | 13.2 | 5.5 | 19.9 | 12.8 | 15.2 |
| Phase One | Space | 1.00 | 343 | 8 | 2.0 | 10.9 | 25.0 | 19.3 | 22.2 | 16.3 | 6.7 | 23.5 | 15.8 | 18.5 |
| Phase One | Adventure Awaits | 1.00 | 324 | 12 | 4.5 | 10.9 | 25.0 | 24.0 | 25.0 | 20.7 | 8.4 | 25.0 | 20.1 | 23.1 |
| Phase One | A New Discovery | 1.00 | 324 | 17.3 | 4.5 | 11.1 | 25.0 | 22.2 | 25.0 | 19.0 | 7.7 | 25.0 | 18.4 | 21.3 |
| New World | Curiosities | 1.00 | 286 | 26.7 | 0.0 | 11.1 | 7.3 | 6.7 | 8.7 | 4.7 | 2.2 | 9.6 | 4.3 | 6.2 |
| New World | Picking Up | 1.00 | 286 | 30 | 0.0 | 11.1 | 6.9 | 6.5 | 8.5 | 4.4 | 2.1 | 9.3 | 4.1 | 5.9 |
| New World | Grand Entrance | 1.00 | 296 | 34 | 0.0 | 11.1 | 6.6 | 6.3 | 8.3 | 4.3 | 2.0 | 9.1 | 3.9 | 5.8 |
| New World | The View | 1.00 | 286 | 29 | 0.0 | 11.1 | 7.0 | 6.5 | 8.5 | 4.5 | 2.1 | 9.4 | 4.2 | 6.0 |
| New World | Reminisce | 1.00 | 296 | 35 | 0.0 | 11.1 | 6.5 | 6.2 | 8.2 | 4.2 | 2.0 | 9.1 | 3.9 | 5.7 |
| Get to Work | Funhouse Stumble | 1.00 | 241 | 22 | 0.0 | 10.8 | 7.3 | 6.8 | 8.8 | 4.7 | 2.2 | 9.7 | 4.4 | 6.2 |
| Get to Work | Midnight Junction | 1.00 | 198 | 17.5 | 0.0 | 9.8 | 7.4 | 6.9 | 8.9 | 4.8 | 2.2 | 9.7 | 4.5 | 6.3 |
| Get to Work | Phantom Strut | 1.00 | 184 | 27.4 | 0.0 | 9.1 | 6.0 | 5.8 | 7.8 | 3.9 | 2.0 | 8.6 | 3.5 | 5.3 |
| Get to Work | Silhouette Ballroom | 1.00 | 173 | 13 | 0.0 | 10.7 | 8.1 | 7.3 | 9.3 | 5.2 | 2.4 | 10.2 | 4.9 | 6.7 |
| Get to Work | Building | 1.00 | 548 | 16 | 0.0 | 9.8 | 14.8 | 11.9 | 14.3 | 9.5 | 4.0 | 15.3 | 9.0 | 11.2 |

## Full data (CSV)

<details><summary>phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio</summary>

```csv
phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio
Simple Loops,Platform Zero,Chonky,1,mean,67.3,49.0,4.22,35.4,50,1.346,0.366
Simple Loops,Platform Zero,Chonky,2,mean,33.7,24.5,2.11,17.7,50,0.673,0.183
Simple Loops,Platform Zero,Chonky,3,mean,22.4,16.3,1.41,11.8,50,0.449,0.122
Simple Loops,Platform Zero,Chonky,4,mean,16.8,12.3,1.05,8.8,50,0.337,0.091
Simple Loops,Platform Zero,Chonky,1,cheapest,64.5,16.6,4.17,32.4,50,1.289,0.957
Simple Loops,Platform Zero,Chonky,2,cheapest,32.2,8.3,2.09,16.2,50,0.645,0.479
Simple Loops,Platform Zero,Chonky,3,cheapest,21.5,5.5,1.39,10.8,50,0.430,0.319
Simple Loops,Platform Zero,Chonky,4,cheapest,16.1,4.2,1.04,8.1,50,0.322,0.239
Simple Loops,Platform Zero,Cruz,1,mean,87.0,49.0,4.35,46.2,50,1.739,0.759
Simple Loops,Platform Zero,Cruz,2,mean,43.5,24.5,2.18,23.1,50,0.870,0.379
Simple Loops,Platform Zero,Cruz,3,mean,29.0,16.3,1.45,15.4,50,0.580,0.253
Simple Loops,Platform Zero,Cruz,4,mean,21.7,12.3,1.09,11.5,50,0.435,0.190
Simple Loops,Platform Zero,Cruz,1,cheapest,82.2,16.6,4.27,41.2,50,1.645,1.313
Simple Loops,Platform Zero,Cruz,2,cheapest,41.1,8.3,2.13,20.6,50,0.822,0.656
Simple Loops,Platform Zero,Cruz,3,cheapest,27.4,5.5,1.42,13.7,50,0.548,0.438
Simple Loops,Platform Zero,Cruz,4,cheapest,20.6,4.2,1.07,10.3,50,0.411,0.328
Simple Loops,Platform Zero,Howler,1,mean,174.9,49.0,4.24,90.6,125,1.400,1.007
Simple Loops,Platform Zero,Howler,2,mean,87.5,24.5,2.12,45.3,125,0.700,0.504
Simple Loops,Platform Zero,Howler,3,mean,58.3,16.3,1.41,30.2,125,0.467,0.336
Simple Loops,Platform Zero,Howler,4,mean,43.7,12.3,1.06,22.6,125,0.350,0.252
Simple Loops,Platform Zero,Howler,1,cheapest,169.3,16.6,4.18,84.8,125,1.355,1.222
Simple Loops,Platform Zero,Howler,2,cheapest,84.7,8.3,2.09,42.4,125,0.677,0.611
Simple Loops,Platform Zero,Howler,3,cheapest,56.4,5.5,1.39,28.3,125,0.452,0.407
Simple Loops,Platform Zero,Howler,4,cheapest,42.3,4.2,1.05,21.2,125,0.339,0.305
Simple Loops,Platform Zero,Sandwave,1,mean,63.3,49.0,4.46,35.8,75,0.844,0.191
Simple Loops,Platform Zero,Sandwave,2,mean,31.7,24.5,2.23,17.9,75,0.422,0.095
Simple Loops,Platform Zero,Sandwave,3,mean,21.1,16.3,1.49,11.9,75,0.281,0.064
Simple Loops,Platform Zero,Sandwave,4,mean,15.8,12.3,1.11,8.9,75,0.211,0.048
Simple Loops,Platform Zero,Sandwave,1,cheapest,55.7,16.6,4.25,28.0,75,0.743,0.521
Simple Loops,Platform Zero,Sandwave,2,cheapest,27.9,8.3,2.12,14.0,75,0.371,0.261
Simple Loops,Platform Zero,Sandwave,3,cheapest,18.6,5.5,1.42,9.3,75,0.248,0.174
Simple Loops,Platform Zero,Sandwave,4,cheapest,13.9,4.2,1.06,7.0,75,0.186,0.130
Simple Loops,Platform Zero,Squiggle,1,mean,48.7,49.0,4.40,27.8,50,0.974,-0.007
Simple Loops,Platform Zero,Squiggle,2,mean,24.3,24.5,2.20,13.9,50,0.487,-0.003
Simple Loops,Platform Zero,Squiggle,3,mean,16.2,16.3,1.47,9.3,50,0.325,-0.002
Simple Loops,Platform Zero,Squiggle,4,mean,12.2,12.3,1.10,6.9,50,0.243,-0.002
Simple Loops,Platform Zero,Squiggle,1,cheapest,42.4,16.6,4.25,21.3,50,0.849,0.517
Simple Loops,Platform Zero,Squiggle,2,cheapest,21.2,8.3,2.12,10.7,50,0.424,0.258
Simple Loops,Platform Zero,Squiggle,3,cheapest,14.1,5.5,1.42,7.1,50,0.283,0.172
Simple Loops,Platform Zero,Squiggle,4,cheapest,10.6,4.2,1.06,5.3,50,0.212,0.129
Simple Loops,Platform Zero,Swoop,1,mean,97.2,49.0,4.55,52.2,110,0.884,0.438
Simple Loops,Platform Zero,Swoop,2,mean,48.6,24.5,2.27,26.1,110,0.442,0.219
Simple Loops,Platform Zero,Swoop,3,mean,32.4,16.3,1.52,17.4,110,0.295,0.146
Simple Loops,Platform Zero,Swoop,4,mean,24.3,12.3,1.14,13.1,110,0.221,0.109
Simple Loops,Platform Zero,Swoop,1,cheapest,90.6,16.6,4.41,45.4,110,0.823,0.672
Simple Loops,Platform Zero,Swoop,2,cheapest,45.3,8.3,2.20,22.7,110,0.412,0.336
Simple Loops,Platform Zero,Swoop,3,cheapest,30.2,5.5,1.47,15.1,110,0.274,0.224
Simple Loops,Platform Zero,Swoop,4,cheapest,22.6,4.2,1.10,11.4,110,0.206,0.168
Simple Loops,Platform Zero,Tumble,1,mean,61.1,49.0,4.31,33.8,50,1.222,0.241
Simple Loops,Platform Zero,Tumble,2,mean,30.5,24.5,2.16,16.9,50,0.611,0.121
Simple Loops,Platform Zero,Tumble,3,mean,20.4,16.3,1.44,11.3,50,0.407,0.080
Simple Loops,Platform Zero,Tumble,4,mean,15.3,12.3,1.08,8.5,50,0.305,0.060
Simple Loops,Platform Zero,Tumble,1,cheapest,55.2,16.6,4.21,27.7,50,1.103,0.771
Simple Loops,Platform Zero,Tumble,2,cheapest,27.6,8.3,2.10,13.9,50,0.552,0.386
Simple Loops,Platform Zero,Tumble,3,cheapest,18.4,5.5,1.40,9.2,50,0.368,0.257
Simple Loops,Platform Zero,Tumble,4,cheapest,13.8,4.2,1.05,6.9,50,0.276,0.193
Simple Loops,Platform Zero,Zip,1,mean,111.8,49.0,4.24,58.7,100,1.118,0.628
Simple Loops,Platform Zero,Zip,2,mean,55.9,24.5,2.12,29.4,100,0.559,0.314
Simple Loops,Platform Zero,Zip,3,mean,37.3,16.3,1.41,19.6,100,0.373,0.209
Simple Loops,Platform Zero,Zip,4,mean,27.9,12.3,1.06,14.7,100,0.279,0.157
Simple Loops,Platform Zero,Zip,1,cheapest,106.7,16.6,4.18,53.5,100,1.067,0.901
Simple Loops,Platform Zero,Zip,2,cheapest,53.4,8.3,2.09,26.7,100,0.534,0.451
Simple Loops,Platform Zero,Zip,3,cheapest,35.6,5.5,1.39,17.8,100,0.356,0.300
Simple Loops,Platform Zero,Zip,4,cheapest,26.7,4.2,1.05,13.4,100,0.267,0.225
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
Phase One,A New Discovery,Chonky,1,mean,193.2,299.3,11.04,41.9,50,3.864,-2.123
Phase One,A New Discovery,Chonky,2,mean,96.6,149.7,5.52,20.9,50,1.932,-1.061
Phase One,A New Discovery,Chonky,3,mean,64.4,99.8,3.68,14.0,50,1.288,-0.708
Phase One,A New Discovery,Chonky,4,mean,48.3,74.8,2.76,10.5,50,0.966,-0.531
Phase One,A New Discovery,Chonky,1,cheapest,185.9,247.6,10.95,39.9,50,3.717,-1.235
Phase One,A New Discovery,Chonky,2,cheapest,92.9,123.8,5.48,19.9,50,1.859,-0.617
Phase One,A New Discovery,Chonky,3,cheapest,62.0,82.5,3.65,13.3,50,1.239,-0.412
Phase One,A New Discovery,Chonky,4,cheapest,46.5,61.9,2.74,10.0,50,0.929,-0.309
Phase One,A New Discovery,Cruz,1,mean,253.6,299.3,11.70,54.3,50,5.072,-0.914
Phase One,A New Discovery,Cruz,2,mean,126.8,149.7,5.85,27.1,50,2.536,-0.457
Phase One,A New Discovery,Cruz,3,mean,84.5,99.8,3.90,18.1,50,1.691,-0.305
Phase One,A New Discovery,Cruz,4,mean,63.4,74.8,2.93,13.6,50,1.268,-0.229
Phase One,A New Discovery,Cruz,1,cheapest,243.1,247.6,11.54,52.3,50,4.862,-0.090
Phase One,A New Discovery,Cruz,2,cheapest,121.5,123.8,5.77,26.1,50,2.431,-0.045
Phase One,A New Discovery,Cruz,3,cheapest,81.0,82.5,3.85,17.4,50,1.621,-0.030
Phase One,A New Discovery,Cruz,4,cheapest,60.8,61.9,2.88,13.1,50,1.215,-0.023
Phase One,A New Discovery,Howler,1,mean,480.7,299.3,11.18,100.1,125,3.846,1.451
Phase One,A New Discovery,Howler,2,mean,240.4,149.7,5.59,50.1,125,1.923,0.726
Phase One,A New Discovery,Howler,3,mean,160.2,99.8,3.73,33.4,125,1.282,0.484
Phase One,A New Discovery,Howler,4,mean,120.2,74.8,2.79,25.0,125,0.961,0.363
Phase One,A New Discovery,Howler,1,cheapest,468.7,247.6,11.06,98.1,125,3.750,1.769
Phase One,A New Discovery,Howler,2,cheapest,234.4,123.8,5.53,49.1,125,1.875,0.884
Phase One,A New Discovery,Howler,3,cheapest,156.2,82.5,3.69,32.7,125,1.250,0.590
Phase One,A New Discovery,Howler,4,cheapest,117.2,61.9,2.76,24.5,125,0.937,0.442
Phase One,A New Discovery,Sandwave,1,mean,197.5,299.3,12.16,42.6,75,2.634,-1.357
Phase One,A New Discovery,Sandwave,2,mean,98.8,149.7,6.08,21.3,75,1.317,-0.679
Phase One,A New Discovery,Sandwave,3,mean,65.8,99.8,4.05,14.2,75,0.878,-0.452
Phase One,A New Discovery,Sandwave,4,mean,49.4,74.8,3.04,10.7,75,0.658,-0.339
Phase One,A New Discovery,Sandwave,1,cheapest,182.8,247.6,11.80,39.1,75,2.437,-0.864
Phase One,A New Discovery,Sandwave,2,cheapest,91.4,123.8,5.90,19.6,75,1.219,-0.432
Phase One,A New Discovery,Sandwave,3,cheapest,60.9,82.5,3.93,13.0,75,0.812,-0.288
Phase One,A New Discovery,Sandwave,4,cheapest,45.7,61.9,2.95,9.8,75,0.609,-0.216
Phase One,A New Discovery,Squiggle,1,mean,156.2,299.3,11.87,33.5,50,3.124,-2.863
Phase One,A New Discovery,Squiggle,2,mean,78.1,149.7,5.94,16.7,50,1.562,-1.432
Phase One,A New Discovery,Squiggle,3,mean,52.1,99.8,3.96,11.2,50,1.041,-0.954
Phase One,A New Discovery,Squiggle,4,mean,39.0,74.8,2.97,8.4,50,0.781,-0.716
Phase One,A New Discovery,Squiggle,1,cheapest,143.4,247.6,11.57,31.3,50,2.869,-2.083
Phase One,A New Discovery,Squiggle,2,cheapest,71.7,123.8,5.78,15.6,50,1.434,-1.042
Phase One,A New Discovery,Squiggle,3,cheapest,47.8,82.5,3.86,10.4,50,0.956,-0.694
Phase One,A New Discovery,Squiggle,4,cheapest,35.9,61.9,2.89,7.8,50,0.717,-0.521
Phase One,A New Discovery,Swoop,1,mean,291.3,299.3,12.65,62.2,110,2.648,-0.073
Phase One,A New Discovery,Swoop,2,mean,145.7,149.7,6.32,31.1,110,1.324,-0.036
Phase One,A New Discovery,Swoop,3,mean,97.1,99.8,4.22,20.7,110,0.883,-0.024
Phase One,A New Discovery,Swoop,4,mean,72.8,74.8,3.16,15.6,110,0.662,-0.018
Phase One,A New Discovery,Swoop,1,cheapest,277.4,247.6,12.38,60.2,110,2.522,0.271
Phase One,A New Discovery,Swoop,2,cheapest,138.7,123.8,6.19,30.1,110,1.261,0.135
Phase One,A New Discovery,Swoop,3,cheapest,92.5,82.5,4.13,20.1,110,0.841,0.090
Phase One,A New Discovery,Swoop,4,cheapest,69.4,61.9,3.09,15.1,110,0.630,0.068
Phase One,A New Discovery,Tumble,1,mean,187.8,299.3,11.49,39.9,50,3.757,-2.230
Phase One,A New Discovery,Tumble,2,mean,93.9,149.7,5.75,19.9,50,1.878,-1.115
Phase One,A New Discovery,Tumble,3,mean,62.6,99.8,3.83,13.3,50,1.252,-0.743
Phase One,A New Discovery,Tumble,4,mean,47.0,74.8,2.87,10.0,50,0.939,-0.557
Phase One,A New Discovery,Tumble,1,cheapest,176.1,247.6,11.31,37.9,50,3.521,-1.431
Phase One,A New Discovery,Tumble,2,cheapest,88.0,123.8,5.65,18.9,50,1.761,-0.715
Phase One,A New Discovery,Tumble,3,cheapest,58.7,82.5,3.77,12.6,50,1.174,-0.477
Phase One,A New Discovery,Tumble,4,cheapest,44.0,61.9,2.83,9.5,50,0.880,-0.358
Phase One,A New Discovery,Zip,1,mean,315.7,299.3,11.18,66.4,100,3.157,0.164
Phase One,A New Discovery,Zip,2,mean,157.9,149.7,5.59,33.2,100,1.579,0.082
Phase One,A New Discovery,Zip,3,mean,105.2,99.8,3.73,22.1,100,1.052,0.055
Phase One,A New Discovery,Zip,4,mean,78.9,74.8,2.79,16.6,100,0.789,0.041
Phase One,A New Discovery,Zip,1,cheapest,305.0,247.6,11.06,64.4,100,3.050,0.574
Phase One,A New Discovery,Zip,2,cheapest,152.5,123.8,5.53,32.2,100,1.525,0.287
Phase One,A New Discovery,Zip,3,cheapest,101.7,82.5,3.69,21.5,100,1.017,0.191
Phase One,A New Discovery,Zip,4,cheapest,76.2,61.9,2.76,16.1,100,0.762,0.143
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
Get to Work,Funhouse Stumble,Chonky,1,mean,304.7,468.6,17.46,39.1,50,6.093,-3.279
Get to Work,Funhouse Stumble,Chonky,2,mean,152.3,234.3,8.73,19.6,50,3.047,-1.639
Get to Work,Funhouse Stumble,Chonky,3,mean,101.6,156.2,5.82,13.0,50,2.031,-1.093
Get to Work,Funhouse Stumble,Chonky,4,mean,76.2,117.2,4.37,9.8,50,1.523,-0.820
Get to Work,Funhouse Stumble,Chonky,1,cheapest,304.1,420.2,17.45,38.9,50,6.083,-2.321
Get to Work,Funhouse Stumble,Chonky,2,cheapest,152.1,210.1,8.73,19.5,50,3.041,-1.161
Get to Work,Funhouse Stumble,Chonky,3,cheapest,101.4,140.1,5.82,13.0,50,2.028,-0.774
Get to Work,Funhouse Stumble,Chonky,4,cheapest,76.0,105.1,4.36,9.7,50,1.521,-0.580
Get to Work,Funhouse Stumble,Cruz,1,mean,398.2,468.6,18.40,50.9,50,7.964,-1.408
Get to Work,Funhouse Stumble,Cruz,2,mean,199.1,234.3,9.20,25.4,50,3.982,-0.704
Get to Work,Funhouse Stumble,Cruz,3,mean,132.7,156.2,6.13,17.0,50,2.655,-0.469
Get to Work,Funhouse Stumble,Cruz,4,mean,99.5,117.2,4.60,12.7,50,1.991,-0.352
Get to Work,Funhouse Stumble,Cruz,1,cheapest,394.8,420.2,18.35,50.1,50,7.895,-0.509
Get to Work,Funhouse Stumble,Cruz,2,cheapest,197.4,210.1,9.17,25.0,50,3.948,-0.254
Get to Work,Funhouse Stumble,Cruz,3,cheapest,131.6,140.1,6.12,16.7,50,2.632,-0.170
Get to Work,Funhouse Stumble,Cruz,4,cheapest,98.7,105.1,4.59,12.5,50,1.974,-0.127
Get to Work,Funhouse Stumble,Howler,1,mean,759.0,468.6,17.67,96.1,125,6.072,2.323
Get to Work,Funhouse Stumble,Howler,2,mean,379.5,234.3,8.84,48.1,125,3.036,1.162
Get to Work,Funhouse Stumble,Howler,3,mean,253.0,156.2,5.89,32.0,125,2.024,0.774
Get to Work,Funhouse Stumble,Howler,4,mean,189.8,117.2,4.42,24.0,125,1.518,0.581
Get to Work,Funhouse Stumble,Howler,1,cheapest,754.7,420.2,17.62,95.1,125,6.037,2.676
Get to Work,Funhouse Stumble,Howler,2,cheapest,377.3,210.1,8.81,47.5,125,3.019,1.338
Get to Work,Funhouse Stumble,Howler,3,cheapest,251.6,140.1,5.87,31.7,125,2.012,0.892
Get to Work,Funhouse Stumble,Howler,4,cheapest,188.7,105.1,4.41,23.8,125,1.509,0.669
Get to Work,Funhouse Stumble,Sandwave,1,mean,309.9,468.6,19.12,42.2,75,4.132,-2.116
Get to Work,Funhouse Stumble,Sandwave,2,mean,154.9,234.3,9.56,21.1,75,2.066,-1.058
Get to Work,Funhouse Stumble,Sandwave,3,mean,103.3,156.2,6.37,14.1,75,1.377,-0.705
Get to Work,Funhouse Stumble,Sandwave,4,mean,77.5,117.2,4.78,10.6,75,1.033,-0.529
Get to Work,Funhouse Stumble,Sandwave,1,cheapest,298.2,420.2,18.71,38.3,75,3.975,-1.627
Get to Work,Funhouse Stumble,Sandwave,2,cheapest,149.1,210.1,9.36,19.1,75,1.988,-0.814
Get to Work,Funhouse Stumble,Sandwave,3,cheapest,99.4,140.1,6.24,12.8,75,1.325,-0.542
Get to Work,Funhouse Stumble,Sandwave,4,cheapest,74.5,105.1,4.68,9.6,75,0.994,-0.407
Get to Work,Funhouse Stumble,Squiggle,1,mean,244.7,468.6,18.65,33.2,50,4.895,-4.477
Get to Work,Funhouse Stumble,Squiggle,2,mean,122.4,234.3,9.33,16.6,50,2.447,-2.239
Get to Work,Funhouse Stumble,Squiggle,3,mean,81.6,156.2,6.22,11.1,50,1.632,-1.492
Get to Work,Funhouse Stumble,Squiggle,4,mean,61.2,117.2,4.66,8.3,50,1.224,-1.119
Get to Work,Funhouse Stumble,Squiggle,1,cheapest,236.0,420.2,18.39,30.2,50,4.720,-3.684
Get to Work,Funhouse Stumble,Squiggle,2,cheapest,118.0,210.1,9.19,15.1,50,2.360,-1.842
Get to Work,Funhouse Stumble,Squiggle,3,cheapest,78.7,140.1,6.13,10.1,50,1.573,-1.228
Get to Work,Funhouse Stumble,Squiggle,4,cheapest,59.0,105.1,4.60,7.6,50,1.180,-0.921
Get to Work,Funhouse Stumble,Swoop,1,mean,454.6,468.6,19.74,58.3,110,4.133,-0.127
Get to Work,Funhouse Stumble,Swoop,2,mean,227.3,234.3,9.87,29.1,110,2.066,-0.064
Get to Work,Funhouse Stumble,Swoop,3,mean,151.5,156.2,6.58,19.4,110,1.378,-0.042
Get to Work,Funhouse Stumble,Swoop,4,mean,113.6,117.2,4.94,14.6,110,1.033,-0.032
Get to Work,Funhouse Stumble,Swoop,1,cheapest,448.5,420.2,19.63,56.7,110,4.077,0.257
Get to Work,Funhouse Stumble,Swoop,2,cheapest,224.3,210.1,9.82,28.3,110,2.039,0.129
Get to Work,Funhouse Stumble,Swoop,3,cheapest,149.5,140.1,6.54,18.9,110,1.359,0.086
Get to Work,Funhouse Stumble,Swoop,4,cheapest,112.1,105.1,4.91,14.2,110,1.019,0.064
Get to Work,Funhouse Stumble,Tumble,1,mean,295.5,468.6,18.13,39.0,50,5.911,-3.461
Get to Work,Funhouse Stumble,Tumble,2,mean,147.8,234.3,9.06,19.5,50,2.955,-1.731
Get to Work,Funhouse Stumble,Tumble,3,mean,98.5,156.2,6.04,13.0,50,1.970,-1.154
Get to Work,Funhouse Stumble,Tumble,4,mean,73.9,117.2,4.53,9.8,50,1.478,-0.865
Get to Work,Funhouse Stumble,Tumble,1,cheapest,288.0,420.2,17.99,36.7,50,5.760,-2.644
Get to Work,Funhouse Stumble,Tumble,2,cheapest,144.0,210.1,8.99,18.3,50,2.880,-1.322
Get to Work,Funhouse Stumble,Tumble,3,cheapest,96.0,140.1,6.00,12.2,50,1.920,-0.881
Get to Work,Funhouse Stumble,Tumble,4,cheapest,72.0,105.1,4.50,9.2,50,1.440,-0.661
Get to Work,Funhouse Stumble,Zip,1,mean,498.2,468.6,17.66,63.4,100,4.982,0.296
Get to Work,Funhouse Stumble,Zip,2,mean,249.1,234.3,8.83,31.7,100,2.491,0.148
Get to Work,Funhouse Stumble,Zip,3,mean,166.1,156.2,5.89,21.1,100,1.661,0.099
Get to Work,Funhouse Stumble,Zip,4,mean,124.6,117.2,4.42,15.8,100,1.246,0.074
Get to Work,Funhouse Stumble,Zip,1,cheapest,493.7,420.2,17.61,62.3,100,4.937,0.735
Get to Work,Funhouse Stumble,Zip,2,cheapest,246.9,210.1,8.81,31.2,100,2.469,0.368
Get to Work,Funhouse Stumble,Zip,3,cheapest,164.6,140.1,5.87,20.8,100,1.646,0.245
Get to Work,Funhouse Stumble,Zip,4,cheapest,123.4,105.1,4.40,15.6,100,1.234,0.184
Get to Work,Midnight Junction,Chonky,1,mean,217.4,248.2,12.86,38.7,50,4.349,-0.615
Get to Work,Midnight Junction,Chonky,2,mean,108.7,124.1,6.43,19.4,50,2.174,-0.308
Get to Work,Midnight Junction,Chonky,3,mean,72.5,82.7,4.29,12.9,50,1.450,-0.205
Get to Work,Midnight Junction,Chonky,4,mean,54.4,62.0,3.22,9.7,50,1.087,-0.154
Get to Work,Midnight Junction,Chonky,1,cheapest,214.2,172.8,12.82,38.7,50,4.284,0.828
Get to Work,Midnight Junction,Chonky,2,cheapest,107.1,86.4,6.41,19.4,50,2.142,0.414
Get to Work,Midnight Junction,Chonky,3,cheapest,71.4,57.6,4.27,12.9,50,1.428,0.276
Get to Work,Midnight Junction,Chonky,4,cheapest,53.5,43.2,3.21,9.7,50,1.071,0.207
Get to Work,Midnight Junction,Cruz,1,mean,280.8,248.2,13.40,49.7,50,5.615,0.651
Get to Work,Midnight Junction,Cruz,2,mean,140.4,124.1,6.70,24.9,50,2.808,0.326
Get to Work,Midnight Junction,Cruz,3,mean,93.6,82.7,4.47,16.6,50,1.872,0.217
Get to Work,Midnight Junction,Cruz,4,mean,70.2,62.0,3.35,12.4,50,1.404,0.163
Get to Work,Midnight Junction,Cruz,1,cheapest,273.2,172.8,13.29,49.7,50,5.465,2.009
Get to Work,Midnight Junction,Cruz,2,cheapest,136.6,86.4,6.64,24.9,50,2.732,1.004
Get to Work,Midnight Junction,Cruz,3,cheapest,91.1,57.6,4.43,16.6,50,1.822,0.670
Get to Work,Midnight Junction,Cruz,4,cheapest,68.3,43.2,3.32,12.4,50,1.366,0.502
Get to Work,Midnight Junction,Howler,1,mean,547.7,248.2,12.97,94.6,125,4.382,2.396
Get to Work,Midnight Junction,Howler,2,mean,273.9,124.1,6.48,47.3,125,2.191,1.198
Get to Work,Midnight Junction,Howler,3,mean,182.6,82.7,4.32,31.5,125,1.461,0.799
Get to Work,Midnight Junction,Howler,4,mean,136.9,62.0,3.24,23.7,125,1.095,0.599
Get to Work,Midnight Junction,Howler,1,cheapest,538.7,172.8,12.87,94.6,125,4.309,2.927
Get to Work,Midnight Junction,Howler,2,cheapest,269.3,86.4,6.44,47.3,125,2.155,1.464
Get to Work,Midnight Junction,Howler,3,cheapest,179.6,57.6,4.29,31.5,125,1.436,0.976
Get to Work,Midnight Junction,Howler,4,cheapest,134.7,43.2,3.22,23.7,125,1.077,0.732
Get to Work,Midnight Junction,Sandwave,1,mean,209.3,248.2,13.71,38.1,75,2.791,-0.518
Get to Work,Midnight Junction,Sandwave,2,mean,104.7,124.1,6.85,19.1,75,1.395,-0.259
Get to Work,Midnight Junction,Sandwave,3,mean,69.8,82.7,4.57,12.7,75,0.930,-0.173
Get to Work,Midnight Junction,Sandwave,4,mean,52.3,62.0,3.43,9.5,75,0.698,-0.130
Get to Work,Midnight Junction,Sandwave,1,cheapest,193.0,172.8,13.25,36.9,75,2.573,0.269
Get to Work,Midnight Junction,Sandwave,2,cheapest,96.5,86.4,6.62,18.4,75,1.287,0.135
Get to Work,Midnight Junction,Sandwave,3,cheapest,64.3,57.6,4.42,12.3,75,0.858,0.090
Get to Work,Midnight Junction,Sandwave,4,cheapest,48.2,43.2,3.31,9.2,75,0.643,0.067
Get to Work,Midnight Junction,Squiggle,1,mean,164.1,248.2,13.49,30.0,50,3.281,-1.683
Get to Work,Midnight Junction,Squiggle,2,mean,82.0,124.1,6.75,15.0,50,1.641,-0.841
Get to Work,Midnight Junction,Squiggle,3,mean,54.7,82.7,4.50,10.0,50,1.094,-0.561
Get to Work,Midnight Junction,Squiggle,4,mean,41.0,62.0,3.37,7.5,50,0.820,-0.421
Get to Work,Midnight Junction,Squiggle,1,cheapest,151.3,172.8,13.22,29.5,50,3.026,-0.430
Get to Work,Midnight Junction,Squiggle,2,cheapest,75.7,86.4,6.61,14.7,50,1.513,-0.215
Get to Work,Midnight Junction,Squiggle,3,cheapest,50.4,57.6,4.41,9.8,50,1.009,-0.143
Get to Work,Midnight Junction,Squiggle,4,cheapest,37.8,43.2,3.30,7.4,50,0.757,-0.107
Get to Work,Midnight Junction,Swoop,1,mean,316.0,248.2,14.17,56.1,110,2.873,0.616
Get to Work,Midnight Junction,Swoop,2,mean,158.0,124.1,7.08,28.0,110,1.436,0.308
Get to Work,Midnight Junction,Swoop,3,mean,105.3,82.7,4.72,18.7,110,0.958,0.205
Get to Work,Midnight Junction,Swoop,4,mean,79.0,62.0,3.54,14.0,110,0.718,0.154
Get to Work,Midnight Junction,Swoop,1,cheapest,304.6,172.8,13.96,56.1,110,2.769,1.199
Get to Work,Midnight Junction,Swoop,2,cheapest,152.3,86.4,6.98,28.0,110,1.385,0.599
Get to Work,Midnight Junction,Swoop,3,cheapest,101.5,57.6,4.65,18.7,110,0.923,0.400
Get to Work,Midnight Junction,Swoop,4,cheapest,76.2,43.2,3.49,14.0,110,0.692,0.300
Get to Work,Midnight Junction,Tumble,1,mean,202.2,248.2,13.21,36.5,50,4.044,-0.919
Get to Work,Midnight Junction,Tumble,2,mean,101.1,124.1,6.60,18.3,50,2.022,-0.460
Get to Work,Midnight Junction,Tumble,3,mean,67.4,82.7,4.40,12.2,50,1.348,-0.306
Get to Work,Midnight Junction,Tumble,4,mean,50.6,62.0,3.30,9.1,50,1.011,-0.230
Get to Work,Midnight Junction,Tumble,1,cheapest,189.9,172.8,13.01,36.0,50,3.799,0.343
Get to Work,Midnight Junction,Tumble,2,cheapest,95.0,86.4,6.51,18.0,50,1.899,0.171
Get to Work,Midnight Junction,Tumble,3,cheapest,63.3,57.6,4.34,12.0,50,1.266,0.114
Get to Work,Midnight Junction,Tumble,4,cheapest,47.5,43.2,3.25,9.0,50,0.950,0.086
Get to Work,Midnight Junction,Zip,1,mean,355.3,248.2,12.96,62.0,100,3.553,1.071
Get to Work,Midnight Junction,Zip,2,mean,177.6,124.1,6.48,31.0,100,1.776,0.535
Get to Work,Midnight Junction,Zip,3,mean,118.4,82.7,4.32,20.7,100,1.184,0.357
Get to Work,Midnight Junction,Zip,4,mean,88.8,62.0,3.24,15.5,100,0.888,0.268
Get to Work,Midnight Junction,Zip,1,cheapest,346.5,172.8,12.87,62.0,100,3.465,1.737
Get to Work,Midnight Junction,Zip,2,cheapest,173.2,86.4,6.43,31.0,100,1.732,0.868
Get to Work,Midnight Junction,Zip,3,cheapest,115.5,57.6,4.29,20.7,100,1.155,0.579
Get to Work,Midnight Junction,Zip,4,cheapest,86.6,43.2,3.22,15.5,100,0.866,0.434
Get to Work,Phantom Strut,Chonky,1,mean,220.3,256.6,12.89,40.0,50,4.405,-0.727
Get to Work,Phantom Strut,Chonky,2,mean,110.1,128.3,6.44,20.0,50,2.203,-0.363
Get to Work,Phantom Strut,Chonky,3,mean,73.4,85.5,4.30,13.3,50,1.468,-0.242
Get to Work,Phantom Strut,Chonky,4,mean,55.1,64.1,3.22,10.0,50,1.101,-0.182
Get to Work,Phantom Strut,Chonky,1,cheapest,214.0,146.4,12.79,35.9,50,4.281,1.353
Get to Work,Phantom Strut,Chonky,2,cheapest,107.0,73.2,6.40,17.9,50,2.140,0.676
Get to Work,Phantom Strut,Chonky,3,cheapest,71.3,48.8,4.26,12.0,50,1.427,0.451
Get to Work,Phantom Strut,Chonky,4,cheapest,53.5,36.6,3.20,9.0,50,1.070,0.338
Get to Work,Phantom Strut,Cruz,1,mean,284.0,256.6,13.44,51.3,50,5.679,0.547
Get to Work,Phantom Strut,Cruz,2,mean,142.0,128.3,6.72,25.7,50,2.840,0.274
Get to Work,Phantom Strut,Cruz,3,mean,94.7,85.5,4.48,17.1,50,1.893,0.182
Get to Work,Phantom Strut,Cruz,4,mean,71.0,64.1,3.36,12.8,50,1.420,0.137
Get to Work,Phantom Strut,Cruz,1,cheapest,271.4,146.4,13.23,45.4,50,5.428,2.500
Get to Work,Phantom Strut,Cruz,2,cheapest,135.7,73.2,6.61,22.7,50,2.714,1.250
Get to Work,Phantom Strut,Cruz,3,cheapest,90.5,48.8,4.41,15.1,50,1.809,0.833
Get to Work,Phantom Strut,Cruz,4,cheapest,67.8,36.6,3.31,11.4,50,1.357,0.625
Get to Work,Phantom Strut,Howler,1,mean,551.2,256.6,12.99,96.5,125,4.410,2.357
Get to Work,Phantom Strut,Howler,2,mean,275.6,128.3,6.50,48.2,125,2.205,1.178
Get to Work,Phantom Strut,Howler,3,mean,183.7,85.5,4.33,32.2,125,1.470,0.786
Get to Work,Phantom Strut,Howler,4,mean,137.8,64.1,3.25,24.1,125,1.102,0.589
Get to Work,Phantom Strut,Howler,1,cheapest,536.1,146.4,12.83,89.6,125,4.289,3.118
Get to Work,Phantom Strut,Howler,2,cheapest,268.1,73.2,6.41,44.8,125,2.145,1.559
Get to Work,Phantom Strut,Howler,3,cheapest,178.7,48.8,4.28,29.9,125,1.430,1.039
Get to Work,Phantom Strut,Howler,4,cheapest,134.0,36.6,3.21,22.4,125,1.072,0.779
Get to Work,Phantom Strut,Sandwave,1,mean,213.5,256.6,13.82,41.9,75,2.846,-0.575
Get to Work,Phantom Strut,Sandwave,2,mean,106.7,128.3,6.91,21.0,75,1.423,-0.287
Get to Work,Phantom Strut,Sandwave,3,mean,71.2,85.5,4.61,14.0,75,0.949,-0.192
Get to Work,Phantom Strut,Sandwave,4,mean,53.4,64.1,3.45,10.5,75,0.712,-0.144
Get to Work,Phantom Strut,Sandwave,1,cheapest,188.8,146.4,13.11,31.7,75,2.518,0.566
Get to Work,Phantom Strut,Sandwave,2,cheapest,94.4,73.2,6.56,15.8,75,1.259,0.283
Get to Work,Phantom Strut,Sandwave,3,cheapest,62.9,48.8,4.37,10.6,75,0.839,0.189
Get to Work,Phantom Strut,Sandwave,4,cheapest,47.2,36.6,3.28,7.9,75,0.629,0.141
Get to Work,Phantom Strut,Squiggle,1,mean,168.6,256.6,13.67,33.0,50,3.371,-1.761
Get to Work,Phantom Strut,Squiggle,2,mean,84.3,128.3,6.84,16.5,50,1.686,-0.880
Get to Work,Phantom Strut,Squiggle,3,mean,56.2,85.5,4.56,11.0,50,1.124,-0.587
Get to Work,Phantom Strut,Squiggle,4,mean,42.1,64.1,3.42,8.2,50,0.843,-0.440
Get to Work,Phantom Strut,Squiggle,1,cheapest,148.1,146.4,13.13,24.9,50,2.961,0.033
Get to Work,Phantom Strut,Squiggle,2,cheapest,74.0,73.2,6.57,12.4,50,1.481,0.017
Get to Work,Phantom Strut,Squiggle,3,cheapest,49.4,48.8,4.38,8.3,50,0.987,0.011
Get to Work,Phantom Strut,Squiggle,4,cheapest,37.0,36.6,3.28,6.2,50,0.740,0.008
Get to Work,Phantom Strut,Swoop,1,mean,319.9,256.6,14.23,58.1,110,2.908,0.575
Get to Work,Phantom Strut,Swoop,2,mean,159.9,128.3,7.12,29.1,110,1.454,0.288
Get to Work,Phantom Strut,Swoop,3,mean,106.6,85.5,4.74,19.4,110,0.969,0.192
Get to Work,Phantom Strut,Swoop,4,mean,80.0,64.1,3.56,14.5,110,0.727,0.144
Get to Work,Phantom Strut,Swoop,1,cheapest,301.3,146.4,13.86,50.4,110,2.739,1.408
Get to Work,Phantom Strut,Swoop,2,cheapest,150.6,73.2,6.93,25.2,110,1.369,0.704
Get to Work,Phantom Strut,Swoop,3,cheapest,100.4,48.8,4.62,16.8,110,0.913,0.469
Get to Work,Phantom Strut,Swoop,4,cheapest,75.3,36.6,3.46,12.6,110,0.685,0.352
Get to Work,Phantom Strut,Tumble,1,mean,205.1,256.6,13.26,38.8,50,4.102,-1.030
Get to Work,Phantom Strut,Tumble,2,mean,102.6,128.3,6.63,19.4,50,2.051,-0.515
Get to Work,Phantom Strut,Tumble,3,mean,68.4,85.5,4.42,12.9,50,1.367,-0.343
Get to Work,Phantom Strut,Tumble,4,mean,51.3,64.1,3.31,9.7,50,1.026,-0.257
Get to Work,Phantom Strut,Tumble,1,cheapest,186.6,146.4,12.94,31.3,50,3.732,0.804
Get to Work,Phantom Strut,Tumble,2,cheapest,93.3,73.2,6.47,15.7,50,1.866,0.402
Get to Work,Phantom Strut,Tumble,3,cheapest,62.2,48.8,4.31,10.4,50,1.244,0.268
Get to Work,Phantom Strut,Tumble,4,cheapest,46.7,36.6,3.24,7.8,50,0.933,0.201
Get to Work,Phantom Strut,Zip,1,mean,358.3,256.6,12.99,63.6,100,3.583,1.017
Get to Work,Phantom Strut,Zip,2,mean,179.1,128.3,6.50,31.8,100,1.791,0.508
Get to Work,Phantom Strut,Zip,3,mean,119.4,85.5,4.33,21.2,100,1.194,0.339
Get to Work,Phantom Strut,Zip,4,mean,89.6,64.1,3.25,15.9,100,0.896,0.254
Get to Work,Phantom Strut,Zip,1,cheapest,344.2,146.4,12.82,57.6,100,3.442,1.978
Get to Work,Phantom Strut,Zip,2,cheapest,172.1,73.2,6.41,28.8,100,1.721,0.989
Get to Work,Phantom Strut,Zip,3,cheapest,114.7,48.8,4.27,19.2,100,1.147,0.659
Get to Work,Phantom Strut,Zip,4,cheapest,86.0,36.6,3.21,14.4,100,0.860,0.494
Get to Work,Silhouette Ballroom,Chonky,1,mean,147.0,207.4,8.59,39.4,50,2.940,-1.209
Get to Work,Silhouette Ballroom,Chonky,2,mean,73.5,103.7,4.29,19.7,50,1.470,-0.604
Get to Work,Silhouette Ballroom,Chonky,3,mean,49.0,69.1,2.86,13.1,50,0.980,-0.403
Get to Work,Silhouette Ballroom,Chonky,4,mean,36.8,51.9,2.15,9.9,50,0.735,-0.302
Get to Work,Silhouette Ballroom,Chonky,1,cheapest,143.0,132.8,8.52,36.0,50,2.860,0.204
Get to Work,Silhouette Ballroom,Chonky,2,cheapest,71.5,66.4,4.26,18.0,50,1.430,0.102
Get to Work,Silhouette Ballroom,Chonky,3,cheapest,47.7,44.3,2.84,12.0,50,0.953,0.068
Get to Work,Silhouette Ballroom,Chonky,4,cheapest,35.7,33.2,2.13,9.0,50,0.715,0.051
Get to Work,Silhouette Ballroom,Cruz,1,mean,191.3,207.4,8.97,52.3,50,3.826,-0.323
Get to Work,Silhouette Ballroom,Cruz,2,mean,95.7,103.7,4.49,26.1,50,1.913,-0.161
Get to Work,Silhouette Ballroom,Cruz,3,mean,63.8,69.1,2.99,17.4,50,1.275,-0.108
Get to Work,Silhouette Ballroom,Cruz,4,mean,47.8,51.9,2.24,13.1,50,0.957,-0.081
Get to Work,Silhouette Ballroom,Cruz,1,cheapest,182.9,132.8,8.83,46.0,50,3.658,1.002
Get to Work,Silhouette Ballroom,Cruz,2,cheapest,91.4,66.4,4.42,23.0,50,1.829,0.501
Get to Work,Silhouette Ballroom,Cruz,3,cheapest,61.0,44.3,2.94,15.3,50,1.219,0.334
Get to Work,Silhouette Ballroom,Cruz,4,cheapest,45.7,33.2,2.21,11.5,50,0.914,0.250
Get to Work,Silhouette Ballroom,Howler,1,mean,369.9,207.4,8.68,97.7,125,2.959,1.300
Get to Work,Silhouette Ballroom,Howler,2,mean,185.0,103.7,4.34,48.8,125,1.480,0.650
Get to Work,Silhouette Ballroom,Howler,3,mean,123.3,69.1,2.89,32.6,125,0.986,0.433
Get to Work,Silhouette Ballroom,Howler,4,mean,92.5,51.9,2.17,24.4,125,0.740,0.325
Get to Work,Silhouette Ballroom,Howler,1,cheapest,359.8,132.8,8.57,90.2,125,2.878,1.816
Get to Work,Silhouette Ballroom,Howler,2,cheapest,179.9,66.4,4.28,45.1,125,1.439,0.908
Get to Work,Silhouette Ballroom,Howler,3,cheapest,119.9,44.3,2.86,30.1,125,0.959,0.605
Get to Work,Silhouette Ballroom,Howler,4,cheapest,90.0,33.2,2.14,22.6,125,0.720,0.454
Get to Work,Silhouette Ballroom,Sandwave,1,mean,148.6,207.4,9.37,45.1,75,1.982,-0.784
Get to Work,Silhouette Ballroom,Sandwave,2,mean,74.3,103.7,4.69,22.5,75,0.991,-0.392
Get to Work,Silhouette Ballroom,Sandwave,3,mean,49.5,69.1,3.12,15.0,75,0.661,-0.261
Get to Work,Silhouette Ballroom,Sandwave,4,mean,37.2,51.9,2.34,11.3,75,0.495,-0.196
Get to Work,Silhouette Ballroom,Sandwave,1,cheapest,131.5,132.8,8.86,33.1,75,1.753,-0.018
Get to Work,Silhouette Ballroom,Sandwave,2,cheapest,65.7,66.4,4.43,16.6,75,0.876,-0.009
Get to Work,Silhouette Ballroom,Sandwave,3,cheapest,43.8,44.3,2.95,11.0,75,0.584,-0.006
Get to Work,Silhouette Ballroom,Sandwave,4,cheapest,32.9,33.2,2.22,8.3,75,0.438,-0.004
Get to Work,Silhouette Ballroom,Squiggle,1,mean,116.7,207.4,9.15,35.6,50,2.334,-1.815
Get to Work,Silhouette Ballroom,Squiggle,2,mean,58.3,103.7,4.58,17.8,50,1.167,-0.907
Get to Work,Silhouette Ballroom,Squiggle,3,mean,38.9,69.1,3.05,11.9,50,0.778,-0.605
Get to Work,Silhouette Ballroom,Squiggle,4,mean,29.2,51.9,2.29,8.9,50,0.583,-0.454
Get to Work,Silhouette Ballroom,Squiggle,1,cheapest,103.2,132.8,8.81,26.1,50,2.065,-0.591
Get to Work,Silhouette Ballroom,Squiggle,2,cheapest,51.6,66.4,4.40,13.0,50,1.032,-0.296
Get to Work,Silhouette Ballroom,Squiggle,3,cheapest,34.4,44.3,2.94,8.7,50,0.688,-0.197
Get to Work,Silhouette Ballroom,Squiggle,4,cheapest,25.8,33.2,2.20,6.5,50,0.516,-0.148
Get to Work,Silhouette Ballroom,Swoop,1,mean,216.7,207.4,9.53,60.4,110,1.970,0.084
Get to Work,Silhouette Ballroom,Swoop,2,mean,108.3,103.7,4.77,30.2,110,0.985,0.042
Get to Work,Silhouette Ballroom,Swoop,3,mean,72.2,69.1,3.18,20.1,110,0.657,0.028
Get to Work,Silhouette Ballroom,Swoop,4,mean,54.2,51.9,2.38,15.1,110,0.492,0.021
Get to Work,Silhouette Ballroom,Swoop,1,cheapest,204.1,132.8,9.27,51.3,110,1.855,0.648
Get to Work,Silhouette Ballroom,Swoop,2,cheapest,102.0,66.4,4.64,25.6,110,0.928,0.324
Get to Work,Silhouette Ballroom,Swoop,3,cheapest,68.0,44.3,3.09,17.1,110,0.618,0.216
Get to Work,Silhouette Ballroom,Swoop,4,cheapest,51.0,33.2,2.32,12.8,110,0.464,0.162
Get to Work,Silhouette Ballroom,Tumble,1,mean,141.5,207.4,8.90,41.4,50,2.830,-1.318
Get to Work,Silhouette Ballroom,Tumble,2,mean,70.8,103.7,4.45,20.7,50,1.415,-0.659
Get to Work,Silhouette Ballroom,Tumble,3,mean,47.2,69.1,2.97,13.8,50,0.943,-0.439
Get to Work,Silhouette Ballroom,Tumble,4,mean,35.4,51.9,2.22,10.3,50,0.708,-0.330
Get to Work,Silhouette Ballroom,Tumble,1,cheapest,129.0,132.8,8.67,32.5,50,2.579,-0.077
Get to Work,Silhouette Ballroom,Tumble,2,cheapest,64.5,66.4,4.34,16.2,50,1.290,-0.038
Get to Work,Silhouette Ballroom,Tumble,3,cheapest,43.0,44.3,2.89,10.8,50,0.860,-0.026
Get to Work,Silhouette Ballroom,Tumble,4,cheapest,32.2,33.2,2.17,8.1,50,0.645,-0.019
Get to Work,Silhouette Ballroom,Zip,1,mean,241.6,207.4,8.68,65.2,100,2.416,0.342
Get to Work,Silhouette Ballroom,Zip,2,mean,120.8,103.7,4.34,32.6,100,1.208,0.171
Get to Work,Silhouette Ballroom,Zip,3,mean,80.5,69.1,2.89,21.7,100,0.805,0.114
Get to Work,Silhouette Ballroom,Zip,4,mean,60.4,51.9,2.17,16.3,100,0.604,0.085
Get to Work,Silhouette Ballroom,Zip,1,cheapest,232.2,132.8,8.57,58.3,100,2.322,0.994
Get to Work,Silhouette Ballroom,Zip,2,cheapest,116.1,66.4,4.28,29.1,100,1.161,0.497
Get to Work,Silhouette Ballroom,Zip,3,cheapest,77.4,44.3,2.86,19.4,100,0.774,0.331
Get to Work,Silhouette Ballroom,Zip,4,cheapest,58.0,33.2,2.14,14.6,100,0.580,0.248
Get to Work,Building,Chonky,1,mean,299.8,310.2,17.87,40.0,50,5.995,-0.208
Get to Work,Building,Chonky,2,mean,149.9,155.1,8.94,20.0,50,2.998,-0.104
Get to Work,Building,Chonky,3,mean,99.9,103.4,5.96,13.3,50,1.998,-0.069
Get to Work,Building,Chonky,4,mean,74.9,77.5,4.47,10.0,50,1.499,-0.052
Get to Work,Building,Chonky,1,cheapest,298.7,212.8,17.86,40.0,50,5.973,1.717
Get to Work,Building,Chonky,2,cheapest,149.3,106.4,8.93,20.0,50,2.987,0.859
Get to Work,Building,Chonky,3,cheapest,99.6,70.9,5.95,13.3,50,1.991,0.572
Get to Work,Building,Chonky,4,cheapest,74.7,53.2,4.46,10.0,50,1.493,0.429
Get to Work,Building,Cruz,1,mean,394.1,310.2,18.96,53.2,50,7.881,1.678
Get to Work,Building,Cruz,2,mean,197.0,155.1,9.48,26.6,50,3.941,0.839
Get to Work,Building,Cruz,3,mean,131.4,103.4,6.32,17.7,50,2.627,0.559
Get to Work,Building,Cruz,4,mean,98.5,77.5,4.74,13.3,50,1.970,0.420
Get to Work,Building,Cruz,1,cheapest,387.3,212.8,18.87,51.6,50,7.746,3.490
Get to Work,Building,Cruz,2,cheapest,193.7,106.4,9.43,25.8,50,3.873,1.745
Get to Work,Building,Cruz,3,cheapest,129.1,70.9,6.29,17.2,50,2.582,1.163
Get to Work,Building,Cruz,4,cheapest,96.8,53.2,4.72,12.9,50,1.937,0.873
Get to Work,Building,Howler,1,mean,758.2,310.2,18.02,99.3,125,6.066,3.585
Get to Work,Building,Howler,2,mean,379.1,155.1,9.01,49.7,125,3.033,1.792
Get to Work,Building,Howler,3,mean,252.7,103.4,6.01,33.1,125,2.022,1.195
Get to Work,Building,Howler,4,mean,189.6,77.5,4.50,24.8,125,1.516,0.896
Get to Work,Building,Howler,1,cheapest,749.8,212.8,17.93,97.4,125,5.998,4.296
Get to Work,Building,Howler,2,cheapest,374.9,106.4,8.96,48.7,125,2.999,2.148
Get to Work,Building,Howler,3,cheapest,249.9,70.9,5.98,32.5,125,1.999,1.432
Get to Work,Building,Howler,4,cheapest,187.4,53.2,4.48,24.4,125,1.500,1.074
Get to Work,Building,Sandwave,1,mean,290.0,310.2,19.25,43.7,75,3.866,-0.269
Get to Work,Building,Sandwave,2,mean,145.0,155.1,9.63,21.8,75,1.933,-0.134
Get to Work,Building,Sandwave,3,mean,96.7,103.4,6.42,14.6,75,1.289,-0.090
Get to Work,Building,Sandwave,4,mean,72.5,77.5,4.81,10.9,75,0.967,-0.067
Get to Work,Building,Sandwave,1,cheapest,269.0,212.8,18.59,36.3,75,3.587,0.750
Get to Work,Building,Sandwave,2,cheapest,134.5,106.4,9.30,18.2,75,1.794,0.375
Get to Work,Building,Sandwave,3,cheapest,89.7,70.9,6.20,12.1,75,1.196,0.250
Get to Work,Building,Sandwave,4,cheapest,67.3,53.2,4.65,9.1,75,0.897,0.187
Get to Work,Building,Squiggle,1,mean,227.0,310.2,19.02,34.4,50,4.541,-1.662
Get to Work,Building,Squiggle,2,mean,113.5,155.1,9.51,17.2,50,2.270,-0.831
Get to Work,Building,Squiggle,3,mean,75.7,103.4,6.34,11.5,50,1.514,-0.554
Get to Work,Building,Squiggle,4,mean,56.8,77.5,4.76,8.6,50,1.135,-0.416
Get to Work,Building,Squiggle,1,cheapest,211.4,212.8,18.64,29.0,50,4.228,-0.028
Get to Work,Building,Squiggle,2,cheapest,105.7,106.4,9.32,14.5,50,2.114,-0.014
Get to Work,Building,Squiggle,3,cheapest,70.5,70.9,6.21,9.7,50,1.409,-0.009
Get to Work,Building,Squiggle,4,cheapest,52.9,53.2,4.66,7.2,50,1.057,-0.007
Get to Work,Building,Swoop,1,mean,453.9,310.2,20.54,62.3,110,4.127,1.307
Get to Work,Building,Swoop,2,mean,227.0,155.1,10.27,31.2,110,2.063,0.654
Get to Work,Building,Swoop,3,mean,151.3,103.4,6.85,20.8,110,1.376,0.436
Get to Work,Building,Swoop,4,mean,113.5,77.5,5.13,15.6,110,1.032,0.327
Get to Work,Building,Swoop,1,cheapest,442.2,212.8,20.33,59.2,110,4.020,2.085
Get to Work,Building,Swoop,2,cheapest,221.1,106.4,10.16,29.6,110,2.010,1.043
Get to Work,Building,Swoop,3,cheapest,147.4,70.9,6.78,19.7,110,1.340,0.695
Get to Work,Building,Swoop,4,cheapest,110.5,53.2,5.08,14.8,110,1.005,0.521
Get to Work,Building,Tumble,1,mean,278.2,310.2,18.44,40.3,50,5.565,-0.638
Get to Work,Building,Tumble,2,mean,139.1,155.1,9.22,20.2,50,2.782,-0.319
Get to Work,Building,Tumble,3,mean,92.7,103.4,6.15,13.4,50,1.855,-0.213
Get to Work,Building,Tumble,4,mean,69.6,77.5,4.61,10.1,50,1.391,-0.160
Get to Work,Building,Tumble,1,cheapest,263.8,212.8,18.20,35.6,50,5.276,1.020
Get to Work,Building,Tumble,2,cheapest,131.9,106.4,9.10,17.8,50,2.638,0.510
Get to Work,Building,Tumble,3,cheapest,87.9,70.9,6.07,11.9,50,1.759,0.340
Get to Work,Building,Tumble,4,cheapest,66.0,53.2,4.55,8.9,50,1.319,0.255
Get to Work,Building,Zip,1,mean,490.5,310.2,18.02,65.6,100,4.905,1.804
Get to Work,Building,Zip,2,mean,245.3,155.1,9.01,32.8,100,2.453,0.902
Get to Work,Building,Zip,3,mean,163.5,103.4,6.01,21.9,100,1.635,0.601
Get to Work,Building,Zip,4,mean,122.6,77.5,4.50,16.4,100,1.226,0.451
Get to Work,Building,Zip,1,cheapest,481.8,212.8,17.92,63.3,100,4.818,2.690
Get to Work,Building,Zip,2,cheapest,240.9,106.4,8.96,31.7,100,2.409,1.345
Get to Work,Building,Zip,3,cheapest,160.6,70.9,5.97,21.1,100,1.606,0.897
Get to Work,Building,Zip,4,cheapest,120.4,53.2,4.48,15.8,100,1.204,0.672
```

</details>
