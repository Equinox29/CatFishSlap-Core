# Brief: RPS and Fish-card phase UI overhaul

Date: 2026-12-04. Status: IN PROGRESS 2026-12-04 (Bryan: "do every task", work as a team with Codex). R1, R2, R4 (partly), R3/R5 (partly) done; see the table.

## Scope
Everything the player sees from the start of a round until the Slap round begins:
RPS selection, locked/waiting, RPS reveal, result, Fish pick from the pond, Boost/Debuff decision, puffer choice, Fish resolution and weight update. Includes the hand cards, card backs, face-down piles, pond, HUD panels, portraits, phase banner, and Leave/Disconnect control.
Out of scope for now: Slap round, results screen, main menu (do them after this phase looks right).

## Why
Bryan: "the entire UI in that phase was awful". Seen so far (RPS selection only, wood build at 940x800): flat white vector hand cards on painted wood, logo-pasted card backs, randomly scattered piles with no shadows, front-facing cat sticker, tiled water, plain-text HUD. Other states in this phase have NOT been captured yet, so their problems are unknown.

## Target
`Docs/Reference/Redesign-v1/match-rps.png` is the visual target only (generated, not shippable). Rules come from `Docs/Art-Bible.md`. Logo stays unchanged (decided).

## Decisions needed (recommended defaults so work can start)
1. Cat treatment in this phase: **framed round portrait for both players** (default), or a top-down cat.
2. World for this phase: **dark pond between dock planks** as in the reference (default).
3. Where new sprites come from: **generate from one style sheet with Codex ImageGen, review by eye, assign through `DockTheme.asset`** (default), or hand-paint/commission. Generated sprites need a licence/credit line in `Docs/Illustrated-Dock-UI.md`.

## To-do (order matters)
| # | Item | Size | Owner | Depends | Done when | Status |
|---|---|---|---|---|---|---|
| R1 | Capture every state of the phase in the current build at 940x800 and 1920x1080 (selection, locked, reveal, result, fish pick, boost/debuff, puffer, fish result, weight update) | medium | Claude (needs Bryan to click through, or a probe) | none | One screenshot per state saved, problems listed per state | done (editor Game view 1102x506 / 881x378 only; not 1280x720 or 1920x1080); `Docs/ai/R1-findings.md` |
| R2 | Write one style sheet (frame, brass, card face, card back, water, shadow, icon set) from the RPS reference | medium | Claude drafts, Bryan approves | R1, decisions 1-3 | One-page sheet in `Docs/` | done: `Docs/Style-Sheet-RPS-Fish.md` (decisions 1-3 taken at the recommended defaults, not confirmed by Bryan) |
| R3 | Layout and shadows in code: tidy piles inside the pond, contact shadows, HUD icons (trophy, fish), larger portraits, consistent text sizes | medium | `builder` or Codex, then `tester` | R1 | No overlaps at both resolutions; PlayMode suite passes | partly done: heart, fish-reveal size, gauge colours, portrait, deal animation; suite 21/21. HUD trophy/fish icons done (2026-12-04, suite 21/21). Checked in the real player at about 1920x1010 (window limited by the 1080 screen; `Docs/Reference/Redesign-v1/current-rps-1920.png`); 1280x720 not checked. Fixed 2026-12-04 and seen at 940x800 (`current-rps-940x800.png`, suite 21/21): "+x KG" on hand cards now readable (17 pt max); centre cards smaller and clear of the banner. Still seen at 1920 before the fix: dock screws still identical; front-facing cat sticker remains. Not done: tidy hand-card layout |
| R4 | New sprites: hand card frame and face, card back, fish card frame, pile shadow, HUD icons, portrait frame, water | large | Codex ImageGen from the style sheet, Claude reviews | R2 | Sprites assigned through `DockTheme.asset`; supplied art unchanged (hash check) | partly done: Codex made 15 sprites; card face, paws, portrait frame, hearts are in the game (card backs reverted to the original art on Bryan's request, backup `Backups/GameVisualLibrary-before-R4-20261204.asset`). Imported but unused: fish card frame, pile shadow, trophy/fish icons, pond water. Hash check of supplied art not run |
| R5 | Per-state fixes found in R1 (fish pond picker, boost/debuff panel, reveal) | medium | `builder` or Codex | R1 | Each state passes the cfs-ui-ux checklist | partly done: fish-result overlap and gauge fixed; fish-card faces, buttons and grass banks still off-style |
| R6 | Before/after screenshots of every state and a review against the Art Bible checklist | small | Claude + `tester` | R3-R5 | Checklist ticked or gaps listed | partly done: before/after in `Docs/Reference/Redesign-v1/before-after-rps-fish.png`; checklist not ticked |

## Recommendation
Split. Do R1 first (cheap, and it shows what is actually broken), then decide R2 with Bryan looking at the captures. R3 and R5 can run in one batch after R1. R4 is the real art work and waits for the style sheet.
