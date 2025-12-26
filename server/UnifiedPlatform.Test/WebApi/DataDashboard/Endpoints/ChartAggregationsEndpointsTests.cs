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
    public class ChartAggregationsEndpointsTests
    {
        private Mock<IChartAggregationsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IChartAggregationsService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenAggregationsExist_ReturnsOkWithAggregations()
        {
            var aggregations = new List<DataDashboardChartAggregation>
            {
                new()
                {
                    Id = 1,
                    ChartId = 1,
                    AggregationType = "SUM",
                    GroupByInterval = "MONTH",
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
                    AggregationType = "AVG",
                    GroupByInterval = "QUARTER",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllChartAggregations(null)).ReturnsAsync(aggregations);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetAllAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(aggregations.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("SUM", viewModels[0].AggregationType);
            Assert.AreEqual("AVG", viewModels[1].AggregationType);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoAggregationsExist_ReturnsOkWithEmptyList()
        {
            var aggregations = new List<DataDashboardChartAggregation>();

            _mockService.Setup(x => x.GetAllChartAggregations(null)).ReturnsAsync(aggregations);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetAllAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenApplicationCodeProvided_ReturnsAggregationsForThatApplicationCode()
        {
            var aggregations = new List<DataDashboardChartAggregation>
            {
                new()
                {
                    Id = 1,
                    ChartId = 1,
                    AggregationType = "SUM",
                    GroupByInterval = "MONTH",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllChartAggregations("APP1")).ReturnsAsync(aggregations);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetAllAsync",
                "APP1",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            var viewModel = okResult.Value!.First();
            Assert.AreEqual("SUM", viewModel.AggregationType);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenApplicationCodeProvidedButNoAggregationsExist_ReturnsOkWithEmptyList()
        {
            var aggregations = new List<DataDashboardChartAggregation>();

            _mockService.Setup(x => x.GetAllChartAggregations("NONEXISTENT")).ReturnsAsync(aggregations);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetAllAsync",
                "NONEXISTENT",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenFilteredByApplicationCodeAndMultipleAggregationsExist_ReturnsOnlyFilteredAggregations()
        {
            var aggregations = new List<DataDashboardChartAggregation>
            {
                new()
                {
                    Id = 2,
                    ChartId = 2,
                    AggregationType = "AVG",
                    GroupByInterval = "QUARTER",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 3,
                    ChartId = 3,
                    AggregationType = "MAX",
                    GroupByInterval = "YEAR",
                    CreatedUtc = 3000,
                    CreatedBy = "admin",
                    ModifiedUtc = 3000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllChartAggregations("APP2")).ReturnsAsync(aggregations);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetAllAsync",
                "APP2",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("AVG", viewModels[0].AggregationType);
            Assert.AreEqual("MAX", viewModels[1].AggregationType);
            Assert.IsTrue(viewModels.All(v => v.Id > 1));
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenAggregationExists_ReturnsOkWithAggregation()
        {
            var aggregation = new DataDashboardChartAggregation
            {
                Id = 1,
                ChartId = 1,
                AggregationType = "SUM",
                GroupByInterval = "MONTH",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetChartAggregationById(1)).ReturnsAsync(aggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ChartAggregationViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("SUM", okResult.Value.AggregationType);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenAggregationDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetChartAggregationById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardChartAggregation?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetChartAggregationByChartAsync_WhenAggregationExists_ReturnsOkWithAggregation()
        {
            var aggregation = new DataDashboardChartAggregation
            {
                Id = 1,
                ChartId = 1,
                AggregationType = "SUM",
                GroupByInterval = "MONTH",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetChartAggregationByChart(1)).ReturnsAsync(aggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetChartAggregationByChartAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ChartAggregationViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.ChartId);
        }

        [TestMethod]
        public async Task GetChartAggregationByChartAsync_WhenAggregationDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetChartAggregationByChart(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardChartAggregation?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "GetChartAggregationByChartAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task CreateAsync_WhenAggregationIsValid_ReturnsCreatedWithAggregation()
        {
            var request = new ChartAggregationViewModel
            {
                Id = 0,
                ChartId = 3,
                AggregationType = "MAX",
                GroupByInterval = "YEAR",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdAggregation = new DataDashboardChartAggregation
            {
                Id = 1,
                ChartId = 3,
                AggregationType = "MAX",
                GroupByInterval = "YEAR",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateChartAggregation(request)).ReturnsAsync(createdAggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<ChartAggregationViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("MAX", createdResult.Value.AggregationType);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenAggregationExists_ReturnsOkWithUpdatedAggregation()
        {
            var request = new ChartAggregationViewModel
            {
                Id = 1,
                ChartId = 1,
                AggregationType = "MIN",
                GroupByInterval = "WEEK",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedAggregation = new DataDashboardChartAggregation
            {
                Id = 1,
                ChartId = 1,
                AggregationType = "MIN",
                GroupByInterval = "WEEK",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateChartAggregation(It.Is<ChartAggregationViewModel>(a => a.Id == 1)))
                .ReturnsAsync(updatedAggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<ChartAggregationViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("MIN", okResult.Value.AggregationType);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenAggregationDoesNotExist_ReturnsNotFound()
        {
            var request = new ChartAggregationViewModel
            {
                Id = 999,
                ChartId = 1,
                AggregationType = "SUM",
                GroupByInterval = "MONTH",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateChartAggregation(It.IsAny<ChartAggregationViewModel>()))
                .ReturnsAsync((DataDashboardChartAggregation?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenAggregationExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteChartAggregation(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenAggregationDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteChartAggregation(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartAggregationsEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
