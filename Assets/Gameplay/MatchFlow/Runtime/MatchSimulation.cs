using System;
using System.Collections.Generic;
using System.Text;
using CatFishSlap.Phase1;
using CatFishSlap.Phase3;
using CatFishSlap.Phase4;

namespace CatFishSlap.Phase2
{
    [Serializable]
    public sealed class SimulationResult
    {
        public int MatchNumber;
        public int Seed;
        public BotDifficulty Difficulty;
        public string Status;
        public string Error;
        public int Winner;
        public int Rounds;
        public int Turns;
        public int Slaps;
        public int PufferChoices;
        public int RpsTies;
        public int FishDraws;
        public int BoostChoices;
        public int DebuffChoices;
        public int SlapKnockouts;
        public int PufferKnockouts;
        public int[] FishDrawCounts = new int[9];
        public int[] SpecialActivations = new int[9];
        public int[] RpsWinsByMaterial = new int[3];
        public int FailureRound;
        public int FailureTurn;
        public string FailurePhase;
        public int Player1Hp;
        public int Player2Hp;
        public int Player1WeightKg;
        public int Player2WeightKg;
        public string Trace;
    }

    // Fast, deterministic rules-level simulation. No GameObjects, RPCs, or mocked rule outcomes.
    public static class MatchSimulation
    {
        private const int DefaultMaxTurnsPerRound = 256;
        private const int DefaultMaxSlapsPerTurn = 16;

