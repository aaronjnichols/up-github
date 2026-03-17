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
        public string Category { get; set; } = string.Empty;
        public double Points { get; set; }
        public string Prompt { get; set; } = string.Empty;
        public List<string> ContextFiles { get; set; } = new();
        public List<string> RequiredTerms { get; set; } = new();
        public List<string> PreferredTerms { get; set; } = new();
        public string? SeedDirectory { get; set; }
        public string? WorkspaceDirectory { get; set; }
        public List<string> EditableFiles { get; set; } = new();
        public List<ValidatorCommandDefinition> ValidatorCommands { get; set; } = new();
    }

    internal sealed class ValidatorCommandDefinition
    {
        public string WorkingDirectory { get; set; } = string.Empty;
        public string Command { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 120;
    }
}
