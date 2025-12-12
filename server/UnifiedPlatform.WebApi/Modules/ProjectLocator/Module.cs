using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectLocator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator
{
    public class Module : IModule
    {
        public string RootPath => "/projectlocator";

        private string projectLocatorAdminGroup = string.Empty;

        public void Configure(WebApplication app)
        {
            IndexServerEndpoints.AddIndexServerEndpoints(app, this);
            ServerEndpoints.AddServerEndpoints(app, this);
            ServerFolderEndpoints.AddServerFolderEndpoints(app, this);
            Search.AddSearchEndpoints(app, this);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            projectLocatorAdminGroup = configurationService.ProjectLocatorConfig.AdminGroup;
            builder.Services.AddScoped<IAuthorizationHandler, ApiKeyHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApiKeyOrAdminHandler>();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("ProjectLocatorAdminOnly",
                    policy => policy.RequireRole(projectLocatorAdminGroup));
                options.AddPolicy("ProjectLocatorAdminOrApiKey", policy => policy.Requirements.Add(new ProjectLocatorApiKeyOrAdminRequirement(projectLocatorAdminGroup)));
                options.AddPolicy("ProjectLocatorApiKey", policy => policy.Requirements.Add(new ProjectLocatorApiKeyRequirement()));
            });
        }

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            if (httpContextAccessor.HttpContext?.User.IsInRole(projectLocatorAdminGroup) == true)
            {
                claims.Add("PROJECT_LOCATOR_ADMIN");
            }
        }
    }
}
