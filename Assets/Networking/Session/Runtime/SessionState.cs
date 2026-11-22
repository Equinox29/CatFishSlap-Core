using System;
using Unity.Netcode;

namespace CatFishSlap.Phase1
{
    public sealed class SessionState : NetworkBehaviour
    {
        private readonly NetworkVariable<int> counter = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<int> connectedPlayers = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public int Counter => counter.Value;
        public int ConnectedPlayers => connectedPlayers.Value;
        public event Action Changed;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                counter.Value = 0;
                connectedPlayers.Value = 0;
            }

            counter.OnValueChanged += OnValueChanged;
            connectedPlayers.OnValueChanged += OnValueChanged;
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            counter.OnValueChanged -= OnValueChanged;
            connectedPlayers.OnValueChanged -= OnValueChanged;
            Changed?.Invoke();
        }

        public void SetConnectedPlayers(int count)
        {
            if (IsServer && IsSpawned)
            {
                connectedPlayers.Value = count;
            }
        }

        public void ResetCounter()
        {
            if (IsServer && IsSpawned)
            {
                counter.Value = 0;
            }
        }

        public void IncreaseCounter()
        {
            if (IsServer && IsSpawned)
            {
                counter.Value++;
            }
        }

        private void OnValueChanged(int previous, int current)
        {
            Changed?.Invoke();
        }
    }
}
