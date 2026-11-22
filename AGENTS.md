# CatFishSlap (Unity)

Unity 6000.3.23f1 project; open this `Game` folder in Unity Hub. Netcode for GameObjects 2.13.3 and Unity Transport 2.7.4 are pinned in `Packages/manifest.json`. Playable scene: `Assets/Scenes/MultiplayerGame.unity`.

## Where things live

`Docs/Editing-Guide.md` maps every rule to its source file (RPS, Fish, Slap, match flow, networking, UI); read it before changing gameplay. `Docs/Naming-Conventions.md` covers assemblies and folders.

## Commands

- Playtest: `C:\Projects\CatFishSlap\Playtest-CatFishSlap.bat` (two windows, Host/Join on 127.0.0.1).
- Rebuild the Windows player (Unity closed): `powershell -NoProfile -ExecutionPolicy Bypass -File Tools\launch-local-playtest.ps1 -Build`.
- Regression probes: `Tools\test-networking.ps1`, `test-rps.ps1`, `test-fish.ps1`, `test-match.ps1` (need probe builds in `..\Builds\Windows\Probes`).

## Rules

- Keep and move `.meta` files with their assets; never delete a `.meta` alone.
- Feature-first folders and assemblies (`CatFishSlap.Gameplay.Fish`, `CatFishSlap.Networking`, ...). Check the nearest `.asmdef` before moving a C# file.
- Gameplay rules live in feature folders; `Assets/Tests` holds test code only. Test-only hooks stay behind `CFS_MULTIPLAYER_TEST`.
- The server is authoritative: validate every client RPC on the server.
- Never edit or read `Library/`, `Logs/`, `UserSettings/`, `Builds/` or `TestResults/`.
- Unity must be closed for batchmode builds and tests; say so instead of forcing it.
