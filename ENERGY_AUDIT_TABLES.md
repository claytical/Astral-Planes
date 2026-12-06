# Energy Audit — Generated Tables

_Generated 2026-12-04 21:34 by Tools/Astral Planes/Report Motif Energy Budget (Assets/Editor/MotifEnergyReport.cs). Do not hand-edit; see ENERGY_AUDIT.md for the analysis._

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
| Chonky | 50 | 15.0 | 3.33 | 0.0 | 5 | 4 | 2 | 0.80 | 0.26 | 0.26 | 0.28 | 0.30 | 0.30 |
| Cruz | 50 | 25.0 | 2.67 | 1.0 | 3 | 2 | 3 | 0.00 | 0.49 | 0.49 | 0.52 | 0.55 | 0.55 |
| Howler | 125 | 40.0 | 3.13 | 0.0 | 3 | 3 | 3 | 0.00 | 0.68 | 0.70 | 0.74 | 0.80 | 0.81 |
| Sandwave | 75 | 12.5 | 6.00 | 0.0 | 3 | 1 | 1 | 0.00 | 0.29 | 0.33 | 0.41 | 0.56 | 0.74 |
| Squiggle | 50 | 15.0 | 5.33 | 1.5 | 1 | 1 | 1 | 0.00 | 0.23 | 0.23 | 0.25 | 0.63 | 0.89 |
| Swoop | 175 | 20.0 | 8.75 | 0.0 | 3 | 2 | 2 | 0.00 | 0.79 | 0.78 | 0.82 | 0.87 | 0.88 |
| Tumble | 50 | 12.5 | 4.00 | 0.0 | 3 | 2 | 1 | 0.00 | 0.25 | 0.25 | 0.27 | 0.35 | 0.49 |
| Zip | 100 | 25.0 | 4.00 | 0.0 | 3 | 2 | 2 | 0.00 | 0.43 | 0.43 | 0.45 | 0.47 | 0.51 |

## Role energy — ship × role (fuel per role cell, ENERGY_AUDIT.md §7)

Role Energy ON: note fuel 5.0→16.0, carve 0.40/tick × eff. resistance, fresh yield 0.10→0.60 (lerp by hardness h).

Each cell: **fresh net** (yield − chip cost, first carve) / **regrown cost** (chip cost only). Positive = the ship gains fuel carving that role. Boost burn while carving is extra.

| Ship | chip / bypass | Rhythm h0.10 | Lead h0.30 | Harmony h0.50 | Groove (soft) h0.55 | Bass h0.78 | Groove (hard) h0.85 |
|---|---|---|---|---|---|---|---|
| Chonky | 2 / 0.8 | +0.14 / −0.01 | +0.23 / −0.02 | +0.31 / −0.04 | +0.33 / −0.04 | +0.43 / −0.06 | +0.46 / −0.07 |
| Cruz | 3 / 0.0 | +0.11 / −0.04 | +0.13 / −0.12 | +0.15 / −0.20 | +0.16 / −0.22 | -0.13 / −0.62 | -0.49 / −1.02 |
| Howler | 3 / 0.0 | +0.11 / −0.04 | +0.13 / −0.12 | +0.15 / −0.20 | +0.16 / −0.22 | -0.13 / −0.62 | -0.49 / −1.02 |
| Sandwave | 1 / 0.0 | +0.07 / −0.08 | +0.01 / −0.24 | -0.05 / −0.40 | -0.29 / −0.66 | -1.07 / −1.56 | -1.86 / −2.38 |
| Squiggle | 1 / 0.0 | +0.07 / −0.08 | +0.01 / −0.24 | -0.05 / −0.40 | -0.29 / −0.66 | -1.07 / −1.56 | -1.86 / −2.38 |
| Swoop | 2 / 0.0 | +0.11 / −0.04 | +0.13 / −0.12 | +0.15 / −0.20 | -0.07 / −0.44 | -0.45 / −0.94 | -0.84 / −1.36 |
| Tumble | 1 / 0.0 | +0.07 / −0.08 | +0.01 / −0.24 | -0.05 / −0.40 | -0.29 / −0.66 | -1.07 / −1.56 | -1.86 / −2.38 |
| Zip | 2 / 0.0 | +0.11 / −0.04 | +0.13 / −0.12 | +0.15 / −0.20 | -0.07 / −0.44 | -0.45 / −0.94 | -0.84 / −1.36 |

Note fuel by role h: Rhythm 6.1, Lead 8.3, Harmony 10.5, Groove (soft) 11.1, Bass 13.6, Groove (hard) 14.4.

## Motifs

Zaps = flowers eaten = notes released (one per distinct bin-local step). Income per motif = zaps × note fuel. Cheapest = lowest-Work legal sequence (bins fill in order per voice); Mean = N × mean bin.

| Phase | Motif | N | Bins | Voices | Maze | Wall % | Busy | Mean zaps | Cheapest zaps | Mean income | Ref demand (mean ship) | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Simple Loops | Tutorial Motif | 2 | 4 | Lead 2/2/2/2@0.30 | Strokes - Boulder Scatter | 39 | 0.00 | 4.0 | 4 | 33 | 83 |  |
| Phase One | Platform Zero | 2 | 8 | Bass 3/3/3/3@0.78, Lead 1/1/1/1@0.30 | Tunnels - Boulevards | 33 | 0.00 | 4.0 | 2 | 49 | 86 |  |
| Phase One | Ascending | 3 | 8 | Bass 7/7/7/7@0.78, Lead 4/4/4/4@0.30 | Tunnels - Long Hallways | 34 | 0.25 | 16.5 | 12 | 192 | 143 |  |
| Phase One | Arrival | 2 | 8 | Bass 4/4/4/4@0.78, Lead 5/5/5/5@0.30 | Tunnels - Braided Loops | 35 | 0.18 | 9.0 | 10 | 96 | 91 |  |
| Phase One | Space | 2 | 8 | Bass 3/3/3/3@0.78, Lead 5/5/5/5@0.30 | Tunnels - Gentle Chambers | 48 | 0.14 | 8.0 | 10 | 82 | 90 |  |
| Phase One | Adventure Awaits | 4 | 8 | Bass 4/4/4/4@0.78, Lead 8/8/8/8@0.30 | Tunnels - Braided Loops Existing | 45 | 0.29 | 24.0 | 32 | 241 | 188 |  |
| Phase One | A New Discovery | 3 | 12 | Bass 5/5/5/5@0.78, Lead 8/8/8/8@0.30, Harmony 4/4/4/4@0.58 | Tunnels - Braided Loops Existing | 45 | 0.27 | 17.0 | 12 | 180 | 140 |  |
| New World | Curiosities | 3 | 12 | Bass 5/5/5/5@0.78, Lead 17/17/17/17@0.30, Harmony 4/4/4/4@0.58 | Rings - Nested Boxes | 40 | 0.49 | 26.0 | 12 | 254 | 146 |  |
| New World | Picking Up | 3 | 12 | Bass 14/14/14/14@0.78, Lead 11/11/11/11@0.30, Harmony 5/5/5/5@0.58 | Rings - Nested Boxes | 40 | 0.57 | 30.0 | 15 | 338 | 159 |  |
| New World | Grand Entrance | 3 | 12 | Bass 2/2/2/2@0.78, Lead 24/24/24/24@0.30, Harmony 8/8/8/8@0.58 | Rings - Nested Boxes | 41 | 0.67 | 34.0 | 6 | 317 | 149 |  |
| New World | The View | 4 | 12 | Bass 3/3/3/3@0.78, Lead 10/10/10/10@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 40 | 0.55 | 38.7 | 12 | 407 | 199 |  |
| New World | Reminisce | 3 | 12 | Bass 3/3/3/3@0.78, Lead 16/16/16/16@0.30, Harmony 16/16/16/16@0.58 | Rings - Nested Boxes | 41 | 0.69 | 35.0 | 9 | 355 | 154 |  |
| Somnambulist Station | Switchyard | 5 | 32 | Bass 5/5/5/5@0.78, Rhythm 3/3/3/3@0.10, Rhythm#1 5/5/5/5@0.10, Rhythm#2 3/3/3/3@0.10, Rhythm#3 6/6/6/6@0.10, Lead 5/3/3/5@0.25, Groove 4/4/4/4@0.55, Harmony 2/2/2/2@0.48 | Tunnels - Long Hallways | 34 | 0.23 | 20.0 | 15 | 167 | 217 |  |
| Somnambulist Station | Last Light Boogie | 6 | 16 | Bass 6/6/6/6@0.78, Rhythm 2/4/4/3@0.10, Harmony 4/4/4/4@0.48, Lead 10/10/5/5@0.25 | Tunnels - Braided Loops | 35 | 0.22 | 31.1 | 21 | 300 | 271 |  |
| Somnambulist Station | Platform Zero Remix | 6 | 16 | Bass 3/3/3/3@0.78, Harmony 3/3/3/3@0.48, Rhythm 2/2/2/2@0.10, Lead 16/1/16/1@0.25 | Tunnels - Boulevards | 24 | 0.15 | 24.8 | 14 | 224 | 258 |  |
| Tranceway | Phantom Strut | 8 | 24 | Bass 5/5/5/5@0.78, Lead 7/7/7/7@0.30, Rhythm 4/4/4/4@0.10, Rhythm#1 4/4/4/4@0.10, Rhythm#2 4/4/4/4@0.10, Groove 4/4/4/4@0.85 | Lanes - Wavy Currents | 26 | 0.18 | 37.3 | 32 | 342 | 357 |  |
| Tranceway | Assembly Line Shuffle | 8 | 16 | Bass 6/6/6/6@0.78, Groove 4/4/4/4@0.85, Lead 14/14/14/14@0.30, Harmony 1/1/1/1@0.58 | Lanes - Dashed Strafes | 24 | 0.31 | 50.0 | 60 | 533 | 379 |  |
| Tranceway | Machine Room | 4 | 24 | Bass 8/8/8/8@0.78, Harmony 8/8/8/8@0.58, Lead 16/16/16/16@0.30, Rhythm 10/10/10/10@0.10, Rhythm#1 8/8/8/8@0.10, Rhythm#2 8/8/8/8@0.10 | Lanes - Fat Ribbons | 35 | 0.54 | 38.7 | 32 | 327 | 192 |  |
| Tranceway | Midnight Junction | 7 | 16 | Bass 3/3/3/3@0.78, Harmony 5/5/5/5@0.58, Lead 6/6/6/6@0.30, Rhythm 3/3/3/3@0.10 | Lanes - Diamond Lattice | 23 | 0.17 | 29.8 | 30 | 290 | 305 |  |
| Hypnagogic Array | Silhouette Ballroom | 6 | 12 | Harmony 4/4/4/4@0.48, Bass 6/6/6/6@0.78, Lead 4/4/4/4@0.30 | Boxes - Round Clearings | 54 | 0.17 | 28.0 | 24 | 311 | 280 |  |
| Hypnagogic Array | Parlallax Garden | 12 | 20 | Bass 7/7/7/7@0.78, Groove 6/6/6/6@0.55, Harmony 2/2/2/2@0.48, Rhythm 6/6/6/6@0.10, Rhythm#1 4/4/4/4@0.10 | Boxes - Plus Plazas | 69 | 0.47 | 60.0 | 48 | 583 | 564 |  |
| Reverie Cluster | Funhouse Stumble | 8 | 16 | Bass 5/5/5/5@0.78, Harmony 6/6/6/6@0.48, Groove 5/5/5/5@0.55, Lead 6/7/4/6@0.70 | Rings - Spiral Gates | 33 | 0.25 | 43.5 | 44 | 515 | 374 |  |
| Reverie Cluster | Opalite | 8 | 28 | Bass 7/7/7/7@0.78, Groove 4/4/4/4@0.85, Harmony 3/3/3/3@0.58, Lead 14/14/14/14@0.30, Rhythm 2/2/2/2@0.10, Rhythm#1 2/2/2/2@0.10, Rhythm#2 2/2/2/2@0.10 | Rings - Widening Orbits | 33 | 0.20 | 38.9 | 16 | 388 | 364 |  |
| Fugue Frontier | Rooftop Hop | 8 | 24 | Lead 9/9/9/9@0.30, Rhythm 6/6/6/6@0.10, Rhythm#1 6/6/6/6@0.10, Rhythm#2 7/7/7/7@0.10, Groove 2/2/2/2@0.85, Bass 6/6/6/6@0.78 | Strokes - Starburst | 31 | 0.28 | 48.0 | 48 | 401 | 362 |  |

`*` = wall fraction from the fallback table (maze sim unavailable).

## Tank ratio, 1 player — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 1.27 (0.61) | 1.65 (0.98) | 1.36 (1.10) | 0.74 (0.30) | 0.84 (0.17) | 0.52 (0.33) | 1.09 (0.43) | 1.07 (0.73) |
| Platform Zero | 1.27 (0.29) | 1.67 (0.69) | 1.37 (0.98) | 0.81 (0.15) | 0.95 (-0.03) | 0.54 (0.26) | 1.19 (0.21) | 1.09 (0.60) |
| Ascending | 1.97 (-1.88) | 2.74 (-1.11) | 2.17 (0.63) | 1.45 (-1.11) | 1.79 (-2.05) | 0.91 (-0.19) | 2.10 (-1.74) | 1.76 (-0.16) |
| Arrival | 1.30 (-0.62) | 1.76 (-0.16) | 1.42 (0.65) | 0.88 (-0.40) | 1.05 (-0.87) | 0.57 (0.03) | 1.28 (-0.64) | 1.13 (0.17) |
| Space | 1.31 (-0.34) | 1.76 (0.12) | 1.42 (0.76) | 0.86 (-0.24) | 1.01 (-0.63) | 0.58 (0.11) | 1.25 (-0.40) | 1.13 (0.31) |
| Adventure Awaits | 2.66 (-2.17) | 3.65 (-1.18) | 2.91 (0.98) | 1.82 (-1.39) | 2.19 (-2.64) | 1.21 (-0.17) | 2.65 (-2.18) | 2.32 (-0.09) |
| A New Discovery | 1.99 (-1.61) | 2.72 (-0.87) | 2.17 (0.74) | 1.37 (-1.03) | 1.64 (-1.95) | 0.90 (-0.12) | 1.98 (-1.61) | 1.74 (-0.05) |
| Curiosities | 2.03 (-3.06) | 2.83 (-2.26) ! | 2.23 (0.20) | 1.44 (-1.95) | 1.72 (-3.36) | 0.95 (-0.51) | 2.07 (-3.01) | 1.79 (-0.75) |
| Picking Up | 2.06 (-4.70) | 3.00 (-3.76) ! | 2.31 (-0.39) | 1.71 (-2.80) | 2.15 (-4.61) ! | 1.03 (-0.90) | 2.44 (-4.33) ! | 1.91 (-1.47) |
| Grand Entrance | 2.08 (-4.26) | 2.91 (-3.43) ! | 2.28 (-0.25) | 1.47 (-2.76) | 1.73 (-4.61) | 0.99 (-0.82) | 2.10 (-4.24) | 1.83 (-1.34) |
| The View | 2.73 (-5.40) | 3.83 (-4.30) ! | 3.01 (-0.24) | 2.02 (-3.40) | 2.43 (-5.70) | 1.31 (-1.01) | 2.89 (-5.25) | 2.45 (-1.62) |
| Reminisce | 2.08 (-5.01) | 2.96 (-4.14) ! | 2.31 (-0.53) | 1.57 (-3.16) | 1.89 (-5.21) | 1.02 (-1.01) | 2.23 (-4.86) | 1.88 (-1.67) |
| Switchyard | 3.22 (-0.12) | 4.26 (0.92) | 3.48 (2.14) | 1.99 (-0.24) | 2.30 (-1.04) | 1.38 (0.42) | 2.92 (-0.42) | 2.75 (1.08) |
| Last Light Boogie | 3.91 (-2.10) | 5.29 (-0.72) | 4.26 (1.86) | 2.58 (-1.43) | 3.05 (-2.96) | 1.72 (0.01) | 3.76 (-2.25) | 3.39 (0.38) |
| Platform Zero Remix | 3.82 (-0.66) | 5.05 (0.57) ! | 4.14 (2.35) | 2.38 (-0.61) | 2.75 (-1.73) | 1.62 (0.34) | 3.49 (-1.00) | 3.27 (1.02) |
| Phantom Strut | 5.15 (-1.69) | 6.94 (0.10) | 5.62 (2.88) | 3.42 (-1.14) | 4.09 (-2.75) | 2.25 (0.29) | 5.01 (-1.83) | 4.48 (1.06) |
| Assembly Line Shuffle | 5.23 (-5.43) | 7.27 (-3.39) | 5.78 (1.52) | 3.84 (-3.26) | 4.71 (-5.95) | 2.39 (-0.66) | 5.57 (-5.09) | 4.67 (-0.66) |
| Machine Room | 2.72 (-3.83) | 3.76 (-2.79) ! | 2.97 (0.36) | 1.86 (-2.50) | 2.21 (-4.33) | 1.26 (-0.61) | 2.69 (-3.86) | 2.38 (-0.90) |
| Midnight Junction | 4.48 (-1.32) | 5.93 (0.14) | 4.85 (2.53) | 2.85 (-1.01) | 3.34 (-2.46) | 1.92 (0.26) | 4.18 (-1.61) | 3.85 (0.96) |
| Silhouette Ballroom | 3.98 (-2.25) | 5.44 (-0.78) | 4.34 (1.85) | 2.72 (-1.43) | 3.25 (-2.97) | 1.79 (0.02) | 3.94 (-2.28) | 3.47 (0.36) |
| Parlallax Garden | 8.08 (-3.57) | 11.03 (-0.62) ! | 8.78 (4.12) | 5.38 (-2.39) | 6.40 (-5.25) | 3.68 (0.35) | 7.81 (-3.84) | 7.01 (1.19) |
| Funhouse Stumble | 5.23 (-5.07) | 7.22 (-3.08) | 5.76 (1.64) | 3.72 (-3.15) | 4.49 (-5.81) | 2.36 (-0.58) | 5.37 (-4.93) | 4.62 (-0.53) |
| Opalite | 5.20 (-2.56) | 7.05 (-0.70) ! | 5.68 (2.57) | 3.52 (-1.65) | 4.22 (-3.54) | 2.30 (0.08) | 5.14 (-2.62) | 4.54 (0.66) |
| Rooftop Hop | 5.24 (-2.78) | 7.08 (-0.94) | 5.70 (2.49) | 3.43 (-1.92) | 4.06 (-3.96) | 2.31 (0.02) | 5.01 (-3.01) | 4.53 (0.52) |

## Tank ratio, 2 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.64 (0.30) | 0.82 (0.49) | 0.68 (0.55) | 0.37 (0.15) | 0.42 (0.09) | 0.26 (0.17) | 0.55 (0.21) | 0.53 (0.37) |
| Platform Zero | 0.63 (0.14) | 0.84 (0.35) | 0.69 (0.49) | 0.40 (0.08) | 0.48 (-0.01) | 0.27 (0.13) | 0.59 (0.10) | 0.54 (0.30) |
| Ascending | 0.98 (-0.94) | 1.37 (-0.56) | 1.09 (0.32) | 0.73 (-0.56) | 0.90 (-1.03) | 0.45 (-0.10) | 1.05 (-0.87) | 0.88 (-0.08) |
| Arrival | 0.65 (-0.31) | 0.88 (-0.08) | 0.71 (0.33) | 0.44 (-0.20) | 0.53 (-0.43) | 0.29 (0.01) | 0.64 (-0.32) | 0.57 (0.09) |
| Space | 0.65 (-0.17) | 0.88 (0.06) | 0.71 (0.38) | 0.43 (-0.12) | 0.51 (-0.32) | 0.29 (0.05) | 0.62 (-0.20) | 0.56 (0.15) |
| Adventure Awaits | 1.33 (-1.09) | 1.83 (-0.59) | 1.45 (0.49) | 0.91 (-0.70) | 1.09 (-1.32) | 0.60 (-0.09) | 1.32 (-1.09) | 1.16 (-0.05) |
| A New Discovery | 0.99 (-0.80) | 1.36 (-0.44) | 1.09 (0.37) | 0.68 (-0.51) | 0.82 (-0.98) | 0.45 (-0.06) | 0.99 (-0.80) | 0.87 (-0.03) |
| Curiosities | 1.01 (-1.53) | 1.41 (-1.13) | 1.12 (0.10) | 0.72 (-0.98) | 0.86 (-1.68) | 0.47 (-0.25) | 1.04 (-1.51) | 0.90 (-0.38) |
| Picking Up | 1.03 (-2.35) | 1.50 (-1.88) | 1.16 (-0.20) | 0.85 (-1.40) | 1.08 (-2.30) | 0.51 (-0.45) | 1.22 (-2.16) | 0.96 (-0.73) |
| Grand Entrance | 1.04 (-2.13) | 1.46 (-1.71) | 1.14 (-0.13) | 0.73 (-1.38) | 0.87 (-2.30) | 0.49 (-0.41) | 1.05 (-2.12) | 0.91 (-0.67) |
| The View | 1.36 (-2.70) | 1.91 (-2.15) | 1.50 (-0.12) | 1.01 (-1.70) | 1.22 (-2.85) | 0.65 (-0.51) | 1.44 (-2.62) | 1.22 (-0.81) |
| Reminisce | 1.04 (-2.51) | 1.48 (-2.07) | 1.15 (-0.27) | 0.78 (-1.58) | 0.94 (-2.60) | 0.51 (-0.50) | 1.12 (-2.43) | 0.94 (-0.84) |
| Switchyard | 1.61 (-0.06) | 2.13 (0.46) | 1.74 (1.07) | 0.99 (-0.12) | 1.15 (-0.52) | 0.69 (0.21) | 1.46 (-0.21) | 1.37 (0.54) |
| Last Light Boogie | 1.96 (-1.05) | 2.64 (-0.36) | 2.13 (0.93) | 1.29 (-0.71) | 1.53 (-1.48) | 0.86 (0.00) | 1.88 (-1.12) | 1.69 (0.19) |
| Platform Zero Remix | 1.91 (-0.33) | 2.53 (0.28) | 2.07 (1.17) | 1.19 (-0.31) | 1.38 (-0.87) | 0.81 (0.17) | 1.74 (-0.50) | 1.63 (0.51) |
| Phantom Strut | 2.58 (-0.85) | 3.47 (0.05) | 2.81 (1.44) | 1.71 (-0.57) | 2.04 (-1.38) | 1.12 (0.15) | 2.51 (-0.91) | 2.24 (0.53) |
| Assembly Line Shuffle | 2.61 (-2.71) | 3.63 (-1.69) | 2.89 (0.76) | 1.92 (-1.63) | 2.35 (-2.97) | 1.19 (-0.33) | 2.78 (-2.55) | 2.33 (-0.33) |
| Machine Room | 1.36 (-1.91) | 1.88 (-1.39) | 1.49 (0.18) | 0.93 (-1.25) | 1.10 (-2.17) | 0.63 (-0.30) | 1.34 (-1.93) | 1.19 (-0.45) |
| Midnight Junction | 2.24 (-0.66) | 2.97 (0.07) | 2.42 (1.27) | 1.43 (-0.50) | 1.67 (-1.23) | 0.96 (0.13) | 2.09 (-0.81) | 1.93 (0.48) |
| Silhouette Ballroom | 1.99 (-1.12) | 2.72 (-0.39) | 2.17 (0.93) | 1.36 (-0.72) | 1.63 (-1.49) | 0.90 (0.01) | 1.97 (-1.14) | 1.74 (0.18) |
| Parlallax Garden | 4.04 (-1.79) | 5.52 (-0.31) | 4.39 (2.06) | 2.69 (-1.19) | 3.20 (-2.63) | 1.84 (0.17) | 3.91 (-1.92) | 3.51 (0.59) |
| Funhouse Stumble | 2.62 (-2.53) | 3.61 (-1.54) | 2.88 (0.82) | 1.86 (-1.57) | 2.25 (-2.90) | 1.18 (-0.29) | 2.69 (-2.46) | 2.31 (-0.27) |
| Opalite | 2.60 (-1.28) | 3.53 (-0.35) | 2.84 (1.29) | 1.76 (-0.82) | 2.11 (-1.77) | 1.15 (0.04) | 2.57 (-1.31) | 2.27 (0.33) |
| Rooftop Hop | 2.62 (-1.39) | 3.54 (-0.47) | 2.85 (1.25) | 1.72 (-0.96) | 2.03 (-1.98) | 1.16 (0.01) | 2.51 (-1.50) | 2.27 (0.26) |

## Tank ratio, 4 players — mean sequence

Cell = **gross** fuel burned per ship ÷ tank (net after note income). Gross > 1: the ship must be refilled by its own catches mid-motif. Net > 1: it runs dry. `!` = one harvest share costs more than a full tank.

