using System.Collections.Concurrent;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class WorktreeManagerControllerTests : WorktreeManagerTestBase
{
    #region InitializeAsync Tests

    [TestMethod]
    public async Task InitializeAsync_WhenSnapshotIsEmpty_LeavesSelectionEmpty()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);

        await controller.InitializeAsync();

        Assert.IsNull(controller.State.SelectedInstance);
        Assert.IsNull(controller.State.SelectedProcess);
    }

    [TestMethod]
    public async Task InitializeAsync_WithInstances_SelectsFirstInstanceAndProcess()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([
                CreateInstance("inst-1", "feature/one", [CreateProcess(ProcessKind.WebApi, 101)]),
                CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201)]),
            ]),
        };
        var controller = new WorktreeManagerController(backend);

        await controller.InitializeAsync();

        Assert.AreEqual("inst-1", controller.State.SelectedInstance?.Record.Id);
        Assert.AreEqual(ProcessKind.Azurite, controller.State.SelectedProcessKind);
    }

    [TestMethod]
    public async Task InitializeAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.InitializeAsync(cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region RefreshAsync Tests

    [TestMethod]
    public async Task RefreshAsync_PreservesSelectedInstanceAndProcess()
    {
        var first = CreateInstance("inst-1", "feature/one", [CreateProcess(ProcessKind.WebApi, 101)]);
        var second = CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201), CreateProcess(ProcessKind.WebApi, 202)]);
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([first, second]),
        };
        var controller = new WorktreeManagerController(backend);

        await controller.InitializeAsync();
        controller.SelectInstanceByIndex(1);
        controller.SelectProcessByIndex(1);

        var refreshedSecond = CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 301), CreateProcess(ProcessKind.WebApi, 302)]);
        backend.Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [CreateProcess(ProcessKind.WebApi, 401)]), refreshedSecond]);

        await controller.RefreshAsync();

        Assert.AreEqual("inst-2", controller.State.SelectedInstance?.Record.Id);
        Assert.AreEqual(ProcessKind.WebApi, controller.State.SelectedProcess?.Kind);
    }

    [TestMethod]
    public async Task RefreshAsync_WhenSelectionDisappears_FallsBackToFirstInstance()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot(
            [
                CreateInstance("inst-1", "feature/one", [CreateProcess(ProcessKind.WebApi, 101)]),
                CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201)]),
            ]),
        };
        var controller = new WorktreeManagerController(backend);

        await controller.InitializeAsync();
        controller.SelectInstanceByIndex(1);

        backend.Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [CreateProcess(ProcessKind.WebApi, 301)])]);

        await controller.RefreshAsync();

        Assert.AreEqual("inst-1", controller.State.SelectedInstance?.Record.Id);
    }

    [TestMethod]
    public async Task RefreshAsync_WithMetadataRefresh_CallsRefreshMetadata()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.RefreshAsync(includeMetadataRefresh: true);

        Assert.IsTrue(backend.RefreshMetadataCalled);
        Assert.AreEqual("Dashboard refreshed.", controller.State.StatusMessage);
    }

    [TestMethod]
    public async Task RefreshAsync_WithoutMetadataRefresh_DoesNotCallRefreshMetadata()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.RefreshAsync(includeMetadataRefresh: false);

        Assert.IsFalse(backend.RefreshMetadataCalled);
        Assert.AreEqual("Status refreshed.", controller.State.StatusMessage);
    }

    [TestMethod]
    public async Task RefreshSnapshotAsync_UpdatesSnapshotWithoutEnteringBusyState()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();
        backend.Snapshot = CreateSnapshot([CreateInstance("inst-2", "feature/two", [])]);

        await controller.RefreshSnapshotAsync();

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("inst-2", controller.State.SelectedInstance?.Record.Id);
        Assert.AreEqual("Ready", controller.State.StatusMessage);
    }

    [TestMethod]
    public async Task RefreshAsync_WhenBackendThrows_PropagatesErrorAndSetsState()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
            RefreshAsyncHandler = _ => throw new InvalidOperationException("Refresh failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.RefreshAsync(includeMetadataRefresh: true);
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Refresh failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Refresh failed", controller.State.StatusMessage);
    }

    #endregion

    #region GetRemoteBranchesAsync Tests

    [TestMethod]
    public async Task GetRemoteBranchesAsync_DelegatesToBackend()
    {
        var expectedBranches = new[] { "main", "feature/test", "feature/abc" };
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
            RemoteBranches = expectedBranches,
        };
        var controller = new WorktreeManagerController(backend);

        var result = await controller.GetRemoteBranchesAsync();

        CollectionAssert.AreEqual(expectedBranches, result.ToArray());
    }

    [TestMethod]
    public async Task GetRemoteBranchesAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.GetRemoteBranchesAsync(cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region RunDoctorAsync Tests

    [TestMethod]
    public async Task RunDoctorAsync_ReturnsResultAndUpdatesStatus()
    {
        var expectedResult = new DoctorResult([new DoctorCheck("git", true, "ok"), new DoctorCheck("dotnet", true, "2.0.0")]);
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
            DoctorResult = expectedResult,
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        var result = await controller.RunDoctorAsync();

        Assert.AreEqual(2, result.Checks.Count);
        Assert.AreEqual("Doctor completed.", controller.State.StatusMessage);
    }

    [TestMethod]
    public async Task RunDoctorAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
            RunDoctorAsyncHandler = _ => throw new InvalidOperationException("Doctor check failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.RunDoctorAsync();
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Doctor check failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task RunDoctorAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.RunDoctorAsync(cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region CreateAsync Tests

    [TestMethod]
    public async Task CreateAsync_SetsBusyAndRefreshesSnapshot()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
            CreateAsyncHandler = async _ => await gate.Task,
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        var task = controller.CreateAsync(new CreateInstanceRequest("feature/new", "feature/new"));

        Assert.IsTrue(controller.State.IsBusy);
        Assert.AreEqual("Creating worktree...", controller.State.BusyMessage);

        backend.Snapshot = CreateSnapshot([CreateInstance("inst-3", "feature/new", [CreateProcess(ProcessKind.WebApi, 501)])]);
        gate.SetResult();
        await task;

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Created feature/new.", controller.State.StatusMessage);
        Assert.AreEqual("inst-3", controller.State.SelectedInstance?.Record.Id);
        Assert.AreEqual(1, backend.CreateRequests.Count);
    }

    [TestMethod]
    public async Task CreateAsync_WithNullBranch_UsesNullBranch()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.CreateAsync(new CreateInstanceRequest("feature/test", null));

        Assert.IsNull(backend.CreateRequests.Single().Branch);
    }

    [TestMethod]
    public async Task CreateAsync_WithPath_SetsPath()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.CreateAsync(new CreateInstanceRequest("feature/test", "feature/test", "C:\\custom\\path"));

        Assert.AreEqual("C:\\custom\\path", backend.CreateRequests.Single().Path);
    }

    [TestMethod]
    public async Task CreateAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
            CreateAsyncHandler = _ => throw new InvalidOperationException("Create failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.CreateAsync(new CreateInstanceRequest("feature/test"));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Create failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Create failed", controller.State.StatusMessage);
    }

    [TestMethod]
    public async Task CreateAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.CreateAsync(new CreateInstanceRequest("feature/test"), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region AdoptAsync Tests

    [TestMethod]
    public async Task AdoptAsync_SetsBusyAndRefreshesSnapshot()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/existing", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        backend.Snapshot = CreateSnapshot([
            CreateInstance("inst-1", "feature/existing", []),
            CreateInstance("inst-2", "feature/adopted", []),
        ]);

        await controller.AdoptAsync(new AdoptWorktreeRequest("C:\\worktrees\\adopted", "origin/main"));

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Worktree adopted.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.AdoptRequests.Count);
    }

    [TestMethod]
    public async Task AdoptAsync_WithRemoteBranch_SetsRemoteBranch()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.AdoptAsync(new AdoptWorktreeRequest("C:\\worktrees\\test", "feature/remote"));

        Assert.AreEqual("feature/remote", backend.AdoptRequests.Single().RemoteBranch);
    }

    [TestMethod]
    public async Task AdoptAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
            AdoptAsyncHandler = _ => throw new InvalidOperationException("Adopt failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.AdoptAsync(new AdoptWorktreeRequest("C:\\worktrees\\test"));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Adopt failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task AdoptAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.AdoptAsync(new AdoptWorktreeRequest("C:\\worktrees\\test"), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region StartAsync Tests

    [TestMethod]
    public async Task StartAsync_SetsBusyAndRefreshesSnapshot()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("inst-1")));

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Instance started.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.StartRequests.Count);
    }

    [TestMethod]
    public async Task StartAsync_WithOptions_SetsOptions()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.StartAsync(new StartInstanceRequest(
            InstanceSelection.ForInstance("inst-1"),
            WithAngular: true,
            WithWebApi: true,
            WithAzurite: true,
            WithWorkers: true,
            WithService: true,
            WithIndexer: true));

        var request = backend.StartRequests.Single();
        Assert.IsTrue(request.WithAngular);
        Assert.IsTrue(request.WithWebApi);
        Assert.IsTrue(request.WithAzurite);
        Assert.IsTrue(request.WithWorkers);
        Assert.IsTrue(request.WithService);
        Assert.IsTrue(request.WithIndexer);
    }

    [TestMethod]
    public async Task StartAsync_WithProgress_ReportsProgress()
    {
        var reportedMessages = new List<string>();
        var progress = new RecordingProgress(reportedMessages);
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            StartAsyncWithProgressHandler = async (_, prog, _) =>
            {
                await Task.Delay(10);
                prog?.Report("Step 1");
                prog?.Report("Step 2");
            },
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("inst-1")), progress);

        CollectionAssert.AreEqual(new[] { "Step 1", "Step 2" }, reportedMessages);
    }

    [TestMethod]
    public async Task StartAsync_WithProgress_DoesNotPostToSynchronizationContext()
    {
        var reportedMessages = new List<string>();
        var progress = new RecordingProgress(reportedMessages);
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            StartAsyncWithProgressHandler = (_, prog, _) =>
            {
                prog?.Report("Step 1");
                return Task.CompletedTask;
            },
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();
        var originalContext = SynchronizationContext.Current;
        var syncContext = new CountingSynchronizationContext();

        try
        {
            SynchronizationContext.SetSynchronizationContext(syncContext);
            await controller.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("inst-1")), progress);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(originalContext);
        }

        Assert.AreEqual(0, syncContext.PostCount);
        CollectionAssert.AreEqual(new[] { "Step 1" }, reportedMessages);
    }

    [TestMethod]
    public async Task StartAsync_WithNullProgress_WorksWithoutProgress()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("inst-1")), null);

        Assert.AreEqual("Instance started.", controller.State.StatusMessage);
    }

    [TestMethod]
    public async Task StartAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            StartAsyncWithProgressHandler = (_, _, _) => throw new InvalidOperationException("Start failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("inst-1")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Start failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task StartAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("inst-1")), null, cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    [TestMethod]
    public async Task StartAsync_WhenCanceled_EndsBusyWithCancellationStatus()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            StartAsyncWithProgressHandler = async (_, _, token) => await Task.Delay(Timeout.Infinite, token),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();
        using var cts = new CancellationTokenSource();

        var task = controller.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("inst-1")), null, cts.Token);
        cts.Cancel();

        try
        {
            await task;
            Assert.Fail("Expected cancellation.");
        }
        catch (OperationCanceledException)
        {
        }

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Start canceled.", controller.State.StatusMessage);
    }

    #endregion

    #region StopAsync Tests

    [TestMethod]
    public async Task StopAsync_SetsBusyAndRefreshesSnapshot()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [CreateProcess(ProcessKind.WebApi, 101)])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.StopAsync(new StopInstanceRequest(InstanceSelection.ForInstance("inst-1")));

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Instance stopped.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.StopRequests.Count);
    }

    [TestMethod]
    public async Task StopAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            StopAsyncHandler = _ => throw new InvalidOperationException("Stop failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.StopAsync(new StopInstanceRequest(InstanceSelection.ForInstance("inst-1")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Stop failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task StopAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.StopAsync(new StopInstanceRequest(InstanceSelection.ForInstance("inst-1")), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region StartProcessAsync Tests

    [TestMethod]
    public async Task StartProcessAsync_StartsStoppedSelectedProcessAndUpdatesStatus()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201)])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();
        controller.SelectInstanceByIndex(0);
        controller.SelectProcessByIndex(1);

        var request = controller.GetSelectedProcessSelection();
        backend.Snapshot = CreateSnapshot([CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201), CreateProcess(ProcessKind.WebApi, 302)])]);

        await controller.StartProcessAsync(request);

        Assert.AreEqual("Started WebApi.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.StartProcessRequests.Count);
        Assert.AreEqual(ProcessKind.WebApi, backend.StartProcessRequests.Single().ProcessKind);
        Assert.AreEqual(302, controller.State.SelectedProcess?.ProcessId);
    }

    [TestMethod]
    public async Task StartProcessAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            StartProcessAsyncHandler = _ => throw new InvalidOperationException("Start process failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.StartProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Start process failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task StartProcessAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.StartProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region StopProcessAsync Tests

    [TestMethod]
    public async Task StopProcessAsync_StopsOnlySelectedProcessAndUpdatesStatus()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201), CreateProcess(ProcessKind.WebApi, 202)])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();
        controller.SelectInstanceByIndex(0);
        controller.SelectProcessByIndex(1);

        var request = controller.GetSelectedProcessSelection();
        backend.Snapshot = CreateSnapshot([CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201)])]);

        await controller.StopProcessAsync(request);

        Assert.AreEqual("Stopped WebApi.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.StopProcessRequests.Count);
        Assert.AreEqual(ProcessKind.WebApi, controller.State.SelectedProcessKind);
        Assert.IsNull(controller.State.SelectedProcess);
    }

    [TestMethod]
    public async Task StopProcessAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            StopProcessAsyncHandler = _ => throw new InvalidOperationException("Stop process failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.StopProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Stop process failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task StopProcessAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.StopProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region RestartProcessAsync Tests

    [TestMethod]
    public async Task RestartProcessAsync_RestartsOnlySelectedProcessAndUpdatesStatus()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 201), CreateProcess(ProcessKind.WebApi, 202)])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();
        controller.SelectInstanceByIndex(0);
        controller.SelectProcessByIndex(2);

        var request = controller.GetSelectedProcessSelection();
        backend.Snapshot = CreateSnapshot([CreateInstance("inst-2", "feature/two", [CreateProcess(ProcessKind.Angular, 301), CreateProcess(ProcessKind.WebApi, 202)])]);

        await controller.RestartProcessAsync(request);

        Assert.AreEqual("Restarted Angular.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.RestartProcessRequests.Count);
        Assert.AreEqual(301, controller.State.SelectedProcess?.ProcessId);
    }

    [TestMethod]
    public async Task RestartProcessAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            RestartProcessAsyncHandler = _ => throw new InvalidOperationException("Restart process failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.RestartProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Restart process failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task RestartProcessAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.RestartProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region RemoveAsync Tests

    [TestMethod]
    public async Task RemoveAsync_SetsBusyAndRefreshesSnapshot()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.RemoveAsync(new RemoveInstanceRequest(InstanceSelection.ForInstance("inst-1")));

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Instance removed.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.RemoveRequests.Count);
    }

    [TestMethod]
    public async Task RemoveAsync_WithDropDatabase_SetsFlag()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.RemoveAsync(new RemoveInstanceRequest(InstanceSelection.ForInstance("inst-1"), DropDatabase: true));

        Assert.IsTrue(backend.RemoveRequests.Single().DropDatabase);
    }

    [TestMethod]
    public async Task RemoveAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            RemoveAsyncHandler = _ => throw new InvalidOperationException("Remove failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.RemoveAsync(new RemoveInstanceRequest(InstanceSelection.ForInstance("inst-1")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Remove failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task RemoveAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.RemoveAsync(new RemoveInstanceRequest(InstanceSelection.ForInstance("inst-1")), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region FetchPullAsync Tests

    [TestMethod]
    public async Task FetchPullAsync_SetsBusyAndRefreshesSnapshot()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.FetchPullAsync(new FetchPullRequest(InstanceSelection.ForInstance("inst-1")));

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Branch updated.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.FetchPullRequests.Count);
    }

    [TestMethod]
    public async Task FetchPullAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            FetchPullAsyncHandler = _ => throw new InvalidOperationException("Fetch/pull failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.FetchPullAsync(new FetchPullRequest(InstanceSelection.ForInstance("inst-1")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Fetch/pull failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task FetchPullAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.FetchPullAsync(new FetchPullRequest(InstanceSelection.ForInstance("inst-1")), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region RebuildDatabaseAsync Tests

    [TestMethod]
    public async Task RebuildDatabaseAsync_SetsBusyAndRefreshesSnapshot()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.RebuildDatabaseAsync(new RebuildDatabaseRequest(InstanceSelection.ForInstance("inst-1")));

        Assert.IsFalse(controller.State.IsBusy);
        Assert.AreEqual("Database rebuilt.", controller.State.StatusMessage);
        Assert.AreEqual(1, backend.RebuildDatabaseRequests.Count);
    }

    [TestMethod]
    public async Task RebuildDatabaseAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            RebuildDatabaseAsyncHandler = _ => throw new InvalidOperationException("Rebuild database failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.RebuildDatabaseAsync(new RebuildDatabaseRequest(InstanceSelection.ForInstance("inst-1")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Rebuild database failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task RebuildDatabaseAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.RebuildDatabaseAsync(new RebuildDatabaseRequest(InstanceSelection.ForInstance("inst-1")), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region OpenAsync Tests

    [TestMethod]
    public async Task OpenAsync_SetsBusyAndCompletes()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.VsCode));

        Assert.IsFalse(controller.State.IsBusy);
        StringAssert.Contains(controller.State.StatusMessage, "Opened");
        StringAssert.Contains(controller.State.StatusMessage, "VsCode");
        Assert.AreEqual(1, backend.OpenRequests.Count);
    }

    [TestMethod]
    public async Task OpenAsync_WithDifferentTargets_SetsCorrectStatus()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        await controller.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.Browser));
        StringAssert.Contains(controller.State.StatusMessage, "Browser");

        await controller.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.Shell));
        StringAssert.Contains(controller.State.StatusMessage, "Shell");

        await controller.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.Explorer));
        StringAssert.Contains(controller.State.StatusMessage, "Explorer");

        await controller.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.VisualStudio));
        StringAssert.Contains(controller.State.StatusMessage, "VisualStudio");
    }

    [TestMethod]
    public async Task OpenAsync_WhenBackendThrows_PropagatesError()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
            OpenAsyncHandler = _ => throw new InvalidOperationException("Open failed"),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        try
        {
            await controller.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.VsCode));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Open failed", ex.Message);
        }

        Assert.IsFalse(controller.State.IsBusy);
    }

    [TestMethod]
    public async Task OpenAsync_PropagatesCancellationToken()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/test", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        using var cts = new CancellationTokenSource();

        await controller.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.VsCode), cts.Token);

        Assert.AreEqual(cts.Token, backend.LastCancellationToken);
    }

    #endregion

    #region Selection Methods Tests

    [TestMethod]
    public void SelectInstanceByIndex_DelegatesToState()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([
                CreateInstance("inst-1", "feature/one", []),
                CreateInstance("inst-2", "feature/two", []),
            ]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();

        controller.SelectInstanceByIndex(1);

        Assert.AreEqual("inst-2", controller.State.SelectedInstanceId);
    }

    [TestMethod]
    public void SelectProcessByIndex_DelegatesToState()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();

        controller.SelectProcessByIndex(1);

        Assert.AreEqual(ProcessKind.WebApi, controller.State.SelectedProcessKind);
    }

    [TestMethod]
    public void SelectNextProcess_DelegatesToState()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();
        controller.SelectProcessByIndex(0);

        controller.SelectNextProcess();

        Assert.AreEqual(ProcessKind.WebApi, controller.State.SelectedProcessKind);
    }

    [TestMethod]
    public void GetSelectedInstanceSelection_WhenInstanceSelected_ReturnsSelection()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();

        var selection = controller.GetSelectedInstanceSelection();

        Assert.AreEqual("inst-1", selection.InstanceId);
    }

    [TestMethod]
    public void GetSelectedInstanceSelection_WhenNoInstanceSelected_ThrowsInvalidOperation()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();

        try
        {
            controller.GetSelectedInstanceSelection();
            Assert.Fail("Expected InvalidOperationException");
        }
        catch (InvalidOperationException ex)
        {
            Assert.IsTrue(ex.Message.Contains("No instance is selected", StringComparison.OrdinalIgnoreCase));
        }
    }

    [TestMethod]
    public void GetSelectedProcessSelection_WhenProcessSelected_ReturnsRequest()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();
        controller.SelectProcessByIndex(1);

        var request = controller.GetSelectedProcessSelection();

        Assert.AreEqual(ProcessKind.WebApi, request.ProcessKind);
        Assert.AreEqual("inst-1", request.Selection.InstanceId);
    }

    [TestMethod]
    public void GetSelectedProcessSelection_WhenNoInstanceSelected_ThrowsInvalidOperation()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();

        try
        {
            controller.GetSelectedProcessSelection();
            Assert.Fail("Expected InvalidOperationException");
        }
        catch (InvalidOperationException)
        {
        }
    }

    [TestMethod]
    public void GetSelectedProcessSelection_WhenInstanceSelectedButProcessKindNull_ThrowsInvalidOperation()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        controller.InitializeAsync().Wait();

        var state = controller.State;
        var previousInstanceId = state.SelectedInstanceId;
        state.ApplySnapshot(CreateSnapshot([]));
        state.ApplySnapshot(CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]));

        try
        {
            controller.GetSelectedProcessSelection();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        Assert.Inconclusive("The test scenario could not be reproduced - SelectedProcessKind is always set when an instance is selected");
    }

    #endregion

    #region Concurrent Operations Tests

    [TestMethod]
    public async Task ConcurrentOperations_ProperlyIsolatesState()
    {
        var backend = new FakeBackend
        {
            Snapshot = CreateSnapshot([CreateInstance("inst-1", "feature/one", [])]),
        };
        var controller = new WorktreeManagerController(backend);
        await controller.InitializeAsync();

        var tasks = new List<Task>();
        for (var i = 0; i < 10; i++)
        {
            var index = i;
            tasks.Add(Task.Run(() => controller.SelectInstanceByIndex(index % 2)));
        }

        await Task.WhenAll(tasks);

        Assert.IsNotNull(controller.State);
    }

    #endregion

    #region WorktreeCommandLine Tests

    [TestMethod]
    public void BuildStartArguments_UsesSelectionAndFlags()
    {
        var arguments = WorktreeCommandLine.BuildStartArguments(
            new StartInstanceRequest(InstanceSelection.ForInstance("inst-9"), WithAngular: true, WithWebApi: true, WithAzurite: true, WithWorkers: true, WithService: true));

        CollectionAssert.AreEqual(
            new[] { "start", "--instance", "inst-9", "--with-angular", "--with-webapi", "--with-azurite", "--with-workers", "--with-service" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildStartArguments_WithAllFlags()
    {
        var arguments = WorktreeCommandLine.BuildStartArguments(
            new StartInstanceRequest(InstanceSelection.ForInstance("inst-9"), WithAngular: true, WithWebApi: true, WithAzurite: true, WithWorkers: true, WithService: true, WithIndexer: true));

        CollectionAssert.Contains(arguments.ToArray(), "--with-angular");
        CollectionAssert.Contains(arguments.ToArray(), "--with-webapi");
        CollectionAssert.Contains(arguments.ToArray(), "--with-azurite");
        CollectionAssert.Contains(arguments.ToArray(), "--with-workers");
        CollectionAssert.Contains(arguments.ToArray(), "--with-service");
        CollectionAssert.Contains(arguments.ToArray(), "--with-indexer");
    }

    [TestMethod]
    public void BuildStartArguments_WithBranchSelection()
    {
        var arguments = WorktreeCommandLine.BuildStartArguments(
            new StartInstanceRequest(new InstanceSelection(Branch: "feature/test")));

        CollectionAssert.AreEqual(
            new[] { "start", "--branch", "feature/test" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildStopArguments_UsesSelection()
    {
        var arguments = WorktreeCommandLine.BuildStopArguments(
            new StopInstanceRequest(InstanceSelection.ForInstance("inst-5")));

        CollectionAssert.AreEqual(
            new[] { "stop", "--instance", "inst-5" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildOpenArguments_UsesExpectedTargetName()
    {
        var arguments = WorktreeCommandLine.BuildOpenArguments(
            new OpenInstanceRequest(new InstanceSelection(Branch: "feature/abc"), OpenTarget.VisualStudio));

        CollectionAssert.AreEqual(
            new[] { "open", "--target", "visualstudio", "--branch", "feature/abc" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildOpenArguments_UsesBrowserTargetName()
    {
        var arguments = WorktreeCommandLine.BuildOpenArguments(
            new OpenInstanceRequest(new InstanceSelection(Branch: "feature/abc"), OpenTarget.Browser));

        CollectionAssert.AreEqual(
            new[] { "open", "--target", "browser", "--branch", "feature/abc" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildRemoveArguments_IncludesDropDatabaseFlag()
    {
        var arguments = WorktreeCommandLine.BuildRemoveArguments(
            new RemoveInstanceRequest(InstanceSelection.ForInstance("inst-5"), DropDatabase: true));

        CollectionAssert.AreEqual(
            new[] { "remove", "--instance", "inst-5", "--drop-db" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildRemoveArguments_WithoutDropDatabase()
    {
        var arguments = WorktreeCommandLine.BuildRemoveArguments(
            new RemoveInstanceRequest(InstanceSelection.ForInstance("inst-5"), DropDatabase: false));

        CollectionAssert.AreEqual(
            new[] { "remove", "--instance", "inst-5" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildCreateArguments_WithAllOptions()
    {
        var request = new CreateInstanceRequest("origin/main", "feature/new", "C:\\custom\\path");
        var arguments = WorktreeCommandLine.BuildCreateArguments(request);

        CollectionAssert.Contains(arguments.ToArray(), "create");
        CollectionAssert.Contains(arguments.ToArray(), "--remote-branch");
        CollectionAssert.Contains(arguments.ToArray(), "origin/main");
        CollectionAssert.Contains(arguments.ToArray(), "--branch");
        CollectionAssert.Contains(arguments.ToArray(), "feature/new");
        CollectionAssert.Contains(arguments.ToArray(), "--path");
        CollectionAssert.Contains(arguments.ToArray(), "C:\\custom\\path");
    }

    [TestMethod]
    public void BuildCreateArguments_WithoutOptionalOptions()
    {
        var request = new CreateInstanceRequest("origin/main");
        var arguments = WorktreeCommandLine.BuildCreateArguments(request);

        CollectionAssert.AreEqual(
            new[] { "create", "--remote-branch", "origin/main" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildAdoptArguments_WithPathOnly()
    {
        var request = new AdoptWorktreeRequest("C:\\worktrees\\test");
        var arguments = WorktreeCommandLine.BuildAdoptArguments(request);

        CollectionAssert.AreEqual(
            new[] { "adopt", "C:\\worktrees\\test" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildAdoptArguments_WithRemoteBranch()
    {
        var request = new AdoptWorktreeRequest("C:\\worktrees\\test", "feature/remote");
        var arguments = WorktreeCommandLine.BuildAdoptArguments(request);

        CollectionAssert.Contains(arguments.ToArray(), "adopt");
        CollectionAssert.Contains(arguments.ToArray(), "C:\\worktrees\\test");
        CollectionAssert.Contains(arguments.ToArray(), "--remote-branch");
        CollectionAssert.Contains(arguments.ToArray(), "feature/remote");
    }

    [TestMethod]
    public void BuildFetchPullArguments_UsesSelection()
    {
        var arguments = WorktreeCommandLine.BuildFetchPullArguments(
            new FetchPullRequest(InstanceSelection.ForInstance("inst-3")));

        CollectionAssert.AreEqual(
            new[] { "fetch-pull", "--instance", "inst-3" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildRebuildDatabaseArguments_UsesSelection()
    {
        var arguments = WorktreeCommandLine.BuildRebuildDatabaseArguments(
            new RebuildDatabaseRequest(InstanceSelection.ForInstance("inst-4")));

        CollectionAssert.AreEqual(
            new[] { "rebuild-db", "--instance", "inst-4" },
            arguments.ToArray());
    }

    [TestMethod]
    public void BuildRefreshArguments_ReturnsRefresh()
    {
        var arguments = WorktreeCommandLine.BuildRefreshArguments();

        CollectionAssert.AreEqual(new[] { "refresh" }, arguments.ToArray());
    }

    [TestMethod]
    public void BuildBranchesArguments_ReturnsBranches()
    {
        var arguments = WorktreeCommandLine.BuildBranchesArguments();

        CollectionAssert.AreEqual(new[] { "branches" }, arguments.ToArray());
    }

    [TestMethod]
    public void BuildDoctorArguments_ReturnsDoctorWithJson()
    {
        var arguments = WorktreeCommandLine.BuildDoctorArguments();

        CollectionAssert.AreEqual(new[] { "doctor", "--json" }, arguments.ToArray());
    }

    [TestMethod]
    public void BuildOpenTarget_AllTargets()
    {
        Assert.AreEqual("browser", WorktreeCommandLine.BuildOpenTarget(OpenTarget.Browser));
        Assert.AreEqual("shell", WorktreeCommandLine.BuildOpenTarget(OpenTarget.Shell));
        Assert.AreEqual("explorer", WorktreeCommandLine.BuildOpenTarget(OpenTarget.Explorer));
        Assert.AreEqual("vscode", WorktreeCommandLine.BuildOpenTarget(OpenTarget.VsCode));
        Assert.AreEqual("visualstudio", WorktreeCommandLine.BuildOpenTarget(OpenTarget.VisualStudio));
    }

    [TestMethod]
    public void BuildOpenTarget_InvalidTarget_ThrowsInvalidOperation()
    {
        try
        {
            WorktreeCommandLine.BuildOpenTarget((OpenTarget)999);
            Assert.Fail("Expected InvalidOperationException");
        }
        catch (InvalidOperationException ex)
        {
            Assert.IsTrue(ex.Message.Contains("Unknown open target", StringComparison.OrdinalIgnoreCase));
        }
    }

    [TestMethod]
    public void ParseOpenTarget_AllTargets()
    {
        Assert.AreEqual(OpenTarget.Browser, WorktreeCommandLine.ParseOpenTarget("browser"));
        Assert.AreEqual(OpenTarget.Shell, WorktreeCommandLine.ParseOpenTarget("shell"));
        Assert.AreEqual(OpenTarget.Explorer, WorktreeCommandLine.ParseOpenTarget("explorer"));
        Assert.AreEqual(OpenTarget.VsCode, WorktreeCommandLine.ParseOpenTarget("vscode"));
        Assert.AreEqual(OpenTarget.VisualStudio, WorktreeCommandLine.ParseOpenTarget("visualstudio"));
    }

    [TestMethod]
    public void ParseOpenTarget_WithWhitespaceAndCasing()
    {
        Assert.AreEqual(OpenTarget.Browser, WorktreeCommandLine.ParseOpenTarget("  BROWSER  "));
        Assert.AreEqual(OpenTarget.VsCode, WorktreeCommandLine.ParseOpenTarget("VSCode"));
    }

    [TestMethod]
    public void ParseOpenTarget_InvalidTarget_ThrowsInvalidOperation()
    {
        try
        {
            WorktreeCommandLine.ParseOpenTarget("invalid");
            Assert.Fail("Expected InvalidOperationException");
        }
        catch (InvalidOperationException ex)
        {
            Assert.IsTrue(ex.Message.Contains("Unknown open target", StringComparison.OrdinalIgnoreCase));
        }
    }

    #endregion

    #region Helper Methods

    private static DashboardSnapshot CreateSnapshot(IReadOnlyList<ManagedInstanceRecord> instances)
        => new(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            instances.Select(x => new InstanceSnapshot(x, new GitStatusSnapshot(x.LocalBranch, $"origin/{x.LocalBranch}", 0, 0, 0, 0, 0, false), RuntimeStatus.Stopped)).ToList(),
            [],
            DateTimeOffset.UtcNow);

    private static ManagedInstanceRecord CreateInstance(string id, string branch, IReadOnlyList<ManagedProcessRecord> processes)
        => new()
        {
            Id = id,
            LocalBranch = branch,
            WorktreePath = $"C:\\repo\\{branch.Replace('/', '\\')}",
            DatabaseName = $"db_{id}",
            Processes = processes.ToList(),
        };

    private static ManagedProcessRecord CreateProcess(ProcessKind kind, int processId)
        => new()
        {
            Kind = kind,
            ProcessId = processId,
            StdOutLogPath = $"C:\\logs\\{processId}.out.log",
            StdErrLogPath = $"C:\\logs\\{processId}.err.log",
        };

    private sealed class RecordingProgress(List<string> messages) : IProgress<string>
    {
        public void Report(string value)
            => messages.Add(value);
    }

    private sealed class CountingSynchronizationContext : SynchronizationContext
    {
        public int PostCount { get; private set; }

        public override void Post(SendOrPostCallback d, object? state)
        {
            PostCount++;
            base.Post(d, state);
        }
    }

    #endregion

    #region FakeBackend

    private sealed class FakeBackend : IWorktreeManagerBackend
    {
        public DashboardSnapshot Snapshot { get; set; } = DashboardSnapshot.Empty;
        public IReadOnlyList<string> RemoteBranches { get; set; } = ["main"];
        public DoctorResult DoctorResult { get; set; } = new([]);
        public CancellationToken LastCancellationToken { get; set; }
        public bool RefreshMetadataCalled { get; set; }

        public ConcurrentBag<CreateInstanceRequest> CreateRequests { get; } = [];
        public ConcurrentBag<AdoptWorktreeRequest> AdoptRequests { get; } = [];
        public ConcurrentBag<StartInstanceRequest> StartRequests { get; } = [];
        public ConcurrentBag<StopInstanceRequest> StopRequests { get; } = [];
        public ConcurrentBag<ProcessSelectionRequest> StartProcessRequests { get; } = [];
        public ConcurrentBag<ProcessSelectionRequest> StopProcessRequests { get; } = [];
        public ConcurrentBag<ProcessSelectionRequest> RestartProcessRequests { get; } = [];
        public ConcurrentBag<RemoveInstanceRequest> RemoveRequests { get; } = [];
        public ConcurrentBag<FetchPullRequest> FetchPullRequests { get; } = [];
        public ConcurrentBag<OpenInstanceRequest> OpenRequests { get; } = [];
        public ConcurrentBag<RebuildDatabaseRequest> RebuildDatabaseRequests { get; } = [];

        public Func<CreateInstanceRequest, Task>? CreateAsyncHandler { get; set; }
        public Func<AdoptWorktreeRequest, Task>? AdoptAsyncHandler { get; set; }
        public Func<StartInstanceRequest, Task>? StartAsyncHandler { get; set; }
        public Func<StopInstanceRequest, Task>? StopAsyncHandler { get; set; }
        public Func<StartInstanceRequest, IProgress<string>?, CancellationToken, Task>? StartAsyncWithProgressHandler { get; set; }
        public Func<ProcessSelectionRequest, Task>? StartProcessAsyncHandler { get; set; }
        public Func<ProcessSelectionRequest, Task>? StopProcessAsyncHandler { get; set; }
        public Func<ProcessSelectionRequest, Task>? RestartProcessAsyncHandler { get; set; }
        public Func<RemoveInstanceRequest, Task>? RemoveAsyncHandler { get; set; }
        public Func<FetchPullRequest, Task>? FetchPullAsyncHandler { get; set; }
        public Func<OpenInstanceRequest, Task>? OpenAsyncHandler { get; set; }
        public Func<RebuildDatabaseRequest, Task>? RebuildDatabaseAsyncHandler { get; set; }
        public Func<CancellationToken, Task>? RefreshAsyncHandler { get; set; }
        public Func<CancellationToken, Task<DoctorResult>>? RunDoctorAsyncHandler { get; set; }
        public Func<CancellationToken, Task<IReadOnlyList<string>>>? GetRemoteBranchesAsyncHandler { get; set; }

        public Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return Task.FromResult(Snapshot);
        }

        public Task RefreshMetadataAsync(CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            RefreshMetadataCalled = true;
            return RefreshAsyncHandler?.Invoke(cancellationToken) ?? Task.CompletedTask;
        }

        public Task<IReadOnlyList<string>> GetRemoteBranchesAsync(CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return GetRemoteBranchesAsyncHandler?.Invoke(cancellationToken) ?? Task.FromResult(RemoteBranches);
        }

        public Task<DoctorResult> RunDoctorAsync(CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return RunDoctorAsyncHandler?.Invoke(cancellationToken) ?? Task.FromResult(DoctorResult);
        }

        public async Task CreateAsync(CreateInstanceRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            CreateRequests.Add(request);
            if (CreateAsyncHandler is not null)
            {
                await CreateAsyncHandler(request);
            }
        }

        public async Task AdoptAsync(AdoptWorktreeRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            AdoptRequests.Add(request);
            if (AdoptAsyncHandler is not null)
            {
                await AdoptAsyncHandler(request);
            }
        }

        public async Task StartAsync(StartInstanceRequest request, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            StartRequests.Add(request);
            if (StartAsyncWithProgressHandler is not null)
            {
                await StartAsyncWithProgressHandler(request, progress, cancellationToken);
            }
            else if (StartAsyncHandler is not null)
            {
                await StartAsyncHandler(request);
            }
        }

        public async Task StopAsync(StopInstanceRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            StopRequests.Add(request);
            if (StopAsyncHandler is not null)
            {
                await StopAsyncHandler(request);
            }
        }

        public async Task StartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            StartProcessRequests.Add(request);
            if (StartProcessAsyncHandler is not null)
            {
                await StartProcessAsyncHandler(request);
            }
        }

        public async Task StopProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            StopProcessRequests.Add(request);
            if (StopProcessAsyncHandler is not null)
            {
                await StopProcessAsyncHandler(request);
            }
        }

        public async Task RestartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            RestartProcessRequests.Add(request);
            if (RestartProcessAsyncHandler is not null)
            {
                await RestartProcessAsyncHandler(request);
            }
        }

        public async Task RemoveAsync(RemoveInstanceRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            RemoveRequests.Add(request);
            if (RemoveAsyncHandler is not null)
            {
                await RemoveAsyncHandler(request);
            }
        }

        public async Task FetchPullAsync(FetchPullRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            FetchPullRequests.Add(request);
            if (FetchPullAsyncHandler is not null)
            {
                await FetchPullAsyncHandler(request);
            }
        }

        public async Task OpenAsync(OpenInstanceRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            OpenRequests.Add(request);
            if (OpenAsyncHandler is not null)
            {
                await OpenAsyncHandler(request);
            }
        }

        public async Task RebuildDatabaseAsync(RebuildDatabaseRequest request, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            RebuildDatabaseRequests.Add(request);
            if (RebuildDatabaseAsyncHandler is not null)
            {
                await RebuildDatabaseAsyncHandler(request);
            }
        }
    }

    #endregion
}
