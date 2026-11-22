# Pond and Slap presentation revision — 2026-11-16

## User-observed defects addressed
- Pond cards were oversized, too upright, and disappeared during RPS results.
- Collection defaulted closed and was forcibly hidden at phase changes.
- Collection card height could exceed the masked viewport, cropping cards.
- Development-era text repeated visible card information and exposed long Slap summaries.
- Slap instructions, timer and direction controls competed for space.

## Implementation
- Smaller face-down pond cards with varied angles, offsets, bobbing, blue water tint, ripples and existing refill rise animation. Kept visible throughout the board flow; server-authorized picking remains the only enabled interaction.
- Non-interactive dimming layer behind RPS cards and HUD, smoothly faded during selection/results. No hidden fish identities sent or shown.
- Collection visible by default with HIDE FISH / SHOW FISH. Phase changes no longer close it. Smaller cards, preserved image proportions and vertical viewport clearance. Removed redundant HIDDEN and SPECIAL bands; retained useful names/weight and hover details.
- Local private fish draw produces a brief enlarged reveal and settles toward the collection/player HUD. Covers ordinary and instant-effect fish, uses existing supplied artwork, never blocks input, and shortens with Reduced Motion.
- Compact Slap header, timer panel, centered numbered choices and smaller arrow buttons. Redundant status/pattern text hidden; long attack/defence result dump replaced by concise hit/block summary. Input callbacks and gameplay rules retained.

## Files changed
- Assets/UI/Playtest/Runtime/GameplayBoardView.cs
- Assets/UI/Playtest/Runtime/CardFlightView.cs
- Assets/UI/Playtest/Runtime/SlapBattlePresentation.cs
- Assets/Tests/UI/PlayMode/PlayableSceneTests.cs

Existing custom UI sprites/effect textures reused; no external dependency or replacement of supplied artwork was needed. All 118 original art files matched the preservation manifest.

## Automated evidence
- First run: 29 passed / 1 failed because an old assertion required collection cards at least 100 units wide. Updated expectations for the explicitly requested smaller cards and added a viewport-clearance assertion.
- Final PlayMode run: 30 passed / 0 failed. Logs/Tests/pond-redesign-final.xml and pond-redesign-final.log under the official workspace.
- Added live match checks for persistent smaller pond cards during RPS results and click-through dimming; collection tests now exercise visible-by-default and optional hide/show behavior.

## Follow-up visual QA — 2026-11-17
- Inspected the actual 940 x 800 Windows probe. Three collected fish displayed fully within the viewport; HIDE FISH was clicked and changed to SHOW FISH while the pond remained visible. Small pond cards, refill bubbles and Slap hit animations were visible.
- Found two right-side pond slots too close together; moved the lower-right slot down while retaining its pond position.
- Found the condensed total-hit summary appearing before strike playback completed. Gated summary visibility on all three steps being queued/revealed and their presentation finishing. Individual strike feedback now reads HIT! or BLOCK! instead of a long line that could clip.
- The original shareable ZIP remains an unchanged snapshot; subsequent build verification is recorded below.
