using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DataDashboard.Services
{
    [TestClass]
    public class SectionsServiceTests
    {
        private Mock<ICurrentUserService> _currentUserService = null!;

        [TestInitialize]
        public void Setup()
        {
            _currentUserService = new Mock<ICurrentUserService>();
            _currentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\tester");
        }

        [TestMethod]
        public async Task CreateSection_PersistsDashboardRangeConstraint()
        {
            await using var dbContext = CreateDbContext();
            SeedBaseData(dbContext);
            var service = new SectionsService(dbContext, _currentUserService.Object);

            var created = await service.CreateSection(CreateRequest(true));

            Assert.IsTrue(created.ConstrainDateOptionsToDashboardRange);
        }

        [TestMethod]
        public async Task UpdateSection_PersistsDashboardRangeConstraint()
        {
            await using var dbContext = CreateDbContext();
            SeedBaseData(dbContext);
            dbContext.DataDashboardSections.Add(new DataDashboardSection
            {
                Id = 7,
                DashboardId = 1,
                Title = "Original",
                DisplayOrder = 0,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ConstrainDateOptionsToDashboardRange = false,
                ShowBorder = true,
                IsActive = true,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            });
            await dbContext.SaveChangesAsync();
            var service = new SectionsService(dbContext, _currentUserService.Object);

            var updated = await service.UpdateSection(new SectionViewModel
            {
                Id = 7,
                DashboardId = 1,
                Title = "Updated",
                DisplayOrder = 0,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ConstrainDateOptionsToDashboardRange = true,
                ShowBorder = true,
                IsActive = true
            });

            Assert.IsNotNull(updated);
            Assert.IsTrue(updated.ConstrainDateOptionsToDashboardRange);
        }

        private static UnifiedPlatformDataContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        private static void SeedBaseData(UnifiedPlatformDataContext dbContext)
        {
            dbContext.DataDashboardDashboards.Add(new DataDashboardDashboard
            {
                Id = 1,
                ApplicationCode = "ESG",
                Name = "Dashboard",
                IsPublic = true,
                DisplayOrder = 0,
                ColumnCount = 2,
                ShowDateRangePicker = false,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            });
            dbContext.SaveChanges();
        }

        private static SectionViewModel CreateRequest(bool constrainDateOptionsToDashboardRange)
        {
            return new SectionViewModel
            {
                DashboardId = 1,
                Title = "Section",
                DisplayOrder = 0,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ConstrainDateOptionsToDashboardRange = constrainDateOptionsToDashboardRange,
                ShowBorder = true,
                IsActive = true
            };
        }
    }
}
