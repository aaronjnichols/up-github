namespace UnifiedPlatform.WorktreeManager;

sealed class TuiLauncher(StartupContext startupContext, IWorktreeManagerBackend backend, IErrorLog errorLog)
{
    public const string InteractiveTerminalRequiredMessage =
        "The Worktree Manager TUI requires an interactive terminal. " +
        "Run `dotnet run` from a normal PowerShell or Windows Terminal session, " +
        "or use a non-interactive command such as `dotnet run -- doctor --json`.";

    public async Task<int> LaunchAsync(CancellationToken cancellationToken)
    {
        if (WindowsConsoleBootstrap.RequiresInteractiveTerminal())
        {
            throw new InvalidOperationException(InteractiveTerminalRequiredMessage);
        }

        using var sessionLock = SessionLock.AcquireOrThrow(startupContext.StateRoot, startupContext.SessionName);
        var controller = new WorktreeManagerController(backend);
        var app = new WorktreeManagerTuiApp(controller, errorLog);
        return await app.RunAsync(cancellationToken);
    }
}
