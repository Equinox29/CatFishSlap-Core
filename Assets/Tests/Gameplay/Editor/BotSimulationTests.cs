using System;
using System.Linq;
using CatFishSlap.Phase1;
using CatFishSlap.Phase2;
using CatFishSlap.Phase3;
using CatFishSlap.Phase4;
using NUnit.Framework;

namespace CatFishSlap.Phase6.Tests
{
    public sealed class BotSimulationTests
    {
        private static readonly RpsCard[] Hand =
        {
            new RpsCard(10, RpsSymbol.Rock, RpsMaterial.Copper),
            new RpsCard(11, RpsSymbol.Paper, RpsMaterial.Gold),
            new RpsCard(12, RpsSymbol.Scissors, RpsMaterial.Iron)
        };

        private static BotObservation Observation(int opponentWeight = 0, int ownHp = 3,
            int opponentHp = 3, int winner = 2) => new BotObservation(2, Hand,
            new FishPrivatePacket { Cards = Array.Empty<FishCardInstance>() },
            new FishPublicState { Player1WeightKg = opponentWeight, Player2WeightKg = 4,
                Player1Hp = opponentHp, Player2Hp = ownHp },
            new MatchPublicState { Round = 1 },
            new RpsBattleResult { Winner = winner, ModifierMagnitudeKg = 3 }, 15);

        [TestCase(BotDifficulty.Easy)]
        [TestCase(BotDifficulty.Normal)]
        [TestCase(BotDifficulty.Hard)]
        public void BotOnlyChoosesOwnedCardAndLegalActions(BotDifficulty difficulty)
        {
            var bot = new BotPolicy(difficulty, 141);
            for (var i = 0; i < 100; i++)
            {
                var selectedId = bot.ChooseCard(Observation());
                Assert.That(Hand.Any(card => card.Id == selectedId), Is.True);
                Assert.That(bot.ChooseBuff(Observation()), Is.EqualTo(BuffChoice.Boost));
                Assert.That(bot.ChoosePufferRecipient(Observation()), Is.InRange(1, 2));
                Assert.That(SlapRound.Valid(bot.ChooseSlapPattern(Observation())), Is.True);
            }
        }

        [Test]
        public void ObservationClonesPrivateCardsAndExposesNoOpponentHand()
        {
            var source = (RpsCard[])Hand.Clone();
            var observation = new BotObservation(2, source,
                new FishPrivatePacket { Cards = new[] { new FishCardInstance { InstanceId = 8, Owner = 2 } } },
                default, default, default, 15);
            source[0].Id = 999;
            Assert.That(observation.OwnHand[0].Id, Is.EqualTo(10));
            Assert.That(typeof(BotObservation).GetFields().Any(field => field.Name.Contains("OpponentHand") ||
                field.Name.Contains("OpponentFish")), Is.False);
        }

        [Test]
        public void SameSeedReplaysCompleteBestOfThree()
        {
            var definitions = FishDeckConfig.TemporaryDefaults();
            var first = MatchSimulation.Run(92561, BotDifficulty.Normal, definitions, captureTrace: true);
            var second = MatchSimulation.Run(92561, BotDifficulty.Normal, definitions, captureTrace: true);
            Assert.That(first.Status, Is.EqualTo("PASS"), first.Error);
            Assert.That(first.Rounds, Is.InRange(2, 3));
            Assert.That(second.Trace, Is.EqualTo(first.Trace));
            Assert.That(second.Winner, Is.EqualTo(first.Winner));
            Assert.That(second.Turns, Is.EqualTo(first.Turns));
        }

        [Test]
        public void ZeroProgressConfigurationIsReportedAsStalled()
        {
            var definitions = FishDeckConfig.TemporaryDefaults();
            for (var i = 0; i < definitions.Length; i++)
            {
                definitions[i].DrawWeight = definitions[i].Type == FishType.Tilapia ? 1 : 0;
                definitions[i].BaseWeightKg = 0;
            }
            var result = MatchSimulation.Run(42, BotDifficulty.Easy, definitions,
                thresholdKg: int.MaxValue);
            Assert.That(result.Status, Is.EqualTo("STALLED"), result.Error);
            Assert.That(result.Winner, Is.Zero);
            Assert.That(result.Turns, Is.EqualTo(256));
        }

        [Test]
        public void ConfigurableSafetyBudgetRejectsUnfinishedMatch()
        {
            var result = MatchSimulation.Run(620000, BotDifficulty.Easy,
                FishDeckConfig.TemporaryDefaults(), maxTurnsPerRound: 1);
            Assert.That(result.Status, Is.EqualTo("STALLED"));
            Assert.That(result.Winner, Is.Zero);
            Assert.That(result.Turns, Is.EqualTo(1));
        }

        [Test]
        public void InvalidBotObservationsAndActionsAreRejected()
        {
            var bot = new BotPolicy(BotDifficulty.Normal, 8);
            var empty = new BotObservation(2, Array.Empty<RpsCard>(), default, default,
                default, default, 15);
            Assert.Throws<InvalidOperationException>(() => bot.ChooseCard(empty));
            Assert.Throws<InvalidOperationException>(() => bot.ChooseBuff(Observation(winner: 1)));
            var slap = new SlapRound(2, 1, 0, 10, 10);
            Assert.That(slap.TryLock(2, 2, new[] { 0, 2, 1 }, 0), Is.False);
            Assert.That(slap.TryLock(2, 3, new[] { 0, 1, 1 }, 0), Is.False);
        }

        [Test]
        public void BestOfThreeCanReachRoundThreeAndRejectFurtherAwards()
        {
            var score = new BestOfThree();
            Assert.That(score.Award(1), Is.True);
            Assert.That(score.NextRound(), Is.True);
            Assert.That(score.Award(2), Is.True);
            Assert.That(score.NextRound(), Is.True);
            Assert.That(score.Round, Is.EqualTo(3));
            Assert.That(score.Award(1), Is.True);
            Assert.That(score.MatchWinner, Is.EqualTo(1));
            Assert.That(score.Award(2), Is.False);
            Assert.That(score.NextRound(), Is.False);
        }

        [Test]
        public void ConsecutiveThresholdSlapsResetOnlyAttackersCollection()
        {
            var fishTypes = new[] { FishType.Squid, FishType.Squid, FishType.Squid,
                FishType.Squid, FishType.Squid, FishType.Squid };
            var index = 0;
            var fish = new FishMatch(FishDeckConfig.TemporaryDefaults(), 2,
                drawOverride: () => fishTypes[index++]);
            for (var turn = 0; turn < 3; turn++)
            {
                fish.NextTurn();
                fish.BeginDraws(0, 0, BuffChoice.None);
                while (fish.ResolveNext(out _)) { }
            }
            Assert.That(fish.Total(1), Is.EqualTo(18));
            Assert.That(fish.Total(2), Is.EqualTo(18));
            Assert.That(fish.CheckThreshold(0), Is.EqualTo(1));
            Assert.That(fish.CompleteSlap(1), Is.True);
            Assert.That(fish.Total(1), Is.Zero);
            Assert.That(fish.Total(2), Is.EqualTo(18));
            Assert.That(fish.CheckThreshold(0), Is.EqualTo(2));
        }
    }
}
