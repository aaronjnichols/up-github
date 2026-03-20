using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Rendering;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class ConsoleApp
    {
        private readonly object _lock = new();
        private readonly RunRuntimeTracker _runtimeTracker = new();
        private RunScreenView _view = RunScreenView.Overview;
        private RunPanelFocus _focusedPanel = RunPanelFocus.Queue;
        private int _queueScrollOffset;
        private int _selectedTaskIndex;
        private int _eventScrollOffset;
        private int _promptScrollOffset;
        private int _responseScrollOffset;
        private int _validatorScrollOffset;
        private bool _promptExpanded;
        private bool _responseExpanded;
        private bool _verboseLog;
        private bool _cancelRequested;
        private static bool CanUseInteractiveConsole => !Console.IsInputRedirected && !Console.IsOutputRedirected;

        public void ShowBanner(bool hero = true, string? title = null, string? subtitle = null)
        {
            if (CanUseInteractiveConsole)
            {
                AnsiConsole.Clear();
            }

            if (hero)
            {
                AnsiConsole.Write(new FigletText("Atwell LLM Eval").LeftJustified().Color(Color.CadetBlue));
                AnsiConsole.Write(new Rule("[grey]Local Coding + Vision Harness[/]").RuleStyle("grey").LeftJustified());
                return;
            }

            var header = new Grid();
            header.AddColumn(new GridColumn().Width(20));
            header.AddColumn();
            header.AddRow("[bold cadetblue]Atwell LLM Eval[/]", $"[bold]{Markup.Escape(title ?? "Run Console")}[/]");
            header.AddRow("[grey]Harness[/]", $"[grey]{Markup.Escape(subtitle ?? "Keyboard-driven run dashboard")}[/]");
            AnsiConsole.Write(new Panel(header).Border(BoxBorder.Rounded).BorderColor(Color.Grey).Expand());
        }

        public void WriteTaskCatalog(TaskSuiteDefinition suite)
        {
            ShowBanner(hero: false, title: "Task Catalog", subtitle: suite.Name);
            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn("[bold]Id[/]");
            table.AddColumn("[bold]Kind[/]");
            table.AddColumn("[bold]Scope[/]");
            table.AddColumn("[bold]Category[/]");
            table.AddColumn("[bold]Points[/]");
            table.AddColumn("[bold]Title[/]");

            foreach (var task in suite.Tasks.OrderBy(x => x.Kind).ThenBy(x => x.Id))
            {
                table.AddRow(
                    task.Id,
                    task.Kind,
                    task.IsIncludedInDefaultRun() ? "default" : "opt-in",
                    task.Category,
                    task.Points.ToString("0.##"),
                    Markup.Escape(task.Title));
            }

            AnsiConsole.Write(table);
        }

        public HomeAction PromptHomeAction(CliOptions options, TaskSuiteDefinition suite, IReadOnlyList<SavedRunSummary> recentRuns)
        {
            ShowBanner(hero: true);
            AnsiConsole.Write(BuildHomeLayout(options, suite, recentRuns));

            return AnsiConsole.Prompt(
                new SelectionPrompt<HomeAction>()
                    .Title("[bold]Choose an action[/]")
                    .AddChoices(HomeAction.StartRun, HomeAction.EditDefaults, HomeAction.ViewTasks, HomeAction.Leaderboard, HomeAction.CleanupRuns, HomeAction.Help, HomeAction.Exit)
                    .UseConverter(action => action switch
                    {
                        HomeAction.StartRun => "Start New Run",
                        HomeAction.EditDefaults => "Edit Defaults",
                        HomeAction.ViewTasks => "View Task Catalog",
                        HomeAction.Leaderboard => "Leaderboard",
                        HomeAction.CleanupRuns => "Cleanup Previous Runs",
                        HomeAction.Help => "Help",
                        HomeAction.Exit => "Exit",
                        _ => action.ToString()
                    }));
        }

        public CliOptions PromptRunConfiguration(CliOptions defaults, TaskSuiteDefinition suite, bool editOnly)
        {
            var options = defaults.Clone();
            HydrateResolvedRunPaths(options, defaults);

            ShowBanner(hero: false, title: "Run Configuration", subtitle: editOnly ? "Review defaults and edit only what you need" : "Set the model, then change only the settings you want");
            AnsiConsole.Write(new Panel("[grey]Enter the model first, then choose any settings you want to override.[/]").Border(BoxBorder.Rounded).Expand());
            options.Model = PromptRequiredString("Model name", options.Model);

            ShowBanner(hero: false, title: "Run Configuration", subtitle: editOnly ? "Defaults ready to edit" : "Defaults after model selection");
            AnsiConsole.Write(BuildRunConfigurationPanel(options, suite));
            var editableFields = GetRunConfigurationEditableFields(suite);

            var selectedFields = AnsiConsole.Prompt(
                new MultiSelectionPrompt<string>()
                    .Title("[bold]Select settings to change[/] ([grey]leave empty to keep everything as shown[/])")
                    .NotRequired()
                    .InstructionsText("[grey](Press [blue]<space>[/] to toggle, [green]<enter>[/] to continue)[/]")
                    .AddChoices(editableFields));

            if (selectedFields.Contains("Model name", StringComparer.Ordinal))
            {
                options.Model = PromptRequiredString("Model name", options.Model);
            }

            if (selectedFields.Contains("Endpoint URL", StringComparer.Ordinal))
            {
                options.Endpoint = PromptString("Endpoint URL", options.Endpoint);
            }

            if (selectedFields.Contains("API key", StringComparer.Ordinal))
            {
                options.ApiKey = PromptApiKey(options.ApiKey);
            }

            if (selectedFields.Contains("Attempts", StringComparer.Ordinal))
            {
                options.Attempts = PromptInt("Attempts", options.Attempts, 1);
            }

            if (selectedFields.Contains("Max repair rounds", StringComparer.Ordinal))
            {
                options.MaxRepairRounds = PromptInt("Max repair rounds", options.MaxRepairRounds, 0);
            }

            if (selectedFields.Contains("Max tokens", StringComparer.Ordinal))
            {
                options.MaxTokens = PromptInt("Max tokens", options.MaxTokens, 1);
            }

            if (selectedFields.Contains("Request timeout minutes", StringComparer.Ordinal))
            {
                options.RequestTimeoutMinutes = PromptInt("Request timeout minutes", options.RequestTimeoutMinutes, 1);
            }

            if (selectedFields.Contains("Temperature", StringComparer.Ordinal))
            {
                options.Temperature = PromptDouble("Temperature", options.Temperature, 0);
            }

            if (selectedFields.Contains("Vision image root", StringComparer.Ordinal))
            {
                options.VisionImageRoot = PromptString("Vision image root", options.VisionImageRoot ?? string.Empty, allowEmpty: true);
            }

            if (selectedFields.Contains("Keep successful worktrees", StringComparer.Ordinal))
            {
                options.CleanupWorktrees = !AnsiConsole.Confirm("Keep successful worktrees after a run?", !options.CleanupWorktrees);
            }

            if (selectedFields.Contains("Repo root", StringComparer.Ordinal))
            {
                options.RepoRoot = PromptString("Repo root", options.RepoRoot!);
                HydrateResolvedRunPaths(options, defaults);
            }

            if (selectedFields.Contains("Suite path", StringComparer.Ordinal))
            {
                options.SuitePath = PromptString("Suite path", options.SuitePath!);
            }

            if (selectedFields.Contains("Run root", StringComparer.Ordinal))
            {
                options.RunRoot = PromptString("Run root", options.RunRoot!);
            }

            if (selectedFields.Contains("Tasks", StringComparer.Ordinal))
            {
                PromptTaskSelection(options, suite);
            }

            options.Command = "run";
            return options;
        }

        public string? PromptCleanupTarget(IReadOnlyList<SavedRunSummary> runs)
        {
            if (runs.Count == 0)
            {
                AnsiConsole.Write(new Panel("[grey]No previous runs were found.[/]").Border(BoxBorder.Rounded));
                return null;
            }

            var choices = new List<string> { "All runs" };
            choices.AddRange(runs.Select(x => x.RunId));
            var selection = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("[bold]Choose cleanup target[/]").AddChoices(choices));
            return string.Equals(selection, "All runs", StringComparison.OrdinalIgnoreCase) ? null : selection;
        }

        public CleanupAction PromptCleanupAction(string? runId)
            => AnsiConsole.Prompt(
                new SelectionPrompt<CleanupAction>()
                    .Title("[bold]Choose cleanup action[/]")
                    .AddChoices(CleanupAction.CleanupWorktrees, CleanupAction.DeleteRun, CleanupAction.Back)
                    .UseConverter(action => action switch
                    {
                        CleanupAction.CleanupWorktrees => string.IsNullOrWhiteSpace(runId) ? "Cleanup Preserved Worktrees For All Runs" : $"Cleanup Preserved Worktrees For {runId}",
                        CleanupAction.DeleteRun => string.IsNullOrWhiteSpace(runId) ? "Delete All Saved Runs" : $"Delete Run {runId}",
                        CleanupAction.Back => "Back",
                        _ => action.ToString()
                    }));

        public bool ConfirmDeleteRun(string? runId)
            => AnsiConsole.Confirm(
                string.IsNullOrWhiteSpace(runId)
                    ? "Delete all saved LLMEval runs? This removes reports and artifacts."
                    : $"Delete saved run '{runId}'? This removes its reports and artifacts.",
                false);

        public LeaderboardSort PromptLeaderboardSort(LeaderboardSort currentSort)
            => AnsiConsole.Prompt(
                new SelectionPrompt<LeaderboardSort>()
                    .Title("[bold]Sort leaderboard by[/]")
                    .AddChoices(Enum.GetValues<LeaderboardSort>())
                    .UseConverter(GetLeaderboardSortLabel)
                    .HighlightStyle(new Style(foreground: Color.CadetBlue))
                    .PageSize(10));

        public string PromptLeaderboardFilterValue(string currentFilter)
            => AnsiConsole.Prompt(
                new TextPrompt<string>("[bold]Leaderboard model filter[/] ([grey]comma-separated partial names, blank for all[/])")
                    .DefaultValue(currentFilter)
                    .ShowDefaultValue(!string.IsNullOrWhiteSpace(currentFilter))
                    .AllowEmpty());

        public EvalRunReport RunWithLiveDisplay(Func<Action<RunEvent>, CancellationToken, EvalRunReport> runAction)
        {
            if (!CanUseInteractiveConsole)
            {
                using var nonInteractiveCancellation = new CancellationTokenSource();
                return runAction(UpdateProgress, nonInteractiveCancellation.Token);
            }

            ResetRunState();
            using var cancellationTokenSource = new CancellationTokenSource();
            EvalRunReport? report = null;
            Exception? error = null;

            var executionTask = Task.Run(() =>
            {
                try
                {
                    report = runAction(UpdateProgress, cancellationTokenSource.Token);
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            }, cancellationTokenSource.Token);

            AnsiConsole.Live(BuildRunLayout())
                .AutoClear(false)
                .Overflow(VerticalOverflow.Ellipsis)
                .Cropping(VerticalOverflowCropping.Top)
                .Start(ctx =>
                {
                    while (!executionTask.IsCompleted)
                    {
                        HandleRunKeyPress(cancellationTokenSource);
                        ctx.UpdateTarget(BuildRunLayout());
                        Thread.Sleep(100);
                    }

                    ctx.UpdateTarget(BuildRunLayout());
                });

            executionTask.GetAwaiter().GetResult();

            if (error is not null)
            {
                throw error;
            }

            return report ?? throw new OperationCanceledException("Run cancelled.");
        }

        public void WriteSummary(EvalRunReport report, RunComparisonSummary comparison, string reportPath, string markdownPath)
        {
            ShowBanner(hero: false, title: "Run Summary", subtitle: report.RunId);
            var scorecard = new Grid();
            scorecard.AddColumn();
            scorecard.AddColumn();
            scorecard.AddRow("[bold]Model[/]", Markup.Escape(report.Model));
            scorecard.AddRow("[bold]Scope[/]", report.IsFullSuite ? $"full suite ({report.SelectedTaskCount}/{report.SuiteTaskCount})" : $"partial run ({report.SelectedTaskCount}/{report.SuiteTaskCount})");
            scorecard.AddRow("[bold]Overall[/]", ScoreMarkup(report.NormalizedOverallScore));
            scorecard.AddRow("[bold]Grade[/]", GradeMarkup(report.Grade));
            scorecard.AddRow("[bold]Duration[/]", (report.FinishedAt - report.StartedAt).ToString(@"hh\:mm\:ss"));
            scorecard.AddRow("[bold]Rank[/]", $"#{comparison.Rank} of {comparison.TotalRuns}");
            scorecard.AddRow("[bold]JSON Report[/]", Markup.Escape(reportPath));
            scorecard.AddRow("[bold]Markdown Report[/]", Markup.Escape(markdownPath));

            var telemetry = new Grid();
            telemetry.AddColumn();
            telemetry.AddColumn();
            telemetry.AddRow("[bold]Task Pass Rate[/]", report.BinaryTasks == 0 ? "n/a" : $"{report.TaskPassRate:F1}% ({report.BinaryPasses}/{report.BinaryTasks})");
            telemetry.AddRow("[bold]Patch Score[/]", $"{report.PatchNormalizedScore:F1}%");
            telemetry.AddRow("[bold]Analysis Score[/]", $"{report.AnalysisNormalizedScore:F1}%");
            telemetry.AddRow("[bold]Vision Score[/]", report.VisionTasks == 0 ? "n/a" : $"{report.VisionNormalizedScore:F1}%");
            telemetry.AddRow("[bold]Avg Tokens/sec[/]", report.AverageTokensPerSecond > 0 ? $"{report.AverageTokensPerSecond:F2}" : "n/a");
            telemetry.AddRow("[bold]Peak Tokens/sec[/]", report.PeakTokensPerSecond > 0 ? $"{report.PeakTokensPerSecond:F2}" : "n/a");
            telemetry.AddRow("[bold]Score / sec[/]", report.ScorePerSecond > 0 ? $"{report.ScorePerSecond:F3}" : "n/a");
            telemetry.AddRow("[bold]Score / 1k tokens[/]", report.ScorePer1kTokens > 0 ? $"{report.ScorePer1kTokens:F3}" : "n/a");
            telemetry.AddRow("[bold]Total Tokens[/]", report.TotalTokens.ToString());

            var comparisonGrid = new Grid();
            comparisonGrid.AddColumn();
            comparisonGrid.AddColumn();
            comparisonGrid.AddRow("[bold]Best Previous[/]", FormatComparisonRun(comparison.BestPreviousRun));
            comparisonGrid.AddRow("[bold]Delta vs Best[/]", DeltaMarkup(comparison.DeltaFromBestPrevious));
            comparisonGrid.AddRow("[bold]Best Same Model[/]", FormatComparisonRun(comparison.BestPreviousSameModelRun));
            comparisonGrid.AddRow("[bold]Delta vs Same Model[/]", DeltaMarkup(comparison.DeltaFromBestPreviousSameModel));

            AnsiConsole.Write(new Columns(new IRenderable[]
            {
                new Panel(scorecard).Header("[bold]Scorecard[/]").Border(BoxBorder.Rounded).Expand(),
                new Panel(telemetry).Header("[bold]Telemetry[/]").Border(BoxBorder.Rounded).Expand(),
                new Panel(comparisonGrid).Header("[bold]Comparison[/]").Border(BoxBorder.Rounded).Expand()
            }));

            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn("[bold]Task[/]");
            table.AddColumn("[bold]Result[/]");
            table.AddColumn("[bold]Score[/]");
            table.AddColumn("[bold]Attempt[/]");
            table.AddColumn("[bold]Repairs[/]");
            table.AddColumn("[bold]T/s[/]");
            table.AddColumn("[bold]Duration[/]");
            table.AddColumn("[bold]Details[/]");

            foreach (var task in report.TaskResults.OrderBy(item => item.TaskId))
            {
                table.AddRow(
                    Markup.Escape(task.TaskId),
                    FormatTaskResult(task),
                    $"{task.Score:F1}/{task.Points:F1}",
                    task.AttemptNumber.ToString(),
                    task.RepairRoundsUsed.ToString(),
                    task.TokensPerSecond > 0 ? $"{task.TokensPerSecond:F2}" : "-",
                    task.CompletionSeconds > 0 ? $"{task.CompletionSeconds:F1}s" : "-",
                    Markup.Escape(task.ShortDetail));
            }

            AnsiConsole.Write(table);
        }

        public void WriteLeaderboard(LeaderboardView leaderboard)
        {
            var subtitle = leaderboard.ModelFilters.Count == 0
                ? GetLeaderboardSortLabel(leaderboard.Sort)
                : $"{GetLeaderboardSortLabel(leaderboard.Sort)} • {string.Join(", ", leaderboard.ModelFilters)}";
            ShowBanner(hero: false, title: "Leaderboard", subtitle: subtitle);
            var bestRun = SelectBestOverallRun(leaderboard.Runs);
            var bestVisionRun = SelectBestVisionRun(leaderboard.Runs);
            var fastestRun = leaderboard.Runs
                .Where(run => run.AverageTokensPerSecond.HasValue && run.AverageTokensPerSecond.Value > 0)
                .OrderByDescending(run => run.AverageTokensPerSecond)
                .FirstOrDefault();
            var mostEfficientRun = leaderboard.Runs
                .Where(run => run.ScorePer1kTokens.HasValue && run.ScorePer1kTokens.Value > 0)
                .OrderByDescending(run => run.ScorePer1kTokens)
                .FirstOrDefault();

            var summaryCards = new Columns(new IRenderable[]
            {
                BuildLeaderboardMetricCard("Sort", GetLeaderboardSortLabel(leaderboard.Sort), leaderboard.Runs.Count == 0 ? "No full-suite runs yet" : $"{leaderboard.Runs.Count} full-suite scored runs"),
                BuildLeaderboardMetricCard("Model Filter", leaderboard.ModelFilters.Count == 0 ? "All models" : string.Join(", ", leaderboard.ModelFilters), leaderboard.ModelFilters.Count == 0 ? "No filter applied" : $"{leaderboard.Models.Count} models matched"),
                BuildLeaderboardMetricCard("Best Overall", bestRun?.OverallScore is double best ? $"{best:F1}" : "-", bestRun is null ? "Waiting for full-suite reports" : $"{bestRun.Model} • {bestRun.RunId}"),
                BuildLeaderboardMetricCard("Best Vision", bestVisionRun?.VisionScore is double bestVision ? $"{bestVision:F1}" : "-", bestVisionRun is null ? "No vision data" : $"{bestVisionRun.Model} • {bestVisionRun.RunId}"),
                BuildLeaderboardMetricCard("Fastest", fastestRun?.AverageTokensPerSecond is double fastest ? $"{fastest:F2} t/s" : "-", fastestRun is null ? "No throughput data" : $"{fastestRun.Model} • {fastestRun.RunId}"),
                BuildLeaderboardMetricCard("Efficient", mostEfficientRun?.ScorePer1kTokens is double efficient ? $"{efficient:F3}" : "-", mostEfficientRun is null ? "No token data" : $"{mostEfficientRun.Model} • {mostEfficientRun.RunId}")
            })
            {
                Expand = true
            };

            var podiumRuns = leaderboard.Runs.Take(3).ToList();
            var podium = podiumRuns.Count == 0
                ? new Panel("[grey]No ranked runs yet.[/]").Header("[bold]Leaderboard Leaders[/]").Border(BoxBorder.Rounded).Expand()
                : new Panel(new Columns(podiumRuns.Select((run, index) => BuildRunPodiumCard(run, index + 1)).ToArray()) { Expand = true })
                    .Header("[bold]Leaderboard Leaders[/]")
                    .Border(BoxBorder.Rounded)
                    .Expand();

            var runsTable = new Table().Border(TableBorder.Rounded).Expand();
            runsTable.AddColumn("[bold]#[/]");
            runsTable.AddColumn("[bold]Run[/]");
            runsTable.AddColumn("[bold]Model[/]");
            runsTable.AddColumn("[bold]Overall[/]");
            runsTable.AddColumn("[bold]Patch / Analysis / Vision[/]");
            runsTable.AddColumn("[bold]Throughput[/]");
            runsTable.AddColumn("[bold]Efficiency[/]");
            runsTable.AddColumn("[bold]Grade[/]");
            runsTable.AddColumn("[bold]Updated[/]");

            foreach (var (run, index) in leaderboard.Runs.Take(15).Select((run, index) => (run, index)))
            {
                runsTable.AddRow(
                    LeaderboardRankMarkup(index + 1),
                    Markup.Escape(run.RunId),
                    Markup.Escape(run.Model),
                    ScoreChip(run.OverallScore),
                    $"{ScoreChip(run.PatchScore)} / {ScoreChip(run.AnalysisScore)} / {ScoreChip(run.VisionScore)}",
                    BuildRunThroughputCell(run),
                    BuildRunEfficiencyCell(run),
                    string.IsNullOrWhiteSpace(run.Grade) ? "-" : GradeMarkup(run.Grade),
                    run.LastWriteTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            }

            if (leaderboard.Runs.Count == 0)
            {
                runsTable.AddEmptyRow();
            }

            var modelsTable = new Table().Border(TableBorder.Rounded).Expand();
            modelsTable.AddColumn("[bold]Model[/]");
            modelsTable.AddColumn("[bold]Runs[/]");
            modelsTable.AddColumn("[bold]Best[/]");
            modelsTable.AddColumn("[bold]Average[/]");
            modelsTable.AddColumn("[bold]Vision[/]");
            modelsTable.AddColumn("[bold]Speed[/]");
            modelsTable.AddColumn("[bold]Last Run[/]");

            foreach (var model in leaderboard.Models.Take(10))
            {
                modelsTable.AddRow(
                    Markup.Escape(model.Model),
                    model.RunCount.ToString(),
                    $"{ScoreChip(model.BestOverallScore)} {GradeMarkup(model.BestGrade)}",
                    $"{ScoreChip(model.AverageOverallScore)}  [grey]patch {model.AveragePatchScore:F1} • analysis {model.AverageAnalysisScore:F1}[/]",
                    model.VisionRunCount > 0 ? $"[cadetblue]{model.AverageVisionScore:F1}[/]" : "[grey]n/a[/]",
                    model.AverageTokensPerSecond > 0 ? $"[cadetblue]{model.AverageTokensPerSecond:F2} t/s[/]  [grey]{model.AverageScorePerSecond:F3} score/s[/]" : "[grey]n/a[/]",
                    model.LastRunAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            }

            if (leaderboard.Models.Count == 0)
            {
                modelsTable.AddEmptyRow();
            }

            AnsiConsole.Write(new Rows(
                summaryCards,
                podium,
                new Panel(runsTable).Header("[bold]Top Runs[/]").Border(BoxBorder.Rounded).Expand(),
                new Panel(modelsTable).Header("[bold]Model Rollup[/]").Border(BoxBorder.Rounded).Expand()));
        }

        public LeaderboardAction ShowInteractiveLeaderboard(LeaderboardView leaderboard)
        {
            WriteLeaderboard(leaderboard);

            var filterText = leaderboard.ModelFilters.Count == 0 ? "All models" : string.Join(", ", leaderboard.ModelFilters);
            var filterPanel = new Panel(new Markup($"[bold]Filter[/]: {Markup.Escape(filterText)}  [grey]| edit filter, clear it, change sort, or go back[/]"))
                .Header("[bold]Leaderboard Controls[/]")
                .Border(BoxBorder.Rounded)
                .Expand();
            AnsiConsole.Write(filterPanel);

            return AnsiConsole.Prompt(
                new SelectionPrompt<LeaderboardAction>()
                    .Title("[bold]Leaderboard action[/]")
                    .AddChoices(
                        LeaderboardAction.EditFilter,
                        LeaderboardAction.ClearFilter,
                        LeaderboardAction.ChangeSort,
                        LeaderboardAction.Refresh,
                        LeaderboardAction.Back)
                    .UseConverter(action => action switch
                    {
                        LeaderboardAction.EditFilter => "Edit Filter",
                        LeaderboardAction.ClearFilter => "Clear Filter",
                        LeaderboardAction.ChangeSort => "Change Sort",
                        LeaderboardAction.Refresh => "Refresh",
                        LeaderboardAction.Back => "Back",
                        _ => action.ToString()
                    }));
        }

        public void WriteCleanupSummary(CleanupSummary summary, string? runId)
        {
            ShowBanner(hero: false, title: "Cleanup", subtitle: string.IsNullOrWhiteSpace(runId) ? "all runs" : runId);
            var rows = new Grid();
            rows.AddColumn();
            rows.AddColumn();
            rows.AddRow("[bold]Run Root[/]", Markup.Escape(summary.RunRoot));
            rows.AddRow("[bold]Target[/]", string.IsNullOrWhiteSpace(runId) ? "all runs" : Markup.Escape(runId));
            rows.AddRow("[bold]Removed Worktrees[/]", summary.RemovedWorktrees.ToString());
            rows.AddRow("[bold]Removed Run Dirs[/]", summary.RemovedRunDirectories.ToString());
            rows.AddRow("[bold]Failed Removals[/]", summary.FailedRemovals.ToString());
            AnsiConsole.Write(new Panel(rows).Header("[bold]Cleanup Result[/]").Border(BoxBorder.Rounded).Expand());

            if (summary.Failures.Count > 0)
            {
                AnsiConsole.Write(new Panel(new Rows(summary.Failures.Take(5).Select(path => new Markup($"[yellow]{Markup.Escape(path)}[/]")))).Header("[bold yellow]Locked Paths[/]").Border(BoxBorder.Rounded).Expand());
            }
        }

        public void WriteCancellation()
            => AnsiConsole.Write(new Panel("[yellow]Run cancelled. Created worktrees were cleaned up.[/]").Header("[bold yellow]Cancelled[/]").Border(BoxBorder.Rounded).BorderColor(Color.Yellow));

        public void WriteError(string message)
            => AnsiConsole.Write(new Panel(new Markup($"[red]{Markup.Escape(message)}[/]")).Header("[bold red]Fatal[/]").Border(BoxBorder.Rounded).BorderColor(Color.Red));

        public void WaitForContinue()
        {
            if (!CanUseInteractiveConsole)
            {
                return;
            }

            AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
            AnsiConsole.Console.Input.ReadKey(true);
        }

        private void ResetRunState()
        {
            lock (_lock)
            {
                _view = RunScreenView.Overview;
                _focusedPanel = RunPanelFocus.Queue;
                _queueScrollOffset = 0;
                _selectedTaskIndex = 0;
                _eventScrollOffset = 0;
                _promptScrollOffset = 0;
                _responseScrollOffset = 0;
                _validatorScrollOffset = 0;
                _promptExpanded = false;
                _responseExpanded = false;
                _verboseLog = false;
                _cancelRequested = false;
                _runtimeTracker.State.Tasks.Clear();
                _runtimeTracker.State.Events.Clear();
                _runtimeTracker.State.RunDetail = "preparing run";
                _runtimeTracker.State.RunStatus = "starting";
            }
        }

        private void UpdateProgress(RunEvent runEvent)
        {
            lock (_lock)
            {
                _runtimeTracker.Apply(runEvent);
                var taskCount = _runtimeTracker.State.Tasks.Count;
                var currentTask = _runtimeTracker.State.CurrentTask;
                if (currentTask is not null)
                {
                    var currentIndex = _runtimeTracker.State.Tasks
                        .OrderBy(task => task.QueueIndex)
                        .ToList()
                        .FindIndex(task => string.Equals(task.TaskId, currentTask.TaskId, StringComparison.OrdinalIgnoreCase));
                    if (currentIndex >= 0)
                    {
                        _selectedTaskIndex = currentIndex;
                    }
                }

                if (_selectedTaskIndex >= taskCount)
                {
                    _selectedTaskIndex = Math.Max(0, taskCount - 1);
                }

                var detailedQueuePageSize = GetQueuePageSize(true);
                var compactQueuePageSize = GetQueuePageSize(false);
                var maxQueueOffset = Math.Max(
                    0,
                    Math.Max(taskCount - detailedQueuePageSize, taskCount - compactQueuePageSize));
                _queueScrollOffset = Math.Clamp(_queueScrollOffset, 0, maxQueueOffset);
            }
        }

        private void HandleRunKeyPress(CancellationTokenSource cancellationTokenSource)
        {
            if (!AnsiConsole.Console.Input.IsKeyAvailable())
            {
                return;
            }

            var key = AnsiConsole.Console.Input.ReadKey(true);
            if (!key.HasValue)
            {
                return;
            }

            lock (_lock)
            {
                switch (key.Value.Key)
                {
                    case ConsoleKey.D1:
                    case ConsoleKey.NumPad1:
                        _view = RunScreenView.Overview;
                        ResetFocusedPanelForView();
                        break;
                    case ConsoleKey.D2:
                    case ConsoleKey.NumPad2:
                        _view = RunScreenView.Queue;
                        ResetFocusedPanelForView();
                        break;
                    case ConsoleKey.D3:
                    case ConsoleKey.NumPad3:
                        _view = RunScreenView.ModelIo;
                        ResetFocusedPanelForView();
                        break;
                    case ConsoleKey.D4:
                    case ConsoleKey.NumPad4:
                        _view = RunScreenView.Validators;
                        ResetFocusedPanelForView();
                        break;
                    case ConsoleKey.D5:
                    case ConsoleKey.NumPad5:
                        _view = RunScreenView.TaskDetail;
                        ResetFocusedPanelForView();
                        break;
                    case ConsoleKey.Tab:
                        _view = (RunScreenView)(((int)_view + 1) % Enum.GetValues<RunScreenView>().Length);
                        ResetFocusedPanelForView();
                        break;
                    case ConsoleKey.LeftArrow:
                        MoveFocusedPanel(-1);
                        break;
                    case ConsoleKey.RightArrow:
                        MoveFocusedPanel(1);
                        break;
                    case ConsoleKey.P:
                        _promptExpanded = !_promptExpanded;
                        if (_promptExpanded)
                        {
                            _responseExpanded = false;
                        }
                        _focusedPanel = RunPanelFocus.Prompt;
                        break;
                    case ConsoleKey.R:
                        _responseExpanded = !_responseExpanded;
                        if (_responseExpanded)
                        {
                            _promptExpanded = false;
                        }
                        _focusedPanel = RunPanelFocus.Response;
                        break;
                    case ConsoleKey.L:
                        _verboseLog = !_verboseLog;
                        break;
                    case ConsoleKey.UpArrow:
                        ScrollFocusedPanel(-1);
                        break;
                    case ConsoleKey.DownArrow:
                        ScrollFocusedPanel(1);
                        break;
                    case ConsoleKey.PageUp:
                        ScrollFocusedPanel(-6);
                        break;
                    case ConsoleKey.PageDown:
                        ScrollFocusedPanel(6);
                        break;
                    case ConsoleKey.Home:
                        JumpFocusedPanel(false);
                        break;
                    case ConsoleKey.End:
                        JumpFocusedPanel(true);
                        break;
                    case ConsoleKey.X:
                    case ConsoleKey.Escape:
                        if (!_cancelRequested)
                        {
                            _cancelRequested = true;
                            _runtimeTracker.State.RunStatus = "cancelling";
                            _runtimeTracker.State.RunDetail = "stop requested, waiting for current step to finish";
                            cancellationTokenSource.Cancel();
                        }

                        break;
                }
            }
        }

        private void ResetFocusedPanelForView()
            => _focusedPanel = GetFocusablePanelsForView().FirstOrDefault();

        private void MoveFocusedPanel(int delta)
        {
            var focusable = GetFocusablePanelsForView();
            if (focusable.Count == 0)
            {
                return;
            }

            var currentIndex = focusable.IndexOf(_focusedPanel);
            if (currentIndex < 0)
            {
                _focusedPanel = focusable[0];
                return;
            }

            var nextIndex = (currentIndex + delta + focusable.Count) % focusable.Count;
            _focusedPanel = focusable[nextIndex];
        }

        private void ScrollFocusedPanel(int delta)
        {
            switch (_focusedPanel)
            {
                case RunPanelFocus.Queue:
                    _queueScrollOffset = Math.Max(0, _queueScrollOffset + delta);
                    break;
                case RunPanelFocus.Prompt:
                    _promptScrollOffset = Math.Max(0, _promptScrollOffset + delta);
                    break;
                case RunPanelFocus.Response:
                    _responseScrollOffset = Math.Max(0, _responseScrollOffset + delta);
                    break;
                case RunPanelFocus.Validator:
                    _validatorScrollOffset = Math.Max(0, _validatorScrollOffset + delta);
                    break;
                case RunPanelFocus.Timeline:
                    _eventScrollOffset = Math.Max(0, _eventScrollOffset + delta);
                    break;
            }
        }

        private void JumpFocusedPanel(bool toEnd)
        {
            switch (_focusedPanel)
            {
                case RunPanelFocus.Queue:
                    _queueScrollOffset = toEnd ? int.MaxValue : 0;
                    break;
                case RunPanelFocus.Prompt:
                    _promptScrollOffset = toEnd ? int.MaxValue : 0;
                    break;
                case RunPanelFocus.Response:
                    _responseScrollOffset = toEnd ? int.MaxValue : 0;
                    break;
                case RunPanelFocus.Validator:
                    _validatorScrollOffset = toEnd ? int.MaxValue : 0;
                    break;
                case RunPanelFocus.Timeline:
                    _eventScrollOffset = toEnd ? int.MaxValue : 0;
                    break;
            }
        }

        private List<RunPanelFocus> GetFocusablePanelsForView()
            => _view switch
            {
                RunScreenView.Queue => new List<RunPanelFocus> { RunPanelFocus.Queue, RunPanelFocus.Validator, RunPanelFocus.Timeline },
                RunScreenView.ModelIo => new List<RunPanelFocus> { RunPanelFocus.Prompt, RunPanelFocus.Response, RunPanelFocus.Timeline },
                RunScreenView.Validators => new List<RunPanelFocus> { RunPanelFocus.Validator, RunPanelFocus.Queue, RunPanelFocus.Timeline },
                RunScreenView.TaskDetail => new List<RunPanelFocus> { RunPanelFocus.Prompt, RunPanelFocus.Response, RunPanelFocus.Validator, RunPanelFocus.Timeline },
                _ => new List<RunPanelFocus> { RunPanelFocus.Queue, RunPanelFocus.Prompt, RunPanelFocus.Response, RunPanelFocus.Validator, RunPanelFocus.Timeline }
            };

        private IRenderable BuildRunLayout()
        {
            lock (_lock)
            {
                var state = _runtimeTracker.State;
                var root = new Layout("root");
                root.SplitRows(
                    new Layout("header").Size(7).Update(BuildRunHeaderPanel(state)),
                    new Layout("body").SplitColumns(new Layout("left").Ratio(2).Update(BuildPrimaryPanel(state)), new Layout("right").Ratio(2).Update(BuildSecondaryPanel(state))),
                    new Layout("footer").Size(12).Update(BuildTimelinePanel(state)));
                return root;
            }
        }

        private Panel BuildRunHeaderPanel(RunRuntimeState state)
        {
            var current = state.CurrentTask;
            var nextTasks = state.PendingQueue.Take(3).Select(task => task.TaskId).ToList();
            var grid = new Grid();
            grid.AddColumn();
            grid.AddColumn();
            grid.AddColumn();
            grid.AddColumn();
            grid.AddRow("[bold]Model[/]", Markup.Escape(state.Model), "[bold]Run[/]", Markup.Escape(state.RunId));
            grid.AddRow("[bold]Status[/]", RunStatusMarkup(state.RunStatus), "[bold]Elapsed[/]", FormatElapsed(state));
            grid.AddRow("[bold]Progress[/]", $"{state.CompletedTasks}/{Math.Max(1, state.TotalTasks)} complete", "[bold]Pending[/]", $"{state.PendingTasks} queued");
            grid.AddRow("[bold]Current[/]", current is null ? "[grey]none[/]" : Markup.Escape($"{current.TaskId} [{current.Stage}]"), "[bold]Next[/]", nextTasks.Count == 0 ? "[grey]done[/]" : Markup.Escape(string.Join(", ", nextTasks)));
            grid.AddRow("[bold]ETA[/]", state.EstimatedSecondsRemaining > 0 ? $"{state.EstimatedSecondsRemaining:F0}s" : "n/a", "[bold]Hotkeys[/]", "[grey]1-5 views  Tab cycle  ←/→ focus  ↑/↓ scroll  PgUp/PgDn jump  Home/End jump  X cancel[/]");
            return new Panel(grid).Header($"[bold]Live Run | {GetViewLabel(_view)} | Focus: {GetPanelLabel(_focusedPanel)}[/]").Border(BoxBorder.Rounded).Expand();
        }

        private IRenderable BuildPrimaryPanel(RunRuntimeState state)
            => _view switch
            {
                RunScreenView.Queue => BuildQueuePanel(state, true),
                RunScreenView.ModelIo => BuildIoPanel(state),
                RunScreenView.Validators => BuildValidatorPanel(state),
                RunScreenView.TaskDetail => BuildTaskDetailPanel(state),
                _ => new Rows(BuildQueuePanel(state, false), BuildTaskDetailPanel(state))
            };

        private IRenderable BuildSecondaryPanel(RunRuntimeState state)
            => _view switch
            {
                RunScreenView.Queue => new Rows(BuildTaskDetailPanel(state), BuildValidatorPanel(state)),
                RunScreenView.ModelIo => new Rows(BuildTaskDetailPanel(state), BuildTimelineSummaryPanel(state)),
                RunScreenView.Validators => new Rows(BuildQueuePanel(state, false), BuildTimelineSummaryPanel(state)),
                RunScreenView.TaskDetail => new Rows(BuildIoPanel(state), BuildValidatorPanel(state)),
                _ => new Rows(BuildIoPanel(state), BuildValidatorPanel(state))
            };

        private Panel BuildQueuePanel(RunRuntimeState state, bool detailed)
        {
            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn("[bold]#[/]");
            table.AddColumn("[bold]Task[/]");
            table.AddColumn("[bold]Status[/]");
            table.AddColumn("[bold]Attempt[/]");
            if (detailed)
            {
                table.AddColumn("[bold]Kind[/]");
                table.AddColumn("[bold]Detail[/]");
            }

            var orderedTasks = state.Tasks.OrderBy(item => item.QueueIndex).ToList();
            var pageSize = GetQueuePageSize(detailed);
            _queueScrollOffset = Math.Clamp(_queueScrollOffset, 0, Math.Max(0, orderedTasks.Count - pageSize));
            var startIndex = _queueScrollOffset;

            foreach (var task in orderedTasks.Skip(startIndex).Take(pageSize))
            {
                var row = new List<string> { task.QueueIndex.ToString(), task.QueueIndex == _selectedTaskIndex + 1 ? $"[bold cadetblue]{Markup.Escape(task.TaskId)}[/]" : Markup.Escape(task.TaskId), TaskStatusMarkup(task.Status), task.Attempt == 0 ? "-" : task.Attempt.ToString() };
                if (detailed)
                {
                    row.Add(Markup.Escape(task.Kind));
                    row.Add(Markup.Escape(task.Detail));
                }

                table.AddRow(row.ToArray());
            }

            if (state.Tasks.Count == 0)
            {
                table.AddEmptyRow();
            }

            return new Panel(table).Header(BuildPanelHeader(detailed ? "Queue Board" : "Queue", RunPanelFocus.Queue, $"{Math.Min(orderedTasks.Count, startIndex + 1)}-{Math.Min(orderedTasks.Count, startIndex + pageSize)} of {orderedTasks.Count}")).Border(BoxBorder.Rounded).Expand();
        }

        private Panel BuildIoPanel(RunRuntimeState state)
        {
            var task = GetSelectedTask(state);
            var prompt = task is null
                ? "No prompt yet."
                : ReadArtifactText(task.PromptArtifactPath, task.PromptPreview, "Prompt preview unavailable.");
            var response = task is null
                ? "No response yet."
                : ReadArtifactText(task.ResponseArtifactPath, task.ResponsePreview, "Response preview unavailable.");
            var promptPageSize = GetIoPanelPageSize(_promptExpanded);
            var responsePageSize = GetIoPanelPageSize(_responseExpanded);
            IRenderable content = _promptExpanded
                ? BuildPromptPanel(prompt, promptPageSize)
                : _responseExpanded
                    ? BuildScrollableTextPanel("Response Preview", response, RunPanelFocus.Response, ref _responseScrollOffset, responsePageSize, null)
                    : new Rows(
                        BuildPromptPanel(prompt, promptPageSize),
                        BuildScrollableTextPanel("Response Preview", response, RunPanelFocus.Response, ref _responseScrollOffset, responsePageSize, 1200));
            return new Panel(content).Header("[bold]Model I/O[/]").Border(BoxBorder.Rounded).Expand();
        }

        private Panel BuildValidatorPanel(RunRuntimeState state)
        {
            var task = GetSelectedTask(state);
            if (task?.LastValidator is not null)
            {
                var grid = new Grid();
                grid.AddColumn();
                grid.AddColumn();
                grid.AddRow("[bold]Validator[/]", Markup.Escape(string.IsNullOrWhiteSpace(task.LastValidator.DisplayName) ? "Validator" : task.LastValidator.DisplayName));
                grid.AddRow("[bold]Family[/]", Markup.Escape(string.IsNullOrWhiteSpace(task.LastValidator.Family) ? "generic" : task.LastValidator.Family));
                grid.AddRow("[bold]Command[/]", Markup.Escape(task.LastValidator.Command));
                grid.AddRow("[bold]State[/]", task.LastValidator.IsRunning ? "[cadetblue]running[/]" : task.LastValidator.Passed ? "[green]passed[/]" : "[red]failed[/]");
                grid.AddRow("[bold]Phase[/]", Markup.Escape(string.IsNullOrWhiteSpace(task.LastValidator.Phase) ? "run" : task.LastValidator.Phase));
                grid.AddRow("[bold]Progress[/]", Markup.Escape(string.IsNullOrWhiteSpace(task.LastValidator.ProgressDetail) ? task.Detail : task.LastValidator.ProgressDetail));
                grid.AddRow("[bold]Subcommand[/]", Markup.Escape(string.IsNullOrWhiteSpace(task.LastValidator.Subcommand) ? "(none)" : task.LastValidator.Subcommand));
                grid.AddRow("[bold]Duration[/]", $"{task.LastValidator.DurationSeconds:F1}s");
                grid.AddRow("[bold]Silent[/]", $"{task.LastValidator.SilentSeconds:F0}s");
                grid.AddRow("[bold]Working Dir[/]", Markup.Escape(task.LastValidator.WorkingDirectory));
                grid.AddRow("[bold]Timeout[/]", task.LastValidator.TimeoutSeconds > 0 ? $"{task.LastValidator.TimeoutSeconds}s" : "-");
                grid.AddRow("[bold]Expected[/]", Markup.Escape(string.IsNullOrWhiteSpace(task.LastValidator.ExpectedPhases) ? "starting -> run -> completed" : task.LastValidator.ExpectedPhases));
                grid.AddRow("[bold]Exit Code[/]", task.LastValidator.IsRunning ? "[grey]pending[/]" : task.LastValidator.ExitCode.ToString());
                grid.AddRow("[bold]Log[/]", Markup.Escape(task.LastValidator.LogPath));

                var outputPanel = BuildScrollableTextPanel("Live Output", task.LastValidator.OutputPreview, RunPanelFocus.Validator, ref _validatorScrollOffset, 12, null);
                return new Panel(new Rows(new Panel(grid).Header("[bold]Validator Status[/]").Border(BoxBorder.Rounded).Expand(), outputPanel))
                    .Header(BuildPanelHeader("Validator Trace", RunPanelFocus.Validator))
                    .Border(BoxBorder.Rounded)
                    .Expand();
            }

            return new Panel("[grey]No validator activity yet.[/]").Header(BuildPanelHeader("Validator Trace", RunPanelFocus.Validator)).Border(BoxBorder.Rounded).Expand();
        }

        private Panel BuildTaskDetailPanel(RunRuntimeState state)
        {
            var task = GetSelectedTask(state);
            var grid = new Grid();
            grid.AddColumn();
            grid.AddColumn();

            if (task is null)
            {
                grid.AddRow("[grey]No task selected.[/]", string.Empty);
                return new Panel(grid).Header("[bold]Task Detail[/]").Border(BoxBorder.Rounded).Expand();
            }

            grid.AddRow("[bold]Task[/]", Markup.Escape($"{task.TaskId} - {task.Title}"));
            grid.AddRow("[bold]Status[/]", TaskStatusMarkup(task.Status));
            grid.AddRow("[bold]Kind[/]", Markup.Escape($"{task.Kind} / {task.Category}"));
            grid.AddRow("[bold]Attempt[/]", task.Attempt == 0 ? "-" : task.Attempt.ToString());
            grid.AddRow("[bold]Repair[/]", task.RepairRound.ToString());
            grid.AddRow("[bold]Score[/]", task.Score.HasValue ? $"{task.Score:F1}/{task.Points:F1}" : "-");
            grid.AddRow("[bold]Last Detail[/]", Markup.Escape(task.Detail));
            if (task.LastRequest is not null)
            {
                grid.AddRow("[bold]Latency[/]", $"{task.LastRequest.LatencySeconds:F1}s");
                grid.AddRow("[bold]Tokens[/]", $"{task.LastRequest.PromptTokens}/{task.LastRequest.CompletionTokens}/{task.LastRequest.TotalTokens}");
                grid.AddRow("[bold]Tokens/sec[/]", task.LastRequest.TokensPerSecond > 0 ? $"{task.LastRequest.TokensPerSecond:F2}" : "n/a");
            }

            return new Panel(grid).Header("[bold]Task Detail[/]").Border(BoxBorder.Rounded).Expand();
        }

        private Panel BuildTimelineSummaryPanel(RunRuntimeState state)
        {
            var grid = new Grid();
            grid.AddColumn();
            grid.AddColumn();
            grid.AddRow("[bold]Requests[/]", state.RequestCount.ToString());
            grid.AddRow("[bold]Avg Latency[/]", state.AverageRequestLatencySeconds > 0 ? $"{state.AverageRequestLatencySeconds:F2}s" : "n/a");
            grid.AddRow("[bold]Avg Tokens/sec[/]", state.AverageTokensPerSecond > 0 ? $"{state.AverageTokensPerSecond:F2}" : "n/a");
            grid.AddRow("[bold]Peak Tokens/sec[/]", state.PeakTokensPerSecond > 0 ? $"{state.PeakTokensPerSecond:F2}" : "n/a");
            grid.AddRow("[bold]Token Totals[/]", $"{state.TotalPromptTokens}/{state.TotalCompletionTokens}/{state.TotalTokens}");
            return new Panel(grid).Header("[bold]Run Telemetry[/]").Border(BoxBorder.Rounded).Expand();
        }

        private Panel BuildTimelinePanel(RunRuntimeState state)
        {
            var rows = state.Events.Select((runEvent, index) => new { runEvent, index }).ToList();
            var pageSize = _verboseLog ? 10 : 6;
            var skip = Math.Max(0, rows.Count - pageSize - _eventScrollOffset);
            var selectedRows = rows.Skip(skip).Take(pageSize).Select(item =>
            {
                var timestamp = item.runEvent.Timestamp.ToString("HH:mm:ss");
                var label = item.runEvent.TaskId is null ? item.runEvent.EventType.ToString() : $"{item.runEvent.TaskId} {item.runEvent.Stage}";
                return new Markup($"[grey]{timestamp}[/] [cadetblue]{Markup.Escape(label)}[/] {Markup.Escape(item.runEvent.Detail)}");
            }).ToArray();

            var content = selectedRows.Length == 0 ? new Rows(new Markup("[grey]No events yet.[/]")) : new Rows(selectedRows);
            return new Panel(content).Header(BuildPanelHeader(_verboseLog ? "Event Timeline (verbose)" : "Event Timeline", RunPanelFocus.Timeline)).Border(BoxBorder.Rounded).Expand();
        }

        private Panel BuildHomeLayout(CliOptions options, TaskSuiteDefinition suite, IReadOnlyList<SavedRunSummary> recentRuns)
        {
            var defaults = new Grid();
            defaults.AddColumn();
            defaults.AddColumn();
            defaults.AddRow("[bold]Model[/]", Markup.Escape(string.IsNullOrWhiteSpace(options.Model) ? "(not set)" : options.Model));
            defaults.AddRow("[bold]Endpoint[/]", Markup.Escape(options.Endpoint));
            defaults.AddRow("[bold]Attempts[/]", options.Attempts.ToString());
            defaults.AddRow("[bold]Repair Rounds[/]", options.MaxRepairRounds.ToString());
            defaults.AddRow("[bold]Temperature[/]", options.Temperature.ToString("0.##"));
            defaults.AddRow("[bold]Max Tokens[/]", options.MaxTokens.ToString());
            defaults.AddRow("[bold]Timeout[/]", $"{options.RequestTimeoutMinutes} min");

            var suiteGrid = new Grid();
            suiteGrid.AddColumn();
            suiteGrid.AddColumn();
            var upcomingTasks = suite.Tasks
                .Where(task => options.TaskIds.Count == 0
                    ? task.IsIncludedInDefaultRun()
                    : options.TaskIds.Contains(task.Id, StringComparer.OrdinalIgnoreCase))
                .ToList();
            suiteGrid.AddRow("[bold]Suite[/]", Markup.Escape(suite.Name));
            suiteGrid.AddRow("[bold]Tasks[/]", suite.Tasks.Count.ToString());
            suiteGrid.AddRow("[bold]Analysis[/]", suite.Tasks.Count(task => task.Kind == "analysis").ToString());
            suiteGrid.AddRow("[bold]Patch[/]", suite.Tasks.Count(task => task.Kind == "patch").ToString());
            suiteGrid.AddRow("[bold]Vision[/]", suite.Tasks.Count(task => task.Kind == "vision-extraction").ToString());
            suiteGrid.AddRow("[bold]Selected[/]", options.TaskIds.Count == 0 ? "default task set" : $"{options.TaskIds.Count} filtered");
            suiteGrid.AddRow("[bold]Upcoming[/]", Markup.Escape(string.Join(", ", upcomingTasks.Take(3).Select(task => task.Id))));

            var recentTable = new Table().Border(TableBorder.Rounded).Expand();
            recentTable.AddColumn("[bold]Run Id[/]");
            recentTable.AddColumn("[bold]Model[/]");
            recentTable.AddColumn("[bold]Score[/]");
            recentTable.AddColumn("[bold]Grade[/]");
            recentTable.AddColumn("[bold]Duration[/]");
            recentTable.AddColumn("[bold]T/s[/]");

            foreach (var run in recentRuns.Take(5))
            {
                recentTable.AddRow(Markup.Escape(run.RunId), Markup.Escape(string.IsNullOrWhiteSpace(run.Model) ? "-" : run.Model), run.OverallScore.HasValue ? $"{run.OverallScore:F1}" : "-", string.IsNullOrWhiteSpace(run.Grade) ? "-" : GradeMarkup(run.Grade), run.ElapsedSeconds.HasValue ? $"{run.ElapsedSeconds:F1}s" : "-", run.AverageTokensPerSecond.HasValue ? $"{run.AverageTokensPerSecond:F2}" : "-");
            }

            if (recentRuns.Count == 0)
            {
                recentTable.AddEmptyRow();
            }

            return new Panel(new Rows(new Columns(new IRenderable[] { new Panel(defaults).Header("[bold]Current Defaults[/]").Border(BoxBorder.Rounded).Expand(), new Panel(suiteGrid).Header("[bold]Suite Snapshot[/]").Border(BoxBorder.Rounded).Expand() }), new Panel(recentTable).Header("[bold]Recent Runs[/]").Border(BoxBorder.Rounded).Expand())) { Expand = true };
        }

        private TaskRuntimeState? GetSelectedTask(RunRuntimeState state)
            => state.Tasks.OrderBy(task => task.QueueIndex).Skip(_selectedTaskIndex).FirstOrDefault();

        private Panel BuildPromptPanel(string content, int pageSize)
        {
            var highlightedLines = BuildPromptHighlightLines(content);
            return BuildMarkupLinesPanel("Prompt Preview", highlightedLines, RunPanelFocus.Prompt, ref _promptScrollOffset, pageSize);
        }

        private static int GetQueuePageSize(bool detailed)
        {
            if (!CanUseInteractiveConsole)
            {
                return detailed ? 16 : 10;
            }

            var windowHeight = Console.WindowHeight;
            if (windowHeight <= 0)
            {
                return detailed ? 16 : 10;
            }

            var reservedLines = detailed ? 20 : 28;
            var minimumRows = detailed ? 8 : 6;
            return Math.Max(minimumRows, windowHeight - reservedLines);
        }

        private static int GetIoPanelPageSize(bool singlePane)
        {
            if (!CanUseInteractiveConsole)
            {
                return singlePane ? 24 : 12;
            }

            var windowHeight = Console.WindowHeight;
            if (windowHeight <= 0)
            {
                return singlePane ? 24 : 12;
            }

            var reservedLines = singlePane ? 18 : 24;
            var availableLines = Math.Max(singlePane ? 12 : 8, windowHeight - reservedLines);
            return singlePane ? availableLines : Math.Max(8, availableLines / 2);
        }

        private Panel BuildScrollableTextPanel(string title, string content, RunPanelFocus focus, ref int offset, int pageSize, int? maxCharacters)
        {
            var normalized = string.IsNullOrWhiteSpace(content) ? "No content available." : content.Replace("\r\n", "\n", StringComparison.Ordinal);
            if (maxCharacters.HasValue && normalized.Length > maxCharacters.Value)
            {
                normalized = normalized[..maxCharacters.Value];
            }

            var lines = normalized.Split('\n');
            offset = Math.Clamp(offset, 0, Math.Max(0, lines.Length - pageSize));
            var visible = lines.Skip(offset).Take(pageSize).Select(line => new Markup($"[grey]{Markup.Escape(line)}[/]")).ToArray();
            var footer = $"lines {Math.Min(lines.Length, offset + 1)}-{Math.Min(lines.Length, offset + pageSize)} of {lines.Length}";
            var body = visible.Length == 0 ? new Rows(new Markup("[grey]No content available.[/]")) : new Rows(visible);
            return new Panel(body).Header(BuildPanelHeader(title, focus, footer)).Border(BoxBorder.Rounded).Expand();
        }

        private Panel BuildMarkupLinesPanel(string title, IReadOnlyList<string> lines, RunPanelFocus focus, ref int offset, int pageSize)
        {
            offset = Math.Clamp(offset, 0, Math.Max(0, lines.Count - pageSize));
            var visible = lines.Skip(offset).Take(pageSize).Select(line => new Markup(line)).ToArray();
            var footer = $"lines {Math.Min(lines.Count, offset + 1)}-{Math.Min(lines.Count, offset + pageSize)} of {lines.Count}";
            var body = visible.Length == 0 ? new Rows(new Markup("[grey]No content available.[/]")) : new Rows(visible);
            return new Panel(body).Header(BuildPanelHeader(title, focus, footer)).Border(BoxBorder.Rounded).Expand();
        }

        private static IReadOnlyList<string> BuildPromptHighlightLines(string content)
        {
            var normalized = string.IsNullOrWhiteSpace(content) ? "No prompt available." : content.Replace("\r\n", "\n", StringComparison.Ordinal);
            var lines = normalized.Split('\n');
            var rendered = new List<string>(lines.Length);
            var inFence = false;
            var currentLexer = "text";

            foreach (var rawLine in lines)
            {
                var line = rawLine ?? string.Empty;
                if (line.StartsWith("FILE: ", StringComparison.Ordinal))
                {
                    currentLexer = InferPromptLexer(line[6..].Trim());
                    rendered.Add($"[bold cadetblue]FILE:[/] [cadetblue]{Markup.Escape(line[6..].Trim())}[/]");
                    continue;
                }

                if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    inFence = !inFence;
                    rendered.Add($"[grey]{Markup.Escape(line)}[/]");
                    continue;
                }

                rendered.Add(inFence ? HighlightCodeLine(line, currentLexer) : $"[silver]{Markup.Escape(line)}[/]");
            }

            return rendered;
        }

        private static string HighlightCodeLine(string line, string lexer)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return string.Empty;
            }

            var escaped = Markup.Escape(line);
            var keywords = lexer switch
            {
                "csharp" => new[] { "using", "namespace", "internal", "sealed", "class", "public", "private", "protected", "static", "void", "return", "if", "else", "switch", "case", "new", "var", "string", "int", "bool", "double", "null", "true", "false" },
                "typescript" => new[] { "import", "export", "from", "const", "let", "function", "return", "if", "else", "class", "async", "await", "new", "true", "false", "null", "undefined" },
                "json" => new[] { "true", "false", "null" },
                "powershell" => new[] { "param", "function", "if", "else", "switch", "return", "foreach", "throw", "Write-Output" },
                _ => Array.Empty<string>()
            };

            foreach (var keyword in keywords.OrderByDescending(item => item.Length))
            {
                escaped = escaped.Replace($" {keyword} ", $" [deepskyblue1]{keyword}[/] ", StringComparison.Ordinal);
                if (escaped.StartsWith($"{keyword} ", StringComparison.Ordinal))
                {
                    escaped = $"[deepskyblue1]{keyword}[/] " + escaped[(keyword.Length + 1)..];
                }
            }

            return lexer == "json" ? $"[palegreen3]{escaped}[/]" : $"[grey]{escaped}[/]";
        }

        private static string InferPromptLexer(string filePath)
            => Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".cs" => "csharp",
                ".ts" => "typescript",
                ".tsx" => "typescript",
                ".js" => "typescript",
                ".mjs" => "typescript",
                ".json" => "json",
                ".ps1" => "powershell",
                ".md" => "markdown",
                _ => "text"
            };

        private static string ReadArtifactText(string? path, string fallback, string emptyMessage)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            return string.IsNullOrWhiteSpace(fallback) ? emptyMessage : fallback;
        }

        private string BuildPanelHeader(string title, RunPanelFocus focus, string? detail = null)
        {
            var prefix = _focusedPanel == focus ? "[bold cadetblue]>[/] " : string.Empty;
            var suffix = string.IsNullOrWhiteSpace(detail) ? string.Empty : $" [grey]{Markup.Escape(detail)}[/]";
            return $"{prefix}[bold]{Markup.Escape(title)}[/]{suffix}";
        }

        private static string GetPanelLabel(RunPanelFocus focus)
            => focus switch
            {
                RunPanelFocus.Queue => "Queue",
                RunPanelFocus.Prompt => "Prompt",
                RunPanelFocus.Response => "Response",
                RunPanelFocus.Validator => "Validator",
                RunPanelFocus.Timeline => "Timeline",
                _ => focus.ToString()
            };

        private void PromptTaskSelection(CliOptions options, TaskSuiteDefinition suite)
        {
            var taskPrompt = new MultiSelectionPrompt<string>()
                .Title("[bold]Tasks[/] ([grey]select none for default task set[/])")
                .NotRequired()
                .InstructionsText("[grey](Press [blue]<space>[/] to toggle a task, [green]<enter>[/] to accept)[/]")
                .AddChoices(suite.Tasks.Select(FormatTaskChoice));

            foreach (var selected in options.TaskIds)
            {
                var match = suite.Tasks.FirstOrDefault(task => string.Equals(task.Id, selected, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    taskPrompt.Select(FormatTaskChoice(match));
                }
            }

            options.TaskIds.Clear();
            options.TaskIds.AddRange(AnsiConsole.Prompt(taskPrompt).Select(choice => choice.Split("  ", 2)[0]));
        }

        private static void HydrateResolvedRunPaths(CliOptions options, CliOptions defaults)
        {
            options.RepoRoot ??= defaults.ResolveRepoRoot();
            var projectRoot = defaults.ResolveProjectRoot(options.RepoRoot);
            options.SuitePath ??= defaults.ResolveSuitePath(projectRoot);
            options.RunRoot ??= defaults.ResolveRunRoot(projectRoot);
        }

        private static Panel BuildRunConfigurationPanel(CliOptions options, TaskSuiteDefinition suite)
        {
            var config = new Grid();
            config.AddColumn();
            config.AddColumn();
            config.AddRow("[bold]Model[/]", Markup.Escape(options.Model));
            config.AddRow("[bold]Endpoint[/]", Markup.Escape(options.Endpoint));
            config.AddRow("[bold]API key[/]", string.IsNullOrWhiteSpace(options.ApiKey) ? "[grey](empty)[/]" : "[green](set)[/]");
            config.AddRow("[bold]Attempts[/]", options.Attempts.ToString());
            config.AddRow("[bold]Max repair rounds[/]", options.MaxRepairRounds.ToString());
            config.AddRow("[bold]Max tokens[/]", options.MaxTokens.ToString());
            config.AddRow("[bold]Request timeout[/]", $"{options.RequestTimeoutMinutes} min");
            config.AddRow("[bold]Temperature[/]", options.Temperature.ToString("0.##"));
            config.AddRow("[bold]Vision image root[/]", string.IsNullOrWhiteSpace(options.VisionImageRoot) ? "[grey](dataset default)[/]" : Markup.Escape(options.VisionImageRoot));
            config.AddRow("[bold]Keep successful worktrees[/]", options.CleanupWorktrees ? "No" : "Yes");
            config.AddRow("[bold]Repo root[/]", Markup.Escape(options.RepoRoot ?? string.Empty));
            config.AddRow("[bold]Suite path[/]", Markup.Escape(options.SuitePath ?? string.Empty));
            config.AddRow("[bold]Run root[/]", Markup.Escape(options.RunRoot ?? string.Empty));

            var selectedTasks = suite.Tasks
                .Where(task => options.TaskIds.Count == 0 || options.TaskIds.Contains(task.Id, StringComparer.OrdinalIgnoreCase))
                .ToList();

            var taskSummary = new Grid();
            taskSummary.AddColumn();
            taskSummary.AddColumn();
            taskSummary.AddRow("[bold]Selected[/]", options.TaskIds.Count == 0 ? "Default task set" : $"{options.TaskIds.Count} tasks");
            taskSummary.AddRow("[bold]Next up[/]", Markup.Escape(string.Join(", ", selectedTasks.Take(5).Select(task => task.Id))));
            taskSummary.AddRow("[bold]Patch[/]", selectedTasks.Count(task => string.Equals(task.Kind, "patch", StringComparison.OrdinalIgnoreCase)).ToString());
            taskSummary.AddRow("[bold]Analysis[/]", selectedTasks.Count(task => string.Equals(task.Kind, "analysis", StringComparison.OrdinalIgnoreCase)).ToString());
            taskSummary.AddRow("[bold]Vision[/]", selectedTasks.Count(task => string.Equals(task.Kind, "vision-extraction", StringComparison.OrdinalIgnoreCase)).ToString());

            return new Panel(new Columns(new IRenderable[]
            {
                new Panel(config).Header("[bold]Current Defaults[/]").Border(BoxBorder.Rounded).Expand(),
                new Panel(taskSummary).Header("[bold]Task Scope[/]").Border(BoxBorder.Rounded).Expand()
            }))
            {
                Expand = true
            };
        }

        private static string PromptApiKey(string? currentValue)
            => AnsiConsole.Prompt(
                new TextPrompt<string>($"[bold]API key[/] ([grey]blank keeps {(string.IsNullOrWhiteSpace(currentValue) ? "empty" : "current")}[/])")
                    .AllowEmpty())
                is var apiKey && string.IsNullOrWhiteSpace(apiKey)
                    ? currentValue ?? string.Empty
                    : apiKey;

        private static string FormatTaskChoice(TaskDefinition task)
            => $"{task.Id}  ({task.Kind}) ({(task.IsIncludedInDefaultRun() ? "default" : "opt-in")}) {task.Title}";

        internal static IReadOnlyList<string> GetRunConfigurationEditableFields(TaskSuiteDefinition suite)
        {
            var editableFields = new List<string>
            {
                "Model name",
                "Endpoint URL",
                "API key",
                "Attempts",
                "Max repair rounds",
                "Max tokens",
                "Request timeout minutes",
                "Temperature"
            };

            if (suite.Tasks.Any(task => string.Equals(task.Kind, "vision-extraction", StringComparison.OrdinalIgnoreCase)))
            {
                editableFields.Add("Vision image root");
            }

            editableFields.AddRange(
            [
                "Keep successful worktrees",
                "Repo root",
                "Suite path",
                "Run root",
                "Tasks"
            ]);

            return editableFields;
        }

        private static string PromptString(string label, string currentValue, bool allowEmpty = false)
        {
            var prompt = new TextPrompt<string>($"[bold]{label}[/]").DefaultValue(currentValue).ShowDefaultValue(true);
            if (allowEmpty)
            {
                prompt.AllowEmpty();
            }

            return AnsiConsole.Prompt(prompt);
        }

        private static string PromptRequiredString(string label, string currentValue)
        {
            var prompt = new TextPrompt<string>($"[bold]{label}[/]")
                .Validate(value => string.IsNullOrWhiteSpace(value)
                    ? ValidationResult.Error($"{label} is required.")
                    : ValidationResult.Success());
            if (!string.IsNullOrWhiteSpace(currentValue))
            {
                prompt.DefaultValue(currentValue).ShowDefaultValue(true);
            }

            return AnsiConsole.Prompt(prompt);
        }

        private static int PromptInt(string label, int currentValue, int min)
            => AnsiConsole.Prompt(new TextPrompt<int>($"[bold]{label}[/]").DefaultValue(currentValue).Validate(value => value >= min ? ValidationResult.Success() : ValidationResult.Error($"Value must be at least {min}.")));

        private static double PromptDouble(string label, double currentValue, double min)
            => AnsiConsole.Prompt(new TextPrompt<double>($"[bold]{label}[/]").DefaultValue(currentValue).Validate(value => value >= min ? ValidationResult.Success() : ValidationResult.Error($"Value must be at least {min}.")));

        private static string GetViewLabel(RunScreenView view)
            => view switch
            {
                RunScreenView.Overview => "Overview",
                RunScreenView.Queue => "Queue",
                RunScreenView.ModelIo => "Model I/O",
                RunScreenView.Validators => "Validators",
                RunScreenView.TaskDetail => "Task Detail",
                _ => view.ToString()
            };

        private static string FormatElapsed(RunRuntimeState state)
        {
            if (state.StartedAt == default)
            {
                return "00:00:00";
            }

            var terminalState = state.RunStatus is "completed" or "failed" or "cancelled";
            var referenceTime = terminalState && state.LastUpdatedAt != default
                ? state.LastUpdatedAt
                : DateTimeOffset.Now;
            var elapsed = referenceTime - state.StartedAt;
            return elapsed.ToString(@"hh\:mm\:ss");
        }

        private static string RunStatusMarkup(string status)
            => status switch
            {
                "completed" => "[green]completed[/]",
                "failed" => "[red]failed[/]",
                "cancelled" => "[yellow]cancelled[/]",
                "cancelling" => "[yellow]cancelling[/]",
                _ => $"[blue]{Markup.Escape(status)}[/]"
            };

        private static string TaskStatusMarkup(TaskRunStatus status)
            => status switch
            {
                TaskRunStatus.Passed => "[green]passed[/]",
                TaskRunStatus.Failed => "[red]failed[/]",
                TaskRunStatus.Cancelled => "[yellow]cancelled[/]",
                TaskRunStatus.Validating => "[blue]validating[/]",
                TaskRunStatus.Prompting => "[cadetblue]prompting[/]",
                TaskRunStatus.Repairing => "[yellow]repairing[/]",
                TaskRunStatus.Preparing => "[grey]preparing[/]",
                TaskRunStatus.Cleaning => "[grey]cleaning[/]",
                TaskRunStatus.Queued => "[grey]queued[/]",
                _ => "[grey]pending[/]"
            };

        private static string FormatComparisonRun(SavedRunSummary? run)
            => run is null ? "[grey]none[/]" : $"{Markup.Escape(run.RunId)} ({Markup.Escape(run.Model)}, {run.OverallScore:F1})";

        private static string DeltaMarkup(double? delta)
        {
            if (!delta.HasValue)
            {
                return "[grey]n/a[/]";
            }

            if (delta.Value > 0)
            {
                return $"[green]+{delta.Value:F1}[/]";
            }

            if (delta.Value < 0)
            {
                return $"[red]{delta.Value:F1}[/]";
            }

            return "[grey]0.0[/]";
        }

        private static string GradeMarkup(string grade)
            => grade.StartsWith("A", StringComparison.OrdinalIgnoreCase) ? $"[green]{Markup.Escape(grade)}[/]"
                : grade.StartsWith("B", StringComparison.OrdinalIgnoreCase) ? $"[blue]{Markup.Escape(grade)}[/]"
                : grade.StartsWith("C", StringComparison.OrdinalIgnoreCase) ? $"[yellow]{Markup.Escape(grade)}[/]"
                : $"[red]{Markup.Escape(grade)}[/]";

        private static string GetLeaderboardSortLabel(LeaderboardSort sort)
            => sort switch
            {
                LeaderboardSort.OverallScore => "Overall Score",
                LeaderboardSort.PatchScore => "Patch Score",
                LeaderboardSort.AnalysisScore => "Analysis Score",
                LeaderboardSort.VisionScore => "Vision Score",
                LeaderboardSort.AverageTokensPerSecond => "Average Tokens/sec",
                LeaderboardSort.ScorePerSecond => "Score per Second",
                LeaderboardSort.ScorePer1kTokens => "Score per 1k Tokens",
                LeaderboardSort.Newest => "Newest",
                _ => sort.ToString()
            };

        private static Panel BuildLeaderboardMetricCard(string title, string value, string detail)
        {
            var rows = new Rows(
                new Markup($"[bold]{Markup.Escape(value)}[/]"),
                new Markup($"[grey]{Markup.Escape(detail)}[/]"));
            return new Panel(rows).Header($"[bold]{Markup.Escape(title)}[/]").Border(BoxBorder.Rounded).Expand();
        }

        private static Panel BuildRunPodiumCard(SavedRunSummary run, int rank)
        {
            var accent = rank switch
            {
                1 => Color.Gold1,
                2 => Color.Silver,
                3 => Color.DarkOrange,
                _ => Color.CadetBlue
            };
            var medal = rank switch
            {
                1 => "1st",
                2 => "2nd",
                3 => "3rd",
                _ => $"#{rank}"
            };
            var grid = new Grid();
            grid.AddColumn();
            grid.AddColumn();
            grid.AddRow("[bold]Run[/]", Markup.Escape(run.RunId));
            grid.AddRow("[bold]Model[/]", Markup.Escape(run.Model));
            grid.AddRow("[bold]Overall[/]", ScoreChip(run.OverallScore));
            grid.AddRow("[bold]Speed[/]", run.AverageTokensPerSecond.HasValue ? $"{run.AverageTokensPerSecond:F2} t/s" : "n/a");
            grid.AddRow("[bold]Efficiency[/]", run.ScorePer1kTokens.HasValue ? $"{run.ScorePer1kTokens:F3}" : "n/a");
            grid.AddRow("[bold]Grade[/]", string.IsNullOrWhiteSpace(run.Grade) ? "-" : GradeMarkup(run.Grade));

            return new Panel(grid)
                .Header($"[bold]{medal}[/]")
                .Border(BoxBorder.Double)
                .BorderColor(accent)
                .Expand();
        }

        private static string LeaderboardRankMarkup(int rank)
            => rank switch
            {
                1 => "[bold gold1]#1[/]",
                2 => "[bold silver]#2[/]",
                3 => "[bold darkorange]#3[/]",
                _ => $"[grey]#{rank}[/]"
            };

        private static string BuildRunThroughputCell(SavedRunSummary run)
        {
            var throughput = run.AverageTokensPerSecond.HasValue ? $"[cadetblue]{run.AverageTokensPerSecond:F2} t/s[/]" : "[grey]n/a[/]";
            var duration = run.ElapsedSeconds.HasValue ? $"{run.ElapsedSeconds:F1}s" : "n/a";
            return $"{throughput}\n[grey]{duration}[/]";
        }

        private static string BuildRunEfficiencyCell(SavedRunSummary run)
        {
            var scorePerSecond = run.ScorePerSecond.HasValue ? $"{run.ScorePerSecond:F3} s/s" : "n/a";
            var scorePer1k = run.ScorePer1kTokens.HasValue ? $"{run.ScorePer1kTokens:F3} /1k" : "n/a";
            return $"[grey]{Markup.Escape(scorePerSecond)}[/]\n[grey]{Markup.Escape(scorePer1k)}[/]";
        }

        private static string ScoreMarkup(double score)
            => score >= 90 ? $"[green]{score:F1}/100[/]" : score >= 75 ? $"[yellow]{score:F1}/100[/]" : $"[red]{score:F1}/100[/]";

        internal static SavedRunSummary? SelectBestOverallRun(IEnumerable<SavedRunSummary> runs)
            => runs
                .Where(run => run.OverallScore.HasValue)
                .OrderByDescending(run => run.OverallScore)
                .ThenByDescending(run => run.LastWriteTime)
                .FirstOrDefault();

        internal static SavedRunSummary? SelectBestVisionRun(IEnumerable<SavedRunSummary> runs)
            => runs
                .Where(run => run.VisionScore.HasValue)
                .OrderByDescending(run => run.VisionScore)
                .ThenByDescending(run => run.OverallScore)
                .ThenByDescending(run => run.LastWriteTime)
                .FirstOrDefault();

        private static string FormatTaskResult(TaskRunResult task)
        {
            if (!task.ExecutionSucceeded)
            {
                return "[red]error[/]";
            }

            if (task.UsesContinuousScoring())
            {
                return "[cadetblue]scored[/]";
            }

            return task.Passed ? "[green]pass[/]" : "[red]fail[/]";
        }

        private static string ScoreChip(double? score)
            => !score.HasValue ? "[grey]-[/]"
                : score.Value >= 90 ? $"[black on green] {score.Value:F1} [/]"
                : score.Value >= 75 ? $"[black on yellow] {score.Value:F1} [/]"
                : $"[white on red] {score.Value:F1} [/]";

        private static string FormatMetric(double? value, int decimals)
            => value.HasValue && value.Value > 0 ? value.Value.ToString($"F{decimals}") : "-";

        private static string Shorten(string value, int maxLength)
            => string.IsNullOrWhiteSpace(value) ? value : value.Length <= maxLength ? value : value[..maxLength] + "...";
    }
}
