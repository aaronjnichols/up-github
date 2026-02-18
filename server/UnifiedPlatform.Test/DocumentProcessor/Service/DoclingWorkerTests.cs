using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.DocumentProcessor.Service.Services;
using UnifiedPlatform.DocumentProcessor.Service.Workers;

namespace UnifiedPlatform.Test.DocumentProcessor.Service;

[TestClass]
public class DoclingWorkerTests
{
    private Mock<ILogger<DoclingWorker>> _loggerMock = null!;
    private IConfiguration _configuration = null!;
    private Mock<BlobServiceClient> _blobServiceClientMock = null!;
    private Mock<QueueServiceClient> _queueServiceClientMock = null!;
    private Mock<IPythonScriptRunner> _pythonRunnerMock = null!;
    private Mock<IDocumentRepository> _documentRepositoryMock = null!;
    private Mock<IFileSystem> _fileSystemMock = null!;

    [TestInitialize]
    public void Setup()
    {
        _loggerMock = new Mock<ILogger<DoclingWorker>>();
        _blobServiceClientMock = new Mock<BlobServiceClient>();
        _queueServiceClientMock = new Mock<QueueServiceClient>();
        _pythonRunnerMock = new Mock<IPythonScriptRunner>();
        _documentRepositoryMock = new Mock<IDocumentRepository>();
        _fileSystemMock = new Mock<IFileSystem>();

        var myConfiguration = new Dictionary<string, string?>
        {
            {"AzureStorage:ConnectionString", "UseDevelopmentStorage=true"},
            {"AzureStorage:QueueName", "docproc"},
            {"AzureStorage:EmbeddingQueueName", "embedding"},
            {"AzureStorage:ContainerName", "docproc"},
            {"AzureStorage:CompleteContainerName", "docproc-complete"},
            {"AzureStorage:SqlConnectionString", "Server=localhost;Database=test;User Id=sa;Password=password;"}
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(myConfiguration)
            .Build();

        _pythonRunnerMock.Setup(r => r.GetPythonPath()).Returns("python.exe");
        _pythonRunnerMock.Setup(r => r.GetScriptPath(It.IsAny<string>())).Returns("script.py");
    }

    [TestCleanup]
    public void Cleanup()
    {
    }

    [TestMethod]
    public async Task ExecuteAsync_WhenMessageReceived_ShouldProcessFolder()
    {
        // Arrange
        var queueClientMock = new Mock<QueueClient>();
        var embeddingQueueClientMock = new Mock<QueueClient>();
        var containerClientMock = new Mock<BlobContainerClient>();
        var completeContainerClientMock = new Mock<BlobContainerClient>();

        var processingId = Guid.NewGuid();
        var message = QueuesModelFactory.QueueMessage(
            messageId: "msg1",
            popReceipt: "receipt1",
            messageText: processingId.ToString(),
            dequeueCount: 1);

        _queueServiceClientMock.Setup(s => s.GetQueueClient(It.IsAny<string>()))
            .Returns((string name) => name == "docproc" ? queueClientMock.Object : embeddingQueueClientMock.Object);

        _blobServiceClientMock.Setup(s => s.GetBlobContainerClient(It.IsAny<string>()))
            .Returns((string name) => name == "docproc" ? containerClientMock.Object : completeContainerClientMock.Object);

        queueClientMock.SetupSequence(q => q.ReceiveMessagesAsync(It.IsAny<int>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Response.FromValue(new[] { message }, new Mock<Response>().Object))
            .ReturnsAsync(Response.FromValue(Array.Empty<QueueMessage>(), new Mock<Response>().Object));

        var blobItem = BlobsModelFactory.BlobItem($"{processingId}/test.pdf");
        var blobPage = Page<BlobItem>.FromValues(new[] { blobItem }, null, new Mock<Response>().Object);
        containerClientMock.Setup(c => c.GetBlobsAsync(It.IsAny<BlobTraits>(), It.IsAny<BlobStates>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(AsyncPageable<BlobItem>.FromPages(new[] { blobPage }));

        var blobClientMock = new Mock<BlobClient>();
        containerClientMock.Setup(c => c.GetBlobClient(It.IsAny<string>())).Returns(blobClientMock.Object);

        var completeBlobClientMock = new Mock<BlobClient>();
        completeContainerClientMock.Setup(c => c.GetBlobClient(It.IsAny<string>())).Returns(completeBlobClientMock.Object);

        _fileSystemMock.Setup(f => f.GetCurrentDirectory()).Returns("C:\\test");
        _fileSystemMock.SetupSequence(f => f.GetFiles(It.IsAny<string>(), "*.*"))
            .Returns([$"C:\\test\\temp\\{processingId}\\test.pdf"])
            .Returns([$"C:\\test\\temp\\{processingId}\\test.pdf", $"C:\\test\\temp\\{processingId}\\test.md", $"C:\\test\\temp\\{processingId}\\test.json", $"C:\\test\\temp\\{processingId}\\test.html"]);
        _fileSystemMock.Setup(f => f.OpenRead(It.IsAny<string>())).Returns(new MemoryStream("test"u8.ToArray()));

        _pythonRunnerMock.Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var worker = new DoclingWorker(_loggerMock.Object, _configuration, _blobServiceClientMock.Object, _queueServiceClientMock.Object, _pythonRunnerMock.Object, _documentRepositoryMock.Object, _fileSystemMock.Object);
        using var cts = new CancellationTokenSource();

        // Act
        var task = worker.StartAsync(cts.Token);
        await Task.Delay(500);
        await cts.CancelAsync();
        await task;

        // Assert
        blobClientMock.Verify(b => b.DownloadToAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _pythonRunnerMock.Verify(r => r.RunAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()), Times.Once);
        _fileSystemMock.Verify(f => f.CreateDirectory(It.IsAny<string>()), Times.Once);
        _fileSystemMock.Verify(f => f.DeleteDirectory(It.IsAny<string>(), true), Times.Once);
        completeBlobClientMock.Verify(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        queueClientMock.Verify(q => q.DeleteMessageAsync("msg1", "receipt1", It.IsAny<CancellationToken>()), Times.Once);
        embeddingQueueClientMock.Verify(q => q.SendMessageAsync(processingId.ToString(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
