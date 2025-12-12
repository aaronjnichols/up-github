using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Logging.Services;

namespace UnifiedPlatform.WebApi.Modules.Logging
{
    public class Module : IModule
    {
        public string RootPath => "/logs";

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        { }

        public void Configure(WebApplication app)
        {
            Endpoints.AddLoggingEndpoints(app, this);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            builder.Services.AddScoped<ILoggingService, LoggingService>();
        }
    }
}
