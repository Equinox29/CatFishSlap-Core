using CatFishSlap.Art;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    public static class MainMenuAssetInstaller
    {
        private const string Folder = "Assets/Art/UI/Menu/";

        [MenuItem("CatFishSlap/Playtest/Assign Phase 7A Menu Art")]
        public static void Install()
        {
            var background = Import(Folder + "menu_background.png", false);
            var logo = Import(Folder + "game_logo.png", true);
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>(
                "Assets/Art/GameVisualLibrary.asset");
            if (library == null) throw new System.InvalidOperationException("GameVisualLibrary is missing.");
            if (library.backgrounds.mainMenu != background || library.ui.gameLogo != logo)
            {
                library.backgrounds.mainMenu = background;
                library.ui.gameLogo = logo;
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[CFS-MENU] Phase 7A menu sprites imported and assigned.");
        }

        // Realistic painted menu background. The original menu_background.png is kept; undo by restoring the
        // library asset backup. Headless: -executeMethod CatFishSlap.Phase5.Editor.MainMenuAssetInstaller.InstallR7Background
        [MenuItem("CatFishSlap/Playtest/Install R7 Menu Background")]
        public static void InstallR7Background()
        {
            var background = Import(Folder + "menu_background_R7.png", false);
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>("Assets/Art/GameVisualLibrary.asset");
            if (library == null) throw new System.InvalidOperationException("GameVisualLibrary is missing.");
            library.backgrounds.mainMenu = background;
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-MENU] R7 menu background assigned.");
        }

        // Restores the original menu background (requested 2026-12-06; R7 looked AI generated).
        // Headless: -executeMethod CatFishSlap.Phase5.Editor.MainMenuAssetInstaller.RestoreOriginalBackground
        [MenuItem("CatFishSlap/Playtest/Restore Original Menu Background")]
        public static void RestoreOriginalBackground()
        {
            var background = Import(Folder + "menu_background.png", false);
            var library = AssetDatabase.LoadAssetAtPath<GameVisualLibrary>("Assets/Art/GameVisualLibrary.asset");
            if (library == null) throw new System.InvalidOperationException("GameVisualLibrary is missing.");
            library.backgrounds.mainMenu = background;
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-MENU] Original menu background assigned.");
        }

        private static Sprite Import(string path, bool transparency)
        {
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new System.IO.FileNotFoundException("Menu PNG missing: " + path);
            var changed = importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.alphaIsTransparency != transparency || importer.maxTextureSize != 2048;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = transparency;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new System.InvalidOperationException("Menu Sprite import failed: " + path);
            return sprite;
        }
    }
}
