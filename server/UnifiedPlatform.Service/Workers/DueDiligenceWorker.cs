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
                            Datasets = dataSets,
                            Exhibits = exhibits
                        };

                        var logsFolder = Path.Combine(reportRequestFolder, "logs");
                        if (!fileSystem.DirectoryExists(logsFolder))
                            fileSystem.CreateDirectory(logsFolder);
                        Directory.CreateDirectory(logsFolder);

                        var configFilePath = Path.Combine(logsFolder, "config.json");
                        var configJson = JsonSerializer.Serialize(requestConfig, new JsonSerializerOptions { WriteIndented = true });
                        fileSystem.WriteAllText(configFilePath, configJson);

                        pendingReportRequest.ProcessingStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        pendingReportRequest.Status = "PROCESSING";

                        dbContext.SaveChanges();

                        var exitCode = await pythonRunner.RunModuleAsync(new PythonModuleOptions
                        {
                            WorkingDirectory = pythonWorkingDirectory,
                            PythonPath = pythonPath,
                            ModuleName = moduleName,
                            Arguments = $"--config \"{configFilePath}\"",
                            OnOutput = (x) => logger.LogInformation(x),
                            OnError = (x) => logger.LogError(x),
                            StoppingToken = stoppingToken
                        });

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
}


