namespace UnifiedPlatform.WebApi.CurrentUser.ViewModels
{
    public class UserNavViewModel
    {
        public ICollection<UserNavItemViewModel> NavItems { get; set; } = new List<UserNavItemViewModel>();
    }
}
