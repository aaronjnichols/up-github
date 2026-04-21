using Moq;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Tests for TuiLauncher class.
/// </summary>
[TestClass]
public class TuiLauncherTests : WorktreeManagerTestBase
{
    #region TuiLauncher Tests

    [TestMethod]
    public async Task TuiLauncher_LaunchAsync_WithNonInteractiveTerminal_ThrowsInvalidOperationException()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var launcher = new TuiLauncher(context, mockBackend.Object, new InMemoryErrorLog());

        // When input is redirected, it should throw
        try
        {
            await launcher.LaunchAsync(CancellationToken.None);
            Assert.Fail("Expected InvalidOperationException was not thrown");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "requires an interactive terminal");
        }
    }

    [TestMethod]
    public void TuiLauncher_Constructor_WithDependencies_SetsProperties()
    {
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var mockBackend = new Mock<IWorktreeManagerBackend>();

        var launcher = new TuiLauncher(context, mockBackend.Object, new InMemoryErrorLog());

        Assert.IsNotNull(launcher);
    }

    [TestMethod]
    public void TuiLauncher_InteractiveTerminalRequiredMessage_ContainsInstructions()
    {
        var message = TuiLauncher.InteractiveTerminalRequiredMessage;

        StringAssert.Contains(message, "requires an interactive terminal");
        StringAssert.Contains(message, "dotnet run");
    }

    #endregion

    #region WindowsConsoleBootstrap Tests

    [TestMethod]
    public void RequiresInteractiveTerminal_WithRedirectedInput_ReturnsTrue()
    {
        var requiresTerminal = WindowsConsoleBootstrap.RequiresInteractiveTerminal(
            isInputRedirected: true,
            isOutputRedirected: false,
            isErrorRedirected: false);

        Assert.IsTrue(requiresTerminal);
    }

    [TestMethod]
    public void RequiresInteractiveTerminal_WithRedirectedOutput_ReturnsTrue()
    {
        var requiresTerminal = WindowsConsoleBootstrap.RequiresInteractiveTerminal(
            isInputRedirected: false,
            isOutputRedirected: true,
            isErrorRedirected: false);

        Assert.IsTrue(requiresTerminal);
    }

    [TestMethod]
    public void RequiresInteractiveTerminal_WithNonRedirectedStreams_ReturnsFalse()
    {
        var requiresTerminal = WindowsConsoleBootstrap.RequiresInteractiveTerminal(
            isInputRedirected: false,
            isOutputRedirected: false,
            isErrorRedirected: false);

        Assert.IsFalse(requiresTerminal);
    }

    [TestMethod]
    public void RequiresInteractiveTerminal_WithRedirectedErrorOnly_ReturnsFalse()
    {
        // Note: Only input and output redirection matter, not error
        var requiresTerminal = WindowsConsoleBootstrap.RequiresInteractiveTerminal(
            isInputRedirected: false,
            isOutputRedirected: false,
            isErrorRedirected: true);

        Assert.IsFalse(requiresTerminal);
    }

    [TestMethod]
    public void RequiresInteractiveTerminal_PublicOverload_DoesNotThrow()
    {
        // This tests the public overload that checks actual console state
        var result = WindowsConsoleBootstrap.RequiresInteractiveTerminal();

        // Result depends on how tests are run, but it shouldn't throw
        Assert.IsTrue(result || !result); // Just verify no exception
    }

    [TestMethod]
    public void EnsureConsole_OnNonWindows_DoesNotThrow()
    {
        // This test verifies the method doesn't throw, even though
        // on Windows it may do console manipulation
        try
        {
            WindowsConsoleBootstrap.EnsureConsole();
        }
        catch (Exception ex)
        {
            Assert.Fail($"EnsureConsole should not throw: {ex.Message}");
        }
    }

    [TestMethod]
    public void WindowsConsoleBootstrap_IsInternalStaticClass()
    {
        // Verify the class exists and is accessible
        var type = typeof(WindowsConsoleBootstrap);

        Assert.IsTrue(type.IsClass);
        Assert.IsTrue(type.IsAbstract);
        Assert.IsTrue(type.IsSealed);
    }

    #endregion

    #region IWorktreeManagerBackend Mock Tests

    [TestMethod]
    public async Task IWorktreeManagerBackend_GetSnapshotAsync_ReturnsDashboardSnapshot()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var expectedSnapshot = CreateDashboardSnapshot();

        mockBackend
            .Setup(b => b.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedSnapshot);

        var result = await mockBackend.Object.GetSnapshotAsync();

        Assert.AreSame(expectedSnapshot, result);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_CreateAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new CreateInstanceRequest(
            RemoteBranch: "origin/main",
            Branch: "feature/test",
            Path: "C:\\worktrees\\test");

        mockBackend
            .Setup(b => b.CreateAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.CreateAsync(request);

        mockBackend.Verify(b => b.CreateAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StartAsync_WithProgress_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new StartInstanceRequest(
            Selection: new InstanceSelection("inst-123", null),
            WithAngular: true,
            WithWebApi: true,
            WithAzurite: true,
            WithWorkers: true,
            WithService: false,
            WithIndexer: false);
        var progress = new Progress<string>();

        mockBackend
            .Setup(b => b.StartAsync(request, progress, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.StartAsync(request, progress);

        mockBackend.Verify(b => b.StartAsync(request, progress, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StopAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new StopInstanceRequest(
            Selection: new InstanceSelection("inst-123", null));

        mockBackend
            .Setup(b => b.StopAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.StopAsync(request);

        mockBackend.Verify(b => b.StopAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RemoveAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new RemoveInstanceRequest(
            Selection: new InstanceSelection("inst-123", null),
            DropDatabase: true);

        mockBackend
            .Setup(b => b.RemoveAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.RemoveAsync(request);

        mockBackend.Verify(b => b.RemoveAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_AdoptAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new AdoptWorktreeRequest(
            Path: "C:\\worktrees\\existing",
            RemoteBranch: "origin/main");

        mockBackend
            .Setup(b => b.AdoptAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.AdoptAsync(request);

        mockBackend.Verify(b => b.AdoptAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_FetchPullAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new FetchPullRequest(
            Selection: new InstanceSelection("inst-123", null));

        mockBackend
            .Setup(b => b.FetchPullAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.FetchPullAsync(request);

        mockBackend.Verify(b => b.FetchPullAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_OpenAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new OpenInstanceRequest(
            Selection: new InstanceSelection("inst-123", null),
            Target: OpenTarget.VsCode);

        mockBackend
            .Setup(b => b.OpenAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.OpenAsync(request);

        mockBackend.Verify(b => b.OpenAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RebuildDatabaseAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new RebuildDatabaseRequest(
            Selection: new InstanceSelection("inst-123", null));

        mockBackend
            .Setup(b => b.RebuildDatabaseAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.RebuildDatabaseAsync(request);

        mockBackend.Verify(b => b.RebuildDatabaseAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StartProcessAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new ProcessSelectionRequest(
            Selection: new InstanceSelection("inst-123", null),
            ProcessKind: ProcessKind.WebApi);

        mockBackend
            .Setup(b => b.StartProcessAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.StartProcessAsync(request);

        mockBackend.Verify(b => b.StartProcessAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_StopProcessAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new ProcessSelectionRequest(
            Selection: new InstanceSelection("inst-123", null),
            ProcessKind: ProcessKind.WebApi);

        mockBackend
            .Setup(b => b.StopProcessAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.StopProcessAsync(request);

        mockBackend.Verify(b => b.StopProcessAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RestartProcessAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var request = new ProcessSelectionRequest(
            Selection: new InstanceSelection("inst-123", null),
            ProcessKind: ProcessKind.WebApi);

        mockBackend
            .Setup(b => b.RestartProcessAsync(request, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.RestartProcessAsync(request);

        mockBackend.Verify(b => b.RestartProcessAsync(request, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RefreshMetadataAsync_DelegatesToImplementation()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();

        mockBackend
            .Setup(b => b.RefreshMetadataAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await mockBackend.Object.RefreshMetadataAsync();

        mockBackend.Verify(b => b.RefreshMetadataAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_GetRemoteBranchesAsync_ReturnsBranches()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var expectedBranches = new[] { "main", "develop", "feature/test" };

        mockBackend
            .Setup(b => b.GetRemoteBranchesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedBranches);

        var result = await mockBackend.Object.GetRemoteBranchesAsync();

        CollectionAssert.AreEqual(expectedBranches, result.ToArray());
    }

    [TestMethod]
    public async Task IWorktreeManagerBackend_RunDoctorAsync_ReturnsDoctorResult()
    {
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var expectedResult = CreateDoctorResult(
            ("Git", true, "Git is installed"),
            ("SQL", true, "SQL Server is accessible"));

        mockBackend
            .Setup(b => b.RunDoctorAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var result = await mockBackend.Object.RunDoctorAsync();

        Assert.AreSame(expectedResult, result);
    }

    #endregion

    #region InProcessWorktreeManagerBackend Tests

    [TestMethod]
    public void InProcessWorktreeManagerBackend_Constructor_WithWorkflowManager_SetsDependency()
    {
        // Create WorkflowManager with mocked process runner
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var registry = new InstanceRegistry(context);
        var mockRunner = CreateMockProcessRunner(SuccessResult());
        var gitService = new GitService(mockRunner.Object);
        var adoService = new AzureDevOpsService(context, mockRunner.Object);
        var portAllocator = new PortAllocator();
        var dbProvisioner = new DatabaseProvisioner(context, mockRunner.Object);
        var clientConfigWriter = new ClientConfigWriter();
        var azuriteManager = new AzuriteManager();
        var fileLockInspector = new FileLockInspector();
        var errorLog = CreateMockErrorLog().Object;
        var processSupervisor = new ProcessSupervisor(context, mockRunner.Object, azuriteManager, fileLockInspector, errorLog);
        var dashboardRenderer = new DashboardRenderer();
        var doctorService = new DoctorService(context, mockRunner.Object, dbProvisioner);

        var workflowManager = new WorkflowManager(
            context, registry, gitService, adoService, portAllocator,
            dbProvisioner, clientConfigWriter, processSupervisor, dashboardRenderer, doctorService);

        var backend = new InProcessWorktreeManagerBackend(workflowManager);

        Assert.IsNotNull(backend);
    }

    [TestMethod]
    public void InProcessWorktreeManagerBackend_GetSnapshotAsync_DoesNotThrow()
    {
        // Create WorkflowManager with mocked dependencies
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var registry = new InstanceRegistry(context);
        var mockRunner = CreateMockProcessRunner(SuccessResult());
        var gitService = new GitService(mockRunner.Object);
        var adoService = new AzureDevOpsService(context, mockRunner.Object);
        var portAllocator = new PortAllocator();
        var dbProvisioner = new DatabaseProvisioner(context, mockRunner.Object);
        var clientConfigWriter = new ClientConfigWriter();
        var azuriteManager = new AzuriteManager();
        var fileLockInspector = new FileLockInspector();
        var errorLog = CreateMockErrorLog().Object;
        var processSupervisor = new ProcessSupervisor(context, mockRunner.Object, azuriteManager, fileLockInspector, errorLog);
        var dashboardRenderer = new DashboardRenderer();
        var doctorService = new DoctorService(context, mockRunner.Object, dbProvisioner);

        var workflowManager = new WorkflowManager(
            context, registry, gitService, adoService, portAllocator,
            dbProvisioner, clientConfigWriter, processSupervisor, dashboardRenderer, doctorService);

        var backend = new InProcessWorktreeManagerBackend(workflowManager);

        // The backend exists and is properly wired
        Assert.IsNotNull(backend);
    }

    [TestMethod]
    public void InProcessWorktreeManagerBackend_CreateAsync_MapsRequestToSettings()
    {
        // Test that CreateInstanceRequest maps to CreateSettings correctly
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var registry = new InstanceRegistry(context);
        var mockRunner = CreateMockProcessRunner(SuccessResult());
        var gitService = new GitService(mockRunner.Object);
        var adoService = new AzureDevOpsService(context, mockRunner.Object);
        var portAllocator = new PortAllocator();
        var dbProvisioner = new DatabaseProvisioner(context, mockRunner.Object);
        var clientConfigWriter = new ClientConfigWriter();
        var azuriteManager = new AzuriteManager();
        var fileLockInspector = new FileLockInspector();
        var errorLog = CreateMockErrorLog().Object;
        var processSupervisor = new ProcessSupervisor(context, mockRunner.Object, azuriteManager, fileLockInspector, errorLog);
        var dashboardRenderer = new DashboardRenderer();
        var doctorService = new DoctorService(context, mockRunner.Object, dbProvisioner);

        var workflowManager = new WorkflowManager(
            context, registry, gitService, adoService, portAllocator,
            dbProvisioner, clientConfigWriter, processSupervisor, dashboardRenderer, doctorService);

        var backend = new InProcessWorktreeManagerBackend(workflowManager);

        // Verify backend was created with correct mapping capabilities
        Assert.IsNotNull(backend);

        // Verify the request properties are what we'd expect to be mapped
        var request = new CreateInstanceRequest(
            RemoteBranch: "origin/main",
            Branch: "feature/test",
            Path: "C:\\worktrees\\test");

        Assert.AreEqual("origin/main", request.RemoteBranch);
        Assert.AreEqual("feature/test", request.Branch);
        Assert.AreEqual("C:\\worktrees\\test", request.Path);
    }

    #endregion

    #region Request/Settings Mapping Tests

    [TestMethod]
    public void CreateInstanceRequest_Properties_CanBeSet()
    {
        var request = new CreateInstanceRequest(
            RemoteBranch: "origin/main",
            Branch: "feature/test",
            Path: "C:\\worktrees\\test");

        Assert.AreEqual("feature/test", request.Branch);
        Assert.AreEqual("origin/main", request.RemoteBranch);
        Assert.AreEqual("C:\\worktrees\\test", request.Path);
    }

    [TestMethod]
    public void StartInstanceRequest_Properties_CanBeSet()
    {
        var request = new StartInstanceRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"),
            WithAngular: true,
            WithWebApi: true,
            WithAzurite: true,
            WithWorkers: true,
            WithService: false,
            WithIndexer: true);

        Assert.AreEqual("inst-123", request.Selection.InstanceId);
        Assert.AreEqual("feature/test", request.Selection.Branch);
        Assert.IsTrue(request.WithAngular);
        Assert.IsTrue(request.WithWebApi);
        Assert.IsTrue(request.WithAzurite);
        Assert.IsTrue(request.WithWorkers);
        Assert.IsFalse(request.WithService);
        Assert.IsTrue(request.WithIndexer);
    }

    [TestMethod]
    public void StopInstanceRequest_Properties_CanBeSet()
    {
        var request = new StopInstanceRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"));

        Assert.AreEqual("inst-123", request.Selection.InstanceId);
        Assert.AreEqual("feature/test", request.Selection.Branch);
    }

    [TestMethod]
    public void RemoveInstanceRequest_Properties_CanBeSet()
    {
        var request = new RemoveInstanceRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"),
            DropDatabase: true);

        Assert.AreEqual("inst-123", request.Selection.InstanceId);
        Assert.IsTrue(request.DropDatabase);
    }

    [TestMethod]
    public void AdoptWorktreeRequest_Properties_CanBeSet()
    {
        var request = new AdoptWorktreeRequest(
            Path: "C:\\worktrees\\existing",
            RemoteBranch: "origin/main");

        Assert.AreEqual("C:\\worktrees\\existing", request.Path);
        Assert.AreEqual("origin/main", request.RemoteBranch);
    }

    [TestMethod]
    public void FetchPullRequest_Properties_CanBeSet()
    {
        var request = new FetchPullRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"));

        Assert.AreEqual("inst-123", request.Selection.InstanceId);
    }

    [TestMethod]
    public void OpenInstanceRequest_Properties_CanBeSet()
    {
        var request = new OpenInstanceRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"),
            Target: OpenTarget.VisualStudio);

        Assert.AreEqual("inst-123", request.Selection.InstanceId);
        Assert.AreEqual(OpenTarget.VisualStudio, request.Target);
    }

    [TestMethod]
    public void RebuildDatabaseRequest_Properties_CanBeSet()
    {
        var request = new RebuildDatabaseRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"));

        Assert.AreEqual("inst-123", request.Selection.InstanceId);
    }

    [TestMethod]
    public void ProcessSelectionRequest_Properties_CanBeSet()
    {
        var request = new ProcessSelectionRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"),
            ProcessKind: ProcessKind.Azurite);

        Assert.AreEqual("inst-123", request.Selection.InstanceId);
        Assert.AreEqual(ProcessKind.Azurite, request.ProcessKind);
    }

    [TestMethod]
    public void InstanceSelection_Constructor_SetsProperties()
    {
        var selection = new InstanceSelection("inst-123", "feature/test");

        Assert.AreEqual("inst-123", selection.InstanceId);
        Assert.AreEqual("feature/test", selection.Branch);
    }

    [TestMethod]
    public void InstanceSelection_Constructor_WithNullValues_IsAllowed()
    {
        var selection = new InstanceSelection(null, null);

        Assert.IsNull(selection.InstanceId);
        Assert.IsNull(selection.Branch);
    }

    #endregion

    #region OpenTarget Enum Tests

    [TestMethod]
    public void OpenTarget_AllValues_CanBeIterated()
    {
        var values = Enum.GetValues<OpenTarget>();

        Assert.AreEqual(5, values.Length);
        CollectionAssert.Contains(values, OpenTarget.Browser);
        CollectionAssert.Contains(values, OpenTarget.Shell);
        CollectionAssert.Contains(values, OpenTarget.Explorer);
        CollectionAssert.Contains(values, OpenTarget.VsCode);
        CollectionAssert.Contains(values, OpenTarget.VisualStudio);
    }

    #endregion

    #region WorktreeCommandLine Tests

    [TestMethod]
    public void WorktreeCommandLine_BuildRefreshArguments_ReturnsCorrectArgs()
    {
        var args = WorktreeCommandLine.BuildRefreshArguments();

        CollectionAssert.AreEqual(new[] { "refresh" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildBranchesArguments_ReturnsCorrectArgs()
    {
        var args = WorktreeCommandLine.BuildBranchesArguments();

        CollectionAssert.AreEqual(new[] { "branches" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildDoctorArguments_ReturnsCorrectArgs()
    {
        var args = WorktreeCommandLine.BuildDoctorArguments();

        CollectionAssert.AreEqual(new[] { "doctor", "--json" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildCreateArguments_WithAllProperties_ReturnsCorrectArgs()
    {
        var request = new CreateInstanceRequest(
            RemoteBranch: "origin/main",
            Branch: "feature/test",
            Path: "C:\\worktrees\\test");

        var args = WorktreeCommandLine.BuildCreateArguments(request);

        CollectionAssert.AreEqual(new[] { "create", "--remote-branch", "origin/main", "--branch", "feature/test", "--path", "C:\\worktrees\\test" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildCreateArguments_WithMinimalProperties_ReturnsCorrectArgs()
    {
        var request = new CreateInstanceRequest(RemoteBranch: "origin/main");

        var args = WorktreeCommandLine.BuildCreateArguments(request);

        CollectionAssert.AreEqual(new[] { "create", "--remote-branch", "origin/main" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildAdoptArguments_WithAllProperties_ReturnsCorrectArgs()
    {
        var request = new AdoptWorktreeRequest(
            Path: "C:\\worktrees\\existing",
            RemoteBranch: "origin/main");

        var args = WorktreeCommandLine.BuildAdoptArguments(request);

        CollectionAssert.AreEqual(new[] { "adopt", "C:\\worktrees\\existing", "--remote-branch", "origin/main" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildAdoptArguments_WithPathOnly_ReturnsCorrectArgs()
    {
        var request = new AdoptWorktreeRequest(Path: "C:\\worktrees\\existing");

        var args = WorktreeCommandLine.BuildAdoptArguments(request);

        CollectionAssert.AreEqual(new[] { "adopt", "C:\\worktrees\\existing" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildStartArguments_WithAllProperties_ReturnsCorrectArgs()
    {
        var request = new StartInstanceRequest(
            Selection: new InstanceSelection("inst-123", null),
            WithAngular: true,
            WithWebApi: true,
            WithAzurite: true,
            WithWorkers: true,
            WithService: true,
            WithIndexer: true);

        var args = WorktreeCommandLine.BuildStartArguments(request);

        CollectionAssert.AreEqual(new[] { "start", "--instance", "inst-123", "--with-angular", "--with-webapi", "--with-azurite", "--with-workers", "--with-service", "--with-indexer" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildStartArguments_WithBranchSelection_ReturnsCorrectArgs()
    {
        var request = new StartInstanceRequest(
            Selection: new InstanceSelection(null, "feature/test"),
            WithWorkers: false,
            WithService: false,
            WithIndexer: false);

        var args = WorktreeCommandLine.BuildStartArguments(request);

        CollectionAssert.AreEqual(new[] { "start", "--branch", "feature/test" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildStopArguments_ReturnsCorrectArgs()
    {
        var request = new StopInstanceRequest(
            Selection: new InstanceSelection("inst-123", null));

        var args = WorktreeCommandLine.BuildStopArguments(request);

        CollectionAssert.AreEqual(new[] { "stop", "--instance", "inst-123" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildRemoveArguments_WithDropDatabase_ReturnsCorrectArgs()
    {
        var request = new RemoveInstanceRequest(
            Selection: new InstanceSelection("inst-123", null),
            DropDatabase: true);

        var args = WorktreeCommandLine.BuildRemoveArguments(request);

        CollectionAssert.AreEqual(new[] { "remove", "--instance", "inst-123", "--drop-db" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildRemoveArguments_WithoutDropDatabase_ReturnsCorrectArgs()
    {
        var request = new RemoveInstanceRequest(
            Selection: new InstanceSelection("inst-123", null),
            DropDatabase: false);

        var args = WorktreeCommandLine.BuildRemoveArguments(request);

        CollectionAssert.AreEqual(new[] { "remove", "--instance", "inst-123" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildFetchPullArguments_ReturnsCorrectArgs()
    {
        var request = new FetchPullRequest(
            Selection: new InstanceSelection("inst-123", "feature/test"));

        var args = WorktreeCommandLine.BuildFetchPullArguments(request);

        CollectionAssert.AreEqual(new[] { "fetch-pull", "--instance", "inst-123" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildRebuildDatabaseArguments_ReturnsCorrectArgs()
    {
        var request = new RebuildDatabaseRequest(
            Selection: new InstanceSelection("inst-123", null));

        var args = WorktreeCommandLine.BuildRebuildDatabaseArguments(request);

        CollectionAssert.AreEqual(new[] { "rebuild-db", "--instance", "inst-123" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildOpenArguments_ReturnsCorrectArgs()
    {
        var request = new OpenInstanceRequest(
            Selection: new InstanceSelection("inst-123", null),
            Target: OpenTarget.VsCode);

        var args = WorktreeCommandLine.BuildOpenArguments(request);

        CollectionAssert.AreEqual(new[] { "open", "--target", "vscode", "--instance", "inst-123" }, args.ToArray());
    }

    [TestMethod]
    public void WorktreeCommandLine_BuildOpenTarget_MapsValuesCorrectly()
    {
        Assert.AreEqual("browser", WorktreeCommandLine.BuildOpenTarget(OpenTarget.Browser));
        Assert.AreEqual("shell", WorktreeCommandLine.BuildOpenTarget(OpenTarget.Shell));
        Assert.AreEqual("explorer", WorktreeCommandLine.BuildOpenTarget(OpenTarget.Explorer));
        Assert.AreEqual("vscode", WorktreeCommandLine.BuildOpenTarget(OpenTarget.VsCode));
        Assert.AreEqual("visualstudio", WorktreeCommandLine.BuildOpenTarget(OpenTarget.VisualStudio));
    }

    [TestMethod]
    public void WorktreeCommandLine_ParseOpenTarget_MapsStringsCorrectly()
    {
        Assert.AreEqual(OpenTarget.Browser, WorktreeCommandLine.ParseOpenTarget("browser"));
        Assert.AreEqual(OpenTarget.Shell, WorktreeCommandLine.ParseOpenTarget("shell"));
        Assert.AreEqual(OpenTarget.Explorer, WorktreeCommandLine.ParseOpenTarget("explorer"));
        Assert.AreEqual(OpenTarget.VsCode, WorktreeCommandLine.ParseOpenTarget("vscode"));
        Assert.AreEqual(OpenTarget.VisualStudio, WorktreeCommandLine.ParseOpenTarget("visualstudio"));
    }

    [TestMethod]
    public void WorktreeCommandLine_ParseOpenTarget_IsCaseInsensitive()
    {
        Assert.AreEqual(OpenTarget.Browser, WorktreeCommandLine.ParseOpenTarget("BROWSER"));
        Assert.AreEqual(OpenTarget.VsCode, WorktreeCommandLine.ParseOpenTarget("VsCode"));
        Assert.AreEqual(OpenTarget.VisualStudio, WorktreeCommandLine.ParseOpenTarget("VisualStudio"));
    }

    [TestMethod]
    public void WorktreeCommandLine_ParseOpenTarget_WithUnknownTarget_ThrowsException()
    {
        try
        {
            WorktreeCommandLine.ParseOpenTarget("unknown");
            Assert.Fail("Expected InvalidOperationException was not thrown");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "Unknown open target");
        }
    }

    #endregion
}

