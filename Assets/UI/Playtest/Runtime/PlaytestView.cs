using Unity.Netcode;
using CatFishSlap.Phase1;
using CatFishSlap.Art;
using UnityEngine;
using UnityEngine.UI;
using CatFishSlap.Phase2;

namespace CatFishSlap.Phase5
{
    public sealed class PlaytestView : MonoBehaviour
    {
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform menuPanel;
        [SerializeField] private RectTransform sessionPanel;
        [SerializeField] private RectTransform fishPanel;
        [SerializeField] private RectTransform matchContent;
        [SerializeField] private InputField addressInput;
        [SerializeField] private Button exitButton;
        [SerializeField] private SessionController sessionController;
        [SerializeField] private Button botEasyButton;
        [SerializeField] private Button botNormalButton;
        [SerializeField] private Button botHardButton;
        [SerializeField] private Button startBotMatchButton;
        [SerializeField] private GameVisualLibrary visualLibrary;
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip gameplayMusic;
        [SerializeField] private AudioClip slapMusic;

        private AudioSource musicSource;
        private AudioClip requestedMusic;
        private SfxDirector sfxDirector;
        private MainMenuPresentation menuPresentation;
        private float musicVolume;

        private Vector2 lastCanvasSize;
        public float MusicVolume => musicVolume;
        public SfxDirector Sfx => sfxDirector;
        public bool MenuVisible => menuPanel != null && menuPanel.gameObject.activeSelf;

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("CFS.MusicVolume", musicVolume);
        }

        public BotDifficulty SelectedDifficulty { get; private set; } = BotDifficulty.Normal;

        private void Awake()
        {
            Application.runInBackground = true;
            exitButton.onClick.AddListener(Exit);
            if (sessionController != null && botEasyButton != null && botNormalButton != null &&
                botHardButton != null && startBotMatchButton != null)
            {
                botEasyButton.onClick.AddListener(() => SelectDifficulty(BotDifficulty.Easy));
                botNormalButton.onClick.AddListener(() => SelectDifficulty(BotDifficulty.Normal));
                botHardButton.onClick.AddListener(() => SelectDifficulty(BotDifficulty.Hard));
                startBotMatchButton.onClick.AddListener(() => sessionController.HostBot(SelectedDifficulty));
                SelectDifficulty(BotDifficulty.Normal);
            }
        }

        private void SelectDifficulty(BotDifficulty difficulty)
        {
            SelectedDifficulty = difficulty;
            SetDifficultyColor(botEasyButton, difficulty == BotDifficulty.Easy);
            SetDifficultyColor(botNormalButton, difficulty == BotDifficulty.Normal);
            SetDifficultyColor(botHardButton, difficulty == BotDifficulty.Hard);
        }

        private static void SetDifficultyColor(Button button, bool selected)
        {
            var feedback = button.GetComponent<MenuButtonFeedback>();
            if (feedback != null) { feedback.SetSelected(selected); return; }
            button.GetComponent<Image>().color = selected
                ? new Color(0.12f, 0.57f, 0.48f)
                : new Color(0.22f, 0.39f, 0.42f);
        }

