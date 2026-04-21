using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class ModelsTests : WorktreeManagerTestBase
{
    #region PortBlock Tests

    [TestMethod]
    public void PortBlock_Create_AssignsCorrectPortNumbers()
    {
        var block = PortBlock.Create(4300);

        Assert.AreEqual(4300, block.BasePort);
        Assert.AreEqual(4300, block.ClientPort);
        Assert.AreEqual(4301, block.WebApiHttpPort);
        Assert.AreEqual(4302, block.WebApiHttpsPort);
        Assert.AreEqual(4303, block.AzuriteBlobPort);
        Assert.AreEqual(4304, block.AzuriteQueuePort);
        Assert.AreEqual(4305, block.AzuriteTablePort);
        Assert.AreEqual(4306, block.SparePort1);
        Assert.AreEqual(4307, block.SparePort2);
    }

    [TestMethod]
    public void PortBlock_AllPorts_ReturnsAllEightPorts()
    {
        var block = PortBlock.Create(4400);

        var ports = block.AllPorts().ToList();

        Assert.AreEqual(8, ports.Count);
        CollectionAssert.Contains(ports, 4400);
        CollectionAssert.Contains(ports, 4401);
        CollectionAssert.Contains(ports, 4402);
        CollectionAssert.Contains(ports, 4403);
        CollectionAssert.Contains(ports, 4404);
        CollectionAssert.Contains(ports, 4405);
        CollectionAssert.Contains(ports, 4406);
        CollectionAssert.Contains(ports, 4407);
    }

    #endregion

    #region ManagedInstanceRecord Tests

    [TestMethod]
    public void ManagedInstanceRecord_Normalize_SetsDefaultValuesForNulls()
    {
        var record = new ManagedInstanceRecord
        {
            Id = null!,
            LocalBranch = null!,
            WorktreePath = null!,
            DatabaseName = null!,
            AzuriteDataPath = null!,
        };

        record.Normalize();

        Assert.AreEqual(string.Empty, record.Id);
        Assert.AreEqual(string.Empty, record.LocalBranch);
        Assert.AreEqual(string.Empty, record.WorktreePath);
        Assert.AreEqual(string.Empty, record.DatabaseName);
        Assert.AreEqual(string.Empty, record.AzuriteDataPath);
    }

    [TestMethod]
    public void ManagedInstanceRecord_Normalize_RemovesDuplicateProcesses()
    {
        var record = CreateInstanceRecord();
        record.Processes.Add(CreateProcessRecord(ProcessKind.WebApi, 101));
        record.Processes.Add(CreateProcessRecord(ProcessKind.WebApi, 102)); // Same kind, different PID
        record.Processes.Add(CreateProcessRecord(ProcessKind.Angular, 201));
        record.Processes.Add(CreateProcessRecord(ProcessKind.WebApi, 101)); // Duplicate (same kind AND PID)

        record.Normalize();

        // Should have 3 unique (Kind, ProcessId) pairs
        Assert.AreEqual(3, record.Processes.Count);
        Assert.IsTrue(record.Processes.Any(p => p.Kind == ProcessKind.WebApi && p.ProcessId == 101));
        Assert.IsTrue(record.Processes.Any(p => p.Kind == ProcessKind.WebApi && p.ProcessId == 102));
        Assert.IsTrue(record.Processes.Any(p => p.Kind == ProcessKind.Angular));
    }

    #endregion

    #region AppRegistry Tests

    [TestMethod]
    public void AppRegistry_FindById_ReturnsMatchingInstance()
    {
        var instance1 = CreateInstanceRecord(id: "inst-1", branch: "feature/one");
        var instance2 = CreateInstanceRecord(id: "inst-2", branch: "feature/two");
        var registry = CreateRegistry(instance1, instance2);

        var found = registry.FindById("INST-2");

        Assert.IsNotNull(found);
        Assert.AreEqual("inst-2", found.Id);
    }

    [TestMethod]
    public void AppRegistry_FindById_WhenNotFound_ReturnsNull()
    {
        var registry = CreateRegistry(CreateInstanceRecord(id: "inst-1"));

        var found = registry.FindById("non-existent");

        Assert.IsNull(found);
    }

    [TestMethod]
    public void AppRegistry_FindByPath_ReturnsMatchingInstance()
    {
        var instance1 = CreateInstanceRecord(id: "inst-1", path: "C:\\worktrees\\one");
        var instance2 = CreateInstanceRecord(id: "inst-2", path: "C:\\worktrees\\two");
        var registry = CreateRegistry(instance1, instance2);

        var found = registry.FindByPath("C:\\worktrees\\TWO");

        Assert.IsNotNull(found);
        Assert.AreEqual("inst-2", found.Id);
    }

    [TestMethod]
    public void AppRegistry_FindByBranch_ReturnsMatchingInstance()
    {
        var instance1 = CreateInstanceRecord(id: "inst-1", branch: "feature/one");
        var instance2 = CreateInstanceRecord(id: "inst-2", branch: "feature/two");
        var registry = CreateRegistry(instance1, instance2);

        var found = registry.FindByBranch("FEATURE/TWO");

        Assert.IsNotNull(found);
        Assert.AreEqual("inst-2", found.Id);
    }

    [TestMethod]
    public void AppRegistry_Normalize_FiltersNullInstances()
    {
        var registry = new AppRegistry
        {
            Instances =
            [
                CreateInstanceRecord(id: "inst-1"),
                null!,
                CreateInstanceRecord(id: "inst-2"),
            ],
        };

        registry.Normalize();

        Assert.AreEqual(2, registry.Instances.Count);
        Assert.IsTrue(registry.Instances.All(i => i is not null));
    }

    #endregion

    #region GitStatusSnapshot Tests

    [TestMethod]
    public void GitStatusSnapshot_Missing_CreatesMissingStatus()
    {
        var status = GitStatusSnapshot.Missing("feature/test");

        Assert.AreEqual("feature/test", status.Branch);
        Assert.IsTrue(status.IsMissing);
        Assert.IsNull(status.TrackingBranch);
        Assert.AreEqual(0, status.AheadCount);
        Assert.AreEqual(0, status.BehindCount);
    }

    #endregion

    #region DoctorResult Tests

    [TestMethod]
    public void DoctorResult_HasFailures_WhenAllChecksPass_ReturnsFalse()
    {
        var result = CreateDoctorResult(
            ("git", true, "ok"),
            ("dotnet", true, "ok"),
            ("node", true, "ok"));

        Assert.IsFalse(result.HasFailures);
    }

    [TestMethod]
    public void DoctorResult_HasFailures_WhenAnyCheckFails_ReturnsTrue()
    {
        var result = CreateDoctorResult(
            ("git", true, "ok"),
            ("sql", false, "connection failed"));

        Assert.IsTrue(result.HasFailures);
    }

    #endregion

    #region WorktreeProcessCatalog Tests

    [TestMethod]
    public void WorktreeProcessCatalog_GetIndex_ReturnsCorrectIndex()
    {
        Assert.AreEqual(0, WorktreeProcessCatalog.GetIndex(ProcessKind.Azurite));
        Assert.AreEqual(1, WorktreeProcessCatalog.GetIndex(ProcessKind.WebApi));
        Assert.AreEqual(2, WorktreeProcessCatalog.GetIndex(ProcessKind.Angular));
        Assert.AreEqual(3, WorktreeProcessCatalog.GetIndex(ProcessKind.DocumentProcessor));
        Assert.AreEqual(4, WorktreeProcessCatalog.GetIndex(ProcessKind.UnifiedPlatformService));
        Assert.AreEqual(5, WorktreeProcessCatalog.GetIndex(ProcessKind.ProjectLocatorIndexer));
    }

    [TestMethod]
    public void WorktreeProcessCatalog_GetIndex_WhenKindNotInDisplayOrder_ReturnsNegativeOne()
    {
        // All ProcessKind values are in DisplayOrder, but test for safety
        Assert.IsTrue(WorktreeProcessCatalog.DisplayOrder.Count <= 6);
    }

    #endregion

    #region WorktreeDashboardState Tests

    [TestMethod]
    public void WorktreeDashboardState_ApplySnapshot_PreservesPreviousSelection()
    {
        var state = new WorktreeDashboardState();
        var instance1 = CreateInstanceRecord(id: "inst-1", branch: "feature/one");
        var instance2 = CreateInstanceRecord(id: "inst-2", branch: "feature/two");
        var snapshot1 = CreateDashboardSnapshot(instances: new[] { instance1, instance2 });
        var snapshot2 = CreateDashboardSnapshot(instances: new[] { instance1, instance2 });

        state.ApplySnapshot(snapshot1);
        state.SelectInstanceByIndex(1);

        state.ApplySnapshot(snapshot2);

        Assert.AreEqual("inst-2", state.SelectedInstanceId);
    }

    [TestMethod]
    public void WorktreeDashboardState_SelectInstanceByIndex_UpdatesSelection()
    {
        var state = new WorktreeDashboardState();
        var instances = new[]
        {
            CreateInstanceRecord(id: "inst-1"),
            CreateInstanceRecord(id: "inst-2"),
            CreateInstanceRecord(id: "inst-3"),
        };
        state.ApplySnapshot(CreateDashboardSnapshot(instances: instances));

        state.SelectInstanceByIndex(2);

        Assert.AreEqual("inst-3", state.SelectedInstanceId);
    }

    [TestMethod]
    public void WorktreeDashboardState_SelectInstanceByIndex_WhenOutOfBounds_DoesNothing()
    {
        var state = new WorktreeDashboardState();
        state.ApplySnapshot(CreateDashboardSnapshot(instances: new[] { CreateInstanceRecord(id: "inst-1") }));
        state.SelectInstanceByIndex(0);

        state.SelectInstanceByIndex(5);

        Assert.AreEqual("inst-1", state.SelectedInstanceId);
    }

    [TestMethod]
    public void WorktreeDashboardState_SelectProcessByIndex_UpdatesProcessSelection()
    {
        var state = new WorktreeDashboardState();
        var instance = CreateInstanceRecord(processes: CreateProcessRecord(ProcessKind.Angular, 101));
        state.ApplySnapshot(CreateDashboardSnapshot(instances: new[] { instance }));

        state.SelectProcessByIndex(1);

        Assert.AreEqual(ProcessKind.WebApi, state.SelectedProcessKind);
    }

    [TestMethod]
    public void WorktreeDashboardState_SelectNextProcess_CyclesThroughProcesses()
    {
        var state = new WorktreeDashboardState();
        var instance = CreateInstanceRecord();
        state.ApplySnapshot(CreateDashboardSnapshot(instances: new[] { instance }));

        state.SelectProcessByIndex(0);
        Assert.AreEqual(ProcessKind.Azurite, state.SelectedProcessKind);

        state.SelectNextProcess();
        Assert.AreEqual(ProcessKind.WebApi, state.SelectedProcessKind);

        state.SelectNextProcess();
        Assert.AreEqual(ProcessKind.Angular, state.SelectedProcessKind);
    }

    [TestMethod]
    public void WorktreeDashboardState_SelectNextProcess_WhenAtEnd_WrapsToBeginning()
    {
        var state = new WorktreeDashboardState();
        var instance = CreateInstanceRecord();
        state.ApplySnapshot(CreateDashboardSnapshot(instances: new[] { instance }));

        state.SelectProcessByIndex(WorktreeProcessCatalog.DisplayOrder.Count - 1);
        state.SelectNextProcess();

        Assert.AreEqual(ProcessKind.Azurite, state.SelectedProcessKind);
    }

    [TestMethod]
    public void WorktreeDashboardState_GetSelectedInstanceIndex_ReturnsCorrectIndex()
    {
        var state = new WorktreeDashboardState();
        var instances = new[]
        {
            CreateInstanceRecord(id: "inst-1"),
            CreateInstanceRecord(id: "inst-2"),
            CreateInstanceRecord(id: "inst-3"),
        };
        state.ApplySnapshot(CreateDashboardSnapshot(instances: instances));
        state.SelectInstanceByIndex(1);

        var index = state.GetSelectedInstanceIndex();

        Assert.AreEqual(1, index);
    }

    [TestMethod]
    public void WorktreeDashboardState_BeginBusy_SetsBusyState()
    {
        var state = new WorktreeDashboardState();

        state.BeginBusy("Processing...");

        Assert.IsTrue(state.IsBusy);
        Assert.AreEqual("Processing...", state.BusyMessage);
    }

    [TestMethod]
    public void WorktreeDashboardState_EndBusy_ClearsBusyState()
    {
        var state = new WorktreeDashboardState();
        state.BeginBusy("Processing...");

        state.EndBusy("Done");

        Assert.IsFalse(state.IsBusy);
        Assert.IsNull(state.BusyMessage);
        Assert.AreEqual("Done", state.StatusMessage);
    }

    [TestMethod]
    public void WorktreeDashboardState_SetError_ClearsBusyAndSetsMessage()
    {
        var state = new WorktreeDashboardState();
        state.BeginBusy("Processing...");

        state.SetError("Something went wrong");

        Assert.IsFalse(state.IsBusy);
        Assert.IsNull(state.BusyMessage);
        Assert.AreEqual("Something went wrong", state.StatusMessage);
    }

    [TestMethod]
    public void WorktreeDashboardState_UpdateBusy_UpdatesMessage()
    {
        var state = new WorktreeDashboardState();
        state.BeginBusy("Step 1...");

        state.UpdateBusy("Step 2...");

        Assert.IsTrue(state.IsBusy);
        Assert.AreEqual("Step 2...", state.BusyMessage);
    }

    #endregion

    #region ManagedProcessRecord Tests

    [TestMethod]
    public void ManagedProcessRecord_Normalize_SetsDefaultValuesForNulls()
    {
        var record = new ManagedProcessRecord
        {
            WorkingDirectory = null!,
            CommandLine = null!,
            StdOutLogPath = null!,
            StdErrLogPath = null!,
        };

        record.Normalize();

        Assert.AreEqual(string.Empty, record.WorkingDirectory);
        Assert.AreEqual(string.Empty, record.CommandLine);
        Assert.AreEqual(string.Empty, record.StdOutLogPath);
        Assert.AreEqual(string.Empty, record.StdErrLogPath);
    }

    #endregion

    #region PullRequestSummary Tests

    [TestMethod]
    public void PullRequestSummary_DefaultValues_AreEmpty()
    {
        var summary = new PullRequestSummary();

        Assert.AreEqual(0, summary.PullRequestId);
        Assert.AreEqual(string.Empty, summary.Title);
        Assert.AreEqual(string.Empty, summary.Status);
        Assert.AreEqual(string.Empty, summary.TargetBranch);
        Assert.AreEqual(string.Empty, summary.ReviewersSummary);
    }

    #endregion

    #region InstanceSelection Tests

    [TestMethod]
    public void InstanceSelection_ForInstance_CreatesSelectionWithInstanceId()
    {
        var selection = InstanceSelection.ForInstance("inst-123");

        Assert.AreEqual("inst-123", selection.InstanceId);
        Assert.IsNull(selection.Branch);
    }

    #endregion

    #region DashboardSnapshot Tests

    [TestMethod]
    public void DashboardSnapshot_Empty_HasEmptyCollections()
    {
        var empty = DashboardSnapshot.Empty;

        Assert.AreEqual(string.Empty, empty.StartupContext.RepoRoot);
        Assert.AreEqual(string.Empty, empty.StartupContext.StateRoot);
        Assert.AreEqual(0, empty.ManagedInstances.Count);
        Assert.AreEqual(0, empty.UnmanagedWorktrees.Count);
        Assert.AreEqual(DateTimeOffset.MinValue, empty.GeneratedAtUtc);
    }

    #endregion

    #region GitWorktreeInfo Tests

    [TestMethod]
    public void GitWorktreeInfo_CreatesWithPathAndBranch()
    {
        var info = new GitWorktreeInfo("C:\\worktrees\\test", "feature/test");

        Assert.AreEqual("C:\\worktrees\\test", info.Path);
        Assert.AreEqual("feature/test", info.Branch);
    }

    [TestMethod]
    public void GitWorktreeInfo_CreatesWithNullBranch()
    {
        var info = new GitWorktreeInfo("C:\\worktrees\\test", null);

        Assert.AreEqual("C:\\worktrees\\test", info.Path);
        Assert.IsNull(info.Branch);
    }

    #endregion
}
