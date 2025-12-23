using UnifiedPlatform.WebApi.Modules.NavigationRoutes.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes.Services
{
    public interface INavigationRoutesService
    {
        Task<List<NavigationRouteManagementViewModel>> GetNavigationRoutesAsync();
        Task<NavigationRouteManagementViewModel?> GetNavigationRouteAsync(int id);
        Task<NavigationRouteManagementViewModel> CreateNavigationRouteAsync(NavigationRouteSubmission navigationRoute);
        Task UpdateNavigationRouteAsync(int id, NavigationRouteSubmission navigationRoute);
        Task DeleteNavigationRouteAsync(int id);
    }
}
