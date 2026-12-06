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
