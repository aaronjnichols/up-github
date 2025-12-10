using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.NewProjects.Services;

namespace UnifiedPlatform.WebApi.Modules.NewProjects
{
    public class Module : IModule
    {
        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        { }

        public void Configure(WebApplication app)
        {
            Endpoints.AddNewProjectsEndpoints(app);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            builder.Services.AddScoped<IVisionService, VisionService>();
        }
    }
}
