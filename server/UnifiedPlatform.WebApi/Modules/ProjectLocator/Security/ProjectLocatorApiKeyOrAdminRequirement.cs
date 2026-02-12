using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator.Security
{
    public class ProjectLocatorApiKeyOrAdminRequirement : IAuthorizationRequirement
    {
        public IEnumerable<string> AdminGroups { get; private set; }

        public ProjectLocatorApiKeyOrAdminRequirement(IEnumerable<string> adminGroups)
        {
            AdminGroups = adminGroups;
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
            if (requirement.AdminGroups.Any(x => _httpContextAccessor.HttpContext?.User.IsInRole(x) == true))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }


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
