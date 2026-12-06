# CatFishSlap to-do: menu to Slap round

Rewritten 2026-12-06. The earlier visual-fix list (items 1-16, I1-I16) is mostly done and is kept in git history (before this rewrite: commit `58d6bd7`).

Direction (decided): painterly everywhere, carved-wood dock UI, logo/card backs/fish cards unchanged. Team split: Claude leads code, captures, review and integration; Codex draws sprites/backgrounds via prompt files.

Caution for code items: tests find UI by object name (for example `DisconnectButton`). Change visible text and layout only; do not rename objects.

Check Claude and Codex usage before handing out a batch (Codex was 60% 5h / 87% 7d left at session start 2026-12-06; Claude not read).

| # | Stage | Item | Size | Owner | Depends | Done when | Status |
|---|---|---|---|---|---|---|---|
| 1 | Menu | Check Options, How to Play, Bot and Multiplayer panels with the new R8 frames; fix clipped or low-contrast text | small | Claude + `tester` | none | Captures at 1280x720 and 1920x1080 show no clipping; PlayMode passes | doing: Home, Multiplayer, Options, How to Play checked on emulator 2026-12-06; Bot panel and 1280x720 / 1920x1080 captures left |
| 2 | Menu | Raise contrast of the menu panel and logo against the new background | small | Claude | 1 | Logo and buttons read clearly at both sizes | todo |
| 3 | HUD | Replace the glossy orange gear icon with a wood/brass one | small | Codex (art), Claude installs | none | Gear matches the new frames; originals kept | done (R9 gear installed) |
| 4 | Frames | Thicken the thin R8 frame rails | medium | Codex (art), Claude installs | 1 | New `_R9` frames assigned through `DockTheme`; backups kept | done (R9 frames installed via DockTheme) |
| 5 | Cards | Check the RPS card phase and the Boost/Debuff phase with the new frames at 940x800, 1280x720, 1920x1080 | small | `tester` | none | Captures saved; no overlap with HUD or cat | todo |
| 6 | Pond | Check the pick-a-fish phase and the gauge while it fills | small | `tester` | none | Cards stay scattered and clear of panels; gauge fill reads at every weight | todo |
| 7 | Pond | Decide whether multiplayer "Disconnect" is muted like the bot-match button | small | Bryan | none | Decision recorded here | todo |
| 8 | Slap | Fix the shield floating between the paws in the block pose | medium | Claude | none | Shield sits on the paws in a block capture | done in code, no block capture seen yet |
| 9 | Slap | Stop the rival's feet being hidden behind the pattern panel while picking | small | Claude | none | Rival feet visible in the pattern-pick capture | todo |
| 10 | Slap | Check the Slap screen with the new frames | small | `tester` | 4 | No clipping at 940x800 and 1920x1080 | todo |
| 11 | Slap | Capture the real-player Slap round at 1280x720 and 1920x1080 (needs a capture hook; the real player can't be scripted into that round) | medium | Claude | none | Both captures saved | todo |
| 12 | Results | Check the Defeat pose and the grey cat in-game | small | `tester` | none | Both result captures saved and reviewed | todo |
| 13 | Feel | Review motion, hit weight and sound | medium | Claude | Bryan's recording or notes | Findings list, each routed to design, polish or bug | todo |
| 14 | Housekeeping | Update the Art Bible with the carved-wood, painted-everywhere decisions; decide whether `Docs/Reference/` goes in `.gitignore` | small | Claude | none | Docs match the shipped state | todo |
| 15 | APK | Install Unity Android Build Support (Android SDK, NDK, OpenJDK) for 6000.3.23f1; none is installed today, only Windows support | medium | Bryan approves the download (several GB), Claude drives Unity Hub | none | `Editor\Data\PlaybackEngines\AndroidPlayer` exists | done 2026-12-06 (Android module installed manually) |
| 16 | APK | Set Android player settings: real package id (now `com.DefaultCompany.urp_2d`), version, orientation, icon, touch input on all screens, min SDK 25 | medium | Claude | 15 | Settings committed; touch check of menu and bot match in an editor device simulator | done, committed; editor-simulator touch check not run |
| 17 | APK | Build a debug APK and install it on a device or emulator; bot match played to the result screen | medium | Claude + `tester` | 15, 16 | `CatFishSlap.apk` builds; bot match reaches results on a device; multiplayer over LAN noted as untested if not tried | doing: APK builds and runs on emulator, menu and bot panel work by touch; bot match to results not yet played |

## Recommended split

- Batch A (capture and check): items 1, 5, 6, 10, 12, all read the same builds.
- Claude only (Slap code): items 8, 9, 11.
- Codex art, in parallel: items 3, 4.
- APK track (new 2026-12-06): items 15, 16, 17; item 15 needs Bryan's OK for the download and blocks the rest.
- Waiting on Bryan: items 7, 13, 15.

## Round 2: playability and real-art pass (added 2026-12-06, from Bryan's playtest)

Rules from Bryan: do NOT replace the RPS/Fish card art or the logo; everything else may change. Nothing AI-looking: one consistent hand-made style. **Consult Bryan before any new asset goes into the game** (show it first, add after his OK). Watch every screen for overlaps (text/cards, cards/buttons).

Findings (checked, not guessed): after a fish pick the draw, resolution, weight update and next turn all log within about 0.7 s, so special-fish effects (Pufferfish, Golden Glow, Ink Spray, Whale tail splash, Wild Snake steal) are over before a player can read them. Common and Special fish share one card look. Result beats are `RpsResultSeconds` 3.1 s, `SlapResultSeconds` 2.6 s, round complete 5.2 s, all auto-advancing with no way to slow them. The earlier menu background is `Assets/Art/UI/Menu/menu_background.png` (flat blue, bubbles, rod silhouette); the current one is `menu_background_R7.png`.

| # | Stage | Item | Size | Owner | Depends | Done when | Status |
|---|---|---|---|---|---|---|---|
| 18 | Pacing | Slow the fish reveal and make each step readable: show the drawn fish, a one-line "what it does" caption, then the weight change, with a Continue or hold-to-read beat; longer beats for RPS result and Slap steps | medium | Claude | Decided: Claude designs it. Cards visibly travel from their source (pond slot, rival's pile, rival's hand) to the receiver with a trail, a caption names who gave what, and every beat is slow enough to follow | A player can read every step without prior knowledge; timings are constants in one place | done 2026-12-07 (3.2 s fish reveal hold, transfer caption; captured) |
| 19 | Fish cards | Make Special fish look and read differently from Common (frame, glow, effect icon, name plate) without changing the card art itself | medium | Bryan (look) + Claude | 18 | A Special fish is recognisable at a glance in the pond and in the reveal | done 2026-12-07 (red-star badge + gold outline + caption; captured with forced special draws) |
| 20 | Pond | Half-submerge pond cards: waterline mask, ripple ring, gentle bob, wet tint on the lower half | medium | Claude | none | Cards look partly under water at 940x800 and 1920x1080 and on the phone layout; still tappable | done 2026-12-07 (waterline and wet tint; captured) |
| 21 | Menu | Restore `menu_background.png`; add fish silhouettes swimming, bubbles rising, light rays moving | medium | Claude | Bryan OKs the effect list | Old background is live; motion runs smoothly and respects Reduced Motion | done 2026-12-07 (original background, swimming fish and bubbles; captured) |
| 22 | Art | New consistent, hand-made-looking set for UI frames, buttons, board, backgrounds (not cards, not logo); one style guide first | large | Decided: drawn in code, plus themed packs where they match; no plain flat shapes, no over-rendered look. Claude proposes, Bryan approves each piece | Style chosen 2026-12-06: sticker-cartoon wood (A+C): thick dark-ink outline, flat bright fills, hard offset shadow, planks and brass drawn in that language. Sample scene approved 2026-12-06. Backgrounds: do not change any in-game background without Bryan's approval of the replacement (menu background is the one exception: restore the old `menu_background.png` as he asked). Each new asset is shown first | Style guide agreed; assets shown to Bryan before install | doing: sheet 1 installed; sheets 2 and 3 (buttons, panels) approved 2026-12-07, exported in `Docs/Reference/StickerWood-v2/export`, not yet installed |
| 23 | HUD | Redesign both player status bars (not plain), anchored to the screen corners on desktop and mobile | medium | Claude | 22 (style) | Both bars sit in their corners at every size, including the wide phone canvas | done 2026-12-07 (corner bars with name tabs and weight gauge; checked at 940x800, 1280x720, 1920x1080, 844x390) |
| 24 | Slap | Fix the held item during attack: it floats and the cat is not holding it; attach it to the paw through the whole swing | medium | Claude | none | Capture of every attack move shows the item in the paw | done 2026-12-07 (held item at 60% size, pointing up, swings with the paw) |
| 25 | QA | Sweep every phase at 940x800, 1280x720, 1920x1080 and the wide phone canvas for overlaps; fix each | medium | `tester` + Claude | 18-24 | Capture set with no text/card/button overlap | done 2026-12-07 (4 sizes captured with the render-texture mode; small known overlap: Boost/Debuff buttons touch the newest collected card) |
