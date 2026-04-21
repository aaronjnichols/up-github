using System.Text.Json.Serialization;

namespace UnifiedPlatform.WorktreeManager;

public enum OpenTarget
{
    Browser,
    Shell,
    Explorer,
    VsCode,
    VisualStudio,
}

public enum ProcessKind
{
    Angular,
    WebApi,
    Azurite,
    DocumentProcessor,
    UnifiedPlatformService,
    ProjectLocatorIndexer,
}

public enum RuntimeStatus
{
    Running,
    Stopped,
    MissingWorktree,
}

public sealed record StartupContextSnapshot(string RepoRoot, string StateRoot);

public sealed record GitWorktreeInfo(string Path, string? Branch);

public sealed record GitStatusSnapshot(
    string Branch,
    string? TrackingBranch,
    int AheadCount,
    int BehindCount,
    int StagedCount,
    int ModifiedCount,
    int UntrackedCount,
    bool IsMissing)
{
    public static GitStatusSnapshot Missing(string branch)
        => new(branch, null, 0, 0, 0, 0, 0, true);
}

public sealed class AppRegistry
{
    private List<ManagedInstanceRecord>? instances = [];

    public int NextCandidateBase { get; set; } = 4300;
    public List<ManagedInstanceRecord> Instances
    {
        get => instances ??= [];
        set => instances = value ?? [];
    }

    public ManagedInstanceRecord? FindById(string id)
        => Instances.FirstOrDefault(instance => instance.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public ManagedInstanceRecord? FindByPath(string worktreePath)
        => Instances.FirstOrDefault(instance => Path.GetFullPath(instance.WorktreePath).Equals(Path.GetFullPath(worktreePath), StringComparison.OrdinalIgnoreCase));

    public ManagedInstanceRecord? FindByBranch(string branch)
        => Instances.FirstOrDefault(instance => instance.LocalBranch.Equals(branch, StringComparison.OrdinalIgnoreCase));

    public AppRegistry Normalize()
    {
        Instances = Instances
            .Where(instance => instance is not null)
            .Select(instance => instance.Normalize())
            .ToList();

        return this;
    }
}

public sealed class ManagedInstanceRecord
{
    private string? id = string.Empty;
    private string? worktreePath = string.Empty;
    private string? localBranch = string.Empty;
    private string? databaseName = string.Empty;
    private string? azuriteDataPath = string.Empty;
    private PortBlock? ports = PortBlock.Create(4300);
    private List<ManagedProcessRecord>? processes = [];

    public string Id
    {
        get => id ?? string.Empty;
        set => id = value ?? string.Empty;
    }

    public string WorktreePath
    {
        get => worktreePath ?? string.Empty;
        set => worktreePath = value ?? string.Empty;
    }

    public string LocalBranch
    {
        get => localBranch ?? string.Empty;
        set => localBranch = value ?? string.Empty;
    }

    public string? RemoteBranch { get; set; }
    public PullRequestSummary? PullRequest { get; set; }

    public string DatabaseName
    {
        get => databaseName ?? string.Empty;
        set => databaseName = value ?? string.Empty;
    }

    public string AzuriteDataPath
    {
        get => azuriteDataPath ?? string.Empty;
        set => azuriteDataPath = value ?? string.Empty;
    }

    public PortBlock Ports
    {
        get => ports ??= PortBlock.Create(4300);
        set => ports = value ?? PortBlock.Create(4300);
    }

    public List<ManagedProcessRecord> Processes
    {
        get => processes ??= [];
        set => processes = value ?? [];
    }

    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public DateTimeOffset? LastHealthCheckUtc { get; set; }

    public ManagedInstanceRecord Normalize()
    {
        Id = Id;
        WorktreePath = WorktreePath;
        LocalBranch = LocalBranch;
        DatabaseName = DatabaseName;
        AzuriteDataPath = AzuriteDataPath;
        Ports = Ports;
        Processes = Processes
            .Where(process => process is not null)
            .Select(process => process.Normalize())
            .DistinctBy(process => (process.Kind, process.ProcessId))
            .ToList();

        return this;
    }
}

public sealed class ManagedProcessRecord
{
    private string? workingDirectory = string.Empty;
    private string? commandLine = string.Empty;
    private string? stdOutLogPath = string.Empty;
    private string? stdErrLogPath = string.Empty;

    public ProcessKind Kind { get; set; }
    public int ProcessId { get; set; }

    public string WorkingDirectory
    {
        get => workingDirectory ?? string.Empty;
        set => workingDirectory = value ?? string.Empty;
    }

