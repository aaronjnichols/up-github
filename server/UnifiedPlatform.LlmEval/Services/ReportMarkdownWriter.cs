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
            builder.AppendLine($"- Started: `{report.StartedAt:O}`");
            builder.AppendLine($"- Finished: `{report.FinishedAt:O}`");
            builder.AppendLine($"- Total score: `{report.TotalScore:F1}/{report.TotalPossibleScore:F1}`");
            builder.AppendLine($"- Patch pass rate: `{report.PatchPasses}/{report.PatchTasks}`");
            builder.AppendLine();
            builder.AppendLine("| Task | Kind | Passed | Score | Detail |");
            builder.AppendLine("| --- | --- | --- | --- | --- |");

            foreach (var task in report.TaskResults.OrderBy(x => x.TaskId))
            {
                builder.AppendLine($"| `{task.TaskId}` | `{task.Kind}` | `{task.Passed}` | `{task.Score:F1}/{task.Points:F1}` | {task.ShortDetail} |");
            }

            return builder.ToString();
        }
    }
}
