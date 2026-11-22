# Manual asset replacement guide

The gameplay board reads `Assets/Art/GameVisualLibrary.asset`. Replacing an assigned complete-card Sprite and running the game again changes the rendered card without code changes. The current temporary artwork includes seven RPS faces, all nine Fish faces, both card backs, and the CatFishSlap board. Copper Rock and Gold Rock are intentionally unassigned and appear as clearly labeled in-game cards until their artwork is supplied. The remaining UI, background, layered-card, and Slap fields may stay empty.

## Where artwork goes

Open `C:\Projects\CatFishSlap\Game` in Unity. In the Project window, expand `Assets > Art`:

| Folder | Put these PNGs here |
| --- | --- |
| `RPSCards` | Your nine Rock/Paper/Scissors cards and their optional layers or card back. |
| `FishCards` | Your nine Fish cards and their optional layers or card back. |
| `Board` | Your complete physical board image or separate board layers. |
| `UI` | Logo, buttons, panels, icons, and portraits when available. |
| `Backgrounds` | Menu, gameplay, and match-result backgrounds. |
| `SlapRound` | Slap-round background, hands, directions, countdown, impact, and result art. |

The RPSCards, FishCards, and Board folders now contain temporary PNGs. Do not put artwork in `Assets/Data/ScriptableObjects/Cards`; those are older gameplay-data examples, not this visual catalog.

## Import a PNG

1. Export your artwork as PNG. Transparent PNGs work well for card layers, icons, and hands. A complete printed card or board can be one PNG.
2. Drag the PNG from File Explorer into the matching `Assets/Art` folder in Unity's Project window. Unity will create a `.meta` file next to it; keep that file.
3. Click the PNG in the Project window. In the Inspector, set **Texture Type** to **Sprite (2D and UI)**, then click **Apply**. Use **Sprite Mode: Single** for one image per PNG. If a sheet contains multiple images, use **Multiple** and slice it in the Sprite Editor before assignment.
4. Check the Sprite preview and transparency. Keep the original aspect ratio of complete cards and the board.

## Assign artwork in the library

1. Select `Assets/Art/GameVisualLibrary.asset` in Unity's Project window.
2. In the Inspector, expand **Rps Cards**, **Fish Cards**, **Board**, **Ui**, **Backgrounds**, or **Slap Round**.
3. Drag a Sprite from the Project window onto the matching field, or click the small circle beside the field to choose it. Save the project after assigning.
4. For a complete physical card, assign **Complete Card** under that card's name. You may leave **Illustration**, **Frame**, and **Accent** empty.
5. **Complete Card** is what the current gameplay board renders. The **Illustration**, **Frame**, and **Accent** fields are reserved for a later layered-card presentation; assigning only layers will currently show the readable text fallback.

The RPS section has one entry for each combination of Copper/Iron/Gold and Rock/Paper/Scissors. The Fish section has Tilapia, Mackerel, Tuna, Squid, Pufferfish, Golden Tilapia, Ink Squid, Whale, and Wild Snake. Each card entry has its own complete-card and layered Sprite fields. The Board section accepts either a **Complete Board** image or separate optional board layers.

The library does not automatically search folders or match PNG filenames. Placing a file in a folder is only the first step; assigning it in the Inspector records which image belongs to which slot.

## Replace an image safely

- To update the pixels of an already-assigned PNG, keep its existing filename, path, and `.meta` file. Replace only the PNG contents, then return to Unity and let it reimport. The catalog reference should remain intact because the `.meta` GUID is unchanged.
- To rename or move an imported Sprite, do it inside Unity's Project window so Unity moves its `.meta` file with it. Do not delete a `.meta` file or regenerate its GUID.
- To switch to an entirely different Sprite, import the new PNG, assign it to the library field, check the Inspector reference, and only then consider removing the old PNG. Leave the old file in place if another field or asset still uses it.
- Before a large replacement, make a project backup or Git checkpoint that includes both PNGs and `.meta` files. If a library field shows **Missing**, restore the original PNG and `.meta` pair or reassign the intended Sprite.

The printed descriptions on these temporary physical cards are not gameplay rules. The digital Fish effects, weights, and match rules remain in the game's code and live status UI even if the printed description is outdated. After replacing art, run a match and check the relevant RPS/Fish card, deck back, and board in the gameplay screen. Make a new Windows build to see the change in the executable.
