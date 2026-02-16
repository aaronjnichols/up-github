using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.PTO.Security;
using UnifiedPlatform.WebApi.Modules.PTO.Services;

namespace UnifiedPlatform.WebApi.Modules.PTO
{
    public class Module : BaseModule
    {
        public override string RootPath => "/pto";

        public override string ModuleCode => "PTO";

        public override string DisplayName => "PTO";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

        public override void Configure(WebApplication app)
        {
            PTOEmployeeEndpoints.AddPTOEmployeeEndpoints(app, this);
            PTORequestEndpoints.AddPTORequestEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(PTOAuthorizationPolicies.PTOAdminOnly, policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
                options.AddPolicy(PTOAuthorizationPolicies.PTOUser, policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name].Concat(SecurityGroups[ModuleRoleType.Admin.Name])));
                options.FallbackPolicy = options.DefaultPolicy;
            });

            builder.Services.AddScoped<IEmployeesService, EmployeesService>();
            builder.Services.AddScoped<IRequestsService, RequestsService>();
            builder.Services.AddScoped<EmailService>();
        }
    }
}
