using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // In-game settings: a gear button that opens music and effects volume sliders.
    // It only reads and writes the same PlayerPrefs the main menu already uses.
    public sealed class GameSettingsPanel : MonoBehaviour
    {
        private PlaytestView playtest;
        private SfxDirector sfx;
        private Func<bool> inGame;
        private RectTransform canvas, gear, modal;
        private Button gearButton, closeButton, motionButton;
        private Slider musicSlider, sfxSlider;
        private TextMeshProUGUI musicValue, sfxValue, motionLabel;
        private Image dim;
        private Sprite gearSprite;
        private bool open;

        public bool IsOpen => open;

        public void Initialize(PlaytestView view, SfxDirector effects, Func<bool> inGameCheck)
        {
            playtest = view;
            sfx = effects;
            inGame = inGameCheck;
            canvas = (RectTransform)transform;
            Build();
            SetOpen(false);
        }

        private void Build()
        {
            var theme = DockUiStyle.Theme;
            gearSprite = theme != null && theme.settingsGear != null ? theme.settingsGear : MakeGearSprite();
            var gearImage = Panel("SettingsGear", canvas, gearSprite,
                theme != null && theme.settingsGear != null ? new Color(0.92f, 0.70f, 0.40f) : Color.white);
            gear = gearImage.rectTransform;
            // Sits beside the Return To Menu button in the top-left corner.
            gear.anchorMin = gear.anchorMax = gear.pivot = new Vector2(0, 1);
            gear.sizeDelta = new Vector2(46, 46);
            gear.anchoredPosition = new Vector2(164, -6);
            gearImage.raycastTarget = true;
            gearButton = gearImage.gameObject.AddComponent<Button>();
            gearButton.targetGraphic = gearImage;
            var colors = gearButton.colors;
            colors.highlightedColor = new Color(1f, 0.93f, 0.7f);
            colors.pressedColor = new Color(0.8f, 0.7f, 0.5f);
            gearButton.colors = colors;
            gearButton.onClick.AddListener(() => { sfx?.Play(SfxCue.Click, 0.6f); SetOpen(!open); });

            dim = Panel("SettingsDim", canvas, null, new Color(0.01f, 0.05f, 0.09f, 0.62f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var frame = Panel("SettingsModal", dim.transform, null, Color.white);
            DockUiStyle.Slice(frame, theme != null && theme.settingsPanel != null ? theme.settingsPanel :
                DockUiStyle.PanelSprite, 16f);
            frame.raycastTarget = true;
            modal = frame.rectTransform;
            modal.anchorMin = modal.anchorMax = modal.pivot = new Vector2(0.5f, 0.5f);
            modal.sizeDelta = new Vector2(500, 380);

            Label("Title", modal, "SETTINGS", 38, new Vector2(0, 148), new Vector2(420, 56));
            musicSlider = Row("Music", "MUSIC", 62, out musicValue);
            sfxSlider = Row("Effects", "EFFECTS", 0, out sfxValue);
            musicSlider.SetValueWithoutNotify(playtest.MusicVolume);
            sfxSlider.SetValueWithoutNotify(sfx != null ? sfx.Volume : 0.7f);
            musicSlider.onValueChanged.AddListener(value =>
            {
                playtest.SetMusicVolume(value);
                musicValue.text = Mathf.RoundToInt(value * 100) + "%";
                sfx?.SliderFeedback();
            });
            sfxSlider.onValueChanged.AddListener(value =>
            {
                sfx?.SetVolume(value);
                sfxValue.text = Mathf.RoundToInt(value * 100) + "%";
                sfx?.SliderFeedback();
            });
            motionButton = Button("ReducedMotion", "", new Vector2(0, -66), new Vector2(380, 46), false);
            motionLabel = motionButton.GetComponentInChildren<TextMeshProUGUI>();
            motionButton.onClick.AddListener(() =>
            {
                PlayerPrefs.SetInt("CFS_ReducedMotion", PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? 0 : 1);
                sfx?.Play(SfxCue.Click, 0.6f);
                RefreshLabels();
            });
            closeButton = Button("CloseSettings", "BACK TO GAME", new Vector2(0, -136), new Vector2(300, 54), true);
            closeButton.onClick.AddListener(() => { sfx?.Play(SfxCue.Back, 0.6f); SetOpen(false); });
        }

        private void RefreshLabels()
        {
            musicValue.text = Mathf.RoundToInt(musicSlider.value * 100) + "%";
            sfxValue.text = Mathf.RoundToInt(sfxSlider.value * 100) + "%";
            motionLabel.text = "REDUCED MOTION: " + (PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? "ON" : "OFF");
        }

        public void SetOpen(bool value)
        {
            open = value;
            if (dim != null) dim.gameObject.SetActive(value);
            if (value)
            {
                musicSlider.SetValueWithoutNotify(playtest.MusicVolume);
                sfxSlider.SetValueWithoutNotify(sfx != null ? sfx.Volume : 0.7f);
                RefreshLabels();
                dim.transform.SetAsLastSibling();
            }
        }

        private void LateUpdate()
        {
            if (gear == null) return;
            var show = inGame != null && inGame();
            if (gear.gameObject.activeSelf != show) gear.gameObject.SetActive(show);
            if (!show && open) SetOpen(false);
            if (show && !open) gear.SetAsLastSibling();
        }

        private Slider Row(string name, string caption, float y, out TextMeshProUGUI value)
        {
            Label(name + "Caption", modal, caption, 24, new Vector2(-170, y + 22), new Vector2(160, 36),
                TextAlignmentOptions.MidlineLeft);
            value = Label(name + "Value", modal, "70%", 22, new Vector2(176, y + 22), new Vector2(110, 36),
                TextAlignmentOptions.MidlineRight);
            var slider = new GameObject(name + "Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
            slider.transform.SetParent(modal, false);
            var rect = (RectTransform)slider.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(400, 30);
            rect.anchoredPosition = new Vector2(0, y - 12);
            var hit = slider.GetComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var theme = DockUiStyle.Theme;
            var track = Panel("Track", rect, null, new Color(0.04f, 0.13f, 0.20f));
            if (theme != null && theme.sliderTrack != null)
            {
                DockUiStyle.Slice(track, theme.sliderTrack, 8f);
                track.color = Color.white;
            }
            track.rectTransform.anchorMin = new Vector2(0, 0.30f);
            track.rectTransform.anchorMax = new Vector2(1, 0.70f);
            track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(rect, false);
            var fillAreaRect = (RectTransform)fillArea.transform;
            fillAreaRect.anchorMin = new Vector2(0, 0.30f);
            fillAreaRect.anchorMax = new Vector2(1, 0.70f);
            fillAreaRect.offsetMin = fillAreaRect.offsetMax = Vector2.zero;
            var fill = Panel("Fill", fillArea.transform, null, new Color(0.15f, 0.79f, 0.76f));
            if (theme != null && theme.sliderFill != null)
            {
                DockUiStyle.Slice(fill, theme.sliderFill, 8f);
                fill.color = Color.white;
            }
            Stretch(fill.rectTransform);
            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(rect, false);
            var handleAreaRect = (RectTransform)handleArea.transform;
            Stretch(handleAreaRect);
            handleAreaRect.offsetMin = new Vector2(12, 0);
            handleAreaRect.offsetMax = new Vector2(-12, 0);
            var knob = Panel("Knob", handleArea.transform, null, new Color(0.96f, 0.80f, 0.42f));
            knob.rectTransform.sizeDelta = new Vector2(24, 30);
            if (theme != null && theme.sliderKnob != null)
            {
                knob.sprite = theme.sliderKnob;
                knob.color = Color.white;
                knob.preserveAspect = true;
                knob.rectTransform.sizeDelta = new Vector2(34, 34);
            }
            var control = slider.GetComponent<Slider>();
            control.fillRect = fill.rectTransform;
            control.handleRect = knob.rectTransform;
            control.targetGraphic = knob;
            control.minValue = 0;
            control.maxValue = 1;
            return control;
        }

        private Button Button(string name, string caption, Vector2 position, Vector2 size, bool action)
        {
            var image = Panel(name, modal, DockUiStyle.ButtonSprite, Color.white);
            image.raycastTarget = true;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            DockUiStyle.Slice(image, DockUiStyle.ButtonSprite);
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f);
            colors.pressedColor = new Color(0.75f, 0.7f, 0.62f);
            button.colors = colors;
            var text = Label("Label", rect, caption, 22, Vector2.zero, Vector2.zero);
            Stretch(text.rectTransform);
            return button;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string text, float size,
            Vector2 position, Vector2 box, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            node.transform.SetParent(parent, false);
            var label = node.GetComponent<TextMeshProUGUI>();
            if (DockUiStyle.Theme != null && DockUiStyle.Theme.displayFontTmp != null)
                label.font = DockUiStyle.Theme.displayFontTmp;
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = DockUiStyle.Cream;
            label.raycastTarget = false;
            label.outlineWidth = 0.18f;
            label.outlineColor = new Color(0.1f, 0.04f, 0.02f, 0.9f);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = box;
            rect.anchoredPosition = position;
            return label;
        }

        private static Image Panel(string name, Transform parent, Sprite sprite, Color color)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(parent, false);
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Sprite MakeGearSprite()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            var centre = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - centre;
                var dy = y - centre;
                var distance = Mathf.Sqrt(dx * dx + dy * dy);
                var angle = Mathf.Atan2(dy, dx);
                var tooth = Mathf.Max(0f, Mathf.Cos(angle * 8f));
                var outer = 30f + 11f * Mathf.SmoothStep(0.25f, 0.65f, tooth);
                var solid = Mathf.Clamp01(outer - distance) * Mathf.Clamp01(distance - 12f);
                var rim = Mathf.Clamp01(outer - 3.4f - distance);
                var body = Color.Lerp(new Color(0.16f, 0.07f, 0.03f), new Color(1f, 0.90f, 0.62f), rim);
                body.a = solid;
                pixels[y * size + x] = body;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
