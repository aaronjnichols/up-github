using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Roles.Security;
using UnifiedPlatform.WebApi.Modules.Roles.Services;

namespace UnifiedPlatform.WebApi.Modules.Roles
{
    public class Module : IModule
    {
        public string RootPath => "/roles";

        private string roleUserGroup = string.Empty;
        private string roleAdminGroup = string.Empty;

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            if (httpContextAccessor.HttpContext?.User.IsInRole(roleUserGroup) == true)
            {
                claims.Add("ROLE_USER");
            }
            if (httpContextAccessor.HttpContext?.User.IsInRole(roleAdminGroup) == true)
            {
                claims.Add("ROLE_ADMIN");
            }
        }

        public void Configure(WebApplication app)
        {
            RolesEndpoints.AddRolesEndpoints(app, this);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            roleUserGroup = configurationService.RoleConfig.UserGroup;
            roleAdminGroup = configurationService.RoleConfig.AdminGroup;

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(RoleAuthorizationPolicies.RoleUserVerification, policy =>
                {
                    policy.RequireRole(roleUserGroup);
                });
                options.AddPolicy(RoleAuthorizationPolicies.RoleAdminVerification, policy =>
                {
                    policy.RequireRole(roleAdminGroup);
                });
            });

            builder.Services.AddScoped<IRolesService, RolesService>();
        }
    }
}
