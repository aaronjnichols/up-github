using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnifiedPlatform.Common.Services.TextExtraction;

var parseResult = CommandLineOptions.TryParse(args);
if (!parseResult.IsSuccess || parseResult.Value is null)
{
    Console.WriteLine(parseResult.Error);
    Console.WriteLine();
    Console.WriteLine(CommandLineOptions.UsageText);
    return 1;
}

var options = parseResult.Value;
Directory.CreateDirectory(options.OutputDirectory);

var parsedOutputPath = Path.Combine(options.OutputDirectory, "parsed_output.json");
var runsheetCsvPath = Path.Combine(options.OutputDirectory, "runsheet.csv");
var runsheetXlsxPath = Path.Combine(options.OutputDirectory, "runsheet.xlsx");
var overlaysDirectory = Path.Combine(options.OutputDirectory, "bbox_overlays");
var scriptsDirectory = Path.Combine(AppContext.BaseDirectory, "scripts");
var overlayScriptPath = Path.Combine(scriptsDirectory, "draw_field_bboxes.py");
var spreadsheetScriptPath = Path.Combine(scriptsDirectory, "export_runsheet_xlsx.py");
var isParsedJsonMode = !string.IsNullOrWhiteSpace(options.ParsedJsonPath);
var pythonPath = options.SkipPython ? null : PythonPathResolver.Resolve(options.PythonPath);
var pythonUnavailable = !options.SkipPython && string.IsNullOrWhiteSpace(pythonPath);
var canRunPython = !options.SkipPython && !pythonUnavailable;

TitleResearchExtractionResponse extractionResponse;
List<string> imagePaths;
var hasSampleErrors = false;
var overlayFailures = new List<string>();