        private void Start()
        {
            addressInput.text = "127.0.0.1";
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("CFS.MusicVolume", 0.35f));
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0;
            sfxDirector = gameObject.AddComponent<SfxDirector>();
            sfxDirector.Initialize(Resources.Load<GameAudioLibrary>("GameAudioLibrary"));
            CreateMusicControl();
            CreateSfxControl();
            menuPresentation = menuPanel.gameObject.AddComponent<MainMenuPresentation>();
            menuPresentation.Initialize(menuPanel, visualLibrary);
            SelectDifficulty(SelectedDifficulty);
            ApplyLayout();
            if (visualLibrary != null)
            {
                gameObject.AddComponent<GameplayBoardView>().Initialize(visualLibrary);
                var slapPresentation = gameObject.AddComponent<SlapBattlePresentation>();
                slapPresentation.Initialize(visualLibrary);
                gameObject.AddComponent<MatchResultPresentation>().Initialize(visualLibrary,
                    FindFirstObjectByType<MatchFlowController>(), sessionController,
                    slapPresentation);
                var flow = FindFirstObjectByType<MatchFlowController>();
                gameObject.AddComponent<GameSettingsPanel>().Initialize(this, sfxDirector, () =>
                    !MenuVisible && flow != null && flow.IsSpawned && NetworkManager.Singleton != null &&
                    NetworkManager.Singleton.IsConnectedClient);
            }
            else
                Debug.LogError("[CFS-BOARD] GameVisualLibrary is not assigned on PlaytestView.");
        }

        private void Update()
        {
            var size = canvasRect.rect.size;
            if (size != lastCanvasSize) ApplyLayout();
            UpdateMusic();
            if (Time.unscaledTime >= nextFontPassAt)
            {
                nextFontPassAt = Time.unscaledTime + 0.5f;
                ApplyDisplayFonts();
            }
        }

        // One display typeface for every label. Texts created later by any presentation script are caught
        // within half a second. A label keeps its old font if the display font cannot draw all its characters
        // (for example the arrow glyphs on the Slap direction tiles).
        private static readonly System.Collections.Generic.List<Text> TextScratch =
            new System.Collections.Generic.List<Text>();
        private static readonly System.Collections.Generic.List<TMPro.TMP_Text> TmpScratch =
            new System.Collections.Generic.List<TMPro.TMP_Text>();
        private float nextFontPassAt;

        private void ApplyDisplayFonts()
        {
            var theme = DockUiStyle.Theme;
            if (theme == null || canvasRect == null) return;
            var display = theme.displayFont;
            if (display != null)
            {
                canvasRect.GetComponentsInChildren(true, TextScratch);
                foreach (var label in TextScratch)
                {
                    if (label == null || label.font == display) continue;
                    if (!CanDraw(display, label.text)) continue;
                    label.font = display;
                    if (label.fontStyle == FontStyle.Bold) label.fontStyle = FontStyle.Normal;
                }
                TextScratch.Clear();
            }
            var displayTmp = theme.displayFontTmp;
            if (displayTmp != null)
            {
                canvasRect.GetComponentsInChildren(true, TmpScratch);
                foreach (var label in TmpScratch)
                {
                    if (label == null || label.font == displayTmp) continue;
                    if (!CanDraw(displayTmp, label.text)) continue;
                    label.font = displayTmp;
                    if ((label.fontStyle & TMPro.FontStyles.Bold) != 0) label.fontStyle &= ~TMPro.FontStyles.Bold;
                }
                TmpScratch.Clear();
            }
        }

        private static bool CanDraw(Font font, string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            foreach (var c in text)
                if (c > ' ' && !font.HasCharacter(c)) return false;
            return true;
        }

        private static bool CanDraw(TMPro.TMP_FontAsset font, string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            foreach (var c in text)
                if (c > ' ' && c != '<' && !font.HasCharacter(c, true, true)) return false;
            return true;
        }

        private void CreateMusicControl()
        {
            CreateVolumeControl("MusicVolume", "Music", musicVolume, value =>
            {
                musicVolume = value;
                PlayerPrefs.SetFloat("CFS.MusicVolume", value);
                sfxDirector.SliderFeedback();
            });
        }

        private void CreateSfxControl()
        {
            CreateVolumeControl("SfxVolume", "Effects", sfxDirector.Volume, value =>
            {
                sfxDirector.SetVolume(value);
                sfxDirector.SliderFeedback();
            });
        }

        private void CreateVolumeControl(string name, string caption, float initial,
            UnityEngine.Events.UnityAction<float> onChange)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            row.transform.SetParent(menuPanel, false);
            row.GetComponent<LayoutElement>().preferredHeight = 30;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            label.transform.SetParent(row.transform, false);
            var labelText = label.GetComponent<Text>();
            labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelText.text = caption;
            labelText.color = Color.white;
            labelText.alignment = TextAnchor.MiddleLeft;
            label.GetComponent<LayoutElement>().preferredWidth = 75;
            var control = new GameObject("Slider", typeof(RectTransform), typeof(Image), typeof(Slider),
                typeof(LayoutElement));
            control.transform.SetParent(row.transform, false);
            control.GetComponent<LayoutElement>().flexibleWidth = 1;
            // Give the entire control a GraphicRaycaster target. The decorative track
            // and handle can then never steal the pointer from Slider.OnPointerDown.
            var hitArea = control.GetComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(control.transform, false);
            var track = (RectTransform)background.transform;
            track.anchorMin = new Vector2(0, 0.35f);
            track.anchorMax = new Vector2(1, 0.65f);
            track.offsetMin = track.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = new Color(0.12f, 0.3f, 0.35f);
            background.GetComponent<Image>().raycastTarget = false;
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(control.transform, false);
            var fillAreaRect = (RectTransform)fillArea.transform;
            fillAreaRect.anchorMin = new Vector2(0, 0.35f);
            fillAreaRect.anchorMax = new Vector2(1, 0.65f);
            fillAreaRect.offsetMin = fillAreaRect.offsetMax = Vector2.zero;
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.12f, 0.57f, 0.48f);
            fill.GetComponent<Image>().raycastTarget = false;
            var slider = control.GetComponent<Slider>();
            slider.fillRect = fillRect;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(onChange);
            row.transform.SetSiblingIndex(menuPanel.childCount - 2);
        }

        private void UpdateMusic()
        {
            var clip = menuPanel.gameObject.activeSelf ? menuMusic : gameplayMusic;
            if (clip != menuMusic)
            {
                var match = FindFirstObjectByType<MatchFlowController>();
                if (match != null && match.IsSpawned &&
                    (match.Phase == RpsPhase.SlapPending || match.Phase == RpsPhase.SlapPatternSelection ||
                     match.Phase == RpsPhase.SlapResolution || match.Phase == RpsPhase.SlapResult))
                    clip = slapMusic;
            }
            if (requestedMusic != clip) requestedMusic = clip;
            if (musicSource.clip != requestedMusic)
            {
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, 0, Time.unscaledDeltaTime * 0.7f);
                if (musicSource.volume > 0) return;
                musicSource.Stop();
                musicSource.clip = requestedMusic;
                if (requestedMusic != null) musicSource.Play();
                Debug.Log("[CFS-MUSIC] " + (requestedMusic == null ? "Stopped" : requestedMusic.name));
            }
            if (musicSource.clip != null)
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, musicVolume,
                    Time.unscaledDeltaTime * 0.7f);
        }

        private void ApplyLayout()
        {
            var size = canvasRect.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            lastCanvasSize = size;
            menuPresentation?.Layout(size);

            const float gap = 20;
            var panelWidth = Mathf.Min(590, (size.x - gap - 24) / 2);
            var panelHeight = Mathf.Min(670, size.y - 20);
            sessionPanel.sizeDelta = new Vector2(panelWidth, panelHeight);
            fishPanel.sizeDelta = new Vector2(panelWidth, panelHeight);
            var offset = (panelWidth + gap) / 2;
            sessionPanel.anchoredPosition = new Vector2(-offset, 0);
            fishPanel.anchoredPosition = new Vector2(offset, 0);
            if (GetComponent<SlapBattlePresentation>() == null)
                matchContent.sizeDelta = new Vector2(Mathf.Min(880, size.x - 32),
                    Mathf.Min(650, size.y - 24));
        }

        private static void Exit()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                NetworkManager.Singleton.Shutdown();
            if (!Application.isEditor) Application.Quit();
        }
    }
}
