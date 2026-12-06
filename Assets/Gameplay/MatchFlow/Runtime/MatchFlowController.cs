using System;
using System.Collections.Generic;
using CatFishSlap.Phase1;
using CatFishSlap.Phase3;
using CatFishSlap.Phase4;
using Unity.Netcode;
using UnityEngine;

namespace CatFishSlap.Phase2
{
    public sealed class MatchFlowController : NetworkBehaviour
    {
        private const ulong BotClientId = ulong.MaxValue;
        private const int PondCardCount = 8;
        private const int PondPickSeconds = 12;
        [SerializeField] private bool enableFish;
        [SerializeField] private FishDeckConfig fishConfig;
        [SerializeField] private bool enableSlap;
        [SerializeField] private int slapDecisionSeconds = 10;
        [SerializeField] private int slapDamagePerHit = 1;
        [SerializeField] private float slapRevealSeconds = 0.7f;
        private readonly NetworkVariable<RpsPhase> phase = new NetworkVariable<RpsPhase>(RpsPhase.WaitingForPlayers,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> turnId = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> turnNumber = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> hostLocked = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> clientLocked = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<RpsBattleResult> result = new NetworkVariable<RpsBattleResult>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<FishPublicState> fishPublic = new NetworkVariable<FishPublicState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<MatchPublicState> matchPublic = new NetworkVariable<MatchPublicState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<byte> rematchReadyMask = new NetworkVariable<byte>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<int> pondAvailableMask = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> pondPicker = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> pondSeconds = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> pondRefillSignal = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // (serial << 2) | BuffChoice, bumped whenever the RPS winner commits a Boost or Debuff.
        private readonly NetworkVariable<int> buffSignal = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly FishType[] pondTypes = new FishType[PondCardCount];
        private readonly FishType[] selectedFish = new FishType[2];
        private BuffChoice pondChoice;
        private int firstPicker;
        private int picksTaken;
        private float nextPondTickAt;
        private float pondTransitionAt;
        private int pendingPondPicker;
        private bool pendingPondResolution;
        // A picked pond card stays gone for this long before a new one floats up.
        private const float PondRefillDelaySeconds = 2.4f;
        private const float RpsResultSeconds = 3.1f, SlapResultSeconds = 2.6f;
        // Long enough for the KO!, then the round won/lost notice, to be read before the next round.
        private float roundCompleteSeconds = 5.2f;
        private readonly float[] pondRefillDueAt = new float[PondCardCount];
        private int pondRefillPending;
        private RpsPhase autoPhase = RpsPhase.WaitingForPlayers;
        private int autoTurn = -1, autoSlap = -1, autoRound = -1;
        private float autoAdvanceAt;
        private float weightHoldUntil;
        private const float FishRevealHoldSeconds = 3.2f;
        private readonly HashSet<ulong> readyPlayers = new HashSet<ulong>();
        private readonly System.Random random = new System.Random();
        private RpsCard[] hostHand;
        private RpsCard[] clientHand;
        private RpsCard[] localHand = Array.Empty<RpsCard>();
        private RpsCard hostChoice;
        private RpsCard clientChoice;
        private ulong remoteClientId;
        private int nextCardId = 1;
        private int nextTurnId = 1;
        private int localHandTurnId;
        private bool matchActive;
        private bool observingConnections;
        private string lastRejection = string.Empty;
        private FishMatch fishMatch;
        private FishPrivatePacket localFish;
        private string lastFishEvent = string.Empty;
        private int lastFishEventSerial;
        private SlapRound slapRound;
        private BestOfThree score;
        private int nextSlapId = 1;
        private float nextRevealAt;
        private bool pendingMatchComplete;
        private SessionController sessionController;
        private BotPolicy bot;
        private bool botMatch;

        public RpsPhase Phase => phase.Value;
        public int TurnId => turnId.Value;
        public int TurnNumber => turnNumber.Value;
        public bool HostLocked => hostLocked.Value;
        public bool ClientLocked => clientLocked.Value;
        public RpsBattleResult Result => result.Value;
        public int LocalHandTurnId => localHandTurnId;
        public string LastRejection => lastRejection;
        public RpsCard[] LocalHand => (RpsCard[])localHand.Clone();
        public bool FishEnabled => enableFish;
        public int PondAvailableMask => pondAvailableMask.Value;
        public int PondPicker => pondPicker.Value;
        public int PondSeconds => pondSeconds.Value;
        public int PondSlots => PondCardCount;
        public int PondRefillSignal => pondRefillSignal.Value;
        public int BuffSignal => buffSignal.Value;
        public FishPublicState FishPublic => fishPublic.Value;
        public FishPrivatePacket LocalFish => new FishPrivatePacket
        {
            Cards = localFish.Cards == null ? Array.Empty<FishCardInstance>() : (FishCardInstance[])localFish.Cards.Clone(),
            LastDraw = localFish.LastDraw, HasLastDraw = localFish.HasLastDraw
        };
        public string LastFishEvent => lastFishEvent;
        public int LastFishEventSerial => lastFishEventSerial;
        public int FishMaxHp => fishConfig == null ? 3 : fishConfig.maxHp;
        public int FishThresholdKg => fishConfig == null ? 15 : fishConfig.slapThresholdKg;
        public int FishInkPenaltySeconds => fishConfig == null ? 3 : fishConfig.inkTimePenaltySeconds;
        public FishDefinition[] FishDefinitions => fishConfig == null ?
            FishDeckConfig.TemporaryDefaults() : fishConfig.Definitions;
        public bool SlapEnabled => enableSlap;
        public MatchPublicState MatchPublic => matchPublic.Value;
        public byte RematchReadyMask => rematchReadyMask.Value;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                sessionController = FindFirstObjectByType<SessionController>();
                botMatch = sessionController != null && sessionController.IsBotMatch;
                bot = botMatch ? new BotPolicy(sessionController.SelectedBotDifficulty, random.Next()) : null;
                NetworkManager.OnConnectionEvent += OnConnectionEvent;
                observingConnections = true;
                matchActive = false;
                hostHand = null;
                clientHand = null;
                readyPlayers.Clear();
                phase.Value = RpsPhase.WaitingForPlayers;
                turnId.Value = 0;
                turnNumber.Value = 0;
                hostLocked.Value = false;
                clientLocked.Value = false;
                result.Value = default;
                fishPublic.Value = default;
                pondAvailableMask.Value = 0;
                pondPicker.Value = 0;
                pondSeconds.Value = 0;
                fishMatch = null;
                matchPublic.Value = default;
                rematchReadyMask.Value = 0;
                slapRound = null;
                score = null;
                pendingMatchComplete = false;
            }
            localFish = default;
            lastFishEvent = string.Empty;
            lastFishEventSerial = 0;
            slapRound = null;
            score = null;
            Debug.Log("[CFS-RPS] Network state spawned. server=" + IsServer);
        }

