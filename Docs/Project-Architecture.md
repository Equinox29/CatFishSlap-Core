# Project architecture

`C:\Projects\CatFishSlap\Game` is the authoritative Unity project. Its parent is an output workspace, not another Unity project. `Builds\Windows`, `TestResults`, `Logs`, `Backups`, and `Playtest-CatFishSlap.bat` live beside Game in `C:\Projects\CatFishSlap`.

```text
Assets/
  Core/Scripts/Data/            Legacy shared CardData authoring type
  Data/ScriptableObjects/Cards/ Card definition assets
  DevelopmentTools/Editor/      Package/bootstrap editor utilities
  Gameplay/
    RPS/                      RPS rules (assembly reference to Gameplay)
    MatchFlow/                Host-authoritative controller, RPS/Fish views and probes
    Fish/System/              FishMatch, deck configuration, Fish probe
    Slap/System/              SlapRound and networked Slap state
    Match/                    BestOfThree rules (assembly reference to Match)
  Networking/Session/          Session controller, connection policy, networking probe
  UI/Playtest/                 Playable view and scene/build tooling
  Scenes/MultiplayerGame.unity Current game and embedded menu
  Scenes/Development/         Historical prototypes and sample scene
  Tests/                      Only feature-grouped EditMode and PlayMode tests
  Art/, Audio/, Materials/, Resources/  Empty, retained asset placeholders
Tools/                        Independent-process regression runners and local launcher
Docs/                         Playtest, naming, migration, and legacy notes
```

`MatchFlowController` remains the host-authoritative orchestrator for RPS, Fish, Slap, round, and match transitions. It is in shared `CatFishSlap.Gameplay` because splitting it would change working dependencies. `BestOfThree` is compiled into `CatFishSlap.Gameplay.Match` through an `.asmref`; `RpsRules` uses an `.asmref` to `CatFishSlap.Gameplay`. Feature Editor builders and tests use separate assemblies. The legacy `CardData` type is in Unity's implicit `Assembly-CSharp`, and `DevelopmentTools/Editor` uses the implicit Editor assembly. Existing `CatFishSlap.Phase*` C# namespaces remain for type compatibility, while assembly and asset names describe their responsibility.

The Phase 5.7 [asset organization audit](Asset-Organization-Audit.md) records direct file counts, all empty folders, assembly references, GUID checks, and the final tree. The `Tests` subtree contains tests only; test-only probe scripts live beside the runtime systems they inspect and are excluded from regular builds by `CFS_MULTIPLAYER_TEST`. Some tightly coupled view scripts remain in their feature runtime assemblies rather than crossing assembly boundaries for cosmetic folder symmetry.

Scenes and ScriptableObjects retain their original GUIDs. Probe hooks compile only with `CFS_MULTIPLAYER_TEST`; regular Windows builds omit that define. Unity-generated `Library`, `Temp`, `Obj`, `.csproj`, and `.slnx` files are disposable and Git-ignored; Unity may regenerate IDE files in the Game root.
