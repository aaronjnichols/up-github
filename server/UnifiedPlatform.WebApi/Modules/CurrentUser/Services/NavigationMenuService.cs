using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser.Services
{
    public class NavigationMenuService : INavigationMenuService
    {
        private readonly UnifiedPlatformDataContext _context;

        public NavigationMenuService(UnifiedPlatformDataContext context)
        {
            _context = context;
        }

        public List<NavigationRouteViewModel> GetNavItems()
        {
            return _context.NavigationRoutes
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
                    ModuleCode = x.ModuleCode,
                    OpenInNewTab = x.OpenInNewTab,
                    IsEnabled = x.IsEnabled,
                    IsBeta = x.IsBeta
                })
                .ToList();
        }

        public List<NavigationRouteViewModel> GetUserNavItems(HttpContext context)
        {
            List<NavigationRouteViewModel> allNavItems = GetNavItems();
            ILookup<string, string> moduleSecurityGroups = GetModuleSecurityGroups();
            List<NavigationRouteViewModel> navItems = new List<NavigationRouteViewModel>();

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
                    var securityGroups = navItem.SecurityGroups.Split('|', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var securityGroup in securityGroups)
                    {
                        if (context.User.IsInRole(securityGroup))
                        {
                            hasAccess = true;
                            break;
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

        private ILookup<string, string> GetModuleSecurityGroups()
        {
            var groups = _context.ModuleSecurityGroups
                .AsNoTracking()
                .Where(x => x.IsEnabled && !x.IsDeleted)
                .ToList();

            return groups
                .SelectMany(x => (x.SecurityGroup ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries)
                    .Select(g => new { x.ModuleCode, Group = g.Trim() }))
                .ToLookup(x => x.ModuleCode, x => x.Group);
        }
    }
}
