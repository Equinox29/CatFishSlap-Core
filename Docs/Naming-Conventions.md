# Naming conventions

- Name new assemblies for a stable responsibility, such as `CatFishSlap.Networking`, `CatFishSlap.Gameplay.Fish`, or `CatFishSlap.UI`, not a delivery phase. Existing public `CatFishSlap.Phase*` C# namespaces remain until a separately tested compatibility migration.
- Use feature-first folders (`Networking`, `Gameplay/RPS`, `Gameplay/MatchFlow`, `Gameplay/Fish`, `Gameplay/Slap`, `Gameplay/Match`, `UI`, `Data`, `Core`, `Tests`) and place editor-only code under an `Editor` folder.
- Put test classes and their `TestAssemblies` definitions under `Assets/Tests`. Keep runtime implementations in their owning feature assembly; test-only player probes may stay beside those implementations when guarded by `CFS_MULTIPLAYER_TEST`.
- Before moving a C# file, check its nearest `.asmdef` or `.asmref` and its consumers. Prefer the current feature assembly over a cosmetically matching folder that would change compilation or create a circular reference.
- Do not create empty category folders ahead of actual assets. The retained empty `Art`, `Audio`, `Materials`, and `Resources` folders are optional entry points, not missing game systems.
- Name a rule or state class by its gameplay responsibility (`FishMatch`, `SlapRound`, `BestOfThree`), and match a C# file's name to its primary class.
- Keep Unity `.meta` files paired with their assets and never regenerate a GUID to accomplish a rename or move.
- Use `Assets/Scenes/MultiplayerGame.unity` for the current playable scene and `Assets/Scenes/Development` for retained prototypes. The playable menu is embedded, so no `MainMenu.unity` exists.
- Name test players `CatFishSlapProbe.exe` and the regular player `CatFishSlap.exe`; never ship a `CFS_MULTIPLAYER_TEST` build as the playable release.
- Derive project paths from the script directory or Unity's project path. Store generated builds, test reports, and logs under the parent `C:\Projects\CatFishSlap`, not under `Game`.
