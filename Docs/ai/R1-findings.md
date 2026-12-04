# R1: current RPS / Fish phase, per-state findings (2026-12-04)

Captured by `Assets/Tests/UI/PlayMode/PhaseCaptureTests.cs` (Explicit dev tool; plays one bot match in the editor and saves a PNG per phase). Images: `C:\Projects\CatFishSlap\Logs\Captures\R1-before-1280\` (editor Game view, 1102x506; not yet captured at 1280x720 or 1920x1080). Wood theme + items 2-5 applied.

## Seen in every state
- **Hand cards look washed out outside the pick:** `UpdateHand` tints non-interactive cards grey (0.70, 0.76, 0.80), so after RPS they read as faded; the tiny "ROCK/PAPER/SCISSORS" label is drawn over the paw art. (Correction: first read as semi-transparent; it is the disabled tint.) Fish pick, so the "pile" at the pond sides are the 8 floating pond fish cards (they already have shadows and drift), not decorative piles.
- **Face-down piles:** scattered at random angles against the pond sides, close to rocks and the lily pad; every back carries a pasted CATFISHSLAP logo, so they read as banners, not cards. No contact shadows.
- **Water:** repeating ripple texture, flat saturated blue, no depth.
- **HUD:** plain text, no icons for wins or fish; portrait small. The empty heart is a **purple** glossy heart (V2 leftover) and clashes with the red hearts.
- **Cat:** front-facing sticker at the bottom right, holding a card; off-style for a top-down table.
- **Dock edges:** screws identical; grass banks are bright yellow-green and clash with the walnut dock and blue pond.

## Per state
| State | Problems |
|---|---|
| RPS selection / locked | Nothing says what is selected or what the rival is doing besides the card backs; selected card barely differs from the others. |
| RPS result | Two big blue backs in the centre (flip frame) read as pasted banners; no clear win/lose message; reveal and piles compete for attention. |
| Fish pick (you / rival) | The pickable cards are small tilted backs at the pond sides; affordance to click is unclear; the "PICK A FISH CARD" banner sits where the old gauge was and the timer text is small. |
| Fish result (pufferfish) | **Overlap bug:** the big fish card covers the phase banner ("ROUND 1 \| FISH RESULT") and the instruction line ("Choose ... the Pufferfish"); text is cut off on both sides. |
| Boost / Debuff | Fish card tiny and noisy; BOOST is teal and DEBUFF is orange (two off-palette button styles) and both sit on top of the hand cards. |
| Fish collection | "HIDE FISH" is a large orange button in a third style; the SLAP gauge (blue and red glossy fills) returns once weight > 0 and clashes with the wood HUD. |

## Fixes that need no new art (R3 / R5)
1. Fish result: stack banner, instruction and card without overlap (instruction under the banner, card below it).
2. Empty heart: replace the purple sprite (heartEmpty) with a dim red/outline heart.
3. Hand cards: opaque, readable label on a dark band, selected state clearly lifted/highlighted.
4. Boost/Debuff, Give to self/opponent, Hide fish: one button style from `DockTheme`, one accent (the action), the other muted.
5. Piles: neat stacks with fixed small rotation, shadows, no logo on the back once new back art exists.
6. Gauge fills: brass and teal as in the reference, not glossy blue/red.
7. HUD: wins and fish icons instead of words.

## Needs new art (R4, from Codex)
Hand-card face, card back, fish card frame, portrait frame, pile shadow, trophy/fish/heart icons, pond water.

## Not done
Captures at 1280x720 and 1920x1080; the editor Game view size controls the capture size.
