using System.Collections.Concurrent;
using Terminal.Gui;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
[DoNotParallelize]
public class WorktreeManagerTuiAppSmokeTests
{
    [TestMethod]
    public void InitializeShellForTesting_WhenDashboardIsEmpty_DoesNotThrow()
    {
        var controller = new WorktreeManagerController(new StubBackend());
        controller.State.ApplySnapshot(CreateSnapshot([]));
        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());

        app.InitializeShellForTesting(CreateFullSizeHost());
        app.RefreshViewsForTesting();
    }

    [TestMethod]
    public void RefreshViewsForTesting_WhenContextChanges_DoesNotThrow()
    {
        var controller = new WorktreeManagerController(new StubBackend());
        controller.State.ApplySnapshot(CreateSnapshot([CreateInstanceSnapshot()]));
        controller.SelectInstanceByIndex(0);
        controller.SelectProcessByIndex(1);
        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());

        app.InitializeShellForTesting(CreateFullSizeHost());
        app.RefreshViewsForTesting();
        controller.State.BeginBusy("Refreshing dashboard...");
        app.RefreshViewsForTesting();
    }

    [TestMethod]
    public void RefreshViewsForTesting_WhenColorSchemesAreCleared_ReRegistersTheme()
    {
        var controller = new WorktreeManagerController(new StubBackend());
        controller.State.ApplySnapshot(CreateSnapshot([CreateInstanceSnapshot()]));
        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());

        app.InitializeShellForTesting(CreateFullSizeHost());
        Colors.ColorSchemes.Clear();

        app.RefreshViewsForTesting();
    }

    [TestMethod]
    public void EnsureHostToplevel_WhenApplicationTopIsNull_ReturnsFallbackHost()
    {
        var host = WorktreeManagerTuiApp.EnsureHostToplevel(null);

        Assert.IsNotNull(host);
    }

    [TestMethod]
    public void FocusPanelForTesting_WhenShellIsInitialized_DoesNotThrow()
    {
        var controller = new WorktreeManagerController(new StubBackend());
        controller.State.ApplySnapshot(CreateSnapshot([CreateInstanceSnapshot()]));
        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());

        app.InitializeShellForTesting(CreateFullSizeHost());
        app.RefreshViewsForTesting();

        app.FocusPanelForTesting(PanelId.Instances, refresh: false);
    }

    [TestMethod]
    public void SendGlobalKeyForTesting_WhenPanelShortcutIsPressed_SwitchesActivePanel()
    {
        var backend = new StubBackend();
        var snapshot = CreateSnapshot([CreateInstanceSnapshot()]);
        backend.Snapshot = snapshot;
        var controller = new WorktreeManagerController(backend);
        controller.State.ApplySnapshot(snapshot);
        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());

        app.InitializeShellForTesting(CreateFullSizeHost());
        app.RefreshViewsForTesting();

        app.SendGlobalKeyForTesting(Key.D3);

        Assert.AreEqual(PanelId.Processes, app.GetActivePanelForTesting());
    }

    [TestMethod]
    public void SendProcessListKeyForTesting_WhenProcessesPanelIsFocused_UpdatesSelection()
    {
        var backend = new StubBackend();
        var snapshot = CreateSnapshot([CreateInstanceSnapshot()]);
        backend.Snapshot = snapshot;
        var controller = new WorktreeManagerController(backend);
        controller.State.ApplySnapshot(snapshot);
        controller.SelectInstanceByIndex(0);
        controller.SelectProcessByIndex(1);
        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());

        app.InitializeShellForTesting(CreateFullSizeHost());
        app.FocusPanelForTesting(PanelId.Processes, refresh: false);
        app.RefreshViewsForTesting();

        app.SendProcessListKeyForTesting(Key.CursorDown);

        Assert.AreEqual(2, app.GetSelectedProcessIndexForTesting());
        Assert.AreEqual(ProcessKind.Angular, controller.State.SelectedProcess?.Kind);
    }

    [TestMethod]
    public void RefreshViewsForTesting_WhenSelectionChanges_DoesNotDuplicateProcessRows()
    {
        var backend = new StubBackend();
        var snapshot = CreateSnapshot([CreateInstanceSnapshot()]);
        backend.Snapshot = snapshot;
        var controller = new WorktreeManagerController(backend);
        controller.State.ApplySnapshot(snapshot);
        controller.SelectInstanceByIndex(0);
        controller.SelectProcessByIndex(1);
        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());

        app.InitializeShellForTesting(CreateFullSizeHost());
        app.FocusPanelForTesting(PanelId.Processes, refresh: false);
        app.RefreshViewsForTesting();
        controller.SelectProcessByIndex(1);
        app.RefreshViewsForTesting();
        controller.SelectProcessByIndex(2);
        app.RefreshViewsForTesting();

        CollectionAssert.AreEqual(
            new[]
            {
                "Azurite  [1003]",
                "WebApi  [1001]",
                "▶ Angular  [1002]",
                "DocumentProcessor  [stopped]",
                "UnifiedPlatformService  [stopped]",
                "ProjectLocatorIndexer  [stopped]",
            },
            app.GetProcessItemsForTesting().ToArray());
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenProcessesPanelShortcutSIsPressed_StartsSelectedStoppedProcess()
    {
        var backend = CreateProcessShortcutBackend();
        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);
        controller.SelectProcessByIndex(3);
        app.RefreshViewsForTesting();

        app.SendShellKeyForTesting((Key)'s');

        AssertEventually(() => backend.StartProcessRequests.Count == 1, "Expected start-process shortcut to be invoked.");
        Assert.AreEqual(ProcessKind.DocumentProcessor, backend.StartProcessRequests.Single().ProcessKind);
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenProcessesPanelShortcutXIsPressed_StopsSelectedProcess()
    {
        var backend = CreateProcessShortcutBackend();
        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);

        app.SendShellKeyForTesting((Key)'x');

        AssertEventually(() => backend.StopProcessRequests.Count == 1, "Expected stop-process shortcut to be invoked.");
        Assert.AreEqual(ProcessKind.WebApi, backend.StopProcessRequests.Single().ProcessKind);
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenProcessesPanelShortcutPIsPressed_RestartsSelectedProcess()
    {
        var backend = CreateProcessShortcutBackend();
        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);

        app.SendShellKeyForTesting((Key)'p');

        AssertEventually(() => backend.RestartProcessRequests.Count == 1, "Expected restart-process shortcut to be invoked.");
        Assert.AreEqual(ProcessKind.WebApi, backend.RestartProcessRequests.Single().ProcessKind);
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenProcessesPanelShortcutLIsPressed_CyclesSelectedProcess()
    {
        var backend = CreateProcessShortcutBackend();
        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);

        app.SendShellKeyForTesting((Key)'l');

        Assert.AreEqual(2, app.GetSelectedProcessIndexForTesting());
        Assert.AreEqual(ProcessKind.Angular, controller.State.SelectedProcess?.Kind);
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenRunningProcessIsStopped_RowRemainsVisibleAndCanBeStartedAgain()
    {
        var backend = CreateProcessShortcutBackend();
        backend.StopProcessAsyncHandler = request =>
        {
            backend.Snapshot = CreateSnapshot([CreateInstanceSnapshot(includeWebApi: false)]);
            return Task.CompletedTask;
        };
        backend.StartProcessAsyncHandler = request =>
        {
            backend.Snapshot = CreateSnapshot([CreateInstanceSnapshot(includeWebApi: true, webApiProcessId: 2001)]);
            return Task.CompletedTask;
        };

        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);

        app.SendShellKeyForTesting((Key)'x');
        AssertEventually(() => backend.StopProcessRequests.Count == 1, "Expected stop-process shortcut to be invoked.");
        AssertEventually(() =>
        {
            app.RefreshViewsForTesting();
            return app.GetProcessItemsForTesting().Contains("▶ WebApi  [stopped]");
        }, "Expected stopped WebApi row to remain visible.");
        Assert.AreEqual(ProcessKind.WebApi, controller.State.SelectedProcessKind);
        Assert.IsNull(controller.State.SelectedProcess);

        app.SendShellKeyForTesting((Key)'s');
        AssertEventually(() => backend.StartProcessRequests.Count == 1, "Expected start-process shortcut to be invoked for stopped row.");
        AssertEventually(() =>
        {
            app.RefreshViewsForTesting();
            return app.GetProcessItemsForTesting().Contains("▶ WebApi  [2001]");
        }, "Expected WebApi row to become running again.");
        Assert.AreEqual(ProcessKind.WebApi, controller.State.SelectedProcess?.Kind);
        Assert.AreEqual(2001, controller.State.SelectedProcess?.ProcessId);
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenGlobalPanelKeysArePressedFromProcessesPanel_SwitchesPanels()
    {
        var backend = CreateProcessShortcutBackend();
        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);

        app.SendShellKeyForTesting(Key.D4);
        Assert.AreEqual(PanelId.Logs, app.GetActivePanelForTesting());

        app.SendShellKeyForTesting(Key.D2);
        Assert.AreEqual(PanelId.Details, app.GetActivePanelForTesting());

        app.SendShellKeyForTesting(Key.D1);
        Assert.AreEqual(PanelId.Instances, app.GetActivePanelForTesting());

        app.SendShellKeyForTesting(Key.D3);
        Assert.AreEqual(PanelId.Processes, app.GetActivePanelForTesting());
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenTabAndShiftTabArePressedFromProcessesPanel_NavigatesPanels()
    {
        var backend = CreateProcessShortcutBackend();
        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);

        app.SendShellKeyForTesting(Key.Tab);
        Assert.AreEqual(PanelId.Logs, app.GetActivePanelForTesting());

        app.SendShellKeyForTesting(Key.Tab.WithShift);
        Assert.AreEqual(PanelId.Processes, app.GetActivePanelForTesting());
    }

    [TestMethod]
    public void SendShellKeyForTesting_WhenRefreshIsPressedFromProcessesPanel_RefreshesMetadata()
    {
        var backend = CreateProcessShortcutBackend();
        var controller = new WorktreeManagerController(backend);
        var app = InitializeProcessesPanelApp(controller, backend.Snapshot);

        app.SendShellKeyForTesting((Key)'r');

        AssertEventually(() => backend.RefreshMetadataCallCount == 1, "Expected refresh shortcut to invoke metadata refresh.");
    }

    private static DashboardSnapshot CreateSnapshot(IReadOnlyList<InstanceSnapshot> instances)
        => new(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            instances,
            [],
            DateTimeOffset.UtcNow);

    private static StubBackend CreateProcessShortcutBackend()
    {
        var backend = new StubBackend();
        backend.Snapshot = CreateSnapshot([CreateInstanceSnapshot()]);
        return backend;
    }

    private static WorktreeManagerTuiApp InitializeProcessesPanelApp(WorktreeManagerController controller, DashboardSnapshot snapshot)
    {
        controller.State.ApplySnapshot(snapshot);
        controller.SelectInstanceByIndex(0);
        controller.SelectProcessByIndex(1);

        var app = new WorktreeManagerTuiApp(controller, new InMemoryErrorLog());
        app.InitializeShellForTesting(CreateFullSizeHost());
        app.FocusPanelForTesting(PanelId.Processes, refresh: false);
        app.RefreshViewsForTesting();
        return app;
    }

    private static void AssertEventually(Func<bool> condition, string message)
        => Assert.IsTrue(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(2)), message);

    private static Toplevel CreateFullSizeHost()
        => new()
        {
            Width = 200,
            Height = 60,
        };

    private static InstanceSnapshot CreateInstanceSnapshot(bool includeWebApi = true, int webApiProcessId = 1001)
    {
        var record = new ManagedInstanceRecord
        {
            Id = "inst-smoke",
            LocalBranch = "feature/smoke",
            WorktreePath = "C:\\repo\\feature\\smoke",
            DatabaseName = "UnifiedPlatform_inst_smoke",
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5),
            Ports = PortBlock.Create(4320),
            Processes = BuildProcesses(includeWebApi, webApiProcessId),
        };

        return new InstanceSnapshot(
            record,
            new GitStatusSnapshot("feature/smoke", "origin/feature/smoke", 0, 0, 0, 0, 0, false),
            RuntimeStatus.Running);
    }

    private static List<ManagedProcessRecord> BuildProcesses(bool includeWebApi, int webApiProcessId)
    {
        var processes = new List<ManagedProcessRecord>
        {
            new()
            {
                Kind = ProcessKind.Angular,
                ProcessId = 1002,
                StdOutLogPath = "C:\\missing\\stdout-2.log",
                StdErrLogPath = "C:\\missing\\stderr-2.log",
            },
            new()
            {
                Kind = ProcessKind.Azurite,
                ProcessId = 1003,
                StdOutLogPath = "C:\\missing\\stdout-3.log",
                StdErrLogPath = "C:\\missing\\stderr-3.log",
            },
        };

        if (includeWebApi)
        {
            processes.Insert(0, new ManagedProcessRecord
            {
                Kind = ProcessKind.WebApi,
                ProcessId = webApiProcessId,
                StdOutLogPath = "C:\\missing\\stdout.log",
                StdErrLogPath = "C:\\missing\\stderr.log",
            });
        }

        return processes;
    }

    private sealed class StubBackend : IWorktreeManagerBackend
    {
        public DashboardSnapshot Snapshot { get; set; } = DashboardSnapshot.Empty;
        public ConcurrentBag<ProcessSelectionRequest> StartProcessRequests { get; } = [];
        public ConcurrentBag<ProcessSelectionRequest> StopProcessRequests { get; } = [];
        public ConcurrentBag<ProcessSelectionRequest> RestartProcessRequests { get; } = [];
        public ConcurrentBag<OpenInstanceRequest> OpenRequests { get; } = [];
        public int RefreshMetadataCallCount { get; private set; }
        public Func<ProcessSelectionRequest, Task>? StartProcessAsyncHandler { get; set; }
        public Func<ProcessSelectionRequest, Task>? StopProcessAsyncHandler { get; set; }
        public Func<ProcessSelectionRequest, Task>? RestartProcessAsyncHandler { get; set; }

        public Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Snapshot);

        public Task RefreshMetadataAsync(CancellationToken cancellationToken = default)
        {
            RefreshMetadataCallCount++;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<string>> GetRemoteBranchesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<string>>([]);

        public Task<DoctorResult> RunDoctorAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new DoctorResult([]));

        public Task CreateAsync(CreateInstanceRequest request, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task AdoptAsync(AdoptWorktreeRequest request, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task StartAsync(StartInstanceRequest request, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task StopAsync(StopInstanceRequest request, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task StartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        {
            StartProcessRequests.Add(request);
            return StartProcessAsyncHandler?.Invoke(request) ?? Task.CompletedTask;
        }

        public Task StopProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        {
            StopProcessRequests.Add(request);
            return StopProcessAsyncHandler?.Invoke(request) ?? Task.CompletedTask;
        }

        public Task RestartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        {
            RestartProcessRequests.Add(request);
            return RestartProcessAsyncHandler?.Invoke(request) ?? Task.CompletedTask;
        }

        public Task RemoveAsync(RemoveInstanceRequest request, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task FetchPullAsync(FetchPullRequest request, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task OpenAsync(OpenInstanceRequest request, CancellationToken cancellationToken = default)
        {
            OpenRequests.Add(request);
            return Task.CompletedTask;
        }

        public Task RebuildDatabaseAsync(RebuildDatabaseRequest request, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}

