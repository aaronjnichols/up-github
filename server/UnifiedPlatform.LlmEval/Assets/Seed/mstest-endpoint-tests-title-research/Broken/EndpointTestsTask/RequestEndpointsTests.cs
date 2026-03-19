namespace EndpointTestsTask;

[TestClass]
public class RequestEndpointsTests
{
    [TestMethod]
    public async Task CreateAsync_WhenContentTypeIsNotMultipart_ReturnsBadRequest()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public async Task CreateAsync_WhenRequestJsonIsMissing_ReturnsBadRequest()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public async Task GetByIdAsync_WhenServiceReturnsNotFound_Returns404()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenUserIsAdmin_PassesTrueToServiceAndReturnsOk()
    {
        throw new NotImplementedException();
    }
}
