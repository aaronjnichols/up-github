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
    public class CardAggregationsEndpointsTests
    {
        private Mock<ICardAggregationsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<ICardAggregationsService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenAggregationsExist_ReturnsOkWithAggregations()
        {
            var aggregations = new List<DataDashboardCardAggregation>
            {
                new()
                {
                    Id = 1,
                    CardId = 1,
                    AggregationType = "SUM",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    CardId = 2,
                    AggregationType = "AVG",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCardAggregations(null)).ReturnsAsync(aggregations);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "GetAllAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(aggregations.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("SUM", viewModels[0].AggregationType);
            Assert.AreEqual("AVG", viewModels[1].AggregationType);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoAggregationsExist_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetAllCardAggregations(null)).ReturnsAsync(new List<DataDashboardCardAggregation>());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "GetAllAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenApplicationCodeProvided_ReturnsAggregationsForThatApplicationCode()
        {
            var aggregations = new List<DataDashboardCardAggregation>
            {
                new()
                {
                    Id = 1,
                    CardId = 1,
                    AggregationType = "SUM",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCardAggregations("APP1")).ReturnsAsync(aggregations);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "GetAllAsync",
                "APP1",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardAggregationViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            Assert.AreEqual("SUM", okResult.Value!.First().AggregationType);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenAggregationExists_ReturnsOkWithAggregation()
        {
            var aggregation = new DataDashboardCardAggregation
            {
                Id = 1,
                CardId = 1,
                AggregationType = "SUM",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetCardAggregationById(1)).ReturnsAsync(aggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<CardAggregationViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("SUM", okResult.Value.AggregationType);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenAggregationDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCardAggregationById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardCardAggregation?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetCardAggregationByCardAsync_WhenAggregationExists_ReturnsOkWithAggregation()
        {
            var aggregation = new DataDashboardCardAggregation
            {
                Id = 1,
                CardId = 1,
                AggregationType = "SUM",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetCardAggregationByCard(1)).ReturnsAsync(aggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "GetCardAggregationByCardAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<CardAggregationViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.CardId);
        }

        [TestMethod]
        public async Task GetCardAggregationByCardAsync_WhenAggregationDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCardAggregationByCard(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardCardAggregation?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "GetCardAggregationByCardAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task CreateAsync_WhenAggregationIsValid_ReturnsCreatedWithAggregation()
        {
            var request = new CardAggregationViewModel
            {
                Id = 0,
                CardId = 3,
                AggregationType = "MAX",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdAggregation = new DataDashboardCardAggregation
            {
                Id = 1,
                CardId = 3,
                AggregationType = "MAX",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateCardAggregation(request)).ReturnsAsync(createdAggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<CardAggregationViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("MAX", createdResult.Value.AggregationType);
            Assert.Contains("/data-dashboards/cardaggregations/", createdResult.Location!);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenAggregationExists_ReturnsOkWithUpdatedAggregation()
        {
            var request = new CardAggregationViewModel
            {
                Id = 1,
                CardId = 1,
                AggregationType = "MIN",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedAggregation = new DataDashboardCardAggregation
            {
                Id = 1,
                CardId = 1,
                AggregationType = "MIN",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateCardAggregation(It.Is<CardAggregationViewModel>(a => a.Id == 1)))
                .ReturnsAsync(updatedAggregation);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<CardAggregationViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("MIN", okResult.Value.AggregationType);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenAggregationDoesNotExist_ReturnsNotFound()
        {
            var request = new CardAggregationViewModel
            {
                Id = 999,
                CardId = 1,
                AggregationType = "SUM",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateCardAggregation(It.IsAny<CardAggregationViewModel>()))
                .ReturnsAsync((DataDashboardCardAggregation?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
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
            _mockService.Setup(x => x.SoftDeleteCardAggregation(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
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
            _mockService.Setup(x => x.SoftDeleteCardAggregation(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardAggregationsEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
