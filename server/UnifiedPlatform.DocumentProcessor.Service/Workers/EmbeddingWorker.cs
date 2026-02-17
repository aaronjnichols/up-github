using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UnifiedPlatform.DocumentProcessor.Service.Models;
using UnifiedPlatform.DocumentProcessor.Service.Services;

namespace UnifiedPlatform.DocumentProcessor.Service.Workers
{
    public class EmbeddingWorker : BackgroundService
    {
        private readonly ILogger<EmbeddingWorker> _logger;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly BlobServiceClient _blobServiceClient;
        private readonly QueueServiceClient _queueServiceClient;
        private readonly IDocumentRepository _documentRepository;
        private readonly string _connectionString;
        private readonly string _embeddingQueueName;
        private readonly string _completeContainerName;
        private readonly string _openAiApiKey;
        private readonly string _openAiEndpoint;
        private readonly string _openAiModel;

        public EmbeddingWorker(
            ILogger<EmbeddingWorker> logger,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            BlobServiceClient blobServiceClient,
            QueueServiceClient queueServiceClient,
            IDocumentRepository documentRepository)
        {
            _logger = logger;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _blobServiceClient = blobServiceClient;
            _queueServiceClient = queueServiceClient;
            _documentRepository = documentRepository;

            _connectionString = _configuration.GetValue<string>("AzureStorage:ConnectionString") ?? "UseDevelopmentStorage=true";
            _embeddingQueueName = _configuration.GetValue<string>("AzureStorage:EmbeddingQueueName") ?? "embedding";
            _completeContainerName = _configuration.GetValue<string>("AzureStorage:CompleteContainerName") ?? "docproc-complete";

            _openAiApiKey = _configuration.GetValue<string>("OpenAI:ApiKey") ?? string.Empty;
            _openAiEndpoint = _configuration.GetValue<string>("OpenAI:Endpoint") ?? "https://api.openai.com/v1/embeddings";
            _openAiModel = _configuration.GetValue<string>("OpenAI:Model") ?? "text-embedding-3-small";
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("EmbeddingWorker started at: {time}", DateTimeOffset.Now);

            var queueClient = _queueServiceClient.GetQueueClient(_embeddingQueueName);
            var completeContainerClient = _blobServiceClient.GetBlobContainerClient(_completeContainerName);

            var queueCreateTask = queueClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);
            if (queueCreateTask != null) await queueCreateTask;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    QueueMessage[] messages = await queueClient.ReceiveMessagesAsync(maxMessages: 1, cancellationToken: stoppingToken);

                    if (messages.Length > 0)
                    {
                        var message = messages[0];
                        var folderName = message.MessageText;

                        _logger.LogInformation("Processing embedding for folder: {FolderName}", folderName);

                        await ProcessEmbeddingAsync(folderName, completeContainerClient, stoppingToken);

                        await queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt, stoppingToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in EmbeddingWorker while polling queue.");
                }

                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
        }

        private async Task ProcessEmbeddingAsync(string folderName, BlobContainerClient containerClient, CancellationToken stoppingToken)
        {
            try
            {
                await foreach (var blobItem in containerClient.GetBlobsAsync(Azure.Storage.Blobs.Models.BlobTraits.None, Azure.Storage.Blobs.Models.BlobStates.None, $"{folderName}/", stoppingToken))
                {
                    if (blobItem.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogInformation("Downloading JSON for embedding: {BlobName}", blobItem.Name);

                        var blobClient = containerClient.GetBlobClient(blobItem.Name);
                        using var ms = new MemoryStream();
                        await blobClient.DownloadToAsync(ms, stoppingToken);
                        ms.Position = 0;
                        var jsonContent = Encoding.UTF8.GetString(ms.ToArray());

                        var doclingOutput = JsonSerializer.Deserialize<DoclingOutput>(jsonContent);

                        if (doclingOutput != null)
                        {
                            _logger.LogInformation("Successfully parsed JSON for {Source}. Found {ChunkCount} chunks.",
                                doclingOutput.Source, doclingOutput.Chunks.Count);

                            var sourceFileName = Path.GetFileName(doclingOutput.Source);
                            int documentId = await _documentRepository.GetDocumentIdAsync(folderName, sourceFileName, stoppingToken);

                            await _documentRepository.UpdateEmbeddingStartAsync(documentId, stoppingToken);

                            foreach (var chunk in doclingOutput.Chunks)
                            {
                                if (string.IsNullOrWhiteSpace(chunk.Text)) continue;

                                _logger.LogInformation("Generating embedding for chunk {ChunkId} ({Length} chars)", chunk.Id, chunk.Text.Length);

                                var embedding = await GetEmbeddingAsync(chunk.Text, stoppingToken);

                                if (embedding != null)
                                {
                                    _logger.LogInformation("Successfully generated embedding for chunk {ChunkId}. Vector size: {Size}",
                                        chunk.Id, embedding.Count);

                                    await _documentRepository.StoreChunkEmbeddingAsync(documentId, chunk, embedding, stoppingToken);

                                    _logger.LogInformation("Stored chunk {ChunkId} in SQL Server.", chunk.Id);
                                }
                            }

                            await _documentRepository.UpdateEmbeddingEndAsync(documentId, stoppingToken);
                        }
                        else
                        {
                            _logger.LogWarning("Failed to deserialize JSON for blob: {BlobName}", blobItem.Name);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing embedding for folder {FolderName}", folderName);
            }
        }

        private async Task<List<float>?> GetEmbeddingAsync(string text, CancellationToken stoppingToken)
        {
            try
            {
                using var client = _httpClientFactory.CreateClient();

                if (!string.IsNullOrWhiteSpace(_openAiApiKey))
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _openAiApiKey);

                var request = new EmbeddingRequest
                {
                    Input = text,
                    Model = _openAiModel
                };

                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(_openAiEndpoint, content, stoppingToken);

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync(stoppingToken);
                    _logger.LogError("OpenAI API error: {StatusCode} - {Error}", response.StatusCode, error);
                    return null;
                }

                var responseJson = await response.Content.ReadAsStringAsync(stoppingToken);
                var embeddingResponse = JsonSerializer.Deserialize<EmbeddingResponse>(responseJson);

                return embeddingResponse?.Data.FirstOrDefault()?.Embedding;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while calling OpenAI embeddings API.");
                return null;
            }
        }
    }
}

