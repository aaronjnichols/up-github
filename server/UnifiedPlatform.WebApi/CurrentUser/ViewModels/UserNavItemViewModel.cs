namespace UnifiedPlatform.WebApi.CurrentUser.ViewModels
{
    public class UserNavItemViewModel
    {
        public required string Name { get; set; }
        public required string Address { get; set; }
        public required string Code { get; set; }
        public string? Description { get; set; }
        public required string IconCode { get; set; }
    }
}
