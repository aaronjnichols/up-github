using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class InteractionTests : WorktreeManagerTestBase
{
    #region PanelContext Tests

    [TestMethod]
    public void PanelContext_FromState_WithNoInstances_HasCorrectFlags()
    {
        var state = CreateDashboardState([]);
        var context = PanelContext.FromState(state, PanelId.Instances, isCompact: false);

        Assert.IsFalse(context.HasManagedInstances);
        Assert.IsFalse(context.HasSelectedInstance);
        Assert.IsFalse(context.HasSelectedProcessSlot);
        Assert.IsFalse(context.HasRunningSelectedProcess);
        Assert.IsFalse(context.IsBusy);
        Assert.IsFalse(context.IsCompact);
    }

    [TestMethod]
    public void PanelContext_FromState_WithInstances_HasManagedInstancesFlag()
    {
        var instances = new[] { CreateInstanceRecord("inst-1", "feature/one") };
        var state = CreateDashboardState(instances);
        var context = PanelContext.FromState(state, PanelId.Instances, isCompact: false);

        Assert.IsTrue(context.HasManagedInstances);
    }

    [TestMethod]
    public void PanelContext_FromState_WithSelectedInstance_HasSelectionFlags()
    {
        var instances = new[] { CreateInstanceRecord("inst-1", "feature/one") };
        var state = CreateDashboardState(instances, selectedIndex: 0);
        var context = PanelContext.FromState(state, PanelId.Instances, isCompact: false);

        Assert.IsTrue(context.HasSelectedInstance);
    }

    [TestMethod]
    public void PanelContext_FromState_WithSelectedProcess_HasProcessFlags()
    {
        var processes = new[] { CreateProcessRecord(ProcessKind.WebApi, 1234) };
        var instances = new[] { CreateInstanceRecord("inst-1", "feature/one", processes: processes) };
        var state = CreateDashboardState(instances, selectedIndex: 0);
        state.SelectProcessByIndex(1);
        var context = PanelContext.FromState(state, PanelId.Instances, isCompact: false);

        Assert.IsTrue(context.HasSelectedProcessSlot);
        Assert.IsTrue(context.HasRunningSelectedProcess);
    }

    [TestMethod]
    public void PanelContext_FromState_WhenBusy_HasBusyFlag()
    {
        var state = CreateDashboardState([]);
        state.BeginBusy("Working...");
        var context = PanelContext.FromState(state, PanelId.Instances, isCompact: false);

        Assert.IsTrue(context.IsBusy);
    }

    [TestMethod]
    public void PanelContext_FromState_WhenCompact_HasCompactFlag()
    {
        var state = CreateDashboardState([]);
        var context = PanelContext.FromState(state, PanelId.Instances, isCompact: true);

        Assert.IsTrue(context.IsCompact);
    }

    [TestMethod]
    public void PanelContext_VisiblePanels_WhenNotCompact_IncludesAllPanels()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        CollectionAssert.AreEqual(
            new[] { PanelId.Instances, PanelId.Details, PanelId.Processes, PanelId.Logs },
            context.VisiblePanels.ToArray());
    }

    [TestMethod]
    public void PanelContext_VisiblePanels_WhenCompact_ExcludesLogsPanel()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, true);

        CollectionAssert.AreEqual(
            new[] { PanelId.Instances, PanelId.Details, PanelId.Processes },
            context.VisiblePanels.ToArray());
    }

    #endregion

    #region WorktreePanelNavigator Tests

    [TestMethod]
    public void GetVisiblePanels_ReturnsContextVisiblePanels()
    {
        var context = new PanelContext(PanelId.Instances, true, false, false, false, false, false);

        var panels = WorktreePanelNavigator.GetVisiblePanels(context);

        CollectionAssert.AreEqual(context.VisiblePanels.ToArray(), panels.ToArray());
    }

    [TestMethod]
    public void MoveNext_FromInstances_ReturnsDetails()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        var next = WorktreePanelNavigator.MoveNext(context);

        Assert.AreEqual(PanelId.Details, next);
    }

    [TestMethod]
    public void MoveNext_FromLogs_ReturnsInstances()
    {
        var context = new PanelContext(PanelId.Logs, true, true, false, false, false, false);

        var next = WorktreePanelNavigator.MoveNext(context);

        Assert.AreEqual(PanelId.Instances, next);
    }

    [TestMethod]
    public void MoveNext_WhenActivePanelNotVisible_ReturnsFirstVisible()
    {
        var context = new PanelContext(PanelId.Logs, true, true, false, false, false, true);

        var next = WorktreePanelNavigator.MoveNext(context);

        Assert.AreEqual(PanelId.Instances, next);
    }

    [TestMethod]
    public void MovePrevious_FromDetails_ReturnsInstances()
    {
        var context = new PanelContext(PanelId.Details, true, true, false, false, false, false);

        var previous = WorktreePanelNavigator.MovePrevious(context);

        Assert.AreEqual(PanelId.Instances, previous);
    }

    [TestMethod]
    public void MovePrevious_FromInstances_ReturnsLogs()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        var previous = WorktreePanelNavigator.MovePrevious(context);

        Assert.AreEqual(PanelId.Logs, previous);
    }

    [TestMethod]
    public void MovePrevious_WhenActivePanelNotVisible_ReturnsLastVisible()
    {
        var context = new PanelContext(PanelId.Logs, true, true, false, false, false, true);

        var previous = WorktreePanelNavigator.MovePrevious(context);

        Assert.AreEqual(PanelId.Processes, previous);
    }

    [TestMethod]
    public void TryGetPanel_WithValidNumber_ReturnsTrueAndPanel()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        var result = WorktreePanelNavigator.TryGetPanel("1", context, out var panelId);

        Assert.IsTrue(result);
        Assert.AreEqual(PanelId.Instances, panelId);
    }

    [TestMethod]
    public void TryGetPanel_WithDifferentValidNumbers_ReturnsCorrectPanels()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("2", context, out var p2));
        Assert.AreEqual(PanelId.Details, p2);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("3", context, out var p3));
        Assert.AreEqual(PanelId.Processes, p3);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("4", context, out var p4));
        Assert.AreEqual(PanelId.Logs, p4);
    }

    [TestMethod]
    public void TryGetPanel_WithInvalidNumber_ReturnsFalse()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        var result = WorktreePanelNavigator.TryGetPanel("5", context, out var panelId);

        Assert.IsFalse(result);
        Assert.AreEqual((PanelId)0, panelId);
    }

    [TestMethod]
    public void TryGetPanel_WithNonNumeric_ReturnsFalse()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        var result = WorktreePanelNavigator.TryGetPanel("abc", context, out _);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void TryGetPanel_WhenPanelNotVisible_ReturnsFalse()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, true);

        var result = WorktreePanelNavigator.TryGetPanel("4", context, out _);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void TryGetPanel_WithWhitespace_NormalizesInput()
    {
        var context = new PanelContext(PanelId.Instances, true, true, false, false, false, false);

        var result = WorktreePanelNavigator.TryGetPanel("  1  ", context, out var panelId);

        Assert.IsTrue(result);
        Assert.AreEqual(PanelId.Instances, panelId);
    }

    [TestMethod]
    public void GetDisplayName_ReturnsCorrectNames()
    {
        Assert.AreEqual("Instances", WorktreePanelNavigator.GetDisplayName(PanelId.Instances));
        Assert.AreEqual("Details", WorktreePanelNavigator.GetDisplayName(PanelId.Details));
        Assert.AreEqual("Processes", WorktreePanelNavigator.GetDisplayName(PanelId.Processes));
        Assert.AreEqual("Logs", WorktreePanelNavigator.GetDisplayName(PanelId.Logs));
    }

    [TestMethod]
    public void GetDisplayName_WithUnknownValue_ReturnsToString()
    {
        Assert.AreEqual("99", WorktreePanelNavigator.GetDisplayName((PanelId)99));
    }

    #endregion

    #region CommandCatalog Tests

    [TestMethod]
    public void TryResolve_WithTab_ReturnsFocusNextPanel()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var result = catalog.TryResolve("Tab", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.FocusNextPanel, command);
    }

    [TestMethod]
    public void TryResolve_WithShiftTab_ReturnsFocusPreviousPanel()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var result = catalog.TryResolve("Shift+Tab", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.FocusPreviousPanel, command);
    }

    [TestMethod]
    public void TryResolve_WithPanelNumber_ReturnsFocusThatPanel()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        Assert.IsTrue(catalog.TryResolve("1", context, out var c1));
        Assert.AreEqual(WorktreeCommand.FocusInstancesPanel, c1);

        Assert.IsTrue(catalog.TryResolve("2", context, out var c2));
        Assert.AreEqual(WorktreeCommand.FocusDetailsPanel, c2);

        Assert.IsTrue(catalog.TryResolve("3", context, out var c3));
        Assert.AreEqual(WorktreeCommand.FocusProcessesPanel, c3);

        Assert.IsTrue(catalog.TryResolve("4", context, out var c4));
        Assert.AreEqual(WorktreeCommand.FocusLogsPanel, c4);
    }

    [TestMethod]
    public void TryResolve_WithInvalidInput_ReturnsFalse()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var result = catalog.TryResolve("invalid", context, out _);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void TryResolve_GlobalCommand_ReturnsTrueInAnyPanel()
    {
        var catalog = new CommandCatalog();
        var instancesContext = CreatePanelContext(PanelId.Instances);
        var detailsContext = CreatePanelContext(PanelId.Details);
        var processesContext = CreatePanelContext(PanelId.Processes);
        var logsContext = CreatePanelContext(PanelId.Logs);

        Assert.IsTrue(catalog.TryResolve("r", instancesContext, out _));
        Assert.IsTrue(catalog.TryResolve("r", detailsContext, out _));
        Assert.IsTrue(catalog.TryResolve("r", processesContext, out _));
        Assert.IsTrue(catalog.TryResolve("r", logsContext, out _));
    }

    [TestMethod]
    public void TryResolve_PanelSpecificCommand_OnlyWorksInCorrectPanel()
    {
        var catalog = new CommandCatalog();
        var instancesContext = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);
        var detailsContext = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        var resultCreate = catalog.TryResolve("c", instancesContext, out _);
        var resultCreateInDetails = catalog.TryResolve("c", detailsContext, out _);

        Assert.IsTrue(resultCreate);
        Assert.IsFalse(resultCreateInDetails);
    }

    [TestMethod]
    public void TryResolve_WithWhitespace_NormalizesInput()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var result = catalog.TryResolve("  R  ", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.Refresh, command);
    }

    [TestMethod]
    public void TryResolve_CaseInsensitive()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        Assert.IsTrue(catalog.TryResolve("R", context, out _));
        Assert.IsTrue(catalog.TryResolve("r", context, out _));
        Assert.IsTrue(catalog.TryResolve("Q", context, out _));
        Assert.IsTrue(catalog.TryResolve("q", context, out _));
    }

    [TestMethod]
    public void GetPaletteEntries_WithNoFilter_ReturnsAllEnabledCommands()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var entries = catalog.GetPaletteEntries(context);

        Assert.IsTrue(entries.Count > 0);
        Assert.IsTrue(entries.Any(e => e.Command == WorktreeCommand.Refresh));
        Assert.IsTrue(entries.Any(e => e.Command == WorktreeCommand.Create));
    }

    [TestMethod]
    public void GetPaletteEntries_WithFilter_FiltersByName()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var entries = catalog.GetPaletteEntries(context, "refresh");

        Assert.IsTrue(entries.All(e => e.Name.Contains("Refresh", StringComparison.OrdinalIgnoreCase) ||
                                       e.Description.Contains("refresh", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void GetPaletteEntries_WithFilter_FiltersByKeyText()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var entries = catalog.GetPaletteEntries(context, "r");

        Assert.IsTrue(entries.Any(e => e.KeyText.Contains("r", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void GetPaletteEntries_WithFilter_FiltersByScope()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var entries = catalog.GetPaletteEntries(context, "global");

        Assert.IsTrue(entries.All(e => e.Scope.Contains("global", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void GetPaletteEntries_DisabledCommands_AreMarkedDisabled()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: false, isBusy: true);

        var entries = catalog.GetPaletteEntries(context);

        var refreshEntry = entries.FirstOrDefault(e => e.Command == WorktreeCommand.Refresh);
        Assert.IsNotNull(refreshEntry);
        Assert.IsFalse(refreshEntry.IsEnabled);
    }

    [TestMethod]
    public void IsEnabled_WithDisabledCommand_ReturnsFalse()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: false, isBusy: true);

        var isEnabled = catalog.IsEnabled(WorktreeCommand.Refresh, context);

        Assert.IsFalse(isEnabled);
    }

    [TestMethod]
    public void IsEnabled_WithEnabledCommand_ReturnsTrue()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var isEnabled = catalog.IsEnabled(WorktreeCommand.Refresh, context);

        Assert.IsTrue(isEnabled);
    }

    [TestMethod]
    public void IsEnabled_WithUnknownCommand_ReturnsFalse()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var isEnabled = catalog.IsEnabled((WorktreeCommand)9999, context);

        Assert.IsFalse(isEnabled);
    }

    [TestMethod]
    public void NormalizeKeyToken_TrimsAndLowercases()
    {
        Assert.AreEqual("shift+tab", CommandCatalog.NormalizeKeyToken("  Shift+Tab  "));
        Assert.AreEqual("r", CommandCatalog.NormalizeKeyToken("R"));
        Assert.AreEqual("1", CommandCatalog.NormalizeKeyToken("  1 "));
    }

    [TestMethod]
    public void GetVisibleDefinitions_ReturnsOnlyVisibleCommands()
    {
        var catalog = new CommandCatalog();
        var context = CreatePanelContext(PanelId.Instances);

        var definitions = catalog.GetVisibleDefinitions(context);

        Assert.IsTrue(definitions.All(d => d.Scope.Equals("Global", StringComparison.OrdinalIgnoreCase) ||
                                           d.Scope.Equals("Instances", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void GetDefinitions_ReturnsAllCommandDefinitions()
    {
        var catalog = new CommandCatalog();

        var definitions = catalog.GetDefinitions();

        Assert.IsTrue(definitions.Count > 20);
    }

    #endregion

    #region CommandPlanner Tests

    [TestMethod]
    public void Plan_DisabledCommand_ReturnsNoneKind()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: true);

        var plan = planner.Plan(WorktreeCommand.Refresh, context);

        Assert.AreEqual(WorktreeCommand.Refresh, plan.Command);
        Assert.AreEqual(CommandExecutionKind.None, plan.Kind);
        Assert.IsFalse(plan.IsEnabled);
        Assert.IsNotNull(plan.DisabledReason);
    }

    [TestMethod]
    public void Plan_FocusInstancesPanel_ReturnsFocusPanelWithInstances()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Details);

        var plan = planner.Plan(WorktreeCommand.FocusInstancesPanel, context);

        Assert.AreEqual(CommandExecutionKind.FocusPanel, plan.Kind);
        Assert.IsTrue(plan.IsEnabled);
        Assert.AreEqual(PanelId.Instances, plan.TargetPanel);
    }

    [TestMethod]
    public void Plan_FocusDetailsPanel_ReturnsFocusPanelWithDetails()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.FocusDetailsPanel, context);

        Assert.AreEqual(CommandExecutionKind.FocusPanel, plan.Kind);
        Assert.AreEqual(PanelId.Details, plan.TargetPanel);
    }

    [TestMethod]
    public void Plan_FocusProcessesPanel_ReturnsFocusPanelWithProcesses()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.FocusProcessesPanel, context);

        Assert.AreEqual(CommandExecutionKind.FocusPanel, plan.Kind);
        Assert.AreEqual(PanelId.Processes, plan.TargetPanel);
    }

    [TestMethod]
    public void Plan_FocusLogsPanel_ReturnsFocusPanelWithLogs()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.FocusLogsPanel, context);

        Assert.AreEqual(CommandExecutionKind.FocusPanel, plan.Kind);
        Assert.AreEqual(PanelId.Logs, plan.TargetPanel);
    }

    [TestMethod]
    public void Plan_FocusNextPanel_ReturnsFocusPanelWithNextPanel()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.FocusNextPanel, context);

        Assert.AreEqual(CommandExecutionKind.FocusPanel, plan.Kind);
        Assert.AreEqual(PanelId.Details, plan.TargetPanel);
    }

    [TestMethod]
    public void Plan_FocusPreviousPanel_ReturnsFocusPanelWithPreviousPanel()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Details);

        var plan = planner.Plan(WorktreeCommand.FocusPreviousPanel, context);

        Assert.AreEqual(CommandExecutionKind.FocusPanel, plan.Kind);
        Assert.AreEqual(PanelId.Instances, plan.TargetPanel);
    }

    [TestMethod]
    public void Plan_ShowCommandPalette_ReturnsShowCommandPalette()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.ShowCommandPalette, context);

        Assert.AreEqual(CommandExecutionKind.ShowCommandPalette, plan.Kind);
    }

    [TestMethod]
    public void Plan_ShowHelp_ReturnsShowHelp()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.ShowHelp, context);

        Assert.AreEqual(CommandExecutionKind.ShowHelp, plan.Kind);
    }

    [TestMethod]
    public void Plan_Refresh_ReturnsRefresh()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Refresh, context);

        Assert.AreEqual(CommandExecutionKind.Refresh, plan.Kind);
    }

    [TestMethod]
    public void Plan_Quit_ReturnsQuit()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.Quit, context);

        Assert.AreEqual(CommandExecutionKind.Quit, plan.Kind);
    }

    [TestMethod]
    public void Plan_Create_ReturnsShowCreateDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Create, context);

        Assert.AreEqual(CommandExecutionKind.ShowCreateDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_Adopt_ReturnsShowAdoptDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Adopt, context);

        Assert.AreEqual(CommandExecutionKind.ShowAdoptDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_Start_ReturnsShowStartDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Start, context);

        Assert.AreEqual(CommandExecutionKind.ShowStartDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_Stop_ReturnsShowStopDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Stop, context);

        Assert.AreEqual(CommandExecutionKind.ShowStopDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_Remove_ReturnsShowRemoveDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Remove, context);

        Assert.AreEqual(CommandExecutionKind.ShowRemoveDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_StartProcess_ReturnsStartProcess()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Processes, hasSelectedProcessSlot: true, hasRunningSelectedProcess: false, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.StartProcess, context);

        Assert.AreEqual(CommandExecutionKind.StartProcess, plan.Kind);
    }

    [TestMethod]
    public void Plan_RestartProcess_ReturnsRestartProcess()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.RestartProcess, context);

        Assert.AreEqual(CommandExecutionKind.RestartProcess, plan.Kind);
    }

    [TestMethod]
    public void Plan_StopProcess_ReturnsStopProcess()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.StopProcess, context);

        Assert.AreEqual(CommandExecutionKind.StopProcess, plan.Kind);
    }

    [TestMethod]
    public void Plan_FetchPull_ReturnsExecuteFetchPull()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.FetchPull, context);

        Assert.AreEqual(CommandExecutionKind.ExecuteFetchPull, plan.Kind);
    }

    [TestMethod]
    public void Plan_RebuildDatabase_ReturnsShowRebuildDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.RebuildDatabase, context);

        Assert.AreEqual(CommandExecutionKind.ShowRebuildDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_CycleLogs_ReturnsCycleLogs()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Processes, hasSelectedProcessSlot: true);

        var plan = planner.Plan(WorktreeCommand.CycleLogs, context);

        Assert.AreEqual(CommandExecutionKind.CycleLogs, plan.Kind);
    }

    [TestMethod]
    public void Plan_Open_ReturnsShowOpenDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Open, context);

        Assert.AreEqual(CommandExecutionKind.ShowOpenDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_Doctor_ReturnsShowDoctorDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Details, isBusy: false);

        var plan = planner.Plan(WorktreeCommand.Doctor, context);

        Assert.AreEqual(CommandExecutionKind.ShowDoctorDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_Themes_ReturnsShowThemesDialog()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan(WorktreeCommand.Themes, context);

        Assert.AreEqual(CommandExecutionKind.ShowThemesDialog, plan.Kind);
    }

    [TestMethod]
    public void Plan_InspectLog_ReturnsShowLogInspector()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Logs, hasRunningSelectedProcess: true);

        var plan = planner.Plan(WorktreeCommand.InspectLog, context);

        Assert.AreEqual(CommandExecutionKind.ShowLogInspector, plan.Kind);
    }

    [TestMethod]
    public void Plan_UnknownCommand_ReturnsNoneWithDisabled()
    {
        var catalog = new CommandCatalog();
        var planner = new CommandPlanner(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var plan = planner.Plan((WorktreeCommand)9999, context);

        Assert.AreEqual(CommandExecutionKind.None, plan.Kind);
        Assert.IsFalse(plan.IsEnabled);
        Assert.IsNotNull(plan.DisabledReason);
    }

    #endregion

    #region FooterPresenter Tests

    [TestMethod]
    public void Build_ReturnsGlobalShortcuts()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var shortcuts = footer.Build(context);

        Assert.IsTrue(shortcuts.GlobalShortcuts.Count > 0);
        Assert.IsTrue(shortcuts.GlobalShortcuts.Any(s => s.Command == WorktreeCommand.Refresh));
        Assert.IsTrue(shortcuts.GlobalShortcuts.Any(s => s.Command == WorktreeCommand.Quit));
        Assert.IsTrue(shortcuts.GlobalShortcuts.Any(s => s.Command == WorktreeCommand.ShowCommandPalette));
    }

    [TestMethod]
    public void Build_ReturnsLocalShortcuts_ForInstancesPanel()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var shortcuts = footer.Build(context);

        Assert.IsTrue(shortcuts.LocalShortcuts.Count > 0);
        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.Create));
        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.Start));
        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.Stop));
    }

    [TestMethod]
    public void Build_ReturnsLocalShortcuts_ForDetailsPanel()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        var shortcuts = footer.Build(context);

        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.Open));
    }

    [TestMethod]
    public void Build_ReturnsLocalShortcuts_ForProcessesPanel()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: true, hasSelectedProcessSlot: true, isBusy: false);

        var shortcuts = footer.Build(context);

        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.StartProcess));
        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.StopProcess));
        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.RestartProcess));
        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.CycleLogs));
    }

    [TestMethod]
    public void Build_ReturnsLocalShortcuts_ForLogsPanel()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Logs, hasRunningSelectedProcess: true);

        var shortcuts = footer.Build(context);

        Assert.IsTrue(shortcuts.LocalShortcuts.Any(s => s.Command == WorktreeCommand.InspectLog));
    }

    [TestMethod]
    public void Build_DisabledCommands_MarkedAsDisabled()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: false, isBusy: true);

        var shortcuts = footer.Build(context);

        var refreshShortcut = shortcuts.GlobalShortcuts.FirstOrDefault(s => s.Command == WorktreeCommand.Refresh);
        Assert.IsNotNull(refreshShortcut);
        Assert.IsFalse(refreshShortcut.IsEnabled);
    }

    [TestMethod]
    public void Build_HasCorrectActivePanel()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Processes);

        var shortcuts = footer.Build(context);

        Assert.AreEqual(PanelId.Processes, shortcuts.ActivePanel);
    }

    [TestMethod]
    public void Build_GlobalShortcuts_MarkedAsGlobal()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var shortcuts = footer.Build(context);

        Assert.IsTrue(shortcuts.GlobalShortcuts.All(s => s.IsGlobal));
    }

    [TestMethod]
    public void Build_LocalShortcuts_NotMarkedAsGlobal()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var shortcuts = footer.Build(context);

        Assert.IsTrue(shortcuts.LocalShortcuts.All(s => !s.IsGlobal));
    }

    #endregion

    #region HelpPresenter Tests

    [TestMethod]
    public void Build_ReturnsHelpViewModel()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var help = new HelpPresenter(footer);
        var context = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var viewModel = help.Build(context);

        Assert.AreEqual(2, viewModel.Sections.Count);
        Assert.AreEqual("GLOBAL", viewModel.Sections[0].Title);
        Assert.AreEqual("INSTANCES PANEL", viewModel.Sections[1].Title);
    }

    [TestMethod]
    public void Build_SectionsContainShortcuts()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var help = new HelpPresenter(footer);
        var context = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: true, hasSelectedProcessSlot: true, isBusy: false);

        var viewModel = help.Build(context);

        Assert.IsTrue(viewModel.Sections[0].Shortcuts.Count > 0);
        Assert.IsTrue(viewModel.Sections[1].Shortcuts.Count > 0);
    }

    [TestMethod]
    public void Build_Text_ContainsShortcuts()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var help = new HelpPresenter(footer);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var viewModel = help.Build(context);

        StringAssert.Contains(viewModel.Text, "GLOBAL");
        StringAssert.Contains(viewModel.Text, "Refresh");
    }

    [TestMethod]
    public void Build_DisabledShortcuts_IncludeUnavailableLabel()
    {
        var catalog = new CommandCatalog();
        var footer = new FooterPresenter(catalog);
        var help = new HelpPresenter(footer);
        var context = CreatePanelContext(PanelId.Instances, isBusy: true);

        var viewModel = help.Build(context);

        StringAssert.Contains(viewModel.Text, "(Unavailable)");
    }

    #endregion

    #region CommandPalettePresenter Tests

    [TestMethod]
    public void Build_WithNoFilter_ReturnsAllEntries()
    {
        var catalog = new CommandCatalog();
        var palette = new CommandPalettePresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var viewModel = palette.Build(context, null, 0);

        Assert.IsTrue(viewModel.Entries.Count > 0);
        Assert.IsTrue(viewModel.SelectedIndex >= 0);
    }

    [TestMethod]
    public void Build_WithEmptyEntries_SelectedIndexIsMinusOne()
    {
        var catalog = new CommandCatalog();
        var palette = new CommandPalettePresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var viewModel = palette.Build(context, "xyznonexistent", 0);

        Assert.AreEqual(0, viewModel.Entries.Count);
        Assert.AreEqual(-1, viewModel.SelectedIndex);
    }

    [TestMethod]
    public void Build_WithSelectedIndex_ClampsToValidRange()
    {
        var catalog = new CommandCatalog();
        var palette = new CommandPalettePresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var viewModel = palette.Build(context, null, 100);

        Assert.AreEqual(viewModel.Entries.Count - 1, viewModel.SelectedIndex);
    }

    [TestMethod]
    public void Build_DescriptionText_ContainsEntryInfo()
    {
        var catalog = new CommandCatalog();
        var palette = new CommandPalettePresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var viewModel = palette.Build(context, "refresh", 0);

        StringAssert.Contains(viewModel.DescriptionText, viewModel.Entries[0].Name);
        StringAssert.Contains(viewModel.DescriptionText, viewModel.Entries[0].Description);
    }

    [TestMethod]
    public void Build_WithNoMatchingEntries_ShowsNoCommandsMessage()
    {
        var catalog = new CommandCatalog();
        var palette = new CommandPalettePresenter(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var viewModel = palette.Build(context, "xyznonexistent", 0);

        Assert.AreEqual("No commands match the current filter.", viewModel.DescriptionText);
    }

    #endregion

    #region PanelTitlePresenter Tests

    [TestMethod]
    public void Build_WithInstancesPanelActive_HighlightsInstances()
    {
        var presenter = new PanelTitlePresenter();
        var context = CreatePanelContext(PanelId.Instances);

        var viewModel = presenter.Build(context);

        Assert.IsTrue(viewModel.InstancesTitle.StartsWith("▸"));
        Assert.IsTrue(viewModel.DetailsTitle.StartsWith(" "));
        Assert.IsTrue(viewModel.ProcessesTitle.StartsWith(" "));
        Assert.IsTrue(viewModel.LogsTitle.StartsWith(" "));
    }

    [TestMethod]
    public void Build_WithDetailsPanelActive_HighlightsDetails()
    {
        var presenter = new PanelTitlePresenter();
        var context = CreatePanelContext(PanelId.Details);

        var viewModel = presenter.Build(context);

        Assert.IsTrue(viewModel.InstancesTitle.StartsWith(" "));
        Assert.IsTrue(viewModel.DetailsTitle.StartsWith("▸"));
        Assert.IsTrue(viewModel.ProcessesTitle.StartsWith(" "));
    }

    [TestMethod]
    public void Build_WithProcessesPanelActive_HighlightsProcesses()
    {
        var presenter = new PanelTitlePresenter();
        var context = CreatePanelContext(PanelId.Processes);

        var viewModel = presenter.Build(context);

        Assert.IsTrue(viewModel.ProcessesTitle.StartsWith("▸"));
    }

    [TestMethod]
    public void Build_WithLogsPanelActive_HighlightsLogs()
    {
        var presenter = new PanelTitlePresenter();
        var context = CreatePanelContext(PanelId.Logs);

        var viewModel = presenter.Build(context);

        Assert.IsTrue(viewModel.LogsTitle.StartsWith("▸"));
    }

    [TestMethod]
    public void Build_Titles_ContainPanelNumbers()
    {
        var presenter = new PanelTitlePresenter();
        var context = CreatePanelContext(PanelId.Instances);

        var viewModel = presenter.Build(context);

        StringAssert.Contains(viewModel.InstancesTitle, "[1]");
        StringAssert.Contains(viewModel.DetailsTitle, "[2]");
        StringAssert.Contains(viewModel.ProcessesTitle, "[3]");
        StringAssert.Contains(viewModel.LogsTitle, "[4]");
    }

    [TestMethod]
    public void Build_Titles_ContainPanelNames()
    {
        var presenter = new PanelTitlePresenter();
        var context = CreatePanelContext(PanelId.Instances);

        var viewModel = presenter.Build(context);

        StringAssert.Contains(viewModel.InstancesTitle, "Instances");
        StringAssert.Contains(viewModel.DetailsTitle, "Details");
        StringAssert.Contains(viewModel.ProcessesTitle, "Processes");
        StringAssert.Contains(viewModel.LogsTitle, "Logs");
    }

    [TestMethod]
    public void Build_WhenCompact_LogsUsesDefaultTitle()
    {
        var presenter = new PanelTitlePresenter();
        var context = new PanelContext(PanelId.Instances, true, false, false, false, false, true);

        var viewModel = presenter.Build(context);

        Assert.AreEqual("  [4] Logs", viewModel.LogsTitle);
    }

    #endregion

    #region SummaryPresenter Tests

    [TestMethod]
    public void Build_ReturnsSummaryViewModel()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardState([]);

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.IsNotNull(viewModel);
        Assert.AreEqual("▓▓▓ WORKTREE MANAGER", viewModel.BrandedTitle);
    }

    [TestMethod]
    public void Build_WithNoInstances_ShowsZeroCounts()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardState([]);

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("●0", viewModel.RunningCount);
        Assert.AreEqual("○0", viewModel.StoppedCount);
        Assert.AreEqual("", viewModel.MissingCount);
    }

    [TestMethod]
    public void Build_WithMixedInstances_ShowsCorrectCounts()
    {
        var presenter = new SummaryPresenter();
        var snapshots = new[]
        {
            CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running),
            CreateInstanceSnapshot("inst-2", "feature/two", RuntimeStatus.Stopped),
            CreateInstanceSnapshot("inst-3", "hotfix/bug", RuntimeStatus.MissingWorktree),
        };
        var state = CreateDashboardStateWithSnapshots(snapshots);

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("●1", viewModel.RunningCount);
        Assert.AreEqual("○1", viewModel.StoppedCount);
        Assert.AreEqual("✗1", viewModel.MissingCount);
    }

    [TestMethod]
    public void Build_WithNoMissingInstances_EmptyMissingCount()
    {
        var presenter = new SummaryPresenter();
        var snapshots = new[]
        {
            CreateInstanceSnapshot("inst-1", "feature/one", RuntimeStatus.Running),
            CreateInstanceSnapshot("inst-2", "feature/two", RuntimeStatus.Running),
        };
        var state = CreateDashboardStateWithSnapshots(snapshots);

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("", viewModel.MissingCount);
    }

    [TestMethod]
    public void Build_WithNoSnapshotApplied_ShowsNeverRefreshed()
    {
        var presenter = new SummaryPresenter();
        var state = new WorktreeDashboardState();

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("never refreshed", viewModel.RefreshTime);
    }

    [TestMethod]
    public void Build_WithRecentRefresh_ShowsJustNow()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardStateWithTimestamp([], DateTimeOffset.UtcNow.AddSeconds(-5));

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("refreshed just now", viewModel.RefreshTime);
    }

    [TestMethod]
    public void Build_WithRefreshMinutesAgo_ShowsMinutes()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardStateWithTimestamp([], DateTimeOffset.UtcNow.AddMinutes(-5));

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("refreshed 5 mins ago", viewModel.RefreshTime);
    }

    [TestMethod]
    public void Build_WithRefreshOneMinuteAgo_ShowsSingular()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardStateWithTimestamp([], DateTimeOffset.UtcNow.AddSeconds(-90));

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("refreshed 1 min ago", viewModel.RefreshTime);
    }

    [TestMethod]
    public void Build_WithRefreshHoursAgo_ShowsHours()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardStateWithTimestamp([], DateTimeOffset.UtcNow.AddHours(-3));

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("refreshed 3 hours ago", viewModel.RefreshTime);
    }

    [TestMethod]
    public void Build_WithRefreshOneHourAgo_ShowsSingular()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardStateWithTimestamp([], DateTimeOffset.UtcNow.AddMinutes(-90));

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("refreshed 1 hour ago", viewModel.RefreshTime);
    }

    [TestMethod]
    public void Build_WithRefreshDaysAgo_ShowsDays()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardStateWithTimestamp([], DateTimeOffset.UtcNow.AddDays(-2));

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("refreshed 2 days ago", viewModel.RefreshTime);
    }

    [TestMethod]
    public void Build_ContainsRepoAndStatePaths()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardState([]);

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("C:\\repo", viewModel.RepoPath);
        Assert.AreEqual("C:\\state", viewModel.StatePath);
    }

    [TestMethod]
    public void Build_HasCorrectEmojiLabels()
    {
        var presenter = new SummaryPresenter();
        var state = CreateDashboardState([]);

        var viewModel = presenter.Build(state, "C:\\repo", "C:\\state");

        Assert.AreEqual("📁", viewModel.RepoLabel);
        Assert.AreEqual("💾", viewModel.StateLabel);
    }

    #endregion

    #region ShellLayoutPlanner Tests

    [TestMethod]
    public void Build_WithWideScreen_IsNotCompact()
    {
        var state = ShellLayoutPlanner.Build(200, PanelId.Instances);

        Assert.IsFalse(state.IsCompact);
    }

    [TestMethod]
    public void Build_WithNarrowScreen_IsCompact()
    {
        var state = ShellLayoutPlanner.Build(100, PanelId.Instances);

        Assert.IsTrue(state.IsCompact);
    }

    [TestMethod]
    public void Build_WithExactThreshold_IsNotCompact()
    {
        var state = ShellLayoutPlanner.Build(145, PanelId.Instances);

        Assert.IsFalse(state.IsCompact);
    }

    [TestMethod]
    public void Build_WhenCompact_NormalizesLogsPanelToDetails()
    {
        var state = ShellLayoutPlanner.Build(100, PanelId.Logs);

        Assert.IsTrue(state.IsCompact);
        Assert.AreEqual(PanelId.Details, state.ActivePanel);
    }

    [TestMethod]
    public void Build_WhenNotCompact_KeepsLogsPanel()
    {
        var state = ShellLayoutPlanner.Build(200, PanelId.Logs);

        Assert.IsFalse(state.IsCompact);
        Assert.AreEqual(PanelId.Logs, state.ActivePanel);
    }

    [TestMethod]
    public void Build_WhenNotCompact_ShowsLogsPanel()
    {
        var state = ShellLayoutPlanner.Build(200, PanelId.Instances);

        Assert.IsTrue(state.ShowLogsPanel);
    }

    [TestMethod]
    public void Build_WhenCompact_HidesLogsPanel()
    {
        var state = ShellLayoutPlanner.Build(100, PanelId.Instances);

        Assert.IsFalse(state.ShowLogsPanel);
    }

    [TestMethod]
    public void Build_WhenCompact_HasZeroLogHeight()
    {
        var state = ShellLayoutPlanner.Build(100, PanelId.Instances);

        Assert.AreEqual(0, state.LogHeight);
    }

    [TestMethod]
    public void Build_WhenNotCompact_HasNonZeroLogHeight()
    {
        var state = ShellLayoutPlanner.Build(200, PanelId.Instances);

        Assert.AreEqual(10, state.LogHeight);
    }

    [TestMethod]
    public void Build_WhenCompact_HasSmallerInstancesWidth()
    {
        var compactState = ShellLayoutPlanner.Build(100, PanelId.Instances);
        var wideState = ShellLayoutPlanner.Build(200, PanelId.Instances);

        Assert.AreEqual(32, compactState.InstancesWidth);
        Assert.AreEqual(36, wideState.InstancesWidth);
    }

    #endregion

    #region Helper Methods

    private static PanelContext CreatePanelContext(
        PanelId activePanel,
        bool hasManagedInstances = true,
        bool hasSelectedInstance = false,
        bool hasSelectedProcessSlot = false,
        bool hasRunningSelectedProcess = false,
        bool isBusy = false,
        bool isCompact = false)
    {
        return new PanelContext(
            activePanel,
            hasManagedInstances,
            hasSelectedInstance,
            hasSelectedProcessSlot,
            hasRunningSelectedProcess,
            isBusy,
            isCompact);
    }

    private static WorktreeDashboardState CreateDashboardState(
        IReadOnlyList<ManagedInstanceRecord> instances,
        int selectedIndex = -1)
    {
        var instanceSnapshots = instances.Select(r =>
            new InstanceSnapshot(r, new GitStatusSnapshot(r.LocalBranch, $"origin/{r.LocalBranch}", 0, 0, 0, 0, 0, false), RuntimeStatus.Stopped)).ToList();

        var snapshot = new DashboardSnapshot(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            instanceSnapshots,
            [],
            DateTimeOffset.UtcNow);

        var state = new WorktreeDashboardState();
        state.ApplySnapshot(snapshot);

        if (selectedIndex >= 0 && selectedIndex < instances.Count)
        {
            state.SelectInstanceByIndex(selectedIndex);
        }

        return state;
    }

    private static InstanceSnapshot CreateInstanceSnapshot(string id, string branch, RuntimeStatus status)
    {
        var record = CreateInstanceRecord(id, branch);
        var gitStatus = new GitStatusSnapshot(branch, $"origin/{branch}", 0, 0, 0, 0, 0, false);
        return new InstanceSnapshot(record, gitStatus, status);
    }

    private static WorktreeDashboardState CreateDashboardStateWithSnapshots(IReadOnlyList<InstanceSnapshot> snapshots, int selectedIndex = -1)
    {
        var snapshot = new DashboardSnapshot(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            snapshots,
            [],
            DateTimeOffset.UtcNow);

        var state = new WorktreeDashboardState();
        state.ApplySnapshot(snapshot);

        if (selectedIndex >= 0 && selectedIndex < snapshots.Count)
        {
            state.SelectInstanceByIndex(selectedIndex);
        }

        return state;
    }

    private static WorktreeDashboardState CreateDashboardStateWithTimestamp(IReadOnlyList<ManagedInstanceRecord> instances, DateTimeOffset timestamp)
    {
        var instanceSnapshots = instances.Select(r =>
            new InstanceSnapshot(r, new GitStatusSnapshot(r.LocalBranch, $"origin/{r.LocalBranch}", 0, 0, 0, 0, 0, false), RuntimeStatus.Stopped)).ToList();

        var snapshot = new DashboardSnapshot(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            instanceSnapshots,
            [],
            timestamp);

        var state = new WorktreeDashboardState();
        state.ApplySnapshot(snapshot);
        return state;
    }

    #endregion
}
