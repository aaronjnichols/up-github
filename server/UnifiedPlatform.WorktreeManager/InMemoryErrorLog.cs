using System.Collections.Concurrent;

namespace UnifiedPlatform.WorktreeManager;

/// <summary>
/// In-memory error log implementation for unit testing.
/// Stores all logged entries in memory for verification without file I/O.
/// </summary>
public sealed class InMemoryErrorLog : IErrorLog, IDisposable
{
    private readonly ConcurrentBag<LogEntry> _entries = [];
    private readonly string _stateRootPath;
    private readonly string _logPath;
    private bool _handlersRegistered = false;

    public InMemoryErrorLog(string? tempPath = null)
    {
        _stateRootPath = tempPath ?? Path.Combine(Path.GetTempPath(), $"errorlog-test-{Guid.NewGuid():N}");
        _logPath = Path.Combine(_stateRootPath, "error.log");
    }

    public string StateRootPath => _stateRootPath;
    public string LogPath => _logPath;

    /// <summary>
    /// Gets all logged entries for verification in tests.
    /// </summary>
    public IReadOnlyList<LogEntry> Entries => _entries.ToList();

    public void Write(string context, Exception exception, string? workingDirectory = null)
    {
        _entries.Add(new LogEntry(
            DateTimeOffset.Now,
            context,
            exception,
            workingDirectory ?? "(unknown)"));
    }

    public void RegisterGlobalHandlers(string? workingDirectory = null)
    {
        if (_handlersRegistered)
        {
            return;
        }

        // For tests, we don't register actual global handlers
        // to avoid interfering with the test runner's exception handling
        _handlersRegistered = true;
    }

    /// <summary>
    /// Clears all logged entries. Useful for test isolation.
    /// </summary>
    public void Clear() => _entries.Clear();

    public void Dispose()
    {
        // Nothing to dispose for in-memory implementation
        _handlersRegistered = false;
    }

    /// <summary>
    /// Represents a single logged error entry.
    /// </summary>
    public sealed record LogEntry(
        DateTimeOffset Timestamp,
        string Context,
        Exception Exception,
        string WorkingDirectory);
}
