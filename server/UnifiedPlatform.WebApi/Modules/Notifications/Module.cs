using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Notifications.Endpoints;
using UnifiedPlatform.WebApi.Modules.Notifications.Security;
using UnifiedPlatform.WebApi.Modules.Notifications.Services;

namespace UnifiedPlatform.WebApi.Modules.Notifications
{
    public class Module : BaseModule
    {
        public override string RootPath => "/notifications";

        public override string ModuleCode => "Notifications";

        public override string DisplayName => "Notifications";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.Admin, ModuleRoleType.User];

        public override void Configure(WebApplication app)
        {
            EntraUserEndpoints.AddEntraUserEndpoints(app, this);
            InAppNotificationEndpoints.AddInAppNotificationEndpoints(app, this);
            NotificationEndpoints.AddNotificationEndpoints(app, this);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(NotificationAuthorizationPolicies.NotificationUserVerification,
                    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name]));
                options.AddPolicy(NotificationAuthorizationPolicies.NotificationAdminVerification,
                    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
            });

            builder.Services.AddScoped<INotificationQueueService, NotificationQueueService>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
        }
    }
}
