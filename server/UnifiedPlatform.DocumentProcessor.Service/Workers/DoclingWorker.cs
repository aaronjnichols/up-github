using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.DocumentProcessor.Service.Models;
using UnifiedPlatform.DocumentProcessor.Service.Services;

namespace UnifiedPlatform.DocumentProcessor.Service.Workers
{
    public class DoclingWorker : BackgroundService
    {
        private readonly ILogger<DoclingWorker> _logger;
        private readonly IConfiguration _configuration;
        private readonly BlobServiceClient _blobServiceClient;
        private readonly QueueServiceClient _queueServiceClient;
        private readonly IPythonScriptRunner _pythonRunner;
        private readonly IDocumentRepository _documentRepository;
        private readonly IFileSystem _fileSystem;
        private readonly string _connectionString;
        private readonly string _queueName;
        private readonly string _embeddingQueueName;
        private readonly string _containerName;
        private readonly string _completeContainerName;
        private readonly string _pythonPath;
        private readonly string _scriptPath;
        private readonly ProcessingOptions _options;

        public DoclingWorker(
            ILogger<DoclingWorker> logger,
            IConfiguration configuration,
            BlobServiceClient blobServiceClient,
            QueueServiceClient queueServiceClient,
            IPythonScriptRunner pythonRunner,
            IDocumentRepository documentRepository,
            IFileSystem fileSystem)
        {
            _logger = logger;
            _configuration = configuration;
            _blobServiceClient = blobServiceClient;
            _queueServiceClient = queueServiceClient;
            _pythonRunner = pythonRunner;
            _documentRepository = documentRepository;
            _fileSystem = fileSystem;

            _connectionString = _configuration.GetValue<string>("AzureStorage:ConnectionString") ?? "UseDevelopmentStorage=true";
            _queueName = _configuration.GetValue<string>("AzureStorage:QueueName") ?? "docproc";
            _embeddingQueueName = _configuration.GetValue<string>("AzureStorage:EmbeddingQueueName") ?? "embedding";
            _containerName = _configuration.GetValue<string>("AzureStorage:ContainerName") ?? "docproc";
            _completeContainerName = _configuration.GetValue<string>("AzureStorage:CompleteContainerName") ?? "docproc-complete";

            _options = _configuration.GetSection("ProcessingOptions").Get<ProcessingOptions>() ?? new ProcessingOptions();

            if (_connectionString == "UseDevelopmentStorage=true")
            {
                _logger.LogWarning("Using Azure Storage Emulator (UseDevelopmentStorage=true). Ensure it is running.");
            }
            else
            {
                _logger.LogInformation("Using Azure Storage Connection String: {ConnectionString}...", _connectionString.Substring(0, Math.Min(_connectionString.Length, 30)));
            }

            _pythonPath = _pythonRunner.GetPythonPath();
            _scriptPath = _pythonRunner.GetScriptPath("process_doc.py");
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Worker started at: {time}", DateTimeOffset.Now);

            var queueClient = _queueServiceClient.GetQueueClient(_queueName);
            var embeddingQueueClient = _queueServiceClient.GetQueueClient(_embeddingQueueName);
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            var completeContainerClient = _blobServiceClient.GetBlobContainerClient(_completeContainerName);

            var queueCreateTask = queueClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);
            if (queueCreateTask != null) await queueCreateTask;

            var embeddingQueueCreateTask = embeddingQueueClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);
            if (embeddingQueueCreateTask != null) await embeddingQueueCreateTask;

