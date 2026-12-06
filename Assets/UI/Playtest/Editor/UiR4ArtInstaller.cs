using CatFishSlap.Art;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    // Imports the R4 sprites (Assets/Art/UI/R4, generated with ImageGen from the Art Bible style anchor)
    // and assigns them through DockTheme and the visual library. Supplied artwork files are not touched.
    // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.Install
    public static class UiR4ArtInstaller
    {
        private const string Folder = "Assets/Art/UI/R4/";
        private const string ThemePath = "Assets/Resources/DockTheme.asset";
        // Card backs are deliberately NOT replaced: Bryan wants the original backs (2026-12-04).

        [MenuItem("CatFishSlap/Playtest/Install R4 UI Art")]
        public static void Install()
        {
            foreach (var name in new[] { "rps_card_face", "rps_card_back", "fish_card_back", "fish_card_frame",
                "portrait_frame", "pile_shadow", "icon_trophy", "icon_fish", "icon_heart_full", "icon_heart_empty",
                "pond_water", "paw_rock", "paw_paper", "paw_scissors", "paw_halo" })
                Configure(name);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>(ThemePath);
            if (theme == null) { Debug.LogError("[CFS-R4] DockTheme not found"); return; }
            theme.portraitFrame = Load("portrait_frame");
            theme.healthHeart = Load("icon_heart_full");
            theme.heartEmpty = Load("icon_heart_empty");
            theme.rpsCardFace = Load("rps_card_face");
            theme.pawRock = Load("paw_rock");
            theme.pawPaper = Load("paw_paper");
            theme.pawScissors = Load("paw_scissors");
            theme.pawHalo = Load("paw_halo");
            theme.iconTrophy = Load("icon_trophy");
            theme.iconFish = Load("icon_fish");
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R4] R4 sprites imported and assigned.");
        }

        // Painted three-quarter dealer cat (Assets/Art/UI/R4/dealer_idle.png, dealer_deal.png).
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.InstallDealer
        [MenuItem("CatFishSlap/Playtest/Install R6 Dealer Cat")]
        public static void InstallDealer()
        {
            Configure("dealer_idle");
            Configure("dealer_deal");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>(ThemePath);
            if (theme == null) { Debug.LogError("[CFS-R6] DockTheme not found"); return; }
            theme.dealerIdle = Load("dealer_idle");
            theme.dealerDeal = Load("dealer_deal");
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R6] Dealer cat assigned: " + (theme.dealerIdle != null) + " / " + (theme.dealerDeal != null));
        }

        // First-person forearm sprites (stored upside down on purpose: the first-person half turn stands them up).
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.ImportFirstPersonArms
        [MenuItem("CatFishSlap/Playtest/Import First-Person Arms")]
        public static void ImportFirstPersonArms()
        {
            foreach (var name in new[] { "fparm_cat1", "fparm_cat2" })
            {
                var path = "Assets/Resources/SlapFpArms/" + name + ".png";
                AssetDatabase.ImportAsset(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogError("[CFS-FP] Missing " + path); continue; }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        // Restrained dock-timber frames (R8) replacing the ornate gold-scroll set. Each R8 file takes the import
        // settings and 9-slice border of the sprite it replaces; the originals stay in place.
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.InstallFramesR8
        [MenuItem("CatFishSlap/Playtest/Install R8 Frames")]
        public static void InstallFramesR8()
        {
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>("Assets/Resources/DockTheme.asset");
            if (theme == null) { Debug.LogError("[CFS-R8] DockTheme missing"); return; }
            var menu = ImportLike("Assets/Art/UI/Generated/MenuFrame.png", "Assets/Art/UI/R8/MenuFrame_R8.png");
            var hud = ImportLike("Assets/Art/UI/Generated/HudPanel.png", "Assets/Art/UI/R8/HudPanel_R8.png");
            var banner = ImportLike("Assets/Art/UI/Generated/PhaseBanner.png", "Assets/Art/UI/R8/PhaseBanner_R8.png");
            var portrait = ImportLike("Assets/Art/UI/R4/portrait_frame.png", "Assets/Art/UI/R8/PortraitFrame_R8.png");
            if (menu == null || hud == null || banner == null || portrait == null)
            { Debug.LogError("[CFS-R8] a frame sprite is missing; theme unchanged"); return; }
            // Same field-to-sprite mapping the old art used (HudPanel also served the threshold and settings panels).
            theme.menuFrame = menu;
            theme.hudPanel = theme.thresholdPanel = theme.settingsPanel = hud;
            theme.phaseBanner = theme.noticeSmall = banner;
            theme.portraitFrame = portrait;
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R8] frames assigned");
        }

        // Heavier timber rails plus a wood/brass gear. The sprite borders are tightened to the rail and
        // bracket width so the rails stay thick when DockUiStyle scales the corners down to game size.
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.InstallFramesR9
        [MenuItem("CatFishSlap/Playtest/Install R9 Frames")]
        public static void InstallFramesR9()
        {
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>("Assets/Resources/DockTheme.asset");
            if (theme == null) { Debug.LogError("[CFS-R9] DockTheme missing"); return; }
            // Vector4 order is (left, bottom, right, top).
            var menu = ImportLike("Assets/Art/UI/Generated/MenuFrame.png", "Assets/Art/UI/R9/MenuFrame_R9.png", new Vector4(140, 140, 140, 140));
            var hud = ImportLike("Assets/Art/UI/Generated/HudPanel.png", "Assets/Art/UI/R9/HudPanel_R9.png", new Vector4(110, 95, 110, 95));
            var banner = ImportLike("Assets/Art/UI/Generated/PhaseBanner.png", "Assets/Art/UI/R9/PhaseBanner_R9.png", new Vector4(110, 95, 110, 110));
            var gear = ImportLike("Assets/Art/UI/V2/SettingsGear.png", "Assets/Art/UI/R9/SettingsGear_R9.png", null);
            if (menu == null || hud == null || banner == null || gear == null)
            { Debug.LogError("[CFS-R9] a sprite is missing; theme unchanged"); return; }
            theme.menuFrame = menu;
            theme.hudPanel = theme.thresholdPanel = theme.settingsPanel = hud;
            theme.phaseBanner = theme.noticeSmall = banner;
            theme.settingsGear = gear;
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R9] frames and gear assigned");
        }

        // Sticker-wood set (R10), approved by Bryan 2026-12-06: thick ink outline, flat fills, hard shadow.
        // Each R10 file takes the import settings of the sprite it replaces; originals and a DockTheme backup stay.
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.InstallStickerR10
        [MenuItem("CatFishSlap/Playtest/Install R10 Sticker Wood")]
        public static void InstallStickerR10()
        {
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>("Assets/Resources/DockTheme.asset");
            if (theme == null) { Debug.LogError("[CFS-R10] DockTheme missing"); return; }
            const string dir = "Assets/Art/UI/R10/";
            Sprite Make(Sprite current, string file, float border)
            {
                var original = AssetDatabase.GetAssetPath(current);
                if (string.IsNullOrEmpty(original)) return null;
                return ImportLike(original, dir + file, border > 0f ? new Vector4(border, border, border, border) : (Vector4?)null);
            }
            var hud = Make(theme.hudPanel, "HudPanel_R10.png", 60);
            var banner = Make(theme.phaseBanner, "PhaseBanner_R10.png", 60);
            var notice = Make(theme.noticeSmall, "NoticeSmall_R10.png", 48);
            var wood = Make(theme.woodButton, "WoodButton_R10.png", 56);
            var action = Make(theme.actionButton, "ActionButton_R10.png", 56);
            var danger = Make(theme.dangerButton, "DangerButton_R10.png", 56);
            var tile = Make(theme.directionTile, "DirectionTile_R10.png", 60);
            var menu = Make(theme.menuFrame, "MenuFrame_R10.png", 72);
            var portrait = Make(theme.portraitFrame, "PortraitFrame_R10.png", 0);
            var heart = Make(theme.healthHeart, "HeartFull_R10.png", 0);
            var heartEmpty = Make(theme.heartEmpty, "HeartEmpty_R10.png", 0);
            if (hud == null || banner == null || notice == null || wood == null || action == null || danger == null ||
                tile == null || menu == null || portrait == null || heart == null || heartEmpty == null)
            { Debug.LogError("[CFS-R10] a sprite is missing; theme unchanged"); return; }
            theme.hudPanel = theme.thresholdPanel = theme.settingsPanel = hud;
            theme.phaseBanner = banner;
            theme.noticeSmall = notice;
            theme.woodButton = wood; theme.actionButton = action; theme.dangerButton = danger;
            theme.directionTile = tile; theme.menuFrame = menu; theme.portraitFrame = portrait;
            theme.healthHeart = heart; theme.heartEmpty = heartEmpty;
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R10] sticker wood assigned");
        }

        private static Sprite ImportLike(string originalPath, string newPath, Vector4? border)
        {
            var sprite = ImportLike(originalPath, newPath);
            if (sprite == null || border == null) return sprite;
            var importer = AssetImporter.GetAtPath(newPath) as TextureImporter;
            importer.spriteBorder = border.Value;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(newPath);
        }

        private static Sprite ImportLike(string originalPath, string newPath)
        {
            var original = AssetImporter.GetAtPath(originalPath) as TextureImporter;
            AssetDatabase.ImportAsset(newPath);
            var importer = AssetImporter.GetAtPath(newPath) as TextureImporter;
            if (original == null || importer == null) return null;
            var settings = new TextureImporterSettings();
            original.ReadTextureSettings(settings);
            importer.SetTextureSettings(settings);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = original.spriteBorder;
            importer.spritePixelsPerUnit = original.spritePixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(newPath);
        }

        // Painted result-screen cats (Assets/Resources/ResultCats/result_catN_victory|defeat.png).
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.ImportResultCats
        [MenuItem("CatFishSlap/Playtest/Import Result Cats")]
        public static void ImportResultCats()
        {
            foreach (var cat in new[] { 1, 2 })
                foreach (var outcome in new[] { "victory", "defeat" })
                {
                    var path = "Assets/Resources/ResultCats/result_cat" + cat + "_" + outcome + ".png";
                    AssetDatabase.ImportAsset(path);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) { Debug.LogError("[CFS-RESULT] Missing " + path); continue; }
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
            AssetDatabase.SaveAssets();
        }

        // Repainted Slap round background (Assets/Art/SlapRound/Backgrounds/Slap_Round_BG_R6.png).
        // The original Slap_Round_BG.png is kept; undo by restoring the library asset backup.
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.InstallSlapBackground
        [MenuItem("CatFishSlap/Playtest/Install R6 Slap Background")]
        public static void InstallSlapBackground()
        {
            const string path = "Assets/Art/SlapRound/Backgrounds/Slap_Round_BG_R6.png";
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogError("[CFS-R6] Missing " + path); return; }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>("Assets/Art/GameVisualLibrary.asset");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (library == null || sprite == null) { Debug.LogError("[CFS-R6] library or sprite missing"); return; }
            library.slapRound.background = sprite;
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R6] Slap background assigned.");
        }

        // Gameplay background with varied screws and muted banks (Assets/Art/Backgrounds/InGame_BG_R4.png).
        // The original InGame_BG.png is kept; undo by restoring the library asset backup.
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.UiR4ArtInstaller.InstallBackground
        [MenuItem("CatFishSlap/Playtest/Install R4 Background")]
        public static void InstallBackground()
        {
            const string path = "Assets/Art/Backgrounds/InGame_BG_R5.png";
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogError("[CFS-R4] Missing " + path); return; }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>("Assets/Art/GameVisualLibrary.asset");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (library == null || sprite == null) { Debug.LogError("[CFS-R4] library or sprite missing"); return; }
            library.backgrounds.gameplay = sprite;
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-R4] Gameplay background assigned.");
        }
        private static void Configure(string name)
        {
            var path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogError("[CFS-R4] Missing texture " + path); return; }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
    }
}
