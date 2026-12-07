using System.Collections.Generic;
using CatFishSlap.Art;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    // Imports the approved sticker-wood v2 buttons and panels (Assets/Art/UI/R11, approved 2026-12-07) and assigns them
    // through DockTheme. Borders are in PNG pixels, order left, bottom, right, top (see Docs/Reference/StickerWood-v2/export).
    // Backup of the previous theme: Backups/DockTheme-before-v2-20261207.asset.
    // Headless: -executeMethod CatFishSlap.Phase5.Editor.StickerWoodV2Installer.Install
    public static class StickerWoodV2Installer
    {
        private const string Folder = "Assets/Art/UI/R11/";
        private const string ThemePath = "Assets/Resources/DockTheme.asset";

        private static readonly Dictionary<string, Vector4> Sheets = new Dictionary<string, Vector4>
        {
            { "btn-primary-idle", new Vector4(46, 60, 60, 46) }, { "btn-primary-pressed", new Vector4(46, 60, 60, 46) },
            { "btn-primary-disabled", new Vector4(46, 60, 60, 46) }, { "btn-secondary", new Vector4(46, 60, 60, 46) },
            { "btn-round-gear", Vector4.zero }, { "tab-selected", new Vector4(46, 0, 60, 0) },
            { "tab-unselected", new Vector4(46, 0, 60, 0) }, { "toggle-on", Vector4.zero }, { "toggle-off", Vector4.zero },
            { "panel-menu", new Vector4(62, 76, 76, 62) }, { "plank-notice", new Vector4(42, 56, 56, 42) },
            { "banner-round", new Vector4(178, 0, 192, 0) }, { "tooltip", Vector4.zero },
            { "bar-track", new Vector4(44, 0, 58, 0) }, { "bar-fill", new Vector4(26, 0, 26, 0) },
            { "frame-9slice", new Vector4(48, 48, 48, 48) }
        };

        [MenuItem("CatFishSlap/Playtest/Install Sticker Wood V2 Art")]
        public static void Install()
        {
            foreach (var pair in Sheets) Configure(pair.Key, pair.Value);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>(ThemePath);
            if (theme == null) throw new System.InvalidOperationException("DockTheme not found.");
            theme.woodButton = Load("btn-primary-pressed");
            theme.actionButton = Load("btn-primary-idle");
            theme.noticeSmall = Load("plank-notice");
            theme.menuFrame = Load("panel-menu");
            theme.sliderTrack = Load("bar-track");
            theme.sliderFill = Load("bar-fill");
            theme.settingsGear = Load("btn-round-gear");
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-V2] Sticker wood v2 buttons and panels imported and assigned.");
        }

        private static void Configure(string name, Vector4 border)
        {
            var path = Folder + name + ".png";
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new System.IO.FileNotFoundException("Missing " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static Sprite Load(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
            if (sprite == null) throw new System.InvalidOperationException("Sprite missing: " + name);
            return sprite;
        }
    }
}
