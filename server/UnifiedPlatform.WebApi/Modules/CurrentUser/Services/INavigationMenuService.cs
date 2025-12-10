using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser.Services
{
    public interface INavigationMenuService
    {
        /// <summary>
        /// Returns a list of navigation items available to the current user based on their roles/claims
        /// </summary>
        List<NavigationRouteViewModel> GetUserNavItems(HttpContext context);

        /// <summary>
        /// Retrieves all enabled navigation items
        /// </summary>
        /// <returns></returns>
        List<NavigationRouteViewModel> GetNavItems();
    }
}