if (isParsedJsonMode)
{
    Console.WriteLine($"Loading parsed output: {options.ParsedJsonPath}");
    var loadedParsed = LoadParsedOutput(options.ParsedJsonPath!);
    var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(loadedParsed);
    extractionResponse = normalized.Payload ?? loadedParsed;
    LogBboxWarnings("parsed_json", normalized.Warnings);
    await File.WriteAllTextAsync(parsedOutputPath, JsonSerializer.Serialize(extractionResponse, JsonOptions.Indented));
    imagePaths = ImageFileDiscovery.GetImageFiles(options.InputDirectory);
}
else
{
    if (string.IsNullOrWhiteSpace(options.InputDirectory))
    {
        Console.WriteLine("Missing required option: --input-dir");
        Console.WriteLine();
        Console.WriteLine(CommandLineOptions.UsageText);
        return 1;
    }

    if (!Directory.Exists(options.InputDirectory))
    {
        Console.WriteLine($"Input directory not found: {options.InputDirectory}");
        return 1;
    }

    imagePaths = ImageFileDiscovery.GetImageFiles(options.InputDirectory);
    if (imagePaths.Count == 0)
    {
        Console.WriteLine($"No supported image files found under: {options.InputDirectory}");
        return 1;
    }

    var samples = DocumentSampleBuilder.BuildSamples(imagePaths);
    if (samples.Count == 0)
    {
        Console.WriteLine($"No document samples found under: {options.InputDirectory}");
        return 1;
    }

    Console.WriteLine($"Discovered {samples.Count} document sample(s).");

    var defaultPromptsDirectory = Path.Combine(AppContext.BaseDirectory, TitleResearchContracts.PromptsDirectoryName);
    var systemPromptPath = string.IsNullOrWhiteSpace(options.SystemPromptPath)
        ? Path.Combine(defaultPromptsDirectory, TitleResearchContracts.DefaultSystemPromptFileName)
        : options.SystemPromptPath;
    var taskPromptPath = string.IsNullOrWhiteSpace(options.TaskPromptPath)
        ? Path.Combine(defaultPromptsDirectory, TitleResearchContracts.DefaultTaskPromptFileName)
        : options.TaskPromptPath;

    if (!File.Exists(systemPromptPath))
    {
        Console.WriteLine($"System prompt file not found: {systemPromptPath}");
        return 1;
    }

    if (!File.Exists(taskPromptPath))
    {
        Console.WriteLine($"Task prompt file not found: {taskPromptPath}");
        return 1;
    }

    var systemPrompt = File.ReadAllText(systemPromptPath);
    var taskPrompt = File.ReadAllText(taskPromptPath);
    var successfulSamplePayloads = new List<TitleResearchExtractionResponse>();

    foreach (var sample in samples)
    {
        Console.WriteLine($"Processing sample '{sample.SampleId}' with {sample.ImagePaths.Count} image(s)...");

        var safeSampleId = SampleIdUtilities.ToSafeFileName(sample.SampleId);
        var sampleParsedOutputPath = Path.Combine(options.OutputDirectory, $"sample_{safeSampleId}_parsed_output.json");
        var sampleRawResponsePath = Path.Combine(options.OutputDirectory, $"sample_{safeSampleId}_raw_response.txt");
        var sampleErrorPath = Path.Combine(options.OutputDirectory, $"sample_{safeSampleId}_errors.json");
        var sampleManifestPath = Path.Combine(options.OutputDirectory, $"sample_{safeSampleId}_image_manifest.json");
        var sampleRequestDiagnosticsPath = Path.Combine(options.OutputDirectory, $"sample_{safeSampleId}_request_diagnostics.json");

        var preparedImages = new List<PreparedImage>();
        var imagePreparationDiagnostics = new List<ImagePreparationDiagnostics>();
        string? preparationErrorType = null;
        string? preparationErrorMessage = null;

        foreach (var imagePath in sample.ImagePaths)
        {
            try
            {
                var prepared = ImageRequestPreparation.PrepareImageForRequest(
                    imagePath,
                    options.ImageOversizePolicy,
                    options.ImageOptimizationScope,
                    options.ImageMaxBytes);

                preparedImages.Add(prepared);
                imagePreparationDiagnostics.Add(prepared.Diagnostics);
            }
            catch (ImagePreparationError ex)
            {
                imagePreparationDiagnostics.Add(ex.Diagnostics);
                preparationErrorType = "input_too_large";
                preparationErrorMessage = ex.Message;
                break;
            }
            catch (Exception ex)
            {
                imagePreparationDiagnostics.Add(new ImagePreparationDiagnostics
                {
                    ImagePath = imagePath,
                    OriginalMimeType = MimeTypes.FromFilePath(imagePath),
                    OriginalBytes = 0,
                    EstimatedBase64Bytes = 0,
                    MaxBytes = options.ImageMaxBytes,
                    OversizePolicy = options.ImageOversizePolicy,
                    OptimizationScope = options.ImageOptimizationScope,
                    Disposition = "client_error",
                    ErrorReason = ex.Message
                });
                preparationErrorType = "client_error";
                preparationErrorMessage = ex.Message;
                break;
            }
        }

        SampleExtractionResult sampleResult;
        if (!string.IsNullOrWhiteSpace(preparationErrorType))
        {
            sampleResult = new SampleExtractionResult
            {
                IsFailure = true,
                ErrorType = preparationErrorType!,
                Error = preparationErrorMessage ?? "Image preparation failed.",
                ChunkErrors = [$"chunk_1:{preparationErrorType}:{preparationErrorMessage}"],
                RequestDiagnostics = new SampleRequestDiagnostics
                {
                    ChunkCount = 0,
                    Chunks = [],
                    ImagePreparation = imagePreparationDiagnostics
                }
            };
        }
        else
        {
            sampleResult = await ExtractSampleWithChunkingAsync(
                preparedImages,
                options,
                systemPrompt,
                taskPrompt);
            sampleResult = sampleResult with
            {
                RequestDiagnostics = sampleResult.RequestDiagnostics with
                {
                    ImagePreparation = imagePreparationDiagnostics
                }
            };
        }

        await File.WriteAllTextAsync(sampleRawResponsePath, sampleResult.RawResponseText);
        EnsureFileExists(sampleRawResponsePath, $"raw response for sample '{sample.SampleId}'");

        string parsedSampleJson;
        if (sampleResult.IsFailure || sampleResult.Response is null)
        {
            hasSampleErrors = true;
            parsedSampleJson = "{}";

            var errorPayload = new
            {
                error_type = sampleResult.ErrorType,
                error_message = sampleResult.Error,
                chunk_errors = sampleResult.ChunkErrors
            };
            await File.WriteAllTextAsync(sampleErrorPath, JsonSerializer.Serialize(errorPayload, JsonOptions.Indented));
            EnsureFileExists(sampleErrorPath, $"error payload for sample '{sample.SampleId}'");
        }
        else
        {
            var transformed = TitleResearchSampleTransformer.ApplyReceptionFromSampleId(sampleResult.Response, sample.SampleId);
            var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(transformed);
            transformed = normalized.Payload ?? transformed;

            if (normalized.Warnings.Count > 0)
            {
                LogBboxWarnings(sample.SampleId, normalized.Warnings);
            }

            sampleResult = sampleResult with
            {
                Response = transformed,
                RequestDiagnostics = sampleResult.RequestDiagnostics with
                {
                    BboxWarnings = normalized.Warnings.ToList()
                }
            };

            successfulSamplePayloads.Add(transformed);
            parsedSampleJson = JsonSerializer.Serialize(transformed, JsonOptions.Indented);

            if (sampleResult.ChunkErrors.Count > 0)
            {
                hasSampleErrors = true;
                var errorPayload = new
                {
                    error_type = sampleResult.ErrorType,
                    error_message = string.Join("; ", sampleResult.ChunkErrors),
                    chunk_errors = sampleResult.ChunkErrors
                };
                await File.WriteAllTextAsync(sampleErrorPath, JsonSerializer.Serialize(errorPayload, JsonOptions.Indented));
                EnsureFileExists(sampleErrorPath, $"error payload for sample '{sample.SampleId}'");
            }
        }

        await File.WriteAllTextAsync(sampleParsedOutputPath, parsedSampleJson);
        EnsureFileExists(sampleParsedOutputPath, $"parsed output for sample '{sample.SampleId}'");
        Console.WriteLine($"Wrote sample parsed output: {sampleParsedOutputPath}");

        await File.WriteAllTextAsync(sampleRequestDiagnosticsPath, JsonSerializer.Serialize(sampleResult.RequestDiagnostics, JsonOptions.Indented));
        EnsureFileExists(sampleRequestDiagnosticsPath, $"request diagnostics for sample '{sample.SampleId}'");

        if (ShouldHardFailForOversizeFailure(sampleResult, options))
        {
            Console.WriteLine($"Hard fail policy triggered for sample '{sample.SampleId}': {sampleResult.ErrorType}");
            return 1;
        }

        if (canRunPython)
        {
            var sampleOverlayDirectory = Path.Combine(overlaysDirectory, safeSampleId);
            await File.WriteAllTextAsync(sampleManifestPath, JsonSerializer.Serialize(sample.ImagePaths, JsonOptions.Indented));
            EnsureFileExists(sampleManifestPath, $"image manifest for sample '{sample.SampleId}'");

            var overlayResult = await PythonPostProcessor.RunAsync(
                pythonPath!,
                overlayScriptPath,
                [$"\"{sampleParsedOutputPath}\"", $"\"{sampleManifestPath}\"", "--out-dir", $"\"{sampleOverlayDirectory}\""]);

            if (overlayResult.ExitCode != 0)
            {
                overlayFailures.Add($"sample_{safeSampleId}: {overlayResult.StandardError}");
            }
        }
    }

    if (successfulSamplePayloads.Count == 0)
    {
        Console.WriteLine("Extraction failed: no successful document samples.");
        return 1;
    }

    extractionResponse = TitleResearchAggregateBuilder.Build(successfulSamplePayloads);
    await File.WriteAllTextAsync(parsedOutputPath, JsonSerializer.Serialize(extractionResponse, JsonOptions.Indented));
}

