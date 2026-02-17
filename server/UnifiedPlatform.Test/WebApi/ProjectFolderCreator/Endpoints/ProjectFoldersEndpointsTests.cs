using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.Test.WebApi.ProjectFolderCreator.Endpoints
{
    [TestClass]
    public class ProjectFoldersEndpointsTests
    {
        private Mock<IProjectFolderCreatorService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IProjectFolderCreatorService>();
        }

        [TestMethod]
        public async Task GetProjectFoldersAsync_WhenServiceReturnsData_ReturnsOk()
        {
            var entries = new List<ProjectFolderQueueEntryViewModel>
            {
                new()
                {
                    Id = 1,
                    StandardId = 2,
                    OfficeName = "OfficeA",
                    ServerName = "ServerA",
                    BaseDirectory = "C:/Data",
                    ProjectNumber = "12345",
                    ProjectName = "Bridge",
                    ParentFolderName = "Parent",
                    ScriptPath = "C:/Scripts/script.ps1",
                    IsCompleted = true,
                    IsErrored = false,
                    CreatedUtc = 1,
                    CreatedBy = "user",
                    ModifiedUtc = 1,
                    ModifiedBy = "user"
                }
            };

            _mockService.Setup(x => x.GetRecentlyQueuedProjectFolders(0, 1000))
                .ReturnsAsync(entries);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "GetProjectFoldersAsync",
                _mockService.Object,
                0,
                1000);

            var okResult = result as Ok<List<ProjectFolderQueueEntryViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(entries.Count, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetProjectFoldersAsync_WhenServiceThrows_ReturnsInternalServerError()
        {
            _mockService.Setup(x => x.GetRecentlyQueuedProjectFolders(It.IsAny<int>(), It.IsAny<int>()))
                .ThrowsAsync(new InvalidOperationException("failure"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "GetProjectFoldersAsync",
                _mockService.Object,
                0,
                1000);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status500InternalServerError, status.StatusCode);
        }

        [TestMethod]
        public async Task GetProjectFolderLogAsync_WhenLogMissing_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetProjectFolderQueueEntryLog(It.IsAny<int>()))
                .ReturnsAsync(string.Empty);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "GetProjectFolderLogAsync",
                _mockService.Object,
                1);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task GetProjectFolderLogAsync_WhenLogFound_ReturnsOk()
        {
            var log = "log output";
            _mockService.Setup(x => x.GetProjectFolderQueueEntryLog(2)).ReturnsAsync(log);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "GetProjectFolderLogAsync",
                _mockService.Object,
                2);

            var okResult = result as Ok<string>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(log, okResult.Value);
        }

        [TestMethod]
        public async Task GetProjectFolderLogAsync_WhenServiceThrows_ReturnsInternalServerError()
        {
            _mockService.Setup(x => x.GetProjectFolderQueueEntryLog(It.IsAny<int>()))
                .ThrowsAsync(new InvalidOperationException("failure"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "GetProjectFolderLogAsync",
                _mockService.Object,
                5);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status500InternalServerError, status.StatusCode);
        }

        [TestMethod]
        public async Task CreateProjectFolderAsync_WhenQueueSucceeds_ReturnsOk()
        {
            var request = new CreateProjectFolderRequest
            {
                ServerId = 1,
                StandardId = 5,
                ProjectNumber = "123",
                ProjectName = "Tower"
            };

            _mockService.Setup(x => x.QueueCreateProjectFolder(request))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "CreateProjectFolderAsync",
                request,
                _mockService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
        }

        [TestMethod]
        public async Task CreateProjectFolderAsync_WhenQueueFails_ReturnsBadRequest()
        {
            var request = new CreateProjectFolderRequest
            {
                ServerId = 1,
                StandardId = 5,
                ProjectNumber = "123",
                ProjectName = "Tower"
            };

            _mockService.Setup(x => x.QueueCreateProjectFolder(request))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "CreateProjectFolderAsync",
                request,
                _mockService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
        }

        [TestMethod]
        public async Task CreateProjectFolderAsync_WhenServiceThrows_ReturnsInternalServerError()
        {
            var request = new CreateProjectFolderRequest
            {
                ServerId = 1,
                StandardId = 5,
                ProjectNumber = "123",
                ProjectName = "Tower"
            };

            _mockService.Setup(x => x.QueueCreateProjectFolder(request))
                .ThrowsAsync(new InvalidOperationException("failure"));

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ProjectFolders),
                "CreateProjectFolderAsync",
                request,
                _mockService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status500InternalServerError, status.StatusCode);
        }
    }
}
