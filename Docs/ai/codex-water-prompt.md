# Task D (Codex): repaint the pond water only (no repeating ripple pattern)

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- Source: `Assets/Art/Backgrounds/InGame_BG_R4.png` (1920x1080). NEVER modify, move or delete it, or anything under `Assets/`.
- Write ONLY inside `Docs/Reference/Redesign-v1/bg/`. Never read `Library/`, `Logs/`, `Builds/`, `TestResults/`.
- Use your image generation / editing tool with the source as the reference. No code-drawn substitutes. If you cannot keep the layout, stop and say so.

## What to change (and nothing else)
Output `InGame_BG_R5.png`, exactly 1920x1080, opaque. Repaint ONLY the water inside the pond.
Problem: the water is one small wave pattern repeated across the whole pond; it reads as a tiled texture.
Wanted: hand-painted gouache water with large-scale variation and no visible repetition:
- deeper blue-teal in the middle, lighter turquoise shallows near the edges and around the rocks;
- a few soft light patches (light from top right) and a few long, sparse brush strokes, plus 3 to 5 faint ripple rings of different sizes;
- keep contrast LOW and calm: small white or navy card sprites are drawn on top and must stay readable.
Same blue family as now, same painted style as the rest of the scene.

## Must stay identical
Pond outline and position, dock planks, screws, rocks, lily pad, grass banks, shadows at the pond edge, everything outside the water. Verify with a difference image (`diff_check_R5.png`): outside the water the mean difference must be about 0, and the pond edge must not move more than 4 px. Say what you measured.

Write `bg/README-R5.md`: prompt used, what you verified, anything that failed.
