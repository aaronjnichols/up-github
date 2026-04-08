using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;
using Spectre.Console.Cli;

namespace UnifiedPlatform.WorktreeManager;

sealed class TuiCommand(TuiLauncher tuiLauncher) : AsyncCommand<TuiSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, TuiSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            return await tuiLauncher.LaunchAsync(cancellationToken);
        }
        catch (InvalidOperationException invalidOperationException)
            when (string.Equals(invalidOperationException.Message, TuiLauncher.InteractiveTerminalRequiredMessage, StringComparison.Ordinal))
        {
            Console.Error.WriteLine($"Error: {invalidOperationException.Message}");
            return 1;
        }
    }
}

sealed class CreateCommand(WorkflowManager workflowManager) : AsyncCommand<CreateSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, CreateSettings settings, CancellationToken cancellationToken)
        => workflowManager.CreateInstanceAsync(settings);
}

sealed class StartCommand(WorkflowManager workflowManager) : AsyncCommand<StartSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, StartSettings settings, CancellationToken cancellationToken)
        => workflowManager.StartInstanceAsync(settings, cancellationToken: cancellationToken);
}

sealed class StopCommand(WorkflowManager workflowManager) : AsyncCommand<StopSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, StopSettings settings, CancellationToken cancellationToken)
        => workflowManager.StopInstanceAsync(settings);
}

sealed class RemoveCommand(WorkflowManager workflowManager) : AsyncCommand<RemoveSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, RemoveSettings settings, CancellationToken cancellationToken)
        => workflowManager.RemoveInstanceAsync(settings);
}

sealed class AdoptCommand(WorkflowManager workflowManager) : AsyncCommand<AdoptSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, AdoptSettings settings, CancellationToken cancellationToken)
        => workflowManager.AdoptWorktreeAsync(settings);
}

sealed class DoctorCommand(WorkflowManager workflowManager) : AsyncCommand<DoctorSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, DoctorSettings settings, CancellationToken cancellationToken)
        => workflowManager.RunDoctorAsync(settings);
}

sealed class FetchPullCommand(WorkflowManager workflowManager) : AsyncCommand<FetchPullSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, FetchPullSettings settings, CancellationToken cancellationToken)
        => workflowManager.FetchPullAsync(settings);
}

sealed class OpenCommand(WorkflowManager workflowManager) : AsyncCommand<OpenSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, OpenSettings settings, CancellationToken cancellationToken)
        => workflowManager.OpenAsync(settings);
}

sealed class RebuildDatabaseCommand(WorkflowManager workflowManager) : AsyncCommand<RebuildDatabaseSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, RebuildDatabaseSettings settings, CancellationToken cancellationToken)
        => workflowManager.RebuildDatabaseAsync(settings);
}

sealed class SnapshotCommand(WorkflowManager workflowManager) : AsyncCommand<SnapshotSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, SnapshotSettings settings, CancellationToken cancellationToken)
        => workflowManager.WriteSnapshotJsonAsync();
}

sealed class BranchesCommand(WorkflowManager workflowManager) : AsyncCommand<BranchesSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, BranchesSettings settings, CancellationToken cancellationToken)
        => workflowManager.WriteBranchesJsonAsync();
}

sealed class RefreshCommand(WorkflowManager workflowManager) : AsyncCommand<RefreshSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, RefreshSettings settings, CancellationToken cancellationToken)
        => workflowManager.RefreshAsync(settings.Instance);
}

sealed class CleanupCommand(WorkflowManager workflowManager) : AsyncCommand<CleanupSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, CleanupSettings settings, CancellationToken cancellationToken)
        => workflowManager.CleanupAsync(settings);
}

sealed class TuiSettings : CommandSettings;

sealed class CreateSettings : CommandSettings
{
    [CommandOption("--branch <BRANCH>")]
    public string? Branch { get; init; }

    [CommandOption("--remote-branch <REMOTE_BRANCH>")]
    public string? RemoteBranch { get; init; }

    [CommandOption("--path <PATH>")]
    public string? Path { get; init; }
}

abstract class InstanceSelectorSettings : CommandSettings
{
    [CommandOption("--instance <INSTANCE>")]
    public string? Instance { get; init; }

    [CommandOption("--branch <BRANCH>")]
    public string? Branch { get; init; }
}

sealed class StartSettings : InstanceSelectorSettings
{
    [CommandOption("--with-angular")]
    [DefaultValue(false)]
    public bool WithAngular { get; init; }

    [CommandOption("--with-webapi")]
    [DefaultValue(false)]
    public bool WithWebApi { get; init; }

    [CommandOption("--with-azurite")]
    [DefaultValue(false)]
    public bool WithAzurite { get; init; }

    [CommandOption("--with-workers")]
    [DefaultValue(false)]
    public bool WithWorkers { get; init; }

    [CommandOption("--with-service")]
    [DefaultValue(false)]
    public bool WithService { get; init; }

    [CommandOption("--with-indexer")]
    [DefaultValue(false)]
    public bool WithIndexer { get; init; }
}

sealed class StopSettings : InstanceSelectorSettings;

sealed class RemoveSettings : InstanceSelectorSettings
{
    [CommandOption("--drop-db")]
    [DefaultValue(false)]
    public bool DropDatabase { get; init; }
}

sealed class AdoptSettings : CommandSettings
{
    [CommandArgument(0, "<PATH>")]
    public string Path { get; init; } = string.Empty;

    [CommandOption("--remote-branch <REMOTE_BRANCH>")]
    public string? RemoteBranch { get; init; }
}

sealed class FetchPullSettings : InstanceSelectorSettings;

sealed class OpenSettings : InstanceSelectorSettings
{
    [CommandOption("--target <TARGET>")]
    public string Target { get; init; } = string.Empty;
}

sealed class RebuildDatabaseSettings : InstanceSelectorSettings;

sealed class SnapshotSettings : CommandSettings;

sealed class BranchesSettings : CommandSettings;

sealed class DoctorSettings : CommandSettings
{
    [CommandOption("--json")]
    [DefaultValue(false)]
    public bool JsonOutput { get; init; }
}

sealed class RefreshSettings : CommandSettings
{
    [CommandOption("--instance <INSTANCE>")]
    public string? Instance { get; init; }
}

sealed class CleanupSettings : CommandSettings
{
    [CommandOption("--prune-missing")]
    [DefaultValue(false)]
    public bool PruneMissing { get; init; }
}

enum TuiAction
{
    Refresh,
    Create,
    Adopt,
    Start,
    Stop,
    Remove,
    FetchPull,
    OpenShell,
    OpenExplorer,
    OpenVsCode,
    OpenVisualStudio,
    RebuildDb,
    ViewLogs,
    Doctor,
    Quit,
}

sealed record LogChoice(ProcessKind Kind, string StdOutLogPath, string StdErrLogPath);

sealed class StartupContext
{
    public required string RepoRoot { get; init; }
    public string PrimaryRepoRoot { get; init; } = string.Empty;
    public required string ServerRoot { get; init; }
    public required string ClientRoot { get; init; }
    public required string StateRoot { get; init; }
    public required string RegistryPath { get; init; }
    public required string LockFilePath { get; init; }
    public required string WorktreeRoot { get; init; }
    public required string SessionName { get; init; }
    public AzureDevOpsRemoteInfo? AzureDevOpsRemote { get; init; }

    public static async Task<StartupContext> CreateAsync(string currentDirectory)
    {
        var repoRoot = await TryRunGitAsync(currentDirectory, "rev-parse --show-toplevel")
            ?? FindRepoRoot(currentDirectory);
        repoRoot = Path.GetFullPath(repoRoot.Trim());
        var commonGitDirectory = await TryResolveGitCommonDirectoryAsync(repoRoot);
        var primaryRepoRoot = ResolvePrimaryRepoRoot(repoRoot, commonGitDirectory);
        var repoName = Path.GetFileName(primaryRepoRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var stateRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Atwell",
            "UnifiedPlatform",
            "WorktreeManager");

        Directory.CreateDirectory(stateRoot);
        Directory.CreateDirectory(Path.Combine(stateRoot, "logs"));
        Directory.CreateDirectory(Path.Combine(stateRoot, "cache", "ado"));
        Directory.CreateDirectory(Path.Combine(stateRoot, "pids"));
        var originUrl = await TryRunGitAsync(repoRoot, "remote get-url origin");

        return new StartupContext
        {
            RepoRoot = repoRoot,
            PrimaryRepoRoot = primaryRepoRoot,
            ServerRoot = Path.Combine(repoRoot, "server"),
            ClientRoot = Path.Combine(repoRoot, "client"),
            StateRoot = stateRoot,
            RegistryPath = Path.Combine(stateRoot, "instances.json"),
            LockFilePath = Path.Combine(stateRoot, "session.lock"),
            WorktreeRoot = Path.Combine(Directory.GetParent(primaryRepoRoot)!.FullName, $"{repoName}.worktrees"),
            SessionName = "Global\\AtwellUnifiedPlatformWorktreeManager",
            AzureDevOpsRemote = AzureDevOpsRemoteInfo.TryParse(originUrl),
        };
    }

    private static async Task<string?> TryRunGitAsync(string workingDirectory, string arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return null;
            }

            var stdout = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            return process.ExitCode == 0 ? stdout.Trim() : null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Git command failed: {ex.Message}");
            return null;
        }
    }

    private static async Task<string?> TryResolveGitCommonDirectoryAsync(string repoRoot)
    {
        var absoluteCommonDirectory = await TryRunGitAsync(repoRoot, "rev-parse --path-format=absolute --git-common-dir");
        if (!string.IsNullOrWhiteSpace(absoluteCommonDirectory))
        {
            return Path.GetFullPath(absoluteCommonDirectory.Trim());
        }

        var commonDirectory = await TryRunGitAsync(repoRoot, "rev-parse --git-common-dir");
        if (!string.IsNullOrWhiteSpace(commonDirectory))
        {
            return NormalizeGitPath(repoRoot, commonDirectory);
        }

        return TryResolveGitCommonDirectoryFromMetadata(repoRoot);
    }

    internal static string ResolvePrimaryRepoRoot(string repoRoot, string? commonGitDirectory)
    {
        if (string.IsNullOrWhiteSpace(commonGitDirectory))
        {
            return repoRoot;
        }

        var commonGitPath = Path.GetFullPath(commonGitDirectory);
        if (!Path.GetFileName(commonGitPath).Equals(".git", StringComparison.OrdinalIgnoreCase))
        {
            return repoRoot;
        }

        var primaryRepoRoot = Directory.GetParent(commonGitPath)?.FullName;
        return string.IsNullOrWhiteSpace(primaryRepoRoot)
            ? repoRoot
            : Path.GetFullPath(primaryRepoRoot);
    }

    private static string? TryResolveGitCommonDirectoryFromMetadata(string repoRoot)
    {
        var gitPath = Path.Combine(repoRoot, ".git");
        if (Directory.Exists(gitPath))
        {
            return gitPath;
        }

        if (!File.Exists(gitPath))
        {
            return null;
        }

        var firstLine = File.ReadLines(gitPath).FirstOrDefault();
        const string prefix = "gitdir:";
        if (firstLine is null || !firstLine.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var gitDirectory = NormalizeGitPath(repoRoot, firstLine[prefix.Length..].Trim());
        var parentDirectory = Directory.GetParent(gitDirectory);
        if (parentDirectory is not null && parentDirectory.Name.Equals("worktrees", StringComparison.OrdinalIgnoreCase))
        {
            return parentDirectory.Parent?.FullName;
        }

        return gitDirectory;
    }

    private static string NormalizeGitPath(string repoRoot, string path)
        => Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(repoRoot, path));

    private static string FindRepoRoot(string currentDirectory)
    {
        var directory = new DirectoryInfo(currentDirectory);
        while (directory is not null)
        {
            if (HasGitMetadata(directory.FullName) &&
                File.Exists(Path.Combine(directory.FullName, "client", "package.json")) &&
                File.Exists(Path.Combine(directory.FullName, "server", "UnifiedPlatform.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Unable to locate the UnifiedPlatform repository root.");
    }

    internal static bool HasGitMetadata(string repoRoot)
    {
        var gitPath = Path.Combine(repoRoot, ".git");
        return Directory.Exists(gitPath) || File.Exists(gitPath);
    }
}

sealed class SessionLock : IDisposable
{
    private readonly Mutex mutex;
    private readonly string lockFilePath;

    private SessionLock(Mutex mutex, string lockFilePath)
    {
        this.mutex = mutex;
        this.lockFilePath = lockFilePath;
    }

    public static SessionLock AcquireOrThrow(string stateRoot, string mutexName)
    {
        Directory.CreateDirectory(stateRoot);
        var lockFilePath = Path.Combine(stateRoot, "session.lock");
        var mutex = new Mutex(initiallyOwned: false, mutexName);

        if (!mutex.WaitOne(TimeSpan.Zero))
        {
            var details = File.Exists(lockFilePath) ? File.ReadAllText(lockFilePath) : "unknown session";
            throw new InvalidOperationException($"Another Worktree Manager session is already running.\n{details}\nLock file: {lockFilePath}");
        }

        File.WriteAllText(lockFilePath, $"PID={Environment.ProcessId}{Environment.NewLine}StartedUtc={DateTimeOffset.UtcNow:O}");
        return new SessionLock(mutex, lockFilePath);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(lockFilePath))
            {
                File.Delete(lockFilePath);
            }
        }
        catch
        {
        }

        try
        {
            mutex.ReleaseMutex();
        }
        catch
        {
        }

        mutex.Dispose();
    }
}

static class ToolExecutables
{
    public const string PowerShell = "powershell.exe";
    public const string WindowsTerminal = "wt.exe";
    public static string AzureCli => OperatingSystem.IsWindows() ? "az.cmd" : "az";
    public static string Azurite => OperatingSystem.IsWindows() ? "azurite.cmd" : "azurite";
    public static string NpmShell => OperatingSystem.IsWindows() ? "cmd.exe" : "npm";
}

sealed class TypeRegistrar(IServiceCollection builder) : ITypeRegistrar
{
    public ITypeResolver Build()
        => new TypeResolver(builder.BuildServiceProvider());

    public void Register(Type service, Type implementation)
        => builder.AddSingleton(service, implementation);

