using CatFishSlap.Art;
using CatFishSlap.Phase1;
using CatFishSlap.Phase2;
using CatFishSlap.Phase4;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    public readonly struct MatchResultSnapshot
    {
        public readonly int LocalPlayer, Winner, LocalWins, OpponentWins;
        public readonly bool IsVictory, IsBot;

        private MatchResultSnapshot(int localPlayer, int winner, int localWins,
            int opponentWins, bool isBot)
        {
            LocalPlayer = localPlayer;
            Winner = winner;
            LocalWins = localWins;
            OpponentWins = opponentWins;
            IsVictory = winner == localPlayer;
            IsBot = isBot;
        }

        public static bool TryCreate(RpsPhase phase, MatchPublicState state, int localPlayer,
            bool isBot, out MatchResultSnapshot result)
        {
            result = default;
            if (phase != RpsPhase.MatchComplete || (localPlayer != 1 && localPlayer != 2) ||
                (state.MatchWinner != 1 && state.MatchWinner != 2)) return false;
            var winnerScore = state.MatchWinner == 1 ? state.Player1Wins : state.Player2Wins;
            var loserScore = state.MatchWinner == 1 ? state.Player2Wins : state.Player1Wins;
            if (winnerScore != 2 || loserScore < 0 || loserScore > 1) return false;
            result = new MatchResultSnapshot(localPlayer, state.MatchWinner,
                localPlayer == 1 ? state.Player1Wins : state.Player2Wins,
                localPlayer == 1 ? state.Player2Wins : state.Player1Wins, isBot);
            return true;
        }
    }

    // A local view of the replicated, server-authored match result. No score or damage is calculated here.
    public sealed class MatchResultPresentation : MonoBehaviour
    {
        private GameVisualLibrary art;
        private MatchFlowController match;
        private SessionController session;
        private SlapBattlePresentation slap;
        private RectTransform root, backdrop, panel, catStage, scorePanel, actions;
        private CanvasGroup fade;
        private TextMeshProUGUI title, winnerText, localName, opponentName, localScore,
            opponentScore, waitText;
        private Image panelImage;
        private Button playAgain, mainMenu;
        private FisherCatAnimator displayedCat;
        private RectTransform[] bubbles;
        private Vector2 lastSize;
        private float enteredAt, completedAt;
        private bool showing, requestSent, leavingSession;
        private SfxDirector sfx;
        private MatchResultSnapshot snapshot;

        public bool IsShowing => showing;
        public int DisplayedCatPlayer => showing ? snapshot.LocalPlayer : 0;
        public bool IsVictory => showing && snapshot.IsVictory;

        public void Initialize(GameVisualLibrary library, MatchFlowController controller,
            SessionController sessionController, SlapBattlePresentation slapPresentation)
        {
            art = library;
            sfx = GetComponent<SfxDirector>();
            match = controller;
            session = sessionController;
            slap = slapPresentation;
            if (art == null || match == null || session == null)
            {
                Debug.LogError("[CFS-RESULT] Missing visual library, match, or session.");
                enabled = false;
                return;
            }
            Build();
        }

        private void Build()
        {
            root = Rect("FinalMatchResult", transform);
            Stretch(root);
            root.SetAsLastSibling();
            var blocker = root.gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            blocker.raycastTarget = true;
            fade = root.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            backdrop = Image("UnderwaterBackdrop", root, art.backgrounds.mainMenu, Color.white).rectTransform;
            var wash = Image("DeepWaterWash", root, null,
                new Color(0.015f, 0.09f, 0.17f, 0.68f));
            Stretch(wash.rectTransform);
            bubbles = new RectTransform[8];
            var bubbleSprite = BubbleSprite();
            for (var i = 0; i < bubbles.Length; i++)
            {
                var bubble = Image("ResultBubble" + i, root, bubbleSprite,
                    new Color(0.62f, 0.80f, 0.86f, 0.12f + i % 3 * 0.04f));
                bubbles[i] = bubble.rectTransform;
                bubbles[i].sizeDelta = Vector2.one * (20 + i % 4 * 13);
            }

            panel = Image("ResultPanel", root, RoundedSprite(),
                new Color(0.025f, 0.16f, 0.26f, 0.95f)).rectTransform;
            panelImage = panel.GetComponent<Image>();
            DockUiStyle.Panel(panelImage);
            var border = panel.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.80f, 0.58f, 0.22f, 0.85f);
            border.effectDistance = new Vector2(3, -3);
            title = Label("ResultTitle", panel, 64, TextAlignmentOptions.Center);
            winnerText = Label("WinnerStatement", panel, 24, TextAlignmentOptions.Center);
            catStage = Rect("ResultCatStage", panel);
            scorePanel = Image("ScorePanel", panel, RoundedSprite(),
                new Color(0.11f, 0.07f, 0.04f, 0.82f)).rectTransform;
            scorePanel.GetComponent<Image>().type = UnityEngine.UI.Image.Type.Sliced;
            var scoreHeading = Label("ScoreHeading", scorePanel, 26, TextAlignmentOptions.Center);
            scoreHeading.text = "FINAL SCORE";
            SetBox((RectTransform)scoreHeading.transform, 0, 91, 310, 40);
            localName = Label("LocalName", scorePanel, 21, TextAlignmentOptions.Left);
            opponentName = Label("OpponentName", scorePanel, 21, TextAlignmentOptions.Left);
            localScore = Label("LocalScore", scorePanel, 30, TextAlignmentOptions.Right);
            opponentScore = Label("OpponentScore", scorePanel, 30, TextAlignmentOptions.Right);
            SetBox((RectTransform)localName.transform, -53, 27, 220, 42);
            SetBox((RectTransform)opponentName.transform, -53, -29, 220, 42);
            SetBox((RectTransform)localScore.transform, 125, 27, 65, 42);
            SetBox((RectTransform)opponentScore.transform, 125, -29, 65, 42);
            var bestOfThree = Label("BestOfThree", scorePanel, 17, TextAlignmentOptions.Center);
            bestOfThree.text = "BEST OF 3 ROUNDS";
            bestOfThree.color = new Color(0.86f, 0.76f, 0.58f);
            SetBox((RectTransform)bestOfThree.transform, 0, -96, 320, 30);

            actions = Rect("ResultActions", panel);
            playAgain = MakeButton("PlayAgain", "PLAY AGAIN", actions, new Color(0.10f, 0.70f, 0.77f));
            mainMenu = MakeButton("MainMenu", "MAIN MENU", actions, new Color(0.12f, 0.34f, 0.48f));
            playAgain.onClick.AddListener(PlayAgain);
            mainMenu.onClick.AddListener(GoToMenu);
            playAgain.onClick.AddListener(() => sfx?.Play(SfxCue.Confirm, 0.58f));
            mainMenu.onClick.AddListener(() => sfx?.Play(SfxCue.Back, 0.58f));
            waitText = Label("WaitingStatus", panel, 17, TextAlignmentOptions.Center);
            waitText.color = new Color(0.96f, 0.90f, 0.76f);
            root.gameObject.SetActive(false);
            Layout();
        }

        private void Update()
        {
            if (showing) AnimatePaintedCat();
            var connected = match != null && match.IsSpawned && NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsConnectedClient;
            if (!connected || match.Phase != RpsPhase.MatchComplete)
            {
                if (showing) Hide();
                if (!connected || match.Phase != RpsPhase.MatchComplete) leavingSession = false;
                completedAt = 0;
                return;
            }
            if (leavingSession) return;
            var local = NetworkManager.Singleton.LocalClientId == NetworkManager.ServerClientId ? 1 : 2;
            if (!MatchResultSnapshot.TryCreate(match.Phase, match.MatchPublic, local,
                session.IsBotMatch, out var current)) return;
            if (!showing)
            {
                if (completedAt == 0) completedAt = Time.unscaledTime;
                if (Time.unscaledTime - completedAt < 0.45f ||
                    (slap != null && !slap.ReadyForFinalResult && Time.unscaledTime - completedAt < 8f))
                    return;
                Show(current);
            }
            if (root.rect.size != lastSize) Layout();
            var t = Mathf.Clamp01((Time.unscaledTime - enteredAt) / 0.52f);
            fade.alpha = t * t * (3 - 2 * t);
            var titleScale = 0.76f + 0.24f * (1 - Mathf.Pow(1 - t, 3));
            titleScale += Mathf.Sin(t * Mathf.PI * 2) * (1 - t) * 0.035f;
            title.transform.localScale = Vector3.one * titleScale;
            panelImage.color = Color.white;
            for (var i = 0; i < bubbles.Length; i++)
            {
                var x = ((i * 47) % 97) / 97f - 0.5f;
                var y = Mathf.Repeat((Time.unscaledTime * (0.025f + i * 0.004f) + i * 0.17f), 1f);
                bubbles[i].anchoredPosition = new Vector2(x * root.rect.width * 0.87f,
                    (y - 0.5f) * root.rect.height);
            }
            if (requestSent && !session.IsBotMatch)
                waitText.text = "Waiting for opponent to choose Play Again...";
            else if (!requestSent && !session.IsBotMatch && match.RematchReadyMask != 0)
                waitText.text = "Opponent is ready to play again.";
        }

        private void Show(MatchResultSnapshot result)
        {
            snapshot = result;
            showing = true;
            requestSent = false;
            enteredAt = Time.unscaledTime;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            fade.alpha = 0;
            var accent = result.IsVictory ? new Color(1f, 0.82f, 0.42f) :
                new Color(1f, 0.66f, 0.48f);
            title.text = result.IsVictory ? "VICTORY!" : "DEFEAT";
            title.color = accent;
            winnerText.text = result.IsVictory ? "YOU WIN THE MATCH" :
                result.IsBot ? "THE BOT WINS THE MATCH" : "YOUR RIVAL WINS THE MATCH";
            winnerText.color = new Color(1f, 0.91f, 0.73f);
            localName.text = "YOU  ·  CAT " + result.LocalPlayer;
            opponentName.text = (result.IsBot ? "BOT" : "PLAYER " + (3 - result.LocalPlayer)) +
                "  ·  CAT " + (3 - result.LocalPlayer);
            localScore.text = result.LocalWins.ToString();
            opponentScore.text = result.OpponentWins.ToString();
            localName.color = localScore.color = result.IsVictory ? accent : Color.white;
            opponentName.color = opponentScore.color = result.IsVictory ? Color.white : accent;
            waitText.text = string.Empty;
            playAgain.interactable = true;
            mainMenu.interactable = true;
            var prefab = result.LocalPlayer == 1 ? art.slapRound.fisherCat1 : art.slapRound.fisherCat2;
            if (prefab == null)
            {
                Debug.LogError("[CFS-RESULT] Missing Fisher Cat prefab for player " + result.LocalPlayer);
                return;
            }
            displayedCat = Instantiate(prefab, catStage).GetComponent<FisherCatAnimator>();
            displayedCat.name = "LocalResultCat";
            displayedCat.SetGroundAnchor(Vector2.zero);
            displayedCat.SetFacing(result.LocalPlayer == 2);
            if (result.IsVictory) displayedCat.ShowResultVictory();
            else displayedCat.ShowResultDefeat();
            ShowPaintedCat(result);
            sfx?.Play(result.IsVictory ? SfxCue.Victory : SfxCue.Defeat, 0.78f);
            Layout();
            if (slap != null) slap.SuppressForFinalResult(true);
            Debug.Log("[CFS-RESULT] SHOW local=" + result.LocalPlayer + " winner=" + result.Winner +
                " score=" + result.LocalWins + ":" + result.OpponentWins);
        }

        // Hand-painted full-body result cat (Resources/ResultCats). The cut-out rig stays in the scene but
        // invisible, so the result flow and its tests are unchanged; without the art the rig is shown.
        private RectTransform paintedCat;

        private void ShowPaintedCat(MatchResultSnapshot result)
        {
            var key = "ResultCats/result_cat" + result.LocalPlayer + (result.IsVictory ? "_victory" : "_defeat");
            var sprite = Resources.Load<Sprite>(key);
            if (sprite == null) return;
            displayedCat.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            var go = new GameObject("PaintedResultCat", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(catStage, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            paintedCat = (RectTransform)go.transform;
            paintedCat.anchorMin = paintedCat.anchorMax = new Vector2(0.5f, 0f);
            paintedCat.pivot = new Vector2(0.5f, 0f);
            paintedCat.sizeDelta = new Vector2(380f, 380f);
            paintedCat.anchoredPosition = new Vector2(0f, -20f);
        }

        private void AnimatePaintedCat()
        {
            if (paintedCat == null) return;
            var t = Time.unscaledTime - enteredAt;
            if (snapshot.IsVictory)
            {
                // A little hop, settling into a bounce.
                var hop = Mathf.Abs(Mathf.Sin(t * 4.2f));
                paintedCat.anchoredPosition = new Vector2(0f, -20f + hop * 18f * Mathf.Clamp01(t / 0.5f));
                paintedCat.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 4.2f) * 2.5f);
                paintedCat.localScale = new Vector3(1f - 0.02f * (1f - hop), 1f + 0.02f * (1f - hop), 1f);
            }
            else
            {
                // A slow sad breath.
                var breath = Mathf.Sin(t * 1.6f) * 0.5f + 0.5f;
                paintedCat.anchoredPosition = new Vector2(0f, -20f);
                paintedCat.localRotation = Quaternion.identity;
                paintedCat.localScale = new Vector3(1f, 1f - 0.018f * breath, 1f);
            }
        }

        private void Hide()
        {
            if (paintedCat != null) Destroy(paintedCat.gameObject);
            paintedCat = null;
            showing = false;
            requestSent = false;
            root.gameObject.SetActive(false);
            if (displayedCat != null) Destroy(displayedCat.gameObject);
            displayedCat = null;
            if (slap != null) slap.SuppressForFinalResult(false);
        }

        private void PlayAgain()
        {
            if (!showing || requestSent || match.Phase != RpsPhase.MatchComplete) return;
            requestSent = true;
            playAgain.interactable = false;
            waitText.text = session.IsBotMatch ? "Starting a new match..." :
                "Waiting for opponent to choose Play Again...";
            match.RequestRematch();
        }

        private void GoToMenu()
        {
            if (!showing || leavingSession) return;
            leavingSession = true;
            playAgain.interactable = false;
            mainMenu.interactable = false;
            Hide();
            session.Disconnect();
        }

        private void Layout()
        {
            if (root == null || art == null) return;
            var size = ((RectTransform)transform).rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            lastSize = size;
            var ratio = art.backgrounds.mainMenu == null ? 16f / 9f :
                art.backgrounds.mainMenu.rect.width / art.backgrounds.mainMenu.rect.height;
            var bgWidth = Mathf.Max(size.x, size.y * ratio);
            SetBox(backdrop, 0, 0, bgWidth, bgWidth / ratio);
            var width = Mathf.Min(930, size.x - 28);
            var height = Mathf.Min(620, size.y - 28);
            SetBox(panel, 0, 0, width, height);
            SetBox((RectTransform)title.transform, 0, height * 0.39f, width - 36, 75);
            SetBox((RectTransform)winnerText.transform, 0, height * 0.28f, width - 36, 42);
            var narrow = width < 790;
            SetBox(catStage, narrow ? -width * 0.25f : -width * 0.26f,
                narrow ? 0 : 2, narrow ? 215 : 260, narrow ? 254 : 305);
            // The painted cat is 380 px tall inside a 305 px stage, so the stage is scaled to keep it in the panel.
            catStage.localScale = Vector3.one * (narrow ? 0.80f : 1.0f);
            if (displayedCat != null) displayedCat.SetGroundAnchor(Vector2.zero);
            SetBox(scorePanel, width * 0.22f, 0, Mathf.Min(365, width * 0.50f),
                Mathf.Min(270, height * 0.47f));
            SetBox(actions, 0, -height * 0.36f, Mathf.Min(520, width - 48), 55);
            SetBox((RectTransform)playAgain.transform, -136, 0, 252, 52);
            SetBox((RectTransform)mainMenu.transform, 136, 0, 252, 52);
            if (actions.rect.width < 520)
            {
                var buttonWidth = (actions.rect.width - 12) * 0.5f;
                SetBox((RectTransform)playAgain.transform, -(buttonWidth + 12) * 0.5f, 0,
                    buttonWidth, 52);
                SetBox((RectTransform)mainMenu.transform, (buttonWidth + 12) * 0.5f, 0,
                    buttonWidth, 52);
            }
            SetBox((RectTransform)waitText.transform, 0, -height * 0.46f, width - 32, 28);
        }

        private static Button MakeButton(string name, string caption, Transform parent, Color baseColor)
        {
            var image = Image(name, parent, RoundedSprite(), Color.white);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            DockUiStyle.Button(button, baseColor);
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f);
            colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.30f);
            colors.disabledColor = new Color(0.19f, 0.29f, 0.33f, 0.74f);
            colors.fadeDuration = 0.13f;
            button.colors = colors;
            image.raycastTarget = true;
            var label = Label("Label", image.transform, 21, TextAlignmentOptions.Center);
            label.text = caption;
            Stretch((RectTransform)label.transform);
            return button;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, float size,
            TextAlignmentOptions alignment)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            node.transform.SetParent(parent, false);
            var text = node.GetComponent<TextMeshProUGUI>();
            text.font = DockUiStyle.Theme.displayFontTmp;
            text.fontSize = size;
            text.fontSizeMin = Mathf.Max(12, size * 0.62f);
            text.fontSizeMax = size;
            text.enableAutoSizing = true;
            text.fontStyle = FontStyles.Bold;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static Image Image(string name, Transform parent, Sprite sprite, Color color)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(parent, false);
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetBox(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static Sprite RoundedSprite()
        {
            const int size = 64, radius = 13;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = Mathf.Max(Mathf.Max(radius - x, 0), x - (size - radius - 1));
                var dy = Mathf.Max(Mathf.Max(radius - y, 0), y - (size - radius - 1));
                pixels[y * size + x] = new Color32(255, 255, 255,
                    (byte)(dx * dx + dy * dy <= radius * radius ? 255 : 0));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite BubbleSprite()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = x - 15.5f;
                var dy = y - 15.5f;
                var distance = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * size + x] = new Color32(255, 255, 255,
                    (byte)(distance > 12 && distance < 15 ? 225 : 0));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
