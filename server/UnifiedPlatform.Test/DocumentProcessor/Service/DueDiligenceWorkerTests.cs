using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Service.Workers;

namespace UnifiedPlatform.Test.DocumentProcessor.Service
{
    [TestClass]
    public class DueDiligenceWorkerTests
    {
        private Mock<ILogger<DueDiligenceWorker>> _loggerMock = null!;
        private Mock<IConfiguration> _configurationMock = null!;
        private Mock<IConfigurationService> _configurationServiceMock = null!;
        private Mock<IFileSystem> _fileSystemMock = null!;
        private Mock<IServiceScopeFactory> _scopeFactoryMock = null!;
        private Mock<IPythonScriptRunner> _pythonRunnerMock = null!;
        private Mock<BlobServiceClient> _blobServiceClientMock = null!;
        private Mock<BlobContainerClient> _containerClientMock = null!;
        private Mock<BlobClient> _blobClientMock = null!;
        private UnifiedPlatformDataContext _dbContext = null!;

        [TestInitialize]
        public void Initialize()
        {
            _loggerMock = new Mock<ILogger<DueDiligenceWorker>>();
            _configurationMock = new Mock<IConfiguration>();
            _configurationServiceMock = new Mock<IConfigurationService>();
            _fileSystemMock = new Mock<IFileSystem>();
            _scopeFactoryMock = new Mock<IServiceScopeFactory>();
            _pythonRunnerMock = new Mock<IPythonScriptRunner>();
            _blobServiceClientMock = new Mock<BlobServiceClient>();
            _containerClientMock = new Mock<BlobContainerClient>();
            _blobClientMock = new Mock<BlobClient>();
            var containerSectionMock = new Mock<IConfigurationSection>();
            containerSectionMock.SetupGet(x => x.Value).Returns("test-container");
            _configurationMock.Setup(x => x.GetSection("DueDiligence:ContainerName")).Returns(containerSectionMock.Object);

            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _dbContext = new UnifiedPlatformDataContext(options);

            var scopeMock = new Mock<IServiceScope>();
            var serviceProviderMock = new Mock<IServiceProvider>();

            _scopeFactoryMock.Setup(x => x.CreateScope()).Returns(scopeMock.Object);
            scopeMock.Setup(x => x.ServiceProvider).Returns(serviceProviderMock.Object);
            serviceProviderMock.Setup(x => x.GetService(typeof(UnifiedPlatformDataContext))).Returns(_dbContext);
            serviceProviderMock.Setup(x => x.GetService(typeof(IConfigurationService))).Returns(_configurationServiceMock.Object);
            serviceProviderMock.Setup(x => x.GetService(typeof(IFileSystem))).Returns(_fileSystemMock.Object);
            serviceProviderMock.Setup(x => x.GetService(typeof(IPythonScriptRunner))).Returns(_pythonRunnerMock.Object);

            _blobServiceClientMock.Setup(x => x.GetBlobContainerClient(It.IsAny<string>())).Returns(_containerClientMock.Object);
            _containerClientMock.Setup(x => x.GetBlobClient(It.IsAny<string>())).Returns(_blobClientMock.Object);
            _containerClientMock.Setup(x => x.CreateIfNotExistsAsync(
                    It.IsAny<PublicAccessType>(),
                    It.IsAny<IDictionary<string, string>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Mock.Of<Response<BlobContainerInfo>>());
            _containerClientMock.Setup(x => x.CreateIfNotExistsAsync(
                    It.IsAny<PublicAccessType>(),
                    It.IsAny<IDictionary<string, string>>(),
                    It.IsAny<BlobContainerEncryptionScopeOptions>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Mock.Of<Response<BlobContainerInfo>>());
            _blobClientMock.SetupGet(x => x.Uri)
                .Returns(new Uri("https://storage.blob.core.windows.net/test-container/test.zip"));
            _blobClientMock.Setup(x => x.DownloadTo(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, CancellationToken>((path, _) => File.WriteAllText(path, "{}"));
            _blobClientMock.Setup(x => x.UploadAsync(It.IsAny<Stream>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Mock.Of<Response<BlobContentInfo>>());
        }

        [TestMethod]
        public async Task ExecuteAsync_HappyPath_ProcessesPendingRequests()
        {
            // Arrange
            _configurationMock.Setup(x => x.GetSection(It.IsAny<string>())).Returns(new Mock<IConfigurationSection>().Object);
            _configurationMock.Setup(x => x[It.IsAny<string>()]).Returns("test-value");
            _configurationMock.Setup(x => x["DueDiligence:ContainerName"]).Returns("test-container");

            _fileSystemMock.Setup(x => x.GetCurrentDirectory()).Returns("C:\\temp");
            _fileSystemMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);

            var blobItem = BlobsModelFactory.BlobItem("test.zip");
            var pageable = Pageable<BlobItem>.FromPages(new[] { Page<BlobItem>.FromValues(new[] { blobItem }, null, Mock.Of<Response>()) });
            _containerClientMock.Setup(x => x.GetBlobs(It.IsAny<GetBlobsOptions>(), It.IsAny<CancellationToken>())).Returns(pageable);

            _pythonRunnerMock.Setup(x => x.GetPythonPath()).Returns("python");
            _pythonRunnerMock.Setup(x => x.GetWorkingDirectory()).Returns("C:\\scripts");
            _pythonRunnerMock.Setup(x => x.RunModuleAsync(It.IsAny<PythonModuleOptions>()))
                .ReturnsAsync(0);

            // Seed DB
            var service = new DueDiligenceService
            {
                Id = 1,
                Code = "SERVICE1",
                Name = "Service 1",
                Description = "Desc",
                BaseUrl = "http://service1",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequest = new DueDiligenceReportRequest
            {
                Id = 1,
                Status = "PENDING",
                ProjectName = "Test Project",
                ProjectNumber = "123",
                CompanyName = "Test Company",
                DrawnBy = "Tester",
                LogoUrl = "https://logo.com",
                MapScale = 1,
                IncludeReport = true,
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequestFile = new DueDiligenceReportRequestFile
            {
                Id = 1,
                ReportRequestId = 1,
                FileName = "test.zip",
                FileType = "zip",
                FileSize = 1024,
                FileUrl = "https://storage.blob.core.windows.net/container/test.zip",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequestService = new DueDiligenceReportRequestService
            {
                Id = 1,
                ReportRequestId = 1,
                ServiceId = 1,
                Service = service,
                Status = "PENDING",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            _dbContext.DueDiligenceServices.Add(service);
            _dbContext.DueDiligenceReportRequests.Add(reportRequest);
            _dbContext.DueDiligenceReportRequestFiles.Add(reportRequestFile);
            _dbContext.DueDiligenceReportRequestServices.Add(reportRequestService);
            await _dbContext.SaveChangesAsync();

            var worker = new DueDiligenceWorkerTestable(
                _loggerMock.Object,
                _configurationMock.Object,
                _scopeFactoryMock.Object,
                _blobServiceClientMock.Object
            );

            // Act
            await worker.PublicProcessPendingRequestsAsync(CancellationToken.None);

            // Assert
            var updatedRequest = await _dbContext.DueDiligenceReportRequests.FindAsync(1);
            Assert.IsNotNull(updatedRequest);
            Assert.AreEqual("COMPLETE", updatedRequest.Status);
            Assert.IsNotNull(updatedRequest.ProcessingStartedUtc);
            Assert.IsNotNull(updatedRequest.ProcessingCompletedUtc);

            _pythonRunnerMock.Verify(x => x.RunModuleAsync(It.Is<PythonModuleOptions>(o => o.Arguments.Contains("--config"))), Times.Once);

            _fileSystemMock.Verify(x => x.WriteAllText(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
            _blobClientMock.Verify(x => x.DownloadTo(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task ExecuteAsync_WhenReportRequestFileUrlIsInvalid_MarksRequestError()
        {
            _configurationMock.Setup(x => x["DueDiligence:ContainerName"]).Returns("test-container");
            _fileSystemMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            _pythonRunnerMock.Setup(x => x.GetPythonPath()).Returns("python");
            _pythonRunnerMock.Setup(x => x.GetWorkingDirectory()).Returns("C:\\scripts");

            var service = new DueDiligenceService
            {
                Id = 1,
                Code = "SERVICE1",
                Name = "Service 1",
                Description = "Desc",
                BaseUrl = "http://service1",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequest = new DueDiligenceReportRequest
            {
                Id = 1,
                Status = "PENDING",
                ProjectName = "Test Project",
                ProjectNumber = "123",
                CompanyName = "Test Company",
                DrawnBy = "Tester",
                LogoUrl = "https://logo.com",
                MapScale = 1,
                IncludeReport = true,
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequestFile = new DueDiligenceReportRequestFile
            {
                Id = 1,
                ReportRequestId = 1,
                FileName = @"..\bad.geojson",
                FileType = "geojson",
                FileSize = 1024,
                FileUrl = "not-a-valid-url",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequestService = new DueDiligenceReportRequestService
            {
                Id = 1,
                ReportRequestId = 1,
                ServiceId = 1,
                Service = service,
                Status = "PENDING",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            _dbContext.DueDiligenceServices.Add(service);
            _dbContext.DueDiligenceReportRequests.Add(reportRequest);
            _dbContext.DueDiligenceReportRequestFiles.Add(reportRequestFile);
            _dbContext.DueDiligenceReportRequestServices.Add(reportRequestService);
            await _dbContext.SaveChangesAsync();

            var worker = new DueDiligenceWorkerTestable(
                _loggerMock.Object,
                _configurationMock.Object,
                _scopeFactoryMock.Object,
                _blobServiceClientMock.Object
            );

            await worker.PublicProcessPendingRequestsAsync(CancellationToken.None);

            var updatedRequest = await _dbContext.DueDiligenceReportRequests.FindAsync(1);
            Assert.IsNotNull(updatedRequest);
            Assert.AreEqual("ERROR", updatedRequest.Status);
            Assert.IsNotNull(updatedRequest.ProcessingStartedUtc);
            Assert.IsNotNull(updatedRequest.ProcessingCompletedUtc);

            _blobClientMock.Verify(x => x.DownloadTo(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [TestMethod]
        public async Task ExecuteAsync_WhenOutputUploadFails_DoesNotMarkRequestComplete()
        {
            _configurationMock.Setup(x => x["DueDiligence:ContainerName"]).Returns("test-container");
            _fileSystemMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            _pythonRunnerMock.Setup(x => x.GetPythonPath()).Returns("python");
            _pythonRunnerMock.Setup(x => x.GetWorkingDirectory()).Returns("C:\\scripts");
            _pythonRunnerMock.Setup(x => x.RunModuleAsync(It.IsAny<PythonModuleOptions>())).ReturnsAsync(0);
            _blobClientMock.Setup(x => x.UploadAsync(It.IsAny<Stream>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("blob upload failed"));

            var service = new DueDiligenceService
            {
                Id = 1,
                Code = "SERVICE1",
                Name = "Service 1",
                Description = "Desc",
                BaseUrl = "http://service1",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequest = new DueDiligenceReportRequest
            {
                Id = 1,
                Status = "PENDING",
                ProjectName = "Test Project",
                ProjectNumber = "123",
                CompanyName = "Test Company",
                DrawnBy = "Tester",
                LogoUrl = "https://logo.com",
                MapScale = 1,
                IncludeReport = true,
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequestFile = new DueDiligenceReportRequestFile
            {
                Id = 1,
                ReportRequestId = 1,
                FileName = "input.geojson",
                FileType = "geojson",
                FileSize = 1024,
                FileUrl = "https://storage.example/duediligence/input-blob",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            var reportRequestService = new DueDiligenceReportRequestService
            {
                Id = 1,
                ReportRequestId = 1,
                ServiceId = 1,
                Service = service,
                Status = "PENDING",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            _dbContext.DueDiligenceServices.Add(service);
            _dbContext.DueDiligenceReportRequests.Add(reportRequest);
            _dbContext.DueDiligenceReportRequestFiles.Add(reportRequestFile);
            _dbContext.DueDiligenceReportRequestServices.Add(reportRequestService);
            await _dbContext.SaveChangesAsync();

            var worker = new DueDiligenceWorkerTestable(
                _loggerMock.Object,
                _configurationMock.Object,
                _scopeFactoryMock.Object,
                _blobServiceClientMock.Object
            );

            await worker.PublicProcessPendingRequestsAsync(CancellationToken.None);

            var updatedRequest = await _dbContext.DueDiligenceReportRequests.FindAsync(1);
            Assert.IsNotNull(updatedRequest);
            Assert.AreEqual("ERROR", updatedRequest.Status);
            Assert.IsNotNull(updatedRequest.ProcessingStartedUtc);
            Assert.IsNotNull(updatedRequest.ProcessingCompletedUtc);
            Assert.AreEqual(0, await _dbContext.DueDiligenceReportRequestOutputs.CountAsync());
        }
    }

    public class DueDiligenceWorkerTestable(
        ILogger<DueDiligenceWorker> logger,
        IConfiguration configuration,
        IServiceScopeFactory serviceScopeFactory,
        BlobServiceClient blobServiceClient)
        : DueDiligenceWorker(logger, configuration, serviceScopeFactory, blobServiceClient)
    {
        public Task PublicExecuteAsync(CancellationToken stoppingToken) => ExecuteAsync(stoppingToken);

        public Task PublicProcessPendingRequestsAsync(CancellationToken stoppingToken) => ProcessPendingRequestsAsync(stoppingToken);
    }
}
