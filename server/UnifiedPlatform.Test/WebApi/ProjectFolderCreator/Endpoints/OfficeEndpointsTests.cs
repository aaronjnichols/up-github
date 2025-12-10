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
    public class OfficeEndpointsTests
    {
        private Mock<IOfficeService> _mockOfficeService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockOfficeService = new Mock<IOfficeService>();
        }

        [TestMethod]
        public async Task GetAllOfficesAsync_ReturnsOkWithData()
        {
            var offices = new List<ProjectFolderCreatorOffice>
            {
                new()
                {
                    Id = 1,
                    Name = "Dallas",
                    CreatedBy = "tester",
                    ModifiedBy = "tester",
                    CreatedUtc = 1,
                    ModifiedUtc = 1,
                    IsEnabled = true,
                    IsDeleted = false
                }
            };

            _mockOfficeService.Setup(x => x.GetAllAsync()).ReturnsAsync(offices);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "GetAllOfficesAsync",
                _mockOfficeService.Object);

            var okResult = result as Ok<IEnumerable<OfficeViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetOfficeByIdAsync_WhenMissing_ReturnsNotFound()
        {
            _mockOfficeService.Setup(x => x.GetByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((ProjectFolderCreatorOffice?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "GetOfficeByIdAsync",
                55,
                _mockOfficeService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task GetOfficeByIdAsync_WhenFound_ReturnsDetail()
        {
            var office = BuildOfficeWithServer();
            _mockOfficeService.Setup(x => x.GetByIdAsync(office.Id)).ReturnsAsync(office);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "GetOfficeByIdAsync",
                office.Id,
                _mockOfficeService.Object);

            var okResult = result as Ok<OfficeDetailViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(office.Name, okResult.Value!.Name);
            Assert.HasCount(1, okResult.Value.Servers);
        }

        [TestMethod]
        public async Task CreateOfficeAsync_ReturnsCreated()
        {
            var request = new CreateOfficeRequest { Name = "Houston" };
            var created = new ProjectFolderCreatorOffice
            {
                Id = 9,
                Name = request.Name,
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsEnabled = true,
                IsDeleted = false
            };

            _mockOfficeService.Setup(x => x.CreateAsync(It.IsAny<ProjectFolderCreatorOffice>())).ReturnsAsync(created);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "CreateOfficeAsync",
                request,
                _mockOfficeService.Object);

            var createdResult = result as Created<OfficeViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual($"/projectfoldercreator/offices/{created.Id}", createdResult.Location);
            Assert.AreEqual(created.Id, createdResult.Value!.Id);
        }

        [TestMethod]
        public async Task UpdateOfficeAsync_WhenMissing_ReturnsNotFound()
        {
            _mockOfficeService.Setup(x => x.UpdateAsync(It.IsAny<int>(), It.IsAny<ProjectFolderCreatorOffice>()))
                .ReturnsAsync((ProjectFolderCreatorOffice?)null);

            var request = new UpdateOfficeRequest { Name = "Austin" };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "UpdateOfficeAsync",
                3,
                request,
                _mockOfficeService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task UpdateOfficeAsync_WhenUpdated_ReturnsOk()
        {
            var office = BuildOffice();
            _mockOfficeService.Setup(x => x.UpdateAsync(office.Id, It.IsAny<ProjectFolderCreatorOffice>()))
                .ReturnsAsync(office);

            var request = new UpdateOfficeRequest { Name = office.Name };

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "UpdateOfficeAsync",
                office.Id,
                request,
                _mockOfficeService.Object);

            var okResult = result as Ok<OfficeViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(office.Name, okResult.Value!.Name);
        }

        [TestMethod]
        public async Task DeleteOfficeAsync_WhenDeleted_ReturnsNoContent()
        {
            _mockOfficeService.Setup(x => x.DeleteAsync(It.IsAny<int>())).ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "DeleteOfficeAsync",
                8,
                _mockOfficeService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteOfficeAsync_WhenMissing_ReturnsNotFound()
        {
            _mockOfficeService.Setup(x => x.DeleteAsync(It.IsAny<int>())).ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(OfficeEndpoints),
                "DeleteOfficeAsync",
                8,
                _mockOfficeService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status404NotFound, statusResult.StatusCode);
        }

        private static ProjectFolderCreatorOffice BuildOffice()
        {
            return new ProjectFolderCreatorOffice
            {
                Id = 4,
                Name = "Seattle",
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false,
                IsEnabled = true
            };
        }

        private static ProjectFolderCreatorOffice BuildOfficeWithServer()
        {
            var office = BuildOffice();
            var server = new ProjectFolderCreatorServer
            {
                Id = 10,
                Name = "ServerA",
                Alias = "SrvA",
                BaseDirectory = "C:/Data",
                OfficeId = office.Id,
                Office = office,
                CreatedBy = "tester",
                ModifiedBy = "tester",
                CreatedUtc = 1,
                ModifiedUtc = 1,
                IsDeleted = false
            };

            office.ProjectFolderCreatorServers.Add(server);
            return office;
        }
    }
}
