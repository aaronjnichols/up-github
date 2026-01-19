using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence
{
    public class Module : BaseModule
    {
        public override string RootPath => "/duediligence";

        public override string ModuleCode => "DueDiligence";

        public override string DisplayName => "Due Diligence";

        public override ModuleRoleType[] RoleTypes => new[] { ModuleRoleType.User, ModuleRoleType.Admin };

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddScoped<IDueDiligenceServicesService, DueDiligenceServicesService>();
            builder.Services.AddScoped<IDueDiligenceReportRequestsService, DueDiligenceReportRequestsService>();
            builder.Services.AddScoped<IDueDiligenceServiceOutputsService, DueDiligenceServiceOutputsService>();
        }

        public override void Configure(WebApplication app)
        {
            DueDiligenceServicesEndpoints.AddDueDiligenceServicesEndpoints(app, this);
            DueDiligenceServiceOutputsEndpoints.AddDueDiligenceServiceOutputsEndpoints(app, this);
            DueDiligenceReportRequestsEndpoints.AddDueDiligenceReportRequestsEndpoints(app, this);
        }
    }
}
