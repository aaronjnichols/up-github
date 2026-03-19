using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Spectre.Console;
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

        private static readonly JsonSerializerOptions EventJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private static int Main(string[] args)
        {
            try
            {
                var options = CliOptions.Parse(args);
                var repoRoot = options.ResolveRepoRoot();
                var projectRoot = options.ResolveProjectRoot(repoRoot);
                var suitePath = options.ResolveSuitePath(projectRoot);
                var ui = new ConsoleApp();

                var loader = new TaskSuiteLoader();
                var suite = loader.Load(suitePath);

                if (options.ShowHelp || string.Equals(options.Command, "help", StringComparison.OrdinalIgnoreCase))
                {
                    PrintHelp();
                    return 0;
                }

                if (string.Equals(options.Command, "interactive", StringComparison.OrdinalIgnoreCase))
                {
                    return RunInteractive(ui, options, suite, repoRoot, projectRoot);
                }

                return options.Command.ToLowerInvariant() switch
                {
                    "list-tasks" => ListTasks(ui, suite),
                    "run" => RunSuite(ui, options, suite, repoRoot, projectRoot),
                    "leaderboard" => Leaderboard(ui, options, projectRoot, suite.Tasks.Count),
                    "cleanup" => Cleanup(ui, options, repoRoot, projectRoot),
                    "verify-seeds" => VerifySeeds(ui, options, suite, repoRoot, projectRoot),
                    _ => Fail($"Unknown command '{options.Command}'. Use 'help' for usage.")
                };
            }
            catch (OperationCanceledException)
            {
                new ConsoleApp().WriteCancellation();
                return 130;
            }
            catch (Exception ex)
            {
                new ConsoleApp().WriteError(ex.Message);
                return 1;
            }
        }

        private static int ListTasks(ConsoleApp ui, TaskSuiteDefinition suite)
        {
            ui.WriteTaskCatalog(suite);
            return 0;
        }

        private static int RunSuite(ConsoleApp ui, CliOptions options, TaskSuiteDefinition suite, string repoRoot, string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(options.Model))
            {
                return Fail("The run command requires --model.");
            }

            var runRoot = options.ResolveRunRoot(projectRoot);
            Directory.CreateDirectory(runRoot);
            var runHistory = new RunHistoryService();
            var priorRuns = runHistory.ListRuns(runRoot, suite.Tasks.Count);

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
                options.RequestTimeoutMinutes,
                options.MaxRepairRounds,
                options.Attempts,
                options.CleanupWorktrees,
                suite.Tasks.Count,
                selectedTasks);
            var report = ui.RunWithLiveDisplay((progress, cancellationToken) => runner.Run(request, progress, cancellationToken));

            var reportPath = Path.Combine(reportsDirectory, "report.json");
            File.WriteAllText(reportPath, JsonSerializer.Serialize(report, JsonOptions));

            var runtimeSummaryPath = Path.Combine(reportsDirectory, "runtime-summary.json");
            File.WriteAllText(runtimeSummaryPath, JsonSerializer.Serialize(BuildRuntimeSummary(runDirectory), JsonOptions));

            var markdownPath = Path.Combine(reportsDirectory, "report.md");
            File.WriteAllText(markdownPath, ReportMarkdownWriter.Write(report));

            var comparison = runHistory.BuildComparison(report, priorRuns);
            ui.WriteSummary(report, comparison, reportPath, markdownPath);
            return report.HasFailures ? 1 : 0;
        }

        private static int RunInteractive(ConsoleApp ui, CliOptions options, TaskSuiteDefinition suite, string repoRoot, string projectRoot)
        {
            var sessionOptions = options.Clone();

            while (true)
            {
                var recentRuns = new RunHistoryService().ListRuns(sessionOptions.ResolveRunRoot(projectRoot), suite.Tasks.Count);
                var action = ui.PromptHomeAction(sessionOptions, suite, recentRuns);

                switch (action)
                {
                    case HomeAction.StartRun:
                    {
                        var runOptions = ui.PromptRunConfiguration(sessionOptions, suite, editOnly: false);
                        try
                        {
                            RunSuite(ui, runOptions, suite, repoRoot, projectRoot);
                        }
                        catch (OperationCanceledException)
                        {
                            ui.WriteCancellation();
                        }
                        catch (Exception ex)
                        {
                            ui.WriteError(ex.Message);
                        }

                        ui.WaitForContinue();
                        break;
                    }
                    case HomeAction.EditDefaults:
                        sessionOptions = ui.PromptRunConfiguration(sessionOptions, suite, editOnly: true);
                        break;
                    case HomeAction.ViewTasks:
                        ShowTasks(ui, suite);
                        break;
                    case HomeAction.Leaderboard:
                        ShowLeaderboard(ui, sessionOptions, projectRoot, suite.Tasks.Count);
                        break;
                    case HomeAction.CleanupRuns:
                    {
                        ShowCleanup(ui, sessionOptions, repoRoot, projectRoot);
                        break;
                    }
                    case HomeAction.Help:
                        PrintHelp();
                        ui.WaitForContinue();
                        break;
                    case HomeAction.Exit:
                        return 0;
                }
            }
        }

        private static void ShowTasks(ConsoleApp ui, TaskSuiteDefinition suite)
        {
            ui.WriteTaskCatalog(suite);
            ui.WaitForContinue();
        }

        private static void ShowLeaderboard(ConsoleApp ui, CliOptions options, string projectRoot, int suiteTaskCount)
        {
            var runHistory = new RunHistoryService();
            while (true)
            {
                var leaderboard = runHistory.BuildLeaderboard(
                    runHistory.ListRuns(options.ResolveRunRoot(projectRoot), suiteTaskCount),
                    options.LeaderboardSort,
                    options.GetLeaderboardModelFilters());
                var action = ui.ShowInteractiveLeaderboard(leaderboard);

                switch (action)
                {
                    case LeaderboardAction.EditFilter:
                        options.LeaderboardModelFilter = ui.PromptLeaderboardFilterValue(options.LeaderboardModelFilter);
                        break;
                    case LeaderboardAction.ClearFilter:
                        options.LeaderboardModelFilter = string.Empty;
                        break;
                    case LeaderboardAction.ChangeSort:
                        options.LeaderboardSort = ui.PromptLeaderboardSort(options.LeaderboardSort);
                        break;
                    case LeaderboardAction.Refresh:
                        break;
                    case LeaderboardAction.Back:
                        return;
                }
            }
        }

        private static void ShowCleanup(ConsoleApp ui, CliOptions options, string repoRoot, string projectRoot)
        {
            var git = new GitWorktreeManager(repoRoot);
            var cleanup = new CleanupService(git);
            var runRoot = options.ResolveRunRoot(projectRoot);
            var runId = ui.PromptCleanupTarget(cleanup.ListRuns(runRoot));
            if (runId is null && cleanup.ListRuns(runRoot).Count == 0)
            {
                ui.WaitForContinue();
                return;
            }

            var action = ui.PromptCleanupAction(runId);
            if (action == CleanupAction.Back)
            {
                return;
            }

            CleanupSummary summary;
            if (action == CleanupAction.DeleteRun)
            {
                if (!ui.ConfirmDeleteRun(runId))
                {
                    return;
                }

                summary = cleanup.DeleteRuns(runRoot, runId);
            }
            else
            {
                summary = cleanup.CleanupRunWorktrees(runRoot, runId);
            }

            ui.WriteCleanupSummary(summary, runId);
            ui.WaitForContinue();
        }

        private static int Leaderboard(ConsoleApp ui, CliOptions options, string projectRoot, int suiteTaskCount)
        {
            var runHistory = new RunHistoryService();
            var leaderboard = runHistory.BuildLeaderboard(
                runHistory.ListRuns(options.ResolveRunRoot(projectRoot), suiteTaskCount),
                options.LeaderboardSort,
                options.GetLeaderboardModelFilters());
            ui.WriteLeaderboard(leaderboard);
            return 0;
        }

        private static int Cleanup(ConsoleApp ui, CliOptions options, string repoRoot, string projectRoot)
        {
            var git = new GitWorktreeManager(repoRoot);
            var cleanup = new CleanupService(git);
            var runRoot = options.ResolveRunRoot(projectRoot);
            var summary = cleanup.CleanupRunWorktrees(runRoot, options.RunId);
            ui.WriteCleanupSummary(summary, options.RunId);
            return summary.FailedRemovals == 0 ? 0 : 1;
        }

        private static int VerifySeeds(ConsoleApp ui, CliOptions options, TaskSuiteDefinition suite, string repoRoot, string projectRoot)
        {
            var git = new GitWorktreeManager(repoRoot);
            var commandRunner = new PowerShellCommandRunner();
            var verifier = new SeedVerifierService(git, commandRunner);
            var outputRoot = Path.Combine(projectRoot, "artifacts", "seed-verification");
            if (Directory.Exists(outputRoot))
            {
                Directory.Delete(outputRoot, true);
            }

            var selectedTasks = suite.Tasks
                .Where(task => options.TaskIds.Count == 0 || options.TaskIds.Contains(task.Id, StringComparer.OrdinalIgnoreCase))
                .ToList();

            if (selectedTasks.Count == 0)
            {
                return Fail("No tasks matched the supplied filters.");
            }

            ui.ShowBanner();
            var summary = verifier.Verify(repoRoot, projectRoot, selectedTasks, outputRoot);
            foreach (var result in summary.Results.OrderBy(x => x.TaskId))
            {
                var status = result.Skipped ? "[yellow]SKIPPED[/]" : result.Passed ? "[green]PASS[/]" : "[red]FAIL[/]";
                AnsiConsole.MarkupLine($"{status} {Markup.Escape(result.TaskId)}: {Markup.Escape(result.Detail)}");
            }

            AnsiConsole.MarkupLine(
                $"[bold]Verified:[/] {summary.VerifiedTasks}  [bold]Passed:[/] {summary.PassedTasks}  [bold]Skipped:[/] {summary.SkippedTasks}");
            AnsiConsole.MarkupLine($"Artifacts: {Markup.Escape(outputRoot)}");
            return summary.Results.Any(x => x.Verified && !x.Passed) ? 1 : 0;
        }

        private static void PrintHelp()
        {
            var ui = new ConsoleApp();
            ui.ShowBanner();

            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn("[bold]Command[/]");
            table.AddColumn("[bold]Description[/]");
            table.AddRow("list-tasks", "Show the current benchmark catalog.");
            table.AddRow("run", "Execute the suite against a local model endpoint.");
            table.AddRow("leaderboard", "Show saved run rankings and per-model aggregates.");
            table.AddRow("cleanup", "Remove preserved worktrees and prune Git metadata.");
            table.AddRow("verify-seeds", "Check that broken seeds fail and canonical files pass.");

            var optionsTable = new Table().Border(TableBorder.Rounded).Expand();
            optionsTable.AddColumn("[bold]Option[/]");
            optionsTable.AddColumn("[bold]Description[/]");
            optionsTable.AddRow("--repo-root <path>", "Override repository root.");
            optionsTable.AddRow("--suite <path>", "Override suite.json path.");
            optionsTable.AddRow("--run-root <path>", "Override output directory for reports/worktrees.");
            optionsTable.AddRow("--run-id <id>", "Target a specific preserved run for cleanup.");
            optionsTable.AddRow("--task <task-id>", "Run only one task. Repeat to target multiple tasks.");
            optionsTable.AddRow("--model <name>", "Model id exposed by the OpenAI-compatible endpoint.");
            optionsTable.AddRow("--endpoint <url>", "OpenAI-compatible endpoint. Default: http://127.0.0.1:1234/v1");
            optionsTable.AddRow("--api-key <value>", "Optional API key if LM Studio requires one.");
            optionsTable.AddRow("--attempts <n>", "Samples per task. Default: 1.");
            optionsTable.AddRow("--max-repair-rounds <n>", "Validation repair turns per attempt. Default: 1.");
            optionsTable.AddRow("--temperature <n>", "Sampling temperature. Default: 0.2.");
            optionsTable.AddRow("--max-tokens <n>", "Max completion tokens. Default: 128000.");
            optionsTable.AddRow("--request-timeout-minutes <n>", "HTTP timeout for model calls. Default: 10.");
            optionsTable.AddRow("--leaderboard-sort <key>", "Sort leaderboard by overall, patch, analysis, throughput, efficiency, or newest.");
            optionsTable.AddRow("--leaderboard-model <text>", "Filter leaderboard to models containing this text. Repeat to add more filters.");
            optionsTable.AddRow("--keep-worktrees", "Preserve worktrees for successful runs.");

            AnsiConsole.Write(table);
            AnsiConsole.Write(optionsTable);
        }

        private static int Fail(string message)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(message)}[/]");
            return 1;
        }

        private static RuntimeSummary BuildRuntimeSummary(string runDirectory)
        {
            var eventsPath = Path.Combine(runDirectory, "reports", "events.jsonl");
            var tracker = new RunRuntimeTracker();
            if (!File.Exists(eventsPath))
            {
                return tracker.ToSummary();
            }

            foreach (var payload in ReadEventPayloads(eventsPath))
            {
                var runEvent = JsonSerializer.Deserialize<RunEvent>(payload, EventJsonOptions);
                if (runEvent is not null)
                {
                    tracker.Apply(runEvent);
                }
            }

            return tracker.ToSummary();
        }

        private static string SanitizeForFileName(string value)
            => string.Concat(value.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '-' : ch));

        private static IEnumerable<string> ReadEventPayloads(string path)
        {
            var content = File.ReadAllText(path);
            var startIndex = -1;
            var depth = 0;
            var inString = false;
            var isEscaped = false;

            for (var index = 0; index < content.Length; index++)
            {
                var ch = content[index];

                if (startIndex < 0)
                {
                    if (char.IsWhiteSpace(ch))
                    {
                        continue;
                    }

                    if (ch != '{')
                    {
                        continue;
                    }

                    startIndex = index;
                    depth = 1;
                    continue;
                }

                if (isEscaped)
                {
                    isEscaped = false;
                    continue;
                }

                if (ch == '\\')
                {
                    isEscaped = true;
                    continue;
                }

                if (ch == '"')
                {
                    inString = !inString;
                    continue;
                }

                if (inString)
                {
                    continue;
                }

                if (ch == '{')
                {
                    depth++;
                }
                else if (ch == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        yield return content[startIndex..(index + 1)];
                        startIndex = -1;
                    }
                }
            }
        }
    }

    internal sealed class CliOptions
    {
        public string Command { get; set; } = "interactive";
        public bool ShowHelp { get; private set; }
        public string? RepoRoot { get; set; }
        public string? SuitePath { get; set; }
        public string? RunRoot { get; set; }
        public string? RunId { get; set; }
        public string Model { get; set; } = string.Empty;
        public string Endpoint { get; set; } = "http://127.0.0.1:1234/v1";
        public string? ApiKey { get; set; }
        public int Attempts { get; set; } = 1;
        public int MaxRepairRounds { get; set; } = 1;
        public double Temperature { get; set; } = 0.2;
        public int MaxTokens { get; set; } = 128000;
        public int RequestTimeoutMinutes { get; set; } = 10;
        public bool CleanupWorktrees { get; set; } = true;
        public LeaderboardSort LeaderboardSort { get; set; } = LeaderboardSort.OverallScore;
        public string LeaderboardModelFilter { get; set; } = string.Empty;
        public List<string> TaskIds { get; } = new();

        public static CliOptions Parse(string[] args)
        {
            var options = new CliOptions();
            if (args.Length == 0)
            {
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
                    case "--run-id":
                        options.RunId = RequireValue(args, ref index, arg);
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
                    case "--leaderboard-sort":
                        options.LeaderboardSort = ParseLeaderboardSort(RequireValue(args, ref index, arg));
                        break;
                    case "--leaderboard-model":
                        var filter = RequireValue(args, ref index, arg);
                        options.LeaderboardModelFilter = string.IsNullOrWhiteSpace(options.LeaderboardModelFilter)
                            ? filter
                            : $"{options.LeaderboardModelFilter},{filter}";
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

        public CliOptions Clone()
        {
            var clone = new CliOptions
            {
                Command = Command,
                RepoRoot = RepoRoot,
                SuitePath = SuitePath,
                RunRoot = RunRoot,
                RunId = RunId,
                Model = Model,
                Endpoint = Endpoint,
                ApiKey = ApiKey,
                Attempts = Attempts,
                MaxRepairRounds = MaxRepairRounds,
                Temperature = Temperature,
                MaxTokens = MaxTokens,
                RequestTimeoutMinutes = RequestTimeoutMinutes,
                CleanupWorktrees = CleanupWorktrees,
                LeaderboardSort = LeaderboardSort,
                LeaderboardModelFilter = LeaderboardModelFilter
            };
            clone.TaskIds.AddRange(TaskIds);
            return clone;
        }

        public IReadOnlyList<string> GetLeaderboardModelFilters()
            => string.IsNullOrWhiteSpace(LeaderboardModelFilter)
                ? Array.Empty<string>()
                : LeaderboardModelFilter
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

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

        private static LeaderboardSort ParseLeaderboardSort(string value)
            => value.ToLowerInvariant() switch
            {
                "overall" => LeaderboardSort.OverallScore,
                "patch" => LeaderboardSort.PatchScore,
                "analysis" => LeaderboardSort.AnalysisScore,
                "throughput" => LeaderboardSort.AverageTokensPerSecond,
                "tokens-per-second" => LeaderboardSort.AverageTokensPerSecond,
                "score-per-second" => LeaderboardSort.ScorePerSecond,
                "efficiency" => LeaderboardSort.ScorePer1kTokens,
                "score-per-1k-tokens" => LeaderboardSort.ScorePer1kTokens,
                "newest" => LeaderboardSort.Newest,
                _ => throw new InvalidOperationException($"Unknown leaderboard sort '{value}'.")
            };
    }
}
