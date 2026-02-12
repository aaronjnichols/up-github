using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Services
{
    [TestClass]
    public class DueDiligenceServicesServiceTests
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
        public async Task CreateServiceAsync_WhenValid_CreatesServiceWithAuditFields()
        {
            await using var dbContext = CreateDbContext(nameof(CreateServiceAsync_WhenValid_CreatesServiceWithAuditFields));
            var service = new DueDiligenceServicesService(dbContext);

            var submission = new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "Environmental due diligence",
                BaseUrl = "http://localhost",
                IsActive = true
            };

            var created = await service.CreateServiceAsync(submission);

            Assert.IsNotNull(created);
            Assert.AreEqual("ENV", created.Code);
            Assert.AreEqual("Environmental", created.Name);
            Assert.AreEqual("Environmental due diligence", created.Description);
            Assert.IsTrue(created.IsActive);
            Assert.IsFalse(created.IsDeleted);
            Assert.IsFalse(string.IsNullOrWhiteSpace(created.CreatedBy));
            Assert.AreEqual(created.CreatedBy, created.ModifiedBy);
            Assert.IsGreaterThan(0L, created.CreatedUtc);
            Assert.AreEqual(created.CreatedUtc, created.ModifiedUtc);

            var fromDb = await dbContext.DueDiligenceServices.FirstOrDefaultAsync(x => x.Id == created.Id);
            Assert.IsNotNull(fromDb);
        }

        [TestMethod]
        public async Task CreateServiceAsync_WhenCodeAlreadyExists_ReturnsNull()
        {
            await using var dbContext = CreateDbContext(nameof(CreateServiceAsync_WhenCodeAlreadyExists_ReturnsNull));
            var service = new DueDiligenceServicesService(dbContext);

            var first = await service.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "First",
                BaseUrl = "http://localhost",
                IsActive = true
            });

            Assert.IsNotNull(first);

            var second = await service.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental 2",
                Description = "Second",
                BaseUrl = "http://localhost",
                IsActive = true
            });

            Assert.IsNull(second);
        }
    }
}
