using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator.Security
{
    public class ProjectLocatorApiKeyOrAdminRequirement : IAuthorizationRequirement
    {
        public string AdminGroup { get; private set; }

        public ProjectLocatorApiKeyOrAdminRequirement(string adminGroup)
        {
            AdminGroup = adminGroup;
        }
    }

    public class ApiKeyOrAdminHandler : AuthorizationHandler<ProjectLocatorApiKeyOrAdminRequirement>
    {
        private readonly IConfigurationService _configurationService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiKeyOrAdminHandler(IConfigurationService configurationService, IHttpContextAccessor httpContextAccessor)
        {
            _configurationService = configurationService;
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ProjectLocatorApiKeyOrAdminRequirement requirement)
        {
            if (_httpContextAccessor.HttpContext?.User.IsInRole(requirement.AdminGroup) == true)
            {
                context.Succeed(requirement);
            }
            else
            {
                var apiKeyHeader = _httpContextAccessor.HttpContext?.Request.Headers["X-Api-Key"].ToString();
                var configuredApiKey = _configurationService.ProjectLocatorConfig.ApiKey;

                if (!string.IsNullOrEmpty(apiKeyHeader) && apiKeyHeader == configuredApiKey)
                {
                    context.Succeed(requirement);
                }
            }
            return Task.CompletedTask;
        }
    }
}
