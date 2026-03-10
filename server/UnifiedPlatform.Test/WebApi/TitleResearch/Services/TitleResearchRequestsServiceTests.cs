using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;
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
            InAppSenderIdentifier = "system"
        };
        public EntraUserConfig EntraUserConfig => new();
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
    public async Task GetVisibleByIdAsync_WhenUserIsOwner_ReturnsRequest()
    {
        await using var dbContext = CreateDbContext(nameof(GetVisibleByIdAsync_WhenUserIsOwner_ReturnsRequest));
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        dbContext.TitleResearchRequests.Add(new TitleResearchRequest
        {
            Id = 42,
            Name = "Mine",
            Status = "PENDING",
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
}
