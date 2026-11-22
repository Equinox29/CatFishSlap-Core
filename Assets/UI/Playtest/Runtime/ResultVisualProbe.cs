#if CFS_MULTIPLAYER_TEST
using System;
using CatFishSlap.Phase1;
using CatFishSlap.Phase3;
using CatFishSlap.Phase4;
using Unity.Netcode;
using UnityEngine;

namespace CatFishSlap.Phase2
{
    // Development-player-only driver. It uses the same public inputs as a human player.
    public sealed class ResultVisualProbe : MonoBehaviour
    {
        private SessionController session;
        private MatchFlowController match;
        private bool started;
        private float nextInput;
        private int lastRpsContinue = -1, lastSlapContinue = -1, lastRoundContinue = -1;
        private int lastReportedRound;
        private int pausedSlapId = -1;
        private bool pauseSlapForInspection;
        private bool reportedFinal;
        private string role;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartProbe()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-cfs-result-visual-probe") >= 0 ||
                Array.IndexOf(args, "-cfs-result-pvp-host") >= 0 ||
                Array.IndexOf(args, "-cfs-result-pvp-client") >= 0)
                new GameObject("ResultVisualProbe").AddComponent<ResultVisualProbe>();
        }

        private void Awake()
        {
            session = FindFirstObjectByType<SessionController>();
            match = FindFirstObjectByType<MatchFlowController>();
            var args = Environment.GetCommandLineArgs();
            pauseSlapForInspection = Array.IndexOf(args, "-cfs-pause-slap-visual") >= 0;
            role = Array.IndexOf(args, "-cfs-result-pvp-host") >= 0 ? "host" :
                Array.IndexOf(args, "-cfs-result-pvp-client") >= 0 ? "client" : "bot";
            if (session == null || match == null)
            {
                Debug.LogError("[CFS-RESULT-PROBE] Missing scene controllers");
                enabled = false;
            }
        }

        private void Update()
        {
            if (!started)
            {
                started = true;
                if (role == "host") session.Host();
                else if (role == "client") session.Join("127.0.0.1");
                else session.HostBot(BotDifficulty.Normal);
                Debug.Log("[CFS-RESULT-PROBE] Session started role=" + role + " screen=" + Screen.width + "x" + Screen.height);
                return;
            }
            if (!match.IsSpawned || !NetworkManager.Singleton.IsConnectedClient ||
                Time.unscaledTime < nextInput) return;
            nextInput = Time.unscaledTime + 0.08f;
            var local = NetworkManager.Singleton.IsHost ? 1 : 2;
            var localLocked = local == 1 ? match.HostLocked : match.ClientLocked;
            if (match.MatchPublic.Round == 1 && lastReportedRound > 1)
            {
                lastRoundContinue = -1;
                lastReportedRound = 0;
            }
            if (match.Phase != RpsPhase.MatchComplete) reportedFinal = false;
            if (pauseSlapForInspection && match.Phase == RpsPhase.SlapPatternSelection &&
                pausedSlapId != match.MatchPublic.SlapId)
            {
                pausedSlapId = match.MatchPublic.SlapId;
                nextInput = Time.unscaledTime + 3f;
                Debug.Log("[CFS-RESULT-PROBE] Paused Slap input for visual inspection id=" + pausedSlapId);
                return;
            }
            switch (match.Phase)
            {
                case RpsPhase.RPSSelection when !localLocked && match.LocalHand.Length == 3:
                    match.SubmitCard(match.LocalHand[0].Id, match.TurnId);
                    break;
                case RpsPhase.RPSResult when lastRpsContinue != match.TurnId:
                    lastRpsContinue = match.TurnId;
                    match.Continue(lastRpsContinue);
                    break;
                case RpsPhase.BuffDecision when match.Result.Winner == local:
                    match.ChooseBuff(BuffChoice.Boost, match.TurnId);
                    break;
                case RpsPhase.FishPick when match.PondPicker == local:
                    for (var slot = 0; slot < match.PondSlots; slot++)
                        if ((match.PondAvailableMask & (1 << slot)) != 0) { match.PickFish(slot, match.TurnId); break; }
                    break;
                case RpsPhase.FishResolution when match.FishPublic.PendingPufferOwner == local:
                    match.ChoosePufferRecipient(3 - local, match.TurnId);
                    break;
                case RpsPhase.SlapPatternSelection when
                    !(local == 1 ? match.MatchPublic.Player1Locked : match.MatchPublic.Player2Locked):
                    var direction = role == "bot" ? 0 : local - 1;
                    match.SubmitSlap(match.MatchPublic.SlapId, direction,
                        role == "bot" ? 1 : direction, direction);
                    break;
                case RpsPhase.SlapResult when lastSlapContinue != match.MatchPublic.SlapId:
                    lastSlapContinue = match.MatchPublic.SlapId;
                    match.ContinueSlap(lastSlapContinue);
                    break;
                case RpsPhase.RoundComplete when match.MatchPublic.MatchWinner == 0 &&
                    lastRoundContinue != match.MatchPublic.Round:
                    lastRoundContinue = match.MatchPublic.Round;
                    match.ContinueRound(lastRoundContinue);
                    break;
                case RpsPhase.MatchComplete when !reportedFinal:
                    reportedFinal = true;
                    Debug.Log("[CFS-RESULT-PROBE] FINAL winner=" + match.MatchPublic.MatchWinner +
                        " score=" + match.MatchPublic.Player1Wins + ":" + match.MatchPublic.Player2Wins);
                    break;
            }
            if (match.MatchPublic.Round != lastReportedRound)
            {
                lastReportedRound = match.MatchPublic.Round;
                Debug.Log("[CFS-RESULT-PROBE] Round=" + lastReportedRound);
            }
        }
    }
}
#endif