        public static SimulationResult Run(int seed, BotDifficulty difficulty, FishDefinition[] definitions,
            int maxHp = 3, int thresholdKg = 15, int inkPenaltySeconds = 3, bool captureTrace = false,
            int maxTurnsPerRound = DefaultMaxTurnsPerRound,
            int maxSlapsPerTurn = DefaultMaxSlapsPerTurn)
        {
            if (maxTurnsPerRound < 1 || maxSlapsPerTurn < 1)
                throw new ArgumentOutOfRangeException(nameof(maxTurnsPerRound));
            var result = new SimulationResult { Seed = seed, Difficulty = difficulty,
                Status = "FAIL", FailurePhase = "Initialization" };
            var trace = new StringBuilder();
            try
            {
                var random = new Random(seed);
                var bots = new[] { new BotPolicy(difficulty, random.Next()),
                    new BotPolicy(difficulty, random.Next()) };
                var score = new BestOfThree();
                var nextCardId = 1;
                var nextSlapId = 1;
                var nextTurnId = 1;
                while (score.MatchWinner == 0)
                {
                    var fish = new FishMatch(definitions, random.Next(), maxHp, thresholdKg,
                        inkPenaltySeconds);
                    var hands = new[] { RpsRules.StartingHand(random, ref nextCardId),
                        RpsRules.StartingHand(random, ref nextCardId) };
                    var completedRound = false;
                    for (var turn = 0; turn < maxTurnsPerRound; turn++)
                    {
                        fish.NextTurn();
                        result.Turns++;
                        Snapshot(result, score, fish, "RPSSelection");
                        var publicMatch = PublicMatch(score);
                        var first = ChooseCard(1, bots[0], hands[0], fish, publicMatch, thresholdKg);
                        var second = ChooseCard(2, bots[1], hands[1], fish, publicMatch, thresholdKg);
                        var rps = RpsRules.Resolve(nextTurnId++, first, second);
                        if (rps.Winner == 0) result.RpsTies++;
                        else result.RpsWinsByMaterial[(int)rps.WinningMaterial]++;
                        Require(rps.ModifierMagnitudeKg == (rps.Winner == 0 ? 0 :
                            RpsRules.Modifier(rps.WinningMaterial)), "RPS modifier disagrees with material.");
                        Replace(hands[0], first.Id, random, ref nextCardId);
                        Replace(hands[1], second.Id, random, ref nextCardId);
                        if (captureTrace) trace.AppendLine("round=" + score.Round + " turn=" + result.Turns +
                            " rps=" + first + "/" + second + " winner=" + rps.Winner);

                        var choice = BuffChoice.None;
                        if (rps.Winner != 0)
                        {
                            var winner = rps.Winner;
                            choice = bots[winner - 1].ChooseBuff(Observe(winner, hands[winner - 1], fish,
                                publicMatch, rps, thresholdKg));
                            Require(choice == BuffChoice.Boost ||
                                (choice == BuffChoice.Debuff && fish.CanDebuff(winner)),
                                "Bot chose an illegal buff.");
                            if (choice == BuffChoice.Boost) result.BoostChoices++;
                            else result.DebuffChoices++;
                        }
                        fish.BeginDraws(rps.Winner, rps.ModifierMagnitudeKg, choice);
                        result.FishDraws += 2;
                        result.FishDrawCounts[(int)fish.PrivatePacket(1).LastDraw.Type]++;
                        result.FishDrawCounts[(int)fish.PrivatePacket(2).LastDraw.Type]++;
                        Snapshot(result, score, fish, "FishResolution");
                        var resolutionSteps = 0;
                        while (fish.ResolveNext(out var fishEvent))
                        {
                            if (captureTrace && !string.IsNullOrEmpty(fishEvent)) trace.AppendLine(fishEvent);
                            Require(++resolutionSteps <= 2, "Fish resolution did not finish.");
                            var drawn = fish.PrivatePacket(resolutionSteps).LastDraw.Type;
                            ValidateFish(fish, maxHp);
                            if (fish.PendingPufferOwner == 0 && (int)drawn >= 4)
                                result.SpecialActivations[(int)drawn]++;
                            if (fish.KnockoutPlayer != 0)
                            {
                                fish.StopDrawsAfterKnockout();
                                break;
                            }
                            if (fish.PendingPufferOwner == 0) continue;
                            var owner = fish.PendingPufferOwner;
                            var recipient = bots[owner - 1].ChoosePufferRecipient(Observe(owner,
                                hands[owner - 1], fish, publicMatch, rps, thresholdKg));
                            Require(fish.ChoosePufferRecipient(owner, recipient, out fishEvent),
                                "Bot chose an illegal Pufferfish recipient.");
                            result.PufferChoices++;
                            result.SpecialActivations[(int)FishType.Pufferfish]++;
                            if (captureTrace) trace.AppendLine("puffer owner=" + owner +
                                " recipient=" + recipient + " " + fishEvent);
                            ValidateFish(fish, maxHp);
                            if (fish.KnockoutPlayer != 0)
                            {
                                result.PufferKnockouts++;
                                fish.StopDrawsAfterKnockout();
                                break;
                            }
                        }
                        Require(!fish.Drawing || fish.KnockoutPlayer != 0, "Fish draws stalled.");
                        if (fish.KnockoutPlayer != 0)
                        {
                            Award(score, 3 - fish.KnockoutPlayer);
                            completedRound = true;
                            break;
                        }

                        var attacker = fish.CheckThreshold(rps.Winner);
                        var slapCount = 0;
                        while (attacker != 0)
                        {
                            Snapshot(result, score, fish, "SlapPatternSelection");
                            Require(++slapCount <= maxSlapsPerTurn, "Slap threshold loop stalled.");
                            var slap = new SlapRound(nextSlapId++, attacker, 0, 10, 10);
                            for (var player = 1; player <= 2; player++)
                            {
                                var pattern = bots[player - 1].ChooseSlapPattern(Observe(player,
                                    hands[player - 1], fish, publicMatch, rps, thresholdKg));
                                Require(slap.TryLock(player, slap.Id, pattern, 0),
                                    "Bot chose an illegal Slap pattern.");
                            }
                            var defender = 3 - attacker;
                            var resolved = slap.Resolve(fish.Hp(defender), 1);
                            Require(resolved.Resolved && resolved.Damage >= 0 && resolved.Damage <= 3,
                                "Invalid Slap resolution.");
                            Require(fish.ApplySlapDamage(defender, resolved.Damage) == resolved.DefenderHp,
                                "Slap HP disagrees with Fish state.");
                            result.Slaps++;
                            var defenderWeight = fish.Total(defender);
                            if (captureTrace) trace.AppendLine("slap attacker=" + attacker +
                                " mask=" + resolved.HitMask + " damage=" + resolved.Damage +
                                " defenderHp=" + resolved.DefenderHp);
                            Require(fish.CompleteSlap(attacker), "Attacker reset failed.");
                            Require(fish.Total(attacker) == 0 && fish.Total(defender) == defenderWeight,
                                "Attacker-only reset altered the defender or left attacker progress.");
                            ValidateFish(fish, maxHp);
                            if (fish.KnockoutPlayer != 0)
                            {
                                result.SlapKnockouts++;
                                Award(score, 3 - fish.KnockoutPlayer);
                                completedRound = true;
                                break;
                            }
                            attacker = fish.CheckThreshold(rps.Winner);
                        }
                        ValidateFish(fish, maxHp);
                        if (completedRound) break;
                    }
                    if (!completedRound)
                    {
                        result.Status = "STALLED";
                        result.Error = "Round exceeded " + maxTurnsPerRound + " turns.";
                        break;
                    }
                    result.Rounds++;
                    Snapshot(result, score, fish, "RoundComplete");
                    if (captureTrace) trace.AppendLine("round winner=" + score.RoundWinner +
                        " score=" + score.Player1Wins + ":" + score.Player2Wins);
                    if (score.MatchWinner == 0)
                        Require(score.NextRound(), "Best-of-three failed to advance.");
                }
                if (score.MatchWinner != 0)
                {
                    Require(score.MatchWinner == 1 || score.MatchWinner == 2, "Invalid match winner.");
                    Require(result.Rounds >= 2 && result.Rounds <= 3, "Invalid match length.");
                    result.Winner = score.MatchWinner;
                    result.Status = "PASS";
                    result.FailurePhase = string.Empty;
                }
            }
            catch (Exception exception)
            {
                result.Error = exception.ToString();
            }
            result.Trace = trace.ToString();
            return result;
        }

