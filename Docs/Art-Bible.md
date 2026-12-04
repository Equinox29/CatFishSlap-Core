# CatFishSlap Art Bible (DRAFT, needs Bryan's decisions)

Status: draft written 2026-12-04 after a visual audit of two screens (main menu, bot match) from the existing Windows build. Colors marked "~" were sampled from screenshots and must be confirmed with Unity's color picker. Nothing here has been applied to the game yet.

## 1. Why the game looks mixed

The art comes from three different sources (see `Docs/Illustrated-Dock-UI.md`):

1. **Supplied art:** logo, backgrounds, cards, the cat. Painterly or clean vector with dark outlines.
2. **Generated UI sprites:** menu frame, banner, HUD panel, buttons, hearts, gauge (`Assets/Art/UI/Generated`, catalog in `Assets/Resources/DockTheme.asset`).
3. **Runtime UI:** flat panels and plain text built in code.

Each source has its own outline weight, texture and lighting, so screens read as assembled, not designed. The rules below exist to make one visual language out of all three.

## 2. Direction (DECISION NEEDED)

Working title: **"Cozy hand-painted fishing dock."** Warm wood and brass against cool water, readable first, pretty second.

- **Option A (recommended): painterly everywhere.** Every UI piece gets the same wood grain, brass bevel and dark-outline treatment as the dock and frame.
- **Option B: flat vector everywhere.** Repaint the background and frame as clean shapes to match the cat and cards. More rework.

Pick one before changing assets. Mixing is the problem, not either style.

**DECIDED 2026-12-04 (Bryan): Option A, painterly everywhere.** Consequences:
- The painted dock, pond, frame and logo set the reference look.
- The flat vector pieces (cat, hearts, card art, flat HUD panels, plain buttons) get repainted or replaced to match: same brush texture, same dark outline weight, same top-right light.
- Generated UI sprites (`Assets/Art/UI/Generated`) are redone from one shared style sheet (section 8) or hand-painted.

**UI direction DECIDED 2026-12-04 (Bryan): back to the carved-wood dock UI.** The glossy blue/orange "V2" skin in the working tree (`Assets/Art/UI/V2`, installed through `DockTheme.asset`) is not the target. Wood and brass are the UI language; V2 files stay on disk, unused, until Bryan decides to delete them.

## 3. Palette

Two families plus one accent, used with restraint.

| Role | Color | Use |
|---|---|---|
| Water mid | ~`#2180A5` | pond, cool surfaces |
| Water deep | ~`#0F537F` | menu backdrop, depth |
| HUD navy | ~`#123A52` | panel interiors, banner |
| Dock walnut | ~`#793E2E` | planks, dark wood |
| Dock amber | ~`#8A4A22` / ~`#DF7215` | buttons, frame wood |
| Brass / gold | TBD | bevels, trim, highlights |
| Text | `#FFFFFF` on navy | all HUD text |
| Danger red | ~`#C54E38` | destructive actions only |
| Heart red | ~`#D9573F` | health only |

Rules:
- **One accent per screen.** The brightest thing should be the thing the player must act on, never Disconnect or Exit.
- **Red is reserved** for danger and health. Do not use it for decoration.
- **The logo's rainbow (yellow, blue, orange): DECIDED 2026-12-04 (Bryan), keep the logo unchanged.** It is the single colour exception; no other element uses those colours.

## 4. Typography

- **One typeface:** Lilita One (`Assets/Art/UI/Fonts`, SIL OFL). No second font.
- **Three sizes only:** Title, Label, Small. Do not size each button individually. Equal-rank buttons get equal text size.
- **Contrast:** at least 4.5:1. No pale tints on white (card tier words and "+2 KG" currently fail).
- **Minimum size:** the smallest text must stay readable at 1280x720.

## 5. Shape, outline, depth

- **One outline rule:** characters, cards and fish share one dark outline weight. UI pieces share one bevel style (dark edge, brass highlight).
- **One light direction:** the menu rays come from the top-right, so highlights top-right and shadows bottom-left everywhere. Confirm.
- **Contact shadows** under every card, pile and the cat. Nothing floats flat on the water.
- **Perspective:** the table is top-down. Characters on it should be top-down or three-quarter, or sit in a frame outside the table (portrait or edge). A front-on sticker cat on a top-down pond is the current mismatch.
- **No identical stamps:** repeated props (dock screws) need 3+ variants, small rotation and size jitter.

