using UnityEngine;

namespace CatFishSlap.Phase1
{
    public sealed class SessionView : MonoBehaviour
    {
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject sessionPanel;
        [SerializeField] private UnityEngine.UI.InputField addressInput;
        [SerializeField] private UnityEngine.UI.Button hostButton;
        [SerializeField] private UnityEngine.UI.Button joinButton;
        [SerializeField] private UnityEngine.UI.Button increaseButton;
        [SerializeField] private UnityEngine.UI.Button disconnectButton;
        [SerializeField] private UnityEngine.UI.Text menuStatusText;
        [SerializeField] private UnityEngine.UI.Text menuErrorText;
        [SerializeField] private UnityEngine.UI.Text identityText;
        [SerializeField] private UnityEngine.UI.Text roleText;
        [SerializeField] private UnityEngine.UI.Text playersText;
        [SerializeField] private UnityEngine.UI.Text counterText;
        [SerializeField] private UnityEngine.UI.Text sessionStatusText;

        private bool isHost;
        private bool isBotMatch;
        private bool hideCounterControls;

        public void HideCounterControls()
        {
            hideCounterControls = true;
            increaseButton.gameObject.SetActive(false);
        }

        public void Bind(SessionController controller)
        {
            hostButton.onClick.AddListener(controller.Host);
            joinButton.onClick.AddListener(() => controller.Join(addressInput.text));
            increaseButton.onClick.AddListener(controller.IncreaseCounter);
            disconnectButton.onClick.AddListener(controller.Disconnect);
            addressInput.text = "localhost";
        }

        public void ShowMenu(string status, string error)
        {
            menuPanel.SetActive(true);
            sessionPanel.SetActive(false);
            hostButton.interactable = true;
            joinButton.interactable = true;
            addressInput.interactable = true;
            menuStatusText.text = status;
            menuErrorText.text = error;
        }

        public void ShowConnecting(string status)
        {
            menuPanel.SetActive(true);
            sessionPanel.SetActive(false);
            hostButton.interactable = false;
            joinButton.interactable = false;
            addressInput.interactable = false;
            menuStatusText.text = status;
            menuErrorText.text = string.Empty;
        }

        public void ShowSession(bool host, bool botMatch = false)
        {
            isHost = host;
            isBotMatch = botMatch;
            menuPanel.SetActive(false);
            sessionPanel.SetActive(true);
            identityText.text = host ? "Player 1" : "Player 2";
            roleText.text = botMatch ? "Vs Bot" : host ? "Host" : "Client";
            sessionStatusText.text = "Connected";
            increaseButton.gameObject.SetActive(host && !hideCounterControls);
            increaseButton.interactable = host;
            SetSessionValues(-1, 0);
        }

        public void SetSessionValues(int players, int counter)
        {
            playersText.text = isBotMatch ? "Opponent: Bot" : players < 0 ? "Connected Players: syncing..." :
                "Connected Players: " + players + "/2";
            counterText.text = "Test Counter: " + counter;
            increaseButton.interactable = isHost && players > 0;
        }
    }
}
