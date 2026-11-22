#if CFS_MULTIPLAYER_TEST
using System;
using System.IO;
using CatFishSlap.Phase1;
using CatFishSlap.Phase3;
using CatFishSlap.Phase4;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatFishSlap.Phase2
{
    public sealed class GameplayProbe : MonoBehaviour
    {
        [Serializable]
        private sealed class Snapshot
        {
            public string role;
            public int lastCommandId;
            public bool listening;
            public bool host;
            public bool connected;
            public int players;
            public int phase;
            public int turnId;
            public int turnNumber;
            public bool hostLocked;
            public bool clientLocked;
            public RpsCard[] hand;
            public RpsBattleResult result;
            public FishPublicState fish;
            public FishPrivatePacket privateFish;
            public string fishEvent;
            public string rejection;
            public bool sessionVisible;
            public bool menuVisible;
            public bool fishPanelVisible;
            public bool continueVisible;
            public bool continueInteractable;
            public bool boostInteractable;
            public bool debuffInteractable;
            public bool pufferSelfInteractable;
            public bool pufferOpponentInteractable;
            public string player1Text;
            public string player2Text;
            public string collectionText;
            public string opponentText;
            public string drawText;
            public string decisionText;
            public string menuError;
            public MatchPublicState match;
            public bool slapOverlayVisible;
            public bool lockSlapInteractable;
            public bool matchContinueInteractable;
            public bool newMatchInteractable;
            public string slapHeading;
            public string slapStatus;
            public string slapPreview;
            public string slapResult;
        }

        private SessionState state;
        private SessionView sessionView;
        private MatchFlowController rps;
        private NetworkManager manager;
        private string commandFile;
        private string snapshotFile;
        private string role;
        private string lastSnapshot;
        private int lastCommandId;
        private float nextPoll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartProbe()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cfs-fish-probe") >= 0)
                new GameObject("GameplayProbe").AddComponent<GameplayProbe>();
        }

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            role = Argument(args, "-cfs-role");
            commandFile = Argument(args, "-cfs-command-file");
            snapshotFile = Argument(args, "-cfs-snapshot-file");
            state = FindFirstObjectByType<SessionState>();
            sessionView = FindFirstObjectByType<SessionView>();
            rps = FindFirstObjectByType<MatchFlowController>();
            manager = NetworkManager.Singleton;
            if (string.IsNullOrEmpty(role) || string.IsNullOrEmpty(commandFile) || string.IsNullOrEmpty(snapshotFile) ||
                state == null || sessionView == null || rps == null || manager == null || !rps.FishEnabled ||
                sessionView.transform.Find("FishPanel") == null)
            {
                Debug.LogError("[CFS-FISH-PROBE] FAIL missing arguments or Phase 3 scene objects");
                Application.Quit(2);
                return;
            }
            Debug.Log("[CFS-FISH-PROBE] READY " + role);
        }

        private void Update()
        {
            if (state == null || Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + 0.15f;
            ReadCommand();
            var json = JsonUtility.ToJson(Capture());
            if (json == lastSnapshot) return;
            try
            {
                File.WriteAllText(snapshotFile, json);
                lastSnapshot = json;
                Debug.Log("[CFS-FISH-PROBE] SNAPSHOT " + json);
            }
            catch (IOException) { }
        }

        private void ReadCommand()
        {
            if (!File.Exists(commandFile)) return;
            string line;
            try { line = File.ReadAllText(commandFile).Trim(); }
            catch (IOException) { return; }
            var parts = line.Split(new[] { ' ' }, 2);
            if (parts.Length != 2 || !int.TryParse(parts[0], out var id) || id <= lastCommandId) return;
            lastCommandId = id;
            var command = parts[1];
            Debug.Log("[CFS-FISH-PROBE] COMMAND " + role + " " + command);
            if (command == "host") Press("MainMenu/HostButton");
            else if (command == "join") Press("MainMenu/JoinButton");
            else if (command == "disconnect") Press("ConnectedSession/DisconnectButton");
            else if (command == "continue") Press("ConnectedSession/ContinueButton");
            else if (command == "boost") Press("FishPanel/BuffChoices/BoostButton");
            else if (command == "debuff") Press("FishPanel/BuffChoices/DebuffButton");
            else if (command == "puffer-self") Press("FishPanel/PufferChoices/PufferSelfButton");
            else if (command == "puffer-opponent") Press("FishPanel/PufferChoices/PufferOpponentButton");
            else if (command == "exit") Application.Quit();
            else if (command.StartsWith("address:"))
                sessionView.transform.Find("MainMenu/IPAddress").GetComponent<InputField>().text = command.Substring(8);
            else if (command.StartsWith("select-slot:"))
            {
                if (!int.TryParse(command.Substring(12), out var slot) || slot < 0 || slot > 2)
                    Fail("Invalid selection slot");
                else Press("ConnectedSession/RpsCards/Card" + (slot + 1));
            }
            else if (command.StartsWith("select-id:"))
            {
                var values = command.Split(':');
                if (values.Length != 3 || !int.TryParse(values[1], out var card) ||
                    !int.TryParse(values[2], out var turn)) Fail("Invalid selection request");
                else rps.SubmitCard(card, turn);
            }
            else if (command.StartsWith("buff-raw:"))
            {
                var values = command.Split(':');
                if (values.Length != 3 || !int.TryParse(values[1], out var choice) ||
                    !int.TryParse(values[2], out var turn)) Fail("Invalid buff request");
                else rps.ChooseBuff((BuffChoice)choice, turn);
            }
            else if (command.StartsWith("puffer-raw:"))
            {
                var values = command.Split(':');
                if (values.Length != 3 || !int.TryParse(values[1], out var recipient) ||
                    !int.TryParse(values[2], out var turn)) Fail("Invalid Pufferfish request");
                else rps.ChoosePufferRecipient(recipient, turn);
            }
            else if (command.StartsWith("force:"))
            {
                if (!Enum.TryParse(command.Substring(6), out FishType type)) Fail("Invalid forced Fish");
                else rps.ForceNextFishForTest(type);
            }
            else if (command.StartsWith("force-rps:"))
            {
                if (!int.TryParse(command.Substring(10), out var winner) || (winner != 1 && winner != 2))
                    Fail("Invalid forced RPS winner");
                else rps.ForceWinningRpsPairForTest(winner);
            }
            else if (command == "complete-slap") rps.CompleteSlapForTest(rps.TurnId);
            else if (command == "lock-slap") Press("Phase4Overlay/MatchContent/LockPattern");
            else if (command == "continue-slap" || command == "continue-round")
                Press("Phase4Overlay/MatchContent/Actions/Continue");
            else if (command == "new-match") Press("Phase4Overlay/MatchContent/Actions/NewMatch");
            else if (command == "return-menu") Press("Phase4Overlay/MatchContent/Actions/ReturnToMenu");
            else if (command.StartsWith("slap-left:") || command.StartsWith("slap-right:"))
            {
                var values = command.Split(':');
                if (values.Length != 2 || !int.TryParse(values[1], out var slot) || slot < 1 || slot > 3)
                    Fail("Invalid Slap slot");
                else Press("Phase4Overlay/MatchContent/PatternControls/Slap" + slot +
                    (values[0] == "slap-left" ? "/Left" : "/Right"));
            }
            else if (command.StartsWith("slap-raw:"))
            {
                var values = command.Split(':');
                if (values.Length != 5 || !int.TryParse(values[1], out var slapRequestId) ||
                    !int.TryParse(values[2], out var a) || !int.TryParse(values[3], out var b) ||
                    !int.TryParse(values[4], out var c)) Fail("Invalid raw Slap request");
                else rps.SubmitSlap(slapRequestId, a, b, c);
            }
            else if (command.StartsWith("slap-continue-raw:"))
            {
                if (!int.TryParse(command.Substring(18), out var continueId)) Fail("Invalid Slap continue request");
                else rps.ContinueSlap(continueId);
            }
            else if (command.StartsWith("complete-id:"))
            {
                if (!int.TryParse(command.Substring(12), out var turn)) Fail("Invalid Slap completion request");
                else rps.CompleteSlapForTest(turn);
            }
            else Fail("Unknown command: " + command);
        }

        private void Press(string path)
        {
            var node = sessionView.transform.Find(path);
            var button = node == null ? null : node.GetComponent<Button>();
            if (button == null || !button.gameObject.activeInHierarchy || !button.interactable)
            {
                Fail("Button unavailable: " + path);
                return;
            }
            var eventData = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            if (!ExecuteEvents.Execute<IPointerClickHandler>(button.gameObject, eventData, ExecuteEvents.pointerClickHandler))
                Fail("Pointer handler unavailable: " + path);
        }

        private void Fail(string message)
        {
            Debug.LogError("[CFS-FISH-PROBE] FAIL " + message);
            Application.Quit(3);
        }

        private Snapshot Capture()
        {
            var root = sessionView.transform;
            var session = root.Find("ConnectedSession");
            var menu = root.Find("MainMenu");
            var fish = root.Find("FishPanel");
            var continueButton = session.Find("ContinueButton").GetComponent<Button>();
            var snapshot = new Snapshot
            {
                role = role, lastCommandId = lastCommandId,
                listening = manager.IsListening, host = manager.IsHost,
                connected = manager.IsConnectedClient,
                players = state.IsSpawned ? state.ConnectedPlayers : -1,
                phase = (int)rps.Phase, turnId = rps.TurnId, turnNumber = rps.TurnNumber,
                hostLocked = rps.HostLocked, clientLocked = rps.ClientLocked,
                hand = rps.LocalHand, result = rps.Result,
                fish = rps.FishPublic, privateFish = rps.LocalFish,
                fishEvent = rps.LastFishEvent, rejection = rps.LastRejection,
                sessionVisible = session.gameObject.activeSelf, menuVisible = menu.gameObject.activeSelf,
                fishPanelVisible = fish.gameObject.activeSelf,
                continueVisible = continueButton.gameObject.activeInHierarchy,
                continueInteractable = continueButton.interactable,
                boostInteractable = ActiveButton(fish, "BuffChoices/BoostButton"),
                debuffInteractable = ActiveButton(fish, "BuffChoices/DebuffButton"),
                pufferSelfInteractable = ActiveButton(fish, "PufferChoices/PufferSelfButton"),
                pufferOpponentInteractable = ActiveButton(fish, "PufferChoices/PufferOpponentButton"),
                player1Text = fish.Find("Player1Fish").GetComponent<Text>().text,
                player2Text = fish.Find("Player2Fish").GetComponent<Text>().text,
                collectionText = fish.Find("FishCollection/Viewport/Content/OwnFishList").GetComponent<Text>().text,
                opponentText = fish.Find("OpponentFish").GetComponent<Text>().text,
                drawText = fish.Find("LastFishDraw").GetComponent<Text>().text,
                decisionText = fish.Find("FishDecision").GetComponent<Text>().text,
                menuError = menu.Find("ErrorMessage").GetComponent<Text>().text
            };
            if (rps.SlapEnabled)
            {
                var overlay = root.Find("Phase4Overlay");
                var content = overlay.Find("MatchContent");
                snapshot.match = rps.MatchPublic;
                snapshot.slapOverlayVisible = overlay.gameObject.activeSelf;
                snapshot.lockSlapInteractable = ActiveButton(content, "LockPattern");
                snapshot.matchContinueInteractable = ActiveButton(content, "Actions/Continue");
                snapshot.newMatchInteractable = ActiveButton(content, "Actions/NewMatch");
                snapshot.slapHeading = content.Find("Heading").GetComponent<Text>().text;
                snapshot.slapStatus = content.Find("Status").GetComponent<Text>().text;
                snapshot.slapPreview = content.Find("PatternPreview").GetComponent<Text>().text;
                snapshot.slapResult = content.Find("SlapResult").GetComponent<Text>().text;
            }
            return snapshot;
        }

        private static bool ActiveButton(Transform root, string path)
        {
            var button = root.Find(path).GetComponent<Button>();
            return button.gameObject.activeInHierarchy && button.interactable;
        }

        private static string Argument(string[] args, string key)
        {
            var index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
#endif
