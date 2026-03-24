using System.Text;
using Microsoft.AspNetCore.Http;
using Moq;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.TitleResearch;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Services;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.Test.WebApi.TitleResearch.Endpoints;

[TestClass]
public class TitleResearchRequestEndpointsTests
{
    [TestMethod]
    public async Task CreateAsync_WhenContentTypeIsNotMultipart_ReturnsBadRequest()
    {
        var request = new DefaultHttpContext().Request;
        var service = new Mock<ITitleResearchRequestsService>();

        var result = await TitleResearchRequestEndpoints.CreateAsync(request, service.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task CreateAsync_WhenRequestJsonIsMissing_ReturnsBadRequest()
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = "multipart/form-data; boundary=test";
        context.Request.Form = new FormCollection(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>(), new FormFileCollection());

        var service = new Mock<ITitleResearchRequestsService>();

        var result = await TitleResearchRequestEndpoints.CreateAsync(context.Request, service.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task CreateAsync_WhenMetadataIsInvalidJson_ReturnsBadRequest()
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = "multipart/form-data; boundary=test";
        context.Request.Form = new FormCollection(
            new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
            {
                ["request"] = "{invalid json"
            },
            new FormFileCollection());

        var service = new Mock<ITitleResearchRequestsService>();

        var result = await TitleResearchRequestEndpoints.CreateAsync(context.Request, service.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task CreateAsync_WhenMultipartContainsDuplicateKeys_ReturnsBadRequest()
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = "multipart/form-data; boundary=test";
        context.Request.Form = new FormCollection(
            new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
            {
                ["request"] = """
                    {
                      "requestSets": [
                        {
                          "correlationKey": "set-1",
                          "files": [
                            {
                              "fileName": "alpha.pdf",
                              "fileKey": "file-a"
                            }
                          ]
                        }
                      ]
                    }
                    """
            },
            new FormFileCollection
            {
                CreateFile("file-a", "alpha.pdf", "one"),
                CreateFile("file-a", "alpha.pdf", "two")
            });

        var service = new Mock<ITitleResearchRequestsService>();

        var result = await TitleResearchRequestEndpoints.CreateAsync(context.Request, service.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task GetByIdAsync_WhenServiceReturnsNotFound_Returns404()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.GetVisibleByIdAsync(12, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<TitleResearchRequestViewModel>.Failure(Error.NotFound("Title Research Request", 12)));

        var result = await TitleResearchRequestEndpoints.GetByIdAsync(12, service.Object, currentUserService.Object, claimsService.Object, context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
    }

    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenServiceReturnsRequest_ReturnsOk()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.RetryFailedStatusesAsync(12, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleResearchRequestViewModel { Id = 12, Name = "Request 12", Status = "PENDING", RequestSets = [] });

        var result = await TitleResearchRequestEndpoints.RetryFailedStatusesAsync(12, service.Object, currentUserService.Object, claimsService.Object, context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
    }

    [TestMethod]
    public async Task RetryFailedFileAsync_WhenServiceReturnsRequest_ReturnsOk()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.RetryFailedFileAsync(12, 34, 56, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleResearchRequestViewModel { Id = 12, Name = "Request 12", Status = "PENDING", RequestSets = [] });

        var result = await TitleResearchRequestEndpoints.RetryFailedFileAsync(
            12,
            34,
            56,
            service.Object,
            currentUserService.Object,
            claimsService.Object,
            context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
    }

    [TestMethod]
    public async Task DownloadAsync_WhenServiceReturnsFile_ReturnsFileResult()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.GetDownloadAsync(5, 7, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleResearchFileDownload
            {
                Content = new MemoryStream(Encoding.UTF8.GetBytes("hello")),
                FileName = "alpha.pdf",
                ContentType = "application/pdf"
            });

        var result = await TitleResearchRequestEndpoints.DownloadAsync(5, 7, service.Object, currentUserService.Object, claimsService.Object, context.Request);

        Assert.IsInstanceOfType(result, typeof(IFileHttpResult));
    }

    [TestMethod]
    public async Task DownloadRequestRunbookAsync_WhenServiceReturnsFile_ReturnsFileResult()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.GetRequestRunbookAsync(5, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleResearchFileDownload
            {
                Content = new MemoryStream(Encoding.UTF8.GetBytes("hello")),
                FileName = "request.xlsx",
                ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            });

        var result = await TitleResearchRequestEndpoints.DownloadRequestRunbookAsync(
            5,
            service.Object,
            currentUserService.Object,
            claimsService.Object,
            context.Request);

        Assert.IsInstanceOfType(result, typeof(IFileHttpResult));
    }

    [TestMethod]
    public async Task GetFileReviewAsync_WhenServiceReturnsValidation_ReturnsBadRequest()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.GetFileReviewAsync(5, 6, 7, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<TitleResearchFileReviewViewModel>.Failure(Error.Validation("invalid")));

        var result = await TitleResearchRequestEndpoints.GetFileReviewAsync(5, 6, 7, service.Object, currentUserService.Object, claimsService.Object, context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task SaveFileReviewAsync_WhenServiceReturnsViewModel_ReturnsOk()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.SaveFileReviewAsync(5, 6, 7, It.IsAny<TitleResearchFileReviewUpdateRequest>(), "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleResearchFileReviewViewModel { RequestId = 5, RequestSetId = 6 });

        var result = await TitleResearchRequestEndpoints.SaveFileReviewAsync(
            5,
            6,
            7,
            new TitleResearchFileReviewUpdateRequest
            {
                CorrectedExtraction = new TitleResearchExtractionResponse { Records = [] }
            },
            service.Object,
            currentUserService.Object,
            claimsService.Object,
            context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
    }

    [TestMethod]
    public async Task CompleteFileReviewAsync_WhenServiceReturnsNotFound_Returns404()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<ITitleResearchRequestsService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", It.IsAny<string>())).ReturnsAsync(false);
        service.Setup(x => x.CompleteFileReviewAsync(5, 6, 7, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<TitleResearchFileReviewViewModel>.Failure(Error.NotFound("Title Research File", 7)));

        var result = await TitleResearchRequestEndpoints.CompleteFileReviewAsync(5, 6, 7, service.Object, currentUserService.Object, claimsService.Object, context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
    }

    private static FormFile CreateFile(string fieldName, string fileName, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, fieldName, fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };
    }
}
