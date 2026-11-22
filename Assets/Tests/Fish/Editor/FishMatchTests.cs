using System;
using System.Collections.Generic;
using System.Linq;
using CatFishSlap.Phase2;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;

namespace CatFishSlap.Phase3.Tests
{
    public sealed class FishMatchTests
    {
        private static FishMatch Match(params FishType[] order)
        {
            var queue = new Queue<FishType>(order);
            return new FishMatch(FishDeckConfig.TemporaryDefaults(), 17, thresholdKg: 100,
                drawOverride: () => queue.Dequeue());
        }

        private static void Resolve(FishMatch match)
        {
            while (match.Drawing)
            {
                if (match.PendingPufferOwner != 0)
                    Assert.That(match.ChoosePufferRecipient(match.PendingPufferOwner, match.PendingPufferOwner, out _), Is.True);
                else match.ResolveNext(out _);
            }
        }

        private static void Turn(FishMatch match, int winner = 0, int magnitude = 0,
            BuffChoice choice = BuffChoice.None)
        {
            match.BeginDraws(winner, magnitude, choice);
            Resolve(match);
        }

        [Test]
        public void SelectedPondFishResolveInPickerOrder()
        {
            var match = new FishMatch(FishDeckConfig.TemporaryDefaults(), 17, thresholdKg: 100);
            match.BeginSelectedDraws(0, 0, BuffChoice.None,
                FishType.Tilapia, FishType.Mackerel, 2);
            Assert.That(match.ResolveNext(out _), Is.True);
            Assert.That(match.PublicState().Player1FishCount, Is.Zero);
            Assert.That(match.PublicState().Player2FishCount, Is.EqualTo(1));
            Assert.That(match.PrivatePacket(1).Cards, Is.Empty);
            Assert.That(match.ResolveNext(out _), Is.True);
            Assert.That(match.PublicState().Player1FishCount, Is.EqualTo(1));
        }

        [Test]
        public void DefinitionsContainAllNineTypesAndApprovedDefaults()
        {
            var definitions = FishDeckConfig.TemporaryDefaults();
            Assert.That(definitions.Select(item => item.Type).Distinct().Count(), Is.EqualTo(9));
            Assert.That(definitions.Select(item => item.BaseWeightKg), Is.EqualTo(new[] { 3, 4, 5, 6, 4, 5, 6, 0, 0 }));
            Assert.That(definitions.Take(4).All(item => item.Classification == FishClass.Common), Is.True);
            Assert.That(definitions.Skip(4).All(item => item.Classification == FishClass.Special), Is.True);
            Assert.That(definitions[(int)FishType.Whale].Effect, Is.EqualTo(FishEffect.TailSplash));
        }

        [Test]
        public void DrawProbabilitiesNormalizeAndAllTypesRemainPossible()
        {
            var match = new FishMatch(FishDeckConfig.TemporaryDefaults(), 3);
            Assert.That(Enum.GetValues(typeof(FishType)).Cast<FishType>().Sum(match.Probability), Is.EqualTo(1).Within(0.000001));
            Assert.That(Enum.GetValues(typeof(FishType)).Cast<FishType>().All(type => match.Probability(type) > 0), Is.True);
        }

        [Test]
        public void SameSeedProducesSameDrawSequence()
        {
            var first = new FishMatch(FishDeckConfig.TemporaryDefaults(), 12345);
            var second = new FishMatch(FishDeckConfig.TemporaryDefaults(), 12345);
            for (var i = 0; i < 30; i++) Assert.That(first.DrawType(), Is.EqualTo(second.DrawType()));
        }

        [Test]
        public void InvalidFishConfigurationIsRejected()
        {
            var definitions = FishDeckConfig.TemporaryDefaults();
            definitions[0].DrawWeight = -1;
            Assert.Throws<ArgumentException>(() => new FishMatch(definitions, 0));
        }

        [TestCase(FishType.Tilapia, 3)]
        [TestCase(FishType.Mackerel, 4)]
        [TestCase(FishType.Tuna, 5)]
        [TestCase(FishType.Squid, 6)]
        public void CommonFishDrawsIntoCorrectCollection(FishType type, int weight)
        {
            var match = Match(type, type);
            Turn(match);
            Assert.That(match.Cards(1)[0].Type, Is.EqualTo(type));
            Assert.That(match.Cards(1)[0].DisplayName, Is.EqualTo(match.Definition(type).DisplayName));
            Assert.That(match.Cards(1)[0].EffectiveWeightKg, Is.EqualTo(weight));
            Assert.That(match.Total(1), Is.EqualTo(weight));
            Assert.That(match.Total(2), Is.EqualTo(weight));
        }

