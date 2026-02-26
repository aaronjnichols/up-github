using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.NewProjects.Services;

namespace UnifiedPlatform.WebApi.Modules.NewProjects
{
    public class Module : BaseModule
    {
        public override string RootPath => "/new-projects";

        public override string ModuleCode => "NewProjects";

        public override string DisplayName => "New Projects";

        public override ModuleRoleType[] RoleTypes => [];

        public override void Configure(WebApplication app)
        {
            Endpoints.AddNewProjectsEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddScoped<INewProjectsVisionService, NewProjectsVisionService>();
        }
    }
}
