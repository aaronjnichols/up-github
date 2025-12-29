using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Logging.Services;

namespace UnifiedPlatform.WebApi.Modules.Logging
{
    public class Module : BaseModule
    {
        public override string RootPath => "/logs";

        public override string ModuleCode => "Logging";

        public override string DisplayName => "Logging";

        public override ModuleRoleType[] RoleTypes => [];

        public override void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        { }

        public override void Configure(WebApplication app)
        {
            Endpoints.AddLoggingEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddScoped<ILoggingService, LoggingService>();
        }
    }
}
