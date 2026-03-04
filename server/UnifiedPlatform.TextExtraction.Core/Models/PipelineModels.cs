using System.Text.Json.Serialization;
using UnifiedPlatform.Common.Services.TextExtraction;

namespace UnifiedPlatform.TextExtraction.Core.Models;

public enum PipelineMode
{
    Legacy,
    Native,
    Dual
}

public sealed record TextExtractionRunOptions
{
    public string InputDirectory { get; init; } = string.Empty;
    public string OutputDirectory { get; init; } = string.Empty;
    public string Url { get; init; } = "http://127.0.0.1:1234/v1";
    public string ModelId { get; init; } = "qwen/qwen3.5-35b-a3b";
    public string ApiKey { get; init; } = "not-needed";
    public string Adapter { get; init; } = "openai_compatible";
    public string ResponseFormat { get; init; } = "json_schema";
    public string? ReasoningEffort { get; init; }
    public int MaxPagesPerRequest { get; init; } = 1;
    public string MergeStrategy { get; init; } = "deterministic_v1";
    public int RequestTimeoutSeconds { get; init; } = 300;
    public int MaxTokens { get; init; } = 4000;
    public double Temperature { get; init; }
    public string ImageOversizePolicy { get; init; } = ImageRequestPreparationPolicies.AutoOptimizeRetry;
    public string ImageOptimizationScope { get; init; } = ImageRequestPreparationPolicies.OnlyWhenOversize;
    public int ImageMaxBytes { get; init; } = 20 * 1024 * 1024;
    public string? SystemPromptPath { get; init; }
    public string? TaskPromptPath { get; init; }
    public string? ParsedJsonPath { get; init; }
    public bool FailOnChunkError { get; init; }
    public bool FailOnPostProcessError { get; init; }
    public bool WriteOverlays { get; init; } = true;
    public bool WriteXlsx { get; init; } = true;
}

public sealed record TextExtractionPipelineResult
{
    public bool IsFailure { get; init; }
    public string? FailureReason { get; init; }
    public TitleResearchExtractionResponse? ExtractionResponse { get; init; }
    public List<string> ImagePaths { get; init; } = [];
    public bool HasSampleErrors { get; init; }
    public List<string> OverlayFailures { get; init; } = [];
    public string ParsedOutputPath { get; init; } = string.Empty;
    public string RunsheetCsvPath { get; init; } = string.Empty;
    public string RunsheetXlsxPath { get; init; } = string.Empty;
    public string OverlaysDirectory { get; init; } = string.Empty;

    public static TextExtractionPipelineResult Failure(string reason) => new()
    {
        IsFailure = true,
        FailureReason = reason
    };
}

public sealed record AdapterRequest
{
    public required string Url { get; init; }
    public required string ModelId { get; init; }
    public required string ApiKey { get; init; }
    public required string SystemPrompt { get; init; }
    public required string TaskPrompt { get; init; }
    public required string OutputJsonSchema { get; init; }
    public required IReadOnlyList<TextExtractionImage> Images { get; init; }
    public required int RequestTimeoutSeconds { get; init; }
    public required string ResponseFormat { get; init; }
    public required string? ReasoningEffort { get; init; }
    public required int MaxTokens { get; init; }
    public required double Temperature { get; init; }
}

public sealed record AdapterResult
{
    public bool IsFailure { get; init; }
    public string? ErrorType { get; init; }
    public string? ErrorMessage { get; init; }
    public string RawResponseText { get; init; } = string.Empty;
    public TitleResearchExtractionResponse? Parsed { get; init; }
    public int? InputTokenEstimate { get; init; }
    public int? OutputTokenEstimate { get; init; }
    public string? FinishReason { get; init; }
    public Dictionary<string, object?>? ProviderDiagnostics { get; init; }

    public static AdapterResult Failure(string errorType, string? errorMessage, string rawResponseText = "") => new()
    {
        IsFailure = true,
        ErrorType = errorType,
        ErrorMessage = errorMessage,
        RawResponseText = rawResponseText
    };
}

public sealed record PdfTriageOptions
{
    public string SourceDirectory { get; init; } = string.Empty;
    public string DigitalOutputDirectory { get; init; } = string.Empty;
    public string ScannedOutputDirectory { get; init; } = string.Empty;
    public int Threshold { get; init; } = 100;
    public bool ConvertScanned { get; init; }
    public string? PngOutputDirectory { get; init; }
    public int PngDpi { get; init; } = 150;
}

public sealed record PdfTriageResult
{
    public int DigitalCount { get; init; }
    public int ScannedCount { get; init; }
    public List<PdfTriageSampleResult> Samples { get; init; } = [];
}

public sealed record PdfTriageSampleResult
{
    public string FileName { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public double AverageCharactersPerPage { get; init; }
}

public sealed record DualRunDiffSummary
{
    [JsonPropertyName("legacy_output_dir")]
    public string LegacyOutputDirectory { get; init; } = string.Empty;

    [JsonPropertyName("native_output_dir")]
    public string NativeOutputDirectory { get; init; } = string.Empty;

    [JsonPropertyName("output_dir")]
    public string OutputDirectory { get; init; } = string.Empty;

    [JsonPropertyName("pass")]
    public bool Pass { get; init; }

    [JsonPropertyName("unexpected_diffs")]
    public List<DualRunArtifactDiff> UnexpectedDiffs { get; init; } = [];

    [JsonPropertyName("artifact_diffs")]
    public List<DualRunArtifactDiff> ArtifactDiffs { get; init; } = [];
}

public sealed record DualRunArtifactDiff
{
    [JsonPropertyName("artifact")]
    public string Artifact { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; init; } = "match";

    [JsonPropertyName("comparison")]
    public string Comparison { get; init; } = string.Empty;

    [JsonPropertyName("details")]
    public string? Details { get; init; }
}