await RunsheetCsvExporter.WriteAsync(runsheetCsvPath, extractionResponse);
Console.WriteLine($"Wrote parsed output: {parsedOutputPath}");
Console.WriteLine($"Wrote runsheet csv: {runsheetCsvPath}");

var shouldFailForSampleErrors = options.FailOnChunkError && hasSampleErrors;

if (options.SkipPython)
{
    Console.WriteLine("Skipping python post-processing because --skip-python was provided.");
    return shouldFailForSampleErrors ? 1 : 0;
}

if (pythonUnavailable)
{
    Console.WriteLine("Python executable was not found. Parsed JSON and CSV were generated.");
    if (options.FailOnPostProcessError || shouldFailForSampleErrors)
    {
        return 1;
    }

    return 0;
}

if (isParsedJsonMode)
{
    var imageManifestPath = Path.Combine(options.OutputDirectory, "image_manifest.json");
    await File.WriteAllTextAsync(imageManifestPath, JsonSerializer.Serialize(imagePaths, JsonOptions.Indented));
    EnsureFileExists(imageManifestPath, "image manifest");

    var overlayResult = await PythonPostProcessor.RunAsync(
        pythonPath!,
        overlayScriptPath,
        [$"\"{parsedOutputPath}\"", $"\"{imageManifestPath}\"", "--out-dir", $"\"{overlaysDirectory}\""]);

    if (overlayResult.ExitCode != 0)
    {
        overlayFailures.Add(overlayResult.StandardError);
    }
}

