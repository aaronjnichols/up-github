using System.Text;
using System.Text.Json;
using UnifiedPlatform.Common.Services.TextExtraction;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Adapters;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Services;

public sealed class TextExtractionPipeline(
    IAdapterRegistry adapterRegistry,
    IBboxOverlayRenderer overlayRenderer,
    IRunsheetExporter runsheetExporter) : ITextExtractionPipeline
{
    private readonly IAdapterRegistry _adapterRegistry = adapterRegistry;
    private readonly IBboxOverlayRenderer _overlayRenderer = overlayRenderer;
    private readonly IRunsheetExporter _runsheetExporter = runsheetExporter;

    public async Task<TextExtractionPipelineResult> RunAsync(TextExtractionRunOptions options, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(options.OutputDirectory);

        var parsedOutputPath = Path.Combine(options.OutputDirectory, "parsed_output.json");
        var runsheetCsvPath = Path.Combine(options.OutputDirectory, "runsheet.csv");
        var runsheetXlsxPath = Path.Combine(options.OutputDirectory, "runsheet.xlsx");
        var overlaysDirectory = Path.Combine(options.OutputDirectory, "bbox_overlays");

        TitleResearchExtractionResponse extractionResponse;
        List<string> imagePaths;
        var hasSampleErrors = false;
        var overlayFailures = new List<string>();

        var isParsedJsonMode = !string.IsNullOrWhiteSpace(options.ParsedJsonPath);
        if (isParsedJsonMode)
        {
            var parsedModeResult = await RunParsedJsonModeAsync(options, parsedOutputPath, cancellationToken);
            if (parsedModeResult.IsFailure || parsedModeResult.ExtractionResponse is null)
            {
                return TextExtractionPipelineResult.Failure(parsedModeResult.FailureReason ?? "Parsed JSON mode failed.");
            }

            extractionResponse = parsedModeResult.ExtractionResponse;
            imagePaths = parsedModeResult.ImagePaths;
        }
        else
        {
            var extractionModeResult = await RunExtractionModeAsync(options, parsedOutputPath, overlaysDirectory, cancellationToken);
            if (extractionModeResult.IsFailure || extractionModeResult.ExtractionResponse is null)
            {
                return TextExtractionPipelineResult.Failure(extractionModeResult.FailureReason ?? "Extraction mode failed.");
            }

            extractionResponse = extractionModeResult.ExtractionResponse;
            imagePaths = extractionModeResult.ImagePaths;
            hasSampleErrors = extractionModeResult.HasSampleErrors;
            overlayFailures = extractionModeResult.OverlayFailures;
        }

        await _runsheetExporter.WriteCsvAsync(runsheetCsvPath, extractionResponse, cancellationToken);

        if (options.WriteXlsx)
        {
            try
            {
                await _runsheetExporter.WriteXlsxAsync(runsheetXlsxPath, extractionResponse, cancellationToken);
            }
            catch (Exception ex)
            {
                overlayFailures.Add($"xlsx: {ex.Message}");
            }
        }

        if (options.WriteOverlays && isParsedJsonMode)
        {
            var imageManifestPath = Path.Combine(options.OutputDirectory, "image_manifest.json");
            await WriteJsonFileAsync(imageManifestPath, imagePaths, "image manifest", cancellationToken);

            var parsedOverlayFailures = await _overlayRenderer.RenderAsync(extractionResponse, imagePaths, overlaysDirectory, cancellationToken);
            overlayFailures.AddRange(parsedOverlayFailures);
        }

        var shouldFailForSampleErrors = options.FailOnChunkError && hasSampleErrors;
        var shouldFailForPostProcessing = options.FailOnPostProcessError && overlayFailures.Count > 0;

        return new TextExtractionPipelineResult
        {
            IsFailure = shouldFailForSampleErrors || shouldFailForPostProcessing,
            FailureReason = shouldFailForSampleErrors
                ? "Sample chunk errors occurred."
                : shouldFailForPostProcessing
                    ? "Post-processing artifact failures occurred."
                    : null,
            ExtractionResponse = extractionResponse,
            ImagePaths = imagePaths,
            HasSampleErrors = hasSampleErrors,
            OverlayFailures = overlayFailures,
            ParsedOutputPath = parsedOutputPath,
            RunsheetCsvPath = runsheetCsvPath,
            RunsheetXlsxPath = runsheetXlsxPath,
            OverlaysDirectory = overlaysDirectory
        };
    }

    private async Task<TextExtractionPipelineResult> RunParsedJsonModeAsync(
        TextExtractionRunOptions options,
        string parsedOutputPath,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ParsedJsonPath) || !File.Exists(options.ParsedJsonPath))
        {
            return TextExtractionPipelineResult.Failure($"Parsed json file not found: {options.ParsedJsonPath}");
        }

        if (string.IsNullOrWhiteSpace(options.InputDirectory) || !Directory.Exists(options.InputDirectory))
        {
            return TextExtractionPipelineResult.Failure("--input-dir is required and must exist when --parsed-json is provided.");
        }

        var loadedParsed = LoadParsedOutput(options.ParsedJsonPath!);
        var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(loadedParsed);
        var extractionResponse = normalized.Payload ?? loadedParsed;

        await WriteJsonFileAsync(parsedOutputPath, extractionResponse, "parsed output", cancellationToken);

        var imagePaths = ImageFileDiscovery.GetImageFiles(options.InputDirectory);

        return new TextExtractionPipelineResult
        {
            ExtractionResponse = extractionResponse,
            ImagePaths = imagePaths
        };
    }

    private async Task<TextExtractionPipelineResult> RunExtractionModeAsync(
        TextExtractionRunOptions options,
        string parsedOutputPath,
        string overlaysDirectory,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.InputDirectory))
        {
            return TextExtractionPipelineResult.Failure("Missing required option: --input-dir");
        }

        if (!Directory.Exists(options.InputDirectory))
        {
            return TextExtractionPipelineResult.Failure($"Input directory not found: {options.InputDirectory}");
        }

        var imagePaths = ImageFileDiscovery.GetImageFiles(options.InputDirectory);
        if (imagePaths.Count == 0)
        {
            return TextExtractionPipelineResult.Failure($"No supported image files found under: {options.InputDirectory}");
        }

        var samples = DocumentSampleBuilder.BuildSamples(imagePaths);
        if (samples.Count == 0)
        {
            return TextExtractionPipelineResult.Failure($"No document samples found under: {options.InputDirectory}");
        }

        var prompts = ResolvePromptPaths(options);
        if (!File.Exists(prompts.SystemPromptPath))
        {
            return TextExtractionPipelineResult.Failure($"System prompt file not found: {prompts.SystemPromptPath}");
        }

        if (!File.Exists(prompts.TaskPromptPath))
        {
            return TextExtractionPipelineResult.Failure($"Task prompt file not found: {prompts.TaskPromptPath}");
        }

        var systemPrompt = File.ReadAllText(prompts.SystemPromptPath);
        var taskPrompt = File.ReadAllText(prompts.TaskPromptPath);

        var successfulSamplePayloads = new List<TitleResearchExtractionResponse>();
        var hasSampleErrors = false;
        var overlayFailures = new List<string>();

        foreach (var sample in samples)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var samplePaths = SampleFilePaths.Create(options.OutputDirectory, sample.SampleId);
            var sampleResult = await ExecuteSampleExtractionAsync(sample, options, systemPrompt, taskPrompt, cancellationToken);

            await WriteTextFileAsync(samplePaths.RawResponsePath, sampleResult.RawResponseText, $"raw response for sample '{sample.SampleId}'", cancellationToken);

            var parsedSampleJson = "{}";
            if (sampleResult.IsFailure || sampleResult.Response is null)
            {
                hasSampleErrors = true;
                await WriteSampleErrorPayloadAsync(samplePaths.ErrorPath, sample.SampleId, sampleResult.ErrorType, sampleResult.Error, sampleResult.ChunkErrors, cancellationToken);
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
                        sampleResult.ChunkErrors,
                        cancellationToken);
                }
            }

            await WriteTextFileAsync(samplePaths.ParsedOutputPath, parsedSampleJson, $"parsed output for sample '{sample.SampleId}'", cancellationToken);
            await WriteJsonFileAsync(samplePaths.RequestDiagnosticsPath, sampleResult.RequestDiagnostics, $"request diagnostics for sample '{sample.SampleId}'", cancellationToken);

            if (ShouldHardFailForOversizeFailure(sampleResult, options))
            {
                return TextExtractionPipelineResult.Failure($"Hard fail policy triggered for sample '{sample.SampleId}'.");
            }

            if (options.WriteOverlays && sampleResult.Response is not null)
            {
                await WriteJsonFileAsync(samplePaths.ManifestPath, sample.ImagePaths, $"image manifest for sample '{sample.SampleId}'", cancellationToken);

                var sampleOverlayDirectory = Path.Combine(overlaysDirectory, samplePaths.SafeSampleId);
                var failures = await _overlayRenderer.RenderAsync(sampleResult.Response, sample.ImagePaths, sampleOverlayDirectory, cancellationToken);
                overlayFailures.AddRange(failures.Select(failure => $"sample_{samplePaths.SafeSampleId}: {failure}"));
            }
        }

        if (successfulSamplePayloads.Count == 0)
        {
            return TextExtractionPipelineResult.Failure("Extraction failed: no successful document samples.");
        }

        var extractionResponse = TitleResearchAggregateBuilder.Build(successfulSamplePayloads);
        await WriteJsonFileAsync(parsedOutputPath, extractionResponse, "parsed output", cancellationToken);

        return new TextExtractionPipelineResult
        {
            ExtractionResponse = extractionResponse,
            ImagePaths = imagePaths,
            HasSampleErrors = hasSampleErrors,
            OverlayFailures = overlayFailures,
            ParsedOutputPath = parsedOutputPath,
            OverlaysDirectory = overlaysDirectory
        };
    }

    private static PromptPaths ResolvePromptPaths(TextExtractionRunOptions options)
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

    private async Task<SampleExtractionResult> ExecuteSampleExtractionAsync(
        DocumentSample sample,
        TextExtractionRunOptions options,
        string systemPrompt,
        string taskPrompt,
        CancellationToken cancellationToken)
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

                preparationErrorType = "provider_error";
                preparationErrorMessage = ex.Message;
                break;
            }
        }

        if (!string.IsNullOrWhiteSpace(preparationErrorType))
        {
            return CreateImagePreparationFailureResult(preparationErrorType!, preparationErrorMessage, imagePreparationDiagnostics);
        }

        var sampleResult = await ExtractSampleWithChunkingAsync(preparedImages, options, systemPrompt, taskPrompt, cancellationToken);
        return sampleResult with
        {
            RequestDiagnostics = sampleResult.RequestDiagnostics with
            {
                ImagePreparation = imagePreparationDiagnostics
            }
        };
    }

    private async Task<SampleExtractionResult> ExtractSampleWithChunkingAsync(
        IReadOnlyList<PreparedImage> preparedImages,
        TextExtractionRunOptions options,
        string systemPrompt,
        string taskPrompt,
        CancellationToken cancellationToken)
    {
        var adapter = _adapterRegistry.Resolve(options.Adapter);

        var chunkPayloads = new List<TitleResearchExtractionResponse>();
        var successfulChunkPageOffsets = new List<int>();
        var chunkErrors = new List<string>();
        var rawChunkResponses = new StringBuilder();

        var chunks = Chunk(preparedImages, options.MaxPagesPerRequest);
        var chunkPageOffsets = ChunkPageOffsets(chunks);
        var chunkDiagnostics = new List<ChunkRequestDiagnostics>();

        for (var chunkIndex = 0; chunkIndex < chunks.Count; chunkIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var chunk = chunks[chunkIndex];
            var chunkImages = chunk.Select(item => item.Image).ToList();

            var response = await adapter.ExecuteAsync(new AdapterRequest
            {
                Url = options.Url,
                ApiKey = options.ApiKey,
                ModelId = options.ModelId,
                RequestTimeoutSeconds = options.RequestTimeoutSeconds,
                SystemPrompt = systemPrompt,
                TaskPrompt = taskPrompt,
                OutputJsonSchema = TitleResearchContracts.OutputJsonSchema,
                Images = chunkImages,
                ResponseFormat = options.ResponseFormat,
                ReasoningEffort = options.ReasoningEffort,
                MaxTokens = options.MaxTokens,
                Temperature = options.Temperature
            }, cancellationToken);

            if (rawChunkResponses.Length > 0)
            {
                rawChunkResponses.AppendLine().AppendLine();
            }

            rawChunkResponses.AppendLine($"--- chunk_{chunkIndex + 1} ---");

            string? chunkErrorType = null;
            string? chunkErrorMessage = null;
            if (response.IsFailure || response.Parsed is null)
            {
                chunkErrorType = AdapterErrorClassifier.NormalizeErrorType(response.ErrorType, response.ErrorMessage);
                chunkErrorMessage = response.ErrorMessage;
                chunkErrors.Add($"chunk_{chunkIndex + 1}:{chunkErrorType}:{chunkErrorMessage}");
            }
            else
            {
                rawChunkResponses.Append(response.RawResponseText);
                chunkPayloads.Add(response.Parsed);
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

    private static SampleExtractionResult CreateImagePreparationFailureResult(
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

    private static (SampleExtractionResult SampleResult, TitleResearchExtractionResponse Payload) ApplySampleTransformations(
        SampleExtractionResult sampleResult,
        string sampleId)
    {
        var transformed = TitleResearchSampleTransformer.ApplyReceptionFromSampleId(sampleResult.Response!, sampleId);
        var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(transformed);
        transformed = normalized.Payload ?? transformed;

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

    private static async Task WriteSampleErrorPayloadAsync(
        string path,
        string sampleId,
        string? errorType,
        string errorMessage,
        IReadOnlyList<string> chunkErrors,
        CancellationToken cancellationToken)
    {
        var errorPayload = new
        {
            error_type = errorType,
            error_message = errorMessage,
            chunk_errors = chunkErrors
        };

        await WriteJsonFileAsync(path, errorPayload, $"error payload for sample '{sampleId}'", cancellationToken);
    }

    private static async Task WriteJsonFileAsync<T>(string path, T payload, string description, CancellationToken cancellationToken)
    {
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(payload, JsonOptions.Indented), cancellationToken);
        EnsureFileExists(path, description);
    }

    private static async Task WriteTextFileAsync(string path, string content, string description, CancellationToken cancellationToken)
    {
        await File.WriteAllTextAsync(path, content, cancellationToken);
        EnsureFileExists(path, description);
    }

    private static void EnsureFileExists(string path, string description)
    {
        if (File.Exists(path))
        {
            return;
        }

        throw new IOException($"Expected {description} to exist at '{path}', but the file was not found.");
    }

    private static TitleResearchExtractionResponse LoadParsedOutput(string parsedJsonPath)
    {
        var content = File.ReadAllText(parsedJsonPath);
        var parsed = JsonSerializer.Deserialize<TitleResearchExtractionResponse>(content, JsonOptions.Default);

        if (parsed is null)
        {
            throw new InvalidOperationException($"Failed to deserialize parsed output: {parsedJsonPath}");
        }

        return parsed;
    }

    private static List<IReadOnlyList<PreparedImage>> Chunk(IReadOnlyList<PreparedImage> images, int size)
    {
        var chunkSize = Math.Max(1, size);
        var chunks = new List<IReadOnlyList<PreparedImage>>();
        for (var index = 0; index < images.Count; index += chunkSize)
        {
            chunks.Add(images.Skip(index).Take(chunkSize).ToList());
        }

        return chunks;
    }

    private static List<int> ChunkPageOffsets(IReadOnlyList<IReadOnlyList<PreparedImage>> chunks)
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

    private static bool ShouldHardFailForOversizeFailure(SampleExtractionResult sampleResult, TextExtractionRunOptions options)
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
}
