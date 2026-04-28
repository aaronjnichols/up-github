using System.Text.Json;
using Azure.Storage.Blobs;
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
        private string _capturedConfigPath = string.Empty;
        private string _capturedConfigJson = string.Empty;
        private string _capturedPythonArguments = string.Empty;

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
        }

        [TestMethod]
        public async Task ExecuteAsync_SingleZip_AoiPathPassesThrough()
        {
            await ExecuteWorkerAsync(new[]
            {
                CreateFile(1, 1, "site.zip", "application/zip"),
            });

            var aoiPath = GetAoiPathFromConfig();
            Assert.AreEqual("site.zip", Path.GetFileName(aoiPath));
            Assert.IsFalse(aoiPath.EndsWith("1.zip", StringComparison.OrdinalIgnoreCase));
            await AssertWorkerCompletedAsync(1, 1);
        }

        [TestMethod]
        public async Task ExecuteAsync_SingleGeoJson_AoiPathPassesThrough()
        {
            await ExecuteWorkerAsync(new[]
            {
                CreateFile(1, 1, "site.geojson", "application/geo+json"),
            });

            var aoiPath = GetAoiPathFromConfig();
            Assert.AreEqual("site.geojson", Path.GetFileName(aoiPath));
            Assert.IsFalse(aoiPath.EndsWith("1.zip", StringComparison.OrdinalIgnoreCase));
            await AssertWorkerCompletedAsync(1, 1);
        }

        [TestMethod]
        public async Task ExecuteAsync_SingleKml_AoiPathPassesThrough()
        {
            await ExecuteWorkerAsync(new[]
            {
                CreateFile(1, 1, "site.kml", "application/vnd.google-earth.kml+xml"),
            });

            var aoiPath = GetAoiPathFromConfig();
            Assert.AreEqual("site.kml", Path.GetFileName(aoiPath));
            Assert.IsFalse(aoiPath.EndsWith("1.zip", StringComparison.OrdinalIgnoreCase));
            await AssertWorkerCompletedAsync(1, 1);
        }

        [TestMethod]
        public async Task ExecuteAsync_MultipleFiles_ZipsAoi()
        {
            await ExecuteWorkerAsync(new[]
            {
                CreateFile(1, 1, "site.shp", "application/octet-stream"),
                CreateFile(2, 1, "site.shx", "application/octet-stream"),
                CreateFile(3, 1, "site.dbf", "application/octet-stream"),
                CreateFile(4, 1, "site.prj", "application/octet-stream"),
            });

            var aoiPath = GetAoiPathFromConfig();
            Assert.AreEqual("1.zip", Path.GetFileName(aoiPath));
            await AssertWorkerCompletedAsync(1, 4);
        }

        [TestMethod]
        public async Task ExecuteAsync_ExistingPromptSnapshot_UsesSnapshottedPromptText()
        {
            await ExecuteWorkerAsync(
                new[]
                {
                    CreateFile(1, 1, "site.geojson", "application/geo+json"),
                },
                SeedExistingPromptSnapshotWithUpdatedProfilePrompts);

            using var configJson = JsonDocument.Parse(_capturedConfigJson);
            var reportPrompts = configJson.RootElement.GetProperty("ReportPrompts");
            Assert.AreEqual("System prompt", reportPrompts.GetProperty("SYSTEM").GetString());
            Assert.AreEqual("Report guide prompt", reportPrompts.GetProperty("REPORT_GUIDE").GetString());

            var snapshotRows = _dbContext.DueDiligenceReportRequestPrompts
                .Where(x => x.ReportRequestId == 1 && !x.IsDeleted)
                .ToList();
            Assert.AreEqual(2, snapshotRows.Count);
            Assert.IsTrue(snapshotRows.Any(x => x.PromptType == "SYSTEM" && x.PromptId == 1));
            Assert.IsTrue(snapshotRows.Any(x => x.PromptType == "REPORT_GUIDE" && x.PromptId == 2));
        }

        private async Task ExecuteWorkerAsync(
            IEnumerable<DueDiligenceReportRequestFile> files,
            Action? afterSeed = null)
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            _capturedConfigPath = string.Empty;
            _capturedConfigJson = string.Empty;
            _capturedPythonArguments = string.Empty;

            SetupCommonWorkerMocks(cts);
            SeedPendingRequest(1, files);
            afterSeed?.Invoke();

            var worker = new DueDiligenceWorkerTestable(
                _loggerMock.Object,
                _configurationMock.Object,
                _scopeFactoryMock.Object,
                _blobServiceClientMock.Object);

            try
            {
                await worker.PublicExecuteAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void SetupCommonWorkerMocks(CancellationTokenSource cts)
        {
            _configurationMock.Setup(x => x.GetSection(It.IsAny<string>())).Returns(new Mock<IConfigurationSection>().Object);
            _configurationMock.Setup(x => x[It.IsAny<string>()]).Returns("test-value");
            _configurationMock.Setup(x => x["DueDiligence:ContainerName"]).Returns("test-container");

            _fileSystemMock.Setup(x => x.GetCurrentDirectory()).Returns("C:\\temp");
            _fileSystemMock.Setup(x => x.DirectoryExists(It.IsAny<string>())).Returns(false);
            _fileSystemMock.Setup(x => x.CreateDirectory(It.IsAny<string>()));
            _fileSystemMock.Setup(x => x.DeleteDirectory(It.IsAny<string>(), It.IsAny<bool>()));
            _fileSystemMock.Setup(x => x.WriteAllText(It.IsAny<string>(), It.IsAny<string>()))
                .Callback<string, string>((path, contents) =>
                {
                    _capturedConfigPath = path;
                    _capturedConfigJson = contents;
                });

            _pythonRunnerMock.Setup(x => x.GetPythonPath()).Returns("python");
            _pythonRunnerMock.Setup(x => x.GetWorkingDirectory()).Returns("C:\\scripts");
            _pythonRunnerMock.Setup(x => x.RunModuleAsync(It.IsAny<PythonModuleOptions>()))
                .ReturnsAsync(0)
                .Callback<PythonModuleOptions>(options =>
                {
                    _capturedPythonArguments = options.Arguments;
                    cts.Cancel();
                });

            _blobClientMock.Setup(x => x.DownloadTo(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, CancellationToken>((path, _) => File.WriteAllText(path, "aoi"));
        }

        private void SeedPendingRequest(int requestId, IEnumerable<DueDiligenceReportRequestFile> files)
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var service = new DueDiligenceService
            {
                Id = 1,
                Code = "SERVICE1",
                Name = "Service 1",
                Description = "Desc",
                BaseUrl = "http://service1",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = timestamp,
                ModifiedUtc = timestamp
            };

            var reportRequest = new DueDiligenceReportRequest
            {
                Id = requestId,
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
                CreatedUtc = timestamp,
                ModifiedUtc = timestamp
            };

            var reportRequestService = new DueDiligenceReportRequestService
            {
                Id = 1,
                ReportRequestId = requestId,
                ServiceId = 1,
                Service = service,
                Status = "PENDING",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = timestamp,
                ModifiedUtc = timestamp
            };

            var promptProfile = new DueDiligenceReportPromptProfile
            {
                Id = 1,
                Code = "DEFAULT",
                Name = "Default",
                Description = "Default test prompt profile",
                IsActive = true,
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = timestamp,
                ModifiedUtc = timestamp,
                IsDeleted = false
            };

            var systemPrompt = new DueDiligencePrompt
            {
                Id = 1,
                PromptProfileId = promptProfile.Id,
                PromptType = "SYSTEM",
                Prompt = "System prompt",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = timestamp,
                ModifiedUtc = timestamp,
                IsDeleted = false
            };

            var reportGuidePrompt = new DueDiligencePrompt
            {
                Id = 2,
                PromptProfileId = promptProfile.Id,
                PromptType = "REPORT_GUIDE",
                Prompt = "Report guide prompt",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = timestamp,
                ModifiedUtc = timestamp,
                IsDeleted = false
            };

            _dbContext.DueDiligenceReportPromptProfiles.Add(promptProfile);
            _dbContext.DueDiligencePrompts.AddRange(systemPrompt, reportGuidePrompt);
            _dbContext.DueDiligenceServices.Add(service);
            _dbContext.DueDiligenceReportRequests.Add(reportRequest);
            _dbContext.DueDiligenceReportRequestServices.Add(reportRequestService);

            foreach (var file in files)
            {
                _dbContext.DueDiligenceReportRequestFiles.Add(file);
            }

            _dbContext.SaveChanges();
        }

        private void SeedExistingPromptSnapshotWithUpdatedProfilePrompts()
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var systemPrompt = _dbContext.DueDiligencePrompts.Single(x => x.Id == 1);
            var reportGuidePrompt = _dbContext.DueDiligencePrompts.Single(x => x.Id == 2);

            _dbContext.DueDiligenceReportRequestPrompts.AddRange(
                new DueDiligenceReportRequestPrompt
                {
                    Id = 1,
                    ReportRequestId = 1,
                    PromptId = systemPrompt.Id,
                    PromptType = "SYSTEM",
                    CreatedBy = "System",
                    ModifiedBy = "System",
                    CreatedUtc = timestamp,
                    ModifiedUtc = timestamp,
                    IsDeleted = false,
                    Prompt = systemPrompt
                },
                new DueDiligenceReportRequestPrompt
                {
                    Id = 2,
                    ReportRequestId = 1,
                    PromptId = reportGuidePrompt.Id,
                    PromptType = "REPORT_GUIDE",
                    CreatedBy = "System",
                    ModifiedBy = "System",
                    CreatedUtc = timestamp,
                    ModifiedUtc = timestamp,
                    IsDeleted = false,
                    Prompt = reportGuidePrompt
                });

            _dbContext.DueDiligencePrompts.AddRange(
                new DueDiligencePrompt
                {
                    Id = 3,
                    PromptProfileId = 1,
                    PromptType = "SYSTEM",
                    Prompt = "Updated system prompt",
                    CreatedBy = "System",
                    ModifiedBy = "System",
                    CreatedUtc = timestamp + 1,
                    ModifiedUtc = timestamp + 1,
                    IsDeleted = false
                },
                new DueDiligencePrompt
                {
                    Id = 4,
                    PromptProfileId = 1,
                    PromptType = "REPORT_GUIDE",
                    Prompt = "Updated report guide prompt",
                    CreatedBy = "System",
                    ModifiedBy = "System",
                    CreatedUtc = timestamp + 1,
                    ModifiedUtc = timestamp + 1,
                    IsDeleted = false
                });

            _dbContext.SaveChanges();
        }

        private static DueDiligenceReportRequestFile CreateFile(
            int id,
            int reportRequestId,
            string fileName,
            string contentType)
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            return new DueDiligenceReportRequestFile
            {
                Id = id,
                ReportRequestId = reportRequestId,
                FileName = fileName,
                FileType = contentType,
                FileSize = 1024,
                FileUrl = $"https://storage.blob.core.windows.net/container/{fileName}",
                CreatedBy = "System",
                ModifiedBy = "System",
                CreatedUtc = timestamp,
                ModifiedUtc = timestamp
            };
        }

        private string GetAoiPathFromConfig()
        {
            using var configJson = JsonDocument.Parse(_capturedConfigJson);
            return configJson.RootElement.GetProperty("aoi_path").GetString() ?? string.Empty;
        }

        private async Task AssertWorkerCompletedAsync(int requestId, int expectedDownloadCount)
        {
            var updatedRequest = await _dbContext.DueDiligenceReportRequests.FindAsync(requestId);
            Assert.IsNotNull(updatedRequest);
            Assert.AreEqual("COMPLETE", updatedRequest.Status);
            Assert.IsNotNull(updatedRequest.ProcessingStartedUtc);
            Assert.IsNotNull(updatedRequest.ProcessingCompletedUtc);
            Assert.AreEqual("config.json", Path.GetFileName(_capturedConfigPath));
            Assert.AreEqual(requestId.ToString(), Path.GetFileName(Path.GetDirectoryName(_capturedConfigPath)));
            Assert.AreEqual("configs", Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(_capturedConfigPath) ?? string.Empty)));
            StringAssert.Contains(_capturedPythonArguments, $"--config \"{_capturedConfigPath}\"");

            _pythonRunnerMock.Verify(x => x.RunModuleAsync(It.Is<PythonModuleOptions>(o => o.Arguments.Contains("--config"))), Times.Once);
            _fileSystemMock.Verify(x => x.WriteAllText(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
            _blobClientMock.Verify(x => x.DownloadTo(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(expectedDownloadCount));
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
    }
}