    public string CommandLine
    {
        get => commandLine ?? string.Empty;
        set => commandLine = value ?? string.Empty;
    }

    public string StdOutLogPath
    {
        get => stdOutLogPath ?? string.Empty;
        set => stdOutLogPath = value ?? string.Empty;
    }

    public string StdErrLogPath
    {
        get => stdErrLogPath ?? string.Empty;
        set => stdErrLogPath = value ?? string.Empty;
    }

    public DateTimeOffset StartedAtUtc { get; set; }

    public ManagedProcessRecord Normalize()
    {
        WorkingDirectory = WorkingDirectory;
        CommandLine = CommandLine;
        StdOutLogPath = StdOutLogPath;
        StdErrLogPath = StdErrLogPath;
        return this;
    }
}

public sealed class PullRequestSummary
{
    public int PullRequestId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string TargetBranch { get; set; } = string.Empty;
    public string ReviewersSummary { get; set; } = string.Empty;
}

public sealed class PortBlock
{
    public int BasePort { get; set; }
    public int ClientPort { get; set; }
    public int WebApiHttpPort { get; set; }
    public int WebApiHttpsPort { get; set; }
    public int AzuriteBlobPort { get; set; }
    public int AzuriteQueuePort { get; set; }
    public int AzuriteTablePort { get; set; }
    public int SparePort1 { get; set; }
    public int SparePort2 { get; set; }

    public static PortBlock Create(int basePort)
        => new()
        {
            BasePort = basePort,
            ClientPort = basePort,
            WebApiHttpPort = basePort + 1,
            WebApiHttpsPort = basePort + 2,
            AzuriteBlobPort = basePort + 3,
            AzuriteQueuePort = basePort + 4,
            AzuriteTablePort = basePort + 5,
            SparePort1 = basePort + 6,
            SparePort2 = basePort + 7,
        };

    public IEnumerable<int> AllPorts()
    {
        yield return ClientPort;
        yield return WebApiHttpPort;
        yield return WebApiHttpsPort;
        yield return AzuriteBlobPort;
        yield return AzuriteQueuePort;
        yield return AzuriteTablePort;
        yield return SparePort1;
        yield return SparePort2;
    }
}

public sealed record InstanceSnapshot(ManagedInstanceRecord Record, GitStatusSnapshot GitStatus, RuntimeStatus RuntimeStatus);

public sealed record DashboardSnapshot(
    StartupContextSnapshot StartupContext,
    IReadOnlyList<InstanceSnapshot> ManagedInstances,
    IReadOnlyList<GitWorktreeInfo> UnmanagedWorktrees,
    DateTimeOffset GeneratedAtUtc)
{
    public static DashboardSnapshot Empty { get; } = new(new StartupContextSnapshot(string.Empty, string.Empty), [], [], DateTimeOffset.MinValue);
}

public sealed record DoctorCheck(string Name, bool IsSuccess, string Detail);

public sealed record DoctorResult(IReadOnlyList<DoctorCheck> Checks)
{
    [JsonIgnore]
    public bool HasFailures => Checks.Any(x => !x.IsSuccess);
}

public sealed record InstanceSelection(string? InstanceId = null, string? Branch = null)
{
    public static InstanceSelection ForInstance(string instanceId)
        => new(instanceId, null);
}

public sealed record CreateInstanceRequest(string RemoteBranch, string? Branch = null, string? Path = null);

public sealed record AdoptWorktreeRequest(string Path, string? RemoteBranch = null);

public sealed record StartInstanceRequest(
    InstanceSelection Selection,
    bool WithAngular = false,
    bool WithWebApi = false,
    bool WithAzurite = false,
    bool WithWorkers = false,
    bool WithService = false,
    bool WithIndexer = false);

public sealed record StopInstanceRequest(InstanceSelection Selection);

public sealed record RemoveInstanceRequest(InstanceSelection Selection, bool DropDatabase = false);

public sealed record RebuildDatabaseRequest(InstanceSelection Selection);

public sealed record FetchPullRequest(InstanceSelection Selection);

public sealed record OpenInstanceRequest(InstanceSelection Selection, OpenTarget Target);

public sealed record ProcessSelectionRequest(InstanceSelection Selection, ProcessKind ProcessKind);

public static class WorktreeProcessCatalog
{
    public static IReadOnlyList<ProcessKind> DisplayOrder { get; } =
    [
        ProcessKind.Azurite,
        ProcessKind.WebApi,
        ProcessKind.Angular,
        ProcessKind.DocumentProcessor,
        ProcessKind.UnifiedPlatformService,
        ProcessKind.ProjectLocatorIndexer,
    ];

