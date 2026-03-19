using Microsoft.AspNetCore.Http;
using Moq;

namespace EndpointTestsTask;

[TestClass]
public class RequestEndpointsTests
{
    [TestMethod]
    public async Task CreateAsync_WhenContentTypeIsNotMultipart_ReturnsBadRequest()
    {
        var request = new DefaultHttpContext().Request;
        var service = new Mock<IRequestService>();

        var result = await RequestEndpoints.CreateAsync(request, service.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task CreateAsync_WhenRequestJsonIsMissing_ReturnsBadRequest()
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = "multipart/form-data; boundary=test";
        context.Request.Form = new FormCollection([], new FormFileCollection());
        var service = new Mock<IRequestService>();

        var result = await RequestEndpoints.CreateAsync(context.Request, service.Object);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [TestMethod]
    public async Task GetByIdAsync_WhenServiceReturnsNotFound_Returns404()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<IRequestService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", "TITLE_RESEARCH_ADMIN")).ReturnsAsync(false);
        service
            .Setup(x => x.GetVisibleByIdAsync(12, "owner", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RequestViewModel>.Failure(Error.NotFound("missing")));

        var result = await RequestEndpoints.GetByIdAsync(
            12,
            service.Object,
            currentUserService.Object,
            claimsService.Object,
            context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status404NotFound, status.StatusCode);
    }

    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenUserIsAdmin_PassesTrueToServiceAndReturnsOk()
    {
        var context = new DefaultHttpContext();
        var service = new Mock<IRequestService>();
        var currentUserService = new Mock<ICurrentUserService>();
        var claimsService = new Mock<IClaimsService>();

        currentUserService.Setup(x => x.GetCurrentUser()).Returns("owner");
        claimsService.Setup(x => x.HasClaimAsync("owner", "TITLE_RESEARCH_ADMIN")).ReturnsAsync(true);
        service
            .Setup(x => x.RetryFailedStatusesAsync(12, "owner", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RequestViewModel { Id = 12, Name = "Request 12", Status = "PENDING" });

        var result = await RequestEndpoints.RetryFailedStatusesAsync(
            12,
            service.Object,
            currentUserService.Object,
            claimsService.Object,
            context.Request);

        var status = result as IStatusCodeHttpResult;
        Assert.IsNotNull(status);
        Assert.AreEqual(StatusCodes.Status200OK, status.StatusCode);
        service.Verify(
            x => x.RetryFailedStatusesAsync(12, "owner", true, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
