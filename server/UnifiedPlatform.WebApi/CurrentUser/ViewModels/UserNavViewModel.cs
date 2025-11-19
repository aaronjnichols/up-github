namespace UnifiedPlatform.WebApi.CurrentUser.ViewModels
{
    public class UserNavViewModel
    {
        public ICollection<NavigationRouteViewModel> NavItems { get; set; } = new List<NavigationRouteViewModel>();
    }
}