        [Test]
        public void CardInstancesHaveUniqueIdsAndOriginalType()
        {
            var match = Match(FishType.Tilapia, FishType.Tuna, FishType.Mackerel, FishType.Squid);
            Turn(match);
            match.NextTurn();
            Turn(match);
            var cards = match.Cards(1).Concat(match.Cards(2)).ToArray();
            Assert.That(cards.Select(item => item.InstanceId).Distinct().Count(), Is.EqualTo(4));
            Assert.That(cards.All(item => item.Zone == FishZone.Collection), Is.True);
            Assert.That(cards.All(item => item.Owner == 1 || item.Owner == 2), Is.True);
        }

        [Test]
        public void BoostAppliesToDrawnFishInstanceOnly()
        {
            var match = Match(FishType.Tilapia, FishType.Tuna);
            Turn(match, 1, 3, BuffChoice.Boost);
            Assert.That(match.Cards(1)[0].AppliedModifierKg, Is.EqualTo(3));
            Assert.That(match.Cards(1)[0].EffectiveWeightKg, Is.EqualTo(6));
            Assert.That(match.Cards(2)[0].AppliedModifierKg, Is.Zero);
        }

        [Test]
        public void DebuffRequiresExistingOpponentWeight()
        {
            var match = Match(FishType.Tilapia, FishType.Tuna);
            Assert.That(match.CanDebuff(1), Is.False);
            Assert.Throws<ArgumentException>(() => match.BeginDraws(1, 3, BuffChoice.Debuff));
        }

        [Test]
        public void DebuffReducesOnlyCurrentFishAndClampsToZero()
        {
            var match = Match(FishType.Tilapia, FishType.Tuna, FishType.Mackerel, FishType.Tilapia);
            Turn(match);
            match.NextTurn();
            Turn(match, 1, 3, BuffChoice.Debuff);
            Assert.That(match.Cards(2)[0].EffectiveWeightKg, Is.EqualTo(5));
            Assert.That(match.Cards(2)[1].AppliedModifierKg, Is.EqualTo(-3));
            Assert.That(match.Cards(2)[1].EffectiveWeightKg, Is.Zero);
            Assert.That(match.Total(2), Is.EqualTo(5));
        }

        [Test]
        public void ModifierIsConsumedBeforeNextTurn()
        {
            var match = Match(FishType.Tilapia, FishType.Tilapia, FishType.Tuna, FishType.Tuna);
            Turn(match, 1, 2, BuffChoice.Boost);
            match.NextTurn();
            Turn(match);
            Assert.That(match.Cards(1)[1].AppliedModifierKg, Is.Zero);
            Assert.That(match.PublicState().BuffSubmitted, Is.False);
        }

        [Test]
        public void PufferChoiceCanGiveFishToOpponentAndDamageThem()
        {
            var match = Match(FishType.Pufferfish, FishType.Tilapia);
            match.BeginDraws(0, 0, BuffChoice.None);
            Assert.That(match.ResolveNext(out _), Is.True);
            Assert.That(match.PendingPufferOwner, Is.EqualTo(1));
            Assert.That(match.ChoosePufferRecipient(1, 2, out _), Is.True);
            Resolve(match);
            Assert.That(match.Cards(1), Is.Empty);
            Assert.That(match.Cards(2).Single(item => item.Type == FishType.Pufferfish).Owner, Is.EqualTo(2));
            Assert.That(match.Hp(2), Is.EqualTo(2));
        }

        [Test]
        public void InvalidPufferRecipientAndWrongOwnerAreRejected()
        {
            var match = Match(FishType.Pufferfish, FishType.Tuna);
            match.BeginDraws(0, 0, BuffChoice.None);
            match.ResolveNext(out _);
            Assert.That(match.ChoosePufferRecipient(2, 2, out _), Is.False);
            Assert.That(match.ChoosePufferRecipient(1, 3, out _), Is.False);
            Assert.That(match.PendingPufferOwner, Is.EqualTo(1));
        }

