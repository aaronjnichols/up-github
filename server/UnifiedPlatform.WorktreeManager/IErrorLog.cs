namespace UnifiedPlatform.WorktreeManager;

/// <summary>
/// Provides error logging functionality for the WorktreeManager.
/// </summary>
public interface IErrorLog
{
    /// <summary>
    /// Gets the directory path where logs are stored.
    /// </summary>
    string StateRootPath { get; }

    /// <summary>
    /// Gets the full path to the error log file.
    /// </summary>
    string LogPath { get; }

    /// <summary>
    /// Writes an exception to the error log.
    /// </summary>
    /// <param name="context">Context describing where the error occurred.</param>
    /// <param name="exception">The exception to log.</param>
    /// <param name="workingDirectory">Optional working directory path.</param>
    void Write(string context, Exception exception, string? workingDirectory = null);

    /// <summary>
    /// Registers global exception handlers for the AppDomain and TaskScheduler.
    /// </summary>
    /// <param name="workingDirectory">Optional working directory for error context.</param>
    void RegisterGlobalHandlers(string? workingDirectory = null);
}
