using System.ClientModel;
using System.Runtime.Versioning;
using System.Text.Json;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI;
using UnifiedPlatform.Models;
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
                                request.Status = "PROCESSING";
                                await dbContext.SaveChangesAsync();

                                foreach (var set in request.TitleResearchRequestSets)
                                {
                                    set.Status = "PROCESSING";
                                    await dbContext.SaveChangesAsync();

                                    foreach (var file in set.TitleResearchRequestSetFiles)
                                    {
                                        try
                                        {
                                            file.Status = "PROCESSING";
                                            await dbContext.SaveChangesAsync();

                                            var blobName = new Uri(file.FileUrl).Segments.Last().TrimEnd('/');
                                            var blobClient = containerClient.GetBlobClient(blobName);
                                            using var memoryStream = new MemoryStream();
                                            blobClient.DownloadTo(memoryStream, stoppingToken);
                                            var bytes = memoryStream.ToArray();
                                            var pages = PDFtoImage.Conversion.ToImages(bytes, Range.All);

                                            var response = await chatClient.GetResponseAsync(
                                                [
                                                    new(ChatRole.System, systemPrompt.Prompt),
                                                new(ChatRole.User,
                                                [
                                                    new TextContent(userPrompt.Prompt),
                                                    new DataContent(bytes, "image/png")
                                                ])
                                                ],
                                                new ChatOptions
                                                {
                                                    MaxOutputTokens = configuration.GetValue<int>("TitleResearch:MaxTokens"),
                                                    Temperature = configuration.GetValue<float>("TitleResearch:Temperature"),
                                                    ResponseFormat = responseFormat,
                                                });

                                            var parcelDataJson = response.Messages.FirstOrDefault()?.Text;

                                            if (string.IsNullOrWhiteSpace(parcelDataJson))
                                            {
                                                logger.LogError("No response from API request");
                                                continue;
                                            }

                                            var parcelData = JsonSerializer.Deserialize<ParcelData>(parcelDataJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                                            // TODO: Do something with the parcel data, like save it to the database or upload it to blob storage
                                            file.Status = "COMPLETED";
                                            await dbContext.SaveChangesAsync();
                                        }
                                        catch (Exception ex)
                                        {
                                            file.Status = "FAILED";
                                            await dbContext.SaveChangesAsync();
                                            logger.LogError(ex, "Failed to process {FileId}", file.Id);
                                        }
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
    }
}
