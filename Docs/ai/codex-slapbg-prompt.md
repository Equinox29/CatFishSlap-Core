# Task F (Codex): repaint the Slap round background to match the new board

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- Source: `Assets/Art/SlapRound/Backgrounds/Slap_Round_BG.png`. NEVER modify, move or delete it, or anything under `Assets/`.
- Read-only style references: `Docs/Reference/Redesign-v1/bg/InGame_BG_R5.png` (the repainted board background: muted olive/moss banks, walnut dock, calm deep blue-teal pond, painted gouache) and `Logs/Captures/R11/08-SlapPatternSelection-881x378.png` (the current Slap screen, to see where cats and UI sit).
- Write ONLY inside `Docs/Reference/Redesign-v1/slapbg/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Use your image generation / editing tool with the source as the reference. No code-drawn substitutes. If you cannot keep the layout, stop and say so.

## What to change
Output `Slap_Round_BG_R6.png`, EXACTLY the same pixel size as the source, opaque, a repaint of the same scene with the same composition and horizon, rocks, reeds, lily pads, pond edge and wooden dock in the same places (cats, health bars and the pattern panel are drawn on top at fixed positions).
The current scene is bright cartoon: saturated yellow-green grass, pale cyan sky-water, flat colours. Repaint it in the SAME painted gouache style and palette as `InGame_BG_R5.png`: muted olive and moss banks, walnut/amber planks with visible grain, deep blue-teal calm water with soft low-contrast variation (no tiled ripple pattern), softer grey rocks, reeds in muted greens, soft top-right light, thin dark painterly edges. Keep contrast calm in the middle band where the two cats stand and in the lower dock band where the UI panel sits, so sprites stay readable. Lily pads: muted green, not neon yellow.

## Must stay identical
Image size, horizon height, dock top edge position, reed clump positions, rock positions. Verify with a 50% blend / difference outline overlay; major shape edges must not move more than about 6 px. Save `diff_check.png` and say what you measured.

Write `slapbg/README.md`: prompt used, checks, anything that failed.
