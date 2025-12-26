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
    public class CardTypesEndpointsTests
    {
        private Mock<ICardTypesService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<ICardTypesService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenCardTypesExist_ReturnsOkWithCardTypes()
        {
            var types = new List<DataDashboardCardType>
            {
                new()
                {
                    Id = 1,
                    Code = "NUMBER",
                    Name = "Number",
                    Description = "Numeric card",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    Code = "PERCENT",
                    Name = "Percent",
                    Description = "Percent card",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCardTypes()).ReturnsAsync(types);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardTypeViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
            Assert.AreEqual("NUMBER", okResult.Value!.First().Code);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoCardTypesExist_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetAllCardTypes()).ReturnsAsync(new List<DataDashboardCardType>());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CardTypeViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCardTypeExists_ReturnsOkWithCardType()
        {
            var type = new DataDashboardCardType
            {
                Id = 1,
                Code = "NUMBER",
                Name = "Number",
                Description = "Numeric card",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetCardTypeById(1)).ReturnsAsync(type);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<CardTypeViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("NUMBER", okResult.Value.Code);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCardTypeDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCardTypeById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardCardType?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task CreateAsync_WhenCardTypeIsValid_ReturnsCreatedWithCardType()
        {
            var request = new CardTypeViewModel
            {
                Id = 0,
                Code = "NUMBER",
                Name = "Number",
                Description = "Numeric card",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var created = new DataDashboardCardType
            {
                Id = 1,
                Code = "NUMBER",
                Name = "Number",
                Description = "Numeric card",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateCardType(request)).ReturnsAsync(created);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<CardTypeViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("NUMBER", createdResult.Value.Code);
            Assert.Contains("/data-dashboards/cardtypes/", createdResult.Location!);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenCardTypeExists_ReturnsOkWithUpdatedCardType()
        {
            var request = new CardTypeViewModel
            {
                Id = 1,
                Code = "PERCENT",
                Name = "Percent",
                Description = "Updated",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updated = new DataDashboardCardType
            {
                Id = 1,
                Code = "PERCENT",
                Name = "Percent",
                Description = "Updated",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateCardType(It.Is<CardTypeViewModel>(ct => ct.Id == 1)))
                .ReturnsAsync(updated);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<CardTypeViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("PERCENT", okResult.Value.Code);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenCardTypeDoesNotExist_ReturnsNotFound()
        {
            var request = new CardTypeViewModel
            {
                Id = 999,
                Code = "X",
                Name = "Nonexistent",
                Description = "",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateCardType(It.IsAny<CardTypeViewModel>()))
                .ReturnsAsync((DataDashboardCardType?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenCardTypeExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteCardType(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenCardTypeDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteCardType(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CardTypesEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }
    }
}
