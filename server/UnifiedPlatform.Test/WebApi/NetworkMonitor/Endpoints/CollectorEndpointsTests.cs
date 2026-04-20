using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Endpoints;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;

namespace UnifiedPlatform.Test.WebApi.NetworkMonitor.Endpoints;

[TestClass]
public class CollectorEndpointsTests
{
    [TestMethod]
    public async Task RegisterCollectorAgentAsync_WhenRequestContainsBlankDisplayName_ReturnsBadRequest()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(CollectorEndpoints),
            "RegisterCollectorAgentAsync",
            new CollectorRegistrationRequest
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                DisplayName = "   ",
                HostName = "collector-host",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 60
            },
            new DefaultHttpContext(),
            service,
            CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status400BadRequest);
    }

    [TestMethod]
    public async Task RecordCollectorHeartbeatAsync_WhenHeartbeatIdentifierMissing_ReturnsBadRequest()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(CollectorEndpoints),
            "RecordCollectorHeartbeatAsync",
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                HeartbeatId = Guid.Empty,
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector",
                HostName = "collector-host",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 60
            },
            new DefaultHttpContext(),
            service,
            CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status400BadRequest);
    }

    [TestMethod]
    public async Task RecordCollectorHeartbeatAsync_WhenTokenIsMissing_ReturnsUnauthorized()
    {
        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var httpContext = new DefaultHttpContext();

        var result = await EndpointTestHelper.InvokeEndpointAsync(
            typeof(CollectorEndpoints),
            "RecordCollectorHeartbeatAsync",
            new CollectorHeartbeatRequest
            {
                CollectorIdentifier = Guid.NewGuid().ToString("D"),
                HeartbeatId = Guid.NewGuid(),
                CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DisplayName = "Collector",
                HostName = "collector-host",
                CollectorVersion = "1.0.0",
                HeartbeatIntervalSeconds = 60
            },
            httpContext,
            service,
            CancellationToken.None);

        AssertStatusCode(result, StatusCodes.Status401Unauthorized);
    }

    private static INetworkMonitorCollectorService CreateService(UnifiedPlatformDataContext dbContext)
    {
        var configurationService = new Mock<IConfigurationService>();
        configurationService.SetupGet(x => x.NetworkMonitorConfig).Returns(new NetworkMonitorConfig
        {
            CollectorBootstrapKey = "bootstrap-key",
            DefaultHeartbeatIntervalSeconds = 60,
            DefaultOfflineThresholdSeconds = 300,
            CollectorEndpointsEnabled = true
        });

        var tokenService = new CollectorTokenService();
        return new NetworkMonitorCollectorService(dbContext, configurationService.Object, tokenService);
    }

    private static UnifiedPlatformDataContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
            .UseInMemoryDatabase($"{nameof(CollectorEndpointsTests)}_{Guid.NewGuid():N}")
            .Options;

        return new UnifiedPlatformDataContext(options);
    }

    private static void AssertStatusCode(IResult result, int expectedStatusCode)
    {
        var statusResult = result as IStatusCodeHttpResult;
        Assert.IsNotNull(statusResult);
        Assert.AreEqual(expectedStatusCode, statusResult.StatusCode);
    }
}
