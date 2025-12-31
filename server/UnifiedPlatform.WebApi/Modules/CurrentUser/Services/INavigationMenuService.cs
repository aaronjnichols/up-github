using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser.Services
{
    public interface INavigationMenuService
    {
        /// <summary>
        /// Returns a list of navigation items available to the current user based on their roles/claims
        /// </summary>
        Task<List<NavigationRouteViewModel>> GetUserNavItemsAsync(HttpContext context);
    }
}
