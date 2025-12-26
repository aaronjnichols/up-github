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
    public class DataPointsEndpointsTests
    {
        private Mock<IDataPointsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IDataPointsService>();
        }

        [TestMethod]
        public async Task GetAllDataPointsAsync_WhenDataPointsExist_ReturnsOkWithDataPoints()
        {
            var dataPoints = new List<DataDashboardDataPoint>
            {
                new()
                {
                    Id = 1,
                    MetricId = 1,
                    ValueTypeId = 1,
                    NumericValue = 100.5m,
                    EntryDateUtc = 1000000,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    MetricId = 1,
                    ValueTypeId = 1,
                    NumericValue = 105.2m,
                    EntryDateUtc = 2000000,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllDataPoints(null)).ReturnsAsync(dataPoints);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "GetAllDataPointsAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<DataPointViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(dataPoints.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual(100.5m, viewModels[0].NumericValue);
            Assert.AreEqual(105.2m, viewModels[1].NumericValue);
        }

        [TestMethod]
        public async Task GetAllDataPointsAsync_WhenNoDataPointsExist_ReturnsOkWithEmptyList()
        {
            var dataPoints = new List<DataDashboardDataPoint>();

            _mockService.Setup(x => x.GetAllDataPoints(null)).ReturnsAsync(dataPoints);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "GetAllDataPointsAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<DataPointViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllDataPointsAsync_WhenApplicationCodeProvided_ReturnsDataPointsForThatApplicationCode()
        {
            var dataPoints = new List<DataDashboardDataPoint>
            {
                new()
                {
                    Id = 1,
                    MetricId = 1,
                    ValueTypeId = 1,
                    NumericValue = 100.5m,
                    EntryDateUtc = 1000000,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllDataPoints("APP1")).ReturnsAsync(dataPoints);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "GetAllDataPointsAsync",
                "APP1",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<DataPointViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            var viewModel = okResult.Value!.First();
            Assert.AreEqual(100.5m, viewModel.NumericValue);
        }

        [TestMethod]
        public async Task GetAllDataPointsAsync_WhenApplicationCodeProvidedButNoDataPointsExist_ReturnsOkWithEmptyList()
        {
            var dataPoints = new List<DataDashboardDataPoint>();

            _mockService.Setup(x => x.GetAllDataPoints("NONEXISTENT")).ReturnsAsync(dataPoints);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "GetAllDataPointsAsync",
                "NONEXISTENT",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<DataPointViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllDataPointsAsync_WhenFilteredByApplicationCodeAndMultipleDataPointsExist_ReturnsOnlyFilteredDataPoints()
        {
            var dataPoints = new List<DataDashboardDataPoint>
            {
                new()
                {
                    Id = 2,
                    MetricId = 1,
                    ValueTypeId = 1,
                    NumericValue = 105.2m,
                    EntryDateUtc = 2000000,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 3,
                    MetricId = 1,
                    ValueTypeId = 1,
                    NumericValue = 110.0m,
                    EntryDateUtc = 3000000,
                    CreatedUtc = 3000,
                    CreatedBy = "admin",
                    ModifiedUtc = 3000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllDataPoints("APP2")).ReturnsAsync(dataPoints);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "GetAllDataPointsAsync",
                "APP2",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<DataPointViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual(105.2m, viewModels[0].NumericValue);
            Assert.AreEqual(110.0m, viewModels[1].NumericValue);
            Assert.IsTrue(viewModels.All(v => v.Id > 1));
        }

        [TestMethod]
        public async Task GetDataPointByIdAsync_WhenDataPointExists_ReturnsOkWithDataPoint()
        {
            var dataPoint = new DataDashboardDataPoint
            {
                Id = 1,
                MetricId = 1,
                ValueTypeId = 1,
                NumericValue = 100.5m,
                EntryDateUtc = 1000000,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetDataPointById(1)).ReturnsAsync(dataPoint);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "GetDataPointByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<DataPointViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(100.5m, okResult.Value.NumericValue);
        }

        [TestMethod]
        public async Task GetDataPointByIdAsync_WhenDataPointDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetDataPointById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardDataPoint?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "GetDataPointByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task CreateDataPointAsync_WhenDataPointIsValid_ReturnsCreatedWithDataPoint()
        {
            var request = new DataPointViewModel
            {
                Id = 0,
                MetricId = 1,
                ValueTypeId = 1,
                NumericValue = 110.0m,
                EntryDateUtc = 3000000,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdDataPoint = new DataDashboardDataPoint
            {
                Id = 1,
                MetricId = 1,
                ValueTypeId = 1,
                NumericValue = 110.0m,
                EntryDateUtc = 3000000,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateDataPoint(request)).ReturnsAsync(createdDataPoint);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "CreateDataPointAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<DataPointViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual(110.0m, createdResult.Value.NumericValue);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateDataPointAsync_WhenDataPointExists_ReturnsOkWithUpdatedDataPoint()
        {
            var request = new DataPointViewModel
            {
                Id = 1,
                MetricId = 1,
                ValueTypeId = 1,
                NumericValue = 102.5m,
                EntryDateUtc = 1000000,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedDataPoint = new DataDashboardDataPoint
            {
                Id = 1,
                MetricId = 1,
                ValueTypeId = 1,
                NumericValue = 102.5m,
                EntryDateUtc = 1000000,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateDataPoint(It.Is<DataPointViewModel>(d => d.Id == 1)))
                .ReturnsAsync(updatedDataPoint);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "UpdateDataPointAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<DataPointViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(102.5m, okResult.Value.NumericValue);
        }

        [TestMethod]
        public async Task UpdateDataPointAsync_WhenDataPointDoesNotExist_ReturnsNotFound()
        {
            var request = new DataPointViewModel
            {
                Id = 999,
                MetricId = 1,
                ValueTypeId = 1,
                NumericValue = 0,
                EntryDateUtc = 0,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateDataPoint(It.IsAny<DataPointViewModel>()))
                .ReturnsAsync((DataDashboardDataPoint?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "UpdateDataPointAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteDataPointAsync_WhenDataPointExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteDataPoint(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "DeleteDataPointAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteDataPointAsync_WhenDataPointDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteDataPoint(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DataPointsEndpoints),
                "DeleteDataPointAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
