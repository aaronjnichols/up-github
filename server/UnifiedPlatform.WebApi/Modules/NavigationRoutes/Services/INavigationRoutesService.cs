using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes.Services
{
    public interface INavigationRoutesService
    {
        Task<Result<List<NavigationRouteManagementViewModel>>> GetNavigationRoutesAsync();
        Task<Result<NavigationRouteManagementViewModel>> GetNavigationRouteAsync(int id);
        Task<Result<NavigationRouteManagementViewModel>> CreateNavigationRouteAsync(NavigationRouteSubmission navigationRoute);
        Task<Result> UpdateNavigationRouteAsync(int id, NavigationRouteSubmission navigationRoute);
        Task<Result> DeleteNavigationRouteAsync(int id);
    }
}
