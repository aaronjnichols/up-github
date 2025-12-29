using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules;

namespace UnifiedPlatform.WebApi.ProjectReview
{
    public class Module : BaseModule
    {
        public override string RootPath => "/projectreview";

        public override string ModuleCode => "ProjectReview";

        public override string DisplayName => "Project Review";

        public override ModuleRoleType[] RoleTypes => [];

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            Services.ServiceRegistration.RegisterServices(builder.Services);
        }

        public override void Configure(WebApplication app)
        {
            app.UseMiddleware<Middleware.ProjectManagerContextMiddleware>();

            Endpoints.Employees.AddEmployeeEndpoints(app, this);
            Endpoints.OutstandingAR.AddOutstandingAREndpoints(app, this);
        }

        public override void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            base.AddClaims(httpContextAccessor, claims);
        }
    }
}
