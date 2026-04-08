using Moq;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Tests for IWorktreeManagerBackend interface contracts and request/response models.
/// </summary>
[TestClass]
public class BackendTests : WorktreeManagerTestBase
{
    #region IWorktreeManagerBackend Interface Contract Tests

    [TestMethod]
    public async Task IWorktreeManagerBackend_GetSnapshotAsync_ReturnsDashboardSnapshot()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var expectedSnapshot = CreateDashboardSnapshot();
        mockBackend.Setup(b => b.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedSnapshot);

        var result = await mockBackend.Object.GetSnapshotAsync();

        Assert.AreEqual(expectedSnapshot, result);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RefreshMetadataAsync_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.RefreshMetadataAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.RefreshMetadataAsync();

        mockBackend.Verify(b => b.RefreshMetadataAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_GetRemoteBranchesAsync_ReturnsBranchList()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var expectedBranches = new[] { "main", "feature/test" };
        mockBackend.Setup(b => b.GetRemoteBranchesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedBranches);

        var result = await mockBackend.Object.GetRemoteBranchesAsync();

        CollectionAssert.AreEqual(expectedBranches, result.ToArray());
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RunDoctorAsync_ReturnsDoctorResult()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var expectedResult = new DoctorResult([new DoctorCheck("git", true, "ok")]);
        mockBackend.Setup(b => b.RunDoctorAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var result = await mockBackend.Object.RunDoctorAsync();

        Assert.AreEqual(expectedResult, result);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_CreateAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.CreateAsync(It.IsAny<CreateInstanceRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new CreateInstanceRequest("origin/main", "feature/test");
        await mockBackend.Object.CreateAsync(request);

        mockBackend.Verify(b => b.CreateAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_AdoptAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.AdoptAsync(It.IsAny<AdoptWorktreeRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new AdoptWorktreeRequest("C:\\worktrees\\test");
        await mockBackend.Object.AdoptAsync(request);

        mockBackend.Verify(b => b.AdoptAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StartAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.StartAsync(It.IsAny<StartInstanceRequest>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new StartInstanceRequest(InstanceSelection.ForInstance("inst-1"));
        await mockBackend.Object.StartAsync(request);

        mockBackend.Verify(b => b.StartAsync(request, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StartAsync_CanReceiveProgress()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var progress = new Progress<string>(_ => { });

        mockBackend.Setup(b => b.StartAsync(It.IsAny<StartInstanceRequest>(), progress, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new StartInstanceRequest(InstanceSelection.ForInstance("inst-1"));
        await mockBackend.Object.StartAsync(request, progress);

        mockBackend.Verify(b => b.StartAsync(request, progress, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StopAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.StopAsync(It.IsAny<StopInstanceRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new StopInstanceRequest(InstanceSelection.ForInstance("inst-1"));
        await mockBackend.Object.StopAsync(request);

        mockBackend.Verify(b => b.StopAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StartProcessAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.StartProcessAsync(It.IsAny<ProcessSelectionRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi);
        await mockBackend.Object.StartProcessAsync(request);

        mockBackend.Verify(b => b.StartProcessAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StopProcessAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.StopProcessAsync(It.IsAny<ProcessSelectionRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi);
        await mockBackend.Object.StopProcessAsync(request);

        mockBackend.Verify(b => b.StopProcessAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RestartProcessAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.RestartProcessAsync(It.IsAny<ProcessSelectionRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new ProcessSelectionRequest(InstanceSelection.ForInstance("inst-1"), ProcessKind.WebApi);
        await mockBackend.Object.RestartProcessAsync(request);

        mockBackend.Verify(b => b.RestartProcessAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RemoveAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.RemoveAsync(It.IsAny<RemoveInstanceRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new RemoveInstanceRequest(InstanceSelection.ForInstance("inst-1"));
        await mockBackend.Object.RemoveAsync(request);

        mockBackend.Verify(b => b.RemoveAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_FetchPullAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.FetchPullAsync(It.IsAny<FetchPullRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new FetchPullRequest(InstanceSelection.ForInstance("inst-1"));
        await mockBackend.Object.FetchPullAsync(request);

        mockBackend.Verify(b => b.FetchPullAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_OpenAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.OpenAsync(It.IsAny<OpenInstanceRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new OpenInstanceRequest(InstanceSelection.ForInstance("inst-1"), OpenTarget.VsCode);
        await mockBackend.Object.OpenAsync(request);

        mockBackend.Verify(b => b.OpenAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RebuildDatabaseAsync_WithValidRequest_CompletesSuccessfully()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.RebuildDatabaseAsync(It.IsAny<RebuildDatabaseRequest>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new RebuildDatabaseRequest(InstanceSelection.ForInstance("inst-1"));
        await mockBackend.Object.RebuildDatabaseAsync(request);

        mockBackend.Verify(b => b.RebuildDatabaseAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_AllMethods_PropagateCancellationToken()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        mockBackend.Setup(b => b.GetSnapshotAsync(token)).ReturnsAsync(DashboardSnapshot.Empty);
        mockBackend.Setup(b => b.RefreshMetadataAsync(token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.GetRemoteBranchesAsync(token)).ReturnsAsync([]);
        mockBackend.Setup(b => b.RunDoctorAsync(token)).ReturnsAsync(new DoctorResult([]));
        mockBackend.Setup(b => b.CreateAsync(It.IsAny<CreateInstanceRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.AdoptAsync(It.IsAny<AdoptWorktreeRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.StartAsync(It.IsAny<StartInstanceRequest>(), null, token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.StopAsync(It.IsAny<StopInstanceRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.StartProcessAsync(It.IsAny<ProcessSelectionRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.StopProcessAsync(It.IsAny<ProcessSelectionRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.RestartProcessAsync(It.IsAny<ProcessSelectionRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.RemoveAsync(It.IsAny<RemoveInstanceRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.FetchPullAsync(It.IsAny<FetchPullRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.OpenAsync(It.IsAny<OpenInstanceRequest>(), token)).Returns(Task.CompletedTask);
        mockBackend.Setup(b => b.RebuildDatabaseAsync(It.IsAny<RebuildDatabaseRequest>(), token)).Returns(Task.CompletedTask);

        await mockBackend.Object.GetSnapshotAsync(token);
        await mockBackend.Object.RefreshMetadataAsync(token);
        await mockBackend.Object.GetRemoteBranchesAsync(token);
        await mockBackend.Object.RunDoctorAsync(token);
        await mockBackend.Object.CreateAsync(new CreateInstanceRequest("test"), token);
        await mockBackend.Object.AdoptAsync(new AdoptWorktreeRequest("path"), token);
        await mockBackend.Object.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("test")), null, token);
        await mockBackend.Object.StopAsync(new StopInstanceRequest(InstanceSelection.ForInstance("test")), token);
        await mockBackend.Object.StartProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("test"), ProcessKind.WebApi), token);
        await mockBackend.Object.StopProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("test"), ProcessKind.WebApi), token);
        await mockBackend.Object.RestartProcessAsync(new ProcessSelectionRequest(InstanceSelection.ForInstance("test"), ProcessKind.WebApi), token);
        await mockBackend.Object.RemoveAsync(new RemoveInstanceRequest(InstanceSelection.ForInstance("test")), token);
        await mockBackend.Object.FetchPullAsync(new FetchPullRequest(InstanceSelection.ForInstance("test")), token);
        await mockBackend.Object.OpenAsync(new OpenInstanceRequest(InstanceSelection.ForInstance("test"), OpenTarget.VsCode), token);
        await mockBackend.Object.RebuildDatabaseAsync(new RebuildDatabaseRequest(InstanceSelection.ForInstance("test")), token);

        mockBackend.Verify(b => b.GetSnapshotAsync(token), Times.Once);
        mockBackend.Verify(b => b.RefreshMetadataAsync(token), Times.Once);
        mockBackend.Verify(b => b.GetRemoteBranchesAsync(token), Times.Once);
        mockBackend.Verify(b => b.RunDoctorAsync(token), Times.Once);
        mockBackend.Verify(b => b.CreateAsync(It.IsAny<CreateInstanceRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.AdoptAsync(It.IsAny<AdoptWorktreeRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.StartAsync(It.IsAny<StartInstanceRequest>(), null, token), Times.Once);
        mockBackend.Verify(b => b.StopAsync(It.IsAny<StopInstanceRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.StartProcessAsync(It.IsAny<ProcessSelectionRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.StopProcessAsync(It.IsAny<ProcessSelectionRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.RestartProcessAsync(It.IsAny<ProcessSelectionRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.RemoveAsync(It.IsAny<RemoveInstanceRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.FetchPullAsync(It.IsAny<FetchPullRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.OpenAsync(It.IsAny<OpenInstanceRequest>(), token), Times.Once);
        mockBackend.Verify(b => b.RebuildDatabaseAsync(It.IsAny<RebuildDatabaseRequest>(), token), Times.Once);
    }

    #endregion

    #region Request Record Tests

    [TestMethod]
    public void CreateInstanceRequest_Properties_AreSetCorrectly()
    {
        var request = new CreateInstanceRequest("origin/main", "feature/test", "C:\\worktrees\\test");

        Assert.AreEqual("origin/main", request.RemoteBranch);
        Assert.AreEqual("feature/test", request.Branch);
        Assert.AreEqual("C:\\worktrees\\test", request.Path);
    }

    [TestMethod]
    public void CreateInstanceRequest_WithNullDefaults_AreNull()
    {
        var request = new CreateInstanceRequest("origin/main");

        Assert.AreEqual("origin/main", request.RemoteBranch);
        Assert.IsNull(request.Branch);
        Assert.IsNull(request.Path);
    }

    [TestMethod]
    public void AdoptWorktreeRequest_Properties_AreSetCorrectly()
    {
        var request = new AdoptWorktreeRequest("C:\\worktrees\\test", "origin/main");

        Assert.AreEqual("C:\\worktrees\\test", request.Path);
        Assert.AreEqual("origin/main", request.RemoteBranch);
    }

    [TestMethod]
    public void AdoptWorktreeRequest_WithNullDefaults_AreNull()
    {
        var request = new AdoptWorktreeRequest("C:\\worktrees\\test");

        Assert.AreEqual("C:\\worktrees\\test", request.Path);
        Assert.IsNull(request.RemoteBranch);
    }

    [TestMethod]
    public void StartInstanceRequest_Properties_AreSetCorrectly()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new StartInstanceRequest(selection, WithAngular: true, WithWebApi: true, WithAzurite: true, WithWorkers: true, WithService: true, WithIndexer: true);

        Assert.AreEqual(selection, request.Selection);
        Assert.IsTrue(request.WithAngular);
        Assert.IsTrue(request.WithWebApi);
        Assert.IsTrue(request.WithAzurite);
        Assert.IsTrue(request.WithWorkers);
        Assert.IsTrue(request.WithService);
        Assert.IsTrue(request.WithIndexer);
    }

    [TestMethod]
    public void StartInstanceRequest_Defaults_AreFalse()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new StartInstanceRequest(selection);

        Assert.IsFalse(request.WithAngular);
        Assert.IsFalse(request.WithWebApi);
        Assert.IsFalse(request.WithAzurite);
        Assert.IsFalse(request.WithWorkers);
        Assert.IsFalse(request.WithService);
        Assert.IsFalse(request.WithIndexer);
    }

    [TestMethod]
    public void StopInstanceRequest_Properties_AreSetCorrectly()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new StopInstanceRequest(selection);

        Assert.AreEqual(selection, request.Selection);
    }

    [TestMethod]
    public void RemoveInstanceRequest_Properties_AreSetCorrectly()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new RemoveInstanceRequest(selection, DropDatabase: true);

        Assert.AreEqual(selection, request.Selection);
        Assert.IsTrue(request.DropDatabase);
    }

    [TestMethod]
    public void RemoveInstanceRequest_Default_DropDatabaseIsFalse()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new RemoveInstanceRequest(selection);

        Assert.IsFalse(request.DropDatabase);
    }

    [TestMethod]
    public void FetchPullRequest_Properties_AreSetCorrectly()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new FetchPullRequest(selection);

        Assert.AreEqual(selection, request.Selection);
    }

    [TestMethod]
    public void OpenInstanceRequest_Properties_AreSetCorrectly()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new OpenInstanceRequest(selection, OpenTarget.VsCode);

        Assert.AreEqual(selection, request.Selection);
        Assert.AreEqual(OpenTarget.VsCode, request.Target);
    }

    [TestMethod]
    public void RebuildDatabaseRequest_Properties_AreSetCorrectly()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new RebuildDatabaseRequest(selection);

        Assert.AreEqual(selection, request.Selection);
    }

    [TestMethod]
    public void ProcessSelectionRequest_Properties_AreSetCorrectly()
    {
        var selection = InstanceSelection.ForInstance("inst-1");
        var request = new ProcessSelectionRequest(selection, ProcessKind.WebApi);

        Assert.AreEqual(selection, request.Selection);
        Assert.AreEqual(ProcessKind.WebApi, request.ProcessKind);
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

    [TestMethod]
    public void InstanceSelection_WithBranch_CreatesSelectionWithBranch()
    {
        var selection = new InstanceSelection(Branch: "feature/test");

        Assert.IsNull(selection.InstanceId);
        Assert.AreEqual("feature/test", selection.Branch);
    }

    [TestMethod]
    public void InstanceSelection_Default_BothPropertiesAreNull()
    {
        var selection = new InstanceSelection();

        Assert.IsNull(selection.InstanceId);
        Assert.IsNull(selection.Branch);
    }

    #endregion

    #region Backend Error Handling Tests

    [TestMethod]
    public async Task IWorktreeManagerBackend_CreateAsync_WhenThrows_PropagatesException()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.CreateAsync(It.IsAny<CreateInstanceRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Create failed"));

        try
        {
            await mockBackend.Object.CreateAsync(new CreateInstanceRequest("test"));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Create failed", ex.Message);
        }
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StartAsync_WhenThrows_PropagatesException()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.StartAsync(It.IsAny<StartInstanceRequest>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Start failed"));

        try
        {
            await mockBackend.Object.StartAsync(new StartInstanceRequest(InstanceSelection.ForInstance("test")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Start failed", ex.Message);
        }
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RemoveAsync_WhenThrows_PropagatesException()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.RemoveAsync(It.IsAny<RemoveInstanceRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Remove failed"));

        try
        {
            await mockBackend.Object.RemoveAsync(new RemoveInstanceRequest(InstanceSelection.ForInstance("test")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Remove failed", ex.Message);
        }
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RebuildDatabaseAsync_WhenThrows_PropagatesException()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        mockBackend.Setup(b => b.RebuildDatabaseAsync(It.IsAny<RebuildDatabaseRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Rebuild failed"));

        try
        {
            await mockBackend.Object.RebuildDatabaseAsync(new RebuildDatabaseRequest(InstanceSelection.ForInstance("test")));
            Assert.Fail("Expected exception");
        }
        catch (InvalidOperationException ex)
        {
            Assert.AreEqual("Rebuild failed", ex.Message);
        }
    }

    #endregion

    #region InProcessWorktreeManagerBackend Basic Tests

    [TestMethod]
    public void InProcessWorktreeManagerBackend_ImplementsIWorktreeManagerBackend()
    {
        var type = typeof(InProcessWorktreeManagerBackend);
        var interfaces = type.GetInterfaces();

        CollectionAssert.Contains(interfaces, typeof(IWorktreeManagerBackend));
    }

    #endregion
}
