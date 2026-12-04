# Style sheet: RPS and Fish phase (R2, 2026-12-04)

One page. Rules live in `Docs/Art-Bible.md`; this sheet says what was built from them for the RPS and Fish-card phase and how to make more.

## Reference
- Look: `Docs/Reference/Redesign-v1/match-rps.png` (generated target, not shippable).
- Shipped parts (generated with ImageGen, reviewed by eye): `Assets/Art/UI/R4/`. Candidates, prompts and 9-slice notes: `Docs/Reference/Redesign-v1/sprites/README.md` and `sprites/paws/README.md`.

## Shared recipe (paste into any new prompt)
Matte hand-painted gouache, one medium dark outline, carved chestnut wood, slim aged brass bevels, deep navy insets, light from the top right with a soft bottom-left shadow, no gradients on type, no glossy plastic, no baked text. Only the next action gets honey-amber. Red only for hearts and danger.

## Parts and how they are used
| Part | File | Used by | Notes |
|---|---|---|---|
| Hand-card face | `rps_card_face.png` | `RpsCardVisual` via `DockTheme.rpsCardFace` | Navy art well, top tier band, bottom text band; tier and "+x KG" are live text |
| Paw art (rock, paper, scissors) | `paw_*.png` | `DockTheme.pawRock/pawPaper/pawScissors` | Cream fur, pink pad, brown outline; tinted halo per material (Iron, Copper, Gold) via `pawHalo` |
| RPS and fish card backs | original supplied art | `GameVisualLibrary` | **Unchanged on purpose (Bryan, 2026-12-04).** The R4 back sprites (`rps_card_back.png`, `fish_card_back.png`) stay imported but unused. |
| Portrait frame | `portrait_frame.png` | `DockTheme.portraitFrame` | Open centre: the cat head sits behind the ring |
| Hearts | `icon_heart_full/empty.png` | `DockTheme.healthHeart/heartEmpty` | Red full, hollow outline empty |
| Gauge fills | code colours | `GameplayBoardView.CreateMeters` | Brass (you) and muted teal (rival) |

## Not yet used (imported only)
`fish_card_frame.png`, `pile_shadow.png`, `icon_trophy.png`, `icon_fish.png`, `pond_water.png`.

## Rules for new parts
1. Assign through `DockTheme.asset` or the visual library, never overwrite supplied art files.
2. No text inside sprites; numbers and labels are live text.
3. Transparent PNG with a magenta key removed, alpha checked at the corners.
4. Add the source and licence to `Docs/Illustrated-Dock-UI.md` (generated with ImageGen for this project, 2026-12-04).
