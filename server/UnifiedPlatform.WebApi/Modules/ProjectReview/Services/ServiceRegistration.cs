using UnifiedPlatform.WebApi.Modules.ProjectReview.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public static class ServiceRegistration
    {
        public static void RegisterServices(this IServiceCollection services)
        {
            services.AddScoped<IEmployeesService, EmployeesService>();
            services.AddScoped<IOutstandingARService, OutstandingARService>();
            services.AddScoped<IChargeabilityService, ChargeabilityService>();
            services.AddScoped<IProjectsService, ProjectsService>();
            services.AddScoped<IUserContext, UserContext>();
        }
    }
}
