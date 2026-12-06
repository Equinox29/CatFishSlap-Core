using System;
using CatFishSlap.Phase3;
using NUnit.Framework;

namespace CatFishSlap.Phase4.Tests
{
    public sealed class SlapMatchTests
    {
        [TestCase(0, 0, 0)]
        [TestCase(1, 1, 1)]
        [TestCase(0, 1, 0)]
        [TestCase(2, 1, 2)]
        public void ValidThreeDirectionPatterns(int a, int b, int c)
        {
            Assert.That(SlapRound.Valid(new[] { a, b, c }), Is.True);
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, 3, 0)]
        [TestCase(0, 0, 99)]
        public void InvalidDirectionsAreRejected(int a, int b, int c)
        {
            var round = new SlapRound(1, 1, 0, 10, 10);
            Assert.That(round.TryLock(1, 1, new[] { a, b, c }, 1), Is.False);
        }

        // Whack/Sweep/Poke against Guard/Dodge/Counter: same index blocks, next index is hit, third glances.
        [TestCase(0, 0, SlapStepOutcome.Blocked)]
        [TestCase(0, 1, SlapStepOutcome.Hit)]
        [TestCase(0, 2, SlapStepOutcome.Glance)]
        [TestCase(1, 1, SlapStepOutcome.Blocked)]
        [TestCase(1, 2, SlapStepOutcome.Hit)]
        [TestCase(1, 0, SlapStepOutcome.Glance)]
        [TestCase(2, 2, SlapStepOutcome.Blocked)]
        [TestCase(2, 0, SlapStepOutcome.Hit)]
        [TestCase(2, 1, SlapStepOutcome.Glance)]
        public void MoveTableMatchesTheSpec(int attack, int defense, SlapStepOutcome expected)
        {
            Assert.That(SlapRound.Outcome(attack, defense), Is.EqualTo(expected));
        }

        [Test]
        public void GlanceDealsNoDamageAndOnlyHitsSetTheMask()
        {
            var result = SlapRound.Compare(1, new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, 3);
            Assert.That(result.HitMask, Is.EqualTo(4));
            Assert.That(result.Damage, Is.EqualTo(1));
            Assert.That(result.DefenderHp, Is.EqualTo(2));
        }

        [Test]
        public void EveryAttackIsHitByExactlyOneDefenceAndBlockedByExactlyOne()
        {
            for (var a = 0; a < 3; a++)
            {
                var hits = 0; var blocks = 0;
                for (var d = 0; d < 3; d++)
                {
                    var o = SlapRound.Outcome(a, d);
                    if (o == SlapStepOutcome.Hit) hits++;
                    if (o == SlapStepOutcome.Blocked) blocks++;
                }
                Assert.That(hits, Is.EqualTo(1));
                Assert.That(blocks, Is.EqualTo(1));
            }
        }

        [Test]
        public void PatternMustContainExactlyThreeDirections()
        {
            Assert.That(SlapRound.Valid(null), Is.False);
            Assert.That(SlapRound.Valid(new[] { 0, 1 }), Is.False);
            Assert.That(SlapRound.Valid(new[] { 0, 1, 0, 1 }), Is.False);
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(3, 2)]
        [TestCase(7, 3)]
        public void ComparisonCountsHitsAndClampsHp(int mask, int expectedDamage)
        {
            var attack = new[] { 0, 0, 0 };
            var defense = new[] { (mask & 1) != 0 ? 1 : 0,
                (mask & 2) != 0 ? 1 : 0, (mask & 4) != 0 ? 1 : 0 };
            var result = SlapRound.Compare(4, attack, defense, 2);
            Assert.That(result.HitMask, Is.EqualTo(mask));
            Assert.That(result.Damage, Is.EqualTo(expectedDamage));
            Assert.That(result.DefenderHp, Is.EqualTo(Math.Max(0, 2 - expectedDamage)));
        }

        [Test]
        public void LockedPatternIsImmutableAndDuplicateRejected()
        {
            var round = new SlapRound(1, 1, 0, 10, 10);
            var pattern = new[] { 0, 0, 0 };
            Assert.That(round.TryLock(1, 1, pattern, 1), Is.True);
            pattern[0] = 1;
            Assert.That(round.TryLock(1, 1, new[] { 1, 1, 1 }, 2), Is.False);
            Assert.That(round.TryLock(2, 1, new[] { 0, 0, 0 }, 2), Is.True);
            Assert.That(round.Resolve(3, 1).Damage, Is.Zero);
        }

