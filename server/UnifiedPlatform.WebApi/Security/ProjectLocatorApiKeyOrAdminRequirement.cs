using Microsoft.AspNetCore.Authorization;

namespace Atwell.ProjectLocator.WebApi.Security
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
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiKeyOrAdminHandler(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _configuration = configuration;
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
                var configuredApiKey = _configuration["ProjectLocatorApiKey"];

                if (!string.IsNullOrEmpty(apiKeyHeader) && apiKeyHeader == configuredApiKey)
                {
                    context.Succeed(requirement);
                }
            }
            return Task.CompletedTask;
        }
    }
}
