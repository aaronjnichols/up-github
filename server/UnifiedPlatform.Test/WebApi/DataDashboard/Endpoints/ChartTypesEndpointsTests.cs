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
    public class ChartTypesEndpointsTests
    {
        private Mock<IChartTypesService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IChartTypesService>();
        }

        #region GetAllChartTypesAsync Tests

        [TestMethod]
        public async Task GetAllAsync_WhenChartTypesExist_ReturnsOkWithChartTypes()
        {
            var chartTypes = new List<DataDashboardChartType>
            {
                new()
                {
                    Id = 1,
                    Code = "BAR",
                    Name = "Bar Chart",
                    Description = "Vertical bar chart",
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
                    Code = "LINE",
                    Name = "Line Chart",
                    Description = "Line chart with trends",
                    IsActive = true,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllChartTypes()).ReturnsAsync(chartTypes);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartTypeViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(chartTypes.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Bar Chart", viewModels[0].Name);
            Assert.AreEqual("Line Chart", viewModels[1].Name);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoChartTypesExist_ReturnsOkWithEmptyList()
        {
            var chartTypes = new List<DataDashboardChartType>();

            _mockService.Setup(x => x.GetAllChartTypes()).ReturnsAsync(chartTypes);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "GetAllAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ChartTypeViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        #endregion

        #region GetChartTypeByIdAsync Tests

        [TestMethod]
        public async Task GetByIdAsync_WhenChartTypeExists_ReturnsOkWithChartType()
        {
            var chartType = new DataDashboardChartType
            {
                Id = 1,
                Code = "BAR",
                Name = "Bar Chart",
                Description = "Vertical bar chart",
                IsActive = true,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetChartTypeById(1)).ReturnsAsync(chartType);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "GetByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ChartTypeViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Bar Chart", okResult.Value.Name);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenChartTypeDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetChartTypeById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardChartType?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "GetByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region CreateChartTypeAsync Tests

        [TestMethod]
        public async Task CreateAsync_WhenChartTypeIsValid_ReturnsCreatedWithChartType()
        {
            var request = new ChartTypeViewModel
            {
                Id = 0,
                Code = "PIE",
                Name = "Pie Chart",
                Description = "Pie chart for proportions",
                IsActive = true,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdChartType = new DataDashboardChartType
            {
                Id = 1,
                Code = "PIE",
                Name = "Pie Chart",
                Description = "Pie chart for proportions",
                IsActive = true,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateChartType(request)).ReturnsAsync(createdChartType);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<ChartTypeViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("Pie Chart", createdResult.Value.Name);
            Assert.Contains("1", createdResult.Location!);
        }

        #endregion

        #region UpdateChartTypeAsync Tests

        [TestMethod]
        public async Task UpdateAsync_WhenChartTypeExists_ReturnsOkWithUpdatedChartType()
        {
            var request = new ChartTypeViewModel
            {
                Id = 1,
                Code = "BAR",
                Name = "Updated Bar Chart",
                Description = "Updated description",
                IsActive = false,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedChartType = new DataDashboardChartType
            {
                Id = 1,
                Code = "BAR",
                Name = "Updated Bar Chart",
                Description = "Updated description",
                IsActive = false,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateChartType(It.Is<ChartTypeViewModel>(c => c.Id == 1)))
                .ReturnsAsync(updatedChartType);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<ChartTypeViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Bar Chart", okResult.Value.Name);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenChartTypeDoesNotExist_ReturnsNotFound()
        {
            var request = new ChartTypeViewModel
            {
                Id = 999,
                Code = "UNK",
                Name = "Nonexistent",
                Description = "",
                IsActive = true,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateChartType(It.IsAny<ChartTypeViewModel>()))
                .ReturnsAsync((DataDashboardChartType?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region DeleteChartTypeAsync Tests

        [TestMethod]
        public async Task DeleteAsync_WhenChartTypeExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteChartType(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenChartTypeDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteChartType(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartTypesEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion
    }
}
