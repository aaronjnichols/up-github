using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.Test.WebApi.ProjectFolderCreator.Endpoints
{
    [TestClass]
    public class StandardEndpointsTests
    {
        private Mock<IStandardService> _mockStandardService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockStandardService = new Mock<IStandardService>();
        }

        [TestMethod]
        public async Task GetAllStandardsAsync_ReturnsOk()
        {
            var standards = new List<ProjectFolderCreatorStandard> { BuildStandard() };
            _mockStandardService.Setup(x => x.GetAllAsync()).ReturnsAsync(standards);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "GetAllStandardsAsync",
                _mockStandardService.Object);

            var okResult = result as Ok<IEnumerable<StandardDetailViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(standards.Count, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetStandardByIdAsync_WhenMissing_ReturnsNotFound()
        {
            _mockStandardService.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((ProjectFolderCreatorStandard?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "GetStandardByIdAsync",
                2,
                _mockStandardService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task GetStandardByIdAsync_WhenFound_ReturnsDetail()
        {
            var standard = BuildStandard();
            _mockStandardService.Setup(x => x.GetByIdAsync(standard.Id)).ReturnsAsync(standard);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "GetStandardByIdAsync",
                standard.Id,
                _mockStandardService.Object);

            var okResult = result as Ok<StandardDetailViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(standard.Name, okResult.Value!.Name);
            Assert.HasCount(standard.ProjectFolderCreatorFolders.Count, okResult.Value.Folders);
        }

        [TestMethod]
        public async Task CreateStandardAsync_ReturnsCreated()
        {
            var request = new CreateStandardRequest { Name = "Standard" };
            var created = BuildStandard();
            _mockStandardService.Setup(x => x.CreateAsync(It.IsAny<ProjectFolderCreatorStandard>()))
                .ReturnsAsync(created);

            var httpContext = new DefaultHttpContext();

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "CreateStandardAsync",
                httpContext,
                request,
                _mockStandardService.Object);

            var createdResult = result as Created<StandardViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual($"/projectfoldercreator/standards/{created.Id}", createdResult.Location);
            Assert.AreEqual(created.Id, createdResult.Value!.Id);
        }

        [TestMethod]
        public async Task UpdateStandardAsync_WhenMissing_ReturnsNotFound()
        {
            _mockStandardService.Setup(x => x.UpdateAsync(It.IsAny<int>(), It.IsAny<ProjectFolderCreatorStandard>()))
                .ReturnsAsync((ProjectFolderCreatorStandard?)null);

            var request = new UpdateStandardRequest { Name = "Updated" };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "UpdateStandardAsync",
                4,
                request,
                _mockStandardService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task UpdateStandardAsync_WhenUpdated_ReturnsOk()
        {
            var standard = BuildStandard();
            _mockStandardService.Setup(x => x.UpdateAsync(standard.Id, It.IsAny<ProjectFolderCreatorStandard>()))
                .ReturnsAsync(standard);

            var request = new UpdateStandardRequest { Name = standard.Name };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "UpdateStandardAsync",
                standard.Id,
                request,
                _mockStandardService.Object);

            var okResult = result as Ok<StandardViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(standard.Id, okResult.Value!.Id);
        }

        [TestMethod]
        public async Task DeleteStandardAsync_WhenDeleted_ReturnsNoContent()
        {
            _mockStandardService.Setup(x => x.DeleteAsync(It.IsAny<int>())).ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "DeleteStandardAsync",
                8,
                _mockStandardService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status204NoContent, status.StatusCode);
        }

        [TestMethod]
        public async Task DeleteStandardAsync_WhenMissing_ReturnsNotFound()
        {
            _mockStandardService.Setup(x => x.DeleteAsync(It.IsAny<int>())).ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "DeleteStandardAsync",
                8,
                _mockStandardService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task ResetStandardAsync_WhenResetSuccess_ReturnsOk()
        {
            _mockStandardService.Setup(x => x.ResetAsync(1)).ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "ResetStandardAsync",
                1,
                _mockStandardService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
        }

        [TestMethod]
        public async Task ResetStandardAsync_WhenResetFails_ReturnsInternalServerError()
        {
            _mockStandardService.Setup(x => x.ResetAsync(1)).ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(StandardEndpoints),
                "ResetStandardAsync",
                1,
                _mockStandardService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status500InternalServerError, status.StatusCode);
        }

        private static ProjectFolderCreatorStandard BuildStandard()
        {
            var standard = new ProjectFolderCreatorStandard
            {
                Id = 3,
                Name = "Standard",
                IsEnabled = true,
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false
            };

            var folder = new ProjectFolderCreatorFolder
            {
                Id = 5,
                Name = "Docs",
                StandardId = standard.Id,
                ParentFolderId = null
            };

            var file = new ProjectFolderCreatorFile
            {
                Id = 2,
                Name = "file.txt",
                FolderId = folder.Id,
                StandardId = standard.Id,
                FileAttachmentId = 1
            };

            var office = new ProjectFolderCreatorOffice
            {
                Id = 1,
                Name = "HQ",
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false,
                IsEnabled = true
            };

            var server = new ProjectFolderCreatorServer
            {
                Id = 7,
                Name = "Server",
                Alias = "SRV",
                BaseDirectory = "C:/",
                OfficeId = office.Id,
                Office = office,
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false
            };

            standard.ProjectFolderCreatorFolders.Add(folder);
            standard.ProjectFolderCreatorFiles.Add(file);
            standard.Servers.Add(server);
            return standard;
        }
    }
}
