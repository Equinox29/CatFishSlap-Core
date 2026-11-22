# Asset organization audit

Date: 2026-10-15. Project: `C:\Projects\CatFishSlap\Game` (Unity 6000.3.23f1). Counts below exclude `.meta` files and refer to direct files in a folder unless noted. The pre-cleanup `Assets` tree had 57 subdirectories and 70 meaningful files: 35 `.cs`, 15 `.asmdef`, 2 `.asmref`, 8 `.asset`, 8 `.unity`, 1 `.inputactions`, and 1 `.scenetemplate`.

## Before cleanup

```text
Assets/
  Art/  Audio/  Materials/  Resources/                 [empty]
  Core/Scripts/Data/                                   CardData.cs
  Core/Scripts/{Controllers,Managers,UI}/              [empty]
  Data/ScriptableObjects/Cards/                         2 legacy card assets
  DevelopmentTools/Editor/ProjectBootstrap/            2 editor utilities
  Gameplay/Fish/System/{Runtime,Editor}/               Fish rules/config and builders
  Gameplay/Match/                                       BestOfThree.cs + .asmref
  Gameplay/MatchFlow/{Runtime,Editor}/                  match controller, views, probes, builders
  Gameplay/RPS/                                         RpsRules.cs + .asmref
  Gameplay/Slap/System/{Runtime,Editor}/               Slap rules and builders
  Networking/Session/{Runtime,Editor}/                  session code and builders
  Prefabs/{Cards,UI,World}/                             [empty]
  Scenes/Development/                                  5 prototype scenes
  Scenes/                                             MainGame and MultiplayerGame
  Settings/Scenes/                                    URP template scene
  Tests/{Fish,Gameplay,Match,Networking}/Editor/       4 EditMode test files
  Tests/UI/PlayMode/                                   1 PlayMode test file
  UI/Playtest/{Runtime,Editor}/                        playable view and build tooling
  DefaultNetworkPrefabs.asset
```

All other directories in this tree were intermediate parents of the listed content. `Assets/Settings` also contains four render/settings `.asset` files, an input-actions file, and a scene-template file. The apparent empty `Core`, `Data`, `Gameplay`, `Networking`, `Tests`, and `UI` folders contain their content in descendants. A Project-window folder icon does not show the descendant count until expanded.

