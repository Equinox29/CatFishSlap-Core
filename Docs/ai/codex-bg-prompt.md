# Task C (Codex): repaint the gameplay background, same layout (dock screws and grass banks)

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- Read `Assets/Art/Backgrounds/InGame_BG.png` (1920x1080, the current gameplay background) as the source. NEVER modify, move or delete it.
- Write ONLY inside `Docs/Reference/Redesign-v1/bg/`. Do not touch `Assets/`, scenes, C#, `.meta`. Never read `Library/`, `Logs/`, `Builds/`, `TestResults/`.
- Use your image generation / image editing tool, with `InGame_BG.png` as the reference to edit. If you cannot do an edit that keeps the layout, stop and say so. No code-drawn substitutes.
- Report only what you actually produced and checked.

## What to change (and nothing else)
Output `InGame_BG_R4.png`, exactly 1920x1080, opaque, a repaint of the same scene:
1. **Dock screws:** every screw head is currently the same stamp. Repaint them with at least 3 distinct variants (different head size, slot angle, slight wear), no two neighbours identical, all flush and consistent with the wood.
2. **Grass banks:** the banks at the left and right of the pond are bright yellow-green and clash with the walnut dock and blue pond. Repaint them in muted olive and moss greens with a little darker shadow near the water and dock, same shapes, same painted gouache style.

## Must stay identical
The pond outline and position (cards are laid out against it), the dock plank layout, rocks, lily pad, water colour and ripples, all other colours, the light direction (top right), the painted style, and overall composition. After generating, overlay your result on the original (for example a 50% blend and a difference image) and confirm the pond edge and plank edges did not move more than about 4 px. Save the difference image as `diff_check.png` and say what you measured. If the pond or planks moved, retry; if still off, report it.

Write `bg/README.md`: prompt(s) used, what you verified, anything that failed.
