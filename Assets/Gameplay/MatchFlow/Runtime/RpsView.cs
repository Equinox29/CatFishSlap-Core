using Unity.Netcode;
using CatFishSlap.Phase1;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase2
{
    public sealed class RpsView : MonoBehaviour
    {
        [SerializeField] private MatchFlowController controller;
        [SerializeField] private GameObject sessionPanel;
        [SerializeField] private Text phaseText;
        [SerializeField] private Text turnText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text resultText;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Button continueButton;

        private bool continueSubmitted;
        private int displayedTurn;
        private int selectedCardId;
        private RpsCard[] selectedHandSnapshot;
        public int SelectedCardId => selectedCardId;
        public RpsCard[] SelectedHandSnapshot => selectedHandSnapshot;

        private void Awake()
        {
            GetComponent<SessionView>().HideCounterControls();
            for (var i = 0; i < cardButtons.Length; i++)
            {
                var index = i;
                cardButtons[i].onClick.AddListener(() => Select(index));
            }
            continueButton.onClick.AddListener(Continue);
        }

        private void Update()
        {
            if (!sessionPanel.activeSelf || controller == null || !controller.IsSpawned)
            {
                displayedTurn = 0;
                continueSubmitted = false;
                selectedCardId = 0;
                selectedHandSnapshot = null;
                return;
            }

            if (displayedTurn != controller.TurnId)
            {
                displayedTurn = controller.TurnId;
                continueSubmitted = false;
                selectedCardId = 0;
                selectedHandSnapshot = null;
            }

            var phase = controller.Phase;
            var localId = NetworkManager.Singleton.LocalClientId;
            var locked = localId == NetworkManager.ServerClientId ? controller.HostLocked : controller.ClientLocked;
            var hand = controller.LocalHand;
            phaseText.text = "Phase: " + phase;
            turnText.text = phase == RpsPhase.WaitingForPlayers ? "Match starts when both players connect" :
                controller.SlapEnabled ?
                "Round " + controller.MatchPublic.Round + " | P1 " + controller.MatchPublic.Player1Wins +
                " - " + controller.MatchPublic.Player2Wins + " P2 | RPS Turn " + controller.TurnNumber :
                "RPS Turn: " + controller.TurnNumber;
            statusText.text = phase == RpsPhase.WaitingForPlayers ? "Waiting for opponent" :
                phase == RpsPhase.RPSResolution ? "Resolving RPS" :
                phase == RpsPhase.RPSResult ? (continueSubmitted ? "Waiting for opponent" : "RPS result") :
                phase == RpsPhase.BuffDecision ? "Winner choosing modifier" :
                phase == RpsPhase.FishDraw || phase == RpsPhase.FishResolution ||
                phase == RpsPhase.WeightUpdate || phase == RpsPhase.ThresholdCheck ? "Resolving Fish" :
                phase == RpsPhase.SlapPending ? "Slap pending" :
                phase == RpsPhase.HealthPending ? "HP reached zero" :
                locked ? "Selection locked - waiting for opponent" :
                hand.Length == 3 && controller.LocalHandTurnId == controller.TurnId ? "Select an RPS card" : "Receiving hand...";

            var visibleHand = locked && selectedHandSnapshot != null ?
                selectedHandSnapshot : hand;
            for (var i = 0; i < cardButtons.Length; i++)
            {
                var hasCard = i < visibleHand.Length;
                var usedCard = hasCard && locked && visibleHand[i].Id == selectedCardId;
                cardButtons[i].gameObject.SetActive(hasCard && !usedCard);
                if (!hasCard || usedCard) continue;
                cardButtons[i].GetComponentInChildren<Text>().text = visibleHand[i] + "\n±" +
                    RpsRules.Modifier(visibleHand[i].Material) + "kg";
                cardButtons[i].GetComponent<Image>().color = visibleHand[i].Id == selectedCardId ?
                    new Color(0.91f, 0.62f, 0.25f) : new Color(0.12f, 0.57f, 0.48f);
                cardButtons[i].interactable = phase == RpsPhase.RPSSelection && !locked &&
                    controller.LocalHandTurnId == controller.TurnId;
            }
            var result = controller.Result;
            resultText.gameObject.SetActive(phase == RpsPhase.RPSResult && result.Resolved);
            if (resultText.gameObject.activeSelf)
            {
                resultText.text = "Player 1: " + result.Player1Card + "\nPlayer 2: " + result.Player2Card +
                    "\n" + (result.Winner == 0 ? "Tie - no modifier" :
                        "Winner: Player " + result.Winner + " | " + result.WinningMaterial +
                        " | Available modifier: ±" + result.ModifierMagnitudeKg + "kg");
            }
            continueButton.gameObject.SetActive(phase == RpsPhase.RPSResult);
            continueButton.interactable = !continueSubmitted;
        }

        private void Select(int index)
        {
            var hand = controller.LocalHand;
            if (index < hand.Length)
            {
                selectedHandSnapshot = (RpsCard[])hand.Clone();
                selectedCardId = hand[index].Id;
                controller.SubmitCard(selectedCardId, controller.TurnId);
            }
        }

        private void Continue()
        {
            if (continueSubmitted) return;
            continueSubmitted = true;
            controller.Continue(controller.TurnId);
        }
    }
}
