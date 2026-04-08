namespace UnifiedPlatform.WorktreeManager;

public interface IWorktreeManagerBackend
{
    Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);
    Task RefreshMetadataAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetRemoteBranchesAsync(CancellationToken cancellationToken = default);
    Task<DoctorResult> RunDoctorAsync(CancellationToken cancellationToken = default);
    Task CreateAsync(CreateInstanceRequest request, CancellationToken cancellationToken = default);
    Task AdoptAsync(AdoptWorktreeRequest request, CancellationToken cancellationToken = default);
    Task StartAsync(StartInstanceRequest request, IProgress<string>? progress = null, CancellationToken cancellationToken = default);
    Task StopAsync(StopInstanceRequest request, CancellationToken cancellationToken = default);
    Task StartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default);
    Task StopProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default);
    Task RestartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default);
    Task RemoveAsync(RemoveInstanceRequest request, CancellationToken cancellationToken = default);
    Task FetchPullAsync(FetchPullRequest request, CancellationToken cancellationToken = default);
    Task OpenAsync(OpenInstanceRequest request, CancellationToken cancellationToken = default);
    Task RebuildDatabaseAsync(RebuildDatabaseRequest request, CancellationToken cancellationToken = default);
}

sealed class InProcessWorktreeManagerBackend(WorkflowManager workflowManager) : IWorktreeManagerBackend
{
    public Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
        => workflowManager.GetDashboardSnapshotAsync();

    public Task RefreshMetadataAsync(CancellationToken cancellationToken = default)
        => workflowManager.RefreshAsync(instanceId: null, emitConsole: false);

    public Task<IReadOnlyList<string>> GetRemoteBranchesAsync(CancellationToken cancellationToken = default)
        => workflowManager.GetRemoteBranchesAsync();

    public Task<DoctorResult> RunDoctorAsync(CancellationToken cancellationToken = default)
        => workflowManager.GetDoctorResultAsync();

    public Task CreateAsync(CreateInstanceRequest request, CancellationToken cancellationToken = default)
        => workflowManager.CreateInstanceAsync(
            new CreateSettings
            {
                Branch = request.Branch,
                RemoteBranch = request.RemoteBranch,
                Path = request.Path,
            },
            emitConsole: false);

    public Task AdoptAsync(AdoptWorktreeRequest request, CancellationToken cancellationToken = default)
        => workflowManager.AdoptWorktreeAsync(
            new AdoptSettings
            {
                Path = request.Path,
                RemoteBranch = request.RemoteBranch,
            },
            emitConsole: false);

    public async Task StartAsync(StartInstanceRequest request, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        using var _ = ProgressOutput.BeginScope(progress, writeToConsole: false);
        await workflowManager.StartInstanceAsync(
            new StartSettings
            {
                Instance = request.Selection.InstanceId,
                Branch = request.Selection.Branch,
                WithAngular = request.WithAngular,
                WithWebApi = request.WithWebApi,
                WithAzurite = request.WithAzurite,
                WithWorkers = request.WithWorkers,
                WithService = request.WithService,
                WithIndexer = request.WithIndexer,
            },
            emitConsole: false,
            cancellationToken: cancellationToken);
    }

    public Task StopAsync(StopInstanceRequest request, CancellationToken cancellationToken = default)
        => workflowManager.StopInstanceAsync(
            new StopSettings
            {
                Instance = request.Selection.InstanceId,
                Branch = request.Selection.Branch,
            },
            emitConsole: false);

    public Task StartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        => workflowManager.StartProcessAsync(request, emitConsole: false);

    public Task StopProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        => workflowManager.StopProcessAsync(request, emitConsole: false);

    public Task RestartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
        => workflowManager.RestartProcessAsync(request, emitConsole: false);

    public Task RemoveAsync(RemoveInstanceRequest request, CancellationToken cancellationToken = default)
        => workflowManager.RemoveInstanceAsync(
            new RemoveSettings
            {
                Instance = request.Selection.InstanceId,
                Branch = request.Selection.Branch,
                DropDatabase = request.DropDatabase,
            },
            emitConsole: false);

    public Task FetchPullAsync(FetchPullRequest request, CancellationToken cancellationToken = default)
        => workflowManager.FetchPullAsync(
            new FetchPullSettings
            {
                Instance = request.Selection.InstanceId,
                Branch = request.Selection.Branch,
            },
            emitConsole: false);

    public Task OpenAsync(OpenInstanceRequest request, CancellationToken cancellationToken = default)
        => workflowManager.OpenAsync(
            new OpenSettings
            {
                Instance = request.Selection.InstanceId,
                Branch = request.Selection.Branch,
                Target = WorktreeCommandLine.BuildOpenTarget(request.Target),
            },
            emitConsole: false);

