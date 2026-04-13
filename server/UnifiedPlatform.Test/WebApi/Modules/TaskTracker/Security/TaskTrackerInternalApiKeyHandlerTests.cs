using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Moq;
using UnifiedPlatform.Common.Configuration;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Security;

namespace UnifiedPlatform.Test.WebApi.Modules.TaskTracker.Security;

[TestClass]
public class TaskTrackerInternalApiKeyHandlerTests
{
    [TestMethod]
    public async Task HandleRequirementAsync_WhenApiKeyMatches_Succeeds()
    {
        var handler = CreateHandler("expected-key", "expected-key");
        var context = CreateAuthorizationContext();

        await handler.HandleAsync(context);

        Assert.IsTrue(context.HasSucceeded);
    }

    [TestMethod]
    public async Task HandleRequirementAsync_WhenApiKeyIsMissingOrInvalid_DoesNotSucceed()
    {
        var handler = CreateHandler("expected-key", "wrong-key");
        var context = CreateAuthorizationContext();

        await handler.HandleAsync(context);

        Assert.IsFalse(context.HasSucceeded);
    }

    private static TaskTrackerInternalApiKeyHandler CreateHandler(string configuredApiKey, string? requestApiKey)
    {
        var configurationService = new Mock<IConfigurationService>();
        configurationService.SetupGet(service => service.TaskTrackerRealtimeConfig).Returns(new TaskTrackerRealtimeConfig
        {
            ApiKey = configuredApiKey,
            WebApiBaseUrl = "https://localhost:7188",
            RequestTimeoutSeconds = 30
        });

        var httpContext = new DefaultHttpContext();
        if (requestApiKey != null)
        {
            httpContext.Request.Headers["X-Api-Key"] = requestApiKey;
        }

        return new TaskTrackerInternalApiKeyHandler(
            configurationService.Object,
            new HttpContextAccessor { HttpContext = httpContext });
    }

    private static AuthorizationHandlerContext CreateAuthorizationContext()
    {
        return new AuthorizationHandlerContext(
            [new TaskTrackerInternalApiKeyRequirement()],
            new ClaimsPrincipal(),
            resource: null);
    }
}
