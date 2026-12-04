using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    // Imports the procedurally drawn V2 UI sprites (Tools/art/make_ui_v2.py) with the 9-slice
    // borders listed in Assets/Art/UI/V2/README.txt and assigns them to the DockTheme asset.
    public static class UiV2ArtInstaller
    {
        private const string Folder = "Assets/Art/UI/V2/";
        private const string ThemePath = "Assets/Resources/DockTheme.asset";

        // name -> (left, bottom, right, top); all zeros means an unsliced sprite.
        private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "StatPanel", new Vector4(52, 52, 52, 52) }, { "PortraitFrame", Vector4.zero },
            { "HeartFull", Vector4.zero }, { "HeartEmpty", Vector4.zero },
            { "ThresholdPanel", new Vector4(58, 53, 58, 83) }, { "GaugeTube", new Vector4(53, 69, 53, 69) },
            { "NoticeBanner", new Vector4(107, 48, 107, 48) }, { "NoticeSmall", new Vector4(83, 39, 83, 39) },
            { "ActionButton", new Vector4(39, 48, 39, 31) }, { "DangerButton", new Vector4(39, 48, 39, 31) },
            { "WoodButton", new Vector4(39, 48, 39, 31) }, { "DirectionTile", new Vector4(46, 46, 46, 46) },
            { "SettingsGear", Vector4.zero }, { "SettingsPanel", new Vector4(62, 62, 62, 62) },
            { "SliderTrack", new Vector4(26, 0, 26, 0) }, { "SliderFill", new Vector4(26, 0, 26, 0) },
            { "SliderKnob", Vector4.zero }, { "CardRim", new Vector4(36, 36, 36, 36) },
            { "MenuPanel", new Vector4(80, 80, 80, 110) }
        };

        [MenuItem("CatFishSlap/Playtest/Install V2 UI Art")]
        public static void Install()
        {
            foreach (var pair in Borders) Configure(pair.Key, pair.Value);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var theme = AssetDatabase.LoadAssetAtPath<DockTheme>(ThemePath);
            if (theme == null)
            {
                Debug.LogError("[CFS-UI-V2] DockTheme asset not found at " + ThemePath);
                return;
            }
            theme.hudPanel = Load("StatPanel");
            theme.portraitFrame = Load("PortraitFrame");
            theme.healthHeart = Load("HeartFull");
            theme.heartEmpty = Load("HeartEmpty");
            theme.thresholdPanel = Load("ThresholdPanel");
            theme.weightGauge = Load("GaugeTube");
            theme.phaseBanner = Load("NoticeBanner");
            theme.noticeSmall = Load("NoticeSmall");
            theme.actionButton = Load("ActionButton");
            theme.dangerButton = Load("DangerButton");
            theme.woodButton = Load("WoodButton");
            theme.directionTile = Load("DirectionTile");
            theme.settingsGear = Load("SettingsGear");
            theme.settingsPanel = Load("SettingsPanel");
            theme.sliderTrack = Load("SliderTrack");
            theme.sliderFill = Load("SliderFill");
            theme.sliderKnob = Load("SliderKnob");
            theme.metalCardFrame = Load("CardRim");
            theme.menuFrame = Load("MenuPanel");
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log("[CFS-UI-V2] V2 sprites imported and assigned to DockTheme.");
        }

        private static void Configure(string name, Vector4 border)
        {
            var path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[CFS-UI-V2] Missing texture " + path);
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
    }
}
