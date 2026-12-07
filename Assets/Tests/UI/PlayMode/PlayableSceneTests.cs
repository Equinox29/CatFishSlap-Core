using System.Collections;
using System.Reflection;
using CatFishSlap.Phase1;
using CatFishSlap.Phase2;
using CatFishSlap.Phase3;
using CatFishSlap.Phase4;
using CatFishSlap.Art;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;

namespace CatFishSlap.Phase5.Tests
{
    public sealed class PlayableSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadPlayableScene()
        {
            yield return SceneManager.LoadSceneAsync("MultiplayerGame", LoadSceneMode.Single);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator StopNetworking()
        {
            foreach (var manager in Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None))
            {
                if (manager.IsListening) manager.Shutdown();
                Object.Destroy(manager.gameObject);
            }
            yield return null;
        }

        // The RPS deck is held by the painted dealer (R6) or, as a fallback, by the cutout dealer rig.
        private static void AssertDealerHoldsRpsDeck(Transform root, GameplayBoardView board)
        {
            var sticker = root.Find("CatDealer/DealerSticker/HeldDeck");
            if (sticker != null)
            {
                Assert.That(sticker.GetComponent<Image>().sprite, Is.EqualTo(board.Library.rpsCards.cardBack));
                return;
            }
            Assert.That(root.Find("CatDealer/DealerCat").GetComponent<FisherCatAnimator>().IsDealer, Is.True);
            for (var i = 0; i < 4; i++)
                Assert.That(root.Find("CatDealer/DealerCat/BodyMotion/HeldDeck/Layer" + i).GetComponent<Image>().sprite,
                    Is.EqualTo(board.Library.rpsCards.cardBack));
        }

        [Test]
        public void IllustratedThemeIsAssignedToLiveMenuAndHasReadableButtonInterior()
        {
            var theme = Resources.Load<DockTheme>("DockTheme");
            Assert.That(theme, Is.Not.Null);
            foreach (var sprite in new[] { theme.menuFrame, theme.phaseBanner, theme.hudPanel,
                theme.portraitFrame, theme.woodButton, theme.actionButton, theme.directionTile,
                theme.healthHeart, theme.weightGauge, theme.metalCardFrame })
                Assert.That(sprite, Is.Not.Null, "Illustrated UI sprite missing");
            Assert.That(theme.displayFontTmp, Is.Not.Null);
            var menu = Object.FindFirstObjectByType<MainMenuPresentation>();
            Assert.That(menu, Is.Not.Null);
            var images = menu.GetComponentsInChildren<Image>(true);
            var shell = System.Array.Find(images, image => image.name == "MenuShell");
            Assert.That(shell.sprite, Is.EqualTo(theme.menuFrame));
            var play = System.Array.Find(images, image => image.name == "PlayVsBotButton");
            Assert.That(play.sprite, Is.EqualTo(theme.woodButton));
            Canvas.ForceUpdateCanvases();
            var borders = (play.sprite.border.y + play.sprite.border.w) / play.pixelsPerUnitMultiplier;
            Assert.That(play.rectTransform.rect.height - borders, Is.GreaterThan(20f),
                "Sliced borders must leave room for the action label");
        }

        [Test]
        public void LicensedEffectSpritesAreAvailableInThePlayableScene()
        {
            foreach (var name in new[] { "circle_02", "star_02", "slash_02" })
            {
                var sprite = Resources.Load<Sprite>("VisualEffects/Kenney/" + name);
                Assert.That(sprite, Is.Not.Null, "Missing imported effect sprite: " + name);
                Assert.That(sprite.texture, Is.Not.Null);
            }
        }

        [Test]
        public void FinalResultUsesOnlyAuthoritativeBestOfThreeState()
        {
            var state = new MatchPublicState
            {
                Player1Wins = 2, Player2Wins = 1, MatchWinner = 1
            };
            Assert.That(MatchResultSnapshot.TryCreate(RpsPhase.RoundComplete, state, 1,
                false, out _), Is.False);
            Assert.That(MatchResultSnapshot.TryCreate(RpsPhase.MatchComplete, state, 1,
                false, out var win), Is.True);
            Assert.That(win.IsVictory, Is.True);
            Assert.That(win.LocalWins, Is.EqualTo(2));
            Assert.That(win.OpponentWins, Is.EqualTo(1));
            Assert.That(MatchResultSnapshot.TryCreate(RpsPhase.MatchComplete, state, 2,
                false, out var loss), Is.True);
            Assert.That(loss.IsVictory, Is.False);
            Assert.That(loss.LocalWins, Is.EqualTo(1));
            Assert.That(loss.OpponentWins, Is.EqualTo(2));
            state.MatchWinner = 0;
            Assert.That(MatchResultSnapshot.TryCreate(RpsPhase.MatchComplete, state, 1,
                false, out _), Is.False);
            state.MatchWinner = 2;
            Assert.That(MatchResultSnapshot.TryCreate(RpsPhase.MatchComplete, state, 1,
                false, out _), Is.False, "A winner without two wins is invalid.");
        }