            var containerCreateTask = containerClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);
            if (containerCreateTask != null) await containerCreateTask;

            var completeContainerCreateTask = completeContainerClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);
            if (completeContainerCreateTask != null) await completeContainerCreateTask;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    QueueMessage[] messages = await queueClient.ReceiveMessagesAsync(maxMessages: 1, cancellationToken: stoppingToken);

                    if (messages.Length > 0)
                    {
                        var message = messages[0];
                        var guidString = message.MessageText;

                        if (Guid.TryParse(guidString, out Guid processingId))
                        {
                            _logger.LogInformation("Processing message: {Guid}", processingId);
                            await ProcessFolderAsync(processingId.ToString(), containerClient, completeContainerClient, stoppingToken);
                            await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt, stoppingToken);

                            _logger.LogInformation("Sending message to embedding queue: {Guid}", processingId);
                            await embeddingQueueClient.SendMessageAsync(processingId.ToString(), stoppingToken);
                        }
                        else
                        {
                            _logger.LogWarning("Invalid message format: {Message}", guidString);
                            await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt, stoppingToken);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error in DoclingWorker loop");
                }

                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
        }

        private async Task ProcessFolderAsync(string folderName, BlobContainerClient containerClient, BlobContainerClient completeContainerClient, CancellationToken stoppingToken)
        {
            var tempPath = Path.Combine(_fileSystem.GetCurrentDirectory(), "temp", folderName);
            _fileSystem.CreateDirectory(tempPath);

            try
            {
                await foreach (var blobItem in containerClient.GetBlobsAsync(Azure.Storage.Blobs.Models.BlobTraits.None, Azure.Storage.Blobs.Models.BlobStates.None, $"{folderName}/", stoppingToken))
                {
                    var blobClient = containerClient.GetBlobClient(blobItem.Name);
                    var fileName = Path.GetFileName(blobItem.Name);
                    var localFilePath = Path.Combine(tempPath, fileName);

                    _logger.LogInformation("Downloading {BlobName} to {LocalPath}", blobItem.Name, localFilePath);
                    await blobClient.DownloadToAsync(localFilePath, stoppingToken);

                    await _documentRepository.UpdateChunkingStartAsync(folderName, fileName, stoppingToken);

                    var filesBeforeProcessing = new HashSet<string>(_fileSystem.GetFiles(tempPath, "*.*"));

                    await RunPythonScriptAsync(localFilePath, tempPath, stoppingToken);

                    var filesAfterProcessing = _fileSystem.GetFiles(tempPath, "*.*");
                    var newFiles = filesAfterProcessing.Where(f => !filesBeforeProcessing.Contains(f)).ToList();

                    var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fileName);

                    foreach (var filePath in newFiles)
                    {
                        var generatedFileName = Path.GetFileName(filePath);
                        var blobPath = $"{folderName}/{fileNameWithoutExt}/{generatedFileName}";
                        var blobClientUpload = completeContainerClient.GetBlobClient(blobPath);

                        _logger.LogInformation("Uploading {FileName} to {ContainerName}/{BlobPath}", generatedFileName, _completeContainerName, blobPath);
                        using var uploadFileStream = _fileSystem.OpenRead(filePath);
                        await blobClientUpload.UploadAsync(uploadFileStream, overwrite: true, cancellationToken: stoppingToken);
                    }

                    await _documentRepository.UpdateChunkingEndAsync(folderName, fileName, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing folder {FolderName}", folderName);
            }
            finally
            {
                _fileSystem.DeleteDirectory(tempPath, true);
            }
        }

        private async Task RunPythonScriptAsync(string inputFilePath, string outputDir, CancellationToken stoppingToken)
        {
            var outputMdPath = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(inputFilePath)}.md");
            var outputJsonPath = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(inputFilePath)}.json");
            var outputHtmlPath = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(inputFilePath)}.html");

            var configArgs = $"--chunking-strategy {_options.ChunkingStrategy} " +
                         $"--max-chunk-tokens {_options.MaxChunkTokens} " +
                         $"--preserve-structure {(_options.PreserveStructure ? "true" : "false")} " +
                         $"--pdf-table-handling {_options.PdfTableHandling} " +
                         $"--ocr-enabled {(_options.OcrEnabled ? "true" : "false")} " +
                         $"--export-format {_options.ExportFormat}";

            var arguments = $"\"{inputFilePath}\" \"{outputMdPath}\" \"{outputJsonPath}\" \"{outputHtmlPath}\" {configArgs}";

            var exitCode = await _pythonRunner.RunAsync(_pythonPath, _scriptPath, arguments,
                output =>
                {
                    if (output.TrimStart().StartsWith("{\"type\": \"progress\""))
                    {
                        try
                        {
                            var progress = JsonSerializer.Deserialize<PythonProgress>(output);
                            if (progress != null)
                            {
                                _logger.LogInformation("Python Progress: {Message} ({Percentage}%)", progress.Message, progress.Percentage);
                            }
                        }
                        catch
                        {
                            _logger.LogInformation("Python Output: {Data}", output);
                        }
                    }
                    else
                    {
                        _logger.LogInformation("Python Output: {Data}", output);
                    }
                },
                error =>
                {
                    if (error.Contains("Error", StringComparison.OrdinalIgnoreCase) ||
                        error.Contains("Exception", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogWarning("Python Error: {Data}", error);
                    }
                    else
                    {
                        _logger.LogInformation("Python Diagnostic: {Data}", error);
                    }
                },
                stoppingToken);

            if (exitCode != 0)
            {
                _logger.LogError("Python script failed for {File} with exit code {ExitCode}", inputFilePath, exitCode);
            }
            else
            {
                _logger.LogInformation("Successfully processed {File}", inputFilePath);
            }
        }
    }
}