    public void RegisterInstance(Type service, object implementation)
        => builder.AddSingleton(service, implementation);

    public void RegisterLazy(Type service, Func<object> factory)
        => builder.AddSingleton(service, _ => factory());
}

sealed class TypeResolver(ServiceProvider serviceProvider) : ITypeResolver, IDisposable
{
    public object? Resolve(Type? type)
        => type is null ? null : serviceProvider.GetService(type);

    public void Dispose()
        => serviceProvider.Dispose();
}

public interface IProcessRunner
{
    Task<CommandResult> RunAsync(
        string fileName,
        string arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string?>? environmentVariables = null,
        CancellationToken cancellationToken = default);
}

sealed class ProcessRunner : IProcessRunner
{
    public async Task<CommandResult> RunAsync(
        string fileName,
        string arguments,
        string workingDirectory,
        IReadOnlyDictionary<string, string?>? environmentVariables = null,
        CancellationToken cancellationToken = default)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        if (environmentVariables is not null)
        {
            foreach (var (key, value) in environmentVariables)
            {
                if (value is null)
                {
                    startInfo.Environment.Remove(key);
                    continue;
                }

                startInfo.Environment[key] = value;
            }
        }

        using var process = new Process { StartInfo = startInfo };
        process.Start();
        process.StandardInput.Close();

        // Create a linked cancellation token with a timeout
        var timeout = 120;
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(timeout));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(linkedCts.Token);

            return new CommandResult(
                process.ExitCode,
                await ReadCapturedOutputAsync(stdoutTask, cancellationToken),
                await ReadCapturedOutputAsync(stderrTask, cancellationToken),
                $"{fileName} {arguments}");
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            TryTerminateProcess(process);
            throw new TimeoutException($"Process timed out after {timeout} seconds: {fileName} {arguments}");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            TryTerminateProcess(process);
            throw;
        }
    }

    private static async Task<string> ReadCapturedOutputAsync(Task<string> readTask, CancellationToken cancellationToken)
    {
        if (readTask.IsCompleted)
        {
            return await readTask;
        }

        var completedTask = await Task.WhenAny(readTask, Task.Delay(TimeSpan.FromSeconds(1), cancellationToken));
        return completedTask == readTask
            ? await readTask
            : string.Empty;
    }

    internal static Task<string> ReadCapturedOutputForTesting(Task<string> readTask, CancellationToken cancellationToken = default)
        => ReadCapturedOutputAsync(readTask, cancellationToken);

    private static void TryTerminateProcess(Process process)
    {
        try
        {
            if (process.HasExited)
            {
                return;
            }

            process.Kill(entireProcessTree: true);
            process.WaitForExit(5000);
        }
        catch
        {
        }
    }
}

public sealed record CommandResult(int ExitCode, string StandardOutput, string StandardError, string CommandLine)
{
    public void EnsureSuccess(string? message = null)
    {
        if (ExitCode == 0)
        {
            return;
        }

        var detail = string.IsNullOrWhiteSpace(StandardError) ? StandardOutput : StandardError;
        throw new InvalidOperationException($"{message ?? "Command failed."}\n{CommandLine}\n{detail.Trim()}");
    }
}

static class WorktreeConnectionStrings
{
    public static string BuildInstanceConnectionString(ManagedInstanceRecord instance, string repoOrWorktreeRoot, string? fallbackRepoRoot = null)
    {
        var builder = new SqlConnectionStringBuilder(ReadBaseConnectionString(repoOrWorktreeRoot, fallbackRepoRoot))
        {
            InitialCatalog = instance.DatabaseName,
        };
        return builder.ConnectionString;
    }

    public static string ReadBaseConnectionString(string repoOrWorktreeRoot, string? fallbackRepoRoot = null)
    {
        foreach (var root in BuildConfigLookupRoots(repoOrWorktreeRoot, fallbackRepoRoot))
        {
            var path = Path.Combine(root, "server", "UnifiedPlatform.WebApi", "appsettings.Development.json");
            if (!File.Exists(path))
            {
                continue;
            }

            var json = JsonNode.Parse(File.ReadAllText(path));
            var connectionString = json?["ConnectionStrings"]?["unifiedPlatformConnectionString"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                return connectionString;
            }
        }

        return "Data Source=localhost;Initial Catalog=UnifiedPlatform;Integrated Security=True;TrustServerCertificate=True;";
    }

    private static IEnumerable<string> BuildConfigLookupRoots(string primaryRoot, string? fallbackRoot)
    {
        yield return primaryRoot;

        if (!string.IsNullOrWhiteSpace(fallbackRoot) &&
            !string.Equals(primaryRoot, fallbackRoot, StringComparison.OrdinalIgnoreCase))
        {
            yield return fallbackRoot;
        }
    }
}

sealed class ClientRuntimeConfig
{
    public string ApiUrl { get; set; } = string.Empty;
}

sealed record AzureDevOpsRemoteInfo(string OrganizationUrl, string Project, string Repository)
{
    public static AzureDevOpsRemoteInfo? TryParse(string? remoteUrl)
    {
        if (string.IsNullOrWhiteSpace(remoteUrl) || !Uri.TryCreate(remoteUrl, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 4 || !segments[2].Equals("_git", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var organizationUrl = $"{uri.Scheme}://{uri.Host}/{segments[0]}";
        return new AzureDevOpsRemoteInfo(organizationUrl, segments[1], segments[3]);
    }
}

sealed record SqlConnectivityResult(bool IsAvailable, string DataSource, string? Error = null);

sealed class StartOptions
{
    public bool WithAngular { get; init; }
    public bool WithWebApi { get; init; }
    public bool WithAzurite { get; init; }
    public bool WithWorkers { get; init; }
    public bool WithService { get; init; }
    public bool WithIndexer { get; init; }

    public static StartOptions FromSettings(StartSettings settings)
        => new()
        {
            WithAngular = settings.WithAngular,
            WithWebApi = settings.WithWebApi,
            WithAzurite = settings.WithAzurite,
            WithWorkers = settings.WithWorkers,
            WithService = settings.WithService,
            WithIndexer = settings.WithIndexer,
        };
}

sealed class InstanceRegistry(StartupContext startupContext)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    public async Task<AppRegistry> LoadAsync()
    {
        if (!File.Exists(startupContext.RegistryPath))
        {
            return new AppRegistry();
        }

        var fileInfo = new FileInfo(startupContext.RegistryPath);
        if (fileInfo.Length == 0)
        {
            return new AppRegistry();
        }

        try
        {
            await using var stream = OpenSharedReadStream(startupContext.RegistryPath);
            return (await JsonSerializer.DeserializeAsync<AppRegistry>(stream, JsonOptions) ?? new AppRegistry()).Normalize();
        }
        catch (JsonException)
        {
            return new AppRegistry();
        }
    }

    public async Task SaveAsync(AppRegistry registry)
    {
        var registryDirectory = Path.GetDirectoryName(startupContext.RegistryPath)!;
        string tempPath;

        try
        {
            Directory.CreateDirectory(registryDirectory);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to create registry directory '{registryDirectory}': {ex.Message}", ex);
        }

        tempPath = Path.Combine(
            registryDirectory,
            $"{Path.GetFileName(startupContext.RegistryPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, registry, JsonOptions);
                await stream.FlushAsync();
            }
        }
        catch (Exception ex)
        {
            TryDeleteTempFile(tempPath);
            throw new InvalidOperationException($"Failed to write registry file: {ex.Message}", ex);
        }

        try
        {
            File.Move(tempPath, startupContext.RegistryPath, overwrite: true);
        }
        catch (Exception ex)
        {
            TryDeleteTempFile(tempPath);
            throw new InvalidOperationException($"Failed to save registry to '{startupContext.RegistryPath}': {ex.Message}. Ensure the file is not locked by another process.", ex);
        }
    }

    private static void TryDeleteTempFile(string tempPath)
    {
        try
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
        catch
        {
        }
    }

    private static FileStream OpenSharedReadStream(string path)
        => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
}

sealed class PortAllocator
{
    private const int PortRangeStart = 4300;
    private const int PortRangeEnd = 5300;
    private const int BlockSize = 10;

    public PortBlock AllocateNextBlock(AppRegistry registry)
    {
        var reserved = registry.Instances.Select(instance => instance.Ports.BasePort).ToHashSet();
        foreach (var basePort in EnumerateCandidates(registry.NextCandidateBase))
        {
            if (reserved.Contains(basePort))
            {
                continue;
            }

            var candidate = PortBlock.Create(basePort);
            if (!IsAvailable(candidate))
            {
                continue;
            }

            registry.NextCandidateBase = basePort + BlockSize;
            return candidate;
        }

        throw new InvalidOperationException("No free contiguous port block was available.");
    }

    public PortBlock Reassign(AppRegistry registry, string instanceId)
    {
        var reserved = registry.Instances
            .Where(instance => !instance.Id.Equals(instanceId, StringComparison.OrdinalIgnoreCase))
            .Select(instance => instance.Ports.BasePort)
            .ToHashSet();

        foreach (var basePort in EnumerateCandidates(registry.NextCandidateBase))
        {
            if (reserved.Contains(basePort))
            {
                continue;
            }

            var candidate = PortBlock.Create(basePort);
            if (!IsAvailable(candidate))
            {
                continue;
            }

            registry.NextCandidateBase = basePort + BlockSize;
            return candidate;
        }

        throw new InvalidOperationException("Unable to reassign a free port block.");
    }

    public bool IsAvailable(PortBlock portBlock)
    {
        var active = IPGlobalProperties.GetIPGlobalProperties()
            .GetActiveTcpListeners()
            .Select(endpoint => endpoint.Port)
            .ToHashSet();

        return portBlock.AllPorts().All(port => !active.Contains(port));
    }

    private static IEnumerable<int> EnumerateCandidates(int nextCandidateBase)
    {
        var normalized = Math.Max(PortRangeStart, nextCandidateBase);
        normalized -= normalized % BlockSize;

        for (var basePort = normalized; basePort <= PortRangeEnd; basePort += BlockSize)
        {
            yield return basePort;
        }

        for (var basePort = PortRangeStart; basePort < normalized; basePort += BlockSize)
        {
            yield return basePort;
        }
    }
}

sealed class GitService(IProcessRunner processRunner)
{
    public async Task FetchAsync(string repoRoot)
    {
        var result = await processRunner.RunAsync("git", "fetch --all --prune", repoRoot);
        result.EnsureSuccess("git fetch failed.");
    }

    public async Task CreateWorktreeAsync(string repoRoot, string path, string localBranch, string remoteBranch)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        CommandResult? result = null;

        foreach (var arguments in BuildCreateWorktreeArgumentCandidates(path, localBranch, remoteBranch))
        {
            result = await processRunner.RunAsync(
                "git",
                arguments,
                repoRoot);

            if (result.ExitCode == 0)
            {
                return;
            }
        }

        result?.EnsureSuccess("git worktree add failed.");
    }

    internal static IReadOnlyList<string> BuildCreateWorktreeArgumentCandidates(string path, string localBranch, string remoteBranch)
    {
        var escapedLocalBranch = localBranch.Replace("\"", "\\\"", StringComparison.Ordinal);
        var escapedPath = path.Replace("\"", "\\\"", StringComparison.Ordinal);
        var escapedRemoteBranch = remoteBranch.Replace("\"", "\\\"", StringComparison.Ordinal);

        return
        [
            $"worktree add -b \"{escapedLocalBranch}\" \"{escapedPath}\" \"origin/{escapedRemoteBranch}\"",
            $"worktree add -b \"{escapedLocalBranch}\" \"{escapedPath}\" \"{escapedRemoteBranch}\"",
            $"worktree add \"{escapedPath}\" \"{escapedLocalBranch}\"",
        ];
    }

    public async Task RemoveWorktreeAsync(string repoRoot, string path)
    {
        var escapedRepoRoot = repoRoot.Replace("\"", "\\\"", StringComparison.Ordinal);
        var escapedPath = path.Replace("\"", "\\\"", StringComparison.Ordinal);
        var result = await processRunner.RunAsync("git", $"-C \"{escapedRepoRoot}\" worktree remove --force \"{escapedPath}\"", repoRoot);
        result.EnsureSuccess("git worktree remove failed.");
    }

    public async Task PruneWorktreesAsync(string repoRoot)
    {
        var escapedRepoRoot = repoRoot.Replace("\"", "\\\"", StringComparison.Ordinal);
        var result = await processRunner.RunAsync("git", $"-C \"{escapedRepoRoot}\" worktree prune", repoRoot);
        result.EnsureSuccess("git worktree prune failed.");
    }

    public async Task PullAsync(string worktreePath)
    {
        var result = await processRunner.RunAsync("git", "pull --ff-only", worktreePath);
        result.EnsureSuccess("git pull failed.");
    }

    public async Task PullAsync(string worktreePath, string remoteBranch)
    {
        var escapedRemoteBranch = remoteBranch.Replace("\"", "\\\"", StringComparison.Ordinal);
        var result = await processRunner.RunAsync("git", $"pull --ff-only origin \"{escapedRemoteBranch}\"", worktreePath);
        result.EnsureSuccess("git pull failed.");
    }

