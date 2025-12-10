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
    public class FolderEndpointsTests
    {
        private Mock<IFolderService> _mockFolderService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockFolderService = new Mock<IFolderService>();
        }

        [TestMethod]
        public async Task GetFolderByIdAsync_WhenFolderMissing_ReturnsNotFound()
        {
            _mockFolderService.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((ProjectFolderCreatorFolder?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FolderEndpoints),
                "GetFolderByIdAsync",
                10,
                _mockFolderService.Object);

            var notFound = result as IStatusCodeHttpResult;
            Assert.IsNotNull(notFound);
            Assert.AreEqual(StatusCodes.Status404NotFound, notFound.StatusCode);
        }

        [TestMethod]
        public async Task GetFolderByIdAsync_WhenFolderExists_ReturnsOk()
        {
            var folder = new ProjectFolderCreatorFolder
            {
                Id = 7,
                Name = "Design",
                StandardId = 2,
                ParentFolderId = null
            };

            _mockFolderService.Setup(x => x.GetByIdAsync(folder.Id))
                .ReturnsAsync(folder);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FolderEndpoints),
                "GetFolderByIdAsync",
                folder.Id,
                _mockFolderService.Object);

            var okResult = result as Ok<FolderViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(folder.Id, okResult.Value!.Id);
            Assert.AreEqual(folder.Name, okResult.Value.Name);
        }

        [TestMethod]
        public async Task CreateFolderAsync_WhenRequestValid_ReturnsCreated()
        {
            var request = new CreateFolderRequest
            {
                Name = "Docs",
                StandardId = 3,
                ParentFolderId = 1
            };

            var createdFolder = new ProjectFolderCreatorFolder
            {
                Id = 12,
                Name = request.Name,
                StandardId = request.StandardId,
                ParentFolderId = request.ParentFolderId
            };

            _mockFolderService.Setup(x => x.CreateAsync(It.IsAny<ProjectFolderCreatorFolder>()))
                .ReturnsAsync(createdFolder);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FolderEndpoints),
                "CreateFolderAsync",
                request,
                _mockFolderService.Object);

            var createdResult = result as Created<FolderViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual($"/projectfoldercreator/folders/{createdFolder.Id}", createdResult.Location);
            Assert.AreEqual(createdFolder.Id, createdResult.Value!.Id);
        }

        [TestMethod]
        public async Task UpdateFolderAsync_WhenFolderMissing_ReturnsNotFound()
        {
            _mockFolderService.Setup(x => x.UpdateAsync(It.IsAny<int>(), It.IsAny<ProjectFolderCreatorFolder>()))
                .ReturnsAsync((ProjectFolderCreatorFolder?)null);

            var request = new UpdateFolderRequest { Name = "Docs", ParentFolderId = null };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FolderEndpoints),
                "UpdateFolderAsync",
                5,
                request,
                _mockFolderService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task UpdateFolderAsync_WhenFolderUpdated_ReturnsOk()
        {
            var updatedFolder = new ProjectFolderCreatorFolder
            {
                Id = 5,
                Name = "Updated",
                StandardId = 1,
                ParentFolderId = 2
            };

            _mockFolderService.Setup(x => x.UpdateAsync(updatedFolder.Id, It.IsAny<ProjectFolderCreatorFolder>()))
                .ReturnsAsync(updatedFolder);

            var request = new UpdateFolderRequest { Name = updatedFolder.Name, ParentFolderId = updatedFolder.ParentFolderId };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FolderEndpoints),
                "UpdateFolderAsync",
                updatedFolder.Id,
                request,
                _mockFolderService.Object);

            var okResult = result as Ok<FolderViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(updatedFolder.Name, okResult.Value!.Name);
        }

        [TestMethod]
        public async Task DeleteFolderAsync_WhenDeletionSucceeds_ReturnsNoContent()
        {
            _mockFolderService.Setup(x => x.DeleteAsync(It.IsAny<int>()))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FolderEndpoints),
                "DeleteFolderAsync",
                3,
                _mockFolderService.Object);

            var noContent = result as IStatusCodeHttpResult;
            Assert.IsNotNull(noContent);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContent.StatusCode);
        }

        [TestMethod]
        public async Task DeleteFolderAsync_WhenFolderMissing_ReturnsNotFound()
        {
            _mockFolderService.Setup(x => x.DeleteAsync(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FolderEndpoints),
                "DeleteFolderAsync",
                3,
                _mockFolderService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }
    }
}
