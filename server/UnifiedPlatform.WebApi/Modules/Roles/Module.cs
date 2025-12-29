using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Roles.Security;
using UnifiedPlatform.WebApi.Modules.Roles.Services;

namespace UnifiedPlatform.WebApi.Modules.Roles
{
    public class Module : BaseModule
    {
        public override string RootPath => "/roles";

        public override string ModuleCode => "Role";

        public override string DisplayName => "Roles";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

        public override void Configure(WebApplication app)
        {
            RolesEndpoints.AddRolesEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(RoleAuthorizationPolicies.RoleUserVerification, policy =>
                {
                    policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name]);
                });
                options.AddPolicy(RoleAuthorizationPolicies.RoleAdminVerification, policy =>
                {
                    policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]);
                });
            });

            builder.Services.AddScoped<IRolesService, RolesService>();
        }
    }
}