        public override void OnNetworkDespawn()
        {
            if (observingConnections)
            {
                NetworkManager.OnConnectionEvent -= OnConnectionEvent;
                observingConnections = false;
            }
            localHand = Array.Empty<RpsCard>();
            localHandTurnId = 0;
            lastRejection = string.Empty;
            hostHand = null;
            clientHand = null;
            matchActive = false;
            fishMatch = null;
            localFish = default;
            lastFishEvent = string.Empty;
            lastFishEventSerial = 0;
            bot = null;
            botMatch = false;
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }

            if (matchActive && !PlayersAvailable())
            {
                ResetMatch();
            }
            else if (PlayersAvailable() && !matchActive)
            {
                StartMatch();
            }
            if (!matchActive) return;
            TickAutoAdvance();
            TickPondRefills(); // a picked card is replaced after its delay, even once picking has ended
            if (phase.Value == RpsPhase.FishPick) TickPondPick();
            if (phase.Value == RpsPhase.WeightUpdate) TickWeightHold();
            if (enableSlap)
            {
                if (phase.Value == RpsPhase.SlapPending) BeginSlap();
                else if (phase.Value == RpsPhase.SlapPatternSelection) TickSlap();
                else if (phase.Value == RpsPhase.SlapResolution) TickReveal();
                else if (phase.Value == RpsPhase.RoundComplete && pendingMatchComplete)
                {
                    pendingMatchComplete = false;
                    phase.Value = RpsPhase.MatchComplete;
                }
            }
            if (botMatch) TickBot();
        }

        // Result screens advance on their own: nobody has to press Continue. The two-player
        // handshake is unchanged; the server simply marks both players ready after a short
        // presentation window, so an early manual Continue (tests, probes) remains valid.
        private void TickAutoAdvance()
        {
            var current = phase.Value;
            var state = matchPublic.Value;
            if (current != autoPhase || turnId.Value != autoTurn || state.SlapId != autoSlap ||
                state.Round != autoRound)
            {
                autoPhase = current;
                autoTurn = turnId.Value;
                autoSlap = state.SlapId;
                autoRound = state.Round;
                autoAdvanceAt = Time.unscaledTime + (current == RpsPhase.RPSResult ? RpsResultSeconds :
                    current == RpsPhase.SlapResult ? SlapResultSeconds : roundCompleteSeconds);
                return;
            }
            if (Time.unscaledTime < autoAdvanceAt) return;
            if (current == RpsPhase.RPSResult)
            {
                TryContinue(1, turnId.Value);
                TryContinue(2, turnId.Value);
            }
            else if (current == RpsPhase.SlapResult && slapRound != null)
            {
                // Read the id once: the first call can finish the Slap and clear slapRound.
                var slapId = slapRound.Id;
                TryContinueSlap(1, slapId);
                TryContinueSlap(2, slapId);
            }
            else if (current == RpsPhase.RoundComplete && !pendingMatchComplete && score != null)
            {
                TryContinueRound(1, score.Round);
                TryContinueRound(2, score.Round);
            }
        }

        private void TickPondRefills()
        {
            if (pondRefillPending == 0) return;
            for (var slot = 0; slot < PondCardCount; slot++)
            {
                if ((pondRefillPending & (1 << slot)) == 0 || Time.unscaledTime < pondRefillDueAt[slot]) continue;
                pondRefillPending &= ~(1 << slot);
                pondAvailableMask.Value |= 1 << slot;
                pondRefillSignal.Value = (((pondRefillSignal.Value >> 4) + 1) << 4) | slot;
            }
        }

        private bool PlayersAvailable() => botMatch
            ? sessionController != null && sessionController.IsBotMatch && NetworkManager.IsHost &&
              NetworkManager.ConnectedClientsIds.Count == 1
            : NetworkManager.ConnectedClientsIds.Count == 2 &&
              (!matchActive || RemoteClientConnected());

        private BotObservation ObserveBot() => new BotObservation(2, clientHand,
            fishMatch == null ? default : fishMatch.PrivatePacket(2), fishPublic.Value,
            matchPublic.Value, result.Value, FishThresholdKg);

        private void TickBot()
        {
            bool accepted;
            switch (phase.Value)
            {
                case RpsPhase.RPSSelection when !clientLocked.Value:
                    accepted = TrySelectCard(2, bot.ChooseCard(ObserveBot()), turnId.Value, out var reason);
                    if (!accepted) throw new InvalidOperationException("Bot RPS rejected: " + reason);
                    break;
                case RpsPhase.RPSResult when !readyPlayers.Contains(remoteClientId):
                    if (!TryContinue(2, turnId.Value))
                        throw new InvalidOperationException("Bot RPS continue rejected.");
                    break;
                case RpsPhase.BuffDecision when result.Value.Winner == 2:
                    if (!TryChooseBuff(2, bot.ChooseBuff(ObserveBot()), turnId.Value))
                        throw new InvalidOperationException("Bot buff rejected.");
                    break;
                case RpsPhase.FishPick when pondPicker.Value == 2:
                    if (!TryPickFish(2, bot.ChoosePondSlot(pondAvailableMask.Value), turnId.Value))
                        throw new InvalidOperationException("Bot pond pick rejected.");
                    break;
                case RpsPhase.FishResolution when fishMatch != null && fishMatch.PendingPufferOwner == 2:
                    if (!TryChoosePufferRecipient(2, bot.ChoosePufferRecipient(ObserveBot()), turnId.Value))
                        throw new InvalidOperationException("Bot Pufferfish choice rejected.");
                    break;
                case RpsPhase.SlapPatternSelection when slapRound != null && !slapRound.Locked(2):
                    var pattern = bot.ChooseSlapPattern(ObserveBot());
                    if (!TrySubmitSlap(2, slapRound.Id, pattern[0], pattern[1], pattern[2]))
                        throw new InvalidOperationException("Bot Slap pattern rejected.");
                    break;
                case RpsPhase.SlapResult when !readyPlayers.Contains(remoteClientId):
                    if (!TryContinueSlap(2, slapRound.Id))
                        throw new InvalidOperationException("Bot Slap continue rejected.");
                    break;
                case RpsPhase.RoundComplete when !pendingMatchComplete &&
                    !readyPlayers.Contains(remoteClientId):
                    if (!TryContinueRound(2, score.Round))
                        throw new InvalidOperationException("Bot round continue rejected.");
                    break;
            }
        }

        private void OnConnectionEvent(NetworkManager manager, ConnectionEventData eventData)
        {
            if (IsServer && IsSpawned && matchActive &&
                eventData.EventType == ConnectionEvent.ClientDisconnected && eventData.ClientId == remoteClientId)
            {
                ResetMatch();
            }
        }

        private bool RemoteClientConnected()
        {
            foreach (var id in NetworkManager.ConnectedClientsIds)
            {
                if (id == remoteClientId) return true;
            }
            return false;
        }

        public void SubmitCard(int cardId, int requestedTurnId)
        {
            if (IsSpawned && IsClient)
            {
                SelectCardRpc(cardId, requestedTurnId);
            }
        }

        public void Continue(int requestedTurnId)
        {
            if (IsSpawned && IsClient)
            {
                ContinueRpc(requestedTurnId);
            }
        }

        [Rpc(SendTo.Server)]
        private void SelectCardRpc(int cardId, int requestedTurnId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TrySelectCard(SenderPlayer(sender), cardId, requestedTurnId, out var reason))
                Reject(sender, reason);
        }

        private bool TrySelectCard(int player, int cardId, int requestedTurnId, out string reason)
        {
            reason = null;
            var hand = player == 1 ? hostHand : player == 2 ? clientHand : null;
            if (!matchActive || !PlayersAvailable() || hand == null)
                reason = "Not in a two-player match";
            else if (phase.Value != RpsPhase.RPSSelection || requestedTurnId != turnId.Value)
                reason = "Wrong phase or stale turn";
            else if ((player == 1 && hostLocked.Value) || (player == 2 && clientLocked.Value))
                reason = "Selection already locked";
            if (reason != null) return false;

            var found = false;
            var card = default(RpsCard);
            foreach (var candidate in hand)
            {
                if (candidate.Id != cardId) continue;
                card = candidate;
                found = true;
                break;
            }
            if (!found)
            {
                reason = "Card is not in your hand";
                return false;
            }

            if (player == 1)
            {
                hostChoice = card;
                hostLocked.Value = true;
            }
            else
            {
                clientChoice = card;
                clientLocked.Value = true;
            }
            Debug.Log("[CFS-RPS] LOCK turn=" + turnId.Value + " player=" + player);
            if (hostLocked.Value && clientLocked.Value)
                ResolveTurn();
            return true;
        }

        [Rpc(SendTo.Server)]
        private void ContinueRpc(int requestedTurnId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TryContinue(SenderPlayer(sender), requestedTurnId)) Reject(sender, "Continue unavailable");
        }

        private ulong PlayerToken(int player) => player == 1 ? NetworkManager.ServerClientId : remoteClientId;

        private bool AllReady() => readyPlayers.Contains(NetworkManager.ServerClientId) &&
            readyPlayers.Contains(remoteClientId);

        private bool TryContinue(int player, int requestedTurnId)
        {
            if (!matchActive || !PlayersAvailable() || phase.Value != RpsPhase.RPSResult ||
                requestedTurnId != turnId.Value || (player != 1 && player != 2)) return false;

            readyPlayers.Add(PlayerToken(player));
            Debug.Log("[CFS-RPS] CONTINUE turn=" + turnId.Value + " player=" + player);
            if (AllReady())
            {
                if (!enableFish) BeginTurn();
                else if (result.Value.Winner == 0) BeginFishPick(BuffChoice.None);
                else phase.Value = RpsPhase.BuffDecision;
            }
            return true;
        }

        public void ChooseBuff(BuffChoice choice, int requestedTurnId)
        {
            if (IsSpawned && IsClient) ChooseBuffRpc(choice, requestedTurnId);
        }

        [Rpc(SendTo.Server)]
        private void ChooseBuffRpc(BuffChoice choice, int requestedTurnId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TryChooseBuff(SenderPlayer(sender), choice, requestedTurnId))
                Reject(sender, "Buff decision unavailable");
        }

        private bool TryChooseBuff(int player, BuffChoice choice, int requestedTurnId)
        {
            if (!enableFish || !matchActive || !PlayersAvailable() || fishMatch == null ||
                phase.Value != RpsPhase.BuffDecision || requestedTurnId != turnId.Value ||
                (player != 1 && player != 2) || player != result.Value.Winner ||
                (choice != BuffChoice.Boost && choice != BuffChoice.Debuff) ||
                (choice == BuffChoice.Debuff && !fishMatch.CanDebuff(player)))
                return false;
            buffSignal.Value = (((buffSignal.Value >> 2) + 1) << 2) | (int)choice;
            BeginFishPick(choice);
            return true;
        }

        public void PickFish(int slot, int requestedTurnId)
        {
            if (IsSpawned && IsClient) PickFishRpc(slot, requestedTurnId);
        }

        [Rpc(SendTo.Server)]
        private void PickFishRpc(int slot, int requestedTurnId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TryPickFish(SenderPlayer(sender), slot, requestedTurnId))
                Reject(sender, "Pond pick unavailable or invalid");
        }

        private bool TryPickFish(int player, int slot, int requestedTurnId)
        {
            if (!enableFish || !matchActive || !PlayersAvailable() || fishMatch == null ||
                phase.Value != RpsPhase.FishPick || requestedTurnId != turnId.Value ||
                (player != 1 && player != 2) || player != pondPicker.Value || slot < 0 || slot >= PondCardCount ||
                (pondAvailableMask.Value & (1 << slot)) == 0) return false;
            selectedFish[player - 1] = pondTypes[slot];
            pondTypes[slot] = fishMatch.DrawType();
            // The slot empties now and a fresh card floats up only after PondRefillDelaySeconds.
            pondAvailableMask.Value &= ~(1 << slot);
            pondRefillPending |= 1 << slot;
            pondRefillDueAt[slot] = Time.unscaledTime + PondRefillDelaySeconds;
            picksTaken++;
            Debug.Log("[CFS-POND] PICK turn=" + turnId.Value + " player=" + player + " slot=" + slot);
            pondPicker.Value = 0;
            pondSeconds.Value = 0;
            pondTransitionAt = Time.unscaledTime + 0.85f;
            if (picksTaken == 1) pendingPondPicker = 3 - player;
            else pendingPondResolution = true;
            return true;
        }

        private void FinishFishPick()
        {
            pendingPondResolution = false;
            fishMatch.BeginSelectedDraws(result.Value.Winner, result.Value.ModifierMagnitudeKg,
                pondChoice, selectedFish[0], selectedFish[1], firstPicker);
            phase.Value = RpsPhase.FishDraw;
            PublishFishState();
            SendPrivateFish();
            Debug.Log("[CFS-FISH] DRAW turn=" + turnId.Value + " choice=" + pondChoice + " first=" + firstPicker);
            phase.Value = RpsPhase.FishResolution;
            AdvanceFishResolution();
        }

        private void TickPondPick()
        {
            TickPondRefills();
            if (pondPicker.Value == 0)
            {
                if (Time.unscaledTime < pondTransitionAt) return;
                if (pendingPondResolution) { FinishFishPick(); return; }
                if (pendingPondPicker != 0)
                {
                    pondPicker.Value = pendingPondPicker;
                    pendingPondPicker = 0;
                    pondSeconds.Value = PondPickSeconds;
                    nextPondTickAt = Time.unscaledTime + 1f;
                }
                return;
            }
            if (Time.unscaledTime < nextPondTickAt) return;
            nextPondTickAt = Time.unscaledTime + 1f;
            pondSeconds.Value = Math.Max(0, pondSeconds.Value - 1);
            if (pondSeconds.Value > 0) return;
            var available = new List<int>();
            for (var i = 0; i < PondCardCount; i++)
                if ((pondAvailableMask.Value & (1 << i)) != 0) available.Add(i);
            if (available.Count > 0)
            {
                var player = pondPicker.Value;
                var slot = available[random.Next(available.Count)];
                Debug.Log("[CFS-POND] TIMEOUT player=" + player + " slot=" + slot);
                TryPickFish(player, slot, turnId.Value);
            }
        }

        public void ChoosePufferRecipient(int recipient, int requestedTurnId)
        {
            if (IsSpawned && IsClient) ChoosePufferRecipientRpc(recipient, requestedTurnId);
        }

        [Rpc(SendTo.Server)]
        private void ChoosePufferRecipientRpc(int recipient, int requestedTurnId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TryChoosePufferRecipient(SenderPlayer(sender), recipient, requestedTurnId))
                Reject(sender, "Pufferfish choice unavailable");
        }

        private bool TryChoosePufferRecipient(int player, int recipient, int requestedTurnId)
        {
            if (!enableFish || !matchActive || !PlayersAvailable() || fishMatch == null ||
                phase.Value != RpsPhase.FishResolution || requestedTurnId != turnId.Value ||
                !fishMatch.ChoosePufferRecipient(player, recipient, out var publicEvent))
                return false;
            if (!string.IsNullOrEmpty(publicEvent)) PublishFishEvent(publicEvent);
            PublishFishState();
            SendPrivateFish();
            AdvanceFishResolution();
            return true;
        }

        private int SenderPlayer(ulong sender) => sender == NetworkManager.ServerClientId ? 1 :
            !botMatch && sender == remoteClientId && RemoteClientConnected() ? 2 : 0;

        private void StartMatch()
        {
            rematchReadyMask.Value = 0;
            remoteClientId = botMatch ? BotClientId : 0;
            if (!botMatch)
            {
                foreach (var id in NetworkManager.ConnectedClientsIds)
                    if (id != NetworkManager.ServerClientId) remoteClientId = id;
                if (remoteClientId == NetworkManager.ServerClientId) return;
            }

            if (enableSlap) score = new BestOfThree();
            matchActive = true;
            InitializeRound();
            Debug.Log("[CFS-RPS] MATCH_START host=" + NetworkManager.ServerClientId +
                " opponent=" + (botMatch ? "bot" : remoteClientId.ToString()));
        }

        private void InitializeRound()
        {
            rematchReadyMask.Value = 0;
            pondAvailableMask.Value = 0;
            pondPicker.Value = 0;
            pondSeconds.Value = 0;
            pendingPondPicker = 0;
            pendingPondResolution = false;
            hostHand = RpsRules.StartingHand(random, ref nextCardId);
            clientHand = RpsRules.StartingHand(random, ref nextCardId);
            slapRound = null;
            pendingMatchComplete = false;
            lastFishEvent = string.Empty;
            FishEventRpc(string.Empty);
            readyPlayers.Clear();
            hostLocked.Value = false;
            clientLocked.Value = false;
            if (enableFish)
            {
                var seed = random.Next();
#if CFS_MULTIPLAYER_TEST
                var args = Environment.GetCommandLineArgs();
                var seedIndex = Array.IndexOf(args, "-cfs-fish-seed");
                if (seedIndex >= 0 && seedIndex + 1 < args.Length && int.TryParse(args[seedIndex + 1], out var testSeed))
                    seed = testSeed;
#endif
                fishMatch = new FishMatch(fishConfig == null ? FishDeckConfig.TemporaryDefaults() : fishConfig.Definitions,
                    seed, FishMaxHp, FishThresholdKg, fishConfig == null ? 3 : fishConfig.inkTimePenaltySeconds);
                PublishFishState();
            }
            turnNumber.Value = 0;
            result.Value = default;
            if (enableSlap)
            {
                matchPublic.Value = new MatchPublicState
                {
                    Round = score.Round, Player1Wins = score.Player1Wins, Player2Wins = score.Player2Wins,
                    MatchWinner = score.MatchWinner, RoundWinner = score.RoundWinner
                };
                phase.Value = RpsPhase.RoundStart;
            }
            if (enableFish) SendPrivateFish();
            BeginTurn();
        }

        private void BeginTurn()
        {
            if (enableFish && fishMatch != null)
            {
                fishMatch.NextTurn();
                PublishFishState();
            }
            readyPlayers.Clear();
            hostLocked.Value = false;
            clientLocked.Value = false;
            turnId.Value = nextTurnId++;
            turnNumber.Value++;
            phase.Value = RpsPhase.RPSSelection;
            SendHands();
            Debug.Log("[CFS-RPS] TURN_START id=" + turnId.Value + " number=" + turnNumber.Value);
        }

        private void BeginFishPick(BuffChoice choice)
        {
            for (var i = 0; i < PondCardCount; i++) pondTypes[i] = fishMatch.DrawType();
            pondChoice = choice;
            picksTaken = 0;
            pendingPondPicker = 0;
            pendingPondResolution = false;
            pondRefillPending = 0;
            firstPicker = result.Value.Winner != 0 ? result.Value.Winner : (turnNumber.Value % 2 == 1 ? 1 : 2);
            pondAvailableMask.Value = (1 << PondCardCount) - 1;
            pondPicker.Value = firstPicker;
            pondSeconds.Value = PondPickSeconds;
            nextPondTickAt = Time.unscaledTime + 1f;
            phase.Value = RpsPhase.FishPick;
            Debug.Log("[CFS-POND] START turn=" + turnId.Value + " first=" + firstPicker + " slots=" + PondCardCount);
        }

        private void AdvanceFishResolution()
        {
            if (enableSlap && fishMatch.KnockoutPlayer != 0)
            {
                fishMatch.StopDrawsAfterKnockout();
                PublishFishState();
                EndRound(fishMatch.KnockoutPlayer);
                return;
            }
            while (fishMatch.ResolveNext(out var publicEvent))
            {
                if (!string.IsNullOrEmpty(publicEvent)) PublishFishEvent(publicEvent);
                PublishFishState();
                SendPrivateFish();
                if (enableSlap && fishMatch.KnockoutPlayer != 0)
                {
                    fishMatch.StopDrawsAfterKnockout();
                    PublishFishState();
                    EndRound(fishMatch.KnockoutPlayer);
                    return;
                }
                if (fishMatch.PendingPufferOwner != 0) return;
            }
            // Hold on the revealed Fish so players can see where each card came from before the round moves on.
            phase.Value = RpsPhase.WeightUpdate;
            PublishFishState();
            weightHoldUntil = Time.unscaledTime + FishRevealHoldSeconds;
        }

        private void TickWeightHold()
        {
            if (Time.unscaledTime < weightHoldUntil) return;
            phase.Value = RpsPhase.ThresholdCheck;
            var attacker = fishMatch.CheckThreshold(result.Value.Winner);
            PublishFishState();
            if (fishMatch.KnockoutPlayer != 0)
            {
                if (enableSlap) EndRound(fishMatch.KnockoutPlayer);
                else
                {
                    phase.Value = RpsPhase.HealthPending;
                    PublishFishEvent("Player " + fishMatch.KnockoutPlayer + " reached 0 HP. Awaiting Slap round.");
                }
            }
            else if (attacker != 0)
            {
                phase.Value = RpsPhase.SlapPending;
                PublishFishEvent("Player " + attacker + " qualified for Slap at " + fishMatch.Total(attacker) + "kg.");
            }
            else BeginTurn();
        }

        private void PublishFishState()
        {
            fishPublic.Value = fishMatch.PublicState();
            Debug.Log("[CFS-FISH] PUBLIC phase=" + phase.Value + " p1=" + fishPublic.Value.Player1WeightKg +
                " p2=" + fishPublic.Value.Player2WeightKg + " hp=" + fishPublic.Value.Player1Hp + "," +
                fishPublic.Value.Player2Hp);
        }

        private void SendPrivateFish()
        {
            var first = fishMatch.PrivatePacket(1);
            localFish = first;
            var second = fishMatch.PrivatePacket(2);
            if (!botMatch)
                FishPrivateRpc(JsonUtility.ToJson(second), RpcTarget.Single(remoteClientId, RpcTargetUse.Temp));
            Debug.Log("[CFS-FISH] PRIVATE counts=" + first.Cards.Length + "," + second.Cards.Length);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void FishPrivateRpc(string payload, RpcParams rpcParams = default)
        {
            localFish = JsonUtility.FromJson<FishPrivatePacket>(payload);
        }

        private void PublishFishEvent(string message)
        {
            Debug.Log("[CFS-FISH] EVENT " + message);
            FishEventRpc(message);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void FishEventRpc(string message) => RecordFishEvent(message);

        private void RecordFishEvent(string message)
        {
            lastFishEvent = message;
            lastFishEventSerial++;
        }

#if CFS_MULTIPLAYER_TEST
        public void ForceNextFishForTest(FishType type)
        {
            if (IsServer && matchActive && fishMatch != null && Enum.IsDefined(typeof(FishType), type))
                fishMatch.ForceNextDraw(type);
        }

        public void ForceWinningRpsPairForTest(int winner)
        {
            if (!IsSpawned || !IsServer || !matchActive || phase.Value != RpsPhase.RPSSelection ||
                hostLocked.Value || clientLocked.Value || hostHand == null || clientHand == null ||
                (winner != 1 && winner != 2)) return;
            var hostCard = hostHand[0];
            var clientCard = clientHand[0];
            hostCard.Symbol = winner == 1 ? RpsSymbol.Rock : RpsSymbol.Scissors;
            clientCard.Symbol = winner == 1 ? RpsSymbol.Scissors : RpsSymbol.Rock;
            hostHand[0] = hostCard;
            clientHand[0] = clientCard;
            SendHands();
        }

        public void CompleteSlapForTest(int requestedTurnId)
        {
            if (IsSpawned && IsClient) CompleteSlapForTestRpc(requestedTurnId);
        }

        [Rpc(SendTo.Server)]
        private void CompleteSlapForTestRpc(int requestedTurnId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!enableFish || enableSlap || !matchActive || SenderPlayer(sender) != 1 || fishMatch == null ||
                phase.Value != RpsPhase.SlapPending || requestedTurnId != turnId.Value ||
                !fishMatch.CompleteSlap(fishMatch.PendingSlapAttacker))
            {
                Reject(sender, "Test Slap completion unavailable");
                return;
            }
            PublishFishState();
            SendPrivateFish();
            BeginTurn();
        }
#endif

        private void ResolveTurn()
        {
            phase.Value = RpsPhase.RPSResolution;
            var resolved = RpsRules.Resolve(turnId.Value, hostChoice, clientChoice);
            hostHand = Replace(hostHand, hostChoice.Id);
            clientHand = Replace(clientHand, clientChoice.Id);
            result.Value = resolved;
            phase.Value = RpsPhase.RPSResult;
            SendHands();
            Debug.Log("[CFS-RPS] RESULT turn=" + resolved.TurnId + " winner=" + resolved.Winner +
                " p1=" + resolved.Player1Card + " p2=" + resolved.Player2Card +
                " modifier=" + resolved.ModifierMagnitudeKg);
        }

        private RpsCard[] Replace(RpsCard[] hand, int usedId)
        {
            var replacement = (RpsCard[])hand.Clone();
            for (var i = 0; i < replacement.Length; i++)
            {
                if (replacement[i].Id != usedId) continue;
                replacement[i] = RpsRules.Draw(random, ref nextCardId);
                return replacement;
            }
            throw new InvalidOperationException("Locked card disappeared before RPS resolution.");
        }

        private void SendHands()
        {
            SetLocalHand(hostHand[0], hostHand[1], hostHand[2], turnId.Value);
            if (!botMatch)
                HandRpc(clientHand[0], clientHand[1], clientHand[2], turnId.Value,
                    RpcTarget.Single(remoteClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void HandRpc(RpsCard first, RpsCard second, RpsCard third, int currentTurn, RpcParams rpcParams = default)
        {
            SetLocalHand(first, second, third, currentTurn);
        }

        private void SetLocalHand(RpsCard first, RpsCard second, RpsCard third, int currentTurn)
        {
            localHand = new[] { first, second, third };
            localHandTurnId = currentTurn;
            Debug.Log("[CFS-RPS] PRIVATE_HAND turn=" + currentTurn + " ids=" + first.Id + "," + second.Id + "," + third.Id);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void RejectionRpc(string reason, RpcParams rpcParams = default)
        {
            lastRejection = reason;
            Debug.LogWarning("[CFS-RPS] REJECT " + reason);
        }

        private void Reject(ulong sender, string reason)
        {
            Debug.LogWarning("[CFS-RPS] REJECT player=" + sender + " reason=" + reason);
            foreach (var id in NetworkManager.ConnectedClientsIds)
            {
                if (id != sender) continue;
                RejectionRpc(reason, RpcTarget.Single(sender, RpcTargetUse.Temp));
                break;
            }
        }

        public void SubmitSlap(int slapId, int first, int second, int third)
        {
            if (IsSpawned && IsClient) SubmitSlapRpc(slapId, first, second, third);
        }

        [Rpc(SendTo.Server)]
        private void SubmitSlapRpc(int slapId, int first, int second, int third, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TrySubmitSlap(SenderPlayer(sender), slapId, first, second, third))
                Reject(sender, "Slap pattern unavailable or invalid");
        }

        private bool TrySubmitSlap(int player, int slapId, int first, int second, int third)
        {
            if (!enableSlap || !matchActive || !PlayersAvailable() ||
                phase.Value != RpsPhase.SlapPatternSelection || slapRound == null ||
                !slapRound.TryLock(player, slapId, new[] { first, second, third }, Time.unscaledTime))
                return false;
            PublishSlapTiming();
            Debug.Log("[CFS-SLAP] LOCK id=" + slapId + " player=" + player);
            if (slapRound.BothLocked) ResolveSlap();
            return true;
        }

        public void ContinueSlap(int slapId)
        {
            if (IsSpawned && IsClient) ContinueSlapRpc(slapId);
        }

        [Rpc(SendTo.Server)]
        private void ContinueSlapRpc(int slapId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TryContinueSlap(SenderPlayer(sender), slapId))
                Reject(sender, "Slap continue unavailable");
        }

        private bool TryContinueSlap(int player, int slapId)
        {
            if (!enableSlap || !matchActive || phase.Value != RpsPhase.SlapResult ||
                !PlayersAvailable() || slapRound == null || slapId != slapRound.Id || player == 0)
                return false;
            readyPlayers.Add(PlayerToken(player));
            if (AllReady())
            {
                slapRound = null;
                phase.Value = RpsPhase.ThresholdCheck;
                var nextAttacker = fishMatch.CheckThreshold(result.Value.Winner);
                PublishFishState();
                if (nextAttacker != 0)
                {
                    phase.Value = RpsPhase.SlapPending;
                    PublishFishEvent("Player " + nextAttacker + " qualified for Slap at " +
                        fishMatch.Total(nextAttacker) + "kg.");
                }
                else BeginTurn();
            }
            return true;
        }

        public void ContinueRound(int round)
        {
            if (IsSpawned && IsClient) ContinueRoundRpc(round);
        }

        [Rpc(SendTo.Server)]
        private void ContinueRoundRpc(int round, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TryContinueRound(SenderPlayer(sender), round))
                Reject(sender, "Round continue unavailable");
        }

        private bool TryContinueRound(int player, int round)
        {
            if (!enableSlap || !matchActive || phase.Value != RpsPhase.RoundComplete ||
                !PlayersAvailable() || pendingMatchComplete || score == null ||
                round != score.Round || player == 0)
                return false;
            readyPlayers.Add(PlayerToken(player));
            if (AllReady() && score.NextRound()) InitializeRound();
            return true;
        }

        public void NewMatch()
        {
            if (IsSpawned && IsClient) NewMatchRpc();
        }

        public void RequestRematch()
        {
            if (IsSpawned && IsClient) RequestRematchRpc();
        }

        [Rpc(SendTo.Server)]
        private void RequestRematchRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = SenderPlayer(sender);
            if (!enableSlap || !matchActive || phase.Value != RpsPhase.MatchComplete ||
                !PlayersAvailable() || player == 0)
            {
                Reject(sender, "Rematch unavailable");
                return;
            }
            var bit = (byte)(1 << (player - 1));
            if ((rematchReadyMask.Value & bit) != 0) return;
            rematchReadyMask.Value |= bit;
            Debug.Log("[CFS-MATCH] REMATCH_READY player=" + player + " mask=" + rematchReadyMask.Value);
            if (botMatch || rematchReadyMask.Value == 3) RestartMatch();
        }

        [Rpc(SendTo.Server)]
        private void NewMatchRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!enableSlap || !matchActive || phase.Value != RpsPhase.MatchComplete ||
                sender != NetworkManager.ServerClientId || !PlayersAvailable())
            {
                Reject(sender, "New match unavailable");
                return;
            }
            RestartMatch();
        }

        private void RestartMatch()
        {
            score = new BestOfThree();
            InitializeRound();
            Debug.Log("[CFS-MATCH] NEW_MATCH");
        }

        private void BeginSlap()
        {
            if (slapRound != null || fishMatch == null || fishMatch.PendingSlapAttacker == 0) return;
            var attacker = fishMatch.PendingSlapAttacker;
            var firstSeconds = Math.Max(0, slapDecisionSeconds - fishMatch.ConsumeInkPenalty(1));
            var secondSeconds = Math.Max(0, slapDecisionSeconds - fishMatch.ConsumeInkPenalty(2));
            slapRound = new SlapRound(nextSlapId++, attacker, Time.unscaledTime, firstSeconds, secondSeconds);
            readyPlayers.Clear();
            var state = matchPublic.Value;
            state.SlapId = slapRound.Id;
            state.Attacker = attacker;
            state.Slap = default;
            state.RevealedSteps = 0;
            state.Player1Locked = false;
            state.Player2Locked = false;
            matchPublic.Value = state;
            PublishFishState();
            phase.Value = RpsPhase.SlapPatternSelection;
            PublishSlapTiming();
            Debug.Log("[CFS-SLAP] START id=" + slapRound.Id + " attacker=" + attacker +
                " seconds=" + firstSeconds + "," + secondSeconds);
        }

        private void TickSlap()
        {
            var now = Time.unscaledTime;
            var changed = slapRound.Expire(1, now, random) | slapRound.Expire(2, now, random);
            if (changed) Debug.Log("[CFS-SLAP] TIMEOUT id=" + slapRound.Id);
            PublishSlapTiming();
            if (slapRound.BothLocked) ResolveSlap();
        }

        private void PublishSlapTiming()
        {
            var state = matchPublic.Value;
            state.Player1Locked = slapRound.Locked(1);
            state.Player2Locked = slapRound.Locked(2);
            state.Player1Seconds = slapRound.SecondsLeft(1, Time.unscaledTime);
            state.Player2Seconds = slapRound.SecondsLeft(2, Time.unscaledTime);
            matchPublic.Value = state;
        }

        private void ResolveSlap()
        {
            if (phase.Value != RpsPhase.SlapPatternSelection || !slapRound.BothLocked || slapRound.Resolved) return;
            var defender = 3 - slapRound.Attacker;
            var slap = slapRound.Resolve(fishMatch.Hp(defender), slapDamagePerHit);
            var hp = fishMatch.ApplySlapDamage(defender, slap.Damage);
            if (hp != slap.DefenderHp) throw new InvalidOperationException("Slap HP diverged from Fish state.");
            var state = matchPublic.Value;
            state.Slap = slap;
            state.RevealedSteps = 0;
            matchPublic.Value = state;
            PublishFishState();
            phase.Value = RpsPhase.SlapResolution;
            nextRevealAt = Time.unscaledTime + Mathf.Max(0.05f, slapRevealSeconds);
            Debug.Log("[CFS-SLAP] RESOLVE id=" + slap.SlapId + " mask=" + slap.HitMask +
                " damage=" + slap.Damage + " hp=" + hp);
        }

        private void TickReveal()
        {
            if (Time.unscaledTime < nextRevealAt) return;
            var state = matchPublic.Value;
            if (state.RevealedSteps < 3)
            {
                state.RevealedSteps++;
                matchPublic.Value = state;
                nextRevealAt = Time.unscaledTime + Mathf.Max(0.05f, slapRevealSeconds);
                return;
            }
            phase.Value = RpsPhase.SlapResult;
            phase.Value = RpsPhase.AttackerWeightReset;
            if (!fishMatch.CompleteSlap(slapRound.Attacker))
                throw new InvalidOperationException("Attacker Fish reset failed.");
            PublishFishState();
            SendPrivateFish();
            if (fishMatch.KnockoutPlayer != 0) EndRound(fishMatch.KnockoutPlayer);
            else
            {
                readyPlayers.Clear();
                phase.Value = RpsPhase.SlapResult;
            }
        }

        private void EndRound(int defeated)
        {
            if (!enableSlap || score == null || !score.Award(3 - defeated)) return;
            slapRound = null;
            readyPlayers.Clear();
            var state = matchPublic.Value;
            state.RoundWinner = score.RoundWinner;
            state.Player1Wins = score.Player1Wins;
            state.Player2Wins = score.Player2Wins;
            state.MatchWinner = score.MatchWinner;
            matchPublic.Value = state;
            phase.Value = RpsPhase.RoundComplete;
            pendingMatchComplete = score.MatchWinner != 0;
            PublishFishEvent("Player " + score.RoundWinner + " won round " + score.Round + ".");
            Debug.Log("[CFS-MATCH] ROUND_END round=" + score.Round + " winner=" + score.RoundWinner +
                " score=" + score.Player1Wins + "," + score.Player2Wins);
        }

        private void ResetMatch()
        {
            rematchReadyMask.Value = 0;
            matchActive = false;
            hostHand = null;
            clientHand = null;
            localHand = Array.Empty<RpsCard>();
            localHandTurnId = 0;
            readyPlayers.Clear();
            hostLocked.Value = false;
            clientLocked.Value = false;
            phase.Value = RpsPhase.WaitingForPlayers;
            turnNumber.Value = 0;
            pondAvailableMask.Value = 0;
            pondPicker.Value = 0;
            pondSeconds.Value = 0;
            pendingPondPicker = 0;
            pendingPondResolution = false;
            result.Value = default;
            if (enableFish)
            {
                fishMatch = null;
                fishPublic.Value = default;
                localFish = default;
                lastFishEvent = string.Empty;
            }
            slapRound = null;
            score = null;
            pendingMatchComplete = false;
            matchPublic.Value = default;
            Debug.Log("[CFS-RPS] MATCH_RESET");
        }

    }
}
