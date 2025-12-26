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
    public class ChartsEndpointsTests
    {
        private Mock<IChartsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IChartsService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenChartsExist_ReturnsOkWithCharts()
        {
            var charts = new List<DataDashboardChart>
            {
                new()
                {
                    Id = 1,
                    DashboardId = 1,
                    ChartTypeId = 1,
                    Title = "Carbon Emissions Trend",
                    Description = "Yearly carbon emissions",
                    DisplayOrder = 1,
                    RefreshIntervalSeconds = 3600,
                    IsActive = true,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    DashboardId = 1,
                    ChartTypeId = 2,
                    Title = "Water Usage Overview",
                    Description = "Monthly water consumption",
                    DisplayOrder = 2,
                    RefreshIntervalSeconds = 3600,
                    IsActive = true,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCharts()).ReturnsAsync(charts);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(charts.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Carbon Emissions Trend", viewModels[0].Title);
            Assert.AreEqual("Water Usage Overview", viewModels[1].Title);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoChartsExist_ReturnsOkWithEmptyList()
        {
            var charts = new List<DataDashboardChart>();

            _mockService.Setup(x => x.GetAllCharts()).ReturnsAsync(charts);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenChartExists_ReturnsOkWithChart()
        {
            var chart = new DataDashboardChart
            {
                Id = 1,
                DashboardId = 1,
                ChartTypeId = 1,
                Title = "Carbon Emissions Trend",
                Description = "Yearly carbon emissions",
                DisplayOrder = 1,
                RefreshIntervalSeconds = 3600,
                IsActive = true,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetChartById(1)).ReturnsAsync(chart);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ChartViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Carbon Emissions Trend", okResult.Value.Title);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenChartDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetChartById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardChart?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetChartsByDashboardAsync_WhenChartsExist_ReturnsOkWithCharts()
        {
            var charts = new List<DataDashboardChart>
            {
                new()
                {
                    Id = 1,
                    DashboardId = 1,
                    ChartTypeId = 1,
                    Title = "Carbon Emissions Trend",
                    Description = "Yearly carbon emissions",
                    DisplayOrder = 1,
                    RefreshIntervalSeconds = 3600,
                    IsActive = true,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetChartsByDashboard(1)).ReturnsAsync(charts);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetChartsByDashboardAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetChartsByDashboardAsync_WhenNoChartsExist_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetChartsByDashboard(It.IsAny<int>()))
                .ReturnsAsync(new List<DataDashboardChart>());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetChartsByDashboardAsync",
                999,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task CreateAsync_WhenChartIsValid_ReturnsCreatedWithChart()
        {
            var request = new ChartViewModel
            {
                Id = 0,
                DashboardId = 1,
                ChartTypeId = 1,
                Title = "New Chart",
                Description = "A new chart",
                DisplayOrder = 3,
                RefreshIntervalSeconds = 3600,
                IsActive = true,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdChart = new DataDashboardChart
            {
                Id = 1,
                DashboardId = 1,
                ChartTypeId = 1,
                Title = "New Chart",
                Description = "A new chart",
                DisplayOrder = 3,
                RefreshIntervalSeconds = 3600,
                IsActive = true,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateChart(request)).ReturnsAsync(createdChart);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<ChartViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("New Chart", createdResult.Value.Title);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenChartExists_ReturnsOkWithUpdatedChart()
        {
            var request = new ChartViewModel
            {
                Id = 1,
                DashboardId = 1,
                ChartTypeId = 1,
                Title = "Updated Carbon Emissions",
                Description = "Updated description",
                DisplayOrder = 1,
                RefreshIntervalSeconds = 1800,
                IsActive = false,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedChart = new DataDashboardChart
            {
                Id = 1,
                DashboardId = 1,
                ChartTypeId = 1,
                Title = "Updated Carbon Emissions",
                Description = "Updated description",
                DisplayOrder = 1,
                RefreshIntervalSeconds = 1800,
                IsActive = false,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateChart(It.Is<ChartViewModel>(c => c.Id == 1)))
                .ReturnsAsync(updatedChart);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<ChartViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Carbon Emissions", okResult.Value.Title);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenChartDoesNotExist_ReturnsNotFound()
        {
            var request = new ChartViewModel
            {
                Id = 999,
                DashboardId = 1,
                ChartTypeId = 1,
                Title = "Nonexistent",
                Description = "",
                DisplayOrder = 1,
                RefreshIntervalSeconds = 3600,
                IsActive = true,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateChart(It.IsAny<ChartViewModel>()))
                .ReturnsAsync((DataDashboardChart?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenChartExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteChart(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenChartDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteChart(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
