using System;
using System.Collections.Generic;
using Unity.Netcode;

namespace CatFishSlap.Phase3
{
    [Serializable]
    public struct FishCardInstance
    {
        public int InstanceId;
        public int Owner;
        public FishType Type;
        public string DisplayName;
        public int BaseWeightKg;
        public int AppliedModifierKg;
        public int EffectBonusKg;
        public int EffectiveWeightKg;
        public FishZone Zone;
    }

    [Serializable]
    public struct FishPrivatePacket
    {
        public FishCardInstance[] Cards;
        public FishCardInstance LastDraw;
        public bool HasLastDraw;
    }

    [Serializable]
    public struct FishPublicState : INetworkSerializable, IEquatable<FishPublicState>
    {
        public int Player1WeightKg;
        public int Player2WeightKg;
        public int Player1Hp;
        public int Player2Hp;
        public int Player1FishCount;
        public int Player2FishCount;
        public int Player1InkPenaltySeconds;
        public int Player2InkPenaltySeconds;
        public int PendingSlapAttacker;
        public int PendingPufferOwner;
        public int PendingPufferInstanceId;
        public int KnockoutPlayer;
        public bool BuffSubmitted;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Player1WeightKg);
            serializer.SerializeValue(ref Player2WeightKg);
            serializer.SerializeValue(ref Player1Hp);
            serializer.SerializeValue(ref Player2Hp);
            serializer.SerializeValue(ref Player1FishCount);
            serializer.SerializeValue(ref Player2FishCount);
            serializer.SerializeValue(ref Player1InkPenaltySeconds);
            serializer.SerializeValue(ref Player2InkPenaltySeconds);
            serializer.SerializeValue(ref PendingSlapAttacker);
            serializer.SerializeValue(ref PendingPufferOwner);
            serializer.SerializeValue(ref PendingPufferInstanceId);
            serializer.SerializeValue(ref KnockoutPlayer);
            serializer.SerializeValue(ref BuffSubmitted);
        }

        public bool Equals(FishPublicState other) => Player1WeightKg == other.Player1WeightKg &&
            Player2WeightKg == other.Player2WeightKg && Player1Hp == other.Player1Hp &&
            Player2Hp == other.Player2Hp && Player1FishCount == other.Player1FishCount &&
            Player2FishCount == other.Player2FishCount &&
            Player1InkPenaltySeconds == other.Player1InkPenaltySeconds &&
            Player2InkPenaltySeconds == other.Player2InkPenaltySeconds &&
            PendingSlapAttacker == other.PendingSlapAttacker &&
            PendingPufferOwner == other.PendingPufferOwner && KnockoutPlayer == other.KnockoutPlayer &&
            PendingPufferInstanceId == other.PendingPufferInstanceId &&
            BuffSubmitted == other.BuffSubmitted;
    }

    // Server-only match state. Public summaries and owner-only packets are constructed by the controller.
    public sealed class FishMatch
    {
        private readonly FishDefinition[] definitions;
        private readonly Random random;
        private readonly Func<FishType> drawOverride;
        private readonly List<FishCardInstance>[] collections = { new List<FishCardInstance>(), new List<FishCardInstance>() };
        private readonly FishCardInstance[] draws = new FishCardInstance[2];
        private readonly bool[] hasDraw = new bool[2];
        private readonly int[] hp = new int[2];
        private readonly int[] progressBonus = new int[2];
        private readonly int[] inkPenalty = new int[2];
        private int nextInstanceId = 1;
        private int drawIndex;
        private readonly int[] drawOrder = { 0, 1 };
        private bool drawing;
        private bool buffSubmitted;
        private int pendingPufferOwner;
        private int pendingSlapAttacker;
        private int knockoutPlayer;

#if CFS_MULTIPLAYER_TEST
        private readonly Queue<FishType> forcedDraws = new Queue<FishType>();
        public void ForceNextDraw(FishType type) => forcedDraws.Enqueue(type);
#endif

        public int MaxHp { get; }
        public int ThresholdKg { get; }
        public int InkTimePenaltySeconds { get; }
        public int PendingPufferOwner => pendingPufferOwner;
        public int PendingSlapAttacker => pendingSlapAttacker;
        public int KnockoutPlayer => knockoutPlayer;
        public bool Drawing => drawing;
        public bool BuffSubmitted => buffSubmitted;

        public FishMatch(FishDefinition[] fishDefinitions, int seed, int maxHp = 3, int thresholdKg = 15,
            int inkTimePenaltySeconds = 3, Func<FishType> drawOverride = null)
        {
            if (fishDefinitions == null || fishDefinitions.Length != Enum.GetValues(typeof(FishType)).Length)
                throw new ArgumentException("Exactly one definition per Fish type is required.");
            if (maxHp < 1 || thresholdKg < 1 || inkTimePenaltySeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(maxHp));
            definitions = (FishDefinition[])fishDefinitions.Clone();
            var seen = new HashSet<FishType>();
            long weightTotal = 0;
            foreach (var definition in definitions)
            {
                if (!Enum.IsDefined(typeof(FishType), definition.Type) || !seen.Add(definition.Type) ||
                    definition.BaseWeightKg < 0 || definition.DrawWeight < 0 ||
                    string.IsNullOrWhiteSpace(definition.DisplayName))
                    throw new ArgumentException("Invalid or repeated Fish definition.");
                weightTotal += definition.DrawWeight;
            }
            if (weightTotal <= 0 || weightTotal > int.MaxValue)
                throw new ArgumentException("Draw weights must have a positive, bounded total.");
            random = new Random(seed);
            this.drawOverride = drawOverride;
            MaxHp = maxHp;
            ThresholdKg = thresholdKg;
            InkTimePenaltySeconds = inkTimePenaltySeconds;
            hp[0] = hp[1] = maxHp;
        }

        public double Probability(FishType type)
        {
            var total = 0;
            var selected = 0;
            foreach (var definition in definitions)
            {
                total += definition.DrawWeight;
                if (definition.Type == type) selected = definition.DrawWeight;
            }
            return (double)selected / total;
        }

        public FishDefinition Definition(FishType type)
        {
            foreach (var definition in definitions)
                if (definition.Type == type) return definition;
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        public FishType DrawType()
        {
#if CFS_MULTIPLAYER_TEST
            if (forcedDraws.Count > 0) return forcedDraws.Dequeue();
#endif
            if (drawOverride != null)
            {
                var type = drawOverride();
                if (!Enum.IsDefined(typeof(FishType), type)) throw new InvalidOperationException("Invalid test draw.");
                return type;
            }
            var total = 0;
            foreach (var definition in definitions) total += definition.DrawWeight;
            var ticket = random.Next(total);
            foreach (var definition in definitions)
            {
                ticket -= definition.DrawWeight;
                if (ticket < 0) return definition.Type;
            }
            throw new InvalidOperationException("Fish draw weights were invalidated.");
        }

        public int Total(int player)
        {
            var index = Index(player);
            var total = progressBonus[index];
            foreach (var card in collections[index]) total += card.EffectiveWeightKg;
            return Math.Max(0, total);
        }

        public int Hp(int player) => hp[Index(player)];
        public int InkPenalty(int player) => inkPenalty[Index(player)];
        public int ConsumeInkPenalty(int player)
        {
            var index = Index(player);
            var penalty = inkPenalty[index];
            inkPenalty[index] = 0;
            return penalty;
        }

        public int ApplySlapDamage(int defender, int damage)
        {
            if (damage < 0 || pendingSlapAttacker == 0 || defender != 3 - pendingSlapAttacker || drawing)
                throw new InvalidOperationException("Slap damage is unavailable.");
            var index = Index(defender);
            hp[index] = Math.Max(0, hp[index] - damage);
            if (hp[index] == 0) knockoutPlayer = defender;
            return hp[index];
        }

        public void StopDrawsAfterKnockout()
        {
            if (knockoutPlayer == 0) throw new InvalidOperationException("No player was knocked out.");
            drawing = false;
            pendingPufferOwner = 0;
        }
        public FishCardInstance[] Cards(int player) => collections[Index(player)].ToArray();
        public FishPrivatePacket PrivatePacket(int player) => new FishPrivatePacket
        {
            Cards = Cards(player), LastDraw = draws[Index(player)], HasLastDraw = hasDraw[Index(player)]
        };

        public FishPublicState PublicState() => new FishPublicState
        {
            Player1WeightKg = Total(1), Player2WeightKg = Total(2),
            Player1Hp = hp[0], Player2Hp = hp[1],
            Player1FishCount = collections[0].Count, Player2FishCount = collections[1].Count,
            Player1InkPenaltySeconds = inkPenalty[0], Player2InkPenaltySeconds = inkPenalty[1],
            PendingSlapAttacker = pendingSlapAttacker, PendingPufferOwner = pendingPufferOwner,
            PendingPufferInstanceId = pendingPufferOwner == 0 ? 0 : draws[drawOrder[drawIndex]].InstanceId,
            KnockoutPlayer = knockoutPlayer, BuffSubmitted = buffSubmitted
        };

        public bool CanDebuff(int winner) => winner == 1 || winner == 2 ? Total(3 - winner) > 0 : false;

        public void BeginDraws(int winner, int magnitudeKg, BuffChoice choice)
        {
            BeginSelectedDraws(winner, magnitudeKg, choice, DrawType(), DrawType(), 1);
        }

        // Hidden pond slots are assigned on the server before either player picks.
        // firstPlayer controls resolution order, including Pufferfish and knockouts.
        public void BeginSelectedDraws(int winner, int magnitudeKg, BuffChoice choice,
            FishType player1Type, FishType player2Type, int firstPlayer)
        {
            if (drawing || pendingSlapAttacker != 0 || knockoutPlayer != 0 || buffSubmitted)
                throw new InvalidOperationException("Fish draw is unavailable.");
            if (winner < 0 || winner > 2 || magnitudeKg < 0 || magnitudeKg > 3 ||
                (winner == 0 && (choice != BuffChoice.None || magnitudeKg != 0)) ||
                (winner != 0 && (choice == BuffChoice.None || (choice == BuffChoice.Debuff && !CanDebuff(winner)))))
                throw new ArgumentException("Invalid modifier decision.");
            if (firstPlayer != 1 && firstPlayer != 2)
                throw new ArgumentOutOfRangeException(nameof(firstPlayer));
            drawOrder[0] = firstPlayer - 1;
            drawOrder[1] = 2 - firstPlayer;

            for (var player = 1; player <= 2; player++)
            {
                var definition = Definition(player == 1 ? player1Type : player2Type);
                var modifier = winner == player && choice == BuffChoice.Boost ? magnitudeKg :
                    winner != 0 && winner != player && choice == BuffChoice.Debuff ? -magnitudeKg : 0;
                if (definition.Type == FishType.WildSnake) modifier = 0;
                var effective = Math.Max(0, definition.BaseWeightKg + modifier);
                draws[player - 1] = new FishCardInstance
                {
                    InstanceId = nextInstanceId++, Owner = player, Type = definition.Type,
                    DisplayName = definition.DisplayName,
                    BaseWeightKg = definition.BaseWeightKg, AppliedModifierKg = modifier,
                    EffectiveWeightKg = effective, Zone = FishZone.Drawn
                };
                hasDraw[player - 1] = true;
            }
            buffSubmitted = winner != 0;
            drawing = true;
            drawIndex = 0;
        }

        public bool ResolveNext(out string publicEvent)
        {
            publicEvent = string.Empty;
            if (!drawing || pendingPufferOwner != 0) return false;
            if (drawIndex >= 2)
            {
                drawing = false;
                return false;
            }
            var card = draws[drawOrder[drawIndex]];
            if (card.Type == FishType.Pufferfish)
            {
                pendingPufferOwner = card.Owner;
                publicEvent = "Player " + card.Owner + " drew Pufferfish and is choosing a recipient.";
                return true;
            }
            drawIndex++;
            ResolveCard(ref card, card.Owner, out publicEvent);
            draws[drawOrder[drawIndex - 1]] = card;
            if (drawIndex >= 2) drawing = false;
            return true;
        }

        public bool ChoosePufferRecipient(int sender, int recipient, out string publicEvent)
        {
            publicEvent = string.Empty;
            if (!drawing || pendingPufferOwner == 0 || sender != pendingPufferOwner || (recipient != 1 && recipient != 2)) return false;
            var card = draws[drawOrder[drawIndex]];
            if (card.Type != FishType.Pufferfish) return false;
            pendingPufferOwner = 0;
            drawIndex++;
            ResolveCard(ref card, recipient, out publicEvent);
            draws[drawOrder[drawIndex - 1]] = card;
            if (drawIndex >= 2) drawing = false;
            return true;
        }

        private void ResolveCard(ref FishCardInstance card, int recipient, out string publicEvent)
        {
            var definition = Definition(card.Type);
            card.Owner = recipient;
            card.Zone = FishZone.Collection;
            publicEvent = string.Empty;
            if (definition.Effect == FishEffect.GoldenGlow)
            {
                if (hp[recipient - 1] < MaxHp)
                {
                    hp[recipient - 1]++;
                    publicEvent = "Player " + recipient + " restored 1 HP.";
                }
                else
                {
                    card.EffectBonusKg = 2;
                    card.EffectiveWeightKg += 2;
                    publicEvent = "Player " + recipient + " gained 2kg at full HP.";
                }
            }
            collections[recipient - 1].Add(card);
            if (definition.Effect == FishEffect.Pufferfish)
            {
                hp[recipient - 1] = Math.Max(0, hp[recipient - 1] - 1);
                publicEvent = "Pufferfish: Player " + recipient + " gained the Fish and lost 1 HP.";
            }
            else if (definition.Effect == FishEffect.InkSpray)
            {
                inkPenalty[2 - recipient] = InkTimePenaltySeconds;
                publicEvent = "Player " + (3 - recipient) + " has an Ink time penalty.";
            }
            else if (definition.Effect == FishEffect.TailSplash)
            {
                var before = Total(recipient);
                progressBonus[recipient - 1] += Math.Max(0, Math.Min(ThresholdKg, before * 2) - before);
                publicEvent = "Player " + recipient + " doubled Fish progress to " + Total(recipient) + "kg.";
            }
            else if (definition.Effect == FishEffect.FishStolen)
            {
                var victim = recipient - 1;
                // The freshly drawn Snake cannot steal itself; previously collected Fish can be selected.
                var snakeId = card.InstanceId;
                var snakeIndex = collections[victim].FindIndex(item => item.InstanceId == snakeId);
                collections[victim].RemoveAt(snakeIndex);
                if (collections[victim].Count == 0)
                    publicEvent = "Wild Snake revealed: Player " + recipient + " had no Fish to steal.";
                else
                {
                    var stolenIndex = random.Next(collections[victim].Count);
                    var stolen = collections[victim][stolenIndex];
                    collections[victim].RemoveAt(stolenIndex);
                    stolen.Owner = 3 - recipient;
                    collections[stolen.Owner - 1].Add(stolen);
                    publicEvent = "Wild Snake revealed: shuffle; Player " + stolen.Owner +
                        " stole one Fish from Player " + recipient + ".";
                }
                collections[victim].Add(card);
            }
            if (hp[recipient - 1] == 0) knockoutPlayer = recipient;
        }

        public int CheckThreshold(int rpsWinner)
        {
            if (drawing || pendingPufferOwner != 0 || pendingSlapAttacker != 0) return pendingSlapAttacker;
            var first = Total(1) >= ThresholdKg;
            var second = Total(2) >= ThresholdKg;
            if (!first && !second) return 0;
            pendingSlapAttacker = first && second
                ? Total(1) > Total(2) ? 1 : Total(2) > Total(1) ? 2 : rpsWinner != 0 ? rpsWinner : 1
                : first ? 1 : 2;
            return pendingSlapAttacker;
        }

        public bool CompleteSlap(int attacker)
        {
            if (attacker != pendingSlapAttacker || attacker == 0 || drawing) return false;
            collections[attacker - 1].Clear();
            progressBonus[attacker - 1] = 0;
            pendingSlapAttacker = 0;
            buffSubmitted = false;
            return true;
        }

        public void NextTurn()
        {
            if (drawing || pendingSlapAttacker != 0 || knockoutPlayer != 0)
                throw new InvalidOperationException("Cannot start another turn while an effect is pending.");
            buffSubmitted = false;
        }

        private static int Index(int player)
        {
            if (player != 1 && player != 2) throw new ArgumentOutOfRangeException(nameof(player));
            return player - 1;
        }
    }
}
