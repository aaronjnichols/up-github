using System.Reflection;
using Microsoft.AspNetCore.Http;
using Moq;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Endpoints;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;

namespace UnifiedPlatform.Test.WebApi.SoftwareDeployment.Endpoints;

[TestClass]
public class PackageEndpointsTests
{
    [TestMethod]
    public async Task SearchComputersByName_WhenComputerNameMissing_ReturnsBadRequest()
    {
        var pdqService = new Mock<IPDQConnectService>();
        var method = typeof(PackageEndpoints).GetMethod(
            "SearchComputersByName",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);

        var task = method.Invoke(null, [null, pdqService.Object]) as Task<IResult>;

        Assert.IsNotNull(task);

        var result = await task;
        var statusResult = result as IStatusCodeHttpResult;

        Assert.IsNotNull(statusResult);
        Assert.AreEqual(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        pdqService.Verify(x => x.SearchDevicesAsync(It.IsAny<string>()), Times.Never);
    }
}
