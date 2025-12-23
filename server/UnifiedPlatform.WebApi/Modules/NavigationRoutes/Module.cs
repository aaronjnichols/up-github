using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Security;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Services;

namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes
{
    public class Module : IModule
    {
        public string RootPath => "/navigation-routes";

        private string navigationRouteUserGroup = string.Empty;
        private string navigationRouteAdminGroup = string.Empty;

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            if (httpContextAccessor.HttpContext?.User.IsInRole(navigationRouteUserGroup) == true)
            {
                claims.Add("NAVIGATIONROUTE_USER");
            }
            if (httpContextAccessor.HttpContext?.User.IsInRole(navigationRouteAdminGroup) == true)
            {
                claims.Add("NAVIGATIONROUTE_ADMIN");
            }
        }

        public void Configure(WebApplication app)
        {
            NavigationRoutesEndpoints.AddNavigationRoutesEndpoints(app, this);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            navigationRouteUserGroup = configurationService.NavigationRouteConfig.UserGroup;
            navigationRouteAdminGroup = configurationService.NavigationRouteConfig.AdminGroup;

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(NavigationRouteAuthorizationPolicies.NavigationRouteUserVerification, policy =>
                {
                    policy.RequireRole(navigationRouteUserGroup);
                });
                options.AddPolicy(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification, policy =>
                {
                    policy.RequireRole(navigationRouteAdminGroup);
                });
            });

            builder.Services.AddScoped<INavigationRoutesService, NavigationRoutesService>();
        }
    }
}
