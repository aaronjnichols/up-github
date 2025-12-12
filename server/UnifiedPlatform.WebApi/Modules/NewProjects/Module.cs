using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.NewProjects.Services;

namespace UnifiedPlatform.WebApi.Modules.NewProjects
{
    public class Module : IModule
    {
        public string RootPath => "/new-projects";

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        { }

        public void Configure(WebApplication app)
        {
            Endpoints.AddNewProjectsEndpoints(app, this);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            builder.Services.AddScoped<IVisionService, VisionService>();
        }
    }
}
