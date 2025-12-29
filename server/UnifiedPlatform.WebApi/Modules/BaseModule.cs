using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules;

public abstract class BaseModule : IModule
{
    public abstract string RootPath { get; }
    public abstract string ModuleCode { get; }
    public abstract string DisplayName { get; }
    public abstract ModuleRoleType[] RoleTypes { get; }

    protected readonly Dictionary<string, string> SecurityGroups = [];

    public virtual void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
    {
        foreach (var roleType in RoleTypes)
        {
            SecurityGroups[roleType.Name] = moduleSecurityService.GetSecurityGroup(ModuleCode, roleType.Name);
        }
    }

    public abstract void Configure(WebApplication app);

    public virtual void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
    {
        foreach (var roleType in RoleTypes)
        {
            if (!SecurityGroups.TryGetValue(roleType.Name, out var group) || string.IsNullOrWhiteSpace(group))
            {
                continue;
            }

            var isInAnyGroup = group
                .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(g => httpContextAccessor.HttpContext?.User.IsInRole(g) == true);

            if (isInAnyGroup)
            {
                claims.Add(roleType.ToClaimName(ModuleCode));
            }
        }
    }
}
