# Illustrated Dock UI — asset catalog

This theme surrounds the supplied CatFishSlap artwork with original illustrated UI components. Existing logo, backgrounds, cards and character files are preserved.

## Inspector catalog
`Assets/Resources/DockTheme.asset` assigns all UI sprites and the display font. `DockUiStyle` loads this catalog. Reassign a field to change a UI component; do not overwrite supplied artwork.

## Original generated sprites
Stored in `Assets/Art/UI/Generated`. Created with the built-in image generation tool, transparent-background output, saved non-destructively. Shared direction: crisp hand-painted casual fishing-game UI, amber dock wood, brass gold bevels, dark walnut/teal interiors, orthographic front view, no baked text.

- MenuFrame: tall carved wood frame, dark teal center, gold fish ornament.
- PhaseBanner: wide walnut sign, amber scroll ends and gold trim.
- HudPanel: rounded walnut status panel, brass corner rivets.
- PortraitFrame: round amber/brass frame, teal center, small wave ornament.
- ActionButton: teal enamel action button, wood/gold rim.
- DangerButton: red lacquer exit/disconnect button, wood/gold rim.
- DirectionTile: cream square tile, wood/gold bevel; direction remains live UI text.
- HealthHeart: glossy red health heart, dark edge and gold highlight.
- WeightGauge: empty vertical iron/brass gauge, dark recessed center.
- MetalCardFrame: thin silver ornamental card border with transparent center, tinted by material at runtime.
- DockButton and DockPanel: original generated wooden button and panel from the preceding pass.

## Third-party credits
Lilita One by Juan Montoreano, SIL Open Font License. Downloaded from the Google Fonts official repository: https://github.com/google/fonts/tree/main/ofl/lilitaone . License included in `Assets/Art/UI/Fonts/OFL.txt`.

PVFX Foundry 1.2.0 by nerijs (Pixel VFX Studio), CC0 1.0: 16 sprite-sheet effects under `Assets/Resources/VisualEffects/PVFX` (hit, parry, slash, heal, water and more), played by `PvfxEffectPlayer` on Slap strikes. Source: https://nerijs.itch.io/pvfx-foundry . License, notices and source note are stored beside the sheets. Credit is optional: "VFX from PVFX Foundry by Pixel VFX Studio."

Kenney Particle Pack CC0 effects remain under `Assets/Resources/VisualEffects/Kenney`, with source and license files. They supply ripple, star and slash textures animated by the existing presentation system.

## Preservation and validation
Recovery code copy and original art hashes: `C:/Projects/CatFishSlap/Backups/UI-Illustrated-20261115`.
118 pre-existing non-generated art files matched their original SHA-256 hashes after theme integration.
First live-scene suite: 28 passed, 1 failed (Slap header exceeded its reserved height). Header corrected; final verification is recorded separately.

## Final verification — 2026-11-16

- Final PlayMode suite: PASS, 29 passed / 0 failed. Evidence: `C:/Projects/CatFishSlap/Logs/Tests/illustrated-ui-release.xml`.
- Regular Windows build and isolated development probe build: successful. Logs: `illustrated-ui-final-layout.log` and `illustrated-ui-final-probe.log` under `Logs/Builds`.
- Independent real Host/Client match: PASS. Both processes reported winner 1, score 2:0; both players picked pond cards; zero logged errors. Evidence: `C:/Projects/CatFishSlap/Logs/Playtests/Illustrated-PvP-Final/summary.json` and adjacent host/client logs.
- Graphical regular Windows checks at 940 x 800: menu, Normal bot start, pond card presentation, Host and Join inspected and exercised. Two independent regular players connected.
- Graphical full-screen probe at 1920 x 1080: victory screen (2:1), Play Again button/restart, pond refill with rising card/bubbles/ripples, Slap attacker/defender presentation, health portraits, direction controls, and strike presentation inspected directly in the actual game window. Evidence: `C:/Projects/CatFishSlap/Logs/Playtests/illustrated-final-slap1080-retry.log`; screenshots displayed in the Codex conversation. Screenshots were not exported as standalone files.
- The probe drove gameplay automatically; this final full-screen pass does not constitute manual clicking of every direction button or a listening test for every audio cue.
- The first full-screen launch conflicted with the still-running Unity test on localhost port 7777. It was stopped and retried after the test completed; the successful retry reported screen=1920x1080 and FINAL winner=1 score=2:1. Failed-attempt log retained.
- Earlier test failures (oversized Slap header and stale gauge hierarchy assertion) were corrected before the final 29/29 run.
- Supplied artwork: all 118 original tracked-by-manifest non-generated art files remained hash-identical. No gameplay or network rules intentionally changed.

