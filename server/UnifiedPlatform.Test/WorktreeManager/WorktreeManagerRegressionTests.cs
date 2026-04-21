using System.Text.Json;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
public class WorktreeManagerRegressionTests
{
    [TestMethod]
    public void BuildInstanceConnectionString_PreservesConfiguredSqlServerSettings()
    {
        var repoRoot = CreateTempDirectory();

        try
        {
            Directory.CreateDirectory(Path.Combine(repoRoot, "server", "UnifiedPlatform.WebApi"));
            File.WriteAllText(
                Path.Combine(repoRoot, "server", "UnifiedPlatform.WebApi", "appsettings.Development.json"),
                """
                {
                  "ConnectionStrings": {
                    "unifiedPlatformConnectionString": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=UnifiedPlatform;Integrated Security=True;TrustServerCertificate=True;Encrypt=False;Application Name=WorktreeManagerTests;"
                  }
                }
                """);

            var connectionString = WorktreeConnectionStrings.BuildInstanceConnectionString(
                new ManagedInstanceRecord { DatabaseName = "UnifiedPlatform_inst_1" },
                repoRoot);
            var builder = new SqlConnectionStringBuilder(connectionString);

            Assert.AreEqual("(localdb)\\MSSQLLocalDB", builder.DataSource);
            Assert.AreEqual("UnifiedPlatform_inst_1", builder.InitialCatalog);
            Assert.AreEqual("WorktreeManagerTests", builder.ApplicationName);
            Assert.IsTrue(builder.IntegratedSecurity);
            Assert.IsFalse(builder.Encrypt);
        }
        finally
        {
            DeleteDirectory(repoRoot);
        }
    }

    [TestMethod]
    public async Task WriteAsync_WritesRuntimeConfigOnlyToHiddenPath()
    {
        var worktreePath = CreateTempDirectory();

        try
        {
            var writer = new ClientConfigWriter();
            var instance = new ManagedInstanceRecord { WorktreePath = worktreePath };

            await writer.WriteAsync(instance, "https://localhost:4312");

            var hiddenPath = Path.Combine(worktreePath, "client", "public", ".up-local", "client-runtime.json");

            Assert.IsTrue(File.Exists(hiddenPath));

            var payload = JsonDocument.Parse(await File.ReadAllTextAsync(hiddenPath));
            Assert.AreEqual("https://localhost:4312", payload.RootElement.GetProperty("apiUrl").GetString());
        }
        finally
        {
            DeleteDirectory(worktreePath);
        }
    }

    [TestMethod]
    public void BuildCreateWorktreeArgumentCandidates_IncludesExistingLocalBranchFallback()
    {
        var arguments = GitService.BuildCreateWorktreeArgumentCandidates(
            "C:\\worktrees\\feature-foo",
            "feature/foo",
            "feature/foo");

        CollectionAssert.AreEqual(
            new[]
            {
                "worktree add -b \"feature/foo\" \"C:\\worktrees\\feature-foo\" \"origin/feature/foo\"",
                "worktree add -b \"feature/foo\" \"C:\\worktrees\\feature-foo\" \"feature/foo\"",
                "worktree add \"C:\\worktrees\\feature-foo\" \"feature/foo\"",
            },
            arguments.ToArray());
    }

    [TestMethod]
    public void CompleteTransientBusyState_ClearsShellManagedBusyState()
    {
        var state = new WorktreeDashboardState();
        state.SetStatus("Started feature/test.");
        state.BeginBusy("Loading branches...");

        WorktreeManagerTuiApp.CompleteTransientBusyState(state, "Loading branches...", "Started feature/test.");

        Assert.IsFalse(state.IsBusy);
        Assert.IsNull(state.BusyMessage);
        Assert.AreEqual("Started feature/test.", state.StatusMessage);
    }

    [TestMethod]
    public void CompleteManagedBusyState_ClearsControllerManagedProgress()
    {
        var state = new WorktreeDashboardState();
        state.SetStatus("Ready");
        state.BeginBusy("Starting instance...");
        state.UpdateBusy("Starting Web API...");

        WorktreeManagerTuiApp.CompleteManagedBusyState(state);

        Assert.IsFalse(state.IsBusy);
        Assert.AreEqual("Ready", state.StatusMessage);
    }

    [TestMethod]
    public void Normalize_WhenRegistryContainsNullCollectionsAndNestedValues_KeepsStateUsable()
    {
        var registry = new AppRegistry
        {
            Instances =
            [
                new ManagedInstanceRecord
                {
                    Id = null!,
                    LocalBranch = null!,
                    WorktreePath = null!,
                    DatabaseName = null!,
                    AzuriteDataPath = null!,
                    Ports = null!,
                    Processes = null!,
                },
            ],
        };

        var normalized = registry.Normalize();
        var instance = normalized.Instances.Single();
        var snapshot = new DashboardSnapshot(
            new StartupContextSnapshot("C:\\repo", "C:\\state"),
            [new InstanceSnapshot(instance, GitStatusSnapshot.Missing("unknown"), RuntimeStatus.Stopped)],
            [],
            DateTimeOffset.UtcNow);
        var state = new WorktreeDashboardState();

        state.ApplySnapshot(snapshot);

        Assert.AreEqual(string.Empty, instance.Id);
        Assert.AreEqual(string.Empty, instance.LocalBranch);
        Assert.IsNotNull(instance.Ports);
        Assert.IsNotNull(instance.Processes);
        Assert.AreEqual(0, instance.Processes.Count);
        Assert.AreEqual(0, state.GetSelectedProcessIndex());
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
