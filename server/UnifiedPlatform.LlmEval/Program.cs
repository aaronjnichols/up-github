using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.LlmEval
{
    internal static class Program
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.InputEncoding = System.Text.Encoding.UTF8;

                var options = CliOptions.Parse(args);
                if (options.ShowHelp || string.Equals(options.Command, "help", StringComparison.OrdinalIgnoreCase))
                {
                    PrintHelp();
                    return 0;
                }

                var repoRoot = options.ResolveRepoRoot();
                var projectRoot = options.ResolveProjectRoot(repoRoot);
                var suitePath = options.ResolveSuitePath(projectRoot);

                var loader = new TaskSuiteLoader();
                var suite = loader.Load(suitePath);

                return options.Command.ToLowerInvariant() switch
                {
                    "list-tasks" => ListTasks(suite),
                    "run" => RunSuite(options, suite, repoRoot, projectRoot),
                    _ => Fail($"Unknown command '{options.Command}'. Use 'help' for usage.")
                };
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Fatal: {ex.Message}");
                return 1;
            }
        }

        private static int ListTasks(TaskSuiteDefinition suite)
        {
            Console.WriteLine("Id".PadRight(30) + "Kind".PadRight(12) + "Category".PadRight(20) + "Points".PadRight(8) + "Title");

            foreach (var task in suite.Tasks.OrderBy(x => x.Kind).ThenBy(x => x.Id))
            {
                Console.WriteLine(
                    task.Id.PadRight(30) +
                    task.Kind.PadRight(12) +
                    task.Category.PadRight(20) +
                    task.Points.ToString("0.##").PadRight(8) +
                    task.Title);
            }

            return 0;
        }

        private static int RunSuite(CliOptions options, TaskSuiteDefinition suite, string repoRoot, string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(options.Model))
            {
                return Fail("The run command requires --model.");
            }

            var runRoot = options.ResolveRunRoot(projectRoot);
            Directory.CreateDirectory(runRoot);

            var lmStudioClient = new LmStudioClient(options.Endpoint, options.ApiKey, TimeSpan.FromMinutes(options.RequestTimeoutMinutes));
            var git = new GitWorktreeManager(repoRoot);
            var commandRunner = new PowerShellCommandRunner();
            var runner = new TaskRunner(lmStudioClient, git, commandRunner);

            var selectedTasks = suite.Tasks
                .Where(task => options.TaskIds.Count == 0 || options.TaskIds.Contains(task.Id, StringComparer.OrdinalIgnoreCase))
                .ToList();

            if (selectedTasks.Count == 0)
            {
                return Fail("No tasks matched the supplied filters.");
            }

            var runId = $"{DateTimeOffset.Now:yyyyMMdd-HHmmss}-{SanitizeForFileName(options.Model)}";
            var runDirectory = Path.Combine(runRoot, runId);
            var reportsDirectory = Path.Combine(runDirectory, "reports");
            Directory.CreateDirectory(reportsDirectory);

            var request = new EvalRunRequest(
                repoRoot,
                projectRoot,
                runDirectory,
                options.Model,
                options.Temperature,
                options.MaxTokens,
                options.MaxRepairRounds,
                options.Attempts,
                options.CleanupWorktrees,
                selectedTasks);

            var report = runner.Run(request);

            var reportPath = Path.Combine(reportsDirectory, "report.json");
            File.WriteAllText(reportPath, JsonSerializer.Serialize(report, JsonOptions));

            var markdownPath = Path.Combine(reportsDirectory, "report.md");
            File.WriteAllText(markdownPath, ReportMarkdownWriter.Write(report));

            RenderSummary(report, reportPath, markdownPath);
            return report.HasFailures ? 1 : 0;
        }

        private static void RenderSummary(EvalRunReport report, string reportPath, string markdownPath)
        {
            Console.WriteLine();
            Console.WriteLine($"Model: {report.Model}");
            Console.WriteLine($"Run Id: {report.RunId}");
            Console.WriteLine($"Tasks: {report.TaskResults.Count}");
            Console.WriteLine($"Pass Rate: {report.PassedTasks}/{report.TaskResults.Count}");
            Console.WriteLine($"Score: {report.TotalScore:F1}/{report.TotalPossibleScore:F1}");
            Console.WriteLine($"Patch Tasks: {report.PatchPasses}/{report.PatchTasks}");
            Console.WriteLine($"Analysis Tasks: {report.AnalysisScore:F1}/{report.AnalysisPossibleScore:F1}");
            Console.WriteLine($"JSON Report: {reportPath}");
            Console.WriteLine($"Markdown Report: {markdownPath}");
            Console.WriteLine();
            Console.WriteLine("Task".PadRight(30) + "Result".PadRight(10) + "Score".PadRight(12) + "Details");

            foreach (var task in report.TaskResults)
            {
                Console.WriteLine(
                    task.TaskId.PadRight(30) +
                    (task.Passed ? "pass" : "fail").PadRight(10) +
                    $"{task.Score:F1}/{task.Points:F1}".PadRight(12) +
                    task.ShortDetail);
            }
        }

        private static void PrintHelp()
        {
            Console.WriteLine("LLM Eval");
            Console.WriteLine("Usage:");
            Console.WriteLine("  dotnet run --project server/UnifiedPlatform.LlmEval -- list-tasks");
            Console.WriteLine("  dotnet run --project server/UnifiedPlatform.LlmEval -- run --model qwen2.5-coder");
            Console.WriteLine();
            Console.WriteLine("Common options:");
            Console.WriteLine("  --repo-root <path>        Override repository root.");
            Console.WriteLine("  --suite <path>            Override suite.json path.");
            Console.WriteLine("  --run-root <path>         Override output directory for reports/worktrees.");
            Console.WriteLine("  --task <task-id>          Run only one task. Repeat to target multiple tasks.");
            Console.WriteLine("  --model <name>            LM Studio model id.");
            Console.WriteLine("  --endpoint <url>          OpenAI-compatible endpoint. Default: http://127.0.0.1:1234/v1");
            Console.WriteLine("  --api-key <value>         Optional API key if LM Studio requires one.");
            Console.WriteLine("  --attempts <n>            Samples per task. Default: 1.");
            Console.WriteLine("  --max-repair-rounds <n>   Validation repair turns per attempt. Default: 1.");
            Console.WriteLine("  --temperature <n>         Sampling temperature. Default: 0.2.");
            Console.WriteLine("  --max-tokens <n>          Max completion tokens. Default: 2200.");
            Console.WriteLine("  --request-timeout-minutes <n>  HTTP timeout for LM Studio calls. Default: 10.");
            Console.WriteLine("  --keep-worktrees          Preserve worktrees after the run.");
        }

        private static int Fail(string message)
        {
            Console.Error.WriteLine(message);
            return 1;
        }

        private static string SanitizeForFileName(string value)
            => string.Concat(value.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '-' : ch));
    }

    internal sealed class CliOptions
    {
        public string Command { get; private set; } = "help";
        public bool ShowHelp { get; private set; }
        public string? RepoRoot { get; private set; }
        public string? SuitePath { get; private set; }
        public string? RunRoot { get; private set; }
        public string Model { get; private set; } = string.Empty;
        public string Endpoint { get; private set; } = "http://127.0.0.1:1234/v1";
        public string? ApiKey { get; private set; }
        public int Attempts { get; private set; } = 1;
        public int MaxRepairRounds { get; private set; } = 1;
        public double Temperature { get; private set; } = 0.2;
        public int MaxTokens { get; private set; } = 2200;
        public int RequestTimeoutMinutes { get; private set; } = 10;
        public bool CleanupWorktrees { get; private set; } = true;
        public List<string> TaskIds { get; } = new();

        public static CliOptions Parse(string[] args)
        {
            var options = new CliOptions();
            if (args.Length == 0)
            {
                options.ShowHelp = true;
                return options;
            }

            options.Command = args[0];

            for (var index = 1; index < args.Length; index++)
            {
                var arg = args[index];
                switch (arg)
                {
                    case "--help":
                    case "-h":
                        options.ShowHelp = true;
                        break;
                    case "--repo-root":
                        options.RepoRoot = RequireValue(args, ref index, arg);
                        break;
                    case "--suite":
                        options.SuitePath = RequireValue(args, ref index, arg);
                        break;
                    case "--run-root":
                        options.RunRoot = RequireValue(args, ref index, arg);
                        break;
                    case "--task":
                        options.TaskIds.Add(RequireValue(args, ref index, arg));
                        break;
                    case "--model":
                        options.Model = RequireValue(args, ref index, arg);
                        break;
                    case "--endpoint":
                        options.Endpoint = RequireValue(args, ref index, arg);
                        break;
                    case "--api-key":
                        options.ApiKey = RequireValue(args, ref index, arg);
                        break;
                    case "--attempts":
                        options.Attempts = int.Parse(RequireValue(args, ref index, arg));
                        break;
                    case "--max-repair-rounds":
                        options.MaxRepairRounds = int.Parse(RequireValue(args, ref index, arg));
                        break;
                    case "--temperature":
                        options.Temperature = double.Parse(RequireValue(args, ref index, arg));
                        break;
                    case "--max-tokens":
                        options.MaxTokens = int.Parse(RequireValue(args, ref index, arg));
                        break;
                    case "--request-timeout-minutes":
                        options.RequestTimeoutMinutes = int.Parse(RequireValue(args, ref index, arg));
                        break;
                    case "--keep-worktrees":
                        options.CleanupWorktrees = false;
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown argument '{arg}'.");
                }
            }

            return options;
        }

        public string ResolveRepoRoot()
        {
            if (!string.IsNullOrWhiteSpace(RepoRoot))
            {
                return Path.GetFullPath(RepoRoot);
            }

            var current = new DirectoryInfo(Environment.CurrentDirectory);
            while (current is not null)
            {
                if (Directory.Exists(Path.Combine(current.FullName, ".git")))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new InvalidOperationException("Could not find repo root. Supply --repo-root.");
        }

        public string ResolveProjectRoot(string repoRoot)
            => Path.Combine(repoRoot, "server", "UnifiedPlatform.LlmEval");

        public string ResolveSuitePath(string projectRoot)
            => Path.GetFullPath(SuitePath ?? Path.Combine(projectRoot, "suite.json"));

        public string ResolveRunRoot(string projectRoot)
        {
            if (!string.IsNullOrWhiteSpace(RunRoot))
            {
                return Path.GetFullPath(RunRoot);
            }

            var repoRoot = Directory.GetParent(Directory.GetParent(projectRoot)!.FullName)!.FullName;
            return Path.Combine(repoRoot, ".llm-eval-runs");
        }

        private static string RequireValue(string[] args, ref int index, string arg)
        {
            if (index + 1 >= args.Length)
            {
                throw new InvalidOperationException($"Missing value for {arg}.");
            }

            index++;
            return args[index];
        }
    }
}
