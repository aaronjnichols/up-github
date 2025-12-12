using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.CurrentUser.Services;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser
{
    public class Module : IModule
    {
        public string RootPath => "/users";

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        { }

        public void Configure(WebApplication app)
        {
            CurrentUserEndpoints.AddCurrentUserEndpoints(app);
        }

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<INavigationMenuService, NavigationMenuService>();
        }
    }
}