    public static int GetIndex(ProcessKind kind)
        => DisplayOrder
            .Select((value, index) => new { value, index })
            .FirstOrDefault(entry => entry.value == kind)
            ?.index ?? -1;
}

public sealed class WorktreeDashboardState
{
    public DashboardSnapshot Snapshot { get; private set; } = DashboardSnapshot.Empty;
    public string? SelectedInstanceId { get; private set; }
    public ProcessKind? SelectedProcessKind { get; private set; }
    public bool IsBusy { get; private set; }
    public string StatusMessage { get; private set; } = "Ready";
    public string? BusyMessage { get; private set; }
    public DateTimeOffset? LastRefreshAtUtc { get; private set; }

    public InstanceSnapshot? SelectedInstance
        => Snapshot.ManagedInstances.FirstOrDefault(x => x.Record.Id.Equals(SelectedInstanceId, StringComparison.OrdinalIgnoreCase));

    public ManagedProcessRecord? SelectedProcess
        => SelectedInstance?.Record.Processes.FirstOrDefault(x => x.Kind == SelectedProcessKind);

    public void ApplySnapshot(DashboardSnapshot snapshot)
    {
        var previousInstanceId = SelectedInstanceId;
        var previousProcessKind = SelectedProcessKind;

        Snapshot = snapshot;
        LastRefreshAtUtc = snapshot.GeneratedAtUtc;

        var selectedInstance = snapshot.ManagedInstances.FirstOrDefault(x => x.Record.Id.Equals(previousInstanceId, StringComparison.OrdinalIgnoreCase))
            ?? snapshot.ManagedInstances.FirstOrDefault();

        SelectedInstanceId = selectedInstance?.Record.Id;

        if (selectedInstance is null)
        {
            SelectedProcessKind = null;
            return;
        }

        SelectedProcessKind = ResolveSelectedProcessKind(previousProcessKind);
    }

    public void SelectInstanceByIndex(int index)
    {
        if (index < 0 || index >= Snapshot.ManagedInstances.Count)
        {
            return;
        }

        var selected = Snapshot.ManagedInstances[index];
        SelectedInstanceId = selected.Record.Id;
        SelectedProcessKind = ResolveSelectedProcessKind(previousKind: null);
    }

    public void SelectProcessByIndex(int index)
    {
        if (SelectedInstance is null || index < 0 || index >= WorktreeProcessCatalog.DisplayOrder.Count)
        {
            return;
        }

        SelectedProcessKind = WorktreeProcessCatalog.DisplayOrder[index];
    }

    public void SelectNextProcess()
    {
        if (SelectedInstance is null || WorktreeProcessCatalog.DisplayOrder.Count == 0)
        {
            return;
        }

        var currentIndex = SelectedProcessKind is null
            ? -1
            : WorktreeProcessCatalog.GetIndex(SelectedProcessKind.Value);

        var nextIndex = currentIndex < 0
            ? 0
            : (currentIndex + 1) % WorktreeProcessCatalog.DisplayOrder.Count;

        SelectedProcessKind = WorktreeProcessCatalog.DisplayOrder[nextIndex];
    }

    public int GetSelectedInstanceIndex()
        => Snapshot.ManagedInstances
            .Select((value, index) => new { value, index })
            .FirstOrDefault(x => x.value.Record.Id.Equals(SelectedInstanceId, StringComparison.OrdinalIgnoreCase))
            ?.index ?? -1;

    public int GetSelectedProcessIndex()
    {
        if (SelectedInstance is null || SelectedProcessKind is null)
        {
            return -1;
        }

        return WorktreeProcessCatalog.GetIndex(SelectedProcessKind.Value);
    }

    public void BeginBusy(string message)
    {
        IsBusy = true;
        BusyMessage = message;
    }

    public void UpdateBusy(string message)
    {
        IsBusy = true;
        BusyMessage = message;
    }

    public void EndBusy(string statusMessage)
    {
        IsBusy = false;
        BusyMessage = null;
        StatusMessage = statusMessage;
    }

    public void SetStatus(string statusMessage)
        => StatusMessage = statusMessage;

    public void SetError(string statusMessage)
    {
        IsBusy = false;
        BusyMessage = null;
        StatusMessage = statusMessage;
    }

    private static ProcessKind? ResolveSelectedProcessKind(ProcessKind? previousKind)
        => previousKind is not null && WorktreeProcessCatalog.DisplayOrder.Contains(previousKind.Value)
            ? previousKind
            : WorktreeProcessCatalog.DisplayOrder.FirstOrDefault();
}
