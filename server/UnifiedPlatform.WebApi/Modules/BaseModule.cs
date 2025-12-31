using System.Security.Claims;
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

    public virtual void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
    {
        ModuleSecurityService = moduleSecurityService;

        foreach (var roleType in RoleTypes)
        {
            SecurityGroups[roleType.Name] = moduleSecurityService.GetSecurityGroupAsync(ModuleCode, roleType.Name).GetAwaiter().GetResult();
        }
    }

    public abstract void Configure(WebApplication app);

    public virtual void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        foreach (var roleType in RoleTypes)
        {
            if (!SecurityGroups.TryGetValue(roleType.Name, out var group) || string.IsNullOrWhiteSpace(group))
            {
                continue;
            }

            var isAuthorized = CheckAdGroupMembership(user, group);

            if (!isAuthorized && ModuleSecurityService != null)
            {
                isAuthorized = CheckEntraGroupMembership(httpContextAccessor, user, roleType.Name);
            }

            if (isAuthorized)
            {
                claims.Add(roleType.ToClaimName(ModuleCode));
            }
        }
    }

    protected bool CheckAdGroupMembership(ClaimsPrincipal user, string securityGroupString)
    {
        return securityGroupString
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(g => user.IsInRole(g));
    }

    protected bool CheckEntraGroupMembership(IHttpContextAccessor httpContextAccessor, ClaimsPrincipal user, string roleTypeName)
    {
        if (ModuleSecurityService == null || user.Identity?.Name == null)
        {
            return false;
        }

        var securityGroups = ModuleSecurityService
            .GetSecurityGroupsForModuleRoleAsync(ModuleCode, roleTypeName)
            .GetAwaiter()
            .GetResult();

        var entraGroups = securityGroups.Where(g => g.GroupType == "EntraDynamic" && g.EntraGroupId.HasValue).ToList();

        if (!entraGroups.Any())
        {
            return false;
        }

        var entraService = httpContextAccessor.HttpContext?.RequestServices.GetService(typeof(IUserService)) as IUserService;
        if (entraService == null)
        {
            return false;
        }

        foreach (var group in entraGroups)
        {
            var isMember = entraService.IsUserInGroupAsync(user.Identity.Name, group.EntraGroupId!.Value)
                .GetAwaiter()
                .GetResult();

            if (isMember)
            {
                return true;
            }
        }

        return false;
    }
}