    public Task RebuildDatabaseAsync(RebuildDatabaseRequest request, CancellationToken cancellationToken = default)
        => workflowManager.RebuildDatabaseAsync(
            new RebuildDatabaseSettings
            {
                Instance = request.Selection.InstanceId,
                Branch = request.Selection.Branch,
            },
            emitConsole: false);
}

public static class WorktreeCommandLine
{
    public static IReadOnlyList<string> BuildRefreshArguments()
        => ["refresh"];

    public static IReadOnlyList<string> BuildBranchesArguments()
        => ["branches"];

    public static IReadOnlyList<string> BuildDoctorArguments()
        => ["doctor", "--json"];

    public static IReadOnlyList<string> BuildCreateArguments(CreateInstanceRequest request)
    {
        var arguments = new List<string> { "create", "--remote-branch", request.RemoteBranch };
        if (!string.IsNullOrWhiteSpace(request.Branch))
        {
            arguments.Add("--branch");
            arguments.Add(request.Branch);
        }

        if (!string.IsNullOrWhiteSpace(request.Path))
        {
            arguments.Add("--path");
            arguments.Add(request.Path);
        }

        return arguments;
    }

    public static IReadOnlyList<string> BuildAdoptArguments(AdoptWorktreeRequest request)
    {
        var arguments = new List<string> { "adopt", request.Path };
        if (!string.IsNullOrWhiteSpace(request.RemoteBranch))
        {
            arguments.Add("--remote-branch");
            arguments.Add(request.RemoteBranch);
        }

        return arguments;
    }

    public static IReadOnlyList<string> BuildStartArguments(StartInstanceRequest request)
    {
        var arguments = new List<string> { "start" };
        AddSelection(arguments, request.Selection);
        if (request.WithAngular)
        {
            arguments.Add("--with-angular");
        }

        if (request.WithWebApi)
        {
            arguments.Add("--with-webapi");
        }

        if (request.WithAzurite)
        {
            arguments.Add("--with-azurite");
        }

        if (request.WithWorkers)
        {
            arguments.Add("--with-workers");
        }

        if (request.WithService)
        {
            arguments.Add("--with-service");
        }

        if (request.WithIndexer)
        {
            arguments.Add("--with-indexer");
        }

        return arguments;
    }

    public static IReadOnlyList<string> BuildStopArguments(StopInstanceRequest request)
    {
        var arguments = new List<string> { "stop" };
        AddSelection(arguments, request.Selection);
        return arguments;
    }

    public static IReadOnlyList<string> BuildRemoveArguments(RemoveInstanceRequest request)
    {
        var arguments = new List<string> { "remove" };
        AddSelection(arguments, request.Selection);
        if (request.DropDatabase)
        {
            arguments.Add("--drop-db");
        }

        return arguments;
    }

    public static IReadOnlyList<string> BuildFetchPullArguments(FetchPullRequest request)
    {
        var arguments = new List<string> { "fetch-pull" };
        AddSelection(arguments, request.Selection);
        return arguments;
    }

    public static IReadOnlyList<string> BuildRebuildDatabaseArguments(RebuildDatabaseRequest request)
    {
        var arguments = new List<string> { "rebuild-db" };
        AddSelection(arguments, request.Selection);
        return arguments;
    }

    public static IReadOnlyList<string> BuildOpenArguments(OpenInstanceRequest request)
    {
        var arguments = new List<string> { "open", "--target", BuildOpenTarget(request.Target) };
        AddSelection(arguments, request.Selection);
        return arguments;
    }

    private static void AddSelection(List<string> arguments, InstanceSelection selection)
    {
        if (!string.IsNullOrWhiteSpace(selection.InstanceId))
        {
            arguments.Add("--instance");
            arguments.Add(selection.InstanceId);
        }
        else if (!string.IsNullOrWhiteSpace(selection.Branch))
        {
            arguments.Add("--branch");
            arguments.Add(selection.Branch);
        }
    }

    public static string BuildOpenTarget(OpenTarget target)
        => target switch
        {
            OpenTarget.Browser => "browser",
            OpenTarget.Shell => "shell",
            OpenTarget.Explorer => "explorer",
            OpenTarget.VsCode => "vscode",
            OpenTarget.VisualStudio => "visualstudio",
            _ => throw new InvalidOperationException($"Unknown open target: {target}"),
        };

    public static OpenTarget ParseOpenTarget(string target)
        => target.Trim().ToLowerInvariant() switch
        {
            "browser" => OpenTarget.Browser,
            "shell" => OpenTarget.Shell,
            "explorer" => OpenTarget.Explorer,
            "vscode" => OpenTarget.VsCode,
            "visualstudio" => OpenTarget.VisualStudio,
            _ => throw new InvalidOperationException($"Unknown open target: {target}"),
        };
}
