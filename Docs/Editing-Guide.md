# Editing guide

Open `C:\Projects\CatFishSlap\Game` in Unity Hub. These are the current sources of truth:

| Concern | Location |
| --- | --- |
| RPS comparison and card rules | `Assets/Gameplay/RPS/RpsRules.cs` |
| RPS turn orchestration | `Assets/Gameplay/MatchFlow/Runtime/MatchFlowController.cs` |
| Fish card definitions | `Assets/Gameplay/Fish/System/Runtime/FishDeckConfig.cs` and `Assets/Gameplay/Fish/System/FishDeckConfig.asset` |
| Fish rarity and special effects | `Assets/Gameplay/Fish/System/Runtime/FishMatch.cs` and the Fish deck configuration |
| HP, weight, and Fish outcome | `Assets/Gameplay/Fish/System/Runtime/FishMatch.cs`; network application in `MatchFlowController.cs` |
| Slap activation, damage, timers | `Assets/Gameplay/Slap/System/Runtime/SlapMatch.cs`; orchestration in `MatchFlowController.cs` |
| Round and match rules | `Assets/Gameplay/Match/BestOfThree.cs` and `MatchFlowController.cs` |
| Networking and connection policy | `Assets/Networking/Session/Runtime/` |
| Playable UI | `Assets/UI/Playtest/Runtime/PlaytestView.cs`; RPS/Fish views in `Assets/Gameplay/MatchFlow/Runtime/` |
| Playable scene | `Assets/Scenes/MultiplayerGame.unity`; retained prototypes in `Assets/Scenes/Development/` |
| Windows player and probes | `C:\Projects\CatFishSlap\Builds\Windows\` |
| Editor/build and playtest logs | `C:\Projects\CatFishSlap\Logs\` |
| EditMode, PlayMode, multiplayer results | `C:\Projects\CatFishSlap\TestResults\` |
| Regression and launcher scripts | `C:\Projects\CatFishSlap\Game\Tools\` |

Preserve `.meta` files when moving Unity assets. Use the normal Windows build for playtests; probes include test-only hooks.
