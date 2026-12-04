# Task E (Codex): draw a new three-quarter dealer cat for the RPS board

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- Read-only references: `Assets/Art/SlapRound/Characters/Cat2/` (current cat parts, for character design and colours), `Logs/Captures/R6-4.png` (the match screen, lower right shows the current dealer cat: front-facing sticker, grey tabby with stripes).
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/cat/`. Never read `Library/`, `Logs/` (except the one capture above), `Builds/`, `TestResults/`.
- Use your image generation / editing tool. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.

## Goal
The dealer cat at the lower right of the board looks like a flat front-facing sticker pasted on the scene. Draw the SAME character (grey tabby, same face, stripes, tail, proportions) as a hand-painted gouache illustration, seen from a THREE-QUARTER view sitting on the dock and turned toward the pond (toward the upper left of the screen), light from the top right, with painted shading, a soft warm rim light on the right side and a thin dark outline matching the cards and HUD style (painterly, not vector-flat).

## Deliverables (PNG, transparent background, same canvas size and same cat position in each)
1. `dealer_idle.png`: sitting, both front paws resting low in front, looking toward the pond, relaxed. Paws EMPTY (the game draws the card deck itself).
2. `dealer_deal.png`: same pose and registration but the near paw (screen-left) flicked forward and slightly up as if dealing a card; head still toward the pond.
Canvas 1024x1024, cat fills about 85% of the height, feet near the bottom with about 6% margin so a ground shadow can be added by code. Ears and tail fully inside the canvas.
Background: generate on a flat pure green (#00FF00) and then remove it to real alpha with clean edges (no green fringe; check on dark brown and on blue). Do not fake transparency with a checkerboard.

## Verify and report
Open both PNGs, confirm 1024x1024 with alpha, no green fringe (sample the edge pixels), and that the cat registration matches between the two (the body and tail should overlap almost exactly; say the measured offset). Write `cat/README.md`: prompts used, checks, anything that failed, and a preview `cat/preview.png` of both cats on a brown wood colour and on blue.
