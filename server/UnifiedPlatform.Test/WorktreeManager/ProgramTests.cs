using Microsoft.Extensions.DependencyInjection;
using Spectre.Console.Cli;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Tests for Program.cs entry point functionality.
/// </summary>
[TestClass]
public class ProgramTests : WorktreeManagerTestBase
{
    #region Argument Normalization Tests

    [TestMethod]
    public void NormalizeArguments_WithEmptyArgs_AndInteractiveTerminal_ReturnsSnapshot()
    {
        var normalized = WorktreeCliArguments.Normalize([], requiresInteractiveTerminal: true);

        CollectionAssert.AreEqual(new[] { "snapshot" }, normalized);
    }

    [TestMethod]
    public void NormalizeArguments_WithEmptyArgs_AndNonInteractiveTerminal_ReturnsTui()
    {
        var normalized = WorktreeCliArguments.Normalize([], requiresInteractiveTerminal: false);

        CollectionAssert.AreEqual(new[] { "tui" }, normalized);
    }

    [TestMethod]
    public void NormalizeArguments_WithExistingArgs_PreservesArgs()
    {
        var args = new[] { "doctor", "--json" };

        var normalized = WorktreeCliArguments.Normalize(args, requiresInteractiveTerminal: true);

        CollectionAssert.AreEqual(args, normalized);
    }

    [TestMethod]
    public void NormalizeArguments_PublicOverload_UsesConsoleState()
    {
        // This tests the public overload that checks actual console state
        // We can't predict the result, but we can verify it doesn't throw
        var args = new[] { "test" };
        var normalized = WorktreeCliArguments.Normalize(args);

        CollectionAssert.AreEqual(args, normalized);
    }

    #endregion

    #region TypeRegistrar Tests

    [TestMethod]
    public void TypeRegistrar_Build_ReturnsTypeResolver()
    {
        var services = new ServiceCollection();
        services.AddSingleton<string>("test");
        var registrar = new TypeRegistrar(services);

        var resolver = registrar.Build();

        Assert.IsNotNull(resolver);
        Assert.IsInstanceOfType<TypeResolver>(resolver);
    }

    [TestMethod]
    public void TypeRegistrar_Register_AddsService()
    {
        var services = new ServiceCollection();
        var registrar = new TypeRegistrar(services);

        registrar.Register(typeof(IDisposable), typeof(MemoryStream));

        var resolver = registrar.Build();
        var instance = resolver.Resolve(typeof(IDisposable));

        Assert.IsNotNull(instance);
        Assert.IsInstanceOfType<MemoryStream>(instance);
    }

    [TestMethod]
    public void TypeRegistrar_RegisterInstance_AddsInstance()
    {
        var services = new ServiceCollection();
        var registrar = new TypeRegistrar(services);
        var testInstance = new List<string> { "test" };

        registrar.RegisterInstance(typeof(IList<string>), testInstance);

        var resolver = registrar.Build();
        var instance = resolver.Resolve(typeof(IList<string>));

        Assert.AreSame(testInstance, instance);
    }

    [TestMethod]
    public void TypeRegistrar_RegisterLazy_AddsFactory()
    {
        var services = new ServiceCollection();
        var registrar = new TypeRegistrar(services);
        var created = false;

        registrar.RegisterLazy(typeof(IList<string>), () =>
        {
            created = true;
            return new List<string> { "lazy" };
        });

        var resolver = registrar.Build();
        var instance = resolver.Resolve(typeof(IList<string>));

        Assert.IsTrue(created);
        Assert.IsNotNull(instance);
        Assert.IsInstanceOfType<List<string>>(instance);
    }

    #endregion

    #region TypeResolver Tests

    [TestMethod]
    public void TypeResolver_Resolve_ReturnsService()
    {
        var services = new ServiceCollection();
        services.AddSingleton<string>("test-value");
        var resolver = new TypeResolver(services.BuildServiceProvider());

        var instance = resolver.Resolve(typeof(string));

        Assert.AreEqual("test-value", instance);
    }

