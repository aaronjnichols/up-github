namespace UnifiedPlatform.WorktreeManager;

public sealed class WorktreeManagerController
{
    private sealed class DelegatingProgress(Action<string> handler) : IProgress<string>
    {
        public void Report(string value)
            => handler(value);
    }

    private readonly IWorktreeManagerBackend backend;

    public WorktreeManagerController(IWorktreeManagerBackend backend)
    {
        this.backend = backend;
    }

    public WorktreeDashboardState State { get; } = new();

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
        => State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));

    public async Task RefreshAsync(bool includeMetadataRefresh = false, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            includeMetadataRefresh ? "Refreshing dashboard..." : "Refreshing status...",
            async () =>
            {
                if (includeMetadataRefresh)
                {
                    await backend.RefreshMetadataAsync(cancellationToken);
                }

                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            includeMetadataRefresh ? "Dashboard refreshed." : "Status refreshed.");
    }

    public async Task RefreshSnapshotAsync(CancellationToken cancellationToken = default)
        => State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));

    public Task<IReadOnlyList<string>> GetRemoteBranchesAsync(CancellationToken cancellationToken = default)
        => backend.GetRemoteBranchesAsync(cancellationToken);

    public async Task<DoctorResult> RunDoctorAsync(CancellationToken cancellationToken = default)
    {
        DoctorResult? result = null;
        await RunBusyAsync(
            "Running doctor...",
            async () => result = await backend.RunDoctorAsync(cancellationToken),
            "Doctor completed.");
        return result ?? new DoctorResult([]);
    }

    public async Task CreateAsync(CreateInstanceRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Creating worktree...",
            async () =>
            {
                await backend.CreateAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            $"Created {request.Branch ?? request.RemoteBranch}.");
    }

    public async Task AdoptAsync(AdoptWorktreeRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Adopting worktree...",
            async () =>
            {
                await backend.AdoptAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            "Worktree adopted.");
    }

    public async Task StartAsync(StartInstanceRequest request, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Starting instance...",
            async () =>
            {
                var progressBridge = progress is null
                    ? null
                    : new DelegatingProgress(message =>
                    {
                        State.UpdateBusy(message);
                        progress.Report(message);
                    });
                await backend.StartAsync(request, progressBridge, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            "Instance started.");
    }

    public async Task StopAsync(StopInstanceRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Stopping instance...",
            async () =>
            {
                await backend.StopAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            "Instance stopped.");
    }

    public async Task StartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            $"Starting {request.ProcessKind}...",
            async () =>
            {
                await backend.StartProcessAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            $"Started {request.ProcessKind}.");
    }

    public async Task StopProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            $"Stopping {request.ProcessKind}...",
            async () =>
            {
                await backend.StopProcessAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            $"Stopped {request.ProcessKind}.");
    }

    public async Task RestartProcessAsync(ProcessSelectionRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            $"Restarting {request.ProcessKind}...",
            async () =>
            {
                await backend.RestartProcessAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            $"Restarted {request.ProcessKind}.");
    }

    public async Task RemoveAsync(RemoveInstanceRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Removing instance...",
            async () =>
            {
                await backend.RemoveAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            "Instance removed.");
    }

    public async Task FetchPullAsync(FetchPullRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Fetching and pulling...",
            async () =>
            {
                await backend.FetchPullAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            "Branch updated.");
    }

    public async Task RebuildDatabaseAsync(RebuildDatabaseRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Rebuilding database...",
            async () =>
            {
                await backend.RebuildDatabaseAsync(request, cancellationToken);
                State.ApplySnapshot(await backend.GetSnapshotAsync(cancellationToken));
            },
            "Database rebuilt.");
    }

    public async Task OpenAsync(OpenInstanceRequest request, CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(
            "Opening tool...",
            () => backend.OpenAsync(request, cancellationToken),
            $"Opened {request.Target}.");
    }

    public void SelectInstanceByIndex(int index)
        => State.SelectInstanceByIndex(index);

    public void SelectProcessByIndex(int index)
        => State.SelectProcessByIndex(index);

    public void SelectNextProcess()
        => State.SelectNextProcess();

    public InstanceSelection GetSelectedInstanceSelection()
    {
        var instance = State.SelectedInstance?.Record
            ?? throw new InvalidOperationException("No instance is selected.");

        return InstanceSelection.ForInstance(instance.Id);
    }

    public ProcessSelectionRequest GetSelectedProcessSelection()
    {
        var processKind = State.SelectedProcessKind
            ?? throw new InvalidOperationException("No process is selected.");

        return new ProcessSelectionRequest(GetSelectedInstanceSelection(), processKind);
    }

    private async Task RunBusyAsync(string busyMessage, Func<Task> action, string successMessage)
    {
        State.BeginBusy(busyMessage);

        try
        {
            await action();
            State.EndBusy(successMessage);
        }
        catch (OperationCanceledException) when (State.IsBusy)
        {
            State.EndBusy(BuildCancellationMessage(busyMessage));
            throw;
        }
        catch (Exception ex)
        {
            State.SetError(ex.Message);
            throw;
        }
    }

    private static string BuildCancellationMessage(string busyMessage)
        => busyMessage.StartsWith("Starting", StringComparison.OrdinalIgnoreCase)
            ? "Start canceled."
            : busyMessage.StartsWith("Stopping", StringComparison.OrdinalIgnoreCase)
                ? "Stop canceled."
                : busyMessage.StartsWith("Refreshing", StringComparison.OrdinalIgnoreCase)
                    ? "Refresh canceled."
                    : "Operation canceled.";
}
