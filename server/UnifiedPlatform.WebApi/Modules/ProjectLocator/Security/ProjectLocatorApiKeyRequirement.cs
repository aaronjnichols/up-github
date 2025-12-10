using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator.Security
{
    public class ProjectLocatorApiKeyRequirement : IAuthorizationRequirement { }

    public class ApiKeyHandler : AuthorizationHandler<ProjectLocatorApiKeyRequirement>
    {
        private readonly IConfigurationService _configurationService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiKeyHandler(IConfigurationService configurationService, IHttpContextAccessor httpContextAccessor)
        {
            _configurationService = configurationService;
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ProjectLocatorApiKeyRequirement requirement)
        {
            var apiKeyHeader = _httpContextAccessor.HttpContext?.Request.Headers["X-Api-Key"].ToString();
            var configuredApiKey = _configurationService.ProjectLocatorConfig.ApiKey;

            if (!string.IsNullOrEmpty(apiKeyHeader) && apiKeyHeader == configuredApiKey)
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