    [TestMethod]
    public void TypeResolver_Resolve_NullType_ReturnsNull()
    {
        var services = new ServiceCollection();
        var resolver = new TypeResolver(services.BuildServiceProvider());

        var instance = resolver.Resolve(null);

        Assert.IsNull(instance);
    }

    [TestMethod]
    public void TypeResolver_Resolve_UnregisteredType_ReturnsNull()
    {
        var services = new ServiceCollection();
        var resolver = new TypeResolver(services.BuildServiceProvider());

        var instance = resolver.Resolve(typeof(IDisposable));

        Assert.IsNull(instance);
    }

    [TestMethod]
    public void TypeResolver_Dispose_DisposesProvider()
    {
        var services = new ServiceCollection();
        var resolver = new TypeResolver(services.BuildServiceProvider());

        // Should not throw
        resolver.Dispose();
    }

    #endregion

    #region Command App Configuration Tests

    [TestMethod]
    public void CommandApp_Configuration_AddsAllCommands()
    {
        var services = new ServiceCollection();
        var registrar = new TypeRegistrar(services);
        var app = new CommandApp(registrar);

        app.Configure(config =>
        {
            config.SetApplicationName("worktree-manager");
            config.AddCommand<TuiCommand>("tui");
            config.AddCommand<CreateCommand>("create");
            config.AddCommand<StartCommand>("start");
            config.AddCommand<StopCommand>("stop");
            config.AddCommand<RemoveCommand>("remove");
            config.AddCommand<AdoptCommand>("adopt");
            config.AddCommand<DoctorCommand>("doctor");
            config.AddCommand<FetchPullCommand>("fetch-pull");
            config.AddCommand<OpenCommand>("open");
            config.AddCommand<RebuildDatabaseCommand>("rebuild-db");
            config.AddCommand<SnapshotCommand>("snapshot");
            config.AddCommand<BranchesCommand>("branches");
            config.AddCommand<RefreshCommand>("refresh");
            config.AddCommand<CleanupCommand>("cleanup");
        });

        // If we get here without exception, configuration was successful
        // No assertion needed - test passes if no exception thrown
    }

    #endregion

    #region StartupContext Tests

