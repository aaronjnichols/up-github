using System.Globalization;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.TextExtraction.Core.Configuration;
using UnifiedPlatform.TextExtraction.Core.Models;

internal sealed class CommandLineOptions
{
    public string InputDirectory { get; init; } = string.Empty;
    public string OutputDirectory { get; init; } = string.Empty;
    public string Url { get; init; } = "http://127.0.0.1:1234/v1";
    public string ModelId { get; init; } = "qwen/qwen3.5-35b-a3b";
    public string ApiKey { get; init; } = "not-needed";
    public string? SystemPromptPath { get; init; }
    public string? TaskPromptPath { get; init; }
    public string? ParsedJsonPath { get; init; }
    public string? PythonPath { get; init; }
    public string? ConfigPath { get; init; }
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
    public bool FailOnChunkError { get; init; }
    public bool SkipPython { get; init; }
    public bool FailOnPostProcessError { get; init; }
    public PipelineMode PipelineMode { get; init; } = PipelineMode.Native;
    public bool IsPdfTriage { get; init; }
    public PdfTriageOptions? PdfTriage { get; init; }

    public static string UsageText =>
        """
        Usage:
          dotnet run --project UnifiedPlatform.TextExtraction -- --input-dir <path> [options]
          dotnet run --project UnifiedPlatform.TextExtraction -- --parsed-json <path> --input-dir <path> [options]
          dotnet run --project UnifiedPlatform.TextExtraction -- pdf-triage <source> <digital_out> <scanned_out> [options]

        Extraction Options:
          --config <path>                    Optional runsheet YAML config (runsheet/model sections).
          --input-dir <path>                 Directory containing source page images.
          --output-dir <path>                Output directory. Defaults to <input-dir>\extraction-output.
          --url <url>                        Model endpoint URL. Default: http://127.0.0.1:1234/v1
          --model <modelId>                  Model ID. Default: qwen/qwen3.5-35b-a3b
          --api-key <value>                  API key. Default: not-needed
          --adapter <name>                   Adapter alias (openai_compatible|azure_openai_sdk|google_genai aliases supported).
          --response-format <value>          text|json_schema. Default: json_schema
          --reasoning-effort <value>         minimal|low|medium|high
          --merge-strategy <value>           deterministic_v1
          --max-tokens <n>                   Max output tokens. Default: 4000
          --temperature <n>                  Sampling temperature. Default: 0
          --system-prompt-file <path>        Optional system prompt file path.
          --task-prompt-file <path>          Optional task prompt file path.
          --parsed-json <path>               Skip extraction and run native post-processing from an existing parsed JSON.
          --python-path <path>               Accepted for compatibility; ignored by native pipeline.
          --pipeline <mode>                  native (legacy/dual removed)
          --max-pages-per-request <n>        Max images sent per model request. Default: 1
          --request-timeout-seconds <n>      Network timeout per model request in seconds. Default: 300
          --image-oversize-policy <value>    auto_optimize_retry|skip_with_error|hard_fail_run
          --image-optimization-scope <value> only_when_oversize|always_standardize|never_transform
          --image-max-bytes <n>              Maximum image bytes. Default: 20971520
          --fail-on-chunk-error              Return non-zero when any chunk/model call fails.
          --skip-python                      Accepted for compatibility; ignored by native pipeline.
          --fail-on-postprocess-error        Return non-zero exit code if post-processing fails.

        pdf-triage Options:
          --threshold <n>                    Min avg chars/page to classify as digital. Default: 100
          --convert-scanned                  Convert scanned PDFs to PNG.
          --png-out <path>                   PNG output directory. Default: <scanned_out>\pngs
          --png-dpi <n>                      PNG DPI. Default: 150
        """;

    public TextExtractionRunOptions ToRunOptions() => new()
    {
        InputDirectory = InputDirectory,
        OutputDirectory = OutputDirectory,
        Url = Url,
        ModelId = ModelId,
        ApiKey = ApiKey,
        Adapter = Adapter,
        ResponseFormat = ResponseFormat,
        ReasoningEffort = ReasoningEffort,
        MaxPagesPerRequest = MaxPagesPerRequest,
        MergeStrategy = MergeStrategy,
        RequestTimeoutSeconds = RequestTimeoutSeconds,
        MaxTokens = MaxTokens,
        Temperature = Temperature,
        ImageOversizePolicy = ImageOversizePolicy,
        ImageOptimizationScope = ImageOptimizationScope,
        ImageMaxBytes = ImageMaxBytes,
        SystemPromptPath = SystemPromptPath,
        TaskPromptPath = TaskPromptPath,
        ParsedJsonPath = ParsedJsonPath,
        FailOnChunkError = FailOnChunkError,
        FailOnPostProcessError = FailOnPostProcessError,
        WriteOverlays = false,
        WriteXlsx = true
    };

