# CatFishSlap visual fixes: ranked to-do

Source: visual audit 2026-12-04 (menu + bot match, Oct 15 build) and `Docs/Art-Bible.md` (direction: painterly everywhere). Ranked cheapest and highest-impact first. Owners follow `C:\Projects\CatFishSlap` AGENTS rules; check Claude and Codex usage before handing a batch to Codex.

Caution for code items: probes and tests find UI by object name (for example `DisconnectButton`). Change visible text and layout only; do not rename objects.

| # | Item | Size | Owner | Depends | Done when | Status |
|---|---|---|---|---|---|---|
| 1 | Rebuild the current working tree and capture baseline screenshots (menu, match, Slap, results) at 1280x720 and 1920x1080 | small | Claude + `tester` (Unity must be closed) | none | New screenshots saved; audit points re-checked against them (some may already be fixed) | partly done 2026-12-04: rebuilt OK; menu + bot match captured at 1280x720. Not yet: 1920x1080, Slap phase, results screen. Finding: the working tree now uses a glossy blue/orange "candy" UI over the painted dock, which conflicts with the painterly decision; Bryan must confirm the intended direction (see item 15). |
| 2 | Bot match: relabel "Disconnect" as "Leave match" and make it small and muted; keep the real wording in multiplayer | small | Codex or `builder` | 1 | Bot match shows muted "Leave match"; object name `DisconnectButton` unchanged; PlayMode suite passes | done in code + seen in build 2026-12-04 (bot match shows small muted "Leave match"; `DisconnectButton` name unchanged); PlayMode suite NOT run |
| 3 | HUD: drop the duplicate "HP 3/3" text, keep hearts; make wins and fish weight the readable numbers | small | Codex or `builder` | 1 | HUD shows hearts + wins + fish only; tests updated and passing | done in code + seen in build 2026-12-04 (hearts + wins + fish only); the only "HP 3/3" test reads the old hidden FishPanel text, untouched; PlayMode suite NOT run |
| 4 | Hide the empty SLAP gauge panel until the Slap phase (or give it a clear idle state) | small | Codex or `builder` | 1 | No empty YOU/RIVAL columns during RPS; test covers both phases | done in code + seen in build 2026-12-04 (gauge hidden at 0 kg, shown once either side has weight); no new test added; suite NOT run |
| 5 | Hand cards: fix pale tier word and "+x KG" contrast (first check if baked into card art or live text) | small | Claude to check, then builder | 1 | Text reads at 4.5:1 or better at 1280x720 | done in code + seen at 940x800 2026-12-04 (live text, now dark accent tones); contrast ratio not measured, 1280x720 not checked |
| 6 | Menu buttons: one text size for equal-rank buttons; stop text squeezing at the edges | small | Codex or `builder` | 1 | Four main buttons share one size; Exit may differ by rule in Art-Bible | done 2026-12-04 (Multiplayer/Options/How to play all 48 px; Play stays dominant; Logs/Captures/R10-menu.png) |
| 7 | Table layout: keep card piles inside the pond, off the HUD and the cat; add contact shadows | medium | Codex or `builder` | 1 | No pile overlaps a panel or the cat at both resolutions; soft shadow under each pile | todo |
| 8 | Decide logo colors (re-tint to palette, or keep as the one exception) | small | Bryan | none | Decision recorded in Art-Bible section 10 | todo |
| 9 | Decide cat treatment (top-down version, or move to a portrait frame) | small | Bryan | none | Decision recorded in Art-Bible section 10 | todo |
| 10 | Write the shared style sheet: reference painted piece, prompt, outline weight, palette swatches | medium | Claude drafts, Bryan approves | 8 | One-page style sheet saved in `Docs/` | todo |
| 11 | Dock details: 3+ screw variants with rotation/size jitter; reduce visible water tiling | medium | Bryan (art) | 10 | No two adjacent screws identical; tiling not obvious at 1920x1080 | todo |
| 12 | Repaint HUD panels, buttons and hearts to the painted style, reassign through `DockTheme.asset` | large | Bryan + image tool, Claude reviews | 10 | All HUD pieces share outline, bevel and light; supplied art files unchanged (hash check) | todo |
| 13 | Replace or repaint the cat and card art to match | large | Bryan | 9, 10 | Cat and cards pass the Art-Bible review checklist | todo |
| 14 | Recorded playtest review of motion and feedback (easing, hit weight, 100 ms response) | medium | Claude (needs a screen recording or your notes) | 1 | Findings list added here; each item routed to design, polish or bug | todo |