| Motif | Chonky | Cruz | Howler | Sandwave | Squiggle | Swoop | Tumble | Zip |
|---|---|---|---|---|---|---|---|---|
| Tutorial Motif | 0.32 (0.15) | 0.41 (0.25) | 0.34 (0.27) | 0.18 (0.07) | 0.21 (0.04) | 0.13 (0.08) | 0.27 (0.11) | 0.27 (0.18) |
| Platform Zero | 0.32 (0.07) | 0.42 (0.17) | 0.34 (0.24) | 0.20 (0.04) | 0.24 (-0.01) | 0.13 (0.06) | 0.30 (0.05) | 0.27 (0.15) |
| Ascending | 0.49 (-0.47) | 0.68 (-0.28) | 0.54 (0.16) | 0.36 (-0.28) | 0.45 (-0.51) | 0.23 (-0.05) | 0.53 (-0.44) | 0.44 (-0.04) |
| Arrival | 0.32 (-0.15) | 0.44 (-0.04) | 0.35 (0.16) | 0.22 (-0.10) | 0.26 (-0.22) | 0.14 (0.01) | 0.32 (-0.16) | 0.28 (0.04) |
| Space | 0.33 (-0.08) | 0.44 (0.03) | 0.36 (0.19) | 0.21 (-0.06) | 0.25 (-0.16) | 0.14 (0.03) | 0.31 (-0.10) | 0.28 (0.08) |
| Adventure Awaits | 0.66 (-0.54) | 0.91 (-0.29) | 0.73 (0.24) | 0.46 (-0.35) | 0.55 (-0.66) | 0.30 (-0.04) | 0.66 (-0.55) | 0.58 (-0.02) |
| A New Discovery | 0.50 (-0.40) | 0.68 (-0.22) | 0.54 (0.18) | 0.34 (-0.26) | 0.41 (-0.49) | 0.23 (-0.03) | 0.50 (-0.40) | 0.44 (-0.01) |
| Curiosities | 0.51 (-0.76) | 0.71 (-0.56) | 0.56 (0.05) | 0.36 (-0.49) | 0.43 (-0.84) | 0.24 (-0.13) | 0.52 (-0.75) | 0.45 (-0.19) |
| Picking Up | 0.51 (-1.18) | 0.75 (-0.94) | 0.58 (-0.10) | 0.43 (-0.70) | 0.54 (-1.15) | 0.26 (-0.23) | 0.61 (-1.08) | 0.48 (-0.37) |
| Grand Entrance | 0.52 (-1.07) | 0.73 (-0.86) | 0.57 (-0.06) | 0.37 (-0.69) | 0.43 (-1.15) | 0.25 (-0.21) | 0.53 (-1.06) | 0.46 (-0.34) |
| The View | 0.68 (-1.35) | 0.96 (-1.08) | 0.75 (-0.06) | 0.51 (-0.85) | 0.61 (-1.43) | 0.33 (-0.25) | 0.72 (-1.31) | 0.61 (-0.40) |
| Reminisce | 0.52 (-1.25) | 0.74 (-1.03) | 0.58 (-0.13) | 0.39 (-0.79) | 0.47 (-1.30) | 0.25 (-0.25) | 0.56 (-1.22) | 0.47 (-0.42) |
| Switchyard | 0.81 (-0.03) | 1.06 (0.23) | 0.87 (0.54) | 0.50 (-0.06) | 0.58 (-0.26) | 0.34 (0.11) | 0.73 (-0.11) | 0.69 (0.27) |
| Last Light Boogie | 0.98 (-0.52) | 1.32 (-0.18) | 1.07 (0.46) | 0.65 (-0.36) | 0.76 (-0.74) | 0.43 (0.00) | 0.94 (-0.56) | 0.85 (0.10) |
| Platform Zero Remix | 0.96 (-0.17) | 1.26 (0.14) | 1.04 (0.59) | 0.59 (-0.15) | 0.69 (-0.43) | 0.41 (0.08) | 0.87 (-0.25) | 0.82 (0.26) |
| Phantom Strut | 1.29 (-0.42) | 1.74 (0.02) | 1.40 (0.72) | 0.86 (-0.28) | 1.02 (-0.69) | 0.56 (0.07) | 1.25 (-0.46) | 1.12 (0.26) |
| Assembly Line Shuffle | 1.31 (-1.36) | 1.82 (-0.85) | 1.44 (0.38) | 0.96 (-0.82) | 1.18 (-1.49) | 0.60 (-0.16) | 1.39 (-1.27) | 1.17 (-0.16) |
| Machine Room | 0.68 (-0.96) | 0.94 (-0.70) | 0.74 (0.09) | 0.46 (-0.63) | 0.55 (-1.08) | 0.32 (-0.15) | 0.67 (-0.96) | 0.59 (-0.22) |
| Midnight Junction | 1.12 (-0.33) | 1.48 (0.04) | 1.21 (0.63) | 0.71 (-0.25) | 0.83 (-0.61) | 0.48 (0.07) | 1.04 (-0.40) | 0.96 (0.24) |
| Silhouette Ballroom | 0.99 (-0.56) | 1.36 (-0.20) | 1.09 (0.46) | 0.68 (-0.36) | 0.81 (-0.74) | 0.45 (0.00) | 0.99 (-0.57) | 0.87 (0.09) |
| Parlallax Garden | 2.02 (-0.89) | 2.76 (-0.16) | 2.19 (1.03) | 1.35 (-0.60) | 1.60 (-1.31) | 0.92 (0.09) | 1.95 (-0.96) | 1.75 (0.30) |
| Funhouse Stumble | 1.31 (-1.27) | 1.81 (-0.77) | 1.44 (0.41) | 0.93 (-0.79) | 1.12 (-1.45) | 0.59 (-0.14) | 1.34 (-1.23) | 1.15 (-0.13) |
| Opalite | 1.30 (-0.64) | 1.76 (-0.18) | 1.42 (0.64) | 0.88 (-0.41) | 1.05 (-0.88) | 0.57 (0.02) | 1.28 (-0.65) | 1.13 (0.17) |
| Rooftop Hop | 1.31 (-0.70) | 1.77 (-0.23) | 1.43 (0.62) | 0.86 (-0.48) | 1.02 (-0.99) | 0.58 (0.01) | 1.25 (-0.75) | 1.13 (0.13) |

## Full data (CSV)

<details><summary>phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio</summary>

