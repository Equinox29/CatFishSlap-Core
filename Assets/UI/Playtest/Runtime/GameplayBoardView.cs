using System;
using System.Collections.Generic;
using CatFishSlap.Art;
using CatFishSlap.Phase1;
using CatFishSlap.Phase2;
using CatFishSlap.Phase3;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    public sealed class GameplayBoardView : MonoBehaviour
    {
        private GameVisualLibrary library;
        private MatchFlowController match;
        private RpsView rpsView;
        private SessionController session;
        private RectTransform canvas;
        private RectTransform root;
        private RectTransform actionBar;
        private RectTransform boardBackground;
        private RectTransform opponentHudPanel, playerHudPanel, meterPanel;
        private DockHealthRow ownHearts, rivalHearts;
        private Image opponentPortrait, playerPortrait;
        private RectTransform playerMeterFill, opponentMeterFill;
        private UnityEngine.UI.Text playerMeterText, opponentMeterText;
        private UnityEngine.UI.Image playerMeterFrame, opponentMeterFrame;
        private float playerMeterShown, opponentMeterShown;
        private TextMeshProUGUI upperHud;
        private TextMeshProUGUI lowerHud;
        // HUD stat rows (icon + number). Null when the theme has no icons; the old text is used then.
        private TextMeshProUGUI upperWins, upperFish, lowerWins, lowerFish;
        private RectTransform upperFill, lowerFill;
        private UnityEngine.UI.Text phaseLabel;
        private UnityEngine.UI.Text eventLabel;
        private UnityEngine.UI.Image phaseBackdrop, eventBackdrop;
        private UnityEngine.UI.Text fishDecision;
        private UnityEngine.UI.Text lastDraw;
        private UnityEngine.UI.Button[] hand;
        private readonly UnityEngine.UI.Button[] pondCards = new UnityEngine.UI.Button[8];
        private readonly Image[] pondRipples = new Image[8];
        private readonly Image[] pondShadows = new Image[8];
        private readonly float[] pondRefillAt = new float[8];
        private readonly float[] pondPresence = new float[8];
        private readonly Vector2[] pondCurrent = new Vector2[8];
        private int shownPondRefillSignal;
        private bool wasPicking;
        // Two loose bunches of floating cards, left and right of the centre where the RPS cards land.
        // Offsets are in card widths from the bunch centre, so the groups scale with the card size.
        // Fish cards are scattered across the pond, not stacked in groups. Each entry is a position as a
        // fraction of the canvas from its centre; they stay clear of the RPS banner, the centre pile,
        // the hand and the HUD plates.
        private readonly Vector2[] pondBunchCentre =
        {
            new Vector2(-0.34f, 0.13f), new Vector2(-0.17f, 0.06f),
            new Vector2(-0.28f, -0.05f), new Vector2(-0.20f, -0.14f),
            new Vector2(0.31f, 0.11f), new Vector2(0.22f, -0.02f),
            new Vector2(0.31f, -0.11f), new Vector2(0.34f, 0.015f)
        };
        private readonly Vector2[] pondBunchOffset =
        {
            Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero,
            Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero
        };
        // Resting tilt of each scattered card, in degrees.
        private static readonly float[] pondTilt = { -14f, 9f, 17f, -8f, 12f, -16f, 6f, -11f };
        // Poker-style RPS: chosen cards sit face-down in the middle, then flip together.
        private int centreTurn = -1;
        private bool ownCentreSent, otherCentreSent, ownCentreArrived, otherCentreArrived, flipStarted;
        private float centreArrivedAt;
        private bool buffInitialized;
        private int shownBuffSignal;
        private ScreenEffects screenEffects;
        private PvfxEffectPlayer boardPvfx;
        private FisherCatAnimator dealerCat;
        private DealerSticker dealerSticker;
        private RectTransform dealerHolder;
        private float nextShuffleAt;
        public bool RpsRevealFinished => ownReveal != null && otherReveal != null &&
            ownReveal.State == RpsCardVisual.CardState.Face && otherReveal.State == RpsCardVisual.CardState.Face;
        private readonly List<UnityEngine.UI.Image> ownFish = new List<UnityEngine.UI.Image>();
        private readonly List<UnityEngine.UI.Image> otherFish = new List<UnityEngine.UI.Image>();
        private readonly List<UnityEngine.UI.Image> otherHand = new List<UnityEngine.UI.Image>();
        private RectTransform ownFishViewport;
        private RectTransform ownFishContent;
        private ScrollRect ownFishScroll;
        private Button collectionButton;
        private TextMeshProUGUI collectionCaption;
        private bool collectionOpen = true;
        private Image rpsFocusShade;
        private int lastPickedSlot;
        private RpsCardVisual ownReveal;
        private RpsCardVisual otherReveal;
        private UnityEngine.UI.Image fishDetail;
        private TextMeshProUGUI fishDetailName;
        private TextMeshProUGUI fishDetailAbility;
        private Vector2 lastSize;
        private SfxDirector sfx;
        private PooledUiBurst fishBurst, pondBurst;
        private PhysicalDeckView fishDeck;
        private CardFlightView cardFlights;
        private int shownHandTurn = -1, shownRevealTurn = -1;
        private int presentedTurnId = -1;
        private RpsCard[] presentedHand;
        private readonly int[] dealtCardIds = new int[3];
        private int shownOwnFishCount = -1, shownOtherFishCount = -1;
        private int shownFishEventSerial;
        private int shownPrivateFishId;
        private bool fishEffectInitialized;

        public GameVisualLibrary Library => library;
        public int OwnFishShown => ownFish.Count;
        public int OpponentFishShown => otherFish.Count;
        public int OpponentHandShown => otherHand.Count;

        public void Initialize(GameVisualLibrary visuals)
        {
            library = visuals;
            canvas = (RectTransform)transform;
            match = FindFirstObjectByType<MatchFlowController>();
            session = FindFirstObjectByType<SessionController>();
            rpsView = GetComponent<RpsView>();
            sfx = GetComponent<SfxDirector>();
            var oldSession = transform.Find("ConnectedSession");
            var oldFish = transform.Find("FishPanel");
            var overlay = transform.Find("Phase4Overlay");
            if (oldSession == null || oldFish == null || overlay == null || match == null || rpsView == null)
                throw new InvalidOperationException("Playable scene is missing a board dependency.");
            fishDecision = ChildText(oldFish, "FishDecision");
            lastDraw = ChildText(oldFish, "LastFishDraw");

            root = Rect("GameplayBoard", canvas);
            Stretch(root);
            root.SetSiblingIndex(overlay.GetSiblingIndex());
            var board = Image("PondBoard", root,
                visuals.backgrounds.gameplay != null ? visuals.backgrounds.gameplay : visuals.board.completeBoard,
                Color.white);
            boardBackground = (RectTransform)board.transform;
            board.preserveAspect = false;
            var shadows = Rect("PondFishShadows", root);
            Stretch(shadows);
            shadows.gameObject.AddComponent<PondFishShadows>();

            var topBand = Image("OpponentHudBand", root, null, Color.white);
            DockUiStyle.Panel(topBand);
            opponentHudPanel = (RectTransform)topBand.transform;
            var bottomBand = Image("PlayerHudBand", root, null, Color.white);
            DockUiStyle.Panel(bottomBand);
            playerHudPanel = (RectTransform)bottomBand.transform;
            upperHud = HudLabel("OpponentHud", topBand.transform);
            lowerHud = HudLabel("PlayerHud", bottomBand.transform);
            HudText((RectTransform)upperHud.transform);
            HudText((RectTransform)lowerHud.transform);
            opponentPortrait = CreatePortrait("OpponentPortrait", opponentHudPanel);
            playerPortrait = CreatePortrait("PlayerPortrait", playerHudPanel);
            var ownText = (RectTransform)lowerHud.transform;
            ownText.offsetMin = new Vector2(20, ownText.offsetMin.y);
            var hudTheme = DockUiStyle.Theme;
            if (hudTheme != null && hudTheme.iconTrophy != null && hudTheme.iconFish != null)
            {
                // Name on the top line, then trophy + wins and fish + weight, then hearts.
                foreach (var hudName in new[] { upperHud, lowerHud })
                {
                    var nameRect = (RectTransform)hudName.transform;
                    nameRect.anchorMin = new Vector2(0, 0.60f);
                    nameRect.offsetMin = new Vector2(nameRect.offsetMin.x, 0);
                    nameRect.offsetMax = new Vector2(-18, -6);
                }
                CreateHudStats(opponentHudPanel, 62, out upperWins, out upperFish, out upperFill);
                CreateHudStats(playerHudPanel, 62, out lowerWins, out lowerFish, out lowerFill);
                CreateNameTab(opponentHudPanel, upperHud, true);
                CreateNameTab(playerHudPanel, lowerHud, false);
            }            CreateMeters();
            ownHearts = DockHealthRow.Create(playerHudPanel, new Vector2(56, 62));
            rivalHearts = DockHealthRow.Create(opponentHudPanel, new Vector2(56, 62));

            phaseBackdrop = Image("PhaseBackdrop", root, null,
                new Color(0.025f, 0.10f, 0.16f, 0.86f));
            eventBackdrop = Image("EventBackdrop", root, null,
                new Color(0.025f, 0.10f, 0.16f, 0.89f));
            phaseLabel = Label("Phase", root, 22, TextAnchor.MiddleCenter);
            eventLabel = Label("FishEvent", root, 18, TextAnchor.MiddleCenter);
            phaseLabel.fontStyle = FontStyle.Bold;
            eventLabel.fontStyle = FontStyle.Bold;
            DockUiStyle.Banner(phaseBackdrop);
            DockUiStyle.Typography(phaseLabel);
            DockUiStyle.Notice(eventBackdrop);
            eventBackdrop.enabled = false;
            var phaseBack = phaseLabel.gameObject.AddComponent<UnityEngine.UI.Outline>();
            phaseBack.effectColor = Color.black;
            var eventBack = eventLabel.gameObject.AddComponent<UnityEngine.UI.Outline>();
            eventBack.effectColor = Color.black;

            actionBar = Rect("Actions", root);
            var layout = actionBar.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.spacing = 6;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            hand = new UnityEngine.UI.Button[3];
            for (var i = 0; i < hand.Length; i++)
            {
                hand[i] = ChildButton(oldSession, "Card" + (i + 1));
                hand[i].transform.SetParent(root, false);
                hand[i].gameObject.AddComponent<CardHover>();
                hand[i].gameObject.AddComponent<RpsCardVisual>();
                hand[i].onClick.AddListener(() => sfx?.Play(SfxCue.CardTap, 0.65f));
                var label = hand[i].GetComponentInChildren<UnityEngine.UI.Text>();
                label.fontSize = 14;
                label.alignment = TextAnchor.LowerCenter;
                label.raycastTarget = false;
                label.color = new Color(1, 1, 1, 0);
                label.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
                var fallback = Label("FallbackSymbol", hand[i].transform, 17, TextAnchor.MiddleCenter);
                fallback.fontStyle = FontStyle.Bold;
                Stretch((RectTransform)fallback.transform, 4, 30);
            }

            MoveAction(oldSession, "ContinueButton");
            HideContinue(ChildButton(actionBar, "ContinueButton"));
            MoveAction(oldFish, "BoostButton");
            MoveAction(oldFish, "DebuffButton");
            MoveAction(oldFish, "PufferSelfButton");
            MoveAction(oldFish, "PufferOpponentButton");
            var disconnect = ChildButton(oldSession, "DisconnectButton");
            disconnect.transform.SetParent(root, false);
            var disconnectRect = (RectTransform)disconnect.transform;
            disconnectRect.anchorMin = disconnectRect.anchorMax = new Vector2(0, 1);
            disconnectRect.pivot = new Vector2(0, 1);
            disconnectRect.sizeDelta = new Vector2(146, 42);
            disconnectRect.anchoredPosition = new Vector2(10, -8);
            DockUiStyle.Button(disconnect, new Color(0.72f, 0.37f, 0.29f));
            disconnectButton = disconnect;

            MuteLegacyPanel(oldSession);
            MuteLegacyPanel(oldFish);
            MakeDeck("FishDeck", "FISH DECK", visuals.fishCards.cardBack, false);
            fishDeck.gameObject.SetActive(false);
            CreatePondCards();
            rpsFocusShade = Image("RpsFocusShade", root, null, new Color(0.015f, 0.06f, 0.10f, 0));
            rpsFocusShade.raycastTarget = false;
            rpsFocusShade.rectTransform.anchorMin = Vector2.zero;
            rpsFocusShade.rectTransform.anchorMax = Vector2.one;
            rpsFocusShade.rectTransform.offsetMin = rpsFocusShade.rectTransform.offsetMax = Vector2.zero;
            opponentHudPanel.SetAsLastSibling(); playerHudPanel.SetAsLastSibling();
            meterPanel.SetAsLastSibling(); disconnect.transform.SetAsLastSibling();
            foreach (var card in hand) card.transform.SetAsLastSibling();
            phaseBackdrop.transform.SetAsLastSibling(); phaseLabel.transform.SetAsLastSibling();
            eventBackdrop.transform.SetAsLastSibling(); eventLabel.transform.SetAsLastSibling();
            CreateDealer(visuals);
            CreateFishScroll();
            var collectionImage = Image("FishCollectionButton", root, null, Color.white);
            collectionImage.raycastTarget = true;
            collectionButton = collectionImage.gameObject.AddComponent<Button>();
            DockUiStyle.Button(collectionButton, new Color(0.14f, 0.76f, 0.79f));
            collectionCaption = HudLabel("FishCollectionCaption", collectionButton.transform);
            collectionCaption.alignment = TextAlignmentOptions.Center;
            collectionCaption.fontSize = 13;
            Stretch((RectTransform)collectionCaption.transform);
            collectionButton.onClick.AddListener(() => collectionOpen = !collectionOpen);
            var effectRoot = Rect("FishEffectVfx", root);
            Stretch(effectRoot);
            fishBurst = effectRoot.gameObject.AddComponent<PooledUiBurst>();
            fishBurst.Initialize(true);
            var pondEffectRoot = Rect("PondRefillVfx", root);
            Stretch(pondEffectRoot);
            pondBurst = pondEffectRoot.gameObject.AddComponent<PooledUiBurst>();
            pondBurst.Initialize(true);
            var pvfxRoot = Rect("BoardPvfx", root);
            Stretch(pvfxRoot);
            boardPvfx = pvfxRoot.gameObject.AddComponent<PvfxEffectPlayer>();
            boardPvfx.Initialize();
            var screenRoot = Rect("ScreenEffects", root);
            Stretch(screenRoot);
            screenEffects = screenRoot.gameObject.AddComponent<ScreenEffects>();
            screenEffects.Initialize(root, boardPvfx);
            ownReveal = MakeReveal("YourReveal");
            otherReveal = MakeReveal("OpponentReveal");
            var flightRoot = Rect("CardFlights", root);
            Stretch(flightRoot);
            cardFlights = flightRoot.gameObject.AddComponent<CardFlightView>();
            cardFlights.Initialize();
            fishDetail = Image("FishDetail", root, null, Color.white);
            fishDetail.preserveAspect = true;
            var detailRect = (RectTransform)fishDetail.transform;
            detailRect.anchorMin = detailRect.anchorMax = new Vector2(0.5f, 0.5f);
            detailRect.sizeDelta = new Vector2(220, 308);
            MakeFishCaption(fishDetail.transform, "FishName", 0.81f, 0.98f, 19);
            MakeFishCaption(fishDetail.transform, "FishAbility", 0.03f, 0.28f, 14);
            fishDetailName = fishDetail.transform.Find("FishNameBand/FishName").GetComponent<TextMeshProUGUI>();
            fishDetailAbility = fishDetail.transform.Find("FishAbilityBand/FishAbility").GetComponent<TextMeshProUGUI>();
            fishDetail.gameObject.SetActive(false);
            // The scroll viewport has a raycast target for dragging. Keep action buttons
            // above it so the viewport cannot intercept Boost near its right edge.
            actionBar.SetAsLastSibling();
            root.gameObject.SetActive(false);
            Layout();
        }

        private void LateUpdate()
        {
            if (root == null) return;
            var visible = transform.Find("ConnectedSession").gameObject.activeSelf;
            root.gameObject.SetActive(visible);
            if (!visible || match == null || !match.IsSpawned || NetworkManager.Singleton == null)
            {
                fishEffectInitialized = false;
                fishBurst?.ResetEffect();
                pondBurst?.ResetEffect();
                cardFlights?.CancelAll();
                buffInitialized = false;
                centreTurn = -1;
                screenEffects?.Hide();
                shownHandTurn = shownRevealTurn = presentedTurnId = -1;
                presentedHand = null;
                shownOwnFishCount = shownOtherFishCount = -1;
                return;
            }
            if (canvas.rect.size != lastSize) Layout();

            var mine = NetworkManager.Singleton.LocalClientId == NetworkManager.ServerClientId ? 1 : 2;
            var other = 3 - mine;
            opponentPortrait.sprite = CatHead(other);
            playerPortrait.sprite = CatHead(mine);
            var fish = match.FishPublic;
            var score = match.MatchPublic;
            var mineHp = mine == 1 ? fish.Player1Hp : fish.Player2Hp;
            var otherHp = other == 1 ? fish.Player1Hp : fish.Player2Hp;
            var mineKg = mine == 1 ? fish.Player1WeightKg : fish.Player2WeightKg;
            var otherKg = other == 1 ? fish.Player1WeightKg : fish.Player2WeightKg;
            UpdateMeters(mine == 1 ? fish.Player1FishCount : fish.Player2FishCount, other == 1 ? fish.Player1FishCount : fish.Player2FishCount);
            if (!buffInitialized)
            {
                buffInitialized = true;
                shownBuffSignal = match.BuffSignal;
            }
            else if (match.BuffSignal != shownBuffSignal)
            {
                shownBuffSignal = match.BuffSignal;
                var choice = (BuffChoice)(shownBuffSignal & 3);
                if (choice == BuffChoice.Boost || choice == BuffChoice.Debuff)
                {
                    var winnerIsMe = match.Result.Winner == mine;
                    screenEffects.PlayBuff(choice == BuffChoice.Boost, winnerIsMe,
                        match.Result.ModifierMagnitudeKg, RootPoint(playerHudPanel) + new Vector2(60, 70),
                        RootPoint(opponentHudPanel) + new Vector2(-40, -70));
                    sfx?.Play(choice == BuffChoice.Boost ? SfxCue.Heal : SfxCue.Hit, 0.7f);
                }
            }
            dealerCat?.SetFacing(true);
            if ((dealerCat != null || dealerSticker != null) && Time.unscaledTime >= nextShuffleAt && !cardFlights.Busy &&
                match.Phase == RpsPhase.RPSSelection)
            {
                // Idle riffle while the players think, so the dealer never looks frozen.
                nextShuffleAt = Time.unscaledTime + 7f;
                dealerCat?.Shuffle();
                dealerSticker?.Shuffle();
            }
            ownHearts.SetHealth(mineHp); rivalHearts.SetHealth(otherHp);
            UpdatePondCards(mine);
            var mineWins = mine == 1 ? score.Player1Wins : score.Player2Wins;
            var otherWins = other == 1 ? score.Player1Wins : score.Player2Wins;
            var mineInk = mine == 1 ? fish.Player1InkPenaltySeconds : fish.Player2InkPenaltySeconds;
            var otherInk = other == 1 ? fish.Player1InkPenaltySeconds : fish.Player2InkPenaltySeconds;
            var waiting = match.Phase == RpsPhase.WaitingForPlayers;
            var opponentName = session != null && session.IsBotMatch ? "BOT" : "P" + other + " RIVAL";
            ApplyLeaveStyle(session != null && session.IsBotMatch);
            // Hearts are the only health display; the text carries wins and fish weight.
            if (upperWins != null)
            {
                upperHud.text = opponentName + (otherInk > 0 ? "   INK -" + otherInk + "s" : "");
                upperWins.text = otherWins.ToString();
                upperFish.text = otherKg + "/" + match.FishThresholdKg + " kg";
                SetGauge(upperFill, otherKg, match.FishThresholdKg);
                SetGauge(lowerFill, mineKg, match.FishThresholdKg);
                lowerHud.text = "YOU" + (mineInk > 0 ? "   INK -" + mineInk + "s" : "");
                lowerWins.text = mineWins.ToString();
                lowerFish.text = mineKg + "/" + match.FishThresholdKg + " kg";
            }
            else
            {
            upperHud.text = opponentName + "\nWINS " + otherWins + "   FISH " + otherKg +
                "/" + match.FishThresholdKg + " kg" +
                (otherInk > 0 ? "\nINK -" + otherInk + "s" : "");
            lowerHud.text = "YOU\nWINS " + mineWins + "   FISH " + mineKg +
                "/" + match.FishThresholdKg + " kg" +
                (mineInk > 0 ? "\nINK -" + mineInk + "s" : "");
            }
            // The threshold gauge is part of the table and always shown, empty or not.
            meterPanel.gameObject.SetActive(true);
            phaseLabel.text = "ROUND " + Mathf.Max(1, score.Round) + "  |  " +
                (match.Phase == RpsPhase.FishPick ?
                    (match.PondPicker == 0 ? "FISH CARD RISING" :
                        match.PondPicker == mine ? "PICK A FISH CARD" : "RIVAL PICKING FISH") +
                    (match.PondPicker == 0 ? "" : "  |  " + match.PondSeconds + "s") :
                    match.Phase == RpsPhase.BuffDecision ?
                        "CHOOSE BOOST OR DEBUFF  |  " + match.Result.ModifierMagnitudeKg + " kg" :
                        PhaseStatus(match.Phase)) +
                (match.Phase == RpsPhase.SlapPatternSelection ?
                    "  |  " + (mine == 1 ? score.Player1Seconds : score.Player2Seconds) + "s" : "");
            // The revealed RPS cards occupy this space. Their outcome panel supplies
            // the phase context until the next decision begins.
            var showPhase = match.Phase != RpsPhase.RPSResult;
            phaseLabel.enabled = showPhase;
            phaseBackdrop.enabled = showPhase;
            eventLabel.text = BoardEvent();
            var eventY = match.Phase == RpsPhase.RPSResult ?
                -canvas.rect.height * 0.12f : canvas.rect.height * 0.12f;
            var eventPosition = new Vector2(Mathf.Min(38, canvas.rect.width * 0.04f), eventY);
            ((RectTransform)eventLabel.transform).anchoredPosition = eventPosition;
            ((RectTransform)eventBackdrop.transform).anchoredPosition = eventPosition;
            eventBackdrop.enabled = !string.IsNullOrWhiteSpace(eventLabel.text);
            if (match.Phase == RpsPhase.RPSResult)
            {
                actionBar.anchoredPosition = new Vector2(canvas.rect.width * 0.39f,
                    -canvas.rect.height * 0.12f);
                actionBar.sizeDelta = new Vector2(Mathf.Min(170, canvas.rect.width * 0.18f), 46);
            }
            else if (match.Phase == RpsPhase.BuffDecision ||
                     (match.Phase == RpsPhase.FishResolution && fish.PendingPufferOwner != 0))
            {
                actionBar.anchoredPosition = new Vector2(0, -canvas.rect.height * 0.13f);
                actionBar.sizeDelta = new Vector2(Mathf.Min(360, canvas.rect.width * 0.38f), 46);
            }
            else
            {
                actionBar.anchoredPosition = new Vector2(canvas.rect.width * 0.27f,
                    -canvas.rect.height * 0.11f);
                actionBar.sizeDelta = new Vector2(Mathf.Min(360, canvas.rect.width * 0.36f), 46);
            }
            UpdateHand(match.LocalHand, mine);
            UpdateReveal(mine);
            var opponentLocked = other == 1 ? match.HostLocked : match.ClientLocked;
            UpdateOpponentHand(waiting ? 0 : opponentLocked ? 2 : 3);
            UpdateFish(match.LocalFish.Cards, mine == 1 ? fish.Player2FishCount : fish.Player1FishCount);
            var picking = match.Phase == RpsPhase.FishPick;
            var hasCollection = ownFish.Count > 0;
            collectionButton.gameObject.SetActive(hasCollection);
            collectionCaption.text = collectionOpen ? "HIDE FISH" : "SHOW FISH";
            var showCollection = hasCollection && collectionOpen;
            ownFishViewport.gameObject.SetActive(showCollection);
            if (!showCollection) fishDetail.gameObject.SetActive(false);
            foreach (var card in otherFish) card.gameObject.SetActive(true);
            var focus = match.Phase == RpsPhase.RPSSelection || match.Phase == RpsPhase.RPSResult;
            var shade = rpsFocusShade.color;
            shade.a = Mathf.MoveTowards(shade.a, focus ? 0.42f : 0f, Time.unscaledDeltaTime * 2f);
            rpsFocusShade.color = shade;
            PresentCardTransitions(match.LocalHand, mine);
            UpdateFishEffects();
        }

        private void PresentCardTransitions(RpsCard[] cards, int mine)
        {
            if (match.Phase == RpsPhase.SlapPending ||
                match.Phase == RpsPhase.SlapPatternSelection ||
                match.Phase == RpsPhase.SlapResolution ||
                match.Phase == RpsPhase.SlapResult ||
                match.Phase == RpsPhase.RoundComplete ||
                match.Phase == RpsPhase.MatchComplete)
            {
                cardFlights.CancelAll();
                shownOwnFishCount = ownFish.Count;
                shownOtherFishCount = otherFish.Count;
                return;
            }
            if (cards != null && cards.Length == hand.Length && match.LocalHandTurnId != shownHandTurn)
            {
                cardFlights.CancelAll();
                var firstDeal = shownHandTurn < 0 || match.LocalHandTurnId <= shownHandTurn;
                shownHandTurn = match.LocalHandTurnId;
                if (firstDeal)
                {
                    dealerCat?.Shuffle();
                    dealerSticker?.Shuffle();
                    fishDeck.PlayShuffle();
                    sfx?.Play(SfxCue.Draw, 0.35f);
                }
                else { dealerCat?.Deal(); dealerSticker?.Deal(); }
                var dealOrigin = DealerDeckPoint();
                for (var i = 0; i < hand.Length; i++)
                {
                    if (firstDeal || cards[i].Id != dealtCardIds[i])
                    {
                        var target = hand[i].GetComponent<CanvasGroup>();
                        if (target == null) target = hand[i].gameObject.AddComponent<CanvasGroup>();
                        target.alpha = 0;
                        var arrivingCard = target;
                        // The dealer cat flicks each card out of the deck in turn.
                        cardFlights.Fly(library.rpsCards.cardBack,
                        DockUiStyle.Theme.rpsCardFace != null ? DockUiStyle.Theme.rpsCardFace : RpsArt(cards[i]),
                            dealOrigin, RootPoint(hand[i].transform),
                            ((RectTransform)hand[i].transform).sizeDelta,
                            (firstDeal ? 0.55f : 0.12f) + i * 0.16f,
                            () => { if (arrivingCard != null) arrivingCard.alpha = 1; });
                    }
                    dealtCardIds[i] = cards[i].Id;
                }
            }
            // The chosen card leaves the hand and lands face-down in the middle of the pond.
            // The opponent's card does the same, so neither side can read the other until both flip.
            if (match.TurnId != centreTurn)
            {
                centreTurn = match.TurnId;
                ownCentreSent = otherCentreSent = ownCentreArrived = otherCentreArrived = flipStarted = false;
                ownReveal.gameObject.SetActive(false);
                otherReveal.gameObject.SetActive(false);
            }
            var inRpsExchange = match.Phase == RpsPhase.RPSSelection || match.Phase == RpsPhase.RPSResolution ||
                match.Phase == RpsPhase.RPSResult;
            var resolvedNow = match.Phase == RpsPhase.RPSResult && match.Result.Resolved;
            var mineLockedNow = mine == 1 ? match.HostLocked : match.ClientLocked;
            var otherLockedNow = mine == 1 ? match.ClientLocked : match.HostLocked;
            if (inRpsExchange && (mineLockedNow || resolvedNow) && !ownCentreSent)
            {
                ownCentreSent = true;
                SendCardToCentre(ownReveal, SelectedHandTransform(), true);
            }
            if (inRpsExchange && (otherLockedNow || resolvedNow) && !otherCentreSent)
            {
                otherCentreSent = true;
                SendCardToCentre(otherReveal, otherHand.Count > 1 ? otherHand[1].transform : opponentHudPanel, false);
            }
            if (resolvedNow && ownCentreArrived && otherCentreArrived && !flipStarted &&
                Time.unscaledTime >= centreArrivedAt + 0.55f)
            {
                // Simultaneous flip, like showing down in poker.
                flipStarted = true;
                var result = match.Result;
                var mineCard = mine == 1 ? result.Player1Card : result.Player2Card;
                var otherCard = mine == 1 ? result.Player2Card : result.Player1Card;
                ownReveal.Prepare(mineCard, RpsArt(mineCard), result.Winner == mine);
                otherReveal.Prepare(otherCard, RpsArt(otherCard), result.Winner == 3 - mine);
                ownReveal.BeginFlip();
                otherReveal.BeginFlip();
                shownRevealTurn = result.TurnId;
            }
            if (shownOwnFishCount < 0) shownOwnFishCount = ownFish.Count;
            else if (ownFish.Count > shownOwnFishCount)
            {
                for (var i = shownOwnFishCount; i < ownFish.Count; i++)
                {
                    // The private draw event owns the reveal, including instant-effect fish.
                    var group = ownFish[i].GetComponent<CanvasGroup>();
                    if (group != null) group.alpha = 1;
                }
                shownOwnFishCount = ownFish.Count;
            }
            else shownOwnFishCount = ownFish.Count;
            if (shownOtherFishCount < 0) shownOtherFishCount = otherFish.Count;
            else if (otherFish.Count > shownOtherFishCount)
            {
                for (var i = shownOtherFishCount; i < otherFish.Count; i++)
                {
                    var arrivingBack = otherFish[i].GetComponent<CanvasGroup>();
                    if (arrivingBack == null) arrivingBack = otherFish[i].gameObject.AddComponent<CanvasGroup>();
                    arrivingBack.alpha = 0;
                    cardFlights.Fly(library.fishCards.cardBack, null,
                        Vector2.zero, RootPoint(otherFish[i].transform),
                        ((RectTransform)otherFish[i].transform).sizeDelta,
                        (i - shownOtherFishCount) * 0.08f,
                        () => { if (arrivingBack != null) arrivingBack.alpha = 1; });
                }
                shownOtherFishCount = otherFish.Count;
            }
            else shownOtherFishCount = otherFish.Count;
        }

        private Transform SelectedHandTransform()
        {
            if (presentedHand != null)
                for (var i = 0; i < presentedHand.Length && i < hand.Length; i++)
                    if (presentedHand[i].Id == rpsView.SelectedCardId) return hand[i].transform;
            return hand[1].transform;
        }

        private Vector2 RootPoint(Transform target) => root.InverseTransformPoint(target.position);

        // Caption plus a slow card flight so the player can follow who gave which Fish to whom.
        private string captionText = string.Empty;
        private float captionUntil;

        private void AnnounceFishTransfer(string message)
        {
            var mine = NetworkManager.Singleton.IsHost ? 1 : 2;
            var recipient = 0;
            string caption = null;
            if (message.Contains("Pufferfish: Player "))
            {
                recipient = message[message.IndexOf("Pufferfish: Player ", System.StringComparison.Ordinal) + 19] - '0';
                caption = recipient == mine ? "PUFFERFISH!\nIt lands on YOU: -1 HP" : "PUFFERFISH!\nIt lands on your rival: -1 HP";
            }
            else if (message.Contains("stole one Fish from Player "))
            {
                var at = message.IndexOf("Player ", System.StringComparison.Ordinal) + 7;
                var thief = message[at] - '0';
                recipient = thief;
                caption = thief == mine ? "WILD SNAKE!\nYou stole a Fish from your rival" : "WILD SNAKE!\nYour rival stole one of your Fish";
            }
            if (caption == null || recipient == 0) return;
            captionText = caption;
            captionUntil = Time.unscaledTime + 3.0f;
            var target = RootPoint(recipient == mine ? playerHudPanel : opponentHudPanel);
            var source = RootPoint(recipient == mine ? opponentHudPanel : playerHudPanel);
            cardFlights.Fly(library.fishCards.cardBack, null, source, target, new Vector2(68, 95), 0.4f, null, 1.8f);
        }

        private void UpdateFishEffects()
        {
            var packet = match.LocalFish;
            var message = match.LastFishEvent;
            if (!fishEffectInitialized)
            {
                fishEffectInitialized = true;
                shownFishEventSerial = match.LastFishEventSerial;
                shownPrivateFishId = packet.HasLastDraw ? packet.LastDraw.InstanceId : 0;
                return;
            }
            if (packet.HasLastDraw && packet.LastDraw.InstanceId != shownPrivateFishId)
            {
                shownPrivateFishId = packet.LastDraw.InstanceId;
                if (FishDefinitionFor(packet.LastDraw.Type).Classification == FishClass.Special)
                {
                    captionText = "SPECIAL FISH!\n" + FishDefinitionFor(packet.LastDraw.Type).DisplayName;
                    captionUntil = Time.unscaledTime + 2.5f;
                }
                var origin = pondCurrent[lastPickedSlot];
                var target = ownFish.Count > 0 && collectionOpen ? RootPoint(ownFish[ownFish.Count - 1].transform) : RootPoint(playerHudPanel);
                cardFlights.RevealFish(library.fishCards.cardBack, FishArt(packet.LastDraw.Type),
                    origin, target, new Vector2(68, 95));
                fishBurst.Trigger(new Color(0.45f, 0.88f, 1f), new Vector2(-120, -80), 50);
            }
            if (shownFishEventSerial == match.LastFishEventSerial) return;
            shownFishEventSerial = match.LastFishEventSerial;
            if (string.IsNullOrEmpty(message)) return;
            AnnounceFishTransfer(message);
            if (message.Contains("Pufferfish:"))
                fishBurst.Trigger(new Color(0.55f, 0.94f, 1f), Vector2.zero, 120);
            else if (message.Contains("restored 1 HP") || message.Contains("gained 2kg at full HP"))
                fishBurst.Trigger(new Color(1f, 0.83f, 0.30f), new Vector2(0, -55), 92);
            else if (message.Contains("Ink time penalty"))
                fishBurst.Trigger(new Color(0.22f, 0.20f, 0.37f), Vector2.zero, 100);
            else if (message.Contains("doubled Fish progress"))
                fishBurst.Trigger(new Color(0.32f, 0.78f, 1f), Vector2.zero, 165);
            else if (message.Contains("Wild Snake revealed"))
                fishBurst.Trigger(new Color(0.65f, 1f, 0.42f), Vector2.zero, 86, 0.38f);
        }

        private void UpdateHand(RpsCard[] cards, int player)
        {
            var locked = player == 1 ? match.HostLocked : match.ClientLocked;
            if (cards != null && cards.Length == hand.Length &&
                match.LocalHandTurnId != presentedTurnId)
            {
                presentedTurnId = match.LocalHandTurnId;
                presentedHand = (RpsCard[])cards.Clone();
            }
            // Only an accepted server lock removes the selected card from view.
            // The authoritative replacement stays hidden until the next turn.
            var selectedId = rpsView.SelectedCardId;
            if (locked && selectedId > 0 && rpsView.SelectedHandSnapshot != null)
                presentedHand = rpsView.SelectedHandSnapshot;
            var showRemaining = locked && selectedId > 0 && presentedHand != null;
            var visibleCards = showRemaining ? presentedHand : cards;
            var chosenIndex = -1;
            if (showRemaining)
                for (var i = 0; i < presentedHand.Length; i++)
                    if (presentedHand[i].Id == selectedId) { chosenIndex = i; break; }
            var visibleCount = visibleCards == null ? 0 : visibleCards.Length -
                (chosenIndex >= 0 ? 1 : 0);
            var cardWidth = Mathf.Min(150, canvas.rect.width / 8f,
                canvas.rect.height / 4.6f * 0.72f);
            var cardHeight = cardWidth * 1.4f;
            var visibleIndex = 0;
            for (var i = 0; i < hand.Length; i++)
            {
                var hasCard = visibleCards != null && i < visibleCards.Length && i != chosenIndex;
                hand[i].gameObject.SetActive(hasCard);
                if (!hasCard) continue;
                var rect = (RectTransform)hand[i].transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
                rect.pivot = new Vector2(0.5f, 0);
                rect.sizeDelta = new Vector2(cardWidth, cardHeight);
                var selected = visibleCards[i].Id == selectedId && !locked;
                var hover = hand[i].GetComponent<CardHover>().Hovered && hand[i].interactable;
                var center = (visibleCount - 1) * 0.5f;
                var position = new Vector2((visibleIndex - center) * cardWidth * 0.88f,
                    66 + (visibleCount == 3 && visibleIndex == 1 ? 9 : 0) +
                    (selected ? 23 : hover ? 13 : 0));
                var targetRotation = Quaternion.Euler(0, 0, (center - visibleIndex) * 10);
                var blend = Mathf.Clamp01(Time.unscaledDeltaTime * 12f);
                rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, position, blend);
                rect.localRotation = Quaternion.Slerp(rect.localRotation, targetRotation, blend);
                hand[i].GetComponent<RpsCardVisual>().Show(visibleCards[i], RpsArt(visibleCards[i]),
                    selected, hover, false, false);
                hand[i].GetComponent<Image>().color = hand[i].interactable || locked ?
                    Color.white : new Color(0.70f, 0.76f, 0.80f);
                visibleIndex++;
            }
        }
        private void UpdateReveal(int mine)
        {
            var inExchange = match.Phase == RpsPhase.RPSSelection || match.Phase == RpsPhase.RPSResolution ||
                match.Phase == RpsPhase.RPSResult;
            if (!inExchange)
            {
                ownReveal.gameObject.SetActive(false);
                otherReveal.gameObject.SetActive(false);
                return;
            }
            // Cards stay hidden until their flight lands; the flight callbacks switch them on.
            if (ownCentreArrived) ownReveal.gameObject.SetActive(true);
            if (otherCentreArrived) otherReveal.gameObject.SetActive(true);
            if (match.Phase == RpsPhase.RPSResult && match.Result.Resolved && flipStarted)
            {
                var result = match.Result;
                ownReveal.RefreshFace(result.Winner == mine);
                otherReveal.RefreshFace(result.Winner == 3 - mine);
            }
        }

        private void SendCardToCentre(RpsCardVisual target, Transform from, bool own)
        {
            var group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            target.SetBack(library.rpsCards.cardBack);
            var rect = (RectTransform)target.transform;
            cardFlights.Fly(library.rpsCards.cardBack, null, RootPoint(from), rect.anchoredPosition,
                rect.sizeDelta, own ? 0f : 0.08f, () =>
                {
                    if (group != null) group.alpha = 1;
                    if (own) ownCentreArrived = true; else otherCentreArrived = true;
                    centreArrivedAt = Mathf.Max(centreArrivedAt, Time.unscaledTime);
                    target.gameObject.SetActive(true);
                    sfx?.Play(SfxCue.Lock, own ? 0.55f : 0.4f);
                });
        }

        private Vector2 DealerDeckPoint() =>
            dealerSticker != null ? RootPoint(dealerSticker.HeldDeck) :
            dealerCat != null && dealerCat.HeldDeck != null ? RootPoint(dealerCat.HeldDeck) :
            dealerHolder != null ? RootPoint(dealerHolder) : Vector2.zero;

        private void CreateDealer(GameVisualLibrary visuals)
        {
            dealerHolder = Rect("CatDealer", root);
            dealerHolder.anchorMin = dealerHolder.anchorMax = new Vector2(0.5f, 0.5f);
            dealerHolder.sizeDelta = Vector2.zero;
            dealerHolder.localScale = Vector3.one * 0.52f;
            var themeArt = DockUiStyle.Theme;
            if (themeArt != null && themeArt.dealerIdle != null)
            {
                // Painted three-quarter dealer (R6); the cutout rig below stays as the fallback.
                var spriteShadow = Resources.Load<Sprite>("VisualEffects/Kenney/circle_02");
                var floor = Image("DealerGroundShadow", dealerHolder, spriteShadow, new Color(0.10f, 0.05f, 0.02f, 0.45f));
                floor.raycastTarget = false;
                floor.rectTransform.anchorMin = floor.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                floor.rectTransform.sizeDelta = new Vector2(400, 80);
                floor.rectTransform.anchoredPosition = new Vector2(0, 14);
                dealerSticker = DealerSticker.Create(dealerHolder, themeArt.dealerIdle, themeArt.dealerDeal,
                    visuals.rpsCards.cardBack);
                return;
            }
            var prefab = visuals.slapRound.fisherCat2 != null ? visuals.slapRound.fisherCat2 :
                visuals.slapRound.fisherCat1;
            if (prefab == null) return;
            // Soft contact shadow so the sticker sits on the planks instead of floating over them.
            var shadowSprite = Resources.Load<Sprite>("VisualEffects/Kenney/circle_02");
            var groundShadow = Image("DealerGroundShadow", dealerHolder, shadowSprite, new Color(0.10f, 0.05f, 0.02f, 0.42f));
            groundShadow.raycastTarget = false;
            groundShadow.rectTransform.anchorMin = groundShadow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            groundShadow.rectTransform.sizeDelta = new Vector2(420, 90);
            groundShadow.rectTransform.anchoredPosition = new Vector2(10, -6);
            dealerCat = Instantiate(prefab, dealerHolder).GetComponent<FisherCatAnimator>();
            dealerCat.name = "DealerCat";
            dealerCat.SetFacing(true);
            dealerCat.SetGroundAnchor(Vector2.zero);
            dealerCat.SetDealer(visuals.rpsCards.cardBack);
            // Warm the sticker toward the dock light (top right) so it shares the scene palette.
            foreach (var part in dealerCat.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (part.sprite != null && part.sprite != visuals.rpsCards.cardBack)
                    part.color = new Color(part.color.r, part.color.g * 0.96f, part.color.b * 0.88f, part.color.a);
        }

        private static void HideContinue(Button button)
        {
            // Results now advance on their own; the old button stays only for probes and tests.
            var group = button.GetComponent<CanvasGroup>();
            if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            var element = button.GetComponent<LayoutElement>();
            if (element == null) element = button.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
        }

        private void UpdateOpponentHand(int count)
        {
            ResizeCards(otherHand, count, "OpponentRps", root);
            var width = Mathf.Min(77, canvas.rect.width / 12f);
            for (var i = 0; i < otherHand.Count; i++)
            {
                var card = otherHand[i];
                card.sprite = library.rpsCards.cardBack;
                card.color = card.sprite == null ? new Color(0.12f, 0.3f, 0.35f) : Color.white;
                var rect = (RectTransform)card.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(canvas.rect.width < 1100 ? 0.58f : 0.67f, 1);
                rect.pivot = new Vector2(0.5f, 1);
                rect.sizeDelta = new Vector2(width, width * 1.4f);
                rect.anchoredPosition = new Vector2((i - 1) * width * 0.82f, -58);
                rect.localRotation = Quaternion.Euler(0, 0, (i - 1) * 5);
            }
        }

        private static Sprite starSprite, discSprite;

        internal static Sprite Disc()
        {
            if (discSprite == null) { starSprite = ProceduralSprite(true); discSprite = ProceduralSprite(false); }
            return discSprite;
        }

        private static Sprite ProceduralSprite(bool star)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
            var pts = new Vector2[10];
            for (var k = 0; k < 10; k++)
            {
                var a = Mathf.PI / 5f * k - Mathf.PI / 2f;
                var rad = k % 2 == 0 ? 0.46f : 0.19f;
                pts[k] = new Vector2(0.5f + Mathf.Cos(a) * rad, 0.5f - Mathf.Sin(a) * rad);
            }
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var u = new Vector2((x + 0.5f) / n, (y + 0.5f) / n);
                float cover;
                if (!star) cover = Mathf.Clamp01((0.48f - Vector2.Distance(u, new Vector2(0.5f, 0.5f))) * n * 0.5f);
                else
                {
                    var inside = false;
                    for (int a = 0, b = 9; a < 10; b = a++)
                        if ((pts[a].y > u.y) != (pts[b].y > u.y) &&
                            u.x < (pts[b].x - pts[a].x) * (u.y - pts[a].y) / (pts[b].y - pts[a].y) + pts[a].x) inside = !inside;
                    cover = inside ? 1f : 0f;
                }
                tex.SetPixel(x, y, new Color(1, 1, 1, cover));
            }
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // Special fish: gold outline plus a gold disc with a red star in the top-right corner (card art untouched).
        private void SetSpecialMarker(UnityEngine.UI.Image card, bool special)
        {
            var badge = card.transform.Find("SpecialBadge");
            if (badge == null)
            {
                if (!special) return;
                if (starSprite == null) { starSprite = ProceduralSprite(true); discSprite = ProceduralSprite(false); }
                var disc = Image("SpecialBadge", card.transform, discSprite, new Color(0.91f, 0.77f, 0.32f));
                disc.raycastTarget = false;
                var rect = disc.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(-4, -4);
                rect.sizeDelta = new Vector2(24, 24);
                var star = Image("Star", disc.transform, starSprite, new Color(0.85f, 0.25f, 0.25f));
                star.raycastTarget = false;
                star.rectTransform.anchorMin = Vector2.zero; star.rectTransform.anchorMax = Vector2.one;
                star.rectTransform.offsetMin = new Vector2(4, 4); star.rectTransform.offsetMax = new Vector2(-4, -4);
                var ring = disc.gameObject.AddComponent<UnityEngine.UI.Outline>();
                ring.effectColor = new Color(0.105f, 0.07f, 0.15f); ring.effectDistance = new Vector2(1.5f, -1.5f);
                badge = disc.transform;
            }
            badge.gameObject.SetActive(special);
            var glow = card.GetComponent<UnityEngine.UI.Outline>();
            if (special && glow == null)
            {
                glow = card.gameObject.AddComponent<UnityEngine.UI.Outline>();
                glow.effectColor = new Color(0.95f, 0.76f, 0.28f, 0.95f);
                glow.effectDistance = new Vector2(3, 3);
            }
            if (glow != null) glow.enabled = special;
        }

        private void UpdateFish(FishCardInstance[] own, int opponentCount)
        {
            own = own ?? Array.Empty<FishCardInstance>();
            ResizeCards(ownFish, own.Length, "OwnedFish", ownFishContent);
            ResizeCards(otherFish, opponentCount, "HiddenFish", root);
            PlaceFish(ownFish, false);
            PlaceFish(otherFish, true);
            for (var i = 0; i < own.Length; i++)
            {
                ownFish[i].sprite = FishArt(own[i].Type);
                ownFish[i].color = ownFish[i].sprite == null ? new Color(0.18f, 0.50f, 0.48f) : Color.white;
                var definition = FishDefinitionFor(own[i].Type);
                SetSpecialMarker(ownFish[i], definition.Classification == FishClass.Special);
                var name = string.IsNullOrWhiteSpace(own[i].DisplayName) ? definition.DisplayName : own[i].DisplayName;
                var top = ownFish[i].transform.Find("FishNameBand/FishName").GetComponent<TextMeshProUGUI>();
                top.text = name + "  " + own[i].EffectiveWeightKg + "kg";
                var ability = ownFish[i].transform.Find("FishAbilityBand/FishAbility").GetComponent<TextMeshProUGUI>();
                ability.text = "SPECIAL";
                ability.transform.parent.gameObject.SetActive(false);
            }
            foreach (var card in otherFish)
            {
                card.sprite = library.fishCards.cardBack;
                card.color = card.sprite == null ? new Color(0.12f, 0.30f, 0.35f) : Color.white;
                card.GetComponentInChildren<UnityEngine.UI.Text>().text = string.Empty;
            }
            UpdateFishDetail(own);
        }

        private void UpdateFishDetail(FishCardInstance[] own)
        {
            fishDetail.gameObject.SetActive(false);
            for (var i = 0; i < own.Length; i++)
            {
                if (!ownFish[i].GetComponent<CardHover>().Hovered) continue;
                var definition = FishDefinitionFor(own[i].Type);
                fishDetail.sprite = ownFish[i].sprite;
                fishDetailName.text = (string.IsNullOrWhiteSpace(own[i].DisplayName) ?
                    definition.DisplayName : own[i].DisplayName) + "  " + own[i].EffectiveWeightKg + "kg";
                fishDetailAbility.text = FishAbilityText(definition.Effect);
                fishDetailAbility.transform.parent.gameObject.SetActive(definition.Effect != FishEffect.None);
                var cardPosition = root.InverseTransformPoint(ownFish[i].transform.position);
                var rect = (RectTransform)fishDetail.transform;
                var side = cardPosition.x > 0 ? -1 : 1;
                rect.anchoredPosition = new Vector2(Mathf.Clamp(cardPosition.x + side * 165,
                    -canvas.rect.width / 2 + 115, canvas.rect.width / 2 - 115),
                    Mathf.Clamp(cardPosition.y + 90, -canvas.rect.height / 2 + 158,
                        canvas.rect.height / 2 - 158));
                fishDetail.gameObject.SetActive(true);
                return;
            }
        }

        private FishDefinition FishDefinitionFor(FishType type)
        {
            foreach (var definition in match.FishDefinitions)
                if (definition.Type == type) return definition;
            throw new InvalidOperationException("Fish definition missing: " + type);
        }

        private string FishAbilityText(FishEffect effect)
        {
            switch (effect)
            {
                case FishEffect.Pufferfish: return "PUFFERFISH\nChosen recipient loses 1 HP.";
                case FishEffect.GoldenGlow: return "GOLDEN GLOW\nRestore 1 HP; at full HP, gain 2kg.";
                case FishEffect.InkSpray: return "INK SPRAY\nOpponent gets -" + match.FishInkPenaltySeconds + "s next Slap.";
                case FishEffect.TailSplash: return "TAIL SPLASH\nDouble Fish progress, up to " + match.FishThresholdKg + "kg.";
                case FishEffect.FishStolen: return "FISH STOLEN\nOpponent steals 1 random earlier Fish.";
                default: return string.Empty;
            }
        }

        private void PlaceFish(List<UnityEngine.UI.Image> cards, bool opponent)
        {
            if (!opponent)
            {
                var width = Mathf.Clamp(canvas.rect.width * 0.064f, 60, 78);
                var step = width + 10;
                var groupWidth = cards.Count == 0 ? 0 : cards.Count * step - 10;
                var contentWidth = Mathf.Max(ownFishViewport.rect.width, groupWidth + 16);
                var start = (contentWidth - groupWidth) / 2f;
                ownFishContent.sizeDelta = new Vector2(contentWidth, 0);
                for (var i = 0; i < cards.Count; i++)
                {
                    var rect = (RectTransform)cards[i].transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(width, width * 1.4f);
                    var slot = new Vector2(start + width / 2 + i * step, 0);
                    rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, slot,
                        Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
                    rect.localRotation = Quaternion.Slerp(rect.localRotation,
                        Quaternion.Euler(0, 0, (i % 3 - 1) * 2),
                        Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
                }
                return;
            }
            var opponentWidth = Mathf.Min(69, canvas.rect.width * 0.075f);
            var spacing = Mathf.Min(canvas.rect.width < 1100 ? 52 : 74, canvas.rect.width * 0.30f /
                Mathf.Max(1, cards.Count - 1));
            for (var i = 0; i < cards.Count; i++)
            {
                var rect = (RectTransform)cards[i].transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.21f, 1);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(opponentWidth, opponentWidth * 1.4f);
                rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition,
                    new Vector2(i * spacing, -58), Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
                rect.localRotation = Quaternion.Slerp(rect.localRotation,
                    Quaternion.Euler(0, 0, (i % 5 - 2) * 3),
                    Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
            }
        }

        private Sprite RpsArt(RpsCard card)
        {
            switch (card.Symbol)
            {
                case RpsSymbol.Rock: return library.rpsCards.rock;
                case RpsSymbol.Paper: return library.rpsCards.paper;
                case RpsSymbol.Scissors: return library.rpsCards.scissors;
                default: return null;
            }
        }

        private Sprite FishArt(FishType type)
        {
            var art = library.fishCards;
            CardArtwork entry;
            switch (type)
            {
                case FishType.Tilapia: entry = art.tilapia; break;
                case FishType.Mackerel: entry = art.mackerel; break;
                case FishType.Tuna: entry = art.tuna; break;
                case FishType.Squid: entry = art.squid; break;
                case FishType.Pufferfish: entry = art.pufferfish; break;
                case FishType.GoldenTilapia: entry = art.goldenTilapia; break;
                case FishType.InkSquid: entry = art.inkSquid; break;
                case FishType.Whale: entry = art.whale; break;
                case FishType.WildSnake: entry = art.wildSnake; break;
                default: entry = null; break;
            }
            return entry == null ? null : entry.completeCard;
        }

        private void Layout()
        {
            lastSize = canvas.rect.size;
            var width = lastSize.x;
            var height = lastSize.y;
            var sprite = boardBackground.GetComponent<Image>().sprite;
            if (sprite != null)
            {
                var aspect = sprite.rect.width / sprite.rect.height;
                var imageWidth = Mathf.Max(width, height * aspect);
                boardBackground.anchorMin = boardBackground.anchorMax = new Vector2(0.5f, 0.5f);
                boardBackground.pivot = new Vector2(0.5f, 0.5f);
                boardBackground.sizeDelta = new Vector2(imageWidth, imageWidth / aspect);
                boardBackground.anchoredPosition = Vector2.zero;
            }
            PositionCorner(opponentHudPanel, 1, 1, -10, -22, Mathf.Min(300, width * 0.32f), 108);
            PositionCorner(playerHudPanel, 0, 0, 44, 10, Mathf.Min(300, width * 0.32f), 108);
            var heartRoom = Mathf.Min(300, width * 0.32f) - 56f - 52f;
            ownHearts.FitWidth(heartRoom);
            rivalHearts.FitWidth(heartRoom);
            meterPanel.anchorMin = meterPanel.anchorMax = new Vector2(0, 0.5f);
            meterPanel.pivot = new Vector2(0, 0.5f);
            meterPanel.anchoredPosition = new Vector2(10, 0);
            meterPanel.sizeDelta = new Vector2(Mathf.Min(124, width * 0.14f), Mathf.Min(118, height * 0.26f));
            var phaseRect = (RectTransform)phaseLabel.transform;
            phaseRect.anchorMin = phaseRect.anchorMax = new Vector2(0.5f, 0.5f);
            phaseRect.sizeDelta = new Vector2(Mathf.Min(520, width * 0.56f), 38);
            phaseRect.anchoredPosition = new Vector2(0, height * 0.22f);
            var phaseBackRect = (RectTransform)phaseBackdrop.transform;
            phaseBackRect.anchorMin = phaseBackRect.anchorMax = new Vector2(0.5f, 0.5f);
            phaseBackRect.sizeDelta = phaseRect.sizeDelta + new Vector2(70, 28);
            phaseBackRect.anchoredPosition = phaseRect.anchoredPosition;
            var eventRect = (RectTransform)eventLabel.transform;
            eventRect.anchorMin = eventRect.anchorMax = new Vector2(0.5f, 0.5f);
            eventRect.sizeDelta = new Vector2(Mathf.Min(470, width * 0.50f), 50);
            eventRect.anchoredPosition = new Vector2(Mathf.Min(38, width * 0.04f), height * 0.12f);
            var eventBackRect = (RectTransform)eventBackdrop.transform;
            eventBackRect.anchorMin = eventBackRect.anchorMax = new Vector2(0.5f, 0.5f);
            eventBackRect.sizeDelta = eventRect.sizeDelta + new Vector2(14, 6);
            eventBackRect.anchoredPosition = eventRect.anchoredPosition;
            actionBar.anchorMin = actionBar.anchorMax = new Vector2(0.5f, 0.5f);
            actionBar.sizeDelta = new Vector2(Mathf.Min(360, width * 0.36f), 46);
            actionBar.anchoredPosition = new Vector2(width * 0.27f, -height * 0.11f);
            ownFishViewport.anchorMin = ownFishViewport.anchorMax = new Vector2(0.5f, 0);
            ownFishViewport.pivot = new Vector2(0.5f, 0);
            ownFishViewport.sizeDelta = new Vector2(Mathf.Min(630, width * 0.54f),
                Mathf.Min(136, height * 0.19f));
            ownFishViewport.anchoredPosition = new Vector2(0, height * 0.34f);
            var collectionRect = (RectTransform)collectionButton.transform;
            collectionRect.anchorMin = collectionRect.anchorMax = Vector2.zero;
            collectionRect.pivot = Vector2.zero;
            collectionRect.sizeDelta = new Vector2(146, 36);
            collectionRect.anchoredPosition = new Vector2(10, 125);
            // The reveal is the key moment of a turn: nearly twice the old 76 x 106 size.
            LayoutReveal(ownReveal, -74, height * 0.085f);
            LayoutReveal(otherReveal, 74, height * 0.085f);
            var fishDeckRect = (RectTransform)root.Find("FishDeck");
            fishDeckRect.anchorMin = fishDeckRect.anchorMax = new Vector2(0.24f, 0.51f);
            fishDeckRect.pivot = new Vector2(0.5f, 0.5f);
            fishDeckRect.anchoredPosition = Vector2.zero;
            fishDeckRect.sizeDelta = new Vector2(Mathf.Min(92, width * 0.095f), Mathf.Min(152, height * 0.23f));
            // The dealer cat stands at the lower right, facing the pond. Scale follows the window height.
            var dealerScale = Mathf.Clamp(height / 1080f * 0.62f, 0.34f, 0.7f);
            // The painted dealer is drawn larger and its feet sit at the bottom of the art: smaller scale, lower on the dock.
            var painted = dealerSticker != null;
            dealerHolder.localScale = Vector3.one * dealerScale * (painted ? 0.70f : 1f);
            dealerHolder.anchoredPosition = new Vector2(width * 0.5f - Mathf.Max(150f, width * 0.11f),
                -height * 0.5f + height * (painted ? 0.07f : 0.30f));
        }

        private void CreatePondCards()
        {
            var ripple = Resources.Load<Sprite>("VisualEffects/Kenney/circle_02");
            for (var i = 0; i < pondCards.Length; i++)
            {
                var slot = i;
                // Soft dark patch on the pond floor under each card sells the depth of the water.
                pondShadows[i] = Image("PondFloorShadow" + i, root, ripple, new Color(0.0f, 0.07f, 0.12f, 0.34f));
                pondRipples[i] = Image("PondRipple" + i, root, ripple, new Color(0.72f, 0.97f, 1f, 0.35f));
                var image = Image("PondFishCard" + (i + 1), root, library.fishCards.cardBack, Color.white);
                image.preserveAspect = true;
                image.raycastTarget = true;
                var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.transition = Selectable.Transition.None;
                image.gameObject.AddComponent<CardHover>();
                image.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0.12f, 0.2f, 0.55f);
                // Water covers the lower part of the card so it reads as half-submerged; a pale waterline sits on top.
                var water = Image("Water", image.transform, null, new Color(0.10f, 0.40f, 0.58f, 0.62f));
                water.raycastTarget = false;
                var waterRect = water.rectTransform;
                waterRect.anchorMin = new Vector2(0f, 0f); waterRect.anchorMax = new Vector2(1f, 0.40f);
                waterRect.offsetMin = waterRect.offsetMax = Vector2.zero;
                var line = Image("Waterline", water.transform, null, new Color(0.86f, 0.98f, 1f, 0.75f));
                line.raycastTarget = false;
                var lineRect = line.rectTransform;
                lineRect.anchorMin = new Vector2(0f, 1f); lineRect.anchorMax = new Vector2(1f, 1f);
                lineRect.pivot = new Vector2(0.5f, 0.5f);
                lineRect.offsetMin = new Vector2(-3f, -1.5f); lineRect.offsetMax = new Vector2(3f, 1.5f);
                button.onClick.AddListener(() =>
                {
                    lastPickedSlot = slot;
                    match.PickFish(slot, match.TurnId);
                    sfx?.Play(SfxCue.CardTap, 0.7f);
                });
                pondCards[i] = button;
                button.gameObject.SetActive(false);
                pondShadows[i].gameObject.SetActive(false);
                pondRipples[i].gameObject.SetActive(false);
            }
        }

        // Cards drift like sheets of stiff paper settling under water: a slow figure-eight sway whose
        // tilt follows the sideways motion, a thin flutter as the card turns edge-on, and a cool
        // underwater tint. Picked cards sink and dissolve; replacements rise slowly after a pause.
        private void UpdatePondCards(int mine)
        {
            var picking = match.Phase == RpsPhase.FishPick;
            var now = Time.unscaledTime;
            var reduced = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1;
            wasPicking = picking;
            var signal = match.PondRefillSignal;
            if (signal != shownPondRefillSignal)
            {
                shownPondRefillSignal = signal;
                var refilled = signal & 15;
                if (picking && refilled < pondRefillAt.Length)
                {
                    pondRefillAt[refilled] = now;
                    pondPresence[refilled] = 0;
                    if (pondBurst != null && !reduced)
                        pondBurst.Trigger(new Color(0.94f, 0.99f, 1f), pondCurrent[refilled], 70f, 0.8f);
                }
            }
            var canPick = picking && match.PondPicker == mine;
            var width = Mathf.Min(66, canvas.rect.width * 0.056f, canvas.rect.height * 0.098f);
            var height = width * 1.4f;
            for (var i = 0; i < pondCards.Length; i++)
            {
                var card = pondCards[i];
                // Outside the pick the whole pond floats; during it, taken cards leave until refilled.
                var available = !picking || (match.PondAvailableMask & (1 << i)) != 0;
                var rising = available && now >= pondRefillAt[i];
                // Slow rise (~1.2 s) but a quicker sink (~0.5 s) once a card is taken.
                pondPresence[i] = rising ? Mathf.MoveTowards(pondPresence[i], 1f, Time.unscaledDeltaTime / 1.2f) :
                    !available ? Mathf.MoveTowards(pondPresence[i], 0f, Time.unscaledDeltaTime / 0.5f) :
                    pondPresence[i];
                var visible = pondPresence[i] > 0.01f;
                card.gameObject.SetActive(visible);
                pondShadows[i].gameObject.SetActive(visible);
                pondRipples[i].gameObject.SetActive(visible);
                if (!visible) continue;
                card.interactable = canPick && available && pondPresence[i] > 0.85f;
                var ease = pondPresence[i] * pondPresence[i] * (3f - 2f * pondPresence[i]);
                var phase = i * 1.37f + (i % 3) * 0.6f;
                var t = now * (reduced ? 0.25f : 1f);
                var driftX = Mathf.Sin(t * 0.37f + phase) * width * 0.12f + Mathf.Sin(t * 0.93f + phase * 2f) * width * 0.07f;
                var driftY = Mathf.Sin(t * 0.53f + phase * 1.7f) * width * 0.10f + Mathf.Sin(t * 1.31f + phase) * width * 0.05f;
                var velocityX = Mathf.Cos(t * 0.37f + phase) * 0.37f * width * 0.12f;
                var bunch = pondBunchCentre[i];
                var offset = pondBunchOffset[i];
                var home = new Vector2(bunch.x * canvas.rect.width + offset.x * width * 1.05f,
                    bunch.y * canvas.rect.height + offset.y * height * 0.78f);
                // Taken cards sink further; arriving cards rise from deep water.
                var depthOffset = -(1f - ease) * (available ? 74f : 46f);
                var position = home + new Vector2(driftX, driftY + depthOffset);
                pondCurrent[i] = position;
                var hover = card.GetComponent<CardHover>().Hovered && card.interactable;
                var lift = hover ? 8f : 0f;
                // Paper tilt: leans into its sideways drift, plus a slow pendulum.
                var tilt = Mathf.Sin(t * 0.61f + phase * 1.3f) * 3f - velocityX * 10f + pondTilt[i];
                // Edge-on flutter: width briefly narrows as the sheet turns in the water.
                var flutter = 1f - 0.16f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.8f + phase)), 6f);
                var scale = (0.62f + 0.38f * ease) * (hover ? 1.12f : 1f);
                var rect = (RectTransform)card.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(width * scale * flutter, height * scale);
                rect.anchoredPosition = position + new Vector2(0, lift);
                rect.localRotation = Quaternion.Euler(0, 0, tilt);
                var tint = hover ? new Color(1f, 1f, 1f) : new Color(0.70f, 0.90f, 0.97f);
                card.GetComponent<Image>().color = new Color(tint.r, tint.g, tint.b, ease * 0.94f);
                var waterImage = card.transform.Find("Water").GetComponent<Image>();
                waterImage.color = new Color(0.10f, 0.40f, 0.58f, 0.62f * ease);
                waterImage.transform.Find("Waterline").GetComponent<Image>().color = new Color(0.86f, 0.98f, 1f, 0.75f * ease);
                var shadowRect = pondShadows[i].rectTransform;
                shadowRect.anchorMin = shadowRect.anchorMax = new Vector2(0.5f, 0.5f);
                shadowRect.anchoredPosition = position + new Vector2(width * 0.30f, -height * 0.42f);
                shadowRect.sizeDelta = new Vector2(width * 1.5f * scale, width * 0.7f * scale);
                pondShadows[i].color = new Color(0f, 0.07f, 0.12f, 0.30f * ease);
                var rippleRect = pondRipples[i].rectTransform;
                rippleRect.anchorMin = rippleRect.anchorMax = new Vector2(0.5f, 0.5f);
                var pulse = 1f + 0.06f * Mathf.Sin(t * 1.6f + phase);
                rippleRect.anchoredPosition = position + new Vector2(0, -height * 0.30f);
                rippleRect.sizeDelta = new Vector2(width * 1.9f * pulse * scale, width * 0.62f * pulse * scale);
                pondRipples[i].color = new Color(0.76f, 0.97f, 1f, 0.26f * ease * (0.8f + 0.2f * Mathf.Sin(t * 1.1f + phase)));
            }
        }

        private static void PositionCorner(RectTransform rect, float x, float y,
            float offsetX, float offsetY, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(x, y);
            rect.pivot = new Vector2(x, y);
            rect.anchoredPosition = new Vector2(offsetX, offsetY);
            rect.sizeDelta = new Vector2(width, height);
        }

        private Button disconnectButton;

        // Bot match: a small muted "Leave match" instead of a red Disconnect. The object name stays
        // DisconnectButton because probes and tests find it by name.
        private void ApplyLeaveStyle(bool botMatch)
        {
            if (disconnectButton == null) return;
            var rect = (RectTransform)disconnectButton.transform;
            rect.sizeDelta = botMatch ? new Vector2(116, 32) : new Vector2(146, 42);
            var image = disconnectButton.GetComponent<Image>();
            if (botMatch) { image.sprite = DockUiStyle.ButtonSprite; image.color = new Color(1f, 1f, 1f, 0.8f); }
            foreach (var label in disconnectButton.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                label.text = botMatch ? "Leave match" : "Disconnect";
                label.resizeTextForBestFit = true; label.resizeTextMaxSize = botMatch ? 16 : 20; label.resizeTextMinSize = 10;
            }
        }

        private Image CreatePortrait(string name, RectTransform panel)
        {
            // The head sits behind the ring, which has an open centre, so no mask is needed.
            var frame = Image(name + "Frame", panel, null, Color.clear);
            var frameRect = (RectTransform)frame.transform;
            frameRect.anchorMin = new Vector2(0, 0.5f);
            frameRect.anchorMax = new Vector2(0, 0.5f);
            frameRect.pivot = new Vector2(0, 0.5f);
            frameRect.anchoredPosition = new Vector2(-30, 0);
            frameRect.sizeDelta = new Vector2(86, 86);
            // Pastel disc behind the head, like the approved status bar sample (green for you, pink for the rival).
            var disc = Image(name + "Disc", frameRect, Disc(),
                name.StartsWith("Player") ? new Color(0.72f, 0.86f, 0.76f) : new Color(0.90f, 0.70f, 0.68f));
            disc.raycastTarget = false;
            disc.rectTransform.anchorMin = Vector2.zero; disc.rectTransform.anchorMax = Vector2.one;
            disc.rectTransform.offsetMin = new Vector2(5, 5); disc.rectTransform.offsetMax = new Vector2(-5, -5);
            // The R4 frame has an open centre, so the head sits behind the ring and needs no mask.
            var portrait = Image(name, frameRect, null, Color.white);
            portrait.preserveAspect = true;
            var rect = (RectTransform)portrait.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(11, 11);
            rect.offsetMax = new Vector2(-11, -11);
            var ring = Image(name + "Ring", frameRect, DockUiStyle.PortraitSprite, Color.white);
            ring.rectTransform.anchorMin = Vector2.zero;
            ring.rectTransform.anchorMax = Vector2.one;
            ring.rectTransform.offsetMin = ring.rectTransform.offsetMax = Vector2.zero;
            return portrait;
        }

        private Sprite CatHead(int player)
        {
            var prefab = player == 1 ? library.slapRound.fisherCat1 : library.slapRound.fisherCat2;
            if (prefab == null) return null;
            foreach (var image in prefab.GetComponentsInChildren<Image>(true))
                if (image.name == "HeadPivot") return image.sprite;
            return null;
        }

        private void CreateMeters()
        {
            meterPanel = Rect("SlapWeightMeters", root);
            var panel = meterPanel.gameObject.AddComponent<Image>();
            DockUiStyle.Threshold(panel);
            panel.raycastTarget = false;
            var title = Label("Threshold", meterPanel, 15, TextAnchor.MiddleCenter);
            title.text = "FISH CARDS";
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0, 0.72f);
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
            // Art Bible: muted brass and teal fills, so the action button stays the only bright accent.
            CreateMeter("Player", 0.29f, new Color(0.91f, 0.64f, 0.23f),
                out playerMeterFill, out playerMeterText, out playerMeterFrame);
            CreateMeter("Opponent", 0.71f, new Color(0.24f, 0.60f, 0.56f),
                out opponentMeterFill, out opponentMeterText, out opponentMeterFrame);
        }

        private void CreateMeter(string name, float x, Color color,
            out RectTransform fill, out UnityEngine.UI.Text value, out UnityEngine.UI.Image frame)
        {
            var track = Image(name + "Track", meterPanel, null, new Color(0.20f, 0.15f, 0.18f));
            track.gameObject.SetActive(false); // the old kg gauges are gone; the panel shows how many fish cards each side holds
            var trackRect = (RectTransform)track.transform;
            trackRect.anchorMin = new Vector2(x - 0.16f, 0.19f);
            // Leave room above the gauge so the YOU / RIVAL captions are not covered.
            trackRect.anchorMax = new Vector2(x + 0.16f, 0.77f);
            trackRect.offsetMin = trackRect.offsetMax = Vector2.zero;
            // Same look as the corner gauges: dark walnut track, thick ink outline, bright fill.
            var trackOutline = track.gameObject.AddComponent<UnityEngine.UI.Outline>();
            trackOutline.effectColor = new Color(0.105f, 0.07f, 0.15f); trackOutline.effectDistance = new Vector2(2, -2);
            frame = track;
            var inner = Rect(name + "WaterWell", trackRect);
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = inner.offsetMax = Vector2.zero;
            var image = Image(name + "Fill", inner, null, color);
            fill = (RectTransform)image.transform;
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(1, 0);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            value = Label(name + "Weight", meterPanel, 30, TextAnchor.MiddleCenter);
            var valueRect = (RectTransform)value.transform;
            valueRect.anchorMin = new Vector2(x - 0.24f, 0.08f);
            valueRect.anchorMax = new Vector2(x + 0.24f, 0.50f);
            valueRect.offsetMin = valueRect.offsetMax = Vector2.zero;
            value.text = "0";
            var caption = Label(name + "Caption", meterPanel, 14, TextAnchor.MiddleCenter);
            caption.text = name == "Player" ? "YOU" : "RIVAL";
            var captionRect = (RectTransform)caption.transform;
            captionRect.anchorMin = new Vector2(x - 0.21f, 0.50f);
            captionRect.anchorMax = new Vector2(x + 0.21f, 0.70f);
            captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
        }

        private void UpdateMeters(int playerCards, int opponentCards)
        {
            playerMeterText.text = playerCards.ToString();
            opponentMeterText.text = opponentCards.ToString();
        }

        private void CreateFishScroll()
        {
            ownFishViewport = Rect("PlayerFishViewport", root);
            var maskImage = ownFishViewport.gameObject.AddComponent<Image>();
            maskImage.color = Color.white;
            maskImage.raycastTarget = true;
            ownFishViewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            ownFishScroll = ownFishViewport.gameObject.AddComponent<ScrollRect>();
            ownFishScroll.horizontal = true;
            ownFishScroll.vertical = false;
            ownFishScroll.scrollSensitivity = 28;
            ownFishScroll.movementType = ScrollRect.MovementType.Clamped;
            ownFishContent = Rect("Content", ownFishViewport);
            ownFishContent.anchorMin = new Vector2(0, 0);
            ownFishContent.anchorMax = new Vector2(0, 1);
            ownFishContent.pivot = new Vector2(0, 0.5f);
            ownFishContent.anchoredPosition = Vector2.zero;
            ownFishScroll.viewport = ownFishViewport;
            ownFishScroll.content = ownFishContent;
        }

        private RpsCardVisual MakeReveal(string name)
        {
            var image = Image(name, root, null, Color.white);
            image.preserveAspect = true;
            var visual = image.gameObject.AddComponent<RpsCardVisual>();
            visual.gameObject.SetActive(false);
            return visual;
        }

        private static void LayoutReveal(RpsCardVisual visual, float x, float y)
        {
            var rect = (RectTransform)visual.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            // Slightly smaller so the pair clears the phase banner above and the hand below.
            rect.sizeDelta = new Vector2(108, 151);
            rect.anchoredPosition = new Vector2(x, y);
        }

        // Cream name tab: the opponent's hangs below the top-right bar, yours sits above the bottom-left bar.
        private void CreateNameTab(RectTransform panel, TextMeshProUGUI label, bool below)
        {
            var tab = Image("NameTab", panel, null, Color.white);
            DockUiStyle.Notice(tab);
            tab.raycastTarget = false;
            var rect = tab.rectTransform;
            // Straddles the top edge of the bar, right of centre, as in the approved sample.
            rect.anchorMin = rect.anchorMax = new Vector2(0.64f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(112, 30);
            var text = (RectTransform)label.transform;
            text.SetParent(rect, false);
            text.anchorMin = Vector2.zero; text.anchorMax = Vector2.one;
            text.offsetMin = new Vector2(6, 1); text.offsetMax = new Vector2(-6, -1);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10; label.fontSizeMax = 20;
            label.color = new Color(0.11f, 0.07f, 0.15f);
            label.raycastTarget = false;
        }

        private void CreateHudStats(RectTransform panel, float left, out TextMeshProUGUI wins, out TextMeshProUGUI fish, out RectTransform fill)
        {
            var theme = DockUiStyle.Theme;
            var ink = new Color(0.105f, 0.07f, 0.15f);
            // Wins coin, top right; the hearts fill the same row on the left.
            var coin = Image("WinsCoin", panel, Disc(), new Color(0.93f, 0.76f, 0.33f));
            coin.raycastTarget = false;
            var coinRect = coin.rectTransform;
            coinRect.anchorMin = coinRect.anchorMax = new Vector2(1, 1);
            coinRect.pivot = new Vector2(0.5f, 0.5f);
            coinRect.anchoredPosition = new Vector2(-30, -34);
            coinRect.sizeDelta = new Vector2(34, 34);
            var coinOutline = coin.gameObject.AddComponent<Outline>();
            coinOutline.effectColor = ink; coinOutline.effectDistance = new Vector2(2, -2);
            wins = StatText(coinRect, "WinsText", 0f, 1f);
            wins.alignment = TextAlignmentOptions.Center;
            wins.color = ink;
            wins.fontSizeMax = 22;
            // Weight gauge along the bottom: dark track, amber fill, fish icon at the left, text centred.
            var track = Image("WeightTrack", panel, null, new Color(0.20f, 0.15f, 0.18f));
            track.raycastTarget = false;
            var trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0, 0); trackRect.anchorMax = new Vector2(1, 0);
            trackRect.pivot = new Vector2(0.5f, 0);
            trackRect.offsetMin = new Vector2(left, 12); trackRect.offsetMax = new Vector2(-16, 42);
            var trackOutline = track.gameObject.AddComponent<Outline>();
            trackOutline.effectColor = ink; trackOutline.effectDistance = new Vector2(2, -2);
            var fillImage = Image("WeightFill", track.transform, null, new Color(0.91f, 0.64f, 0.23f));
            fillImage.raycastTarget = false;
            fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var icon = Image("FishIcon", trackRect, theme.iconFish, Color.white);
            icon.preserveAspect = true; icon.raycastTarget = false;
            icon.rectTransform.anchorMin = new Vector2(0, 0); icon.rectTransform.anchorMax = new Vector2(0, 1);
            icon.rectTransform.pivot = new Vector2(0, 0.5f);
            icon.rectTransform.offsetMin = new Vector2(6, 3); icon.rectTransform.offsetMax = new Vector2(34, -3);
            fish = StatText(trackRect, "FishText", 0.12f, 1f);
            fish.alignment = TextAlignmentOptions.Center;
        }

        private static void SetGauge(RectTransform fill, int kg, int threshold)
        {
            if (fill == null) return;
            fill.anchorMax = new Vector2(Mathf.Clamp01(threshold <= 0 ? 0f : (float)kg / threshold), 1f);
        }

        private Image StatIcon(RectTransform row, string name, Sprite sprite, float x0, float x1)
        {
            var icon = Image(name, row, sprite, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = new Vector2(x0, 0);
            icon.rectTransform.anchorMax = new Vector2(x1, 1);
            icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
            return icon;
        }

        private static TextMeshProUGUI StatText(RectTransform row, string name, float x0, float x1)
        {
            var text = HudLabel(name, row);
            var rect = (RectTransform)text.transform;
            rect.anchorMin = new Vector2(x0, 0);
            rect.anchorMax = new Vector2(x1, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return text;
        }

        private static TextMeshProUGUI HudLabel(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            node.transform.SetParent(parent, false);
            var text = node.GetComponent<TextMeshProUGUI>();
            text.fontSize = 21;
            text.fontSizeMin = 16;
            text.fontSizeMax = 21;
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true;
            text.enableWordWrapping = false;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private void MakeDeck(string name, string label, Sprite sprite, bool right)
        {
            var deck = Rect(name, root);
            var view = deck.gameObject.AddComponent<PhysicalDeckView>();
            view.Initialize(sprite, label);
            fishDeck = view;
        }

        private static void ResizeCards(List<UnityEngine.UI.Image> list, int count, string prefix,
            RectTransform parent)
        {
            while (list.Count < count)
            {
                var card = Image(prefix + (list.Count + 1), parent, null, Color.white);
                card.preserveAspect = true;
                var label = Label("Label", card.transform, 12, TextAnchor.LowerCenter);
                var labelRect = (RectTransform)label.transform;
                labelRect.anchorMin = new Vector2(0, 0);
                labelRect.anchorMax = new Vector2(1, 0);
                labelRect.pivot = new Vector2(0.5f, 0);
                labelRect.sizeDelta = new Vector2(0, 25);
                label.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
                if (prefix == "OwnedFish")
                {
                    card.raycastTarget = true;
                    card.gameObject.AddComponent<CardHover>();
                    label.gameObject.SetActive(false);
                    MakeFishCaption(card.transform, "FishName", 0.84f, 0.98f, 10);
                    MakeFishCaption(card.transform, "FishAbility", 0.03f, 0.20f, 10);
                }
                list.Add(card);
            }
            while (list.Count > count)
            {
                var last = list.Count - 1;
                Destroy(list[last].gameObject);
                list.RemoveAt(last);
            }
        }

        private static void MakeFishCaption(Transform card, string name, float bottom, float top, int fontSize)
        {
            // No backing box: the caption is outlined text sitting directly on the card art.
            var band = Image(name + "Band", card, null, Color.clear);
            band.raycastTarget = false;
            var bandRect = (RectTransform)band.transform;
            bandRect.anchorMin = new Vector2(0.02f, bottom);
            bandRect.anchorMax = new Vector2(0.98f, top);
            bandRect.offsetMin = bandRect.offsetMax = Vector2.zero;
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(band.transform, false);
            var rect = (RectTransform)label.transform;
            Stretch(rect, 2, 1);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.fontSizeMin = 5;
            text.fontSizeMax = fontSize;
            text.enableAutoSizing = true;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.97f, 0.86f);
            text.raycastTarget = false;
            text.outlineWidth = 0.32f;
            text.outlineColor = new Color(0.02f, 0.05f, 0.09f, 0.96f);
        }

        private void MoveAction(Transform source, string name)
        {
            var button = ChildButton(source, name);
            if (name == "BoostButton") button.onClick.AddListener(() => sfx?.Play(SfxCue.Confirm, 0.6f));
            if (name == "DebuffButton") button.onClick.AddListener(() => sfx?.Play(SfxCue.Back, 0.6f));
            button.transform.SetParent(actionBar, false);
            var element = button.GetComponent<UnityEngine.UI.LayoutElement>();
            if (element == null) element = button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            element.preferredHeight = 46;
            element.minWidth = 92;
            DockUiStyle.Button(button, name == "DebuffButton" ?
                new Color(0.72f, 0.37f, 0.29f) : new Color(0.17f, 0.73f, 0.72f));
            var caption = button.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (caption != null)
            {
                caption.fontSize = 18;
                caption.resizeTextForBestFit = false;
                DockUiStyle.Typography(caption);
            }
        }

        private static UnityEngine.UI.Button ChildButton(Transform parent, string name)
        {
            foreach (var button in parent.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                if (button.name == name) return button;
            throw new InvalidOperationException("Missing gameplay button: " + name);
        }

        private static UnityEngine.UI.Text ChildText(Transform parent, string name)
        {
            foreach (var label in parent.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                if (label.name == name) return label;
            throw new InvalidOperationException("Missing gameplay text: " + name);
        }

        private static string PhaseStatus(RpsPhase phase)
        {
            switch (phase)
            {
                case RpsPhase.WaitingForPlayers: return "WAITING FOR PLAYER";
                case RpsPhase.RPSSelection: return "CHOOSE AN RPS CARD";
                case RpsPhase.RPSResolution: return "REVEALING CARDS";
                case RpsPhase.RPSResult: return "RPS RESULT";
                case RpsPhase.BuffDecision: return "CHOOSE BOOST OR DEBUFF";
                case RpsPhase.FishPick: return "PICK A FISH CARD";
                case RpsPhase.FishDraw: return "DRAWING FISH";
                case RpsPhase.FishResolution: return "FISH RESULT";
                case RpsPhase.WeightUpdate: return "FISH WEIGHT UPDATED";
                case RpsPhase.ThresholdCheck: return "CHECKING SLAP WEIGHT";
                case RpsPhase.SlapPatternSelection: return "CHOOSE SLAP DIRECTIONS";
                case RpsPhase.SlapResult: return "SLAP RESULT";
                case RpsPhase.RoundComplete: return "ROUND COMPLETE";
                case RpsPhase.MatchComplete: return "MATCH COMPLETE";
                default: return phase.ToString().ToUpperInvariant();
            }
        }

        private string BoardEvent()
        {
            if (Time.unscaledTime < captionUntil) return captionText;
            if (match.Phase == RpsPhase.RPSResult && match.Result.Resolved)
            {
                // Announce the winner only once both cards have flipped over.
                if (!flipStarted || ownReveal.State != RpsCardVisual.CardState.Face) return string.Empty;
                var result = match.Result;
                var mine = NetworkManager.Singleton.IsHost ? 1 : 2;
                return result.Winner == 0 ? "DRAW" : result.Winner == mine ? "YOU WIN" : "RIVAL WINS";
            }
            if (match.Phase == RpsPhase.FishResolution &&
                match.FishPublic.PendingPufferOwner != 0) return "Choose who receives the Pufferfish";
            if (match.Phase == RpsPhase.FishDraw || match.Phase == RpsPhase.FishResolution ||
                match.Phase == RpsPhase.WeightUpdate)
                return string.Empty;
            return string.Empty;
        }

        private static void MuteLegacyPanel(Transform panel)
        {
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }

        private static UnityEngine.UI.Image Image(string name, Transform parent, Sprite sprite, Color color)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            node.transform.SetParent(parent, false);
            var image = node.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static UnityEngine.UI.Text Label(string name, Transform parent, int size, TextAnchor alignment)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text));
            node.transform.SetParent(parent, false);
            var label = node.GetComponent<UnityEngine.UI.Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.color = Color.white;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        private static void Stretch(RectTransform rect, float horizontal = 0, float vertical = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
        }

        private static void Edge(RectTransform rect, bool top, float height)
        {
            rect.anchorMin = new Vector2(0, top ? 1 : 0);
            rect.anchorMax = new Vector2(1, top ? 1 : 0);
            rect.pivot = new Vector2(0.5f, top ? 1 : 0);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0, height);
        }

        private static void HudText(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(76, 30);
            rect.offsetMax = new Vector2(-18, -10);
        }
    }

    public sealed class RpsCardVisual : MonoBehaviour
    {
        public enum CardState { Face, Back, Flipping }

        private Image face;
        private Image materialBand;
        private Image metalFrame;
        private Image glint;
        private Image symbolBand;
        private Image pawHalo, pawArt;
        private bool builtFace;
        private readonly Image[] motes = new Image[3];
        private RpsMaterial material;
        private TextMeshProUGUI materialLabel;
        private TextMeshProUGUI symbolCue;
        private TextMeshProUGUI modifierCue;
        private Outline outline;
        private RpsSymbol symbol;
        private Color accent;
        private bool emphasized;
        private bool reveal;
        private bool winnerGlow;
        // Face-down presentation and the poker-style flip.
        private CardState state = CardState.Face;
        private Sprite backSprite, faceSprite;
        private float flipStart;
        private bool flipSwapped;
        private const float FlipSeconds = 0.46f;

        public TextMeshProUGUI MaterialLabel => materialLabel;
        public Color AccentColor => accent;
        public CardState State => state;
        public bool FlipFinished => state == CardState.Face && flipStart > 0 &&
            Time.unscaledTime - flipStart >= FlipSeconds;

        private void Awake()
        {
            face = GetComponent<Image>();
            face.preserveAspect = true;
            var rim = new GameObject("MetalCardFrame", typeof(RectTransform), typeof(Image));
            rim.transform.SetParent(transform, false);
            metalFrame = rim.GetComponent<Image>();
            DockUiStyle.Slice(metalFrame, DockUiStyle.Theme.metalCardFrame, 12f);
            metalFrame.raycastTarget = false;
            var rimRect = metalFrame.rectTransform;
            rimRect.anchorMin = Vector2.zero; rimRect.anchorMax = Vector2.one;
            rimRect.offsetMin = new Vector2(-6,-6); rimRect.offsetMax = new Vector2(6,6);
            var theme = DockUiStyle.Theme;
            builtFace = theme != null && theme.rpsCardFace != null && theme.pawRock != null &&
                theme.pawPaper != null && theme.pawScissors != null;
            if (builtFace)
            {
                // Art well of rps_card_face: between the top tier band and the bottom text band.
                pawHalo = MakeWellImage("PawHalo");
                pawArt = MakeWellImage("PawArt");
            }
            outline = GetComponent<Outline>();
            if (outline == null) outline = gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3, 3);
            outline.useGraphicAlpha = false;
            // The old solid text containers are gone: the bands stay in the hierarchy (tests and
            // tooling look them up) but are never drawn. Text is outlined directly on the artwork.
            var band = new GameObject("MaterialBand", typeof(RectTransform), typeof(Image));
            band.transform.SetParent(transform, false);
            materialBand = band.GetComponent<Image>();
            materialBand.raycastTarget = false;
            materialBand.color = Color.clear;
            var bandRect = (RectTransform)band.transform;
            bandRect.anchorMin = new Vector2(0.03f, 0.81f);
            bandRect.anchorMax = new Vector2(0.97f, 0.97f);
            bandRect.offsetMin = bandRect.offsetMax = Vector2.zero;
            materialLabel = MakeText("MaterialLabel", band.transform, 15);
            materialLabel.fontSizeMin = 10;
            Fill((RectTransform)materialLabel.transform);
            var symbolNode = new GameObject("SymbolBand", typeof(RectTransform), typeof(Image));
            symbolNode.transform.SetParent(transform, false);
            symbolBand = symbolNode.GetComponent<Image>();
            symbolBand.raycastTarget = false;
            symbolBand.color = Color.clear;
            var symbolRect = (RectTransform)symbolNode.transform;
            symbolRect.anchorMin = builtFace ? new Vector2(0.06f, 0.05f) : new Vector2(0.02f, 0.02f);
            symbolRect.anchorMax = builtFace ? new Vector2(0.94f, 0.225f) : new Vector2(0.98f, 0.30f);
            symbolRect.offsetMin = symbolRect.offsetMax = Vector2.zero;
            symbolCue = MakeText("SymbolCue", symbolNode.transform, 15);
            symbolCue.fontSizeMin = 9;
            var cueRect = (RectTransform)symbolCue.transform;
            cueRect.anchorMin = new Vector2(0, builtFace ? 0.47f : 0.40f);
            cueRect.anchorMax = Vector2.one;
            cueRect.offsetMin = cueRect.offsetMax = Vector2.zero;
            modifierCue = MakeText("ModifierCue", symbolNode.transform, 12);
            modifierCue.fontSizeMin = 8;
            var modifierRect = (RectTransform)modifierCue.transform;
            modifierRect.anchorMin = Vector2.zero;
            modifierRect.anchorMax = new Vector2(1, builtFace ? 0.50f : 0.42f);
            modifierRect.offsetMin = modifierRect.offsetMax = Vector2.zero;
            // The new card face has room for a larger weight line (was 12 pt max, too small to read).
            if (builtFace) { modifierCue.fontSize = 17; modifierCue.fontSizeMax = 17; modifierCue.fontSizeMin = 10; symbolCue.fontSizeMax = 17; }
            var effectNode = new GameObject("SymbolEffect", typeof(RectTransform), typeof(Image));
            effectNode.transform.SetParent(transform, false);
            glint = effectNode.GetComponent<Image>();
            glint.raycastTarget = false;
            var effectRect = (RectTransform)effectNode.transform;
            effectRect.anchorMin = effectRect.anchorMax = new Vector2(0.5f, 0.58f);
            effectRect.sizeDelta = new Vector2(40, 5);
            for (var i = 0; i < motes.Length; i++)
            {
                var mote = new GameObject("MaterialMote" + i, typeof(RectTransform), typeof(Image));
                mote.transform.SetParent(transform, false);
                motes[i] = mote.GetComponent<Image>();
                motes[i].raycastTarget = false;
                var moteRect = (RectTransform)mote.transform;
                moteRect.anchorMin = moteRect.anchorMax = new Vector2(0.5f, 0.5f);
                moteRect.sizeDelta = new Vector2(4, 4);
            }
        }

        private Image MakeWellImage(string name)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(transform, false);
            var image = node.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.18f, 0.25f);
            rect.anchorMax = new Vector2(0.82f, 0.81f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return image;
        }

        private static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI MakeText(string name, Transform parent, float size)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            node.transform.SetParent(parent, false);
            var text = node.GetComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.fontSizeMin = 7;
            text.fontSizeMax = size;
            text.enableAutoSizing = true;
            text.font = DockUiStyle.Theme.displayFontTmp;
            text.fontStyle = FontStyles.Normal;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            // Dark edge keeps text readable straight on the card art without any backing box.
            text.outlineWidth = 0.30f;
            text.outlineColor = new Color(0.02f, 0.05f, 0.09f, 0.95f);
            return text;
        }

        // Face-down card in the centre of the pond, waiting for the simultaneous reveal.
        public void SetBack(Sprite back)
        {
            backSprite = back;
            state = CardState.Back;
            flipStart = 0;
            reveal = emphasized = false;
            ApplyBack();
        }

        public void Prepare(RpsCard card, Sprite art, bool winner)
        {
            symbol = card.Symbol;
            material = card.Material;
            faceSprite = art;
            winnerGlow = winner;
            accent = AccentFor(material);
        }

        public void BeginFlip()
        {
            if (state != CardState.Back) return;
            state = CardState.Flipping;
            flipStart = Time.unscaledTime;
            flipSwapped = false;
        }

        // Updates the face-up presentation, e.g. the winner highlight, once the flip has ended.
        public void RefreshFace(bool winner)
        {
            winnerGlow = winner;
            if (state == CardState.Face) ApplyFace(false, false, false, true);
        }

        private static Color AccentFor(RpsMaterial value) =>
            value == RpsMaterial.Gold ? new Color(1f, 0.70f, 0.20f) :
            value == RpsMaterial.Iron ? new Color(0.68f, 0.82f, 0.89f) :
            new Color(0.84f, 0.43f, 0.24f);

        private void ApplyBack()
        {
            face.sprite = backSprite;
            face.color = backSprite == null ? new Color(0.12f, 0.30f, 0.35f) : Color.white;
            metalFrame.enabled = false;
            outline.enabled = false;
            materialLabel.enabled = symbolCue.enabled = modifierCue.enabled = false;
            glint.enabled = false;
            foreach (var mote in motes) mote.enabled = false;
            if (pawHalo != null) pawHalo.enabled = pawArt.enabled = false;
            var fallback = transform.Find("FallbackSymbol");
            if (fallback != null) fallback.gameObject.SetActive(false);
        }

        public void Show(RpsCard card, Sprite baseFace, bool selected, bool hover, bool locked,
            bool isReveal)
        {
            symbol = card.Symbol;
            material = card.Material;
            faceSprite = baseFace;
            accent = AccentFor(material);
            state = CardState.Face;
            ApplyFace(selected, hover, locked, isReveal);
        }

        private void ApplyFace(bool selected, bool hover, bool locked, bool isReveal)
        {
            reveal = isReveal;
            emphasized = selected || hover || locked || reveal;
            metalFrame.enabled = true;
            metalFrame.color = accent;
            glint.enabled = true;
            foreach (var mote in motes) mote.enabled = true;
            materialLabel.enabled = symbolCue.enabled = modifierCue.enabled = true;
            var theme = DockUiStyle.Theme;
            var built = builtFace && faceSprite != null;
            face.sprite = built ? theme.rpsCardFace : faceSprite;
            face.color = faceSprite == null ? new Color(0.14f, 0.26f, 0.34f) : Color.white;
            if (pawHalo != null)
            {
                pawHalo.enabled = pawArt.enabled = built;
                if (built)
                {
                    pawHalo.sprite = theme.pawHalo;
                    pawHalo.color = new Color(accent.r, accent.g, accent.b, 0.55f);
                    pawArt.sprite = symbol == RpsSymbol.Rock ? theme.pawRock :
                        symbol == RpsSymbol.Paper ? theme.pawPaper : theme.pawScissors;
                }
            }
            materialLabel.text = material.ToString().ToUpperInvariant();
            // Dark accent tones: the pale tints failed contrast on the white card face.
            materialLabel.color = built ? Color.Lerp(accent, Color.white, 0.25f) : Color.Lerp(accent, Color.black, 0.6f);
            symbolCue.text = symbol.ToString().ToUpperInvariant();
            symbolCue.color = Color.white;
            modifierCue.text = "+" + RpsRules.Modifier(material) + " KG";
            modifierCue.color = built ? Color.Lerp(accent, Color.white, 0.45f) : Color.Lerp(accent, Color.black, 0.6f);
            outline.enabled = true;
            outline.effectColor = selected || locked || (reveal && winnerGlow) ? accent :
                new Color(accent.r, accent.g, accent.b, hover || reveal ? 0.85f : 0.52f);
            if (built)
            {
                // The painted face already carries its own gold border with rounded corners. The extra rim
                // (a rectangle larger than the art, drawn dotted) and the rectangular outline copies (which
                // tint the whole quad, corners included) made a second, mismatched border, so they are off.
                // Selection reads through brightness and the paw halo instead.
                metalFrame.enabled = false;
                outline.enabled = false;
                var lit = selected || locked || hover || reveal;
                face.color = lit ? Color.white : new Color(0.86f, 0.86f, 0.9f);
                if (pawHalo != null)
                    pawHalo.color = new Color(accent.r, accent.g, accent.b, lit ? 0.9f : 0.5f);
            }
            var fallback = transform.Find("FallbackSymbol");
            if (fallback != null)
            {
                fallback.gameObject.SetActive(faceSprite == null);
                fallback.GetComponent<Text>().text = symbol.ToString().ToUpperInvariant();
            }
            glint.color = new Color(accent.r, accent.g, accent.b, 0);
        }

        private void Update()
        {
            if (face == null) return;
            var time = Time.unscaledTime;
            if (state == CardState.Back)
            {
                // A gentle idle sway, like a card resting on water.
                transform.localScale = Vector3.one;
                transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 1.7f + GetInstanceID()) * 1.2f);
                return;
            }
            if (state == CardState.Flipping)
            {
                var t = Mathf.Clamp01((time - flipStart) / FlipSeconds);
                var width = Mathf.Abs(Mathf.Cos(t * Mathf.PI));
                if (!flipSwapped && t >= 0.5f)
                {
                    flipSwapped = true;
                    state = CardState.Face;
                    ApplyFace(false, false, false, true);
                    state = CardState.Flipping;
                }
                transform.localScale = new Vector3(Mathf.Max(0.04f, width), 1 + 0.10f * Mathf.Sin(t * Mathf.PI), 1);
                transform.localRotation = Quaternion.identity;
                if (t >= 1f)
                {
                    state = CardState.Face;
                    transform.localScale = Vector3.one;
                }
                return;
            }
            var strength = reveal ? 0.38f : emphasized ? 0.26f : 0.07f;
            var effectRect = (RectTransform)glint.transform;
            if (material == RpsMaterial.Gold)
            {
                effectRect.sizeDelta = new Vector2(4, 42);
                effectRect.anchoredPosition = new Vector2(Mathf.Sin(time * 2.1f) * 22, 6);
                effectRect.localRotation = Quaternion.Euler(0, 0, -20);
            }
            else if (material == RpsMaterial.Iron)
            {
                effectRect.sizeDelta = new Vector2(38, 3);
                effectRect.anchoredPosition = new Vector2(Mathf.Sin(time * 2.8f) * 17, 10);
                effectRect.localRotation = Quaternion.Euler(0, 0, 14);
            }
            else
            {
                effectRect.sizeDelta = new Vector2(20, 5);
                effectRect.anchoredPosition = new Vector2(Mathf.Sin(time * 1.7f) * 9, -4);
                effectRect.localRotation = Quaternion.Euler(0, 0, -12);
            }
            glint.color = new Color(accent.r, accent.g, accent.b,
                strength * (0.45f + 0.55f * Mathf.Sin(time * 3f)));
            for (var i = 0; i < motes.Length; i++)
            {
                var rect = (RectTransform)motes[i].transform;
                var shift = i * 2.09f;
                var x = (i - 1) * 20f + Mathf.Sin(time *
                    (material == RpsMaterial.Gold ? 1.8f : 2.6f) + shift) * 5f;
                var y = material == RpsMaterial.Gold ?
                    -20f + Mathf.Repeat(time * 12f + i * 23f, 56f) :
                    material == RpsMaterial.Iron ? 8f + Mathf.Sin(time * 3.2f + shift) * 8f :
                    -4f + Mathf.Sin(time * 2.1f + shift) * 12f;
                rect.anchoredPosition = new Vector2(x, y);
                rect.localRotation = Quaternion.Euler(0, 0,
                    material == RpsMaterial.Gold ? 35 : 12);
                rect.sizeDelta = material == RpsMaterial.Iron ?
                    new Vector2(8, 2) : new Vector2(4, 4);
                motes[i].color = new Color(accent.r, accent.g, accent.b,
                    strength * (0.6f + 0.4f * Mathf.Sin(time * 3.4f + shift)));
            }
            transform.localScale = Vector3.one *
                (1 + (reveal ? (winnerGlow ? 0.045f : 0.012f) : emphasized ? 0.014f : 0f) * Mathf.Sin(time * 3.1f));
        }
    }
    public sealed class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool Hovered { get; private set; }
        public void OnPointerEnter(PointerEventData eventData) => Hovered = true;
        public void OnPointerExit(PointerEventData eventData) => Hovered = false;
        private void OnDisable() => Hovered = false;
    }
}
