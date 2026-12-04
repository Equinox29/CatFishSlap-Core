# Task J2 (Codex): IMPROVE the existing underwater main-menu background (do not replace the concept)

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/menubg/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Read-only inputs: `Assets/Art/UI/Menu/menu_background.png` (THE image to improve, 1920x1080), `Logs/Captures/R32-menu.png` (the menu with its panel and logo on top), `Assets/Art/SlapRound/Backgrounds/Slap_Round_BG_R6.png` (the game's painted pond, for palette).
- Use your image generation / editing tool with the current background as the reference. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.

## What this is
The user asked to IMPROVE the current menu background and make it look more realistic. They did NOT ask for a different scene. Keep the same concept and composition: an underwater view in deep blue, seen from below, with a fishing rod and its line coming down from the water surface at the right with a hooked fish dangling on it, soft light rays from the top right, drifting bubbles on the left, and a faint school of small fish. A UI panel with the game logo sits over the left 40%, so that side stays calm and darker.

## Improve (realism and depth, same scene)
- Replace the flat gradient and vector look with believable underwater depth: bright rippled water surface at the top edge with sun glitter, strong volumetric light shafts from the upper right, soft caustic light patterns drifting through the water, depth haze (deeper = darker and bluer-green), floating particles / plankton.
- Seabed at the bottom with sand, rocks and a few kelp / water-plant fronds, softer and darker towards the left.
- A readable school of small fish in the mid-distance (soft, hazy), realistic bubbles with highlights and refraction, not flat circles.
- The rod, reel and line from the top right: keep their position and angle, but make them a believable dark silhouette with rim light from the surface. The dangling hooked fish stays a catfish silhouette (round head, barbels), same place and size, with a lit edge so it reads against the water.
- Same overall palette (teal-blue to deep navy) so the existing logo and wooden buttons still read; keep the warm wood UI contrast. A touch of warm gold in the light shafts is welcome.
- Painterly-realistic, in the same world as the game's pond art. Not cartoon, not flat, not photographic.

## Layout requirements
- Exactly 2560 x 1440 px (16:9), PNG, opaque, no alpha.
- Left 40%: calm, darker, low detail (soft haze, a few bubbles, the faint fish school); nothing bright or busy there.
- Keep the centre quiet; the match-result panel covers it on another screen.
- No text, no logo, no UI, no watermark, no new characters.

## Verify and report
Confirm size. Write `menubg/Menu_BG_R7.png` (the improved image). Build `menubg/compare.png`: the original (left) and the improved (right) side by side, and `menubg/preview_with_panel.png`: the improved background with a 760 x 960 dark rounded rectangle at 4% from the left edge at 50% opacity. Write `menubg/README.md`: prompt used, measurements, what changed, anything inconsistent.
