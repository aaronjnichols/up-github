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
    public class MetricsEndpointsTests
    {
        private Mock<IMetricsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IMetricsService>();
        }

        #region GetAllMetricsAsync Tests

        [TestMethod]
        public async Task GetAllMetricsAsync_WhenMetricsExist_ReturnsOkWithMetrics()
        {
            var metrics = new List<DataDashboardMetric>
            {
                new()
                {
                    Id = 1,
                    CategoryId = 1,
                    Name = "Carbon Emissions",
                    DataType = "Numeric",
                UnitOfMeasureId = 1,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    CategoryId = 2,
                    Name = "Water Usage",
                    DataType = "Numeric",
                UnitOfMeasureId = 2,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllMetrics(null)).ReturnsAsync(metrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "GetAllMetricsAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<MetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(metrics.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Carbon Emissions", viewModels[0].Name);
            Assert.AreEqual("Water Usage", viewModels[1].Name);
        }

        [TestMethod]
        public async Task GetAllMetricsAsync_WhenNoMetricsExist_ReturnsOkWithEmptyList()
        {
            var metrics = new List<DataDashboardMetric>();

            _mockService.Setup(x => x.GetAllMetrics(null)).ReturnsAsync(metrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "GetAllMetricsAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<MetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllMetricsAsync_WhenApplicationCodeProvided_ReturnsMetricsForThatApplicationCode()
        {
            var metrics = new List<DataDashboardMetric>
            {
                new()
                {
                    Id = 1,
                    CategoryId = 1,
                    Name = "Carbon Emissions",
                    DataType = "Numeric",
                UnitOfMeasureId = 1,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllMetrics("APP1")).ReturnsAsync(metrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "GetAllMetricsAsync",
                "APP1",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<MetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            var viewModel = okResult.Value!.First();
            Assert.AreEqual("Carbon Emissions", viewModel.Name);
        }

        [TestMethod]
        public async Task GetAllMetricsAsync_WhenApplicationCodeProvidedButNoMetricsExist_ReturnsOkWithEmptyList()
        {
            var metrics = new List<DataDashboardMetric>();

            _mockService.Setup(x => x.GetAllMetrics("NONEXISTENT")).ReturnsAsync(metrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "GetAllMetricsAsync",
                "NONEXISTENT",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<MetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllMetricsAsync_WhenFilteredByApplicationCodeAndMultipleMetricsExist_ReturnsOnlyFilteredMetrics()
        {
            var metrics = new List<DataDashboardMetric>
            {
                new()
                {
                    Id = 2,
                    CategoryId = 2,
                    Name = "Water Usage",
                    DataType = "Numeric",
                UnitOfMeasureId = 2,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 3,
                    CategoryId = 2,
                    Name = "Energy Consumption",
                    DataType = "Numeric",
                UnitOfMeasureId = 3,
                    CreatedUtc = 3000,
                    CreatedBy = "admin",
                    ModifiedUtc = 3000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllMetrics("APP2")).ReturnsAsync(metrics);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "GetAllMetricsAsync",
                "APP2",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<MetricViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Water Usage", viewModels[0].Name);
            Assert.AreEqual("Energy Consumption", viewModels[1].Name);
            Assert.IsTrue(viewModels.All(v => v.Id > 1));
        }

        #endregion

        #region GetMetricByIdAsync Tests

        [TestMethod]
        public async Task GetMetricByIdAsync_WhenMetricExists_ReturnsOkWithMetric()
        {
            var metric = new DataDashboardMetric
            {
                Id = 1,
                CategoryId = 1,
                Name = "Carbon Emissions",
                DataType = "Numeric",
                UnitOfMeasureId = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetMetricById(1)).ReturnsAsync(metric);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "GetMetricByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<MetricViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Carbon Emissions", okResult.Value.Name);
        }

        [TestMethod]
        public async Task GetMetricByIdAsync_WhenMetricDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetMetricById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardMetric?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "GetMetricByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region CreateMetricAsync Tests

        [TestMethod]
        public async Task CreateMetricAsync_WhenMetricIsValid_ReturnsCreatedWithMetric()
        {
            var request = new MetricViewModel
            {
                Id = 0,
                CategoryId = 1,
                Name = "Energy Consumption",
                DataType = "Numeric",
                UnitOfMeasureId = 1,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdMetric = new DataDashboardMetric
            {
                Id = 1,
                CategoryId = 1,
                Name = "Energy Consumption",
                DataType = "Numeric",
                UnitOfMeasureId = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateMetric(request)).ReturnsAsync(createdMetric);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "CreateMetricAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<MetricViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("Energy Consumption", createdResult.Value.Name);
            Assert.Contains("1", createdResult.Location!);
        }

        #endregion

        #region UpdateMetricAsync Tests

        [TestMethod]
        public async Task UpdateMetricAsync_WhenMetricExists_ReturnsOkWithUpdatedMetric()
        {
            var request = new MetricViewModel
            {
                Id = 1,
                CategoryId = 1,
                Name = "Updated Carbon Emissions",
                DataType = "Numeric",
                UnitOfMeasureId = 1,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedMetric = new DataDashboardMetric
            {
                Id = 1,
                CategoryId = 1,
                Name = "Updated Carbon Emissions",
                DataType = "Numeric",
                UnitOfMeasureId = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateMetric(It.Is<MetricViewModel>(m => m.Id == 1)))
                .ReturnsAsync(updatedMetric);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "UpdateMetricAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<MetricViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Carbon Emissions", okResult.Value.Name);
        }

        [TestMethod]
        public async Task UpdateMetricAsync_WhenMetricDoesNotExist_ReturnsNotFound()
        {
            var request = new MetricViewModel
            {
                Id = 999,
                CategoryId = 1,
                Name = "Nonexistent",
                DataType = "Numeric",
                UnitOfMeasureId = 1,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateMetric(It.IsAny<MetricViewModel>()))
                .ReturnsAsync((DataDashboardMetric?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "UpdateMetricAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region DeleteMetricAsync Tests

        [TestMethod]
        public async Task DeleteMetricAsync_WhenMetricExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteMetric(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "DeleteMetricAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteMetricAsync_WhenMetricDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteMetric(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(MetricsEndpoints),
                "DeleteMetricAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion
    }
}
