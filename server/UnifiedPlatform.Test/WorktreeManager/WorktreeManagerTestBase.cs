using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Moq;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Base class for WorktreeManager tests providing common utilities, mock helpers, and test data factories.
/// All WorktreeManager test classes should inherit from this class.
/// </summary>
public abstract class WorktreeManagerTestBase : IDisposable
{
    private readonly List<string> tempDirectories = [];
    private bool disposed;

    /// <summary>
    /// Gets a unique temporary directory path that will be automatically cleaned up after the test.
    /// </summary>
    protected string GetTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"up-wtm-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        tempDirectories.Add(path);
        return path;
    }

    /// <summary>
    /// Creates a temporary file with the specified content. Returns the full path.
    /// </summary>
    protected string CreateTempFile(string content, string? extension = null)
    {
        var path = Path.Combine(GetTempDirectory(), $"testfile-{Guid.NewGuid():N}{extension ?? ".txt"}");
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>
    /// Creates a mock IProcessRunner that returns the specified result for any command.
    /// </summary>
    internal Mock<IProcessRunner> CreateMockProcessRunner(CommandResult result)
    {
        var mock = new Mock<IProcessRunner>();
        mock
            .Setup(runner => runner.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return mock;
    }

    /// <summary>
    /// Creates a mock IProcessRunner that returns different results based on command patterns.
    /// </summary>
    internal Mock<IProcessRunner> CreateMockProcessRunnerWithMappings(
        Dictionary<string, CommandResult> commandMappings)
    {
        var mock = new Mock<IProcessRunner>();
        mock
            .Setup(runner => runner.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string?>? env, CancellationToken ct) =>
            {
                var key = $"{fileName} {arguments}";
                foreach (var mapping in commandMappings)
                {
                    if (key.Contains(mapping.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        return mapping.Value;
                    }
                }
                return new CommandResult(0, string.Empty, string.Empty, key);
            });
        return mock;
    }

    /// <summary>
    /// Creates a mock IProcessRunner that captures all executed commands for later verification.
    /// </summary>
    internal Mock<IProcessRunner> CreateCapturingMockProcessRunner(
        List<ExecutedCommand>? capturedCommands = null,
        CommandResult? defaultResult = null)
    {
        var commands = capturedCommands ?? [];
        var mock = new Mock<IProcessRunner>();
        mock
            .Setup(runner => runner.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string?>? env, CancellationToken ct) =>
            {
                commands.Add(new ExecutedCommand(fileName, arguments, workingDirectory, env));
                return defaultResult ?? new CommandResult(0, string.Empty, string.Empty, $"{fileName} {arguments}");
            });
        return mock;
    }

    /// <summary>
    /// Creates a mock IProcessRunner that simulates launching processes by writing PID files.
    /// Use this for tests that exercise LaunchManagedProcessAsync.
    /// </summary>
    internal Mock<IProcessRunner> CreateProcessLaunchingMockProcessRunner(int fakeProcessId = 99999)
    {
        var mock = new Mock<IProcessRunner>();
        mock
            .Setup(runner => runner.RunAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string?>? env, CancellationToken ct) =>
            {
                // If this is a PowerShell call with a wrapper script, extract the PID path and write a fake PID
                if (fileName.Equals("powershell.exe", StringComparison.OrdinalIgnoreCase))
                {
                    // Extract the .ps1 file path from arguments like: -File "C:\...\webapi.ps1"
                    var pattern = @"-File ""([^""]+\.ps1)""";
                    var match = System.Text.RegularExpressions.Regex.Match(arguments, pattern);
                    if (match.Success)
                    {
                        var wrapperPath = match.Groups[1].Value;
                        var pidPath = Path.Combine(
                            Path.GetDirectoryName(wrapperPath)!,
                            Path.GetFileNameWithoutExtension(wrapperPath) + ".pid");

                        // Ensure directory exists and write fake PID
                        Directory.CreateDirectory(Path.GetDirectoryName(pidPath)!);
                        File.WriteAllText(pidPath, fakeProcessId.ToString());
                    }
                }

                return new CommandResult(0, string.Empty, string.Empty, $"{fileName} {arguments}");
            });
        return mock;
    }

    /// <summary>
    /// Creates a mock IErrorLog that captures logged errors.
    /// </summary>
    internal Mock<IErrorLog> CreateMockErrorLog()
    {
        var mock = new Mock<IErrorLog>();
        mock.Setup(log => log.Write(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<string?>()));
        return mock;
    }

    /// <summary>
    /// Creates a successful CommandResult with the specified stdout output.
    /// </summary>
    internal CommandResult SuccessResult(string stdout = "", string stderr = "", string commandLine = "")
        => new(0, stdout, stderr, commandLine);

    /// <summary>
    /// Creates a failed CommandResult with the specified error output.
    /// </summary>
    internal CommandResult FailureResult(int exitCode, string stderr, string stdout = "", string commandLine = "")
        => new(exitCode, stdout, stderr, commandLine);

    /// <summary>
    /// Builds a git worktree list --porcelain output from worktree entries.
    /// </summary>
    protected static string BuildGitWorktreeListOutput(params (string path, string? branch)[] worktrees)
    {
        var sb = new StringBuilder();
        foreach (var (path, branch) in worktrees)
        {
            sb.AppendLine($"worktree {path}");
            if (!string.IsNullOrEmpty(branch))
            {
                sb.AppendLine($"branch refs/heads/{branch}");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /// <summary>
    /// Builds a git status --short --branch output.
    /// </summary>
    protected static string BuildGitStatusOutput(
        string branch,
        string? trackingBranch = null,
        int ahead = 0,
        int behind = 0,
        int staged = 0,
        int modified = 0,
        int untracked = 0)
    {
        var sb = new StringBuilder();
        var trackingPart = trackingBranch is null ? string.Empty : $"...{trackingBranch}";
        var countsPart = (ahead, behind) switch
        {
            ( > 0, > 0) => $" [ahead {ahead}, behind {behind}]",
            ( > 0, 0) => $" [ahead {ahead}]",
            (0, > 0) => $" [behind {behind}]",
            _ => string.Empty,
        };
        sb.AppendLine($"## {branch}{trackingPart}{countsPart}");
        for (var i = 0; i < staged; i++) sb.AppendLine("A  file" + i);
        for (var i = 0; i < modified; i++) sb.AppendLine(" M file" + i);
        for (var i = 0; i < untracked; i++) sb.AppendLine("?? file" + i);
        return sb.ToString();
    }

    /// <summary>
    /// Builds git remote branch list output (one per line).
    /// </summary>
    protected static string BuildRemoteBranchesOutput(params string[] branches)
        => string.Join(Environment.NewLine, branches.Select(b => $"origin/{b}"));

    /// <summary>
    /// Creates a test ManagedInstanceRecord with default values.
    /// </summary>
    protected static ManagedInstanceRecord CreateInstanceRecord(
        string? id = null,
        string? branch = null,
        string? path = null,
        int basePort = 4300,
        params ManagedProcessRecord[] processes)
    {
        var instanceId = id ?? $"inst-{Guid.NewGuid():N}";
        var localBranch = branch ?? "feature/test";
        return new ManagedInstanceRecord
        {
            Id = instanceId,
            LocalBranch = localBranch,
            WorktreePath = path ?? $"C:\\worktrees\\{instanceId}",
            DatabaseName = $"UP_{instanceId.Replace("-", "_")}",
            RemoteBranch = "origin/main",
            AzuriteDataPath = $"C:\\azurite\\{instanceId}",
            Ports = PortBlock.Create(basePort),
            Processes = processes.ToList(),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            UpdatedAtUtc = DateTimeOffset.UtcNow,
        };
    }

    /// <summary>
    /// Creates a test ManagedProcessRecord.
    /// </summary>
    protected static ManagedProcessRecord CreateProcessRecord(
        ProcessKind kind,
        int processId,
        string? workingDirectory = null,
        string? commandLine = null)
        => new()
        {
            Kind = kind,
            ProcessId = processId,
            WorkingDirectory = workingDirectory ?? "C:\\worktrees\\test",
            CommandLine = commandLine ?? $"dotnet run --{kind}",
            StdOutLogPath = $"C:\\logs\\{kind}-{processId}.stdout.log",
            StdErrLogPath = $"C:\\logs\\{kind}-{processId}.stderr.log",
            StartedAtUtc = DateTimeOffset.UtcNow,
        };

    /// <summary>
    /// Creates a test AppRegistry with the specified instances.
    /// </summary>
    protected static AppRegistry CreateRegistry(params ManagedInstanceRecord[] instances)
        => new()
        {
            NextCandidateBase = 4300,
            Instances = instances.ToList(),
        };

    /// <summary>
    /// Creates a test StartupContext with temporary paths.
    /// </summary>
    internal StartupContext CreateStartupContext(string tempRoot)
        => new()
        {
            RepoRoot = tempRoot,
            PrimaryRepoRoot = tempRoot,
            ServerRoot = Path.Combine(tempRoot, "server"),
            ClientRoot = Path.Combine(tempRoot, "client"),
            StateRoot = Path.Combine(tempRoot, "state"),
            RegistryPath = Path.Combine(tempRoot, "state", "instances.json"),
            LockFilePath = Path.Combine(tempRoot, "state", "session.lock"),
            WorktreeRoot = Path.Combine(tempRoot, "worktrees"),
            SessionName = $"TestSession-{Guid.NewGuid():N}",
        };

    /// <summary>
    /// Creates a test GitStatusSnapshot.
    /// </summary>
    protected static GitStatusSnapshot CreateGitStatus(
        string branch = "feature/test",
        string? tracking = "origin/feature/test",
        int ahead = 0,
        int behind = 0,
        int staged = 0,
        int modified = 0,
        int untracked = 0,
        bool isMissing = false)
        => new(branch, tracking, ahead, behind, staged, modified, untracked, isMissing);

    /// <summary>
    /// Creates a test DashboardSnapshot.
    /// </summary>
    internal DashboardSnapshot CreateDashboardSnapshot(
        StartupContext? context = null,
        IReadOnlyList<ManagedInstanceRecord>? instances = null,
        IReadOnlyList<GitWorktreeInfo>? unmanagedWorktrees = null)
    {
        var startupContext = context ?? CreateStartupContext(GetTempDirectory());
        var managedInstances = instances ?? [];
        var worktrees = unmanagedWorktrees ?? [];
        return new DashboardSnapshot(
            new StartupContextSnapshot(startupContext.RepoRoot, startupContext.StateRoot),
            managedInstances.Select(r => new InstanceSnapshot(r, CreateGitStatus(r.LocalBranch), RuntimeStatus.Stopped)).ToList(),
            worktrees,
            DateTimeOffset.UtcNow);
    }

    /// <summary>
    /// Creates a test DoctorResult with the specified checks.
    /// </summary>
    protected static DoctorResult CreateDoctorResult(params (string name, bool success, string detail)[] checks)
        => new(checks.Select(c => new DoctorCheck(c.name, c.success, c.detail)).ToList());

    /// <summary>
    /// Creates an Azure DevOps PR JSON response.
    /// </summary>
    protected static string BuildPullRequestJson(
        int prId,
        string title,
        string status,
        string targetBranch,
        params (string name, int vote)[] reviewers)
    {
        var reviewerArray = reviewers.Select(r => new
        {
            displayName = r.name,
            vote = r.vote,
        }).ToArray();

        var pr = new[]
        {
            new
            {
                pullRequestId = prId,
                title,
                status,
                targetRefName = $"refs/heads/{targetBranch}",
                reviewers = reviewerArray,
            },
        };

        return JsonSerializer.Serialize(pr);
    }

    /// <summary>
    /// Creates an Azure DevOps branch list JSON response.
    /// </summary>
    protected static string BuildBranchListJson(params string[] branches)
    {
        var items = branches.Select(b => new { name = $"refs/heads/{b}" }).ToArray();
        return JsonSerializer.Serialize(items);
    }

    /// <summary>
    /// Simulates a running process by creating a process that sleeps for a duration.
    /// Returns the process ID. The process is automatically disposed when the test completes.
    /// </summary>
    protected static int CreateBackgroundProcess(int sleepMilliseconds = 5000)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "ping",
                Arguments = $"127.0.0.1 -n {sleepMilliseconds / 1000}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };
        process.Start();
        return process.Id;
    }

    /// <summary>
    /// Waits for a file to exist, with timeout.
    /// </summary>
    protected static async Task<bool> WaitForFileAsync(string path, int timeoutMilliseconds = 5000)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMilliseconds)
        {
            if (File.Exists(path))
            {
                return true;
            }
            await Task.Delay(50);
        }
        return false;
    }

    /// <summary>
    /// Creates a fake appsettings.Development.json file with a connection string.
    /// </summary>
    protected static void CreateAppSettingsFile(string serverRoot, string connectionString)
    {
        var path = Path.Combine(serverRoot, "UnifiedPlatform.WebApi", "appsettings.Development.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = new Dictionary<string, object>
        {
            ["ConnectionStrings"] = new Dictionary<string, string>
            {
                ["unifiedPlatformConnectionString"] = connectionString,
            },
        };
        File.WriteAllText(path, JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true }));
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposed || !disposing)
        {
            return;
        }

        foreach (var dir in tempDirectories.Where(Directory.Exists))
        {
            try
            {
                Directory.Delete(dir, recursive: true);
            }
            catch
            {
            }
        }

        disposed = true;
    }

    /// <summary>
    /// Represents a command that was executed by a mock ProcessRunner.
    /// </summary>
    internal sealed record ExecutedCommand(
        string FileName,
        string Arguments,
        string WorkingDirectory,
        IReadOnlyDictionary<string, string?>? EnvironmentVariables);
}
