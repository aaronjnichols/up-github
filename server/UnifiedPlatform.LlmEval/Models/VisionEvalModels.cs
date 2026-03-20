using System.Collections.Generic;
using System.Text.Json;

namespace UnifiedPlatform.LlmEval.Models
{
    internal sealed class VisionBenchmarkDefinition
    {
        public string BenchmarkId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string SystemPrompt { get; set; } = string.Empty;
        public string PromptTemplate { get; set; } = string.Empty;
        public List<VisionFieldDefinition> Fields { get; set; } = new();
    }

    internal sealed class VisionFieldDefinition
    {
        public string Name { get; set; } = string.Empty;
        public string OutputType { get; set; } = "string";
        public bool Nullable { get; set; }
        public string Matcher { get; set; } = "normalized-string";
        public List<string> Normalizers { get; set; } = new();
        public double Weight { get; set; } = 1;
        public string Instructions { get; set; } = string.Empty;
    }

    internal sealed class VisionDatasetManifest
    {
        public string BenchmarkId { get; set; } = string.Empty;
        public string DefaultImageRoot { get; set; } = string.Empty;
        public List<VisionCaseDefinition> Cases { get; set; } = new();
    }

    internal sealed class VisionCaseDefinition
    {
        public string CaseId { get; set; } = string.Empty;
        public List<string> Images { get; set; } = new();
        public Dictionary<string, JsonElement> Truth { get; set; } = new();
        public Dictionary<string, JsonElement> Metadata { get; set; } = new();
    }

    internal sealed class VisionTaskSummary
    {
        public string BenchmarkId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int CaseCount { get; set; }
        public int ParsedCases { get; set; }
        public int ParseErrorCases { get; set; }
        public double RawScore { get; set; }
        public double NormalizedScore { get; set; }
        public List<VisionCaseResult> Cases { get; set; } = new();
        public List<VisionFieldAggregate> FieldAggregates { get; set; } = new();
    }

    internal sealed class VisionCaseResult
    {
        public string CaseId { get; set; } = string.Empty;
        public bool Parsed { get; set; }
        public string Error { get; set; } = string.Empty;
        public List<string> Images { get; set; } = new();
        public double Score { get; set; }
        public Dictionary<string, JsonElement> Prediction { get; set; } = new();
        public List<VisionFieldScore> Fields { get; set; } = new();
        public string PromptPath { get; set; } = string.Empty;
        public string ResponsePath { get; set; } = string.Empty;
        public string ParsedPath { get; set; } = string.Empty;
        public string ScorePath { get; set; } = string.Empty;
    }

    internal sealed class VisionFieldScore
    {
        public string Name { get; set; } = string.Empty;
        public string Matcher { get; set; } = string.Empty;
        public string OutputType { get; set; } = string.Empty;
        public double Weight { get; set; }
        public double Score { get; set; }
        public JsonElement? Truth { get; set; }
        public JsonElement? Prediction { get; set; }
        public JsonElement? NormalizedTruth { get; set; }
        public JsonElement? NormalizedPrediction { get; set; }
        public string MatchReason { get; set; } = string.Empty;
    }

    internal sealed class VisionFieldAggregate
    {
        public string Name { get; set; } = string.Empty;
        public double AverageScore { get; set; }
        public int CaseCount { get; set; }
    }

    internal sealed class VisionSpreadsheetMappingDefinition
    {
        public string BenchmarkId { get; set; } = string.Empty;
        public string Worksheet { get; set; } = string.Empty;
        public bool HasHeaderRow { get; set; } = true;
        public string DocumentIdColumn { get; set; } = string.Empty;
        public int? DocumentIdColumnNumber { get; set; }
        public List<string> IgnoredDocumentIds { get; set; } = new();
        public string ImageKeyColumn { get; set; } = string.Empty;
        public int? ImageKeyColumnNumber { get; set; }
        public List<string> ImageColumns { get; set; } = new();
        public List<int> ImageColumnNumbers { get; set; } = new();
        public string ImageMatchMode { get; set; } = "prefix";
        public Dictionary<string, VisionSpreadsheetFieldMapping> Fields { get; set; } = new();
    }

    internal sealed class VisionSpreadsheetFieldMapping
    {
        public string Column { get; set; } = string.Empty;
        public int? ColumnNumber { get; set; }
        public string Delimiter { get; set; } = ";";
    }

    internal sealed class VisionValidationSummary
    {
        public string BenchmarkId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int CaseCount { get; set; }
        public bool Passed { get; set; }
        public double SelfScore { get; set; }
        public List<string> Issues { get; set; } = new();
    }
}
