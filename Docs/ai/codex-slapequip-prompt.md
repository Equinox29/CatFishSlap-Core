# Task H (Codex): repaint the Slap-round fish weapons and shield in the painted style (drop-in)

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- Read-only sources: `Assets/Art/SlapRound/Equipment/Fish_Weapon_1.png` to `Fish_Weapon_4.png` and `Shield.png` (all 512x512 RGBA). The rig attaches them by pivot: each fish's TAIL is the grip near the lower right of its image; the shield is gripped near the bottom centre.
- Style references (read-only): `Docs/Reference/Redesign-v1/cat/dealer_idle.png` and `Logs/Captures/R13/08-SlapResolution-881x378.png` (how the weapon and shield look now, next to the new painted cats).
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/slapequip/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Use your image generation / editing tool with each source as the reference. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.

## Goal
The fish weapons and the shell shield are flat, saturated vector clip-art next to the painted cats and muted background. Repaint all 5 in the same hand-painted gouache style: soft painted shading, warm rim light on the right, thin dark-brown outline (same weight as the dealer cat), slightly desaturated natural colours (keep each fish's species colours recognisable: same pattern, same fin shapes, same relative size), the shell shield a muted pearly cream-and-teal scallop with painted ridges.

## Requirements
- Same file names, EXACTLY 512x512, transparent background (generate on flat green #00FF00 if needed, then remove it to real alpha, no fringe).
- Keep each silhouette, orientation and the grip position (tail end / bottom of the shield) where it is in the source, within a few pixels, so the rig attaches correctly. Do not redraw the pose or change the fish's size in the canvas.
- Fish eyes: keep a clear painted eye; no text, no glow, no drop shadow baked in.

## Verify and report
For each file confirm size and alpha, and compare the alpha silhouette with the source (report the mask difference as a percentage; aim under 8%). Make `slapequip/preview.png` with all five side by side on a brown wood colour and a blue colour. Write `slapequip/README.md`: prompts, measurements, anything that failed.
