using Terminal.Gui;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class KeyboardRouterTests : WorktreeManagerTestBase
{
    #region TerminalGuiKeyNormalizer Tests

    [TestMethod]
    public void Normalize_TabKey_ReturnsTab()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.Tab);

        Assert.AreEqual("Tab", result);
    }

    [TestMethod]
    public void Normalize_ShiftTab_ReturnsShiftPlusTab()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.Tab.WithShift);

        Assert.AreEqual("Shift+Tab", result);
    }

    [TestMethod]
    public void Normalize_BackspaceWithShift_ReturnsShiftPlusTab()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.Backspace.WithShift);

        Assert.AreEqual("Shift+Tab", result);
    }

    [TestMethod]
    public void Normalize_EnterKey_ReturnsEnter()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.Enter);

        Assert.AreEqual("Enter", result);
    }

    [TestMethod]
    public void Normalize_D1Key_Returns1()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.D1);

        Assert.AreEqual("1", result);
    }

    [TestMethod]
    public void Normalize_D2Key_Returns2()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.D2);

        Assert.AreEqual("2", result);
    }

    [TestMethod]
    public void Normalize_D3Key_Returns3()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.D3);

        Assert.AreEqual("3", result);
    }

    [TestMethod]
    public void Normalize_D4Key_Returns4()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.D4);

        Assert.AreEqual("4", result);
    }

    [TestMethod]
    public void Normalize_LetterKey_ReturnsLowercase()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.A);

        Assert.AreEqual("a", result);
    }

    [TestMethod]
    public void Normalize_UppercaseLetterKey_ReturnsLowercase()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.A.WithShift);

        Assert.AreEqual("a", result);
    }

    [TestMethod]
    public void Normalize_CtrlLetterKey_ReturnsLowercase()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.A.WithCtrl);

        Assert.AreEqual("a", result);
    }

    [TestMethod]
    public void Normalize_AltLetterKey_ReturnsLowercase()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.A.WithAlt);

        Assert.AreEqual("a", result);
    }

    [TestMethod]
    public void Normalize_SpecialKeyColon_ReturnsColon()
    {
        var key = new Key(':');
        var result = TerminalGuiKeyNormalizer.Normalize(key);

        Assert.AreEqual(":", result);
    }

    [TestMethod]
    public void Normalize_SpecialKeyQuestion_ReturnsQuestion()
    {
        var key = new Key('?');
        var result = TerminalGuiKeyNormalizer.Normalize(key);

        Assert.AreEqual("?", result);
    }

    [TestMethod]
    public void Normalize_LowercaseR_ReturnsR()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.R);

        Assert.AreEqual("r", result);
    }

    [TestMethod]
    public void Normalize_LowercaseQ_ReturnsQ()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.Q);

        Assert.AreEqual("q", result);
    }

    [TestMethod]
    public void Normalize_LowercaseC_ReturnsC()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.C);

        Assert.AreEqual("c", result);
    }

    [TestMethod]
    public void Normalize_LowercaseS_ReturnsS()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.S);

        Assert.AreEqual("s", result);
    }

    [TestMethod]
    public void Normalize_LowercaseX_ReturnsX()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.X);

        Assert.AreEqual("x", result);
    }

    [TestMethod]
    public void Normalize_LowercaseM_ReturnsM()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.M);

        Assert.AreEqual("m", result);
    }

    [TestMethod]
    public void Normalize_LowercaseP_ReturnsP()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.P);

        Assert.AreEqual("p", result);
    }

    [TestMethod]
    public void Normalize_LowercaseF_ReturnsF()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.F);

        Assert.AreEqual("f", result);
    }

    [TestMethod]
    public void Normalize_LowercaseO_ReturnsO()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.O);

        Assert.AreEqual("o", result);
    }

    [TestMethod]
    public void Normalize_LowercaseB_ReturnsB()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.B);

        Assert.AreEqual("b", result);
    }

    [TestMethod]
    public void Normalize_LowercaseD_ReturnsD()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.D);

        Assert.AreEqual("d", result);
    }

    [TestMethod]
    public void Normalize_LowercaseT_ReturnsT()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.T);

        Assert.AreEqual("t", result);
    }

    [TestMethod]
    public void Normalize_LowercaseL_ReturnsL()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.L);

        Assert.AreEqual("l", result);
    }

    [TestMethod]
    public void Normalize_LowercaseA_ReturnsA()
    {
        var result = TerminalGuiKeyNormalizer.Normalize(Key.A);

        Assert.AreEqual("a", result);
    }

    [TestMethod]
    public void Normalize_ZeroValueKey_ReturnsEmpty()
    {
        var key = Key.Empty;
        var result = TerminalGuiKeyNormalizer.Normalize(key);

        Assert.AreEqual(string.Empty, result);
    }

    #endregion

    #region WorktreeKeyboardRouter Tests

    [TestMethod]
    public void TryRoute_WithValidKey_ReturnsTrueAndCommand()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var result = router.TryRoute("r", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.Refresh, command);
    }

    [TestMethod]
    public void TryRoute_WithInvalidKey_ReturnsFalse()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var result = router.TryRoute("invalid", context, out _);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void TryRoute_GlobalCommandInAnyPanel_ReturnsTrue()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var instancesContext = CreatePanelContext(PanelId.Instances, isBusy: false);
        var detailsContext = CreatePanelContext(PanelId.Details, isBusy: false);
        var processesContext = CreatePanelContext(PanelId.Processes, isBusy: false);

        Assert.IsTrue(router.TryRoute("r", instancesContext, out _));
        Assert.IsTrue(router.TryRoute("r", detailsContext, out _));
        Assert.IsTrue(router.TryRoute("r", processesContext, out _));
    }

    [TestMethod]
    public void TryRoute_PanelSpecificCommand_OnlyInCorrectPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var instancesContext = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);
        var detailsContext = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        var resultInInstances = router.TryRoute("s", instancesContext, out _);
        var resultInDetails = router.TryRoute("s", detailsContext, out _);

        Assert.IsTrue(resultInInstances);
        Assert.IsFalse(resultInDetails);
    }

    [TestMethod]
    public void TryRoute_DisabledCommand_ReturnsTrueButIsNotEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: true);

        var result = router.TryRoute("r", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.Refresh, command);
        // IsEnabled check is done separately via catalog.IsEnabled or CommandPlanner
        Assert.IsFalse(catalog.IsEnabled(command, context));
    }

    [TestMethod]
    public void TryRoute_NumericPanelKeys_WorkInAnyPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        Assert.IsTrue(router.TryRoute("1", context, out var c1));
        Assert.AreEqual(WorktreeCommand.FocusInstancesPanel, c1);

        Assert.IsTrue(router.TryRoute("2", context, out var c2));
        Assert.AreEqual(WorktreeCommand.FocusDetailsPanel, c2);

        Assert.IsTrue(router.TryRoute("3", context, out var c3));
        Assert.AreEqual(WorktreeCommand.FocusProcessesPanel, c3);

        Assert.IsTrue(router.TryRoute("4", context, out var c4));
        Assert.AreEqual(WorktreeCommand.FocusLogsPanel, c4);
    }

    [TestMethod]
    public void TryRoute_Tab_ReturnsFocusNextPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var result = router.TryRoute("tab", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.FocusNextPanel, command);
    }

    [TestMethod]
    public void TryRoute_ShiftTab_ReturnsFocusPreviousPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances);

        var result = router.TryRoute("shift+tab", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.FocusPreviousPanel, command);
    }

    [TestMethod]
    public void TryRoute_StartInstance_CommandFoundButRequiresSelectionToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutSelection = CreatePanelContext(PanelId.Instances, hasSelectedInstance: false, isBusy: false);
        var withSelection = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var withoutResult = router.TryRoute("s", withoutSelection, out var commandWithout);
        var withResult = router.TryRoute("s", withSelection, out var commandWith);

        // Command is found (visible in Instances panel) but may not be enabled
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);
        Assert.AreEqual(WorktreeCommand.Start, commandWithout);
        Assert.AreEqual(WorktreeCommand.Start, commandWith);

        // Check enabled state separately
        Assert.IsFalse(catalog.IsEnabled(commandWithout, withoutSelection));
        Assert.IsTrue(catalog.IsEnabled(commandWith, withSelection));
    }

    [TestMethod]
    public void TryRoute_StopInstance_CommandFoundButRequiresSelectionToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutSelection = CreatePanelContext(PanelId.Instances, hasSelectedInstance: false, isBusy: false);
        var withSelection = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var withoutResult = router.TryRoute("x", withoutSelection, out var commandWithout);
        var withResult = router.TryRoute("x", withSelection, out var commandWith);

        // Command is found but may not be enabled
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Check enabled state
        Assert.IsFalse(catalog.IsEnabled(commandWithout, withoutSelection));
        Assert.IsTrue(catalog.IsEnabled(commandWith, withSelection));
    }

    [TestMethod]
    public void TryRoute_RemoveInstance_CommandFoundButRequiresSelectionToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutSelection = CreatePanelContext(PanelId.Instances, hasSelectedInstance: false, isBusy: false);
        var withSelection = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);

        var withoutResult = router.TryRoute("m", withoutSelection, out var commandWithout);
        var withResult = router.TryRoute("m", withSelection, out var commandWith);

        // Command is found but may not be enabled
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Check enabled state
        Assert.IsFalse(catalog.IsEnabled(commandWithout, withoutSelection));
        Assert.IsTrue(catalog.IsEnabled(commandWith, withSelection));
    }

    [TestMethod]
    public void TryRoute_StartProcess_CommandFoundButEnabledDependsOnProcessState()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutSlot = CreatePanelContext(PanelId.Processes, hasSelectedProcessSlot: false, hasRunningSelectedProcess: false, isBusy: false);
        var withSlotNotRunning = CreatePanelContext(PanelId.Processes, hasSelectedProcessSlot: true, hasRunningSelectedProcess: false, isBusy: false);
        var withSlotRunning = CreatePanelContext(PanelId.Processes, hasSelectedProcessSlot: true, hasRunningSelectedProcess: true, isBusy: false);

        // All find the command (visible in Processes panel)
        Assert.IsTrue(router.TryRoute("s", withoutSlot, out var cmd1));
        Assert.IsTrue(router.TryRoute("s", withSlotNotRunning, out var cmd2));
        Assert.IsTrue(router.TryRoute("s", withSlotRunning, out var cmd3));

        // But enabled state varies
        Assert.IsFalse(catalog.IsEnabled(cmd1, withoutSlot));
        Assert.IsTrue(catalog.IsEnabled(cmd2, withSlotNotRunning));
        Assert.IsFalse(catalog.IsEnabled(cmd3, withSlotRunning));
    }

    [TestMethod]
    public void TryRoute_StopProcess_CommandFoundButRequiresRunningProcessToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutRunning = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: false, isBusy: false);
        var withRunning = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: true, isBusy: false);

        var withoutResult = router.TryRoute("x", withoutRunning, out var cmdWithout);
        var withResult = router.TryRoute("x", withRunning, out var cmdWith);

        // Command is found (visible in Processes panel)
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Enabled state depends on running process
        Assert.IsFalse(catalog.IsEnabled(cmdWithout, withoutRunning));
        Assert.IsTrue(catalog.IsEnabled(cmdWith, withRunning));
    }

    [TestMethod]
    public void TryRoute_RestartProcess_CommandFoundButRequiresRunningProcessToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutRunning = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: false, isBusy: false);
        var withRunning = CreatePanelContext(PanelId.Processes, hasRunningSelectedProcess: true, isBusy: false);

        var withoutResult = router.TryRoute("p", withoutRunning, out var cmdWithout);
        var withResult = router.TryRoute("p", withRunning, out var cmdWith);

        // Command is found (visible in Processes panel)
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Enabled state depends on running process
        Assert.IsFalse(catalog.IsEnabled(cmdWithout, withoutRunning));
        Assert.IsTrue(catalog.IsEnabled(cmdWith, withRunning));
    }

    [TestMethod]
    public void TryRoute_Open_CommandFoundButRequiresSelectionToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutSelection = CreatePanelContext(PanelId.Details, hasSelectedInstance: false, isBusy: false);
        var withSelection = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        var withoutResult = router.TryRoute("o", withoutSelection, out var cmdWithout);
        var withResult = router.TryRoute("o", withSelection, out var cmdWith);

        // Command is found (visible in Details panel)
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Enabled state depends on selection
        Assert.IsFalse(catalog.IsEnabled(cmdWithout, withoutSelection));
        Assert.IsTrue(catalog.IsEnabled(cmdWith, withSelection));
    }

    [TestMethod]
    public void TryRoute_RebuildDatabase_CommandFoundButRequiresSelectionToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutSelection = CreatePanelContext(PanelId.Details, hasSelectedInstance: false, isBusy: false);
        var withSelection = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        var withoutResult = router.TryRoute("b", withoutSelection, out var cmdWithout);
        var withResult = router.TryRoute("b", withSelection, out var cmdWith);

        // Command is found (visible in Details panel)
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Enabled state depends on selection
        Assert.IsFalse(catalog.IsEnabled(cmdWithout, withoutSelection));
        Assert.IsTrue(catalog.IsEnabled(cmdWith, withSelection));
    }

    [TestMethod]
    public void TryRoute_CycleLogs_CommandFoundButRequiresProcessSlotToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutSlot = CreatePanelContext(PanelId.Processes, hasSelectedProcessSlot: false);
        var withSlot = CreatePanelContext(PanelId.Processes, hasSelectedProcessSlot: true);

        var withoutResult = router.TryRoute("l", withoutSlot, out var cmdWithout);
        var withResult = router.TryRoute("l", withSlot, out var cmdWith);

        // Command is found (visible in Processes panel)
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Enabled state depends on having a selected process slot
        Assert.IsFalse(catalog.IsEnabled(cmdWithout, withoutSlot));
        Assert.IsTrue(catalog.IsEnabled(cmdWith, withSlot));
    }

    [TestMethod]
    public void TryRoute_InspectLog_CommandFoundButRequiresRunningProcessToBeEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var withoutRunning = CreatePanelContext(PanelId.Logs, hasRunningSelectedProcess: false);
        var withRunning = CreatePanelContext(PanelId.Logs, hasRunningSelectedProcess: true);

        var withoutResult = router.TryRoute("Enter", withoutRunning, out var cmdWithout);
        var withResult = router.TryRoute("Enter", withRunning, out var cmdWith);

        // Command is found (visible in Logs panel)
        Assert.IsTrue(withoutResult);
        Assert.IsTrue(withResult);

        // Enabled state depends on having a running process
        Assert.IsFalse(catalog.IsEnabled(cmdWithout, withoutRunning));
        Assert.IsTrue(catalog.IsEnabled(cmdWith, withRunning));
    }

    [TestMethod]
    public void TryRoute_BusyState_CommandsFoundButNotEnabled()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var busyContext = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: true);

        // Commands are found but not enabled when busy
        Assert.IsTrue(router.TryRoute("r", busyContext, out var refreshCmd));
        Assert.IsTrue(router.TryRoute("s", busyContext, out var startCmd));
        Assert.IsTrue(router.TryRoute("x", busyContext, out var stopCmd));
        Assert.IsTrue(router.TryRoute("c", busyContext, out var createCmd));
        Assert.IsTrue(router.TryRoute("a", busyContext, out var adoptCmd));

        // But they are not enabled
        Assert.IsFalse(catalog.IsEnabled(refreshCmd, busyContext));
        Assert.IsFalse(catalog.IsEnabled(startCmd, busyContext));
        Assert.IsFalse(catalog.IsEnabled(stopCmd, busyContext));
        Assert.IsFalse(catalog.IsEnabled(createCmd, busyContext));
        Assert.IsFalse(catalog.IsEnabled(adoptCmd, busyContext));
    }

    [TestMethod]
    public void TryRoute_BusyState_GlobalNavigationStillWorks()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var busyContext = CreatePanelContext(PanelId.Instances, isBusy: true);

        Assert.IsTrue(router.TryRoute("1", busyContext, out _));
        Assert.IsTrue(router.TryRoute("2", busyContext, out _));
        Assert.IsTrue(router.TryRoute("tab", busyContext, out _));
        Assert.IsTrue(router.TryRoute("q", busyContext, out _));
    }

    [TestMethod]
    public void TryRoute_CreateWorktree_OnlyInInstancesPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var instancesContext = CreatePanelContext(PanelId.Instances, isBusy: false);
        var detailsContext = CreatePanelContext(PanelId.Details, isBusy: false);
        var processesContext = CreatePanelContext(PanelId.Processes, isBusy: false);

        Assert.IsTrue(router.TryRoute("c", instancesContext, out _));
        Assert.IsFalse(router.TryRoute("c", detailsContext, out _));
        Assert.IsFalse(router.TryRoute("c", processesContext, out _));
    }

    [TestMethod]
    public void TryRoute_AdoptWorktree_OnlyInInstancesPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var instancesContext = CreatePanelContext(PanelId.Instances, isBusy: false);
        var detailsContext = CreatePanelContext(PanelId.Details, isBusy: false);

        Assert.IsTrue(router.TryRoute("a", instancesContext, out _));
        Assert.IsFalse(router.TryRoute("a", detailsContext, out _));
    }

    [TestMethod]
    public void TryRoute_FetchPull_OnlyInInstancesPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var instancesContext = CreatePanelContext(PanelId.Instances, hasSelectedInstance: true, isBusy: false);
        var detailsContext = CreatePanelContext(PanelId.Details, hasSelectedInstance: true, isBusy: false);

        Assert.IsTrue(router.TryRoute("f", instancesContext, out _));
        Assert.IsFalse(router.TryRoute("f", detailsContext, out _));
    }

    [TestMethod]
    public void TryRoute_Doctor_OnlyInDetailsPanel()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var instancesContext = CreatePanelContext(PanelId.Instances, isBusy: false);
        var detailsContext = CreatePanelContext(PanelId.Details, isBusy: false);

        Assert.IsFalse(router.TryRoute("d", instancesContext, out _));
        Assert.IsTrue(router.TryRoute("d", detailsContext, out _));
    }

    [TestMethod]
    public void TryRoute_CommandPalette_WorksInAllPanels()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var result = router.TryRoute(":", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.ShowCommandPalette, command);
    }

    [TestMethod]
    public void TryRoute_Help_WorksInAllPanels()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var result = router.TryRoute("?", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.ShowHelp, command);
    }

    [TestMethod]
    public void TryRoute_Themes_WorksInAllPanels()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var result = router.TryRoute("t", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.Themes, command);
    }

    [TestMethod]
    public void TryRoute_CaseInsensitive()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        Assert.IsTrue(router.TryRoute("R", context, out _));
        Assert.IsTrue(router.TryRoute("r", context, out _));
        Assert.IsTrue(router.TryRoute("Q", context, out _));
        Assert.IsTrue(router.TryRoute("q", context, out _));
    }

    [TestMethod]
    public void TryRoute_WithWhitespace_NormalizesInput()
    {
        var catalog = new CommandCatalog();
        var router = new WorktreeKeyboardRouter(catalog);
        var context = CreatePanelContext(PanelId.Instances, isBusy: false);

        var result = router.TryRoute("  R  ", context, out var command);

        Assert.IsTrue(result);
        Assert.AreEqual(WorktreeCommand.Refresh, command);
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

    #endregion
}
