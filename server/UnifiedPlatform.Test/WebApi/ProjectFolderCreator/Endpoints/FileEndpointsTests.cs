using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;
using Moq;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;
using AzureFileService = UnifiedPlatform.Common.Services.IFileService;
using ProjectFolderCreatorFileService = UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services.IFileService;

namespace UnifiedPlatform.Test.WebApi.ProjectFolderCreator.Endpoints
{
    [TestClass]
    public class FileEndpointsTests
    {
        private Mock<IConfigurationService> _mockConfigurationService = null!;
        private Mock<AzureFileService> _mockAzureFileService = null!;
        private Mock<ProjectFolderCreatorFileService> _mockFileService = null!;
        private const string ContainerName = "unit-test-container";

        [TestInitialize]
        public void Setup()
        {
            _mockAzureFileService = new Mock<AzureFileService>();
            _mockConfigurationService = new Mock<IConfigurationService>();
            _mockConfigurationService.Setup(x => x.ProjectFolderCreatorConfig)
                .Returns(new ProjectFolderCreatorConfig
                {
                    ContainerName = ContainerName
                });
            _mockFileService = new Mock<ProjectFolderCreatorFileService>();
        }

        [TestMethod]
        public async Task CreateFileAsync_WhenRequestPayloadMissing_ReturnsBadRequest()
        {
            var httpRequest = CreateHttpRequest(null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FileEndpoints),
                "CreateFileAsync",
                httpRequest,
                _mockConfigurationService.Object,
                _mockAzureFileService.Object,
                _mockFileService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status400BadRequest, statusResult.StatusCode);
            _mockAzureFileService.Verify(x => x.UploadAttachment(It.IsAny<string>(), It.IsAny<FileContent>(), It.IsAny<string?>()), Times.Never);
            _mockFileService.Verify(x => x.CreateAsync(It.IsAny<ProjectFolderCreatorFile>()), Times.Never);
        }

        [TestMethod]
        public async Task CreateFileAsync_WhenRequestCannotBeDeserialized_ReturnsBadRequest()
        {
            var httpRequest = CreateHttpRequest("null", CreateFormFile());

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FileEndpoints),
                "CreateFileAsync",
                httpRequest,
                _mockConfigurationService.Object,
                _mockAzureFileService.Object,
                _mockFileService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status400BadRequest, statusResult.StatusCode);
            _mockAzureFileService.Verify(x => x.UploadAttachment(It.IsAny<string>(), It.IsAny<FileContent>(), It.IsAny<string?>()), Times.Never);
        }

        [TestMethod]
        public async Task CreateFileAsync_WhenValidRequest_ReturnsOkWithViewModel()
        {
            var requestPayload = JsonSerializer.Serialize(new CreateFileRequest
            {
                Name = "Spec",
                StandardId = 5,
                FolderId = 10
            });

            var file = CreateFormFile("spec.pdf");
            var httpRequest = CreateHttpRequest(requestPayload, file);

            var attachment = new FileAttachmentViewModel
            {
                Id = 44,
                UniqueId = Guid.NewGuid(),
                FileName = file.FileName,
                ContentType = file.ContentType ?? "application/octet-stream",
                AzureUri = "https://example.com/spec.pdf"
            };
            _mockAzureFileService
                .Setup(x => x.UploadAttachment(ContainerName, It.IsAny<FileContent>(), It.IsAny<string?>()))
                .ReturnsAsync(attachment);

            var createdEntity = new ProjectFolderCreatorFile
            {
                Id = 99,
                Name = file.FileName,
                StandardId = 5,
                FolderId = 10,
                FileAttachmentId = attachment.Id
            };

            _mockFileService
                .Setup(x => x.CreateAsync(It.IsAny<ProjectFolderCreatorFile>()))
                .ReturnsAsync(createdEntity);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(FileEndpoints),
                "CreateFileAsync",
                httpRequest,
                _mockConfigurationService.Object,
                _mockAzureFileService.Object,
                _mockFileService.Object);

            var statusResult = result as IStatusCodeHttpResult;
            Assert.IsNotNull(statusResult);
            Assert.AreEqual(StatusCodes.Status200OK, statusResult.StatusCode);

            var valueResult = result as IValueHttpResult;
            Assert.IsNotNull(valueResult);
            var viewModel = valueResult.Value as FileViewModel;
            Assert.IsNotNull(viewModel);
            Assert.AreEqual(createdEntity.Id, viewModel!.Id);
            Assert.AreEqual(createdEntity.StandardId, viewModel.StandardId);
            Assert.AreEqual(createdEntity.FolderId, viewModel.FolderId);

            _mockAzureFileService.Verify(x => x.UploadAttachment(ContainerName, It.IsAny<FileContent>(), It.IsAny<string?>()), Times.Once);
            _mockFileService.Verify(x => x.CreateAsync(It.Is<ProjectFolderCreatorFile>(f => f.StandardId == 5 && f.FileAttachmentId == attachment.Id)), Times.Once);
        }

        private static HttpRequest CreateHttpRequest(string? payload, IFormFile? file = null)
        {
            var context = new DefaultHttpContext();
            var formValues = new Dictionary<string, StringValues>();
            if (payload != null)
            {
                formValues["request"] = new StringValues(payload);
            }

            var files = new FormFileCollection();
            if (file != null)
            {
                files.Add(file);
            }

            var form = new FormCollection(formValues, files);
            context.Features.Set<IFormFeature>(new FormFeature(form));
            return context.Request;
        }

        private static IFormFile CreateFormFile(string fileName = "sample.txt", string content = "payload", string contentType = "text/plain")
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);
            return new FormFile(stream, 0, bytes.Length, "file", fileName)
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType
            };
        }
    }
}
