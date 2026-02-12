using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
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

        public async Task<Result<List<NavigationRouteManagementViewModel>>> GetNavigationRoutesAsync()
        {
            var routes = await _dbContext.NavigationRoutes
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

            return Result.Success(routes);
        }

        public async Task<Result<NavigationRouteManagementViewModel>> GetNavigationRouteAsync(int id)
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

            if (route is null)
                return Result.Failure<NavigationRouteManagementViewModel>(Error.NotFound("NavigationRoute", id));

            return Result.Success(route);
        }

        public async Task<Result<NavigationRouteManagementViewModel>> CreateNavigationRouteAsync(NavigationRouteSubmission submission)
        {
            if (submission is null)
                return Result.Failure<NavigationRouteManagementViewModel>(Error.Validation("Submission data is required."));

            if (string.IsNullOrWhiteSpace(submission.Name))
                return Result.Failure<NavigationRouteManagementViewModel>(Error.Validation("Name is required."));

            if (string.IsNullOrWhiteSpace(submission.RouteCode))
                return Result.Failure<NavigationRouteManagementViewModel>(Error.Validation("RouteCode is required."));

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

            var result = new NavigationRouteManagementViewModel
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

            return Result.Success(result);
        }

        public async Task<Result> UpdateNavigationRouteAsync(int id, NavigationRouteSubmission submission)
        {
            if (submission is null)
                return Result.Failure(Error.Validation("Submission data is required."));

            if (string.IsNullOrWhiteSpace(submission.Name))
                return Result.Failure(Error.Validation("Name is required."));

            if (string.IsNullOrWhiteSpace(submission.RouteCode))
                return Result.Failure(Error.Validation("RouteCode is required."));

            var route = await _dbContext.NavigationRoutes
                .FirstOrDefaultAsync(n => n.Id == id);

            if (route is null)
                return Result.Failure(Error.NotFound("NavigationRoute", id));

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

            return Result.Success();
        }

        public async Task<Result> DeleteNavigationRouteAsync(int id)
        {
            var route = await _dbContext.NavigationRoutes.FirstOrDefaultAsync(n => n.Id == id);

            if (route is null)
                return Result.Failure(Error.NotFound("NavigationRoute", id));

            _dbContext.NavigationRoutes.Remove(route);
            await _dbContext.SaveChangesAsync();

            _claimsService.InvalidateAllCache();

            return Result.Success();
        }
    }
}
