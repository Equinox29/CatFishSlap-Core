using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Shared, original dock-wood UI shapes. Generated once so no stock art is shipped.
    public static class DockUiStyle
    {
        private static Sprite buttonSprite, panelSprite, plankSprite, portraitSprite;
        private static DockTheme theme;
        public static DockTheme Theme => theme != null ? theme : (theme = Resources.Load<DockTheme>("DockTheme"));
        public static Sprite MenuSprite => Theme != null ? Theme.menuFrame : PanelSprite;
        public static Sprite BannerSprite => Theme != null ? Theme.phaseBanner : PanelSprite;
        public static Sprite TileSprite => Theme != null ? Theme.directionTile : PanelSprite;
        public static readonly Color Cream = new Color(1f, 0.97f, 0.88f);
        public static void Banner(Image image) { Panel(image); Slice(image, BannerSprite); }
        public static Sprite NoticeSprite => Theme != null && Theme.noticeSmall != null ? Theme.noticeSmall : PanelSprite;
        public static Sprite ThresholdSprite => Theme != null && Theme.thresholdPanel != null ? Theme.thresholdPanel : PanelSprite;
        public static void Notice(Image image) { Panel(image); Slice(image, NoticeSprite); }
        public static void Threshold(Image image) { Panel(image); Slice(image, ThresholdSprite); }

        // Draws a 9-slice sprite with its corner art about 14 UI units wide, whatever the source size.
        public static float SliceScale(Sprite sprite, float targetCorner = 14f)
        {
            if (sprite == null) return 18f;
            var border = Mathf.Max(sprite.border.x, sprite.border.w);
            return border <= 0f ? 1f : Mathf.Max(1f, border / targetCorner);
        }

        public static void Slice(Image image, Sprite sprite, float targetCorner = 14f)
        {
            image.sprite = sprite;
            var sliced = sprite != null && sprite.border.sqrMagnitude > 0f;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            if (sliced) image.pixelsPerUnitMultiplier = SliceScale(sprite, targetCorner);
        }
        public static void Typography(Text text)
        {
            if (text == null) return;
            if (Theme != null && Theme.displayFont != null) text.font = Theme.displayFont;
            text.fontStyle = FontStyle.Normal;
            text.color = Cream;
            // Sticker lettering: light fill, thick near-black outline and a small drop shadow.
            var shadow = text.GetComponent<Shadow>();
            if (shadow == null) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.106f, 0.071f, 0.188f, 0.9f);
            shadow.effectDistance = new Vector2(0f, -3f);
            var outline = text.GetComponent<Outline>();
            if (outline == null) outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.106f, 0.071f, 0.188f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        public static Sprite ButtonSprite => Theme != null && Theme.woodButton != null ? Theme.woodButton : buttonSprite ?? (buttonSprite = MakeSprite("DockButton", 0));
        public static Sprite PanelSprite => Theme != null && Theme.hudPanel != null ? Theme.hudPanel : panelSprite ?? (panelSprite = MakeSprite("DockPanel", 1));
        public static Sprite PlankSprite => plankSprite ?? (plankSprite = MakeSprite("DockPlank", 2));
        public static Sprite PortraitSprite => Theme != null && Theme.portraitFrame != null ? Theme.portraitFrame : portraitSprite ?? (portraitSprite = MakePortraitSprite());

        public static void Panel(Image image)
        {
            Slice(image, PanelSprite);
            image.color = Color.white;
            image.raycastTarget = false;
        }

        public static void Button(Button button, Color accent)
        {
            var image = button.GetComponent<Image>();
            // "Exit Game" is a quiet, darker wood plank: a bright red button on the main menu competes with Play.
            var quietExit = Theme != null && button.name == "ExitButton";
            image.sprite = quietExit ? ButtonSprite : Theme == null ? ButtonSprite :
                button.name.Contains("Exit") || button.name.Contains("Disconnect") || button.name.Contains("ReturnToMenu")
                ? Theme.dangerButton : button.name.Contains("Start") || button.name.Contains("Lock") || button.name.Contains("Continue") || button.name.Contains("Boost") || button.name.Contains("PlayAgain") ? Theme.actionButton : ButtonSprite;
            foreach (var label in button.GetComponentsInChildren<Text>(true)) Typography(label);
            Slice(image, image.sprite);
            image.color = quietExit ? new Color(0.62f, 0.5f, 0.44f) : Color.white;
            var outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.14f, 0.82f, 0.76f, 0.95f);
            outline.effectDistance = new Vector2(2, -2);
            outline.enabled = false;

        }

        private static Sprite MakePortraitSprite()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "DockPortraitTexture";
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x, y), new Vector2(47.5f, 47.5f));
                var alpha = Mathf.Clamp01(47f - distance);
                var color = distance > 42f ? new Color(0.96f, 0.70f, 0.28f) :
                    distance > 38f ? new Color(0.22f, 0.09f, 0.05f) :
                    new Color(0.05f, 0.18f, 0.23f);
                color.a = alpha;
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeSprite(string name, int style)
        {
            const int width = 128, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = name + "Texture";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[width * height];
            var dark = new Color(0.18f, 0.075f, 0.045f);
            var wood = new Color(0.48f, 0.225f, 0.11f);
            var trim = new Color(0.87f, 0.55f, 0.23f);
            var amber = new Color(0.83f, 0.48f, 0.19f);
            var navy = new Color(0.025f, 0.105f, 0.15f);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var edge = Mathf.Min(x, width - 1 - x, y, height - 1 - y);
                var cx = Mathf.Max(13f - Mathf.Min(x, width - 1 - x), 0f);
                var cy = Mathf.Max(13f - Mathf.Min(y, height - 1 - y), 0f);
                var alpha = Mathf.Clamp01(13.6f - Mathf.Sqrt(cx * cx + cy * cy));
                var grain = Mathf.Sin(x * 0.17f + Mathf.Sin(y * 0.21f) * 1.6f) * 0.025f +
                            Mathf.Sin(y * 0.46f + x * 0.035f) * 0.025f;
                Color color;
                if (edge < 3) color = dark;
                else if (edge < 6) color = trim;
                else if (style == 1 && edge >= 13) color = navy;
                else if (style == 0 && edge >= 10)
                    color = amber * (0.94f + y / 380f + grain);
                else
                    color = wood * (1.02f + grain);
                if (style == 2 && (Mathf.Abs(y - 17) <= 1 || Mathf.Abs(y - 47) <= 1))
                    color = dark * 0.82f;
                if (style == 0 && y > 45 && edge >= 10) color *= 0.84f;
                color.a = alpha;
                pixels[y * width + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(16, 16, 16, 16));
        }
    }
}

