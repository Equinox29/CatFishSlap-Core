using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CatFishSlap.Phase1;
using CatFishSlap.Phase3;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase2.Editor
{
    public static class SimulationRunner
    {
        [Serializable]
        private sealed class Summary
        {
            public string Status;
            public int StartSeed;
            public int Requested;
            public int Passed;
            public int Failed;
            public int Stalled;
            public int Inconclusive;
            public int Player1Wins;
            public int Player2Wins;
            public int[] Player1WinsByDifficulty = new int[3];
            public int[] Player2WinsByDifficulty = new int[3];
            public int Rounds;
            public int Round3Matches;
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
            public float ExecutionSeconds;
            public string CsvPath;
            public string FailureJsonPath;
            public string FailureDirectory;
        }

        [Serializable]
        private sealed class Failures
        {
            public SimulationResult[] Matches;
        }

        [MenuItem("CatFishSlap/Tests/Run Bot Simulations")]
        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            var count = ReadInt(args, "-cfs-sim-count", 1000);
            var seed = ReadInt(args, "-cfs-sim-seed", 620000);
            var replay = ReadInt(args, "-cfs-sim-replay", int.MinValue);
            var maxTurns = ReadInt(args, "-cfs-sim-max-turns", 256);
            var maxSlaps = ReadInt(args, "-cfs-sim-max-slaps", 16);
            var replayDifficulty = ReadDifficulty(args);
            if (replay != int.MinValue) { count = 1; seed = replay; }
            if (count < 1 || count > 100000) throw new ArgumentOutOfRangeException(nameof(count));
            var config = AssetDatabase.LoadAssetAtPath<FishDeckConfig>(
                "Assets/Gameplay/Fish/System/FishDeckConfig.asset");
            if (config == null) throw new FileNotFoundException("Production FishDeckConfig.asset is missing.");
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..",
                "TestResults", "Simulation"));
            Directory.CreateDirectory(output);
            var failures = Path.Combine(output, "Failures");
            Directory.CreateDirectory(failures);
            var prefix = replay == int.MinValue ? "Phase6-" + count :
                "Phase6-replay-" + seed + "-" + replayDifficulty;
            var csvPath = Path.Combine(output, prefix + "-results.csv");
            var summary = new Summary { StartSeed = seed, Requested = count, CsvPath = csvPath,
                FailureDirectory = failures,
                FailureJsonPath = Path.Combine(output, prefix + "-failures.json") };
            var failedMatches = new List<SimulationResult>();
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var csv = new StringBuilder("match,seed,difficulty,status,winner,rounds,turns,fishDraws,slaps,pufferChoices,rpsTies,boosts,debuffs,slapKnockouts,pufferKnockouts,failureRound,failureTurn,failurePhase,error\n");
            for (var i = 0; i < count; i++)
            {
                var difficulty = replay == int.MinValue ? (BotDifficulty)(i % 3) : replayDifficulty;
                var match = MatchSimulation.Run(unchecked(seed + i), difficulty, config.Definitions,
                    config.maxHp, config.slapThresholdKg, config.inkTimePenaltySeconds,
                    replay != int.MinValue, maxTurns, maxSlaps);
                match.MatchNumber = i + 1;
                csv.Append(match.MatchNumber).Append(',').Append(match.Seed).Append(',')
                    .Append(difficulty).Append(',').Append(match.Status)
                    .Append(',').Append(match.Winner).Append(',').Append(match.Rounds).Append(',')
                    .Append(match.Turns).Append(',').Append(match.FishDraws).Append(',')
                    .Append(match.Slaps).Append(',').Append(match.PufferChoices).Append(',')
                    .Append(match.RpsTies).Append(',').Append(match.BoostChoices).Append(',')
                    .Append(match.DebuffChoices).Append(',').Append(match.SlapKnockouts).Append(',')
                    .Append(match.PufferKnockouts).Append(',').Append(match.FailureRound).Append(',')
                    .Append(match.FailureTurn).Append(',').Append(match.FailurePhase).Append(',')
                    .Append('"').Append((match.Error ?? string.Empty).Replace("\"", "\"\"")).AppendLine("\"");
                if (match.Status == "PASS")
                {
                    summary.Passed++;
                    if (match.Winner == 1)
                    {
                        summary.Player1Wins++;
                        summary.Player1WinsByDifficulty[(int)difficulty]++;
                    }
                    else
                    {
                        summary.Player2Wins++;
                        summary.Player2WinsByDifficulty[(int)difficulty]++;
                    }
                    summary.Rounds += match.Rounds;
                    if (match.Rounds == 3) summary.Round3Matches++;
                    summary.Turns += match.Turns;
                    summary.Slaps += match.Slaps;
                    summary.PufferChoices += match.PufferChoices;
                    summary.RpsTies += match.RpsTies;
                    summary.FishDraws += match.FishDraws;
                    summary.BoostChoices += match.BoostChoices;
                    summary.DebuffChoices += match.DebuffChoices;
                    summary.SlapKnockouts += match.SlapKnockouts;
                    summary.PufferKnockouts += match.PufferKnockouts;
                    for (var type = 0; type < summary.FishDrawCounts.Length; type++)
                    {
                        summary.FishDrawCounts[type] += match.FishDrawCounts[type];
                        summary.SpecialActivations[type] += match.SpecialActivations[type];
                    }
                    for (var material = 0; material < summary.RpsWinsByMaterial.Length; material++)
                        summary.RpsWinsByMaterial[material] += match.RpsWinsByMaterial[material];
                }
                else
                {
                    if (match.Status == "STALLED") summary.Stalled++; else summary.Failed++;
                    var detail = MatchSimulation.Run(match.Seed, difficulty, config.Definitions,
                        config.maxHp, config.slapThresholdKg, config.inkTimePenaltySeconds, true,
                        maxTurns, maxSlaps);
                    detail.MatchNumber = i + 1;
                    failedMatches.Add(detail);
                    var tracePath = Path.Combine(failures, "seed-" + match.Seed + "-" + difficulty + ".txt");
                    File.WriteAllText(tracePath, "match=" + detail.MatchNumber + " seed=" + detail.Seed +
                        " difficulty=" + difficulty + " status=" + detail.Status + "\nphase=" +
                        detail.FailurePhase + " round=" + detail.FailureRound + " turn=" +
                        detail.FailureTurn + "\nP1 hp=" + detail.Player1Hp + " weight=" +
                        detail.Player1WeightKg + "\nP2 hp=" + detail.Player2Hp + " weight=" +
                        detail.Player2WeightKg + "\nerror=" + detail.Error + "\nreplay: unity run . -- -executeMethod CatFishSlap.Phase2.Editor.SimulationRunner.Run -cfs-sim-replay " +
                        detail.Seed + " -cfs-sim-difficulty " + difficulty + "\n" + detail.Trace);
                    Debug.LogError("[CFS-SIM] " + match.Status + " seed=" + match.Seed +
                        " difficulty=" + difficulty + " trace=" + tracePath + " error=" + match.Error);
                }
            }
            stopwatch.Stop();
            summary.ExecutionSeconds = (float)stopwatch.Elapsed.TotalSeconds;
            summary.Status = summary.Passed == count ? "PASS" : "FAIL";
            File.WriteAllText(csvPath, csv.ToString());
            File.WriteAllText(summary.FailureJsonPath,
                JsonUtility.ToJson(new Failures { Matches = failedMatches.ToArray() }, true));
            var jsonPath = Path.Combine(output, prefix + "-summary.json");
            File.WriteAllText(jsonPath, JsonUtility.ToJson(summary, true));
            WriteMarkdown(summary, prefix);
            Debug.Log("[CFS-SIM] " + summary.Status + " passed=" + summary.Passed + "/" + count +
                " failed=" + summary.Failed + " stalled=" + summary.Stalled + " summary=" + jsonPath);
            if (summary.Status != "PASS") throw new InvalidOperationException("Phase 6 simulations failed; inspect " + jsonPath);
        }

        private static int ReadInt(string[] args, string key, int fallback)
        {
            var index = Array.IndexOf(args, key);
            if (index < 0) return fallback;
            if (index + 1 >= args.Length || !int.TryParse(args[index + 1], out var parsed))
                throw new ArgumentException("Invalid " + key + " argument.");
            return parsed;
        }

        private static BotDifficulty ReadDifficulty(string[] args)
        {
            var index = Array.IndexOf(args, "-cfs-sim-difficulty");
            if (index < 0) return BotDifficulty.Normal;
            if (index + 1 >= args.Length || !Enum.TryParse(args[index + 1], true, out BotDifficulty difficulty) ||
                !Enum.IsDefined(typeof(BotDifficulty), difficulty))
                throw new ArgumentException("Invalid -cfs-sim-difficulty argument.");
            return difficulty;
        }

        private static void WriteMarkdown(Summary summary, string prefix)
        {
            var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..",
                "Logs", "Simulation"));
            Directory.CreateDirectory(directory);
            var report = new StringBuilder();
            report.AppendLine("# CatFishSlap Phase 6 Simulation");
            report.AppendLine();
            report.AppendLine("Rules-level in-process simulation, not a network or graphical playtest.");
            report.AppendLine();
            report.AppendLine("- Status: " + summary.Status);
            report.AppendLine("- Start seed: " + summary.StartSeed + " (match N uses seed + N - 1)");
            report.AppendLine("- Attempted: " + summary.Requested);
            report.AppendLine("- Completed: " + summary.Passed);
            report.AppendLine("- Failed: " + summary.Failed + "; stalled: " + summary.Stalled +
                "; inconclusive: " + summary.Inconclusive);
            report.AppendLine("- Execution: " + summary.ExecutionSeconds.ToString("F2", CultureInfo.InvariantCulture) + " seconds");
            report.AppendLine("- Player 1 wins: " + summary.Player1Wins + "; Player 2 wins: " + summary.Player2Wins);
            if (summary.Passed > 0)
            {
                report.AppendLine("- Average rounds: " + Average(summary.Rounds, summary.Passed) +
                    "; RPS turns: " + Average(summary.Turns, summary.Passed) +
                    "; Fish draws: " + Average(summary.FishDraws, summary.Passed) +
                    "; Slaps: " + Average(summary.Slaps, summary.Passed));
            }
            report.AppendLine("- Round 3 matches: " + summary.Round3Matches);
            report.AppendLine("- Slap knockouts: " + summary.SlapKnockouts +
                "; Pufferfish knockouts: " + summary.PufferKnockouts);
            report.AppendLine("- Boost decisions: " + summary.BoostChoices +
                "; Debuff decisions: " + summary.DebuffChoices);
            report.AppendLine("- RPS exact ties: " + summary.RpsTies);
            report.AppendLine();
            report.AppendLine("| Fish | Draws | Special activations |");
            report.AppendLine("| --- | ---: | ---: |");
            for (var i = 0; i < summary.FishDrawCounts.Length; i++)
                report.AppendLine("| " + (FishType)i + " | " + summary.FishDrawCounts[i] +
                    " | " + summary.SpecialActivations[i] + " |");
            report.AppendLine();
            report.AppendLine("- Confirmed bugs from this simulation: " +
                (summary.Failed + summary.Stalled == 0 ? "none" : "inspect failure reports"));
            report.AppendLine("- Balance: win rates are descriptive; no tuning was applied.");
            report.AppendLine("- Limits: policy-vs-policy simulation does not verify NGO transport, UI, or human input.");
            report.AppendLine("- Match CSV: " + summary.CsvPath);
            report.AppendLine("- Failure JSON: " + summary.FailureJsonPath);
            File.WriteAllText(Path.Combine(directory, prefix + "-summary.md"), report.ToString());
        }

        private static string Average(int total, int count) =>
            ((double)total / count).ToString("F2", CultureInfo.InvariantCulture);
    }
}
