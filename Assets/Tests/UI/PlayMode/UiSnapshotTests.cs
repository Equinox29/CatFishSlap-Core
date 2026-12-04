using System.Collections;
using System.IO;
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
    // Temporary tooling: plays a bot match and saves screenshots of key UI moments for review.
    public sealed class UiSnapshotTests
    {
        private const string Folder = @"C:\Users\bryan\AppData\Local\Temp\claude\5d232318812c9056\5c13c5a6-b2b7-47fc-9e7f-bfa7983763ca\scratchpad\shots";

        [UnityTest, Category("Snapshot")]
        public IEnumerator CaptureBotMatchScreens()
        {
            Directory.CreateDirectory(Folder);
            Screen.SetResolution(1280, 720, false);
            yield return SceneManager.LoadSceneAsync("MultiplayerGame", LoadSceneMode.Single);
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("01_menu");
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.transform.Find("MainMenu");
            Click(Page(menu, "Home").Find("PlayVsBotButton").GetComponent<Button>());
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("02_bot_page");
            Click(Page(menu, "Bot").Find("StartBotMatchButton").GetComponent<Button>());
            var game = Object.FindFirstObjectByType<MatchFlowController>();
            for (var i = 0; i < 300 && !game.IsSpawned; i++) yield return null;
            var shots = new System.Collections.Generic.HashSet<string>();
            var deadline = Time.realtimeSinceStartup + 170f;
            var phaseSince = Time.realtimeSinceStartup;
            var lastPhase = game.Phase;
            var done = false;
            while (Time.realtimeSinceStartup < deadline && !done)
            {
                if (game.Phase != lastPhase) { lastPhase = game.Phase; phaseSince = Time.realtimeSinceStartup; }
                var held = Time.realtimeSinceStartup - phaseSince;
                switch (game.Phase)
                {
                    case RpsPhase.RPSSelection when !game.HostLocked && game.LocalHand.Length == 3:
                        if (held > 1.6f && shots.Add("03_rps_hand")) yield return Shot("03_rps_hand");
                        else if (held > 1.7f) game.SubmitCard(game.LocalHand[1].Id, game.TurnId);
                        break;
                    case RpsPhase.RPSSelection when game.HostLocked:
                        if (held > 0.9f && shots.Add("04_rps_center_back")) yield return Shot("04_rps_center_back");
                        break;
                    case RpsPhase.RPSResult:
                        if (held > 1.6f && shots.Add("05_rps_flipped")) yield return Shot("05_rps_flipped");
                        break;
                    case RpsPhase.BuffDecision when game.Result.Winner == 1:
                        if (held > 0.5f && shots.Add("06_buff_choice")) yield return Shot("06_buff_choice");
                        game.ChooseBuff(BuffChoice.Boost, game.TurnId);
                        break;
                    case RpsPhase.FishPick:
                        if (held > 1.8f && shots.Add("07_pond")) yield return Shot("07_pond");
                        if (game.PondPicker == 1 && held > 2.0f)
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
                    case RpsPhase.SlapPatternSelection:
                        if (held > 1.2f && shots.Add("08_slap_select")) yield return Shot("08_slap_select");
                        if (!game.MatchPublic.Player1Locked && held > 1.4f)
                            game.SubmitSlap(game.MatchPublic.SlapId, 0, 1, 0);
                        break;
                    case RpsPhase.SlapResolution:
                        if (held > 0.9f && shots.Add("09_slap_strike")) yield return Shot("09_slap_strike");
                        break;
                    case RpsPhase.SlapResult:
                    case RpsPhase.RoundComplete:
                        if (held > 2.2f && shots.Add("10_" + game.Phase)) yield return Shot("10_" + game.Phase);
                        if (shots.Contains("10_SlapResult") || shots.Contains("10_RoundComplete")) done = shots.Count >= 9;
                        break;
                }
                yield return null;
            }
            File.WriteAllText(Path.Combine(Folder, "done.txt"), string.Join(",", shots));
            Assert.Pass("Captured: " + string.Join(", ", shots));
        }

        private static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        private static Transform Page(Transform menu, string name) =>
            menu.Find("MenuShell/MenuContent/" + name + "Panel");

        private static void Click(Button button)
        {
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute<IPointerClickHandler>(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }
    }
}
