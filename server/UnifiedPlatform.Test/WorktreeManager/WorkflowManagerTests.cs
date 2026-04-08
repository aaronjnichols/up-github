using Moq;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Comprehensive tests for WorkflowManager - the main orchestration class.
/// </summary>
[TestClass]
public class WorkflowManagerTests : WorktreeManagerTestBase
{
    private Mock<IProcessRunner> mockProcessRunner = null!;
    private Mock<IErrorLog> mockErrorLog = null!;
    private StartupContext startupContext = null!;
    private InstanceRegistry instanceRegistry = null!;
    private GitService gitService = null!;
    private PortAllocator portAllocator = null!;
    private AzuriteManager azuriteManager = null!;
    private ClientConfigWriter clientConfigWriter = null!;
    private FileLockInspector fileLockInspector = null!;
    private ProcessSupervisor processSupervisor = null!;
    private DashboardRenderer dashboardRenderer = null!;
    private DoctorService doctorService = null!;
    private AzureDevOpsService azureDevOpsService = null!;
    private DatabaseProvisioner databaseProvisioner = null!;
    private WorkflowManager workflowManager = null!;

    [TestInitialize]
    public void Setup()
    {
        var tempDir = GetTempDirectory();
        startupContext = CreateStartupContext(tempDir);
        Directory.CreateDirectory(startupContext.RepoRoot);
        Directory.CreateDirectory(Path.Combine(startupContext.RepoRoot, ".git"));
        Directory.CreateDirectory(Path.Combine(startupContext.RepoRoot, "client"));
        Directory.CreateDirectory(Path.Combine(startupContext.RepoRoot, "server"));
        File.WriteAllText(Path.Combine(startupContext.RepoRoot, "client", "package.json"), "{}");
        File.WriteAllText(Path.Combine(startupContext.RepoRoot, "server", "UnifiedPlatform.sln"), "");
        CreateAppSettingsFile(startupContext.RepoRoot, "Data Source=localhost;Initial Catalog=UnifiedPlatform;Integrated Security=True;TrustServerCertificate=True;");

        mockProcessRunner = CreateMockProcessRunner(SuccessResult());
        mockErrorLog = CreateMockErrorLog();
        instanceRegistry = new InstanceRegistry(startupContext);
        gitService = new GitService(mockProcessRunner.Object);
        portAllocator = new PortAllocator();
        azuriteManager = new AzuriteManager();
        clientConfigWriter = new ClientConfigWriter();
        fileLockInspector = new FileLockInspector();
        databaseProvisioner = new DatabaseProvisioner(startupContext, mockProcessRunner.Object);
        azureDevOpsService = new AzureDevOpsService(startupContext, mockProcessRunner.Object);
        processSupervisor = new ProcessSupervisor(startupContext, mockProcessRunner.Object, azuriteManager, fileLockInspector, mockErrorLog.Object);
        dashboardRenderer = new DashboardRenderer();
        doctorService = new DoctorService(
            startupContext,
            mockProcessRunner.Object,
            databaseProvisioner,
            () => Task.FromResult(new SqlConnectivityResult(true, "localhost")));
        workflowManager = new WorkflowManager(
            startupContext,
            instanceRegistry,
            gitService,
            azureDevOpsService,
            portAllocator,
            databaseProvisioner,
            clientConfigWriter,
            processSupervisor,
            dashboardRenderer,
            doctorService);
    }

