using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Logging.Services;

namespace UnifiedPlatform.WebApi.Modules.Logging
{
    public class Module : IModule
    {
        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        { }

        public void Configure(WebApplication app)
        {
            Endpoints.AddLoggingEndpoints(app);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            builder.Services.AddScoped<ILoggingService, LoggingService>();
        }
    }
}