| 15 | Decide UI direction: keep the new glossy blue/orange UI, or return to the carved-wood dock UI (painterly decision in Art-Bible). Blocks items 10 to 13 | small | Bryan | 1 | Decision recorded in Art-Bible section 2 | done 2026-12-04: back to carved wood |
| 16 | Switch `DockTheme.asset` back to the wood sprites: point the 11 original fields at the committed (HEAD) sprite GUIDs, keep a backup of the asset first. The 8 fields added by V2 (heartEmpty, thresholdPanel, noticeSmall, settingsGear, settingsPanel, sliderTrack/Fill/Knob) still point at glossy V2 art and need wood versions | small + medium | Claude (with backup), then art for the 8 new fields | 15 | Menu and match screens show the wood frame, banner, panels, buttons and hearts again; PlayMode suite passes; before/after screenshots at 940x800 and 1920x1080; the 30 other uncommitted changes untouched | partly done 2026-12-04: 11 fields repointed (backup: `Backups/DockTheme-V2-20261204.asset`), rebuild OK, menu + match screens show wood UI at ~1936x1048. NOT verified: PlayMode suite (batch run hung, stopped, no results), 940x800. Found: SLAP threshold panel still glossy blue (V2-only field); Bot portrait frame is empty (cat face missing, possible regression); settings gear and empty heart not checked. UPDATE 2026-12-04: fixed and verified on the match screen at 940x800: Bot portrait shows the cat head (the opaque wood frame was drawn over it; `CreatePortrait` now puts the frame behind the head); SLAP panel is wood (`thresholdPanel`, `noticeSmall`, `settingsPanel` repointed to wood sprites as a stopgap; backup `Backups/DockTheme-woodstate-20261204.asset`). Settings gear shows gold. Still not checked: empty heart, sliders and settings panel (open it), 1920x1080. PlayMode suite now verified: `PlayableSceneTests` 21/21 passed 2026-12-04 (run without `-nographics`, filter `CatFishSlap.Phase5.Tests.PlayableSceneTests`; log `Logs/Tests/items2-5-playmode.log`). |

## Improvement list (2026-12-04, from the bot-match screenshot vs `Docs/Reference/Redesign-v1/`)

Items 2 to 5 are done in code (verified visually at 940x800, suite 21/21). They fixed small issues only. The visible gap is the art. Numbering here is separate from the table above (prefix `I`).

**Art (largest gap; maps to table items 10 to 13)**

| # | Problem | Fix direction |
|---|---|---|
| I1 | Hand cards are flat white vector stickers; card backs are the logo pasted on blue | Repaint to navy-and-brass framed cards |
| I2 | Cat is a front-facing outlined sticker on a top-down table | Round wood portrait frame, or top-down version |
| I3 | Water is a repeating blue texture with no depth or shadows | Hand-painted, non-repeating water; add contact shadows |
| I4 | Face-down card piles scattered at random angles, no shadows; one oversized centre card | Tidy piles inside the pond, soft shadows (table item 7) |
| I5 | Dock screws are one identical dark stamp | 3+ variants with rotation and size jitter (table item 11) |
| I6 | HUD is plain text on wood | Trophy and fish icons, larger portrait, clearer hierarchy |
| I7 | Gear icon is glossy gold, off-style | Wood/brass version in the same style |

**Decisions for Bryan (block the art work)**

| # | Decision | Where recorded |
|---|---|---|
| I8 | ~~Keep or recolour the rainbow logo~~ DECIDED 2026-12-04: keep the logo unchanged | Art-Bible section 3 and section 10, items 2 and 6 |
| I9 | One world and lighting for all screens (reference mixes dark pond, daytime pond, underwater menu) | Art-Bible section 10, item 7 |
| I10 | Cat treatment: portrait frame or top-down | Art-Bible section 10, items 3 and 11 |
| I11 | Who paints: hand-paint, commission, or generate from one style sheet | Art-Bible section 10, item 4 |

**Screens and layout**

| # | Problem | Status |
|---|---|---|
| I12 | Slap round and results screens not reviewed in a current build | todo (table item 1) |
| I13 | Menu buttons do not share one text size | todo (table item 6) |
| I14 | Card piles still sit close to the HUD | todo (table item 7) |
| I15 | Multiplayer "Disconnect" is still red and full size | todo; decide whether it should also be muted |

**Game feel (not visible in stills)**

| # | Problem | Status |
|---|---|---|
| I16 | Motion, hit weight, sound and feedback not reviewed | todo (table item 14); needs a recording or Bryan's notes |

Note: Codex's reference images are re-painted art and cannot ship as assets (the cat differs). Use them as a target only.

