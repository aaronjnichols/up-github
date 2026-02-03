using System.Text;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.ProjectFolderCreator.Worker
{
    public class Worker(
        ILogger<Worker> logger,
        IConfiguration configuration,
        IServiceScopeFactory serviceScopeFactory,
        BlobServiceClient blobServiceClient) : BackgroundService
    {
        private readonly string _containerName = configuration.GetValue<string>("ProjectFolderCreatorContainerName") ?? "portal-projectfoldercreator";

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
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
                                string projectFolderPath = string.IsNullOrEmpty(queuedItem.ParentFolderName)
                                    ? $"\\\\{queuedItem.ServerName}\\{queuedItem.BaseDirectory}\\{queuedItem.ProjectNumber} - {queuedItem.ProjectName}"
                                    : $"\\\\{queuedItem.ServerName}\\{queuedItem.BaseDirectory}\\{queuedItem.ParentFolderName}\\{queuedItem.ProjectNumber} - {queuedItem.ProjectName}";

                                log.AppendLine($"Checking if '{projectFolderPath}' already exists");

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

                await Task.Delay(60_000, stoppingToken);
            }
        }

        private void SetQueueEntryAsErrored(ProjectFolderCreatorProjectFolderQueueEntry queueEntry, StringBuilder log)
        {
            queueEntry.IsErrored = true;
            queueEntry.Log = log.ToString();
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
