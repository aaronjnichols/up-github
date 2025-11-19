using Microsoft.AspNetCore.Authorization;

namespace Atwell.ProjectLocator.WebApi.Security
{
    public class ProjectLocatorApiKeyRequirement : IAuthorizationRequirement { }

    public class ApiKeyHandler : AuthorizationHandler<ProjectLocatorApiKeyRequirement>
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiKeyHandler(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ProjectLocatorApiKeyRequirement requirement)
        {
            var apiKeyHeader = _httpContextAccessor.HttpContext?.Request.Headers["X-Api-Key"].ToString();
            var configuredApiKey = _configuration["ProjectLocatorApiKey"];

            if (!string.IsNullOrEmpty(apiKeyHeader) && apiKeyHeader == configuredApiKey)
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