## Delivery and limits

Regular player: `C:/Projects/CatFishSlap/Builds/Windows/CatFishSlap.exe`.
The test-only result driver is excluded from the regular build. Original supplied cat and card art is retained, so those illustrations deliberately differ from the reference mockups. This is an implemented illustrated theme, not a pixel-identical reproduction. The initial inspection found the Slap instruction line close to the lower ornamental edge; the completion pass below supersedes that limitation. Speaker output and subjective sound quality cannot be judged through the available tools.


## Completion pass — 2026-11-16

- Moved Slap heading, score and instruction centers to 43, 69 and 94 UI units below the top, giving the instruction line more clearance from the ornament without enlarging the header.
- Added `EveryCueContainsAudibleSamplesAndCanBeDispatched`: checks all 24 cue assets load, contain finite non-silent PCM samples and are accepted by the real SfxDirector. Each cue logs sample count and peak amplitude.
- Full PlayMode run: **30 passed, 0 failed**, including music switch/restoration, independent volume and mute, duplicate draw suppression, click-through burst cleanup, slash trail reset, repeated shield shatter, complete bot match, refill, results and replay.
- Evidence: `C:/Projects/CatFishSlap/Logs/Tests/ui-completion.xml` and `ui-completion.log`. The log contains 24 `[CFS-AUDIO-QA]` results.
- Preservation rechecked: **118 original art files, zero changed**. Existing unrelated Git changes retained; no commit/reset/cleanup performed.
- Regular Windows build succeeded: `C:/Projects/CatFishSlap/Logs/Builds/ui-completion-release.log`.
- Audio checks establish data/playback integration, not subjective listening quality or physical speaker output. No claim is made that every frame of every possible gameplay sequence was observed.
- Final rebuilt visual probe also succeeded (`Logs/Builds/ui-completion-probe.log`). Actual 1920 x 1080 Slap defender selection screen inspected: instruction text clears the lower banner trim, hearts/portraits, timer, three arrow-choice tiles and lock/return controls remain visible. Test window closed afterward. Log: `C:/Projects/CatFishSlap/Logs/Playtests/ui-completion-visual.log`.
- Final pass changed only Slap banner text placement, the audio regression test and this report. Prior real two-process PvP matching-result evidence remains in `Logs/Playtests/Illustrated-PvP-Final`; networking was not changed by this completion pass.

## R4 sprites (2026-12-04)
Card face, card backs, fish card frame, portrait frame, pile shadow, heart and trophy/fish icons, pond water and rock/paper/scissors paws in Assets/Art/UI/R4 were generated with ImageGen (Codex) for this project from the Art Bible style anchor and reviewed by eye; fish_card_back.png is a colour-shifted copy of rps_card_back.png. Candidates and prompts: Docs/Reference/Redesign-v1/sprites/README.md.



R5 (2026-12-04): gameplay background repainted by Codex (varied screws, muted banks in InGame_BG_R4.png; calm non-tiled water in InGame_BG_R5.png). Originals kept; library backups in Backups/.

R6 (2026-12-04): dealer cat repainted by Codex (three-quarter view, idle and deal poses); gauge rims and settings gear tinted brass.

R6 (2026-12-04): Slap round background repainted by Codex to the board palette (Slap_Round_BG_R6.png); original kept.

R6 (2026-12-04): Slap cats repainted by Codex to match the dealer (orange and grey tabby siblings); Return to Menu restyled as wood.
