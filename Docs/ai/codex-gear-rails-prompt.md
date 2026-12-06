# Task L (Codex): wood/brass settings gear, and heavier R9 frame rails

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/gear-rails/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Use your image generation tool. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.
- Read-only references: `Assets/Art/UI/V2/SettingsGear.png` (current glossy orange gear, 128x128, to be replaced), `Assets/Art/UI/R8/MenuFrame_R8.png`, `HudPanel_R8.png`, `PhaseBanner_R8.png` (current frames: the wood, iron and nail style to keep), `Docs/Reference/Redesign-v1/frames/README.md`, `Docs/Reference/Redesign-v1/frames/preview_slices.png`.

## Part 1: SettingsGear_R9.png
128 x 128 px, transparent outside. A simple gear in the SAME weathered dock-timber family as the R8 frames: carved wood gear with a small dark iron hub and one nail or bolt, or a worn brass gear with a dark outline. Matte, desaturated, thin dark-brown outline, soft light from the upper right. No gloss, no orange saturation, no glow. It must read at 48 px. No text.

## Part 2: heavier rails (R9)
Same three frames as R8, same exact pixel sizes, same wood, iron and nails, but with rails about 35 percent heavier so they read as solid timber at game size (the R8 rails look thin):
1. `MenuFrame_R9.png` 1086 x 1448. Slice border (left, bottom, right, top) 195 / 188 / 195 / 188. Rails about 105 to 120 px. Corners stay inside the 195 px squares.
2. `HudPanel_R9.png` 2172 x 724. Slice border 325 / 166 / 325 / 166. Rails about 80 to 90 px.
3. `PhaseBanner_R9.png` 2172 x 724. Same slice border. Top rail about 105 px (hanging sign board), other rails 80 to 90 px.
Keep: dark opaque plank interior, no scrolls, no medallions, no gold line, no gloss, 20 px transparent outer margin on the menu frame. No unique ornament or knot on the stretch seams.

## Verify and report
Confirm exact sizes and real alpha. Stretch each 9-patch to 900 x 1100 (menu), 700 x 120 and 360 x 90 (HUD, banner) and save `preview_slices.png` on dark teal. Save `preview.png` with the gear at 128 and 48 px beside the frames. Write `README.md` with the prompts used, measurements and anything inconsistent.
