using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules;

public abstract class BaseModule : IModule
{
    public abstract string RootPath { get; }
    public abstract string ModuleCode { get; }
    public abstract string DisplayName { get; }
    public abstract ModuleRoleType[] RoleTypes { get; }

    protected readonly Dictionary<string, IEnumerable<string>> SecurityGroups = new();
    protected IModuleSecurityService? ModuleSecurityService { get; private set; }
    protected IClaimsService? ClaimsService { get; private set; }

    public virtual void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
    {
        ModuleSecurityService = moduleSecurityService;

        foreach (var roleType in RoleTypes)
        {
            var result = moduleSecurityService.GetSecurityGroupsAsync(ModuleCode, roleType.Name).GetAwaiter().GetResult();
            SecurityGroups[roleType.Name] = result.IsSuccess ? result.Value : new[] { "UNAUTHORIZED_PORTAL_USER" };
        }
    }

    public abstract void Configure(WebApplication app);
}
