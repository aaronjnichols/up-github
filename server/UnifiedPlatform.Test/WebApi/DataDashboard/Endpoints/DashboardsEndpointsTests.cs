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
    public class DashboardsEndpointsTests
    {
        private Mock<IDashboardsService> _mockService = null!;
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IDashboardsService>();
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

        #region GetAllDashboardsAsync Tests

        [TestMethod]
        public async Task GetAllAsync_WhenDashboardsExist_ReturnsOkWithDashboards()
        {
            var dashboards = new List<DataDashboardDashboard>
            {
                new()
                {
                    Id = 1,
                    Name = "Environmental Dashboard",
                    ApplicationCode = "APP1",
                    Description = "Environmental metrics and trends",
                    IsPublic = true,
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
                    Name = "Social Dashboard",
                    ApplicationCode = "APP1",
                    Description = "Social metrics and trends",
                    IsPublic = false,
                    DisplayOrder = 2,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllDashboards(null)).ReturnsAsync(dashboards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetAllAsync", (string?)null, true, _mockService.Object, CreateAdminContext());

            var okResult = result as Ok<IEnumerable<DashboardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(dashboards.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Environmental Dashboard", viewModels[0].Name);
            Assert.AreEqual("Social Dashboard", viewModels[1].Name);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenCallerIsNotAdmin_ReturnsOnlyPublicDashboards()
        {
            var dashboards = new List<DataDashboardDashboard>
            {
                new() { Id = 1, Name = "Public Dashboard", IsPublic = true, ApplicationCode = "APP1", DisplayOrder = 1, CreatedUtc = 1000, CreatedBy = "admin", ModifiedUtc = 1000, ModifiedBy = "admin" },
                new() { Id = 2, Name = "Hidden Dashboard", IsPublic = false, ApplicationCode = "APP1", DisplayOrder = 2, CreatedUtc = 1000, CreatedBy = "admin", ModifiedUtc = 1000, ModifiedBy = "admin" }
            };

            _mockService.Setup(x => x.GetAllDashboards("APP1")).ReturnsAsync(dashboards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetAllAsync", "APP1", false, _mockService.Object, CreateUserContext());

            var okResult = result as Ok<IEnumerable<DashboardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            Assert.AreEqual("Public Dashboard", okResult.Value!.First().Name);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenNoDashboardsExist_ReturnsOkWithEmptyList()
        {
            var dashboards = new List<DataDashboardDashboard>();

            _mockService.Setup(x => x.GetAllDashboards(null)).ReturnsAsync(dashboards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetAllAsync", (string?)null, true, _mockService.Object, CreateAdminContext());

            var okResult = result as Ok<IEnumerable<DashboardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenApplicationCodeProvided_ReturnsDashboardsForThatApplicationCode()
        {
            var dashboards = new List<DataDashboardDashboard>
            {
                new()
                {
                    Id = 1,
                    Name = "Environmental Dashboard",
                    ApplicationCode = "APP1",
                    Description = "Environmental metrics and trends",
                    IsPublic = true,
                    DisplayOrder = 1,
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllDashboards("APP1")).ReturnsAsync(dashboards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetAllAsync", "APP1", true, _mockService.Object, CreateAdminContext());

            var okResult = result as Ok<IEnumerable<DashboardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            var viewModel = okResult.Value!.First();
            Assert.AreEqual("Environmental Dashboard", viewModel.Name);
        }

        [TestMethod]
        public async Task GetAllAsync_WhenApplicationCodeProvidedButNoDashboardsExist_ReturnsOkWithEmptyList()
        {
            var dashboards = new List<DataDashboardDashboard>();

            _mockService.Setup(x => x.GetAllDashboards("NONEXISTENT")).ReturnsAsync(dashboards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetAllAsync", "NONEXISTENT", true, _mockService.Object, CreateAdminContext());

            var okResult = result as Ok<IEnumerable<DashboardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllAsync_WhenFilteredByApplicationCodeAndMultipleDashboardsExist_ReturnsOnlyFilteredDashboards()
        {
            var dashboards = new List<DataDashboardDashboard>
            {
                new()
                {
                    Id = 2,
                    Name = "Social Dashboard",
                    ApplicationCode = "APP2",
                    Description = "Social metrics and trends",
                    IsPublic = false,
                    DisplayOrder = 2,
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 3,
                    Name = "Governance Dashboard",
                    ApplicationCode = "APP2",
                    Description = "Governance metrics and trends",
                    IsPublic = true,
                    DisplayOrder = 3,
                    CreatedUtc = 3000,
                    CreatedBy = "admin",
                    ModifiedUtc = 3000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllDashboards("APP2")).ReturnsAsync(dashboards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetAllAsync", "APP2", true, _mockService.Object, CreateAdminContext());

            var okResult = result as Ok<IEnumerable<DashboardViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Social Dashboard", viewModels[0].Name);
            Assert.AreEqual("Governance Dashboard", viewModels[1].Name);
            Assert.IsTrue(viewModels.All(v => v.Id > 1));
        }

        #endregion

        #region GetDashboardByIdAsync Tests

        [TestMethod]
        public async Task GetByIdAsync_WhenDashboardExists_ReturnsOkWithDashboard()
        {
            var dashboard = new DataDashboardDashboard
            {
                Id = 1,
                Name = "Environmental Dashboard",
                Description = "Environmental metrics and trends",
                IsPublic = true,
                DisplayOrder = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetDashboardById(1)).ReturnsAsync(dashboard);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetByIdAsync", 1, false, _mockService.Object, CreateUserContext());

            var okResult = result as Ok<DashboardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Environmental Dashboard", okResult.Value.Name);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenDashboardDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetDashboardById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardDashboard?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetByIdAsync", 999, false, _mockService.Object, CreateUserContext());

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenDashboardIsPrivateAndCallerIsNotAdmin_ReturnsNotFound()
        {
            var dashboard = new DataDashboardDashboard
            {
                Id = 10,
                Name = "Private Dashboard",
                IsPublic = false,
                DisplayOrder = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin"
            };

            _mockService.Setup(x => x.GetDashboardById(10)).ReturnsAsync(dashboard);

            var result = await EndpointTestHelper.InvokeEndpointAsync(typeof(DashboardsEndpoints), "GetByIdAsync", 10, false, _mockService.Object, CreateUserContext());

            Assert.IsInstanceOfType<NotFound>(result);
        }

        #endregion

        #region CreateDashboardAsync Tests

        [TestMethod]
        public async Task CreateAsync_WhenDashboardIsValid_ReturnsCreatedWithDashboard()
        {
            var request = new DashboardViewModel
            {
                Id = 0,
                Name = "Governance Dashboard",
                Description = "Governance metrics and trends",
                ApplicationCode = "data-dashboard",
                IsPublic = true,
                DisplayOrder = 3,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdDashboard = new DataDashboardDashboard
            {
                Id = 1,
                Name = "Governance Dashboard",
                ApplicationCode = "data-dashboard",
                Description = "Governance metrics and trends",
                IsPublic = true,
                DisplayOrder = 3,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateDashboard(request)).ReturnsAsync(createdDashboard);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DashboardsEndpoints),
                "CreateAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<DashboardViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("Governance Dashboard", createdResult.Value.Name);
            Assert.AreEqual("data-dashboard", createdResult.Value.ApplicationCode);
        }

        #endregion

        #region UpdateDashboardAsync Tests

        [TestMethod]
        public async Task UpdateAsync_WhenDashboardExists_ReturnsOkWithUpdatedDashboard()
        {
            var request = new DashboardViewModel
            {
                Id = 1,
                Name = "Updated Environmental Dashboard",
                Description = "Updated description",
                ApplicationCode = "data-dashboard",
                IsPublic = false,
                DisplayOrder = 1,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedDashboard = new DataDashboardDashboard
            {
                Id = 1,
                Name = "Updated Environmental Dashboard",
                Description = "Updated description",
                IsPublic = false,
                DisplayOrder = 1,
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateDashboard(It.Is<DashboardViewModel>(d => d.Id == 1)))
                .ReturnsAsync(updatedDashboard);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DashboardsEndpoints),
                "UpdateAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<DashboardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Environmental Dashboard", okResult.Value.Name);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenDashboardDoesNotExist_ReturnsNotFound()
        {
            var request = new DashboardViewModel
            {
                Id = 999,
                Name = "Nonexistent",
                Description = "",
                IsPublic = true,
                ApplicationCode = "data-dashboard",
                DisplayOrder = 1,
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateDashboard(It.IsAny<DashboardViewModel>()))
                .ReturnsAsync((DataDashboardDashboard?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DashboardsEndpoints),
                "UpdateAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region DeleteDashboardAsync Tests

        [TestMethod]
        public async Task DeleteAsync_WhenDashboardExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteDashboard(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DashboardsEndpoints),
                "DeleteAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteAsync_WhenDashboardDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteDashboard(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(DashboardsEndpoints),
                "DeleteAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion
    }
}
