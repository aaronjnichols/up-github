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
    public class UnitsOfMeasureEndpointsTests
    {
        private Mock<IUnitsOfMeasureService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IUnitsOfMeasureService>();
        }

        #region GetAllUnitsOfMeasureAsync Tests

        [TestMethod]
        public async Task GetAllUnitsOfMeasureAsync_WhenUnitsExist_ReturnsOkWithUnits()
        {
            var units = new List<DataDashboardUnitsOfMeasure>
            {
                new()
                {
                    Id = 1,
                    Name = "Kilograms",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    Name = "Liters",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllUnitsOfMeasure()).ReturnsAsync(units);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "GetAllUnitsOfMeasureAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<UnitsOfMeasureViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(units.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Kilograms", viewModels[0].Name);
            Assert.AreEqual("Liters", viewModels[1].Name);
        }

        [TestMethod]
        public async Task GetAllUnitsOfMeasureAsync_WhenNoUnitsExist_ReturnsOkWithEmptyList()
        {
            var units = new List<DataDashboardUnitsOfMeasure>();

            _mockService.Setup(x => x.GetAllUnitsOfMeasure()).ReturnsAsync(units);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "GetAllUnitsOfMeasureAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<UnitsOfMeasureViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        #endregion

        #region GetUnitsOfMeasureByIdAsync Tests

        [TestMethod]
        public async Task GetUnitsOfMeasureByIdAsync_WhenUnitExists_ReturnsOkWithUnit()
        {
            var unit = new DataDashboardUnitsOfMeasure
            {
                Id = 1,
                Name = "Kilograms",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetUnitsOfMeasureById(1)).ReturnsAsync(unit);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "GetUnitsOfMeasureByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<UnitsOfMeasureViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Kilograms", okResult.Value.Name);
        }

        [TestMethod]
        public async Task GetUnitsOfMeasureByIdAsync_WhenUnitDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetUnitsOfMeasureById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardUnitsOfMeasure?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "GetUnitsOfMeasureByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region CreateUnitsOfMeasureAsync Tests

        [TestMethod]
        public async Task CreateUnitsOfMeasureAsync_WhenUnitIsValid_ReturnsCreatedWithUnit()
        {
            var request = new UnitsOfMeasureViewModel
            {
                Id = 0,
                Name = "Metric Tons",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdUnit = new DataDashboardUnitsOfMeasure
            {
                Id = 1,
                Name = "Metric Tons",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateUnitsOfMeasure(request)).ReturnsAsync(createdUnit);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "CreateUnitsOfMeasureAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<UnitsOfMeasureViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("Metric Tons", createdResult.Value.Name);
            Assert.Contains("1", createdResult.Location!);
        }

        #endregion

        #region UpdateUnitsOfMeasureAsync Tests

        [TestMethod]
        public async Task UpdateUnitsOfMeasureAsync_WhenUnitExists_ReturnsOkWithUpdatedUnit()
        {
            var request = new UnitsOfMeasureViewModel
            {
                Id = 1,
                Name = "Updated Kilograms",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedUnit = new DataDashboardUnitsOfMeasure
            {
                Id = 1,
                Name = "Updated Kilograms",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateUnitsOfMeasure(It.Is<UnitsOfMeasureViewModel>(u => u.Id == 1)))
                .ReturnsAsync(updatedUnit);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "UpdateUnitsOfMeasureAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<UnitsOfMeasureViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Kilograms", okResult.Value.Name);
        }

        [TestMethod]
        public async Task UpdateUnitsOfMeasureAsync_WhenUnitDoesNotExist_ReturnsNotFound()
        {
            var request = new UnitsOfMeasureViewModel
            {
                Id = 999,
                Name = "Nonexistent",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateUnitsOfMeasure(It.IsAny<UnitsOfMeasureViewModel>()))
                .ReturnsAsync((DataDashboardUnitsOfMeasure?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "UpdateUnitsOfMeasureAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region DeleteUnitsOfMeasureAsync Tests

        [TestMethod]
        public async Task DeleteUnitsOfMeasureAsync_WhenUnitExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteUnitsOfMeasure(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "DeleteUnitsOfMeasureAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteUnitsOfMeasureAsync_WhenUnitDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteUnitsOfMeasure(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(UnitsOfMeasureEndpoints),
                "DeleteUnitsOfMeasureAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion
    }
}
