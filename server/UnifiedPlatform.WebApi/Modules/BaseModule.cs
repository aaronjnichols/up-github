using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules;

public abstract class BaseModule : IModule
{
    public abstract string RootPath { get; }
    public abstract string ModuleCode { get; }
    public abstract string DisplayName { get; }
    public abstract ModuleRoleType[] RoleTypes { get; }

    protected readonly Dictionary<string, string> SecurityGroups = [];
    protected IModuleSecurityService? ModuleSecurityService { get; private set; }
    protected IClaimsService? ClaimsService { get; private set; }

    public virtual void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
    {
        ModuleSecurityService = moduleSecurityService;

        foreach (var roleType in RoleTypes)
        {
            SecurityGroups[roleType.Name] = moduleSecurityService.GetSecurityGroupAsync(ModuleCode, roleType.Name).GetAwaiter().GetResult();
        }
    }

    public abstract void Configure(WebApplication app);
}
