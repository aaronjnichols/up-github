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
        int RequestTimeoutMinutes,
        int MaxRepairRounds,
        int Attempts,
        bool CleanupWorktrees,
        string? VisionImageRoot,
        int SuiteTaskCount,
        IReadOnlyList<TaskDefinition> Tasks);

    internal sealed class EvalRunReport
    {
        public string RunId { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Endpoint { get; set; } = string.Empty;
        public int Attempts { get; set; }
        public int MaxRepairRounds { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }
        public string RepositoryRevision { get; set; } = string.Empty;
        public int SelectedTaskCount { get; set; }
        public int SuiteTaskCount { get; set; }
        public bool IsFullSuite { get; set; }
        public List<TaskRunResult> TaskResults { get; set; } = new();
        public double TotalScore { get; set; }
        public double TotalPossibleScore { get; set; }
        public int PassedTasks { get; set; }
        public int BinaryTasks { get; set; }
        public int BinaryPasses { get; set; }
        public int PatchTasks { get; set; }
        public int PatchPasses { get; set; }
        public double PatchScore { get; set; }
        public double PatchPossibleScore { get; set; }
        public double AnalysisScore { get; set; }
        public double AnalysisPossibleScore { get; set; }
        public int VisionTasks { get; set; }
        public double VisionScore { get; set; }
        public double VisionPossibleScore { get; set; }
        public double NormalizedOverallScore { get; set; }
        public double TaskPassRate { get; set; }
        public double PatchPassRate { get; set; }
        public double AnalysisNormalizedScore { get; set; }
        public double PatchNormalizedScore { get; set; }
        public double VisionNormalizedScore { get; set; }
        public double AverageTaskScore { get; set; }
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens { get; set; }
        public double AverageTokensPerSecond { get; set; }
        public double PeakTokensPerSecond { get; set; }
        public double ElapsedSeconds { get; set; }
        public double ScorePerSecond { get; set; }
        public double ScorePer1kTokens { get; set; }
        public string Grade { get; set; } = string.Empty;
        public bool HasFailures { get; set; }
    }

    internal sealed class TaskRunResult
    {
        public string TaskId { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string ScoringMode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public double Points { get; set; }
        public double Score { get; set; }
        public bool Passed { get; set; }
        public bool ScoreOnly { get; set; }
        public bool ExecutionSucceeded { get; set; } = true;
        public string ShortDetail { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public int RepairRoundsUsed { get; set; }
        public string WorktreePath { get; set; } = string.Empty;
        public List<ValidatorExecutionResult> ValidatorResults { get; set; } = new();
        public string ModelResponsePath { get; set; } = string.Empty;
        public string? AppliedFilesPath { get; set; }
        public VisionTaskSummary? VisionSummary { get; set; }
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens { get; set; }
        public double TokensPerSecond { get; set; }
        public double CompletionSeconds { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }

        public bool IsKind(string kind)
            => string.Equals(Kind, kind, StringComparison.OrdinalIgnoreCase);

        public string ResolveScoringMode()
            => string.IsNullOrWhiteSpace(ScoringMode)
                ? ScoreOnly
                    ? TaskScoringModes.ContinuousScore
                    : TaskScoringModes.BinaryPassFail
                : ScoringMode;

        public bool UsesContinuousScoring()
            => string.Equals(ResolveScoringMode(), TaskScoringModes.ContinuousScore, StringComparison.OrdinalIgnoreCase);

        public bool UsesBinaryPassFail()
            => string.Equals(ResolveScoringMode(), TaskScoringModes.BinaryPassFail, StringComparison.OrdinalIgnoreCase);
    }

    internal sealed class ValidatorExecutionResult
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
        public bool Passed { get; set; }
        public int ExitCode { get; set; }
        public string LogPath { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }
        public double DurationSeconds { get; set; }
        public string OutputPreview { get; set; } = string.Empty;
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

    internal sealed class LlmCompletionResult
    {
        public string Content { get; set; } = string.Empty;
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens { get; set; }
        public double CompletionSeconds { get; set; }
        public double TokensPerSecond { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset FinishedAt { get; set; }
        public int PromptCharacters { get; set; }
        public int PromptLines { get; set; }
        public int ResponseCharacters { get; set; }
        public int ResponseLines { get; set; }
    }
}
