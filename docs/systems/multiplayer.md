# Multiplayer & competitive modes

## Purpose
Local multiplayer for 1–4 players on one screen. Co-op shares one session with continues; VERSUS has two competitive modes with no respawns and a scored result. Competitive rules need 2+ players.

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
| `UI/MatchResultsPanel.cs`, `VehicleResultView.cs` | Results screen + end-of-match menu |
| `Managers/GameFlowManager.Rematch.cs`, `VersusRematch.cs` | Retry / New Motif rematch flow |
| `UI/PlayerSelect.cs`, `UI/Hangar.cs`, `UI/VehicleStatDisplay.cs` | Ship select; DontDestroyOnLoad ship roster; 4-stat radar |
| `Managers/TrackSelectionJoinController.cs` | Joining (see [input.md](input.md)) |
| `Input/LocalPlayer.ConfirmFlow.cs` | Continue window; competitive players are permanently out after dying |

## Modes
- **Coop:** shared session. A dead ship is used up for the session (`Hangar`); with 2+ players a 30 s window opens to pick another. Game over when every player is out of energy.
- **CompetitiveElimination (Survival):** no respawn; the match ends when one ship is left.
- **CompetitiveMotif (Score):** a dry tank stuns the ship while it refills instead of eliminating it ([vehicle-energy.md](vehicle-energy.md)), so every ship finishes. Ends when the motif completes; the bridge shows results after the spin-off instead of path choice.
- **Both VERSUS modes** ignore Options → Modifiers and have no record vault.
- Points: notes collected × `pointsPerNote`, with a discovery multiplier for the player who captured the burst's node.

## Lifecycle
1. VERSUS on the title menu (needs 2+ usable pads) → `StartIntent.Set(Versus, mode)`; re-applied when TrackSelection loads.
2. Every multiplayer session runs the control sandbox first.
3. During play, `CompetitiveScoring` credits collects; `PlayerStatsTracking` keeps totals.
4. `CheckCompetitiveMatchEnd` → `BeginCompetitiveMatchEnd(reason)` (guarded by `TryBeginMatchEnd`) → freeze gameplay (`BridgeFlow.FreezeGameplayForMatchEnd`) → `MatchResultsPanel`. In CompetitiveMotif, `BeginMotifBridge` passes `endMatch` so results follow the spin-off.
5. **End-of-match menu (12-21).** A press on the results opens a `ModalMenu` with three options (`GameFlowManager.Rematch.cs`). **Retry** replays the motif the match started on (`VersusRematch`, captured in track setup). **New Motif** loads Main with the players kept: `MainMenu` skips the title and opens the carousel, and its confirm calls `BeginRematchFromCarousel`; Back destroys the players and shows the title. New Motif is shown only when saved rings exist. **Main Menu** is `QuitToSelection`. Retry and New Motif keep players, ships, colours, groove styles and the mode, and skip join, ship select and the sandbox. `PrepareRematch` aborts session coroutines, clears scene refs (`SceneFlowCoordinator.ResetForRematch`), resets the Hangar and re-claims each player's ship, then calls `LocalPlayer.PrepareForRematch`. That destroys the old ship child, clears launch, elimination and input-lock state, and zeroes `PlayerStatsTracking.ResetCompetitive`. The ship name is cached on `LocalPlayer` (`_shipName`) because the PlayerSelect dies with TrackSelection.

## Config & tuning
- `GameFlowManager` → Competitive Mode: `pointsPerNote` (1), `discoveryMultiplier` (2) in Main.unity.
- Ship stats: `ShipMusicalProfile` per ship.

## Open items
- `Hangar` hands `planeSelection` to the surviving singleton; it's re-resolved on scene load.
- History: [SETTINGS_AUDIT.md](../audits/SETTINGS_AUDIT.md).

---
Last verified against code: 2026-12-26 (d06ec808 + working tree).
