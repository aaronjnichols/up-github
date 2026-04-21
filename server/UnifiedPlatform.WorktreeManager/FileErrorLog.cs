namespace UnifiedPlatform.WorktreeManager;

/// <summary>
/// File-based error log implementation for production use.
/// Writes errors to %LocalAppData%/Atwell/UnifiedPlatform/WorktreeManager/error.log
/// </summary>
public sealed class FileErrorLog : IErrorLog, IDisposable
{
    private readonly string _stateRootPath;
    private readonly string _logPath;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private bool _handlersRegistered = false;
    private string? _registeredWorkingDirectory;

    public FileErrorLog()
    {
        _stateRootPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Atwell",
            "UnifiedPlatform",
            "WorktreeManager");
        _logPath = Path.Combine(_stateRootPath, "error.log");
    }

    public string StateRootPath => _stateRootPath;
    public string LogPath => _logPath;

    public void Write(string context, Exception exception, string? workingDirectory = null)
    {
        try
        {
            Directory.CreateDirectory(_stateRootPath);

            // Use lock to prevent concurrent file access
            _writeLock.Wait();
            try
            {
                File.AppendAllText(_logPath, BuildEntry(context, exception, workingDirectory));
            }
            finally
            {
                _writeLock.Release();
            }
        }
        catch
        {
            // Error logging should never throw
        }
    }

    public void RegisterGlobalHandlers(string? workingDirectory = null)
    {
        if (_handlersRegistered)
        {
            return;
        }

        _registeredWorkingDirectory = workingDirectory;

        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        _handlersRegistered = true;
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs args)
    {
        if (args.ExceptionObject is Exception exception)
        {
            Write("Unhandled exception", exception, _registeredWorkingDirectory);
            return;
        }

        Write(
            "Unhandled exception",
            new InvalidOperationException($"Non-exception object thrown: {args.ExceptionObject}"),
            _registeredWorkingDirectory);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs args)
    {
        Write("Unobserved task exception", args.Exception, _registeredWorkingDirectory);
        args.SetObserved();
    }

    private static string BuildEntry(string context, Exception exception, string? workingDirectory)
        => $"""
[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] {context}
Working directory: {workingDirectory ?? "(unknown)"}
{exception}

""";

    public void Dispose()
    {
        if (_handlersRegistered)
        {
            AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
            _handlersRegistered = false;
        }

        _writeLock.Dispose();
    }
}
