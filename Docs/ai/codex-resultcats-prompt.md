# Task I (Codex): painted full-body result-screen cats (victory and defeat, both cats)

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/resultcats/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Read-only style references: `Docs/Reference/Redesign-v1/cat/dealer_idle.png` (the painted grey tabby dealer: small dot eyes, tiny "w" mouth, whiskers, soft gouache shading, warm rim light on the right, thin dark-brown outline), `Assets/Art/SlapRound/Characters/Cat1/Prepared_R6/` (the orange tabby parts) and `Cat2/Prepared_R6/` (the grey tabby parts), and `Logs/Captures/R30/MatchComplete-3.0s-1102x507.png` (the current results screen: the cut-out rig cat looks lumpy, with a floating head and stick arms).
- Use your image generation tool. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.

## Goal
Replace the lumpy cut-out cat on the results screen with one hand-painted full-body pose per outcome, for both cats, in the same style as the dealer cat. Four files, each exactly 640 x 640 px, transparent background (generate on flat green #00FF00, then remove to real alpha, no fringe):
- `result_cat1_victory.png`: the ORANGE tabby (warm orange fur, darker orange stripes, cream muzzle and paw tips) standing proudly, both paws raised in a cheer, eyes happy (closed upturned arcs), open smiling "w" mouth, a fat painted fish held in one paw is optional. Tail up in a curl.
- `result_cat1_defeat.png`: the same orange cat slumped and sitting, ears drooping, head low, eyes sad (small, wet), a tiny tear, tail down, paws on the floor.
- `result_cat2_victory.png` / `result_cat2_defeat.png`: the same two poses for the GREY-BEIGE tabby (same colours as the dealer).
- Same character design, proportions, outline weight and lighting across all four. Full body visible, feet included, centred, 30 px margin, standing on nothing (no ground, no shadow; the game adds its own).
- Facing the viewer, slightly three-quarter is fine. Keep it cute and readable at 400 px tall.

## Verify and report
Confirm size and alpha of each file. Build `resultcats/preview.png`: all four on a dark brown wood colour. Write `resultcats/README.md`: prompts used, measurements, anything inconsistent.