    public async Task<IReadOnlyList<GitWorktreeInfo>> ListWorktreesAsync(string repoRoot)
    {
        var result = await processRunner.RunAsync("git", "worktree list --porcelain", repoRoot);
        result.EnsureSuccess("git worktree list failed.");

        var items = new List<GitWorktreeInfo>();
        string? path = null;
        string? branch = null;
        foreach (var rawLine in result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("worktree ", StringComparison.Ordinal))
            {
                if (path is not null)
                {
                    items.Add(new GitWorktreeInfo(path, branch));
                }

                path = line["worktree ".Length..];
                branch = null;
                continue;
            }

            if (line.StartsWith("branch ", StringComparison.Ordinal))
            {
                branch = line["branch ".Length..].Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase);
            }
        }

        if (path is not null)
        {
            items.Add(new GitWorktreeInfo(path, branch));
        }

        return items;
    }

    public async Task<IReadOnlyList<string>> ListRemoteBranchesAsync(string repoRoot)
    {
        var result = await processRunner.RunAsync("git", "for-each-ref refs/remotes/origin --format=\"%(refname:short)\"", repoRoot);
        result.EnsureSuccess("Failed to list remote branches.");
        return result.StandardOutput
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Replace("origin/", string.Empty, StringComparison.OrdinalIgnoreCase))
            .Where(line => !line.Equals("HEAD", StringComparison.OrdinalIgnoreCase))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
    }

    public async Task<GitStatusSnapshot> GetStatusAsync(string worktreePath)
    {
        if (!Directory.Exists(worktreePath))
        {
            return GitStatusSnapshot.Missing(Path.GetFileName(worktreePath));
        }

        var result = await processRunner.RunAsync("git", "status --short --branch", worktreePath);
        result.EnsureSuccess("git status failed.");

        string branch = string.Empty;
        string? tracking = null;
        var ahead = 0;
        var behind = 0;
        var staged = 0;
        var modified = 0;
        var untracked = 0;
        var lines = result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd();
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                var header = line[3..];
                var branchPart = header.Split("...", 2, StringSplitOptions.None);
                branch = branchPart[0].Trim();

                if (branchPart.Length > 1)
                {
                    var trackingAndCounts = branchPart[1];
                    var trackingPart = trackingAndCounts.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                    tracking = trackingPart[0].Trim();
                    if (trackingAndCounts.Contains("ahead", StringComparison.OrdinalIgnoreCase))
                    {
                        ahead = ExtractCount(trackingAndCounts, "ahead");
                    }

                    if (trackingAndCounts.Contains("behind", StringComparison.OrdinalIgnoreCase))
                    {
                        behind = ExtractCount(trackingAndCounts, "behind");
                    }
                }

                continue;
            }

            if (line.StartsWith("??", StringComparison.Ordinal))
            {
                untracked++;
                continue;
            }

            if (line.Length >= 2)
            {
                if (line[0] != ' ')
                {
                    staged++;
                }

                if (line[1] != ' ')
                {
                    modified++;
                }
            }
        }

        return new GitStatusSnapshot(branch, tracking, ahead, behind, staged, modified, untracked, false);
    }

    private static int ExtractCount(string text, string label)
    {
        var labelIndex = text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
        if (labelIndex < 0)
        {
            return 0;
        }

        var digits = new string(text[labelIndex..].Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var value) ? value : 0;
    }
}

sealed class AzureDevOpsService(StartupContext startupContext, IProcessRunner processRunner)
{
    public async Task<IReadOnlyList<string>> ListRemoteBranchesAsync()
    {
        if (startupContext.AzureDevOpsRemote is null)
        {
            return [];
        }

        var result = await processRunner.RunAsync(
            ToolExecutables.AzureCli,
            $"repos ref list --organization \"{startupContext.AzureDevOpsRemote.OrganizationUrl}\" --project \"{startupContext.AzureDevOpsRemote.Project}\" --repository \"{startupContext.AzureDevOpsRemote.Repository}\" --filter heads/ --output json",
            startupContext.RepoRoot);

        if (result.ExitCode != 0)
        {
            return [];
        }

        CacheJson("remote-branches.json", result.StandardOutput);
        return ParseBranchNames(result.StandardOutput);
    }

    public async Task<PullRequestSummary?> TryGetPullRequestAsync(string? branch)
    {
        if (string.IsNullOrWhiteSpace(branch) || startupContext.AzureDevOpsRemote is null)
        {
            return null;
        }

        foreach (var candidate in BuildBranchCandidates(branch))
        {
            var result = await processRunner.RunAsync(
                ToolExecutables.AzureCli,
                $"repos pr list --organization \"{startupContext.AzureDevOpsRemote.OrganizationUrl}\" --project \"{startupContext.AzureDevOpsRemote.Project}\" --repository \"{startupContext.AzureDevOpsRemote.Repository}\" --source-branch \"{candidate}\" --output json",
                startupContext.RepoRoot);

            if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.StandardOutput))
            {
                continue;
            }

