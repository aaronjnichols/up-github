using Terminal.Gui;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class WorktreeTuiInteractionTests
{
    [TestMethod]
    public void TryGetPanel_WhenNumberedPanelIsVisible_ReturnsRequestedPanel()
    {
        var context = new PanelContext(PanelId.Instances, true, true, true, true, false, false);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("1", context, out var instances));
        Assert.AreEqual(PanelId.Instances, instances);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("4", context, out var logs));
        Assert.AreEqual(PanelId.Logs, logs);
    }

    [TestMethod]
    public void PanelTitlePresenter_WhenPanelIsActive_MarksItAsActive()
    {
        var titles = new PanelTitlePresenter().Build(new PanelContext(PanelId.Details, true, true, true, true, false, false));

        Assert.AreEqual("▸ [2] Details", titles.DetailsTitle);
        Assert.AreEqual("  [4] Logs", titles.LogsTitle);
    }

    [TestMethod]
    public void MoveNext_WhenPanelsAdvance_WrapsInVisibleOrder()
    {
        var fullContext = new PanelContext(PanelId.Instances, true, true, true, true, false, false);
        var compactContext = new PanelContext(PanelId.Processes, true, true, true, true, false, true);

        Assert.AreEqual(PanelId.Details, WorktreePanelNavigator.MoveNext(fullContext));
        Assert.AreEqual(PanelId.Logs, WorktreePanelNavigator.MovePrevious(fullContext));
        Assert.AreEqual(PanelId.Instances, WorktreePanelNavigator.MoveNext(compactContext));
    }

    [TestMethod]
    public void TerminalGuiKeyNormalizer_NormalizesGlobalGestures()
    {
        Assert.AreEqual("1", TerminalGuiKeyNormalizer.Normalize(Key.D1));
        Assert.AreEqual("Tab", TerminalGuiKeyNormalizer.Normalize(Key.Tab));
        Assert.AreEqual("Shift+Tab", TerminalGuiKeyNormalizer.Normalize(Key.Tab.WithShift));
        Assert.AreEqual("?", TerminalGuiKeyNormalizer.Normalize((Key)'?'));
        Assert.AreEqual(":", TerminalGuiKeyNormalizer.Normalize((Key)':'));
    }

    [TestMethod]
    public void WorktreeKeyboardRouter_WhenGlobalGesturesAreUsed_ReturnsGlobalCommands()
    {
        var router = new WorktreeKeyboardRouter(new CommandCatalog());
        var context = new PanelContext(PanelId.Instances, true, true, true, true, false, false);

        Assert.IsTrue(router.TryRoute("1", context, out var focusInstances));
        Assert.AreEqual(WorktreeCommand.FocusInstancesPanel, focusInstances);

        Assert.IsTrue(router.TryRoute("Tab", context, out var nextPanel));
        Assert.AreEqual(WorktreeCommand.FocusNextPanel, nextPanel);

        Assert.IsTrue(router.TryRoute("Shift+Tab", context, out var previousPanel));
        Assert.AreEqual(WorktreeCommand.FocusPreviousPanel, previousPanel);

        Assert.IsTrue(router.TryRoute("?", context, out var help));
        Assert.AreEqual(WorktreeCommand.ShowHelp, help);

        Assert.IsTrue(router.TryRoute(":", context, out var palette));
        Assert.AreEqual(WorktreeCommand.ShowCommandPalette, palette);
    }

    [TestMethod]
    public void WorktreeKeyboardRouter_WhenPanelActionRequiresSelection_StillResolvesCommand()
    {
        var router = new WorktreeKeyboardRouter(new CommandCatalog());
        var noSelection = new PanelContext(PanelId.Instances, false, false, false, false, false, false);

        Assert.IsTrue(router.TryRoute("s", noSelection, out var command));
        Assert.AreEqual(WorktreeCommand.Start, command);
    }

    [TestMethod]
    public void WorktreeKeyboardRouter_WhenCIsPressed_UsesPanelSpecificCommand()
    {
        var router = new WorktreeKeyboardRouter(new CommandCatalog());
        var instancesContext = new PanelContext(PanelId.Instances, true, true, false, false, false, false);
        var detailsContext = new PanelContext(PanelId.Details, true, true, false, false, false, false);

        Assert.IsTrue(router.TryRoute("c", instancesContext, out var createCommand));
        Assert.AreEqual(WorktreeCommand.Create, createCommand);
    }

    [TestMethod]
    public void HelpAndFooterAndPalette_StayInCommandParity()
    {
        var catalog = new CommandCatalog();
        var footerPresenter = new FooterPresenter(catalog);
        var helpPresenter = new HelpPresenter(footerPresenter);
        var palettePresenter = new CommandPalettePresenter(catalog);
        var context = new PanelContext(PanelId.Details, true, true, true, true, false, false);

        var footer = footerPresenter.Build(context);
        var help = helpPresenter.Build(context);
        var palette = palettePresenter.Build(context, filter: null, selectedIndex: 0);

        var footerCommands = footer.GlobalShortcuts.Concat(footer.LocalShortcuts).Select(x => x.Command).OrderBy(x => x).ToArray();
        var helpCommands = help.Sections.SelectMany(section => section.Shortcuts).Select(x => x.Command).OrderBy(x => x).ToArray();
        var paletteCommands = palette.Entries.Select(x => x.Command).OrderBy(x => x).ToArray();

        // Help is derived from the footer, so they stay in sync
        CollectionAssert.AreEqual(footerCommands, helpCommands);
        // Footer (and help) is a curated subset of the full command palette
        Assert.IsTrue(footerCommands.All(cmd => paletteCommands.Contains(cmd)));
    }

    [TestMethod]
    public void ProcessesPanel_WhenProcessIsSelected_KeepsFooterHelpRouterAndPlannerInParity()
    {
        var catalog = new CommandCatalog();
        var footerPresenter = new FooterPresenter(catalog);
        var helpPresenter = new HelpPresenter(footerPresenter);
        var router = new WorktreeKeyboardRouter(catalog);
        var planner = new CommandPlanner(catalog);
        var context = new PanelContext(PanelId.Processes, true, true, true, true, false, false);

        var footer = footerPresenter.Build(context);
        var help = helpPresenter.Build(context);
        var processCommands = footer.LocalShortcuts.Select(shortcut => shortcut.Command).OrderBy(command => command).ToArray();
        var helpCommands = help.Sections.Single(section => section.Title == "PROCESSES PANEL")
            .Shortcuts
            .Select(shortcut => shortcut.Command)
            .OrderBy(command => command)
            .ToArray();

        CollectionAssert.AreEqual(
            new[]
            {
                WorktreeCommand.StartProcess,
                WorktreeCommand.RestartProcess,
                WorktreeCommand.StopProcess,
                WorktreeCommand.CycleLogs,
            },
            processCommands);
        CollectionAssert.AreEqual(processCommands, helpCommands);

        Assert.IsTrue(router.TryRoute("s", context, out var startCommand));
        Assert.AreEqual(WorktreeCommand.StartProcess, startCommand);
        Assert.IsTrue(router.TryRoute("x", context, out var stopCommand));
        Assert.AreEqual(WorktreeCommand.StopProcess, stopCommand);
        Assert.IsTrue(router.TryRoute("p", context, out var restartCommand));
        Assert.AreEqual(WorktreeCommand.RestartProcess, restartCommand);
        Assert.IsTrue(router.TryRoute("l", context, out var cycleLogsCommand));
        Assert.AreEqual(WorktreeCommand.CycleLogs, cycleLogsCommand);

        Assert.IsFalse(planner.Plan(startCommand, context).IsEnabled);
        Assert.AreEqual(CommandExecutionKind.StopProcess, planner.Plan(stopCommand, context).Kind);
        Assert.AreEqual(CommandExecutionKind.RestartProcess, planner.Plan(restartCommand, context).Kind);
        Assert.AreEqual(CommandExecutionKind.CycleLogs, planner.Plan(cycleLogsCommand, context).Kind);
    }

    [TestMethod]
    public void CommandPalettePresenter_WhenFilterHasNoMatches_ShowsEmptyDescription()
    {
        var presenter = new CommandPalettePresenter(new CommandCatalog());
        var context = new PanelContext(PanelId.Details, true, true, true, true, false, false);

        var viewModel = presenter.Build(context, "not-a-real-command", 0);

        Assert.AreEqual(-1, viewModel.SelectedIndex);
        Assert.AreEqual("No commands match the current filter.", viewModel.DescriptionText);
    }

    [TestMethod]
    public void CommandPlanner_UsesContextToDisableUnsafeActions()
    {
        var planner = new CommandPlanner(new CommandCatalog());

        var noSelection = planner.Plan(WorktreeCommand.Start, new PanelContext(PanelId.Instances, true, false, false, false, false, false));
        var stoppedProcessStart = planner.Plan(WorktreeCommand.StartProcess, new PanelContext(PanelId.Processes, true, true, true, false, false, false));
        var noProcess = planner.Plan(WorktreeCommand.StopProcess, new PanelContext(PanelId.Processes, true, true, false, false, false, false));
        var busyRefresh = planner.Plan(WorktreeCommand.Refresh, new PanelContext(PanelId.Instances, true, true, false, false, true, false));
        var nextPanel = planner.Plan(WorktreeCommand.FocusNextPanel, new PanelContext(PanelId.Instances, true, true, false, false, false, false));

        Assert.IsFalse(noSelection.IsEnabled);
        Assert.AreEqual(CommandExecutionKind.None, noSelection.Kind);
        Assert.IsTrue(stoppedProcessStart.IsEnabled);
        Assert.AreEqual(CommandExecutionKind.StartProcess, stoppedProcessStart.Kind);
        Assert.IsFalse(noProcess.IsEnabled);
        Assert.AreEqual(CommandExecutionKind.None, noProcess.Kind);
        Assert.IsFalse(busyRefresh.IsEnabled);
        Assert.AreEqual(CommandExecutionKind.None, busyRefresh.Kind);
        Assert.IsTrue(nextPanel.IsEnabled);
        Assert.AreEqual(CommandExecutionKind.FocusPanel, nextPanel.Kind);
        Assert.AreEqual(PanelId.Details, nextPanel.TargetPanel);
    }

    [TestMethod]
    public void ProcessesPanel_WhenStoppedProcessSlotIsSelected_EnablesStartButDisablesStopAndRestart()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = new PanelContext(PanelId.Processes, true, true, true, false, false, false);

        Assert.IsTrue(catalog.IsEnabled(WorktreeCommand.StartProcess, context));
        Assert.IsFalse(catalog.IsEnabled(WorktreeCommand.StopProcess, context));
        Assert.IsFalse(catalog.IsEnabled(WorktreeCommand.RestartProcess, context));
        Assert.IsTrue(catalog.IsEnabled(WorktreeCommand.CycleLogs, context));
        Assert.IsFalse(catalog.IsEnabled(WorktreeCommand.InspectLog, context));
        Assert.AreEqual(CommandExecutionKind.StartProcess, planner.Plan(WorktreeCommand.StartProcess, context).Kind);
    }

    [TestMethod]
    public void ShellLayoutPlanner_WhenCompactNormalizesLogPanelSelection()
    {
        var compact = ShellLayoutPlanner.Build(120, PanelId.Logs);
        var full = ShellLayoutPlanner.Build(180, PanelId.Logs);

        Assert.IsTrue(compact.IsCompact);
        Assert.AreEqual(PanelId.Details, compact.ActivePanel);
        Assert.IsFalse(compact.ShowLogsPanel);
        Assert.AreEqual(PanelId.Logs, full.ActivePanel);
        Assert.IsTrue(full.ShowLogsPanel);
    }
}
