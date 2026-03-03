using System.Diagnostics;
using System.Text;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.Service.Workers
{
    public class ProjectFolderCreatorWorker(
        ILogger<ProjectFolderCreatorWorker> logger,
        IConfigurationService configurationService,
        IServiceScopeFactory serviceScopeFactory,
        BlobServiceClient blobServiceClient) : BackgroundService
    {
        private readonly string _containerName = configurationService.ProjectFolderCreatorConfig.ContainerName;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                    }

                    using (var scope = serviceScopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();

                        var queuedItems = await dbContext.ProjectFolderCreatorProjectFolderQueueEntries
                            .Where(x =>
                                x.IsCompleted == false &&
                                x.IsErrored == false &&
                                x.IsDeleted == false
                            )
                            .ToListAsync(stoppingToken);

                        if (queuedItems.Any())
                        {
                            foreach (var queuedItem in queuedItems)
                            {
                                var log = new StringBuilder();

                                try
                                {
                                    string serverBasePath = BuildServerBasePath(queuedItem);
                                    if (!Directory.Exists(serverBasePath))
                                    {
                                        log.AppendLine($"'{serverBasePath}' does not exist. Cannot create project folder.");
                                        SetQueueEntryAsErrored(queuedItem, log);
                                        await dbContext.SaveChangesAsync(stoppingToken);
                                        continue;
                                    }

                                    if (!string.IsNullOrWhiteSpace(queuedItem.ParentFolderName))
                                    {
                                        var parentFolderPath = Path.Combine(serverBasePath, queuedItem.ParentFolderName.Trim());
                                        if (!Directory.Exists(parentFolderPath))
                                        {
                                            Directory.CreateDirectory(parentFolderPath);
                                            log.AppendLine($"Created parent folder: {parentFolderPath}");
                                        }
                                    }

                                    string projectFolderPath = BuildProjectFolderPath(queuedItem);

                                    if (Directory.Exists(projectFolderPath))
                                    {
                                        log.AppendLine($"'{projectFolderPath} exists. Skipping creation.");
                                        SetQueueEntryAsErrored(queuedItem, log);
                                        await dbContext.SaveChangesAsync(stoppingToken);
                                        continue;
                                    }

                                    Directory.CreateDirectory(projectFolderPath);

                                    var foldersToCreate = await dbContext.ProjectFolderCreatorFolders
                                        .Where(x =>
                                            x.IsDeleted == false &&
                                            x.StandardId == queuedItem.StandardId
                                        )
                                        .ToListAsync(stoppingToken);

                                    var filesToCreate = await dbContext.ProjectFolderCreatorFiles
                                        .Include(x => x.FileAttachment)
                                        .Where(x =>
                                            x.IsDeleted == false &&
                                            x.StandardId == queuedItem.StandardId
                                        )
                                        .ToListAsync(stoppingToken);

                                    log.AppendLine($"Creating project hierarchy with {foldersToCreate.Count} folders and {filesToCreate.Count} files");

                                    await CreateProjectHierarchy(projectFolderPath, foldersToCreate, filesToCreate, log);

                                    if (!string.IsNullOrWhiteSpace(queuedItem.ScriptPath))
                                    {
                                        await RunPostCreationScript(queuedItem.ScriptPath, projectFolderPath, log);
                                    }

                                    queuedItem.IsCompleted = true;
                                    queuedItem.Log = log.ToString();
                                    await dbContext.SaveChangesAsync(stoppingToken);

                                    logger.LogInformation($"Successfully processed queued item {queuedItem.Id}");
                                }
                                catch (Exception ex)
                                {
                                    log.AppendLine($"Exception encountered: {ex.Message}");
                                    logger.LogCritical(ex, $"Exception encountered while processing queued item {queuedItem.Id}: {ex.Message}");
                                    SetQueueEntryAsErrored(queuedItem, log);
                                    await dbContext.SaveChangesAsync(stoppingToken);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Unexpected error in ProjectFolderCreatorWorker loop");
                }

                await Task.Delay(60_000, stoppingToken);
            }
        }

        private static string BuildProjectFolderPath(ProjectFolderCreatorProjectFolderQueueEntry queueEntry)
        {
            var basePath = BuildServerBasePath(queueEntry);
            var projectFolderName = queueEntry.ProjectNumber.Trim();
            var projectName = queueEntry.ProjectName.Trim();

            if (!string.IsNullOrWhiteSpace(projectName))
            {
                projectFolderName = $"{projectFolderName} {projectName}";
            }

            if (!string.IsNullOrWhiteSpace(queueEntry.ParentFolderName))
            {
                return Path.Combine(basePath, queueEntry.ParentFolderName.Trim(), projectFolderName);
            }

            return Path.Combine(basePath, projectFolderName);
        }

        private static string BuildServerBasePath(ProjectFolderCreatorProjectFolderQueueEntry queueEntry)
        {
            return $"\\\\{queueEntry.ServerName}\\{queueEntry.BaseDirectory}";
        }

        private void SetQueueEntryAsErrored(ProjectFolderCreatorProjectFolderQueueEntry queueEntry, StringBuilder log)
        {
            queueEntry.IsErrored = true;
            queueEntry.Log = log.ToString();
        }

        private async Task RunPostCreationScript(string scriptPath, string projectFolderPath, StringBuilder log)
        {
            log.AppendLine($"Executing post-creation script: {scriptPath}");

            if (!File.Exists(scriptPath))
            {
                log.AppendLine($"Error: Script file not found at {scriptPath}");
                return;
            }

            try
            {
                var processStartInfo = new ProcessStartInfo
                {
                    FileName = scriptPath.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase) ? "powershell.exe" : scriptPath,
                    Arguments = scriptPath.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase) ? $"-ExecutionPolicy Bypass -File \"{scriptPath}\" \"{projectFolderPath}\"" : $"\"{projectFolderPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = processStartInfo };
                process.Start();

                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                await process.WaitForExitAsync();

                if (!string.IsNullOrWhiteSpace(output))
                {
                    log.AppendLine("Script Output:");
                    log.AppendLine(output);
                }

                if (!string.IsNullOrWhiteSpace(error))
                {
                    log.AppendLine("Script Error:");
                    log.AppendLine(error);
                }

                log.AppendLine($"Script exited with code: {process.ExitCode}");
            }
            catch (Exception ex)
            {
                log.AppendLine($"Error executing script: {ex.Message}");
                logger.LogError(ex, $"Error executing script '{scriptPath}': {ex.Message}");
            }
        }

        private async Task CreateProjectHierarchy(
            string basePath,
            List<ProjectFolderCreatorFolder> folders,
            List<ProjectFolderCreatorFile> files,
            StringBuilder log)
        {
            foreach (var folder in folders.OrderBy(f => f.ParentFolderId))
            {
                try
                {
                    string folderPath;

                    if (folder.ParentFolderId.HasValue)
                    {
                        var parentFolder = folders.FirstOrDefault(f => f.Id == folder.ParentFolderId);
                        if (parentFolder == null)
                        {
                            log.AppendLine($"Warning: Parent folder not found for folder '{folder.Name}'");
                            continue;
                        }
                        folderPath = Path.Combine(basePath, GetFolderPath(folder, folders));
                    }
                    else
                    {
                        folderPath = Path.Combine(basePath, folder.Name);
                    }

                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                        log.AppendLine($"Created folder: {folderPath}");
                    }
                }
                catch (Exception ex)
                {
                    log.AppendLine($"Error creating folder '{folder.Name}': {ex.Message}");
                    logger.LogError(ex, $"Error creating folder '{folder.Name}': {ex.Message}");
                }
            }

            var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);

            foreach (var file in files)
            {
                try
                {
                    string filePath;

                    if (file.FolderId.HasValue)
                    {
                        var folder = folders.FirstOrDefault(f => f.Id == file.FolderId);
                        if (folder == null)
                        {
                            log.AppendLine($"Warning: Folder not found for file '{file.Name}'");
                            continue;
                        }
                        filePath = Path.Combine(basePath, GetFolderPath(folder, folders), file.Name);
                    }
                    else
                    {
                        filePath = Path.Combine(basePath, file.Name);
                    }

                    var blobClient = containerClient.GetBlobClient(file.FileAttachment.UniqueId.ToString());
                    var download = await blobClient.DownloadAsync();

                    using (var fileStream = File.Create(filePath))
                    {
                        await download.Value.Content.CopyToAsync(fileStream);
                    }

                    log.AppendLine($"Created file: {filePath}");
                }
                catch (Exception ex)
                {
                    log.AppendLine($"Error creating file '{file.Name}': {ex.Message}");
                    logger.LogError(ex, $"Error creating file '{file.Name}': {ex.Message}");
                }
            }

            log.AppendLine("Project folder created successfully.");
        }

        private string GetFolderPath(ProjectFolderCreatorFolder folder, List<ProjectFolderCreatorFolder> allFolders)
        {
            var pathParts = new List<string> { folder.Name };

            var currentFolder = folder;
            while (currentFolder.ParentFolderId.HasValue)
            {
                var parentFolder = allFolders.FirstOrDefault(f => f.Id == currentFolder.ParentFolderId);
                if (parentFolder == null)
                    break;

                pathParts.Insert(0, parentFolder.Name);
                currentFolder = parentFolder;
            }

            return Path.Combine(pathParts.ToArray());
        }
    }
}