        [Test]
        public void PufferDamageStopsAtZeroHp()
        {
            var match = Match(FishType.Pufferfish, FishType.Tilapia, FishType.Pufferfish, FishType.Tilapia,
                FishType.Pufferfish, FishType.Tilapia);
            for (var turn = 0; turn < 3; turn++)
            {
                Turn(match);
                if (turn < 2) match.NextTurn();
            }
            Assert.That(match.Hp(1), Is.Zero);
            Assert.That(match.KnockoutPlayer, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => match.NextTurn());
        }

        [Test]
        public void GoldenTilapiaHealsOnlyToMaximum()
        {
            var match = Match(FishType.Pufferfish, FishType.Tilapia, FishType.GoldenTilapia, FishType.Tilapia);
            Turn(match);
            Assert.That(match.Hp(1), Is.EqualTo(2));
            match.NextTurn();
            Turn(match);
            Assert.That(match.Hp(1), Is.EqualTo(3));
            Assert.That(match.Cards(1)[1].EffectiveWeightKg, Is.EqualTo(5));
        }

        [Test]
        public void GoldenTilapiaFullHpAddsTwoKgOnce()
        {
            var match = Match(FishType.GoldenTilapia, FishType.Tilapia);
            Turn(match);
            Assert.That(match.Cards(1)[0].EffectBonusKg, Is.EqualTo(2));
            Assert.That(match.Cards(1)[0].EffectiveWeightKg, Is.EqualTo(7));
            Assert.That(match.Total(1), Is.EqualTo(7));
            Assert.That(match.PrivatePacket(1).LastDraw.EffectiveWeightKg, Is.EqualTo(7));
            Assert.That(match.ResolveNext(out _), Is.False);
            Assert.That(match.Total(1), Is.EqualTo(7));
        }

        [Test]
        public void InkSquidAppliesPublicPenaltyToOpponent()
        {
            var match = Match(FishType.InkSquid, FishType.Tilapia);
            Turn(match);
            Assert.That(match.InkPenalty(2), Is.EqualTo(3));
            Assert.That(match.InkPenalty(1), Is.Zero);
            Assert.That(match.PublicState().Player2InkPenaltySeconds, Is.EqualTo(3));
        }

        [Test]
        public void WhaleDoublesFourKgAndStoresSeparateProgress()
        {
            var match = Match(FishType.Mackerel, FishType.Mackerel, FishType.Whale, FishType.Tilapia);
            Turn(match);
            match.NextTurn();
            Turn(match);
            Assert.That(match.Cards(1)[1].BaseWeightKg, Is.Zero);
            Assert.That(match.Cards(1).Sum(item => item.EffectiveWeightKg), Is.EqualTo(4));
            Assert.That(match.Total(1), Is.EqualTo(8));
            Assert.That(match.Total(1), Is.EqualTo(8));
        }

        [Test]
        public void WhaleCapsDoublingAtThreshold()
        {
            var order = new Queue<FishType>(new[] { FishType.Mackerel, FishType.Mackerel,
                FishType.Mackerel, FishType.Mackerel, FishType.Whale, FishType.Tilapia });
            var match = new FishMatch(FishDeckConfig.TemporaryDefaults(), 17, thresholdKg: 15,
                drawOverride: () => order.Dequeue());
            Turn(match);
            match.NextTurn();
            Turn(match);
            match.NextTurn();
            Turn(match);
            Assert.That(match.Total(1), Is.EqualTo(15));
        }

        [Test]
        public void WildSnakeStealsOnePriorFishWithoutDuplicatingIt()
        {
            var match = Match(FishType.Tilapia, FishType.Mackerel, FishType.WildSnake, FishType.Tilapia);
            Turn(match);
            var originalId = match.Cards(1)[0].InstanceId;
            match.NextTurn();
            Turn(match);
            Assert.That(match.Cards(1).Single().Type, Is.EqualTo(FishType.WildSnake));
            var stolen = match.Cards(2).Single(item => item.InstanceId == originalId);
            Assert.That(stolen.Owner, Is.EqualTo(2));
            Assert.That(stolen.EffectiveWeightKg, Is.EqualTo(3));
            Assert.That(match.Total(1), Is.Zero);
            Assert.That(match.Total(2), Is.EqualTo(10));
        }

