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
    public class SectionsEndpointsTests
    {
        private Mock<ISectionsService> _mockSectionsService = null!;
        private Mock<IDashboardsService> _mockDashboardsService = null!;
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";

        [TestInitialize]
        public void Setup()
        {
            _mockSectionsService = new Mock<ISectionsService>();
            _mockDashboardsService = new Mock<IDashboardsService>();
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

        [TestMethod]
        public async Task GetAllAsync_WhenCallerIsAdminAndIncludeInactiveIsFalse_ReturnsActiveSectionsFromPublicAndPrivateDashboards()
        {
            _mockSectionsService.Setup(x => x.GetAllSections()).ReturnsAsync(new List<DataDashboardSection>
            {
                new() { Id = 1, DashboardId = 1, IsActive = true, DisplayOrder = 0, CreatedUtc = 0, CreatedBy = "admin", ModifiedUtc = 0, ModifiedBy = "admin" },
                new() { Id = 2, DashboardId = 2, IsActive = true, DisplayOrder = 1, CreatedUtc = 0, CreatedBy = "admin", ModifiedUtc = 0, ModifiedBy = "admin" },
                new() { Id = 3, DashboardId = 2, IsActive = false, DisplayOrder = 2, CreatedUtc = 0, CreatedBy = "admin", ModifiedUtc = 0, ModifiedBy = "admin" }
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "GetAllAsync",
                false,
                _mockSectionsService.Object,
                _mockDashboardsService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<SectionViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, okResult.Value!.Select(x => x.Id).ToArray());
            _mockDashboardsService.Verify(x => x.GetAllDashboards(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task GetByIdAsync_WhenCallerIsAdminAndIncludeInactiveIsFalse_ReturnsPrivateDashboardSection()
        {
            _mockSectionsService.Setup(x => x.GetSectionById(10)).ReturnsAsync(new DataDashboardSection
            {
                Id = 10,
                DashboardId = 99,
                IsActive = true,
                ConstrainDateOptionsToDashboardRange = true,
                Dashboard = new DataDashboardDashboard { Id = 99, IsPublic = false },
                DisplayOrder = 0,
                CreatedUtc = 0,
                CreatedBy = "admin",
                ModifiedUtc = 0,
                ModifiedBy = "admin"
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "GetByIdAsync",
                10,
                false,
                _mockSectionsService.Object,
                CreateAdminContext());

            var okResult = result as Ok<SectionViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(10, okResult.Value!.Id);
            Assert.IsTrue(okResult.Value!.ConstrainDateOptionsToDashboardRange);
        }

        [TestMethod]
        public async Task CreateAsync_WhenSectionConstrainsDateOptions_ReturnsCreatedViewModelWithFlag()
        {
            var request = new SectionViewModel
            {
                DashboardId = 7,
                Title = "Section",
                DisplayOrder = 0,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ConstrainDateOptionsToDashboardRange = true,
                ShowBorder = true,
                IsActive = true
            };

            _mockSectionsService.Setup(x => x.CreateSection(It.IsAny<SectionViewModel>())).ReturnsAsync(new DataDashboardSection
            {
                Id = 22,
                DashboardId = 7,
                Title = "Section",
                DisplayOrder = 0,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ConstrainDateOptionsToDashboardRange = true,
                ShowBorder = true,
                IsActive = true,
                CreatedUtc = 0,
                CreatedBy = "admin",
                ModifiedUtc = 0,
                ModifiedBy = "admin"
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "CreateAsync",
                request,
                _mockSectionsService.Object);

            var createdResult = result as Created<SectionViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.IsTrue(createdResult.Value!.ConstrainDateOptionsToDashboardRange);
        }

        [TestMethod]
        public async Task UpdateAsync_WhenSectionConstrainsDateOptions_ReturnsUpdatedViewModelWithFlag()
        {
            var request = new SectionViewModel
            {
                DashboardId = 7,
                Title = "Section",
                DisplayOrder = 0,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ConstrainDateOptionsToDashboardRange = true,
                ShowBorder = true,
                IsActive = true
            };

            _mockSectionsService.Setup(x => x.UpdateSection(It.IsAny<SectionViewModel>())).ReturnsAsync(new DataDashboardSection
            {
                Id = 22,
                DashboardId = 7,
                Title = "Section",
                DisplayOrder = 0,
                ColumnCount = 2,
                ColumnSpan = 1,
                ColumnOffset = 0,
                IsCollapsible = false,
                IsCollapsedByDefault = false,
                ConstrainDateOptionsToDashboardRange = true,
                ShowBorder = true,
                IsActive = true,
                CreatedUtc = 0,
                CreatedBy = "admin",
                ModifiedUtc = 0,
                ModifiedBy = "admin"
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "UpdateAsync",
                22,
                request,
                _mockSectionsService.Object);

            var okResult = result as Ok<SectionViewModel>;
            Assert.IsNotNull(okResult);
            Assert.IsTrue(okResult.Value!.ConstrainDateOptionsToDashboardRange);
        }

        [TestMethod]
        public async Task GetSectionsByDashboardAsync_WhenCallerIsNotAdminAndDashboardIsPublic_ReturnsOnlyActiveSections()
        {
            _mockDashboardsService.Setup(x => x.GetDashboardById(1)).ReturnsAsync(new DataDashboardDashboard
            {
                Id = 1,
                IsPublic = true
            });
            _mockSectionsService.Setup(x => x.GetSectionsByDashboard(1)).ReturnsAsync(new List<DataDashboardSection>
            {
                new() { Id = 1, DashboardId = 1, IsActive = true, DisplayOrder = 0, CreatedUtc = 0, CreatedBy = "user", ModifiedUtc = 0, ModifiedBy = "user" },
                new() { Id = 2, DashboardId = 1, IsActive = false, DisplayOrder = 1, CreatedUtc = 0, CreatedBy = "user", ModifiedUtc = 0, ModifiedBy = "user" }
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "GetSectionsByDashboardAsync",
                1,
                false,
                _mockSectionsService.Object,
                _mockDashboardsService.Object,
                CreateUserContext());

            var okResult = result as Ok<IEnumerable<SectionViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            Assert.AreEqual(1, okResult.Value!.First().Id);
        }

        [TestMethod]
        public async Task GetSectionsByDashboardAsync_WhenCallerIsNotAdminAndDashboardIsPrivate_ReturnsEmptyList()
        {
            _mockDashboardsService.Setup(x => x.GetDashboardById(2)).ReturnsAsync(new DataDashboardDashboard
            {
                Id = 2,
                IsPublic = false
            });
            _mockSectionsService.Setup(x => x.GetSectionsByDashboard(2)).ReturnsAsync(new List<DataDashboardSection>
            {
                new() { Id = 10, DashboardId = 2, IsActive = true, DisplayOrder = 0, CreatedUtc = 0, CreatedBy = "user", ModifiedUtc = 0, ModifiedBy = "user" }
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "GetSectionsByDashboardAsync",
                2,
                false,
                _mockSectionsService.Object,
                _mockDashboardsService.Object,
                CreateUserContext());

            var okResult = result as IValueHttpResult;
            Assert.IsNotNull(okResult);
            var sections = okResult.Value as IEnumerable<SectionViewModel>;
            Assert.IsNotNull(sections);
            Assert.AreEqual(0, sections.Count());
            _mockSectionsService.Verify(x => x.GetSectionsByDashboard(It.IsAny<int>()), Times.Never);
        }

        [TestMethod]
        public async Task GetSectionsByDashboardAsync_WhenCallerIsAdmin_ReturnsAllSections()
        {
            _mockSectionsService.Setup(x => x.GetSectionsByDashboard(3)).ReturnsAsync(new List<DataDashboardSection>
            {
                new() { Id = 100, DashboardId = 3, IsActive = true, DisplayOrder = 0, CreatedUtc = 0, CreatedBy = "admin", ModifiedUtc = 0, ModifiedBy = "admin" },
                new() { Id = 101, DashboardId = 3, IsActive = false, DisplayOrder = 1, CreatedUtc = 0, CreatedBy = "admin", ModifiedUtc = 0, ModifiedBy = "admin" }
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "GetSectionsByDashboardAsync",
                3,
                true,
                _mockSectionsService.Object,
                _mockDashboardsService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<SectionViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetSectionsByDashboardAsync_WhenAdminRequestsActiveOnlyForPrivateDashboard_ReturnsActiveSections()
        {
            _mockSectionsService.Setup(x => x.GetSectionsByDashboard(4)).ReturnsAsync(new List<DataDashboardSection>
            {
                new() { Id = 200, DashboardId = 4, IsActive = true, DisplayOrder = 0, CreatedUtc = 0, CreatedBy = "admin", ModifiedUtc = 0, ModifiedBy = "admin" },
                new() { Id = 201, DashboardId = 4, IsActive = false, DisplayOrder = 1, CreatedUtc = 0, CreatedBy = "admin", ModifiedUtc = 0, ModifiedBy = "admin" }
            });

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(SectionsEndpoints),
                "GetSectionsByDashboardAsync",
                4,
                false,
                _mockSectionsService.Object,
                _mockDashboardsService.Object,
                CreateAdminContext());

            var okResult = result as Ok<IEnumerable<SectionViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            Assert.AreEqual(200, okResult.Value!.First().Id);
            _mockDashboardsService.Verify(x => x.GetDashboardById(It.IsAny<int>()), Times.Never);
        }
    }
}
