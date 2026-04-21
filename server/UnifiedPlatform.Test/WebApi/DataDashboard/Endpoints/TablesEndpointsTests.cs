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
    public class TablesEndpointsTests
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";
        private Mock<ITablesService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<ITablesService>();
        }

        [TestMethod]
        public async Task GetTablesByDashboardAsync_WhenTablesExist_ReturnsOkWithTables()
        {
            _mockService.Setup(x => x.GetTablesByDashboard(1, false)).ReturnsAsync([CreateTable(1, 1, "Table A")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(TablesEndpoints),
                "GetTablesByDashboardAsync",
                1,
                false,
                _mockService.Object,
                CreateUserContext());

            var okResult = result as Ok<IEnumerable<TableViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetTablesByDashboardAsync_WhenNonAdminRequestsInactiveContent_ReturnsForbid()
        {
            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(TablesEndpoints),
                "GetTablesByDashboardAsync",
                1,
                true,
                _mockService.Object,
                CreateUserContext());

            Assert.IsInstanceOfType<ForbidHttpResult>(result);
            _mockService.Verify(x => x.GetTablesByDashboard(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        public async Task GetTablesByDashboardAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetTablesByDashboard(1, true)).ReturnsAsync([CreateTable(2, 1, "Hidden Table")]);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(TablesEndpoints),
                "GetTablesByDashboardAsync",
                1,
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<TableViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            _mockService.Verify(x => x.GetTablesByDashboard(1, true), Times.Once);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenAdminRequestsInactiveContent_CallsServiceWithIncludeInactive()
        {
            _mockService.Setup(x => x.GetTableById(7, true)).ReturnsAsync(CreateTable(7, 1, "Hidden Table"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(TablesEndpoints),
                "GetByIdAsync",
                7,
                true,
                _mockService.Object,
                CreateAdminContext());

            var okResult = result as Ok<TableViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(7, okResult.Value!.Id);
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

        private static DataDashboardTable CreateTable(int id, int dashboardId, string title)
        {
            return new DataDashboardTable
            {
                Id = id,
                DashboardId = dashboardId,
                Title = title,
                DisplayOrder = id,
                IsActive = true,
                ColumnSpan = 1,
                ColumnOffset = 0,
                ShowBorder = true,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };
        }
    }
}