        [Test]
        public void WrongPlayerAndStaleIdAreRejected()
        {
            var round = new SlapRound(9, 2, 0, 10, 10);
            Assert.That(round.TryLock(0, 9, new[] { 0, 0, 0 }, 1), Is.False);
            Assert.That(round.TryLock(1, 8, new[] { 0, 0, 0 }, 1), Is.False);
            Assert.That(round.TryLock(3, 9, new[] { 0, 0, 0 }, 1), Is.False);
        }

        [Test]
        public void TimerIsHostControlledAndInkReducesOnlyAffectedDeadline()
        {
            var round = new SlapRound(1, 1, 20, 10, 7);
            Assert.That(round.SecondsLeft(1, 20), Is.EqualTo(10));
            Assert.That(round.SecondsLeft(2, 20), Is.EqualTo(7));
            Assert.That(round.TryLock(2, 1, new[] { 0, 0, 0 }, 27.01), Is.False);
            Assert.That(round.TryLock(1, 1, new[] { 0, 0, 0 }, 27.01), Is.True);
        }

        [Test]
        public void TimeoutGeneratesValidPatternOnlyOnce()
        {
            var round = new SlapRound(1, 1, 5, 0, 10);
            var random = new Random(22);
            Assert.That(round.Expire(1, 5, random), Is.True);
            Assert.That(round.Expire(1, 5, random), Is.False);
            Assert.That(round.Locked(1), Is.True);
            Assert.That(round.TryLock(2, 1, new[] { 1, 1, 1 }, 6), Is.True);
            Assert.That(round.Resolve(3, 1).Resolved, Is.True);
            Assert.Throws<InvalidOperationException>(() => round.Resolve(3, 1));
        }

        [Test]
        public void SubmittedPatternSurvivesOtherPlayersTimeout()
        {
            var round = new SlapRound(1, 2, 0, 3, 7);
            Assert.That(round.TryLock(2, 1, new[] { 1, 1, 1 }, 2), Is.True);
            Assert.That(round.Expire(2, 8, new Random(1)), Is.False);
            Assert.That(round.Expire(1, 3, new Random(1)), Is.True);
            Assert.That(round.BothLocked, Is.True);
        }

        [Test]
        public void BestOfThreeScoresEachRoundOnceAndEndsAtTwo()
        {
            var match = new BestOfThree();
            Assert.That(match.Award(1), Is.True);
            Assert.That(match.Award(1), Is.False);
            Assert.That(match.Player1Wins, Is.EqualTo(1));
            Assert.That(match.NextRound(), Is.True);
            Assert.That(match.Round, Is.EqualTo(2));
            Assert.That(match.Award(2), Is.True);
            Assert.That(match.NextRound(), Is.True);
            Assert.That(match.Round, Is.EqualTo(3));
            Assert.That(match.Award(1), Is.True);
            Assert.That(match.MatchWinner, Is.EqualTo(1));
            Assert.That(match.Award(2), Is.False);
            Assert.That(match.NextRound(), Is.False);
        }

        [Test]
        public void NewMatchHasFreshScoreAndRound()
        {
            var old = new BestOfThree();
            old.Award(1);
            var fresh = new BestOfThree();
            Assert.That(fresh.Round, Is.EqualTo(1));
            Assert.That(fresh.Player1Wins, Is.Zero);
            Assert.That(fresh.Player2Wins, Is.Zero);
        }

        [Test]
        public void FishInkIsConsumedOnce()
        {
            var fish = new FishMatch(FishDeckConfig.TemporaryDefaults(), 1, drawOverride:
                new Func<FishType>(new QueueDraw(FishType.InkSquid, FishType.Tilapia).Next));
            fish.BeginDraws(0, 0, BuffChoice.None);
            while (fish.ResolveNext(out _)) { }
            Assert.That(fish.InkPenalty(2), Is.EqualTo(3));
            Assert.That(fish.ConsumeInkPenalty(2), Is.EqualTo(3));
            Assert.That(fish.ConsumeInkPenalty(2), Is.Zero);
            Assert.That(fish.PublicState().Player2InkPenaltySeconds, Is.Zero);
        }

        [Test]
        public void RepeatedInkRefreshesWithoutStackingAndRoundResetClearsIt()
        {
            var draw = new QueueDraw(FishType.InkSquid, FishType.Tilapia,
                FishType.InkSquid, FishType.Tilapia);
            var fish = new FishMatch(FishDeckConfig.TemporaryDefaults(), 1, thresholdKg: 100,
                drawOverride: draw.Next);
            for (var i = 0; i < 2; i++)
            {
                fish.BeginDraws(0, 0, BuffChoice.None);
                while (fish.ResolveNext(out _)) { }
                Assert.That(fish.InkPenalty(2), Is.EqualTo(3));
                if (i == 0) fish.NextTurn();
            }
            Assert.That(fish.ConsumeInkPenalty(2), Is.EqualTo(3));
            var nextRound = new FishMatch(FishDeckConfig.TemporaryDefaults(), 2);
            Assert.That(nextRound.InkPenalty(2), Is.Zero);
            Assert.That(nextRound.Hp(1), Is.EqualTo(3));
            Assert.That(nextRound.Total(1), Is.Zero);
        }

