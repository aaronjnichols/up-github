using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Common.Services.TitleResearch;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Services;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.Test.WebApi.TitleResearch.Services;

[TestClass]
public class TitleResearchRequestsServiceTests
{
    private sealed class TestCurrentUserService(string username) : ICurrentUserService
    {
        public string UnknownUserName => "System";
        public string GetCurrentUser() => username;
        public string GetCurrentUserId() => username;
        public Task<bool> IsInAnySecurityGroup(IEnumerable<string> securityGroups) => Task.FromResult(false);
    }

    private sealed class TestConfigurationService : IConfigurationService
    {
        public string AzureConnectionString => string.Empty;
        public string BIConnectionString => string.Empty;
        public string UnifiedPlatformConnectionString => string.Empty;
        public string VisionConnectionString => string.Empty;
        public string MicrosoftGraphAppId => string.Empty;
        public string MicrosoftGraphClientSecret => string.Empty;
        public string MicrosoftGraphTenantId => string.Empty;
        public ProjectFolderCreatorConfig ProjectFolderCreatorConfig => new() { ContainerName = "project-folder-creator" };
        public TitleResearchConfig TitleResearchConfig { get; init; } = new();
        public ProjectLocatorConfig ProjectLocatorConfig => new() { ApiKey = string.Empty };
        public DocumentProcessorConfig DocumentProcessorConfig => new();
        public DocumentSearchConfig DocumentSearchConfig => new();
        public OpenAIConfig OpenAIConfig => new()
        {
            EmbeddingEndpointUrl = string.Empty,
            ChatEndpointUrl = string.Empty,
            ApiKey = string.Empty,
            EmbeddingModel = string.Empty,
            ChatModel = string.Empty
        };
        public PDQConnectConfig PDQConnectConfig => new()
        {
            ApiUrl = string.Empty,
            ApiKey = string.Empty
        };
        public NotificationConfig NotificationConfig => new()
        {
            SystemSenderEmail = "system@atwell.com",
            InAppSenderIdentifier = "system",
            ClientAppUrl = "https://localhost"
        };
        public EntraUserConfig EntraUserConfig => new();
        public TaskTrackerRealtimeConfig TaskTrackerRealtimeConfig => new()
        {
            ApiKey = string.Empty,
            WebApiBaseUrl = string.Empty,
            RequestTimeoutSeconds = 30
        };
        public NetworkMonitorConfig NetworkMonitorConfig => new();
    }

    private sealed class FakeBlobStorage : ITitleResearchBlobStorage
    {
        private readonly Dictionary<string, byte[]> _blobs = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<string> UploadedPaths => _blobs.Keys.ToList();

        public Task UploadAsync(string containerName, string blobPath, IFormFile file, CancellationToken cancellationToken = default)
        {
            using var stream = file.OpenReadStream();
            using var memoryStream = new MemoryStream();
            stream.CopyTo(memoryStream);
            _blobs[$"{containerName}/{blobPath}"] = memoryStream.ToArray();
            return Task.CompletedTask;
        }

        public Task UploadAsync(string containerName, string blobPath, Stream content, string contentType, CancellationToken cancellationToken = default)
        {
            using var memoryStream = new MemoryStream();
            content.CopyTo(memoryStream);
            _blobs[$"{containerName}/{blobPath}"] = memoryStream.ToArray();
            return Task.CompletedTask;
        }

        public Task<Stream?> OpenReadAsync(string containerName, string blobPath, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _blobs.TryGetValue($"{containerName}/{blobPath}", out var value)
                    ? (Stream?)new MemoryStream(value, writable: false)
                    : null);
        }

        public Task DeleteIfExistsAsync(string containerName, string blobPath, CancellationToken cancellationToken = default)
        {
            _blobs.Remove($"{containerName}/{blobPath}");
            return Task.CompletedTask;
        }

        public bool BlobExists(string containerName, string blobPath) => _blobs.ContainsKey($"{containerName}/{blobPath}");

