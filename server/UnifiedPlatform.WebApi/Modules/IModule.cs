using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules
{
    public interface IModule
    {
        void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService);

        void Configure(WebApplication app);

        void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims);
    }
}
