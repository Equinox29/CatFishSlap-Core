using System;
using Unity.Netcode;

namespace CatFishSlap.Phase2
{
    public enum RpsSymbol { Rock, Paper, Scissors }
    public enum RpsMaterial { Copper, Iron, Gold }
    public enum RpsPhase
    {
        WaitingForPlayers, RPSSelection, RPSResolution, RPSResult, RoundTransition,
        BuffDecision, FishDraw, FishResolution, WeightUpdate, ThresholdCheck, SlapPending, HealthPending,
        RoundStart, SlapPatternSelection, SlapResolution, SlapResult, AttackerWeightReset,
        RoundComplete, MatchComplete, FishPick
    }

    [Serializable]
    public struct RpsCard : INetworkSerializable, IEquatable<RpsCard>
    {
        public int Id;
        public RpsSymbol Symbol;
        public RpsMaterial Material;

        public RpsCard(int id, RpsSymbol symbol, RpsMaterial material)
        {
            Id = id;
            Symbol = symbol;
            Material = material;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Symbol);
            serializer.SerializeValue(ref Material);
        }

        public bool Equals(RpsCard other) => Id == other.Id && Symbol == other.Symbol && Material == other.Material;
        public override string ToString() => Material + " " + Symbol;
    }

    [Serializable]
    public struct RpsBattleResult : INetworkSerializable, IEquatable<RpsBattleResult>
    {
        public int TurnId;
        public int Winner; // 0 = tie, 1 = host, 2 = client
        public RpsCard Player1Card;
        public RpsCard Player2Card;
        public RpsMaterial WinningMaterial;
        public int ModifierMagnitudeKg;
        public bool Resolved;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref TurnId);
            serializer.SerializeValue(ref Winner);
            serializer.SerializeValue(ref Player1Card);
            serializer.SerializeValue(ref Player2Card);
            serializer.SerializeValue(ref WinningMaterial);
            serializer.SerializeValue(ref ModifierMagnitudeKg);
            serializer.SerializeValue(ref Resolved);
        }

        public bool Equals(RpsBattleResult other) => TurnId == other.TurnId && Winner == other.Winner &&
            Player1Card.Equals(other.Player1Card) && Player2Card.Equals(other.Player2Card) &&
            WinningMaterial == other.WinningMaterial && ModifierMagnitudeKg == other.ModifierMagnitudeKg &&
            Resolved == other.Resolved;
    }

    public static class RpsRules
    {
        public static int Compare(RpsCard first, RpsCard second)
        {
            if (first.Symbol == second.Symbol)
            {
                return Math.Sign((int)first.Material - (int)second.Material);
            }

            return (first.Symbol == RpsSymbol.Rock && second.Symbol == RpsSymbol.Scissors) ||
                (first.Symbol == RpsSymbol.Paper && second.Symbol == RpsSymbol.Rock) ||
                (first.Symbol == RpsSymbol.Scissors && second.Symbol == RpsSymbol.Paper) ? 1 : -1;
        }

        public static int Modifier(RpsMaterial material) => 3 - (int)material;

        public static RpsBattleResult Resolve(int turnId, RpsCard first, RpsCard second)
        {
            var comparison = Compare(first, second);
            var winner = comparison > 0 ? 1 : comparison < 0 ? 2 : 0;
            var material = winner == 1 ? first.Material : winner == 2 ? second.Material : default;
            return new RpsBattleResult
            {
                TurnId = turnId,
                Winner = winner,
                Player1Card = first,
                Player2Card = second,
                WinningMaterial = material,
                ModifierMagnitudeKg = winner == 0 ? 0 : Modifier(material),
                Resolved = true
            };
        }

        public static RpsCard[] StartingHand(Random random, ref int nextId)
        {
            var hand = new RpsCard[3];
            for (var i = 0; i < hand.Length; i++)
            {
                hand[i] = new RpsCard(nextId++, (RpsSymbol)i, (RpsMaterial)random.Next(3));
            }
            return hand;
        }

        public static RpsCard Draw(Random random, ref int nextId) =>
            new RpsCard(nextId++, (RpsSymbol)random.Next(3), (RpsMaterial)random.Next(3));
    }
}
