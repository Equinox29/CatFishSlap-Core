---
name: cfs-audio-art-assets
description: Add, replace or organise CatFishSlap art and audio (card art, backgrounds, UI sprites, fonts, SFX, BGM, particle textures), including licensing and Unity import hygiene. Use for new fish/card art, replacing placeholder art, new sound cues, or asset audits.
---

# CatFishSlap art and audio assets

## Layout
- Art: `Assets/Art/{Backgrounds,Board,FishCards,RPSCards,SlapRound,UI}`; the runtime sprite lookup is `Assets/Art/GameVisualLibrary.asset` (`GameVisualLibrary.cs`).
- UI theme sprites and font: `Assets/Resources/DockTheme.asset`; generated UI sprites in `Assets/Art/UI/Generated`.
- Audio: `Assets/Audio/BGM`, `Assets/Audio/SFX/{Fish,RPS,Results,Slap,UI,Resources,Licenses}`. Cue mapping: `GameAudioLibrary`; playback: `SfxDirector` (local, cosmetic; 3 pooled `AudioSource` voices; volume key `CFS.SfxVolume`).
- Particle textures (CC0): `Assets/Resources/VisualEffects/Kenney`.
- Guides: `Docs/Manual-Asset-Replacement-Guide.md`, `Docs/Illustrated-Dock-UI.md`, `Docs/Asset-Organization-Audit.md`.

## Rules
1. **Do not overwrite supplied artwork.** Add new files or reassign references; keep originals (118 original art files are hash-tracked; backup under `C:\Projects\CatFishSlap\Backups`).
2. **Keep `.meta` files with their assets**; move/rename inside Unity or move both files together; never regenerate GUIDs.
3. **Licensing is mandatory.** Every third-party asset needs a source and license file next to it (see `Assets/Audio/SFX/Licenses/SFX-Sources.md`, `OFL.txt`, Kenney license files). Prefer CC0 or OFL; record author, URL and license. If unsure of the license, do not add it.
4. **No baked text** in sprites. Transparent backgrounds, consistent style: crisp hand-painted casual fishing-game look, amber wood, brass gold, dark walnut/teal.
5. **Wire through the catalogs** (`GameVisualLibrary`, `DockTheme`, `GameAudioLibrary`), never hard-coded paths in gameplay code.
6. Audio cues are triggered from published state changes (phase, serial, reveal step), not from RPCs of their own, so both players hear the same events.

## Import settings to check
- Sprites: Sprite (2D and UI), Mesh Type Full Rect for UI, 9-slice borders for panels/buttons (`Image.Type.Sliced`), sensible max size (cards no larger than needed), compression without visible artefacts, transparent edges without halos. Use `VisualEffectSpriteImporter` for effect sprites and `Tools/prepare_slap_art.py` for Slap art prep.
- Audio: short SFX as Decompress On Load or Compressed In Memory, mono for UI/SFX, loudness-consistent (leave headroom), BGM streaming. Avoid clipping when 3 voices overlap.
- Fonts: TMP font asset generated for any new glyph set; check license.

## Workflow for a new asset
1. Decide the slot (which catalog field or cue).
2. Add the file + license note; import and set import settings.
3. Assign in the catalog asset; run the PlayMode tests (`PlayableSceneTests`, `AudioPresentationTests`) with Unity closed for batchmode, or look at it in-game.
4. Report honestly: speaker output and subjective sound quality can't be judged by tools; say what you checked (e.g. file loaded, cue triggered) versus what needs a human listen.
