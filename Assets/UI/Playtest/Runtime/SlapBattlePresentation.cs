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
        // First-person view: the local cat is reduced to arms and weapon on the left,
        // while the rival stands in full view on the right.
        private RectTransform holder1, holder2;
        private FisherCatAnimator localCat, rivalCat;
        private int povFor;
        private ScreenEffects hurtEffects;
        private bool roundBanner;
        private Image rivalPortrait, localPortrait;
        private Bar barLocal, barRival;
        private Text hp1, hp2, timer, roles, strike, feedback;
        private DockHealthRow hearts1, hearts2;
        private int appliedSlapId, appliedSlapDamage;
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
            holder1 = Holder("Cat1Holder");
            holder2 = Holder("Cat2Holder");
            cat1 = Instantiate(art.slapRound.fisherCat1, holder1).GetComponent<FisherCatAnimator>();
            cat2 = Instantiate(art.slapRound.fisherCat2, holder2).GetComponent<FisherCatAnimator>();
            localCat = cat1;
            rivalCat = cat2;
            // Painted first-person paws (optional: the plain cut-out arms are used when they are missing).
            cat1.SetFirstPersonArm(Resources.Load<Sprite>("SlapFpArms/fparm_cat1"));
            cat2.SetFirstPersonArm(Resources.Load<Sprite>("SlapFpArms/fparm_cat2"));
            cat1.name = "Player1_FisherCat1";
            cat2.name = "Player2_FisherCat2";
            ApplyPov(1);
            if (art.slapRound.fishWeapons != null && art.slapRound.fishWeapons.Length >= 2)
            {
                cat1.SetWeapon(art.slapRound.fishWeapons[0]);
                cat2.SetWeapon(art.slapRound.fishWeapons[1]);
            }
            var hurtRoot = new GameObject("SlapScreenEffects", typeof(RectTransform));
            hurtRoot.transform.SetParent(overlay, false);
            Stretch((RectTransform)hurtRoot.transform);
            hurtRoot.transform.SetSiblingIndex(2);
            hurtEffects = hurtRoot.AddComponent<ScreenEffects>();
            hurtEffects.Initialize(stage, null);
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
                DockUiStyle.Slice(tileImage, DockUiStyle.TileSprite, 12f);
                var left = tile.Find("Left") as RectTransform;
                var right = tile.Find("Right") as RectTransform;
                left.GetComponentInChildren<Text>().text = "WHACK";
                right.GetComponentInChildren<Text>().text = "SWEEP";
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
                    label.fontSize = 15;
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
                if (button.name == "ReturnToMenu")
                {
                    // Quiet wood plank like "Leave match" on the board, instead of a bright red slab.
                    var plank = button.GetComponent<Image>();
                    if (plank != null && DockUiStyle.ButtonSprite != null)
                    { plank.sprite = DockUiStyle.ButtonSprite; plank.color = new Color(1f, 1f, 1f, 0.85f); }
                }
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) { label.fontStyle = FontStyle.Bold; label.fontSize = 16;
                    DockUiStyle.Typography(label); }
            }
            HideContinue(actions.Find("Continue") as RectTransform);
            LayoutActions(200);
            resultPanel = ShapeAt(content, "SlapResultPanel", Color.white, 0, 180, 440, 146);
            DockUiStyle.Notice(resultPanel);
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
            // Same status bar as the pond board: portrait disc, name tab, hearts, wins coin and weight gauge.
            hp1.gameObject.SetActive(false); hp2.gameObject.SetActive(false);
            barLocal = BuildBar(hpPanel1, true, "YOU");
            barRival = BuildBar(hpPanel2, false, "RIVAL");
            hearts1 = barLocal.hearts; hearts2 = barRival.hearts;
            rivalPortrait = barRival.head;
            localPortrait = barLocal.head;
            if (localCat != null) localPortrait.sprite = HeadOf(localCat);
            rivalPortrait.sprite = HeadOf(rivalCat);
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
            DockUiStyle.Notice(feedbackPanel);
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
            var localPlayer = NetworkManager.Singleton.IsHost ? 1 : 2;
            if (povFor != localPlayer) ApplyPov(localPlayer);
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
            // The left panel is always you, the right panel the rival.
            // The server applies a whole Slap's damage the moment it resolves. Hold back the hearts of the
            // defender until each strike actually lands, so health drops in step with the animation.
            var p1Hp = fish.Player1Hp;
            var p2Hp = fish.Player2Hp;
            if (phase == RpsPhase.SlapResolution && state.Slap.Resolved)
            {
                var landed = appliedSlapId == state.Slap.SlapId ? appliedSlapDamage : 0;
                var pending = Mathf.Max(0, state.Slap.Damage - landed);
                if (state.Attacker == 1) p2Hp += pending; else p1Hp += pending;
            }
            hearts1.SetHealth(local == 1 ? p1Hp : p2Hp);
            hearts2.SetHealth(local == 1 ? p2Hp : p1Hp);
            hp1.text = "YOU";
            hp2.text = "RIVAL";
            var threshold = Mathf.Max(1, match.FishThresholdKg);
            var localKg = local == 1 ? fish.Player1WeightKg : fish.Player2WeightKg;
            var rivalKg = local == 1 ? fish.Player2WeightKg : fish.Player1WeightKg;
            barLocal.wins.text = (local == 1 ? state.Player1Wins : state.Player2Wins).ToString();
            barRival.wins.text = (local == 1 ? state.Player2Wins : state.Player1Wins).ToString();
            barLocal.weight.text = localKg + "/" + threshold + " kg";
            barRival.weight.text = rivalKg + "/" + threshold + " kg";
            barLocal.fill.anchorMax = new Vector2(Mathf.Clamp01((float)localKg / threshold), 1f);
            barRival.fill.anchorMax = new Vector2(Mathf.Clamp01((float)rivalKg / threshold), 1f);
            roles.text = terminal && !slapKnockout ? string.Empty :
                (state.Attacker == local ? "CHOOSE YOUR ATTACK" : "CHOOSE YOUR DEFENSE");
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
            // A pending knockout keeps the last strike text on screen until KO! takes over. Clearing it
            // in between made the notice vanish for a moment and then pop back in.
            var roundEnded = (phase == RpsPhase.RoundComplete || phase == RpsPhase.MatchComplete) &&
                state.RoundWinner != 0;
            if (Time.unscaledTime > feedbackUntil && strikes.Count == 0 && !showKnockout && !knockout &&
                !roundBanner)
            {
                feedback.text = string.Empty;
                burst.color = new Color(1, 0.85f, 0.23f, 0);
            }
            if (!roundEnded) roundBanner = false;
            if (showKnockout)
            {
                if (knockoutStarted < 0) knockoutStarted = Time.unscaledTime;
                feedback.text = "KO!";
                feedback.color = new Color(0.62f, 0.30f, 0.02f);
                var flash = 0.22f * (1 - Mathf.Clamp01((Time.unscaledTime - knockoutStarted) / 0.7f));
                burst.color = new Color(1, 0.7f, 0.2f, flash);
            }
            if (roundEnded && strikes.Count == 0 && phase == RpsPhase.RoundComplete &&
                state.MatchWinner == 0 && (!knockout || (knockoutStarted >= 0 &&
                Time.unscaledTime >= knockoutStarted + 1.7f)))
            {
                // Say plainly who won the round once KO! has had its moment.
                roundBanner = true;
                var won = state.RoundWinner == local;
                feedback.text = won ? "ROUND WON!" : "ROUND LOST";
                feedback.color = won ? new Color(0.05f, 0.40f, 0.26f) : new Color(0.66f, 0.15f, 0.10f);
            }
            if ((phase == RpsPhase.RoundComplete || phase == RpsPhase.MatchComplete) &&
                state.RoundWinner != 0 && strikes.Count == 0 && Time.unscaledTime >= nextPoseAt)
            {
                (state.RoundWinner == 1 ? cat1 : cat2).Victory();
                (state.RoundWinner == 1 ? cat2 : cat1).Defeat();
                nextPoseAt = Time.unscaledTime + 2f;
            }
            LateRefreshFeedback();
        }

        private void LateRefreshFeedback()
        {
            if (feedbackPanel != null) feedbackPanel.enabled = !string.IsNullOrEmpty(feedback.text);
        }

        private void ShowStrike(MatchPublicState state, int index)
        {
            var attack = index == 0 ? state.Slap.Attack0 : index == 1 ? state.Slap.Attack1 : state.Slap.Attack2;
            var defense = index == 0 ? state.Slap.Defense0 : index == 1 ? state.Slap.Defense1 : state.Slap.Defense2;
            var hit = (state.Slap.HitMask & (1 << index)) != 0;
            var glance = !hit && SlapRound.Outcome(attack, defense) == SlapStepOutcome.Glance;
            var attacker = state.Attacker == 1 ? cat1 : cat2;
            var defender = state.Attacker == 1 ? cat2 : cat1;
            attacker.Attack(attack);
            if (hit) defender.Hit(); else defender.Block(defense);
            sfx?.Play(SfxCue.Paper, 0.28f);
            if (appliedSlapId != state.Slap.SlapId) { appliedSlapId = state.Slap.SlapId; appliedSlapDamage = 0; }
            var hits = 0;
            for (var bit = 0; bit < 3; bit++) if ((state.Slap.HitMask & (1 << bit)) != 0) hits++;
            StartCoroutine(StrikeEffects(hit, defender == localCat, state.Slap.SlapId, hit && hits > 0 ? state.Slap.Damage / hits : 0));
            feedback.text = hit ? "HIT!" : glance ? "GLANCE" : "BLOCK!";
            feedback.color = hit ? new Color(0.66f, 0.15f, 0.10f) : new Color(0.05f, 0.34f, 0.32f);
            burst.color = hit ? new Color(1, 0.76f, 0.19f, 0.35f) :
                new Color(0.43f, 0.93f, 1, 0.27f);
            feedbackUntil = Time.unscaledTime + 1.05f;
            nextPoseAt = Time.unscaledTime + 1.30f;
            Debug.Log("[CFS-SLAP-UI] slap=" + state.SlapId + " step=" + (index + 1) +
                " attack=" + attack + " defense=" + defense + " result=" + (hit ? "HIT" : glance ? "GLANCE" : "BLOCK"));
        }

        private void PlayStrikePvfx(bool hit, bool defenderOnLeft)
        {
            if (pvfx == null) return;
            // Aim at the defender's chest; the cats stand on the dock a little below the stage centre.
            // First person: the rival is hit at the centre of the frame, you are hit down by your paws.
            var spot = defenderOnLeft ? new Vector2(-lastDockSize.x * 0.20f, -lastDockSize.y * 0.18f) :
                new Vector2(0f, -lastDockSize.y * 0.04f);
            if (hit) pvfx.Play("crit-hit", spot, 2.8f);
            else pvfx.Play("parry", spot, 2.6f, new Color(0.8f, 0.95f, 1f, 1f));
        }

        private System.Collections.IEnumerator StrikeEffects(bool hit, bool defenderOnLeft, int slapId, int damage)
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
                if (appliedSlapId == slapId) appliedSlapDamage += damage;
                sfx?.Play(SfxCue.Hit, 0.88f);
                // Being hit is felt on the whole screen, since your own cat is not in view.
                if (defenderOnLeft) hurtEffects?.Pulse(new Color(1f, 0.22f, 0.20f), 0.8f, 11f);
                strikeBurst.Trigger(new Color(1f, 0.74f, 0.24f), new Vector2(0, 36), 135);
            }
            else
            {
                sfx?.Play(SfxCue.Block, 0.7f);
                if (defenderOnLeft) hurtEffects?.Pulse(new Color(0.45f, 0.88f, 1f), 0.35f, 3f);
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
            if (cat1 == null || cat2 == null || localCat == null) return;
            PlaceCats();
            LayoutHud();
        }

        private RectTransform Holder(string name)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(stage, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        private static void HideContinue(RectTransform button)
        {
            if (button == null) return;
            var group = button.GetComponent<CanvasGroup>();
            if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        // The local cat is drawn as first-person arms on the left, always facing right; the rival
        // is shown whole on the right facing left. Which prefab is which depends on the seat.
        private void ApplyPov(int local)
        {
            povFor = local;
            localCat = local == 1 ? cat1 : cat2;
            rivalCat = local == 1 ? cat2 : cat1;
            var localHolder = local == 1 ? holder1 : holder2;
            var rivalHolder = local == 1 ? holder2 : holder1;
            rivalHolder.SetSiblingIndex(0);
            localHolder.SetSiblingIndex(1);
            localCat.SetFirstPerson(true);
            rivalCat.SetFirstPerson(false);
            localCat.SetFacing(false);
            rivalCat.SetFacing(false);
            localCat.SetTowardCamera(false);
            rivalCat.SetTowardCamera(true);
            if (rivalPortrait != null) rivalPortrait.sprite = HeadOf(rivalCat);
            if (localPortrait != null && localCat != null) localPortrait.sprite = HeadOf(localCat);
            if (overlay != null) PlaceCats();
        }

        private void PlaceCats()
        {
            var localHolder = localCat == cat1 ? holder1 : holder2;
            var rivalHolder = localCat == cat1 ? holder2 : holder1;
            var width = lastDockSize.x > 0 ? lastDockSize.x : overlay.rect.width;
            var height = lastDockSize.y > 0 ? lastDockSize.y : overlay.rect.height;
            var unit = Mathf.Clamp(height / 1080f, 0.6f, 1.3f);
            // First-person view. The rival stands whole and centred on the planks, facing the camera; only
            // the local paws (with the fish or shield) reach up into the frame from the bottom edge.
            // Both cats share one on-screen height: cat 1's rig is a little taller, so it is scaled down.
            var display = FisherCatAnimator.DisplayScale;
            var rivalScale = (rivalCat == cat1 ? 1.62f : 1.72f) * unit;
            rivalHolder.localScale = Vector3.one * rivalScale;
            const float feetBelowRoot = 135f; // rig units from the cat's centre down to its feet
            var feetY = -height * 0.29f;      // feet stand on the planks, just in front of the dock edge
            rivalCat.SetGroundAnchor(new Vector2(0f, feetY / rivalScale + feetBelowRoot * display));
            // Big paws that run off the bottom edge of the screen, so they read as the viewer's own arms
            // rather than floating cut-outs.
            var armScale = 3.0f * unit;
            localHolder.localScale = Vector3.one * armScale;
            // After the half turn the paw tips sit about 83 rig units above the anchor (shoulder -24 plus arm 107).
            var pawTipY = -height * 0.17f;
            localCat.SetGroundAnchor(new Vector2(-width * 0.03f / armScale, pawTipY / armScale - 83f));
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
            var infoHalf = Mathf.Min(310, width * 0.37f) * 0.5f;
            var barWidth = Mathf.Max(200f, Mathf.Min(290f, 2f * (side - infoHalf - 6f)));
            Place(hpPanel1.rectTransform, -side, top - 172, barWidth, 100);
            Place(hpPanel2.rectTransform, side, top - 172, barWidth, 100);
            var heartRoom = barWidth - 88f - 52f;
            hearts1.FitWidth(heartRoom);
            hearts2.FitWidth(heartRoom);
            Place((RectTransform)hp1.transform, -side, top - 144, 155, 30);
            Place((RectTransform)hp2.transform, side, top - 144, 155, 30);
            Place(infoPanel.rectTransform, 0, top - 158,
                Mathf.Min(310, width * 0.37f), 86);
            Place((RectTransform)roles.transform, 0, top - 137,
                Mathf.Min(350, width * 0.39f), 32);
            Place((RectTransform)timer.transform, 0, top - 172, 240, 36);
            Place((RectTransform)strike.transform, 0, top - 240, 240, 34);
            // Result banner sits beside the cat (right of centre), clear of its face and the swinging fish.
            Place(feedbackPanel.rectTransform, width * 0.27f, top - 262, 240, 56);
            Place((RectTransform)feedback.transform, width * 0.27f, top - 262, 240, 56);
            Place(content.Find("PatternPreview") as RectTransform, 0, top - 276,
                Mathf.Min(350, width * 0.39f), 30);
            var controlY = -height * 0.25f;
            // The view is centred on the rival and your paws, so the pattern picker sits at the right edge.
            var panelWidth = Mathf.Min(410, width * 0.34f);
            var panelX = width * 0.5f - panelWidth * 0.5f - 18f;
            Place(choicePanel.rectTransform, panelX, controlY - 8, panelWidth, 222);
            var controls = content.Find("PatternControls") as RectTransform;
            var controlsWidth = panelWidth - 20f;
            Place(controls, panelX, controlY + 30, controlsWidth, 133);
            for (var i = 1; i <= 3; i++)
            {
                var tile = controls.Find("Slap" + i) as RectTransform;
                var tileWidth = (controlsWidth - 12f) / 3f;
                Place(tile, (i - 2) * (tileWidth + 6f), 0, tileWidth, 128);
                Place(tile.Find("Index") as RectTransform, 0, 52, tileWidth - 6f, 24);
                // Move triplet: three moves stacked in each step tile.
                var moveWidth = tileWidth - 8f;
                Place(tile.Find("Left") as RectTransform, 0, 24, moveWidth, 30);
                Place(tile.Find("Right") as RectTransform, 0, -9, moveWidth, 30);
                var third = tile.Find("Third") as RectTransform;
                if (third != null) Place(third, 0, -42, moveWidth, 30);
            }
            Place(content.Find("LockPattern") as RectTransform, panelX,
                controlY - 70, Mathf.Min(250, panelWidth - 40f), 44);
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

        private sealed class Bar { public Image head; public Text wins, weight; public RectTransform fill; public DockHealthRow hearts; }

        private static void Stretch(RectTransform r, float l, float b, float rr, float tp)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -tp);
        }

        // Status bar like the approved sample (and the pond board): portrait disc, name tab on the top edge,
        // hearts and wins coin on one row, weight gauge with a fish icon underneath.
        private static Bar BuildBar(Image panel, bool local, string title)
        {
            var ink = new Color(0.105f, 0.07f, 0.15f);
            var rect = panel.rectTransform;
            var bar = new Bar();
            var frame = Shape(rect, "PortraitFrame", Color.clear).rectTransform;
            frame.anchorMin = frame.anchorMax = new Vector2(0, 0.5f);
            frame.pivot = new Vector2(0, 0.5f);
            frame.anchoredPosition = new Vector2(6, -2); frame.sizeDelta = new Vector2(78, 78);
            var disc = Shape(frame, "PortraitDisc", local ? new Color(0.72f, 0.86f, 0.76f) : new Color(0.90f, 0.70f, 0.68f));
            disc.sprite = GameplayBoardView.Disc();
            Stretch(disc.rectTransform, 5, 5, 5, 5);
            var head = Shape(frame, "Portrait", Color.white);
            head.preserveAspect = true;
            Stretch(head.rectTransform, 11, 11, 11, 11);
            var ring = Shape(frame, "PortraitRing", Color.white);
            ring.sprite = DockUiStyle.PortraitSprite;
            Stretch(ring.rectTransform, 0, 0, 0, 0);
            bar.head = head;
            var tab = Shape(rect, "NameTab", Color.white);
            DockUiStyle.Notice(tab);
            var tabRect = tab.rectTransform;
            tabRect.anchorMin = tabRect.anchorMax = new Vector2(0.64f, 1f);
            tabRect.pivot = new Vector2(0.5f, 0.5f);
            tabRect.anchoredPosition = Vector2.zero; tabRect.sizeDelta = new Vector2(110, 28);
            var name = Label(tabRect, "Name", 0, 0, 104, 26, 17);
            name.text = title; name.color = ink;
            var coin = Shape(rect, "WinsCoin", new Color(0.93f, 0.76f, 0.33f));
            coin.sprite = GameplayBoardView.Disc();
            var coinRect = coin.rectTransform;
            coinRect.anchorMin = coinRect.anchorMax = new Vector2(1, 1);
            coinRect.pivot = new Vector2(0.5f, 0.5f);
            coinRect.anchoredPosition = new Vector2(-28, -34); coinRect.sizeDelta = new Vector2(34, 34);
            var coinOutline = coin.gameObject.AddComponent<Outline>();
            coinOutline.effectColor = ink; coinOutline.effectDistance = new Vector2(2, -2);
            bar.wins = Label(coinRect, "Wins", 0, 0, 34, 34, 20);
            bar.wins.color = ink;
            var track = Shape(rect, "WeightTrack", new Color(0.20f, 0.15f, 0.18f));
            var trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0, 0); trackRect.anchorMax = new Vector2(1, 0);
            trackRect.pivot = new Vector2(0.5f, 0);
            trackRect.offsetMin = new Vector2(92, 10); trackRect.offsetMax = new Vector2(-14, 38);
            var trackOutline = track.gameObject.AddComponent<Outline>();
            trackOutline.effectColor = ink; trackOutline.effectDistance = new Vector2(2, -2);
            var fill = Shape(trackRect, "WeightFill", new Color(0.91f, 0.64f, 0.23f));
            bar.fill = fill.rectTransform;
            bar.fill.anchorMin = Vector2.zero; bar.fill.anchorMax = new Vector2(0, 1);
            bar.fill.offsetMin = bar.fill.offsetMax = Vector2.zero;
            var theme = DockUiStyle.Theme;
            if (theme != null && theme.iconFish != null)
            {
                var icon = Shape(trackRect, "FishIcon", Color.white);
                icon.sprite = theme.iconFish; icon.preserveAspect = true;
                icon.rectTransform.anchorMin = new Vector2(0, 0); icon.rectTransform.anchorMax = new Vector2(0, 1);
                icon.rectTransform.pivot = new Vector2(0, 0.5f);
                icon.rectTransform.offsetMin = new Vector2(6, 3); icon.rectTransform.offsetMax = new Vector2(34, -3);
            }
            bar.weight = Label(trackRect, "WeightText", 0, 0, 10, 10, 18);
            Stretch(bar.weight.rectTransform, 30, 0, 0, 0);
            DockUiStyle.Typography(bar.weight);
            bar.hearts = DockHealthRow.Create(rect, new Vector2(88, 52));
            return bar;
        }

        // Rival portrait only: the local player is never shown (first-person view). Kept for reference.
        private static Image AddPortrait(Image panel)
        {
            var frame = Shape(panel.rectTransform, "PortraitFrame", Color.clear);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0,0.5f);
            frame.rectTransform.sizeDelta = new Vector2(48,48);
            frame.rectTransform.anchoredPosition = new Vector2(28,0);
            var head = Shape(frame.rectTransform, "Portrait", Color.white);
            head.preserveAspect = true;
            head.rectTransform.anchorMin = new Vector2(0.14f,0.14f);
            head.rectTransform.anchorMax = new Vector2(0.86f,0.86f);
            head.rectTransform.offsetMin = head.rectTransform.offsetMax = Vector2.zero;
            var ring = Shape(frame.rectTransform, "PortraitRing", Color.white);
            ring.sprite = DockUiStyle.PortraitSprite;
            ring.rectTransform.anchorMin = Vector2.zero;
            ring.rectTransform.anchorMax = Vector2.one;
            ring.rectTransform.offsetMin = ring.rectTransform.offsetMax = Vector2.zero;
            return head;
        }

        private static Sprite HeadOf(FisherCatAnimator cat)
        {
            foreach (var part in cat.GetComponentsInChildren<Image>(true))
                if (part.name == "HeadPivot") return part.sprite;
            return null;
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
