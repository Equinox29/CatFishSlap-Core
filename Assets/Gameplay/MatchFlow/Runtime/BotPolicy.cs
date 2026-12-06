using System;
using CatFishSlap.Phase1;
using CatFishSlap.Phase3;
using CatFishSlap.Phase4;

namespace CatFishSlap.Phase2
{
    // The policy receives only its own private cards and the same public state a player can see.
    public readonly struct BotObservation
    {
        public readonly int Player;
        public readonly RpsCard[] OwnHand;
        public readonly FishCardInstance[] OwnFish;
        public readonly FishCardInstance OwnLastDraw;
        public readonly FishPublicState Fish;
        public readonly MatchPublicState Match;
        public readonly RpsBattleResult RpsResult;
        public readonly int ThresholdKg;

        public BotObservation(int player, RpsCard[] ownHand, FishPrivatePacket ownFish,
            FishPublicState fish, MatchPublicState match, RpsBattleResult rpsResult, int thresholdKg)
        {
            if (player != 1 && player != 2) throw new ArgumentOutOfRangeException(nameof(player));
            Player = player;
            OwnHand = ownHand == null ? Array.Empty<RpsCard>() : (RpsCard[])ownHand.Clone();
            OwnFish = ownFish.Cards == null ? Array.Empty<FishCardInstance>() :
                (FishCardInstance[])ownFish.Cards.Clone();
            OwnLastDraw = ownFish.LastDraw;
            Fish = fish;
            Match = match;
            RpsResult = rpsResult;
            ThresholdKg = thresholdKg;
        }

        public int OwnWeight => Player == 1 ? Fish.Player1WeightKg : Fish.Player2WeightKg;
        public int OpponentWeight => Player == 1 ? Fish.Player2WeightKg : Fish.Player1WeightKg;
        public int OwnHp => Player == 1 ? Fish.Player1Hp : Fish.Player2Hp;
        public int OpponentHp => Player == 1 ? Fish.Player2Hp : Fish.Player1Hp;
    }

    public sealed class BotPolicy
    {
        private readonly BotDifficulty difficulty;
        private readonly Random random;

        public BotPolicy(BotDifficulty difficulty, int seed)
        {
            if (!Enum.IsDefined(typeof(BotDifficulty), difficulty))
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            this.difficulty = difficulty;
            random = new Random(seed);
        }

        public int ChooseCard(BotObservation observation)
        {
            if (observation.OwnHand.Length == 0)
                throw new InvalidOperationException("Bot has no RPS card to play.");
            if (difficulty == BotDifficulty.Easy)
                return observation.OwnHand[random.Next(observation.OwnHand.Length)].Id;

            var best = int.MinValue;
            var chosen = observation.OwnHand[0].Id;
            foreach (var card in observation.OwnHand)
            {
                var modifier = RpsRules.Modifier(card.Material);
                var score = difficulty == BotDifficulty.Normal ? (int)card.Material * 2 :
                    (observation.OwnHp <= 1 ? (int)card.Material * 3 : (int)card.Material * 2);
                if (observation.OwnWeight + modifier >= observation.ThresholdKg) score += 5;
                if (difficulty == BotDifficulty.Hard && observation.OpponentWeight >= observation.ThresholdKg - 3)
                    score += (int)card.Material;
                if (score > best || (score == best && random.Next(2) == 0))
                {
                    best = score;
                    chosen = card.Id;
                }
            }
            return chosen;
        }

        public BuffChoice ChooseBuff(BotObservation observation)
        {
            if (observation.RpsResult.Winner != observation.Player)
                throw new InvalidOperationException("Only the RPS winner chooses a modifier.");
            if (observation.OpponentWeight <= 0) return BuffChoice.Boost;
            if (difficulty == BotDifficulty.Easy)
                return random.Next(2) == 0 ? BuffChoice.Boost : BuffChoice.Debuff;
            var modifier = observation.RpsResult.ModifierMagnitudeKg;
            if (observation.OwnWeight + modifier >= observation.ThresholdKg) return BuffChoice.Boost;
            if (difficulty == BotDifficulty.Hard && observation.OwnHp <= 1 &&
                observation.OpponentHp > 1) return BuffChoice.Boost;
            return observation.OpponentWeight >= observation.ThresholdKg - modifier ?
                BuffChoice.Debuff : BuffChoice.Boost;
        }

        // Pond identities are private server state. Bot sees only available positions.
        public int ChoosePondSlot(int availableMask)
        {
            var count = 0;
            for (var slot = 0; slot < 8; slot++)
                if ((availableMask & (1 << slot)) != 0) count++;
            if (count == 0) throw new InvalidOperationException("Pond has no available cards.");
            var chosen = random.Next(count);
            for (var slot = 0; slot < 8; slot++)
            {
                if ((availableMask & (1 << slot)) == 0) continue;
                if (chosen-- == 0) return slot;
            }
            throw new InvalidOperationException("Pond selection failed.");
        }

        public int ChoosePufferRecipient(BotObservation observation)
        {
            if (difficulty == BotDifficulty.Easy) return random.Next(2) == 0 ?
                observation.Player : 3 - observation.Player;
            if (observation.OpponentHp <= 1 || observation.OwnHp <= 1)
                return 3 - observation.Player;
            var weight = observation.OwnLastDraw.EffectiveWeightKg;
            if (observation.OpponentWeight + weight >= observation.ThresholdKg)
                return observation.Player;
            if (difficulty == BotDifficulty.Hard && observation.OwnWeight + weight >= observation.ThresholdKg)
                return observation.Player;
            return 3 - observation.Player;
        }

        public int[] ChooseSlapPattern(BotObservation observation) =>
            new[] { random.Next(SlapRound.MoveCount), random.Next(SlapRound.MoveCount), random.Next(SlapRound.MoveCount) };
    }
}
