using System.Text.Json.Serialization;

namespace UnifiedPlatform.TextExtraction.Core.Models;

public sealed record SampleExtractionResult
{
    public bool IsFailure { get; init; }
    public string? ErrorType { get; init; }
    public string Error { get; init; } = string.Empty;
    public TitleResearchExtractionResponse? Response { get; init; }
    public List<string> ChunkErrors { get; init; } = [];
    public string RawResponseText { get; init; } = string.Empty;
    public SampleRequestDiagnostics RequestDiagnostics { get; init; } = new();
}

public sealed record SampleRequestDiagnostics
{
    [JsonPropertyName("chunk_count")]
    public int ChunkCount { get; init; }

    [JsonPropertyName("chunks")]
    public List<ChunkRequestDiagnostics> Chunks { get; init; } = [];

    [JsonPropertyName("image_preparation")]
    public List<ImagePreparationDiagnostics> ImagePreparation { get; init; } = [];

    [JsonPropertyName("bbox_warnings")]
    public List<string> BboxWarnings { get; init; } = [];
}

public sealed record ChunkRequestDiagnostics
{
    [JsonPropertyName("chunk_index")]
    public int ChunkIndex { get; init; }

    [JsonPropertyName("page_offset")]
    public int PageOffset { get; init; }

    [JsonPropertyName("image_paths")]
    public List<string> ImagePaths { get; init; } = [];

    [JsonPropertyName("request_diagnostics")]
    public List<ImagePreparationDiagnostics> RequestDiagnostics { get; init; } = [];

    [JsonPropertyName("error_type")]
    public string? ErrorType { get; init; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; init; }
}

public sealed record PromptPaths(string SystemPromptPath, string TaskPromptPath);

public sealed record SampleFilePaths(
    string SafeSampleId,
    string ParsedOutputPath,
    string RawResponsePath,
    string ErrorPath,
    string ManifestPath,
    string RequestDiagnosticsPath)
{
    public static SampleFilePaths Create(string outputDirectory, string sampleId)
    {
        var safeSampleId = SampleIdUtilities.ToSafeFileName(sampleId);
        return new SampleFilePaths(
            safeSampleId,
            Path.Combine(outputDirectory, $"sample_{safeSampleId}_parsed_output.json"),
            Path.Combine(outputDirectory, $"sample_{safeSampleId}_raw_response.txt"),
            Path.Combine(outputDirectory, $"sample_{safeSampleId}_errors.json"),
            Path.Combine(outputDirectory, $"sample_{safeSampleId}_image_manifest.json"),
            Path.Combine(outputDirectory, $"sample_{safeSampleId}_request_diagnostics.json"));
    }
}