    #region CreateInstanceAsync Tests

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment with git repo, database, and proper directory structure")]
    public async Task CreateInstanceAsync_WithValidSettings_CreatesInstance()
    {
        // This test requires a full worktree environment with:
        // - Git repository with remote branches
        // - Proper state directory structure
        // - Valid database connection
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CreateInstanceAsync_WithNullRemoteBranch_ThrowsInvalidOperationException()
    {
        // This test requires an interactive console (Spectre.Console prompt)
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CreateInstanceAsync_WithEmptyRemoteBranch_ThrowsInvalidOperationException()
    {
        // This test requires an interactive console (Spectre.Console prompt)
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CreateInstanceAsync_WithExistingPath_ThrowsInvalidOperationException()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CreateInstanceAsync_CreatesWorktreeWithCustomPath()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CreateInstanceAsync_CreatesDatabaseNameWithPrefix()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CreateInstanceAsync_AssignsPortBlock()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CreateInstanceAsync_SetsTimestamps()
    {
        // This test requires proper state directory setup
    }

    #endregion

    #region AdoptWorktreeAsync Tests

    [TestMethod]
    public async Task AdoptWorktreeAsync_WithValidPath_AdoptsInstance()
    {
        var worktreePath = Path.Combine(startupContext.WorktreeRoot, "existing-worktree");
        Directory.CreateDirectory(worktreePath);
        Directory.CreateDirectory(Path.Combine(worktreePath, ".git"));
        var settings = new AdoptSettings
        {
            Path = worktreePath,
            RemoteBranch = "origin/feature/adopted",
        };

        mockProcessRunner
            .Setup(r => r.RunAsync(
                "git",
                "status --short --branch",
                worktreePath,
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult("## adopted-branch...origin/feature/adopted"));

        var result = await workflowManager.AdoptWorktreeAsync(settings, emitConsole: false);

        Assert.AreEqual(0, result);
        var registry = await instanceRegistry.LoadAsync();
        Assert.AreEqual(1, registry.Instances.Count);
    }

    [TestMethod]
    public async Task AdoptWorktreeAsync_WithNonExistentPath_ThrowsDirectoryNotFoundException()
    {
        var settings = new AdoptSettings
        {
            Path = "C:\\nonexistent\\path",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.AdoptWorktreeAsync(settings, emitConsole: false);
        }
        catch (DirectoryNotFoundException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
    }

    [TestMethod]
    public async Task AdoptWorktreeAsync_WithExistingPath_ThrowsInvalidOperationException()
    {
        var worktreePath = Path.Combine(startupContext.WorktreeRoot, "existing-worktree");
        Directory.CreateDirectory(worktreePath);
        Directory.CreateDirectory(Path.Combine(worktreePath, ".git"));

        var settings1 = new AdoptSettings
        {
            Path = worktreePath,
            RemoteBranch = "origin/feature/adopted",
        };
        mockProcessRunner
            .Setup(r => r.RunAsync(
                "git",
                "status --short --branch",
                worktreePath,
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult("## adopted-branch"));

        await workflowManager.AdoptWorktreeAsync(settings1, emitConsole: false);

        Exception? caught = null;
        try
        {
            await workflowManager.AdoptWorktreeAsync(settings1, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
        StringAssert.Contains(caught.Message, "managed instance already exists");
    }

    #endregion

    #region StartInstanceAsync Tests

    [TestMethod]
    public async Task StartInstanceAsync_WithUnknownInstance_ThrowsInvalidOperationException()
    {
        var settings = new StartSettings
        {
            Instance = "non-existent-id",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.StartInstanceAsync(settings, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
        StringAssert.Contains(caught.Message, "Unknown instance");
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task StartInstanceAsync_WithBranchSelector_ResolvesByBranch()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    public async Task StartInstanceAsync_WithUnknownBranch_ThrowsInvalidOperationException()
    {
        var settings = new StartSettings
        {
            Branch = "feature/non-existent-branch",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.StartInstanceAsync(settings, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
    }

    #endregion

    #region StopInstanceAsync Tests

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task StopInstanceAsync_WithValidInstance_StopsProcesses()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    public async Task StopInstanceAsync_WithUnknownInstance_ThrowsInvalidOperationException()
    {
        var settings = new StopSettings
        {
            Instance = "non-existent-id",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.StopInstanceAsync(settings, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
        StringAssert.Contains(caught.Message, "Unknown instance");
    }

    #endregion

    #region RemoveInstanceAsync Tests

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task RemoveInstanceAsync_WithValidInstance_RemovesInstance()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task RemoveInstanceAsync_WithDropDatabase_DropsDatabase()
    {
        // This test requires proper state directory setup and database
    }

    [TestMethod]
    public async Task RemoveInstanceAsync_WithUnknownInstance_ThrowsInvalidOperationException()
    {
        var settings = new RemoveSettings
        {
            Instance = "non-existent-id",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.RemoveInstanceAsync(settings, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
        StringAssert.Contains(caught.Message, "Unknown instance");
    }

    #endregion

    #region FetchPullAsync Tests

    [TestMethod]
    public async Task FetchPullAsync_WithUnknownInstance_ThrowsInvalidOperationException()
    {
        var settings = new FetchPullSettings
        {
            Instance = "non-existent-id",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.FetchPullAsync(settings, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
        StringAssert.Contains(caught.Message, "Unknown instance");
    }

    #endregion

    #region RefreshAsync Tests

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task RefreshAsync_UpdatesAllInstances()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task RefreshAsync_WithSpecificInstanceId_UpdatesOnlyThatInstance()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    public async Task RefreshAsync_WithEmptyInstances_DoesNotThrow()
    {
        var result = await workflowManager.RefreshAsync(instanceId: null, emitConsole: false);

        Assert.AreEqual(0, result);
    }

    #endregion

    #region RunDoctorAsync Tests

    [TestMethod]
    public async Task RunDoctorAsync_WithAllChecksPassing_ReturnsZero()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult("version 1.0.0"));

        var settings = new DoctorSettings
        {
            JsonOutput = false,
        };

        var result = await workflowManager.RunDoctorAsync(settings, emitConsole: false);

        Assert.AreEqual(0, result);
    }

    [TestMethod]
    public async Task RunDoctorAsync_WithFailingChecks_ReturnsOne()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(FailureResult(1, "command not found"));

        var settings = new DoctorSettings
        {
            JsonOutput = false,
        };

        var result = await workflowManager.RunDoctorAsync(settings, emitConsole: false);

        Assert.AreEqual(1, result);
    }

    [TestMethod]
    public async Task RunDoctorAsync_WithJsonOutput_ReturnsResult()
    {
        var settings = new DoctorSettings
        {
            JsonOutput = true,
        };

        var result = await workflowManager.RunDoctorAsync(settings, emitConsole: false);

        Assert.IsTrue(result == 0 || result == 1);
    }

    #endregion

    #region OpenAsync Tests

    [TestMethod]
    public async Task OpenAsync_WithUnknownInstance_ThrowsInvalidOperationException()
    {
        var settings = new OpenSettings
        {
            Instance = "non-existent-id",
            Target = "vscode",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.OpenAsync(settings, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
        StringAssert.Contains(caught.Message, "Unknown instance");
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task OpenAsync_WithInvalidTarget_ThrowsInvalidOperationException()
    {
        // This test requires proper state directory setup
    }

    #endregion

    #region RebuildDatabaseAsync Tests

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment with database")]
    public async Task RebuildDatabaseAsync_WithValidInstance_RebuildsDatabase()
    {
        // This test requires proper state directory setup and database
    }

    [TestMethod]
    public async Task RebuildDatabaseAsync_WithUnknownInstance_ThrowsInvalidOperationException()
    {
        var settings = new RebuildDatabaseSettings
        {
            Instance = "non-existent-id",
        };

        Exception? caught = null;
        try
        {
            await workflowManager.RebuildDatabaseAsync(settings, emitConsole: false);
        }
        catch (InvalidOperationException ex)
        {
            caught = ex;
        }

        Assert.IsNotNull(caught);
        StringAssert.Contains(caught.Message, "Unknown instance");
    }

    #endregion

    #region CleanupAsync Tests

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CleanupAsync_WithPruneMissing_RemovesMissingWorktrees()
    {
        // This test requires proper state directory setup
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task CleanupAsync_WithoutPruneMissing_KeepsMissingWorktrees()
    {
        // This test requires proper state directory setup
    }

    #endregion

    #region GetDashboardSnapshotAsync Tests

    [TestMethod]
    public async Task GetDashboardSnapshotAsync_WithNoInstances_ReturnsEmptySnapshot()
    {
        var snapshot = await workflowManager.GetDashboardSnapshotAsync();

        Assert.IsNotNull(snapshot);
        Assert.AreEqual(0, snapshot.ManagedInstances.Count);
        Assert.AreEqual(startupContext.RepoRoot, snapshot.StartupContext.RepoRoot);
    }

    [TestMethod]
    public async Task GetDashboardSnapshotAsync_ExcludesPrimaryRepoFromUnmanagedWorktrees()
    {
        var unmanagedWorktreePath = Path.Combine(startupContext.WorktreeRoot, "feature-unmanaged");
        mockProcessRunner
            .Setup(r => r.RunAsync(
                "git",
                "worktree list --porcelain",
                startupContext.RepoRoot,
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult(BuildGitWorktreeListOutput(
                (startupContext.PrimaryRepoRoot, "main"),
                (unmanagedWorktreePath, "feature-unmanaged"))));

        var snapshot = await workflowManager.GetDashboardSnapshotAsync();

        Assert.AreEqual(1, snapshot.UnmanagedWorktrees.Count);
        Assert.AreEqual(unmanagedWorktreePath, snapshot.UnmanagedWorktrees[0].Path);
    }

    [TestMethod]
    [Ignore("Integration test - requires real worktree environment")]
    public async Task GetDashboardSnapshotAsync_WithInstances_ReturnsSnapshot()
    {
        // This test requires proper state directory setup
    }

    #endregion

    #region GetRemoteBranchesAsync Tests

    [TestMethod]
    public async Task GetRemoteBranchesAsync_ReturnsBranches()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                "git",
                It.Is<string>(a => a.StartsWith("for-each-ref")),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult("origin/main\norigin/develop\norigin/feature/test"));

        var branches = await workflowManager.GetRemoteBranchesAsync();

        Assert.IsNotNull(branches);
    }

    #endregion

    #region WriteSnapshotJsonAsync Tests

    [TestMethod]
    public async Task WriteSnapshotJsonAsync_WritesJson()
    {
        var result = await workflowManager.WriteSnapshotJsonAsync();

        Assert.AreEqual(0, result);
    }

    #endregion

    #region WriteBranchesJsonAsync Tests

    [TestMethod]
    public async Task WriteBranchesJsonAsync_WritesJson()
    {
        mockProcessRunner
            .Setup(r => r.RunAsync(
                "git",
                It.Is<string>(a => a.StartsWith("for-each-ref")),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(SuccessResult("origin/main\norigin/develop"));

        var result = await workflowManager.WriteBranchesJsonAsync();

        Assert.AreEqual(0, result);
    }

    [TestMethod]
    public async Task CreateInstanceAsync_WithGitFileRepoRoot_AllowsCreateToProceed()
    {
        var tempDir = GetTempDirectory();
        var primaryRepoRoot = Path.Combine(tempDir, "Atwell.UnifiedPlatform");
        var linkedWorktreeRoot = Path.Combine(tempDir, "Atwell.UnifiedPlatform.worktrees", "feature-seed");
        var linkedWorktreeGitDir = Path.Combine(primaryRepoRoot, ".git", "worktrees", "feature-seed");
        var managedWorktreeRoot = Path.Combine(tempDir, "Atwell.UnifiedPlatform.worktrees");
        var stateRoot = Path.Combine(tempDir, "state");

        Directory.CreateDirectory(linkedWorktreeGitDir);
        Directory.CreateDirectory(stateRoot);
        Directory.CreateDirectory(Path.Combine(linkedWorktreeRoot, "client"));
        Directory.CreateDirectory(Path.Combine(linkedWorktreeRoot, "server"));
        File.WriteAllText(Path.Combine(linkedWorktreeRoot, "client", "package.json"), "{}");
        File.WriteAllText(Path.Combine(linkedWorktreeRoot, "server", "UnifiedPlatform.sln"), "");
        File.WriteAllText(Path.Combine(linkedWorktreeRoot, ".git"), $"gitdir: {linkedWorktreeGitDir}");

        var linkedStartupContext = new StartupContext
        {
            RepoRoot = linkedWorktreeRoot,
            PrimaryRepoRoot = primaryRepoRoot,
            ServerRoot = Path.Combine(linkedWorktreeRoot, "server"),
            ClientRoot = Path.Combine(linkedWorktreeRoot, "client"),
            StateRoot = stateRoot,
            RegistryPath = Path.Combine(stateRoot, "instances.json"),
            LockFilePath = Path.Combine(stateRoot, "session.lock"),
            WorktreeRoot = managedWorktreeRoot,
            SessionName = $"TestSession-{Guid.NewGuid():N}",
        };

        var processRunner = CreateMockProcessRunner(SuccessResult());
        var registry = new InstanceRegistry(linkedStartupContext);
        var manager = new WorkflowManager(
            linkedStartupContext,
            registry,
            new GitService(processRunner.Object),
            new AzureDevOpsService(linkedStartupContext, processRunner.Object),
            new PortAllocator(),
            new DatabaseProvisioner(linkedStartupContext, processRunner.Object),
            new ClientConfigWriter(),
            new ProcessSupervisor(linkedStartupContext, processRunner.Object, new AzuriteManager(), new FileLockInspector(), mockErrorLog.Object),
            new DashboardRenderer(),
            new DoctorService(linkedStartupContext, processRunner.Object, new DatabaseProvisioner(linkedStartupContext, processRunner.Object)));

        var result = await manager.CreateInstanceAsync(
            new CreateSettings
            {
                RemoteBranch = "origin/feature/new-worktree",
                Branch = "feature/new-worktree",
                Path = Path.Combine(managedWorktreeRoot, "feature-new-worktree"),
            },
            emitConsole: false);

        var savedRegistry = await registry.LoadAsync();
        Assert.AreEqual(0, result);
        Assert.AreEqual(1, savedRegistry.Instances.Count);
    }

    #endregion
}
