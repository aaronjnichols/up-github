using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;

namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor.Security;

public class NetworkMonitorBootstrapKeyRequirement : IAuthorizationRequirement
{
}

public class NetworkMonitorBootstrapKeyHandler : AuthorizationHandler<NetworkMonitorBootstrapKeyRequirement>
{
    private readonly IConfigurationService _configurationService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public NetworkMonitorBootstrapKeyHandler(
        IConfigurationService configurationService,
        IHttpContextAccessor httpContextAccessor)
    {
        _configurationService = configurationService;
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        NetworkMonitorBootstrapKeyRequirement requirement)
    {
        var configuredKey = _configurationService.NetworkMonitorConfig.CollectorBootstrapKey;
        var requestKey = _httpContextAccessor.HttpContext?.Request.Headers[NetworkMonitorHeaderNames.BootstrapKey].ToString();

        if (!string.IsNullOrWhiteSpace(configuredKey)
            && !string.IsNullOrWhiteSpace(requestKey)
            && string.Equals(requestKey, configuredKey, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
