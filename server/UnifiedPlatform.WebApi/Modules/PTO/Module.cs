using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.PTO.Services;

namespace UnifiedPlatform.WebApi.Modules.PTO
{
    public class Module : IModule
    {
        public string RootPath => "/pto";

        private string ptoAdminGroup = string.Empty;

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            if (httpContextAccessor.HttpContext?.User.IsInRole(ptoAdminGroup) == true)
            {
                claims.Add("PTO_ADMIN");
            }
        }

        public void Configure(WebApplication app)
        {
            PTOEmployeeEndpoints.AddPTOEmployeeEndpoints(app, this);
            PTORequestEndpoints.AddPTORequestEndpoints(app, this);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            this.ptoAdminGroup = configurationService.PTOConfig.AdminGroup;

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("PTOAdminOnly", policy => policy.RequireRole(ptoAdminGroup));
                options.FallbackPolicy = options.DefaultPolicy;
            });

            builder.Services.AddScoped<IEmployeesService, EmployeesService>();
            builder.Services.AddScoped<IRequestsService, RequestsService>();
            builder.Services.AddScoped<EmailService>();
        }
    }
}
