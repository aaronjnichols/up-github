using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Security;

public class TaskTrackerInternalApiKeyRequirement : IAuthorizationRequirement
{
}

public class TaskTrackerInternalApiKeyHandler(
    IConfigurationService configurationService,
    IHttpContextAccessor httpContextAccessor) : AuthorizationHandler<TaskTrackerInternalApiKeyRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TaskTrackerInternalApiKeyRequirement requirement)
    {
        var apiKeyHeader = httpContextAccessor.HttpContext?.Request.Headers["X-Api-Key"].ToString();
        var configuredApiKey = configurationService.TaskTrackerRealtimeConfig.ApiKey;

        if (!string.IsNullOrEmpty(apiKeyHeader) && !string.IsNullOrEmpty(configuredApiKey)
            && CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(apiKeyHeader),
                Encoding.UTF8.GetBytes(configuredApiKey)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
