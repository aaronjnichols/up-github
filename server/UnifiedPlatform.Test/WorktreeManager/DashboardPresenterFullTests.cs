using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class DashboardPresenterFullTests : WorktreeManagerTestBase
{
    private readonly DashboardPresenter presenter = new();

    #region Build - Empty State Tests

    [TestMethod]
    public void Build_WithEmptySnapshot_ReturnsCorrectDefaults()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.SummaryText, "0 managed");
        StringAssert.Contains(presentation.SummaryText, "0 unmanaged");
        StringAssert.Contains(presentation.SummaryText, "refreshed");
        Assert.AreEqual("No managed worktrees.", presentation.DetailsText);
        Assert.AreEqual(0, presentation.InstanceItems.Count);
        Assert.AreEqual(-1, presentation.SelectedInstanceIndex);
        Assert.AreEqual("  No managed worktrees selected", presentation.DetailsHeaderText);
        Assert.IsTrue(presentation.ShowLogsPanel);
    }

    [TestMethod]
    public void Build_WithEmptySnapshot_StyledDetailsContainsNoSelectionMessage()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(1, presentation.StyledDetailsLines.Count);
        Assert.AreEqual("No managed worktrees.", presentation.StyledDetailsLines[0].Segments[0].Text);
        Assert.AreEqual(DashboardTone.Neutral, presentation.StyledDetailsLines[0].Segments[0].Tone);
    }

    [TestMethod]
    public void Build_WithEmptySnapshot_ReturnsNeutralStatusBanner()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("Ready", presentation.StatusBanner.Text);
        Assert.AreEqual(DashboardTone.Info, presentation.StatusBanner.Tone);
    }

    [TestMethod]
    public void Build_WithEmptySnapshot_ReturnsInfoHealthBanner()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(
            "· Create or adopt a worktree to see runtime and git details here.",
            presentation.HealthBanner.Text);
        Assert.AreEqual(DashboardTone.Info, presentation.HealthBanner.Tone);
    }

    [TestMethod]
    public void Build_WithEmptySnapshot_ReturnsNeutralAwarenessBanner()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "Create to spin up");
        Assert.AreEqual(DashboardTone.Neutral, presentation.AwarenessBanner.Tone);
    }

    #endregion

    #region Build - Busy State Tests

    [TestMethod]
    public void Build_WhenBusy_ReturnsWarningStatusBanner()
    {
        var state = CreateBusyState("Processing important task...");

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("Processing important task...", presentation.StatusBanner.Text);
        Assert.AreEqual(DashboardTone.Warning, presentation.StatusBanner.Tone);
    }

    [TestMethod]
    public void Build_WhenBusyWithNullMessage_ReturnsDefaultBusyMessage()
    {
        var state = CreateBusyState(null);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("Working...", presentation.StatusBanner.Text);
        Assert.AreEqual(DashboardTone.Warning, presentation.StatusBanner.Tone);
    }

    #endregion

    #region Build - Instance List Tests

    [TestMethod]
    public void Build_WithMultipleInstances_CreatesCorrectInstanceItems()
    {
        var instances = new[]
        {
            CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running),
            CreateInstanceSnapshot("inst-2", "feature/two", RuntimeStatus.Stopped),
            CreateInstanceSnapshot("inst-3", "hotfix/bug", RuntimeStatus.MissingWorktree),
        };
        var state = CreateStateWithInstances(instances);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(3, presentation.InstanceItems.Count);
        Assert.AreEqual("▶ feature/one", presentation.InstanceItems[0].Text);
        Assert.AreEqual("■ feature/two", presentation.InstanceItems[1].Text);
        Assert.AreEqual("✗ hotfix/bug", presentation.InstanceItems[2].Text);
    }

    [TestMethod]
    public void Build_WithMultipleInstances_SetsCorrectSelectedIndex()
    {
        var instances = new[]
        {
            CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running),
            CreateInstanceSnapshot("inst-2", "feature/two", RuntimeStatus.Running),
        };
        var state = CreateStateWithInstances(instances, selectedIndex: 1);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(1, presentation.SelectedInstanceIndex);
    }

    [TestMethod]
    public void Build_WithInstanceSelected_SetsCorrectDetailsHeader()
    {
        var instances = new[]
        {
            CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running),
        };
        var state = CreateStateWithInstances(instances, selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.DetailsHeaderText, "feature/one");
        StringAssert.Contains(presentation.DetailsHeaderText, "inst-1");
    }

    #endregion

    #region Build - Process List Tests

    [TestMethod]
    public void Build_WithNoSelection_ReturnsEmptyProcessList()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        Assert.AreEqual(0, presentation.ProcessItems.Count);
        Assert.AreEqual(-1, presentation.SelectedProcessIndex);
    }

    [TestMethod]
    public void Build_WithInstanceButNoProcessSelected_ShowsAllProcessKinds()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        Assert.AreEqual(6, presentation.ProcessItems.Count);
        Assert.IsTrue(presentation.ProcessItems.All(p => p.Tone == DashboardTone.Info));
    }

    [TestMethod]
    public void Build_WithSelectedProcess_HighlightsSelectedProcess()
    {
        var processes = new[] { CreateProcessRecord(ProcessKind.WebApi, 1234) };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, processes);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);
        state.SelectProcessByIndex(1);

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        Assert.AreEqual(1, presentation.SelectedProcessIndex);
        Assert.IsTrue(presentation.ProcessItems[1].Text.StartsWith("▶ "));
    }

    [TestMethod]
    public void Build_ProcessRow_ShowsCorrectState_ForRunningProcess()
    {
        var processes = new[] { CreateProcessRecord(ProcessKind.WebApi, 1234) };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, processes);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);
        state.SelectProcessByIndex(1);

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        StringAssert.Contains(presentation.ProcessItems[1].Text, "1234");
    }

    [TestMethod]
    public void Build_ProcessRow_ShowsStopped_ForMissingProcess()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Processes, isCompact: false);

        StringAssert.Contains(presentation.ProcessItems[0].Text, "stopped");
    }

    #endregion

    #region Build - Metrics Tests

    [TestMethod]
    public void Build_WithNoSelection_MetricsShowNoSelection()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(4, presentation.Metrics.Count);
        Assert.AreEqual("No selection", presentation.Metrics[0].Value);
        Assert.AreEqual("No selection", presentation.Metrics[1].Value);
        Assert.AreEqual("No selection", presentation.Metrics[2].Value);
        Assert.AreEqual("No selection", presentation.Metrics[3].Value);
    }

    [TestMethod]
    public void Build_WithRunningInstance_RuntimeMetricIsGood()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("RUNTIME", presentation.Metrics[0].Title);
        Assert.AreEqual("Running", presentation.Metrics[0].Value);
        Assert.AreEqual(DashboardTone.Good, presentation.Metrics[0].Tone);
    }

    [TestMethod]
    public void Build_WithStoppedInstance_RuntimeMetricIsWarning()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Stopped);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("Stopped", presentation.Metrics[0].Value);
        Assert.AreEqual(DashboardTone.Warning, presentation.Metrics[0].Tone);
    }

    [TestMethod]
    public void Build_WithMissingWorktree_RuntimeMetricIsDanger()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.MissingWorktree);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("Missing", presentation.Metrics[0].Value);
        Assert.AreEqual(DashboardTone.Danger, presentation.Metrics[0].Tone);
    }

    [TestMethod]
    public void Build_WithCleanGit_GitMetricIsGood()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", ahead: 0, behind: 0, staged: 0, modified: 0, untracked: 0);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("GIT", presentation.Metrics[1].Title);
        Assert.AreEqual("Clean", presentation.Metrics[1].Value);
        Assert.AreEqual(DashboardTone.Good, presentation.Metrics[1].Tone);
    }

    [TestMethod]
    public void Build_WithBehindCommits_GitMetricIsWarning()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", behind: 3);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("3 behind", presentation.Metrics[1].Value);
        Assert.AreEqual(DashboardTone.Warning, presentation.Metrics[1].Tone);
    }

    [TestMethod]
    public void Build_WithAheadCommits_GitMetricIsInfo()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", ahead: 2, behind: 0);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("2 ahead", presentation.Metrics[1].Value);
        Assert.AreEqual(DashboardTone.Info, presentation.Metrics[1].Tone);
    }

    [TestMethod]
    public void Build_WithUncommittedChanges_GitMetricShowsSummary()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", staged: 1, modified: 2, untracked: 3);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("1 staged, 2 modified, 3 untracked", presentation.Metrics[1].Value);
        Assert.AreEqual(DashboardTone.Warning, presentation.Metrics[1].Tone);
    }

    [TestMethod]
    public void Build_WithActivePullRequest_PRMetricIsGood()
    {
        var pr = new PullRequestSummary { PullRequestId = 123, Status = "active", Title = "Test PR" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("PR", presentation.Metrics[2].Title);
        Assert.AreEqual("#123 active", presentation.Metrics[2].Value);
        Assert.AreEqual(DashboardTone.Good, presentation.Metrics[2].Tone);
    }

    [TestMethod]
    public void Build_WithCompletedPullRequest_PRMetricIsInfo()
    {
        var pr = new PullRequestSummary { PullRequestId = 456, Status = "completed", Title = "Merged PR" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("#456 completed", presentation.Metrics[2].Value);
        Assert.AreEqual(DashboardTone.Info, presentation.Metrics[2].Tone);
    }

    [TestMethod]
    public void Build_WithNoPullRequest_PRMetricShowsNone()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("None linked", presentation.Metrics[2].Value);
        Assert.AreEqual(DashboardTone.Info, presentation.Metrics[2].Tone);
    }

    [TestMethod]
    public void Build_WithSelectedInstance_PortsMetricShowsPortNumbers()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, basePort: 4400);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual("PORTS", presentation.Metrics[3].Title);
        StringAssert.Contains(presentation.Metrics[3].Value, "web 4402");
        StringAssert.Contains(presentation.Metrics[3].Value, "client 4400");
    }

    #endregion

    #region Build - Metric Cards Tests

    [TestMethod]
    public void Build_WithNoSelection_MetricCardsShowNoSelection()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(3, presentation.MetricCards.Count);
        Assert.IsTrue(presentation.MetricCards.All(c => c.Details == "No instance selected"));
        Assert.IsTrue(presentation.MetricCards.All(c => c.Tone == DashboardTone.Info));
    }

    [TestMethod]
    public void Build_WithRunningInstance_RuntimeCardIsGood()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[0];
        Assert.AreEqual("RUNTIME", card.Title);
        Assert.AreEqual("Running", card.Status);
        Assert.AreEqual("🟢", card.Icon);
        Assert.AreEqual(DashboardTone.Good, card.Tone);
    }

    [TestMethod]
    public void Build_WithStoppedInstance_RuntimeCardIsWarning()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Stopped);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[0];
        Assert.AreEqual("Stopped", card.Status);
        Assert.AreEqual("🟡", card.Icon);
        Assert.AreEqual(DashboardTone.Warning, card.Tone);
    }

    [TestMethod]
    public void Build_WithMissingWorktree_RuntimeCardIsDanger()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.MissingWorktree);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[0];
        Assert.AreEqual("Missing", card.Status);
        Assert.AreEqual("🔴", card.Icon);
        Assert.AreEqual(DashboardTone.Danger, card.Tone);
    }

    [TestMethod]
    public void Build_WithCleanGit_GitCardIsGood()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", ahead: 0, behind: 0, staged: 0, modified: 0, untracked: 0);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[1];
        Assert.AreEqual("GIT", card.Title);
        Assert.AreEqual("Clean", card.Status);
        Assert.AreEqual("🟢", card.Icon);
        Assert.AreEqual("Up to date", card.Details);
        Assert.AreEqual(DashboardTone.Good, card.Tone);
    }

    [TestMethod]
    public void Build_WithBehindCommits_GitCardShowsBehind()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", behind: 5);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[1];
        Assert.AreEqual("Behind", card.Status);
        Assert.AreEqual("🟡", card.Icon);
        Assert.AreEqual("5 commits behind", card.Details);
        Assert.AreEqual(DashboardTone.Warning, card.Tone);
    }

    [TestMethod]
    public void Build_WithBehindCommit_GitCardShowsSingularBehind()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", behind: 1);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[1];
        Assert.AreEqual("1 commit behind", card.Details);
    }

    [TestMethod]
    public void Build_WithAheadCommits_GitCardShowsAhead()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", ahead: 3);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[1];
        Assert.AreEqual("Ahead", card.Status);
        Assert.AreEqual("🔵", card.Icon);
        Assert.AreEqual("3 commits ahead", card.Details);
        Assert.AreEqual(DashboardTone.Info, card.Tone);
    }

    [TestMethod]
    public void Build_WithAheadCommit_GitCardShowsSingularAhead()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", ahead: 1);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[1];
        Assert.AreEqual("1 commit ahead", card.Details);
    }

    [TestMethod]
    public void Build_WithUncommittedChanges_GitCardIsDirty()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", staged: 2, modified: 1, untracked: 0);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[1];
        Assert.AreEqual("Dirty", card.Status);
        Assert.AreEqual("🟡", card.Icon);
        Assert.AreEqual("2 staged, 1 modified", card.Details);
        Assert.AreEqual(DashboardTone.Warning, card.Tone);
    }

    [TestMethod]
    public void Build_WithNoPullRequest_PRCardShowsNone()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[2];
        Assert.AreEqual("PR", card.Title);
        Assert.AreEqual("None", card.Status);
        Assert.AreEqual("⚪", card.Icon);
        Assert.AreEqual("Press 'p' to create", card.Details);
        Assert.AreEqual(DashboardTone.Info, card.Tone);
    }

    [TestMethod]
    public void Build_WithActivePullRequest_PRCardShowsActive()
    {
        var pr = new PullRequestSummary { PullRequestId = 789, Status = "active", Title = "Active PR" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[2];
        Assert.AreEqual("#789", card.Status);
        Assert.AreEqual("🟢", card.Icon);
        Assert.AreEqual("active", card.Details);
        Assert.AreEqual(DashboardTone.Good, card.Tone);
    }

    [TestMethod]
    public void Build_WithCompletedPullRequest_PRCardShowsInfo()
    {
        var pr = new PullRequestSummary { PullRequestId = 999, Status = "completed", Title = "Completed PR" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var card = presentation.MetricCards[2];
        Assert.AreEqual("#999", card.Status);
        Assert.AreEqual("🔵", card.Icon);
        Assert.AreEqual("completed", card.Details);
        Assert.AreEqual(DashboardTone.Info, card.Tone);
    }

    #endregion

    #region Build - Health Banner Tests

    [TestMethod]
    public void Build_WithRunningInstance_HealthBannerShowsRunning()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.HealthBanner.Text, "Status: Running");
    }

    [TestMethod]
    public void Build_WithStoppedInstance_HealthBannerShowsStopped()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Stopped);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.HealthBanner.Text, "Status: Stopped");
    }

    [TestMethod]
    public void Build_WithMissingInstance_HealthBannerShowsMissing()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.MissingWorktree);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.HealthBanner.Text, "Status: Missing");
    }

    [TestMethod]
    public void Build_WithWatchItems_HealthBannerShowsCount()
    {
        var gitStatus = CreateGitStatusSnapshot(branch: "feature/one", tracking: null, behind: 5, staged: 1);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Stopped, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.HealthBanner.Text, "Watch: 5 items");
    }

    [TestMethod]
    public void Build_WithPullRequest_HealthBannerShowsPRNumber()
    {
        var pr = new PullRequestSummary { PullRequestId = 42, Status = "active", Title = "Test PR" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.HealthBanner.Text, "PR #42");
    }

    [TestMethod]
    public void Build_WithNoPullRequest_HealthBannerShowsNoPR()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.HealthBanner.Text, "No PR");
    }

    [TestMethod]
    public void Build_WithTrackingBranch_HealthBannerShowsTracking()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one");
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.HealthBanner.Text, "origin/feature/one");
    }

    #endregion

    #region Build - Awareness Banner Tests

    [TestMethod]
    public void Build_WithHealthyInstance_AwarenessBannerShowsGood()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", ahead: 0, behind: 0, staged: 0, modified: 0, untracked: 0);
        var pr = new PullRequestSummary { PullRequestId = 1, Status = "active", Title = "Test" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "✓ Everything looks healthy");
        Assert.AreEqual(DashboardTone.Good, presentation.AwarenessBanner.Tone);
    }

    [TestMethod]
    public void Build_WithMissingWorktree_AwarenessBannerShowsDanger()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.MissingWorktree);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "Worktree folder is missing");
        Assert.AreEqual(DashboardTone.Danger, presentation.AwarenessBanner.Tone);
    }

    [TestMethod]
    public void Build_WithStoppedRuntime_AwarenessBannerShowsWarning()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Stopped);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "Runtime is stopped");
        Assert.AreEqual(DashboardTone.Warning, presentation.AwarenessBanner.Tone);
    }

    [TestMethod]
    public void Build_WithNoTrackingBranch_AwarenessBannerShowsWarning()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: null);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "not tracking a remote branch");
        Assert.AreEqual(DashboardTone.Warning, presentation.AwarenessBanner.Tone);
    }

    [TestMethod]
    public void Build_WithBehindCommits_AwarenessBannerShowsWarning()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", behind: 3);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "3 commits behind");
    }

    [TestMethod]
    public void Build_WithBehindCommit_AwarenessBannerShowsSingular()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", behind: 1);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "1 commit behind");
    }

    [TestMethod]
    public void Build_WithUncommittedChanges_AwarenessBannerShowsWarning()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", staged: 2, modified: 1, untracked: 3);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "2 staged, 1 modified, 3 untracked");
    }

    [TestMethod]
    public void Build_WithNoPullRequest_AwarenessBannerShowsInfo()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "No pull request is linked");
        Assert.AreEqual(DashboardTone.Info, presentation.AwarenessBanner.Tone);
    }

    [TestMethod]
    public void Build_WithCompletedPullRequest_AwarenessBannerShowsInfo()
    {
        var pr = new PullRequestSummary { PullRequestId = 123, Status = "completed", Title = "Old PR" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "PR #123 is completed");
    }

    [TestMethod]
    public void Build_WithAbandonedPullRequest_AwarenessBannerShowsInfo()
    {
        var pr = new PullRequestSummary { PullRequestId = 456, Status = "abandoned", Title = "Abandoned PR" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.AwarenessBanner.Text, "PR #456 is abandoned");
    }

    [TestMethod]
    public void Build_WithManyWarnings_AwarenessBannerLimitsToFourLines()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: null, behind: 10, staged: 1, modified: 1, untracked: 1);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Stopped, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        var lines = presentation.AwarenessBanner.Text.Split(Environment.NewLine);
        Assert.IsTrue(lines.Length <= 4, "Awareness banner should be limited to 4 lines");
    }

    #endregion

    #region Build - Instance Tones Tests

    [TestMethod]
    public void Build_WithHealthyInstance_InstanceItemIsGood()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one");
        var pr = new PullRequestSummary { PullRequestId = 1, Status = "active", Title = "Test" };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(DashboardTone.Good, presentation.InstanceItems[0].Tone);
    }

    [TestMethod]
    public void Build_WithMissingWorktree_InstanceItemIsDanger()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.MissingWorktree);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(DashboardTone.Danger, presentation.InstanceItems[0].Tone);
    }

    [TestMethod]
    public void Build_WithStoppedInstance_InstanceItemIsWarning()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Stopped);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(DashboardTone.Warning, presentation.InstanceItems[0].Tone);
    }

    [TestMethod]
    public void Build_WithBehindCommits_InstanceItemIsWarning()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one", behind: 1);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(DashboardTone.Warning, presentation.InstanceItems[0].Tone);
    }

    [TestMethod]
    public void Build_WithNoTrackingBranch_InstanceItemIsWarning()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: null);
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(DashboardTone.Warning, presentation.InstanceItems[0].Tone);
    }

    [TestMethod]
    public void Build_WithNoPullRequest_InstanceItemIsInfo()
    {
        var gitStatus = CreateGitStatus(branch: "feature/one", tracking: "origin/feature/one");
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, gitStatus: gitStatus);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        Assert.AreEqual(DashboardTone.Info, presentation.InstanceItems[0].Tone);
    }

    #endregion

    #region Build - Compact Mode Tests

    [TestMethod]
    public void Build_InCompactMode_HidesLogsPanel()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: true);

        Assert.IsFalse(presentation.ShowLogsPanel);
    }

    [TestMethod]
    public void Build_InCompactMode_IncludesLogInDetails()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);
        state.SelectProcessByIndex(0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: true);

        StringAssert.Contains(presentation.DetailsText, "LOG");
    }

    [TestMethod]
    public void Build_InCompactMode_IncludesLogInStyledDetails()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);
        state.SelectProcessByIndex(0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: true);

        var hasLogSection = presentation.StyledDetailsLines.Any(line =>
            line.Segments.Any(s => s.Text.Contains("LOG")));
        Assert.IsTrue(hasLogSection);
    }

    #endregion

    #region Build - Details Text Tests

    [TestMethod]
    public void Build_WithSelectedInstance_DetailsContainsAllSections()
    {
        var pr = new PullRequestSummary
        {
            PullRequestId = 42,
            Status = "active",
            Title = "Test PR Title",
            ReviewersSummary = "John Doe (10), Jane Smith (5)",
        };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.DetailsText, "OVERVIEW");
        StringAssert.Contains(presentation.DetailsText, "WORKSPACE");
        StringAssert.Contains(presentation.DetailsText, "RESOURCES");
        StringAssert.Contains(presentation.DetailsText, "GIT");
        StringAssert.Contains(presentation.DetailsText, "PULL REQUEST");
    }

    [TestMethod]
    public void Build_WithSelectedInstance_DetailsContainsInstanceInfo()
    {
        var record = CreateInstanceRecord("inst-1", "feature/one", [], 4400);
        var git = CreateGitStatusSnapshot("feature/one", "origin/feature/one");
        var instance = new InstanceSnapshot(record, git, RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.DetailsText, "inst-1");
        StringAssert.Contains(presentation.DetailsText, "feature/one");
        StringAssert.Contains(presentation.DetailsText, record.DatabaseName);
    }

    [TestMethod]
    public void Build_WithPullRequest_DetailsContainsPRInfo()
    {
        var pr = new PullRequestSummary
        {
            PullRequestId = 42,
            Status = "active",
            Title = "Test PR Title",
            ReviewersSummary = "John Doe (10)",
        };
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running, pr: pr);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.DetailsText, "#42");
        StringAssert.Contains(presentation.DetailsText, "active");
        StringAssert.Contains(presentation.DetailsText, "Test PR Title");
        StringAssert.Contains(presentation.DetailsText, "John Doe (10)");
    }

    [TestMethod]
    public void Build_WithNoPullRequest_DetailsShowsNone()
    {
        var instance = CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running);
        var state = CreateStateWithInstances([instance], selectedIndex: 0);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.DetailsText, "PULL REQUEST");
        StringAssert.Contains(presentation.DetailsText, "None");
    }

    #endregion

    #region Summary Text Tests

    [TestMethod]
    public void Build_SummaryText_ShowsCorrectCounts()
    {
        var instances = new[]
        {
            CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running),
            CreateInstanceSnapshot("inst-2", "feature/two", RuntimeStatus.Stopped),
        };
        var unmanaged = new[] { new GitWorktreeInfo("C:\\wt1", "branch1"), new GitWorktreeInfo("C:\\wt2", null) };
        var state = CreateStateWithInstancesAndUnmanaged(instances, unmanaged);

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.SummaryText, "2 managed");
        StringAssert.Contains(presentation.SummaryText, "2 unmanaged");
    }

    [TestMethod]
    public void Build_SummaryText_ShowsRefreshTime()
    {
        var state = CreateEmptyState();

        var presentation = presenter.Build(state, PanelId.Instances, isCompact: false);

        StringAssert.Contains(presentation.SummaryText, "refreshed");
    }

    #endregion

    #region Helper Methods

    private static WorktreeDashboardState CreateEmptyState()
    {
        var snapshot = new DashboardSnapshot(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            [],
            [],
            DateTimeOffset.UtcNow);

        var state = new WorktreeDashboardState();
        state.ApplySnapshot(snapshot);
        return state;
    }

    private static WorktreeDashboardState CreateBusyState(string? message)
    {
        var state = CreateEmptyState();
        state.BeginBusy(message ?? "Working...");
        return state;
    }

    private static WorktreeDashboardState CreateStateWithInstances(IReadOnlyList<InstanceSnapshot> instances, int selectedIndex = 0)
    {
        var records = instances.Select(i => i.Record).ToList();
        var snapshot = new DashboardSnapshot(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            instances.ToList(),
            [],
            DateTimeOffset.UtcNow);

        var state = new WorktreeDashboardState();
        state.ApplySnapshot(snapshot);
        if (instances.Count > 0 && selectedIndex >= 0)
        {
            state.SelectInstanceByIndex(selectedIndex);
        }
        return state;
    }

    private static WorktreeDashboardState CreateStateWithInstancesAndUnmanaged(
        IReadOnlyList<InstanceSnapshot> instances,
        IReadOnlyList<GitWorktreeInfo> unmanaged)
    {
        var snapshot = new DashboardSnapshot(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            instances.ToList(),
            unmanaged.ToList(),
            DateTimeOffset.UtcNow);

        var state = new WorktreeDashboardState();
        state.ApplySnapshot(snapshot);
        return state;
    }

    private static InstanceSnapshot CreateInstanceSnapshot(
        string id,
        string branch,
        RuntimeStatus status,
        IReadOnlyList<ManagedProcessRecord>? processes = null,
        GitStatusSnapshot? gitStatus = null,
        PullRequestSummary? pr = null,
        int basePort = 4400)
    {
        var record = CreateInstanceRecord(id, branch, processes?.ToArray() ?? [], basePort);
        record.PullRequest = pr;
        var git = gitStatus ?? CreateGitStatus(branch, $"origin/{branch}");
        return new InstanceSnapshot(record, git, status);
    }

    private static ManagedInstanceRecord CreateInstanceRecord(string id, string branch, ManagedProcessRecord[] processes, int basePort = 4400)
    {
        return new ManagedInstanceRecord
        {
            Id = id,
            LocalBranch = branch,
            WorktreePath = $"C:\\worktrees\\{id}",
            DatabaseName = $"UP_{id.Replace("-", "_")}",
            RemoteBranch = "origin/main",
            AzuriteDataPath = $"C:\\azurite\\{id}",
            Ports = PortBlock.Create(basePort),
            Processes = processes.ToList(),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            UpdatedAtUtc = DateTimeOffset.UtcNow,
        };
    }

    private static GitStatusSnapshot CreateGitStatusSnapshot(
        string branch = "feature/test",
        string? tracking = "origin/feature/test",
        int ahead = 0,
        int behind = 0,
        int staged = 0,
        int modified = 0,
        int untracked = 0,
        bool isMissing = false)
    {
        return new GitStatusSnapshot(branch, tracking, ahead, behind, staged, modified, untracked, isMissing);
    }

    #endregion
}