            CacheJson($"pr-{SanitizeFileName(branch)}.json", result.StandardOutput);
            var summary = ParsePullRequestSummary(result.StandardOutput);
            if (summary is not null)
            {
                return summary;
            }
        }

        return null;
    }

    private static IReadOnlyList<string> BuildBranchCandidates(string branch)
    {
        var normalized = branch.Replace("origin/", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        return
        [
            normalized,
            $"refs/heads/{normalized}",
        ];
    }

    private static IReadOnlyList<string> ParseBranchNames(string json)
    {
        var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind != JsonValueKind.Array
            ? []
            : document.RootElement.EnumerateArray()
                .Select(item => item.TryGetProperty("name", out var property) ? property.GetString() : null)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase))
                .ToList();
    }

    private static PullRequestSummary? ParsePullRequestSummary(string json)
    {
        var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var first = document.RootElement.EnumerateArray().FirstOrDefault();
        if (first.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }

        var reviewerSummary = string.Empty;
        if (first.TryGetProperty("reviewers", out var reviewers) && reviewers.ValueKind == JsonValueKind.Array)
        {
            reviewerSummary = string.Join(
                ", ",
                reviewers.EnumerateArray()
                    .Select(reviewer =>
                    {
                        var name = reviewer.TryGetProperty("displayName", out var displayName) ? displayName.GetString() : "Reviewer";
                        var vote = reviewer.TryGetProperty("vote", out var voteElement) ? voteElement.GetInt32() : 0;
                        return $"{name} ({vote})";
                    }));
        }

        return new PullRequestSummary
        {
            PullRequestId = first.TryGetProperty("pullRequestId", out var id) ? id.GetInt32() : 0,
            Title = first.TryGetProperty("title", out var title) ? title.GetString() ?? string.Empty : string.Empty,
            Status = first.TryGetProperty("status", out var status) ? status.GetString() ?? string.Empty : string.Empty,
            TargetBranch = first.TryGetProperty("targetRefName", out var target) ? target.GetString()?.Replace("refs/heads/", string.Empty, StringComparison.OrdinalIgnoreCase) ?? string.Empty : string.Empty,
            ReviewersSummary = reviewerSummary,
        };
    }

    private void CacheJson(string fileName, string json)
    {
        var path = Path.Combine(startupContext.StateRoot, "cache", "ado", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars().ToHashSet();
        return new string(value.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
    }
}

sealed class DatabaseProvisioner(StartupContext startupContext, IProcessRunner processRunner)
{
    private const string SqlPackagePublishOptions = "/p:BlockOnPossibleDataLoss=False /p:TreatVerificationErrorsAsWarnings=True /p:GenerateSmartDefaults=True /p:IgnoreWhitespace=True /p:IgnoreAnsiNulls=True /p:IgnoreQuotedIdentifiers=True /p:IgnoreComments=True";

    public async Task PublishAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
    {
        ProgressOutput.Write($"Publishing database {instance.DatabaseName}...");
        await EnsureDacpacAsync(instance, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var connectionString = BuildTargetConnectionString(instance);
        var dacpacPath = GetDacpacPath(instance);
        var sqlPackage = FindSqlPackage();
        var result = await processRunner.RunAsync(
            sqlPackage,
            $"/Action:Publish /SourceFile:\"{dacpacPath}\" /TargetConnectionString:\"{connectionString}\" {SqlPackagePublishOptions}",
            Path.Combine(instance.WorktreePath, "server"),
            null,
            cancellationToken);

        result.EnsureSuccess("sqlpackage publish failed.");
    }

    public async Task DropDatabaseAsync(ManagedInstanceRecord instance)
    {
        var builder = new SqlConnectionStringBuilder(BuildTargetConnectionString(instance))
        {
            InitialCatalog = "master",
        };

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(@databaseName) IS NOT NULL
            BEGIN
                ALTER DATABASE [{instance.DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{instance.DatabaseName}];
            END
            """;
        command.Parameters.AddWithValue("@databaseName", instance.DatabaseName);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<SqlConnectivityResult> TestConnectivityAsync()
    {
        var builder = new SqlConnectionStringBuilder(WorktreeConnectionStrings.ReadBaseConnectionString(startupContext.RepoRoot))
        {
            InitialCatalog = "master",
        };

        try
        {
            await using var connection = new SqlConnection(builder.ConnectionString);
            await connection.OpenAsync();
            return new SqlConnectivityResult(true, builder.DataSource);
        }
        catch (Exception ex)
        {
            return new SqlConnectivityResult(false, builder.DataSource, ex.Message);
        }
    }

    private async Task EnsureDacpacAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
    {
        var dacpacPath = GetDacpacPath(instance);
        var sqlProjectPath = Path.Combine(instance.WorktreePath, "server", "UnifiedPlatform.Data", "UnifiedPlatform.Data.sqlproj");

        if (File.Exists(dacpacPath))
        {
            var dacpacWriteTime = File.GetLastWriteTimeUtc(dacpacPath);
            var latestInputWriteTime = Directory.EnumerateFiles(Path.GetDirectoryName(sqlProjectPath)!, "*.sql", SearchOption.AllDirectories)
                .Append(sqlProjectPath)
                .Select(File.GetLastWriteTimeUtc)
                .DefaultIfEmpty(DateTime.MinValue)
                .Max();

            if (dacpacWriteTime >= latestInputWriteTime)
            {
                return;
            }
        }

        var result = await processRunner.RunAsync(
            "dotnet",
            "build \"UnifiedPlatform.Data\\UnifiedPlatform.Data.sqlproj\" -c Release",
            Path.Combine(instance.WorktreePath, "server"),
            null,
            cancellationToken);
        result.EnsureSuccess("Building the DACPAC failed.");
    }

    private string GetDacpacPath(ManagedInstanceRecord instance)
        => Path.Combine(instance.WorktreePath, "server", "UnifiedPlatform.Data", "bin", "Release", "UnifiedPlatform.Data.dacpac");

    private string BuildTargetConnectionString(ManagedInstanceRecord instance)
        => WorktreeConnectionStrings.BuildInstanceConnectionString(instance, instance.WorktreePath, startupContext.RepoRoot);

    private static string FindSqlPackage()
    {
        var candidates = new[]
        {
            TryVisualStudioSqlPackagePath(),
            FindOnPath("sqlpackage.exe"),
            FindOnPath("sqlpackage"),
            TryDotnetToolPath("sqlpackage.exe"),
            TryDotnetToolPath("sqlpackage"),
        };

        return candidates.FirstOrDefault(path => path is not null)
            ?? throw new InvalidOperationException(
                "sqlpackage was not found. Install it with `dotnet tool install -g microsoft.sqlpackage` and restart your terminal.");
    }

    private static string? TryVisualStudioSqlPackagePath()
    {
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        }
        .Where(path => !string.IsNullOrWhiteSpace(path))
        .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var root in roots)
        {
            var visualStudioRoot = Path.Combine(root, "Microsoft Visual Studio");
            if (!Directory.Exists(visualStudioRoot))
            {
                continue;
            }

            var candidate = Directory
                .EnumerateFiles(visualStudioRoot, "SqlPackage.exe", SearchOption.AllDirectories)
                .FirstOrDefault(path => path.Contains($"{Path.DirectorySeparatorChar}SQLDB{Path.DirectorySeparatorChar}DAC{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string? FindOnPath(string executable)
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var path in pathEnv.Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            var candidate = Path.Combine(path.Trim(), executable);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string? TryDotnetToolPath(string executable)
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var candidate = Path.Combine(userProfile, ".dotnet", "tools", executable);
        return File.Exists(candidate) ? candidate : null;
    }
}

sealed class ClientConfigWriter
{
    public Task WriteAsync(ManagedInstanceRecord instance, string apiUrl, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var configJson = JsonSerializer.Serialize(
            new ClientRuntimeConfig { ApiUrl = apiUrl },
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true,
                TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            });
        var configPath = Path.Combine(instance.WorktreePath, "client", "public", ".up-local", "client-runtime.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        cancellationToken.ThrowIfCancellationRequested();
        File.WriteAllText(configPath, configJson);

        return Task.CompletedTask;
    }
}

sealed class AzuriteManager
{
    public string BuildConnectionString(ManagedInstanceRecord instance)
        => $"AccountName=devstoreaccount1;AccountKey=REDACTED;DefaultEndpointsProtocol=http;BlobEndpoint=http://127.0.0.1:{instance.Ports.AzuriteBlobPort}/devstoreaccount1;QueueEndpoint=http://127.0.0.1:{instance.Ports.AzuriteQueuePort}/devstoreaccount1;TableEndpoint=http://127.0.0.1:{instance.Ports.AzuriteTablePort}/devstoreaccount1;";
}

sealed class ProcessSupervisor(
    StartupContext startupContext,
    IProcessRunner processRunner,
    AzuriteManager azuriteManager,
    FileLockInspector fileLockInspector,
    IErrorLog errorLog)
{
    public async Task StartCoreAsync(ManagedInstanceRecord instance, StartOptions options, CancellationToken cancellationToken = default)
    {
        instance.Processes.RemoveAll(record => !IsAlive(record.ProcessId));

        try
        {
            if (options.WithAzurite)
            {
                ProgressOutput.Write("Starting Azurite...");
                await EnsureAzuriteAsync(instance, cancellationToken);
            }

            if (options.WithWebApi)
            {
                ProgressOutput.Write("Starting Web API...");
                await EnsureWebApiAsync(instance, cancellationToken);
            }

            if (options.WithAngular)
            {
                await EnsureClientDependenciesAsync(instance, cancellationToken);
                ProgressOutput.Write("Starting Angular client...");
                await EnsureAngularAsync(instance, cancellationToken);
            }

            if (options.WithWorkers)
            {
                ProgressOutput.Write("Starting document processor workers...");
                await EnsureDocumentProcessorAsync(instance, cancellationToken);
            }

            if (options.WithService)
            {
                ProgressOutput.Write("Starting UnifiedPlatform service...");
                await EnsureUnifiedPlatformServiceAsync(instance, cancellationToken);
            }

            if (options.WithIndexer)
            {
                ProgressOutput.Write("Starting ProjectLocator indexer...");
                await EnsureProjectLocatorIndexerAsync(instance, cancellationToken);
            }

            instance.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }
        catch
        {
            await StopAllAsync(instance);
            throw;
        }
    }

    public async Task StopAllAsync(ManagedInstanceRecord instance)
    {
        foreach (var process in instance.Processes.ToList())
        {
            await StopAsync(process.ProcessId);
        }

        instance.Processes.Clear();
        instance.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public async Task StopProcessAsync(ManagedInstanceRecord instance, ProcessKind kind)
    {
        instance.Processes.RemoveAll(record => record.Kind == kind && !IsAlive(record.ProcessId));

        var process = instance.Processes.FirstOrDefault(record => record.Kind == kind);
        if (process is null)
        {
            return;
        }

        await StopAsync(process.ProcessId);
        instance.Processes.RemoveAll(record => record.Kind == kind);
        instance.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public async Task RestartProcessAsync(ManagedInstanceRecord instance, ProcessKind kind)
    {
        await StopProcessAsync(instance, kind);
        await EnsureProcessAsync(instance, kind);
        instance.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public async Task StartProcessAsync(ManagedInstanceRecord instance, ProcessKind kind)
    {
        await EnsureProcessAsync(instance, kind);
        instance.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public async Task<IReadOnlyList<LockingProcessInfo>> StopProcessesUsingWorktreeAsync(ManagedInstanceRecord instance)
    {
        var worktreePath = Path.GetFullPath(instance.WorktreePath);
        if (!Directory.Exists(worktreePath) || !OperatingSystem.IsWindows())
        {
            return [];
        }

        var escapedPath = EscapeForSingleQuotedPowerShell(worktreePath);
        var script = $$"""
$path = '{{escapedPath}}'
$processes = Get-CimInstance Win32_Process | Where-Object { $_.ProcessId -ne $PID }

foreach ($process in $processes) {
    $matches = $false

    if ($process.ExecutablePath -and $process.ExecutablePath.StartsWith($path, [System.StringComparison]::OrdinalIgnoreCase)) {
        $matches = $true
    }

    if (-not $matches -and $process.CommandLine -and $process.CommandLine.IndexOf($path, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
        $matches = $true
    }

    if (-not $matches) {
        try {
            $liveProcess = Get-Process -Id $process.ProcessId -ErrorAction Stop
            foreach ($module in $liveProcess.Modules) {
                if ($module.FileName -and $module.FileName.StartsWith($path, [System.StringComparison]::OrdinalIgnoreCase)) {
                    $matches = $true
                    break
                }
            }
        } catch {
            Write-Error "Failed to enumerate modules for process $($process.ProcessId): $_"
        }
    }

    if (-not $matches) {
        continue
    }

    try {
        Stop-Process -Id $process.ProcessId -Force -ErrorAction Stop
    } catch {
        Write-Error "Failed to stop process $($process.ProcessId): $_"
    }
}
""";

        await processRunner.RunAsync(
            "powershell.exe",
            $"-NoLogo -NoProfile -ExecutionPolicy Bypass -Command \"{script.Replace("\"", "\\\"", StringComparison.Ordinal)}\"",
            startupContext.RepoRoot);

        var lockingProcesses = fileLockInspector.GetLockingProcesses(worktreePath);
        foreach (var lockingProcess in lockingProcesses)
        {
            if (lockingProcess.ProcessId <= 0 || lockingProcess.ProcessId == Environment.ProcessId)
            {
                continue;
            }

            TryKillProcess(lockingProcess.ProcessId);
        }

        await Task.Delay(500);
        return fileLockInspector.GetLockingProcesses(worktreePath);
    }

    public IReadOnlyList<LockingProcessInfo> GetLockingProcesses(string worktreePath)
        => fileLockInspector.GetLockingProcesses(worktreePath);

    public void RefreshProcessRecords(ManagedInstanceRecord instance)
        => instance.Processes.RemoveAll(record => !IsAlive(record.ProcessId));

    public bool IsAlive(int processId)
    {
        try
        {
            var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch
        {
            return false;
        }
    }

    private void TryKillProcess(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            if (process.HasExited)
            {
                return;
            }

            process.Kill(entireProcessTree: true);
            process.WaitForExit(5000);
        }
        catch (Exception ex)
        {
            errorLog.Write($"Failed to kill process {processId}", ex, startupContext.RepoRoot);
        }
    }

    public Task OpenAsync(ManagedInstanceRecord instance, OpenTarget target)
    {
        var launch = ExternalToolLaunchBuilder.Build(instance, target, ExecutableLocator.IsAvailable(ToolExecutables.WindowsTerminal));
        using var process = Process.Start(launch.ToProcessStartInfo()) ?? throw new InvalidOperationException($"Failed to start {target}.");
        return Task.CompletedTask;
    }

    private async Task StopAsync(int processId)
    {
        var result = await processRunner.RunAsync("taskkill", $"/PID {processId} /T /F", startupContext.RepoRoot);
        if (result.ExitCode != 0 && !result.StandardError.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            result.EnsureSuccess("Failed to stop a managed process.");
        }
    }

    private Task EnsureAzuriteAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
        => EnsureManagedProcessAsync(
            instance,
            ProcessKind.Azurite,
            Path.Combine(instance.WorktreePath, "server"),
            ToolExecutables.Azurite,
            [
                "--silent",
                "--location", instance.AzuriteDataPath,
                "--blobPort", instance.Ports.AzuriteBlobPort.ToString(CultureInfo.InvariantCulture),
                "--queuePort", instance.Ports.AzuriteQueuePort.ToString(CultureInfo.InvariantCulture),
                "--tablePort", instance.Ports.AzuriteTablePort.ToString(CultureInfo.InvariantCulture),
            ],
            new Dictionary<string, string?>(),
            cancellationToken);

    private Task EnsureWebApiAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
        => EnsureManagedProcessAsync(
            instance,
            ProcessKind.WebApi,
            Path.Combine(instance.WorktreePath, "server"),
            "dotnet",
            [
                "watch",
                "--non-interactive",
                "--project", "UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj",
                "run",
                "--no-launch-profile",
            ],
            BuildWebApiEnvironment(instance),
            cancellationToken);

    private Task EnsureAngularAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
        => EnsureManagedProcessAsync(
            instance,
            ProcessKind.Angular,
            Path.Combine(instance.WorktreePath, "client"),
            ToolExecutables.NpmShell,
            [
                "/c", "npm", "run", "start", "--",
                "--port", instance.Ports.ClientPort.ToString(CultureInfo.InvariantCulture),
                "--host", "localhost",
            ],
            new Dictionary<string, string?>
            {
                ["BROWSER"] = "none",
            },
            cancellationToken);

    private async Task EnsureClientDependenciesAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
    {
        var clientPath = Path.Combine(instance.WorktreePath, "client");
        var lockFilePath = Path.Combine(clientPath, "package-lock.json");
        var nodeModulesPath = Path.Combine(clientPath, "node_modules");
        var angularBuilderPath = Path.Combine(nodeModulesPath, "@angular", "build", "package.json");
        var ngShimPath = Path.Combine(nodeModulesPath, ".bin", OperatingSystem.IsWindows() ? "ng.cmd" : "ng");

        if (Directory.Exists(nodeModulesPath)
            && File.Exists(angularBuilderPath)
            && File.Exists(ngShimPath)
            && (!File.Exists(lockFilePath) || Directory.GetLastWriteTimeUtc(nodeModulesPath) >= File.GetLastWriteTimeUtc(lockFilePath)))
        {
            return;
        }

        ProgressOutput.Write("Installing client dependencies...");
        var npmArguments = File.Exists(lockFilePath)
            ? BuildNpmArguments("ci")
            : BuildNpmArguments("install");
        var result = await processRunner.RunAsync(
            ToolExecutables.NpmShell,
            npmArguments,
            clientPath,
            null,
            cancellationToken);

        result.EnsureSuccess("Installing client dependencies failed.");
    }

    private Task EnsureDocumentProcessorAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
        => EnsureManagedProcessAsync(
            instance,
            ProcessKind.DocumentProcessor,
            Path.Combine(instance.WorktreePath, "server"),
            "dotnet",
            [
                "run",
                "--project", "UnifiedPlatform.DocumentProcessor.Service/UnifiedPlatform.DocumentProcessor.Service.csproj",
            ],
            BuildDocumentProcessorEnvironment(instance),
            cancellationToken);

    private Task EnsureUnifiedPlatformServiceAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
        => EnsureManagedProcessAsync(
            instance,
            ProcessKind.UnifiedPlatformService,
            Path.Combine(instance.WorktreePath, "server"),
            "dotnet",
            [
                "run",
                "--project", "UnifiedPlatform.Service/UnifiedPlatform.Service.csproj",
            ],
            BuildUnifiedPlatformServiceEnvironment(instance),
            cancellationToken);

    private Task EnsureProjectLocatorIndexerAsync(ManagedInstanceRecord instance, CancellationToken cancellationToken = default)
        => EnsureManagedProcessAsync(
            instance,
            ProcessKind.ProjectLocatorIndexer,
            Path.Combine(instance.WorktreePath, "server"),
            "dotnet",
            [
                "run",
                "--project", "UnifiedPlatform.ProjectLocator.Indexer/UnifiedPlatform.ProjectLocator.Indexer.csproj",
                "--", "index",
            ],
            new Dictionary<string, string?>
            {
                ["ApiUrl"] = $"http://localhost:{instance.Ports.WebApiHttpPort}/projectlocator",
            },
            cancellationToken);

    private async Task EnsureProcessAsync(ManagedInstanceRecord instance, ProcessKind kind, CancellationToken cancellationToken = default)
    {
        switch (kind)
        {
            case ProcessKind.Azurite:
                await EnsureAzuriteAsync(instance, cancellationToken);
                break;
            case ProcessKind.WebApi:
                await EnsureWebApiAsync(instance, cancellationToken);
                break;
            case ProcessKind.Angular:
                await EnsureClientDependenciesAsync(instance, cancellationToken);
                await EnsureAngularAsync(instance, cancellationToken);
                break;
            case ProcessKind.DocumentProcessor:
                await EnsureDocumentProcessorAsync(instance, cancellationToken);
                break;
            case ProcessKind.UnifiedPlatformService:
                await EnsureUnifiedPlatformServiceAsync(instance, cancellationToken);
                break;
            case ProcessKind.ProjectLocatorIndexer:
                await EnsureProjectLocatorIndexerAsync(instance, cancellationToken);
                break;
            default:
                throw new InvalidOperationException($"Unsupported process kind: {kind}");
        }
    }

    private Dictionary<string, string?> BuildWebApiEnvironment(ManagedInstanceRecord instance)
    {
        var azureConnectionString = azuriteManager.BuildConnectionString(instance);
        return new Dictionary<string, string?>
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["ASPNETCORE_URLS"] = $"https://localhost:{instance.Ports.WebApiHttpsPort};http://localhost:{instance.Ports.WebApiHttpPort}",
            ["ClientOrigins__0"] = $"http://localhost:{instance.Ports.ClientPort}",
            ["ConnectionStrings__unifiedPlatformConnectionString"] = BuildSqlConnectionString(instance),
            ["ConnectionStrings__azureConnectionString"] = azureConnectionString,
        };
    }

    private Dictionary<string, string?> BuildDocumentProcessorEnvironment(ManagedInstanceRecord instance)
    {
        var azureConnectionString = azuriteManager.BuildConnectionString(instance);
        return new Dictionary<string, string?>
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["AzureStorage__ConnectionString"] = azureConnectionString,
            ["AzureStorage__SqlConnectionString"] = BuildSqlConnectionString(instance),
            ["Workers__DoclingWorker__Enabled"] = "true",
            ["Workers__EmbeddingWorker__Enabled"] = "true",
        };
    }

    private Dictionary<string, string?> BuildUnifiedPlatformServiceEnvironment(ManagedInstanceRecord instance)
    {
        var azureConnectionString = azuriteManager.BuildConnectionString(instance);
        return new Dictionary<string, string?>
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["ConnectionStrings__azureConnectionString"] = azureConnectionString,
            ["ConnectionStrings__unifiedPlatformConnectionString"] = BuildSqlConnectionString(instance),
        };
    }

    private string BuildSqlConnectionString(ManagedInstanceRecord instance)
        => WorktreeConnectionStrings.BuildInstanceConnectionString(instance, instance.WorktreePath, startupContext.RepoRoot);

    private async Task EnsureManagedProcessAsync(
        ManagedInstanceRecord instance,
        ProcessKind kind,
        string workingDirectory,
        string executable,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string?> environmentVariables,
        CancellationToken cancellationToken = default)
    {
        if (instance.Processes.Any(record => record.Kind == kind && IsAlive(record.ProcessId)))
        {
            return;
        }

        var process = await LaunchManagedProcessAsync(instance, kind, workingDirectory, executable, arguments, environmentVariables, cancellationToken);
        instance.Processes.RemoveAll(record => record.Kind == kind);
        instance.Processes.Add(process);
    }

    private async Task<ManagedProcessRecord> LaunchManagedProcessAsync(
        ManagedInstanceRecord instance,
        ProcessKind kind,
        string workingDirectory,
        string executable,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string?> environmentVariables,
        CancellationToken cancellationToken = default)
    {
        var logsRoot = Path.Combine(startupContext.StateRoot, "logs", instance.Id);
        var scriptsRoot = Path.Combine(startupContext.StateRoot, "pids", instance.Id);
        Directory.CreateDirectory(logsRoot);
        Directory.CreateDirectory(scriptsRoot);

        var logStamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
        var stdoutLogPath = Path.Combine(logsRoot, $"{kind.ToString().ToLowerInvariant()}-{logStamp}.stdout.log");
        var stderrLogPath = Path.Combine(logsRoot, $"{kind.ToString().ToLowerInvariant()}-{logStamp}.stderr.log");
        var wrapperPath = Path.Combine(scriptsRoot, $"{kind.ToString().ToLowerInvariant()}.ps1");
        var pidPath = Path.Combine(scriptsRoot, $"{kind.ToString().ToLowerInvariant()}.pid");
        var stdinPath = Path.Combine(scriptsRoot, $"{kind.ToString().ToLowerInvariant()}.stdin.txt");
        if (File.Exists(pidPath))
        {
            File.Delete(pidPath);
        }
        File.WriteAllText(stdinPath, string.Empty);
        File.WriteAllText(wrapperPath, BuildWrapperScript(workingDirectory, executable, arguments, environmentVariables, stdinPath, stdoutLogPath, stderrLogPath, pidPath));

        // Verify executable is available
        var executableCheck = await processRunner.RunAsync(
            "where.exe",
            executable,
            workingDirectory,
            null,
            CancellationToken.None);
        if (executableCheck.ExitCode != 0)
        {
            throw new InvalidOperationException($"Executable '{executable}' not found in PATH. Please ensure it is installed.");
        }

        var wrapperArguments = $"-NoLogo -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{wrapperPath}\"";
        ProgressOutput.Write($"Launching {kind} process...");
        CommandResult result;
        try
        {
            result = await processRunner.RunAsync(
                "powershell.exe",
                wrapperArguments,
                workingDirectory,
                null,
                cancellationToken);
        }
        catch (TimeoutException)
        {
            throw new InvalidOperationException($"Timeout starting {kind}. The process took longer than 30 seconds to start. Check that {executable} is installed and accessible.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            CleanupCanceledLaunch(pidPath);
            throw;
        }

        try
        {
            await Task.Delay(1500, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            CleanupCanceledLaunch(pidPath);
            throw;
        }

        var childProcessId = ReadProcessId(pidPath);
        if (childProcessId is null || !IsAlive(childProcessId.Value))
        {
            var exitCode = childProcessId is null && result.ExitCode != 0
                ? result.ExitCode
                : childProcessId is null
                    ? -1
                    : TryGetExitCode(childProcessId.Value);
            throw new InvalidOperationException(BuildImmediateExitMessage(kind, exitCode, stdoutLogPath, stderrLogPath));
        }

        return new ManagedProcessRecord
        {
            Kind = kind,
            ProcessId = childProcessId.Value,
            WorkingDirectory = workingDirectory,
            CommandLine = $"{executable} {string.Join(' ', arguments)}",
            StdOutLogPath = stdoutLogPath,
            StdErrLogPath = stderrLogPath,
            StartedAtUtc = DateTimeOffset.UtcNow,
        };
    }

    private void CleanupCanceledLaunch(string pidPath)
    {
        var childProcessId = ReadProcessId(pidPath);
        if (childProcessId is not null)
        {
            TryKillProcess(childProcessId.Value);
        }

        if (File.Exists(pidPath))
        {
            File.Delete(pidPath);
        }
    }

    private static string BuildWrapperScript(
        string workingDirectory,
        string executable,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string?> environmentVariables,
        string stdinPath,
        string stdoutLogPath,
        string stderrLogPath,
        string pidPath)
    {
        var script = new StringBuilder();
        script.AppendLine("$ErrorActionPreference = 'Stop'");
        script.AppendLine("$ProgressPreference = 'SilentlyContinue'");
        script.AppendLine($"Set-Location -LiteralPath '{EscapeForSingleQuotedPowerShell(workingDirectory)}'");

        foreach (var (key, value) in environmentVariables)
        {
            script.AppendLine(value is null
                ? $"Remove-Item Env:{key} -ErrorAction SilentlyContinue"
                : $"$env:{key} = '{EscapeForSingleQuotedPowerShell(value)}'");
        }

        var argumentList = string.Join(", ", arguments.Select(argument => $"'{EscapeForSingleQuotedPowerShell(argument)}'"));
        var quotedExecutable = EscapeForSingleQuotedPowerShell(executable);
        var quotedStdin = EscapeForSingleQuotedPowerShell(stdinPath);
        var quotedStdout = EscapeForSingleQuotedPowerShell(stdoutLogPath);
        var quotedStderr = EscapeForSingleQuotedPowerShell(stderrLogPath);
        var quotedPid = EscapeForSingleQuotedPowerShell(pidPath);

        script.AppendLine("try {");
        // Use Start-Process which returns immediately with -PassThru
        // Note: For batch files (.cmd/.bat), Windows can execute them directly without cmd.exe
        script.AppendLine($"    $child = Start-Process -FilePath '{quotedExecutable}' -ArgumentList @({argumentList}) -WorkingDirectory '{EscapeForSingleQuotedPowerShell(workingDirectory)}' -RedirectStandardInput '{quotedStdin}' -RedirectStandardOutput '{quotedStdout}' -RedirectStandardError '{quotedStderr}' -WindowStyle Hidden -PassThru");

        script.AppendLine($"    Set-Content -LiteralPath '{quotedPid}' -Value $child.Id");
        script.AppendLine("    Start-Sleep -Milliseconds 200");
        script.AppendLine("    exit 0");
        script.AppendLine("} catch {");
        script.AppendLine($"    $_ | Out-File -FilePath '{quotedStderr}' -Append -Encoding utf8");
        script.AppendLine("    exit 1");
        script.AppendLine("}");
        return script.ToString();
    }

    private static string BuildImmediateExitMessage(ProcessKind kind, int exitCode, string stdoutLogPath, string stderrLogPath)
    {
        var stderrTail = ReadLogTail(stderrLogPath);
        var stdoutTail = ReadLogTail(stdoutLogPath);
        var detail = !string.IsNullOrWhiteSpace(stderrTail)
            ? stderrTail
            : !string.IsNullOrWhiteSpace(stdoutTail)
                ? stdoutTail
                : "No output was captured before the process exited.";
        var hint = BuildStartupHint(kind, detail);
        var builder = new StringBuilder()
            .AppendLine($"{kind} exited immediately (exit code {exitCode}).")
            .AppendLine($"stdout log: {stdoutLogPath}")
            .AppendLine($"stderr log: {stderrLogPath}")
            .AppendLine()
            .AppendLine("Recent output:")
            .Append(detail);

        if (!string.IsNullOrWhiteSpace(hint))
        {
            builder
                .AppendLine()
                .AppendLine()
                .AppendLine("Hint:")
                .Append(hint);
        }

        return builder.ToString();
    }

    private static string ReadLogTail(string path, int maxLines = 20)
    {
        if (!File.Exists(path))
        {
            return string.Empty;
        }

        var lines = File.ReadAllLines(path)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .TakeLast(maxLines)
            .ToArray();

        return lines.Length == 0
            ? string.Empty
            : string.Join(Environment.NewLine, lines);
    }

    private static int? ReadProcessId(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var text = File.ReadAllText(path).Trim();
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static int TryGetExitCode(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.HasExited ? process.ExitCode : 0;
        }
        catch
        {
            return -1;
        }
    }

    private static string BuildStartupHint(ProcessKind kind, string detail)
    {
        if (kind == ProcessKind.Angular
            && (detail.Contains("Node packages may not be installed", StringComparison.OrdinalIgnoreCase)
                || detail.Contains("@angular/build:dev-server", StringComparison.OrdinalIgnoreCase)))
        {
            return "Run 'npm install' in the worktree's client folder, then retry Start.";
        }

        return string.Empty;
    }

    private static string BuildNpmArguments(string command)
        => OperatingSystem.IsWindows() ? $"/c npm {command}" : command;

    private static string EscapeForSingleQuotedPowerShell(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value
            .Replace("'", "''", StringComparison.Ordinal)
            .Replace("\0", string.Empty, StringComparison.Ordinal);
    }
}

sealed record LockingProcessInfo(int ProcessId, string Name, string? ServiceName)
{
    public string DisplayName
        => string.IsNullOrWhiteSpace(ServiceName) ? Name : $"{Name} ({ServiceName})";
}

sealed class FileLockInspector
{
    private const int ErrorSuccess = 0;
    private const int ErrorMoreData = 234;
    private const int CchRmSessionKey = 32;
    private const int CchRmMaxAppName = 255;
    private const int CchRmMaxSvcName = 63;
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessQueryInformation = 0x0400;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int ProcessBasicInformationClass = 0;

    public IReadOnlyList<LockingProcessInfo> GetLockingProcesses(string worktreePath)
    {
        if (!OperatingSystem.IsWindows() || !Directory.Exists(worktreePath))
        {
            return [];
        }

        var lockingProcesses = new List<LockingProcessInfo>();
        lockingProcesses.AddRange(GetRestartManagerProcesses(worktreePath));
        lockingProcesses.AddRange(GetProcessesWithCurrentDirectory(worktreePath));

        return lockingProcesses
            .DistinctBy(process => process.ProcessId)
            .OrderBy(process => process.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(process => process.ProcessId)
            .ToList();
    }

    private static IReadOnlyList<LockingProcessInfo> GetRestartManagerProcesses(string worktreePath)
    {
        var resources = BuildResourceList(worktreePath).ToArray();
        if (resources.Length == 0)
        {
            return [];
        }

        uint sessionHandle = 0;
        var sessionKey = new StringBuilder(CchRmSessionKey + 1);
        var startResult = RmStartSession(out sessionHandle, 0, sessionKey);
        if (startResult != ErrorSuccess)
        {
            return [];
        }

        try
        {
            var registerResult = RmRegisterResources(sessionHandle, (uint)resources.Length, resources, 0, null, 0, null);
            if (registerResult != ErrorSuccess)
            {
                return [];
            }

            uint processInfoNeeded = 0;
            uint processInfo = 0;
            uint rebootReasons = 0;
            var listResult = RmGetList(sessionHandle, out processInfoNeeded, ref processInfo, null, out rebootReasons);
            if (listResult == ErrorSuccess)
            {
                return [];
            }

            if (listResult != ErrorMoreData || processInfoNeeded == 0)
            {
                return [];
            }

            var processes = new RmProcessInfo[processInfoNeeded];
            processInfo = processInfoNeeded;
            listResult = RmGetList(sessionHandle, out processInfoNeeded, ref processInfo, processes, out rebootReasons);
            if (listResult != ErrorSuccess)
            {
                return [];
            }

            return processes
                .Take((int)processInfo)
                .Where(process => process.Process.dwProcessId > 0)
                .Select(process => new LockingProcessInfo(
                    process.Process.dwProcessId,
                    string.IsNullOrWhiteSpace(process.strAppName) ? $"PID {process.Process.dwProcessId}" : process.strAppName,
                    string.IsNullOrWhiteSpace(process.strServiceShortName) ? null : process.strServiceShortName))
                .ToList();
        }
        finally
        {
            RmEndSession(sessionHandle);
        }
    }

    private static IReadOnlyList<LockingProcessInfo> GetProcessesWithCurrentDirectory(string worktreePath)
    {
        var matches = new List<LockingProcessInfo>();
        var normalizedRoot = EnsureTrailingSeparator(Path.GetFullPath(worktreePath));

        foreach (var process in Process.GetProcesses())
        {
            try
            {
                using (process)
                {
                    if (process.Id == Environment.ProcessId || process.HasExited)
                    {
                        continue;
                    }

                    var currentDirectory = TryGetCurrentDirectory(process.Id);
                    if (string.IsNullOrWhiteSpace(currentDirectory))
                    {
                        continue;
                    }

                    var fullCurrentDirectory = EnsureTrailingSeparator(Path.GetFullPath(currentDirectory));
                    if (!fullCurrentDirectory.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    matches.Add(new LockingProcessInfo(process.Id, process.ProcessName, null));
                }
            }
            catch
            {
            }
        }

        return matches;
    }

    private static IEnumerable<string> BuildResourceList(string worktreePath)
    {
        yield return Path.GetFullPath(worktreePath);

        foreach (var directory in Directory.EnumerateDirectories(worktreePath))
        {
            yield return directory;
        }
    }

    private static string EnsureTrailingSeparator(string path)
        => path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

    private static string? TryGetCurrentDirectory(int processId)
    {
        var processHandle = OpenProcess(ProcessVmRead | ProcessQueryInformation | ProcessQueryLimitedInformation, false, processId);
        if (processHandle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var queryResult = NtQueryInformationProcess(
                processHandle,
                ProcessBasicInformationClass,
                out ProcessBasicInformation processInformation,
                (uint)Marshal.SizeOf<ProcessBasicInformation>(),
                out _);

            if (queryResult != 0 || processInformation.PebBaseAddress == IntPtr.Zero)
            {
                return null;
            }

            var peb = ReadStruct<Peb>(processHandle, processInformation.PebBaseAddress);
            if (peb.ProcessParameters == IntPtr.Zero)
            {
                return null;
            }

            var processParameters = ReadStruct<RtlUserProcessParameters>(processHandle, peb.ProcessParameters);
            var currentDirectory = processParameters.CurrentDirectory.DosPath;
            if (currentDirectory.Length == 0 || currentDirectory.Buffer == IntPtr.Zero)
            {
                return null;
            }

            var buffer = new byte[currentDirectory.Length];
            if (!ReadProcessMemory(processHandle, currentDirectory.Buffer, buffer, buffer.Length, out var bytesRead)
                || bytesRead.ToInt64() < buffer.Length)
            {
                return null;
            }

            return Encoding.Unicode.GetString(buffer).TrimEnd('\0');
        }
        catch
        {
            return null;
        }
        finally
        {
            CloseHandle(processHandle);
        }
    }

    private static T ReadStruct<T>(IntPtr processHandle, IntPtr address)
        where T : struct
    {
        var buffer = new byte[Marshal.SizeOf<T>()];
        if (!ReadProcessMemory(processHandle, address, buffer, buffer.Length, out var bytesRead)
            || bytesRead.ToInt64() < buffer.Length)
        {
            throw new InvalidOperationException("Unable to read process memory.");
        }

        var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            return Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
        }
        finally
        {
            handle.Free();
        }
    }

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmStartSession(out uint sessionHandle, int sessionFlags, StringBuilder sessionKey);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmRegisterResources(
        uint sessionHandle,
        uint fileCount,
        string[] resources,
        uint applicationCount,
        RmUniqueProcess[]? applications,
        uint serviceCount,
        string[]? services);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmGetList(
        uint sessionHandle,
        out uint processInfoNeeded,
        ref uint processInfo,
        [Out] RmProcessInfo[]? processes,
        out uint rebootReasons);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmEndSession(uint sessionHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadProcessMemory(
        IntPtr processHandle,
        IntPtr baseAddress,
        [Out] byte[] buffer,
        int size,
        out IntPtr bytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(
        IntPtr processHandle,
        int processInformationClass,
        out ProcessBasicInformation processInformation,
        uint processInformationLength,
        out uint returnLength);

    [StructLayout(LayoutKind.Sequential)]
    private struct RmUniqueProcess
    {
        public int dwProcessId;
        public System.Runtime.InteropServices.ComTypes.FILETIME ProcessStartTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct RmProcessInfo
    {
        public RmUniqueProcess Process;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CchRmMaxAppName + 1)]
        public string strAppName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CchRmMaxSvcName + 1)]
        public string strServiceShortName;

        public uint ApplicationType;
        public uint AppStatus;
        public uint TSSessionId;

        [MarshalAs(UnmanagedType.Bool)]
        public bool bRestartable;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessBasicInformation
    {
        public IntPtr Reserved1;
        public IntPtr PebBaseAddress;
        public IntPtr Reserved2;
        public IntPtr Reserved3;
        public IntPtr UniqueProcessId;
        public IntPtr Reserved4;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Peb
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public byte[] Reserved1;

        public byte BeingDebugged;
        public byte Reserved2;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public IntPtr[] Reserved3;

        public IntPtr Ldr;
        public IntPtr ProcessParameters;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString
    {
        public ushort Length;
        public ushort MaximumLength;
        public IntPtr Buffer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CurrentDirectoryInfo
    {
        public UnicodeString DosPath;
        public IntPtr Handle;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RtlUserProcessParameters
    {
        public uint MaximumLength;
        public uint Length;
        public uint Flags;
        public uint DebugFlags;
        public IntPtr ConsoleHandle;
        public uint ConsoleFlags;
        public IntPtr StandardInput;
        public IntPtr StandardOutput;
        public IntPtr StandardError;
        public CurrentDirectoryInfo CurrentDirectory;
    }
}

static class ProgressOutput
{
    private sealed class ScopeState(IProgress<string>? progress, bool writeToConsole)
    {
        public IProgress<string>? Progress { get; } = progress;

        public bool WriteToConsole { get; } = writeToConsole;
    }

    private sealed class ScopeRestorer(ScopeState? previous) : IDisposable
    {
        public void Dispose()
            => state.Value = previous;
    }

    private static readonly AsyncLocal<ScopeState?> state = new();

    public static IDisposable BeginScope(IProgress<string>? progress, bool writeToConsole)
    {
        var previous = state.Value;
        state.Value = new ScopeState(progress, writeToConsole);
        return new ScopeRestorer(previous);
    }

    public static void Write(string message)
    {
        var scope = state.Value;
        scope?.Progress?.Report(message);

        if (scope?.WriteToConsole ?? true)
        {
            Console.WriteLine($"STATUS: {message}");
        }
    }
}

sealed class DoctorService(
    StartupContext startupContext,
    IProcessRunner processRunner,
    DatabaseProvisioner databaseProvisioner,
    Func<Task<SqlConnectivityResult>>? sqlConnectivityProbe = null)
{
    public async Task<DoctorResult> RunAsync()
    {
        var checks = new List<DoctorCheck>();
        foreach (var check in GetVersionChecks())
        {
            checks.Add(await RunVersionCheckAsync(check.Executable, check.Arguments, startupContext.RepoRoot, check.DisplayName));
        }
        checks.Add(await RunSqlConnectivityCheckAsync());

        return new DoctorResult(checks);
    }

    internal static IReadOnlyList<ToolVersionCheck> GetVersionChecks()
        =>
        [
            new("git", "--version", "git"),
            new("dotnet", "--version", "dotnet"),
            new("node", "--version", "node"),
            new(ToolExecutables.NpmShell, OperatingSystem.IsWindows() ? "/c npm --version" : "--version", "npm"),
            new(ToolExecutables.AzureCli, "--version", "az"),
            new(ToolExecutables.Azurite, "--version", "azurite"),
        ];

    private async Task<DoctorCheck> RunVersionCheckAsync(string executable, string arguments, string workingDirectory, string? displayName = null)
    {
        try
        {
            var result = await processRunner.RunAsync(executable, arguments, workingDirectory);
            if (result.ExitCode == 0)
            {
                return new DoctorCheck(displayName ?? executable, true, result.StandardOutput.Trim());
            }

            return new DoctorCheck(displayName ?? executable, false, result.StandardError.Trim());
        }
        catch (Exception ex)
        {
            return new DoctorCheck(displayName ?? executable, false, ex.Message);
        }
    }

    private async Task<DoctorCheck> RunSqlConnectivityCheckAsync()
    {
        var connectivity = await (sqlConnectivityProbe?.Invoke() ?? databaseProvisioner.TestConnectivityAsync());
        return connectivity.IsAvailable
            ? new DoctorCheck("sql", true, $"Connected to {connectivity.DataSource}")
            : new DoctorCheck("sql", false, connectivity.Error ?? "Unknown SQL connectivity failure");
    }
}

sealed record ToolVersionCheck(string Executable, string Arguments, string DisplayName);

sealed class DashboardRenderer
{
    public void Render(DashboardSnapshot snapshot)
    {
        AnsiConsole.Write(
            new Rule("[bold yellow]UnifiedPlatform Worktree Manager[/]")
                .Centered());

        var summary = new Grid();
        summary.AddColumn();
        summary.AddColumn();
        summary.AddRow(
            $"[bold]Repo[/] {Markup.Escape(snapshot.StartupContext.RepoRoot)}",
            $"[bold]State[/] {Markup.Escape(snapshot.StartupContext.StateRoot)}");
        summary.AddRow(
            $"[bold]Managed instances[/] {snapshot.ManagedInstances.Count}",
            $"[bold]Unmanaged worktrees[/] {snapshot.UnmanagedWorktrees.Count}");
        AnsiConsole.Write(summary);
        AnsiConsole.WriteLine();

        var table = new Table().RoundedBorder().Expand();
        table.AddColumn("Branch");
        table.AddColumn("Status");
        table.AddColumn("Ports");
        table.AddColumn("Git");
        table.AddColumn("PR");
        table.AddColumn("Path");

        foreach (var instance in snapshot.ManagedInstances)
        {
            table.AddRow(
                $"[bold]{Markup.Escape(instance.Record.LocalBranch)}[/]\n[grey]{Markup.Escape(instance.Record.Id)}[/]",
                RuntimeMarkup(instance.RuntimeStatus),
                $"client {instance.Record.Ports.ClientPort}\napi {instance.Record.Ports.WebApiHttpsPort}",
                BuildGitMarkup(instance.GitStatus),
                BuildPrMarkup(instance.Record.PullRequest),
                Markup.Escape(instance.Record.WorktreePath));
        }

        if (snapshot.ManagedInstances.Count == 0)
        {
            table.AddEmptyRow();
        }

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();

        if (snapshot.UnmanagedWorktrees.Count > 0)
        {
            var unmanaged = new Table().RoundedBorder();
            unmanaged.Title = new TableTitle("Unmanaged Git Worktrees");
            unmanaged.AddColumn("Path");
            unmanaged.AddColumn("Branch");
            foreach (var worktree in snapshot.UnmanagedWorktrees)
            {
                unmanaged.AddRow(Markup.Escape(worktree.Path), Markup.Escape(worktree.Branch ?? "(detached)"));
            }

            AnsiConsole.Write(unmanaged);
            AnsiConsole.WriteLine();
        }
    }

    public void RenderDoctor(DoctorResult result)
    {
        var table = new Table().RoundedBorder().Expand();
        table.Title = new TableTitle("Doctor");
        table.AddColumn("Check");
        table.AddColumn("Status");
        table.AddColumn("Details");

        foreach (var check in result.Checks)
        {
            table.AddRow(
                check.Name,
                check.IsSuccess ? "[green]OK[/]" : "[red]FAIL[/]",
                Markup.Escape(check.Detail));
        }

        AnsiConsole.Write(table);
    }

    public void RenderLogPreview(LogChoice logChoice)
    {
        var panel = new Panel(ReadTail(logChoice.StdOutLogPath))
        {
            Header = new PanelHeader($"{logChoice.Kind} stdout"),
            Expand = true,
        };
        AnsiConsole.Write(panel);

        if (File.Exists(logChoice.StdErrLogPath) && new FileInfo(logChoice.StdErrLogPath).Length > 0)
        {
            AnsiConsole.Write(new Panel(ReadTail(logChoice.StdErrLogPath))
            {
                Header = new PanelHeader($"{logChoice.Kind} stderr"),
                Expand = true,
            });
        }
    }

    private static string BuildGitMarkup(GitStatusSnapshot gitStatus)
    {
        if (gitStatus.IsMissing)
        {
            return "[red]Missing[/]";
        }

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(gitStatus.TrackingBranch))
        {
            parts.Add(gitStatus.TrackingBranch);
        }

        if (gitStatus.AheadCount > 0 || gitStatus.BehindCount > 0)
        {
            parts.Add($"a{gitStatus.AheadCount}/b{gitStatus.BehindCount}");
        }

        parts.Add($"S{gitStatus.StagedCount} M{gitStatus.ModifiedCount} U{gitStatus.UntrackedCount}");
        return Markup.Escape(string.Join(" ", parts));
    }

    private static string BuildPrMarkup(PullRequestSummary? summary)
    {
        if (summary is null)
        {
            return "[grey]No PR[/]";
        }

        return $"[bold]#{summary.PullRequestId}[/] {Markup.Escape(summary.Status)}\n{Markup.Escape(summary.Title)}";
    }

    private static string RuntimeMarkup(RuntimeStatus runtimeStatus)
        => runtimeStatus switch
        {
            RuntimeStatus.Running => "[green]Running[/]",
            RuntimeStatus.Stopped => "[yellow]Stopped[/]",
            RuntimeStatus.MissingWorktree => "[red]Missing[/]",
            _ => runtimeStatus.ToString(),
        };

    private static string ReadTail(string path)
    {
        if (!File.Exists(path))
        {
            return "Log file not found.";
        }

        var lines = File.ReadLines(path).TakeLast(40);
        return string.Join(Environment.NewLine, lines);
    }
}

sealed class WorkflowManager(
    StartupContext startupContext,
    InstanceRegistry instanceRegistry,
    GitService gitService,
    AzureDevOpsService azureDevOpsService,
    PortAllocator portAllocator,
    DatabaseProvisioner databaseProvisioner,
    ClientConfigWriter clientConfigWriter,
    ProcessSupervisor processSupervisor,
    DashboardRenderer dashboardRenderer,
    DoctorService doctorService)
{
    public async Task<int> RunTuiAsync()
    {
        while (true)
        {
            var snapshot = await BuildDashboardSnapshotAsync();
            AnsiConsole.Clear();
            dashboardRenderer.Render(snapshot);

            var action = AnsiConsole.Prompt(
                new SelectionPrompt<TuiAction>()
                    .Title("[bold]Choose an action[/]")
                    .UseConverter(action => action switch
                    {
                        TuiAction.Refresh => "Refresh dashboard",
                        TuiAction.Create => "Create worktree instance",
                        TuiAction.Adopt => "Adopt existing worktree",
                        TuiAction.Start => "Start instance",
                        TuiAction.Stop => "Stop instance",
                        TuiAction.Remove => "Remove instance",
                        TuiAction.FetchPull => "Fetch and pull instance branch",
                        TuiAction.OpenShell => "Open shell in worktree",
                        TuiAction.OpenExplorer => "Open Explorer",
                        TuiAction.OpenVsCode => "Open VS Code",
                        TuiAction.OpenVisualStudio => "Open Visual Studio",
                        TuiAction.RebuildDb => "Rebuild database",
                        TuiAction.ViewLogs => "View logs",
                        TuiAction.Doctor => "Run doctor",
                        TuiAction.Quit => "Quit",
                        _ => action.ToString(),
                    })
                    .AddChoices(Enum.GetValues<TuiAction>()));

            if (action == TuiAction.Quit)
            {
                return 0;
            }

            try
            {
                switch (action)
                {
                    case TuiAction.Refresh:
                        await RefreshAsync(null);
                        break;
                    case TuiAction.Create:
                        await CreateInstanceAsync(new CreateSettings());
                        break;
                    case TuiAction.Adopt:
                    {
                        var path = AnsiConsole.Ask<string>("Worktree path:");
                        await AdoptWorktreeAsync(new AdoptSettings { Path = path });
                        break;
                    }
                    case TuiAction.Start:
                        await StartSelectedFromTuiAsync();
                        break;
                    case TuiAction.Stop:
                        await StopSelectedFromTuiAsync();
                        break;
                    case TuiAction.Remove:
                        await RemoveSelectedFromTuiAsync();
                        break;
                    case TuiAction.FetchPull:
                        await FetchPullSelectedAsync();
                        break;
                    case TuiAction.OpenShell:
                        await OpenSelectedAsync(OpenTarget.Shell);
                        break;
                    case TuiAction.OpenExplorer:
                        await OpenSelectedAsync(OpenTarget.Explorer);
                        break;
                    case TuiAction.OpenVsCode:
                        await OpenSelectedAsync(OpenTarget.VsCode);
                        break;
                    case TuiAction.OpenVisualStudio:
                        await OpenSelectedAsync(OpenTarget.VisualStudio);
                        break;
                    case TuiAction.RebuildDb:
                        await RebuildDatabaseSelectedAsync();
                        break;
                    case TuiAction.ViewLogs:
                        await ViewLogsSelectedAsync();
                        break;
                    case TuiAction.Doctor:
                        await RunDoctorAsync();
                        break;
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex, ExceptionFormats.ShortenEverything | ExceptionFormats.ShowLinks);
                AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
                Console.ReadKey(intercept: true);
            }
        }
    }

    public Task<DashboardSnapshot> GetDashboardSnapshotAsync()
        => BuildDashboardSnapshotAsync();

    public Task<IReadOnlyList<string>> GetRemoteBranchesAsync()
        => GetRemoteBranchesCoreAsync();

    public Task<DoctorResult> GetDoctorResultAsync()
        => doctorService.RunAsync();

    public async Task<int> CreateInstanceAsync(CreateSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var remoteBranch = settings.RemoteBranch;
        if (string.IsNullOrWhiteSpace(remoteBranch))
        {
            remoteBranch = await PromptForRemoteBranchAsync();
        }

        if (string.IsNullOrWhiteSpace(remoteBranch))
        {
            throw new InvalidOperationException("A remote branch is required.");
        }

        var localBranch = string.IsNullOrWhiteSpace(settings.Branch)
            ? NormalizeBranchName(remoteBranch)
            : settings.Branch.Trim();

        var worktreePath = string.IsNullOrWhiteSpace(settings.Path)
            ? BuildDefaultWorktreePath(localBranch)
            : Path.GetFullPath(settings.Path);

        if (registry.FindByPath(worktreePath) is not null)
        {
            throw new InvalidOperationException($"A managed instance already exists for {worktreePath}.");
        }

        await ValidatePrerequisitesAsync(worktreePath);

        try
        {
            await gitService.FetchAsync(startupContext.RepoRoot);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"Failed to fetch from remote repository. Ensure you have network connectivity and access to the remote: {ex.Message}", ex);
        }

        try
        {
            await gitService.CreateWorktreeAsync(startupContext.RepoRoot, worktreePath, localBranch, remoteBranch);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"Failed to create git worktree at '{worktreePath}' for branch '{localBranch}': {ex.Message}", ex);
        }

        ManagedInstanceRecord instance;
        try
        {
            instance = await CreateManagedInstanceRecordAsync(worktreePath, localBranch, remoteBranch, registry);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"Failed to allocate resources for instance: {ex.Message}", ex);
        }

        registry.Instances.Add(instance);

        try
        {
            await instanceRegistry.SaveAsync(registry);
        }
        catch (Exception ex)
        {
            registry.Instances.Remove(instance);
            throw new InvalidOperationException($"Failed to save instance registry. The instance was not created. Error: {ex.Message}", ex);
        }

        if (emitConsole)
        {
            RenderInstanceCreated(instance);
        }

        return 0;
    }

    private async Task ValidatePrerequisitesAsync(string worktreePath)
    {
        var errors = new List<string>();

        if (!Directory.Exists(startupContext.RepoRoot))
        {
            errors.Add($"Repository root does not exist: {startupContext.RepoRoot}");
        }

        if (!StartupContext.HasGitMetadata(startupContext.RepoRoot))
        {
            errors.Add($"The path '{startupContext.RepoRoot}' is not a valid git repository.");
        }

        var parentDirectory = Path.GetDirectoryName(worktreePath);
        if (!string.IsNullOrEmpty(parentDirectory) && !Directory.Exists(parentDirectory))
        {
            try
            {
                Directory.CreateDirectory(parentDirectory);
            }
            catch (Exception ex)
            {
                errors.Add($"Cannot create worktree parent directory '{parentDirectory}': {ex.Message}");
            }
        }

        try
        {
            var testFile = Path.Combine(startupContext.StateRoot, $".write_test_{Guid.NewGuid():N}.tmp");
            File.WriteAllText(testFile, "test");
            File.Delete(testFile);
        }
        catch (Exception ex)
        {
            errors.Add($"Cannot write to state directory '{startupContext.StateRoot}': {ex.Message}");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Prerequisite validation failed:{Environment.NewLine}{string.Join(Environment.NewLine, errors.Select(e => $"  - {e}"))}");
        }

        await Task.CompletedTask;
    }

    public async Task<int> AdoptWorktreeAsync(AdoptSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var worktreePath = Path.GetFullPath(settings.Path);
        if (!Directory.Exists(worktreePath))
        {
            throw new DirectoryNotFoundException($"Worktree path not found: {worktreePath}");
        }

        if (registry.FindByPath(worktreePath) is not null)
        {
            throw new InvalidOperationException($"A managed instance already exists for {worktreePath}.");
        }

        GitStatusSnapshot gitStatus;
        try
        {
            gitStatus = await gitService.GetStatusAsync(worktreePath);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"Failed to get git status for '{worktreePath}'. Ensure this is a valid git worktree: {ex.Message}", ex);
        }

        var remoteBranch = settings.RemoteBranch;
        if (string.IsNullOrWhiteSpace(remoteBranch))
        {
            remoteBranch = gitStatus.TrackingBranch?.Replace("origin/", string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        ManagedInstanceRecord instance;
        try
        {
            instance = await CreateManagedInstanceRecordAsync(worktreePath, gitStatus.Branch, remoteBranch, registry);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"Failed to allocate resources for instance: {ex.Message}", ex);
        }

        registry.Instances.Add(instance);

        try
        {
            await instanceRegistry.SaveAsync(registry);
        }
        catch (Exception ex)
        {
            registry.Instances.Remove(instance);
            throw new InvalidOperationException($"Failed to save instance registry. The worktree was not adopted. Error: {ex.Message}", ex);
        }

        if (emitConsole)
        {
            RenderInstanceCreated(instance);
        }

        return 0;
    }

    public async Task<int> StartInstanceAsync(StartSettings settings, bool emitConsole = true, CancellationToken cancellationToken = default)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, settings);
        ProgressOutput.Write($"Preparing {instance.LocalBranch}...");
        await EnsurePortBlockAsync(registry, instance, emitConsole);
        cancellationToken.ThrowIfCancellationRequested();
        ProgressOutput.Write("Writing client configuration...");
        await clientConfigWriter.WriteAsync(instance, GetApiUrl(instance), cancellationToken);
        await databaseProvisioner.PublishAsync(instance, cancellationToken);

        var options = StartOptions.FromSettings(settings);
        await processSupervisor.StartCoreAsync(instance, options, cancellationToken);
        ProgressOutput.Write("Saving instance state...");
        instance.LastHealthCheckUtc = DateTimeOffset.UtcNow;
        await instanceRegistry.SaveAsync(registry);

        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[green]Started[/] {instance.LocalBranch} on client port [bold]{instance.Ports.ClientPort}[/] and WebApi HTTPS [bold]{instance.Ports.WebApiHttpsPort}[/].");
        }

        return 0;
    }

    public async Task<int> StopInstanceAsync(StopSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, settings);
        await processSupervisor.StopAllAsync(instance);
        instance.LastHealthCheckUtc = DateTimeOffset.UtcNow;
        await instanceRegistry.SaveAsync(registry);

        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[yellow]Stopped[/] {instance.LocalBranch}.");
        }

        return 0;
    }

    public async Task StopProcessAsync(ProcessSelectionRequest request, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, request.Selection);
        var process = ResolveManagedProcess(instance, request.ProcessKind);

        await processSupervisor.StopProcessAsync(instance, process.Kind);
        instance.LastHealthCheckUtc = DateTimeOffset.UtcNow;
        await instanceRegistry.SaveAsync(registry);

        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[yellow]Stopped[/] {process.Kind} for {instance.LocalBranch}.");
        }
    }

    public async Task StartProcessAsync(ProcessSelectionRequest request, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, request.Selection);

        await processSupervisor.StartProcessAsync(instance, request.ProcessKind);
        instance.LastHealthCheckUtc = DateTimeOffset.UtcNow;
        await instanceRegistry.SaveAsync(registry);

        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[green]Started[/] {request.ProcessKind} for {instance.LocalBranch}.");
        }
    }

    public async Task RestartProcessAsync(ProcessSelectionRequest request, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, request.Selection);
        var process = ResolveManagedProcess(instance, request.ProcessKind);

        await processSupervisor.RestartProcessAsync(instance, process.Kind);
        instance.LastHealthCheckUtc = DateTimeOffset.UtcNow;
        await instanceRegistry.SaveAsync(registry);

        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[green]Restarted[/] {process.Kind} for {instance.LocalBranch}.");
        }
    }

    public async Task<int> RemoveInstanceAsync(RemoveSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, settings);

        await processSupervisor.StopAllAsync(instance);
        await processSupervisor.StopProcessesUsingWorktreeAsync(instance);
        if (settings.DropDatabase)
        {
            ProgressOutput.Write($"Dropping database {instance.DatabaseName}...");
            await databaseProvisioner.DropDatabaseAsync(instance);
        }

        try
        {
            await gitService.RemoveWorktreeAsync(startupContext.RepoRoot, instance.WorktreePath);
        }
        catch (InvalidOperationException exception) when (CanForceRemoveWorktree(instance.WorktreePath, exception.Message))
        {
            await processSupervisor.StopProcessesUsingWorktreeAsync(instance);
            await RemoveWorktreeDirectoryAsync(instance.WorktreePath);
        }

        await gitService.PruneWorktreesAsync(startupContext.RepoRoot);

        registry.Instances.Remove(instance);
        await instanceRegistry.SaveAsync(registry);

        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[red]Removed[/] {instance.LocalBranch}.");
        }

        return 0;
    }

    public async Task<int> RefreshAsync(string? instanceId, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        foreach (var instance in registry.Instances.Where(x => string.IsNullOrWhiteSpace(instanceId) || MatchesInstance(x, instanceId)))
        {
            instance.LastHealthCheckUtc = DateTimeOffset.UtcNow;
            processSupervisor.RefreshProcessRecords(instance);
            instance.PullRequest = await azureDevOpsService.TryGetPullRequestAsync(instance.RemoteBranch ?? instance.LocalBranch);
        }

        await instanceRegistry.SaveAsync(registry);
        if (emitConsole)
        {
            AnsiConsole.MarkupLine("[green]Refreshed instance metadata.[/]");
        }

        return 0;
    }

    public async Task<int> CleanupAsync(CleanupSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        foreach (var instance in registry.Instances.ToList())
        {
            processSupervisor.RefreshProcessRecords(instance);
            if (settings.PruneMissing && !Directory.Exists(instance.WorktreePath))
            {
                registry.Instances.Remove(instance);
            }
        }

        await instanceRegistry.SaveAsync(registry);
        if (emitConsole)
        {
            AnsiConsole.MarkupLine("[green]Cleanup complete.[/]");
        }

        return 0;
    }

    public Task<int> RunDoctorAsync()
        => RunDoctorAsync(new DoctorSettings());

    public async Task<int> RunDoctorAsync(DoctorSettings settings, bool emitConsole = true)
    {
        var result = await doctorService.RunAsync();
        if (settings.JsonOutput)
        {
            WriteJson(result);
            return result.HasFailures ? 1 : 0;
        }

        if (emitConsole)
        {
            dashboardRenderer.RenderDoctor(result);
        }

        return result.HasFailures ? 1 : 0;
    }

    public async Task<int> FetchPullAsync(FetchPullSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, settings);
        await gitService.FetchAsync(startupContext.RepoRoot);
        if (!string.IsNullOrWhiteSpace(instance.RemoteBranch))
        {
            await gitService.PullAsync(instance.WorktreePath, instance.RemoteBranch);
        }
        else
        {
            await gitService.PullAsync(instance.WorktreePath);
        }
        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[green]Fetched and pulled[/] {instance.LocalBranch}.");
        }

        return 0;
    }

    public async Task<int> OpenAsync(OpenSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, settings);
        await processSupervisor.OpenAsync(instance, WorktreeCommandLine.ParseOpenTarget(settings.Target));
        return 0;
    }

    public async Task<int> RebuildDatabaseAsync(RebuildDatabaseSettings settings, bool emitConsole = true)
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await ResolveInstanceAsync(registry, settings);
        await databaseProvisioner.PublishAsync(instance);
        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[green]Database refreshed[/] for {instance.DatabaseName}.");
        }

        return 0;
    }

    public async Task<int> WriteSnapshotJsonAsync()
    {
        var snapshot = await BuildDashboardSnapshotAsync();
        WriteJson(snapshot);
        return 0;
    }

    public async Task<int> WriteBranchesJsonAsync()
    {
        var remoteBranches = await GetRemoteBranchesCoreAsync();
        WriteJson(remoteBranches);
        return 0;
    }

    private async Task StartSelectedFromTuiAsync()
    {
        var instance = await PromptForManagedInstanceAsync("Select an instance to start");
        var withAngular = AnsiConsole.Confirm("Start Angular client?", defaultValue: true);
        var withWebApi = AnsiConsole.Confirm("Start Web API?", defaultValue: true);
        var withAzurite = AnsiConsole.Confirm("Start Azurite?", defaultValue: true);
        var withWorkers = AnsiConsole.Confirm("Start document processor workers too?", defaultValue: false);
        var withService = AnsiConsole.Confirm("Start UnifiedPlatform.Service too?", defaultValue: false);
        var withIndexer = AnsiConsole.Confirm("Run ProjectLocator indexer too?", defaultValue: false);

        await StartInstanceAsync(new StartSettings
        {
            Instance = instance.Id,
            WithAngular = withAngular,
            WithWebApi = withWebApi,
            WithAzurite = withAzurite,
            WithWorkers = withWorkers,
            WithService = withService,
            WithIndexer = withIndexer,
        });
    }

    private async Task StopSelectedFromTuiAsync()
    {
        var instance = await PromptForManagedInstanceAsync("Select an instance to stop");
        await StopInstanceAsync(new StopSettings { Instance = instance.Id });
    }

    private async Task RemoveSelectedFromTuiAsync()
    {
        var instance = await PromptForManagedInstanceAsync("Select an instance to remove");
        var dropDatabase = AnsiConsole.Confirm("Drop the per-instance SQL database too?", defaultValue: false);
        await RemoveInstanceAsync(new RemoveSettings { Instance = instance.Id, DropDatabase = dropDatabase });
    }

    private async Task FetchPullSelectedAsync()
    {
        var instance = await PromptForManagedInstanceAsync("Select an instance to fetch/pull");
        await gitService.FetchAsync(startupContext.RepoRoot);
        await gitService.PullAsync(instance.WorktreePath);
        AnsiConsole.MarkupLine($"[green]Fetched and pulled[/] {instance.LocalBranch}.");
    }

    private async Task OpenSelectedAsync(OpenTarget target)
    {
        var instance = await PromptForManagedInstanceAsync("Select an instance");
        await processSupervisor.OpenAsync(instance, target);
    }

    private async Task RebuildDatabaseSelectedAsync()
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await PromptForManagedInstanceAsync("Select an instance to rebuild the database for", registry);
        await databaseProvisioner.PublishAsync(instance);
        AnsiConsole.MarkupLine($"[green]Database refreshed[/] for {instance.DatabaseName}.");
    }

    private async Task ViewLogsSelectedAsync()
    {
        var registry = await instanceRegistry.LoadAsync();
        var instance = await PromptForManagedInstanceAsync("Select an instance to inspect logs", registry);
        processSupervisor.RefreshProcessRecords(instance);
        var logChoices = instance.Processes
            .Select(process => new LogChoice(process.Kind, process.StdOutLogPath, process.StdErrLogPath))
            .ToList();

        if (logChoices.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No managed process logs exist for this instance yet.[/]");
            return;
        }

        var selected = AnsiConsole.Prompt(
            new SelectionPrompt<LogChoice>()
                .Title("Select a process log")
                .UseConverter(choice => $"{choice.Kind} ({Path.GetFileName(choice.StdOutLogPath)})")
                .AddChoices(logChoices));

        dashboardRenderer.RenderLogPreview(selected);
        AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
        Console.ReadKey(intercept: true);
    }

    private async Task<DashboardSnapshot> BuildDashboardSnapshotAsync()
    {
        var registry = await instanceRegistry.LoadAsync();
        var gitWorktrees = await gitService.ListWorktreesAsync(startupContext.RepoRoot);
        var managedSnapshots = new List<InstanceSnapshot>();

        foreach (var instance in registry.Instances.OrderBy(x => x.LocalBranch, StringComparer.OrdinalIgnoreCase))
        {
            processSupervisor.RefreshProcessRecords(instance);
            var gitStatus = Directory.Exists(instance.WorktreePath)
                ? await gitService.GetStatusAsync(instance.WorktreePath)
                : GitStatusSnapshot.Missing(instance.LocalBranch);

            if (instance.PullRequest is null)
            {
                instance.PullRequest = await azureDevOpsService.TryGetPullRequestAsync(instance.RemoteBranch ?? instance.LocalBranch);
            }

            managedSnapshots.Add(new InstanceSnapshot(instance, gitStatus, ComputeRuntimeStatus(instance, gitStatus)));
        }

        await instanceRegistry.SaveAsync(registry);

        var primaryRepoRoot = string.IsNullOrWhiteSpace(startupContext.PrimaryRepoRoot)
            ? startupContext.RepoRoot
            : startupContext.PrimaryRepoRoot;
        var unmanagedWorktrees = gitWorktrees
            .Where(worktree => registry.FindByPath(worktree.Path) is null)
            .Where(worktree => !Path.GetFullPath(worktree.Path).Equals(Path.GetFullPath(primaryRepoRoot), StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new DashboardSnapshot(
            new StartupContextSnapshot(startupContext.RepoRoot, startupContext.StateRoot),
            managedSnapshots,
            unmanagedWorktrees,
            DateTimeOffset.UtcNow);
    }

    private RuntimeStatus ComputeRuntimeStatus(ManagedInstanceRecord instance, GitStatusSnapshot gitStatus)
    {
        if (!Directory.Exists(instance.WorktreePath))
        {
            return RuntimeStatus.MissingWorktree;
        }

        if (instance.Processes.Any(process => processSupervisor.IsAlive(process.ProcessId)))
        {
            return RuntimeStatus.Running;
        }

        return gitStatus.IsMissing ? RuntimeStatus.MissingWorktree : RuntimeStatus.Stopped;
    }

    private async Task<ManagedInstanceRecord> CreateManagedInstanceRecordAsync(string worktreePath, string localBranch, string? remoteBranch, AppRegistry registry)
    {
        var ports = portAllocator.AllocateNextBlock(registry);
        var id = $"inst-{Guid.NewGuid():N}"[..13];
        return new ManagedInstanceRecord
        {
            Id = id,
            WorktreePath = worktreePath,
            LocalBranch = localBranch,
            RemoteBranch = remoteBranch,
            DatabaseName = $"UnifiedPlatform_{SanitizeForName(id)}",
            AzuriteDataPath = Path.Combine(startupContext.StateRoot, "azurite", SanitizeForName(id)),
            Ports = ports,
            PullRequest = await azureDevOpsService.TryGetPullRequestAsync(remoteBranch ?? localBranch),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
        };
    }

    private async Task EnsurePortBlockAsync(AppRegistry registry, ManagedInstanceRecord instance, bool emitConsole)
    {
        if (instance.Processes.Any(process => processSupervisor.IsAlive(process.ProcessId)))
        {
            return;
        }

        if (portAllocator.IsAvailable(instance.Ports))
        {
            return;
        }

        instance.Ports = portAllocator.Reassign(registry, instance.Id);
        instance.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await instanceRegistry.SaveAsync(registry);
        if (emitConsole)
        {
            AnsiConsole.MarkupLine($"[yellow]Reassigned ports[/] for {instance.LocalBranch} because the reserved block was occupied.");
        }
    }

    private string GetApiUrl(ManagedInstanceRecord instance)
        => $"https://localhost:{instance.Ports.WebApiHttpsPort}";

    private async Task<ManagedInstanceRecord> ResolveInstanceAsync(AppRegistry registry, InstanceSelectorSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.Instance))
        {
            return registry.FindById(settings.Instance)
                ?? throw new InvalidOperationException($"Unknown instance: {settings.Instance}");
        }

        if (!string.IsNullOrWhiteSpace(settings.Branch))
        {
            return registry.FindByBranch(settings.Branch)
                ?? throw new InvalidOperationException($"No managed instance matches branch: {settings.Branch}");
        }

        return await PromptForManagedInstanceAsync("Select an instance", registry);
    }

    private async Task<ManagedInstanceRecord> ResolveInstanceAsync(AppRegistry registry, InstanceSelection selection)
    {
        if (!string.IsNullOrWhiteSpace(selection.InstanceId))
        {
            return registry.FindById(selection.InstanceId)
                ?? throw new InvalidOperationException($"Unknown instance: {selection.InstanceId}");
        }

        if (!string.IsNullOrWhiteSpace(selection.Branch))
        {
            return registry.FindByBranch(selection.Branch)
                ?? throw new InvalidOperationException($"No managed instance matches branch: {selection.Branch}");
        }

        return await PromptForManagedInstanceAsync("Select an instance", registry);
    }

    private static ManagedProcessRecord ResolveManagedProcess(ManagedInstanceRecord instance, ProcessKind kind)
        => instance.Processes.FirstOrDefault(process => process.Kind == kind)
            ?? throw new InvalidOperationException($"No managed {kind} process exists for {instance.LocalBranch}.");

    private static bool MatchesInstance(ManagedInstanceRecord instance, string candidate)
        => instance.Id.Equals(candidate, StringComparison.OrdinalIgnoreCase)
            || instance.LocalBranch.Equals(candidate, StringComparison.OrdinalIgnoreCase);

    private async Task<ManagedInstanceRecord> PromptForManagedInstanceAsync(string title, AppRegistry? registry = null)
    {
        registry ??= await instanceRegistry.LoadAsync();
        if (registry.Instances.Count == 0)
        {
            throw new InvalidOperationException("No managed worktree instances exist yet.");
        }

        return AnsiConsole.Prompt(
            new SelectionPrompt<ManagedInstanceRecord>()
                .Title(title)
                .UseConverter(instance => $"{instance.LocalBranch} [{instance.Id}]")
                .AddChoices(registry.Instances.OrderBy(x => x.LocalBranch, StringComparer.OrdinalIgnoreCase)));
    }

    private async Task<string?> PromptForRemoteBranchAsync()
    {
        var remoteBranches = await GetRemoteBranchesAsync();

        if (remoteBranches.Count == 0)
        {
            return AnsiConsole.Ask<string>("Remote branch:");
        }

        return AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Select a remote branch")
                .PageSize(20)
                .AddChoices(remoteBranches.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)));
    }

    private async Task<IReadOnlyList<string>> GetRemoteBranchesCoreAsync()
    {
        var remoteBranches = await azureDevOpsService.ListRemoteBranchesAsync();
        if (remoteBranches.Count > 0)
        {
            return remoteBranches;
        }

        return await gitService.ListRemoteBranchesAsync(startupContext.RepoRoot);
    }

    private string BuildDefaultWorktreePath(string branch)
    {
        Directory.CreateDirectory(startupContext.WorktreeRoot);
        var basePath = Path.Combine(startupContext.WorktreeRoot, SanitizeForPath(branch));
        if (!Directory.Exists(basePath))
        {
            return basePath;
        }

        var suffix = 2;
        while (Directory.Exists($"{basePath}-{suffix}"))
        {
            suffix++;
        }

        return $"{basePath}-{suffix}";
    }

    private static string NormalizeBranchName(string branch)
        => branch.Replace("origin/", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();

    private static string SanitizeForPath(string value)
    {
        var invalid = Path.GetInvalidFileNameChars().ToHashSet();
        var builder = new StringBuilder();
        foreach (var ch in value)
        {
            builder.Append(invalid.Contains(ch) || ch == '/' || ch == '\\' ? '-' : ch);
        }

        return builder.ToString().Trim('-');
    }

    private static string SanitizeForName(string value)
    {
        var builder = new StringBuilder();
        foreach (var ch in value)
        {
            builder.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '_');
        }

        return builder.ToString().Trim('_');
    }

    private bool CanForceRemoveWorktree(string worktreePath, string message)
    {
        if (!message.Contains("not a git repository", StringComparison.OrdinalIgnoreCase)
            && !message.Contains("is not a working tree", StringComparison.OrdinalIgnoreCase)
            && !message.Contains("access to the path", StringComparison.OrdinalIgnoreCase)
            && !message.Contains("being used by another process", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var fullPath = Path.GetFullPath(worktreePath);
        var worktreeRoot = Path.GetFullPath(startupContext.WorktreeRoot);
        var rootWithSeparator = worktreeRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        return fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase);
    }

    private async Task RemoveWorktreeDirectoryAsync(string worktreePath)
    {
        if (!Directory.Exists(worktreePath))
        {
            return;
        }

        NormalizeFileAttributes(worktreePath);
        Exception? lastDeleteException = null;

        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                Directory.Delete(worktreePath, recursive: true);
                return;
            }
            catch (IOException exception)
            {
                lastDeleteException = exception;
                if (attempt < 9)
                {
                    await Task.Delay(1000);
                    NormalizeFileAttributes(worktreePath);
                }
            }
            catch (UnauthorizedAccessException exception)
            {
                lastDeleteException = exception;
                if (attempt < 9)
                {
                    await Task.Delay(1000);
                    NormalizeFileAttributes(worktreePath);
                }
            }
        }

        throw new InvalidOperationException(
            BuildWorktreeInUseMessage(
                worktreePath,
                lastDeleteException?.Message,
                processSupervisor.GetLockingProcesses(worktreePath)));
    }

    private static void NormalizeFileAttributes(string worktreePath)
    {
        if (!Directory.Exists(worktreePath))
        {
            return;
        }

        foreach (var filePath in SafeEnumeratePaths(worktreePath, enumerateDirectories: false))
        {
            try
            {
                var attributes = File.GetAttributes(filePath);
                if ((attributes & FileAttributes.ReadOnly) != 0)
                {
                    File.SetAttributes(filePath, attributes & ~FileAttributes.ReadOnly);
                }
            }
            catch
            {
            }
        }

        foreach (var directoryPath in SafeEnumeratePaths(worktreePath, enumerateDirectories: true))
        {
            try
            {
                var attributes = File.GetAttributes(directoryPath);
                if ((attributes & FileAttributes.ReadOnly) != 0)
                {
                    File.SetAttributes(directoryPath, attributes & ~FileAttributes.ReadOnly);
                }
            }
            catch
            {
            }
        }
    }

    private static IEnumerable<string> SafeEnumeratePaths(string rootPath, bool enumerateDirectories)
    {
        var pending = new Stack<string>();
        pending.Push(rootPath);

        while (pending.Count > 0)
        {
            var currentPath = pending.Pop();

            IEnumerable<string> childDirectories;
            try
            {
                childDirectories = Directory.EnumerateDirectories(currentPath);
            }
            catch
            {
                continue;
            }

            foreach (var childDirectory in childDirectories)
            {
                pending.Push(childDirectory);

                if (enumerateDirectories)
                {
                    yield return childDirectory;
                }
            }

            if (enumerateDirectories)
            {
                continue;
            }

            IEnumerable<string> childFiles;
            try
            {
                childFiles = Directory.EnumerateFiles(currentPath);
            }
            catch
            {
                continue;
            }

            foreach (var childFile in childFiles)
            {
                yield return childFile;
            }
        }
    }

    private static string BuildWorktreeInUseMessage(
        string worktreePath,
        string? detail = null,
        IReadOnlyList<LockingProcessInfo>? lockingProcesses = null)
    {
        var builder = new StringBuilder();
        builder.AppendLine("The worktree folder is still in use and could not be removed:");
        builder.AppendLine(worktreePath);
        builder.AppendLine();

        if (!string.IsNullOrWhiteSpace(detail))
        {
            builder.AppendLine($"Last Windows error: {detail}");
            builder.AppendLine();
        }

        if (lockingProcesses is { Count: > 0 })
        {
            builder.AppendLine("Processes still holding this worktree:");
            foreach (var lockingProcess in lockingProcesses.Take(8))
            {
                builder.AppendLine($"- {lockingProcess.DisplayName} [{lockingProcess.ProcessId}]");
            }

            if (lockingProcesses.Count > 8)
            {
                builder.AppendLine($"- ...and {lockingProcesses.Count - 8} more");
            }

            builder.AppendLine();
        }

        builder.AppendLine("Close any shell, terminal, editor, Explorer window, or app whose current directory is inside this worktree, then retry Remove.");
        builder.Append("Common culprits are PowerShell, Command Prompt, VS Code terminals, Visual Studio, and File Explorer opened under the worktree.");
        return builder.ToString();
    }

    private static void WriteJson<T>(T value)
    {
        Console.Out.Write(
            JsonSerializer.Serialize(
                value,
                new JsonSerializerOptions
                {
                    WriteIndented = true,
                    TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
                }));
    }

    private void RenderInstanceCreated(ManagedInstanceRecord instance)
    {
        var table = new Table().RoundedBorder();
        table.AddColumn("Field");
        table.AddColumn("Value");
        table.AddRow("Instance", instance.Id);
        table.AddRow("Branch", instance.LocalBranch);
        table.AddRow("Worktree", instance.WorktreePath);
        table.AddRow("Database", instance.DatabaseName);
        table.AddRow("Client URL", $"http://localhost:{instance.Ports.ClientPort}");
        table.AddRow("API URL", GetApiUrl(instance));
        AnsiConsole.Write(table);
    }
}

