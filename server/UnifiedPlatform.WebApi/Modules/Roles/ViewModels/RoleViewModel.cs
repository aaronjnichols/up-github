namespace UnifiedPlatform.WebApi.Modules.Roles.ViewModels
{
    using System.Collections.Generic;
    using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;

    public class RoleViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public ICollection<NavigationRouteViewModel> NavigationRoutes { get; set; } = new List<NavigationRouteViewModel>();
    }
}
