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
    public class CardsEndpointsTests
    {
        private Mock<ICardsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<ICardsService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenCardsExist_ReturnsOkWithCards()
        {
            var cards = new List<DataDashboardCard>
            {
                new()
                {
                    Id = 1,
                    DashboardId = 1,
                    CardTypeId = 1,
                    MetricId = 10,
                    Title = "Total Emissions",
                    Description = "Scope 1+2",
                    DisplayOrder = 1,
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
                    CardTypeId = 2,
                    MetricId = 11,
                    Title = "Water Usage",
                    Description = "Monthly",
                    DisplayOrder = 2,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCards()).ReturnsAsync(cards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(cards.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Total Emissions", viewModels[0].Title);
            Assert.AreEqual("Water Usage", viewModels[1].Title);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoCardsExist_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetAllCards()).ReturnsAsync(new List<DataDashboardCard>());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCardExists_ReturnsOkWithCard()
        {
            var card = new DataDashboardCard
            {
                Id = 1,
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "Total Emissions",
                Description = "Scope 1+2",
                DisplayOrder = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetCardById(1)).ReturnsAsync(card);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<CardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Total Emissions", okResult.Value.Title);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCardDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCardById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardCard?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetCardsByDashboardAsync_WhenCardsExist_ReturnsOkWithCards()
        {
            var cards = new List<DataDashboardCard>
            {
                new()
                {
                    Id = 1,
                    DashboardId = 1,
                    CardTypeId = 1,
                    MetricId = 10,
                    Title = "Total Emissions",
                    Description = "Scope 1+2",
                    DisplayOrder = 1,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetCardsByDashboard(1)).ReturnsAsync(cards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetCardsByDashboardAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetCardsByDashboardAsync_WhenNoCardsExist_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetCardsByDashboard(It.IsAny<int>()))
                .ReturnsAsync(new List<DataDashboardCard>());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "GetCardsByDashboardAsync",
                999,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task CreateAsync_WhenCardIsValid_ReturnsCreatedWithCard()
        {
            var request = new CardViewModel
            {
                Id = 0,
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "New Card",
                Description = "A new card",
                DisplayOrder = 3,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var created = new DataDashboardCard
            {
                Id = 1,
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "New Card",
                Description = "A new card",
                DisplayOrder = 3,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateCard(request)).ReturnsAsync(created);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<CardViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("New Card", createdResult.Value.Title);
            Assert.Contains("/data-dashboards/cards/", createdResult.Location!);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenCardExists_ReturnsOkWithUpdatedCard()
        {
            var request = new CardViewModel
            {
                Id = 1,
                DashboardId = 1,
                CardTypeId = 2,
                MetricId = 11,
                Title = "Updated Card",
                Description = "Updated",
                DisplayOrder = 1,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updated = new DataDashboardCard
            {
                Id = 1,
                DashboardId = 1,
                CardTypeId = 2,
                MetricId = 11,
                Title = "Updated Card",
                Description = "Updated",
                DisplayOrder = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateCard(It.Is<CardViewModel>(c => c.Id == 1)))
                .ReturnsAsync(updated);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<CardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Card", okResult.Value.Title);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenCardDoesNotExist_ReturnsNotFound()
        {
            var request = new CardViewModel
            {
                Id = 999,
                DashboardId = 1,
                CardTypeId = 1,
                MetricId = 10,
                Title = "Nonexistent",
                Description = "",
                DisplayOrder = 1,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateCard(It.IsAny<CardViewModel>()))
                .ReturnsAsync((DataDashboardCard?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenCardExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteCard(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenCardDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteCard(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardsEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
