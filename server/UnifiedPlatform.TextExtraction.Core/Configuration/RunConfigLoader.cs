using System.Globalization;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.TextExtraction.Core.Models;
using YamlDotNet.Serialization;

namespace UnifiedPlatform.TextExtraction.Core.Configuration;

public static class RunConfigLoader
{
    public static Result<YamlRunConfig> Load(string configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath))
        {
            return Result.Failure<YamlRunConfig>(Error.Validation("Config path is empty."));
        }

        if (!File.Exists(configPath))
        {
            return Result.Failure<YamlRunConfig>(Error.Validation($"Config file not found: {configPath}"));
        }

        try
        {
            var deserializer = new DeserializerBuilder().IgnoreUnmatchedProperties().Build();
            var text = File.ReadAllText(configPath);
            var parsed = deserializer.Deserialize<YamlRunConfig>(text) ?? new YamlRunConfig();
            return Result.Success(parsed);
        }
        catch (Exception ex)
        {
            return Result.Failure<YamlRunConfig>(Error.Validation($"Failed to parse YAML config '{configPath}': {ex.Message}"));
        }
    }

    public static TextExtractionRunOptions ApplyToOptions(TextExtractionRunOptions defaults, YamlRunConfig config)
    {
        var runsheet = config.Runsheet;
        var model = config.Model;

        var inputDirectory = defaults.InputDirectory;
        if (string.IsNullOrWhiteSpace(inputDirectory) && !string.IsNullOrWhiteSpace(runsheet?.ImagesGlob))
        {
            inputDirectory = ResolveInputDirectoryFromGlob(runsheet.ImagesGlob!);
        }

        var outputDirectory = !string.IsNullOrWhiteSpace(runsheet?.OutputDir)
            ? NormalizePath(runsheet.OutputDir!)
            : defaults.OutputDirectory;

        var apiKey = ResolveApiKey(model?.ApiKey, model?.ApiKeyEnv) ?? defaults.ApiKey;

        return defaults with
        {
            InputDirectory = inputDirectory,
            OutputDirectory = outputDirectory,
            Url = string.IsNullOrWhiteSpace(model?.Endpoint) ? defaults.Url : model!.Endpoint!,
            ModelId = string.IsNullOrWhiteSpace(model?.ModelId) ? defaults.ModelId : model!.ModelId!,
            ApiKey = string.IsNullOrWhiteSpace(apiKey) ? defaults.ApiKey : apiKey!,
            Adapter = string.IsNullOrWhiteSpace(model?.Adapter) ? defaults.Adapter : model!.Adapter!,
            ResponseFormat = string.IsNullOrWhiteSpace(model?.ResponseFormat) ? defaults.ResponseFormat : model!.ResponseFormat!,
            ReasoningEffort = string.IsNullOrWhiteSpace(model?.ReasoningEffort) ? defaults.ReasoningEffort : model!.ReasoningEffort,
            MaxPagesPerRequest = model?.MaxPagesPerRequest is > 0 ? model.MaxPagesPerRequest.Value : defaults.MaxPagesPerRequest,
            MergeStrategy = string.IsNullOrWhiteSpace(model?.MergeStrategy) ? defaults.MergeStrategy : model!.MergeStrategy!,
            RequestTimeoutSeconds = model?.TimeoutSeconds is > 0 ? model.TimeoutSeconds.Value : defaults.RequestTimeoutSeconds,
            MaxTokens = model?.MaxTokens is > 0 ? model.MaxTokens.Value : defaults.MaxTokens,
            Temperature = model?.Temperature ?? defaults.Temperature,
            ImageOversizePolicy = string.IsNullOrWhiteSpace(model?.ImageOversizePolicy) ? defaults.ImageOversizePolicy : model!.ImageOversizePolicy!,
            ImageOptimizationScope = string.IsNullOrWhiteSpace(model?.ImageOptimizationScope) ? defaults.ImageOptimizationScope : model!.ImageOptimizationScope!,
            ImageMaxBytes = model?.ImageMaxBytes is > 0 ? model.ImageMaxBytes.Value : defaults.ImageMaxBytes,
            SystemPromptPath = string.IsNullOrWhiteSpace(runsheet?.SystemPromptPath) ? defaults.SystemPromptPath : NormalizePath(runsheet.SystemPromptPath!),
            TaskPromptPath = string.IsNullOrWhiteSpace(runsheet?.TaskPromptPath) ? defaults.TaskPromptPath : NormalizePath(runsheet.TaskPromptPath!)
        };
    }

    private static string ResolveInputDirectoryFromGlob(string imagesGlob)
    {
        var normalized = NormalizePath(imagesGlob);
        var wildcardIndex = normalized.IndexOfAny(['*', '?']);
        if (wildcardIndex <= 0)
        {
            return Directory.Exists(normalized)
                ? normalized
                : Path.GetDirectoryName(normalized) ?? normalized;
        }

        var rootSegment = normalized[..wildcardIndex];
        var separatorIndex = rootSegment.LastIndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]);
        if (separatorIndex >= 0)
        {
            var directory = rootSegment[..separatorIndex];
            return string.IsNullOrWhiteSpace(directory) ? Directory.GetCurrentDirectory() : directory;
        }

        return Directory.GetCurrentDirectory();
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        var expanded = Environment.ExpandEnvironmentVariables(path.Trim());
        return Path.GetFullPath(expanded);
    }

    private static string? ResolveApiKey(string? explicitApiKey, string? apiKeyEnv)
    {
        if (!string.IsNullOrWhiteSpace(explicitApiKey))
        {
            return explicitApiKey;
        }

        if (string.IsNullOrWhiteSpace(apiKeyEnv))
        {
            return null;
        }

        var value = Environment.GetEnvironmentVariable(apiKeyEnv.Trim());
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
