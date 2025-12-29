using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Endpoints;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Security;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Services;

namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes
{
    public class Module : BaseModule
    {
        public override string RootPath => "/navigation-routes";

        public override string ModuleCode => "NavigationRoute";

        public override string DisplayName => "Navigation Routes";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

        public override void Configure(WebApplication app)
        {
            NavigationRoutesEndpoints.AddNavigationRoutesEndpoints(app, this);
            ModuleSecurityEndpoints.AddModuleSecurityEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(NavigationRouteAuthorizationPolicies.NavigationRouteUserVerification, policy =>
                {
                    policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name]);
                });
                options.AddPolicy(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification, policy =>
                {
                    policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]);
                });
            });

            builder.Services.AddScoped<INavigationRoutesService, NavigationRoutesService>();
        }
    }
}
