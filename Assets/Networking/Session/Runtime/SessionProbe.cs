#if CFS_MULTIPLAYER_TEST
using System;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase1
{
    public sealed class SessionProbe : MonoBehaviour
    {
        [Serializable]
        private sealed class Snapshot
        {
            public string role;
            public int lastCommandId;
            public bool listening;
            public bool host;
            public bool clientConnected;
            public bool stateSpawned;
            public int players;
            public int counter;
            public bool sessionVisible;
            public bool increaseVisible;
            public string identity;
            public string roleText;
            public string playersText;
            public string counterText;
            public string menuStatus;
            public string menuError;
            public string sessionStatus;
        }

        private SessionController controller;
        private SessionState state;
        private SessionView view;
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
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-cfs-probe") < 0)
            {
                return;
            }

            new GameObject("SessionProbe").AddComponent<SessionProbe>();
        }

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            role = Argument(args, "-cfs-role");
            commandFile = Argument(args, "-cfs-command-file");
            snapshotFile = Argument(args, "-cfs-snapshot-file");
            controller = FindFirstObjectByType<SessionController>();
            state = FindFirstObjectByType<SessionState>();
            view = FindFirstObjectByType<SessionView>();
            manager = NetworkManager.Singleton;

            if (string.IsNullOrEmpty(role) || string.IsNullOrEmpty(commandFile) || string.IsNullOrEmpty(snapshotFile) ||
                controller == null || state == null || view == null || manager == null)
            {
                Debug.LogError("[CFS-PROBE] FAIL missing arguments or Phase 1 scene objects");
                Application.Quit(2);
                return;
            }

            Debug.Log("[CFS-PROBE] READY " + role);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextPoll || controller == null)
            {
                return;
            }

            nextPoll = Time.unscaledTime + 0.2f;
            ReadCommand();
            var json = JsonUtility.ToJson(Capture());
            if (json != lastSnapshot)
            {
                try
                {
                    File.WriteAllText(snapshotFile, json);
                    lastSnapshot = json;
                    Debug.Log("[CFS-PROBE] SNAPSHOT " + json);
                }
                catch (IOException) { }
            }
        }

        private void ReadCommand()
        {
            if (!File.Exists(commandFile))
            {
                return;
            }

            string line;
            try
            {
                line = File.ReadAllText(commandFile).Trim();
            }
            catch (IOException)
            {
                return;
            }

            var parts = line.Split(new[] { ' ' }, 2);
            if (parts.Length != 2 || !int.TryParse(parts[0], out var id) || id <= lastCommandId)
            {
                return;
            }

            lastCommandId = id;
            Debug.Log("[CFS-PROBE] COMMAND " + role + " " + line);
            switch (parts[1])
            {
                case "host":
                    Press("MainMenu/HostButton");
                    break;
                case "join":
                    Press("MainMenu/JoinButton");
                    break;
                case "increase":
                    Press("ConnectedSession/IncreaseCounterButton");
                    break;
                case "attempt-client-increase":
                    controller.IncreaseCounter();
                    state.IncreaseCounter();
                    break;
                case "disconnect":
                    Press("ConnectedSession/DisconnectButton");
                    break;
                case "exit":
                    Application.Quit();
                    break;
                default:
                    Debug.LogError("[CFS-PROBE] FAIL unknown command: " + parts[1]);
                    Application.Quit(3);
                    break;
            }
        }

        private void Press(string path)
        {
            var node = view.transform.Find(path);
            var button = node == null ? null : node.GetComponent<Button>();
            if (button == null || !button.gameObject.activeInHierarchy || !button.interactable)
            {
                Debug.LogError("[CFS-PROBE] FAIL button unavailable: " + path);
                Application.Quit(4);
                return;
            }

            button.onClick.Invoke();
        }

        private Snapshot Capture()
        {
            return new Snapshot
            {
                role = role,
                lastCommandId = lastCommandId,
                listening = manager.IsListening,
                host = manager.IsHost,
                clientConnected = manager.IsConnectedClient,
                stateSpawned = state.IsSpawned,
                players = state.IsSpawned ? state.ConnectedPlayers : -1,
                counter = state.IsSpawned ? state.Counter : -1,
                sessionVisible = view.transform.Find("ConnectedSession").gameObject.activeSelf,
                increaseVisible = view.transform.Find("ConnectedSession/IncreaseCounterButton").gameObject.activeSelf,
                identity = ReadText("ConnectedSession/PlayerIdentity"),
                roleText = ReadText("ConnectedSession/Role"),
                playersText = ReadText("ConnectedSession/ConnectedPlayers"),
                counterText = ReadText("ConnectedSession/TestCounter"),
                menuStatus = ReadText("MainMenu/ConnectionStatus"),
                menuError = ReadText("MainMenu/ErrorMessage"),
                sessionStatus = ReadText("ConnectedSession/SessionStatus")
            };
        }

        private string ReadText(string path)
        {
            var node = view.transform.Find(path);
            return node == null ? "<missing>" : node.GetComponent<Text>().text;
        }

        private static string Argument(string[] args, string key)
        {
            var index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
#endif
