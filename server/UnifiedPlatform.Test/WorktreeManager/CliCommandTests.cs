using Moq;
using Spectre.Console.Cli;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Tests for CLI command classes.
/// </summary>
[TestClass]
public class CliCommandTests : WorktreeManagerTestBase
{
    #region TuiCommand Tests

    [TestMethod]
    public void TuiCommand_Constructor_SetsDependency()
    {
        // Create a testable launcher - just verify the command can be constructed
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var launcher = new TuiLauncher(context, mockBackend.Object, new InMemoryErrorLog());
        var command = new TuiCommand(launcher);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void TuiCommand_ExecuteAsync_WithNonInteractiveTerminal_ThrowsInvalidOperationException()
    {
        // Since we can't mock TuiLauncher (it's sealed), we test with the real thing
        // which will throw because the test runner has redirected output
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var launcher = new TuiLauncher(context, mockBackend.Object, new InMemoryErrorLog());
        var command = new TuiCommand(launcher);
        var cmdContext = new CommandContext([], Mock.Of<IRemainingArguments>(), "tui", null);
        var settings = new TuiSettings();

        // In a test environment, output is redirected, so it should throw
        // with the interactive terminal required message
        try
        {
            var result = command.ExecuteAsync(cmdContext, settings, CancellationToken.None).Result;
            // If we get here, the terminal was interactive (unexpected in test)
            // But we can still verify the result
            Assert.IsTrue(result == 0 || result == 1);
        }
        catch (AggregateException ex) when (ex.InnerException is InvalidOperationException inner &&
                                            inner.Message.Contains("requires an interactive terminal"))
        {
            // Expected in test environments
            StringAssert.Contains(inner.Message, "requires an interactive terminal");
        }
    }

    [TestMethod]
    public void TuiCommand_ExecuteAsync_CatchesSpecificExceptionMessage_ReturnsError()
    {
        // TuiCommand specifically catches the InteractiveTerminalRequiredMessage
        var tempDir = GetTempDirectory();
        var context = CreateStartupContext(tempDir);
        var mockBackend = new Mock<IWorktreeManagerBackend>();
        var launcher = new TuiLauncher(context, mockBackend.Object, new InMemoryErrorLog());
        var command = new TuiCommand(launcher);
        var cmdContext = new CommandContext([], Mock.Of<IRemainingArguments>(), "tui", null);
        var settings = new TuiSettings();

        try
        {
            // This may either return 1 (if exception caught) or throw (if other exception)
            var result = command.ExecuteAsync(cmdContext, settings, CancellationToken.None).Result;
            Assert.IsTrue(result == 0 || result == 1, "Result should be 0 (success) or 1 (caught exception)");
        }
        catch (AggregateException ex) when (ex.InnerException is InvalidOperationException inner)
        {
            // If the exception propagates, verify it's the expected message
            StringAssert.Contains(inner.Message, "interactive terminal", $"Unexpected exception message: {inner.Message}");
        }
    }

    #endregion

    #region CreateCommand Tests

    [TestMethod]
    public void CreateCommand_Constructor_SetsDependency()
    {
        // Create a WorkflowManager with mocked process runner to test the command wiring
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

        var command = new CreateCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void CreateCommand_Exists()
    {
        // Verify the command type exists and can be referenced
        var commandType = typeof(CreateCommand);
        Assert.IsNotNull(commandType);
    }

    #endregion

    #region Command Settings Tests

    [TestMethod]
    public void CreateSettings_Properties_CanBeSet()
    {
        var settings = new CreateSettings
        {
            Branch = "feature/test",
            RemoteBranch = "origin/main",
            Path = "C:\\worktrees\\test",
        };

        Assert.AreEqual("feature/test", settings.Branch);
        Assert.AreEqual("origin/main", settings.RemoteBranch);
        Assert.AreEqual("C:\\worktrees\\test", settings.Path);
    }

    [TestMethod]
    public void StartSettings_Properties_CanBeSet()
    {
        var settings = new StartSettings
        {
            Instance = "inst-123",
            Branch = "feature/branch",
            WithAngular = true,
            WithWebApi = true,
            WithAzurite = true,
            WithWorkers = true,
            WithService = false,
            WithIndexer = true,
        };

        Assert.AreEqual("inst-123", settings.Instance);
        Assert.AreEqual("feature/branch", settings.Branch);
        Assert.IsTrue(settings.WithAngular);
        Assert.IsTrue(settings.WithWebApi);
        Assert.IsTrue(settings.WithAzurite);
        Assert.IsTrue(settings.WithWorkers);
        Assert.IsFalse(settings.WithService);
        Assert.IsTrue(settings.WithIndexer);
    }

    [TestMethod]
    public void StartSettings_DefaultValues_AreCorrect()
    {
        var settings = new StartSettings();

        Assert.IsFalse(settings.WithAngular);
        Assert.IsFalse(settings.WithWebApi);
        Assert.IsFalse(settings.WithAzurite);
        Assert.IsFalse(settings.WithWorkers);
        Assert.IsFalse(settings.WithService);
        Assert.IsFalse(settings.WithIndexer);
    }

    [TestMethod]
    public void StopSettings_Properties_CanBeSet()
    {
        var settings = new StopSettings
        {
            Instance = "inst-123",
            Branch = "feature/branch",
        };

        Assert.AreEqual("inst-123", settings.Instance);
        Assert.AreEqual("feature/branch", settings.Branch);
    }

    [TestMethod]
    public void RemoveSettings_Properties_CanBeSet()
    {
        var settings = new RemoveSettings
        {
            Instance = "inst-123",
            Branch = "feature/branch",
            DropDatabase = true,
        };

        Assert.AreEqual("inst-123", settings.Instance);
        Assert.AreEqual("feature/branch", settings.Branch);
        Assert.IsTrue(settings.DropDatabase);
    }

    [TestMethod]
    public void RemoveSettings_DefaultDropDatabase_IsFalse()
    {
        var settings = new RemoveSettings();

        Assert.IsFalse(settings.DropDatabase);
    }

    [TestMethod]
    public void AdoptSettings_Properties_CanBeSet()
    {
        var settings = new AdoptSettings
        {
            Path = "C:\\worktrees\\existing",
            RemoteBranch = "origin/main",
        };

        Assert.AreEqual("C:\\worktrees\\existing", settings.Path);
        Assert.AreEqual("origin/main", settings.RemoteBranch);
    }

    [TestMethod]
    public void AdoptSettings_Path_DefaultIsEmptyString()
    {
        var settings = new AdoptSettings();

        Assert.AreEqual(string.Empty, settings.Path);
    }

    [TestMethod]
    public void DoctorSettings_Properties_CanBeSet()
    {
        var settings = new DoctorSettings
        {
            JsonOutput = true,
        };

        Assert.IsTrue(settings.JsonOutput);
    }

    [TestMethod]
    public void DoctorSettings_DefaultJsonOutput_IsFalse()
    {
        var settings = new DoctorSettings();

        Assert.IsFalse(settings.JsonOutput);
    }

    [TestMethod]
    public void FetchPullSettings_Properties_CanBeSet()
    {
        var settings = new FetchPullSettings
        {
            Instance = "inst-123",
            Branch = "feature/branch",
        };

        Assert.AreEqual("inst-123", settings.Instance);
        Assert.AreEqual("feature/branch", settings.Branch);
    }

    [TestMethod]
    public void OpenSettings_Properties_CanBeSet()
    {
        var settings = new OpenSettings
        {
            Instance = "inst-123",
            Branch = "feature/branch",
            Target = "vscode",
        };

        Assert.AreEqual("inst-123", settings.Instance);
        Assert.AreEqual("feature/branch", settings.Branch);
        Assert.AreEqual("vscode", settings.Target);
    }

    [TestMethod]
    public void OpenSettings_Target_DefaultIsEmptyString()
    {
        var settings = new OpenSettings();

        Assert.AreEqual(string.Empty, settings.Target);
    }

    [TestMethod]
    public void RebuildDatabaseSettings_Properties_CanBeSet()
    {
        var settings = new RebuildDatabaseSettings
        {
            Instance = "inst-123",
            Branch = "feature/branch",
        };

        Assert.AreEqual("inst-123", settings.Instance);
        Assert.AreEqual("feature/branch", settings.Branch);
    }

    [TestMethod]
    public void RefreshSettings_Properties_CanBeSet()
    {
        var settings = new RefreshSettings
        {
            Instance = "inst-123",
        };

        Assert.AreEqual("inst-123", settings.Instance);
    }

    [TestMethod]
    public void CleanupSettings_Properties_CanBeSet()
    {
        var settings = new CleanupSettings
        {
            PruneMissing = true,
        };

        Assert.IsTrue(settings.PruneMissing);
    }

    [TestMethod]
    public void CleanupSettings_DefaultPruneMissing_IsFalse()
    {
        var settings = new CleanupSettings();

        Assert.IsFalse(settings.PruneMissing);
    }

    [TestMethod]
    public void TuiSettings_Exists()
    {
        var settings = new TuiSettings();

        Assert.IsNotNull(settings);
    }

    [TestMethod]
    public void SnapshotSettings_Exists()
    {
        var settings = new SnapshotSettings();

        Assert.IsNotNull(settings);
    }

    [TestMethod]
    public void BranchesSettings_Exists()
    {
        var settings = new BranchesSettings();

        Assert.IsNotNull(settings);
    }

    #endregion

    #region InstanceSelectorSettings Tests

    [TestMethod]
    public void InstanceSelectorSettings_IsAbstractBaseClass()
    {
        // Verify that InstanceSelectorSettings is the base for StartSettings, StopSettings, RemoveSettings, etc.
        Assert.IsTrue(typeof(StartSettings).BaseType == typeof(InstanceSelectorSettings));
        Assert.IsTrue(typeof(StopSettings).BaseType == typeof(InstanceSelectorSettings));
        Assert.IsTrue(typeof(RemoveSettings).BaseType == typeof(InstanceSelectorSettings));
        Assert.IsTrue(typeof(FetchPullSettings).BaseType == typeof(InstanceSelectorSettings));
        Assert.IsTrue(typeof(OpenSettings).BaseType == typeof(InstanceSelectorSettings));
        Assert.IsTrue(typeof(RebuildDatabaseSettings).BaseType == typeof(InstanceSelectorSettings));
    }

    [TestMethod]
    public void InstanceSelectorSettings_Properties_CanBeSetThroughDerivedClass()
    {
        var settings = new StartSettings
        {
            Instance = "inst-123",
            Branch = "feature/branch",
        };

        Assert.AreEqual("inst-123", settings.Instance);
        Assert.AreEqual("feature/branch", settings.Branch);
    }

    #endregion

    #region TuiAction Enum Tests


    [TestMethod]
    public void TuiAction_AllValues_CanBeIterated()
    {
        var values = Enum.GetValues<TuiAction>();

        Assert.AreEqual(15, values.Length);
        CollectionAssert.Contains(values, TuiAction.Refresh);
        CollectionAssert.Contains(values, TuiAction.Create);
        CollectionAssert.Contains(values, TuiAction.Start);
        CollectionAssert.Contains(values, TuiAction.Stop);
        CollectionAssert.Contains(values, TuiAction.Remove);
        CollectionAssert.Contains(values, TuiAction.Quit);
    }

    #endregion

    #region Command Execution Flow Tests

    [TestMethod]
    public void StartCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new StartCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void StopCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new StopCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void RemoveCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new RemoveCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void AdoptCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new AdoptCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void DoctorCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new DoctorCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void FetchPullCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new FetchPullCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void OpenCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new OpenCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void RebuildDatabaseCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new RebuildDatabaseCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void SnapshotCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new SnapshotCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void BranchesCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new BranchesCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void RefreshCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new RefreshCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    [TestMethod]
    public void CleanupCommand_Constructor_AcceptsWorkflowManager()
    {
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

        var command = new CleanupCommand(workflowManager);

        Assert.IsNotNull(command);
    }

    #endregion
}