if (overlayFailures.Count == 0)
{
    Console.WriteLine($"Wrote overlays: {overlaysDirectory}");
}
else
{
    Console.WriteLine("Overlay generation failed for one or more samples.");
    foreach (var failure in overlayFailures)
    {
        Console.WriteLine(failure);
    }
}

var spreadsheetResult = await PythonPostProcessor.RunAsync(
    pythonPath!,
    spreadsheetScriptPath,
    [$"\"{parsedOutputPath}\"", $"\"{runsheetXlsxPath}\""]);

if (spreadsheetResult.ExitCode == 0)
{
    Console.WriteLine($"Wrote runsheet xlsx: {runsheetXlsxPath}");
}
else
{
    Console.WriteLine("Spreadsheet generation failed.");
    Console.WriteLine(spreadsheetResult.StandardError);
}

var postProcessFailed = overlayFailures.Count > 0 || spreadsheetResult.ExitCode != 0;
if (shouldFailForSampleErrors || (options.FailOnPostProcessError && postProcessFailed))
{
    return 1;
}

return 0;

static void EnsureFileExists(string path, string description)
{
    if (File.Exists(path))
    {
        return;
    }

    throw new IOException($"Expected {description} to exist at '{path}', but the file was not found.");
}

static void LogBboxWarnings(string sampleId, IReadOnlyList<string> warnings)
{
    if (warnings.Count == 0)
    {
        return;
    }

    var preview = string.Join("; ", warnings.Take(3));
    if (warnings.Count > 3)
    {
        preview += "; ...";
    }

    Console.WriteLine($"[bbox_postprocess] sample {sampleId}: {preview}");
}

static TitleResearchExtractionResponse LoadParsedOutput(string parsedJsonPath)
{
    var content = File.ReadAllText(parsedJsonPath);
    var parsed = JsonSerializer.Deserialize<TitleResearchExtractionResponse>(content, JsonOptions.Default);

    if (parsed is null)
    {
        throw new InvalidOperationException($"Failed to deserialize parsed output: {parsedJsonPath}");
    }

    return parsed;
}

