using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class RunHistoryService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public IReadOnlyList<SavedRunSummary> ListRuns(string runRoot, int? currentSuiteTaskCount = null)
        {
            if (!Directory.Exists(runRoot))
            {
                return Array.Empty<SavedRunSummary>();
            }

            return Directory.GetDirectories(runRoot)
                .Select(path => CreateSummary(path, currentSuiteTaskCount))
                .OrderByDescending(x => x.LastWriteTime)
                .ToList();
        }

        public RunComparisonSummary BuildComparison(EvalRunReport currentReport, IReadOnlyList<SavedRunSummary> priorRuns)
        {
            var ordered = FilterComparableRuns(priorRuns, currentReport.IsFullSuite, currentReport.SelectedTaskCount, currentReport.SuiteTaskCount)
                .Where(x => x.OverallScore.HasValue)
                .OrderByDescending(x => x.OverallScore)
                .ThenByDescending(x => x.LastWriteTime)
                .ToList();

            var rank = ordered.Count(x => x.OverallScore.GetValueOrDefault() > currentReport.NormalizedOverallScore) + 1;
            var bestPrevious = ordered.FirstOrDefault();
            var bestPreviousSameModel = ordered
                .Where(x => string.Equals(x.Model, currentReport.Model, StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();

            return new RunComparisonSummary
            {
                Rank = rank,
                TotalRuns = ordered.Count + 1,
                BestPreviousRun = bestPrevious,
                BestPreviousSameModelRun = bestPreviousSameModel,
                DeltaFromBestPrevious = bestPrevious is null ? null : currentReport.NormalizedOverallScore - bestPrevious.OverallScore,
                DeltaFromBestPreviousSameModel = bestPreviousSameModel is null ? null : currentReport.NormalizedOverallScore - bestPreviousSameModel.OverallScore
            };
        }

        public LeaderboardView BuildLeaderboard(IReadOnlyList<SavedRunSummary> runs, LeaderboardSort sort, IReadOnlyList<string>? modelFilters = null)
        {
            var completedRuns = runs
                .Where(x => x.HasReport && x.OverallScore.HasValue && x.IsFullSuite)
                .ToList();

            var normalizedFilters = NormalizeModelFilters(modelFilters);
            if (normalizedFilters.Count > 0)
            {
                completedRuns = completedRuns
                    .Where(run => normalizedFilters.Any(filter => run.Model.Contains(filter, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }

            return new LeaderboardView
            {
                Sort = sort,
                ModelFilters = normalizedFilters,
                Runs = SortRuns(completedRuns, sort),
                Models = BuildModelAggregates(completedRuns, sort)
            };
        }

        private SavedRunSummary CreateSummary(string runDirectory, int? currentSuiteTaskCount)
        {
            var reportPath = Path.Combine(runDirectory, "reports", "report.json");
            var worktreePath = Path.Combine(runDirectory, "w");
            var directoryInfo = new DirectoryInfo(runDirectory);
            var summary = new SavedRunSummary
            {
                RunId = Path.GetFileName(runDirectory),
                HasReport = File.Exists(reportPath),
                HasWorktrees = Directory.Exists(worktreePath) && Directory.EnumerateFileSystemEntries(worktreePath).Any(),
                LastWriteTime = new DateTimeOffset(directoryInfo.LastWriteTimeUtc, TimeSpan.Zero)
            };

            if (!summary.HasReport)
            {
                return summary;
            }

            try
            {
                var report = JsonSerializer.Deserialize<EvalRunReport>(File.ReadAllText(reportPath), JsonOptions);
                if (report is not null)
                {
                    var selectedTaskCount = report.SelectedTaskCount > 0 ? report.SelectedTaskCount : report.TaskResults.Count;
                    var suiteTaskCount = report.SuiteTaskCount > 0 ? report.SuiteTaskCount : currentSuiteTaskCount.GetValueOrDefault();
                    summary.Model = report.Model;
                    summary.SelectedTaskCount = selectedTaskCount;
                    summary.SuiteTaskCount = suiteTaskCount;
                    summary.IsFullSuite = report.SuiteTaskCount > 0
                        ? report.IsFullSuite
                        : currentSuiteTaskCount.HasValue && selectedTaskCount == currentSuiteTaskCount.Value;
                    summary.OverallScore = report.NormalizedOverallScore;
                    summary.PatchScore = report.PatchPossibleScore > 0 ? report.PatchNormalizedScore : null;
                    summary.AnalysisScore = report.AnalysisPossibleScore > 0 ? report.AnalysisNormalizedScore : null;
                    summary.VisionScore = report.VisionTasks > 0 ? report.VisionNormalizedScore : null;
                    summary.AverageTokensPerSecond = report.AverageTokensPerSecond;
                    summary.ScorePerSecond = report.ScorePerSecond;
                    summary.ScorePer1kTokens = report.ScorePer1kTokens;
                    summary.TotalTokens = report.TotalTokens;
                    summary.ElapsedSeconds = report.ElapsedSeconds > 0
                        ? report.ElapsedSeconds
                        : Math.Round((report.FinishedAt - report.StartedAt).TotalSeconds, 2);
                    summary.Grade = report.Grade;
                }
            }
            catch
            {
            }

            return summary;
        }

        private static IReadOnlyList<SavedRunSummary> SortRuns(IEnumerable<SavedRunSummary> runs, LeaderboardSort sort)
            => sort switch
            {
                LeaderboardSort.PatchScore => runs.OrderByDescending(x => x.PatchScore ?? double.MinValue).ThenByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList(),
                LeaderboardSort.AnalysisScore => runs.OrderByDescending(x => x.AnalysisScore ?? double.MinValue).ThenByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList(),
                LeaderboardSort.VisionScore => runs.OrderByDescending(x => x.VisionScore ?? double.MinValue).ThenByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList(),
                LeaderboardSort.AverageTokensPerSecond => runs.OrderByDescending(x => x.AverageTokensPerSecond ?? double.MinValue).ThenByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList(),
                LeaderboardSort.ScorePerSecond => runs.OrderByDescending(x => x.ScorePerSecond ?? double.MinValue).ThenByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList(),
                LeaderboardSort.ScorePer1kTokens => runs.OrderByDescending(x => x.ScorePer1kTokens ?? double.MinValue).ThenByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList(),
                LeaderboardSort.Newest => runs.OrderByDescending(x => x.LastWriteTime).ToList(),
                _ => runs.OrderByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList()
            };

        private static IReadOnlyList<ModelAggregateSummary> BuildModelAggregates(IEnumerable<SavedRunSummary> runs, LeaderboardSort sort)
        {
            var aggregates = runs
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Model) ? "(unknown)" : x.Model, StringComparer.OrdinalIgnoreCase)
                .Select(group =>
                {
                    var ordered = group.OrderByDescending(x => x.OverallScore ?? double.MinValue).ThenByDescending(x => x.LastWriteTime).ToList();
                    var best = ordered.First();
                    return new ModelAggregateSummary
                    {
                        Model = group.Key,
                        RunCount = group.Count(),
                        VisionRunCount = group.Count(x => x.VisionScore.HasValue),
                        BestOverallScore = Math.Round(group.Max(x => x.OverallScore ?? 0), 1),
                        AverageOverallScore = RoundAverage(group.Select(x => x.OverallScore)),
                        AveragePatchScore = RoundAverage(group.Select(x => x.PatchScore)),
                        AverageAnalysisScore = RoundAverage(group.Select(x => x.AnalysisScore)),
                        AverageVisionScore = RoundAverage(group.Select(x => x.VisionScore)),
                        AverageTokensPerSecond = RoundAverage(group.Select(x => x.AverageTokensPerSecond), 2),
                        AverageScorePerSecond = RoundAverage(group.Select(x => x.ScorePerSecond), 3),
                        AverageScorePer1kTokens = RoundAverage(group.Select(x => x.ScorePer1kTokens), 3),
                        BestGrade = best.Grade,
                        LastRunAt = group.Max(x => x.LastWriteTime)
                    };
                });

            return sort switch
            {
                LeaderboardSort.PatchScore => aggregates.OrderByDescending(x => x.AveragePatchScore).ThenByDescending(x => x.BestOverallScore).ThenByDescending(x => x.LastRunAt).ToList(),
                LeaderboardSort.AnalysisScore => aggregates.OrderByDescending(x => x.AverageAnalysisScore).ThenByDescending(x => x.BestOverallScore).ThenByDescending(x => x.LastRunAt).ToList(),
                LeaderboardSort.VisionScore => aggregates.OrderByDescending(x => x.VisionRunCount).ThenByDescending(x => x.AverageVisionScore).ThenByDescending(x => x.BestOverallScore).ThenByDescending(x => x.LastRunAt).ToList(),
                LeaderboardSort.AverageTokensPerSecond => aggregates.OrderByDescending(x => x.AverageTokensPerSecond).ThenByDescending(x => x.BestOverallScore).ThenByDescending(x => x.LastRunAt).ToList(),
                LeaderboardSort.ScorePerSecond => aggregates.OrderByDescending(x => x.AverageScorePerSecond).ThenByDescending(x => x.BestOverallScore).ThenByDescending(x => x.LastRunAt).ToList(),
                LeaderboardSort.ScorePer1kTokens => aggregates.OrderByDescending(x => x.AverageScorePer1kTokens).ThenByDescending(x => x.BestOverallScore).ThenByDescending(x => x.LastRunAt).ToList(),
                LeaderboardSort.Newest => aggregates.OrderByDescending(x => x.LastRunAt).ThenByDescending(x => x.BestOverallScore).ToList(),
                _ => aggregates.OrderByDescending(x => x.BestOverallScore).ThenByDescending(x => x.LastRunAt).ToList()
            };
        }

        private static double RoundAverage(IEnumerable<double?> values, int decimals = 1)
        {
            var materialized = values.Where(x => x.HasValue).Select(x => x!.Value).ToList();
            return materialized.Count == 0 ? 0 : Math.Round(materialized.Average(), decimals);
        }

        private static IEnumerable<SavedRunSummary> FilterComparableRuns(
            IEnumerable<SavedRunSummary> runs,
            bool isFullSuite,
            int selectedTaskCount,
            int suiteTaskCount)
            => isFullSuite
                ? runs.Where(run => run.IsFullSuite)
                : runs.Where(run => !run.IsFullSuite && run.SelectedTaskCount == selectedTaskCount && run.SuiteTaskCount == suiteTaskCount);

        private static IReadOnlyList<string> NormalizeModelFilters(IReadOnlyList<string>? modelFilters)
            => modelFilters is null
                ? Array.Empty<string>()
                : modelFilters
                    .Where(filter => !string.IsNullOrWhiteSpace(filter))
                    .Select(filter => filter.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
    }
}
