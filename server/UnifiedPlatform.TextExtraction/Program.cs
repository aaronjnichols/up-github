using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using UnifiedPlatform.Common.Services.TextExtraction;
using UnifiedPlatform.TextExtraction.Core;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;
using UnifiedPlatform.TextExtraction.Core.Services;

var defaultPipelineMode = ResolveDefaultPipelineMode();
var parseResult = CommandLineOptions.TryParse(args, defaultPipelineMode);
if (!parseResult.IsSuccess || parseResult.Value is null)
{
    Console.WriteLine(parseResult.Error);
    Console.WriteLine();
    Console.WriteLine(CommandLineOptions.UsageText);
    return 1;
}

var options = parseResult.Value;

if (options.IsPdfTriage)
{
    return await RunPdfTriageAsync(options);
}

if (options.PipelineMode == PipelineMode.Native)
{
    return await RunNativePipelineAsync(options);
}

if (options.PipelineMode == PipelineMode.Dual)
{
    return await RunDualPipelineAsync(options);
}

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

var extractionResponse = new TitleResearchExtractionResponse();
List<string> imagePaths;
var hasSampleErrors = false;
var overlayFailures = new List<string>();

if (isParsedJsonMode)
{
    var parsedModeResult = await RunParsedJsonModeAsync(options, parsedOutputPath);
    extractionResponse = parsedModeResult.ExtractionResponse;
    imagePaths = parsedModeResult.ImagePaths;
}
else
{
    var extractionModeResult = await RunExtractionModeAsync(
        options,
        parsedOutputPath,
        overlaysDirectory,
        overlayScriptPath,
        canRunPython,
        pythonPath);

    if (extractionModeResult.IsFailure || extractionModeResult.ExtractionResponse is null)
    {
        return 1;
    }

    extractionResponse = extractionModeResult.ExtractionResponse;
    imagePaths = extractionModeResult.ImagePaths;
    hasSampleErrors = extractionModeResult.HasSampleErrors;
    overlayFailures = extractionModeResult.OverlayFailures;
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
    var overlayFailure = await RunParsedJsonOverlayAsync(
        options.OutputDirectory,
        parsedOutputPath,
        overlaysDirectory,
        overlayScriptPath,
        pythonPath!,
        imagePaths);

    if (!string.IsNullOrWhiteSpace(overlayFailure))
    {
        overlayFailures.Add(overlayFailure);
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

static async Task<ParsedJsonModeResult> RunParsedJsonModeAsync(CommandLineOptions options, string parsedOutputPath)
{
    Console.WriteLine($"Loading parsed output: {options.ParsedJsonPath}");
    var loadedParsed = LoadParsedOutput(options.ParsedJsonPath!);
    var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(loadedParsed);
    var extractionResponse = normalized.Payload ?? loadedParsed;
    LogBboxWarnings("parsed_json", normalized.Warnings);
    await WriteJsonFileAsync(parsedOutputPath, extractionResponse, "parsed output");

    var imagePaths = ImageFileDiscovery.GetImageFiles(options.InputDirectory);
    return new ParsedJsonModeResult(extractionResponse, imagePaths);
}

static async Task<ExtractionModeResult> RunExtractionModeAsync(
    CommandLineOptions options,
    string parsedOutputPath,
    string overlaysDirectory,
    string overlayScriptPath,
    bool canRunPython,
    string? pythonPath)
{
    if (string.IsNullOrWhiteSpace(options.InputDirectory))
    {
        Console.WriteLine("Missing required option: --input-dir");
        Console.WriteLine();
        Console.WriteLine(CommandLineOptions.UsageText);
        return ExtractionModeResult.Failure;
    }

    if (!Directory.Exists(options.InputDirectory))
    {
        Console.WriteLine($"Input directory not found: {options.InputDirectory}");
        return ExtractionModeResult.Failure;
    }

    var imagePaths = ImageFileDiscovery.GetImageFiles(options.InputDirectory);
    if (imagePaths.Count == 0)
    {
        Console.WriteLine($"No supported image files found under: {options.InputDirectory}");
        return ExtractionModeResult.Failure;
    }

    var samples = DocumentSampleBuilder.BuildSamples(imagePaths);
    if (samples.Count == 0)
    {
        Console.WriteLine($"No document samples found under: {options.InputDirectory}");
        return ExtractionModeResult.Failure;
    }

    Console.WriteLine($"Discovered {samples.Count} document sample(s).");

    var prompts = ResolvePromptPaths(options);
    if (!File.Exists(prompts.SystemPromptPath))
    {
        Console.WriteLine($"System prompt file not found: {prompts.SystemPromptPath}");
        return ExtractionModeResult.Failure;
    }

    if (!File.Exists(prompts.TaskPromptPath))
    {
        Console.WriteLine($"Task prompt file not found: {prompts.TaskPromptPath}");
        return ExtractionModeResult.Failure;
    }

    var systemPrompt = File.ReadAllText(prompts.SystemPromptPath);
    var taskPrompt = File.ReadAllText(prompts.TaskPromptPath);
    var successfulSamplePayloads = new List<TitleResearchExtractionResponse>();
    var hasSampleErrors = false;
    var overlayFailures = new List<string>();

    foreach (var sample in samples)
    {
        Console.WriteLine($"Processing sample '{sample.SampleId}' with {sample.ImagePaths.Count} image(s)...");

        var samplePaths = SampleFilePaths.Create(options.OutputDirectory, sample.SampleId);
        var sampleResult = await ExecuteSampleExtractionAsync(sample, options, systemPrompt, taskPrompt);

        await WriteTextFileAsync(
            samplePaths.RawResponsePath,
            sampleResult.RawResponseText,
            $"raw response for sample '{sample.SampleId}'");

        var parsedSampleJson = "{}";
        if (sampleResult.IsFailure || sampleResult.Response is null)
        {
            hasSampleErrors = true;
            await WriteSampleErrorPayloadAsync(
                samplePaths.ErrorPath,
                sample.SampleId,
                sampleResult.ErrorType,
                sampleResult.Error,
                sampleResult.ChunkErrors);
        }
        else
        {
            var transformed = ApplySampleTransformations(sampleResult, sample.SampleId);
            sampleResult = transformed.SampleResult;
            successfulSamplePayloads.Add(transformed.Payload);
            parsedSampleJson = JsonSerializer.Serialize(transformed.Payload, JsonOptions.Indented);

            if (sampleResult.ChunkErrors.Count > 0)
            {
                hasSampleErrors = true;
                await WriteSampleErrorPayloadAsync(
                    samplePaths.ErrorPath,
                    sample.SampleId,
                    sampleResult.ErrorType,
                    string.Join("; ", sampleResult.ChunkErrors),
                    sampleResult.ChunkErrors);
            }
        }

        await WriteTextFileAsync(
            samplePaths.ParsedOutputPath,
            parsedSampleJson,
            $"parsed output for sample '{sample.SampleId}'");
        Console.WriteLine($"Wrote sample parsed output: {samplePaths.ParsedOutputPath}");

        await WriteJsonFileAsync(
            samplePaths.RequestDiagnosticsPath,
            sampleResult.RequestDiagnostics,
            $"request diagnostics for sample '{sample.SampleId}'");

        if (ShouldHardFailForOversizeFailure(sampleResult, options))
        {
            Console.WriteLine($"Hard fail policy triggered for sample '{sample.SampleId}': {sampleResult.ErrorType}");
            return ExtractionModeResult.Failure;
        }

        if (canRunPython)
        {
            var overlayFailure = await RunSampleOverlayAsync(
                pythonPath!,
                overlayScriptPath,
                overlaysDirectory,
                sample,
                samplePaths);

            if (!string.IsNullOrWhiteSpace(overlayFailure))
            {
                overlayFailures.Add(overlayFailure);
            }
        }
    }

    if (successfulSamplePayloads.Count == 0)
    {
        Console.WriteLine("Extraction failed: no successful document samples.");
        return ExtractionModeResult.Failure;
    }

    var extractionResponse = TitleResearchAggregateBuilder.Build(successfulSamplePayloads);
    await WriteJsonFileAsync(parsedOutputPath, extractionResponse, "parsed output");

    return new ExtractionModeResult
    {
        ExtractionResponse = extractionResponse,
        ImagePaths = imagePaths,
        HasSampleErrors = hasSampleErrors,
        OverlayFailures = overlayFailures
    };
}

static PromptPaths ResolvePromptPaths(CommandLineOptions options)
{
    var defaultPromptsDirectory = Path.Combine(AppContext.BaseDirectory, TitleResearchContracts.PromptsDirectoryName);
    var systemPromptPath = string.IsNullOrWhiteSpace(options.SystemPromptPath)
        ? Path.Combine(defaultPromptsDirectory, TitleResearchContracts.DefaultSystemPromptFileName)
        : options.SystemPromptPath;
    var taskPromptPath = string.IsNullOrWhiteSpace(options.TaskPromptPath)
        ? Path.Combine(defaultPromptsDirectory, TitleResearchContracts.DefaultTaskPromptFileName)
        : options.TaskPromptPath;

    return new PromptPaths(systemPromptPath, taskPromptPath);
}

static async Task<SampleExtractionResult> ExecuteSampleExtractionAsync(
    DocumentSample sample,
    CommandLineOptions options,
    string systemPrompt,
    string taskPrompt)
{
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

    if (!string.IsNullOrWhiteSpace(preparationErrorType))
    {
        return CreateImagePreparationFailureResult(
            preparationErrorType!,
            preparationErrorMessage,
            imagePreparationDiagnostics);
    }

    var sampleResult = await ExtractSampleWithChunkingAsync(
        preparedImages,
        options,
        systemPrompt,
        taskPrompt);

    return sampleResult with
    {
        RequestDiagnostics = sampleResult.RequestDiagnostics with
        {
            ImagePreparation = imagePreparationDiagnostics
        }
    };
}

static SampleExtractionResult CreateImagePreparationFailureResult(
    string errorType,
    string? errorMessage,
    List<ImagePreparationDiagnostics> imagePreparationDiagnostics)
{
    var message = errorMessage ?? "Image preparation failed.";
    return new SampleExtractionResult
    {
        IsFailure = true,
        ErrorType = errorType,
        Error = message,
        ChunkErrors = [$"chunk_1:{errorType}:{message}"],
        RequestDiagnostics = new SampleRequestDiagnostics
        {
            ChunkCount = 0,
            Chunks = [],
            ImagePreparation = imagePreparationDiagnostics
        }
    };
}

static (SampleExtractionResult SampleResult, TitleResearchExtractionResponse Payload) ApplySampleTransformations(
    SampleExtractionResult sampleResult,
    string sampleId)
{
    var transformed = TitleResearchSampleTransformer.ApplyReceptionFromSampleId(sampleResult.Response!, sampleId);
    var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(transformed);
    transformed = normalized.Payload ?? transformed;

    if (normalized.Warnings.Count > 0)
    {
        LogBboxWarnings(sampleId, normalized.Warnings);
    }

    return (
        sampleResult with
        {
            Response = transformed,
            RequestDiagnostics = sampleResult.RequestDiagnostics with
            {
                BboxWarnings = normalized.Warnings.ToList()
            }
        },
        transformed);
}

static async Task WriteSampleErrorPayloadAsync(
    string path,
    string sampleId,
    string? errorType,
    string errorMessage,
    IReadOnlyList<string> chunkErrors)
{
    var errorPayload = new
    {
        error_type = errorType,
        error_message = errorMessage,
        chunk_errors = chunkErrors
    };

    await WriteJsonFileAsync(path, errorPayload, $"error payload for sample '{sampleId}'");
}

static async Task<string?> RunSampleOverlayAsync(
    string pythonPath,
    string overlayScriptPath,
    string overlaysDirectory,
    DocumentSample sample,
    SampleFilePaths samplePaths)
{
    var sampleOverlayDirectory = Path.Combine(overlaysDirectory, samplePaths.SafeSampleId);
    await WriteJsonFileAsync(
        samplePaths.ManifestPath,
        sample.ImagePaths,
        $"image manifest for sample '{sample.SampleId}'");

    var overlayResult = await PythonPostProcessor.RunAsync(
        pythonPath,
        overlayScriptPath,
        [$"\"{samplePaths.ParsedOutputPath}\"", $"\"{samplePaths.ManifestPath}\"", "--out-dir", $"\"{sampleOverlayDirectory}\""]);

    return overlayResult.ExitCode == 0
        ? null
        : $"sample_{samplePaths.SafeSampleId}: {overlayResult.StandardError}";
}

static async Task<string?> RunParsedJsonOverlayAsync(
    string outputDirectory,
    string parsedOutputPath,
    string overlaysDirectory,
    string overlayScriptPath,
    string pythonPath,
    IReadOnlyList<string> imagePaths)
{
    var imageManifestPath = Path.Combine(outputDirectory, "image_manifest.json");
    await WriteJsonFileAsync(imageManifestPath, imagePaths, "image manifest");

    var overlayResult = await PythonPostProcessor.RunAsync(
        pythonPath,
        overlayScriptPath,
        [$"\"{parsedOutputPath}\"", $"\"{imageManifestPath}\"", "--out-dir", $"\"{overlaysDirectory}\""]);

    return overlayResult.ExitCode == 0 ? null : overlayResult.StandardError;
}

static async Task WriteJsonFileAsync<T>(string path, T payload, string description)
{
    await File.WriteAllTextAsync(path, JsonSerializer.Serialize(payload, JsonOptions.Indented));
    EnsureFileExists(path, description);
}

static async Task WriteTextFileAsync(string path, string content, string description)
{
    await File.WriteAllTextAsync(path, content);
    EnsureFileExists(path, description);
}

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
            ErrorType = "chunk_error",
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

static PipelineMode ResolveDefaultPipelineMode()
{
    var appSettingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    if (!File.Exists(appSettingsPath))
    {
        return PipelineMode.Legacy;
    }

    try
    {
        using var document = JsonDocument.Parse(File.ReadAllText(appSettingsPath));
        if (!document.RootElement.TryGetProperty("TextExtraction", out var textExtractionSection))
        {
            return PipelineMode.Legacy;
        }

        if (!textExtractionSection.TryGetProperty("UseNativePipeline", out var useNativeValue))
        {
            return PipelineMode.Legacy;
        }

        if (useNativeValue.ValueKind == JsonValueKind.True)
        {
            return PipelineMode.Native;
        }
    }
    catch
    {
        // Ignore invalid local appsettings in CLI mode and keep legacy default.
    }

    return PipelineMode.Legacy;
}

static async Task<int> RunPdfTriageAsync(CommandLineOptions options)
{
    if (options.PdfTriage is null)
    {
        Console.WriteLine("Missing pdf-triage options.");
        return 1;
    }

    var services = new ServiceCollection();
    services.AddTextExtractionCore();

    using var serviceProvider = services.BuildServiceProvider();
    var triageService = serviceProvider.GetRequiredService<IPdfTriageService>();

    PdfTriageResult result;
    try
    {
        result = await triageService.RunAsync(options.PdfTriage);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"pdf-triage failed: {ex.Message}");
        return 1;
    }

    foreach (var sample in result.Samples)
    {
        Console.WriteLine($"{sample.FileName} -> {sample.Label}  (avg {sample.AverageCharactersPerPage:F1} chars/page, threshold={options.PdfTriage.Threshold})");
    }

    Console.WriteLine();
    Console.WriteLine($"Done: {result.DigitalCount} digital, {result.ScannedCount} scanned/handwritten");
    return 0;
}

static async Task<int> RunNativePipelineAsync(CommandLineOptions options)
{
    if (options.SkipPython || !string.IsNullOrWhiteSpace(options.PythonPath))
    {
        Console.WriteLine("Native pipeline selected: python-related flags are accepted but ignored.");
    }

    var runOptions = options.ToRunOptions();
    var result = await ExecuteNativePipelineAsync(runOptions);

    if (!string.IsNullOrWhiteSpace(result.ParsedOutputPath))
    {
        Console.WriteLine($"Wrote parsed output: {result.ParsedOutputPath}");
    }

    if (!string.IsNullOrWhiteSpace(result.RunsheetCsvPath))
    {
        Console.WriteLine($"Wrote runsheet csv: {result.RunsheetCsvPath}");
    }

    if (!string.IsNullOrWhiteSpace(result.RunsheetXlsxPath))
    {
        Console.WriteLine($"Wrote runsheet xlsx: {result.RunsheetXlsxPath}");
    }

    if (result.OverlayFailures.Count == 0)
    {
        if (!string.IsNullOrWhiteSpace(result.OverlaysDirectory))
        {
            Console.WriteLine($"Wrote overlays: {result.OverlaysDirectory}");
        }
    }
    else
    {
        Console.WriteLine("Overlay generation failed for one or more samples.");
        foreach (var failure in result.OverlayFailures)
        {
            Console.WriteLine(failure);
        }
    }

    if (result.IsFailure)
    {
        Console.WriteLine(result.FailureReason ?? "Native pipeline failed.");
        return 1;
    }

    return 0;
}

static async Task<int> RunDualPipelineAsync(CommandLineOptions options)
{
    var dualRoot = Path.Combine(options.OutputDirectory, "dual_run");
    var legacyOutputDirectory = Path.Combine(dualRoot, "legacy");
    var nativeOutputDirectory = Path.Combine(dualRoot, "native");

    Directory.CreateDirectory(legacyOutputDirectory);
    Directory.CreateDirectory(nativeOutputDirectory);

    Console.WriteLine("Running legacy pipeline...");
    var legacyExitCode = await RunLegacySubprocessAsync(options, legacyOutputDirectory);

    Console.WriteLine("Running native pipeline...");
    var nativeRunOptions = options.ToRunOptions() with { OutputDirectory = nativeOutputDirectory };
    var nativeResult = await ExecuteNativePipelineAsync(nativeRunOptions);
    var nativeExitCode = nativeResult.IsFailure ? 1 : 0;

    Console.WriteLine("Comparing dual-run artifacts...");
    var summary = await DualRunDiffService.CompareAsync(legacyOutputDirectory, nativeOutputDirectory, options.OutputDirectory);
    Console.WriteLine($"Dual-run diff summary: {Path.Combine(options.OutputDirectory, "dual_run_diff_summary.json")}");

    CopyDirectoryContents(nativeOutputDirectory, options.OutputDirectory);

    if (legacyExitCode == 0 && nativeExitCode == 0 && summary.Pass)
    {
        return 0;
    }

    return 1;
}

static async Task<TextExtractionPipelineResult> ExecuteNativePipelineAsync(TextExtractionRunOptions runOptions)
{
    var services = new ServiceCollection();
    services.AddTextExtractionCore();

    using var serviceProvider = services.BuildServiceProvider();
    var pipeline = serviceProvider.GetRequiredService<ITextExtractionPipeline>();
    return await pipeline.RunAsync(runOptions);
}

static async Task<int> RunLegacySubprocessAsync(CommandLineOptions options, string outputDirectory)
{
    var processPath = Environment.ProcessPath;
    if (string.IsNullOrWhiteSpace(processPath))
    {
        Console.WriteLine("Unable to resolve current process path for legacy dual-run.");
        return 1;
    }

    var args = BuildLegacyArgumentList(options, outputDirectory);
    using var process = new Process
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = processPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        }
    };

    foreach (var arg in args)
    {
        process.StartInfo.ArgumentList.Add(arg);
    }

    process.OutputDataReceived += (_, eventArgs) =>
    {
        if (!string.IsNullOrWhiteSpace(eventArgs.Data))
        {
            Console.WriteLine(eventArgs.Data);
        }
    };

    process.ErrorDataReceived += (_, eventArgs) =>
    {
        if (!string.IsNullOrWhiteSpace(eventArgs.Data))
        {
            Console.WriteLine(eventArgs.Data);
        }
    };

    process.Start();
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    await process.WaitForExitAsync();
    return process.ExitCode;
}

