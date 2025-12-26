using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.DataDashboard;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DataDashboard.Endpoints
{
    [TestClass]
    public class ChartDateRangeFiltersEndpointsTests
    {
        private Mock<IChartDateRangeFiltersService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IChartDateRangeFiltersService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenFiltersExist_ReturnsOkWithFilters()
        {
            var filters = new List<DataDashboardChartDateRangeFilter>
            {
                new()
                {
                    Id = 1,
                    ChartId = 1,
                    StartDateUtc = 1000000,
                    EndDateUtc = 2000000,
                    UseRelativeRange = false,
                    RelativeDays = 0,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    ChartId = 2,
                    StartDateUtc = 0,
                    EndDateUtc = 0,
                    UseRelativeRange = true,
                    RelativeDays = 30,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllChartDateRangeFilters()).ReturnsAsync(filters);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartDateRangeFilterViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(filters.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual(1, viewModels[0].ChartId);
            Assert.AreEqual(2, viewModels[1].ChartId);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoFiltersExist_ReturnsOkWithEmptyList()
        {
            var filters = new List<DataDashboardChartDateRangeFilter>();

            _mockService.Setup(x => x.GetAllChartDateRangeFilters()).ReturnsAsync(filters);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartDateRangeFilterViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenFilterExists_ReturnsOkWithFilter()
        {
            var filter = new DataDashboardChartDateRangeFilter
            {
                Id = 1,
                ChartId = 1,
                StartDateUtc = 1000000,
                EndDateUtc = 2000000,
                UseRelativeRange = false,
                RelativeDays = 0,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetChartDateRangeFilterById(1)).ReturnsAsync(filter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ChartDateRangeFilterViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(1, okResult.Value.ChartId);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenFilterDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetChartDateRangeFilterById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardChartDateRangeFilter?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetChartDateRangeFilterByChartAsync_WhenFilterExists_ReturnsOkWithFilter()
        {
            var filter = new DataDashboardChartDateRangeFilter
            {
                Id = 1,
                ChartId = 1,
                StartDateUtc = 1000000,
                EndDateUtc = 2000000,
                UseRelativeRange = false,
                RelativeDays = 0,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetChartDateRangeFilterByChart(1)).ReturnsAsync(filter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "GetChartDateRangeFilterByChartAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ChartDateRangeFilterViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.ChartId);
        }

        [TestMethod]
        public async Task GetChartDateRangeFilterByChartAsync_WhenFilterDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetChartDateRangeFilterByChart(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardChartDateRangeFilter?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "GetChartDateRangeFilterByChartAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task CreateAsync_WhenFilterIsValid_ReturnsCreatedWithFilter()
        {
            var request = new ChartDateRangeFilterViewModel
            {
                Id = 0,
                ChartId = 3,
                StartDateUtc = 3000000,
                EndDateUtc = 4000000,
                UseRelativeRange = false,
                RelativeDays = 0,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdFilter = new DataDashboardChartDateRangeFilter
            {
                Id = 1,
                ChartId = 3,
                StartDateUtc = 3000000,
                EndDateUtc = 4000000,
                UseRelativeRange = false,
                RelativeDays = 0,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateChartDateRangeFilter(request)).ReturnsAsync(createdFilter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<ChartDateRangeFilterViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual(3, createdResult.Value.ChartId);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenFilterExists_ReturnsOkWithUpdatedFilter()
        {
            var request = new ChartDateRangeFilterViewModel
            {
                Id = 1,
                ChartId = 1,
                StartDateUtc = 1500000,
                EndDateUtc = 2500000,
                UseRelativeRange = true,
                RelativeDays = 60,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedFilter = new DataDashboardChartDateRangeFilter
            {
                Id = 1,
                ChartId = 1,
                StartDateUtc = 1500000,
                EndDateUtc = 2500000,
                UseRelativeRange = true,
                RelativeDays = 60,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateChartDateRangeFilter(It.Is<ChartDateRangeFilterViewModel>(f => f.Id == 1)))
                .ReturnsAsync(updatedFilter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<ChartDateRangeFilterViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(60, okResult.Value.RelativeDays);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenFilterDoesNotExist_ReturnsNotFound()
        {
            var request = new ChartDateRangeFilterViewModel
            {
                Id = 999,
                ChartId = 1,
                StartDateUtc = 1000000,
                EndDateUtc = 2000000,
                UseRelativeRange = false,
                RelativeDays = 0,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateChartDateRangeFilter(It.IsAny<ChartDateRangeFilterViewModel>()))
                .ReturnsAsync((DataDashboardChartDateRangeFilter?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenFilterExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteChartDateRangeFilter(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenFilterDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteChartDateRangeFilter(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartDateRangeFiltersEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
