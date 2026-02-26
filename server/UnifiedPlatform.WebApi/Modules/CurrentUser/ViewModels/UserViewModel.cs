namespace UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels
{
    public class UserViewModel
    {
        public string? Id { get; set; }
        public required string Name { get; set; }
        public List<string> Claims { get; set; } = new();
    }
}
