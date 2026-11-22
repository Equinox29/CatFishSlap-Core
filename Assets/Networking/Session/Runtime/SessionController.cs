using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace CatFishSlap.Phase1
{
    public enum BotDifficulty { Easy, Normal, Hard }

    public sealed class SessionController : MonoBehaviour
    {
        private enum SessionMode { Idle, Connecting, Connected, Stopping }

        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private UnityTransport transport;
        [SerializeField] private SessionState sessionState;
        [SerializeField] private SessionView view;

        private readonly HashSet<ulong> reservedSlots = new HashSet<ulong>();
        private SessionMode mode;
        private float connectDeadline;
        private bool shutdownRequested;
        private string afterStopStatus;
        private string afterStopError;

        public bool IsBotMatch { get; private set; }
        public BotDifficulty SelectedBotDifficulty { get; private set; } = BotDifficulty.Normal;

        private void Awake()
        {
            if (networkManager == null || transport == null || sessionState == null || view == null)
            {
                Debug.LogError("Phase 1 scene references are missing. Recreate the networking scene from the CatFishSlap menu.");
                enabled = false;
                return;
            }

            view.Bind(this);
            view.ShowMenu("Not connected", string.Empty);
            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.EnableSceneManagement = true;
            networkManager.ConnectionApprovalCallback = ApproveConnection;
            networkManager.OnConnectionEvent += OnConnectionEvent;
            sessionState.Changed += RefreshSessionView;
        }

        private void OnDestroy()
        {
            if (networkManager != null)
            {
                if (networkManager.ConnectionApprovalCallback == ApproveConnection)
                {
                    networkManager.ConnectionApprovalCallback = null;
                }
                networkManager.OnConnectionEvent -= OnConnectionEvent;
            }

            if (sessionState != null)
            {
                sessionState.Changed -= RefreshSessionView;
            }
        }

        private void Update()
        {
            if (mode == SessionMode.Connecting && Time.unscaledTime >= connectDeadline)
            {
                StopSession("Not connected", "Connection timed out. Check the IP address and firewall.");
            }

            if (mode == SessionMode.Stopping)
            {
                if (shutdownRequested)
                {
                    shutdownRequested = false;
                    networkManager.Shutdown();
                }

                if (!networkManager.IsListening)
                {
                    mode = SessionMode.Idle;
                    IsBotMatch = false;
                    reservedSlots.Clear();
                    view.ShowMenu(afterStopStatus, afterStopError);
                }

                return;
            }

            if (mode == SessionMode.Connected && !networkManager.IsListening)
            {
                StopSession("Not connected", "The network connection stopped.");
                return;
            }

            if (mode == SessionMode.Connected && networkManager.IsHost && sessionState.IsSpawned)
            {
                var count = networkManager.ConnectedClientsIds.Count;
                if (sessionState.ConnectedPlayers != count)
                {
                    sessionState.SetConnectedPlayers(count);
                }
            }

            if (mode == SessionMode.Connected && sessionState.IsSpawned)
            {
                RefreshSessionView();
            }
        }

        public void Host()
        {
            StartHost(false, BotDifficulty.Normal);
        }

        public void HostBot(BotDifficulty difficulty)
        {
            if (!System.Enum.IsDefined(typeof(BotDifficulty), difficulty)) return;
            StartHost(true, difficulty);
        }

        private void StartHost(bool botMatch, BotDifficulty difficulty)
        {
            if (mode != SessionMode.Idle || networkManager.IsListening)
            {
                return;
            }

            IsBotMatch = botMatch;
            SelectedBotDifficulty = difficulty;
            reservedSlots.Clear();
            transport.SetConnectionData("127.0.0.1", ConnectionPolicy.Port, "0.0.0.0");
            BeginConnecting(botMatch ? "Starting bot match..." : "Starting host...");
            if (!networkManager.StartHost())
            {
                IsBotMatch = false;
                mode = SessionMode.Idle;
                view.ShowMenu("Not connected", "Could not start host. Port 7777 may already be in use.");
            }
            else
            {
                reservedSlots.Remove(networkManager.LocalClientId);
                if (mode == SessionMode.Connecting && networkManager.IsHost)
                {
                    mode = SessionMode.Connected;
                    view.ShowSession(true, IsBotMatch);
                    RefreshSessionView();
                }
            }
        }

        public void Join(string addressInput)
        {
            if (mode != SessionMode.Idle || networkManager.IsListening)
            {
                return;
            }

            IsBotMatch = false;

            if (!ConnectionPolicy.TryGetIPv4Address(addressInput, out var address))
            {
                view.ShowMenu("Not connected", "Enter localhost or a valid IPv4 address.");
                return;
            }

            transport.SetConnectionData(address, ConnectionPolicy.Port);
            BeginConnecting("Connecting...");
            if (!networkManager.StartClient())
            {
                mode = SessionMode.Idle;
                view.ShowMenu("Not connected", "Could not start the client. Try again.");
            }
        }

        public void IncreaseCounter()
        {
            if (mode == SessionMode.Connected && networkManager.IsHost)
            {
                sessionState.IncreaseCounter();
            }
        }

        public void Disconnect()
        {
            if (mode == SessionMode.Connected || mode == SessionMode.Connecting)
            {
                StopSession("Disconnected", string.Empty);
            }
        }

        private void BeginConnecting(string message)
        {
            mode = SessionMode.Connecting;
            connectDeadline = Time.unscaledTime + 15f;
            view.ShowConnecting(message);
        }

        private void StopSession(string status, string error)
        {
            if (mode == SessionMode.Stopping || mode == SessionMode.Idle)
            {
                return;
            }

            mode = SessionMode.Stopping;
            afterStopStatus = status;
            afterStopError = error;
            shutdownRequested = true;
            view.ShowConnecting("Disconnecting...");
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            var hasRoom = networkManager.IsServer && !IsBotMatch &&
                ConnectionPolicy.HasRoom(networkManager.ConnectedClientsIds.Count, reservedSlots.Count);

            response.Approved = hasRoom;
            response.CreatePlayerObject = false;
            response.Pending = false;
            if (hasRoom)
            {
                reservedSlots.Add(request.ClientNetworkId);
            }
            else
            {
                response.Reason = IsBotMatch ? "This is a local bot match." : "Session is full (2/2).";
            }
        }

        private void OnConnectionEvent(NetworkManager manager, ConnectionEventData eventData)
        {
            if (eventData.EventType == ConnectionEvent.ClientConnected)
            {
                OnClientConnected(eventData.ClientId);
            }
            else if (eventData.EventType == ConnectionEvent.ClientDisconnected)
            {
                OnClientDisconnected(eventData.ClientId);
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            reservedSlots.Remove(clientId);
            if (networkManager.IsServer)
            {
                sessionState.SetConnectedPlayers(networkManager.ConnectedClientsIds.Count);
            }

            if (clientId != networkManager.LocalClientId || mode == SessionMode.Stopping)
            {
                return;
            }

            mode = SessionMode.Connected;
            view.ShowSession(networkManager.IsHost, IsBotMatch);
            RefreshSessionView();
        }

        private void OnClientDisconnected(ulong clientId)
        {
            reservedSlots.Remove(clientId);
            if (networkManager.IsServer && clientId != networkManager.LocalClientId)
            {
                sessionState.SetConnectedPlayers(networkManager.ConnectedClientsIds.Count);
                RefreshSessionView();
            }

            if (clientId != networkManager.LocalClientId || mode == SessionMode.Stopping)
            {
                return;
            }

            var reason = networkManager.DisconnectReason;
            if (string.IsNullOrEmpty(reason))
            {
                reason = mode == SessionMode.Connecting
                    ? "Could not connect. Check the host IP address and firewall."
                    : "The host disconnected.";
            }

            StopSession("Not connected", reason);
        }

        private void RefreshSessionView()
        {
            if (mode != SessionMode.Connected)
            {
                return;
            }

            view.SetSessionValues(sessionState.IsSpawned ? sessionState.ConnectedPlayers : -1,
                sessionState.IsSpawned ? sessionState.Counter : 0);
        }
    }
}
