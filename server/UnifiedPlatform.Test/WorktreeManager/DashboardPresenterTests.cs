using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class DashboardPresenterTests
{
    [TestMethod]
    public void Build_WhenDashboardIsEmpty_ShowsEmptyStateAndNoSelectionMessages()
    {
        var presenter = CreatePresenter();
        var state = new WorktreeDashboardState();
        state.ApplySnapshot(CreateSnapshot([]));

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.SummaryText, "0 managed");
        Assert.AreEqual("Ready", presentation.StatusBanner.Text);
        Assert.AreEqual(DashboardTone.Info, presentation.StatusBanner.Tone);
        Assert.AreEqual("  No managed worktrees selected", presentation.DetailsHeaderText);
        Assert.AreEqual("No managed worktrees.", presentation.DetailsText);
        Assert.AreEqual("No process selected.", presentation.LogText);
        Assert.AreEqual(DashboardTone.Info, presentation.HealthBanner.Tone);
        Assert.IsTrue(presentation.HealthBanner.Text.Contains("Create or adopt a worktree"));
        Assert.IsTrue(presentation.AwarenessBanner.Text.Contains("Create to spin up a new worktree"));
        Assert.IsTrue(presentation.Metrics.All(metric => metric.Value.Contains("No selection", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void Build_WhenSelectionIsHealthy_ShowsHealthyMetricsAndLogPreview()
    {
        var presenter = CreatePresenter();
        var logs = CreateLogs("stdout line 1\nstdout line 2", "stderr line 1");
        var state = new WorktreeDashboardState();
        state.ApplySnapshot(CreateHealthySnapshot(logs));
        state.SelectInstanceByIndex(0);
        state.SelectProcessByIndex(1);

        var presentation = presenter.Build(state, PanelId.Details, isCompact: false);

        Assert.AreEqual(DashboardTone.Good, presentation.HealthBanner.Tone);
        Assert.AreEqual(DashboardTone.Good, presentation.AwarenessBanner.Tone);
        Assert.AreEqual(DashboardTone.Good, presentation.Metrics.Single(metric => metric.Title == "RUNTIME").Tone);
        Assert.AreEqual("Running", presentation.Metrics.Single(metric => metric.Title == "RUNTIME").Value);
        Assert.AreEqual("Clean", presentation.Metrics.Single(metric => metric.Title == "GIT").Value);
        Assert.AreEqual("#42 active", presentation.Metrics.Single(metric => metric.Title == "PR").Value);
        Assert.AreEqual("  feature/healthy  ·  inst-1", presentation.DetailsHeaderText);
        Assert.IsTrue(presentation.DetailsText.Contains("  Branch    feature/healthy"));
        Assert.IsTrue(presentation.LogText.Contains("stdout line 2"));
        Assert.IsTrue(presentation.LogText.Contains("stderr line 1"));
        Assert.AreEqual(0, presentation.SelectedInstanceIndex);
        Assert.AreEqual(1, presentation.SelectedProcessIndex);
        Assert.AreEqual("▶ WebApi  [1234]", presentation.ProcessItems[1].Text);
    }

    [TestMethod]
    public void Build_WhenMultipleProcessesExist_ShowsAllSupportedKindsAndOnlySelectedProcessShowsArrow()
    {
        var presenter = CreatePresenter();
        var logs = CreateLogs("stdout line 1", "stderr line 1");
        var state = new WorktreeDashboardState();
        state.ApplySnapshot(CreateMultiProcessSnapshot(logs));
        state.SelectInstanceByIndex(0);
        state.SelectProcessByIndex(2);

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        CollectionAssert.AreEqual(
            new[]
            {
                "Azurite  [3456]",
                "WebApi  [1234]",
                "▶ Angular  [2345]",
                "DocumentProcessor  [stopped]",
                "UnifiedPlatformService  [stopped]",
                "ProjectLocatorIndexer  [stopped]",
            },
            presentation.ProcessItems.Select(item => item.Text).ToArray());
        Assert.AreEqual(2, presentation.SelectedProcessIndex);
    }

    [TestMethod]
    public void Build_WhenSelectedProcessIsStopped_ShowsStoppedStateAndNotRunningLogMessage()
    {
        var presenter = CreatePresenter();
        var state = new WorktreeDashboardState();
        state.ApplySnapshot(CreateHealthySnapshot(CreateLogs("stdout line 1", "stderr line 1")));
        state.SelectInstanceByIndex(0);
        state.SelectProcessByIndex(3);

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        Assert.AreEqual("▶ DocumentProcessor  [stopped]", presentation.ProcessItems[3].Text);
        Assert.AreEqual("DocumentProcessor is not running.", presentation.LogText);
    }

    [TestMethod]
    public void Build_WhenLogsContainAnsiEscapeSequences_StripsThemFromRenderedLogText()
    {
        var presenter = CreatePresenter();
        var state = new WorktreeDashboardState();
        var logs = CreateLogs("\u001b[32mready in 547 ms\u001b[39m", "\u001b[31mException\u001b[39m");
        state.ApplySnapshot(CreateHealthySnapshot(logs));
        state.SelectInstanceByIndex(0);
        state.SelectProcessByIndex(1);

        var presentation = presenter.Build(state, PanelId.Logs, isCompact: false);

        Assert.IsFalse(presentation.LogText.Contains("\u001b[", StringComparison.Ordinal));
        Assert.IsTrue(presentation.LogText.Contains("ready in 547 ms", StringComparison.Ordinal));
        Assert.IsTrue(presentation.LogText.Contains("Exception", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Build_WhenSelectionIsWarning_ShowsWarningTonesAndAwareness()
    {
        var presenter = CreatePresenter();
        var state = new WorktreeDashboardState();
        state.ApplySnapshot(CreateWarningSnapshot());
        state.SelectInstanceByIndex(0);
        state.SelectProcessByIndex(1);

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        Assert.AreEqual(DashboardTone.Warning, presentation.HealthBanner.Tone);
        Assert.AreEqual(DashboardTone.Warning, presentation.AwarenessBanner.Tone);
        Assert.AreEqual(DashboardTone.Warning, presentation.Metrics.Single(metric => metric.Title == "RUNTIME").Tone);
        Assert.AreEqual("Stopped", presentation.Metrics.Single(metric => metric.Title == "RUNTIME").Value);
        Assert.AreEqual("2 behind", presentation.Metrics.Single(metric => metric.Title == "GIT").Value);
        Assert.IsTrue(presentation.AwarenessBanner.Text.Contains("Working tree has 1 modified, 1 untracked"));
        Assert.IsTrue(presentation.AwarenessBanner.Text.Contains("No pull request is linked"));
    }

    [TestMethod]
    public void Build_WhenBusy_PrioritizesBusyStatusWithoutChangingSelection()
    {
        var presenter = CreatePresenter();
        var state = new WorktreeDashboardState();
        state.ApplySnapshot(CreateSnapshot([]));
        state.BeginBusy("Refreshing dashboard...");

        var presentation = presenter.Build(state, PanelId.Logs, isCompact: true);

        Assert.AreEqual(DashboardTone.Warning, presentation.StatusBanner.Tone);
        Assert.AreEqual("Refreshing dashboard...", presentation.StatusBanner.Text);
        Assert.IsFalse(presentation.ShowLogsPanel);
        Assert.AreEqual("No process selected.", presentation.LogText);
    }

    private static DashboardPresenter CreatePresenter()
        => new();

    private static DashboardSnapshot CreateSnapshot(IReadOnlyList<InstanceSnapshot> instances)
        => new(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            instances,
            [],
            DateTimeOffset.UtcNow);

    private static DashboardSnapshot CreateHealthySnapshot((string stdout, string stderr) logs)
    {
        var record = new ManagedInstanceRecord
        {
            Id = "inst-1",
            LocalBranch = "feature/healthy",
            WorktreePath = "C:\\repo\\feature\\healthy",
            DatabaseName = "UnifiedPlatform_inst_1",
            PullRequest = new PullRequestSummary
            {
                PullRequestId = 42,
                Title = "Keep the lights green",
                Status = "active",
                ReviewersSummary = "1 reviewer",
            },
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-2),
            UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-15),
            Ports = PortBlock.Create(4300),
            Processes =
            [
                new ManagedProcessRecord
                {
                    Kind = ProcessKind.WebApi,
                    ProcessId = 1234,
                    StdOutLogPath = logs.stdout,
                    StdErrLogPath = logs.stderr,
                },
            ],
        };

        var snapshot = new InstanceSnapshot(
            record,
            new GitStatusSnapshot("feature/healthy", "origin/feature/healthy", 0, 0, 0, 0, 0, false),
            RuntimeStatus.Running);

        return new DashboardSnapshot(new StartupContextSnapshot("C:\\repo", "C:\\state"), [snapshot], [], DateTimeOffset.UtcNow);
    }

    private static DashboardSnapshot CreateWarningSnapshot()
    {
        var record = new ManagedInstanceRecord
        {
            Id = "inst-2",
            LocalBranch = "feature/warning",
            WorktreePath = "C:\\repo\\feature\\warning",
            DatabaseName = "UnifiedPlatform_inst_2",
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-3),
            UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-30),
            Ports = PortBlock.Create(4310),
            Processes =
            [
                new ManagedProcessRecord
                {
                    Kind = ProcessKind.WebApi,
                    ProcessId = 2222,
                    StdOutLogPath = "C:\\missing\\stdout.log",
                    StdErrLogPath = "C:\\missing\\stderr.log",
                },
            ],
        };

        var snapshot = new InstanceSnapshot(
            record,
            new GitStatusSnapshot("feature/warning", "origin/feature/warning", 0, 2, 0, 1, 1, false),
            RuntimeStatus.Stopped);

        return new DashboardSnapshot(new StartupContextSnapshot("C:\\repo", "C:\\state"), [snapshot], [], DateTimeOffset.UtcNow);
    }

    private static DashboardSnapshot CreateMultiProcessSnapshot((string stdout, string stderr) logs)
    {
        var record = new ManagedInstanceRecord
        {
            Id = "inst-3",
            LocalBranch = "feature/processes",
            WorktreePath = "C:\\repo\\feature\\processes",
            DatabaseName = "UnifiedPlatform_inst_3",
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
            Ports = PortBlock.Create(4320),
            Processes =
            [
                new ManagedProcessRecord
                {
                    Kind = ProcessKind.WebApi,
                    ProcessId = 1234,
                    StdOutLogPath = logs.stdout,
                    StdErrLogPath = logs.stderr,
                },
                new ManagedProcessRecord
                {
                    Kind = ProcessKind.Angular,
                    ProcessId = 2345,
                    StdOutLogPath = logs.stdout,
                    StdErrLogPath = logs.stderr,
                },
                new ManagedProcessRecord
                {
                    Kind = ProcessKind.Azurite,
                    ProcessId = 3456,
                    StdOutLogPath = logs.stdout,
                    StdErrLogPath = logs.stderr,
                },
            ],
        };

        var snapshot = new InstanceSnapshot(
            record,
            new GitStatusSnapshot("feature/processes", "origin/feature/processes", 0, 0, 0, 0, 0, false),
            RuntimeStatus.Running);

        return new DashboardSnapshot(new StartupContextSnapshot("C:\\repo", "C:\\state"), [snapshot], [], DateTimeOffset.UtcNow);
    }

    private static (string stdout, string stderr) CreateLogs(string stdoutContent, string stderrContent)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        var stdout = Path.Combine(root, "stdout.log");
        var stderr = Path.Combine(root, "stderr.log");
        File.WriteAllText(stdout, stdoutContent);
        File.WriteAllText(stderr, stderrContent);

        return (stdout, stderr);
    }
}