        [Test]
        public void WildSnakeWithEmptyCollectionDoesNotAttemptTheft()
        {
            var match = Match(FishType.WildSnake, FishType.Tilapia);
            match.BeginDraws(0, 0, BuffChoice.None);
            Assert.That(match.ResolveNext(out var message), Is.True);
            Assert.That(message, Does.Contain("no Fish to steal"));
            Resolve(match);
            Assert.That(match.Total(1), Is.Zero);
            Assert.That(match.Cards(1).Single().Type, Is.EqualTo(FishType.WildSnake));
        }

        [Test]
        public void WildSnakeRemainsWeightlessUnderBoost()
        {
            var match = Match(FishType.WildSnake, FishType.Tilapia);
            Turn(match, 1, 3, BuffChoice.Boost);
            Assert.That(match.Cards(1)[0].EffectiveWeightKg, Is.Zero);
            Assert.That(match.Cards(1)[0].AppliedModifierKg, Is.Zero);
        }

        [Test]
        public void WildSnakeTransferCanCreateThresholdForOtherPlayer()
        {
            var queue = new Queue<FishType>(new[] { FishType.Tuna, FishType.Tuna,
                FishType.WildSnake, FishType.Tuna });
            var match = new FishMatch(FishDeckConfig.TemporaryDefaults(), 17,
                drawOverride: () => queue.Dequeue());
            Turn(match);
            match.NextTurn();
            Turn(match);
            Assert.That(match.Total(1), Is.Zero);
            Assert.That(match.Total(2), Is.EqualTo(15));
            Assert.That(match.Cards(2).Count(card => card.Type == FishType.Tuna), Is.EqualTo(3));
            Assert.That(match.CheckThreshold(1), Is.EqualTo(2));
        }

        [Test]
        public void WhaleCanCreateExactSimultaneousThreshold()
        {
            var queue = new Queue<FishType>(new[] { FishType.Tuna, FishType.Tuna,
                FishType.Tuna, FishType.Tuna, FishType.Whale, FishType.Tuna });
            var match = new FishMatch(FishDeckConfig.TemporaryDefaults(), 17,
                drawOverride: () => queue.Dequeue());
            Turn(match);
            match.NextTurn();
            Turn(match);
            match.NextTurn();
            Turn(match);
            Assert.That(match.Total(1), Is.EqualTo(15));
            Assert.That(match.Total(2), Is.EqualTo(15));
            Assert.That(match.CheckThreshold(2), Is.EqualTo(2));
        }

        [Test]
        public void PufferKnockoutTakesPrecedenceOverNewThreshold()
        {
            var queue = new Queue<FishType>(new[] { FishType.Pufferfish, FishType.Tuna,
                FishType.Pufferfish, FishType.Tuna, FishType.Tuna, FishType.Pufferfish });
            var match = new FishMatch(FishDeckConfig.TemporaryDefaults(), 17,
                drawOverride: () => queue.Dequeue());
            Turn(match, 1, 1, BuffChoice.Boost);
            match.NextTurn();
            Turn(match, 1, 1, BuffChoice.Boost);
            match.NextTurn();
            match.BeginDraws(0, 0, BuffChoice.None);
            Assert.That(match.ResolveNext(out _), Is.True);
            Assert.That(match.Total(1), Is.EqualTo(15));
            Assert.That(match.ResolveNext(out _), Is.True);
            Assert.That(match.PendingPufferOwner, Is.EqualTo(2));
            Assert.That(match.ChoosePufferRecipient(2, 1, out _), Is.True);
            Assert.That(match.Hp(1), Is.Zero);
            Assert.That(match.KnockoutPlayer, Is.EqualTo(1));
            Assert.That(match.Drawing, Is.False);
        }

        [Test]
        public void StolenSpecialDoesNotResolveTwiceAndRetainsWeight()
        {
            var match = Match(FishType.GoldenTilapia, FishType.Tilapia, FishType.WildSnake, FishType.Tilapia);
            Turn(match);
            match.NextTurn();
            Turn(match);
            Assert.That(match.Cards(2).Single(item => item.Type == FishType.GoldenTilapia).EffectiveWeightKg, Is.EqualTo(7));
            Assert.That(match.Hp(2), Is.EqualTo(3));
        }

