# CatFishSlap

The authoritative Unity project is `C:\Projects\CatFishSlap\Game`. Open that **Game** directory in Unity Hub with Unity 6000.3.23f1. The workspace parent, `C:\Projects\CatFishSlap`, holds builds, test results, logs, backups, and the one-PC launcher; it is not a Unity project. The former `C:\Projects\CatFishSlap-Core` was removed in Phase 5.6 after its non-cache contents were archived under `Backups`.

The current playable scene is `Assets/Scenes/MultiplayerGame.unity`. Its menu is part of that scene. Earlier scenes are retained under `Assets/Scenes/Development`. Netcode for GameObjects 2.13.3 and Unity Transport 2.7.4 are pinned in `Packages/manifest.json`.

## Play on one PC

For **Player vs Bot**, launch `C:\Projects\CatFishSlap\Builds\Windows\CatFishSlap.exe` once and choose Easy, Normal, or Hard under **Player vs Bot**. You play as Player 1; the bot is Player 2. No second window or external service is needed. **New Match** resets the best-of-three, and **Return to Menu** ends the local session.

Double-click `C:\Projects\CatFishSlap\Playtest-CatFishSlap.bat`. It launches two independent, windowed players from `Builds\Windows\CatFishSlap.exe`. Click **Host Game** in one window, then **Join Game** in the other using `127.0.0.1`. Both should show two connected players. Player logs go to `Logs\Playtests`.

If the executable is missing or stale, close Unity and run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Projects\CatFishSlap\Game\Tools\launch-local-playtest.ps1 -Build`. You can also build from **CatFishSlap > Playtest > Build Playable Windows Game** in Unity. Keep the executable with its adjacent `_Data` directory. For the full gameplay checklist, see `Docs/Phase5-Manual-Playtest.md`.

## Development and verification

Source and tests are feature-organized under `Assets/Networking`, `Assets/Gameplay`, `Assets/UI`, `Assets/Core`, `Assets/Data`, and `Assets/Tests`. `Assets/Tests` contains test code only; live gameplay rules are in the feature folders. Some empty asset folders are retained as optional placeholders. `Docs/Editing-Guide.md` points to the main rules and assets. `Docs/Asset-Organization-Audit.md` inventories the actual Unity folders and explains the Phase 5.7 cleanup; `Docs/Project-Architecture.md`, `Docs/Naming-Conventions.md`, and `Docs/Migration-Report.md` provide the architecture and migration context.

Builds live in `Builds\Windows` outside **Game**. Unity test XML goes to `TestResults\EditMode` and `TestResults\PlayMode`; independent-process reports go to `TestResults\Multiplayer`; Editor/build logs go to `Logs`. Run the localhost regression scripts from `Game\Tools`: `test-networking.ps1`, `test-rps.ps1`, `test-fish.ps1`, and `test-match.ps1`. The Match runner includes consecutive Slap and best-of-three checks. Probe executables under `Builds\Windows\Probes` are test-only; never ship one as the regular player.

The previous chronological README is preserved in `Docs/Legacy-Development-Notes.md`; its old paths and test evidence describe the archived development checkout, not the post-migration verification. See `Docs/Migration-Report.md` for the mapping and current evidence.

`Docs/Phase6-Bots-And-Simulation.md` documents bot behavior, deterministic simulation commands, safety budgets, and the distinction between simulated rules and real multiplayer probes.

This prototype uses direct IP and UDP port 7777. Same-PC localhost and LAN-IP checks do not establish two-PC firewall or network compatibility. It has no Relay, Lobby, account identity, host migration, or Internet security layer.