static async Task<SampleExtractionResult> ExtractSampleWithChunkingAsync(
    IReadOnlyList<PreparedImage> preparedImages,
    CommandLineOptions options,
    string systemPrompt,
    string taskPrompt)
{
    var textExtractor = new TextExtractor();
    var chunkPayloads = new List<TitleResearchExtractionResponse>();
    var successfulChunkPageOffsets = new List<int>();
    var chunkErrors = new List<string>();
    var rawChunkResponses = new StringBuilder();

    var chunks = Chunk(preparedImages, options.MaxPagesPerRequest);
    var chunkPageOffsets = ChunkPageOffsets(chunks);
    var chunkDiagnostics = new List<ChunkRequestDiagnostics>();

    for (var chunkIndex = 0; chunkIndex < chunks.Count; chunkIndex++)
    {
        var chunk = chunks[chunkIndex];
        var chunkImages = chunk.Select(item => item.Image).ToList();

        Console.WriteLine($"Running model request for chunk {chunkIndex + 1}/{chunks.Count} with {chunk.Count} image(s)...");
        var response = await textExtractor.ExtractTextWithMetadata<TitleResearchExtractionResponse>(new TextExtractionOptions
        {
            Url = options.Url,
            ApiKey = options.ApiKey,
            ModelId = options.ModelId,
            RequestTimeoutSeconds = options.RequestTimeoutSeconds,
            SystemPrompt = systemPrompt,
            UserPrompt = taskPrompt,
            OutputJsonSchema = TitleResearchContracts.OutputJsonSchema,
            Images = chunkImages
        });

        if (rawChunkResponses.Length > 0)
        {
            rawChunkResponses.AppendLine().AppendLine();
        }

        rawChunkResponses.AppendLine($"--- chunk_{chunkIndex + 1} ---");

        string? chunkErrorType = null;
        string? chunkErrorMessage = null;
        if (response.IsFailure)
        {
            chunkErrorType = NormalizeErrorType(response.Error.Code, response.Error.Description);
            chunkErrorMessage = response.Error.Description;
            chunkErrors.Add($"chunk_{chunkIndex + 1}:{chunkErrorType}:{chunkErrorMessage}");
        }
        else
        {
            rawChunkResponses.Append(response.Value.RawResponseText);
            chunkPayloads.Add(response.Value.Parsed);
            successfulChunkPageOffsets.Add(chunkPageOffsets[chunkIndex]);
        }

        chunkDiagnostics.Add(new ChunkRequestDiagnostics
        {
            ChunkIndex = chunkIndex + 1,
            PageOffset = chunkPageOffsets[chunkIndex],
            ImagePaths = chunk.Select(item => item.ImagePath).ToList(),
            RequestDiagnostics = chunk.Select(item => item.Diagnostics).ToList(),
            ErrorType = chunkErrorType,
            ErrorMessage = chunkErrorMessage
        });
    }

    if (chunkPayloads.Count == 0)
    {
        return new SampleExtractionResult
        {
            IsFailure = true,
            ErrorType = chunkErrors.Count == 0 ? "chunk_error" : "chunk_error",
            Error = chunkErrors.Count == 0 ? "No successful chunk responses." : string.Join("; ", chunkErrors),
            ChunkErrors = chunkErrors,
            RawResponseText = rawChunkResponses.ToString(),
            RequestDiagnostics = new SampleRequestDiagnostics
            {
                ChunkCount = chunks.Count,
                Chunks = chunkDiagnostics
            }
        };
    }

    var merged = TitleResearchChunkMerger.MergeChunkPayloads(chunkPayloads, successfulChunkPageOffsets);
    return new SampleExtractionResult
    {
        ErrorType = chunkErrors.Count == 0 ? null : "chunk_error",
        Response = merged,
        ChunkErrors = chunkErrors,
        RawResponseText = rawChunkResponses.ToString(),
        RequestDiagnostics = new SampleRequestDiagnostics
        {
            ChunkCount = chunks.Count,
            Chunks = chunkDiagnostics
        }
    };
}

static List<IReadOnlyList<PreparedImage>> Chunk(IReadOnlyList<PreparedImage> images, int size)
{
    var chunks = new List<IReadOnlyList<PreparedImage>>();
    for (var index = 0; index < images.Count; index += size)
    {
        chunks.Add(images.Skip(index).Take(size).ToList());
    }

    return chunks;
}

static List<int> ChunkPageOffsets(IReadOnlyList<IReadOnlyList<PreparedImage>> chunks)
{
    var offsets = new List<int>(chunks.Count);
    var running = 0;
    foreach (var chunk in chunks)
    {
        offsets.Add(running);
        running += chunk.Count;
    }

    return offsets;
}

static string NormalizeErrorType(string? errorCode, string? description)
{
    var normalized = (errorCode ?? string.Empty).Trim().ToLowerInvariant();
    if (normalized is "input_too_large" or "client_error" or "network_error" or "provider_error" or "parse_error" or "chunk_error")
    {
        return normalized;
    }

    if (ImageRequestPreparation.IsInputTooLargeErrorText(description ?? string.Empty))
    {
        return "input_too_large";
    }

    return normalized switch
    {
        "validation" => "client_error",
        "internal" => "provider_error",
        _ => "provider_error"
    };
}

static bool ShouldHardFailForOversizeFailure(SampleExtractionResult sampleResult, CommandLineOptions options)
{
    if (!sampleResult.IsFailure || options.ImageOversizePolicy != ImageRequestPreparationPolicies.HardFailRun)
    {
        return false;
    }

    if (string.Equals(sampleResult.ErrorType, "input_too_large", StringComparison.OrdinalIgnoreCase))
    {
        return true;
    }

    return sampleResult.ChunkErrors.Any(error =>
        error.Contains(":input_too_large:", StringComparison.OrdinalIgnoreCase));
}

internal sealed record SampleExtractionResult
{
    public bool IsFailure { get; init; }
    public string? ErrorType { get; init; }
    public string Error { get; init; } = string.Empty;
    public TitleResearchExtractionResponse? Response { get; init; }
    public List<string> ChunkErrors { get; init; } = [];
    public string RawResponseText { get; init; } = string.Empty;
    public SampleRequestDiagnostics RequestDiagnostics { get; init; } = new();
}

internal sealed record SampleRequestDiagnostics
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

internal sealed record ChunkRequestDiagnostics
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
