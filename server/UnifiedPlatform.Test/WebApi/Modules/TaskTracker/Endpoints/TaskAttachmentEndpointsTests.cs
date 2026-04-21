using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Endpoints;

[TestClass]
public class TaskAttachmentEndpointsTests
{
    private Mock<ITaskService> _taskService = null!;

    [TestInitialize]
    public void Setup()
    {
        _taskService = new Mock<ITaskService>();
    }

    [TestMethod]
    public async Task GetTaskAttachmentsAsync_WhenTaskExists_ReturnsOk()
    {
        _taskService.Setup(x => x.GetTaskAttachmentsAsync(7)).ReturnsAsync(
        [
            new FileAttachmentViewModel
            {
                Id = 2,
                FileName = "scope.pdf",
                ContentType = "application/pdf",
                UniqueId = Guid.NewGuid()
            }
        ]);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(TaskEndpoints),
            "GetTaskAttachmentsAsync",
            7,
            _taskService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
    }

    [TestMethod]
    public async Task UploadTaskAttachmentAsync_WhenFileMissing_ReturnsBadRequest()
    {
        var request = new DefaultHttpContext().Request;
        request.ContentType = "multipart/form-data";
        request.HttpContext.Features.Set<IFormFeature>(
            new FormFeature(new FormCollection(new Dictionary<string, StringValues>(), new FormFileCollection())));

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(TaskEndpoints),
            "UploadTaskAttachmentAsync",
            7,
            request,
            _taskService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task UploadTaskAttachmentAsync_WhenTaskMissing_ReturnsNotFound()
    {
        _taskService.Setup(x => x.AddTaskAttachmentAsync(7, It.IsAny<UnifiedPlatform.Common.Models.FileContent>()))
            .ThrowsAsync(new KeyNotFoundException());

        var request = CreateUploadRequest("scope.pdf", "application/pdf", [1, 2, 3]);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(TaskEndpoints),
            "UploadTaskAttachmentAsync",
            7,
            request,
            _taskService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
    }

    [TestMethod]
    public async Task DeleteTaskAttachmentAsync_WhenAttachmentRemoved_ReturnsOk()
    {
        _taskService.Setup(x => x.RemoveTaskAttachmentAsync(7, 11)).ReturnsAsync([]);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(TaskEndpoints),
            "DeleteTaskAttachmentAsync",
            7,
            11,
            _taskService.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
    }

    private static HttpRequest CreateUploadRequest(string fileName, string contentType, byte[] bytes)
    {
        var context = new DefaultHttpContext();
        var fileStream = new MemoryStream(bytes);
        var formFile = new FormFile(fileStream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
        var files = new FormFileCollection { formFile };
        context.Request.ContentType = "multipart/form-data; boundary=----codex";
        context.Features.Set<IFormFeature>(
            new FormFeature(new FormCollection(new Dictionary<string, StringValues>(), files)));
        return context.Request;
    }
}
