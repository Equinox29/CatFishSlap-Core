# Task H (Codex): first-person forearm and paw sprites for the Slap round

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/fparms/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Read-only references: `Assets/Art/SlapRound/Characters/Cat1/Prepared_R6/` and `Cat2/Prepared_R6/` (the painted cats: fur colour, stripes, outline weight) and `Logs/Captures/R21/08-SlapPatternSelection-881x378.png` (current first-person view: the arms are plain tubes with a small paw pad, which looks bad).
- Use your image generation tool. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.

## Goal
The player sees their own arms from behind and slightly above, like a first-person game. Draw ONE forearm-and-paw for each cat that looks like a real cat's foreleg seen from behind: a furry forearm widening slightly toward the elbow at the bottom, a round chunky paw at the top with 4 short toes (small visible toe separation, soft fur tufts, NO claws), warm rim light on the right, thin dark-brown outline, same gouache style as the cats.
- `fparm_cat1.png`: orange tabby (warm orange fur, darker orange stripe bands on the forearm, cream paw tips), matching Cat1 Prepared_R6.
- `fparm_cat2.png`: grey-beige tabby with darker stripes, matching Cat2 Prepared_R6.

## Requirements
- Both files exactly 360 x 760 px, transparent background (generate on flat green #00FF00 then remove to real alpha, no fringe).
- Arm points straight UP: paw at the top, the bottom edge is a wide open cut (fur continues off-screen, so no rounded end and no elbow outline at the bottom edge; fill the full width at the bottom).
- Paw centred horizontally at about 60 px from the top; forearm about 250 px wide at the bottom, 200 px at the wrist. Keep ~20 px margin at the sides.
- The paw must be drawn so a fish can be held at its top: keep the paw simple, roughly 240 px wide.
- Both cats use the same silhouette and pose; only colours and stripes differ. The game mirrors the sprite for the left arm, so light and shape must still look right flipped.

## Verify and report
Confirm size and alpha for both files. Build `fparms/preview.png`: both arms side by side (the right one mirrored too) on a brown wood colour and on a blue colour. Write `fparms/README.md`: prompts used, measurements, anything that looks inconsistent.
