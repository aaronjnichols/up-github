using System;
using System.Collections.Generic;
using System.Linq;

namespace UnifiedPlatform.LlmEval.Models
{
    internal sealed class CleanupSummary
    {
        public int RemovedWorktrees { get; set; }
        public int RemovedRunDirectories { get; set; }
        public int FailedRemovals { get; set; }
        public string RunRoot { get; set; } = string.Empty;
        public List<string> Failures { get; set; } = new();
    }

    internal sealed class TaskProgressSnapshot
    {
        public string TaskId { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public int Attempt { get; set; }
        public int RepairRound { get; set; }
        public string Stage { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.Now;
    }

    internal sealed class RunRuntimeState
    {
        public string RunId { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Endpoint { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset LastUpdatedAt { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int PassedTasks { get; set; }
        public int FailedTasks { get; set; }
        public int PendingTasks { get; set; }
        public int ActiveTasks { get; set; }
        public string RunStatus { get; set; } = "idle";
        public string RunDetail { get; set; } = "not started";
        public int TotalPromptTokens { get; set; }
        public int TotalCompletionTokens { get; set; }
        public int TotalTokens { get; set; }
        public int RequestCount { get; set; }
        public double AverageTokensPerSecond { get; set; }
        public double PeakTokensPerSecond { get; set; }
        public double AverageRequestLatencySeconds { get; set; }
        public double EstimatedSecondsRemaining { get; set; }
        public List<TaskRuntimeState> Tasks { get; set; } = new();
        public List<RunEvent> Events { get; set; } = new();

        public IEnumerable<TaskRuntimeState> PendingQueue
            => Tasks.Where(task => task.Status is TaskRunStatus.Pending or TaskRunStatus.Queued)
                .OrderBy(task => task.QueueIndex);

        public IEnumerable<TaskRuntimeState> CompletedQueue
            => Tasks.Where(task => task.Status is TaskRunStatus.Passed or TaskRunStatus.Failed or TaskRunStatus.Cancelled)
                .OrderBy(task => task.CompletedAt ?? task.LastUpdatedAt);

        public IEnumerable<TaskRuntimeState> ActiveQueue
            => Tasks.Where(task => task.Status is TaskRunStatus.Preparing or TaskRunStatus.Prompting or TaskRunStatus.Validating or TaskRunStatus.Repairing or TaskRunStatus.Cleaning)
                .OrderBy(task => task.QueueIndex);

        public TaskRuntimeState? CurrentTask
            => ActiveQueue.FirstOrDefault() ?? PendingQueue.FirstOrDefault();
    }

    internal sealed class TaskRuntimeState
    {
        public string TaskId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public double Points { get; set; }
        public int QueueIndex { get; set; }
        public TaskRunStatus Status { get; set; } = TaskRunStatus.Pending;
        public string Stage { get; set; } = "pending";
        public string Detail { get; set; } = string.Empty;
        public int Attempt { get; set; }
        public int RepairRound { get; set; }
        public DateTimeOffset? StartedAt { get; set; }
        public DateTimeOffset LastUpdatedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public double? Score { get; set; }
        public bool? Passed { get; set; }
        public string PromptPreview { get; set; } = string.Empty;
        public string ResponsePreview { get; set; } = string.Empty;
        public string ValidatorPreview { get; set; } = string.Empty;
        public RequestTelemetry? LastRequest { get; set; }
        public ValidatorTelemetry? LastValidator { get; set; }
        public string? PromptArtifactPath { get; set; }
        public string? ResponseArtifactPath { get; set; }
        public string? ValidatorArtifactPath { get; set; }
    }

    internal enum TaskRunStatus
    {
        Pending,
        Queued,
        Preparing,
        Prompting,
        Validating,
        Repairing,
        Cleaning,
        Passed,
        Failed,
        Cancelled
    }

    internal enum RunEventType
    {
        RunStarted,
        RunCompleted,
        RunFailed,
        RunCancelled,
        TaskQueued,
        TaskStatusChanged,
        ModelRequestStarted,
        ModelRequestCompleted,
        ModelResponseRejected,
        ValidatorStarted,
        ValidatorCompleted
    }

    internal sealed class RunEvent
    {
        public RunEventType EventType { get; set; }
        public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
        public string RunId { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public string? TaskId { get; set; }
        public string? TaskTitle { get; set; }
        public string? Kind { get; set; }
        public string? Category { get; set; }
        public double? Points { get; set; }
        public int QueueIndex { get; set; }
        public int TotalTasks { get; set; }
        public int Attempt { get; set; }
        public int RepairRound { get; set; }
        public string Stage { get; set; } = string.Empty;
        public TaskRunStatus? Status { get; set; }
        public string PromptPreview { get; set; } = string.Empty;
        public string? PromptArtifactPath { get; set; }
        public string ResponsePreview { get; set; } = string.Empty;
        public string ValidatorPreview { get; set; } = string.Empty;
        public double? Score { get; set; }
        public bool? Passed { get; set; }
        public string? ArtifactPath { get; set; }
        public RequestTelemetry? Request { get; set; }
        public ValidatorTelemetry? Validator { get; set; }
        public List<TaskListItem> TaskCatalog { get; set; } = new();
    }

    internal sealed class TaskListItem
    {
        public string TaskId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public double Points { get; set; }
        public int QueueIndex { get; set; }
    }

    internal sealed class RequestTelemetry
    {
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }
        public double LatencySeconds { get; set; }
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens { get; set; }
        public double TokensPerSecond { get; set; }
        public int PromptCharacters { get; set; }
        public int PromptLines { get; set; }
        public int ResponseCharacters { get; set; }
        public int ResponseLines { get; set; }
    }

    internal sealed class ValidatorTelemetry
    {
        public string DisplayName { get; set; } = string.Empty;
        public string Family { get; set; } = string.Empty;
        public string Command { get; set; } = string.Empty;
        public string WorkingDirectory { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; }
        public string Phase { get; set; } = string.Empty;
        public string Subcommand { get; set; } = string.Empty;
        public DateTimeOffset LastOutputAt { get; set; }
        public double SilentSeconds { get; set; }
        public string ExpectedPhases { get; set; } = string.Empty;
        public bool IsRunning { get; set; }
        public bool Passed { get; set; }
        public int ExitCode { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }
        public double DurationSeconds { get; set; }
        public string LogPath { get; set; } = string.Empty;
        public string ProgressDetail { get; set; } = string.Empty;
        public string OutputPreview { get; set; } = string.Empty;
    }

    internal sealed class RuntimeSummary
    {
        public string RunId { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Endpoint { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }
        public string RunStatus { get; set; } = string.Empty;
        public int TotalTasks { get; set; }
        public int PassedTasks { get; set; }
        public int FailedTasks { get; set; }
        public int RequestCount { get; set; }
        public double AverageRequestLatencySeconds { get; set; }
        public double AverageTokensPerSecond { get; set; }
        public double PeakTokensPerSecond { get; set; }
        public int TotalPromptTokens { get; set; }
        public int TotalCompletionTokens { get; set; }
        public int TotalTokens { get; set; }
        public IReadOnlyList<TaskRuntimeSummary> Tasks { get; set; } = Array.Empty<TaskRuntimeSummary>();
    }

    internal sealed class TaskRuntimeSummary
    {
        public string TaskId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public TaskRunStatus Status { get; set; }
        public int Attempt { get; set; }
        public int RepairRound { get; set; }
        public double? Score { get; set; }
        public bool? Passed { get; set; }
        public double ElapsedSeconds { get; set; }
        public double? TokensPerSecond { get; set; }
        public string Detail { get; set; } = string.Empty;
    }

    internal enum RunScreenView
    {
        Overview,
        Queue,
        ModelIo,
        Validators,
        TaskDetail
    }

    internal enum RunPanelFocus
    {
        Queue,
        Prompt,
        Response,
        Validator,
        Timeline
    }

    internal enum HomeAction
    {
        StartRun,
        EditDefaults,
        ViewTasks,
        Leaderboard,
        CleanupRuns,
        Help,
        Exit
    }

    internal enum CleanupAction
    {
        CleanupWorktrees,
        DeleteRun,
        Back
    }

    internal enum LeaderboardAction
    {
        Refresh,
        EditFilter,
        ClearFilter,
        ChangeSort,
        Back
    }

    internal enum LeaderboardSort
    {
        OverallScore,
        PatchScore,
        AnalysisScore,
        VisionScore,
        AverageTokensPerSecond,
        ScorePerSecond,
        ScorePer1kTokens,
        Newest
    }

    internal sealed class SavedRunSummary
    {
        public string RunId { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public bool HasWorktrees { get; set; }
        public bool HasReport { get; set; }
        public bool IsFullSuite { get; set; }
        public int SelectedTaskCount { get; set; }
        public int SuiteTaskCount { get; set; }
        public DateTimeOffset LastWriteTime { get; set; }
        public double? OverallScore { get; set; }
        public double? PatchScore { get; set; }
        public double? AnalysisScore { get; set; }
        public double? VisionScore { get; set; }
        public double? AverageTokensPerSecond { get; set; }
        public double? ScorePerSecond { get; set; }
        public double? ScorePer1kTokens { get; set; }
        public double? TotalTokens { get; set; }
        public double? ElapsedSeconds { get; set; }
        public string Grade { get; set; } = string.Empty;
    }

    internal sealed class RunComparisonSummary
    {
        public int Rank { get; set; }
        public int TotalRuns { get; set; }
        public SavedRunSummary? BestPreviousRun { get; set; }
        public SavedRunSummary? BestPreviousSameModelRun { get; set; }
        public double? DeltaFromBestPrevious { get; set; }
        public double? DeltaFromBestPreviousSameModel { get; set; }
    }

    internal sealed class LeaderboardView
    {
        public LeaderboardSort Sort { get; set; }
        public IReadOnlyList<string> ModelFilters { get; set; } = Array.Empty<string>();
        public IReadOnlyList<SavedRunSummary> Runs { get; set; } = Array.Empty<SavedRunSummary>();
        public IReadOnlyList<ModelAggregateSummary> Models { get; set; } = Array.Empty<ModelAggregateSummary>();
    }

    internal sealed class ModelAggregateSummary
    {
        public string Model { get; set; } = string.Empty;
        public int RunCount { get; set; }
        public int VisionRunCount { get; set; }
        public double BestOverallScore { get; set; }
        public double AverageOverallScore { get; set; }
        public double AveragePatchScore { get; set; }
        public double AverageAnalysisScore { get; set; }
        public double AverageVisionScore { get; set; }
        public double AverageTokensPerSecond { get; set; }
        public double AverageScorePerSecond { get; set; }
        public double AverageScorePer1kTokens { get; set; }
        public string BestGrade { get; set; } = string.Empty;
        public DateTimeOffset LastRunAt { get; set; }
    }
}
