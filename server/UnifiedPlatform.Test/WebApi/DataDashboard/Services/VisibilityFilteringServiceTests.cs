using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;

namespace UnifiedPlatform.Test.WebApi.DataDashboard.Services
{
    [TestClass]
    public class VisibilityFilteringServiceTests
    {
        private Mock<ICurrentUserService> _currentUserService = null!;

        [TestInitialize]
        public void Setup()
        {
            _currentUserService = new Mock<ICurrentUserService>();
            _currentUserService.Setup(x => x.GetCurrentUser()).Returns("AHI\\tester");
        }

        [TestMethod]
        public async Task GetAllCards_WhenIncludeInactiveIsFalse_ReturnsOnlyVisibleCards()
        {
            await using var dbContext = CreateDbContext();
            SeedCardData(dbContext);
            var service = new CardsService(dbContext, _currentUserService.Object);

            var results = await service.GetAllCards();

            CollectionAssert.AreEquivalent(new[] { 1, 3 }, results.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public async Task GetAllCards_WhenIncludeInactiveIsTrue_ReturnsAllNonDeletedCards()
        {
            await using var dbContext = CreateDbContext();
            SeedCardData(dbContext);
            var service = new CardsService(dbContext, _currentUserService.Object);

            var results = await service.GetAllCards(true);

            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, results.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public async Task GetAllCharts_WhenIncludeInactiveIsFalse_ReturnsOnlyVisibleCharts()
        {
            await using var dbContext = CreateDbContext();
            SeedChartData(dbContext);
            var service = new ChartsService(dbContext, _currentUserService.Object);

            var results = await service.GetAllCharts();

            CollectionAssert.AreEquivalent(new[] { 1, 3 }, results.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public async Task GetAllCharts_WhenIncludeInactiveIsTrue_ReturnsAllNonDeletedCharts()
        {
            await using var dbContext = CreateDbContext();
            SeedChartData(dbContext);
            var service = new ChartsService(dbContext, _currentUserService.Object);

            var results = await service.GetAllCharts(true);

            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, results.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public async Task GetAllTables_WhenIncludeInactiveIsFalse_ReturnsOnlyVisibleTables()
        {
            await using var dbContext = CreateDbContext();
            SeedTableData(dbContext);
            var service = new TablesService(dbContext, _currentUserService.Object);

            var results = await service.GetAllTables();

            CollectionAssert.AreEquivalent(new[] { 1, 3 }, results.Select(x => x.Id).ToArray());
        }

        [TestMethod]
        public async Task GetAllTables_WhenIncludeInactiveIsTrue_ReturnsAllNonDeletedTables()
        {
            await using var dbContext = CreateDbContext();
            SeedTableData(dbContext);
            var service = new TablesService(dbContext, _currentUserService.Object);

            var results = await service.GetAllTables(true);

            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, results.Select(x => x.Id).ToArray());
        }

        private static UnifiedPlatformDataContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        private static void SeedCardData(UnifiedPlatformDataContext dbContext)
        {
            SeedDashboardsAndSections(dbContext);
            dbContext.DataDashboardCardTypes.Add(CreateCardType(1));
            dbContext.DataDashboardCards.AddRange(
                CreateCard(1, 1, null, true),
                CreateCard(2, 1, null, false),
                CreateCard(3, 1, 10, true),
                CreateCard(4, 1, 11, true),
                CreateCard(5, 2, null, true));
            dbContext.SaveChanges();
        }

        private static void SeedChartData(UnifiedPlatformDataContext dbContext)
        {
            SeedDashboardsAndSections(dbContext);
            dbContext.DataDashboardChartTypes.Add(CreateChartType(1));
            dbContext.DataDashboardCharts.AddRange(
                CreateChart(1, 1, null, true),
                CreateChart(2, 1, null, false),
                CreateChart(3, 1, 10, true),
                CreateChart(4, 1, 11, true),
                CreateChart(5, 2, null, true));
            dbContext.SaveChanges();
        }

        private static void SeedTableData(UnifiedPlatformDataContext dbContext)
        {
            SeedDashboardsAndSections(dbContext);
            dbContext.DataDashboardTables.AddRange(
                CreateTable(1, 1, null, true),
                CreateTable(2, 1, null, false),
                CreateTable(3, 1, 10, true),
                CreateTable(4, 1, 11, true),
                CreateTable(5, 2, null, true));
            dbContext.SaveChanges();
        }

        private static void SeedDashboardsAndSections(UnifiedPlatformDataContext dbContext)
        {
            dbContext.DataDashboardDashboards.AddRange(
                CreateDashboard(1, true),
                CreateDashboard(2, false));
            dbContext.DataDashboardSections.AddRange(
                CreateSection(10, 1, true),
                CreateSection(11, 1, false));
            dbContext.SaveChanges();
        }

        private static DataDashboardDashboard CreateDashboard(int id, bool isPublic)
        {
            return new DataDashboardDashboard
            {
                Id = id,
                ApplicationCode = "ESG",
                Name = $"Dashboard {id}",
                IsPublic = isPublic,
                DisplayOrder = id,
                ColumnCount = 2,
                ShowDateRangePicker = false,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            };
        }

        private static DataDashboardSection CreateSection(int id, int dashboardId, bool isActive)
        {
            return new DataDashboardSection
            {
                Id = id,
                DashboardId = dashboardId,
                Title = $"Section {id}",
                DisplayOrder = id,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ShowBorder = true,
                IsActive = isActive,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            };
        }

        private static DataDashboardCardType CreateCardType(int id)
        {
            return new DataDashboardCardType
            {
                Id = id,
                Code = "metric",
                Name = "Metric",
                IsMetric = true,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            };
        }

        private static DataDashboardChartType CreateChartType(int id)
        {
            return new DataDashboardChartType
            {
                Id = id,
                Code = "bar",
                Name = "Bar",
                IsActive = true,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            };
        }

        private static DataDashboardCard CreateCard(int id, int dashboardId, int? sectionId, bool isActive)
        {
            return new DataDashboardCard
            {
                Id = id,
                DashboardId = dashboardId,
                CardTypeId = 1,
                SectionId = sectionId,
                Title = $"Card {id}",
                DisplayOrder = id,
                IsActive = isActive,
                ShowBorder = true,
                ShowAggregationStrategy = true,
                ColumnSpan = 1,
                ColumnOffset = 0,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            };
        }

        private static DataDashboardChart CreateChart(int id, int dashboardId, int? sectionId, bool isActive)
        {
            return new DataDashboardChart
            {
                Id = id,
                DashboardId = dashboardId,
                ChartTypeId = 1,
                SectionId = sectionId,
                Title = $"Chart {id}",
                DisplayOrder = id,
                RefreshIntervalSeconds = 0,
                IsActive = isActive,
                ColumnSpan = 1,
                ColumnOffset = 0,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            };
        }

        private static DataDashboardTable CreateTable(int id, int dashboardId, int? sectionId, bool isActive)
        {
            return new DataDashboardTable
            {
                Id = id,
                DashboardId = dashboardId,
                SectionId = sectionId,
                Title = $"Table {id}",
                DisplayOrder = id,
                IsActive = isActive,
                ColumnSpan = 1,
                ColumnOffset = 0,
                ShowBorder = true,
                CreatedUtc = 1000,
                CreatedBy = "seed",
                ModifiedUtc = 1000,
                ModifiedBy = "seed",
                IsDeleted = false
            };
        }
    }
}
