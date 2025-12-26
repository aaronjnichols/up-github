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
    public class CardDateRangeFiltersEndpointsTests
    {
        private Mock<ICardDateRangeFiltersService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<ICardDateRangeFiltersService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenFiltersExist_ReturnsOkWithFilters()
        {
            var filters = new List<DataDashboardCardDateRangeFilter>
            {
                new()
                {
                    Id = 1,
                    CardId = 1,
                    StartDateUtc = 1000000,
                    EndDateUtc = 2000000,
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
                    StartDateUtc = 3000000,
                    EndDateUtc = 4000000,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCardDateRangeFilters(null)).ReturnsAsync(filters);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "GetAllAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardDateRangeFilterViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(filters.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual(1, viewModels[0].CardId);
            Assert.AreEqual(2, viewModels[1].CardId);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoFiltersExist_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetAllCardDateRangeFilters(null)).ReturnsAsync(new List<DataDashboardCardDateRangeFilter>());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "GetAllAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardDateRangeFilterViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenApplicationCodeProvided_ReturnsFiltersForThatApplicationCode()
        {
            var filters = new List<DataDashboardCardDateRangeFilter>
            {
                new()
                {
                    Id = 1,
                    CardId = 1,
                    StartDateUtc = 1000000,
                    EndDateUtc = 2000000,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCardDateRangeFilters("APP1")).ReturnsAsync(filters);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "GetAllAsync",
                "APP1",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardDateRangeFilterViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            Assert.AreEqual(1, okResult.Value!.First().CardId);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenFilterExists_ReturnsOkWithFilter()
        {
            var filter = new DataDashboardCardDateRangeFilter
            {
                Id = 1,
                CardId = 1,
                StartDateUtc = 1000000,
                EndDateUtc = 2000000,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetCardDateRangeFilterById(1)).ReturnsAsync(filter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<CardDateRangeFilterViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(1, okResult.Value.CardId);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenFilterDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCardDateRangeFilterById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardCardDateRangeFilter?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetByCardAsync_WhenFilterExists_ReturnsOkWithFilter()
        {
            var filter = new DataDashboardCardDateRangeFilter
            {
                Id = 1,
                CardId = 1,
                StartDateUtc = 1000000,
                EndDateUtc = 2000000,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetCardDateRangeFilterByCard(1)).ReturnsAsync(filter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "GetByCardAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<CardDateRangeFilterViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.CardId);
        }

        [TestMethod]
        public async Task GetByCardAsync_WhenFilterDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCardDateRangeFilterByCard(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardCardDateRangeFilter?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "GetByCardAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task CreateAsync_WhenFilterIsValid_ReturnsCreatedWithFilter()
        {
            var request = new CardDateRangeFilterViewModel
            {
                Id = 0,
                CardId = 3,
                StartDateUtc = 3000000,
                EndDateUtc = 4000000,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdFilter = new DataDashboardCardDateRangeFilter
            {
                Id = 1,
                CardId = 3,
                StartDateUtc = 3000000,
                EndDateUtc = 4000000,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateCardDateRangeFilter(request)).ReturnsAsync(createdFilter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<CardDateRangeFilterViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual(3, createdResult.Value.CardId);
            Assert.Contains("/data-dashboards/carddaterangefilters/", createdResult.Location!);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenFilterExists_ReturnsOkWithUpdatedFilter()
        {
            var request = new CardDateRangeFilterViewModel
            {
                Id = 1,
                CardId = 1,
                StartDateUtc = 1500000,
                EndDateUtc = 2500000,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedFilter = new DataDashboardCardDateRangeFilter
            {
                Id = 1,
                CardId = 1,
                StartDateUtc = 1500000,
                EndDateUtc = 2500000,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateCardDateRangeFilter(It.Is<CardDateRangeFilterViewModel>(f => f.Id == 1)))
                .ReturnsAsync(updatedFilter);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<CardDateRangeFilterViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual(2500000, okResult.Value.EndDateUtc);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenFilterDoesNotExist_ReturnsNotFound()
        {
            var request = new CardDateRangeFilterViewModel
            {
                Id = 999,
                CardId = 1,
                StartDateUtc = 1000000,
                EndDateUtc = 2000000,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateCardDateRangeFilter(It.IsAny<CardDateRangeFilterViewModel>()))
                .ReturnsAsync((DataDashboardCardDateRangeFilter?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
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
            _mockService.Setup(x => x.SoftDeleteCardDateRangeFilter(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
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
            _mockService.Setup(x => x.SoftDeleteCardDateRangeFilter(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardDateRangeFiltersEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
