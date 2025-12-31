using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser.Services
{
    public class NavigationMenuService : INavigationMenuService
    {
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserService _userService;
        private readonly UnifiedPlatformDataContext _context;

        public NavigationMenuService(ICurrentUserService currentUserService, IUserService userService, UnifiedPlatformDataContext context)
        {
            _currentUserService = currentUserService;
            _userService = userService;
            _context = context;
        }

        private async Task<List<NavigationRouteViewModel>> GetNavItemsAsync()
        {
            return await _context.NavigationRoutes
                .AsNoTracking()
                .Where(x => x.IsEnabled)
                .Select(x => new NavigationRouteViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description ?? string.Empty,
                    RouteCode = x.RouteCode,
                    IconCode = x.IconCode ?? string.Empty,
                    ExternalURI = x.ExternalUri ?? string.Empty,
                    SecurityGroups = x.SecurityGroups,
                    EntraGroupIds = x.EntraGroupIds,
                    ModuleCode = x.ModuleCode,
                    OpenInNewTab = x.OpenInNewTab,
                    IsEnabled = x.IsEnabled,
                    IsBeta = x.IsBeta
                })
                .ToListAsync();
        }

        public async Task<List<NavigationRouteViewModel>> GetUserNavItemsAsync(HttpContext context)
        {
            List<NavigationRouteViewModel> allNavItems = await GetNavItemsAsync();
            ILookup<string, string> moduleSecurityGroups = await GetModuleSecurityGroupsAsync();
            List<NavigationRouteViewModel> navItems = new List<NavigationRouteViewModel>();
            var currentUser = _currentUserService.GetCurrentUser();

            foreach (var navItem in allNavItems)
            {
                bool hasAccess = false;
                if (!string.IsNullOrEmpty(navItem.ModuleCode) && moduleSecurityGroups.Contains(navItem.ModuleCode))
                {
                    var securityGroups = moduleSecurityGroups[navItem.ModuleCode];
                    foreach (var securityGroup in securityGroups)
                    {
                        if (context.User.IsInRole(securityGroup))
                        {
                            hasAccess = true;
                            break;
                        }
                    }
                }
                else
                {
                    var adGroups = navItem.SecurityGroups.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    foreach (var securityGroup in adGroups)
                    {
                        if (context.User.IsInRole(securityGroup))
                        {
                            hasAccess = true;
                            break;
                        }
                    }

                    if (!hasAccess && !string.IsNullOrEmpty(navItem.EntraGroupIds) && !string.IsNullOrEmpty(currentUser))
                    {
                        var entraGroupIds = navItem.EntraGroupIds
                            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(id => Guid.TryParse(id, out var guid) ? guid : (Guid?)null)
                            .Where(g => g.HasValue)
                            .Select(g => g!.Value)
                            .ToList();

                        foreach (var groupId in entraGroupIds)
                        {
                            var isMember = await _userService.IsUserInGroupAsync(currentUser, groupId);

                            if (isMember)
                            {
                                hasAccess = true;
                                break;
                            }
                        }
                    }
                }

                if (hasAccess)
                {
                    navItems.Add(navItem);
                }
            }

            return navItems.OrderBy(x => x.Name).ToList();
        }

        private async Task<ILookup<string, string>> GetModuleSecurityGroupsAsync()
        {
            var groups = await _context.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => x.IsEnabled && !x.IsDeleted)
                .ToListAsync();

            return groups
                .SelectMany(x => (x.SecurityGroup ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries)
                    .Select(g => new { x.ModuleCode, Group = g.Trim() }))
                .ToLookup(x => x.ModuleCode, x => x.Group);
        }
    }
}
