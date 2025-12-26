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
    public class ChartMetricsEndpointsTests
    {
        private Mock<IChartMetricsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IChartMetricsService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenChartMetricsExist_ReturnsOkWithChartMetrics()
        {
            var chartMetrics = new List<DataDashboardChartMetric>
            {
                new()
                {
                    Id = 1,
                    ChartId = 1,
                    MetricId = 1,
                    DisplayOrder = 1,
                    IsVisibleByDefault = true,
                    Color = "#FF0000",
                    ChartType = "LINE",
                    YAxisId = "1",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    ChartId = 1,
                    MetricId = 2,
                    DisplayOrder = 2,
                    IsVisibleByDefault = false,
                    Color = "#00FF00",
                    ChartType = "BAR",
                    YAxisId = "2",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllChartMetrics()).ReturnsAsync(chartMetrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartMetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(chartMetrics.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual(1, viewModels[0].MetricId);
            Assert.AreEqual(2, viewModels[1].MetricId);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoChartMetricsExist_ReturnsOkWithEmptyList()
        {
            var chartMetrics = new List<DataDashboardChartMetric>();

            _mockService.Setup(x => x.GetAllChartMetrics()).ReturnsAsync(chartMetrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartMetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenChartMetricExists_ReturnsOkWithChartMetric()
        {
            var chartMetric = new DataDashboardChartMetric
            {
                Id = 1,
                ChartId = 1,
                MetricId = 1,
                DisplayOrder = 1,
                IsVisibleByDefault = true,
                Color = "#FF0000",
                ChartType = "LINE",
                YAxisId = "1",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetChartMetricById(1)).ReturnsAsync(chartMetric);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ChartMetricViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(1, okResult.Value.MetricId);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenChartMetricDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetChartMetricById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardChartMetric?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetChartMetricsByChartAsync_WhenMetricsExist_ReturnsOkWithMetrics()
        {
            var chartMetrics = new List<DataDashboardChartMetric>
            {
                new()
                {
                    Id = 1,
                    ChartId = 1,
                    MetricId = 1,
                    DisplayOrder = 1,
                    IsVisibleByDefault = true,
                    Color = "#FF0000",
                    ChartType = "LINE",
                    YAxisId = "1",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetChartMetricsByChart(1)).ReturnsAsync(chartMetrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "GetChartMetricsByChartAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartMetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetChartMetricsByChartAsync_WhenNoMetricsExist_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetChartMetricsByChart(It.IsAny<int>()))
                .ReturnsAsync(new List<DataDashboardChartMetric>());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "GetChartMetricsByChartAsync",
                999,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartMetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task CreateAsync_WhenChartMetricIsValid_ReturnsCreatedWithChartMetric()
        {
            var request = new ChartMetricViewModel
            {
                Id = 0,
                ChartId = 2,
                MetricId = 3,
                DisplayOrder = 1,
                IsVisibleByDefault = true,
                Color = "#0000FF",
                ChartType = "AREA",
                YAxisId = "3",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdChartMetric = new DataDashboardChartMetric
            {
                Id = 1,
                ChartId = 2,
                MetricId = 3,
                DisplayOrder = 1,
                IsVisibleByDefault = true,
                Color = "#0000FF",
                ChartType = "AREA",
                YAxisId = "3",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateChartMetric(request)).ReturnsAsync(createdChartMetric);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<ChartMetricViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual(3, createdResult.Value.MetricId);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenChartMetricExists_ReturnsOkWithUpdatedChartMetric()
        {
            var request = new ChartMetricViewModel
            {
                Id = 1,
                ChartId = 1,
                MetricId = 1,
                DisplayOrder = 2,
                IsVisibleByDefault = false,
                Color = "#FFFF00",
                ChartType = "SCATTER",
                YAxisId = "2",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedChartMetric = new DataDashboardChartMetric
            {
                Id = 1,
                ChartId = 1,
                MetricId = 1,
                DisplayOrder = 2,
                IsVisibleByDefault = false,
                Color = "#FFFF00",
                ChartType = "SCATTER",
                YAxisId = "2",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateChartMetric(It.Is<ChartMetricViewModel>(c => c.Id == 1)))
                .ReturnsAsync(updatedChartMetric);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<ChartMetricViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(2, okResult.Value.DisplayOrder);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenChartMetricDoesNotExist_ReturnsNotFound()
        {
            var request = new ChartMetricViewModel
            {
                Id = 999,
                ChartId = 1,
                MetricId = 1,
                DisplayOrder = 1,
                IsVisibleByDefault = true,
                Color = "#FF0000",
                ChartType = "LINE",
                YAxisId = "1",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateChartMetric(It.IsAny<ChartMetricViewModel>()))
                .ReturnsAsync((DataDashboardChartMetric?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenChartMetricExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteChartMetric(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenChartMetricDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteChartMetric(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartMetricsEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
