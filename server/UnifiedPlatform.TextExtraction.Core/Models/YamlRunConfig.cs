using YamlDotNet.Serialization;

namespace UnifiedPlatform.TextExtraction.Core.Models;

public sealed class YamlRunConfig
{
    [YamlMember(Alias = "runsheet")]
    public YamlRunsheetSection? Runsheet { get; set; }

    [YamlMember(Alias = "model")]
    public YamlModelSection? Model { get; set; }
}

public sealed class YamlRunsheetSection
{
    [YamlMember(Alias = "name")]
    public string? Name { get; set; }

    [YamlMember(Alias = "parcel_id")]
    public string? ParcelId { get; set; }

    [YamlMember(Alias = "images_glob")]
    public string? ImagesGlob { get; set; }

    [YamlMember(Alias = "system_prompt_path")]
    public string? SystemPromptPath { get; set; }

    [YamlMember(Alias = "task_prompt_path")]
    public string? TaskPromptPath { get; set; }

    [YamlMember(Alias = "output_dir")]
    public string? OutputDir { get; set; }
}

public sealed class YamlModelSection
{
    [YamlMember(Alias = "name")]
    public string? Name { get; set; }

    [YamlMember(Alias = "adapter")]
    public string? Adapter { get; set; }

    [YamlMember(Alias = "endpoint")]
    public string? Endpoint { get; set; }

    [YamlMember(Alias = "api_key")]
    public string? ApiKey { get; set; }

    [YamlMember(Alias = "api_key_env")]
    public string? ApiKeyEnv { get; set; }

    [YamlMember(Alias = "model_id")]
    public string? ModelId { get; set; }

    [YamlMember(Alias = "response_format")]
    public string? ResponseFormat { get; set; }

    [YamlMember(Alias = "reasoning_effort")]
    public string? ReasoningEffort { get; set; }

    [YamlMember(Alias = "max_pages_per_request")]
    public int? MaxPagesPerRequest { get; set; }

    [YamlMember(Alias = "merge_strategy")]
    public string? MergeStrategy { get; set; }

    [YamlMember(Alias = "timeout_s")]
    public int? TimeoutSeconds { get; set; }

    [YamlMember(Alias = "max_tokens")]
    public int? MaxTokens { get; set; }

    [YamlMember(Alias = "temperature")]
    public double? Temperature { get; set; }

    [YamlMember(Alias = "image_oversize_policy")]
    public string? ImageOversizePolicy { get; set; }

    [YamlMember(Alias = "image_optimization_scope")]
    public string? ImageOptimizationScope { get; set; }

    [YamlMember(Alias = "image_max_bytes")]
    public int? ImageMaxBytes { get; set; }
}
