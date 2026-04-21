using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.NewProjects.Endpoints;
using UnifiedPlatform.WebApi.Modules.NewProjects.Security;
using UnifiedPlatform.WebApi.Modules.NewProjects.Services;

namespace UnifiedPlatform.WebApi.Modules.NewProjects
{
    public class Module : BaseModule
    {
        private static readonly ModuleRoleType SubscriptionRole = new("Subscription");

        public override string RootPath => "/new-projects";

        public override string ModuleCode => "NewProjects";

        public override string DisplayName => "New Projects";

        public override ModuleRoleType[] RoleTypes => new[] { ModuleRoleType.User, SubscriptionRole };

        public override void Configure(WebApplication app)
        {
            Endpoints.Endpoints.AddNewProjectsEndpoints(app, this);
            app.AddNewProjectsEmailSubscriptionEndpoints(this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(NewProjectsAuthorizationPolicies.NewProjectsSubscriptionVerification,
                    policy => policy.RequireRole(SecurityGroups[SubscriptionRole.Name]));
            });

            builder.Services.AddScoped<INewProjectsVisionService, NewProjectsVisionService>();
            builder.Services.AddScoped<IEmailSubscriptionService, EmailSubscriptionService>();
            builder.Services.AddScoped<ISubscriptionReportGenerator, NewProjectsReportGenerator>();
        }
    }
}
