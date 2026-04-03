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
    public class ChartsEndpointsTests
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";
        private Mock<IChartsService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IChartsService>();
        }

        [TestMethod]
        public async Task GetAllAsync_WhenChartsExist_ReturnsOkWithCharts()
        {
            _mockService.Setup(x => x.GetAllCharts(false)).ReturnsAsync([CreateChart(1, 1, "Chart A"), CreateChart(2, 1, "Chart B")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetAllAsync",
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNonAdminRequestsInactiveContent_ReturnsForbid()
        {
            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetAllAsync",
                true,
                _mockService.Object,
                CreateUserContext());

            Assert.IsInstanceOfType<ForbidHttpResult>(result);
            _mockService.Verify(x => x.GetAllCharts(It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetAllCharts(true)).ReturnsAsync([CreateChart(9, 1, "Hidden Chart")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetAllAsync",
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            _mockService.Verify(x => x.GetAllCharts(true), Times.Once);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenChartExists_ReturnsOkWithChart()
        {
            _mockService.Setup(x => x.GetChartById(1, false)).ReturnsAsync(CreateChart(1, 1, "Chart A"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetByIdAsync",
                1,
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<ChartViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetChartById(7, true)).ReturnsAsync(CreateChart(7, 1, "Hidden Chart"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetByIdAsync",
                7,
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<ChartViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(7, okResult.Value!.Id);
        }

        [TestMethod]
        public async Task GetChartsByDashboardAsync_WhenChartsExist_ReturnsOkWithCharts()
        {
            _mockService.Setup(x => x.GetChartsByDashboard(1, false)).ReturnsAsync([CreateChart(1, 1, "Chart A")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetChartsByDashboardAsync",
                1,
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetChartsByDashboardAsync_WhenNonAdminRequestsInactiveContent_ReturnsForbid()
        {
            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetChartsByDashboardAsync",
                1,
                true,
                _mockService.Object,
                CreateUserContext());

            Assert.IsInstanceOfType<ForbidHttpResult>(result);
            _mockService.Verify(x => x.GetChartsByDashboard(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        public async Task GetChartsBySectionAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetChartsBySection(10, true)).ReturnsAsync([CreateChart(3, 1, "Hidden Section Chart")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ChartsEndpoints),
                "GetChartsBySectionAsync",
                10,
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<ChartViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            _mockService.Verify(x => x.GetChartsBySection(10, true), Times.Once);
        }

        private static HttpContext CreateUserContext()
        {
            return new DefaultHttpContext();
        }

        private static HttpContext CreateAdminContext()
        {
            var context = new DefaultHttpContext();
            context.Items["UserClaims"] = new List<string> { AdminClaim };
            return context;
        }

        private static DataDashboardChart CreateChart(int id, int dashboardId, string title)
        {
            return new DataDashboardChart
            {
                Id = id,
                DashboardId = dashboardId,
                ChartTypeId = 1,
                Title = title,
                Description = "desc",
                DisplayOrder = id,
                RefreshIntervalSeconds = 3600,
                IsActive = true,
                ColumnSpan = 1,
                ColumnOffset = 0,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };
        }
    }
}