        private static MatchPublicState PublicMatch(BestOfThree score) => new MatchPublicState
        {
            Round = score.Round, Player1Wins = score.Player1Wins, Player2Wins = score.Player2Wins,
            MatchWinner = score.MatchWinner, RoundWinner = score.RoundWinner
        };

        private static BotObservation Observe(int player, RpsCard[] hand, FishMatch fish,
            MatchPublicState match, RpsBattleResult rps, int threshold) =>
            new BotObservation(player, hand, fish.PrivatePacket(player), fish.PublicState(), match, rps, threshold);

        private static RpsCard ChooseCard(int player, BotPolicy bot, RpsCard[] hand, FishMatch fish,
            MatchPublicState match, int threshold)
        {
            var id = bot.ChooseCard(Observe(player, hand, fish, match, default, threshold));
            foreach (var card in hand)
                if (card.Id == id) return card;
            throw new InvalidOperationException("Bot selected a card outside its own hand.");
        }

        private static void Replace(RpsCard[] hand, int id, Random random, ref int nextCardId)
        {
            for (var i = 0; i < hand.Length; i++)
            {
                if (hand[i].Id != id) continue;
                hand[i] = RpsRules.Draw(random, ref nextCardId);
                return;
            }
            throw new InvalidOperationException("Played RPS card was not in hand.");
        }

        private static void Award(BestOfThree score, int winner) =>
            Require(score.Award(winner), "Round winner could not be awarded.");

        private static void ValidateFish(FishMatch fish, int maxHp)
        {
            var state = fish.PublicState();
            Require(state.Player1Hp >= 0 && state.Player1Hp <= maxHp &&
                state.Player2Hp >= 0 && state.Player2Hp <= maxHp, "HP out of bounds.");
            Require(state.Player1WeightKg == fish.Total(1) && state.Player2WeightKg == fish.Total(2) &&
                state.Player1WeightKg >= 0 && state.Player2WeightKg >= 0,
                "Public and authoritative Fish weights diverged.");
            var ids = new HashSet<int>();
            for (var player = 1; player <= 2; player++)
            {
                var cards = fish.Cards(player);
                Require(cards.Length == (player == 1 ? state.Player1FishCount : state.Player2FishCount),
                    "Fish count diverged.");
                foreach (var card in cards)
                    Require(card.Owner == player && card.EffectiveWeightKg >= 0 &&
                        ids.Add(card.InstanceId), "Invalid Fish collection card.");
            }
        }

        private static void Snapshot(SimulationResult result, BestOfThree score, FishMatch fish, string phase)
        {
            result.FailurePhase = phase;
            result.FailureRound = score.Round;
            result.FailureTurn = result.Turns;
            result.Player1Hp = fish.Hp(1);
            result.Player2Hp = fish.Hp(2);
            result.Player1WeightKg = fish.Total(1);
            result.Player2WeightKg = fish.Total(2);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
