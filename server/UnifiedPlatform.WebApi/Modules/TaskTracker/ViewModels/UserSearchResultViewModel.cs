namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels
{
    public class UserSearchResultViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? JobTitle { get; set; }
        public string? Department { get; set; }
        public string? OfficeLocation { get; set; }
        public string? PhotoUrl { get; set; }
    }
}
