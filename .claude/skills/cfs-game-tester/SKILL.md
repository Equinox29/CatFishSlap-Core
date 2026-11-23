---
name: cfs-game-tester
description: Test CatFishSlap: choose and run the right EditMode, PlayMode, multiplayer-probe and manual playtest checks, write new tests, hunt bugs and edge cases, and report honestly. Use when asked to test, QA, verify, regression-check or "try to break" the game.
---

# CatFishSlap game tester

## Rules
- **Report only what you actually ran and saw.** Never claim a test passed, a feature works, or a manual/device test happened when it did not. Audio quality and "feel" cannot be judged by tools.
- **Unity must be closed** for batchmode builds and tests. If the editor is open, say so rather than forcing it.
- Do not read `Library/`, `Logs/`, `UserSettings/`, `Builds/`, `TestResults/` except to diagnose a specific failure (then read only the relevant log file). Trim output to failures and the summary.
- Port 7777 is shared: close old game windows and Unity play sessions before a networked run.

## Verification ladder (cheapest first)
1. **EditMode (pure rules)** in `Assets/Tests/*/Editor`: `RpsRulesTests`, `FishMatchTests`, `SlapMatchTests`, `ConnectionPolicyTests`, `BotSimulationTests`.
2. **PlayMode UI** in `Assets/Tests/UI/PlayMode`: `PlayableSceneTests`, `AudioPresentationTests` (scene `MultiplayerGame`).
3. **Multiplayer probes** (need probe builds in `..\Builds\Windows\Probes`): `Tools\test-networking.ps1`, `test-rps.ps1`, `test-fish.ps1`, `test-match.ps1`. Each writes a named result per check under `TestResults\Multiplayer`, with `NOT TESTED` for anything that did not run. **Caveat:** `test-fish.ps1` and `test-match.ps1` queue forced fish draws, but the pond system now consumes draws when filling 8 slots and `GameplayProbe.cs` has no pond-pick command, so they may be stale. Establish a fresh baseline before trusting a pass or fail. Also: older reported results (Oct 15 Phase 5.7: EditMode 86/86; Nov 16: PlayMode 30/30) are history, not a current baseline.
4. **Manual two-window playtest:** `Playtest-CatFishSlap.bat` with the checklist in `Docs/Phase5-Manual-Playtest.md`. Use the regular build, not a Probe build (probes include test hooks).
5. **Build check:** `powershell -NoProfile -ExecutionPolicy Bypass -File Tools\launch-local-playtest.ps1 -Build` (Unity closed).

Pick the lowest rung that proves the change; go up for networking, UI or build-affecting changes.

## What to try to break (test ideas)
- **Rules:** RPS tie by symbol and material; modifiers (Copper 3, Iron 2, Gold 1); Debuff with 0-weight opponent; Wild Snake with empty/non-empty opponent collection; Pufferfish on either player and at 1 HP (mid-draw knockout); Golden Glow at full vs. missing HP; Tail Splash cap at threshold; both players over threshold (higher weight attacks; equal weight -> RPS winner -> player 1); second Slap after a fully blocked first; round/match end exactly at 2 wins.
- **Network/validation:** wrong phase, stale turn/slap/round id, card not in hand, duplicate lock, spoofed player, invalid direction values, slot out of range or already taken, third client (rejected), disconnect mid-selection / mid-pond / mid-Slap / at result, reconnect -> fresh match, host exit.
- **Timers:** Slap timeout fills a random pattern; Ink penalty reduces the next Slap time; pond pick timeout auto-picks; window focus loss does not pause the host timer.
- **UI:** each phase at 940x800 and 1920x1080; no text clipping; buttons enable/disable correctly; rematch flow.
- **Bots:** all difficulties finish a match; `MatchSimulation` many seeds for no exceptions and no stuck phases.

## Writing a new test
- Pure rule bug -> add an EditMode test that first fails, then passes after the fix. Use seeded `System.Random` or the `drawOverride`/`forcedDraws` hooks so it is deterministic.
- Test code lives only in `Assets/Tests`; test-only hooks stay behind `CFS_MULTIPLAYER_TEST`.

## Bug report format
Title; build (regular or probe) and commit; exact steps; expected vs actual; frequency; relevant `[CFS-*]` log lines (`[CFS-RPS]`, `[CFS-FISH]`, `[CFS-POND]`, `[CFS-SLAP]`, `[CFS-MATCH]`); suspected file; severity. End every test report with a list of what was **not** tested.
