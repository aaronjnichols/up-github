using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Feedback.Services;

namespace UnifiedPlatform.WebApi.Modules.Feedback
{
    public class Module : IModule
    {
        public string RootPath => "/feedback";

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        { }

        public void Configure(WebApplication app)
        {
            FeedbackEndpoints.AddFeedbackEndpoints(app, this);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            builder.Services.AddScoped<IFeedbackService, FeedbackService>();
        }
    }
}
