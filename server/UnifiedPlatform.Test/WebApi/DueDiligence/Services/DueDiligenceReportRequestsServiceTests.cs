using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Services
{
    [TestClass]
    public class DueDiligenceReportRequestsServiceTests
    {
        private sealed class TestCurrentUserService : ICurrentUserService
        {
            public string UnknownUserName => "System";
            public string GetCurrentUser() => "AHI\\testuser";
            public string GetCurrentUserId() => "test-user-id";
            public Task<bool> IsInAnySecurityGroup(IEnumerable<string> securityGroups) => Task.FromResult(false);
        }

        private static readonly ICurrentUserService CurrentUserService = new TestCurrentUserService();

        private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        [TestMethod]
        public async Task CreateAsync_WhenValid_CreatesRequestWithAuditFields()
        {
            await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenValid_CreatesRequestWithAuditFields));
            var service = new DueDiligenceReportRequestsService(dbContext, CurrentUserService);

            var created = await service.CreateAsync(new DueDiligenceReportRequestSubmission
            {
                Files = new List<DueDiligenceReportRequestFileSubmission>
                {
                    new DueDiligenceReportRequestFileSubmission
                    {
                        FileName = "siteplan.pdf",
                        FileType = "pdf",
                        FileSize = 123,
                        FileUrl = "https://example.test/siteplan.pdf"
                    }
                },
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true
            });

            Assert.IsNotNull(created);
            Assert.HasCount(1, created.DueDiligenceReportRequestFiles);
            Assert.AreEqual("siteplan.pdf", created.DueDiligenceReportRequestFiles.First().FileName);
            Assert.AreEqual("pdf", created.DueDiligenceReportRequestFiles.First().FileType);
            Assert.AreEqual(123, created.DueDiligenceReportRequestFiles.First().FileSize);
            Assert.AreEqual("https://example.test/siteplan.pdf", created.DueDiligenceReportRequestFiles.First().FileUrl);
            Assert.AreEqual("Project", created.ProjectName);
            Assert.AreEqual("P-001", created.ProjectNumber);
            Assert.AreEqual("https://example.test/logo.png", created.LogoUrl);
            Assert.IsFalse(created.IsDeleted);
            Assert.IsFalse(string.IsNullOrWhiteSpace(created.CreatedBy));
            Assert.AreEqual(created.CreatedBy, created.ModifiedBy);
            Assert.IsGreaterThan(0L, created.CreatedUtc);
            Assert.AreEqual(created.CreatedUtc, created.ModifiedUtc);

            var fromDb = await dbContext.DueDiligenceReportRequests.FirstOrDefaultAsync(x => x.Id == created.Id);
            Assert.IsNotNull(fromDb);
        }

        [TestMethod]
        public async Task CreateAsync_NormalizesProjectNameAndDrawnByToUpperInvariant()
        {
            await using var dbContext = CreateDbContext(nameof(CreateAsync_NormalizesProjectNameAndDrawnByToUpperInvariant));
            var service = new DueDiligenceReportRequestsService(dbContext, CurrentUserService);

            var created = await service.CreateAsync(new DueDiligenceReportRequestSubmission
            {
                Files = new List<DueDiligenceReportRequestFileSubmission>
                {
                    new DueDiligenceReportRequestFileSubmission
                    {
                        FileName = "siteplan.pdf",
                        FileType = "pdf",
                        FileSize = 123,
                        FileUrl = "https://example.test/siteplan.pdf"
                    }
                },
                ProjectName = "North Phoenix Commerce Park",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "jd",
                LogoUrl = "",
                MapScale = 100,
                IncludeReport = true
            });

            Assert.AreEqual("NORTH PHOENIX COMMERCE PARK", created.ProjectName);
            Assert.AreEqual("JD", created.DrawnBy);

            var fromDb = await dbContext.DueDiligenceReportRequests.FirstAsync(x => x.Id == created.Id);
            Assert.AreEqual("NORTH PHOENIX COMMERCE PARK", fromDb.ProjectName);
            Assert.AreEqual("JD", fromDb.DrawnBy);
        }

        [TestMethod]
        public async Task GetAllAsync_ExcludesDeleted()
        {
            await using var dbContext = CreateDbContext(nameof(GetAllAsync_ExcludesDeleted));
            var service = new DueDiligenceReportRequestsService(dbContext, CurrentUserService);

            var created1 = await service.CreateAsync(new DueDiligenceReportRequestSubmission
            {
                Files = new List<DueDiligenceReportRequestFileSubmission>
                {
                    new DueDiligenceReportRequestFileSubmission
                    {
                        FileName = "a.pdf",
                        FileType = "pdf",
                        FileSize = 1,
                        FileUrl = "https://example.test/a.pdf"
                    }
                },
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true
            });

            var created2 = await service.CreateAsync(new DueDiligenceReportRequestSubmission
            {
                Files = new List<DueDiligenceReportRequestFileSubmission>
                {
                    new DueDiligenceReportRequestFileSubmission
                    {
                        FileName = "b.pdf",
                        FileType = "pdf",
                        FileSize = 1,
                        FileUrl = "https://example.test/b.pdf"
                    }
                },
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true
            });

            created2.IsDeleted = true;
            await dbContext.SaveChangesAsync();

            var all = await service.GetAllAsync();

            Assert.HasCount(1, all);
            Assert.AreEqual(created1.Id, all[0].Id);
        }

        [TestMethod]
        public async Task GetRecentAsync_ReturnsOnlyRecentNonDeleted()
        {
            await using var dbContext = CreateDbContext(nameof(GetRecentAsync_ReturnsOnlyRecentNonDeleted));
            var service = new DueDiligenceReportRequestsService(dbContext, CurrentUserService);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var recentFromUtc = DateTimeOffset.UtcNow.AddMonths(-1).ToUnixTimeMilliseconds();

            dbContext.DueDiligenceReportRequests.AddRange(
                new Models.DueDiligenceSchema.DueDiligenceReportRequest
                {
                    ProjectName = "Recent",
                    ProjectNumber = "R-001",
                    CompanyName = "Company",
                    DrawnBy = "JD",
                    LogoUrl = "",
                    MapScale = 100,
                    IncludeReport = true,
                    Status = "PENDING",
                    CreatedUtc = now,
                    CreatedBy = "AHI\\testuser",
                    ModifiedUtc = now,
                    ModifiedBy = "AHI\\testuser",
                    IsDeleted = false
                },
                new Models.DueDiligenceSchema.DueDiligenceReportRequest
                {
                    ProjectName = "Old",
                    ProjectNumber = "O-001",
                    CompanyName = "Company",
                    DrawnBy = "JD",
                    LogoUrl = "",
                    MapScale = 100,
                    IncludeReport = true,
                    Status = "PENDING",
                    CreatedUtc = DateTimeOffset.UtcNow.AddMonths(-2).ToUnixTimeMilliseconds(),
                    CreatedBy = "AHI\\testuser",
                    ModifiedUtc = now,
                    ModifiedBy = "AHI\\testuser",
                    IsDeleted = false
                },
                new Models.DueDiligenceSchema.DueDiligenceReportRequest
                {
                    ProjectName = "DeletedRecent",
                    ProjectNumber = "D-001",
                    CompanyName = "Company",
                    DrawnBy = "JD",
                    LogoUrl = "",
                    MapScale = 100,
                    IncludeReport = true,
                    Status = "PENDING",
                    CreatedUtc = now,
                    CreatedBy = "AHI\\testuser",
                    ModifiedUtc = now,
                    ModifiedBy = "AHI\\testuser",
                    IsDeleted = true
                });

            await dbContext.SaveChangesAsync();

            var recent = await service.GetRecentAsync(recentFromUtc);

            Assert.HasCount(1, recent);
            Assert.AreEqual("Recent", recent[0].ProjectName);
        }

        [TestMethod]
        public async Task GetRecentAsync_WithCreatedByFilter_ReturnsOnlyMatchingUser()
        {
            await using var dbContext = CreateDbContext(nameof(GetRecentAsync_WithCreatedByFilter_ReturnsOnlyMatchingUser));
            var service = new DueDiligenceReportRequestsService(dbContext, CurrentUserService);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var recentFromUtc = DateTimeOffset.UtcNow.AddMonths(-1).ToUnixTimeMilliseconds();

            dbContext.DueDiligenceReportRequests.AddRange(
                new Models.DueDiligenceSchema.DueDiligenceReportRequest
                {
                    ProjectName = "Mine",
                    ProjectNumber = "M-001",
                    CompanyName = "Company",
                    DrawnBy = "JD",
                    LogoUrl = "",
                    MapScale = 100,
                    IncludeReport = true,
                    Status = "PENDING",
                    CreatedUtc = now,
                    CreatedBy = "AHI\\testuser",
                    ModifiedUtc = now,
                    ModifiedBy = "AHI\\testuser",
                    IsDeleted = false
                },
                new Models.DueDiligenceSchema.DueDiligenceReportRequest
                {
                    ProjectName = "OtherUser",
                    ProjectNumber = "U-001",
                    CompanyName = "Company",
                    DrawnBy = "JD",
                    LogoUrl = "",
                    MapScale = 100,
                    IncludeReport = true,
                    Status = "PENDING",
                    CreatedUtc = now,
                    CreatedBy = "AHI\\otheruser",
                    ModifiedUtc = now,
                    ModifiedBy = "AHI\\otheruser",
                    IsDeleted = false
                });

            await dbContext.SaveChangesAsync();

            var recentForUser = await service.GetRecentAsync(recentFromUtc, "AHI\\testuser");

            Assert.HasCount(1, recentForUser);
            Assert.AreEqual("Mine", recentForUser[0].ProjectName);
        }

        [TestMethod]
        public async Task CreateAsync_WhenLogoUrlBlank_PreservesBlankValue()
        {
            await using var dbContext = CreateDbContext(nameof(CreateAsync_WhenLogoUrlBlank_PreservesBlankValue));
            var service = new DueDiligenceReportRequestsService(dbContext, CurrentUserService);

            var created = await service.CreateAsync(new DueDiligenceReportRequestSubmission
            {
                Files = new List<DueDiligenceReportRequestFileSubmission>
                {
                    new DueDiligenceReportRequestFileSubmission
                    {
                        FileName = "siteplan.pdf",
                        FileType = "pdf",
                        FileSize = 123,
                        FileUrl = "https://example.test/siteplan.pdf"
                    }
                },
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "",
                MapScale = 100,
                IncludeReport = true
            });

            Assert.AreEqual(string.Empty, created.LogoUrl);
        }
    }
}
