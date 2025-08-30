namespace UnifiedPlatform.WebApi.CurrentUser.ViewModels
{
    public class UserNavItemViewModel
    {
        public required string Name { get; set; }
        public required string Address { get; set; }
        public string? Description { get; set; }
        public string? Icon { get; set; }
    }
}
