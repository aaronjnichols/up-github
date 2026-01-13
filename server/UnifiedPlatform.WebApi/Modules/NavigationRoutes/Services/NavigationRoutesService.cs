using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes.Services
{
    public class NavigationRoutesService : INavigationRoutesService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly IClaimsService _claimsService;

        public NavigationRoutesService(UnifiedPlatformDataContext dbContext, IClaimsService claimsService)
        {
            _dbContext = dbContext;
            _claimsService = claimsService;
        }

        public async Task<List<NavigationRouteManagementViewModel>> GetNavigationRoutesAsync()
        {
            return await _dbContext.NavigationRoutes
                .Select(n => new NavigationRouteManagementViewModel
                {
                    Id = n.Id,
                    Name = n.Name,
                    Description = n.Description ?? string.Empty,
                    RouteCode = n.RouteCode,
                    IconCode = n.IconCode ?? string.Empty,
                    ExternalURI = n.ExternalUri ?? string.Empty,
                    SecurityGroups = n.SecurityGroups,
                    EntraGroupIds = n.EntraGroupIds,
                    ModuleCode = n.ModuleCode,
                    OpenInNewTab = n.OpenInNewTab,
                    IsEnabled = n.IsEnabled,
                    IsBeta = n.IsBeta
                })
                .OrderBy(n => n.Name)
                .ToListAsync();
        }

        public async Task<NavigationRouteManagementViewModel?> GetNavigationRouteAsync(int id)
        {
            var route = await _dbContext.NavigationRoutes
                .Where(n => n.Id == id)
                .Select(n => new NavigationRouteManagementViewModel
                {
                    Id = n.Id,
                    Name = n.Name,
                    Description = n.Description ?? string.Empty,
                    RouteCode = n.RouteCode,
                    IconCode = n.IconCode ?? string.Empty,
                    ExternalURI = n.ExternalUri ?? string.Empty,
                    SecurityGroups = n.SecurityGroups,
                    EntraGroupIds = n.EntraGroupIds,
                    ModuleCode = n.ModuleCode,
                    OpenInNewTab = n.OpenInNewTab,
                    IsEnabled = n.IsEnabled,
                    IsBeta = n.IsBeta
                })
                .FirstOrDefaultAsync();

            return route;
        }

        public async Task<NavigationRouteManagementViewModel> CreateNavigationRouteAsync(NavigationRouteSubmission submission)
        {
            var route = new NavigationRoute
            {
                Name = submission.Name,
                Description = submission.Description,
                RouteCode = submission.RouteCode,
                IconCode = submission.IconCode,
                ExternalUri = submission.ExternalURI,
                SecurityGroups = submission.SecurityGroups,
                EntraGroupIds = submission.EntraGroupIds,
                ModuleCode = submission.ModuleCode,
                OpenInNewTab = submission.OpenInNewTab,
                IsEnabled = submission.IsEnabled,
                IsBeta = submission.IsBeta
            };

            _dbContext.NavigationRoutes.Add(route);
            await _dbContext.SaveChangesAsync();

            _claimsService.InvalidateAllCache();

            return new NavigationRouteManagementViewModel
            {
                Id = route.Id,
                Name = route.Name,
                Description = route.Description ?? string.Empty,
                RouteCode = route.RouteCode,
                IconCode = route.IconCode ?? string.Empty,
                ExternalURI = route.ExternalUri ?? string.Empty,
                SecurityGroups = route.SecurityGroups,
                EntraGroupIds = route.EntraGroupIds,
                ModuleCode = route.ModuleCode,
                OpenInNewTab = route.OpenInNewTab,
                IsEnabled = route.IsEnabled,
                IsBeta = route.IsBeta
            };
        }

        public async Task UpdateNavigationRouteAsync(int id, NavigationRouteSubmission submission)
        {
            var route = await _dbContext.NavigationRoutes
                .FirstOrDefaultAsync(n => n.Id == id);

            if (route == null)
            {
                throw new KeyNotFoundException($"NavigationRoute with ID {id} not found.");
            }

            route.Name = submission.Name;
            route.Description = submission.Description;
            route.RouteCode = submission.RouteCode;
            route.IconCode = submission.IconCode;
            route.ExternalUri = submission.ExternalURI;
            route.SecurityGroups = submission.SecurityGroups;
            route.EntraGroupIds = submission.EntraGroupIds;
            route.ModuleCode = submission.ModuleCode;
            route.OpenInNewTab = submission.OpenInNewTab;
            route.IsEnabled = submission.IsEnabled;
            route.IsBeta = submission.IsBeta;

            await _dbContext.SaveChangesAsync();

            _claimsService.InvalidateAllCache();
        }

        public async Task DeleteNavigationRouteAsync(int id)
        {
            var route = await _dbContext.NavigationRoutes.FirstOrDefaultAsync(n => n.Id == id);
            if (route == null)
            {
                throw new KeyNotFoundException($"NavigationRoute with ID {id} not found.");
            }

            _dbContext.NavigationRoutes.Remove(route);
            await _dbContext.SaveChangesAsync();

            _claimsService.InvalidateAllCache();
        }
    }
}
