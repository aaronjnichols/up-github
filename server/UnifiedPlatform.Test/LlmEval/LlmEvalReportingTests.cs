using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class LlmEvalReportingTests
{
    [TestMethod]
    public void ReportMarkdownWriter_IncludesVisionScoreAndFieldBreakdown()
    {
        var report = new EvalRunReport
        {
            RunId = "run-001",
            Model = "vision-model",
            Endpoint = "http://localhost:1234/v1",
            RepositoryRevision = "abc123",
            Attempts = 1,
            MaxRepairRounds = 1,
            SelectedTaskCount = 2,
            SuiteTaskCount = 2,
            IsFullSuite = true,
            StartedAt = DateTimeOffset.Parse("2026-03-19T00:00:00Z"),
            FinishedAt = DateTimeOffset.Parse("2026-03-19T00:01:00Z"),
            TotalScore = 35,
            TotalPossibleScore = 40,
            BinaryTasks = 1,
            BinaryPasses = 1,
            PassedTasks = 1,
            PatchTasks = 1,
            PatchPasses = 1,
            PatchScore = 20,
            PatchPossibleScore = 20,
            AnalysisScore = 0,
            AnalysisPossibleScore = 0,
            VisionTasks = 1,
            VisionScore = 15,
            VisionPossibleScore = 20,
            NormalizedOverallScore = 87.5,
            TaskPassRate = 100,
            PatchPassRate = 100,
            PatchNormalizedScore = 100,
            VisionNormalizedScore = 75,
            AverageTaskScore = 87.5,
            Grade = "B+",
            TaskResults =
            [
                new TaskRunResult
                {
                    TaskId = "vision-title-research-v1",
                    Title = "Vision",
                    Kind = "vision-extraction",
                    Category = "vision-document",
                    Points = 20,
                    Score = 15,
                    Passed = true,
                    ScoreOnly = true,
                    ExecutionSucceeded = true,
                    ShortDetail = "2 cases • 75.0% average • 0 parse errors",
                    VisionSummary = new VisionTaskSummary
                    {
                        BenchmarkId = "title-research-v1",
                        Title = "Title Research",
                        CaseCount = 2,
                        FieldAggregates =
                        [
                            new VisionFieldAggregate { Name = "bookNumber", AverageScore = 100, CaseCount = 2 },
                            new VisionFieldAggregate { Name = "grantors", AverageScore = 50, CaseCount = 2 }
                        ]
                    }
                }
            ]
        };

        var markdown = ReportMarkdownWriter.Write(report);

        StringAssert.Contains(markdown, "Vision score");
        StringAssert.Contains(markdown, "scored");
        StringAssert.Contains(markdown, "Vision Field Scores");
        StringAssert.Contains(markdown, "grantors");
    }

    [TestMethod]
    public void RunHistoryService_SortsLeaderboardByVisionScore()
    {
        var runRoot = Path.Combine(Path.GetTempPath(), "llmeval-runs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(runRoot);

        try
        {
            WriteReport(runRoot, "run-a", 70, 40);
            WriteReport(runRoot, "run-b", 82, 91);

            var service = new RunHistoryService();
            var leaderboard = service.BuildLeaderboard(service.ListRuns(runRoot, 1), LeaderboardSort.VisionScore);

            Assert.AreEqual("run-b", leaderboard.Runs[0].RunId);
            Assert.AreEqual(91, leaderboard.Runs[0].VisionScore);
            Assert.AreEqual(65.5d, leaderboard.Models[0].AverageVisionScore, 0.0001d);
        }
        finally
        {
            Directory.Delete(runRoot, true);
        }
    }

    [TestMethod]
    public void ConsoleApp_SelectBestVisionRun_IgnoresCurrentLeaderboardOrder()
    {
        var runs = new[]
        {
            new SavedRunSummary
            {
                RunId = "newest-run",
                Model = "vision-model",
                OverallScore = 70,
                VisionScore = 10,
                LastWriteTime = DateTimeOffset.Parse("2026-03-19T00:10:00Z")
            },
            new SavedRunSummary
            {
                RunId = "best-vision-run",
                Model = "vision-model",
                OverallScore = 65,
                VisionScore = 95,
                LastWriteTime = DateTimeOffset.Parse("2026-03-19T00:05:00Z")
            }
        };

        var bestVisionRun = ConsoleApp.SelectBestVisionRun(runs);
        var bestOverallRun = ConsoleApp.SelectBestOverallRun(runs);

        Assert.AreEqual("best-vision-run", bestVisionRun?.RunId);
        Assert.AreEqual("newest-run", bestOverallRun?.RunId);
    }

    [TestMethod]
    public void RunHistoryService_LeavesVisionScoreNullWhenRunHasNoVisionTasks()
    {
        var runRoot = Path.Combine(Path.GetTempPath(), "llmeval-runs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(runRoot);

        try
        {
            var report = new EvalRunReport
            {
                RunId = "run-no-vision",
                Model = "analysis-model",
                SelectedTaskCount = 1,
                SuiteTaskCount = 1,
                IsFullSuite = true,
                NormalizedOverallScore = 80,
                PatchPossibleScore = 0,
                AnalysisPossibleScore = 5,
                AnalysisNormalizedScore = 80,
                VisionTasks = 0,
                VisionPossibleScore = 0,
                VisionNormalizedScore = 0,
                Grade = "B-"
            };

            var reportDirectory = Path.Combine(runRoot, report.RunId, "reports");
            Directory.CreateDirectory(reportDirectory);
            File.WriteAllText(
                Path.Combine(reportDirectory, "report.json"),
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));

            var service = new RunHistoryService();
            var summary = service.ListRuns(runRoot, 1).Single(run => run.RunId == "run-no-vision");

            Assert.IsNull(summary.VisionScore);
        }
        finally
        {
            Directory.Delete(runRoot, true);
        }
    }

    private static void WriteReport(string runRoot, string runId, double overallScore, double visionScore)
    {
        var report = new EvalRunReport
        {
            RunId = runId,
            Model = "vision-model",
            SelectedTaskCount = 1,
            SuiteTaskCount = 1,
            IsFullSuite = true,
            NormalizedOverallScore = overallScore,
            VisionTasks = 1,
            VisionPossibleScore = 20,
            VisionNormalizedScore = visionScore,
            PatchNormalizedScore = 0,
            AnalysisNormalizedScore = 0,
            AverageTokensPerSecond = 10,
            ScorePerSecond = 1,
            ScorePer1kTokens = 2,
            TotalTokens = 100,
            ElapsedSeconds = 10,
            Grade = "A"
        };

        var reportDirectory = Path.Combine(runRoot, runId, "reports");
        Directory.CreateDirectory(reportDirectory);
        File.WriteAllText(
            Path.Combine(reportDirectory, "report.json"),
            JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    }
}
