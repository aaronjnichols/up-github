using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectLocator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator
{
    public class Module : BaseModule
    {
        public override string RootPath => "/projectlocator";

        public override string ModuleCode => "ProjectLocator";

        public override string DisplayName => "Project Locator";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

        public override void Configure(WebApplication app)
        {
            IndexServerEndpoints.AddIndexServerEndpoints(app, this);
            ServerEndpoints.AddServerEndpoints(app, this);
            ServerFolderEndpoints.AddServerFolderEndpoints(app, this);
            Search.AddSearchEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddScoped<IAuthorizationHandler, ApiKeyHandler>();
            builder.Services.AddScoped<IAuthorizationHandler, ApiKeyOrAdminHandler>();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(ProjectLocatorAuthorizationPolicies.ProjectLocatorUser, policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name]));

                var adminGroup = SecurityGroups[ModuleRoleType.Admin.Name];
                options.AddPolicy(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly,
                    policy => policy.RequireRole(adminGroup));
                options.AddPolicy(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOrApiKey, policy => policy.Requirements.Add(new ProjectLocatorApiKeyOrAdminRequirement(adminGroup)));
                options.AddPolicy(ProjectLocatorAuthorizationPolicies.ProjectLocatorApiKey, policy => policy.Requirements.Add(new ProjectLocatorApiKeyRequirement()));
            });
        }
    }
}
