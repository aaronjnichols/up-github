using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules;

namespace UnifiedPlatform.WebApi.ProjectReview
{
    public class Module : IModule
    {
        public string RootPath => "/projectreview";

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            Services.ServiceRegistration.RegisterServices(builder.Services);
        }

        public void Configure(WebApplication app)
        {
            app.UseMiddleware<Middleware.ProjectManagerContextMiddleware>();

            Endpoints.Employees.AddEmployeeEndpoints(app, this);
            Endpoints.OutstandingAR.AddOutstandingAREndpoints(app, this);
        }

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {

        }
    }
}
