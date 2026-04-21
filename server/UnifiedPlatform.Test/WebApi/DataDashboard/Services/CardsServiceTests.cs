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
    public class CardsServiceTests
    {
        private Mock<ICurrentUserService> _currentUserService = null!;

        [TestInitialize]
        public void Setup()
        {
            _currentUserService = new Mock<ICurrentUserService>();
            _currentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\tester");
        }

        [TestMethod]
        public async Task CreateCard_PersistsRoundingFields()
        {
            await using var dbContext = CreateDbContext();
            SeedBaseData(dbContext);
            var service = new CardsService(dbContext, _currentUserService.Object);

            var created = await service.CreateCard(CreateRequest());

            Assert.IsTrue(created.RoundEnabled);
            Assert.AreEqual("up", created.RoundMode);
            Assert.AreEqual(2, created.RoundDecimalPlaces);
        }

        [TestMethod]
        public async Task UpdateCard_PersistsRoundingFields()
        {
            await using var dbContext = CreateDbContext();
            SeedBaseData(dbContext);
            dbContext.DataDashboardCards.Add(new DataDashboardCard
            {
                Id = 7,
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "Original",
                DisplayOrder = 0,
                IsActive = true,
                ShowBorder = true,
                ShowAggregationStrategy = true,
                RoundEnabled = false,
                ColumnSpan = 1,
                ColumnOffset = 0,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            });
            await dbContext.SaveChangesAsync();
            var service = new CardsService(dbContext, _currentUserService.Object);

            var updated = await service.UpdateCard(new CardViewModel
            {
                Id = 7,
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "Updated",
                DisplayOrder = 0,
                IsActive = true,
                ShowBorder = true,
                ShowAggregationStrategy = true,
                RoundEnabled = true,
                RoundMode = "down",
                RoundDecimalPlaces = 1,
                ColumnSpan = 1,
                ColumnOffset = 0
            });

            Assert.IsNotNull(updated);
            Assert.IsTrue(updated.RoundEnabled);
            Assert.AreEqual("down", updated.RoundMode);
            Assert.AreEqual(1, updated.RoundDecimalPlaces);
        }

        [TestMethod]
        public async Task DuplicateCard_CopiesRoundingFields()
        {
            await using var dbContext = CreateDbContext();
            SeedBaseData(dbContext);
            dbContext.DataDashboardCards.Add(new DataDashboardCard
            {
                Id = 8,
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "Original",
                DisplayOrder = 0,
                IsActive = true,
                ShowBorder = true,
                ShowAggregationStrategy = true,
                RoundEnabled = true,
                RoundMode = "up",
                RoundDecimalPlaces = 3,
                ColumnSpan = 1,
                ColumnOffset = 0,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            });
            await dbContext.SaveChangesAsync();
            var service = new CardsService(dbContext, _currentUserService.Object);

            var duplicated = await service.DuplicateCard(8);

            Assert.IsNotNull(duplicated);
            Assert.IsTrue(duplicated.RoundEnabled);
            Assert.AreEqual("up", duplicated.RoundMode);
            Assert.AreEqual(3, duplicated.RoundDecimalPlaces);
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
            dbContext.DataDashboardCardTypes.Add(new DataDashboardCardType
            {
                Id = 1,
                Code = "metric",
                Name = "Metric",
                IsMetric = true,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            });
            dbContext.DataDashboardCategories.Add(new DataDashboardCategory
            {
                Id = 1,
                ApplicationCode = "ESG",
                Name = "Category",
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            });
            dbContext.DataDashboardMetrics.Add(new DataDashboardMetric
            {
                Id = 10,
                CategoryId = 1,
                Name = "Metric",
                DataType = "Numeric",
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            });
            dbContext.SaveChanges();
        }

        private static CardViewModel CreateRequest()
        {
            return new CardViewModel
            {
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "Rounded",
                DisplayOrder = 0,
                IsActive = true,
                ShowBorder = true,
                ShowAggregationStrategy = true,
                RoundEnabled = true,
                RoundMode = "up",
                RoundDecimalPlaces = 2,
                ColumnSpan = 1,
                ColumnOffset = 0
            };
        }
    }
}