        public byte[]? GetBlob(string containerName, string blobPath)
            => _blobs.TryGetValue($"{containerName}/{blobPath}", out var value) ? value : null;
    }

    private sealed class FakeRunsheetExporter : IRunsheetExporter
    {
        public List<TitleResearchExtractionResponse> CreateRequests { get; } = [];
        public byte[] BytesToReturn { get; set; } = [1, 2, 3];

        public Task<byte[]> CreateXlsxAsync(TitleResearchExtractionResponse response, CancellationToken cancellationToken = default)
        {
            CreateRequests.Add(response);
            return Task.FromResult(BytesToReturn);
        }
    }

    private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new UnifiedPlatformDataContext(options);
    }

    private static FormFile CreateFile(string fieldName, string fileName, string contentType, string content)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, fieldName, fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    [TestMethod]
    public async Task CreateAsync_WhenValid_CreatesRequestWithBlobPathsAndAuditFields()
    {
        await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenValid_CreatesRequestWithBlobPathsAndAuditFields));
        var blobStorage = new FakeBlobStorage();
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("testuser"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage);

        var files = new Dictionary<string, IFormFile>(StringComparer.OrdinalIgnoreCase)
        {
            ["file-a"] = CreateFile("file-a", "alpha.pdf", "application/pdf", "alpha"),
            ["file-b"] = CreateFile("file-b", "beta.pdf", "application/pdf", "beta"),
            ["file-c"] = CreateFile("file-c", "gamma.pdf", "application/pdf", "gamma")
        };

        var result = await service.CreateAsync(
            new TitleResearchRequestSubmission
            {
                RequestSets =
                [
                    new TitleResearchRequestSetSubmission
                    {
                        CorrelationKey = "Parcel A",
                        Files =
                        [
                            new TitleResearchRequestFileSubmission { FileKey = "file-a", FileName = "alpha.pdf" },
                            new TitleResearchRequestFileSubmission { FileKey = "file-b", FileName = "beta.pdf" }
                        ]
                    },
                    new TitleResearchRequestSetSubmission
                    {
                        CorrelationKey = "Parcel B",
                        Files =
                        [
                            new TitleResearchRequestFileSubmission { FileKey = "file-c", FileName = "gamma.pdf" }
                        ]
                    }
                ]
            },
            files);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(2, result.Value.RequestSets.Count);
        Assert.AreEqual(3, result.Value.RequestSets.SelectMany(x => x.Files).Count());
        Assert.AreEqual("testuser", result.Value.CreatedBy);
        Assert.IsGreaterThan(0L, result.Value.CreatedUtc);

        var requestEntity = await dbContext.TitleResearchRequests
            .Include(x => x.TitleResearchRequestSets)
                .ThenInclude(x => x.TitleResearchRequestSetFiles)
            .SingleAsync();

        Assert.AreEqual($"Title Research Request {requestEntity.Id}", requestEntity.Name);
        Assert.AreEqual("testuser", requestEntity.ModifiedBy);
        Assert.AreEqual(2, requestEntity.TitleResearchRequestSets.Count);
        Assert.AreEqual(3, requestEntity.TitleResearchRequestSets.SelectMany(x => x.TitleResearchRequestSetFiles).Count());

        foreach (var fileEntity in requestEntity.TitleResearchRequestSets.SelectMany(x => x.TitleResearchRequestSetFiles))
        {
            StringAssert.StartsWith(fileEntity.FileUrl, $"{requestEntity.Id}/{fileEntity.RequestSetId}/");
            StringAssert.Contains(fileEntity.FileUrl, fileEntity.FileName);
            Assert.AreEqual("testuser", fileEntity.CreatedBy);
            Assert.AreEqual("PENDING", fileEntity.Status);
        }

        Assert.AreEqual(3, blobStorage.UploadedPaths.Count);
        CollectionAssert.AllItemsAreUnique(blobStorage.UploadedPaths.ToList());
    }

    [TestMethod]
    public async Task CreateAsync_WhenRequestSetContainsDuplicateFileNames_UsesDistinctBlobPaths()
    {
        await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenRequestSetContainsDuplicateFileNames_UsesDistinctBlobPaths));
        var blobStorage = new FakeBlobStorage();
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("testuser"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage);

        var files = new Dictionary<string, IFormFile>(StringComparer.OrdinalIgnoreCase)
        {
            ["file-a"] = CreateFile("file-a", "duplicate.pdf", "application/pdf", "alpha"),
            ["file-b"] = CreateFile("file-b", "duplicate.pdf", "application/pdf", "beta")
        };

        var result = await service.CreateAsync(
            new TitleResearchRequestSubmission
            {
                RequestSets =
                [
                    new TitleResearchRequestSetSubmission
                    {
                        CorrelationKey = "Parcel A",
                        Files =
                        [
                            new TitleResearchRequestFileSubmission { FileKey = "file-a", FileName = "duplicate.pdf" },
                            new TitleResearchRequestFileSubmission { FileKey = "file-b", FileName = "duplicate.pdf" }
                        ]
                    }
                ]
            },
            files);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(2, result.Value.RequestSets.Single().Files.Count);

        var fileEntities = await dbContext.TitleResearchRequestSetFiles
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.AreEqual(2, fileEntities.Count);
        Assert.AreEqual("duplicate.pdf", fileEntities[0].FileName);
        Assert.AreEqual("duplicate.pdf", fileEntities[1].FileName);
        CollectionAssert.AllItemsAreUnique(fileEntities.Select(x => x.FileUrl).ToList());
        Assert.AreEqual(2, blobStorage.UploadedPaths.Count);
        CollectionAssert.AllItemsAreUnique(blobStorage.UploadedPaths.ToList());
        StringAssert.Contains(fileEntities[0].FileUrl, "0001-duplicate.pdf");
        StringAssert.Contains(fileEntities[1].FileUrl, "0002-duplicate.pdf");
    }

    [TestMethod]
    public async Task CreateAsync_WhenRequestSetListEmpty_ReturnsValidation()
    {
        await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenRequestSetListEmpty_ReturnsValidation));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("testuser"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.CreateAsync(new TitleResearchRequestSubmission(), new Dictionary<string, IFormFile>());

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
    }

    [TestMethod]
    public async Task CreateAsync_WhenMultipartFileMissing_ReturnsValidation()
    {
        await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenMultipartFileMissing_ReturnsValidation));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("testuser"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.CreateAsync(
            new TitleResearchRequestSubmission
            {
                RequestSets =
                [
                    new TitleResearchRequestSetSubmission
                    {
                        CorrelationKey = "Parcel A",
                        Files =
                        [
                            new TitleResearchRequestFileSubmission { FileKey = "file-a", FileName = "alpha.pdf" }
                        ]
                    }
                ]
            },
            new Dictionary<string, IFormFile>());

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
        StringAssert.Contains(result.Error.Description, "file-a");
    }

    [TestMethod]
    public async Task CreateAsync_WhenRequestSetHasNoFiles_ReturnsValidation()
    {
        await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenRequestSetHasNoFiles_ReturnsValidation));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("testuser"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.CreateAsync(
            new TitleResearchRequestSubmission
            {
                RequestSets =
                [
                    new TitleResearchRequestSetSubmission
                    {
                        CorrelationKey = "Parcel A",
                        Files = []
                    }
                ]
            },
            new Dictionary<string, IFormFile>());

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
        StringAssert.Contains(result.Error.Description, "at least one file");
    }

    [TestMethod]
    public async Task CreateAsync_WhenMetadataFileNameDoesNotMatchUploadedFile_ReturnsValidation()
    {
        await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenMetadataFileNameDoesNotMatchUploadedFile_ReturnsValidation));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("testuser"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var files = new Dictionary<string, IFormFile>(StringComparer.OrdinalIgnoreCase)
        {
            ["file-a"] = CreateFile("file-a", "alpha.pdf", "application/pdf", "alpha")
        };

        var result = await service.CreateAsync(
            new TitleResearchRequestSubmission
            {
                RequestSets =
                [
                    new TitleResearchRequestSetSubmission
                    {
                        CorrelationKey = "Parcel A",
                        Files =
                        [
                            new TitleResearchRequestFileSubmission { FileKey = "file-a", FileName = "different.pdf" }
                        ]
                    }
                ]
            },
            files);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
        StringAssert.Contains(result.Error.Description, "does not match uploaded file");
    }

    [TestMethod]
    public async Task CreateAsync_WhenUploadedFilesContainUnreferencedKey_ReturnsValidation()
    {
        await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenUploadedFilesContainUnreferencedKey_ReturnsValidation));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("testuser"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var files = new Dictionary<string, IFormFile>(StringComparer.OrdinalIgnoreCase)
        {
            ["file-a"] = CreateFile("file-a", "alpha.pdf", "application/pdf", "alpha"),
            ["file-extra"] = CreateFile("file-extra", "extra.pdf", "application/pdf", "extra")
        };

        var result = await service.CreateAsync(
            new TitleResearchRequestSubmission
            {
                RequestSets =
                [
                    new TitleResearchRequestSetSubmission
                    {
                        CorrelationKey = "Parcel A",
                        Files =
                        [
                            new TitleResearchRequestFileSubmission { FileKey = "file-a", FileName = "alpha.pdf" }
                        ]
                    }
                ]
            },
            files);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
        StringAssert.Contains(result.Error.Description, "without matching metadata");
    }

    [TestMethod]
    public async Task GetVisibleSummariesAsync_WhenNotAdmin_ReturnsOnlyOwnRequests()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleSummariesAsync_WhenNotAdmin_ReturnsOnlyOwnRequests));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        dbContext.TitleResearchRequests.AddRange(
            new TitleResearchRequest
            {
                Name = "Mine",
                Status = "PENDING",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            },
            new TitleResearchRequest
            {
                Name = "Theirs",
                Status = "PENDING",
                CreatedUtc = now + 1,
                CreatedBy = "other",
                ModifiedUtc = now + 1,
                ModifiedBy = "other",
                IsDeleted = false
            });

        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleSummariesAsync("owner", false);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("Mine", result[0].Name);
    }

    [TestMethod]
    public async Task GetVisibleSummariesAsync_WhenAdmin_ReturnsAllRequests()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleSummariesAsync_WhenAdmin_ReturnsAllRequests));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        dbContext.TitleResearchRequests.AddRange(
            new TitleResearchRequest
            {
                Name = "Mine",
                Status = "PENDING",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            },
            new TitleResearchRequest
            {
                Name = "Theirs",
                Status = "PENDING",
                CreatedUtc = now + 1,
                CreatedBy = "other",
                ModifiedUtc = now + 1,
                ModifiedBy = "other",
                IsDeleted = false
            });

        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleSummariesAsync("owner", true);

        Assert.AreEqual(2, result.Count);
    }

    [TestMethod]
    public async Task GetVisibleSummariesAsync_WhenRequestHasCompletedAndFailedFiles_ReturnsCounts()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleSummariesAsync_WhenRequestHasCompletedAndFailedFiles_ReturnsCounts));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Name = "Mixed",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var requestSet = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 1",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        dbContext.TitleResearchRequestSetFiles.AddRange(
            new TitleResearchRequestSetFile
            {
                RequestSet = requestSet,
                FileName = "completed.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "1/1/completed.pdf",
                Status = "COMPLETED",
                ReviewStatus = "PENDING",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            },
            new TitleResearchRequestSetFile
            {
                RequestSet = requestSet,
                FileName = "failed.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "1/1/failed.pdf",
                Status = "FAILED",
                ReviewStatus = "PENDING",
                Log = "Python worker exited with status 1.",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("admin"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleSummariesAsync("admin", true);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(1, result[0].CompletedFileCount);
        Assert.AreEqual(1, result[0].FailedFileCount);
        Assert.AreEqual(2, result[0].FileCount);
        Assert.AreEqual(1, result[0].RequestSetCount);
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenUserIsNotOwner_ReturnsNotFound()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenUserIsNotOwner_ReturnsNotFound));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        dbContext.TitleResearchRequests.Add(new TitleResearchRequest
        {
            Id = 42,
            Name = "Hidden",
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "other",
            ModifiedUtc = now,
            ModifiedBy = "other",
            IsDeleted = false
        });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(42, "owner", false);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("NotFound", result.Error.Code);
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenUserIsOwner_ReturnsRequestWithoutLogs()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenUserIsOwner_ReturnsRequestWithoutLogs));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 42,
            Name = "Mine",
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var requestSet = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 1",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
        {
            RequestSet = requestSet,
            FileName = "failed.pdf",
            FileType = "application/pdf",
            FileSize = 123,
            FileUrl = "42/1/failed.pdf",
            Status = "FAILED",
            ReviewStatus = "PENDING",
            Log = "Python worker exited with status 1.",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(42, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(42, result.Value.Id);
        Assert.IsNull(result.Value.RunbookUrl);
        Assert.AreEqual(0, result.Value.CompletedFileCount);
        Assert.AreEqual(1, result.Value.FailedFileCount);
        Assert.AreEqual(0, result.Value.RequestSets[0].CompletedFileCount);
        Assert.AreEqual(1, result.Value.RequestSets[0].FailedFileCount);
        Assert.IsNull(result.Value.RequestSets[0].Files[0].Log);
        Assert.AreEqual("PROCESSING_ERROR", result.Value.RequestSets[0].Files[0].FailureCode);
        Assert.AreEqual("This file could not be processed automatically.", result.Value.RequestSets[0].Files[0].FailureSummary);
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenUserIsAdmin_ReturnsRequestWithLogs()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenUserIsAdmin_ReturnsRequestWithLogs));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 42,
            Name = "Mine",
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var requestSet = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 1",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
        {
            RequestSet = requestSet,
            FileName = "failed.pdf",
            FileType = "application/pdf",
            FileSize = 123,
            FileUrl = "42/1/failed.pdf",
            Status = "FAILED",
            ReviewStatus = "PENDING",
            Log = "Python worker exited with status 1.",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("admin"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(42, "admin", true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("Python worker exited with status 1.", result.Value.RequestSets[0].Files[0].Log);
        Assert.AreEqual(0, result.Value.CompletedFileCount);
        Assert.AreEqual(1, result.Value.FailedFileCount);
        Assert.AreEqual("PROCESSING_ERROR", result.Value.RequestSets[0].Files[0].FailureCode);
        Assert.AreEqual("This file could not be processed automatically.", result.Value.RequestSets[0].Files[0].FailureSummary);
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenWorkerWritesStructuredFailureLog_ReturnsDerivedFailureSummary()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenWorkerWritesStructuredFailureLog_ReturnsDerivedFailureSummary));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 42,
            Name = "Mine",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var requestSet = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 1",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
        {
            RequestSet = requestSet,
            FileName = "failed.pdf",
            FileType = "application/pdf",
            FileSize = 123,
            FileUrl = "42/1/failed.pdf",
            Status = "FAILED",
            ReviewStatus = "PENDING",
            Log = TitleResearchFailureClassifier.FormatStructuredLog(
                TitleResearchFailureClassifier.Create(TitleResearchFailureCodes.OversizedImage, 2, "11-20", true),
                "Provider rejected the payload."),
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(42, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("OVERSIZED_IMAGE", result.Value.RequestSets[0].Files[0].FailureCode);
        Assert.AreEqual("This document image was too large to process automatically.", result.Value.RequestSets[0].Files[0].FailureSummary);
        Assert.IsNull(result.Value.RequestSets[0].Files[0].Log);
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenAllReviewableFilesReviewed_ReturnsRequestRunbookUrl()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenAllReviewableFilesReviewed_ReturnsRequestRunbookUrl));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 42,
            Name = "Mine",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var setOne = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 1",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var setTwo = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 2",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        dbContext.TitleResearchRequestSetFiles.AddRange(
            new TitleResearchRequestSetFile
            {
                RequestSet = setOne,
                FileName = "alpha.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "42/1/alpha.pdf",
                Status = "COMPLETED",
                Response = CreateExtractionJson(1, "Set One"),
                ReviewStatus = "REVIEWED",
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            },
            new TitleResearchRequestSetFile
            {
                RequestSet = setTwo,
                FileName = "beta.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "42/2/beta.pdf",
                Status = "COMPLETED",
                Response = CreateExtractionJson(1, "Set Two"),
                ReviewStatus = "REVIEWED",
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(42, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("/titleresearch/requests/42/runbook", result.Value.RunbookUrl);
        Assert.AreEqual(2, result.Value.CompletedFileCount);
        Assert.AreEqual(0, result.Value.FailedFileCount);
        Assert.AreEqual(1, result.Value.RequestSets.Single(x => x.Name == "Set 1").CompletedFileCount);
        Assert.AreEqual(0, result.Value.RequestSets.Single(x => x.Name == "Set 1").FailedFileCount);
        Assert.AreEqual(1, result.Value.RequestSets.Single(x => x.Name == "Set 2").CompletedFileCount);
        Assert.AreEqual(0, result.Value.RequestSets.Single(x => x.Name == "Set 2").FailedFileCount);
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenRequestHasReviewedFilesAndFailures_ReturnsRunbookUrls()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenRequestHasReviewedFilesAndFailures_ReturnsRunbookUrls));
        var file = await CreateReviewFixtureAsync(
            dbContext,
            reviewStatus: "REVIEWED",
            reviewedUtc: 123,
            reviewedBy: "owner",
            includeFailedSibling: true);

        file.RequestSet.Status = "FAILED";
        file.RequestSet.Request.Status = "FAILED";
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(file.RequestSet.RequestId, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual($"/titleresearch/requests/{file.RequestSet.RequestId}/runbook", result.Value.RunbookUrl);
        Assert.AreEqual(
            $"/titleresearch/requests/{file.RequestSet.RequestId}/sets/{file.RequestSetId}/runbook",
            result.Value.RequestSets.Single().OutputUrl);
        Assert.AreEqual(1, result.Value.CompletedFileCount);
        Assert.AreEqual(1, result.Value.FailedFileCount);
        Assert.AreEqual(1, result.Value.RequestSets.Single().CompletedFileCount);
        Assert.AreEqual(1, result.Value.RequestSets.Single().FailedFileCount);
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenUserIsAdmin_ReturnsRequest()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenUserIsAdmin_ReturnsRequest));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        dbContext.TitleResearchRequests.Add(new TitleResearchRequest
        {
            Id = 42,
            Name = "Theirs",
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "other",
            ModifiedUtc = now,
            ModifiedBy = "other",
            IsDeleted = false
        });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("admin"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(42, "admin", true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(42, result.Value.Id);
        Assert.AreEqual(0, result.Value.CompletedFileCount);
        Assert.AreEqual(0, result.Value.FailedFileCount);
    }

    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenRequestContainsFailedStatuses_ResetsOnlyFailedEntities()
    {
        await using var dbContext = CreateDbContext(nameof(RetryFailedStatusesAsync_WhenRequestContainsFailedStatuses_ResetsOnlyFailedEntities));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 42,
            Name = "Retry Me",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            ProcessingStartedUtc = now - 100,
            ProcessingCompletedUtc = now - 50,
            IsDeleted = false
        };
        var failedSet = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Failed Set",
            Status = "FAILED",
            OutputUrl = "https://example.invalid/runsheet.xlsx",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            ProcessingStartedUtc = now - 100,
            ProcessingCompletedUtc = now - 50,
            IsDeleted = false
        };
        var completedSet = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Completed Set",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            ProcessingStartedUtc = now - 100,
            ProcessingCompletedUtc = now - 50,
            IsDeleted = false
        };

        dbContext.TitleResearchRequestSetFiles.AddRange(
            new TitleResearchRequestSetFile
            {
                RequestSet = failedSet,
                FileName = "failed.pdf",
                FileType = "application/pdf",
                FileSize = 10,
                FileUrl = "42/1/failed.pdf",
                Status = "FAILED",
                ReviewStatus = "PENDING",
                Log = "boom",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                ProcessingStartedUtc = now - 100,
                ProcessingCompletedUtc = now - 50,
                IsDeleted = false
            },
            new TitleResearchRequestSetFile
            {
                RequestSet = completedSet,
                FileName = "completed.pdf",
                FileType = "application/pdf",
                FileSize = 10,
                FileUrl = "42/2/completed.pdf",
                Status = "COMPLETED",
                ReviewStatus = "PENDING",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                ProcessingStartedUtc = now - 100,
                ProcessingCompletedUtc = now - 50,
                IsDeleted = false
            });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("admin"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.RetryFailedStatusesAsync(42, "admin", true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("PENDING", result.Value.Status);
        Assert.AreEqual("PENDING", result.Value.RequestSets.Single(x => x.Name == "Failed Set").Status);
        Assert.AreEqual("PENDING", result.Value.RequestSets.Single(x => x.Name == "Failed Set").Files.Single().Status);
        Assert.AreEqual("COMPLETED", result.Value.RequestSets.Single(x => x.Name == "Completed Set").Status);
        Assert.AreEqual("COMPLETED", result.Value.RequestSets.Single(x => x.Name == "Completed Set").Files.Single().Status);

        var savedRequest = await dbContext.TitleResearchRequests
            .Include(x => x.TitleResearchRequestSets)
                .ThenInclude(x => x.TitleResearchRequestSetFiles)
            .SingleAsync(x => x.Id == 42);
        Assert.AreEqual("PENDING", savedRequest.Status);
        Assert.IsNull(savedRequest.ProcessingStartedUtc);
        Assert.IsNull(savedRequest.ProcessingCompletedUtc);
        Assert.AreEqual("PENDING", savedRequest.TitleResearchRequestSets.Single(x => x.Name == "Failed Set").Status);
        Assert.IsNull(savedRequest.TitleResearchRequestSets.Single(x => x.Name == "Failed Set").OutputUrl);
        Assert.IsNull(savedRequest.TitleResearchRequestSets.Single(x => x.Name == "Failed Set").TitleResearchRequestSetFiles.Single().Log);
        Assert.AreEqual("COMPLETED", savedRequest.TitleResearchRequestSets.Single(x => x.Name == "Completed Set").Status);
    }

    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenUserIsNotAdmin_ReturnsForbidden()
    {
        await using var dbContext = CreateDbContext(nameof(RetryFailedStatusesAsync_WhenUserIsNotAdmin_ReturnsForbidden));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        dbContext.TitleResearchRequests.Add(new TitleResearchRequest
        {
            Id = 42,
            Name = "Retry Me",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.RetryFailedStatusesAsync(42, "owner", false);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Forbidden", result.Error.Code);
    }

    [TestMethod]
    public async Task RetryFailedFileAsync_WhenTargetFileFailed_ResetsOnlyThatFileAndContainingStatuses()
    {
        await using var dbContext = CreateDbContext(nameof(RetryFailedFileAsync_WhenTargetFileFailed_ResetsOnlyThatFileAndContainingStatuses));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 42,
            Name = "Retry File",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            ProcessingStartedUtc = now - 100,
            ProcessingCompletedUtc = now - 50,
            IsDeleted = false
        };
        var requestSet = new TitleResearchRequestSet
        {
            Id = 10,
            Request = request,
            Name = "Set 1",
            Status = "FAILED",
            OutputUrl = "https://example.invalid/runsheet.xlsx",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            ProcessingStartedUtc = now - 100,
            ProcessingCompletedUtc = now - 50,
            IsDeleted = false
        };
        var completedSet = new TitleResearchRequestSet
        {
            Id = 11,
            Request = request,
            Name = "Set 2",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            ProcessingStartedUtc = now - 100,
            ProcessingCompletedUtc = now - 50,
            IsDeleted = false
        };

        dbContext.TitleResearchRequestSetFiles.AddRange(
            new TitleResearchRequestSetFile
            {
                Id = 100,
                RequestSet = requestSet,
                FileName = "failed.pdf",
                FileType = "application/pdf",
                FileSize = 10,
                FileUrl = "42/10/failed.pdf",
                Status = "FAILED",
                ReviewStatus = "IN_PROGRESS",
                Log = "boom",
                Response = CreateExtractionJson(1, "Failed"),
                CorrectedResponse = CreateExtractionJson(1, "Corrected"),
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                ProcessingStartedUtc = now - 100,
                ProcessingCompletedUtc = now - 50,
                IsDeleted = false
            },
            new TitleResearchRequestSetFile
            {
                Id = 101,
                RequestSet = requestSet,
                FileName = "completed.pdf",
                FileType = "application/pdf",
                FileSize = 10,
                FileUrl = "42/10/completed.pdf",
                Status = "COMPLETED",
                ReviewStatus = "REVIEWED",
                Response = CreateExtractionJson(1, "Completed"),
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                ProcessingStartedUtc = now - 100,
                ProcessingCompletedUtc = now - 50,
                IsDeleted = false
            },
            new TitleResearchRequestSetFile
            {
                Id = 102,
                RequestSet = completedSet,
                FileName = "other-completed.pdf",
                FileType = "application/pdf",
                FileSize = 10,
                FileUrl = "42/11/other-completed.pdf",
                Status = "COMPLETED",
                ReviewStatus = "REVIEWED",
                Response = CreateExtractionJson(1, "Other Completed"),
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                ProcessingStartedUtc = now - 100,
                ProcessingCompletedUtc = now - 50,
                IsDeleted = false
            });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("admin"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.RetryFailedFileAsync(42, 10, 100, "admin", true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("PENDING", result.Value.Status);
        Assert.AreEqual("PENDING", result.Value.RequestSets.Single(x => x.Id == 10).Status);
        Assert.AreEqual("PENDING", result.Value.RequestSets.Single(x => x.Id == 10).Files.Single(x => x.Id == 100).Status);
        Assert.AreEqual("COMPLETED", result.Value.RequestSets.Single(x => x.Id == 10).Files.Single(x => x.Id == 101).Status);
        Assert.AreEqual("COMPLETED", result.Value.RequestSets.Single(x => x.Id == 11).Status);

        var savedRequest = await dbContext.TitleResearchRequests
            .Include(x => x.TitleResearchRequestSets)
                .ThenInclude(x => x.TitleResearchRequestSetFiles)
            .SingleAsync(x => x.Id == 42);
        var savedSet = savedRequest.TitleResearchRequestSets.Single(x => x.Id == 10);
        var savedFile = savedSet.TitleResearchRequestSetFiles.Single(x => x.Id == 100);
        var siblingFile = savedSet.TitleResearchRequestSetFiles.Single(x => x.Id == 101);

        Assert.AreEqual("PENDING", savedRequest.Status);
        Assert.IsNull(savedRequest.ProcessingStartedUtc);
        Assert.IsNull(savedRequest.ProcessingCompletedUtc);
        Assert.AreEqual("PENDING", savedSet.Status);
        Assert.IsNull(savedSet.OutputUrl);
        Assert.IsNull(savedSet.ProcessingStartedUtc);
        Assert.IsNull(savedSet.ProcessingCompletedUtc);
        Assert.AreEqual("PENDING", savedFile.Status);
        Assert.IsNull(savedFile.Log);
        Assert.IsNull(savedFile.Response);
        Assert.IsNull(savedFile.CorrectedResponse);
        Assert.AreEqual("PENDING", savedFile.ReviewStatus);
        Assert.IsNull(savedFile.ReviewedUtc);
        Assert.IsNull(savedFile.ReviewedBy);
        Assert.AreEqual("COMPLETED", siblingFile.Status);
        Assert.AreEqual("COMPLETED", savedRequest.TitleResearchRequestSets.Single(x => x.Id == 11).Status);
    }

    [TestMethod]
    public async Task GetDownloadAsync_WhenBlobMissing_ReturnsNotFound()
    {
        await using var dbContext = CreateDbContext(nameof(GetDownloadAsync_WhenBlobMissing_ReturnsNotFound));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Name = "Mine",
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        var requestSet = new TitleResearchRequestSet
        {
            Name = "Set 1",
            Request = request,
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
        {
            RequestSet = requestSet,
            FileName = "alpha.pdf",
            FileType = "application/pdf",
            FileSize = 123,
            FileUrl = "1/2/alpha.pdf",
            Status = "PENDING",
            ReviewStatus = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        });
        await dbContext.SaveChangesAsync();

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetDownloadAsync(request.Id, dbContext.TitleResearchRequestSetFiles.Single().Id, "owner", false);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("NotFound", result.Error.Code);
    }

    [TestMethod]
    public async Task GetDownloadAsync_WhenUserIsNotOwnerAndNotAdmin_ReturnsNotFound()
    {
        await using var dbContext = CreateDbContext(nameof(GetDownloadAsync_WhenUserIsNotOwnerAndNotAdmin_ReturnsNotFound));
        var blobStorage = new FakeBlobStorage();
        var (requestId, fileId) = await CreateDownloadFixtureAsync(dbContext, blobStorage);

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("different-user"),
            new TestConfigurationService(),
            blobStorage);

        var result = await service.GetDownloadAsync(requestId, fileId, "different-user", false);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("NotFound", result.Error.Code);
    }

    [TestMethod]
    public async Task GetDownloadAsync_WhenUserIsOwner_ReturnsFile()
    {
        await using var dbContext = CreateDbContext(nameof(GetDownloadAsync_WhenUserIsOwner_ReturnsFile));
        var blobStorage = new FakeBlobStorage();
        var (requestId, fileId) = await CreateDownloadFixtureAsync(dbContext, blobStorage);

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            blobStorage);

        var result = await service.GetDownloadAsync(requestId, fileId, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("alpha.pdf", result.Value.FileName);
        Assert.AreEqual("application/pdf", result.Value.ContentType);
    }

    [TestMethod]
    public async Task GetDownloadAsync_WhenUserIsAdmin_ReturnsFile()
    {
        await using var dbContext = CreateDbContext(nameof(GetDownloadAsync_WhenUserIsAdmin_ReturnsFile));
        var blobStorage = new FakeBlobStorage();
        var (requestId, fileId) = await CreateDownloadFixtureAsync(dbContext, blobStorage);

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("admin"),
            new TestConfigurationService(),
            blobStorage);

        var result = await service.GetDownloadAsync(requestId, fileId, "admin", true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("alpha.pdf", result.Value.FileName);
    }

    [TestMethod]
    public async Task GetDownloadAsync_WhenFileDoesNotBelongToRequest_ReturnsNotFound()
    {
        await using var dbContext = CreateDbContext(nameof(GetDownloadAsync_WhenFileDoesNotBelongToRequest_ReturnsNotFound));
        var blobStorage = new FakeBlobStorage();
        var (_, fileId) = await CreateDownloadFixtureAsync(dbContext, blobStorage);

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            blobStorage);

        var result = await service.GetDownloadAsync(99999, fileId, "owner", false);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("NotFound", result.Error.Code);
    }

    [TestMethod]
    public async Task SaveFileReviewAsync_WhenBookContainsNonDigits_ReturnsValidation()
    {
        await using var dbContext = CreateDbContext(nameof(SaveFileReviewAsync_WhenBookContainsNonDigits_ReturnsValidation));
        var blobStorage = new FakeBlobStorage();
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage,
            new FakeRunsheetExporter());

        var file = await CreateReviewFixtureAsync(dbContext);

        var result = await service.SaveFileReviewAsync(
            file.RequestSet.RequestId,
            file.RequestSetId,
            file.Id,
            new TitleResearchFileReviewUpdateRequest
            {
                CorrectedExtraction = new TitleResearchExtractionResponse
                {
                    Records =
                    [
                        new TitleResearchRecord
                        {
                            Instrument = "Instrument A",
                            Book = "12A"
                        }
                    ]
                }
            },
            "owner",
            false);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
        StringAssert.Contains(result.Error.Description, "Book");
    }

    [TestMethod]
    public async Task SaveFileReviewAsync_PersistsCorrectedPayloadAndKeepsOriginalResponse()
    {
        await using var dbContext = CreateDbContext(nameof(SaveFileReviewAsync_PersistsCorrectedPayloadAndKeepsOriginalResponse));
        var blobStorage = new FakeBlobStorage();
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage,
            new FakeRunsheetExporter());

        var file = await CreateReviewFixtureAsync(dbContext);
        var originalResponse = file.Response;

        var result = await service.SaveFileReviewAsync(
            file.RequestSet.RequestId,
            file.RequestSetId,
            file.Id,
            new TitleResearchFileReviewUpdateRequest
            {
                CorrectedExtraction = new TitleResearchExtractionResponse
                {
                    Records =
                    [
                        new TitleResearchRecord
                        {
                            Instrument = "Updated Instrument",
                            Book = "123",
                            FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                            {
                                ["instrument"] = new() { Page = 1, X = 0.1, Y = 0.2, Width = 0.3, Height = 0.4 }
                            }
                        }
                    ]
                }
            },
            "owner",
            false);

        Assert.IsTrue(result.IsSuccess);

        var savedFile = await dbContext.TitleResearchRequestSetFiles.SingleAsync(x => x.Id == file.Id);
        Assert.AreEqual(originalResponse, savedFile.Response);
        Assert.AreEqual("IN_PROGRESS", savedFile.ReviewStatus);
        Assert.IsNotNull(savedFile.CorrectedResponse);
        StringAssert.Contains(savedFile.CorrectedResponse, "Updated Instrument");
    }

    [TestMethod]
    public async Task SaveFileReviewAsync_RemovingRecordsPersistsOnlyRemainingRows()
    {
        await using var dbContext = CreateDbContext(nameof(SaveFileReviewAsync_RemovingRecordsPersistsOnlyRemainingRows));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage(),
            new FakeRunsheetExporter());

        var file = await CreateReviewFixtureAsync(dbContext, recordCount: 2);

        var result = await service.SaveFileReviewAsync(
            file.RequestSet.RequestId,
            file.RequestSetId,
            file.Id,
            new TitleResearchFileReviewUpdateRequest
            {
                CorrectedExtraction = new TitleResearchExtractionResponse
                {
                    Records =
                    [
                        new TitleResearchRecord
                        {
                            Instrument = "Only Remaining Row",
                            FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                            {
                                ["instrument"] = new() { Page = 1, X = 0.1, Y = 0.2, Width = 0.3, Height = 0.4 }
                            }
                        }
                    ]
                }
            },
            "owner",
            false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(1, result.Value.EffectiveExtraction.Records.Count);
        Assert.AreEqual("Only Remaining Row", result.Value.EffectiveExtraction.Records[0].Instrument);
    }

    [TestMethod]
    public async Task SaveFileReviewAsync_WhenBoundingBoxValuesAreOutOfRange_ClampsThemBeforePersisting()
    {
        await using var dbContext = CreateDbContext(nameof(SaveFileReviewAsync_WhenBoundingBoxValuesAreOutOfRange_ClampsThemBeforePersisting));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage(),
            new FakeRunsheetExporter());

        var file = await CreateReviewFixtureAsync(dbContext);

        var result = await service.SaveFileReviewAsync(
            file.RequestSet.RequestId,
            file.RequestSetId,
            file.Id,
            new TitleResearchFileReviewUpdateRequest
            {
                CorrectedExtraction = new TitleResearchExtractionResponse
                {
                    Records =
                    [
                        new TitleResearchRecord
                        {
                            DocumentDate = "2026-03-18",
                            FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                            {
                                ["document_date"] = new() { Page = 1, X = 0.1, Y = 1.25, Width = 0.3, Height = -0.4, X1 = -0.2, Y1 = 1.1, X2 = 1.4, Y2 = 0.8 }
                            }
                        }
                    ]
                }
            },
            "owner",
            false);

        Assert.IsTrue(result.IsSuccess);

        var savedFile = await dbContext.TitleResearchRequestSetFiles.SingleAsync(x => x.Id == file.Id);
        var correctedExtraction = System.Text.Json.JsonSerializer.Deserialize<TitleResearchExtractionResponse>(
            savedFile.CorrectedResponse!,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        var box = correctedExtraction.Records[0].FieldBoundingBoxes!["document_date"]!;

        Assert.AreEqual(0.1, box.X);
        Assert.AreEqual(1d, box.Y);
        Assert.AreEqual(0.3, box.Width);
        Assert.AreEqual(0d, box.Height);
        Assert.AreEqual(0d, box.X1);
        Assert.AreEqual(1d, box.Y1);
        Assert.AreEqual(1d, box.X2);
        Assert.AreEqual(0.8, box.Y2);
    }

    [TestMethod]
    public async Task SaveFileReviewAsync_WhenReceptionBoundingBoxProvided_PersistsIt()
    {
        await using var dbContext = CreateDbContext(nameof(SaveFileReviewAsync_WhenReceptionBoundingBoxProvided_PersistsIt));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage(),
            new FakeRunsheetExporter());

        var file = await CreateReviewFixtureAsync(dbContext);

        var result = await service.SaveFileReviewAsync(
            file.RequestSet.RequestId,
            file.RequestSetId,
            file.Id,
            new TitleResearchFileReviewUpdateRequest
            {
                CorrectedExtraction = new TitleResearchExtractionResponse
                {
                    Records =
                    [
                        new TitleResearchRecord
                        {
                            Reception = "817464",
                            FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                            {
                                ["reception"] = new() { Page = 3, X = 0.25, Y = 0.15, Width = 0.2, Height = 0.08 }
                            }
                        }
                    ]
                }
            },
            "owner",
            false);

        Assert.IsTrue(result.IsSuccess);

        var savedFile = await dbContext.TitleResearchRequestSetFiles.SingleAsync(x => x.Id == file.Id);
        var correctedExtraction = System.Text.Json.JsonSerializer.Deserialize<TitleResearchExtractionResponse>(
            savedFile.CorrectedResponse!,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        var box = correctedExtraction.Records[0].FieldBoundingBoxes!["reception"]!;

        Assert.AreEqual("817464", correctedExtraction.Records[0].Reception);
        Assert.AreEqual(3, box.Page);
        Assert.AreEqual(0.25, box.X);
        Assert.AreEqual(0.15, box.Y);
        Assert.AreEqual(0.2, box.Width);
        Assert.AreEqual(0.08, box.Height);
    }

    [TestMethod]
    public async Task SaveFileReviewAsync_WhenReviewedFileEditedAgain_ResetsReviewStatusAndClearsSetOutput()
    {
        await using var dbContext = CreateDbContext(nameof(SaveFileReviewAsync_WhenReviewedFileEditedAgain_ResetsReviewStatusAndClearsSetOutput));
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage(),
            new FakeRunsheetExporter());

        var file = await CreateReviewFixtureAsync(
            dbContext,
            reviewStatus: "REVIEWED",
            reviewedUtc: 123,
            reviewedBy: "owner",
            setOutputUrl: "https://example.invalid/title-research/1/2/runsheet.xlsx",
            includeReviewedSibling: true);

        var result = await service.SaveFileReviewAsync(
            file.RequestSet.RequestId,
            file.RequestSetId,
            file.Id,
            new TitleResearchFileReviewUpdateRequest
            {
                CorrectedExtraction = new TitleResearchExtractionResponse
                {
                    Records =
                    [
                        new TitleResearchRecord
                        {
                            Instrument = "Reopened",
                            FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                            {
                                ["instrument"] = new() { Page = 1, X = 0.1, Y = 0.2, Width = 0.3, Height = 0.4 }
                            }
                        }
                    ]
                }
            },
            "owner",
            false);

        Assert.IsTrue(result.IsSuccess);

        var savedFile = await dbContext.TitleResearchRequestSetFiles.Include(x => x.RequestSet).SingleAsync(x => x.Id == file.Id);
        Assert.AreEqual("IN_PROGRESS", savedFile.ReviewStatus);
        Assert.IsNull(savedFile.ReviewedUtc);
        Assert.IsNull(savedFile.ReviewedBy);
        Assert.IsNull(savedFile.RequestSet.OutputUrl);
    }

    [TestMethod]
    public async Task CompleteFileReviewAsync_WhenFinalReviewedFile_RegeneratesAndUploadsRunsheet()
    {
        await using var dbContext = CreateDbContext(nameof(CompleteFileReviewAsync_WhenFinalReviewedFile_RegeneratesAndUploadsRunsheet));
        var blobStorage = new FakeBlobStorage();
        var runsheetExporter = new FakeRunsheetExporter { BytesToReturn = [9, 8, 7] };
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage,
            runsheetExporter);

        var file = await CreateReviewFixtureAsync(dbContext, reviewStatus: "PENDING", includeReviewedSibling: true);

        var result = await service.CompleteFileReviewAsync(file.RequestSet.RequestId, file.RequestSetId, file.Id, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("REVIEWED", result.Value.File.ReviewStatus);
        Assert.AreEqual($"/titleresearch/requests/{file.RequestSet.RequestId}/sets/{file.RequestSetId}/runbook", result.Value.RequestSet.OutputUrl);
        Assert.AreEqual(1, runsheetExporter.CreateRequests.Count);
        Assert.AreEqual(2, runsheetExporter.CreateRequests[0].Records.Count);
        Assert.IsTrue(blobStorage.BlobExists("title-research", $"{file.RequestSet.RequestId}/{file.RequestSetId}/runsheet.xlsx"));
    }

    [TestMethod]
    public async Task CompleteFileReviewAsync_WhenMoreFilesRemain_DoesNotRegenerateRunsheet()
    {
        await using var dbContext = CreateDbContext(nameof(CompleteFileReviewAsync_WhenMoreFilesRemain_DoesNotRegenerateRunsheet));
        var blobStorage = new FakeBlobStorage();
        var runsheetExporter = new FakeRunsheetExporter();
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage,
            runsheetExporter);

        var file = await CreateReviewFixtureAsync(dbContext, reviewStatus: "PENDING", includePendingSibling: true);

        var result = await service.CompleteFileReviewAsync(file.RequestSet.RequestId, file.RequestSetId, file.Id, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(0, runsheetExporter.CreateRequests.Count);
        Assert.IsFalse(blobStorage.BlobExists("title-research", $"{file.RequestSet.RequestId}/{file.RequestSetId}/runsheet.xlsx"));
    }

    [TestMethod]
    public async Task GetRequestRunbookAsync_WhenAllReviewableFilesReviewed_ReturnsWorkbook()
    {
        await using var dbContext = CreateDbContext(nameof(GetRequestRunbookAsync_WhenAllReviewableFilesReviewed_ReturnsWorkbook));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 1,
            Name = "Mine",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var setOne = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 1",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var setTwo = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 2",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        dbContext.TitleResearchRequestSetFiles.AddRange(
            new TitleResearchRequestSetFile
            {
                RequestSet = setOne,
                FileName = "alpha.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "1/1/alpha.pdf",
                Status = "COMPLETED",
                Response = CreateExtractionJson(1, "Set One"),
                ReviewStatus = "REVIEWED",
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            },
            new TitleResearchRequestSetFile
            {
                RequestSet = setTwo,
                FileName = "beta.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "1/2/beta.pdf",
                Status = "COMPLETED",
                Response = CreateExtractionJson(2, "Set Two"),
                ReviewStatus = "REVIEWED",
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            });
        await dbContext.SaveChangesAsync();

        var runsheetExporter = new FakeRunsheetExporter { BytesToReturn = [5, 6, 7] };
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage(),
            runsheetExporter);

        var result = await service.GetRequestRunbookAsync(1, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("title-research-request-1-runsheet.xlsx", result.Value.FileName);
        Assert.AreEqual(1, runsheetExporter.CreateRequests.Count);
        Assert.AreEqual(3, runsheetExporter.CreateRequests[0].Records.Count);
        using var stream = new MemoryStream();
        await result.Value.Content.CopyToAsync(stream);
        CollectionAssert.AreEqual(new byte[] { 5, 6, 7 }, stream.ToArray());
    }

    [TestMethod]
    public async Task GetVisibleByIdAsync_WhenSetWasStoredWithBlobUrl_ReturnsAuthenticatedSetRunbookUrl()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenSetWasStoredWithBlobUrl_ReturnsAuthenticatedSetRunbookUrl));
        var file = await CreateReviewFixtureAsync(
            dbContext,
            reviewStatus: "REVIEWED",
            reviewedUtc: 123,
            reviewedBy: "owner",
            setOutputUrl: "https://example.invalid/title-research/1/2/runsheet.xlsx",
            includeReviewedSibling: true);

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage());

        var result = await service.GetVisibleByIdAsync(file.RequestSet.RequestId, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual($"/titleresearch/requests/{file.RequestSet.RequestId}/sets/{file.RequestSetId}/runbook", result.Value.RequestSets.Single().OutputUrl);
    }

    [TestMethod]
    public async Task GetRequestRunbookAsync_WhenRequestContainsFailedFileButReviewableFilesAreReviewed_ReturnsWorkbook()
    {
        await using var dbContext = CreateDbContext(nameof(GetRequestRunbookAsync_WhenRequestContainsFailedFileButReviewableFilesAreReviewed_ReturnsWorkbook));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Id = 1,
            Name = "Mine",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };
        var requestSet = new TitleResearchRequestSet
        {
            Request = request,
            Name = "Set 1",
            Status = "FAILED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        dbContext.TitleResearchRequestSetFiles.AddRange(
            new TitleResearchRequestSetFile
            {
                RequestSet = requestSet,
                FileName = "alpha.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "1/1/alpha.pdf",
                Status = "COMPLETED",
                Response = CreateExtractionJson(1, "Reviewed"),
                ReviewStatus = "REVIEWED",
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            },
            new TitleResearchRequestSetFile
            {
                RequestSet = requestSet,
                FileName = "failed.pdf",
                FileType = "application/pdf",
                FileSize = 123,
                FileUrl = "1/1/failed.pdf",
                Status = "FAILED",
                ReviewStatus = "PENDING",
                Log = "The worker failed to parse the file.",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            });
        await dbContext.SaveChangesAsync();

        var runsheetExporter = new FakeRunsheetExporter { BytesToReturn = [5, 6, 7] };
        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService(),
            new FakeBlobStorage(),
            runsheetExporter);

        var result = await service.GetRequestRunbookAsync(1, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("title-research-request-1-runsheet.xlsx", result.Value.FileName);
        Assert.AreEqual(1, runsheetExporter.CreateRequests.Count);
        Assert.AreEqual(1, runsheetExporter.CreateRequests[0].Records.Count);
        using var stream = new MemoryStream();
        await result.Value.Content.CopyToAsync(stream);
        CollectionAssert.AreEqual(new byte[] { 5, 6, 7 }, stream.ToArray());
    }

    [TestMethod]
    public async Task GetSetRunbookAsync_WhenSetReviewed_ReturnsStoredWorkbook()
    {
        await using var dbContext = CreateDbContext(nameof(GetSetRunbookAsync_WhenSetReviewed_ReturnsStoredWorkbook));
        var blobStorage = new FakeBlobStorage();
        var file = await CreateReviewFixtureAsync(
            dbContext,
            reviewStatus: "REVIEWED",
            reviewedUtc: 123,
            reviewedBy: "owner",
            includeReviewedSibling: true);

        await blobStorage.UploadAsync(
            "title-research",
            $"{file.RequestSet.RequestId}/{file.RequestSetId}/runsheet.xlsx",
            new MemoryStream([9, 8, 7], writable: false),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage,
            new FakeRunsheetExporter());

        var result = await service.GetSetRunbookAsync(file.RequestSet.RequestId, file.RequestSetId, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual($"title-research-request-{file.RequestSet.RequestId}-set-{file.RequestSetId}-runsheet.xlsx", result.Value.FileName);
        using var stream = new MemoryStream();
        await result.Value.Content.CopyToAsync(stream);
        CollectionAssert.AreEqual(new byte[] { 9, 8, 7 }, stream.ToArray());
    }

    [TestMethod]
    public async Task GetSetRunbookAsync_WhenSetContainsFailedFileButReviewableFilesAreReviewed_ReturnsStoredWorkbook()
    {
        await using var dbContext = CreateDbContext(nameof(GetSetRunbookAsync_WhenSetContainsFailedFileButReviewableFilesAreReviewed_ReturnsStoredWorkbook));
        var blobStorage = new FakeBlobStorage();
        var file = await CreateReviewFixtureAsync(
            dbContext,
            reviewStatus: "REVIEWED",
            reviewedUtc: 123,
            reviewedBy: "owner",
            includeFailedSibling: true);

        file.RequestSet.Status = "FAILED";
        await dbContext.SaveChangesAsync();

        await blobStorage.UploadAsync(
            "title-research",
            $"{file.RequestSet.RequestId}/{file.RequestSetId}/runsheet.xlsx",
            new MemoryStream([9, 8, 7], writable: false),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        var service = new TitleResearchRequestsService(
            dbContext,
            new TestCurrentUserService("owner"),
            new TestConfigurationService
            {
                TitleResearchConfig = new TitleResearchConfig { ContainerName = "title-research" }
            },
            blobStorage,
            new FakeRunsheetExporter());

        var result = await service.GetSetRunbookAsync(file.RequestSet.RequestId, file.RequestSetId, "owner", false);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual($"title-research-request-{file.RequestSet.RequestId}-set-{file.RequestSetId}-runsheet.xlsx", result.Value.FileName);
        using var stream = new MemoryStream();
        await result.Value.Content.CopyToAsync(stream);
        CollectionAssert.AreEqual(new byte[] { 9, 8, 7 }, stream.ToArray());
    }

    private static async Task<(int requestId, int fileId)> CreateDownloadFixtureAsync(
        UnifiedPlatformDataContext dbContext,
        FakeBlobStorage blobStorage)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Name = "Mine",
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        var requestSet = new TitleResearchRequestSet
        {
            Name = "Set 1",
            Request = request,
            Status = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        var fileEntity = new TitleResearchRequestSetFile
        {
            RequestSet = requestSet,
            FileName = "alpha.pdf",
            FileType = "application/pdf",
            FileSize = 123,
            FileUrl = "1/2/alpha.pdf",
            Status = "PENDING",
            ReviewStatus = "PENDING",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        dbContext.TitleResearchRequestSetFiles.Add(fileEntity);
        await dbContext.SaveChangesAsync();

        await blobStorage.UploadAsync(
            "title-research",
            "1/2/alpha.pdf",
            CreateFile("file-a", "alpha.pdf", "application/pdf", "alpha"));

        return (request.Id, fileEntity.Id);
    }

    private static async Task<TitleResearchRequestSetFile> CreateReviewFixtureAsync(
        UnifiedPlatformDataContext dbContext,
        int recordCount = 1,
        string reviewStatus = "PENDING",
        long? reviewedUtc = null,
        string? reviewedBy = null,
        string? setOutputUrl = null,
        bool includeReviewedSibling = false,
        bool includePendingSibling = false,
        bool includeFailedSibling = false)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var request = new TitleResearchRequest
        {
            Name = "Review Request",
            Status = "COMPLETED",
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        var requestSet = new TitleResearchRequestSet
        {
            Name = "Set 1",
            Request = request,
            Status = "COMPLETED",
            OutputUrl = setOutputUrl,
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        var primaryFile = new TitleResearchRequestSetFile
        {
            RequestSet = requestSet,
            FileName = "alpha.pdf",
            FileType = "application/pdf",
            FileSize = 123,
            FileUrl = "1/2/alpha.pdf",
            Status = "COMPLETED",
            Response = CreateExtractionJson(recordCount, "Original"),
            ReviewStatus = reviewStatus,
            ReviewedUtc = reviewedUtc,
            ReviewedBy = reviewedBy,
            CreatedUtc = now,
            CreatedBy = "owner",
            ModifiedUtc = now,
            ModifiedBy = "owner",
            IsDeleted = false
        };

        dbContext.TitleResearchRequestSetFiles.Add(primaryFile);

        if (includeReviewedSibling)
        {
            dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
            {
                RequestSet = requestSet,
                FileName = "beta.pdf",
                FileType = "application/pdf",
                FileSize = 124,
                FileUrl = "1/2/beta.pdf",
                Status = "COMPLETED",
                Response = CreateExtractionJson(1, "Sibling Reviewed"),
                ReviewStatus = "REVIEWED",
                ReviewedUtc = now,
                ReviewedBy = "owner",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            });
        }

        if (includePendingSibling)
        {
            dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
            {
                RequestSet = requestSet,
                FileName = "gamma.pdf",
                FileType = "application/pdf",
                FileSize = 125,
                FileUrl = "1/2/gamma.pdf",
                Status = "COMPLETED",
                Response = CreateExtractionJson(1, "Sibling Pending"),
                ReviewStatus = "PENDING",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            });
        }

        if (includeFailedSibling)
        {
            dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
            {
                RequestSet = requestSet,
                FileName = "failed.pdf",
                FileType = "application/pdf",
                FileSize = 125,
                FileUrl = "1/2/failed.pdf",
                Status = "FAILED",
                ReviewStatus = "PENDING",
                Log = "The worker failed to parse the file.",
                CreatedUtc = now,
                CreatedBy = "owner",
                ModifiedUtc = now,
                ModifiedBy = "owner",
                IsDeleted = false
            });
        }

        await dbContext.SaveChangesAsync();
        return await dbContext.TitleResearchRequestSetFiles
            .Include(x => x.RequestSet)
                .ThenInclude(x => x.Request)
            .SingleAsync(x => x.Id == primaryFile.Id);
    }

    private static string CreateExtractionJson(int recordCount, string prefix)
    {
        var records = Enumerable.Range(1, recordCount)
            .Select(index => new TitleResearchRecord
            {
                Instrument = $"{prefix} {index}",
                Book = $"{100 + index}",
                FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                {
                    ["instrument"] = new() { Page = 1, X = 0.1, Y = 0.2, Width = 0.3, Height = 0.4 }
                }
            })
            .ToList();

        return System.Text.Json.JsonSerializer.Serialize(new TitleResearchExtractionResponse
        {
            SchemaVersion = "1.0",
            ParcelId = "parcel-1",
            Records = records
        });
    }
}
