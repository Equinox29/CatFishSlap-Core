# Task G (Codex): repaint the Slap-round cat parts in the new painted style (drop-in, same sizes)

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- Read-only sources: `Assets/Art/SlapRound/Characters/Cat1/Prepared/*.png` and `Cat2/Prepared/*.png` (the current cutout parts; the game's rig positions each part by pixel size and pivot).
- Style reference (read-only): `Docs/Reference/Redesign-v1/cat/dealer_idle.png` (the new painted dealer cat: grey-beige tabby, small dot eyes, tiny "w" mouth, soft gouache shading, warm rim light on the right, thin dark-brown outline) and `Logs/Captures/R12/08-SlapPatternSelection-881x378.png` (how the cats look in the Slap screen now).
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/slapcats/Cat1/` and `.../Cat2/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Use your image generation / editing tool with each source part as the reference. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.

## Goal
Both Slap cats currently look like flat vector clip-art and do not match each other (cat 1 is an orange cat with big cartoon eyes, cat 2 a grey tabby). Repaint EVERY part so both cats look like siblings of the painted dealer cat:
- Cat 2 (rival, grey): becomes the same grey-beige tabby as the dealer (same stripe style, face, outline weight, shading).
- Cat 1 (player, orange): the same painted style and the SAME small dot-eyes and "w" mouth as the dealer, but an orange tabby (warm orange fur, darker orange stripes, cream muzzle), so the two fighters read apart by colour only.
- Same painted gouache shading, soft warm rim light on the right, thin dark-brown outline on every part, consistent across parts of the same cat (same colours, same stripe style).

## Requirements per part (all 12 files)
Cat1: Body 863x831, Head 849x733, LeftArm 264x730, RightArm 266x712, LeftLeg 547x365, RightLeg 373x543, Tail 233x824.
Cat2: Body 633x680, Head 698x512, LeftArm 281x573, RightArm 279x577, Tail 362x574.
- Output the SAME file names and EXACTLY the same pixel size as the source part, transparent background (generate on flat green #00FF00 if needed, then remove to real alpha, no fringe).
- Keep the silhouette and joint areas where the part meets the body (shoulder, neck, tail root, hip) in the same position and size as the source, so the parts still line up when the game rotates them at their pivots. Do not redraw the pose.
- Heads: keep the face looking the same direction as the source head (the game mirrors the whole cat when needed). Use the dealer's face (small dot eyes, tiny "w" mouth, whiskers).
- Bodies: Cat 2's feet are part of the Body; Cat 1's legs are separate parts.

## Verify and report
For each part: confirm size, alpha, and compare the alpha silhouette with the source (report the pixel difference of the alpha mask as a percentage; aim under 8%). Build `slapcats/preview_cat1.png` and `preview_cat2.png`: all parts assembled roughly like the source cat (just paste at their natural positions or side by side), on a brown wood colour and a blue colour. Write `slapcats/README.md`: prompts used, measurements, anything that failed or looks inconsistent.
