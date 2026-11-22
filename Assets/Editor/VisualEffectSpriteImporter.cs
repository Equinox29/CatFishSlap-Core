using UnityEditor;
using UnityEngine;
using CatFishSlap.Phase5;

namespace CatFishSlap.Editor
{
    // Import only selected CC0 effects and original CatFishSlap UI art as sprites.
    public sealed class VisualEffectSpriteImporter : AssetPostprocessor
    {
        public static void PrepareSprites()
        {
            foreach (var path in new[]
            {
                "Assets/Resources/VisualEffects/Kenney/circle_02.png",
                "Assets/Resources/VisualEffects/Kenney/star_02.png",
                "Assets/Resources/VisualEffects/Kenney/slash_02.png",
                "Assets/Art/UI/Generated/DockButton.png",
                "Assets/Art/UI/Generated/DockPanel.png"
            })
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                    throw new System.InvalidOperationException("UI sprite import failed: " + path);
            }
            InstallTheme();
            Debug.Log("[CFS-UI] Illustrated theme imported and assigned.");
        }

        private static void InstallTheme()
        {
            const string path = "Assets/Resources/DockTheme.asset";
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>(path);
            if (theme == null) { theme = ScriptableObject.CreateInstance<DockTheme>(); AssetDatabase.CreateAsset(theme, path); }
            theme.menuFrame = Load("MenuFrame"); theme.phaseBanner = Load("PhaseBanner");
            theme.hudPanel = Load("HudPanel"); theme.portraitFrame = Load("PortraitFrame");
            theme.woodButton = Load("DockButton"); theme.actionButton = Load("ActionButton");
            theme.directionTile = Load("DirectionTile");
            theme.dangerButton = Load("DangerButton");
            theme.healthHeart = Load("HealthHeart"); theme.weightGauge = Load("WeightGauge");
            theme.metalCardFrame = Load("MetalCardFrame");
            theme.displayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/LilitaOne-Regular.ttf");
            const string fontPath = "Assets/Art/UI/Fonts/LilitaOne-SDF.asset";
            theme.displayFontTmp = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(fontPath);
            if (theme.displayFontTmp == null)
            {
                theme.displayFontTmp = TMPro.TMP_FontAsset.CreateFontAsset(theme.displayFont);
                AssetDatabase.CreateAsset(theme.displayFontTmp, fontPath);
                AssetDatabase.AddObjectToAsset(theme.displayFontTmp.material, theme.displayFontTmp);
                foreach (var atlas in theme.displayFontTmp.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, theme.displayFontTmp);
                theme.displayFontTmp.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /:-+.!?()|");
                EditorUtility.SetDirty(theme.displayFontTmp);
            }
            EditorUtility.SetDirty(theme); AssetDatabase.SaveAssets();
        }
        private static Sprite Load(string name)
        {
            var path = "Assets/Art/UI/Generated/" + name + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new System.InvalidOperationException("Missing theme sprite " + path);
            return sprite;
        }

        private void OnPreprocessTexture()
        {
            var licensedEffect = assetPath.StartsWith("Assets/Resources/VisualEffects/Kenney/",
                System.StringComparison.Ordinal);
            var originalUi = assetPath.StartsWith("Assets/Art/UI/Generated/",
                System.StringComparison.Ordinal);
            if ((!licensedEffect && !originalUi) ||
                !assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.spriteImportMode = SpriteImportMode.Single;
            if (originalUi)
            {
                importer.GetSourceTextureWidthAndHeight(out var w, out var h);
                var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                var horizontal = name == "MenuFrame" ? 0.18f : 0.15f;
                var vertical = name == "MenuFrame" ? 0.13f : 0.23f;
                importer.spriteBorder = new Vector4(w * horizontal, h * vertical, w * horizontal, h * vertical);
                importer.maxTextureSize = 2048;
            }
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}