using System;
using System.Collections.Generic;

namespace UnifiedPlatform.LlmEval.Models
{
    internal sealed record EvalRunRequest(
        string RepoRoot,
        string ProjectRoot,
        string RunDirectory,
        string Model,
        double Temperature,
        int MaxTokens,
        int MaxRepairRounds,
        int Attempts,
        bool CleanupWorktrees,
        IReadOnlyList<TaskDefinition> Tasks);

    internal sealed class EvalRunReport
    {
        public string RunId { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Endpoint { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }
        public string RepositoryRevision { get; set; } = string.Empty;
        public List<TaskRunResult> TaskResults { get; set; } = new();
        public double TotalScore { get; set; }
        public double TotalPossibleScore { get; set; }
        public int PassedTasks { get; set; }
        public int PatchTasks { get; set; }
        public int PatchPasses { get; set; }
        public double AnalysisScore { get; set; }
        public double AnalysisPossibleScore { get; set; }
        public bool HasFailures { get; set; }
    }

    internal sealed class TaskRunResult
    {
        public string TaskId { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public double Points { get; set; }
        public double Score { get; set; }
        public bool Passed { get; set; }
        public string ShortDetail { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public string WorktreePath { get; set; } = string.Empty;
        public List<ValidatorExecutionResult> ValidatorResults { get; set; } = new();
        public string ModelResponsePath { get; set; } = string.Empty;
        public string? AppliedFilesPath { get; set; }
    }

    internal sealed class ValidatorExecutionResult
    {
        public string Command { get; set; } = string.Empty;
        public bool Passed { get; set; }
        public int ExitCode { get; set; }
        public string LogPath { get; set; } = string.Empty;
    }

    internal sealed class ModelEditResponse
    {
        public string Summary { get; set; } = string.Empty;
        public List<FileEdit> Files { get; set; } = new();
    }

    internal sealed class FileEdit
    {
        public string Path { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }
}