Recommendation: do items 1 to 7 in one batch (about a day of work, no new art needed) and decide items 8 and 9 while that runs. Items 10 to 13 are the real art work and should wait for the style sheet.

- 2026-12-04: Gameplay background R4 (varied screws, muted banks) installed as Assets/Art/Backgrounds/InGame_BG_R4.png via GameVisualLibrary; original kept. 21/21 PlayMode pass; checked at 940x800 only (1280x720 and 1920x1080 not yet).
- 2026-12-04: R4 background checked at 1920x1080 in a real player (Logs/Captures/R4-bg-1920.png): screws varied, banks muted olive/moss. 1280x720 still unchecked.
- 2026-12-04: R5 water (Assets/Art/Backgrounds/InGame_BG_R5.png, Codex repaint, outside-water diff 0) installed; pond cards tidied into 2x2 groups, tilt cut to ~6 deg (GameplayBoardView). 21/21 PlayMode pass. Checked at 1920x1080 in real player: Logs/Captures/R5-1-rps.png, R5-5.png. Not done: 1280x720 check, Art Bible/credit doc update, commit.
- 2026-12-04: R6 polish: dealer cat contact shadow + warm tint, brass gauge rims and settings gear (GameplayBoardView, GameSettingsPanel). 21/21 PlayMode pass; captured Logs/Captures/R6-4.png at 1920x1080. Cat is still front-facing: a true fix needs a new Codex-drawn 3/4 cat set (shared with Slap round), not done.
- 2026-12-04: R6 dealer cat: Codex-painted three-quarter tabby (Assets/Art/UI/R4/dealer_idle.png, dealer_deal.png) shown by new DealerSticker via DockTheme.dealerIdle/dealerDeal; old cutout rig kept as fallback; Slap rig untouched. Tests updated to accept either. 21/21 PlayMode pass. Checked at 1920x1080: Logs/Captures/R9-3.png. Not done: 1280x720, Art Bible update, deal-pose motion not seen in a capture, commit.
- 2026-12-04 Slap round review (item 1/I12, captured in editor at 881x378, Logs/Captures/R11): Slap screen is a different style from the board: neon yellow-green banks and lily pads, pale cyan water, flat cartoon cats (orange front-facing cat vs grey tabby are different art), red RETURN TO MENU button. Background repaint sent to Codex (Docs/ai/codex-slapbg-prompt.md). Cats and results screen restyle not started; needs Bryan's call.
- 2026-12-04: R6 Slap background (Assets/Art/SlapRound/Backgrounds/Slap_Round_BG_R6.png via library slapRound.background, original kept, backup Backups/GameVisualLibrary-before-slapbg-20261204.asset): muted palette, deep teal water, layout matches (Codex diff_check). 21/21 PlayMode pass. Checked in editor capture (Logs/Captures/R12) and the real player at 1280x720 and 1920x1080 (Logs/Captures/R12-match-*.png): no clipping. Still open: Slap cats (orange vs grey, front-facing) need a matching repaint (Bryan to approve), red Return to Menu button, results screen not captured at full size, commit.
- 2026-12-04: R6 Slap cats repainted by Codex part by part (Characters/Cat1|Cat2/Prepared_R6, installer SlapArtInstaller.InstallPaintedCats, old prefabs backed up in Assets/Art/SlapRound/Prefabs/Backup, library backup Backups/GameVisualLibrary-before-slapcats-20261204.asset). Return to Menu now a wood plank. 21/21 PlayMode pass. Captured in editor at 881x378 (Logs/Captures/R13). Still flat/bright: fish weapons and the shell shield; results screen and a full-size Slap capture not done; commit not done.
- 2026-12-04: R6 Slap equipment (Fish_Weapon_1-4_R6.png, Shield_R6.png) repainted by Codex, installed via SlapArtInstaller.InstallPaintedEquipment (originals kept; library backup Backups/GameVisualLibrary-before-slapequip-20261204.asset). 21/21 PlayMode pass; editor capture Logs/Captures/R14. Slap screen is now one consistent painted look. Not done: full-size real-player Slap capture, results screen check, Art Bible update, commit.
- 2026-12-04: Results screen restyled to the board palette: gold VICTORY title and score highlight, brass border, faint soft bubbles, walnut score panel, cream captions (MatchResultPresentation). Captured via new explicit test PhaseCaptureTests.CaptureFinalMatchResult (editor 881x378, Logs/Captures/R16). 21/21 PlayMode pass. Uncommitted. Still open: Exit Game button on the main menu is still bright red, full-size real-player Slap/result captures, Art Bible checklist.
