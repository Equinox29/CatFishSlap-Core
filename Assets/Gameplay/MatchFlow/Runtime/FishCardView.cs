using System.Text;
using CatFishSlap.Phase3;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase2
{
    public sealed class FishCardView : MonoBehaviour
    {
        [SerializeField] private MatchFlowController controller;
        [SerializeField] private GameObject sessionPanel;
        [SerializeField] private GameObject fishPanel;
        [SerializeField] private Text identityText;
        [SerializeField] private Text player1Text;
        [SerializeField] private Text player2Text;
        [SerializeField] private Image player1Fill;
        [SerializeField] private Image player2Fill;
        [SerializeField] private Text collectionText;
        [SerializeField] private Text opponentText;
        [SerializeField] private Text drawText;
        [SerializeField] private Text eventText;
        [SerializeField] private Text decisionText;
        [SerializeField] private Button boostButton;
        [SerializeField] private Button debuffButton;
        [SerializeField] private Button pufferSelfButton;
        [SerializeField] private Button pufferOpponentButton;

        private bool buffSubmitted;
        private bool pufferSubmitted;
        private int displayedTurn;
        private int displayedPufferId;

        private void Awake()
        {
            boostButton.onClick.AddListener(() => SubmitBuff(BuffChoice.Boost));
            debuffButton.onClick.AddListener(() => SubmitBuff(BuffChoice.Debuff));
            pufferSelfButton.onClick.AddListener(() => SubmitPuffer(false));
            pufferOpponentButton.onClick.AddListener(() => SubmitPuffer(true));
        }

        private void Update()
        {
            var visible = sessionPanel.activeSelf && controller != null && controller.IsSpawned && controller.FishEnabled;
            fishPanel.SetActive(visible);
            if (!visible)
            {
                displayedTurn = 0;
                buffSubmitted = false;
                pufferSubmitted = false;
                displayedPufferId = 0;
                return;
            }
            if (displayedTurn != controller.TurnId)
            {
                displayedTurn = controller.TurnId;
                buffSubmitted = false;
                pufferSubmitted = false;
                displayedPufferId = 0;
            }

            var player = NetworkManager.Singleton.LocalClientId == NetworkManager.ServerClientId ? 1 : 2;
            var state = controller.FishPublic;
            var threshold = controller.FishThresholdKg;
            var waitingForPlayers = controller.Phase == RpsPhase.WaitingForPlayers;
            identityText.text = "Player " + player + (player == 1 ? "  |  Host" : "  |  Client") +
                "  |  Turn " + controller.TurnNumber;
            player1Text.text = "Player 1  " + state.Player1WeightKg + "/" + threshold + "kg  |  HP " +
                (waitingForPlayers ? controller.FishMaxHp : state.Player1Hp) + "/" + controller.FishMaxHp +
                "  |  " + state.Player1FishCount + " Fish";
            player2Text.text = "Player 2  " + state.Player2WeightKg + "/" + threshold + "kg  |  HP " +
                (waitingForPlayers ? controller.FishMaxHp : state.Player2Hp) + "/" + controller.FishMaxHp +
                "  |  " + state.Player2FishCount + " Fish";
            player1Fill.fillAmount = Mathf.Clamp01((float)state.Player1WeightKg / threshold);
            player2Fill.fillAmount = Mathf.Clamp01((float)state.Player2WeightKg / threshold);

            var own = controller.LocalFish;
            var cards = own.Cards;
            var builder = new StringBuilder();
            builder.Append("Your Fish  (").Append(cards.Length).Append(")");
            for (var i = 0; i < cards.Length; i++)
                builder.Append('\n').Append(cards[i].DisplayName).Append("  ").Append(cards[i].EffectiveWeightKg).Append("kg");
            collectionText.text = builder.ToString();
            var opponentCount = player == 1 ? state.Player2FishCount : state.Player1FishCount;
            builder.Clear();
            builder.Append("Opponent Fish (").Append(opponentCount).Append("): ");
            for (var i = 0; i < Mathf.Min(opponentCount, 3); i++) builder.Append("[hidden] ");
            if (opponentCount > 3) builder.Append('+').Append(opponentCount - 3).Append(" more");
            opponentText.text = builder.ToString();
            var ink = player == 1 ? state.Player1InkPenaltySeconds : state.Player2InkPenaltySeconds;
            if (ink > 0) opponentText.text += "  |  Ink: -" + ink + "s next Slap decision";

            drawText.text = own.HasLastDraw ? "Last draw: " + own.LastDraw.DisplayName + "  " +
                own.LastDraw.BaseWeightKg + "kg  " + Signed(own.LastDraw.AppliedModifierKg) +
                "kg modifier  = " + own.LastDraw.EffectiveWeightKg + "kg" : "Last draw: --";
            eventText.text = controller.LastFishEvent;

            var phase = controller.Phase;
            var decision = controller.Result;
            var choosingBuff = phase == RpsPhase.BuffDecision && decision.Winner == player && !state.BuffSubmitted;
            boostButton.gameObject.SetActive(phase == RpsPhase.BuffDecision);
            debuffButton.gameObject.SetActive(phase == RpsPhase.BuffDecision);
            boostButton.interactable = choosingBuff && !buffSubmitted;
            var opponentWeight = player == 1 ? state.Player2WeightKg : state.Player1WeightKg;
            debuffButton.interactable = choosingBuff && !buffSubmitted && opponentWeight > 0;
            var choosingPuffer = phase == RpsPhase.FishResolution && state.PendingPufferOwner == player;
            if (choosingPuffer && displayedPufferId != state.PendingPufferInstanceId)
            {
                displayedPufferId = state.PendingPufferInstanceId;
                pufferSubmitted = false;
            }
            pufferSelfButton.gameObject.SetActive(choosingPuffer);
            pufferOpponentButton.gameObject.SetActive(choosingPuffer);
            pufferSelfButton.interactable = !pufferSubmitted;
            pufferOpponentButton.interactable = !pufferSubmitted;

            decisionText.text = phase == RpsPhase.BuffDecision
                ? decision.Winner == player
                    ? buffSubmitted ? "Choice sent; waiting for Fish draw" : "Choose Boost or Debuff  |  " +
                        decision.ModifierMagnitudeKg + "kg"
                    : "Waiting for RPS winner's modifier choice"
                : choosingPuffer ? pufferSubmitted ? "Recipient sent" : "Pufferfish: choose a recipient"
                : phase == RpsPhase.SlapPending ? "Slap pending: Player " + state.PendingSlapAttacker
                : phase == RpsPhase.HealthPending ? "Player " + state.KnockoutPlayer + " has 0 HP"
                : phase == RpsPhase.FishResolution || phase == RpsPhase.FishDraw ? "Resolving Fish cards"
                : string.Empty;
        }

        private static string Signed(int value) => value >= 0 ? "+" + value : value.ToString();

        private void SubmitBuff(BuffChoice choice)
        {
            if (buffSubmitted) return;
            buffSubmitted = true;
            controller.ChooseBuff(choice, controller.TurnId);
        }

        private void SubmitPuffer(bool opponent)
        {
            if (pufferSubmitted) return;
            pufferSubmitted = true;
            var player = NetworkManager.Singleton.LocalClientId == NetworkManager.ServerClientId ? 1 : 2;
            controller.ChoosePufferRecipient(opponent ? 3 - player : player, controller.TurnId);
        }
    }
}