static List<string> BuildLegacyArgumentList(CommandLineOptions options, string outputDirectory)
{
    var arguments = new List<string>();

    if (!string.IsNullOrWhiteSpace(options.InputDirectory))
    {
        arguments.Add("--input-dir");
        arguments.Add(options.InputDirectory);
    }

    arguments.Add("--output-dir");
    arguments.Add(outputDirectory);

    arguments.Add("--url");
    arguments.Add(options.Url);

    arguments.Add("--model");
    arguments.Add(options.ModelId);

    arguments.Add("--api-key");
    arguments.Add(options.ApiKey);

    arguments.Add("--adapter");
    arguments.Add(options.Adapter);

    arguments.Add("--response-format");
    arguments.Add(options.ResponseFormat);

    if (!string.IsNullOrWhiteSpace(options.ReasoningEffort))
    {
        arguments.Add("--reasoning-effort");
        arguments.Add(options.ReasoningEffort!);
    }

    arguments.Add("--merge-strategy");
    arguments.Add(options.MergeStrategy);

    arguments.Add("--max-pages-per-request");
    arguments.Add(options.MaxPagesPerRequest.ToString());

    arguments.Add("--request-timeout-seconds");
    arguments.Add(options.RequestTimeoutSeconds.ToString());

    arguments.Add("--image-oversize-policy");
    arguments.Add(options.ImageOversizePolicy);

    arguments.Add("--image-optimization-scope");
    arguments.Add(options.ImageOptimizationScope);

    arguments.Add("--image-max-bytes");
    arguments.Add(options.ImageMaxBytes.ToString());

    if (!string.IsNullOrWhiteSpace(options.SystemPromptPath))
    {
        arguments.Add("--system-prompt-file");
        arguments.Add(options.SystemPromptPath!);
    }

    if (!string.IsNullOrWhiteSpace(options.TaskPromptPath))
    {
        arguments.Add("--task-prompt-file");
        arguments.Add(options.TaskPromptPath!);
    }

    if (!string.IsNullOrWhiteSpace(options.ParsedJsonPath))
    {
        arguments.Add("--parsed-json");
        arguments.Add(options.ParsedJsonPath!);
    }

    if (!string.IsNullOrWhiteSpace(options.PythonPath))
    {
        arguments.Add("--python-path");
        arguments.Add(options.PythonPath!);
    }

    if (options.FailOnChunkError)
    {
        arguments.Add("--fail-on-chunk-error");
    }

    if (options.SkipPython)
    {
        arguments.Add("--skip-python");
    }

    if (options.FailOnPostProcessError)
    {
        arguments.Add("--fail-on-postprocess-error");
    }

    arguments.Add("--pipeline");
    arguments.Add("legacy");

    return arguments;
}

static void CopyDirectoryContents(string sourceDirectory, string destinationDirectory)
{
    if (!Directory.Exists(sourceDirectory))
    {
        return;
    }

    foreach (var filePath in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
    {
        var relativePath = Path.GetRelativePath(sourceDirectory, filePath);
        var destinationPath = Path.Combine(destinationDirectory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        File.Copy(filePath, destinationPath, overwrite: true);
    }
}

internal sealed record ParsedJsonModeResult(TitleResearchExtractionResponse ExtractionResponse, List<string> ImagePaths);

internal sealed record PromptPaths(string SystemPromptPath, string TaskPromptPath);

internal sealed record SampleFilePaths(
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

internal sealed record ExtractionModeResult
{
    public static ExtractionModeResult Failure { get; } = new()
    {
        IsFailure = true
    };

    public bool IsFailure { get; init; }
    public TitleResearchExtractionResponse? ExtractionResponse { get; init; }
    public List<string> ImagePaths { get; init; } = [];
    public bool HasSampleErrors { get; init; }
    public List<string> OverlayFailures { get; init; } = [];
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