        [Test]
        public void FinalResultOverlayHasBothActionsAndStartsHidden()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var root = canvas.transform.Find("FinalMatchResult");
            Assert.That(root, Is.Not.Null);
            Assert.That(root.gameObject.activeSelf, Is.False);
            Assert.That(root.Find("ResultPanel/ResultTitle").GetComponent<TextMeshProUGUI>(),
                Is.Not.Null);
            Assert.That(root.Find("ResultPanel/ScorePanel/LocalScore").GetComponent<TextMeshProUGUI>(),
                Is.Not.Null);
            Assert.That(root.Find("ResultPanel/ResultActions/PlayAgain").GetComponent<Button>(),
                Is.Not.Null);
            Assert.That(root.Find("ResultPanel/ResultActions/MainMenu").GetComponent<Button>(),
                Is.Not.Null);
            Assert.That(canvas.GetComponent<MatchResultPresentation>(), Is.Not.Null);
            Assert.That(root.Find("DeepWaterWash").GetComponent<RectTransform>().anchorMax,
                Is.EqualTo(Vector2.one));
            Assert.That(canvas.transform.Find("Phase4Overlay/DockBackground").GetComponent<Image>().color,
                Is.EqualTo(Color.white), "Slap artwork must not be tinted dark.");
        }

        [UnityTest]
        public IEnumerator FinalResultDisplaysTheCorrectCatAndPersistentPoseForBothPlayers()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var view = canvas.GetComponent<MatchResultPresentation>();
            var show = typeof(MatchResultPresentation).GetMethod("Show",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var hide = typeof(MatchResultPresentation).GetMethod("Hide",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(show, Is.Not.Null);
            Assert.That(hide, Is.Not.Null);
            var state = new MatchPublicState { Player1Wins = 2, Player2Wins = 1, MatchWinner = 1 };
            for (var local = 1; local <= 2; local++)
            {
                Assert.That(MatchResultSnapshot.TryCreate(RpsPhase.MatchComplete, state,
                    local, false, out var result), Is.True);
                show.Invoke(view, new object[] { result });
                Assert.That(view.DisplayedCatPlayer, Is.EqualTo(local));
                Assert.That(view.IsVictory, Is.EqualTo(local == 1));
                var cat = canvas.transform.Find("FinalMatchResult/ResultPanel/ResultCatStage/LocalResultCat");
                Assert.That(cat, Is.Not.Null);
                var animator = cat.GetComponent<FisherCatAnimator>();
                Assert.That(animator.IsResultPose, Is.True);
                typeof(FisherCatAnimator).GetMethod("Update",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(animator, null);
                Assert.That(cat.Find("BodyMotion/WeaponGrip").gameObject.activeSelf, Is.False);
                Assert.That(cat.Find("BodyMotion/ShieldGrip").gameObject.activeSelf, Is.False);
                hide.Invoke(view, null);
                yield return null;
            }
        }

        [Test]
        public void SlapDockHasBothPreparedCatsAndPreservesDirectionControls()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var overlay = canvas.transform.Find("Phase4Overlay");
            var stage = overlay.Find("FisherCatStage");
            Assert.That(stage, Is.Not.Null);
            foreach (var name in new[] { "Player1_FisherCat1", "Player2_FisherCat2" })
            {
                var cat = stage.Find(name == "Player1_FisherCat1" ? "Cat1Holder/" + name : "Cat2Holder/" + name);
                Assert.That(cat, Is.Not.Null, name);
                Assert.That(cat.GetComponent<FisherCatAnimator>(), Is.Not.Null);
                foreach (var part in new[] { "Body", "HeadPivot", "TailPivot", "LeftArmPivot", "RightArmPivot" })
                    Assert.That(cat.Find("BodyMotion/" + part).GetComponent<Image>().sprite, Is.Not.Null, name + "/" + part);
                if (name.Contains("Cat1"))
                    foreach (var leg in new[] { "LeftLegPivot", "RightLegPivot" })
                        Assert.That(cat.Find("BodyMotion/" + leg).GetComponent<Image>().sprite, Is.Not.Null, leg);
                var weapon = (RectTransform)cat.Find("BodyMotion/WeaponGrip");
                Assert.That(weapon.GetComponent<Image>().sprite, Is.Not.Null);
                Assert.That(weapon.rect.width, Is.GreaterThanOrEqualTo(220));
                Assert.That(weapon.pivot.x, Is.GreaterThan(0.8f), "Fish sword pivots around its tail grip.");
                Assert.That(cat.Find("BodyMotion/ShieldGrip").GetComponent<Image>().sprite, Is.Not.Null);
            }
            var content = overlay.Find("MatchContent");
            Assert.That(content.Find("PatternControls/Slap1"), Is.Not.Null);
            Assert.That(content.Find("PatternControls/Slap2"), Is.Not.Null);
            Assert.That(content.Find("PatternControls/Slap3"), Is.Not.Null);
            Assert.That(content.Find("LockPattern").GetComponent<Button>(), Is.Not.Null);
            Assert.That(content.Find("AuthoritativeTimer").GetComponent<Text>(), Is.Not.Null);
            Assert.That(overlay.Find("DockBackground").GetComponent<Image>().sprite,
                Is.EqualTo(canvas.GetComponent<GameplayBoardView>().Library.slapRound.background));
            Assert.That(overlay.Find("DockBackground").GetSiblingIndex(), Is.LessThan(stage.GetSiblingIndex()));
            Assert.That(((RectTransform)stage.Find("Cat1Holder/Player1_FisherCat1")).anchoredPosition.x, Is.LessThan(0));
            // First-person view: the local arms sit left of the rival, who stands centred facing the camera.
            Assert.That(((RectTransform)stage.Find("Cat2Holder/Player2_FisherCat2")).anchoredPosition.x,
                Is.GreaterThanOrEqualTo(((RectTransform)stage.Find("Cat1Holder/Player1_FisherCat1")).anchoredPosition.x));
            var presentation = canvas.GetComponent<SlapBattlePresentation>();
            typeof(SlapBattlePresentation).GetMethod("LayoutActions",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(presentation, new object[] { 200f });
            Canvas.ForceUpdateCanvases();
            var returnButton = content.Find("Actions/ReturnToMenu") as RectTransform;
            var actionRow = content.Find("Actions") as RectTransform;
            Assert.That(returnButton.rect.width, Is.LessThanOrEqualTo(actionRow.rect.width),
                "The Return action must fit inside its narrow selection row.");
            var overlayCorners = new Vector3[4];
            var returnCorners = new Vector3[4];
            ((RectTransform)overlay).GetWorldCorners(overlayCorners);
            returnButton.GetWorldCorners(returnCorners);
            Assert.That(returnCorners[2].x, Is.LessThanOrEqualTo(overlayCorners[2].x + 1),
                "The Return action must remain on screen during Slap selection.");
            Assert.That(content.Find("SlapTopPanel").GetComponent<Image>().color.a,
                Is.GreaterThan(0.8f), "Slap status needs a readable backing.");
            Assert.That(((RectTransform)content.Find("SlapTopPanel")).rect.height,
                Is.LessThanOrEqualTo(130), "The header must leave the cats visible.");
            Assert.That(content.Find("DirectionPanel").GetComponent<Image>().sprite, Is.Not.Null);
            var directionPanel = (RectTransform)content.Find("DirectionPanel");
            var lockPattern = (RectTransform)content.Find("LockPattern");
            Assert.That(lockPattern.anchoredPosition.y - lockPattern.rect.height * 0.5f,
                Is.GreaterThanOrEqualTo(directionPanel.anchoredPosition.y -
                    directionPanel.rect.height * 0.5f),
                "Lock Pattern must stay inside the direction panel.");
            Assert.That(content.Find("SlapResultPanel").GetSiblingIndex(),
                Is.LessThan(content.Find("SlapResult").GetSiblingIndex()));
            Assert.That(((RectTransform)content.Find("PatternControls")).rect.width,
                Is.LessThanOrEqualTo(390), "Direction choices must fit between the cats.");
            Assert.That(((RectTransform)content.Find("PatternPreview")).anchoredPosition.y,
                Is.GreaterThan(100), "Pattern preview belongs in the backed information area.");
            for (var i = 1; i <= 3; i++)
            {
                var marker = content.Find("PatternControls/Slap" + i + "/Index").GetComponent<Text>();
                Assert.That(marker.text, Is.EqualTo(i.ToString()));
                Assert.That(marker.GetComponent<Outline>(), Is.Not.Null);
            }
        }

        [UnityTest]
        public IEnumerator CardDecksUseApprovedBacksAndCosmeticFlightsKeepOpponentCardsHidden()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var board = canvas.GetComponent<GameplayBoardView>();
            var root = canvas.transform.Find("GameplayBoard");
            var fishDeck = root.Find("FishDeck").GetComponent<PhysicalDeckView>();
            // The RPS deck is now held by the dealer cat instead of lying on the board.
            Assert.That(root.Find("RpsDeck"), Is.Null);
            AssertDealerHoldsRpsDeck(root, board);
            Assert.That(fishDeck.LayerCount, Is.EqualTo(5));
            for (var i = 0; i < 5; i++)
            {
                Assert.That(root.Find("FishDeck/CardLayer" + i).GetComponent<Image>().sprite,
                    Is.EqualTo(board.Library.fishCards.cardBack));
            }
            fishDeck.PlayShuffle();
            Assert.That(fishDeck.IsAnimating, Is.True);
            var flightObject = new GameObject("TestCardFlights", typeof(RectTransform));
            flightObject.transform.SetParent(canvas.transform, false);
            var flights = flightObject.AddComponent<CardFlightView>();
            flights.Initialize();
            flights.Fly(board.Library.fishCards.cardBack, null, new Vector2(-100, 0),
                Vector2.zero, new Vector2(80, 112));
            Assert.That(flights.ActiveCount, Is.EqualTo(1));
            yield return new WaitForSecondsRealtime(0.27f);
            var hidden = flightObject.transform.Find("FlyingCard0").GetComponent<Image>();
            Assert.That(hidden.sprite, Is.EqualTo(board.Library.fishCards.cardBack),
                "Opponent Fish identity cannot appear in a temporary draw card.");
            Assert.That(hidden.raycastTarget, Is.False);
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.That(flights.ActiveCount, Is.Zero);
            Assert.That(hidden.enabled, Is.False);
            Object.Destroy(flightObject);
        }

        [Test]
        public void FishEffectRoundWinDoesNotDisplayAnEarlierSlapAsTheCause()
        {
            var previousSlap = SlapRound.Compare(2, new[] { 1, 0, 0 },
                new[] { 0, 1, 0 }, 3);
            var state = new MatchPublicState
            {
                Round = 1, RoundWinner = 1, SlapId = 2, Attacker = 1,
                Slap = previousSlap
            };
            var buildResult = typeof(MatchStatusView).GetMethod("BuildResult",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(buildResult, Is.Not.Null);
            Assert.That((string)buildResult.Invoke(null, new object[] { state, RpsPhase.SlapResult }),
                Does.Contain("Total damage"));
            Assert.That((string)buildResult.Invoke(null, new object[] { state, RpsPhase.RoundComplete }),
                Is.Empty, "A Fish effect ended this round; the earlier Slap must not be shown as its cause.");

            state.Slap = SlapRound.Compare(3, new[] { 1, 0, 0 },
                new[] { 2, 0, 0 }, 1);
            Assert.That((string)buildResult.Invoke(null, new object[] { state, RpsPhase.RoundComplete }),
                Does.Contain("Defender HP: 0"), "A genuine Slap knockout must still show its result.");
        }

        [UnityTest]
        public IEnumerator FisherCatPivotsAnimateAndRecoverFromHit()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var prefab = canvas.GetComponent<GameplayBoardView>().Library.slapRound.fisherCat1;
            var cat = Object.Instantiate(prefab, canvas.transform).GetComponent<FisherCatAnimator>();
            var arm = cat.transform.Find("BodyMotion/RightArmPivot");
            var shield = cat.transform.Find("BodyMotion/ShieldGrip");
            var head = cat.transform.Find("BodyMotion/HeadPivot");
            Assert.That(cat.transform.Find("ShieldCrack0").GetComponent<Image>(), Is.Not.Null);
            cat.Block(0);
            yield return null;
            Assert.That(shield.gameObject.activeSelf, Is.True);
            Assert.That(cat.IsAttacker, Is.False);
            yield return new WaitForSecondsRealtime(0.52f);
            Assert.That(cat.ShieldShatterCount, Is.EqualTo(1));
            Assert.That(shield.gameObject.activeSelf, Is.False);
            Assert.That(cat.transform.Find("ShieldShard0").GetComponent<Image>().enabled, Is.True);
            yield return new WaitForSecondsRealtime(0.60f);
            Assert.That(cat.ShieldRestored, Is.True);
            cat.Block(1);
            yield return new WaitForSecondsRealtime(0.52f);
            Assert.That(cat.ShieldShatterCount, Is.EqualTo(2));
            cat.Attack(0);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(shield.gameObject.activeSelf, Is.False);
            Assert.That(cat.IsAttacker, Is.True);
            Assert.That(Mathf.DeltaAngle(0, arm.localEulerAngles.z), Is.GreaterThan(10));
            cat.Attack(1);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(Mathf.DeltaAngle(0, arm.localEulerAngles.z), Is.LessThan(-10));
            cat.Hit();
            yield return new WaitForSecondsRealtime(0.18f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0, head.localEulerAngles.z)), Is.GreaterThan(3));
            yield return new WaitForSecondsRealtime(1.20f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0, head.localEulerAngles.z)), Is.LessThan(3));
            cat.Defeat();
            yield return null;
            Assert.That(Mathf.DeltaAngle(0, head.localEulerAngles.z), Is.LessThan(-10));
            Object.Destroy(cat.gameObject);
        }

        [Test]
        public void MainMenuStartsVisibleWithLocalhostAndExit()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            Assert.That(menu.gameObject.activeSelf, Is.True);
            var presentation = menu.GetComponent<MainMenuPresentation>();
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Home));
            Assert.That(presentation.BackgroundSprite, Is.Not.Null);
            Assert.That(presentation.LogoSprite, Is.Not.Null);
            Assert.That(menu.Find("UnderwaterBackground").GetComponent<Image>().sprite,
                Is.EqualTo(presentation.BackgroundSprite));
            Assert.That(menu.Find("MenuShell/LogoViewport/CatFishSlapLogo").GetComponent<Image>().sprite,
                Is.EqualTo(presentation.LogoSprite));
            var home = MenuPage(menu, "Home");
            foreach (var name in new[] { "PlayVsBotButton", "MultiplayerButton", "OptionsButton", "ExitButton" })
            {
                var button = home.Find(name).GetComponent<Button>();
                Assert.That(button.interactable, Is.True, name);
                Assert.That(button.gameObject.activeInHierarchy, Is.True, name);
            }
            Assert.That(MenuPage(menu, "Multiplayer").Find("IPAddress").GetComponent<InputField>().text,
                Is.EqualTo("127.0.0.1"));
        }

        [Test]
        public void CanvasInputAndInitialPanelsAreValid()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(canvas.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1280, 720)));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(EventSystem.current.currentInputModule.GetType().Name, Is.EqualTo("InputSystemUIInputModule"));
            Assert.That(canvas.transform.Find("ConnectedSession").gameObject.activeSelf, Is.False);
            Assert.That(canvas.transform.Find("FishPanel").gameObject.activeSelf, Is.False);
            Assert.That(canvas.transform.Find("Phase4Overlay").gameObject.activeSelf, Is.False);
            Assert.That(Application.runInBackground, Is.True);
        }

        [Test]
        public void BotMenuControlsHaveUsableLayout()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = (RectTransform)canvas.transform.Find("MainMenu");
            var presentation = menu.GetComponent<MainMenuPresentation>();
            var shell = (RectTransform)menu.Find("MenuShell");
            Canvas.ForceUpdateCanvases();
            Assert.That(menu.rect.width, Is.GreaterThan(0));
            Assert.That(shell.rect.width, Is.GreaterThan(400));
            Assert.That(menu.Find("MenuShell/LogoViewport/CatFishSlapLogo"), Is.Not.Null);
            Click(MenuPage(menu, "Home").Find("PlayVsBotButton").GetComponent<Button>());
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Bot));
            var bot = MenuPage(menu, "Bot");
            var row = (RectTransform)bot.Find("BotDifficultyRow");
            Assert.That(bot.Find("BotHeading").GetComponent<Text>().text, Is.EqualTo("PLAYER VS BOT"));
            Assert.That(row.rect.height, Is.GreaterThanOrEqualTo(40));
            foreach (var difficulty in new[] { "BotEasyButton", "BotNormalButton", "BotHardButton" })
            {
                var button = row.Find(difficulty).GetComponent<Button>();
                Assert.That(button.interactable, Is.True, difficulty);
                var rect = (RectTransform)button.transform;
                Assert.That(rect.rect.width, Is.GreaterThan(80), difficulty);
                Assert.That(button.GetComponent<Image>().color.a, Is.GreaterThan(0), difficulty);
                Assert.That(button.transform.Find("Label").GetComponent<Text>().text,
                    Is.Not.Empty, difficulty);
            }
            Assert.That(bot.Find("StartBotMatchButton").GetComponent<Button>().interactable, Is.True);
            Click(bot.Find("BackButton").GetComponent<Button>());
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Home));
        }

        [Test]
        public void MultiplayerAndOptionsNavigationKeepsMusicAndValidationWorking()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            var presentation = menu.GetComponent<MainMenuPresentation>();
            var source = canvas.GetComponent<AudioSource>();
            var originalClip = source.clip;
            Click(MenuPage(menu, "Home").Find("MultiplayerButton").GetComponent<Button>());
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Multiplayer));
            var multiplayer = MenuPage(menu, "Multiplayer");
            Assert.That(multiplayer.Find("HostButton").GetComponent<Button>().interactable, Is.True);
            var address = multiplayer.Find("IPAddress").GetComponent<InputField>();
            address.text = "not-an-ip";
            Click(multiplayer.Find("JoinButton").GetComponent<Button>());
            Assert.That(multiplayer.Find("ErrorMessage").GetComponent<Text>().text,
                Does.Contain("valid IPv4"));
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Multiplayer));
            Click(multiplayer.Find("BackButton").GetComponent<Button>());
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Home));
            Click(MenuPage(menu, "Home").Find("OptionsButton").GetComponent<Button>());
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Options));
            var slider = MenuPage(menu, "Options").Find("MusicVolume/Slider").GetComponent<Slider>();
            Canvas.ForceUpdateCanvases();
            Assert.That(slider.handleRect.rect.height, Is.InRange(20f, 35f),
                "Music slider handle must stay within its track instead of stretching vertically.");
            var original = PlayerPrefs.GetFloat("CFS.MusicVolume", 0.35f);
            try
            {
                slider.value = 0.62f;
                Assert.That(PlayerPrefs.GetFloat("CFS.MusicVolume"), Is.EqualTo(0.62f).Within(0.001f));
            }
            finally
            {
                slider.value = original;
                PlayerPrefs.SetFloat("CFS.MusicVolume", original);
            }
            var sfx = canvas.GetComponent<SfxDirector>();
            Assert.That(sfx.Library, Is.Not.Null);
            foreach (SfxCue cue in System.Enum.GetValues(typeof(SfxCue)))
                Assert.That(sfx.Library.Clip(cue), Is.Not.Null, "Missing SFX clip: " + cue);
            var effectsSlider = MenuPage(menu, "Options").Find("SfxVolume/Slider").GetComponent<Slider>();
            var originalSfx = PlayerPrefs.GetFloat(SfxDirector.VolumeKey, 0.7f);
            try
            {
                effectsSlider.value = 0.6f;
                Assert.That(sfx.Volume, Is.EqualTo(0.6f).Within(0.001f));
                var played = sfx.PlayedCount;
                Assert.That(sfx.Play(SfxCue.CardTap), Is.True);
                Assert.That(sfx.PlayedCount, Is.EqualTo(played + 1));
                effectsSlider.value = 0;
                Assert.That(sfx.Play(SfxCue.CardTap), Is.False, "SFX mute must stop new cues.");
            }
            finally
            {
                effectsSlider.value = originalSfx;
                PlayerPrefs.SetFloat(SfxDirector.VolumeKey, originalSfx);
            }
            Assert.That(source.clip, Is.EqualTo(originalClip));
            Assert.That(canvas.GetComponents<AudioSource>().Length, Is.EqualTo(1));
            Click(MenuPage(menu, "Options").Find("BackButton").GetComponent<Button>());
            Assert.That(presentation.CurrentPage, Is.EqualTo(MainMenuPresentation.Page.Home));
        }

        [Test]
        public void GameplayControlsHaveSceneReferences()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var rps = canvas.GetComponent<RpsView>();
            var fish = canvas.GetComponent<FishCardView>();
            var slap = canvas.GetComponent<MatchStatusView>();
            Assert.That(rps, Is.Not.Null);
            Assert.That(fish, Is.Not.Null);
            Assert.That(slap, Is.Not.Null);
            Assert.That(Field<Button[]>(rps, "cardButtons").Length, Is.EqualTo(3));
            Assert.That(Field<Button>(rps, "continueButton"), Is.Not.Null);
            foreach (var field in new[] { "boostButton", "debuffButton", "pufferSelfButton", "pufferOpponentButton" })
                Assert.That(Field<Button>(fish, field), Is.Not.Null, field);
            Assert.That(Field<Button[]>(slap, "leftButtons").Length, Is.EqualTo(3));
            Assert.That(Field<Button[]>(slap, "rightButtons").Length, Is.EqualTo(3));
            foreach (var field in new[] { "lockButton", "continueButton", "newMatchButton", "menuButton" })
                Assert.That(Field<Button>(slap, field), Is.Not.Null, field);
            var boardRoot = canvas.transform.Find("GameplayBoard");
            Assert.That(boardRoot.Find("Actions").GetSiblingIndex(),
                Is.GreaterThan(boardRoot.Find("PlayerFishViewport").GetSiblingIndex()),
                "The scroll viewport otherwise intercepts clicks on Boost.");
        }

        [Test]
        public void ThreeBaseRpsFacesAndFishArtworkAreMapped()
        {
            var board = Object.FindFirstObjectByType<GameplayBoardView>();
            Assert.That(board, Is.Not.Null);
            var library = board.Library;
            Assert.That(library, Is.Not.Null);
            Assert.That(library.board.completeBoard, Is.Not.Null);
            Assert.That(library.backgrounds.gameplay, Is.Not.Null);
            Assert.That(library.slapRound.background, Is.Not.Null);
            Assert.That(library.rpsCards.cardBack, Is.Not.Null);
            Assert.That(library.fishCards.cardBack, Is.Not.Null);
            Assert.That(library.rpsCards.rock, Is.Not.Null);
            Assert.That(library.rpsCards.paper, Is.Not.Null);
            Assert.That(library.rpsCards.scissors, Is.Not.Null);
            foreach (var card in new[] { library.fishCards.tilapia, library.fishCards.mackerel,
                library.fishCards.tuna, library.fishCards.squid, library.fishCards.pufferfish,
                library.fishCards.goldenTilapia, library.fishCards.inkSquid,
                library.fishCards.whale, library.fishCards.wildSnake })
                Assert.That(card.completeCard, Is.Not.Null);
        }

        [Test]
        public void FinalBoardUsesApprovedRegionsAndPublicWeightMeters()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var board = canvas.GetComponent<GameplayBoardView>();
            var root = canvas.transform.Find("GameplayBoard");
            var collectionButton = root.Find("FishCollectionButton").GetComponent<Button>();
            var collectionState = typeof(GameplayBoardView).GetField("collectionOpen",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(collectionState, Is.Not.Null);
            Assert.That((bool)collectionState.GetValue(board), Is.True);
            collectionButton.onClick.Invoke();
            Assert.That((bool)collectionState.GetValue(board), Is.False);
            collectionButton.onClick.Invoke();
            Assert.That((bool)collectionState.GetValue(board), Is.True);
            Assert.That(root.Find("PondBoard").GetComponent<Image>().sprite,
                Is.EqualTo(board.Library.backgrounds.gameplay));
            Assert.That(root.Find("OpponentHudBand").GetComponent<RectTransform>().anchorMin,
                Is.EqualTo(Vector2.one));
            Assert.That(root.Find("PlayerHudBand").GetComponent<RectTransform>().anchorMin,
                Is.EqualTo(Vector2.zero));
            Assert.That(((RectTransform)root.Find("FishDeck")).anchorMin.x, Is.LessThan(0.5f));
            Assert.That(((RectTransform)root.Find("CatDealer")).anchoredPosition.x, Is.GreaterThan(0f));
            Assert.That(((RectTransform)root.Find("HiddenFish1")), Is.Null);
            var updateFish = typeof(GameplayBoardView).GetMethod("UpdateFish",
                BindingFlags.Instance | BindingFlags.NonPublic);
            updateFish.Invoke(board, new object[] { new FishCardInstance[0], 3 });
            Assert.That(((RectTransform)root.Find("HiddenFish1")).anchorMin.x, Is.LessThan(0.5f));
            Assert.That(((RectTransform)root.Find("PlayerFishViewport")).anchorMin.y, Is.EqualTo(0));
            var updateHand = typeof(GameplayBoardView).GetMethod("UpdateHand",
                BindingFlags.Instance | BindingFlags.NonPublic);
            updateHand.Invoke(board, new object[] {
                new[] { new RpsCard(1, RpsSymbol.Rock, RpsMaterial.Gold),
                    new RpsCard(2, RpsSymbol.Paper, RpsMaterial.Iron),
                    new RpsCard(3, RpsSymbol.Scissors, RpsMaterial.Copper) }, 1 });
            var centerHand = (RectTransform)root.Find("Card2");
            var fishViewport = (RectTransform)root.Find("PlayerFishViewport");
            Assert.That(centerHand.anchoredPosition.y + centerHand.rect.height,
                Is.LessThanOrEqualTo(fishViewport.anchoredPosition.y + 2),
                "The scrolling Fish collection must not intercept the RPS hand.");
            var meters = root.Find("SlapWeightMeters");
            Assert.That(meters.Find("PlayerTrack/PlayerWaterWell/PlayerFill"), Is.Not.Null);
            Assert.That(meters.Find("OpponentTrack/OpponentWaterWell/OpponentFill"), Is.Not.Null);
            var update = typeof(GameplayBoardView).GetMethod("UpdateMeters",
                BindingFlags.Instance | BindingFlags.NonPublic);
            update.Invoke(board, new object[] { 9, 6 });
            // The left panel now shows how many Fish cards each side holds (the kg gauges live in the corner bars).
            Assert.That(meters.Find("PlayerWeight").GetComponent<Text>().text, Is.EqualTo("9"));
            Assert.That(meters.Find("OpponentWeight").GetComponent<Text>().text, Is.EqualTo("6"));
            update.Invoke(board, new object[] { 3, 6 });
            Assert.That(meters.Find("PlayerWeight").GetComponent<Text>().text, Is.EqualTo("3"));
            Assert.That(root.Find("PondFishShadows").GetComponentsInChildren<Image>(true).Length,
                Is.GreaterThanOrEqualTo(6), "Pond ambience: swimmers, caustics and bubbles.");
            foreach (var shadow in root.Find("PondFishShadows").GetComponentsInChildren<Image>(true))
                Assert.That(shadow.raycastTarget, Is.False);
        }

        [Test]
        public void EveryRpsCombinationUsesItsBaseFaceAndMaterialBand()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var board = canvas.GetComponent<GameplayBoardView>();
            var root = canvas.transform.Find("GameplayBoard");
            var updateHand = typeof(GameplayBoardView).GetMethod("UpdateHand",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var id = 1;
            foreach (RpsMaterial material in System.Enum.GetValues(typeof(RpsMaterial)))
            {
                var cards = new[] { new RpsCard(id++, RpsSymbol.Rock, material),
                    new RpsCard(id++, RpsSymbol.Paper, material),
                    new RpsCard(id++, RpsSymbol.Scissors, material) };
                updateHand.Invoke(board, new object[] { cards, 1 });
                for (var i = 0; i < cards.Length; i++)
                {
                    var visual = root.Find("Card" + (i + 1));
                    var expected = cards[i].Symbol == RpsSymbol.Rock ? board.Library.rpsCards.rock :
                        cards[i].Symbol == RpsSymbol.Paper ? board.Library.rpsCards.paper :
                        board.Library.rpsCards.scissors;
                    var theme = DockUiStyle.Theme;
                    if (theme.rpsCardFace != null && theme.pawRock != null)
                    {
                        // R4 cards: shared face plus a per-symbol paw, with live text on top.
                        Assert.That(visual.GetComponent<Image>().sprite, Is.EqualTo(theme.rpsCardFace),
                            cards[i].ToString());
                        var paw = visual.Find("PawArt").GetComponent<Image>().sprite;
                        Assert.That(paw, Is.EqualTo(cards[i].Symbol == RpsSymbol.Rock ? theme.pawRock :
                            cards[i].Symbol == RpsSymbol.Paper ? theme.pawPaper : theme.pawScissors));
                    }
                    else
                        Assert.That(visual.GetComponent<Image>().sprite, Is.EqualTo(expected),
                            cards[i].ToString());
                    Assert.That(visual.Find("FallbackSymbol").gameObject.activeSelf, Is.False);
                    var presentation = visual.GetComponent<RpsCardVisual>();
                    Assert.That(presentation.MaterialLabel.text,
                        Is.EqualTo(material.ToString().ToUpperInvariant()));
                    Assert.That(visual.Find("SymbolBand/SymbolCue").GetComponent<TextMeshProUGUI>().text,
                        Does.Contain(cards[i].Symbol.ToString().ToUpperInvariant()));
                }
            }

            var types = (FishType[])System.Enum.GetValues(typeof(FishType));
            var fish = new FishCardInstance[types.Length];
            for (var i = 0; i < types.Length; i++)
                fish[i] = new FishCardInstance { Type = types[i], DisplayName = types[i].ToString(),
                    EffectiveWeightKg = 1 };
            var updateFish = typeof(GameplayBoardView).GetMethod("UpdateFish",
                BindingFlags.Instance | BindingFlags.NonPublic);
            updateFish.Invoke(board, new object[] { fish, 3 });
            Assert.That(board.OwnFishShown, Is.EqualTo(9));
            Assert.That(board.OpponentFishShown, Is.EqualTo(3));
            Assert.That(((RectTransform)root.Find("PlayerFishViewport/Content")).rect.width,
                Is.GreaterThan(((RectTransform)root.Find("PlayerFishViewport")).rect.width));
            for (var i = 0; i < types.Length; i++)
            {
                Assert.That(root.Find("PlayerFishViewport/Content/OwnedFish" + (i + 1))
                    .GetComponent<Image>().sprite,
                    Is.Not.Null, types[i].ToString());
                var card = root.Find("PlayerFishViewport/Content/OwnedFish" + (i + 1));
                Assert.That(((RectTransform)card).rect.width, Is.GreaterThanOrEqualTo(60));
                Assert.That(((RectTransform)card).rect.height + 8,
                    Is.LessThan(((RectTransform)root.Find("PlayerFishViewport")).rect.height),
                    "Fish card needs vertical clearance inside its viewport.");
                Assert.That(card.Find("FishNameBand/FishName").GetComponent<TextMeshProUGUI>().text,
                    Does.Contain("1kg"));
                var ability = card.Find("FishAbilityBand");
                Assert.That(ability.gameObject.activeSelf, Is.False, "Small collection cards should not obscure artwork with an effect band.");
                if (i >= 4)
                    Assert.That(ability.Find("FishAbility").GetComponent<TextMeshProUGUI>().text,
                        Is.Not.Empty, types[i].ToString());
            }
            for (var i = 1; i <= 3; i++)
            {
                var hidden = root.Find("HiddenFish" + i);
                Assert.That(hidden.GetComponent<Image>().sprite, Is.EqualTo(board.Library.fishCards.cardBack));
                Assert.That(hidden.GetComponentInChildren<Text>().text, Is.Empty);
            }
            var special = root.Find("PlayerFishViewport/Content/OwnedFish5").GetComponent<CardHover>();
            special.OnPointerEnter(null);
            updateFish.Invoke(board, new object[] { fish, 3 });
            var detail = root.Find("FishDetail");
            Assert.That(detail.gameObject.activeSelf, Is.True);
            Assert.That(detail.Find("FishAbilityBand/FishAbility").GetComponent<TextMeshProUGUI>().text,
                Does.Contain("loses 1 HP"));
            special.OnPointerExit(null);
        }

        [UnityTest]
        public IEnumerator BoardUsesThreePrivateCardsAndPublicCardBacks()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var board = canvas.GetComponent<GameplayBoardView>();
            var menu = canvas.transform.Find("MainMenu");
            Click(MenuPage(menu, "Home").Find("PlayVsBotButton").GetComponent<Button>());
            Click(MenuPage(menu, "Bot").Find("StartBotMatchButton").GetComponent<Button>());
            var game = Object.FindFirstObjectByType<MatchFlowController>();
            for (var frame = 0; frame < 180 &&
                (game == null || !game.IsSpawned || game.LocalHand.Length != 3); frame++) yield return null;
            yield return null;
            Assert.That(game.LocalHand.Length, Is.EqualTo(3));
            Assert.That(board.OpponentHandShown, Is.EqualTo(game.ClientLocked ? 2 : 3));
            var root = canvas.transform.Find("GameplayBoard");
            Assert.That(root.gameObject.activeSelf, Is.True);
            AssertDealerHoldsRpsDeck(root, board);
            Assert.That(root.Find("FishDeck/CardLayer4").GetComponent<Image>().sprite,
                Is.EqualTo(board.Library.fishCards.cardBack));
            for (var i = 1; i <= 3; i++)
            {
                if (i <= board.OpponentHandShown)
                    Assert.That(root.Find("OpponentRps" + i).GetComponent<Image>().sprite,
                        Is.EqualTo(board.Library.rpsCards.cardBack));
                Assert.That(root.Find("Card" + i).GetComponent<Button>().interactable, Is.True);
            }
            yield return new WaitForSecondsRealtime(0.4f); // the hand fan eases in after the deal
            Assert.That(root.Find("Card1").localRotation.eulerAngles.z, Is.Not.EqualTo(0));
            Assert.That(root.Find("Card2").localRotation.eulerAngles.z, Is.EqualTo(0).Within(0.01f));
            Assert.That(root.Find("Card3").localRotation.eulerAngles.z, Is.Not.EqualTo(0));
            Assert.That(root.Find("YourReveal").gameObject.activeSelf, Is.False);
            // The opponent's chosen card may already rest face-down in the pond centre (the bot locks first).
            Click(root.Find("Card2").GetComponent<Button>());
            for (var frame = 0; frame < 180 && !game.HostLocked; frame++) yield return null;
            yield return null;
            Assert.That(game.HostLocked, Is.True, "The server must accept the card before it leaves the hand.");
            for (var frame = 0; frame < 10 && root.Find("Card2").gameObject.activeSelf;
                frame++) yield return null;
            Assert.That(root.Find("Card2").gameObject.activeSelf, Is.False,
                "The accepted card should leave the visible hand.");
            var visibleCards = 0;
            for (var i = 1; i <= 3; i++)
                if (root.Find("Card" + i).gameObject.activeSelf) visibleCards++;
            Assert.That(visibleCards, Is.EqualTo(2));
            Assert.That(board.OpponentHandShown, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator ChangingCatalogSpriteUpdatesRenderedCardBack()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            Click(MenuPage(menu, "Home").Find("PlayVsBotButton").GetComponent<Button>());
            Click(MenuPage(menu, "Bot").Find("StartBotMatchButton").GetComponent<Button>());
            var board = canvas.GetComponent<GameplayBoardView>();
            var game = Object.FindFirstObjectByType<MatchFlowController>();
            for (var frame = 0; frame < 180 &&
                (game == null || !game.IsSpawned || board.OpponentHandShown < 2); frame++) yield return null;
            yield return null;
            Assert.That(board.OpponentHandShown, Is.EqualTo(game.ClientLocked ? 2 : 3));
            var original = board.Library.rpsCards.cardBack;
            try
            {
                board.Library.rpsCards.cardBack = board.Library.fishCards.cardBack;
                yield return null;
                Assert.That(canvas.transform.Find("GameplayBoard/OpponentRps1").GetComponent<Image>().sprite,
                    Is.EqualTo(board.Library.fishCards.cardBack));
            }
            finally
            {
                board.Library.rpsCards.cardBack = original;
            }
        }

        [UnityTest]
        public IEnumerator HostAndDisconnectButtonsChangeScreens()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            var session = canvas.transform.Find("ConnectedSession");
            Click(MenuPage(menu, "Home").Find("MultiplayerButton").GetComponent<Button>());
            Click(MenuPage(menu, "Multiplayer").Find("HostButton").GetComponent<Button>());
            for (var frame = 0; frame < 120 && !session.gameObject.activeSelf; frame++) yield return null;
            Assert.That(session.gameObject.activeSelf, Is.True);
            Assert.That(menu.gameObject.activeSelf, Is.False);
            Assert.That(NetworkManager.Singleton.IsHost, Is.True);
            Assert.That(session.Find("ConnectedPlayers").GetComponent<Text>().text,
                Does.StartWith("Connected Players:"));
            for (var frame = 0; frame < 10; frame++) yield return null;
            Assert.That(session.Find("RpsTurn").GetComponent<Text>().text,
                Is.EqualTo("Match starts when both players connect"));
            var fish = canvas.transform.Find("FishPanel");
            Assert.That(fish.Find("Player1Fish").GetComponent<Text>().text, Does.Contain("HP 3/3"));
            Assert.That(fish.Find("Player2Fish").GetComponent<Text>().text, Does.Contain("HP 3/3"));
            Click(canvas.transform.Find("GameplayBoard/DisconnectButton").GetComponent<Button>());
            for (var frame = 0; frame < 120 && !menu.gameObject.activeSelf; frame++) yield return null;
            Assert.That(menu.gameObject.activeSelf, Is.True);
            Assert.That(menu.GetComponent<MainMenuPresentation>().CurrentPage,
                Is.EqualTo(MainMenuPresentation.Page.Home));
            Assert.That(Object.FindFirstObjectByType<SessionController>(), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator BotMatchCompletesAndCanRestartWithoutSecondClient()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            Click(MenuPage(menu, "Home").Find("PlayVsBotButton").GetComponent<Button>());
            var botPanel = MenuPage(menu, "Bot");
            Assert.That(botPanel.Find("BotHeading").GetComponent<Text>().text, Is.EqualTo("PLAYER VS BOT"));
            var view = canvas.GetComponent<PlaytestView>();
            var source = canvas.GetComponent<AudioSource>();
            Assert.That(source, Is.Not.Null);
            Assert.That(source.clip.name, Is.EqualTo("Menu_BGM"));
            Assert.That(MenuPage(menu, "Options").Find("MusicVolume/Slider").GetComponent<Slider>(),
                Is.Not.Null);
            Click(botPanel.Find("BotDifficultyRow/BotEasyButton").GetComponent<Button>());
            Assert.That(view.SelectedDifficulty, Is.EqualTo(BotDifficulty.Easy));
            Click(botPanel.Find("BotDifficultyRow/BotHardButton").GetComponent<Button>());
            Assert.That(view.SelectedDifficulty, Is.EqualTo(BotDifficulty.Hard));
            Click(botPanel.Find("BotDifficultyRow/BotNormalButton").GetComponent<Button>());
            Assert.That(view.SelectedDifficulty, Is.EqualTo(BotDifficulty.Normal));
            Click(botPanel.Find("StartBotMatchButton").GetComponent<Button>());
            var sessionController = Object.FindFirstObjectByType<SessionController>();
            var game = Object.FindFirstObjectByType<MatchFlowController>();
            for (var frame = 0; frame < 180 && !game.IsSpawned; frame++) yield return null;
            Assert.That(game.IsSpawned, Is.True);
            Assert.That(sessionController.IsBotMatch, Is.True);
            Assert.That(sessionController.SelectedBotDifficulty, Is.EqualTo(BotDifficulty.Normal));
            Assert.That(NetworkManager.Singleton.ConnectedClientsIds.Count, Is.EqualTo(1));
            Assert.That(canvas.transform.Find("ConnectedSession/Role").GetComponent<Text>().text,
                Is.EqualTo("Vs Bot"));
            for (var frame = 0; frame < 180 && source.clip.name != "InGame_BGM"; frame++)
                yield return new WaitForSecondsRealtime(0.01f);
            Assert.That(source.clip.name, Is.EqualTo("InGame_BGM"));

            var reveal = typeof(MatchFlowController).GetField("slapRevealSeconds",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(reveal, Is.Not.Null);
            reveal.SetValue(game, 0.05f);
            // The test drives round transitions itself so it can inspect the KO notice first.
            typeof(MatchFlowController).GetField("roundCompleteSeconds",
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(game, 60f);
            var lastRpsContinue = -1;
            var lastSlapContinue = -1;
            var lastRoundContinue = -1;
            var deadline = Time.realtimeSinceStartup + 180f;
            var previousPhase = game.Phase;
            var previousTurn = game.TurnId;
            var previousRound = game.MatchPublic.Round;
            var unchangedFrames = 0;
            var slapMusicSeen = false;
            var normalMusicRestored = false;
            var rpsRevealSeen = false;
            var pondPickSeen = false;
            var collectionToggleChecked = false;
            var koFeedbackVerified = false;
            var sourceCount = 0;
            var boardRoot = canvas.transform.Find("GameplayBoard");
            for (var frame = 0; frame < 100000 && Time.realtimeSinceStartup < deadline &&
                game.Phase != RpsPhase.MatchComplete; frame++)
            {
                if (!collectionToggleChecked && game.Phase == RpsPhase.RPSSelection &&
                    game.LocalFish.Cards.Length > 0)
                {
                    var collectionButton = boardRoot.Find("FishCollectionButton").GetComponent<Button>();
                    if (collectionButton.gameObject.activeSelf)
                    {
                        var viewport = boardRoot.Find("PlayerFishViewport");
                        Assert.That(viewport.gameObject.activeSelf, Is.True,
                            "Caught Fish should be visible by default.");
                        Click(collectionButton);
                        yield return null;
                        Assert.That(viewport.gameObject.activeSelf, Is.False);
                        Click(collectionButton);
                        yield return null;
                        Assert.That(viewport.gameObject.activeSelf, Is.True);
                        collectionToggleChecked = true;
                    }
                }
                if (game.Phase == RpsPhase.RPSResult && game.Result.Resolved &&
                    boardRoot.Find("YourReveal").gameObject.activeSelf &&
                    boardRoot.Find("OpponentReveal").gameObject.activeSelf)
                {
                    Assert.That(boardRoot.Find("YourReveal").GetComponent<Image>().sprite,
                        Is.Not.Null);
                    Assert.That(boardRoot.Find("OpponentReveal").GetComponent<Image>().sprite,
                        Is.Not.Null);
                    for (var slot = 1; slot <= 8; slot++)
                    {
                        var pond = boardRoot.Find("PondFishCard" + slot).GetComponent<Button>();
                        Assert.That(pond.gameObject.activeSelf, Is.True, "RPS results must keep the pond visible.");
                        Assert.That(pond.interactable, Is.False);
                        Assert.That(((RectTransform)pond.transform).rect.width, Is.LessThanOrEqualTo(70));
                    }
                    Assert.That(boardRoot.Find("RpsFocusShade").GetComponent<Image>().raycastTarget, Is.False);
                    rpsRevealSeen = true;
                }
                if (!pondPickSeen && game.Phase == RpsPhase.FishPick && game.PondPicker == 1)
                {
                    // The network phase can advance before the board's next UI refresh.
                    if (!boardRoot.Find("PondFishCard1").GetComponent<Button>().interactable)
                    {
                        yield return null;
                        continue;
                    }
                    var back = boardRoot.Find("PondFishCard1").GetComponent<Image>().sprite;
                    Assert.That(back, Is.Not.Null);
                    for (var slot = 0; slot < game.PondSlots; slot++)
                    {
                        // A card the rival already took is gone until the pond refills it.
                        if ((game.PondAvailableMask & (1 << slot)) == 0) continue;
                        var button = boardRoot.Find("PondFishCard" + (slot + 1)).GetComponent<Button>();
                        Assert.That(button.gameObject.activeInHierarchy, Is.True);
                        Assert.That(button.interactable, Is.True);
                        Assert.That(button.GetComponent<Image>().sprite, Is.SameAs(back));
                    }
                    pondPickSeen = true;
                }
                if (source.clip != null && source.clip.name == "Slap_round_BGM") slapMusicSeen = true;
                if (!koFeedbackVerified && game.Phase == RpsPhase.RoundComplete &&
                    game.MatchPublic.Slap.Resolved && game.MatchPublic.Slap.DefenderHp == 0)
                {
                    var slapOverlay = canvas.transform.Find("Phase4Overlay");
                    var koLabel = slapOverlay.Find("MatchContent/StrikeFeedback").GetComponent<Text>();
                    var koFlash = slapOverlay.Find("FisherCatStage/ImpactFlash").GetComponent<Image>();
                    var koDeadline = Time.realtimeSinceStartup + 8f;
                    while (Time.realtimeSinceStartup < koDeadline &&
                        (koLabel.text != "KO!" || koFlash.color.a >= 0.02f)) yield return null;
                    Assert.That(koLabel.text,
                        Is.EqualTo("KO!"), "KO feedback must remain visible through RoundComplete.");
                    Assert.That(koFlash.color.a,
                        Is.LessThan(0.02f), "The KO flash must fade so it does not obscure the result.");
                    koFeedbackVerified = true;
                }
                if (slapMusicSeen && !normalMusicRestored && game.Phase == RpsPhase.RPSSelection)
                {
                    yield return new WaitForSecondsRealtime(0.8f);
                    Assert.That(source.clip.name, Is.EqualTo("InGame_BGM"),
                        "Normal gameplay did not restore its music after Slap.");
                    normalMusicRestored = true;
                }
                sourceCount = Mathf.Max(sourceCount, canvas.GetComponents<AudioSource>().Length);
                if (game.Phase == previousPhase && game.TurnId == previousTurn &&
                    game.MatchPublic.Round == previousRound)
                    unchangedFrames++;
                else
                {
                    previousPhase = game.Phase;
                    previousTurn = game.TurnId;
                    previousRound = game.MatchPublic.Round;
                    unchangedFrames = 0;
                }
                Assert.That(unchangedFrames, Is.LessThan(3000), "Bot match stalled: phase=" + game.Phase +
                    " turn=" + game.TurnId + " round=" + game.MatchPublic.Round +
                    " rejection=" + game.LastRejection + " hostLocked=" + game.HostLocked +
                    " botLocked=" + game.ClientLocked + " isClient=" + game.IsClient +
                    " listening=" + NetworkManager.Singleton.IsListening);
                if (!slapMusicSeen && game.Phase == RpsPhase.SlapPatternSelection)
                {
                    var musicDeadline = Time.realtimeSinceStartup + 2f;
                    while (Time.realtimeSinceStartup < musicDeadline &&
                        (source.clip == null || source.clip.name != "Slap_round_BGM"))
                        yield return null;
                    slapMusicSeen = source.clip != null && source.clip.name == "Slap_round_BGM";
                }
                switch (game.Phase)
                {
                    case RpsPhase.RPSSelection when !game.HostLocked && game.LocalHand.Length == 3:
                        game.SubmitCard(game.LocalHand[frame % 3].Id, game.TurnId);
                        break;
                    // Results advance on their own; wait for the board reveal to be seen first.
                    case RpsPhase.RPSResult when lastRpsContinue != game.TurnId && rpsRevealSeen:
                        lastRpsContinue = game.TurnId;
                        game.Continue(lastRpsContinue);
                        break;
                    case RpsPhase.BuffDecision when game.Result.Winner == 1:
                        game.ChooseBuff(BuffChoice.Boost, game.TurnId);
                        break;
                    case RpsPhase.FishPick when game.PondPicker == 1:
                        for (var slot = 0; slot < game.PondSlots; slot++)
                            if ((game.PondAvailableMask & (1 << slot)) != 0)
                            {
                                game.PickFish(slot, game.TurnId);
                                break;
                            }
                        break;
                    case RpsPhase.FishResolution when game.FishPublic.PendingPufferOwner == 1:
                        game.ChoosePufferRecipient(2, game.TurnId);
                        break;
                    case RpsPhase.SlapPatternSelection when !game.MatchPublic.Player1Locked:
                        game.SubmitSlap(game.MatchPublic.SlapId, 0, 1, 0);
                        break;
                    case RpsPhase.SlapResult when lastSlapContinue != game.MatchPublic.SlapId:
                        lastSlapContinue = game.MatchPublic.SlapId;
                        game.ContinueSlap(lastSlapContinue);
                        break;
                    case RpsPhase.RoundComplete when game.MatchPublic.MatchWinner == 0 &&
                        lastRoundContinue != game.MatchPublic.Round:
                        lastRoundContinue = game.MatchPublic.Round;
                        game.ContinueRound(lastRoundContinue);
                        break;
                }
                yield return new WaitForSecondsRealtime(0.002f);
            }
            Assert.That(game.Phase, Is.EqualTo(RpsPhase.MatchComplete),
                "Bot match did not reach a best-of-three terminal state.");
            Assert.That(game.MatchPublic.MatchWinner, Is.InRange(1, 2));
            Assert.That(slapMusicSeen, Is.True, "Slap phase did not switch music.");
            Assert.That(koFeedbackVerified, Is.True, "No knockout UI was verified in the bot match.");
            Assert.That(rpsRevealSeen, Is.True, "No authoritative RPS board reveal was shown.");
            Assert.That(pondPickSeen, Is.True, "No interactive mystery pond was shown.");
            Assert.That(game.PondRefillSignal, Is.GreaterThan(0), "Pond cards never refilled.");
            // A picked card is replaced after a delay, so at most the two just-taken slots may still be pending.
            var presentBits = 0;
            for (var bit = 0; bit < 8; bit++) if ((game.PondAvailableMask & (1 << bit)) != 0) presentBits++;
            Assert.That(presentBits, Is.GreaterThanOrEqualTo(6), "Pond slots did not refill after the delay.");
            Assert.That(boardRoot.Find("CatDealer/DealerSticker") != null ||
                boardRoot.Find("CatDealer/DealerCat").GetComponent<FisherCatAnimator>().IsDealer, Is.True,
                "The dealer cat should handle the RPS deck.");
            Assert.That(normalMusicRestored, Is.True, "No post-Slap gameplay music was verified.");
            Assert.That(sourceCount, Is.EqualTo(1), "Duplicate music sources were created.");
            Assert.That(game.MatchPublic.Player1Wins + game.MatchPublic.Player2Wins, Is.InRange(2, 3));
            Assert.That(NetworkManager.Singleton.ConnectedClientsIds.Count, Is.EqualTo(1));
            var resultView = canvas.GetComponent<MatchResultPresentation>();
            for (var frame = 0; frame < 500 && !resultView.IsShowing; frame++)
                yield return new WaitForSecondsRealtime(0.02f);
            Assert.That(resultView.IsShowing, Is.True, "Final result overlay did not appear.");
            Assert.That(resultView.DisplayedCatPlayer, Is.EqualTo(1));
            var finalPanel = canvas.transform.Find("FinalMatchResult/ResultPanel");
            Assert.That(finalPanel.Find("ResultTitle").GetComponent<TextMeshProUGUI>().text,
                Is.EqualTo(resultView.IsVictory ? "VICTORY!" : "DEFEAT"));
            Assert.That(finalPanel.Find("ResultCatStage/LocalResultCat")
                .GetComponent<FisherCatAnimator>().IsResultPose, Is.True);
            Assert.That(finalPanel.Find("ResultActions/PlayAgain").GetComponent<Button>().interactable,
                Is.True);
            Click(finalPanel.Find("ResultActions/PlayAgain").GetComponent<Button>());
            for (var frame = 0; frame < 120 && game.Phase != RpsPhase.RPSSelection; frame++) yield return null;
            Assert.That(game.Phase, Is.EqualTo(RpsPhase.RPSSelection));
            Assert.That(game.MatchPublic.Round, Is.EqualTo(1));
            Assert.That(game.MatchPublic.Player1Wins + game.MatchPublic.Player2Wins, Is.Zero);
            for (var frame = 0; frame < 120 && resultView.IsShowing; frame++) yield return null;
            Assert.That(resultView.IsShowing, Is.False);
            Assert.That(sessionController.SelectedBotDifficulty, Is.EqualTo(BotDifficulty.Normal));
            sessionController.Disconnect();
            for (var frame = 0; frame < 120 && !menu.gameObject.activeSelf; frame++) yield return null;
            Assert.That(menu.gameObject.activeSelf, Is.True);
            for (var frame = 0; frame < 180 && source.clip.name != "Menu_BGM"; frame++)
                yield return new WaitForSecondsRealtime(0.01f);
            Assert.That(source.clip.name, Is.EqualTo("Menu_BGM"));
        }

        private static T Field<T>(object target, string name) where T : class
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            return field.GetValue(target) as T;
        }

        private static Transform MenuPage(Transform menu, string name) =>
            menu.Find("MenuShell/MenuContent/" + name + "Panel");

        private static void Click(Button button)
        {
            Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True);
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left
            };
            Assert.That(ExecuteEvents.Execute<IPointerClickHandler>(button.gameObject, data,
                ExecuteEvents.pointerClickHandler), Is.True);
        }
    }
}