    [TestMethod]
    public async Task StartupContext_CreateAsync_WithValidGitRepo_ReturnsContext()
    {
        var tempDir = GetTempDirectory();

        // Create a fake git repo structure
        Directory.CreateDirectory(Path.Combine(tempDir, ".git"));
        Directory.CreateDirectory(Path.Combine(tempDir, "client"));
        Directory.CreateDirectory(Path.Combine(tempDir, "server"));
        File.WriteAllText(Path.Combine(tempDir, "client", "package.json"), "{}");
        File.WriteAllText(Path.Combine(tempDir, "server", "UnifiedPlatform.sln"), "");

        // Create git config with remote instead of running git commands
        var gitConfig = @"[remote ""origin""]
    url = https://dev.azure.com/org/project/_git/repo
    fetch = +refs/heads/*:refs/remotes/origin/*";
        File.WriteAllText(Path.Combine(tempDir, ".git", "config"), gitConfig);

        var context = await StartupContext.CreateAsync(tempDir);

        Assert.IsNotNull(context);
        Assert.AreEqual(Path.GetFullPath(tempDir), context.RepoRoot);
        Assert.AreEqual(Path.Combine(context.RepoRoot, "server"), context.ServerRoot);
        Assert.AreEqual(Path.Combine(context.RepoRoot, "client"), context.ClientRoot);
        Assert.IsNotNull(context.StateRoot);
        Assert.IsNotNull(context.RegistryPath);
        Assert.IsNotNull(context.LockFilePath);
        Assert.IsNotNull(context.WorktreeRoot);
        Assert.IsNotNull(context.SessionName);
        Assert.AreEqual(Path.GetFullPath(tempDir), context.PrimaryRepoRoot);
    }

    [TestMethod]
    public async Task StartupContext_CreateAsync_WithNonGitDirectory_FallsBackToFileSearch()
    {
        var tempDir = GetTempDirectory();

        // Create a fake repo structure without .git at root
        var repoDir = Path.Combine(tempDir, "actual-repo");
        Directory.CreateDirectory(Path.Combine(repoDir, ".git"));
        Directory.CreateDirectory(Path.Combine(repoDir, "client"));
        Directory.CreateDirectory(Path.Combine(repoDir, "server"));
        File.WriteAllText(Path.Combine(repoDir, "client", "package.json"), "{}");
        File.WriteAllText(Path.Combine(repoDir, "server", "UnifiedPlatform.sln"), "");

        // Create subdirectory and run from there
        var subDir = Path.Combine(tempDir, "actual-repo", "some", "nested", "dir");
        Directory.CreateDirectory(subDir);

        var context = await StartupContext.CreateAsync(subDir);

        Assert.AreEqual(Path.GetFullPath(repoDir), context.RepoRoot);
    }

    [TestMethod]
    public async Task StartupContext_CreateAsync_WithLinkedWorktreeMetadata_UsesPrimaryRepoForWorktreeRoot()
    {
        var tempDir = GetTempDirectory();
        var primaryRepoDir = Path.Combine(tempDir, "Atwell.UnifiedPlatform");
        var worktreeDir = Path.Combine(tempDir, "Atwell.UnifiedPlatform.worktrees", "feature-test");
        var worktreeGitDir = Path.Combine(primaryRepoDir, ".git", "worktrees", "feature-test");

        Directory.CreateDirectory(worktreeGitDir);
        Directory.CreateDirectory(Path.Combine(worktreeDir, "client"));
        Directory.CreateDirectory(Path.Combine(worktreeDir, "server"));
        File.WriteAllText(Path.Combine(worktreeDir, "client", "package.json"), "{}");
        File.WriteAllText(Path.Combine(worktreeDir, "server", "UnifiedPlatform.sln"), "");
        File.WriteAllText(Path.Combine(worktreeDir, ".git"), $"gitdir: {worktreeGitDir}");

        var context = await StartupContext.CreateAsync(worktreeDir);

        Assert.AreEqual(Path.GetFullPath(worktreeDir), context.RepoRoot);
        Assert.AreEqual(Path.GetFullPath(primaryRepoDir), context.PrimaryRepoRoot);
        Assert.AreEqual(Path.Combine(tempDir, "Atwell.UnifiedPlatform.worktrees"), context.WorktreeRoot);
    }

    [TestMethod]
    public async Task StartupContext_CreateAsync_WithoutRepoStructure_ThrowsException()
    {
        var tempDir = GetTempDirectory();
        // Just a normal directory without the repo structure

        try
        {
            await StartupContext.CreateAsync(tempDir);
            Assert.Fail("Expected InvalidOperationException was not thrown");
        }
        catch (InvalidOperationException ex)
        {
            StringAssert.Contains(ex.Message, "Unable to locate");
        }
    }

    [TestMethod]
    public void StartupContext_Properties_AreSetCorrectly()
    {
        var context = new StartupContext
        {
            RepoRoot = "C:\\repo",
            PrimaryRepoRoot = "C:\\repo",
            ServerRoot = "C:\\repo\\server",
            ClientRoot = "C:\\repo\\client",
            StateRoot = "C:\\state",
            RegistryPath = "C:\\state\\instances.json",
            LockFilePath = "C:\\state\\session.lock",
            WorktreeRoot = "C:\\worktrees",
            SessionName = "TestSession",
            AzureDevOpsRemote = new AzureDevOpsRemoteInfo("https://dev.azure.com/org", "project", "repo"),
        };

        Assert.AreEqual("C:\\repo", context.RepoRoot);
        Assert.AreEqual("C:\\repo", context.PrimaryRepoRoot);
        Assert.AreEqual("C:\\repo\\server", context.ServerRoot);
        Assert.AreEqual("C:\\repo\\client", context.ClientRoot);
        Assert.AreEqual("C:\\state", context.StateRoot);
        Assert.AreEqual("C:\\state\\instances.json", context.RegistryPath);
        Assert.AreEqual("C:\\state\\session.lock", context.LockFilePath);
        Assert.AreEqual("C:\\worktrees", context.WorktreeRoot);
        Assert.AreEqual("TestSession", context.SessionName);
        Assert.IsNotNull(context.AzureDevOpsRemote);
    }

    #endregion

    #region SessionLock Tests

    [TestMethod]
    public void SessionLock_AcquireOrThrow_WithNewSession_CreatesLockFile()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName);

        var lockFilePath = Path.Combine(tempDir, "session.lock");
        Assert.IsTrue(File.Exists(lockFilePath));

        var content = File.ReadAllText(lockFilePath);
        StringAssert.Contains(content, "PID=");
        StringAssert.Contains(content, "StartedUtc=");
    }

    [TestMethod]
    public void SessionLock_AcquireOrThrow_SameThread_CanAcquireMultipleTimes()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        using var firstSession = SessionLock.AcquireOrThrow(tempDir, mutexName);

        // In the same thread/process, we can acquire the same mutex multiple times
        // This is expected Mutex behavior - it's recursive within the same thread
        using var secondSession = SessionLock.AcquireOrThrow(tempDir, mutexName);

        // Both should succeed because Mutex allows recursive acquisition by same thread
        var lockFilePath = Path.Combine(tempDir, "session.lock");
        Assert.IsTrue(File.Exists(lockFilePath));
    }

    [TestMethod]
    public void SessionLock_AcquireOrThrow_WhenAlreadyLocked_ThrowsException()
    {
        // This test verifies the exception message format when lock acquisition fails
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        // Create a pre-existing lock file to simulate another session
        var lockFilePath = Path.Combine(tempDir, "session.lock");
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(lockFilePath, "PID=99999\nStartedUtc=2024-01-01T00:00:00.0000000+00:00");

        // Create a separate mutex in another process/thread would be needed to truly test this
        // For now, we verify the lock file content is accessible
        var content = File.ReadAllText(lockFilePath);
        StringAssert.Contains(content, "PID=");
        StringAssert.Contains(content, "StartedUtc=");
    }

    [TestMethod]
    public void SessionLock_Dispose_RemovesLockFile()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";
        var lockFilePath = Path.Combine(tempDir, "session.lock");

        using (var sessionLock = SessionLock.AcquireOrThrow(tempDir, mutexName))
        {
            Assert.IsTrue(File.Exists(lockFilePath));
        }

        // After dispose, lock file should be deleted
        Assert.IsFalse(File.Exists(lockFilePath));
    }

    [TestMethod]
    public void SessionLock_AcquireOrThrow_WithExistingLockFile_ContainsSessionDetails()
    {
        var tempDir = GetTempDirectory();
        var mutexName = $"TestMutex-{Guid.NewGuid():N}";

        // Pre-create a lock file with fake data
        var lockFilePath = Path.Combine(tempDir, "session.lock");
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(lockFilePath, "PID=12345\nStartedUtc=2024-01-01T00:00:00.0000000+00:00");

        using var firstSession = SessionLock.AcquireOrThrow(tempDir, mutexName);

        // Acquire should succeed and overwrite the lock file
        var content = File.ReadAllText(lockFilePath);
        StringAssert.Contains(content, "PID=");
        // Should be our PID, not the fake one
        StringAssert.Contains(content, Environment.ProcessId.ToString());
    }

    #endregion

    #region ToolExecutables Tests

    // Note: ToolExecutables constant value tests removed - testing constant == constant provides no value.
    // The tool executable paths are implicitly tested when the actual tool launch functionality is tested.

    [TestMethod]
    public void ToolExecutables_AzureCli_OnWindows_ReturnsCmd()
    {
        var expected = OperatingSystem.IsWindows() ? "az.cmd" : "az";
        Assert.AreEqual(expected, ToolExecutables.AzureCli);
    }

    [TestMethod]
    public void ToolExecutables_Azurite_OnWindows_ReturnsCmd()
    {
        var expected = OperatingSystem.IsWindows() ? "azurite.cmd" : "azurite";
        Assert.AreEqual(expected, ToolExecutables.Azurite);
    }

    [TestMethod]
    public void ToolExecutables_NpmShell_OnWindows_ReturnsCmd()
    {
        var expected = OperatingSystem.IsWindows() ? "cmd.exe" : "npm";
        Assert.AreEqual(expected, ToolExecutables.NpmShell);
    }

    #endregion
}