        [Test]
        public void ThresholdActivatesOnlyOnce()
        {
            var match = Match(FishType.Tuna, FishType.Tilapia);
            Turn(match);
            Assert.That(match.CheckThreshold(1), Is.Zero);
            var fast = new FishMatch(FishDeckConfig.TemporaryDefaults(), 3, thresholdKg: 5,
                drawOverride: () => FishType.Tuna);
            Turn(fast);
            Assert.That(fast.CheckThreshold(1), Is.EqualTo(1));
            Assert.That(fast.CheckThreshold(2), Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => fast.NextTurn());
        }

        [Test]
        public void SimulatedSlapResetsOnlyAttackerAndPreservesDefender()
        {
            var match = new FishMatch(FishDeckConfig.TemporaryDefaults(), 3, thresholdKg: 5,
                drawOverride: () => FishType.Tuna);
            Turn(match);
            var defenderId = match.Cards(2)[0].InstanceId;
            Assert.That(match.CheckThreshold(1), Is.EqualTo(1));
            Assert.That(match.CompleteSlap(2), Is.False);
            Assert.That(match.CompleteSlap(1), Is.True);
            Assert.That(match.Total(1), Is.Zero);
            Assert.That(match.Cards(1), Is.Empty);
            Assert.That(match.Total(2), Is.EqualTo(5));
            Assert.That(match.Cards(2)[0].InstanceId, Is.EqualTo(defenderId));
            Assert.That(match.CompleteSlap(1), Is.False);
        }

        [Test]
        public void NewSessionStartsWithFreshCollectionsHpAndStatus()
        {
            var first = Match(FishType.InkSquid, FishType.Tilapia);
            Turn(first);
            var second = Match(FishType.Tilapia, FishType.Tilapia);
            Assert.That(second.PublicState().Player1FishCount, Is.Zero);
            Assert.That(second.PublicState().Player2InkPenaltySeconds, Is.Zero);
            Assert.That(second.Hp(1), Is.EqualTo(3));
            Assert.That(second.PendingSlapAttacker, Is.Zero);
        }

        [Test]
        public void PrivatePacketsContainOnlyTheOwnersCollection()
        {
            var match = Match(FishType.Tilapia, FishType.Tuna);
            Turn(match);
            Assert.That(match.PrivatePacket(1).Cards.Single().Type, Is.EqualTo(FishType.Tilapia));
            Assert.That(match.PrivatePacket(2).Cards.Single().Type, Is.EqualTo(FishType.Tuna));
            Assert.That(typeof(FishPublicState).GetFields().Any(field => field.FieldType == typeof(FishType) ||
                field.FieldType == typeof(FishCardInstance[])), Is.False);
        }

        [Test]
        public void DuplicatePufferResolutionIsRejected()
        {
            var match = Match(FishType.Pufferfish, FishType.Tilapia);
            match.BeginDraws(0, 0, BuffChoice.None);
            match.ResolveNext(out _);
            Assert.That(match.ChoosePufferRecipient(1, 1, out _), Is.True);
            Assert.That(match.ChoosePufferRecipient(1, 1, out _), Is.False);
            Resolve(match);
            Assert.That(match.Hp(1), Is.EqualTo(2));
        }

        [Test]
        public void TwoPufferfishChoicesHaveDistinctPendingInstanceIds()
        {
            var match = Match(FishType.Pufferfish, FishType.Pufferfish);
            match.BeginDraws(0, 0, BuffChoice.None);
            match.ResolveNext(out _);
            var first = match.PublicState().PendingPufferInstanceId;
            match.ChoosePufferRecipient(1, 1, out _);
            match.ResolveNext(out _);
            Assert.That(match.PublicState().PendingPufferInstanceId, Is.Not.EqualTo(first));
        }

        [Test]
        public void ServerWritePermissionOnPublicFishState()
        {
            var field = typeof(MatchFlowController).GetField("fishPublic",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            var node = new GameObject("FishPermissionTest", typeof(NetworkObject), typeof(MatchFlowController));
            try
            {
                var variable = (NetworkVariable<FishPublicState>)field.GetValue(node.GetComponent<MatchFlowController>());
                Assert.That(variable.WritePerm, Is.EqualTo(NetworkVariableWritePermission.Server));
            }
            finally { UnityEngine.Object.DestroyImmediate(node); }
        }
    }
}
