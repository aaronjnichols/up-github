namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels
{
    public class TeamMemberViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
    }
}
