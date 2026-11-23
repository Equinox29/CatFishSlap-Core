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
        private UnityEngine.UI.Text phaseLabel;
        private UnityEngine.UI.Text eventLabel;
        private UnityEngine.UI.Image phaseBackdrop, eventBackdrop;
        private UnityEngine.UI.Text fishDecision;
        private UnityEngine.UI.Text lastDraw;
        private UnityEngine.UI.Button[] hand;
        private readonly UnityEngine.UI.Button[] pondCards = new UnityEngine.UI.Button[8];
        private readonly Image[] pondRipples = new Image[8];
        private readonly float[] pondRefillAt = new float[8];
        private int shownPondRefillSignal;
        private readonly Vector2[] pondPositions =
        {
            new Vector2(-0.27f, 0.11f), new Vector2(-0.11f, 0.025f),
            new Vector2(0.12f, 0.12f), new Vector2(0.29f, 0.045f),
            new Vector2(-0.23f, 0.015f), new Vector2(0.02f, 0.07f),
            new Vector2(0.17f, 0.025f), new Vector2(0.33f, -0.075f)
        };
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
        private PhysicalDeckView fishDeck, rpsDeck;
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
            CreateMeters();
            ownHearts = DockHealthRow.Create(playerHudPanel, new Vector2(78, 5));
            rivalHearts = DockHealthRow.Create(opponentHudPanel, new Vector2(78, 5));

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
            DockUiStyle.Panel(eventBackdrop);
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
            MakeDeck("RpsDeck", "RPS DECK", visuals.rpsCards.cardBack, true);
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
                shownHandTurn = shownRevealTurn = presentedTurnId = -1;
                presentedHand = null;
                shownOwnFishCount = shownOtherFishCount = -1;
                return;
            }
            if (canvas.rect.size != lastSize) Layout();

            var mine = NetworkManager.Singleton.LocalClientId == NetworkManager.ServerClientId ? 1 : 2;
            var other = 3 - mine;
            playerPortrait.sprite = CatHead(mine);
            opponentPortrait.sprite = CatHead(other);
            var fish = match.FishPublic;
            var score = match.MatchPublic;
            var mineHp = mine == 1 ? fish.Player1Hp : fish.Player2Hp;
            var otherHp = other == 1 ? fish.Player1Hp : fish.Player2Hp;
            var mineKg = mine == 1 ? fish.Player1WeightKg : fish.Player2WeightKg;
            var otherKg = other == 1 ? fish.Player1WeightKg : fish.Player2WeightKg;
            UpdateMeters(mineKg, otherKg);
            ownHearts.SetHealth(mineHp); rivalHearts.SetHealth(otherHp);
            UpdatePondCards(mine);
            var mineWins = mine == 1 ? score.Player1Wins : score.Player2Wins;
            var otherWins = other == 1 ? score.Player1Wins : score.Player2Wins;
            var mineInk = mine == 1 ? fish.Player1InkPenaltySeconds : fish.Player2InkPenaltySeconds;
            var otherInk = other == 1 ? fish.Player1InkPenaltySeconds : fish.Player2InkPenaltySeconds;
            var waiting = match.Phase == RpsPhase.WaitingForPlayers;
            var opponentName = session != null && session.IsBotMatch ? "BOT" : "P" + other + " RIVAL";
            upperHud.text = opponentName + "   HP " + (waiting ? match.FishMaxHp : otherHp) +
                "/" + match.FishMaxHp + "\nWINS " + otherWins + "   FISH " + otherKg +
                "/" + match.FishThresholdKg + " kg" +
                (otherInk > 0 ? "\nINK -" + otherInk + "s" : "");
            lowerHud.text = "YOU   HP " + (waiting ? match.FishMaxHp : mineHp) +
                "/" + match.FishMaxHp + "\nWINS " + mineWins + "   FISH " + mineKg +
                "/" + match.FishThresholdKg + " kg" +
                (mineInk > 0 ? "\nINK -" + mineInk + "s" : "");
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
                actionBar.anchoredPosition = new Vector2(0, -canvas.rect.height * 0.12f);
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
                    rpsDeck.PlayShuffle();
                    fishDeck.PlayShuffle();
                    sfx?.Play(SfxCue.Draw, 0.35f);
                }
                else rpsDeck.PlayDraw();
                for (var i = 0; i < hand.Length; i++)
                {
                    if (firstDeal || cards[i].Id != dealtCardIds[i])
                    {
                        var target = hand[i].GetComponent<CanvasGroup>();
                        if (target == null) target = hand[i].gameObject.AddComponent<CanvasGroup>();
                        target.alpha = 0;
                        var arrivingCard = target;
                        cardFlights.Fly(library.rpsCards.cardBack, RpsArt(cards[i]),
                            RootPoint(rpsDeck.transform), RootPoint(hand[i].transform),
                            ((RectTransform)hand[i].transform).sizeDelta,
                            (firstDeal ? 0.15f : 0f) + i * 0.09f,
                            () => { if (arrivingCard != null) arrivingCard.alpha = 1; });
                    }
                    dealtCardIds[i] = cards[i].Id;
                }
            }
            var reveal = match.Result;
            if (match.Phase == RpsPhase.RPSResult && reveal.Resolved &&
                reveal.TurnId != shownRevealTurn)
            {
                cardFlights.CancelAll();
                shownRevealTurn = reveal.TurnId;
                var mineCard = mine == 1 ? reveal.Player1Card : reveal.Player2Card;
                var otherCard = mine == 1 ? reveal.Player2Card : reveal.Player1Card;
                var ownArrival = ownReveal.GetComponent<CanvasGroup>();
                if (ownArrival == null) ownArrival = ownReveal.gameObject.AddComponent<CanvasGroup>();
                var otherArrival = otherReveal.GetComponent<CanvasGroup>();
                if (otherArrival == null) otherArrival = otherReveal.gameObject.AddComponent<CanvasGroup>();
                ownArrival.alpha = otherArrival.alpha = 0;
                cardFlights.Fly(library.rpsCards.cardBack, RpsArt(mineCard),
                    RootPoint(SelectedHandTransform()), RootPoint(ownReveal.transform),
                    new Vector2(76, 106), 0, () => { if (ownArrival != null) ownArrival.alpha = 1; });
                cardFlights.Fly(library.rpsCards.cardBack, RpsArt(otherCard),
                    RootPoint(otherHand.Count > 1 ? otherHand[1].transform : rpsDeck.transform),
                    RootPoint(otherReveal.transform), new Vector2(76, 106), 0.06f,
                    () => { if (otherArrival != null) otherArrival.alpha = 1; });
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
                var origin = new Vector2(pondPositions[lastPickedSlot].x * canvas.rect.width,
                    pondPositions[lastPickedSlot].y * canvas.rect.height);
                var target = ownFish.Count > 0 && collectionOpen ? RootPoint(ownFish[ownFish.Count - 1].transform) : RootPoint(playerHudPanel);
                cardFlights.RevealFish(library.fishCards.cardBack, FishArt(packet.LastDraw.Type),
                    origin, target, new Vector2(68, 95));
                fishBurst.Trigger(new Color(0.45f, 0.88f, 1f), new Vector2(-120, -80), 50);
            }
            if (shownFishEventSerial == match.LastFishEventSerial) return;
            shownFishEventSerial = match.LastFishEventSerial;
            if (string.IsNullOrEmpty(message)) return;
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
            var visible = match.Phase == RpsPhase.RPSResult && match.Result.Resolved;
            ownReveal.gameObject.SetActive(visible);
            otherReveal.gameObject.SetActive(visible);
            if (!visible) return;
            var result = match.Result;
            var myCard = mine == 1 ? result.Player1Card : result.Player2Card;
            var theirCard = mine == 1 ? result.Player2Card : result.Player1Card;
            ownReveal.Show(myCard, RpsArt(myCard), result.Winner == mine, false, false, true);
            otherReveal.Show(theirCard, RpsArt(theirCard), result.Winner == 3 - mine,
                false, false, true);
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
            PositionCorner(opponentHudPanel, 1, 1, -10, -10, Mathf.Min(300, width * 0.32f), 108);
            PositionCorner(playerHudPanel, 0, 0, 10, 10, Mathf.Min(300, width * 0.32f), 108);
            meterPanel.anchorMin = meterPanel.anchorMax = new Vector2(0, 0.5f);
            meterPanel.pivot = new Vector2(0, 0.5f);
            meterPanel.anchoredPosition = new Vector2(10, 0);
            meterPanel.sizeDelta = new Vector2(Mathf.Min(160, width * 0.17f), Mathf.Min(315, height * 0.52f));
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
            LayoutReveal(ownReveal, -74, height * 0.06f);
            LayoutReveal(otherReveal, 74, height * 0.06f);
            var decks = new[] { root.Find("FishDeck"), root.Find("RpsDeck") };
            for (var i = 0; i < decks.Length; i++)
            {
                var deck = (RectTransform)decks[i];
                deck.anchorMin = deck.anchorMax = new Vector2(i == 0 ? 0.24f : 0.84f, i == 0 ? 0.51f : 0.20f);
                deck.pivot = new Vector2(0.5f, 0.5f);
                deck.anchoredPosition = Vector2.zero;
                deck.sizeDelta = new Vector2(Mathf.Min(92, width * 0.095f),
                    Mathf.Min(152, height * 0.23f));
            }
        }

        private void CreatePondCards()
        {
            for (var i = 0; i < pondCards.Length; i++)
            {
                var slot = i;
                pondRipples[i] = Image("PondRipple" + i, root, Resources.Load<Sprite>("VisualEffects/Kenney/circle_02"), new Color(0.72f, 0.97f, 1f, 0.35f));
                var image = Image("PondFishCard" + (i + 1), root, library.fishCards.cardBack, Color.white);
                image.preserveAspect = true;
                image.raycastTarget = true;
                var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.transition = Selectable.Transition.ColorTint;
                var colors = button.colors;
                colors.highlightedColor = new Color(0.88f, 1f, 1f);
                colors.pressedColor = new Color(0.67f, 0.92f, 0.97f);
                colors.disabledColor = new Color(0.72f, 0.78f, 0.82f);
                button.colors = colors;
                image.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0.18f, 0.28f, 0.85f);
                button.onClick.AddListener(() =>
                {
                    lastPickedSlot = slot;
                    match.PickFish(slot, match.TurnId);
                    sfx?.Play(SfxCue.CardTap, 0.7f);
                });
                pondCards[i] = button;
                button.gameObject.SetActive(false);
            }
        }

        private void UpdatePondCards(int mine)
        {
            var picking = match.Phase == RpsPhase.FishPick;
            var signal = match.PondRefillSignal;
            if (signal != shownPondRefillSignal)
            {
                shownPondRefillSignal = signal;
                var slot = signal & 15;
                if (picking && slot < pondRefillAt.Length)
                {
                    pondRefillAt[slot] = Time.unscaledTime;
                    if (pondBurst != null &&
                        PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 0)
                        pondBurst.Trigger(new Color(0.94f, 0.99f, 1f),
                            new Vector2(pondPositions[slot].x * canvas.rect.width,
                                pondPositions[slot].y * canvas.rect.height), 76f, 0.62f);
                }
            }
            var canPick = picking && match.PondPicker == mine;
            var showPond = true;
            var width = Mathf.Min(46, canvas.rect.width * 0.052f, canvas.rect.height * 0.075f);
            for (var i = 0; i < pondCards.Length; i++)
            {
                var card = pondCards[i];
                var available = !picking || (match.PondAvailableMask & (1 << i)) != 0;
                card.gameObject.SetActive(showPond && available);
                pondRipples[i].gameObject.SetActive(showPond && available);
                if (!showPond || !available) continue;
                card.interactable = canPick;
                var rect = (RectTransform)card.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                var rise = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? 1f :
                    Mathf.Clamp01((Time.unscaledTime - pondRefillAt[i]) / 0.72f);
                rise = rise * rise * (3f - 2f * rise);
                rect.sizeDelta = new Vector2(width * Mathf.Max(0.2f, rise),
                    width * 1.08f * Mathf.Max(0.2f, rise));
                card.GetComponent<Image>().color = new Color(0.73f, 0.93f, 1f, Mathf.Max(0.12f, rise) * 0.88f);
                var x = pondPositions[i].x * canvas.rect.width;
                var y = pondPositions[i].y * canvas.rect.height;
                var motion = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1 ? 0 :
                    Mathf.Sin(Time.unscaledTime * 1.9f + i * 0.7f) * 3f;
                rect.anchoredPosition = new Vector2(x, y - (1f - rise) * 82f + motion);
                var rippleRect = pondRipples[i].rectTransform;
                rippleRect.anchorMin = rippleRect.anchorMax = new Vector2(0.5f,0.5f);
                rippleRect.anchoredPosition = new Vector2(x, y - width * 0.23f);
                rippleRect.sizeDelta = new Vector2(width * 1.85f + motion, width * 0.64f);
                pondRipples[i].color = new Color(0.76f, 0.97f, 1f, 0.70f + motion * 0.02f);
                rect.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? -1 : 1) *
                    (15f + (i % 3) * 7f + motion * 0.6f));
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

        private Image CreatePortrait(string name, RectTransform panel)
        {
            var frame = Image(name + "Frame", panel, DockUiStyle.PortraitSprite, Color.white);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var frameRect = (RectTransform)frame.transform;
            frameRect.anchorMin = new Vector2(0, 0.5f);
            frameRect.anchorMax = new Vector2(0, 0.5f);
            frameRect.pivot = new Vector2(0, 0.5f);
            frameRect.anchoredPosition = new Vector2(5, 0);
            frameRect.sizeDelta = new Vector2(62, 62);
            var portrait = Image(name, frameRect, null, Color.white);
            portrait.preserveAspect = true;
            var rect = (RectTransform)portrait.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(11, 11);
            rect.offsetMax = new Vector2(-11, -11);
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
            DockUiStyle.Panel(panel);
            panel.raycastTarget = false;
            var title = Label("Threshold", meterPanel, 15, TextAnchor.MiddleCenter);
            title.text = "SLAP 15 kg";
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0, 0.88f);
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
            CreateMeter("Player", 0.29f, new Color(0.12f, 0.77f, 1f),
                out playerMeterFill, out playerMeterText, out playerMeterFrame);
            CreateMeter("Opponent", 0.71f, new Color(1f, 0.36f, 0.27f),
                out opponentMeterFill, out opponentMeterText, out opponentMeterFrame);
        }

        private void CreateMeter(string name, float x, Color color,
            out RectTransform fill, out UnityEngine.UI.Text value, out UnityEngine.UI.Image frame)
        {
            var track = Image(name + "Track", meterPanel, null, new Color(0.04f, 0.11f, 0.18f));
            var trackRect = (RectTransform)track.transform;
            trackRect.anchorMin = new Vector2(x - 0.14f, 0.19f);
            // Leave room above the gauge rim so the YOU / RIVAL captions are not covered.
            trackRect.anchorMax = new Vector2(x + 0.14f, 0.77f);
            trackRect.offsetMin = trackRect.offsetMax = Vector2.zero;
            var gauge = Image(name + "GaugeRim", trackRect, DockUiStyle.Theme.weightGauge, Color.white);
            gauge.rectTransform.anchorMin = Vector2.zero; gauge.rectTransform.anchorMax = Vector2.one;
            gauge.rectTransform.offsetMin = new Vector2(-25,-9); gauge.rectTransform.offsetMax = new Vector2(25,9);
            frame = track;
            var inner = Rect(name + "WaterWell", trackRect);
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(9, 3); inner.offsetMax = new Vector2(-9, -3);
            var image = Image(name + "Fill", inner, null, color);
            fill = (RectTransform)image.transform;
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(1, 0);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            value = Label(name + "Weight", meterPanel, 17, TextAnchor.MiddleCenter);
            var valueRect = (RectTransform)value.transform;
            valueRect.anchorMin = new Vector2(x - 0.20f, 0.05f);
            valueRect.anchorMax = new Vector2(x + 0.20f, 0.18f);
            valueRect.offsetMin = valueRect.offsetMax = Vector2.zero;
            value.text = "0 kg";
            var caption = Label(name + "Caption", meterPanel, 14, TextAnchor.MiddleCenter);
            caption.text = name == "Player" ? "YOU" : "RIVAL";
            var captionRect = (RectTransform)caption.transform;
            captionRect.anchorMin = new Vector2(x - 0.21f, 0.79f);
            captionRect.anchorMax = new Vector2(x + 0.21f, 0.87f);
            captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
        }

        private void UpdateMeters(int playerKg, int opponentKg)
        {
            var max = Mathf.Max(1, match.FishThresholdKg);
            var step = Time.unscaledDeltaTime * 1.6f;
            playerMeterShown = Mathf.MoveTowards(playerMeterShown, Mathf.Clamp01((float)playerKg / max), step);
            opponentMeterShown = Mathf.MoveTowards(opponentMeterShown, Mathf.Clamp01((float)opponentKg / max), step);
            playerMeterFill.anchorMax = new Vector2(1, playerMeterShown);
            opponentMeterFill.anchorMax = new Vector2(1, opponentMeterShown);
            playerMeterText.text = playerKg + " kg";
            opponentMeterText.text = opponentKg + " kg";
            playerMeterFrame.color = playerKg >= max ? new Color(0.96f, 0.71f, 0.15f) :
                new Color(0.04f, 0.11f, 0.18f);
            opponentMeterFrame.color = opponentKg >= max ? new Color(0.96f, 0.71f, 0.15f) :
                new Color(0.04f, 0.11f, 0.18f);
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
            rect.sizeDelta = new Vector2(118, 165);
            rect.anchoredPosition = new Vector2(x, y);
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
            if (right) rpsDeck = view; else fishDeck = view;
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
            var band = Image(name + "Band", card, null, new Color(0.02f, 0.09f, 0.18f, 0.82f));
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
            text.color = Color.white;
            text.raycastTarget = false;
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
            if (match.Phase == RpsPhase.RPSResult && match.Result.Resolved)
            {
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
        private Image face;
        private Image materialBand;
        private Image metalFrame;
        private Image glint;
        private Image symbolBand;
        private readonly Image[] motes = new Image[3];
        private RpsMaterial material;
        private TextMeshProUGUI materialLabel;
        private TextMeshProUGUI symbolCue;
        private Outline outline;
        private RpsSymbol symbol;
        private Color accent;
        private bool emphasized;
        private bool reveal;

        public TextMeshProUGUI MaterialLabel => materialLabel;
        public Color AccentColor => accent;

        private void Awake()
        {
            face = GetComponent<Image>();
            face.preserveAspect = true;
            var rim = new GameObject("MetalCardFrame", typeof(RectTransform), typeof(Image));
            rim.transform.SetParent(transform, false);
            metalFrame = rim.GetComponent<Image>(); metalFrame.sprite = DockUiStyle.Theme.metalCardFrame;
            metalFrame.raycastTarget = false;
            var rimRect = metalFrame.rectTransform;
            rimRect.anchorMin = Vector2.zero; rimRect.anchorMax = Vector2.one;
            rimRect.offsetMin = new Vector2(-6,-6); rimRect.offsetMax = new Vector2(6,6);
            outline = GetComponent<Outline>();
            if (outline == null) outline = gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3, 3);
            outline.useGraphicAlpha = false;
            var band = new GameObject("MaterialBand", typeof(RectTransform), typeof(Image));
            band.transform.SetParent(transform, false);
            materialBand = band.GetComponent<Image>();
            materialBand.raycastTarget = false;
            var bandRect = (RectTransform)band.transform;
            bandRect.anchorMin = new Vector2(0.03f, 0.80f);
            bandRect.anchorMax = new Vector2(0.97f, 0.97f);
            bandRect.offsetMin = bandRect.offsetMax = Vector2.zero;
            materialLabel = MakeText("MaterialLabel", band.transform, 15);
            materialLabel.fontSizeMin = 11;
            var labelRect = (RectTransform)materialLabel.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var symbolNode = new GameObject("SymbolBand", typeof(RectTransform), typeof(Image));
            symbolNode.transform.SetParent(transform, false);
            symbolBand = symbolNode.GetComponent<Image>();
            symbolBand.raycastTarget = false;
            var symbolRect = (RectTransform)symbolNode.transform;
            symbolRect.anchorMin = new Vector2(0.03f, 0.03f);
            symbolRect.anchorMax = new Vector2(0.97f, 0.36f);
            symbolRect.offsetMin = symbolRect.offsetMax = Vector2.zero;
            symbolCue = MakeText("SymbolCue", symbolNode.transform, 13);
            symbolCue.fontSizeMin = 9;
            var cueRect = (RectTransform)symbolCue.transform;
            cueRect.anchorMin = new Vector2(0.02f, 0.02f);
            cueRect.anchorMax = new Vector2(0.98f, 0.98f);
            cueRect.offsetMin = cueRect.offsetMax = Vector2.zero;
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
            return text;
        }

        public void Show(RpsCard card, Sprite baseFace, bool selected, bool hover, bool locked,
            bool isReveal)
        {
            symbol = card.Symbol;
            material = card.Material;
            reveal = isReveal;
            emphasized = selected || hover || locked || reveal;
            accent = material == RpsMaterial.Gold ? new Color(1f, 0.70f, 0.20f) :
                material == RpsMaterial.Iron ? new Color(0.68f, 0.82f, 0.89f) :
                new Color(0.84f, 0.43f, 0.24f);
            metalFrame.color = accent;
            face.sprite = baseFace;
            face.color = baseFace == null ? new Color(0.14f, 0.26f, 0.34f) : Color.white;
            materialBand.color = new Color(accent.r * 0.46f, accent.g * 0.33f,
                accent.b * 0.24f, 0.98f);
            materialLabel.text = material.ToString().ToUpperInvariant();
            symbolBand.color = new Color(0.035f, 0.12f, 0.17f, 0.97f);
            symbolCue.text = symbol.ToString().ToUpperInvariant() + "\n+" +
                RpsRules.Modifier(material) + " KG";
            symbolCue.color = Color.white;
            outline.enabled = true;
            outline.effectColor = selected || locked ? accent : new Color(accent.r,
                accent.g, accent.b, hover || reveal ? 0.85f : 0.52f);
            var fallback = transform.Find("FallbackSymbol");
            if (fallback != null)
            {
                fallback.gameObject.SetActive(baseFace == null);
                fallback.GetComponent<Text>().text = symbol.ToString().ToUpperInvariant();
            }
            glint.color = new Color(accent.r, accent.g, accent.b, 0);
        }
        private void Update()
        {
            if (face == null) return;
            var time = Time.unscaledTime;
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
                (1 + (reveal ? 0.025f : emphasized ? 0.014f : 0f) * Mathf.Sin(time * 3.1f));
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
