# Phase 6: Bots and Simulation

## Player vs Bot

Open `Assets/Scenes/MultiplayerGame.unity` or launch the regular Windows build. The menu retains the Player vs Player Host/Join controls and adds a Player vs Bot difficulty row. The human is Player 1. Player 2 is a server-side bot within the local NGO host; it does not occupy a network client slot. Remote clients are rejected from bot sessions. Easy is random legal play, Normal uses simple weight/HP heuristics, and Hard adds threshold and survival priorities. Each policy receives only its own private RPS/Fish cards and public match state. All bot actions pass the same controller phase and ownership checks as player actions.

The bot handles RPS, Buff/Debuff, Pufferfish, Slap attack/defense, result acknowledgments, and round continuation. New Match remains a human action. Returning to the menu shuts down the local session. Normal PvP networking and its private RPCs remain in place.

## Simulation

`MatchSimulation` drives the production `RpsRules`, `FishMatch`, `SlapRound`, and `BestOfThree` classes without GameObjects, animations, RPCs, or simulated network transports. Each match has fresh state and seeded `System.Random` streams for starting/replacement cards, Fish draws and Wild Snake theft, and bot actions. A match passes only after two round wins. Turn and Slap budgets mark unfinished matches as `STALLED`; exceptions and invariant violations are `FAIL`.

Close the Unity Editor before running headlessly. From `C:\Projects\CatFishSlap\Game`:

```powershell
unity run . --timeout 600 -- -nographics -executeMethod CatFishSlap.Phase2.Editor.SimulationRunner.Run -cfs-sim-count 1000 -cfs-sim-seed 620000
unity run . --timeout 600 -- -nographics -executeMethod CatFishSlap.Phase2.Editor.SimulationRunner.Run -cfs-sim-count 10000 -cfs-sim-seed 700000
unity run . --timeout 600 -- -nographics -executeMethod CatFishSlap.Phase2.Editor.SimulationRunner.Run -cfs-sim-replay 620000 -cfs-sim-difficulty Easy
```

`-cfs-sim-max-turns` and `-cfs-sim-max-slaps` override the default budgets of 256 turns per round and 16 Slaps per turn. A replay must use the seed **and** difficulty recorded for the original match. The count-specific JSON summary, per-match CSV, and failure JSON are under `C:\Projects\CatFishSlap\TestResults\Simulation`; readable summaries are under `C:\Projects\CatFishSlap\Logs\Simulation`. Failed seeds also get a full event trace with the last phase, round, turn, HP, and weights.

The simulator checks legal owned cards and decisions, RPS modifiers, Fish ownership and public totals, HP bounds, three-step Slap resolution, attacker-only reset, score/round validity, and terminal best-of-three state. It does not prove UI behavior, NGO transport, or network privacy. Those are covered separately by the PlayMode test and independent Windows probe scripts in `Tools`.

## Phase 6 verification

- EditMode and PlayMode NUnit reports: `C:\Projects\CatFishSlap\TestResults\Phase6`.
- Live Networking, RPS, Fish, and Match probe reports: `C:\Projects\CatFishSlap\TestResults\Multiplayer`.
- Regular graphical build: `C:\Projects\CatFishSlap\Builds\Windows\CatFishSlap.exe` with its adjacent `_Data` directory.
- The `CFS_MULTIPLAYER_TEST` define is used only for development probe builds, never for the regular player.

Random policy-vs-policy results are descriptive balance observations, not proof of fairness or a reason to rebalance automatically. Two-PC and Internet/Relay play remain outside Phase 6 verification.
