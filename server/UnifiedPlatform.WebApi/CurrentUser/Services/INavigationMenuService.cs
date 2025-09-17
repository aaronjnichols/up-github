using UnifiedPlatform.WebApi.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.CurrentUser.Services
{
    public interface INavigationMenuService
    {
        /// <summary>
        /// Returns a list of navigation items available to the current user based on their roles/claims
        /// </summary>
        List<UserNavItemViewModel> GetUserNavItems(HttpContext context);
    }
}
