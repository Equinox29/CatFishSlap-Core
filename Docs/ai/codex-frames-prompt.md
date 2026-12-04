# Task K (Codex): replace the ornate "AI slop" UI borders with a restrained, believable dock-timber frame set

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output.

## Hard rules
- NEVER modify, move or delete anything under `Assets/`. Write ONLY inside `Docs/Reference/Redesign-v1/frames/`. Never read `Library/`, `Builds/`, `TestResults/`.
- Read-only references (look at all of them first): the CURRENT frames that the user rejects: `Assets/Art/UI/Generated/MenuFrame.png`, `HudPanel.png`, `PhaseBanner.png`, `Assets/Art/UI/R4/portrait_frame.png`; the in-game look: `Logs/Captures/R34-menu.png` (menu), `Logs/Captures/R25/09-SlapResolution-881x378.png` (Slap screen with HUD and banners); the wood buttons that must still read on top: `Assets/Art/UI/V2/WoodButton.png`; the painted style of the game's cards and cats: `Assets/Art/UI/R4/rps_card_face.png`, `Docs/Reference/Redesign-v1/cat/dealer_idle.png`.
- Use your image generation tool. No code-drawn substitutes. If you cannot meet a requirement, stop and say so.

## Why
The user says the border used across the whole game "looks AI slop", especially the menu frame. They are right: glossy orange wood with a yellow-gold highlight, swirling gold scrolls, a fish medallion and fleur-de-lis ornaments are the generic AI game-UI look, and they clash with the realistic painted underwater and pond backgrounds.

## Direction
A grounded, physical frame language: reclaimed dock timber, like the planks of the pond dock in the game.
- Weathered, matte, desaturated brown wood (driftwood grey-brown for the frame, darker stained walnut for the inside panel); real grain, a few nicks, subtle edge wear; soft painted shading in the same gouache style as the cards and cats, thin dark-brown outline, soft light from the upper right.
- Simple geometry: straight rails with a small chamfer, square or very slightly rounded corners. At most: small dark iron corner brackets with 2 to 3 nail heads, and nail heads along the rails. Plain and utilitarian.
- NO scrolls, NO swirls, NO flourishes, NO fish or other medallions, NO fleur-de-lis, NO gold inlay line, NO high-gloss highlights, NO orange saturation, NO symmetrical filigree.
- Inside panel: opaque dark stained wooden planks (very dark brown, slightly warm), low contrast, so cream text and orange wood buttons read on it. No blue.
- All pieces in the set must clearly belong together: same wood, same iron, same nails, same wear.

## Files (drop-in replacements: EXACT pixel sizes, transparent outside the frame, no fringe)
The game slices these as 9-patches, so every corner's artwork must fit inside its slice border and the middle edges must tile/stretch cleanly (no unique ornament on the edge middles, no knots exactly on the stretch seam).
1. `MenuFrame_R8.png`: 1086 x 1448 px, portrait frame for the main menu panel. Slice border (left, bottom, right, top) = 195 / 188 / 195 / 188 px, so the rails must be much thinner than that inside the border (aim rail width about 70 to 90 px), with the corner brackets inside the 195 px corner squares. Leave about 20 px transparent margin at the outer edge.
2. `HudPanel_R8.png`: 2172 x 724 px, wide landscape panel used for HUD plates, notices and settings. Slice border 325 / 166 / 325 / 166. Rails about 55 to 70 px.
3. `PhaseBanner_R8.png`: 2172 x 724 px, the title banner of the Slap and card phases. Same slice border. Same family as HudPanel but visually the more important one: a slightly heavier top rail (like a hanging sign board) is allowed, still without ornaments.
4. `PortraitFrame_R8.png`: 512 x 512 px, a round ring around the rival's portrait: weathered wood or iron ring with 4 nail heads, transparent centre and outside, no ornaments.

## Verify and report
Confirm exact sizes and real alpha for each file. For each 9-patch, stretch it to a 900 x 1100 box (menu), 700 x 120 and 360 x 90 boxes (HUD and banner) in your own check and save `frames/preview_slices.png` (on a dark teal water colour) so I can see how it looks at game sizes. Also `frames/preview.png` with all four at native size. Write `frames/README.md`: prompts used, measurements, the rail widths you used, anything inconsistent.