| Current path before cleanup | Direct contents | Intended responsibility | Problem found | Recommended destination |
| --- | --- | --- | --- | --- |
| `Assets/Core/Scripts/Data` | 1 runtime `.cs` | Legacy shared card authoring | Correct; implicit `Assembly-CSharp` | Keep |
| `Assets/Networking/Session/Runtime` | 5 runtime `.cs` | Connection policy, session state/controller/view, guarded probe | Correct; `CatFishSlap.Networking` | Keep |
| `Assets/Networking/Session/Editor` | 2 Editor `.cs`, 1 `.asmdef` | Session scene/probe builds | Correct; Editor-only | Keep |
| `Assets/Gameplay/RPS` | 1 runtime `.cs`, 1 `.asmref` | RPS cards and rules | Correct; references `CatFishSlap.Gameplay` | Keep |
| `Assets/Gameplay/Fish/System` | 1 config `.asset`, 1 `.asmdef` | Fish deck configuration and assembly root | Correct | Keep |
| `Assets/Gameplay/Fish/System/Runtime` | 2 runtime `.cs` | Fish definitions, rarity, effects, boost/debuff, weight and HP | Correct; `CatFishSlap.Gameplay.Fish` | Keep |
| `Assets/Gameplay/Fish/System/Editor` | 2 Editor `.cs`, 1 `.asmdef` | Fish prototype builds | Correct; Editor-only | Keep |
| `Assets/Gameplay/Slap/System` | 1 `.asmdef` | Slap/match assembly root | Correct | Keep |
| `Assets/Gameplay/Slap/System/Runtime` | 1 runtime `.cs` | Slap pattern, damage and public match state | Correct; `CatFishSlap.Gameplay.Match` | Keep |
| `Assets/Gameplay/Slap/System/Editor` | 2 Editor `.cs`, 1 `.asmdef` | Slap prototype builds | Correct; Editor-only | Keep |
| `Assets/Gameplay/Match` | 1 runtime `.cs`, 1 `.asmref` | Best-of-three progression | Correct; references `CatFishSlap.Gameplay.Match` | Keep |
| `Assets/Gameplay/MatchFlow` | 1 `.asmdef` | Shared orchestration assembly root | Correct | Keep |
| `Assets/Gameplay/MatchFlow/Runtime` | 6 runtime `.cs` | Host-authoritative flow, RPS/Fish/Match views, guarded probes | Intentionally shared to preserve assembly contracts | Keep |
| `Assets/Gameplay/MatchFlow/Editor` | 2 Editor `.cs`, 1 `.asmdef` | RPS scene/build tools | Correct; Editor-only | Keep |
| `Assets/UI/Playtest/Runtime` | 1 runtime `.cs` | Playable menu and panel presentation | Correct; `CatFishSlap.UI` | Keep |
| `Assets/UI/Playtest/Editor` | 2 Editor `.cs`, 1 `.asmdef` | Playable scene and Windows build | Correct; Editor-only | Keep |
| `Assets/Data/ScriptableObjects/Cards` | 2 `.asset` | Legacy authoring examples used by tests | Correct; tests use literal asset paths | Keep |
| `Assets/Scenes` | 2 `.unity` | Main and current multiplayer scene | Correct | Keep |
| `Assets/Scenes/Development` | 5 `.unity` | Retained prototype scenes | Correct | Keep |
| `Assets/Tests/{Fish,Gameplay,Match,Networking}/Editor` | 4 test `.cs`, 4 `.asmdef` | EditMode tests | Correct; test assemblies reference runtime assemblies | Keep |
| `Assets/Tests/UI/PlayMode` | 1 test `.cs`, 1 `.asmdef` | PlayMode scene tests | Correct; test assembly references runtime/UI | Keep |
| `Assets/DevelopmentTools/Editor/ProjectBootstrap` | 2 Editor `.cs` | Package/bootstrap and AssetDatabase validation | Correct; implicit Editor assembly | Keep |
| `Assets/Settings`, `Assets/Settings/Scenes` | 6 settings files, 1 template `.unity` | Unity rendering/input configuration | Correct | Keep |
| `Assets/DefaultNetworkPrefabs.asset` | 1 `.asset` at Assets root | NGO-generated prefab-list asset | Unity-managed shared configuration | Keep |
| `Assets/Art`, `Audio`, `Materials`, `Resources` | Empty | Optional future content entry points | Legitimately empty | Keep |
| `Assets/Core/Scripts/{Controllers,Managers,UI}` | Empty | Template categories | Redundant; no contents or references | Remove empty folders and their folder `.meta` |
| `Assets/Prefabs/{Cards,UI,World}` and `Assets/Prefabs` | Empty subtree | Template prefab categories | Redundant; no prefab assets or references | Remove empty subtree and its folder `.meta` files |

No gameplay implementation was in `Assets/Tests`, and no source file or asset needed moving. The three probe scripts in runtime feature folders are guarded from regular builds by `#if CFS_MULTIPLAYER_TEST`. `SessionView` remains in Networking and the tightly coupled `RpsView`, `FishCardView`, and `MatchStatusView` remain in MatchFlow; moving them to `UI` would change assembly ownership and controller dependencies without improving behavior.

## Changes and GUIDs

Removed only seven empty, unreferenced directories: `Core/Scripts/Controllers`, `Core/Scripts/Managers`, `Core/Scripts/UI`, `Prefabs/Cards`, `Prefabs/UI`, `Prefabs/World`, and their empty parent `Prefabs`. Their own seven folder `.meta` files were removed with them; their GUIDs had zero references in assets, tools, packages, project settings, or docs. All 70 meaningful assets stayed at their original paths with their original `.meta` files. The final tree has 50 subdirectories and 120 `.meta` files, with no missing file metadata or duplicate GUIDs. No scene, prefab, ScriptableObject, or C# source GUID was changed.

