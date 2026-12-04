# Task: generate reference IMAGES of an improved CatFishSlap

You are working in `C:\Projects\CatFishSlap\Game` (2D card game: rock-paper-scissors with fish cards, then a Slap duel). Bryan says the game looks like "AI slop": mixed art styles, flat/pale UI. We need **generated pictures (PNG images), not HTML or code**, showing what an improved version should look like, as a visual target.

## Hard rules
- Use your **image generation tool** to create the pictures. If you have no image generation tool, STOP and say so plainly; do not substitute HTML/CSS mockups or drawings made with code.
- Write only inside `Docs/Reference/Redesign-v1/`. Do not edit anything else (no `Assets/`, scenes, C#, `.meta`). Never read `Library/`, `Logs/`, `Builds/`, `TestResults/`.
- Use existing screenshots/art in `Assets/Art` and `C:\Projects\CatFishSlap\Logs\Playtests` only as visual references (view, do not modify).

## Read first
`Docs/Art-Bible.md` (painterly everywhere, carved-wood dock UI, one font, one outline weight, light from top-right, contact shadows, red only for danger/health) and `Docs/ai/TODO.md`. Look at the current art: `Assets/Art/UI/Generated/*.png`, logo, backgrounds, cards, cat.

## Make
Three 16:9 images (about 1920x1080), saved as `menu.png`, `match-rps.png`, `match-slap.png`, each a single polished game-screen illustration in ONE consistent hand-painted style (same wood, brass, outline and lighting everywhere). Same cat, same fish cards, same logo across all three.

Show these improvements:
1. Bot match has a small muted "Leave match" button, not a bright red "Disconnect".
2. HUD uses hearts only for HP (no "HP 3/3" text); wins and fish weight are readable numbers with icons.
3. No empty gauge during RPS; the Slap screen shows a clear YOU / RIVAL gauge.
4. Hand cards: tier word and "+x KG" text easy to read.
5. Menu: four main buttons the same size, Exit smaller and muted.
6. Card piles sit inside the pond with soft contact shadows, not over the HUD or cat.
7. The cat sits in a wood portrait frame or is drawn top-down.
8. Dock screws vary in size and rotation.
9. One bright accent per screen: what the player must act on.

Add `Docs/Reference/Redesign-v1/README.md`: the prompt you used for each image, what changed versus the current build, and anything Bryan must decide. Report only what you really generated.
