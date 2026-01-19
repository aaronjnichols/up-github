using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Services
{
    [TestClass]
    public class DueDiligenceServiceOutputsServiceTests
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
        public async Task CreateOutputAsync_WhenValid_CreatesOutputWithAuditFields()
        {
            await using var dbContext = CreateDbContext(nameof(CreateOutputAsync_WhenValid_CreatesOutputWithAuditFields));
            var servicesService = new DueDiligenceServicesService(dbContext, CurrentUserService);
            var outputsService = new DueDiligenceServiceOutputsService(dbContext, CurrentUserService);

            var createdService = await servicesService.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "Environmental due diligence",
                IsActive = true
            });

            Assert.IsNotNull(createdService);

            var createdOutput = await outputsService.CreateOutputAsync(createdService.Id, new DueDiligenceServiceOutputSubmission
            {
                Code = "REPORT",
                Name = "Report",
                IsActive = true
            });

            Assert.IsNotNull(createdOutput);
            Assert.AreEqual(createdService.Id, createdOutput.ServiceId);
            Assert.AreEqual("REPORT", createdOutput.Code);
            Assert.AreEqual("Report", createdOutput.Name);
            Assert.IsTrue(createdOutput.IsActive);
            Assert.IsFalse(createdOutput.IsDeleted);
            Assert.IsFalse(string.IsNullOrWhiteSpace(createdOutput.CreatedBy));
            Assert.IsGreaterThan(0L, createdOutput.CreatedUtc);
            Assert.AreEqual(createdOutput.CreatedBy, createdOutput.ModifiedBy);
        }

        [TestMethod]
        public async Task CreateOutputAsync_WhenCodeAlreadyExists_ReturnsNull()
        {
            await using var dbContext = CreateDbContext(nameof(CreateOutputAsync_WhenCodeAlreadyExists_ReturnsNull));
            var servicesService = new DueDiligenceServicesService(dbContext, CurrentUserService);
            var outputsService = new DueDiligenceServiceOutputsService(dbContext, CurrentUserService);

            var createdService = await servicesService.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "Environmental due diligence",
                IsActive = true
            });

            Assert.IsNotNull(createdService);

            var first = await outputsService.CreateOutputAsync(createdService.Id, new DueDiligenceServiceOutputSubmission
            {
                Code = "REPORT",
                Name = "Report",
                IsActive = true
            });

            Assert.IsNotNull(first);

            var second = await outputsService.CreateOutputAsync(createdService.Id, new DueDiligenceServiceOutputSubmission
            {
                Code = "REPORT",
                Name = "Report 2",
                IsActive = true
            });

            Assert.IsNull(second);
        }

        [TestMethod]
        public async Task CreateOutputOptionAsync_WhenValid_CreatesOutputOption()
        {
            await using var dbContext = CreateDbContext(nameof(CreateOutputOptionAsync_WhenValid_CreatesOutputOption));
            var servicesService = new DueDiligenceServicesService(dbContext, CurrentUserService);
            var outputsService = new DueDiligenceServiceOutputsService(dbContext, CurrentUserService);

            var createdService = await servicesService.CreateServiceAsync(new DueDiligenceServiceSubmission
            {
                Code = "ENV",
                Name = "Environmental",
                Description = "Environmental due diligence",
                IsActive = true
            });

            Assert.IsNotNull(createdService);

            var createdOption = await outputsService.CreateOutputOptionAsync(createdService.Id, new DueDiligenceServiceOutputOptionSubmission
            {
                TypeCode = "TEXT",
                Code = "FORMAT",
                Name = "Format",
                DefaultValue = "PDF",
                IsActive = true
            });

            Assert.IsNotNull(createdOption);
            Assert.AreEqual(createdService.Id, createdOption.ServiceId);
            Assert.AreEqual("TEXT", createdOption.TypeCode);
            Assert.AreEqual("FORMAT", createdOption.Code);
            Assert.AreEqual("Format", createdOption.Name);
            Assert.AreEqual("PDF", createdOption.DefaultValue);
            Assert.IsFalse(string.IsNullOrWhiteSpace(createdOption.CreatedBy));
            Assert.IsGreaterThan(0L, createdOption.CreatedUtc);
        }

        [TestMethod]
        public async Task CreateOutputOptionAsync_WhenServiceDoesNotExist_ReturnsNull()
        {
            await using var dbContext = CreateDbContext(nameof(CreateOutputOptionAsync_WhenServiceDoesNotExist_ReturnsNull));
            var outputsService = new DueDiligenceServiceOutputsService(dbContext, CurrentUserService);

            var createdOption = await outputsService.CreateOutputOptionAsync(999, new DueDiligenceServiceOutputOptionSubmission
            {
                TypeCode = "TEXT",
                Code = "FORMAT",
                Name = "Format",
                DefaultValue = "PDF",
                IsActive = true
            });

            Assert.IsNull(createdOption);
        }
    }
}
