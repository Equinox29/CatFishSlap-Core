---
name: cfs-ui-ux
description: Design, review or change CatFishSlap's UI/UX (menus, HUD, RPS hand, pond picker, Slap pattern screen, result screen, DockTheme sprites and fonts). Use for layout bugs, readability, accessibility, new screens, or "make this feel better to play".
---

# CatFishSlap UI/UX

## Current system
- Illustrated "dock" theme: amber wood, brass gold bevels, dark walnut/teal interiors. Catalog: `Assets/Resources/DockTheme.asset` (class `DockTheme`), loaded by `DockUiStyle`. Details in `Docs/Illustrated-Dock-UI.md`.
- Main playable UI: `Assets/UI/Playtest/Runtime/PlaytestView.cs`, `GameplayBoardView.cs`, `MainMenuPresentation.cs`, `MatchResultPresentation.cs`; RPS/Fish views live in `Assets/Gameplay/MatchFlow/Runtime/`.
- Font: Lilita One (OFL license in `Assets/Art/UI/Fonts/`). Text colour comes from `DockUiStyle.Typography` (cream with a dark shadow).

## Design rules
1. **Change the theme asset, not the code.** To restyle a component, reassign the field on `DockTheme`; do not overwrite supplied artwork and do not hard-code sprites.
2. **No baked text in sprites.** Labels, direction arrows and numbers stay live UI text so they scale and localise.
3. **Reuse `DockUiStyle`** helpers (`Panel`, `Banner`, `Typography`, sprites) instead of ad-hoc colours or fonts.
4. **Show the public truth, hide the private.** The UI reads state from `MatchFlowController`; it never decides outcomes. Do not render the opponent's hand, fish identities or Slap pattern before the reveal.
5. **One clear next action per phase.** Each phase shows who must act (Pick a card, Choose Boost/Debuff, Pick from the pond, Lock pattern, Continue). Disabled actions say why (e.g. Debuff disabled when the opponent has 0 kg).
6. **Feedback for every click** within a frame: lock state, button press feedback (`MenuButtonFeedback`), and a visible "waiting for opponent" state after locking.
7. **Timers are server time.** Show remaining seconds from published state; show Ink penalties as a visible reduction, never silently.

## Layout and readability checklist
- Verify at **940 x 800** (windowed two-player) and **1920 x 1080**; check the Slap header, instruction line and pond cards for clipping (a past bug: the Slap header exceeded its reserved height).
- Text minimum comfortable size, strong contrast against wood/teal backgrounds, no text over busy art without a panel.
- Touch/click targets at least ~44 px; spacing between Left/Right direction tiles to prevent misclicks.
- Never rely on colour alone: pair HIT/BLOCKED, material (Copper/Iron/Gold) and HP with icons, text or shape.
- Check every state: waiting for players, selection, locked, result, buff decision, pond pick, puffer choice, Slap selection, Slap reveal, round complete, match complete, rematch, disconnect/shutdown message.

## UX review prompts
- Can a first-time player tell what to do in 3 seconds on each screen?
- Does the player know why they lost HP or weight (event text from `LastFishEvent`)?
- Are waiting periods (opponent locking, 0.85 s pond transitions, reveal steps) explained and never feel frozen?
- Is the order of reveal readable (three Slap steps, one at a time)?

## Verification
- PlayMode UI tests: `Assets/Tests/UI/PlayMode/PlayableSceneTests.cs` (loads scene `MultiplayerGame`). Add assertions for new elements (exist, within bounds, correct text).
- Visual check by running the game; screenshots and judgments of "looks good" must be reported as observations, not proof of tests.
