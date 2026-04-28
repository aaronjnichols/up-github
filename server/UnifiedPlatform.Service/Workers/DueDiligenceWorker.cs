using System.IO.Compression;
using System.Text.Json;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Service.Models.DueDiligence;

namespace UnifiedPlatform.Service.Workers;

public class ReportRequestOutputSubmission
{
    public string Code { get; set; } = null!;
    public Dictionary<string, object>? Options { get; set; }
}

public class DueDiligenceWorker(
    ILogger<DueDiligenceWorker> logger,
    IConfiguration configuration,
    IServiceScopeFactory serviceScopeFactory,
    BlobServiceClient blobServiceClient
) : BackgroundService
{
    private static readonly string[] RequiredPromptTypes = ["SYSTEM", "REPORT_GUIDE"];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("DueDiligenceWorker running at: {time}", DateTimeOffset.Now);
                }

                using (var scope = serviceScopeFactory.CreateScope())
                {
                    var configurationService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();
                    var fileSystem = scope.ServiceProvider.GetRequiredService<IFileSystem>();
                    var pythonRunner = scope.ServiceProvider.GetRequiredService<IPythonScriptRunner>();
                    var tempPath = Path.Combine(AppContext.BaseDirectory, "due-diligence-temp");
                    Directory.CreateDirectory(tempPath);
                    var containerClient = blobServiceClient.GetBlobContainerClient(configuration.GetValue<string>("DueDiligence:ContainerName"));
                    await containerClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);

                    var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();

                    var pendingReportRequests = await dbContext.DueDiligenceReportRequests
                        .Include(x => x.DueDiligenceReportRequestServices)
                            .ThenInclude(x => x.Service)
                        .Include(x => x.DueDiligenceReportRequestFiles)
                        .Include(x => x.PromptProfile)
                        .Where(x => x.Status == "PENDING")
                        .ToListAsync(stoppingToken);

                    logger.LogInformation("Found {count} pending reports", pendingReportRequests.Count);
                    var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var pythonPath = pythonRunner.GetPythonPath();
                    var moduleName = "due_diligence_agent.orchestrator";
                    var pythonWorkingDirectory = Path.Combine(pythonRunner.GetWorkingDirectory(), "due_diligence_agent", "src");

                    foreach (var pendingReportRequest in pendingReportRequests)
                    {
                        var aoiFiles = pendingReportRequest.DueDiligenceReportRequestFiles.ToList();

                        if (aoiFiles.Count == 0)
                        {
                            pendingReportRequest.Status = "ERROR";
                            dbContext.SaveChanges();
                            logger.LogWarning("No files found for pending report request {id}", pendingReportRequest.Id);
                            continue;
                        }

                        var reportRequestFolder = Path.Combine(tempPath, pendingReportRequest.Id.ToString());
                        if (!fileSystem.DirectoryExists(reportRequestFolder))
                            fileSystem.CreateDirectory(reportRequestFolder);
                        Directory.CreateDirectory(reportRequestFolder);

                        var shouldZipAoiFiles = aoiFiles.Count > 1;
                        var aoiPath = string.Empty;
                        var createdZipFile = false;

                        foreach (var file in aoiFiles)
                        {
                            var blobName = new Uri(file.FileUrl).Segments.Last().TrimEnd('/');
                            var blobClient = containerClient.GetBlobClient(blobName);
                            var localFilePath = Path.Combine(reportRequestFolder, file.FileName);

                            if (string.IsNullOrEmpty(aoiPath))
                            {
                                aoiPath = localFilePath;
                            }

                            logger.LogInformation("Downloading {blobName} to {localFilePath}", blobName, localFilePath);
                            blobClient.DownloadTo(localFilePath, stoppingToken);
                        }

                        var zipFilePath = Path.Combine(tempPath, $"{pendingReportRequest.Id}.zip");

                        if (shouldZipAoiFiles)
                        {
                            if (File.Exists(zipFilePath))
                                File.Delete(zipFilePath);

                            logger.LogInformation("Creating ZIP file at {zipFilePath}", zipFilePath);
                            ZipFile.CreateFromDirectory(reportRequestFolder, zipFilePath);
                            Directory.EnumerateFiles(reportRequestFolder).ToList().ForEach(File.Delete);

                            aoiPath = zipFilePath;
                            createdZipFile = true;
                        }

                        List<Dataset> dataSets = new();
                        List<Exhibit> exhibits = new();
                        Dictionary<string, string>? reportPrompts = null;

                        foreach (var reportRequestService in pendingReportRequest.DueDiligenceReportRequestServices)
                        {
                            var serviceCode = reportRequestService.Service.Code;
                            var serviceOptions = reportRequestService.ServiceOptionsJson is null
                                ? null
                                : JsonSerializer.Deserialize<Dictionary<string, object>>(reportRequestService.ServiceOptionsJson);
                            dataSets.Add(new Dataset { Code = serviceCode, Options = serviceOptions });

                            if (reportRequestService.SelectedOutputsJson is not null)
                            {
                                var selectedOutputs = JsonSerializer.Deserialize<List<ReportRequestOutputSubmission>>(reportRequestService.SelectedOutputsJson, jsonOptions);

                                foreach (var selectOutput in selectedOutputs!)
                                {
                                    exhibits.Add(new Exhibit
                                    {
                                        Code = selectOutput.Code,
                                        Options = selectOutput.Options
                                    });
                                }
                            }
                        }

                        if (pendingReportRequest.IncludeReport)
                        {
                            reportPrompts = await ResolveReportPromptsAsync(dbContext, pendingReportRequest, stoppingToken);

                            if (reportPrompts is null)
                            {
                                pendingReportRequest.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                                pendingReportRequest.Status = "ERROR";
                                await dbContext.SaveChangesAsync(stoppingToken);
                                logger.LogError("No complete report prompt profile found for due diligence report request {id}", pendingReportRequest.Id);
                                continue;
                            }
                        }

                        var requestConfig = new Configuration
                        {
                            AoiPath = aoiPath,
                            OutputDir = reportRequestFolder,
                            ProjectName = pendingReportRequest.ProjectName,
                            ProjectNumber = pendingReportRequest.ProjectNumber,
                            CompanyName = pendingReportRequest.CompanyName,
                            DrawnBy = pendingReportRequest.DrawnBy,
                            LogoUrl = pendingReportRequest.LogoUrl,
                            MapScale = pendingReportRequest.MapScale,
                            IncludeReport = pendingReportRequest.IncludeReport,
                            ReportPrompts = reportPrompts,
                            Datasets = dataSets,
                            Exhibits = exhibits
                        };

                        var configFolder = Path.Combine(tempPath, "configs", pendingReportRequest.Id.ToString());
                        if (!fileSystem.DirectoryExists(configFolder))
                            fileSystem.CreateDirectory(configFolder);
                        Directory.CreateDirectory(configFolder);

                        var configFilePath = Path.Combine(configFolder, "config.json");
                        var configJson = JsonSerializer.Serialize(requestConfig, new JsonSerializerOptions { WriteIndented = true });
                        fileSystem.WriteAllText(configFilePath, configJson);

                        pendingReportRequest.ProcessingStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        pendingReportRequest.Status = "PROCESSING";

                        dbContext.SaveChanges();

                        var exitCode = -1;
                        try
                        {
                            exitCode = await pythonRunner.RunModuleAsync(new PythonModuleOptions
                            {
                                WorkingDirectory = pythonWorkingDirectory,
                                PythonPath = pythonPath,
                                ModuleName = moduleName,
                                Arguments = $"--config \"{configFilePath}\"",
                                OnOutput = (x) => logger.LogInformation(x),
                                OnError = (x) => logger.LogError(x),
                                StoppingToken = stoppingToken
                            });
                        }
                        finally
                        {
                            DeleteRuntimeConfigFolder(configFolder, pendingReportRequest.Id);
                        }

                        if (exitCode != 0)
                        {
                            pendingReportRequest.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            pendingReportRequest.Status = "ERROR";
                            await dbContext.SaveChangesAsync(stoppingToken);
                            logger.LogError(
                                "Due diligence python run failed for report request {Id} with exit code {ExitCode}",
                                pendingReportRequest.Id,
                                exitCode);
                            continue;
                        }

                        pendingReportRequest.ProcessingCompletedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        pendingReportRequest.Status = "COMPLETE";

                        var zipOutputFilePath = Path.Combine(tempPath, $"due_diligence_output_{pendingReportRequest.Id}.zip");
                        if (File.Exists(zipOutputFilePath))
                            File.Delete(zipOutputFilePath);
                        ZipFile.CreateFromDirectory(reportRequestFolder, zipOutputFilePath);

                        // Upload output zip to Azure Blob Storage
                        var outputFileName = $"due_diligence_output_{pendingReportRequest.Id}.zip";
                        var outputBlobClient = containerClient.GetBlobClient(outputFileName);

                        logger.LogInformation("Uploading output file {outputFileName} to Azure Blob Storage", outputFileName);


                        await UploadFileToBlobAsync(zipOutputFilePath, outputBlobClient, stoppingToken);

                        var outputFileInfo = new FileInfo(zipOutputFilePath);
                        var outputRecord = new DueDiligenceReportRequestOutput
                        {
                            ReportRequestId = pendingReportRequest.Id,
                            FileName = outputFileName,
                            FileType = "application/zip",
                            FileSize = outputFileInfo.Length,
                            FileUrl = outputBlobClient.Uri?.ToString() ?? string.Empty,
                            CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                            CreatedBy = pendingReportRequest.CreatedBy,
                            ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                            ModifiedBy = pendingReportRequest.CreatedBy,
                            IsDeleted = false
                        };

                        dbContext.DueDiligenceReportRequestOutputs.Add(outputRecord);
                        await dbContext.SaveChangesAsync(stoppingToken);

                        logger.LogInformation("Cleaning up temporary files for report request {id}", pendingReportRequest.Id);

                        try
                        {
                            if (createdZipFile && File.Exists(zipFilePath))
                                File.Delete(zipFilePath);

                            if (File.Exists(zipOutputFilePath))
                                File.Delete(zipOutputFilePath);

                            if (fileSystem.DirectoryExists(reportRequestFolder))
                                fileSystem.DeleteDirectory(reportRequestFolder, recursive: true);
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Failed to clean up temporary files for report request {id}", pendingReportRequest.Id);
                        }

                        try
                        {
                            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                            var recipients = new List<string>();

                            if (emailService is IUserService userService)
                            {
                                var userDetails = await userService.GetUserDetailsAsync(pendingReportRequest.CreatedBy);

                                if (!string.IsNullOrWhiteSpace(userDetails?.Email))
                                    recipients.Add(userDetails.Email);
                            }

                            if (recipients.Count == 0)
                                recipients.Add($"{pendingReportRequest.CreatedBy}@atwell.com");

                            var subject = $"Due diligence report ready: {pendingReportRequest.ProjectNumber} - {pendingReportRequest.ProjectName}";
                            var body =
                                $"Your due diligence report is ready.<br/><br/>" +
                                $"Project Number: {pendingReportRequest.ProjectNumber}<br/>" +
                                $"Project Name: {pendingReportRequest.ProjectName}<br/>" +
                                $"Download: <a href=\"{outputBlobClient.Uri}\">{outputFileName}</a>";

                            await emailService.SendEmailAsync(
                                configurationService.NotificationConfig.SystemSenderEmail,
                                subject,
                                body,
                                recipients,
                                true);
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Failed to send due diligence completion email for report request {id}", pendingReportRequest.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error in DueDiligenceWorker loop");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }

    private async Task UploadFileToBlobAsync(string filePath, BlobClient blobClient, CancellationToken cancellationToken)
    {
        await using var uploadStream = File.OpenRead(filePath);
        await blobClient.UploadAsync(uploadStream, overwrite: true, cancellationToken);
    }

    private void DeleteRuntimeConfigFolder(string configFolder, int reportRequestId)
    {
        try
        {
            if (Directory.Exists(configFolder))
            {
                Directory.Delete(configFolder, recursive: true);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to clean up runtime config files for report request {id}", reportRequestId);
        }
    }

    private static async Task<Dictionary<string, string>?> ResolveReportPromptsAsync(
        UnifiedPlatformDataContext dbContext,
        DueDiligenceReportRequest reportRequest,
        CancellationToken cancellationToken)
    {
        var snapshottedPrompts = await dbContext.DueDiligenceReportRequestPrompts
            .Include(x => x.Prompt)
            .Where(x => x.ReportRequestId == reportRequest.Id && !x.IsDeleted)
            .OrderByDescending(x => x.ModifiedUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        var resolvedPrompts = snapshottedPrompts
            .Where(x => !string.IsNullOrWhiteSpace(x.Prompt.Prompt))
            .GroupBy(x => x.PromptType.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First().Prompt.Prompt, StringComparer.OrdinalIgnoreCase);

        if (RequiredPromptTypes.All(resolvedPrompts.ContainsKey))
        {
            return BuildRequiredPromptDictionary(resolvedPrompts);
        }

        var promptProfileId = reportRequest.PromptProfileId;

        if (!promptProfileId.HasValue)
        {
            promptProfileId = await dbContext.DueDiligenceReportPromptProfiles
                .Where(x => !x.IsDeleted && x.IsActive && x.Code == "DEFAULT")
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (promptProfileId.HasValue)
            {
                reportRequest.PromptProfileId = promptProfileId;
            }
        }

        if (!promptProfileId.HasValue)
        {
            return null;
        }

        var prompts = await dbContext.DueDiligencePrompts
            .Where(x => x.PromptProfileId == promptProfileId.Value && !x.IsDeleted)
            .OrderByDescending(x => x.ModifiedUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        var latestPrompts = prompts
            .GroupBy(x => x.PromptType.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

        if (RequiredPromptTypes.Any(promptType =>
            !resolvedPrompts.ContainsKey(promptType) &&
            (!latestPrompts.TryGetValue(promptType, out var prompt) || string.IsNullOrWhiteSpace(prompt.Prompt))))
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        foreach (var promptType in RequiredPromptTypes)
        {
            if (resolvedPrompts.ContainsKey(promptType))
            {
                continue;
            }

            var prompt = latestPrompts[promptType];
            dbContext.DueDiligenceReportRequestPrompts.Add(new DueDiligenceReportRequestPrompt
            {
                ReportRequestId = reportRequest.Id,
                PromptId = prompt.Id,
                PromptType = promptType,
                CreatedUtc = now,
                CreatedBy = reportRequest.CreatedBy,
                ModifiedUtc = now,
                ModifiedBy = reportRequest.ModifiedBy,
                IsDeleted = false
            });
            resolvedPrompts[promptType] = prompt.Prompt;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return BuildRequiredPromptDictionary(resolvedPrompts);
    }

    private static Dictionary<string, string> BuildRequiredPromptDictionary(IReadOnlyDictionary<string, string> prompts)
    {
        return RequiredPromptTypes.ToDictionary(
            promptType => promptType,
            promptType => prompts[promptType],
            StringComparer.OrdinalIgnoreCase);
    }
}


