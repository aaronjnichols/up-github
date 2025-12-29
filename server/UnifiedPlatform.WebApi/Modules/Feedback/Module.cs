using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Feedback.Services;

namespace UnifiedPlatform.WebApi.Modules.Feedback
{
    public class Module : BaseModule
    {
        public override string RootPath => "/feedback";

        public override string ModuleCode => "Feedback";

        public override string DisplayName => "Feedback";

        public override ModuleRoleType[] RoleTypes => [];

        public override void Configure(WebApplication app)
        {
            FeedbackEndpoints.AddFeedbackEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddScoped<IFeedbackService, FeedbackService>();
        }
    }
}