    public static Result<CommandLineOptions> TryParse(string[] args, PipelineMode defaultPipelineMode)
    {
        if (args.Length > 0 && string.Equals(args[0], "pdf-triage", StringComparison.OrdinalIgnoreCase))
        {
            return ParsePdfTriage(args.Skip(1).ToArray());
        }

        return ParseExtraction(args, defaultPipelineMode);
    }

    private static Result<CommandLineOptions> ParsePdfTriage(string[] args)
    {
        if (args.Length < 3)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("pdf-triage requires <source> <digital_out> <scanned_out>."));
        }

        var source = args[0];
        var digitalOut = args[1];
        var scannedOut = args[2];

        var remaining = args.Skip(3).ToArray();
        var (parsed, flags, parseError) = ParseNamedArguments(remaining);
        if (parseError is not null)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation(parseError));
        }

        if (flags.Contains("--threshold"))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--threshold requires an integer value."));
        }

        if (flags.Contains("--png-dpi"))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--png-dpi requires an integer value."));
        }

        var thresholdRaw = parsed.GetValueOrDefault("--threshold", "100");
        var pngDpiRaw = parsed.GetValueOrDefault("--png-dpi", "150");

        if (!int.TryParse(thresholdRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var threshold) || threshold < 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--threshold must be an integer >= 0."));
        }

        if (!int.TryParse(pngDpiRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pngDpi) || pngDpi <= 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--png-dpi must be an integer > 0."));
        }

        return Result.Success(new CommandLineOptions
        {
            IsPdfTriage = true,
            PdfTriage = new PdfTriageOptions
            {
                SourceDirectory = source,
                DigitalOutputDirectory = digitalOut,
                ScannedOutputDirectory = scannedOut,
                Threshold = threshold,
                ConvertScanned = flags.Contains("--convert-scanned"),
                PngOutputDirectory = parsed.GetValueOrDefault("--png-out"),
                PngDpi = pngDpi
            }
        });
    }

    private static Result<CommandLineOptions> ParseExtraction(string[] args, PipelineMode defaultPipelineMode)
    {
        var (parsed, flags, parseError) = ParseNamedArguments(args);
        if (parseError is not null)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation(parseError));
        }

        if (flags.Contains("--pipeline"))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--pipeline requires a value. Supported value: native."));
        }

        var numericValidationError = ValidateNumericCliArguments(parsed, flags);
        if (!string.IsNullOrWhiteSpace(numericValidationError))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation(numericValidationError));
        }

        var configPath = parsed.GetValueOrDefault("--config");

        var runOptions = new TextExtractionRunOptions();
        if (!string.IsNullOrWhiteSpace(configPath))
        {
            var configResult = RunConfigLoader.Load(configPath);
            if (configResult.IsFailure || configResult.Value is null)
            {
                return Result.Failure<CommandLineOptions>(configResult.Error ?? Error.Validation("Failed to load --config file."));
            }

            runOptions = RunConfigLoader.ApplyToOptions(runOptions, configResult.Value);
        }

        runOptions = ApplyCliOverrides(runOptions, parsed, flags);

        if (string.IsNullOrWhiteSpace(runOptions.InputDirectory) && string.IsNullOrWhiteSpace(runOptions.ParsedJsonPath))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("Either --input-dir or --parsed-json is required."));
        }

        if (!string.IsNullOrWhiteSpace(runOptions.ParsedJsonPath) && !File.Exists(runOptions.ParsedJsonPath))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation($"Parsed json file not found: {runOptions.ParsedJsonPath}"));
        }

        if (!string.IsNullOrWhiteSpace(runOptions.ParsedJsonPath) && string.IsNullOrWhiteSpace(runOptions.InputDirectory))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--input-dir is required when --parsed-json is provided."));
        }

        if (!ImageRequestPreparationPolicies.IsValidOversizePolicy(runOptions.ImageOversizePolicy))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--image-oversize-policy must be one of: auto_optimize_retry, skip_with_error, hard_fail_run."));
        }

        if (!ImageRequestPreparationPolicies.IsValidOptimizationScope(runOptions.ImageOptimizationScope))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--image-optimization-scope must be one of: only_when_oversize, always_standardize, never_transform."));
        }

        if (runOptions.MaxPagesPerRequest <= 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--max-pages-per-request must be an integer greater than 0."));
        }

        if (runOptions.RequestTimeoutSeconds <= 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--request-timeout-seconds must be an integer greater than 0."));
        }

        if (runOptions.ImageMaxBytes <= 0)
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--image-max-bytes must be an integer greater than 0."));
        }

        var responseFormat = (runOptions.ResponseFormat ?? string.Empty).Trim().ToLowerInvariant();
        if (responseFormat is not "text" and not "json_schema")
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--response-format must be one of: text, json_schema."));
        }

        var mergeStrategy = (runOptions.MergeStrategy ?? string.Empty).Trim();
        if (!string.Equals(mergeStrategy, "deterministic_v1", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure<CommandLineOptions>(Error.Validation("--merge-strategy must be deterministic_v1."));
        }

        var outputDirectory = runOptions.OutputDirectory;
        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            outputDirectory = string.IsNullOrWhiteSpace(runOptions.InputDirectory)
                ? Path.Combine(Directory.GetCurrentDirectory(), "extraction-output")
                : Path.Combine(runOptions.InputDirectory, "extraction-output");
        }

        var pipelineMode = defaultPipelineMode;
        if (pipelineMode != PipelineMode.Native)
        {
            pipelineMode = PipelineMode.Native;
        }
        var pipelineRaw = parsed.GetValueOrDefault("--pipeline");
        if (!string.IsNullOrWhiteSpace(pipelineRaw))
        {
            if (!TryParsePipelineMode(pipelineRaw!, out pipelineMode))
            {
                return Result.Failure<CommandLineOptions>(Error.Validation("--pipeline must be: native. Legacy and dual modes were removed."));
            }
        }

        return Result.Success(new CommandLineOptions
        {
            InputDirectory = runOptions.InputDirectory,
            OutputDirectory = Path.GetFullPath(outputDirectory),
            Url = runOptions.Url,
            ModelId = runOptions.ModelId,
            ApiKey = runOptions.ApiKey,
            SystemPromptPath = runOptions.SystemPromptPath,
            TaskPromptPath = runOptions.TaskPromptPath,
            ParsedJsonPath = runOptions.ParsedJsonPath,
            PythonPath = parsed.GetValueOrDefault("--python-path"),
            ConfigPath = configPath,
            Adapter = runOptions.Adapter,
            ResponseFormat = responseFormat,
            ReasoningEffort = runOptions.ReasoningEffort,
            MaxPagesPerRequest = runOptions.MaxPagesPerRequest,
            MergeStrategy = mergeStrategy,
            RequestTimeoutSeconds = runOptions.RequestTimeoutSeconds,
            MaxTokens = runOptions.MaxTokens,
            Temperature = runOptions.Temperature,
            ImageOversizePolicy = runOptions.ImageOversizePolicy,
            ImageOptimizationScope = runOptions.ImageOptimizationScope,
            ImageMaxBytes = runOptions.ImageMaxBytes,
            FailOnChunkError = flags.Contains("--fail-on-chunk-error"),
            SkipPython = flags.Contains("--skip-python"),
            FailOnPostProcessError = flags.Contains("--fail-on-postprocess-error"),
            PipelineMode = pipelineMode
        });
    }

    private static TextExtractionRunOptions ApplyCliOverrides(
        TextExtractionRunOptions current,
        Dictionary<string, string?> parsed,
        HashSet<string> flags)
    {
        var inputDirectory = GetOptionOrDefault(parsed, "--input-dir", current.InputDirectory);
        var parsedJsonPath = GetNullableOptionOrDefault(parsed, "--parsed-json", current.ParsedJsonPath);
        var outputDirectory = GetOptionOrDefault(parsed, "--output-dir", current.OutputDirectory);

        var maxPages = current.MaxPagesPerRequest;
        if (parsed.TryGetValue("--max-pages-per-request", out var maxPagesRaw))
        {
            maxPages = int.Parse(maxPagesRaw!, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        var timeoutSeconds = current.RequestTimeoutSeconds;
        if (parsed.TryGetValue("--request-timeout-seconds", out var timeoutRaw))
        {
            timeoutSeconds = int.Parse(timeoutRaw!, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        var maxTokens = current.MaxTokens;
        if (parsed.TryGetValue("--max-tokens", out var maxTokensRaw))
        {
            maxTokens = int.Parse(maxTokensRaw!, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        var imageMaxBytes = current.ImageMaxBytes;
        if (parsed.TryGetValue("--image-max-bytes", out var imageMaxBytesRaw))
        {
            imageMaxBytes = int.Parse(imageMaxBytesRaw!, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        var temperature = current.Temperature;
        if (parsed.TryGetValue("--temperature", out var temperatureRaw))
        {
            temperature = double.Parse(temperatureRaw!, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        return current with
        {
            InputDirectory = inputDirectory,
            ParsedJsonPath = parsedJsonPath,
            OutputDirectory = outputDirectory,
            Url = GetOptionOrDefault(parsed, "--url", current.Url),
            ModelId = GetOptionOrDefault(parsed, "--model", current.ModelId),
            ApiKey = GetOptionOrDefault(parsed, "--api-key", current.ApiKey),
            Adapter = GetOptionOrDefault(parsed, "--adapter", current.Adapter),
            ResponseFormat = GetOptionOrDefault(parsed, "--response-format", current.ResponseFormat),
            ReasoningEffort = GetNullableOptionOrDefault(parsed, "--reasoning-effort", current.ReasoningEffort),
            MaxPagesPerRequest = maxPages,
            MergeStrategy = GetOptionOrDefault(parsed, "--merge-strategy", current.MergeStrategy),
            RequestTimeoutSeconds = timeoutSeconds,
            MaxTokens = maxTokens,
            Temperature = temperature,
            ImageOversizePolicy = GetOptionOrDefault(parsed, "--image-oversize-policy", current.ImageOversizePolicy).Trim().ToLowerInvariant(),
            ImageOptimizationScope = GetOptionOrDefault(parsed, "--image-optimization-scope", current.ImageOptimizationScope).Trim().ToLowerInvariant(),
            ImageMaxBytes = imageMaxBytes,
            SystemPromptPath = GetNullableOptionOrDefault(parsed, "--system-prompt-file", current.SystemPromptPath),
            TaskPromptPath = GetNullableOptionOrDefault(parsed, "--task-prompt-file", current.TaskPromptPath),
            FailOnChunkError = flags.Contains("--fail-on-chunk-error") || current.FailOnChunkError,
            FailOnPostProcessError = flags.Contains("--fail-on-postprocess-error") || current.FailOnPostProcessError
        };
    }

    private static string GetOptionOrDefault(
        IReadOnlyDictionary<string, string?> parsed,
        string key,
        string defaultValue)
    {
        return parsed.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : defaultValue;
    }

    private static string? GetNullableOptionOrDefault(
        IReadOnlyDictionary<string, string?> parsed,
        string key,
        string? defaultValue)
    {
        return parsed.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : defaultValue;
    }

    private static string? ValidateNumericCliArguments(
        IReadOnlyDictionary<string, string?> parsed,
        IReadOnlySet<string> flags)
    {
        if (flags.Contains("--max-pages-per-request"))
        {
            return "--max-pages-per-request requires an integer value.";
        }

        if (flags.Contains("--request-timeout-seconds"))
        {
            return "--request-timeout-seconds requires an integer value.";
        }

        if (flags.Contains("--max-tokens"))
        {
            return "--max-tokens requires an integer value.";
        }

        if (flags.Contains("--image-max-bytes"))
        {
            return "--image-max-bytes requires an integer value.";
        }

        if (flags.Contains("--temperature"))
        {
            return "--temperature requires a numeric value.";
        }

        if (parsed.TryGetValue("--max-pages-per-request", out var maxPagesRaw) &&
            !int.TryParse(maxPagesRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return "--max-pages-per-request must be an integer.";
        }

        if (parsed.TryGetValue("--request-timeout-seconds", out var timeoutRaw) &&
            !int.TryParse(timeoutRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return "--request-timeout-seconds must be an integer.";
        }

        if (parsed.TryGetValue("--max-tokens", out var maxTokensRaw) &&
            !int.TryParse(maxTokensRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return "--max-tokens must be an integer.";
        }

        if (parsed.TryGetValue("--image-max-bytes", out var imageMaxBytesRaw) &&
            !int.TryParse(imageMaxBytesRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return "--image-max-bytes must be an integer.";
        }

        if (parsed.TryGetValue("--temperature", out var temperatureRaw) &&
            !double.TryParse(temperatureRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            return "--temperature must be a number.";
        }

        return null;
    }

    private static (Dictionary<string, string?> Parsed, HashSet<string> Flags, string? ParseError) ParseNamedArguments(string[] args)
    {
        var parsed = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < args.Length; index++)
        {
            var key = args[index];
            if (!key.StartsWith("--", StringComparison.Ordinal))
            {
                return (parsed, flags, $"Unknown argument: {key}");
            }

            if (index == args.Length - 1 || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                flags.Add(key);
                continue;
            }

            parsed[key] = args[index + 1];
            index++;
        }

        return (parsed, flags, null);
    }

    private static bool TryParsePipelineMode(string value, out PipelineMode pipelineMode)
    {
        switch (value.Trim().ToLowerInvariant())
        {
            case "native":
                pipelineMode = PipelineMode.Native;
                return true;
            default:
                pipelineMode = PipelineMode.Native;
                return false;
        }
    }
}
