using CatFishSlap.Phase1;
using CatFishSlap.Phase4;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase2
{
    public sealed class MatchStatusView : MonoBehaviour
    {
        [SerializeField] private MatchFlowController controller;
        [SerializeField] private SessionController session;
        [SerializeField] private GameObject overlay;
        [SerializeField] private Text heading;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text patternText;
        [SerializeField] private Text resultText;
        [SerializeField] private GameObject patternControls;
        [SerializeField] private Button[] leftButtons;
        [SerializeField] private Button[] rightButtons;
        [SerializeField] private Button lockButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newMatchButton;
        [SerializeField] private Button menuButton;

        private readonly int[] directions = new int[3];
        private int displayedSlap;
        private int displayedRound;
        private bool submitted;
        private RpsPhase displayedPhase;

        private void Awake()
        {
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                leftButtons[i].onClick.AddListener(() => Select(index, 0));
                rightButtons[i].onClick.AddListener(() => Select(index, 1));
            }
            lockButton.onClick.AddListener(Lock);
            continueButton.onClick.AddListener(Continue);
            newMatchButton.onClick.AddListener(controller.NewMatch);
            menuButton.onClick.AddListener(session.Disconnect);
        }

        private void Update()
        {
            var connected = controller != null && controller.IsSpawned &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient;
            var phase = connected ? controller.Phase : RpsPhase.WaitingForPlayers;
            var visible = connected && (phase == RpsPhase.SlapPending ||
                phase == RpsPhase.SlapPatternSelection || phase == RpsPhase.SlapResolution ||
                phase == RpsPhase.SlapResult || phase == RpsPhase.AttackerWeightReset ||
                phase == RpsPhase.RoundComplete || phase == RpsPhase.MatchComplete);
            overlay.SetActive(visible);
            if (!visible) return;

            var match = controller.MatchPublic;
            if (displayedSlap != match.SlapId || displayedRound != match.Round)
            {
                displayedSlap = match.SlapId;
                displayedRound = match.Round;
                submitted = false;
                for (var i = 0; i < 3; i++) directions[i] = -1;
            }
            if (displayedPhase != phase)
            {
                displayedPhase = phase;
                submitted = false;
            }
            var player = NetworkManager.Singleton.IsHost ? 1 : 2;
            var mineLocked = player == 1 ? match.Player1Locked : match.Player2Locked;
            var otherLocked = player == 1 ? match.Player2Locked : match.Player1Locked;
            var selection = phase == RpsPhase.SlapPatternSelection;
            var result = match.Slap;
            heading.text = phase == RpsPhase.MatchComplete ? "MATCH COMPLETE" :
                phase == RpsPhase.RoundComplete ? "ROUND COMPLETE" :
                "SLAP ROUND | " + (match.Attacker == player ? "YOU ATTACK" : "YOU DEFEND");
            // Scores read from the local player's side, not as "Player 1 / Player 2".
            var mineWins = player == 1 ? match.Player1Wins : match.Player2Wins;
            var theirWins = player == 1 ? match.Player2Wins : match.Player1Wins;
            scoreText.text = "Round " + match.Round + "  |  You " + mineWins + " - " + theirWins + " Rival";
            statusText.text = selection ?
                (mineLocked ? "Pattern locked. " + (otherLocked ? "Resolving..." : "Waiting for opponent") :
                    "Choose three directions | " + (player == 1 ? match.Player1Seconds : match.Player2Seconds) +
                    "s remaining | Opponent " + (otherLocked ? "locked" : "choosing")) :
                phase == RpsPhase.SlapResolution ? match.RevealedSteps < 3
                    ? "Revealing Slap " + (match.RevealedSteps + 1) + " of 3"
                    : "Finalizing Slap result" :
                phase == RpsPhase.SlapResult ? "Both players continue to next Slap or RPS" :
                phase == RpsPhase.RoundComplete ? (match.RoundWinner == player ? "You win this round" : "Rival wins this round") :
                phase == RpsPhase.MatchComplete ? (match.MatchWinner == player ? "You win the match" : "Rival wins the match") : "Preparing Slap";
            patternControls.SetActive(selection);
            lockButton.gameObject.SetActive(selection);
            lockButton.interactable = !mineLocked && !submitted &&
                directions[0] >= 0 && directions[1] >= 0 && directions[2] >= 0;
            for (var i = 0; i < 3; i++)
            {
                leftButtons[i].interactable = selection && !mineLocked && !submitted;
                rightButtons[i].interactable = selection && !mineLocked && !submitted;
                leftButtons[i].GetComponent<Image>().color = Color.white;
                rightButtons[i].GetComponent<Image>().color = Color.white;
                var leftSelected = directions[i] == 0;
                var rightSelected = directions[i] == 1;
                var leftOutline = leftButtons[i].GetComponent<Outline>();
                var rightOutline = rightButtons[i].GetComponent<Outline>();
                if (leftOutline != null) leftOutline.enabled = leftSelected;
                if (rightOutline != null) rightOutline.enabled = rightSelected;
                var leftAccent = leftButtons[i].transform.Find("DockAccent");
                var rightAccent = rightButtons[i].transform.Find("DockAccent");
                if (leftAccent != null) leftAccent.GetComponent<Image>().color = leftSelected ?
                    new Color(0.10f, 0.79f, 0.72f) : new Color(0.48f, 0.27f, 0.14f);
                if (rightAccent != null) rightAccent.GetComponent<Image>().color = rightSelected ?
                    new Color(0.10f, 0.79f, 0.72f) : new Color(0.48f, 0.27f, 0.14f);            }
            patternText.text = selection ? "Your pattern: " + Direction(directions[0]) + " / " +
                Direction(directions[1]) + " / " + Direction(directions[2]) : string.Empty;
            resultText.text = BuildResult(match, phase);
            continueButton.gameObject.SetActive(phase == RpsPhase.SlapResult || phase == RpsPhase.RoundComplete);
            continueButton.interactable = !submitted;
            newMatchButton.gameObject.SetActive(phase == RpsPhase.MatchComplete);
            newMatchButton.interactable = NetworkManager.Singleton.IsHost;
        }

        private static string BuildResult(MatchPublicState match, RpsPhase phase)
        {
            // A Fish effect can end the round after an earlier Slap. Do not present
            // that earlier exchange as the cause of the new round result.
            if ((phase == RpsPhase.RoundComplete || phase == RpsPhase.MatchComplete) &&
                match.Slap.DefenderHp != 0)
                return string.Empty;
            if (!match.Slap.Resolved || phase == RpsPhase.SlapPatternSelection || phase == RpsPhase.SlapPending)
                return string.Empty;
            var slap = match.Slap;
            var shown = phase == RpsPhase.SlapResolution ? match.RevealedSteps : 3;
            var attack = new[] { slap.Attack0, slap.Attack1, slap.Attack2 };
            var defense = new[] { slap.Defense0, slap.Defense1, slap.Defense2 };
            var text = "Attack: " + Direction(attack[0]) + " / " + Direction(attack[1]) + " / " +
                Direction(attack[2]) + "\nDefense: " + Direction(defense[0]) + " / " +
                Direction(defense[1]) + " / " + Direction(defense[2]);
            for (var i = 0; i < shown; i++)
                text += "\nSlap " + (i + 1) + ": " + ((slap.HitMask & (1 << i)) == 0 ? "BLOCKED" : "HIT");
            if (shown == 3) text += "\nTotal damage: " + slap.Damage + " | Defender HP: " + slap.DefenderHp;
            return text;
        }

        private static string Direction(int value) => value == 0 ? "LEFT" : value == 1 ? "RIGHT" : "—";

        private void Select(int index, int direction)
        {
            if (controller.Phase == RpsPhase.SlapPatternSelection && !submitted)
                directions[index] = direction;
        }

        private void Lock()
        {
            if (submitted || directions[0] < 0 || directions[1] < 0 || directions[2] < 0) return;
            submitted = true;
            controller.SubmitSlap(controller.MatchPublic.SlapId, directions[0], directions[1], directions[2]);
        }

        private void Continue()
        {
            if (submitted) return;
            submitted = true;
            if (controller.Phase == RpsPhase.SlapResult) controller.ContinueSlap(controller.MatchPublic.SlapId);
            else if (controller.Phase == RpsPhase.RoundComplete) controller.ContinueRound(controller.MatchPublic.Round);
        }
    }
}
