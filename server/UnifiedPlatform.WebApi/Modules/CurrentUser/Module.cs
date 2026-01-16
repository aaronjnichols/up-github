using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.CurrentUser.Services;
using UnifiedPlatform.WebApi.Services;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser
{
    public class Module : BaseModule
    {
        public override string RootPath => "/users";

        public override string ModuleCode => "CurrentUser";

        public override string DisplayName => "Current User";

        public override ModuleRoleType[] RoleTypes => [];

        public override void Configure(WebApplication app)
        {
            CurrentUserEndpoints.AddCurrentUserEndpoints(app);
        }

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<INavigationMenuService, NavigationMenuService>();
        }
    }
}