## 6. HUD rules

- **One primary number per stat,** with an icon. No duplicate encodings (the "HP 3/3" text next to three hearts).
- **Hierarchy:** match state (phase banner) first, then own stats, then rival, then system buttons.
- **System buttons (Disconnect/Leave, Settings):** small and muted. Use the right word for the mode: "Leave match" in a bot match.
- **No empty containers:** a panel with nothing to show (the Slap YOU/RIVAL gauge between phases) is hidden or shows a clear idle state.
- **Nothing overlaps HUD panels or the character:** keep card piles inside the pond rectangle.

## 7. Motion and feedback (principles, not yet audited)

- Ease-out on arrivals, ease-in on exits; no linear tweens.
- Every player action gets feedback within 100 ms (sound, scale pulse or particle).
- Hits get weight: brief hit-stop, screen shake sized to the damage, and an impact effect from the existing PVFX/Kenney sets.
- Stills cannot show this. It needs a recorded playtest review.

## 8. Rules for new assets

Before adding any generated or third-party asset:
1. It matches the chosen direction (section 2), palette and outline rule, or is repainted until it does.
2. Generated sprites start from one shared style reference sheet and prompt, not one-off prompts.
3. Source, license and credit go in `Docs/Illustrated-Dock-UI.md` (the existing credits section).
4. Never overwrite supplied artwork. Add and reassign through `DockTheme.asset`.

## 9. Review checklist (use on every screen)

- [ ] Only one accent color draws the eye, and it is the right thing.
- [ ] One font, three sizes, contrast OK at 1280x720 and 1920x1080.
- [ ] All pieces share outline, bevel and light direction.
- [ ] No overlaps, no empty panels, no duplicate stat encodings.
- [ ] Screenshots taken before and after, compared side by side.

## 10. Open decisions for Bryan

1. ~~Option A (painterly) or Option B (flat vector)?~~ Decided: A, painterly.
2. ~~Re-tint the rainbow logo, or keep it as the one exception?~~ DECIDED 2026-12-04 (Bryan): keep the logo as it is, the one colour exception.
3. Replace the front-on cat with a top-down version, or move it to a portrait frame?
4. Hand-paint, commission, or keep generating? (A generator needs the style sheet from section 8.)
5. Confirm the sampled colors and fill the brass/gold value.

### Added 2026-12-04 from the Codex reference review (`Docs/Reference/Redesign-v1/`)

The reference images (menu, RPS, Slap) are generated, re-painted art, not our assets. Compared with this bible they mostly pass; these points are still open:

6. **Rainbow logo vs one accent (logo kept as is, decided 2026-12-04).** Keep everything else on the screen calmer so the logo is the only exception. The logo appears on every reference screen and competes with the single amber accent (this is open decision 2). On Slap, the brass YOU gauge fill is also close in tone to the Lock Pattern button; keep gauge fills clearly duller than the action button.
7. **One world across screens.** The reference Slap screen is a bright daytime pond with hills, while RPS is a dark pond on a dock and the menu is underwater. Pick one lighting and setting for all screens, or state which transitions are intended.
8. **Menu clutter.** The reference menu adds a cat portrait and three fish cards on the right. This conflicts with the quiet-menu idea (section 6: no extra copy). Decide whether the menu shows them or stays empty.
9. **Slap arrow tiles.** The reference shows left, right, left for attacks 1 to 3. Codex chose this sequence; check it against the real direction tiles before copying it.
10. **Logo spacing.** In the reference the logo touches or crowds the phase banner on RPS and Slap. Keep a clear gap between the brand mark and the banner.
11. **Cat treatment proposal.** The reference uses a framed portrait on RPS and top-down three-quarter cats on Slap (still front-facing). Confirm this as the answer to open decision 3.
12. **Missing and unverified.** There is no results screen in the reference, and Codex had no screenshots of the current build to compare against, so its "improvements" rest on the audit notes. The brass colour is still undecided (open decision 5).
