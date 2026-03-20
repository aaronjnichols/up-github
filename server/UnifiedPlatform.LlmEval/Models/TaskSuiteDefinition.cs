using System.Collections.Generic;

namespace UnifiedPlatform.LlmEval.Models
{
    internal sealed class TaskSuiteDefinition
    {
        public string Version { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<TaskDefinition> Tasks { get; set; } = new();
    }

    internal sealed class TaskDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public bool IncludeInDefaultRun { get; set; } = true;
        public string ScoringMode { get; set; } = string.Empty;
        public string ExecutionMode { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public double Points { get; set; }
        public string Prompt { get; set; } = string.Empty;
        public List<string> ContextFiles { get; set; } = new();
        public List<string> RequiredTerms { get; set; } = new();
        public List<string> PreferredTerms { get; set; } = new();
        public string? BenchmarkPath { get; set; }
        public string? DatasetPath { get; set; }
        public string? SeedDirectory { get; set; }
        public string? CanonicalDirectory { get; set; }
        public string? WorkspaceDirectory { get; set; }
        public double? Temperature { get; set; }
        public int? MaxTokens { get; set; }
        public int? RequestTimeoutMinutes { get; set; }
        public List<string> EditableFiles { get; set; } = new();
        public List<PatchFileAssertionDefinition> FileAssertions { get; set; } = new();
        public List<ValidatorCommandDefinition> ValidatorCommands { get; set; } = new();

        public bool IsKind(string kind)
            => string.Equals(Kind, kind, System.StringComparison.OrdinalIgnoreCase);

        public bool IsIncludedInDefaultRun()
            => IncludeInDefaultRun;

        public string ResolveScoringMode()
            => string.IsNullOrWhiteSpace(ScoringMode)
                ? IsKind(TaskKinds.VisionExtraction)
                    ? TaskScoringModes.ContinuousScore
                    : TaskScoringModes.BinaryPassFail
                : ScoringMode;

        public string ResolveExecutionMode()
            => string.IsNullOrWhiteSpace(ExecutionMode)
                ? IsKind(TaskKinds.VisionExtraction)
                    ? TaskExecutionModes.Direct
                    : TaskExecutionModes.GitWorktree
                : ExecutionMode;

        public bool UsesContinuousScoring()
            => string.Equals(ResolveScoringMode(), TaskScoringModes.ContinuousScore, System.StringComparison.OrdinalIgnoreCase);

        public bool UsesBinaryPassFail()
            => string.Equals(ResolveScoringMode(), TaskScoringModes.BinaryPassFail, System.StringComparison.OrdinalIgnoreCase);

        public bool UsesGitWorktree()
            => string.Equals(ResolveExecutionMode(), TaskExecutionModes.GitWorktree, System.StringComparison.OrdinalIgnoreCase);
    }

    internal static class TaskKinds
    {
        public const string Analysis = "analysis";
        public const string Patch = "patch";
        public const string VisionExtraction = "vision-extraction";
    }

    internal static class TaskScoringModes
    {
        public const string BinaryPassFail = "binary-pass-fail";
        public const string ContinuousScore = "continuous-score";
    }

    internal static class TaskExecutionModes
    {
        public const string GitWorktree = "git-worktree";
        public const string Direct = "direct";
    }

    internal sealed class PatchFileAssertionDefinition
    {
        public string Path { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> MustContain { get; set; } = new();
        public List<string> MustNotContain { get; set; } = new();
    }

    internal sealed class ValidatorCommandDefinition
    {
        public string DisplayName { get; set; } = string.Empty;
        public string Family { get; set; } = string.Empty;
        public List<string> ExpectedPhases { get; set; } = new();
        public string WorkingDirectory { get; set; } = string.Empty;
        public string Command { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 120;
    }
}
