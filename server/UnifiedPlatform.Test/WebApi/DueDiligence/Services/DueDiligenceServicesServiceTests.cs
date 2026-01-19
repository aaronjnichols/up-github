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
            public Task<bool> IsInSecurityGroup(string securityGroupList) => Task.FromResult(false);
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
            var service = new DueDiligenceServicesService(dbContext, CurrentUserService);

            var submission = new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "Environmental due diligence",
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
            var service = new DueDiligenceServicesService(dbContext, CurrentUserService);

            var first = await service.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "First",
                IsActive = true
            });

            Assert.IsNotNull(first);

            var second = await service.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental 2",
                Description = "Second",
                IsActive = true
            });

            Assert.IsNull(second);
        }

        [TestMethod]
        public async Task CreateServiceOptionAsync_WhenServiceExists_CreatesOption()
        {
            await using var dbContext = CreateDbContext(nameof(CreateServiceOptionAsync_WhenServiceExists_CreatesOption));
            var service = new DueDiligenceServicesService(dbContext, CurrentUserService);

            var createdService = await service.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "Environmental due diligence",
                IsActive = true
            });

            Assert.IsNotNull(createdService);

            var createdOption = await service.CreateServiceOptionAsync(createdService.Id, new DueDiligenceServiceOptionSubmission
            {
                TypeCode = "TEXT",
                Code = "SCOPE",
                Name = "Scope",
                DefaultValue = "Phase I",
                IsActive = true
            });

            Assert.IsNotNull(createdOption);
            Assert.AreEqual(createdService.Id, createdOption.ServiceId);
            Assert.AreEqual("TEXT", createdOption.TypeCode);
            Assert.AreEqual("SCOPE", createdOption.Code);
            Assert.AreEqual("Scope", createdOption.Name);
            Assert.AreEqual("Phase I", createdOption.DefaultValue);
            Assert.IsFalse(string.IsNullOrWhiteSpace(createdOption.CreatedBy));
            Assert.IsGreaterThan(0L, createdOption.CreatedUtc);
        }

        [TestMethod]
        public async Task CreateServiceOptionAsync_WhenServiceDoesNotExist_ReturnsNull()
        {
            await using var dbContext = CreateDbContext(nameof(CreateServiceOptionAsync_WhenServiceDoesNotExist_ReturnsNull));
            var service = new DueDiligenceServicesService(dbContext, CurrentUserService);

            var createdOption = await service.CreateServiceOptionAsync(999, new DueDiligenceServiceOptionSubmission
            {
                TypeCode = "TEXT",
                Code = "SCOPE",
                Name = "Scope",
                DefaultValue = "Phase I",
                IsActive = true
            });

            Assert.IsNull(createdOption);
        }
    }
}
