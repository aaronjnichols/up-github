using System.ClientModel;
using System.Runtime.Versioning;
using System.Text.Json;
using Azure.Storage.Blobs;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.Service.Models.TitleResearch;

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
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = serviceScopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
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
                                return;
                            }

                            var userPrompt = await dbContext.TitleResearchPrompts
                                .Where(x => x.PromptType == "USER" && !x.IsDeleted)
                                .OrderByDescending(x => x.ModifiedUtc)
                                .FirstOrDefaultAsync();

                            if (userPrompt == null || string.IsNullOrWhiteSpace(userPrompt.Prompt))
                            {
                                logger.LogError("No user prompt found for Title Research");
                                return;
                            }

                            var containerClient = blobServiceClient.GetBlobContainerClient(configuration.GetValue<string>("TitleResearch:ContainerName") ?? "title-research");
                            await containerClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);

                            var openAiClient = new OpenAIClient(new ApiKeyCredential(configuration.GetValue<string>("TitleResearch:ApiKey") ?? "not-needed"),
                                new OpenAIClientOptions
                                {
                                    Endpoint = new Uri(configuration.GetValue<string>("TitleResearch:OpenAIEndpoint") ?? "")
                                });
                            IChatClient chatClient = openAiClient.GetChatClient(configuration.GetValue<string>("TitleResearch:ModelId") ?? "google/gemini-3.1-pro-preview").AsIChatClient();

                            var responseFormat = ChatResponseFormat.ForJsonSchema(JsonElement.Parse(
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
                                                "type": "string",
                                                "pattern": "^[0-9]+$",
                                                "description": "Digits only, no letters or hyphens."
                                              },
                                              "page": {
                                                "type": "string",
                                                "pattern": "^[0-9]+$",
                                                "description": "Digits only, no letters or hyphens."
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
                                            "x": { "type": "number", "minimum": 0, "maximum": 1 },
                                            "y": { "type": "number", "minimum": 0, "maximum": 1 },
                                            "width": { "type": "number", "minimum": 0, "maximum": 1 },
                                            "height": { "type": "number", "minimum": 0, "maximum": 1 }
                                          }
                                        }
                                      }
                                    }
                                    """)
                            );

                            foreach (var request in pendingRequests)
                            {
                                var requestStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                request.Status = "PROCESSING";
                                request.ProcessingStartedUtc = requestStartedUtc;
                                request.ProcessingCompletedUtc = null;
                                await dbContext.SaveChangesAsync(stoppingToken);

                                foreach (var set in request.TitleResearchRequestSets)
                                {
                                    var records = new List<Record>();
                                    var setStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                    set.Status = "PROCESSING";
                                    set.ProcessingStartedUtc = setStartedUtc;
                                    set.ProcessingCompletedUtc = null;
                                    await dbContext.SaveChangesAsync(stoppingToken);

                                    foreach (var file in set.TitleResearchRequestSetFiles)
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
                                            var bytes = memoryStream.ToArray();
                                            var fileContents = CreateFileContents(bytes, file);
                                            if (fileContents.Count == 0)
                                            {
                                                throw new InvalidOperationException($"No image content was generated for file '{file.FileName}'.");
                                            }
                                            var userContents = new List<AIContent> { new TextContent(userPrompt.Prompt) };
                                            userContents.AddRange(fileContents);

                                            var response = await chatClient.GetResponseAsync(
                                                [
                                                    new(ChatRole.System, systemPrompt.Prompt),
                                                    new(ChatRole.User, userContents)
                                                ],
                                                new ChatOptions
                                                {
                                                    MaxOutputTokens = configuration.GetValue<int>("TitleResearch:MaxTokens"),
                                                    Temperature = configuration.GetValue<float>("TitleResearch:Temperature"),
                                                    ResponseFormat = responseFormat
                                                });

                                            var parcelDataJson = response.Messages.FirstOrDefault()?.Text;

                                            if (string.IsNullOrWhiteSpace(parcelDataJson))
                                            {
                                                logger.LogError("No response from API request");
                                                continue;
                                            }

                                            var parcelData = JsonSerializer.Deserialize<ParcelData>(parcelDataJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                                            if (parcelData != null)
                                                records.AddRange(parcelData.Records);

                                            file.Status = "COMPLETED";
                                            file.Response = parcelDataJson;
                                            file.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                            await dbContext.SaveChangesAsync(stoppingToken);
                                        }
                                        catch (Exception ex)
                                        {
                                            file.Status = "FAILED";
                                            file.Log = ex.ToString();
                                            file.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                            await dbContext.SaveChangesAsync(stoppingToken);
                                            logger.LogError(ex, "Failed to process {FileId}", file.Id);
                                        }
                                    }

                                    var excelFileResult = GenerateExcelFile(records);
                                    if (excelFileResult.IsSuccess)
                                    {
                                        var excelBlobClient = containerClient.GetBlobClient($"{request.Id}/runsheet.xlsx");
                                        using var excelStream = new MemoryStream(excelFileResult.Value);
                                        await excelBlobClient.UploadAsync(excelStream, overwrite: true, cancellationToken: stoppingToken);
                                        await notificationQueueService.QueueEmailAsync(
                                            sender: "portal@atwell.com",
                                            subject: "Title Research Runsheet",
                                            body: $"The runsheet for your title research request is ready. You can download it here: {excelBlobClient.Uri}",
                                            recipients: new List<string> { set.ModifiedBy }
                                        );
                                        logger.LogInformation("Uploaded Excel runsheet for request {RequestId} to {BlobUri}", request.Id, excelBlobClient.Uri);
                                    }

                                    set.Status = GetAggregateStatus(set.TitleResearchRequestSetFiles);
                                    set.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                    await dbContext.SaveChangesAsync(stoppingToken);
                                }

                                request.Status = GetAggregateStatus(request.TitleResearchRequestSets);
                                request.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                await dbContext.SaveChangesAsync(stoppingToken);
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

        private static Result<byte[]> GenerateExcelFile(List<Record> records)
        {
            try
            {
                using var wb = new XLWorkbook();
                var worksheet = wb.AddWorksheet("Runsheet");
                var table = worksheet.FirstCell().InsertTable(records, "Parcel Data", true);
                worksheet.Columns().AdjustToContents();
                var resultBytes = new MemoryStream();
                wb.SaveAs(resultBytes);

                return Result.Success(resultBytes.ToArray());
            }
            catch (Exception ex)
            {
                return Result.Failure<byte[]>(Error.Internal(ex.Message));
            }
        }

        private static List<AIContent> CreateFileContents(byte[] bytes, TitleResearchRequestSetFile file)
        {
            if (IsPdf(file))
            {
                var pageCount = PDFtoImage.Conversion.ToImages(bytes, Range.All).Count();
                var pdfPages = new List<AIContent>(pageCount);
                for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
                {
                    using var pdfStream = new MemoryStream(bytes, writable: false);
                    using var imageStream = new MemoryStream();
                    PDFtoImage.Conversion.SavePng(imageStream, pdfStream, pageIndex, false, null, new PDFtoImage.RenderOptions());
                    pdfPages.Add(new DataContent(imageStream.ToArray(), "image/png"));
                }

                return pdfPages;
            }

            return [new DataContent(bytes, GetMediaType(file))];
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
    }
}
