using System;
using System.Linq;
using System.Text;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal static class ReportMarkdownWriter
    {
        public static string Write(EvalRunReport report)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"# LLM Eval Report: {report.RunId}");
            builder.AppendLine();
            builder.AppendLine($"- Model: `{report.Model}`");
            builder.AppendLine($"- Endpoint: `{report.Endpoint}`");
            builder.AppendLine($"- Revision: `{report.RepositoryRevision}`");
            builder.AppendLine($"- Attempts: `{report.Attempts}`");
            builder.AppendLine($"- Max repair rounds: `{report.MaxRepairRounds}`");
            builder.AppendLine($"- Scope: `{(report.IsFullSuite ? "full-suite" : "partial")} ({report.SelectedTaskCount}/{report.SuiteTaskCount} tasks)`");
            builder.AppendLine($"- Started: `{report.StartedAt:O}`");
            builder.AppendLine($"- Finished: `{report.FinishedAt:O}`");
            builder.AppendLine($"- Duration: `{(report.FinishedAt - report.StartedAt):hh\\:mm\\:ss}`");
            builder.AppendLine($"- Overall score: `{report.NormalizedOverallScore:F1}/100`");
            builder.AppendLine($"- Grade: `{report.Grade}`");
            builder.AppendLine($"- Raw score: `{report.TotalScore:F1}/{report.TotalPossibleScore:F1}`");
            builder.AppendLine($"- Task pass rate: `{(report.BinaryTasks == 0 ? "n/a" : $"{report.TaskPassRate:F1}%")}`");
            builder.AppendLine($"- Patch pass rate: `{report.PatchPassRate:F1}%`");
            builder.AppendLine($"- Patch score: `{report.PatchNormalizedScore:F1}%`");
            builder.AppendLine($"- Analysis score: `{report.AnalysisNormalizedScore:F1}%`");
            builder.AppendLine($"- Vision score: `{(report.VisionTasks == 0 ? "n/a" : $"{report.VisionNormalizedScore:F1}%")}`");
            builder.AppendLine($"- Average task score: `{report.AverageTaskScore:F1}%`");
            builder.AppendLine($"- Average tokens/sec: `{report.AverageTokensPerSecond:F2}`");
            builder.AppendLine($"- Peak tokens/sec: `{report.PeakTokensPerSecond:F2}`");
            builder.AppendLine($"- Elapsed seconds: `{report.ElapsedSeconds:F2}`");
            builder.AppendLine($"- Score per second: `{report.ScorePerSecond:F3}`");
            builder.AppendLine($"- Score per 1k tokens: `{report.ScorePer1kTokens:F3}`");
            builder.AppendLine($"- Prompt tokens: `{report.PromptTokens}`");
            builder.AppendLine($"- Completion tokens: `{report.CompletionTokens}`");
            builder.AppendLine($"- Total tokens: `{report.TotalTokens}`");
            builder.AppendLine();
            builder.AppendLine("## Highlights");
            builder.AppendLine();

            var slowest = report.TaskResults.OrderByDescending(task => task.CompletionSeconds).Take(3).ToList();
            var fastest = report.TaskResults.Where(task => task.CompletionSeconds > 0).OrderBy(task => task.CompletionSeconds).Take(3).ToList();
            var retries = report.TaskResults.Where(task => task.AttemptNumber > 1 || task.RepairRoundsUsed > 0).OrderByDescending(task => task.RepairRoundsUsed).ThenByDescending(task => task.AttemptNumber).ToList();
            var parseFailures = report.TaskResults.Where(task => task.ValidatorResults.Any(result => string.Equals(result.Command, "model-response-json", StringComparison.OrdinalIgnoreCase))).ToList();
            var validatorFailures = report.TaskResults
                .SelectMany(task => task.ValidatorResults.Where(result => !result.Passed).Select(result => new { task.TaskId, result.Command, result.OutputPreview }))
                .Take(5)
                .ToList();

            builder.AppendLine($"- Slowest tasks: {(slowest.Count == 0 ? "none" : string.Join(", ", slowest.Select(task => $"`{task.TaskId}` ({task.CompletionSeconds:F1}s)")))}");
            builder.AppendLine($"- Fastest tasks: {(fastest.Count == 0 ? "none" : string.Join(", ", fastest.Select(task => $"`{task.TaskId}` ({task.CompletionSeconds:F1}s)")))}");
            builder.AppendLine($"- Tasks with retries: {(retries.Count == 0 ? "none" : string.Join(", ", retries.Select(task => $"`{task.TaskId}` (attempt {task.AttemptNumber}, repairs {task.RepairRoundsUsed})")))}");
            builder.AppendLine($"- Tasks with parse failures: {(parseFailures.Count == 0 ? "none" : string.Join(", ", parseFailures.Select(task => $"`{task.TaskId}`")))}");
            builder.AppendLine();

            if (validatorFailures.Count > 0)
            {
                builder.AppendLine("## Top Validator Failures");
                builder.AppendLine();
                foreach (var failure in validatorFailures)
                {
                    builder.AppendLine($"- `{failure.TaskId}` / `{failure.Command}`: {failure.OutputPreview}");
                }

                builder.AppendLine();
            }

            builder.AppendLine("## Task Results");
            builder.AppendLine();
            builder.AppendLine("| Task | Kind | Result | Score | Tokens/sec | Completion Tokens | Detail |");
            builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");

            foreach (var task in report.TaskResults.OrderBy(x => x.TaskId))
            {
                builder.AppendLine($"| `{task.TaskId}` | `{task.Kind}` | `{DescribeTaskResult(task)}` | `{task.Score:F1}/{task.Points:F1}` | `{task.TokensPerSecond:F2}` | `{task.CompletionTokens}` | {task.ShortDetail} |");
            }

            var visionTasks = report.TaskResults.Where(task => task.IsKind(TaskKinds.VisionExtraction) && task.VisionSummary is not null).ToList();
            if (visionTasks.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("## Vision Field Scores");
                builder.AppendLine();

                foreach (var task in visionTasks)
                {
                    builder.AppendLine($"### `{task.TaskId}`");
                    builder.AppendLine();
                    builder.AppendLine("| Field | Average | Cases |");
                    builder.AppendLine("| --- | --- | --- |");

                    foreach (var field in task.VisionSummary!.FieldAggregates.OrderBy(item => item.Name))
                    {
                        builder.AppendLine($"| `{field.Name}` | `{field.AverageScore:F1}%` | `{field.CaseCount}` |");
                    }

                    builder.AppendLine();
                }
            }

            return builder.ToString();
        }

        private static string DescribeTaskResult(TaskRunResult task)
        {
            if (!task.ExecutionSucceeded)
            {
                return "error";
            }

            if (task.UsesContinuousScoring())
            {
                return "scored";
            }

            return task.Passed ? "pass" : "fail";
        }
    }
}
