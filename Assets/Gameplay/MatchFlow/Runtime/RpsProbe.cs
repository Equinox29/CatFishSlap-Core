#if CFS_MULTIPLAYER_TEST
using System;
using System.IO;
using CatFishSlap.Phase1;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatFishSlap.Phase2
{
    public sealed class RpsProbe : MonoBehaviour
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
            public int handTurnId;
            public RpsCard[] hand;
            public RpsBattleResult result;
            public string rejection;
            public string statusText;
            public string phaseText;
            public string turnText;
            public string resultText;
            public bool resultVisible;
            public bool sessionVisible;
            public bool menuVisible;
            public bool counterVisible;
            public bool[] cardsInteractable;
            public bool continueVisible;
            public bool continueInteractable;
            public bool disconnectInteractable;
            public string addressText;
            public string menuError;
        }

        private SessionController session;
        private SessionState state;
        private SessionView sessionView;
        private MatchFlowController rps;
        private RpsView rpsView;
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
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cfs-rps-probe") >= 0)
                new GameObject("RpsProbe").AddComponent<RpsProbe>();
        }

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            role = Argument(args, "-cfs-role");
            commandFile = Argument(args, "-cfs-command-file");
            snapshotFile = Argument(args, "-cfs-snapshot-file");
            session = FindFirstObjectByType<SessionController>();
            state = FindFirstObjectByType<SessionState>();
            sessionView = FindFirstObjectByType<SessionView>();
            rps = FindFirstObjectByType<MatchFlowController>();
            rpsView = FindFirstObjectByType<RpsView>();
            manager = NetworkManager.Singleton;
            if (string.IsNullOrEmpty(role) || string.IsNullOrEmpty(commandFile) || string.IsNullOrEmpty(snapshotFile) ||
                session == null || state == null || sessionView == null || rps == null || rpsView == null || manager == null)
            {
                Debug.LogError("[CFS-RPS-PROBE] FAIL missing arguments or scene objects");
                Application.Quit(2);
                return;
            }
            Debug.Log("[CFS-RPS-PROBE] READY " + role);
        }

        private void Update()
        {
            if (session == null || Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + 0.15f;
            ReadCommand();
            var json = JsonUtility.ToJson(Capture());
            if (json == lastSnapshot) return;
            try
            {
                File.WriteAllText(snapshotFile, json);
                lastSnapshot = json;
                Debug.Log("[CFS-RPS-PROBE] SNAPSHOT " + json);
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
            Debug.Log("[CFS-RPS-PROBE] COMMAND " + role + " " + command);
            if (command == "host") Press(sessionView.transform.Find("MainMenu/HostButton"));
            else if (command == "join") Press(sessionView.transform.Find("MainMenu/JoinButton"));
            else if (command == "disconnect") Press(sessionView.transform.Find("ConnectedSession/DisconnectButton"));
            else if (command == "continue") Press(rpsView.transform.Find("ConnectedSession/ContinueButton"));
            else if (command == "exit") Application.Quit();
            else if (command.StartsWith("address:"))
                sessionView.transform.Find("MainMenu/IPAddress").GetComponent<InputField>().text = command.Substring(8);
            else if (command.StartsWith("screenshot:"))
            {
                var name = Path.GetFileName(command.Substring(11));
                if (string.IsNullOrEmpty(name)) Fail("Invalid screenshot command");
                else ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(snapshotFile), role + "-" + name + ".png"));
            }
            else if (command.StartsWith("continue-id:"))
            {
                if (!int.TryParse(command.Substring(12), out var turnId)) Fail("Invalid continue-id command");
                else rps.Continue(turnId);
            }
            else if (command.StartsWith("select-slot:"))
            {
                if (!int.TryParse(command.Substring(12), out var index) || index < 0 || index > 2)
                    Fail("Invalid slot command");
                else Press(rpsView.transform.Find("ConnectedSession/RpsCards/Card" + (index + 1)));
            }
            else if (command.StartsWith("select-id:"))
            {
                var values = command.Split(':');
                if (values.Length != 3 || !int.TryParse(values[1], out var cardId) ||
                    !int.TryParse(values[2], out var turnId)) Fail("Invalid select-id command");
                else rps.SubmitCard(cardId, turnId);
            }
            else Fail("Unknown command: " + command);
        }

        private void Press(Transform node)
        {
            var button = node == null ? null : node.GetComponent<Button>();
            if (button == null || !button.gameObject.activeInHierarchy || !button.interactable)
            {
                Fail("Button unavailable: " + (node == null ? "<missing>" : node.name));
                return;
            }
            var eventData = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            if (!ExecuteEvents.Execute<IPointerClickHandler>(button.gameObject, eventData, ExecuteEvents.pointerClickHandler))
                Fail("Pointer handler unavailable: " + button.name);
        }

        private void Fail(string message)
        {
            Debug.LogError("[CFS-RPS-PROBE] FAIL " + message);
            Application.Quit(3);
        }

        private Snapshot Capture()
        {
            var panel = sessionView.transform.Find("ConnectedSession");
            var menu = sessionView.transform.Find("MainMenu");
            var continueButton = panel.Find("ContinueButton").GetComponent<Button>();
            var cardButtons = new bool[3];
            for (var i = 0; i < cardButtons.Length; i++)
            {
                var button = panel.Find("RpsCards/Card" + (i + 1)).GetComponent<Button>();
                cardButtons[i] = button.gameObject.activeInHierarchy && button.interactable;
            }
            return new Snapshot
            {
                role = role,
                lastCommandId = lastCommandId,
                listening = manager.IsListening,
                host = manager.IsHost,
                connected = manager.IsConnectedClient,
                players = state.IsSpawned ? state.ConnectedPlayers : -1,
                phase = (int)rps.Phase,
                turnId = rps.TurnId,
                turnNumber = rps.TurnNumber,
                hostLocked = rps.HostLocked,
                clientLocked = rps.ClientLocked,
                handTurnId = rps.LocalHandTurnId,
                hand = rps.LocalHand,
                result = rps.Result,
                rejection = rps.LastRejection,
                statusText = panel.Find("RpsStatus").GetComponent<Text>().text,
                phaseText = panel.Find("RpsPhase").GetComponent<Text>().text,
                turnText = panel.Find("RpsTurn").GetComponent<Text>().text,
                resultText = panel.Find("RpsResult").GetComponent<Text>().text,
                resultVisible = panel.Find("RpsResult").gameObject.activeInHierarchy,
                sessionVisible = panel.gameObject.activeSelf,
                menuVisible = menu.gameObject.activeSelf,
                counterVisible = panel.Find("IncreaseCounterButton").gameObject.activeSelf,
                cardsInteractable = cardButtons,
                continueVisible = continueButton.gameObject.activeInHierarchy,
                continueInteractable = continueButton.interactable,
                disconnectInteractable = panel.Find("DisconnectButton").GetComponent<Button>().interactable,
                addressText = menu.Find("IPAddress").GetComponent<InputField>().text,
                menuError = menu.Find("ErrorMessage").GetComponent<Text>().text
            };
        }

        private static string Argument(string[] args, string key)
        {
            var index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
#endif
