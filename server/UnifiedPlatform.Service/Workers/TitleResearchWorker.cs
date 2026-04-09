using System.ClientModel;
using System.Runtime.Versioning;
using System.Text.Json;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Common.Services.TitleResearch;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.Service.Models.TitleResearch;
using UnifiedPlatform.Service.Services.TitleResearch;
namespace UnifiedPlatform.Service.Workers
{
    [SupportedOSPlatform("windows")]
    public class TitleResearchWorker(
        IConfiguration configuration,
        ILogger<TitleResearchWorker> logger,
        IServiceScopeFactory serviceScopeFactory,
        BlobServiceClient blobServiceClient
    ) : BackgroundService
    {
        private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNameCaseInsensitive = true };

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = serviceScopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
                        var entraUserService = scope.ServiceProvider.GetRequiredService<IEntraUserService>();
                        var notificationQueueService = scope.ServiceProvider.GetRequiredService<INotificationQueueService>();

                        var pendingRequests = await dbContext.TitleResearchRequests
                            .Include(x => x.TitleResearchRequestSets.Where(s => !s.IsDeleted))
                                .ThenInclude(x => x.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted))
                            .Where(x => x.Status == "PENDING")
                            .ToListAsync(stoppingToken);

                        if (pendingRequests.Any())
                        {
                            logger.LogInformation("Found {count} pending title research requests", pendingRequests.Count);
                            var systemPrompt = await dbContext.TitleResearchPrompts
                                .Where(x => x.PromptType == "SYSTEM" && !x.IsDeleted)
                                .OrderByDescending(x => x.ModifiedUtc)
                                .FirstOrDefaultAsync();

                            if (systemPrompt == null || string.IsNullOrWhiteSpace(systemPrompt.Prompt))
                            {
                                logger.LogError("No system prompt found for Title Research");
                                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                                continue;
                            }

                            var userPrompt = await dbContext.TitleResearchPrompts
                                .Where(x => x.PromptType == "USER" && !x.IsDeleted)
                                .OrderByDescending(x => x.ModifiedUtc)
                                .FirstOrDefaultAsync();

                            if (userPrompt == null || string.IsNullOrWhiteSpace(userPrompt.Prompt))
                            {
                                logger.LogError("No user prompt found for Title Research");
                                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                                continue;
                            }

                            var containerClient = blobServiceClient.GetBlobContainerClient(configuration.GetValue<string>("TitleResearch:ContainerName") ?? "title-research");
                            await containerClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);

                            var openAiClient = new OpenAIClient(new ApiKeyCredential(configuration.GetValue<string>("TitleResearch:ApiKey") ?? "not-needed"),
                                new OpenAIClientOptions
                                {
                                    Endpoint = new Uri(configuration.GetValue<string>("TitleResearch:OpenAIEndpoint") ?? ""),
                                    NetworkTimeout = TimeSpan.FromMinutes(configuration.GetValue<int?>("TitleResearch:NetworkTimeoutMinutes") ?? 5)
                                });
                            IChatClient chatClient = openAiClient.GetChatClient(configuration.GetValue<string>("TitleResearch:ModelId") ?? "google/gemini-3.1-pro-preview").AsIChatClient();

                            var responseFormat = CreateResponseFormat();
                            var payloadOptions = GetPayloadOptions(configuration);
                            var transientRetryCount = Math.Max(0, configuration.GetValue<int?>("TitleResearch:TransientRetryCount") ?? 2);
                            var transientRetryBaseDelayMs = Math.Max(250, configuration.GetValue<int?>("TitleResearch:TransientRetryBaseDelayMs") ?? 2000);

                            foreach (var request in pendingRequests)
                            {
                                var requestStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                request.Status = "PROCESSING";
                                request.ProcessingStartedUtc = requestStartedUtc;
                                request.ProcessingCompletedUtc = null;
                                await dbContext.SaveChangesAsync(stoppingToken);

                                foreach (var set in request.TitleResearchRequestSets
                                    .Where(x => string.Equals(x.Status, "PENDING", StringComparison.OrdinalIgnoreCase)))
                                {
                                    var setStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                    set.Status = "PROCESSING";
                                    set.ProcessingStartedUtc = setStartedUtc;
                                    set.ProcessingCompletedUtc = null;
                                    set.OutputUrl = null;
                                    await dbContext.SaveChangesAsync(stoppingToken);

                                    foreach (var file in set.TitleResearchRequestSetFiles
                                        .Where(x => string.Equals(x.Status, "PENDING", StringComparison.OrdinalIgnoreCase)))
                                    {
                                        try
                                        {
                                            var fileStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                            file.Status = "PROCESSING";
                                            file.ProcessingStartedUtc = fileStartedUtc;
                                            file.ProcessingCompletedUtc = null;
                                            file.Log = null;
                                            file.Response = null;
                                            await dbContext.SaveChangesAsync(stoppingToken);

                                            var blobClient = containerClient.GetBlobClient(GetBlobPath(file, request.Id, set.Id));
                                            using var memoryStream = new MemoryStream();
                                            await blobClient.DownloadToAsync(memoryStream, stoppingToken);
                                            var parcelData = await ExtractParcelDataAsync(
                                                memoryStream.ToArray(),
                                                file,
                                                systemPrompt.Prompt,
                                                userPrompt.Prompt,
                                                chatClient,
                                                responseFormat,
                                                payloadOptions,
                                                transientRetryCount,
                                                transientRetryBaseDelayMs,
                                                stoppingToken);

                                            file.Status = "COMPLETED";
                                            file.Response = JsonSerializer.Serialize(parcelData);
                                            file.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                            await dbContext.SaveChangesAsync(stoppingToken);
                                        }
                                        catch (Exception ex)
                                        {
                                            var failureInfo = ex is TitleResearchProcessingException processingException
                                                ? processingException.FailureInfo
                                                : TitleResearchFailureClassifier.Classify(ex);

                                            file.Status = "FAILED";
                                            file.Log = TitleResearchFailureClassifier.FormatStructuredLog(failureInfo, ex.ToString());
                                            file.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                            await dbContext.SaveChangesAsync(stoppingToken);
                                            logger.LogError(
                                                ex,
                                                "Failed to process {FileId} with {FailureCode} after {Attempts} attempt(s) for batch {BatchRange}",
                                                file.Id,
                                                failureInfo.Code,
                                                failureInfo.Attempts,
                                                failureInfo.BatchRange ?? "all");
                                        }
                                    }

                                    set.Status = GetAggregateStatus(set.TitleResearchRequestSetFiles);
                                    set.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                    await dbContext.SaveChangesAsync(stoppingToken);
                                }

                                request.Status = GetAggregateStatus(request.TitleResearchRequestSets);
                                request.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                await dbContext.SaveChangesAsync(stoppingToken);

                                if (string.Equals(request.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
                                {
                                    var entraUser = string.Empty;
                                    var notificationUsername = GetNotificationUsername(request);

                                    if (entraUserService != null && !string.IsNullOrWhiteSpace(notificationUsername))
                                        entraUser = await entraUserService.ResolveEmailAsync(notificationUsername, stoppingToken) ?? string.Empty;

                                    if (!string.IsNullOrWhiteSpace(entraUser))
                                    {
                                        var baseUrl = configuration.GetValue<string>("TitleResearch:PortalBaseUrl") ?? "https://portal.atwell.com";
                                        var requestLink = $"{baseUrl}/title-research/requests/{request.Id}";
                                        var body = BuildReviewReadyEmailBody(requestLink);

                                        await notificationQueueService.QueueEmailAsync(
                                            sender: configuration.GetValue<string>("TitleResearch:Sender") ?? "portal@atwell.com",
                                            subject: $"{configuration.GetValue<string>("TitleResearch:Subject") ?? "Title Research Request"} #{request.Id}",
                                            body: body,
                                            recipients: new List<string> { entraUser },
                                            isHtml: true
                                        );
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.LogCritical(ex, "An unexpected error occurred");
                }

                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        private async Task<ParcelData> ExtractParcelDataAsync(
            byte[] bytes,
            TitleResearchRequestSetFile file,
            string systemPrompt,
            string userPrompt,
            IChatClient chatClient,
            ChatResponseFormat responseFormat,
            TitleResearchPayloadOptions payloadOptions,
            int transientRetryCount,
            int transientRetryBaseDelayMs,
            CancellationToken cancellationToken)
        {
            var preparedFile = CreatePreparedFile(bytes, file, payloadOptions);
            var batches = TitleResearchPayloadPlanner.PlanBatches(preparedFile.Pages, payloadOptions);
            if (batches.Count == 0)
            {
                throw CreateProcessingException(
                    TitleResearchFailureCodes.FileConversionError,
                    1,
                    "all",
                    false,
                    "No image content was generated for this file.");
            }

            var batchResults = new List<ParcelData>(batches.Count);
            foreach (var batch in batches)
            {
                var batchResult = await ExecuteBatchAsync(
                    batch,
                    preparedFile.Pages.Count,
                    systemPrompt,
                    userPrompt,
                    chatClient,
                    responseFormat,
                    payloadOptions,
                    transientRetryCount,
                    transientRetryBaseDelayMs,
                    cancellationToken);
                OffsetBoundingBoxes(batchResult.Records ?? [], batch.StartPage - 1);
                batchResults.Add(batchResult);
            }

            return MergeBatchResults(batchResults);
        }

        private async Task<ParcelData> ExecuteBatchAsync(
            TitleResearchBatch batch,
            int totalPages,
            string systemPrompt,
            string userPrompt,
            IChatClient chatClient,
            ChatResponseFormat responseFormat,
            TitleResearchPayloadOptions payloadOptions,
            int transientRetryCount,
            int transientRetryBaseDelayMs,
            CancellationToken cancellationToken)
        {
            var activeBatch = batch;
            var oversizedRetryUsed = false;
            var emptyResponseRetryUsed = false;
            var transientRetriesUsed = 0;
            var usedCompaction = activeBatch.Pages.Any(page => page.UsedCompaction);
            var attempt = 0;

            while (true)
            {
                attempt++;
                try
                {
                    var userContents = BuildBatchUserContents(userPrompt, activeBatch, totalPages);
                    var response = await chatClient.GetResponseAsync(
                        [
                            new(ChatRole.System, systemPrompt),
                            new(ChatRole.User, userContents)
                        ],
                        new ChatOptions
                        {
                            MaxOutputTokens = configuration.GetValue<int>("TitleResearch:MaxTokens"),
                            Temperature = configuration.GetValue<float>("TitleResearch:Temperature"),
                            ResponseFormat = responseFormat
                        },
                        cancellationToken);

                    var parcelDataJson = response.Messages.FirstOrDefault()?.Text;
                    if (string.IsNullOrWhiteSpace(parcelDataJson))
                    {
                        if (!emptyResponseRetryUsed)
                        {
                            emptyResponseRetryUsed = true;
                            await DelayRetryAsync(1, transientRetryBaseDelayMs, cancellationToken);
                            continue;
                        }

                        throw CreateProcessingException(
                            TitleResearchFailureCodes.EmptyModelResponse,
                            attempt,
                            activeBatch.Range,
                            usedCompaction,
                            "The model returned an empty response.");
                    }

                    var parcelData = JsonSerializer.Deserialize<ParcelData>(parcelDataJson, SerializerOptions);
                    if (parcelData is null)
                    {
                        throw CreateProcessingException(
                            TitleResearchFailureCodes.ProcessingError,
                            attempt,
                            activeBatch.Range,
                            usedCompaction,
                            "Unable to deserialize the model response.");
                    }

                    parcelData.Records ??= [];
                    return parcelData;
                }
                catch (TitleResearchProcessingException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    if (IsOversizedFailure(ex))
                    {
                        if (!oversizedRetryUsed)
                        {
                            activeBatch = RebuildBatchWithAggressiveCompaction(activeBatch, payloadOptions);
                            oversizedRetryUsed = true;
                            usedCompaction = true;
                            continue;
                        }

                        throw CreateProcessingException(
                            TitleResearchFailureCodes.OversizedImage,
                            attempt,
                            activeBatch.Range,
                            usedCompaction,
                            "The extraction request exceeded the provider size limit.",
                            ex);
                    }

                    if (IsTransientFailure(ex))
                    {
                        if (transientRetriesUsed < transientRetryCount)
                        {
                            transientRetriesUsed++;
                            await DelayRetryAsync(transientRetriesUsed, transientRetryBaseDelayMs, cancellationToken);
                            continue;
                        }

                        throw CreateProcessingException(
                            TitleResearchFailureCodes.TransientModelError,
                            attempt,
                            activeBatch.Range,
                            usedCompaction,
                            "The extraction service was temporarily unavailable.",
                            ex);
                    }

                    throw CreateProcessingException(
                        TitleResearchFailureClassifier.Classify(ex, attempt, activeBatch.Range, usedCompaction).Code,
                        attempt,
                        activeBatch.Range,
                        usedCompaction,
                        "The file could not be processed automatically.",
                        ex);
                }
            }
        }

        private static ChatResponseFormat CreateResponseFormat()
        {
            return ChatResponseFormat.ForJsonSchema(JsonElement.Parse(
                """
                    {
                      "$schema": "http://json-schema.org/draft-07/schema#",
                      "title": "Parcel Records Schema",
                      "type": "object",
                      "required": ["schema_version", "parcel_id", "records"],
                      "properties": {
                        "schema_version": {
                          "type": "string",
                          "const": "1.0"
                        },
                        "parcel_id": {
                          "type": "string"
                        },
                        "records": {
                          "type": "array",
                          "items": {
                            "type": "object",
                            "required": [
                              "instrument", "book", "page", "reception",
                              "document_date", "filing_date", "grantor",
                              "grantee", "legal_description", "comments", "field_bboxes"
                            ],
                            "properties": {
                              "instrument": { "type": ["string", "null"] },
                              "book": {
                                "type": ["string", "null"],
                                "pattern": "^[0-9]+$",
                                "description": "Digits only, no letters or hyphens. Return null if not found."
                              },
                              "page": {
                                "type": ["string", "null"],
                                "pattern": "^[0-9]+$",
                                "description": "Digits only, no letters or hyphens. Return null if not found."
                              },
                              "reception": { "type": ["string", "null"] },
                              "document_date": {
                                "type": ["string", "null"],
                                "format": "date",
                                "pattern": "^\\d{4}-\\d{2}-\\d{2}$"
                              },
                              "filing_date": {
                                "type": ["string", "null"],
                                "format": "date",
                                "pattern": "^\\d{4}-\\d{2}-\\d{2}$"
                              },
                              "grantor": { "type": ["string", "null"] },
                              "grantee": { "type": ["string", "null"] },
                              "legal_description": { "type": ["string", "null"] },
                              "comments": { "type": ["string", "null"] },
                              "field_bboxes": {
                                "type": "object",
                                "properties": {
                                  "instrument": { "$ref": "#/$defs/bbox" },
                                  "book": { "oneOf": [{ "$ref": "#/$defs/bbox" }, { "type": "null" }] },
                                  "page": { "oneOf": [{ "$ref": "#/$defs/bbox" }, { "type": "null" }] },
                                  "document_date": { "oneOf": [{ "$ref": "#/$defs/bbox" }, { "type": "null" }] },
                                  "filing_date": { "oneOf": [{ "$ref": "#/$defs/bbox" }, { "type": "null" }] },
                                  "grantor": { "oneOf": [{ "$ref": "#/$defs/bbox" }, { "type": "null" }] },
                                  "grantee": { "oneOf": [{ "$ref": "#/$defs/bbox" }, { "type": "null" }] },
                                  "legal_description": { "oneOf": [{ "$ref": "#/$defs/bbox" }, { "type": "null" }] }
                                }
                              }
                            }
                          }
                        }
                      },
                      "$defs": {
                        "bbox": {
                          "type": "object",
                          "required": ["page", "x", "y", "width", "height"],
                          "properties": {
                            "page": { "type": "integer", "minimum": 1 },
                            "x": { "type": "number" },
                            "y": { "type": "number" },
                            "width": { "type": "number" },
                            "height": { "type": "number" },
                            "x1": { "type": "number" },
                            "y1": { "type": "number" },
                            "x2": { "type": "number" },
                            "y2": { "type": "number" }
                          }
                        }
                      }
                    }
                    """));
        }

        private static TitleResearchPayloadOptions GetPayloadOptions(IConfiguration configuration)
        {
            return new(
                MaxPagesPerCall: Math.Max(1, configuration.GetValue<int?>("TitleResearch:MaxPagesPerCall") ?? 10),
                BatchOverlapPages: Math.Max(0, configuration.GetValue<int?>("TitleResearch:BatchOverlapPages") ?? 1),
                MaxPayloadBytesPerCall: Math.Max(1, configuration.GetValue<int?>("TitleResearch:MaxPayloadBytesPerCall") ?? 12_582_912),
                ImageMaxBytes: Math.Max(1, configuration.GetValue<int?>("TitleResearch:ImageMaxBytes") ?? 4_194_304),
                ImageMaxLongSidePixels: Math.Max(256, configuration.GetValue<int?>("TitleResearch:ImageMaxLongSidePixels") ?? 2200),
                ImageJpegQuality: Math.Clamp(configuration.GetValue<int?>("TitleResearch:ImageJpegQuality") ?? 80, 40, 95));
        }

        private static TitleResearchPreparedFile CreatePreparedFile(
            byte[] bytes,
            TitleResearchRequestSetFile file,
            TitleResearchPayloadOptions payloadOptions)
        {
            var pages = new List<TitleResearchPreparedPage>();
            if (IsPdf(file))
            {
                var pageCount = PDFtoImage.Conversion.ToImages(bytes, Range.All).Count();
                for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
                {
                    using var pdfStream = new MemoryStream(bytes, writable: false);
                    using var imageStream = new MemoryStream();
                    PDFtoImage.Conversion.SavePng(imageStream, pdfStream, pageIndex, false, null, new PDFtoImage.RenderOptions());
                    pages.Add(TitleResearchPayloadPlanner.PreparePage(imageStream.ToArray(), "image/png", pageIndex + 1, payloadOptions));
                }
            }
            else
            {
                pages.Add(TitleResearchPayloadPlanner.PreparePage(bytes, GetMediaType(file), 1, payloadOptions));
            }

            if (pages.Count == 0)
            {
                throw CreateProcessingException(
                    TitleResearchFailureCodes.FileConversionError,
                    1,
                    "all",
                    false,
                    $"No image content was generated for file '{file.FileName}'.");
            }

            return TitleResearchPayloadPlanner.PrepareFile(pages);
        }

        private static TitleResearchBatch RebuildBatchWithAggressiveCompaction(
            TitleResearchBatch batch,
            TitleResearchPayloadOptions payloadOptions)
        {
            var pages = batch.Pages
                .Select(page => TitleResearchPayloadPlanner.CompactPageAggressively(page, payloadOptions))
                .ToList();
            return new(batch.StartPage, batch.EndPage, pages, pages.Sum(page => page.ByteCount));
        }

        private static List<AIContent> BuildBatchUserContents(string userPrompt, TitleResearchBatch batch, int totalPages)
        {
            var contents = new List<AIContent> { new TextContent(userPrompt) };
            if (totalPages > 1)
            {
                contents.Add(new TextContent(BuildBatchContext(batch, totalPages)));
            }

            contents.AddRange(batch.Pages.Select(page => (AIContent)new DataContent(page.Data, page.MediaType)));
            return contents;
        }

        private static string BuildBatchContext(TitleResearchBatch batch, int totalPages)
        {
            return
                $"Only document pages {batch.StartPage}-{batch.EndPage} of {totalPages} total pages are attached in this batch. " +
                "Treat the first attached image as batch page 1 when returning field_bboxes.page values, then increment sequentially within the attached images only. " +
                "Do not reference pages outside the attached batch.";
        }

        private static void OffsetBoundingBoxes(IEnumerable<Record> records, int pageOffset)
        {
            if (pageOffset <= 0)
            {
                return;
            }

            foreach (var record in records)
            {
                if (record.FieldBboxes is null)
                {
                    continue;
                }

                OffsetBoundingBox(record.FieldBboxes.Instrument, pageOffset);
                OffsetBoundingBox(record.FieldBboxes.Book, pageOffset);
                OffsetBoundingBox(record.FieldBboxes.Page, pageOffset);
                OffsetBoundingBox(record.FieldBboxes.DocumentDate, pageOffset);
                OffsetBoundingBox(record.FieldBboxes.FilingDate, pageOffset);
                OffsetBoundingBox(record.FieldBboxes.Grantor, pageOffset);
                OffsetBoundingBox(record.FieldBboxes.Grantee, pageOffset);
                OffsetBoundingBox(record.FieldBboxes.LegalDescription, pageOffset);
            }
        }

        private static void OffsetBoundingBox(Bbox? boundingBox, int pageOffset)
        {
            if (boundingBox is not null)
            {
                boundingBox.Page += pageOffset;
            }
        }

        private static ParcelData MergeBatchResults(IReadOnlyList<ParcelData> batchResults)
        {
            var mergedRecords = new List<Record>();

            foreach (var record in batchResults.SelectMany(result => result.Records ?? []))
            {
                var existingIndex = FindMatchingRecordIndex(mergedRecords, record);
                if (existingIndex < 0)
                {
                    mergedRecords.Add(record);
                    continue;
                }

                mergedRecords[existingIndex] = MergeRecords(mergedRecords[existingIndex], record);
            }

            return new ParcelData
            {
                SchemaVersion = batchResults
                    .Select(result => result.SchemaVersion)
                    .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
                    ?? "1.0",
                ParcelId = batchResults
                    .Select(result => result.ParcelId)
                    .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)),
                Records = mergedRecords
            };
        }

        private static int FindMatchingRecordIndex(IReadOnlyList<Record> mergedRecords, Record candidate)
        {
            var bestIndex = -1;
            var bestScore = 0;

            for (var index = 0; index < mergedRecords.Count; index++)
            {
                var score = GetRecordMatchScore(mergedRecords[index], candidate);
                if (score <= 0)
                {
                    continue;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = index;
                }
            }

            return bestIndex;
        }

        private static int GetRecordMatchScore(Record existing, Record candidate)
        {
            if (HasConflictingIdentifierValues(existing, candidate))
            {
                return 0;
            }

            var receptionMatches = KeyPartsMatch(existing.Reception, candidate.Reception);
            var bookMatches = KeyPartsMatch(existing.Book, candidate.Book);
            var pageMatches = KeyPartsMatch(existing.Page, candidate.Page);
            var instrumentMatches = KeyPartsMatch(existing.Instrument, candidate.Instrument);
            var documentDateMatches = KeyPartsMatch(existing.DocumentDate, candidate.DocumentDate);

            if (receptionMatches)
            {
                return 300
                    + (bookMatches ? 20 : 0)
                    + (pageMatches ? 20 : 0)
                    + (instrumentMatches ? 10 : 0)
                    + (documentDateMatches ? 5 : 0);
            }

            if (bookMatches && pageMatches && instrumentMatches)
            {
                return 200 + (documentDateMatches ? 5 : 0);
            }

            if (bookMatches && pageMatches)
            {
                return 100 + (documentDateMatches ? 5 : 0);
            }

            return 0;
        }

        private static bool HasConflictingIdentifierValues(Record left, Record right)
        {
            return KeyPartsConflict(left.Reception, right.Reception)
                || KeyPartsConflict(left.Book, right.Book)
                || KeyPartsConflict(left.Page, right.Page)
                || KeyPartsConflict(left.Instrument, right.Instrument)
                || KeyPartsConflict(left.DocumentDate, right.DocumentDate);
        }

        private static bool KeyPartsMatch(string? left, string? right)
            => NormalizeKeyPart(left) is { } normalizedLeft
            && NormalizeKeyPart(right) is { } normalizedRight
            && string.Equals(normalizedLeft, normalizedRight, StringComparison.Ordinal);

        private static bool KeyPartsConflict(string? left, string? right)
            => NormalizeKeyPart(left) is { } normalizedLeft
            && NormalizeKeyPart(right) is { } normalizedRight
            && !string.Equals(normalizedLeft, normalizedRight, StringComparison.Ordinal);

        private static Record MergeRecords(Record existing, Record candidate)
        {
            var preferCandidate = CompareRecordConfidence(candidate, existing) > 0;

            var instrument = MergeFieldWithBbox(existing.Instrument, candidate.Instrument, existing.FieldBboxes?.Instrument, candidate.FieldBboxes?.Instrument, preferCandidate);
            var book = MergeFieldWithBbox(existing.Book, candidate.Book, existing.FieldBboxes?.Book, candidate.FieldBboxes?.Book, preferCandidate);
            var page = MergeFieldWithBbox(existing.Page, candidate.Page, existing.FieldBboxes?.Page, candidate.FieldBboxes?.Page, preferCandidate);
            var reception = MergeField(existing.Reception, candidate.Reception, preferCandidate);
            var documentDate = MergeFieldWithBbox(existing.DocumentDate, candidate.DocumentDate, existing.FieldBboxes?.DocumentDate, candidate.FieldBboxes?.DocumentDate, preferCandidate);
            var filingDate = MergeFieldWithBbox(existing.FilingDate, candidate.FilingDate, existing.FieldBboxes?.FilingDate, candidate.FieldBboxes?.FilingDate, preferCandidate);
            var grantor = MergeFieldWithBbox(existing.Grantor, candidate.Grantor, existing.FieldBboxes?.Grantor, candidate.FieldBboxes?.Grantor, preferCandidate);
            var grantee = MergeFieldWithBbox(existing.Grantee, candidate.Grantee, existing.FieldBboxes?.Grantee, candidate.FieldBboxes?.Grantee, preferCandidate);
            var legalDescription = MergeFieldWithBbox(existing.LegalDescription, candidate.LegalDescription, existing.FieldBboxes?.LegalDescription, candidate.FieldBboxes?.LegalDescription, preferCandidate);
            var comments = MergeField(existing.Comments, candidate.Comments, preferCandidate);

            return new Record
            {
                Instrument = instrument.Value,
                Book = book.Value,
                Page = page.Value,
                Reception = reception,
                DocumentDate = documentDate.Value,
                FilingDate = filingDate.Value,
                Grantor = grantor.Value,
                Grantee = grantee.Value,
                LegalDescription = legalDescription.Value,
                Comments = comments,
                FieldBboxes = CreateFieldBboxes(
                    instrument.Bbox,
                    book.Bbox,
                    page.Bbox,
                    documentDate.Bbox,
                    filingDate.Bbox,
                    grantor.Bbox,
                    grantee.Bbox,
                    legalDescription.Bbox)
            };
        }

        private static (string? Value, Bbox? Bbox) MergeFieldWithBbox(
            string? existingValue,
            string? candidateValue,
            Bbox? existingBbox,
            Bbox? candidateBbox,
            bool preferCandidate)
        {
            if (!HasValue(existingValue))
            {
                return (candidateValue, CloneBoundingBox(candidateBbox));
            }

            if (!HasValue(candidateValue))
            {
                return (existingValue, CloneBoundingBox(existingBbox));
            }

            if (KeyPartsMatch(existingValue, candidateValue))
            {
                return preferCandidate
                    ? (candidateValue, CloneBoundingBox(candidateBbox) ?? CloneBoundingBox(existingBbox))
                    : (existingValue, CloneBoundingBox(existingBbox) ?? CloneBoundingBox(candidateBbox));
            }

            return preferCandidate
                ? (candidateValue, CloneBoundingBox(candidateBbox))
                : (existingValue, CloneBoundingBox(existingBbox));
        }

        private static string? MergeField(string? existingValue, string? candidateValue, bool preferCandidate)
        {
            if (!HasValue(existingValue))
            {
                return candidateValue;
            }

            if (!HasValue(candidateValue))
            {
                return existingValue;
            }

            if (KeyPartsMatch(existingValue, candidateValue))
            {
                return preferCandidate ? candidateValue : existingValue;
            }

            return preferCandidate ? candidateValue : existingValue;
        }

        private static int GetBoundingBoxCount(FieldBboxes? fieldBboxes)
        {
            if (fieldBboxes is null)
            {
                return 0;
            }

            var boxes = new Bbox?[]
            {
                fieldBboxes.Instrument,
                fieldBboxes.Book,
                fieldBboxes.Page,
                fieldBboxes.DocumentDate,
                fieldBboxes.FilingDate,
                fieldBboxes.Grantor,
                fieldBboxes.Grantee,
                fieldBboxes.LegalDescription
            };

            return boxes.Count(box => box is not null);
        }

        private static FieldBboxes? CreateFieldBboxes(
            Bbox? instrument,
            Bbox? book,
            Bbox? page,
            Bbox? documentDate,
            Bbox? filingDate,
            Bbox? grantor,
            Bbox? grantee,
            Bbox? legalDescription)
        {
            if (instrument is null
                && book is null
                && page is null
                && documentDate is null
                && filingDate is null
                && grantor is null
                && grantee is null
                && legalDescription is null)
            {
                return null;
            }

            return new FieldBboxes
            {
                Instrument = instrument,
                Book = book,
                Page = page,
                DocumentDate = documentDate,
                FilingDate = filingDate,
                Grantor = grantor,
                Grantee = grantee,
                LegalDescription = legalDescription
            };
        }

        private static Bbox? CloneBoundingBox(Bbox? boundingBox)
        {
            if (boundingBox is null)
            {
                return null;
            }

            return new Bbox
            {
                Page = boundingBox.Page,
                X = boundingBox.X,
                Y = boundingBox.Y,
                Width = boundingBox.Width,
                Height = boundingBox.Height
            };
        }

        private static int CompareRecordConfidence(Record candidate, Record existing)
        {
            var candidateIdentifierCount = GetIdentifierFieldCount(candidate);
            var existingIdentifierCount = GetIdentifierFieldCount(existing);
            if (candidateIdentifierCount != existingIdentifierCount)
            {
                return candidateIdentifierCount.CompareTo(existingIdentifierCount);
            }

            var candidateNonIdentifierCount = GetNonIdentifierFieldCount(candidate);
            var existingNonIdentifierCount = GetNonIdentifierFieldCount(existing);
            if (candidateNonIdentifierCount != existingNonIdentifierCount)
            {
                return candidateNonIdentifierCount.CompareTo(existingNonIdentifierCount);
            }

            var candidateBoundingBoxes = GetBoundingBoxCount(candidate.FieldBboxes);
            var existingBoundingBoxes = GetBoundingBoxCount(existing.FieldBboxes);
            if (candidateBoundingBoxes != existingBoundingBoxes)
            {
                return candidateBoundingBoxes.CompareTo(existingBoundingBoxes);
            }

            return GetRecordTextLength(candidate).CompareTo(GetRecordTextLength(existing));
        }

        private static int GetIdentifierFieldCount(Record record)
        {
            return new[]
            {
                record.Instrument,
                record.Book,
                record.Page,
                record.Reception,
                record.DocumentDate
            }.Count(HasValue);
        }

        private static int GetNonIdentifierFieldCount(Record record)
        {
            return new[]
            {
                record.FilingDate,
                record.Grantor,
                record.Grantee,
                record.LegalDescription,
                record.Comments
            }.Count(HasValue);
        }

        private static int GetRecordTextLength(Record record)
        {
            return new[]
            {
                record.Instrument,
                record.Book,
                record.Page,
                record.Reception,
                record.DocumentDate,
                record.FilingDate,
                record.Grantor,
                record.Grantee,
                record.LegalDescription,
                record.Comments
            }
            .Where(HasValue)
            .Sum(value => value!.Trim().Length);
        }

        private static bool HasValue(string? value)
            => !string.IsNullOrWhiteSpace(value);

        private static string? NormalizeKeyPart(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return string.Join(" ", value.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .ToUpperInvariant();
        }

        private static bool IsOversizedFailure(Exception exception)
        {
            return exception is ClientResultException clientResultException
                ? TitleResearchFailureClassifier.IsOversizedPayload(clientResultException.Status, clientResultException.Message)
                : TitleResearchFailureClassifier.IsOversizedPayload(null, exception.Message);
        }

        private static bool IsTransientFailure(Exception exception)
        {
            return exception switch
            {
                TaskCanceledException => true,
                HttpRequestException => true,
                TimeoutException => true,
                ClientResultException clientResultException => TitleResearchFailureClassifier.IsTransientStatus(clientResultException.Status),
                _ => false
            };
        }

        private static async Task DelayRetryAsync(int attempt, int baseDelayMs, CancellationToken cancellationToken)
        {
            var exponent = Math.Max(0, attempt - 1);
            var multiplier = Math.Min(8, 1 << Math.Min(exponent, 3));
            var jitterMs = Random.Shared.Next(0, 250);
            await Task.Delay(TimeSpan.FromMilliseconds(baseDelayMs * multiplier + jitterMs), cancellationToken);
        }

        private static TitleResearchProcessingException CreateProcessingException(
            string failureCode,
            int attempts,
            string? batchRange,
            bool usedCompaction,
            string message,
            Exception? innerException = null)
        {
            return new(
                TitleResearchFailureClassifier.Create(failureCode, attempts, batchRange, usedCompaction),
                message,
                innerException);
        }

        private static string? GetNotificationUsername(TitleResearchRequest request)
        {
            if (!string.IsNullOrWhiteSpace(request.CreatedBy))
            {
                return request.CreatedBy;
            }

            return string.IsNullOrWhiteSpace(request.ModifiedBy) ? null : request.ModifiedBy;
        }

        private static string BuildReviewReadyEmailBody(string requestLink)
        {
            return $"""
                <!DOCTYPE html>
                <html lang="en" xmlns="http://www.w3.org/1999/xhtml" xmlns:o="urn:schemas-microsoft-com:office:office">
                <head>
                    <meta charset="UTF-8">
                    <meta name="viewport" content="width=device-width, initial-scale=1.0">
                    <meta http-equiv="X-UA-Compatible" content="IE=edge">
                    <!--[if mso]>
                    <noscript>
                        <xml>
                            <o:OfficeDocumentSettings>
                                <o:PixelsPerInch>96</o:PixelsPerInch>
                            </o:OfficeDocumentSettings>
                        </xml>
                    </noscript>
                    <![endif]-->
                    <title>Title Research Request - Ready for Review</title>
                </head>
                <body style="margin:0;padding:0;background-color:#f4f6f8;font-family:Arial,Helvetica,sans-serif;">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:#f4f6f8;">
                        <tr>
                            <td align="center" style="padding:40px 16px;">
                                <!--[if mso]>
                                <table role="presentation" width="600" cellspacing="0" cellpadding="0" border="0"><tr><td>
                                <![endif]-->
                                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:600px;">
                                    <tr>
                                        <td align="center" bgcolor="#1a3a5c" style="background-color:#1a3a5c;padding:32px 40px;border-radius:8px 8px 0 0;">
                                            <h1 style="margin:0;font-size:24px;font-weight:700;color:#ffffff;letter-spacing:0.5px;">
                                                Title Research
                                            </h1>
                                            <p style="margin:6px 0 0 0;font-size:13px;color:#a8c4e0;letter-spacing:1px;text-transform:uppercase;">
                                                Review Notification
                                            </p>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td bgcolor="#ffffff" style="background-color:#ffffff;padding:40px 40px 32px 40px;">
                                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0">
                                                <tr>
                                                    <td>
                                                        <table role="presentation" cellspacing="0" cellpadding="0" border="0">
                                                            <tr>
                                                                <td bgcolor="#e8f5e9" style="background-color:#e8f5e9;padding:6px 14px;border-radius:20px;">
                                                                    <p style="margin:0;font-size:12px;font-weight:700;color:#2e7d32;letter-spacing:0.5px;text-transform:uppercase;">
                                                                        &#10003;&nbsp; Processing Completed
                                                                    </p>
                                                                </td>
                                                            </tr>
                                                        </table>
                                                        <h2 style="margin:20px 0 10px 0;font-size:20px;font-weight:700;color:#1a3a5c;">
                                                            Your Request Is Ready to Review
                                                        </h2>
                                                        <p style="margin:0 0 24px 0;font-size:15px;line-height:1.6;color:#444444;">
                                                            Your title research request has been processed and is ready for review.
                                                            Open your request to review the extracted results. The Excel runsheet will be available after all reviewable files are marked as reviewed.
                                                        </p>
                                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0">
                                                            <tr>
                                                                <td style="border-top:1px solid #e8ecf0;padding-bottom:28px;"></td>
                                                            </tr>
                                                        </table>
                                                        <table role="presentation" cellspacing="0" cellpadding="0" border="0">
                                                            <tr>
                                                                <td align="center" bgcolor="#1a3a5c" style="background-color:#1a3a5c;border-radius:6px;">
                                                                    <!--[if mso]>
                                                                    <v:roundrect xmlns:v="urn:schemas-microsoft-com:vml" xmlns:w="urn:schemas-microsoft-com:office:word"
                                                                        href="{requestLink}" style="height:46px;v-text-anchor:middle;width:220px;" arcsize="10%"
                                                                        fillcolor="#1a3a5c" stroke="f">
                                                                        <w:anchorlock/>
                                                                        <center style="color:#ffffff;mso-color-alt:#ffffff;font-family:Arial,Helvetica,sans-serif;font-size:15px;font-weight:bold;">
                                                                            Review My Request
                                                                        </center>
                                                                    </v:roundrect>
                                                                    <![endif]-->
                                                                    <!--[if !mso]><!-->
                                                                    <a href="{requestLink}"
                                                                       style="display:inline-block;padding:14px 32px;font-size:15px;font-weight:700;color:#ffffff !important;
                                                                              text-decoration:none;border-radius:6px;letter-spacing:0.3px;mso-color-alt:#ffffff;">
                                                                        <span style="color:#ffffff;mso-color-alt:#ffffff;">Review My Request</span>
                                                                    </a>
                                                                    <!--<![endif]-->
                                                                </td>
                                                            </tr>
                                                        </table>
                                                        <p style="margin:20px 0 0 0;font-size:12px;color:#888888;">
                                                            If the button above does not work, copy and paste the following link into your browser:<br>
                                                            <a href="{requestLink}" style="color:#1a3a5c;word-break:break-all;">{requestLink}</a>
                                                        </p>
                                                    </td>
                                                </tr>
                                            </table>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td bgcolor="#f4f6f8" style="background-color:#f4f6f8;padding:24px 40px;border-radius:0 0 8px 8px;border-top:1px solid #e8ecf0;">
                                            <p style="margin:0;font-size:12px;color:#888888;text-align:center;line-height:1.6;">
                                                This is an automated notification from the Portal.<br>
                                                Please do not reply to this email.
                                            </p>
                                        </td>
                                    </tr>
                                </table>
                                <!--[if mso]>
                                </td></tr></table>
                                <![endif]-->
                            </td>
                        </tr>
                    </table>
                </body>
                </html>
                """;
        }

        private static bool IsPdf(TitleResearchRequestSetFile file)
        {
            if (string.Equals(file.FileType, "application/pdf", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return Path.GetExtension(file.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetMediaType(TitleResearchRequestSetFile file)
        {
            if (!string.IsNullOrWhiteSpace(file.FileType))
            {
                return file.FileType;
            }

            var extension = Path.GetExtension(file.FileName);
            return extension.ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".tif" or ".tiff" => "image/tiff",
                ".webp" => "image/webp",
                _ => "image/png"
            };
        }

        private static string GetBlobPath(TitleResearchRequestSetFile file, int requestId, int requestSetId)
        {
            if (Uri.TryCreate(file.FileUrl, UriKind.Absolute, out var absoluteUri))
            {
                return $"{requestId}/{requestSetId}/{absoluteUri.Segments.Last().TrimEnd('/')}";
            }

            return file.FileUrl.TrimStart('/');
        }

        private static string GetAggregateStatus(IEnumerable<TitleResearchRequestSetFile> files)
        {
            var statuses = files.Select(x => x.Status).ToList();
            if (statuses.Count == 0)
            {
                return "FAILED";
            }

            if (statuses.Any(status => string.Equals(status, "FAILED", StringComparison.OrdinalIgnoreCase)))
            {
                return "FAILED";
            }

            return statuses.All(status => string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
                ? "COMPLETED"
                : "PROCESSING";
        }

        private static string GetAggregateStatus(IEnumerable<TitleResearchRequestSet> sets)
        {
            var statuses = sets.Select(x => x.Status).ToList();
            if (statuses.Count == 0)
            {
                return "FAILED";
            }

            if (statuses.Any(status => string.Equals(status, "FAILED", StringComparison.OrdinalIgnoreCase)))
            {
                return "FAILED";
            }

            return statuses.All(status => string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
                ? "COMPLETED"
                : "PROCESSING";
        }

        private sealed class TitleResearchProcessingException(
            TitleResearchFailureInfo failureInfo,
            string message,
            Exception? innerException = null) : Exception(message, innerException)
        {
            public TitleResearchFailureInfo FailureInfo { get; } = failureInfo;
        }
    }
}
