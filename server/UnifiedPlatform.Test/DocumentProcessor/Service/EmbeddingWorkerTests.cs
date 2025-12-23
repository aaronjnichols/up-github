using System.Net;
using System.Text;
using System.Text.Json;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using UnifiedPlatform.DocumentProcessor.Service.Models;
using UnifiedPlatform.DocumentProcessor.Service.Services;
using UnifiedPlatform.DocumentProcessor.Service.Workers;

namespace UnifiedPlatform.Test.DocumentProcessor.Service;

[TestClass]
public class EmbeddingWorkerTests
{
    private Mock<ILogger<EmbeddingWorker>> _loggerMock = null!;
    private IConfiguration _configuration = null!;
    private Mock<IHttpClientFactory> _httpClientFactoryMock = null!;
    private Mock<BlobServiceClient> _blobServiceClientMock = null!;
    private Mock<QueueServiceClient> _queueServiceClientMock = null!;
    private Mock<IDocumentRepository> _documentRepositoryMock = null!;

    [TestInitialize]
    public void Setup()
    {
        _loggerMock = new Mock<ILogger<EmbeddingWorker>>();
        _httpClientFactoryMock = new Mock<IHttpClientFactory>();
        _blobServiceClientMock = new Mock<BlobServiceClient>();
        _queueServiceClientMock = new Mock<QueueServiceClient>();
        _documentRepositoryMock = new Mock<IDocumentRepository>();

        var myConfiguration = new Dictionary<string, string?>
        {
            {"AzureStorage:ConnectionString", "UseDevelopmentStorage=true"},
            {"AzureStorage:EmbeddingQueueName", "embedding"},
            {"AzureStorage:CompleteContainerName", "docproc-complete"},
            {"OpenAI:ApiKey", "test-key"},
            {"OpenAI:Endpoint", "https://api.openai.com/v1/embeddings"},
            {"OpenAI:Model", "text-embedding-3-small"}
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(myConfiguration)
            .Build();
    }

    [TestMethod]
    public async Task ExecuteAsync_WhenMessageReceived_ShouldProcessEmbedding()
    {
        // Arrange
        var queueClientMock = new Mock<QueueClient>();
        var containerClientMock = new Mock<BlobContainerClient>();

        var folderName = Guid.NewGuid().ToString();
        var message = QueuesModelFactory.QueueMessage(
            messageId: "msg1",
            popReceipt: "receipt1",
            messageText: folderName,
            dequeueCount: 1);

        _queueServiceClientMock.Setup(s => s.GetQueueClient(It.IsAny<string>())).Returns(queueClientMock.Object);
        _blobServiceClientMock.Setup(s => s.GetBlobContainerClient(It.IsAny<string>())).Returns(containerClientMock.Object);

        queueClientMock.SetupSequence(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Response.FromValue(new[] { message }, new Mock<Response>().Object))
            .ReturnsAsync(Response.FromValue(Array.Empty<QueueMessage>(), new Mock<Response>().Object));

        var blobItem = BlobsModelFactory.BlobItem($"{folderName}/test.json");
        var blobPage = Page<BlobItem>.FromValues(new[] { blobItem }, null, new Mock<Response>().Object);
        containerClientMock.Setup(c => c.GetBlobsAsync(It.IsAny<BlobTraits>(), It.IsAny<BlobStates>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(AsyncPageable<BlobItem>.FromPages(new[] { blobPage }));

        var blobClientMock = new Mock<BlobClient>();
        containerClientMock.Setup(c => c.GetBlobClient(It.IsAny<string>())).Returns(blobClientMock.Object);

        var doclingOutput = new DoclingOutput
        {
            Source = "test.pdf",
            Chunks = new List<DoclingChunk>
            {
                new DoclingChunk { Id = 1, Text = "Chunk 1" }
            }
        };
        var jsonContent = JsonSerializer.Serialize(doclingOutput);
        var contentBytes = Encoding.UTF8.GetBytes(jsonContent);

        blobClientMock.Setup(b => b.DownloadToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Callback<Stream, CancellationToken>((s, _) =>
            {
                s.Write(contentBytes, 0, contentBytes.Length);
            })
            .ReturnsAsync(new Mock<Response>().Object);

        _documentRepositoryMock.Setup(r => r.GetDocumentIdAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(123);

        // Mock HttpClient
        var handlerMock = new Mock<HttpMessageHandler>();
        var embeddingResponse = new EmbeddingResponse
        {
            Data = new List<EmbeddingData>
            {
                new EmbeddingData { Embedding = new List<float> { 0.1f, 0.2f } }
            }
        };
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(embeddingResponse), Encoding.UTF8, "application/json")
        };

        handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(responseMessage);

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var worker = new EmbeddingWorker(_loggerMock.Object, _configuration, _httpClientFactoryMock.Object, _blobServiceClientMock.Object, _queueServiceClientMock.Object, _documentRepositoryMock.Object);
        using var cts = new CancellationTokenSource();

        // Act
        var task = worker.StartAsync(cts.Token);
        await Task.Delay(500);
        await cts.CancelAsync();
        await task;

        // Assert
        _documentRepositoryMock.Verify(r => r.GetDocumentIdAsync(folderName, "test.pdf", It.IsAny<CancellationToken>()), Times.Once);
        _documentRepositoryMock.Verify(r => r.UpdateEmbeddingStartAsync(123, It.IsAny<CancellationToken>()), Times.Once);
        _documentRepositoryMock.Verify(r => r.StoreChunkEmbeddingAsync(123, It.IsAny<DoclingChunk>(), It.IsAny<List<float>>(), It.IsAny<CancellationToken>()), Times.Once);
        _documentRepositoryMock.Verify(r => r.UpdateEmbeddingEndAsync(123, It.IsAny<CancellationToken>()), Times.Once);
        queueClientMock.Verify(q => q.DeleteMessageAsync("msg1", "receipt1", It.IsAny<CancellationToken>()), Times.Once);
    }
}
