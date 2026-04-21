using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class CommandCatalogTests
{
    [TestMethod]
    public void PanelNavigator_UsesNumberedPanelsAndCycles()
    {
        var catalog = new CommandCatalog();
        var context = CreateContext(activePanel: PanelId.Instances);

        Assert.AreEqual(PanelId.Details, WorktreePanelNavigator.MoveNext(context));
        Assert.AreEqual(PanelId.Logs, WorktreePanelNavigator.MovePrevious(context));

        Assert.IsTrue(catalog.TryResolve("1", context, out var command1));
        Assert.AreEqual(WorktreeCommand.FocusInstancesPanel, command1);

        Assert.IsTrue(catalog.TryResolve("2", context, out var command2));
        Assert.AreEqual(WorktreeCommand.FocusDetailsPanel, command2);

        Assert.IsTrue(catalog.TryResolve("3", context, out var command3));
        Assert.AreEqual(WorktreeCommand.FocusProcessesPanel, command3);

        Assert.IsTrue(catalog.TryResolve("4", context, out var command4));
        Assert.AreEqual(WorktreeCommand.FocusLogsPanel, command4);

        Assert.IsTrue(catalog.TryResolve("Tab", context, out var tabCommand));
        Assert.AreEqual(WorktreeCommand.FocusNextPanel, tabCommand);

        Assert.IsTrue(catalog.TryResolve("Shift+Tab", context, out var shiftTabCommand));
        Assert.AreEqual(WorktreeCommand.FocusPreviousPanel, shiftTabCommand);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("1", context, out var panel1));
        Assert.AreEqual(PanelId.Instances, panel1);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("2", context, out var panel2));
        Assert.AreEqual(PanelId.Details, panel2);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("3", context, out var panel3));
        Assert.AreEqual(PanelId.Processes, panel3);

        Assert.IsTrue(WorktreePanelNavigator.TryGetPanel("4", context, out var panel4));
        Assert.AreEqual(PanelId.Logs, panel4);

        var compactContext = context with { IsCompact = true, ActivePanel = PanelId.Processes };
        Assert.AreEqual(PanelId.Instances, WorktreePanelNavigator.MoveNext(compactContext));
        Assert.AreEqual(PanelId.Details, WorktreePanelNavigator.MovePrevious(compactContext));
        Assert.IsFalse(WorktreePanelNavigator.TryGetPanel("4", compactContext, out _));
    }

    [TestMethod]
    public void FooterPresenter_ShowsGlobalAndPanelLocalShortcutsForInstancesPanel()
    {
        var catalog = new CommandCatalog();
        var footerPresenter = new FooterPresenter(catalog);
        var context = CreateContext(activePanel: PanelId.Instances, hasInstance: true, hasProcessSlot: false, hasRunningProcess: false);

        var footer = footerPresenter.Build(context);

        CollectionAssert.Contains(footer.GlobalShortcuts.Select(x => x.KeyText).ToArray(), "Tab");
        CollectionAssert.Contains(footer.GlobalShortcuts.Select(x => x.KeyText).ToArray(), ":");
        CollectionAssert.Contains(footer.GlobalShortcuts.Select(x => x.KeyText).ToArray(), "r");
        CollectionAssert.Contains(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "c");
        CollectionAssert.DoesNotContain(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "a");
        CollectionAssert.Contains(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "s");
        CollectionAssert.DoesNotContain(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "l");
    }

    [TestMethod]
    public void FooterPresenter_ShowsOpenShortcutForDetailsPanel()
    {
        var catalog = new CommandCatalog();
        var footerPresenter = new FooterPresenter(catalog);
        var context = CreateContext(activePanel: PanelId.Details, hasInstance: true, hasProcessSlot: true, hasRunningProcess: true);

        var footer = footerPresenter.Build(context);

        CollectionAssert.Contains(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "o");
    }

    [TestMethod]
    public void FooterPresenter_ExcludesLogShortcutWithoutSelectedProcess()
    {
        var catalog = new CommandCatalog();
        var footerPresenter = new FooterPresenter(catalog);
        var context = CreateContext(activePanel: PanelId.Processes, hasInstance: true, hasProcessSlot: false, hasRunningProcess: false);

        var footer = footerPresenter.Build(context);

        Assert.IsTrue(footer.LocalShortcuts.Any(x => x.KeyText == "l" && !x.IsEnabled));
    }

    [TestMethod]
    public void FooterPresenter_ShowsProcessLifecycleShortcutsWhenProcessIsSelected()
    {
        var catalog = new CommandCatalog();
        var footerPresenter = new FooterPresenter(catalog);
        var context = CreateContext(activePanel: PanelId.Processes, hasInstance: true, hasProcessSlot: true, hasRunningProcess: true);

        var footer = footerPresenter.Build(context);

        CollectionAssert.Contains(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "s");
        CollectionAssert.Contains(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "x");
        CollectionAssert.Contains(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "p");
        CollectionAssert.Contains(footer.LocalShortcuts.Select(x => x.KeyText).ToArray(), "l");
    }

    [TestMethod]
    public void CommandCatalog_FiltersPaletteEntriesBySearchText()
    {
        var catalog = new CommandCatalog();
        var context = CreateContext(activePanel: PanelId.Details, hasInstance: true, hasProcessSlot: true, hasRunningProcess: true);

        var filtered = catalog.GetPaletteEntries(context, "database");

        Assert.IsTrue(filtered.Any(entry => entry.Command == WorktreeCommand.RebuildDatabase));
        Assert.IsFalse(filtered.Any(entry => entry.Command == WorktreeCommand.Create));
    }

    [TestMethod]
    public void CommandCatalog_InCompactMode_LeavesLogPanelOutOfNavigationAndPalette()
    {
        var catalog = new CommandCatalog();
        var context = CreateContext(activePanel: PanelId.Details, isCompact: true, hasInstance: true, hasProcessSlot: true, hasRunningProcess: true);

        var palette = catalog.GetPaletteEntries(context);

        Assert.IsFalse(palette.Any(entry => entry.Command == WorktreeCommand.FocusLogsPanel));
        Assert.IsFalse(catalog.TryResolve("4", context, out _));
    }

    private static PanelContext CreateContext(
        PanelId activePanel,
        bool isCompact = false,
        bool hasInstance = false,
        bool hasProcessSlot = false,
        bool hasRunningProcess = false)
        => new(
            activePanel,
            HasManagedInstances: hasInstance,
            HasSelectedInstance: hasInstance,
            HasSelectedProcessSlot: hasProcessSlot,
            HasRunningSelectedProcess: hasRunningProcess,
            IsBusy: false,
            IsCompact: isCompact);
}
