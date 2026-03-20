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
                    "leaderboard" => Leaderboard(ui, options, projectRoot, GetDefaultSuiteTaskCount(suite)),
                    "cleanup" => Cleanup(ui, options, repoRoot, projectRoot),
                    "verify-seeds" => VerifySeeds(ui, options, suite, repoRoot, projectRoot),
                    "build-vision-dataset" => BuildVisionDataset(ui, options),
                    "validate-vision-benchmark" => ValidateVisionBenchmark(ui, options, suite, projectRoot),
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
            var defaultSuiteTaskCount = GetDefaultSuiteTaskCount(suite);
            var priorRuns = runHistory.ListRuns(runRoot, defaultSuiteTaskCount);

            var lmStudioClient = new LmStudioClient(options.Endpoint, options.ApiKey, TimeSpan.FromMinutes(options.RequestTimeoutMinutes));
            var git = new GitWorktreeManager(repoRoot);
            var commandRunner = new PowerShellCommandRunner();
            var runner = new TaskRunner(lmStudioClient, git, commandRunner);

            IReadOnlyList<TaskDefinition> selectedTasks;
            try
            {
                selectedTasks = ResolveRunTasks(options, suite, Environment.CurrentDirectory);
            }
            catch (InvalidOperationException ex)
            {
                return Fail(ex.Message);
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
                string.IsNullOrWhiteSpace(options.VisionImageRoot)
                    ? null
                    : ResolveUserPath(Environment.CurrentDirectory, options.VisionImageRoot, "image root"),
                defaultSuiteTaskCount,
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
                var recentRuns = new RunHistoryService().ListRuns(sessionOptions.ResolveRunRoot(projectRoot), GetDefaultSuiteTaskCount(suite));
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
                        ShowLeaderboard(ui, sessionOptions, projectRoot, GetDefaultSuiteTaskCount(suite));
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

        private static int BuildVisionDataset(ConsoleApp ui, CliOptions options)
        {
            var loader = new VisionBenchmarkLoader();
            var compiler = new VisionDatasetCompiler();
            var benchmarkPath = ResolveUserPath(Environment.CurrentDirectory, options.VisionBenchmarkPath, "benchmark");
            var mappingPath = ResolveUserPath(Environment.CurrentDirectory, options.VisionMappingPath ?? GetSiblingPath(benchmarkPath, "spreadsheet-mapping.json"), "mapping");
            var outputPath = ResolveUserPath(Environment.CurrentDirectory, options.VisionOutputPath ?? ResolveDefaultVisionOutputPath(benchmarkPath), "output");

            if (string.IsNullOrWhiteSpace(options.VisionSpreadsheetPath))
            {
                return Fail("build-vision-dataset requires --vision-spreadsheet.");
            }

            if (string.IsNullOrWhiteSpace(options.VisionImageRoot))
            {
                return Fail("build-vision-dataset requires --vision-image-root.");
            }

            var spreadsheetPath = ResolveUserPath(Environment.CurrentDirectory, options.VisionSpreadsheetPath, "spreadsheet");
            var imageRoot = ResolveUserPath(Environment.CurrentDirectory, options.VisionImageRoot, "image root");
            var manifestImageRoot = CreatePortableVisionImageRoot(outputPath, imageRoot);

            ui.ShowBanner(hero: false, title: "Build Vision Dataset", subtitle: Path.GetFileName(benchmarkPath));
            var benchmark = loader.LoadBenchmark(benchmarkPath);
            var mapping = loader.LoadMapping(mappingPath);
            var dataset = compiler.Compile(benchmark, mapping, spreadsheetPath, imageRoot, manifestImageRoot);
            loader.SaveDataset(outputPath, dataset);
            AnsiConsole.MarkupLine($"[green]Built[/] {Markup.Escape(outputPath)}");
            AnsiConsole.MarkupLine($"[bold]Cases:[/] {dataset.Cases.Count}");
            AnsiConsole.MarkupLine($"[bold]Image Root:[/] {Markup.Escape(dataset.DefaultImageRoot)}");
            return 0;
        }

        private static int ValidateVisionBenchmark(ConsoleApp ui, CliOptions options, TaskSuiteDefinition suite, string projectRoot)
        {
            var loader = new VisionBenchmarkLoader();
            var scoringService = new VisionScoringService();
            var validator = new VisionBenchmarkValidationService(scoringService);
            IReadOnlyList<TaskDefinition> selectedTasks;
            try
            {
                selectedTasks = ResolveVisionValidationTasks(options, suite, Environment.CurrentDirectory);
            }
            catch (InvalidOperationException ex)
            {
                return Fail(ex.Message);
            }

            ui.ShowBanner(hero: false, title: "Validate Vision Benchmark", subtitle: $"{selectedTasks.Count} selected");
            var failed = false;

            foreach (var task in selectedTasks)
            {
                var benchmarkPath = ResolveTaskVisionPath(projectRoot, task.BenchmarkPath, "benchmark");
                var datasetPath = ResolveTaskVisionPath(projectRoot, task.DatasetPath, "dataset");
                var benchmark = loader.LoadBenchmark(benchmarkPath);
                var dataset = loader.LoadDataset(datasetPath);
                var imageRoot = !string.IsNullOrWhiteSpace(options.VisionImageRoot)
                    ? ResolveUserPath(Environment.CurrentDirectory, options.VisionImageRoot, "image root")
                    : ResolveDatasetImageRoot(datasetPath, dataset.DefaultImageRoot);
                var summary = validator.Validate(benchmark, dataset, imageRoot);
                failed |= !summary.Passed;
                var header = summary.Passed ? "[green]PASS[/]" : "[red]FAIL[/]";
                AnsiConsole.MarkupLine($"{header} {Markup.Escape(task.Id)}  [grey]({summary.CaseCount} cases • self-score {summary.SelfScore:F1}%)[/]");
                foreach (var issue in summary.Issues.Take(10))
                {
                    AnsiConsole.MarkupLine($"  [yellow]-[/] {Markup.Escape(issue)}");
                }
            }

            return failed ? 1 : 0;
        }

        internal static IReadOnlyList<TaskDefinition> ResolveRunTasks(CliOptions options, TaskSuiteDefinition suite, string currentDirectory)
        {
            var hasAdHocPath = !string.IsNullOrWhiteSpace(options.VisionBenchmarkPath) || !string.IsNullOrWhiteSpace(options.VisionDatasetPath);
            if (hasAdHocPath)
            {
                if (string.IsNullOrWhiteSpace(options.VisionBenchmarkPath) || string.IsNullOrWhiteSpace(options.VisionDatasetPath))
                {
                    throw new InvalidOperationException("run requires both --vision-benchmark and --vision-dataset when using an ad hoc vision benchmark.");
                }

                return
                [
                    new TaskDefinition
                    {
                        Id = "ad-hoc-vision-run",
                        Title = "Ad hoc vision run",
                        Kind = TaskKinds.VisionExtraction,
                        ScoringMode = TaskScoringModes.ContinuousScore,
                        ExecutionMode = TaskExecutionModes.Direct,
                        Category = "vision-document",
                        Points = 100,
                        Prompt = string.Empty,
                        BenchmarkPath = ResolveUserPath(currentDirectory, options.VisionBenchmarkPath, "benchmark"),
                        DatasetPath = ResolveUserPath(currentDirectory, options.VisionDatasetPath, "dataset")
                    }
                ];
            }

            var selectedTasks = suite.Tasks
                .Where(task => options.TaskIds.Count == 0
                    ? task.IsIncludedInDefaultRun()
                    : options.TaskIds.Contains(task.Id, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (selectedTasks.Count == 0)
            {
                throw new InvalidOperationException("No tasks matched the supplied filters.");
            }

            return selectedTasks;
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
            table.AddRow("build-vision-dataset", "Compile a spreadsheet-backed vision dataset manifest.");
            table.AddRow("validate-vision-benchmark", "Validate a vision benchmark, dataset, and image root.");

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
            optionsTable.AddRow("--vision-image-root <path>", "Override the dataset image root for vision tasks and vision commands.");
            optionsTable.AddRow("--vision-benchmark <path>", "Path to a benchmark.json file for vision build/validate commands.");
            optionsTable.AddRow("--vision-dataset <path>", "Path to a dataset.json file for validate-vision-benchmark.");
            optionsTable.AddRow("--vision-spreadsheet <path>", "Spreadsheet input for build-vision-dataset.");
            optionsTable.AddRow("--vision-mapping <path>", "Spreadsheet mapping config for build-vision-dataset.");
            optionsTable.AddRow("--vision-output <path>", "Dataset output path for build-vision-dataset.");
            optionsTable.AddRow("--leaderboard-sort <key>", "Sort leaderboard by overall, patch, analysis, vision, throughput, efficiency, or newest.");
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

        internal static IReadOnlyList<TaskDefinition> ResolveVisionValidationTasks(CliOptions options, TaskSuiteDefinition suite, string currentDirectory)
        {
            var hasAdHocPath = !string.IsNullOrWhiteSpace(options.VisionBenchmarkPath) || !string.IsNullOrWhiteSpace(options.VisionDatasetPath);
            if (hasAdHocPath)
            {
                if (string.IsNullOrWhiteSpace(options.VisionBenchmarkPath) || string.IsNullOrWhiteSpace(options.VisionDatasetPath))
                {
                    throw new InvalidOperationException("validate-vision-benchmark requires both --vision-benchmark and --vision-dataset when using ad hoc files.");
                }

                return
                [
                    new TaskDefinition
                    {
                        Id = "ad-hoc-vision-benchmark",
                        Title = "Ad hoc vision benchmark",
                        Kind = TaskKinds.VisionExtraction,
                        ScoringMode = TaskScoringModes.ContinuousScore,
                        ExecutionMode = TaskExecutionModes.Direct,
                        BenchmarkPath = ResolveUserPath(currentDirectory, options.VisionBenchmarkPath, "benchmark"),
                        DatasetPath = ResolveUserPath(currentDirectory, options.VisionDatasetPath, "dataset")
                    }
                ];
            }

            var selectedTasks = suite.Tasks
                .Where(task => task.IsKind(TaskKinds.VisionExtraction))
                .Where(task => options.TaskIds.Count == 0
                    ? task.IsIncludedInDefaultRun()
                    : options.TaskIds.Contains(task.Id, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (selectedTasks.Count == 0)
            {
                throw new InvalidOperationException("validate-vision-benchmark requires a vision task selection or both --vision-benchmark and --vision-dataset.");
            }

            return selectedTasks;
        }

        internal static int GetDefaultSuiteTaskCount(TaskSuiteDefinition suite)
            => suite.Tasks.Count(task => task.IsIncludedInDefaultRun());

        internal static string ResolveUserPath(string currentDirectory, string? path, string label)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new InvalidOperationException($"Missing vision {label} path.");
            }

            path = Environment.ExpandEnvironmentVariables(path);
            return Path.IsPathRooted(path)
                ? Path.GetFullPath(path)
                : Path.GetFullPath(Path.Combine(currentDirectory, path));
        }

        internal static string ResolveTaskVisionPath(string projectRoot, string? path, string label)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new InvalidOperationException($"Missing vision {label} path.");
            }

            path = Environment.ExpandEnvironmentVariables(path);
            return Path.IsPathRooted(path)
                ? Path.GetFullPath(path)
                : Path.GetFullPath(Path.Combine(projectRoot, path));
        }

        private static string GetSiblingPath(string path, string fileName)
            => Path.Combine(Path.GetDirectoryName(path)!, fileName);

        internal static string ResolveDefaultVisionOutputPath(string benchmarkPath)
        {
            var datasetLocalExamplePath = GetSiblingPath(benchmarkPath, "dataset.local.example.json");
            if (File.Exists(datasetLocalExamplePath))
            {
                return GetSiblingPath(benchmarkPath, "dataset.local.json");
            }

            return GetSiblingPath(benchmarkPath, "dataset.json");
        }

        internal static string CreatePortableVisionImageRoot(string datasetPath, string imageRoot)
        {
            var datasetDirectory = Path.GetDirectoryName(datasetPath)
                ?? throw new InvalidOperationException($"Could not resolve dataset directory for '{datasetPath}'.");
            var relativePath = Path.GetRelativePath(datasetDirectory, imageRoot);
            return Path.IsPathRooted(relativePath) ? imageRoot : relativePath;
        }

        private static string ResolveDatasetImageRoot(string datasetPath, string defaultImageRoot)
        {
            if (string.IsNullOrWhiteSpace(defaultImageRoot))
            {
                throw new InvalidOperationException("Vision dataset is missing defaultImageRoot.");
            }

            return Path.IsPathRooted(defaultImageRoot)
                ? defaultImageRoot
                : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(datasetPath)!, defaultImageRoot));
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
        public string? VisionImageRoot { get; set; }
        public string? VisionBenchmarkPath { get; set; }
        public string? VisionDatasetPath { get; set; }
        public string? VisionSpreadsheetPath { get; set; }
        public string? VisionMappingPath { get; set; }
        public string? VisionOutputPath { get; set; }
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
                    case "--vision-image-root":
                        options.VisionImageRoot = RequireValue(args, ref index, arg);
                        break;
                    case "--vision-benchmark":
                        options.VisionBenchmarkPath = RequireValue(args, ref index, arg);
                        break;
                    case "--vision-dataset":
                        options.VisionDatasetPath = RequireValue(args, ref index, arg);
                        break;
                    case "--vision-spreadsheet":
                        options.VisionSpreadsheetPath = RequireValue(args, ref index, arg);
                        break;
                    case "--vision-mapping":
                        options.VisionMappingPath = RequireValue(args, ref index, arg);
                        break;
                    case "--vision-output":
                        options.VisionOutputPath = RequireValue(args, ref index, arg);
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
                VisionImageRoot = VisionImageRoot,
                VisionBenchmarkPath = VisionBenchmarkPath,
                VisionDatasetPath = VisionDatasetPath,
                VisionSpreadsheetPath = VisionSpreadsheetPath,
                VisionMappingPath = VisionMappingPath,
                VisionOutputPath = VisionOutputPath,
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
                "vision" => LeaderboardSort.VisionScore,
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
