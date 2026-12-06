using System.Collections;
using System.Collections.Generic;
using System.IO;
using CatFishSlap.Phase1;
using CatFishSlap.Phase2;
using CatFishSlap.Phase3;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatFishSlap.Phase5.Tests
{
    // Dev tool, not a regression test: plays one bot match and saves a screenshot of each phase state.
    // Run only on request: -testFilter CatFishSlap.Phase5.Tests.PhaseCaptureTests (Explicit tests are skipped otherwise).
    public sealed class PhaseCaptureTests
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

        private RenderTexture captureRt;

        private Texture2D Shoot()
        {
            if (captureRt == null) return ScreenCapture.CaptureScreenshotAsTexture();
            var previous = RenderTexture.active;
            RenderTexture.active = captureRt;
            var tex = new Texture2D(captureRt.width, captureRt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, captureRt.width, captureRt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            return tex;
        }

        [UnityTest, Explicit("Dev capture tool")]
        public IEnumerator CaptureEveryPhaseOfABotMatch()
        {
            var width = int.Parse(System.Environment.GetEnvironmentVariable("CFS_CAPTURE_W") ?? "1280");
            var height = int.Parse(System.Environment.GetEnvironmentVariable("CFS_CAPTURE_H") ?? "720");
            var dir = System.Environment.GetEnvironmentVariable("CFS_CAPTURE_DIR") ??
                "C:/Projects/CatFishSlap/Logs/Captures/default";
            Directory.CreateDirectory(dir);
            Screen.SetResolution(width, height, false);
            yield return null;
            yield return null;

            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            Click(menu.Find("MenuShell/MenuContent/HomePanel/PlayVsBotButton").GetComponent<Button>());
            Click(menu.Find("MenuShell/MenuContent/BotPanel/StartBotMatchButton").GetComponent<Button>());
            var game = Object.FindFirstObjectByType<MatchFlowController>();
            for (var frame = 0; frame < 180 && !game.IsSpawned; frame++) yield return null;
            Assert.That(game.IsSpawned, Is.True);

            // CFS_FORCE_SPECIAL=1 makes every draw a special fish (Golden Tilapia, Pufferfish, Wild Snake, Ink Squid, ...).
            // CFS_RT=1 renders the canvas into a RenderTexture of exactly CFS_CAPTURE_W x CFS_CAPTURE_H, so any
            // phone or desktop size can be checked even though the editor game view cannot be resized.
            captureRt = null;
            if (System.Environment.GetEnvironmentVariable("CFS_RT") == "1")
            {
                captureRt = new RenderTexture(width, height, 24);
                var camObject = new GameObject("CaptureCamera");
                var cam = camObject.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
                cam.orthographic = true; cam.targetTexture = captureRt;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam; canvas.planeDistance = 10f;
                yield return null; yield return null;
            }
            var forceSpecial = System.Environment.GetEnvironmentVariable("CFS_FORCE_SPECIAL") == "1";
            var injected = false;

            var captured = new HashSet<string>();
            var lastRpsContinue = -1;
            var deadline = Time.realtimeSinceStartup + 170f;
            var order = 0;
            for (var frame = 0; frame < 100000 && Time.realtimeSinceStartup < deadline &&
                game.Phase != RpsPhase.MatchComplete && order < (forceSpecial ? 30 : 14); frame++)
            {
                if (forceSpecial && !injected)
                {
                    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    var match = typeof(MatchFlowController).GetField("fishMatch", flags).GetValue(game);
                    if (match != null)
                    {
                        var cycle = new[] { FishType.GoldenTilapia, FishType.Pufferfish, FishType.WildSnake, FishType.InkSquid, FishType.Whale };
                        var next = 0;
                        System.Func<FishType> pick = () => cycle[next++ % cycle.Length];
                        match.GetType().GetField("drawOverride", flags).SetValue(match, pick);
                        injected = true;
                    }
                }
                var key = game.Phase.ToString();
                if (forceSpecial && (game.Phase == RpsPhase.FishResolution || game.Phase == RpsPhase.WeightUpdate))
                    key += "_draw" + (game.FishPublic.Player1FishCount + game.FishPublic.Player2FishCount);
                if (game.Phase == RpsPhase.FishPick) key += game.PondPicker == 1 ? "_you" : "_rival";
                if (game.Phase == RpsPhase.BuffDecision) key += game.Result.Winner == 1 ? "_you" : "_rival";
                if (game.Phase == RpsPhase.RPSSelection && game.HostLocked) key += "_locked";
                if (game.Phase == RpsPhase.RPSSelection && !game.HostLocked && game.LocalHand.Length == 3 &&
                    game.MatchPublic.Round == 1 && captured.Contains("RPSSelection")) key += "_again";
                if (!captured.Contains(key) && game.MatchPublic.Round <= 2)
                {
                    // Give the board a moment to animate in, then shoot.
                    yield return new WaitForSecondsRealtime(game.Phase == RpsPhase.RPSResult ? 0.9f : 0.7f);
                    yield return new WaitForEndOfFrame();
                    var tex = Shoot();
                    File.WriteAllBytes(Path.Combine(dir, (++order).ToString("00") + "-" + key + "-" +
                        tex.width + "x" + tex.height + ".png"), tex.EncodeToPNG());
                    Object.Destroy(tex);
                    captured.Add(key);
                }
                switch (game.Phase)
                {
                    case RpsPhase.RPSSelection when !game.HostLocked && game.LocalHand.Length == 3 &&
                        captured.Contains("RPSSelection"):
                        game.SubmitCard(game.LocalHand[frame % 3].Id, game.TurnId);
                        break;
                    case RpsPhase.RPSResult when lastRpsContinue != game.TurnId && game.Result.Resolved:
                        lastRpsContinue = game.TurnId;
                        game.Continue(lastRpsContinue);
                        break;
                    case RpsPhase.BuffDecision when game.Result.Winner == 1 && captured.Contains("BuffDecision_you"):
                        game.ChooseBuff(BuffChoice.Boost, game.TurnId);
                        break;
                    case RpsPhase.FishPick when game.PondPicker == 1 && captured.Contains("FishPick_you"):
                        for (var slot = 0; slot < game.PondSlots; slot++)
                            if ((game.PondAvailableMask & (1 << slot)) != 0) { game.PickFish(slot, game.TurnId); break; }
                        break;
                    case RpsPhase.FishResolution when game.FishPublic.PendingPufferOwner == 1:
                        game.ChoosePufferRecipient(2, game.TurnId);
                        break;
                    case RpsPhase.SlapPatternSelection when !game.MatchPublic.Player1Locked:
                        game.SubmitSlap(game.MatchPublic.SlapId, 0, 1, 0);
                        break;
                    case RpsPhase.SlapResult:
                        game.ContinueSlap(game.MatchPublic.SlapId);
                        break;
                    case RpsPhase.RoundComplete when game.MatchPublic.MatchWinner == 0:
                        game.ContinueRound(game.MatchPublic.Round);
                        break;
                }
                yield return new WaitForSecondsRealtime(0.01f);
            }
            Debug.Log("CAPTURED: " + string.Join(",", captured));
            Assert.That(captured.Count, Is.GreaterThan(3));
        }

        // Menu screenshots (two moments, so the swimming fish are visible moving).
        [UnityTest, Explicit("Dev capture tool")]
        public IEnumerator CaptureMainMenu()
        {
            var width = int.Parse(System.Environment.GetEnvironmentVariable("CFS_CAPTURE_W") ?? "1280");
            var height = int.Parse(System.Environment.GetEnvironmentVariable("CFS_CAPTURE_H") ?? "720");
            var dir = System.Environment.GetEnvironmentVariable("CFS_CAPTURE_DIR") ??
                "C:/Projects/CatFishSlap/Logs/Captures/default";
            Directory.CreateDirectory(dir);
            Screen.SetResolution(width, height, false);
            for (var shot = 1; shot <= 2; shot++)
            {
                var until = Time.realtimeSinceStartup + (shot == 1 ? 2f : 5f);
                while (Time.realtimeSinceStartup < until) yield return null;
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(dir + "/menu-" + shot + ".png", tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }

        // Plays a whole bot match (no per-phase shots) and captures the final result screen.
        [UnityTest, Explicit("Dev capture tool")]
        public IEnumerator CaptureFinalMatchResult()
        {
            var width = int.Parse(System.Environment.GetEnvironmentVariable("CFS_CAPTURE_W") ?? "1280");
            var height = int.Parse(System.Environment.GetEnvironmentVariable("CFS_CAPTURE_H") ?? "720");
            var dir = System.Environment.GetEnvironmentVariable("CFS_CAPTURE_DIR") ??
                "C:/Projects/CatFishSlap/Logs/Captures/default";
            Directory.CreateDirectory(dir);
            Screen.SetResolution(width, height, false);
            yield return null;
            yield return null;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            Click(menu.Find("MenuShell/MenuContent/HomePanel/PlayVsBotButton").GetComponent<Button>());
            Click(menu.Find("MenuShell/MenuContent/BotPanel/StartBotMatchButton").GetComponent<Button>());
            var game = Object.FindFirstObjectByType<MatchFlowController>();
            for (var frame = 0; frame < 180 && !game.IsSpawned; frame++) yield return null;
            Assert.That(game.IsSpawned, Is.True);
            var lastRpsContinue = -1;
            var deadline = Time.realtimeSinceStartup + 420f;
            for (var frame = 0; frame < 1000000 && Time.realtimeSinceStartup < deadline &&
                game.Phase != RpsPhase.MatchComplete; frame++)
            {
                switch (game.Phase)
                {
                    case RpsPhase.RPSSelection when !game.HostLocked && game.LocalHand.Length == 3:
                        game.SubmitCard(game.LocalHand[frame % 3].Id, game.TurnId);
                        break;
                    case RpsPhase.RPSResult when lastRpsContinue != game.TurnId && game.Result.Resolved:
                        lastRpsContinue = game.TurnId;
                        game.Continue(lastRpsContinue);
                        break;
                    case RpsPhase.BuffDecision when game.Result.Winner == 1:
                        game.ChooseBuff(BuffChoice.Boost, game.TurnId);
                        break;
                    case RpsPhase.FishPick when game.PondPicker == 1:
                        for (var slot = 0; slot < game.PondSlots; slot++)
                            if ((game.PondAvailableMask & (1 << slot)) != 0) { game.PickFish(slot, game.TurnId); break; }
                        break;
                    case RpsPhase.FishResolution when game.FishPublic.PendingPufferOwner == 1:
                        game.ChoosePufferRecipient(2, game.TurnId);
                        break;
                    case RpsPhase.SlapPatternSelection when !game.MatchPublic.Player1Locked:
                        game.SubmitSlap(game.MatchPublic.SlapId, 0, 1, 0);
                        break;
                    case RpsPhase.SlapResult:
                        game.ContinueSlap(game.MatchPublic.SlapId);
                        break;
                    case RpsPhase.RoundComplete when game.MatchPublic.MatchWinner == 0:
                        game.ContinueRound(game.MatchPublic.Round);
                        break;
                }
                yield return new WaitForSecondsRealtime(0.01f);
            }
            Assert.That(game.Phase, Is.EqualTo(RpsPhase.MatchComplete), "The bot match did not finish in time.");
            foreach (var wait in new[] { 1.2f, 3.0f })
            {
                yield return new WaitForSecondsRealtime(wait);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "MatchComplete-" + wait.ToString("0.0") + "s-" + tex.width + "x" + tex.height + ".png"),
                    tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }

        private static void Click(Button button)
        {
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute<IPointerClickHandler>(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }
    }
}