        [Test]
        public void AttackerOnlyResetPreservesDefenderAndDamageClamps()
        {
            var draw = new QueueDraw(FishType.Tuna, FishType.Tuna, FishType.Tuna, FishType.Tuna,
                FishType.Tuna, FishType.Tuna);
            var fish = new FishMatch(FishDeckConfig.TemporaryDefaults(), 1, drawOverride: draw.Next);
            for (var i = 0; i < 3; i++)
            {
                fish.BeginDraws(0, 0, BuffChoice.None);
                while (fish.ResolveNext(out _)) { }
                if (i < 2) fish.NextTurn();
            }
            Assert.That(fish.CheckThreshold(1), Is.EqualTo(1));
            Assert.That(fish.CheckThreshold(2), Is.EqualTo(1));
            Assert.That(fish.ApplySlapDamage(2, 9), Is.Zero);
            Assert.That(fish.Hp(2), Is.Zero);
            Assert.That(fish.CompleteSlap(1), Is.True);
            Assert.That(fish.CompleteSlap(1), Is.False);
            Assert.That(fish.Total(1), Is.Zero);
            Assert.That(fish.Total(2), Is.EqualTo(15));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BothQualifiedPlayersReceiveConsecutiveSlaps(int first)
        {
            var draw = new QueueDraw(FishType.Tuna, FishType.Tuna, FishType.Tuna,
                FishType.Tuna, FishType.Tuna, FishType.Tuna);
            var fish = new FishMatch(FishDeckConfig.TemporaryDefaults(), 5, drawOverride: draw.Next);
            for (var turn = 0; turn < 3; turn++)
            {
                fish.BeginDraws(first, 1, BuffChoice.Boost);
                while (fish.ResolveNext(out _)) { }
                if (turn < 2) fish.NextTurn();
            }
            var second = 3 - first;
            Assert.That(fish.Total(first), Is.EqualTo(18));
            Assert.That(fish.Total(second), Is.EqualTo(15));
            Assert.That(fish.CheckThreshold(second), Is.EqualTo(first));

            Assert.That(fish.ApplySlapDamage(second, 0), Is.EqualTo(3));
            Assert.That(fish.CompleteSlap(first), Is.True);
            Assert.That(fish.Total(first), Is.Zero);
            Assert.That(fish.Total(second), Is.EqualTo(15));
            Assert.That(fish.CheckThreshold(first), Is.EqualTo(second));
            Assert.That(fish.CheckThreshold(first), Is.EqualTo(second));
            Assert.Throws<InvalidOperationException>(() => fish.NextTurn());

            Assert.That(fish.ApplySlapDamage(first, 0), Is.EqualTo(3));
            Assert.That(fish.CompleteSlap(second), Is.True);
            Assert.That(fish.CompleteSlap(second), Is.False);
            Assert.That(fish.Total(1), Is.Zero);
            Assert.That(fish.Total(2), Is.Zero);
            Assert.That(fish.CheckThreshold(first), Is.Zero);
            Assert.DoesNotThrow(() => fish.NextTurn());
        }

        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        public void ExactSimultaneousThresholdUsesRpsWinnerOrPlayerOne(int rpsWinner, int expected)
        {
            var draw = new QueueDraw(FishType.Tuna, FishType.Tuna, FishType.Tuna,
                FishType.Tuna, FishType.Tuna, FishType.Tuna);
            var fish = new FishMatch(FishDeckConfig.TemporaryDefaults(), 5, drawOverride: draw.Next);
            for (var turn = 0; turn < 3; turn++)
            {
                fish.BeginDraws(0, 0, BuffChoice.None);
                while (fish.ResolveNext(out _)) { }
                if (turn < 2) fish.NextTurn();
            }
            Assert.That(fish.Total(1), Is.EqualTo(15));
            Assert.That(fish.Total(2), Is.EqualTo(15));
            Assert.That(fish.CheckThreshold(rpsWinner), Is.EqualTo(expected));
        }

        private sealed class QueueDraw
        {
            private readonly FishType[] values;
            private int index;
            public QueueDraw(params FishType[] values) { this.values = values; }
            public FishType Next() => values[index++];
        }
    }
}
