using UnifiedPlatform.WebApi.ProjectReview.Security;

namespace UnifiedPlatform.WebApi.ProjectReview.Services
{
    public static class ServiceRegistration
    {
        public static void RegisterServices(this IServiceCollection services)
        {
            services.AddScoped<IEmployeesService, EmployeesService>();
            services.AddScoped<IOutstandingARService, OutstandingARService>();
            services.AddScoped<IUserContext, UserContext>();
        }
    }
}