The 15 named `.asmdef` files divide into five runtime, five Editor-only, and five test assemblies. The RPS `.asmref` resolves to `CatFishSlap.Gameplay`, and the Match `.asmref` resolves to `CatFishSlap.Gameplay.Match`. Runtime assemblies do not reference test or Editor assemblies, the feature tests reference production assemblies, and the internal reference graph has no cycle. `CardData` and the project-bootstrap Editor tools use Unity's implicit assemblies. No `.asmdef`, `.asmref`, namespace, serialized enum, or network serialization code was changed.

## Final tree

```text
Assets/
  Art/  Audio/  Materials/  Resources/                 [empty optional folders]
  Core/Scripts/Data/CardData.cs
  Data/ScriptableObjects/Cards/{Fish_Pufferfish,RPS_CopperRock}.asset
  DevelopmentTools/Editor/ProjectBootstrap/
  Gameplay/Fish/System/{Runtime,Editor}/
  Gameplay/Match/BestOfThree.cs
  Gameplay/MatchFlow/{Runtime,Editor}/
  Gameplay/RPS/RpsRules.cs
  Gameplay/Slap/System/{Runtime,Editor}/
  Networking/Session/{Runtime,Editor}/
  Scenes/{MainGame,MultiplayerGame}.unity
  Scenes/Development/
  Settings/Scenes/
  Tests/{Fish,Gameplay,Match,Networking}/Editor/
  Tests/UI/PlayMode/
  UI/Playtest/{Runtime,Editor}/
  DefaultNetworkPrefabs.asset
```

## Where to find things

| Concern | Actual path under `Assets` |
| --- | --- |
| RPS rules and network card types | `Gameplay/RPS/RpsRules.cs` |
| RPS hand and turn management | `Gameplay/MatchFlow/Runtime/MatchFlowController.cs` |
| Fish card definitions, rarity, buff/debuff options | `Gameplay/Fish/System/Runtime/FishDeckConfig.cs` |
| Fish rarity values and deck configuration | `Gameplay/Fish/System/FishDeckConfig.asset` |
| Special Fish effects, collections, weight and HP | `Gameplay/Fish/System/Runtime/FishMatch.cs` |
| Slap patterns, result and damage | `Gameplay/Slap/System/Runtime/SlapMatch.cs` |
| Round and match progression | `Gameplay/Match/BestOfThree.cs`; orchestration in `Gameplay/MatchFlow/Runtime/MatchFlowController.cs` |
| Multiplayer session and transport setup | `Networking/Session/Runtime/SessionController.cs`, `ConnectionPolicy.cs`, `SessionState.cs` |
| Gameplay UI scripts | `Gameplay/MatchFlow/Runtime/{RpsView,FishCardView,MatchStatusView}.cs`; `UI/Playtest/Runtime/PlaytestView.cs` |
| Current gameplay scene | `Scenes/MultiplayerGame.unity` |
| Automated EditMode and PlayMode tests | `Tests/{Fish,Gameplay,Match,Networking}/Editor/`; `Tests/UI/PlayMode/` |

## Verification

- Unity 6000.3.23f1 headless AssetDatabase validation: 7 scenes opened with zero missing scripts, 0 prefabs to inspect, 8 `.asset` files loaded, and `MultiplayerGame.unity` first in Build Settings. Log: `C:\Projects\CatFishSlap\Logs\Phase5.7\asset-validation.log`.
- EditMode: 86/86 passed. PlayMode: 4/4 passed. XML: `C:\Projects\CatFishSlap\TestResults\Phase5.7\`.
- Fresh regular Windows player and four test-only probe players built successfully. Build logs: `C:\Projects\CatFishSlap\Logs\Phase5.7\`.
- Fresh independent-process localhost suites: Networking 11/11, RPS 30/30, Fish 25/25, Match 36/36 passed. The Match suite includes consecutive Slap and full-match end-to-end cases. Reports: `C:\Projects\CatFishSlap\TestResults\Multiplayer\`.
- The rebuilt regular player launched in two separate windows with Host and Client titles; both were closed after the check. This verified launcher/process startup, not a fresh manual UI Host/Join playthrough.
- Graphical Unity Project-window and Console inspection was not completed because desktop-app automation approval timed out. The headless import, compile, scene, asset, and test checks above are the available Editor evidence.
