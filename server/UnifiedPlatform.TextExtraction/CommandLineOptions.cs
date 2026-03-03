using UnifiedPlatform.Common.Results;

internal sealed record CommandLineOptions(
    string InputDirectory,
    string OutputDirectory,
    string Url,
    string ModelId,
    string ApiKey,
    string? SystemPromptPath,
    string? TaskPromptPath,
    string? ParsedJsonPath,
    string? PythonPath,
    int MaxPagesPerRequest,
    int RequestTimeoutSeconds,
    string ImageOversizePolicy,
    string ImageOptimizationScope,
    int ImageMaxBytes,
    bool FailOnChunkError,
    bool SkipPython,
    bool FailOnPostProcessError)
{
    public static string UsageText =>
        """
        Usage:
          dotnet run --project UnifiedPlatform.TextExtraction -- --input-dir <path> [options]
          dotnet run --project UnifiedPlatform.TextExtraction -- --parsed-json <path> --input-dir <path> [options]

        Options:
          --input-dir <path>                 Directory containing source page images.
                                              Images are grouped by '<prefix>_pageNNN' into per-document samples.
          --output-dir <path>                Output directory. Defaults to <input-dir>\extraction-output.
          --url <url>                        Model endpoint URL. Default: http://127.0.0.1:1234/v1
          --model <modelId>                  Model ID. Default: qwen/qwen3.5-35b-a3b
          --api-key <value>                  API key. Default: not-needed
          --system-prompt-file <path>        Optional system prompt file path. Default: prompts\system_title_agent_json_with_bboxes.md
          --task-prompt-file <path>          Optional task prompt file path. Default: prompts\extract_runsheet_json_with_bboxes.md
          --parsed-json <path>               Skip extraction and run post-processing from an existing parsed JSON.
          --python-path <path>               Optional explicit python executable path.
          --max-pages-per-request <n>        Max images sent per model request. Default: 1
          --request-timeout-seconds <n>      Network timeout per model request in seconds. Default: 300
          --image-oversize-policy <value>    Oversize behavior: auto_optimize_retry|skip_with_error|hard_fail_run. Default: auto_optimize_retry
          --image-optimization-scope <value> Optimization scope: only_when_oversize|always_standardize|never_transform. Default: only_when_oversize
          --image-max-bytes <n>              Maximum allowed image bytes for request payload. Default: 20971520 (20MB)
          --fail-on-chunk-error              Return non-zero when any chunk/model call fails.
          --skip-python                      Disable bbox overlay + xlsx generation.
          --fail-on-postprocess-error        Return non-zero exit code if python post-processing fails.
        """;

    public static Result<CommandLineOptions> TryParse(string[] args)
    {
        var parsed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < args.Length; index++)
        {
            var key = args[index];
            if (!key.StartsWith("--", StringComparison.Ordinal))
            {
                return Result.Failure<CommandLineOptions>(Error.Validation($"Unknown argument: {key}"));
            }

            if (index == args.Length - 1 || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                flags.Add(key);
                continue;
            }

            parsed[key] = args[index + 1];
            index++;
        }

        var inputDirectory = parsed.GetValueOrDefault("--input-dir", string.Empty);
        var parsedJsonPath = parsed.GetValueOrDefault("--parsed-json");
        var maxPagesRaw = parsed.GetValueOrDefault("--max-pages-per-request", "1");
        var timeoutRaw = parsed.GetValueOrDefault("--request-timeout-seconds", "300");
        var imageOversizePolicy = parsed.GetValueOrDefault("--image-oversize-policy", "auto_optimize_retry").Trim().ToLowerInvariant();
        var imageOptimizationScope = parsed.GetValueOrDefault("--image-optimization-scope", "only_when_oversize").Trim().ToLowerInvariant();
        var imageMaxBytesRaw = parsed.GetValueOrDefault("--image-max-bytes", "20971520");

        if (!int.TryParse(maxPagesRaw, out var maxPagesPerRequest) || maxPagesPerRequest <= 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--max-pages-per-request must be an integer greater than 0."));
        }

        if (!int.TryParse(timeoutRaw, out var requestTimeoutSeconds) || requestTimeoutSeconds <= 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--request-timeout-seconds must be an integer greater than 0."));
        }

        if (!int.TryParse(imageMaxBytesRaw, out var imageMaxBytes) || imageMaxBytes <= 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--image-max-bytes must be an integer greater than 0."));
        }

        if (!ImageRequestPreparationPolicies.IsValidOversizePolicy(imageOversizePolicy))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--image-oversize-policy must be one of: auto_optimize_retry, skip_with_error, hard_fail_run."));
        }

        if (!ImageRequestPreparationPolicies.IsValidOptimizationScope(imageOptimizationScope))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--image-optimization-scope must be one of: only_when_oversize, always_standardize, never_transform."));
        }

        if (string.IsNullOrWhiteSpace(inputDirectory) && string.IsNullOrWhiteSpace(parsedJsonPath))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("Either --input-dir or --parsed-json is required."));
        }

        if (!string.IsNullOrWhiteSpace(parsedJsonPath) && !File.Exists(parsedJsonPath))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation($"Parsed json file not found: {parsedJsonPath}"));
        }

        if (!string.IsNullOrWhiteSpace(parsedJsonPath) && string.IsNullOrWhiteSpace(inputDirectory))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--input-dir is required when --parsed-json is provided."));
        }

        var outputDirectory = parsed.GetValueOrDefault(
            "--output-dir",
            string.IsNullOrWhiteSpace(inputDirectory)
                ? Path.Combine(Directory.GetCurrentDirectory(), "extraction-output")
                : Path.Combine(inputDirectory, "extraction-output"));

        var options = new CommandLineOptions(
            InputDirectory: inputDirectory,
            OutputDirectory: outputDirectory,
            Url: parsed.GetValueOrDefault("--url", "http://127.0.0.1:1234/v1"),
            ModelId: parsed.GetValueOrDefault("--model", "qwen/qwen3.5-35b-a3b"),
            ApiKey: parsed.GetValueOrDefault("--api-key", "not-needed"),
            SystemPromptPath: parsed.GetValueOrDefault("--system-prompt-file"),
            TaskPromptPath: parsed.GetValueOrDefault("--task-prompt-file"),
            ParsedJsonPath: parsedJsonPath,
            PythonPath: parsed.GetValueOrDefault("--python-path"),
            MaxPagesPerRequest: maxPagesPerRequest,
            RequestTimeoutSeconds: requestTimeoutSeconds,
            ImageOversizePolicy: imageOversizePolicy,
            ImageOptimizationScope: imageOptimizationScope,
            ImageMaxBytes: imageMaxBytes,
            FailOnChunkError: flags.Contains("--fail-on-chunk-error"),
            SkipPython: flags.Contains("--skip-python"),
            FailOnPostProcessError: flags.Contains("--fail-on-postprocess-error"));

        return Result.Success(options);
    }
}
