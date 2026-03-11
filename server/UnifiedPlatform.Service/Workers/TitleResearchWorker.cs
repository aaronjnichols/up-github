using System.ClientModel;
using System.Runtime.Versioning;
using System.Text.Json;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.Service.Models.TitleResearch;
using UnifiedPlatform.TextExtraction.Core.Abstractions;

namespace UnifiedPlatform.Service.Workers
{
    [SupportedOSPlatform("windows")]
    public class TitleResearchWorker(
        IConfiguration configuration,
        ILogger<TitleResearchWorker> logger,
        IServiceScopeFactory serviceScopeFactory,
        BlobServiceClient blobServiceClient,
        IRunsheetExporter runsheetExporter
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
                                    set.OutputUrl = null;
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

                                            if (parcelData != null && parcelData.Records != null)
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

                                    var setStatus = GetAggregateStatus(set.TitleResearchRequestSetFiles);

                                    if (string.Equals(setStatus, "COMPLETED", StringComparison.OrdinalIgnoreCase))
                                    {
                                        var excelFileResult = await GenerateExcelFileAsync(records, stoppingToken);
                                        if (excelFileResult.IsSuccess)
                                        {
                                            var excelBlobClient = containerClient.GetBlobClient($"{request.Id}/{set.Id}/runsheet.xlsx");
                                            using var excelStream = new MemoryStream(excelFileResult.Value);
                                            await excelBlobClient.UploadAsync(excelStream, overwrite: true, cancellationToken: stoppingToken);
                                            set.OutputUrl = excelBlobClient.Uri.ToString();
                                            logger.LogInformation("Uploaded Excel runsheet for request {RequestId} to {BlobUri}", request.Id, excelBlobClient.Uri);
                                        }
                                        else
                                        {
                                            set.OutputUrl = null;
                                        }
                                    }
                                    else
                                    {
                                        set.OutputUrl = null;
                                    }

                                    var entraUser = string.Empty;

                                    if (entraUserService != null)
                                        entraUser = await entraUserService.ResolveEmailAsync(request.ModifiedBy ?? request.CreatedBy, stoppingToken);

                                    if (!string.IsNullOrWhiteSpace(entraUser))
                                    {
                                        var baseUrl = configuration.GetValue<string>("TitleResearch:PortalBaseUrl") ?? "https://portal.atwell.com";
                                        var requestLink = $"{baseUrl}/title-research/requests/{request.Id}";
                                        var body = $"""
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
                                                <title>Title Research Runsheet Ready</title>
                                            </head>
                                            <body style="margin:0;padding:0;background-color:#f4f6f8;font-family:Arial,Helvetica,sans-serif;">
                                                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:#f4f6f8;">
                                                    <tr>
                                                        <td align="center" style="padding:40px 16px;">
                                                            <!--[if mso]>
                                                            <table role="presentation" width="600" cellspacing="0" cellpadding="0" border="0"><tr><td>
                                                            <![endif]-->
                                                            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:600px;">

                                                                <!-- Header -->
                                                                <tr>
                                                                    <td align="center" bgcolor="#1a3a5c" style="background-color:#1a3a5c;padding:32px 40px;border-radius:8px 8px 0 0;">
                                                                        <h1 style="margin:0;font-size:24px;font-weight:700;color:#ffffff;letter-spacing:0.5px;">
                                                                            Title Research
                                                                        </h1>
                                                                        <p style="margin:6px 0 0 0;font-size:13px;color:#a8c4e0;letter-spacing:1px;text-transform:uppercase;">
                                                                            Runsheet Notification
                                                                        </p>
                                                                    </td>
                                                                </tr>

                                                                <!-- Body -->
                                                                <tr>
                                                                    <td bgcolor="#ffffff" style="background-color:#ffffff;padding:40px 40px 32px 40px;">
                                                                        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0">
                                                                            <tr>
                                                                                <td>
                                                                                    <!-- Status Badge -->
                                                                                    <table role="presentation" cellspacing="0" cellpadding="0" border="0">
                                                                                        <tr>
                                                                                            <td bgcolor="#e8f5e9" style="background-color:#e8f5e9;padding:6px 14px;border-radius:20px;">
                                                                                                <p style="margin:0;font-size:12px;font-weight:700;color:#2e7d32;letter-spacing:0.5px;text-transform:uppercase;">
                                                                                                    &#10003;&nbsp; Completed
                                                                                                </p>
                                                                                            </td>
                                                                                        </tr>
                                                                                    </table>

                                                                                    <h2 style="margin:20px 0 10px 0;font-size:20px;font-weight:700;color:#1a3a5c;">
                                                                                        Your Runsheet Is Ready
                                                                                    </h2>
                                                                                    <p style="margin:0 0 24px 0;font-size:15px;line-height:1.6;color:#444444;">
                                                                                        Your title research request has been processed and your runsheet is now available for download.
                                                                                        Click the button below to view your request and download the Excel runsheet.
                                                                                    </p>

                                                                                    <!-- Divider -->
                                                                                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0">
                                                                                        <tr>
                                                                                            <td style="border-top:1px solid #e8ecf0;padding-bottom:28px;"></td>
                                                                                        </tr>
                                                                                    </table>

                                                                                    <!-- CTA Button -->
                                                                                    <table role="presentation" cellspacing="0" cellpadding="0" border="0">
                                                                                        <tr>
                                                                                            <td align="center" bgcolor="#1a3a5c" style="background-color:#1a3a5c;border-radius:6px;">
                                                                                                <!--[if mso]>
                                                                                                <v:roundrect xmlns:v="urn:schemas-microsoft-com:vml" xmlns:w="urn:schemas-microsoft-com:office:word"
                                                                                                    href="{requestLink}" style="height:46px;v-text-anchor:middle;width:220px;" arcsize="10%"
                                                                                                    fillcolor="#1a3a5c" stroke="f">
                                                                                                    <w:anchorlock/>
                                                                                                    <center style="color:#ffffff;mso-color-alt:#ffffff;font-family:Arial,Helvetica,sans-serif;font-size:15px;font-weight:bold;">
                                                                                                        View My Request
                                                                                                    </center>
                                                                                                </v:roundrect>
                                                                                                <![endif]-->
                                                                                                <!--[if !mso]><!-->
                                                                                                <a href="{requestLink}"
                                                                                                   style="display:inline-block;padding:14px 32px;font-size:15px;font-weight:700;color:#ffffff !important;
                                                                                                          text-decoration:none;border-radius:6px;letter-spacing:0.3px;mso-color-alt:#ffffff;">
                                                                                                    <span style="color:#ffffff;mso-color-alt:#ffffff;">View My Request</span>
                                                                                                </a>
                                                                                                <!--<![endif]-->
                                                                                            </td>
                                                                                        </tr>
                                                                                    </table>

                                                                                    <!-- Fallback link -->
                                                                                    <p style="margin:20px 0 0 0;font-size:12px;color:#888888;">
                                                                                        If the button above does not work, copy and paste the following link into your browser:<br>
                                                                                        <a href="{requestLink}" style="color:#1a3a5c;word-break:break-all;">{requestLink}</a>
                                                                                    </p>
                                                                                </td>
                                                                            </tr>
                                                                        </table>
                                                                    </td>
                                                                </tr>

                                                                <!-- Footer -->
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

                                        await notificationQueueService.QueueEmailAsync(
                                            sender: configuration.GetValue<string>("TitleResearch:Sender") ?? "portal@atwell.com",
                                            subject: configuration.GetValue<string>("TitleResearch:Subject") ?? "Title Research Runsheet",
                                            body: body,
                                            recipients: new List<string> { entraUser },
                                            isHtml: true
                                        );
                                    }
                                    set.Status = setStatus;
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

        private async Task<Result<byte[]>> GenerateExcelFileAsync(List<Record> records, CancellationToken cancellationToken)
        {
            try
            {
                var response = new TitleResearchExtractionResponse
                {
                    Records = records.Select(record => new TitleResearchRecord
                    {
                        Instrument = record.Instrument,
                        Book = record.Book,
                        Page = record.Page,
                        Reception = record.Reception,
                        DocumentDate = record.DocumentDate,
                        FilingDate = record.FilingDate,
                        Grantor = record.Grantor,
                        Grantee = record.Grantee,
                        LegalDescription = record.LegalDescription,
                        Comments = record.Comments
                    }).ToList()
                };

                return Result.Success(await runsheetExporter.CreateXlsxAsync(response, cancellationToken));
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
