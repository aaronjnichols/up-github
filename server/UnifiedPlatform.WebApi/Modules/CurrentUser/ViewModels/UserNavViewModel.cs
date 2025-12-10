namespace UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels
{
    public class UserNavViewModel
    {
        public ICollection<NavigationRouteViewModel> NavItems { get; set; } = new List<NavigationRouteViewModel>();
    }
}
