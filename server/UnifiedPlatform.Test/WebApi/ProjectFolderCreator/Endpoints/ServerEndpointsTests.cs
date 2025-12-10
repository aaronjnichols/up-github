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
    public class ServerEndpointsTests
    {
        private Mock<IServerService> _mockServerService = null!;
        private Mock<IOfficeService> _mockOfficeService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockServerService = new Mock<IServerService>();
            _mockOfficeService = new Mock<IOfficeService>();
        }

        [TestMethod]
        public async Task GetAllServersAsync_ReturnsOk()
        {
            var servers = new List<ProjectFolderCreatorServer> { BuildServer() };
            _mockServerService.Setup(x => x.GetAllAsync()).ReturnsAsync(servers);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "GetAllServersAsync",
                _mockServerService.Object);

            var okResult = result as Ok<IEnumerable<ServerViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(servers.Count, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetServerByIdAsync_WhenMissing_ReturnsNotFound()
        {
            _mockServerService.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((ProjectFolderCreatorServer?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "GetServerByIdAsync",
                11,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task GetServerByIdAsync_WhenFound_ReturnsDetail()
        {
            var server = BuildServer();
            _mockServerService.Setup(x => x.GetByIdAsync(server.Id)).ReturnsAsync(server);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "GetServerByIdAsync",
                server.Id,
                _mockServerService.Object);

            var okResult = result as Ok<ServerDetailViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(server.Name, okResult.Value!.Name);
            Assert.HasCount(server.Standards.Count, okResult.Value.Standards);
        }

        [TestMethod]
        public async Task GetServersByOfficeIdAsync_ReturnsOk()
        {
            var servers = new List<ProjectFolderCreatorServer> { BuildServer() };
            _mockServerService.Setup(x => x.GetByOfficeIdAsync(servers.First().OfficeId))
                .ReturnsAsync(servers);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "GetServersByOfficeIdAsync",
                servers.First().OfficeId,
                _mockServerService.Object);

            var okResult = result as Ok<IEnumerable<ServerViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(servers.Count, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task CreateServerAsync_ReturnsCreated()
        {
            var request = new CreateServerRequest
            {
                Name = "Srv",
                Alias = "Alias",
                BaseDirectory = "C:/Work",
                OfficeId = 3
            };

            var createdServer = BuildServer(id: 20, officeId: request.OfficeId);
            _mockServerService.Setup(x => x.CreateAsync(It.IsAny<ProjectFolderCreatorServer>()))
                .ReturnsAsync(createdServer);

            var office = BuildOffice(request.OfficeId, "North");
            _mockOfficeService.Setup(x => x.GetByIdAsync(request.OfficeId))
                .ReturnsAsync(office);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "CreateServerAsync",
                request,
                _mockOfficeService.Object,
                _mockServerService.Object);

            var createdResult = result as Created<ServerViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual($"/projectfoldercreator/servers/{createdServer.Id}", createdResult.Location);
            Assert.AreEqual(createdServer.Id, createdResult.Value!.Id);
        }

        [TestMethod]
        public async Task UpdateServerAsync_WhenMissing_ReturnsNotFound()
        {
            _mockServerService.Setup(x => x.UpdateAsync(It.IsAny<int>(), It.IsAny<ProjectFolderCreatorServer>()))
                .ReturnsAsync((ProjectFolderCreatorServer?)null);

            var request = new UpdateServerRequest
            {
                Name = "Srv",
                Alias = "Alias",
                BaseDirectory = "C:/Work",
                OfficeId = 1
            };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "UpdateServerAsync",
                9,
                request,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task UpdateServerAsync_WhenUpdated_ReturnsOk()
        {
            var server = BuildServer();
            _mockServerService.Setup(x => x.UpdateAsync(server.Id, It.IsAny<ProjectFolderCreatorServer>()))
                .ReturnsAsync(server);

            var request = new UpdateServerRequest
            {
                Name = server.Name,
                Alias = server.Alias,
                BaseDirectory = server.BaseDirectory,
                OfficeId = server.OfficeId
            };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "UpdateServerAsync",
                server.Id,
                request,
                _mockServerService.Object);

            var okResult = result as Ok<ServerViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(server.Id, okResult.Value!.Id);
        }

        [TestMethod]
        public async Task DeleteServerAsync_WhenDeleted_ReturnsNoContent()
        {
            _mockServerService.Setup(x => x.DeleteAsync(It.IsAny<int>()))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "DeleteServerAsync",
                14,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status204NoContent, status.StatusCode);
        }

        [TestMethod]
        public async Task DeleteServerAsync_WhenMissing_ReturnsNotFound()
        {
            _mockServerService.Setup(x => x.DeleteAsync(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "DeleteServerAsync",
                14,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task AddStandardToServerAsync_WhenSuccess_ReturnsOk()
        {
            _mockServerService.Setup(x => x.AddStandardToServerAsync(1, 2)).ReturnsAsync(true);

            var request = new ServerStandardRequest { StandardId = 2 };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "AddStandardToServerAsync",
                1,
                request,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
        }

        [TestMethod]
        public async Task AddStandardToServerAsync_WhenFails_ReturnsNotFound()
        {
            _mockServerService.Setup(x => x.AddStandardToServerAsync(1, 2)).ReturnsAsync(false);

            var request = new ServerStandardRequest { StandardId = 2 };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "AddStandardToServerAsync",
                1,
                request,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        [TestMethod]
        public async Task RemoveStandardFromServerAsync_WhenSuccess_ReturnsNoContent()
        {
            _mockServerService.Setup(x => x.RemoveStandardFromServerAsync(1, 2)).ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "RemoveStandardFromServerAsync",
                1,
                2,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status204NoContent, status.StatusCode);
        }

        [TestMethod]
        public async Task RemoveStandardFromServerAsync_WhenMissing_ReturnsNotFound()
        {
            _mockServerService.Setup(x => x.RemoveStandardFromServerAsync(1, 2)).ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ServerEndpoints),
                "RemoveStandardFromServerAsync",
                1,
                2,
                _mockServerService.Object);

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull(status);
            Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
        }

        private static ProjectFolderCreatorServer BuildServer(int id = 6, int officeId = 3)
        {
            var office = BuildOffice(officeId, "Main");
            var server = new ProjectFolderCreatorServer
            {
                Id = id,
                Name = $"Server{id}",
                Alias = $"SRV{id}",
                BaseDirectory = "C:/Projects",
                OfficeId = officeId,
                Office = office,
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false
            };

            server.Standards.Add(new ProjectFolderCreatorStandard
            {
                Id = 1,
                Name = "Std",
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false,
                IsEnabled = true
            });

            return server;
        }

        private static ProjectFolderCreatorOffice BuildOffice(int id, string name)
        {
            return new ProjectFolderCreatorOffice
            {
                Id = id,
                Name = name,
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false,
                IsEnabled = true
            };
        }
    }
}
