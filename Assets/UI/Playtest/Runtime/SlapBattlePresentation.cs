using System.Collections.Generic;
using CatFishSlap.Art;
using CatFishSlap.Phase2;
using CatFishSlap.Phase4;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // View of the existing networked Slap state. All input stays on MatchStatusView.
    public sealed class SlapBattlePresentation : MonoBehaviour
    {
        private GameVisualLibrary art;
        private MatchFlowController match;
        private RectTransform overlay;
        private RectTransform backgroundRect, stage, content;
        private Image topPanel, infoPanel, choicePanel, hpPanel1, hpPanel2, resultPanel, feedbackPanel;
        private Vector2 lastDockSize;
        private FisherCatAnimator cat1, cat2;
        private Text hp1, hp2, timer, roles, strike, feedback;
        private DockHealthRow hearts1, hearts2;
        private Image burst, slash;
        private float slashUntil;
        private PooledUiBurst strikeBurst;
        private PvfxEffectPlayer pvfx;
        private SfxDirector sfx;
        private int slapId = -1, queuedThrough;
        private readonly Queue<int> strikes = new Queue<int>();
        private float nextPoseAt, feedbackUntil;
        private float knockoutStarted = -1;
        private RectTransform actions;
        private float actionCanvasWidth = -1, actionWidth = -1;
        private bool resultSuppressed;
        public bool ReadyForFinalResult => strikes.Count == 0 &&
            (match != null && match.MatchPublic.Slap.Resolved &&
             match.MatchPublic.Slap.DefenderHp == 0
                ? knockoutStarted >= 0 && Time.unscaledTime >= knockoutStarted + 0.75f
                : Time.unscaledTime >= nextPoseAt + 0.45f);

        public void SuppressForFinalResult(bool suppress)
        {
            if (resultSuppressed == suppress) return;
            resultSuppressed = suppress;
            strikes.Clear();
            queuedThrough = 0;
            slapId = -1;
            nextPoseAt = 0;
            if (cat1 != null) cat1.Idle();
            if (cat2 != null) cat2.Idle();
            if (feedback != null) feedback.text = string.Empty;
            if (burst != null) burst.color = Color.clear;
            if (slash != null) slash.color = Color.clear;
            StopAllCoroutines();
            strikeBurst?.ResetEffect(); pvfx?.ResetEffects();
        }

        public void Initialize(GameVisualLibrary library)
        {
            art = library;
            sfx = GetComponent<SfxDirector>();
            match = FindFirstObjectByType<MatchFlowController>();
            var canvas = GetComponent<Canvas>();
            overlay = canvas == null ? null : canvas.transform.Find("Phase4Overlay") as RectTransform;
            if (overlay == null || match == null || art.slapRound.fisherCat1 == null ||
                art.slapRound.fisherCat2 == null)
            {
                Debug.LogError("[CFS-SLAP-UI] Slap overlay, match, or Fisher Cat prefab missing.");
                enabled = false;
                return;
            }
            Build();
        }

        private void Build()
        {
            var background = Shape(overlay, "DockBackground", new Color(0.025f, 0.19f, 0.24f));
            backgroundRect = background.rectTransform;
            background.transform.SetAsFirstSibling();
            background.sprite = art.slapRound.background;
            if (background.sprite != null) background.color = Color.white;
            background.preserveAspect = false;
            stage = new GameObject("FisherCatStage", typeof(RectTransform)).GetComponent<RectTransform>();
            stage.SetParent(overlay, false);
            Stretch(stage);
            stage.SetSiblingIndex(1);
            cat1 = Instantiate(art.slapRound.fisherCat1, stage).GetComponent<FisherCatAnimator>();
            cat2 = Instantiate(art.slapRound.fisherCat2, stage).GetComponent<FisherCatAnimator>();
            cat1.name = "Player1_FisherCat1";
            cat2.name = "Player2_FisherCat2";
            LayoutDock();
            cat1.SetFacing(false);
            cat2.SetFacing(true);
            if (art.slapRound.fishWeapons != null && art.slapRound.fishWeapons.Length >= 2)
            {
                cat1.SetWeapon(art.slapRound.fishWeapons[0]);
                cat2.SetWeapon(art.slapRound.fishWeapons[1]);
            }
            content = overlay.Find("MatchContent") as RectTransform;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout != null) layout.enabled = false;
            Stretch(content);
            topPanel = ShapeAt(content, "SlapTopPanel", Color.white, 0, 300, 700, 116);
            DockUiStyle.Banner(topPanel);
            topPanel.transform.SetAsFirstSibling();
            choicePanel = ShapeAt(content, "DirectionPanel", Color.white, 0, -210, 410, 210);
            DockUiStyle.Panel(choicePanel);
            choicePanel.transform.SetSiblingIndex(content.Find("PatternControls").GetSiblingIndex());
            Place(content.Find("PatternControls") as RectTransform, 0, -210, 390, 162);
            var patternLayout = content.Find("PatternControls").GetComponent<VerticalLayoutGroup>();
            if (patternLayout != null) patternLayout.enabled = false;
            for (var i = 1; i <= 3; i++)
            {
                var tile = content.Find("PatternControls/Slap" + i) as RectTransform;
                var rowLayout = tile.GetComponent<HorizontalLayoutGroup>();
                if (rowLayout != null) rowLayout.enabled = false;
                var tileImage = tile.gameObject.AddComponent<Image>();
                tileImage.sprite = DockUiStyle.TileSprite;
                tileImage.type = Image.Type.Sliced;
                tileImage.pixelsPerUnitMultiplier = 18f;
                var left = tile.Find("Left") as RectTransform;
                var right = tile.Find("Right") as RectTransform;
                left.GetComponentInChildren<Text>().text = "←";
                right.GetComponentInChildren<Text>().text = "→";
            }
            for (var i = 1; i <= 3; i++)
            {
                var marker = content.Find("PatternControls/Slap" + i + "/Index").GetComponent<Text>();
                marker.text = i.ToString();
                marker.fontStyle = FontStyle.Bold;
                marker.fontSize = 17;
                marker.alignment = TextAnchor.MiddleCenter;
                var outline = marker.gameObject.GetComponent<Outline>();
                if (outline == null) outline = marker.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.01f, 0.07f, 0.12f, 0.98f);
                outline.effectDistance = new Vector2(2, -2);
            }
            foreach (var button in content.Find("PatternControls").GetComponentsInChildren<Button>(true))
            {
                DockUiStyle.Button(button, new Color(0.15f, 0.72f, 0.70f));
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.fontStyle = FontStyle.Bold;
                    label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    label.fontSize = 30;
                    label.resizeTextForBestFit = false;
                    label.alignment = TextAnchor.MiddleCenter;
                    label.color = new Color(1f, 0.97f, 0.82f);
                    var labelRect = (RectTransform)label.transform;
                    Stretch(labelRect);
                }
                button.onClick.AddListener(() => sfx?.Play(SfxCue.CardTap, 0.43f));
            }
            Place(content.Find("PatternPreview") as RectTransform, 0, 110, 390, 32);
            Place(content.Find("LockPattern") as RectTransform, -270, -297, 205, 44);
            var lockButton = content.Find("LockPattern").GetComponent<Button>();
            DockUiStyle.Button(lockButton, new Color(0.15f, 0.72f, 0.70f));
            DockUiStyle.Typography(lockButton.GetComponentInChildren<Text>(true));
            lockButton.onClick.AddListener(() => sfx?.Play(SfxCue.Lock, 0.62f));
            actions = content.Find("Actions") as RectTransform;
            // The scene's layout group keeps its previous child widths when the action
            // row shrinks for selection, leaving Return To Menu off-screen.
            var actionLayout = actions.GetComponent<HorizontalLayoutGroup>();
            if (actionLayout != null) actionLayout.enabled = false;
            foreach (var button in actions.GetComponentsInChildren<Button>(true))
            {
                DockUiStyle.Button(button, button.name == "ReturnToMenu" ?
                    new Color(0.74f, 0.36f, 0.30f) : new Color(0.15f, 0.72f, 0.70f));
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) { label.fontStyle = FontStyle.Bold; label.fontSize = 16;
                    DockUiStyle.Typography(label); }
            }
            LayoutActions(200);
            resultPanel = ShapeAt(content, "SlapResultPanel", Color.white, 0, 180, 440, 146);
            DockUiStyle.Panel(resultPanel);
            resultPanel.transform.SetSiblingIndex(content.Find("SlapResult").GetSiblingIndex());
            var result = content.Find("SlapResult").GetComponent<Text>();
            result.fontSize = 18;
            result.alignment = TextAnchor.MiddleCenter;
            result.color = new Color(1, 0.98f, 0.85f);
            hpPanel1 = ShapeAt(content, "Player1HpPanel", Color.white, -300, 180, 200, 42);
            DockUiStyle.Panel(hpPanel1);
            hp1 = Label(content, "Player1HP", -300, 180, 200, 34, 18);
            hpPanel2 = ShapeAt(content, "Player2HpPanel", Color.white, 300, 180, 200, 42);
            DockUiStyle.Panel(hpPanel2);
            hp2 = Label(content, "Player2HP", 300, 180, 200, 34, 18);
            hearts1 = DockHealthRow.Create(hpPanel1.transform, new Vector2(85, 5));
            hearts2 = DockHealthRow.Create(hpPanel2.transform, new Vector2(85, 5));
            AddPortrait(hpPanel1, art.slapRound.fisherCat1);
            AddPortrait(hpPanel2, art.slapRound.fisherCat2);
            infoPanel = ShapeAt(content, "SlapInfoPanel", Color.white, 0, 175, 365, 150);
            DockUiStyle.Panel(infoPanel);
            infoPanel.transform.SetSiblingIndex(content.Find("PatternPreview").GetSiblingIndex());
            roles = Label(content, "BattleRoles", 0, 180, 360, 32, 19);
            timer = Label(content, "AuthoritativeTimer", 0, 140, 240, 38, 25);
            strike = Label(content, "StrikeProgress", 0, 108, 240, 34, 23);
            var sweepSprite = Resources.Load<Sprite>("VisualEffects/Kenney/slash_02");
            slash = ShapeAt(stage, "StrikeSlash", Color.clear, 0, 0, 440, sweepSprite != null ? 100 : 12);
            slash.sprite = sweepSprite;
            slash.preserveAspect = true;
            slash.transform.localRotation = Quaternion.Euler(0, 0, -24);
            burst = ShapeAt(stage, "ImpactFlash", new Color(1f, 0.85f, 0.23f, 0f), 0, 30, 160, 160);
            burst.sprite = Resources.Load<Sprite>("VisualEffects/Kenney/star_02");
            burst.preserveAspect = true;
            var effectRoot = new GameObject("StrikeParticles", typeof(RectTransform));
            effectRoot.transform.SetParent(stage, false);
            strikeBurst = effectRoot.AddComponent<PooledUiBurst>();
            strikeBurst.Initialize();
            var pvfxRoot = new GameObject("PvfxEffects", typeof(RectTransform));
            pvfxRoot.transform.SetParent(stage, false);
            pvfx = pvfxRoot.AddComponent<PvfxEffectPlayer>();
            pvfx.Initialize();
            feedbackPanel = ShapeAt(content, "StrikeFeedbackPanel", Color.white, 0, 0, 280, 62);
            DockUiStyle.Panel(feedbackPanel);
            feedback = Label(content, "StrikeFeedback", 0, 0, 280, 62, 42);
            feedback.text = string.Empty;
            var headingText = content.Find("Heading").GetComponent<Text>();
            DockUiStyle.Typography(headingText);
            headingText.fontSize = 29;
            headingText.alignment = TextAnchor.MiddleCenter;
            content.Find("Score").GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            content.Find("Status").GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            headingText.fontStyle = FontStyle.Bold;
            content.Find("Score").GetComponent<Text>().fontSize = 18;
            content.Find("Status").GetComponent<Text>().fontSize = 16;
            content.Find("PatternPreview").GetComponent<Text>().fontSize = 16;
            LayoutHud();
            Debug.Log("[CFS-SLAP-UI] Fisher Cat dock battle view ready.");
        }

        private void LateUpdate()
        {
            if (resultSuppressed) return;
            if (match == null || !match.IsSpawned || NetworkManager.Singleton == null ||
                !NetworkManager.Singleton.IsConnectedClient || cat1 == null) return;
            if (overlay.rect.size != lastDockSize) LayoutDock();
            if (slash != null && slashUntil > 0)
            {
                var remaining = Mathf.Clamp01((slashUntil - Time.unscaledTime) / 0.28f);
                slash.color = new Color(0.86f, 1f, 1f, remaining * 0.84f);
                if (remaining <= 0) slashUntil = 0;
            }
            var hasResult = !string.IsNullOrEmpty(content.Find("SlapResult").GetComponent<Text>().text);
            var summaryReady = hasResult && match.MatchPublic.RevealedSteps == 3 &&
                queuedThrough == 3 && strikes.Count == 0 && Time.unscaledTime >= nextPoseAt;
            resultPanel.enabled = summaryReady;
            content.Find("SlapResult").GetComponent<Text>().enabled = summaryReady;
            infoPanel.enabled = !hasResult;
            choicePanel.enabled = match.Phase == RpsPhase.SlapPatternSelection;
            roles.gameObject.SetActive(!hasResult);
            timer.gameObject.SetActive(!hasResult);
            strike.gameObject.SetActive(false);
            content.Find("Status").GetComponent<Text>().enabled = false;
            content.Find("PatternPreview").GetComponent<Text>().enabled = false;
            if (hasResult)
            {
                var result = match.MatchPublic.Slap;
                content.Find("SlapResult").GetComponent<Text>().text =
                    result.Damage == 0 ? "PERFECT BLOCK" : result.Damage + (result.Damage == 1 ? " HIT" : " HITS");
            }
            feedbackPanel.enabled = !string.IsNullOrEmpty(feedback.text);
            var phase = match.Phase;
            LayoutActions(phase == RpsPhase.SlapPatternSelection ? 200 : 430);
            if (phase != RpsPhase.SlapPending && phase != RpsPhase.SlapPatternSelection &&
                phase != RpsPhase.SlapResolution && phase != RpsPhase.SlapResult &&
                phase != RpsPhase.RoundComplete && phase != RpsPhase.MatchComplete) return;
            var state = match.MatchPublic;
            var fish = match.FishPublic;
            if (state.Attacker == 1 || state.Attacker == 2)
            {
                cat1.SetRole(state.Attacker == 1);
                cat2.SetRole(state.Attacker == 2);
            }
            var terminal = phase == RpsPhase.RoundComplete || phase == RpsPhase.MatchComplete;
            var slapKnockout = terminal && state.Slap.Resolved && state.Slap.DefenderHp == 0;
            var local = NetworkManager.Singleton.IsHost ? 1 : 2;
            hearts1.SetHealth(fish.Player1Hp); hearts2.SetHealth(fish.Player2Hp);
            hp1.text = (local == 1 ? "YOU" : "RIVAL");
            hp2.text = (local == 2 ? "YOU" : "RIVAL");
            roles.text = terminal && !slapKnockout ? string.Empty :
                (state.Attacker == local ? "CHOOSE YOUR ATTACK" : "CHOOSE YOUR DEFENCE");
            timer.text = phase == RpsPhase.SlapPatternSelection ?
                (local == 1 ? state.Player1Seconds : state.Player2Seconds) + "s" : string.Empty;
            strike.text = terminal && !slapKnockout ? string.Empty :
                phase == RpsPhase.SlapResolution || phase == RpsPhase.SlapResult || terminal ?
                "STRIKE " + state.RevealedSteps + " / 3" : "THREE STRIKES";
            if (slapId != state.SlapId)
            {
                slapId = state.SlapId;
                queuedThrough = 0;
                strikes.Clear();
                knockoutStarted = -1;
                feedback.text = string.Empty;
                cat1.Idle(); cat2.Idle();
                strikeBurst?.ResetEffect(); pvfx?.ResetEffects();
            }
            if (state.Slap.Resolved && state.Slap.SlapId == state.SlapId &&
                (phase == RpsPhase.SlapResolution || phase == RpsPhase.SlapResult || slapKnockout))
            {
                var revealed = Mathf.Clamp(state.RevealedSteps, 0, 3);
                for (var step = queuedThrough; step < revealed; step++) strikes.Enqueue(step);
                queuedThrough = Mathf.Max(queuedThrough, revealed);
                if (strikes.Count > 0 && Time.unscaledTime >= nextPoseAt)
                    ShowStrike(state, strikes.Dequeue());
            }
            var knockout = slapKnockout && state.RoundWinner != 0;
            // Once shown, keep KO visible while its flash fades and the result pose runs.
            // nextPoseAt is reused for that pose, so it cannot gate the already-started KO.
            var showKnockout = knockout && strikes.Count == 0 &&
                (Time.unscaledTime >= nextPoseAt || knockoutStarted >= 0);
            if (Time.unscaledTime > feedbackUntil && strikes.Count == 0 && !showKnockout)
            {
                feedback.text = string.Empty;
                burst.color = new Color(1, 0.85f, 0.23f, 0);
            }
            if (showKnockout)
            {
                if (knockoutStarted < 0) knockoutStarted = Time.unscaledTime;
                feedback.text = "KO!";
                feedback.color = new Color(1, 0.76f, 0.28f);
                var flash = 0.22f * (1 - Mathf.Clamp01((Time.unscaledTime - knockoutStarted) / 0.7f));
                burst.color = new Color(1, 0.7f, 0.2f, flash);
            }
            if ((phase == RpsPhase.RoundComplete || phase == RpsPhase.MatchComplete) &&
                state.RoundWinner != 0 && strikes.Count == 0 && Time.unscaledTime >= nextPoseAt)
            {
                (state.RoundWinner == 1 ? cat1 : cat2).Victory();
                (state.RoundWinner == 1 ? cat2 : cat1).Defeat();
                nextPoseAt = Time.unscaledTime + 2f;
            }
        }

        private void ShowStrike(MatchPublicState state, int index)
        {
            var attack = index == 0 ? state.Slap.Attack0 : index == 1 ? state.Slap.Attack1 : state.Slap.Attack2;
            var defense = index == 0 ? state.Slap.Defense0 : index == 1 ? state.Slap.Defense1 : state.Slap.Defense2;
            var hit = (state.Slap.HitMask & (1 << index)) != 0;
            var attacker = state.Attacker == 1 ? cat1 : cat2;
            var defender = state.Attacker == 1 ? cat2 : cat1;
            attacker.Attack(attack);
            if (hit) defender.Hit(); else defender.Block(defense);
            sfx?.Play(SfxCue.Paper, 0.28f);
            StartCoroutine(StrikeEffects(hit, defender == cat1));
            feedback.text = hit ? "HIT!" : "BLOCK!";
            feedback.color = hit ? new Color(1, 0.74f, 0.29f) : new Color(0.55f, 1, 0.95f);
            burst.color = hit ? new Color(1, 0.76f, 0.19f, 0.35f) :
                new Color(0.43f, 0.93f, 1, 0.27f);
            feedbackUntil = Time.unscaledTime + 1.05f;
            nextPoseAt = Time.unscaledTime + 1.30f;
            Debug.Log("[CFS-SLAP-UI] slap=" + state.SlapId + " step=" + (index + 1) +
                " attack=" + attack + " defense=" + defense + " result=" + (hit ? "HIT" : "BLOCK"));
        }

        private void PlayStrikePvfx(bool hit, bool defenderOnLeft)
        {
            if (pvfx == null) return;
            // Aim at the defender's chest; the cats stand on the dock a little below the stage centre.
            var side = Mathf.Min(330f, lastDockSize.x * 0.32f) * (defenderOnLeft ? -1f : 1f);
            if (hit) pvfx.Play("crit-hit", new Vector2(side, 30f), 2.8f);
            else pvfx.Play("parry", new Vector2(side + (defenderOnLeft ? 50f : -50f), 20f), 2.6f,
                new Color(0.8f, 0.95f, 1f, 1f));
        }

        private System.Collections.IEnumerator StrikeEffects(bool hit, bool defenderOnLeft)
        {
            // The weapon begins its lunge 0.22s after Attack(). Authoritative hit/block
            // information is already public before this coroutine is started.
            yield return new WaitForSecondsRealtime(0.22f);
            if (!CanPresentStrike()) yield break;
            sfx?.Play(SfxCue.Slash, 0.82f);
            if (PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 0)
            {
                slash.transform.localRotation = Quaternion.Euler(0, 0, hit ? -24f : 24f);
                slashUntil = Time.unscaledTime + 0.28f;
            }
            yield return new WaitForSecondsRealtime(0.23f);
            if (!CanPresentStrike()) yield break;
            PlayStrikePvfx(hit, defenderOnLeft);
            if (hit)
            {
                sfx?.Play(SfxCue.Hit, 0.88f);
                strikeBurst.Trigger(new Color(1f, 0.74f, 0.24f), new Vector2(0, 36), 135);
            }
            else
            {
                sfx?.Play(SfxCue.Block, 0.7f);
                sfx?.Play(SfxCue.Shatter, 0.56f);
                strikeBurst.Trigger(new Color(0.62f, 0.93f, 1f), new Vector2(0, 36), 118);
            }
        }

        private bool CanPresentStrike() => !resultSuppressed && match != null && match.IsSpawned &&
            overlay != null && overlay.gameObject.activeInHierarchy && NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsConnectedClient;

        private void LayoutDock()
        {
            lastDockSize = overlay.rect.size;
            if (art.slapRound.background != null)
            {
                // Center-crop the 16:9 art while preserving its proportions at 940x800.
                var aspect = (float)art.slapRound.background.rect.width / art.slapRound.background.rect.height;
                var width = Mathf.Max(lastDockSize.x, lastDockSize.y * aspect);
                backgroundRect.anchorMin = backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
                backgroundRect.pivot = new Vector2(0.5f, 0.5f);
                backgroundRect.anchoredPosition = Vector2.zero;
                backgroundRect.sizeDelta = new Vector2(width, width / aspect);
            }
            else Stretch(backgroundRect);
            if (cat1 == null || cat2 == null) return;
            var x = Mathf.Min(330, lastDockSize.x * 0.32f);
            // Root feet are approximately 145 UI units below these ground anchors.
            // On the 1920x1080 dock artwork they contact the foreground planks near y=765.
            cat1.SetGroundAnchor(new Vector2(-x, -35));
            cat2.SetGroundAnchor(new Vector2(x, -35));
            LayoutHud();
        }

        private void LayoutHud()
        {
            if (content == null) return;
            var width = overlay.rect.width;
            var height = overlay.rect.height;
            var top = height * 0.5f;
            Place(topPanel.rectTransform, 0, top - 58, Mathf.Min(640, width - 24), 96);
            Place(content.Find("Heading") as RectTransform, 0, top - 45,
                Mathf.Min(590, width - 24), 36);
            Place(content.Find("Score") as RectTransform, 0, top - 72,
                Mathf.Min(520, width - 24), 28);
            Place(content.Find("Status") as RectTransform, 0, top - 94,
                Mathf.Min(700, width - 24), 30);
            var side = Mathf.Min(330, width * 0.35f);
            Place(hpPanel1.rectTransform, -side, top - 160, 210, 70);
            Place(hpPanel2.rectTransform, side, top - 160, 210, 70);
            Place((RectTransform)hp1.transform, -side, top - 144, 155, 30);
            Place((RectTransform)hp2.transform, side, top - 144, 155, 30);
            Place(infoPanel.rectTransform, 0, top - 158,
                Mathf.Min(310, width * 0.37f), 86);
            Place((RectTransform)roles.transform, 0, top - 137,
                Mathf.Min(350, width * 0.39f), 32);
            Place((RectTransform)timer.transform, 0, top - 172, 240, 36);
            Place((RectTransform)strike.transform, 0, top - 240, 240, 34);
            Place(content.Find("PatternPreview") as RectTransform, 0, top - 276,
                Mathf.Min(350, width * 0.39f), 30);
            var controlY = -height * 0.29f;
            Place(choicePanel.rectTransform, 0, controlY - 8,
                Mathf.Min(410, width * 0.45f), 190);
            var controls = content.Find("PatternControls") as RectTransform;
            var controlsWidth = Mathf.Min(390, width * 0.42f);
            Place(controls, 0, controlY + 22, controlsWidth, 105);
            for (var i = 1; i <= 3; i++)
            {
                var tile = controls.Find("Slap" + i) as RectTransform;
                var tileWidth = (controlsWidth - 12f) / 3f;
                Place(tile, (i - 2) * (tileWidth + 6f), 0, tileWidth, 100);
                Place(tile.Find("Index") as RectTransform, 0, 29, tileWidth - 6f, 24);
                Place(tile.Find("Left") as RectTransform, -tileWidth * 0.24f, -10,
                    tileWidth * 0.44f, 48);
                Place(tile.Find("Right") as RectTransform, tileWidth * 0.24f, -10,
                    tileWidth * 0.44f, 48);
            }
            Place(content.Find("LockPattern") as RectTransform, 0,
                controlY - 60, 250, 48);
            Place(resultPanel.rectTransform, 0, top - 158,
                Mathf.Min(310, width * 0.37f), 86);
            Place(content.Find("SlapResult") as RectTransform, 0, top - 158,
                Mathf.Min(290, width * 0.35f), 64);
        }
        private void LayoutActions(float width)
        {
            if (actions == null) return;
            var canvasWidth = overlay.rect.width;
            if (Mathf.Approximately(actionCanvasWidth, canvasWidth) && Mathf.Approximately(actionWidth, width)) return;
            actionCanvasWidth = canvasWidth;
            actionWidth = width;
            Place(actions, canvasWidth * 0.5f - width * 0.5f - 10,
                -Mathf.Min(345, overlay.rect.height * 0.44f), width, 48);
            var single = width <= 200;
            var buttonWidth = single ? width : (width - 8) * 0.5f;
            var firstX = single ? 0 : -(buttonWidth + 8) * 0.5f;
            var lastX = single ? 0 : (buttonWidth + 8) * 0.5f;
            Place(actions.Find("Continue") as RectTransform, firstX, 0, buttonWidth, 48);
            Place(actions.Find("NewMatch") as RectTransform, firstX, 0, buttonWidth, 48);
            Place(actions.Find("ReturnToMenu") as RectTransform, lastX, 0, buttonWidth, 48);
        }

        private static void AddPortrait(Image panel, GameObject prefab)
        {
            var frame = Shape(panel.rectTransform, "PortraitFrame", Color.white);
            frame.sprite = DockUiStyle.PortraitSprite;
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0,0.5f);
            frame.rectTransform.sizeDelta = new Vector2(48,48);
            frame.rectTransform.anchoredPosition = new Vector2(28,0);
            foreach (var part in prefab.GetComponentsInChildren<Image>(true))
                if (part.name == "HeadPivot")
                {
                    var head = Shape(frame.rectTransform, "Portrait", Color.white);
                    head.sprite = part.sprite; head.preserveAspect = true;
                    head.rectTransform.anchorMin = new Vector2(0.18f,0.18f);
                    head.rectTransform.anchorMax = new Vector2(0.82f,0.82f);
                    head.rectTransform.offsetMin = head.rectTransform.offsetMax = Vector2.zero;
                    break;
                }
        }

        private static Image Shape(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
        private static Image ShapeAt(RectTransform parent, string name, Color color,
            float x, float y, float width, float height)
        {
            var image = Shape(parent, name, color);
            Place(image.rectTransform, x, y, width, height);
            return image;
        }
        private static Text Label(RectTransform parent, string name, float x, float y,
            float width, float height, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, x, y, width, height);
            var label = go.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
