# Task A (Codex): generate candidate UI sprites for the RPS / Fish-card phase

Project: `C:\Projects\CatFishSlap\Game` (Unity 2D card game). Claude is the lead and reviews your output. This is step R4 of `Docs/ai/BRIEF-rps-fish-ui.md`.

## Hard rules
- Write ONLY inside `Docs/Reference/Redesign-v1/sprites/`. Do not touch `Assets/`, scenes, C#, `.meta`, `Packages/`, `ProjectSettings/`. Unity is busy running a capture; editing project files now would break it.
- Never read `Library/`, `Logs/`, `Builds/`, `TestResults/`.
- Use your image generation tool for the art. If you have none, stop and say so. Do not draw with code.
- Report only what you actually generated and checked.

## Style anchor (do not drift)
Use `Docs/Reference/Redesign-v1/match-rps.png` and `menu.png` as the style reference, and `Docs/Art-Bible.md` for the rules: matte hand-painted gouache, one medium dark outline, carved chestnut wood, slim aged brass bevels, deep navy insets, top-right light, soft bottom-left shadow. Bold rounded Lilita One look for any lettering, BUT **no baked text in any sprite** (labels and numbers are live UI text). Cat and fish designs must match the supplied art in `Assets/Art/FishCards` and `Assets/Art/SlapRound/Characters` (view only).

## Sprites to make (one PNG each, plus `sprites/README.md`)
Each on a flat solid chroma-key magenta (#FF00FF) background first, then convert to a real transparent PNG (remove the magenta with a script, defringe, and verify the corner pixel alpha is 0 and the centre alpha is as intended). Keep originals in `sprites/raw/`, finals in `sprites/`.
1. `rps_card_face.png`: empty RPS hand-card frame, about 560x800, portrait. Navy interior with a clear central art well, thin brass rim, a dark band at the bottom for live text, small band at the top for the tier word. No paw art, no text.
2. `rps_card_back.png`: face-down card, same size and rim, painted fish-and-wave emblem in the centre (no logo, no text).
3. `fish_card_frame.png`: frame for fish cards (about 500x720): teal illustration well, brass rim, flat navy title band on top, stat band at the bottom. No text.
4. `portrait_frame.png`: round carved-wood and brass ring with an OPEN (transparent) centre, 512x512, so a cat head can sit behind it.
5. `pile_shadow.png`: soft elliptical contact shadow for a card pile, about 512x256, dark navy at low alpha, feathered edge.
6. `icon_trophy.png`, `icon_fish.png`, `icon_heart_full.png`, `icon_heart_empty.png`: 128x128 each, same outline and brass treatment, readable at 32 px.
7. `pond_water.png`: seamless-free painted pond water, 1920x1080, irregular broad ripples, NO visible tiling pattern, calm negative space in the middle, no objects, no text. Opaque.

Also write `sprites/README.md`: file list with sizes, the prompt used for each, the 9-slice borders you recommend for frames, and anything that failed or needs a human decision. Add a one-line licence note: generated with ImageGen for this project (Claude will add the credit to `Docs/Illustrated-Dock-UI.md` himself).

If a design decision is needed beyond this brief, stop and list it in the README instead of guessing.