```csv
phase,motif,ship,players,sequence,demand,income,boostSeconds,maxHarvest,capacity,grossRatio,netRatio
Simple Loops,Tutorial Motif,Chonky,1,mean,63.6,33.2,4.24,31.9,50,1.272,0.608
Simple Loops,Tutorial Motif,Chonky,2,mean,31.8,16.6,2.12,16.0,50,0.636,0.304
Simple Loops,Tutorial Motif,Chonky,3,mean,21.2,11.1,1.41,10.6,50,0.424,0.203
Simple Loops,Tutorial Motif,Chonky,4,mean,15.9,8.3,1.06,8.0,50,0.318,0.152
Simple Loops,Tutorial Motif,Chonky,1,cheapest,63.4,33.2,4.24,31.9,50,1.267,0.603
Simple Loops,Tutorial Motif,Chonky,2,cheapest,31.7,16.6,2.12,16.0,50,0.634,0.302
Simple Loops,Tutorial Motif,Chonky,3,cheapest,21.1,11.1,1.41,10.6,50,0.422,0.201
Simple Loops,Tutorial Motif,Chonky,4,cheapest,15.8,8.3,1.06,8.0,50,0.317,0.151
Simple Loops,Tutorial Motif,Cruz,1,mean,82.4,33.2,4.36,41.3,50,1.648,0.984
Simple Loops,Tutorial Motif,Cruz,2,mean,41.2,16.6,2.18,20.7,50,0.824,0.492
Simple Loops,Tutorial Motif,Cruz,3,mean,27.5,11.1,1.45,13.8,50,0.549,0.328
Simple Loops,Tutorial Motif,Cruz,4,mean,20.6,8.3,1.09,10.3,50,0.412,0.246
Simple Loops,Tutorial Motif,Cruz,1,cheapest,82.2,33.2,4.36,41.3,50,1.643,0.979
Simple Loops,Tutorial Motif,Cruz,2,cheapest,41.1,16.6,2.18,20.7,50,0.822,0.490
Simple Loops,Tutorial Motif,Cruz,3,cheapest,27.4,11.1,1.45,13.8,50,0.548,0.326
Simple Loops,Tutorial Motif,Cruz,4,cheapest,20.5,8.3,1.09,10.3,50,0.411,0.245
Simple Loops,Tutorial Motif,Howler,1,mean,170.3,33.2,4.24,85.3,125,1.362,1.097
Simple Loops,Tutorial Motif,Howler,2,mean,85.1,16.6,2.12,42.6,125,0.681,0.548
Simple Loops,Tutorial Motif,Howler,3,mean,56.8,11.1,1.41,28.4,125,0.454,0.366
Simple Loops,Tutorial Motif,Howler,4,mean,42.6,8.3,1.06,21.3,125,0.341,0.274
Simple Loops,Tutorial Motif,Howler,1,cheapest,170.0,33.2,4.24,85.3,125,1.360,1.095
Simple Loops,Tutorial Motif,Howler,2,cheapest,85.0,16.6,2.12,42.6,125,0.680,0.547
Simple Loops,Tutorial Motif,Howler,3,cheapest,56.7,11.1,1.41,28.4,125,0.453,0.365
Simple Loops,Tutorial Motif,Howler,4,cheapest,42.5,8.3,1.06,21.3,125,0.340,0.274
Simple Loops,Tutorial Motif,Sandwave,1,mean,55.3,33.2,4.33,27.8,75,0.738,0.295
Simple Loops,Tutorial Motif,Sandwave,2,mean,27.7,16.6,2.16,13.9,75,0.369,0.148
Simple Loops,Tutorial Motif,Sandwave,3,mean,18.4,11.1,1.44,9.3,75,0.246,0.098
Simple Loops,Tutorial Motif,Sandwave,4,mean,13.8,8.3,1.08,6.9,75,0.184,0.074
Simple Loops,Tutorial Motif,Sandwave,1,cheapest,55.1,33.2,4.33,27.8,75,0.734,0.292
Simple Loops,Tutorial Motif,Sandwave,2,cheapest,27.5,16.6,2.16,13.9,75,0.367,0.146
Simple Loops,Tutorial Motif,Sandwave,3,cheapest,18.4,11.1,1.44,9.3,75,0.245,0.097
Simple Loops,Tutorial Motif,Sandwave,4,cheapest,13.8,8.3,1.08,6.9,75,0.184,0.073
Simple Loops,Tutorial Motif,Squiggle,1,mean,41.8,33.2,4.32,21.0,50,0.835,0.171
Simple Loops,Tutorial Motif,Squiggle,2,mean,20.9,16.6,2.16,10.5,50,0.418,0.086
Simple Loops,Tutorial Motif,Squiggle,3,mean,13.9,11.1,1.44,7.0,50,0.278,0.057
Simple Loops,Tutorial Motif,Squiggle,4,mean,10.4,8.3,1.08,5.3,50,0.209,0.043
Simple Loops,Tutorial Motif,Squiggle,1,cheapest,41.5,33.2,4.32,21.0,50,0.830,0.166
Simple Loops,Tutorial Motif,Squiggle,2,cheapest,20.8,16.6,2.16,10.5,50,0.415,0.083
Simple Loops,Tutorial Motif,Squiggle,3,cheapest,13.8,11.1,1.44,7.0,50,0.277,0.055
Simple Loops,Tutorial Motif,Squiggle,4,cheapest,10.4,8.3,1.08,5.3,50,0.208,0.042
Simple Loops,Tutorial Motif,Swoop,1,mean,91.6,33.2,4.54,45.9,175,0.524,0.334
Simple Loops,Tutorial Motif,Swoop,2,mean,45.8,16.6,2.27,23.0,175,0.262,0.167
Simple Loops,Tutorial Motif,Swoop,3,mean,30.5,11.1,1.51,15.3,175,0.175,0.111
Simple Loops,Tutorial Motif,Swoop,4,mean,22.9,8.3,1.13,11.5,175,0.131,0.083
Simple Loops,Tutorial Motif,Swoop,1,cheapest,91.4,33.2,4.54,45.9,175,0.522,0.332
Simple Loops,Tutorial Motif,Swoop,2,cheapest,45.7,16.6,2.27,23.0,175,0.261,0.166
Simple Loops,Tutorial Motif,Swoop,3,cheapest,30.5,11.1,1.51,15.3,175,0.174,0.111
Simple Loops,Tutorial Motif,Swoop,4,cheapest,22.8,8.3,1.13,11.5,175,0.131,0.083
Simple Loops,Tutorial Motif,Tumble,1,mean,54.6,33.2,4.27,27.4,50,1.091,0.427
Simple Loops,Tutorial Motif,Tumble,2,mean,27.3,16.6,2.13,13.7,50,0.546,0.214
Simple Loops,Tutorial Motif,Tumble,3,mean,18.2,11.1,1.42,9.1,50,0.364,0.142
Simple Loops,Tutorial Motif,Tumble,4,mean,13.6,8.3,1.07,6.9,50,0.273,0.107
Simple Loops,Tutorial Motif,Tumble,1,cheapest,54.3,33.2,4.27,27.4,50,1.086,0.422
Simple Loops,Tutorial Motif,Tumble,2,cheapest,27.2,16.6,2.13,13.7,50,0.543,0.211
Simple Loops,Tutorial Motif,Tumble,3,cheapest,18.1,11.1,1.42,9.1,50,0.362,0.141
Simple Loops,Tutorial Motif,Tumble,4,cheapest,13.6,8.3,1.07,6.9,50,0.272,0.106
Simple Loops,Tutorial Motif,Zip,1,mean,106.6,33.2,4.24,53.4,100,1.066,0.734
Simple Loops,Tutorial Motif,Zip,2,mean,53.3,16.6,2.12,26.7,100,0.533,0.367
Simple Loops,Tutorial Motif,Zip,3,mean,35.5,11.1,1.41,17.8,100,0.355,0.245
Simple Loops,Tutorial Motif,Zip,4,mean,26.6,8.3,1.06,13.4,100,0.266,0.183
Simple Loops,Tutorial Motif,Zip,1,cheapest,106.3,33.2,4.24,53.4,100,1.063,0.731
Simple Loops,Tutorial Motif,Zip,2,cheapest,53.2,16.6,2.12,26.7,100,0.532,0.366
Simple Loops,Tutorial Motif,Zip,3,cheapest,35.4,11.1,1.41,17.8,100,0.354,0.244
Simple Loops,Tutorial Motif,Zip,4,cheapest,26.6,8.3,1.06,13.4,100,0.266,0.183
Phase One,Platform Zero,Chonky,1,mean,63.4,49.0,4.21,32.4,50,1.267,0.287
Phase One,Platform Zero,Chonky,2,mean,31.7,24.5,2.11,16.2,50,0.634,0.143
Phase One,Platform Zero,Chonky,3,mean,21.1,16.3,1.40,10.8,50,0.422,0.096
Phase One,Platform Zero,Chonky,4,mean,15.8,12.3,1.05,8.1,50,0.317,0.072
Phase One,Platform Zero,Chonky,1,cheapest,62.5,16.6,4.17,31.4,50,1.251,0.919
Phase One,Platform Zero,Chonky,2,cheapest,31.3,8.3,2.09,15.7,50,0.625,0.459
Phase One,Platform Zero,Chonky,3,cheapest,20.8,5.5,1.39,10.5,50,0.417,0.306
Phase One,Platform Zero,Chonky,4,cheapest,15.6,4.2,1.04,7.8,50,0.313,0.230
Phase One,Platform Zero,Cruz,1,mean,83.7,49.0,4.33,43.9,50,1.674,0.693
Phase One,Platform Zero,Cruz,2,mean,41.8,24.5,2.16,21.9,50,0.837,0.346
Phase One,Platform Zero,Cruz,3,mean,27.9,16.3,1.44,14.6,50,0.558,0.231
Phase One,Platform Zero,Cruz,4,mean,20.9,12.3,1.08,11.0,50,0.418,0.173
Phase One,Platform Zero,Cruz,1,cheapest,80.2,16.6,4.26,40.2,50,1.604,1.272
Phase One,Platform Zero,Cruz,2,cheapest,40.1,8.3,2.13,20.1,50,0.802,0.636
Phase One,Platform Zero,Cruz,3,cheapest,26.7,5.5,1.42,13.4,50,0.535,0.424
Phase One,Platform Zero,Cruz,4,cheapest,20.1,4.2,1.07,10.1,50,0.401,0.318
Phase One,Platform Zero,Howler,1,mean,171.4,49.0,4.22,88.1,125,1.371,0.979
Phase One,Platform Zero,Howler,2,mean,85.7,24.5,2.11,44.0,125,0.686,0.489
Phase One,Platform Zero,Howler,3,mean,57.1,16.3,1.41,29.4,125,0.457,0.326
Phase One,Platform Zero,Howler,4,mean,42.8,12.3,1.06,22.0,125,0.343,0.245
Phase One,Platform Zero,Howler,1,cheapest,167.3,16.6,4.18,83.8,125,1.338,1.205
Phase One,Platform Zero,Howler,2,cheapest,83.6,8.3,2.09,41.9,125,0.669,0.603
Phase One,Platform Zero,Howler,3,cheapest,55.8,5.5,1.39,27.9,125,0.446,0.402
Phase One,Platform Zero,Howler,4,cheapest,41.8,4.2,1.04,20.9,125,0.335,0.301
Phase One,Platform Zero,Sandwave,1,mean,60.5,49.0,4.33,34.1,75,0.807,0.153
Phase One,Platform Zero,Sandwave,2,mean,30.3,24.5,2.17,17.0,75,0.403,0.077
Phase One,Platform Zero,Sandwave,3,mean,20.2,16.3,1.44,11.4,75,0.269,0.051
Phase One,Platform Zero,Sandwave,4,mean,15.1,12.3,1.08,8.5,75,0.202,0.038
Phase One,Platform Zero,Sandwave,1,cheapest,53.5,16.6,4.23,26.9,75,0.713,0.492
Phase One,Platform Zero,Sandwave,2,cheapest,26.7,8.3,2.12,13.4,75,0.357,0.246
Phase One,Platform Zero,Sandwave,3,cheapest,17.8,5.5,1.41,9.0,75,0.238,0.164
Phase One,Platform Zero,Sandwave,4,cheapest,13.4,4.2,1.06,6.7,75,0.178,0.123
Phase One,Platform Zero,Squiggle,1,mean,47.7,49.0,4.40,27.9,50,0.955,-0.026
Phase One,Platform Zero,Squiggle,2,mean,23.9,24.5,2.20,13.9,50,0.477,-0.013
Phase One,Platform Zero,Squiggle,3,mean,15.9,16.3,1.47,9.3,50,0.318,-0.009
Phase One,Platform Zero,Squiggle,4,mean,11.9,12.3,1.10,7.0,50,0.239,-0.007
Phase One,Platform Zero,Squiggle,1,cheapest,40.3,16.6,4.24,20.3,50,0.806,0.474
Phase One,Platform Zero,Squiggle,2,cheapest,20.1,8.3,2.12,10.1,50,0.403,0.237
Phase One,Platform Zero,Squiggle,3,cheapest,13.4,5.5,1.41,6.8,50,0.269,0.158
Phase One,Platform Zero,Squiggle,4,cheapest,10.1,4.2,1.06,5.1,50,0.201,0.118
Phase One,Platform Zero,Swoop,1,mean,93.8,49.0,4.49,49.9,175,0.536,0.256
Phase One,Platform Zero,Swoop,2,mean,46.9,24.5,2.24,25.0,175,0.268,0.128
Phase One,Platform Zero,Swoop,3,mean,31.3,16.3,1.50,16.6,175,0.179,0.085
Phase One,Platform Zero,Swoop,4,mean,23.4,12.3,1.12,12.5,175,0.134,0.064
Phase One,Platform Zero,Swoop,1,cheapest,88.3,16.6,4.39,44.3,175,0.505,0.410
Phase One,Platform Zero,Swoop,2,cheapest,44.1,8.3,2.20,22.1,175,0.252,0.205
Phase One,Platform Zero,Swoop,3,cheapest,29.4,5.5,1.46,14.8,175,0.168,0.137
Phase One,Platform Zero,Swoop,4,cheapest,22.1,4.2,1.10,11.1,175,0.126,0.102
Phase One,Platform Zero,Tumble,1,mean,59.4,49.0,4.26,33.2,50,1.187,0.206
Phase One,Platform Zero,Tumble,2,mean,29.7,24.5,2.13,16.6,50,0.594,0.103
Phase One,Platform Zero,Tumble,3,mean,19.8,16.3,1.42,11.1,50,0.396,0.069
Phase One,Platform Zero,Tumble,4,mean,14.8,12.3,1.06,8.3,50,0.297,0.052
Phase One,Platform Zero,Tumble,1,cheapest,53.0,16.6,4.20,26.6,50,1.060,0.728
Phase One,Platform Zero,Tumble,2,cheapest,26.5,8.3,2.10,13.3,50,0.530,0.364
Phase One,Platform Zero,Tumble,3,cheapest,17.7,5.5,1.40,8.9,50,0.353,0.243
Phase One,Platform Zero,Tumble,4,cheapest,13.2,4.2,1.05,6.7,50,0.265,0.182
Phase One,Platform Zero,Zip,1,mean,109.0,49.0,4.22,57.0,100,1.090,0.600
Phase One,Platform Zero,Zip,2,mean,54.5,24.5,2.11,28.5,100,0.545,0.300
Phase One,Platform Zero,Zip,3,mean,36.3,16.3,1.41,19.0,100,0.363,0.200
Phase One,Platform Zero,Zip,4,mean,27.2,12.3,1.05,14.3,100,0.272,0.150
Phase One,Platform Zero,Zip,1,cheapest,104.6,16.6,4.18,52.4,100,1.046,0.880
Phase One,Platform Zero,Zip,2,cheapest,52.3,8.3,2.09,26.2,100,0.523,0.440
Phase One,Platform Zero,Zip,3,cheapest,34.9,5.5,1.39,17.5,100,0.349,0.293
Phase One,Platform Zero,Zip,4,cheapest,26.1,4.2,1.04,13.1,100,0.261,0.220
Phase One,Ascending,Chonky,1,mean,98.4,192.4,6.54,34.2,50,1.968,-1.880
Phase One,Ascending,Chonky,2,mean,49.2,96.2,3.27,17.1,50,0.984,-0.940
Phase One,Ascending,Chonky,3,mean,32.8,64.1,2.18,11.4,50,0.656,-0.627
Phase One,Ascending,Chonky,4,mean,24.6,48.1,1.63,8.6,50,0.492,-0.470
Phase One,Ascending,Chonky,1,cheapest,96.4,99.6,6.45,32.5,50,1.929,-0.063
Phase One,Ascending,Chonky,2,cheapest,48.2,49.8,3.22,16.2,50,0.964,-0.032
Phase One,Ascending,Chonky,3,cheapest,32.1,33.2,2.15,10.8,50,0.643,-0.021
Phase One,Ascending,Chonky,4,cheapest,24.1,24.9,1.61,8.1,50,0.482,-0.016
Phase One,Ascending,Cruz,1,mean,136.8,192.4,6.82,49.8,50,2.737,-1.111
Phase One,Ascending,Cruz,2,mean,68.4,96.2,3.41,24.9,50,1.368,-0.556
Phase One,Ascending,Cruz,3,mean,45.6,64.1,2.27,16.6,50,0.912,-0.370
Phase One,Ascending,Cruz,4,mean,34.2,48.1,1.71,12.4,50,0.684,-0.278
Phase One,Ascending,Cruz,1,cheapest,126.7,99.6,6.68,42.6,50,2.533,0.541
Phase One,Ascending,Cruz,2,cheapest,63.3,49.8,3.34,21.3,50,1.267,0.271
Phase One,Ascending,Cruz,3,cheapest,42.2,33.2,2.23,14.2,50,0.844,0.180
Phase One,Ascending,Cruz,4,cheapest,31.7,24.9,1.67,10.6,50,0.633,0.135
Phase One,Ascending,Howler,1,mean,271.5,192.4,6.58,95.2,125,2.172,0.633
Phase One,Ascending,Howler,2,mean,135.8,96.2,3.29,47.6,125,1.086,0.317
Phase One,Ascending,Howler,3,mean,90.5,64.1,2.19,31.7,125,0.724,0.211
Phase One,Ascending,Howler,4,mean,67.9,48.1,1.64,23.8,125,0.543,0.158
Phase One,Ascending,Howler,1,cheapest,259.7,99.6,6.46,86.9,125,2.078,1.281
Phase One,Ascending,Howler,2,cheapest,129.9,49.8,3.23,43.5,125,1.039,0.641
Phase One,Ascending,Howler,3,cheapest,86.6,33.2,2.15,29.0,125,0.693,0.427
Phase One,Ascending,Howler,4,cheapest,64.9,24.9,1.62,21.7,125,0.519,0.320
Phase One,Ascending,Sandwave,1,mean,108.9,192.4,6.91,44.7,75,1.452,-1.113
Phase One,Ascending,Sandwave,2,mean,54.4,96.2,3.46,22.3,75,0.726,-0.557
Phase One,Ascending,Sandwave,3,mean,36.3,64.1,2.30,14.9,75,0.484,-0.371
Phase One,Ascending,Sandwave,4,mean,27.2,48.1,1.73,11.2,75,0.363,-0.278
Phase One,Ascending,Sandwave,1,cheapest,86.1,99.6,6.64,29.0,75,1.149,-0.179
Phase One,Ascending,Sandwave,2,cheapest,43.1,49.8,3.32,14.5,75,0.574,-0.090
Phase One,Ascending,Sandwave,3,cheapest,28.7,33.2,2.21,9.7,75,0.383,-0.060
Phase One,Ascending,Sandwave,4,cheapest,21.5,24.9,1.66,7.3,75,0.287,-0.045
Phase One,Ascending,Squiggle,1,mean,89.7,192.4,7.10,38.9,50,1.794,-2.054
Phase One,Ascending,Squiggle,2,mean,44.8,96.2,3.55,19.4,50,0.897,-1.027
Phase One,Ascending,Squiggle,3,mean,29.9,64.1,2.37,13.0,50,0.598,-0.685
Phase One,Ascending,Squiggle,4,mean,22.4,48.1,1.78,9.7,50,0.448,-0.514
Phase One,Ascending,Squiggle,1,cheapest,65.1,99.6,6.61,22.0,50,1.302,-0.690
Phase One,Ascending,Squiggle,2,cheapest,32.6,49.8,3.31,11.0,50,0.651,-0.345
Phase One,Ascending,Squiggle,3,cheapest,21.7,33.2,2.20,7.3,50,0.434,-0.230
Phase One,Ascending,Squiggle,4,cheapest,16.3,24.9,1.65,5.5,50,0.326,-0.172
Phase One,Ascending,Swoop,1,mean,158.4,192.4,7.23,59.0,175,0.905,-0.194
Phase One,Ascending,Swoop,2,mean,79.2,96.2,3.62,29.5,175,0.453,-0.097
Phase One,Ascending,Swoop,3,mean,52.8,64.1,2.41,19.7,175,0.302,-0.065
Phase One,Ascending,Swoop,4,mean,39.6,48.1,1.81,14.8,175,0.226,-0.049
Phase One,Ascending,Swoop,1,cheapest,142.1,99.6,7.02,47.7,175,0.812,0.243
Phase One,Ascending,Swoop,2,cheapest,71.1,49.8,3.51,23.9,175,0.406,0.121
Phase One,Ascending,Swoop,3,cheapest,47.4,33.2,2.34,15.9,175,0.271,0.081
Phase One,Ascending,Swoop,4,cheapest,35.5,24.9,1.76,11.9,175,0.203,0.061
Phase One,Ascending,Tumble,1,mean,105.2,192.4,6.66,42.7,50,2.103,-1.745
Phase One,Ascending,Tumble,2,mean,52.6,96.2,3.33,21.4,50,1.052,-0.872
Phase One,Ascending,Tumble,3,mean,35.1,64.1,2.22,14.2,50,0.701,-0.582
Phase One,Ascending,Tumble,4,mean,26.3,48.1,1.67,10.7,50,0.526,-0.436
Phase One,Ascending,Tumble,1,cheapest,84.4,99.6,6.51,28.5,50,1.688,-0.304
Phase One,Ascending,Tumble,2,cheapest,42.2,49.8,3.26,14.2,50,0.844,-0.152
Phase One,Ascending,Tumble,3,cheapest,28.1,33.2,2.17,9.5,50,0.563,-0.101
Phase One,Ascending,Tumble,4,cheapest,21.1,24.9,1.63,7.1,50,0.422,-0.076
Phase One,Ascending,Zip,1,mean,176.2,192.4,6.55,64.1,100,1.762,-0.162
Phase One,Ascending,Zip,2,mean,88.1,96.2,3.27,32.0,100,0.881,-0.081
Phase One,Ascending,Zip,3,mean,58.7,64.1,2.18,21.4,100,0.587,-0.054
Phase One,Ascending,Zip,4,mean,44.1,48.1,1.64,16.0,100,0.441,-0.040
Phase One,Ascending,Zip,1,cheapest,162.5,99.6,6.45,54.5,100,1.625,0.629
Phase One,Ascending,Zip,2,cheapest,81.3,49.8,3.23,27.3,100,0.813,0.315
Phase One,Ascending,Zip,3,cheapest,54.2,33.2,2.15,18.2,100,0.542,0.210
Phase One,Ascending,Zip,4,cheapest,40.6,24.9,1.61,13.6,100,0.406,0.157
Phase One,Arrival,Chonky,1,mean,64.9,95.8,4.32,32.9,50,1.299,-0.618
Phase One,Arrival,Chonky,2,mean,32.5,47.9,2.16,16.4,50,0.649,-0.309
Phase One,Arrival,Chonky,3,mean,21.6,31.9,1.44,11.0,50,0.433,-0.206
Phase One,Arrival,Chonky,4,mean,16.2,24.0,1.08,8.2,50,0.325,-0.154
Phase One,Arrival,Chonky,1,cheapest,64.5,83.0,4.34,32.9,50,1.289,-0.371
Phase One,Arrival,Chonky,2,cheapest,32.2,41.5,2.17,16.4,50,0.645,-0.185
Phase One,Arrival,Chonky,3,cheapest,21.5,27.7,1.45,11.0,50,0.430,-0.124
Phase One,Arrival,Chonky,4,cheapest,16.1,20.8,1.09,8.2,50,0.322,-0.093
Phase One,Arrival,Cruz,1,mean,88.0,95.8,4.49,45.4,50,1.760,-0.157
Phase One,Arrival,Cruz,2,mean,44.0,47.9,2.25,22.7,50,0.880,-0.078
Phase One,Arrival,Cruz,3,mean,29.3,31.9,1.50,15.1,50,0.587,-0.052
Phase One,Arrival,Cruz,4,mean,22.0,24.0,1.12,11.4,50,0.440,-0.039
Phase One,Arrival,Cruz,1,cheapest,85.5,83.0,4.52,43.4,50,1.709,0.049
Phase One,Arrival,Cruz,2,cheapest,42.7,41.5,2.26,21.7,50,0.855,0.025
Phase One,Arrival,Cruz,3,cheapest,28.5,27.7,1.51,14.5,50,0.570,0.016
Phase One,Arrival,Cruz,4,cheapest,21.4,20.8,1.13,10.8,50,0.427,0.012
Phase One,Arrival,Howler,1,mean,177.1,95.8,4.34,89.9,125,1.417,0.651
Phase One,Arrival,Howler,2,mean,88.6,47.9,2.17,45.0,125,0.709,0.325
Phase One,Arrival,Howler,3,mean,59.0,31.9,1.45,30.0,125,0.472,0.217
Phase One,Arrival,Howler,4,mean,44.3,24.0,1.08,22.5,125,0.354,0.163
Phase One,Arrival,Howler,1,cheapest,174.8,83.0,4.36,88.0,125,1.398,0.734
Phase One,Arrival,Howler,2,cheapest,87.4,41.5,2.18,44.0,125,0.699,0.367
Phase One,Arrival,Howler,3,cheapest,58.3,27.7,1.45,29.3,125,0.466,0.245
Phase One,Arrival,Howler,4,cheapest,43.7,20.8,1.09,22.0,125,0.350,0.184
Phase One,Arrival,Sandwave,1,mean,65.8,95.8,4.51,36.8,75,0.877,-0.401
Phase One,Arrival,Sandwave,2,mean,32.9,47.9,2.26,18.4,75,0.438,-0.200
Phase One,Arrival,Sandwave,3,mean,21.9,31.9,1.50,12.3,75,0.292,-0.134
Phase One,Arrival,Sandwave,4,mean,16.4,24.0,1.13,9.2,75,0.219,-0.100
Phase One,Arrival,Sandwave,1,cheapest,58.3,83.0,4.49,29.8,75,0.778,-0.329
Phase One,Arrival,Sandwave,2,cheapest,29.2,41.5,2.25,14.9,75,0.389,-0.164
Phase One,Arrival,Sandwave,3,cheapest,19.4,27.7,1.50,9.9,75,0.259,-0.110
Phase One,Arrival,Sandwave,4,cheapest,14.6,20.8,1.12,7.4,75,0.194,-0.082
Phase One,Arrival,Squiggle,1,mean,52.5,95.8,4.58,30.7,50,1.050,-0.866
Phase One,Arrival,Squiggle,2,mean,26.3,47.9,2.29,15.3,50,0.525,-0.433
Phase One,Arrival,Squiggle,3,mean,17.5,31.9,1.53,10.2,50,0.350,-0.289
Phase One,Arrival,Squiggle,4,mean,13.1,24.0,1.14,7.7,50,0.263,-0.217
Phase One,Arrival,Squiggle,1,cheapest,44.0,83.0,4.47,22.6,50,0.881,-0.779
Phase One,Arrival,Squiggle,2,cheapest,22.0,41.5,2.23,11.3,50,0.440,-0.390
Phase One,Arrival,Squiggle,3,cheapest,14.7,27.7,1.49,7.5,50,0.294,-0.260
Phase One,Arrival,Squiggle,4,cheapest,11.0,20.8,1.12,5.7,50,0.220,-0.195
Phase One,Arrival,Swoop,1,mean,100.4,95.8,4.74,52.3,175,0.574,0.026
Phase One,Arrival,Swoop,2,mean,50.2,47.9,2.37,26.2,175,0.287,0.013
Phase One,Arrival,Swoop,3,mean,33.5,31.9,1.58,17.4,175,0.191,0.009
Phase One,Arrival,Swoop,4,mean,25.1,24.0,1.18,13.1,175,0.143,0.007
Phase One,Arrival,Swoop,1,cheapest,96.5,83.0,4.78,48.9,175,0.552,0.077
Phase One,Arrival,Swoop,2,cheapest,48.3,41.5,2.39,24.4,175,0.276,0.039
Phase One,Arrival,Swoop,3,cheapest,32.2,27.7,1.59,16.3,175,0.184,0.026
Phase One,Arrival,Swoop,4,cheapest,24.1,20.8,1.20,12.2,175,0.138,0.019
Phase One,Arrival,Tumble,1,mean,63.9,95.8,4.38,35.6,50,1.278,-0.638
Phase One,Arrival,Tumble,2,mean,32.0,47.9,2.19,17.8,50,0.639,-0.319
Phase One,Arrival,Tumble,3,mean,21.3,31.9,1.46,11.9,50,0.426,-0.213
Phase One,Arrival,Tumble,4,mean,16.0,24.0,1.10,8.9,50,0.320,-0.160
Phase One,Arrival,Tumble,1,cheapest,57.0,83.0,4.39,29.1,50,1.139,-0.521
Phase One,Arrival,Tumble,2,cheapest,28.5,41.5,2.20,14.6,50,0.570,-0.260
Phase One,Arrival,Tumble,3,cheapest,19.0,27.7,1.46,9.7,50,0.380,-0.174
Phase One,Arrival,Tumble,4,cheapest,14.2,20.8,1.10,7.3,50,0.285,-0.130
Phase One,Arrival,Zip,1,mean,113.3,95.8,4.33,58.8,100,1.133,0.175
Phase One,Arrival,Zip,2,mean,56.6,47.9,2.16,29.4,100,0.566,0.087
Phase One,Arrival,Zip,3,mean,37.8,31.9,1.44,19.6,100,0.378,0.058
Phase One,Arrival,Zip,4,mean,28.3,24.0,1.08,14.7,100,0.283,0.044
Phase One,Arrival,Zip,1,cheapest,109.2,83.0,4.35,55.2,100,1.092,0.262
Phase One,Arrival,Zip,2,cheapest,54.6,41.5,2.17,27.6,100,0.546,0.131
Phase One,Arrival,Zip,3,cheapest,36.4,27.7,1.45,18.4,100,0.364,0.087
Phase One,Arrival,Zip,4,cheapest,27.3,20.8,1.09,13.8,100,0.273,0.066
Phase One,Space,Chonky,1,mean,65.4,82.2,4.35,33.3,50,1.308,-0.336
Phase One,Space,Chonky,2,mean,32.7,41.1,2.18,16.6,50,0.654,-0.168
Phase One,Space,Chonky,3,mean,21.8,27.4,1.45,11.1,50,0.436,-0.112
Phase One,Space,Chonky,4,mean,16.4,20.6,1.09,8.3,50,0.327,-0.084
Phase One,Space,Chonky,1,cheapest,65.3,83.0,4.39,33.3,50,1.305,-0.355
Phase One,Space,Chonky,2,cheapest,32.6,41.5,2.20,16.6,50,0.653,-0.177
Phase One,Space,Chonky,3,cheapest,21.8,27.7,1.46,11.1,50,0.435,-0.118
Phase One,Space,Chonky,4,cheapest,16.3,20.8,1.10,8.3,50,0.326,-0.089
Phase One,Space,Cruz,1,mean,88.2,82.2,4.54,44.7,50,1.763,0.118
Phase One,Space,Cruz,2,mean,44.1,41.1,2.27,22.4,50,0.882,0.059
Phase One,Space,Cruz,3,mean,29.4,27.4,1.51,14.9,50,0.588,0.039
Phase One,Space,Cruz,4,mean,22.0,20.6,1.13,11.2,50,0.441,0.030
Phase One,Space,Cruz,1,cheapest,87.0,83.0,4.60,44.1,50,1.740,0.080
Phase One,Space,Cruz,2,cheapest,43.5,41.5,2.30,22.1,50,0.870,0.040
Phase One,Space,Cruz,3,cheapest,29.0,27.7,1.53,14.7,50,0.580,0.027
Phase One,Space,Cruz,4,cheapest,21.7,20.8,1.15,11.0,50,0.435,0.020
Phase One,Space,Howler,1,mean,177.6,82.2,4.37,89.2,125,1.421,0.763
Phase One,Space,Howler,2,mean,88.8,41.1,2.18,44.6,125,0.710,0.381
Phase One,Space,Howler,3,mean,59.2,27.4,1.46,29.7,125,0.474,0.254
Phase One,Space,Howler,4,mean,44.4,20.6,1.09,22.3,125,0.355,0.191
Phase One,Space,Howler,1,cheapest,176.9,83.0,4.41,89.1,125,1.415,0.751
Phase One,Space,Howler,2,cheapest,88.4,41.5,2.20,44.5,125,0.707,0.375
Phase One,Space,Howler,3,cheapest,59.0,27.7,1.47,29.7,125,0.472,0.250
Phase One,Space,Howler,4,cheapest,44.2,20.8,1.10,22.3,125,0.354,0.188
Phase One,Space,Sandwave,1,mean,64.1,82.2,4.53,34.6,75,0.855,-0.242
Phase One,Space,Sandwave,2,mean,32.1,41.1,2.27,17.3,75,0.428,-0.121
Phase One,Space,Sandwave,3,mean,21.4,27.4,1.51,11.5,75,0.285,-0.081
Phase One,Space,Sandwave,4,mean,16.0,20.6,1.13,8.6,75,0.214,-0.060
Phase One,Space,Sandwave,1,cheapest,59.2,83.0,4.56,30.2,75,0.790,-0.317
Phase One,Space,Sandwave,2,cheapest,29.6,41.5,2.28,15.1,75,0.395,-0.159
Phase One,Space,Sandwave,3,cheapest,19.7,27.7,1.52,10.1,75,0.263,-0.106
Phase One,Space,Sandwave,4,cheapest,14.8,20.8,1.14,7.6,75,0.197,-0.079
Phase One,Space,Squiggle,1,mean,50.6,82.2,4.59,28.3,50,1.012,-0.633
Phase One,Space,Squiggle,2,mean,25.3,41.1,2.29,14.1,50,0.506,-0.316
Phase One,Space,Squiggle,3,mean,16.9,27.4,1.53,9.4,50,0.337,-0.211
Phase One,Space,Squiggle,4,mean,12.7,20.6,1.15,7.1,50,0.253,-0.158
Phase One,Space,Squiggle,1,cheapest,44.8,83.0,4.54,23.0,50,0.895,-0.765
Phase One,Space,Squiggle,2,cheapest,22.4,41.5,2.27,11.5,50,0.448,-0.382
Phase One,Space,Squiggle,3,cheapest,14.9,27.7,1.51,7.7,50,0.298,-0.255
Phase One,Space,Squiggle,4,cheapest,11.2,20.8,1.13,5.8,50,0.224,-0.191
Phase One,Space,Swoop,1,mean,100.7,82.2,4.80,51.3,175,0.575,0.105
Phase One,Space,Swoop,2,mean,50.4,41.1,2.40,25.6,175,0.288,0.053
Phase One,Space,Swoop,3,mean,33.6,27.4,1.60,17.1,175,0.192,0.035
Phase One,Space,Swoop,4,mean,25.2,20.6,1.20,12.8,175,0.144,0.026
Phase One,Space,Swoop,1,cheapest,99.0,83.0,4.90,50.1,175,0.566,0.091
Phase One,Space,Swoop,2,cheapest,49.5,41.5,2.45,25.1,175,0.283,0.046
Phase One,Space,Swoop,3,cheapest,33.0,27.7,1.63,16.7,175,0.189,0.030
Phase One,Space,Swoop,4,cheapest,24.7,20.8,1.22,12.5,175,0.141,0.023
Phase One,Space,Tumble,1,mean,62.4,82.2,4.41,33.6,50,1.248,-0.396
Phase One,Space,Tumble,2,mean,31.2,41.1,2.21,16.8,50,0.624,-0.198
Phase One,Space,Tumble,3,mean,20.8,27.4,1.47,11.2,50,0.416,-0.132
Phase One,Space,Tumble,4,mean,15.6,20.6,1.10,8.4,50,0.312,-0.099
Phase One,Space,Tumble,1,cheapest,57.7,83.0,4.45,29.5,50,1.155,-0.505
Phase One,Space,Tumble,2,cheapest,28.9,41.5,2.22,14.7,50,0.577,-0.253
Phase One,Space,Tumble,3,cheapest,19.2,27.7,1.48,9.8,50,0.385,-0.168
Phase One,Space,Tumble,4,cheapest,14.4,20.8,1.11,7.4,50,0.289,-0.126
Phase One,Space,Zip,1,mean,113.0,82.2,4.36,57.7,100,1.130,0.307
Phase One,Space,Zip,2,mean,56.5,41.1,2.18,28.9,100,0.565,0.154
Phase One,Space,Zip,3,mean,37.7,27.4,1.45,19.2,100,0.377,0.102
Phase One,Space,Zip,4,mean,28.2,20.6,1.09,14.4,100,0.282,0.077
Phase One,Space,Zip,1,cheapest,110.6,83.0,4.40,55.9,100,1.106,0.276
Phase One,Space,Zip,2,cheapest,55.3,41.5,2.20,28.0,100,0.553,0.138
Phase One,Space,Zip,3,cheapest,36.9,27.7,1.47,18.6,100,0.369,0.092
Phase One,Space,Zip,4,cheapest,27.6,20.8,1.10,14.0,100,0.276,0.069
Phase One,Adventure Awaits,Chonky,1,mean,132.9,241.4,8.84,34.2,50,2.658,-2.171
Phase One,Adventure Awaits,Chonky,2,mean,66.4,120.7,4.42,17.1,50,1.329,-1.085
Phase One,Adventure Awaits,Chonky,3,mean,44.3,80.5,2.95,11.4,50,0.886,-0.724
Phase One,Adventure Awaits,Chonky,4,mean,33.2,60.4,2.21,8.6,50,0.664,-0.543
Phase One,Adventure Awaits,Chonky,1,cheapest,134.9,265.6,9.01,34.2,50,2.698,-2.614
Phase One,Adventure Awaits,Chonky,2,cheapest,67.4,132.8,4.50,17.1,50,1.349,-1.307
Phase One,Adventure Awaits,Chonky,3,cheapest,45.0,88.5,3.00,11.4,50,0.899,-0.871
Phase One,Adventure Awaits,Chonky,4,cheapest,33.7,66.4,2.25,8.6,50,0.674,-0.654
Phase One,Adventure Awaits,Cruz,1,mean,182.5,241.4,9.29,46.2,50,3.651,-1.178
Phase One,Adventure Awaits,Cruz,2,mean,91.3,120.7,4.64,23.1,50,1.825,-0.589
Phase One,Adventure Awaits,Cruz,3,mean,60.8,80.5,3.10,15.4,50,1.217,-0.393
Phase One,Adventure Awaits,Cruz,4,mean,45.6,60.4,2.32,11.6,50,0.913,-0.295
Phase One,Adventure Awaits,Cruz,1,cheapest,182.9,265.6,9.54,46.2,50,3.658,-1.654
Phase One,Adventure Awaits,Cruz,2,cheapest,91.5,132.8,4.77,23.1,50,1.829,-0.827
Phase One,Adventure Awaits,Cruz,3,cheapest,61.0,88.5,3.18,15.4,50,1.219,-0.551
Phase One,Adventure Awaits,Cruz,4,cheapest,45.7,66.4,2.38,11.6,50,0.915,-0.413
Phase One,Adventure Awaits,Howler,1,mean,363.4,241.4,8.89,91.9,125,2.907,0.976
Phase One,Adventure Awaits,Howler,2,mean,181.7,120.7,4.44,46.0,125,1.454,0.488
Phase One,Adventure Awaits,Howler,3,mean,121.1,80.5,2.96,30.6,125,0.969,0.325
Phase One,Adventure Awaits,Howler,4,mean,90.9,60.4,2.22,23.0,125,0.727,0.244
Phase One,Adventure Awaits,Howler,1,cheapest,365.7,265.6,9.05,91.9,125,2.926,0.801
Phase One,Adventure Awaits,Howler,2,cheapest,182.9,132.8,4.53,46.0,125,1.463,0.400
Phase One,Adventure Awaits,Howler,3,cheapest,121.9,88.5,3.02,30.6,125,0.975,0.267
Phase One,Adventure Awaits,Howler,4,cheapest,91.4,66.4,2.26,23.0,125,0.731,0.200
Phase One,Adventure Awaits,Sandwave,1,mean,136.8,241.4,9.32,37.1,75,1.825,-1.395
Phase One,Adventure Awaits,Sandwave,2,mean,68.4,120.7,4.66,18.6,75,0.912,-0.697
Phase One,Adventure Awaits,Sandwave,3,mean,45.6,80.5,3.11,12.4,75,0.608,-0.465
Phase One,Adventure Awaits,Sandwave,4,mean,34.2,60.4,2.33,9.3,75,0.456,-0.349
Phase One,Adventure Awaits,Sandwave,1,cheapest,127.2,265.6,9.47,32.3,75,1.696,-1.846
Phase One,Adventure Awaits,Sandwave,2,cheapest,63.6,132.8,4.74,16.1,75,0.848,-0.923
Phase One,Adventure Awaits,Sandwave,3,cheapest,42.4,88.5,3.16,10.8,75,0.565,-0.615
Phase One,Adventure Awaits,Sandwave,4,cheapest,31.8,66.4,2.37,8.1,75,0.424,-0.461
Phase One,Adventure Awaits,Squiggle,1,mean,109.3,241.4,9.44,31.0,50,2.186,-2.643
Phase One,Adventure Awaits,Squiggle,2,mean,54.6,120.7,4.72,15.5,50,1.093,-1.322
Phase One,Adventure Awaits,Squiggle,3,mean,36.4,80.5,3.15,10.3,50,0.729,-0.881
Phase One,Adventure Awaits,Squiggle,4,mean,27.3,60.4,2.36,7.7,50,0.546,-0.661
Phase One,Adventure Awaits,Squiggle,1,cheapest,96.7,265.6,9.39,24.7,50,1.934,-3.378
Phase One,Adventure Awaits,Squiggle,2,cheapest,48.4,132.8,4.69,12.3,50,0.967,-1.689
Phase One,Adventure Awaits,Squiggle,3,cheapest,32.2,88.5,3.13,8.2,50,0.645,-1.126
Phase One,Adventure Awaits,Squiggle,4,cheapest,24.2,66.4,2.35,6.2,50,0.484,-0.844
Phase One,Adventure Awaits,Swoop,1,mean,211.0,241.4,9.93,53.3,175,1.206,-0.174
Phase One,Adventure Awaits,Swoop,2,mean,105.5,120.7,4.97,26.6,175,0.603,-0.087
Phase One,Adventure Awaits,Swoop,3,mean,70.3,80.5,3.31,17.8,175,0.402,-0.058
Phase One,Adventure Awaits,Swoop,4,mean,52.8,60.4,2.48,13.3,175,0.301,-0.043
Phase One,Adventure Awaits,Swoop,1,cheapest,210.9,265.6,10.31,53.2,175,1.205,-0.313
Phase One,Adventure Awaits,Swoop,2,cheapest,105.4,132.8,5.15,26.6,175,0.602,-0.156
Phase One,Adventure Awaits,Swoop,3,cheapest,70.3,88.5,3.44,17.7,175,0.402,-0.104
Phase One,Adventure Awaits,Swoop,4,cheapest,52.7,66.4,2.58,13.3,175,0.301,-0.078
Phase One,Adventure Awaits,Tumble,1,mean,132.3,241.4,9.00,35.9,50,2.647,-2.182
Phase One,Adventure Awaits,Tumble,2,mean,66.2,120.7,4.50,18.0,50,1.323,-1.091
Phase One,Adventure Awaits,Tumble,3,mean,44.1,80.5,3.00,12.0,50,0.882,-0.727
Phase One,Adventure Awaits,Tumble,4,mean,33.1,60.4,2.25,9.0,50,0.662,-0.546
Phase One,Adventure Awaits,Tumble,1,cheapest,123.0,265.6,9.15,31.2,50,2.460,-2.852
Phase One,Adventure Awaits,Tumble,2,cheapest,61.5,132.8,4.58,15.6,50,1.230,-1.426
Phase One,Adventure Awaits,Tumble,3,cheapest,41.0,88.5,3.05,10.4,50,0.820,-0.951
Phase One,Adventure Awaits,Tumble,4,cheapest,30.7,66.4,2.29,7.8,50,0.615,-0.713
Phase One,Adventure Awaits,Zip,1,mean,232.4,241.4,8.86,59.4,100,2.324,-0.090
Phase One,Adventure Awaits,Zip,2,mean,116.2,120.7,4.43,29.7,100,1.162,-0.045
Phase One,Adventure Awaits,Zip,3,mean,77.5,80.5,2.95,19.8,100,0.775,-0.030
Phase One,Adventure Awaits,Zip,4,mean,58.1,60.4,2.21,14.8,100,0.581,-0.023
Phase One,Adventure Awaits,Zip,1,cheapest,229.3,265.6,9.03,57.8,100,2.293,-0.363
Phase One,Adventure Awaits,Zip,2,cheapest,114.6,132.8,4.51,28.9,100,1.146,-0.182
Phase One,Adventure Awaits,Zip,3,cheapest,76.4,88.5,3.01,19.3,100,0.764,-0.121
Phase One,Adventure Awaits,Zip,4,cheapest,57.3,66.4,2.26,14.5,100,0.573,-0.091
Phase One,A New Discovery,Chonky,1,mean,99.3,179.6,6.61,34.2,50,1.987,-1.605
Phase One,A New Discovery,Chonky,2,mean,49.7,89.8,3.31,17.1,50,0.993,-0.803
Phase One,A New Discovery,Chonky,3,mean,33.1,59.9,2.20,11.4,50,0.662,-0.535
Phase One,A New Discovery,Chonky,4,mean,24.8,44.9,1.65,8.6,50,0.497,-0.401
Phase One,A New Discovery,Chonky,1,cheapest,97.3,135.9,6.51,33.0,50,1.946,-0.772
Phase One,A New Discovery,Chonky,2,cheapest,48.7,68.0,3.26,16.5,50,0.973,-0.386
Phase One,A New Discovery,Chonky,3,cheapest,32.4,45.3,2.17,11.0,50,0.649,-0.257
Phase One,A New Discovery,Chonky,4,cheapest,24.3,34.0,1.63,8.2,50,0.487,-0.193
Phase One,A New Discovery,Cruz,1,mean,136.0,179.6,6.94,47.5,50,2.720,-0.872
Phase One,A New Discovery,Cruz,2,mean,68.0,89.8,3.47,23.7,50,1.360,-0.436
Phase One,A New Discovery,Cruz,3,mean,45.3,59.9,2.31,15.8,50,0.907,-0.291
Phase One,A New Discovery,Cruz,4,mean,34.0,44.9,1.73,11.9,50,0.680,-0.218
Phase One,A New Discovery,Cruz,1,cheapest,129.8,135.9,6.78,43.8,50,2.597,-0.121
Phase One,A New Discovery,Cruz,2,cheapest,64.9,68.0,3.39,21.9,50,1.298,-0.061
Phase One,A New Discovery,Cruz,3,cheapest,43.3,45.3,2.26,14.6,50,0.866,-0.040
Phase One,A New Discovery,Cruz,4,cheapest,32.5,34.0,1.69,10.9,50,0.649,-0.030
Phase One,A New Discovery,Howler,1,mean,271.5,179.6,6.65,92.6,125,2.172,0.735
Phase One,A New Discovery,Howler,2,mean,135.7,89.8,3.32,46.3,125,1.086,0.368
Phase One,A New Discovery,Howler,3,mean,90.5,59.9,2.22,30.9,125,0.724,0.245
Phase One,A New Discovery,Howler,4,mean,67.9,44.9,1.66,23.1,125,0.543,0.184
Phase One,A New Discovery,Howler,1,cheapest,264.0,135.9,6.54,88.5,125,2.112,1.025
Phase One,A New Discovery,Howler,2,cheapest,132.0,68.0,3.27,44.3,125,1.056,0.512
Phase One,A New Discovery,Howler,3,cheapest,88.0,45.3,2.18,29.5,125,0.704,0.342
Phase One,A New Discovery,Howler,4,cheapest,66.0,34.0,1.63,22.1,125,0.528,0.256
Phase One,A New Discovery,Sandwave,1,mean,102.6,179.6,6.97,39.8,75,1.368,-1.027
Phase One,A New Discovery,Sandwave,2,mean,51.3,89.8,3.48,19.9,75,0.684,-0.513
Phase One,A New Discovery,Sandwave,3,mean,34.2,59.9,2.32,13.3,75,0.456,-0.342
Phase One,A New Discovery,Sandwave,4,mean,25.7,44.9,1.74,9.9,75,0.342,-0.257
Phase One,A New Discovery,Sandwave,1,cheapest,94.6,135.9,6.80,32.1,75,1.261,-0.551
Phase One,A New Discovery,Sandwave,2,cheapest,47.3,68.0,3.40,16.0,75,0.631,-0.275
Phase One,A New Discovery,Sandwave,3,cheapest,31.5,45.3,2.27,10.7,75,0.420,-0.184
Phase One,A New Discovery,Sandwave,4,cheapest,23.7,34.0,1.70,8.0,75,0.315,-0.138
Phase One,A New Discovery,Squiggle,1,mean,81.9,179.6,7.05,33.7,50,1.638,-1.954
Phase One,A New Discovery,Squiggle,2,mean,40.9,89.8,3.53,16.8,50,0.819,-0.977
Phase One,A New Discovery,Squiggle,3,mean,27.3,59.9,2.35,11.2,50,0.546,-0.651
Phase One,A New Discovery,Squiggle,4,mean,20.5,44.9,1.76,8.4,50,0.409,-0.489
Phase One,A New Discovery,Squiggle,1,cheapest,73.5,135.9,6.81,25.0,50,1.471,-1.247
Phase One,A New Discovery,Squiggle,2,cheapest,36.8,68.0,3.41,12.5,50,0.735,-0.624
Phase One,A New Discovery,Squiggle,3,cheapest,24.5,45.3,2.27,8.3,50,0.490,-0.416
Phase One,A New Discovery,Squiggle,4,cheapest,18.4,34.0,1.70,6.3,50,0.368,-0.312
Phase One,A New Discovery,Swoop,1,mean,157.8,179.6,7.40,55.5,175,0.901,-0.125
Phase One,A New Discovery,Swoop,2,mean,78.9,89.8,3.70,27.8,175,0.451,-0.062
Phase One,A New Discovery,Swoop,3,mean,52.6,59.9,2.47,18.5,175,0.300,-0.042
Phase One,A New Discovery,Swoop,4,mean,39.4,44.9,1.85,13.9,175,0.225,-0.031
Phase One,A New Discovery,Swoop,1,cheapest,150.0,135.9,7.17,50.5,175,0.857,0.080
Phase One,A New Discovery,Swoop,2,cheapest,75.0,68.0,3.58,25.3,175,0.428,0.040
Phase One,A New Discovery,Swoop,3,cheapest,50.0,45.3,2.39,16.8,175,0.286,0.027
Phase One,A New Discovery,Swoop,4,cheapest,37.5,34.0,1.79,12.6,175,0.214,0.020
Phase One,A New Discovery,Tumble,1,mean,99.1,179.6,6.72,38.3,50,1.983,-1.609
Phase One,A New Discovery,Tumble,2,mean,49.6,89.8,3.36,19.1,50,0.991,-0.805
Phase One,A New Discovery,Tumble,3,mean,33.0,59.9,2.24,12.8,50,0.661,-0.536
Phase One,A New Discovery,Tumble,4,mean,24.8,44.9,1.68,9.6,50,0.496,-0.402
Phase One,A New Discovery,Tumble,1,cheapest,91.7,135.9,6.58,31.1,50,1.834,-0.884
Phase One,A New Discovery,Tumble,2,cheapest,45.9,68.0,3.29,15.5,50,0.917,-0.442
Phase One,A New Discovery,Tumble,3,cheapest,30.6,45.3,2.19,10.4,50,0.611,-0.295
Phase One,A New Discovery,Tumble,4,cheapest,22.9,34.0,1.65,7.8,50,0.459,-0.221
Phase One,A New Discovery,Zip,1,mean,174.3,179.6,6.62,61.1,100,1.743,-0.053
Phase One,A New Discovery,Zip,2,mean,87.1,89.8,3.31,30.6,100,0.871,-0.027
Phase One,A New Discovery,Zip,3,mean,58.1,59.9,2.21,20.4,100,0.581,-0.018
Phase One,A New Discovery,Zip,4,mean,43.6,44.9,1.66,15.3,100,0.436,-0.013
Phase One,A New Discovery,Zip,1,cheapest,168.9,135.9,6.52,56.8,100,1.689,0.330
Phase One,A New Discovery,Zip,2,cheapest,84.4,68.0,3.26,28.4,100,0.844,0.165
Phase One,A New Discovery,Zip,3,cheapest,56.3,45.3,2.17,18.9,100,0.563,0.110
Phase One,A New Discovery,Zip,4,cheapest,42.2,34.0,1.63,14.2,100,0.422,0.082
New World,Curiosities,Chonky,1,mean,101.5,254.3,6.77,37.2,50,2.029,-3.057
New World,Curiosities,Chonky,2,mean,50.7,127.2,3.38,18.6,50,1.015,-1.528
New World,Curiosities,Chonky,3,mean,33.8,84.8,2.26,12.4,50,0.676,-1.019
New World,Curiosities,Chonky,4,mean,25.4,63.6,1.69,9.3,50,0.507,-0.764
New World,Curiosities,Chonky,1,cheapest,96.8,135.9,6.48,32.8,50,1.937,-0.781
New World,Curiosities,Chonky,2,cheapest,48.4,68.0,3.24,16.4,50,0.968,-0.391
New World,Curiosities,Chonky,3,cheapest,32.3,45.3,2.16,10.9,50,0.646,-0.260
New World,Curiosities,Chonky,4,cheapest,24.2,34.0,1.62,8.2,50,0.484,-0.195
New World,Curiosities,Cruz,1,mean,141.4,254.3,7.17,52.7,50,2.827,-2.259
New World,Curiosities,Cruz,2,mean,70.7,127.2,3.59,26.4,50,1.414,-1.129
New World,Curiosities,Cruz,3,mean,47.1,84.8,2.39,17.6,50,0.942,-0.753
New World,Curiosities,Cruz,4,mean,35.3,63.6,1.79,13.2,50,0.707,-0.565
New World,Curiosities,Cruz,1,cheapest,128.9,135.9,6.73,43.5,50,2.578,-0.140
New World,Curiosities,Cruz,2,cheapest,64.5,68.0,3.37,21.7,50,1.289,-0.070
New World,Curiosities,Cruz,3,cheapest,43.0,45.3,2.24,14.5,50,0.859,-0.047
New World,Curiosities,Cruz,4,cheapest,32.2,34.0,1.68,10.9,50,0.645,-0.035
New World,Curiosities,Howler,1,mean,278.9,254.3,6.81,100.8,125,2.231,0.197
New World,Curiosities,Howler,2,mean,139.5,127.2,3.41,50.4,125,1.116,0.098
New World,Curiosities,Howler,3,mean,93.0,84.8,2.27,33.6,125,0.744,0.066
New World,Curiosities,Howler,4,mean,69.7,63.6,1.70,25.2,125,0.558,0.049
New World,Curiosities,Howler,1,cheapest,262.7,135.9,6.51,88.1,125,2.102,1.015
New World,Curiosities,Howler,2,cheapest,131.4,68.0,3.25,44.0,125,1.051,0.507
New World,Curiosities,Howler,3,cheapest,87.6,45.3,2.17,29.4,125,0.701,0.338
New World,Curiosities,Howler,4,cheapest,65.7,34.0,1.63,22.0,125,0.525,0.254
New World,Curiosities,Sandwave,1,mean,107.9,254.3,7.21,39.6,75,1.439,-1.951
New World,Curiosities,Sandwave,2,mean,54.0,127.2,3.61,19.8,75,0.720,-0.976
New World,Curiosities,Sandwave,3,mean,36.0,84.8,2.40,13.2,75,0.480,-0.650
New World,Curiosities,Sandwave,4,mean,27.0,63.6,1.80,9.9,75,0.360,-0.488
New World,Curiosities,Sandwave,1,cheapest,94.1,135.9,6.76,31.9,75,1.254,-0.558
New World,Curiosities,Sandwave,2,cheapest,47.0,68.0,3.38,15.9,75,0.627,-0.279
New World,Curiosities,Sandwave,3,cheapest,31.4,45.3,2.25,10.6,75,0.418,-0.186
New World,Curiosities,Sandwave,4,cheapest,23.5,34.0,1.69,8.0,75,0.314,-0.139
New World,Curiosities,Squiggle,1,mean,86.2,254.3,7.26,33.5,50,1.723,-3.363
New World,Curiosities,Squiggle,2,mean,43.1,127.2,3.63,16.8,50,0.862,-1.681
New World,Curiosities,Squiggle,3,mean,28.7,84.8,2.42,11.2,50,0.574,-1.121
New World,Curiosities,Squiggle,4,mean,21.5,63.6,1.82,8.4,50,0.431,-0.841
New World,Curiosities,Squiggle,1,cheapest,73.1,135.9,6.77,24.9,50,1.462,-1.256
New World,Curiosities,Squiggle,2,cheapest,36.5,68.0,3.39,12.4,50,0.731,-0.628
New World,Curiosities,Squiggle,3,cheapest,24.4,45.3,2.26,8.3,50,0.487,-0.419
New World,Curiosities,Squiggle,4,cheapest,18.3,34.0,1.69,6.2,50,0.365,-0.314
New World,Curiosities,Swoop,1,mean,165.8,254.3,7.76,62.8,175,0.948,-0.506
New World,Curiosities,Swoop,2,mean,82.9,127.2,3.88,31.4,175,0.474,-0.253
New World,Curiosities,Swoop,3,mean,55.3,84.8,2.59,20.9,175,0.316,-0.169
New World,Curiosities,Swoop,4,mean,41.5,63.6,1.94,15.7,175,0.237,-0.126
New World,Curiosities,Swoop,1,cheapest,148.5,135.9,7.10,50.0,175,0.848,0.072
New World,Curiosities,Swoop,2,cheapest,74.2,68.0,3.55,25.0,175,0.424,0.036
New World,Curiosities,Swoop,3,cheapest,49.5,45.3,2.37,16.7,175,0.283,0.024
New World,Curiosities,Swoop,4,cheapest,37.1,34.0,1.77,12.5,175,0.212,0.018
New World,Curiosities,Tumble,1,mean,103.6,254.3,6.90,38.1,50,2.072,-3.014
New World,Curiosities,Tumble,2,mean,51.8,127.2,3.45,19.1,50,1.036,-1.507
New World,Curiosities,Tumble,3,mean,34.5,84.8,2.30,12.7,50,0.691,-1.005
New World,Curiosities,Tumble,4,mean,25.9,63.6,1.72,9.5,50,0.518,-0.754
New World,Curiosities,Tumble,1,cheapest,91.2,135.9,6.55,30.9,50,1.825,-0.893
New World,Curiosities,Tumble,2,cheapest,45.6,68.0,3.27,15.5,50,0.912,-0.447
New World,Curiosities,Tumble,3,cheapest,30.4,45.3,2.18,10.3,50,0.608,-0.298
New World,Curiosities,Tumble,4,cheapest,22.8,34.0,1.64,7.7,50,0.456,-0.223
New World,Curiosities,Zip,1,mean,179.1,254.3,6.78,63.7,100,1.791,-0.752
New World,Curiosities,Zip,2,mean,89.5,127.2,3.39,31.9,100,0.895,-0.376
New World,Curiosities,Zip,3,mean,59.7,84.8,2.26,21.2,100,0.597,-0.251
New World,Curiosities,Zip,4,mean,44.8,63.6,1.70,15.9,100,0.448,-0.188
New World,Curiosities,Zip,1,cheapest,168.1,135.9,6.49,56.5,100,1.681,0.322
New World,Curiosities,Zip,2,cheapest,84.0,68.0,3.24,28.3,100,0.840,0.161
New World,Curiosities,Zip,3,cheapest,56.0,45.3,2.16,18.8,100,0.560,0.107
New World,Curiosities,Zip,4,cheapest,42.0,34.0,1.62,14.1,100,0.420,0.080
New World,Picking Up,Chonky,1,mean,103.0,338.0,6.85,37.6,50,2.059,-4.702
New World,Picking Up,Chonky,2,mean,51.5,169.0,3.42,18.8,50,1.030,-2.351
New World,Picking Up,Chonky,3,mean,34.3,112.7,2.28,12.5,50,0.686,-1.567
New World,Picking Up,Chonky,4,mean,25.7,84.5,1.71,9.4,50,0.515,-1.175
New World,Picking Up,Chonky,1,cheapest,97.6,169.9,6.54,33.2,50,1.952,-1.445
New World,Picking Up,Chonky,2,cheapest,48.8,84.9,3.27,16.6,50,0.976,-0.723
New World,Picking Up,Chonky,3,cheapest,32.5,56.6,2.18,11.1,50,0.651,-0.482
New World,Picking Up,Chonky,4,cheapest,24.4,42.5,1.64,8.3,50,0.488,-0.361
New World,Picking Up,Cruz,1,mean,150.1,338.0,7.30,60.4,50,3.002,-3.759
New World,Picking Up,Cruz,2,mean,75.0,169.0,3.65,30.2,50,1.501,-1.880
New World,Picking Up,Cruz,3,mean,50.0,112.7,2.43,20.1,50,1.001,-1.253
New World,Picking Up,Cruz,4,mean,37.5,84.5,1.82,15.1,50,0.750,-0.940
New World,Picking Up,Cruz,1,cheapest,131.2,169.9,6.83,44.4,50,2.625,-0.773
New World,Picking Up,Cruz,2,cheapest,65.6,84.9,3.41,22.2,50,1.312,-0.386
New World,Picking Up,Cruz,3,cheapest,43.7,56.6,2.28,14.8,50,0.875,-0.258
New World,Picking Up,Cruz,4,cheapest,32.8,42.5,1.71,11.1,50,0.656,-0.193
New World,Picking Up,Howler,1,mean,289.1,338.0,6.91,108.1,125,2.313,-0.392
New World,Picking Up,Howler,2,mean,144.5,169.0,3.46,54.0,125,1.156,-0.196
New World,Picking Up,Howler,3,mean,96.4,112.7,2.30,36.0,125,0.771,-0.131
New World,Picking Up,Howler,4,mean,72.3,84.5,1.73,27.0,125,0.578,-0.098
New World,Picking Up,Howler,1,cheapest,266.0,169.9,6.57,89.3,125,2.128,0.769
New World,Picking Up,Howler,2,cheapest,133.0,84.9,3.29,44.6,125,1.064,0.384
New World,Picking Up,Howler,3,cheapest,88.7,56.6,2.19,29.8,125,0.709,0.256
New World,Picking Up,Howler,4,cheapest,66.5,42.5,1.64,22.3,125,0.532,0.192
New World,Picking Up,Sandwave,1,mean,127.9,338.0,7.46,63.3,75,1.706,-2.801
New World,Picking Up,Sandwave,2,mean,64.0,169.0,3.73,31.7,75,0.853,-1.401
New World,Picking Up,Sandwave,3,mean,42.6,112.7,2.49,21.1,75,0.569,-0.934
New World,Picking Up,Sandwave,4,mean,32.0,84.5,1.86,15.8,75,0.426,-0.700
New World,Picking Up,Sandwave,1,cheapest,97.8,169.9,6.87,33.2,75,1.304,-0.961
New World,Picking Up,Sandwave,2,cheapest,48.9,84.9,3.44,16.6,75,0.652,-0.481
New World,Picking Up,Sandwave,3,cheapest,32.6,56.6,2.29,11.1,75,0.435,-0.320
New World,Picking Up,Sandwave,4,cheapest,24.4,42.5,1.72,8.3,75,0.326,-0.240
New World,Picking Up,Squiggle,1,mean,107.7,338.0,7.69,58.2,50,2.154,-4.607
New World,Picking Up,Squiggle,2,mean,53.8,169.0,3.85,29.1,50,1.077,-2.303
New World,Picking Up,Squiggle,3,mean,35.9,112.7,2.56,19.4,50,0.718,-1.536
New World,Picking Up,Squiggle,4,mean,26.9,84.5,1.92,14.5,50,0.538,-1.152
New World,Picking Up,Squiggle,1,cheapest,76.5,169.9,6.88,26.1,50,1.529,-1.868
New World,Picking Up,Squiggle,2,cheapest,38.2,84.9,3.44,13.1,50,0.765,-0.934
New World,Picking Up,Squiggle,3,cheapest,25.5,56.6,2.29,8.7,50,0.510,-0.623
New World,Picking Up,Squiggle,4,cheapest,19.1,42.5,1.72,6.5,50,0.382,-0.467
New World,Picking Up,Swoop,1,mean,180.1,338.0,7.94,75.4,175,1.029,-0.902
New World,Picking Up,Swoop,2,mean,90.1,169.0,3.97,37.7,175,0.515,-0.451
New World,Picking Up,Swoop,3,mean,60.0,112.7,2.65,25.1,175,0.343,-0.301
New World,Picking Up,Swoop,4,mean,45.0,84.5,1.99,18.8,175,0.257,-0.226
New World,Picking Up,Swoop,1,cheapest,152.8,169.9,7.24,51.6,175,0.873,-0.098
New World,Picking Up,Swoop,2,cheapest,76.4,84.9,3.62,25.8,175,0.437,-0.049
New World,Picking Up,Swoop,3,cheapest,50.9,56.6,2.41,17.2,175,0.291,-0.033
New World,Picking Up,Swoop,4,cheapest,38.2,42.5,1.81,12.9,175,0.218,-0.024
New World,Picking Up,Tumble,1,mean,121.8,338.0,7.03,59.6,50,2.435,-4.326
New World,Picking Up,Tumble,2,mean,60.9,169.0,3.52,29.8,50,1.218,-2.163
New World,Picking Up,Tumble,3,mean,40.6,112.7,2.34,19.9,50,0.812,-1.442
New World,Picking Up,Tumble,4,mean,30.4,84.5,1.76,14.9,50,0.609,-1.081
New World,Picking Up,Tumble,1,cheapest,94.4,169.9,6.62,32.1,50,1.888,-1.510
New World,Picking Up,Tumble,2,cheapest,47.2,84.9,3.31,16.1,50,0.944,-0.755
New World,Picking Up,Tumble,3,cheapest,31.5,56.6,2.21,10.7,50,0.629,-0.503
New World,Picking Up,Tumble,4,cheapest,23.6,42.5,1.66,8.0,50,0.472,-0.377
New World,Picking Up,Zip,1,mean,191.1,338.0,6.86,76.7,100,1.911,-1.470
New World,Picking Up,Zip,2,mean,95.5,169.0,3.43,38.3,100,0.955,-0.735
New World,Picking Up,Zip,3,mean,63.7,112.7,2.29,25.6,100,0.637,-0.490
New World,Picking Up,Zip,4,mean,47.8,84.5,1.72,19.2,100,0.478,-0.367
New World,Picking Up,Zip,1,cheapest,171.0,169.9,6.55,57.7,100,1.710,0.012
New World,Picking Up,Zip,2,cheapest,85.5,84.9,3.28,28.8,100,0.855,0.006
New World,Picking Up,Zip,3,cheapest,57.0,56.6,2.18,19.2,100,0.570,0.004
New World,Picking Up,Zip,4,cheapest,42.8,42.5,1.64,14.4,100,0.428,0.003
New World,Grand Entrance,Chonky,1,mean,103.8,317.0,6.94,39.7,50,2.076,-4.264
New World,Grand Entrance,Chonky,2,mean,51.9,158.5,3.47,19.9,50,1.038,-2.132
New World,Grand Entrance,Chonky,3,mean,34.6,105.7,2.31,13.2,50,0.692,-1.421
New World,Grand Entrance,Chonky,4,mean,25.9,79.2,1.73,9.9,50,0.519,-1.066
New World,Grand Entrance,Chonky,1,cheapest,95.6,81.5,6.36,32.2,50,1.912,0.282
New World,Grand Entrance,Chonky,2,cheapest,47.8,40.7,3.18,16.1,50,0.956,0.141
New World,Grand Entrance,Chonky,3,cheapest,31.9,27.2,2.12,10.7,50,0.637,0.094
New World,Grand Entrance,Chonky,4,cheapest,23.9,20.4,1.59,8.0,50,0.478,0.071
New World,Grand Entrance,Cruz,1,mean,145.7,317.0,7.43,58.1,50,2.913,-3.426
New World,Grand Entrance,Cruz,2,mean,72.8,158.5,3.72,29.1,50,1.457,-1.713
New World,Grand Entrance,Cruz,3,mean,48.6,105.7,2.48,19.4,50,0.971,-1.142
New World,Grand Entrance,Cruz,4,mean,36.4,79.2,1.86,14.5,50,0.728,-0.856
New World,Grand Entrance,Cruz,1,cheapest,127.6,81.5,6.56,42.9,50,2.552,0.923
New World,Grand Entrance,Cruz,2,cheapest,63.8,40.7,3.28,21.4,50,1.276,0.461
New World,Grand Entrance,Cruz,3,cheapest,42.5,27.2,2.19,14.3,50,0.851,0.308
New World,Grand Entrance,Cruz,4,cheapest,31.9,20.4,1.64,10.7,50,0.638,0.231
New World,Grand Entrance,Howler,1,mean,285.5,317.0,6.99,108.1,125,2.284,-0.252
New World,Grand Entrance,Howler,2,mean,142.8,158.5,3.50,54.0,125,1.142,-0.126
New World,Grand Entrance,Howler,3,mean,95.2,105.7,2.33,36.0,125,0.761,-0.084
New World,Grand Entrance,Howler,4,mean,71.4,79.2,1.75,27.0,125,0.571,-0.063
New World,Grand Entrance,Howler,1,cheapest,259.8,81.5,6.38,86.9,125,2.078,1.426
New World,Grand Entrance,Howler,2,cheapest,129.9,40.7,3.19,43.5,125,1.039,0.713
New World,Grand Entrance,Howler,3,cheapest,86.6,27.2,2.13,29.0,125,0.693,0.475
New World,Grand Entrance,Howler,4,cheapest,64.9,20.4,1.60,21.7,125,0.520,0.357
New World,Grand Entrance,Sandwave,1,mean,110.2,317.0,7.46,43.6,75,1.470,-2.757
New World,Grand Entrance,Sandwave,2,mean,55.1,158.5,3.73,21.8,75,0.735,-1.378
New World,Grand Entrance,Sandwave,3,mean,36.7,105.7,2.49,14.5,75,0.490,-0.919
New World,Grand Entrance,Sandwave,4,mean,27.6,79.2,1.87,10.9,75,0.367,-0.689
New World,Grand Entrance,Sandwave,1,cheapest,94.1,81.5,6.58,31.7,75,1.255,0.169
New World,Grand Entrance,Sandwave,2,cheapest,47.1,40.7,3.29,15.9,75,0.628,0.084
New World,Grand Entrance,Sandwave,3,cheapest,31.4,27.2,2.19,10.6,75,0.418,0.056
New World,Grand Entrance,Sandwave,4,cheapest,23.5,20.4,1.65,7.9,75,0.314,0.042
New World,Grand Entrance,Squiggle,1,mean,86.7,317.0,7.43,33.9,50,1.734,-4.605
New World,Grand Entrance,Squiggle,2,mean,43.4,158.5,3.72,17.0,50,0.867,-2.303
New World,Grand Entrance,Squiggle,3,mean,28.9,105.7,2.48,11.3,50,0.578,-1.535
New World,Grand Entrance,Squiggle,4,mean,21.7,79.2,1.86,8.5,50,0.434,-1.151
New World,Grand Entrance,Squiggle,1,cheapest,75.1,81.5,6.71,25.4,50,1.503,-0.127
New World,Grand Entrance,Squiggle,2,cheapest,37.6,40.7,3.35,12.7,50,0.751,-0.063
New World,Grand Entrance,Squiggle,3,cheapest,25.0,27.2,2.24,8.5,50,0.501,-0.042
New World,Grand Entrance,Squiggle,4,cheapest,18.8,20.4,1.68,6.3,50,0.376,-0.032
New World,Grand Entrance,Swoop,1,mean,173.1,317.0,8.15,70.8,175,0.989,-0.822
New World,Grand Entrance,Swoop,2,mean,86.5,158.5,4.07,35.4,175,0.494,-0.411
New World,Grand Entrance,Swoop,3,mean,57.7,105.7,2.72,23.6,175,0.330,-0.274
New World,Grand Entrance,Swoop,4,mean,43.3,79.2,2.04,17.7,175,0.247,-0.206
New World,Grand Entrance,Swoop,1,cheapest,144.2,81.5,6.84,48.4,175,0.824,0.359
New World,Grand Entrance,Swoop,2,cheapest,72.1,40.7,3.42,24.2,175,0.412,0.179
New World,Grand Entrance,Swoop,3,cheapest,48.1,27.2,2.28,16.1,175,0.275,0.120
New World,Grand Entrance,Swoop,4,cheapest,36.1,20.4,1.71,12.1,175,0.206,0.090
New World,Grand Entrance,Tumble,1,mean,105.1,317.0,7.08,40.9,50,2.102,-4.238
New World,Grand Entrance,Tumble,2,mean,52.5,158.5,3.54,20.4,50,1.051,-2.119
New World,Grand Entrance,Tumble,3,mean,35.0,105.7,2.36,13.6,50,0.701,-1.413
New World,Grand Entrance,Tumble,4,mean,26.3,79.2,1.77,10.2,50,0.525,-1.059
New World,Grand Entrance,Tumble,1,cheapest,92.1,81.5,6.44,31.0,50,1.842,0.212
New World,Grand Entrance,Tumble,2,cheapest,46.0,40.7,3.22,15.5,50,0.921,0.106
New World,Grand Entrance,Tumble,3,cheapest,30.7,27.2,2.15,10.3,50,0.614,0.071
New World,Grand Entrance,Tumble,4,cheapest,23.0,20.4,1.61,7.8,50,0.460,0.053
New World,Grand Entrance,Zip,1,mean,182.8,317.0,6.96,68.6,100,1.828,-1.341
New World,Grand Entrance,Zip,2,mean,91.4,158.5,3.48,34.3,100,0.914,-0.671
New World,Grand Entrance,Zip,3,mean,60.9,105.7,2.32,22.9,100,0.609,-0.447
New World,Grand Entrance,Zip,4,mean,45.7,79.2,1.74,17.1,100,0.457,-0.335
New World,Grand Entrance,Zip,1,cheapest,166.0,81.5,6.37,55.7,100,1.660,0.845
New World,Grand Entrance,Zip,2,cheapest,83.0,40.7,3.19,27.8,100,0.830,0.422
New World,Grand Entrance,Zip,3,cheapest,55.3,27.2,2.12,18.6,100,0.553,0.282
New World,Grand Entrance,Zip,4,cheapest,41.5,20.4,1.59,13.9,100,0.415,0.211
New World,The View,Chonky,1,mean,136.3,406.6,9.10,37.4,50,2.727,-5.405
New World,The View,Chonky,2,mean,68.2,203.3,4.55,18.7,50,1.363,-2.702
New World,The View,Chonky,3,mean,45.4,135.5,3.03,12.5,50,0.909,-1.802
New World,The View,Chonky,4,mean,34.1,101.6,2.28,9.4,50,0.682,-1.351
New World,The View,Chonky,1,cheapest,128.9,163.0,8.56,32.6,50,2.579,-0.681
New World,The View,Chonky,2,cheapest,64.5,81.5,4.28,16.3,50,1.289,-0.340
New World,The View,Chonky,3,cheapest,43.0,54.3,2.85,10.9,50,0.860,-0.227
New World,The View,Chonky,4,cheapest,32.2,40.7,2.14,8.2,50,0.645,-0.170
New World,The View,Cruz,1,mean,191.4,406.6,9.69,54.4,50,3.827,-4.304
New World,The View,Cruz,2,mean,95.7,203.3,4.84,27.2,50,1.914,-2.152
New World,The View,Cruz,3,mean,63.8,135.5,3.23,18.1,50,1.276,-1.435
New World,The View,Cruz,4,mean,47.8,101.6,2.42,13.6,50,0.957,-1.076
New World,The View,Cruz,1,cheapest,175.5,163.0,8.85,44.3,50,3.511,0.252
New World,The View,Cruz,2,cheapest,87.8,81.5,4.43,22.1,50,1.755,0.126
New World,The View,Cruz,3,cheapest,58.5,54.3,2.95,14.8,50,1.170,0.084
New World,The View,Cruz,4,cheapest,43.9,40.7,2.21,11.1,50,0.878,0.063
New World,The View,Howler,1,mean,376.2,406.6,9.18,102.6,125,3.010,-0.243
New World,The View,Howler,2,mean,188.1,203.3,4.59,51.3,125,1.505,-0.121
New World,The View,Howler,3,mean,125.4,135.5,3.06,34.2,125,1.003,-0.081
New World,The View,Howler,4,mean,94.1,101.6,2.29,25.6,125,0.752,-0.061
New World,The View,Howler,1,cheapest,352.9,163.0,8.59,88.6,125,2.823,1.519
New World,The View,Howler,2,cheapest,176.4,81.5,4.30,44.3,125,1.411,0.760
New World,The View,Howler,3,cheapest,117.6,54.3,2.86,29.5,125,0.941,0.506
New World,The View,Howler,4,cheapest,88.2,40.7,2.15,22.1,125,0.706,0.380
New World,The View,Sandwave,1,mean,151.5,406.6,9.81,48.3,75,2.020,-3.401
New World,The View,Sandwave,2,mean,75.8,203.3,4.90,24.2,75,1.010,-1.700
New World,The View,Sandwave,3,mean,50.5,135.5,3.27,16.1,75,0.673,-1.134
New World,The View,Sandwave,4,mean,37.9,101.6,2.45,12.1,75,0.505,-0.850
New World,The View,Sandwave,1,cheapest,135.7,163.0,8.94,34.3,75,1.810,-0.363
New World,The View,Sandwave,2,cheapest,67.9,81.5,4.47,17.1,75,0.905,-0.182
New World,The View,Sandwave,3,cheapest,45.2,54.3,2.98,11.4,75,0.603,-0.121
New World,The View,Sandwave,4,cheapest,33.9,40.7,2.23,8.6,75,0.452,-0.091
New World,The View,Squiggle,1,mean,121.6,406.6,9.85,39.9,50,2.431,-5.701
New World,The View,Squiggle,2,mean,60.8,203.3,4.93,20.0,50,1.216,-2.850
New World,The View,Squiggle,3,mean,40.5,135.5,3.28,13.3,50,0.810,-1.900
New World,The View,Squiggle,4,mean,30.4,101.6,2.46,10.0,50,0.608,-1.425
New World,The View,Squiggle,1,cheapest,110.8,163.0,9.18,28.1,50,2.216,-1.043
New World,The View,Squiggle,2,cheapest,55.4,81.5,4.59,14.0,50,1.108,-0.521
New World,The View,Squiggle,3,cheapest,36.9,54.3,3.06,9.4,50,0.739,-0.348
New World,The View,Squiggle,4,cheapest,27.7,40.7,2.29,7.0,50,0.554,-0.261
New World,The View,Swoop,1,mean,229.0,406.6,10.53,68.8,175,1.308,-1.015
New World,The View,Swoop,2,mean,114.5,203.3,5.26,34.4,175,0.654,-0.507
New World,The View,Swoop,3,mean,76.3,135.5,3.51,22.9,175,0.436,-0.338
New World,The View,Swoop,4,mean,57.2,101.6,2.63,17.2,175,0.327,-0.254
New World,The View,Swoop,1,cheapest,200.7,163.0,9.28,50.5,175,1.147,0.215
New World,The View,Swoop,2,cheapest,100.3,81.5,4.64,25.3,175,0.573,0.108
New World,The View,Swoop,3,cheapest,66.9,54.3,3.09,16.8,175,0.382,0.072
New World,The View,Swoop,4,cheapest,50.2,40.7,2.32,12.6,175,0.287,0.054
New World,The View,Tumble,1,mean,144.3,406.6,9.28,45.1,50,2.886,-5.246
New World,The View,Tumble,2,mean,72.2,203.3,4.64,22.5,50,1.443,-2.623
New World,The View,Tumble,3,mean,48.1,135.5,3.09,15.0,50,0.962,-1.749
New World,The View,Tumble,4,mean,36.1,101.6,2.32,11.3,50,0.722,-1.311
New World,The View,Tumble,1,cheapest,132.0,163.0,8.69,33.4,50,2.640,-0.619
New World,The View,Tumble,2,cheapest,66.0,81.5,4.35,16.7,50,1.320,-0.310
New World,The View,Tumble,3,cheapest,44.0,54.3,2.90,11.1,50,0.880,-0.206
New World,The View,Tumble,4,cheapest,33.0,40.7,2.17,8.3,50,0.660,-0.155
New World,The View,Zip,1,mean,244.9,406.6,9.12,70.0,100,2.449,-1.617
New World,The View,Zip,2,mean,122.5,203.3,4.56,35.0,100,1.225,-0.808
New World,The View,Zip,3,mean,81.6,135.5,3.04,23.3,100,0.816,-0.539
New World,The View,Zip,4,mean,61.2,101.6,2.28,17.5,100,0.612,-0.404
New World,The View,Zip,1,cheapest,227.9,163.0,8.57,57.3,100,2.279,0.649
New World,The View,Zip,2,cheapest,113.9,81.5,4.28,28.7,100,1.139,0.325
New World,The View,Zip,3,cheapest,76.0,54.3,2.86,19.1,100,0.760,0.216
New World,The View,Zip,4,cheapest,57.0,40.7,2.14,14.3,100,0.570,0.162
New World,Reminisce,Chonky,1,mean,104.1,354.7,6.96,37.5,50,2.082,-5.013
New World,Reminisce,Chonky,2,mean,52.1,177.4,3.48,18.7,50,1.041,-2.506
New World,Reminisce,Chonky,3,mean,34.7,118.2,2.32,12.5,50,0.694,-1.671
New World,Reminisce,Chonky,4,mean,26.0,88.7,1.74,9.4,50,0.521,-1.253
New World,Reminisce,Chonky,1,cheapest,96.5,122.2,6.43,32.6,50,1.929,-0.515
New World,Reminisce,Chonky,2,cheapest,48.2,61.1,3.21,16.3,50,0.965,-0.258
New World,Reminisce,Chonky,3,cheapest,32.2,40.7,2.14,10.9,50,0.643,-0.172
New World,Reminisce,Chonky,4,cheapest,24.1,30.6,1.61,8.2,50,0.482,-0.129
New World,Reminisce,Cruz,1,mean,147.9,354.7,7.46,54.4,50,2.959,-4.136
New World,Reminisce,Cruz,2,mean,74.0,177.4,3.73,27.2,50,1.479,-2.068
New World,Reminisce,Cruz,3,mean,49.3,118.2,2.49,18.1,50,0.986,-1.379
New World,Reminisce,Cruz,4,mean,37.0,88.7,1.87,13.6,50,0.740,-1.034
New World,Reminisce,Cruz,1,cheapest,131.5,122.2,6.65,44.3,50,2.631,0.186
New World,Reminisce,Cruz,2,cheapest,65.8,61.1,3.33,22.2,50,1.315,0.093
New World,Reminisce,Cruz,3,cheapest,43.8,40.7,2.22,14.8,50,0.877,0.062
New World,Reminisce,Cruz,4,cheapest,32.9,30.6,1.66,11.1,50,0.658,0.047
New World,Reminisce,Howler,1,mean,288.3,354.7,7.02,102.7,125,2.306,-0.532
New World,Reminisce,Howler,2,mean,144.1,177.4,3.51,51.3,125,1.153,-0.266
New World,Reminisce,Howler,3,mean,96.1,118.2,2.34,34.2,125,0.769,-0.177
New World,Reminisce,Howler,4,mean,72.1,88.7,1.75,25.7,125,0.577,-0.133
New World,Reminisce,Howler,1,cheapest,264.6,122.2,6.45,88.7,125,2.117,1.139
New World,Reminisce,Howler,2,cheapest,132.3,61.1,3.23,44.3,125,1.058,0.570
New World,Reminisce,Howler,3,cheapest,88.2,40.7,2.15,29.6,125,0.706,0.380
New World,Reminisce,Howler,4,cheapest,66.1,30.6,1.61,22.2,125,0.529,0.285
New World,Reminisce,Sandwave,1,mean,117.7,354.7,7.55,48.4,75,1.569,-3.160
New World,Reminisce,Sandwave,2,mean,58.9,177.4,3.78,24.2,75,0.785,-1.580
New World,Reminisce,Sandwave,3,mean,39.2,118.2,2.52,16.1,75,0.523,-1.053
New World,Reminisce,Sandwave,4,mean,29.4,88.7,1.89,12.1,75,0.392,-0.790
New World,Reminisce,Sandwave,1,cheapest,101.6,122.2,6.71,34.3,75,1.354,-0.275
New World,Reminisce,Sandwave,2,cheapest,50.8,61.1,3.36,17.2,75,0.677,-0.138
New World,Reminisce,Sandwave,3,cheapest,33.9,40.7,2.24,11.4,75,0.451,-0.092
New World,Reminisce,Sandwave,4,cheapest,25.4,30.6,1.68,8.6,75,0.339,-0.069
New World,Reminisce,Squiggle,1,mean,94.4,354.7,7.57,40.0,50,1.888,-5.207
New World,Reminisce,Squiggle,2,mean,47.2,177.4,3.79,20.0,50,0.944,-2.603
New World,Reminisce,Squiggle,3,mean,31.5,118.2,2.52,13.3,50,0.629,-1.736
New World,Reminisce,Squiggle,4,mean,23.6,88.7,1.89,10.0,50,0.472,-1.302
New World,Reminisce,Squiggle,1,cheapest,82.9,122.2,6.90,28.1,50,1.657,-0.787
New World,Reminisce,Squiggle,2,cheapest,41.4,61.1,3.45,14.1,50,0.829,-0.394
New World,Reminisce,Squiggle,3,cheapest,27.6,40.7,2.30,9.4,50,0.552,-0.262
New World,Reminisce,Squiggle,4,cheapest,20.7,30.6,1.72,7.0,50,0.414,-0.197
New World,Reminisce,Swoop,1,mean,178.4,354.7,8.20,68.9,175,1.020,-1.007
New World,Reminisce,Swoop,2,mean,89.2,177.4,4.10,34.4,175,0.510,-0.504
New World,Reminisce,Swoop,3,mean,59.5,118.2,2.73,23.0,175,0.340,-0.336
New World,Reminisce,Swoop,4,mean,44.6,88.7,2.05,17.2,175,0.255,-0.252
New World,Reminisce,Swoop,1,cheapest,150.5,122.2,6.98,50.7,175,0.860,0.162
New World,Reminisce,Swoop,2,cheapest,75.2,61.1,3.49,25.3,175,0.430,0.081
New World,Reminisce,Swoop,3,cheapest,50.2,40.7,2.33,16.9,175,0.287,0.054
New World,Reminisce,Swoop,4,cheapest,37.6,30.6,1.74,12.7,175,0.215,0.040
New World,Reminisce,Tumble,1,mean,111.6,354.7,7.11,45.1,50,2.233,-4.862
New World,Reminisce,Tumble,2,mean,55.8,177.4,3.56,22.6,50,1.116,-2.431
New World,Reminisce,Tumble,3,mean,37.2,118.2,2.37,15.0,50,0.744,-1.621
New World,Reminisce,Tumble,4,mean,27.9,88.7,1.78,11.3,50,0.558,-1.216
New World,Reminisce,Tumble,1,cheapest,98.7,122.2,6.53,33.4,50,1.975,-0.469
New World,Reminisce,Tumble,2,cheapest,49.4,61.1,3.26,16.7,50,0.987,-0.235
New World,Reminisce,Tumble,3,cheapest,32.9,40.7,2.18,11.1,50,0.658,-0.156
New World,Reminisce,Tumble,4,cheapest,24.7,30.6,1.63,8.4,50,0.494,-0.117
New World,Reminisce,Zip,1,mean,187.6,354.7,6.98,70.0,100,1.876,-1.671
New World,Reminisce,Zip,2,mean,93.8,177.4,3.49,35.0,100,0.938,-0.836
New World,Reminisce,Zip,3,mean,62.5,118.2,2.33,23.3,100,0.625,-0.557
New World,Reminisce,Zip,4,mean,46.9,88.7,1.74,17.5,100,0.469,-0.418
New World,Reminisce,Zip,1,cheapest,170.8,122.2,6.43,57.4,100,1.708,0.485
New World,Reminisce,Zip,2,cheapest,85.4,61.1,3.22,28.7,100,0.854,0.243
New World,Reminisce,Zip,3,cheapest,56.9,40.7,2.14,19.1,100,0.569,0.162
New World,Reminisce,Zip,4,cheapest,42.7,30.6,1.61,14.4,100,0.427,0.121
Somnambulist Station,Switchyard,Chonky,1,mean,161.2,167.0,10.74,33.3,50,3.224,-0.116
Somnambulist Station,Switchyard,Chonky,2,mean,80.6,83.5,5.37,16.7,50,1.612,-0.058
Somnambulist Station,Switchyard,Chonky,3,mean,53.7,55.7,3.58,11.1,50,1.075,-0.039
Somnambulist Station,Switchyard,Chonky,4,mean,40.3,41.8,2.69,8.3,50,0.806,-0.029
Somnambulist Station,Switchyard,Chonky,1,cheapest,159.3,91.5,10.64,32.0,50,3.186,1.356
Somnambulist Station,Switchyard,Chonky,2,cheapest,79.7,45.8,5.32,16.0,50,1.593,0.678
Somnambulist Station,Switchyard,Chonky,3,cheapest,53.1,30.5,3.55,10.7,50,1.062,0.452
Somnambulist Station,Switchyard,Chonky,4,cheapest,39.8,22.9,2.66,8.0,50,0.797,0.339
Somnambulist Station,Switchyard,Cruz,1,mean,212.9,167.0,11.14,46.8,50,4.258,0.918
Somnambulist Station,Switchyard,Cruz,2,mean,106.5,83.5,5.57,23.4,50,2.129,0.459
Somnambulist Station,Switchyard,Cruz,3,mean,71.0,55.7,3.71,15.6,50,1.419,0.306
Somnambulist Station,Switchyard,Cruz,4,mean,53.2,41.8,2.78,11.7,50,1.065,0.229
Somnambulist Station,Switchyard,Cruz,1,cheapest,206.4,91.5,10.98,41.5,50,4.128,2.298
Somnambulist Station,Switchyard,Cruz,2,cheapest,103.2,45.8,5.49,20.7,50,2.064,1.149
Somnambulist Station,Switchyard,Cruz,3,cheapest,68.8,30.5,3.66,13.8,50,1.376,0.766
Somnambulist Station,Switchyard,Cruz,4,cheapest,51.6,22.9,2.75,10.4,50,1.032,0.574
Somnambulist Station,Switchyard,Howler,1,mean,434.7,167.0,10.77,91.7,125,3.478,2.142
Somnambulist Station,Switchyard,Howler,2,mean,217.4,83.5,5.39,45.8,125,1.739,1.071
Somnambulist Station,Switchyard,Howler,3,mean,144.9,55.7,3.59,30.6,125,1.159,0.714
Somnambulist Station,Switchyard,Howler,4,mean,108.7,41.8,2.69,22.9,125,0.869,0.535
Somnambulist Station,Switchyard,Howler,1,cheapest,426.6,91.5,10.66,85.5,125,3.413,2.681
Somnambulist Station,Switchyard,Howler,2,cheapest,213.3,45.8,5.33,42.7,125,1.706,1.340
Somnambulist Station,Switchyard,Howler,3,cheapest,142.2,30.5,3.55,28.5,125,1.138,0.894
Somnambulist Station,Switchyard,Howler,4,cheapest,106.6,22.9,2.66,21.4,125,0.853,0.670
Somnambulist Station,Switchyard,Sandwave,1,mean,149.0,167.0,11.09,39.4,75,1.986,-0.241
Somnambulist Station,Switchyard,Sandwave,2,mean,74.5,83.5,5.54,19.7,75,0.993,-0.120
Somnambulist Station,Switchyard,Sandwave,3,mean,49.7,55.7,3.70,13.1,75,0.662,-0.080
Somnambulist Station,Switchyard,Sandwave,4,mean,37.2,41.8,2.77,9.8,75,0.497,-0.060
Somnambulist Station,Switchyard,Sandwave,1,cheapest,136.9,91.5,10.86,27.6,75,1.826,0.606
Somnambulist Station,Switchyard,Sandwave,2,cheapest,68.5,45.8,5.43,13.8,75,0.913,0.303
Somnambulist Station,Switchyard,Sandwave,3,cheapest,45.6,30.5,3.62,9.2,75,0.609,0.202
Somnambulist Station,Switchyard,Sandwave,4,cheapest,34.2,22.9,2.72,6.9,75,0.456,0.151
Somnambulist Station,Switchyard,Squiggle,1,mean,115.1,167.0,11.15,33.4,50,2.303,-1.038
Somnambulist Station,Switchyard,Squiggle,2,mean,57.6,83.5,5.58,16.7,50,1.151,-0.519
Somnambulist Station,Switchyard,Squiggle,3,mean,38.4,55.7,3.72,11.1,50,0.768,-0.346
Somnambulist Station,Switchyard,Squiggle,4,mean,28.8,41.8,2.79,8.3,50,0.576,-0.260
Somnambulist Station,Switchyard,Squiggle,1,cheapest,103.2,91.5,10.88,20.8,50,2.064,0.234
Somnambulist Station,Switchyard,Squiggle,2,cheapest,51.6,45.8,5.44,10.4,50,1.032,0.117
Somnambulist Station,Switchyard,Squiggle,3,cheapest,34.4,30.5,3.63,6.9,50,0.688,0.078
Somnambulist Station,Switchyard,Squiggle,4,cheapest,25.8,22.9,2.72,5.2,50,0.516,0.059
Somnambulist Station,Switchyard,Swoop,1,mean,240.7,167.0,11.70,54.5,175,1.375,0.421
Somnambulist Station,Switchyard,Swoop,2,mean,120.3,83.5,5.85,27.3,175,0.688,0.210
Somnambulist Station,Switchyard,Swoop,3,mean,80.2,55.7,3.90,18.2,175,0.458,0.140
Somnambulist Station,Switchyard,Swoop,4,mean,60.2,41.8,2.93,13.6,175,0.344,0.105
Somnambulist Station,Switchyard,Swoop,1,cheapest,230.3,91.5,11.47,46.2,175,1.316,0.793
Somnambulist Station,Switchyard,Swoop,2,cheapest,115.1,45.8,5.74,23.1,175,0.658,0.396
Somnambulist Station,Switchyard,Swoop,3,cheapest,76.8,30.5,3.82,15.4,175,0.439,0.264
Somnambulist Station,Switchyard,Swoop,4,cheapest,57.6,22.9,2.87,11.6,175,0.329,0.198
Somnambulist Station,Switchyard,Tumble,1,mean,145.9,167.0,10.87,38.0,50,2.917,-0.423
Somnambulist Station,Switchyard,Tumble,2,mean,72.9,83.5,5.43,19.0,50,1.459,-0.212
Somnambulist Station,Switchyard,Tumble,3,mean,48.6,55.7,3.62,12.7,50,0.972,-0.141
Somnambulist Station,Switchyard,Tumble,4,mean,36.5,41.8,2.72,9.5,50,0.729,-0.106
Somnambulist Station,Switchyard,Tumble,1,cheapest,135.3,91.5,10.74,27.2,50,2.706,0.876
Somnambulist Station,Switchyard,Tumble,2,cheapest,67.6,45.8,5.37,13.6,50,1.353,0.438
Somnambulist Station,Switchyard,Tumble,3,cheapest,45.1,30.5,3.58,9.1,50,0.902,0.292
Somnambulist Station,Switchyard,Tumble,4,cheapest,33.8,22.9,2.68,6.8,50,0.676,0.219
Somnambulist Station,Switchyard,Zip,1,mean,274.6,167.0,10.76,60.6,100,2.746,1.075
Somnambulist Station,Switchyard,Zip,2,mean,137.3,83.5,5.38,30.3,100,1.373,0.538
Somnambulist Station,Switchyard,Zip,3,mean,91.5,55.7,3.59,20.2,100,0.915,0.358
Somnambulist Station,Switchyard,Zip,4,mean,68.6,41.8,2.69,15.1,100,0.686,0.269
Somnambulist Station,Switchyard,Zip,1,cheapest,266.6,91.5,10.65,53.5,100,2.666,1.751
Somnambulist Station,Switchyard,Zip,2,cheapest,133.3,45.8,5.33,26.8,100,1.333,0.876
Somnambulist Station,Switchyard,Zip,3,cheapest,88.9,30.5,3.55,17.8,100,0.889,0.584
Somnambulist Station,Switchyard,Zip,4,cheapest,66.7,22.9,2.66,13.4,100,0.667,0.438
Somnambulist Station,Last Light Boogie,Chonky,1,mean,195.6,300.5,13.05,34.5,50,3.913,-2.097
Somnambulist Station,Last Light Boogie,Chonky,2,mean,97.8,150.2,6.52,17.2,50,1.956,-1.048
Somnambulist Station,Last Light Boogie,Chonky,3,mean,65.2,100.2,4.35,11.5,50,1.304,-0.699
Somnambulist Station,Last Light Boogie,Chonky,4,mean,48.9,75.1,3.26,8.6,50,0.978,-0.524
Somnambulist Station,Last Light Boogie,Chonky,1,cheapest,192.1,161.1,12.84,32.6,50,3.842,0.620
Somnambulist Station,Last Light Boogie,Chonky,2,cheapest,96.1,80.6,6.42,16.3,50,1.921,0.310
Somnambulist Station,Last Light Boogie,Chonky,3,cheapest,64.0,53.7,4.28,10.9,50,1.281,0.207
Somnambulist Station,Last Light Boogie,Chonky,4,cheapest,48.0,40.3,3.21,8.1,50,0.961,0.155
Somnambulist Station,Last Light Boogie,Cruz,1,mean,264.3,300.5,13.60,48.4,50,5.287,-0.723
Somnambulist Station,Last Light Boogie,Cruz,2,mean,132.2,150.2,6.80,24.2,50,2.643,-0.362
Somnambulist Station,Last Light Boogie,Cruz,3,mean,88.1,100.2,4.53,16.1,50,1.762,-0.241
Somnambulist Station,Last Light Boogie,Cruz,4,mean,66.1,75.1,3.40,12.1,50,1.322,-0.181
Somnambulist Station,Last Light Boogie,Cruz,1,cheapest,250.9,161.1,13.28,43.0,50,5.019,1.797
Somnambulist Station,Last Light Boogie,Cruz,2,cheapest,125.5,80.6,6.64,21.5,50,2.509,0.898
Somnambulist Station,Last Light Boogie,Cruz,3,cheapest,83.6,53.7,4.43,14.3,50,1.673,0.599
Somnambulist Station,Last Light Boogie,Cruz,4,cheapest,62.7,40.3,3.32,10.7,50,1.255,0.449
Somnambulist Station,Last Light Boogie,Howler,1,mean,532.9,300.5,13.10,93.5,125,4.263,1.859
Somnambulist Station,Last Light Boogie,Howler,2,mean,266.4,150.2,6.55,46.7,125,2.132,0.930
Somnambulist Station,Last Light Boogie,Howler,3,mean,177.6,100.2,4.37,31.2,125,1.421,0.620
Somnambulist Station,Last Light Boogie,Howler,4,mean,133.2,75.1,3.28,23.4,125,1.066,0.465
Somnambulist Station,Last Light Boogie,Howler,1,cheapest,516.3,161.1,12.87,87.4,125,4.131,2.842
Somnambulist Station,Last Light Boogie,Howler,2,cheapest,258.2,80.6,6.43,43.7,125,2.065,1.421
Somnambulist Station,Last Light Boogie,Howler,3,cheapest,172.1,53.7,4.29,29.1,125,1.377,0.947
Somnambulist Station,Last Light Boogie,Howler,4,cheapest,129.1,40.3,3.22,21.9,125,1.033,0.710
Somnambulist Station,Last Light Boogie,Sandwave,1,mean,193.6,300.5,13.62,42.0,75,2.581,-1.426
Somnambulist Station,Last Light Boogie,Sandwave,2,mean,96.8,150.2,6.81,21.0,75,1.290,-0.713
Somnambulist Station,Last Light Boogie,Sandwave,3,mean,64.5,100.2,4.54,14.0,75,0.860,-0.475
Somnambulist Station,Last Light Boogie,Sandwave,4,mean,48.4,75.1,3.41,10.5,75,0.645,-0.356
Somnambulist Station,Last Light Boogie,Sandwave,1,cheapest,169.2,161.1,13.18,30.0,75,2.256,0.108
Somnambulist Station,Last Light Boogie,Sandwave,2,cheapest,84.6,80.6,6.59,15.0,75,1.128,0.054
Somnambulist Station,Last Light Boogie,Sandwave,3,cheapest,56.4,53.7,4.39,10.0,75,0.752,0.036
Somnambulist Station,Last Light Boogie,Sandwave,4,cheapest,42.3,40.3,3.30,7.5,75,0.564,0.027
Somnambulist Station,Last Light Boogie,Squiggle,1,mean,152.7,300.5,13.75,36.1,50,3.053,-2.957
Somnambulist Station,Last Light Boogie,Squiggle,2,mean,76.3,150.2,6.87,18.1,50,1.527,-1.478
Somnambulist Station,Last Light Boogie,Squiggle,3,mean,50.9,100.2,4.58,12.0,50,1.018,-0.986
Somnambulist Station,Last Light Boogie,Squiggle,4,mean,38.2,75.1,3.44,9.0,50,0.763,-0.739
Somnambulist Station,Last Light Boogie,Squiggle,1,cheapest,127.7,161.1,13.15,22.8,50,2.553,-0.669
Somnambulist Station,Last Light Boogie,Squiggle,2,cheapest,63.8,80.6,6.58,11.4,50,1.277,-0.334
Somnambulist Station,Last Light Boogie,Squiggle,3,cheapest,42.6,53.7,4.38,7.6,50,0.851,-0.223
Somnambulist Station,Last Light Boogie,Squiggle,4,cheapest,31.9,40.3,3.29,5.7,50,0.638,-0.167
Somnambulist Station,Last Light Boogie,Swoop,1,mean,301.8,300.5,14.40,56.8,175,1.724,0.007
Somnambulist Station,Last Light Boogie,Swoop,2,mean,150.9,150.2,7.20,28.4,175,0.862,0.004
Somnambulist Station,Last Light Boogie,Swoop,3,mean,100.6,100.2,4.80,18.9,175,0.575,0.002
Somnambulist Station,Last Light Boogie,Swoop,4,mean,75.4,75.1,3.60,14.2,175,0.431,0.002
Somnambulist Station,Last Light Boogie,Swoop,1,cheapest,280.9,161.1,13.92,48.2,175,1.605,0.684
Somnambulist Station,Last Light Boogie,Swoop,2,cheapest,140.4,80.6,6.96,24.1,175,0.803,0.342
Somnambulist Station,Last Light Boogie,Swoop,3,cheapest,93.6,53.7,4.64,16.1,175,0.535,0.228
Somnambulist Station,Last Light Boogie,Swoop,4,cheapest,70.2,40.3,3.48,12.0,175,0.401,0.171
Somnambulist Station,Last Light Boogie,Tumble,1,mean,188.1,300.5,13.24,40.4,50,3.762,-2.248
Somnambulist Station,Last Light Boogie,Tumble,2,mean,94.1,150.2,6.62,20.2,50,1.881,-1.124
Somnambulist Station,Last Light Boogie,Tumble,3,mean,62.7,100.2,4.41,13.5,50,1.254,-0.749
Somnambulist Station,Last Light Boogie,Tumble,4,mean,47.0,75.1,3.31,10.1,50,0.941,-0.562
Somnambulist Station,Last Light Boogie,Tumble,1,cheapest,166.2,161.1,12.96,29.2,50,3.324,0.102
Somnambulist Station,Last Light Boogie,Tumble,2,cheapest,83.1,80.6,6.48,14.6,50,1.662,0.051
Somnambulist Station,Last Light Boogie,Tumble,3,cheapest,55.4,53.7,4.32,9.7,50,1.108,0.034
Somnambulist Station,Last Light Boogie,Tumble,4,cheapest,41.6,40.3,3.24,7.3,50,0.831,0.026
Somnambulist Station,Last Light Boogie,Zip,1,mean,338.9,300.5,13.07,62.4,100,3.389,0.384
Somnambulist Station,Last Light Boogie,Zip,2,mean,169.5,150.2,6.53,31.2,100,1.695,0.192
Somnambulist Station,Last Light Boogie,Zip,3,mean,113.0,100.2,4.36,20.8,100,1.130,0.128
Somnambulist Station,Last Light Boogie,Zip,4,mean,84.7,75.1,3.27,15.6,100,0.847,0.096
Somnambulist Station,Last Light Boogie,Zip,1,cheapest,322.9,161.1,12.86,54.9,100,3.229,1.618
Somnambulist Station,Last Light Boogie,Zip,2,cheapest,161.5,80.6,6.43,27.5,100,1.615,0.809
Somnambulist Station,Last Light Boogie,Zip,3,cheapest,107.6,53.7,4.29,18.3,100,1.076,0.539
Somnambulist Station,Last Light Boogie,Zip,4,cheapest,80.7,40.3,3.21,13.7,100,0.807,0.405
Somnambulist Station,Platform Zero Remix,Chonky,1,mean,191.1,224.2,12.79,36.1,50,3.822,-0.663
Somnambulist Station,Platform Zero Remix,Chonky,2,mean,95.6,112.1,6.39,18.1,50,1.911,-0.331
Somnambulist Station,Platform Zero Remix,Chonky,3,mean,63.7,74.7,4.26,12.0,50,1.274,-0.221
Somnambulist Station,Platform Zero Remix,Chonky,4,mean,47.8,56.1,3.20,9.0,50,0.956,-0.166
Somnambulist Station,Platform Zero Remix,Chonky,1,cheapest,188.1,110.2,12.57,31.9,50,3.761,1.558
Somnambulist Station,Platform Zero Remix,Chonky,2,cheapest,94.0,55.1,6.29,15.9,50,1.881,0.779
Somnambulist Station,Platform Zero Remix,Chonky,3,cheapest,62.7,36.7,4.19,10.6,50,1.254,0.519
Somnambulist Station,Platform Zero Remix,Chonky,4,cheapest,47.0,27.5,3.14,8.0,50,0.940,0.390
Somnambulist Station,Platform Zero Remix,Cruz,1,mean,252.7,224.2,13.21,50.4,50,5.054,0.569
Somnambulist Station,Platform Zero Remix,Cruz,2,mean,126.3,112.1,6.60,25.2,50,2.527,0.284
Somnambulist Station,Platform Zero Remix,Cruz,3,mean,84.2,74.7,4.40,16.8,50,1.685,0.190
Somnambulist Station,Platform Zero Remix,Cruz,4,mean,63.2,56.1,3.30,12.6,50,1.263,0.142
Somnambulist Station,Platform Zero Remix,Cruz,1,cheapest,242.5,110.2,12.87,41.5,50,4.851,2.648
Somnambulist Station,Platform Zero Remix,Cruz,2,cheapest,121.3,55.1,6.44,20.7,50,2.425,1.324
Somnambulist Station,Platform Zero Remix,Cruz,3,cheapest,80.8,36.7,4.29,13.8,50,1.617,0.883
Somnambulist Station,Platform Zero Remix,Cruz,4,cheapest,60.6,27.5,3.22,10.4,50,1.213,0.662
Somnambulist Station,Platform Zero Remix,Howler,1,mean,517.9,224.2,12.83,97.8,125,4.143,2.349
Somnambulist Station,Platform Zero Remix,Howler,2,mean,258.9,112.1,6.41,48.9,125,2.071,1.175
Somnambulist Station,Platform Zero Remix,Howler,3,mean,172.6,74.7,4.28,32.6,125,1.381,0.783
Somnambulist Station,Platform Zero Remix,Howler,4,mean,129.5,56.1,3.21,24.4,125,1.036,0.587
Somnambulist Station,Platform Zero Remix,Howler,1,cheapest,504.6,110.2,12.59,85.4,125,4.037,3.155
Somnambulist Station,Platform Zero Remix,Howler,2,cheapest,252.3,55.1,6.30,42.7,125,2.018,1.578
Somnambulist Station,Platform Zero Remix,Howler,3,cheapest,168.2,36.7,4.20,28.5,125,1.346,1.052
Somnambulist Station,Platform Zero Remix,Howler,4,cheapest,126.1,27.5,3.15,21.4,125,1.009,0.789
Somnambulist Station,Platform Zero Remix,Sandwave,1,mean,178.3,224.2,13.20,36.1,75,2.377,-0.613
Somnambulist Station,Platform Zero Remix,Sandwave,2,mean,89.1,112.1,6.60,18.0,75,1.189,-0.306
Somnambulist Station,Platform Zero Remix,Sandwave,3,mean,59.4,74.7,4.40,12.0,75,0.792,-0.204
Somnambulist Station,Platform Zero Remix,Sandwave,4,mean,44.6,56.1,3.30,9.0,75,0.594,-0.153
Somnambulist Station,Platform Zero Remix,Sandwave,1,cheapest,163.1,110.2,12.81,28.7,75,2.174,0.706
Somnambulist Station,Platform Zero Remix,Sandwave,2,cheapest,81.5,55.1,6.40,14.3,75,1.087,0.353
Somnambulist Station,Platform Zero Remix,Sandwave,3,cheapest,54.4,36.7,4.27,9.6,75,0.725,0.235
Somnambulist Station,Platform Zero Remix,Sandwave,4,cheapest,40.8,27.5,3.20,7.2,75,0.544,0.176
Somnambulist Station,Platform Zero Remix,Squiggle,1,mean,137.6,224.2,13.24,27.7,50,2.753,-1.732
Somnambulist Station,Platform Zero Remix,Squiggle,2,mean,68.8,112.1,6.62,13.9,50,1.376,-0.866
Somnambulist Station,Platform Zero Remix,Squiggle,3,mean,45.9,74.7,4.41,9.2,50,0.918,-0.577
Somnambulist Station,Platform Zero Remix,Squiggle,4,mean,34.4,56.1,3.31,6.9,50,0.688,-0.433
Somnambulist Station,Platform Zero Remix,Squiggle,1,cheapest,122.8,110.2,12.78,21.7,50,2.456,0.253
Somnambulist Station,Platform Zero Remix,Squiggle,2,cheapest,61.4,55.1,6.39,10.9,50,1.228,0.127
Somnambulist Station,Platform Zero Remix,Squiggle,3,cheapest,40.9,36.7,4.26,7.2,50,0.819,0.084
Somnambulist Station,Platform Zero Remix,Squiggle,4,cheapest,30.7,27.5,3.20,5.4,50,0.614,0.063
Somnambulist Station,Platform Zero Remix,Swoop,1,mean,283.6,224.2,13.81,59.4,175,1.620,0.339
Somnambulist Station,Platform Zero Remix,Swoop,2,mean,141.8,112.1,6.91,29.7,175,0.810,0.170
Somnambulist Station,Platform Zero Remix,Swoop,3,mean,94.5,74.7,4.60,19.8,175,0.540,0.113
Somnambulist Station,Platform Zero Remix,Swoop,4,mean,70.9,56.1,3.45,14.9,175,0.405,0.085
Somnambulist Station,Platform Zero Remix,Swoop,1,cheapest,267.7,110.2,13.31,45.9,175,1.530,0.900
Somnambulist Station,Platform Zero Remix,Swoop,2,cheapest,133.8,55.1,6.65,23.0,175,0.765,0.450
Somnambulist Station,Platform Zero Remix,Swoop,3,cheapest,89.2,36.7,4.44,15.3,175,0.510,0.300
Somnambulist Station,Platform Zero Remix,Swoop,4,cheapest,66.9,27.5,3.33,11.5,175,0.382,0.225
Somnambulist Station,Platform Zero Remix,Tumble,1,mean,174.5,224.2,12.92,34.5,50,3.489,-0.995
Somnambulist Station,Platform Zero Remix,Tumble,2,mean,87.2,112.1,6.46,17.2,50,1.745,-0.498
Somnambulist Station,Platform Zero Remix,Tumble,3,mean,58.2,74.7,4.31,11.5,50,1.163,-0.332
Somnambulist Station,Platform Zero Remix,Tumble,4,mean,43.6,56.1,3.23,8.6,50,0.872,-0.249
Somnambulist Station,Platform Zero Remix,Tumble,1,cheapest,161.0,110.2,12.65,28.1,50,3.220,1.017
Somnambulist Station,Platform Zero Remix,Tumble,2,cheapest,80.5,55.1,6.33,14.1,50,1.610,0.509
Somnambulist Station,Platform Zero Remix,Tumble,3,cheapest,53.7,36.7,4.22,9.4,50,1.073,0.339
Somnambulist Station,Platform Zero Remix,Tumble,4,cheapest,40.3,27.5,3.16,7.0,50,0.805,0.254
Somnambulist Station,Platform Zero Remix,Zip,1,mean,326.5,224.2,12.80,61.7,100,3.265,1.023
Somnambulist Station,Platform Zero Remix,Zip,2,mean,163.3,112.1,6.40,30.8,100,1.633,0.512
Somnambulist Station,Platform Zero Remix,Zip,3,mean,108.8,74.7,4.27,20.6,100,1.088,0.341
Somnambulist Station,Platform Zero Remix,Zip,4,mean,81.6,56.1,3.20,15.4,100,0.816,0.256
Somnambulist Station,Platform Zero Remix,Zip,1,cheapest,315.5,110.2,12.58,53.6,100,3.155,2.053
Somnambulist Station,Platform Zero Remix,Zip,2,cheapest,157.7,55.1,6.29,26.8,100,1.577,1.027
Somnambulist Station,Platform Zero Remix,Zip,3,cheapest,105.2,36.7,4.19,17.9,100,1.052,0.684
Somnambulist Station,Platform Zero Remix,Zip,4,cheapest,78.9,27.5,3.15,13.4,100,0.789,0.513
Tranceway,Phantom Strut,Chonky,1,mean,257.6,342.1,17.16,33.3,50,5.153,-1.690
Tranceway,Phantom Strut,Chonky,2,mean,128.8,171.1,8.58,16.6,50,2.576,-0.845
Tranceway,Phantom Strut,Chonky,3,mean,85.9,114.0,5.72,11.1,50,1.718,-0.563
Tranceway,Phantom Strut,Chonky,4,mean,64.4,85.5,4.29,8.3,50,1.288,-0.423
Tranceway,Phantom Strut,Chonky,1,cheapest,255.6,195.2,17.06,32.1,50,5.111,1.207
Tranceway,Phantom Strut,Chonky,2,cheapest,127.8,97.6,8.53,16.0,50,2.556,0.604
Tranceway,Phantom Strut,Chonky,3,cheapest,85.2,65.1,5.69,10.7,50,1.704,0.402
Tranceway,Phantom Strut,Chonky,4,cheapest,63.9,48.8,4.26,8.0,50,1.278,0.302
Tranceway,Phantom Strut,Cruz,1,mean,347.1,342.1,17.78,46.9,50,6.941,0.099
Tranceway,Phantom Strut,Cruz,2,mean,173.5,171.1,8.89,23.4,50,3.471,0.049
Tranceway,Phantom Strut,Cruz,3,mean,115.7,114.0,5.93,15.6,50,2.314,0.033
Tranceway,Phantom Strut,Cruz,4,mean,86.8,85.5,4.44,11.7,50,1.735,0.025
Tranceway,Phantom Strut,Cruz,1,cheapest,331.6,195.2,17.61,41.6,50,6.631,2.727
Tranceway,Phantom Strut,Cruz,2,cheapest,165.8,97.6,8.81,20.8,50,3.316,1.364
Tranceway,Phantom Strut,Cruz,3,cheapest,110.5,65.1,5.87,13.9,50,2.210,0.909
Tranceway,Phantom Strut,Cruz,4,cheapest,82.9,48.8,4.40,10.4,50,1.658,0.682
Tranceway,Phantom Strut,Howler,1,mean,702.0,342.1,17.22,91.2,125,5.616,2.879
Tranceway,Phantom Strut,Howler,2,mean,351.0,171.1,8.61,45.6,125,2.808,1.440
Tranceway,Phantom Strut,Howler,3,mean,234.0,114.0,5.74,30.4,125,1.872,0.960
Tranceway,Phantom Strut,Howler,4,mean,175.5,85.5,4.31,22.8,125,1.404,0.720
Tranceway,Phantom Strut,Howler,1,cheapest,684.3,195.2,17.08,85.7,125,5.475,3.913
Tranceway,Phantom Strut,Howler,2,cheapest,342.2,97.6,8.54,42.8,125,2.737,1.957
Tranceway,Phantom Strut,Howler,3,cheapest,228.1,65.1,5.69,28.6,125,1.825,1.304
Tranceway,Phantom Strut,Howler,4,cheapest,171.1,48.8,4.27,21.4,125,1.369,0.978
Tranceway,Phantom Strut,Sandwave,1,mean,256.9,342.1,17.87,41.5,75,3.425,-1.137
Tranceway,Phantom Strut,Sandwave,2,mean,128.4,171.1,8.94,20.7,75,1.712,-0.568
Tranceway,Phantom Strut,Sandwave,3,mean,85.6,114.0,5.96,13.8,75,1.142,-0.379
Tranceway,Phantom Strut,Sandwave,4,mean,64.2,85.5,4.47,10.4,75,0.856,-0.284
Tranceway,Phantom Strut,Sandwave,1,cheapest,220.7,195.2,17.43,27.7,75,2.942,0.339
Tranceway,Phantom Strut,Sandwave,2,cheapest,110.3,97.6,8.71,13.9,75,1.471,0.170
Tranceway,Phantom Strut,Sandwave,3,cheapest,73.6,65.1,5.81,9.2,75,0.981,0.113
Tranceway,Phantom Strut,Sandwave,4,cheapest,55.2,48.8,4.36,6.9,75,0.736,0.085
Tranceway,Phantom Strut,Squiggle,1,mean,204.5,342.1,18.15,35.8,50,4.090,-2.753
Tranceway,Phantom Strut,Squiggle,2,mean,102.2,171.1,9.07,17.9,50,2.045,-1.376
Tranceway,Phantom Strut,Squiggle,3,mean,68.2,114.0,6.05,11.9,50,1.363,-0.918
Tranceway,Phantom Strut,Squiggle,4,mean,51.1,85.5,4.54,9.0,50,1.022,-0.688
Tranceway,Phantom Strut,Squiggle,1,cheapest,166.4,195.2,17.45,21.0,50,3.329,-0.575
Tranceway,Phantom Strut,Squiggle,2,cheapest,83.2,97.6,8.73,10.5,50,1.664,-0.288
Tranceway,Phantom Strut,Squiggle,3,cheapest,55.5,65.1,5.82,7.0,50,1.110,-0.192
Tranceway,Phantom Strut,Squiggle,4,cheapest,41.6,48.8,4.36,5.2,50,0.832,-0.144
Tranceway,Phantom Strut,Swoop,1,mean,393.1,342.1,18.67,53.7,175,2.246,0.291
Tranceway,Phantom Strut,Swoop,2,mean,196.5,171.1,9.33,26.8,175,1.123,0.145
Tranceway,Phantom Strut,Swoop,3,mean,131.0,114.0,6.22,17.9,175,0.749,0.097
Tranceway,Phantom Strut,Swoop,4,mean,98.3,85.5,4.67,13.4,175,0.562,0.073
Tranceway,Phantom Strut,Swoop,1,cheapest,370.2,195.2,18.42,46.4,175,2.115,1.000
Tranceway,Phantom Strut,Swoop,2,cheapest,185.1,97.6,9.21,23.2,175,1.058,0.500
Tranceway,Phantom Strut,Swoop,3,cheapest,123.4,65.1,6.14,15.5,175,0.705,0.333
Tranceway,Phantom Strut,Swoop,4,cheapest,92.5,48.8,4.60,11.6,175,0.529,0.250
Tranceway,Phantom Strut,Tumble,1,mean,250.7,342.1,17.45,40.1,50,5.013,-1.829
Tranceway,Phantom Strut,Tumble,2,mean,125.3,171.1,8.72,20.1,50,2.507,-0.915
Tranceway,Phantom Strut,Tumble,3,mean,83.6,114.0,5.82,13.4,50,1.671,-0.610
Tranceway,Phantom Strut,Tumble,4,mean,62.7,85.5,4.36,10.0,50,1.253,-0.457
Tranceway,Phantom Strut,Tumble,1,cheapest,217.8,195.2,17.21,27.4,50,4.356,0.452
Tranceway,Phantom Strut,Tumble,2,cheapest,108.9,97.6,8.60,13.7,50,2.178,0.226
Tranceway,Phantom Strut,Tumble,3,cheapest,72.6,65.1,5.74,9.1,50,1.452,0.151
Tranceway,Phantom Strut,Tumble,4,cheapest,54.5,48.8,4.30,6.8,50,1.089,0.113
Tranceway,Phantom Strut,Zip,1,mean,447.7,342.1,17.19,60.7,100,4.477,1.056
Tranceway,Phantom Strut,Zip,2,mean,223.9,171.1,8.60,30.3,100,2.239,0.528
Tranceway,Phantom Strut,Zip,3,mean,149.2,114.0,5.73,20.2,100,1.492,0.352
Tranceway,Phantom Strut,Zip,4,mean,111.9,85.5,4.30,15.2,100,1.119,0.264
Tranceway,Phantom Strut,Zip,1,cheapest,427.9,195.2,17.07,53.6,100,4.279,2.327
Tranceway,Phantom Strut,Zip,2,cheapest,213.9,97.6,8.54,26.8,100,2.139,1.163
Tranceway,Phantom Strut,Zip,3,cheapest,142.6,65.1,5.69,17.9,100,1.426,0.776
Tranceway,Phantom Strut,Zip,4,cheapest,107.0,48.8,4.27,13.4,100,1.070,0.582
Tranceway,Assembly Line Shuffle,Chonky,1,mean,261.4,532.8,17.41,35.7,50,5.227,-5.429
Tranceway,Assembly Line Shuffle,Chonky,2,mean,130.7,266.4,8.70,17.8,50,2.614,-2.714
Tranceway,Assembly Line Shuffle,Chonky,3,mean,87.1,177.6,5.80,11.9,50,1.742,-1.810
Tranceway,Assembly Line Shuffle,Chonky,4,mean,65.3,133.2,4.35,8.9,50,1.307,-1.357
Tranceway,Assembly Line Shuffle,Chonky,1,cheapest,263.5,510.1,17.61,35.7,50,5.269,-4.933
Tranceway,Assembly Line Shuffle,Chonky,2,cheapest,131.7,255.1,8.80,17.8,50,2.635,-2.466
Tranceway,Assembly Line Shuffle,Chonky,3,cheapest,87.8,170.0,5.87,11.9,50,1.756,-1.644
Tranceway,Assembly Line Shuffle,Chonky,4,cheapest,65.9,127.5,4.40,8.9,50,1.317,-1.233
Tranceway,Assembly Line Shuffle,Cruz,1,mean,363.5,532.8,18.15,49.6,50,7.269,-3.387
Tranceway,Assembly Line Shuffle,Cruz,2,mean,181.7,266.4,9.07,24.8,50,3.635,-1.694
Tranceway,Assembly Line Shuffle,Cruz,3,mean,121.2,177.6,6.05,16.5,50,2.423,-1.129
Tranceway,Assembly Line Shuffle,Cruz,4,mean,90.9,133.2,4.54,12.4,50,1.817,-0.847
Tranceway,Assembly Line Shuffle,Cruz,1,cheapest,353.7,510.1,18.46,49.6,50,7.075,-3.127
Tranceway,Assembly Line Shuffle,Cruz,2,cheapest,176.9,255.1,9.23,24.8,50,3.537,-1.564
Tranceway,Assembly Line Shuffle,Cruz,3,cheapest,117.9,170.0,6.15,16.5,50,2.358,-1.042
Tranceway,Assembly Line Shuffle,Cruz,4,cheapest,88.4,127.5,4.61,12.4,50,1.769,-0.782
Tranceway,Assembly Line Shuffle,Howler,1,mean,722.3,532.8,17.50,96.4,125,5.778,1.516
Tranceway,Assembly Line Shuffle,Howler,2,mean,361.1,266.4,8.75,48.2,125,2.889,0.758
Tranceway,Assembly Line Shuffle,Howler,3,mean,240.8,177.6,5.83,32.1,125,1.926,0.505
Tranceway,Assembly Line Shuffle,Howler,4,mean,180.6,133.2,4.38,24.1,125,1.445,0.379
Tranceway,Assembly Line Shuffle,Howler,1,cheapest,714.6,510.1,17.69,96.4,125,5.717,1.636
Tranceway,Assembly Line Shuffle,Howler,2,cheapest,357.3,255.1,8.84,48.2,125,2.858,0.818
Tranceway,Assembly Line Shuffle,Howler,3,cheapest,238.2,170.0,5.90,32.1,125,1.906,0.545
Tranceway,Assembly Line Shuffle,Howler,4,cheapest,178.6,127.5,4.42,24.1,125,1.429,0.409
Tranceway,Assembly Line Shuffle,Sandwave,1,mean,288.0,532.8,18.45,41.7,75,3.840,-3.264
Tranceway,Assembly Line Shuffle,Sandwave,2,mean,144.0,266.4,9.23,20.8,75,1.920,-1.632
Tranceway,Assembly Line Shuffle,Sandwave,3,mean,96.0,177.6,6.15,13.9,75,1.280,-1.088
Tranceway,Assembly Line Shuffle,Sandwave,4,mean,72.0,133.2,4.61,10.4,75,0.960,-0.816
Tranceway,Assembly Line Shuffle,Sandwave,1,cheapest,248.5,510.1,18.42,35.9,75,3.313,-3.488
Tranceway,Assembly Line Shuffle,Sandwave,2,cheapest,124.2,255.1,9.21,17.9,75,1.657,-1.744
Tranceway,Assembly Line Shuffle,Sandwave,3,cheapest,82.8,170.0,6.14,12.0,75,1.104,-1.163
Tranceway,Assembly Line Shuffle,Sandwave,4,cheapest,62.1,127.5,4.60,9.0,75,0.828,-0.872
Tranceway,Assembly Line Shuffle,Squiggle,1,mean,235.4,532.8,18.84,35.8,50,4.708,-5.948
Tranceway,Assembly Line Shuffle,Squiggle,2,mean,117.7,266.4,9.42,17.9,50,2.354,-2.974
Tranceway,Assembly Line Shuffle,Squiggle,3,mean,78.5,177.6,6.28,11.9,50,1.569,-1.983
Tranceway,Assembly Line Shuffle,Squiggle,4,mean,58.9,133.2,4.71,9.0,50,1.177,-1.487
Tranceway,Assembly Line Shuffle,Squiggle,1,cheapest,189.3,510.1,18.25,27.6,50,3.786,-6.416
Tranceway,Assembly Line Shuffle,Squiggle,2,cheapest,94.6,255.1,9.13,13.8,50,1.893,-3.208
Tranceway,Assembly Line Shuffle,Squiggle,3,cheapest,63.1,170.0,6.08,9.2,50,1.262,-2.139
Tranceway,Assembly Line Shuffle,Squiggle,4,cheapest,47.3,127.5,4.56,6.9,50,0.946,-1.604
Tranceway,Assembly Line Shuffle,Swoop,1,mean,417.9,532.8,19.22,58.0,175,2.388,-0.656
Tranceway,Assembly Line Shuffle,Swoop,2,mean,209.0,266.4,9.61,29.0,175,1.194,-0.328
Tranceway,Assembly Line Shuffle,Swoop,3,mean,139.3,177.6,6.41,19.3,175,0.796,-0.219
Tranceway,Assembly Line Shuffle,Swoop,4,mean,104.5,133.2,4.81,14.5,175,0.597,-0.164
Tranceway,Assembly Line Shuffle,Swoop,1,cheapest,403.6,510.1,19.69,58.0,175,2.306,-0.609
Tranceway,Assembly Line Shuffle,Swoop,2,cheapest,201.8,255.1,9.84,29.0,175,1.153,-0.304
Tranceway,Assembly Line Shuffle,Swoop,3,cheapest,134.5,170.0,6.56,19.3,175,0.769,-0.203
Tranceway,Assembly Line Shuffle,Swoop,4,cheapest,100.9,127.5,4.92,14.5,175,0.577,-0.152
Tranceway,Assembly Line Shuffle,Tumble,1,mean,278.3,532.8,17.79,40.1,50,5.565,-5.091
Tranceway,Assembly Line Shuffle,Tumble,2,mean,139.1,266.4,8.89,20.1,50,2.783,-2.545
Tranceway,Assembly Line Shuffle,Tumble,3,mean,92.8,177.6,5.93,13.4,50,1.855,-1.697
Tranceway,Assembly Line Shuffle,Tumble,4,mean,69.6,133.2,4.45,10.0,50,1.391,-1.273
Tranceway,Assembly Line Shuffle,Tumble,1,cheapest,240.9,510.1,17.84,34.3,50,4.818,-5.384
Tranceway,Assembly Line Shuffle,Tumble,2,cheapest,120.4,255.1,8.92,17.1,50,2.409,-2.692
Tranceway,Assembly Line Shuffle,Tumble,3,cheapest,80.3,170.0,5.95,11.4,50,1.606,-1.795
Tranceway,Assembly Line Shuffle,Tumble,4,cheapest,60.2,127.5,4.46,8.6,50,1.204,-1.346
Tranceway,Assembly Line Shuffle,Zip,1,mean,466.8,532.8,17.44,61.8,100,4.668,-0.660
Tranceway,Assembly Line Shuffle,Zip,2,mean,233.4,266.4,8.72,30.9,100,2.334,-0.330
Tranceway,Assembly Line Shuffle,Zip,3,mean,155.6,177.6,5.81,20.6,100,1.556,-0.220
Tranceway,Assembly Line Shuffle,Zip,4,mean,116.7,133.2,4.36,15.5,100,1.167,-0.165
Tranceway,Assembly Line Shuffle,Zip,1,cheapest,449.1,510.1,17.64,60.9,100,4.491,-0.610
Tranceway,Assembly Line Shuffle,Zip,2,cheapest,224.6,255.1,8.82,30.4,100,2.246,-0.305
Tranceway,Assembly Line Shuffle,Zip,3,cheapest,149.7,170.0,5.88,20.3,100,1.497,-0.203
Tranceway,Assembly Line Shuffle,Zip,4,cheapest,112.3,127.5,4.41,15.2,100,1.123,-0.152
Tranceway,Machine Room,Chonky,1,mean,135.8,327.1,9.07,36.7,50,2.715,-3.827
Tranceway,Machine Room,Chonky,2,mean,67.9,163.5,4.53,18.4,50,1.358,-1.913
Tranceway,Machine Room,Chonky,3,mean,45.3,109.0,3.02,12.2,50,0.905,-1.276
Tranceway,Machine Room,Chonky,4,mean,33.9,81.8,2.27,9.2,50,0.679,-0.957
Tranceway,Machine Room,Chonky,1,cheapest,133.6,195.2,8.93,33.7,50,2.672,-1.232
Tranceway,Machine Room,Chonky,2,cheapest,66.8,97.6,4.47,16.8,50,1.336,-0.616
Tranceway,Machine Room,Chonky,3,cheapest,44.5,65.1,2.98,11.2,50,0.891,-0.411
Tranceway,Machine Room,Chonky,4,cheapest,33.4,48.8,2.23,8.4,50,0.668,-0.308
Tranceway,Machine Room,Cruz,1,mean,187.8,327.1,9.63,51.7,50,3.756,-2.786
Tranceway,Machine Room,Cruz,2,mean,93.9,163.5,4.82,25.9,50,1.878,-1.393
Tranceway,Machine Room,Cruz,3,mean,62.6,109.0,3.21,17.2,50,1.252,-0.929
Tranceway,Machine Room,Cruz,4,mean,47.0,81.8,2.41,12.9,50,0.939,-0.696
Tranceway,Machine Room,Cruz,1,cheapest,177.8,195.2,9.42,44.8,50,3.557,-0.347
Tranceway,Machine Room,Cruz,2,cheapest,88.9,97.6,4.71,22.4,50,1.778,-0.174
Tranceway,Machine Room,Cruz,3,cheapest,59.3,65.1,3.14,14.9,50,1.186,-0.116
Tranceway,Machine Room,Cruz,4,cheapest,44.5,48.8,2.36,11.2,50,0.889,-0.087
Tranceway,Machine Room,Howler,1,mean,371.6,327.1,9.12,99.4,125,2.972,0.356
Tranceway,Machine Room,Howler,2,mean,185.8,163.5,4.56,49.7,125,1.486,0.178
Tranceway,Machine Room,Howler,3,mean,123.9,109.0,3.04,33.1,125,0.991,0.119
Tranceway,Machine Room,Howler,4,mean,92.9,81.8,2.28,24.8,125,0.743,0.089
Tranceway,Machine Room,Howler,1,cheapest,359.2,195.2,8.96,90.1,125,2.873,1.312
Tranceway,Machine Room,Howler,2,cheapest,179.6,97.6,4.48,45.0,125,1.437,0.656
Tranceway,Machine Room,Howler,3,cheapest,119.7,65.1,2.99,30.0,125,0.958,0.437
Tranceway,Machine Room,Howler,4,cheapest,89.8,48.8,2.24,22.5,125,0.718,0.328
Tranceway,Machine Room,Sandwave,1,mean,139.4,327.1,9.62,47.3,75,1.859,-2.502
Tranceway,Machine Room,Sandwave,2,mean,69.7,163.5,4.81,23.7,75,0.930,-1.251
Tranceway,Machine Room,Sandwave,3,mean,46.5,109.0,3.21,15.8,75,0.620,-0.834
Tranceway,Machine Room,Sandwave,4,mean,34.9,81.8,2.41,11.8,75,0.465,-0.625
Tranceway,Machine Room,Sandwave,1,cheapest,118.5,195.2,9.26,29.9,75,1.580,-1.023
Tranceway,Machine Room,Sandwave,2,cheapest,59.2,97.6,4.63,15.0,75,0.790,-0.512
Tranceway,Machine Room,Sandwave,3,cheapest,39.5,65.1,3.09,10.0,75,0.527,-0.341
Tranceway,Machine Room,Sandwave,4,cheapest,29.6,48.8,2.32,7.5,75,0.395,-0.256
Tranceway,Machine Room,Squiggle,1,mean,110.4,327.1,9.70,41.6,50,2.209,-4.333
Tranceway,Machine Room,Squiggle,2,mean,55.2,163.5,4.85,20.8,50,1.104,-2.167
Tranceway,Machine Room,Squiggle,3,mean,36.8,109.0,3.23,13.9,50,0.736,-1.444
Tranceway,Machine Room,Squiggle,4,mean,27.6,81.8,2.43,10.4,50,0.552,-1.083
Tranceway,Machine Room,Squiggle,1,cheapest,89.7,195.2,9.28,22.7,50,1.794,-2.110
Tranceway,Machine Room,Squiggle,2,cheapest,44.8,97.6,4.64,11.4,50,0.897,-1.055
Tranceway,Machine Room,Squiggle,3,cheapest,29.9,65.1,3.09,7.6,50,0.598,-0.703
Tranceway,Machine Room,Squiggle,4,cheapest,22.4,48.8,2.32,5.7,50,0.448,-0.528
Tranceway,Machine Room,Swoop,1,mean,220.6,327.1,10.45,61.4,175,1.260,-0.609
Tranceway,Machine Room,Swoop,2,mean,110.3,163.5,5.22,30.7,175,0.630,-0.304
Tranceway,Machine Room,Swoop,3,mean,73.5,109.0,3.48,20.5,175,0.420,-0.203
Tranceway,Machine Room,Swoop,4,mean,55.1,81.8,2.61,15.3,175,0.315,-0.152
Tranceway,Machine Room,Swoop,1,cheapest,204.2,195.2,10.13,51.4,175,1.167,0.051
Tranceway,Machine Room,Swoop,2,cheapest,102.1,97.6,5.07,25.7,175,0.583,0.026
Tranceway,Machine Room,Swoop,3,cheapest,68.1,65.1,3.38,17.1,175,0.389,0.017
Tranceway,Machine Room,Swoop,4,cheapest,51.1,48.8,2.53,12.8,175,0.292,0.013
Tranceway,Machine Room,Tumble,1,mean,134.3,327.1,9.25,45.2,50,2.685,-3.857
Tranceway,Machine Room,Tumble,2,mean,67.1,163.5,4.62,22.6,50,1.343,-1.928
Tranceway,Machine Room,Tumble,3,mean,44.8,109.0,3.08,15.1,50,0.895,-1.286
Tranceway,Machine Room,Tumble,4,mean,33.6,81.8,2.31,11.3,50,0.671,-0.964
Tranceway,Machine Room,Tumble,1,cheapest,115.9,195.2,9.07,29.3,50,2.318,-1.586
Tranceway,Machine Room,Tumble,2,cheapest,58.0,97.6,4.53,14.6,50,1.159,-0.793
Tranceway,Machine Room,Tumble,3,cheapest,38.6,65.1,3.02,9.8,50,0.773,-0.529
Tranceway,Machine Room,Tumble,4,cheapest,29.0,48.8,2.27,7.3,50,0.580,-0.396
Tranceway,Machine Room,Zip,1,mean,237.5,327.1,9.09,65.9,100,2.375,-0.896
Tranceway,Machine Room,Zip,2,mean,118.8,163.5,4.54,32.9,100,1.188,-0.448
Tranceway,Machine Room,Zip,3,mean,79.2,109.0,3.03,22.0,100,0.792,-0.299
Tranceway,Machine Room,Zip,4,mean,59.4,81.8,2.27,16.5,100,0.594,-0.224
Tranceway,Machine Room,Zip,1,cheapest,224.6,195.2,8.95,56.5,100,2.246,0.294
Tranceway,Machine Room,Zip,2,cheapest,112.3,97.6,4.47,28.2,100,1.123,0.147
Tranceway,Machine Room,Zip,3,cheapest,74.9,65.1,2.98,18.8,100,0.749,0.098
Tranceway,Machine Room,Zip,4,cheapest,56.2,48.8,2.24,14.1,100,0.562,0.074
Tranceway,Midnight Junction,Chonky,1,mean,223.8,289.6,14.92,32.8,50,4.476,-1.315
Tranceway,Midnight Junction,Chonky,2,mean,111.9,144.8,7.46,16.4,50,2.238,-0.658
Tranceway,Midnight Junction,Chonky,3,mean,74.6,96.5,4.97,10.9,50,1.492,-0.438
Tranceway,Midnight Junction,Chonky,4,mean,55.9,72.4,3.73,8.2,50,1.119,-0.329
Tranceway,Midnight Junction,Chonky,1,cheapest,223.3,222.6,14.93,32.8,50,4.465,0.013
Tranceway,Midnight Junction,Chonky,2,cheapest,111.6,111.3,7.46,16.4,50,2.233,0.007
Tranceway,Midnight Junction,Chonky,3,cheapest,74.4,74.2,4.98,10.9,50,1.488,0.004
Tranceway,Midnight Junction,Chonky,4,cheapest,55.8,55.7,3.73,8.2,50,1.116,0.003
Tranceway,Midnight Junction,Cruz,1,mean,296.6,289.6,15.41,43.4,50,5.932,0.140
Tranceway,Midnight Junction,Cruz,2,mean,148.3,144.8,7.70,21.7,50,2.966,0.070
Tranceway,Midnight Junction,Cruz,3,mean,98.9,96.5,5.14,14.5,50,1.977,0.047
Tranceway,Midnight Junction,Cruz,4,mean,74.1,72.4,3.85,10.8,50,1.483,0.035
Tranceway,Midnight Junction,Cruz,1,cheapest,291.4,222.6,15.42,43.4,50,5.828,1.376
Tranceway,Midnight Junction,Cruz,2,cheapest,145.7,111.3,7.71,21.7,50,2.914,0.688
Tranceway,Midnight Junction,Cruz,3,cheapest,97.1,74.2,5.14,14.5,50,1.943,0.459
Tranceway,Midnight Junction,Cruz,4,cheapest,72.8,55.7,3.85,10.8,50,1.457,0.344
Tranceway,Midnight Junction,Howler,1,mean,606.1,289.6,14.97,88.0,125,4.849,2.533
Tranceway,Midnight Junction,Howler,2,mean,303.1,144.8,7.49,44.0,125,2.425,1.266
Tranceway,Midnight Junction,Howler,3,mean,202.0,96.5,4.99,29.3,125,1.616,0.844
Tranceway,Midnight Junction,Howler,4,mean,151.5,72.4,3.74,22.0,125,1.212,0.633
Tranceway,Midnight Junction,Howler,1,cheapest,600.5,222.6,14.96,88.0,125,4.804,3.023
Tranceway,Midnight Junction,Howler,2,cheapest,300.2,111.3,7.48,44.0,125,2.402,1.511
Tranceway,Midnight Junction,Howler,3,cheapest,200.2,74.2,4.99,29.3,125,1.601,1.008
Tranceway,Midnight Junction,Howler,4,cheapest,150.1,55.7,3.74,22.0,125,1.201,0.756
Tranceway,Midnight Junction,Sandwave,1,mean,214.0,289.6,15.45,33.7,75,2.853,-1.007
Tranceway,Midnight Junction,Sandwave,2,mean,107.0,144.8,7.72,16.9,75,1.427,-0.504
Tranceway,Midnight Junction,Sandwave,3,mean,71.3,96.5,5.15,11.2,75,0.951,-0.336
Tranceway,Midnight Junction,Sandwave,4,mean,53.5,72.4,3.86,8.4,75,0.713,-0.252
Tranceway,Midnight Junction,Sandwave,1,cheapest,197.0,222.6,15.32,30.1,75,2.627,-0.341
Tranceway,Midnight Junction,Sandwave,2,cheapest,98.5,111.3,7.66,15.0,75,1.313,-0.171
Tranceway,Midnight Junction,Sandwave,3,cheapest,65.7,74.2,5.11,10.0,75,0.876,-0.114
Tranceway,Midnight Junction,Sandwave,4,cheapest,49.3,55.7,3.83,7.5,75,0.657,-0.085
Tranceway,Midnight Junction,Squiggle,1,mean,166.8,289.6,15.53,27.6,50,3.336,-2.455
Tranceway,Midnight Junction,Squiggle,2,mean,83.4,144.8,7.76,13.8,50,1.668,-1.228
Tranceway,Midnight Junction,Squiggle,3,mean,55.6,96.5,5.18,9.2,50,1.112,-0.818
Tranceway,Midnight Junction,Squiggle,4,mean,41.7,72.4,3.88,6.9,50,0.834,-0.614
Tranceway,Midnight Junction,Squiggle,1,cheapest,148.7,222.6,15.27,22.9,50,2.975,-1.477
Tranceway,Midnight Junction,Squiggle,2,cheapest,74.4,111.3,7.64,11.4,50,1.487,-0.739
Tranceway,Midnight Junction,Squiggle,3,cheapest,49.6,74.2,5.09,7.6,50,0.992,-0.492
Tranceway,Midnight Junction,Squiggle,4,cheapest,37.2,55.7,3.82,5.7,50,0.744,-0.369
Tranceway,Midnight Junction,Swoop,1,mean,335.3,289.6,16.11,50.0,175,1.916,0.261
Tranceway,Midnight Junction,Swoop,2,mean,167.6,144.8,8.06,25.0,175,0.958,0.131
Tranceway,Midnight Junction,Swoop,3,mean,111.8,96.5,5.37,16.7,175,0.639,0.087
Tranceway,Midnight Junction,Swoop,4,mean,83.8,72.4,4.03,12.5,175,0.479,0.065
Tranceway,Midnight Junction,Swoop,1,cheapest,325.3,222.6,16.12,48.9,175,1.859,0.587
Tranceway,Midnight Junction,Swoop,2,cheapest,162.7,111.3,8.06,24.4,175,0.930,0.294
Tranceway,Midnight Junction,Swoop,3,cheapest,108.4,74.2,5.37,16.3,175,0.620,0.196
Tranceway,Midnight Junction,Swoop,4,cheapest,81.3,55.7,4.03,12.2,175,0.465,0.147
Tranceway,Midnight Junction,Tumble,1,mean,208.9,289.6,15.08,32.8,50,4.177,-1.614
Tranceway,Midnight Junction,Tumble,2,mean,104.4,144.8,7.54,16.4,50,2.089,-0.807
Tranceway,Midnight Junction,Tumble,3,mean,69.6,96.5,5.03,10.9,50,1.392,-0.538
Tranceway,Midnight Junction,Tumble,4,mean,52.2,72.4,3.77,8.2,50,1.044,-0.404
Tranceway,Midnight Junction,Tumble,1,cheapest,193.7,222.6,15.06,29.4,50,3.873,-0.579
Tranceway,Midnight Junction,Tumble,2,cheapest,96.8,111.3,7.53,14.7,50,1.937,-0.289
Tranceway,Midnight Junction,Tumble,3,cheapest,64.6,74.2,5.02,9.8,50,1.291,-0.193
Tranceway,Midnight Junction,Tumble,4,cheapest,48.4,55.7,3.77,7.3,50,0.968,-0.145
Tranceway,Midnight Junction,Zip,1,mean,385.2,289.6,14.94,56.8,100,3.852,0.956
Tranceway,Midnight Junction,Zip,2,mean,192.6,144.8,7.47,28.4,100,1.926,0.478
Tranceway,Midnight Junction,Zip,3,mean,128.4,96.5,4.98,18.9,100,1.284,0.319
Tranceway,Midnight Junction,Zip,4,mean,96.3,72.4,3.73,14.2,100,0.963,0.239
Tranceway,Midnight Junction,Zip,1,cheapest,375.6,222.6,14.94,55.3,100,3.756,1.530
Tranceway,Midnight Junction,Zip,2,cheapest,187.8,111.3,7.47,27.6,100,1.878,0.765
Tranceway,Midnight Junction,Zip,3,cheapest,125.2,74.2,4.98,18.4,100,1.252,0.510
Tranceway,Midnight Junction,Zip,4,cheapest,93.9,55.7,3.74,13.8,100,0.939,0.383
Hypnagogic Array,Silhouette Ballroom,Chonky,1,mean,198.8,311.2,13.21,34.4,50,3.976,-2.247
Hypnagogic Array,Silhouette Ballroom,Chonky,2,mean,99.4,155.6,6.61,17.2,50,1.988,-1.124
Hypnagogic Array,Silhouette Ballroom,Chonky,3,mean,66.3,103.7,4.40,11.5,50,1.325,-0.749
Hypnagogic Array,Silhouette Ballroom,Chonky,4,mean,49.7,77.8,3.30,8.6,50,0.994,-0.562
Hypnagogic Array,Silhouette Ballroom,Chonky,1,cheapest,196.5,214.6,13.13,33.2,50,3.930,-0.362
Hypnagogic Array,Silhouette Ballroom,Chonky,2,cheapest,98.3,107.3,6.57,16.6,50,1.965,-0.181
Hypnagogic Array,Silhouette Ballroom,Chonky,3,cheapest,65.5,71.5,4.38,11.1,50,1.310,-0.121
Hypnagogic Array,Silhouette Ballroom,Chonky,4,cheapest,49.1,53.7,3.28,8.3,50,0.983,-0.090
Hypnagogic Array,Silhouette Ballroom,Cruz,1,mean,272.1,311.2,13.85,49.5,50,5.443,-0.780
Hypnagogic Array,Silhouette Ballroom,Cruz,2,mean,136.1,155.6,6.93,24.8,50,2.721,-0.390
Hypnagogic Array,Silhouette Ballroom,Cruz,3,mean,90.7,103.7,4.62,16.5,50,1.814,-0.260
Hypnagogic Array,Silhouette Ballroom,Cruz,4,mean,68.0,77.8,3.46,12.4,50,1.361,-0.195
Hypnagogic Array,Silhouette Ballroom,Cruz,1,cheapest,260.9,214.6,13.73,44.1,50,5.218,0.926
Hypnagogic Array,Silhouette Ballroom,Cruz,2,cheapest,130.5,107.3,6.86,22.1,50,2.609,0.463
Hypnagogic Array,Silhouette Ballroom,Cruz,3,cheapest,87.0,71.5,4.58,14.7,50,1.739,0.309
Hypnagogic Array,Silhouette Ballroom,Cruz,4,cheapest,65.2,53.7,3.43,11.0,50,1.305,0.232
Hypnagogic Array,Silhouette Ballroom,Howler,1,mean,542.7,311.2,13.28,95.1,125,4.342,1.853
Hypnagogic Array,Silhouette Ballroom,Howler,2,mean,271.4,155.6,6.64,47.5,125,2.171,0.926
Hypnagogic Array,Silhouette Ballroom,Howler,3,mean,180.9,103.7,4.43,31.7,125,1.447,0.618
Hypnagogic Array,Silhouette Ballroom,Howler,4,mean,135.7,77.8,3.32,23.8,125,1.085,0.463
Hypnagogic Array,Silhouette Ballroom,Howler,1,cheapest,530.0,214.6,13.17,89.0,125,4.240,2.523
Hypnagogic Array,Silhouette Ballroom,Howler,2,cheapest,265.0,107.3,6.59,44.5,125,2.120,1.262
Hypnagogic Array,Silhouette Ballroom,Howler,3,cheapest,176.7,71.5,4.39,29.7,125,1.413,0.841
Hypnagogic Array,Silhouette Ballroom,Howler,4,cheapest,132.5,53.7,3.29,22.3,125,1.060,0.631
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,mean,203.6,311.2,13.90,42.7,75,2.715,-1.433
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,mean,101.8,155.6,6.95,21.4,75,1.358,-0.717
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,mean,67.9,103.7,4.63,14.2,75,0.905,-0.478
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,mean,50.9,77.8,3.47,10.7,75,0.679,-0.358
Hypnagogic Array,Silhouette Ballroom,Sandwave,1,cheapest,178.0,214.6,13.62,30.7,75,2.373,-0.488
Hypnagogic Array,Silhouette Ballroom,Sandwave,2,cheapest,89.0,107.3,6.81,15.3,75,1.187,-0.244
Hypnagogic Array,Silhouette Ballroom,Sandwave,3,cheapest,59.3,71.5,4.54,10.2,75,0.791,-0.163
Hypnagogic Array,Silhouette Ballroom,Sandwave,4,cheapest,44.5,53.7,3.41,7.7,75,0.593,-0.122
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,mean,162.6,311.2,14.08,36.7,50,3.252,-2.971
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,mean,81.3,155.6,7.04,18.3,50,1.626,-1.486
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,mean,54.2,103.7,4.69,12.2,50,1.084,-0.990
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,mean,40.7,77.8,3.52,9.2,50,0.813,-0.743
Hypnagogic Array,Silhouette Ballroom,Squiggle,1,cheapest,134.7,214.6,13.56,23.3,50,2.695,-1.597
Hypnagogic Array,Silhouette Ballroom,Squiggle,2,cheapest,67.4,107.3,6.78,11.7,50,1.347,-0.799
Hypnagogic Array,Silhouette Ballroom,Squiggle,3,cheapest,44.9,71.5,4.52,7.8,50,0.898,-0.532
Hypnagogic Array,Silhouette Ballroom,Squiggle,4,cheapest,33.7,53.7,3.39,5.8,50,0.674,-0.399
Hypnagogic Array,Silhouette Ballroom,Swoop,1,mean,314.0,311.2,14.78,58.7,175,1.794,0.016
Hypnagogic Array,Silhouette Ballroom,Swoop,2,mean,157.0,155.6,7.39,29.3,175,0.897,0.008
Hypnagogic Array,Silhouette Ballroom,Swoop,3,mean,104.7,103.7,4.93,19.6,175,0.598,0.005
Hypnagogic Array,Silhouette Ballroom,Swoop,4,mean,78.5,77.8,3.69,14.7,175,0.449,0.004
Hypnagogic Array,Silhouette Ballroom,Swoop,1,cheapest,296.1,214.6,14.59,50.0,175,1.692,0.466
Hypnagogic Array,Silhouette Ballroom,Swoop,2,cheapest,148.1,107.3,7.30,25.0,175,0.846,0.233
Hypnagogic Array,Silhouette Ballroom,Swoop,3,cheapest,98.7,71.5,4.86,16.7,175,0.564,0.155
Hypnagogic Array,Silhouette Ballroom,Swoop,4,cheapest,74.0,53.7,3.65,12.5,175,0.423,0.116
Hypnagogic Array,Silhouette Ballroom,Tumble,1,mean,197.1,311.2,13.44,41.0,50,3.942,-2.281
Hypnagogic Array,Silhouette Ballroom,Tumble,2,mean,98.5,155.6,6.72,20.5,50,1.971,-1.141
Hypnagogic Array,Silhouette Ballroom,Tumble,3,mean,65.7,103.7,4.48,13.7,50,1.314,-0.760
Hypnagogic Array,Silhouette Ballroom,Tumble,4,mean,49.3,77.8,3.36,10.2,50,0.985,-0.570
Hypnagogic Array,Silhouette Ballroom,Tumble,1,cheapest,173.6,214.6,13.30,29.8,50,3.473,-0.819
Hypnagogic Array,Silhouette Ballroom,Tumble,2,cheapest,86.8,107.3,6.65,14.9,50,1.736,-0.410
Hypnagogic Array,Silhouette Ballroom,Tumble,3,cheapest,57.9,71.5,4.43,9.9,50,1.158,-0.273
Hypnagogic Array,Silhouette Ballroom,Tumble,4,cheapest,43.4,53.7,3.32,7.5,50,0.868,-0.205
Hypnagogic Array,Silhouette Ballroom,Zip,1,mean,347.1,311.2,13.24,63.4,100,3.471,0.359
Hypnagogic Array,Silhouette Ballroom,Zip,2,mean,173.6,155.6,6.62,31.7,100,1.736,0.180
Hypnagogic Array,Silhouette Ballroom,Zip,3,mean,115.7,103.7,4.41,21.1,100,1.157,0.120
Hypnagogic Array,Silhouette Ballroom,Zip,4,mean,86.8,77.8,3.31,15.8,100,0.868,0.090
Hypnagogic Array,Silhouette Ballroom,Zip,1,cheapest,331.8,214.6,13.15,55.9,100,3.318,1.172
Hypnagogic Array,Silhouette Ballroom,Zip,2,cheapest,165.9,107.3,6.58,28.0,100,1.659,0.586
Hypnagogic Array,Silhouette Ballroom,Zip,3,cheapest,110.6,71.5,4.38,18.6,100,1.106,0.391
Hypnagogic Array,Silhouette Ballroom,Zip,4,cheapest,82.9,53.7,3.29,14.0,100,0.829,0.293
Hypnagogic Array,Parlallax Garden,Chonky,1,mean,404.1,582.7,26.85,35.3,50,8.083,-3.572
Hypnagogic Array,Parlallax Garden,Chonky,2,mean,202.1,291.4,13.42,17.7,50,4.041,-1.786
Hypnagogic Array,Parlallax Garden,Chonky,3,mean,134.7,194.2,8.95,11.8,50,2.694,-1.191
Hypnagogic Array,Parlallax Garden,Chonky,4,mean,101.0,145.7,6.71,8.8,50,2.021,-0.893
Hypnagogic Array,Parlallax Garden,Chonky,1,cheapest,399.7,325.8,26.60,34.1,50,7.993,1.477
Hypnagogic Array,Parlallax Garden,Chonky,2,cheapest,199.8,162.9,13.30,17.1,50,3.997,0.739
Hypnagogic Array,Parlallax Garden,Chonky,3,cheapest,133.2,108.6,8.87,11.4,50,2.664,0.492
Hypnagogic Array,Parlallax Garden,Chonky,4,cheapest,99.9,81.5,6.65,8.5,50,1.998,0.369
Hypnagogic Array,Parlallax Garden,Cruz,1,mean,551.7,582.7,28.35,51.8,50,11.034,-0.621
Hypnagogic Array,Parlallax Garden,Cruz,2,mean,275.9,291.4,14.18,25.9,50,5.517,-0.310
Hypnagogic Array,Parlallax Garden,Cruz,3,mean,183.9,194.2,9.45,17.3,50,3.678,-0.207
Hypnagogic Array,Parlallax Garden,Cruz,4,mean,137.9,145.7,7.09,13.0,50,2.759,-0.155
Hypnagogic Array,Parlallax Garden,Cruz,1,cheapest,529.4,325.8,27.98,45.4,50,10.587,4.071
Hypnagogic Array,Parlallax Garden,Cruz,2,cheapest,264.7,162.9,13.99,22.7,50,5.294,2.036
Hypnagogic Array,Parlallax Garden,Cruz,3,cheapest,176.5,108.6,9.32,15.1,50,3.529,1.357
Hypnagogic Array,Parlallax Garden,Cruz,4,cheapest,132.3,81.5,6.99,11.4,50,2.647,1.018
Hypnagogic Array,Parlallax Garden,Howler,1,mean,1097.3,582.7,26.97,98.0,125,8.778,4.116
Hypnagogic Array,Parlallax Garden,Howler,2,mean,548.6,291.4,13.48,49.0,125,4.389,2.058
Hypnagogic Array,Parlallax Garden,Howler,3,mean,365.8,194.2,8.99,32.7,125,2.926,1.372
Hypnagogic Array,Parlallax Garden,Howler,4,mean,274.3,145.7,6.74,24.5,125,2.195,1.029
Hypnagogic Array,Parlallax Garden,Howler,1,cheapest,1070.6,325.8,26.67,91.0,125,8.565,5.959
Hypnagogic Array,Parlallax Garden,Howler,2,cheapest,535.3,162.9,13.34,45.5,125,4.282,2.979
Hypnagogic Array,Parlallax Garden,Howler,3,cheapest,356.9,108.6,8.89,30.3,125,2.855,1.986
Hypnagogic Array,Parlallax Garden,Howler,4,cheapest,267.7,81.5,6.67,22.8,125,2.141,1.490
Hypnagogic Array,Parlallax Garden,Sandwave,1,mean,403.5,582.7,28.24,45.9,75,5.380,-2.390
Hypnagogic Array,Parlallax Garden,Sandwave,2,mean,201.8,291.4,14.12,22.9,75,2.690,-1.195
Hypnagogic Array,Parlallax Garden,Sandwave,3,mean,134.5,194.2,9.41,15.3,75,1.793,-0.797
Hypnagogic Array,Parlallax Garden,Sandwave,4,mean,100.9,145.7,7.06,11.5,75,1.345,-0.597
Hypnagogic Array,Parlallax Garden,Sandwave,1,cheapest,352.5,325.8,27.53,30.2,75,4.700,0.356
Hypnagogic Array,Parlallax Garden,Sandwave,2,cheapest,176.3,162.9,13.77,15.1,75,2.350,0.178
Hypnagogic Array,Parlallax Garden,Sandwave,3,cheapest,117.5,108.6,9.18,10.1,75,1.567,0.119
Hypnagogic Array,Parlallax Garden,Sandwave,4,cheapest,88.1,81.5,6.88,7.5,75,1.175,0.089
Hypnagogic Array,Parlallax Garden,Squiggle,1,mean,320.0,582.7,28.63,39.8,50,6.400,-5.254
Hypnagogic Array,Parlallax Garden,Squiggle,2,mean,160.0,291.4,14.31,19.9,50,3.200,-2.627
Hypnagogic Array,Parlallax Garden,Squiggle,3,mean,106.7,194.2,9.54,13.3,50,2.133,-1.751
Hypnagogic Array,Parlallax Garden,Squiggle,4,mean,80.0,145.7,7.16,10.0,50,1.600,-1.314
Hypnagogic Array,Parlallax Garden,Squiggle,1,cheapest,267.0,325.8,27.58,22.9,50,5.339,-1.177
Hypnagogic Array,Parlallax Garden,Squiggle,2,cheapest,133.5,162.9,13.79,11.5,50,2.670,-0.588
Hypnagogic Array,Parlallax Garden,Squiggle,3,cheapest,89.0,108.6,9.19,7.6,50,1.780,-0.392
Hypnagogic Array,Parlallax Garden,Squiggle,4,cheapest,66.7,81.5,6.89,5.7,50,1.335,-0.294
Hypnagogic Array,Parlallax Garden,Swoop,1,mean,643.9,582.7,30.53,62.3,175,3.679,0.349
Hypnagogic Array,Parlallax Garden,Swoop,2,mean,321.9,291.4,15.26,31.1,175,1.840,0.175
Hypnagogic Array,Parlallax Garden,Swoop,3,mean,214.6,194.2,10.18,20.8,175,1.226,0.116
Hypnagogic Array,Parlallax Garden,Swoop,4,mean,161.0,145.7,7.63,15.6,175,0.920,0.087
Hypnagogic Array,Parlallax Garden,Swoop,1,cheapest,605.6,325.8,29.96,52.5,175,3.461,1.599
Hypnagogic Array,Parlallax Garden,Swoop,2,cheapest,302.8,162.9,14.98,26.3,175,1.730,0.800
Hypnagogic Array,Parlallax Garden,Swoop,3,cheapest,201.9,108.6,9.99,17.5,175,1.154,0.533
Hypnagogic Array,Parlallax Garden,Swoop,4,cheapest,151.4,81.5,7.49,13.1,175,0.865,0.400
Hypnagogic Array,Parlallax Garden,Tumble,1,mean,390.6,582.7,27.34,43.8,50,7.813,-3.842
Hypnagogic Array,Parlallax Garden,Tumble,2,mean,195.3,291.4,13.67,21.9,50,3.906,-1.921
Hypnagogic Array,Parlallax Garden,Tumble,3,mean,130.2,194.2,9.11,14.6,50,2.604,-1.281
Hypnagogic Array,Parlallax Garden,Tumble,4,mean,97.7,145.7,6.83,10.9,50,1.953,-0.961
Hypnagogic Array,Parlallax Garden,Tumble,1,cheapest,345.2,325.8,26.98,29.5,50,6.905,0.389
Hypnagogic Array,Parlallax Garden,Tumble,2,cheapest,172.6,162.9,13.49,14.7,50,3.452,0.194
Hypnagogic Array,Parlallax Garden,Tumble,3,cheapest,115.1,108.6,8.99,9.8,50,2.302,0.130
Hypnagogic Array,Parlallax Garden,Tumble,4,cheapest,86.3,81.5,6.75,7.4,50,1.726,0.097
Hypnagogic Array,Parlallax Garden,Zip,1,mean,701.3,582.7,26.90,65.9,100,7.013,1.186
Hypnagogic Array,Parlallax Garden,Zip,2,mean,350.7,291.4,13.45,32.9,100,3.507,0.593
Hypnagogic Array,Parlallax Garden,Zip,3,mean,233.8,194.2,8.97,22.0,100,2.338,0.395
Hypnagogic Array,Parlallax Garden,Zip,4,mean,175.3,145.7,6.73,16.5,100,1.753,0.296
Hypnagogic Array,Parlallax Garden,Zip,1,cheapest,670.1,325.8,26.65,57.0,100,6.701,3.443
Hypnagogic Array,Parlallax Garden,Zip,2,cheapest,335.0,162.9,13.33,28.5,100,3.350,1.721
Hypnagogic Array,Parlallax Garden,Zip,3,cheapest,223.4,108.6,8.88,19.0,100,2.234,1.148
Hypnagogic Array,Parlallax Garden,Zip,4,cheapest,167.5,81.5,6.66,14.3,100,1.675,0.861
Reverie Cluster,Funhouse Stumble,Chonky,1,mean,261.7,515.1,17.42,34.0,50,5.235,-5.066
Reverie Cluster,Funhouse Stumble,Chonky,2,mean,130.9,257.5,8.71,17.0,50,2.617,-2.533
Reverie Cluster,Funhouse Stumble,Chonky,3,mean,87.2,171.7,5.81,11.3,50,1.745,-1.689
Reverie Cluster,Funhouse Stumble,Chonky,4,mean,65.4,128.8,4.35,8.5,50,1.309,-1.267
Reverie Cluster,Funhouse Stumble,Chonky,1,cheapest,261.6,466.4,17.43,33.3,50,5.231,-4.097
Reverie Cluster,Funhouse Stumble,Chonky,2,cheapest,130.8,233.2,8.71,16.6,50,2.616,-2.048
Reverie Cluster,Funhouse Stumble,Chonky,3,cheapest,87.2,155.5,5.81,11.1,50,1.744,-1.366
Reverie Cluster,Funhouse Stumble,Chonky,4,cheapest,65.4,116.6,4.36,8.3,50,1.308,-1.024
Reverie Cluster,Funhouse Stumble,Cruz,1,mean,361.0,515.1,18.16,48.9,50,7.220,-3.081
Reverie Cluster,Funhouse Stumble,Cruz,2,mean,180.5,257.5,9.08,24.5,50,3.610,-1.540
Reverie Cluster,Funhouse Stumble,Cruz,3,mean,120.3,171.7,6.05,16.3,50,2.407,-1.027
Reverie Cluster,Funhouse Stumble,Cruz,4,mean,90.3,128.8,4.54,12.2,50,1.805,-0.770
Reverie Cluster,Funhouse Stumble,Cruz,1,cheapest,350.9,466.4,18.18,44.6,50,7.019,-2.309
Reverie Cluster,Funhouse Stumble,Cruz,2,cheapest,175.5,233.2,9.09,22.3,50,3.509,-1.155
Reverie Cluster,Funhouse Stumble,Cruz,3,cheapest,117.0,155.5,6.06,14.9,50,2.340,-0.770
Reverie Cluster,Funhouse Stumble,Cruz,4,cheapest,87.7,116.6,4.54,11.2,50,1.755,-0.577
Reverie Cluster,Funhouse Stumble,Howler,1,mean,720.1,515.1,17.52,94.3,125,5.760,1.640
Reverie Cluster,Funhouse Stumble,Howler,2,mean,360.0,257.5,8.76,47.2,125,2.880,0.820
Reverie Cluster,Funhouse Stumble,Howler,3,mean,240.0,171.7,5.84,31.4,125,1.920,0.547
Reverie Cluster,Funhouse Stumble,Howler,4,mean,180.0,128.8,4.38,23.6,125,1.440,0.410
Reverie Cluster,Funhouse Stumble,Howler,1,cheapest,709.7,466.4,17.51,89.6,125,5.678,1.947
Reverie Cluster,Funhouse Stumble,Howler,2,cheapest,354.9,233.2,8.76,44.8,125,2.839,0.973
Reverie Cluster,Funhouse Stumble,Howler,3,cheapest,236.6,155.5,5.84,29.9,125,1.893,0.649
Reverie Cluster,Funhouse Stumble,Howler,4,cheapest,177.4,116.6,4.38,22.4,125,1.419,0.487
Reverie Cluster,Funhouse Stumble,Sandwave,1,mean,279.2,515.1,18.39,40.2,75,3.722,-3.145
Reverie Cluster,Funhouse Stumble,Sandwave,2,mean,139.6,257.5,9.20,20.1,75,1.861,-1.573
Reverie Cluster,Funhouse Stumble,Sandwave,3,mean,93.1,171.7,6.13,13.4,75,1.241,-1.048
Reverie Cluster,Funhouse Stumble,Sandwave,4,mean,69.8,128.8,4.60,10.0,75,0.931,-0.786
Reverie Cluster,Funhouse Stumble,Sandwave,1,cheapest,255.4,466.4,18.27,33.0,75,3.405,-2.814
Reverie Cluster,Funhouse Stumble,Sandwave,2,cheapest,127.7,233.2,9.14,16.5,75,1.703,-1.407
Reverie Cluster,Funhouse Stumble,Sandwave,3,cheapest,85.1,155.5,6.09,11.0,75,1.135,-0.938
Reverie Cluster,Funhouse Stumble,Sandwave,4,cheapest,63.8,116.6,4.57,8.2,75,0.851,-0.703
Reverie Cluster,Funhouse Stumble,Squiggle,1,mean,224.7,515.1,18.64,33.5,50,4.495,-5.806
Reverie Cluster,Funhouse Stumble,Squiggle,2,mean,112.4,257.5,9.32,16.8,50,2.247,-2.903
Reverie Cluster,Funhouse Stumble,Squiggle,3,mean,74.9,171.7,6.21,11.2,50,1.498,-1.935
Reverie Cluster,Funhouse Stumble,Squiggle,4,mean,56.2,128.8,4.66,8.4,50,1.124,-1.452
Reverie Cluster,Funhouse Stumble,Squiggle,1,cheapest,197.0,466.4,18.15,26.0,50,3.941,-5.387
Reverie Cluster,Funhouse Stumble,Squiggle,2,cheapest,98.5,233.2,9.07,13.0,50,1.970,-2.694
Reverie Cluster,Funhouse Stumble,Squiggle,3,cheapest,65.7,155.5,6.05,8.7,50,1.314,-1.796
Reverie Cluster,Funhouse Stumble,Squiggle,4,cheapest,49.3,116.6,4.54,6.5,50,0.985,-1.347
Reverie Cluster,Funhouse Stumble,Swoop,1,mean,413.8,515.1,19.24,55.3,175,2.364,-0.579
Reverie Cluster,Funhouse Stumble,Swoop,2,mean,206.9,257.5,9.62,27.7,175,1.182,-0.289
Reverie Cluster,Funhouse Stumble,Swoop,3,mean,137.9,171.7,6.41,18.4,175,0.788,-0.193
Reverie Cluster,Funhouse Stumble,Swoop,4,mean,103.4,128.8,4.81,13.8,175,0.591,-0.145
Reverie Cluster,Funhouse Stumble,Swoop,1,cheapest,402.3,466.4,19.27,51.1,175,2.299,-0.366
Reverie Cluster,Funhouse Stumble,Swoop,2,cheapest,201.2,233.2,9.63,25.5,175,1.150,-0.183
Reverie Cluster,Funhouse Stumble,Swoop,3,cheapest,134.1,155.5,6.42,17.0,175,0.766,-0.122
Reverie Cluster,Funhouse Stumble,Swoop,4,cheapest,100.6,116.6,4.82,12.8,175,0.575,-0.092
Reverie Cluster,Funhouse Stumble,Tumble,1,mean,268.6,515.1,17.67,38.2,50,5.373,-4.928
Reverie Cluster,Funhouse Stumble,Tumble,2,mean,134.3,257.5,8.83,19.1,50,2.686,-2.464
Reverie Cluster,Funhouse Stumble,Tumble,3,mean,89.5,171.7,5.89,12.7,50,1.791,-1.643
Reverie Cluster,Funhouse Stumble,Tumble,4,mean,67.2,128.8,4.42,9.6,50,1.343,-1.232
Reverie Cluster,Funhouse Stumble,Tumble,1,cheapest,246.5,466.4,17.63,31.8,50,4.930,-4.398
Reverie Cluster,Funhouse Stumble,Tumble,2,cheapest,123.3,233.2,8.82,15.9,50,2.465,-2.199
Reverie Cluster,Funhouse Stumble,Tumble,3,cheapest,82.2,155.5,5.88,10.6,50,1.643,-1.466
Reverie Cluster,Funhouse Stumble,Tumble,4,cheapest,61.6,116.6,4.41,8.0,50,1.233,-1.099
Reverie Cluster,Funhouse Stumble,Zip,1,mean,462.0,515.1,17.44,60.6,100,4.620,-0.531
Reverie Cluster,Funhouse Stumble,Zip,2,mean,231.0,257.5,8.72,30.3,100,2.310,-0.265
Reverie Cluster,Funhouse Stumble,Zip,3,mean,154.0,171.7,5.81,20.2,100,1.540,-0.177
Reverie Cluster,Funhouse Stumble,Zip,4,mean,115.5,128.8,4.36,15.1,100,1.155,-0.133
Reverie Cluster,Funhouse Stumble,Zip,1,cheapest,451.0,466.4,17.45,57.3,100,4.510,-0.154
Reverie Cluster,Funhouse Stumble,Zip,2,cheapest,225.5,233.2,8.73,28.7,100,2.255,-0.077
Reverie Cluster,Funhouse Stumble,Zip,3,cheapest,150.3,155.5,5.82,19.1,100,1.503,-0.051
Reverie Cluster,Funhouse Stumble,Zip,4,cheapest,112.7,116.6,4.36,14.3,100,1.127,-0.039
Reverie Cluster,Opalite,Chonky,1,mean,259.9,387.7,17.31,35.9,50,5.198,-2.556
Reverie Cluster,Opalite,Chonky,2,mean,129.9,193.8,8.65,18.0,50,2.599,-1.278
Reverie Cluster,Opalite,Chonky,3,mean,86.6,129.2,5.77,12.0,50,1.733,-0.852
Reverie Cluster,Opalite,Chonky,4,mean,65.0,96.9,4.33,9.0,50,1.299,-0.639
Reverie Cluster,Opalite,Chonky,1,cheapest,252.7,97.6,16.84,31.7,50,5.055,3.103
Reverie Cluster,Opalite,Chonky,2,cheapest,126.4,48.8,8.42,15.8,50,2.527,1.551
Reverie Cluster,Opalite,Chonky,3,cheapest,84.2,32.5,5.61,10.6,50,1.685,1.034
Reverie Cluster,Opalite,Chonky,4,cheapest,63.2,24.4,4.21,7.9,50,1.264,0.776
Reverie Cluster,Opalite,Cruz,1,mean,352.6,387.7,17.99,50.0,50,7.053,-0.701
Reverie Cluster,Opalite,Cruz,2,mean,176.3,193.8,9.00,25.0,50,3.526,-0.351
Reverie Cluster,Opalite,Cruz,3,mean,117.5,129.2,6.00,16.7,50,2.351,-0.234
Reverie Cluster,Opalite,Cruz,4,mean,88.2,96.9,4.50,12.5,50,1.763,-0.175
Reverie Cluster,Opalite,Cruz,1,cheapest,325.1,97.6,17.28,40.7,50,6.503,4.551
Reverie Cluster,Opalite,Cruz,2,cheapest,162.6,48.8,8.64,20.4,50,3.251,2.275
Reverie Cluster,Opalite,Cruz,3,cheapest,108.4,32.5,5.76,13.6,50,2.168,1.517
Reverie Cluster,Opalite,Cruz,4,cheapest,81.3,24.4,4.32,10.2,50,1.626,1.138
Reverie Cluster,Opalite,Howler,1,mean,709.6,387.7,17.38,97.1,125,5.676,2.575
Reverie Cluster,Opalite,Howler,2,mean,354.8,193.8,8.69,48.5,125,2.838,1.287
Reverie Cluster,Opalite,Howler,3,mean,236.5,129.2,5.79,32.4,125,1.892,0.858
Reverie Cluster,Opalite,Howler,4,mean,177.4,96.9,4.34,24.3,125,1.419,0.644
Reverie Cluster,Opalite,Howler,1,cheapest,675.1,97.6,16.86,84.5,125,5.401,4.620
Reverie Cluster,Opalite,Howler,2,cheapest,337.6,48.8,8.43,42.2,125,2.700,2.310
Reverie Cluster,Opalite,Howler,3,cheapest,225.0,32.5,5.62,28.2,125,1.800,1.540
Reverie Cluster,Opalite,Howler,4,cheapest,168.8,24.4,4.21,21.1,125,1.350,1.155
Reverie Cluster,Opalite,Sandwave,1,mean,264.1,387.7,18.11,44.6,75,3.522,-1.647
Reverie Cluster,Opalite,Sandwave,2,mean,132.1,193.8,9.06,22.3,75,1.761,-0.824
Reverie Cluster,Opalite,Sandwave,3,mean,88.0,129.2,6.04,14.9,75,1.174,-0.549
Reverie Cluster,Opalite,Sandwave,4,mean,66.0,96.9,4.53,11.2,75,0.880,-0.412
Reverie Cluster,Opalite,Sandwave,1,cheapest,215.8,97.6,17.12,27.1,75,2.877,1.576
Reverie Cluster,Opalite,Sandwave,2,cheapest,107.9,48.8,8.56,13.5,75,1.439,0.788
Reverie Cluster,Opalite,Sandwave,3,cheapest,71.9,32.5,5.71,9.0,75,0.959,0.525
Reverie Cluster,Opalite,Sandwave,4,cheapest,54.0,24.4,4.28,6.8,75,0.719,0.394
Reverie Cluster,Opalite,Squiggle,1,mean,210.9,387.7,18.37,38.8,50,4.218,-3.536
Reverie Cluster,Opalite,Squiggle,2,mean,105.5,193.8,9.19,19.4,50,2.109,-1.768
Reverie Cluster,Opalite,Squiggle,3,mean,70.3,129.2,6.12,12.9,50,1.406,-1.179
Reverie Cluster,Opalite,Squiggle,4,mean,52.7,96.9,4.59,9.7,50,1.055,-0.884
Reverie Cluster,Opalite,Squiggle,1,cheapest,162.6,97.6,17.15,20.4,50,3.253,1.301
Reverie Cluster,Opalite,Squiggle,2,cheapest,81.3,48.8,8.58,10.2,50,1.626,0.650
Reverie Cluster,Opalite,Squiggle,3,cheapest,54.2,32.5,5.72,6.8,50,1.084,0.434
Reverie Cluster,Opalite,Squiggle,4,cheapest,40.7,24.4,4.29,5.1,50,0.813,0.325
Reverie Cluster,Opalite,Swoop,1,mean,402.4,387.7,18.99,58.9,175,2.300,0.084
Reverie Cluster,Opalite,Swoop,2,mean,201.2,193.8,9.50,29.4,175,1.150,0.042
Reverie Cluster,Opalite,Swoop,3,mean,134.1,129.2,6.33,19.6,175,0.767,0.028
Reverie Cluster,Opalite,Swoop,4,mean,100.6,96.9,4.75,14.7,175,0.575,0.021
Reverie Cluster,Opalite,Swoop,1,cheapest,360.0,97.6,17.92,45.1,175,2.057,1.500
Reverie Cluster,Opalite,Swoop,2,cheapest,180.0,48.8,8.96,22.5,175,1.029,0.750
Reverie Cluster,Opalite,Swoop,3,cheapest,120.0,32.5,5.97,15.0,175,0.686,0.500
Reverie Cluster,Opalite,Swoop,4,cheapest,90.0,24.4,4.48,11.3,175,0.514,0.375
Reverie Cluster,Opalite,Tumble,1,mean,256.8,387.7,17.60,42.7,50,5.136,-2.618
Reverie Cluster,Opalite,Tumble,2,mean,128.4,193.8,8.80,21.3,50,2.568,-1.309
Reverie Cluster,Opalite,Tumble,3,mean,85.6,129.2,5.87,14.2,50,1.712,-0.873
Reverie Cluster,Opalite,Tumble,4,mean,64.2,96.9,4.40,10.7,50,1.284,-0.655
Reverie Cluster,Opalite,Tumble,1,cheapest,213.7,97.6,16.96,26.8,50,4.274,2.322
Reverie Cluster,Opalite,Tumble,2,cheapest,106.9,48.8,8.48,13.4,50,2.137,1.161
Reverie Cluster,Opalite,Tumble,3,cheapest,71.2,32.5,5.65,8.9,50,1.425,0.774
Reverie Cluster,Opalite,Tumble,4,cheapest,53.4,24.4,4.24,6.7,50,1.069,0.581
Reverie Cluster,Opalite,Zip,1,mean,453.8,387.7,17.34,64.0,100,4.538,0.661
Reverie Cluster,Opalite,Zip,2,mean,226.9,193.8,8.67,32.0,100,2.269,0.331
Reverie Cluster,Opalite,Zip,3,mean,151.3,129.2,5.78,21.3,100,1.513,0.220
Reverie Cluster,Opalite,Zip,4,mean,113.5,96.9,4.33,16.0,100,1.135,0.165
Reverie Cluster,Opalite,Zip,1,cheapest,422.2,97.6,16.85,52.8,100,4.222,3.246
Reverie Cluster,Opalite,Zip,2,cheapest,211.1,48.8,8.43,26.4,100,2.111,1.623
Reverie Cluster,Opalite,Zip,3,cheapest,140.7,32.5,5.62,17.6,100,1.407,1.082
Reverie Cluster,Opalite,Zip,4,cheapest,105.5,24.4,4.21,13.2,100,1.055,0.811
Fugue Frontier,Rooftop Hop,Chonky,1,mean,262.0,401.0,17.47,34.1,50,5.240,-2.780
Fugue Frontier,Rooftop Hop,Chonky,2,mean,131.0,200.5,8.73,17.1,50,2.620,-1.390
Fugue Frontier,Rooftop Hop,Chonky,3,mean,87.3,133.7,5.82,11.4,50,1.747,-0.927
Fugue Frontier,Rooftop Hop,Chonky,4,mean,65.5,100.3,4.37,8.5,50,1.310,-0.695
Fugue Frontier,Rooftop Hop,Chonky,1,cheapest,261.5,292.8,17.47,32.9,50,5.231,-0.625
Fugue Frontier,Rooftop Hop,Chonky,2,cheapest,130.8,146.4,8.73,16.5,50,2.615,-0.313
Fugue Frontier,Rooftop Hop,Chonky,3,cheapest,87.2,97.6,5.82,11.0,50,1.744,-0.208
Fugue Frontier,Rooftop Hop,Chonky,4,cheapest,65.4,73.2,4.37,8.2,50,1.308,-0.156
Fugue Frontier,Rooftop Hop,Cruz,1,mean,354.1,401.0,18.25,48.1,50,7.082,-0.938
Fugue Frontier,Rooftop Hop,Cruz,2,mean,177.1,200.5,9.12,24.1,50,3.541,-0.469
Fugue Frontier,Rooftop Hop,Cruz,3,mean,118.0,133.7,6.08,16.0,50,2.361,-0.313
Fugue Frontier,Rooftop Hop,Cruz,4,mean,88.5,100.3,4.56,12.0,50,1.771,-0.235
Fugue Frontier,Rooftop Hop,Cruz,1,cheapest,343.9,292.8,18.25,43.2,50,6.878,1.022
Fugue Frontier,Rooftop Hop,Cruz,2,cheapest,172.0,146.4,9.12,21.6,50,3.439,0.511
Fugue Frontier,Rooftop Hop,Cruz,3,cheapest,114.6,97.6,6.08,14.4,50,2.293,0.341
Fugue Frontier,Rooftop Hop,Cruz,4,cheapest,86.0,73.2,4.56,10.8,50,1.720,0.256
Fugue Frontier,Rooftop Hop,Howler,1,mean,712.8,401.0,17.54,93.2,125,5.702,2.494
Fugue Frontier,Rooftop Hop,Howler,2,mean,356.4,200.5,8.77,46.6,125,2.851,1.247
Fugue Frontier,Rooftop Hop,Howler,3,mean,237.6,133.7,5.85,31.1,125,1.901,0.831
Fugue Frontier,Rooftop Hop,Howler,4,mean,178.2,100.3,4.38,23.3,125,1.426,0.623
Fugue Frontier,Rooftop Hop,Howler,1,cheapest,701.8,292.8,17.51,87.9,125,5.614,3.272
Fugue Frontier,Rooftop Hop,Howler,2,cheapest,350.9,146.4,8.75,44.0,125,2.807,1.636
Fugue Frontier,Rooftop Hop,Howler,3,cheapest,233.9,97.6,5.84,29.3,125,1.871,1.091
Fugue Frontier,Rooftop Hop,Howler,4,cheapest,175.4,73.2,4.38,22.0,125,1.404,0.818
Fugue Frontier,Rooftop Hop,Sandwave,1,mean,257.4,401.0,18.24,41.9,75,3.432,-1.915
Fugue Frontier,Rooftop Hop,Sandwave,2,mean,128.7,200.5,9.12,21.0,75,1.716,-0.958
Fugue Frontier,Rooftop Hop,Sandwave,3,mean,85.8,133.7,6.08,14.0,75,1.144,-0.638
Fugue Frontier,Rooftop Hop,Sandwave,4,mean,64.4,100.3,4.56,10.5,75,0.858,-0.479
Fugue Frontier,Rooftop Hop,Sandwave,1,cheapest,229.0,292.8,17.99,28.8,75,3.053,-0.851
Fugue Frontier,Rooftop Hop,Sandwave,2,cheapest,114.5,146.4,9.00,14.4,75,1.527,-0.425
Fugue Frontier,Rooftop Hop,Sandwave,3,cheapest,76.3,97.6,6.00,9.6,75,1.018,-0.284
Fugue Frontier,Rooftop Hop,Sandwave,4,cheapest,57.2,73.2,4.50,7.2,75,0.763,-0.213
Fugue Frontier,Rooftop Hop,Squiggle,1,mean,203.2,401.0,18.45,36.0,50,4.064,-3.957
Fugue Frontier,Rooftop Hop,Squiggle,2,mean,101.6,200.5,9.23,18.0,50,2.032,-1.979
Fugue Frontier,Rooftop Hop,Squiggle,3,mean,67.7,133.7,6.15,12.0,50,1.355,-1.319
Fugue Frontier,Rooftop Hop,Squiggle,4,mean,50.8,100.3,4.61,9.0,50,1.016,-0.989
Fugue Frontier,Rooftop Hop,Squiggle,1,cheapest,173.1,292.8,18.02,21.9,50,3.461,-2.395
Fugue Frontier,Rooftop Hop,Squiggle,2,cheapest,86.5,146.4,9.01,10.9,50,1.731,-1.198
Fugue Frontier,Rooftop Hop,Squiggle,3,cheapest,57.7,97.6,6.01,7.3,50,1.154,-0.798
Fugue Frontier,Rooftop Hop,Squiggle,4,cheapest,43.3,73.2,4.51,5.5,50,0.865,-0.599
Fugue Frontier,Rooftop Hop,Swoop,1,mean,404.8,401.0,19.37,56.5,175,2.313,0.022
Fugue Frontier,Rooftop Hop,Swoop,2,mean,202.4,200.5,9.68,28.2,175,1.157,0.011
Fugue Frontier,Rooftop Hop,Swoop,3,mean,134.9,133.7,6.46,18.8,175,0.771,0.007
Fugue Frontier,Rooftop Hop,Swoop,4,mean,101.2,100.3,4.84,14.1,175,0.578,0.005
Fugue Frontier,Rooftop Hop,Swoop,1,cheapest,389.8,292.8,19.37,48.9,175,2.227,0.554
Fugue Frontier,Rooftop Hop,Swoop,2,cheapest,194.9,146.4,9.68,24.5,175,1.114,0.277
Fugue Frontier,Rooftop Hop,Swoop,3,cheapest,129.9,97.6,6.46,16.3,175,0.742,0.185
Fugue Frontier,Rooftop Hop,Swoop,4,cheapest,97.4,73.2,4.84,12.2,175,0.557,0.139
Fugue Frontier,Rooftop Hop,Tumble,1,mean,250.6,401.0,17.76,40.3,50,5.013,-3.008
Fugue Frontier,Rooftop Hop,Tumble,2,mean,125.3,200.5,8.88,20.1,50,2.506,-1.504
Fugue Frontier,Rooftop Hop,Tumble,3,mean,83.5,133.7,5.92,13.4,50,1.671,-1.003
Fugue Frontier,Rooftop Hop,Tumble,4,mean,62.7,100.3,4.44,10.1,50,1.253,-0.752
Fugue Frontier,Rooftop Hop,Tumble,1,cheapest,225.0,292.8,17.68,28.3,50,4.499,-1.357
Fugue Frontier,Rooftop Hop,Tumble,2,cheapest,112.5,146.4,8.84,14.2,50,2.250,-0.678
Fugue Frontier,Rooftop Hop,Tumble,3,cheapest,75.0,97.6,5.89,9.4,50,1.500,-0.452
Fugue Frontier,Rooftop Hop,Tumble,4,cheapest,56.2,73.2,4.42,7.1,50,1.125,-0.339
Fugue Frontier,Rooftop Hop,Zip,1,mean,453.0,401.0,17.50,62.2,100,4.530,0.520
Fugue Frontier,Rooftop Hop,Zip,2,mean,226.5,200.5,8.75,31.1,100,2.265,0.260
Fugue Frontier,Rooftop Hop,Zip,3,mean,151.0,133.7,5.83,20.7,100,1.510,0.173
Fugue Frontier,Rooftop Hop,Zip,4,mean,113.3,100.3,4.38,15.5,100,1.133,0.130
Fugue Frontier,Rooftop Hop,Zip,1,cheapest,438.8,292.8,17.50,55.1,100,4.388,1.460
Fugue Frontier,Rooftop Hop,Zip,2,cheapest,219.4,146.4,8.75,27.5,100,2.194,0.730
Fugue Frontier,Rooftop Hop,Zip,3,cheapest,146.3,97.6,5.83,18.4,100,1.463,0.487
Fugue Frontier,Rooftop Hop,Zip,4,cheapest,109.7,73.2,4.37,13.8,100,1.097,0.365
```

</details>
