# Multiplayer & competitive modes

## Purpose
Local multiplayer for 1–4 players on one screen. Co-op shares one session with continues; VERSUS has two competitive modes with no respawns and a scored result.

## Owning code
| File | Responsibility |
|---|---|
| `Managers/GameMode.cs` | `GameMode` {Coop, CompetitiveElimination, CompetitiveMotif}, `MatchEndReason` {LastShipStanding, MotifComplete, AllEliminated} |
| `Managers/StartIntent.cs` | VERSUS choice → session mode (`VersusMinPlayers` 2) |
| `Managers/SessionStateCoordinator.cs` | Players, mode, `AliveCount`, `TryBeginMatchEnd`, out-of-energy game-over gate |
| `Managers/GameFlowManager.MatchEnd.cs` | `CheckCompetitiveMatchEnd`, `BeginCompetitiveMatchEnd`, hiding gameplay visuals |
| `Managers/CompetitiveScoring.cs` | Stateless scoring; every entry point no-ops outside competitive modes |
| `Music/InstrumentTrack.CompetitiveScoring.cs` | Per-burst discovery multiplier holder and collectors |
| `UI/PlayerStatsTracking.cs`, `PlayerStats.cs` | Per-player totals (survive respawns), HUD |
| `UI/MatchResultsPanel.cs`, `VehicleResultView.cs` | Results screen |
| `UI/PlayerSelect.cs`, `UI/Hangar.cs`, `UI/VehicleStatDisplay.cs` | Ship select; DontDestroyOnLoad ship roster; 4-stat radar |
| `Managers/TrackSelectionJoinController.cs` | Joining (see [input.md](input.md)) |
| `Input/LocalPlayer.ConfirmFlow.cs` | Continue window; competitive players are permanently out after dying |

## Modes
- **Coop:** shared session. A dead ship is used up for the session (`Hangar`); with 2+ players a 30 s window opens to pick another. Game over when every player is out of energy.
- **CompetitiveElimination (Survival):** no respawn; the match ends when one ship is left.
- **CompetitiveMotif (Score):** no respawn; ends when the motif completes (the bridge shows results after the spin-off instead of path choice) or everyone is dead. No record vault.
- Points: notes collected × `pointsPerNote`, with a discovery multiplier for the player who captured the burst's node.

## Lifecycle
1. VERSUS on the title menu (needs 2+ usable pads) → `StartIntent.Set(Versus, mode)`; re-applied when TrackSelection loads.
2. Every multiplayer session runs the control sandbox first.
3. During play, `CompetitiveScoring` credits collects; `PlayerStatsTracking` keeps totals.
4. `CheckCompetitiveMatchEnd` → `BeginCompetitiveMatchEnd(reason)` (guarded by `TryBeginMatchEnd`) → freeze gameplay (`BridgeFlow.FreezeGameplayForMatchEnd`) → `MatchResultsPanel`. In CompetitiveMotif, `BeginMotifBridge` passes `endMatch` so results follow the spin-off.

## Config & tuning
- `GameFlowManager` → Competitive Mode: `pointsPerNote` (1), `discoveryMultiplier` (2) in Main.unity.
- Ship stats: `ShipMusicalProfile` per ship.

## Open items
- `Hangar` hands `planeSelection` to the surviving singleton; it's re-resolved on scene load.
- History: [SETTINGS_AUDIT.md](../audits/SETTINGS_AUDIT.md).

---
Last verified against code: 2026-12-08 (6a6e1e2c).
