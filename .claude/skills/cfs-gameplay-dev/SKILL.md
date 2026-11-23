---
name: cfs-gameplay-dev
description: Change or add CatFishSlap gameplay rules (RPS cards, Fish types and effects, Slap, best-of-three, match flow, bots). Use for any C# change under Assets/Gameplay or Assets/Networking, "add a new fish", "change damage/threshold", or "fix a rules bug".
---

# CatFishSlap gameplay development

Read `Docs/Editing-Guide.md` first; it maps each rule to its file. Then follow this workflow.

## Where rules live
| Rule | File |
|---|---|
| RPS compare, material modifier (3 - material rank) | `Assets/Gameplay/RPS/RpsRules.cs` |
| Fish draw, effects, HP, weight, threshold, knockout | `Assets/Gameplay/Fish/System/Runtime/FishMatch.cs` |
| Fish definitions and tunables (max HP, threshold, ink penalty) | `FishDeckConfig.cs` + `FishDeckConfig.asset` |
| Slap patterns, hits, damage | `Assets/Gameplay/Slap/System/Runtime/SlapMatch.cs` |
| Rounds / best of three | `Assets/Gameplay/Match/BestOfThree.cs` |
| Phase machine, RPC entry points, pond picking, timers | `Assets/Gameplay/MatchFlow/Runtime/MatchFlowController.cs` |
| Bot behaviour / simulation | `BotPolicy.cs`, `MatchSimulation.cs` |

## Rules of the road
1. **Pure rules first.** Put game logic in plain C# classes (`FishMatch`, `SlapRound`, `BestOfThree`) that need no scene, so EditMode tests can cover them. `MatchFlowController` only orchestrates and publishes state.
2. **Server is authoritative.** Clients never decide outcomes. Any new client action needs the checklist in `cfs-netcode-security`.
3. **Hidden information stays hidden.** Opponent hands, fish identities and Slap patterns never go in a public `NetworkVariable`; use targeted RPCs (see `HandRpc`, `FishPrivateRpc`).
4. **Phases are explicit.** A new step means a new `RpsPhase` value plus a handler in `MatchFlowController.Update`, and an id (turn id / slap id / round) in any RPC that advances it so stale calls are rejected.
5. **Respect assemblies.** Check the nearest `.asmdef` before adding a file or reference (`CatFishSlap.Gameplay.Fish`, `.Match`, `.Networking`, `.UI`). Do not create circular references. Public namespaces stay `CatFishSlap.Phase*`.
6. **Test-only hooks** go behind `#if CFS_MULTIPLAYER_TEST`. Never ship that define in a regular build.
7. **Keep `.meta` files** paired with assets; never regenerate a GUID.
8. Never read or edit `Library/`, `Logs/`, `UserSettings/`, `Builds/`, `TestResults/`.

## Live Fish roster (per project notes; verify in `FishDeckConfig.asset`)
Tilapia 3 kg, Mackerel 4, Tuna 5, Squid 6; Pufferfish (4 kg, chosen recipient loses 1 HP); Golden Tilapia (5 kg, heals 1 HP or +2 kg at full HP); Ink Squid (6 kg, shortens the opponent's next Slap time 10 s to 7 s); Whale (0 kg base, doubles progress up to 15 kg; effect `TailSplash` in code); Wild Snake (ignores the modifier, steals a random earlier fish).

## Fragile areas (do not run blindly)
- `MultiplayerSceneBuilder`, `SlapArtInstaller`, `MainMenuAssetInstaller`, `AudioLibraryInstaller` overwrite scenes, prefabs and asset assignments. Read what they do before invoking.
- Keep the serialized legacy `CatFishSlap.Phase*` namespaces. `.csproj` and `.slnx` files are Unity-generated.
- Preserve the 118 hash-checked supplied art files.

## Adding a new Fish type (checklist)
1. Add the enum value to `FishType` and a `FishEffect` if it has a special effect.
2. Add a definition (name, base kg, draw weight, effect) to `FishDeckConfig` and update `TemporaryDefaults()`; `FishMatch` requires exactly one definition per `FishType`.
3. Implement the effect in `FishMatch.ResolveCard`. Decide: does it interact with knockout (`hp == 0`), the threshold, Wild Snake (ignores modifiers), or Pufferfish redirection?
4. Add art (see `cfs-audio-art-assets`) and the UI card view (`FishCardView`).
5. Add EditMode tests in `Assets/Tests/Fish/Editor/FishMatchTests.cs`, including a forced-draw case.
6. Run the verification ladder in `cfs-game-tester`.

## Definition of done
- Rules covered by EditMode tests; probes (`Tools/test-*.ps1`) run if networking behaviour changed.
- Report only what you ran. State when Unity was open and tests could not run.
