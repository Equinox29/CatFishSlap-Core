using CatFishSlap.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Presentation only. The moved scene buttons keep their original listeners and serialized references.
    public sealed class MainMenuPresentation : MonoBehaviour
    {
        public enum Page { Home, Bot, Multiplayer, Options, HowToPlay }

        private static readonly Color Navy = new Color(0.025f, 0.11f, 0.21f, 0.91f);
        private static readonly Color DeepBlue = new Color(0.055f, 0.23f, 0.36f, 0.96f);
        private static readonly Color BrightAqua = new Color(0.12f, 0.73f, 0.80f, 1f);
        private static readonly Color HoverAqua = new Color(0.22f, 0.88f, 0.92f, 1f);
        private static readonly Color MutedAqua = new Color(0.10f, 0.43f, 0.53f, 0.98f);
        private static readonly Color Gold = new Color(1f, 0.72f, 0.31f, 1f);

        private RectTransform menu;
        private RectTransform background;
        private RectTransform shell;
        private InputField addressField;
        private float keyboardLift;
        private RectTransform logoViewport;
        private RectTransform logoImage;
        private RectTransform content;
        private CanvasGroup[] pages;
        private Sprite roundedSprite;
        private Texture2D roundedTexture;
        private Vector2 lastSize;
        private float logoTime;
        private float pageTime;
        private bool ready;

        public Page CurrentPage { get; private set; }
        public Sprite BackgroundSprite { get; private set; }
        public Sprite LogoSprite { get; private set; }

        public void Initialize(RectTransform menuRoot, GameVisualLibrary library)
        {
            if (ready) return;
            menu = menuRoot;
            BackgroundSprite = library.backgrounds.mainMenu;
            LogoSprite = library.ui.gameLogo;
            if (BackgroundSprite == null || LogoSprite == null)
                Debug.LogError("[CFS-MENU] Menu background or logo is unassigned in GameVisualLibrary.");

            var oldLayout = menu.GetComponent<VerticalLayoutGroup>();
            if (oldLayout != null) oldLayout.enabled = false;
            var oldImage = menu.GetComponent<UnityEngine.UI.Image>();
            if (oldImage != null) { oldImage.color = Color.clear; oldImage.raycastTarget = false; }
            menu.anchorMin = Vector2.zero;
            menu.anchorMax = Vector2.one;
            menu.pivot = new Vector2(0.5f, 0.5f);
            menu.offsetMin = menu.offsetMax = Vector2.zero;

            roundedSprite = MakeRoundedSprite();
            background = Image("UnderwaterBackground", menu, BackgroundSprite, Color.white).rectTransform;
            background.SetAsFirstSibling();
            // Swimming fish, light caustics and bubbles over the painted water (honours Reduced Motion).
            background.gameObject.AddComponent<PondFishShadows>();
            shell = Image("MenuShell", menu, DockUiStyle.MenuSprite, Color.white).rectTransform;
            DockUiStyle.Slice(shell.GetComponent<UnityEngine.UI.Image>(), DockUiStyle.MenuSprite, 22f);
            shell.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            logoViewport = Rect("LogoViewport", shell);
            logoViewport.gameObject.AddComponent<RectMask2D>();
            logoImage = Image("CatFishSlapLogo", logoViewport, LogoSprite, Color.white).rectTransform;
            logoImage.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;

            content = Rect("MenuContent", shell);
            pages = new CanvasGroup[5];
            pages[(int)Page.Home] = MakePage("HomePanel");
            pages[(int)Page.Bot] = MakePage("BotPanel");
            pages[(int)Page.Multiplayer] = MakePage("MultiplayerPanel");
            pages[(int)Page.Options] = MakePage("OptionsPanel");
            pages[(int)Page.HowToPlay] = MakePage("HowToPlayPanel");

            var home = pages[(int)Page.Home].transform;
            HideLegacy(Required("Title"));
            // Visual hierarchy: one dominant action, two supporting ones, and a quiet exit.
            AddHeading(home, "Pick cards. Catch fish. Slap.", 22, 30);
            var playButton = CreateButton(home, "PlayVsBotButton", "PLAY VS BOT", 70, BrightAqua, HoverAqua);
            playButton.onClick.AddListener(() => Show(Page.Bot));
            var playLabel = playButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (playLabel != null) playLabel.fontSize = 38;
            CreateButton(home, "MultiplayerButton", "MULTIPLAYER", 48, DeepBlue, MutedAqua)
                .onClick.AddListener(() => Show(Page.Multiplayer));
            CreateButton(home, "OptionsButton", "OPTIONS", 48, DeepBlue, MutedAqua)
                .onClick.AddListener(() => Show(Page.Options));
            CreateButton(home, "HowToPlayButton", "HOW TO PLAY", 48, DeepBlue, MutedAqua)
                .onClick.AddListener(() => Show(Page.HowToPlay));
            MoveButton("ExitButton", home, 44, new Color(0.17f, 0.27f, 0.34f),
                new Color(0.43f, 0.20f, 0.27f), "EXIT GAME");
            var exitText = home.Find("ExitButton").GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (exitText != null) exitText.fontSize = 21;

            var bot = pages[(int)Page.Bot].transform;
            MoveLabel("BotHeading", bot, 42, "PLAYER VS BOT", 25, Gold);
            AddHeading(bot, "Choose your opponent", 19, 30);
            var row = Required("BotDifficultyRow");
            row.SetParent(bot, false);
            SetHeight(row, 50);
            foreach (var name in new[] { "BotEasyButton", "BotNormalButton", "BotHardButton" })
                StyleButton(row.Find(name).GetComponent<UnityEngine.UI.Button>(),
                    DeepBlue, MutedAqua, 18);
            MoveButton("StartBotMatchButton", bot, 56, BrightAqua, HoverAqua, "START MATCH");
            MakeBack(bot);

            var multiplayer = pages[(int)Page.Multiplayer].transform;
            MoveLabel("PvpHeading", multiplayer, 38, "MULTIPLAYER", 25, Gold);
            MoveLabel("ServerIpLabel", multiplayer, 18, "SERVER IP ADDRESS", 15,
                new Color(0.72f, 0.91f, 0.95f));
            var address = Required("IPAddress");
            address.SetParent(multiplayer, false);
            SetHeight(address, 44);
            addressField = address.GetComponent<InputField>();
            addressField.shouldHideMobileInput = true; // type in the game's own field, not a keyboard-covering bar
            StyleInput(addressField);
            MoveButton("HostButton", multiplayer, 48, BrightAqua, HoverAqua, "HOST GAME");
            MoveButton("JoinButton", multiplayer, 48, DeepBlue, MutedAqua, "JOIN GAME");
            MoveLabel("ConnectionStatus", multiplayer, 24, null, 17,
                new Color(0.75f, 0.96f, 0.96f));
            MoveLabel("ErrorMessage", multiplayer, 38, null, 16, Gold);
            MakeBack(multiplayer);

            var options = pages[(int)Page.Options].transform;
            AddHeading(options, "OPTIONS", 25, 42);
            AddHeading(options, "Set the mood beneath the waves", 18, 32);
            var volume = Required("MusicVolume");
            volume.SetParent(options, false);
            SetHeight(volume, 52);
            StyleVolume(volume);
            var sfxVolume = Required("SfxVolume");
            sfxVolume.SetParent(options, false);
            SetHeight(sfxVolume, 52);
            StyleVolume(sfxVolume);
            var motion = CreateButton(options, "ReducedMotionButton", "", 44, DeepBlue, MutedAqua);
            UpdateMotionLabel(motion);
            motion.onClick.AddListener(() =>
            {
                PlayerPrefs.SetInt("CFS_ReducedMotion", PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? 0 : 1);
                PlayerPrefs.Save();
                UpdateMotionLabel(motion);
            });
            MakeBack(options);

            var guide = pages[(int)Page.HowToPlay].transform;
            AddHeading(guide, "HOW TO PLAY", 25, 42);
            AddHeading(guide, "1  Choose an RPS card. The winner picks Fish first.", 18, 58);
            AddHeading(guide, "2  Pick a face-down Fish from the pond. Every spot refills.", 18, 70);
            AddHeading(guide, "3  At 30 kg, pick three Slap moves and lock them.", 18, 70);
            MakeBack(guide);

            ready = true;
            Show(Page.Home, true);
            Layout(menu.rect.size);
        }

        private static void UpdateMotionLabel(Button button)
        {
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.text = "REDUCED MOTION: " +
                (PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? "ON" : "OFF");
        }

        private void OnEnable()
        {
            if (ready) Show(Page.Home, true);
        }

        // On phones the on-screen keyboard covers the lower part of the screen; slide the menu card up
        // so the IP field and the Join button stay visible while typing.
        private void LiftAboveKeyboard()
        {
            var target = 0f;
            if (addressField != null && addressField.isFocused && TouchScreenKeyboard.visible)
            {
                var keyboardPx = TouchScreenKeyboard.area.height;
                keyboardPx = Mathf.Max(keyboardPx, Screen.height * 0.64f); // area can under-report on some keyboards
                var corners = new Vector3[4];
                ((RectTransform)addressField.transform).GetWorldCorners(corners);
                var canvas = menu.GetComponentInParent<Canvas>();
                var scale = canvas != null ? Mathf.Max(0.01f, canvas.scaleFactor) : 1f;
                var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                var fieldBottomPx = RectTransformUtility.WorldToScreenPoint(cam, corners[0]).y - keyboardLift * scale;
                target = Mathf.Max(0f, (keyboardPx + 70f - fieldBottomPx) / scale);
                target = Mathf.Min(target, menu.rect.height * 0.5f);
            }
            if (Mathf.Abs(target - keyboardLift) < 0.5f && target == 0f && keyboardLift == 0f) return;
            keyboardLift = Mathf.MoveTowards(keyboardLift, target, 2400f * Time.unscaledDeltaTime);
            shell.anchoredPosition = new Vector2(shell.anchoredPosition.x, keyboardLift);
        }

        private void Update()
        {
            if (!ready) return;
            if (menu.rect.size != lastSize) Layout(menu.rect.size);
            LiftAboveKeyboard();
            logoTime += Time.unscaledDeltaTime;
            var still = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1;
            var entrance = still ? 1f : Mathf.Clamp01(logoTime / 0.55f);
            var ease = 1f - Mathf.Pow(1f - entrance, 3f);
            var bounce = Mathf.Sin(entrance * Mathf.PI * 2f) * (1f - entrance) * 5f;
            logoImage.anchoredPosition = new Vector2(logoImage.anchoredPosition.x,
                -23.5f * (logoImage.rect.width / 750f) + (1f - ease) * 18f + bounce +
                (still ? 0 : Mathf.Sin(logoTime * 1.8f) * 3f));
            logoImage.localScale = Vector3.one * (0.94f + 0.06f * ease);
            pageTime += Time.unscaledDeltaTime;
            var group = pages[(int)CurrentPage];
            var t = still ? 1f : Mathf.Clamp01(pageTime / 0.19f);
            group.alpha = t * t * (3f - 2f * t);
            ((RectTransform)group.transform).anchoredPosition = new Vector2(0, (1f - t) * -10f);
        }

        public void Show(Page page, bool immediate = false)
        {
            if (!ready) return;
            CurrentPage = page;
            pageTime = immediate ? 1f : 0f;
            for (var i = 0; i < pages.Length; i++)
            {
                var active = i == (int)page;
                pages[i].gameObject.SetActive(active);
                pages[i].blocksRaycasts = active;
                pages[i].interactable = active;
                pages[i].alpha = active && immediate ? 1f : 0f;
            }
        }

        public void Layout(Vector2 size)
        {
            if (!ready || size.x <= 0 || size.y <= 0) return;
            lastSize = size;
            var ratio = BackgroundSprite == null ? 16f / 9f :
                (float)BackgroundSprite.rect.width / BackgroundSprite.rect.height;
            var height = Mathf.Max(size.y, size.x / ratio);
            background.anchorMin = background.anchorMax = new Vector2(0.5f, 0.5f);
            background.pivot = new Vector2(0.5f, 0.5f);
            background.sizeDelta = new Vector2(height * ratio, height);
            // Keep the fishing rod in view when a narrow screen requires horizontal cropping.
            background.anchoredPosition = new Vector2(-Mathf.Max(0f, background.sizeDelta.x - size.x) * 0.5f, 0f);
            var margin = Mathf.Clamp(size.x * 0.025f, 20f, 38f);
            var width = Mathf.Min(505f, size.x * 0.55f);
            shell.anchorMin = shell.anchorMax = new Vector2(0, 0.5f);
            shell.pivot = new Vector2(0, 0.5f);
            shell.sizeDelta = new Vector2(width, Mathf.Min(720f, size.y - margin * 2f));
            shell.anchoredPosition = new Vector2(margin, 0);
            // On short canvases (wide phones) shrink the logo so the home buttons, Exit included, stay inside the frame.
            const float homeContentHeight = 354f; // buttons, heading and spacing on the home page
            var logoFit = Mathf.Clamp((shell.sizeDelta.y - 84f - homeContentHeight) / 242f, 0.55f, 1f);
            var logoWidth = Mathf.Min(width - 44f, 410f) * logoFit;
            logoViewport.anchorMin = logoViewport.anchorMax = new Vector2(0.5f, 1f);
            logoViewport.pivot = new Vector2(0.5f, 1f);
            logoViewport.sizeDelta = new Vector2(logoWidth, 242f * logoFit);
            logoViewport.anchoredPosition = new Vector2(0, -16f);
            var scale = logoWidth / 609f;
            logoImage.anchorMin = logoImage.anchorMax = new Vector2(0.5f, 0.5f);
            logoImage.pivot = new Vector2(0.5f, 0.5f);
            logoImage.sizeDelta = new Vector2(750f * scale, 1050f * scale);
            logoImage.anchoredPosition = new Vector2(-7.5f * scale, -23.5f * scale);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(42f, 42f);
            content.offsetMax = new Vector2(-42f, -(28f + 242f * logoFit));
        }

        private CanvasGroup MakePage(string name)
        {
            var rect = Rect(name, content);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = name == "MultiplayerPanel" ? 8f : 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rect.gameObject.AddComponent<CanvasGroup>();
        }

        private void MakeBack(Transform parent) => CreateButton(parent, "BackButton", "BACK", 46,
            DeepBlue, MutedAqua).onClick.AddListener(() => Show(Page.Home));

        private void MoveButton(string name, Transform parent, float height, Color normal, Color hover,
            string caption)
        {
            var button = Required(name).GetComponent<UnityEngine.UI.Button>();
            button.transform.SetParent(parent, false);
            SetHeight(button.transform, height);
            StyleButton(button, normal, hover, 19);
            var text = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (text != null) text.text = caption;
        }

        private void StyleButton(UnityEngine.UI.Button button, Color normal, Color hover, int fontSize)
        {
            var image = button.GetComponent<UnityEngine.UI.Image>();
            DockUiStyle.Button(button, normal);
            image.raycastTarget = true;
            var text = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (text != null)
            {
                text.fontSize = fontSize + 4;
                text.resizeTextForBestFit = false;
                DockUiStyle.Typography(text);
                text.fontStyle = FontStyle.Normal;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = DockUiStyle.Cream;
                text.raycastTarget = false;
            }
            var tmp = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null) { tmp.color = DockUiStyle.Cream; if (DockUiStyle.Theme != null) tmp.font = DockUiStyle.Theme.displayFontTmp; tmp.fontStyle = FontStyles.Normal; tmp.fontSize = 27;
                tmp.outlineWidth = 0.18f; tmp.outlineColor = new Color32(54, 23, 8, 255); }
            var feedback = button.GetComponent<MenuButtonFeedback>();
            if (feedback == null) feedback = button.gameObject.AddComponent<MenuButtonFeedback>();
            feedback.Configure(Color.white, new Color(1f, 0.94f, 0.78f));
        }

        private UnityEngine.UI.Button CreateButton(Transform parent, string name, string label,
            float height, Color normal, Color hover)
        {
            var rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = roundedSprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            SetHeight(rect, height);
            var text = Rect("Label", rect).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 21;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = DockUiStyle.Cream;
            text.raycastTarget = false;
            Stretch(text.rectTransform, 8);
            StyleButton(button, normal, hover, 20);
            return button;
        }

        private void MoveLabel(string name, Transform parent, float height, string caption,
            int size, Color color)
        {
            var item = Required(name);
            item.SetParent(parent, false);
            SetHeight(item, height);
            var text = item.GetComponent<UnityEngine.UI.Text>();
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            if (caption != null) text.text = caption;
        }

        private void AddHeading(Transform parent, string label, int size, float height)
        {
            var text = Rect("Heading", parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = size;
            text.color = new Color(0.84f, 0.97f, 0.97f);
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.raycastTarget = false;
            SetHeight(text.transform, height);
        }

        private void StyleInput(InputField input)
        {
            var image = input.GetComponent<UnityEngine.UI.Image>();
            image.sprite = roundedSprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = new Color(0.035f, 0.18f, 0.28f, 1f);
            input.targetGraphic = image;
            var text = input.textComponent;
            text.fontSize = 19;
            text.color = Color.white;
            if (input.placeholder is UnityEngine.UI.Text placeholder)
            {
                placeholder.text = "127.0.0.1 or LAN address";
                placeholder.color = new Color(0.58f, 0.77f, 0.81f);
            }
        }

        private void StyleVolume(Transform row)
        {
            var label = row.Find("Label").GetComponent<UnityEngine.UI.Text>();
            label.text = row.name == "SfxVolume" ? "SFX VOLUME" : "MUSIC VOLUME";
            label.fontSize = 15;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.GetComponent<LayoutElement>().preferredWidth = 145f;
            row.Find("Slider/Background").GetComponent<UnityEngine.UI.Image>().color =
                new Color(0.10f, 0.30f, 0.39f);
            row.Find("Slider/Fill Area/Fill").GetComponent<UnityEngine.UI.Image>().color = BrightAqua;
            var slider = row.Find("Slider").GetComponent<Slider>();
            if (slider.handleRect == null)
            {
                var handleArea = Rect("Handle Area", slider.transform);
                handleArea.anchorMin = new Vector2(0f, 0.5f);
                handleArea.anchorMax = new Vector2(1f, 0.5f);
                handleArea.pivot = new Vector2(0.5f, 0.5f);
                handleArea.anchoredPosition = Vector2.zero;
                handleArea.sizeDelta = new Vector2(0f, 27f);
                var handle = Image("Handle", handleArea, roundedSprite, Gold);
                handle.type = UnityEngine.UI.Image.Type.Sliced;
                handle.rectTransform.sizeDelta = new Vector2(17f, 0f);
                slider.handleRect = handle.rectTransform;
                slider.targetGraphic = handle;
            }
        }

        private Transform Required(string name)
        {
            var item = menu.Find(name);
            if (item == null) throw new System.InvalidOperationException("Main Menu control missing: " + name);
            return item;
        }

        private static void HideLegacy(Transform item) => item.gameObject.SetActive(false);

        private static void SetHeight(Transform item, float height)
        {
            var element = item.GetComponent<LayoutElement>();
            if (element == null) element = item.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleHeight = 0;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static UnityEngine.UI.Image Image(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = Rect(name, parent).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -Vector2.one * inset;
        }

        private Sprite MakeRoundedSprite()
        {
            roundedTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            roundedTexture.name = "MenuRoundedShape";
            roundedTexture.wrapMode = TextureWrapMode.Clamp;
            roundedTexture.filterMode = FilterMode.Bilinear;
            var colors = new Color32[64 * 64];
            for (var y = 0; y < 64; y++)
            for (var x = 0; x < 64; x++)
            {
                var dx = Mathf.Max(Mathf.Abs(x - 31.5f) - 19.5f, 0f);
                var dy = Mathf.Max(Mathf.Abs(y - 31.5f) - 19.5f, 0f);
                var alpha = Mathf.Clamp01(12.5f - Mathf.Sqrt(dx * dx + dy * dy));
                colors[y * 64 + x] = new Color(1f, 1f, 1f, alpha);
            }
            roundedTexture.SetPixels32(colors);
            roundedTexture.Apply(false, true);
            return Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(14, 14, 14, 14));
        }

        private void OnDestroy()
        {
            if (roundedSprite != null) Destroy(roundedSprite);
            if (roundedTexture != null) Destroy(roundedTexture);
        }
    }
}
